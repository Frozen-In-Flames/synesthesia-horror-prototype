// DemoSceneBuilder.cs — EDITOR-ONLY tooling for the Synesthesia Horror Prototype.
// Builds Assets/Scenes/DemoScene.unity: a complete, playable demo loop around
// Aries's unmodified SynesthesiaVR file set. Same room language as the test
// scene (every surface on a SynesthesiaVR/SoundSurface material, no lights),
// plus a player rig with his PlayerFootsteps and MicVoiceEmitter, throwables
// with his ImpactSound, the monster with his MonsterHearing, a quiet-exit
// door on the east wall, and the demo HUD. Aries's files are never modified;
// his serialized fields are wired through SerializedObject, and the pulse
// gradient is seeded from his own DefaultGradient() by reflection, the same
// approach TestSceneBuilder uses.
using System;
using System.IO;
using System.Reflection;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using SynesthesiaVR;
using SynesthesiaDemo;

public static class DemoSceneBuilder
{
    const string ScenePath = "Assets/Scenes/DemoScene.unity";
    const string TestScenePath = "Assets/Scenes/TestScene.unity";
    const string SettingsDir = "Assets/Settings";
    const string MarkerPath = "demoscene-build-ok.txt"; // project root

    public static readonly Vector3 PlayerStart = new Vector3(-6.5f, 0f, 4.5f);
    public static readonly Vector3 MonsterStart = new Vector3(2f, 1f, -3f);
    public static readonly Vector3 ExitCenter = new Vector3(7.0f, 0f, 0f);

    [MenuItem("Synesthesia Demo/Build Demo Scene")]
    public static void Build()
    {
        string root = Directory.GetCurrentDirectory();
        try
        {
            BuildInternal();
            File.WriteAllText(Path.Combine(root, MarkerPath),
                "DEMOSCENE_BUILD_OK " + DateTime.UtcNow.ToString("o"));
            Debug.Log("DEMOSCENE_BUILD_OK");
        }
        catch (Exception ex)
        {
            Debug.LogError("DEMOSCENE_BUILD_FAILED: " + ex);
            throw;
        }
    }

