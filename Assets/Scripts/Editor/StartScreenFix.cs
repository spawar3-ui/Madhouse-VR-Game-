using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menu: Tools > Madhouse > Fix Start Screen For Any Screen Size
// Run with the Start Screen scene open.
// - Canvas Scaler: Scale With Screen Size (1920 x 1080), so the Play button keeps its size and place
// - Title image: stretched to cover the whole screen, keeping its shape (edges crop a little on
//   screens that aren't the same shape as the picture) - no more gaps showing the scene behind
public static class StartScreenFix
{
    [MenuItem("Tools/Madhouse/Fix Start Screen For Any Screen Size")]
    static void Fix()
    {
        var canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) { EditorUtility.DisplayDialog("Start Screen", "Open the Start Screen scene first.", "OK"); return; }
        canvas = canvas.rootCanvas;

        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = Undo.AddComponent<CanvasScaler>(canvas.gameObject);
        Undo.RecordObject(scaler, "Fix Start Screen");
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // Screen Space - Camera with no camera behaves oddly in builds: use Overlay
        Undo.RecordObject(canvas, "Fix Start Screen");
        if (canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera == null)
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        // the full-screen picture = the biggest Image directly under the canvas
        Image bg = null; float best = 0f;
        foreach (Transform child in canvas.transform)
        {
            var img = child.GetComponent<Image>();
            if (img == null || img.sprite == null || child.GetComponent<Button>() != null) continue;
            var rt = (RectTransform)child;
            float area = Mathf.Abs(rt.rect.width * rt.localScale.x * rt.rect.height * rt.localScale.y);
            if (area > best) { best = area; bg = img; }
        }
        if (bg == null) { EditorUtility.DisplayDialog("Start Screen", "Couldn't find the title image under the canvas.", "OK"); return; }

        var brt = (RectTransform)bg.transform;
        Undo.RecordObject(brt, "Fix Start Screen");
        brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
        brt.pivot = new Vector2(0.5f, 0.5f);
        brt.anchoredPosition = Vector2.zero;
        brt.sizeDelta = Vector2.zero;
        brt.localScale = Vector3.one;
        brt.SetAsFirstSibling();                      // behind the button

        var fitter = bg.GetComponent<AspectRatioFitter>();
        if (fitter == null) fitter = Undo.AddComponent<AspectRatioFitter>(bg.gameObject);
        Undo.RecordObject(fitter, "Fix Start Screen");
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;   // cover the screen, keep the shape
        fitter.aspectRatio = bg.sprite.rect.width / bg.sprite.rect.height;

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Debug.Log("[StartScreen] '" + bg.name + "' now covers the whole screen at any resolution; Canvas Scaler set to Scale With Screen Size 1920x1080. Save (Cmd+S) and rebuild.");
    }
}
