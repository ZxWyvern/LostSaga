using UnityEngine;

namespace LostInFolds.Player
{
    /// <summary>Two-bone leg that can turn and lift its foot around the body while keeping the animated knee bend.</summary>
    public sealed class ProceduralLeg
    {
        private readonly ProceduralBone _thigh;
        private readonly ProceduralBone _shin;
        private readonly ProceduralBone _foot;

        public ProceduralLeg(Transform thigh, Transform shin, Transform foot)
        {
            _thigh = new ProceduralBone(thigh);
            _shin = new ProceduralBone(shin);
            _foot = new ProceduralBone(foot);
        }

        /// <param name="pivot">Ground point the foot orbits, normally the character root.</param>
        /// <param name="yawOffset">Degrees the foot is turned away from its animated place.</param>
        /// <param name="lift">Extra foot height in world units.</param>
        /// <param name="toeDrop">Degrees the toes hang down while lifted.</param>
        public void Apply(Vector3 pivot, Vector3 forward, float yawOffset, float lift, float toeDrop)
        {
            _thigh.RestorePose();
            _shin.RestorePose();
            _foot.RestorePose();

            if (Mathf.Abs(yawOffset) > 0.01f || lift > 0.0001f)
            {
                Solve(pivot, forward, yawOffset, lift, toeDrop);
            }

            _thigh.Commit();
            _shin.Commit();
            _foot.Commit();
        }

        private void Solve(Vector3 pivot, Vector3 forward, float yawOffset, float lift, float toeDrop)
        {
            Quaternion turn = Quaternion.AngleAxis(yawOffset, Vector3.up);
            Vector3 hip = _thigh.Bone.position;
            Vector3 knee = _shin.Bone.position;
            Vector3 ankle = _foot.Bone.position;
            Quaternion footRotation = Quaternion.AngleAxis(toeDrop, turn * Vector3.Cross(Vector3.up, forward))
                * turn * _foot.Bone.rotation;
            Vector3 target = pivot + turn * (ankle - pivot) + Vector3.up * lift;

            float upper = Vector3.Distance(hip, knee);
            float lower = Vector3.Distance(knee, ankle);
            Vector3 toTarget = target - hip;
            float reach = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(upper - lower) + 0.001f, (upper + lower) * 0.9999f);
            Vector3 direction = toTarget.normalized;

            // Bend the knee the way the animation does; the forward nudge keeps a straight leg from bending backwards.
            Vector3 animatedBend = Vector3.ProjectOnPlane(knee - hip, (ankle - hip).normalized);
            Vector3 bend = Vector3.ProjectOnPlane(turn * (animatedBend + forward * 0.01f), direction).normalized;
            float cos = Mathf.Clamp((upper * upper + reach * reach - lower * lower) / (2f * upper * reach), -1f, 1f);
            Vector3 newKnee = hip + (direction * cos + bend * Mathf.Sqrt(1f - cos * cos)) * upper;

            _thigh.Bone.rotation = Quaternion.FromToRotation(turn * (knee - hip), newKnee - hip) * turn * _thigh.Bone.rotation;
            Vector3 kneeNow = _shin.Bone.position;
            _shin.Bone.rotation = Quaternion.FromToRotation(_foot.Bone.position - kneeNow, hip + direction * reach - kneeNow)
                * _shin.Bone.rotation;
            _foot.Bone.rotation = footRotation;
        }
    }
}
