using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class ChapterValidation
{
    const string Pending = "Overborne.CampaignCheck";
    const string Entries = "Overborne.EntryCheck";

    public static void BuildLinux()
    {
        RequireBatch();
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length != 13 || scenes[0] != ChapterBuilder.ScenePath)
            throw new InvalidOperationException("El perfil debe incluir la escena de campaña y sus doce paisajes.");
        EditorSceneManager.OpenScene(scenes[0]);
        var session = Object.FindAnyObjectByType<ChapterSession>();
        session.ValidateGraph();
        if (!scenes.Skip(1).SequenceEqual(session.Locations.Select(zone => zone.sceneryScene)))
            throw new InvalidOperationException("Los paisajes del perfil no coinciden con el orden de la expedición.");
        string directory = Environment.GetEnvironmentVariable("OVERBORNE_BUILD_DIR") ?? "Builds/Linux";
        Directory.CreateDirectory(directory);
        var result = BuildPipeline.BuildPlayer(scenes, Path.Combine(directory, "Overborne.x86_64"),
            BuildTarget.StandaloneLinux64, Environment.GetCommandLineArgs().Contains("-overborne-development")
                ? BuildOptions.Development : BuildOptions.None);
        if (result.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Linux: {result.summary.result}, {result.summary.totalErrors} errores");
        Debug.Log($"Overborne Linux: {result.summary.totalSize} bytes en {result.summary.totalTime}.");
    }

    public static void RunSlice()
    {
        RequireBatch();
        ChapterBuilder.VesperSlice();
        Play();
    }

    public static void RunEntries()
    {
        RequireBatch();
        EditorSceneManager.OpenScene(PlaygroundBuilder.ScenePath);
        SessionState.SetBool(Entries, true);
        Play();
    }

    public static void Run()
    {
        RequireBatch();
        EditorSceneManager.OpenScene(ChapterBuilder.ScenePath);
        var session = Object.FindAnyObjectByType<ChapterSession>();
        session.ValidateGraph();
        foreach (var node in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) != 0)
                throw new InvalidOperationException("Script ausente en " + node.name);
        Play();
    }

    static void RequireBatch()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("La validación automatizada requiere -batchmode.");
    }

    static void Play()
    {
        SessionState.SetBool(Pending, true);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void Resume()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (!SessionState.GetBool(Pending, false) || state != PlayModeStateChange.EnteredPlayMode) return;
            SessionState.EraseBool(Pending);
            bool entries = SessionState.GetBool(Entries, false);
            SessionState.EraseBool(Entries);
            ChapterChecks.Run(EditorApplication.Exit, entries);
        };
    }
}
