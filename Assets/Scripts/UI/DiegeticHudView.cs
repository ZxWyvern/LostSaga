using LostInFolds.Data;
using LostInFolds.Dungeon;
using LostInFolds.Eraser;
using LostInFolds.Player;
using UnityEngine;
using UnityEngine.UI;

namespace LostInFolds.UI
{
    /// <summary>
    /// Minimalist, 100% diegetic HUD: NO HP numbers/bars and NO minimap.
    /// Shows 4-stage pencil-edge/vignette feedback, Eraser edge warning (respects DisableWhiteFlash),
    /// and a typewriter room label ("Page 01".."Page 06").
    /// </summary>
    public class DiegeticHudView : MonoBehaviour
    {
        private static readonly Color WarmCream = new Color(0.957f, 0.922f, 0.867f, 1f);
        private static readonly Color CharcoalInk = new Color(0.169f, 0.169f, 0.169f, 1f);
        private static readonly Color EditorRed = new Color(0.753f, 0.224f, 0.169f, 1f);

        [Header("Root")]
        [SerializeField] private GameObject hudRoot;

        [Header("Diegetic Health Feedback")]
        [SerializeField] private Image pencilEdgeOverlay;
        [SerializeField] private Image vignetteOverlay;
        [SerializeField] private float criticalPulseSpeed = 3.2f;

        [Header("Eraser Warning Feedback")]
        [SerializeField] private Image eraserWarningOverlay;
        [SerializeField] private float eraserPulseSpeed = 5.5f;

        [Header("Typewriter Room Label")]
        [SerializeField] private Text pageLabelText;

        [Header("Optional References")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private DungeonFlowController dungeonFlowController;
        [SerializeField] private EraserController eraserController;
        [SerializeField] private AccessibilitySettings accessibilitySettings;

        private DiegeticHealthStage _currentStage = DiegeticHealthStage.Full;
        private float _targetPencilAlpha;
        private float _targetVignetteAlpha;
        private float _currentPencilAlpha;
        private float _currentVignetteAlpha;

        private void Awake()
        {
            if (playerHealth == null)
            {
                playerHealth = FindFirstObjectByType<PlayerHealth>();
            }

            if (dungeonFlowController == null)
            {
                dungeonFlowController = FindFirstObjectByType<DungeonFlowController>();
            }

            if (eraserController == null)
            {
                eraserController = FindFirstObjectByType<EraserController>();
            }

            ApplyStageTargets(DiegeticHealthStage.Full);
            ApplyOverlayColors(0f, 0f, 0f);
        }

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnHealthVisualChanged += HandleHealthVisualChanged;
            }

            if (dungeonFlowController != null)
            {
                dungeonFlowController.OnRoomChanged += HandleRoomChanged;
                SetPageLabel(dungeonFlowController.CurrentPageLabel);
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnHealthVisualChanged -= HandleHealthVisualChanged;
            }

            if (dungeonFlowController != null)
            {
                dungeonFlowController.OnRoomChanged -= HandleRoomChanged;
            }
        }

        private void Update()
        {
            bool disableFlash = accessibilitySettings != null && accessibilitySettings.DisableWhiteFlash;

            float blend = 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime);
            _currentPencilAlpha = Mathf.Lerp(_currentPencilAlpha, _targetPencilAlpha, blend);
            _currentVignetteAlpha = Mathf.Lerp(_currentVignetteAlpha, _targetVignetteAlpha, blend);

            float vignetteAlpha = _currentVignetteAlpha;
            if (_currentStage == DiegeticHealthStage.Critical && !disableFlash)
            {
                float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * criticalPulseSpeed);
                vignetteAlpha *= pulse;
            }

            float eraserAlpha = 0f;
            if (eraserController != null && eraserController.Timer != null && eraserController.Timer.IsActive && eraserController.Timer.IsWarning)
            {
                if (disableFlash)
                {
                    eraserAlpha = 0.24f;
                }
                else
                {
                    eraserAlpha = 0.18f + 0.22f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * eraserPulseSpeed));
                }
            }

            ApplyOverlayColors(_currentPencilAlpha, vignetteAlpha, eraserAlpha);
        }

        public void Show()
        {
            if (hudRoot != null)
            {
                hudRoot.SetActive(true);
            }
            else
            {
                gameObject.SetActive(true);
            }
        }

        public void Hide()
        {
            if (hudRoot != null)
            {
                hudRoot.SetActive(false);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        public void SetPageLabel(string label)
        {
            if (pageLabelText != null)
            {
                pageLabelText.text = string.IsNullOrWhiteSpace(label) ? "Page 01" : label;
            }
        }

        private void HandleHealthVisualChanged(DiegeticHealthStage stage, float normalizedHealth)
        {
            _currentStage = stage;
            ApplyStageTargets(stage);
        }

        private void HandleRoomChanged(int roomIndex, string pageLabel)
        {
            SetPageLabel(pageLabel);
        }

        private void ApplyStageTargets(DiegeticHealthStage stage)
        {
            switch (stage)
            {
                case DiegeticHealthStage.Full:
                    _targetPencilAlpha = 0f;
                    _targetVignetteAlpha = 0f;
                    break;
                case DiegeticHealthStage.Worn:
                    _targetPencilAlpha = 0.28f;
                    _targetVignetteAlpha = 0.10f;
                    break;
                case DiegeticHealthStage.Pale:
                    _targetPencilAlpha = 0.55f;
                    _targetVignetteAlpha = 0.34f;
                    break;
                case DiegeticHealthStage.Critical:
                    _targetPencilAlpha = 0.85f;
                    _targetVignetteAlpha = 0.62f;
                    break;
                default:
                    _targetPencilAlpha = 0f;
                    _targetVignetteAlpha = 0f;
                    break;
            }
        }

        private void ApplyOverlayColors(float pencilAlpha, float vignetteAlpha, float eraserAlpha)
        {
            if (pencilEdgeOverlay != null)
            {
                Color c = CharcoalInk;
                c.a = Mathf.Clamp01(pencilAlpha);
                pencilEdgeOverlay.color = c;
                pencilEdgeOverlay.enabled = c.a > 0.005f;
            }

            if (vignetteOverlay != null)
            {
                Color c = CharcoalInk;
                c.a = Mathf.Clamp01(vignetteAlpha);
                vignetteOverlay.color = c;
                vignetteOverlay.enabled = c.a > 0.005f;
            }

            if (eraserWarningOverlay != null)
            {
                bool disableFlash = accessibilitySettings != null && accessibilitySettings.DisableWhiteFlash;
                Color baseColor = disableFlash ? EditorRed : WarmCream;
                baseColor.a = Mathf.Clamp01(eraserAlpha);
                eraserWarningOverlay.color = baseColor;
                eraserWarningOverlay.enabled = baseColor.a > 0.005f;
            }
        }
    }
}
