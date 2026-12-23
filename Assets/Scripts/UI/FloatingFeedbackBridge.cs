using System;
using System.Collections.Generic;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Player;
using UnityEngine;
using UnityEngine.UI;

namespace LostInFolds.UI
{
    /// <summary>
    /// Prewarmed uGUI floating feedback text pool listening strictly to GameManager.EventBus.
    /// Renders juicy ink-stamp popups (scale overshoot, ease-out float, subtle stamp tilt)
    /// using the official SSOT FPE palette with zero GC churn during combat.
    /// </summary>
    public class FloatingFeedbackBridge : MonoBehaviour
    {
        private static readonly Color WarmCream = new Color(0.957f, 0.922f, 0.867f, 1f);
        private static readonly Color KraftTan = new Color(0.788f, 0.659f, 0.510f, 1f);
        private static readonly Color CharcoalInk = new Color(0.169f, 0.169f, 0.169f, 1f);
        private static readonly Color EditorRed = new Color(0.753f, 0.224f, 0.169f, 1f);
        private static readonly Color SlateBlue = new Color(0.478f, 0.553f, 0.651f, 1f);

        private struct PopupSlot
        {
            public RectTransform Rect;
            public Text Label;
            public Outline Outline;
            public Vector3 WorldOrigin;
            public Vector2 ScreenAnchor;
            public Vector2 DriftOffset;
            public Color BaseColor;
            public Color OutlineBaseColor;
            public float Age;
            public float Duration;
            public float BaseScale;
            public float InitialTiltDegrees;
            public bool IsScreenSpace;
            public bool Active;
        }

        [Header("References")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private Font uiFont;
        [SerializeField] private Transform playerTransform;

        [Header("Pool & Animation Tuning")]
        [SerializeField, Min(4)] private int poolSize = 20;
        [SerializeField] private float risePixels = 52f;
        [SerializeField] private float horizontalDriftPixels = 16f;
        [SerializeField] private float popupDuration = 0.78f;
        [SerializeField] private int fontSize = 22;
        [SerializeField] private float popOvershootScale = 1.35f;
        [SerializeField, Range(0.05f, 0.4f)] private float popPhaseFraction = 0.18f;
        [SerializeField] private float maxTiltDegrees = 6f;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private PopupSlot[] _pool;
        private int _nextIndex;
        private int _lastCarriedPaper = -1;
        private bool _wasEraserWarning;

        private void Awake()
        {
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }

            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            if (canvasRect == null)
            {
                canvasRect = GetComponent<RectTransform>();
            }

            if (playerTransform == null)
            {
                PlayerController player = FindFirstObjectByType<PlayerController>();
                if (player != null)
                {
                    playerTransform = player.transform;
                }
            }

            if (uiFont == null)
            {
                uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            BuildPool();
        }

        private void OnEnable()
        {
            SubscribeAll();
        }

        private void OnDisable()
        {
            UnsubscribeAll();
        }

        private void Update()
        {
            if (_pool == null || canvasRect == null)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _pool.Length; i++)
            {
                if (!_pool[i].Active)
                {
                    continue;
                }

                _pool[i].Age += dt;
                if (_pool[i].Age >= _pool[i].Duration)
                {
                    _pool[i].Active = false;
                    _pool[i].Rect.gameObject.SetActive(false);
                    continue;
                }

                float progress = Mathf.Clamp01(_pool[i].Age / _pool[i].Duration);

                Vector2 anchorPoint;
                if (_pool[i].IsScreenSpace)
                {
                    anchorPoint = _pool[i].ScreenAnchor;
                }
                else
                {
                    if (targetCamera == null)
                    {
                        _pool[i].Rect.gameObject.SetActive(false);
                        continue;
                    }

                    Vector3 screenPos = targetCamera.WorldToScreenPoint(_pool[i].WorldOrigin);
                    if (screenPos.z < 0f)
                    {
                        _pool[i].Rect.gameObject.SetActive(false);
                        continue;
                    }

                    RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        canvasRect,
                        screenPos,
                        null,
                        out anchorPoint);
                }

                // Cubic ease-out vertical rise + subtle horizontal drift.
                float easeOut = 1f - Mathf.Pow(1f - progress, 3f);
                Vector2 offset = new Vector2(_pool[i].DriftOffset.x * easeOut, risePixels * easeOut);
                _pool[i].Rect.anchoredPosition = anchorPoint + offset;

                // Ink-stamp scale overshoot settling to 1.0x.
                float scaleMultiplier;
                if (progress < popPhaseFraction)
                {
                    float popT = progress / popPhaseFraction;
                    scaleMultiplier = Mathf.Lerp(0.45f, popOvershootScale, Mathf.Sin(popT * Mathf.PI * 0.5f));
                }
                else
                {
                    float settleT = Mathf.Clamp01((progress - popPhaseFraction) / Mathf.Max(0.01f, 0.28f));
                    scaleMultiplier = Mathf.Lerp(popOvershootScale, 1f, 1f - Mathf.Pow(1f - settleT, 2f));
                }

                float finalScale = _pool[i].BaseScale * scaleMultiplier;
                _pool[i].Rect.localScale = new Vector3(finalScale, finalScale, 1f);

                // Stamp tilt settles cleanly to 0 degrees.
                float tiltT = Mathf.Clamp01(progress * 3.5f);
                float zRot = Mathf.Lerp(_pool[i].InitialTiltDegrees, 0f, tiltT);
                _pool[i].Rect.localEulerAngles = new Vector3(0f, 0f, zRot);

                // Hold crisp readability for 65% of lifetime, then fade smoothly.
                float fadeT = progress > 0.65f ? (progress - 0.65f) / 0.35f : 0f;
                float alpha = 1f - (fadeT * fadeT);

                Color c = _pool[i].BaseColor;
                c.a *= alpha;
                _pool[i].Label.color = c;

                if (_pool[i].Outline != null)
                {
                    Color oc = _pool[i].OutlineBaseColor;
                    oc.a *= alpha;
                    _pool[i].Outline.effectColor = oc;
                }
            }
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

