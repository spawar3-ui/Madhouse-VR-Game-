using System.Collections.Generic;
using UnityEngine;

/*
GUIDE TRAIL - a glowing gold spark with a sparkly trail that leads the player to the tunnel.

SETUP
1. Create an empty object where the trail should start (GameObject > Create Empty).
2. Add a Box Collider, tick "Is Trigger", and size it so the player swims through it.
3. Add this script to it.
4. Drag the tunnel's scene-change trigger (or any object at the tunnel) into "Destination".
5. Optional: add empty objects to "Waypoints" to shape the path, e.g. to curve around rocks.
   Select the trigger to see the path drawn as a yellow line in the Scene view.
6. The player must be tagged "Player" (same as TriggerSceneChange).

The spark leads the player: it stays a few metres ahead and only moves on as they follow.
If the player looks away for a few seconds, it comes back in front of them and shows the way again.

The materials are loaded from Assets/Resources/GuideTrail automatically, so nothing else is needed.
*/
public class GuideTrailTrigger : MonoBehaviour
{
    [Header("Trigger")]
    public string playerTag = "Player";
    [Tooltip("Only play the first time the player swims through.")]
    public bool playOnce = true;

    [Header("Path")]
    [Tooltip("Where the trail ends: drag the tunnel / scene-change trigger here.")]
    public Transform destination;
    [Tooltip("Optional points the trail passes through on the way, in order.")]
    public Transform[] waypoints;
    [Tooltip("How far in front of the player's view the spark appears.")]
    public float spawnDistance = 2.5f;
    [Tooltip("Raise or lower where the spark appears.")]
    public float spawnHeight = 0f;

    [Header("Motion")]
    [Tooltip("How fast the spark travels toward the tunnel (metres per second).")]
    public float speed = 3f;
    [Tooltip("Seconds the spark spends doing a loop in front of the player before it leaves. 0 = no loop.")]
    public float introLoopTime = 1.8f;
    public float introLoopRadius = 1f;
    [Tooltip("How wide the spark swirls around its path, for the swooping look.")]
    public float swirlRadius = 0.6f;
    [Tooltip("How fast it swirls.")]
    public float swirlSpeed = 2.5f;

    [Header("Leading The Player")]
    [Tooltip("How far ahead of the player (along the path) the spark stays. It only moves on as the player follows.")]
    public float leadDistance = 5f;
    [Tooltip("The spark only moves forward while it's on the player's screen.")]
    public bool onlyMoveWhenSeen = true;
    [Tooltip("If the player can't see the spark for this many seconds, it flies back in front of them to get their attention. 0 = never.")]
    public float comeBackAfter = 3f;
    [Tooltip("How fast the spark flies back to the player and back to its path.")]
    public float comeBackSpeed = 6f;
    [Tooltip("Seconds for the little 'follow me' loop it does in front of the player when it comes back.")]
    public float comeBackLoopTime = 1.2f;
    [Tooltip("How much the spark pulses while it's waiting for the player.")]
    [Range(0f, 1f)] public float waitingPulse = 0.4f;
    [Tooltip("Keep circling at the tunnel after arriving (otherwise it fades out there).")]
    public bool hoverAtDestination = true;

    [Header("Show The Way (go to the destination and come back)")]
    [Tooltip("On: the spark flies from the player to the destination, waits, flies back to the player, and repeats, at the player's eye level.\nOff: the old behaviour (stays a few metres ahead).")]
    public bool showTheWay = true;
    [Tooltip("Moves the spark up (+) or down (-) from the player's eye level, in metres.")]
    public float eyeLevelOffset = 0f;
    [Tooltip("Seconds the spark hovers in front of the player before it sets off.")]
    public float waitAtPlayer = 1.5f;
    [Tooltip("How fast it flies to the destination (metres per second).")]
    public float travelSpeed = 8f;
    [Tooltip("Seconds it circles at the destination before coming back.")]
    public float waitAtDestination = 1.2f;
    [Tooltip("How fast it flies back to the player.")]
    public float returnSpeed = 14f;

