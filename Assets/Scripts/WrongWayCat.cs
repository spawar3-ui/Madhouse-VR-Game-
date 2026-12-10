using UnityEngine;

// Put this on a cat standing at a "wrong way" spot (Tools > Madhouse > Make Wrong-Way Cat does it for you).
// The cat is always there. When Alice walks within Trigger Radius, the on-screen Cat Message UI shows
// "Ahh.. wrong way!" and the AudioSource plays (put your meow in its Audio Clip).
// Duplicate the cat (Cmd+D) to put more of them at other spots.
[RequireComponent(typeof(AudioSource))]
public class WrongWayCat : MonoBehaviour
{
    [Tooltip("How close Alice has to be (metres, measured along the ground). The yellow circle in the Scene view.")]
    public float triggerRadius = 4f;
    [TextArea] public string message = "Ahh.. wrong way!";
    [Tooltip("The on-screen message. Found automatically if empty.")]
    public CatMessageUI messageUI;

    [Header("Behaviour")]
    public bool turnToFaceAlice = true;
    public float turnSpeed = 3f;
    [Tooltip("If the cat turns its side or back to Alice, set the angle its face points relative to its blue Z arrow (try 90, -90, 180).")]
    public float faceAngle = 0f;
    [Tooltip("Seconds before the meow can play again.")]
    public float meowCooldown = 3f;

    AudioSource meow;
    Transform player;
    bool showing;
    float lastMeow = -100f;

    void Awake()
    {
        meow = GetComponent<AudioSource>();
        meow.playOnAwake = false;
        if (messageUI == null) messageUI = FindFirstObjectByType<CatMessageUI>(FindObjectsInactive.Include);
        if (messageUI == null) Debug.LogWarning("WrongWayCat: no Cat Message UI in the scene. Run Tools > Madhouse > Make Wrong-Way Cat.", this);
    }

    void Update()
    {
        if (player == null)
        {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) player = pc.transform;
            if (player == null) return;
        }

        Vector3 d = player.position - transform.position; d.y = 0f;
        bool near = d.magnitude <= triggerRadius;

        if (near && !showing)
        {
            showing = true;
            if (messageUI != null) messageUI.Show(this, message);
            if (meow.clip != null && Time.time - lastMeow > meowCooldown) { meow.Play(); lastMeow = Time.time; }
        }
        else if (!near && showing)
        {
            showing = false;
            if (messageUI != null) messageUI.Hide(this);
        }

        if (showing && turnToFaceAlice && d.sqrMagnitude > 0.0001f)
        {
            Quaternion look = Quaternion.LookRotation(d.normalized, Vector3.up) * Quaternion.Inverse(Quaternion.Euler(0f, faceAngle, 0f));
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
        }
    }

    void OnDisable()
    {
        if (showing && messageUI != null) messageUI.Hide(this);
        showing = false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 c = transform.position;
        for (int i = 0; i < 48; i++)
        {
            float a0 = i / 48f * Mathf.PI * 2f, a1 = (i + 1) / 48f * Mathf.PI * 2f;
            Gizmos.DrawLine(c + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * triggerRadius,
                            c + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * triggerRadius);
        }
    }
}
