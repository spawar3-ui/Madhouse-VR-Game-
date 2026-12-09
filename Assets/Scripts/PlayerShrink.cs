using System.Collections;
using UnityEngine;

// Put this on the Player (same object as PlayerController).
// Call ScaleTo(0.1f) to shrink, ScaleTo(1f) to grow back (e.g. "Eat Me" cake).
public class PlayerShrink : MonoBehaviour
{
    [Header("Timing")]
    public float duration = 3f;
    public AnimationCurve curve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Feel")]
    public bool scaleMoveSpeed = true;     // smaller Alice = slower walking
    [Tooltip("Extra speed while shrunk. 1 = no boost, 2 = twice as fast, 3 = three times as fast.")]
    public float shrinkSpeedMultiplier = 1f;
    public bool fovKick = true;            // little "whoosh" while shrinking
    public float fovKickAmount = 15f;

    [Header("Sounds (both play at the same time when shrinking)")]
    public AudioClip shrinkSound1;
    public AudioClip shrinkSound2;
    [Range(0f, 1f)] public float shrinkVolume1 = 1f;
    [Range(0f, 1f)] public float shrinkVolume2 = 1f;

    [Header("Grow sound (optional, plays when growing back)")]
    public AudioClip growSound;
    [Range(0f, 1f)] public float growVolume = 1f;

    private PlayerController controller;
    private CharacterController cc;
    private Camera cam;
    private float baseMoveSpeed;
    private float baseFov;
    private Coroutine running;

    // CharacterController settings that do NOT scale on their own
    private float baseScale = 1f;          // original height scale (Y)
    private Vector3 baseScaleVec = Vector3.one; // original full scale, e.g. (1, 2.26, 1)
    private float baseSkinWidth;
    private float baseStepOffset;
    private float baseNearClip = 0.3f;

    [Header("Camera when small")]
    [Tooltip("Shrinks the camera's near clip plane with Alice, so when she is tiny you don't see under the ground or through trees right in front of her.")]
    public bool scaleNearClip = true;
    [Tooltip("Smallest near clip plane allowed (metres).")]
    public float minNearClip = 0.005f;

    // Two separate audio sources so the sounds can play at once
    private AudioSource source1;
    private AudioSource source2;

    void Awake()
    {
        controller = GetComponent<PlayerController>();
        cc = GetComponent<CharacterController>();
        cam = GetComponentInChildren<Camera>();
        baseMoveSpeed = controller.moveSpeed;

        baseScaleVec = transform.localScale;
        baseScale = Mathf.Max(0.0001f, baseScaleVec.y);
        if (cc != null)
        {
            baseSkinWidth = cc.skinWidth;
            baseStepOffset = cc.stepOffset;
        }
        if (cam != null)
        {
            baseFov = cam.fieldOfView;
            baseNearClip = cam.nearClipPlane;
        }

        source1 = gameObject.AddComponent<AudioSource>();
        source2 = gameObject.AddComponent<AudioSource>();
        foreach (var s in new[] { source1, source2 })
        {
            s.playOnAwake = false;
            s.spatialBlend = 0f;   // 2D sound, so it stays the same volume as Alice changes size
        }
    }

    public void ScaleTo(float targetScale)
    {
        StartScaling(Vector3.one * targetScale);
    }

    // Grows Alice back to EXACTLY the size (and speed) she started the game with.
    public void GrowBack()
    {
        StartScaling(baseScaleVec);
    }

    // Grows Alice back to her original scale while also changing the Character Controller's
    // Height (e.g. 2 -> 1.1), so she ends up shorter than at the start. Feet stay on the ground.
    public void GrowBack(float controllerHeight)
    {
        StartScaling(baseScaleVec, controllerHeight);
    }

    void StartScaling(Vector3 targetScale, float targetHeight = -1f)
    {
        bool shrinking = targetScale.y < transform.localScale.y;

        if (shrinking)
        {
            if (shrinkSound1 != null) source1.PlayOneShot(shrinkSound1, shrinkVolume1);
            if (shrinkSound2 != null) source2.PlayOneShot(shrinkSound2, shrinkVolume2);
        }
        else if (growSound != null)
        {
            source1.PlayOneShot(growSound, growVolume);
        }

        if (running != null) StopCoroutine(running);
        running = StartCoroutine(ScaleRoutine(targetScale, targetHeight));
    }

