using System.Text;
using RPSZombie.Gestures;
using RPSZombie.Hands;
using TMPro;
using UnityEngine;

namespace RPSZombie.UI
{
    public sealed class GestureDebugView : MonoBehaviour
    {
        [SerializeField] private ZombieHand hand;
        [SerializeField] private TMP_Text debugText;

        private readonly GestureDetector detector = new GestureDetector();
        private readonly StringBuilder builder = new StringBuilder(256);

        private void Update()
        {
            if (hand == null || debugText == null)
            {
                return;
            }

            GestureEvaluation evaluation = detector.Evaluate(hand.BuildSnapshot());
            builder.Clear();
            builder.Append("Debug gesture: ");
            builder.Append(evaluation.Gesture);
            builder.AppendLine();
            builder.AppendLine(evaluation.Reason);

            foreach (FingerState finger in hand.BuildSnapshot())
            {
                builder.Append(finger.Id);
                builder.Append(": ");
                builder.Append(finger.Pose);
                builder.Append(" curl=");
                builder.Append(finger.Curl01.ToString("0.00"));
                if (finger.IsCauterized)
                {
                    builder.Append(" cauterized");
                }

                if (finger.IsTemporaryRestored)
                {
                    builder.Append(" temporary");
                }

                builder.AppendLine();
            }

            debugText.text = builder.ToString();
        }

#if UNITY_EDITOR
        public void EditorConfigure(ZombieHand configuredHand, TMP_Text configuredText)
        {
            hand = configuredHand;
            debugText = configuredText;
        }
#endif
    }
}
