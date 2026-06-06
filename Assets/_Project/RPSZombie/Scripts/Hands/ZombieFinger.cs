using System;
using RPSZombie.Core;
using RPSZombie.Gestures;
using RPSZombie.Visuals;
using UnityEngine;

namespace RPSZombie.Hands
{
    public sealed class ZombieFinger : MonoBehaviour
    {
        [SerializeField] private FingerId fingerId;
        [SerializeField] private PhalangeJoint[] phalanges = Array.Empty<PhalangeJoint>();
        [SerializeField] private Renderer[] visualRenderers = Array.Empty<Renderer>();
        [SerializeField] private Renderer[] woundRenderers = Array.Empty<Renderer>();
        [SerializeField] private VisualStateController[] visualStates = Array.Empty<VisualStateController>();
        [SerializeField] private Collider[] interactionColliders = Array.Empty<Collider>();
        [SerializeField, Range(0f, 1f)] private float extendedThreshold = 0.28f;
        [SerializeField, Range(0f, 1f)] private float closedThreshold = 0.68f;
        [SerializeField] private bool isMissing;
        [SerializeField] private bool isCauterized;
        [SerializeField] private bool isTemporaryRestored;
        [SerializeField] private bool handVisible = true;

        public event Action<ZombieFinger> StateChanged;

        public FingerId FingerId => fingerId;
        public bool IsMissing => isMissing;
        public bool IsCauterized => isCauterized;
        public bool IsTemporaryRestored => isTemporaryRestored;
        public float Curl01 => CalculateCurl();
        public FingerPose Pose => GetPose();

        private void OnEnable()
        {
            for (int i = 0; i < phalanges.Length; i++)
            {
                if (phalanges[i] != null)
                {
                    phalanges[i].CurlChanged += HandlePhalangeCurlChanged;
                }
            }

            RefreshVisualState();
        }

        private void OnDisable()
        {
            for (int i = 0; i < phalanges.Length; i++)
            {
                if (phalanges[i] != null)
                {
                    phalanges[i].CurlChanged -= HandlePhalangeCurlChanged;
                }
            }
        }

        public FingerState BuildState()
        {
            return new FingerState(fingerId, Pose, isCauterized, isTemporaryRestored, Curl01);
        }

        public void SetCurl(float curl01)
        {
            for (int i = 0; i < phalanges.Length; i++)
            {
                if (phalanges[i] != null)
                {
                    phalanges[i].SetCurl(curl01);
                }
            }

            StateChanged?.Invoke(this);
        }

        public void SetExtended(bool extended)
        {
            SetCurl(extended ? 0f : 1f);
        }

        public void Remove(bool cauterize)
        {
            isMissing = true;
            isTemporaryRestored = false;
            isCauterized = isCauterized || cauterize;
            RefreshVisualState();
            StateChanged?.Invoke(this);
        }

        public void Restore()
        {
            if (!isMissing)
            {
                return;
            }

            isMissing = false;
            isTemporaryRestored = isCauterized;
            RefreshVisualState();
            StateChanged?.Invoke(this);
        }

        public void Cauterize()
        {
            if (!isMissing)
            {
                return;
            }

            isCauterized = true;
            StateChanged?.Invoke(this);
        }

        public void DecayTemporaryRestore()
        {
            if (!isTemporaryRestored)
            {
                return;
            }

            isMissing = true;
            isTemporaryRestored = false;
            RefreshVisualState();
            StateChanged?.Invoke(this);
        }

        public void SetHandVisibility(bool visible)
        {
            handVisible = visible;
            RefreshVisualState();
        }

        private void HandlePhalangeCurlChanged(PhalangeJoint joint)
        {
            StateChanged?.Invoke(this);
        }

        private FingerPose GetPose()
        {
            if (isMissing)
            {
                return FingerPose.Missing;
            }

            float curl = CalculateCurl();
            if (curl <= extendedThreshold)
            {
                return FingerPose.Extended;
            }

            if (curl >= closedThreshold)
            {
                return FingerPose.Closed;
            }

            return FingerPose.Ambiguous;
        }

        private float CalculateCurl()
        {
            if (phalanges.Length == 0)
            {
                return 0f;
            }

            float total = 0f;
            int count = 0;
            for (int i = 0; i < phalanges.Length; i++)
            {
                if (phalanges[i] == null)
                {
                    continue;
                }

                total += phalanges[i].Curl01;
                count++;
            }

            return count == 0 ? 0f : total / count;
        }

        private void RefreshVisualState()
        {
            bool visible = handVisible && !isMissing;
            for (int i = 0; i < visualRenderers.Length; i++)
            {
                if (visualRenderers[i] != null)
                {
                    visualRenderers[i].enabled = visible;
                }
            }

            bool woundVisible = handVisible && isMissing;
            for (int i = 0; i < woundRenderers.Length; i++)
            {
                if (woundRenderers[i] != null)
                {
                    woundRenderers[i].enabled = woundVisible;
                }
            }

            for (int i = 0; i < interactionColliders.Length; i++)
            {
                if (interactionColliders[i] != null)
                {
                    interactionColliders[i].enabled = !isMissing;
                }
            }

            ApplyVisualState();
        }

        private void ApplyVisualState()
        {
            WoundVisualState state = WoundVisualState.Normal;
            float wetness = 0.28f;
            if (isMissing)
            {
                state = isCauterized ? WoundVisualState.Cauterized : WoundVisualState.FreshCut;
                wetness = isCauterized ? 0.05f : 0.92f;
            }
            else if (isTemporaryRestored)
            {
                state = WoundVisualState.RottenRegenerated;
                wetness = 0.5f;
            }

            for (int i = 0; i < visualStates.Length; i++)
            {
                if (visualStates[i] == null)
                {
                    continue;
                }

                visualStates[i].SetWoundState(state);
                visualStates[i].SetWetness(wetness);
                visualStates[i].SetCauterizedAmount(isCauterized ? 1f : 0f);
            }
        }

#if UNITY_EDITOR
        public void EditorConfigure(
            FingerId id,
            PhalangeJoint[] joints,
            Renderer[] renderers,
            Renderer[] configuredWoundRenderers,
            VisualStateController[] configuredVisualStates,
            Collider[] colliders)
        {
            fingerId = id;
            phalanges = joints;
            visualRenderers = renderers;
            woundRenderers = configuredWoundRenderers ?? Array.Empty<Renderer>();
            visualStates = configuredVisualStates ?? Array.Empty<VisualStateController>();
            interactionColliders = colliders;
        }
#endif
    }
}
