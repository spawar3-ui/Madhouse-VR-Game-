using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Put this on the glow Image (it sits just BEHIND the button).
// It follows the button's size/position, gently pulses, and brightens on hover.
[RequireComponent(typeof(Image))]
public class ButtonGlow : MonoBehaviour
{
    public RectTransform button;
    [Tooltip("How far the glow spreads past the button edges (pixels).")]
    public float padding = 28f;

    public Color glowColor = new Color(1f, 0.82f, 0.4f, 1f);
    [Range(0f, 1f)] public float glowStrength = 0.8f;

    [Header("Animation (off = steady glow)")]
    public bool pulse = false;
    public bool reactToHover = false;

    [Header("Pulse")]
    [Range(0f, 1f)] public float minAlpha = 0.45f;
    [Range(0f, 1f)] public float maxAlpha = 0.9f;
    public float pulseSpeed = 1.6f;
    public float pulseScale = 0.04f;

    [Header("Hover")]
    [Range(0f, 1f)] public float hoverAlpha = 1f;
    public float hoverScale = 0.08f;

    Image img;
    RectTransform rt;
    bool hovered;
    float hoverBlend;

    void Awake()
    {
        img = GetComponent<Image>();
        rt = (RectTransform)transform;
        img.raycastTarget = false;   // never block clicks on the button

        if (button != null)
        {
            // listen for hover on the button itself
            var relay = button.GetComponent<ButtonGlowHover>();
            if (relay == null) relay = button.gameObject.AddComponent<ButtonGlowHover>();
            relay.glow = this;
        }
    }

    public void SetHovered(bool value) { hovered = value; }

    void LateUpdate()
    {
        if (button != null)
        {
            img.enabled = button.gameObject.activeInHierarchy;
            rt.anchorMin = button.anchorMin;
            rt.anchorMax = button.anchorMax;
            rt.pivot = button.pivot;
            rt.sizeDelta = button.sizeDelta + Vector2.one * (padding * 2f);
            rt.anchoredPosition = button.anchoredPosition + (button.pivot * 2f - Vector2.one) * padding;
            rt.localRotation = button.localRotation;
        }

        hoverBlend = Mathf.MoveTowards(hoverBlend, (reactToHover && hovered) ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        float wave = pulse ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed * Mathf.PI) : 0f;

        float a = pulse ? Mathf.Lerp(minAlpha, maxAlpha, wave) : glowStrength;
        a = Mathf.Lerp(a, hoverAlpha, hoverBlend);
        var c = glowColor; c.a = a;
        img.color = c;

        float s = 1f + (pulse ? pulseScale * wave : 0f) + hoverScale * hoverBlend;
        Vector3 baseScale = button != null ? button.localScale : Vector3.one;
        rt.localScale = baseScale * s;
    }
}