    // Instantly puts Alice at a position and scale (used when the key timer runs out).
    public void ResetTo(Vector3 position, Vector3 scale)
    {
        if (running != null)
        {
            StopCoroutine(running);
            running = null;
        }

        // A CharacterController ignores direct position changes unless it is switched off first
        if (cc != null) cc.enabled = false;

        transform.position = position;
        transform.localScale = scale;
        FixControllerSettings(scale.y);

        if (cc != null) cc.enabled = true;

        if (scaleMoveSpeed) controller.moveSpeed = SpeedFor(scale);
        if (cam != null) cam.fieldOfView = baseFov;
    }

    bool IsOriginalSize(Vector3 scale)
    {
        return (scale - baseScaleVec).sqrMagnitude < 0.0001f;
    }

    // Walking speed for a given size.
    // At her original size Alice walks at the normal Move Speed.
    // When shrunk she is slower (scaled by size), with the optional boost on top.
    float SpeedFor(Vector3 scale)
    {
        if (IsOriginalSize(scale) || scale.y >= baseScale - 0.001f) return baseMoveSpeed;
        return baseMoveSpeed * scale.y * shrinkSpeedMultiplier;
    }

    IEnumerator ScaleRoutine(Vector3 target, float targetHeight = -1f)
    {
        Vector3 startScale = transform.localScale;
        float startHeight = cc != null ? cc.height : 0f;
        bool changeHeight = cc != null && targetHeight > 0f;
        if (changeHeight) targetHeight = Mathf.Max(targetHeight, cc.radius * 2f);   // a capsule can't be shorter than it is wide
        float startSpeed = controller.moveSpeed;
        float targetSpeed = SpeedFor(target);
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float k = curve.Evaluate(Mathf.Clamp01(t));

            ApplyScale(Vector3.Lerp(startScale, target, k), changeHeight ? Mathf.Lerp(startHeight, targetHeight, k) : -1f);

            if (scaleMoveSpeed)
                controller.moveSpeed = Mathf.Lerp(startSpeed, targetSpeed, k);

            if (fovKick && cam != null)
                cam.fieldOfView = baseFov + Mathf.Sin(k * Mathf.PI) * fovKickAmount;

            yield return null;
        }

        ApplyScale(target, changeHeight ? targetHeight : -1f);
        if (scaleMoveSpeed) controller.moveSpeed = targetSpeed;
        if (cam != null) cam.fieldOfView = baseFov;
        running = null;
    }

    // Changes Alice's size but keeps her FEET on the same spot, so she
    // shrinks down to the ground instead of floating in the air.
    void ApplyScale(Vector3 scale, float controllerHeight = -1f)
    {
        float oldFeetY = FeetY();

        transform.localScale = scale;
        if (controllerHeight > 0f && cc != null) cc.height = controllerHeight;
        FixControllerSettings(scale.y);

        float gap = oldFeetY - FeetY();
        if (cc == null || !cc.enabled || Mathf.Abs(gap) <= 0.00001f) return;

        if (gap > 0f)
        {
            // Growing: the capsule pokes into the ground. Lift her straight up instead of
            // using Move(), which can get blocked by the ground/table and make her stick.
            cc.enabled = false;
            transform.position += Vector3.up * gap;
            cc.enabled = true;
            controller.ResetVerticalVelocity();   // don't let gravity pile up while growing
        }
        else
        {
            cc.Move(Vector3.up * gap);
        }
    }

    float FeetY()
    {
        if (cc == null) return transform.position.y;
        return transform.position.y + (cc.center.y - cc.height * 0.5f) * transform.lossyScale.y;
    }

    // skinWidth and stepOffset stay the same size when Alice shrinks, which made a tiny Alice
    // "step up" onto things and hover. Scale them together with her.
    void FixControllerSettings(float scaleY)
    {
        float k = scaleY / baseScale;

        // The camera's near clip plane is in metres and doesn't shrink with Alice.
        // At 0.3 m it cut away the ground and tree trunks right in front of tiny Alice.
        if (scaleNearClip && cam != null)
            cam.nearClipPlane = Mathf.Clamp(baseNearClip * k, minNearClip, baseNearClip);

        if (cc == null) return;
        float skin = baseSkinWidth * k;
        if (k < 0.999f)
        {
            // A skin width that's a tiny fraction of the capsule makes a small capsule
            // catch and stick on mesh colliders. Keep it at least ~8% of her real radius.
            float worldRadius = cc.radius * Mathf.Max(Mathf.Abs(transform.localScale.x), Mathf.Abs(transform.localScale.z));
            skin = Mathf.Max(skin, worldRadius * 0.08f);
        }
        cc.skinWidth = Mathf.Max(0.0001f, skin);
        cc.stepOffset = baseStepOffset * k;
        cc.minMoveDistance = 0f;
    }
}