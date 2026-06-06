using System;
using System.Collections.Generic;
using System.Linq;
using RPSZombie.Core;
using RPSZombie.Hands;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RPSZombie.Rounds
{
    public sealed class EnemyGestureBrain : MonoBehaviour
    {
        [SerializeField] private ZombieHand hand;
        [SerializeField] private bool preferAdaptiveScissors = true;

        public GestureType ChooseAndPose()
        {
            if (preferAdaptiveScissors && TryApplyAdaptiveScissors())
            {
                return GestureType.Scissors;
            }

            List<GestureType> validGestures = BuildValidGestureList();
            if (validGestures.Count == 0)
            {
                hand.ApplyRock();
                return GestureType.Rock;
            }

            GestureType chosen = validGestures[Random.Range(0, validGestures.Count)];
            Apply(chosen);
            return chosen;
        }

        private List<GestureType> BuildValidGestureList()
        {
            List<GestureType> gestures = new List<GestureType> { GestureType.Rock };
            int presentCount = hand.Fingers.Count(finger => finger != null && !finger.IsMissing);
            if (presentCount >= 3)
            {
                gestures.Add(GestureType.Paper);
            }

            if (FindScissorsPairs().Count > 0)
            {
                gestures.Add(GestureType.Scissors);
            }

            return gestures;
        }

        private void Apply(GestureType gesture)
        {
            switch (gesture)
            {
                case GestureType.Rock:
                    hand.ApplyRock();
                    break;
                case GestureType.Paper:
                    hand.ApplyPaper();
                    break;
                case GestureType.Scissors:
                    List<Tuple<FingerId, FingerId>> pairs = FindScissorsPairs();
                    Tuple<FingerId, FingerId> pair = pairs[Random.Range(0, pairs.Count)];
                    hand.ApplyScissors(pair.Item1, pair.Item2);
                    break;
            }
        }

        private bool TryApplyAdaptiveScissors()
        {
            List<Tuple<FingerId, FingerId>> pairs = FindScissorsPairs();
            if (pairs.Count == 0 || HasClassicScissorsPair(pairs))
            {
                return false;
            }

            Tuple<FingerId, FingerId> pair = pairs[Random.Range(0, pairs.Count)];
            hand.ApplyScissors(pair.Item1, pair.Item2);
            return true;
        }

        private List<Tuple<FingerId, FingerId>> FindScissorsPairs()
        {
            List<Tuple<FingerId, FingerId>> pairs = new List<Tuple<FingerId, FingerId>>();
            FingerId[] ordered = { FingerId.Index, FingerId.Middle, FingerId.Ring, FingerId.Pinky };

            for (int i = 0; i < ordered.Length - 1; i++)
            {
                ZombieFinger first = hand.GetFinger(ordered[i]);
                ZombieFinger second = hand.GetFinger(ordered[i + 1]);
                if (first != null && second != null && !first.IsMissing && !second.IsMissing)
                {
                    pairs.Add(new Tuple<FingerId, FingerId>(ordered[i], ordered[i + 1]));
                }
            }

            return pairs;
        }

        private static bool HasClassicScissorsPair(List<Tuple<FingerId, FingerId>> pairs)
        {
            for (int i = 0; i < pairs.Count; i++)
            {
                if (pairs[i].Item1 == FingerId.Index && pairs[i].Item2 == FingerId.Middle)
                {
                    return true;
                }
            }

            return false;
        }

#if UNITY_EDITOR
        public void EditorConfigure(ZombieHand configuredHand)
        {
            hand = configuredHand;
        }
#endif
    }
}
