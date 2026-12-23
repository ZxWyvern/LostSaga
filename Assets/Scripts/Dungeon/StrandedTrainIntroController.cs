using LostInFolds.Player;
using UnityEngine;
using UnityEngine.UI;

namespace LostInFolds.Dungeon
{
    /// <summary>
    /// Plays a brief initial arrival beat in PrototypeScene: fades in from Warm Cream (#F4EBDD)
    /// and walks Kimi out from the open stranded train doorway into the grass meadow once on load.
    /// </summary>
    public sealed class StrandedTrainIntroController : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private Vector3 doorwayStartPos = new Vector3(3.95f, 13.32f, -15.25f);
        [SerializeField] private Vector3 meadowStopPos = new Vector3(6.50f, 13.32f, -15.16f);
        [SerializeField] private float walkDuration = 1.15f;
        [SerializeField] private float settleDuration = 0.25f;
        [SerializeField] private float fadeDuration = 0.75f;

        private static readonly Color WarmCreamColor = new Color(0.957f, 0.922f, 0.867f, 1f);

        private Image _fadeOverlay;
        private float _elapsed;
        private bool _completed;
        private bool _active;

        private void Awake()
        {
            if (player == null)
            {
                player = FindFirstObjectByType<PlayerController>();
            }

            if (inputReader == null && player != null)
            {
                inputReader = player.GetComponent<PlayerInputReader>();
            }

            BuildFadeOverlay();
        }

        private void Start()
        {
            if (_completed || player == null)
            {
                FinishIntro();
                return;
            }

            _active = true;
            _elapsed = 0f;
            player.ResetState(doorwayStartPos);
            if (inputReader != null)
            {
                inputReader.enabled = false;
            }
        }

        private void Update()
        {
            if (!_active || _completed)
            {
                return;
            }

            _elapsed += Time.deltaTime;

            if (_fadeOverlay != null)
            {
                float fadeAlpha = 1f - Mathf.Clamp01(_elapsed / Mathf.Max(0.1f, fadeDuration));
                Color c = WarmCreamColor;
                c.a = fadeAlpha;
                _fadeOverlay.color = c;
            }

            if (player != null)
            {
                if (_elapsed < walkDuration)
                {
                    Vector3 flatTarget = new Vector3(meadowStopPos.x, player.transform.position.y, meadowStopPos.z);
                    Vector3 delta = flatTarget - player.transform.position;
                    delta.y = 0f;
                    if (delta.sqrMagnitude > 0.04f)
                    {
                        player.SetScriptedWorldMove(delta.normalized, true);
                    }
                    else
                    {
                        player.ClearScriptedMove();
                    }
                }
                else
                {
                    player.ClearScriptedMove();
                }
            }

            if (_elapsed >= walkDuration + settleDuration)
            {
                FinishIntro();
            }
        }

        private void OnDisable()
        {
            if (player != null)
            {
                player.ClearScriptedMove();
            }

            if (inputReader != null)
            {
                inputReader.enabled = true;
            }
        }

        private void FinishIntro()
        {
            _active = false;
            _completed = true;

            if (player != null)
            {
                player.ClearScriptedMove();
            }

            if (inputReader != null)
            {
                inputReader.enabled = true;
            }

            if (_fadeOverlay != null)
            {
                Destroy(_fadeOverlay.canvas.gameObject);
                _fadeOverlay = null;
            }

            enabled = false;
        }

        private void BuildFadeOverlay()
        {
            var canvasGo = new GameObject("StrandedTrainFadeCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;
            canvasGo.AddComponent<CanvasScaler>();

            var imgGo = new GameObject("WarmCreamFade");
            imgGo.transform.SetParent(canvasGo.transform, false);
            var rt = imgGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _fadeOverlay = imgGo.AddComponent<Image>();
            _fadeOverlay.color = WarmCreamColor;
            _fadeOverlay.raycastTarget = false;
        }
    }
}
