// TestSceneBuilder.cs — EDITOR-ONLY test tooling for the Synesthesia Horror Prototype.
// Builds Assets/Scenes/TestScene.unity following Aries's own assembly instructions:
// a dark room whose every surface uses a material made from SynesthesiaVR/SoundSurface,
// a SynesthesiaPulseManager, and the monster (capsule + NavMeshAgent + MonsterHearing)
// on a baked NavMesh. A plain camera rig stands in for the XR Origin (no headset here).
// This file is test infrastructure, not game code. Aries's files are never modified.
using System;
using System.IO;
using System.Reflection;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SynesthesiaVR;

public static class TestSceneBuilder
{
    const string ScenePath = "Assets/Scenes/TestScene.unity";
    const string SettingsDir = "Assets/Settings";
    const string MarkerPath = "testscene-build-ok.txt"; // project root

    [MenuItem("Synesthesia Test/Build Test Scene")]
    public static void Build()
    {
        string root = Directory.GetCurrentDirectory();
        try
        {
            BuildInternal();
            File.WriteAllText(Path.Combine(root, MarkerPath),
                "TESTSCENE_BUILD_OK " + DateTime.UtcNow.ToString("o"));
            Debug.Log("TESTSCENE_BUILD_OK");
        }
        catch (Exception ex)
        {
            Debug.LogError("TESTSCENE_BUILD_FAILED: " + ex);
            throw;
        }
    }

    static void BuildInternal()
    {
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory(SettingsDir);

        // ---------- URP pipeline asset (the staged project had none assigned) ----------
        var pipe = EnsurePipelineAsset();

        GraphicsSettings.defaultRenderPipeline = pipe;
        string[] qNames = QualitySettings.names;
        for (int i = 0; i < qNames.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = pipe;
        }

        // ---------- Scene ----------
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Only sound reveals anything: no lights, black ambient, no skybox.
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.black;
        RenderSettings.skybox = null;
        RenderSettings.fog = false;

        // ---------- Material from his shader ----------
        var shader = Shader.Find("SynesthesiaVR/SoundSurface");
        if (shader == null) throw new Exception("Shader SynesthesiaVR/SoundSurface not found.");
        const string matPath = SettingsDir + "/SoundSurfaceMat.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else mat.shader = shader;

        // ---------- Room geometry (16 x 12 m, 3.5 m walls + ceiling) ----------
        var room = new GameObject("Room");
        Box(room, "Floor",   new Vector3(0, -0.1f, 0),     new Vector3(16.4f, 0.2f, 12.4f), mat, false);
        Box(room, "Ceiling", new Vector3(0, 3.6f, 0),      new Vector3(16.4f, 0.2f, 12.4f), mat, true);
        Box(room, "WallN",   new Vector3(0, 1.75f, -6.1f), new Vector3(16.4f, 3.5f, 0.2f),  mat, true);
        Box(room, "WallS",   new Vector3(0, 1.75f, 6.1f),  new Vector3(16.4f, 3.5f, 0.2f),  mat, true);
        Box(room, "WallE",   new Vector3(8.1f, 1.75f, 0),  new Vector3(0.2f, 3.5f, 12.4f),  mat, true);
        Box(room, "WallW",   new Vector3(-8.1f, 1.75f, 0), new Vector3(0.2f, 3.5f, 12.4f),  mat, true);
        // Floor-to-ceiling pillars
        Box(room, "Pillar1", new Vector3(-3f, 1.75f, -1.5f), new Vector3(1f, 3.5f, 1f), mat, true);
        Box(room, "Pillar2", new Vector3(1.5f, 1.75f, 2f),   new Vector3(1f, 3.5f, 1f), mat, true);
        Box(room, "Pillar3", new Vector3(-0.5f, 1.75f, -4f), new Vector3(1f, 3.5f, 1f), mat, true);
        // Crates
        Box(room, "Crate1",  new Vector3(4f, 0.6f, -2.5f),   new Vector3(1.2f, 1.2f, 1.2f), mat, true, 25f);
        Box(room, "Crate2",  new Vector3(-5.5f, 0.45f, 3.5f), new Vector3(0.9f, 0.9f, 0.9f), mat, true, -15f);

        // ---------- NavMesh (AI Navigation 2.0.4) ----------
        var navGo = new GameObject("NavMesh");
        var surface = navGo.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.layerMask = ~0;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();

        // ---------- Camera rig standing in for the XR Origin ----------
        var rig = new GameObject("PlayerRig");
        rig.transform.position = new Vector3(6.2f, 0f, 4.6f);
        var head = new GameObject("Head");
        head.transform.SetParent(rig.transform, false);
        head.transform.position = new Vector3(6.2f, 1.6f, 4.6f);
        var cam = head.AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.fieldOfView = 70f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 60f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        head.transform.LookAt(new Vector3(-2f, 0.7f, -1.5f));

        // ---------- Test harness (test driver, not game code) ----------
        var harness = rig.AddComponent<PulseShowcase>();

        // ---------- Pulse manager (gradient from his own DefaultGradient()) ----------
        var pmGo = new GameObject("PulseManager");
        var pm = pmGo.AddComponent<SynesthesiaPulseManager>();
        var gradMethod = typeof(SynesthesiaPulseManager).GetMethod(
            "DefaultGradient", BindingFlags.NonPublic | BindingFlags.Static);
        var gradField = typeof(SynesthesiaPulseManager).GetField(
            "pitchToColor", BindingFlags.NonPublic | BindingFlags.Instance);
        if (gradMethod != null && gradField != null)
            gradField.SetValue(pm, (Gradient)gradMethod.Invoke(null, null));

        // ---------- The monster ----------
        var monster = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        monster.name = "Monster";
        monster.transform.position = new Vector3(-4.5f, 1.0f, 1.0f);
        monster.GetComponent<MeshRenderer>().sharedMaterial = mat;
        var agent = monster.AddComponent<NavMeshAgent>();
        agent.radius = 0.5f;
        agent.height = 2f;
        agent.stoppingDistance = 0.3f;
        agent.angularSpeed = 360f;
        agent.acceleration = 12f;
        var hearing = monster.AddComponent<MonsterHearing>();
        var hso = new SerializedObject(hearing);
        hso.FindProperty("player").objectReferenceValue = head.transform;
        hso.ApplyModifiedPropertiesWithoutUndo();
        UnityEventTools.AddPersistentListener(hearing.onCaughtPlayer, harness.OnCaughtPlayer);

        // Harness references
        var sso = new SerializedObject(harness);
        sso.FindProperty("monster").objectReferenceValue = monster.transform;
        sso.FindProperty("playerHead").objectReferenceValue = head.transform;
        sso.ApplyModifiedPropertiesWithoutUndo();

        // ---------- Save + build settings ----------
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("TestScene built: " + ScenePath);
    }

