using LostInFolds.Data;
using LostInFolds.Player;
using LostInFolds.UI;
using UnityEngine;

namespace LostInFolds.Dungeon
{
    /// <summary>
    /// Presents the book page turn: when Kimi reaches the left/right edge of the open book, Kimi disappears,
    /// the old page content folds flat, a sheet turns over the spine, and the new content pops up.
    /// Assumes the book lies along world Z (left page = -Z, right page = +Z). Timing rules live in <see cref="PageTurnModel"/>.
    /// </summary>
    public sealed class BookPageTurnController : MonoBehaviour
    {
        private const float FlatScale = 0.001f;

        [Header("Systems")]
        [SerializeField] private GameTuningConfig tuningConfig;
        [SerializeField] private PlayerController player;
        [SerializeField] private FollowCameraController followCamera;
        [SerializeField] private Camera viewCamera;

        [Header("Book")]
        [Tooltip("Content root of each page spread, in reading order. Pivots must sit on the paper surface.")]
        [SerializeField] private Transform[] pages;
        [Tooltip("Pivot on the spine. Its child sheet extends along local +Z.")]
        [SerializeField] private Transform sheetPivot;
        [Tooltip("Sheet angle around X when lying on the right page.")]
        [SerializeField] private float sheetRightAngle = -4f;
        [Tooltip("Sheet angle around X when lying on the left page.")]
        [SerializeField] private float sheetLeftAngle = -180f;

        [Header("Edges & Anchors")]
        [SerializeField] private Transform leftEdge;
        [SerializeField] private Transform rightEdge;
        [SerializeField] private Transform leftEntry;
        [SerializeField] private Transform rightEntry;
        [Tooltip("What the camera looks at while the sheet turns.")]
        [SerializeField] private Transform turnFocus;

        private PageTurnModel _model;
        private float _defaultFieldOfView;

        public int CurrentPage => _model != null ? _model.CurrentPage : 0;
        public bool IsTurning => _model != null && _model.IsTurning;

        private void Awake()
        {
            if (tuningConfig == null || player == null || followCamera == null || viewCamera == null || sheetPivot == null
                || leftEdge == null || rightEdge == null || leftEntry == null || rightEntry == null || turnFocus == null
                || pages == null || pages.Length == 0)
            {
                Debug.LogError("BookPageTurnController is missing references.", this);
                enabled = false;
                return;
            }

            _model = new PageTurnModel(pages.Length, tuningConfig.PageFoldSeconds, tuningConfig.PageTurnSeconds);
            _defaultFieldOfView = viewCamera.fieldOfView;
            sheetPivot.gameObject.SetActive(false);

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

            player.gameObject.SetActive(false);
            followCamera.SetTarget(turnFocus);
        }

        private void EnterPhase(PageTurnPhase phase)
        {
            switch (phase)
            {
                case PageTurnPhase.TurningSheet:
                    pages[_model.CurrentPage].gameObject.SetActive(false);
                    sheetPivot.gameObject.SetActive(true);
                    break;

                case PageTurnPhase.UnfoldingNewPage:
                    sheetPivot.gameObject.SetActive(false);
                    pages[_model.CurrentPage].gameObject.SetActive(true);
                    followCamera.SetTarget(_model.Direction > 0 ? leftEntry : rightEntry);
                    break;

                case PageTurnPhase.Idle:
                    SetPageHeight(pages[_model.CurrentPage], 1f);
                    followCamera.SetBaseFieldOfView(_defaultFieldOfView);
                    // Colliders just moved with the unfolding page; sync before the player lands on it.
                    Physics.SyncTransforms();
                    player.ResetState((_model.Direction > 0 ? leftEntry : rightEntry).position);
                    player.gameObject.SetActive(true);
                    followCamera.SetTarget(player.transform);
                    break;
            }
        }

        private void ApplyPhaseVisual()
        {
            float t = Mathf.SmoothStep(0f, 1f, _model.PhaseProgress);
            float wideFieldOfView = tuningConfig.PageTurnFieldOfView;

            switch (_model.Phase)
            {
                case PageTurnPhase.FoldingOldPage:
                    SetPageHeight(pages[_model.CurrentPage], 1f - t);
                    followCamera.SetBaseFieldOfView(Mathf.Lerp(_defaultFieldOfView, wideFieldOfView, t));
                    break;

                case PageTurnPhase.TurningSheet:
                    float from = _model.Direction > 0 ? sheetRightAngle : sheetLeftAngle;
                    float to = _model.Direction > 0 ? sheetLeftAngle : sheetRightAngle;
                    // AngleAxis on an interpolated scalar keeps the sheet sweeping over the top of the book.
                    sheetPivot.localRotation = Quaternion.AngleAxis(Mathf.Lerp(from, to, t), Vector3.right);
                    break;

                case PageTurnPhase.UnfoldingNewPage:
                    SetPageHeight(pages[_model.CurrentPage], t);
                    followCamera.SetBaseFieldOfView(Mathf.Lerp(wideFieldOfView, _defaultFieldOfView, t));
                    break;
            }
        }

        private static void SetPageHeight(Transform page, float height)
        {
            page.localScale = new Vector3(1f, Mathf.Max(FlatScale, height), 1f);
        }
    }
}
