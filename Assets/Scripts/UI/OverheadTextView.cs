using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LostInFolds.UI
{
    /// <summary>
    /// Text that types itself above a character's head, one line after another. Start it with <see cref="Say"/>.
    /// </summary>
    [DefaultExecutionOrder(1000)] // After the cameras have moved, so the text does not trail behind.
    public sealed class OverheadTextView : MonoBehaviour
    {
        [Header("Follow")]
        [Tooltip("Left empty, the head bone of the humanoid model below this object is used.")]
        [SerializeField] private Transform head;
        [Tooltip("World distance between the head bone and the bottom of the text.")]
        [SerializeField, Min(0f)] private float heightAboveHead = 0.55f;

        [Header("Text")]
        [SerializeField] private Font font;
        [SerializeField, Min(8)] private int fontSize = 40;
        [SerializeField, Min(100f)] private float maxTextWidth = 620f;
        [SerializeField] private Color textColor = new Color(0.957f, 0.922f, 0.867f, 1f);
        [SerializeField] private Color outlineColor = new Color(0.169f, 0.169f, 0.169f, 1f);
        [SerializeField, Min(0f)] private float outlineWidth = 3f;

        [Header("Timing")]
        [SerializeField, Min(0f)] private float charactersPerSecond = 22f;
        [Tooltip("Time a line stays after it is fully typed.")]
        [SerializeField, Min(0f)] private float readSeconds = 1.6f;
        [SerializeField, Min(0f)] private float fadeSeconds = 0.35f;

        [Header("Screen")]
        [Tooltip("Free space kept at the edges, as a share of the screen.")]
        [SerializeField] private Vector2 screenMargin = new Vector2(0.03f, 0.05f);

        private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        /// <summary>Behind the HUD and the menus.</summary>
        private const int CanvasSortingOrder = 1;
        private const float WidthStep = 10f;

        private readonly Queue<string> _waitingLines = new Queue<string>();
        private RectTransform _canvasRect;
        private CanvasGroup _group;
        private Text _text;
        private Camera _camera;
        private string _line = string.Empty;
        private int _shownCharacters;
        private float _age;
        private bool _isSpeaking;

        public bool IsSpeaking => _isSpeaking;
        public string CurrentLine => _isSpeaking ? _line : string.Empty;

        /// <summary>Types the given lines one by one. Replaces whatever was being said.</summary>
        public void Say(params string[] lines)
        {
            Stop();
            if (lines == null) return;
            foreach (string line in lines)
            {
                if (!string.IsNullOrWhiteSpace(line)) _waitingLines.Enqueue(line);
            }

            StartNextLine();
        }

        public void Stop()
        {
            _waitingLines.Clear();
            _isSpeaking = false;
            if (_canvasRect != null) _canvasRect.gameObject.SetActive(false);
        }

        private void Awake()
        {
            if (head != null) return;
            var animator = GetComponentInChildren<Animator>(true);
            if (animator != null && animator.isHuman) head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (head == null) head = transform;
        }

        private void OnDisable() => Stop();

        private void OnDestroy()
        {
            if (_canvasRect != null) Destroy(_canvasRect.gameObject);
        }

        private void LateUpdate()
        {
            if (!_isSpeaking) return;

            _age += Time.deltaTime;
            float lineSeconds = OverheadTextModel.LineSeconds(_line.Length, charactersPerSecond, readSeconds, fadeSeconds);
            if (_age >= lineSeconds)
            {
                StartNextLine();
                if (!_isSpeaking) return;
                lineSeconds = OverheadTextModel.LineSeconds(_line.Length, charactersPerSecond, readSeconds, fadeSeconds);
            }

            TypeText();
            bool isVisible = FollowHead();
            _group.alpha = isVisible ? OverheadTextModel.Alpha(_age, lineSeconds, fadeSeconds) : 0f;
        }

        private void StartNextLine()
        {
            if (_waitingLines.Count == 0)
            {
                Stop();
                return;
            }

            if (_canvasRect == null) BuildUi();
            _line = _waitingLines.Dequeue();
            _age = 0f;
            _shownCharacters = -1;
            _isSpeaking = true;
            _group.alpha = 0f;
            _canvasRect.gameObject.SetActive(true);
            FitToText();
        }

        private void TypeText()
        {
            int visible = OverheadTextModel.VisibleCharacters(_age, charactersPerSecond, _line.Length);
            if (visible == _shownCharacters) return;
            _shownCharacters = visible;
            // The rest stays in the text but invisible, so words do not jump to another line while typing.
            _text.text = visible >= _line.Length
                ? _line
                : $"{_line.Substring(0, visible)}<color=#00000000>{_line.Substring(visible)}</color>";
        }

        /// <summary>Moves the text above the head. False when the head is behind the camera.</summary>
        private bool FollowHead()
        {
            if (_camera == null || !_camera.isActiveAndEnabled) _camera = Camera.main;
            if (_camera == null) return false;

            Vector3 view = _camera.WorldToViewportPoint(head.position + Vector3.up * heightAboveHead);
            if (view.z <= 0f) return false;

            Vector2 canvasSize = _canvasRect.rect.size;
            Vector2 anchor = Vector2.Scale((Vector2)view - Vector2.one * 0.5f, canvasSize);
            Vector2 safeSize = Vector2.Scale(canvasSize, Vector2.one - screenMargin * 2f);
            _text.rectTransform.anchoredPosition = OverheadTextModel.PlaceAbove(
                anchor, _text.rectTransform.sizeDelta, new Rect(safeSize * -0.5f, safeSize));
            return true;
        }

        /// <summary>Wraps the text into lines of about the same length.</summary>
        private void FitToText()
        {
            _text.text = _line;
            RectTransform rect = _text.rectTransform;
            float width = Mathf.Min(Mathf.Ceil(_text.preferredWidth) + 1f, maxTextWidth);
            rect.sizeDelta = new Vector2(width, 0f);
            float height = _text.preferredHeight;
            float narrowest = width * 0.5f;
            while (width - WidthStep > narrowest)
            {
                rect.sizeDelta = new Vector2(width - WidthStep, 0f);
                if (_text.preferredHeight > height + 0.5f) break;
                width -= WidthStep;
            }

            rect.sizeDelta = new Vector2(width, height);
        }

        private void BuildUi()
        {
            var canvasGo = new GameObject("OverheadTextCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasSortingOrder;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;
            _group = canvasGo.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            _canvasRect = (RectTransform)canvasGo.transform;

            _text = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            _text.rectTransform.SetParent(_canvasRect, false);
            _text.rectTransform.pivot = new Vector2(0.5f, 0f);
            _text.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _text.fontSize = fontSize;
            _text.alignment = TextAnchor.LowerCenter;
            _text.color = textColor;
            _text.raycastTarget = false;
            _text.supportRichText = true;
            _text.verticalOverflow = VerticalWrapMode.Overflow;

            // Two passes give an even line all around the letters, readable on grass and on paper.
            AddOutline(new Vector2(outlineWidth, 0f), new Vector2(0f, outlineWidth));
        }

        private void AddOutline(params Vector2[] distances)
        {
            foreach (Vector2 distance in distances)
            {
                var outline = _text.gameObject.AddComponent<Outline>();
                outline.effectColor = outlineColor;
                outline.effectDistance = distance;
            }
        }
    }
}
