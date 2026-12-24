using UnityEngine;

namespace LostInFolds.Cutscene
{
    /// <summary>
    /// Pure path of a short walk along a smooth curve. The speed is steady between a soft start and a soft stop,
    /// like the steps of a walk clip.
    /// </summary>
    public sealed class WalkRoute
    {
        private const int Samples = 64;
        /// <summary>How far the start and end directions shape the curve, as a share of the straight distance.</summary>
        private const float Curviness = 0.35f;

        private readonly Vector3 _start;
        private readonly Vector3 _startHandle;
        private readonly Vector3 _endHandle;
        private readonly Vector3 _end;
        private readonly float _easeSeconds;
        private readonly float[] _distances = new float[Samples + 1];

        /// <param name="easeSeconds">Length of the soft start, and of the soft stop.</param>
        public WalkRoute(
            Vector3 start, Vector3 startDirection, Vector3 end, Vector3 endDirection, float seconds, float easeSeconds)
        {
            float reach = Vector3.Distance(start, end) * Curviness;
            _start = start;
            _startHandle = start + startDirection.normalized * reach;
            _endHandle = end - endDirection.normalized * reach;
            _end = end;
            Seconds = seconds;
            _easeSeconds = Mathf.Clamp(easeSeconds, 0f, seconds * 0.5f);

            Vector3 previous = start;
            for (int i = 1; i <= Samples; i++)
            {
                Vector3 place = CurveAt(i / (float)Samples);
                _distances[i] = _distances[i - 1] + Vector3.Distance(previous, place);
                previous = place;
            }
        }

        public float Seconds { get; }

        public float Length => _distances[Samples];

        /// <summary>Metres per second between the soft start and the soft stop.</summary>
        public float Speed => Length / (Seconds - _easeSeconds);

        public Vector3 PositionAt(float time)
        {
            return CurveAt(ShareAt(time));
        }

        /// <summary>The way the walk goes at this moment. A walk backwards faces the other way.</summary>
        public Vector3 DirectionAt(float time)
        {
            float share = ShareAt(time);
            float rest = 1f - share;
            Vector3 slope = rest * rest * (_startHandle - _start)
                + 2f * rest * share * (_endHandle - _startHandle)
                + share * share * (_end - _endHandle);
            return slope.normalized;
        }

        public float SpeedAt(float time)
        {
            if (_easeSeconds <= 0f) return Speed;
            float untilEdge = Mathf.Min(time, Seconds - time);
            return Speed * Mathf.Clamp01(untilEdge / _easeSeconds);
        }

        private float DistanceAt(float time)
        {
            time = Mathf.Clamp(time, 0f, Seconds);
            float left = Seconds - time;
            if (time < _easeSeconds) return Speed * time * time / (2f * _easeSeconds);
            if (left < _easeSeconds) return Length - Speed * left * left / (2f * _easeSeconds);
            return Speed * (time - _easeSeconds * 0.5f);
        }

        /// <summary>Equal parts of the curve are not equally long, so distances are looked up in the measured table.</summary>
        private float ShareAt(float time)
        {
            float distance = DistanceAt(time);
            for (int i = 1; i <= Samples; i++)
            {
                if (distance > _distances[i]) continue;
                return (i - 1 + Mathf.InverseLerp(_distances[i - 1], _distances[i], distance)) / Samples;
            }

            return 1f;
        }

        private Vector3 CurveAt(float share)
        {
            float rest = 1f - share;
            return rest * rest * rest * _start
                + 3f * rest * rest * share * _startHandle
                + 3f * rest * share * share * _endHandle
                + share * share * share * _end;
        }
    }
}
