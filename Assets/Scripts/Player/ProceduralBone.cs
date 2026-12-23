using UnityEngine;

namespace LostInFolds.Player
{
    /// <summary>
    /// A bone that gets extra rotation on top of its animated pose. While the Animator holds a pose it may not
    /// rewrite the bone, so the clean pose is remembered to stop the extra rotation from piling up.
    /// </summary>
    public sealed class ProceduralBone
    {
        private Quaternion _pose;
        private Quaternion _written;

        public ProceduralBone(Transform bone)
        {
            Bone = bone;
            _pose = _written = bone.localRotation;
        }

        public Transform Bone { get; }

        public void RestorePose()
        {
            if (Bone.localRotation != _written)
            {
                _pose = Bone.localRotation;
            }

            Bone.localRotation = _pose;
        }

        public void Commit()
        {
            _written = Bone.localRotation;
        }
    }
}
