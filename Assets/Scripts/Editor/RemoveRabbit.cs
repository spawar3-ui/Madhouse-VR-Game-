using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: Tools > Madhouse > Remove Rabbit
// Deletes the white rabbit (Rabbit Holder) and its Rabbit Start Trigger from the open scene.
// The rabbit-hole fall, the light beam and everything else stay. Undo (Cmd+Z) brings it back.
public static class RemoveRabbit
{
    [MenuItem("Tools/Madhouse/Remove Rabbit")]
    static void Remove()
    {
        int removed = 0;
        foreach (var fall in Object.FindObjectsByType<RabbitHoleFall>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(fall, "Remove Rabbit");
            fall.rabbit = null;
            fall.waitForRabbit = false;
            EditorUtility.SetDirty(fall);
        }
        foreach (var guide in Object.FindObjectsByType<RabbitGuide>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (guide.startTrigger != null) { Undo.DestroyObjectImmediate(guide.startTrigger.gameObject); removed++; }
            Undo.DestroyObjectImmediate(guide.gameObject);
            removed++;
        }
        var leftover = GameObject.Find("Rabbit Start Trigger");
        if (leftover != null) { Undo.DestroyObjectImmediate(leftover); removed++; }

        EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[RemoveRabbit] Removed " + removed + " rabbit object(s). The rabbit-hole fall still works. Save the scene (Cmd+S).");
    }
}
