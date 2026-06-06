namespace RPSZombie.Core
{
    public enum GestureType
    {
        Rock,
        Paper,
        Scissors,
        Invalid
    }

    public enum FingerId
    {
        Thumb = 0,
        Index = 1,
        Middle = 2,
        Ring = 3,
        Pinky = 4
    }

    public enum FingerPose
    {
        Extended,
        Closed,
        Ambiguous,
        Missing
    }

    public enum RoundPhase
    {
        Preparation,
        Lock,
        Reveal,
        Resolution,
        Reward
    }

    public enum RoundOutcome
    {
        Draw,
        PlayerWin,
        EnemyWin,
        Invalid
    }

    public enum ItemId
    {
        Eye,
        ParalyzingSyringe,
        Organ,
        Spoon,
        Pliers,
        Finger,
        Blowtorch
    }

    public enum UseTargetType
    {
        None,
        Self,
        Enemy,
        EnemyHand,
        EnemyEye,
        EnemyFinger,
        Wound
    }

    public enum BodyPartType
    {
        Eye,
        Finger
    }

    public enum CombatantSide
    {
        Player,
        Enemy
    }

    public enum AudioCue
    {
        FingerBend,
        WristRotate,
        GestureLock,
        ItemUse,
        RoundReveal,
        Win,
        Lose,
        OrganDamage,
        FingerRemoval,
        EyeRemoval,
        BlowtorchUse
    }
}
