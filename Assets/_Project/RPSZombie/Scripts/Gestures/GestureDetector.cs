using System;
using System.Collections.Generic;
using System.Linq;
using RPSZombie.Core;

namespace RPSZombie.Gestures
{
    public sealed class GestureDetector : IGestureDetector
    {
        public GestureEvaluation Evaluate(IEnumerable<FingerState> fingers)
        {
            if (fingers == null)
            {
                return new GestureEvaluation(GestureType.Invalid, "No hand data.");
            }

            List<FingerState> states = fingers.ToList();
            if (states.Count == 0)
            {
                return new GestureEvaluation(GestureType.Invalid, "No fingers configured.");
            }

            List<FingerState> present = states.Where(finger => !finger.IsMissing).ToList();
            if (present.Any(finger => finger.Pose == FingerPose.Ambiguous))
            {
                return new GestureEvaluation(GestureType.Invalid, "Ambiguous curl: finish extending or closing each present finger.");
            }

            List<GestureType> matches = new List<GestureType>(3);

            if (present.All(finger => finger.IsClosed))
            {
                matches.Add(GestureType.Rock);
            }

            int extendedCount = present.Count(finger => finger.IsExtended);
            if (extendedCount >= 3)
            {
                matches.Add(GestureType.Paper);
            }

            List<FingerId> nonThumbExtended = present
                .Where(finger => finger.Id != FingerId.Thumb && finger.IsExtended)
                .Select(finger => finger.Id)
                .OrderBy(id => id)
                .ToList();

            if (nonThumbExtended.Count == 2 && AreConsecutive(nonThumbExtended[0], nonThumbExtended[1]))
            {
                matches.Add(GestureType.Scissors);
            }

            if (matches.Count == 1)
            {
                return new GestureEvaluation(matches[0], "Gesture accepted.");
            }

            if (matches.Count > 1)
            {
                return new GestureEvaluation(
                    GestureType.Invalid,
                    "Ambiguous gesture: " + string.Join(" / ", matches));
            }

            return new GestureEvaluation(GestureType.Invalid, "No valid rock, paper, or scissors shape.");
        }

        private static bool AreConsecutive(FingerId first, FingerId second)
        {
            return Math.Abs((int)second - (int)first) == 1;
        }
    }
}
