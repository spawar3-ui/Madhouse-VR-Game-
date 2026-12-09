using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

// Menu: Tools > Madhouse > Create Escape Scene
// Builds "Assets/Escape Scene.unity", shown when Alice finds the golden key: a path of glowing
// stepping stones through a violet mist, pillars of light on both sides, the golden key floating
// ahead, and a glowing archway at the end. The camera glides along the path, then
// "You found the golden key!" appears with Play Again / Start Screen. Run again to rebuild.
public static class EscapeSceneBuilder
{
    const string ScenePath = "Assets/Escape Scene.unity";
    const string Folder = "Assets/Escape Scene";
    const string ArchModel = "Assets/Models/dome arch.fbx";
    const string KeyModel = "Assets/Models/The Key.fbx";
    const string BeamMesh = "Assets/Magic Trail/BeamCylinder.asset";
    const string BeamMat = "Assets/Magic Trail/BeamRays.mat";

    static readonly Color Gold = new Color(1f, 0.8f, 0.42f);

    [MenuItem("Tools/Madhouse/Create Escape Scene")]
    static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (System.IO.File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog("Escape Scene", "Escape Scene already exists. Rebuild it from scratch?", "Rebuild", "Cancel"))
            return;
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Escape Scene");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---------- materials ----------
        Material ground = Lit("Escape Ground", new Color(0.06f, 0.04f, 0.13f), 0f, 0.85f);
        Material stone = Glow("Escape Path Stone", Gold, 5.5f);
        Material door = GlowUnlit("Escape Doorway", new Color(1f, 0.93f, 0.75f), 9f);
        var beamMesh = AssetDatabase.LoadAssetAtPath<Mesh>(BeamMesh);
        var beamMat = AssetDatabase.LoadAssetAtPath<Material>(BeamMat);

        // ---------- ground and path ----------
        var world = new GameObject("Dream Path").transform;
        JailSceneBuilder.Box("Ground", new Vector3(0, -0.1f, 20), new Vector3(90, 0.2f, 100), ground, world);

