using UnityEngine;

namespace LostInFolds.Player
{
    /// <summary>
    /// Carries Kimi along a short scripted move (climb or hop) while the normal controls are off.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(CharacterController))]
    public sealed class PlayerTraversal : MonoBehaviour
    {
        [SerializeField] private KimiAnimatorView _animatorView;

        private PlayerController _player;
        private CharacterController _body;
        private TraversalKind _kind;
        private Vector3 _from;
        private Vector3 _to;
        private float _seconds;
        private float _elapsed;

        public bool IsActive { get; private set; }

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _body = GetComponent<CharacterController>();
        }

        private void OnDisable()
        {
            // Hidden by a page turn in the middle of a move: never leave the body switched off.
            if (IsActive)
            {
                IsActive = false;
                _body.enabled = true;
            }
        }

        public void Begin(TraversalKind kind, Vector3 from, Vector3 to, float seconds)
        {
            _kind = kind;
            _from = from;
            _to = to;
            _seconds = Mathf.Max(0.05f, seconds);
            _elapsed = 0f;
            IsActive = true;
            _player.enabled = false;
            _body.enabled = false;
            Apply(0f);
        }

        private void Update()
        {
            if (!IsActive || Time.deltaTime <= 0f)
            {
                return;
            }

            _elapsed += Time.deltaTime;
            Apply(_elapsed / _seconds);
            if (_elapsed < _seconds)
            {
                return;
            }

            IsActive = false;
            _animatorView.ClearAction();
            _body.enabled = true;
            _player.enabled = true;
        }

        private void Apply(float progress)
        {
            TraversalPath path = TraversalPath.Evaluate(_kind, progress);
            Vector3 position = Vector3.Lerp(_from, _to, path.Along);
            position.y = Mathf.Lerp(_from.y, _to.y, path.Rise) + path.ExtraHeight;
            transform.position = position;

            Vector3 direction = _to - _from;
            _animatorView.ShowAction(path.Action, path.ClipTime, Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg);
        }
    }
}
