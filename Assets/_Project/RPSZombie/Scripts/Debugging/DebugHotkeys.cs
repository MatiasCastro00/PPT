using RPSZombie.Core;
using RPSZombie.Hands;
using RPSZombie.Items;
using RPSZombie.Vision;
using UnityEngine;

namespace RPSZombie.Debugging
{
    public sealed class DebugHotkeys : MonoBehaviour
    {
        [SerializeField] private ZombieHand playerHand;
        [SerializeField] private CombatantBody enemyBody;
        [SerializeField] private CombatantBody playerBody;
        [SerializeField] private VisionController visionController;

        private void Update()
        {
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha1))
            {
                playerHand?.ApplyRock();
            }

            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha2))
            {
                playerHand?.ApplyPaper();
            }

            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha3))
            {
                playerHand?.ApplyScissors(FingerId.Index, FingerId.Middle);
            }

            if (UnityEngine.Input.GetKeyDown(KeyCode.F5))
            {
                enemyBody?.RemoveFirstFinger(false);
            }

            if (UnityEngine.Input.GetKeyDown(KeyCode.F6))
            {
                playerBody?.RestoreFirstFinger();
            }

            if (UnityEngine.Input.GetKeyDown(KeyCode.F7))
            {
                visionController?.RevealEnemyForRound();
            }
        }

#if UNITY_EDITOR
        public void EditorConfigure(
            ZombieHand configuredPlayerHand,
            CombatantBody configuredEnemyBody,
            CombatantBody configuredPlayerBody,
            VisionController configuredVision)
        {
            playerHand = configuredPlayerHand;
            enemyBody = configuredEnemyBody;
            playerBody = configuredPlayerBody;
            visionController = configuredVision;
        }
#endif
    }
}
