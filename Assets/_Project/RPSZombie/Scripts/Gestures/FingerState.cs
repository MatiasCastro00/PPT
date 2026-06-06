using RPSZombie.Core;

namespace RPSZombie.Gestures
{
    public readonly struct FingerState
    {
        public FingerState(
            FingerId id,
            FingerPose pose,
            bool isCauterized,
            bool isTemporaryRestored,
            float curl01)
        {
            Id = id;
            Pose = pose;
            IsCauterized = isCauterized;
            IsTemporaryRestored = isTemporaryRestored;
            Curl01 = curl01;
        }

        public FingerId Id { get; }
        public FingerPose Pose { get; }
        public bool IsCauterized { get; }
        public bool IsTemporaryRestored { get; }
        public float Curl01 { get; }
        public bool IsMissing => Pose == FingerPose.Missing;
        public bool IsExtended => Pose == FingerPose.Extended;
        public bool IsClosed => Pose == FingerPose.Closed;
    }
}
