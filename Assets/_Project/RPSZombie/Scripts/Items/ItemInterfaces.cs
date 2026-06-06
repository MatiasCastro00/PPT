using RPSZombie.Core;
using RPSZombie.Hands;

namespace RPSZombie.Items
{
    public interface IItemEffect
    {
        bool Apply(ItemUseContext context, ITargetable target);
    }

    public interface ITargetable
    {
        CombatantSide Side { get; }
        BodyPartType BodyPartType { get; }
        ZombieHand Hand { get; }
        ZombieFinger Finger { get; }
        bool IsMissing { get; }
        bool IsCauterized { get; }
        bool RemovePart(bool cauterize);
        bool RestorePart();
        bool CauterizePart();
    }

    public interface IHandModifier
    {
        bool RemoveFirstFinger(bool cauterize);
        bool RestoreFirstFinger();
        bool CauterizeFirstFinger();
    }

    public interface IVisionModifier
    {
        void RevealEnemyForRound();
        void SetRoundReveal(bool reveal);
    }
}
