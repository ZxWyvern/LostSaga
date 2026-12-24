using LostInFolds.Data;
using LostInFolds.Player;
using LostInFolds.UI;
using UnityEngine;

namespace LostInFolds.Dungeon
{
    /// <summary>
    /// Presents the pop-up book page turn. At the left/right edge of the open book Kimi folds down, then the page turns
    /// over the spine: its own content is pressed flat and rides along, the content of the opposite page is squashed
    /// under it, and both fade out. Afterwards the new content and finally Kimi pop up from the paper.
    /// The camera pulls back to show the sheet turning, then pushes in on the spot where Kimi appears.
    /// Assumes the book lies along world Z (left page = -Z, right page = +Z). Timing rules live in <see cref="PageTurnModel"/>.
    /// </summary>
    public sealed class BookPageTurnController : MonoBehaviour
    {
        private const float FlatScale = 0.001f;
        /// <summary>Ground is searched downwards from this far above the anchors.</summary>
        private const float GroundSearchHeight = 25f;
        /// <summary>Part of the sheet turn after which the camera already heads for the new page.</summary>
        private const float PushInAt = 0.8f;

        [Header("Systems")]
        [SerializeField] private GameTuningConfig tuningConfig;
        [SerializeField] private PlayerController player;
        [Tooltip("Kimi's visual root. Its pivot must sit at the feet.")]
        [SerializeField] private Transform playerVisual;
        [SerializeField] private FollowCameraController followCamera;
        [SerializeField] private Camera viewCamera;

        [Header("Book")]
        [Tooltip("Content of each page spread, in reading order.")]
        [SerializeField] private BookPage[] pages;
        [SerializeField] private BendingPageSheet sheet;
        [Tooltip("Paper of the book, which the turning sheet is bound into.")]
        [SerializeField] private Collider paper;
        [Tooltip("Material with the PaperPageFade shader. Props wear it while their page is turned away.")]
        [SerializeField] private Material leavingMaterial;

        [Header("Edges & Anchors")]
        [SerializeField] private Transform leftEdge;
        [SerializeField] private Transform rightEdge;
        [SerializeField] private Transform leftEntry;
        [SerializeField] private Transform rightEntry;
        [Tooltip("What the camera looks at while the page changes. Moved by this script.")]
        [SerializeField] private Transform turnFocus;

        [Tooltip("Wide view: where the camera looks, relative to the turning sheet's hinge.")]
        [SerializeField] private Vector3 wideViewOffset = new Vector3(4f, 3f, 0f);
        [Tooltip("How far the wide view drifts along with the turning sheet, to each side.")]
        [SerializeField, Min(0f)] private float wideViewDrift = 3f;

        [Header("Pop-up Order (part of the fold / unfold phase)")]
        [SerializeField] private Vector2 playerFoldWindow = new Vector2(0f, 0.6f);
        [Tooltip("Part of the fold in which the content of the lifting page is pressed flat.")]
        [SerializeField] private Vector2 pageFoldWindow = new Vector2(0.2f, 1f);
        [Tooltip("Part of the sheet turn in which the content on the lifting page fades out.")]
        [SerializeField] private Vector2 liftFadeWindow = new Vector2(0.1f, 0.75f);
        [Tooltip("The same for content lying across the spine, which cannot follow the sheet.")]
        [SerializeField] private Vector2 acrossFadeWindow = new Vector2(0f, 0.25f);
        [SerializeField] private Vector2 pagePopWindow = new Vector2(0.66f, 0.92f);
        [SerializeField] private Vector2 playerPopWindow = new Vector2(0.62f, 1f);

        private PageTurnModel _model;
        private Vector3[] _leftEntries;
        private Vector3[] _rightEntries;
        private float _defaultFieldOfView;
        private float _wide;
        private Vector3 _turnStart;
        private float _introElapsed;
        private bool _isIntro;

        /// <summary>Whether Kimi pops up from the first page at the start. Set before Start; an opening cutscene turns it off.</summary>
        public bool PlaysPopUpIntro { get; set; } = true;
        public int CurrentPage => _model != null ? _model.CurrentPage : 0;
        public bool IsTurning => _isIntro || (_model != null && _model.IsTurning);

