using UnityEngine;

namespace LostInFolds.Dungeon
{
    /// <summary>
    /// Represents a single book page (room) in the dungeon.
    /// Doors always remain unlocked during both forward exploration and Eraser chase.
    /// </summary>
    public class RoomNode : MonoBehaviour
    {
        private static readonly int WaveProgressId = Shader.PropertyToID("_WaveProgress");
        private static readonly int DisableFlashId = Shader.PropertyToID("_DisableFlash");

        [Header("Room Identity")]
        [SerializeField] private int roomIndex;
        [SerializeField] private string pageLabel = "Page 01";
        [SerializeField] private bool isSideTreasureRoom;

        [Header("Anchors & Visuals")]
        [SerializeField] private Transform[] enemySpawnAnchors;
        [SerializeField] private Renderer eraserOverlayRenderer;
        [SerializeField] private GameObject erasedVisualRoot;
        [SerializeField] private GameObject activeContentRoot;

        private MaterialPropertyBlock _propertyBlock;
        private bool _isErased;
        private float _waveProgress;

        public int RoomIndex => roomIndex;
        public string PageLabel => string.IsNullOrWhiteSpace(pageLabel) ? $"Page {roomIndex + 1:00}" : pageLabel;
        public bool IsSideTreasureRoom => isSideTreasureRoom;
        public bool IsErased => _isErased;
        public float WaveProgress => _waveProgress;
        public Transform[] EnemySpawnAnchors => enemySpawnAnchors;

        private void Awake()
        {
            _propertyBlock = new MaterialPropertyBlock();
            ApplyWaveVisual(0f, false);
        }

        /// <summary>
        /// Updates the room's Eraser wipe progress (0..1) using the EraserWhiteWave shader properties.
        /// Respects the DisableWhiteFlash accessibility setting.
        /// </summary>
        public void SetEraserWaveProgress(float progress, bool disableWhiteFlash)
        {
            _waveProgress = Mathf.Clamp01(progress);
            ApplyWaveVisual(_waveProgress, disableWhiteFlash);
        }

        /// <summary>
        /// Marks the room as erased or restored without locking any doors.
        /// </summary>
        public void SetErased(bool erased, bool disableWhiteFlash)
        {
            _isErased = erased;
            _waveProgress = erased ? 1f : 0f;

            if (erasedVisualRoot != null)
            {
                erasedVisualRoot.SetActive(erased);
            }

            ApplyWaveVisual(_waveProgress, disableWhiteFlash);
        }

        /// <summary>
        /// Resets the room to a clean, un-erased state for a new run.
        /// </summary>
        public void ResetRoom()
        {
            _isErased = false;
            _waveProgress = 0f;

            if (erasedVisualRoot != null)
            {
                erasedVisualRoot.SetActive(false);
            }

            if (activeContentRoot != null)
            {
                activeContentRoot.SetActive(true);
            }

            ApplyWaveVisual(0f, false);
        }

        /// <summary>
        /// Configures room metadata cleanly from editor builders or room templates.
        /// </summary>
        public void Configure(int index, string label, bool sideTreasure)
        {
            roomIndex = index;
            pageLabel = label;
            isSideTreasureRoom = sideTreasure;
        }

        private void ApplyWaveVisual(float progress, bool disableWhiteFlash)
        {
            if (eraserOverlayRenderer == null)
            {
                return;
            }

            if (_propertyBlock == null)
            {
                _propertyBlock = new MaterialPropertyBlock();
            }

            eraserOverlayRenderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetFloat(WaveProgressId, Mathf.Clamp01(progress));
            _propertyBlock.SetFloat(DisableFlashId, disableWhiteFlash ? 1f : 0f);
            eraserOverlayRenderer.SetPropertyBlock(_propertyBlock);
            eraserOverlayRenderer.enabled = progress > 0.001f;
        }
    }
}
