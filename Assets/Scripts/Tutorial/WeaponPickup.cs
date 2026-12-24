using System;
using UnityEngine;

namespace LostInFolds.Tutorial
{
    /// <summary>
    /// A weapon stuck in the paper, like the sword in the stone. Every pull lifts it a little;
    /// the last one frees it and it jumps into Kimi's hand.
    /// </summary>
    public sealed class WeaponPickup : MonoBehaviour
    {
        [Tooltip("The part that is pulled out.")]
        [SerializeField] private Transform weapon;
        [Tooltip("How far the weapon comes out before the last pull, along its own up axis.")]
        [SerializeField, Min(0f)] private float pullHeight = 0.45f;
        [Tooltip("The end that is stuck, seen from the weapon's grip. It stays in place while the weapon wobbles.")]
        [SerializeField] private Vector3 stuckPoint;

        [Header("Feel")]
        [SerializeField, Min(0.05f)] private float shakeSeconds = 0.25f;
        [SerializeField, Range(0f, 45f)] private float shakeDegrees = 9f;
        [SerializeField, Min(0f)] private float shakesPerSecond = 9f;
        [SerializeField, Min(0.05f)] private float flySeconds = 0.45f;
        [SerializeField, Min(0f)] private float flyHeight = 1.4f;
        [SerializeField] private float flySpins = 2f;

        private Vector3 _restPosition;
        private Vector3 _pulledPosition;
        private Quaternion _restRotation;
        private Vector3 _flyFrom;
        private Transform _hand;
        private float _shakeLeft;
        private float _flown;

        /// <summary>The weapon has arrived in the hand.</summary>
        public event Action Taken;

        public Transform Weapon => weapon;
        public bool IsFlying => _hand != null;

        private void Awake()
        {
            _restPosition = _pulledPosition = weapon.localPosition;
            _restRotation = weapon.localRotation;
        }

        /// <summary>One pull. <paramref name="progress"/> is how loose the weapon is now, 0..1.</summary>
        public void Pull(float progress)
        {
            _shakeLeft = shakeSeconds;
            _pulledPosition = _restPosition + _restRotation * Vector3.up * (pullHeight * Mathf.Clamp01(progress));
            weapon.localPosition = _pulledPosition;
        }

        public void FlyTo(Transform hand)
        {
            _hand = hand;
            _flyFrom = weapon.position;
            _flown = 0f;
        }

        private void Update()
        {
            if (IsFlying)
            {
                Fly();
                return;
            }

            if (_shakeLeft <= 0f) return;
            _shakeLeft = Mathf.Max(0f, _shakeLeft - Time.deltaTime);
            float angle = Mathf.Sin(_shakeLeft * shakesPerSecond * Mathf.PI * 2f) * shakeDegrees * _shakeLeft / shakeSeconds;
            Quaternion wobble = Quaternion.Euler(angle, 0f, angle * 0.5f);
            weapon.localRotation = _restRotation * wobble;
            weapon.localPosition = _pulledPosition + _restRotation * (stuckPoint - wobble * stuckPoint);
        }

        private void Fly()
        {
            _flown += Time.deltaTime;
            float t = Mathf.Clamp01(_flown / flySeconds);
            weapon.position = Vector3.Lerp(_flyFrom, _hand.position, t * t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * flyHeight);
            weapon.localRotation = _restRotation * Quaternion.Euler(360f * flySpins * t, 0f, 0f);
            if (t < 1f) return;

            _hand = null;
            weapon.gameObject.SetActive(false);
            Taken?.Invoke();
        }
    }
}
