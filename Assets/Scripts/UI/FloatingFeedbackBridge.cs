using System;
using System.Collections.Generic;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using UnityEngine;
using UnityEngine.UI;

namespace LostInFolds.UI
{
    /// <summary>
    /// Prewarmed uGUI floating feedback text pool listening strictly to GameManager.EventBus.
    /// Displays "+2s" stall rewards in Slate Blue (#7A8DA6) and damage numbers in Charcoal Ink (#2B2B2B)
    /// or Editor Red (#C0392B) for reflected/critical hits. Zero GC churn during combat.
    /// </summary>
    public class FloatingFeedbackBridge : MonoBehaviour
    {
        private static readonly Color CharcoalInk = new Color(0.169f, 0.169f, 0.169f, 1f);
        private static readonly Color EditorRed = new Color(0.753f, 0.224f, 0.169f, 1f);
        private static readonly Color SlateBlue = new Color(0.478f, 0.553f, 0.651f, 1f);

        private struct PopupSlot
        {
            public RectTransform Rect;
            public Text Label;
            public Vector3 WorldOrigin;
            public Color BaseColor;
            public float Age;
            public float Duration;
            public bool Active;
        }

        [Header("References")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private Font uiFont;

        [Header("Pool Tuning")]
        [SerializeField, Min(4)] private int poolSize = 16;
        [SerializeField] private float risePixels = 42f;
        [SerializeField] private float popupDuration = 0.75f;
        [SerializeField] private int fontSize = 20;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private PopupSlot[] _pool;
        private int _nextIndex;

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
            if (_pool == null || targetCamera == null || canvasRect == null)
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
                    out Vector2 localPoint);

                _pool[i].Rect.anchoredPosition = localPoint + new Vector2(0f, risePixels * progress);

                Color c = _pool[i].BaseColor;
                c.a = 1f - (progress * progress);
                _pool[i].Label.color = c;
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

            IEventBus bus = gameManager.EventBus;
            _subscriptions.Add(bus.Subscribe<EraserStalledEvent>(HandleEraserStalled));
            _subscriptions.Add(bus.Subscribe<EnemyDamagedEvent>(HandleEnemyDamaged));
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
            string label = $"+{evt.BonusSeconds:0.#}s";
            SpawnPopup(evt.WorldPosition + Vector3.up * 1.15f, label, SlateBlue, popupDuration * 1.25f);
        }

        private void HandleEnemyDamaged(EnemyDamagedEvent evt)
        {
            string label = $"{Mathf.RoundToInt(evt.Amount)}";
            Color color = evt.IsReflectedOrCritical ? EditorRed : CharcoalInk;
            SpawnPopup(evt.Position + Vector3.up * 0.7f, label, color, popupDuration);
        }

        private void SpawnPopup(Vector3 worldPos, string text, Color color, float duration)
        {
            if (_pool == null || _pool.Length == 0)
            {
                return;
            }

            int idx = _nextIndex;
            _nextIndex = (_nextIndex + 1) % _pool.Length;

            ref PopupSlot slot = ref _pool[idx];
            slot.WorldOrigin = worldPos;
            slot.BaseColor = color;
            slot.Age = 0f;
            slot.Duration = duration;
            slot.Active = true;
            slot.Label.text = text;
            slot.Label.color = color;
            slot.Rect.gameObject.SetActive(true);
        }

        private void BuildPool()
        {
            _pool = new PopupSlot[poolSize];
            GameObject container = new GameObject("FloatingFeedbackPool", typeof(RectTransform));
            container.transform.SetParent(canvasRect != null ? canvasRect : transform, false);

            for (int i = 0; i < poolSize; i++)
            {
                GameObject go = new GameObject($"Popup_{i:00}", typeof(RectTransform), typeof(Text));
                go.transform.SetParent(container.transform, false);

                RectTransform rect = go.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(120f, 36f);

                Text label = go.GetComponent<Text>();
                label.font = uiFont;
                label.fontSize = fontSize;
                label.fontStyle = FontStyle.Bold;
                label.alignment = TextAnchor.MiddleCenter;
                label.raycastTarget = false;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;

                go.SetActive(false);

                _pool[i] = new PopupSlot
                {
                    Rect = rect,
                    Label = label,
                    Active = false
                };
            }
        }
    }
}
