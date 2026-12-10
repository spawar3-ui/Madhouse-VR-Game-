using UnityEngine;

// Holds a character still on the first frame of its animation until something calls Play()
// (e.g. the Key Trigger), then plays it, looping or once.
public class TriggeredAnimation : MonoBehaviour
{
    public Animator animator;
    [Tooltip("Keep playing the animation over and over once it starts.")]
    public bool loop = true;
    [Tooltip("Optional sound when it starts.")]
    public AudioClip sound;
    [Range(0f, 1f)] public float soundVolume = 1f;
    public bool loopSound = false;

    int stateHash;
    bool playing;
    float clipLength;

    void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
            foreach (var c in animator.runtimeAnimatorController.animationClips)
                if (c != null) clipLength = Mathf.Max(clipLength, c.length);
    }

    void Start()
    {
        if (animator == null) return;
        stateHash = animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
        animator.Play(stateHash, 0, 0f);
        animator.speed = 0f;
    }

    public void Play()
    {
        if (playing || animator == null) return;
        playing = true;
        animator.Play(stateHash, 0, 0f);
        animator.speed = 1f;

        if (sound != null)
        {
            var src = GetComponent<AudioSource>();
            if (src == null) src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.clip = sound; src.volume = soundVolume; src.loop = loopSound;
            src.Play();
        }
    }

    void Update()
    {
        if (!playing || animator == null || clipLength <= 0f) return;
        float t = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        if (loop)
        {
            // restart even if the clip itself isn't set to loop
            if (t >= 1f) animator.Play(stateHash, 0, t % 1f);
        }
        else if (t >= 1f)
        {
            animator.Play(stateHash, 0, 0.999f);
            animator.speed = 0f;
            playing = false;
        }
    }
}
