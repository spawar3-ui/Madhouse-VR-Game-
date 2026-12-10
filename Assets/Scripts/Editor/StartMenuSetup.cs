using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menu: Tools > Madhouse > Connect Play Button To Alice Scene
// - Adds StartMenu to the Start Screen canvas
// - Makes the Play button call StartMenu.LoadGame()
// - Puts Start Screen first and Alice in wonderland second in Build Settings
public static class StartMenuSetup
{
    static string StartScenePath => FindScene("Start Screen");
    static string GameScenePath => FindScene("Alice in wonderland");

    static string FindScene(string name)
    {
        foreach (var id in AssetDatabase.FindAssets(name + " t:Scene"))
        {
            var path = AssetDatabase.GUIDToAssetPath(id);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == name) return path;
        }
        return "Assets/" + name + ".unity";
    }

    [MenuItem("Tools/Madhouse/Connect Play Button To Alice Scene")]
    static void Connect()
    {
        var button = ButtonGlowSetup.FindPlayButton();
        if (button == null)
        {
            EditorUtility.DisplayDialog("Play Button",
                "Couldn't find the Play button. Open the Start Screen scene, select the button and run this again.", "OK");
            return;
        }

        // StartMenu lives on the canvas
        var canvas = button.GetComponentInParent<Canvas>();
        GameObject host = canvas != null ? canvas.rootCanvas.gameObject : button.gameObject;
        var menu = host.GetComponent<StartMenu>();
        if (menu == null) menu = Undo.AddComponent<StartMenu>(host);
        Undo.RecordObject(menu, "Connect Play Button");
        menu.gameScene = "Alice in wonderland";

        // wire On Click (remove any old LoadGame hook first so it isn't added twice)
        Undo.RecordObject(button, "Connect Play Button");
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            if (button.onClick.GetPersistentMethodName(i) == "LoadGame")
                UnityEventTools.RemovePersistentListener(button.onClick, i);
        UnityEventTools.AddPersistentListener(button.onClick, menu.LoadGame);
        EditorUtility.SetDirty(button);
        EditorUtility.SetDirty(menu);

        // Build Settings: Start Screen first, then the game, then anything else already there
        var list = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(StartScenePath, true),
            new EditorBuildSettingsScene(GameScenePath, true),
        };
        foreach (var s in EditorBuildSettings.scenes)
            if (s.path != StartScenePath && s.path != GameScenePath) list.Add(s);
        EditorBuildSettings.scenes = list.ToArray();

        EditorSceneManager.MarkSceneDirty(button.gameObject.scene);
        Selection.activeGameObject = button.gameObject;
        Debug.Log("[StartMenu] '" + button.name + "' now loads 'Alice in wonderland'. Build Settings: Start Screen (0), Alice in wonderland (1). Save the scene (Cmd+S).");
    }
}
