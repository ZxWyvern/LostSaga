using UnityEngine;

namespace LostInFolds.Dungeon
{
    /// <summary>
    /// Updates the player's current room index when passing through a doorway.
    /// Doors are intentionally never locked during forward or chase phases.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class RoomDoorTrigger : MonoBehaviour
    {
        [SerializeField] private int targetRoomIndex;
        [SerializeField] private DungeonFlowController flowController;
        [SerializeField] private string playerTag = "Player";

        public int TargetRoomIndex => targetRoomIndex;

        private void Reset()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void Awake()
        {
            Collider col = GetComponent<Collider>();
            if (col != null && !col.isTrigger)
            {
                col.isTrigger = true;
            }

            if (flowController == null)
            {
                flowController = FindFirstObjectByType<DungeonFlowController>();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            TryNotify(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryNotify(other);
        }

        private void TryNotify(Collider other)
        {
            if (!IsPlayer(other))
            {
                return;
            }

            if (flowController == null)
            {
                flowController = FindFirstObjectByType<DungeonFlowController>();
            }

            if (flowController == null)
            {
                Debug.LogWarning($"RoomDoorTrigger '{name}' could not find a DungeonFlowController.", this);
                return;
            }

            if (flowController.CurrentRoomIndex != targetRoomIndex)
            {
                flowController.NotifyPlayerEnteredRoom(targetRoomIndex);
            }
        }

        public void Configure(int roomIndex, DungeonFlowController controller)
        {
            targetRoomIndex = roomIndex;
            flowController = controller;
        }

        private bool IsPlayer(Collider other)
        {
            if (other == null)
            {
                return false;
            }

            return other.CompareTag(playerTag) || other.GetComponentInParent<CharacterController>() != null;
        }
    }
}
