using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menu: Tools > Madhouse > Add Glow To Play Button
// Uses the selected button, or finds one whose name/text says "Play" or "Start".
public static class ButtonGlowSetup
{
    const string SpritePath = "Assets/Magic Trail/ButtonGlow.png";

    [MenuItem("Tools/Madhouse/Add Glow To Play Button")]
    static void AddGlow()
    {
        Button button = FindPlayButton();
        if (button == null)
        {
            EditorUtility.DisplayDialog("Button Glow",
                "Couldn't tell which button is the Play button.\nSelect it in the Hierarchy and run this again.", "OK");
            return;
        }

        var brt = (RectTransform)button.transform;
        Transform parent = brt.parent;

        // remove an old glow for this button
        if (parent != null)
            foreach (var old in parent.GetComponentsInChildren<ButtonGlow>(true))
                if (old.button == brt) Undo.DestroyObjectImmediate(old.gameObject);

        var go = new GameObject(button.name + " Glow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ButtonGlow));
        Undo.RegisterCreatedObjectUndo(go, "Add Button Glow");
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.SetSiblingIndex(brt.GetSiblingIndex());   // just behind the button

        var img = go.GetComponent<Image>();
        img.sprite = GetOrCreateSprite();
        img.type = Image.Type.Sliced;
        img.raycastTarget = false;
        img.color = new Color(1f, 0.82f, 0.4f, 0.8f);

        var glow = go.GetComponent<ButtonGlow>();
        glow.button = brt;

        // place it now so it looks right in the editor too
        rt.anchorMin = brt.anchorMin; rt.anchorMax = brt.anchorMax; rt.pivot = brt.pivot;
        rt.sizeDelta = brt.sizeDelta + Vector2.one * (glow.padding * 2f);
        rt.anchoredPosition = brt.anchoredPosition + (brt.pivot * 2f - Vector2.one) * glow.padding;
        rt.localScale = brt.localScale;

        EditorSceneManager.MarkSceneDirty(button.gameObject.scene);
        Selection.activeGameObject = go;
        Debug.Log("[ButtonGlow] Added a glow behind '" + button.name + "'. Save the scene (Cmd+S).");
    }

    internal static Button FindPlayButton()
    {
        if (Selection.activeGameObject != null)
        {
            var sel = Selection.activeGameObject.GetComponentInParent<Button>();
            if (sel != null) return sel;
        }

        var all = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var b in all)
            if (LooksLikePlay(b.name)) return b;
        foreach (var b in all)
        {
            var tmp = b.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (tmp != null && LooksLikePlay(tmp.text)) return b;
            var txt = b.GetComponentInChildren<Text>(true);
            if (txt != null && LooksLikePlay(txt.text)) return b;
        }
        return all.Length == 1 ? all[0] : null;
    }

    static bool LooksLikePlay(string s)
    {
        if (string.IsNullOrEmpty(s)) return false;
        s = s.ToLowerInvariant();
        return s.Contains("play") || s.Contains("start") || s.Contains("begin");
    }

    // Soft rounded glow, 9-sliced so it fits any button shape.
    static Sprite GetOrCreateSprite()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        if (existing != null) return existing;

        if (!AssetDatabase.IsValidFolder("Assets/Magic Trail"))
            AssetDatabase.CreateFolder("Assets", "Magic Trail");

        const int size = 128, border = 56, radius = 14;
        const float softness = 22f;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float inner = border - 8;   // edge of the "button" inside the glow
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // distance from a rounded rectangle occupying the centre
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - inner - radius), 0f);
                float dy = Mathf.Max(Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - inner - radius), 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy) - radius;   // <0 inside
                float a = d <= 0f ? 1f : Mathf.Exp(-(d * d) / (2f * (softness * 0.45f) * (softness * 0.45f)));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(SpritePath);

        var imp = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.spriteBorder = new Vector4(border, border, border, border);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
    }
}
