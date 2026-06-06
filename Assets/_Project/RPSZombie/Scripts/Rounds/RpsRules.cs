using RPSZombie.Core;

namespace RPSZombie.Rounds
{
    public sealed class RpsRules
    {
        public RoundOutcome Resolve(GestureType playerGesture, GestureType enemyGesture)
        {
            if (playerGesture == GestureType.Invalid || enemyGesture == GestureType.Invalid)
            {
                return RoundOutcome.Invalid;
            }

            if (playerGesture == enemyGesture)
            {
                return RoundOutcome.Draw;
            }

            bool playerWins =
                playerGesture == GestureType.Rock && enemyGesture == GestureType.Scissors ||
                playerGesture == GestureType.Paper && enemyGesture == GestureType.Rock ||
                playerGesture == GestureType.Scissors && enemyGesture == GestureType.Paper;

            return playerWins ? RoundOutcome.PlayerWin : RoundOutcome.EnemyWin;
        }
    }
}
