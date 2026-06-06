using System;
using System.Collections.Generic;
using System.Linq;
using RPSZombie.Core;
using RPSZombie.Gestures;
using UnityEngine;

namespace RPSZombie.Hands
{
    public sealed class ZombieHand : MonoBehaviour
    {
        [SerializeField] private CombatantSide side;
        [SerializeField] private Transform wristRoot;
        [SerializeField] private ZombieFinger[] fingers = Array.Empty<ZombieFinger>();
        [SerializeField] private Renderer[] visibilityRenderers = Array.Empty<Renderer>();

        public event Action<ZombieHand> HandChanged;

        public CombatantSide Side => side;
        public IReadOnlyList<ZombieFinger> Fingers => fingers;
        public Transform WristRoot => wristRoot;

        private void OnEnable()
        {
            for (int i = 0; i < fingers.Length; i++)
            {
                if (fingers[i] != null)
                {
                    fingers[i].StateChanged += HandleFingerChanged;
                }
            }
        }

        private void OnDisable()
        {
            for (int i = 0; i < fingers.Length; i++)
            {
                if (fingers[i] != null)
                {
                    fingers[i].StateChanged -= HandleFingerChanged;
                }
            }
        }

        public IEnumerable<FingerState> BuildSnapshot()
        {
            for (int i = 0; i < fingers.Length; i++)
            {
                if (fingers[i] != null)
                {
                    yield return fingers[i].BuildState();
                }
            }
        }

        public ZombieFinger GetFinger(FingerId id)
        {
            for (int i = 0; i < fingers.Length; i++)
            {
                if (fingers[i] != null && fingers[i].FingerId == id)
                {
                    return fingers[i];
                }
            }

            return null;
        }

        public void ApplyRock()
        {
            for (int i = 0; i < fingers.Length; i++)
            {
                if (fingers[i] != null && !fingers[i].IsMissing)
                {
                    fingers[i].SetExtended(false);
                }
            }

            HandChanged?.Invoke(this);
        }

        public void ApplyPaper()
        {
            for (int i = 0; i < fingers.Length; i++)
            {
                if (fingers[i] != null && !fingers[i].IsMissing)
                {
                    fingers[i].SetExtended(true);
                }
            }

            HandChanged?.Invoke(this);
        }

        public void ApplyScissors(FingerId first, FingerId second)
        {
            for (int i = 0; i < fingers.Length; i++)
            {
                ZombieFinger finger = fingers[i];
                if (finger == null || finger.IsMissing)
                {
                    continue;
                }

                bool extended = finger.FingerId == first || finger.FingerId == second;
                finger.SetExtended(extended);
            }

            HandChanged?.Invoke(this);
        }

        public bool RemoveFirstAvailableFinger(bool cauterize)
        {
            ZombieFinger finger = fingers
                .Where(candidate => candidate != null && !candidate.IsMissing)
                .OrderByDescending(candidate => candidate.FingerId)
                .FirstOrDefault();

            if (finger == null)
            {
                return false;
            }

            finger.Remove(cauterize);
            return true;
        }

        public bool RestoreFirstMissingFinger()
        {
            ZombieFinger finger = fingers
                .Where(candidate => candidate != null && candidate.IsMissing)
                .OrderBy(candidate => candidate.FingerId)
                .FirstOrDefault();

            if (finger == null)
            {
                return false;
            }

            finger.Restore();
            return true;
        }

        public bool CauterizeFirstMissingFinger()
        {
            ZombieFinger finger = fingers.FirstOrDefault(candidate =>
                candidate != null && candidate.IsMissing && !candidate.IsCauterized);

            if (finger == null)
            {
                return false;
            }

            finger.Cauterize();
            return true;
        }

        public void DecayTemporaryRestores()
        {
            for (int i = 0; i < fingers.Length; i++)
            {
                if (fingers[i] != null)
                {
                    fingers[i].DecayTemporaryRestore();
                }
            }
        }

        public void SetVisibility(bool visible)
        {
            for (int i = 0; i < visibilityRenderers.Length; i++)
            {
                if (visibilityRenderers[i] != null)
                {
                    visibilityRenderers[i].enabled = visible;
                }
            }

            for (int i = 0; i < fingers.Length; i++)
            {
                if (fingers[i] != null)
                {
                    fingers[i].SetHandVisibility(visible);
                }
            }
        }

        private void HandleFingerChanged(ZombieFinger finger)
        {
            HandChanged?.Invoke(this);
        }

#if UNITY_EDITOR
        public void EditorConfigure(
            CombatantSide handSide,
            Transform wrist,
            ZombieFinger[] configuredFingers,
            Renderer[] renderers)
        {
            side = handSide;
            wristRoot = wrist;
            fingers = configuredFingers;
            visibilityRenderers = renderers;
        }
#endif
    }
}
