using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: Tools > Madhouse > Play Animation On Key Trigger (Loop)
// On the selected character(s) (or "Standing Cheering"): adds TriggeredAnimation (looping), turns Loop Time
// ON for its clip, and adds it to the Key Trigger, so it starts when Alice walks into the key hunt.
public static class KeyTriggerAnimationSetup
{
    [MenuItem("Tools/Madhouse/Play Animation On Key Trigger (Loop)")]
    static void Setup()
    {
        var keyTimer = Object.FindFirstObjectByType<KeyTimer>(FindObjectsInactive.Include);
        if (keyTimer == null) { EditorUtility.DisplayDialog("Key Trigger", "No Key Trigger (KeyTimer) in the open scene.", "OK"); return; }

        var targets = new List<GameObject>();
        foreach (var go in Selection.gameObjects) if (go.GetComponentInChildren<Animator>() != null) targets.Add(go);
        if (targets.Count == 0) { var g = GameObject.Find("Standing Cheering"); if (g != null) targets.Add(g); }
        if (targets.Count == 0) { EditorUtility.DisplayDialog("Key Trigger", "Select the character (with an Animator) and run this again.", "OK"); return; }

        var list = new List<TriggeredAnimation>();
        if (keyTimer.animationsOnStart != null) list.AddRange(keyTimer.animationsOnStart);
        int clipsChanged = 0;

        foreach (var go in targets)
        {
            var anim = go.GetComponentInChildren<Animator>();
            var ta = go.GetComponent<TriggeredAnimation>();
            if (ta == null) ta = Undo.AddComponent<TriggeredAnimation>(go);
            Undo.RecordObject(ta, "Key Trigger Animation");
            ta.animator = anim;
            ta.loop = true;
            EditorUtility.SetDirty(ta);
            if (!list.Contains(ta)) list.Add(ta);

            // Loop Time ON
            if (anim != null && anim.runtimeAnimatorController != null)
                foreach (var clip in anim.runtimeAnimatorController.animationClips)
                {
                    if (clip == null) continue;
                    string path = AssetDatabase.GetAssetPath(clip);
                    if (AssetImporter.GetAtPath(path) is ModelImporter mi)
                    {
                        var clips = mi.clipAnimations;
                        if (clips == null || clips.Length == 0) clips = mi.defaultClipAnimations;
                        bool dirty = false;
                        foreach (var c in clips) if (!c.loopTime) { c.loopTime = true; dirty = true; }
                        if (dirty) { mi.clipAnimations = clips; mi.SaveAndReimport(); clipsChanged++; }
                    }
                    else
                    {
                        var s = AnimationUtility.GetAnimationClipSettings(clip);
                        if (!s.loopTime) { s.loopTime = true; AnimationUtility.SetAnimationClipSettings(clip, s); EditorUtility.SetDirty(clip); clipsChanged++; }
                    }
                }
        }
        list.RemoveAll(t => t == null);
        Undo.RecordObject(keyTimer, "Key Trigger Animation");
        keyTimer.animationsOnStart = list.ToArray();
        EditorUtility.SetDirty(keyTimer);
        AssetDatabase.SaveAssets();

        EditorSceneManager.MarkSceneDirty(keyTimer.gameObject.scene);
        Debug.Log("[KeyTrigger] " + targets.Count + " character(s) will start looping their animation when Alice walks into the Key Trigger (loop turned on for " + clipsChanged + " clip(s)). Save the scene (Cmd+S).");
    }
}
