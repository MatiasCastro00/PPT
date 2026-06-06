using System;
using UnityEngine;

namespace RPSZombie.Visuals
{
    [DisallowMultipleComponent]
    public sealed class VisualStateController : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int WoundStateId = Shader.PropertyToID("_WoundState");
        private static readonly int WetnessId = Shader.PropertyToID("_Wetness");
        private static readonly int CauterizedAmountId = Shader.PropertyToID("_CauterizedAmount");
        private static readonly int HoverAmountId = Shader.PropertyToID("_HoverAmount");
        private static readonly int LockedAmountId = Shader.PropertyToID("_LockedAmount");
        private static readonly int RevealEnemyAmountId = Shader.PropertyToID("_RevealEnemyAmount");
        private static readonly int ValidTargetAmountId = Shader.PropertyToID("_ValidTargetAmount");
        private static readonly int InvalidTargetAmountId = Shader.PropertyToID("_InvalidTargetAmount");

        [SerializeField] private Renderer[] targetRenderers = Array.Empty<Renderer>();
        [SerializeField] private bool discoverRenderersOnAwake = true;
        [SerializeField] private Color baseTint = new Color(0.43f, 0.46f, 0.38f, 1f);
        [SerializeField] private Color hoverTint = new Color(0.78f, 0.70f, 0.43f, 1f);
        [SerializeField] private Color validTargetTint = new Color(0.74f, 0.70f, 0.56f, 1f);
        [SerializeField] private Color invalidTargetTint = new Color(0.24f, 0.03f, 0.025f, 1f);
        [SerializeField] private Color lockedTint = new Color(0.11f, 0.12f, 0.12f, 1f);
        [SerializeField] private Color revealedEnemyTint = new Color(0.62f, 0.66f, 0.58f, 1f);
        [SerializeField] private Color freshCutTint = new Color(0.11f, 0.01f, 0.008f, 1f);
        [SerializeField] private Color cauterizedTint = new Color(0.015f, 0.012f, 0.01f, 1f);
        [SerializeField] private Color rottenRegeneratedTint = new Color(0.50f, 0.56f, 0.43f, 1f);

        [SerializeField, Range(0f, 1f)] private float wetness;
        [SerializeField, Range(0f, 1f)] private float cauterizedAmount;
        [SerializeField, Range(0f, 1f)] private float hoverAmount;
        [SerializeField, Range(0f, 1f)] private float lockedAmount;
        [SerializeField, Range(0f, 1f)] private float revealEnemyAmount;
        [SerializeField, Range(0f, 1f)] private float validTargetAmount;
        [SerializeField, Range(0f, 1f)] private float invalidTargetAmount;
        [SerializeField] private WoundVisualState woundState;

        private MaterialPropertyBlock propertyBlock;

        public float Wetness
        {
            get => wetness;
            set
            {
                wetness = Mathf.Clamp01(value);
                Apply();
            }
        }

        public float CauterizedAmount
        {
            get => cauterizedAmount;
            set
            {
                cauterizedAmount = Mathf.Clamp01(value);
                Apply();
            }
        }

        public float HoverAmount
        {
            get => hoverAmount;
            set
            {
                hoverAmount = Mathf.Clamp01(value);
                Apply();
            }
        }

        public float LockedAmount
        {
            get => lockedAmount;
            set
            {
                lockedAmount = Mathf.Clamp01(value);
                Apply();
            }
        }

        public float RevealEnemyAmount
        {
            get => revealEnemyAmount;
            set
            {
                revealEnemyAmount = Mathf.Clamp01(value);
                Apply();
            }
        }

        public WoundVisualState WoundState
        {
            get => woundState;
            set
            {
                woundState = value;
                Apply();
            }
        }

        private void Awake()
        {
            if ((targetRenderers == null || targetRenderers.Length == 0) && discoverRenderersOnAwake)
            {
                targetRenderers = GetComponentsInChildren<Renderer>(true);
            }

            Apply();
        }

        private void OnValidate()
        {
            wetness = Mathf.Clamp01(wetness);
            cauterizedAmount = Mathf.Clamp01(cauterizedAmount);
            hoverAmount = Mathf.Clamp01(hoverAmount);
            lockedAmount = Mathf.Clamp01(lockedAmount);
            revealEnemyAmount = Mathf.Clamp01(revealEnemyAmount);
            validTargetAmount = Mathf.Clamp01(validTargetAmount);
            invalidTargetAmount = Mathf.Clamp01(invalidTargetAmount);
            Apply();
        }

