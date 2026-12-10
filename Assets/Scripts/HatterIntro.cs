using UnityEngine;

// Put this on the Mad Hatter ("Sitting And Pointing"). He holds still on the first frame of his
// animation until the Riddle Trigger fires, then plays it ONCE (and his voice line), and stays on
// the last frame. Set up by Tools > Madhouse > Set Up Mad Hatter.
public class HatterIntro : MonoBehaviour
{
    public Animator animator;
    public AudioClip voice;                   // Assets/Sound/Mad hatter.mp3
    [Range(0f, 1f)] public float voiceVolume = 1f;
    [Tooltip("0 = same volume everywhere (2D). 1 = 3D, louder when Alice is close.")]
    [Range(0f, 1f)] public float voiceSpatialBlend = 0f;
    [Tooltip("Seconds to wait after the trigger before he starts.")]
    public float delay = 0f;

    AudioSource source;
    bool played;
    int stateHash;
    float clipLength;

    void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;

        if (animator != null && animator.runtimeAnimatorController != null)
            foreach (var c in animator.runtimeAnimatorController.animationClips)
                if (c != null) clipLength = Mathf.Max(clipLength, c.length);
    }

    void Start()
    {
        // hold the first frame until triggered
        if (animator != null)
        {
            stateHash = animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
            animator.Play(stateHash, 0, 0f);
            animator.speed = 0f;
        }
    }

    public void Play()
    {
        if (played) return;
        played = true;
        StartCoroutine(Run());
    }

    System.Collections.IEnumerator Run()
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        if (voice != null)
        {
            source.spatialBlend = voiceSpatialBlend;
            source.clip = voice;
            source.volume = voiceVolume;
            source.Play();
        }

        if (animator != null)
        {
            animator.Play(stateHash, 0, 0f);
            animator.speed = 1f;
            yield return new WaitForSeconds(clipLength);
            // stop on the last frame (even if the clip were set to loop)
            animator.Play(stateHash, 0, 0.999f);
            animator.speed = 0f;
        }
    }
}
