namespace LostInFolds.Core
{
    /// <summary>
    /// Reusable, zero-allocation input buffer for responsive actions (dodge, Ruler Slash).
    /// </summary>
    public sealed class InputBuffer
    {
        private float _bufferDuration;
        private float _remainingSeconds;

        public bool IsBuffered => _remainingSeconds > 0f;
        public float RemainingSeconds => _remainingSeconds;
        public float BufferDuration => _bufferDuration;

        public InputBuffer(float bufferDuration = 0.12f)
        {
            _bufferDuration = bufferDuration >= 0f ? bufferDuration : 0f;
            _remainingSeconds = 0f;
        }

        public void SetDuration(float bufferDuration)
        {
            _bufferDuration = bufferDuration >= 0f ? bufferDuration : 0f;
        }

        public void Buffer()
        {
            _remainingSeconds = _bufferDuration;
        }

        public void Buffer(float customDuration)
        {
            _remainingSeconds = customDuration >= 0f ? customDuration : 0f;
        }

        public bool Consume()
        {
            if (_remainingSeconds <= 0f)
            {
                return false;
            }

            _remainingSeconds = 0f;
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || _remainingSeconds <= 0f)
            {
                return;
            }

            _remainingSeconds -= deltaTime;
            if (_remainingSeconds < 0f)
            {
                _remainingSeconds = 0f;
            }
        }

        public void Clear()
        {
            _remainingSeconds = 0f;
        }
    }
}
