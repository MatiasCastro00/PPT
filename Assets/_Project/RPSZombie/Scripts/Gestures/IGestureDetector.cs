using System.Collections.Generic;

namespace RPSZombie.Gestures
{
    public interface IGestureDetector
    {
        GestureEvaluation Evaluate(IEnumerable<FingerState> fingers);
    }
}
