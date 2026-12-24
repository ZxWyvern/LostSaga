using LostInFolds.Combat;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using LostInFolds.Village;
using UnityEngine;

namespace LostInFolds.Player
{
    /// <summary>
    /// 2.5D XZ-plane movement controller for Kimi.
    /// Input picks the direction and gait; with a root motion source the animation supplies the actual speed.
    /// Constant MoveSpeed (no sprint/stamina), Space dodge dash with i-frames and cooldown upgrade,
    /// melee slow multiplier during RulerSlash, and smooth free-aim facing toward the mouse ground plane.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private GameTuningConfig _tuningConfig;
        [SerializeField] private PlayerInputReader _inputReader;
        [SerializeField] private PauseController _pauseController;
        [SerializeField] private VillageManager _villageManager;
        [SerializeField] private RulerSlash _rulerSlash;
        [SerializeField] private GameManager _gameManager;
        [SerializeField] private Camera _aimCamera;
        [SerializeField] private float _turnSpeedDegrees = 720f;
        [SerializeField] private float _gravity = -20f;
        [Tooltip("World yaw that W moves toward. Match the scene camera's facing (0 = +Z, 270 = -X).")]
        [SerializeField] private float _movementYawDegrees;
        [Tooltip("On: walk by default, hold Left Shift to run at Move Speed. Off: always Move Speed.")]
        [SerializeField] private bool _enableWalkRun;
        [Tooltip("On: speed ramps up and down briefly. Off: speed changes instantly.")]
        [SerializeField] private bool _smoothAcceleration;

        /// <summary>Share of the attempted distance below which a move counts as stopped by a wall.</summary>
        private const float BlockedShare = 0.2f;

        private CharacterController _characterController;
        private RootMotionSpeed _rootMotion;
        private Vector3 _travelDirection = Vector3.forward;
        private bool _isBlocked;
        private InputBuffer _dodgeBuffer;
        private Vector3 _dodgeDirection = Vector3.forward;
        private Vector3 _aimDirection = Vector3.forward;
        private float _aimDistance = 10f;
        private float _dodgeTimeRemaining;
        private float _iFrameTimeRemaining;
        private float _dodgeCooldownRemaining;
        private float _verticalVelocity;
        private Vector3 _planarVelocity;
        private bool _hasScriptedMove;
        private Vector3 _scriptedWorldDirection;
        private bool _scriptedWalkSpeed;
        private bool _isScripted;
        private Vector3 _scriptVelocity;
        private Vector3 _scriptLookPoint;

        public bool IsDodging => _dodgeTimeRemaining > 0f;
        public bool IsInvulnerable => _iFrameTimeRemaining > 0f;
        public Vector3 AimDirection => _aimDirection;
        public Vector3 DodgeDirection => _dodgeDirection;
        /// <summary>World direction the player is pressing, even while a wall stops the movement.</summary>
        public Vector3 InputDirection => _inputReader != null ? ToWorldDirection(_inputReader.MoveInput) : Vector3.zero;
        /// <summary>Whether the latest movement input was a run. Kept while braking after the input is released.</summary>
        public bool IsRunning { get; private set; }
        /// <summary>Real velocity of the last move. Unlike CharacterController.velocity it clears on reset and disable.</summary>
        public Vector3 Velocity { get; private set; }
        /// <summary>
        /// Velocity the animation should show. Usually what the input asks for, so the animation can lead the movement;
        /// the real velocity while dodging or stopped by a wall, so Kimi does not run on the spot.
        /// </summary>
        public Vector3 AnimationVelocity { get; private set; }
        /// <summary>Ground distance from Kimi to the cursor.</summary>
        public float AimDistance => _aimDistance;
        public bool CanDodge => _dodgeTimeRemaining <= 0f && _dodgeCooldownRemaining <= 0f;

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();

            if (_inputReader == null)
            {
                _inputReader = GetComponent<PlayerInputReader>();
            }

            if (_rulerSlash == null)
            {
                _rulerSlash = GetComponent<RulerSlash>();
            }

            if (_aimCamera == null)
            {
                _aimCamera = Camera.main;
            }

            if (_gameManager == null)
            {
                _gameManager = FindFirstObjectByType<GameManager>();
            }

