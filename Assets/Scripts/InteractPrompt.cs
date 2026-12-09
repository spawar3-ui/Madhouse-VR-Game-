using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One shared on-screen prompt near the bottom of the screen ("Press E to pick up the Teacup").
// Any script can show it; only the script that showed it can hide it again.
// Builds its own UI the first time it's used, so nothing needs setting up in the scene.
public static class InteractPrompt
{
    static GameObject canvasGO;
    static TextMeshProUGUI label;
    static RectTransform panel;
    static Object owner;

    public static readonly string Key = "<color=#F2C14E><b>E</b></color>";

    public static void Show(Object who, string text)
    {
        if (canvasGO == null) Build();
        owner = who;
        label.text = text;
        // grow the panel for two-line messages
        panel.sizeDelta = new Vector2(1300f, text.Contains("\n") ? 150f : 90f);
        canvasGO.SetActive(true);
    }

    public static void Hide(Object who)
    {
        if (canvasGO == null || owner != who) return;
        owner = null;
        canvasGO.SetActive(false);
    }

    static void Build()
    {
        canvasGO = new GameObject("InteractPrompt");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 70;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var p = new GameObject("Panel", typeof(RectTransform));
        p.transform.SetParent(canvasGO.transform, false);
        panel = p.GetComponent<RectTransform>();
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f);
        panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition = new Vector2(0f, 120f);
        panel.sizeDelta = new Vector2(1300f, 90f);
        var bg = p.AddComponent<Image>();
        bg.color = new Color(0.07f, 0.04f, 0.15f, 0.8f);
        bg.raycastTarget = false;

        var t = new GameObject("Text", typeof(RectTransform));
        t.transform.SetParent(p.transform, false);
        var tr = t.GetComponent<RectTransform>();
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(30f, 10f); tr.offsetMax = new Vector2(-30f, -10f);
        label = t.AddComponent<TextMeshProUGUI>();
        label.fontSize = 40;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.97f, 0.94f, 0.88f);
        label.richText = true;
        label.raycastTarget = false;

        canvasGO.SetActive(false);
    }
}
