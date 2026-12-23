using System;
using UnityEngine;

namespace LostInFolds.Dungeon
{
    /// <summary>
    /// Return gate zone at Room 0 (Page 01 / Village edge).
    /// Completes the run as Extracted when the player enters while holding the component.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ExtractionZone : MonoBehaviour
    {
        [SerializeField] private DungeonFlowController flowController;
        [SerializeField] private GameObject readyHighlight;
        [SerializeField] private string playerTag = "Player";

        private bool _isReady;

        public bool IsReady => _isReady;
        public event Action OnExtracted;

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

            SetReady(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsPlayer(other))
            {
                return;
            }

            if (flowController == null)
            {
                flowController = FindFirstObjectByType<DungeonFlowController>();
            }

            if (flowController != null && flowController.HasComponent)
            {
                flowController.NotifyPlayerExtracted();
                OnExtracted?.Invoke();
            }
        }

        public void SetReady(bool ready)
        {
            _isReady = ready;
            if (readyHighlight != null)
            {
                readyHighlight.SetActive(ready);
            }
        }

        public void Configure(DungeonFlowController controller, GameObject highlight)
        {
            flowController = controller;
            readyHighlight = highlight;
            SetReady(_isReady);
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
