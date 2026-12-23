using System;
using System.Collections.Generic;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Village;
using UnityEngine;

namespace LostInFolds.Audio
{
    /// <summary>
    /// Loosely coupled EDA audio subscriber.
    /// Listens strictly to GameManager.EventBus with zero direct references to
    /// Player, Combat, Enemies, or Eraser MonoBehaviours.
    /// Supports Inspector-assigned AudioClips with WebGL-safe procedural fallback,
    /// round-robin voice pooling for independent pitch/volume micro-variation,
    /// anti-clipping throttling, kill/stall streak escalation, and adaptive tension layers.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class GameEventAudioBridge : MonoBehaviour
    {
        private const int OneShotPoolSize = 6;

        [Header("Event Bus Host")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private AudioSource audioSource;

        [Header("Optional Audio Clips (Core)")]
        [SerializeField] private AudioClip onShot;
        [SerializeField] private AudioClip onDodge;
        [SerializeField] private AudioClip onEnemyKilled;
        [SerializeField] private AudioClip onReflect;
        [SerializeField] private AudioClip onPlayerDamaged;
        [SerializeField] private AudioClip onEraserWarning;
        [SerializeField] private AudioClip onRoomErased;
        [SerializeField] private AudioClip onPaperCollected;
        [SerializeField] private AudioClip onVillagerRestored;
        [SerializeField] private AudioClip onPauseToggle;

        [Header("Optional Audio Clips (Extended)")]
        [SerializeField] private AudioClip onEnemyDamaged;
        [SerializeField] private AudioClip onEnemyDamagedCritical;
        [SerializeField] private AudioClip onEraserStalled;
        [SerializeField] private AudioClip onRoomEntered;
        [SerializeField] private AudioClip onComponentPickedUp;
        [SerializeField] private AudioClip onPlayerDied;
        [SerializeField] private AudioClip onCaughtByEraser;
        [SerializeField] private AudioClip onUpgradeApplied;
        [SerializeField] private AudioClip onRunExtracted;
        [SerializeField] private AudioClip onRunFailed;
        [SerializeField] private AudioClip onHeartbeat;
        [SerializeField] private AudioClip eraserScrapeLoop;

        [Header("Mix & Procedural Fallback")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.85f;
        [SerializeField, Range(0f, 1f)] private float tensionLayerVolume = 0.70f;
        [SerializeField] private bool useProceduralFallback = true;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly List<AudioSource> _oneShotPool = new List<AudioSource>(OneShotPoolSize);
        private AudioSource _eraserLoopSource;
        private AudioSource _heartbeatSource;

        private AudioMixPolicy _mixPolicy;
        private ProceduralPaperSfxLibrary _proceduralLibrary;

        private int _poolIndex;
        private int _lastCarriedPaper;
        private bool _lastWarningState;
        private bool _isPaused;
        private float _eraserRemainingSeconds;
        private float _eraserWarningWindowSeconds = 2f;

        private int _healthStageIndex;
        private float _normalizedHealth = 1f;
        private float _nextHeartbeatTime;

        private void Awake()
        {
            _mixPolicy = new AudioMixPolicy();
            if (useProceduralFallback)
            {
                _proceduralLibrary = new ProceduralPaperSfxLibrary();
            }

            InitializeAudioSources();

            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }
        }

        private void OnEnable()
        {
            SubscribeAll();
        }

        private void OnDisable()
        {
            UnsubscribeAll();
            StopTensionLayers();
        }

        private void OnDestroy()
        {
            _proceduralLibrary?.Dispose();
            _proceduralLibrary = null;
        }

        private void Update()
        {
            if (_isPaused)
            {
                return;
            }

            UpdateEraserScrapeLoop();
            UpdateHeartbeatPulse();
        }

        /// <summary>
        /// Direct helper for future shot event integration or preview triggers.
        /// </summary>
        public void PlayShotSfx()
        {
            PlayCue(AudioCueId.Shot, onShot, 0.90f, 1.0f, 0.05f, 0.04f, 0.04f);
        }

        private void InitializeAudioSources()
        {
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            Configure2DOneShotSource(audioSource);
            _oneShotPool.Clear();
            if (audioSource != null)
            {
                _oneShotPool.Add(audioSource);
            }

            while (_oneShotPool.Count < OneShotPoolSize)
            {
                AudioSource pooled = gameObject.AddComponent<AudioSource>();
                Configure2DOneShotSource(pooled);
                _oneShotPool.Add(pooled);
            }

            _eraserLoopSource = gameObject.AddComponent<AudioSource>();
            Configure2DOneShotSource(_eraserLoopSource);
            _eraserLoopSource.loop = true;

            _heartbeatSource = gameObject.AddComponent<AudioSource>();
            Configure2DOneShotSource(_heartbeatSource);
        }

        private static void Configure2DOneShotSource(AudioSource source)
        {
            if (source == null)
            {
                return;
            }

            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.loop = false;
        }

        private void SubscribeAll()
        {
            UnsubscribeAll();

            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }

            if (gameManager == null || gameManager.EventBus == null)
            {
                return;
            }

            if (gameManager.TuningConfig != null && gameManager.TuningConfig.EraserWarningSeconds > 0f)
            {
                _eraserWarningWindowSeconds = gameManager.TuningConfig.EraserWarningSeconds;
            }

            IEventBus bus = gameManager.EventBus;
            _lastCarriedPaper = gameManager.RunStateMachine != null ? gameManager.RunStateMachine.CarriedPaper : 0;
            _lastWarningState = false;
            _isPaused = gameManager.PauseController != null && gameManager.PauseController.IsPaused;

            _subscriptions.Add(bus.Subscribe<PlayerShotEvent>(HandlePlayerShot));
            _subscriptions.Add(bus.Subscribe<PlayerDodgedEvent>(HandlePlayerDodged));
            _subscriptions.Add(bus.Subscribe<EnemyDamagedEvent>(HandleEnemyDamaged));
            _subscriptions.Add(bus.Subscribe<EnemyKilledEvent>(HandleEnemyKilled));
            _subscriptions.Add(bus.Subscribe<ProjectileReflectedEvent>(HandleProjectileReflected));
            _subscriptions.Add(bus.Subscribe<PlayerDamagedEvent>(HandlePlayerDamaged));
            _subscriptions.Add(bus.Subscribe<PlayerDiedEvent>(HandlePlayerDied));
            _subscriptions.Add(bus.Subscribe<PlayerHealthVisualChangedEvent>(HandlePlayerHealthVisualChanged));
            _subscriptions.Add(bus.Subscribe<EraserWarningChangedEvent>(HandleEraserWarningChanged));
            _subscriptions.Add(bus.Subscribe<EraserStalledEvent>(HandleEraserStalled));
            _subscriptions.Add(bus.Subscribe<EraserRoomErasedEvent>(HandleRoomErased));
            _subscriptions.Add(bus.Subscribe<PlayerCaughtByEraserEvent>(HandleCaughtByEraser));
            _subscriptions.Add(bus.Subscribe<PaperChangedEvent>(HandlePaperChanged));
            _subscriptions.Add(bus.Subscribe<RoomEnteredEvent>(HandleRoomEntered));
            _subscriptions.Add(bus.Subscribe<ComponentPickedUpEvent>(HandleComponentPickedUp));
            _subscriptions.Add(bus.Subscribe<VillagerRestoredEvent>(HandleVillagerRestored));
            _subscriptions.Add(bus.Subscribe<UpgradeAppliedEvent>(HandleUpgradeApplied));
            _subscriptions.Add(bus.Subscribe<RunExtractedEvent>(HandleRunExtracted));
            _subscriptions.Add(bus.Subscribe<RunFailedEvent>(HandleRunFailed));
            _subscriptions.Add(bus.Subscribe<RunPhaseChangedEvent>(HandleRunPhaseChanged));
            _subscriptions.Add(bus.Subscribe<PauseChangedEvent>(HandlePauseChanged));
        }

        private void UnsubscribeAll()
        {
            for (int i = 0; i < _subscriptions.Count; i++)
            {
                _subscriptions[i]?.Dispose();
            }

            _subscriptions.Clear();
        }

        private void HandlePlayerShot(PlayerShotEvent evt)
        {
            PlayShotSfx();
        }

        private void HandlePlayerDodged(PlayerDodgedEvent evt)
        {
            PlayCue(AudioCueId.Dodge, onDodge, 0.85f, 1.0f, 0.06f, 0.04f, 0.08f);
        }

        private void HandleEnemyDamaged(EnemyDamagedEvent evt)
        {
            if (evt.IsReflectedOrCritical)
            {
                PlayCue(AudioCueId.EnemyDamagedCritical, onEnemyDamagedCritical, 0.95f, 1.04f, 0.05f, 0.03f, 0.035f);
            }
            else
            {
                PlayCue(AudioCueId.EnemyDamaged, onEnemyDamaged, 0.78f, 1.0f, 0.07f, 0.04f, 0.035f);
            }
        }

        private void HandleEnemyKilled(EnemyKilledEvent evt)
        {
            float streakBoost = _mixPolicy.RegisterKillOrStall(Time.unscaledTime);
            PlayCue(AudioCueId.EnemyKilled, onEnemyKilled, 0.88f, 1.0f + streakBoost, 0.04f, 0.03f, 0.04f);
        }

        private void HandleProjectileReflected(ProjectileReflectedEvent evt)
        {
            PlayCue(AudioCueId.Reflect, onReflect, 1.0f, 1.0f, 0.04f, 0.02f, 0.05f);
        }

        private void HandlePlayerDamaged(PlayerDamagedEvent evt)
        {
            PlayCue(AudioCueId.PlayerDamaged, onPlayerDamaged, 0.95f, 1.0f, 0.04f, 0.03f, 0.08f);
        }

        private void HandlePlayerDied(PlayerDiedEvent evt)
        {
            StopTensionLayers();
            PlayCue(AudioCueId.PlayerDied, onPlayerDied, 1.0f, 1.0f, 0.02f, 0f, 0.2f);
        }

        private void HandlePlayerHealthVisualChanged(PlayerHealthVisualChangedEvent evt)
        {
            _healthStageIndex = evt.StageIndex;
            _normalizedHealth = evt.NormalizedHealth;
            if (_healthStageIndex < 2)
            {
                _nextHeartbeatTime = 0f;
            }
        }

        private void HandleEraserWarningChanged(EraserWarningChangedEvent evt)
        {
            _eraserRemainingSeconds = evt.RemainingSeconds;
            if (evt.IsWarning && !_lastWarningState)
            {
                PlayCue(AudioCueId.EraserWarning, onEraserWarning, 0.82f, 1.0f, 0.04f, 0f, 0.2f);
            }

            _lastWarningState = evt.IsWarning;
            if (!evt.IsWarning && _eraserLoopSource != null && _eraserLoopSource.isPlaying)
            {
                _eraserLoopSource.Stop();
            }
        }

        private void HandleEraserStalled(EraserStalledEvent evt)
        {
            float streakBoost = _mixPolicy.RegisterKillOrStall(Time.unscaledTime);
            PlayCue(AudioCueId.EraserStalled, onEraserStalled, 0.82f, 1.0f + streakBoost, 0.03f, 0.02f, 0.05f);
        }

        private void HandleRoomErased(EraserRoomErasedEvent evt)
        {
            _lastWarningState = false;
            if (_eraserLoopSource != null && _eraserLoopSource.isPlaying)
            {
                _eraserLoopSource.Stop();
            }

            PlayCue(AudioCueId.RoomErased, onRoomErased, 0.92f, 1.0f, 0.03f, 0f, 0.12f);
        }

        private void HandleCaughtByEraser(PlayerCaughtByEraserEvent evt)
        {
            StopTensionLayers();
            PlayCue(AudioCueId.CaughtByEraser, onCaughtByEraser, 1.0f, 1.0f, 0.02f, 0f, 0.2f);
        }

        private void HandlePaperChanged(PaperChangedEvent evt)
        {
            if (evt.Carried > _lastCarriedPaper)
            {
                PlayCue(AudioCueId.PaperCollected, onPaperCollected, 0.80f, 1.0f, 0.06f, 0.04f, 0.04f);
            }

            _lastCarriedPaper = evt.Carried;
        }

        private void HandleRoomEntered(RoomEnteredEvent evt)
        {
            float pitch = evt.IsSideRoom ? 0.93f : 1.0f;
            PlayCue(AudioCueId.RoomEntered, onRoomEntered, 0.72f, pitch, 0.04f, 0.02f, 0.12f);
        }

        private void HandleComponentPickedUp(ComponentPickedUpEvent evt)
        {
            PlayCue(AudioCueId.ComponentPickedUp, onComponentPickedUp, 0.95f, 1.0f, 0f, 0f, 0.2f);
        }

        private void HandleVillagerRestored(VillagerRestoredEvent evt)
        {
            PlayCue(AudioCueId.VillagerRestored, onVillagerRestored, 0.95f, 1.0f, 0.02f, 0f, 0.15f);
        }

        private void HandleUpgradeApplied(UpgradeAppliedEvent evt)
        {
            float pitch = evt.Upgrade == UpgradeType.FasterDodge
                ? 1.06f
                : evt.Upgrade == UpgradeType.MaxHealth
                    ? 0.96f
                    : 1.0f;
            PlayCue(AudioCueId.UpgradeApplied, onUpgradeApplied, 0.90f, pitch, 0.02f, 0f, 0.1f);
        }

        private void HandleRunExtracted(RunExtractedEvent evt)
        {
            StopTensionLayers();
            PlayCue(AudioCueId.RunExtracted, onRunExtracted, 1.0f, 1.0f, 0f, 0f, 0.25f);
        }

        private void HandleRunFailed(RunFailedEvent evt)
        {
            StopTensionLayers();
            PlayCue(AudioCueId.RunFailed, onRunFailed, 0.95f, 1.0f, 0f, 0f, 0.25f);
        }

        private void HandleRunPhaseChanged(RunPhaseChangedEvent evt)
        {
            if (evt.Current == RunPhase.Village ||
                evt.Current == RunPhase.Menu ||
                evt.Current == RunPhase.Forward ||
                evt.Current == RunPhase.Extracted ||
                evt.Current == RunPhase.Failed)
            {
                _mixPolicy.ResetStreak();
                _lastWarningState = false;
                if (evt.Current != RunPhase.Forward)
                {
                    _healthStageIndex = 0;
                    _normalizedHealth = 1f;
                }

                StopTensionLayers();
            }
        }

        private void HandlePauseChanged(PauseChangedEvent evt)
        {
            _isPaused = evt.IsPaused;
            if (_isPaused)
            {
                if (_eraserLoopSource != null && _eraserLoopSource.isPlaying)
                {
                    _eraserLoopSource.Pause();
                }

                if (_heartbeatSource != null && _heartbeatSource.isPlaying)
                {
                    _heartbeatSource.Pause();
                }
            }
            else
            {
                if (_eraserLoopSource != null && _lastWarningState)
                {
                    _eraserLoopSource.UnPause();
                }

                if (_heartbeatSource != null)
                {
                    _heartbeatSource.UnPause();
                }
            }

            PlayCue(AudioCueId.PauseToggle, onPauseToggle, 0.75f, evt.IsPaused ? 0.94f : 1.04f, 0.02f, 0f, 0.05f);
        }

        private void UpdateEraserScrapeLoop()
        {
            if (_eraserLoopSource == null)
            {
                return;
            }

            if (!_lastWarningState)
            {
                if (_eraserLoopSource.isPlaying)
                {
                    _eraserLoopSource.Stop();
                }

                return;
            }

            _eraserRemainingSeconds = Mathf.Max(0f, _eraserRemainingSeconds - Time.deltaTime);
            AudioMixPolicy.ComputeEraserScrapeParams(
                _lastWarningState,
                _eraserRemainingSeconds,
                _eraserWarningWindowSeconds,
                out float volMult,
                out float pitch);

            AudioClip loopClip = eraserScrapeLoop != null
                ? eraserScrapeLoop
                : (useProceduralFallback && _proceduralLibrary != null ? _proceduralLibrary.GetEraserScrapeLoopClip() : null);

            if (loopClip == null)
            {
                return;
            }

            if (_eraserLoopSource.clip != loopClip)
            {
                _eraserLoopSource.clip = loopClip;
            }

            _eraserLoopSource.volume = Mathf.Clamp01(sfxVolume * tensionLayerVolume * volMult);
            _eraserLoopSource.pitch = pitch;

            if (!_eraserLoopSource.isPlaying)
            {
                _eraserLoopSource.Play();
            }
        }

        private void UpdateHeartbeatPulse()
        {
            if (_heartbeatSource == null)
            {
                return;
            }

            AudioMixPolicy.ComputeHeartbeatParams(
                _healthStageIndex,
                _normalizedHealth,
                out bool shouldBeat,
                out float interval,
                out float volMult);

            if (!shouldBeat)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (now < _nextHeartbeatTime)
            {
                return;
            }

            _nextHeartbeatTime = now + interval;

            AudioClip clip = ResolveClip(AudioCueId.Heartbeat, onHeartbeat);
            if (clip == null)
            {
                return;
            }

            _heartbeatSource.pitch = _healthStageIndex >= 3 ? 1.08f : 0.96f;
            _heartbeatSource.PlayOneShot(clip, Mathf.Clamp01(sfxVolume * tensionLayerVolume * volMult));
        }

        private void StopTensionLayers()
        {
            _lastWarningState = false;
            if (_eraserLoopSource != null && _eraserLoopSource.isPlaying)
            {
                _eraserLoopSource.Stop();
            }

            if (_heartbeatSource != null && _heartbeatSource.isPlaying)
            {
                _heartbeatSource.Stop();
            }
        }

        private void PlayCue(
            AudioCueId cue,
            AudioClip inspectorClip,
            float mixWeight,
            float basePitch,
            float pitchJitter,
            float volumeJitter,
            float minIntervalSeconds)
        {
            if (_mixPolicy == null || _oneShotPool.Count == 0)
            {
                return;
            }

            if (!_mixPolicy.TryAcquireCue(cue, Time.unscaledTime, minIntervalSeconds))
            {
                return;
            }

            AudioClip clip = ResolveClip(cue, inspectorClip);
            if (clip == null)
            {
                return;
            }

            AudioSource source = _oneShotPool[_poolIndex];
            _poolIndex = (_poolIndex + 1) % _oneShotPool.Count;
            if (source == null)
            {
                return;
            }

            source.pitch = _mixPolicy.SamplePitch(basePitch, pitchJitter);
            float volume = _mixPolicy.SampleVolume(sfxVolume * mixWeight, volumeJitter);
            source.PlayOneShot(clip, volume);
        }

        private AudioClip ResolveClip(AudioCueId cue, AudioClip inspectorClip)
        {
            if (inspectorClip != null)
            {
                return inspectorClip;
            }

            if (useProceduralFallback && _proceduralLibrary != null)
            {
                return _proceduralLibrary.GetClip(cue);
            }

            return null;
        }
    }
}
