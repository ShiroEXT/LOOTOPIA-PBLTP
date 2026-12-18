using System;
using System.Collections.Generic;

namespace Lootopia
{
    public class InventorySystem
    {
        private readonly Dictionary<ItemId, int> counts = new Dictionary<ItemId, int>();

        public event Action OnInventoryChanged;

        public InventorySystem()
        {
            foreach (var id in LootopiaCatalog.AllItems)
            {
                counts[id] = 0;
            }
        }

        public int GetQuantity(ItemId id)
        {
            return counts.TryGetValue(id, out int qty) ? qty : 0;
        }

        public int GetTotalItemCount()
        {
            int sum = 0;
            foreach (var kv in counts) sum += kv.Value;
            return sum;
        }

        public bool AddItem(ItemId id, int amount)
        {
            if (amount <= 0) return false;
            counts[id] = GetQuantity(id) + amount;
            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool RemoveItem(ItemId id, int amount)
        {
            if (amount <= 0) return false;
            int current = GetQuantity(id);
            if (current < amount) return false;
            counts[id] = current - amount;
            OnInventoryChanged?.Invoke();
            return true;
        }

        public float GetTotalSellValue()
        {
            float total = 0f;
            foreach (var id in LootopiaCatalog.AllItems)
            {
                total += GetQuantity(id) * LootopiaCatalog.GetItem(id).BaseSellPrice;
            }
            return total;
        }

        public void Reset()
        {
            foreach (var id in LootopiaCatalog.AllItems)
            {
                counts[id] = 0;
            }
            OnInventoryChanged?.Invoke();
        }
    }
}