        private void Awake()
        {
            if (tuningConfig == null || player == null || playerVisual == null || followCamera == null || viewCamera == null
                || sheet == null || leftEdge == null || rightEdge == null || leftEntry == null || rightEntry == null
                || turnFocus == null || paper == null || leavingMaterial == null || pages == null || pages.Length == 0)
            {
                Debug.LogError("BookPageTurnController is missing references.", this);
                enabled = false;
                return;
            }

            _model = new PageTurnModel(
                pages.Length, tuningConfig.PageFoldSeconds, tuningConfig.PageTurnSeconds, tuningConfig.PageUnfoldSeconds);
            _defaultFieldOfView = viewCamera.fieldOfView;
            sheet.gameObject.SetActive(false);

            sheet.BindTo(paper);

            _leftEntries = new Vector3[pages.Length];
            _rightEntries = new Vector3[pages.Length];
            foreach (BookPage page in pages)
            {
                page.gameObject.SetActive(false);
            }

            // Each page stands up alone for a moment, to find the ground where Kimi will appear on its terrain.
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].gameObject.SetActive(true);
                pages[i].SetHeight(1f);
                Physics.SyncTransforms();
                _leftEntries[i] = OnGround(leftEntry.position);
                _rightEntries[i] = OnGround(rightEntry.position);
                pages[i].gameObject.SetActive(false);
            }

