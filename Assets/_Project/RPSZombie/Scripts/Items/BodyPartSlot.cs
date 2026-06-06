using System;
using RPSZombie.Core;
using RPSZombie.Hands;
using RPSZombie.Input;
using UnityEngine;

namespace RPSZombie.Items
{
    public sealed class BodyPartSlot : MonoBehaviour, ITargetable, IWorldClickTarget
    {
        [SerializeField] private CombatantBody owner;
        [SerializeField] private BodyPartType bodyPartType;
        [SerializeField] private ZombieFinger finger;
        [SerializeField] private ItemUseController itemUseController;
        [SerializeField] private Renderer[] visualRenderers = Array.Empty<Renderer>();
        [SerializeField] private bool isMissing;
        [SerializeField] private bool isCauterized;
        [SerializeField] private bool isTemporaryRestored;

        public CombatantSide Side => owner == null ? CombatantSide.Enemy : owner.Side;
        public BodyPartType BodyPartType => bodyPartType;
        public ZombieHand Hand => owner == null ? null : owner.Hand;
        public ZombieFinger Finger => finger;
        public bool IsMissing => bodyPartType == BodyPartType.Finger && finger != null ? finger.IsMissing : isMissing;
        public bool IsCauterized => bodyPartType == BodyPartType.Finger && finger != null ? finger.IsCauterized : isCauterized;

        public void OnWorldClicked(PointerContext context)
        {
            if (itemUseController != null)
            {
                itemUseController.UseSelectedOn(this);
            }
        }

        public bool RemovePart(bool cauterize)
        {
            if (bodyPartType == BodyPartType.Finger && finger != null)
            {
                finger.Remove(cauterize);
                return true;
            }

            if (isMissing)
            {
                return false;
            }

            isMissing = true;
            isTemporaryRestored = false;
            isCauterized = isCauterized || cauterize;
            RefreshVisualState();
            return true;
        }

        public bool RestorePart()
        {
            if (bodyPartType == BodyPartType.Finger && finger != null)
            {
                finger.Restore();
                return true;
            }

            if (!isMissing)
            {
                return false;
            }

            isMissing = false;
            isTemporaryRestored = isCauterized;
            RefreshVisualState();
            return true;
        }

        public bool CauterizePart()
        {
            if (bodyPartType == BodyPartType.Finger && finger != null)
            {
                finger.Cauterize();
                return true;
            }

            if (!isMissing)
            {
                return false;
            }

            isCauterized = true;
            return true;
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
        }

        private void RefreshVisualState()
        {
            bool visible = !isMissing;
            for (int i = 0; i < visualRenderers.Length; i++)
            {
                if (visualRenderers[i] != null)
                {
                    visualRenderers[i].enabled = visible;
                }
            }
        }

#if UNITY_EDITOR
        public void EditorConfigure(
            CombatantBody configuredOwner,
            BodyPartType configuredType,
            ZombieFinger configuredFinger,
            ItemUseController configuredUseController,
            Renderer[] configuredRenderers)
        {
            owner = configuredOwner;
            bodyPartType = configuredType;
            finger = configuredFinger;
            itemUseController = configuredUseController;
            visualRenderers = configuredRenderers;
        }
#endif
    }
}
