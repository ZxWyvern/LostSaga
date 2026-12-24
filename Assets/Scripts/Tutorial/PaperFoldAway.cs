using UnityEngine;

namespace LostInFolds.Tutorial
{
    /// <summary>Folds an object flat onto the ground and then hides it. Its pivot must be at the bottom.</summary>
    public sealed class PaperFoldAway : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float seconds = 0.4f;
        [Tooltip("Fold this far around the local X axis.")]
        [SerializeField, Range(-90f, 90f)] private float foldDegrees = 85f;
        [Tooltip("Poses per second, matching the choppy paper animation. 0 is smooth.")]
        [SerializeField, Min(0f)] private float posesPerSecond = 15f;

        private Quaternion _standing;
        private float _elapsed;

        public bool IsFolding { get; private set; }

        public void Fold()
        {
            if (IsFolding || !gameObject.activeInHierarchy) return;
            IsFolding = true;
            _elapsed = 0f;
            _standing = transform.localRotation;
            // It must not block the way while it falls.
            foreach (Collider part in GetComponentsInChildren<Collider>()) part.enabled = false;
        }

        private void Update()
        {
            if (!IsFolding) return;
            _elapsed += Time.deltaTime;
            float shown = posesPerSecond > 0f ? Mathf.Floor(_elapsed * posesPerSecond) / posesPerSecond : _elapsed;
            float progress = Mathf.Clamp01(shown / seconds);
            transform.localRotation = _standing * Quaternion.Euler(foldDegrees * progress * progress, 0f, 0f);
            // Hidden instead of destroyed: the book page keeps references to its parts.
            if (_elapsed >= seconds) gameObject.SetActive(false);
        }
    }
}
