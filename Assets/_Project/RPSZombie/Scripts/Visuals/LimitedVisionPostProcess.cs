using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace RPSZombie.Visuals
{
    [Serializable, VolumeComponentMenu("Post-processing/Custom/RPS Limited Vision")]
    public sealed class LimitedVisionPostProcess : CustomPostProcessVolumeComponent, IPostProcessComponent
    {
        private const string ShaderName = "Hidden/RPSZombie/LimitedVisionPostProcess";

        private static readonly int InputTextureId = Shader.PropertyToID("_InputTexture");
        private static readonly int VisionStrengthId = Shader.PropertyToID("_VisionStrength");
        private static readonly int RevealEnemyAmountId = Shader.PropertyToID("_RevealEnemyAmount");
        private static readonly int VignetteIntensityId = Shader.PropertyToID("_VignetteIntensity");
        private static readonly int DesaturationAmountId = Shader.PropertyToID("_DesaturationAmount");
        private static readonly int ContrastBoostId = Shader.PropertyToID("_ContrastBoost");
        private static readonly int ExposureBiasId = Shader.PropertyToID("_ExposureBias");
        private static readonly int ShadowCrushId = Shader.PropertyToID("_ShadowCrush");
        private static readonly int NoiseIntensityId = Shader.PropertyToID("_NoiseIntensity");
        private static readonly int ChromaticDirtyAmountId = Shader.PropertyToID("_ChromaticDirtyAmount");
        private static readonly int CellShadeLevelsId = Shader.PropertyToID("_CellShadeLevels");
        private static readonly int CellEdgeStrengthId = Shader.PropertyToID("_CellEdgeStrength");
        private static readonly int ClearRadiusId = Shader.PropertyToID("_ClearRadius");
        private static readonly int ClearSoftnessId = Shader.PropertyToID("_ClearSoftness");
        private static readonly int EnemyRevealRadiusId = Shader.PropertyToID("_EnemyRevealRadius");
        private static readonly int EnemyRevealSoftnessId = Shader.PropertyToID("_EnemyRevealSoftness");
        private static readonly int DistanceDarknessId = Shader.PropertyToID("_DistanceDarkness");
        private static readonly int BlurStrengthId = Shader.PropertyToID("_BlurStrength");
        private static readonly int EyePulseId = Shader.PropertyToID("_EyePulse");
        private static readonly int EyeLensDistortionId = Shader.PropertyToID("_EyeLensDistortion");
        private static readonly int ClarityCenterId = Shader.PropertyToID("_ClarityCenter");
        private static readonly int EnemyCenterId = Shader.PropertyToID("_EnemyCenter");

        public ClampedFloatParameter visionStrength = new ClampedFloatParameter(1f, 0f, 1f);
        public ClampedFloatParameter revealEnemyAmount = new ClampedFloatParameter(0f, 0f, 1f);
        public ClampedFloatParameter vignetteIntensity = new ClampedFloatParameter(0.86f, 0f, 1f);
        public ClampedFloatParameter desaturationAmount = new ClampedFloatParameter(1f, 0f, 1f);
        public ClampedFloatParameter contrastBoost = new ClampedFloatParameter(0.9f, 0f, 2f);
        public ClampedFloatParameter exposureBias = new ClampedFloatParameter(-0.32f, -2f, 1f);
        public ClampedFloatParameter shadowCrush = new ClampedFloatParameter(0.28f, 0f, 0.85f);
        public ClampedFloatParameter noiseIntensity = new ClampedFloatParameter(0.055f, 0f, 0.25f);
        public ClampedFloatParameter chromaticDirtyAmount = new ClampedFloatParameter(0.022f, 0f, 0.12f);
        public ClampedFloatParameter cellShadeLevels = new ClampedFloatParameter(5f, 2f, 8f);
        public ClampedFloatParameter cellEdgeStrength = new ClampedFloatParameter(0.45f, 0f, 1f);
        public ClampedFloatParameter clearRadius = new ClampedFloatParameter(0.28f, 0.05f, 0.75f);
        public ClampedFloatParameter clearSoftness = new ClampedFloatParameter(0.34f, 0.01f, 0.8f);
        public ClampedFloatParameter enemyRevealRadius = new ClampedFloatParameter(0.18f, 0.03f, 0.6f);
        public ClampedFloatParameter enemyRevealSoftness = new ClampedFloatParameter(0.20f, 0.01f, 0.6f);
        public ClampedFloatParameter distanceDarkness = new ClampedFloatParameter(0.76f, 0f, 1f);
        public ClampedFloatParameter blurStrength = new ClampedFloatParameter(0.62f, 0f, 1f);
        public ClampedFloatParameter eyePulse = new ClampedFloatParameter(0f, 0f, 1f);
        public ClampedFloatParameter eyeLensDistortion = new ClampedFloatParameter(0f, 0f, 1f);
        public NoInterpVector2Parameter clarityCenter = new NoInterpVector2Parameter(new Vector2(0.5f, 0.58f));
        public NoInterpVector2Parameter enemyCenter = new NoInterpVector2Parameter(new Vector2(0.5f, 0.55f));

        private Material material;

        public override CustomPostProcessInjectionPoint injectionPoint => CustomPostProcessInjectionPoint.AfterPostProcess;

        public bool IsActive()
        {
            return material != null && visionStrength.value > 0.001f;
        }

        public override void Setup()
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError("Unable to find shader '" + ShaderName + "'. Limited vision post-process will be disabled.");
                return;
            }

            material = CoreUtils.CreateEngineMaterial(shader);
        }

        public override void Render(CommandBuffer cmd, HDCamera camera, RTHandle source, RTHandle destination)
        {
            if (material == null)
            {
                return;
            }

            material.SetTexture(InputTextureId, source);
            material.SetFloat(VisionStrengthId, visionStrength.value);
            material.SetFloat(RevealEnemyAmountId, revealEnemyAmount.value);
            material.SetFloat(VignetteIntensityId, vignetteIntensity.value);
            material.SetFloat(DesaturationAmountId, desaturationAmount.value);
            material.SetFloat(ContrastBoostId, contrastBoost.value);
            material.SetFloat(ExposureBiasId, exposureBias.value);
            material.SetFloat(ShadowCrushId, shadowCrush.value);
            material.SetFloat(NoiseIntensityId, noiseIntensity.value);
            material.SetFloat(ChromaticDirtyAmountId, chromaticDirtyAmount.value);
            material.SetFloat(CellShadeLevelsId, cellShadeLevels.value);
            material.SetFloat(CellEdgeStrengthId, cellEdgeStrength.value);
            material.SetFloat(ClearRadiusId, clearRadius.value);
            material.SetFloat(ClearSoftnessId, clearSoftness.value);
            material.SetFloat(EnemyRevealRadiusId, enemyRevealRadius.value);
            material.SetFloat(EnemyRevealSoftnessId, enemyRevealSoftness.value);
            material.SetFloat(DistanceDarknessId, distanceDarkness.value);
            material.SetFloat(BlurStrengthId, blurStrength.value);
            material.SetFloat(EyePulseId, eyePulse.value);
            material.SetFloat(EyeLensDistortionId, eyeLensDistortion.value);
            material.SetVector(ClarityCenterId, new Vector4(clarityCenter.value.x, clarityCenter.value.y, 0f, 0f));
            material.SetVector(EnemyCenterId, new Vector4(enemyCenter.value.x, enemyCenter.value.y, 0f, 0f));

            HDUtils.DrawFullScreen(cmd, material, destination, shaderPassId: 0);
        }

        public override void Cleanup()
        {
            CoreUtils.Destroy(material);
        }
    }
}
