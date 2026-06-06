using RPSZombie.Core;
using RPSZombie.Gestures;
using RPSZombie.Items;
using RPSZombie.Rounds;
using RPSZombie.Vision;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RPSZombie.UI
{
    public sealed class RoundUIView : MonoBehaviour
    {
        [SerializeField] private RoundController roundController;
        [SerializeField] private VisionController visionController;
        [SerializeField] private ItemUseController itemUseController;
        [SerializeField] private TMP_Text phaseText;
        [SerializeField] private TMP_Text playerGestureText;
        [SerializeField] private TMP_Text enemyGestureText;
        [SerializeField] private TMP_Text itemText;
        [SerializeField] private Button advanceButton;
        [SerializeField] private TMP_Text advanceButtonLabel;

        private GestureEvaluation playerEvaluation;
        private GestureEvaluation enemyEvaluation;

        private void OnEnable()
        {
            if (roundController != null)
            {
                roundController.PhaseChanged += HandlePhaseChanged;
                roundController.GesturesChanged += HandleGesturesChanged;
            }

            if (visionController != null)
            {
                visionController.EnemyVisibilityChanged += HandleVisionChanged;
            }

            if (itemUseController != null)
            {
                itemUseController.SelectionChanged += HandleSelectionChanged;
                itemUseController.MessageChanged += HandleItemMessage;
            }

            if (advanceButton != null)
            {
                advanceButton.onClick.AddListener(Advance);
            }
        }

        private void OnDisable()
        {
            if (roundController != null)
            {
                roundController.PhaseChanged -= HandlePhaseChanged;
                roundController.GesturesChanged -= HandleGesturesChanged;
            }

            if (visionController != null)
            {
                visionController.EnemyVisibilityChanged -= HandleVisionChanged;
            }

            if (itemUseController != null)
            {
                itemUseController.SelectionChanged -= HandleSelectionChanged;
                itemUseController.MessageChanged -= HandleItemMessage;
            }

            if (advanceButton != null)
            {
                advanceButton.onClick.RemoveListener(Advance);
            }
        }

        private void Advance()
        {
            roundController?.AdvanceFromUi();
        }

        private void HandlePhaseChanged(RoundPhase phase)
        {
            if (phaseText != null)
            {
                phaseText.text = "Phase: " + phase;
            }

            if (advanceButtonLabel != null)
            {
                advanceButtonLabel.text = GetAdvanceLabel(phase);
            }

            RefreshGestureTexts();
        }

        private void HandleGesturesChanged(GestureEvaluation player, GestureEvaluation enemy)
        {
            playerEvaluation = player;
            enemyEvaluation = enemy;
            RefreshGestureTexts();
        }

        private void HandleVisionChanged(bool visible)
        {
            RefreshGestureTexts();
        }

        private void HandleSelectionChanged(ItemSlot slot)
        {
            if (itemText != null)
            {
                itemText.text = slot == null ? "Item: none" : "Item: " + slot.ItemDefinition.DisplayName;
            }
        }

        private void HandleItemMessage(string message)
        {
            if (itemText != null)
            {
                itemText.text = message;
            }
        }

        private void RefreshGestureTexts()
        {
            if (playerGestureText != null)
            {
                playerGestureText.text = "Player: " + playerEvaluation.Gesture + " (" + playerEvaluation.Reason + ")";
            }

            if (enemyGestureText != null)
            {
                bool showEnemy = visionController != null && visionController.HasEnemyVision;
                enemyGestureText.text = showEnemy ? "Enemy: " + enemyEvaluation.Gesture : "Enemy: hidden";
            }
        }

        private static string GetAdvanceLabel(RoundPhase phase)
        {
            switch (phase)
            {
                case RoundPhase.Preparation:
                    return "Lock";
                case RoundPhase.Resolution:
                    return "Reward";
                case RoundPhase.Reward:
                    return "Next";
                default:
                    return "...";
            }
        }

#if UNITY_EDITOR
        public void EditorConfigure(
            RoundController configuredRound,
            VisionController configuredVision,
            ItemUseController configuredItems,
            TMP_Text configuredPhase,
            TMP_Text configuredPlayerGesture,
            TMP_Text configuredEnemyGesture,
            TMP_Text configuredItem,
            Button configuredAdvance,
            TMP_Text configuredAdvanceLabel)
        {
            roundController = configuredRound;
            visionController = configuredVision;
            itemUseController = configuredItems;
            phaseText = configuredPhase;
            playerGestureText = configuredPlayerGesture;
            enemyGestureText = configuredEnemyGesture;
            itemText = configuredItem;
            advanceButton = configuredAdvance;
            advanceButtonLabel = configuredAdvanceLabel;
        }
#endif
    }
}
