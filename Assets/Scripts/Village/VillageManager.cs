using System;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using UnityEngine;

namespace LostInFolds.Village
{
    /// <summary>
    /// Bridges VillagerProgress, IVillageSaveRepository, GameTuningConfig, RunStateMachine, and EventBus.
    /// </summary>
    public sealed class VillageManager : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private GameTuningConfig tuningConfig;
        [SerializeField, Min(1)] private int maxVillagers = VillagerProgress.DefaultMaxVillagers;

        private VillagerProgress _progress;
        private IVillageSaveRepository _saveRepository;
        private RunStateMachine _subscribedStateMachine;

        public event Action OnProgressChanged;

        public VillagerProgress Progress
        {
            get
            {
                EnsureInitialized();
                return _progress;
            }
        }

        public IVillageSaveRepository SaveRepository => _saveRepository ??= new PlayerPrefsVillageSaveRepository();

        public int RestoredVillagers => Progress.RestoredVillagers;
        public int MaxVillagers => Progress.MaxVillagers;
        public int BankedPaper => Progress.BankedPaper;
        public int PaperPerVillager => tuningConfig != null ? tuningConfig.PaperPerVillager : 10;

        public void SetSaveRepository(IVillageSaveRepository repository)
        {
            _saveRepository = repository ?? new PlayerPrefsVillageSaveRepository();
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            SubscribeToStateMachine();
        }

        private void OnDisable()
        {
            UnsubscribeFromStateMachine();
        }

        public bool TryRestoreNextVillager()
        {
            EnsureInitialized();
            if (!_progress.TryRestoreNextVillager(PaperPerVillager))
            {
                return false;
            }

            SyncBankedPaperToRunState();
            SaveProgress();
            OnProgressChanged?.Invoke();

            if (gameManager != null)
            {
                gameManager.EventBus.Publish(new VillagerRestoredEvent(
                    _progress.RestoredVillagers,
                    _progress.BankedPaper));
            }

            return true;
        }

        public void ApplyUpgrade(UpgradeType upgradeType)
        {
            EnsureInitialized();
            _progress.ApplyUpgrade(upgradeType);
            SaveProgress();
            OnProgressChanged?.Invoke();

            if (gameManager != null)
            {
                gameManager.EventBus.Publish(new UpgradeAppliedEvent(upgradeType));
            }
        }

        public float GetDodgeCooldownMultiplier()
        {
            return Progress.GetDodgeCooldownMultiplier();
        }

        public float GetMaxHealthBonus()
        {
            return Progress.GetMaxHealthBonus();
        }

        public float GetDamageMultiplier()
        {
            return Progress.GetDamageMultiplier();
        }

        public void SaveProgress()
        {
            EnsureInitialized();
            SaveRepository.Save(_progress.CreateSnapshot());
        }

        public void ReloadProgress()
        {
            EnsureInitialized();
            _progress.RestoreFromSnapshot(SaveRepository.LoadOrDefault(maxVillagers));
            SyncBankedPaperToRunState();
            OnProgressChanged?.Invoke();
        }

        private void EnsureInitialized()
        {
            if (_progress != null)
            {
                return;
            }

            if (tuningConfig == null && gameManager != null)
            {
                tuningConfig = gameManager.TuningConfig;
            }

            if (tuningConfig != null)
            {
                _progress = new VillagerProgress(
                    maxVillagers,
                    tuningConfig.DodgeUpgradeCooldownMultiplier,
                    tuningConfig.HealthUpgradeBonus,
                    tuningConfig.DamageUpgradeMultiplier);
            }
            else
            {
                _progress = new VillagerProgress(maxVillagers);
            }

            _progress.RestoreFromSnapshot(SaveRepository.LoadOrDefault(maxVillagers));
            SyncBankedPaperToRunState();
        }

        private void SubscribeToStateMachine()
        {
            if (gameManager == null)
            {
                return;
            }

            RunStateMachine sm = gameManager.RunStateMachine;
            if (_subscribedStateMachine == sm)
            {
                return;
            }

            UnsubscribeFromStateMachine();
            _subscribedStateMachine = sm;
            _subscribedStateMachine.OnPhaseChanged += HandlePhaseChanged;
            SyncBankedPaperToRunState();
        }

        private void UnsubscribeFromStateMachine()
        {
            if (_subscribedStateMachine == null)
            {
                return;
            }

            _subscribedStateMachine.OnPhaseChanged -= HandlePhaseChanged;
            _subscribedStateMachine = null;
        }

        private void HandlePhaseChanged(RunPhase phase)
        {
            EnsureInitialized();

            if (phase == RunPhase.Extracted && _subscribedStateMachine != null)
            {
                _progress.SetBankedPaper(_subscribedStateMachine.BankedPaper);
                SaveProgress();
                OnProgressChanged?.Invoke();
            }
            else if (phase == RunPhase.Failed)
            {
                // Failed run drops carried paper only; restored villagers and banked paper stay saved.
                SyncBankedPaperToRunState();
                OnProgressChanged?.Invoke();
            }
        }

        private void SyncBankedPaperToRunState()
        {
            if (gameManager != null && _progress != null)
            {
                gameManager.RunStateMachine.SetBankedPaper(_progress.BankedPaper);
            }
        }
    }
}
