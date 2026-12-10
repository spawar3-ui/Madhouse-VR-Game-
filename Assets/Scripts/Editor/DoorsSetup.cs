using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: Tools > Madhouse > Connect Doors To Tea Party
// Finds every Animator in the open scene whose controller uses "Door animation" or "Door animation 2"
// (or the Animators on the objects you have selected), turns Loop Time OFF on those clips, hooks them
// up to the tea table (Trigger for gate Open), and places "Door Rays" in the doorway, pointing out of
// the room towards the table. Saves the animation assets too. Run again any time.
public static class DoorsSetup
{
    static readonly string[] ClipNames = { "Door animation", "Door animation 2" };

    [MenuItem("Tools/Madhouse/Connect Doors To Tea Party")]
    static void Setup()
    {
        var quest = Object.FindFirstObjectByType<TeaPartyQuest>(FindObjectsInactive.Include);
        if (quest == null)
        {
            EditorUtility.DisplayDialog("Doors", "Couldn't find the tea table (TeaPartyQuest on 'Trigger for gate Open') in the open scene.", "OK");
            return;
        }

        // 1. find the door animators
        var doors = new List<Animator>();
        var clips = new HashSet<AnimationClip>();
        foreach (var a in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (a.runtimeAnimatorController == null) continue;
            bool isDoor = false;
            foreach (var c in a.runtimeAnimatorController.animationClips)
                if (c != null && System.Array.IndexOf(ClipNames, c.name) >= 0) { isDoor = true; clips.Add(c); }
            if (isDoor) doors.Add(a);
        }
        if (doors.Count == 0)
            foreach (var go in Selection.gameObjects)
            {
                var a = go.GetComponentInParent<Animator>();
                if (a != null && !doors.Contains(a))
                {
                    doors.Add(a);
                    if (a.runtimeAnimatorController != null)
                        foreach (var c in a.runtimeAnimatorController.animationClips) if (c != null) clips.Add(c);
                }
            }
        if (doors.Count == 0)
        {
            EditorUtility.DisplayDialog("Doors",
                "Couldn't find an Animator using \"Door animation\" or \"Door animation 2\".\n\nSelect both door objects in the Hierarchy and run this again.", "OK");
            return;
        }

        // 2. play once: Loop Time off
        foreach (var clip in clips)
        {
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            if (settings.loopTime)
            {
                settings.loopTime = false;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                EditorUtility.SetDirty(clip);
            }
        }

        // 3. hook up the tea table
        Undo.RecordObject(quest, "Connect Doors");
        quest.doorAnimators = doors.ToArray();

        // 4. rays in the doorway, pointing out of the room towards the table
        var old = GameObject.Find("Door Rays");
        if (old != null) Undo.DestroyObjectImmediate(old);

        bool has = false; Bounds b = new Bounds();
        foreach (var a in doors)
            foreach (var r in a.GetComponentsInChildren<Renderer>(true))
            {
                if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
            }
        Vector3 centre = has ? b.center : doors[0].transform.position;
        Vector3 dir = quest.transform.position - centre; dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = doors[0].transform.forward;

        var raysGO = new GameObject("Door Rays");
        Undo.RegisterCreatedObjectUndo(raysGO, "Connect Doors");
        raysGO.transform.position = centre;
        raysGO.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        var rays = raysGO.AddComponent<DoorRays>();
        rays.radius = has ? Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z) * 0.6f, 0.8f, 4f) : 1.5f;
        rays.length = Mathf.Clamp(dir.magnitude * 0.8f, 6f, 20f);
        rays.beamMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Magic Trail/BeamCylinder.asset");
        rays.rayMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Magic Trail/BeamRays.mat");
        rays.sparkleMaterial = MagicTrailSetup.GetOrCreateMaterial();
        quest.doorRays = rays;
        EditorUtility.SetDirty(quest);

        AssetDatabase.SaveAssets();   // writes your door animations to disk
        EditorSceneManager.MarkSceneDirty(quest.gameObject.scene);
        Selection.activeGameObject = raysGO;

        var names = new List<string>();
        foreach (var a in doors) names.Add(a.name);
        Debug.Log("[Doors] Connected " + string.Join(", ", names) + " to the tea table. Loop turned off on " + clips.Count +
                  " clip(s). 'Door Rays' placed in the doorway (blue arrow = direction of the rays). Save the scene (Cmd+S).");
    }
}
