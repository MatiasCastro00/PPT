using UnityEngine;

namespace RPSZombie.Items
{
    public abstract class ItemEffectAsset : ScriptableObject, IItemEffect
    {
        public abstract bool Apply(ItemUseContext context, ITargetable target);
    }
}
