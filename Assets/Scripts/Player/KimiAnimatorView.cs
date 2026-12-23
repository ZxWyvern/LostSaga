using LostInFolds.Data;
using UnityEngine;

namespace LostInFolds.Player
{
    /// <summary>
    /// Drives Kimi's Humanoid Animator (idle / walk / run) from the real CharacterController velocity.
    /// The torso always turns smoothly toward the cursor while the legs follow the movement direction.
    /// Poses are held at a limited rate for the paper look; turning and world movement stay smooth.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class KimiAnimatorView : MonoBehaviour
    {
        private const float WalkBlend = 0.5f;
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int PlayDirectionId = Animator.StringToHash("PlayDirection");

        [SerializeField] private CharacterController _characterController;
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private GameTuningConfig _tuningConfig;

        [Header("Paper Cadence (poses per second, lower is choppier)")]
        [SerializeField, Range(4f, 60f)] private float _movingPosesPerSecond = 24f;
        [SerializeField, Range(4f, 60f)] private float _idlePosesPerSecond = 12f;

        [Header("Smoothing")]
        [SerializeField, Min(0f)] private float _blendSeconds = 0.12f;
        [Tooltip("Higher is slower and softer.")]
        [SerializeField, Min(0.01f)] private float _turnSmoothSeconds = 0.17f;
        [SerializeField, Range(0f, 90f)] private float _maxWaistTwist = 60f;
        [Tooltip("Speeds below this (units/second) count as standing still.")]
        [SerializeField, Min(0f)] private float _movingThreshold = 0.2f;

        private readonly SteppedAnimationClock _clock = new SteppedAnimationClock();
        private readonly LocomotionFacing _facing = new LocomotionFacing();
        private Animator _animator;
        private Transform _chest;
        private Quaternion _chestPose;
        private Quaternion _chestTwisted;
        private float _aimYaw;
        private float _aimYawVelocity;
        private float _legYaw;
        private float _legYawVelocity;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _chest = _animator.GetBoneTransform(HumanBodyBones.Chest);
            if (_characterController == null || _playerController == null || _tuningConfig == null || _chest == null)
            {
                Debug.LogError("KimiAnimatorView is missing references.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            _aimYaw = _legYaw = transform.eulerAngles.y;
            _aimYawVelocity = _legYawVelocity = 0f;
            _facing.Reset();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            Vector3 velocity = _characterController.velocity;
            velocity.y = 0f;
            float speed = velocity.magnitude;
            bool isMoving = speed > _movingThreshold;

            UpdateFacing(velocity, isMoving, dt);

            float step = _clock.Tick(dt, isMoving ? _movingPosesPerSecond : _idlePosesPerSecond);
            // The Animator evaluates after Update: play all held time at once, then freeze until the next step.
            _animator.speed = step / dt;
            if (step > 0f)
            {
                _animator.SetFloat(SpeedId, isMoving ? ToBlend(speed) : 0f, _blendSeconds, step);
                _animator.SetFloat(PlayDirectionId, isMoving && _facing.IsBackward ? -1f : 1f);
            }
        }

        private void LateUpdate()
        {
            // The parent turns on its own, so re-apply our smoothed world facing.
            transform.rotation = Quaternion.Euler(0f, _legYaw, 0f);

            // If the Animator did not rewrite the bone this frame, start again from its untwisted pose.
            if (_chest.localRotation != _chestTwisted)
            {
                _chestPose = _chest.localRotation;
            }

            _chest.localRotation = _chestPose;
            _chest.rotation = Quaternion.AngleAxis(Mathf.DeltaAngle(_legYaw, _aimYaw), Vector3.up) * _chest.rotation;
            _chestTwisted = _chest.localRotation;
        }

        private void UpdateFacing(Vector3 velocity, bool isMoving, float dt)
        {
            Vector3 aim = _playerController.AimDirection;
            float targetAimYaw = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
            float targetLegYaw = targetAimYaw;
            if (isMoving)
            {
                float moveYaw = Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg;
                targetLegYaw = _facing.ComputeLegYaw(moveYaw, targetAimYaw, _maxWaistTwist);
            }

            _aimYaw = Mathf.SmoothDampAngle(_aimYaw, targetAimYaw, ref _aimYawVelocity, _turnSmoothSeconds, Mathf.Infinity, dt);
            _legYaw = Mathf.SmoothDampAngle(_legYaw, targetLegYaw, ref _legYawVelocity, _turnSmoothSeconds, Mathf.Infinity, dt);
        }

        /// <summary>0 = idle, 0.5 = walk speed, 1 = run speed, whatever the tuned speeds are.</summary>
        private float ToBlend(float speed)
        {
            float walk = _tuningConfig.WalkSpeed;
            return speed <= walk
                ? WalkBlend * speed / walk
                : Mathf.Lerp(WalkBlend, 1f, Mathf.InverseLerp(walk, _tuningConfig.MoveSpeed, speed));
        }
    }
}
