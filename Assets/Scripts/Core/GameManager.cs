using LostInFolds.Core.Events;
using LostInFolds.Data;
using UnityEngine;

namespace LostInFolds.Core
{
    /// <summary>
    /// Thin scene-level coordinator exposing RunStateMachine, IEventBus, and shared config references.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        [SerializeField] private GameTuningConfig tuningConfig;
        [SerializeField] private AccessibilitySettings accessibilitySettings;
        [SerializeField] private PauseController pauseController;
        [SerializeField, Min(1)] private int defaultTotalRooms = 5;

        private RunStateMachine _runStateMachine;
        private IEventBus _eventBus;
        private RunPhase _lastPublishedPhase;
        private bool _subscribedToStateMachine;

        public GameTuningConfig TuningConfig => tuningConfig;
        public AccessibilitySettings AccessibilitySettings => accessibilitySettings;
        public PauseController PauseController => pauseController;

        public IEventBus EventBus => _eventBus ??= new GameEventBus();

        public RunStateMachine RunStateMachine
        {
            get
            {
                if (_runStateMachine == null)
                {
                    _runStateMachine = new RunStateMachine(defaultTotalRooms);
                    _lastPublishedPhase = _runStateMachine.CurrentPhase;
                }

                SubscribeStateMachineEvents();
                return _runStateMachine;
            }
        }

        private void Awake()
        {
            _eventBus ??= new GameEventBus();
            if (_runStateMachine == null)
            {
                _runStateMachine = new RunStateMachine(defaultTotalRooms);
                _lastPublishedPhase = _runStateMachine.CurrentPhase;
            }

            SubscribeStateMachineEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeStateMachineEvents();
        }

        public void SetEventBus(IEventBus eventBus)
        {
            _eventBus = eventBus ?? new GameEventBus();
        }

        public void CollectPaper(int amount)
        {
            RunStateMachine.CollectPaper(amount);
        }

        public void StartNewRun()
        {
            if (pauseController != null && pauseController.IsPaused)
            {
                pauseController.SetPaused(false);
            }

            RunStateMachine.StartNewRun(defaultTotalRooms);
        }

        public void ReturnToVillage()
        {
            if (pauseController != null && pauseController.IsPaused)
            {
                pauseController.SetPaused(false);
            }

            RunStateMachine.SetPhase(RunPhase.Village);
        }

        public void ReturnToMenu()
        {
            if (pauseController != null && pauseController.IsPaused)
            {
                pauseController.SetPaused(false);
            }

            RunStateMachine.SetPhase(RunPhase.Menu);
        }

        private void SubscribeStateMachineEvents()
        {
            if (_subscribedToStateMachine || _runStateMachine == null)
            {
                return;
            }

            _runStateMachine.OnPhaseChanged += HandlePhaseChanged;
            _runStateMachine.OnPaperChanged += HandlePaperChanged;
            _subscribedToStateMachine = true;
        }

        private void UnsubscribeStateMachineEvents()
        {
            if (!_subscribedToStateMachine || _runStateMachine == null)
            {
                return;
            }

            _runStateMachine.OnPhaseChanged -= HandlePhaseChanged;
            _runStateMachine.OnPaperChanged -= HandlePaperChanged;
            _subscribedToStateMachine = false;
        }

        private void HandlePhaseChanged(RunPhase nextPhase)
        {
            RunPhase previous = _lastPublishedPhase;
            _lastPublishedPhase = nextPhase;
            EventBus.Publish(new RunPhaseChangedEvent(previous, nextPhase));
        }

        private void HandlePaperChanged(int carried, int banked)
        {
            EventBus.Publish(new PaperChangedEvent(carried, banked));
        }
    }
}
