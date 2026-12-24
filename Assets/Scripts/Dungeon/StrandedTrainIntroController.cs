using System.Collections.Generic;
using LostInFolds.Data;
using LostInFolds.Player;
using LostInFolds.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace LostInFolds.Dungeon
{
    /// <summary>
    /// Clean Timeline-driven 3rd-person intro director for PrototypeScene.
    /// Drives PlayableDirector (StrandedTrainIntro.playable), handles [E] door pause/resume,
    /// [Tab] safe skip, shader handoff (Prolog_Renderer -> PC_Renderer), PaperBackingView guard,
    /// cockpit lights/audio, and zero-snap handoff to FollowCameraController + PlayerController.
    /// </summary>
    public sealed class StrandedTrainIntroController : MonoBehaviour
    {
        [Header("Timeline & Scene References")]
        [SerializeField] private PlayableDirector playableDirector;
        [SerializeField] private Transform playerAnchor;
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private KimiAnimatorView kimiAnimatorView;
        [SerializeField] private FollowCameraController followCamera;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private CinemachineBrain cinemachineBrain;
        [SerializeField] private BoxCollider carriageCollider;
        [SerializeField] private Transform jammedDoorLeaf;
        [SerializeField] private Light cabinEmergencyLight;
        [SerializeField] private Light cockpitFireLight;

        [Header("Shader Handoff")]
        [SerializeField] private Volume cutscenePostProcessVolume;
        [SerializeField] private int cutsceneRendererIndex = 1;
        [SerializeField] private int gameplayRendererIndex = 0;

        [Header("Coordinates")]
        [SerializeField] private Vector3 meadowPlayerStop = new Vector3(6.50f, 13.32f, -15.16f);
        [SerializeField] private Vector3 doorOpenLocalPos = new Vector3(2.24f, -0.32f, 3.25f);
        [SerializeField] private Vector3 doorOpenLocalEuler = new Vector3(4f, 14f, -4f);

        [Header("Door Burst")]
        [SerializeField] private ParticleSystem doorScraps;
        [Tooltip("Turns off the flash and the camera shake when the player asked for that.")]
        [SerializeField] private AccessibilitySettings accessibilitySettings;
        [SerializeField, Min(0f)] private float jamShake = 0.8f;
        [SerializeField, Min(0f)] private float ram1Shake = 1.35f;
        [SerializeField, Min(0f)] private float ram2Shake = 2.10f;
        [SerializeField, Min(0f)] private float burstShake = 3.2f;
        [SerializeField, Min(0f)] private float landingShake = 1.4f;
        [SerializeField, Min(0.1f)] private float shakeFadePerSecond = 5f;

        [Header("After The Cutscene")]
        [SerializeField] private OverheadTextView overheadText;
        [Tooltip("Typed above Kimi's head, one by one, as soon as the player has control. Empty = silent.")]
        [SerializeField, TextArea] private string[] linesAfterIntro =
        {
            "Huh... akhirnya bisa keluar juga.",
            "Semuanya... terbuat dari kertas?",
            "Coba jalan ke kanan dulu, deh."
        };

        [Header("Audio")]
        [SerializeField] private AudioClip alarmClip;
        [SerializeField] private AudioClip sparkLoopClip;
        [SerializeField] private AudioClip airLeakClip;
        [SerializeField] private AudioClip doorOpenBurstClip;
        [SerializeField] private AudioClip sparkBurstClip;
        [SerializeField] private AudioClip suspenseBgmClip;

        /// <summary>Timeline section for FPP ceiling eyelid-blink wakeup.</summary>
        public const float FppBlinkStart = 3.80f;
        public const float FppBlinkEnd = 8.00f;

        /// <summary>Timeline section that repeats while Kimi waits at the panel. As long as the idle clip, so the loop is seamless.</summary>
        public const float WaitLoopStart = 17.90f;
        public const float WaitLoopEnd = 20.40f;

        private const float SubtitleFadeSeconds = 0.3f;
        private const float FlashSeconds = 0.45f;
        private const float FlashAlpha = 0.7f;
        private const float MusicFadeOutTime = 43.0f;
        private const float LetterboxCloseTime = 43.7f;
        private const float LetterboxCloseSeconds = 1.6f;
        /// <summary>Share of the screen height covered by each bar.</summary>
        private const float LetterboxHeight = 0.09f;

        private static readonly (float start, float end, string text)[] Subtitles =
        {
            (4.5f, 7.8f, "...Kepalaku... apa kereta ini baru saja terjatuh?"),
            (10.2f, 13.3f, "Sistem kendali hancur... aku harus cari jalan keluar."),
            (14.3f, 17.6f, "Panel darurat pintu airlock masih menyala — coba tekan tombolnya!"),
            (21.4f, 23.1f, "Macet! Harus kudobrak..."),
            (23.8f, 27.2f, "Agh... pintu besinya keras sekali!"),
            (29.7f, 31.8f, "Engselnya mulai goyah... satu kali lagi!"),
            (34.1f, 37.1f, "Ugh... kakiku lemas... syukurlah aku masih hidup."),
            (37.7f, 40.7f, "Langit... padang rumput kertas?! Tempat apa ini...?")
        };

        private static readonly Color WarmCreamColor = new Color(0.957f, 0.922f, 0.867f, 1f);

        private CharacterController _characterController;
        private PaperBackingView _paperBacking;
        private Animator _kimiAnimator;
        private UniversalAdditionalCameraData _urpCameraData;
        private bool _savedRenderState;
        private bool _origRenderPostProcessing;
        private Vector3 _gameplayCamPos;
        private Quaternion _gameplayCamRot;
        private float _gameplayFov;

        private bool _isPlaying;
        private bool _completed;
        private bool _waitingForDoorInteract;
        private bool _sparkTriggered;
        private bool _daylightFlashActive;
        private bool _shaderSwapped;
        private float _daylightFlashTime;
        private float _fireFlashBoost;
        private float _baseEmergencyIntensity;
        private float _baseFireIntensity;
        private float _nextAlarmBeepTime;
        private float _currentCutoff = 340f;

        private Canvas _uiCanvas;
        private Image _fadeOverlay;
        private RectTransform _eyelidTop;
        private RectTransform _eyelidBottom;
        private RectTransform _topBar;
        private RectTransform _bottomBar;
        private Renderer[] _kimiRenderers;
        private CinemachineBasicMultiChannelPerlin[] _cameraNoises;
        private float[] _cameraNoiseAmplitudes;
        private float _shake;
        private Text _promptText;
        private CanvasGroup _promptGroup;
        private Text _subtitleText;
        private CanvasGroup _subtitleGroup;

        private AudioSource _sfxSource;
        private AudioSource _alarmSource;
        private AudioSource _fireSparkSource;
        private AudioSource _airLeakSource;
        private AudioSource _bgmSource;
        private readonly List<AudioLowPassFilter> _lowPassFilters = new List<AudioLowPassFilter>(4);
        private readonly List<GameObject> _audioChannelObjects = new List<GameObject>(5);

        public bool IsWaitingForDoorInteract => _waitingForDoorInteract;
        public bool IsCompleted => _completed;

        private void Awake()
        {
            if (playableDirector == null) playableDirector = GetComponent<PlayableDirector>();
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (inputReader == null && player != null) inputReader = player.GetComponent<PlayerInputReader>();
            if (kimiAnimatorView == null && player != null) kimiAnimatorView = player.GetComponentInChildren<KimiAnimatorView>(true);
            if (player != null)
            {
                _characterController = player.GetComponent<CharacterController>();
                _paperBacking = player.GetComponentInChildren<PaperBackingView>(true);
                _kimiAnimator = player.GetComponentInChildren<Animator>(true);
                _kimiRenderers = player.GetComponentsInChildren<Renderer>(true);
            }

            if (mainCamera == null) mainCamera = Camera.main;
            DisableForeignCamerasAndListeners();

            // The book's pop-up would squash Kimi during the first moments of the cutscene.
            var bookPages = FindFirstObjectByType<BookPageTurnController>();
            if (bookPages != null) bookPages.PlaysPopUpIntro = false;

            if (followCamera == null && mainCamera != null) followCamera = mainCamera.GetComponent<FollowCameraController>();
            if (cinemachineBrain == null && mainCamera != null) cinemachineBrain = mainCamera.GetComponent<CinemachineBrain>();
            if (mainCamera != null) _urpCameraData = mainCamera.GetComponent<UniversalAdditionalCameraData>();

            if (cabinEmergencyLight != null) _baseEmergencyIntensity = cabinEmergencyLight.intensity;
            if (cockpitFireLight != null) _baseFireIntensity = cockpitFireLight.intensity;

            _sfxSource = Create2DAudioSource("SFX", false, 1f, true);
            _alarmSource = Create2DAudioSource("Alarm", true, 0.34f, true);
            _fireSparkSource = Create2DAudioSource("Sparks", true, 0.40f, true);
            _airLeakSource = Create2DAudioSource("AirLeak", true, 0.32f, true);
            _bgmSource = Create2DAudioSource("SuspenseBGM", true, 0f, false);
        }

        private void Start()
        {
            if (_completed || playableDirector == null || playableDirector.playableAsset == null || player == null || mainCamera == null)
            {
                FinishIntro();
                return;
            }

            if (followCamera != null)
            {
                followCamera.SnapToTarget();
                followCamera.enabled = false;
            }

            _gameplayCamPos = mainCamera.transform.position;
            _gameplayCamRot = mainCamera.transform.rotation;
            _gameplayFov = mainCamera.fieldOfView;

            // Lock gameplay systems while Timeline drives Kimi & camera
            if (inputReader != null) inputReader.enabled = false;
            if (kimiAnimatorView != null) kimiAnimatorView.enabled = false;
            if (_characterController != null) _characterController.enabled = false;
            if (carriageCollider != null) carriageCollider.enabled = false;
            if (_paperBacking != null) _paperBacking.enabled = false;
            player.enabled = false;

            if (cinemachineBrain != null) cinemachineBrain.enabled = true;
            ApplyCutsceneShaderState(true);
            SetAudioLowPassCutoff(340f);
            CollectCameraNoise();
            BuildUi();
            StartCabinAudio();

            _isPlaying = true;
            _waitingForDoorInteract = false;
            _sparkTriggered = false;
            _daylightFlashActive = false;
            _shaderSwapped = false;
            _nextAlarmBeepTime = 0.40f;

            playableDirector.time = 0.0;
            playableDirector.Play();
            playableDirector.Evaluate();
            SyncPlayerToAnchor();
        }

        private void Update()
        {
            if (!_isPlaying || _completed) return;

            if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            {
                FinishIntro();
                return;
            }

            float dt = Time.deltaTime;
            double tlTime = playableDirector != null ? playableDirector.time : 0.0;

            if (_waitingForDoorInteract)
            {
                bool interactPressed = Keyboard.current != null &&
                                       (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame);
                if (interactPressed)
                {
                    ResumeFromDoorInteract();
                }
                else if (tlTime >= WaitLoopEnd)
                {
                    // Kimi keeps breathing instead of freezing until the button is pressed.
                    playableDirector.time = WaitLoopStart + (tlTime - WaitLoopEnd);
                }
            }

            UpdateShake(dt);

            UpdateLightingAndAudio(tlTime, dt);
            UpdateOverlaysAndSubtitles(tlTime, dt);
        }

        private void LateUpdate()
        {
            if (!_isPlaying || _completed) return;

            // Keep BookPageTurnController.PlayIntro() from re-enabling PlayerController or shrinking Kimi during cutscene
            if (player != null && player.enabled) player.enabled = false;
            if (_characterController != null && _characterController.enabled) _characterController.enabled = false;
            if (_kimiAnimator != null && _kimiAnimator.transform.localScale != Vector3.one)
            {
                _kimiAnimator.transform.localScale = Vector3.one;
            }

            SyncPlayerToAnchor();
        }

        private void OnDisable()
        {
            StopCabinAudio();
            RestoreGameplayState();
        }

        // -------------------------------------------------------------------------
        // TIMELINE SIGNAL RECEIVER CALLBACKS
        // -------------------------------------------------------------------------
        public void OnFppBlinkStartSignal()
        {
            if (!_isPlaying) return;
            SetKimiRenderersVisible(false);
        }

        public void OnFppBlinkEndSignal()
        {
            if (!_isPlaying) return;
            SetKimiRenderersVisible(true);
        }

        public void OnSparkBurstSignal()
        {
            if (!_isPlaying || _sparkTriggered) return;
            _sparkTriggered = true;
            _fireFlashBoost = 3.0f;
            PlayOneShot(sparkBurstClip, 0.92f);
            if (_bgmSource != null && suspenseBgmClip != null && !_bgmSource.isPlaying)
            {
                _bgmSource.clip = suspenseBgmClip;
                _bgmSource.volume = 0f;
                _bgmSource.Play();
            }
        }

        public void OnPauseForDoorSignal()
        {
            if (!_isPlaying || _waitingForDoorInteract || playableDirector == null) return;
            _waitingForDoorInteract = true;
            if (_promptGroup != null) _promptGroup.alpha = 1f;
        }

        public void ResumeFromDoorInteract()
        {
            if (!_isPlaying || !_waitingForDoorInteract) return;
            _waitingForDoorInteract = false;
            if (_promptGroup != null) _promptGroup.alpha = 0f;
            playableDirector.time = WaitLoopEnd;
        }

        public void OnDoorJamSignal()
        {
            if (!_isPlaying) return;
            PlayOneShot(doorOpenBurstClip, 0.7f);
            PlayOneShot(sparkBurstClip, 0.5f);
            _fireFlashBoost = 1.5f;
            _shake = jamShake;
        }

        public void OnRamHit1Signal()
        {
            if (!_isPlaying) return;
            PlayOneShot(doorOpenBurstClip, 0.85f);
            PlayOneShot(sparkBurstClip, 0.55f);
            _fireFlashBoost = 1.8f;
            _shake = ram1Shake;
        }

        public void OnRamHit2Signal()
        {
            if (!_isPlaying) return;
            PlayOneShot(doorOpenBurstClip, 0.95f);
            PlayOneShot(sparkBurstClip, 0.75f);
            _fireFlashBoost = 2.4f;
            _shake = ram2Shake;
            if (doorScraps != null) doorScraps.Play();
        }

        public void OnDoorBurstSignal()
        {
            if (!_isPlaying) return;
            PlayOneShot(doorOpenBurstClip, 1f);
            PlayOneShot(sparkBurstClip, 0.9f);
            _shake = burstShake;
            if (doorScraps != null) doorScraps.Play();
        }

        public void OnDoorLandedSignal()
        {
            if (!_isPlaying) return;
            PlayOneShot(doorOpenBurstClip, 0.55f);
            _shake = landingShake;
        }

        public void OnDaylightShaderSwapSignal()
        {
            if (!_isPlaying) return;
            // On the same frame as the camera cut, so the change of renderer needs no flash to hide it.
            _shaderSwapped = true;
            ApplyCutsceneShaderState(false);
            _daylightFlashTime = 0f;
            _daylightFlashActive = accessibilitySettings == null || !accessibilitySettings.DisableWhiteFlash;
        }

        public void OnEnablePaperBackingSignal()
        {
            if (!_isPlaying) return;
            if (_paperBacking != null) _paperBacking.enabled = true;
        }

        public void OnCutsceneCompleteSignal()
        {
            FinishIntro();
        }

        // -------------------------------------------------------------------------
        // INTERNAL HELPERS
        // -------------------------------------------------------------------------
        private void SyncPlayerToAnchor()
        {
            if (player != null && playerAnchor != null)
            {
                player.transform.SetPositionAndRotation(playerAnchor.position, playerAnchor.rotation);
            }
        }

        private void CollectCameraNoise()
        {
            _cameraNoises = FindObjectsByType<CinemachineBasicMultiChannelPerlin>(FindObjectsSortMode.None);
            _cameraNoiseAmplitudes = new float[_cameraNoises.Length];
            for (int i = 0; i < _cameraNoises.Length; i++)
            {
                _cameraNoiseAmplitudes[i] = _cameraNoises[i].AmplitudeGain;
            }
        }

        private void UpdateShake(float dt)
        {
            _shake = Mathf.Max(0f, _shake - shakeFadePerSecond * dt);
            bool isDisabled = accessibilitySettings != null && accessibilitySettings.DisableScreenShake;
            for (int i = 0; i < _cameraNoises.Length; i++)
            {
                _cameraNoises[i].AmplitudeGain = isDisabled ? 0f : _cameraNoiseAmplitudes[i] + _shake;
            }
        }

        private void UpdateLightingAndAudio(double tlTime, float dt)
        {
            _fireFlashBoost = Mathf.Max(0f, _fireFlashBoost - dt * 6.0f);
            float t = Time.time;

            if (cabinEmergencyLight != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4.4f);
                cabinEmergencyLight.intensity = _baseEmergencyIntensity * Mathf.Lerp(0.25f, 1.45f, pulse);
            }
            if (cockpitFireLight != null)
            {
                float flicker = Mathf.PerlinNoise(t * 14f, 2.7f);
                cockpitFireLight.intensity = _baseFireIntensity * (Mathf.Lerp(0.6f, 1.35f, flicker) + _fireFlashBoost);
            }

            float targetCutoff = _sparkTriggered ? 22000f : Mathf.Lerp(340f, 780f, Mathf.Clamp01((float)tlTime / FppBlinkEnd));
            SetAudioLowPassCutoff(Mathf.MoveTowards(_currentCutoff, targetCutoff, dt * (_sparkTriggered ? 42000f : 300f)));

            if (!_shaderSwapped && t >= _nextAlarmBeepTime)
            {
                if (_alarmSource != null && alarmClip != null) _alarmSource.PlayOneShot(alarmClip, 0.34f);
                _nextAlarmBeepTime = t + 2.15f;
            }

            if (_shaderSwapped)
            {
                _daylightFlashTime += dt;
                float fadeOut = Mathf.Clamp01(1f - _daylightFlashTime / 2.2f);
                if (_fireSparkSource != null) _fireSparkSource.volume = 0.40f * fadeOut;
                if (_airLeakSource != null) _airLeakSource.volume = 0.32f * fadeOut;
            }

            if (_bgmSource != null && _bgmSource.isPlaying)
            {
                float targetBgm = tlTime > MusicFadeOutTime ? 0.05f : 0.24f;
                _bgmSource.volume = Mathf.MoveTowards(_bgmSource.volume, targetBgm, dt * 0.16f);
            }
        }

        private void UpdateOverlaysAndSubtitles(double tlTime, float dt)
        {
            if (_fadeOverlay != null)
            {
                if (_daylightFlashActive)
                {
                    float alpha = Mathf.Lerp(FlashAlpha, 0f, _daylightFlashTime / FlashSeconds);
                    Color c = WarmCreamColor;
                    c.a = Mathf.Clamp01(alpha);
                    _fadeOverlay.color = c;
                    if (_daylightFlashTime >= FlashSeconds) _daylightFlashActive = false;
                }
                else if (tlTime < 2.20)
                {
                    float alpha = 1f - Mathf.SmoothStep(0f, 1f, (float)(tlTime / 2.20));
                    _fadeOverlay.color = new Color(0.03f, 0.03f, 0.05f, alpha);
                }
                else
                {
                    Color c = WarmCreamColor;
                    c.a = 0f;
                    _fadeOverlay.color = c;
                }
            }

            UpdateEyelids((float)tlTime);
            UpdateLetterbox((float)tlTime);
            foreach ((float start, float end, string text) in Subtitles)
            {
                if (tlTime >= start && tlTime < end)
                {
                    float fade = Mathf.Min((float)tlTime - start, end - (float)tlTime) / SubtitleFadeSeconds;
                    SetSubtitle(text, fade);
                    return;
                }
            }

            SetSubtitle(string.Empty, 0f);
        }

        private void UpdateEyelids(float time)
        {
            if (_eyelidTop == null || _eyelidBottom == null) return;
            if (time < FppBlinkStart || time >= FppBlinkEnd)
            {
                _eyelidTop.anchorMin = new Vector2(0f, 1f);
                _eyelidBottom.anchorMax = new Vector2(1f, 0f);
                return;
            }

            // Groggy 3-blink curve (0 = fully open, 1 = fully shut)
            float u = time - FppBlinkStart;
            float shut;
            if (u < 0.75f) shut = Mathf.Lerp(1.0f, 0.48f, Mathf.SmoothStep(0f, 1f, u / 0.75f));
            else if (u < 1.25f) shut = Mathf.Lerp(0.48f, 0.96f, Mathf.SmoothStep(0f, 1f, (u - 0.75f) / 0.50f));
            else if (u < 2.15f) shut = Mathf.Lerp(0.96f, 0.26f, Mathf.SmoothStep(0f, 1f, (u - 1.25f) / 0.90f));
            else if (u < 2.48f) shut = Mathf.Lerp(0.26f, 0.92f, Mathf.SmoothStep(0f, 1f, (u - 2.15f) / 0.33f));
            else if (u < 3.15f) shut = Mathf.Lerp(0.92f, 0.0f, Mathf.SmoothStep(0f, 1f, (u - 2.48f) / 0.67f));
            else shut = 0f;

            float halfCover = 0.52f * Mathf.Clamp01(shut);
            _eyelidTop.anchorMin = new Vector2(0f, 1f - halfCover);
            _eyelidBottom.anchorMax = new Vector2(1f, halfCover);
        }

        private void SetKimiRenderersVisible(bool visible)
        {
            if (_kimiRenderers == null) return;
            for (int i = 0; i < _kimiRenderers.Length; i++)
            {
                if (_kimiRenderers[i] != null) _kimiRenderers[i].enabled = visible;
            }
        }

        private void UpdateLetterbox(float time)
        {
            if (_topBar == null || _bottomBar == null) return;
            float open = Mathf.SmoothStep(1f, 0f, (time - LetterboxCloseTime) / LetterboxCloseSeconds);
            _topBar.anchorMin = new Vector2(0f, 1f - LetterboxHeight * open);
            _bottomBar.anchorMax = new Vector2(1f, LetterboxHeight * open);
        }

        private void FinishIntro()
        {
            if (_completed) return;
            bool hasPlayed = _isPlaying;
            _completed = true;
            _isPlaying = false;
            _waitingForDoorInteract = false;

            if (playableDirector != null)
            {
                playableDirector.Stop();
            }

            if (jammedDoorLeaf != null)
            {
                jammedDoorLeaf.localPosition = doorOpenLocalPos;
                jammedDoorLeaf.localRotation = Quaternion.Euler(doorOpenLocalEuler);
            }

            StopCabinAudio();
            RestoreGameplayState();

            if (player != null)
            {
                player.ResetState(meadowPlayerStop);
                player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            }

            if (followCamera != null)
            {
                followCamera.enabled = true;
                followCamera.SetBaseFieldOfView(_gameplayFov > 0f ? _gameplayFov : 19.7f);
                followCamera.SnapToTarget();
            }

            if (_uiCanvas != null)
            {
                Destroy(_uiCanvas.gameObject);
                _uiCanvas = null;
            }

            CleanupAudioObjects();
            if (hasPlayed && overheadText != null) overheadText.Say(linesAfterIntro);
            enabled = false;
        }

        private void RestoreGameplayState()
        {
            ApplyCutsceneShaderState(false);
            SetKimiRenderersVisible(true);
            if (cinemachineBrain != null) cinemachineBrain.enabled = false;
            if (carriageCollider != null) carriageCollider.enabled = true;
            if (_characterController != null) _characterController.enabled = true;
            if (_paperBacking != null) _paperBacking.enabled = true;
            if (kimiAnimatorView != null) kimiAnimatorView.enabled = true;
            if (inputReader != null) inputReader.enabled = true;
            if (player != null)
            {
                player.enabled = true;
                player.ClearScriptedMove();
            }
            if (mainCamera != null && _gameplayCamRot != default)
            {
                mainCamera.transform.SetPositionAndRotation(_gameplayCamPos, _gameplayCamRot);
                mainCamera.fieldOfView = _gameplayFov > 0f ? _gameplayFov : 19.7f;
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

        private void DisableForeignCamerasAndListeners()
        {
            if (mainCamera == null) return;
            mainCamera.enabled = true;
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
                lpf.cutoffFrequency = 340f;
                lpf.lowpassResonanceQ = 1.1f;
                _lowPassFilters.Add(lpf);
            }
            return src;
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
            if (_fireSparkSource != null && sparkLoopClip != null) { _fireSparkSource.clip = sparkLoopClip; _fireSparkSource.Play(); }
            if (_airLeakSource != null && airLeakClip != null) { _airLeakSource.clip = airLeakClip; _airLeakSource.Play(); }
        }

        private void StopCabinAudio()
        {
            if (_alarmSource != null) _alarmSource.Stop();
            if (_fireSparkSource != null) _fireSparkSource.Stop();
            if (_airLeakSource != null) _airLeakSource.Stop();
            if (_bgmSource != null) _bgmSource.Stop();
        }

        private void CleanupAudioObjects()
        {
            for (int i = 0; i < _audioChannelObjects.Count; i++)
            {
                if (_audioChannelObjects[i] != null) Destroy(_audioChannelObjects[i]);
            }
            _audioChannelObjects.Clear();
            _lowPassFilters.Clear();
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (_sfxSource != null && clip != null) _sfxSource.PlayOneShot(clip, volume);
        }

        private void SetSubtitle(string text, float alpha)
        {
            if (_subtitleText == null || _subtitleGroup == null) return;
            _subtitleText.text = text;
            _subtitleGroup.alpha = Mathf.Clamp01(alpha);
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

            var imgGo = new GameObject("CutsceneFade");
            imgGo.transform.SetParent(canvasGo.transform, false);
            var rt = imgGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _fadeOverlay = imgGo.AddComponent<Image>();
            _fadeOverlay.color = new Color(0.03f, 0.03f, 0.05f, 1f);
            _fadeOverlay.raycastTarget = false;

            _eyelidTop = CreateBar(canvasGo.transform, "EyelidTop", new Vector2(0f, 1f), Vector2.one);
            _eyelidBottom = CreateBar(canvasGo.transform, "EyelidBottom", Vector2.zero, new Vector2(1f, 0f));

            _topBar = CreateBar(canvasGo.transform, "LetterboxTop", new Vector2(0f, 1f - LetterboxHeight), Vector2.one);
            _bottomBar = CreateBar(canvasGo.transform, "LetterboxBottom", Vector2.zero, new Vector2(1f, LetterboxHeight));

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _promptText = CreateHudText(canvasGo.transform, "DoorPrompt", uiFont, 32, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 128f), new Vector2(880f, 64f), WarmCreamColor);
            _promptText.text = "Tekan [E] — Tekan Tombol Darurat Pintu";
            _promptGroup = _promptText.gameObject.AddComponent<CanvasGroup>();
            _promptGroup.alpha = 0f;

            _subtitleText = CreateHudText(canvasGo.transform, "Subtitle", uiFont, 32, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(1400f, 80f), WarmCreamColor);
            _subtitleGroup = _subtitleText.gameObject.AddComponent<CanvasGroup>();
            _subtitleGroup.alpha = 0f;

            var skipHint = CreateHudText(canvasGo.transform, "SkipHint", uiFont, 20, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-110f, -34f), new Vector2(180f, 40f), new Color(WarmCreamColor.r, WarmCreamColor.g, WarmCreamColor.b, 0.62f));
            skipHint.text = "[Tab] Lewati";
        }

        private static RectTransform CreateBar(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var bar = go.AddComponent<RectTransform>();
            bar.anchorMin = anchorMin;
            bar.anchorMax = anchorMax;
            bar.offsetMin = bar.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;
            return bar;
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
    }
}
