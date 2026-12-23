#if UNITY_EDITOR
using System.IO;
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
    /// (Assets/Timelines/StrandedTrainIntro.playable), 5 Virtual Cameras, animation clips, and SignalAssets.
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

        public struct TimelineRigResult
        {
            public PlayableDirector Director;
            public Transform PlayerAnchor;
            public CinemachineCamera[] VirtualCameras;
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

            // 1. Build 5 Clean 3rd-Person Cinemachine Virtual Cameras
            Vector3 c1StartPos = carriageRoot.TransformPoint(new Vector3(1.42f, -0.22f, -0.15f));
            Vector3 c1EndPos = carriageRoot.TransformPoint(new Vector3(1.22f, -0.34f, -0.78f));
            Vector3 c1Focus = carriageRoot.TransformPoint(new Vector3(-0.22f, -0.92f, -2.55f));
            Quaternion c1StartRot = Quaternion.LookRotation((c1Focus - c1StartPos).normalized, Vector3.up);
            Quaternion c1EndRot = Quaternion.LookRotation((c1Focus - c1EndPos).normalized, Vector3.up);
            CinemachineCamera vcam01 = CreateVcam(rigRoot, "VCam_01_CockpitWide", c1StartPos, c1StartRot, 56f, mildNoise, 0.14f, 0.7f);
            var vcam01Anim = vcam01.gameObject.AddComponent<Animator>();

            Vector3 c2Pos = carriageRoot.TransformPoint(new Vector3(-1.12f, -0.44f, 0.20f));
            Vector3 c2Focus = carriageRoot.TransformPoint(new Vector3(1.75f, -0.76f, 1.42f));
            CinemachineCamera vcam02 = CreateVcam(rigRoot, "VCam_02_DoorSide", c2Pos, Quaternion.LookRotation((c2Focus - c2Pos).normalized, Vector3.up), 50f, mildNoise, 0.10f, 0.65f);

            Vector3 c3Pos = carriageRoot.TransformPoint(new Vector3(-0.32f, -0.34f, -0.62f));
            Vector3 c3Focus = carriageRoot.TransformPoint(new Vector3(1.85f, -0.62f, 0.85f));
            CinemachineCamera vcam03 = CreateVcam(rigRoot, "VCam_03_DoorBreach", c3Pos, Quaternion.LookRotation((c3Focus - c3Pos).normalized, Vector3.up), 50f, mildNoise, 0.12f, 0.80f);

            Vector3 c4Pos = new Vector3(9.35f, 14.08f, -17.95f);
            Vector3 c4Focus = new Vector3(5.05f, 14.02f, -15.20f);
            CinemachineCamera vcam04 = CreateVcam(rigRoot, "VCam_04_MeadowLowHero", c4Pos, Quaternion.LookRotation((c4Focus - c4Pos).normalized, Vector3.up), 44f, mildNoise, 0.08f, 0.55f);

            // Match exact FollowCameraController gameplay pose for zero-snap handoff
            Vector3 gameplayCamPos = meadowPlayerStop + new Vector3(34.22f, 8.51f, -2.52f);
            Quaternion gameplayCamRot = Quaternion.Euler(13.20f, 274.81f, 1.10f);
            CinemachineCamera vcam05 = CreateVcam(rigRoot, "VCam_05_GameplayMatch", gameplayCamPos, gameplayCamRot, 19.7f, null, 0f, 0f);

            // 2. Build Smooth Transform AnimationClips
            Vector3 pWake = carriageRoot.TransformPoint(new Vector3(-0.12f, -1.62f, -1.70f));
            Vector3 lookConsole = carriageRoot.TransformPoint(new Vector3(-0.35f, -1.62f, -3.50f)) - pWake;
            lookConsole.y = 0f;
            float yawWake = Quaternion.LookRotation(lookConsole.normalized, Vector3.up).eulerAngles.y;
            anchorGo.transform.SetPositionAndRotation(pWake, Quaternion.Euler(0f, yawWake, 0f));

            AnimationClip playerPathClip = BuildPlayerPathClip(carriageRoot, meadowPlayerStop);
            AnimationClip doorSlideClip = BuildDoorSlideClip();
            AnimationClip vcam01DollyClip = BuildVcamDollyClip(c1StartPos, c1StartRot, c1EndPos, c1EndRot, 10.2f);

            // 3. Create / Replace TimelineAsset
            if (File.Exists(TimelineAssetPath)) AssetDatabase.DeleteAsset(TimelineAssetPath);
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            AssetDatabase.CreateAsset(timeline, TimelineAssetPath);

            var director = directorGo.GetComponent<PlayableDirector>();
            if (director == null) director = directorGo.AddComponent<PlayableDirector>();
            director.playOnAwake = false;
            director.extrapolationMode = DirectorWrapMode.Hold;
            director.playableAsset = timeline;

            // --- Track 1: CinemachineTrack (Smooth Blends across all 5 Beats, 27.2s total) ---
            var cmTrack = timeline.CreateTrack<CinemachineTrack>(null, "Cinemachine Camera");
            director.SetGenericBinding(cmTrack, brain);

            AddShot(cmTrack, director, vcam01, "01 Cockpit Wide (Lay & Wake)", 0.00, 11.20, 0.0, 1.40);
            AddShot(cmTrack, director, vcam02, "02 Door Side (Stagger Walk)", 9.80, 5.80, 1.40, 0.80);
            AddShot(cmTrack, director, vcam03, "03 Sideways Door Slide", 14.80, 3.20, 0.80, 0.0);
            AddShot(cmTrack, director, vcam04, "04 Meadow Hero (Recover)", 18.00, 8.60, 0.0, 2.60);
            AddShot(cmTrack, director, vcam05, "05 Gameplay Match", 24.00, 3.40, 2.60, 0.0);

            // --- Track 2: VCam_01 Subtle Dolly ---
            var vcam01Track = timeline.CreateTrack<AnimationTrack>(null, "VCam 01 Dolly");
            vcam01Track.trackOffset = TrackOffset.ApplyTransformOffsets;
            director.SetGenericBinding(vcam01Track, vcam01Anim);
            var dollyClip = vcam01Track.CreateClip(vcam01DollyClip);
            dollyClip.start = 0.0;
            dollyClip.duration = 10.2;
            if (dollyClip.asset is AnimationPlayableAsset dollyAsset) dollyAsset.removeStartOffset = false;

            // --- Track 3: Player Root Path Anchor ---
            var anchorTrack = timeline.CreateTrack<AnimationTrack>(null, "Kimi Root Path");
            anchorTrack.trackOffset = TrackOffset.ApplyTransformOffsets;
            director.SetGenericBinding(anchorTrack, anchorAnimator);
            var pathClip = anchorTrack.CreateClip(playerPathClip);
            pathClip.start = 0.0;
            pathClip.duration = 27.2;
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
            AnimationClip hitKnockback = LoadClip(Ual2FbxPath, "Armature|Hit_Knockback");
            AnimationClip crouchIdle = LoadClip(Ual1FbxPath, "Armature|Crouch_Idle_Loop");
            AnimationClip idleNo = LoadClip(Ual2FbxPath, "Armature|Idle_No_Loop");

            // Beat 1A: Lie still on cockpit floor processing consciousness (0.0 - 4.65s)
            AddAnimClip(kimiTrack, layToIdle, "LayStill", 0.00, 4.65, 0.035f, 0.0, 0.35, 0.0);
            // Beat 1B: Slowly push up from floor (4.45 - 7.85s) -> stand dazed looking around (7.50 - 10.25s)
            AddAnimClip(kimiTrack, layToIdle, "SlowWakeUp", 4.45, 3.40, 0.42f, 0.35, 0.35, 0.16);
            AddAnimClip(kimiTrack, idleNo, "ProcessShock", 7.50, 2.75, 0.85f, 0.35, 0.35, 0.0);
            // Beat 2: Slow staggered walk to airlock emergency panel (9.95 - 14.65s) -> wait for [E]
            AddAnimClip(kimiTrack, walkLoop, "WalkStagger", 9.95, 4.70, 0.56f, 0.35, 0.30, 0.0);
            AddAnimClip(kimiTrack, idleLoop, "WaitAtPanel", 14.35, 0.65, 0.85f, 0.30, 0.20, 0.0);
            // Beat 3: Press emergency override button (14.85 - 16.65s) -> walk out through opening door (16.45 - 17.65s)
            AddAnimClip(kimiTrack, interactClip, "PressOverrideButton", 14.85, 1.80, 1.10f, 0.20, 0.25, 0.0);
            AddAnimClip(kimiTrack, walkLoop, "StepToDoorway", 16.45, 1.20, 0.90f, 0.25, 0.20, 0.0);
            // Beat 4: Stumble out onto grass -> longer exhausted kneel -> stand & look around
            AddAnimClip(kimiTrack, hitKnockback, "StumbleOut", 17.40, 1.00, 0.82f, 0.20, 0.25, 0.0);
            AddAnimClip(kimiTrack, crouchIdle, "KneelGrass", 18.15, 3.30, 0.78f, 0.25, 0.45, 0.0);
            AddAnimClip(kimiTrack, idleNo, "LookAround", 21.00, 3.10, 0.85f, 0.45, 0.35, 0.0);
            // Beat 5: Calm walk into PaperCraft meadow -> idle ready for gameplay
            AddAnimClip(kimiTrack, walkLoop, "WalkMeadow", 23.75, 2.95, 0.85f, 0.35, 0.30, 0.0);
            AddAnimClip(kimiTrack, idleLoop, "ReadyIdle", 26.40, 1.00, 1.00f, 0.30, 0.0, 0.0);

            // --- Track 5: Airlock Door Slide Track ---
            var doorTrack = timeline.CreateTrack<AnimationTrack>(null, "Airlock Door Slide");
            doorTrack.trackOffset = TrackOffset.ApplyTransformOffsets;
            director.SetGenericBinding(doorTrack, doorAnimator);
            var doorClip = doorTrack.CreateClip(doorSlideClip);
            doorClip.start = 0.0;
            doorClip.duration = 27.2;
            if (doorClip.asset is AnimationPlayableAsset doorAsset) doorAsset.removeStartOffset = false;

            // --- Track 6: Signals (Audio, Pause for [E], Shader Swap, PaperBacking, Complete) ---
            var sigReceiver = directorGo.GetComponent<SignalReceiver>();
            if (sigReceiver == null) sigReceiver = directorGo.AddComponent<SignalReceiver>();
            ClearSignalReactions(sigReceiver);

            var sigTrack = timeline.CreateTrack<SignalTrack>(null, "Cutscene Signals");
            director.SetGenericBinding(sigTrack, sigReceiver);

            SignalAsset sigSpark = CreateOrLoadSignal("Sig_SparkBurst");
            SignalAsset sigPauseDoor = CreateOrLoadSignal("Sig_PauseForDoor");
            SignalAsset sigDaylight = CreateOrLoadSignal("Sig_DaylightSwap");
            SignalAsset sigPaperOn = CreateOrLoadSignal("Sig_EnablePaperBacking");
            SignalAsset sigComplete = CreateOrLoadSignal("Sig_CutsceneComplete");

            EmitSignal(sigTrack, sigSpark, 4.50);
            EmitSignal(sigTrack, sigPauseDoor, 14.80);
            EmitSignal(sigTrack, sigDaylight, 17.20);
            EmitSignal(sigTrack, sigPaperOn, 23.40);
            EmitSignal(sigTrack, sigComplete, 27.00);

            BindSignal(sigReceiver, sigSpark, introController.OnSparkBurstSignal);
            BindSignal(sigReceiver, sigPauseDoor, introController.OnPauseForDoorSignal);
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
                VirtualCameras = new[] { vcam01, vcam02, vcam03, vcam04, vcam05 }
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
            Vector3 pDoorExitStep = car1.TransformPoint(new Vector3(1.42f, -1.62f, 0.95f));
            Vector3 pThreshold = new Vector3(3.30f, 13.32f, -15.20f);
            Vector3 pCollapse = new Vector3(5.20f, 13.32f, -15.18f);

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
            float yLookMeadow = UnwrapAngle(yLookTrain, 132f);
            float yFinal = UnwrapAngle(yLookMeadow, 90f);

            var posX = new AnimationCurve(
                Key(0.0f, pWake.x), Key(10.0f, pWake.x),
                Key(11.35f, pMid1.x), Key(12.10f, pMidPause.x), Key(12.60f, pMidPause.x),
                Key(13.65f, pMid2.x), Key(14.65f, pDoorStart.x), Key(16.45f, pDoorStart.x),
                Key(17.15f, pDoorExitStep.x), Key(17.85f, pThreshold.x), Key(18.60f, pCollapse.x),
                Key(23.85f, pCollapse.x), Key(26.60f, meadowStop.x), Key(27.2f, meadowStop.x));

            var posY = new AnimationCurve(
                Key(0.0f, pWake.y), Key(10.0f, pWake.y),
                Key(11.35f, pMid1.y), Key(12.10f, pMidPause.y), Key(12.60f, pMidPause.y),
                Key(13.65f, pMid2.y), Key(14.65f, pDoorStart.y), Key(16.45f, pDoorStart.y),
                Key(17.15f, pDoorExitStep.y), Key(17.85f, pThreshold.y), Key(18.60f, pCollapse.y),
                Key(23.85f, pCollapse.y), Key(26.60f, meadowStop.y), Key(27.2f, meadowStop.y));

            var posZ = new AnimationCurve(
                Key(0.0f, pWake.z), Key(10.0f, pWake.z),
                Key(11.35f, pMid1.z), Key(12.10f, pMidPause.z), Key(12.60f, pMidPause.z),
                Key(13.65f, pMid2.z), Key(14.65f, pDoorStart.z), Key(16.45f, pDoorStart.z),
                Key(17.15f, pDoorExitStep.z), Key(17.85f, pThreshold.z), Key(18.60f, pCollapse.z),
                Key(23.85f, pCollapse.z), Key(26.60f, meadowStop.z), Key(27.2f, meadowStop.z));

            var rotY = new AnimationCurve(
                Key(0.0f, y0), Key(9.6f, y0),
                Key(10.6f, yWalk), Key(13.8f, yWalk),
                Key(14.65f, yPanel), Key(16.40f, yPanel),
                Key(17.30f, yOut), Key(21.10f, yOut),
                Key(22.15f, yLookTrain), Key(23.25f, yLookMeadow),
                Key(24.05f, yFinal), Key(27.2f, yFinal));

            // Subtle dizzy torso sway during the staggered cabin walk (10.2 - 14.6s)
            var rotZ = new AnimationCurve(
                Key(0.0f, 0f), Key(10.1f, 0f),
                Key(11.2f, 5.2f), Key(12.2f, -5.8f),
                Key(12.9f, 3.6f), Key(13.8f, -4.4f),
                Key(14.6f, 0f), Key(27.2f, 0f));

            var zero = AnimationCurve.Constant(0f, 27.2f, 0f);

            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.x", posX);
            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.y", posY);
            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.z", posZ);
            clip.SetCurve(string.Empty, typeof(Transform), "localEulerAnglesRaw.x", zero);
            clip.SetCurve(string.Empty, typeof(Transform), "localEulerAnglesRaw.y", rotY);
            clip.SetCurve(string.Empty, typeof(Transform), "localEulerAnglesRaw.z", rotZ);

            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static AnimationClip BuildDoorSlideClip()
        {
            const string path = ClipsFolder + "/StrandedIntro_DoorSlide.anim";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var clip = new AnimationClip { name = "StrandedIntro_DoorSlide" };

            Vector3 closedPos = new Vector3(2.14f, -0.32f, 1.45f);
            Vector3 openPos = new Vector3(2.24f, -0.32f, 3.25f);
            Vector3 closedEuler = new Vector3(-2f, 4f, 2f);
            Vector3 openEuler = new Vector3(4f, 14f, -4f);

            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.x", new AnimationCurve(Key(0f, closedPos.x), Key(15.55f, closedPos.x), Key(17.25f, openPos.x), Key(27.2f, openPos.x)));
            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.y", new AnimationCurve(Key(0f, closedPos.y), Key(27.2f, closedPos.y)));
            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.z", new AnimationCurve(Key(0f, closedPos.z), Key(15.55f, closedPos.z), Key(16.05f, closedPos.z + 0.45f), Key(17.25f, openPos.z), Key(27.2f, openPos.z)));

            clip.SetCurve(string.Empty, typeof(Transform), "localEulerAnglesRaw.x", new AnimationCurve(Key(0f, closedEuler.x), Key(15.55f, closedEuler.x), Key(17.25f, openEuler.x), Key(27.2f, openEuler.x)));
            clip.SetCurve(string.Empty, typeof(Transform), "localEulerAnglesRaw.y", new AnimationCurve(Key(0f, closedEuler.y), Key(15.55f, closedEuler.y), Key(17.25f, openEuler.y), Key(27.2f, openEuler.y)));
            clip.SetCurve(string.Empty, typeof(Transform), "localEulerAnglesRaw.z", new AnimationCurve(Key(0f, closedEuler.z), Key(15.55f, closedEuler.z), Key(17.25f, openEuler.z), Key(27.2f, openEuler.z)));

            AssetDatabase.CreateAsset(clip, path);
            return clip;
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
