using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: Tools > Madhouse > Set Up Mad Hatter
// On the selected object (or "Sitting And Pointing"): adds HatterIntro + an AudioSource with
// Assets/Sound/Mad hatter.mp3, turns Loop Time off on his animation, and links him to the Riddle Trigger.
public static class HatterSetup
{
    [MenuItem("Tools/Madhouse/Set Up Mad Hatter")]
    static void Setup()
    {
        GameObject go = Selection.activeGameObject != null && Selection.activeGameObject.GetComponentInChildren<Animator>() != null
            ? Selection.activeGameObject : GameObject.Find("Sitting And Pointing");
        if (go == null)
        {
            EditorUtility.DisplayDialog("Mad Hatter", "Select the Mad Hatter (Sitting And Pointing) in the Hierarchy and run this again.", "OK");
            return;
        }
        var anim = go.GetComponentInChildren<Animator>();

        var src = go.GetComponent<AudioSource>();
        if (src == null) src = Undo.AddComponent<AudioSource>(go);
        Undo.RecordObject(src, "Mad Hatter");
        src.playOnAwake = false;
        src.loop = false;

        var intro = go.GetComponent<HatterIntro>();
        if (intro == null) intro = Undo.AddComponent<HatterIntro>(go);
        Undo.RecordObject(intro, "Mad Hatter");
        intro.animator = anim;
        if (intro.voice == null) intro.voice = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/Mad hatter.mp3");
        EditorUtility.SetDirty(intro);

        // play once: Loop Time off (clips inside a model file are changed in its import settings)
        int changed = 0;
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
                    foreach (var c in clips) if (c.loopTime) { c.loopTime = false; dirty = true; }
                    if (dirty) { mi.clipAnimations = clips; mi.SaveAndReimport(); changed++; }
                }
                else
                {
                    var s = AnimationUtility.GetAnimationClipSettings(clip);
                    if (s.loopTime) { s.loopTime = false; AnimationUtility.SetAnimationClipSettings(clip, s); EditorUtility.SetDirty(clip); changed++; }
                }
            }
        AssetDatabase.SaveAssets();

        foreach (var rt in Object.FindObjectsByType<RiddleTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(rt, "Mad Hatter");
            rt.hatter = intro;
            EditorUtility.SetDirty(rt);
        }

        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
        Debug.Log("[MadHatter] Set up '" + go.name + "': voice = " + (intro.voice != null ? intro.voice.name : "NONE") +
                  ", loop turned off on " + changed + " clip(s), linked to the Riddle Trigger. Save the scene (Cmd+S).");
    }
}
