#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    /// (Assets/Timelines/StrandedTrainIntro.playable), its Virtual Cameras, animation clips, and SignalAssets.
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
        private const float TurnToExitStart = SparkTime + 4.2f;
        private const float StaggerStart = SparkTime + 5.9f;
        private const float StaggerEnd = WaitStart - 0.65f;
        private const float WaitStart = StrandedTrainIntroController.WaitLoopStart;
        private const float WaitEnd = StrandedTrainIntroController.WaitLoopEnd;
        private const float JamTime = 21.25f;
        private const float StepBack1Start = JamTime + 0.45f;
        private const float Ram1Time = 24.15f;
        private const float StepBack2Start = Ram1Time + 3.75f;
        private const float Ram2Time = 29.40f;
        private const float StepBack3Start = Ram2Time + 1.60f;
        private const float BurstTime = 32.85f;
        private const float LandTime = BurstTime + 0.68f;
        private const float WalkToDoorStart = BurstTime + 7.45f;
        private const float WalkBackStart = BurstTime + 11.50f;
        private const float EndTime = 46.80f;
        /// <summary>From standing still to hitting the door.</summary>
        private const float ChargeSeconds = 0.53f;
        /// <summary>From hitting the door in vain to lying on the floor.</summary>
        private const float ThrownSeconds = 0.45f;
        private const float RecoilSeconds = 0.28f;
        /// <summary>From touching the grass to lying still on it.</summary>
        private const float LandingSlideSeconds = 0.30f;
        private const float DoorFlightSeconds = 1.15f;

        // Camera changes.
        private const float ButtonShotTime = StaggerEnd - 0.35f;
        private const float PullBackStart = JamTime + 0.35f;
        private const float PullBackSeconds = 1.3f;
        private const float BentDoorShotStart = Ram2Time + 0.60f;
        private const float BentDoorShotEnd = StepBack3Start - 0.10f;

        // Moments of a walk loop, from 0 to 1. Clips that meet at such a moment have the same pose there, so no foot slides.
        private const float RightFootUp = 0.25f;
        private const float LeftFootUp = 0.75f;
        /// <summary>The left foot stands in front, like in the idle and kneeling poses.</summary>
        private const float LeftFootAhead = 0.90f;
        // The same pose in the walk backwards, before the left foot goes back and after it. Kimi kneels with the feet farther apart.
        private const float BackStepStart = 0.85f;
        private const float BackStepEnd = 0.11f;
        private const float BackStepFromKneeling = 0.03f;
        // The run-up ends with the left foot swinging forward, because it is the front foot of the ram.
        private const float ChargeStepStart = 0.41f;
        private const float ChargeStepEnd = 0.71f;

        // Places and directions inside the carriage, local to it. 90 degrees looks straight at the door.
        private const float CabinFloorY = -1.62f;
        private const float ExitYaw = 25f;
        private const float ArriveYaw = 64f;
        private const float PanelYaw = 121f;
        private const float DoorYaw = 90f;
        private static readonly Vector3 WakePlace = new Vector3(-0.12f, CabinFloorY, -1.70f);
        /// <summary>Kimi's left hand reaches the emergency button from here, leaning forward by <see cref="PressLean"/>.</summary>
        private static readonly Vector3 PanelPlace = new Vector3(1.02f, CabinFloorY, 0.39f);
        private const float PressLean = 12f;
        private static readonly Vector3 RunUpPlace = new Vector3(-0.30f, CabinFloorY, 1.45f);
        /// <summary>Kimi's arms and cap touch the door here. Any closer and the body goes through it.</summary>
        private static readonly Vector3 ImpactPlace = new Vector3(1.28f, CabinFloorY, 1.50f);
        private static readonly Vector3 KnockedDownPlace = new Vector3(0.15f, CabinFloorY, 1.45f);
        private static readonly Vector3 KneelPlace = new Vector3(0.85f, CabinFloorY, 1.47f);

        private static readonly Vector3 LandingPlace = new Vector3(5.20f, 13.32f, -15.18f);
        private static readonly Vector3 DoorInspectPlace = new Vector3(7.15f, 13.32f, -16.60f);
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
            Vector3 overheadStart = carriageRoot.TransformPoint(new Vector3(0.25f, 1.05f, -0.98f));
            Vector3 overheadEnd = carriageRoot.TransformPoint(new Vector3(0.05f, 0.80f, -0.88f));
            Vector3 overheadFocus = carriageRoot.TransformPoint(new Vector3(-0.12f, -1.62f, -0.93f));
            Quaternion overheadStartRot = Quaternion.LookRotation(overheadFocus - overheadStart, Quaternion.AngleAxis(24f, Vector3.up) * headward);
            Quaternion overheadEndRot = Quaternion.LookRotation(overheadFocus - overheadEnd, Quaternion.AngleAxis(8f, Vector3.up) * headward);
            CinemachineCamera vcamOverhead = CreateVcam(rigRoot, "VCam_01_Overhead", overheadStart, overheadStartRot, 66f, mildNoise, 0.10f, 0.6f);
            var overheadAnim = vcamOverhead.gameObject.AddComponent<Animator>();

            // FPP lying on the cockpit floor looking straight up at the flickering ceiling lights while blinking awake
            Vector3 fppPos = carriageRoot.TransformPoint(new Vector3(-0.12f, -1.40f, -1.52f));
            Vector3 fppLookUp = carriageRoot.TransformPoint(new Vector3(-0.08f, 1.35f, -1.95f));
            Quaternion fppRot = Quaternion.LookRotation((fppLookUp - fppPos).normalized, -carriageRoot.TransformDirection(Vector3.forward));
            CinemachineCamera vcamFppBlink = CreateVcam(rigRoot, "VCam_01b_FppCeilingBlink", fppPos, fppRot, 66f, mildNoise, 0.18f, 0.55f);

            CinemachineCamera vcamWake = CreateVcam(rigRoot, "VCam_02_WakeUp",
                carriageRoot.TransformPoint(new Vector3(1.30f, -0.30f, 1.05f)), Quaternion.identity, 50f, mildNoise, 0.14f, 0.7f);
            Aim(vcamWake, focus, new Vector2(0.06f, -0.04f), 0.9f);

            CinemachineCamera vcamWalk = CreateVcam(rigRoot, "VCam_03_StaggerWalk",
                carriageRoot.TransformPoint(new Vector3(-1.20f, -0.35f, 2.35f)), Quaternion.identity, 51f, mildNoise, 0.16f, 0.8f);
            Aim(vcamWalk, focus, new Vector2(-0.08f, -0.03f), 0.5f);

            // From here on the camera stays on this side of Kimi, so the door is always on the right of the picture.
            CinemachineCamera vcamButton = CreateCabinVcam(rigRoot, "VCam_04_ButtonPress", carriageRoot,
                new Vector3(-0.80f, -0.95f, -1.50f), new Vector3(1.40f, -0.35f, 0.25f), 46f, mildNoise, 0.10f, 0.6f);
            // Wide enough for the whole run-up, and for Kimi lying on the floor.
            CinemachineCamera vcamRam = CreateCabinVcam(rigRoot, "VCam_04b_RamWide", carriageRoot,
                new Vector3(-1.50f, -0.85f, -2.05f), new Vector3(0.72f, -0.64f, 1.35f), 46f, mildNoise, 0.14f, 0.8f);
            // Over the shoulder of the kneeling Kimi: sky and grass behind the bent door.
            CinemachineCamera vcamBentDoor = CreateCabinVcam(rigRoot, "VCam_04c_BentDoor", carriageRoot,
                new Vector3(-0.70f, -0.70f, 0.10f), new Vector3(2.00f, -0.50f, 1.05f), 36f, mildNoise, 0.12f, 0.7f);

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
            Vector3 pWake = carriageRoot.TransformPoint(WakePlace);
            Vector3 lookConsole = carriageRoot.TransformPoint(new Vector3(-0.35f, -1.62f, -3.50f)) - pWake;
            lookConsole.y = 0f;
            float yawWake = Quaternion.LookRotation(lookConsole.normalized, Vector3.up).eulerAngles.y;
            anchorGo.transform.SetPositionAndRotation(pWake, Quaternion.Euler(0f, yawWake, 0f));

            var routes = new KimiRoutes(carriageRoot, meadowPlayerStop);
            AnimationClip playerPathClip = BuildPlayerPathClip(carriageRoot, routes, out IReadOnlyList<(float start, float end)> moves);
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
            AddShot(cmTrack, director, vcamWake, "02 Wake Up", SparkTime, StaggerStart - SparkTime, 0.0, 0.0);
            AddShot(cmTrack, director, vcamWalk, "03 Stagger Walk", StaggerStart, ButtonShotTime - StaggerStart, 0.0, 0.0);
            AddShot(cmTrack, director, vcamButton, "04 Button, Jam", ButtonShotTime, PullBackStart + PullBackSeconds - ButtonShotTime, 0.0, PullBackSeconds);
            AddShot(cmTrack, director, vcamRam, "04b Ram 1 + 2", PullBackStart, BentDoorShotStart - PullBackStart, PullBackSeconds, 0.0);
            AddShot(cmTrack, director, vcamBentDoor, "04c Bent Door", BentDoorShotStart, BentDoorShotEnd - BentDoorShotStart, 0.0, 0.0);
            AddShot(cmTrack, director, vcamRam, "04b Ram 3", BentDoorShotEnd, BurstTime - BentDoorShotEnd, 0.0, 0.0);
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
            AnimationClip run = LoadClip(Ual1FbxPath, "Armature|Jog_Fwd_Loop");
            AnimationClip interactClip = LoadClip(Ual1FbxPath, "Armature|Interact");
            AnimationClip knockedOut = LoadClip(Ual1FbxPath, "Armature|Death01");
            AnimationClip dizzyIdle = LoadClip(Ual2FbxPath, "Armature|Zombie_Idle_Loop");
            AnimationClip dizzyWalk = LoadClip(Ual2FbxPath, "Armature|Zombie_Walk_Fwd_Loop");
            AnimationClip ram = LoadClip(Ual2FbxPath, "Armature|Shield_Dash");
            AnimationClip hitKnockback = LoadClip(Ual2FbxPath, "Armature|Hit_Knockback");
            AnimationClip hitHead = LoadClip(Ual1FbxPath, "Armature|Hit_Head");
            AnimationClip hitStagger = LoadClip(Ual2FbxPath, "Armature|Idle_Shield_Break");
            AnimationClip jumpLand = LoadClip(Ual1FbxPath, "Armature|Jump_Land");
            AnimationClip kneelInspect = LoadClip(Ual1FbxPath, "Armature|Fixing_Kneeling");
            AnimationClip crouchIdle = LoadClip(Ual1FbxPath, "Armature|Crouch_Idle_Loop");
            AnimationClip idleNo = LoadClip(Ual2FbxPath, "Armature|Idle_No_Loop");
            // The library has no steps backwards and no steps on the spot, so these are made from its walks.
            AnimationClip walkBackwards = BuildStepClip(walkLoop, "StrandedIntro_WalkBackwards", SampleBackwards);
            AnimationClip stepOnSpot = BuildStepClip(walkLoop, "StrandedIntro_StepOnSpot", SampleOnSpot);
            AnimationClip dizzyOnSpot = BuildStepClip(dizzyWalk, "StrandedIntro_DizzyOnSpot", SampleOnSpot);

            var steps = new List<(TimelineClip clip, float from, float to)>();

            TimelineClip Play(AnimationClip clip, string label, double start, double end, double speed, double clipIn = 0.0)
            {
                return AddAnimClip(kimiTrack, clip, label, start, end - start, (float)speed, clipIn);
            }

            // Plays a walk loop from one of its moments to another. One round of the loop is two steps.
            void PlaySteps(AnimationClip clip, string label, double start, double end, float from, float to)
            {
                TimelineClip step = Play(clip, label, start, end, 1.0);
                if (step != null) steps.Add((step, from, to));
            }

            void PlayCharge(int attempt, double hitTime, double ramEnd)
            {
                Play(idleLoop, "Brace" + attempt, hitTime - 0.90, hitTime - 0.43, 1.0);
                PlaySteps(run, "Charge" + attempt, hitTime - 0.58, hitTime - 0.13, ChargeStepStart, ChargeStepEnd);
                Play(ram, "RamDoor" + attempt, hitTime - 0.25, ramEnd, 0.9, 0.10);
            }

            // Beat 1: Knocked out on the floor. The switch to the wake-up pose is hidden by the camera cut at SparkTime.
            Play(knockedOut, "KnockedOut", 0.00, SparkTime, 0.05, 2.1);
            // Push up -> catch breath on one knee -> stand hunched and dizzy -> turn around with small steps
            Play(layToIdle, "PushUp", SparkTime, SparkTime + 2.40, 0.40);
            Play(crouchIdle, "KneelDazed", SparkTime + 1.80, SparkTime + 3.70, 0.80);
            Play(dizzyIdle, "StandDizzy", SparkTime + 3.00, TurnToExitStart + 0.35, 0.75);
            PlaySteps(dizzyOnSpot, "TurnToExit", TurnToExitStart, StaggerStart + 0.25, LeftFootUp, LeftFootUp + 2f);
            // Beat 2: Stagger to the airlock emergency panel -> breathe there until the player presses [E]
            PlaySteps(dizzyWalk, "Stagger", StaggerStart - 0.05, StaggerEnd + 0.10, LeftFootUp, RightFootUp + 2f);
            PlaySteps(stepOnSpot, "TurnToPanel", StaggerEnd - 0.15, WaitStart - 0.10, RightFootUp, LeftFootUp);
            Play(idleLoop, "WaitAtPanel", WaitStart - 0.35, WaitEnd + 0.10, 1.0);
            // Beat 3: Press button -> door jams with a bang -> 3 escalating ram attempts!
            Play(interactClip, "PressOverrideButton", WaitEnd - 0.15, JamTime + 0.20, 1.15);
            Play(hitHead, "Flinch", JamTime - 0.02, JamTime + 0.55, 0.8);
            // Ram #1: bounces off heavy metal door -> single unbroken slow LayToIdle (zero mid-clip pops!)
            PlaySteps(walkBackwards, "StepBack1", StepBack1Start - 0.15, Ram1Time - 0.70, BackStepStart, BackStepEnd + 2f);
            PlayCharge(1, Ram1Time, Ram1Time + 0.10);
            Play(hitKnockback, "Recoil1", Ram1Time + 0.02, Ram1Time + 0.90, 0.92);
            Play(layToIdle, "UnbrokenRise1", Ram1Time + 0.60, StepBack2Start + 0.20, 0.47);
            // Ram #2: bends frame outward -> standing recoil (never lies down!) -> drops to one knee
            PlaySteps(walkBackwards, "StepBack2", StepBack2Start - 0.05, Ram2Time - 0.70, BackStepStart, BackStepEnd + 1f);
            PlayCharge(2, Ram2Time, Ram2Time + 0.10);
            Play(hitStagger, "Recoil2", Ram2Time + 0.02, Ram2Time + 0.70, 0.9, 0.10);
            Play(crouchIdle, "KneelRecover2", Ram2Time + 0.40, StepBack3Start + 0.15, 0.72);
            // Ram #3: final desperate charge -> rips door off its frame!
            PlaySteps(walkBackwards, "StepBack3", StepBack3Start - 0.15, BurstTime - 0.70, BackStepFromKneeling, BackStepStart);
            PlayCharge(3, BurstTime, BurstTime + 0.55);

            // Beat 4: Fall FORWARD ("tersungkur ke depan") onto grass -> hands down -> single unbroken slow rise!
            Play(jumpLand, "ForwardLand", BurstTime + 0.33, BurstTime + 1.07, 0.85);
            Play(kneelInspect, "TersungkurForward", BurstTime + 0.80, BurstTime + 4.75, 0.96, 1.25);
            PlaySteps(stepOnSpot, "TurnToTrain", BurstTime + 4.50, BurstTime + 5.65, LeftFootUp, LeftFootUp + 1f);
            Play(idleNo, "LookAround", BurstTime + 5.35, WalkToDoorStart - 0.55, 0.90);

            // Beat 5: Inspect the torn-off door -> walk back -> ready for gameplay
            double atDoor = WalkToDoorStart + routes.ToDoor.Seconds;
            double atStop = WalkBackStart + routes.FromDoor.Seconds;
            PlaySteps(stepOnSpot, "TurnToDoor", WalkToDoorStart - 0.85, WalkToDoorStart + 0.15, RightFootUp, RightFootUp + 1f);
            PlaySteps(walkLoop, "WalkToDoor", WalkToDoorStart - 0.10, atDoor + 0.15, RightFootUp, LeftFootAhead + 1f);
            Play(kneelInspect, "InspectDoor", atDoor - 0.15, WalkBackStart - 0.50, 2.4);
            PlaySteps(stepOnSpot, "TurnBack", WalkBackStart - 0.80, WalkBackStart + 0.15, LeftFootUp, LeftFootUp + 1f);
            PlaySteps(walkLoop, "WalkBack", WalkBackStart - 0.10, atStop + 0.10, LeftFootUp, LeftFootUp + 1f);
            PlaySteps(stepOnSpot, "TurnForward", atStop - 0.10, atStop + 0.65, LeftFootUp, RightFootUp + 1f);
            Play(idleLoop, "ReadyIdle", atStop + 0.40, EndTime, 1.0);
            BlendOverlaps(kimiTrack);
            foreach ((TimelineClip clip, float from, float to) in steps) FitSteps(clip, from, to);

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

            FitPathToGround(director, player, anchorGo.transform, jammedDoorLeaf, carriageRoot, playerPathClip, moves);

            EditorUtility.SetDirty(playerPathClip);
            EditorUtility.SetDirty(timeline);
            EditorUtility.SetDirty(director);
            EditorUtility.SetDirty(sigReceiver);
            AssetDatabase.SaveAssets();

            return new TimelineRigResult
            {
                Director = director,
                PlayerAnchor = anchorGo.transform,
                VirtualCameras = new[] { vcamOverhead, vcamFppBlink, vcamWake, vcamWalk, vcamButton, vcamRam, vcamBentDoor, vcamBurst, vcamMeadow, vcamGameplay },
                DoorScraps = doorScraps,
                DoorRestLocalPosition = carriageRoot.InverseTransformPoint(DoorRest.position),
                DoorRestLocalEuler = (Quaternion.Inverse(carriageRoot.rotation) * DoorRest.rotation).eulerAngles
            };
        }

        /// <summary>The walks of the cutscene. A route should be about as long as the steps of its walk clip.</summary>
        private sealed class KimiRoutes
        {
            private const float EaseSeconds = 0.35f;

            public readonly WalkRoute ToPanel;
            public readonly WalkRoute StepBack1;
            public readonly WalkRoute StepBack2;
            public readonly WalkRoute StepBack3;
            public readonly WalkRoute ToDoor;
            public readonly WalkRoute FromDoor;

            public KimiRoutes(Transform car1, Vector3 meadowStop)
            {
                Vector3 awayFromDoor = -CabinDirection(car1, DoorYaw);
                Vector3 runUp = car1.TransformPoint(RunUpPlace);
                ToPanel = new WalkRoute(
                    car1.TransformPoint(WakePlace), CabinDirection(car1, ExitYaw),
                    car1.TransformPoint(PanelPlace), CabinDirection(car1, ArriveYaw), StaggerEnd - StaggerStart, EaseSeconds);
                StepBack1 = new WalkRoute(
                    car1.TransformPoint(PanelPlace), -CabinDirection(car1, PanelYaw), runUp, awayFromDoor, 1.70f, EaseSeconds);
                StepBack2 = new WalkRoute(
                    car1.TransformPoint(KnockedDownPlace), awayFromDoor, runUp, awayFromDoor, 0.75f, EaseSeconds);
                StepBack3 = new WalkRoute(
                    car1.TransformPoint(KneelPlace), awayFromDoor, runUp, awayFromDoor, 1.15f, EaseSeconds);

                Vector3 toDoor = DoorInspectPlace - LandingPlace;
                ToDoor = new WalkRoute(LandingPlace, toDoor, DoorInspectPlace, toDoor, 2.20f, EaseSeconds);
                Vector3 toStop = meadowStop - DoorInspectPlace;
                FromDoor = new WalkRoute(DoorInspectPlace, toStop, meadowStop, toStop, 1.60f, EaseSeconds);
            }
        }

        /// <summary>Records where Kimi stands and which way Kimi faces. Every move starts where the previous one ended.</summary>
        private sealed class AnchorPath
        {
            private const float WalkKeysPerSecond = 10f;
            /// <summary>Speed at the moment of an impact, compared with the average speed of that move.</summary>
            private const float ImpactPace = 1.8f;
            private const float SlopeSeconds = 0.02f;

            private readonly List<Keyframe>[] _placeKeys = { new List<Keyframe>(), new List<Keyframe>(), new List<Keyframe>() };
            private readonly List<Keyframe> _yawKeys = new List<Keyframe>();
            private readonly List<(float start, float end)> _moves = new List<(float, float)>();
            private Vector3 _place;
            private float _yaw;

            public AnchorPath(Vector3 place, float yaw)
            {
                _place = place;
                _yaw = yaw;
                AddPlace(0f, Vector3.zero, Vector3.zero);
                AddKey(_yawKeys, 0f, yaw, 0f, 0f);
            }

            public AnimationCurve Yaw => new AnimationCurve(_yawKeys.ToArray());

            /// <summary>When Kimi goes from one place to another. In between, Kimi stays or turns on the spot.</summary>
            public IReadOnlyList<(float start, float end)> Moves => _moves;

            public AnimationCurve PlaceCurve(int axis)
            {
                return new AnimationCurve(_placeKeys[axis].ToArray());
            }

            public void TurnTo(float yaw, float start, float end)
            {
                AddKey(_yawKeys, start, _yaw, 0f, 0f);
                _yaw = UnwrapAngle(_yaw, yaw);
                AddKey(_yawKeys, end, _yaw, 0f, 0f);
            }

            public void Walk(WalkRoute route, float start, bool isBackwards = false)
            {
                float YawAt(float time)
                {
                    Vector3 direction = route.DirectionAt(time);
                    return UnwrapAngle(_yaw, YawOf(isBackwards ? -direction : direction));
                }

                _moves.Add((start, start + route.Seconds));
                int steps = Mathf.CeilToInt(route.Seconds * WalkKeysPerSecond);
                for (int i = 0; i <= steps; i++)
                {
                    float time = route.Seconds * i / steps;
                    Vector3 velocity = route.DirectionAt(time) * route.SpeedAt(time);
                    _place = route.PositionAt(time);
                    AddPlace(start + time, velocity, velocity);
                    float slope = (YawAt(time + SlopeSeconds) - YawAt(time - SlopeSeconds)) / (2f * SlopeSeconds);
                    _yaw = YawAt(time);
                    AddKey(_yawKeys, start + time, _yaw, slope, slope);
                }
            }

            /// <summary>Starts from standing still and is fastest at the end.</summary>
            public void ChargeTo(Vector3 place, float start, float end)
            {
                MoveTo(place, start, end, Vector3.zero, (place - _place) * (ImpactPace / (end - start)));
            }

            /// <summary>Is fastest at the start and slides to a stop.</summary>
            public void BounceTo(Vector3 place, float start, float end)
            {
                MoveTo(place, start, end, (place - _place) * (ImpactPace / (end - start)), Vector3.zero);
            }

            /// <summary>Like <see cref="BounceTo"/>, but as the last part of the move before it.</summary>
            public void SlideOnTo(Vector3 place, float end)
            {
                (float start, float slideStart) = _moves[_moves.Count - 1];
                BounceTo(place, slideStart, end);
                _moves.RemoveAt(_moves.Count - 1);
                _moves[_moves.Count - 1] = (start, end);
            }

            public void MoveTo(Vector3 place, float start, float end, Vector3 startVelocity, Vector3 endVelocity)
            {
                _moves.Add((start, end));
                AddPlace(start, Vector3.zero, startVelocity);
                _place = place;
                AddPlace(end, endVelocity, Vector3.zero);
            }

            private void AddPlace(float time, Vector3 velocityIn, Vector3 velocityOut)
            {
                for (int axis = 0; axis < _placeKeys.Length; axis++)
                {
                    AddKey(_placeKeys[axis], time, _place[axis], velocityIn[axis], velocityOut[axis]);
                }
            }

            /// <summary>A move that starts on the last key only changes how the curve leaves that key.</summary>
            private static void AddKey(List<Keyframe> keys, float time, float value, float slopeIn, float slopeOut)
            {
                int last = keys.Count - 1;
                if (last >= 0 && Mathf.Abs(keys[last].time - time) < 0.001f)
                {
                    Keyframe key = keys[last];
                    key.outTangent = slopeOut;
                    keys[last] = key;
                    return;
                }

                keys.Add(new Keyframe(time, value, slopeIn, slopeOut));
            }
        }

        private static AnimationClip BuildPlayerPathClip(
            Transform car1, KimiRoutes routes, out IReadOnlyList<(float start, float end)> moves)
        {
            const string path = ClipsFolder + "/StrandedIntro_PlayerPath.anim";
            const float LookAtTrainYaw = 20f;
            const float LandedYaw = 92f;
            const float GameplayYaw = 90f;
            const float LandingSlide = 0.35f;
            const float HopSpeed = 1.8f;
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var clip = new AnimationClip { name = "StrandedIntro_PlayerPath" };

            Vector3 pWake = car1.TransformPoint(WakePlace);
            Vector3 pImpact = car1.TransformPoint(ImpactPlace);
            Vector3 lookConsole = car1.TransformPoint(new Vector3(-0.35f, -1.62f, -3.50f)) - pWake;
            lookConsole.y = 0f;
            float doorYaw = YawOf(CabinDirection(car1, DoorYaw));

            // Wake up -> turn around -> stagger to the panel
            var kimi = new AnchorPath(pWake, YawOf(lookConsole));
            kimi.TurnTo(YawOf(routes.ToPanel.DirectionAt(0f)), TurnToExitStart + 0.10f, StaggerStart);
            kimi.Walk(routes.ToPanel, StaggerStart);
            kimi.TurnTo(YawOf(CabinDirection(car1, PanelYaw)), StaggerEnd, WaitStart - 0.15f);
            // Ram #1: step back -> charge -> knocked onto the floor -> stay in place while getting up
            kimi.Walk(routes.StepBack1, StepBack1Start, true);
            kimi.ChargeTo(pImpact, Ram1Time - ChargeSeconds, Ram1Time);
            kimi.BounceTo(car1.TransformPoint(KnockedDownPlace), Ram1Time, Ram1Time + ThrownSeconds);
            // Ram #2: step back -> charge -> recoil to one knee
            kimi.Walk(routes.StepBack2, StepBack2Start, true);
            kimi.ChargeTo(pImpact, Ram2Time - ChargeSeconds, Ram2Time);
            kimi.BounceTo(car1.TransformPoint(KneelPlace), Ram2Time, Ram2Time + RecoilSeconds);
            // Ram #3: final run-up -> burst FORWARD through the doorway and slide over the grass
            kimi.Walk(routes.StepBack3, StepBack3Start, true);
            kimi.ChargeTo(pImpact, BurstTime - ChargeSeconds, BurstTime);
            Vector3 flight = LandingPlace - pImpact;
            flight.y = 0f;
            Vector3 touchDown = LandingPlace - flight.normalized * LandingSlide;
            Vector3 flightVelocity = (touchDown - pImpact) / (LandTime - BurstTime);
            flightVelocity.y = HopSpeed;
            Vector3 fallVelocity = flightVelocity + Physics.gravity * (LandTime - BurstTime);
            kimi.TurnTo(LandedYaw, BurstTime, LandTime);
            kimi.MoveTo(touchDown, BurstTime, LandTime, flightVelocity, fallVelocity);
            kimi.SlideOnTo(LandingPlace, LandTime + LandingSlideSeconds);
            // Look around -> walk to the torn-off door -> walk back
            float atDoor = WalkToDoorStart + routes.ToDoor.Seconds;
            float atStop = WalkBackStart + routes.FromDoor.Seconds;
            kimi.TurnTo(LookAtTrainYaw, BurstTime + 4.75f, BurstTime + 5.50f);
            kimi.TurnTo(YawOf(routes.ToDoor.DirectionAt(0f)), WalkToDoorStart - 0.75f, WalkToDoorStart);
            kimi.Walk(routes.ToDoor, WalkToDoorStart);
            kimi.TurnTo(YawOf(DoorRest.position - DoorInspectPlace), atDoor, atDoor + 0.35f);
            kimi.TurnTo(YawOf(routes.FromDoor.DirectionAt(0f)), WalkBackStart - 0.60f, WalkBackStart);
            kimi.Walk(routes.FromDoor, WalkBackStart);
            kimi.TurnTo(GameplayYaw, atStop, atStop + 0.55f);
            moves = kimi.Moves;

            // Kimi lies along the tilted floor and straightens up while standing.
            Vector3 lyingTilt = Quaternion.LookRotation(Vector3.ProjectOnPlane(lookConsole, car1.up), car1.up).eulerAngles;
            float standing = SparkTime + 3.2f;
            // Forward torso pitch (+X) right as Kimi lands onto the grass ("tersungkur ke depan"), returning upright as she stands
            var rotX = new AnimationCurve(
                Key(0f, UnwrapAngle(0f, lyingTilt.x)), Key(SparkTime + 0.8f, UnwrapAngle(0f, lyingTilt.x)), Key(standing, 0f),
                Key(WaitEnd + 0.05f, 0f), Key(JamTime - 0.40f, PressLean), Key(JamTime - 0.05f, PressLean), Key(JamTime + 0.35f, 0f),
                Key(BurstTime + 0.35f, 0f), Key(BurstTime + 0.78f, 18f), Key(BurstTime + 2.30f, 10f),
                Key(BurstTime + 4.30f, 0f), Key(EndTime, 0f));
            var rotZ = new AnimationCurve(
                Key(0f, UnwrapAngle(0f, lyingTilt.z)), Key(SparkTime + 0.8f, UnwrapAngle(0f, lyingTilt.z)), Key(standing, 0f), Key(EndTime, 0f));

            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.x", kimi.PlaceCurve(0));
            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.y", kimi.PlaceCurve(1));
            clip.SetCurve(string.Empty, typeof(Transform), "localPosition.z", kimi.PlaceCurve(2));
            clip.SetCurve(string.Empty, typeof(Transform), "localEulerAnglesRaw.x", rotX);
            clip.SetCurve(string.Empty, typeof(Transform), "localEulerAnglesRaw.y", kimi.Yaw);
            clip.SetCurve(string.Empty, typeof(Transform), "localEulerAnglesRaw.z", rotZ);

            // The cameras aim at Kimi's body: low while lying down, chest-high once standing.
            float upright = SparkTime + 3.6f;
            clip.SetCurve("KimiFocus", typeof(Transform), "localPosition.x", AnimationCurve.Constant(0f, EndTime, 0f));
            clip.SetCurve("KimiFocus", typeof(Transform), "localPosition.y", new AnimationCurve(
                Key(0f, 0.25f), Key(SparkTime, 0.25f), Key(upright, 1.05f), Key(EndTime, 1.05f)));
            clip.SetCurve("KimiFocus", typeof(Transform), "localPosition.z", new AnimationCurve(
                Key(0f, -0.45f), Key(SparkTime, -0.45f), Key(upright, 0f), Key(EndTime, 0f)));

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

        /// <summary>How Kimi's body touches the ground at one moment of the cutscene.</summary>
        private struct Footing
        {
            public Vector3 Anchor;
            /// <summary>How far Kimi must go up (or down) to touch the ground.</summary>
            public float Lift;
            /// <summary>How far the feet on the ground slid since the moment before.</summary>
            public Vector3 Slide;
        }

        private static bool IsFlying(float time)
        {
            return time >= BurstTime && time < LandTime;
        }

        /// <summary>Kimi runs, is thrown, or slides here. Everywhere else a foot on the ground must stay where it is.</summary>
        private static bool IsSlidingAllowed(float time)
        {
            bool isIn(float start, float end) => time >= start && time <= end;
            return isIn(Ram1Time - ChargeSeconds, Ram1Time + ThrownSeconds)
                || isIn(Ram2Time - ChargeSeconds, Ram2Time + RecoilSeconds)
                || isIn(BurstTime - ChargeSeconds, LandTime + LandingSlideSeconds);
        }

        /// <summary>
        /// The animation clips are made for another body: Kimi's back, hands and knees sink into the ground, and the feet slide.
        /// So this moves the path a little up or down, and lets the feet on the ground lead the way.
        /// </summary>
        private static void FitPathToGround(
            PlayableDirector director, PlayerController player, Transform anchor, Transform door, Transform car1,
            AnimationClip pathClip, IReadOnlyList<(float start, float end)> moves)
        {
            const float StepSeconds = 1f / 30f;
            const float Tolerance = 0.002f;
            string[] names = { "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z" };
            if (player == null) return;

            Footing[] footings = MeasureFootings(director, player, anchor, door, car1, StepSeconds);
            Vector3[] detours = FollowFeet(footings, moves, StepSeconds);
            EditorCurveBinding[] bindings = System.Array.ConvertAll(
                names, name => EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), name));
            var samples = new float[bindings.Length][];
            for (int axis = 0; axis < samples.Length; axis++)
            {
                AnimationCurve planned = AnimationUtility.GetEditorCurve(pathClip, bindings[axis]);
                samples[axis] = new float[footings.Length];
                for (int i = 0; i < footings.Length; i++)
                {
                    Vector3 move = detours[i] + Vector3.up * SmoothLift(footings, i, StepSeconds);
                    samples[axis][i] = planned.Evaluate(i * StepSeconds) + move[axis];
                }
            }

            AnimationCurve[] fitted = CurvesThrough(samples, StepSeconds, Tolerance);
            for (int axis = 0; axis < fitted.Length; axis++) AnimationUtility.SetEditorCurve(pathClip, bindings[axis], fitted[axis]);
        }

        /// <summary>
        /// How far the feet lead Kimi away from the planned path. The detour made until the next move is taken back little by
        /// little during this move, so every move starts at its planned place, and so does the player after the cutscene.
        /// </summary>
        private static Vector3[] FollowFeet(Footing[] footings, IReadOnlyList<(float start, float end)> moves, float stepSeconds)
        {
            int last = footings.Length - 1;
            var detours = new Vector3[footings.Length];
            var walked = new float[footings.Length];
            for (int i = 1; i <= last; i++)
            {
                detours[i] = detours[i - 1] - footings[i].Slide;
                walked[i] = walked[i - 1] + Vector3.Distance(footings[i - 1].Anchor, footings[i].Anchor);
            }

            int StepAt(float time) => Mathf.Min(Mathf.RoundToInt(time / stepSeconds), last);
            for (int m = 0; m < moves.Count; m++)
            {
                int start = StepAt(moves[m].start);
                int end = StepAt(moves[m].end);
                Vector3 rest = detours[m + 1 < moves.Count ? StepAt(moves[m + 1].start) : last];
                for (int i = start + 1; i <= last; i++)
                {
                    detours[i] -= rest * Mathf.InverseLerp(walked[start], walked[end], walked[i]);
                }
            }

            return detours;
        }

        /// <summary>Largest lift nearby, then averaged: never too low, and no jitter.</summary>
        private static float SmoothLift(Footing[] footings, int index, float stepSeconds)
        {
            const int SmoothSteps = 1;
            float time = index * stepSeconds;
            if (IsFlying(time)) return 0f;

            // The cabin and the meadow have their own ground, so this never looks across the flight between them.
            float LiftAt(int near)
            {
                near = Mathf.Clamp(near, 0, footings.Length - 1);
                float nearTime = near * stepSeconds;
                bool isSameGround = !IsFlying(nearTime) && (nearTime < BurstTime) == (time < BurstTime);
                return footings[isSameGround ? near : index].Lift;
            }

            float sum = 0f;
            for (int a = -SmoothSteps; a <= SmoothSteps; a++)
            {
                float highest = float.MinValue;
                for (int b = -SmoothSteps; b <= SmoothSteps; b++) highest = Mathf.Max(highest, LiftAt(index + a + b));
                sum += highest;
            }

            return sum / (2 * SmoothSteps + 1);
        }

        /// <summary>Plays the cutscene once in the editor and measures every pose of Kimi's body.</summary>
        private static Footing[] MeasureFootings(
            PlayableDirector director, PlayerController player, Transform anchor, Transform door, Transform car1, float stepSeconds)
        {
            // Evaluating the Timeline poses the scene, so remember everything it touches.
            var saved = new List<(Transform part, Vector3 position, Quaternion rotation, Vector3 scale)>();
            foreach (Transform root in new[] { player.transform, anchor.parent, door })
            {
                foreach (Transform part in root.GetComponentsInChildren<Transform>(true))
                {
                    saved.Add((part, part.localPosition, part.localRotation, part.localScale));
                }
            }

            var body = new BodyProbe(player.GetComponentInChildren<Animator>(true));
            var cabinFloor = new Plane(car1.up, car1.TransformPoint(new Vector3(0f, CabinFloorY, 0f)));
            var footings = new Footing[Mathf.FloorToInt(EndTime / stepSeconds) + 1];
            Physics.SyncTransforms();
            try
            {
                director.RebuildGraph();
                for (int i = 0; i < footings.Length; i++)
                {
                    float time = i * stepSeconds;
                    director.time = time;
                    director.Evaluate();
                    player.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
                    Plane ground = time < BurstTime ? cabinFloor : MeadowBelow(anchor.position);
                    Vector3 slide = body.Measure(ground, out float lowest);

                    // Knocked through the air, Kimi may be above the floor, but not in it.
                    bool isThrown = time > Ram1Time && time < Ram1Time + ThrownSeconds;
                    footings[i].Anchor = anchor.position;
                    footings[i].Lift = isThrown ? Mathf.Max(0f, -lowest) : -lowest;
                    footings[i].Slide = IsSlidingAllowed(time) ? Vector3.zero : slide;
                }
            }
            finally
            {
                director.Stop();
                director.time = 0.0;
                foreach ((Transform part, Vector3 position, Quaternion rotation, Vector3 scale) in saved)
                {
                    part.localPosition = position;
                    part.localRotation = rotation;
                    part.localScale = scale;
                }
            }

            return footings;
        }

        /// <summary>Finds the lowest point of a posed body, and how far its feet slide from one pose to the next.</summary>
        private sealed class BodyProbe
        {
            /// <summary>Points of a foot this close to the ground carry the body.</summary>
            private const float ContactHeight = 0.015f;
            /// <summary>With lower hips Kimi sits, kneels or lies, so the feet do not carry the body.</summary>
            private const float StandingHipsHeight = 0.65f;
            /// <summary>A foot that moves farther than this between two poses is taking a step.</summary>
            private const float MaxSlide = 0.045f;

            private readonly Transform _hips;
            private readonly Transform[] _parts;
            private readonly Vector3[][] _vertices;
            private readonly Transform[] _footBones;
            /// <summary>The foot that each part belongs to, or -1.</summary>
            private readonly int[] _footOfPart;
            private readonly List<(int foot, Vector3 place, float height)> _soles = new List<(int, Vector3, float)>();
            private readonly List<(int foot, Vector3 place, float height)> _lastSoles = new List<(int, Vector3, float)>();

            public BodyProbe(Animator animator)
            {
                MeshFilter[] meshes = System.Array.FindAll(
                    animator.GetComponentsInChildren<MeshFilter>(),
                    part => part.sharedMesh != null && part.TryGetComponent(out Renderer partRenderer) && partRenderer.enabled);
                _hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                _footBones = new[] { animator.GetBoneTransform(HumanBodyBones.LeftFoot), animator.GetBoneTransform(HumanBodyBones.RightFoot) };
                _parts = System.Array.ConvertAll(meshes, mesh => mesh.transform);
                _vertices = System.Array.ConvertAll(meshes, mesh => mesh.sharedMesh.vertices);
                _footOfPart = System.Array.ConvertAll(_parts, part => System.Array.FindIndex(_footBones, part.IsChildOf));
            }

            /// <returns>How far the standing foot slid since the last call.</returns>
            public Vector3 Measure(Plane ground, out float lowest)
            {
                _lastSoles.Clear();
                _lastSoles.AddRange(_soles);
                _soles.Clear();
                lowest = float.MaxValue;
                for (int p = 0; p < _parts.Length; p++)
                {
                    Matrix4x4 toWorld = _parts[p].localToWorldMatrix;
                    foreach (Vector3 vertex in _vertices[p])
                    {
                        Vector3 place = toWorld.MultiplyPoint3x4(vertex);
                        float height = ground.GetDistanceToPoint(place);
                        lowest = Mathf.Min(lowest, height);
                        if (_footOfPart[p] >= 0) _soles.Add((_footOfPart[p], place, height));
                    }
                }

                // Heights are kept relative to the lowest point, because the path is lifted by that much.
                for (int i = 0; i < _soles.Count; i++) _soles[i] = (_soles[i].foot, _soles[i].place, _soles[i].height - lowest);
                if (ground.GetDistanceToPoint(_hips.position) - lowest < StandingHipsHeight) return Vector3.zero;

                // The foot that moves least carries the body. The other one is dragged along, or is about to be lifted.
                Vector3 slide = Vector3.positiveInfinity;
                for (int foot = 0; foot < _footBones.Length; foot++)
                {
                    if (TryGetSlide(foot, out Vector3 footSlide) && footSlide.sqrMagnitude < slide.sqrMagnitude) slide = footSlide;
                }

                return slide.magnitude < MaxSlide ? Vector3.ProjectOnPlane(slide, ground.normal) : Vector3.zero;
            }

            private bool TryGetSlide(int foot, out Vector3 slide)
            {
                slide = Vector3.zero;
                int touching = 0;
                for (int i = 0; i < _lastSoles.Count; i++)
                {
                    if (_soles[i].foot != foot || _soles[i].height > ContactHeight || _lastSoles[i].height > ContactHeight) continue;
                    slide += _soles[i].place - _lastSoles[i].place;
                    touching++;
                }

                if (touching > 0) slide /= touching;
                return touching > 0;
            }
        }

        private static Plane MeadowBelow(Vector3 place)
        {
            const float Reach = 3f;
            bool isHit = Physics.Raycast(
                place + Vector3.up, Vector3.down, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            return new Plane(Vector3.up, isHit ? hit.point : place);
        }

        /// <summary>The walk played in reverse.</summary>
        private static float SampleBackwards(AnimationCurve curve, float length, float time)
        {
            return curve.Evaluate(length - time);
        }

        /// <summary>
        /// A foot swings forward in the walk and backward in the reversed walk. The middle of both lifts it and puts it down
        /// where it was.
        /// </summary>
        private static float SampleOnSpot(AnimationCurve curve, float length, float time)
        {
            return 0.5f * (curve.Evaluate(time) + curve.Evaluate(Mathf.Repeat(length * 0.5f - time, length)));
        }

        /// <summary>Makes a new humanoid clip by reading the curves of a walk loop in another order.</summary>
        private static AnimationClip BuildStepClip(
            AnimationClip source, string clipName, System.Func<AnimationCurve, float, float, float> sample)
        {
            const float KeysPerSecond = 15f;
            const float Tolerance = 0.002f;
            if (source == null) return null;

            var clip = new AnimationClip { name = clipName, frameRate = source.frameRate };
            float length = source.length;
            int steps = Mathf.RoundToInt(length * KeysPerSecond);
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(source))
            {
                AnimationCurve original = AnimationUtility.GetEditorCurve(source, binding);
                var samples = new float[steps + 1];
                for (int i = 0; i <= steps; i++) samples[i] = sample(original, length, length * i / steps);
                AnimationUtility.SetEditorCurve(clip, binding, CurvesThrough(new[] { samples }, length / steps, Tolerance)[0]);
            }

            AnimationUtility.SetAnimationClipSettings(clip, AnimationUtility.GetAnimationClipSettings(source));

            // An existing asset is refilled, so everything that uses it stays linked.
            string path = $"{ClipsFolder}/{clipName}.anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(clip, path);
                return clip;
            }

            EditorUtility.CopySerialized(clip, existing);
            Object.DestroyImmediate(clip);
            return existing;
        }

        /// <summary>
        /// Makes one curve through each row of evenly spaced samples. The curves share their keys, and only have those
        /// that they need to stay within the tolerance, which keeps the clip files small.
        /// </summary>
        private static AnimationCurve[] CurvesThrough(float[][] samples, float stepSeconds, float tolerance)
        {
            int last = samples[0].Length - 1;
            var needed = new SortedSet<int> { 0, last };
            void AddKeysBetween(int from, int to)
            {
                int worst = -1;
                float worstError = tolerance;
                for (int i = from + 1; i < to; i++)
                {
                    foreach (float[] values in samples)
                    {
                        float straight = Mathf.Lerp(values[from], values[to], (i - from) / (float)(to - from));
                        float error = Mathf.Abs(values[i] - straight);
                        if (error <= worstError) continue;
                        worstError = error;
                        worst = i;
                    }
                }

                if (worst < 0) return;
                needed.Add(worst);
                AddKeysBetween(from, worst);
                AddKeysBetween(worst, to);
            }

            AddKeysBetween(0, last);
            return System.Array.ConvertAll(samples, values =>
            {
                var curve = new AnimationCurve(needed.Select(i => new Keyframe(i * stepSeconds, values[i])).ToArray());
                for (int i = 0; i < curve.length; i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                    AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                }

                return curve;
            });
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

        private static float YawOf(Vector3 direction)
        {
            return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        }

        /// <summary>A direction along the tilted cabin floor.</summary>
        private static Vector3 CabinDirection(Transform car1, float yaw)
        {
            return car1.TransformDirection(Quaternion.Euler(0f, yaw, 0f) * Vector3.forward);
        }

        /// <summary>A fixed camera inside the carriage. Both places are local to the carriage.</summary>
        private static CinemachineCamera CreateCabinVcam(
            Transform parent, string name, Transform car1, Vector3 from, Vector3 lookAt,
            float fov, NoiseSettings noise, float amplitude, float frequency)
        {
            Vector3 position = car1.TransformPoint(from);
            Quaternion rotation = Quaternion.LookRotation(car1.TransformPoint(lookAt) - position, Vector3.up);
            return CreateVcam(parent, name, position, rotation, fov, noise, amplitude, frequency);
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

        private static TimelineClip AddAnimClip(
            AnimationTrack track,
            AnimationClip animClip,
            string label,
            double start,
            double duration,
            float timeScale,
            double clipIn)
        {
            if (animClip == null) return null;
            TimelineClip clip = track.CreateClip(animClip);
            clip.displayName = label;
            clip.start = start;
            clip.duration = duration;
            clip.clipIn = clipIn;
            clip.timeScale = timeScale;

            var playAsset = clip.asset as AnimationPlayableAsset;
            if (playAsset != null)
            {
                playAsset.removeStartOffset = true;
                playAsset.applyFootIK = true;
            }

            return clip;
        }

        /// <summary>Where two clips overlap, the first one fades out exactly while the second one fades in.</summary>
        private static void BlendOverlaps(AnimationTrack track)
        {
            TimelineClip previous = null;
            foreach (TimelineClip clip in track.GetClips().OrderBy(clip => clip.start))
            {
                if (previous != null)
                {
                    double overlap = System.Math.Max(0.0, previous.end - clip.start);
                    previous.easeOutDuration = overlap;
                    clip.easeInDuration = overlap;
                }

                previous = clip;
            }
        }

        /// <summary>Sets the speed of a walk loop so that it is at the given moments halfway through its two blends.</summary>
        private static void FitSteps(TimelineClip clip, float from, float to)
        {
            double loop = clip.clipAssetDuration;
            double seconds = clip.duration - 0.5 * (clip.easeInDuration + clip.easeOutDuration);
            clip.timeScale = (to - from) * loop / seconds;
            double clipIn = from * loop - 0.5 * clip.easeInDuration * clip.timeScale;
            clip.clipIn = clipIn >= 0.0 ? clipIn : clipIn + loop;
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
