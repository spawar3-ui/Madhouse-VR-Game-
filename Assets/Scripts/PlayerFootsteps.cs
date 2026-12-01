using UnityEngine;

// Put this on the Player (same object as PlayerController).
// Plays a looping footsteps sound while Alice walks on the ground.
// Tiny Alice gets quicker, higher, quieter steps.
[RequireComponent(typeof(CharacterController))]
public class PlayerFootsteps : MonoBehaviour
{
    public AudioClip stepsLoop;
    [Range(0f, 1f)] public float volume = 0.6f;
    [Tooltip("Ignore tiny movements below this speed (metres per second).")]
    public float minSpeed = 0.15f;
    public float fadeSpeed = 8f;

    [Header("Size")]
    public bool changeWithSize = true;
    [Tooltip("Highest pitch when Alice is tiny.")]
    public float tinyPitch = 1.7f;

    CharacterController cc;
    PlayerController pc;
    AudioSource src;
    float startHeight = 1f;
    float groundedTimer;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        pc = GetComponent<PlayerController>();
        startHeight = Mathf.Max(0.0001f, transform.localScale.y);

        src = gameObject.AddComponent<AudioSource>();
        src.clip = stepsLoop;
        src.loop = true;
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.volume = 0f;
    }

    void Update()
    {
        if (stepsLoop == null) return;
        if (src.clip != stepsLoop) src.clip = stepsLoop;

        // small grace period so bumpy ground doesn't make the sound flicker
        if (cc.enabled && cc.isGrounded) groundedTimer = 0.15f;
        else groundedTimer -= Time.deltaTime;

        Vector3 v = cc.enabled ? cc.velocity : Vector3.zero;
        v.y = 0f;

        float size = transform.localScale.y / startHeight;
        float speedNeeded = minSpeed * Mathf.Clamp(size, 0.1f, 1f);
        bool walking = (pc == null || pc.enabled) && groundedTimer > 0f && v.magnitude > speedNeeded;

        float sizeVolume = changeWithSize ? Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(size)) : 1f;
        float target = walking ? volume * sizeVolume : 0f;
        src.volume = Mathf.MoveTowards(src.volume, target, fadeSpeed * Time.deltaTime);

        src.pitch = changeWithSize
            ? Mathf.Clamp(Mathf.Pow(Mathf.Max(size, 0.01f), -0.25f), 0.85f, tinyPitch)
            : 1f;

        if (src.volume > 0.001f) { if (!src.isPlaying) src.Play(); }
        else if (src.isPlaying) src.Pause();
    }
}
