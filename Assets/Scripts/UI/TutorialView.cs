using LostInFolds.Dungeon;
using UnityEngine;
using UnityEngine.UI;

namespace LostInFolds.UI
{
    /// <summary>
    /// Paper note with the current instruction, and an arrow that points at the place to go.
    /// Off screen, the arrow waits at the edge of the screen and points outwards.
    /// </summary>
    [DefaultExecutionOrder(1000)] // After the camera has moved.
    public sealed class TutorialView : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private Font font;

        [Header("Colors")]
        [SerializeField] private Color paperColor = new Color(0.957f, 0.922f, 0.867f, 1f);
        [SerializeField] private Color inkColor = new Color(0.169f, 0.169f, 0.169f, 1f);
        [SerializeField] private Color accentColor = new Color(0.753f, 0.224f, 0.169f, 1f);

        [Header("Paper Motion")]
        [SerializeField, Min(0.05f)] private float popSeconds = 0.4f;
        [SerializeField, Min(0f)] private float popOvershoot = 1.7f;
        [SerializeField, Min(0f)] private float posesPerSecond = 15f;
        [SerializeField] private float noteTilt = -1.2f;
        [SerializeField, Min(0f)] private float arrowBob = 14f;
        [SerializeField, Min(0f)] private float arrowBobsPerSecond = 1.4f;

        /// <summary>Behind the cutscene (60) and in front of the HUD (0).</summary>
        private const int CanvasSortingOrder = 5;
        private const float NoteHeight = 92f;
        private const float NotePadding = 26f;
        private const float KeyPadding = 20f;
        private const float EdgeMargin = 70f;
        private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        private RectTransform _canvas;
        private RectTransform _note;
        private RectTransform _keyCap;
        private RectTransform _arrow;
        private Text _key;
        private Text _instruction;
        private Text _count;
        private Text _skip;
        private Transform _target;
        private float _targetHeight;
        private float _noteAge;
        private float _punch;

        public void Show(string key, string instruction, int done, int needed)
        {
            if (_canvas == null) BuildUi();
            _canvas.gameObject.SetActive(true);
            _key.text = key;
            _instruction.text = instruction;
            _instruction.color = inkColor;
            _noteAge = 0f;
            _note.localScale = Vector3.zero;
            SetCount(done, needed);
        }

        public void SetCount(int done, int needed)
        {
            bool isDone = done >= needed;
            _count.text = isDone ? "OK!" : needed > 1 ? $"{done}/{needed}" : string.Empty;
            _punch = 1f;
            Arrange();
        }

        /// <summary>Points the arrow at a place in the world. Null hides it.</summary>
        public void PointAt(Transform target, float height)
        {
            _target = target;
            _targetHeight = height;
        }

        /// <summary>Shows how long the skip key has been held, 0..1.</summary>
        public void SetSkip(float progress)
        {
            if (_skip == null) return;
            _skip.color = Color.Lerp(paperColor, accentColor, progress);
            _skip.rectTransform.localScale = Vector3.one * (1f + 0.15f * progress);
        }

