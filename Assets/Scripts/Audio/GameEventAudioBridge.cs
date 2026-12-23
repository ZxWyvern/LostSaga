using System;
using System.Collections.Generic;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using UnityEngine;

namespace LostInFolds.Audio
{
    /// <summary>
    /// Loosely coupled EDA audio subscriber.
    /// Listens strictly to GameManager.EventBus with zero direct references to
    /// Player, Combat, Enemies, or Eraser MonoBehaviours.
    /// All AudioClip slots are optional so the MVP runs cleanly before audio assets arrive.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class GameEventAudioBridge : MonoBehaviour
    {
        [Header("Event Bus Host")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private AudioSource audioSource;

        [Header("Optional Audio Clips")]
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

        [Header("Volume")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.85f;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private int _lastCarriedPaper;
        private bool _lastWarningState;

        private void Awake()
        {
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            if (audioSource != null)
            {
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }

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
        }

        /// <summary>
        /// Direct helper for future shot event integration or preview triggers.
        /// </summary>
        public void PlayShotSfx()
        {
            PlayClip(onShot);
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

            IEventBus bus = gameManager.EventBus;
            _lastCarriedPaper = gameManager.RunStateMachine != null ? gameManager.RunStateMachine.CarriedPaper : 0;
            _lastWarningState = false;

            _subscriptions.Add(bus.Subscribe<PlayerShotEvent>(HandlePlayerShot));
            _subscriptions.Add(bus.Subscribe<PlayerDodgedEvent>(HandlePlayerDodged));
            _subscriptions.Add(bus.Subscribe<EnemyKilledEvent>(HandleEnemyKilled));
            _subscriptions.Add(bus.Subscribe<ProjectileReflectedEvent>(HandleProjectileReflected));
            _subscriptions.Add(bus.Subscribe<PlayerDamagedEvent>(HandlePlayerDamaged));
            _subscriptions.Add(bus.Subscribe<EraserWarningChangedEvent>(HandleEraserWarningChanged));
            _subscriptions.Add(bus.Subscribe<EraserRoomErasedEvent>(HandleRoomErased));
            _subscriptions.Add(bus.Subscribe<PaperChangedEvent>(HandlePaperChanged));
            _subscriptions.Add(bus.Subscribe<VillagerRestoredEvent>(HandleVillagerRestored));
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
            PlayClip(onShot);
        }

        private void HandlePlayerDodged(PlayerDodgedEvent evt)
        {
            PlayClip(onDodge);
        }

        private void HandleEnemyKilled(EnemyKilledEvent evt)
        {
            PlayClip(onEnemyKilled);
        }

        private void HandleProjectileReflected(ProjectileReflectedEvent evt)
        {
            PlayClip(onReflect);
        }

        private void HandlePlayerDamaged(PlayerDamagedEvent evt)
        {
            PlayClip(onPlayerDamaged);
        }

        private void HandleEraserWarningChanged(EraserWarningChangedEvent evt)
        {
            if (evt.IsWarning && !_lastWarningState)
            {
                PlayClip(onEraserWarning);
            }

            _lastWarningState = evt.IsWarning;
        }

        private void HandleRoomErased(EraserRoomErasedEvent evt)
        {
            PlayClip(onRoomErased);
        }

        private void HandlePaperChanged(PaperChangedEvent evt)
        {
            if (evt.Carried > _lastCarriedPaper)
            {
                PlayClip(onPaperCollected);
            }

            _lastCarriedPaper = evt.Carried;
        }

        private void HandleVillagerRestored(VillagerRestoredEvent evt)
        {
            PlayClip(onVillagerRestored);
        }

        private void HandlePauseChanged(PauseChangedEvent evt)
        {
            PlayClip(onPauseToggle);
        }

        private void PlayClip(AudioClip clip)
        {
            if (clip == null || audioSource == null)
            {
                return;
            }

            audioSource.PlayOneShot(clip, sfxVolume);
        }
    }
}
