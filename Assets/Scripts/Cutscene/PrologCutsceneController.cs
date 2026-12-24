using System;
using LostInFolds.Core;
using LostInFolds.Data;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LostInFolds.Cutscene
{
    /// <summary>
    /// Drives the 29.0-second Hybrid Multi-POV (FPP + 3rd-Person) Cinemachine 3 prologue cutscene:
    /// 10 shots alternating FPP immersion with full 3D Kimi shots (OTS Walk, Rear Low-Angle Legs,
    /// FPP Door Dash, Cockpit Arrival, FPP Lever Glance, Full-Body Lever Pull, Tight Hand/Lever Lock,
    /// FPP Impact View, and Wide Derailment + Paper Shards) -> Warm Cream transition directly into Reamfall Village.
    /// </summary>
    public sealed class PrologCutsceneController : MonoBehaviour
    {
        public enum CameraFollowMode
        {
            FixedSweep = 0,
            FollowKimiOffset = 1,
            FppEye = 2,
            LookAtKimiStationary = 3
        }

        [Serializable]
        public struct CinemachineShotEntry
        {
            public string shotName;
            public float startTime;
            public float endTime;
            public CinemachineCamera virtualCamera;
            public CinemachineBasicMultiChannelPerlin noise;
            public CameraFollowMode followMode;
            public bool hideKimiRenderers;
            public Vector3 startPosition;
            public Vector3 endPosition;
            public Vector3 startEuler;
            public Vector3 endEuler;
            public Vector3 followOffset;
            public Vector3 lookAtOffset;
            public float startFov;
            public float endFov;
            public float noiseAmplitude;
            public float footstepInterval;
            public bool cutOnEnter;
            public float blendDuration;
        }

        [Serializable]
        private struct CutsceneBeat
        {
            public float startTime;
            public string subtitle;
        }

        [Header("Scene Transition")]
        [SerializeField] private string nextSceneName = "PrototypeScene";
        [SerializeField] private float totalDuration = 28.2f;
        [SerializeField] private AccessibilitySettings accessibilitySettings;

        [Header("Cinemachine")]
        [SerializeField] private CinemachineBrain cinemachineBrain;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private CinemachineShotEntry[] shots;

        [Header("3D Character (Kimi)")]
        [SerializeField] private Transform kimiRoot;
        [SerializeField] private PrologKimiAnimatorDriver kimiAnimator;
        [SerializeField] private float trainFloorY = -2.858f;

        [Header("Cockpit Door & Environment")]
        [SerializeField] private Transform cockpitDoor;
        [SerializeField] private Vector3 doorOpenLocalOffset = new Vector3(1.45f, 0f, 0f);
        [SerializeField] private Light[] cockpitLights;
        [SerializeField] private ParticleSystem[] cockpitSparks;
        [SerializeField] private ParticleSystem[] paperShardSystems;
        [SerializeField] private ParticleSystem[] impactShockwaveSystems;
        [SerializeField] private Volume postProcessVolume;
        [SerializeField] private Color normalLightColor = new Color(0.55f, 0.78f, 1.0f, 1f);
        [SerializeField] private Color alarmLightColor = new Color(0.95f, 0.22f, 0.16f, 1f);

        [Header("Emergency Brake Lever")]
        [SerializeField] private Transform brakeLeverPivot;
        [SerializeField] private Transform leverGripTarget;
        [SerializeField] private Transform leftBraceTarget;
        [SerializeField] private float leverForwardAngle = -14f;
        [SerializeField] private float leverPulledAngle = 42f;

        [Header("Audio")]
        [SerializeField] private AudioSource ambienceSource;
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource loopFxSource;
        [SerializeField] private AudioClip trackLoopClip;
        [SerializeField] private AudioClip bgmClip;
        [SerializeField] private AudioClip footstepClip;
        [SerializeField] private AudioClip doorOpenClip;
        [SerializeField] private AudioClip alarmClip;
        [SerializeField] private AudioClip powerOutageClip;
        [SerializeField] private AudioClip sparkClip;
        [SerializeField] private AudioClip sparkLoopClip;
        [SerializeField] private AudioClip airLeakClip;
        [SerializeField] private AudioClip warpSurgeClip;
        [SerializeField] private AudioClip leverGrabClip;
        [SerializeField] private AudioClip leverLockClip;

        [Header("UI (Minimalist Film Subtitles)")]
        [SerializeField] private Text subtitleText;
        [SerializeField] private CanvasGroup subtitleCanvasGroup;
        [SerializeField] private Image fadeOverlay;
        [SerializeField] private Text epilogueText;

        private const float AnomalyStartTime = 6.0f;
        private const float DoorOpenStartTime = 7.2f;
        private const float DoorOpenEndTime = 8.4f;
        private const float CockpitArrivalTime = 10.8f;
        private const float HandReachStartTime = 14.6f;
        private const float LeverShotStartTime = 15.0f;
        private const float LeverPullStartTime = 15.7f;
        private const float LeverPullEndTime = 18.2f;
        private const float HandReleaseStartTime = 20.2f;
        private const float HandReleaseEndTime = 20.9f;
        private const float DerailStartTime = 21.0f;
        private const float PaperBurstTime = 21.5f;
        private const float FppCrashShotTime = 23.0f;
        private const float FlashStartTime = 24.95f;
        private const float BlackoutCutTime = 25.07f;
        private const float TitleFadeInStart = 25.55f;
        private const float TitleFadeInEnd = 26.15f;
        private const float TitleFadeOutStart = 27.15f;
        private const float TitleFadeOutEnd = 27.75f;

        private static readonly Color WarmCreamColor = new Color(0.957f, 0.922f, 0.867f, 1f);
        private static readonly Color PitchBlackColor = new Color(0.03f, 0.03f, 0.05f, 1f);

        private readonly CutsceneBeat[] _beats =
        {
            new CutsceneBeat { startTime = 0.0f, subtitle = "Shift malam lagi... lorong ini selalu terasa sunyi." },
            new CutsceneBeat { startTime = 6.0f, subtitle = "Peringatan! Panel daya ruang kendali bermasalah — Kimi berlari ke kokpit!" },
            new CutsceneBeat { startTime = 10.8f, subtitle = "Rel dimensi retak di depan! Kendali tak merespons!" },
            new CutsceneBeat { startTime = 15.0f, subtitle = "Kimi menarik tuas rem darurat sekuat tenaga!" },
            new CutsceneBeat { startTime = 21.0f, subtitle = "Rem tak sanggup menahan laju — benturan di depan!" }
        };

        private float _elapsed;
        private int _activeShotIndex = -1;
        private int _lastBeatIndex = -1;
        private float _beatChangedTime;
        private float _nextFootstepTime = 0.3f;
        private Vector3 _doorClosedLocalPos;
        private bool _hasDoorPos;
        private float[] _initialLightIntensities;
        private bool _anomalyTriggered;
        private bool _doorOpenTriggered;
        private bool _cockpitSparksTriggered;
        private bool _pullStarted;
        private bool _pullEnded;
        private bool _leverGrabTriggered;
        private bool _leverLockedTriggered;
        private bool _derailTriggered;
        private bool _paperBurstTriggered;
        private bool _wideImpactTriggered;
        private bool _blackoutCutTriggered;
        private bool _finished;
        private float _nextSparkTime;
        private float _hitstopRemaining;
        private float _impactFlashAlpha;
        private ChromaticAberration _chromatic;
        private LensDistortion _lensDistortion;
        private Vignette _vignette;
        private float _baseVignetteIntensity;

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            if (cinemachineBrain == null && targetCamera != null)
            {
                cinemachineBrain = targetCamera.GetComponent<CinemachineBrain>();
            }

            if (cockpitDoor != null)
            {
                _doorClosedLocalPos = cockpitDoor.localPosition;
                _hasDoorPos = true;
            }

            if (cockpitLights != null && cockpitLights.Length > 0)
            {
                _initialLightIntensities = new float[cockpitLights.Length];
                for (int i = 0; i < cockpitLights.Length; i++)
                {
                    _initialLightIntensities[i] = cockpitLights[i] != null ? cockpitLights[i].intensity : 1f;
                }
            }
        }

        private void Start()
        {
            Time.timeScale = 1f;
            if (accessibilitySettings != null)
            {
                accessibilitySettings.LoadFromPrefs();
            }

            if (brakeLeverPivot != null)
            {
                brakeLeverPivot.localRotation = Quaternion.Euler(0f, 0f, leverForwardAngle);
            }

            if (cockpitDoor != null && _hasDoorPos)
            {
                cockpitDoor.localPosition = _doorClosedLocalPos;
            }

            if (kimiAnimator != null)
            {
                kimiAnimator.SetTargets(leverGripTarget, leftBraceTarget, leverGripTarget);
            }

            SetParticleArray(cockpitSparks, false);
            SetParticleArray(paperShardSystems, false);
            SetParticleArray(impactShockwaveSystems, false);

            InitRuntimePostProcess();
            UpdateKimiCharacter(0f);
            UpdateCinemachineShots(0f);
            StartLoopingAudio();
            UpdateSubtitle(0f);
            SetFadeAlpha(1f, Color.black, 0f);
        }

        private void Update()
        {
            if (_finished)
            {
                return;
            }

            if (Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame ||
                 Keyboard.current.enterKey.wasPressedThisFrame ||
                 Keyboard.current.escapeKey.wasPressedThisFrame))
            {
                SkipCutscene();
                return;
            }

            if (_hitstopRemaining > 0f)
            {
                _hitstopRemaining -= Time.unscaledDeltaTime;
                if (_hitstopRemaining <= 0f)
                {
                    Time.timeScale = 1f;
                }
            }

            if (_impactFlashAlpha > 0f)
            {
                _impactFlashAlpha = Mathf.Max(0f, _impactFlashAlpha - Time.unscaledDeltaTime * 1.45f);
            }

            _elapsed += Time.deltaTime;
            UpdateKimiCharacter(_elapsed);
            CinemachineShotEntry activeShot = UpdateCinemachineShots(_elapsed);
            UpdateCockpitDoor(_elapsed);
            UpdateFootsteps(_elapsed, activeShot);
            UpdateLeverPivot(_elapsed);
            UpdateEvents(_elapsed);
            UpdateLights(_elapsed);
            UpdateLaunchPostProcess(_elapsed);
            UpdateFadeAndEpilogue(_elapsed);
            UpdateSubtitle(_elapsed);

            if (_elapsed >= totalDuration)
            {
                CompleteCutscene();
            }
        }

        public void SkipCutscene()
        {
            if (_finished)
            {
                return;
            }

            CompleteCutscene();
        }

        private void StartLoopingAudio()
        {
            if (ambienceSource != null && trackLoopClip != null)
            {
                ambienceSource.clip = trackLoopClip;
                ambienceSource.loop = true;
                ambienceSource.volume = 0.45f;
                ambienceSource.Play();
            }

            if (musicSource != null && bgmClip != null)
            {
                musicSource.clip = bgmClip;
                musicSource.loop = true;
                musicSource.volume = 0.32f;
                musicSource.Play();
            }
        }

        private void UpdateKimiCharacter(float t)
        {
            if (kimiRoot == null)
            {
                return;
            }

            Vector3 walkStart = new Vector3(62.5f, trainFloorY, 61.70f);
            Vector3 walkEnd = new Vector3(67.8f, trainFloorY, 61.70f);
            Vector3 sprintEnd = new Vector3(77.26f, trainFloorY, 60.96f);
            Vector3 grabStandPos = new Vector3(77.30f, trainFloorY, 60.94f);
            Vector3 pulledStandPos = new Vector3(77.21f, trainFloorY, 60.94f);

            if (t < AnomalyStartTime)
            {
                float p = Mathf.Clamp01(t / AnomalyStartTime);
                kimiRoot.position = Vector3.Lerp(walkStart, walkEnd, p);
                kimiRoot.rotation = Quaternion.Euler(0f, 90f, 0f);
                if (kimiAnimator != null)
                {
                    kimiAnimator.SetLocomotionSpeed(0.5f);
                    kimiAnimator.SetHandIkWeight(0f, 0f, 0f);
                }
            }
            else if (t < CockpitArrivalTime)
            {
                float p = Mathf.Clamp01((t - AnomalyStartTime) / (CockpitArrivalTime - AnomalyStartTime));
                kimiRoot.position = Vector3.Lerp(walkEnd, sprintEnd, p);
                float yaw = Mathf.Lerp(90f, 96f, Mathf.SmoothStep(0f, 1f, Mathf.Max(0f, (p - 0.65f) / 0.35f)));
                kimiRoot.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (kimiAnimator != null)
                {
                    kimiAnimator.SetLocomotionSpeed(1.0f);
                    kimiAnimator.SetHandIkWeight(0f, 0f, 0f);
                }
            }
            else if (t < HandReachStartTime)
            {
                // Natural quick deceleration right on arrival (10.8s-12.0s), zero later sliding
                float settleP = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - CockpitArrivalTime) / 1.2f));
                kimiRoot.position = Vector3.Lerp(sprintEnd, grabStandPos, settleP);
                kimiRoot.rotation = Quaternion.Euler(0f, Mathf.Lerp(96f, 102f, settleP), 0f);
                float leftReady = Mathf.SmoothStep(0f, 0.55f, Mathf.Clamp01((t - 13.0f) / (HandReachStartTime - 13.0f)));
                if (kimiAnimator != null)
                {
                    kimiAnimator.SetLocomotionSpeed(settleP < 0.98f ? 0.5f * (1f - settleP) : 0f);
                    kimiAnimator.SetHandIkWeight(0f, leftReady, leftReady * 0.8f);
                }
            }
            else if (t < DerailStartTime)
            {
                float pullShift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - LeverPullStartTime) / (LeverPullEndTime - LeverPullStartTime)));
                kimiRoot.position = Vector3.Lerp(grabStandPos, pulledStandPos, pullShift);
                kimiRoot.rotation = Quaternion.Euler(0f, Mathf.Lerp(102f, 96f, pullShift), 0f);
                if (kimiAnimator != null)
                {
                    kimiAnimator.SetLocomotionSpeed(0f);

                    float rightWeight = 0f;
                    float leftWeight = 0.92f;
                    float lookWeight = 0f;
                    if (t < LeverPullStartTime)
                    {
                        float reachP = Mathf.SmoothStep(0f, 1f, (t - HandReachStartTime) / Mathf.Max(0.05f, LeverPullStartTime - HandReachStartTime));
                        rightWeight = reachP;
                        leftWeight = Mathf.Lerp(0.55f, 0.92f, reachP);
                        lookWeight = Mathf.Lerp(0.45f, 1f, reachP);
                    }
                    else if (t <= HandReleaseStartTime)
                    {
                        rightWeight = 1f;
                        lookWeight = 1f;
                    }
                    else if (t <= HandReleaseEndTime)
                    {
                        float rel = 1f - Mathf.SmoothStep(0f, 1f, (t - HandReleaseStartTime) / Mathf.Max(0.05f, HandReleaseEndTime - HandReleaseStartTime));
                        rightWeight = rel;
                        leftWeight = Mathf.Lerp(0.8f, 0.92f, rel);
                        lookWeight = rel;
                    }

                    kimiAnimator.SetHandIkWeight(rightWeight, leftWeight, lookWeight);
                }
            }
            else
            {
                // Shot 9 (Crouch Brace) & Shot 10 (FPP Crash): Kimi stays grounded at 0 pitch holding console while crouching
                float braceP = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - DerailStartTime) / 0.45f));
                Vector3 crouchPos = new Vector3(77.10f, trainFloorY, 61.02f);
                kimiRoot.position = Vector3.Lerp(pulledStandPos, crouchPos, braceP);
                kimiRoot.rotation = Quaternion.Euler(0f, Mathf.Lerp(96f, 92f, braceP), 0f);
                if (kimiAnimator != null)
                {
                    kimiAnimator.SetLocomotionSpeed(0f);
                    kimiAnimator.SetHandIkWeight(0f, 0.72f * (1f - Mathf.Clamp01((t - FppCrashShotTime) * 4f)), 0f);
                }
            }
        }

        private CinemachineShotEntry UpdateCinemachineShots(float t)
        {
            if (shots == null || shots.Length == 0)
            {
                return default;
            }

            int nextIdx = shots.Length - 1;
            for (int i = 0; i < shots.Length; i++)
            {
                if (t >= shots[i].startTime && t < shots[i].endTime)
                {
                    nextIdx = i;
                    break;
                }
            }

            if (nextIdx != _activeShotIndex)
            {
                _activeShotIndex = nextIdx;
                ApplyShotPrioritiesAndBlend(nextIdx);
            }

            bool disableShake = accessibilitySettings != null && accessibilitySettings.DisableScreenShake;
            CinemachineShotEntry shot = shots[nextIdx];

            if (kimiAnimator != null)
            {
                kimiAnimator.SetRenderersVisible(!shot.hideKimiRenderers);
            }

            if (shot.virtualCamera != null)
            {
                float p = Mathf.Clamp01((t - shot.startTime) / Mathf.Max(0.05f, shot.endTime - shot.startTime));
                float smoothP = p * p * (3f - 2f * p);

                Transform vcamT = shot.virtualCamera.transform;
                if (shot.followMode == CameraFollowMode.FppEye && kimiRoot != null)
                {
                    float bobRate = shot.footstepInterval > 0f && shot.footstepInterval < 0.35f ? 14f : 7f;
                    float bobAmp = shot.footstepInterval > 0f ? (shot.footstepInterval < 0.35f ? 0.032f : 0.016f) : 0.004f;
                    float swayAmp = shot.footstepInterval > 0f ? (shot.footstepInterval < 0.35f ? 0.018f : 0.008f) : 0.002f;
                    Vector3 bob = new Vector3(0f, Mathf.Abs(Mathf.Sin(t * bobRate)) * bobAmp, Mathf.Sin(t * bobRate * 0.5f) * swayAmp);
                    vcamT.position = kimiRoot.position + shot.followOffset + bob;
                    Vector3 euler = new Vector3(
                        Mathf.LerpAngle(shot.startEuler.x, shot.endEuler.x, smoothP),
                        Mathf.LerpAngle(shot.startEuler.y, shot.endEuler.y, smoothP),
                        Mathf.LerpAngle(shot.startEuler.z, shot.endEuler.z, smoothP));
                    vcamT.rotation = Quaternion.Euler(euler);
                }
                else if (shot.followMode == CameraFollowMode.FollowKimiOffset && kimiRoot != null)
                {
                    Vector3 camPos = kimiRoot.position + shot.followOffset;
                    Vector3 lookTarget = kimiRoot.position + shot.lookAtOffset;
                    vcamT.position = camPos;
                    Vector3 dir = lookTarget - camPos;
                    if (dir.sqrMagnitude > 0.0001f)
                    {
                        vcamT.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                    }
                }
                else if (shot.followMode == CameraFollowMode.LookAtKimiStationary && kimiRoot != null)
                {
                    Vector3 camPos = Vector3.Lerp(shot.startPosition, shot.endPosition, smoothP);
                    Vector3 lookTarget = kimiRoot.position + shot.lookAtOffset;
                    vcamT.position = camPos;
                    Vector3 dir = lookTarget - camPos;
                    if (dir.sqrMagnitude > 0.0001f)
                    {
                        vcamT.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                    }
                }
                else
                {
                    vcamT.position = Vector3.Lerp(shot.startPosition, shot.endPosition, smoothP);
                    Vector3 euler = new Vector3(
                        Mathf.LerpAngle(shot.startEuler.x, shot.endEuler.x, smoothP),
                        Mathf.LerpAngle(shot.startEuler.y, shot.endEuler.y, smoothP),
                        Mathf.LerpAngle(shot.startEuler.z, shot.endEuler.z, smoothP));
                    vcamT.rotation = Quaternion.Euler(euler);
                }

                var lens = shot.virtualCamera.Lens;
                lens.FieldOfView = Mathf.Lerp(shot.startFov, shot.endFov, smoothP);
                shot.virtualCamera.Lens = lens;
            }

            for (int i = 0; i < shots.Length; i++)
            {
                if (shots[i].noise != null)
                {
                    shots[i].noise.AmplitudeGain = (i == nextIdx && !disableShake) ? shots[i].noiseAmplitude : 0f;
                }
            }

            return shot;
        }

        private void ApplyShotPrioritiesAndBlend(int activeIndex)
        {
            CinemachineShotEntry activeShot = shots[activeIndex];
            if (cinemachineBrain != null)
            {
                cinemachineBrain.DefaultBlend = activeShot.cutOnEnter
                    ? new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f)
                    : new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, Mathf.Max(0.05f, activeShot.blendDuration));
            }

            for (int i = 0; i < shots.Length; i++)
            {
                if (shots[i].virtualCamera != null)
                {
                    shots[i].virtualCamera.Priority = new PrioritySettings
                    {
                        Enabled = true,
                        Value = i == activeIndex ? 20 : 5
                    };
                }
            }
        }

        private void UpdateCockpitDoor(float t)
        {
            if (cockpitDoor == null || !_hasDoorPos)
            {
                return;
            }

            if (t < DoorOpenStartTime)
            {
                cockpitDoor.localPosition = _doorClosedLocalPos;
                return;
            }

            float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - DoorOpenStartTime) / Mathf.Max(0.1f, DoorOpenEndTime - DoorOpenStartTime)));
            cockpitDoor.localPosition = _doorClosedLocalPos + doorOpenLocalOffset * p;
        }

        private void UpdateFootsteps(float t, CinemachineShotEntry shot)
        {
            if (shot.footstepInterval <= 0f || footstepClip == null)
            {
                return;
            }

            if (t >= _nextFootstepTime)
            {
                float vol = shot.footstepInterval < 0.35f ? 0.55f : 0.35f;
                PlayOneShot(footstepClip, vol);
                _nextFootstepTime = t + shot.footstepInterval;
            }
        }

        private void UpdateLeverPivot(float t)
        {
            if (brakeLeverPivot == null)
            {
                return;
            }

            float pullT = t >= LeverPullStartTime
                ? Mathf.Clamp01((t - LeverPullStartTime) / Mathf.Max(0.1f, LeverPullEndTime - LeverPullStartTime))
                : 0f;

            float eased = pullT * pullT * (3f - 2f * pullT);
            if (pullT > 0.2f && pullT < 0.85f)
            {
                eased += Mathf.Sin(t * 32f) * 0.012f;
            }

            float angle = Mathf.Lerp(leverForwardAngle, leverPulledAngle, Mathf.Clamp01(eased));
            brakeLeverPivot.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void UpdateEvents(float t)
        {
            if (!_anomalyTriggered && t >= AnomalyStartTime)
            {
                _anomalyTriggered = true;
                PlayOneShot(powerOutageClip, 0.85f);
                PlayOneShot(alarmClip, 0.65f);
                _nextFootstepTime = Mathf.Min(_nextFootstepTime, t + 0.12f);
            }

            if (!_doorOpenTriggered && t >= DoorOpenStartTime)
            {
                _doorOpenTriggered = true;
                PlayOneShot(doorOpenClip, 0.75f);
            }

            if (!_cockpitSparksTriggered && t >= CockpitArrivalTime)
            {
                _cockpitSparksTriggered = true;
                SetParticleArray(cockpitSparks, true);
                StartLoopFx(sparkLoopClip, 0.35f);
                PlayOneShot(alarmClip, 0.55f);
                _nextSparkTime = t + 0.5f;
            }

            if (_cockpitSparksTriggered && t < FlashStartTime && t >= _nextSparkTime)
            {
                PlayOneShot(sparkClip, 0.5f);
                _nextSparkTime = t + (t >= DerailStartTime ? 0.9f : 1.6f);
            }

            if (!_pullStarted && t >= LeverShotStartTime)
            {
                _pullStarted = true;
                if (kimiAnimator != null)
                {
                    kimiAnimator.SetPulling(true);
                }
            }

            if (!_leverGrabTriggered && t >= LeverPullStartTime)
            {
                _leverGrabTriggered = true;
                PlayOneShot(leverGrabClip, 0.75f);
            }

            if (!_leverLockedTriggered && t >= LeverPullEndTime)
            {
                _leverLockedTriggered = true;
                PlayOneShot(leverLockClip, 0.95f);
                PlayOneShot(alarmClip, 0.55f);
            }

            if (!_pullEnded && t >= HandReleaseStartTime)
            {
                _pullEnded = true;
                if (kimiAnimator != null)
                {
                    kimiAnimator.SetPulling(false);
                }
            }

            if (!_derailTriggered && t >= DerailStartTime)
            {
                _derailTriggered = true;
                if (kimiAnimator != null)
                {
                    kimiAnimator.SetCrouching(true);
                    kimiAnimator.TriggerImpactHit();
                }

                PlayOneShot(warpSurgeClip, 0.85f);
                StartLoopFx(airLeakClip, 0.5f);
            }

            if (!_paperBurstTriggered && t >= PaperBurstTime)
            {
                _paperBurstTriggered = true;
                SetParticleArray(paperShardSystems, true);
            }

            if (!_wideImpactTriggered && t >= FppCrashShotTime)
            {
                _wideImpactTriggered = true;
                bool disableShake = accessibilitySettings != null && accessibilitySettings.DisableScreenShake;
                bool disableFlash = accessibilitySettings != null && accessibilitySettings.DisableWhiteFlash;
                if (!disableShake)
                {
                    _hitstopRemaining = 0.06f;
                    Time.timeScale = 0.35f;
                }

                _impactFlashAlpha = disableFlash ? 0.08f : 0.24f;
                PlayOneShot(sparkClip, 0.9f);
                PlayOneShot(warpSurgeClip, 0.95f);
            }

            if (!_blackoutCutTriggered && t >= BlackoutCutTime)
            {
                _blackoutCutTriggered = true;
                if (ambienceSource != null) ambienceSource.Stop();
                if (musicSource != null) musicSource.Stop();
                if (loopFxSource != null) loopFxSource.Stop();
                PlayOneShot(powerOutageClip, 0.55f);
            }
        }

        private void UpdateLights(float t)
        {
            if (cockpitLights == null)
            {
                return;
            }

            for (int i = 0; i < cockpitLights.Length; i++)
            {
                Light l = cockpitLights[i];
                if (l == null)
                {
                    continue;
                }

                float baseIntensity = _initialLightIntensities != null && i < _initialLightIntensities.Length
                    ? _initialLightIntensities[i]
                    : 1f;

                if (t < AnomalyStartTime)
                {
                    l.color = normalLightColor;
                    l.intensity = baseIntensity;
                }
                else if (t < DerailStartTime)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * 9f);
                    l.color = Color.Lerp(normalLightColor, alarmLightColor, pulse);
                    l.intensity = baseIntensity * Mathf.Lerp(0.35f, 1.15f, pulse);
                }
                else
                {
                    float flicker = Mathf.PerlinNoise(t * 18f, i * 1.7f);
                    l.color = alarmLightColor;
                    l.intensity = baseIntensity * Mathf.Lerp(0.15f, 1.35f, flicker);
                }
            }
        }

        private void UpdateFadeAndEpilogue(float t)
        {
            if (t < 1.1f)
            {
                float alpha = 1f - Mathf.Clamp01(t / 1.1f);
                SetFadeAlpha(alpha, Color.black, 0f);
                return;
            }

            if (t >= FlashStartTime)
            {
                bool disableWhiteFlash = accessibilitySettings != null && accessibilitySettings.DisableWhiteFlash;
                if (t < BlackoutCutTime)
                {
                    // Brief impact flash right before smash-cut to blackout
                    Color flashColor = disableWhiteFlash ? WarmCreamColor : Color.white;
                    float flashAlpha = disableWhiteFlash ? 0.35f : 0.90f;
                    SetFadeAlpha(flashAlpha, flashColor, 0f);
                }
                else
                {
                    // Smash-cut to pitch black (#08080D matching PrototypeScene frame 1) + minimalist title card
                    float titleAlpha = 0f;
                    if (t >= TitleFadeInStart && t < TitleFadeInEnd)
                    {
                        titleAlpha = Mathf.SmoothStep(0f, 1f, (t - TitleFadeInStart) / (TitleFadeInEnd - TitleFadeInStart));
                    }
                    else if (t >= TitleFadeInEnd && t < TitleFadeOutStart)
                    {
                        titleAlpha = 1f;
                    }
                    else if (t >= TitleFadeOutStart && t < TitleFadeOutEnd)
                    {
                        titleAlpha = 1f - Mathf.SmoothStep(0f, 1f, (t - TitleFadeOutStart) / (TitleFadeOutEnd - TitleFadeOutStart));
                    }

                    SetFadeAlpha(1f, PitchBlackColor, titleAlpha);
                }

                return;
            }

            SetFadeAlpha(_impactFlashAlpha, new Color(1f, 0.36f, 0.28f, 1f), 0f);
        }

        private void InitRuntimePostProcess()
        {
            if (postProcessVolume == null)
            {
                return;
            }

            VolumeProfile profile = postProcessVolume.profile;
            if (profile == null)
            {
                return;
            }

            if (!profile.TryGet(out _chromatic))
            {
                _chromatic = profile.Add<ChromaticAberration>(true);
            }
            if (_chromatic != null)
            {
                _chromatic.intensity.overrideState = true;
                _chromatic.intensity.value = 0f;
            }

            if (!profile.TryGet(out _lensDistortion))
            {
                _lensDistortion = profile.Add<LensDistortion>(true);
            }
            if (_lensDistortion != null)
            {
                _lensDistortion.intensity.overrideState = true;
                _lensDistortion.intensity.value = 0f;
            }

            if (profile.TryGet(out _vignette))
            {
                _baseVignetteIntensity = _vignette.intensity.value;
            }
        }

        private void UpdateLaunchPostProcess(float t)
        {
            if (t < DerailStartTime)
            {
                return;
            }

            bool disableMotion = accessibilitySettings != null && accessibilitySettings.DisableScreenShake;
            float surge = 0f;
            if (t >= FppCrashShotTime && t < FlashStartTime)
            {
                float p = Mathf.Clamp01((t - FppCrashShotTime) / Mathf.Max(0.1f, FlashStartTime - FppCrashShotTime));
                surge = Mathf.Sin(p * Mathf.PI);
            }

            if (_chromatic != null)
            {
                _chromatic.intensity.value = disableMotion ? 0f : Mathf.Lerp(0.04f, 0.18f, surge);
            }

            if (_lensDistortion != null)
            {
                _lensDistortion.intensity.value = disableMotion ? 0f : Mathf.Lerp(-0.06f, -0.32f, surge);
            }

            if (_vignette != null)
            {
                _vignette.intensity.overrideState = true;
                _vignette.intensity.value = Mathf.Lerp(_baseVignetteIntensity, 0.62f, surge);
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        private void UpdateSubtitle(float t)
        {
            if (subtitleText == null)
            {
                return;
            }

            if (t >= FlashStartTime)
            {
                if (subtitleCanvasGroup != null) subtitleCanvasGroup.alpha = 0f;
                subtitleText.text = string.Empty;
                return;
            }

            int activeIdx = 0;
            for (int i = 0; i < _beats.Length; i++)
            {
                if (t >= _beats[i].startTime)
                {
                    activeIdx = i;
                }
            }

            if (activeIdx != _lastBeatIndex)
            {
                _lastBeatIndex = activeIdx;
                _beatChangedTime = t;
                subtitleText.text = _beats[activeIdx].subtitle;
            }

            if (subtitleCanvasGroup != null)
            {
                float sinceChange = t - _beatChangedTime;
                float fadeIn = Mathf.Clamp01(sinceChange / 0.35f);
                float nextStart = activeIdx + 1 < _beats.Length ? _beats[activeIdx + 1].startTime : FlashStartTime;
                float fadeOut = Mathf.Clamp01((nextStart - t) / 0.25f);
                subtitleCanvasGroup.alpha = Mathf.Min(fadeIn, fadeOut);
            }
        }

        private void SetParticleArray(ParticleSystem[] systems, bool active)
        {
            if (systems == null)
            {
                return;
            }

            for (int i = 0; i < systems.Length; i++)
            {
                if (systems[i] == null)
                {
                    continue;
                }

                if (active)
                {
                    systems[i].Play(true);
                }
                else
                {
                    systems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }

        private void SetFadeAlpha(float alpha, Color baseColor, float epilogueTextAlpha)
        {
            if (fadeOverlay != null)
            {
                baseColor.a = Mathf.Clamp01(alpha);
                fadeOverlay.color = baseColor;
            }

            if (epilogueText != null)
            {
                Color tc = WarmCreamColor;
                tc.a = Mathf.Clamp01(epilogueTextAlpha);
                epilogueText.color = tc;
            }
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip, volume);
            }
        }

        private void StartLoopFx(AudioClip clip, float volume)
        {
            if (loopFxSource != null && clip != null)
            {
                loopFxSource.clip = clip;
                loopFxSource.loop = true;
                loopFxSource.volume = volume;
                loopFxSource.Play();
            }
        }

        private void CompleteCutscene()
        {
            _finished = true;
            Time.timeScale = 1f;
            if (string.Equals(nextSceneName, "MvpVerticalSlice", StringComparison.Ordinal))
            {
                MvpFlowCoordinator.StartInVillageOnLoad = true;
            }

            if (!string.IsNullOrEmpty(nextSceneName) && Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                SceneManager.LoadScene(nextSceneName);
            }
            else
            {
                Debug.Log($"[PrologCutscene] Cutscene finished. Next scene '{nextSceneName}' is not in Build Settings yet.");
            }
        }
    }
}
