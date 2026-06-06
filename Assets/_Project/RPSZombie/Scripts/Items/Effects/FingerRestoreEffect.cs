using RPSZombie.Core;
using UnityEngine;

namespace RPSZombie.Items.Effects
{
    [CreateAssetMenu(menuName = "RPS Zombie/Items/Effects/Finger Restore")]
    public sealed class FingerRestoreEffect : ItemEffectAsset
    {
        public override bool Apply(ItemUseContext context, ITargetable target)
        {
            if (target != null && target.BodyPartType == BodyPartType.Finger && target.IsMissing)
            {
                return target.RestorePart();
            }

            return context?.PlayerBody != null && context.PlayerBody.RestoreFirstFinger();
        }
    }
}
