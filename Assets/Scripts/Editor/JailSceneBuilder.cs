using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu: Tools > Madhouse > Create Jail Scene
// Builds "Assets/Jail Scene.unity": a dim stone cell seen from inside, iron bars, the Queen's
// card guards standing outside under a red light, and a message with Try Again / Start Screen.
// Adds it to Build Settings. Running it again rebuilds the scene from scratch.
public static class JailSceneBuilder
{
    const string ScenePath = "Assets/Jail Scene.unity";
    const string Folder = "Assets/Jail Scene";
    const string CardPrefab = "Assets/Prefabs/Cube (1) 1.prefab";
    const string WallMat = "Assets/Prefabs/Wall_Base.mat";
    const string GlowSprite = "Assets/Magic Trail/ButtonGlow.png";

    static readonly Color Gold = new Color(0.95f, 0.76f, 0.31f);
    static readonly Color Cream = new Color(0.97f, 0.94f, 0.88f);
    static readonly Color Ink = new Color(0.07f, 0.05f, 0.17f);

    [MenuItem("Tools/Madhouse/Create Jail Scene")]
    static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (System.IO.File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog("Jail Scene", "Jail Scene already exists. Rebuild it from scratch?", "Rebuild", "Cancel"))
            return;
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Jail Scene");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---------- materials ----------
        Material wall = AssetDatabase.LoadAssetAtPath<Material>(WallMat);
        if (wall == null) wall = LitMat("Jail Wall", new Color(0.22f, 0.2f, 0.24f), 0f, 0.2f);
        Material floor = LitMat("Jail Floor", new Color(0.13f, 0.11f, 0.15f), 0f, 0.3f);
        Material iron = LitMat("Jail Iron", new Color(0.09f, 0.09f, 0.1f), 1f, 0.55f);

        // ---------- the cell ----------
        var room = new GameObject("Dungeon").transform;
        Box("Floor", new Vector3(0, -0.1f, 2.5f), new Vector3(18, 0.2f, 18), floor, room);
        Box("Cell Back Wall", new Vector3(0, 2.2f, -3.2f), new Vector3(6.8f, 4.4f, 0.4f), wall, room);
        Box("Cell Left Wall", new Vector3(-3.2f, 2.2f, -0.6f), new Vector3(0.4f, 4.4f, 5.6f), wall, room);
        Box("Cell Right Wall", new Vector3(3.2f, 2.2f, -0.6f), new Vector3(0.4f, 4.4f, 5.6f), wall, room);
        Box("Cell Ceiling", new Vector3(0, 4.4f, -0.6f), new Vector3(6.8f, 0.2f, 5.6f), wall, room);
        // corridor outside the bars
        Box("Front Wall Left", new Vector3(-5.6f, 3f, 2.2f), new Vector3(4.8f, 6f, 0.4f), wall, room);
        Box("Front Wall Right", new Vector3(5.6f, 3f, 2.2f), new Vector3(4.8f, 6f, 0.4f), wall, room);
        Box("Above Bars", new Vector3(0, 5.2f, 2.2f), new Vector3(6.4f, 1.6f, 0.4f), wall, room);
        Box("Corridor Far Wall", new Vector3(0, 3f, 8.2f), new Vector3(18, 6f, 0.4f), wall, room);
        Box("Corridor Left Wall", new Vector3(-8.2f, 3f, 5.2f), new Vector3(0.4f, 6f, 6.4f), wall, room);
        Box("Corridor Right Wall", new Vector3(8.2f, 3f, 5.2f), new Vector3(0.4f, 6f, 6.4f), wall, room);
        Box("Corridor Ceiling", new Vector3(0, 6.1f, 5.2f), new Vector3(16.8f, 0.2f, 6.4f), wall, room);

