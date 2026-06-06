using RPSZombie.Core;
using RPSZombie.Rounds;
using TMPro;
using UnityEngine;

namespace RPSZombie.UI
{
    public sealed class ResultUIView : MonoBehaviour
    {
        [SerializeField] private RoundController roundController;
        [SerializeField] private TMP_Text resultText;

        private void OnEnable()
        {
            if (roundController != null)
            {
                roundController.RoundResolved += HandleRoundResolved;
            }
        }

        private void OnDisable()
        {
            if (roundController != null)
            {
                roundController.RoundResolved -= HandleRoundResolved;
            }
        }

        private void HandleRoundResolved(RoundOutcome outcome, string message)
        {
            if (resultText != null)
            {
                resultText.text = string.IsNullOrWhiteSpace(message) ? string.Empty : outcome + ": " + message;
            }
        }

#if UNITY_EDITOR
        public void EditorConfigure(RoundController configuredRound, TMP_Text configuredText)
        {
            roundController = configuredRound;
            resultText = configuredText;
        }
#endif
    }
}
