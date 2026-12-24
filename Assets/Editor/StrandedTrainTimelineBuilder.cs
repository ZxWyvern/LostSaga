#if UNITY_EDITOR
using System.IO;
using LostInFolds.Cutscene;
using LostInFolds.Dungeon;
using LostInFolds.Player;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace LostInFolds.Editor
{
    /// <summary>
    /// Deterministically builds the native Unity Timeline + Cinemachine 3 3rd-person intro cutscene
    /// (Assets/Timelines/StrandedTrainIntro.playable), 7 Virtual Cameras, animation clips, and SignalAssets.
    /// </summary>
    public static class StrandedTrainTimelineBuilder
    {
        private const string TimelinesFolder = "Assets/Timelines";
        private const string SignalsFolder = "Assets/Timelines/Signals";
        private const string ClipsFolder = "Assets/Timelines/Clips";
        private const string TimelineAssetPath = "Assets/Timelines/StrandedTrainIntro.playable";

        private const string Ual1FbxPath = "Assets/Art/Animation/Universal Animation Library[Standard]/Universal Animation Library[Standard]/Unity/UAL1_Standard.fbx";
        private const string Ual2FbxPath = "Assets/Art/Animation/Universal Animation Library 2[Standard]/Universal Animation Library 2[Standard]/Unity/UAL2_Standard.fbx";
        private const string MildNoisePath = "Packages/com.unity.cinemachine/Presets/Noise/Handheld_normal_mild.asset";

        // Beats in Timeline seconds. The controller loops WaitStart..WaitEnd until the player presses the button.
        private const float BlinkStart = StrandedTrainIntroController.FppBlinkStart;
        private const float SparkTime = StrandedTrainIntroController.FppBlinkEnd;
        private const float WaitStart = StrandedTrainIntroController.WaitLoopStart;
        private const float WaitEnd = StrandedTrainIntroController.WaitLoopEnd;
        private const float JamTime = 21.25f;
        private const float Ram1Time = 23.45f;
        private const float Ram2Time = 29.40f;
        private const float BurstTime = 32.85f;
        private const float EndTime = 46.80f;
        private const float DoorFlightSeconds = 1.15f;

        private static readonly Vector3 LandingPlace = new Vector3(5.20f, 13.32f, -15.18f);
        private static readonly Vector3 DoorInspectPlace = new Vector3(6.95f, 13.32f, -16.75f);
        private static readonly Pose DoorRest = new Pose(new Vector3(8.45f, 13.62f, -18.0f), Quaternion.Euler(0f, 28f, 0f) * Quaternion.Euler(0f, 0f, 90f));

        public struct TimelineRigResult
        {
            public PlayableDirector Director;
            public Transform PlayerAnchor;
            public CinemachineCamera[] VirtualCameras;
            public ParticleSystem DoorScraps;
            public Vector3 DoorRestLocalPosition;
            public Vector3 DoorRestLocalEuler;
        }

        public static TimelineRigResult BuildIntroTimeline(
            GameObject directorGo,
            StrandedTrainIntroController introController,
            CinemachineBrain brain,
            Transform carriageRoot,
            Transform jammedDoorLeaf,
            PlayerController player,
            Vector3 meadowPlayerStop)
        {
            EnsureFolder("Assets", "Timelines");
            EnsureFolder(TimelinesFolder, "Signals");
            EnsureFolder(TimelinesFolder, "Clips");

            // Clean old VCam rig
            GameObject oldVcams = GameObject.Find("StrandedTrainVirtualCameras");
            if (oldVcams != null) Object.DestroyImmediate(oldVcams);
            var rigRoot = new GameObject("StrandedTrainVirtualCameras").transform;

            // Dedicated anchor animated by Timeline so Player never needs a nested Animator
            GameObject oldAnchor = GameObject.Find("IntroPlayerAnchor");
            if (oldAnchor != null) Object.DestroyImmediate(oldAnchor);
            var anchorGo = new GameObject("IntroPlayerAnchor");
            anchorGo.transform.SetParent(rigRoot, false);
            var anchorAnimator = anchorGo.AddComponent<Animator>();

            // Ensure jammedDoorLeaf has an Animator for smooth Timeline curve driving
            var doorAnimator = jammedDoorLeaf.GetComponent<Animator>();
            if (doorAnimator == null) doorAnimator = jammedDoorLeaf.gameObject.AddComponent<Animator>();

            var mildNoise = AssetDatabase.LoadAssetAtPath<NoiseSettings>(MildNoisePath);

            // Chest-high point the tracking cameras aim at, so Kimi never leaves the frame.
            var focus = new GameObject("KimiFocus").transform;
            focus.SetParent(anchorGo.transform, false);
            focus.localPosition = new Vector3(0f, 1.05f, 0f);

            // 1. Virtual cameras. Interior positions are local to the carriage.
            Vector3 headward = carriageRoot.TransformDirection(Vector3.forward);
            Vector3 overheadStart = carriageRoot.TransformPoint(new Vector3(0.25f, 1.05f, -1.35f));
            Vector3 overheadEnd = carriageRoot.TransformPoint(new Vector3(0.05f, 0.75f, -1.20f));
            Vector3 overheadFocus = carriageRoot.TransformPoint(new Vector3(-0.12f, -1.62f, -1.25f));
            Quaternion overheadStartRot = Quaternion.LookRotation(overheadFocus - overheadStart, Quaternion.AngleAxis(24f, Vector3.up) * headward);
            Quaternion overheadEndRot = Quaternion.LookRotation(overheadFocus - overheadEnd, Quaternion.AngleAxis(8f, Vector3.up) * headward);
            CinemachineCamera vcamOverhead = CreateVcam(rigRoot, "VCam_01_Overhead", overheadStart, overheadStartRot, 58f, mildNoise, 0.10f, 0.6f);
            var overheadAnim = vcamOverhead.gameObject.AddComponent<Animator>();

            // FPP lying on the cockpit floor looking straight up at the flickering ceiling lights while blinking awake
            Vector3 fppPos = carriageRoot.TransformPoint(new Vector3(-0.12f, -1.40f, -1.52f));
            Vector3 fppLookUp = carriageRoot.TransformPoint(new Vector3(-0.08f, 1.35f, -1.95f));
            Quaternion fppRot = Quaternion.LookRotation((fppLookUp - fppPos).normalized, -carriageRoot.TransformDirection(Vector3.forward));
            CinemachineCamera vcamFppBlink = CreateVcam(rigRoot, "VCam_01b_FppCeilingBlink", fppPos, fppRot, 66f, mildNoise, 0.18f, 0.55f);

            CinemachineCamera vcamWake = CreateVcam(rigRoot, "VCam_02_WakeUp",
                carriageRoot.TransformPoint(new Vector3(1.30f, -0.30f, 1.05f)), Quaternion.identity, 50f, mildNoise, 0.14f, 0.7f);
            Aim(vcamWake, focus, new Vector2(0.06f, 0.02f), 0.9f);

            CinemachineCamera vcamWalk = CreateVcam(rigRoot, "VCam_03_StaggerWalk",
                carriageRoot.TransformPoint(new Vector3(-1.20f, -0.35f, 2.35f)), Quaternion.identity, 48f, mildNoise, 0.16f, 0.8f);
            Aim(vcamWalk, focus, new Vector2(-0.08f, 0.02f), 0.5f);

            Vector3 doorCamPos = carriageRoot.TransformPoint(new Vector3(-1.30f, -0.45f, -0.75f));
            Vector3 doorCamFocus = carriageRoot.TransformPoint(new Vector3(1.55f, -0.72f, 1.0f));
            CinemachineCamera vcamDoor = CreateVcam(rigRoot, "VCam_04_JammedDoor", doorCamPos,
                Quaternion.LookRotation(doorCamFocus - doorCamPos, Vector3.up), 54f, mildNoise, 0.14f, 0.8f);

            Vector3 burstCamPos = new Vector3(13.2f, 14.35f, -14.1f);
            CinemachineCamera vcamBurst = CreateVcam(rigRoot, "VCam_05_DoorBurst", burstCamPos,
                Quaternion.LookRotation(new Vector3(3.6f, 14.75f, -15.9f) - burstCamPos, Vector3.up), 38f, mildNoise, 0.12f, 0.6f);

            CinemachineCamera vcamMeadow = CreateVcam(rigRoot, "VCam_06_Meadow",
                new Vector3(12.4f, 14.9f, -21.6f), Quaternion.identity, 32f, mildNoise, 0.08f, 0.5f);
            Aim(vcamMeadow, focus, new Vector2(0.05f, 0.04f), 0.8f);

            // Match exact FollowCameraController gameplay pose for zero-snap handoff
            Vector3 gameplayCamPos = meadowPlayerStop + new Vector3(34.22f, 8.51f, -2.52f);
            Quaternion gameplayCamRot = Quaternion.Euler(13.20f, 274.81f, 1.10f);
            CinemachineCamera vcamGameplay = CreateVcam(rigRoot, "VCam_07_GameplayMatch", gameplayCamPos, gameplayCamRot, 19.7f, null, 0f, 0f);

            ParticleSystem doorScraps = CreateDoorScraps(rigRoot, carriageRoot);

            // 2. Build Smooth Transform AnimationClips
            Vector3 pWake = carriageRoot.TransformPoint(new Vector3(-0.12f, -1.62f, -1.70f));
            Vector3 lookConsole = carriageRoot.TransformPoint(new Vector3(-0.35f, -1.62f, -3.50f)) - pWake;
            lookConsole.y = 0f;
            float yawWake = Quaternion.LookRotation(lookConsole.normalized, Vector3.up).eulerAngles.y;
            anchorGo.transform.SetPositionAndRotation(pWake, Quaternion.Euler(0f, yawWake, 0f));

            AnimationClip playerPathClip = BuildPlayerPathClip(carriageRoot, meadowPlayerStop);
            AnimationClip doorSlideClip = BuildDoorClip(carriageRoot);
            AnimationClip overheadDollyClip = BuildVcamDollyClip(overheadStart, overheadStartRot, overheadEnd, overheadEndRot, BlinkStart);

            // 3. Create / Replace TimelineAsset
            if (File.Exists(TimelineAssetPath)) AssetDatabase.DeleteAsset(TimelineAssetPath);
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            AssetDatabase.CreateAsset(timeline, TimelineAssetPath);

            var director = directorGo.GetComponent<PlayableDirector>();
            if (director == null) director = directorGo.AddComponent<PlayableDirector>();
            director.playOnAwake = false;
            director.extrapolationMode = DirectorWrapMode.Hold;
            director.playableAsset = timeline;

            // --- Track 1: Cinemachine shots ---
            var cmTrack = timeline.CreateTrack<CinemachineTrack>(null, "Cinemachine Camera");
            director.SetGenericBinding(cmTrack, brain);

            AddShot(cmTrack, director, vcamOverhead, "01 Overhead (Unconscious)", 0.00, BlinkStart, 0.0, 0.0);
            AddShot(cmTrack, director, vcamFppBlink, "01b FPP Ceiling Blink", BlinkStart, SparkTime - BlinkStart, 0.0, 0.0);
            AddShot(cmTrack, director, vcamWake, "02 Wake Up", SparkTime, 13.50 - SparkTime, 0.0, 0.0);
            AddShot(cmTrack, director, vcamWalk, "03 Stagger Walk", 13.50, 4.30, 0.0, 1.0);
            AddShot(cmTrack, director, vcamDoor, "04 Button, Jam, 3x Ram", 16.80, BurstTime - 16.80, 1.0, 0.0);
            AddShot(cmTrack, director, vcamBurst, "05 Door Burst", BurstTime, 3.45, 0.0, 0.0);
            AddShot(cmTrack, director, vcamMeadow, "06 Meadow (Forward Collapse, Inspect Door)", BurstTime + 3.45, 9.50, 0.0, 2.60);
            AddShot(cmTrack, director, vcamGameplay, "07 Gameplay Match", BurstTime + 10.35, EndTime - (BurstTime + 10.35), 2.60, 0.0);

            // --- Track 2: Overhead push-in ---
            var overheadTrack = timeline.CreateTrack<AnimationTrack>(null, "VCam 01 Dolly");
            overheadTrack.trackOffset = TrackOffset.ApplyTransformOffsets;
            director.SetGenericBinding(overheadTrack, overheadAnim);
            var dollyClip = overheadTrack.CreateClip(overheadDollyClip);
            dollyClip.start = 0.0;
            dollyClip.duration = BlinkStart;
            if (dollyClip.asset is AnimationPlayableAsset dollyAsset) dollyAsset.removeStartOffset = false;

            // --- Track 3: Player Root Path Anchor ---
            var anchorTrack = timeline.CreateTrack<AnimationTrack>(null, "Kimi Root Path");
            anchorTrack.trackOffset = TrackOffset.ApplyTransformOffsets;
            director.SetGenericBinding(anchorTrack, anchorAnimator);
            var pathClip = anchorTrack.CreateClip(playerPathClip);
            pathClip.start = 0.0;
            pathClip.duration = EndTime;
            if (pathClip.asset is AnimationPlayableAsset pathAsset) pathAsset.removeStartOffset = false;

            // --- Track 4: Kimi Humanoid Animation Track (UAL2 + UAL1 Native Clips) ---
            var kimiAnim = player != null ? player.GetComponentInChildren<Animator>(true) : null;
            var kimiTrack = timeline.CreateTrack<AnimationTrack>(null, "Kimi Character Anim");
            kimiTrack.trackOffset = TrackOffset.ApplySceneOffsets;
            director.SetGenericBinding(kimiTrack, kimiAnim);

            AnimationClip layToIdle = LoadClip(Ual2FbxPath, "Armature|LayToIdle");
            AnimationClip idleLoop = LoadClip(Ual1FbxPath, "Armature|Idle_Loop");
            AnimationClip walkLoop = LoadClip(Ual1FbxPath, "Armature|Walk_Loop");
            AnimationClip interactClip = LoadClip(Ual1FbxPath, "Armature|Interact");
            AnimationClip ram = LoadClip(Ual2FbxPath, "Armature|Shield_Dash");
            AnimationClip hitKnockback = LoadClip(Ual2FbxPath, "Armature|Hit_Knockback");
            AnimationClip hitChest = LoadClip(Ual1FbxPath, "Armature|Hit_Chest");
            AnimationClip jumpLand = LoadClip(Ual1FbxPath, "Armature|Jump_Land");
            AnimationClip kneelInspect = LoadClip(Ual1FbxPath, "Armature|Fixing_Kneeling");
            AnimationClip crouchIdle = LoadClip(Ual1FbxPath, "Armature|Crouch_Idle_Loop");
            AnimationClip idleNo = LoadClip(Ual2FbxPath, "Armature|Idle_No_Loop");

            // Beat 1A-1B: Lie still on cockpit floor through Overhead + FPP Ceiling Blink (0.0 - 8.05s)
            AddAnimClip(kimiTrack, layToIdle, "LayStill", 0.00, SparkTime + 0.05, 0.02f, 0.0, 0.35, 0.0);
            // Beat 1C: Slowly push up from floor -> stand dazed looking around
            AddAnimClip(kimiTrack, layToIdle, "SlowWakeUp", SparkTime - 0.15, 3.40, 0.42f, 0.35, 0.35, 0.16);
            AddAnimClip(kimiTrack, idleNo, "ProcessShock", SparkTime + 2.90, 2.75, 0.85f, 0.35, 0.35, 0.0);
            // Beat 2: Slow staggered walk to airlock emergency panel -> breathe there until the player presses [E]
            AddAnimClip(kimiTrack, walkLoop, "WalkStagger", 13.35, 4.45, 0.56f, 0.35, 0.30, 0.0);
            AddAnimClip(kimiTrack, idleLoop, "WaitAtPanel", 17.50, WaitEnd + 0.10 - 17.50, 1.00f, 0.30, 0.25, 0.0);
            // Beat 3: Press button -> door jams -> 3 escalating ram attempts!
            AddAnimClip(kimiTrack, interactClip, "PressOverrideButton", WaitEnd - 0.15, 1.75, 1.15f, 0.25, 0.25, 0.0);
            // Ram #1: bounces off heavy metal door -> single unbroken slow LayToIdle (zero mid-clip pops!)
            AddAnimClip(kimiTrack, walkLoop, "StepBack1", 21.80, 1.10, 0.95f, 0.25, 0.20, 0.0);
            AddAnimClip(kimiTrack, idleLoop, "Brace1", 22.75, 0.40, 1.00f, 0.20, 0.10, 0.0);
            AddAnimClip(kimiTrack, ram, "RamDoor1", 23.05, 0.55, 0.92f, 0.10, 0.12, 0.0);
            AddAnimClip(kimiTrack, hitKnockback, "Recoil1", Ram1Time + 0.05, 0.65, 0.92f, 0.12, 0.38, 0.0);
            AddAnimClip(kimiTrack, layToIdle, "UnbrokenRise1", 23.85, 4.25, 0.36f, 0.38, 0.35, 0.00);

            // Ram #2: bends frame outward -> standing recoil (Hit_Chest, never lies down!) -> drops to knees -> smooth blend to StepBack3
            AddAnimClip(kimiTrack, walkLoop, "StepBack2", 27.85, 0.90, 0.92f, 0.35, 0.20, 0.0);
            AddAnimClip(kimiTrack, idleLoop, "Brace2", 28.60, 0.42, 1.00f, 0.20, 0.10, 0.0);
            AddAnimClip(kimiTrack, ram, "RamDoor2", 28.95, 0.58, 0.92f, 0.10, 0.12, 0.0);
            AddAnimClip(kimiTrack, hitChest, "Recoil2", Ram2Time + 0.04, 0.48, 0.72f, 0.12, 0.28, 0.0);
            AddAnimClip(kimiTrack, crouchIdle, "KneelRecover2", 29.70, 1.75, 0.72f, 0.28, 0.45, 0.0);

            // Ram #3: final desperate charge -> rips door off its frame!
            AddAnimClip(kimiTrack, walkLoop, "StepBack3", 31.15, 0.95, 0.95f, 0.45, 0.20, 0.0);
            AddAnimClip(kimiTrack, idleLoop, "Brace3", 31.95, 0.45, 1.00f, 0.20, 0.10, 0.0);
            AddAnimClip(kimiTrack, ram, "RamDoor3_Burst", 32.35, 1.02, 0.85f, 0.10, 0.22, 0.0);

            // Beat 4: Fall FORWARD ("tersungkur ke depan") onto grass -> hands down -> single unbroken slow rise!
            AddAnimClip(kimiTrack, jumpLand, "ForwardLand", BurstTime + 0.35, 0.72, 0.85f, 0.22, 0.35, 0.0);
            AddAnimClip(kimiTrack, kneelInspect, "TersungkurForward", BurstTime + 0.80, 4.30, 0.96f, 0.35, 0.40, 0.90);
            AddAnimClip(kimiTrack, idleNo, "LookAround", BurstTime + 4.80, 2.50, 0.90f, 0.40, 0.30, 0.0);

            // Beat 5: Inspect the torn-off door -> walk back -> ready for gameplay
            AddAnimClip(kimiTrack, walkLoop, "WalkToDoor", BurstTime + 7.05, 2.15, 0.85f, 0.30, 0.30, 0.0);
            AddAnimClip(kimiTrack, kneelInspect, "InspectDoor", BurstTime + 8.90, 2.45, 2.15f, 0.30, 0.30, 0.0);
            AddAnimClip(kimiTrack, walkLoop, "WalkBack", BurstTime + 11.05, 1.90, 0.85f, 0.30, 0.30, 0.0);
            AddAnimClip(kimiTrack, idleLoop, "ReadyIdle", BurstTime + 12.65, EndTime - (BurstTime + 12.65), 1.00f, 0.30, 0.0, 0.0);

            // --- Track 5: Airlock Door (jams, then flies off) ---
            var doorTrack = timeline.CreateTrack<AnimationTrack>(null, "Airlock Door Slide");
            doorTrack.trackOffset = TrackOffset.ApplyTransformOffsets;
            director.SetGenericBinding(doorTrack, doorAnimator);
            var doorClip = doorTrack.CreateClip(doorSlideClip);
            doorClip.start = 0.0;
            doorClip.duration = EndTime;
            if (doorClip.asset is AnimationPlayableAsset doorAsset) doorAsset.removeStartOffset = false;

            // --- Track 6: Signals (Audio, Pause for [E], Shader Swap, PaperBacking, Complete) ---
            var sigReceiver = directorGo.GetComponent<SignalReceiver>();
            if (sigReceiver == null) sigReceiver = directorGo.AddComponent<SignalReceiver>();
            ClearSignalReactions(sigReceiver);

            var sigTrack = timeline.CreateTrack<SignalTrack>(null, "Cutscene Signals");
            director.SetGenericBinding(sigTrack, sigReceiver);

            SignalAsset sigFppStart = CreateOrLoadSignal("Sig_FppBlinkStart");
            SignalAsset sigFppEnd = CreateOrLoadSignal("Sig_FppBlinkEnd");
            SignalAsset sigSpark = CreateOrLoadSignal("Sig_SparkBurst");
            SignalAsset sigPauseDoor = CreateOrLoadSignal("Sig_PauseForDoor");
            SignalAsset sigJam = CreateOrLoadSignal("Sig_DoorJam");
            SignalAsset sigRam1 = CreateOrLoadSignal("Sig_RamHit1");
            SignalAsset sigRam2 = CreateOrLoadSignal("Sig_RamHit2");
            SignalAsset sigBurst = CreateOrLoadSignal("Sig_DoorBurst");
            SignalAsset sigLanded = CreateOrLoadSignal("Sig_DoorLanded");
            SignalAsset sigDaylight = CreateOrLoadSignal("Sig_DaylightSwap");
            SignalAsset sigPaperOn = CreateOrLoadSignal("Sig_EnablePaperBacking");
            SignalAsset sigComplete = CreateOrLoadSignal("Sig_CutsceneComplete");

            EmitSignal(sigTrack, sigFppStart, BlinkStart);
            EmitSignal(sigTrack, sigFppEnd, SparkTime);
            EmitSignal(sigTrack, sigSpark, SparkTime - 0.05);
            EmitSignal(sigTrack, sigPauseDoor, WaitStart);
            EmitSignal(sigTrack, sigJam, JamTime);
            EmitSignal(sigTrack, sigRam1, Ram1Time);
            EmitSignal(sigTrack, sigRam2, Ram2Time);
            // The renderer, the paper outline and the camera all switch on the same cut.
            EmitSignal(sigTrack, sigDaylight, BurstTime);
            EmitSignal(sigTrack, sigPaperOn, BurstTime);
            EmitSignal(sigTrack, sigBurst, BurstTime);
            EmitSignal(sigTrack, sigLanded, BurstTime + DoorFlightSeconds * DoorFlight.ImpactAt);
            EmitSignal(sigTrack, sigComplete, EndTime - 0.2);

            BindSignal(sigReceiver, sigFppStart, introController.OnFppBlinkStartSignal);
            BindSignal(sigReceiver, sigFppEnd, introController.OnFppBlinkEndSignal);
            BindSignal(sigReceiver, sigSpark, introController.OnSparkBurstSignal);
            BindSignal(sigReceiver, sigPauseDoor, introController.OnPauseForDoorSignal);
            BindSignal(sigReceiver, sigJam, introController.OnDoorJamSignal);
            BindSignal(sigReceiver, sigRam1, introController.OnRamHit1Signal);
            BindSignal(sigReceiver, sigRam2, introController.OnRamHit2Signal);
            BindSignal(sigReceiver, sigBurst, introController.OnDoorBurstSignal);
            BindSignal(sigReceiver, sigLanded, introController.OnDoorLandedSignal);
            BindSignal(sigReceiver, sigDaylight, introController.OnDaylightShaderSwapSignal);
            BindSignal(sigReceiver, sigPaperOn, introController.OnEnablePaperBackingSignal);
            BindSignal(sigReceiver, sigComplete, introController.OnCutsceneCompleteSignal);

            EditorUtility.SetDirty(timeline);
            EditorUtility.SetDirty(director);
            EditorUtility.SetDirty(sigReceiver);
            AssetDatabase.SaveAssets();

            return new TimelineRigResult
            {
                Director = director,
                PlayerAnchor = anchorGo.transform,
                VirtualCameras = new[] { vcamOverhead, vcamFppBlink, vcamWake, vcamWalk, vcamDoor, vcamBurst, vcamMeadow, vcamGameplay },
                DoorScraps = doorScraps,
                DoorRestLocalPosition = carriageRoot.InverseTransformPoint(DoorRest.position),
                DoorRestLocalEuler = (Quaternion.Inverse(carriageRoot.rotation) * DoorRest.rotation).eulerAngles
            };
        }

        private static AnimationClip BuildPlayerPathClip(Transform car1, Vector3 meadowStop)
        {
            const string path = ClipsFolder + "/StrandedIntro_PlayerPath.anim";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var clip = new AnimationClip { name = "StrandedIntro_PlayerPath" };

            Vector3 pWake = car1.TransformPoint(new Vector3(-0.12f, -1.62f, -1.70f));
            Vector3 pMid1 = car1.TransformPoint(new Vector3(0.32f, -1.62f, -0.78f));
            Vector3 pMidPause = car1.TransformPoint(new Vector3(0.68f, -1.62f, -0.22f));
            Vector3 pMid2 = car1.TransformPoint(new Vector3(0.95f, -1.62f, -0.05f));
            Vector3 pDoorStart = car1.TransformPoint(new Vector3(1.16f, -1.62f, 0.14f));
            Vector3 pRunUp = car1.TransformPoint(new Vector3(0.05f, -1.62f, 1.35f));
            Vector3 pFallBack = car1.TransformPoint(new Vector3(0.42f, -1.62f, 1.38f));
            Vector3 pRecoil = car1.TransformPoint(new Vector3(0.58f, -1.62f, 1.38f));
            Vector3 pImpact = car1.TransformPoint(new Vector3(1.55f, -1.62f, 1.45f));
            Vector3 pLeap = Vector3.Lerp(pImpact, LandingPlace, 0.55f);
            pLeap.y = pImpact.y - 0.12f;

            Vector3 lookConsole = car1.TransformPoint(new Vector3(-0.35f, -1.62f, -3.50f)) - pWake;
            lookConsole.y = 0f;
            float yawWake = Quaternion.LookRotation(lookConsole.normalized, Vector3.up).eulerAngles.y;

            Vector3 lookDoorWalk = pDoorStart - pWake;
            lookDoorWalk.y = 0f;
            float yawWalkDoor = Quaternion.LookRotation(lookDoorWalk.normalized, Vector3.up).eulerAngles.y;

            // Face straight into the glowing AirlockOverridePanel on the right wall (+X local)
            Vector3 lookPanel = car1.TransformPoint(new Vector3(1.78f, -1.62f, 0.14f)) - pDoorStart;
            lookPanel.y = 0f;
            float yawPanel = Quaternion.LookRotation(lookPanel.normalized, Vector3.up).eulerAngles.y;

            // Unwrap yaw angles smoothly to avoid 360-degree spin artifacts
            float y0 = yawWake;
            float yWalk = UnwrapAngle(y0, yawWalkDoor);
            float yPanel = UnwrapAngle(yWalk, yawPanel);
            float yOut = UnwrapAngle(yPanel, 92f);
            float yLookTrain = UnwrapAngle(yOut, 20f);
            float yInspect = UnwrapAngle(yLookTrain, YawTo(LandingPlace, DoorInspectPlace));
            float yInspectDoor = UnwrapAngle(yInspect, YawTo(DoorInspectPlace, DoorRest.position));
            float yBack = UnwrapAngle(yInspectDoor, YawTo(DoorInspectPlace, meadowStop));
            float yFinal = UnwrapAngle(yBack, 90f);

            var stops = new (float time, Vector3 place)[]
            {
                (0.0f, pWake), (13.40f, pWake), (14.75f, pMid1), (15.50f, pMidPause), (15.95f, pMidPause),
                (16.90f, pMid2), (17.70f, pDoorStart), (21.85f, pDoorStart),
                // Ram #1: step back -> charge -> knocked onto floor -> stay in place during unbroken LayToIdle
                (22.80f, pRunUp), (23.10f, pRunUp), (Ram1Time, pImpact), (24.05f, pFallBack), (27.95f, pFallBack),
                // Ram #2: step back -> charge -> recoil to knees -> stay in place during Crouch_Idle_Loop
                (28.65f, pRunUp), (29.00f, pRunUp), (Ram2Time, pImpact), (29.95f, pRecoil), (31.30f, pRecoil),
                // Ram #3: final run-up -> burst FORWARD onto grass!
                (32.00f, pRunUp), (32.40f, pRunUp), (BurstTime, pImpact), (BurstTime + 0.36f, pLeap),
                (BurstTime + 0.68f, LandingPlace), (BurstTime + 7.15f, LandingPlace),
                (BurstTime + 9.00f, DoorInspectPlace), (BurstTime + 11.20f, DoorInspectPlace),
                (BurstTime + 12.80f, meadowStop), (EndTime, meadowStop)
            };
            var posX = new AnimationCurve();
            var posY = new AnimationCurve();
            var posZ = new AnimationCurve();
            int burstKeyIndex = -1;
            for (int idx = 0; idx < stops.Length; idx++)
            {
                (float time, Vector3 place) = stops[idx];
                if (Mathf.Approximately(time, BurstTime)) burstKeyIndex = idx;
                posX.AddKey(Key(time, place.x));
                posY.AddKey(Key(time, place.y));
                posZ.AddKey(Key(time, place.z));
            }

            // Kimi hits the door at full speed on Ram #3 and keeps flying: no easing to a stop at impact and in the air.
            if (burstKeyIndex >= 0)
            {
                foreach (AnimationCurve curve in new[] { posX, posY, posZ })
                {
                    for (int i = burstKeyIndex; i <= burstKeyIndex + 1; i++)
                    {
                        AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Auto);
                        AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Auto);
                    }
                }
            }

            var rotY = new AnimationCurve(
                Key(0.0f, y0), Key(13.0f, y0),
                Key(14.0f, yWalk), Key(17.0f, yWalk),
                Key(17.70f, yPanel), Key(21.75f, yPanel),
                Key(22.80f, yOut), Key(BurstTime + 5.15f, yOut),
                Key(BurstTime + 5.95f, yLookTrain), Key(BurstTime + 6.55f, yLookTrain),
                Key(BurstTime + 7.35f, yInspect), Key(BurstTime + 8.65f, yInspect),
                Key(BurstTime + 9.05f, yInspectDoor), Key(BurstTime + 11.10f, yInspectDoor),
                Key(BurstTime + 11.60f, yBack), Key(BurstTime + 12.45f, yBack),
                Key(BurstTime + 13.15f, yFinal), Key(EndTime, yFinal));

            // Forward torso pitch (+X) right as Kimi lands onto the grass ("tersungkur ke depan"), returning upright as she stands
            var rotX = new AnimationCurve(
                Key(0.0f, 0f), Key(BurstTime + 0.35f, 0f),
                Key(BurstTime + 0.78f, 18f), Key(BurstTime + 2.30f, 10f),
                Key(BurstTime + 4.30f, 0f), Key(EndTime, 0f));

            // Subtle dizzy torso sway during the staggered cabin walk (13.6 - 17.6s)
            var rotZ = new AnimationCurve(
                Key(0.0f, 0f), Key(13.5f, 0f),
                Key(14.6f, 5.2f), Key(15.6f, -5.8f),
                Key(16.3f, 3.6f), Key(17.0f, -3.4f),
                Key(17.6f, 0f), Key(EndTime, 0f));

            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.x", posX);
            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.y", posY);
            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.z", posZ);
            clip.SetCurve(string.Empty, typeof(Transform), "localEulerAnglesRaw.x", rotX);
            clip.SetCurve(string.Empty, typeof(Transform), "localEulerAnglesRaw.y", rotY);
            clip.SetCurve(string.Empty, typeof(Transform), "localEulerAnglesRaw.z", rotZ);

            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        /// <summary>The door slides a little, jams and rattles, then is rammed out of its frame and lands on the grass.</summary>
        private static AnimationClip BuildDoorClip(Transform car1)
        {
            const string path = ClipsFolder + "/StrandedIntro_DoorSlide.anim";
            const float FrameSeconds = 1f / 60f;
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var clip = new AnimationClip { name = "StrandedIntro_DoorSlide" };

            var closed = new Pose(new Vector3(2.14f, -0.32f, 1.45f), Quaternion.Euler(-2f, 4f, 2f));
            var jammed = new Pose(new Vector3(2.15f, -0.32f, 1.72f), Quaternion.Euler(-3.5f, 5f, 3f));
            var bent = new Pose(new Vector3(2.24f, -0.32f, 1.76f), Quaternion.Euler(-4.5f, 7f, 8.5f));
            var bentWorld = new Pose(car1.TransformPoint(bent.position), car1.rotation * bent.rotation);
            var flight = new DoorFlight(bentWorld, DoorRest, 1.5f, 1);

            var curves = new AnimationCurve[7];
            for (int i = 0; i < curves.Length; i++) curves[i] = new AnimationCurve();
            Quaternion previous = closed.rotation;
            void Add(float time, Pose pose)
            {
                // q and -q are the same rotation, but a curve between them would turn the door all the way around.
                if (Quaternion.Dot(previous, pose.rotation) < 0f)
                {
                    pose.rotation = new Quaternion(-pose.rotation.x, -pose.rotation.y, -pose.rotation.z, -pose.rotation.w);
                }

                previous = pose.rotation;
                float[] values =
                {
                    pose.position.x, pose.position.y, pose.position.z,
                    pose.rotation.x, pose.rotation.y, pose.rotation.z, pose.rotation.w
                };
                for (int i = 0; i < curves.Length; i++) curves[i].AddKey(new Keyframe(time, values[i]));
            }

            Add(0f, closed);
            Add(JamTime - 0.32f, closed);
            Add(JamTime, jammed);
            // Motor straining against the bent frame.
            for (int i = 1; i <= 8; i++)
            {
                float fade = 1f - i / 8f;
                Vector3 rattle = new Vector3(0f, 0f, (i % 2 == 0 ? 0.035f : -0.045f) * fade);
                Add(JamTime + i * 0.055f, new Pose(jammed.position + rattle, jammed.rotation));
            }

            // Ram #1: heavy metal shudder outward & spring back
            Add(Ram1Time - 0.04f, jammed);
            Add(Ram1Time + 0.04f, new Pose(jammed.position + new Vector3(0.07f, 0f, 0f), Quaternion.Euler(-4f, 6f, 5.5f)));
            Add(Ram1Time + 0.14f, new Pose(jammed.position + new Vector3(-0.01f, 0f, 0f), jammed.rotation));
            Add(Ram1Time + 0.24f, jammed);

            // Ram #2: hinges partially give way -> door bends & stays tilted outward
            Add(Ram2Time - 0.04f, jammed);
            Add(Ram2Time + 0.05f, new Pose(bent.position + new Vector3(0.06f, 0f, 0f), Quaternion.Euler(-5f, 8f, 11.5f)));
            Add(Ram2Time + 0.18f, bent);

            Add(BurstTime - FrameSeconds, bent);
            int steps = Mathf.CeilToInt(DoorFlightSeconds / FrameSeconds);
            for (int i = 0; i <= steps; i++)
            {
                Pose pose = flight.Evaluate(i / (float)steps);
                Add(BurstTime + i * FrameSeconds, new Pose(
                    car1.InverseTransformPoint(pose.position), Quaternion.Inverse(car1.rotation) * pose.rotation));
            }

            Add(EndTime, new Pose(car1.InverseTransformPoint(DoorRest.position), Quaternion.Inverse(car1.rotation) * DoorRest.rotation));

            string[] names =
            {
                "localPosition.x", "localPosition.y", "localPosition.z",
                "localRotation.x", "localRotation.y", "localRotation.z", "localRotation.w"
            };
            for (int i = 0; i < curves.Length; i++)
            {
                for (int k = 0; k < curves[i].length; k++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curves[i], k, AnimationUtility.TangentMode.Linear);
                    AnimationUtility.SetKeyRightTangentMode(curves[i], k, AnimationUtility.TangentMode.Linear);
                }

                clip.SetCurve(string.Empty, typeof(Transform), names[i], curves[i]);
            }

            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        /// <summary>Keeps a camera pointed at a target, softly.</summary>
        private static void Aim(CinemachineCamera vcam, Transform target, Vector2 screenPosition, float damping)
        {
            vcam.LookAt = target;
            vcam.transform.rotation = Quaternion.LookRotation(target.position - vcam.transform.position, Vector3.up);
            var composer = vcam.gameObject.AddComponent<CinemachineRotationComposer>();
            composer.Damping = new Vector2(damping, damping);
            ScreenComposerSettings composition = composer.Composition;
            composition.ScreenPosition = screenPosition;
            composer.Composition = composition;
        }

        private static ParticleSystem CreateDoorScraps(Transform parent, Transform car1)
        {
            var go = new GameObject("DoorPaperScraps");
            go.transform.SetParent(parent, false);
            Vector3 outward = car1.TransformDirection(Vector3.right);
            go.transform.SetPositionAndRotation(
                car1.TransformPoint(new Vector3(2.3f, -0.4f, 1.45f)), Quaternion.LookRotation(outward + Vector3.up * 0.4f));

            var scraps = go.AddComponent<ParticleSystem>();
            scraps.Stop();
            ParticleSystem.MainModule main = scraps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 2.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f);
            main.gravityModifier = 0.9f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;
            var anyAngle = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotation3D = true;
            main.startRotationX = anyAngle;
            main.startRotationY = anyAngle;
            main.startRotationZ = anyAngle;
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.07f, 0.24f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.07f, 0.2f);
            main.startSizeZ = 0.012f;

            ParticleSystem.EmissionModule emission = scraps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });
            ParticleSystem.ShapeModule shape = scraps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 34f;
            shape.radius = 0.8f;
            ParticleSystem.RotationOverLifetimeModule spin = scraps.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            var anySpin = new ParticleSystem.MinMaxCurve(-5f, 5f);
            spin.x = anySpin;
            spin.y = anySpin;
            spin.z = anySpin;

            var scrapRenderer = go.GetComponent<ParticleSystemRenderer>();
            scrapRenderer.renderMode = ParticleSystemRenderMode.Mesh;
            scrapRenderer.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            scrapRenderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_PaperCream.mat");
            return scraps;
        }

        private static float YawTo(Vector3 from, Vector3 to)
        {
            return Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
        }

        private static AnimationClip BuildVcamDollyClip(Vector3 p0, Quaternion r0, Vector3 p1, Quaternion r1, float duration)
        {
            const string path = ClipsFolder + "/StrandedIntro_VCam01Dolly.anim";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var clip = new AnimationClip { name = "StrandedIntro_VCam01Dolly" };

            Vector3 e0 = r0.eulerAngles;
            Vector3 e1 = new Vector3(
                UnwrapAngle(e0.x, r1.eulerAngles.x),
                UnwrapAngle(e0.y, r1.eulerAngles.y),
                UnwrapAngle(e0.z, r1.eulerAngles.z));

            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.x", new AnimationCurve(Key(0f, p0.x), Key(duration, p1.x)));
            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.y", new AnimationCurve(Key(0f, p0.y), Key(duration, p1.y)));
            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.z", new AnimationCurve(Key(0f, p0.z), Key(duration, p1.z)));
            clip.SetCurve(string.Empty, typeof(Transform), "localEulerAnglesRaw.x", new AnimationCurve(Key(0f, e0.x), Key(duration, e1.x)));
            clip.SetCurve(string.Empty, typeof(Transform), "localEulerAnglesRaw.y", new AnimationCurve(Key(0f, e0.y), Key(duration, e1.y)));
            clip.SetCurve(string.Empty, typeof(Transform), "localEulerAnglesRaw.z", new AnimationCurve(Key(0f, e0.z), Key(duration, e1.z)));

            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static CinemachineCamera CreateVcam(
            Transform parent,
            string name,
            Vector3 worldPos,
            Quaternion worldRot,
            float fov,
            NoiseSettings noiseProfile,
            float amplitude,
            float frequency)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(worldPos, worldRot);

            var vcam = go.AddComponent<CinemachineCamera>();
            vcam.Priority = new PrioritySettings { Enabled = true, Value = 10 };
            var lens = vcam.Lens;
            lens.FieldOfView = fov;
            lens.NearClipPlane = 0.08f;
            lens.FarClipPlane = 200f;
            vcam.Lens = lens;

            if (noiseProfile != null && amplitude > 0f)
            {
                var perlin = go.AddComponent<CinemachineBasicMultiChannelPerlin>();
                perlin.NoiseProfile = noiseProfile;
                perlin.AmplitudeGain = amplitude;
                perlin.FrequencyGain = frequency;
            }
            return vcam;
        }

        private static void AddShot(
            CinemachineTrack track,
            PlayableDirector director,
            CinemachineCamera vcam,
            string label,
            double start,
            double duration,
            double easeIn,
            double easeOut)
        {
            TimelineClip clip = track.CreateClip<CinemachineShot>();
            clip.displayName = label;
            clip.start = start;
            clip.duration = duration;
            clip.easeInDuration = easeIn;
            clip.easeOutDuration = easeOut;

            var shot = clip.asset as CinemachineShot;
            if (shot != null)
            {
                shot.DisplayName = label;
                shot.VirtualCamera.exposedName = GUID.Generate().ToString();
                director.SetReferenceValue(shot.VirtualCamera.exposedName, vcam);
            }
        }

        private static void AddAnimClip(
            AnimationTrack track,
            AnimationClip animClip,
            string label,
            double start,
            double duration,
            float timeScale,
            double easeIn,
            double easeOut,
            double clipIn = 0.0)
        {
            if (animClip == null) return;
            TimelineClip clip = track.CreateClip(animClip);
            clip.displayName = label;
            clip.start = start;
            clip.duration = duration;
            clip.clipIn = clipIn;
            clip.timeScale = timeScale;
            clip.easeInDuration = easeIn;
            clip.easeOutDuration = easeOut;

            var playAsset = clip.asset as AnimationPlayableAsset;
            if (playAsset != null)
            {
                playAsset.removeStartOffset = true;
                playAsset.applyFootIK = true;
            }
        }

        private static AnimationClip LoadClip(string fbxPath, string clipName)
        {
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is AnimationClip clip && clip.name == clipName)
                {
                    return clip;
                }
            }
            Debug.LogWarning($"TimelineBuilder: clip '{clipName}' not found at {fbxPath}");
            return null;
        }

        private static SignalAsset CreateOrLoadSignal(string signalName)
        {
            string path = $"{SignalsFolder}/{signalName}.signal";
            var asset = AssetDatabase.LoadAssetAtPath<SignalAsset>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<SignalAsset>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static void EmitSignal(SignalTrack track, SignalAsset signal, double time)
        {
            var emitter = track.CreateMarker<SignalEmitter>(time);
            emitter.asset = signal;
            emitter.retroactive = true;
            emitter.emitOnce = true;
        }

        private static void ClearSignalReactions(SignalReceiver receiver)
        {
            int count = receiver.Count();
            for (int i = count - 1; i >= 0; i--)
            {
                SignalAsset sig = receiver.GetSignalAssetAtIndex(i);
                if (sig != null) receiver.Remove(sig);
            }
        }

        private static void BindSignal(SignalReceiver receiver, SignalAsset signal, UnityAction callback)
        {
            var ev = new UnityEvent();
            UnityEventTools.AddPersistentListener(ev, callback);
            receiver.AddReaction(signal, ev);
        }

        private static Keyframe Key(float time, float value)
        {
            return new Keyframe(time, value, 0f, 0f);
        }

        private static float UnwrapAngle(float referenceDeg, float targetDeg)
        {
            return referenceDeg + Mathf.DeltaAngle(referenceDeg, targetDeg);
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
#endif
