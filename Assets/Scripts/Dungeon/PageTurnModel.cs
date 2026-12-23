using System;

namespace LostInFolds.Dungeon
{
    public enum PageTurnPhase
    {
        Idle,
        FoldingOldPage,
        TurningSheet,
        UnfoldingNewPage
    }

    /// <summary>
    /// Pure C# rules for walking between book pages:
    /// Idle → fold old content → turn the sheet → unfold new content → Idle.
    /// </summary>
    public sealed class PageTurnModel
    {
        private readonly int _pageCount;
        private readonly float _foldSeconds;
        private readonly float _turnSeconds;
        private readonly float _unfoldSeconds;
        private float _elapsed;

        public PageTurnModel(int pageCount, float foldSeconds, float turnSeconds, float unfoldSeconds, int startPage = 0)
        {
            if (pageCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(pageCount));
            }

            if (startPage < 0 || startPage >= pageCount)
            {
                throw new ArgumentOutOfRangeException(nameof(startPage));
            }

            _pageCount = pageCount;
            _foldSeconds = Math.Max(0.01f, foldSeconds);
            _turnSeconds = Math.Max(0.01f, turnSeconds);
            _unfoldSeconds = Math.Max(0.01f, unfoldSeconds);
            CurrentPage = startPage;
            TargetPage = startPage;
        }

        public int CurrentPage { get; private set; }
        public int TargetPage { get; private set; }
        public PageTurnPhase Phase { get; private set; } = PageTurnPhase.Idle;

        /// <summary>+1 when turning to the next page, -1 when going back.</summary>
        public int Direction { get; private set; }

        public bool IsTurning => Phase != PageTurnPhase.Idle;

        /// <summary>Progress of the active phase, 0..1.</summary>
        public float PhaseProgress => IsTurning ? Math.Min(1f, _elapsed / CurrentDuration) : 0f;

        private float CurrentDuration => Phase switch
        {
            PageTurnPhase.TurningSheet => _turnSeconds,
            PageTurnPhase.UnfoldingNewPage => _unfoldSeconds,
            _ => _foldSeconds
        };

        public bool TryBegin(int direction)
        {
            int target = CurrentPage + direction;
            if (IsTurning || (direction != 1 && direction != -1) || target < 0 || target >= _pageCount)
            {
                return false;
            }

            Direction = direction;
            TargetPage = target;
            _elapsed = 0f;
            Phase = PageTurnPhase.FoldingOldPage;
            return true;
        }

        /// <summary>Advances time. Returns true when the phase changed; advances at most one phase per call.</summary>
        public bool Tick(float deltaTime)
        {
            if (!IsTurning || deltaTime <= 0f)
            {
                return false;
            }

            _elapsed += deltaTime;
            if (_elapsed < CurrentDuration)
            {
                return false;
            }

            _elapsed = 0f;
            switch (Phase)
            {
                case PageTurnPhase.FoldingOldPage:
                    Phase = PageTurnPhase.TurningSheet;
                    break;
                case PageTurnPhase.TurningSheet:
                    CurrentPage = TargetPage;
                    Phase = PageTurnPhase.UnfoldingNewPage;
                    break;
                default:
                    Phase = PageTurnPhase.Idle;
                    break;
            }

            return true;
        }
    }
}
