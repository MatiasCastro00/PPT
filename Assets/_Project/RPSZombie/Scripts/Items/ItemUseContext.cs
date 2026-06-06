using RPSZombie.Audio;
using RPSZombie.Rounds;
using RPSZombie.Vision;

namespace RPSZombie.Items
{
    public sealed class ItemUseContext
    {
        public ItemUseContext(
            CombatantBody playerBody,
            CombatantBody enemyBody,
            RoundController round,
            VisionController vision,
            GameAudioBus audio)
        {
            PlayerBody = playerBody;
            EnemyBody = enemyBody;
            Round = round;
            Vision = vision;
            Audio = audio;
        }

        public CombatantBody PlayerBody { get; }
        public CombatantBody EnemyBody { get; }
        public RoundController Round { get; }
        public VisionController Vision { get; }
        public GameAudioBus Audio { get; }
    }
}