    static void BuildInternal()
    {
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory(SettingsDir);

        // ---------- URP pipeline asset (shared with the test scene) ----------
        var pipe = EnsurePipelineAsset();
        GraphicsSettings.defaultRenderPipeline = pipe;
        string[] qNames = QualitySettings.names;
        for (int i = 0; i < qNames.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = pipe;
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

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

        // ---------- Room (16 x 12 m, same as the test scene) ----------
        var room = new GameObject("Room");
        Box(room, "Floor",   new Vector3(0, -0.1f, 0),     new Vector3(16.4f, 0.2f, 12.4f), mat, false);
        Box(room, "Ceiling", new Vector3(0, 3.6f, 0),      new Vector3(16.4f, 0.2f, 12.4f), mat, true);
        Box(room, "WallN",   new Vector3(0, 1.75f, -6.1f), new Vector3(16.4f, 3.5f, 0.2f),  mat, true);
        Box(room, "WallS",   new Vector3(0, 1.75f, 6.1f),  new Vector3(16.4f, 3.5f, 0.2f),  mat, true);
        Box(room, "WallE",   new Vector3(8.1f, 1.75f, 0),  new Vector3(0.2f, 3.5f, 12.4f),  mat, true);
        Box(room, "WallW",   new Vector3(-8.1f, 1.75f, 0), new Vector3(0.2f, 3.5f, 12.4f),  mat, true);
        Box(room, "Pillar1", new Vector3(-3f, 1.75f, -1.5f), new Vector3(1f, 3.5f, 1f), mat, true);
        Box(room, "Pillar2", new Vector3(1.5f, 1.75f, 2f),   new Vector3(1f, 3.5f, 1f), mat, true);
        Box(room, "Pillar3", new Vector3(-0.5f, 1.75f, -4f), new Vector3(1f, 3.5f, 1f), mat, true);
        Box(room, "Crate1",  new Vector3(4f, 0.6f, -2.5f),   new Vector3(1.2f, 1.2f, 1.2f), mat, true, 25f);
        Box(room, "Crate2",  new Vector3(-5.5f, 0.45f, 3.5f), new Vector3(0.9f, 0.9f, 0.9f), mat, true, -15f);

        // ---------- The exit door on the east wall ----------
        var door = new GameObject("ExitDoor");
        Box(door, "DoorPostL", new Vector3(7.95f, 1.5f, -1.05f), new Vector3(0.3f, 3f, 0.3f), mat, true);
        Box(door, "DoorPostR", new Vector3(7.95f, 1.5f, 1.05f),  new Vector3(0.3f, 3f, 0.3f), mat, true);
        Box(door, "DoorLintel", new Vector3(7.95f, 3.05f, 0f),   new Vector3(0.3f, 0.3f, 2.4f), mat, true);
        Box(door, "DoorSlab",  new Vector3(8.0f, 1.5f, 0f),      new Vector3(0.15f, 3f, 1.8f), mat, true);

        var exitGo = new GameObject("ExitZone");
        exitGo.transform.position = ExitCenter + Vector3.up * 1.1f;
        var exitCollider = exitGo.AddComponent<BoxCollider>();
        exitCollider.size = new Vector3(2.2f, 2.2f, 2.4f);
        exitCollider.isTrigger = true;
        var exitRb = exitGo.AddComponent<Rigidbody>();
        exitRb.isKinematic = true;
        exitRb.useGravity = false;
        var exitZone = exitGo.AddComponent<ExitZone>();

        // ---------- NavMesh ----------
        var navGo = new GameObject("NavMesh");
        var surface = navGo.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.layerMask = ~0;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();

        // ---------- Pulse manager (gradient from his own DefaultGradient()) ----------
        var pmGo = new GameObject("PulseManager");
        var pm = pmGo.AddComponent<SynesthesiaPulseManager>();
        var gradMethod = typeof(SynesthesiaPulseManager).GetMethod(
            "DefaultGradient", BindingFlags.NonPublic | BindingFlags.Static);
        var gradField = typeof(SynesthesiaPulseManager).GetField(
            "pitchToColor", BindingFlags.NonPublic | BindingFlags.Instance);
        if (gradMethod != null && gradField != null)
            gradField.SetValue(pm, (Gradient)gradMethod.Invoke(null, null));

        // ---------- Game manager ----------
        var gameGo = new GameObject("GameManager");
        var game = gameGo.AddComponent<DemoGame>();

        // ---------- Player rig ----------
        var rig = new GameObject("Player");
        rig.tag = "Player";
        rig.transform.position = PlayerStart;
        rig.transform.rotation = Quaternion.Euler(0f, 115f, 0f); // facing into the room
        var rigCollider = rig.AddComponent<CapsuleCollider>();
        rigCollider.center = new Vector3(0f, 0.9f, 0f);
        rigCollider.height = 1.8f;
        rigCollider.radius = 0.3f;

        var head = new GameObject("Head");
        head.transform.SetParent(rig.transform, false);
        head.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        var cam = head.AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.fieldOfView = 70f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 60f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        head.AddComponent<AudioListener>();

        var footsteps = rig.AddComponent<PlayerFootsteps>();
        var fso = new SerializedObject(footsteps);
        fso.FindProperty("head").objectReferenceValue = head.transform;
        fso.FindProperty("floorReference").objectReferenceValue = rig.transform;
        fso.ApplyModifiedPropertiesWithoutUndo();

        var mic = rig.AddComponent<MicVoiceEmitter>();
        var mso = new SerializedObject(mic);
        mso.FindProperty("head").objectReferenceValue = head.transform;
        mso.ApplyModifiedPropertiesWithoutUndo();

        var controller = rig.AddComponent<DemoPlayerController>();
        var cso = new SerializedObject(controller);
        cso.FindProperty("head").objectReferenceValue = head.transform;
        cso.ApplyModifiedPropertiesWithoutUndo();

        var thrower = rig.AddComponent<DemoThrower>();
        var tso = new SerializedObject(thrower);
        tso.FindProperty("head").objectReferenceValue = head.transform;
        tso.ApplyModifiedPropertiesWithoutUndo();

        // ---------- Monster ----------
        var monster = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        monster.name = "Monster";
        monster.transform.position = MonsterStart;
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
        UnityEventTools.AddPersistentListener(hearing.onCaughtPlayer, game.OnPlayerCaught);

        // ---------- Throwables (his ImpactSound, three different notes) ----------
        Throwable("GlassShard", PrimitiveType.Sphere, new Vector3(-2f, 0.18f, 3f),   Vector3.one * 0.36f, 1800f, mat);
        Throwable("WoodenBlock", PrimitiveType.Cube,  new Vector3(0.5f, 0.2f, -3.2f), Vector3.one * 0.4f,  300f, mat);
        Throwable("MetalCan",   PrimitiveType.Cylinder, new Vector3(3.2f, 0.15f, 2.6f), new Vector3(0.3f, 0.15f, 0.3f), 900f, mat);

        // ---------- Cross-wiring that needs everything above to exist ----------
        var eso = new SerializedObject(exitZone);
        eso.FindProperty("playerRoot").objectReferenceValue = rig.transform;
        eso.ApplyModifiedPropertiesWithoutUndo();

        var gso = new SerializedObject(game);
        gso.FindProperty("exitZone").objectReferenceValue = exitZone;
        gso.FindProperty("playerController").objectReferenceValue = controller;
        gso.ApplyModifiedPropertiesWithoutUndo();

        // ---------- HUD ----------
        var canvasGo = new GameObject("HUD");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasGo.AddComponent<GraphicRaycaster>();
        var hud = canvasGo.AddComponent<NoiseMeterHUD>();
        var uso = new SerializedObject(hud);
        uso.FindProperty("game").objectReferenceValue = game;
        uso.ApplyModifiedPropertiesWithoutUndo();

        var esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<StandaloneInputModule>();

        // ---------- Save + build settings ----------
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(TestScenePath, true),
            new EditorBuildSettingsScene(ScenePath, true),
        };
        AssetDatabase.SaveAssets();
        Debug.Log("DemoScene built: " + ScenePath);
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

    static void Throwable(string name, PrimitiveType shape, Vector3 pos, Vector3 scale, float pitchHz, Material mat)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        go.AddComponent<Rigidbody>();
        var impact = go.AddComponent<ImpactSound>();
        var iso = new SerializedObject(impact);
        iso.FindProperty("pitchHz").floatValue = pitchHz;
        iso.ApplyModifiedPropertiesWithoutUndo();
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
