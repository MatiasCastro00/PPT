using RPSZombie.Core;
using UnityEngine;

namespace RPSZombie.Items
{
    [CreateAssetMenu(menuName = "RPS Zombie/Items/Item Definition")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] private ItemId itemId;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;
        [SerializeField, TextArea] private string description;
        [SerializeField] private UseTargetType useTargetType;
        [SerializeField] private ItemEffectAsset effect;

        public ItemId ItemId => itemId;
        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public string Description => description;
        public UseTargetType UseTargetType => useTargetType;
        public ItemEffectAsset Effect => effect;

        public bool CanTarget(ITargetable target)
        {
            switch (useTargetType)
            {
                case UseTargetType.None:
                case UseTargetType.Self:
                    return target == null;
                case UseTargetType.Enemy:
                    return target != null && target.Side == CombatantSide.Enemy;
                case UseTargetType.EnemyHand:
                    return target != null && target.Side == CombatantSide.Enemy && target.Hand != null;
                case UseTargetType.EnemyEye:
                    return target != null && target.Side == CombatantSide.Enemy && target.BodyPartType == BodyPartType.Eye;
                case UseTargetType.EnemyFinger:
                    return target != null && target.Side == CombatantSide.Enemy && target.BodyPartType == BodyPartType.Finger && !target.IsMissing;
                case UseTargetType.Wound:
                    return target != null && target.IsMissing;
                default:
                    return false;
            }
        }

#if UNITY_EDITOR
        public void EditorConfigure(
            ItemId id,
            string configuredName,
            string configuredDescription,
            UseTargetType targetType,
            ItemEffectAsset configuredEffect)
        {
            itemId = id;
            displayName = configuredName;
            description = configuredDescription;
            useTargetType = targetType;
            effect = configuredEffect;
        }
#endif
    }
}