        public void SetWoundState(WoundVisualState state)
        {
            WoundState = state;
        }

        public void SetWetness(float amount)
        {
            Wetness = amount;
        }

        public void SetCauterizedAmount(float amount)
        {
            CauterizedAmount = amount;
        }

        public void SetHoverAmount(float amount)
        {
            HoverAmount = amount;
        }

        public void SetLockedAmount(float amount)
        {
            LockedAmount = amount;
        }

        public void SetRevealEnemyAmount(float amount)
        {
            RevealEnemyAmount = amount;
        }

        public void SetValidTargetAmount(float amount)
        {
            validTargetAmount = Mathf.Clamp01(amount);
            Apply();
        }

        public void SetInvalidTargetAmount(float amount)
        {
            invalidTargetAmount = Mathf.Clamp01(amount);
            Apply();
        }

        public void ClearTargetFeedback()
        {
            validTargetAmount = 0f;
            invalidTargetAmount = 0f;
            Apply();
        }

        private void Apply()
        {
            if (targetRenderers == null || targetRenderers.Length == 0)
            {
                return;
            }

            propertyBlock ??= new MaterialPropertyBlock();
            Color tint = BuildTint();
            Color emission = BuildEmission();

            for (int i = 0; i < targetRenderers.Length; i++)
            {
                Renderer targetRenderer = targetRenderers[i];
                if (targetRenderer == null)
                {
                    continue;
                }

                targetRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(BaseColorId, tint);
                propertyBlock.SetColor(ColorId, tint);
                propertyBlock.SetColor(EmissionColorId, emission);
                propertyBlock.SetFloat(WoundStateId, (float)woundState);
                propertyBlock.SetFloat(WetnessId, wetness);
                propertyBlock.SetFloat(CauterizedAmountId, cauterizedAmount);
                propertyBlock.SetFloat(HoverAmountId, hoverAmount);
                propertyBlock.SetFloat(LockedAmountId, lockedAmount);
                propertyBlock.SetFloat(RevealEnemyAmountId, revealEnemyAmount);
                propertyBlock.SetFloat(ValidTargetAmountId, validTargetAmount);
                propertyBlock.SetFloat(InvalidTargetAmountId, invalidTargetAmount);
                targetRenderer.SetPropertyBlock(propertyBlock);
            }
        }

        private Color BuildTint()
        {
            Color tint = baseTint;
            switch (woundState)
            {
                case WoundVisualState.FreshCut:
                    tint = Color.Lerp(tint, freshCutTint, 0.9f);
                    break;
                case WoundVisualState.Cauterized:
                    tint = Color.Lerp(tint, cauterizedTint, 0.95f);
                    break;
                case WoundVisualState.RottenRegenerated:
                    tint = Color.Lerp(tint, rottenRegeneratedTint, 0.75f);
                    break;
            }

            tint = Color.Lerp(tint, cauterizedTint, cauterizedAmount * 0.85f);
            tint = Color.Lerp(tint, lockedTint, lockedAmount * 0.8f);
            tint = Color.Lerp(tint, revealedEnemyTint, revealEnemyAmount * 0.65f);
            tint = Color.Lerp(tint, validTargetTint, validTargetAmount * 0.6f);
            tint = Color.Lerp(tint, invalidTargetTint, invalidTargetAmount * 0.75f);
            tint = Color.Lerp(tint, hoverTint, hoverAmount * 0.45f);
            tint.a = 1f;
            return tint;
        }

        private Color BuildEmission()
        {
            Color dirtyYellow = new Color(0.58f, 0.48f, 0.23f, 1f);
            Color invalidRed = new Color(0.22f, 0.02f, 0.015f, 1f);
            Color emission = dirtyYellow * (hoverAmount * 0.18f + validTargetAmount * 0.12f + revealEnemyAmount * 0.08f);
            emission += invalidRed * (invalidTargetAmount * 0.08f);
            emission.a = 1f;
            return emission;
        }

#if UNITY_EDITOR
        public void EditorConfigure(Renderer[] configuredRenderers, Color configuredBaseTint)
        {
            targetRenderers = configuredRenderers ?? Array.Empty<Renderer>();
            baseTint = configuredBaseTint;
            discoverRenderersOnAwake = targetRenderers.Length == 0;
            Apply();
        }
#endif
    }
}
