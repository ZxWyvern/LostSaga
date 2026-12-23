#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using LostInFolds.Audio;
using LostInFolds.Combat;
using LostInFolds.Core;
using LostInFolds.Data;
using LostInFolds.Dungeon;
using LostInFolds.Enemies;
using LostInFolds.Eraser;
using LostInFolds.Player;
using LostInFolds.UI;
using LostInFolds.Village;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LostInFolds.Editor
{
    /// <summary>
    /// Idempotent Editor builder for the Lost in Folds MVP vertical slice scene.
    /// Does not modify SampleScene, PrototypeScene, or kimmyTestScene.
    /// </summary>
    public static class MvpSceneBuilder
    {
        private const string DataFolder = "Assets/Data";
        private const string MaterialsFolder = "Assets/Materials";
        private const string PrefabsFolder = "Assets/Prefabs";
        private const string ScenesFolder = "Assets/Scenes";
        private const string ScenePath = "Assets/Scenes/MvpVerticalSlice.unity";

        private const string TuningPath = "Assets/Data/DefaultGameTuning.asset";
        private const string InkBlobStatsPath = "Assets/Data/InkBlobStats.asset";
        private const string ScrapSkitterStatsPath = "Assets/Data/ScrapSkitterStats.asset";
        private const string StapleHoundStatsPath = "Assets/Data/StapleHoundStats.asset";
        private const string AccessibilityPath = "Assets/Data/AccessibilitySettings.asset";

        private const float RoomSize = 12f;
        private const float RoomSpacing = 14f;
        private const float WallHeight = 2.4f;
        private const float WallThickness = 0.5f;
        private const float DoorGap = 3.2f;

        private static readonly Color WarmCream = HexColor("#F4EBDD");
        private static readonly Color KraftTan = HexColor("#C9A882");
        private static readonly Color CharcoalInk = HexColor("#2B2B2B");
        private static readonly Color EditorRed = HexColor("#C0392B");
        private static readonly Color SlateBlue = HexColor("#7A8DA6");

        private sealed class BuildContext
        {
            public GameTuningConfig Tuning;
            public EnemyStatsConfig InkBlobStats;
            public EnemyStatsConfig ScrapSkitterStats;
            public EnemyStatsConfig StapleHoundStats;
            public AccessibilitySettings Accessibility;
            public Material PaperCream;
            public Material CardboardTan;
            public Material CharcoalInk;
            public Material EditorRed;
            public Material SlateBlue;
            public Material PlayerFade;
            public Material EraserWave;
            public Projectile StapleBoltPrefab;
            public Projectile InkBallPrefab;
            public PaperDrop PaperDropPrefab;
            public InkBlobEnemy InkBlobPrefab;
            public ScrapSkitterEnemy ScrapSkitterPrefab;
            public StapleHoundEnemy StapleHoundPrefab;
            public PauseController Pause;
            public GameManager GameManager;
            public EraserController Eraser;
            public VillageManager Village;
            public DungeonFlowController Dungeon;
            public MvpFlowCoordinator FlowCoordinator;
            public GameEventAudioBridge AudioBridge;
            public GameEventVfxBridge VfxBridge;
            public FloatingFeedbackBridge FloatingFeedback;
            public FollowCameraController FollowCamera;
            public PlayerController Player;
            public PlayerHealth PlayerHealth;
            public Transform SpawnPoint;
            public List<EnemySpawner> EnemySpawners = new List<EnemySpawner>();
            public MainMenuView MainMenuView;
            public StoryPanelView StoryPanelView;
            public PauseMenuView PauseMenuView;
            public VillageUpgradeView VillageUpgradeView;
            public DiegeticHudView DiegeticHudView;
            public Camera MainCamera;
            public Font UiFont;
        }

        [MenuItem("Lost in Folds/Build MVP Vertical Slice")]
        public static void BuildMvpVerticalSlice()
        {
            EnsureFolders();

            var ctx = new BuildContext
            {
                Tuning = CreateOrLoadAsset<GameTuningConfig>(TuningPath),
                InkBlobStats = CreateOrLoadAsset<EnemyStatsConfig>(InkBlobStatsPath),
                ScrapSkitterStats = CreateOrLoadEnemyStats(ScrapSkitterStatsPath, "Scrap Skitter", 30f, 12f, 4.2f, 1.6f, 0f, 0f, 2),
                StapleHoundStats = CreateOrLoadEnemyStats(StapleHoundStatsPath, "Staple Hound", 75f, 20f, 3.0f, 2.0f, 0f, 0f, 3),
                Accessibility = CreateOrLoadAsset<AccessibilitySettings>(AccessibilityPath),
                UiFont = ResolveUiFont()
            };

            CreateMaterials(ctx);
            CreatePrefabs(ctx);
            AssetDatabase.SaveAssets();
            ReloadContextAssets(ctx);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildLightingAndCamera(ctx);
            BuildGameSystems(ctx);
            List<RoomNode> rooms = BuildDungeon(ctx);
            BuildPlayer(ctx);
            WireDungeonAndEnemies(ctx, rooms);
            BuildUiCanvas(ctx);
            WireFlowCoordinator(ctx);
            WireCameraShake(ctx);

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("Built Lost in Folds MVP Vertical Slice at " + ScenePath);
        }

        private static void ReloadContextAssets(BuildContext ctx)
        {
            ctx.Tuning = AssetDatabase.LoadAssetAtPath<GameTuningConfig>(TuningPath);
            ctx.InkBlobStats = AssetDatabase.LoadAssetAtPath<EnemyStatsConfig>(InkBlobStatsPath);
            ctx.ScrapSkitterStats = AssetDatabase.LoadAssetAtPath<EnemyStatsConfig>(ScrapSkitterStatsPath);
            ctx.StapleHoundStats = AssetDatabase.LoadAssetAtPath<EnemyStatsConfig>(StapleHoundStatsPath);
            ctx.Accessibility = AssetDatabase.LoadAssetAtPath<AccessibilitySettings>(AccessibilityPath);
            ctx.StapleBoltPrefab = LoadPrefabComponent<Projectile>($"{PrefabsFolder}/StapleBolt.prefab");
            ctx.InkBallPrefab = LoadPrefabComponent<Projectile>($"{PrefabsFolder}/InkBall.prefab");
            ctx.PaperDropPrefab = LoadPrefabComponent<PaperDrop>($"{PrefabsFolder}/PaperDrop.prefab");
            ctx.InkBlobPrefab = LoadPrefabComponent<InkBlobEnemy>($"{PrefabsFolder}/InkBlobEnemy.prefab");
            ctx.ScrapSkitterPrefab = LoadPrefabComponent<ScrapSkitterEnemy>($"{PrefabsFolder}/ScrapSkitterEnemy.prefab");
            ctx.StapleHoundPrefab = LoadPrefabComponent<StapleHoundEnemy>($"{PrefabsFolder}/StapleHoundEnemy.prefab");
        }

        private static T LoadPrefabComponent<T>(string path) where T : Component
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return go != null ? go.GetComponent<T>() : null;
        }

        private static void EnsureFolders()
        {
            EnsureFolder(DataFolder);
            EnsureFolder(MaterialsFolder);
            EnsureFolder(PrefabsFolder);
            EnsureFolder(ScenesFolder);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
            string name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, name);
        }

        private static T CreateOrLoadAsset<T>(string path) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                return existing;
            }

            T instance = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(instance, path);
            return instance;
        }

        private static void CreateMaterials(BuildContext ctx)
        {
            ctx.PaperCream = CreateOrUpdateMaterial("Mat_PaperCream", "LostInFolds/PaperCraftLit", WarmCream);
            ctx.CardboardTan = CreateOrUpdateMaterial("Mat_CardboardTan", "LostInFolds/PaperCraftLit", KraftTan);
            ctx.CharcoalInk = CreateOrUpdateMaterial("Mat_CharcoalInk", "LostInFolds/PaperCraftLit", CharcoalInk);
            ctx.EditorRed = CreateOrUpdateMaterial("Mat_EditorRed", "LostInFolds/PaperCraftLit", EditorRed);
            ctx.SlateBlue = CreateOrUpdateMaterial("Mat_SlateBlue", "LostInFolds/PaperCraftLit", SlateBlue);
            ctx.PlayerFade = CreateOrUpdateMaterial("Mat_PlayerFade", "LostInFolds/PaperFadeDiegetic", WarmCream);
            ctx.EraserWave = CreateOrUpdateMaterial("Mat_EraserWave", "LostInFolds/EraserWhiteWave", WarmCream);
            if (ctx.EraserWave.HasProperty("_WaveProgress"))
            {
                ctx.EraserWave.SetFloat("_WaveProgress", 0f);
            }
        }

        private static Material CreateOrUpdateMaterial(string fileName, string shaderName, Color baseColor)
        {
            string path = $"{MaterialsFolder}/{fileName}.mat";
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", baseColor);
            }
            else if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", baseColor);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreatePrefabs(BuildContext ctx)
        {
            ctx.StapleBoltPrefab = BuildProjectilePrefab("StapleBolt", new Vector3(0.18f, 0.12f, 0.42f), ctx.SlateBlue);
            ctx.InkBallPrefab = BuildProjectilePrefab("InkBall", new Vector3(0.35f, 0.35f, 0.35f), ctx.CharcoalInk);
            ctx.PaperDropPrefab = BuildPaperDropPrefab(ctx.PaperCream);
            ctx.InkBlobPrefab = BuildInkBlobPrefab(ctx);
            ctx.ScrapSkitterPrefab = BuildScrapSkitterPrefab(ctx);
            ctx.StapleHoundPrefab = BuildStapleHoundPrefab(ctx);
        }

        private static Projectile BuildProjectilePrefab(string name, Vector3 scale, Material mat)
        {
            string path = $"{PrefabsFolder}/{name}.prefab";
            var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            temp.name = name;
            temp.transform.localScale = scale;
            temp.GetComponent<Renderer>().sharedMaterial = mat;
            var col = temp.GetComponent<Collider>();
            col.isTrigger = true;
            temp.AddComponent<Projectile>();

            PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return saved != null ? saved.GetComponent<Projectile>() : null;
        }

        private static PaperDrop BuildPaperDropPrefab(Material mat)
        {
            string path = $"{PrefabsFolder}/PaperDrop.prefab";
            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            temp.name = "PaperDrop";
            temp.transform.localScale = new Vector3(0.45f, 0.06f, 0.6f);
            temp.GetComponent<Renderer>().sharedMaterial = mat;
            temp.GetComponent<Collider>().isTrigger = true;
            temp.AddComponent<PaperDrop>();

            PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return saved != null ? saved.GetComponent<PaperDrop>() : null;
        }

        private static InkBlobEnemy BuildInkBlobPrefab(BuildContext ctx)
        {
            string path = $"{PrefabsFolder}/InkBlobEnemy.prefab";
            var temp = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            temp.name = "InkBlobEnemy";
            temp.transform.localScale = new Vector3(0.85f, 0.65f, 0.85f);
            var renderer = temp.GetComponent<Renderer>();
            renderer.sharedMaterial = ctx.CharcoalInk;

            var enemy = temp.AddComponent<InkBlobEnemy>();
            var so = new SerializedObject(enemy);
            SetObj(so, "_statsConfig", ctx.InkBlobStats);
            SetObj(so, "_accessibilitySettings", ctx.Accessibility);
            SetObj(so, "_paperDropPrefab", ctx.PaperDropPrefab);
            SetObj(so, "_inkBallPrefab", ctx.InkBallPrefab);
            SetObjectArray(so, "_renderers", new Object[] { renderer });
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return saved != null ? saved.GetComponent<InkBlobEnemy>() : null;
        }

        private static ScrapSkitterEnemy BuildScrapSkitterPrefab(BuildContext ctx)
        {
            string path = $"{PrefabsFolder}/ScrapSkitterEnemy.prefab";
            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            temp.name = "ScrapSkitterEnemy";
            temp.transform.localScale = new Vector3(0.62f, 0.32f, 0.72f);
            var bodyRenderer = temp.GetComponent<Renderer>();
            bodyRenderer.sharedMaterial = ctx.CardboardTan;

            var carapace = GameObject.CreatePrimitive(PrimitiveType.Cube);
            carapace.name = "InkCarapace";
            carapace.transform.SetParent(temp.transform, false);
            carapace.transform.localPosition = new Vector3(0f, 0.45f, 0.08f);
            carapace.transform.localScale = new Vector3(0.7f, 0.45f, 0.7f);
            Object.DestroyImmediate(carapace.GetComponent<Collider>());
            var carapaceRenderer = carapace.GetComponent<Renderer>();
            carapaceRenderer.sharedMaterial = ctx.CharcoalInk;

            var enemy = temp.AddComponent<ScrapSkitterEnemy>();
            var so = new SerializedObject(enemy);
            SetObj(so, "_statsConfig", ctx.ScrapSkitterStats);
            SetObj(so, "_accessibilitySettings", ctx.Accessibility);
            SetObj(so, "_paperDropPrefab", ctx.PaperDropPrefab);
            SetObjectArray(so, "_renderers", new Object[] { bodyRenderer, carapaceRenderer });
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return saved != null ? saved.GetComponent<ScrapSkitterEnemy>() : null;
        }

        private static StapleHoundEnemy BuildStapleHoundPrefab(BuildContext ctx)
        {
            string path = $"{PrefabsFolder}/StapleHoundEnemy.prefab";
            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            temp.name = "StapleHoundEnemy";
            temp.transform.localScale = new Vector3(0.9f, 0.65f, 1.25f);
            var bodyRenderer = temp.GetComponent<Renderer>();
            bodyRenderer.sharedMaterial = ctx.CardboardTan;

            var jaw = GameObject.CreatePrimitive(PrimitiveType.Cube);
            jaw.name = "StapleJaw";
            jaw.transform.SetParent(temp.transform, false);
            jaw.transform.localPosition = new Vector3(0f, -0.05f, 0.58f);
            jaw.transform.localScale = new Vector3(0.72f, 0.42f, 0.36f);
            Object.DestroyImmediate(jaw.GetComponent<Collider>());
            var jawRenderer = jaw.GetComponent<Renderer>();
            jawRenderer.sharedMaterial = ctx.SlateBlue;

            var enemy = temp.AddComponent<StapleHoundEnemy>();
            var so = new SerializedObject(enemy);
            SetObj(so, "_statsConfig", ctx.StapleHoundStats);
            SetObj(so, "_accessibilitySettings", ctx.Accessibility);
            SetObj(so, "_paperDropPrefab", ctx.PaperDropPrefab);
            SetObjectArray(so, "_renderers", new Object[] { bodyRenderer, jawRenderer });
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return saved != null ? saved.GetComponent<StapleHoundEnemy>() : null;
        }

        private static void BuildLightingAndCamera(BuildContext ctx)
        {
            RenderSettings.ambientLight = WarmCream * 0.6f;

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.97f, 0.92f);
            light.intensity = 1.15f;
            lightGo.transform.rotation = Quaternion.Euler(52f, -28f, 0f);

            var rigGo = new GameObject("CameraRig");
            rigGo.transform.position = new Vector3(0f, 12.5f, -10.5f);
            ctx.FollowCamera = rigGo.AddComponent<FollowCameraController>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(rigGo.transform, false);
            camGo.transform.localPosition = Vector3.zero;
            camGo.transform.localRotation = Quaternion.Euler(48f, 0f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = WarmCream;
            cam.fieldOfView = 42f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<ScreenShakeController>();
            ctx.MainCamera = cam;
        }

        private static void BuildGameSystems(BuildContext ctx)
        {
            var root = new GameObject("GameSystems");
            ctx.Pause = root.AddComponent<PauseController>();
            ctx.GameManager = root.AddComponent<GameManager>();
            ctx.Eraser = root.AddComponent<EraserController>();
            ctx.Village = root.AddComponent<VillageManager>();
            ctx.Dungeon = root.AddComponent<DungeonFlowController>();
            ctx.FlowCoordinator = root.AddComponent<MvpFlowCoordinator>();
            ctx.AudioBridge = root.AddComponent<GameEventAudioBridge>();
            ctx.VfxBridge = root.AddComponent<GameEventVfxBridge>();

            var audioSo = new SerializedObject(ctx.AudioBridge);
            SetObj(audioSo, "gameManager", ctx.GameManager);
            SetObj(audioSo, "audioSource", root.GetComponent<AudioSource>());
            audioSo.ApplyModifiedPropertiesWithoutUndo();

            var vfxSo = new SerializedObject(ctx.VfxBridge);
            SetObj(vfxSo, "gameManager", ctx.GameManager);
            SetObj(vfxSo, "accessibilitySettings", ctx.Accessibility);
            SetObj(vfxSo, "inkMaterial", ctx.CharcoalInk);
            SetObj(vfxSo, "creamMaterial", ctx.PaperCream);
            SetObj(vfxSo, "redMaterial", ctx.EditorRed);
            SetObj(vfxSo, "slateMaterial", ctx.SlateBlue);
            vfxSo.ApplyModifiedPropertiesWithoutUndo();

            var gmSo = new SerializedObject(ctx.GameManager);
            SetObj(gmSo, "tuningConfig", ctx.Tuning);
            SetObj(gmSo, "accessibilitySettings", ctx.Accessibility);
            SetObj(gmSo, "pauseController", ctx.Pause);
            SetInt(gmSo, "defaultTotalRooms", 5);
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            var erSo = new SerializedObject(ctx.Eraser);
            SetObj(erSo, "tuningConfig", ctx.Tuning);
            SetObj(erSo, "accessibilitySettings", ctx.Accessibility);
            SetObj(erSo, "pauseController", ctx.Pause);
            SetObj(erSo, "gameManager", ctx.GameManager);
            erSo.ApplyModifiedPropertiesWithoutUndo();

            var vilSo = new SerializedObject(ctx.Village);
            SetObj(vilSo, "gameManager", ctx.GameManager);
            SetObj(vilSo, "tuningConfig", ctx.Tuning);
            SetInt(vilSo, "maxVillagers", 3);
            vilSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static List<RoomNode> BuildDungeon(BuildContext ctx)
        {
            var root = new GameObject("Dungeon");
            var rooms = new List<RoomNode>();

            for (int i = 0; i < 5; i++)
            {
                Vector3 pos = new Vector3(0f, 0f, i * RoomSpacing);
                bool openNorth = i < 4;
                bool openSouth = i > 0;
                bool openEast = i == 2; // Side treasure room branches off Page 03 (index 2).
                RoomNode room = CreateRoom(root.transform, ctx, i, $"Page {i + 1:00}", pos, false, openNorth, openSouth, openEast, false);
                rooms.Add(room);
            }

            Vector3 sidePos = new Vector3(RoomSpacing, 0f, 2 * RoomSpacing);
            RoomNode sideRoom = CreateRoom(root.transform, ctx, 5, "Page 06", sidePos, true, false, false, false, true);
            rooms.Add(sideRoom);

            BuildDoorTriggers(root.transform, ctx);
            BuildSideTreasureDrops(sideRoom.transform, ctx);
            return rooms;
        }

        private static RoomNode CreateRoom(
            Transform parent,
            BuildContext ctx,
            int index,
            string label,
            Vector3 position,
            bool isSideRoom,
            bool openNorth,
            bool openSouth,
            bool openEast,
            bool openWest)
        {
            var roomGo = new GameObject($"Room_{index:00}_{label.Replace(" ", "")}");
            roomGo.transform.SetParent(parent, false);
            roomGo.transform.position = position;

            var activeRoot = new GameObject("ActiveContent");
            activeRoot.transform.SetParent(roomGo.transform, false);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(roomGo.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.2f, 0f);
            floor.transform.localScale = new Vector3(RoomSize, 0.4f, RoomSize);
            floor.GetComponent<Renderer>().sharedMaterial = isSideRoom ? ctx.SlateBlue : ctx.PaperCream;

            BuildWalls(activeRoot.transform, ctx.CardboardTan, openNorth, openSouth, openEast, openWest);
            var overlay = BuildEraserOverlay(roomGo.transform, ctx.EraserWave);

            var erasedRoot = new GameObject("ErasedVisual");
            erasedRoot.transform.SetParent(roomGo.transform, false);
            erasedRoot.SetActive(false);

            Transform[] anchors = CreateSpawnAnchors(activeRoot.transform, index, isSideRoom);
            var node = roomGo.AddComponent<RoomNode>();
            var so = new SerializedObject(node);
            SetInt(so, "roomIndex", index);
            SetString(so, "pageLabel", label);
            SetBool(so, "isSideTreasureRoom", isSideRoom);
            SetObjectArray(so, "enemySpawnAnchors", anchors);
            SetObj(so, "eraserOverlayRenderer", overlay);
            SetObj(so, "erasedVisualRoot", erasedRoot);
            SetObj(so, "activeContentRoot", activeRoot);
            so.ApplyModifiedPropertiesWithoutUndo();
            return node;
        }

        private static void BuildWalls(Transform parent, Material mat, bool openNorth, bool openSouth, bool openEast, bool openWest)
        {
            float half = RoomSize * 0.5f;
            BuildWallEdge(parent, mat, "Wall_North", new Vector3(0f, 0f, half), true, openNorth);
            BuildWallEdge(parent, mat, "Wall_South", new Vector3(0f, 0f, -half), true, openSouth);
            BuildWallEdge(parent, mat, "Wall_East", new Vector3(half, 0f, 0f), false, openEast);
            BuildWallEdge(parent, mat, "Wall_West", new Vector3(-half, 0f, 0f), false, openWest);
        }

        private static void BuildWallEdge(Transform parent, Material mat, string name, Vector3 center, bool alongX, bool hasDoor)
        {
            if (!hasDoor)
            {
                Vector3 scale = alongX
                    ? new Vector3(RoomSize, WallHeight, WallThickness)
                    : new Vector3(WallThickness, WallHeight, RoomSize);
                CreateWallSegment(parent, mat, name, center + Vector3.up * (WallHeight * 0.5f), scale);
                return;
            }

            float segLen = (RoomSize - DoorGap) * 0.5f;
            float offset = (DoorGap + segLen) * 0.5f;
            Vector3 scaleA = alongX
                ? new Vector3(segLen, WallHeight, WallThickness)
                : new Vector3(WallThickness, WallHeight, segLen);
            Vector3 delta = alongX ? new Vector3(offset, 0f, 0f) : new Vector3(0f, 0f, offset);
            CreateWallSegment(parent, mat, name + "_A", center - delta + Vector3.up * (WallHeight * 0.5f), scaleA);
            CreateWallSegment(parent, mat, name + "_B", center + delta + Vector3.up * (WallHeight * 0.5f), scaleA);
        }

        private static void CreateWallSegment(Transform parent, Material mat, string name, Vector3 pos, Vector3 scale)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = pos;
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static Renderer BuildEraserOverlay(Transform parent, Material eraserMat)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "EraserOverlay";
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(RoomSize, RoomSize, 1f);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            var renderer = quad.GetComponent<Renderer>();
            renderer.sharedMaterial = eraserMat;
            return renderer;
        }

        private static Transform[] CreateSpawnAnchors(Transform parent, int roomIndex, bool isSideRoom)
        {
            if (roomIndex == 0 || isSideRoom)
            {
                return new Transform[0];
            }

            var a = new GameObject("EnemySpawn_A").transform;
            a.SetParent(parent, false);
            a.localPosition = new Vector3(-2.5f, 0.65f, 1.5f);

            var b = new GameObject("EnemySpawn_B").transform;
            b.SetParent(parent, false);
            b.localPosition = new Vector3(2.5f, 0.65f, 2f);

            return roomIndex >= 2 ? new[] { a, b } : new[] { a };
        }

        private static void BuildDoorTriggers(Transform parent, BuildContext ctx)
        {
            float bridgeLen = RoomSpacing - RoomSize + 0.4f;
            for (int i = 0; i < 4; i++)
            {
                float midZ = i * RoomSpacing + (RoomSpacing * 0.5f);
                CreateDoorBridge(parent, ctx.CardboardTan, $"Bridge_{i}_{i + 1}", new Vector3(0f, -0.1f, midZ), new Vector3(DoorGap + 0.6f, 0.2f, bridgeLen));
                CreateDoorTrigger(parent, ctx.Dungeon, $"Door_{i}_To_{i + 1}", new Vector3(0f, 1f, midZ + 1.2f), i + 1, new Vector3(DoorGap, 2.2f, 1.4f));
                CreateDoorTrigger(parent, ctx.Dungeon, $"Door_{i + 1}_To_{i}", new Vector3(0f, 1f, midZ - 1.2f), i, new Vector3(DoorGap, 2.2f, 1.4f));
            }

            float page3Z = 2 * RoomSpacing;
            float sideMidX = RoomSpacing * 0.5f;
            CreateDoorBridge(parent, ctx.CardboardTan, "Bridge_2_Side", new Vector3(sideMidX, -0.1f, page3Z), new Vector3(bridgeLen, 0.2f, DoorGap + 0.6f));
            CreateDoorTrigger(parent, ctx.Dungeon, "Door_2_To_Side", new Vector3(sideMidX + 1.2f, 1f, page3Z), 5, new Vector3(1.4f, 2.2f, DoorGap));
            CreateDoorTrigger(parent, ctx.Dungeon, "Door_Side_To_2", new Vector3(sideMidX - 1.2f, 1f, page3Z), 2, new Vector3(1.4f, 2.2f, DoorGap));
        }

        private static void CreateDoorBridge(Transform parent, Material mat, string name, Vector3 pos, Vector3 size)
        {
            var bridge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bridge.name = name;
            bridge.transform.SetParent(parent, false);
            bridge.transform.position = pos;
            bridge.transform.localScale = size;
            bridge.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateDoorTrigger(Transform parent, DungeonFlowController flow, string name, Vector3 pos, int targetRoom, Vector3 triggerSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = triggerSize;

            var trigger = go.AddComponent<RoomDoorTrigger>();
            var so = new SerializedObject(trigger);
            SetInt(so, "targetRoomIndex", targetRoom);
            SetObj(so, "flowController", flow);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildSideTreasureDrops(Transform sideRoom, BuildContext ctx)
        {
            Vector3[] offsets =
            {
                new Vector3(-1.5f, 0.35f, 0f),
                new Vector3(0f, 0.35f, 0.8f),
                new Vector3(1.5f, 0.35f, 0f)
            };

            var prefabAsset = ctx.PaperDropPrefab != null
                ? ctx.PaperDropPrefab.gameObject
                : AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/PaperDrop.prefab");
            if (prefabAsset == null)
            {
                Debug.LogError("PaperDrop prefab asset missing at " + PrefabsFolder);
                return;
            }

            for (int i = 0; i < offsets.Length; i++)
            {
                var go = PrefabUtility.InstantiatePrefab(prefabAsset, sideRoom) as GameObject;
                if (go == null)
                {
                    Debug.LogError("Failed to instantiate PaperDrop prefab.");
                    continue;
                }

                go.name = $"TreasurePaper_{i + 1}";
                go.transform.localPosition = offsets[i];
                var drop = go.GetComponent<PaperDrop>();
                if (drop == null)
                {
                    continue;
                }

                var so = new SerializedObject(drop);
                SetInt(so, "_paperAmount", 3);
                SetObj(so, "_gameManager", ctx.GameManager);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildPlayer(BuildContext ctx)
        {
            var go = new GameObject("Player");
            go.tag = "Player";
            go.transform.position = new Vector3(0f, 1f, -2.5f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "PaperCutoutBody";
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = Vector3.zero;
            body.transform.localScale = new Vector3(0.75f, 0.9f, 0.25f);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.GetComponent<Renderer>().sharedMaterial = ctx.PlayerFade;

            var muzzle = new GameObject("MuzzlePoint").transform;
            muzzle.SetParent(go.transform, false);
            muzzle.localPosition = new Vector3(0f, 0.1f, 0.65f);

            var slashOrigin = new GameObject("SlashOrigin").transform;
            slashOrigin.SetParent(go.transform, false);
            slashOrigin.localPosition = new Vector3(0f, 0.1f, 0.5f);

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;

            var input = go.AddComponent<PlayerInputReader>();
            var controller = go.AddComponent<PlayerController>();
            var health = go.AddComponent<PlayerHealth>();
            var hitstop = go.AddComponent<HitstopController>();
            var pistol = go.AddComponent<StaplePistol>();
            var slash = go.AddComponent<RulerSlash>();

            var visualFeel = body.AddComponent<PaperFlipAndSquashVisual>();

            WirePlayerComponents(ctx, input, controller, health, hitstop, pistol, slash, muzzle, slashOrigin);
            var vfSo = new SerializedObject(visualFeel);
            SetObj(vfSo, "_playerController", controller);
            SetObj(vfSo, "_inputReader", input);
            SetObj(vfSo, "_pauseController", ctx.Pause);
            SetObj(vfSo, "_staplePistol", pistol);
            vfSo.ApplyModifiedPropertiesWithoutUndo();
            ctx.Player = controller;
            ctx.PlayerHealth = health;
        }

        private static void WirePlayerComponents(
            BuildContext ctx,
            PlayerInputReader input,
            PlayerController controller,
            PlayerHealth health,
            HitstopController hitstop,
            StaplePistol pistol,
            RulerSlash slash,
            Transform muzzle,
            Transform slashOrigin)
        {
            var pcSo = new SerializedObject(controller);
            SetObj(pcSo, "_tuningConfig", ctx.Tuning);
            SetObj(pcSo, "_inputReader", input);
            SetObj(pcSo, "_pauseController", ctx.Pause);
            SetObj(pcSo, "_villageManager", ctx.Village);
            SetObj(pcSo, "_rulerSlash", slash);
            SetObj(pcSo, "_aimCamera", ctx.MainCamera);
            pcSo.ApplyModifiedPropertiesWithoutUndo();

            var phSo = new SerializedObject(health);
            SetObj(phSo, "_tuningConfig", ctx.Tuning);
            SetObj(phSo, "_pauseController", ctx.Pause);
            SetObj(phSo, "_playerController", controller);
            SetObj(phSo, "_villageManager", ctx.Village);
            phSo.ApplyModifiedPropertiesWithoutUndo();

            var hsSo = new SerializedObject(hitstop);
            SetObj(hsSo, "_tuningConfig", ctx.Tuning);
            SetObj(hsSo, "_pauseController", ctx.Pause);
            hsSo.ApplyModifiedPropertiesWithoutUndo();

            var spSo = new SerializedObject(pistol);
            SetObj(spSo, "_tuningConfig", ctx.Tuning);
            SetObj(spSo, "_gameManager", ctx.GameManager);
            SetObj(spSo, "_inputReader", input);
            SetObj(spSo, "_playerController", controller);
            SetObj(spSo, "_pauseController", ctx.Pause);
            SetObj(spSo, "_villageManager", ctx.Village);
            SetObj(spSo, "_muzzlePoint", muzzle);
            SetObj(spSo, "_projectilePrefab", ctx.StapleBoltPrefab);
            spSo.ApplyModifiedPropertiesWithoutUndo();

            var rsSo = new SerializedObject(slash);
            SetObj(rsSo, "_tuningConfig", ctx.Tuning);
            SetObj(rsSo, "_gameManager", ctx.GameManager);
            SetObj(rsSo, "_inputReader", input);
            SetObj(rsSo, "_playerController", controller);
            SetObj(rsSo, "_pauseController", ctx.Pause);
            SetObj(rsSo, "_villageManager", ctx.Village);
            SetObj(rsSo, "_hitstopController", hitstop);
            SetObj(rsSo, "_slashOrigin", slashOrigin);
            rsSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireDungeonAndEnemies(BuildContext ctx, List<RoomNode> rooms)
        {
            var spawnPoint = new GameObject("PlayerSpawnPoint").transform;
            spawnPoint.SetParent(rooms[0].transform, false);
            spawnPoint.localPosition = new Vector3(0f, 1f, -2.5f);
            ctx.SpawnPoint = spawnPoint;

            var extraction = BuildExtractionZone(rooms[0].transform, ctx);
            var pickup = BuildComponentPickup(rooms[4].transform, ctx);

            var dfSo = new SerializedObject(ctx.Dungeon);
            SetObjectArray(dfSo, "rooms", rooms.ToArray());
            SetObj(dfSo, "componentPickup", pickup);
            SetObj(dfSo, "extractionZone", extraction);
            SetObj(dfSo, "playerSpawnPoint", spawnPoint);
            SetObj(dfSo, "eraserController", ctx.Eraser);
            SetObj(dfSo, "accessibilitySettings", ctx.Accessibility);
            SetObj(dfSo, "pauseController", ctx.Pause);
            SetObj(dfSo, "gameManager", ctx.GameManager);
            dfSo.ApplyModifiedPropertiesWithoutUndo();

            for (int i = 1; i < 5; i++)
            {
                CreateRoomSpawner(rooms[i], ctx);
            }
        }

        private static ExtractionZone BuildExtractionZone(Transform room0, BuildContext ctx)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "ExtractionZone";
            go.transform.SetParent(room0, false);
            go.transform.localPosition = new Vector3(0f, 0.04f, -3.5f);
            go.transform.localScale = new Vector3(2.8f, 0.05f, 2.8f);
            go.GetComponent<Collider>().isTrigger = true;
            go.GetComponent<Renderer>().sharedMaterial = ctx.SlateBlue;

            var highlight = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            highlight.name = "ReadyHighlight";
            highlight.transform.SetParent(go.transform, false);
            highlight.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            highlight.transform.localScale = new Vector3(1.1f, 0.5f, 1.1f);
            Object.DestroyImmediate(highlight.GetComponent<Collider>());
            highlight.GetComponent<Renderer>().sharedMaterial = ctx.PaperCream;
            highlight.SetActive(false);

            var zone = go.AddComponent<ExtractionZone>();
            var so = new SerializedObject(zone);
            SetObj(so, "flowController", ctx.Dungeon);
            SetObj(so, "readyHighlight", highlight);
            so.ApplyModifiedPropertiesWithoutUndo();
            return zone;
        }

        private static ComponentPickup BuildComponentPickup(Transform room4, BuildContext ctx)
        {
            var go = new GameObject("ComponentPickup");
            go.transform.SetParent(room4, false);
            go.transform.localPosition = new Vector3(0f, 0.9f, 2.5f);
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.85f;

            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = "ComponentVisual";
            visual.transform.SetParent(go.transform, false);
            visual.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            visual.transform.localScale = Vector3.one * 0.65f;
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.GetComponent<Renderer>().sharedMaterial = ctx.EditorRed;

            var pickup = go.AddComponent<ComponentPickup>();
            var so = new SerializedObject(pickup);
            SetObj(so, "flowController", ctx.Dungeon);
            SetObj(so, "visualRoot", visual);
            so.ApplyModifiedPropertiesWithoutUndo();
            return pickup;
        }

        private static void CreateRoomSpawner(RoomNode room, BuildContext ctx)
        {
            var spawnerGo = new GameObject("EnemySpawner");
            spawnerGo.transform.SetParent(room.transform, false);
            var spawner = spawnerGo.AddComponent<EnemySpawner>();

            var so = new SerializedObject(spawner);
            SetObj(so, "_accessibilitySettings", ctx.Accessibility);
            SetObj(so, "_pauseController", ctx.Pause);
            SetObj(so, "_eraserController", ctx.Eraser);
            SetObj(so, "_gameManager", ctx.GameManager);
            SetObj(so, "_paperDropPrefab", ctx.PaperDropPrefab);
            SetObj(so, "_targetPlayer", ctx.Player.transform);
            SetBool(so, "_spawnOnStart", false);

            SerializedProperty entries = so.FindProperty("_entries");
            IReadOnlyList<Transform> anchors = room.EnemySpawnAnchors;
            entries.arraySize = anchors.Count;
            for (int i = 0; i < anchors.Count; i++)
            {
                SerializedProperty elem = entries.GetArrayElementAtIndex(i);
                EnemyBase prefab = ctx.InkBlobPrefab;
                EnemyStatsConfig stats = ctx.InkBlobStats;
                if (room.RoomIndex == 2 && i == 1)
                {
                    prefab = ctx.ScrapSkitterPrefab;
                    stats = ctx.ScrapSkitterStats;
                }
                else if (room.RoomIndex == 3 && i == 1)
                {
                    prefab = ctx.StapleHoundPrefab;
                    stats = ctx.StapleHoundStats;
                }

                elem.FindPropertyRelative("Prefab").objectReferenceValue = prefab;
                elem.FindPropertyRelative("StatsConfig").objectReferenceValue = stats;
                elem.FindPropertyRelative("SpawnPoint").objectReferenceValue = anchors[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            ctx.EnemySpawners.Add(spawner);
        }

        private static void WireFlowCoordinator(BuildContext ctx)
        {
            var so = new SerializedObject(ctx.FlowCoordinator);
            SetObj(so, "gameManager", ctx.GameManager);
            SetObj(so, "villageManager", ctx.Village);
            SetObj(so, "dungeonFlow", ctx.Dungeon);
            SetObj(so, "playerHealth", ctx.PlayerHealth);
            SetObj(so, "playerController", ctx.Player);
            SetObjectArray(so, "enemySpawners", ctx.EnemySpawners.ToArray());
            SetObj(so, "spawnPoint", ctx.SpawnPoint);
            SetObj(so, "mainMenuView", ctx.MainMenuView);
            SetObj(so, "storyPanelView", ctx.StoryPanelView);
            SetObj(so, "pauseMenuView", ctx.PauseMenuView);
            SetObj(so, "villageUpgradeView", ctx.VillageUpgradeView);
            SetObj(so, "diegeticHudView", ctx.DiegeticHudView);
            SetInt(so, "closingStoryVillagerTarget", 1);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireCameraShake(BuildContext ctx)
        {
            if (ctx.FollowCamera != null)
            {
                var fcSo = new SerializedObject(ctx.FollowCamera);
                SetObj(fcSo, "target", ctx.Player != null ? ctx.Player.transform : null);
                SetObj(fcSo, "gameManager", ctx.GameManager);
                SetObj(fcSo, "tuningConfig", ctx.Tuning);
                SerializedProperty offsetProp = fcSo.FindProperty("followOffset");
                if (offsetProp != null)
                {
                    offsetProp.vector3Value = new Vector3(0f, 12.5f, -8f);
                }

                fcSo.ApplyModifiedPropertiesWithoutUndo();
            }

            var shake = ctx.MainCamera.GetComponent<ScreenShakeController>();
            var so = new SerializedObject(shake);
            SetObj(so, "accessibilitySettings", ctx.Accessibility);
            SetObj(so, "pauseController", ctx.Pause);
            SetObj(so, "gameManager", ctx.GameManager);
            SetObj(so, "targetTransform", ctx.MainCamera.transform);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildUiCanvas(BuildContext ctx)
        {
            EnsureEventSystem();
            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            BuildDiegeticHudView(canvasGo.transform, ctx);
            BuildMainMenuView(canvasGo.transform, ctx);
            BuildStoryPanelView(canvasGo.transform, ctx);
            BuildPauseMenuView(canvasGo.transform, ctx);
            BuildVillageUpgradeView(canvasGo.transform, ctx);

            ctx.FloatingFeedback = canvasGo.AddComponent<FloatingFeedbackBridge>();
            var fbSo = new SerializedObject(ctx.FloatingFeedback);
            SetObj(fbSo, "gameManager", ctx.GameManager);
            SetObj(fbSo, "targetCamera", ctx.MainCamera);
            SetObj(fbSo, "canvasRect", canvasGo.GetComponent<RectTransform>());
            SetObj(fbSo, "uiFont", ctx.UiFont);
            fbSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        private static void BuildDiegeticHudView(Transform canvas, BuildContext ctx)
        {
            var root = CreateFullScreenPanel(canvas, "DiegeticHudView", Color.clear);
            var view = root.AddComponent<DiegeticHudView>();

            var pencil = CreateOverlayImage(root.transform, "PencilEdgeOverlay", new Color(CharcoalInk.r, CharcoalInk.g, CharcoalInk.b, 0f));
            var vignette = CreateOverlayImage(root.transform, "VignetteOverlay", new Color(CharcoalInk.r, CharcoalInk.g, CharcoalInk.b, 0f));
            var eraser = CreateOverlayImage(root.transform, "EraserWarningOverlay", new Color(WarmCream.r, WarmCream.g, WarmCream.b, 0f));
            var pageText = CreateText(root.transform, "PageLabelText", "Page 01", ctx.UiFont, 32, CharcoalInk, TextAnchor.UpperRight);
            SetAnchoredRect(pageText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -32f), new Vector2(260f, 48f));

            var so = new SerializedObject(view);
            SetObj(so, "hudRoot", root);
            SetObj(so, "pencilEdgeOverlay", pencil);
            SetObj(so, "vignetteOverlay", vignette);
            SetObj(so, "eraserWarningOverlay", eraser);
            SetObj(so, "pageLabelText", pageText);
            SetObj(so, "playerHealth", ctx.PlayerHealth);
            SetObj(so, "dungeonFlowController", ctx.Dungeon);
            SetObj(so, "eraserController", ctx.Eraser);
            SetObj(so, "accessibilitySettings", ctx.Accessibility);
            so.ApplyModifiedPropertiesWithoutUndo();
            ctx.DiegeticHudView = view;
        }

        private static void BuildMainMenuView(Transform canvas, BuildContext ctx)
        {
            var root = CreateFullScreenPanel(canvas, "MainMenuView", WarmCream);
            var view = root.AddComponent<MainMenuView>();

            var title = CreateText(root.transform, "TitleText", "Lost in Folds", ctx.UiFont, 64, CharcoalInk, TextAnchor.MiddleCenter);
            SetAnchoredRect(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 160f), new Vector2(720f, 96f));

            var playBtn = CreateButton(root.transform, "PlayButton", "Play", ctx.UiFont, new Vector2(0f, 20f));
            var flashToggle = CreateToggle(root.transform, "DisableWhiteFlashToggle", "Disable White Flash", ctx.UiFont, new Vector2(0f, -70f));
            var shakeToggle = CreateToggle(root.transform, "DisableScreenShakeToggle", "Disable Screen Shake", ctx.UiFont, new Vector2(0f, -130f));

            var so = new SerializedObject(view);
            SetObj(so, "menuRoot", root);
            SetObj(so, "titleText", title);
            SetObj(so, "playButton", playBtn);
            SetObj(so, "disableWhiteFlashToggle", flashToggle);
            SetObj(so, "disableScreenShakeToggle", shakeToggle);
            SetObj(so, "accessibilitySettings", ctx.Accessibility);
            so.ApplyModifiedPropertiesWithoutUndo();
            ctx.MainMenuView = view;
        }

        private static void BuildStoryPanelView(Transform canvas, BuildContext ctx)
        {
            var host = CreateViewHost(canvas, "StoryPanelView");
            var view = host.AddComponent<StoryPanelView>();
            var content = CreateFullScreenPanel(host.transform, "Content", WarmCream);

            var idxText = CreateText(content.transform, "PanelIndexText", "1 / 3", ctx.UiFont, 24, SlateBlue, TextAnchor.MiddleCenter);
            SetAnchoredRect(idxText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(320f, 40f));

            var body = CreateText(content.transform, "BodyText", "A folded village fades at the edge of the notebook.", ctx.UiFont, 32, CharcoalInk, TextAnchor.MiddleCenter);
            SetAnchoredRect(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 180f));

            var nextBtn = CreateButton(content.transform, "NextButton", "Next", ctx.UiFont, new Vector2(-130f, -160f));
            var skipBtn = CreateButton(content.transform, "SkipButton", "Skip", ctx.UiFont, new Vector2(130f, -160f));
            content.SetActive(false);

            var so = new SerializedObject(view);
            SetObj(so, "panelRoot", content);
            SetObj(so, "panelIndexText", idxText);
            SetObj(so, "bodyText", body);
            SetObj(so, "nextButton", nextBtn);
            SetObj(so, "skipButton", skipBtn);
            so.ApplyModifiedPropertiesWithoutUndo();
            ctx.StoryPanelView = view;
        }

        private static void BuildPauseMenuView(Transform canvas, BuildContext ctx)
        {
            var host = CreateViewHost(canvas, "PauseMenuView");
            var view = host.AddComponent<PauseMenuView>();
            var content = CreateFullScreenPanel(host.transform, "Content", new Color(WarmCream.r, WarmCream.g, WarmCream.b, 0.92f));

            var resumeBtn = CreateButton(content.transform, "ResumeButton", "Resume", ctx.UiFont, new Vector2(0f, 110f));
            var flashToggle = CreateToggle(content.transform, "DisableWhiteFlashToggle", "Disable White Flash", ctx.UiFont, new Vector2(0f, 30f));
            var shakeToggle = CreateToggle(content.transform, "DisableScreenShakeToggle", "Disable Screen Shake", ctx.UiFont, new Vector2(0f, -30f));
            var menuBtn = CreateButton(content.transform, "ReturnToMenuButton", "Return to Menu", ctx.UiFont, new Vector2(0f, -120f));
            content.SetActive(false);

            var so = new SerializedObject(view);
            SetObj(so, "pauseRoot", content);
            SetObj(so, "resumeButton", resumeBtn);
            SetObj(so, "disableWhiteFlashToggle", flashToggle);
            SetObj(so, "disableScreenShakeToggle", shakeToggle);
            SetObj(so, "returnToMenuButton", menuBtn);
            SetObj(so, "pauseController", ctx.Pause);
            SetObj(so, "accessibilitySettings", ctx.Accessibility);
            so.ApplyModifiedPropertiesWithoutUndo();
            ctx.PauseMenuView = view;
        }

        private static void BuildVillageUpgradeView(Transform canvas, BuildContext ctx)
        {
            var host = CreateViewHost(canvas, "VillageUpgradeView");
            var view = host.AddComponent<VillageUpgradeView>();
            var content = CreateFullScreenPanel(host.transform, "Content", WarmCream);

            var paperText = CreateText(content.transform, "BankedPaperText", "Paper: 0", ctx.UiFont, 30, CharcoalInk, TextAnchor.MiddleCenter);
            SetAnchoredRect(paperText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(520f, 44f));

            var villagersText = CreateText(content.transform, "VillagersText", "Restored Villagers: 0 / 3", ctx.UiFont, 28, CharcoalInk, TextAnchor.MiddleCenter);
            SetAnchoredRect(villagersText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(520f, 44f));

            var statusText = CreateText(content.transform, "StatusText", "Choose a villager or upgrade.", ctx.UiFont, 22, SlateBlue, TextAnchor.MiddleCenter);
            SetAnchoredRect(statusText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -240f), new Vector2(640f, 40f));

            var restoreBtn = CreateButton(content.transform, "RestoreVillagerButton", "Restore Villager", ctx.UiFont, new Vector2(0f, 90f));
            var dodgeBtn = CreateButton(content.transform, "FasterDodgeButton", "Faster Dodge", ctx.UiFont, new Vector2(-260f, 0f));
            var hpBtn = CreateButton(content.transform, "HigherHpButton", "Higher HP", ctx.UiFont, new Vector2(0f, 0f));
            var dmgBtn = CreateButton(content.transform, "HigherDamageButton", "Higher Damage", ctx.UiFont, new Vector2(260f, 0f));
            var startBtn = CreateButton(content.transform, "StartRunButton", "Start Run", ctx.UiFont, new Vector2(0f, -120f));
            content.SetActive(false);

            var so = new SerializedObject(view);
            SetObj(so, "villageRoot", content);
            SetObj(so, "bankedPaperText", paperText);
            SetObj(so, "villagersText", villagersText);
            SetObj(so, "statusText", statusText);
            SetObj(so, "restoreVillagerButton", restoreBtn);
            SetObj(so, "fasterDodgeButton", dodgeBtn);
            SetObj(so, "higherHpButton", hpBtn);
            SetObj(so, "higherDamageButton", dmgBtn);
            SetObj(so, "startRunButton", startBtn);
            SetObj(so, "villageManager", ctx.Village);
            SetObj(so, "tuningConfig", ctx.Tuning);
            so.ApplyModifiedPropertiesWithoutUndo();
            ctx.VillageUpgradeView = view;
        }

        private static GameObject CreateViewHost(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return go;
        }

        private static GameObject CreateFullScreenPanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = color.a > 0.01f;
            return go;
        }

        private static Image CreateOverlayImage(Transform parent, string name, Color color)
        {
            var go = CreateFullScreenPanel(parent, name, color);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        private static Text CreateText(Transform parent, string name, string content, Font font, int size, Color color, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.text = content;
            text.color = color;
            text.alignment = align;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, Font font, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            SetAnchoredRect(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(220f, 56f));
            go.GetComponent<Image>().color = KraftTan;
            var text = CreateText(go.transform, "Label", label, font, 24, CharcoalInk, TextAnchor.MiddleCenter);
            SetAnchoredRect(text.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return go.GetComponent<Button>();
        }

        private static Toggle CreateToggle(Transform parent, string name, string label, Font font, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Toggle));
            go.transform.SetParent(parent, false);
            SetAnchoredRect(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(360f, 40f));

            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            SetAnchoredRect(bg.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(28f, 28f));
            bg.GetComponent<Image>().color = KraftTan;

            var check = new GameObject("Checkmark", typeof(RectTransform), typeof(Image));
            check.transform.SetParent(bg.transform, false);
            SetAnchoredRect(check.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 18f));
            check.GetComponent<Image>().color = CharcoalInk;

            var text = CreateText(go.transform, "Label", label, font, 22, CharcoalInk, TextAnchor.MiddleLeft);
            SetAnchoredRect(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(28f, 0f), new Vector2(-56f, 36f));

            var toggle = go.GetComponent<Toggle>();
            toggle.targetGraphic = bg.GetComponent<Image>();
            toggle.graphic = check.GetComponent<Image>();
            toggle.isOn = false;
            return toggle;
        }

        private static void SetAnchoredRect(RectTransform rt, Vector2 min, Vector2 max, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static Font ResolveUiFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font != null ? font : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static Color HexColor(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color color) ? color : Color.white;
        }

        private static void SetObj(SerializedObject so, string prop, Object val)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null)
            {
                p.objectReferenceValue = val;
            }
        }

        private static EnemyStatsConfig CreateOrLoadEnemyStats(
            string path,
            string enemyName,
            float maxHealth,
            float contactDamage,
            float moveSpeed,
            float attackCooldown,
            float projectileSpeed,
            float projectileDamage,
            int paperDropCount)
        {
            EnemyStatsConfig existing = AssetDatabase.LoadAssetAtPath<EnemyStatsConfig>(path);
            if (existing != null)
            {
                return existing;
            }

            EnemyStatsConfig stats = ScriptableObject.CreateInstance<EnemyStatsConfig>();
            AssetDatabase.CreateAsset(stats, path);
            var so = new SerializedObject(stats);
            SetString(so, "enemyName", enemyName);
            SetFloat(so, "maxHealth", maxHealth);
            SetFloat(so, "contactDamage", contactDamage);
            SetFloat(so, "moveSpeed", moveSpeed);
            SetFloat(so, "attackCooldown", attackCooldown);
            SetFloat(so, "projectileSpeed", projectileSpeed);
            SetFloat(so, "projectileDamage", projectileDamage);
            SetInt(so, "paperDropCount", paperDropCount);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(stats);
            return stats;
        }

        private static void SetFloat(SerializedObject so, string prop, float val)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null)
            {
                p.floatValue = val;
            }
        }

        private static void SetInt(SerializedObject so, string prop, int val)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null)
            {
                p.intValue = val;
            }
        }

        private static void SetBool(SerializedObject so, string prop, bool val)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null)
            {
                p.boolValue = val;
            }
        }

        private static void SetString(SerializedObject so, string prop, string val)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p != null)
            {
                p.stringValue = val;
            }
        }

        private static void SetObjectArray(SerializedObject so, string prop, Object[] values)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p == null)
            {
                return;
            }

            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }
    }
}
#endif
