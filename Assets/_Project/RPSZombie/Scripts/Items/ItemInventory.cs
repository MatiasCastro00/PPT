using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPSZombie.Items
{
    public sealed class ItemInventory : MonoBehaviour
    {
        [SerializeField] private ItemSlot[] slots = Array.Empty<ItemSlot>();

        public IReadOnlyList<ItemSlot> Slots => slots;

        public void RefillConsumedSlots()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && slots[i].IsConsumed)
                {
                    slots[i].Refill();
                }
            }
        }

#if UNITY_EDITOR
        public void EditorConfigure(ItemSlot[] configuredSlots)
        {
            slots = configuredSlots;
        }
#endif
    }
}
