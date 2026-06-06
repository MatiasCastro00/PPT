using UnityEngine;

namespace RPSZombie.Items.Effects
{
    [CreateAssetMenu(menuName = "RPS Zombie/Items/Effects/Organ")]
    public sealed class OrganEffect : ItemEffectAsset
    {
        public override bool Apply(ItemUseContext context, ITargetable target)
        {
            if (context?.PlayerBody?.Vitals == null)
            {
                return false;
            }

            context.PlayerBody.Vitals.Heal(1);
            return true;
        }
    }
}
