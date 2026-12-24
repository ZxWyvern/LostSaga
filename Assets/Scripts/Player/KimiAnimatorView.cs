using LostInFolds.Data;
using UnityEngine;

namespace LostInFolds.Player
{
    /// <summary>
    /// Drives Kimi's Humanoid Animator (idle / walk / run) and hands its root motion to the PlayerController.
    /// Looking at the cursor runs down the body: the head leads, the torso follows, the legs come last.
    /// Moving legs follow the movement direction; standing legs step around once the waist is twisted too far.
    /// Every part of the pose, including turning and stepping, is held at a limited rate for the paper look;
    /// only the movement through the world stays smooth.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class KimiAnimatorView : MonoBehaviour
    {
        private const float WalkBlend = 0.5f;
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int PlayDirectionId = Animator.StringToHash("PlayDirection");
        private static readonly int LocomotionStateId = Animator.StringToHash("Locomotion");
        private static readonly int RollStateId = Animator.StringToHash("Roll");
        private static readonly int ClimbStateId = Animator.StringToHash("Climb");
        private static readonly int JumpStateId = Animator.StringToHash("Jump");
        private static readonly int LandStateId = Animator.StringToHash("Land");
        private static readonly int BashStateId = Animator.StringToHash("Bash");
        private static readonly int HeadShakeStateId = Animator.StringToHash("HeadShake");
        private static readonly int KneelStateId = Animator.StringToHash("Kneel");

        [SerializeField] private PlayerController _playerController;
        [SerializeField] private GameTuningConfig _tuningConfig;

        [Header("Paper Cadence (poses per second, lower is choppier)")]
        [SerializeField, Range(4f, 60f)] private float _movingPosesPerSecond = 16f;
        [SerializeField, Range(4f, 60f)] private float _idlePosesPerSecond = 12f;

        [Header("Root Motion")]
        [Tooltip("Root speed of the Locomotion blend tree at Speed 0, 1/8, 2/8 ... 1. Measure again after changing its clips.")]
        [SerializeField] private float[] _clipSpeedByBlend = { 0f, 0.17f, 0.45f, 0.97f, 2.15f, 2.55f, 3.36f, 4.23f, 4.97f };

        [Header("Smoothing")]
        [Tooltip("Torso turn. Higher is slower and softer.")]
        [SerializeField, Min(0.01f)] private float _turnSmoothSeconds = 0.17f;
        [SerializeField, Range(0f, 90f)] private float _maxWaistTwist = 60f;
        [Tooltip("Torso turn while a weapon is used.")]
        [SerializeField, Min(0.01f)] private float _aimTurnSeconds = 0.06f;
        [Tooltip("Waist twist while a weapon is used on the run, so Kimi can shoot at something behind.")]
        [SerializeField, Range(0f, 90f)] private float _maxRunningAimTwist = 80f;
        [Tooltip("Speeds below this (units/second) count as standing still.")]
        [SerializeField, Min(0f)] private float _movingThreshold = 0.2f;

        [Header("Head")]
        [Tooltip("Keep below Turn Smooth Seconds so the head leads the torso.")]
        [SerializeField, Min(0.01f)] private float _headSmoothSeconds = 0.08f;
        [SerializeField, Range(0f, 90f)] private float _maxHeadTurn = 65f;
        [Tooltip("How far the head bows when the cursor is close to the feet.")]
        [SerializeField, Range(0f, 45f)] private float _maxLookDown = 25f;
        [Tooltip("Sideways head tilt during fast turns.")]
        [SerializeField, Range(0f, 20f)] private float _maxHeadTilt = 7f;

        [Header("Turning In Place")]
        [Tooltip("Waist twist that makes the feet step right away.")]
        [SerializeField, Range(10f, 60f)] private float _stepStartAngle = 40f;
        [SerializeField, Range(30f, 90f)] private float _maxStepAngle = 80f;
        [SerializeField, Min(0.05f)] private float _stepSeconds = 0.2f;
        [Tooltip("A small twist held this long is also corrected with a step.")]
        [SerializeField, Min(0f)] private float _settleSeconds = 0.35f;
        [SerializeField, Range(0f, 0.4f)] private float _stepHeight = 0.14f;
        [SerializeField, Range(0f, 45f)] private float _toeDrop = 18f;

        [Header("Body Lean (degrees)")]
        [SerializeField, Range(0f, 25f)] private float _runLean = 8f;
        [Tooltip("Extra lean while speeding up, braking or changing direction.")]
        [SerializeField, Range(0f, 25f)] private float _accelerationLean = 9f;
        [SerializeField, Min(0.01f)] private float _leanSmoothSeconds = 0.08f;

        [Header("Dodge Roll")]
        [Tooltip("Time to get back up after the dodge itself has ended.")]
        [SerializeField, Min(0f)] private float _rollRecoverSeconds = 0.2f;
        [Tooltip("Part of the roll clip that is shown.")]
        [SerializeField] private Vector2 _rollClipRange = new Vector2(0.05f, 0.8f);

        private const float RollTurnSmoothSeconds = 0.03f;
        private const float RollExitBlendSeconds = 0.12f;
        private const float HipSmoothSeconds = 0.07f;
        private const float StepBlendSeconds = 0.1f;
        private const float EyeHeight = 1.65f;
        private const float SpineShare = 0.4f;
        private const float NeckShare = 0.35f;
        private const float TiltPerDegreePerSecond = 0.02f;

        private readonly SteppedAnimationClock _clock = new SteppedAnimationClock();
        private readonly LocomotionFacing _facing = new LocomotionFacing();
        private RootMotionSpeed _rootMotion;
        private float _stepSecondsPlayed;
        private float _tunedSpeed;
        private float _rollExitRemaining;
        private bool _wasMoving;
        private bool _facedAim;
        private readonly ProceduralLeg[] _legs = new ProceduralLeg[2];
        private TurnInPlaceStepper _stepper;
        private Animator _animator;
        private ProceduralBone _spine;
        private ProceduralBone _chest;
        private ProceduralBone _neck;
        private ProceduralBone _head;
        private float _legYaw;
        private float _legYawVelocity;
        private float _waistTwist;
        private float _waistTwistVelocity;
        private float _headTurn;
        private float _headTurnVelocity;
        private float _lookDown;
        private float _lookDownVelocity;
        private float _headTilt;
        private float _headTiltVelocity;
        private float _stepWeight;
        private Vector3 _lastVelocity;
        private Vector3 _lean;
        private Vector3 _leanVelocity;
        private float _rollElapsed;
        private bool _isRolling;
        private bool _isShowingRoll;
        private bool _wasDodging;
        private HeldPose _held;
        private KimiAction _action;
        private float _actionTime;
        private float _actionYaw;
        private bool _isShowingAction;

        /// <summary>Turns the chest to the aim, even while running away from it. Set while a weapon is used.</summary>
        public bool FacesAim { get; set; }

        /// <summary>Extra turn of the torso for a swing, in degrees. The head keeps looking at the target.</summary>
        public float SwingTwist { get; set; }

        /// <summary>World yaw of the shown torso, without the sway of the animation.</summary>
        public float TorsoYaw => _held.LegYaw + _held.WaistTwist + SwingTwist;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            Transform head = _animator.GetBoneTransform(HumanBodyBones.Head);
            Transform chest = _animator.GetBoneTransform(HumanBodyBones.Chest);
            if (_playerController == null || _tuningConfig == null || chest == null || head == null)
            {
                Debug.LogError("KimiAnimatorView is missing references.", this);
                enabled = false;
                return;
            }

            _spine = new ProceduralBone(_animator.GetBoneTransform(HumanBodyBones.Spine));
            _chest = new ProceduralBone(chest);
            // Kimi's neck bone is not part of the Humanoid mapping; it is simply the head's parent.
            _neck = new ProceduralBone(head.parent);
            _head = new ProceduralBone(head);
            _legs[TurnInPlaceStepper.Left] = CreateLeg(
                HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
            _legs[TurnInPlaceStepper.Right] = CreateLeg(
                HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
            // OnAnimatorMove receives the root motion; it is never applied to this transform directly.
            _animator.applyRootMotion = true;
            _rootMotion = new RootMotionSpeed(_clipSpeedByBlend);
            _stepper = new TurnInPlaceStepper(_stepStartAngle, _maxStepAngle, _stepSeconds, _settleSeconds);
        }

        private void OnEnable()
        {
            _legYaw = AimYaw;
            _legYawVelocity = _waistTwist = _waistTwistVelocity = 0f;
            _headTurn = _headTurnVelocity = _headTilt = _headTiltVelocity = 0f;
            _stepWeight = 0f;
            _lastVelocity = _lean = _leanVelocity = Vector3.zero;
            _isRolling = _isShowingRoll = _wasDodging = _wasMoving = false;
            _rollExitRemaining = _stepSecondsPlayed = _tunedSpeed = 0f;
            _action = KimiAction.None;
            _isShowingAction = false;
            _rootMotion?.Reset();
            _stepper?.Reset(_legYaw);
            _facing.Reset();
            HoldCurrentPose();
            // Re-enabling restarts the Animator; pose it now so Kimi never pops up mid-stride or in a bind pose.
            _animator.SetFloat(SpeedId, 0f);
            _animator.Play(LocomotionStateId, 0, 0f);
            _animator.speed = 1f;
            _animator.Update(0f);
        }

        private void OnDisable()
        {
            if (_playerController != null)
            {
                _playerController.SetRootMotion(null);
            }
        }

        /// <summary>Shows one moment of a scripted move. Call every frame while the move runs.</summary>
        public void ShowAction(KimiAction action, float normalizedTime, float yaw)
        {
            _action = action;
            _actionTime = normalizedTime;
            _actionYaw = yaw;
        }

        public void ClearAction()
        {
            _action = KimiAction.None;
        }

        private void OnAnimatorMove()
        {
            if (_rootMotion == null || _stepSecondsPlayed <= 0f)
            {
                return;
            }

            Vector3 travel = _animator.deltaPosition;
            travel.y = 0f;
            _rootMotion.AddStep(travel.magnitude, _stepSecondsPlayed, _animator.GetFloat(SpeedId), _tunedSpeed);
            _stepSecondsPlayed = 0f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            // The page turn switches the player off while Kimi folds and pops up; Kimi stands idle all that time.
            bool isPosedByPageTurn = !_playerController.enabled;
            Vector3 velocity = _playerController.AnimationVelocity;
            velocity.y = 0f;
            float speed = velocity.magnitude;
            bool isMoving = speed > _movingThreshold;

            UpdateRoll(dt, isPosedByPageTurn);
            UpdateFacing(velocity, isMoving, isPosedByPageTurn, dt);
            UpdateLean(velocity, dt);

            _rollExitRemaining = _isRolling || _isShowingRoll || _isShowingAction || _action != KimiAction.None
                ? RollExitBlendSeconds
                : Mathf.Max(0f, _rollExitRemaining - dt);
            // The roll has its own fixed distance; the walk clip takes over again once it is fully blended in.
            _playerController.SetRootMotion(_rollExitRemaining > 0f || isPosedByPageTurn ? null : _rootMotion);

            // Starting, stopping and using a weapon show a new pose at once, so the controls stay direct.
            bool showsNow = isMoving != _wasMoving || FacesAim != _facedAim;
            _wasMoving = isMoving;
            _facedAim = FacesAim;
            bool isActive = isMoving || _isRolling || FacesAim || _action != KimiAction.None;
            float step = _clock.Tick(dt, isActive ? _movingPosesPerSecond : _idlePosesPerSecond, showsNow);
            // The Animator evaluates after Update: play all held time at once, then freeze until the next step.
            _animator.speed = step / dt;
            if (step > 0f)
            {
                HoldCurrentPose();
                ShowRollPose();
                ShowActionPose();
                // The controller already ramps the speed; smoothing it again would only delay the root motion.
                _animator.SetFloat(SpeedId, isMoving ? ToBlend(speed) : 0f);
                _tunedSpeed = isMoving ? speed : 0f;
                _stepSecondsPlayed = step;
                _animator.SetFloat(PlayDirectionId, isMoving && _facing.IsBackward ? -1f : 1f);
            }
        }

        private void LateUpdate()
        {
            // The parent turns smoothly on its own, so re-apply the held facing.
            Quaternion lean = Quaternion.AngleAxis(_held.Lean.magnitude, Vector3.Cross(Vector3.up, _held.Lean));
            transform.rotation = lean * Quaternion.Euler(0f, _held.LegYaw, 0f);
            ApplyLeg(TurnInPlaceStepper.Left, _held.LeftFootTurn, _held.LeftFootLift);
            ApplyLeg(TurnInPlaceStepper.Right, _held.RightFootTurn, _held.RightFootLift);
            ApplyUpperBody();
        }

        /// <summary>Turning is simulated every frame, but only this snapshot is shown until the next pose.</summary>
        private void HoldCurrentPose()
        {
            _held.LegYaw = _legYaw;
            _held.Lean = _lean;
            _held.WaistTwist = _waistTwist;
            _held.HeadTurn = _headTurn;
            _held.LookDown = _lookDown;
            _held.HeadTilt = _headTilt;
            if (_stepper == null)
            {
                return;
            }

            _held.LeftFootTurn = GetFootTurn(TurnInPlaceStepper.Left);
            _held.RightFootTurn = GetFootTurn(TurnInPlaceStepper.Right);
            _held.LeftFootLift = _stepper.GetLift(TurnInPlaceStepper.Left) * _stepWeight;
            _held.RightFootLift = _stepper.GetLift(TurnInPlaceStepper.Right) * _stepWeight;
        }

        private float GetFootTurn(int foot)
        {
            return Mathf.DeltaAngle(_legYaw, _stepper.GetFootYaw(foot)) * _stepWeight;
        }

        private void ApplyLeg(int foot, float turn, float lift)
        {
            _legs[foot].Apply(transform.position, transform.forward, turn, lift * _stepHeight, lift * _toeDrop);
        }

        private void ApplyUpperBody()
        {
            _spine.RestorePose();
            _chest.RestorePose();
            _neck.RestorePose();
            _head.RestorePose();

            float twist = _held.WaistTwist + SwingTwist;
            float headTurn = _held.HeadTurn - SwingTwist;
            Turn(_spine, twist * SpineShare);
            Turn(_chest, twist * (1f - SpineShare));
            Turn(_neck, headTurn * NeckShare);
            Turn(_head, headTurn * (1f - NeckShare));

            Quaternion look = Quaternion.Euler(0f, _held.LegYaw + _held.WaistTwist + _held.HeadTurn, 0f);
            Quaternion nod = look * Quaternion.Euler(_held.LookDown, 0f, _held.HeadTilt) * Quaternion.Inverse(look);
            _head.Bone.rotation = nod * _head.Bone.rotation;

            _spine.Commit();
            _chest.Commit();
            _neck.Commit();
            _head.Commit();
        }

        private float AimYaw
        {
            get
            {
                Vector3 aim = _playerController.AimDirection;
                return Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
            }
        }

        private void UpdateFacing(Vector3 velocity, bool isMoving, bool isPosedByPageTurn, float dt)
        {
            float previousLegYaw = _legYaw;
            if (isPosedByPageTurn)
            {
                // Stand straight the way Kimi already faces instead of spinning toward the cursor while folding.
                _stepper.Reset(_legYaw);
            }

            float lookYaw = UpdateLegs(velocity, isMoving, isPosedByPageTurn ? _legYaw : AimYaw, dt);

            // Each part is stored relative to the one below it. Subtracting the lower part's motion first keeps
            // the upper part steady in the world, so the gaze does not swing when the hips catch up.
            float legDelta = Mathf.DeltaAngle(previousLegYaw, _legYaw);
            float previousTorsoYaw = previousLegYaw + _waistTwist;
            float maxTwist = FacesAim && isMoving && _playerController.IsRunning ? _maxRunningAimTwist : _maxWaistTwist;
            // A twist left over from shooting on the run eases back instead of snapping.
            float limit = Mathf.Max(maxTwist, Mathf.Abs(_waistTwist));
            _waistTwist = Mathf.Clamp(_waistTwist - legDelta, -limit, limit);
            float waistTarget = _isRolling ? 0f : Mathf.Clamp(Mathf.DeltaAngle(_legYaw, lookYaw), -maxTwist, maxTwist);
            _waistTwist = Mathf.SmoothDamp(
                _waistTwist, waistTarget, ref _waistTwistVelocity, FacesAim ? _aimTurnSeconds : _turnSmoothSeconds, Mathf.Infinity, dt);

            float torsoYaw = _legYaw + _waistTwist;
            _headTurn = Mathf.Clamp(
                _headTurn - Mathf.DeltaAngle(previousTorsoYaw, torsoYaw), -_maxHeadTurn, _maxHeadTurn);
            float headTarget = _isRolling ? 0f : Mathf.Clamp(Mathf.DeltaAngle(torsoYaw, lookYaw), -_maxHeadTurn, _maxHeadTurn);
            _headTurn = Mathf.SmoothDamp(
                _headTurn, headTarget, ref _headTurnVelocity, _headSmoothSeconds, Mathf.Infinity, dt);

            float lookDownTarget = _isRolling || _facing.IsLookingAhead ? 0f : Mathf.Min(
                _maxLookDown, Mathf.Atan2(EyeHeight, _playerController.AimDistance) * Mathf.Rad2Deg);
            _lookDown = Mathf.SmoothDamp(
                _lookDown, lookDownTarget, ref _lookDownVelocity, _turnSmoothSeconds, Mathf.Infinity, dt);

            float tiltTarget = Mathf.Clamp(-_headTurnVelocity * TiltPerDegreePerSecond, -_maxHeadTilt, _maxHeadTilt);
            _headTilt = Mathf.SmoothDamp(
                _headTilt, tiltTarget, ref _headTiltVelocity, _headSmoothSeconds, Mathf.Infinity, dt);
        }

        private void UpdateRoll(float dt, bool isPosedByPageTurn)
        {
            bool isDodging = _playerController.IsDodging && !isPosedByPageTurn;
            if (isDodging && !_wasDodging)
            {
                _isRolling = true;
                _rollElapsed = 0f;
            }

            _wasDodging = isDodging;
            if (_isRolling)
            {
                _rollElapsed += dt;
                _isRolling = _rollElapsed < RollSeconds && !isPosedByPageTurn;
            }
        }

        private float RollSeconds => _tuningConfig.DodgeDuration + _rollRecoverSeconds;

        /// <summary>The Roll state has speed 0; its pose is picked here so the clip always fits the dodge length.</summary>
        private void ShowRollPose()
        {
            if (_isRolling)
            {
                float time = Mathf.Lerp(_rollClipRange.x, _rollClipRange.y, _rollElapsed / RollSeconds);
                _animator.Play(RollStateId, 0, time);
            }
            else if (_isShowingRoll)
            {
                _animator.CrossFadeInFixedTime(LocomotionStateId, RollExitBlendSeconds);
            }

            _isShowingRoll = _isRolling;
        }

        /// <summary>Like the roll, action states have speed 0 and the shown moment is picked here.</summary>
        private void ShowActionPose()
        {
            if (_action != KimiAction.None)
            {
                _animator.Play(GetStateId(_action), 0, _actionTime);
            }
            else if (_isShowingAction)
            {
                _animator.CrossFadeInFixedTime(LocomotionStateId, RollExitBlendSeconds);
            }

            _isShowingAction = _action != KimiAction.None;
        }

        private static int GetStateId(KimiAction action)
        {
            return action switch
            {
                KimiAction.Climb => ClimbStateId,
                KimiAction.Jump => JumpStateId,
                KimiAction.Bash => BashStateId,
                KimiAction.HeadShake => HeadShakeStateId,
                KimiAction.Kneel => KneelStateId,
                _ => LandStateId
            };
        }

        /// <summary>Leans the whole cut-out from the feet: a little while moving, more while changing speed.</summary>
        private void UpdateLean(Vector3 velocity, float dt)
        {
            Vector3 target = Vector3.zero;
            if (!_isRolling)
            {
                float runSpeed = _tuningConfig.MoveSpeed;
                float runAcceleration = runSpeed / _tuningConfig.AccelerationSeconds;
                Vector3 acceleration = (velocity - _lastVelocity) / dt;
                float speedShare = Mathf.Clamp01(velocity.magnitude / runSpeed);
                target = velocity.normalized * (_runLean * speedShare * speedShare)
                    + Vector3.ClampMagnitude(acceleration / runAcceleration, 1f) * _accelerationLean;
            }

            _lastVelocity = velocity;
            _lean = Vector3.SmoothDamp(_lean, target, ref _leanVelocity, _leanSmoothSeconds, Mathf.Infinity, dt);
        }

        /// <summary>Turns the hips and returns the yaw the upper body should look at.</summary>
        private float UpdateLegs(Vector3 velocity, bool isMoving, float aimYaw, float dt)
        {
            bool isActing = _action != KimiAction.None;
            _stepWeight = Mathf.MoveTowards(_stepWeight, isMoving || _isRolling || isActing ? 0f : 1f, dt / StepBlendSeconds);

            if (isActing)
            {
                _legYaw = Mathf.SmoothDampAngle(
                    _legYaw, _actionYaw, ref _legYawVelocity, RollTurnSmoothSeconds, Mathf.Infinity, dt);
                _stepper.Reset(_legYaw);
                return _legYaw;
            }

            if (_isRolling)
            {
                Vector3 direction = _playerController.DodgeDirection;
                float rollYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
                _legYaw = Mathf.SmoothDampAngle(
                    _legYaw, rollYaw, ref _legYawVelocity, RollTurnSmoothSeconds, Mathf.Infinity, dt);
                _stepper.Reset(_legYaw);
                return aimYaw;
            }

            if (isMoving)
            {
                float moveYaw = Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg;
                float lookYaw = aimYaw;
                float target = moveYaw;
                if (_playerController.IsRunning)
                {
                    lookYaw = _facing.ComputeRunLookYaw(moveYaw, aimYaw, FacesAim);
                }
                else
                {
                    target = _facing.ComputeLegYaw(moveYaw, aimYaw, _maxWaistTwist);
                }

                _legYaw = Mathf.SmoothDampAngle(
                    _legYaw, target, ref _legYawVelocity, _turnSmoothSeconds, Mathf.Infinity, dt);
                if (_stepWeight <= 0f)
                {
                    _stepper.Reset(_legYaw);
                }

                return lookYaw;
            }

            _facing.Reset();
            // No stepping while folded flat by the page turn.
            if (Mathf.Abs(transform.localScale.y - 1f) < 0.01f)
            {
                _stepper.Tick(aimYaw, dt);
            }

            _legYaw = Mathf.SmoothDampAngle(
                _legYaw, _stepper.BodyYaw, ref _legYawVelocity, HipSmoothSeconds, Mathf.Infinity, dt);
            return aimYaw;
        }

        private ProceduralLeg CreateLeg(HumanBodyBones thigh, HumanBodyBones shin, HumanBodyBones foot)
        {
            return new ProceduralLeg(
                _animator.GetBoneTransform(thigh), _animator.GetBoneTransform(shin), _animator.GetBoneTransform(foot));
        }

        private static void Turn(ProceduralBone bone, float degrees)
        {
            bone.Bone.rotation = Quaternion.AngleAxis(degrees, Vector3.up) * bone.Bone.rotation;
        }

        /// <summary>0 = idle, 0.5 = walk speed, 1 = run speed, whatever the tuned speeds are.</summary>
        private float ToBlend(float speed)
        {
            float walk = _tuningConfig.WalkSpeed;
            return speed <= walk
                ? WalkBlend * speed / walk
                : Mathf.Lerp(WalkBlend, 1f, Mathf.InverseLerp(walk, _tuningConfig.MoveSpeed, speed));
        }

        private struct HeldPose
        {
            public float LegYaw;
            public Vector3 Lean;
            public float WaistTwist;
            public float HeadTurn;
            public float LookDown;
            public float HeadTilt;
            public float LeftFootTurn;
            public float RightFootTurn;
            public float LeftFootLift;
            public float RightFootLift;
        }
    }
}