            pages[_model.CurrentPage].gameObject.SetActive(true);
            Physics.SyncTransforms();
        }

        private void Start()
        {
            if (!PlaysPopUpIntro)
            {
                return;
            }

            player.ResetState(OnGround(player.transform.position));
            followCamera.SnapToTarget();
            _isIntro = true;
            player.enabled = false;
            SetPlayerHeight(0f);
        }

        /// <summary>Kimi pops up from the first page the same way as after every page turn.</summary>
        private void PlayIntro()
        {
            _introElapsed += Time.deltaTime;
            float progress = _introElapsed / (tuningConfig.PageUnfoldSeconds * (playerPopWindow.y - playerPopWindow.x));
            SetPlayerHeight(PageTurnEasing.PopUp(progress, tuningConfig.PagePopOvershoot));
            if (progress >= 1f)
            {
                _isIntro = false;
                playerVisual.localScale = Vector3.one;
                player.enabled = true;
            }
        }

        /// <summary>The same place, standing on the terrain or the paper.</summary>
        private Vector3 OnGround(Vector3 position)
        {
            Vector3 from = position + Vector3.up * GroundSearchHeight;
            float highest = float.NegativeInfinity;
            foreach (RaycastHit hit in Physics.RaycastAll(
                from, Vector3.down, GroundSearchHeight * 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (!hit.transform.IsChildOf(player.transform))
                {
                    highest = Mathf.Max(highest, hit.point.y);
                }
            }

            if (!float.IsNegativeInfinity(highest))
            {
                position.y = highest + 0.05f;
            }

            return position;
        }

        /// <summary>Pulls back to the whole book for a page change, then pushes in on the place where Kimi appears.</summary>
        private void UpdateView()
        {
            bool isTurningSheet = _model.Phase == PageTurnPhase.TurningSheet;
            bool wantsWide = _model.Phase == PageTurnPhase.FoldingOldPage
                || (isTurningSheet && _model.PhaseProgress < PushInAt);
            _wide = Mathf.MoveTowards(_wide, wantsWide ? 1f : 0f, Time.deltaTime / tuningConfig.PageZoomSeconds);
            float share = PageTurnEasing.Smoother(_wide);
            followCamera.SetBaseFieldOfView(Mathf.Lerp(_defaultFieldOfView, tuningConfig.PageTurnFieldOfView, share));
            if (!_model.IsTurning)
            {
                return;
            }

            bool isArriving = _model.Phase == PageTurnPhase.UnfoldingNewPage
                || (isTurningSheet && _model.PhaseProgress >= PushInAt);
            Vector3 close = isArriving ? EntryPoint : _turnStart;
            Vector3 wide = sheet.transform.position + wideViewOffset;
            float turned = _model.Phase == PageTurnPhase.UnfoldingNewPage ? 1f : isTurningSheet ? _model.PhaseProgress : 0f;
            wide.z += Mathf.Sign(_turnStart.z) * Mathf.Lerp(wideViewDrift, -wideViewDrift, PageTurnEasing.Smoother(turned));
            turnFocus.position = Vector3.Lerp(close, wide, share);
        }

        private Vector3 EntryPoint
        {
            get
            {
                int page = _model.Phase == PageTurnPhase.UnfoldingNewPage ? _model.CurrentPage : _model.TargetPage;
                return (_model.Direction > 0 ? _leftEntries : _rightEntries)[page];
            }
        }

        private void Update()
        {
            UpdateView();
            if (_isIntro)
            {
                PlayIntro();
                return;
            }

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

            _turnStart = turnFocus.position = player.transform.position;
            followCamera.SetTarget(turnFocus);
            player.enabled = false;
            ShowTurn(0f, 0f, 1f, 1f);
            pages[_model.CurrentPage].SetLeaving(true, leavingMaterial, sheet.transform.position.z);
        }

        private void EnterPhase(PageTurnPhase phase)
        {
            switch (phase)
            {
                case PageTurnPhase.TurningSheet:
                    player.gameObject.SetActive(false);
                    sheet.gameObject.SetActive(true);
                    break;

                case PageTurnPhase.UnfoldingNewPage:
                    sheet.gameObject.SetActive(false);
                    BookPage oldPage = pages[_model.CurrentPage - _model.Direction];
                    oldPage.SetLeaving(false, leavingMaterial, sheet.transform.position.z);
                    oldPage.gameObject.SetActive(false);
                    PageTurnShaderState.Clear();
                    // Kimi waits at the entry, still flat and hidden, so the camera can already settle there.
                    player.ResetState(EntryPoint);
                    break;

                case PageTurnPhase.Idle:
                    pages[_model.CurrentPage].gameObject.SetActive(true);
                    pages[_model.CurrentPage].SetHeight(1f);
                    playerVisual.localScale = Vector3.one;
                    // Colliders just moved with the unfolding page; sync before the player walks on it.
                    Physics.SyncTransforms();
                    player.gameObject.SetActive(true);
                    followCamera.SetTarget(player.transform);
                    player.enabled = true;
                    break;
            }
        }

        private void ApplyPhaseVisual()
        {
            float progress = _model.PhaseProgress;
            float overshoot = tuningConfig.PagePopOvershoot;

            switch (_model.Phase)
            {
                case PageTurnPhase.FoldingOldPage:
                    float playerFold = Slice(progress, playerFoldWindow);
                    SetPlayerHeight(1f - PageTurnEasing.Smoother(playerFold));
                    // Once flat, hide Kimi: the paper margin would otherwise stay visible as a small blob.
                    player.gameObject.SetActive(playerFold < 0.9f);
                    ShowTurn(0f, PageTurnEasing.Smoother(Slice(progress, pageFoldWindow)), 1f, 1f);
                    break;

                case PageTurnPhase.TurningSheet:
                    ShowTurn(
                        PageTurnEasing.LiftAndFall(progress), 1f,
                        1f - PageTurnEasing.Smoother(Slice(progress, liftFadeWindow)),
                        1f - PageTurnEasing.Smoother(Slice(progress, acrossFadeWindow)));
                    break;

                case PageTurnPhase.UnfoldingNewPage:
                    float pagePop = Slice(progress, pagePopWindow);
                    pages[_model.CurrentPage].gameObject.SetActive(pagePop > 0f);
                    pages[_model.CurrentPage].SetHeight(PageTurnEasing.PopUp(pagePop, overshoot));
                    float playerPop = Slice(progress, playerPopWindow);
                    player.gameObject.SetActive(playerPop > 0f);
                    SetPlayerHeight(PageTurnEasing.PopUp(playerPop, overshoot));
                    break;
            }
        }

        /// <param name="turned">0 = the page still lies where it was, 1 = it has landed on the opposite page.</param>
        private void ShowTurn(float turned, float press, float liftOpacity, float acrossOpacity)
        {
            sheet.SetProgress(_model.Direction > 0 ? turned : 1f - turned);
            sheet.ShareShape(_model.Direction);
            PageTurnShaderState.Set(_model.Direction, press, liftOpacity, acrossOpacity);
        }

        private void OnDisable()
        {
            PageTurnShaderState.Clear();
        }

        private static float Slice(float progress, Vector2 window)
        {
            return PageTurnEasing.Slice(progress, window.x, window.y);
        }

        /// <summary>Stretching up slims Kimi a little and squashing widens, so the pop reads as springy paper.</summary>
        private void SetPlayerHeight(float height)
        {
            float width = 1f + (1f - Mathf.Clamp(height, 0f, 1.5f)) * 0.25f;
            playerVisual.localScale = new Vector3(width, Mathf.Max(FlatScale, height), width);
        }
    }
}
