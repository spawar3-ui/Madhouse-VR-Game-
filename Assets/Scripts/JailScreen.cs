using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Runs the Jail Scene: fades in from black, slowly pushes the camera towards the bars,
// then shows the message and the Try Again / Start Screen buttons.
public class JailScreen : MonoBehaviour
{
    [Header("Scenes")]
    public string gameScene = "Alice in wonderland";
    public string startScene = "Start Screen";

    [Header("References (set by the scene builder)")]
    public Transform cameraRig;
    public CanvasGroup messagePanel;
    public CanvasGroup blackFade;

    [Header("Timing")]
    public float fadeInTime = 2f;
    public float showMessageAfter = 2.5f;
    public float messageFadeTime = 1.2f;

    [Header("Camera")]
    public float pushDistance = 0.8f;
    public float pushTime = 8f;
    public float swayDegrees = 1.2f;

    [Header("Sound (optional)")]
    public AudioClip ambience;
    [Range(0f, 1f)] public float ambienceVolume = 0.5f;

    Vector3 camStart;
    Quaternion camStartRot;
    float t0;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (cameraRig != null) { camStart = cameraRig.position; camStartRot = cameraRig.rotation; }
        if (messagePanel != null) { messagePanel.alpha = 0f; messagePanel.interactable = false; messagePanel.blocksRaycasts = false; }
        if (blackFade != null) { blackFade.alpha = 1f; blackFade.blocksRaycasts = false; }

        if (ambience != null)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = ambience; src.loop = true; src.volume = ambienceVolume; src.spatialBlend = 0f;
            src.Play();
        }

        t0 = Time.time;
        StartCoroutine(Sequence());
    }

    IEnumerator Sequence()
    {
        // fade in from black
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, fadeInTime))
        {
            if (blackFade != null) blackFade.alpha = 1f - Mathf.SmoothStep(0f, 1f, t);
            yield return null;
        }
        if (blackFade != null) blackFade.alpha = 0f;

        float wait = showMessageAfter - fadeInTime;
        if (wait > 0f) yield return new WaitForSeconds(wait);

        // show the message and buttons
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, messageFadeTime))
        {
            if (messagePanel != null) messagePanel.alpha = Mathf.SmoothStep(0f, 1f, t);
            yield return null;
        }
        if (messagePanel != null) { messagePanel.alpha = 1f; messagePanel.interactable = true; messagePanel.blocksRaycasts = true; }
    }

    void Update()
    {
        if (cameraRig == null) return;
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.time - t0) / Mathf.Max(0.1f, pushTime)));
        cameraRig.position = camStart + camStartRot * Vector3.forward * (pushDistance * k);
        float sway = Mathf.Sin((Time.time - t0) * 0.6f) * swayDegrees;
        cameraRig.rotation = camStartRot * Quaternion.Euler(0f, sway, sway * 0.4f);
    }

    public void TryAgain() { StartCoroutine(FadeOutAndLoad(gameScene)); }
    public void BackToStart() { StartCoroutine(FadeOutAndLoad(startScene)); }

    IEnumerator FadeOutAndLoad(string scene)
    {
        if (messagePanel != null) messagePanel.interactable = false;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
        {
            if (blackFade != null) blackFade.alpha = t;
            yield return null;
        }
        SceneManager.LoadScene(scene);
    }
}
