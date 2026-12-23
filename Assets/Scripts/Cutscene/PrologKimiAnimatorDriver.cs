using UnityEngine;

namespace LostInFolds.Cutscene
{
    /// <summary>
    /// Drives Kimi's Humanoid Animator, dual-hand IK (RightHand lever grip + LeftHand console brace),
    /// crouch state, and renderer visibility during the Hybrid Multi-POV prologue cutscene.
    /// Must reside on the same GameObject as the Animator so Unity invokes OnAnimatorIK.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class PrologKimiAnimatorDriver : MonoBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int PlayDirectionId = Animator.StringToHash("PlayDirection");
        private static readonly int IsPullingId = Animator.StringToHash("IsPulling");
        private static readonly int IsCrouchingId = Animator.StringToHash("IsCrouching");
        private static readonly int ImpactHitId = Animator.StringToHash("ImpactHit");

        [SerializeField] private Transform rightHandTarget;
        [SerializeField] private Transform leftHandTarget;
        [SerializeField] private Transform lookAtTarget;
        [SerializeField] private Vector3 localRightElbowHint = new Vector3(0.30f, 1.12f, 0.14f);
        [SerializeField] private Vector3 localLeftElbowHint = new Vector3(-0.32f, 1.06f, 0.10f);
        [SerializeField] private float wristPullBackOffset = 0.032f;

        private Animator _animator;
        private Renderer[] _cachedRenderers;
        private bool _renderersVisible = true;
        private float _rightHandIkWeight;
        private float _leftHandIkWeight;
        private float _lookAtWeight;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _cachedRenderers = GetComponentsInChildren<Renderer>(true);
            if (_animator != null)
            {
                _animator.SetFloat(PlayDirectionId, 1f);
            }
        }

        public void SetTargets(Transform rightTarget, Transform leftTarget, Transform gazeTarget)
        {
            rightHandTarget = rightTarget;
            leftHandTarget = leftTarget;
            lookAtTarget = gazeTarget;
        }

        public void SetRenderersVisible(bool visible)
        {
            if (_renderersVisible == visible)
            {
                return;
            }

            _renderersVisible = visible;
            if (_cachedRenderers == null)
            {
                _cachedRenderers = GetComponentsInChildren<Renderer>(true);
            }

            for (int i = 0; i < _cachedRenderers.Length; i++)
            {
                if (_cachedRenderers[i] != null)
                {
                    _cachedRenderers[i].enabled = visible;
                }
            }
        }

        public void SetLocomotionSpeed(float speedNormalized)
        {
            if (_animator == null)
            {
                return;
            }

            _animator.SetFloat(PlayDirectionId, 1f);
            _animator.SetFloat(SpeedId, Mathf.Clamp01(speedNormalized));
        }

        public void SetHandIkWeight(float rightWeight, float leftWeight, float lookWeight)
        {
            _rightHandIkWeight = Mathf.Clamp01(rightWeight);
            _leftHandIkWeight = Mathf.Clamp01(leftWeight);
            _lookAtWeight = Mathf.Clamp01(lookWeight);
        }

        public void SetPulling(bool pulling)
        {
            if (_animator != null)
            {
                _animator.SetBool(IsPullingId, pulling);
            }
        }

        public void SetCrouching(bool crouching)
        {
            if (_animator != null)
            {
                _animator.SetBool(IsCrouchingId, crouching);
            }
        }

        public void TriggerImpactHit()
        {
            if (_animator != null)
            {
                _animator.SetBool(IsPullingId, false);
                _animator.SetTrigger(ImpactHitId);
            }
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (_animator == null || layerIndex != 0)
            {
                return;
            }

            if (rightHandTarget != null && _rightHandIkWeight > 0.001f)
            {
                Vector3 toGrip = rightHandTarget.position - (transform.position + Vector3.up * 1.15f);
                Vector3 flatDir = new Vector3(toGrip.x, 0f, toGrip.z);
                Vector3 palmOffset = flatDir.sqrMagnitude > 0.0001f
                    ? flatDir.normalized * wristPullBackOffset
                    : transform.forward * wristPullBackOffset;

                Vector3 ikPos = rightHandTarget.position - palmOffset;
                Quaternion gripRot = Quaternion.LookRotation(
                    flatDir.sqrMagnitude > 0.0001f ? flatDir.normalized : transform.forward,
                    -transform.right + Vector3.up * 0.35f);

                _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, _rightHandIkWeight);
                _animator.SetIKRotationWeight(AvatarIKGoal.RightHand, _rightHandIkWeight * 0.85f);
                _animator.SetIKPosition(AvatarIKGoal.RightHand, ikPos);
                _animator.SetIKRotation(AvatarIKGoal.RightHand, gripRot);

                _animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, _rightHandIkWeight * 0.85f);
                _animator.SetIKHintPosition(AvatarIKHint.RightElbow, transform.TransformPoint(localRightElbowHint));
            }
            else
            {
                _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
                _animator.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
                _animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0f);
            }

            if (leftHandTarget != null && _leftHandIkWeight > 0.001f)
            {
                Quaternion braceRot = Quaternion.LookRotation(transform.forward + Vector3.down * 0.45f, Vector3.up);
                _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, _leftHandIkWeight);
                _animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, _leftHandIkWeight * 0.65f);
                _animator.SetIKPosition(AvatarIKGoal.LeftHand, leftHandTarget.position);
                _animator.SetIKRotation(AvatarIKGoal.LeftHand, braceRot);

                _animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, _leftHandIkWeight * 0.8f);
                _animator.SetIKHintPosition(AvatarIKHint.LeftElbow, transform.TransformPoint(localLeftElbowHint));
            }
            else
            {
                _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
                _animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
                _animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0f);
            }

            if (lookAtTarget != null && _lookAtWeight > 0.001f)
            {
                _animator.SetLookAtWeight(_lookAtWeight, 0.55f, 0.85f, 0f, 0.45f);
                _animator.SetLookAtPosition(lookAtTarget.position);
            }
            else
            {
                _animator.SetLookAtWeight(0f);
            }
        }
    }
}
