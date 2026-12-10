using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// Put this on "Rabbit Holder" (the parent of the bunny).
// The bunny's own Animator keeps playing the in-place hop cycle,
// while this script moves the holder along the ground with little hops.
//
//   1. waits until the player walks within Trigger Radius of the Start Trigger
//   2. says "I'm late!" and looks at the player
//   3. (optional) hops over to the player first
//   4. hops to the tunnel, leaps in and disappears
public class RabbitGuide : MonoBehaviour
{
    [Header("Targets")]
    [Tooltip("Leave empty to find the player automatically.")]
    public Transform player;
    [Tooltip("An empty object placed INSIDE the tunnel / hole. The rabbit hops to its edge, then jumps to this point.")]
    public Transform tunnelEntrance;

    [Header("Start trigger")]
    [Tooltip("Rabbit waits until the player comes close to the Start Trigger.")]
    public bool waitForPlayer = true;
    [Tooltip("Where the player should be when the rabbit starts running. Empty = the rabbit itself.\n" +
             "If this object (or a child, e.g. a cube) has a collider with Is Trigger ticked, walking into that collider starts the rabbit.\n" +
             "Otherwise the rabbit starts when the player is within Trigger Radius.")]
    public Transform startTrigger;
    [Tooltip("Only used when the Start Trigger has no trigger collider.")]
    public float triggerRadius = 6f;
    [Tooltip("Backup: the rabbit also starts if Alice gets this close to the tunnel, so she never reaches the hole before it runs. 0 = off.")]
    public float alsoStartNearTunnel = 30f;
    [Tooltip("When triggered, the rabbit pops up right in front of the player (hidden until then).")]
    public bool appearNearPlayer = true;
    [Tooltip("How far in front of the player it appears.")]
    public float appearDistance = 3f;
    [Tooltip("Sideways offset so it isn't dead centre (negative = left).")]
    public float appearSideOffset = 1f;
    [Tooltip("Optional: the rabbit pops up here when triggered (ignored if Appear Near Player is ticked).")]
    public Transform appearAt;
    [Tooltip("Keep the rabbit invisible until the player reaches the trigger.")]
    public bool hideUntilTriggered = false;
    [Tooltip("Seconds between the player reaching the trigger and the rabbit reacting.")]
    public float startDelay = 0.2f;

    [Header("Behaviour")]
    [Tooltip("Hop over to the player before running to the tunnel.")]
    public bool goToPlayerFirst = false;
    public float lookAtPlayerTime = 1f;       // looks at the player while saying "I'm late"
    public float waitAtPlayer = 2f;           // only used with Go To Player First

    [Header("Hopping")]
    public float hopSpeed = 2.5f;              // metres per second
    public float hopLength = 0.9f;             // distance covered by one hop
    public float hopHeight = 0.35f;            // how high each hop goes
    public float turnSpeed = 8f;
    [Tooltip("Rotate the model so it faces where it is going. Try -90, 90, 0 or 180 if it hops sideways/backwards.")]
    public float yawOffset = -90f;
    public float stopDistanceFromPlayer = 1.8f;
    public float stopDistanceFromTunnel = 1.2f;

    [Header("Jump into the tunnel")]
    public float jumpDuration = 0.9f;
    public float jumpArcHeight = 1.2f;
    public float jumpPitch = 50f;
    [Range(0.05f, 1f)] public float scaleAtEndOfJump = 0.4f;
    public bool hideAfterJump = true;

    [Header("Sounds")]
    [Tooltip("\"Oh dear, I'm late!\" voice line.")]
    public AudioClip lateClip;
    [Range(0f, 1f)] public float lateVolume = 1f;
    public bool sayItAgainBeforeJump = true;
    [Tooltip("Soft thumps, one plays each time the rabbit lands a hop.")]
    public AudioClip[] hopClips;
    [Range(0f, 1f)] public float hopVolume = 0.6f;
    public float soundMaxDistance = 25f;

    [Header("Ground")]
    public bool followGround = true;
    public LayerMask groundLayers = ~0;

    [Header("Other")]
    public bool disableAnimatorOnThisObject = true;

