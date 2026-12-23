#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using LostInFolds.Audio;
using LostInFolds.Combat;
using LostInFolds.Core;
using LostInFolds.Data;
using LostInFolds.Enemies;
using LostInFolds.Eraser;
using LostInFolds.Player;
using LostInFolds.UI;
using LostInFolds.Village;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LostInFolds.Editor
{
    /// <summary>
    /// Idempotent Editor builder for the Lost in Folds Movement &amp; Combat Gym scene.
    /// Includes slope lab (15/30/44/55 deg), stairs lab (0.18/0.28/0.45m), dodge corridors,
    /// and a live enemy-summoning sandbox to test combat feedback.
    /// </summary>
    public static class GymSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/MovementCombatGym.unity";
        private const string DataFolder = "Assets/Data";
        private const string MaterialsFolder = "Assets/Materials";
        private const string PrefabsFolder = "Assets/Prefabs";
        // PrototypeScene's camera (far away, low, narrow lens), turned to look along the gym's +Z and measured from
        // the player's capsule centre instead of the feet.
        private static readonly Vector3 CameraOffset = new Vector3(-2.52f, 7.53f, -34.22f);
        private static readonly Vector3 CameraEuler = new Vector3(13.2f, 4.81f, 1.1f);
        private static readonly Vector3 PlayerSpawn = new Vector3(0f, 1f, 0f);
        private const float CameraFieldOfView = 19.7f;
        private const string KimiPrefabPath = PrefabsFolder + "/KimiVisual.prefab";
        private const string ScenesFolder = "Assets/Scenes";

        private const string TuningPath = "Assets/Data/DefaultGameTuning.asset";
        private const string InkBlobStatsPath = "Assets/Data/InkBlobStats.asset";
        private const string ScrapSkitterStatsPath = "Assets/Data/ScrapSkitterStats.asset";
        private const string StapleHoundStatsPath = "Assets/Data/StapleHoundStats.asset";
        private const string AccessibilityPath = "Assets/Data/AccessibilitySettings.asset";

        private static readonly Color WarmCream = HexColor("#F4EBDD");
        private static readonly Color KraftTan = HexColor("#C9A882");
        private static readonly Color CharcoalInk = HexColor("#2B2B2B");
        private static readonly Color EditorRed = HexColor("#C0392B");
        private static readonly Color SlateBlue = HexColor("#7A8DA6");

        private sealed class GymContext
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
            public Projectile StapleBoltPrefab;
            public PaperDrop PaperDropPrefab;
            public InkBlobEnemy InkBlobPrefab;
            public ScrapSkitterEnemy ScrapSkitterPrefab;
            public StapleHoundEnemy StapleHoundPrefab;
            public PauseController Pause;
            public GameManager GameManager;
            public EraserController Eraser;
            public VillageManager Village;
            public GameEventAudioBridge AudioBridge;
            public GameEventVfxBridge VfxBridge;
            public FloatingFeedbackBridge FloatingFeedback;
            public FollowCameraController FollowCamera;
            public PlayerController Player;
            public PlayerHealth PlayerHealth;
            public Transform PlayerResetAnchor;
            public DiegeticHudView DiegeticHudView;
            public Camera MainCamera;
            public Font UiFont;
            public Transform[] SpawnAnchors;
            public GymSandboxController Sandbox;
        }

        [MenuItem("Lost in Folds/Build Movement & Combat Gym")]
        public static void BuildMovementCombatGym()
        {
            if (!AssetDatabase.IsValidFolder(ScenesFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ctx = LoadContext();

            BuildLightingAndCamera(ctx);
            BuildGameSystems(ctx);
            BuildGymGeometry(ctx);
            BuildPlayer(ctx);
            WireCameraAndShake(ctx);
            BuildGymSandboxAndUi(ctx);

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("Built Lost in Folds Movement & Combat Gym at " + ScenePath);
        }

        private static GymContext LoadContext()
        {
            var ctx = new GymContext
            {
                Tuning = AssetDatabase.LoadAssetAtPath<GameTuningConfig>(TuningPath),
                InkBlobStats = AssetDatabase.LoadAssetAtPath<EnemyStatsConfig>(InkBlobStatsPath),
                ScrapSkitterStats = AssetDatabase.LoadAssetAtPath<EnemyStatsConfig>(ScrapSkitterStatsPath),
                StapleHoundStats = AssetDatabase.LoadAssetAtPath<EnemyStatsConfig>(StapleHoundStatsPath),
                Accessibility = AssetDatabase.LoadAssetAtPath<AccessibilitySettings>(AccessibilityPath),
                PaperCream = LoadMat("Mat_PaperCream", WarmCream),
                CardboardTan = LoadMat("Mat_CardboardTan", KraftTan),
                CharcoalInk = LoadMat("Mat_CharcoalInk", CharcoalInk),
                EditorRed = LoadMat("Mat_EditorRed", EditorRed),
                SlateBlue = LoadMat("Mat_SlateBlue", SlateBlue),
                StapleBoltPrefab = LoadPrefab<Projectile>($"{PrefabsFolder}/StapleBolt.prefab"),
                PaperDropPrefab = LoadPrefab<PaperDrop>($"{PrefabsFolder}/PaperDrop.prefab"),
                InkBlobPrefab = LoadPrefab<InkBlobEnemy>($"{PrefabsFolder}/InkBlobEnemy.prefab"),
                ScrapSkitterPrefab = LoadPrefab<ScrapSkitterEnemy>($"{PrefabsFolder}/ScrapSkitterEnemy.prefab"),
                StapleHoundPrefab = LoadPrefab<StapleHoundEnemy>($"{PrefabsFolder}/StapleHoundEnemy.prefab"),
                UiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
            };

            return ctx;
        }

        private static Material LoadMat(string name, Color fallbackColor)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
            {
                return mat;
            }

            Shader shader = Shader.Find("LostInFolds/PaperCraftLit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", fallbackColor);
            return mat;
        }

        private static T LoadPrefab<T>(string path) where T : Component
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return go != null ? go.GetComponent<T>() : null;
        }

        private static void BuildLightingAndCamera(GymContext ctx)
        {
            RenderSettings.ambientLight = WarmCream * 0.65f;

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.97f, 0.92f);
            light.intensity = 1.15f;
            lightGo.transform.rotation = Quaternion.Euler(52f, -28f, 0f);

            var rigGo = new GameObject("CameraRig");
            rigGo.transform.position = PlayerSpawn + CameraOffset;
            ctx.FollowCamera = rigGo.AddComponent<FollowCameraController>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(rigGo.transform, false);
            camGo.transform.localPosition = Vector3.zero;
            camGo.transform.localRotation = Quaternion.Euler(CameraEuler);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = WarmCream;
            cam.fieldOfView = CameraFieldOfView;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<ScreenShakeController>();
            ctx.MainCamera = cam;
        }

        private static void BuildGameSystems(GymContext ctx)
        {
            var root = new GameObject("GameSystems");
            ctx.Pause = root.AddComponent<PauseController>();
            ctx.GameManager = root.AddComponent<GameManager>();
            ctx.Eraser = root.AddComponent<EraserController>();
            ctx.Village = root.AddComponent<VillageManager>();
            ctx.AudioBridge = root.AddComponent<GameEventAudioBridge>();
            ctx.VfxBridge = root.AddComponent<GameEventVfxBridge>();

            var gmSo = new SerializedObject(ctx.GameManager);
            SetObj(gmSo, "tuningConfig", ctx.Tuning);
            SetObj(gmSo, "accessibilitySettings", ctx.Accessibility);
            SetObj(gmSo, "pauseController", ctx.Pause);
            SetInt(gmSo, "defaultTotalRooms", 5);
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            var audioSo = new SerializedObject(ctx.AudioBridge);
            SetObj(audioSo, "gameManager", ctx.GameManager);
            audioSo.ApplyModifiedPropertiesWithoutUndo();

            var vfxSo = new SerializedObject(ctx.VfxBridge);
            SetObj(vfxSo, "gameManager", ctx.GameManager);
            SetObj(vfxSo, "accessibilitySettings", ctx.Accessibility);
            SetObj(vfxSo, "inkMaterial", ctx.CharcoalInk);
            SetObj(vfxSo, "creamMaterial", ctx.PaperCream);
            SetObj(vfxSo, "redMaterial", ctx.EditorRed);
            SetObj(vfxSo, "slateMaterial", ctx.SlateBlue);
            vfxSo.ApplyModifiedPropertiesWithoutUndo();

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

        private static void BuildGymGeometry(GymContext ctx)
        {
            var gymRoot = new GameObject("GymEnvironment").transform;

            // Main 38x38 paper floor
            CreateBlock(gymRoot, "GymFloor", new Vector3(0f, -0.5f, 0f), new Vector3(38f, 1f, 38f), ctx.PaperCream);

            // Outer boundary walls
            CreateBlock(gymRoot, "Wall_North", new Vector3(0f, 1.2f, 19f), new Vector3(38.5f, 2.4f, 0.5f), ctx.CardboardTan);
            // Stands between the low camera and the player, so it blocks movement without being drawn.
            GameObject southWall = CreateBlock(gymRoot, "Wall_South", new Vector3(0f, 1.2f, -19f), new Vector3(38.5f, 2.4f, 0.5f), ctx.CardboardTan);
            southWall.GetComponent<Renderer>().enabled = false;
            CreateBlock(gymRoot, "Wall_East", new Vector3(19f, 1.2f, 0f), new Vector3(0.5f, 2.4f, 38.5f), ctx.CardboardTan);
            CreateBlock(gymRoot, "Wall_West", new Vector3(-19f, 1.2f, 0f), new Vector3(0.5f, 2.4f, 38.5f), ctx.CardboardTan);

            // Start pad
            CreateBlock(gymRoot, "StartPad", new Vector3(0f, 0.02f, 0f), new Vector3(2.4f, 0.04f, 2.4f), ctx.SlateBlue);
            var resetAnchor = new GameObject("PlayerResetAnchor").transform;
            resetAnchor.SetParent(gymRoot, false);
            resetAnchor.position = new Vector3(0f, 1f, 0f);
            ctx.PlayerResetAnchor = resetAnchor;

            // Zone A: Slope Lab (North-West)
            BuildSlopeLab(gymRoot, ctx);

            // Zone B: Stairs & Step-Up Lab (North-East)
            BuildStairsLab(gymRoot, ctx);

            // Zone C: Dodge & Cover Course (South-West)
            BuildDodgeCourse(gymRoot, ctx);

            // Spawn Anchors around Central Combat Arena
            var anchors = new List<Transform>();
            for (int i = 0; i < 8; i++)
            {
                float angle = (i / 8f) * Mathf.PI * 2f;
                var anchor = new GameObject($"SpawnAnchor_{i + 1}").transform;
                anchor.SetParent(gymRoot, false);
                anchor.position = new Vector3(Mathf.Cos(angle) * 8.5f, 1f, Mathf.Sin(angle) * 8.5f - 2f);
                anchors.Add(anchor);

                var marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                marker.name = $"SpawnPad_{i + 1}";
                marker.transform.SetParent(anchor, false);
                marker.transform.localPosition = new Vector3(0f, -0.98f, 0f);
                marker.transform.localScale = new Vector3(1.1f, 0.02f, 1.1f);
                Object.DestroyImmediate(marker.GetComponent<Collider>());
                marker.GetComponent<Renderer>().sharedMaterial = ctx.EditorRed;
            }
            ctx.SpawnAnchors = anchors.ToArray();
        }

        private static void BuildSlopeLab(Transform parent, GymContext ctx)
        {
            var root = new GameObject("ZoneA_SlopeLab").transform;
            root.SetParent(parent, false);

            // Raised platform at z = 14.5, y = 1.6
            CreateBlock(root, "SlopeUpperDeck", new Vector3(-9.5f, 0.8f, 14.8f), new Vector3(12f, 1.6f, 4f), ctx.CardboardTan);

            CreateRamp(root, "Ramp_15deg", new Vector3(-13.5f, 0f, 12.8f), 15f, 6.0f, 2.2f, ctx.CardboardTan);
            CreateRamp(root, "Ramp_30deg", new Vector3(-10.8f, 0f, 12.8f), 30f, 3.2f, 2.2f, ctx.CardboardTan);
            CreateRamp(root, "Ramp_44deg_Limit", new Vector3(-8.1f, 0f, 12.8f), 44f, 2.3f, 2.2f, ctx.SlateBlue);
            CreateRamp(root, "Ramp_55deg_TooSteep", new Vector3(-5.4f, 0f, 12.8f), 55f, 1.95f, 2.2f, ctx.EditorRed);
        }

        private static void CreateRamp(Transform parent, string name, Vector3 topEdgeCenter, float angleDeg, float runLength, float width, Material mat)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            float rise = Mathf.Tan(rad) * runLength;
            float hyp = Mathf.Sqrt(runLength * runLength + rise * rise);

            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = name;
            ramp.transform.SetParent(parent, false);
            ramp.transform.localScale = new Vector3(width, 0.25f, hyp);
            ramp.transform.position = new Vector3(topEdgeCenter.x, rise * 0.5f - 0.1f, topEdgeCenter.z - runLength * 0.5f);
            ramp.transform.rotation = Quaternion.Euler(-angleDeg, 0f, 0f);
            ramp.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void BuildStairsLab(Transform parent, GymContext ctx)
        {
            var root = new GameObject("ZoneB_StairsLab").transform;
            root.SetParent(parent, false);

            // Smooth stairs: 0.18m rise, 0.5m tread (9 steps -> 1.62m)
            BuildStairFlight(root, "Stairs_18cm_Smooth", new Vector3(5.5f, 0f, 7.5f), 9, 0.18f, 0.5f, 2.2f, ctx.CardboardTan);
            // Limit stairs: 0.28m rise, 0.55m tread (6 steps -> 1.68m)
            BuildStairFlight(root, "Stairs_28cm_Limit", new Vector3(8.5f, 0f, 7.5f), 6, 0.28f, 0.55f, 2.2f, ctx.SlateBlue);
            // Blocked ledges: 0.45m rise, 0.7m tread (4 steps -> 1.8m)
            BuildStairFlight(root, "Ledge_45cm_Blocked", new Vector3(11.5f, 0f, 7.5f), 4, 0.45f, 0.7f, 2.2f, ctx.EditorRed);

            CreateBlock(root, "StairsUpperDeck", new Vector3(8.5f, 0.8f, 14.2f), new Vector3(9.5f, 1.6f, 3.6f), ctx.CardboardTan);
        }

        private static void BuildStairFlight(Transform parent, string name, Vector3 startPos, int steps, float stepRise, float stepTread, float width, Material mat)
        {
            var flight = new GameObject(name).transform;
            flight.SetParent(parent, false);
            for (int i = 0; i < steps; i++)
            {
                float h = (i + 1) * stepRise;
                Vector3 pos = new Vector3(startPos.x, h * 0.5f, startPos.z + i * stepTread);
                CreateBlock(flight, $"Step_{i + 1}", pos, new Vector3(width, h, stepTread), mat);
            }
        }

        private static void BuildDodgeCourse(Transform parent, GymContext ctx)
        {
            var root = new GameObject("ZoneC_DodgeAndCover").transform;
            root.SetParent(parent, false);

            // Narrow corridor 1.6m wide
            CreateBlock(root, "CorridorWall_A", new Vector3(-14.5f, 1f, -10f), new Vector3(0.5f, 2f, 8f), ctx.CharcoalInk);
            CreateBlock(root, "CorridorWall_B", new Vector3(-12.4f, 1f, -10f), new Vector3(0.5f, 2f, 8f), ctx.CharcoalInk);

            // Staggered cover pillars for bullet collision & dodge weaves
            Vector3[] pillars =
            {
                new Vector3(-9.5f, 1f, -7.5f),
                new Vector3(-7.0f, 1f, -10.5f),
                new Vector3(-9.5f, 1f, -13.0f),
                new Vector3(-4.5f, 1f, -8.5f),
                new Vector3(-4.5f, 1f, -12.5f)
            };

            for (int i = 0; i < pillars.Length; i++)
            {
                CreateBlock(root, $"CoverPillar_{i + 1}", pillars[i], new Vector3(1.1f, 2f, 1.1f), ctx.CardboardTan);
            }
        }

        private static GameObject CreateBlock(Transform parent, string name, Vector3 position, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static void BuildPlayer(GymContext ctx)
        {
            var go = new GameObject("Player");
            go.tag = "Player";
            go.transform.position = PlayerSpawn;

            var muzzle = new GameObject("MuzzlePoint").transform;
            muzzle.SetParent(go.transform, false);
            muzzle.localPosition = new Vector3(0f, 0.1f, 0.65f);

            var slashOrigin = new GameObject("SlashOrigin").transform;
            slashOrigin.SetParent(go.transform, false);
            slashOrigin.localPosition = new Vector3(0f, 0.1f, 0.5f);

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.slopeLimit = 45f;
            cc.stepOffset = 0.3f;

            var input = go.AddComponent<PlayerInputReader>();
            var controller = go.AddComponent<PlayerController>();
            var health = go.AddComponent<PlayerHealth>();
            var hitstop = go.AddComponent<HitstopController>();
            var pistol = go.AddComponent<StaplePistol>();
            var slash = go.AddComponent<RulerSlash>();

            SetObjField(controller, "_tuningConfig", ctx.Tuning);
            SetObjField(controller, "_inputReader", input);
            SetObjField(controller, "_pauseController", ctx.Pause);
            SetObjField(controller, "_villageManager", ctx.Village);
            SetObjField(controller, "_rulerSlash", slash);
            SetObjField(controller, "_gameManager", ctx.GameManager);
            SetObjField(controller, "_aimCamera", ctx.MainCamera);

            SetObjField(health, "_tuningConfig", ctx.Tuning);
            SetObjField(health, "_pauseController", ctx.Pause);
            SetObjField(health, "_playerController", controller);
            SetObjField(health, "_villageManager", ctx.Village);
            SetObjField(health, "_gameManager", ctx.GameManager);

            SetObjField(hitstop, "_tuningConfig", ctx.Tuning);
            SetObjField(hitstop, "_pauseController", ctx.Pause);
            SetObjField(hitstop, "_gameManager", ctx.GameManager);

            SetObjField(pistol, "_tuningConfig", ctx.Tuning);
            SetObjField(pistol, "_gameManager", ctx.GameManager);
            SetObjField(pistol, "_inputReader", input);
            SetObjField(pistol, "_playerController", controller);
            SetObjField(pistol, "_pauseController", ctx.Pause);
            SetObjField(pistol, "_villageManager", ctx.Village);
            SetObjField(pistol, "_muzzlePoint", muzzle);
            SetObjField(pistol, "_projectilePrefab", ctx.StapleBoltPrefab);

            SetObjField(slash, "_tuningConfig", ctx.Tuning);
            SetObjField(slash, "_gameManager", ctx.GameManager);
            SetObjField(slash, "_inputReader", input);
            SetObjField(slash, "_playerController", controller);
            SetObjField(slash, "_pauseController", ctx.Pause);
            SetObjField(slash, "_villageManager", ctx.Village);
            SetObjField(slash, "_hitstopController", hitstop);
            SetObjField(slash, "_slashOrigin", slashOrigin);

            // Same movement feel as PrototypeScene: walk, hold Left Shift to run, short acceleration.
            var controllerSo = new SerializedObject(controller);
            controllerSo.FindProperty("_enableWalkRun").boolValue = true;
            controllerSo.FindProperty("_smoothAcceleration").boolValue = true;
            controllerSo.ApplyModifiedPropertiesWithoutUndo();

            AttachKimiVisual(go, ctx.MainCamera, ctx.Tuning, ctx.Accessibility, ctx.GameManager);

            ctx.Player = controller;
            ctx.PlayerHealth = health;
        }

        /// <summary>Adds Kimi as the visible body of a player object that already has its movement and combat components.</summary>
        public static GameObject AttachKimiVisual(
            GameObject player, Camera viewCamera, GameTuningConfig tuning, AccessibilitySettings accessibility,
            GameManager gameManager)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KimiPrefabPath);
            if (prefab == null)
            {
                Debug.LogError("Kimi prefab not found at " + KimiPrefabPath);
                return null;
            }

            var kimi = (GameObject)PrefabUtility.InstantiatePrefab(prefab, player.transform);
            // The prefab's pivot is at the feet, and a CharacterController floats one skin width above the ground.
            var capsule = player.GetComponent<CharacterController>();
            kimi.transform.localPosition = capsule.center + Vector3.down * (capsule.height * 0.5f + capsule.skinWidth);
            kimi.transform.localRotation = Quaternion.identity;

            var controller = player.GetComponent<PlayerController>();
            var animatorView = kimi.GetComponent<KimiAnimatorView>();
            SetObjField(animatorView, "_playerController", controller);
            SetObjField(animatorView, "_tuningConfig", tuning);
            SetObjField(kimi.GetComponent<PaperBackingView>(), "_viewCamera", viewCamera);

            var combatView = kimi.GetComponent<KimiCombatView>();
            SetObjField(combatView, "_playerController", controller);
            SetObjField(combatView, "_playerHealth", player.GetComponent<PlayerHealth>());
            SetObjField(combatView, "_staplePistol", player.GetComponent<StaplePistol>());
            SetObjField(combatView, "_rulerSlash", player.GetComponent<RulerSlash>());
            SetObjField(combatView, "_muzzlePoint", player.transform.Find("MuzzlePoint"));
            SetObjField(combatView, "_accessibilitySettings", accessibility);
            SetObjField(combatView, "_gameManager", gameManager);
            return kimi;
        }

        private static void WireCameraAndShake(GymContext ctx)
        {
            var fcSo = new SerializedObject(ctx.FollowCamera);
            SetObj(fcSo, "target", ctx.Player.transform);
            SetObj(fcSo, "gameManager", ctx.GameManager);
            SetObj(fcSo, "tuningConfig", ctx.Tuning);
            SerializedProperty offsetProp = fcSo.FindProperty("followOffset");
            if (offsetProp != null)
            {
                offsetProp.vector3Value = CameraOffset;
            }
            fcSo.ApplyModifiedPropertiesWithoutUndo();

            var shake = ctx.MainCamera.GetComponent<ScreenShakeController>();
            var so = new SerializedObject(shake);
            SetObj(so, "accessibilitySettings", ctx.Accessibility);
            SetObj(so, "pauseController", ctx.Pause);
            SetObj(so, "gameManager", ctx.GameManager);
            SetObj(so, "targetTransform", ctx.MainCamera.transform);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildGymSandboxAndUi(GymContext ctx)
        {
            EnsureEventSystem();

            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            BuildDiegeticHud(canvasGo.transform, ctx);
            BuildFloatingFeedback(canvasGo.transform, ctx);

            var sandboxGo = new GameObject("GymSandbox");
            ctx.Sandbox = sandboxGo.AddComponent<GymSandboxController>();

            var panel = CreatePanel(canvasGo.transform, "GymControlPanel", new Vector2(360f, 520f), new Vector2(0f, 1f), new Vector2(20f, -20f));
            var statusText = CreateText(panel.transform, "StatusText", "", 15, TextAnchor.UpperLeft, WarmCream, new Vector2(332f, 128f), new Vector2(0f, 1f), new Vector2(14f, -12f));

            AddGymButton(panel.transform, "Summon 3x Ink Blob [1]", new Vector2(14f, -146f), ctx.Sandbox.SummonInkBlobsDefault);
            AddGymButton(panel.transform, "Summon 5x Skitter [2]", new Vector2(14f, -180f), ctx.Sandbox.SummonScrapSkittersDefault);
            AddGymButton(panel.transform, "Summon 3x Hound [3]", new Vector2(14f, -214f), ctx.Sandbox.SummonStapleHoundsDefault);
            AddGymButton(panel.transform, "Summon 12x Horde [4]", new Vector2(14f, -248f), ctx.Sandbox.SummonMixedHorde);
            AddGymButton(panel.transform, "Summon 8x Ring [5]", new Vector2(14f, -282f), ctx.Sandbox.SummonFiringRingDefault);
            AddGymButton(panel.transform, "Clear Enemies [C]", new Vector2(14f, -316f), ctx.Sandbox.ClearAllEnemies);
            AddGymButton(panel.transform, "Reset Player [R]", new Vector2(14f, -350f), ctx.Sandbox.ResetPlayer);
            AddGymButton(panel.transform, "Toggle God Mode [G]", new Vector2(14f, -384f), ctx.Sandbox.ToggleGodMode);
            AddGymButton(panel.transform, "Toggle Eraser Chase [T]", new Vector2(14f, -418f), ctx.Sandbox.ToggleEraserChase);
            AddGymButton(panel.transform, "Toggle White Flash", new Vector2(14f, -452f), ctx.Sandbox.ToggleWhiteFlash);
            AddGymButton(panel.transform, "Toggle Screen Shake", new Vector2(14f, -486f), ctx.Sandbox.ToggleScreenShake);

            var sbSo = new SerializedObject(ctx.Sandbox);
            SetObj(sbSo, "_gameManager", ctx.GameManager);
            SetObj(sbSo, "_pauseController", ctx.Pause);
            SetObj(sbSo, "_eraserController", ctx.Eraser);
            SetObj(sbSo, "_accessibilitySettings", ctx.Accessibility);
            SetObj(sbSo, "_playerController", ctx.Player);
            SetObj(sbSo, "_playerHealth", ctx.PlayerHealth);
            SetObj(sbSo, "_playerResetAnchor", ctx.PlayerResetAnchor);
            SetObj(sbSo, "_inkBlobPrefab", ctx.InkBlobPrefab);
            SetObj(sbSo, "_inkBlobStats", ctx.InkBlobStats);
            SetObj(sbSo, "_scrapSkitterPrefab", ctx.ScrapSkitterPrefab);
            SetObj(sbSo, "_scrapSkitterStats", ctx.ScrapSkitterStats);
            SetObj(sbSo, "_stapleHoundPrefab", ctx.StapleHoundPrefab);
            SetObj(sbSo, "_stapleHoundStats", ctx.StapleHoundStats);
            SetObj(sbSo, "_paperDropPrefab", ctx.PaperDropPrefab);
            SetObj(sbSo, "_panelRoot", panel);
            SetObj(sbSo, "_statusText", statusText);
            SetObjectArray(sbSo, "_spawnAnchors", ctx.SpawnAnchors);
            sbSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildDiegeticHud(Transform canvasRoot, GymContext ctx)
        {
            var hudGo = new GameObject("DiegeticHud");
            hudGo.transform.SetParent(canvasRoot, false);
            var view = hudGo.AddComponent<DiegeticHudView>();

            var vigGo = new GameObject("VignetteOverlay");
            vigGo.transform.SetParent(hudGo.transform, false);
            var vigImg = vigGo.AddComponent<Image>();
            vigImg.color = new Color(CharcoalInk.r, CharcoalInk.g, CharcoalInk.b, 0f);
            vigImg.raycastTarget = false;
            var vigRect = vigGo.GetComponent<RectTransform>();
            vigRect.anchorMin = Vector2.zero;
            vigRect.anchorMax = Vector2.one;
            vigRect.sizeDelta = Vector2.zero;

            var pageGo = new GameObject("PageNumberText");
            pageGo.transform.SetParent(hudGo.transform, false);
            var pageText = pageGo.AddComponent<Text>();
            pageText.font = ctx.UiFont;
            pageText.fontSize = 26;
            pageText.alignment = TextAnchor.UpperRight;
            pageText.color = CharcoalInk;
            pageText.text = "GYM";
            var pageRect = pageGo.GetComponent<RectTransform>();
            pageRect.anchorMin = new Vector2(1f, 1f);
            pageRect.anchorMax = new Vector2(1f, 1f);
            pageRect.pivot = new Vector2(1f, 1f);
            pageRect.anchoredPosition = new Vector2(-28f, -24f);
            pageRect.sizeDelta = new Vector2(220f, 50f);

            var so = new SerializedObject(view);
            SetObj(so, "gameManager", ctx.GameManager);
            SetObj(so, "playerHealth", ctx.PlayerHealth);
            SetObj(so, "eraserController", ctx.Eraser);
            SetObj(so, "accessibilitySettings", ctx.Accessibility);
            SetObj(so, "vignetteOverlay", vigImg);
            SetObj(so, "pageLabelText", pageText);
            so.ApplyModifiedPropertiesWithoutUndo();
            ctx.DiegeticHudView = view;
        }

        private static void BuildFloatingFeedback(Transform canvasRoot, GymContext ctx)
        {
            var go = new GameObject("FloatingFeedback");
            go.transform.SetParent(canvasRoot, false);
            var bridge = go.AddComponent<FloatingFeedbackBridge>();
            var so = new SerializedObject(bridge);
            SetObj(so, "gameManager", ctx.GameManager);
            SetObj(so, "targetCamera", ctx.MainCamera);
            SetObj(so, "canvasRect", canvasRoot.GetComponent<RectTransform>());
            SetObj(so, "uiFont", ctx.UiFont);
            SetObj(so, "playerTransform", ctx.Player != null ? ctx.Player.transform : null);
            so.ApplyModifiedPropertiesWithoutUndo();
            ctx.FloatingFeedback = bridge;
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 size, Vector2 anchor, Vector2 anchoredPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(CharcoalInk.r, CharcoalInk.g, CharcoalInk.b, 0.84f);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPos;
            return go;
        }

        private static Text CreateText(Transform parent, string name, string content, int fontSize, TextAnchor alignment, Color color, Vector2 size, Vector2 anchor, Vector2 anchoredPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color;
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPos;
            return txt;
        }

        private static void AddGymButton(Transform parent, string label, Vector2 anchoredPos, UnityAction action)
        {
            var go = new GameObject(label);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = KraftTan;
            var btn = go.AddComponent<Button>();
            UnityEventTools.AddVoidPersistentListener(btn.onClick, action);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(332f, 30f);
            rect.anchoredPosition = anchoredPos;

            var txt = CreateText(go.transform, "Label", label, 15, TextAnchor.MiddleCenter, CharcoalInk, new Vector2(320f, 28f), new Vector2(0.5f, 0.5f), Vector2.zero);
            txt.raycastTarget = false;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private static void SetObjField(Object target, string propertyName, Object value)
        {
            var so = new SerializedObject(target);
            SetObj(so, propertyName, value);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetObj(SerializedObject so, string propertyName, Object value)
        {
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop != null) prop.objectReferenceValue = value;
        }

        private static void SetInt(SerializedObject so, string propertyName, int value)
        {
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop != null) prop.intValue = value;
        }

        private static void SetObjectArray(SerializedObject so, string propertyName, Object[] values)
        {
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop == null) return;
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static Color HexColor(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }
    }
}
#endif
