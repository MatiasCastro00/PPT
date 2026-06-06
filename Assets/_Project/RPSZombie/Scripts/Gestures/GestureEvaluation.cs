using RPSZombie.Core;

namespace RPSZombie.Gestures
{
    public readonly struct GestureEvaluation
    {
        public GestureEvaluation(GestureType gesture, string reason)
        {
            Gesture = gesture;
            Reason = reason;
        }

        public GestureType Gesture { get; }
        public string Reason { get; }
        public bool IsValid => Gesture != GestureType.Invalid;
    }
}