    [Header("Sound")]
    [Tooltip("Loops from the spark from the moment it appears until the player falls down the tunnel.")]
    public AudioClip loopSound;
    [Range(0f, 1f)] public float loopVolume = 0.6f;
    [Tooltip("0 = same volume everywhere (2D). 1 = fully 3D: louder when the spark is close, so players can hear where it is.")]
    [Range(0f, 1f)] public float spatialBlend = 0.8f;
    [Tooltip("Distance (m) at which the 3D sound is quietest.")]
    public float maxHearingDistance = 35f;
    [Tooltip("Seconds to fade the sound out when the spark stops.")]
    public float soundFadeOut = 1.5f;

    [Header("Keeping Up")]
    [Tooltip("If the player gets ahead, the spark speeds up by this much per metre it is behind, so it's never left behind.")]
    public float catchUpBoost = 2.5f;
    [Tooltip("Keep the spark at least this high above the ground, as a fraction of the player's eye height (1 = eye level).")]
    [Range(0f, 1.5f)] public float minHeightAsEyeLevel = 0.85f;
    [Tooltip("The spark disappears once the player is this far below the destination (e.g. after falling down the rabbit hole).")]
    public float stopWhenPlayerBelow = 8f;

    [Header("Look")]
    [Tooltip("Bright glow for the head of the spark. Leave empty to use GuideTrail_Glow.")]
    public Material glowMaterial;
    [Tooltip("Material for the trail sparkles. Leave empty to use GuideTrail_Sparkle.")]
    public Material sparkleMaterial;
    public float headSize = 0.35f;
    public float sparkleSize = 0.07f;
    [Tooltip("How dense the trail is.")]
    public float sparklesPerMeter = 40f;
    [Tooltip("How long the sparkles hang in the water before fading (seconds).")]
    public float sparkleLifetime = 2.2f;

    bool used;

    void Reset()
    {
        Collider c = GetComponent<Collider>();
        if (c != null) c.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;
        if (used && playOnce) return;
        if (destination == null)
        {
            Debug.LogWarning("GuideTrailTrigger: drag the tunnel into 'Destination' first.", this);
            return;
        }
        used = true;
        Play(other.transform);
    }

    /// <summary>Starts the trail in front of the player. Can also be called from other scripts or UnityEvents.</summary>
    public void Play(Transform player)
    {
        // Use the player's own camera (the player's camera isn't tagged MainCamera, so Camera.main can't find it)
        Camera playerCam = player.GetComponentInChildren<Camera>();
        if (playerCam == null) playerCam = Camera.main;
        Transform view = playerCam != null ? playerCam.transform : player;
        Vector3 start = view.position + view.forward * spawnDistance + Vector3.up * spawnHeight;

        GameObject go = new GameObject("Guide Spark");
        if (showTheWay)
        {
            Vector3 flat = view.forward; flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f) flat = player.forward;
            start = view.position + flat.normalized * spawnDistance + Vector3.up * eyeLevelOffset;
        }
        go.transform.position = start;
        go.AddComponent<GuideSpark>().Init(this, view, player, start);
    }

    public List<Vector3> PathPoints(Vector3 start)
    {
        List<Vector3> pts = new List<Vector3> { start };
        if (waypoints != null)
            foreach (Transform w in waypoints)
                if (w != null) pts.Add(w.position);
        pts.Add(destination.position);
        return pts;
    }

    void OnDrawGizmosSelected()
    {
        if (destination == null) return;
        Gizmos.color = new Color(1f, 0.75f, 0.2f);
        List<Vector3> pts = PathPoints(transform.position);
        for (int i = 0; i < pts.Count - 1; i++)
        {
            Gizmos.DrawLine(pts[i], pts[i + 1]);
            Gizmos.DrawWireSphere(pts[i + 1], 0.3f);
        }
    }
}

/// <summary>The moving spark itself. Created by GuideTrailTrigger at runtime, don't add it by hand.</summary>
public class GuideSpark : MonoBehaviour
{
    enum State { Intro, Lead, ComeBack, Loop, Return }

    GuideTrailTrigger cfg;
    Transform player;
    Transform view;
    Camera cam;

    // The path, sampled into a smooth curve so the spark moves at an even speed.
    readonly List<Vector3> curve = new List<Vector3>();
    readonly List<float> curveDist = new List<float>();
    float totalLength;
    float travelled;      // how far along the path the spark is
    float playerProgress; // how far along the path the player has got

    State state = State.Intro;
    float stateTime;
    float unseenTime;
    Vector3 loopStart, loopRight, loopUp;
    float loopDuration;
    bool finished;

