using System.Collections.Generic;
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

        [Header("Audio")]
        [SerializeField] private AudioClip alarmClip;
        [SerializeField] private AudioClip sparkLoopClip;
        [SerializeField] private AudioClip airLeakClip;
        [SerializeField] private AudioClip doorOpenBurstClip;
        [SerializeField] private AudioClip sparkBurstClip;
        [SerializeField] private AudioClip suspenseBgmClip;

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
            }

            if (mainCamera == null) mainCamera = Camera.main;
            DisableForeignCamerasAndListeners();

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
            }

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
            SetDirectorSpeed(0.0);
            if (_promptGroup != null) _promptGroup.alpha = 1f;
        }

        public void ResumeFromDoorInteract()
        {
            if (!_isPlaying || !_waitingForDoorInteract) return;
            _waitingForDoorInteract = false;
            if (_promptGroup != null) _promptGroup.alpha = 0f;
            PlayOneShot(doorOpenBurstClip, 0.95f);
            PlayOneShot(sparkBurstClip, 0.55f);
            SetDirectorSpeed(1.0);
        }

        public void OnDaylightShaderSwapSignal()
        {
            if (!_isPlaying) return;
            _daylightFlashActive = true;
            _daylightFlashTime = 0f;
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

        private void SetDirectorSpeed(double speed)
        {
            if (playableDirector != null && playableDirector.playableGraph.IsValid())
            {
                playableDirector.playableGraph.GetRootPlayable(0).SetSpeed(speed);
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

            float targetCutoff = _sparkTriggered ? 22000f : Mathf.Lerp(340f, 800f, Mathf.Clamp01((float)tlTime / 4.5f));
            SetAudioLowPassCutoff(Mathf.MoveTowards(_currentCutoff, targetCutoff, dt * (_sparkTriggered ? 42000f : 320f)));

            if (!_shaderSwapped && t >= _nextAlarmBeepTime)
            {
                if (_alarmSource != null && alarmClip != null) _alarmSource.PlayOneShot(alarmClip, 0.34f);
                _nextAlarmBeepTime = t + 2.15f;
            }

            if (_shaderSwapped)
            {
                float fadeOut = Mathf.Clamp01(1f - _daylightFlashTime / 2.2f);
                if (_fireSparkSource != null) _fireSparkSource.volume = 0.40f * fadeOut;
                if (_airLeakSource != null) _airLeakSource.volume = 0.32f * fadeOut;
            }

            if (_bgmSource != null && _bgmSource.isPlaying)
            {
                float targetBgm = tlTime > 24.2 ? 0.05f : 0.24f;
                _bgmSource.volume = Mathf.MoveTowards(_bgmSource.volume, targetBgm, dt * 0.16f);
            }
        }

        private void UpdateOverlaysAndSubtitles(double tlTime, float dt)
        {
            if (_fadeOverlay != null)
            {
                if (_daylightFlashActive)
                {
                    _daylightFlashTime += dt;
                    const float peakTime = 0.32f;
                    const float totalFlash = 1.05f;
                    if (!_shaderSwapped && _daylightFlashTime >= peakTime)
                    {
                        _shaderSwapped = true;
                        ApplyCutsceneShaderState(false);
                    }

                    float alpha = _daylightFlashTime < peakTime
                        ? Mathf.Lerp(0f, 0.90f, _daylightFlashTime / peakTime)
                        : Mathf.Lerp(0.90f, 0f, (_daylightFlashTime - peakTime) / (totalFlash - peakTime));
                    Color c = WarmCreamColor;
                    c.a = Mathf.Clamp01(alpha);
                    _fadeOverlay.color = c;
                    if (_daylightFlashTime >= totalFlash) _daylightFlashActive = false;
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

            // Clean timed subtitles synced to 27.2s Timeline beats
            if (tlTime >= 2.4 && tlTime < 6.4)
            {
                SetSubtitle("...Kepalaku... apa kereta ini baru saja terjatuh?", 1f);
            }
            else if (tlTime >= 7.2 && tlTime < 10.2)
            {
                SetSubtitle("Sistem kendali hancur... aku harus cari jalan keluar.", 1f);
            }
            else if (tlTime >= 11.0 && tlTime < 14.4)
            {
                SetSubtitle("Panel darurat pintu airlock masih menyala — coba tekan tombolnya!", 1f);
            }
            else if (tlTime >= 18.4 && tlTime < 21.0)
            {
                SetSubtitle("Ugh... kakiku lemas... syukurlah aku masih hidup.", 1f);
            }
            else if (tlTime >= 21.4 && tlTime < 24.0)
            {
                SetSubtitle("Langit... padang rumput kertas?! Tempat apa ini...?", 1f);
            }
            else
            {
                SetSubtitle(string.Empty, 0f);
            }
        }

        private void FinishIntro()
        {
            if (_completed) return;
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
            enabled = false;
        }

        private void RestoreGameplayState()
        {
            ApplyCutsceneShaderState(false);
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

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _promptText = CreateHudText(canvasGo.transform, "DoorPrompt", uiFont, 32, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 128f), new Vector2(880f, 64f), WarmCreamColor);
            _promptText.text = "Tekan [E] — Tekan Tombol Darurat Pintu";
            _promptGroup = _promptText.gameObject.AddComponent<CanvasGroup>();
            _promptGroup.alpha = 0f;

            _subtitleText = CreateHudText(canvasGo.transform, "Subtitle", uiFont, 32, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 56f), new Vector2(1400f, 80f), WarmCreamColor);
            _subtitleGroup = _subtitleText.gameObject.AddComponent<CanvasGroup>();
            _subtitleGroup.alpha = 0f;

            var skipHint = CreateHudText(canvasGo.transform, "SkipHint", uiFont, 20, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-110f, -34f), new Vector2(180f, 40f), new Color(WarmCreamColor.r, WarmCreamColor.g, WarmCreamColor.b, 0.62f));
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
    }
}