        const float pathEnd = 33f;
        var path = new GameObject("Path Stones").transform;
        path.SetParent(world, false);
        int i = 0;
        for (float z = 0f; z <= pathEnd; z += 1.6f, i++)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            s.name = "Stone";
            Object.DestroyImmediate(s.GetComponent<Collider>());
            s.transform.SetParent(path, false);
            float size = 1.5f + 0.25f * Mathf.Sin(i * 1.7f);
            s.transform.position = new Vector3(Mathf.Sin(i * 0.9f) * 0.35f, 0.02f, z);
            s.transform.localScale = new Vector3(size, 0.03f, size);
            s.GetComponent<Renderer>().sharedMaterial = stone;
        }

        // ---------- pillars of light ----------
        var rays = new GameObject("Light Pillars").transform;
        rays.SetParent(world, false);
        if (beamMesh != null && beamMat != null)
        {
            for (float z = 4f; z <= 28f; z += 6f)
            {
                Pillar(rays, new Vector3(-4.5f, 0f, z), 0.5f, 24f, beamMesh, beamMat);
                Pillar(rays, new Vector3(4.5f, 0f, z), 0.5f, 24f, beamMesh, beamMat);
            }
            Pillar(rays, new Vector3(0f, 0f, 38f), 2.6f, 45f, beamMesh, beamMat);   // the great beam behind the arch
        }
        else Debug.LogWarning("[EscapeScene] Light pillars skipped: run Tools > Madhouse > Add Light Beam To Tunnel once first (it makes the beam material).");

        // ---------- rising sparkles along the path ----------
        Sparkles(world, new Vector3(0, 0.1f, pathEnd * 0.5f), new Vector3(9f, 0.1f, pathEnd + 4f));

        // ---------- the archway ----------
        var arch = Place(ArchModel, "Archway", new Vector3(0, 0, 36f), 7.5f, world);
        var doorway = GameObject.CreatePrimitive(PrimitiveType.Quad);
        doorway.name = "Glowing Doorway";
        Object.DestroyImmediate(doorway.GetComponent<Collider>());
        doorway.transform.SetParent(world, false);
        doorway.transform.position = new Vector3(0, 2.6f, 36.4f);
        doorway.transform.localScale = new Vector3(3.2f, 5.2f, 1f);
        doorway.GetComponent<Renderer>().sharedMaterial = door;

        // ---------- the golden key, floating ahead ----------
        var key = Place(KeyModel, "Golden Key", new Vector3(0, 2.1f, 25f), 0.9f, world);
        if (key != null) key.AddComponent<FloatSpin>();

        // ---------- lights ----------
        var lights = new GameObject("Lights").transform;
        JailSceneBuilder.Light(lights, "Doorway Light", LightType.Point, new Vector3(0, 3.5f, 34.5f), Quaternion.identity, Gold, 500f, 22f);
        JailSceneBuilder.Light(lights, "Key Light", LightType.Point, new Vector3(0, 3.2f, 24f), Quaternion.identity, Gold, 120f, 9f);
        for (float z = 6f; z <= 30f; z += 12f)
            JailSceneBuilder.Light(lights, "Path Glow", LightType.Point, new Vector3(0, 2.5f, z), Quaternion.identity,
                                   new Color(0.85f, 0.7f, 1f), 50f, 10f);

        // ---------- atmosphere ----------
        var vol = new GameObject("Escape Volume").AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = MakeProfile();

        // ---------- camera ----------
        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.fieldOfView = 62f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 300f;
        camGO.AddComponent<AudioListener>();
        var hdCam = camGO.AddComponent<HDAdditionalCameraData>();
        hdCam.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
        hdCam.backgroundColorHDR = new Color(0.05f, 0.03f, 0.12f, 1f);
        camGO.transform.position = new Vector3(0, 1.7f, -3f);
        camGO.transform.rotation = Quaternion.LookRotation(new Vector3(0, 2.2f, 36f) - camGO.transform.position);

        // ---------- director + UI ----------
        var director = new GameObject("Escape Director").AddComponent<JailScreen>();
        director.cameraRig = camGO.transform;
        director.pushDistance = 22f;
        director.pushTime = 16f;
        director.swayDegrees = 0.6f;
        director.showMessageAfter = 4f;
        director.fadeInTime = 2.5f;
        JailSceneBuilder.BuildUI(director, "You found the golden key!",
            "The path out of Wonderland opens before you.", "Play Again", "Start Screen", new Color(1f, 0.96f, 0.88f));

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        JailSceneBuilder.AddToBuild(ScenePath);
        Debug.Log("[EscapeScene] Built and saved '" + ScenePath + "' and added it to Build Settings." +
                  (arch == null ? " (Archway model not found, so only the glowing doorway was placed.)" : ""));
    }

    static void Pillar(Transform parent, Vector3 basePos, float radius, float height, Mesh mesh, Material mat)
    {
        var go = new GameObject("Light Pillar", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.position = basePos;
        go.transform.localScale = new Vector3(radius, height, radius);
        go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
    }

    // Instantiates a model, scales it so its tallest side is `size` metres, and stands it on the ground at pos.
    static GameObject Place(string assetPath, string name, Vector3 pos, float size, Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        go.transform.SetParent(parent, true);
        go.transform.position = Vector3.zero;
        var rends = go.GetComponentsInChildren<Renderer>();
        if (rends.Length > 0)
        {
            Bounds b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            float biggest = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (biggest > 0.0001f) go.transform.localScale *= size / biggest;
            b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            Vector3 offset = go.transform.position - new Vector3(b.center.x, b.min.y, b.center.z);
            go.transform.position = pos + offset;
        }
        else go.transform.position = pos;
        return go;
    }

    static void Sparkles(Transform parent, Vector3 centre, Vector3 box)
    {
        var go = new GameObject("Rising Sparkles");
        go.transform.SetParent(parent, false);
        go.transform.position = centre;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.prewarm = true; main.playOnAwake = true;
        main.duration = 5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.maxParticles = 800;
        var em = ps.emission; em.rateOverTime = 70f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = box;
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
        vel.y = new ParticleSystem.MinMaxCurve(0.35f, 0.9f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.8f, 0.7f), new Keyframe(1f, 0f)));
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.2f; noise.frequency = 0.5f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = MagicTrailSetup.GetOrCreateMaterial();
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        ps.Play();
    }

    static Material Lit(string name, Color color, float metallic, float smoothness)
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

    // Lit material that also glows (the path stones)
    static Material Glow(string name, Color color, float ev100)
    {
        string path = Folder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("HDRP/Lit"));
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", 0.6f);
        HDMaterial.SetUseEmissiveIntensity(m, true);
        HDMaterial.SetEmissiveIntensity(m, ev100, EmissiveIntensityUnit.EV100);
        HDMaterial.SetEmissiveColor(m, color);
        HDMaterial.ValidateMaterial(m);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // Bright unlit glow (the doorway inside the arch)
    static Material GlowUnlit(string name, Color color, float ev100)
    {
        string path = Folder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("HDRP/Unlit"));
        m.SetColor("_UnlitColor", color);
        m.SetFloat("_DoubleSidedEnable", 1f);
        HDMaterial.SetUseEmissiveIntensity(m, true);
        HDMaterial.SetEmissiveIntensity(m, ev100, EmissiveIntensityUnit.EV100);
        HDMaterial.SetEmissiveColor(m, color);
        HDMaterial.ValidateMaterial(m);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static VolumeProfile MakeProfile()
    {
        string path = Folder + "/Escape Volume Profile.asset";
        var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (existing != null) return existing;

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);

        var env = profile.Add<VisualEnvironment>(true);
        env.skyType.Override(0);                       // no sky: a dreamy void

        var exposure = profile.Add<Exposure>(true);
        exposure.mode.Override(ExposureMode.Automatic);
        exposure.limitMin.Override(-2f);
        exposure.limitMax.Override(9f);

        var fog = profile.Add<Fog>(true);
        fog.enabled.Override(true);
        fog.colorMode.Override(FogColorMode.ConstantColor);
        fog.color.Override(new Color(0.32f, 0.2f, 0.55f));
        fog.meanFreePath.Override(35f);
        fog.enableVolumetricFog.Override(true);
        fog.albedo.Override(new Color(0.85f, 0.75f, 1f));

        foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }
}