    [Header("Events")]
    public UnityEvent onTriggered;
    public UnityEvent onReachedPlayer;
    public UnityEvent onEnteredTunnel;

    // True once the rabbit has jumped into the tunnel (used by RabbitHoleFall).
    public bool HasEnteredTunnel { get; private set; }

    Vector3 basePos;
    float groundOffset;
    bool triggered;
    bool usesZoneCollider;
    readonly System.Collections.Generic.List<Collider> zoneColliders = new System.Collections.Generic.List<Collider>();
    Vector3 startScale;
    AudioSource voice;
    AudioSource feet;

    void Awake()
    {
        if (disableAnimatorOnThisObject)
        {
            var a = GetComponent<Animator>();
            if (a != null) a.enabled = false;
        }
        var oldRunner = GetComponent<RabbitRunner>();
        if (oldRunner != null) oldRunner.enabled = false;

        voice = MakeSource();
        feet = MakeSource();
    }

    AudioSource MakeSource()
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 1f;                     // 3D: louder when close
        s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = 1f;
        s.maxDistance = soundMaxDistance;
        return s;
    }

    void Start()
    {
        if (player == null) player = FindPlayer();
        if (player == null) Debug.LogWarning("RabbitGuide: no player found, assign one in the Inspector.", this);
        if (tunnelEntrance == null) Debug.LogWarning("RabbitGuide: assign Tunnel Entrance in the Inspector.", this);

        startScale = transform.localScale;
        basePos = transform.position;
        groundOffset = 0f;
        if (followGround && TryGround(basePos, out float gy))
            groundOffset = basePos.y - gy;

        Vector3 fwd = FlatForward();
        transform.rotation = YawRotation(fwd);

        // Any "Is Trigger" collider under the Start Trigger becomes the start zone
        if (startTrigger != null)
        {
            foreach (var col in startTrigger.GetComponentsInChildren<Collider>(true))
            {
                if (!col.isTrigger) continue;
                var zone = col.GetComponent<RabbitStartZone>();
                if (zone == null) zone = col.gameObject.AddComponent<RabbitStartZone>();
                zone.rabbit = this;
                zoneColliders.Add(col);
                usesZoneCollider = true;
            }
        }

        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        // 1. Wait for the player
        if (waitForPlayer)
        {
            if (hideUntilTriggered || appearNearPlayer) SetVisible(false);
            Transform zone = startTrigger != null ? startTrigger : transform;
            Debug.Log("[Rabbit] Waiting for the player. " + (usesZoneCollider
                ? "Walk into the trigger collider under '" + zone.name + "'."
                : "Come within " + triggerRadius + " m of '" + zone.name + "' (player is now " +
                  (player != null ? FlatDistance(player.position, zone.position).ToString("0") + " m away)." : "not found).")), this);
            float report = 0f;
            while (!triggered)
            {
                if (player == null) player = FindPlayer();
                report -= Time.deltaTime;
                if (report <= 0f && player != null)
                {
                    report = 2f;
                    string info = "[Rabbit] still waiting. Player at " + player.position.ToString("F1");
                    foreach (var zc in zoneColliders)
                        if (zc != null) info += " | zone '" + zc.name + "' bounds " + zc.bounds.min.ToString("F1") + " to " + zc.bounds.max.ToString("F1") +
                                                " enabled=" + (zc.enabled && zc.gameObject.activeInHierarchy);
                    if (!usesZoneCollider) info += " | distance " + FlatDistance(player.position, zone.position).ToString("0.0") + " / " + triggerRadius;
                    Debug.Log(info, this);
                }
                if (player != null && tunnelEntrance != null && alsoStartNearTunnel > 0f &&
                    FlatDistance(player.position, tunnelEntrance.position) <= alsoStartNearTunnel)
                {
                    Debug.Log("[Rabbit] Alice is near the tunnel, starting the rabbit.", this);
                    triggered = true;
                }
                else if (player != null)
                {
                    if (!usesZoneCollider)
                    {
                        if (FlatDistance(player.position, zone.position) <= triggerRadius) triggered = true;
                    }
                    else if (PlayerOverlapsZone())
                    {
                        triggered = true;   // backup in case the physics trigger message doesn't arrive
                    }
                }
                yield return null;
            }
        }
        Debug.Log("[Rabbit] Triggered! Running to the tunnel at " + (tunnelEntrance != null ? tunnelEntrance.position.ToString("F1") : "NONE"), this);
        if (startDelay > 0f) yield return new WaitForSeconds(startDelay);

        if (appearNearPlayer && player != null)
        {
            Vector3 fwd = player.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            basePos = player.position + fwd * appearDistance + right * appearSideOffset;
            if (followGround && TryGround(basePos + Vector3.up * 3f, out float gy)) basePos.y = gy + groundOffset;
            transform.position = basePos;
            transform.rotation = YawRotation(-fwd);   // facing the player
        }
        else if (appearAt != null)
        {
            basePos = appearAt.position;
            if (followGround && TryGround(basePos, out float gy)) basePos.y = gy + groundOffset;
            transform.position = basePos;
        }
        SetVisible(true);
        onTriggered?.Invoke();

        // 2. "I'm late!"
        PlayLate(false);
        float t = 0f;
        while (player != null && t < lookAtPlayerTime)
        {
            t += Time.deltaTime;
            Face(player.position - basePos);
            yield return null;
        }

        // 3. Optional visit to the player
        if (goToPlayerFirst && player != null)
        {
            yield return HopTo(() => player.position, stopDistanceFromPlayer);
            onReachedPlayer?.Invoke();
            t = 0f;
            while (t < waitAtPlayer)
            {
                t += Time.deltaTime;
                Face(player.position - basePos);
                yield return null;
            }
        }

        // 4. Off to the tunnel
        if (tunnelEntrance != null)
        {
            yield return HopTo(() => tunnelEntrance.position, stopDistanceFromTunnel);
            if (sayItAgainBeforeJump) PlayLate(true);
            yield return JumpIn();
            HasEnteredTunnel = true;
            onEnteredTunnel?.Invoke();
            if (hideAfterJump) gameObject.SetActive(false);
        }
        else HasEnteredTunnel = true;
    }

    IEnumerator HopTo(Func<Vector3> target, float stopDistance)
    {
        float travelled = 0f;
        int lastHop = 0;
        while (true)
        {
            Vector3 flat = target() - basePos;
            flat.y = 0f;
            float dist = flat.magnitude;
            if (dist <= stopDistance + 0.02f) break;

            Vector3 dir = flat / dist;
            float remaining = dist - stopDistance;
            float step = hopSpeed * Time.deltaTime;
            bool arrived = step >= remaining;
            if (arrived) step = remaining;
            basePos += dir * step;
            travelled += step;

            if (followGround && TryGround(basePos, out float gy))
                basePos.y = Mathf.Lerp(basePos.y, gy + groundOffset, 1f - Mathf.Exp(-15f * Time.deltaTime));

            // a hop "lands" every Hop Length
            int hopIndex = Mathf.FloorToInt(travelled / hopLength);
            if (hopIndex != lastHop) { lastHop = hopIndex; PlayHop(); }

            float hop = hopHeight * Mathf.Abs(Mathf.Sin(Mathf.PI * travelled / hopLength));
            transform.position = basePos + Vector3.up * hop;
            Face(dir);
            if (arrived) break;
            yield return null;
        }

        Vector3 from = transform.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.15f)
        {
            transform.position = Vector3.Lerp(from, basePos, t);
            yield return null;
        }
        transform.position = basePos;
        PlayHop();
    }

    IEnumerator JumpIn()
    {
        Vector3 start = transform.position;
        Vector3 end = tunnelEntrance.position;
        Vector3 flat = end - start; flat.y = 0f;
        Vector3 dir = flat.sqrMagnitude > 0.0001f ? flat.normalized : FlatForward();
        Quaternion yaw = YawRotation(dir);
        Vector3 right = Vector3.Cross(Vector3.up, dir);

        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, jumpDuration))
        {
            transform.position = Vector3.Lerp(start, end, t) + Vector3.up * (jumpArcHeight * 4f * t * (1f - t));
            float pitch = Mathf.Lerp(-10f, jumpPitch, t);
            transform.rotation = Quaternion.AngleAxis(pitch, right) * yaw;
            transform.localScale = startScale * Mathf.Lerp(1f, scaleAtEndOfJump, t * t);
            yield return null;
        }
        transform.position = end;
    }

    bool PlayerOverlapsZone()
    {
        var playerCol = player.GetComponent<Collider>();
        foreach (var zc in zoneColliders)
        {
            if (zc == null || !zc.enabled || !zc.gameObject.activeInHierarchy) continue;
            if (playerCol != null ? zc.bounds.Intersects(playerCol.bounds) : zc.bounds.Contains(player.position))
                return true;
        }
        return false;
    }

    // Called by RabbitHoleFall if Alice reaches the hole first: skip the run and vanish into the tunnel.
    public void DiveInNow()
    {
        if (HasEnteredTunnel) return;
        StopAllCoroutines();
        HasEnteredTunnel = true;
        onEnteredTunnel?.Invoke();
        if (hideAfterJump) gameObject.SetActive(false);
    }

    // Called by RabbitStartZone when the player walks into the trigger collider.
    public void TriggerStart()
    {
        triggered = true;
    }

    void PlayLate(bool detached)
    {
        if (lateClip == null) return;
        if (detached)
        {
            // survives the rabbit disappearing into the tunnel
            AudioSource.PlayClipAtPoint(lateClip, transform.position, lateVolume);
        }
        else
        {
            voice.clip = lateClip;
            voice.volume = lateVolume;
            voice.Play();
        }
    }

    void PlayHop()
    {
        if (hopClips == null || hopClips.Length == 0) return;
        var clip = hopClips[UnityEngine.Random.Range(0, hopClips.Length)];
        if (clip == null) return;
        feet.pitch = UnityEngine.Random.Range(0.9f, 1.1f);
        feet.PlayOneShot(clip, hopVolume);
    }

    void SetVisible(bool visible)
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    void Face(Vector3 dir)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, YawRotation(dir.normalized),
                                              1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
    }

    Quaternion YawRotation(Vector3 dir) => Quaternion.LookRotation(dir) * Quaternion.Euler(0f, yawOffset, 0f);

    Vector3 FlatForward()
    {
        Vector3 f = transform.rotation * Quaternion.Euler(0f, -yawOffset, 0f) * Vector3.forward;
        f.y = 0f;
        return f.sqrMagnitude > 0.0001f ? f.normalized : Vector3.forward;
    }

    bool TryGround(Vector3 p, out float y)
    {
        y = 0f;
        var hits = Physics.RaycastAll(p + Vector3.up * 2f, Vector3.down, 30f, groundLayers, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        foreach (var h in hits)
        {
            if (h.transform.IsChildOf(transform)) continue;
            if (player != null && h.transform.IsChildOf(player.root)) continue;
            if (h.collider is CharacterController) continue;
            if (h.distance < best) { best = h.distance; y = h.point.y; }
        }
        return best < float.MaxValue;
    }

    Transform FindPlayer()
    {
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) return pc.transform;
        var tagged = GameObject.FindWithTag("Player");
        if (tagged != null) return tagged.transform;
        if (Camera.main != null) return Camera.main.transform;
        var cc = FindFirstObjectByType<CharacterController>();
        return cc != null ? cc.transform : null;
    }

    void OnDrawGizmosSelected()
    {
        if (waitForPlayer)
        {
            Gizmos.color = Color.yellow;
            Transform zone = startTrigger != null ? startTrigger : transform;
            bool hasCollider = false;
            foreach (var c in zone.GetComponentsInChildren<Collider>()) if (c.isTrigger) hasCollider = true;
            if (!hasCollider) Gizmos.DrawWireSphere(zone.position, triggerRadius);
        }
        if (tunnelEntrance != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(transform.position, tunnelEntrance.position);
            Gizmos.DrawWireSphere(tunnelEntrance.position, stopDistanceFromTunnel);
        }
    }
}
