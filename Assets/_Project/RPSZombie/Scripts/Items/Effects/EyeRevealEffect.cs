using UnityEngine;

namespace RPSZombie.Items.Effects
{
    [CreateAssetMenu(menuName = "RPS Zombie/Items/Effects/Eye Reveal")]
    public sealed class EyeRevealEffect : ItemEffectAsset
    {
        public override bool Apply(ItemUseContext context, ITargetable target)
        {
            if (context?.Vision == null)
            {
                return false;
            }

            context.Vision.RevealEnemyForRound();
            return true;
        }
    }
}
