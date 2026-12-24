using System;
using LostInFolds.Combat;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using UnityEngine;

namespace LostInFolds.Player
{
    /// <summary>
    /// Shows combat on Kimi: both hands bring the stapler up while shooting, the left hand draws the ruler from the
    /// back for a swing, hits squash the cut-out and flash red, and lost health fades the paper.
    /// Runs after <see cref="KimiAnimatorView"/> and only touches the arms, so both can pose the same body.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Animator), typeof(KimiAnimatorView))]
    public sealed class KimiCombatView : MonoBehaviour
    {
        private static readonly int FadeAmountId = Shader.PropertyToID("_FadeAmount");
        private static readonly int HitFlashAmountId = Shader.PropertyToID("_HitFlashAmount");
        private static readonly int DisableFlashId = Shader.PropertyToID("_DisableFlash");

        [Header("References")]
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private PlayerHealth _playerHealth;
        [SerializeField] private StaplePistol _staplePistol;
        [SerializeField] private RulerSlash _rulerSlash;
        [SerializeField] private GameManager _gameManager;
        [SerializeField] private AccessibilitySettings _accessibilitySettings;

        [Header("Weapons (grips: +Z along the fingers, +Y towards the thumb)")]
        [Tooltip("On the right hand. The stapler is inside it.")]
        [SerializeField] private Transform _pistolGrip;
        [Tooltip("On the left hand. The ruler is moved into it for a swing.")]
        [SerializeField] private Transform _rulerGrip;
        [Tooltip("On the torso. The ruler rests here.")]
        [SerializeField] private Transform _rulerBack;
        [SerializeField] private Transform _ruler;

        [Header("Paper Cadence")]
        [SerializeField, Range(4f, 60f)] private float _posesPerSecond = 16f;

        [Header("Shooting")]
        [SerializeField, Min(0.01f)] private float _aimHoldSeconds = 0.5f;
        [SerializeField, Min(0.01f)] private float _aimLowerSeconds = 0.2f;
        [SerializeField, Min(0.01f)] private float _recoilSeconds = 0.14f;
        [SerializeField, Range(0f, 90f)] private float _recoilLiftDegrees = 18f;
        [Tooltip("How far a shot pushes the stapler and the whole body back.")]
        [SerializeField, Min(0f)] private float _recoilKickBack = 0.06f;
        [SerializeField] private PistolAimPose _aimPose = new PistolAimPose();
        [Tooltip("Place of the left hand on the stapler, seen from its grip.")]
        [SerializeField] private Vector3 _supportOffset = new Vector3(-0.045f, -0.05f, 0.05f);
        [Tooltip("The left hand lets go when the stapler points farther to the right of the chest than this.")]
        [SerializeField, Range(0f, 180f)] private float _maxSupportAngle = 55f;
        [SerializeField, Min(0.01f)] private float _supportSeconds = 0.12f;

        [Header("Ruler Slash")]
        [SerializeField, Min(0.01f)] private float _slashSeconds = 0.26f;
        [Tooltip("Time the ruler stays out. A slash within this time swings back the other way.")]
        [SerializeField, Min(0.01f)] private float _rulerHoldSeconds = 0.24f;
        [Tooltip("Time to put the ruler on the back.")]
        [SerializeField, Min(0.01f)] private float _sheatheSeconds = 0.16f;
        [SerializeField, Min(0.01f)] private float _armLowerSeconds = 0.14f;
        [SerializeField] private RulerSwingPose _swingPose = new RulerSwingPose();
        [Tooltip("How far the torso turns with the swing, to each side.")]
        [SerializeField, Range(0f, 60f)] private float _swingTwistDegrees = 32f;

        [Header("Getting Hit")]
        [SerializeField, Min(0.01f)] private float _hitSeconds = 0.22f;
        [SerializeField] private Vector3 _hitScale = new Vector3(1.14f, 0.84f, 1.14f);

        // Elbows hang down and a little outwards, seen from the direction of the weapon.
        private static readonly Vector3 RightElbowSide = new Vector3(0.5f, -1f, -0.2f);
        private static readonly Vector3 LeftElbowSide = new Vector3(-0.6f, -1f, -0.1f);
        private static readonly Vector3 SheatheElbowSide = new Vector3(-1f, 0.6f, 0.4f);
        private static readonly Quaternion SupportTurn = Quaternion.Euler(0f, 35f, 0f);
        private const int ReachSteps = 4;

        private readonly SteppedAnimationClock _clock = new SteppedAnimationClock();
        private KimiAnimatorView _animatorView;
        private CombatPoseModel _model;
        private RulerSwingModel _swing;
        private ProceduralArm _rightArm;
        private ProceduralArm _leftArm;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _properties;
        private Vector3 _baseLocalPosition;
        private IDisposable _damageSubscription;
        private bool _wasSlashing;
        private bool _wasHit;
        private bool _showsNow;
        private HeldPose _held;

