using System;
using LostInFolds.Core;
using LostInFolds.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LostInFolds.UI
{
    /// <summary>
    /// Pause menu toggled via the P key through PauseController (never Tab).
    /// Provides Resume, mandatory accessibility toggles, and Return to Menu.
    /// </summary>
    public class PauseMenuView : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] private GameObject pauseRoot;

        [Header("Controls")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Toggle disableWhiteFlashToggle;
        [SerializeField] private Toggle disableScreenShakeToggle;
        [SerializeField] private Button returnToMenuButton;

        [Header("System References")]
        [SerializeField] private PauseController pauseController;
        [SerializeField] private AccessibilitySettings accessibilitySettings;

        public event Action OnReturnToMenuRequested;

        private bool _syncingToggles;

        private void Awake()
        {
            if (pauseController == null)
            {
                pauseController = FindFirstObjectByType<PauseController>();
            }

            if (resumeButton != null)
            {
                resumeButton.onClick.AddListener(HandleResumeClicked);
            }

            if (returnToMenuButton != null)
            {
                returnToMenuButton.onClick.AddListener(HandleReturnToMenuClicked);
            }

            if (disableWhiteFlashToggle != null)
            {
                disableWhiteFlashToggle.onValueChanged.AddListener(HandleWhiteFlashToggled);
            }

            if (disableScreenShakeToggle != null)
            {
                disableScreenShakeToggle.onValueChanged.AddListener(HandleScreenShakeToggled);
            }

            SetVisible(false);
        }

        private void OnEnable()
        {
            if (pauseController != null)
            {
                pauseController.OnPauseChanged += HandlePauseChanged;
            }

            if (accessibilitySettings != null)
            {
                accessibilitySettings.OnChanged += SyncTogglesFromSettings;
            }

            SyncTogglesFromSettings();
        }

        private void OnDisable()
        {
            if (pauseController != null)
            {
                pauseController.OnPauseChanged -= HandlePauseChanged;
            }

            if (accessibilitySettings != null)
            {
                accessibilitySettings.OnChanged -= SyncTogglesFromSettings;
            }
        }

        private void OnDestroy()
        {
            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveListener(HandleResumeClicked);
            }

            if (returnToMenuButton != null)
            {
                returnToMenuButton.onClick.RemoveListener(HandleReturnToMenuClicked);
            }

            if (disableWhiteFlashToggle != null)
            {
                disableWhiteFlashToggle.onValueChanged.RemoveListener(HandleWhiteFlashToggled);
            }

            if (disableScreenShakeToggle != null)
            {
                disableScreenShakeToggle.onValueChanged.RemoveListener(HandleScreenShakeToggled);
            }
        }

        public void Show()
        {
            SetVisible(true);
            SyncTogglesFromSettings();

            if (resumeButton != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
            }
        }

        public void Hide()
        {
            SetVisible(false);
        }

        private void HandlePauseChanged(bool isPaused)
        {
            if (isPaused)
            {
                Show();
            }
            else
            {
                Hide();
            }
        }

        private void HandleResumeClicked()
        {
            if (pauseController != null)
            {
                pauseController.SetPaused(false);
            }
            else
            {
                Hide();
            }
        }

        private void HandleReturnToMenuClicked()
        {
            if (pauseController != null)
            {
                pauseController.SetPaused(false);
            }

            Hide();
            OnReturnToMenuRequested?.Invoke();
        }

        private void HandleWhiteFlashToggled(bool isDisabled)
        {
            if (_syncingToggles || accessibilitySettings == null)
            {
                return;
            }

            accessibilitySettings.SetDisableWhiteFlash(isDisabled);
        }

        private void HandleScreenShakeToggled(bool isDisabled)
        {
            if (_syncingToggles || accessibilitySettings == null)
            {
                return;
            }

            accessibilitySettings.SetDisableScreenShake(isDisabled);
        }

        private void SyncTogglesFromSettings()
        {
            if (accessibilitySettings == null)
            {
                return;
            }

            _syncingToggles = true;

            if (disableWhiteFlashToggle != null)
            {
                disableWhiteFlashToggle.isOn = accessibilitySettings.DisableWhiteFlash;
            }

            if (disableScreenShakeToggle != null)
            {
                disableScreenShakeToggle.isOn = accessibilitySettings.DisableScreenShake;
            }

            _syncingToggles = false;
        }

        private void SetVisible(bool visible)
        {
            if (pauseRoot != null)
            {
                pauseRoot.SetActive(visible);
            }
            else
            {
                gameObject.SetActive(visible);
            }
        }
    }
}
