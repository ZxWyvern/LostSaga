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
    /// Subnautica-inspired First-Person opening inside Kereta patahan's wrecked cockpit in PrototypeScene:
    /// 0) Unconscious blackout/blinks on the tilted floor looking at the burning kendali console + alarm,
    /// 1) Slowly rising up, glancing at the pulled brake lever, turning and stepping toward the jammed door,
    /// 2) Forcing open the jammed door (press [E]/[Space] 3x or auto-pry fallback),
    /// 3) Stepping out onto PaperGrass while fading cabin alarm audio and smoothly zooming out to FollowCameraController.
    /// </summary>
    public sealed class StrandedTrainIntroController : MonoBehaviour
    {
        private enum IntroPhase
        {
            UnconsciousBlackout = 0,
            StandAndTurnToDoor = 1,
            PryDoor = 2,
            StepOutAndPullback = 3,
            Done = 4
        }

        [Header("Scene References")]
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerInputReader inputReader;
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
        [SerializeField] private CinemachineCamera vcamStandAndDoor;
        [SerializeField] private CinemachineCamera vcamStepOut;
        [SerializeField] private CinemachineBasicMultiChannelPerlin blackoutNoise;
        [SerializeField] private CinemachineBasicMultiChannelPerlin standDoorNoise;
        [SerializeField] private CinemachineBasicMultiChannelPerlin stepOutNoise;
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

        private GameObject _fppHandsRoot;
        private Transform _leftArmPivot;
        private Transform _rightArmPivot;
        private AudioSource _sfxSource;
        private AudioSource _alarmSource;
        private AudioSource _fireSparkSource;
        private AudioSource _airLeakSource;

        private int _pryCount;
        private float _pryCooldown;
        private float _autoPryTimer;
        private float _pryJoltRemaining;
        private float _doorSlideCurrent;
        private float _doorSlideTarget;
        private float _baseEmergencyIntensity;
        private float _baseFireIntensity;
        private float _nextAlarmBeepTime;

        private Vector3 _pullbackStartPos;
        private Quaternion _pullbackStartRot;
        private bool _pullbackStarted;
        private bool _shaderRestoredForMeadow;
        private UniversalAdditionalCameraData _urpCameraData;
        private bool _savedRenderState;
        private bool _origRenderPostProcessing;

        private void Awake()
        {
            if (player == null)
            {
                player = FindFirstObjectByType<PlayerController>();
            }

            if (inputReader == null && player != null)
            {
                inputReader = player.GetComponent<PlayerInputReader>();
            }

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            DisableForeignCamerasAndListeners();

            if (followCamera == null && mainCamera != null)
            {
                followCamera = mainCamera.GetComponent<FollowCameraController>();
            }

            if (cinemachineBrain == null && mainCamera != null)
            {
                cinemachineBrain = mainCamera.GetComponent<CinemachineBrain>();
            }

            if (mainCamera != null)
            {
                _urpCameraData = mainCamera.GetComponent<UniversalAdditionalCameraData>();
            }

            if (cabinEmergencyLight != null)
            {
                _baseEmergencyIntensity = cabinEmergencyLight.intensity;
            }

            if (cockpitFireLight != null)
            {
                _baseFireIntensity = cockpitFireLight.intensity;
            }

            _sfxSource = Create2DAudioSource(false, 1f);
            _alarmSource = Create2DAudioSource(true, 0.36f);
            _fireSparkSource = Create2DAudioSource(true, 0.42f);
            _airLeakSource = Create2DAudioSource(true, 0.35f);
        }

        private void DisableForeignCamerasAndListeners()
        {
            if (mainCamera == null)
            {
                return;
            }

            mainCamera.enabled = true;
            mainCamera.depth = Mathf.Max(mainCamera.depth, 0f);
            foreach (Camera cam in FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (cam != null && cam != mainCamera)
                {
                    cam.enabled = false;
                }
            }

            AudioListener mainListener = mainCamera.GetComponent<AudioListener>();
            foreach (AudioListener listener in FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (listener != null && listener != mainListener)
                {
                    listener.enabled = false;
                }
            }
        }

        private AudioSource Create2DAudioSource(bool loop, float volume)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.loop = loop;
            src.volume = volume;
            return src;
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

            if (cinemachineBrain != null)
            {
                cinemachineBrain.enabled = true;
            }

            ApplyCutsceneShaderState(true);
            SetActiveVcam(vcamBlackout, 0f, true);

            CacheKimiRenderers();
            SetKimiVisible(false);

            if (carriageCollider != null)
            {
                carriageCollider.enabled = false;
            }

            if (inputReader != null)
            {
                inputReader.enabled = false;
            }

            SetDoorState(0f, 0f);
            BuildUi();
            BuildFppHands();
            SetFppHandsActive(false);
            StartCabinAudio();

            _phase = IntroPhase.UnconsciousBlackout;
            _phaseElapsed = 0f;
            _totalElapsed = 0f;
            _shaderRestoredForMeadow = false;
            _nextAlarmBeepTime = 0.25f;
            ApplyBlackoutCamera(0f);
        }

        private void Update()
        {
            if (_completed || _phase == IntroPhase.Done)
            {
                return;
            }

            float dt = Time.deltaTime;
            _phaseElapsed += dt;
            _totalElapsed += dt;

            UpdateCabinLighting(_totalElapsed);
            UpdateCabinAlarm(_totalElapsed);

            switch (_phase)
            {
                case IntroPhase.UnconsciousBlackout:
                    UpdateUnconsciousBlackoutPhase();
                    break;
                case IntroPhase.StandAndTurnToDoor:
                    UpdateStandAndTurnPhase();
                    break;
                case IntroPhase.PryDoor:
                    UpdatePryDoorPhase(dt);
                    break;
                case IntroPhase.StepOutAndPullback:
                    UpdateStepOutAndPullbackPhase(dt);
                    break;
            }
        }

        private void OnDisable()
        {
            StopCabinAudio();
            RestoreSafetyState();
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
        }

        private void UpdateCabinAlarm(float t)
        {
            if (_phase == IntroPhase.UnconsciousBlackout || _phase == IntroPhase.StandAndTurnToDoor || _phase == IntroPhase.PryDoor)
            {
                if (alarmClip != null && t >= _nextAlarmBeepTime)
                {
                    if (_alarmSource != null)
                    {
                        _alarmSource.PlayOneShot(alarmClip, 0.42f);
                    }

                    _nextAlarmBeepTime = t + 1.55f;
                }
            }
        }

        private void StopCabinAudio()
        {
            if (_alarmSource != null) _alarmSource.Stop();
            if (_fireSparkSource != null) _fireSparkSource.Stop();
            if (_airLeakSource != null) _airLeakSource.Stop();
        }

        private void UpdateUnconsciousBlackoutPhase()
        {
            const float blackoutDuration = 1.95f;
            float p = Mathf.Clamp01(_phaseElapsed / blackoutDuration);

            // Subnautica-like groggy eyelid blink (dark/cream fade in -> half blink -> open clearly)
            if (_fadeOverlay != null)
            {
                float alpha;
                if (p < 0.25f)
                {
                    alpha = Mathf.Lerp(1f, 0.35f, p / 0.25f);
                }
                else if (p < 0.45f)
                {
                    alpha = Mathf.Lerp(0.35f, 0.78f, (p - 0.25f) / 0.20f);
                }
                else
                {
                    alpha = Mathf.Lerp(0.78f, 0f, Mathf.Clamp01((p - 0.45f) / 0.45f));
                }

                Color c = Color.Lerp(new Color(0.05f, 0.05f, 0.07f, 1f), WarmCreamColor, 0.25f);
                c.a = alpha;
                _fadeOverlay.color = c;
            }

            ApplyBlackoutCamera(p);

            if (p >= 1f)
            {
                if (_fadeOverlay != null)
                {
                    Color clear = WarmCreamColor;
                    clear.a = 0f;
                    _fadeOverlay.color = clear;
                }

                if (blackoutNoise != null) blackoutNoise.AmplitudeGain = 0f;
                SetActiveVcam(vcamStandAndDoor, 0.35f, false);
                _phase = IntroPhase.StandAndTurnToDoor;
                _phaseElapsed = 0f;
            }
        }

        private void ApplyBlackoutCamera(float p)
        {
            float breathe = Mathf.Sin(p * Mathf.PI * 2f) * 0.03f;
            Vector3 eyePos = carriageRoot.TransformPoint(SlumpedLocalPos + new Vector3(0f, breathe, 0f));

            Vector3 consoleWorld = cockpitConsoleLookTarget != null
                ? cockpitConsoleLookTarget.position
                : carriageRoot.TransformPoint(new Vector3(0.05f, -0.78f, -3.35f));
            Quaternion lookConsole = Quaternion.LookRotation((consoleWorld - eyePos).normalized, Vector3.up);
            float slumpedRoll = Mathf.Lerp(28f, 22f, Mathf.SmoothStep(0f, 1f, p));
            Quaternion rot = lookConsole * Quaternion.Euler(0f, 0f, slumpedRoll);

            SetVcamPose(vcamBlackout, eyePos, rot, 66f);
            if (blackoutNoise != null)
            {
                blackoutNoise.AmplitudeGain = Mathf.Lerp(0.18f, 0.32f, p);
            }
            if (p <= 0f)
            {
                mainCamera.transform.SetPositionAndRotation(eyePos, rot);
                mainCamera.fieldOfView = 66f;
            }
        }

        private void UpdateStandAndTurnPhase()
        {
            const float totalStandAndWalk = 2.35f;
            float p = Mathf.Clamp01(_phaseElapsed / totalStandAndWalk);

            Vector3 consoleWorld = cockpitConsoleLookTarget != null
                ? cockpitConsoleLookTarget.position
                : carriageRoot.TransformPoint(new Vector3(0.05f, -0.78f, -3.35f));
            Vector3 doorWorld = jammedDoorLeaf != null
                ? jammedDoorLeaf.position
                : carriageRoot.TransformPoint(new Vector3(2.14f, -0.28f, 1.45f));

            Vector3 localEye;
            float roll;
            Vector3 lookTargetWorld;

            if (p < 0.52f)
            {
                // Push up off the tilted floor while glancing at the burning console & pulled lever
                float sp = Mathf.SmoothStep(0f, 1f, p / 0.52f);
                localEye = Vector3.Lerp(SlumpedLocalPos, CockpitStandLocalPos, sp);
                roll = Mathf.Lerp(22f, 0f, sp);
                lookTargetWorld = Vector3.Lerp(consoleWorld, Vector3.Lerp(consoleWorld, doorWorld, 0.25f), sp);
            }
            else
            {
                // Turn right toward the daylight crack at the jammed door and walk up to it
                float wp = Mathf.SmoothStep(0f, 1f, (p - 0.52f) / 0.48f);
                float headBob = Mathf.Abs(Mathf.Sin(wp * Mathf.PI * 3f)) * 0.035f;
                localEye = Vector3.Lerp(CockpitStandLocalPos, DoorStandLocalPos, wp) + new Vector3(0f, headBob, 0f);
                roll = 0f;
                lookTargetWorld = Vector3.Lerp(Vector3.Lerp(consoleWorld, doorWorld, 0.25f), doorWorld, Mathf.Clamp01(wp * 1.4f));
            }

            Vector3 worldPos = carriageRoot.TransformPoint(localEye);
            Quaternion worldRot = Quaternion.LookRotation((lookTargetWorld - worldPos).normalized, Vector3.up) * Quaternion.Euler(0f, 0f, roll);
            SetVcamPose(vcamStandAndDoor, worldPos, worldRot, Mathf.Lerp(66f, 64f, p));
            if (standDoorNoise != null)
            {
                standDoorNoise.AmplitudeGain = p < 0.52f ? 0.24f : 0.42f;
            }

            if (p >= 1f)
            {
                _phase = IntroPhase.PryDoor;
                _phaseElapsed = 0f;
                _pryCount = 0;
                _pryCooldown = 0.20f;
                _autoPryTimer = 1.15f;
                SetFppHandsActive(true);
                UpdatePromptText();
            }
        }

        private void UpdatePryDoorPhase(float dt)
        {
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
            float rattle = _pryJoltRemaining > 0f ? Mathf.Sin(_totalElapsed * 55f) * (_pryJoltRemaining / 0.28f) * 3.5f : 0f;
            SetDoorState(_doorSlideCurrent, rattle);

            Vector3 camBasePos = carriageRoot.TransformPoint(DoorStandLocalPos);
            float joltNorm = _pryJoltRemaining / 0.28f;
            Vector3 shakeOffset = joltNorm > 0f
                ? new Vector3(Mathf.Sin(_totalElapsed * 48f) * 0.03f, Mathf.Cos(_totalElapsed * 62f) * 0.03f, 0f) * joltNorm
                : Vector3.zero;
            Vector3 doorAim = carriageRoot.TransformPoint(new Vector3(2.18f, -0.28f, Mathf.Lerp(1.38f, 1.60f, _doorSlideCurrent)));
            Quaternion baseLook = Quaternion.LookRotation((doorAim - camBasePos).normalized, Vector3.up);
            SetVcamPose(
                vcamStandAndDoor,
                camBasePos + shakeOffset,
                baseLook * Quaternion.Euler(joltNorm * 2.5f, 0f, rattle * 0.45f),
                Mathf.Lerp(64f, 66f, _doorSlideCurrent));
            if (standDoorNoise != null)
            {
                standDoorNoise.AmplitudeGain = 0.22f + joltNorm * 1.65f;
            }

            if (_leftArmPivot != null && _rightArmPivot != null)
            {
                float shove = Mathf.Sin(joltNorm * Mathf.PI) * 0.24f;
                float idleBreath = Mathf.Sin(_totalElapsed * 3.5f) * 0.015f;
                _leftArmPivot.localPosition = new Vector3(-0.22f, -0.18f + idleBreath, 0.42f + shove);
                _rightArmPivot.localPosition = new Vector3(0.22f, -0.17f + idleBreath, 0.44f + shove);
                _leftArmPivot.localRotation = Quaternion.Euler(-14f - shove * 28f, 18f, -10f);
                _rightArmPivot.localRotation = Quaternion.Euler(-14f - shove * 28f, -16f, 10f);
            }

            if (_promptGroup != null)
            {
                _promptGroup.alpha = Mathf.Clamp01(_phaseElapsed / 0.25f);
            }

            if (_pryCount >= 3 && _doorSlideCurrent >= 0.96f)
            {
                SetDoorState(1f, 0f);
                SetFppHandsActive(false);
                if (standDoorNoise != null) standDoorNoise.AmplitudeGain = 0f;
                if (_promptGroup != null)
                {
                    _promptGroup.alpha = 0f;
                }

                Vector3 eyePos = player.transform.position + new Vector3(0.05f, 1.38f, 0f);
                Vector3 lookMeadow = player.transform.position + new Vector3(6.5f, 0.72f, -0.35f);
                SetVcamPose(vcamStepOut, eyePos, Quaternion.LookRotation((lookMeadow - eyePos).normalized, Vector3.up), 66f);
                SetActiveVcam(vcamStepOut, 0.16f, false);

                _phase = IntroPhase.StepOutAndPullback;
                _phaseElapsed = 0f;
                _pullbackStarted = false;
            }
        }

        private void TriggerDoorPryImpulse()
        {
            if (_pryCount >= 3)
            {
                return;
            }

            _pryCount++;
            _pryCooldown = 0.28f;
            _autoPryTimer = 1.35f;
            _pryJoltRemaining = 0.28f;

            _doorSlideTarget = _pryCount == 1 ? 0.20f : _pryCount == 2 ? 0.48f : 1.0f;
            if (_pryCount < 3)
            {
                PlayOneShot(pryBumpClip, 0.85f);
            }
            else
            {
                PlayOneShot(doorOpenBurstClip != null ? doorOpenBurstClip : pryBumpClip, 0.95f);
            }

            UpdatePromptText();
        }

        private void UpdateStepOutAndPullbackPhase(float dt)
        {
            const float stepDuration = 1.65f;
            const float pullbackStart = 0.45f;
            const float pullbackDuration = 1.65f;
            const float shaderSwitchTime = 0.20f;

            // Daylight eye-adjust flash across the threshold, swapping renderer from Prolog_Renderer -> PC_Renderer
            if (_fadeOverlay != null)
            {
                float flashAlpha = 0f;
                if (_phaseElapsed >= 0.04f && _phaseElapsed < shaderSwitchTime)
                {
                    flashAlpha = Mathf.Lerp(0f, 0.56f, (_phaseElapsed - 0.04f) / (shaderSwitchTime - 0.04f));
                }
                else if (_phaseElapsed >= shaderSwitchTime && _phaseElapsed < 0.46f)
                {
                    flashAlpha = Mathf.Lerp(0.56f, 0f, (_phaseElapsed - shaderSwitchTime) / (0.46f - shaderSwitchTime));
                }

                Color c = WarmCreamColor;
                c.a = flashAlpha;
                _fadeOverlay.color = c;
            }

            if (!_shaderRestoredForMeadow && _phaseElapsed >= shaderSwitchTime)
            {
                _shaderRestoredForMeadow = true;
                ApplyCutsceneShaderState(false);
            }

            // Fade cabin alarm & spark audio smoothly as Kimi exits into open air
            float audioFade = 1f - Mathf.Clamp01(_phaseElapsed / 1.45f);
            if (_fireSparkSource != null) _fireSparkSource.volume = 0.42f * audioFade;
            if (_airLeakSource != null) _airLeakSource.volume = 0.35f * audioFade;

            Vector3 flatTarget = new Vector3(meadowPlayerStop.x, player.transform.position.y, meadowPlayerStop.z);
            Vector3 delta = flatTarget - player.transform.position;
            delta.y = 0f;
            if (_phaseElapsed < stepDuration && delta.sqrMagnitude > 0.04f)
            {
                player.SetScriptedWorldMove(delta.normalized, true);
            }
            else
            {
                player.ClearScriptedMove();
            }

            if (carriageCollider != null && player.transform.position.x > 4.65f)
            {
                carriageCollider.enabled = true;
            }

            if (_phaseElapsed < pullbackStart)
            {
                Vector3 eyePos = player.transform.position + new Vector3(0.05f, 1.38f, 0f);
                Vector3 lookMeadow = player.transform.position + new Vector3(6.5f, 0.72f, -0.35f);
                SetVcamPose(vcamStepOut, eyePos, Quaternion.LookRotation((lookMeadow - eyePos).normalized, Vector3.up), 66f);
                if (stepOutNoise != null) stepOutNoise.AmplitudeGain = 0.32f;
                return;
            }

            if (!_pullbackStarted)
            {
                _pullbackStarted = true;
                Transform refT = vcamStepOut != null ? vcamStepOut.transform : mainCamera.transform;
                _pullbackStartPos = refT.position;
                _pullbackStartRot = refT.rotation;
            }

            float p = Mathf.Clamp01((_phaseElapsed - pullbackStart) / pullbackDuration);
            float smooth = p * p * (3f - 2f * p);

            if (p >= 0.14f)
            {
                SetKimiVisible(true);
            }

            // Quadratic Bezier sweeps East & South through open meadow so camera never clips or faces the carriage wall
            Vector3 p0 = _pullbackStartPos;
            Vector3 p1 = player.transform.position + new Vector3(11.5f, 4.2f, -5.2f);
            Vector3 p2 = player.transform.position + _gameplayFollowOffset;
            float inv = 1f - smooth;
            Vector3 camPos = (inv * inv) * p0 + (2f * inv * smooth) * p1 + (smooth * smooth) * p2;

            Quaternion camRot;
            Vector3 kimiFocus = player.transform.position + new Vector3(0f, 0.85f, 0f);
            const float lookSwingEnd = 0.38f;
            if (p < lookSwingEnd)
            {
                float lt = Mathf.SmoothStep(0f, 1f, p / lookSwingEnd);
                float lInv = 1f - lt;
                Vector3 l0 = _pullbackStartPos + (_pullbackStartRot * Vector3.forward) * 6f;
                Vector3 l1 = player.transform.position + new Vector3(1.5f, 0.6f, -6.5f);
                Vector3 lookTarget = (lInv * lInv) * l0 + (2f * lInv * lt) * l1 + (lt * lt) * kimiFocus;
                camRot = Quaternion.LookRotation((lookTarget - camPos).normalized, Vector3.up);
            }
            else
            {
                float alignT = Mathf.SmoothStep(0f, 1f, (p - lookSwingEnd) / (1f - lookSwingEnd));
                Quaternion lookKimi = Quaternion.LookRotation((kimiFocus - camPos).normalized, Vector3.up);
                camRot = Quaternion.Slerp(lookKimi, _gameplayCamRot, alignT);
            }

            SetVcamPose(vcamStepOut, camPos, camRot, Mathf.Lerp(66f, _gameplayFov, smooth));
            if (stepOutNoise != null)
            {
                stepOutNoise.AmplitudeGain = Mathf.Lerp(0.32f, 0f, smooth);
            }

            if (p >= 1f)
            {
                FinishIntro();
            }
        }

        private void UpdateCabinLighting(float t)
        {
            if (cabinEmergencyLight != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 8.5f);
                cabinEmergencyLight.intensity = _baseEmergencyIntensity * Mathf.Lerp(0.20f, 1.35f, pulse);
            }

            if (cockpitFireLight != null)
            {
                float flicker = Mathf.PerlinNoise(t * 15f, 2.7f);
                cockpitFireLight.intensity = _baseFireIntensity * Mathf.Lerp(0.55f, 1.30f, flicker);
            }
        }

        private void SetDoorState(float openProgress, float rattleDeg)
        {
            if (jammedDoorLeaf == null)
            {
                return;
            }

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
            SetVcamPriority(vcamStandAndDoor, vcamStandAndDoor == activeCam ? 40 : 10);
            SetVcamPriority(vcamStepOut, vcamStepOut == activeCam ? 40 : 10);
        }

        private static void SetVcamPriority(CinemachineCamera vcam, int priority)
        {
            if (vcam != null)
            {
                vcam.Priority = new PrioritySettings { Enabled = true, Value = priority };
            }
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

                    if (cutsceneRendererIndex >= 0)
                    {
                        _urpCameraData.SetRenderer(cutsceneRendererIndex);
                    }
                    _urpCameraData.renderPostProcessing = true;
                }
                else
                {
                    _urpCameraData.SetRenderer(gameplayRendererIndex >= 0 ? gameplayRendererIndex : 0);
                    if (_savedRenderState)
                    {
                        _urpCameraData.renderPostProcessing = _origRenderPostProcessing;
                    }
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

            if (cinemachineBrain != null)
            {
                cinemachineBrain.enabled = false;
            }

            SetVcamPriority(vcamBlackout, 10);
            SetVcamPriority(vcamStandAndDoor, 10);
            SetVcamPriority(vcamStepOut, 10);

            SetKimiVisible(true);
            if (carriageCollider != null)
            {
                carriageCollider.enabled = true;
            }

            if (player != null)
            {
                player.ClearScriptedMove();
            }

            if (inputReader != null)
            {
                inputReader.enabled = true;
            }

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

            enabled = false;
        }

        private void CacheKimiRenderers()
        {
            if (player == null)
            {
                return;
            }

            _kimiRenderers = player.GetComponentsInChildren<Renderer>(true);
        }

        private void SetKimiVisible(bool visible)
        {
            if (_kimiVisible == visible || _kimiRenderers == null)
            {
                return;
            }

            _kimiVisible = visible;
            for (int i = 0; i < _kimiRenderers.Length; i++)
            {
                if (_kimiRenderers[i] != null)
                {
                    _kimiRenderers[i].enabled = visible;
                }
            }
        }

        private void SetFppHandsActive(bool active)
        {
            if (_fppHandsRoot != null)
            {
                _fppHandsRoot.SetActive(active);
            }
        }

        private void UpdatePromptText()
        {
            if (_promptText == null)
            {
                return;
            }

            string pips = _pryCount == 0 ? "[ ○ ○ ○ ]" : _pryCount == 1 ? "[ ● ○ ○ ]" : _pryCount == 2 ? "[ ● ● ○ ]" : "[ ● ● ● ]";
            _promptText.text = $"Tekan [E] / [Space] — Paksa buka pintu  {pips}";
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (_sfxSource != null && clip != null)
            {
                _sfxSource.PlayOneShot(clip, volume);
            }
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
            _fadeOverlay.color = new Color(0.06f, 0.06f, 0.08f, 1f);
            _fadeOverlay.raycastTarget = false;

            var promptGo = new GameObject("DoorPryPrompt");
            promptGo.transform.SetParent(canvasGo.transform, false);
            var prt = promptGo.AddComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0f);
            prt.anchorMax = new Vector2(0.5f, 0f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = new Vector2(0f, 96f);
            prt.sizeDelta = new Vector2(920f, 68f);

            _promptText = promptGo.AddComponent<Text>();
            _promptText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _promptText.fontSize = 30;
            _promptText.alignment = TextAnchor.MiddleCenter;
            _promptText.color = WarmCreamColor;
            _promptText.raycastTarget = false;

            var outline = promptGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.06f, 0.07f, 0.10f, 0.92f);
            outline.effectDistance = new Vector2(2f, -2f);

            _promptGroup = promptGo.AddComponent<CanvasGroup>();
            _promptGroup.alpha = 0f;
            UpdatePromptText();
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
            if (col != null)
            {
                Destroy(col);
            }

            if (mat != null)
            {
                go.GetComponent<Renderer>().sharedMaterial = mat;
            }
        }
    }
}
