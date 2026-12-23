#if UNITY_EDITOR
using System.Collections.Generic;
using LostInFolds.Dungeon;
using LostInFolds.Player;
using LostInFolds.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace LostInFolds.Editor
{
    /// <summary>
    /// Rebuilds "Kereta patahan" and "Kereta patahan(1)" inside PrototypeScene/Book/Page01_BangkaiKereta:
    /// - Interior matches PrologCutscene 1:1 (cloned kendali, EmergencyBrakeLever, Lampu Visual, Penyambung 1-2, pipes & posters)
    /// - Strips all embedded FBX Camera/AudioListener/foreign Light components so Main Camera never gets hijacked
    /// - Exterior redesigned as a crashed futuristic Space Train with angled shuttle nose, armor ribs, ion thrusters & mag-lev skids.
    /// </summary>
    public static class StrandedTrainSceneBuilder
    {
        private const string PrototypeScenePath = "Assets/Scenes/PrototypeScene.unity";
        private const string PrologScenePath = "Assets/Scenes/PrologCutscene.unity";

        private const string PaperShaderName = "LostInFolds/PaperCraftLit";
        private const string SlateBlueMatPath = "Assets/Materials/Mat_SlateBlue.mat";
        private const string PaperCreamMatPath = "Assets/Materials/Mat_PaperCream.mat";
        private const string CharcoalInkMatPath = "Assets/Materials/Mat_CharcoalInk.mat";
        private const string CardboardTanMatPath = "Assets/Materials/Mat_CardboardTan.mat";
        private const string WindowMatPath = "Assets/Materials/Mat_TrainWindowGlass.mat";
        private const string SteelMatPath = "Assets/Materials/Mat_TrainRustMetal.mat";
        private const string AmberMatPath = "Assets/Materials/Mat_TrainAmberLight.mat";
        private const string SpaceArmorMatPath = "Assets/Materials/Mat_SpaceHullArmor.mat";
        private const string SpaceGunmetalMatPath = "Assets/Materials/Mat_SpaceGunmetal.mat";
        private const string SpaceCyanGlowMatPath = "Assets/Materials/Mat_SpaceCyanGlow.mat";
        private const string KimiCreamMatPath = "Assets/Materials/Mat_KimiPaper_Cream.mat";

        private const string SparksPrefabPath = "Assets/PrologTrain/UnityTechnologies/ParticlePack/EffectExamples/Misc Effects/Prefabs/ElectricalSparks.prefab";
        private const string SparkTexPath = "Assets/PrologTrain/UnityTechnologies/ParticlePack/EffectExamples/Misc Effects/Textures/SparkParticle.tif";
        private const string PenyambungFbxPath = "Assets/PrologTrain/3DAssets/Penyambung.fbx";

        private const string PrologMetalFloorMatPath = "Assets/PrologTrain/Material & Texture/Textures/Metal050A_1K-JPG/Materials/Metal050A_1K-JPG_Color.mat";
        private const string PrologWallSlateMatPath = "Assets/PrologTrain/Material & Texture/Material.004.mat";
        private const string PrologTealMatPath = "Assets/PrologTrain/Material & Texture/Pilar.001.mat";
        private const string PrologCyanGlowMatPath = "Assets/PrologTrain/Material & Texture/Material/bercahaya 1.mat";
        private const string PrologCyanSoftMatPath = "Assets/PrologTrain/Material & Texture/Material/bercahaya.mat";
        private const string PrologBatteryMatPath = "Assets/PrologTrain/Material & Texture/Material/Battery.mat";
        private const string PrologRedGlowMatPath = "Assets/PrologTrain/Material & Texture/Material/Red.mat";
        private const string SilverMatPath = "Assets/PrologTrain/Material & Texture/Material/Silver.mat";
        private const string LeverRedMatPath = "Assets/PrologTrain/Materials/Mat_PrologLeverRed.mat";

        private const string PosterSurveyTexPath = "Assets/PrologTrain/Decal/poster/THE LATE NIGHT SURVEY.png";
        private const string PosterUniverseTexPath = "Assets/PrologTrain/Decal/poster/Silent Universe.png";
        private const string PosterMPath = "Assets/PrologTrain/Decal/poster/Mposter.png";

        private const string AlarmClipPath = "Assets/PrologTrain/_Project/Audio/OpenGameArtCC0/oga_incident_alarm.ogg";
        private const string SparkLoopClipPath = "Assets/PrologTrain/_Project/Audio/SFX/SparkArcLoopClip.wav";
        private const string AirLeakClipPath = "Assets/PrologTrain/_Project/Audio/Ambience/AirLeakLoopClip.wav";
        private const string DoorBumpClipPath = "Assets/PrologTrain/_Project/Audio/SFX/DoorLockSealClip.wav";
        private const string DoorOpenClipPath = "Assets/PrologTrain/_Project/Audio/SFX/DoorSlideOpenClip.wav";
        private const string SparkBurstClipPath = "Assets/PrologTrain/_Project/Audio/SFX/sfxmint-fire-electric-spark-36.mp3";
        private const string PowerOutageClipPath = "Assets/PrologTrain/_Project/Audio/SFX/sfxmint-power-outage-07.mp3";
        private const string FootstepClipPath = "Assets/PrologTrain/_Project/Audio/SFX/MetalFootstepClip3.wav";
        private const string SuspenseBgmClipPath = "Assets/PrologTrain/_Project/Audio/Music/Look Out - Myuu.ogg";

        private const string PcRpAssetPath = "Assets/Settings/PC_RPAsset.asset";
        private const string PrologRendererPath = "Assets/PrologTrain/Settings/Prolog_Renderer.asset";
        private const string SpaceVolumeProfilePath = "Assets/PrologTrain/_Project/Settings/SpacePostProcessProfile.asset";
        private const string MildNoisePath = "Packages/com.unity.cinemachine/Presets/Noise/Handheld_normal_mild.asset";
        private const string StrongNoisePath = "Packages/com.unity.cinemachine/Presets/Noise/Handheld_normal_strong.asset";
        private const string ShakeNoisePath = "Packages/com.unity.cinemachine/Presets/Noise/6D Shake.asset";
        private const string Ual1FbxPath = "Assets/Art/Animation/Universal Animation Library[Standard]/Universal Animation Library[Standard]/Unity/UAL1_Standard.fbx";
        private const string IntroKimiControllerPath = "Assets/Animations/StrandedIntroKimi.controller";

        private struct MaterialPalette
        {
            public Material HullArmor;
            public Material Gunmetal;
            public Material TealTrim;
            public Material Silver;
            public Material Charcoal;
            public Material Cardboard;
            public Material Cream;
            public Material Glass;
            public Material CyanGlow;
            public Material CyanSoft;
            public Material Battery;
            public Material RedGlow;
            public Material Amber;
            public Material PrologFloor;
            public Material PrologWall;
        }

        [MenuItem("Lost in Folds/Rebuild Prototype Stranded Train")]
        public static void RebuildStrandedTrain()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Stop Play Mode before rebuilding Prototype Stranded Train.");
                return;
            }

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

            MaterialPalette pal = LoadOrBuildPalette();

            // Set crashed nose dive to -5.0 deg & y=16.02 so cabin floor sits cleanly above every grass blade tip while lower keel rests flush in turf
            Transform car1 = PrepareCarriageRoot(page01.transform, "Kereta patahan", new Vector3(0.65f, 16.02f, -17.07f), new Vector3(355.0f, 351.9f, 0.1f));
            Transform car2 = PrepareCarriageRoot(page01.transform, "Kereta patahan(1)", new Vector3(-1.71f, 15.76f, -0.35f), new Vector3(10.4f, 351.9f, 359.7f));

            BuildEngineSpaceCarriage(car1, pal, out Transform jammedDoor, out Transform consoleLook, out Light cabinLight, out Light fireLight);
            BuildPassengerSpaceCarriage(car2, pal);
            BuildSpaceMaglevTracksAndDebris(page01.transform, pal);

            // Clean any stray cameras on either carriage just in case
            StripForeignCamerasAndListeners(car1);
            StripForeignCamerasAndListeners(car2);

            RestoreEditCameraState();
            AnimatorController introController = BuildOrLoadIntroAnimatorController();
            BuildCinemachineAndVolumeRig(
                out CinemachineBrain brain,
                out CinemachineCamera vcamBlackout,
                out CinemachineBasicMultiChannelPerlin blackoutNoise,
                out CinemachineCamera vcamCabin3rd,
                out CinemachineBasicMultiChannelPerlin cabin3rdNoise,
                out CinemachineCamera vcamFppAction,
                out CinemachineBasicMultiChannelPerlin fppActionNoise,
                out CinemachineCamera vcamOutsideCollapse,
                out CinemachineBasicMultiChannelPerlin collapseNoise,
                out CinemachineCamera vcamLookPullback,
                out CinemachineBasicMultiChannelPerlin lookPullbackNoise,
                out Volume cutsceneVolume,
                out int prologRendererIndex);

            WireIntroController(
                car1, jammedDoor, consoleLook, cabinLight, fireLight, pal.HullArmor, introController,
                brain, vcamBlackout, blackoutNoise, vcamCabin3rd, cabin3rdNoise,
                vcamFppAction, fppActionNoise, vcamOutsideCollapse, collapseNoise,
                vcamLookPullback, lookPullbackNoise, cutsceneVolume, prologRendererIndex);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, PrototypeScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Rebuilt Space-Train Exterior + Prolog-Matched Interior inside PrototypeScene/Book/Page01_BangkaiKereta.");
        }

        private static MaterialPalette LoadOrBuildPalette()
        {
            Material slate = AssetDatabase.LoadAssetAtPath<Material>(SlateBlueMatPath);
            Material cream = AssetDatabase.LoadAssetAtPath<Material>(PaperCreamMatPath);
            Material charcoal = AssetDatabase.LoadAssetAtPath<Material>(CharcoalInkMatPath);
            Material cardboard = AssetDatabase.LoadAssetAtPath<Material>(CardboardTanMatPath);

            Material glass = CreateOrLoadPaperMat(WindowMatPath, new Color(0.08f, 0.13f, 0.22f, 1f), 0.14f, 0.08f, true);
            Material gunmetal = CreateOrLoadPaperMat(SpaceGunmetalMatPath, new Color(0.12f, 0.15f, 0.20f, 1f), 0.20f, 0.08f);
            Material hullArmor = CreateOrLoadPaperMat(SpaceArmorMatPath, new Color(0.28f, 0.37f, 0.49f, 1f), 0.18f, 0.12f);
            Material steel = CreateOrLoadPaperMat(SteelMatPath, new Color(0.45f, 0.49f, 0.56f, 1f), 0.18f, 0.10f);
            Material amber = CreateOrLoadEmissiveMat(AmberMatPath, new Color(1.0f, 0.68f, 0.22f, 1f));
            Material cyanGlow = CreateOrLoadEmissiveMat(SpaceCyanGlowMatPath, new Color(0.28f, 0.94f, 1.0f, 1f));
            Material cyanSoft = CreateOrLoadEmissiveMat("Assets/Materials/Mat_SpaceCyanTrim.mat", new Color(0.14f, 0.72f, 0.88f, 1f));
            Material redGlow = AssetDatabase.LoadAssetAtPath<Material>(PrologRedGlowMatPath) ?? amber;
            Material teal = AssetDatabase.LoadAssetAtPath<Material>(PrologTealMatPath) ?? hullArmor;
            Material silver = AssetDatabase.LoadAssetAtPath<Material>(SilverMatPath) ?? steel;
            Material battery = AssetDatabase.LoadAssetAtPath<Material>(PrologBatteryMatPath) ?? cyanGlow;
            Material prologFloor = AssetDatabase.LoadAssetAtPath<Material>(PrologMetalFloorMatPath) ?? steel;
            Material prologWall = AssetDatabase.LoadAssetAtPath<Material>(PrologWallSlateMatPath) ?? gunmetal;

            return new MaterialPalette
            {
                HullArmor = hullArmor ?? slate,
                Gunmetal = gunmetal ?? charcoal,
                TealTrim = teal,
                Silver = silver,
                Charcoal = charcoal ?? gunmetal,
                Cardboard = cardboard,
                Cream = cream,
                Glass = glass,
                CyanGlow = cyanGlow,
                CyanSoft = cyanSoft,
                Battery = battery,
                RedGlow = redGlow,
                Amber = amber,
                PrologFloor = prologFloor,
                PrologWall = prologWall
            };
        }

        private static Transform PrepareCarriageRoot(Transform page01, string name, Vector3 targetPos, Vector3 targetEuler)
        {
            Transform existing = page01.Find(name);
            int siblingIndex = existing != null ? existing.GetSiblingIndex() : 0;
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            var root = new GameObject(name);
            root.transform.SetParent(page01, false);
            root.transform.position = targetPos;
            root.transform.rotation = Quaternion.Euler(targetEuler);
            root.transform.localScale = Vector3.one;
            root.transform.SetSiblingIndex(siblingIndex);

            var col = root.AddComponent<BoxCollider>();
            col.center = Vector3.zero;
            col.size = new Vector3(4.45f, 4.90f, 13.6f);
            return root.transform;
        }

        private static void BuildEngineSpaceCarriage(
            Transform parent,
            MaterialPalette pal,
            out Transform jammedDoorLeaf,
            out Transform consoleLookTarget,
            out Light cabinEmergencyLight,
            out Light cockpitFireLight)
        {
            var visuals = new GameObject("TrainVisuals").transform;
            visuals.SetParent(parent, false);

            // 1. Interior Shell + Cloned PrologCutscene Cockpit Assembly (1:1 Prolog match)
            var interior = new GameObject("CabinInterior").transform;
            interior.SetParent(visuals, false);

            // Dark metallic Prolog corridor liner matching Gerbong_Mesin materials & exact 3.6m interior width
            AddPart("CabinFloor", PrimitiveType.Cube, interior, new Vector3(0f, -1.70f, 0.70f), new Vector3(4.06f, 0.16f, 11.8f), pal.PrologFloor);
            AddPart("CabinCeiling", PrimitiveType.Cube, interior, new Vector3(0f, 1.18f, 0.70f), new Vector3(3.84f, 0.14f, 11.8f), pal.PrologFloor);
            AddPart("LeftWallInner", PrimitiveType.Cube, interior, new Vector3(-1.88f, -0.26f, 0.70f), new Vector3(0.14f, 2.86f, 11.8f), pal.PrologWall);
            // Lower bulkhead only so kendali's upper 3 front bridge windows look cleanly onto dark space visor glass
            AddPart("FrontBulkheadInnerLow", PrimitiveType.Cube, interior, new Vector3(0f, -1.05f, -5.08f), new Vector3(3.96f, 1.25f, 0.16f), pal.PrologWall);
            AddPart("FrontBridgeVisorInner", PrimitiveType.Cube, interior, new Vector3(0f, 0.35f, -5.12f), new Vector3(3.75f, 1.65f, 0.12f), pal.Glass);
            AddPart("RightWallInnerFront", PrimitiveType.Cube, interior, new Vector3(1.88f, -0.26f, -2.30f), new Vector3(0.14f, 2.86f, 5.50f), pal.PrologFloor);
            AddPart("RightWallInnerRear", PrimitiveType.Cube, interior, new Vector3(1.88f, -0.26f, 4.55f), new Vector3(0.14f, 2.86f, 4.10f), pal.PrologFloor);
            AddPart("RightWallInnerHeader", PrimitiveType.Cube, interior, new Vector3(1.88f, 0.96f, 1.45f), new Vector3(0.14f, 0.42f, 2.05f), pal.PrologFloor);

            // Teal Prolog interior pilasters matching Pilar.001 columns
            float[] pillarZ = { -4.4f, -2.2f, 0.0f, 2.65f, 4.8f };
            foreach (float pz in pillarZ)
            {
                AddPart($"InnerPillarL_{pz:F1}", PrimitiveType.Cube, interior, new Vector3(-1.78f, -0.26f, pz), new Vector3(0.12f, 2.80f, 0.22f), pal.TealTrim);
                if (pz < 0.2f || pz > 2.5f)
                {
                    AddPart($"InnerPillarR_{pz:F1}", PrimitiveType.Cube, interior, new Vector3(1.78f, -0.26f, pz), new Vector3(0.12f, 2.80f, 0.22f), pal.TealTrim);
                }
            }

            // Prolog corridor pipes along left & right walls (upper & lower silver pipes)
            AddPart("PipeLeftTop", PrimitiveType.Cylinder, interior, new Vector3(-1.72f, 0.88f, 0.65f), new Vector3(0.09f, 5.6f, 0.09f), pal.Silver, new Vector3(90f, 0f, 0f));
            AddPart("PipeLeftLow", PrimitiveType.Cylinder, interior, new Vector3(-1.72f, -1.42f, 0.65f), new Vector3(0.09f, 5.6f, 0.09f), pal.PrologWall, new Vector3(90f, 0f, 0f));
            AddPart("PipeRightTop", PrimitiveType.Cylinder, interior, new Vector3(1.72f, 0.88f, -2.35f), new Vector3(0.09f, 2.65f, 0.09f), pal.Silver, new Vector3(90f, 0f, 0f));
            AddPart("PipeRightLow", PrimitiveType.Cylinder, interior, new Vector3(1.72f, -1.42f, -2.35f), new Vector3(0.09f, 2.65f, 0.09f), pal.PrologWall, new Vector3(90f, 0f, 0f));

            // Clone real kendali (with screen/keyboard sub-cubes), Lampu Visual ceiling tubes, EmergencyBrakeLever & Penyambung 1-2 from PrologCutscene
            ClonePrologCockpitObjects(interior, pal, out consoleLookTarget);

            // Overhead glowing cyan strips + flickering crimson emergency strip matching PrologCutscene
            AddPart("PrologCeilingStripRearDamaged", PrimitiveType.Cube, interior, new Vector3(0.12f, 1.02f, 2.3f), new Vector3(0.16f, 0.12f, 2.4f), pal.CyanSoft, new Vector3(4f, 6f, -9f));
            AddPart("EmergencyRedStrip", PrimitiveType.Cube, interior, new Vector3(-0.72f, 1.06f, -1.1f), new Vector3(0.12f, 0.08f, 2.6f), pal.RedGlow);

            // Prolog wall posters inside cockpit
            AddPrologPosterQuad(interior, "Poster_LateNightSurvey", PosterSurveyTexPath, new Vector3(-1.79f, 0.05f, -2.65f), new Vector3(0f, -90f, 0f), new Vector2(0.86f, 1.22f));
            AddPrologPosterQuad(interior, "Poster_SilentUniverse", PosterUniverseTexPath, new Vector3(-1.79f, 0.10f, 0.65f), new Vector3(0f, -90f, 2f), new Vector2(0.84f, 1.18f));
            AddPrologPosterQuad(interior, "Poster_FrontWarning", PosterMPath, new Vector3(-1.79f, 0.05f, -4.10f), new Vector3(0f, -90f, -3f), new Vector2(0.68f, 0.92f));

            // Scattered cockpit papers on metal deck
            AddPart("CabinPaper1", PrimitiveType.Cube, interior, new Vector3(0.32f, -1.61f, -1.25f), new Vector3(0.38f, 0.015f, 0.52f), pal.Cream, new Vector3(0f, 24f, 0f));
            AddPart("CabinPaper2", PrimitiveType.Cube, interior, new Vector3(-0.28f, -1.61f, 0.35f), new Vector3(0.34f, 0.015f, 0.46f), pal.Cream, new Vector3(0f, -31f, 0f));

            // Console fire, smoke, sparks & flickering emergency alarm light
            BuildCockpitFireAndSmoke(interior, out cockpitFireLight);
            var doorLightGo = new GameObject("CabinEmergencyLight");
            doorLightGo.transform.SetParent(interior, false);
            doorLightGo.transform.localPosition = new Vector3(0.05f, 0.78f, -0.35f);
            cabinEmergencyLight = doorLightGo.AddComponent<Light>();
            cabinEmergencyLight.type = LightType.Point;
            cabinEmergencyLight.color = new Color(1.0f, 0.22f, 0.14f, 1f);
            cabinEmergencyLight.intensity = 4.6f;
            cabinEmergencyLight.range = 9.5f;

            SpawnPrologSparks(interior, "CabinDoorSparks", new Vector3(1.75f, -0.25f, 0.58f), 0.24f);
            SpawnPrologSparks(interior, "CockpitConsoleSparks", new Vector3(-0.32f, -0.66f, -3.15f), 0.34f);

            // 2. Futuristic Space-Train Exterior around Engine Carriage
            BuildEngineSpaceTrainExterior(visuals, pal, out jammedDoorLeaf);
        }

        private static void ClonePrologCockpitObjects(Transform interior, MaterialPalette pal, out Transform consoleLookTarget)
        {
            consoleLookTarget = null;
            Scene prologScene = default;
            bool openedProlog = false;

            if (System.IO.File.Exists(PrologScenePath))
            {
                prologScene = EditorSceneManager.OpenScene(PrologScenePath, OpenSceneMode.Additive);
                openedProlog = prologScene.IsValid();
            }

            try
            {
                GameObject trainRoot = null;
                GameObject prologLever = null;
                if (openedProlog)
                {
                    foreach (GameObject root in prologScene.GetRootGameObjects())
                    {
                        if (root.name == "TrainRoot_3 (Model_2_New)") trainRoot = root;
                        else if (root.name == "EmergencyBrakeLever") prologLever = root;
                    }
                }

                Transform gm = trainRoot != null ? trainRoot.transform.Find("Gerbong_Mesin (Gerbong 1 & 2)") : null;
                Transform origKendali = gm != null ? gm.Find("kendali") : null;
                Transform origLightGerbong = gm != null ? gm.Find("Light Gerbong 2") : null;
                Transform origPenyambung = trainRoot != null ? trainRoot.transform.Find("Penyambung 1 - 2") : null;

                // Clone actual kendali (includes all Cube (1)..(7) screens/keyboards from PrologCutscene, minus Blender Camera)
                if (origKendali != null)
                {
                    var kendaliCopy = Object.Instantiate(origKendali.gameObject, interior);
                    kendaliCopy.name = "CockpitConsole_Kendali";
                    kendaliCopy.transform.localPosition = new Vector3(0f, -0.96f, -3.72f);
                    kendaliCopy.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    kendaliCopy.transform.localScale = new Vector3(0.76f, 0.72f, 0.76f);
                    StripForeignCamerasAndListeners(kendaliCopy.transform);
                    StripColliders(kendaliCopy.transform);
                }

                // Clone glowing ceiling tube "Lampu Visual" from PrologCutscene
                bool spawnedTube = false;
                if (origLightGerbong != null)
                {
                    for (int i = 0; i < origLightGerbong.childCount; i++)
                    {
                        Transform ch = origLightGerbong.GetChild(i);
                        if (ch.name.Contains("Lampu Visual") && ch.GetComponent<Renderer>() != null && !spawnedTube)
                        {
                            var tube = Object.Instantiate(ch.gameObject, interior);
                            tube.name = "PrologCeilingTube_Front";
                            tube.transform.localPosition = new Vector3(0f, 1.05f, -1.95f);
                            tube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                            tube.transform.localScale = new Vector3(0.14f, 1.95f, 0.14f);
                            StripForeignCamerasAndListeners(tube.transform);
                            spawnedTube = true;
                        }
                    }
                }
                if (!spawnedTube)
                {
                    AddPart("PrologCeilingTube_Front", PrimitiveType.Cube, interior, new Vector3(0f, 1.05f, -1.95f), new Vector3(0.16f, 0.14f, 3.8f), pal.CyanGlow);
                }

                // Clone real EmergencyBrakeLever pulled to +42° toward Kimi
                if (prologLever != null)
                {
                    var leverCopy = Object.Instantiate(prologLever, interior);
                    leverCopy.name = "CockpitEmergencyBrakeLever";
                    leverCopy.transform.localPosition = new Vector3(-0.56f, -0.90f, -3.12f);
                    leverCopy.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    leverCopy.transform.localScale = Vector3.one * 1.15f;
                    Transform piv = leverCopy.transform.Find("BrakeLeverPivot");
                    if (piv != null)
                    {
                        piv.localRotation = Quaternion.Euler(0f, 0f, 42f);
                    }
                    StripForeignCamerasAndListeners(leverCopy.transform);
                }
                else
                {
                    BuildFallbackBrakeLever(interior, pal);
                }

                // Clone real Penyambung 1 - 2 bulkhead & sliding Door scaled strictly inside the 3.6m cabin
                if (origPenyambung != null)
                {
                    var bulkheadCopy = Object.Instantiate(origPenyambung.gameObject, interior);
                    bulkheadCopy.name = "PrologRearBulkhead_Penyambung";
                    bulkheadCopy.transform.localPosition = new Vector3(0f, -1.68f, 3.35f);
                    bulkheadCopy.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
                    bulkheadCopy.transform.localScale = new Vector3(0.48f, 0.48f, 0.48f);
                    StripForeignCamerasAndListeners(bulkheadCopy.transform);
                }
            }
            finally
            {
                if (openedProlog)
                {
                    EditorSceneManager.CloseScene(prologScene, true);
                }
            }

            var lookTargetGo = new GameObject("CockpitConsoleLookTarget");
            lookTargetGo.transform.SetParent(interior, false);
            lookTargetGo.transform.localPosition = new Vector3(0f, -0.74f, -3.35f);
            consoleLookTarget = lookTargetGo.transform;
        }

        private static void BuildFallbackBrakeLever(Transform interior, MaterialPalette pal)
        {
            Material leverRedMat = AssetDatabase.LoadAssetAtPath<Material>(LeverRedMatPath) ?? pal.Amber;
            var leverRoot = new GameObject("CockpitEmergencyBrakeLever").transform;
            leverRoot.SetParent(interior, false);
            leverRoot.localPosition = new Vector3(-0.62f, -0.74f, -2.85f);
            leverRoot.localRotation = Quaternion.Euler(0f, 90f, 0f);
            AddPart("LeverPlate", PrimitiveType.Cube, leverRoot, Vector3.zero, new Vector3(0.14f, 0.02f, 0.10f), pal.Charcoal);
            var leverPivot = new GameObject("LeverPivot").transform;
            leverPivot.SetParent(leverRoot, false);
            leverPivot.localPosition = new Vector3(0f, 0.015f, 0f);
            leverPivot.localRotation = Quaternion.Euler(0f, 0f, 42f);
            AddPart("LeverShaft", PrimitiveType.Cylinder, leverPivot, new Vector3(0f, 0.11f, 0f), new Vector3(0.02f, 0.11f, 0.02f), pal.Silver);
            AddPart("LeverHandle", PrimitiveType.Cylinder, leverPivot, new Vector3(0f, 0.22f, 0f), new Vector3(0.034f, 0.07f, 0.034f), leverRedMat, new Vector3(90f, 0f, 0f));
        }

        private static void BuildEngineSpaceTrainExterior(Transform visuals, MaterialPalette pal, out Transform jammedDoorLeaf)
        {
            // Dark titanium lower keel & armored outer hull walls
            AddPart("OuterUnderKeel", PrimitiveType.Cube, visuals, new Vector3(0f, -2.14f, 0.45f), new Vector3(4.32f, 0.78f, 12.6f), pal.Gunmetal);
            AddPart("OuterSideLeft", PrimitiveType.Cube, visuals, new Vector3(-2.06f, -0.26f, 0.65f), new Vector3(0.22f, 2.94f, 11.9f), pal.HullArmor);
            AddPart("OuterSideRightFront", PrimitiveType.Cube, visuals, new Vector3(2.06f, -0.26f, -2.30f), new Vector3(0.22f, 2.94f, 5.65f), pal.HullArmor);
            AddPart("OuterSideRightRear", PrimitiveType.Cube, visuals, new Vector3(2.06f, -0.26f, 4.55f), new Vector3(0.22f, 2.94f, 4.20f), pal.HullArmor);
            AddPart("OuterSideRightHeader", PrimitiveType.Cube, visuals, new Vector3(2.06f, 0.96f, 1.45f), new Vector3(0.22f, 0.50f, 2.10f), pal.HullArmor);

            // Futuristic beveled spacecraft roof silhouette (45 deg chamfered cant-rails + titanium dorsal spine)
            AddPart("OuterRoofCenter", PrimitiveType.Cube, visuals, new Vector3(0f, 1.42f, 0.65f), new Vector3(3.15f, 0.34f, 11.7f), pal.Gunmetal);
            AddPart("OuterCantLeft", PrimitiveType.Cube, visuals, new Vector3(-1.74f, 1.24f, 0.65f), new Vector3(0.84f, 0.32f, 11.75f), pal.HullArmor, new Vector3(0f, 0f, 36f));
            AddPart("OuterCantRight", PrimitiveType.Cube, visuals, new Vector3(1.74f, 1.24f, 0.65f), new Vector3(0.84f, 0.32f, 11.75f), pal.HullArmor, new Vector3(0f, 0f, -36f));
            AddPart("DorsalEnergySpine", PrimitiveType.Cube, visuals, new Vector3(0f, 1.62f, 0.70f), new Vector3(1.15f, 0.14f, 10.6f), pal.TealTrim);
            AddPart("DorsalNeonRail", PrimitiveType.Cube, visuals, new Vector3(0f, 1.71f, 0.70f), new Vector3(0.16f, 0.06f, 10.2f), pal.CyanGlow);

            // Dorsal sensor & cryo radiator fin pods
            AddPart("DorsalSensorPod", PrimitiveType.Cube, visuals, new Vector3(0f, 1.88f, -1.85f), new Vector3(1.25f, 0.32f, 1.65f), pal.Gunmetal);
            AddPart("DorsalRadiatorFinL", PrimitiveType.Cube, visuals, new Vector3(-0.78f, 1.92f, 3.15f), new Vector3(0.12f, 0.44f, 2.35f), pal.Silver, new Vector3(-8f, 0f, 14f));
            AddPart("DorsalRadiatorFinR", PrimitiveType.Cube, visuals, new Vector3(0.78f, 1.92f, 3.15f), new Vector3(0.12f, 0.44f, 2.35f), pal.Silver, new Vector3(-8f, 0f, -14f));

            // Heavy armored hull ribs + glowing cyan plasma beltline conduit (skipping airlock gap on +X)
            float[] ribZ = { -4.4f, -2.0f, 0.1f, 2.7f, 5.1f };
            for (int i = 0; i < ribZ.Length; i++)
            {
                AddHullArmorRib(visuals, ribZ[i], pal.Gunmetal, pal.Silver, i != 2 && i != 3);
            }

            AddPart("CyanBeltLeft", PrimitiveType.Cube, visuals, new Vector3(-2.22f, -0.78f, 0.65f), new Vector3(0.08f, 0.16f, 11.7f), pal.CyanGlow);
            AddPart("CyanBeltRightFront", PrimitiveType.Cube, visuals, new Vector3(2.22f, -0.78f, -2.30f), new Vector3(0.08f, 0.16f, 5.50f), pal.CyanGlow);
            AddPart("CyanBeltRightRear", PrimitiveType.Cube, visuals, new Vector3(2.22f, -0.78f, 4.55f), new Vector3(0.08f, 0.16f, 4.10f), pal.CyanGlow);

            // Sloped Space-Shuttle Armored Nose Cone (-Z = -5.1 .. -7.6)
            AddPart("NoseProwLower", PrimitiveType.Cube, visuals, new Vector3(0f, -1.24f, -5.95f), new Vector3(3.96f, 1.10f, 2.35f), pal.Gunmetal, new Vector3(14f, 0f, 0f));
            AddPart("NoseProwUpper", PrimitiveType.Cube, visuals, new Vector3(0f, 0.04f, -5.58f), new Vector3(3.42f, 1.28f, 2.35f), pal.HullArmor, new Vector3(34f, 0f, 0f));
            AddPart("NoseApexCap", PrimitiveType.Cube, visuals, new Vector3(0f, -0.72f, -6.95f), new Vector3(2.80f, 0.72f, 1.45f), pal.TealTrim, new Vector3(24f, 0f, 0f));
            AddPart("NoseChinDeflector", PrimitiveType.Cube, visuals, new Vector3(0f, -2.12f, -7.10f), new Vector3(3.65f, 0.54f, 0.96f), pal.Charcoal, new Vector3(-8f, 0f, 0f));
            AddPart("BridgeVisorGlass", PrimitiveType.Cube, visuals, new Vector3(0f, 0.24f, -6.18f), new Vector3(2.96f, 0.88f, 0.22f), pal.Glass, new Vector3(34f, 0f, 0f));
            AddPart("BridgeVisorGlowTrim", PrimitiveType.Cube, visuals, new Vector3(0f, -0.22f, -6.48f), new Vector3(3.02f, 0.08f, 0.24f), pal.CyanGlow, new Vector3(34f, 0f, 0f));
            AddPart("BridgeVisorSpine", PrimitiveType.Cube, visuals, new Vector3(0f, 0.24f, -6.28f), new Vector3(0.20f, 0.94f, 0.26f), pal.Silver, new Vector3(34f, 0f, 0f));
            AddPart("SpaceHeadlampL", PrimitiveType.Cube, visuals, new Vector3(-1.12f, -0.92f, -7.42f), new Vector3(0.68f, 0.16f, 0.18f), pal.CyanGlow, new Vector3(14f, -10f, 0f));
            AddPart("SpaceHeadlampRBroken", PrimitiveType.Cube, visuals, new Vector3(1.12f, -0.98f, -7.36f), new Vector3(0.68f, 0.16f, 0.18f), pal.Amber, new Vector3(18f, 12f, -12f));

            // Armored Space Viewport Windows (Left: 4, Right: 3 skipping doorway)
            float[] leftWinZ = { -3.2f, -0.9f, 1.4f, 3.9f };
            foreach (float wz in leftWinZ)
            {
                AddSpaceViewport(visuals, -2.18f, wz, 0.16f, 1.55f, 0.98f, pal.Gunmetal, pal.Glass, pal.CyanSoft);
            }

            float[] rightWinZ = { -3.2f, -0.9f, 4.1f };
            foreach (float wz in rightWinZ)
            {
                AddSpaceViewport(visuals, 2.18f, wz, 0.16f, 1.55f, 0.98f, pal.Gunmetal, pal.Glass, pal.CyanSoft);
            }

            // Twin Side Ion Thruster Nacelles (rear flanks) + Mag-Lev Repulsor Skids
            AddSpaceThrusterPod(visuals, -2.42f, -1.10f, 4.25f, pal, true);
            AddSpaceThrusterPod(visuals, 2.42f, -1.10f, 4.25f, pal, false);
            AddMaglevRepulsorSkid(visuals, -3.55f, pal);
            AddMaglevRepulsorSkid(visuals, 3.65f, pal);

            // Futuristic Sliding Airlock Exit Door (+X at z=+1.45)
            AddPart("AirlockFrameTop", PrimitiveType.Cube, visuals, new Vector3(2.18f, 0.96f, 1.45f), new Vector3(0.22f, 0.18f, 2.10f), pal.Gunmetal);
            AddPart("AirlockFrameLeft", PrimitiveType.Cube, visuals, new Vector3(2.18f, -0.32f, 0.45f), new Vector3(0.22f, 2.66f, 0.18f), pal.Gunmetal);
            AddPart("AirlockFrameRight", PrimitiveType.Cube, visuals, new Vector3(2.18f, -0.32f, 2.45f), new Vector3(0.22f, 2.66f, 0.18f), pal.Gunmetal);
            AddPart("AirlockSlideTrack", PrimitiveType.Cube, visuals, new Vector3(2.30f, 1.02f, 2.65f), new Vector3(0.10f, 0.12f, 3.60f), pal.Silver);
            AddPart("AirlockThresholdGlow", PrimitiveType.Cube, visuals, new Vector3(2.04f, -1.62f, 1.45f), new Vector3(0.28f, 0.08f, 1.90f), pal.Amber);
            AddPart("AirlockDropStep", PrimitiveType.Cube, visuals, new Vector3(2.44f, -1.88f, 1.45f), new Vector3(0.65f, 0.14f, 1.65f), pal.Gunmetal, new Vector3(0f, 0f, -10f));

            var openDoor = new GameObject("OpenExitDoorLeaf").transform;
            openDoor.SetParent(visuals, false);
            openDoor.localPosition = new Vector3(2.14f, -0.32f, 1.45f);
            openDoor.localRotation = Quaternion.Euler(-2f, 4f, 2f);
            AddPart("AirlockLeafHull", PrimitiveType.Cube, openDoor, Vector3.zero, new Vector3(0.14f, 2.50f, 1.68f), pal.TealTrim);
            AddPart("AirlockLeafArmor", PrimitiveType.Cube, openDoor, new Vector3(0.05f, -0.45f, 0f), new Vector3(0.06f, 0.85f, 1.56f), pal.Gunmetal);
            AddPart("AirlockLeafStripe", PrimitiveType.Cube, openDoor, new Vector3(0.06f, -0.02f, 0f), new Vector3(0.05f, 0.14f, 1.62f), pal.RedGlow);
            AddPart("AirlockLeafSlitGlass", PrimitiveType.Cube, openDoor, new Vector3(0.04f, 0.56f, 0f), new Vector3(0.08f, 0.86f, 0.72f), pal.Glass);
            AddPart("AirlockHandleBar", PrimitiveType.Cube, openDoor, new Vector3(-0.10f, -0.06f, -0.58f), new Vector3(0.07f, 0.36f, 0.09f), pal.Silver);
            jammedDoorLeaf = openDoor;

            // Torn Rear Warp-Core Fracture (+Z = +6.45)
            AddPart("FractureBulkhead", PrimitiveType.Cube, visuals, new Vector3(0f, -0.22f, 6.48f), new Vector3(3.94f, 2.95f, 0.26f), pal.Gunmetal);
            AddPart("TornWarpCoreTube1", PrimitiveType.Cylinder, visuals, new Vector3(-0.92f, 0.48f, 6.82f), new Vector3(0.24f, 0.68f, 0.24f), pal.Battery, new Vector3(84f, 12f, 0f));
            AddPart("TornWarpCoreTube2", PrimitiveType.Cylinder, visuals, new Vector3(0.88f, -0.92f, 6.90f), new Vector3(0.22f, 0.74f, 0.22f), pal.Silver, new Vector3(72f, -18f, 10f));
            AddPart("TornArmorPlate", PrimitiveType.Cube, visuals, new Vector3(1.15f, 0.75f, 6.72f), new Vector3(1.25f, 0.92f, 0.14f), pal.HullArmor, new Vector3(-16f, 24f, 14f));
        }

        private static void BuildPassengerSpaceCarriage(Transform parent, MaterialPalette pal)
        {
            var visuals = new GameObject("TrainVisuals").transform;
            visuals.SetParent(parent, false);

            AddPart("OuterUnderKeel", PrimitiveType.Cube, visuals, new Vector3(0f, -2.04f, 0f), new Vector3(4.26f, 0.56f, 13.0f), pal.Gunmetal);
            AddPart("CarBodyMain", PrimitiveType.Cube, visuals, new Vector3(0f, -0.26f, 0f), new Vector3(4.14f, 2.94f, 13.0f), pal.HullArmor);

            // Beveled space roof & dorsal cyan conduit spine
            AddPart("OuterRoofCenter", PrimitiveType.Cube, visuals, new Vector3(0f, 1.42f, 0f), new Vector3(3.15f, 0.34f, 12.8f), pal.Gunmetal);
            AddPart("OuterCantLeft", PrimitiveType.Cube, visuals, new Vector3(-1.74f, 1.24f, 0f), new Vector3(0.84f, 0.32f, 12.8f), pal.HullArmor, new Vector3(0f, 0f, 36f));
            AddPart("OuterCantRight", PrimitiveType.Cube, visuals, new Vector3(1.74f, 1.24f, 0f), new Vector3(0.84f, 0.32f, 12.8f), pal.HullArmor, new Vector3(0f, 0f, -36f));
            AddPart("DorsalEnergySpine", PrimitiveType.Cube, visuals, new Vector3(0f, 1.62f, 0f), new Vector3(1.15f, 0.14f, 11.8f), pal.TealTrim);
            AddPart("DorsalNeonRail", PrimitiveType.Cube, visuals, new Vector3(0f, 1.71f, 0f), new Vector3(0.16f, 0.06f, 11.4f), pal.CyanGlow);

            AddPart("CyanBeltLeft", PrimitiveType.Cube, visuals, new Vector3(-2.14f, -0.78f, 0f), new Vector3(0.08f, 0.16f, 12.8f), pal.CyanGlow);
            AddPart("CyanBeltRight", PrimitiveType.Cube, visuals, new Vector3(2.14f, -0.78f, 0f), new Vector3(0.08f, 0.16f, 12.8f), pal.CyanGlow);

            float[] ribZ = { -4.6f, -2.3f, 0.0f, 2.3f, 4.6f };
            foreach (float rz in ribZ)
            {
                AddHullArmorRib(visuals, rz, pal.Gunmetal, pal.Silver, true);
            }

            float[] winZ = { -4.3f, -1.9f, 0.5f, 2.9f };
            foreach (float wz in winZ)
            {
                AddSpaceViewport(visuals, -2.14f, wz, 0.16f, 1.55f, 0.98f, pal.Gunmetal, pal.Glass, pal.CyanSoft);
                AddSpaceViewport(visuals, 2.14f, wz, 0.16f, 1.55f, 0.98f, pal.Gunmetal, pal.Glass, pal.CyanSoft);
            }

            // Auxiliary side thruster nacelles + Mag-lev repulsor skids
            AddSpaceThrusterPod(visuals, -2.38f, -1.10f, 3.85f, pal, false);
            AddSpaceThrusterPod(visuals, 2.38f, -1.10f, 3.85f, pal, false);
            AddMaglevRepulsorSkid(visuals, -3.9f, pal);
            AddMaglevRepulsorSkid(visuals, 3.9f, pal);

            // Real Penyambung.fbx connector + exposed torn warp rods at the snapped front break (-Z = -6.5)
            GameObject penyambungAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PenyambungFbxPath);
            if (penyambungAsset != null)
            {
                var conn = PrefabUtility.InstantiatePrefab(penyambungAsset, visuals) as GameObject;
                if (conn != null)
                {
                    conn.name = "TornSpaceCoupling_Penyambung";
                    conn.transform.localPosition = new Vector3(0f, -1.35f, -6.55f);
                    conn.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    conn.transform.localScale = new Vector3(0.36f, 0.36f, 0.32f);
                    StripForeignCamerasAndListeners(conn.transform);
                    StripColliders(conn.transform);
                    foreach (Renderer r in conn.GetComponentsInChildren<Renderer>(true))
                    {
                        r.sharedMaterial = pal.Gunmetal;
                    }
                }
            }

            AddPart("FrontFracturePlate", PrimitiveType.Cube, visuals, new Vector3(0f, -0.22f, -6.48f), new Vector3(3.94f, 2.95f, 0.22f), pal.Gunmetal);
            AddPart("SnappedWarpCoreA", PrimitiveType.Cylinder, visuals, new Vector3(0.95f, 0.35f, -6.92f), new Vector3(0.24f, 0.72f, 0.24f), pal.Battery, new Vector3(-76f, 12f, 0f));
            AddPart("SnappedBeamB", PrimitiveType.Cube, visuals, new Vector3(-1.05f, -1.45f, -6.95f), new Vector3(0.32f, 0.26f, 1.35f), pal.Silver, new Vector3(-16f, 12f, 0f));

            // Rear bulkhead airlock tail (+Z = +6.55)
            AddPart("RearAirlockFrame", PrimitiveType.Cube, visuals, new Vector3(0f, -0.24f, 6.53f), new Vector3(1.55f, 2.65f, 0.16f), pal.Gunmetal);
            AddPart("RearAirlockDoor", PrimitiveType.Cube, visuals, new Vector3(0f, -0.24f, 6.56f), new Vector3(1.18f, 2.35f, 0.14f), pal.TealTrim);
            AddPart("RearThrusterNozzleL", PrimitiveType.Cylinder, visuals, new Vector3(-1.35f, -1.05f, 6.62f), new Vector3(0.55f, 0.24f, 0.55f), pal.Gunmetal, new Vector3(90f, 0f, 0f));
            AddPart("RearThrusterGlowL", PrimitiveType.Cylinder, visuals, new Vector3(-1.35f, -1.05f, 6.82f), new Vector3(0.38f, 0.06f, 0.38f), pal.CyanSoft, new Vector3(90f, 0f, 0f));
            AddPart("RearThrusterNozzleR", PrimitiveType.Cylinder, visuals, new Vector3(1.35f, -1.05f, 6.62f), new Vector3(0.55f, 0.24f, 0.55f), pal.Gunmetal, new Vector3(90f, 0f, 0f));
            AddPart("RearThrusterGlowR", PrimitiveType.Cylinder, visuals, new Vector3(1.35f, -1.05f, 6.82f), new Vector3(0.38f, 0.06f, 0.38f), pal.CyanSoft, new Vector3(90f, 0f, 0f));
        }

        private static void AddHullArmorRib(Transform parent, float localZ, Material ribMat, Material accentMat, bool includeRightWall)
        {
            AddPart($"RibLeft_{localZ:F1}", PrimitiveType.Cube, parent, new Vector3(-2.16f, -0.22f, localZ), new Vector3(0.14f, 2.90f, 0.26f), ribMat);
            if (includeRightWall)
            {
                AddPart($"RibRight_{localZ:F1}", PrimitiveType.Cube, parent, new Vector3(2.16f, -0.22f, localZ), new Vector3(0.14f, 2.90f, 0.26f), ribMat);
            }
            AddPart($"RibRoof_{localZ:F1}", PrimitiveType.Cube, parent, new Vector3(0f, 1.58f, localZ), new Vector3(3.45f, 0.14f, 0.28f), accentMat);
        }

        private static void AddSpaceViewport(Transform parent, float sideX, float posZ, float posY, float widthZ, float heightY, Material frameMat, Material glassMat, Material accentMat)
        {
            float dir = sideX >= 0f ? 1f : -1f;
            AddPart($"WinFrame_{sideX:F0}_{posZ:F1}", PrimitiveType.Cube, parent, new Vector3(sideX, posY, posZ), new Vector3(0.12f, heightY + 0.18f, widthZ + 0.20f), frameMat);
            AddPart($"WinGlass_{sideX:F0}_{posZ:F1}", PrimitiveType.Cube, parent, new Vector3(sideX + dir * 0.02f, posY, posZ), new Vector3(0.08f, heightY, widthZ), glassMat);
            AddPart($"WinAccent_{sideX:F0}_{posZ:F1}", PrimitiveType.Cube, parent, new Vector3(sideX + dir * 0.04f, posY - heightY * 0.56f, posZ), new Vector3(0.06f, 0.05f, widthZ * 0.72f), accentMat);
        }

        private static void AddSpaceThrusterPod(Transform parent, float sideX, float posY, float posZ, MaterialPalette pal, bool damagedRed)
        {
            float dir = sideX >= 0f ? 1f : -1f;
            var pod = new GameObject($"ThrusterPod_{(sideX < 0 ? "L" : "R")}_{posZ:F0}").transform;
            pod.SetParent(parent, false);
            pod.localPosition = new Vector3(sideX, posY, posZ);

            // Winglet pylon attaching thruster nacelle to main hull
            AddPart("WingletPylon", PrimitiveType.Cube, pod, new Vector3(-dir * 0.28f, 0.12f, 0f), new Vector3(0.75f, 0.20f, 2.15f), pal.TealTrim, new Vector3(0f, 0f, -dir * 16f));
            AddPart("WingletTipFin", PrimitiveType.Cube, pod, new Vector3(dir * 0.48f, 0.35f, 0.45f), new Vector3(0.10f, 0.62f, 1.35f), pal.Silver, new Vector3(-14f, 0f, dir * 24f));
            AddPart("NacelleCowl", PrimitiveType.Cylinder, pod, new Vector3(dir * 0.22f, 0f, 0f), new Vector3(0.74f, 1.55f, 0.74f), pal.Gunmetal, new Vector3(90f, 0f, 0f));
            AddPart("NacelleIntakeRing", PrimitiveType.Cylinder, pod, new Vector3(dir * 0.22f, 0f, -1.45f), new Vector3(0.60f, 0.10f, 0.60f), pal.CyanGlow, new Vector3(90f, 0f, 0f));
            AddPart("NacelleNozzle", PrimitiveType.Cylinder, pod, new Vector3(dir * 0.22f, 0f, 1.52f), new Vector3(0.56f, 0.18f, 0.56f), pal.Silver, new Vector3(90f, 0f, 0f));
            AddPart("NacelleCoreGlow", PrimitiveType.Cylinder, pod, new Vector3(dir * 0.22f, 0f, 1.66f), new Vector3(0.42f, 0.06f, 0.42f), damagedRed ? pal.RedGlow : pal.CyanGlow, new Vector3(90f, 0f, 0f));
        }

        private static void AddMaglevRepulsorSkid(Transform parent, float localZ, MaterialPalette pal)
        {
            var skid = new GameObject($"MaglevSkid_{localZ:F1}").transform;
            skid.SetParent(parent, false);
            skid.localPosition = new Vector3(0f, -2.44f, localZ);
            AddPart("SkidChassis", PrimitiveType.Cube, skid, Vector3.zero, new Vector3(3.25f, 0.34f, 2.35f), pal.Gunmetal);
            AddPart("RepulsorPadL", PrimitiveType.Cube, skid, new Vector3(-1.42f, -0.18f, 0f), new Vector3(0.55f, 0.18f, 2.05f), pal.TealTrim);
            AddPart("RepulsorPadR", PrimitiveType.Cube, skid, new Vector3(1.42f, -0.18f, 0f), new Vector3(0.55f, 0.18f, 2.05f), pal.TealTrim);
            AddPart("RepulsorGlowL", PrimitiveType.Cube, skid, new Vector3(-1.42f, -0.26f, 0f), new Vector3(0.35f, 0.06f, 1.80f), pal.CyanSoft);
            AddPart("RepulsorGlowR", PrimitiveType.Cube, skid, new Vector3(1.42f, -0.26f, 0f), new Vector3(0.35f, 0.06f, 1.80f), pal.CyanSoft);
        }

        private static void BuildSpaceMaglevTracksAndDebris(Transform page01, MaterialPalette pal)
        {
            Transform oldProps = page01.Find("StrandedTrainProps");
            if (oldProps != null)
            {
                Object.DestroyImmediate(oldProps.gameObject);
            }

            var propsRoot = new GameObject("StrandedTrainProps").transform;
            propsRoot.SetParent(page01, false);
            propsRoot.position = new Vector3(0f, 13.273f, 0f);

            // Futuristic Mag-Lev guide pylons & dual energy rails (replacing wooden sleepers)
            for (int i = 0; i < 10; i++)
            {
                float z = -23.5f + i * 1.45f;
                float x = 0.85f - (z + 17f) * 0.14f;
                AddPart($"MagPylon1_{i}", PrimitiveType.Cube, propsRoot, new Vector3(x, 0.05f, z), new Vector3(3.60f, 0.12f, 0.36f), pal.Gunmetal, new Vector3(0f, -8f, 0f));
                if (i % 2 == 0)
                {
                    AddPart($"MagNode1_{i}", PrimitiveType.Cube, propsRoot, new Vector3(x, 0.11f, z), new Vector3(1.85f, 0.04f, 0.12f), pal.CyanSoft, new Vector3(0f, -8f, 0f));
                }
            }
            AddPart("EnergyRail1L", PrimitiveType.Cube, propsRoot, new Vector3(-0.35f, 0.13f, -16.8f), new Vector3(0.18f, 0.14f, 13.8f), pal.Silver, new Vector3(-3f, -8f, 0f));
            AddPart("EnergyRail1R", PrimitiveType.Cube, propsRoot, new Vector3(2.05f, 0.13f, -16.8f), new Vector3(0.18f, 0.14f, 13.8f), pal.Silver, new Vector3(-3f, -8f, 0f));

            for (int i = 0; i < 10; i++)
            {
                float z = -7.0f + i * 1.45f;
                float x = -1.65f - (z + 0.5f) * 0.14f;
                AddPart($"MagPylon2_{i}", PrimitiveType.Cube, propsRoot, new Vector3(x, 0.05f, z), new Vector3(3.60f, 0.12f, 0.36f), pal.Gunmetal, new Vector3(0f, -8f, 0f));
                if (i % 2 == 0)
                {
                    AddPart($"MagNode2_{i}", PrimitiveType.Cube, propsRoot, new Vector3(x, 0.11f, z), new Vector3(1.85f, 0.04f, 0.12f), pal.CyanSoft, new Vector3(0f, -8f, 0f));
                }
            }
            AddPart("EnergyRail2L", PrimitiveType.Cube, propsRoot, new Vector3(-2.75f, 0.13f, -0.3f), new Vector3(0.18f, 0.14f, 13.8f), pal.Silver, new Vector3(2f, -8f, 0f));
            AddPart("EnergyRail2R", PrimitiveType.Cube, propsRoot, new Vector3(-0.45f, 0.13f, -0.3f), new Vector3(0.18f, 0.14f, 13.8f), pal.Silver, new Vector3(2f, -8f, 0f));

            // Buckled snapped guide rails poking up at the center break
            AddPart("SnappedRailA", PrimitiveType.Cube, propsRoot, new Vector3(0.85f, 0.44f, -9.25f), new Vector3(0.18f, 0.14f, 2.2f), pal.Silver, new Vector3(-26f, -14f, 0f));
            AddPart("SnappedRailB", PrimitiveType.Cube, propsRoot, new Vector3(-0.95f, 0.38f, -7.85f), new Vector3(0.18f, 0.14f, 2.0f), pal.Silver, new Vector3(22f, 10f, 0f));

            // Cargo pod / suitcase & scattered survey pages outside the airlock toward Kimi
            AddPart("DroppedCargoPod", PrimitiveType.Cube, propsRoot, new Vector3(3.95f, 0.22f, -13.65f), new Vector3(0.68f, 0.36f, 0.48f), pal.TealTrim, new Vector3(5f, 28f, -8f));
            AddPart("CargoPodLatch", PrimitiveType.Cube, propsRoot, new Vector3(3.95f, 0.23f, -13.65f), new Vector3(0.14f, 0.38f, 0.50f), pal.Gunmetal, new Vector3(5f, 28f, -8f));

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
                AddPart($"ScatteredPage_{i}", PrimitiveType.Cube, propsRoot, paperOffsets[i], new Vector3(0.38f, 0.02f, 0.52f), pal.Cream, new Vector3(2f * (i % 3 - 1), i * 37f, 3f));
            }

            SpawnPrologSparks(propsRoot, "CenterWreckSparks", new Vector3(-0.35f, 2.70f, -8.70f), 0.38f);
        }

        private static void BuildCockpitFireAndSmoke(Transform interior, out Light fireLight)
        {
            Texture2D sparkTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SparkTexPath);
            Material fireMat = CreateOrLoadSoftParticleMat("Assets/Materials/Mat_CabinFireParticle.mat", sparkTex, new Color(1f, 0.56f, 0.16f, 0.9f), true);
            Material smokeMat = CreateOrLoadSoftParticleMat("Assets/Materials/Mat_CabinSmokeParticle.mat", sparkTex, new Color(0.24f, 0.23f, 0.25f, 0.55f), false);

            Vector3[] flameSpots =
            {
                new Vector3(-0.46f, -0.74f, -3.22f),
                new Vector3(0.34f, -0.68f, -3.40f)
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
                main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.48f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(1.0f, 0.78f, 0.24f, 0.92f),
                    new Color(1.0f, 0.28f, 0.06f, 0.75f));
                main.maxParticles = 40;
                var em = ps.emission;
                em.rateOverTime = 24f;
                var sh = ps.shape;
                sh.shapeType = ParticleSystemShapeType.Cone;
                sh.angle = 22f;
                sh.radius = 0.16f;
                sh.rotation = new Vector3(-90f, 0f, 0f);
                var sol = ps.sizeOverLifetime;
                sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.35f, 1.1f), new Keyframe(1f, 0f)));
                flameGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = fireMat;
            }

            var smokeGo = new GameObject("CockpitFireSmoke");
            smokeGo.transform.SetParent(interior, false);
            smokeGo.transform.localPosition = new Vector3(-0.10f, -0.56f, -3.22f);
            var sps = smokeGo.AddComponent<ParticleSystem>();
            var smain = sps.main;
            smain.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.8f);
            smain.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.85f);
            smain.startSize = new ParticleSystem.MinMaxCurve(0.50f, 1.15f);
            smain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.28f, 0.26f, 0.28f, 0.45f),
                new Color(0.14f, 0.14f, 0.16f, 0.28f));
            smain.maxParticles = 50;
            var sem = sps.emission;
            sem.rateOverTime = 14f;
            var ssh = sps.shape;
            ssh.shapeType = ParticleSystemShapeType.Cone;
            ssh.angle = 30f;
            ssh.radius = 0.32f;
            ssh.rotation = new Vector3(-90f, 0f, 0f);
            smokeGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = smokeMat;

            var fireLightGo = new GameObject("CockpitFireLight");
            fireLightGo.transform.SetParent(interior, false);
            fireLightGo.transform.localPosition = new Vector3(-0.12f, -0.40f, -2.95f);
            fireLight = fireLightGo.AddComponent<Light>();
            fireLight.type = LightType.Point;
            fireLight.color = new Color(1.0f, 0.50f, 0.14f, 1f);
            fireLight.intensity = 3.8f;
            fireLight.range = 7.0f;
        }

        private static void SpawnPrologSparks(Transform parent, string name, Vector3 localPos, float scale)
        {
            var sparksPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SparksPrefabPath);
            if (sparksPrefab == null) return;
            var sparkGo = PrefabUtility.InstantiatePrefab(sparksPrefab, parent) as GameObject;
            if (sparkGo == null) return;
            sparkGo.name = name;
            sparkGo.transform.localPosition = localPos;
            sparkGo.transform.localScale = Vector3.one * scale;
        }

        private static void AddPrologPosterQuad(Transform parent, string name, string texPath, Vector3 localPos, Vector3 localEuler, Vector2 size)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null) return;

            string matPath = $"Assets/Materials/Mat_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (lit != null && mat.shader != lit)
            {
                mat.shader = lit;
            }
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = localPos;
            quad.transform.localRotation = Quaternion.Euler(localEuler);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void StripForeignCamerasAndListeners(Transform root)
        {
            if (root == null) return;
            var toDestroy = new List<GameObject>();
            foreach (Camera cam in root.GetComponentsInChildren<Camera>(true))
            {
                if (cam != null) toDestroy.Add(cam.gameObject);
            }
            foreach (GameObject go in toDestroy)
            {
                if (go != null) Object.DestroyImmediate(go);
            }

            foreach (AudioListener listener in root.GetComponentsInChildren<AudioListener>(true))
            {
                if (listener != null) Object.DestroyImmediate(listener);
            }

            foreach (DecalProjector decal in root.GetComponentsInChildren<DecalProjector>(true))
            {
                if (decal != null) Object.DestroyImmediate(decal);
            }

            // Destroy unconfigured default Blender Point lights imported from FBX
            var lightObjects = new List<GameObject>();
            foreach (Light l in root.GetComponentsInChildren<Light>(true))
            {
                if (l != null && (l.gameObject.name == "Light" || l.gameObject.name == "Point" || l.gameObject.name == "Spot"))
                {
                    lightObjects.Add(l.gameObject);
                }
            }
            foreach (GameObject go in lightObjects)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
        }

        private static void StripColliders(Transform root)
        {
            foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
            {
                if (c != null) Object.DestroyImmediate(c);
            }
        }

        private static void RestoreEditCameraState()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            var brain = cam.GetComponent<CinemachineBrain>();
            if (brain != null)
            {
                brain.enabled = false;
            }

            var urp = cam.GetComponent<UniversalAdditionalCameraData>();
            if (urp != null)
            {
                urp.SetRenderer(0);
                urp.renderPostProcessing = false;
            }

            var fc = cam.GetComponent<FollowCameraController>();
            if (fc != null)
            {
                fc.enabled = true;
                fc.SnapToTarget();
            }
            cam.transform.rotation = Quaternion.Euler(13.20f, 274.81f, 1.10f);
            cam.fieldOfView = 19.7f;
            cam.enabled = true;
        }

        private static AnimatorController BuildOrLoadIntroAnimatorController()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Animations"))
            {
                AssetDatabase.CreateFolder("Assets", "Animations");
            }

            if (System.IO.File.Exists(IntroKimiControllerPath))
            {
                AssetDatabase.DeleteAsset(IntroKimiControllerPath);
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(IntroKimiControllerPath);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            void AddClipState(string stateName, string clipName, bool isDefault = false)
            {
                AnimationClip clip = LoadUalClip(clipName);
                AnimatorState st = sm.AddState(stateName);
                st.motion = clip;
                if (isDefault) sm.defaultState = st;
            }

            AddClipState("Idle", "Armature|Idle_Loop", true);
            AddClipState("Walk", "Armature|Walk_Loop");
            AddClipState("KneelFloor", "Armature|Fixing_Kneeling");
            AddClipState("CollapseFall", "Armature|Death01");
            AddClipState("CrouchRecover", "Armature|Crouch_Idle_Loop");
            AddClipState("PushDoor", "Armature|Push_Loop");
            AddClipState("HitFlinch", "Armature|Hit_Head");

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static AnimationClip LoadUalClip(string clipName)
        {
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(Ual1FbxPath))
            {
                if (obj is AnimationClip clip && clip.name == clipName)
                {
                    return clip;
                }
            }

            Debug.LogWarning($"UAL1 clip '{clipName}' not found at {Ual1FbxPath}");
            return null;
        }

        private static void BuildCinemachineAndVolumeRig(
            out CinemachineBrain brain,
            out CinemachineCamera vcamBlackout,
            out CinemachineBasicMultiChannelPerlin blackoutNoise,
            out CinemachineCamera vcamCabin3rd,
            out CinemachineBasicMultiChannelPerlin cabin3rdNoise,
            out CinemachineCamera vcamFppAction,
            out CinemachineBasicMultiChannelPerlin fppActionNoise,
            out CinemachineCamera vcamOutsideCollapse,
            out CinemachineBasicMultiChannelPerlin collapseNoise,
            out CinemachineCamera vcamLookPullback,
            out CinemachineBasicMultiChannelPerlin lookPullbackNoise,
            out Volume cutsceneVolume,
            out int prologRendererIndex)
        {
            Camera cam = Camera.main;
            brain = cam != null ? (cam.GetComponent<CinemachineBrain>() ?? cam.gameObject.AddComponent<CinemachineBrain>()) : null;
            if (brain != null)
            {
                brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.35f);
                brain.enabled = false;
            }

            GameObject oldVcams = GameObject.Find("StrandedTrainVirtualCameras");
            if (oldVcams != null)
            {
                Object.DestroyImmediate(oldVcams);
            }

            var rigRoot = new GameObject("StrandedTrainVirtualCameras").transform;
            var mildNoise = AssetDatabase.LoadAssetAtPath<NoiseSettings>(MildNoisePath);
            var strongNoise = AssetDatabase.LoadAssetAtPath<NoiseSettings>(StrongNoisePath);
            var shakeNoise = AssetDatabase.LoadAssetAtPath<NoiseSettings>(ShakeNoisePath);

            vcamBlackout = CreateIntroVcam(rigRoot, "VCam_Intro_FppBlackout", 30, 70f, shakeNoise ?? mildNoise, 1.35f, out blackoutNoise);
            vcamCabin3rd = CreateIntroVcam(rigRoot, "VCam_Intro_Cabin3rdPerson", 10, 50f, mildNoise, 0.85f, out cabin3rdNoise);
            vcamFppAction = CreateIntroVcam(rigRoot, "VCam_Intro_FppAction", 10, 65f, shakeNoise ?? strongNoise, 1.85f, out fppActionNoise);
            vcamOutsideCollapse = CreateIntroVcam(rigRoot, "VCam_Intro_OutsideCollapse", 10, 46f, strongNoise, 1.15f, out collapseNoise);
            vcamLookPullback = CreateIntroVcam(rigRoot, "VCam_Intro_LookAroundPullback", 10, 42f, mildNoise, 0.80f, out lookPullbackNoise);

            GameObject oldVol = GameObject.Find("StrandedCutsceneVolume");
            if (oldVol != null)
            {
                Object.DestroyImmediate(oldVol);
            }

            var volGo = new GameObject("StrandedCutsceneVolume");
            cutsceneVolume = volGo.AddComponent<Volume>();
            cutsceneVolume.isGlobal = true;
            cutsceneVolume.priority = 20f;
            cutsceneVolume.weight = 0f;
            cutsceneVolume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(SpaceVolumeProfilePath);

            prologRendererIndex = ResolvePrologRendererIndex();
        }

        private static CinemachineCamera CreateIntroVcam(
            Transform parent,
            string name,
            int priority,
            float fov,
            NoiseSettings noiseProfile,
            float noiseFreq,
            out CinemachineBasicMultiChannelPerlin noise)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var vcam = go.AddComponent<CinemachineCamera>();
            vcam.Priority = new PrioritySettings { Enabled = true, Value = priority };
            var lens = vcam.Lens;
            lens.FieldOfView = fov;
            lens.NearClipPlane = 0.08f;
            lens.FarClipPlane = 1000f;
            vcam.Lens = lens;

            noise = go.AddComponent<CinemachineBasicMultiChannelPerlin>();
            noise.NoiseProfile = noiseProfile;
            noise.AmplitudeGain = 0f;
            noise.FrequencyGain = noiseFreq;
            return vcam;
        }

        private static int ResolvePrologRendererIndex()
        {
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PcRpAssetPath);
            var prologRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(PrologRendererPath);
            if (rp == null || prologRenderer == null)
            {
                return 1;
            }

            var so = new SerializedObject(rp);
            SerializedProperty listProp = so.FindProperty("m_RendererDataList");
            if (listProp != null)
            {
                for (int i = 0; i < listProp.arraySize; i++)
                {
                    if (listProp.GetArrayElementAtIndex(i).objectReferenceValue == prologRenderer)
                    {
                        return i;
                    }
                }
            }

            return 1;
        }

        private static void WireIntroController(
            Transform car1,
            Transform jammedDoor,
            Transform consoleLook,
            Light cabinLight,
            Light fireLight,
            Material accentMat,
            AnimatorController introController,
            CinemachineBrain brain,
            CinemachineCamera vcamBlackout,
            CinemachineBasicMultiChannelPerlin blackoutNoise,
            CinemachineCamera vcamCabin3rd,
            CinemachineBasicMultiChannelPerlin cabin3rdNoise,
            CinemachineCamera vcamFppAction,
            CinemachineBasicMultiChannelPerlin fppActionNoise,
            CinemachineCamera vcamOutsideCollapse,
            CinemachineBasicMultiChannelPerlin collapseNoise,
            CinemachineCamera vcamLookPullback,
            CinemachineBasicMultiChannelPerlin lookPullbackNoise,
            Volume cutsceneVolume,
            int prologRendererIndex)
        {
            GameObject gameSystems = GameObject.Find("GameSystems") ?? GameObject.Find("Player");
            if (gameSystems == null) return;

            var intro = gameSystems.GetComponent<StrandedTrainIntroController>() ?? gameSystems.AddComponent<StrandedTrainIntroController>();
            var player = Object.FindFirstObjectByType<PlayerController>();
            Camera cam = Camera.main;

            var so = new SerializedObject(intro);
            so.FindProperty("player").objectReferenceValue = player;
            if (player != null)
            {
                so.FindProperty("inputReader").objectReferenceValue = player.GetComponent<PlayerInputReader>();
                so.FindProperty("kimiAnimator").objectReferenceValue = player.GetComponentInChildren<Animator>(true);
                so.FindProperty("kimiAnimatorView").objectReferenceValue = player.GetComponentInChildren<KimiAnimatorView>(true);
            }
            so.FindProperty("introAnimatorController").objectReferenceValue = introController;
            so.FindProperty("mainCamera").objectReferenceValue = cam;
            so.FindProperty("followCamera").objectReferenceValue = cam != null ? cam.GetComponent<FollowCameraController>() : null;
            so.FindProperty("cinemachineBrain").objectReferenceValue = brain;
            so.FindProperty("vcamBlackout").objectReferenceValue = vcamBlackout;
            so.FindProperty("vcamCabin3rdPerson").objectReferenceValue = vcamCabin3rd;
            so.FindProperty("vcamFppAction").objectReferenceValue = vcamFppAction;
            so.FindProperty("vcamOutsideCollapse").objectReferenceValue = vcamOutsideCollapse;
            so.FindProperty("vcamLookAroundPullback").objectReferenceValue = vcamLookPullback;
            so.FindProperty("blackoutNoise").objectReferenceValue = blackoutNoise;
            so.FindProperty("cabin3rdNoise").objectReferenceValue = cabin3rdNoise;
            so.FindProperty("fppActionNoise").objectReferenceValue = fppActionNoise;
            so.FindProperty("collapseNoise").objectReferenceValue = collapseNoise;
            so.FindProperty("lookPullbackNoise").objectReferenceValue = lookPullbackNoise;
            so.FindProperty("cutscenePostProcessVolume").objectReferenceValue = cutsceneVolume;
            so.FindProperty("cutsceneRendererIndex").intValue = prologRendererIndex;
            so.FindProperty("gameplayRendererIndex").intValue = 0;
            so.FindProperty("carriageRoot").objectReferenceValue = car1;
            so.FindProperty("carriageCollider").objectReferenceValue = car1 != null ? car1.GetComponent<BoxCollider>() : null;
            so.FindProperty("jammedDoorLeaf").objectReferenceValue = jammedDoor;
            so.FindProperty("cockpitConsoleLookTarget").objectReferenceValue = consoleLook;
            so.FindProperty("cabinEmergencyLight").objectReferenceValue = cabinLight;
            so.FindProperty("cockpitFireLight").objectReferenceValue = fireLight;
            so.FindProperty("doorwayPlayerStart").vector3Value = new Vector3(3.15f, 13.32f, -15.20f);
            so.FindProperty("meadowPlayerStop").vector3Value = new Vector3(6.50f, 13.32f, -15.16f);
            so.FindProperty("doorJammedLocalPos").vector3Value = new Vector3(2.14f, -0.32f, 1.45f);
            so.FindProperty("doorJammedLocalEuler").vector3Value = new Vector3(-2f, 4f, 2f);
            so.FindProperty("doorOpenLocalPos").vector3Value = new Vector3(2.24f, -0.32f, 3.25f);
            so.FindProperty("doorOpenLocalEuler").vector3Value = new Vector3(4f, 14f, -4f);
            so.FindProperty("handMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(KimiCreamMatPath) ?? AssetDatabase.LoadAssetAtPath<Material>(PaperCreamMatPath);
            so.FindProperty("cuffMaterial").objectReferenceValue = accentMat;
            so.FindProperty("alarmClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(AlarmClipPath);
            so.FindProperty("sparkLoopClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(SparkLoopClipPath);
            so.FindProperty("airLeakClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(AirLeakClipPath);
            so.FindProperty("pryBumpClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(DoorBumpClipPath);
            so.FindProperty("doorOpenBurstClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(DoorOpenClipPath);
            so.FindProperty("sparkBurstClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(SparkBurstClipPath);
            so.FindProperty("powerOutageClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(PowerOutageClipPath);
            so.FindProperty("footstepClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(FootstepClipPath);
            so.FindProperty("suspenseBgmClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(SuspenseBgmClipPath);
            so.ApplyModifiedPropertiesWithoutUndo();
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
                ? new Color(0.04f, 0.07f, 0.14f, 1f)
                : new Color(color.r * 0.55f, color.g * 0.58f, color.b * 0.66f, 1f);

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_ShadowTint")) mat.SetColor("_ShadowTint", shadowTint);
            if (mat.HasProperty("_GrainStrength")) mat.SetFloat("_GrainStrength", smoothGlass ? 0f : 0.015f);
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
