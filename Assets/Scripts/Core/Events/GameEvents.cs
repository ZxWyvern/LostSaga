using LostInFolds.Village;
using UnityEngine;

namespace LostInFolds.Core.Events
{
    public readonly struct RunPhaseChangedEvent : IGameEvent
    {
        public readonly RunPhase Previous;
        public readonly RunPhase Current;

        public RunPhaseChangedEvent(RunPhase previous, RunPhase current)
        {
            Previous = previous;
            Current = current;
        }
    }

    public readonly struct PaperChangedEvent : IGameEvent
    {
        public readonly int Carried;
        public readonly int Banked;

        public PaperChangedEvent(int carried, int banked)
        {
            Carried = carried;
            Banked = banked;
        }
    }

    public readonly struct RoomEnteredEvent : IGameEvent
    {
        public readonly int RoomIndex;
        public readonly string PageLabel;
        public readonly bool IsSideRoom;

        public RoomEnteredEvent(int roomIndex, string pageLabel, bool isSideRoom)
        {
            RoomIndex = roomIndex;
            PageLabel = pageLabel;
            IsSideRoom = isSideRoom;
        }
    }

    public readonly struct ComponentPickedUpEvent : IGameEvent
    {
        public readonly int RoomIndex;

        public ComponentPickedUpEvent(int roomIndex)
        {
            RoomIndex = roomIndex;
        }
    }

    public readonly struct EnemyKilledEvent : IGameEvent
    {
        public readonly string EnemyName;
        public readonly Vector3 Position;
        public readonly int PaperDropCount;

        public EnemyKilledEvent(string enemyName, Vector3 position, int paperDropCount)
        {
            EnemyName = enemyName;
            Position = position;
            PaperDropCount = paperDropCount;
        }
    }

    public readonly struct EraserRoomErasedEvent : IGameEvent
    {
        public readonly int RoomIndex;

        public EraserRoomErasedEvent(int roomIndex)
        {
            RoomIndex = roomIndex;
        }
    }

    public readonly struct EraserWarningChangedEvent : IGameEvent
    {
        public readonly bool IsWarning;
        public readonly float RemainingSeconds;
        public readonly int RoomIndex;

        public EraserWarningChangedEvent(bool isWarning, float remainingSeconds, int roomIndex)
        {
            IsWarning = isWarning;
            RemainingSeconds = remainingSeconds;
            RoomIndex = roomIndex;
        }
    }

    public readonly struct PlayerCaughtByEraserEvent : IGameEvent
    {
    }

    public readonly struct PlayerHealthVisualChangedEvent : IGameEvent
    {
        public readonly int StageIndex;
        public readonly float NormalizedHealth;

        public PlayerHealthVisualChangedEvent(int stageIndex, float normalizedHealth)
        {
            StageIndex = stageIndex;
            NormalizedHealth = normalizedHealth;
        }
    }

    public readonly struct PlayerDamagedEvent : IGameEvent
    {
        public readonly float Amount;
        public readonly Vector3 HitPoint;

        public PlayerDamagedEvent(float amount, Vector3 hitPoint)
        {
            Amount = amount;
            HitPoint = hitPoint;
        }
    }

    public readonly struct PlayerDiedEvent : IGameEvent
    {
    }

    public readonly struct ProjectileReflectedEvent : IGameEvent
    {
        public readonly Vector3 Position;
        public readonly Vector3 NewDirection;

        public ProjectileReflectedEvent(Vector3 position, Vector3 newDirection)
        {
            Position = position;
            NewDirection = newDirection;
        }
    }

    public readonly struct PauseChangedEvent : IGameEvent
    {
        public readonly bool IsPaused;

        public PauseChangedEvent(bool isPaused)
        {
            IsPaused = isPaused;
        }
    }

    public readonly struct VillagerRestoredEvent : IGameEvent
    {
        public readonly int RestoredCount;
        public readonly int RemainingBankedPaper;

        public VillagerRestoredEvent(int restoredCount, int remainingBankedPaper)
        {
            RestoredCount = restoredCount;
            RemainingBankedPaper = remainingBankedPaper;
        }
    }

    public readonly struct UpgradeAppliedEvent : IGameEvent
    {
        public readonly UpgradeType Upgrade;

        public UpgradeAppliedEvent(UpgradeType upgrade)
        {
            Upgrade = upgrade;
        }
    }

    public readonly struct RunExtractedEvent : IGameEvent
    {
        public readonly int BankedPaper;

        public RunExtractedEvent(int bankedPaper)
        {
            BankedPaper = bankedPaper;
        }
    }

    public readonly struct RunFailedEvent : IGameEvent
    {
        public readonly int LostCarriedPaper;

        public RunFailedEvent(int lostCarriedPaper)
        {
            LostCarriedPaper = lostCarriedPaper;
        }
    }

    public readonly struct PlayerShotEvent : IGameEvent
    {
        public readonly Vector3 Origin;
        public readonly Vector3 Direction;

        public PlayerShotEvent(Vector3 origin, Vector3 direction)
        {
            Origin = origin;
            Direction = direction;
        }
    }

    public readonly struct EnemyDamagedEvent : IGameEvent
    {
        public readonly Vector3 Position;
        public readonly float Amount;
        public readonly bool IsReflectedOrCritical;

        public EnemyDamagedEvent(Vector3 position, float amount, bool isReflectedOrCritical)
        {
            Position = position;
            Amount = amount;
            IsReflectedOrCritical = isReflectedOrCritical;
        }
    }

    public readonly struct EraserStalledEvent : IGameEvent
    {
        public readonly float BonusSeconds;
        public readonly Vector3 WorldPosition;

        public EraserStalledEvent(float bonusSeconds, Vector3 worldPosition)
        {
            BonusSeconds = bonusSeconds;
            WorldPosition = worldPosition;
        }
    }

    public readonly struct PlayerDodgedEvent : IGameEvent
    {
        public readonly Vector3 Position;
        public readonly Vector3 Direction;

        public PlayerDodgedEvent(Vector3 position, Vector3 direction)
        {
            Position = position;
            Direction = direction;
        }
    }
}
