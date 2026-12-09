using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

// Menu: Tools > Madhouse > Add Light Beam To Tunnel
// Finds the tunnel ("pipe", or the selected object), measures its opening, and builds a tall
// column of glowing rays + rising sparkles coming out of the top. Run again to rebuild.
public static class TunnelBeamSetup
{
    const string Folder = "Assets/Magic Trail";
    const string TexPath = Folder + "/BeamRays.png";
    const string MatPath = Folder + "/BeamRays.mat";
    const string MeshPath = Folder + "/BeamCylinder.asset";
    const string BeamName = "Tunnel Light Beam";

    [MenuItem("Tools/Madhouse/Add Light Beam To Tunnel")]
    static void AddBeam()
    {
        GameObject tunnel = Selection.activeGameObject;
        if (tunnel == null || tunnel.GetComponentInChildren<Renderer>() == null) tunnel = GameObject.Find("pipe");
        if (tunnel == null)
        {
            EditorUtility.DisplayDialog("Light Beam", "Couldn't find the tunnel. Select the tunnel/pipe object and run this again.", "OK");
            return;
        }

        var rends = tunnel.GetComponentsInChildren<Renderer>();
        Bounds b = rends[0].bounds;
        foreach (var r in rends) b.Encapsulate(r.bounds);
        float radius = Mathf.Max(0.3f, (b.extents.x + b.extents.z) * 0.5f * 0.95f);
        Vector3 bottom = new Vector3(b.center.x, b.max.y - 1f, b.center.z);
        float height = 45f;

        var old = GameObject.Find(BeamName);
        if (old != null) Undo.DestroyObjectImmediate(old);

        Mesh mesh = GetOrCreateMesh();
        Material mat = GetOrCreateMaterial();

        var root = new GameObject(BeamName);
        Undo.RegisterCreatedObjectUndo(root, "Add Light Beam");
        root.transform.position = bottom;
        var beam = root.AddComponent<TunnelBeam>();
        beam.fall = Object.FindFirstObjectByType<RabbitHoleFall>(FindObjectsInactive.Include);

        beam.outerRays = MakeLayer(root.transform, "Outer Rays", mesh, mat, radius, height);
        beam.innerRays = MakeLayer(root.transform, "Inner Rays", mesh, mat, radius * 0.7f, height * 0.85f);
        beam.innerRays.localRotation = Quaternion.Euler(0f, 137f, 0f);

        MakeSparkles(root.transform, radius, height);

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("[TunnelBeam] Built a light beam on '" + tunnel.name + "': radius " + radius.ToString("0.0") +
                  " m, starting at y " + bottom.y.ToString("0.0") + ", " + height + " m tall. Save the scene (Cmd+S).");
    }

    static Transform MakeLayer(Transform parent, string name, Mesh mesh, Material mat, float radius, float height)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localScale = new Vector3(radius, height, radius);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go.transform;
    }

    static void MakeSparkles(Transform parent, float radius, float height)
    {
        var mat = MagicTrailSetup.GetOrCreateMaterial();
        var go = new GameObject("Rising Sparkles");
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true; main.prewarm = true; main.playOnAwake = true;
        main.duration = 5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.18f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.maxParticles = 500;

        var em = ps.emission; em.rateOverTime = Mathf.Clamp(radius * 15f, 15f, 80f);

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.rotation = new Vector3(90f, 0f, 0f);
        shape.radius = radius * 0.9f;
        shape.radiusThickness = 1f;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        float rise = height / 8f;
        vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.y = new ParticleSystem.MinMaxCurve(rise * 0.6f, rise * 1.1f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.orbitalY = new ParticleSystem.MinMaxCurve(0.3f);

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.1f, 1f), new Keyframe(0.75f, 0.7f), new Keyframe(1f, 0f)));

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        ps.Play();
    }

    // Open cylinder: radius 1, height 1, base at y = 0. UVs: u around, v up.
    static Mesh GetOrCreateMesh()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        if (existing != null) return existing;
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Magic Trail");

        const int seg = 48;
        var verts = new Vector3[(seg + 1) * 2];
        var uvs = new Vector2[verts.Length];
        var normals = new Vector3[verts.Length];
        var tris = new int[seg * 6];
        for (int i = 0; i <= seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            var n = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            verts[i * 2] = n; verts[i * 2 + 1] = n + Vector3.up;
            uvs[i * 2] = new Vector2(i / (float)seg * 3f, 0f); uvs[i * 2 + 1] = new Vector2(i / (float)seg * 3f, 1f);
            normals[i * 2] = normals[i * 2 + 1] = n;
        }
        for (int i = 0; i < seg; i++)
        {
            int k = i * 6, v = i * 2;
            tris[k] = v; tris[k + 1] = v + 1; tris[k + 2] = v + 2;
            tris[k + 3] = v + 2; tris[k + 4] = v + 1; tris[k + 5] = v + 3;
        }
        var mesh = new Mesh { name = "BeamCylinder", vertices = verts, uv = uvs, normals = normals, triangles = tris };
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, MeshPath);
        return mesh;
    }

    // Vertical light streaks that fade towards the top.
    static Material GetOrCreateMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat != null) return mat;
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Magic Trail");

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
        if (tex == null)
        {
            const int w = 256, h = 128;
            var rng = new System.Random(11);
            var col = new float[w];
            for (int s = 0; s < 22; s++)               // random soft streaks
            {
                float c = (float)rng.NextDouble() * w, width = 2f + (float)rng.NextDouble() * 10f, str = 0.4f + (float)rng.NextDouble() * 0.6f;
                for (int x = 0; x < w; x++)
                {
                    float d = Mathf.Abs(x - c); d = Mathf.Min(d, w - d);
                    col[x] += str * Mathf.Exp(-(d * d) / (2f * width * width));
                }
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                float fade = Mathf.Pow(1f - v, 1.6f) * Mathf.SmoothStep(0f, 1f, v / 0.04f);
                for (int x = 0; x < w; x++)
                {
                    float a = Mathf.Clamp01((0.25f + col[x] * 0.75f) * fade);
                    t.SetPixel(x, y, new Color(a, a, a, a));
                }
            }
            File.WriteAllBytes(TexPath, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(TexPath);
            var imp = (TextureImporter)AssetImporter.GetAtPath(TexPath);
            imp.alphaIsTransparency = true;
            imp.wrapModeU = TextureWrapMode.Repeat;
            imp.wrapModeV = TextureWrapMode.Clamp;
            imp.SaveAndReimport();
            tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
        }

        mat = new Material(Shader.Find("HDRP/Unlit"));
        mat.SetTexture("_UnlitColorMap", tex);
        mat.SetColor("_UnlitColor", new Color(1f, 0.9f, 0.6f, 1f));
        HDMaterial.SetSurfaceType(mat, true);
        mat.SetFloat("_BlendMode", 1f);              // Additive
        mat.SetFloat("_DoubleSidedEnable", 1f);      // visible from inside and outside
        mat.SetTexture("_EmissiveColorMap", tex);
        HDMaterial.SetUseEmissiveIntensity(mat, true);
        HDMaterial.SetEmissiveIntensity(mat, 8f, EmissiveIntensityUnit.EV100);
        HDMaterial.SetEmissiveColor(mat, new Color(1f, 0.85f, 0.55f));
        HDMaterial.ValidateMaterial(mat);
        AssetDatabase.CreateAsset(mat, MatPath);
        AssetDatabase.SaveAssets();
        return mat;
    }
}
