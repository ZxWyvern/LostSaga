using System;
using LostInFolds.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LostInFolds.UI
{
    /// <summary>
    /// Paper-craft main menu view with Play button and mandatory accessibility toggles.
    /// High contrast: Charcoal Ink (#2B2B2B) on Warm Cream (#F4EBDD).
    /// </summary>
    public class MainMenuView : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] private GameObject menuRoot;

        [Header("Controls")]
        [SerializeField] private Text titleText;
        [SerializeField] private Button playButton;
        [SerializeField] private Toggle disableWhiteFlashToggle;
        [SerializeField] private Toggle disableScreenShakeToggle;

        [Header("Settings")]
        [SerializeField] private AccessibilitySettings accessibilitySettings;

        public event Action OnPlayRequested;

        private bool _syncingToggles;

        private void Awake()
        {
            if (titleText != null)
            {
                titleText.text = "Lost in Folds";
            }

            if (playButton != null)
            {
                playButton.onClick.AddListener(HandlePlayClicked);
            }

            if (disableWhiteFlashToggle != null)
            {
                disableWhiteFlashToggle.onValueChanged.AddListener(HandleWhiteFlashToggled);
            }

            if (disableScreenShakeToggle != null)
            {
                disableScreenShakeToggle.onValueChanged.AddListener(HandleScreenShakeToggled);
            }
        }

        private void OnEnable()
        {
            if (accessibilitySettings != null)
            {
                accessibilitySettings.OnChanged += SyncTogglesFromSettings;
            }

            SyncTogglesFromSettings();
            FocusPlayButton();
        }

        private void OnDisable()
        {
            if (accessibilitySettings != null)
            {
                accessibilitySettings.OnChanged -= SyncTogglesFromSettings;
            }
        }

        private void OnDestroy()
        {
            if (playButton != null)
            {
                playButton.onClick.RemoveListener(HandlePlayClicked);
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
            if (menuRoot != null)
            {
                menuRoot.SetActive(true);
            }
            else
            {
                gameObject.SetActive(true);
            }

            SyncTogglesFromSettings();
            FocusPlayButton();
        }

        public void Hide()
        {
            if (menuRoot != null)
            {
                menuRoot.SetActive(false);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void HandlePlayClicked()
        {
            OnPlayRequested?.Invoke();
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

        private void FocusPlayButton()
        {
            if (playButton != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(playButton.gameObject);
            }
        }
    }
}
