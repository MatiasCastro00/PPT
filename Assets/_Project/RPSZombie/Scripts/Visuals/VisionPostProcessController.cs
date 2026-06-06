using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace RPSZombie.Visuals
{
    public sealed class VisionPostProcessController : MonoBehaviour
    {
        [Header("Volumes")]
        [SerializeField] private Volume defaultVisionVolume;
        [SerializeField] private Volume eyeVisionVolume;

        [Header("Focus")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Transform clearVisionFocus;
        [SerializeField] private Transform enemyRevealFocus;

        [Header("Runtime Blend")]
        [SerializeField, Range(0f, 1f)] private float visionStrength = 1f;
        [SerializeField, Range(0f, 1f)] private float revealEnemyAmount;
        [SerializeField, Range(0f, 1f)] private float vignetteIntensity = 0.86f;
        [SerializeField, Range(0f, 1f)] private float desaturationAmount = 1f;
        [SerializeField] private float eyeBlendSpeed = 4.5f;
        [SerializeField] private float revealBlendSpeed = 7.5f;
        [SerializeField] private float defaultTimedEyeSeconds = 3.5f;

        private LimitedVisionPostProcess defaultVision;
        private LimitedVisionPostProcess eyeVision;
        private Vignette defaultVignette;
        private Vignette eyeVignette;
        private float eyeTarget;
        private float eyeAmount;
        private float revealTarget;
        private Coroutine timedEyeRoutine;

        public float VisionStrength
        {
            get => visionStrength;
            set
            {
                visionStrength = Mathf.Clamp01(value);
                ApplyScalarOverrides();
            }
        }

        public float RevealEnemyAmount
        {
            get => revealEnemyAmount;
            set
            {
                revealTarget = Mathf.Clamp01(value);
                if (!Application.isPlaying)
                {
                    revealEnemyAmount = revealTarget;
                    ApplyScalarOverrides();
                }
            }
        }

        public float VignetteIntensity
        {
            get => vignetteIntensity;
            set
            {
                vignetteIntensity = Mathf.Clamp01(value);
                ApplyScalarOverrides();
            }
        }

        public float DesaturationAmount
        {
            get => desaturationAmount;
            set
            {
                desaturationAmount = Mathf.Clamp01(value);
                ApplyScalarOverrides();
            }
        }

        private void Awake()
        {
            CacheVolumeComponents();
            ApplyScalarOverrides();
            ApplyCenters();
        }

        private void OnEnable()
        {
            CacheVolumeComponents();
            ApplyScalarOverrides();
        }

        private void Update()
        {
            CacheVolumeComponents();

            eyeAmount = Mathf.MoveTowards(eyeAmount, eyeTarget, eyeBlendSpeed * Time.deltaTime);
            revealEnemyAmount = Mathf.MoveTowards(revealEnemyAmount, revealTarget, revealBlendSpeed * Time.deltaTime);

            if (eyeVisionVolume != null)
            {
                eyeVisionVolume.weight = eyeAmount;
            }

            if (defaultVisionVolume != null)
            {
                defaultVisionVolume.weight = 1f;
            }

            ApplyCenters();
            ApplyScalarOverrides();
        }

        public void SetRevealEnemyAmount(float amount)
        {
            RevealEnemyAmount = amount;
        }

        public void SetEyeVision(bool active)
        {
            if (!active && timedEyeRoutine != null)
            {
                StopCoroutine(timedEyeRoutine);
                timedEyeRoutine = null;
            }

            eyeTarget = active ? 1f : 0f;
        }

        public void ActivateEyeVision()
        {
            SetEyeVision(true);
        }

        public void ActivateEyeVision(float seconds)
        {
            if (seconds <= 0f)
            {
                seconds = defaultTimedEyeSeconds;
            }

            if (timedEyeRoutine != null)
            {
                StopCoroutine(timedEyeRoutine);
            }

            timedEyeRoutine = StartCoroutine(TimedEyeVision(seconds));
        }

        public void ClearEyeVision()
        {
            SetEyeVision(false);
            SetRevealEnemyAmount(0f);
        }

        private IEnumerator TimedEyeVision(float seconds)
        {
            eyeTarget = 1f;
            revealTarget = 1f;
            yield return new WaitForSeconds(seconds);
            eyeTarget = 0f;
            revealTarget = 0f;
            timedEyeRoutine = null;
        }

        private void CacheVolumeComponents()
        {
            defaultVision = GetOrNull<LimitedVisionPostProcess>(defaultVisionVolume);
            eyeVision = GetOrNull<LimitedVisionPostProcess>(eyeVisionVolume);
            defaultVignette = GetOrNull<Vignette>(defaultVisionVolume);
            eyeVignette = GetOrNull<Vignette>(eyeVisionVolume);
        }

        private void ApplyScalarOverrides()
        {
            ApplyLimitedVision(defaultVision, revealEnemyAmount, 0f, vignetteIntensity);
            ApplyLimitedVision(eyeVision, Mathf.Max(revealEnemyAmount, eyeAmount), eyeAmount, Mathf.Lerp(vignetteIntensity, 0.34f, eyeAmount));

            if (defaultVignette != null)
            {
                defaultVignette.intensity.Override(vignetteIntensity);
            }

            if (eyeVignette != null)
            {
                eyeVignette.intensity.Override(Mathf.Lerp(0.34f, 0.18f, eyeAmount));
            }
        }

        private void ApplyLimitedVision(
            LimitedVisionPostProcess postProcess,
            float revealAmount,
            float eyeAmountValue,
            float vignetteValue)
        {
            if (postProcess == null)
            {
                return;
            }

            postProcess.visionStrength.Override(visionStrength);
            postProcess.revealEnemyAmount.Override(Mathf.Clamp01(revealAmount));
            postProcess.vignetteIntensity.Override(Mathf.Clamp01(vignetteValue));
            postProcess.desaturationAmount.Override(desaturationAmount);
            postProcess.eyePulse.Override(Mathf.Clamp01(eyeAmountValue));
            postProcess.eyeLensDistortion.Override(Mathf.Clamp01(eyeAmountValue * 0.75f));
        }

        private void ApplyCenters()
        {
            Vector2 clearCenter = WorldToViewport(clearVisionFocus, new Vector2(0.5f, 0.58f));
            Vector2 enemyCenter = WorldToViewport(enemyRevealFocus, new Vector2(0.5f, 0.46f));

            if (defaultVision != null)
            {
                defaultVision.clarityCenter.Override(clearCenter);
                defaultVision.enemyCenter.Override(enemyCenter);
            }

            if (eyeVision != null)
            {
                eyeVision.clarityCenter.Override(clearCenter);
                eyeVision.enemyCenter.Override(enemyCenter);
            }
        }

        private Vector2 WorldToViewport(Transform focus, Vector2 fallback)
        {
            if (focus == null || targetCamera == null)
            {
                return fallback;
            }

            Vector3 viewport = targetCamera.WorldToViewportPoint(focus.position);
            if (viewport.z <= 0f)
            {
                return fallback;
            }

            return new Vector2(Mathf.Clamp01(viewport.x), Mathf.Clamp01(viewport.y));
        }

        private static T GetOrNull<T>(Volume volume) where T : VolumeComponent
        {
            if (volume == null || volume.profile == null)
            {
                return null;
            }

            return volume.profile.TryGet(out T component) ? component : null;
        }

#if UNITY_EDITOR
        public void EditorConfigure(
            Volume configuredDefaultVolume,
            Volume configuredEyeVolume,
            Camera configuredCamera,
            Transform configuredClearFocus,
            Transform configuredEnemyFocus)
        {
            defaultVisionVolume = configuredDefaultVolume;
            eyeVisionVolume = configuredEyeVolume;
            targetCamera = configuredCamera;
            clearVisionFocus = configuredClearFocus;
            enemyRevealFocus = configuredEnemyFocus;
            CacheVolumeComponents();
            ApplyCenters();
            ApplyScalarOverrides();
        }
#endif
    }
}
