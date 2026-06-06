using RPSZombie.Core;
using UnityEngine;

namespace RPSZombie.Items.Effects
{
    [CreateAssetMenu(menuName = "RPS Zombie/Items/Effects/Pliers Remove Finger")]
    public sealed class PliersRemoveFingerEffect : ItemEffectAsset
    {
        public override bool Apply(ItemUseContext context, ITargetable target)
        {
            bool removed = target != null &&
                target.BodyPartType == BodyPartType.Finger &&
                !target.IsMissing &&
                target.RemovePart(false);

            if (!removed && context?.EnemyBody != null)
            {
                removed = context.EnemyBody.RemoveFirstFinger(false);
            }

            if (removed)
            {
                context?.Audio?.Play(AudioCue.FingerRemoval);
            }

            return removed;
        }
    }
}
