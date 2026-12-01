using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: Tools > Madhouse > Set Up Rabbit Hole (Trigger, Fall, Sounds)
// - Rabbit waits for the player at "Rabbit Start Trigger", says "I'm late", hops to the tunnel and jumps in
// - Hop thump sounds for the rabbit, footsteps for the player
// - "Rabbit Hole Fall" trigger at the hole + "Fall Landing Point" at the bottom
// Safe to run again: it only fills in things that are missing.
public static class RabbitHoleSetup
{
    static readonly string[] PropPaths =
    {
        "Assets/Models 2/Pocket_Watch.fbx",
        "Assets/Models 2/Cup02.fbx",
        "Assets/Models 2/sugar bowl.fbx",
        "Assets/Models 2/pipe.fbx",
        "Assets/Level 2/TallClock.fbx",
        "Assets/Level 2/phone.fbx",
        "Assets/Level 2/Lamp.fbx",
        "Assets/Level 2/cadre_lowpoly.fbx",
        "Assets/Models/hanging_picture_frame_02_4k.fbx",
        "Assets/Models/vintage_telephone_wall_clock_4k.fbx",
        "Assets/Models/armchair2.fbx",
    };

    [MenuItem("Tools/Madhouse/Set Up Rabbit Hole (Trigger, Fall, Sounds)")]
    static void Setup()
    {
        var log = new List<string>();

        // ---------- Rabbit ----------
        var holder = GameObject.Find("Rabbit Holder");
        RabbitGuide guide = null;
        if (holder == null) log.Add("Rabbit Holder NOT found (skipped rabbit).");
        else
        {
            guide = holder.GetComponent<RabbitGuide>();
            if (guide == null) guide = Undo.AddComponent<RabbitGuide>(holder);
            Undo.RecordObject(guide, "Set Up Rabbit Hole");

            var anim = holder.GetComponent<Animator>();
            if (anim != null) { Undo.RecordObject(anim, "Set Up Rabbit Hole"); anim.enabled = false; }

            if (guide.tunnelEntrance == null)
            {
                var end = GameObject.Find("End Point");
                if (end != null) guide.tunnelEntrance = end.transform;
            }

            guide.waitForPlayer = true;
            guide.goToPlayerFirst = false;

            if (guide.startTrigger == null)
            {
                var trig = new GameObject("Rabbit Start Trigger");
                Undo.RegisterCreatedObjectUndo(trig, "Set Up Rabbit Hole");
                trig.transform.position = holder.transform.position;
                guide.startTrigger = trig.transform;
                log.Add("Created 'Rabbit Start Trigger' at the rabbit. MOVE IT to where the player should be when the rabbit starts running.");
            }

            if (guide.hopClips == null || guide.hopClips.Length == 0)
            {
                var hops = new List<AudioClip>();
                for (int i = 1; i <= 3; i++)
                {
                    var c = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/Generated/Rabbit Hop " + i + ".wav");
                    if (c != null) hops.Add(c);
                }
                guide.hopClips = hops.ToArray();
            }

            if (guide.lateClip == null)
            {
                foreach (var id in AssetDatabase.FindAssets("late t:AudioClip", new[] { "Assets/Sound" }))
                {
                    guide.lateClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(id));
                    break;
                }
            }
            log.Add(guide.lateClip != null
                ? "Rabbit voice line: " + guide.lateClip.name
                : "No \"I'm late\" clip yet: drag one into Rabbit Holder > RabbitGuide > Late Clip.");
            EditorUtility.SetDirty(guide);
        }

        // ---------- Player footsteps ----------
        var pc = Object.FindFirstObjectByType<PlayerController>();
        if (pc == null) log.Add("PlayerController NOT found (skipped footsteps).");
        else
        {
            var fs = pc.GetComponent<PlayerFootsteps>();
            if (fs == null) fs = Undo.AddComponent<PlayerFootsteps>(pc.gameObject);
            Undo.RecordObject(fs, "Set Up Rabbit Hole");
            if (fs.stepsLoop == null)
                fs.stepsLoop = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Mini First Person Controller/Audio/Steps.wav");
            EditorUtility.SetDirty(fs);
            log.Add("Footsteps added to " + pc.name + ".");
        }

        // ---------- Fall ----------
        var fall = Object.FindFirstObjectByType<RabbitHoleFall>(FindObjectsInactive.Include);
        Transform hole = guide != null ? guide.tunnelEntrance : null;
        if (hole == null) { var e = GameObject.Find("End Point"); if (e != null) hole = e.transform; }

        if (fall == null)
        {
            if (hole == null) { log.Add("No tunnel/End Point found, so the fall trigger was NOT created."); Finish(log); return; }

            var go = new GameObject("Rabbit Hole Fall");
            Undo.RegisterCreatedObjectUndo(go, "Set Up Rabbit Hole");
            go.transform.position = hole.position + Vector3.up * 3f;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(3f, 7f, 3f);
            fall = go.AddComponent<RabbitHoleFall>();
            log.Add("Created 'Rabbit Hole Fall' trigger at the hole (resize its Box Collider to fit the opening).");
        }
        Undo.RecordObject(fall, "Set Up Rabbit Hole");

        if (fall.landingPoint == null)
        {
            var lp = new GameObject("Fall Landing Point");
            Undo.RegisterCreatedObjectUndo(lp, "Set Up Rabbit Hole");
            Vector3 from = (hole != null ? hole.position : fall.transform.position) + Vector3.down * 0.5f;
            Physics.SyncTransforms();
            if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, 400f, ~0, QueryTriggerInteraction.Ignore))
            {
                lp.transform.position = hit.point;
                log.Add("Landing point placed on '" + hit.collider.name + "' " + (from.y - hit.point.y).ToString("0") + " m below the hole.");
            }
            else
            {
                lp.transform.position = from + Vector3.down * 75f;
                log.Add("No floor found under the hole, landing point put 75 m down. MOVE 'Fall Landing Point' onto your floor.");
            }
            fall.landingPoint = lp.transform;
        }

        if (fall.rabbit == null) fall.rabbit = guide;
        if (fall.windLoop == null) fall.windLoop = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/Generated/Fall Wind Loop.wav");
        if (fall.thudClip == null) fall.thudClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/Thud.flac");
        if (fall.landingClip == null) fall.landingClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Mini First Person Controller/Audio/Landing/Landing 1.wav");
        if (fall.streakMaterial == null) fall.streakMaterial = MagicTrailSetup.GetOrCreateMaterial();
        if (fall.floatingProps == null || fall.floatingProps.Length == 0)
        {
            var props = new List<GameObject>();
            foreach (var p in PropPaths)
            {
                var g = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (g != null) props.Add(g);
            }
            fall.floatingProps = props.ToArray();
        }
        EditorUtility.SetDirty(fall);

        Selection.activeGameObject = fall.gameObject;
        Finish(log);
    }

    static void Finish(List<string> log)
    {
        EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("[Rabbit Hole Setup]\n- " + string.Join("\n- ", log) + "\nSave the scene (Cmd+S).");
    }
}
