using System;
using LostInFolds.Combat;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using UnityEngine;

namespace LostInFolds.Player
{
    /// <summary>
    /// Shows combat on Kimi: the right arm points the stapler while shooting, the left arm sweeps the ruler,
    /// hits squash the cut-out and flash red, and lost health fades the paper.
    /// Runs after <see cref="KimiAnimatorView"/> and only touches the arms, so both can pose the same body.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Animator))]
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
        [SerializeField] private Transform _muzzlePoint;
        [SerializeField] private GameManager _gameManager;
        [SerializeField] private AccessibilitySettings _accessibilitySettings;

        [Header("Paper Cadence")]
        [SerializeField, Range(4f, 60f)] private float _posesPerSecond = 16f;

        [Header("Shooting")]
        [SerializeField, Min(0.01f)] private float _aimHoldSeconds = 0.5f;
        [SerializeField, Min(0.01f)] private float _aimLowerSeconds = 0.2f;
        [SerializeField, Min(0.01f)] private float _recoilSeconds = 0.14f;
        [SerializeField, Range(0f, 90f)] private float _recoilLiftDegrees = 28f;
        [SerializeField, Min(0f)] private float _recoilKickBack = 0.06f;

        [Header("Ruler Slash")]
        [SerializeField, Min(0.01f)] private float _slashSeconds = 0.26f;
        [Tooltip("Arm angle around the aim direction at the start and end of the sweep. Negative is left.")]
        [SerializeField] private Vector2 _slashSweepDegrees = new Vector2(-100f, 65f);

        [Header("Getting Hit")]
        [SerializeField, Min(0.01f)] private float _hitSeconds = 0.22f;
        [SerializeField] private Vector3 _hitScale = new Vector3(1.14f, 0.84f, 1.14f);

        private readonly SteppedAnimationClock _clock = new SteppedAnimationClock();
        private CombatPoseModel _model;
        private ProceduralBone[] _rightArm;
        private ProceduralBone[] _leftArm;
        private Transform _rightHand;
        private Transform _leftHand;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _properties;
        private Vector3 _baseLocalPosition;
        private IDisposable _damageSubscription;
        private bool _wasSlashing;
        private bool _wasHit;
        private HeldPose _held;

        private void Awake()
        {
            var animator = GetComponent<Animator>();
            _rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            _leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            if (_playerController == null || _playerHealth == null || _staplePistol == null || _rulerSlash == null
                || _muzzlePoint == null || _gameManager == null || _rightHand == null || _leftHand == null)
            {
                Debug.LogError("KimiCombatView is missing references.", this);
                enabled = false;
                return;
            }

            _rightArm = CreateArm(animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm);
            _leftArm = CreateArm(animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm);
            _model = new CombatPoseModel(_aimHoldSeconds, _aimLowerSeconds, _recoilSeconds, _slashSeconds, _hitSeconds);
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
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                DetectSlash();
                _model.Tick(dt);
                if (_clock.Tick(dt, _posesPerSecond) > 0f)
                {
                    HoldCurrentPose();
                }
            }

            // The Animator may leave the bones alone while it holds a pose, so apply the gesture every frame.
            Vector3 toMuzzle = _muzzlePoint.position + _held.Aim * 0.3f - _rightArm[0].Bone.position;
            Vector3 side = Vector3.Cross(Vector3.up, _held.Aim);
            Vector3 aimed = Quaternion.AngleAxis(-_held.Recoil * _recoilLiftDegrees, side) * toMuzzle;
            PoseArm(_rightArm, _rightHand, aimed, _held.AimWeight);
            PoseArm(_leftArm, _leftHand, Quaternion.AngleAxis(_held.SlashYaw, Vector3.up) * _held.Aim + Vector3.down * 0.25f, _held.SlashWeight);

            transform.localPosition = _baseLocalPosition;
            transform.position -= _held.Aim * (_held.Recoil * _recoilKickBack);
            ApplyHit();
        }

        private void DetectSlash()
        {
            if (_rulerSlash.IsSlashing && !_wasSlashing)
            {
                _model.Slash();
            }

            _wasSlashing = _rulerSlash.IsSlashing;
        }

        private void HoldCurrentPose()
        {
            // Rolling tucks the arms in.
            float free = _playerController.IsDodging ? 0f : 1f;
            _held.Aim = _playerController.AimDirection;
            _held.AimWeight = _model.AimWeight * free;
            _held.Recoil = _model.Recoil * free;
            _held.SlashWeight = _model.IsSlashing ? free : 0f;
            _held.SlashYaw = Mathf.Lerp(_slashSweepDegrees.x, _slashSweepDegrees.y, _model.SlashProgress);
            _held.Hit = _model.Hit;
            ShowPaperState();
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

        private static ProceduralBone[] CreateArm(Animator animator, HumanBodyBones upper, HumanBodyBones lower)
        {
            return new[]
            {
                new ProceduralBone(animator.GetBoneTransform(upper)), new ProceduralBone(animator.GetBoneTransform(lower))
            };
        }

        /// <summary>Straightens the arm towards a direction. Weight 0 leaves the animated pose untouched.</summary>
        private static void PoseArm(ProceduralBone[] arm, Transform hand, Vector3 direction, float weight)
        {
            arm[0].RestorePose();
            arm[1].RestorePose();
            if (weight > 0f)
            {
                PointBone(arm[0].Bone, arm[1].Bone.position, direction, weight);
                PointBone(arm[1].Bone, hand.position, direction, weight);
            }

            arm[0].Commit();
            arm[1].Commit();
        }

        private static void PointBone(Transform bone, Vector3 end, Vector3 direction, float weight)
        {
            Quaternion turn = Quaternion.FromToRotation(end - bone.position, direction);
            bone.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * bone.rotation;
        }

        private struct HeldPose
        {
            public Vector3 Aim;
            public float AimWeight;
            public float Recoil;
            public float SlashWeight;
            public float SlashYaw;
            public float Hit;
        }
    }
}
