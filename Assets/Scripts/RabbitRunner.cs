using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Put this on the rabbit's parent (the holder), or on the rabbit itself.
// The rabbit appears at Start Point, then runs to End Point
// with its running animation playing the whole way.
public class RabbitRunner : MonoBehaviour
{
    [Header("Points (drag empty GameObjects here)")]
    public Transform startPoint;
    public Transform endPoint;

    [Header("Movement")]
    public float moveSpeed = 3f;
    public float turnSpeed = 10f;          // how quickly it turns to face the end point
    public float yawOffset = 0f;           // if the model runs sideways/backwards, try 90, -90 or 180
    public bool stayOnStartHeight = true;  // keeps the rabbit at the same height as the Start Point

    [Header("Animation")]
    [Tooltip("DRAG THE RUNNING ANIMATION CLIP HERE. It plays directly, so no Animator Controller is needed.")]
    public AnimationClip runClip;
    public float animationSpeed = 1f;      // speed up/slow down the legs to match Move Speed

    [Header("Start")]
    public bool startOnAwake = true;       // untick if you want to trigger it yourself
    public float startDelay = 0f;          // seconds to wait before running

    [Header("When it arrives")]
    public bool stopAnimationOnArrival = false;   // freeze the animation at the end
    public bool destroyOnArrival = false;         // remove the rabbit at the end
    public float destroyDelay = 0f;

    private Animator animator;
    private Animation legacyAnimation;     // for older-style animation clips
    private PlayableGraph graph;
    private AnimationClipPlayable clipPlayable;
    private bool graphCreated;
    private bool running;
    private bool moving;
    private float waitTimer;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        legacyAnimation = GetComponentInChildren<Animation>();
    }

    void Start()
    {
        if (startPoint != null)
        {
            transform.position = startPoint.position;
            FaceTarget(true);
        }

        if (animator != null && runClip != null)
            animator.enabled = false;      // stands still until it starts running

        if (startOnAwake)
            BeginRun();
    }

    // Call this from another script or a UnityEvent to start the rabbit later
    public void BeginRun()
    {
        waitTimer = startDelay;
        running = true;
        moving = false;
    }

    void Update()
    {
        if (!running || endPoint == null) return;

        if (waitTimer > 0f)
        {
            waitTimer -= Time.deltaTime;
            return;
        }

        // Animation turns on at the same moment the rabbit starts moving
        if (!moving)
        {
            moving = true;
            PlayAnimation();
        }

        // Keep the run cycle looping
        if (graphCreated && runClip != null && clipPlayable.GetTime() >= runClip.length)
            clipPlayable.SetTime(0);

        Vector3 target = endPoint.position;
        if (stayOnStartHeight && startPoint != null)
            target.y = startPoint.position.y;

        transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
        FaceTarget(false);

        if (Vector3.Distance(transform.position, target) < 0.01f)
            Arrive();
    }

    void PlayAnimation()
    {
        // Best option: play the clip directly (no Animator Controller needed)
        if (animator != null && runClip != null)
        {
            animator.enabled = true;
            animator.speed = 1f;

            graph = PlayableGraph.Create("RabbitRun");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "RabbitRunOutput", animator);
            clipPlayable = AnimationClipPlayable.Create(graph, runClip);
            clipPlayable.SetSpeed(animationSpeed);
            output.SetSourcePlayable(clipPlayable);
            graph.Play();
            graphCreated = true;
            return;
        }

        // Fallback: whatever the Animator Controller plays by default
        if (animator != null)
        {
            animator.enabled = true;
            animator.speed = animationSpeed;
            return;
        }

        // Fallback: older Animation component
        if (legacyAnimation != null)
        {
            foreach (AnimationState state in legacyAnimation)
                state.speed = animationSpeed;
            legacyAnimation.wrapMode = WrapMode.Loop;
            legacyAnimation.Play();
            return;
        }

        Debug.LogWarning("RabbitRunner on " + gameObject.name +
                         " found no Animator or Animation on the rabbit. Add an Animator to the rabbit model.");
    }

    void StopAnimation()
    {
        if (graphCreated) clipPlayable.SetSpeed(0);
        else if (animator != null) animator.speed = 0f;
        if (legacyAnimation != null) legacyAnimation.Stop();
    }

    void FaceTarget(bool instant)
    {
        if (endPoint == null) return;

        Vector3 dir = endPoint.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;

        Quaternion look = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, yawOffset, 0f);
        transform.rotation = instant ? look : Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
    }

    void Arrive()
    {
        running = false;

        if (stopAnimationOnArrival)
            StopAnimation();

        if (destroyOnArrival)
            Destroy(gameObject, destroyDelay);
    }

    void OnDestroy()
    {
        if (graphCreated && graph.IsValid())
            graph.Destroy();
    }
}