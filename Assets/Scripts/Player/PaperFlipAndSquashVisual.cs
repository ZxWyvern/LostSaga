using LostInFolds.Combat;
using LostInFolds.Core;
using UnityEngine;

namespace LostInFolds.Player
{
    /// <summary>
    /// Paper-craft visual feel driver attached to Kimi's child visual Transform.
    /// Provides snappy 180-degree paper flip yaw on left/right aim or move changes,
    /// subtle walk hop bounce, dodge squash-and-stretch, and shot recoil kick.
    /// Respects PauseController.IsPaused.
    /// </summary>
    public class PaperFlipAndSquashVisual : MonoBehaviour
    {
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private PlayerInputReader _inputReader;
        [SerializeField] private PauseController _pauseController;
        [SerializeField] private StaplePistol _staplePistol;

        [Header("Paper Flip")]
        [SerializeField] private float _flipSpeedDegreesPerSecond = 900f;
        [SerializeField] private float _flipDeadzone = 0.08f;

        [Header("Walk Hop")]
        [SerializeField] private float _walkHopFrequency = 11f;
        [SerializeField] private float _walkHopHeight = 0.12f;

        [Header("Dodge Squash & Stretch")]
        [SerializeField] private Vector3 _dodgeScale = new Vector3(0.84f, 0.78f, 1.24f);
        [SerializeField] private float _scaleRecoverSpeed = 14f;

        [Header("Shot Recoil")]
        [SerializeField] private Vector3 _shotRecoilScale = new Vector3(1.12f, 0.92f, 0.86f);
        [SerializeField] private float _recoilKickBack = 0.12f;
        [SerializeField] private float _recoilRecoverSpeed = 16f;

        private Vector3 _baseLocalPosition;
        private Vector3 _baseLocalScale;
        private float _facingSign = 1f;
        private float _currentFlipYaw;
        private float _recoilAmount;
        private bool _wasDodging;

        private void Awake()
        {
            _baseLocalPosition = transform.localPosition;
            _baseLocalScale = transform.localScale;

            if (_playerController == null)
            {
                _playerController = GetComponentInParent<PlayerController>();
            }

            if (_inputReader == null)
            {
                _inputReader = GetComponentInParent<PlayerInputReader>();
            }

            if (_staplePistol == null)
            {
                _staplePistol = GetComponentInParent<StaplePistol>();
            }

            if (_pauseController == null)
            {
                _pauseController = FindFirstObjectByType<PauseController>();
            }
        }

        private void OnEnable()
        {
            if (_staplePistol != null)
            {
                _staplePistol.OnFired += TriggerShotRecoil;
            }
        }

        private void OnDisable()
        {
            if (_staplePistol != null)
            {
                _staplePistol.OnFired -= TriggerShotRecoil;
            }
        }

        public void TriggerShotRecoil()
        {
            _recoilAmount = 1f;
        }

        private void Update()
        {
            if (_pauseController != null && _pauseController.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            UpdatePaperFlip(dt);
            UpdateHopAndRecoil(dt);
            UpdateSquashAndStretch(dt);
        }

        private void UpdatePaperFlip(float dt)
        {
            float horizontalInput = 0f;
            if (_playerController != null && Mathf.Abs(_playerController.AimDirection.x) > _flipDeadzone)
            {
                horizontalInput = _playerController.AimDirection.x;
            }
            else if (_inputReader != null && Mathf.Abs(_inputReader.MoveInput.x) > _flipDeadzone)
            {
                horizontalInput = _inputReader.MoveInput.x;
            }

            if (horizontalInput > _flipDeadzone)
            {
                _facingSign = 1f;
            }
            else if (horizontalInput < -_flipDeadzone)
            {
                _facingSign = -1f;
            }

            float targetYaw = _facingSign >= 0f ? 0f : 180f;
            _currentFlipYaw = Mathf.MoveTowards(_currentFlipYaw, targetYaw, _flipSpeedDegreesPerSecond * dt);
            transform.localRotation = Quaternion.Euler(0f, _currentFlipYaw, 0f);
        }

        private void UpdateHopAndRecoil(float dt)
        {
            bool isMoving = _inputReader != null && _inputReader.MoveInput.sqrMagnitude > 0.04f;
            bool isDodging = _playerController != null && _playerController.IsDodging;

            float hopY = 0f;
            if (isMoving && !isDodging)
            {
                hopY = Mathf.Abs(Mathf.Sin(Time.time * _walkHopFrequency)) * _walkHopHeight;
            }

            if (_recoilAmount > 0f)
            {
                _recoilAmount = Mathf.Max(0f, _recoilAmount - _recoilRecoverSpeed * dt);
            }

            float kickZ = -_recoilKickBack * _recoilAmount;
            transform.localPosition = new Vector3(_baseLocalPosition.x, _baseLocalPosition.y + hopY, _baseLocalPosition.z + kickZ);
        }

        private void UpdateSquashAndStretch(float dt)
        {
            bool isDodging = _playerController != null && _playerController.IsDodging;
            Vector3 targetScale = _baseLocalScale;

            if (isDodging)
            {
                targetScale = Vector3.Scale(_baseLocalScale, _dodgeScale);
            }
            else if (_recoilAmount > 0.01f)
            {
                Vector3 recoilTarget = Vector3.Scale(_baseLocalScale, _shotRecoilScale);
                targetScale = Vector3.Lerp(_baseLocalScale, recoilTarget, _recoilAmount);
            }
            else if (_wasDodging)
            {
                // Subtle rebound squash right when finishing a dodge.
                targetScale = Vector3.Scale(_baseLocalScale, new Vector3(1.1f, 0.9f, 1.05f));
            }

            _wasDodging = isDodging;
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Mathf.Clamp01(_scaleRecoverSpeed * dt));
        }
    }
}