    ParticleSystem head, core, sparkles;
    float eyeHeight = 1.6f;   // player's eye height above the ground at the start
    AudioSource hum;          // the looping sound

    public void Init(GuideTrailTrigger config, Transform viewTransform, Transform playerTransform, Vector3 startPos)
    {
        cfg = config;
        player = playerTransform;
        view = viewTransform;
        cam = view != null ? view.GetComponent<Camera>() : null;
        if (cam == null) cam = Camera.main;

        if (view != null && GroundBelow(view.position, out float g)) eyeHeight = Mathf.Max(0.3f, view.position.y - g);
        BuildCurve(cfg.PathPoints(startPos));
        StartLoop(startPos, cfg.introLoopTime, State.Intro);

        Material glow = cfg.glowMaterial != null ? cfg.glowMaterial : Resources.Load<Material>("GuideTrail/GuideTrail_Glow");
        Material sparkle = cfg.sparkleMaterial != null ? cfg.sparkleMaterial : Resources.Load<Material>("GuideTrail/GuideTrail_Sparkle");
        if (glow == null || sparkle == null)
            Debug.LogWarning("GuideSpark: couldn't find the GuideTrail materials in Assets/Resources/GuideTrail.");

        head = BuildHead(glow);
        core = BuildCore(glow);
        sparkles = BuildSparkles(sparkle);

        if (cfg.loopSound != null)
        {
            hum = gameObject.AddComponent<AudioSource>();
            hum.clip = cfg.loopSound;
            hum.loop = true;
            hum.playOnAwake = false;
            hum.volume = cfg.loopVolume;
            hum.spatialBlend = cfg.spatialBlend;
            hum.rolloffMode = AudioRolloffMode.Linear;
            hum.minDistance = 2f;
            hum.maxDistance = Mathf.Max(3f, cfg.maxHearingDistance);
            hum.Play();
        }
    }

    // ---------- Movement ----------

    void Update()
    {
        if (finished) return;
        float dt = Time.deltaTime;

        if (player != null && cfg.destination != null && cfg.stopWhenPlayerBelow > 0f &&
            player.position.y < cfg.destination.position.y - cfg.stopWhenPlayerBelow)
        {
            Finish();
            return;
        }
        stateTime += dt;

        if (cfg.showTheWay)
        {
            ShowTheWay(dt);
            Pulse(showPhase == 0 || showPhase == 2);
            return;
        }

        bool seen = IsOnScreen(transform.position);
        unseenTime = seen ? 0f : unseenTime + dt;
        bool waiting = false;

        switch (state)
        {
            case State.Intro:
            case State.Loop:
                // A loop in front of the player that starts and ends at the same point.
                transform.position = LoopPosition();
                if (stateTime >= loopDuration)
                    SetState(state == State.Intro ? State.Lead : State.Return);
                break;

            case State.Lead:
                waiting = Lead(seen, dt);
                if (cfg.comeBackAfter > 0f && unseenTime > cfg.comeBackAfter)
                    SetState(State.ComeBack);
                break;

            case State.ComeBack:
            {
                // Fly back in front of the player's face, then do a little "follow me" loop.
                Vector3 front = view.position + view.forward * cfg.spawnDistance + Vector3.up * cfg.spawnHeight;
                // fly faster the further away it is, so it's back in front of the camera within about half a second
                float backSpeed = Mathf.Max(cfg.comeBackSpeed, Vector3.Distance(transform.position, front) * 3f);
                transform.position = Vector3.MoveTowards(transform.position, front, backSpeed * dt);
                if (Vector3.Distance(transform.position, front) < 0.2f)
                    StartLoop(transform.position, cfg.comeBackLoopTime, State.Loop);
                break;
            }

            case State.Return:
            {
                // Head back to the path, just AHEAD of the player (not where it was left behind).
                UpdatePlayerProgress();
                travelled = Mathf.Clamp(Mathf.Max(travelled, playerProgress + cfg.leadDistance * 0.5f), 0f, totalLength);
                Vector3 target = PathPosition();
                transform.position = Vector3.MoveTowards(transform.position, target, cfg.comeBackSpeed * 1.5f * dt);
                if (Vector3.Distance(transform.position, target) < 0.3f)
                {
                    unseenTime = 0f;
                    SetState(State.Lead);
                }
                break;
            }
        }

        Pulse(waiting);
    }

