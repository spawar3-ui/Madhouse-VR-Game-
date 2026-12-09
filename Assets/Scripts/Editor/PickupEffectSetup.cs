using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

// Menu: Tools > Madhouse > Add Pow Effect To Item Pickups
// CFX4 Hit Pow uses old built-in particle shaders that HDRP can't draw (they'd show pink).
// This makes an HDRP copy of the effect (original untouched) using the HDRP Particle Unlit
// sample shader, then assigns it to every ItemPickup (Teacup, Pocket Watch, Sugar Bowl).
public static class PickupEffectSetup
{
    const string SourcePrefab = "Assets/JMO Assets/Cartoon FX (legacy)/CFX4 Prefabs/Misc/CFX4 Hit Pow.prefab";
    const string Folder = "Assets/Magic Trail";
    const string OutPrefab = Folder + "/CFX4 Hit Pow HDRP.prefab";
    const string ParticleShader = "Assets/Samples/High Definition Render Pipeline/17.3.0/Particle System Shader Samples/Shaders/ParticleUnlit.shadergraph";
    const string TexProp = "Texture2D_23DD87FD";

    [MenuItem("Tools/Madhouse/Add Pow Effect To Item Pickups")]
    static void Setup()
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ParticleShader);
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefab);
        if (shader == null || src == null)
        {
            EditorUtility.DisplayDialog("Pow Effect", "Couldn't find " + (shader == null ? ParticleShader : SourcePrefab), "OK");
            return;
        }
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Magic Trail");

        // Build the HDRP copy of the prefab
        var temp = (GameObject)PrefabUtility.InstantiatePrefab(src);
        PrefabUtility.UnpackPrefabInstance(temp, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        temp.name = "CFX4 Hit Pow HDRP";
        foreach (var r in temp.GetComponentsInChildren<ParticleSystemRenderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null) mats[i] = ConvertMaterial(mats[i], shader);
            r.sharedMaterials = mats;
        }
        var prefab = PrefabUtility.SaveAsPrefabAsset(temp, OutPrefab);
        Object.DestroyImmediate(temp);

        // Assign to every ItemPickup in the open scene
        int n = 0;
        foreach (var item in Object.FindObjectsByType<ItemPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(item, "Add Pow Effect");
            item.pickupEffect = prefab;
            EditorUtility.SetDirty(item);
            n++;
        }
        EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[PickupEffect] Made '" + OutPrefab + "' (HDRP) and gave it to " + n + " item(s). Save the scene (Cmd+S).");
    }

    static Material ConvertMaterial(Material legacy, Shader shader)
    {
        string path = Folder + "/" + legacy.name + " HDRP.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = mat == null;
        if (isNew) mat = new Material(shader);

        Texture tex = legacy.HasProperty("_MainTex") ? legacy.GetTexture("_MainTex") : null;
        mat.SetTexture(TexProp, tex);
        if (legacy.HasProperty("_MainTex"))
        {
            mat.SetTextureScale(TexProp, legacy.GetTextureScale("_MainTex"));
            mat.SetTextureOffset(TexProp, legacy.GetTextureOffset("_MainTex"));
        }

        bool additive = legacy.name.Contains("ADD") || legacy.shader.name.ToLower().Contains("additive");
        mat.SetFloat("_SurfaceType", 1f);
        mat.SetFloat("_BlendMode", additive ? 1f : 0f);   // 1 = Additive, 0 = Alpha
        HDMaterial.ValidateMaterial(mat);

        if (isNew) AssetDatabase.CreateAsset(mat, path);
        else EditorUtility.SetDirty(mat);
        return mat;
    }
}
