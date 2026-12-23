using System;
using System.Collections.Generic;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using LostInFolds.Eraser;
using UnityEngine;

namespace LostInFolds.Dungeon
{
    /// <summary>
    /// Coordinates the 5 fixed rooms + 1 optional side treasure room (Tier A).
    /// Tracks player room index, activates The Eraser on component pickup,
    /// handles extraction on returning to Room 0, and resets cleanly between runs.
    /// </summary>
    public class DungeonFlowController : MonoBehaviour
    {
        public const int TierAMainRoomCount = 5;

        [Header("Dungeon Layout")]
        [SerializeField] private List<RoomNode> rooms = new List<RoomNode>();
        [SerializeField] private ComponentPickup componentPickup;
        [SerializeField] private ExtractionZone extractionZone;
        [SerializeField] private Transform playerSpawnPoint;

        [Header("System References")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private EraserController eraserController;
        [SerializeField] private AccessibilitySettings accessibilitySettings;
        [SerializeField] private PauseController pauseController;

        private int _currentRoomIndex;
        private bool _hasComponent;
        private bool _isRunActive;
        private bool _eraserSubscribed;

        public IReadOnlyList<RoomNode> Rooms => rooms;
        public int CurrentRoomIndex => _currentRoomIndex;
        public bool HasComponent => _hasComponent;
        public bool IsRunActive => _isRunActive;
        public Transform PlayerSpawnPoint => playerSpawnPoint;

        public int MainRoomCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < rooms.Count; i++)
                {
                    if (rooms[i] != null && !rooms[i].IsSideTreasureRoom)
                    {
                        count++;
                    }
                }
                return count > 0 ? count : TierAMainRoomCount;
            }
        }

        public string CurrentPageLabel
        {
            get
            {
                RoomNode room = GetRoom(_currentRoomIndex);
                return room != null ? room.PageLabel : $"Page {_currentRoomIndex + 1:00}";
            }
        }

        public event Action<int, string> OnRoomChanged;
        public event Action OnComponentPickedUp;
        public event Action OnRunExtracted;
        public event Action OnRunFailed;
        public event Action OnRoomsReset;

        private void Awake()
        {
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }

            if (eraserController == null)
            {
                eraserController = FindFirstObjectByType<EraserController>();
            }

            if (pauseController == null)
            {
                pauseController = FindFirstObjectByType<PauseController>();
            }
        }

        private void OnEnable()
        {
            SubscribeEraserEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEraserEvents();
        }

        private void Update()
        {
            if (!_isRunActive || !_hasComponent || eraserController == null || eraserController.Timer == null)
            {
                return;
            }

            if (pauseController != null && pauseController.IsPaused)
            {
                return;
            }

            UpdateActiveEraserRoomVisual();
        }

        /// <summary>
        /// Resets all rooms, pickups, and state to start a fresh forward run.
        /// </summary>
        public void StartNewRun()
        {
            ResetDungeon();
            _isRunActive = true;
            _hasComponent = false;
            _currentRoomIndex = 0;
            if (eraserController != null)
            {
                eraserController.SetPlayerRoom(_currentRoomIndex);
            }

            PublishRoomEntered(_currentRoomIndex);
            OnRoomChanged?.Invoke(_currentRoomIndex, CurrentPageLabel);
        }

        /// <summary>
        /// Updates the current room index when the player enters a doorway trigger.
        /// </summary>
        public void NotifyPlayerEnteredRoom(int roomIndex)
        {
            if (roomIndex == _currentRoomIndex && _isRunActive)
            {
                return;
            }

            _currentRoomIndex = roomIndex;

            if (eraserController != null)
            {
                eraserController.SetPlayerRoom(_currentRoomIndex);
            }

            PublishRoomEntered(_currentRoomIndex);
            OnRoomChanged?.Invoke(_currentRoomIndex, CurrentPageLabel);
        }

        /// <summary>
        /// Triggered when the player picks up the target component at the end of the dungeon.
        /// Activates The Eraser chase immediately.
        /// </summary>
        public void NotifyComponentPickedUp()
        {
            if (_hasComponent)
            {
                return;
            }

            _hasComponent = true;

            if (extractionZone != null)
            {
                extractionZone.SetReady(true);
            }

            if (eraserController != null)
            {
                int startRoom = Mathf.Max(0, MainRoomCount - 1);
                eraserController.Activate(startRoom, MainRoomCount);
            }

            if (gameManager != null && gameManager.EventBus != null)
            {
                gameManager.EventBus.Publish(new ComponentPickedUpEvent(_currentRoomIndex));
            }

            OnComponentPickedUp?.Invoke();
        }

        /// <summary>
        /// Triggered when the player returns to Room 0 ExtractionZone while holding the component.
        /// </summary>
        public void NotifyPlayerExtracted()
        {
            if (!_isRunActive || !_hasComponent)
            {
                return;
            }

            _isRunActive = false;

            if (eraserController != null)
            {
                eraserController.ResetEraser();
            }

            OnRunExtracted?.Invoke();
        }

        /// <summary>
        /// Triggered when the player dies or is caught by The Eraser.
        /// </summary>
        public void NotifyPlayerFailed()
        {
            if (!_isRunActive)
            {
                return;
            }

            _isRunActive = false;

            if (eraserController != null)
            {
                eraserController.ResetEraser();
            }

            OnRunFailed?.Invoke();
        }

        /// <summary>
        /// Resets every room, component pickup, extraction gate, and eraser state cleanly.
        /// </summary>
        public void ResetDungeon()
        {
            for (int i = 0; i < rooms.Count; i++)
            {
                if (rooms[i] != null)
                {
                    rooms[i].ResetRoom();
                }
            }

            if (componentPickup != null)
            {
                componentPickup.ResetPickup();
            }

            if (extractionZone != null)
            {
                extractionZone.SetReady(false);
            }

            if (eraserController != null)
            {
                eraserController.ResetEraser();
            }

            _hasComponent = false;
            _currentRoomIndex = 0;
            OnRoomsReset?.Invoke();
        }

        public RoomNode GetRoom(int roomIndex)
        {
            for (int i = 0; i < rooms.Count; i++)
            {
                if (rooms[i] != null && rooms[i].RoomIndex == roomIndex)
                {
                    return rooms[i];
                }
            }

            return null;
        }

        private void SubscribeEraserEvents()
        {
            if (_eraserSubscribed || eraserController == null)
            {
                return;
            }

            eraserController.OnRoomErased += HandleRoomErased;
            eraserController.OnPlayerCaught += HandlePlayerCaught;
            _eraserSubscribed = true;
        }

        private void UnsubscribeEraserEvents()
        {
            if (!_eraserSubscribed || eraserController == null)
            {
                return;
            }

            eraserController.OnRoomErased -= HandleRoomErased;
            eraserController.OnPlayerCaught -= HandlePlayerCaught;
            _eraserSubscribed = false;
        }

        private void HandleRoomErased(int roomIndex)
        {
            bool disableFlash = accessibilitySettings != null && accessibilitySettings.DisableWhiteFlash;
            RoomNode room = GetRoom(roomIndex);
            if (room != null)
            {
                room.SetErased(true, disableFlash);
            }
        }

        private void HandlePlayerCaught()
        {
            NotifyPlayerFailed();
        }

        private void UpdateActiveEraserRoomVisual()
        {
            bool disableFlash = accessibilitySettings != null && accessibilitySettings.DisableWhiteFlash;
            int activeEraserRoom = eraserController.Timer.CurrentRoomIndex;
            float progress = eraserController.Timer.NormalizedRoomProgress;

            RoomNode room = GetRoom(activeEraserRoom);
            if (room != null && !room.IsErased)
            {
                room.SetEraserWaveProgress(progress, disableFlash);
            }
        }

        private void PublishRoomEntered(int roomIndex)
        {
            if (gameManager == null || gameManager.EventBus == null)
            {
                return;
            }

            RoomNode room = GetRoom(roomIndex);
            string label = room != null ? room.PageLabel : $"Page {roomIndex + 1:00}";
            bool isSideRoom = room != null && room.IsSideTreasureRoom;
            gameManager.EventBus.Publish(new RoomEnteredEvent(roomIndex, label, isSideRoom));
        }
    }
}