        private void Awake()
        {
            if (_playerController == null || _playerHealth == null || _staplePistol == null || _rulerSlash == null
                || _gameManager == null || _pistolGrip == null || _rulerGrip == null || _rulerBack == null || _ruler == null)
            {
                Debug.LogError("KimiCombatView is missing references.", this);
                enabled = false;
                return;
            }

            var animator = GetComponent<Animator>();
            _animatorView = GetComponent<KimiAnimatorView>();
            _rightArm = CreateArm(
                animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, _pistolGrip);
            _leftArm = CreateArm(
                animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, _rulerGrip);
            _model = new CombatPoseModel(_aimHoldSeconds, _aimLowerSeconds, _recoilSeconds, _hitSeconds);
            _swing = new RulerSwingModel(_slashSeconds, _rulerHoldSeconds, _sheatheSeconds, _armLowerSeconds);
            _renderers = GetComponentsInChildren<Renderer>(true);
            _properties = new MaterialPropertyBlock();
            _baseLocalPosition = transform.localPosition;
        }

        private void OnEnable()
        {
            if (_model == null)
            {
                return;
            }

            _model.Reset();
            _swing.Reset();
            _held = default;
            _staplePistol.OnFired += HandleFired;
            SubscribeToDamage();
        }

        private void Start()
        {
            // The event bus may not exist yet when this object is enabled together with the scene.
            SubscribeToDamage();
        }

        private void OnDisable()
        {
            if (_model != null)
            {
                _staplePistol.OnFired -= HandleFired;
                _animatorView.FacesAim = false;
                _animatorView.SwingTwist = 0f;
                PutRulerIn(_rulerBack);
            }

            _damageSubscription?.Dispose();
            _damageSubscription = null;
        }

        private void SubscribeToDamage()
        {
            if (_damageSubscription == null && _gameManager.EventBus != null)
            {
                _damageSubscription = _gameManager.EventBus.Subscribe<PlayerDamagedEvent>(HandleDamaged);
            }
        }

        private void HandleDamaged(PlayerDamagedEvent evt)
        {
            _model.TakeHit();
            // Show the impact at once: hitstop freezes time right after this, which would delay the next pose.
            _held.Hit = 1f;
            ShowPaperState();
        }

        private void HandleFired()
        {
            _model.Shoot();
            _showsNow = true;
        }

        /// <summary>Swings the ruler once. Visual only; also used to show that Kimi has just got it.</summary>
        public void SwingRuler()
        {
            _swing.Swing();
            _showsNow = true;
        }

        /// <summary>Picks the next pose before the body is posed, because the torso helps to aim and to swing.</summary>
        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            DetectSlash();
            _model.Tick(dt);
            _swing.Tick(dt);
            float step = _clock.Tick(dt, _posesPerSecond, _showsNow);
            _showsNow = false;
            if (step > 0f)
            {
                HoldCurrentPose(step);
            }
        }

        private void LateUpdate()
        {
            transform.localPosition = _baseLocalPosition;
            transform.position -= _held.Aim * (_held.Recoil * _recoilKickBack);
            ApplyHit();
            PoseArms();
        }

        private void DetectSlash()
        {
            if (_rulerSlash.IsSlashing && !_wasSlashing)
            {
                SwingRuler();
            }

            _wasSlashing = _rulerSlash.IsSlashing;
        }

        private void HoldCurrentPose(float step)
        {
            // Rolling tucks the arms in; climbing and page turns pose the whole body.
            float free = _playerController.enabled && !_playerController.IsDodging ? 1f : 0f;
            _held.Aim = _playerController.AimDirection;
            _held.AimWeight = _model.AimWeight * free;
            _held.Recoil = _model.Recoil * free;
            _held.SwingWeight = _swing.ArmWeight * free;
            _held.SwingPosition = _swing.Position;
            _held.IsRulerDrawn = _swing.IsDrawn && free > 0f;
            _held.Hit = _model.Hit;

            bool supports = _held.AimWeight > 0f && _held.SwingWeight <= 0f && CanLeftHandReachStapler();
            _held.SupportWeight = Mathf.Min(
                _held.AimWeight, Mathf.MoveTowards(_held.SupportWeight, supports ? 1f : 0f, step / _supportSeconds));

            _animatorView.FacesAim = _held.AimWeight > 0f || _held.IsRulerDrawn;
            _animatorView.SwingTwist = _held.IsRulerDrawn
                ? Mathf.Lerp(-_swingTwistDegrees, _swingTwistDegrees, _held.SwingPosition)
                : 0f;
            PutRulerIn(_held.IsRulerDrawn ? _rulerGrip : _rulerBack);
            ShowPaperState();
        }

