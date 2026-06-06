using RPSZombie.Rounds;
using TMPro;
using UnityEngine;

namespace RPSZombie.UI
{
    public sealed class HealthOrgansView : MonoBehaviour
    {
        [SerializeField] private PlayerVitals playerVitals;
        [SerializeField] private PlayerVitals enemyVitals;
        [SerializeField] private TMP_Text playerText;
        [SerializeField] private TMP_Text enemyText;

        private void OnEnable()
        {
            if (playerVitals != null)
            {
                playerVitals.Changed += HandleVitalsChanged;
            }

            if (enemyVitals != null)
            {
                enemyVitals.Changed += HandleVitalsChanged;
            }

            Refresh();
        }

        private void OnDisable()
        {
            if (playerVitals != null)
            {
                playerVitals.Changed -= HandleVitalsChanged;
            }

            if (enemyVitals != null)
            {
                enemyVitals.Changed -= HandleVitalsChanged;
            }
        }

        private void HandleVitalsChanged(PlayerVitals vitals)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (playerText != null && playerVitals != null)
            {
                playerText.text = "Organs: " + playerVitals.CurrentOrgans + "/" + playerVitals.MaxOrgans;
            }

            if (enemyText != null && enemyVitals != null)
            {
                enemyText.text = "Enemy organs: " + enemyVitals.CurrentOrgans + "/" + enemyVitals.MaxOrgans;
            }
        }

#if UNITY_EDITOR
        public void EditorConfigure(
            PlayerVitals configuredPlayer,
            PlayerVitals configuredEnemy,
            TMP_Text configuredPlayerText,
            TMP_Text configuredEnemyText)
        {
            playerVitals = configuredPlayer;
            enemyVitals = configuredEnemy;
            playerText = configuredPlayerText;
            enemyText = configuredEnemyText;
        }
#endif
    }
}
