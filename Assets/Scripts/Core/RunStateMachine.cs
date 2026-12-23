using System;

namespace LostInFolds.Core
{
    /// <summary>
    /// Pure C# state machine governing the run lifecycle, room index,
    /// component pickup, and carried vs. banked Paper rules.
    /// </summary>
    public sealed class RunStateMachine
    {
        private RunPhase _currentPhase;
        private int _currentRoomIndex;
        private int _totalRooms;
        private int _carriedPaper;
        private int _bankedPaper;
        private bool _hasComponent;

        public event Action<RunPhase> OnPhaseChanged;
        public event Action<int, int> OnPaperChanged;
        public event Action<int> OnRoomChanged;

        public RunPhase CurrentPhase => _currentPhase;
        public int CurrentRoomIndex => _currentRoomIndex;
        public int TotalRooms => _totalRooms;
        public int CarriedPaper => _carriedPaper;
        public int BankedPaper => _bankedPaper;
        public bool HasComponent => _hasComponent;

        public RunStateMachine(int totalRooms = 5, int initialBankedPaper = 0, RunPhase initialPhase = RunPhase.Menu)
        {
            _totalRooms = Math.Max(1, totalRooms);
            _bankedPaper = Math.Max(0, initialBankedPaper);
            _currentPhase = initialPhase;
            _currentRoomIndex = 0;
            _carriedPaper = 0;
            _hasComponent = false;
        }

        public void StartNewRun()
        {
            StartNewRun(_totalRooms);
        }

        public void StartNewRun(int totalRooms)
        {
            _totalRooms = Math.Max(1, totalRooms);
            _carriedPaper = 0;
            _hasComponent = false;
            _currentRoomIndex = 0;

            OnPaperChanged?.Invoke(_carriedPaper, _bankedPaper);
            OnRoomChanged?.Invoke(_currentRoomIndex);
            SetPhase(RunPhase.Forward);
        }

        public void EnterRoom(int roomIndex)
        {
            int clamped = Math.Max(0, roomIndex);
            if (_currentRoomIndex == clamped)
            {
                return;
            }

            _currentRoomIndex = clamped;
            OnRoomChanged?.Invoke(_currentRoomIndex);
        }

        public void PickupComponent()
        {
            if (_hasComponent)
            {
                return;
            }

            _hasComponent = true;
            SetPhase(RunPhase.Chase);
        }

        public void CollectPaper(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            _carriedPaper += amount;
            OnPaperChanged?.Invoke(_carriedPaper, _bankedPaper);
        }

        public void Extract()
        {
            if (_currentPhase == RunPhase.Extracted)
            {
                return;
            }

            _bankedPaper += _carriedPaper;
            _carriedPaper = 0;
            _hasComponent = false;

            OnPaperChanged?.Invoke(_carriedPaper, _bankedPaper);
            SetPhase(RunPhase.Extracted);
        }

        /// <summary>
        /// Failing a run clears carried Paper only. Banked Paper and restored villagers stay intact.
        /// </summary>
        public void Fail()
        {
            if (_currentPhase == RunPhase.Failed)
            {
                return;
            }

            _carriedPaper = 0;
            _hasComponent = false;

            OnPaperChanged?.Invoke(_carriedPaper, _bankedPaper);
            SetPhase(RunPhase.Failed);
        }

        public void CompleteStory()
        {
            if (_currentPhase == RunPhase.OpeningStory)
            {
                SetPhase(RunPhase.Village);
            }
            else if (_currentPhase == RunPhase.ClosingStory)
            {
                SetPhase(RunPhase.Menu);
            }
        }

        public void SetPhase(RunPhase nextPhase)
        {
            if (_currentPhase == nextPhase)
            {
                return;
            }

            _currentPhase = nextPhase;
            OnPhaseChanged?.Invoke(_currentPhase);
        }

        public void SetBankedPaper(int bankedPaper)
        {
            int clamped = Math.Max(0, bankedPaper);
            if (_bankedPaper == clamped)
            {
                return;
            }

            _bankedPaper = clamped;
            OnPaperChanged?.Invoke(_carriedPaper, _bankedPaper);
        }

        public bool SpendBankedPaper(int amount)
        {
            if (amount < 0 || _bankedPaper < amount)
            {
                return false;
            }

            _bankedPaper -= amount;
            OnPaperChanged?.Invoke(_carriedPaper, _bankedPaper);
            return true;
        }
    }
}
