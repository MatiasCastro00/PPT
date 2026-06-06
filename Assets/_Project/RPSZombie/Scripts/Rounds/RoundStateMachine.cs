using System;
using RPSZombie.Core;

namespace RPSZombie.Rounds
{
    public sealed class RoundStateMachine
    {
        public event Action<RoundPhase> PhaseChanged;

        public RoundPhase Phase { get; private set; } = RoundPhase.Preparation;

        public void Force(RoundPhase phase)
        {
            if (Phase == phase)
            {
                return;
            }

            Phase = phase;
            PhaseChanged?.Invoke(Phase);
        }
    }
}
