using TMPro;
using UnityEngine;

// The on-screen "Ahh.. wrong way!" message used by the wrong-way cats.
// Lives on the "Cat Message UI" canvas in the Hierarchy: restyle its Panel and Text however you like.
// The cats only change the words and fade it in and out.
public class CatMessageUI : MonoBehaviour
{
    public CanvasGroup group;          // fades the whole message
    public TMP_Text label;             // the words
    public RectTransform popTarget;    // the panel, for a small pop when it appears (optional)
    public float fadeSpeed = 5f;
    public float popAmount = 0.08f;

    Object owner;
    float target;
    float t;

    void Awake()
    {
        if (group != null) { group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false; }
    }

    public void Show(Object who, string text)
    {
        owner = who;
        if (label != null) label.text = text;
        if (target < 1f) t = 0f;
        target = 1f;
    }

    public void Hide(Object who)
    {
        if (owner != who) return;
        owner = null;
        target = 0f;
    }

    void Update()
    {
        if (group == null) return;
        group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * fadeSpeed);
        if (popTarget != null)
        {
            t = Mathf.Min(1f, t + Time.unscaledDeltaTime * 3f);
            float pop = target > 0f ? 1f + popAmount * Mathf.Sin(t * Mathf.PI) : 1f;
            popTarget.localScale = Vector3.one * pop;
        }
    }
}
