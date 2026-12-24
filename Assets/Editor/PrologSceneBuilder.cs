#if UNITY_EDITOR
using System.Collections.Generic;
using LostInFolds.Cutscene;
using LostInFolds.Data;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LostInFolds.Editor
{
    /// <summary>
    /// Builds Assets/Scenes/PrologCutscene.unity on top of the migrated LostInTrain
    /// Gameplay_URP_Base scene without modifying Gameplay_URP_Base itself.
    /// </summary>
    public static class PrologSceneBuilder
    {
        private const string BaseTrainScenePath = "Assets/PrologTrain/Scenes/Gameplay_URP_Base.unity";
        private const string OutputScenePath = "Assets/Scenes/PrologCutscene.unity";
        private const string PrototypeScenePath = "Assets/Scenes/PrototypeScene.unity";
        private const string MvpScenePath = "Assets/Scenes/MvpVerticalSlice.unity";
        private const string AccessibilityPath = "Assets/Data/AccessibilitySettings.asset";
        private const string KimiFbxPath = "Assets/Art/Characters/Kimi/kimi.v2-rigged (1).fbx";
        private const string KimiAvatarPath = "Assets/Art/Characters/Kimi/KimiAvatar.asset";
        private const string Ual1FbxPath = "Assets/Art/Animation/Universal Animation Library[Standard]/Universal Animation Library[Standard]/Unity/UAL1_Standard.fbx";
        private const string PrologKimiControllerPath = "Assets/PrologTrain/Animations/PrologKimi.controller";
        private const string MatKimiCreamPath = "Assets/Materials/Mat_KimiPaper_Cream.mat";
        private const string MatKimiTanPath = "Assets/Materials/Mat_KimiPaper_Tan.mat";
        private const string MatKimiSlatePath = "Assets/Materials/Mat_KimiPaper_Slate.mat";
        private const string MatKimiHeadPath = "Assets/Materials/Mat_KimiPaper_Head.mat";
        private const string SparksPrefabPath = "Assets/PrologTrain/UnityTechnologies/ParticlePack/EffectExamples/Misc Effects/Prefabs/ElectricalSparks.prefab";
        private const string PaperCreamMatPath = "Assets/Materials/Mat_PaperCream.mat";

        private const string TrackAudioPath = "Assets/PrologTrain/_Project/Audio/Ambience/TrainTrackLoopClip.wav";
        private const string AirLeakAudioPath = "Assets/PrologTrain/_Project/Audio/Ambience/AirLeakLoopClip.wav";
        private const string BgmAudioPath = "Assets/PrologTrain/_Project/Audio/Music/Look Out - Myuu.ogg";
        private const string FootstepAudioPath = "Assets/PrologTrain/_Project/Audio/SFX/MetalFootstepClip3.wav";
        private const string DoorOpenAudioPath = "Assets/PrologTrain/_Project/Audio/SFX/DoorSlideOpenClip.wav";
        private const string AlarmAudioPath = "Assets/PrologTrain/_Project/Audio/OpenGameArtCC0/oga_incident_alarm.ogg";
        private const string PowerOutageAudioPath = "Assets/PrologTrain/_Project/Audio/SFX/sfxmint-power-outage-07.mp3";
        private const string SparkAudioPath = "Assets/PrologTrain/_Project/Audio/SFX/sfxmint-fire-electric-spark-36.mp3";
        private const string SparkLoopAudioPath = "Assets/PrologTrain/_Project/Audio/SFX/SparkArcLoopClip.wav";
        private const string WarpAudioPath = "Assets/PrologTrain/_Project/Audio/SFX/warp engine engage_0.wav";
        private const string LeverGrabAudioPath = "Assets/PrologTrain/_Project/Audio/SFX/DoorSlideCloseClip.wav";
        private const string LeverLockAudioPath = "Assets/PrologTrain/_Project/Audio/SFX/DoorLockSealClip.wav";

        private const string SilverMatPath = "Assets/PrologTrain/Material & Texture/Material/Silver.mat";
        private const string RedMatPath = "Assets/PrologTrain/Material & Texture/Material/Red.mat";
        private const string DarkMatPath = "Assets/PrologTrain/Material & Texture/Material.004.mat";
        private const string HandMatFolder = "Assets/PrologTrain/Materials";
        private const string PrologRendererPath = "Assets/PrologTrain/Settings/Prolog_Renderer.asset";
        private const string PcRendererPath = "Assets/Settings/PC_Renderer.asset";
        private const string PcRpAssetPath = "Assets/Settings/PC_RPAsset.asset";
        private const string MobileRpAssetPath = "Assets/Settings/Mobile_RPAsset.asset";
        private const string ComicMatPath = "Assets/PrologTrain/_Project/Materials/M_ComicPostProcess.mat";
        private const string ToonShaderName = "ATrain/Stylized Toon URP";
        private const string MildNoisePath = "Packages/com.unity.cinemachine/Presets/Noise/Handheld_normal_mild.asset";
        private const string StrongNoisePath = "Packages/com.unity.cinemachine/Presets/Noise/Handheld_normal_strong.asset";
        private const string ShakeNoisePath = "Packages/com.unity.cinemachine/Presets/Noise/6D Shake.asset";

        [MenuItem("Lost in Folds/Build Prolog Cutscene")]
        public static void BuildPrologCutscene()
        {
            if (!System.IO.File.Exists(BaseTrainScenePath))
            {
                Debug.LogError("Missing base train scene at " + BaseTrainScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(BaseTrainScenePath, OpenSceneMode.Single);

            Camera existingCam = Camera.main;
            if (existingCam != null)
            {
                Object.DestroyImmediate(existingCam.gameObject);
            }

            // 1. Hybrid Multi-POV Cutscene Camera + CinemachineBrain (URP Post-Processing enabled)
            var camGo = new GameObject("PrologMainCamera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(62.5f, -1.54f, 61.70f);
            camGo.transform.rotation = Quaternion.Euler(1.5f, 89.5f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 1000f;
            camGo.AddComponent<AudioListener>();

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            int prologRendererIndex = EnsurePrologRendererAndPipelineAssets();
            if (prologRendererIndex >= 0)
            {
                urpCam.SetRenderer(prologRendererIndex);
            }

            var brain = camGo.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.65f);

            // 1.5. Build 5 Cinemachine Virtual Cameras for the FPP sequence
            var vcamEntries = BuildVirtualCameras();

            // 2. Disable all pre-existing Breach_Car* crack decals & sparks so the train starts pristine
            DisablePreExistingBreaches();

            Transform cockpitDoor = GameObject.Find("TrainRoot_3 (Model_2_New)/Penyambung 1 - 2/Door")?.transform;

            // 2.5. Collect interior lights for power-outage & alarm flicker
            var interiorLightList = new List<Light>(Object.FindObjectsByType<Light>(FindObjectsSortMode.None));

            // 3. Cockpit Spark Emitters & Paper Shard Burst
            var cockpitSparks = SpawnSparks("CockpitSparks", new[]
            {
                new Vector3(77.95f, -1.85f, 61.45f),
                new Vector3(78.05f, -1.85f, 62.05f)
            }, 0.45f);

            var paperShards = BuildPaperShardBurst();

            // 4. Emergency Brake Lever + 3D Full-Character Kimi (PrototypeScene materials + Humanoid Animator + IK)
            BuildBrakeLever(out Transform leverPivot, out Transform gripTarget);
            var braceGo = new GameObject("LeftConsoleBraceTarget");
            braceGo.transform.position = new Vector3(77.44f, -1.965f, 61.12f);
            Transform kimiRoot = BuildPrologKimiRig(out PrologKimiAnimatorDriver kimiDriver);
            Volume globalVolume = Object.FindFirstObjectByType<Volume>();

            // 7. EventSystem
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var esGo = new GameObject("EventSystem");
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<InputSystemUIInputModule>();
            }

            // 8. Minimalist Film Subtitle UI (No dark bar, no progress bar — Warm Cream text with soft black outline & shadow)
            Font uiFont = ResolveFont();
            var canvasGo = new GameObject("PrologCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            var subtitleText = CreateText(
                canvasGo.transform,
                "SubtitleText",
                uiFont,
                34,
                TextAnchor.MiddleCenter,
                new Color(0.957f, 0.922f, 0.867f, 1f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 72f),
                new Vector2(1500f, 100f));
            var subOutline = subtitleText.gameObject.AddComponent<Outline>();
            subOutline.effectColor = new Color(0.05f, 0.06f, 0.09f, 0.92f);
            subOutline.effectDistance = new Vector2(2f, -2f);
            var subShadow = subtitleText.gameObject.AddComponent<Shadow>();
            subShadow.effectColor = new Color(0f, 0f, 0f, 0.78f);
            subShadow.effectDistance = new Vector2(2f, -3f);
            var subtitleGroup = subtitleText.gameObject.AddComponent<CanvasGroup>();

            var fadeOverlay = CreateFadeOverlay(canvasGo.transform);

            var epilogueText = CreateText(
                canvasGo.transform,
                "EpilogueText",
                uiFont,
                56,
                TextAnchor.MiddleCenter,
                new Color(0.957f, 0.922f, 0.867f, 0f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(1400f, 160f));
            epilogueText.text = "L O S T   I N   F O L D S";
            epilogueText.fontStyle = FontStyle.Bold;

            // 9. Controller & Audio Sources
            var rigGo = new GameObject("PrologCutsceneRig");
            AudioSource ambienceSrc = Add2DAudioSource(rigGo);
            AudioSource musicSrc = Add2DAudioSource(rigGo);
            AudioSource sfxSrc = Add2DAudioSource(rigGo);
            AudioSource loopFxSrc = Add2DAudioSource(rigGo);

            var controller = rigGo.AddComponent<PrologCutsceneController>();
            var so = new SerializedObject(controller);
            so.FindProperty("nextSceneName").stringValue = "PrototypeScene";
            so.FindProperty("totalDuration").floatValue = 28.2f;
            so.FindProperty("accessibilitySettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AccessibilitySettings>(AccessibilityPath);
            so.FindProperty("cinemachineBrain").objectReferenceValue = brain;
            so.FindProperty("targetCamera").objectReferenceValue = cam;
            so.FindProperty("cockpitDoor").objectReferenceValue = cockpitDoor;
            so.FindProperty("kimiRoot").objectReferenceValue = kimiRoot;
            so.FindProperty("kimiAnimator").objectReferenceValue = kimiDriver;
            WriteShotEntries(so.FindProperty("shots"), vcamEntries);

            SetObjectArray(so.FindProperty("cockpitLights"), interiorLightList);
            SetObjectArray(so.FindProperty("cockpitSparks"), cockpitSparks);
            SetObjectArray(so.FindProperty("paperShardSystems"), paperShards);
            so.FindProperty("postProcessVolume").objectReferenceValue = globalVolume;

            so.FindProperty("ambienceSource").objectReferenceValue = ambienceSrc;
            so.FindProperty("musicSource").objectReferenceValue = musicSrc;
            so.FindProperty("sfxSource").objectReferenceValue = sfxSrc;
            so.FindProperty("loopFxSource").objectReferenceValue = loopFxSrc;

            so.FindProperty("trackLoopClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(TrackAudioPath);
            so.FindProperty("bgmClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(BgmAudioPath);
            so.FindProperty("footstepClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(FootstepAudioPath);
            so.FindProperty("doorOpenClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(DoorOpenAudioPath);
            so.FindProperty("alarmClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(AlarmAudioPath);
            so.FindProperty("powerOutageClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(PowerOutageAudioPath);
            so.FindProperty("sparkClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(SparkAudioPath);
            so.FindProperty("sparkLoopClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(SparkLoopAudioPath);
            so.FindProperty("airLeakClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(AirLeakAudioPath);
            so.FindProperty("warpSurgeClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(WarpAudioPath);
            so.FindProperty("leverGrabClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(LeverGrabAudioPath);
            so.FindProperty("leverLockClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(LeverLockAudioPath);

            so.FindProperty("brakeLeverPivot").objectReferenceValue = leverPivot;
            so.FindProperty("leverGripTarget").objectReferenceValue = gripTarget;
            so.FindProperty("leftBraceTarget").objectReferenceValue = braceGo.transform;
            so.FindProperty("leverForwardAngle").floatValue = -14f;
            so.FindProperty("leverPulledAngle").floatValue = 42f;

            so.FindProperty("subtitleText").objectReferenceValue = subtitleText;
            so.FindProperty("subtitleCanvasGroup").objectReferenceValue = subtitleGroup;
            so.FindProperty("fadeOverlay").objectReferenceValue = fadeOverlay;
            so.FindProperty("epilogueText").objectReferenceValue = epilogueText;
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureFolder("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, OutputScenePath);
            EnsureBuildSettingsScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Built Lost in Folds Cinemachine FPP Prolog Cutscene at " + OutputScenePath);
        }

        private static List<PrologCutsceneController.CinemachineShotEntry> BuildVirtualCameras()
        {
            var root = new GameObject("PrologVirtualCameras").transform;
            var mildNoise = AssetDatabase.LoadAssetAtPath<NoiseSettings>(MildNoisePath);
            var strongNoise = AssetDatabase.LoadAssetAtPath<NoiseSettings>(StrongNoisePath);
            var shakeNoise = AssetDatabase.LoadAssetAtPath<NoiseSettings>(ShakeNoisePath);

            return new List<PrologCutsceneController.CinemachineShotEntry>
            {
                // Shot 1: FPP Calm Corridor Walk
                CreateVCamFpp(
                    root, "VCam_01_FPP_Walk", 0.0f, 3.2f,
                    new Vector3(0f, 1.32f, 0f), new Vector3(1f, 89f, 0f), new Vector3(2f, 91f, 0f),
                    62f, 64f, mildNoise, 0.14f, 0.85f, 0.55f, true, 0f, 20),
                // Shot 2: 3rd-Person Stationary Pan tracking Kimi walking down corridor
                CreateVCamStationaryLook(
                    root, "VCam_02_OTS_Walk", 3.2f, 6.0f, false,
                    new Vector3(63.65f, -1.42f, 62.18f), new Vector3(63.75f, -1.42f, 62.16f), new Vector3(0.4f, 1.12f, 0f),
                    58f, 54f, mildNoise, 0.16f, 0.85f, 0.55f, true, 0f, 5),
                // Shot 3: 3rd-Person Stationary Low-Angle Pan tracking Kimi's sprinting legs through Door
                CreateVCamStationaryLook(
                    root, "VCam_03_Legs_Sprint", 6.0f, 8.5f, false,
                    new Vector3(66.75f, -2.52f, 61.16f), new Vector3(66.85f, -2.52f, 61.18f), new Vector3(0.35f, 0.34f, 0f),
                    62f, 50f, strongNoise, 0.45f, 1.65f, 0.27f, true, 0f, 5),
                // Shot 4: FPP Dash through opening Door into Cockpit
                CreateVCamFpp(
                    root, "VCam_04_FPP_DashDoor", 8.5f, 10.8f,
                    new Vector3(0.05f, 1.30f, 0f), new Vector3(4f, 92f, 0f), new Vector3(6f, 95f, 0f),
                    65f, 73f, strongNoise, 0.72f, 1.95f, 0.27f, true, 0f, 5),
                // Shot 5: 3rd-Person Front-Quarter Cockpit Arrival & Console Sparks
                CreateVCamFixed(
                    root, "VCam_05_Cockpit_Arrive", 10.8f, 13.0f, false,
                    new Vector3(78.20f, -1.20f, 60.45f), new Vector3(78.08f, -1.22f, 60.52f),
                    new Vector3(12f, -64f, 0f), new Vector3(14f, -60f, 0f),
                    56f, 54f, strongNoise, 0.35f, 1.35f, 0f, true, 0f, 5),
                // Shot 6: FPP Glance locking eyes onto EmergencyBrakeLever
                CreateVCamFpp(
                    root, "VCam_06_FPP_LookLever", 13.0f, 15.0f,
                    new Vector3(0.04f, 1.30f, -0.02f), new Vector3(22f, 98f, 0f), new Vector3(36f, 107f, 0f),
                    58f, 52f, mildNoise, 0.28f, 1.25f, 0f, true, 0f, 5),
                // Shot 7: 3rd-Person Full-Character Right-Side Shot grabbing & pulling Lever
                CreateVCamFixed(
                    root, "VCam_07_FullBody_Pull", 15.0f, 18.4f, false,
                    new Vector3(75.65f, -1.42f, 59.82f), new Vector3(75.80f, -1.46f, 59.88f),
                    new Vector3(13f, 54f, 0f), new Vector3(14f, 52f, 0f),
                    54f, 50f, strongNoise, 0.45f, 1.5f, 0f, true, 0f, 5),
                // Shot 8: 3rd-Person Close-Up of Kimi's Hand holding & locking the Lever
                CreateVCamFixed(
                    root, "VCam_08_Tight_HandLock", 18.4f, 21.2f, false,
                    new Vector3(76.76f, -1.56f, 60.22f), new Vector3(76.84f, -1.58f, 60.26f),
                    new Vector3(14f, 44f, 0f), new Vector3(15f, 42f, 0f),
                    44f, 42f, strongNoise, 0.50f, 1.75f, 0f, true, 0f, 5),
                // Shot 9: 3rd-Person Kimi Jolted & Crouching Low to Brace against Console (zero plank fall)
                CreateVCamFixed(
                    root, "VCam_09_BraceImpact", 21.0f, 23.0f, false,
                    new Vector3(75.35f, -1.62f, 62.18f), new Vector3(75.48f, -1.72f, 62.08f),
                    new Vector3(8f, 124f, 4f), new Vector3(11f, 120f, 8f),
                    54f, 50f, shakeNoise, 1.25f, 2.1f, 0f, true, 0f, 5),
                // Shot 10: Pure FPP Violent Derailment Roll + Fall Toward Floor -> Smash-Cut Blackout
                CreateVCamFpp(
                    root, "VCam_10_FPP_DerailCrash", 23.0f, 28.5f,
                    new Vector3(0.04f, 0.72f, 0f), new Vector3(6f, 94f, -6f), new Vector3(24f, 118f, -42f),
                    64f, 80f, shakeNoise, 2.25f, 2.65f, 0f, true, 0f, 5)
            };
        }

        private static PrologCutsceneController.CinemachineShotEntry CreateVCamFpp(
            Transform parent,
            string name,
            float startTime,
            float endTime,
            Vector3 eyeOffset,
            Vector3 startEuler,
            Vector3 endEuler,
            float startFov,
            float endFov,
            NoiseSettings noiseProfile,
            float noiseAmp,
            float noiseFreq,
            float footstepInterval,
            bool cutOnEnter,
            float blendDuration,
            int priority)
        {
            return CreateVCamCore(
                parent, name, startTime, endTime,
                PrologCutsceneController.CameraFollowMode.FppEye, true,
                Vector3.zero, Vector3.zero, startEuler, endEuler,
                eyeOffset, Vector3.zero,
                startFov, endFov, noiseProfile, noiseAmp, noiseFreq, footstepInterval,
                cutOnEnter, blendDuration, priority);
        }

        private static PrologCutsceneController.CinemachineShotEntry CreateVCamFollow(
            Transform parent,
            string name,
            float startTime,
            float endTime,
            bool hideKimiRenderers,
            Vector3 followOffset,
            Vector3 lookAtOffset,
            float startFov,
            float endFov,
            NoiseSettings noiseProfile,
            float noiseAmp,
            float noiseFreq,
            float footstepInterval,
            bool cutOnEnter,
            float blendDuration,
            int priority)
        {
            return CreateVCamCore(
                parent, name, startTime, endTime,
                PrologCutsceneController.CameraFollowMode.FollowKimiOffset, hideKimiRenderers,
                Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero,
                followOffset, lookAtOffset,
                startFov, endFov, noiseProfile, noiseAmp, noiseFreq, footstepInterval,
                cutOnEnter, blendDuration, priority);
        }

        private static PrologCutsceneController.CinemachineShotEntry CreateVCamStationaryLook(
            Transform parent,
            string name,
            float startTime,
            float endTime,
            bool hideKimiRenderers,
            Vector3 startPos,
            Vector3 endPos,
            Vector3 lookAtOffset,
            float startFov,
            float endFov,
            NoiseSettings noiseProfile,
            float noiseAmp,
            float noiseFreq,
            float footstepInterval,
            bool cutOnEnter,
            float blendDuration,
            int priority)
        {
            return CreateVCamCore(
                parent, name, startTime, endTime,
                PrologCutsceneController.CameraFollowMode.LookAtKimiStationary, hideKimiRenderers,
                startPos, endPos, Vector3.zero, Vector3.zero,
                Vector3.zero, lookAtOffset,
                startFov, endFov, noiseProfile, noiseAmp, noiseFreq, footstepInterval,
                cutOnEnter, blendDuration, priority);
        }

        private static PrologCutsceneController.CinemachineShotEntry CreateVCamFixed(
            Transform parent,
            string name,
            float startTime,
            float endTime,
            bool hideKimiRenderers,
            Vector3 startPos,
            Vector3 endPos,
            Vector3 startEuler,
            Vector3 endEuler,
            float startFov,
            float endFov,
            NoiseSettings noiseProfile,
            float noiseAmp,
            float noiseFreq,
            float footstepInterval,
            bool cutOnEnter,
            float blendDuration,
            int priority)
        {
            return CreateVCamCore(
                parent, name, startTime, endTime,
                PrologCutsceneController.CameraFollowMode.FixedSweep, hideKimiRenderers,
                startPos, endPos, startEuler, endEuler,
                Vector3.zero, Vector3.zero,
                startFov, endFov, noiseProfile, noiseAmp, noiseFreq, footstepInterval,
                cutOnEnter, blendDuration, priority);
        }

        private static PrologCutsceneController.CinemachineShotEntry CreateVCamCore(
            Transform parent,
            string name,
            float startTime,
            float endTime,
            PrologCutsceneController.CameraFollowMode followMode,
            bool hideKimiRenderers,
            Vector3 startPos,
            Vector3 endPos,
            Vector3 startEuler,
            Vector3 endEuler,
            Vector3 followOffset,
            Vector3 lookAtOffset,
            float startFov,
            float endFov,
            NoiseSettings noiseProfile,
            float noiseAmp,
            float noiseFreq,
            float footstepInterval,
            bool cutOnEnter,
            float blendDuration,
            int priority)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = startPos;
            go.transform.rotation = Quaternion.Euler(startEuler);

            var vcam = go.AddComponent<CinemachineCamera>();
            vcam.Priority = new PrioritySettings { Enabled = true, Value = priority };
            var lens = vcam.Lens;
            lens.FieldOfView = startFov;
            lens.NearClipPlane = 0.08f;
            lens.FarClipPlane = 1000f;
            vcam.Lens = lens;

            var noise = go.AddComponent<CinemachineBasicMultiChannelPerlin>();
            noise.NoiseProfile = noiseProfile;
            noise.AmplitudeGain = 0f;
            noise.FrequencyGain = noiseFreq;

            return new PrologCutsceneController.CinemachineShotEntry
            {
                shotName = name,
                startTime = startTime,
                endTime = endTime,
                virtualCamera = vcam,
                noise = noise,
                followMode = followMode,
                hideKimiRenderers = hideKimiRenderers,
                startPosition = startPos,
                endPosition = endPos,
                startEuler = startEuler,
                endEuler = endEuler,
                followOffset = followOffset,
                lookAtOffset = lookAtOffset,
                startFov = startFov,
                endFov = endFov,
                noiseAmplitude = noiseAmp,
                footstepInterval = footstepInterval,
                cutOnEnter = cutOnEnter,
                blendDuration = blendDuration
            };
        }

        private static void WriteShotEntries(SerializedProperty arrayProp, List<PrologCutsceneController.CinemachineShotEntry> entries)
        {
            arrayProp.arraySize = entries.Count;
            for (int i = 0; i < entries.Count; i++)
            {
                SerializedProperty elem = arrayProp.GetArrayElementAtIndex(i);
                var e = entries[i];
                elem.FindPropertyRelative("shotName").stringValue = e.shotName;
                elem.FindPropertyRelative("startTime").floatValue = e.startTime;
                elem.FindPropertyRelative("endTime").floatValue = e.endTime;
                elem.FindPropertyRelative("virtualCamera").objectReferenceValue = e.virtualCamera;
                elem.FindPropertyRelative("noise").objectReferenceValue = e.noise;
                elem.FindPropertyRelative("followMode").enumValueIndex = (int)e.followMode;
                elem.FindPropertyRelative("hideKimiRenderers").boolValue = e.hideKimiRenderers;
                elem.FindPropertyRelative("startPosition").vector3Value = e.startPosition;
                elem.FindPropertyRelative("endPosition").vector3Value = e.endPosition;
                elem.FindPropertyRelative("startEuler").vector3Value = e.startEuler;
                elem.FindPropertyRelative("endEuler").vector3Value = e.endEuler;
                elem.FindPropertyRelative("followOffset").vector3Value = e.followOffset;
                elem.FindPropertyRelative("lookAtOffset").vector3Value = e.lookAtOffset;
                elem.FindPropertyRelative("startFov").floatValue = e.startFov;
                elem.FindPropertyRelative("endFov").floatValue = e.endFov;
                elem.FindPropertyRelative("noiseAmplitude").floatValue = e.noiseAmplitude;
                elem.FindPropertyRelative("footstepInterval").floatValue = e.footstepInterval;
                elem.FindPropertyRelative("cutOnEnter").boolValue = e.cutOnEnter;
                elem.FindPropertyRelative("blendDuration").floatValue = e.blendDuration;
            }
        }

        private static void DisablePreExistingBreaches()
        {
            var train = GameObject.Find("TrainRoot_3 (Model_2_New)");
            if (train == null)
            {
                return;
            }

            var toRemove = new List<GameObject>();
            foreach (Transform t in train.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Breach_Car"))
                {
                    toRemove.Add(t.gameObject);
                }
            }

            for (int i = 0; i < toRemove.Count; i++)
            {
                if (toRemove[i] != null)
                {
                    Object.DestroyImmediate(toRemove[i]);
                }
            }
        }

        private static List<ParticleSystem> SpawnSparks(string prefix, Vector3[] positions, float scale)
        {
            var list = new List<ParticleSystem>();
            var sparksPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SparksPrefabPath);
            if (sparksPrefab == null)
            {
                return list;
            }

            for (int i = 0; i < positions.Length; i++)
            {
                var sparkGo = PrefabUtility.InstantiatePrefab(sparksPrefab) as GameObject;
                if (sparkGo == null)
                {
                    continue;
                }

                sparkGo.name = $"{prefix}_{i + 1}";
                sparkGo.transform.position = positions[i];
                sparkGo.transform.localScale = Vector3.one * scale;
                foreach (var ps in sparkGo.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = ps.main;
                    main.playOnAwake = false;
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    list.Add(ps);
                }
            }

            return list;
        }

        private static List<ParticleSystem> BuildPaperShardBurst()
        {
            var list = new List<ParticleSystem>();
            var go = new GameObject("PaperShardBurst");
            go.transform.position = new Vector3(78.2f, -1.0f, 61.7f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 9.5f);
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.24f, 0.45f);
            main.startSizeZ = 0.02f;
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, 3.14f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, 3.14f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 3.14f);
            main.startColor = new Color(0.957f, 0.922f, 0.867f, 1f);
            main.maxParticles = 140;

            var emission = ps.emission;
            emission.rateOverTime = 45f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.5f, 2.2f, 3.2f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-6f, -3f);
            vel.y = new ParticleSystem.MinMaxCurve(-1.2f, 2.2f);
            vel.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-4f, 4f);
            rot.y = new ParticleSystem.MinMaxCurve(-5f, 5f);
            rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Mesh;
            psr.mesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            Material creamMat = AssetDatabase.LoadAssetAtPath<Material>(PaperCreamMatPath);
            if (creamMat == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find(ToonShaderName);
                creamMat = CreateOrLoadMat($"{HandMatFolder}/Mat_PrologPaperShard.mat", s, new Color(0.957f, 0.922f, 0.867f, 1f));
            }

            psr.sharedMaterial = creamMat;
            list.Add(ps);
            return list;
        }

        private static AudioSource Add2DAudioSource(GameObject go)
        {
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            return src;
        }

        private static void SetObjectArray<T>(SerializedProperty prop, List<T> items) where T : Object
        {
            prop.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }

        private static void BuildBrakeLever(out Transform leverPivot, out Transform gripTarget)
        {
            Material silverMat = AssetDatabase.LoadAssetAtPath<Material>(SilverMatPath);
            Material darkMat = AssetDatabase.LoadAssetAtPath<Material>(DarkMatPath);
            Shader toonShader = Shader.Find(ToonShaderName) ?? Shader.Find("Universal Render Pipeline/Lit");
            Material leverRedMat = CreateOrLoadMat($"{HandMatFolder}/Mat_PrologLeverRed.mat", toonShader, new Color(0.76f, 0.17f, 0.15f, 1f));

            var root = new GameObject("EmergencyBrakeLever");
            root.transform.position = new Vector3(77.58f, -1.984f, 60.86f);
            root.transform.rotation = Quaternion.Euler(0f, 0f, 2.5f);

            // Slim mounting plate flush inside kendali recessed tray (x=77.48..78.37, y=-1.994..-1.954)
            CreateVisualPart("BrakeBase", PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(0.13f, 0.018f, 0.095f), darkMat);
            CreateVisualPart("BrakeSlot", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.010f, 0f), new Vector3(0.105f, 0.008f, 0.026f), silverMat);

            var pivotGo = new GameObject("BrakeLeverPivot");
            pivotGo.transform.SetParent(root.transform, false);
            pivotGo.transform.localPosition = new Vector3(0f, 0.012f, 0f);
            pivotGo.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);

            CreateVisualPart("LeverHub", PrimitiveType.Cylinder, pivotGo.transform, Vector3.zero, new Vector3(0.036f, 0.028f, 0.036f), silverMat, Quaternion.Euler(90f, 0f, 0f));
            CreateVisualPart("LeverShaft", PrimitiveType.Cylinder, pivotGo.transform, new Vector3(0f, 0.105f, 0f), new Vector3(0.016f, 0.105f, 0.016f), silverMat);
            CreateVisualPart("LeverCollar", PrimitiveType.Cylinder, pivotGo.transform, new Vector3(0f, 0.185f, 0f), new Vector3(0.026f, 0.014f, 0.026f), darkMat);
            CreateVisualPart("LeverHandle", PrimitiveType.Cylinder, pivotGo.transform, new Vector3(0f, 0.21f, 0f), new Vector3(0.028f, 0.062f, 0.028f), leverRedMat, Quaternion.Euler(90f, 0f, 0f));

            var gripGo = new GameObject("LeverGripTarget");
            gripGo.transform.SetParent(pivotGo.transform, false);
            gripGo.transform.localPosition = new Vector3(0f, 0.21f, 0f);

            leverPivot = pivotGo.transform;
            gripTarget = gripGo.transform;
        }

        private static Transform BuildPrologKimiRig(out PrologKimiAnimatorDriver driver)
        {
            driver = null;
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(KimiFbxPath);
            var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(KimiAvatarPath);
            var controller = BuildOrLoadPrologKimiController();

            if (fbx == null || avatar == null || controller == null)
            {
                Debug.LogError("Missing Kimi FBX, Avatar, or PrologKimi.controller.");
                return null;
            }

            var root = new GameObject("PrologKimiVisual");
            root.transform.position = new Vector3(62.5f, -2.858f, 61.70f);
            root.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            root.transform.localScale = Vector3.one * 0.78f;

            var animator = root.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            driver = root.AddComponent<PrologKimiAnimatorDriver>();

            var model = PrefabUtility.InstantiatePrefab(fbx, root.transform) as GameObject;
            if (model != null)
            {
                model.name = "kimi.v2-rigged (1)";
                model.transform.localPosition = new Vector3(0f, 1.0236874f, 0f);
                model.transform.localRotation = new Quaternion(0.7071068f, 0f, 0f, -0.7071068f);
                model.transform.localScale = Vector3.one;
                ApplyPrototypeMaterials(model);
            }

            return root.transform;
        }

        private static void ApplyPrototypeMaterials(GameObject model)
        {
            var cream = AssetDatabase.LoadAssetAtPath<Material>(MatKimiCreamPath);
            var tan = AssetDatabase.LoadAssetAtPath<Material>(MatKimiTanPath);
            var slate = AssetDatabase.LoadAssetAtPath<Material>(MatKimiSlatePath);
            var head = AssetDatabase.LoadAssetAtPath<Material>(MatKimiHeadPath);

            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name;
                Material target = cream;
                if (n == "Plane.001")
                {
                    target = head;
                }
                else if (n == "kaki kiri telapak.001" || n == "kaki kanan telapak.001")
                {
                    target = tan;
                }
                else if (n == "pinggul.001" || n == "kiri atas kaki.001" || n == "Kiri bawah kaki.001" ||
                         n == "kanan atas kaki.001" || n == "kanan bawah kaki.001")
                {
                    target = slate;
                }

                if (target != null)
                {
                    r.sharedMaterial = target;
                }
            }
        }

        private static AnimatorController BuildOrLoadPrologKimiController()
        {
            EnsureFolder("Assets/PrologTrain/Animations");
            if (System.IO.File.Exists(PrologKimiControllerPath))
            {
                AssetDatabase.DeleteAsset(PrologKimiControllerPath);
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(PrologKimiControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var dirParam = new AnimatorControllerParameter
            {
                name = "PlayDirection",
                type = AnimatorControllerParameterType.Float,
                defaultFloat = 1f
            };
            controller.AddParameter(dirParam);
            controller.AddParameter("IsPulling", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsCrouching", AnimatorControllerParameterType.Bool);
            controller.AddParameter("ImpactHit", AnimatorControllerParameterType.Trigger);

            var layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;

            AnimationClip idleClip = LoadUalClip("Armature|Idle_Loop");
            AnimationClip walkClip = LoadUalClip("Armature|Walk_Loop");
            AnimationClip sprintClip = LoadUalClip("Armature|Sprint_Loop");
            AnimationClip interactClip = LoadUalClip("Armature|Interact");
            AnimationClip hitClip = LoadUalClip("Armature|Hit_Chest");
            AnimationClip crouchClip = LoadUalClip("Armature|Crouch_Idle_Loop");

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState locoState = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            locoState.speedParameterActive = true;
            locoState.speedParameter = "PlayDirection";
            tree.name = "Locomotion";
            tree.blendParameter = "Speed";
            tree.blendType = BlendTreeType.Simple1D;
            tree.useAutomaticThresholds = false;
            if (idleClip != null) tree.AddChild(idleClip, 0f);
            if (walkClip != null) tree.AddChild(walkClip, 0.5f);
            if (sprintClip != null) tree.AddChild(sprintClip, 1.0f);
            sm.defaultState = locoState;

            if (interactClip != null)
            {
                AnimatorState pullState = sm.AddState("PullLever");
                pullState.motion = interactClip;
                var toPull = locoState.AddTransition(pullState);
                toPull.AddCondition(AnimatorConditionMode.If, 0f, "IsPulling");
                toPull.duration = 0.14f;
                toPull.hasExitTime = false;

                var pullBack = pullState.AddTransition(locoState);
                pullBack.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsPulling");
                pullBack.hasExitTime = false;
                pullBack.duration = 0.22f;
            }

            if (hitClip != null)
            {
                AnimatorState hitState = sm.AddState("ImpactHit");
                hitState.motion = hitClip;
                var toHit = sm.AddAnyStateTransition(hitState);
                toHit.AddCondition(AnimatorConditionMode.If, 0f, "ImpactHit");
                toHit.duration = 0.08f;
                toHit.hasExitTime = false;
                toHit.canTransitionToSelf = false;

                if (crouchClip != null)
                {
                    AnimatorState crouchState = sm.AddState("CrouchBrace");
                    crouchState.motion = crouchClip;
                    var hitToCrouch = hitState.AddTransition(crouchState);
                    hitToCrouch.AddCondition(AnimatorConditionMode.If, 0f, "IsCrouching");
                    hitToCrouch.hasExitTime = true;
                    hitToCrouch.exitTime = 0.78f;
                    hitToCrouch.duration = 0.14f;
                }
            }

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

        private static GameObject CreateVisualPart(
            string name,
            PrimitiveType type,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Material mat,
            Quaternion? localRot = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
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

        private static Material CreateOrLoadMat(string path, Shader shader, Color color)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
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
                mat.SetColor("_BaseColor", color);
            }
            else if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static int EnsurePrologRendererAndPipelineAssets()
        {
            EnsureFolder("Assets/PrologTrain/Settings");
            var prologRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(PrologRendererPath);
            if (prologRenderer == null)
            {
                if (!AssetDatabase.CopyAsset(PcRendererPath, PrologRendererPath))
                {
                    Debug.LogError("Failed to copy PC_Renderer.asset to " + PrologRendererPath);
                    return -1;
                }

                AssetDatabase.ImportAsset(PrologRendererPath, ImportAssetOptions.ForceSynchronousImport);
                prologRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(PrologRendererPath);
            }

            if (prologRenderer == null)
            {
                return -1;
            }

            ConfigurePrologRendererFeatures(prologRenderer);
            int idx = RegisterRendererOnPipelineAsset(PcRpAssetPath, prologRenderer);
            RegisterRendererOnPipelineAsset(MobileRpAssetPath, prologRenderer);
            return idx;
        }

        private static void ConfigurePrologRendererFeatures(UniversalRendererData renderer)
        {
            var comicType = System.Type.GetType("ATrain.Rendering.ComicPostProcessFeature, Assembly-CSharp");
            var decalType = typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.DecalRendererFeature");
            var comicMat = AssetDatabase.LoadAssetAtPath<Material>(ComicMatPath);

            bool hasComic = false;
            bool hasDecal = false;
            var so = new SerializedObject(renderer);
            SerializedProperty featuresProp = so.FindProperty("m_RendererFeatures");

            for (int i = 0; i < renderer.rendererFeatures.Count; i++)
            {
                ScriptableRendererFeature f = renderer.rendererFeatures[i];
                if (f == null)
                {
                    continue;
                }

                if (f.GetType().Name == "ScreenSpaceAmbientOcclusion")
                {
                    var ssaoSo = new SerializedObject(f);
                    SerializedProperty settings = ssaoSo.FindProperty("m_Settings");
                    if (settings != null)
                    {
                        SetFloatIfFound(settings, "Intensity", 19.76f);
                        SetFloatIfFound(settings, "DirectLightingStrength", 0.77f);
                        SetFloatIfFound(settings, "Radius", 0.09f);
                        SetFloatIfFound(settings, "Falloff", 90.39f);
                        SetIntIfFound(settings, "Source", 0);
                        SetIntIfFound(settings, "NormalSamples", 2);
                        SetIntIfFound(settings, "Samples", 0);
                    }

                    ssaoSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(f);
                }
                else if (comicType != null && f.GetType() == comicType)
                {
                    hasComic = true;
                    WireComicFeature(f, comicMat);
                }
                else if (decalType != null && f.GetType() == decalType)
                {
                    hasDecal = true;
                }
            }

            if (!hasComic && comicType != null)
            {
                var comicFeature = ScriptableObject.CreateInstance(comicType) as ScriptableRendererFeature;
                if (comicFeature != null)
                {
                    comicFeature.name = "ComicPostProcess";
                    WireComicFeature(comicFeature, comicMat);
                    AssetDatabase.AddObjectToAsset(comicFeature, renderer);
                    int idx = featuresProp.arraySize;
                    featuresProp.InsertArrayElementAtIndex(idx);
                    featuresProp.GetArrayElementAtIndex(idx).objectReferenceValue = comicFeature;
                }
            }

            if (!hasDecal && decalType != null)
            {
                var decalFeature = ScriptableObject.CreateInstance(decalType) as ScriptableRendererFeature;
                if (decalFeature != null)
                {
                    decalFeature.name = "DecalRendererFeature";
                    AssetDatabase.AddObjectToAsset(decalFeature, renderer);
                    int idx = featuresProp.arraySize;
                    featuresProp.InsertArrayElementAtIndex(idx);
                    featuresProp.GetArrayElementAtIndex(idx).objectReferenceValue = decalFeature;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            renderer.SetDirty();
            EditorUtility.SetDirty(renderer);
            AssetDatabase.SaveAssets();
        }

        private static void WireComicFeature(ScriptableRendererFeature feature, Material comicMat)
        {
            var fSo = new SerializedObject(feature);
            SerializedProperty matProp = fSo.FindProperty("_comicMaterial");
            if (matProp != null)
            {
                matProp.objectReferenceValue = comicMat;
            }

            SerializedProperty pass0Prop = fSo.FindProperty("_sceneOutlinePassIndex");
            if (pass0Prop != null) pass0Prop.intValue = 0;
            SerializedProperty pass1Prop = fSo.FindProperty("_colorAndUiPassIndex");
            if (pass1Prop != null) pass1Prop.intValue = 1;
            SerializedProperty sceneViewProp = fSo.FindProperty("_applyToSceneView");
            if (sceneViewProp != null)
            {
                sceneViewProp.boolValue = false;
            }

            fSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(feature);
        }

        private static int RegisterRendererOnPipelineAsset(string rpPath, UniversalRendererData renderer)
        {
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(rpPath);
            if (rp == null)
            {
                return -1;
            }

            var so = new SerializedObject(rp);
            SerializedProperty listProp = so.FindProperty("m_RendererDataList");
            if (listProp == null)
            {
                return -1;
            }

            for (int i = 0; i < listProp.arraySize; i++)
            {
                if (listProp.GetArrayElementAtIndex(i).objectReferenceValue == renderer)
                {
                    return i;
                }
            }

            int newIndex = listProp.arraySize;
            listProp.InsertArrayElementAtIndex(newIndex);
            listProp.GetArrayElementAtIndex(newIndex).objectReferenceValue = renderer;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rp);
            return newIndex;
        }

        private static void SetFloatIfFound(SerializedProperty parent, string name, float value)
        {
            SerializedProperty p = parent.FindPropertyRelative(name);
            if (p != null)
            {
                p.floatValue = value;
            }
        }

        private static void SetIntIfFound(SerializedProperty parent, string name, int value)
        {
            SerializedProperty p = parent.FindPropertyRelative(name);
            if (p != null)
            {
                p.intValue = value;
            }
        }

        private static void EnsureBuildSettingsScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            AddSceneIfMissing(scenes, OutputScenePath);
            if (System.IO.File.Exists(PrototypeScenePath))
            {
                AddSceneIfMissing(scenes, PrototypeScenePath);
            }
            if (System.IO.File.Exists(MvpScenePath))
            {
                AddSceneIfMissing(scenes, MvpScenePath);
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void AddSceneIfMissing(List<EditorBuildSettingsScene> list, string path)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].path == path)
                {
                    return;
                }
            }

            list.Add(new EditorBuildSettingsScene(path, true));
        }

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                DirectoryCreateRecursive(path);
            }
        }

        private static void DirectoryCreateRecursive(string path)
        {
            string parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            string folder = System.IO.Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                DirectoryCreateRecursive(parent);
            }

            AssetDatabase.CreateFolder(parent, folder);
        }

        private static Font ResolveFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Font.CreateDynamicFontFromOSFont("Arial", 24);
            }

            return font;
        }

        private static void CreateLetterboxBar(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, height);

            var img = go.AddComponent<Image>();
            img.color = new Color(0.03f, 0.04f, 0.07f, 0.92f);
            img.raycastTarget = false;
        }

        private static Image CreateProgressBar(Transform parent)
        {
            var bgGo = new GameObject("ProgressBarBg");
            bgGo.transform.SetParent(parent, false);
            var bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0f);
            bgRt.anchorMax = new Vector2(1f, 0f);
            bgRt.pivot = new Vector2(0.5f, 0f);
            bgRt.anchoredPosition = Vector2.zero;
            bgRt.sizeDelta = new Vector2(0f, 5f);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(1f, 1f, 1f, 0.14f);
            bgImg.raycastTarget = false;

            var fillGo = new GameObject("ProgressBarFill");
            fillGo.transform.SetParent(bgGo.transform, false);
            var fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = new Color(0.48f, 0.80f, 0.94f, 0.95f);
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0f;
            fillImg.raycastTarget = false;
            return fillImg;
        }

        private static Text CreateText(
            Transform parent,
            string name,
            Font font,
            int fontSize,
            TextAnchor alignment,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateSkipButton(Transform parent, Font font)
        {
            var go = new GameObject("SkipButton");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-42f, -20f);
            rt.sizeDelta = new Vector2(220f, 48f);

            var img = go.AddComponent<Image>();
            img.color = new Color(0.14f, 0.22f, 0.31f, 0.9f);
            var btn = go.AddComponent<Button>();

            var label = CreateText(
                go.transform,
                "Label",
                font,
                20,
                TextAnchor.MiddleCenter,
                new Color(0.957f, 0.922f, 0.867f, 1f),
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero);
            label.text = "Skip [Space]";
            return btn;
        }

        private static Image CreateFadeOverlay(Transform parent)
        {
            var go = new GameObject("FadeOverlay");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = go.AddComponent<Image>();
            img.color = Color.black;
            img.raycastTarget = false;
            return img;
        }
    }
}
#endif
