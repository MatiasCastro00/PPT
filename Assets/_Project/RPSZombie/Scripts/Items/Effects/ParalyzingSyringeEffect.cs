using UnityEngine;

namespace RPSZombie.Items.Effects
{
    [CreateAssetMenu(menuName = "RPS Zombie/Items/Effects/Paralyzing Syringe")]
    public sealed class ParalyzingSyringeEffect : ItemEffectAsset
    {
        public override bool Apply(ItemUseContext context, ITargetable target)
        {
            if (context?.Round == null)
            {
                return false;
            }

            context.Round.LockEnemyHandImmediately();
            return true;
        }
    }
}
