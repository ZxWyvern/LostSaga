using System;
using UnityEngine;

namespace LostInFolds.Player
{
    /// <summary>
    /// The way of the ruler in one swing, seen from the aim: from behind the left shoulder, down across the target,
    /// to the right hip. The flat side goes first, like a bat, so the ruler stays readable from the camera.
    /// </summary>
    [Serializable]
    public sealed class RulerSwingPose
    {
        [Tooltip("Angle of the hand around the shoulders at the start and end. Negative = left of the aim.")]
        [SerializeField] private Vector2 _handYaw = new Vector2(-125f, 50f);
        [Tooltip("Angle of the blade at the start and end. It trails behind the hand and then overtakes it.")]
        [SerializeField] private Vector2 _bladeYaw = new Vector2(-170f, 95f);
        [Tooltip("How far the blade points up at the start and end.")]
        [SerializeField] private Vector2 _bladePitch = new Vector2(40f, -14f);
        [Tooltip("Height of the hand above the shoulders at the start and end.")]
        [SerializeField] private Vector2 _handHeight = new Vector2(0.12f, -0.28f);
        [Tooltip("Distance of the hand from the shoulders at the start and end.")]
        [SerializeField] private Vector2 _handReach = new Vector2(0.24f, 0.3f);
        [Tooltip("How much farther the hand reaches in the middle of the swing.")]
        [SerializeField, Min(0f)] private float _middleReach = 0.14f;

        /// <param name="aim">Level direction of the swing.</param>
        /// <param name="progress">0 = drawn back, 1 = end of the swing.</param>
        public WeaponPose Evaluate(TorsoFrame torso, Vector3 aim, float progress)
        {
            Vector3 hand = Turn(aim, _handYaw, progress, torso.Up);
            float reach = Mathf.Lerp(_handReach.x, _handReach.y, progress) + _middleReach * Mathf.Sin(progress * Mathf.PI);
            Vector3 position = Vector3.Lerp(torso.LeftShoulder, torso.Centre, progress)
                + hand * reach
                + torso.Up * Mathf.Lerp(_handHeight.x, _handHeight.y, progress);

            Vector3 level = Turn(aim, _bladeYaw, progress, torso.Up);
            Vector3 sweep = Vector3.Cross(torso.Up, level);
            Vector3 blade = Quaternion.AngleAxis(-Mathf.Lerp(_bladePitch.x, _bladePitch.y, progress), sweep) * level;
            return new WeaponPose(position, Quaternion.LookRotation(sweep, blade));
        }

        private static Vector3 Turn(Vector3 aim, Vector2 yaw, float progress, Vector3 up)
        {
            return Quaternion.AngleAxis(Mathf.Lerp(yaw.x, yaw.y, progress), up) * aim;
        }
    }
}
