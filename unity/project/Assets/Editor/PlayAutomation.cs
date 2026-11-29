// PlayAutomation.cs — EDITOR-ONLY test tooling. File-flag state machine that drives
// the GUI editor for the recorded Synesthesia test run. Fully file-driven so domain
// reloads (entering/exiting Play mode) cannot lose state. Flags live in the project
// root: run-automation.flag (arm), layout-ready.txt, go-play.txt, play-entered.txt,
// showcase-done.txt (written by PulseShowcase), automation-done.txt.
// This file is test infrastructure, not game code.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class PlayAutomation
{
    const string ScenePath = "Assets/Scenes/TestScene.unity";
    static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
    static string Flag(string name) => Path.Combine(Root, name);
    static bool Exists(string name) => File.Exists(Flag(name));
    static double layoutAt = -1;

    static PlayAutomation()
    {
        EditorApplication.update += Update;
    }

    static void Update()
    {
        try { Tick(); }
        catch (Exception ex) { Debug.LogError("[PlayAutomation] " + ex); }
    }

    static void Tick()
    {
        if (!Exists("run-automation.flag")) return;

        bool done = Exists("showcase-done.txt");

        // 1) Layout: open the scene, maximize the Game view.
        if (!Exists("layout-ready.txt"))
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (EditorSceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath);
            var gvType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if (gvType != null)
            {
                var gv = EditorWindow.GetWindow(gvType);
                gv.maximized = true;
                gv.Focus();
            }
            File.WriteAllText(Flag("layout-ready.txt"), "ready " + DateTime.UtcNow.ToString("o"));
            layoutAt = EditorApplication.timeSinceStartup;
            Debug.Log("[PlayAutomation] layout ready");
            return;
        }

        // 2) Enter Play when told, once the layout has settled.
        if (!EditorApplication.isPlaying && !done && Exists("go-play.txt") && !Exists("play-entered.txt"))
        {
            if (layoutAt < 0) layoutAt = EditorApplication.timeSinceStartup;
            if (EditorApplication.timeSinceStartup - layoutAt < 2.0) return;
            if (EditorApplication.isCompiling) return;
            File.WriteAllText(Flag("play-entered.txt"), "entered " + DateTime.UtcNow.ToString("o"));
            Debug.Log("[PlayAutomation] entering play mode");
            EditorApplication.EnterPlaymode();
            return;
        }

        // 3) Showcase finished while playing: exit Play.
        if (EditorApplication.isPlaying && done)
        {
            Debug.Log("[PlayAutomation] showcase done, exiting play mode");
            EditorApplication.ExitPlaymode();
            return;
        }

        // 4) Back in edit mode after a completed run: report and quit the editor.
        if (!EditorApplication.isPlaying && done && Exists("play-entered.txt") && !Exists("automation-done.txt"))
        {
            File.WriteAllText(Flag("automation-done.txt"), "done " + DateTime.UtcNow.ToString("o"));
            Debug.Log("[PlayAutomation] automation complete, quitting editor");
            EditorApplication.Exit(0);
        }
    }
}
