using System;
using UnityEngine;

namespace RPSZombie.Rounds
{
    public sealed class PlayerVitals : MonoBehaviour
    {
        [SerializeField] private int maxOrgans = 3;
        [SerializeField] private int currentOrgans = 3;

        public event Action<PlayerVitals> Changed;

        public int MaxOrgans => maxOrgans;
        public int CurrentOrgans => currentOrgans;
        public bool IsDead => currentOrgans <= 0;

        private void Awake()
        {
            currentOrgans = Mathf.Clamp(currentOrgans, 0, maxOrgans);
        }

        public void Damage(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            currentOrgans = Mathf.Max(0, currentOrgans - amount);
            Changed?.Invoke(this);
        }

        public void Heal(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            currentOrgans = Mathf.Min(maxOrgans, currentOrgans + amount);
            Changed?.Invoke(this);
        }

#if UNITY_EDITOR
        public void EditorConfigure(int configuredMax, int configuredCurrent)
        {
            maxOrgans = configuredMax;
            currentOrgans = configuredCurrent;
        }
#endif
    }
}