        private bool CanLeftHandReachStapler()
        {
            float aimYaw = Mathf.Atan2(_held.Aim.x, _held.Aim.z) * Mathf.Rad2Deg;
            return Mathf.DeltaAngle(_animatorView.TorsoYaw, aimYaw) < _maxSupportAngle;
        }

        private void PutRulerIn(Transform place)
        {
            if (_ruler.parent != place)
            {
                _ruler.SetParent(place, false);
            }
        }

        /// <summary>The Animator may leave the bones alone while it holds a pose, so apply the gesture every frame.</summary>
        private void PoseArms()
        {
            _rightArm.RestorePose();
            _leftArm.RestorePose();

            Quaternion toRoot = Quaternion.Inverse(transform.rotation);
            Vector3 aim = toRoot * _held.Aim;
            var torso = new TorsoFrame(
                _leftArm.Shoulder,
                _rightArm.Shoulder,
                toRoot * (Quaternion.Euler(0f, _animatorView.TorsoYaw, 0f) * Vector3.forward),
                toRoot * Vector3.up);
            PoseStapler(torso, aim);
            PoseRuler(torso, aim);

            _rightArm.Commit();
            _leftArm.Commit();
        }

        private void PoseStapler(TorsoFrame torso, Vector3 aim)
        {
            if (_held.AimWeight <= 0f)
            {
                return;
            }

            WeaponPose pose = _aimPose.Evaluate(torso, aim);
            Quaternion rotation = pose.Rotation * Quaternion.Euler(-_held.Recoil * _recoilLiftDegrees, 0f, 0f);
            Vector3 position = pose.Position - aim * (_held.Recoil * _recoilKickBack);
            position = Vector3.Lerp(position, FindPlaceForBothHands(position, rotation), _held.SupportWeight);
            _rightArm.Reach(position, rotation, pose.Rotation * RightElbowSide, _held.AimWeight);
            _leftArm.Reach(
                _rightArm.Grip + rotation * _supportOffset, rotation * SupportTurn, pose.Rotation * LeftElbowSide, _held.SupportWeight);
        }

        /// <summary>The shoulders sway a lot in a run, so shift the stapler to where both hands reach it.</summary>
        private Vector3 FindPlaceForBothHands(Vector3 position, Quaternion rotation)
        {
            Vector3 support = rotation * _supportOffset;
            for (int i = 0; i < ReachSteps; i++)
            {
                position = _leftArm.ClampToReach(position + support, rotation * SupportTurn) - support;
                position = _rightArm.ClampToReach(position, rotation);
            }

            return position;
        }

        private void PoseRuler(TorsoFrame torso, Vector3 aim)
        {
            if (_held.SwingWeight <= 0f)
            {
                return;
            }

            if (_held.IsRulerDrawn)
            {
                WeaponPose pose = _swingPose.Evaluate(torso, aim, _held.SwingPosition);
                _leftArm.Reach(pose.Position, pose.Rotation, Quaternion.LookRotation(aim, torso.Up) * LeftElbowSide, _held.SwingWeight);
                return;
            }

            _leftArm.Reach(
                transform.InverseTransformPoint(_rulerBack.position),
                Quaternion.Inverse(transform.rotation) * _rulerBack.rotation,
                Quaternion.LookRotation(torso.Forward, torso.Up) * SheatheElbowSide,
                _held.SwingWeight);
        }

        private void ApplyHit()
        {
            bool isHit = _held.Hit > 0f;
            if (isHit || _wasHit)
            {
                transform.localScale = Vector3.Lerp(Vector3.one, _hitScale, _held.Hit);
            }

            _wasHit = isHit;
        }

        private void ShowPaperState()
        {
            bool disableFlash = _accessibilitySettings != null && _accessibilitySettings.DisableWhiteFlash;
            _properties.SetFloat(FadeAmountId, PaperFlipAndSquashVisual.GetFadeAmount(_playerHealth.CurrentStage));
            _properties.SetFloat(HitFlashAmountId, _held.Hit);
            _properties.SetFloat(DisableFlashId, disableFlash ? 1f : 0f);
            foreach (Renderer target in _renderers)
            {
                target.SetPropertyBlock(_properties);
            }
        }

        private ProceduralArm CreateArm(
            Animator animator, HumanBodyBones upper, HumanBodyBones fore, HumanBodyBones hand, Transform grip)
        {
            return new ProceduralArm(
                transform, animator.GetBoneTransform(upper), animator.GetBoneTransform(fore), animator.GetBoneTransform(hand), grip);
        }

        private struct HeldPose
        {
            public Vector3 Aim;
            public float AimWeight;
            public float SupportWeight;
            public float Recoil;
            public float SwingWeight;
            public float SwingPosition;
            public bool IsRulerDrawn;
            public float Hit;
        }
    }
}
