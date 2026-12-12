using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

internal sealed class PurgatoryGateSceneBuilder
{
    public const string ScenePath = "Assets/Scenes/Map03_ThePurgatoryGate.unity";
    private const string Materials = "Assets/MainMenu/Gameplay/IronDepth/";
    private Material shale, deck, steel, rust, seal, crystal, rim, amber, fault;

    public static int ValidateSolutions()
    {
        int checkedCount = 0;
        foreach (GameDifficulty difficulty in Enum.GetValues(typeof(GameDifficulty)))
        for (int seed = 0; seed < 40; seed++)
        {
            var machine = new GateStabilizer(difficulty, seed);
            var affected = Enumerable.Range(0, GateStabilizer.ModuleCount).Where(machine.NeedsRepair).ToArray();
            Check(affected.Length == (difficulty == GameDifficulty.Easy ? 2 : 3), "fault profile");
            Check(!machine.Recover(affected[0]) && !machine.Restore(), "initial safety");
            machine.LogRead = true;
            machine.Diagnose();
            Check(!machine.Remove(affected[0]), "live equipment lockout");
            machine.ToggleLockout();
            Check(!machine.Remove(affected[0]), "missing replacement");
            foreach (int index in affected) Check(machine.Recover(index), "pickup");
            Check(machine.Remove(affected[0]) && !machine.Install(affected[0], affected[1]), "wrong part");
            Check(machine.Install(affected[0], affected[0]), "first replacement");
            foreach (int index in affected.Skip(1))
                Check(machine.Remove(index) && machine.Install(index, index), "replacement");
            Check(!machine.RunTest(), "manual requirement");
            machine.ManualA = true;
            machine.ManualB = difficulty == GameDifficulty.Hard;
            Check(!machine.RunTest(), "reject default readings");
            string docs = machine.ServiceRecord(false) + (machine.ManualB ? "\n" + machine.ServiceRecord(true) : "");
            foreach (int index in affected)
            {
                string expression = Regex.Escape(GateStabilizer.Modules[index]) +
                    @"\s*·\s*(Rated setpoint minus 2|Operating setpoint):\s*(\d+)\s*" +
                    Regex.Escape(GateStabilizer.Units[index]);
                Match reading = Regex.Match(docs, expression);
                Check(reading.Success, "documented units and setting");
                int inferred = int.Parse(reading.Groups[2].Value) - (reading.Groups[1].Value.StartsWith("Rated") ? 2 : 0);
                machine.SetCalibration(index, inferred);
                Check(machine.InRange(index), "readback matches generated target");
            }
            if (difficulty == GameDifficulty.Hard)
            {
                Check(!machine.CommitCalibration(affected[1]), "reject wrong calibration order");
                foreach (int index in affected) Check(machine.CommitCalibration(index), "calibration order");
            }
            Check(machine.RunTest() && machine.Restore() && !machine.Restore(), "single successful restoration");
            checkedCount++;
        }
        return checkedCount;
    }

    private static void Check(bool condition, string invariant)
    {
        if (!condition) throw new InvalidOperationException("Map 3 validation failed: " + invariant);
    }