        public void Hide()
        {
            _target = null;
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_canvas != null) Destroy(_canvas.gameObject);
        }

        private void LateUpdate()
        {
            if (_canvas == null || !_canvas.gameObject.activeSelf) return;
            _noteAge += Time.deltaTime;
            _punch = Mathf.MoveTowards(_punch, 0f, Time.deltaTime * 4f);
            float shown = Stepped(_noteAge);
            float scale = PageTurnEasing.PopUp(Mathf.Clamp01(shown / popSeconds), popOvershoot);
            _note.localScale = new Vector3(scale, scale, 1f);
            _count.rectTransform.localScale = Vector3.one * (1f + 0.35f * _punch);
            PlaceArrow();
        }

        private float Stepped(float time) =>
            posesPerSecond > 0f ? Mathf.Floor(time * posesPerSecond) / posesPerSecond : time;

        private void PlaceArrow()
        {
            bool hasTarget = _target != null && _target.gameObject.activeInHierarchy && viewCamera != null;
            _arrow.gameObject.SetActive(hasTarget);
            if (!hasTarget) return;

            Vector3 view = viewCamera.WorldToViewportPoint(_target.position + Vector3.up * _targetHeight);
            if (view.z < 0f) view = new Vector3(1f - view.x, 0f, 1f);
            Vector2 size = _canvas.rect.size;
            Vector2 wanted = Vector2.Scale((Vector2)view - Vector2.one * 0.5f, size);
            Vector2 limit = size * 0.5f - Vector2.one * EdgeMargin;
            var place = new Vector2(Mathf.Clamp(wanted.x, -limit.x, limit.x), Mathf.Clamp(wanted.y, -limit.y, limit.y));
            Vector2 outwards = wanted - place;
            bool isOffScreen = outwards.sqrMagnitude > 1f;
            // The arrow head is drawn pointing down.
            Vector2 direction = isOffScreen ? outwards.normalized : Vector2.down;
            float bob = Mathf.Abs(Mathf.Sin(Stepped(Time.time) * arrowBobsPerSecond * Mathf.PI)) * arrowBob;
            _arrow.anchoredPosition = place - direction * bob;
            _arrow.localRotation = Quaternion.FromToRotation(Vector3.down, direction);
        }

        /// <summary>Key cap, instruction and counter in a row, on a note just wide enough.</summary>
        private void Arrange()
        {
            float keyWidth = string.IsNullOrEmpty(_key.text) ? 0f : Mathf.Max(60f, _key.preferredWidth + KeyPadding * 2f);
            _keyCap.gameObject.SetActive(keyWidth > 0f);
            float textWidth = _instruction.preferredWidth;
            // Room for the counter stays reserved so the note does not change width while counting.
            float countWidth = Mathf.Max(70f, _count.preferredWidth);
            float gap = keyWidth > 0f ? NotePadding : 0f;
            float width = NotePadding * 3f + keyWidth + gap + textWidth + countWidth;
            _note.sizeDelta = new Vector2(width, NoteHeight);

            float x = -width * 0.5f + NotePadding;
            Place(_keyCap, x, keyWidth, 60f);
            x += keyWidth + gap;
            Place(_instruction.rectTransform, x, textWidth, NoteHeight);
            x += textWidth + NotePadding;
            Place(_count.rectTransform, x, countWidth, NoteHeight);
        }

        private static void Place(RectTransform rect, float left, float width, float height)
        {
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(left + width * 0.5f, 0f);
        }

        private void BuildUi()
        {
            var canvasGo = new GameObject("TutorialCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasSortingOrder;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;
            _canvas = (RectTransform)canvasGo.transform;

            _note = CreateBox(_canvas, "Note", paperColor, 5f);
            _note.anchorMin = _note.anchorMax = new Vector2(0.5f, 1f);
            _note.anchoredPosition = new Vector2(0f, -96f);
            _note.localRotation = Quaternion.Euler(0f, 0f, noteTilt);
            _keyCap = CreateBox(_note, "Key", inkColor, 0f);
            _key = CreateText(_keyCap, "Label", 34, paperColor);
            Stretch(_key.rectTransform);
            _instruction = CreateText(_note, "Instruction", 38, inkColor);
            _count = CreateText(_note, "Count", 42, accentColor);

            _skip = CreateText(_canvas, "Skip", 24, paperColor);
            _skip.text = "Tahan [T] - lewati tutorial";
            _skip.gameObject.AddComponent<Outline>().effectColor = inkColor;
            RectTransform skip = _skip.rectTransform;
            skip.anchorMin = skip.anchorMax = skip.pivot = new Vector2(1f, 0f);
            skip.sizeDelta = new Vector2(420f, 40f);
            skip.anchoredPosition = new Vector2(-28f, 20f);
            _skip.alignment = TextAnchor.LowerRight;

            var arrow = new GameObject("Arrow", typeof(RectTransform)).AddComponent<PointerArrowGraphic>();
            arrow.raycastTarget = false;
            arrow.SetColors(accentColor, paperColor);
            _arrow = arrow.rectTransform;
            _arrow.SetParent(_canvas, false);
            _arrow.sizeDelta = new Vector2(58f, 50f);
            _arrow.pivot = new Vector2(0.5f, 0f);
        }

        private RectTransform CreateBox(Transform parent, string name, Color fill, float outline)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = fill;
            image.raycastTarget = false;
            if (outline > 0f)
            {
                var line = image.gameObject.AddComponent<Outline>();
                line.effectColor = inkColor;
                line.effectDistance = new Vector2(outline, outline);
            }

            return image.rectTransform;
        }

        private Text CreateText(Transform parent, string name, int size, Color color)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(parent, false);
            text.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
