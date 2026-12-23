using LostInFolds.Core;
using UnityEngine;

namespace LostInFolds.Combat
{
    /// <summary>
    /// Collectible Paper pickup dropped by defeated enemies or placed in the Side Treasure Room.
    /// Single currency per SSOT / ADR-0003.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PaperDrop : MonoBehaviour
    {
        [SerializeField] private int _paperAmount = 1;
        [SerializeField] private float _bobAmplitude = 0.08f;
        [SerializeField] private float _bobFrequency = 2.5f;
        [SerializeField] private float _spinSpeedDegrees = 90f;
        [SerializeField] private GameManager _gameManager;

        private Vector3 _basePosition;
        private bool _collected;
        private RunStateMachine _runStateMachine;
        private PauseController _pauseController;

        public int PaperAmount => _paperAmount;

        public void Initialize(int paperAmount, RunStateMachine runStateMachine = null, PauseController pauseController = null)
        {
            _paperAmount = paperAmount > 0 ? paperAmount : 1;
            _runStateMachine = runStateMachine;
            _pauseController = pauseController;
            _basePosition = transform.position;
        }

        public void Initialize(int paperAmount, GameManager gameManager, PauseController pauseController = null)
        {
            _paperAmount = paperAmount > 0 ? paperAmount : 1;
            _gameManager = gameManager;
            _runStateMachine = gameManager != null ? gameManager.RunStateMachine : null;
            _pauseController = pauseController != null ? pauseController : (gameManager != null ? gameManager.PauseController : null);
            _basePosition = transform.position;
        }

        public void BindRunState(RunStateMachine runStateMachine, PauseController pauseController = null)
        {
            _runStateMachine = runStateMachine;
            if (pauseController != null)
            {
                _pauseController = pauseController;
            }
        }

        private void Awake()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }

            _basePosition = transform.position;
        }

        private void Update()
        {
            if (_collected)
            {
                return;
            }

            if (_pauseController != null && _pauseController.IsPaused)
            {
                return;
            }

            float offsetY = Mathf.Sin(Time.time * _bobFrequency) * _bobAmplitude;
            transform.position = new Vector3(_basePosition.x, _basePosition.y + offsetY, _basePosition.z);
            transform.Rotate(Vector3.up, _spinSpeedDegrees * Time.deltaTime, Space.World);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected || other == null)
            {
                return;
            }

            bool isPlayer = other.CompareTag("Player") || other.GetComponentInParent<Player.PlayerHealth>() != null;
            if (!isPlayer)
            {
                return;
            }

            Collect();
        }

        private void Collect()
        {
            _collected = true;

            if (_runStateMachine != null)
            {
                _runStateMachine.CollectPaper(_paperAmount);
            }
            else if (_gameManager != null)
            {
                _gameManager.CollectPaper(_paperAmount);
            }

            Destroy(gameObject);
        }
    }
}
