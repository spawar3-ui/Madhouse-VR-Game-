using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: Tools > Madhouse > Set Up Rabbit Path
// Adds RabbitGuide to "Rabbit Holder" in the open scene and wires it up.
public static class RabbitGuideSetup
{
    [MenuItem("Tools/Madhouse/Set Up Rabbit Path")]
    static void Setup()
    {
        var holder = GameObject.Find("Rabbit Holder");
        if (holder == null)
        {
            EditorUtility.DisplayDialog("Rabbit Path", "Couldn't find a GameObject called \"Rabbit Holder\" in the open scene.", "OK");
            return;
        }

        var guide = holder.GetComponent<RabbitGuide>();
        if (guide == null) guide = Undo.AddComponent<RabbitGuide>(holder);
        Undo.RecordObject(guide, "Set Up Rabbit Path");

        if (guide.tunnelEntrance == null)
        {
            var end = GameObject.Find("End Point");
            if (end != null) guide.tunnelEntrance = end.transform;
        }
        if (guide.player == null)
        {
            var pc = Object.FindFirstObjectByType<PlayerController>();
            if (pc != null) guide.player = pc.transform;
        }

        // The old keyframed movement on the holder would fight the script.
        var anim = holder.GetComponent<Animator>();
        if (anim != null) { Undo.RecordObject(anim, "Set Up Rabbit Path"); anim.enabled = false; }
        var runner = holder.GetComponent<RabbitRunner>();
        if (runner != null) { Undo.RecordObject(runner, "Set Up Rabbit Path"); runner.enabled = false; }

        EditorSceneManager.MarkSceneDirty(holder.scene);
        Selection.activeGameObject = holder;
        Debug.Log("Rabbit path set up on Rabbit Holder. Tunnel = " +
                  (guide.tunnelEntrance ? guide.tunnelEntrance.name : "NOT SET") +
                  ", Player = " + (guide.player ? guide.player.name : "auto-find at runtime") + ". Save the scene.");
    }
}
