#if UNITY_EDITOR
using LostInFolds.Dungeon;
using LostInFolds.Player;
using LostInFolds.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LostInFolds.Editor
{
    /// <summary>
    /// Converts the two grey placeholder blocks ("Kereta patahan" and "Kereta patahan(1)")
    /// inside PrototypeScene/Book/Page01_BangkaiKereta into a PaperCraftLit stranded train wreck
    /// with an open exit door facing Kimi's wake-up position, while preserving BookPageTurnController scaling.
    /// </summary>
    public static class StrandedTrainSceneBuilder
    {
        private const string PrototypeScenePath = "Assets/Scenes/PrototypeScene.unity";
        private const string PaperShaderName = "LostInFolds/PaperCraftLit";
        private const string SlateBlueMatPath = "Assets/Materials/Mat_SlateBlue.mat";
        private const string PaperCreamMatPath = "Assets/Materials/Mat_PaperCream.mat";
        private const string CharcoalInkMatPath = "Assets/Materials/Mat_CharcoalInk.mat";
        private const string CardboardTanMatPath = "Assets/Materials/Mat_CardboardTan.mat";
        private const string WindowMatPath = "Assets/Materials/Mat_TrainWindowGlass.mat";
        private const string SteelMatPath = "Assets/Materials/Mat_TrainRustMetal.mat";
        private const string AmberMatPath = "Assets/Materials/Mat_TrainAmberLight.mat";
        private const string KimiCreamMatPath = "Assets/Materials/Mat_KimiPaper_Cream.mat";
        private const string SparksPrefabPath = "Assets/PrologTrain/UnityTechnologies/ParticlePack/EffectExamples/Misc Effects/Prefabs/ElectricalSparks.prefab";
        private const string SparkTexPath = "Assets/PrologTrain/UnityTechnologies/ParticlePack/EffectExamples/Misc Effects/Textures/SparkParticle.tif";
        private const string KendaliFbxPath = "Assets/PrologTrain/3DAssets/kendali.fbx";
        private const string SilverMatPath = "Assets/PrologTrain/Material & Texture/Material/Silver.mat";
        private const string LeverRedMatPath = "Assets/PrologTrain/Materials/Mat_PrologLeverRed.mat";
        private const string AlarmClipPath = "Assets/PrologTrain/_Project/Audio/OpenGameArtCC0/oga_incident_alarm.ogg";
        private const string SparkLoopClipPath = "Assets/PrologTrain/_Project/Audio/SFX/SparkArcLoopClip.wav";
        private const string AirLeakClipPath = "Assets/PrologTrain/_Project/Audio/Ambience/AirLeakLoopClip.wav";
        private const string DoorBumpClipPath = "Assets/PrologTrain/_Project/Audio/SFX/DoorLockSealClip.wav";
        private const string DoorOpenClipPath = "Assets/PrologTrain/_Project/Audio/SFX/DoorSlideOpenClip.wav";

        [MenuItem("Lost in Folds/Rebuild Prototype Stranded Train")]
        public static void RebuildStrandedTrain()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != PrototypeScenePath)
            {
                scene = EditorSceneManager.OpenScene(PrototypeScenePath, OpenSceneMode.Single);
            }

            GameObject page01 = GameObject.Find("Book/Page01_BangkaiKereta");
            if (page01 == null)
            {
                Debug.LogError("Could not find Book/Page01_BangkaiKereta in PrototypeScene.");
                return;
            }

            Material slate = AssetDatabase.LoadAssetAtPath<Material>(SlateBlueMatPath);
            Material cream = AssetDatabase.LoadAssetAtPath<Material>(PaperCreamMatPath);
            Material charcoal = AssetDatabase.LoadAssetAtPath<Material>(CharcoalInkMatPath);
            Material cardboard = AssetDatabase.LoadAssetAtPath<Material>(CardboardTanMatPath);
            Material glass = CreateOrLoadPaperMat(WindowMatPath, new Color(0.12f, 0.17f, 0.27f, 1f), 0.15f, 0.08f, true);
            Material steel = CreateOrLoadPaperMat(SteelMatPath, new Color(0.30f, 0.31f, 0.35f, 1f), 0.22f, 0.08f);
            Material amber = CreateOrLoadEmissiveMat(AmberMatPath, new Color(1.0f, 0.74f, 0.30f, 1f));

            Transform car1 = PrepareCarriageRoot(page01.transform, "Kereta patahan", new Vector3(0.65f, 15.16f, -17.07f), new Vector3(346.2f, 351.9f, 0.1f));
            Transform car2 = PrepareCarriageRoot(page01.transform, "Kereta patahan(1)", new Vector3(-1.71f, 15.76f, -0.35f), new Vector3(10.4f, 351.9f, 359.7f));

            BuildEngineCarriageVisuals(car1, slate, cream, charcoal, cardboard, glass, steel, amber, out Transform jammedDoor, out Transform consoleLook, out Light cabinLight, out Light fireLight);
            BuildPassengerCarriageVisuals(car2, slate, cream, charcoal, cardboard, glass, steel, amber);
            BuildGroundTracksAndDebris(page01.transform, cardboard, cream, steel, charcoal);
            WireIntroController(car1, jammedDoor, consoleLook, cabinLight, fireLight, slate);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, PrototypeScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Rebuilt Paper-Craft Stranded Train inside PrototypeScene/Book/Page01_BangkaiKereta.");
        }

        private static Transform PrepareCarriageRoot(Transform page01, string name, Vector3 fallbackPos, Vector3 fallbackEuler)
        {
            Transform existing = page01.Find(name);
            Vector3 worldPos = existing != null ? existing.position : fallbackPos;
            Quaternion worldRot = existing != null ? existing.rotation : Quaternion.Euler(fallbackEuler);
            int siblingIndex = existing != null ? existing.GetSiblingIndex() : 0;

            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            var root = new GameObject(name);
            root.transform.SetParent(page01, false);
            root.transform.position = worldPos;
            root.transform.rotation = worldRot;
            root.transform.localScale = Vector3.one;
            root.transform.SetSiblingIndex(siblingIndex);

            var col = root.AddComponent<BoxCollider>();
            col.center = Vector3.zero;
            col.size = new Vector3(4.31f, 5.00f, 13.46f);
            return root.transform;
        }

        private static void BuildEngineCarriageVisuals(
            Transform parent,
            Material slate,
            Material cream,
            Material charcoal,
            Material cardboard,
            Material glass,
            Material steel,
            Material amber,
            out Transform jammedDoorLeaf,
            out Transform consoleLookTarget,
            out Light cabinEmergencyLight,
            out Light cockpitFireLight)
        {
            var visuals = new GameObject("TrainVisuals").transform;
            visuals.SetParent(parent, false);

            // Underframe chassis + HOLLOW cabin walls/floor/ceiling matching PrologCutscene cockpit
            AddPart("ChassisSkirt", PrimitiveType.Cube, visuals, new Vector3(0f, -2.05f, 0.25f), new Vector3(4.30f, 0.72f, 12.2f), charcoal);
            AddPart("CabinFloor", PrimitiveType.Cube, visuals, new Vector3(0f, -1.72f, 0.75f), new Vector3(4.24f, 0.18f, 11.2f), charcoal);
            AddPart("CabinCeiling", PrimitiveType.Cube, visuals, new Vector3(0f, 1.30f, 0.75f), new Vector3(4.24f, 0.16f, 11.2f), cream);
            AddPart("LeftWall", PrimitiveType.Cube, visuals, new Vector3(-2.04f, -0.18f, 0.75f), new Vector3(0.20f, 3.05f, 11.2f), slate);
            AddPart("FrontCabinBulkhead", PrimitiveType.Cube, visuals, new Vector3(0f, -0.18f, -4.95f), new Vector3(4.20f, 3.00f, 0.22f), charcoal);
            AddPart("RightWallFront", PrimitiveType.Cube, visuals, new Vector3(2.04f, -0.18f, -2.05f), new Vector3(0.20f, 3.05f, 5.60f), slate);
            AddPart("RightWallRear", PrimitiveType.Cube, visuals, new Vector3(2.04f, -0.18f, 4.55f), new Vector3(0.20f, 3.05f, 3.60f), slate);
            AddPart("RightWallHeader", PrimitiveType.Cube, visuals, new Vector3(2.04f, 1.15f, 1.75f), new Vector3(0.20f, 0.42f, 2.00f), slate);

            // Cockpit Interior matching PrologCutscene: real kendali.fbx, pulled EmergencyBrakeLever (+42°), pipes & fire/smoke
            var interior = new GameObject("CabinInterior").transform;
            interior.SetParent(visuals, false);

            var kendaliPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KendaliFbxPath);
            if (kendaliPrefab != null)
            {
                var kendaliGo = PrefabUtility.InstantiatePrefab(kendaliPrefab, interior) as GameObject;
                if (kendaliGo != null)
                {
                    kendaliGo.name = "CockpitConsole_Kendali";
                    kendaliGo.transform.localPosition = new Vector3(0f, -0.92f, -3.55f);
                    kendaliGo.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    kendaliGo.transform.localScale = new Vector3(0.74f, 0.70f, 0.88f);
                    foreach (var c in kendaliGo.GetComponentsInChildren<Collider>(true))
                    {
                        Object.DestroyImmediate(c);
                    }
                }
            }

            // Pulled EmergencyBrakeLever (+42° pulled toward Kimi, continuity from PrologCutscene)
            Material silverMat = AssetDatabase.LoadAssetAtPath<Material>(SilverMatPath) ?? steel;
            Material leverRedMat = AssetDatabase.LoadAssetAtPath<Material>(LeverRedMatPath) ?? amber;
            var leverRoot = new GameObject("CockpitEmergencyBrakeLever").transform;
            leverRoot.SetParent(interior, false);
            leverRoot.localPosition = new Vector3(0.56f, -0.78f, -2.92f);
            leverRoot.localRotation = Quaternion.Euler(0f, 90f, 0f);
            AddPart("LeverPlate", PrimitiveType.Cube, leverRoot, Vector3.zero, new Vector3(0.13f, 0.02f, 0.095f), charcoal);
            var leverPivot = new GameObject("LeverPivot").transform;
            leverPivot.SetParent(leverRoot, false);
            leverPivot.localPosition = new Vector3(0f, 0.015f, 0f);
            leverPivot.localRotation = Quaternion.Euler(0f, 0f, 42f);
            AddPart("LeverShaft", PrimitiveType.Cylinder, leverPivot, new Vector3(0f, 0.105f, 0f), new Vector3(0.018f, 0.105f, 0.018f), silverMat);
            AddPart("LeverHandle", PrimitiveType.Cylinder, leverPivot, new Vector3(0f, 0.21f, 0f), new Vector3(0.032f, 0.068f, 0.032f), leverRedMat, new Vector3(90f, 0f, 0f));

            var lookTargetGo = new GameObject("CockpitConsoleLookTarget");
            lookTargetGo.transform.SetParent(interior, false);
            lookTargetGo.transform.localPosition = new Vector3(0.18f, -0.78f, -2.98f);
            consoleLookTarget = lookTargetGo.transform;

            // Corridor pipes along cockpit walls matching PrologCutscene
            AddPart("WallPipeLeftTop", PrimitiveType.Cylinder, interior, new Vector3(-1.86f, 0.96f, 0.2f), new Vector3(0.10f, 4.4f, 0.10f), charcoal, new Vector3(90f, 0f, 0f));
            AddPart("WallPipeLeftBottom", PrimitiveType.Cylinder, interior, new Vector3(-1.86f, -1.42f, 0.2f), new Vector3(0.10f, 4.4f, 0.10f), charcoal, new Vector3(90f, 0f, 0f));
            AddPart("WallPipeRightTop", PrimitiveType.Cylinder, interior, new Vector3(1.86f, 0.96f, -2.0f), new Vector3(0.10f, 2.5f, 0.10f), charcoal, new Vector3(90f, 0f, 0f));
            AddPart("WallPipeRightBottom", PrimitiveType.Cylinder, interior, new Vector3(1.86f, -1.42f, -2.0f), new Vector3(0.10f, 2.5f, 0.10f), charcoal, new Vector3(90f, 0f, 0f));
            AddPart("CeilingBlueStripBroken", PrimitiveType.Cube, interior, new Vector3(0f, 1.19f, -1.1f), new Vector3(0.24f, 0.05f, 4.6f), slate, new Vector3(2f, 4f, -6f));

            // Crooked seats & scattered cockpit papers behind console
            AddPart("SeatLeft_Base", PrimitiveType.Cube, interior, new Vector3(-1.32f, -1.32f, 2.1f), new Vector3(0.85f, 0.52f, 1.15f), slate, new Vector3(0f, 0f, -12f));
            AddPart("SeatLeft_Back", PrimitiveType.Cube, interior, new Vector3(-1.72f, -0.85f, 2.1f), new Vector3(0.22f, 0.92f, 1.15f), cardboard, new Vector3(0f, 0f, -18f));
            AddPart("SeatRear_Base", PrimitiveType.Cube, interior, new Vector3(-1.32f, -1.32f, 4.3f), new Vector3(0.85f, 0.52f, 1.15f), slate, new Vector3(0f, 0f, 10f));
            AddPart("SeatRear_Back", PrimitiveType.Cube, interior, new Vector3(-1.72f, -0.85f, 4.3f), new Vector3(0.22f, 0.92f, 1.15f), cardboard, new Vector3(0f, 0f, 4f));
            AddPart("CabinDebrisCrate", PrimitiveType.Cube, interior, new Vector3(-0.35f, -1.40f, 3.65f), new Vector3(0.75f, 0.45f, 0.60f), cardboard, new Vector3(4f, 26f, -8f));
            AddPart("CabinPaper1", PrimitiveType.Cube, interior, new Vector3(0.25f, -1.61f, -0.85f), new Vector3(0.42f, 0.02f, 0.55f), cream, new Vector3(0f, 22f, 0f));
            AddPart("CabinPaper2", PrimitiveType.Cube, interior, new Vector3(-0.25f, -1.61f, 0.65f), new Vector3(0.38f, 0.02f, 0.50f), cream, new Vector3(0f, -34f, 0f));
            AddPart("EmergencyStrip", PrimitiveType.Cube, interior, new Vector3(-0.85f, 1.18f, 1.40f), new Vector3(0.24f, 0.08f, 2.20f), amber);

            // Cockpit fire flames, smoke & flickering flame light
            BuildCockpitFireAndSmoke(interior, out cockpitFireLight);

            // Cream horizontal waist stripes (skipping doorway at +X z=+0.75..+2.75)
            AddPart("StripeLeft", PrimitiveType.Cube, visuals, new Vector3(-2.15f, -0.78f, 0.75f), new Vector3(0.05f, 0.24f, 11.1f), cream);
            AddPart("StripeRightFront", PrimitiveType.Cube, visuals, new Vector3(2.15f, -0.78f, -2.05f), new Vector3(0.05f, 0.24f, 5.55f), cream);
            AddPart("StripeRightRear", PrimitiveType.Cube, visuals, new Vector3(2.15f, -0.78f, 4.55f), new Vector3(0.05f, 0.24f, 3.55f), cream);

            // Double-tier paper roof + AC vents
            AddPart("RoofLower", PrimitiveType.Cube, visuals, new Vector3(0f, 1.54f, 0.55f), new Vector3(3.96f, 0.44f, 11.1f), cream);
            AddPart("RoofCrown", PrimitiveType.Cube, visuals, new Vector3(0f, 1.88f, 0.65f), new Vector3(3.05f, 0.34f, 10.1f), cream);
            AddPart("RoofVent1", PrimitiveType.Cube, visuals, new Vector3(0f, 2.16f, -1.8f), new Vector3(1.55f, 0.26f, 1.65f), charcoal);
            AddPart("RoofVent2", PrimitiveType.Cube, visuals, new Vector3(0f, 2.16f, 2.8f), new Vector3(1.45f, 0.24f, 1.45f), charcoal);

            // Aerodynamic sloped front nose at -Z (buried forward edge in grass)
            AddPart("NoseBase", PrimitiveType.Cube, visuals, new Vector3(0f, -1.15f, -5.55f), new Vector3(4.06f, 1.45f, 2.25f), slate, new Vector3(8f, 0f, 0f));
            AddPart("NoseSlope", PrimitiveType.Cube, visuals, new Vector3(0f, 0.15f, -5.25f), new Vector3(3.90f, 1.85f, 2.05f), slate, new Vector3(24f, 0f, 0f));
            AddPart("Windshield", PrimitiveType.Cube, visuals, new Vector3(0f, 0.42f, -5.92f), new Vector3(3.25f, 1.15f, 0.25f), glass, new Vector3(24f, 0f, 0f));
            AddPart("WindshieldMullion", PrimitiveType.Cube, visuals, new Vector3(0f, 0.42f, -6.02f), new Vector3(0.16f, 1.18f, 0.28f), charcoal, new Vector3(24f, 0f, 0f));
            AddPart("Bumper", PrimitiveType.Cube, visuals, new Vector3(0f, -2.02f, -6.58f), new Vector3(4.18f, 0.56f, 0.72f), charcoal);
            AddPart("HeadlightLeft", PrimitiveType.Cylinder, visuals, new Vector3(-1.35f, -1.18f, -6.58f), new Vector3(0.42f, 0.15f, 0.42f), amber, new Vector3(90f, 0f, 0f));
            AddPart("HeadlightRightBroken", PrimitiveType.Cylinder, visuals, new Vector3(1.35f, -1.24f, -6.54f), new Vector3(0.42f, 0.15f, 0.42f), glass, new Vector3(82f, 12f, 0f));

            // Side windows (-X side full row, +X side leaving doorway gap at z=+0.75..+2.75)
            float[] leftWinZ = { -3.2f, -0.8f, 1.6f, 4.0f };
            for (int i = 0; i < leftWinZ.Length; i++)
            {
                AddSideWindow(visuals, -2.14f, leftWinZ[i], 0.18f, 1.65f, 1.12f, charcoal, glass);
            }

            float[] rightWinZ = { -3.2f, -0.8f, 4.2f };
            for (int i = 0; i < rightWinZ.Length; i++)
            {
                AddSideWindow(visuals, 2.14f, rightWinZ[i], 0.18f, 1.65f, 1.12f, charcoal, glass);
            }

            // Real open doorway frame (+X, z=+0.75..+2.75) with NO blocking slab
            AddPart("DoorFrameTop", PrimitiveType.Cube, visuals, new Vector3(2.14f, 0.96f, 1.75f), new Vector3(0.16f, 0.16f, 2.05f), charcoal);
            AddPart("DoorFrameLeft", PrimitiveType.Cube, visuals, new Vector3(2.14f, -0.34f, 0.76f), new Vector3(0.16f, 2.65f, 0.16f), charcoal);
            AddPart("DoorFrameRight", PrimitiveType.Cube, visuals, new Vector3(2.14f, -0.34f, 2.74f), new Vector3(0.16f, 2.65f, 0.16f), charcoal);
            AddPart("DoorThresholdGlow", PrimitiveType.Cube, visuals, new Vector3(2.04f, -1.64f, 1.75f), new Vector3(0.24f, 0.08f, 1.90f), amber);
            AddPart("DoorDropStep", PrimitiveType.Cube, visuals, new Vector3(2.44f, -1.90f, 1.75f), new Vector3(0.65f, 0.14f, 1.65f), steel, new Vector3(0f, 0f, -12f));

            // Jammed crooked exit door leaf (starts nearly closed with 0.22m daylight slit; pried open at Start)
            var openDoor = new GameObject("OpenExitDoorLeaf").transform;
            openDoor.SetParent(visuals, false);
            openDoor.localPosition = new Vector3(2.16f, -0.34f, 1.78f);
            openDoor.localRotation = Quaternion.Euler(-2f, 4f, 2f);
            AddPart("DoorLeafBody", PrimitiveType.Cube, openDoor, Vector3.zero, new Vector3(0.12f, 2.54f, 1.62f), slate);
            AddPart("DoorLeafStripe", PrimitiveType.Cube, openDoor, new Vector3(0.05f, -0.44f, 0f), new Vector3(0.04f, 0.22f, 1.56f), cream);
            AddPart("DoorLeafGlass", PrimitiveType.Cube, openDoor, new Vector3(0.04f, 0.52f, 0f), new Vector3(0.06f, 0.92f, 1.02f), glass);
            AddPart("DoorHandleBar", PrimitiveType.Cube, openDoor, new Vector3(-0.09f, -0.05f, -0.58f), new Vector3(0.06f, 0.36f, 0.08f), steel);
            jammedDoorLeaf = openDoor;

            // Moody flickering red emergency alarm light + doorway & console sparks
            var doorLightGo = new GameObject("CabinEmergencyLight");
            doorLightGo.transform.SetParent(visuals, false);
            doorLightGo.transform.localPosition = new Vector3(0.10f, 0.85f, 0.65f);
            cabinEmergencyLight = doorLightGo.AddComponent<Light>();
            cabinEmergencyLight.type = LightType.Point;
            cabinEmergencyLight.color = new Color(1.0f, 0.22f, 0.14f, 1f);
            cabinEmergencyLight.intensity = 4.2f;
            cabinEmergencyLight.range = 8.5f;

            var sparksPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SparksPrefabPath);
            if (sparksPrefab != null)
            {
                var cabinSpark = PrefabUtility.InstantiatePrefab(sparksPrefab, interior) as GameObject;
                if (cabinSpark != null)
                {
                    cabinSpark.name = "CabinDoorSparks";
                    cabinSpark.transform.localPosition = new Vector3(1.82f, -0.25f, 0.88f);
                    cabinSpark.transform.localScale = Vector3.one * 0.22f;
                }

                var consoleSpark = PrefabUtility.InstantiatePrefab(sparksPrefab, interior) as GameObject;
                if (consoleSpark != null)
                {
                    consoleSpark.name = "CockpitConsoleSparks";
                    consoleSpark.transform.localPosition = new Vector3(-0.35f, -0.68f, -2.95f);
                    consoleSpark.transform.localScale = Vector3.one * 0.34f;
                }
            }

            // Broken rear fracture face (+Z = +6.3) facing Gerbong 2
            AddPart("FractureBulkhead", PrimitiveType.Cube, visuals, new Vector3(0f, -0.15f, 6.28f), new Vector3(3.92f, 2.95f, 0.24f), cardboard);
            AddPart("FractureRib1", PrimitiveType.Cube, visuals, new Vector3(-1.1f, 0.65f, 6.62f), new Vector3(0.28f, 0.28f, 1.15f), charcoal, new Vector3(-14f, 18f, 0f));
            AddPart("FractureRib2", PrimitiveType.Cube, visuals, new Vector3(0.85f, -1.25f, 6.72f), new Vector3(0.32f, 0.24f, 1.35f), steel, new Vector3(10f, -16f, 8f));
            AddPart("FracturePipe", PrimitiveType.Cylinder, visuals, new Vector3(0.15f, 1.45f, 6.78f), new Vector3(0.14f, 0.72f, 0.14f), steel, new Vector3(72f, 15f, 0f));

            // Derailment bogie trucks & wheels
            AddWheelBogie(visuals, -3.7f, charcoal, steel);
            AddWheelBogie(visuals, 3.6f, charcoal, steel);
        }

        private static void BuildPassengerCarriageVisuals(
            Transform parent,
            Material slate,
            Material cream,
            Material charcoal,
            Material cardboard,
            Material glass,
            Material steel,
            Material amber)
        {
            var visuals = new GameObject("TrainVisuals").transform;
            visuals.SetParent(parent, false);

            AddPart("ChassisSkirt", PrimitiveType.Cube, visuals, new Vector3(0f, -2.05f, 0f), new Vector3(4.30f, 0.72f, 13.0f), charcoal);
            AddPart("CarBodyMain", PrimitiveType.Cube, visuals, new Vector3(0f, -0.18f, 0f), new Vector3(4.24f, 3.05f, 13.0f), slate);
            AddPart("StripeLeft", PrimitiveType.Cube, visuals, new Vector3(-2.13f, -0.78f, 0f), new Vector3(0.05f, 0.24f, 12.9f), cream);
            AddPart("StripeRight", PrimitiveType.Cube, visuals, new Vector3(2.13f, -0.78f, 0f), new Vector3(0.05f, 0.24f, 12.9f), cream);

            AddPart("RoofLower", PrimitiveType.Cube, visuals, new Vector3(0f, 1.54f, 0f), new Vector3(3.96f, 0.44f, 12.8f), cream);
            AddPart("RoofCrown", PrimitiveType.Cube, visuals, new Vector3(0f, 1.88f, 0f), new Vector3(3.05f, 0.34f, 11.8f), cream);
            AddPart("RoofVent1", PrimitiveType.Cube, visuals, new Vector3(0f, 2.16f, -2.6f), new Vector3(1.50f, 0.24f, 1.55f), charcoal);
            AddPart("RoofVent2", PrimitiveType.Cube, visuals, new Vector3(0f, 2.16f, 2.6f), new Vector3(1.50f, 0.24f, 1.55f), charcoal);

            float[] winZ = { -4.4f, -2.2f, 0.0f, 2.2f, 4.4f };
            for (int i = 0; i < winZ.Length; i++)
            {
                AddSideWindow(visuals, -2.14f, winZ[i], 0.18f, 1.60f, 1.12f, charcoal, glass);
                AddSideWindow(visuals, 2.14f, winZ[i], 0.18f, 1.60f, 1.12f, charcoal, glass);
            }

            // Torn front bellows & fractured bulkhead (-Z = -6.5) facing Gerbong 1
            AddPart("FrontFracturePlate", PrimitiveType.Cube, visuals, new Vector3(0f, -0.15f, -6.48f), new Vector3(3.92f, 2.95f, 0.22f), cardboard);
            for (int b = 0; b < 3; b++)
            {
                float bz = -6.68f - b * 0.22f;
                float tilt = (b + 1) * 5f;
                AddPart($"BellowsRib_{b}", PrimitiveType.Cube, visuals, new Vector3(0f, -0.15f - b * 0.05f, bz), new Vector3(2.55f, 2.45f, 0.12f), charcoal, new Vector3(tilt, (b % 2 == 0 ? 4f : -5f), 0f));
            }
            AddPart("SnappedBeam", PrimitiveType.Cube, visuals, new Vector3(1.05f, -1.65f, -6.95f), new Vector3(0.32f, 0.26f, 1.35f), steel, new Vector3(-16f, 12f, 0f));

            // Rear end cap (+Z = +6.55)
            AddPart("RearDoorOutline", PrimitiveType.Cube, visuals, new Vector3(0f, -0.22f, 6.53f), new Vector3(1.35f, 2.55f, 0.12f), charcoal);
            AddPart("RearBumper", PrimitiveType.Cube, visuals, new Vector3(0f, -2.02f, 6.62f), new Vector3(4.10f, 0.48f, 0.45f), charcoal);
            AddPart("RearLampLeft", PrimitiveType.Cylinder, visuals, new Vector3(-1.45f, -0.95f, 6.54f), new Vector3(0.28f, 0.10f, 0.28f), amber, new Vector3(90f, 0f, 0f));
            AddPart("RearLampRight", PrimitiveType.Cylinder, visuals, new Vector3(1.45f, -0.95f, 6.54f), new Vector3(0.28f, 0.10f, 0.28f), amber, new Vector3(90f, 0f, 0f));

            AddWheelBogie(visuals, -3.9f, charcoal, steel);
            AddWheelBogie(visuals, 3.9f, charcoal, steel);
        }

        private static void BuildGroundTracksAndDebris(
            Transform page01,
            Material cardboard,
            Material cream,
            Material steel,
            Material charcoal)
        {
            Transform oldProps = page01.Find("StrandedTrainProps");
            if (oldProps != null)
            {
                Object.DestroyImmediate(oldProps.gameObject);
            }

            var propsRoot = new GameObject("StrandedTrainProps").transform;
            propsRoot.SetParent(page01, false);
            propsRoot.position = new Vector3(0f, 13.273f, 0f);

            // Wooden sleepers & steel rails under Gerbong 1 (yaw ~ 352 deg)
            for (int i = 0; i < 10; i++)
            {
                float z = -23.5f + i * 1.45f;
                float x = 0.85f - (z + 17f) * 0.14f;
                AddPart($"Sleeper1_{i}", PrimitiveType.Cube, propsRoot, new Vector3(x, 0.04f, z), new Vector3(3.45f, 0.12f, 0.34f), cardboard, new Vector3(0f, -8f, 0f));
            }
            AddPart("Rail1Left", PrimitiveType.Cube, propsRoot, new Vector3(-0.35f, 0.12f, -16.8f), new Vector3(0.16f, 0.14f, 13.8f), steel, new Vector3(-3f, -8f, 0f));
            AddPart("Rail1Right", PrimitiveType.Cube, propsRoot, new Vector3(2.05f, 0.12f, -16.8f), new Vector3(0.16f, 0.14f, 13.8f), steel, new Vector3(-3f, -8f, 0f));

            // Wooden sleepers & bent rails under Gerbong 2 (z = -7.2 .. +6.5)
            for (int i = 0; i < 10; i++)
            {
                float z = -7.0f + i * 1.45f;
                float x = -1.65f - (z + 0.5f) * 0.14f;
                AddPart($"Sleeper2_{i}", PrimitiveType.Cube, propsRoot, new Vector3(x, 0.04f, z), new Vector3(3.45f, 0.12f, 0.34f), cardboard, new Vector3(0f, -8f, 0f));
            }
            AddPart("Rail2Left", PrimitiveType.Cube, propsRoot, new Vector3(-2.75f, 0.12f, -0.3f), new Vector3(0.16f, 0.14f, 13.8f), steel, new Vector3(2f, -8f, 0f));
            AddPart("Rail2Right", PrimitiveType.Cube, propsRoot, new Vector3(-0.45f, 0.12f, -0.3f), new Vector3(0.16f, 0.14f, 13.8f), steel, new Vector3(2f, -8f, 0f));

            // Buckled snapped rail ends poking up in the center break gap
            AddPart("SnappedRailA", PrimitiveType.Cube, propsRoot, new Vector3(0.85f, 0.42f, -9.25f), new Vector3(0.16f, 0.14f, 2.2f), steel, new Vector3(-26f, -14f, 0f));
            AddPart("SnappedRailB", PrimitiveType.Cube, propsRoot, new Vector3(-0.95f, 0.38f, -7.85f), new Vector3(0.16f, 0.14f, 2.0f), steel, new Vector3(22f, 10f, 0f));

            // Crash luggage + scattered paper pages leading from open exit door (x=3.5, z=-15.2) toward Kimi (x=6.5, z=-15.16)
            AddPart("DroppedSuitcase", PrimitiveType.Cube, propsRoot, new Vector3(3.95f, 0.22f, -13.65f), new Vector3(0.68f, 0.36f, 0.48f), cardboard, new Vector3(5f, 28f, -8f));
            AddPart("SuitcaseStrap", PrimitiveType.Cube, propsRoot, new Vector3(3.95f, 0.23f, -13.65f), new Vector3(0.14f, 0.38f, 0.50f), charcoal, new Vector3(5f, 28f, -8f));

            Vector3[] paperOffsets =
            {
                new Vector3(3.65f, 0.08f, -15.40f),
                new Vector3(4.35f, 0.09f, -14.85f),
                new Vector3(4.90f, 0.08f, -15.55f),
                new Vector3(5.55f, 0.09f, -14.95f),
                new Vector3(5.95f, 0.08f, -15.70f),
                new Vector3(3.35f, 0.08f, -16.20f)
            };
            for (int i = 0; i < paperOffsets.Length; i++)
            {
                AddPart($"ScatteredPage_{i}", PrimitiveType.Cube, propsRoot, paperOffsets[i], new Vector3(0.38f, 0.02f, 0.52f), cream, new Vector3(2f * (i % 3 - 1), i * 37f, 3f));
            }

            // Electrical spark emitter at the center coupling break
            var sparksPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SparksPrefabPath);
            if (sparksPrefab != null)
            {
                var sparkGo = PrefabUtility.InstantiatePrefab(sparksPrefab, propsRoot) as GameObject;
                if (sparkGo != null)
                {
                    sparkGo.name = "CenterWreckSparks";
                    sparkGo.transform.position = new Vector3(-0.35f, 15.98f, -8.70f);
                    sparkGo.transform.localScale = Vector3.one * 0.38f;
                }
            }
        }

        private static void BuildCockpitFireAndSmoke(Transform interior, out Light fireLight)
        {
            Texture2D sparkTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SparkTexPath);
            Material fireMat = CreateOrLoadSoftParticleMat("Assets/Materials/Mat_CabinFireParticle.mat", sparkTex, new Color(1f, 0.56f, 0.16f, 0.9f), true);
            Material smokeMat = CreateOrLoadSoftParticleMat("Assets/Materials/Mat_CabinSmokeParticle.mat", sparkTex, new Color(0.24f, 0.23f, 0.25f, 0.55f), false);

            Vector3[] flameSpots =
            {
                new Vector3(-0.48f, -0.78f, -3.12f),
                new Vector3(0.32f, -0.72f, -3.32f)
            };

            for (int i = 0; i < flameSpots.Length; i++)
            {
                var flameGo = new GameObject($"CockpitFireFlames_{i}");
                flameGo.transform.SetParent(interior, false);
                flameGo.transform.localPosition = flameSpots[i];
                var ps = flameGo.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.05f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(1.0f, 0.78f, 0.24f, 0.92f),
                    new Color(1.0f, 0.28f, 0.06f, 0.75f));
                main.maxParticles = 40;
                var em = ps.emission;
                em.rateOverTime = 24f;
                var sh = ps.shape;
                sh.shapeType = ParticleSystemShapeType.Cone;
                sh.angle = 22f;
                sh.radius = 0.18f;
                sh.rotation = new Vector3(-90f, 0f, 0f);
                var sol = ps.sizeOverLifetime;
                sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.35f, 1.1f), new Keyframe(1f, 0f)));
                var psr = flameGo.GetComponent<ParticleSystemRenderer>();
                psr.sharedMaterial = fireMat;
            }

            var smokeGo = new GameObject("CockpitFireSmoke");
            smokeGo.transform.SetParent(interior, false);
            smokeGo.transform.localPosition = new Vector3(-0.12f, -0.58f, -3.15f);
            var sps = smokeGo.AddComponent<ParticleSystem>();
            var smain = sps.main;
            smain.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.8f);
            smain.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.85f);
            smain.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.25f);
            smain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.28f, 0.26f, 0.28f, 0.45f),
                new Color(0.14f, 0.14f, 0.16f, 0.28f));
            smain.maxParticles = 50;
            var sem = sps.emission;
            sem.rateOverTime = 14f;
            var ssh = sps.shape;
            ssh.shapeType = ParticleSystemShapeType.Cone;
            ssh.angle = 30f;
            ssh.radius = 0.35f;
            ssh.rotation = new Vector3(-90f, 0f, 0f);
            var spsr = smokeGo.GetComponent<ParticleSystemRenderer>();
            spsr.sharedMaterial = smokeMat;

            var fireLightGo = new GameObject("CockpitFireLight");
            fireLightGo.transform.SetParent(interior, false);
            fireLightGo.transform.localPosition = new Vector3(-0.15f, -0.45f, -2.85f);
            fireLight = fireLightGo.AddComponent<Light>();
            fireLight.type = LightType.Point;
            fireLight.color = new Color(1.0f, 0.50f, 0.14f, 1f);
            fireLight.intensity = 3.6f;
            fireLight.range = 6.5f;
        }

        private static void WireIntroController(Transform car1, Transform jammedDoor, Transform consoleLook, Light cabinLight, Light fireLight, Material slateMat)
        {
            GameObject gameSystems = GameObject.Find("GameSystems") ?? GameObject.Find("Player");
            if (gameSystems == null)
            {
                return;
            }

            var intro = gameSystems.GetComponent<StrandedTrainIntroController>();
            if (intro == null)
            {
                intro = gameSystems.AddComponent<StrandedTrainIntroController>();
            }

            var player = Object.FindFirstObjectByType<PlayerController>();
            Camera cam = Camera.main;
            var so = new SerializedObject(intro);
            so.FindProperty("player").objectReferenceValue = player;
            if (player != null)
            {
                so.FindProperty("inputReader").objectReferenceValue = player.GetComponent<PlayerInputReader>();
            }

            so.FindProperty("mainCamera").objectReferenceValue = cam;
            so.FindProperty("followCamera").objectReferenceValue = cam != null ? cam.GetComponent<FollowCameraController>() : null;
            so.FindProperty("carriageRoot").objectReferenceValue = car1;
            so.FindProperty("carriageCollider").objectReferenceValue = car1 != null ? car1.GetComponent<BoxCollider>() : null;
            so.FindProperty("jammedDoorLeaf").objectReferenceValue = jammedDoor;
            so.FindProperty("cockpitConsoleLookTarget").objectReferenceValue = consoleLook;
            so.FindProperty("cabinEmergencyLight").objectReferenceValue = cabinLight;
            so.FindProperty("cockpitFireLight").objectReferenceValue = fireLight;
            so.FindProperty("handMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(KimiCreamMatPath) ?? AssetDatabase.LoadAssetAtPath<Material>(PaperCreamMatPath);
            so.FindProperty("cuffMaterial").objectReferenceValue = slateMat;
            so.FindProperty("alarmClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(AlarmClipPath);
            so.FindProperty("sparkLoopClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(SparkLoopClipPath);
            so.FindProperty("airLeakClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(AirLeakClipPath);
            so.FindProperty("pryBumpClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(DoorBumpClipPath);
            so.FindProperty("doorOpenBurstClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(DoorOpenClipPath);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddSideWindow(Transform parent, float sideX, float posZ, float posY, float widthZ, float heightY, Material frameMat, Material glassMat)
        {
            float dir = sideX >= 0f ? 1f : -1f;
            AddPart($"WinFrame_{sideX:F0}_{posZ:F1}", PrimitiveType.Cube, parent, new Vector3(sideX, posY, posZ), new Vector3(0.10f, heightY + 0.16f, widthZ + 0.16f), frameMat);
            AddPart($"WinGlass_{sideX:F0}_{posZ:F1}", PrimitiveType.Cube, parent, new Vector3(sideX + dir * 0.02f, posY, posZ), new Vector3(0.08f, heightY, widthZ), glassMat);
        }

        private static void AddWheelBogie(Transform parent, float localZ, Material frameMat, Material wheelMat)
        {
            var bogie = new GameObject($"Bogie_{localZ:F1}").transform;
            bogie.SetParent(parent, false);
            bogie.localPosition = new Vector3(0f, -2.26f, localZ);
            AddPart("BogieFrame", PrimitiveType.Cube, bogie, Vector3.zero, new Vector3(3.15f, 0.42f, 2.35f), frameMat);
            float[] wheelZ = { -0.78f, 0.78f };
            float[] wheelX = { -1.55f, 1.55f };
            for (int iz = 0; iz < wheelZ.Length; iz++)
            {
                for (int ix = 0; ix < wheelX.Length; ix++)
                {
                    AddPart($"Wheel_{ix}_{iz}", PrimitiveType.Cylinder, bogie, new Vector3(wheelX[ix], -0.18f, wheelZ[iz]), new Vector3(0.78f, 0.14f, 0.78f), wheelMat, new Vector3(0f, 0f, 90f));
                }
            }
        }

        private static GameObject AddPart(string name, PrimitiveType primitive, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, Vector3? localEuler = null)
        {
            var go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localEuler.HasValue ? Quaternion.Euler(localEuler.Value) : Quaternion.identity;
            go.transform.localScale = localScale;

            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }

            if (mat != null)
            {
                go.GetComponent<Renderer>().sharedMaterial = mat;
            }

            return go;
        }

        private static Material CreateOrLoadPaperMat(string path, Color color, float shadowStrength, float fresnelStrength, bool smoothGlass = false)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find(PaperShaderName) ?? Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            Color shadowTint = smoothGlass
                ? new Color(0.06f, 0.08f, 0.14f, 1f)
                : new Color(color.r * 0.55f, color.g * 0.58f, color.b * 0.66f, 1f);

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_ShadowTint")) mat.SetColor("_ShadowTint", shadowTint);
            if (mat.HasProperty("_GrainStrength")) mat.SetFloat("_GrainStrength", smoothGlass ? 0f : 0.018f);
            if (mat.HasProperty("_CreaseStrength")) mat.SetFloat("_CreaseStrength", 0f);
            if (mat.HasProperty("_InkEdgeStrength")) mat.SetFloat("_InkEdgeStrength", smoothGlass ? 0.04f : 0.06f);
            if (mat.HasProperty("_InkBleed")) mat.SetFloat("_InkBleed", smoothGlass ? 0f : 0.015f);
            if (mat.HasProperty("_WrapAmount")) mat.SetFloat("_WrapAmount", 0.35f);
            if (mat.HasProperty("_ShadowStrength")) mat.SetFloat("_ShadowStrength", shadowStrength);
            if (mat.HasProperty("_FresnelStrength")) mat.SetFloat("_FresnelStrength", fresnelStrength);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrLoadEmissiveMat(string path, Color color)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find(PaperShaderName);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrLoadSoftParticleMat(string path, Texture2D tex, Color color, bool additive)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (tex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
#endif
