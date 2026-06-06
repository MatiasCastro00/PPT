using System;
using RPSZombie.Audio;
using RPSZombie.Core;
using RPSZombie.Rounds;
using RPSZombie.Vision;
using UnityEngine;

namespace RPSZombie.Items
{
    public sealed class ItemUseController : MonoBehaviour
    {
        [SerializeField] private CombatantBody playerBody;
        [SerializeField] private CombatantBody enemyBody;
        [SerializeField] private RoundController roundController;
        [SerializeField] private VisionController visionController;
        [SerializeField] private GameAudioBus audioBus;

        private ItemSlot selectedSlot;

        public event Action<ItemSlot> SelectionChanged;
        public event Action<string> MessageChanged;

        public ItemSlot SelectedSlot => selectedSlot;

        private void OnEnable()
        {
            if (roundController != null)
            {
                roundController.PhaseChanged += HandlePhaseChanged;
            }
        }

        private void OnDisable()
        {
            if (roundController != null)
            {
                roundController.PhaseChanged -= HandlePhaseChanged;
            }
        }

        public void SelectSlot(ItemSlot slot)
        {
            if (slot == null || slot.IsConsumed || slot.ItemDefinition == null)
            {
                return;
            }

            if (roundController != null && !roundController.CanUseItems)
            {
                MessageChanged?.Invoke("Items can only be used while preparing the hand.");
                return;
            }

            SetSelected(slot);

            if (slot.ItemDefinition.UseTargetType == UseTargetType.None ||
                slot.ItemDefinition.UseTargetType == UseTargetType.Self)
            {
                UseSlot(slot, null);
            }
            else
            {
                visionController?.SetTargetingPreview(NeedsEnemyTargetPreview(slot.ItemDefinition.UseTargetType));
                MessageChanged?.Invoke("Selected: " + slot.ItemDefinition.DisplayName);
            }
        }

        public void UseSelectedOn(ITargetable target)
        {
            if (selectedSlot == null || selectedSlot.ItemDefinition == null)
            {
                MessageChanged?.Invoke("No item selected.");
                return;
            }

            if (!selectedSlot.ItemDefinition.CanTarget(target))
            {
                MessageChanged?.Invoke("That target will not take this item.");
                return;
            }

            UseSlot(selectedSlot, target);
        }

        private void UseSlot(ItemSlot slot, ITargetable target)
        {
            ItemUseContext context = new ItemUseContext(
                playerBody,
                enemyBody,
                roundController,
                visionController,
                audioBus);

            bool used = slot.ItemDefinition.Effect != null && slot.ItemDefinition.Effect.Apply(context, target);
            if (!used)
            {
                MessageChanged?.Invoke("The item has no useful target.");
                return;
            }

            audioBus?.Play(AudioCue.ItemUse);
            slot.Consume();
            SetSelected(null);
            MessageChanged?.Invoke("Used: " + slot.ItemDefinition.DisplayName);
        }

        private void SetSelected(ItemSlot slot)
        {
            if (selectedSlot != null)
            {
                selectedSlot.SetSelected(false);
            }

            selectedSlot = slot;

            if (selectedSlot != null)
            {
                selectedSlot.SetSelected(true);
            }

            visionController?.SetTargetingPreview(
                selectedSlot != null &&
                selectedSlot.ItemDefinition != null &&
                NeedsEnemyTargetPreview(selectedSlot.ItemDefinition.UseTargetType));

            SelectionChanged?.Invoke(selectedSlot);
        }

        private void HandlePhaseChanged(RoundPhase phase)
        {
            if (roundController != null && !roundController.CanUseItems)
            {
                SetSelected(null);
            }
        }

        private static bool NeedsEnemyTargetPreview(UseTargetType targetType)
        {
            switch (targetType)
            {
                case UseTargetType.Enemy:
                case UseTargetType.EnemyHand:
                case UseTargetType.EnemyEye:
                case UseTargetType.EnemyFinger:
                case UseTargetType.Wound:
                    return true;
                default:
                    return false;
            }
        }

#if UNITY_EDITOR
        public void EditorConfigure(
            CombatantBody configuredPlayerBody,
            CombatantBody configuredEnemyBody,
            RoundController configuredRound,
            VisionController configuredVision,
            GameAudioBus configuredAudio)
        {
            playerBody = configuredPlayerBody;
            enemyBody = configuredEnemyBody;
            roundController = configuredRound;
            visionController = configuredVision;
            audioBus = configuredAudio;

            if (roundController != null)
            {
                roundController.PhaseChanged -= HandlePhaseChanged;
                roundController.PhaseChanged += HandlePhaseChanged;
            }
        }
#endif
    }
}
