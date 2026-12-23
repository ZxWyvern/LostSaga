using System.Collections.Generic;
using LostInFolds.Player;
using LostInFolds.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace LostInFolds.Dungeon
{
    /// <summary>
    /// Realistic multi-shot Cinemachine 3 opening for PrototypeScene:
    /// Act I (Inside Cockpit, Prolog_Renderer comic shader):
    ///   Shot 1 (FPP): Pitch blackout, muffled 340Hz alarm, heartbeat & ear-ringing.
    ///   Shot 2 (3rd-Person): Slumped on cockpit deck processing consciousness under fire & red strobe.
    ///   Shot 3 (FPP): Blurred console stare -> sudden short-circuit explosion restores 22kHz hearing.
    ///   Shot 4 (3rd-Person): Pushing up beside the pulled red EmergencyBrakeLever (+42 deg).
    ///   Shot 5 (FPP): Glancing at torn rear bulkhead sparks, then limping to right airlock crack.
    ///   Shot 6 (FPP Interactive): [E]/[Space] 3-shove tactile breach onto the daylight meadow.
    /// Act II (Outside, shader swaps to PC_Renderer PaperCraft at daylight blink):
    ///   Shot 7 (FPP): Stumbling blindly through the airlock door shielding eyes from daylight.
    ///   Shot 8 (3rd-Person Hero Low): Collapsing ("tersungkur") onto knees on the grass in front of the wrecked Space Train.
    ///   Shot 9 (3rd-Person OTS Orbit): Rising slowly and looking around at the crashed train & paper meadow.
    ///   Shot 10 (Pullback Arc): Walking normally forward while zooming out seamlessly into FollowCameraController.
    /// </summary>
    public sealed class StrandedTrainIntroController : MonoBehaviour
    {
        private enum IntroPhase
        {
            CockpitMultiShot = 0,
            PryDoor = 1,
            OutsideRecoveryAndPullback = 2,
            Done = 3
        }

        [Header("Scene References")]
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private Animator kimiAnimator;
        [SerializeField] private KimiAnimatorView kimiAnimatorView;
        [SerializeField] private RuntimeAnimatorController introAnimatorController;
        [SerializeField] private FollowCameraController followCamera;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Transform carriageRoot;
        [SerializeField] private BoxCollider carriageCollider;
        [SerializeField] private Transform jammedDoorLeaf;
        [SerializeField] private Transform cockpitConsoleLookTarget;
        [SerializeField] private Light cabinEmergencyLight;
        [SerializeField] private Light cockpitFireLight;

        [Header("Cinemachine & Cutscene Shader Handoff")]
        [SerializeField] private CinemachineBrain cinemachineBrain;
        [SerializeField] private CinemachineCamera vcamBlackout;
        [SerializeField] private CinemachineCamera vcamCabin3rdPerson;
        [SerializeField] private CinemachineCamera vcamFppAction;
        [SerializeField] private CinemachineCamera vcamOutsideCollapse;
        [SerializeField] private CinemachineCamera vcamLookAroundPullback;
        [SerializeField] private CinemachineBasicMultiChannelPerlin blackoutNoise;
        [SerializeField] private CinemachineBasicMultiChannelPerlin cabin3rdNoise;
        [SerializeField] private CinemachineBasicMultiChannelPerlin fppActionNoise;
        [SerializeField] private CinemachineBasicMultiChannelPerlin collapseNoise;
        [SerializeField] private CinemachineBasicMultiChannelPerlin lookPullbackNoise;
        [SerializeField] private Volume cutscenePostProcessVolume;
        [SerializeField] private int cutsceneRendererIndex = 1;
        [SerializeField] private int gameplayRendererIndex = 0;

        [Header("Materials & Audio")]
        [SerializeField] private Material handMaterial;
        [SerializeField] private Material cuffMaterial;
        [SerializeField] private AudioClip alarmClip;
        [SerializeField] private AudioClip sparkLoopClip;
        [SerializeField] private AudioClip airLeakClip;
        [SerializeField] private AudioClip pryBumpClip;
        [SerializeField] private AudioClip doorOpenBurstClip;
        [SerializeField] private AudioClip sparkBurstClip;
        [SerializeField] private AudioClip powerOutageClip;
        [SerializeField] private AudioClip footstepClip;
        [SerializeField] private AudioClip suspenseBgmClip;

        [Header("Coordinates & Door Poses")]
        [SerializeField] private Vector3 doorwayPlayerStart = new Vector3(3.15f, 13.32f, -15.20f);
        [SerializeField] private Vector3 meadowPlayerStop = new Vector3(6.50f, 13.32f, -15.16f);
        [SerializeField] private Vector3 doorJammedLocalPos = new Vector3(2.14f, -0.32f, 1.45f);
        [SerializeField] private Vector3 doorJammedLocalEuler = new Vector3(-2f, 4f, 2f);
        [SerializeField] private Vector3 doorOpenLocalPos = new Vector3(2.24f, -0.32f, 3.25f);
        [SerializeField] private Vector3 doorOpenLocalEuler = new Vector3(4f, 14f, -4f);

        private static readonly Color WarmCreamColor = new Color(0.957f, 0.922f, 0.867f, 1f);
        private static readonly Vector3 SlumpedLocalPos = new Vector3(-0.18f, -1.18f, -0.78f);
        private static readonly Vector3 CockpitStandLocalPos = new Vector3(-0.05f, -0.18f, -0.85f);
        private static readonly Vector3 DoorStandLocalPos = new Vector3(0.62f, -0.18f, 1.45f);

        private IntroPhase _phase = IntroPhase.Done;
        private float _phaseElapsed;
        private float _totalElapsed;
        private bool _completed;

        private Vector3 _gameplayFollowOffset;
        private Quaternion _gameplayCamRot;
        private float _gameplayFov;
        private Renderer[] _kimiRenderers;
        private bool _kimiVisible = true;

        private Canvas _uiCanvas;
        private Image _fadeOverlay;
        private Text _promptText;
        private CanvasGroup _promptGroup;
        private Text _subtitleText;
        private CanvasGroup _subtitleGroup;

        private GameObject _fppHandsRoot;
        private Transform _leftArmPivot;
        private Transform _rightArmPivot;
        private AudioSource _sfxSource;
        private AudioSource _alarmSource;
        private AudioSource _fireSparkSource;
        private AudioSource _airLeakSource;
        private AudioSource _ringingSource;
        private AudioSource _bgmSource;
        private readonly List<AudioLowPassFilter> _lowPassFilters = new List<AudioLowPassFilter>(4);
        private readonly List<GameObject> _audioChannelObjects = new List<GameObject>(6);
        private AudioClip _proceduralRingClip;
        private AudioClip _proceduralHeartClip;

        private int _pryCount;
        private float _pryCooldown;
        private float _autoPryTimer;
        private float _pryJoltRemaining;
        private float _doorSlideCurrent;
        private float _doorSlideTarget;
        private float _baseEmergencyIntensity;
        private float _baseFireIntensity;
        private float _nextAlarmBeepTime;
        private float _nextHeartbeatTime;

        private int _activeCabinShot = -1;
        private int _activeOutsideShot = -1;
        private bool _blackoutBurstTriggered;
        private bool _shot4CrouchDone;
        private bool _glanceStep1Played;
        private bool _glanceStep2Played;
        private bool _glanceStep3Played;
        private bool _exitFootstep1Played;
        private bool _exitFootstep2Played;
        private bool _collapseRecoveredPose;
        private bool _pullbackStarted;
        private Vector3 _pullbackStartPos;
        private Quaternion _pullbackStartRot;

        private bool _shaderRestoredForMeadow;
        private UniversalAdditionalCameraData _urpCameraData;
        private bool _savedRenderState;
        private bool _origRenderPostProcessing;

        private VolumeProfile _runtimeVolumeProfile;
        private Vignette _volVignette;
        private ChromaticAberration _volChromatic;
        private LensDistortion _volDistortion;
        private float _caSpike;
        private float _fireFlashBoost;
        private float _currentCutoff = 360f;

        private RuntimeAnimatorController _origAnimatorController;
        private bool _origApplyRootMotion;
        private bool _introAnimatorActive;
        private string _currentIntroAnim;
        private Vector3 _origVisualLocalPos;
        private Quaternion _origVisualLocalRot;

        private void Awake()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (inputReader == null && player != null) inputReader = player.GetComponent<PlayerInputReader>();
            if (kimiAnimator == null && player != null) kimiAnimator = player.GetComponentInChildren<Animator>(true);
            if (kimiAnimatorView == null && player != null) kimiAnimatorView = player.GetComponentInChildren<KimiAnimatorView>(true);
            if (mainCamera == null) mainCamera = Camera.main;

            DisableForeignCamerasAndListeners();

            if (followCamera == null && mainCamera != null) followCamera = mainCamera.GetComponent<FollowCameraController>();
            if (cinemachineBrain == null && mainCamera != null) cinemachineBrain = mainCamera.GetComponent<CinemachineBrain>();
            if (mainCamera != null) _urpCameraData = mainCamera.GetComponent<UniversalAdditionalCameraData>();

            if (cabinEmergencyLight != null) _baseEmergencyIntensity = cabinEmergencyLight.intensity;
            if (cockpitFireLight != null) _baseFireIntensity = cockpitFireLight.intensity;

            _sfxSource = Create2DAudioSource("SFX", false, 1f, true);
            _alarmSource = Create2DAudioSource("Alarm", true, 0.36f, true);
            _fireSparkSource = Create2DAudioSource("Sparks", true, 0.42f, true);
            _airLeakSource = Create2DAudioSource("AirLeak", true, 0.35f, true);
            _ringingSource = Create2DAudioSource("Ringing", true, 0.16f, false);
            _bgmSource = Create2DAudioSource("SuspenseBGM", true, 0f, false);
            BuildProceduralClips();
        }

        private void Start()
        {
            if (_completed || player == null || mainCamera == null || carriageRoot == null)
            {
                FinishIntro();
                return;
            }

            player.ResetState(doorwayPlayerStart);
            if (followCamera != null)
            {
                followCamera.SnapToTarget();
                followCamera.enabled = false;
            }

            _gameplayCamRot = mainCamera.transform.rotation;
            _gameplayFov = mainCamera.fieldOfView;
            _gameplayFollowOffset = mainCamera.transform.position - player.transform.position;

            if (cinemachineBrain != null) cinemachineBrain.enabled = true;

            EnableIntroAnimator(true);
            ApplyCutsceneShaderState(true);
            SetupRuntimeVolumeOverrides();
            SetAudioLowPassCutoff(340f);

            CacheKimiRenderers();
            SetKimiVisible(false);

            if (carriageCollider != null) carriageCollider.enabled = false;
            if (inputReader != null) inputReader.enabled = false;
            player.enabled = false;

            SetDoorState(0f, 0f);
            BuildUi();
            BuildFppHands();
            SetFppHandsActive(false);
            StartCabinAudio();

            _phase = IntroPhase.CockpitMultiShot;
            _phaseElapsed = 0f;
            _totalElapsed = 0f;
            _activeCabinShot = -1;
            _activeOutsideShot = -1;
            _shaderRestoredForMeadow = false;
            _blackoutBurstTriggered = false;
            _shot4CrouchDone = false;
            _nextAlarmBeepTime = 0.35f;
            _nextHeartbeatTime = 0.25f;

            SetActiveVcam(vcamBlackout, 0f, true);
            ApplyShot1Blackout(0f);
        }

        private void Update()
        {
            if (_completed || _phase == IntroPhase.Done)
            {
                return;
            }

            if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            {
                FinishIntro();
                return;
            }

            float dt = Time.deltaTime;
            _phaseElapsed += dt;
            _totalElapsed += dt;

            UpdateCabinLighting(_totalElapsed, dt);
            UpdateCabinAlarm(_totalElapsed, dt);
            UpdateTraumaPostProcess(dt);

            switch (_phase)
            {
                case IntroPhase.CockpitMultiShot:
                    UpdateCockpitMultiShotPhase(dt);
                    break;
                case IntroPhase.PryDoor:
                    UpdatePryDoorPhase(dt);
                    break;
                case IntroPhase.OutsideRecoveryAndPullback:
                    UpdateOutsideRecoveryPhase(dt);
                    break;
            }
        }

        private void OnDisable()
        {
            StopCabinAudio();
            RestoreSafetyState();
            CleanupRuntimeResources();
        }

        // -------------------------------------------------------------------------
        // ACT I : MULTI-SHOT PROCESSING CONSCIOUSNESS INSIDE THE WRECKED COCKPIT
        // -------------------------------------------------------------------------
        private void UpdateCockpitMultiShotPhase(float dt)
        {
            const float shot1End = 2.45f;
            const float shot2End = 4.50f;
            const float shot3End = 6.45f;
            const float shot4End = 8.55f;
            const float shot5End = 10.50f;

            // BookPageTurnController.PlayIntro() re-enables player ~1.2s after Start; keep Act I gravity locked until door breach
            if (player.enabled) player.enabled = false;
            if (kimiAnimator != null && kimiAnimator.transform.localScale != Vector3.one)
            {
                kimiAnimator.transform.localScale = Vector3.one;
            }

            float t = _phaseElapsed;

            // Keep heartbeat & muffled cutoff evolving smoothly during Act I
            if (t < 5.15f && _totalElapsed >= _nextHeartbeatTime)
            {
                if (_ringingSource != null && _proceduralHeartClip != null)
                {
                    _ringingSource.PlayOneShot(_proceduralHeartClip, Mathf.Lerp(0.75f, 0.35f, t / 5.15f));
                }
                _nextHeartbeatTime = _totalElapsed + 1.08f;
            }

            float targetCutoff = _blackoutBurstTriggered ? 22000f : Mathf.Lerp(340f, 820f, Mathf.Clamp01(t / 5.15f));
            SetAudioLowPassCutoff(Mathf.MoveTowards(_currentCutoff, targetCutoff, dt * (_blackoutBurstTriggered ? 42000f : 350f)));
            if (_ringingSource != null)
            {
                _ringingSource.volume = Mathf.MoveTowards(_ringingSource.volume, _blackoutBurstTriggered ? 0f : 0.22f, dt * 0.35f);
            }

            // Shot 1 (0.00 - 2.45s): FPP Pitch Darkness -> Sluggish Red Alarm Blink
            if (t < shot1End)
            {
                if (_activeCabinShot != 1)
                {
                    _activeCabinShot = 1;
                    SetKimiVisible(false);
                    SetActiveVcam(vcamBlackout, 0f, true);
                }

                float p = t / shot1End;
                UpdateShot1FadeOverlay(p);
                ApplyShot1Blackout(p);
                return;
            }

            // Shot 2 (2.45 - 4.50s): 3rd-Person Close-Up of Kimi Kneeling/Slumped Processing Consciousness
            if (t < shot2End)
            {
                if (_activeCabinShot != 2)
                {
                    _activeCabinShot = 2;
                    ClearFadeOverlay();
                    PositionKimiInCockpit(new Vector3(-0.18f, -1.62f, -1.45f), carriageRoot.TransformPoint(new Vector3(0f, -0.78f, -3.48f)), true);
                    SetKimiVisible(true);
                    PlayIntroAnim("KneelFloor", 0.08f);
                    SetActiveVcam(vcamCabin3rdPerson, 0f, true);
                    SetNoiseGain(blackoutNoise, 0f);
                }

                float p = (t - shot1End) / (shot2End - shot1End);
                Vector3 camPos = carriageRoot.TransformPoint(new Vector3(0.84f - p * 0.14f, -0.68f + p * 0.06f, -2.72f));
                Vector3 kimiChest = player.transform.position + Vector3.up * 0.90f;
                SetVcamPose(vcamCabin3rdPerson, camPos, Quaternion.LookRotation((kimiChest - camPos).normalized, Vector3.up) * Quaternion.Euler(0f, 0f, 4f), Mathf.Lerp(50f, 45f, p));
                SetNoiseGain(cabin3rdNoise, 0.25f);
                SetSubtitle("...Kepalaku... apa kereta ini baru saja terjatuh?", Mathf.Clamp01(p * 2.5f));
                return;
            }

            // Shot 3 (4.50 - 6.45s): Back to FPP Staring at Console -> Sudden Korsleting Explosion Burst!
            if (t < shot3End)
            {
                if (_activeCabinShot != 3)
                {
                    _activeCabinShot = 3;
                    SetKimiVisible(false);
                    SetNoiseGain(cabin3rdNoise, 0f);
                    SetActiveVcam(vcamBlackout, 0f, true);
                }

                float p = (t - shot2End) / (shot3End - shot2End);
                if (!_blackoutBurstTriggered && t >= 5.15f)
                {
                    _blackoutBurstTriggered = true;
                    _fireFlashBoost = 3.2f;
                    _caSpike = 0.90f;
                    PlayOneShot(sparkBurstClip != null ? sparkBurstClip : pryBumpClip, 0.96f);
                    if (_bgmSource != null && suspenseBgmClip != null && !_bgmSource.isPlaying)
                    {
                        _bgmSource.clip = suspenseBgmClip;
                        _bgmSource.volume = 0f;
                        _bgmSource.Play();
                    }
                }

                float flinch = _blackoutBurstTriggered ? Mathf.Exp(-Mathf.Max(0f, t - 5.15f) * 4.5f) * 0.20f : 0f;
                Vector3 eyePos = carriageRoot.TransformPoint(new Vector3(-0.14f - flinch * 0.2f, -0.78f - flinch * 0.15f, -1.25f + flinch));
                Vector3 consoleWorld = cockpitConsoleLookTarget != null ? cockpitConsoleLookTarget.position : carriageRoot.TransformPoint(new Vector3(0.05f, -0.78f, -3.35f));
                Quaternion rot = Quaternion.LookRotation((consoleWorld - eyePos).normalized, Vector3.up) * Quaternion.Euler(0f, 0f, Mathf.Lerp(14f, 4f, p) - flinch * 16f);
                SetVcamPose(vcamBlackout, eyePos, rot, Mathf.Lerp(68f, 62f, p) + flinch * 18f);
                SetNoiseGain(blackoutNoise, 0.22f + (_blackoutBurstTriggered ? Mathf.Exp(-Mathf.Max(0f, t - 5.15f) * 3.8f) * 1.85f : 0f));
                SetSubtitle(string.Empty, 0f);
                return;
            }

            // Shot 4 (6.45 - 8.55s): 3rd-Person Side Shot -> Kimi Pushes Up & Glances at Pulled Red Brake Lever
            if (t < shot4End)
            {
                if (_activeCabinShot != 4)
                {
                    _activeCabinShot = 4;
                    SetNoiseGain(blackoutNoise, 0f);
                    PositionKimiInCockpit(new Vector3(-0.12f, -1.62f, -1.20f), carriageRoot.TransformPoint(new Vector3(-0.56f, -0.75f, -3.12f)), true);
                    SetKimiVisible(true);
                    PlayIntroAnim("HitFlinch", 0.05f);
                    SetActiveVcam(vcamCabin3rdPerson, 0f, true);
                }

                float p = (t - shot3End) / (shot4End - shot3End);
                if (!_shot4CrouchDone && p > 0.28f)
                {
                    _shot4CrouchDone = true;
                    PlayIntroAnim("CrouchRecover", 0.25f);
                    PlayOneShot(footstepClip, 0.65f);
                }

                Vector3 leverWorld = carriageRoot.TransformPoint(new Vector3(-0.56f, -0.75f, -3.12f));
                Vector3 camPos = carriageRoot.TransformPoint(new Vector3(1.12f, -0.76f + p * 0.16f, -2.25f));
                Vector3 focus = Vector3.Lerp(player.transform.position + Vector3.up * 0.92f, leverWorld, Mathf.Sin(p * Mathf.PI) * 0.45f);
                SetVcamPose(vcamCabin3rdPerson, camPos, Quaternion.LookRotation((focus - camPos).normalized, Vector3.up), Mathf.Lerp(48f, 44f, p));
                SetNoiseGain(cabin3rdNoise, 0.30f);
                SetSubtitle("Rem darurat sudah ditarik penuh... tapi keretanya terbelah!", Mathf.Clamp01(p * 2.2f));
                return;
            }

            // Shot 5 (8.55 - 10.50s): Back to FPP -> Glance at Torn Rear Coupling & Limp to Jammed Airlock
            if (t < shot5End)
            {
                if (_activeCabinShot != 5)
                {
                    _activeCabinShot = 5;
                    SetKimiVisible(false);
                    SetNoiseGain(cabin3rdNoise, 0f);
                    SetActiveVcam(vcamFppAction, 0f, true);
                    _glanceStep1Played = false;
                    _glanceStep2Played = false;
                    _glanceStep3Played = false;
                }

                float p = (t - shot4End) / (shot5End - shot4End);
                Vector3 rearBreakWorld = carriageRoot.TransformPoint(new Vector3(0f, -0.25f, 3.25f));
                Vector3 doorWorld = jammedDoorLeaf != null ? jammedDoorLeaf.position : carriageRoot.TransformPoint(new Vector3(2.14f, -0.28f, 1.45f));

                Vector3 localEye;
                Vector3 lookTarget;
                if (p < 0.45f)
                {
                    float gp = Mathf.SmoothStep(0f, 1f, p / 0.45f);
                    if (!_glanceStep1Played && gp > 0.20f)
                    {
                        _glanceStep1Played = true;
                        PlayOneShot(footstepClip, 0.65f);
                    }
                    localEye = Vector3.Lerp(CockpitStandLocalPos, new Vector3(0.08f, -0.18f, -0.10f), gp);
                    lookTarget = Vector3.Lerp(rearBreakWorld, doorWorld, Mathf.SmoothStep(0f, 1f, Mathf.Max(0f, (gp - 0.35f) / 0.65f)));
                }
                else
                {
                    float wp = Mathf.SmoothStep(0f, 1f, (p - 0.45f) / 0.55f);
                    if (!_glanceStep2Played && wp > 0.22f)
                    {
                        _glanceStep2Played = true;
                        PlayOneShot(footstepClip, 0.72f);
                    }
                    if (!_glanceStep3Played && wp > 0.70f)
                    {
                        _glanceStep3Played = true;
                        PlayOneShot(footstepClip, 0.78f);
                    }
                    float bob = Mathf.Abs(Mathf.Sin(wp * Mathf.PI * 2.5f)) * 0.045f;
                    localEye = Vector3.Lerp(new Vector3(0.08f, -0.18f, -0.10f), DoorStandLocalPos, wp) + new Vector3(0f, bob, 0f);
                    lookTarget = doorWorld;
                    SetSubtitle("Ada celah cahaya di pintu airlock kanan — aku harus keluar!", Mathf.Clamp01(wp * 2.0f));
                }

                Vector3 worldPos = carriageRoot.TransformPoint(localEye);
                SetVcamPose(vcamFppAction, worldPos, Quaternion.LookRotation((lookTarget - worldPos).normalized, Vector3.up), Mathf.Lerp(65f, 64f, p));
                SetNoiseGain(fppActionNoise, 0.45f);
                return;
            }

            // Transition to Interactive Airlock Breach
            SetSubtitle(string.Empty, 0f);
            _phase = IntroPhase.PryDoor;
            _phaseElapsed = 0f;
            _pryCount = 0;
            _pryCooldown = 0.24f;
            _autoPryTimer = 1.65f;
            SetFppHandsActive(true);
            UpdatePromptText();
        }

        private void UpdateShot1FadeOverlay(float p)
        {
            if (_fadeOverlay == null) return;
            float alpha;
            if (p < 0.22f) alpha = 1f;
            else if (p < 0.42f) alpha = Mathf.Lerp(1f, 0.58f, (p - 0.22f) / 0.20f);
            else if (p < 0.58f) alpha = Mathf.Lerp(0.58f, 0.94f, (p - 0.42f) / 0.16f);
            else if (p < 0.85f) alpha = Mathf.Lerp(0.94f, 0.36f, (p - 0.58f) / 0.27f);
            else alpha = Mathf.Lerp(0.36f, 0.82f, (p - 0.85f) / 0.15f);

            Color c = Color.Lerp(new Color(0.03f, 0.03f, 0.05f, 1f), WarmCreamColor, 0.14f);
            c.a = alpha;
            _fadeOverlay.color = c;
        }

        private void ApplyShot1Blackout(float p)
        {
            float breathe = Mathf.Sin(p * Mathf.PI * 2.5f) * 0.025f;
            Vector3 eyePos = carriageRoot.TransformPoint(SlumpedLocalPos + new Vector3(0f, breathe, 0f));
            Vector3 consoleWorld = cockpitConsoleLookTarget != null
                ? cockpitConsoleLookTarget.position
                : carriageRoot.TransformPoint(new Vector3(0.05f, -0.78f, -3.35f));
            Quaternion rot = Quaternion.LookRotation((consoleWorld - eyePos).normalized, Vector3.up) * Quaternion.Euler(0f, 0f, Mathf.Lerp(36f, 30f, p));
            SetVcamPose(vcamBlackout, eyePos, rot, Mathf.Lerp(72f, 69f, p));
            SetNoiseGain(blackoutNoise, 0.16f);
            if (p <= 0f)
            {
                mainCamera.transform.SetPositionAndRotation(eyePos, rot);
                mainCamera.fieldOfView = 72f;
            }
        }

        // -------------------------------------------------------------------------
        // ACT I FINALE : INTERACTIVE TACTILE DOOR BREACH
        // -------------------------------------------------------------------------
        private void UpdatePryDoorPhase(float dt)
        {
            if (player.enabled) player.enabled = false;
            _pryCooldown = Mathf.Max(0f, _pryCooldown - dt);
            _autoPryTimer -= dt;
            _pryJoltRemaining = Mathf.Max(0f, _pryJoltRemaining - dt);

            bool pressed = Keyboard.current != null &&
                           (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame);

            if ((pressed && _pryCooldown <= 0f) || _autoPryTimer <= 0f)
            {
                TriggerDoorPryImpulse();
            }

            _doorSlideCurrent = Mathf.MoveTowards(_doorSlideCurrent, _doorSlideTarget, dt * 1.85f);
            float rattle = _pryJoltRemaining > 0f ? Mathf.Sin(_totalElapsed * 55f) * (_pryJoltRemaining / 0.30f) * 3.5f : 0f;
            SetDoorState(_doorSlideCurrent, rattle);

            Vector3 camBasePos = carriageRoot.TransformPoint(DoorStandLocalPos);
            float joltNorm = _pryJoltRemaining / 0.30f;
            float heavePullback = joltNorm > 0.72f ? -0.055f * ((joltNorm - 0.72f) / 0.28f) : 0.045f * Mathf.Sin(joltNorm * Mathf.PI);
            Vector3 shakeOffset = joltNorm > 0f
                ? new Vector3(heavePullback + Mathf.Sin(_totalElapsed * 48f) * 0.03f, Mathf.Cos(_totalElapsed * 62f) * 0.03f, 0f) * joltNorm
                : Vector3.zero;
            Vector3 doorAim = carriageRoot.TransformPoint(new Vector3(2.18f, -0.28f, Mathf.Lerp(1.38f, 1.60f, _doorSlideCurrent)));
            Quaternion baseLook = Quaternion.LookRotation((doorAim - camBasePos).normalized, Vector3.up);
            SetVcamPose(
                vcamFppAction,
                camBasePos + shakeOffset,
                baseLook * Quaternion.Euler(joltNorm * 3.0f, 0f, rattle * 0.55f),
                Mathf.Lerp(64f, 67f, _doorSlideCurrent) - heavePullback * 18f);
            SetNoiseGain(fppActionNoise, 0.22f + joltNorm * 2.15f);

            if (_leftArmPivot != null && _rightArmPivot != null)
            {
                float shove = joltNorm > 0.72f
                    ? -0.07f * ((joltNorm - 0.72f) / 0.28f)
                    : Mathf.Sin((joltNorm / 0.72f) * Mathf.PI) * 0.27f;
                float idleBreath = Mathf.Sin(_totalElapsed * 3.5f) * 0.015f;
                _leftArmPivot.localPosition = new Vector3(-0.22f, -0.18f + idleBreath, 0.42f + shove);
                _rightArmPivot.localPosition = new Vector3(0.22f, -0.17f + idleBreath, 0.44f + shove);
                _leftArmPivot.localRotation = Quaternion.Euler(-14f - shove * 32f, 18f, -10f);
                _rightArmPivot.localRotation = Quaternion.Euler(-14f - shove * 32f, -16f, 10f);
            }

            if (_promptGroup != null) _promptGroup.alpha = Mathf.Clamp01(_phaseElapsed / 0.25f);

            if (_pryCount >= 3 && _doorSlideCurrent >= 0.96f)
            {
                SetDoorState(1f, 0f);
                SetNoiseGain(fppActionNoise, 0f);
                if (_promptGroup != null) _promptGroup.alpha = 0f;

                // Place player outside doorway threshold & turn PlayerController back on for Act II stumble
                player.ResetState(doorwayPlayerStart);
                player.enabled = true;
                SetKimiVisible(false);
                SetRightShieldHandOnly(true);

                _phase = IntroPhase.OutsideRecoveryAndPullback;
                _phaseElapsed = 0f;
                _activeOutsideShot = -1;
                _pullbackStarted = false;
                _collapseRecoveredPose = false;
                _exitFootstep1Played = false;
                _exitFootstep2Played = false;
            }
        }

        private void TriggerDoorPryImpulse()
        {
            if (_pryCount >= 3) return;
            _pryCount++;
            _pryCooldown = 0.28f;
            _autoPryTimer = 1.65f;
            _pryJoltRemaining = 0.30f;
            _caSpike = 0.55f;

            _doorSlideTarget = _pryCount == 1 ? 0.20f : _pryCount == 2 ? 0.48f : 1.0f;
            if (_pryCount < 3)
            {
                PlayOneShot(pryBumpClip, 0.88f);
                PlayOneShot(sparkBurstClip, 0.42f);
            }
            else
            {
                PlayOneShot(doorOpenBurstClip != null ? doorOpenBurstClip : pryBumpClip, 0.98f);
                PlayOneShot(sparkBurstClip, 0.65f);
            }
            UpdatePromptText();
        }

        // -------------------------------------------------------------------------
        // ACT II : FPP STUMBLE -> 3RD-PERSON COLLAPSE ("TERSUNGKUR") -> LOOK AROUND -> WALK
        // -------------------------------------------------------------------------
        private void UpdateOutsideRecoveryPhase(float dt)
        {
            const float shot7End = 1.50f;  // FPP Stumble Out + Daylight Shader Swap
            const float shot8End = 3.70f;  // 3rd-Person Collapse ("Tersungkur") onto knees on grass
            const float shot9End = 6.50f;  // Look around at crashed space train & sketchbook world
            const float pullbackDuration = 2.40f; // Hero orbit out to FollowCameraController
            const float shaderSwitchTime = 0.22f;

            float t = _phaseElapsed;

            // Daylight flash & renderer swap (Prolog_Renderer -> PC_Renderer)
            if (_fadeOverlay != null)
            {
                float flashAlpha = 0f;
                if (t >= 0.04f && t < shaderSwitchTime)
                {
                    flashAlpha = Mathf.Lerp(0f, 0.72f, (t - 0.04f) / (shaderSwitchTime - 0.04f));
                }
                else if (t >= shaderSwitchTime && t < 0.60f)
                {
                    flashAlpha = Mathf.Lerp(0.72f, 0f, (t - shaderSwitchTime) / (0.60f - shaderSwitchTime));
                }
                Color c = WarmCreamColor;
                c.a = flashAlpha;
                _fadeOverlay.color = c;
            }

            if (!_shaderRestoredForMeadow && t >= shaderSwitchTime)
            {
                _shaderRestoredForMeadow = true;
                ApplyCutsceneShaderState(false);
            }

            // Fade cabin audio smoothly outside
            float audioFade = 1f - Mathf.Clamp01(t / 1.75f);
            if (_fireSparkSource != null) _fireSparkSource.volume = 0.42f * audioFade;
            if (_airLeakSource != null) _airLeakSource.volume = 0.35f * audioFade;

            if (carriageCollider != null && player.transform.position.x > 4.65f)
            {
                carriageCollider.enabled = true;
            }

            // Shot 7 (0.00 - 1.50s): FPP Stumble Out Blinded by Daylight
            if (t < shot7End)
            {
                if (_activeOutsideShot != 7)
                {
                    _activeOutsideShot = 7;
                    SetActiveVcam(vcamFppAction, 0f, true);
                }

                if (t < 0.56f && _rightArmPivot != null)
                {
                    float shield = Mathf.Sin((t / 0.56f) * Mathf.PI);
                    _rightArmPivot.localPosition = Vector3.Lerp(new Vector3(0.24f, -0.34f, 0.36f), new Vector3(0.14f, 0.06f, 0.34f), shield);
                    _rightArmPivot.localRotation = Quaternion.Euler(Mathf.Lerp(-12f, 26f, shield), -32f, 38f * shield);
                }
                else
                {
                    SetFppHandsActive(false);
                }

                if (!_exitFootstep1Played && t > 0.15f)
                {
                    _exitFootstep1Played = true;
                    PlayOneShot(footstepClip, 0.58f);
                }
                if (!_exitFootstep2Played && t > 0.65f)
                {
                    _exitFootstep2Played = true;
                    PlayOneShot(footstepClip, 0.50f);
                }

                Vector3 flatTarget = new Vector3(meadowPlayerStop.x, player.transform.position.y, meadowPlayerStop.z);
                Vector3 dir = (flatTarget - player.transform.position);
                dir.y = 0f;
                float weave = Mathf.Sin(t * 7.8f) * 0.48f;
                player.SetScriptedWorldMove((dir.normalized + new Vector3(0f, 0f, weave)).normalized, true);

                float dropDown = t > 1.15f ? Mathf.SmoothStep(0f, 0.42f, (t - 1.15f) / (shot7End - 1.15f)) : 0f;
                float roll = Mathf.Sin(t * 7.2f) * 6.5f;
                float bob = Mathf.Sin(t * 10.5f) * 0.06f;
                Vector3 eyePos = player.transform.position + new Vector3(0.05f, 1.32f + bob - dropDown, Mathf.Sin(t * 7f) * 0.06f);
                Vector3 lookMeadow = player.transform.position + new Vector3(6.5f, 0.65f - dropDown * 0.8f, -0.35f);
                SetVcamPose(vcamFppAction, eyePos, Quaternion.LookRotation((lookMeadow - eyePos).normalized, Vector3.up) * Quaternion.Euler(0f, 0f, roll), 67f);
                SetNoiseGain(fppActionNoise, 0.78f);
                SetSubtitle("Silau sekali... dunia macam apa di luar sini?!", Mathf.Clamp01((t - 0.42f) / 0.30f));
                return;
            }

            // Shot 8 (1.50 - 3.70s): 3rd-Person Low-Angle Hero Cut -> Kimi Collapses ("Tersungkur") onto Grass!
            if (t < shot8End)
            {
                if (_activeOutsideShot != 8)
                {
                    _activeOutsideShot = 8;
                    player.ClearScriptedMove();
                    player.enabled = false;
                    player.transform.rotation = Quaternion.Euler(0f, 92f, 0f);
                    SetFppHandsActive(false);
                    SetKimiVisible(true);
                    PlayIntroAnim("HitFlinch", 0.04f);
                    PlayOneShot(powerOutageClip, 0.42f);
                    SetNoiseGain(fppActionNoise, 0f);
                    SetActiveVcam(vcamOutsideCollapse, 0.12f, false);
                }

                float p = (t - shot7End) / (shot8End - shot7End);
                // Smoothly drop from HitFlinch right into low kneeling CrouchRecover ("tersungkur" panting on grass, avoiding wide-leg Death01 start)
                if (!_collapseRecoveredPose && (t - shot7End) >= 0.18f)
                {
                    _collapseRecoveredPose = true;
                    PlayIntroAnim("CrouchRecover", 0.22f);
                }

                Vector3 camPos = player.transform.position + Vector3.Lerp(new Vector3(3.8f, 0.72f, -2.9f), new Vector3(4.1f, 0.88f, -2.5f), p);
                Vector3 focus = player.transform.position + Vector3.up * 0.68f;
                SetVcamPose(vcamOutsideCollapse, camPos, Quaternion.LookRotation((focus - camPos).normalized, Vector3.up), Mathf.Lerp(47f, 43f, p));
                SetNoiseGain(collapseNoise, 0.25f);
                SetSubtitle("Ugh... kakiku lemas... syukurlah aku masih hidup.", Mathf.Clamp01(p * 2.2f));
                return;
            }

            // Shot 9 (3.70 - 6.50s): Over-Shoulder Orbit -> Rises Slowly & Looks Around at Crashed Space Train & World
            if (t < shot9End)
            {
                if (_activeOutsideShot != 9)
                {
                    _activeOutsideShot = 9;
                    SetNoiseGain(collapseNoise, 0f);
                    PlayIntroAnim("Idle", 0.48f);
                    SetActiveVcam(vcamLookAroundPullback, 0.45f, false);
                }

                float p = (t - shot8End) / (shot9End - shot8End);
                // Rotate Kimi left toward wrecked train (yaw 12 deg), then right across meadow (yaw 146 deg), then center (90 deg)
                float yaw;
                if (p < 0.25f) yaw = Mathf.SmoothStep(92f, 92f, p / 0.25f);
                else if (p < 0.52f) yaw = Mathf.SmoothStep(92f, 12f, (p - 0.25f) / 0.27f);
                else if (p < 0.82f) yaw = Mathf.SmoothStep(12f, 146f, (p - 0.52f) / 0.30f);
                else yaw = Mathf.SmoothStep(146f, 90f, (p - 0.82f) / 0.18f);
                player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

                float orbitAngle = Mathf.Lerp(-28f, 34f, Mathf.SmoothStep(0f, 1f, p)) * Mathf.Deg2Rad;
                Vector3 orbitOffset = new Vector3(Mathf.Cos(orbitAngle) * 3.8f, Mathf.Lerp(1.35f, 1.85f, p), -Mathf.Sin(orbitAngle) * 3.4f - 1.2f);
                Vector3 camPos = player.transform.position + new Vector3(3.4f, orbitOffset.y, -2.6f) + new Vector3(orbitOffset.x * 0.35f, 0f, orbitOffset.z * 0.25f);
                Vector3 focus = player.transform.position + Vector3.up * 1.05f;
                SetVcamPose(vcamLookAroundPullback, camPos, Quaternion.LookRotation((focus - camPos).normalized, Vector3.up), Mathf.Lerp(43f, 38f, p));
                SetNoiseGain(lookPullbackNoise, 0.18f);
                SetSubtitle("Langit... padang rumput kertas?! Tempat apa ini...?", Mathf.Clamp01((p - 0.12f) * 3f));
                return;
            }

            // Shot 10 (6.50 - 8.90s): Normal Composed Walk + Sweeping Hero Pullback -> FollowCameraController
            if (!_pullbackStarted)
            {
                _pullbackStarted = true;
                SetSubtitle(string.Empty, 0f);
                player.enabled = true;
                PlayIntroAnim("Walk", 0.22f);
                Transform refT = vcamLookAroundPullback != null ? vcamLookAroundPullback.transform : mainCamera.transform;
                _pullbackStartPos = refT.position;
                _pullbackStartRot = refT.rotation;
                SetActiveVcam(vcamLookAroundPullback, 0f, true);
            }

            float pullT = Mathf.Clamp01((t - shot9End) / pullbackDuration);
            float smooth = pullT * pullT * (3f - 2f * pullT);

            Vector3 walkTarget = new Vector3(meadowPlayerStop.x, player.transform.position.y, meadowPlayerStop.z);
            Vector3 walkDelta = walkTarget - player.transform.position;
            walkDelta.y = 0f;
            if (walkDelta.sqrMagnitude > 0.04f && pullT < 0.92f)
            {
                player.SetScriptedWorldMove(walkDelta.normalized, true);
            }
            else
            {
                player.ClearScriptedMove();
                PlayIntroAnim("Idle", 0.20f);
            }

            Vector3 p0 = _pullbackStartPos;
            Vector3 p1 = player.transform.position + new Vector3(13.5f, 4.6f, -4.4f);
            Vector3 p2 = player.transform.position + _gameplayFollowOffset;
            float inv = 1f - smooth;
            Vector3 pullCamPos = (inv * inv) * p0 + (2f * inv * smooth) * p1 + (smooth * smooth) * p2;

            Vector3 pullFocus = player.transform.position + Vector3.up * 0.90f;
            Quaternion lookAtKimi = Quaternion.LookRotation((pullFocus - pullCamPos).normalized, Vector3.up);
            Quaternion pullRot = pullT < 0.25f
                ? Quaternion.Slerp(_pullbackStartRot, lookAtKimi, Mathf.SmoothStep(0f, 1f, pullT / 0.25f))
                : Quaternion.Slerp(lookAtKimi, _gameplayCamRot, Mathf.SmoothStep(0f, 1f, (pullT - 0.25f) / 0.75f));

            SetVcamPose(vcamLookAroundPullback, pullCamPos, pullRot, Mathf.Lerp(38f, _gameplayFov, smooth));
            SetNoiseGain(lookPullbackNoise, Mathf.Lerp(0.18f, 0f, smooth));

            if (pullT >= 1f)
            {
                FinishIntro();
            }
        }

        // -------------------------------------------------------------------------
        // RUNTIME ANIMATOR / CAMERA / SHADER / AUDIO HELPERS
        // -------------------------------------------------------------------------
        private void PositionKimiInCockpit(Vector3 localPos, Vector3 lookTargetWorld, bool standPose = false)
        {
            Vector3 worldPos = carriageRoot.TransformPoint(localPos);
            player.ResetState(worldPos);
            Physics.SyncTransforms();
            Vector3 flatLook = lookTargetWorld - player.transform.position;
            flatLook.y = 0f;
            if (flatLook.sqrMagnitude > 0.001f)
            {
                player.transform.rotation = Quaternion.LookRotation(flatLook.normalized, Vector3.up);
            }
            if (standPose && kimiAnimator != null)
            {
                kimiAnimator.transform.localPosition = _origVisualLocalPos;
                kimiAnimator.transform.localRotation = _origVisualLocalRot;
            }
        }

        private void EnableIntroAnimator(bool enable)
        {
            if (kimiAnimator == null) return;

            if (enable && !_introAnimatorActive)
            {
                _origAnimatorController = kimiAnimator.runtimeAnimatorController;
                _origApplyRootMotion = kimiAnimator.applyRootMotion;
                _origVisualLocalPos = kimiAnimator.transform.localPosition;
                _origVisualLocalRot = kimiAnimator.transform.localRotation;

                if (kimiAnimatorView != null) kimiAnimatorView.enabled = false;
                kimiAnimator.applyRootMotion = false;
                if (introAnimatorController != null)
                {
                    kimiAnimator.runtimeAnimatorController = introAnimatorController;
                }
                _introAnimatorActive = true;
                _currentIntroAnim = null;
            }
            else if (!enable && _introAnimatorActive)
            {
                kimiAnimator.runtimeAnimatorController = _origAnimatorController;
                kimiAnimator.applyRootMotion = _origApplyRootMotion;
                kimiAnimator.transform.localPosition = _origVisualLocalPos;
                kimiAnimator.transform.localRotation = _origVisualLocalRot;
                if (kimiAnimatorView != null) kimiAnimatorView.enabled = true;
                _introAnimatorActive = false;
                _currentIntroAnim = null;
            }
        }

        private void PlayIntroAnim(string stateName, float fadeSeconds)
        {
            if (!_introAnimatorActive || kimiAnimator == null || string.IsNullOrEmpty(stateName) || _currentIntroAnim == stateName)
            {
                return;
            }
            _currentIntroAnim = stateName;
            kimiAnimator.CrossFadeInFixedTime(stateName, fadeSeconds, 0);
        }

        private void ClearFadeOverlay()
        {
            if (_fadeOverlay != null)
            {
                Color c = WarmCreamColor;
                c.a = 0f;
                _fadeOverlay.color = c;
            }
        }

        private void DisableForeignCamerasAndListeners()
        {
            if (mainCamera == null) return;
            mainCamera.enabled = true;
            mainCamera.depth = Mathf.Max(mainCamera.depth, 0f);
            foreach (Camera cam in FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (cam != null && cam != mainCamera) cam.enabled = false;
            }

            AudioListener mainListener = mainCamera.GetComponent<AudioListener>();
            foreach (AudioListener listener in FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (listener != null && listener != mainListener) listener.enabled = false;
            }
        }

        private AudioSource Create2DAudioSource(string channelName, bool loop, float volume, bool addLowPass)
        {
            var go = new GameObject($"IntroAudio_{channelName}");
            go.transform.SetParent(transform, false);
            _audioChannelObjects.Add(go);

            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.loop = loop;
            src.volume = volume;
            if (addLowPass)
            {
                var lpf = go.AddComponent<AudioLowPassFilter>();
                lpf.cutoffFrequency = 360f;
                lpf.lowpassResonanceQ = 1.15f;
                _lowPassFilters.Add(lpf);
            }
            return src;
        }

        private void BuildProceduralClips()
        {
            const int sr = 22050;
            int ringSamples = sr * 2;
            _proceduralRingClip = AudioClip.Create("ConcussionRing", ringSamples, 1, sr, false);
            var ringData = new float[ringSamples];
            for (int i = 0; i < ringSamples; i++)
            {
                float t = (float)i / sr;
                float mod = 0.78f + 0.22f * Mathf.Sin(t * 2f * Mathf.PI * 1.5f);
                ringData[i] = Mathf.Sin(t * 2f * Mathf.PI * 3750f) * 0.08f * mod;
            }
            _proceduralRingClip.SetData(ringData, 0);

            int heartSamples = (int)(sr * 0.65f);
            _proceduralHeartClip = AudioClip.Create("HeartbeatThump", heartSamples, 1, sr, false);
            var heartData = new float[heartSamples];
            for (int i = 0; i < heartSamples; i++)
            {
                float t = (float)i / sr;
                float b1 = Mathf.Exp(-t * 24f) * Mathf.Sin(t * 2f * Mathf.PI * 52f);
                float t2 = t - 0.18f;
                float b2 = t2 > 0f ? Mathf.Exp(-t2 * 28f) * Mathf.Sin(t2 * 2f * Mathf.PI * 44f) * 0.72f : 0f;
                heartData[i] = Mathf.Clamp((b1 + b2) * 0.85f, -1f, 1f);
            }
            _proceduralHeartClip.SetData(heartData, 0);
        }

        private void SetAudioLowPassCutoff(float cutoffHz)
        {
            _currentCutoff = cutoffHz;
            for (int i = 0; i < _lowPassFilters.Count; i++)
            {
                if (_lowPassFilters[i] != null) _lowPassFilters[i].cutoffFrequency = cutoffHz;
            }
        }

        private void StartCabinAudio()
        {
            if (_fireSparkSource != null && sparkLoopClip != null)
            {
                _fireSparkSource.clip = sparkLoopClip;
                _fireSparkSource.Play();
            }
            if (_airLeakSource != null && airLeakClip != null)
            {
                _airLeakSource.clip = airLeakClip;
                _airLeakSource.Play();
            }
            if (_ringingSource != null && _proceduralRingClip != null)
            {
                _ringingSource.clip = _proceduralRingClip;
                _ringingSource.volume = 0.22f;
                _ringingSource.Play();
            }
            if (powerOutageClip != null) PlayOneShot(powerOutageClip, 0.55f);
        }

        private void UpdateCabinAlarm(float t, float dt)
        {
            if (_phase == IntroPhase.CockpitMultiShot || _phase == IntroPhase.PryDoor)
            {
                if (alarmClip != null && t >= _nextAlarmBeepTime)
                {
                    if (_alarmSource != null) _alarmSource.PlayOneShot(alarmClip, 0.44f);
                    _nextAlarmBeepTime = t + 1.55f;
                }
            }

            if (_bgmSource != null && suspenseBgmClip != null && _bgmSource.isPlaying)
            {
                float targetVol = _phase == IntroPhase.OutsideRecoveryAndPullback ? 0.08f : 0.16f;
                _bgmSource.volume = Mathf.MoveTowards(_bgmSource.volume, targetVol, dt * 0.12f);
            }
        }

        private void StopCabinAudio()
        {
            if (_alarmSource != null) _alarmSource.Stop();
            if (_fireSparkSource != null) _fireSparkSource.Stop();
            if (_airLeakSource != null) _airLeakSource.Stop();
            if (_ringingSource != null) _ringingSource.Stop();
            if (_bgmSource != null) _bgmSource.Stop();
        }

        private void UpdateCabinLighting(float t, float dt)
        {
            _fireFlashBoost = Mathf.Max(0f, _fireFlashBoost - dt * 5.2f);
            if (cabinEmergencyLight != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 8.5f);
                cabinEmergencyLight.intensity = _baseEmergencyIntensity * Mathf.Lerp(0.20f, 1.45f, pulse);
            }
            if (cockpitFireLight != null)
            {
                float flicker = Mathf.PerlinNoise(t * 15f, 2.7f);
                cockpitFireLight.intensity = _baseFireIntensity * (Mathf.Lerp(0.55f, 1.35f, flicker) + _fireFlashBoost);
            }
        }

        private void SetupRuntimeVolumeOverrides()
        {
            if (cutscenePostProcessVolume == null || cutscenePostProcessVolume.sharedProfile == null) return;
            if (_runtimeVolumeProfile == null)
            {
                _runtimeVolumeProfile = Instantiate(cutscenePostProcessVolume.sharedProfile);
                cutscenePostProcessVolume.profile = _runtimeVolumeProfile;
            }
            if (!_runtimeVolumeProfile.TryGet(out _volVignette)) _volVignette = _runtimeVolumeProfile.Add<Vignette>(true);
            if (!_runtimeVolumeProfile.TryGet(out _volChromatic)) _volChromatic = _runtimeVolumeProfile.Add<ChromaticAberration>(true);
            if (!_runtimeVolumeProfile.TryGet(out _volDistortion)) _volDistortion = _runtimeVolumeProfile.Add<LensDistortion>(true);
        }

        private void UpdateTraumaPostProcess(float dt)
        {
            _caSpike = Mathf.Max(0f, _caSpike - dt * 2.2f);
            if (_shaderRestoredForMeadow || _runtimeVolumeProfile == null) return;

            float baseVignette = _phase == IntroPhase.CockpitMultiShot && _phaseElapsed < 6.45f
                ? Mathf.Lerp(0.68f, 0.36f, _phaseElapsed / 6.45f) + Mathf.Sin(_totalElapsed * 5.2f) * 0.04f
                : 0.24f;
            float baseCa = _phase == IntroPhase.CockpitMultiShot && _phaseElapsed < 6.45f
                ? Mathf.Lerp(0.85f, 0.22f, _phaseElapsed / 6.45f)
                : 0.12f;
            float dist = _phase == IntroPhase.CockpitMultiShot && _phaseElapsed < 5.15f
                ? Mathf.Lerp(-0.24f, -0.04f, _phaseElapsed / 5.15f)
                : 0f;

            if (_volVignette != null) _volVignette.intensity.Override(Mathf.Clamp01(baseVignette));
            if (_volChromatic != null) _volChromatic.intensity.Override(Mathf.Clamp01(baseCa + _caSpike));
            if (_volDistortion != null) _volDistortion.intensity.Override(dist);
        }

        private void SetDoorState(float openProgress, float rattleDeg)
        {
            if (jammedDoorLeaf == null) return;
            jammedDoorLeaf.localPosition = Vector3.Lerp(doorJammedLocalPos, doorOpenLocalPos, openProgress);
            Vector3 euler = Vector3.Lerp(doorJammedLocalEuler, doorOpenLocalEuler, openProgress);
            euler.z += rattleDeg;
            jammedDoorLeaf.localRotation = Quaternion.Euler(euler);
        }

        private void SetActiveVcam(CinemachineCamera activeCam, float blendSeconds, bool instantCut)
        {
            if (cinemachineBrain != null)
            {
                cinemachineBrain.DefaultBlend = instantCut
                    ? new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f)
                    : new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, blendSeconds);
            }

            SetVcamPriority(vcamBlackout, vcamBlackout == activeCam ? 40 : 10);
            SetVcamPriority(vcamCabin3rdPerson, vcamCabin3rdPerson == activeCam ? 40 : 10);
            SetVcamPriority(vcamFppAction, vcamFppAction == activeCam ? 40 : 10);
            SetVcamPriority(vcamOutsideCollapse, vcamOutsideCollapse == activeCam ? 40 : 10);
            SetVcamPriority(vcamLookAroundPullback, vcamLookAroundPullback == activeCam ? 40 : 10);
        }

        private static void SetVcamPriority(CinemachineCamera vcam, int priority)
        {
            if (vcam != null) vcam.Priority = new PrioritySettings { Enabled = true, Value = priority };
        }

        private static void SetNoiseGain(CinemachineBasicMultiChannelPerlin noise, float gain)
        {
            if (noise != null) noise.AmplitudeGain = gain;
        }

        private void SetVcamPose(CinemachineCamera vcam, Vector3 worldPos, Quaternion worldRot, float fov)
        {
            if (vcam != null)
            {
                vcam.transform.SetPositionAndRotation(worldPos, worldRot);
                var lens = vcam.Lens;
                lens.FieldOfView = fov;
                vcam.Lens = lens;
            }
            else if (mainCamera != null)
            {
                mainCamera.transform.SetPositionAndRotation(worldPos, worldRot);
                mainCamera.fieldOfView = fov;
            }
        }

        private void ApplyCutsceneShaderState(bool usePrologShader)
        {
            if (_urpCameraData == null && mainCamera != null)
            {
                _urpCameraData = mainCamera.GetComponent<UniversalAdditionalCameraData>();
            }

            if (_urpCameraData != null)
            {
                if (usePrologShader)
                {
                    if (!_savedRenderState)
                    {
                        _origRenderPostProcessing = _urpCameraData.renderPostProcessing;
                        _savedRenderState = true;
                    }
                    if (cutsceneRendererIndex >= 0) _urpCameraData.SetRenderer(cutsceneRendererIndex);
                    _urpCameraData.renderPostProcessing = true;
                }
                else
                {
                    _urpCameraData.SetRenderer(gameplayRendererIndex >= 0 ? gameplayRendererIndex : 0);
                    if (_savedRenderState) _urpCameraData.renderPostProcessing = _origRenderPostProcessing;
                }
            }

            if (cutscenePostProcessVolume != null)
            {
                cutscenePostProcessVolume.weight = usePrologShader ? 1f : 0f;
            }
        }

        private void RestoreSafetyState()
        {
            ApplyCutsceneShaderState(false);
            EnableIntroAnimator(false);

            if (cinemachineBrain != null) cinemachineBrain.enabled = false;
            SetVcamPriority(vcamBlackout, 10);
            SetVcamPriority(vcamCabin3rdPerson, 10);
            SetVcamPriority(vcamFppAction, 10);
            SetVcamPriority(vcamOutsideCollapse, 10);
            SetVcamPriority(vcamLookAroundPullback, 10);

            SetKimiVisible(true);
            if (carriageCollider != null) carriageCollider.enabled = true;

            if (player != null)
            {
                player.enabled = true;
                player.ClearScriptedMove();
            }

            if (inputReader != null) inputReader.enabled = true;

            if (followCamera != null && !followCamera.enabled)
            {
                if (mainCamera != null && _gameplayCamRot != default)
                {
                    mainCamera.transform.rotation = _gameplayCamRot;
                }
                followCamera.enabled = true;
                followCamera.SetBaseFieldOfView(_gameplayFov > 0f ? _gameplayFov : 19.7f);
                followCamera.SnapToTarget();
            }
        }

        private void FinishIntro()
        {
            if (!_completed && (_phase == IntroPhase.CockpitMultiShot || _phase == IntroPhase.PryDoor))
            {
                SetDoorState(1f, 0f);
                if (player != null)
                {
                    player.enabled = true;
                    player.ResetState(meadowPlayerStop);
                }
            }

            _phase = IntroPhase.Done;
            _completed = true;
            StopCabinAudio();
            RestoreSafetyState();

            if (_fppHandsRoot != null)
            {
                Destroy(_fppHandsRoot);
                _fppHandsRoot = null;
            }
            if (_uiCanvas != null)
            {
                Destroy(_uiCanvas.gameObject);
                _uiCanvas = null;
            }

            CleanupRuntimeResources();
            enabled = false;
        }

        private void CleanupRuntimeResources()
        {
            if (_runtimeVolumeProfile != null) { Destroy(_runtimeVolumeProfile); _runtimeVolumeProfile = null; }
            if (_proceduralRingClip != null) { Destroy(_proceduralRingClip); _proceduralRingClip = null; }
            if (_proceduralHeartClip != null) { Destroy(_proceduralHeartClip); _proceduralHeartClip = null; }
            for (int i = 0; i < _audioChannelObjects.Count; i++)
            {
                if (_audioChannelObjects[i] != null) Destroy(_audioChannelObjects[i]);
            }
            _audioChannelObjects.Clear();
            _lowPassFilters.Clear();
        }

        private void CacheKimiRenderers()
        {
            if (player == null) return;
            _kimiRenderers = player.GetComponentsInChildren<Renderer>(true);
        }

        private void SetKimiVisible(bool visible)
        {
            if (_kimiVisible == visible || _kimiRenderers == null) return;
            _kimiVisible = visible;
            for (int i = 0; i < _kimiRenderers.Length; i++)
            {
                if (_kimiRenderers[i] != null) _kimiRenderers[i].enabled = visible;
            }
        }

        private void SetFppHandsActive(bool active)
        {
            if (_fppHandsRoot != null) _fppHandsRoot.SetActive(active);
            if (_leftArmPivot != null) _leftArmPivot.gameObject.SetActive(active);
            if (_rightArmPivot != null) _rightArmPivot.gameObject.SetActive(active);
        }

        private void SetRightShieldHandOnly(bool active)
        {
            if (_fppHandsRoot != null) _fppHandsRoot.SetActive(active);
            if (_leftArmPivot != null) _leftArmPivot.gameObject.SetActive(false);
            if (_rightArmPivot != null) _rightArmPivot.gameObject.SetActive(active);
        }

        private void SetSubtitle(string text, float alpha)
        {
            if (_subtitleText == null || _subtitleGroup == null) return;
            _subtitleText.text = text;
            _subtitleGroup.alpha = Mathf.Clamp01(alpha);
        }

        private void UpdatePromptText()
        {
            if (_promptText == null) return;
            string pips = _pryCount == 0 ? "[ ○ ○ ○ ]" : _pryCount == 1 ? "[ ● ○ ○ ]" : _pryCount == 2 ? "[ ● ● ○ ]" : "[ ● ● ● ]";
            _promptText.text = $"Tekan [E] / [Space] — Paksa buka pintu  {pips}";
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (_sfxSource != null && clip != null) _sfxSource.PlayOneShot(clip, volume);
        }

        private void BuildUi()
        {
            var canvasGo = new GameObject("StrandedTrainIntroCanvas");
            _uiCanvas = canvasGo.AddComponent<Canvas>();
            _uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _uiCanvas.sortingOrder = 60;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var imgGo = new GameObject("WarmCreamFade");
            imgGo.transform.SetParent(canvasGo.transform, false);
            var rt = imgGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _fadeOverlay = imgGo.AddComponent<Image>();
            _fadeOverlay.color = new Color(0.03f, 0.03f, 0.05f, 1f);
            _fadeOverlay.raycastTarget = false;

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _promptText = CreateHudText(canvasGo.transform, "DoorPryPrompt", uiFont, 30, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(920f, 68f), WarmCreamColor);
            _promptGroup = _promptText.gameObject.AddComponent<CanvasGroup>();
            _promptGroup.alpha = 0f;
            UpdatePromptText();

            _subtitleText = CreateHudText(canvasGo.transform, "DramaticSubtitle", uiFont, 33, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1420f, 84f), WarmCreamColor);
            _subtitleGroup = _subtitleText.gameObject.AddComponent<CanvasGroup>();
            _subtitleGroup.alpha = 0f;

            var skipHint = CreateHudText(canvasGo.transform, "SkipHint", uiFont, 20, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-110f, -34f), new Vector2(180f, 40f), new Color(WarmCreamColor.r, WarmCreamColor.g, WarmCreamColor.b, 0.58f));
            skipHint.text = "[Tab] Lewati";
        }

        private static Text CreateHudText(Transform parent, string name, Font font, int fontSize, Vector2 anchor, Vector2 pivot, Vector2 anchoredPos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.raycastTarget = false;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.04f, 0.05f, 0.08f, 0.94f);
            outline.effectDistance = new Vector2(2f, -2f);
            return txt;
        }

        private void BuildFppHands()
        {
            _fppHandsRoot = new GameObject("IntroFppHands");
            _fppHandsRoot.transform.SetParent(mainCamera.transform, false);

            _leftArmPivot = CreatePaperArm("LeftArm", new Vector3(-0.22f, -0.18f, 0.42f), new Vector3(-14f, 18f, -10f));
            _rightArmPivot = CreatePaperArm("RightArm", new Vector3(0.22f, -0.17f, 0.44f), new Vector3(-14f, -16f, 10f));
        }

        private Transform CreatePaperArm(string name, Vector3 localPos, Vector3 localEuler)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(_fppHandsRoot.transform, false);
            pivot.localPosition = localPos;
            pivot.localRotation = Quaternion.Euler(localEuler);

            CreateArmBlock("Sleeve", pivot, new Vector3(0f, 0f, 0.04f), new Vector3(0.085f, 0.085f, 0.24f), cuffMaterial);
            CreateArmBlock("Cuff", pivot, new Vector3(0f, 0f, 0.17f), new Vector3(0.095f, 0.095f, 0.045f), handMaterial);
            CreateArmBlock("Palm", pivot, new Vector3(0f, 0.01f, 0.23f), new Vector3(0.085f, 0.095f, 0.075f), handMaterial);
            return pivot;
        }

        private static void CreateArmBlock(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