    // ---------- Show The Way ----------
    // 0 = hovering in front of the player, 1 = flying to the destination,
    // 2 = circling at the destination, 3 = flying back to the player
    int showPhase;
    float showTime;
    float showTravelled;

    void ShowTheWay(float dt)
    {
        showTime += dt;
        switch (showPhase)
        {
            case 0:
            {
                Vector3 front = FrontOfPlayer();
                float ang = showTime * 2.2f;
                Vector3 bob = (view != null ? view.right : Vector3.right) * Mathf.Cos(ang) * 0.35f + Vector3.up * Mathf.Sin(ang * 1.3f) * 0.2f;
                transform.position = Vector3.Lerp(transform.position, front + bob, 1f - Mathf.Exp(-8f * dt));
                if (showTime >= cfg.waitAtPlayer)
                {
                    BuildCurve(cfg.PathPoints(transform.position));   // fresh path from where the player is now
                    showTravelled = 0f;
                    NextPhase(1);
                }
                break;
            }
            case 1:
            {
                showTravelled = Mathf.Min(showTravelled + cfg.travelSpeed * dt, totalLength);
                transform.position = EyeLevel(SampleCurve(showTravelled), showTravelled);
                if (showTravelled >= totalLength) NextPhase(2);
                break;
            }
            case 2:
            {
                Vector3 c = EyeLevel(cfg.destination.position, totalLength);
                float a = showTime * 3f;
                transform.position = c + new Vector3(Mathf.Cos(a), Mathf.Sin(a * 2f) * 0.3f, Mathf.Sin(a)) * 0.6f;
                if (showTime >= cfg.waitAtDestination) NextPhase(3);
                break;
            }
            case 3:
            {
                Vector3 front = FrontOfPlayer();
                float speed = Mathf.Max(cfg.returnSpeed, Vector3.Distance(transform.position, front) * 1.2f);
                transform.position = Vector3.MoveTowards(transform.position, front, speed * dt);
                if (Vector3.Distance(transform.position, front) < 0.3f) NextPhase(0);
                break;
            }
        }
    }

    void NextPhase(int p) { showPhase = p; showTime = 0f; }