            if (gameManager.RunStateMachine != null)
            {
                _lastCarriedPaper = gameManager.RunStateMachine.CarriedPaper;
            }

            IEventBus bus = gameManager.EventBus;
            _subscriptions.Add(bus.Subscribe<EraserStalledEvent>(HandleEraserStalled));
            _subscriptions.Add(bus.Subscribe<EnemyDamagedEvent>(HandleEnemyDamaged));
            _subscriptions.Add(bus.Subscribe<ProjectileReflectedEvent>(HandleProjectileReflected));
            _subscriptions.Add(bus.Subscribe<PaperChangedEvent>(HandlePaperChanged));
            _subscriptions.Add(bus.Subscribe<ComponentPickedUpEvent>(HandleComponentPickedUp));
            _subscriptions.Add(bus.Subscribe<EraserWarningChangedEvent>(HandleEraserWarningChanged));
            _subscriptions.Add(bus.Subscribe<RoomEnteredEvent>(HandleRoomEntered));
        }

        private void UnsubscribeAll()
        {
            for (int i = 0; i < _subscriptions.Count; i++)
            {
                _subscriptions[i]?.Dispose();
            }

            _subscriptions.Clear();
        }

        private void HandleEraserStalled(EraserStalledEvent evt)
        {
            string label = $"+{evt.BonusSeconds:0.#}s STALL!";
            SpawnWorldPopup(
                evt.WorldPosition + Vector3.up * 1.25f,
                label,
                SlateBlue,
                WarmCream,
                popupDuration * 1.25f,
                1.22f,
                0f);
        }

        private void HandleEnemyDamaged(EnemyDamagedEvent evt)
        {
            bool crit = evt.IsReflectedOrCritical;
            string label = crit ? $"{Mathf.RoundToInt(evt.Amount)}!" : $"{Mathf.RoundToInt(evt.Amount)}";
            Color color = crit ? EditorRed : CharcoalInk;
            Color outline = WarmCream;
            float scale = crit ? 1.25f : 0.95f;
            float tilt = UnityEngine.Random.Range(-maxTiltDegrees, maxTiltDegrees);
            SpawnWorldPopup(evt.Position + Vector3.up * 0.75f, label, color, outline, popupDuration, scale, tilt);
        }

        private void HandleProjectileReflected(ProjectileReflectedEvent evt)
        {
            SpawnWorldPopup(
                evt.Position + Vector3.up * 1.0f,
                "REFLECT!",
                EditorRed,
                WarmCream,
                popupDuration * 1.1f,
                1.32f,
                UnityEngine.Random.Range(-4f, 4f));
        }

        private void HandlePaperChanged(PaperChangedEvent evt)
        {
            if (_lastCarriedPaper >= 0 && evt.Carried > _lastCarriedPaper)
            {
                int delta = evt.Carried - _lastCarriedPaper;
                string label = $"+{delta} Paper";
                if (playerTransform != null)
                {
                    SpawnWorldPopup(
                        playerTransform.position + Vector3.up * 1.35f,
                        label,
                        KraftTan,
                        CharcoalInk,
                        popupDuration * 1.05f,
                        1.05f,
                        0f);
                }
                else
                {
                    SpawnScreenPopup(new Vector2(0f, -60f), label, KraftTan, CharcoalInk, popupDuration, 1.05f);
                }
            }

            _lastCarriedPaper = evt.Carried;
        }

        private void HandleComponentPickedUp(ComponentPickedUpEvent evt)
        {
            SpawnScreenPopup(new Vector2(0f, 120f), "RUN BACK!", EditorRed, WarmCream, popupDuration * 1.6f, 1.45f);
        }

