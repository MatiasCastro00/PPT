using UnityEngine;

namespace RPSZombie.Rendering
{
    public sealed class HorrorVisionController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Material horrorOutlineMaterial;
        [SerializeField] private Transform visionFocus;

        [Header("Vision Shape")]
        [SerializeField, Range(0f, 1f)] private float radius = 0.42f;
        [SerializeField, Range(0.001f, 1f)] private float softness = 0.22f;
        [SerializeField, Range(0f, 0.25f)] private float noiseStrength = 0.045f;
        [SerializeField, Range(0f, 0.2f)] private float breathStrength = 0.035f;
        [SerializeField, Range(0f, 0.2f)] private float flickerStrength = 0.04f;
        [SerializeField, Range(0f, 30f)] private float centerFollowSpeed = 18f;
        [SerializeField] private Vector2 fallbackCenter = new Vector2(0.5f, 0.56f);

        private Vector2 smoothedCenter;

        private static readonly int VisionCenterId = Shader.PropertyToID("_VisionCenter");
        private static readonly int VisionRadiusId = Shader.PropertyToID("_VisionRadius");
        private static readonly int VisionSoftnessId = Shader.PropertyToID("_VisionSoftness");
        private static readonly int VisionNoiseStrengthId = Shader.PropertyToID("_VisionNoiseStrength");
        private static readonly int VisionBreathStrengthId = Shader.PropertyToID("_VisionBreathStrength");
        private static readonly int VisionFlickerStrengthId = Shader.PropertyToID("_VisionFlickerStrength");

        public Material HorrorOutlineMaterial
        {
            get => horrorOutlineMaterial;
            set => horrorOutlineMaterial = value;
        }

        private void Reset()
        {
            targetCamera = Camera.main;
            smoothedCenter = fallbackCenter;
        }

        private void Awake()
        {
            smoothedCenter = ResolveCenter();
            ApplyMaterialValues(smoothedCenter);
        }

        private void LateUpdate()
        {
            if (horrorOutlineMaterial == null)
            {
                return;
            }

            Vector2 targetCenter = ResolveCenter();
            if (centerFollowSpeed <= 0f)
            {
                smoothedCenter = targetCenter;
            }
            else
            {
                float t = 1f - Mathf.Exp(-centerFollowSpeed * Time.deltaTime);
                smoothedCenter = Vector2.Lerp(smoothedCenter, targetCenter, t);
            }

            ApplyMaterialValues(smoothedCenter);
        }

        private Vector2 ResolveCenter()
        {
            if (targetCamera == null || visionFocus == null)
            {
                return fallbackCenter;
            }

            Vector3 viewport = targetCamera.WorldToViewportPoint(visionFocus.position);
            if (viewport.z <= 0f)
            {
                return fallbackCenter;
            }

            return new Vector2(Mathf.Clamp01(viewport.x), Mathf.Clamp01(viewport.y));
        }

        private void ApplyMaterialValues(Vector2 center)
        {
            horrorOutlineMaterial.SetVector(VisionCenterId, new Vector4(center.x, center.y, 0f, 0f));
            horrorOutlineMaterial.SetFloat(VisionRadiusId, radius);
            horrorOutlineMaterial.SetFloat(VisionSoftnessId, softness);
            horrorOutlineMaterial.SetFloat(VisionNoiseStrengthId, noiseStrength);
            horrorOutlineMaterial.SetFloat(VisionBreathStrengthId, breathStrength);
            horrorOutlineMaterial.SetFloat(VisionFlickerStrengthId, flickerStrength);
        }
    }
}