    /// <summary>A point in front of the player's eyes, level with them (doesn't fly up when the player looks up).</summary>
    Vector3 FrontOfPlayer()
    {
        if (view == null) return transform.position;
        Vector3 fwd = view.forward; fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.0001f) fwd = view.up;
        fwd.y = 0f; fwd.Normalize();
        return view.position + fwd * cfg.spawnDistance + Vector3.up * cfg.eyeLevelOffset;
    }

    /// <summary>The same height above the ground as the player's eyes (gliding down to the destination's level at the end).</summary>
    Vector3 EyeLevel(Vector3 p, float distAlong)
    {
        float eye = CurrentEyeHeight() + cfg.eyeLevelOffset;
        float y;
        if (GroundBelow(new Vector3(p.x, Mathf.Max(p.y, view != null ? view.position.y : p.y) + 0.5f, p.z), out float g)) y = g + eye;
        else y = p.y;
        if (cfg.destination != null)
        {
            float k = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01((totalLength - distAlong) / 4f));
            y = Mathf.Lerp(y, cfg.destination.position.y + eye, k);
        }
        p.y = y;
        return p;
    }

    float CurrentEyeHeight()
    {
        if (view != null && GroundBelow(view.position, out float g)) return Mathf.Max(0.2f, view.position.y - g);
        return eyeHeight;
    }

    /// <summary>Moves along the path, staying Lead Distance ahead of the player. Returns true while waiting.</summary>
    bool Lead(bool seen, float dt)
    {
        UpdatePlayerProgress();

        float goal = Mathf.Min(playerProgress + cfg.leadDistance, totalLength);
        // the player has walked past the spark: it always moves (seen or not) and goes faster to get in front again
        bool behind = playerProgress > travelled - 0.5f;
        bool canMove = !cfg.onlyMoveWhenSeen || seen || behind;
        float gap = goal - travelled;
        float moveSpeed = cfg.speed + Mathf.Max(0f, gap - cfg.leadDistance * 0.5f) * cfg.catchUpBoost;
        if (canMove && travelled < goal)
            travelled = Mathf.Min(travelled + moveSpeed * dt, goal);

        transform.position = PathPosition();

        if (travelled >= totalLength && !cfg.hoverAtDestination
            && player != null && Vector3.Distance(player.position, transform.position) < cfg.leadDistance)
            Finish();

        return travelled < totalLength && (travelled >= goal - 0.05f || !canMove);
    }

    /// <summary>Finds how far along the path the player is (never goes backwards, never past the spark).</summary>
    void UpdatePlayerProgress()
    {
        if (player == null) return;
        Vector3 p = player.position;
        float bestSqr = float.MaxValue;
        float best = playerProgress;
        for (int i = 0; i < curve.Count && curveDist[i] <= travelled + 0.5f; i++)
        {
            float d = (curve[i] - p).sqrMagnitude;
            if (d < bestSqr) { bestSqr = d; best = curveDist[i]; }
        }
        playerProgress = Mathf.Max(playerProgress, best);
    }

    /// <summary>Where the spark sits on the path right now, including its swooping swirl.</summary>
    Vector3 PathPosition()
    {
        Vector3 basePos = SampleCurve(travelled);
        Vector3 tangent = SampleCurve(Mathf.Min(travelled + 0.25f, totalLength)) - SampleCurve(Mathf.Max(travelled - 0.25f, 0f));
        if (tangent.sqrMagnitude < 0.0001f) tangent = view != null ? view.forward : Vector3.forward;
        tangent.Normalize();

        Vector3 side = Vector3.Cross(tangent, Vector3.up);
        if (side.sqrMagnitude < 0.0001f) side = Vector3.Cross(tangent, Vector3.right);
        side.Normalize();
        Vector3 up = Vector3.Cross(side, tangent);
        float amount = cfg.swirlRadius * Mathf.Clamp01(travelled / 3f);
        float t = Time.time * cfg.swirlSpeed;
        Vector3 pos = basePos + (side * Mathf.Cos(t) + up * Mathf.Sin(t)) * amount;

        // never sink towards the ground: stay around the player's eye level
        if (cfg.minHeightAsEyeLevel > 0f && GroundBelow(pos, out float ground))
            pos.y = Mathf.Max(pos.y, ground + eyeHeight * cfg.minHeightAsEyeLevel);
        return pos;
    }

    /// <summary>Height of the ground below a point (ignores triggers, the player and the spark).</summary>
    bool GroundBelow(Vector3 p, out float y)
    {
        y = 0f;
        var hits = Physics.RaycastAll(p + Vector3.up * 0.3f, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        foreach (var h in hits)
        {
            if (player != null && h.transform.IsChildOf(player.root)) continue;
            if (h.transform.IsChildOf(transform)) continue;
            if (h.distance < best) { best = h.distance; y = h.point.y; }
        }
        return best < float.MaxValue;
    }

    void StartLoop(Vector3 from, float duration, State loopState)
    {
        loopStart = from;
        loopRight = view != null ? view.right : Vector3.right;
        loopUp = view != null ? view.up : Vector3.up;
        loopDuration = Mathf.Max(0f, duration);
        SetState(loopState);
        if (loopDuration <= 0f) SetState(loopState == State.Intro ? State.Lead : State.Return);
    }

    Vector3 LoopPosition()
    {
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(stateTime / Mathf.Max(loopDuration, 0.0001f)));
        float a = k * Mathf.PI * 2f;
        float r = cfg.introLoopRadius;
        Vector3 centre = loopStart + loopRight * r;
        return centre - loopRight * (r * Mathf.Cos(a)) + loopUp * (r * Mathf.Sin(a));
    }

    void SetState(State s)
    {
        state = s;
        stateTime = 0f;
    }

    bool IsOnScreen(Vector3 pos)
    {
        if (cam == null) return true;
        Vector3 v = cam.WorldToViewportPoint(pos);
        return v.z > 0f && v.x > 0.05f && v.x < 0.95f && v.y > 0.05f && v.y < 0.95f;
    }

    /// <summary>The head grows and shrinks gently while the spark is waiting, to say "this way".</summary>
    void Pulse(bool waiting)
    {
        float pulse = waiting ? 1f + cfg.waitingPulse * (0.5f + 0.5f * Mathf.Sin(Time.time * 5f)) : 1f;
        var main = head.main;
        main.startSize = new ParticleSystem.MinMaxCurve(cfg.headSize * 0.8f * pulse, cfg.headSize * 1.2f * pulse);
    }

    void BuildCurve(List<Vector3> pts)
    {
        // Catmull-Rom spline through all points (ends duplicated so it passes through them).
        List<Vector3> p = new List<Vector3>(pts);
        p.Insert(0, pts[0]);
        p.Add(pts[pts.Count - 1]);

        curve.Clear();
        curveDist.Clear();
        const int steps = 24;
        for (int i = 1; i < p.Count - 2; i++)
            for (int s = 0; s < steps; s++)
                curve.Add(CatmullRom(p[i - 1], p[i], p[i + 1], p[i + 2], s / (float)steps));
        curve.Add(pts[pts.Count - 1]);

        totalLength = 0f;
        curveDist.Add(0f);
        for (int i = 1; i < curve.Count; i++)
        {
            totalLength += Vector3.Distance(curve[i - 1], curve[i]);
            curveDist.Add(totalLength);
        }
    }

    static Vector3 CatmullRom(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
    }

    Vector3 SampleCurve(float dist)
    {
        if (curve.Count == 1 || dist <= 0f) return curve[0];
        for (int i = 1; i < curve.Count; i++)
        {
            if (curveDist[i] >= dist)
            {
                float seg = curveDist[i] - curveDist[i - 1];
                float k = seg > 0f ? (dist - curveDist[i - 1]) / seg : 0f;
                return Vector3.Lerp(curve[i - 1], curve[i], k);
            }
        }
        return curve[curve.Count - 1];
    }

    void Finish()
    {
        finished = true;
        if (hum != null) StartCoroutine(FadeOutSound());
        head.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        core.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        sparkles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        Destroy(gameObject, cfg.sparkleLifetime + 0.5f);
    }

    System.Collections.IEnumerator FadeOutSound()
    {
        float start = hum.volume;
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, cfg.soundFadeOut))
        {
            if (hum == null) yield break;
            hum.volume = start * (1f - t);
            yield return null;
        }
        if (hum != null) hum.Stop();
    }

    // ---------- Particles ----------

    ParticleSystem NewSystem(string name, Material mat, ParticleSystemSimulationSpace space, int maxParticles)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(transform, false);
        ParticleSystem ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        if (mat != null) r.sharedMaterial = mat;

        var main = ps.main;
        main.loop = true;
        main.duration = 5f;
        main.playOnAwake = false;
        main.simulationSpace = space;
        main.maxParticles = maxParticles;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

        var shape = ps.shape;
        shape.enabled = false;
        return ps;
    }

    static ParticleSystem.MinMaxCurve FadeOutCurve()
    {
        return new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
    }

    /// <summary>The bright glowing ball at the front.</summary>
    ParticleSystem BuildHead(Material mat)
    {
        ParticleSystem ps = NewSystem("Head", mat, ParticleSystemSimulationSpace.Local, 60);
        var main = ps.main;
        main.startLifetime = 0.25f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(cfg.headSize * 0.8f, cfg.headSize * 1.2f);

        var emission = ps.emission;
        emission.rateOverTime = 40f;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));

        ps.Play();
        return ps;
    }

    /// <summary>The bright streak right behind the head.</summary>
    ParticleSystem BuildCore(Material mat)
    {
        ParticleSystem ps = NewSystem("Streak", mat, ParticleSystemSimulationSpace.World, 600);
        var main = ps.main;
        main.startLifetime = 0.5f;
        main.startSpeed = 0f;
        main.startSize = cfg.headSize * 0.35f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.rateOverDistance = 60f;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = FadeOutCurve();

        ps.Play();
        return ps;
    }

    /// <summary>The glittering dust that lingers and drifts behind the spark.</summary>
    ParticleSystem BuildSparkles(Material mat)
    {
        ParticleSystem ps = NewSystem("Sparkles", mat, ParticleSystemSimulationSpace.World, 4000);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(cfg.sparkleLifetime * 0.5f, cfg.sparkleLifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(cfg.sparkleSize * 0.4f, cfg.sparkleSize * 1.3f);
        main.gravityModifier = -0.01f; // drift up slowly, like in water

        var emission = ps.emission;
        emission.rateOverTime = 15f; // a little glitter even while waiting
        emission.rateOverDistance = cfg.sparklesPerMeter;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.12f;

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.3f;
        noise.frequency = 0.5f;
        noise.scrollSpeed = 0.3f;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = FadeOutCurve();

        ps.Play();
        return ps;
    }
}
