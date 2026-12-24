using UnityEngine;

namespace LostInFolds.Player
{
    /// <summary>Where a held weapon is and how it is turned, in the space of the character's root.</summary>
    public readonly struct WeaponPose
    {
        public WeaponPose(Vector3 position, Quaternion rotation)
        {
            Position = position;
            Rotation = rotation;
        }

        public Vector3 Position { get; }
        public Quaternion Rotation { get; }
    }

    /// <summary>The upper body that weapons are held against, in the space of the character's root.</summary>
    public readonly struct TorsoFrame
    {
        /// <param name="forward">Level direction the chest faces, without the sway of the walk.</param>
        /// <param name="up">World up. Differs from the root's own up while the body leans.</param>
        public TorsoFrame(Vector3 leftShoulder, Vector3 rightShoulder, Vector3 forward, Vector3 up)
        {
            LeftShoulder = leftShoulder;
            RightShoulder = rightShoulder;
            Forward = forward;
            Up = up;
        }

        public Vector3 LeftShoulder { get; }
        public Vector3 RightShoulder { get; }
        public Vector3 Forward { get; }
        public Vector3 Up { get; }
        public Vector3 Centre => (LeftShoulder + RightShoulder) * 0.5f;
    }
}
