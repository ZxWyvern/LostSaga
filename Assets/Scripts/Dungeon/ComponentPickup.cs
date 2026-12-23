using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LostInFolds.Dungeon
{
    /// <summary>
    /// Objective component at the end of the dungeon (Page 05).
    /// Picking it up immediately activates The Eraser chase behind the player.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ComponentPickup : MonoBehaviour
    {
        [SerializeField] private DungeonFlowController flowController;
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private bool autoPickupOnTrigger = true;
        [SerializeField] private string playerTag = "Player";
        [SerializeField] private float bobAmplitude = 0.12f;
        [SerializeField] private float bobSpeed = 2.4f;

        private bool _collected;
        private bool _playerInRange;
        private Vector3 _initialVisualLocalPos;

        public bool IsCollected => _collected;
        public event Action OnPickedUp;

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

            if (visualRoot != null)
            {
                _initialVisualLocalPos = visualRoot.transform.localPosition;
            }
        }

        private void Update()
        {
            if (_collected)
            {
                return;
            }

            if (visualRoot != null)
            {
                float offsetY = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
                visualRoot.transform.localPosition = _initialVisualLocalPos + new Vector3(0f, offsetY, 0f);
            }

            if (_playerInRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                Collect();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected || !IsPlayer(other))
            {
                return;
            }

            _playerInRange = true;
            if (autoPickupOnTrigger)
            {
                Collect();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (IsPlayer(other))
            {
                _playerInRange = false;
            }
        }

        public void Collect()
        {
            if (_collected)
            {
                return;
            }

            _collected = true;
            _playerInRange = false;

            if (visualRoot != null)
            {
                visualRoot.SetActive(false);
            }

            if (flowController == null)
            {
                flowController = FindFirstObjectByType<DungeonFlowController>();
            }

            if (flowController != null)
            {
                flowController.NotifyComponentPickedUp();
            }

            OnPickedUp?.Invoke();
        }

        public void ResetPickup()
        {
            _collected = false;
            _playerInRange = false;

            if (visualRoot != null)
            {
                visualRoot.SetActive(true);
                visualRoot.transform.localPosition = _initialVisualLocalPos;
            }
        }

        public void Configure(DungeonFlowController controller, GameObject visual)
        {
            flowController = controller;
            visualRoot = visual;
            if (visualRoot != null)
            {
                _initialVisualLocalPos = visualRoot.transform.localPosition;
            }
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