    public static string Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before authoring Map 3.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            RegisterScene();
            return "Map 3 already exists.";
        }
        var builder = new PurgatoryGateSceneBuilder();
        builder.LoadMaterials();
        Scene previous = SceneManager.GetActiveScene();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            builder.Populate();
            builder.PolishCavern(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Failed to save Map 3.");
            RegisterScene();
        }
        catch
        {
            if (previous.IsValid()) SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
            throw;
        }
        if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
        EditorSceneManager.CloseScene(scene, true);
        return ScenePath;
    }

    public static string Polish()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.IsValid() || !scene.isLoaded || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open the saved Map 3 in Edit Mode before polishing it.");
        var builder = new PurgatoryGateSceneBuilder();
        builder.LoadMaterials();
        builder.PolishCavern(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return ScenePath;
    }

    private void PolishCavern(Scene scene)
    {
        var cavern = scene.GetRootGameObjects().Single().transform.Find("Environment_Map03/PurgatoryGateCavern");
        const string meshPath = "Assets/MainMenu/Gameplay/GateAmethystCluster.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (mesh == null)
        {
            mesh = new Mesh { name = "Faceted gate amethyst" };
            var vertices = new List<Vector3>();
            var faces = new List<int>();
            for (int facet = 0; facet < 6; facet++)
            {
                float first = facet * Mathf.PI / 3f;
                float second = (facet + 1) * Mathf.PI / 3f;
                var a = new Vector3(Mathf.Cos(first), 0, Mathf.Sin(first));
                var b = new Vector3(Mathf.Cos(second), 0, Mathf.Sin(second));
                var lowA = a * .31f + Vector3.down;
                var lowB = b * .31f + Vector3.down;
                var highA = a * .52f + Vector3.up * .49f;
                var highB = b * .52f + Vector3.up * .49f;
                int index = vertices.Count;
                vertices.Add(lowA); vertices.Add(highA); vertices.Add(highB); vertices.Add(lowB);
                faces.Add(index); faces.Add(index + 1); faces.Add(index + 2);
                faces.Add(index); faces.Add(index + 2); faces.Add(index + 3);
                index = vertices.Count;
                vertices.Add(highA); vertices.Add(new Vector3(.12f, 1f, -.04f)); vertices.Add(highB);
                faces.Add(index); faces.Add(index + 1); faces.Add(index + 2);
            }
            mesh.SetVertices(vertices);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, meshPath);
        }
        foreach (var filter in cavern.GetComponentsInChildren<MeshFilter>(true))
            if (filter.name == "Amethyst growth") filter.sharedMesh = mesh;
        if (cavern.Find("Excavation buttresses") != null) return;
        var braces = Group(cavern, "Excavation buttresses");
        for (int z = 221; z <= 261; z += 20)
        for (int side = -1; side <= 1; side += 2)
        {
            var post = Group(braces, "Riveted buttress", side * (z == 241 ? 15.5f : 12.8f), 0, z);
            Box(post, "Steel anchorage", 0, .44f, 0, 4.6f, .88f, 4.4f, seal);
            Box(post, "Reinforced pier", 0, 5.2f, 0, 1.55f, 10.4f, 1.65f, steel);
            Shape(post, "Inward gothic strut", PrimitiveType.Cube, new Vector3(-side * 2.2f, 9f, 0),
                new Vector3(.65f, 6.45f, 1.2f), rust, Quaternion.Euler(0, 0, -side * -38));
            Box(post, "Amethyst channel", -side * .8f, 4.5f, -1f, .19f, 5.4f, .12f, rim, false);
        }
    }

    private static void RegisterScene()
    {
        var scenes = EditorBuildSettings.scenes;
        int index = Array.FindIndex(scenes, scene => scene.path == ScenePath);
        if (index < 0)
            EditorBuildSettings.scenes = scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        else if (!scenes[index].enabled)
        {
            scenes[index] = new EditorBuildSettingsScene(ScenePath, true);
            EditorBuildSettings.scenes = scenes;
        }
    }

    private void LoadMaterials()
    {
        shale = Load("Wet Shale"); deck = Load("Mine Deck"); steel = Load("Cold Rolled Steel");
        rust = Load("Oxidized Iron"); seal = Load("Carbon Seal"); crystal = Load("Amethyst Vein");
        rim = Load("Crystal Edge"); amber = Load("Amber Marker"); fault = Load("Fault Beacon");
    }

    private static Material Load(string name) => AssetDatabase.LoadAssetAtPath<Material>(Materials + name + ".mat")
        ?? throw new InvalidOperationException("Missing material " + name);

    private void Populate()
    {
        var root = Group(null, "Map03_ThePurgatoryGate");
        var environment = Group(root, "Environment_Map03");
        var mine = Group(environment, "DeepMiningTunnel");
        var station = Group(environment, "AbandonedMaintenanceStation");
        var room = Group(environment, "StabilizerRepairRoom");
        var cavern = Group(environment, "PurgatoryGateCavern");
        var lighting = Group(environment, "LightingAndAtmosphere");
        var puzzle = Group(root, "RepairPuzzle_Map03");
        var mission = Group(root, "Mission_Map03");
        var start = Group(mission, "Map03_START", 0, 0, 4);

        RenderSettings.ambientLight = new Color(.22f, .25f, .34f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(.045f, .043f, .085f);
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = .004f;
        var sun = LightAt(lighting, "Cold shaft wash", Vector3.zero, new Color(.61f, .67f, .87f), .65f, 0);
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(47, -22, 0);

        Box(mine, "Mine deck", 0, -.55f, 62, 12.4f, 1.1f, 124, deck);
        Box(mine, "Rock boundary west", -6.4f, 3.8f, 62, 1.6f, 8.6f, 124, shale);
        Box(mine, "Rock boundary east", 6.4f, 3.8f, 62, 1.6f, 8.6f, 124, shale);
        Box(mine, "Mine overhead", 0, 8f, 62, 13f, 1.1f, 124, shale);
        Box(mine, "Rear closure", 0, 3.7f, 0, 13, 8.5f, 1.2f, shale);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(mine, "Mine rail", side * .91f, .05f, 62, .11f, .1f, 123, steel, false);
            Shape(mine, "Overhead pipe", PrimitiveType.Cylinder, new Vector3(side * 4.75f, 6.35f, 61),
                new Vector3(.42f, 61, .42f), steel, Quaternion.Euler(90, 0, 0));
            Shape(mine, "Service conduit", PrimitiveType.Cylinder, new Vector3(side * 5.2f, 5.7f, 61),
                new Vector3(.15f, 61, .15f), rust, Quaternion.Euler(90, 0, 0));
        }
        for (int z = 7; z < 122; z += 4)
            Box(mine, "Rail sleeper", 0, .012f, z, 2.4f, .055f, .24f, seal, false);
        for (int z = 9; z < 122; z += 9)
        {
            Box(mine, "West steel rib", -5.45f, 3.3f, z, .32f, 6.6f, .35f, rust, false);
            Box(mine, "East steel rib", 5.45f, 3.3f, z, .32f, 6.6f, .35f, steel, false);
            Box(mine, "Steel crossbeam", 0, 6.7f, z, 11, .43f, .42f, rust, false);
            Box(mine, "Embedded marker", -4.1f, .017f, z, .48f, .021f, .16f, amber, false);
            if (z % 27 != 0)
                LightAt(lighting, "Service lamp", new Vector3(0, 5.7f, z), z < 63 ? new Color(1, .65f, .3f) : new Color(.54f, .42f, 1), 3.5f, 17);
        }
        Sign(station, "Abandoned maintenance station", 0, 4.9f, 26, .85f, 9);
        Sign(room, "Stabilizer repair room", 0, 5.2f, 73, .85f, 9);
        Sign(mine, "Deep mining tunnel", 0, 4.9f, 10, .85f, 9);

        var sites = new Transform[8];
        sites[0] = Station(station, "Stabilizer incident log", -3.8f, 30, amber);
        sites[1] = Station(station, "Diagnostics panel", 3.8f, 37, steel);
        for (int i = 0; i < 3; i++)
        {
            float x = i == 1 ? 3.9f : -3.9f;
            sites[i + 2] = Station(puzzle, GateStabilizer.Parts[i], x, 48 + i * 8, rust);
            Shape(sites[i + 2], "Spare component model", i == 2 ? PrimitiveType.Sphere : PrimitiveType.Cylinder,
                new Vector3(0, 1.18f, 0), new Vector3(.52f, .32f, .52f), rim,
                i == 1 ? Quaternion.Euler(0, 0, 90) : Quaternion.identity);
            LightAt(lighting, "Spare marker", new Vector3(x, 2.1f, 48 + i * 8), new Color(1, .57f, .21f), 1.1f, 4);
        }
        sites[5] = Station(room, "Stabilizer service record A", -3.75f, 76, steel);
        sites[6] = Station(room, "Stabilizer service record B", 3.75f, 84, steel);
        sites[7] = Station(room, "Containment stabilizer", 0, 96, seal);
        var damaged = new Transform[3]; var installed = new Transform[3];
        var signals = new Light[3];
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * 3.8f;
            Transform module = Group(puzzle, GateStabilizer.Modules[i], x, 0, 100);
            Box(module, "Isolation rack", 0, .36f, 0, 1.95f, .72f, 2.1f, seal);
            Shape(module, "Machine housing", PrimitiveType.Cylinder, new Vector3(0, .95f, .12f),
                new Vector3(1.56f, .75f, 1.4f), rust, Quaternion.Euler(90, 0, 0));
            damaged[i] = Shape(module, "Damaged module part", PrimitiveType.Cylinder, new Vector3(0, .95f, -1),
                new Vector3(.65f, .22f, .65f), fault, Quaternion.Euler(90, 16, 19));
            installed[i] = Shape(module, "Installed replacement part", PrimitiveType.Cylinder, new Vector3(0, .95f, -1),
                new Vector3(.77f, .24f, .77f), rim, Quaternion.Euler(90, 0, 0));
            Sign(module, GateStabilizer.Modules[i], 0, 2.65f, -.9f, .43f, 3.3f);
            signals[i] = LightAt(lighting, "Module warning", new Vector3(x, 2f, 98.8f), new Color(1, .18f, .15f), 2.6f, 5.5f);
        }

        var doorZone = Group(environment, "SecurityBulkhead");
        var door = Group(doorZone, "Bulkhead sliding leaf", 0, 3.6f, 112);
        Box(door, "Sealed steel plate", 0, 0, 0, 12.7f, 7.3f, 1.8f, seal);
        for (int i = -3; i <= 3; i++)
            Box(door, "Corrugation", i * 1.54f, .25f, -1, .24f, 6.55f, .18f, steel, false);
        Sign(door, "Security bulkhead", 0, .14f, -1.04f, 1.14f, 11);
        Sign(doorZone, "Purgatory Gate cavern", 0, 5.7f, 109, .85f, 10);

        Box(cavern, "200 metre cavern deck", 0, -1f, 224, 200, 2, 200, shale);
        Box(cavern, "60 metre stone ceiling", 0, 60.5f, 224, 200, 1, 200, shale);
        Box(cavern, "West cavern wall", -100, 30, 224, 2, 60, 200, shale);
        Box(cavern, "East cavern wall", 100, 30, 224, 2, 60, 200, shale);
        Box(cavern, "Far cavern wall", 0, 30, 324, 200, 60, 2, shale);
        Box(cavern, "Cavern entrance wall west", -53, 30, 124, 94, 60, 2, shale);
        Box(cavern, "Cavern entrance wall east", 53, 30, 124, 94, 60, 2, shale);
        Box(cavern, "Cavern entrance arch crown", 0, 34.5f, 124, 12, 51, 2, shale);
        Box(cavern, "Gate approach", 0, .025f, 197, 11, .05f, 145, deck);
        var rng = new System.Random(3003);
        for (int i = 0; i < 44; i++)
        {
            float side = i % 2 == 0 ? -1 : 1;
            float x = side * rng.Next(17, 96);
            float z = rng.Next(137, 316);
            float scale = rng.Next(4, 16);
            Shape(cavern, "Amethyst growth", PrimitiveType.Capsule, new Vector3(x, scale * .36f, z),
                new Vector3(scale * .32f, scale * .8f, scale * .37f), i % 4 == 0 ? rim : crystal,
                Quaternion.Euler(rng.Next(-25, 26), 0, side * rng.Next(12, 31)));
        }
        for (int z = 140; z < 271; z += 14)
        {
            Box(cavern, "Route marker west", -4.25f, .14f, z, .45f, .28f, 1.9f, rim, false);
            Box(cavern, "Route marker east", 4.25f, .14f, z, .45f, .28f, 1.9f, rim, false);
            LightAt(lighting, "Violet ground wash", new Vector3(0, 3, z), new Color(.45f, .21f, 1), 3, 25);
        }
        var gate = Group(cavern, "PurgatoryGate", 0, 21, 281);
        for (int i = 0; i < 24; i++)
        {
            float angle = 2f * Mathf.PI * i / 24;
            var offset = new Vector3(Mathf.Cos(angle) * 17.2f, Mathf.Sin(angle) * 18.7f, 0);
            var tangent = new Vector3(-Mathf.Sin(angle) * 17.2f, Mathf.Cos(angle) * 18.7f, 0);
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, tangent.normalized);
            Shape(gate, "Obsidian gate ring", PrimitiveType.Cube, offset, new Vector3(4.1f, 5.1f, 5.5f), i % 3 == 0 ? steel : seal, rotation);
            Shape(gate, "Violet aperture ring", PrimitiveType.Cube, offset * .87f + Vector3.back * 2.7f,
                new Vector3(.6f, 4.5f, .35f), rim, rotation);
        }
        Shape(gate, "Sealed encounter threshold", PrimitiveType.Cylinder, Vector3.forward * 2f,
            new Vector3(29, .45f, 33), crystal, Quaternion.Euler(90, 0, 0), true);
        LightAt(lighting, "Purgatory aperture", new Vector3(0, 19, 268), new Color(.68f, .31f, 1), 42f, 66);
        LightAt(lighting, "Cavern rear wash", new Vector3(37, 41, 262), new Color(.34f, .26f, .79f), 22, 95);
        var end = Group(mission, "Map03_END", 0, 2, 270);
        var encounter = Group(end, "FinalEncounterTrigger").gameObject.AddComponent<BoxCollider>();
        encounter.size = new Vector3(30, 5, 7);
        encounter.isTrigger = true;
        Sign(cavern, "THE PURGATORY GATE", 0, 6.4f, 261, 1.8f, 20);
        Sign(cavern, "Encounter threshold", 0, 3, 262, .82f, 14);

        var player = Group(root, "Player_Map03");
        player.position = start.position + Vector3.up * .08f;
        var controller = player.gameObject.AddComponent<CharacterController>();
        controller.center = Vector3.up * .92f;
        controller.height = 1.84f;
        controller.radius = .32f;
        controller.stepOffset = .28f;
        var eyes = Group(player, "Main Camera", 0, 1.63f, 0).gameObject;
        eyes.tag = "MainCamera";
        var camera = eyes.AddComponent<Camera>();
        camera.fieldOfView = 60;
        camera.farClipPlane = 350;
        eyes.AddComponent<AudioListener>();

        var ui = new GameObject("UI_Map03", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        ui.transform.SetParent(root, false);
        var canvas = ui.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = ui.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var settings = CopySettings(ui.transform);
        var events = Group(root, "EventSystem").gameObject;
        events.AddComponent<EventSystem>();
        events.AddComponent<InputSystemUIInputModule>();
        var settingsMission = player.gameObject.AddComponent<PurgatoryGateMission>();
        var serialized = new SerializedObject(settingsMission);
        Set(serialized, "playerCamera", camera); Set(serialized, "canvas", canvas); Set(serialized, "settingsPanel", settings);
        Set(serialized, "bulkhead", door); Set(serialized, "finalEncounter", encounter);
        SetArray(serialized, "sites", sites); SetArray(serialized, "damagedParts", damaged);
        SetArray(serialized, "installedParts", installed); SetArray(serialized, "statusLights", signals);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private Transform Station(Transform parent, string name, float x, float z, Material material)
    {
        var station = Group(parent, name, x, 0, z);
        Box(station, "Equipment case", 0, .46f, 0, 1.62f, .92f, 1.05f, material);
        Box(station, "Asset identification strip", 0, .9f, -.54f, 1.48f, .12f, .05f, amber, false);
        Sign(station, name, 0, 2.05f, -.6f, .47f, 4.5f);
        return station;
    }

    private static Transform Group(Transform parent, string name, float x = 0, float y = 0, float z = 0)
    {
        var node = new GameObject(name).transform;
        node.SetParent(parent, false);
        node.localPosition = new Vector3(x, y, z);
        return node;
    }

    private static Transform Box(Transform parent, string name, float x, float y, float z,
        float w, float h, float d, Material material, bool solid = true) =>
        Shape(parent, name, PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(w, h, d), material, Quaternion.identity, solid);

    private static Transform Shape(Transform parent, string name, PrimitiveType type, Vector3 position,
        Vector3 scale, Material material, Quaternion rotation, bool solid = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.SetLocalPositionAndRotation(position, rotation);
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go.transform;
    }

    private static void Sign(Transform parent, string value, float x, float y, float z, float size, float width)
    {
        var go = new GameObject("Lettering", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, y, z);
        var label = go.AddComponent<TextMeshPro>();
        label.font = TMP_Settings.defaultFontAsset;
        label.text = value;
        label.color = new Color(.78f, .73f, .95f);
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = size * 5f;
        label.rectTransform.sizeDelta = new Vector2(width, size * 1.65f);
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Truncate;
    }

    private static Light LightAt(Transform parent, string name, Vector3 where, Color color, float energy, float range)
    {
        var node = Group(parent, name, where.x, where.y, where.z);
        var light = node.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = energy;
        light.range = Mathf.Max(1, range);
        light.shadows = LightShadows.None;
        return light;
    }

    private static void Set(SerializedObject target, string name, Object value) =>
        target.FindProperty(name).objectReferenceValue = value;

    private static void SetArray(SerializedObject target, string name, Object[] values)
    {
        var property = target.FindProperty(name);
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    private static GameObject CopySettings(Transform parent)
    {
        var sourceScene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/GameplayUI_Test.unity");
        try
        {
            var transforms = sourceScene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform sourcePanel = transforms.Single(t => t.name == "PauseSettingsPanel");
            var panel = Object.Instantiate(sourcePanel.gameObject, parent, false);
            panel.name = sourcePanel.name;
            var map = new Dictionary<Object, Object>();
            MapTree(sourcePanel, panel.transform, map);
            foreach (string name in new[] { "PauseSettingsManager", "KeyRebindManager" })
            {
                Transform original = transforms.Single(t => t.name == name);
                if (map.ContainsKey(original)) continue;
                var copy = Object.Instantiate(original.gameObject, panel.transform, false);
                copy.name = original.name;
                MapTree(original, copy.transform, map);
            }
            foreach (var copy in map.Values.OfType<Component>())
            {
                var serialized = new SerializedObject(copy);
                var property = serialized.GetIterator();
                while (property.Next(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    var original = property.objectReferenceValue;
                    if (original == null) continue;
                    if (map.TryGetValue(original, out Object remapped)) property.objectReferenceValue = remapped;
                    else if ((original is GameObject go && go.scene == sourceScene) ||
                             (original is Component comp && comp.gameObject.scene == sourceScene))
                        property.objectReferenceValue = null;
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            foreach (var button in panel.GetComponentsInChildren<Button>(true).Where(b => b.name == "PauseSettingsBackButton"))
                for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                    UnityEditor.Events.UnityEventTools.RemovePersistentListener(button.onClick, i);
            if (panel.GetComponentInChildren<GraphicsSettings>(true) == null)
            {
                var manager = panel.GetComponentsInChildren<Transform>(true).Single(t => t.name == "PauseSettingsManager");
                var graphics = manager.gameObject.AddComponent<GraphicsSettings>();
                var controls = panel.GetComponentsInChildren<Selectable>(true);
                var references = new SerializedObject(graphics);
                Set(references, "resolutionDropdown", controls.Single(c => c.name == "ResolutionDropdown"));
                Set(references, "aspectDropdown", controls.Single(c => c.name == "AspectRatioDropdown"));
                Set(references, "displayModeDropdown", controls.Single(c => c.name == "DisplayModeDropdown"));
                Set(references, "refreshDropdown", controls.Single(c => c.name == "RefreshRateDropdown"));
                Set(references, "qualityDropdown", controls.Single(c => c.name == "OverallQualityropdown"));
                Set(references, "vSyncToggle", controls.Single(c => c.name == "Toggle_VSync"));
                Set(references, "fov", controls.Single(c => c.name == "Slider_FOVD"));
                references.ApplyModifiedPropertiesWithoutUndo();
            }
            panel.SetActive(false);
            return panel;
        }
        finally { EditorSceneManager.ClosePreviewScene(sourceScene); }
    }

    private static void MapTree(Transform original, Transform copy, Dictionary<Object, Object> map)
    {
        map.Add(original.gameObject, copy.gameObject);
        var oldComponents = original.GetComponents<Component>();
        var newComponents = copy.GetComponents<Component>();
        for (int i = 0; i < oldComponents.Length; i++)
            if (oldComponents[i] != null) map[oldComponents[i]] = newComponents[i];
        for (int i = 0; i < original.childCount; i++) MapTree(original.GetChild(i), copy.GetChild(i), map);
    }
}
