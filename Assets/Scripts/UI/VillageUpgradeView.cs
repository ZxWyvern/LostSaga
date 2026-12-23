using System;
using LostInFolds.Data;
using LostInFolds.Village;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LostInFolds.UI
{
    /// <summary>
    /// Village hub UI showing banked Paper, Restore Villager action (1 Tier A / up to 3 Tier B),
    /// 3 upgrade buttons (Faster Dodge, Higher HP, Higher Damage), and Start Run button.
    /// </summary>
    public class VillageUpgradeView : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] private GameObject villageRoot;

        [Header("Status Labels")]
        [SerializeField] private Text bankedPaperText;
        [SerializeField] private Text villagersText;
        [SerializeField] private Text statusText;

        [Header("Actions")]
        [SerializeField] private Button restoreVillagerButton;
        [SerializeField] private Button fasterDodgeButton;
        [SerializeField] private Button higherHpButton;
        [SerializeField] private Button higherDamageButton;
        [SerializeField] private Button startRunButton;

        [Header("System References")]
        [SerializeField] private VillageManager villageManager;
        [SerializeField] private GameTuningConfig tuningConfig;

        public event Action OnStartRunRequested;

        private int _bankedPaper;
        private int _restoredVillagers;
        private int _maxVillagers = 3;

        private void Awake()
        {
            if (villageManager == null)
            {
                villageManager = FindFirstObjectByType<VillageManager>();
            }

            if (restoreVillagerButton != null)
            {
                restoreVillagerButton.onClick.AddListener(HandleRestoreVillagerClicked);
            }

            if (fasterDodgeButton != null)
            {
                fasterDodgeButton.onClick.AddListener(() => HandleUpgradeClicked(UpgradeType.FasterDodge));
            }

            if (higherHpButton != null)
            {
                higherHpButton.onClick.AddListener(() => HandleUpgradeClicked(UpgradeType.MaxHealth));
            }

            if (higherDamageButton != null)
            {
                higherDamageButton.onClick.AddListener(() => HandleUpgradeClicked(UpgradeType.DamageBoost));
            }

            if (startRunButton != null)
            {
                startRunButton.onClick.AddListener(HandleStartRunClicked);
            }
        }

        private void OnDestroy()
        {
            if (restoreVillagerButton != null)
            {
                restoreVillagerButton.onClick.RemoveListener(HandleRestoreVillagerClicked);
            }

            if (fasterDodgeButton != null)
            {
                fasterDodgeButton.onClick.RemoveAllListeners();
            }

            if (higherHpButton != null)
            {
                higherHpButton.onClick.RemoveAllListeners();
            }

            if (higherDamageButton != null)
            {
                higherDamageButton.onClick.RemoveAllListeners();
            }

            if (startRunButton != null)
            {
                startRunButton.onClick.RemoveListener(HandleStartRunClicked);
            }
        }

        public void Show()
        {
            if (villageRoot != null)
            {
                villageRoot.SetActive(true);
            }
            else
            {
                gameObject.SetActive(true);
            }

            RefreshView();

            if (startRunButton != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(startRunButton.gameObject);
            }
        }

        public void Hide()
        {
            if (villageRoot != null)
            {
                villageRoot.SetActive(false);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        public void RefreshView()
        {
            if (villageManager != null && villageManager.Progress != null)
            {
                _bankedPaper = villageManager.Progress.BankedPaper;
                _restoredVillagers = villageManager.Progress.RestoredVillagers;
            }

            int cost = tuningConfig != null ? tuningConfig.PaperPerVillager : 10;

            if (bankedPaperText != null)
            {
                bankedPaperText.text = $"Paper: {_bankedPaper}";
            }

            if (villagersText != null)
            {
                villagersText.text = $"Villagers Restored: {_restoredVillagers} / {_maxVillagers}";
            }

            bool canRestore = _restoredVillagers < _maxVillagers && _bankedPaper >= cost;
            if (restoreVillagerButton != null)
            {
                restoreVillagerButton.interactable = canRestore;
            }

            bool canUpgrade = _restoredVillagers > 0;
            if (fasterDodgeButton != null)
            {
                fasterDodgeButton.interactable = canUpgrade;
            }

            if (higherHpButton != null)
            {
                higherHpButton.interactable = canUpgrade;
            }

            if (higherDamageButton != null)
            {
                higherDamageButton.interactable = canUpgrade;
            }
        }

        private void HandleRestoreVillagerClicked()
        {
            if (villageManager == null)
            {
                return;
            }

            int cost = villageManager.PaperPerVillager;
            bool restored = villageManager.TryRestoreNextVillager();

            if (statusText != null)
            {
                statusText.text = restored
                    ? "Villager restored! Choose an upgrade."
                    : $"Need {cost} Paper to restore a villager.";
            }

            RefreshView();
        }

        private void HandleUpgradeClicked(UpgradeType upgradeType)
        {
            if (villageManager == null)
            {
                return;
            }

            villageManager.ApplyUpgrade(upgradeType);

            if (statusText != null)
            {
                statusText.text = $"Upgrade active: {upgradeType}";
            }

            RefreshView();
        }

        private void HandleStartRunClicked()
        {
            OnStartRunRequested?.Invoke();
        }
    }
}
