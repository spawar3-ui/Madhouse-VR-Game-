using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menu: Tools > Madhouse > Make Wrong-Way Cat
// Adds WrongWayCat and an AudioSource (for the meow) to the selected cat(s), or to "Cat animation"
// if nothing is selected, and creates the "Cat Message UI" canvas in the Hierarchy if it isn't there.
// Restyle the message under Cat Message UI > Panel / Text. Duplicate the cat (Cmd+D) for more spots.
public static class WrongWayCatSetup
{
    [MenuItem("Tools/Madhouse/Make Wrong-Way Cat")]
    static void Setup()
    {
        var targets = new System.Collections.Generic.List<GameObject>();
        foreach (var go in Selection.gameObjects)
            if (go.GetComponent<CatMessageUI>() == null && go.GetComponentInParent<Canvas>() == null) targets.Add(go);
        if (targets.Count == 0)
        {
            var cat = GameObject.Find("Cat animation");
            if (cat != null) targets.Add(cat);
        }

        var ui = Object.FindFirstObjectByType<CatMessageUI>(FindObjectsInactive.Include);
        if (ui == null) ui = BuildUI();

        foreach (var go in targets)
        {
            var src = go.GetComponent<AudioSource>();
            if (src == null) src = Undo.AddComponent<AudioSource>(go);
            Undo.RecordObject(src, "Wrong-Way Cat");
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 1f;
            src.maxDistance = 20f;

            var cat = go.GetComponent<WrongWayCat>();
            if (cat == null) cat = Undo.AddComponent<WrongWayCat>(go);
            Undo.RecordObject(cat, "Wrong-Way Cat");
            cat.messageUI = ui;
            EditorUtility.SetDirty(cat);
            EditorUtility.SetDirty(src);

            // remove any old world-space speech bubble left from the earlier version
            var oldBubble = go.transform.Find("Speech Bubble");
            if (oldBubble != null) Undo.DestroyObjectImmediate(oldBubble.gameObject);
        }

        EditorSceneManager.MarkAllScenesDirty();
        Selection.activeGameObject = ui.gameObject;
        Debug.Log("[WrongWayCat] Set up " + targets.Count + " cat(s) and the 'Cat Message UI' (selected). " +
                  "Restyle it under Cat Message UI > Panel / Text, add your meow to each cat's AudioSource, then save (Cmd+S).");
    }

    static CatMessageUI BuildUI()
    {
        var canvasGO = new GameObject("Cat Message UI", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Cat Message UI");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 65;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var group = canvasGO.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        var panelGO = new GameObject("Panel", typeof(RectTransform));
        panelGO.transform.SetParent(canvasGO.transform, false);
        var panel = (RectTransform)panelGO.transform;
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 1f);
        panel.pivot = new Vector2(0.5f, 1f);
        panel.anchoredPosition = new Vector2(0f, -150f);
        panel.sizeDelta = new Vector2(1000f, 170f);
        var bg = panelGO.AddComponent<Image>();
        bg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.07f, 0.04f, 0.15f, 0.85f);
        bg.raycastTarget = false;

        var textGO = new GameObject("Text", typeof(RectTransform));
        textGO.transform.SetParent(panel, false);
        var tr = (RectTransform)textGO.transform;
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(30f, 15f); tr.offsetMax = new Vector2(-30f, -15f);
        var tmp = textGO.AddComponent<TextMeshProUGUI>();
        tmp.text = "Ahh.. wrong way!";
        tmp.fontSize = 72;
        tmp.fontStyle = FontStyles.Bold | FontStyles.Italic;
        tmp.color = new Color(0.97f, 0.78f, 0.35f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        var ui = canvasGO.AddComponent<CatMessageUI>();
        ui.group = group;
        ui.label = tmp;
        ui.popTarget = panel;
        return ui;
    }
}
