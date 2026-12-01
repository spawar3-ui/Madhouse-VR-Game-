using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

// Menu: Tools > Madhouse > Add Magic Trails To Tea Party Items
// Adds a "Magic Trail" particle effect as a CHILD of every ItemPickup in the open scene
// (Teacup, Sugar Bowl, Pocket Watch). Because it's a child, it only shows while the item
// itself is switched on by the RiddleBoard, and it disappears when the item is picked up.
// Running it again rebuilds the trails (handy after moving/rescaling an item).
public static class MagicTrailSetup
{
    const string Folder = "Assets/Magic Trail";
    const string TexPath = Folder + "/MagicSparkle.png";
    const string MatPath = Folder + "/MagicTrail.mat";
    const string ChildName = "Magic Trail";

    [MenuItem("Tools/Madhouse/Add Magic Trails To Tea Party Items")]
    static void AddTrails()
    {
        var items = Object.FindObjectsByType<ItemPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (items.Length == 0)
        {
            EditorUtility.DisplayDialog("Magic Trails", "No objects with ItemPickup found in the open scene.", "OK");
            return;
        }

        Material mat = GetOrCreateMaterial();
        string names = "";

        foreach (var item in items)
        {
            var old = item.transform.Find(ChildName);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            Bounds b = GetBounds(item.gameObject);

            var go = new GameObject(ChildName);
            Undo.RegisterCreatedObjectUndo(go, "Add Magic Trail");
            go.transform.SetParent(item.transform, false);
            go.transform.position = b.center - Vector3.up * (b.extents.y * 0.8f);   // start near the bottom
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            float radius = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z) * 1.3f, 0.15f, 1.5f);
            BuildParticles(go, mat, radius);
            names += item.itemName + " (" + item.gameObject.name + "), ";
        }

        EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[MagicTrail] Added trails to: " + names.TrimEnd(',', ' ') + ". Save the scene.");
    }

    static void BuildParticles(GameObject go, Material mat, float radius)
    {
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 2f;
        main.loop = true;
        main.prewarm = true;                       // already full when the item appears
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.07f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Local;   // ignore the item's scale
        main.maxParticles = 300;

        var emission = ps.emission;
        emission.rateOverTime = 35f;

        // A ring around the item, emitted in a spiral
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.rotation = new Vector3(90f, 0f, 0f);
        shape.radius = radius;
        shape.radiusThickness = 0.15f;
        shape.arcMode = ParticleSystemShapeMultiModeValue.Loop;
        shape.arcSpeed = 1.5f;

        // Swirl around the item while drifting upwards
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.y = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.orbitalX = new ParticleSystem.MinMaxCurve(0f);
        vel.orbitalY = new ParticleSystem.MinMaxCurve(1.6f);
        vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f);
        vel.radial = new ParticleSystem.MinMaxCurve(-0.05f);

        // Grow in, shrink out (HDRP Unlit ignores particle colour, so fading is done with size)
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.7f, 0.8f), new Keyframe(1f, 0f)));

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.15f;
        noise.frequency = 0.8f;
        noise.scrollSpeed = 0.3f;
        noise.quality = ParticleSystemNoiseQuality.Medium;

        // Little streaks behind each sparkle
        var trails = ps.trails;
        trails.enabled = true;
        trails.ratio = 0.6f;
        trails.lifetime = new ParticleSystem.MinMaxCurve(0.25f);
        trails.minVertexDistance = 0.02f;
        trails.dieWithParticles = true;
        trails.sizeAffectsWidth = true;
        trails.textureMode = ParticleSystemTrailTextureMode.Stretch;
        trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sharedMaterial = mat;
        r.trailMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;

        ps.Play(true);
    }

    internal static Material GetOrCreateMaterial()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets", "Magic Trail");

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
        if (tex == null)
        {
            const int s = 64;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(s * 0.5f, s * 0.5f)) / (s * 0.5f);
                    float glow = Mathf.Clamp01(1f - d); glow *= glow;
                    float core = Mathf.Clamp01(1f - d * 3f);
                    float a = Mathf.Max(glow, core);
                    t.SetPixel(x, y, new Color(a, a, a, a));
                }
            File.WriteAllBytes(TexPath, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(TexPath);
            var imp = (TextureImporter)AssetImporter.GetAtPath(TexPath);
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.SaveAndReimport();
            tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
        }

        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("HDRP/Unlit"));
            mat.SetTexture("_UnlitColorMap", tex);
            mat.SetColor("_UnlitColor", new Color(1f, 0.85f, 0.45f, 1f));
            HDMaterial.SetSurfaceType(mat, true);
            mat.SetFloat("_BlendMode", 1f);            // Additive
            mat.SetTexture("_EmissiveColorMap", tex);  // keeps the glow round
            HDMaterial.SetUseEmissiveIntensity(mat, true);
            HDMaterial.SetEmissiveIntensity(mat, 9f, EmissiveIntensityUnit.EV100);
            HDMaterial.SetEmissiveColor(mat, new Color(1f, 0.8f, 0.4f));
            HDMaterial.ValidateMaterial(mat);
            AssetDatabase.CreateAsset(mat, MatPath);
            AssetDatabase.SaveAssets();
        }
        return mat;
    }

    // World-space bounds from the meshes (works even while the item is switched off)
    static Bounds GetBounds(GameObject root)
    {
        bool has = false;
        var b = new Bounds(root.transform.position, Vector3.zero);

        void Add(Bounds local, Matrix4x4 m)
        {
            for (int i = 0; i < 8; i++)
            {
                var c = local.center + Vector3.Scale(local.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var w = m.MultiplyPoint3x4(c);
                if (!has) { b = new Bounds(w, Vector3.zero); has = true; }
                else b.Encapsulate(w);
            }
        }

        foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            if (mf.sharedMesh != null && mf.name != ChildName) Add(mf.sharedMesh.bounds, mf.transform.localToWorldMatrix);
        foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            Add(smr.localBounds, smr.transform.localToWorldMatrix);

        if (!has) b.extents = Vector3.one * 0.2f;
        return b;
    }
}