        // ---------- iron bars ----------
        var bars = new GameObject("Bars").transform;
        for (float x = -2.95f; x <= 2.96f; x += 0.33f)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            b.name = "Bar";
            b.transform.SetParent(bars, false);
            b.transform.position = new Vector3(x, 2.2f, 2.2f);
            b.transform.localScale = new Vector3(0.07f, 2.2f, 0.07f);
            b.GetComponent<Renderer>().sharedMaterial = iron;
        }
        foreach (float y in new[] { 0.25f, 2.3f, 4.25f })
            Box("Cross Bar", new Vector3(0, y, 2.2f), new Vector3(6.2f, 0.09f, 0.09f), iron, bars);

        // ---------- card guards ----------
        Vector3 camPos = new Vector3(0, 1.6f, -1.6f);
        var guards = new GameObject("Card Guards").transform;
        var cardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CardPrefab);
        Vector3[] spots = { new Vector3(-2.3f, 0, 4.6f), new Vector3(0.4f, 0, 5.4f), new Vector3(2.7f, 0, 4.4f) };
        foreach (var s in spots)
        {
            GameObject card;
            if (cardPrefab != null)
            {
                card = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab);
                foreach (var g in card.GetComponentsInChildren<CardGuard>()) Object.DestroyImmediate(g);
                card.transform.localScale *= 2.4f;
            }
            else
            {
                card = GameObject.CreatePrimitive(PrimitiveType.Cube);
                card.transform.localScale = new Vector3(0.05f, 2.4f, 1.6f);
            }
            card.name = "Card Guard";
            card.transform.SetParent(guards, true);
            Vector3 flat = camPos - s; flat.y = 0f;
            card.transform.rotation = Quaternion.LookRotation(flat.normalized) * Quaternion.Euler(0f, 90f, 0f)
                                      * Quaternion.Euler(0f, Random.Range(-8f, 8f), 0f);
            var r = card.GetComponentInChildren<Renderer>();
            float half = r != null ? r.bounds.extents.y : 1.2f;
            card.transform.position = s + Vector3.up * (half + 0.02f);
        }

        // ---------- lights ----------
        var lights = new GameObject("Lights").transform;
        Light(lights, "Cell Lantern", LightType.Point, new Vector3(2.3f, 3.6f, -2.5f), Quaternion.identity,
              new Color(1f, 0.68f, 0.38f), 35f, 9f);
        Light(lights, "Queen's Red Light", LightType.Spot, new Vector3(0.3f, 5.8f, 4.2f), Quaternion.Euler(80f, 0f, 0f),
              new Color(1f, 0.32f, 0.38f), 900f, 14f, 75f);
        Light(lights, "Torch Left", LightType.Point, new Vector3(-6.5f, 3.2f, 7.6f), Quaternion.identity,
              new Color(1f, 0.6f, 0.3f), 60f, 8f);
        Light(lights, "Torch Right", LightType.Point, new Vector3(6.5f, 3.2f, 7.6f), Quaternion.identity,
              new Color(1f, 0.6f, 0.3f), 60f, 8f);

        // ---------- atmosphere ----------
        var volGO = new GameObject("Jail Volume");
        var vol = volGO.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = MakeProfile();

        // ---------- camera ----------
        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.05f;
        camGO.AddComponent<AudioListener>();
        camGO.AddComponent<HDAdditionalCameraData>();
        camGO.transform.position = camPos;
        camGO.transform.rotation = Quaternion.LookRotation(new Vector3(0, 1.5f, 5.5f) - camPos);

        // ---------- UI ----------
        var director = new GameObject("Jail Director").AddComponent<JailScreen>();
        director.cameraRig = camGO.transform;
        BuildUI(director, "Caught by the Queen’s cards!", "Off to the dungeon you go… for the rest of your days.", "Try Again", "Start Screen", Color.black);

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuild(ScenePath);
        Debug.Log("[JailScene] Built and saved '" + ScenePath + "' and added it to Build Settings.");
    }

    internal static void BuildUI(JailScreen director, string title, string subtitle, string buttonA, string buttonB, Color fadeColor)
    {
        var canvasGO = new GameObject("Jail UI");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        // message panel
        var panel = UIObject("Message", canvasGO.transform);
        Stretch(panel);
        var group = panel.gameObject.AddComponent<CanvasGroup>();
        director.messagePanel = group;

        // soft dark band behind the text so it reads over the scene
        var band = UIObject("Top Shade", panel);
        band.anchorMin = new Vector2(0, 1); band.anchorMax = new Vector2(1, 1); band.pivot = new Vector2(0.5f, 1);
        band.sizeDelta = new Vector2(0, 420); band.anchoredPosition = Vector2.zero;
        var bandImg = band.gameObject.AddComponent<Image>();
        bandImg.color = new Color(0.03f, 0.02f, 0.08f, 0.7f);
        bandImg.raycastTarget = false;

        Text(panel, "Title", title, 92, Gold, FontStyles.Bold, new Vector2(0, -110), new Vector2(1700, 130));
        Text(panel, "Subtitle", subtitle, 42, Cream, FontStyles.Italic,
             new Vector2(0, -250), new Vector2(1600, 80));

        var tryBtn = MakeButton(panel, buttonA, new Vector2(-230, 140));
        var startBtn = MakeButton(panel, buttonB, new Vector2(230, 140));
        UnityEventTools.AddPersistentListener(tryBtn.onClick, director.TryAgain);
        UnityEventTools.AddPersistentListener(startBtn.onClick, director.BackToStart);

        // black fade on top of everything
        var fade = UIObject("Black Fade", canvasGO.transform);
        Stretch(fade);
        var fadeImg = fade.gameObject.AddComponent<Image>();
        fadeImg.color = fadeColor;
        fadeImg.raycastTarget = false;
        var fadeGroup = fade.gameObject.AddComponent<CanvasGroup>();
        fadeGroup.blocksRaycasts = false;
        fadeGroup.interactable = false;
        director.blackFade = fadeGroup;
    }

    static Button MakeButton(RectTransform parent, string label, Vector2 pos)
    {
        var glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GlowSprite);
        var rt = UIObject(label + " Button", parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0); rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(380, 92);

        if (glowSprite != null)
        {
            var g = UIObject(label + " Glow", parent);
            g.SetSiblingIndex(rt.GetSiblingIndex());
            var gi = g.gameObject.AddComponent<Image>();
            gi.sprite = glowSprite; gi.type = Image.Type.Sliced; gi.raycastTarget = false;
            var bg = g.gameObject.AddComponent<ButtonGlow>();
            bg.button = rt;
            g.anchorMin = rt.anchorMin; g.anchorMax = rt.anchorMax; g.pivot = rt.pivot;
            g.sizeDelta = rt.sizeDelta + Vector2.one * (bg.padding * 2f);
            g.anchoredPosition = pos;
        }

        var img = rt.gameObject.AddComponent<Image>();
        img.color = Gold;
        var btn = rt.gameObject.AddComponent<Button>();
        var colors = btn.colors;
        colors.highlightedColor = new Color(1f, 0.9f, 0.6f);
        colors.pressedColor = new Color(0.8f, 0.6f, 0.25f);
        btn.colors = colors;

        var t = Text(rt, "Label", label, 40, Ink, FontStyles.Bold, Vector2.zero, Vector2.zero);
        Stretch(t.rectTransform);
        return btn;
    }

    static TextMeshProUGUI Text(RectTransform parent, string name, string text, float size, Color color,
                                FontStyles style, Vector2 pos, Vector2 boxSize)
    {
        var rt = UIObject(name, parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1); rt.pivot = new Vector2(0.5f, 1);
        rt.anchoredPosition = pos; rt.sizeDelta = boxSize;
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text; tmp.fontSize = size; tmp.color = color; tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center; tmp.raycastTarget = false;
        return tmp;
    }

    static RectTransform UIObject(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    internal static GameObject Box(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    // intensity is in candela (HDRP's internal unit for point and spot lights)
    internal static void Light(Transform parent, string name, LightType type, Vector3 pos, Quaternion rot, Color color,
                      float candela, float range, float spotAngle = 60f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = rot;
        var hd = go.AddHDLight(type);
        var l = go.GetComponent<Light>();
        l.color = color;
        l.intensity = candela;
        l.range = range;
        if (type == LightType.Spot) { l.spotAngle = spotAngle; l.innerSpotAngle = spotAngle * 0.5f; }
        l.shadows = LightShadows.Soft;
    }

    internal static Material LitMat(string name, Color color, float metallic, float smoothness)
    {
        string path = Folder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("HDRP/Lit"));
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smoothness);
        HDMaterial.ValidateMaterial(m);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static VolumeProfile MakeProfile()
    {
        string path = Folder + "/Jail Volume Profile.asset";
        var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (existing != null) return existing;

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);

        // no sky: the dungeon is lit only by its own lights
        var env = profile.Add<VisualEnvironment>(true);
        env.skyType.Override(0);

        var exposure = profile.Add<Exposure>(true);
        exposure.mode.Override(ExposureMode.Automatic);
        exposure.limitMin.Override(-2f);
        exposure.limitMax.Override(9f);

        var fog = profile.Add<Fog>(true);
        fog.enabled.Override(true);
        fog.meanFreePath.Override(20f);
        fog.enableVolumetricFog.Override(true);

        foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    internal static void AddToBuild(string scenePath)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(s => s.path == scenePath)) list.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
