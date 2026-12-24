using System;
using LostInFolds.Combat;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using UnityEngine;

namespace LostInFolds.Tutorial
{
    /// <summary>A paper dummy or seal to practise on: it wobbles when hit and folds away when it is worn out.</summary>
    [RequireComponent(typeof(PaperFoldAway))]
    public sealed class PracticeTarget : MonoBehaviour, IDamageable
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField, Min(1)] private int hitsToBreak = 2;

        [Header("Wobble")]
        [SerializeField, Min(0.05f)] private float wobbleSeconds = 0.35f;
        [SerializeField, Range(0f, 45f)] private float wobbleDegrees = 16f;
        [SerializeField, Min(0f)] private float wobblesPerSecond = 7f;

        private PaperFoldAway _fold;
        private Quaternion _rest;
        private float _wobbleLeft;
        private int _hits;

        public event Action<PracticeTarget> Broken;

        public bool IsAlive => _hits < hitsToBreak;

        private void Awake()
        {
            _fold = GetComponent<PaperFoldAway>();
            _rest = transform.localRotation;
        }

        public void TakeDamage(float amount, Vector3 hitPoint)
        {
            if (!IsAlive || amount <= 0f) return;
            _hits++;
            _wobbleLeft = wobbleSeconds;
            if (gameManager != null) gameManager.EventBus.Publish(new EnemyDamagedEvent(hitPoint, amount, !IsAlive));
            if (IsAlive) return;

            transform.localRotation = _rest;
            _fold.Fold();
            Broken?.Invoke(this);
        }

        private void Update()
        {
            if (!IsAlive || _wobbleLeft <= 0f) return;
            _wobbleLeft = Mathf.Max(0f, _wobbleLeft - Time.deltaTime);
            float swing = Mathf.Sin(_wobbleLeft * wobblesPerSecond * Mathf.PI * 2f) * wobbleDegrees * _wobbleLeft / wobbleSeconds;
            transform.localRotation = _rest * Quaternion.Euler(swing, 0f, 0f);
        }
    }
}
