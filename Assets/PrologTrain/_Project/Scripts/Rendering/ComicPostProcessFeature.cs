using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace ATrain.Rendering
{
    /// <summary>
    /// Menjalankan filter komik dua tahap agar 3D Scene dan UI Camera-Space menyatu rapi:
    /// - Pass 0 (BeforeRenderingTransparents, Base camera): menggambar ink outline 3D dari Depth + Normals sebelum UI agar garis 3D tidak tembus menimpa teks tombol.
    /// - Pass 1 (AfterRenderingPostProcessing, camera akhir stack): menerapkan grading komik, posterize, tepi tinta UI, hatching bayangan, dan vignette ke seluruh gambar termasuk tombol UI.
    /// </summary>
    public sealed class ComicPostProcessFeature : ScriptableRendererFeature
    {
        [Header("Material Filter Komik")]
        [SerializeField] private Material _comicMaterial;

        [Header("Pass Settings")]
        [SerializeField] private int _sceneOutlinePassIndex = 0;
        [SerializeField] private int _colorAndUiPassIndex = 1;
        [SerializeField] private bool _applyToSceneView = true;

        private ComicFullScreenPass _sceneOutlinePass;
        private ComicFullScreenPass _colorAndUiPass;

        public override void Create()
        {
            _sceneOutlinePass = new ComicFullScreenPass(
                "ComicSceneOutlines",
                RenderPassEvent.BeforeRenderingTransparents,
                ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal,
                _sceneOutlinePassIndex
            );

            _colorAndUiPass = new ComicFullScreenPass(
                "ComicColorAndUI",
                RenderPassEvent.AfterRenderingPostProcessing,
                ScriptableRenderPassInput.None,
                _colorAndUiPassIndex
            );
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (_comicMaterial == null)
            {
                return;
            }

            CameraType camType = renderingData.cameraData.cameraType;
            if (camType == CameraType.Preview || camType == CameraType.Reflection)
            {
                return;
            }

            if (!_applyToSceneView && camType == CameraType.SceneView)
            {
                return;
            }

            int passCount = _comicMaterial.passCount;
            bool isBaseOrSingle = renderingData.cameraData.renderType == CameraRenderType.Base;

            if (isBaseOrSingle && _sceneOutlinePassIndex >= 0 && _sceneOutlinePassIndex < passCount)
            {
                _sceneOutlinePass.Setup(_comicMaterial, _sceneOutlinePassIndex);
                renderer.EnqueuePass(_sceneOutlinePass);
            }

            if (renderingData.cameraData.resolveFinalTarget && _colorAndUiPassIndex >= 0 && _colorAndUiPassIndex < passCount)
            {
                _colorAndUiPass.Setup(_comicMaterial, _colorAndUiPassIndex);
                renderer.EnqueuePass(_colorAndUiPass);
            }
        }

        private sealed class ComicFullScreenPass : ScriptableRenderPass
        {
            private static readonly int s_BlitTextureId = Shader.PropertyToID("_BlitTexture");
            private static readonly int s_BlitScaleBiasId = Shader.PropertyToID("_BlitScaleBias");
            private static readonly Vector4 s_DefaultScaleBias = new Vector4(1f, 1f, 0f, 0f);
            private static readonly MaterialPropertyBlock s_PropertyBlock = new MaterialPropertyBlock();

            private readonly string _copyPassName;
            private readonly bool _needsDepth;
            private readonly bool _needsNormal;

            private Material _material;
            private int _passIndex;

            public ComicFullScreenPass(string passName, RenderPassEvent renderEvent, ScriptableRenderPassInput inputs, int passIndex)
            {
                profilingSampler = new ProfilingSampler(passName);
                _copyPassName = passName + "Copy";
                renderPassEvent = renderEvent;
                _passIndex = passIndex;
                _needsDepth = (inputs & ScriptableRenderPassInput.Depth) != ScriptableRenderPassInput.None;
                _needsNormal = (inputs & ScriptableRenderPassInput.Normal) != ScriptableRenderPassInput.None;
                requiresIntermediateTexture = true;
                ConfigureInput(inputs);
            }

            public void Setup(Material material, int passIndex)
            {
                _material = material;
                _passIndex = passIndex;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                if (_material == null)
                {
                    return;
                }

                UniversalResourceData resourcesData = frameData.Get<UniversalResourceData>();
                if (!resourcesData.cameraColor.IsValid())
                {
                    return;
                }

                TextureDesc copyDesc = renderGraph.GetTextureDesc(resourcesData.cameraColor);
                copyDesc.name = _copyPassName;
                copyDesc.clearBuffer = false;

                TextureHandle activeColor = resourcesData.activeColorTexture;
                TextureHandle copiedColor = renderGraph.CreateTexture(copyDesc);
                renderGraph.AddBlitPass(activeColor, copiedColor, Vector2.one, Vector2.zero, passName: _copyPassName);

                using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass<PassData>(passName, out PassData passData, profilingSampler))
                {
                    passData.material = _material;
                    passData.passIndex = _passIndex;
                    passData.inputTexture = copiedColor;

                    builder.UseTexture(passData.inputTexture, AccessFlags.Read);

                    if (_needsDepth && resourcesData.cameraDepthTexture.IsValid())
                    {
                        builder.UseTexture(resourcesData.cameraDepthTexture, AccessFlags.Read);
                    }

                    if (_needsNormal && resourcesData.cameraNormalsTexture.IsValid())
                    {
                        builder.UseTexture(resourcesData.cameraNormalsTexture, AccessFlags.Read);
                    }

                    builder.SetRenderAttachment(activeColor, 0, AccessFlags.Write);
                    builder.SetRenderFunc((PassData data, RasterGraphContext context) =>
                    {
                        s_PropertyBlock.Clear();
                        s_PropertyBlock.SetTexture(s_BlitTextureId, data.inputTexture);
                        s_PropertyBlock.SetVector(s_BlitScaleBiasId, s_DefaultScaleBias);
                        context.cmd.DrawProcedural(Matrix4x4.identity, data.material, data.passIndex, MeshTopology.Triangles, 3, 1, s_PropertyBlock);
                    });
                }
            }

            private sealed class PassData
            {
                internal Material material;
                internal int passIndex;
                internal TextureHandle inputTexture;
            }
        }
    }
}
