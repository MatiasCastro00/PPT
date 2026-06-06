using System;
using System.Linq;
using RPSZombie.Core;
using RPSZombie.Hands;
using RPSZombie.Rounds;
using UnityEngine;

namespace RPSZombie.Items
{
    public sealed class CombatantBody : MonoBehaviour, IHandModifier
    {
        [SerializeField] private CombatantSide side;
        [SerializeField] private ZombieHand hand;
        [SerializeField] private PlayerVitals vitals;
        [SerializeField] private BodyPartSlot[] bodyParts = Array.Empty<BodyPartSlot>();

        public CombatantSide Side => side;
        public ZombieHand Hand => hand;
        public PlayerVitals Vitals => vitals;

        public bool RemoveFirstFinger(bool cauterize)
        {
            return hand != null && hand.RemoveFirstAvailableFinger(cauterize);
        }

        public bool RestoreFirstFinger()
        {
            return hand != null && hand.RestoreFirstMissingFinger();
        }

        public bool CauterizeFirstFinger()
        {
            return hand != null && hand.CauterizeFirstMissingFinger();
        }

        public bool RemoveFirstEye(bool cauterize)
        {
            BodyPartSlot eye = bodyParts.FirstOrDefault(part =>
                part != null && part.BodyPartType == BodyPartType.Eye && !part.IsMissing);

            return eye != null && eye.RemovePart(cauterize);
        }

        public bool CauterizeFirstWound()
        {
            BodyPartSlot wound = bodyParts.FirstOrDefault(part =>
                part != null && part.IsMissing && !part.IsCauterized);

            if (wound != null)
            {
                return wound.CauterizePart();
            }

            return CauterizeFirstFinger();
        }

        public void DecayTemporaryRestores()
        {
            if (hand != null)
            {
                hand.DecayTemporaryRestores();
            }

            for (int i = 0; i < bodyParts.Length; i++)
            {
                if (bodyParts[i] != null)
                {
                    bodyParts[i].DecayTemporaryRestore();
                }
            }
        }

#if UNITY_EDITOR
        public void EditorConfigure(
            CombatantSide configuredSide,
            ZombieHand configuredHand,
            PlayerVitals configuredVitals,
            BodyPartSlot[] configuredBodyParts)
        {
            side = configuredSide;
            hand = configuredHand;
            vitals = configuredVitals;
            bodyParts = configuredBodyParts;
        }
#endif
    }
}