    static GameObject Box(GameObject parent, string name, Vector3 pos, Vector3 scale,
                          Material mat, bool notWalkable, float rotY = 0f)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent.transform, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        if (rotY != 0f) go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        if (notWalkable)
        {
            var mod = go.AddComponent<NavMeshModifier>();
            mod.overrideArea = true;
            mod.area = 1; // Not Walkable
        }
        return go;
    }

    static UniversalRenderPipelineAsset EnsurePipelineAsset()
    {
        const string pipePath = SettingsDir + "/TestURP.asset";
        const string rendPath = SettingsDir + "/TestURPRenderer.asset";

        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendPath);
        if (renderer == null)
        {
            renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, rendPath);
        }

        var pipe = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipePath);
        if (pipe == null)
        {
            pipe = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
            AssetDatabase.CreateAsset(pipe, pipePath);
        }

        // Wire renderer into m_RendererDataList[0] (typed ScriptableRendererData[]).
        // Needed on first creation AND on retries where a previous attempt died mid-wiring.
        var f = typeof(UniversalRenderPipelineAsset).GetField(
            "m_RendererDataList", BindingFlags.NonPublic | BindingFlags.Instance);
        if (f == null) throw new Exception("m_RendererDataList field not found on UniversalRenderPipelineAsset.");
        var current = f.GetValue(pipe) as ScriptableRendererData[];
        if (current == null || current.Length != 1 || current[0] != renderer)
        {
            f.SetValue(pipe, new ScriptableRendererData[] { renderer });
            EditorUtility.SetDirty(pipe);
            AssetDatabase.SaveAssets();
            Debug.Log("URP pipeline asset: renderer wired into m_RendererDataList.");
        }
        return pipe;
    }
}