        private void HandleEraserWarningChanged(EraserWarningChangedEvent evt)
        {
            if (evt.IsWarning && !_wasEraserWarning)
            {
                SpawnScreenPopup(new Vector2(0f, 155f), "ERASER NEAR!", EditorRed, WarmCream, popupDuration * 1.35f, 1.3f);
            }

            _wasEraserWarning = evt.IsWarning;
        }

        private void HandleRoomEntered(RoomEnteredEvent evt)
        {
            if (string.IsNullOrWhiteSpace(evt.PageLabel))
            {
                return;
            }

            string text = evt.IsSideRoom ? $"{evt.PageLabel} · Side" : evt.PageLabel;
            SpawnScreenPopup(new Vector2(0f, 180f), text, CharcoalInk, WarmCream, popupDuration * 1.25f, 1.08f);
        }

        private void SpawnWorldPopup(
            Vector3 worldPos,
            string text,
            Color color,
            Color outlineColor,
            float duration,
            float baseScale,
            float tiltDegrees)
        {
            if (_pool == null || _pool.Length == 0)
            {
                return;
            }

            int idx = _nextIndex;
            _nextIndex = (_nextIndex + 1) % _pool.Length;

            ref PopupSlot slot = ref _pool[idx];
            slot.IsScreenSpace = false;
            slot.WorldOrigin = worldPos;
            slot.ScreenAnchor = Vector2.zero;
            slot.DriftOffset = new Vector2(UnityEngine.Random.Range(-horizontalDriftPixels, horizontalDriftPixels), 0f);
            slot.BaseColor = color;
            slot.OutlineBaseColor = outlineColor;
            slot.Age = 0f;
            slot.Duration = duration;
            slot.BaseScale = baseScale;
            slot.InitialTiltDegrees = tiltDegrees;
            slot.Active = true;

            slot.Label.text = text;
            slot.Label.color = color;
            if (slot.Outline != null)
            {
                slot.Outline.effectColor = outlineColor;
            }

            slot.Rect.localScale = new Vector3(baseScale * 0.45f, baseScale * 0.45f, 1f);
            slot.Rect.localEulerAngles = new Vector3(0f, 0f, tiltDegrees);
            slot.Rect.gameObject.SetActive(true);
        }

        private void SpawnScreenPopup(
            Vector2 screenAnchor,
            string text,
            Color color,
            Color outlineColor,
            float duration,
            float baseScale)
        {
            if (_pool == null || _pool.Length == 0)
            {
                return;
            }

            int idx = _nextIndex;
            _nextIndex = (_nextIndex + 1) % _pool.Length;

            ref PopupSlot slot = ref _pool[idx];
            slot.IsScreenSpace = true;
            slot.WorldOrigin = Vector3.zero;
            slot.ScreenAnchor = screenAnchor;
            slot.DriftOffset = Vector2.zero;
            slot.BaseColor = color;
            slot.OutlineBaseColor = outlineColor;
            slot.Age = 0f;
            slot.Duration = duration;
            slot.BaseScale = baseScale;
            slot.InitialTiltDegrees = 0f;
            slot.Active = true;

            slot.Label.text = text;
            slot.Label.color = color;
            if (slot.Outline != null)
            {
                slot.Outline.effectColor = outlineColor;
            }

            slot.Rect.anchoredPosition = screenAnchor;
            slot.Rect.localScale = new Vector3(baseScale * 0.45f, baseScale * 0.45f, 1f);
            slot.Rect.localEulerAngles = Vector3.zero;
            slot.Rect.gameObject.SetActive(true);
        }

        private void BuildPool()
        {
            _pool = new PopupSlot[poolSize];
            GameObject container = new GameObject("FloatingFeedbackPool", typeof(RectTransform));
            container.transform.SetParent(canvasRect != null ? canvasRect : transform, false);

            for (int i = 0; i < poolSize; i++)
            {
                GameObject go = new GameObject($"Popup_{i:00}", typeof(RectTransform), typeof(Text), typeof(Outline));
                go.transform.SetParent(container.transform, false);

                RectTransform rect = go.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(180f, 44f);

                Text label = go.GetComponent<Text>();
                label.font = uiFont;
                label.fontSize = fontSize;
                label.fontStyle = FontStyle.Bold;
                label.alignment = TextAnchor.MiddleCenter;
                label.raycastTarget = false;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;

                Outline outline = go.GetComponent<Outline>();
                outline.effectColor = WarmCream;
                outline.effectDistance = new Vector2(1.5f, -1.5f);

                go.SetActive(false);

                _pool[i] = new PopupSlot
                {
                    Rect = rect,
                    Label = label,
                    Outline = outline,
                    BaseScale = 1f,
                    Active = false
                };
            }
        }
    }
}
