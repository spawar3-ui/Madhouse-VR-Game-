using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Fades the whole screen to a colour, then loads a scene. Survives the scene change for one frame.
public class SceneFader : MonoBehaviour
{
    public static void FadeAndLoad(string scene, Color color, float seconds)
    {
        var go = new GameObject("SceneFader");
        DontDestroyOnLoad(go);
        var f = go.AddComponent<SceneFader>();
        f.StartCoroutine(f.Run(scene, color, seconds));
    }

    IEnumerator Run(string scene, Color color, float seconds)
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var img = new GameObject("Fade", typeof(RectTransform)).AddComponent<Image>();
        img.transform.SetParent(transform, false);
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        img.raycastTarget = false;

        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.05f, seconds))
        {
            img.color = new Color(color.r, color.g, color.b, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        img.color = new Color(color.r, color.g, color.b, 1f);
        yield return new WaitForSecondsRealtime(0.25f);

        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
        yield return null;          // the new scene's own fade takes over from here
        Destroy(gameObject);
    }
}
