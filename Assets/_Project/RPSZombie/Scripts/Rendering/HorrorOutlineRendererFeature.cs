using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RPSZombie.Rendering
{
    public sealed class HorrorOutlineRendererFeature : ScriptableRendererFeature
    {
        [Serializable]
        public sealed class LayerMaskSettings
        {
            public bool enabled = true;
            public LayerMask layerMask;
            public Material maskMaterial;
        }

        [Serializable]
        public sealed class Settings
        {
            [Header("Pass Events")]
            public RenderPassEvent layerMaskEvent = RenderPassEvent.AfterRenderingOpaques;
            public RenderPassEvent outlineEvent = RenderPassEvent.BeforeRenderingPostProcessing;

            [Header("Fullscreen")]
            public Material outlineMaterial;
            public string layerMaskTextureName = "_HorrorLayerMaskTexture";

            [Header("Visual Groups")]
            public LayerMaskSettings hands = new LayerMaskSettings();
            public LayerMaskSettings rival = new LayerMaskSettings();
            public LayerMaskSettings interactables = new LayerMaskSettings();
            public LayerMaskSettings environment = new LayerMaskSettings();
        }

        [SerializeField] private Settings settings = new Settings();

        private LayerMaskPass layerMaskPass;
        private OutlinePass outlinePass;

        public Settings FeatureSettings => settings;

        public override void Create()
        {
            layerMaskPass = new LayerMaskPass(settings)
            {
                renderPassEvent = settings.layerMaskEvent
            };

            outlinePass = new OutlinePass(settings)
            {
                renderPassEvent = settings.outlineEvent
            };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (settings.outlineMaterial == null)
            {
                return;
            }

            renderer.EnqueuePass(layerMaskPass);
            renderer.EnqueuePass(outlinePass);
        }

        public override void SetupRenderPasses(ScriptableRenderer renderer, in RenderingData renderingData)
        {
            if (settings.outlineMaterial == null)
            {
                return;
            }

            layerMaskPass.Setup(renderer.cameraDepthTargetHandle);
            outlinePass.Setup(renderer.cameraColorTargetHandle);
        }

        protected override void Dispose(bool disposing)
        {
            layerMaskPass?.Dispose();
            outlinePass?.Dispose();
        }

        private sealed class LayerMaskPass : ScriptableRenderPass
        {
            private readonly Settings settings;
            private readonly ShaderTagId[] shaderTagIds =
            {
                new ShaderTagId("UniversalForward"),
                new ShaderTagId("UniversalForwardOnly"),
                new ShaderTagId("SRPDefaultUnlit")
            };

            private RTHandle cameraDepthTarget;
            private RTHandle layerMaskTexture;

            public LayerMaskPass(Settings settings)
            {
                this.settings = settings;
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }

            public void Setup(RTHandle depthTarget)
            {
                cameraDepthTarget = depthTarget;
            }

            public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
            {
                RenderTextureDescriptor descriptor = renderingData.cameraData.cameraTargetDescriptor;
                descriptor.depthBufferBits = 0;
                descriptor.msaaSamples = 1;
                descriptor.colorFormat = RenderTextureFormat.ARGB32;

                RenderingUtils.ReAllocateIfNeeded(
                    ref layerMaskTexture,
                    descriptor,
                    FilterMode.Point,
                    TextureWrapMode.Clamp,
                    name: settings.layerMaskTextureName);

                if (cameraDepthTarget != null)
                {
                    ConfigureTarget(layerMaskTexture, cameraDepthTarget);
                }
                else
                {
                    ConfigureTarget(layerMaskTexture);
                }

                ConfigureClear(ClearFlag.Color, Color.clear);
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                DrawGroup(context, ref renderingData, settings.hands);
                DrawGroup(context, ref renderingData, settings.rival);
                DrawGroup(context, ref renderingData, settings.interactables);
                DrawGroup(context, ref renderingData, settings.environment);

                CommandBuffer cmd = CommandBufferPool.Get("Horror Layer Mask Global");
                cmd.SetGlobalTexture(settings.layerMaskTextureName, layerMaskTexture);
                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }

            private void DrawGroup(
                ScriptableRenderContext context,
                ref RenderingData renderingData,
                LayerMaskSettings group)
            {
                if (group == null || !group.enabled || group.layerMask.value == 0 || group.maskMaterial == null)
                {
                    return;
                }

                SortingCriteria sorting = SortingCriteria.CommonOpaque;
                DrawingSettings drawing = CreateDrawingSettings(shaderTagIds[0], ref renderingData, sorting);
                for (int i = 1; i < shaderTagIds.Length; i++)
                {
                    drawing.SetShaderPassName(i, shaderTagIds[i]);
                }

                drawing.overrideMaterial = group.maskMaterial;
                drawing.overrideMaterialPassIndex = 0;

                FilteringSettings filtering = new FilteringSettings(RenderQueueRange.opaque, group.layerMask);
                context.DrawRenderers(renderingData.cullResults, ref drawing, ref filtering);
            }

            public void Dispose()
            {
                layerMaskTexture?.Release();
            }
        }

        private sealed class OutlinePass : ScriptableRenderPass
        {
            private readonly Settings settings;
            private RTHandle cameraColorTarget;
            private RTHandle temporaryColor;

            public OutlinePass(Settings settings)
            {
                this.settings = settings;
                ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
            }

            public void Setup(RTHandle colorTarget)
            {
                cameraColorTarget = colorTarget;
            }

            public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
            {
                RenderTextureDescriptor descriptor = renderingData.cameraData.cameraTargetDescriptor;
                descriptor.depthBufferBits = 0;
                descriptor.msaaSamples = 1;

                RenderingUtils.ReAllocateIfNeeded(
                    ref temporaryColor,
                    descriptor,
                    FilterMode.Bilinear,
                    TextureWrapMode.Clamp,
                    name: "_HorrorOutlineTemporaryColor");
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                if (settings.outlineMaterial == null || cameraColorTarget == null || temporaryColor == null)
                {
                    return;
                }

                CommandBuffer cmd = CommandBufferPool.Get("Horror Outline Fullscreen");
                Blitter.BlitCameraTexture(cmd, cameraColorTarget, temporaryColor);
                Blitter.BlitCameraTexture(cmd, temporaryColor, cameraColorTarget, settings.outlineMaterial, 0);
                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }

            public void Dispose()
            {
                temporaryColor?.Release();
            }
        }
    }
}