            float bufferSeconds = _tuningConfig != null ? _tuningConfig.InputBufferSeconds : 0.12f;
            _dodgeBuffer = new InputBuffer(bufferSeconds);
        }

        private void Update()
        {
            if (_pauseController != null && _pauseController.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            UpdateTimers(dt);
            UpdateAimDirection();

            if (!_isScripted && _inputReader != null && _inputReader.DodgePressedThisFrame)
            {
                _dodgeBuffer.SetDuration(_tuningConfig != null ? _tuningConfig.InputBufferSeconds : 0.12f);
                _dodgeBuffer.Buffer();
            }

            if (_dodgeBuffer.IsBuffered && CanDodge && _dodgeBuffer.Consume())
            {
                StartDodge();
            }

            Vector3 inputVelocity = ComputeHorizontalVelocity(dt);
            Vector3 horizontalVelocity = ApplyRootMotion(inputVelocity);
            ApplyGravity(dt);

            Vector3 motion = horizontalVelocity;
            motion.y = _verticalVelocity;
            _characterController.Move(motion * dt);
            Velocity = _characterController.velocity;
            UpdateAnimationVelocity(inputVelocity, horizontalVelocity);

            UpdateFacing(dt);
        }

        private void OnDisable()
        {
            Velocity = AnimationVelocity = Vector3.zero;
        }

        /// <summary>Lets an animation drive the walking speed. Pass null to move at the tuned speed directly.</summary>
        public void SetRootMotion(RootMotionSpeed source)
        {
            _rootMotion = source;
        }

        public void SetScriptedWorldMove(Vector3 worldDirection, bool walkSpeed = true)
        {
            _hasScriptedMove = worldDirection.sqrMagnitude > 0.0001f;
            _scriptedWorldDirection = _hasScriptedMove ? worldDirection.normalized : Vector3.zero;
            _scriptedWalkSpeed = walkSpeed;
        }

        public void ClearScriptedMove()
        {
            _hasScriptedMove = false;
            _scriptedWorldDirection = Vector3.zero;
        }

        /// <summary>A cutscene moves Kimi instead of the player, with the same movement and animation. Call again to change it.</summary>
        public void SetScript(Vector3 velocity, Vector3 lookPoint)
        {
            _isScripted = true;
            _scriptVelocity = velocity;
            _scriptLookPoint = lookPoint;
        }

        /// <summary>Gives control back to the player.</summary>
        public void ClearScript()
        {
            _isScripted = false;
        }

        private Vector3 ApplyRootMotion(Vector3 inputVelocity)
        {
            if (inputVelocity.sqrMagnitude > 0.0001f)
            {
                _travelDirection = inputVelocity.normalized;
            }

            // At a wall the legs stand still and have no root motion, so the input itself tests whether the way is free.
            return _rootMotion == null || IsDodging || _isBlocked ? inputVelocity : _travelDirection * _rootMotion.Value;
        }

        private void UpdateAnimationVelocity(Vector3 inputVelocity, Vector3 attemptedVelocity)
        {
            Vector3 actual = new Vector3(Velocity.x, 0f, Velocity.z);
            // Too slow to judge: keep the last answer, but standing still always clears it.
            if (inputVelocity.sqrMagnitude < 0.01f)
            {
                _isBlocked = false;
            }
            else if (attemptedVelocity.sqrMagnitude > 0.25f)
            {
                _isBlocked = actual.sqrMagnitude < attemptedVelocity.sqrMagnitude * BlockedShare * BlockedShare;
            }

            AnimationVelocity = IsDodging || _isBlocked ? actual : inputVelocity;
        }

        public void ResetState(Vector3 spawnPosition)
        {
            _dodgeTimeRemaining = 0f;
            _iFrameTimeRemaining = 0f;
            _dodgeCooldownRemaining = 0f;
            _verticalVelocity = 0f;
            _planarVelocity = Vector3.zero;
            Velocity = AnimationVelocity = Vector3.zero;
            _isBlocked = false;
            _rootMotion?.Reset();
            _dodgeBuffer?.Clear();

            bool wasEnabled = _characterController.enabled;
            _characterController.enabled = false;
            transform.position = spawnPosition;
            _characterController.enabled = wasEnabled;
        }

        private void UpdateTimers(float dt)
        {
            if (_dodgeTimeRemaining > 0f)
            {
                _dodgeTimeRemaining = Mathf.Max(0f, _dodgeTimeRemaining - dt);
            }

            if (_iFrameTimeRemaining > 0f)
            {
                _iFrameTimeRemaining = Mathf.Max(0f, _iFrameTimeRemaining - dt);
            }

            if (_dodgeCooldownRemaining > 0f)
            {
                _dodgeCooldownRemaining = Mathf.Max(0f, _dodgeCooldownRemaining - dt);
            }

            _dodgeBuffer?.Tick(dt);
        }

        private void StartDodge()
        {
            float duration = _tuningConfig != null ? _tuningConfig.DodgeDuration : 0.25f;
            float iFrames = _tuningConfig != null ? _tuningConfig.DodgeIFrames : 0.2f;
            float baseCooldown = _tuningConfig != null ? _tuningConfig.DodgeCooldown : 0.6f;
            float cooldownMultiplier = _villageManager != null ? _villageManager.GetDodgeCooldownMultiplier() : 1f;

            Vector2 move = _inputReader != null ? _inputReader.MoveInput : Vector2.zero;
            if (move.sqrMagnitude > 0.01f)
            {
                _dodgeDirection = ToWorldDirection(move).normalized;
            }
            else if (_aimDirection.sqrMagnitude > 0.01f)
            {
                _dodgeDirection = _aimDirection.normalized;
            }
            else
            {
                _dodgeDirection = transform.forward;
            }

            _dodgeTimeRemaining = duration;
            _iFrameTimeRemaining = iFrames;
            _dodgeCooldownRemaining = baseCooldown * cooldownMultiplier;

            if (_gameManager != null && _gameManager.EventBus != null)
            {
                _gameManager.EventBus.Publish(new PlayerDodgedEvent(transform.position, _dodgeDirection));
            }
        }

        private Vector3 ComputeHorizontalVelocity(float dt)
        {
            Vector3 walkVelocity = ComputeWalkVelocity();
            if (_dodgeTimeRemaining > 0f)
            {
                float duration = _tuningConfig != null && _tuningConfig.DodgeDuration > 0f ? _tuningConfig.DodgeDuration : 0.25f;
                float distance = _tuningConfig != null ? _tuningConfig.DodgeDistance : 3f;
                float dodgeSpeed = distance / duration;
                // Leave the dodge at normal speed, so holding a direction flows straight into walking or running.
                _planarVelocity = _dodgeDirection * walkVelocity.magnitude;
                return _dodgeDirection * dodgeSpeed;
            }

            if (!_smoothAcceleration || _tuningConfig == null)
            {
                return walkVelocity;
            }

            bool speedingUp = walkVelocity.sqrMagnitude >= _planarVelocity.sqrMagnitude;
            float seconds = speedingUp ? _tuningConfig.AccelerationSeconds : _tuningConfig.DecelerationSeconds;
            _planarVelocity = Vector3.MoveTowards(_planarVelocity, walkVelocity, _tuningConfig.MoveSpeed / seconds * dt);
            return _planarVelocity;
        }

        private Vector3 ComputeWalkVelocity()
        {
            if (_hasScriptedMove)
            {
                float scriptedSpeed = _tuningConfig != null
                    ? (_scriptedWalkSpeed ? _tuningConfig.WalkSpeed : _tuningConfig.MoveSpeed)
                    : 3.0f;
                IsRunning = !_scriptedWalkSpeed;
                return _scriptedWorldDirection * scriptedSpeed;
            }

            if (_isScripted)
            {
                IsRunning = false;
                return _scriptVelocity;
            }

            Vector2 move = _inputReader != null ? _inputReader.MoveInput : Vector2.zero;
            Vector3 moveDirection = ToWorldDirection(move);
            if (moveDirection.sqrMagnitude > 1f)
            {
                moveDirection.Normalize();
            }

            float speed = _tuningConfig != null ? _tuningConfig.MoveSpeed : 5f;
            bool isWalking = _enableWalkRun && _tuningConfig != null && _inputReader != null && !_inputReader.RunHeld;
            if (moveDirection.sqrMagnitude > 0.01f)
            {
                IsRunning = !isWalking;
            }

            if (isWalking)
            {
                speed = _tuningConfig.WalkSpeed;
            }

            if (_rulerSlash != null && _rulerSlash.IsSlashing)
            {
                float meleePenalty = _tuningConfig != null ? _tuningConfig.MeleeSpeedMultiplier : 0.7f;
                speed *= meleePenalty;
            }

            return moveDirection * speed;
        }

        private Vector3 ToWorldDirection(Vector2 input)
        {
            return Quaternion.Euler(0f, _movementYawDegrees, 0f) * new Vector3(input.x, 0f, input.y);
        }

        private void ApplyGravity(float dt)
        {
            if (_characterController.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            else
            {
                _verticalVelocity += _gravity * dt;
            }
        }

        private void UpdateAimDirection()
        {
            if (_hasScriptedMove)
            {
                _aimDirection = _scriptedWorldDirection;
                return;
            }

            if (_isScripted)
            {
                AimAt(_scriptLookPoint);
                return;
            }

            if (_inputReader == null)
            {
                return;
            }

            if (_aimCamera == null)
            {
                _aimCamera = Camera.main;
            }

            if (_aimCamera == null)
            {
                return;
            }

            Ray ray = _aimCamera.ScreenPointToRay(_inputReader.MouseScreenPosition);
            Plane groundPlane = new Plane(Vector3.up, new Vector3(0f, transform.position.y, 0f));

            if (groundPlane.Raycast(ray, out float enterDistance))
            {
                AimAt(ray.GetPoint(enterDistance));
            }
        }

        private void AimAt(Vector3 targetPoint)
        {
            Vector3 flatDelta = targetPoint - transform.position;
            flatDelta.y = 0f;
            if (flatDelta.sqrMagnitude > 0.001f)
            {
                _aimDirection = flatDelta.normalized;
                _aimDistance = flatDelta.magnitude;
            }
        }

        private void UpdateFacing(float dt)
        {
            Vector3 desiredForward = _dodgeTimeRemaining > 0f ? _dodgeDirection : _aimDirection;
            if (desiredForward.sqrMagnitude <= 0.001f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(desiredForward, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, _turnSpeedDegrees * dt);
        }
    }
}
