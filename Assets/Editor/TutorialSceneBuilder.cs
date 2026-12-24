#if UNITY_EDITOR
using System.Collections.Generic;
using LostInFolds.Audio;
using LostInFolds.Combat;
using LostInFolds.Core;
using LostInFolds.Data;
using LostInFolds.Dungeon;
using LostInFolds.Enemies;
using LostInFolds.Player;
using LostInFolds.Tutorial;
using LostInFolds.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace LostInFolds.Editor
{
    /// <summary>
    /// Adds the tutorial to the open book scene: combat on Kimi, placeholder props on page 1, and the controller.
    /// Running it again rebuilds the props and rewires everything; an existing TutorialConfig asset is kept.
    /// </summary>
    public static class TutorialSceneBuilder
    {
        private const string ConfigPath = "Assets/Data/TutorialConfig.asset";
        private const string FontPath = "Assets/TextMesh Pro/Examples & Extras/Fonts/Bangers.ttf";
        private const string RootName = "Tutorial_Placeholder";
        private const string HudName = "TutorialHud";
        /// <summary>Unity's built-in "Ignore Raycast" layer: blocks Kimi, not the staples.</summary>
        private const int FenceLayer = 2;

        // Places on page 1. The camera looks along -X, so +Z is to the right on screen.
        private static readonly Vector2 RulerPlace = new Vector2(8.5f, -6f);
        private static readonly Vector2[] DummyPlaces = { new Vector2(7f, 0.5f), new Vector2(9.5f, 2.2f), new Vector2(6.5f, 4f) };
        private static readonly Vector2 PuddlePlace = new Vector2(7.5f, 10f);
        private static readonly Vector2 PistolPlace = new Vector2(8.5f, 12f);
        private const float FenceZ = 16f;
        private static readonly Vector2[] SealPlaces = { new Vector2(5f, 20.5f), new Vector2(8f, 19.8f), new Vector2(11f, 20.5f) };
        private static readonly Vector2 ExitPlace = new Vector2(8f, 23f);
        private static readonly Vector2 FenceSpanX = new Vector2(-6f, 24f);

        private static Material _cream, _tan, _ink, _red, _slate;

        [MenuItem("Lost in Folds/Add Tutorial To Open Book Scene")]
        public static void Build()
        {
            var player = Object.FindFirstObjectByType<PlayerController>();
            var book = Object.FindFirstObjectByType<BookPageTurnController>();
            GameObject systems = GameObject.Find("GameSystems");
            if (player == null || book == null || systems == null || Camera.main == null)
            {
                Debug.LogError("Open a book scene (Player, Book, GameSystems, Main Camera) first.");
                return;
            }

            LoadPropMaterials();
            var tuning = Load<GameTuningConfig>("Assets/Data/DefaultGameTuning.asset");
            var accessibility = Load<AccessibilitySettings>("Assets/Data/AccessibilitySettings.asset");
            GameManager game = AddSystems(systems, tuning, accessibility);
            var pause = systems.GetComponent<PauseController>();
            AddCombat(player, game, pause, tuning, accessibility);
            AddHud(player, game, accessibility);

            Transform page = new SerializedObject(book).FindProperty("pages").GetArrayElementAtIndex(0).objectReferenceValue is BookPage first
                ? first.transform : null;
            Transform old = page.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(RootName).transform;
            root.SetParent(page, false);

            var controller = GetOrAdd<TutorialController>(systems);
            var view = GetOrAdd<TutorialView>(systems);
            Set(view, "viewCamera", Camera.main);
            Set(view, "font", Load<Font>(FontPath));

            var kimi = player.GetComponentInChildren<KimiCombatView>(true);
            var intro = systems.GetComponent<StrandedTrainIntroController>();
            Set(controller, "config", LoadOrCreateConfig());
            Set(controller, "gameManager", game);
            Set(controller, "pauseController", pause);
            Set(controller, "intro", intro);
            Set(controller, "book", book);
            Set(controller, "player", player);
            Set(controller, "inputReader", player.GetComponent<PlayerInputReader>());
            Set(controller, "health", player.GetComponent<PlayerHealth>());
            Set(controller, "rulerSlash", player.GetComponent<RulerSlash>());
            Set(controller, "staplePistol", player.GetComponent<StaplePistol>());
            Set(controller, "combatView", kimi);
            Set(controller, "overheadText", player.GetComponent<OverheadTextView>());
            KimiWeaponBuilder.GiveToTutorial(controller, KimiWeaponBuilder.Fit(kimi));
            Set(controller, "view", view);
            Set(controller, "rulerPickup", BuildRulerPickup(root));
            SetAll(controller, "dummies", BuildDummies(root, game));
            Set(controller, "blobPrefab", Load<GameObject>("Assets/Prefabs/InkBlobEnemy.prefab").GetComponent<InkBlobEnemy>());
            Set(controller, "blobStats", Load<EnemyStatsConfig>("Assets/Data/InkBlobStats.asset"));
            Set(controller, "blobSpawn", BuildPuddle(root));
            Set(controller, "pistolPickup", BuildPistolPickup(root));
            SetAll(controller, "seals", BuildSeals(root, game));
            Set(controller, "gate", BuildFence(root));
            Transform exit = new GameObject("PageExit").transform;
            exit.SetParent(root, false);
            exit.position = OnGround(ExitPlace);
            Set(controller, "pageExit", exit);

            // The tutorial's first lines take over from the ones after the cutscene.
            if (intro != null)
            {
                var so = new SerializedObject(intro);
                so.FindProperty("linesAfterIntro").arraySize = 0;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(systems.scene);
            EditorSceneManager.SaveScene(systems.scene);
            Debug.Log("Tutorial added to " + systems.scene.path);
        }

        private static GameManager AddSystems(GameObject systems, GameTuningConfig tuning, AccessibilitySettings accessibility)
        {
            var game = GetOrAdd<GameManager>(systems);
            Set(game, "tuningConfig", tuning);
            Set(game, "accessibilitySettings", accessibility);
            Set(game, "pauseController", systems.GetComponent<PauseController>());
            Set(GetOrAdd<GameEventAudioBridge>(systems), "gameManager", game);

            var effects = GetOrAdd<GameEventVfxBridge>(systems);
            Set(effects, "gameManager", game);
            Set(effects, "accessibilitySettings", accessibility);
            Set(effects, "inkMaterial", _ink);
            Set(effects, "creamMaterial", _cream);
            Set(effects, "kraftMaterial", _tan);
            Set(effects, "redMaterial", _red);
            Set(effects, "slateMaterial", _slate);
            return game;
        }

        private static void AddCombat(
            PlayerController player, GameManager game, PauseController pause, GameTuningConfig tuning, AccessibilitySettings accessibility)
        {
            GameObject go = player.gameObject;
            // This scene's player pivot is at the feet, unlike the gym's.
            Transform muzzle = GetOrAddChild(go.transform, "MuzzlePoint", new Vector3(0f, 1.2f, 0.65f));
            Transform slashOrigin = GetOrAddChild(go.transform, "SlashOrigin", new Vector3(0f, 1.05f, 0.5f));
            var health = GetOrAdd<PlayerHealth>(go);
            var hitstop = GetOrAdd<HitstopController>(go);
            var pistol = GetOrAdd<StaplePistol>(go);
            var slash = GetOrAdd<RulerSlash>(go);

            foreach (Component part in new Component[] { player, health, hitstop, pistol, slash })
            {
                Set(part, "_tuningConfig", tuning);
                Set(part, "_gameManager", game);
                Set(part, "_pauseController", pause);
                Set(part, "_playerController", player);
                Set(part, "_inputReader", go.GetComponent<PlayerInputReader>());
            }

            Set(player, "_rulerSlash", slash);
            Set(pistol, "_muzzlePoint", muzzle);
            Set(pistol, "_projectilePrefab", Load<GameObject>("Assets/Prefabs/StapleBolt.prefab").GetComponent<Projectile>());
            Set(slash, "_slashOrigin", slashOrigin);
            Set(slash, "_hitstopController", hitstop);

            var view = GetOrAdd<KimiCombatView>(player.GetComponentInChildren<KimiAnimatorView>(true).gameObject);
            Set(view, "_playerController", player);
            Set(view, "_playerHealth", health);
            Set(view, "_staplePistol", pistol);
            Set(view, "_rulerSlash", slash);
            Set(view, "_gameManager", game);
            Set(view, "_accessibilitySettings", accessibility);
        }

        private static void AddHud(PlayerController player, GameManager game, AccessibilitySettings accessibility)
        {
            GameObject old = GameObject.Find(HudName);
            if (old != null) Object.DestroyImmediate(old);
            var canvasGo = new GameObject(HudName);
            canvasGo.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var hud = CreateRect(canvasGo.transform, "DiegeticHud").gameObject.AddComponent<DiegeticHudView>();
            var vignette = CreateRect(hud.transform, "VignetteOverlay").gameObject.AddComponent<Image>();
            vignette.color = Color.clear;
            vignette.raycastTarget = false;
            Set(hud, "gameManager", game);
            Set(hud, "playerHealth", player.GetComponent<PlayerHealth>());
            Set(hud, "accessibilitySettings", accessibility);
            Set(hud, "vignetteOverlay", vignette);

            var popups = CreateRect(canvasGo.transform, "FloatingFeedback").gameObject.AddComponent<FloatingFeedbackBridge>();
            Set(popups, "gameManager", game);
            Set(popups, "targetCamera", Camera.main);
            Set(popups, "canvasRect", canvasGo.transform);
            Set(popups, "uiFont", Load<Font>(FontPath));
            Set(popups, "playerTransform", player.transform);
        }

        private static WeaponPickup BuildRulerPickup(Transform parent)
        {
            Transform spot = CreateSpot(parent, "Pickup_Ruler", RulerPlace);
            // A crumpled ball of paper that the ruler is stuck in.
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f;
                Vector3 place = Quaternion.Euler(0f, angle, 0f) * new Vector3(0.32f, 0.16f, 0f);
                AddPart(spot, "Crumple", PrimitiveType.Cube, place, new Vector3(0.55f, 0.42f, 0.5f), i % 2 == 0 ? _cream : _tan, new Vector3(angle * 0.7f, angle, 24f));
            }

            // Like the sword in the stone: the blade is stuck and the grip is on top.
            Vector3 stuckPoint = Vector3.down * KimiWeaponBuilder.RulerReach;
            Transform weapon = CreateChild(spot, "Weapon", Vector3.zero, new Vector3(14f, 90f, 0f));
            weapon.localPosition = new Vector3(0f, 0.2f, 0f) - weapon.localRotation * stuckPoint;
            KimiWeaponBuilder.BuildRuler(CreateChild(weapon, "BladeDown", Vector3.zero, new Vector3(0f, 0f, 180f)), LoadPropMaterial);
            WeaponPickup pickup = AddPickup(spot, weapon, 0.55f);
            var so = new SerializedObject(pickup);
            so.FindProperty("stuckPoint").vector3Value = stuckPoint;
            so.FindProperty("flyHeight").floatValue = 0.6f; // The grip is already high up.
            so.ApplyModifiedPropertiesWithoutUndo();
            return pickup;
        }

        private static WeaponPickup BuildPistolPickup(Transform parent)
        {
            Transform spot = CreateSpot(parent, "Pickup_StaplePistol", PistolPlace);
            AddPart(spot, "Box", PrimitiveType.Cube, new Vector3(0f, 0.3f, 0f), new Vector3(0.9f, 0.6f, 0.9f), _tan);
            AddPart(spot, "Tape", PrimitiveType.Cube, new Vector3(0f, 0.31f, 0f), new Vector3(0.92f, 0.6f, 0.2f), _cream);
            // The handle stands in the box.
            Transform weapon = CreateChild(spot, "Weapon", new Vector3(0f, 0.72f, -0.13f), Vector3.zero);
            KimiWeaponBuilder.BuildPistol(weapon, LoadPropMaterial);
            return AddPickup(spot, weapon, 0f);
        }

        private static WeaponPickup AddPickup(Transform spot, Transform weapon, float pullHeight)
        {
            var pickup = spot.gameObject.AddComponent<WeaponPickup>();
            Set(pickup, "weapon", weapon);
            var so = new SerializedObject(pickup);
            so.FindProperty("pullHeight").floatValue = pullHeight;
            so.ApplyModifiedPropertiesWithoutUndo();
            return pickup;
        }

        private static void LoadPropMaterials()
        {
            _cream = LoadMaterial("Mat_PaperCream");
            _tan = LoadMaterial("Mat_CardboardTan");
            _ink = LoadMaterial("Mat_CharcoalInk");
            _red = LoadMaterial("Mat_EditorRed");
            _slate = LoadMaterial("Mat_SlateBlue");
        }

        /// <summary>The colors of the weapons while they still lie in the world.</summary>
        private static Material LoadPropMaterial(string color)
        {
            return color switch
            {
                "Tan" => _tan,
                "Slate" => _slate,
                "Red" => _red,
                _ => _ink
            };
        }

        private static Object[] BuildDummies(Transform parent, GameManager game)
        {
            var dummies = new List<Object>();
            foreach (Vector2 place in DummyPlaces)
            {
                Transform spot = CreateSpot(parent, "PaperDummy", place);
                AddPart(spot, "Stick", PrimitiveType.Cylinder, new Vector3(0f, 0.45f, 0f), new Vector3(0.12f, 0.45f, 0.12f), _slate);
                AddPart(spot, "Body", PrimitiveType.Cube, new Vector3(0f, 1.15f, 0f), new Vector3(0.14f, 0.8f, 0.7f), _tan);
                AddPart(spot, "Head", PrimitiveType.Cube, new Vector3(0f, 1.8f, 0f), new Vector3(0.14f, 0.42f, 0.46f), _cream);
                AddPart(spot, "Arms", PrimitiveType.Cube, new Vector3(-0.02f, 1.35f, 0f), new Vector3(0.08f, 0.12f, 1.25f), _slate);
                AddPart(spot, "Mark", PrimitiveType.Cylinder, new Vector3(0.08f, 1.15f, 0f), new Vector3(0.36f, 0.02f, 0.36f), _red, new Vector3(0f, 0f, 90f));
                dummies.Add(AddTarget(spot, game, 2, new Vector3(0f, 1f, 0f), new Vector3(0.6f, 2f, 0.8f)));
            }

            return dummies.ToArray();
        }

        private static Object[] BuildSeals(Transform parent, GameManager game)
        {
            var seals = new List<Object>();
            foreach (Vector2 place in SealPlaces)
            {
                Transform spot = CreateSpot(parent, "FenceSeal", place);
                AddPart(spot, "Post", PrimitiveType.Cube, new Vector3(0f, 0.4f, 0f), new Vector3(0.12f, 0.8f, 0.12f), _slate);
                AddPart(spot, "Ring", PrimitiveType.Cylinder, new Vector3(0f, 1.2f, 0f), new Vector3(1.15f, 0.04f, 1.15f), _cream, new Vector3(0f, 0f, 90f));
                AddPart(spot, "Seal", PrimitiveType.Cylinder, new Vector3(0.03f, 1.2f, 0f), new Vector3(0.8f, 0.05f, 0.8f), _red, new Vector3(0f, 0f, 90f));
                AddPart(spot, "Eye", PrimitiveType.Cylinder, new Vector3(0.06f, 1.2f, 0f), new Vector3(0.3f, 0.06f, 0.3f), _cream, new Vector3(0f, 0f, 90f));
                seals.Add(AddTarget(spot, game, 2, new Vector3(0f, 1.1f, 0f), new Vector3(1.1f, 2f, 1.1f)));
            }

            return seals.ToArray();
        }

        private static PracticeTarget AddTarget(Transform spot, GameManager game, int hits, Vector3 centre, Vector3 size)
        {
            var box = spot.gameObject.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
            spot.gameObject.AddComponent<PaperFoldAway>();
            var target = spot.gameObject.AddComponent<PracticeTarget>();
            Set(target, "gameManager", game);
            var so = new SerializedObject(target);
            so.FindProperty("hitsToBreak").intValue = hits;
            so.ApplyModifiedPropertiesWithoutUndo();
            return target;
        }

        private static Transform BuildPuddle(Transform parent)
        {
            Transform spot = CreateSpot(parent, "InkPuddle", PuddlePlace);
            AddPart(spot, "Ink", PrimitiveType.Cylinder, new Vector3(0f, 0.06f, 0f), new Vector3(2.6f, 0.04f, 2f), _ink);
            AddPart(spot, "Drop", PrimitiveType.Cylinder, new Vector3(0.9f, 0.06f, 1.3f), new Vector3(0.7f, 0.04f, 0.6f), _ink);
            AddPart(spot, "Drop", PrimitiveType.Cylinder, new Vector3(-0.5f, 0.06f, -1.4f), new Vector3(0.5f, 0.04f, 0.5f), _ink);
            return spot;
        }

        /// <summary>A wire fence of pencils across the whole page. It stops Kimi, but staples fly through.</summary>
        private static PaperFoldAway BuildFence(Transform parent)
        {
            float middle = (FenceSpanX.x + FenceSpanX.y) * 0.5f;
            float length = FenceSpanX.y - FenceSpanX.x;
            Transform fence = CreateSpot(parent, "PencilFence", new Vector2(middle, FenceZ));
            const float Spacing = 1.5f;
            for (float x = -length * 0.5f; x <= length * 0.5f; x += Spacing)
            {
                AddPart(fence, "Pencil", PrimitiveType.Cylinder, new Vector3(x, 0.75f, 0f), new Vector3(0.16f, 0.75f, 0.16f), _tan);
                AddPart(fence, "Tip", PrimitiveType.Sphere, new Vector3(x, 1.52f, 0f), new Vector3(0.15f, 0.26f, 0.15f), _ink);
            }

            foreach (float height in new[] { 0.55f, 1.15f })
            {
                AddPart(fence, "Wire", PrimitiveType.Cube, new Vector3(0f, height, 0f), new Vector3(length, 0.04f, 0.04f), _red);
            }

            fence.gameObject.layer = FenceLayer;
            var wall = fence.gameObject.AddComponent<BoxCollider>();
            wall.center = new Vector3(0f, 2f, 0f);
            wall.size = new Vector3(length, 5f, 0.4f);
            return fence.gameObject.AddComponent<PaperFoldAway>();
        }

        private static TutorialConfig LoadOrCreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<TutorialConfig>(ConfigPath);
            if (config != null) return config;

            config = ScriptableObject.CreateInstance<TutorialConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            var so = new SerializedObject(config);
            SerializedProperty steps = so.FindProperty("steps");
            // Placeholder texts: the team decides the final story.
            AddStep(steps, TutorialStep.FindRuler, 1, "WASD", "Cari sesuatu buat melindungi diri", "Huh... akhirnya bisa keluar juga.", "Sepi banget... aku butuh sesuatu buat jaga diri.");
            AddStep(steps, TutorialStep.PullRuler, 5, "E", "Tekan berkali-kali buat cabut penggaris", "Penggaris... nancep di kertas?");
            AddStep(steps, TutorialStep.SlashTargets, 3, "Klik Kanan", "Tebas boneka kertas", "Hah! Lumayan juga. Coba ayun dulu.");
            AddStep(steps, TutorialStep.Dodge, 2, "Spasi", "Menghindar dari bola tinta", "Tintanya... gerak?!");
            AddStep(steps, TutorialStep.DefeatBlob, 1, "Klik Kanan", "Kalahkan gumpalan tinta! Tebas bolanya biar mantul", "Oke... sekarang giliranku!");
            AddStep(steps, TutorialStep.TakePistol, 1, "E", "Ambil Pistol Paku", "Eh, ada stapler di kotak itu?");
            AddStep(steps, TutorialStep.ShootSeals, 3, "Klik Kiri", "Tembak segel merah di balik pagar", "Pagarnya dikunci segel. Dari sini pasti kena!");
            AddStep(steps, TutorialStep.TurnPage, 1, "WASD", "Jalan ke ujung kanan halaman", "Kebuka! Ayo, lihat halaman berikutnya.");
            SetLines(so.FindProperty("finishedLines"), "Aku pasti bisa pulang.");
            SetLines(so.FindProperty("retryLines"), "Aduh... belum. Sekali lagi!");
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(config);
            return config;
        }

        private static void AddStep(SerializedProperty steps, TutorialStep step, int count, string key, string instruction, params string[] lines)
        {
            steps.arraySize++;
            SerializedProperty entry = steps.GetArrayElementAtIndex(steps.arraySize - 1);
            entry.FindPropertyRelative("step").intValue = (int)step;
            entry.FindPropertyRelative("count").intValue = count;
            entry.FindPropertyRelative("key").stringValue = key;
            entry.FindPropertyRelative("instruction").stringValue = instruction;
            SetLines(entry.FindPropertyRelative("kimiLines"), lines);
        }

        private static void SetLines(SerializedProperty property, params string[] lines)
        {
            property.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++) property.GetArrayElementAtIndex(i).stringValue = lines[i];
        }

        private static Transform CreateSpot(Transform parent, string name, Vector2 place)
        {
            var spot = new GameObject(name).transform;
            spot.SetParent(parent, false);
            spot.position = OnGround(place);
            return spot;
        }

        /// <summary>Ground height of the book paper at (x, z).</summary>
        private static Vector3 OnGround(Vector2 place)
        {
            const float Above = 14.5f; // Between the paper and the roofs of the train cars.
            var from = new Vector3(place.x, Above, place.y);
            return Physics.Raycast(from, Vector3.down, out RaycastHit hit, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? hit.point : new Vector3(place.x, 13.3f, place.y);
        }

        private static Transform CreateChild(Transform parent, string name, Vector3 position, Vector3 euler)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            child.localRotation = Quaternion.Euler(euler);
            return child;
        }

        internal static void AddPart(Transform parent, string name, PrimitiveType shape, Vector3 position, Vector3 scale, Material material, Vector3 euler = default)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(euler);
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Transform GetOrAddChild(Transform parent, string name, Vector3 position)
        {
            Transform child = parent.Find(name);
            if (child == null) child = CreateChild(parent, name, position, Vector3.zero);
            child.localPosition = position;
            return child;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var found = go.GetComponent<T>();
            return found != null ? found : go.AddComponent<T>();
        }

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) Debug.LogError("Missing asset: " + path);
            return asset;
        }

        internal static Material LoadMaterial(string name) => Load<Material>($"Assets/Materials/{name}.mat");

        /// <summary>Sets a reference if the component has that field.</summary>
        internal static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(field);
            if (property == null) return;
            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetAll(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
