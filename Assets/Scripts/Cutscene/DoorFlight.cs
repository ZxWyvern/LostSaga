using UnityEngine;

namespace LostInFolds.Cutscene
{
    /// <summary>
    /// Pure path of a door that is knocked out of its frame: a tumbling arc, one small bounce, then flat on the ground.
    /// </summary>
    public readonly struct DoorFlight
    {
        /// <summary>Part of the flight that is the first arc; the rest is the bounce.</summary>
        public const float ImpactAt = 0.72f;
        private const float BounceHeightShare = 0.18f;
        private const float BounceDistanceShare = 0.15f;
        private const float BounceTiltDegrees = 14f;

        private readonly Pose _start;
        private readonly Pose _end;
        private readonly float _height;
        private readonly int _tumbles;
        private readonly Vector3 _tumbleAxis;

        public DoorFlight(Pose start, Pose end, float height, int tumbles)
        {
            _start = start;
            _end = end;
            _height = height;
            _tumbles = tumbles;
            Vector3 travel = end.position - start.position;
            travel.y = 0f;
            _tumbleAxis = travel.sqrMagnitude > 0.0001f ? Vector3.Cross(Vector3.up, travel.normalized) : Vector3.right;
        }

        /// <param name="t">0 = still in the frame, 1 = at rest.</param>
        public Pose Evaluate(float t)
        {
            t = Mathf.Clamp01(t);
            bool isBouncing = t > ImpactAt;
            float arc = isBouncing ? (t - ImpactAt) / (1f - ImpactAt) : t / ImpactAt;
            float hop = 4f * arc * (1f - arc) * _height;

            float along = isBouncing
                ? 1f - BounceDistanceShare * (1f - arc)
                : arc * (1f - BounceDistanceShare);
            Vector3 position = Vector3.Lerp(_start.position, _end.position, along);
            // Falling to the ground is part of the first arc, so the bounce already starts at the final height.
            position.y = isBouncing
                ? _end.position.y + hop * BounceHeightShare
                : Mathf.Lerp(_start.position.y, _end.position.y, arc * arc) + hop;

            Quaternion rotation = isBouncing
                ? Quaternion.AngleAxis(BounceTiltDegrees * Mathf.Sin(Mathf.PI * arc), _tumbleAxis) * _end.rotation
                : Quaternion.AngleAxis(360f * _tumbles * arc, _tumbleAxis)
                    * Quaternion.Slerp(_start.rotation, _end.rotation, arc);
            return new Pose(position, rotation);
        }
    }
}
