using System;
using System.Collections.Generic;
using LostInFolds.Core;
using LostInFolds.Core.Events;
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
    /// Implements SSOT Section 5:
    /// - 4-stage pencil-edge & vignette fade with slow (Pale) and urgent (Critical) heartbeat pulse
    /// - Eraser proximity & warning edge feedback (respects DisableWhiteFlash)
    /// - Typewriter "Page XX" indicator with page-turn punch & character reveal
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
        [SerializeField] private float palePulseSpeed = 1.45f;
        [SerializeField] private float criticalPulseSpeed = 3.2f;
        [SerializeField] private float damageSpikeDecaySpeed = 5.5f;

        [Header("Eraser Warning Feedback")]
        [SerializeField] private Image eraserWarningOverlay;
        [SerializeField] private float eraserPulseSpeed = 5.5f;
        [SerializeField, Range(0.3f, 0.95f)] private float eraserProximityRampStart = 0.65f;

        [Header("Typewriter Room Label")]
        [SerializeField] private Text pageLabelText;
        [SerializeField, Min(0.05f)] private float pageTypewriterDuration = 0.22f;
        [SerializeField] private float pageTurnPunchScale = 1.28f;
        [SerializeField] private float pageTurnTiltDegrees = -4.5f;

        [Header("Optional References")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private DungeonFlowController dungeonFlowController;
        [SerializeField] private EraserController eraserController;
        [SerializeField] private AccessibilitySettings accessibilitySettings;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private DiegeticHealthStage _currentStage = DiegeticHealthStage.Full;
        private float _targetPencilAlpha;
        private float _targetVignetteAlpha;
        private float _currentPencilAlpha;
        private float _currentVignetteAlpha;
        private float _damageSpikeAlpha;
        private float _eraserBurstAlpha;

        private string _targetPageLabel = "Page 01";
        private float _pageRevealTimer;
        private int _lastRevealedChars = -1;
        private bool _isTypingPageLabel;

        private void Awake()
        {
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }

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

            if (accessibilitySettings == null && gameManager != null)
            {
                accessibilitySettings = gameManager.AccessibilitySettings;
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

            SubscribeEventBus();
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

            UnsubscribeEventBus();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool disableFlash = accessibilitySettings != null && accessibilitySettings.DisableWhiteFlash;

            float blend = 1f - Mathf.Exp(-8f * dt);
            _currentPencilAlpha = Mathf.Lerp(_currentPencilAlpha, _targetPencilAlpha, blend);
            _currentVignetteAlpha = Mathf.Lerp(_currentVignetteAlpha, _targetVignetteAlpha, blend);

            if (_damageSpikeAlpha > 0f)
            {
                _damageSpikeAlpha = Mathf.Max(0f, _damageSpikeAlpha - damageSpikeDecaySpeed * dt);
            }

            if (_eraserBurstAlpha > 0f)
            {
                _eraserBurstAlpha = Mathf.Max(0f, _eraserBurstAlpha - 2.2f * dt);
            }

            float pencilAlpha = _currentPencilAlpha;
            float vignetteAlpha = _currentVignetteAlpha;

            if (!disableFlash)
            {
                if (_currentStage == DiegeticHealthStage.Pale)
                {
                    float beat = ComputeHeartbeat(Time.unscaledTime * palePulseSpeed);
                    vignetteAlpha *= 0.90f + 0.14f * beat;
                    pencilAlpha *= 0.94f + 0.08f * beat;
                }
                else if (_currentStage == DiegeticHealthStage.Critical)
                {
                    float beat = ComputeHeartbeat(Time.unscaledTime * criticalPulseSpeed);
                    vignetteAlpha *= 0.80f + 0.28f * beat;
                    pencilAlpha *= 0.88f + 0.16f * beat;
                }
            }

            float eraserAlpha = _eraserBurstAlpha;
            if (eraserController != null && eraserController.Timer != null && eraserController.Timer.IsActive)
            {
                if (eraserController.Timer.IsWarning)
                {
                    float warningAlpha = disableFlash
                        ? 0.26f
                        : 0.20f + 0.26f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * eraserPulseSpeed));
                    eraserAlpha = Mathf.Max(eraserAlpha, warningAlpha);
                }
                else
                {
                    float progress = eraserController.NormalizedRoomProgress;
                    if (progress > eraserProximityRampStart)
                    {
                        float rampT = Mathf.Clamp01((progress - eraserProximityRampStart) / Mathf.Max(0.01f, 1f - eraserProximityRampStart));
                        eraserAlpha = Mathf.Max(eraserAlpha, rampT * 0.14f);
                    }
                }
            }

            ApplyOverlayColors(pencilAlpha, vignetteAlpha, eraserAlpha);
            UpdatePageLabelAnimation(dt);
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
            string normalized = string.IsNullOrWhiteSpace(label) ? "Page 01" : label;
            _targetPageLabel = normalized;

            if (pageLabelText == null)
            {
                return;
            }

            _pageRevealTimer = 0f;
            _lastRevealedChars = -1;
            _isTypingPageLabel = true;
            pageLabelText.text = normalized.Length > 0 ? normalized.Substring(0, 1) : string.Empty;

            RectTransform rect = pageLabelText.rectTransform;
            rect.localScale = new Vector3(pageTurnPunchScale, pageTurnPunchScale, 1f);
            rect.localEulerAngles = new Vector3(0f, 0f, pageTurnTiltDegrees);
        }

        private void UpdatePageLabelAnimation(float dt)
        {
            if (pageLabelText == null || !_isTypingPageLabel)
            {
                return;
            }

            _pageRevealTimer += dt;
            float t = Mathf.Clamp01(_pageRevealTimer / Mathf.Max(0.05f, pageTypewriterDuration));

            int targetChars = Mathf.Clamp(Mathf.CeilToInt(t * _targetPageLabel.Length), 1, _targetPageLabel.Length);
            if (targetChars != _lastRevealedChars)
            {
                _lastRevealedChars = targetChars;
                pageLabelText.text = _targetPageLabel.Substring(0, targetChars);
            }

            float settle = 1f - Mathf.Pow(1f - t, 3f);
            float scale = Mathf.Lerp(pageTurnPunchScale, 1f, settle);
            float tilt = Mathf.Lerp(pageTurnTiltDegrees, 0f, settle);

            RectTransform rect = pageLabelText.rectTransform;
            rect.localScale = new Vector3(scale, scale, 1f);
            rect.localEulerAngles = new Vector3(0f, 0f, tilt);

            if (t >= 1f)
            {
                _isTypingPageLabel = false;
                rect.localScale = Vector3.one;
                rect.localEulerAngles = Vector3.zero;
            }
        }

        private static float ComputeHeartbeat(float phase)
        {
            // Double-beat lub-dub pulse curve in [0, 1].
            float cycle = phase % 1f;
            float lub = Mathf.Exp(-Mathf.Pow((cycle - 0.14f) / 0.07f, 2f));
            float dub = 0.7f * Mathf.Exp(-Mathf.Pow((cycle - 0.30f) / 0.08f, 2f));
            return Mathf.Clamp01(lub + dub);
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
                    _targetVignetteAlpha = 0.09f;
                    break;
                case DiegeticHealthStage.Pale:
                    _targetPencilAlpha = 0.56f;
                    _targetVignetteAlpha = 0.36f;
                    break;
                case DiegeticHealthStage.Critical:
                    _targetPencilAlpha = 0.88f;
                    _targetVignetteAlpha = 0.66f;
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
                Color baseColor = _damageSpikeAlpha > 0.01f
                    ? Color.Lerp(CharcoalInk, EditorRed, Mathf.Clamp01(_damageSpikeAlpha * 1.4f))
                    : CharcoalInk;
                baseColor.a = Mathf.Clamp01(Mathf.Max(vignetteAlpha, _damageSpikeAlpha));
                vignetteOverlay.color = baseColor;
                vignetteOverlay.enabled = baseColor.a > 0.005f;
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

        private void SubscribeEventBus()
        {
            UnsubscribeEventBus();

            if (gameManager == null || gameManager.EventBus == null)
            {
                return;
            }

            IEventBus bus = gameManager.EventBus;
            _subscriptions.Add(bus.Subscribe<PlayerDamagedEvent>(HandlePlayerDamaged));
            _subscriptions.Add(bus.Subscribe<EraserRoomErasedEvent>(HandleEraserRoomErased));
        }

        private void UnsubscribeEventBus()
        {
            for (int i = 0; i < _subscriptions.Count; i++)
            {
                _subscriptions[i]?.Dispose();
            }

            _subscriptions.Clear();
        }

        private void HandlePlayerDamaged(PlayerDamagedEvent evt)
        {
            bool disableFlash = accessibilitySettings != null && accessibilitySettings.DisableWhiteFlash;
            _damageSpikeAlpha = disableFlash ? 0.18f : 0.36f;
        }

        private void HandleEraserRoomErased(EraserRoomErasedEvent evt)
        {
            bool disableFlash = accessibilitySettings != null && accessibilitySettings.DisableWhiteFlash;
            _eraserBurstAlpha = disableFlash ? 0.24f : 0.42f;
        }
    }
}
