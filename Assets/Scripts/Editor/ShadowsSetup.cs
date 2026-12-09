using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Menu: Tools > Madhouse > Add Shadows
// - "Shadows Volume": ambient occlusion (soft shadows where things meet the ground), contact shadows,
//   micro-shadowing, and a longer shadow distance (your sample profile stopped shadows at 50 m)
// - "Room Light (Shadows)": a warm light under the chandelier in the Level 2 room that casts shadows
// - "Garden Light (Shadows)": a soft light high above the item garden (tea party, items, key) that casts shadows
// - Turns soft shadows / contact shadows on for the Sun and the room's Area Light (1)
// The sunset sky is not changed. Run again to rebuild; Undo works.
public static class ShadowsSetup
{
    const string Folder = "Assets/Lighting";
    const string ProfilePath = Folder + "/Shadows Profile.asset";

    [MenuItem("Tools/Madhouse/Add Shadows")]
    static void Setup()
    {
        var root = GameObject.Find("Shadow Lights");
        if (root != null) Undo.DestroyObjectImmediate(root);
        var oldVol = GameObject.Find("Shadows Volume");
        if (oldVol != null) Undo.DestroyObjectImmediate(oldVol);

        root = new GameObject("Shadow Lights");
        Undo.RegisterCreatedObjectUndo(root, "Add Shadows");
        string log = "";

        // ---------- volume ----------
        var volGO = new GameObject("Shadows Volume");
        Undo.RegisterCreatedObjectUndo(volGO, "Add Shadows");
        var vol = volGO.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 50f;
        vol.sharedProfile = GetProfile();

        // ---------- room: light under the chandelier ----------
        Vector3 roomPos = new Vector3(153.9f, 95.6f, -74.9f);
        var chandelier = GameObject.Find("Chandelier_02_4k");
        if (chandelier != null)
        {
            var b = GetBounds(chandelier);
            roomPos = new Vector3(b.center.x, b.min.y - 0.3f, b.center.z);
        }
        var room = JailSceneBuilderLight(root.transform, "Room Light (Shadows)", LightType.Point, roomPos, Quaternion.identity,
                                         new Color(1f, 0.78f, 0.55f), 350f, 18f);
        log += "Room light at " + roomPos.ToString("F1") + ". ";

        // ---------- item garden: soft light from high above ----------
        bool any = false;
        Bounds area = new Bounds();
        void Add(Vector3 p) { if (!any) { area = new Bounds(p, Vector3.zero); any = true; } else area.Encapsulate(p); }
        foreach (var it in Object.FindObjectsByType<ItemPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Add(it.transform.position);
        foreach (var q in Object.FindObjectsByType<TeaPartyQuest>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Add(q.transform.position);
        foreach (var k in Object.FindObjectsByType<KeyTimer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Add(k.transform.position);
        foreach (var g in Object.FindObjectsByType<GoldenKey>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Add(g.transform.position);
        if (any)
        {
            area.Expand(new Vector3(20f, 0f, 20f));
            float radius = Mathf.Max(area.extents.x, area.extents.z);
            float height = Mathf.Clamp(radius, 25f, 45f);
            Vector3 pos = new Vector3(area.center.x, area.min.y + height, area.center.z);
            float angle = Mathf.Clamp(2f * Mathf.Atan(radius / height) * Mathf.Rad2Deg, 60f, 150f);
            // about 1500 lux on the ground right below
            float candela = 1500f * height * height;
            var garden = JailSceneBuilderLight(root.transform, "Garden Light (Shadows)", LightType.Spot, pos,
                                               Quaternion.Euler(90f, 0f, 0f), new Color(0.86f, 0.8f, 1f), candela, height * 2.5f, angle);
            log += "Garden light " + height.ToString("0") + " m above the item area, covering about " + (radius * 2f).ToString("0") + " m. ";
        }
        else log += "No item garden found (no ItemPickup / TeaPartyQuest / KeyTimer), so no garden light. ";

        // ---------- existing lights ----------
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (l.transform.IsChildOf(root.transform)) continue;
            if (l.name == "Sun" || l.name == "Area Light (1)")
            {
                Undo.RecordObject(l, "Add Shadows");
                l.shadows = LightShadows.Soft;
                var hd = l.GetComponent<HDAdditionalLightData>();
                if (hd != null)
                {
                    Undo.RecordObject(hd, "Add Shadows");
                    hd.useContactShadow.useOverride = true;
                    hd.useContactShadow.@override = true;
                    EditorUtility.SetDirty(hd);
                }
                EditorUtility.SetDirty(l);
            }
        }

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("[Shadows] " + log + "Added 'Shadows Volume' (ambient occlusion, contact shadows, shadow distance 200 m). Save the scene (Cmd+S).");
    }

    static Light JailSceneBuilderLight(Transform parent, string name, LightType type, Vector3 pos, Quaternion rot,
                                       Color color, float candela, float range, float spotAngle = 60f)
    {
        JailSceneBuilder.Light(parent, name, type, pos, rot, color, candela, range, spotAngle);
        var l = parent.Find(name).GetComponent<Light>();
        var hd = l.GetComponent<HDAdditionalLightData>();
        if (hd != null)
        {
            hd.useContactShadow.useOverride = true;
            hd.useContactShadow.@override = true;
            hd.shadowResolution.useOverride = true;
            hd.shadowResolution.@override = 2048;
        }
        return l;
    }

    static Bounds GetBounds(GameObject go)
    {
        var rends = go.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rends[0].bounds;
        foreach (var r in rends) b.Encapsulate(r.bounds);
        return b;
    }

    static VolumeProfile GetProfile()
    {
        var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (existing != null) return existing;
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Lighting");

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, ProfilePath);

        var ao = profile.Add<ScreenSpaceAmbientOcclusion>(true);
        ao.intensity.Override(1.8f);
        ao.radius.Override(1.5f);
        ao.directLightingStrength.Override(0.25f);

        var contact = profile.Add<ContactShadows>(true);
        contact.enable.Override(true);
        contact.length.Override(0.4f);
        contact.opacity.Override(1f);
        contact.maxDistance.Override(60f);

        var micro = profile.Add<MicroShadowing>(true);
        micro.enable.Override(true);

        var shadows = profile.Add<HDShadowSettings>(true);
        shadows.maxShadowDistance.Override(200f);

        foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }
}
