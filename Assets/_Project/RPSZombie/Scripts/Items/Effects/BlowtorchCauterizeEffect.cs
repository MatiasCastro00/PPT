using RPSZombie.Core;
using UnityEngine;

namespace RPSZombie.Items.Effects
{
    [CreateAssetMenu(menuName = "RPS Zombie/Items/Effects/Blowtorch Cauterize")]
    public sealed class BlowtorchCauterizeEffect : ItemEffectAsset
    {
        public override bool Apply(ItemUseContext context, ITargetable target)
        {
            bool cauterized = target != null && target.IsMissing && target.CauterizePart();
            if (!cauterized && context?.EnemyBody != null)
            {
                cauterized = context.EnemyBody.CauterizeFirstWound();
            }

            if (cauterized)
            {
                context?.Audio?.Play(AudioCue.BlowtorchUse);
            }

            return cauterized;
        }
    }
}
