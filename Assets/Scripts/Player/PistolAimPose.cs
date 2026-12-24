using System;
using UnityEngine;

namespace LostInFolds.Player
{
    /// <summary>
    /// Holds the stapler level towards the aim: in front of the chest, out to the right side, or across the chest
    /// when the target is on the left.
    /// </summary>
    [Serializable]
    public sealed class PistolAimPose
    {
        [Tooltip("Height of the grip above the feet. The barrel should line up with the Muzzle Point.")]
        [SerializeField] private float _height = 1.15f;
        [Tooltip("Distance from the shoulders to the grip.")]
        [SerializeField, Min(0f)] private float _reach = 0.34f;
        [Tooltip("The same distance when the stapler points across the chest to the left.")]
        [SerializeField, Min(0f)] private float _crossReach = 0.2f;
        [Tooltip("Room between the chest and a stapler that points across it.")]
        [SerializeField, Min(0f)] private float _crossRoom = 0.24f;

        /// <param name="aim">Level direction of the shot.</param>
        public WeaponPose Evaluate(TorsoFrame torso, Vector3 aim)
        {
            // 1 = the target is straight to the right of the chest, -1 = straight to the left.
            float side = Vector3.Dot(Vector3.Cross(torso.Forward, aim), torso.Up);
            float across = Mathf.Max(0f, -side);
            Vector3 position = Vector3.Lerp(torso.Centre, torso.RightShoulder, side)
                + torso.Forward * (_crossRoom * across)
                + aim * Mathf.Lerp(_reach, _crossReach, across);
            position += torso.Up * (_height - Vector3.Dot(position, torso.Up));
            return new WeaponPose(position, Quaternion.LookRotation(aim, torso.Up));
        }
    }
}
