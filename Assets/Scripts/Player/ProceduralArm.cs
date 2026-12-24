using UnityEngine;

namespace LostInFolds.Player
{
    /// <summary>
    /// Two-bone arm that brings the thing in its hand to a place, with the elbow bent towards a given side.
    /// Everything is measured in the space of the character's root, so folding or squashing the whole character
    /// does not disturb the pose.
    /// </summary>
    public sealed class ProceduralArm
    {
        /// <summary>A fully stretched arm looks like a stick, so the elbow always keeps a little bend.</summary>
        private const float MaxStretch = 0.985f;

        private readonly Transform _root;
        private readonly Transform _grip;
        private readonly ProceduralBone _upper;
        private readonly ProceduralBone _fore;
        private readonly ProceduralBone _hand;

        /// <param name="grip">Child of the hand: +Z along the fingers, +Y towards the thumb.</param>
        public ProceduralArm(Transform root, Transform upper, Transform fore, Transform hand, Transform grip)
        {
            _root = root;
            _grip = grip;
            _upper = new ProceduralBone(upper);
            _fore = new ProceduralBone(fore);
            _hand = new ProceduralBone(hand);
        }

        public Vector3 Shoulder => ToRoot(_upper.Bone);
        public Vector3 Grip => ToRoot(_grip);

        /// <summary>Back to the animated pose. Call before <see cref="Reach"/>, every frame.</summary>
        public void RestorePose()
        {
            _upper.RestorePose();
            _fore.RestorePose();
            _hand.RestorePose();
        }

        public void Commit()
        {
            _upper.Commit();
            _fore.Commit();
            _hand.Commit();
        }

        /// <summary>The nearest place that the arm can bring the grip to, when the hand is turned like this.</summary>
        public Vector3 ClampToReach(Vector3 position, Quaternion rotation)
        {
            Vector3 shoulder = ToRoot(_upper.Bone);
            Vector3 elbow = ToRoot(_fore.Bone);
            Vector3 wrist = ToRoot(_hand.Bone);
            float length = ((elbow - shoulder).magnitude + (wrist - elbow).magnitude) * MaxStretch;
            Vector3 fromWrist = rotation * Quaternion.Inverse(_grip.localRotation) * _grip.localPosition;
            return shoulder + Vector3.ClampMagnitude(position - fromWrist - shoulder, length) + fromWrist;
        }

        /// <summary>Moves the grip to a place and turns it. Weight 0 leaves the current pose untouched.</summary>
        /// <param name="elbowSide">Direction the elbow points to.</param>
        public void Reach(Vector3 position, Quaternion rotation, Vector3 elbowSide, float weight)
        {
            if (weight <= 0f)
            {
                return;
            }

            Quaternion fromWorld = Quaternion.Inverse(_root.rotation);
            Vector3 shoulder = ToRoot(_upper.Bone);
            Vector3 elbow = ToRoot(_fore.Bone);
            Vector3 wrist = ToRoot(_hand.Bone);

            Quaternion handRotation = rotation * Quaternion.Inverse(_grip.localRotation);
            Vector3 target = Vector3.Lerp(wrist, position - handRotation * _grip.localPosition, weight);
            handRotation = Quaternion.Slerp(fromWorld * _hand.Bone.rotation, handRotation, weight);

            Vector3 upperArm = elbow - shoulder;
            Vector3 foreArm = wrist - elbow;
            float upper = upperArm.magnitude;
            float lower = foreArm.magnitude;
            Vector3 toTarget = target - shoulder;
            float reach = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(upper - lower) + 0.01f, (upper + lower) * MaxStretch);
            Vector3 direction = toTarget.normalized;

            Vector3 animatedBend = Vector3.ProjectOnPlane(upperArm, (wrist - shoulder).normalized).normalized;
            Vector3 bend = Vector3.ProjectOnPlane(Vector3.Lerp(animatedBend, elbowSide.normalized, weight), direction).normalized;
            float cos = Mathf.Clamp((upper * upper + reach * reach - lower * lower) / (2f * upper * reach), -1f, 1f);
            Vector3 newElbow = shoulder + (direction * cos + bend * Mathf.Sqrt(1f - cos * cos)) * upper;
            Vector3 newWrist = shoulder + direction * reach;

            Quaternion turnUpper = Quaternion.FromToRotation(upperArm, newElbow - shoulder);
            Quaternion turnFore = Quaternion.FromToRotation(turnUpper * foreArm, newWrist - newElbow) * turnUpper;
            Quaternion foreRotation = turnFore * fromWorld * _fore.Bone.rotation;
            _upper.Bone.rotation = _root.rotation * turnUpper * fromWorld * _upper.Bone.rotation;
            _fore.Bone.rotation = _root.rotation * foreRotation;
            _hand.Bone.rotation = _root.rotation * handRotation;
        }

        private Vector3 ToRoot(Transform bone)
        {
            return _root.InverseTransformPoint(bone.position);
        }
    }
}
