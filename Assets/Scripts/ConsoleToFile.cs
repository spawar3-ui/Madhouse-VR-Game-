using System.IO;
using UnityEngine;

// Debug helper: while playing in the Editor, copies every Console message
// (including errors) to <project>/Logs/madhouse_play_log.txt. Safe to delete.
public static class ConsoleToFile
{
#if UNITY_EDITOR
    static string path;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        path = Path.Combine(Application.dataPath, "..", "Logs", "madhouse_play_log.txt");
        try { File.WriteAllText(path, "=== Play started " + System.DateTime.Now + " ===\n"); } catch { }
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
    }

    static void OnLog(string msg, string stack, LogType type)
    {
        try
        {
            string line = "[" + Time.time.ToString("0.0") + "s " + type + "] " + msg + "\n";
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) line += stack + "\n";
            File.AppendAllText(path, line);
        }
        catch { }
    }
#endif
}
