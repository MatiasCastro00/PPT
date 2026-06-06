using RPSZombie.Core;
using UnityEngine;

namespace RPSZombie.Items.Effects
{
    [CreateAssetMenu(menuName = "RPS Zombie/Items/Effects/Spoon Remove Eye")]
    public sealed class SpoonRemoveEyeEffect : ItemEffectAsset
    {
        public override bool Apply(ItemUseContext context, ITargetable target)
        {
            bool removed = target != null &&
                target.BodyPartType == BodyPartType.Eye &&
                target.RemovePart(false);

            if (!removed && context?.EnemyBody != null)
            {
                removed = context.EnemyBody.RemoveFirstEye(false);
            }

            if (removed)
            {
                context?.Audio?.Play(AudioCue.EyeRemoval);
            }

            return removed;
        }
    }
}
