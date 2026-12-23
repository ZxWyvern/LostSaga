using System;
using UnityEngine;

namespace LostInFolds.Data
{
    /// <summary>
    /// Accessibility toggles persisted via WebGL-safe PlayerPrefs.
    /// Disables white flashes (Eraser warning / hit flash) and camera shake.
    /// </summary>
    [CreateAssetMenu(fileName = "AccessibilitySettings", menuName = "Lost in Folds/Accessibility Settings")]
    public sealed class AccessibilitySettings : ScriptableObject
    {
        public const string DisableWhiteFlashPrefKey = "LostInFolds.Accessibility.DisableWhiteFlash";
        public const string DisableScreenShakePrefKey = "LostInFolds.Accessibility.DisableScreenShake";

        [SerializeField] private bool disableWhiteFlash;
        [SerializeField] private bool disableScreenShake;

        public event Action OnChanged;

        public bool DisableWhiteFlash => disableWhiteFlash;
        public bool DisableScreenShake => disableScreenShake;

        private void OnEnable()
        {
            LoadFromPrefs();
        }

        public void LoadFromPrefs()
        {
            if (PlayerPrefs.HasKey(DisableWhiteFlashPrefKey))
            {
                disableWhiteFlash = PlayerPrefs.GetInt(DisableWhiteFlashPrefKey, 0) != 0;
            }

            if (PlayerPrefs.HasKey(DisableScreenShakePrefKey))
            {
                disableScreenShake = PlayerPrefs.GetInt(DisableScreenShakePrefKey, 0) != 0;
            }
        }

        public void SetDisableWhiteFlash(bool value)
        {
            if (disableWhiteFlash == value)
            {
                return;
            }

            disableWhiteFlash = value;
            PlayerPrefs.SetInt(DisableWhiteFlashPrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
            OnChanged?.Invoke();
        }

        public void SetDisableScreenShake(bool value)
        {
            if (disableScreenShake == value)
            {
                return;
            }

            disableScreenShake = value;
            PlayerPrefs.SetInt(DisableScreenShakePrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
            OnChanged?.Invoke();
        }
    }
}
