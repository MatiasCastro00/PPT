using System;
using RPSZombie.Hands;
using RPSZombie.Items;
using RPSZombie.Visuals;
using UnityEngine;
using UnityEngine.Rendering;

namespace RPSZombie.Vision
{
    public sealed class VisionController : MonoBehaviour, IVisionModifier
    {
        [SerializeField] private ZombieHand enemyHand;
        [SerializeField] private GameObject[] enemyResultRoots = Array.Empty<GameObject>();
        [SerializeField] private Volume blackWhiteVolume;
        [SerializeField] private VisionPostProcessController postProcessController;
        [SerializeField] private VisualStateController[] enemyVisualStates = Array.Empty<VisualStateController>();

        private bool itemVision;
        private bool roundReveal;
        private bool targetingPreview;

        public event Action<bool> EnemyVisibilityChanged;

        public bool HasEnemyVision => itemVision || roundReveal || targetingPreview;

        private void Start()
        {
            ApplyVisibility();
        }

        public void RevealEnemyForRound()
        {
            itemVision = true;
            ApplyVisibility();
        }

        public void SetRoundReveal(bool reveal)
        {
            roundReveal = reveal;
            if (!reveal)
            {
                itemVision = false;
            }

            ApplyVisibility();
        }

        public void SetTargetingPreview(bool visible)
        {
            targetingPreview = visible;
            ApplyVisibility();
        }

        private void ApplyVisibility()
        {
            bool visible = HasEnemyVision;
            if (enemyHand != null)
            {
                enemyHand.SetVisibility(visible);
            }

            for (int i = 0; i < enemyResultRoots.Length; i++)
            {
                if (enemyResultRoots[i] != null)
                {
                    enemyResultRoots[i].SetActive(visible);
                }
            }

            if (blackWhiteVolume != null)
            {
                blackWhiteVolume.weight = 1f;
            }

            if (postProcessController != null)
            {
                postProcessController.SetRevealEnemyAmount(visible ? 1f : 0f);
                postProcessController.SetEyeVision(itemVision);
            }

            for (int i = 0; i < enemyVisualStates.Length; i++)
            {
                if (enemyVisualStates[i] != null)
                {
                    enemyVisualStates[i].SetRevealEnemyAmount(visible ? 1f : 0f);
                }
            }

            EnemyVisibilityChanged?.Invoke(visible);
        }

#if UNITY_EDITOR
        public void EditorConfigure(
            ZombieHand configuredEnemyHand,
            GameObject[] configuredEnemyRoots,
            Volume configuredVolume,
            VisionPostProcessController configuredPostProcessController)
        {
            enemyHand = configuredEnemyHand;
            enemyResultRoots = configuredEnemyRoots;
            blackWhiteVolume = configuredVolume;
            postProcessController = configuredPostProcessController;
            enemyVisualStates = configuredEnemyHand == null
                ? Array.Empty<VisualStateController>()
                : configuredEnemyHand.GetComponentsInChildren<VisualStateController>(true);
        }
#endif
    }
}
