using UnityEngine;

namespace PaperGrass
{
    /// <summary>Sends time, clouds and the paper look to every PaperGrass shader.</summary>
    [ExecuteAlways]
    public sealed class GrassEnvironment : MonoBehaviour
    {
        private static readonly int GrassTimeId = Shader.PropertyToID("_GrassTime");
        private static readonly int CloudNoiseId = Shader.PropertyToID("_CloudNoise");
        private static readonly int CloudScaleId = Shader.PropertyToID("_CloudScale");
        private static readonly int CloudWorldYId = Shader.PropertyToID("_CloudWorldY");
        private static readonly int CloudSpeedId = Shader.PropertyToID("_CloudSpeed");
        private static readonly int CloudContrastId = Shader.PropertyToID("_CloudContrast");
        private static readonly int CloudThresholdId = Shader.PropertyToID("_CloudThreshold");
        private static readonly int CloudDirectionId = Shader.PropertyToID("_CloudDirection");
        private static readonly int CloudShadowMinId = Shader.PropertyToID("_CloudShadowMin");
        private static readonly int CloudDivergeAngleId = Shader.PropertyToID("_CloudDivergeAngle");
        private static readonly int PaperAmountId = Shader.PropertyToID("_PaperAmount");
        private static readonly int PaperGrainId = Shader.PropertyToID("_PaperGrain");
        private static readonly int PaperCutEdgeId = Shader.PropertyToID("_PaperCutEdge");
        private static readonly int PaperFoldId = Shader.PropertyToID("_PaperFold");
        private static readonly int PaperLayerShadeId = Shader.PropertyToID("_PaperLayerShade");
        private static readonly int PaperSheetGapId = Shader.PropertyToID("_PaperSheetGap");
        private static readonly int PaperShadowId = Shader.PropertyToID("_PaperShadow");
        private static readonly int PaperMatteId = Shader.PropertyToID("_PaperMatte");
        private static readonly int PaperColorId = Shader.PropertyToID("_PaperColor");

        [Header("Paper Look")]
        [Tooltip("Below 0.5 = exactly the Godot original, above = paper look.")]
        [SerializeField, Range(0f, 1f)] private float _paperAmount = 1f;
        [SerializeField, Range(0f, 0.5f)] private float _grain = 0.1f;
        [Tooltip("Pale cut line along the outline of the blades.")]
        [SerializeField, Range(0f, 1f)] private float _cutEdge = 0.45f;
        [Tooltip("Shadow that each blade drops on the blades behind it.")]
        [SerializeField, Range(0f, 1f)] private float _bladeShadow = 0.35f;
        [Tooltip("0 = colours of the original, 1 = fully faded paper.")]
        [SerializeField, Range(0f, 1f)] private float _matte = 0.16f;
        [Tooltip("Brightness difference between both halves of a folded blade.")]
        [SerializeField, Range(0f, 0.4f)] private float _fold = 0.12f;
        [Tooltip("Shadow that each paper layer drops on the one behind it.")]
        [SerializeField, Range(0f, 0.6f)] private float _layerShade = 0.35f;
        [Tooltip("Width of the white rim in metres.")]
        [SerializeField, Range(0.02f, 1f)] private float _sheetGap = 0.12f;
        [SerializeField] private Color _paperColor = new Color(0.96f, 0.94f, 0.87f);

        [Header("Clouds")]
        [SerializeField] private Texture2D _cloudNoise;
        [SerializeField, Min(0.01f)] private float _cloudScale = 40f;
        [SerializeField] private float _cloudWorldY = 50f;
        [SerializeField] private float _cloudSpeed = -0.01f;
        [SerializeField] private float _cloudContrast = 3.845f;
        [SerializeField] private float _cloudThreshold = 0.27f;
        [SerializeField] private Vector2 _cloudDirection = new Vector2(0f, -1f);
        [SerializeField, Range(0f, 1f)] private float _cloudShadowMin = 0.2f;
        [SerializeField] private float _cloudDivergeAngle = 20f;

        public float PaperAmount
        {
            get => _paperAmount;
            set
            {
                _paperAmount = Mathf.Clamp01(value);
                Apply(Time.time);
            }
        }

        private void OnEnable()
        {
            Apply(Time.time);
        }

        private void OnValidate()
        {
            Apply(Time.time);
        }

        private void Update()
        {
            Apply(Time.time);
        }

        public void Apply(float time)
        {
            Shader.SetGlobalFloat(GrassTimeId, time);
            if (_cloudNoise != null)
            {
                Shader.SetGlobalTexture(CloudNoiseId, _cloudNoise);
            }

            Shader.SetGlobalFloat(CloudScaleId, _cloudScale);
            Shader.SetGlobalFloat(CloudWorldYId, _cloudWorldY);
            Shader.SetGlobalFloat(CloudSpeedId, _cloudSpeed);
            Shader.SetGlobalFloat(CloudContrastId, _cloudContrast);
            Shader.SetGlobalFloat(CloudThresholdId, _cloudThreshold);
            Shader.SetGlobalVector(CloudDirectionId, _cloudDirection);
            Shader.SetGlobalFloat(CloudShadowMinId, _cloudShadowMin);
            Shader.SetGlobalFloat(CloudDivergeAngleId, _cloudDivergeAngle);
            Shader.SetGlobalFloat(PaperAmountId, _paperAmount);
            Shader.SetGlobalFloat(PaperGrainId, _grain);
            Shader.SetGlobalFloat(PaperCutEdgeId, _cutEdge);
            Shader.SetGlobalFloat(PaperFoldId, _fold);
            Shader.SetGlobalFloat(PaperLayerShadeId, _layerShade);
            Shader.SetGlobalFloat(PaperSheetGapId, _sheetGap);
            Shader.SetGlobalFloat(PaperShadowId, _bladeShadow);
            Shader.SetGlobalFloat(PaperMatteId, _matte);
            Shader.SetGlobalColor(PaperColorId, _paperColor.linear);
        }
    }
}
