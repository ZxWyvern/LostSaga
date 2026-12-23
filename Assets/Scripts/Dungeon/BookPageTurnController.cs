using LostInFolds.Data;
using LostInFolds.Player;
using LostInFolds.UI;
using UnityEngine;

namespace LostInFolds.Dungeon
{
    /// <summary>
    /// Presents the pop-up book page turn. At the left/right edge of the open book Kimi folds down with the page
    /// content, a curling sheet turns over the spine, then the new content and finally Kimi pop up from the paper.
    /// Assumes the book lies along world Z (left page = -Z, right page = +Z). Timing rules live in <see cref="PageTurnModel"/>.
    /// </summary>
    public sealed class BookPageTurnController : MonoBehaviour
    {
        private const float FlatScale = 0.001f;

        [Header("Systems")]
        [SerializeField] private GameTuningConfig tuningConfig;
        [SerializeField] private PlayerController player;
        [Tooltip("Kimi's visual root. Its pivot must sit at the feet.")]
        [SerializeField] private Transform playerVisual;
        [SerializeField] private FollowCameraController followCamera;
        [SerializeField] private Camera viewCamera;

        [Header("Book")]
        [Tooltip("Content root of each page spread, in reading order. Pivots must sit on the paper surface.")]
        [SerializeField] private Transform[] pages;
        [SerializeField] private BendingPageSheet sheet;

        [Header("Edges & Anchors")]
        [SerializeField] private Transform leftEdge;
        [SerializeField] private Transform rightEdge;
        [SerializeField] private Transform leftEntry;
        [SerializeField] private Transform rightEntry;
        [Tooltip("What the camera looks at while the sheet turns.")]
        [SerializeField] private Transform turnFocus;

        [Header("Pop-up Order (part of the fold / unfold phase)")]
        [SerializeField] private Vector2 playerFoldWindow = new Vector2(0f, 0.6f);
        [SerializeField] private Vector2 pageFoldWindow = new Vector2(0.2f, 1f);
        [SerializeField] private Vector2 pagePopWindow = new Vector2(0f, 0.65f);
        [SerializeField] private Vector2 playerPopWindow = new Vector2(0.35f, 1f);

        private PageTurnModel _model;
        private float _defaultFieldOfView;

        public int CurrentPage => _model != null ? _model.CurrentPage : 0;
        public bool IsTurning => _model != null && _model.IsTurning;

        private void Awake()
        {
            if (tuningConfig == null || player == null || playerVisual == null || followCamera == null || viewCamera == null
                || sheet == null || leftEdge == null || rightEdge == null || leftEntry == null || rightEntry == null
                || turnFocus == null || pages == null || pages.Length == 0)
            {
                Debug.LogError("BookPageTurnController is missing references.", this);
                enabled = false;
                return;
            }

            _model = new PageTurnModel(
                pages.Length, tuningConfig.PageFoldSeconds, tuningConfig.PageTurnSeconds, tuningConfig.PageUnfoldSeconds);
            _defaultFieldOfView = viewCamera.fieldOfView;
            sheet.gameObject.SetActive(false);

            for (int i = 0; i < pages.Length; i++)
            {
                SetPageHeight(pages[i], 1f);
                pages[i].gameObject.SetActive(i == _model.CurrentPage);
            }
        }

        private void Update()
        {
            if (!_model.IsTurning)
            {
                TryStartTurn();
                return;
            }

            if (_model.Tick(Time.deltaTime))
            {
                EnterPhase(_model.Phase);
            }

            ApplyPhaseVisual();
        }

        private void TryStartTurn()
        {
            float z = player.transform.position.z;
            int direction = z >= rightEdge.position.z ? 1 : z <= leftEdge.position.z ? -1 : 0;
            if (direction == 0 || !_model.TryBegin(direction))
            {
                return;
            }

            player.enabled = false;
            followCamera.SetTarget(turnFocus);
        }

        private void EnterPhase(PageTurnPhase phase)
        {
            switch (phase)
            {
                case PageTurnPhase.TurningSheet:
                    pages[_model.CurrentPage].gameObject.SetActive(false);
                    player.gameObject.SetActive(false);
                    sheet.gameObject.SetActive(true);
                    break;

                case PageTurnPhase.UnfoldingNewPage:
                    sheet.gameObject.SetActive(false);
                    pages[_model.CurrentPage].gameObject.SetActive(true);
                    // Kimi waits at the entry, still flat and hidden, so the camera can already settle there.
                    player.ResetState((_model.Direction > 0 ? leftEntry : rightEntry).position);
                    followCamera.SetTarget(player.transform);
                    break;

                case PageTurnPhase.Idle:
                    SetPageHeight(pages[_model.CurrentPage], 1f);
                    playerVisual.localScale = Vector3.one;
                    followCamera.SetBaseFieldOfView(_defaultFieldOfView);
                    // Colliders just moved with the unfolding page; sync before the player walks on it.
                    Physics.SyncTransforms();
                    player.gameObject.SetActive(true);
                    player.enabled = true;
                    break;
            }
        }

        private void ApplyPhaseVisual()
        {
            float progress = _model.PhaseProgress;
            float smooth = PageTurnEasing.Smoother(progress);
            float overshoot = tuningConfig.PagePopOvershoot;

            switch (_model.Phase)
            {
                case PageTurnPhase.FoldingOldPage:
                    float playerFold = Slice(progress, playerFoldWindow);
                    SetPlayerHeight(1f - PageTurnEasing.Smoother(playerFold));
                    // Once flat, hide Kimi: the paper margin would otherwise stay visible as a small blob.
                    player.gameObject.SetActive(playerFold < 0.9f);
                    SetPageHeight(pages[_model.CurrentPage], 1f - PageTurnEasing.Smoother(Slice(progress, pageFoldWindow)));
                    followCamera.SetBaseFieldOfView(Mathf.Lerp(_defaultFieldOfView, tuningConfig.PageTurnFieldOfView, smooth));
                    break;

                case PageTurnPhase.TurningSheet:
                    sheet.SetProgress(_model.Direction > 0 ? smooth : 1f - smooth);
                    break;

                case PageTurnPhase.UnfoldingNewPage:
                    SetPageHeight(pages[_model.CurrentPage], PageTurnEasing.PopUp(Slice(progress, pagePopWindow), overshoot));
                    float playerPop = Slice(progress, playerPopWindow);
                    player.gameObject.SetActive(playerPop > 0f);
                    SetPlayerHeight(PageTurnEasing.PopUp(playerPop, overshoot));
                    followCamera.SetBaseFieldOfView(Mathf.Lerp(tuningConfig.PageTurnFieldOfView, _defaultFieldOfView, smooth));
                    break;
            }
        }

        private static float Slice(float progress, Vector2 window)
        {
            return PageTurnEasing.Slice(progress, window.x, window.y);
        }

        private static void SetPageHeight(Transform page, float height)
        {
            page.localScale = new Vector3(1f, Mathf.Max(FlatScale, height), 1f);
        }

        /// <summary>Stretching up slims Kimi a little and squashing widens, so the pop reads as springy paper.</summary>
        private void SetPlayerHeight(float height)
        {
            float width = 1f + (1f - Mathf.Clamp(height, 0f, 1.5f)) * 0.25f;
            playerVisual.localScale = new Vector3(width, Mathf.Max(FlatScale, height), width);
        }
    }
}
