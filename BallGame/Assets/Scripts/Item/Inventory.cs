using System;
using UnityEngine;

[Serializable]
public class InventorySlot
{
    public ItemData item;
    public int amount;

    public bool IsEmpty =>
        item == null || amount <= 0;

    public void Clear()
    {
        item = null;
        amount = 0;
    }
}

public class Inventory : MonoBehaviour
{
    [Header("ÀÎº¥Åä¸® ¼³Á¤")]
    [SerializeField, Min(1)]
    private int capacity = 20;

    [SerializeField]
    private InventorySlot[] slots;

    public int Capacity => slots.Length;

    public event Action OnChanged;

    public event Action<ItemData, int> OnItemAdded;

    private void Awake()
    {
        slots = new InventorySlot[capacity];

        for (int i = 0; i < capacity; i++)
        {
            slots[i] = new InventorySlot();
        }
    }

    public InventorySlot GetSlot(int index)
    {
        if (index < 0 || index >= Capacity)
            return null;

        return slots[index];
    }

    public int AddItem(ItemData item, int amount)
    {
        if (item == null || amount <= 0)
            return 0;

        int remaining = amount;
        int maxStack = Mathf.Max(1, item.maxStack);

        foreach (InventorySlot slot in slots)
        {
            if (slot.IsEmpty || slot.item != item)
                continue;

            int available = Mathf.Max(
                0,
                maxStack - slot.amount
            );

            int added = Mathf.Min(
                available,
                remaining
            );

            slot.amount += added;
            remaining -= added;

            if (remaining <= 0)
                break;
        }

        foreach (InventorySlot slot in slots)
        {
            if (remaining <= 0)
                break;

            if (!slot.IsEmpty)
                continue;

            int added = Mathf.Min(
                maxStack,
                remaining
            );

            slot.item = item;
            slot.amount = added;

            remaining -= added;
        }

        int totalAdded = amount - remaining;

        if (totalAdded > 0)
        {
            OnChanged?.Invoke();

            OnItemAdded?.Invoke(
                item,
                totalAdded
            );

            Debug.Log(
                $"{item.itemName} {totalAdded}°³ È¹µæ"
            );
        }

        return totalAdded;
    }

    public bool RemoveItem(int index, int amount)
    {
        InventorySlot slot = GetSlot(index);

        if (slot == null ||
            slot.IsEmpty ||
            amount <= 0 ||
            slot.amount < amount)
        {
            return false;
        }

        slot.amount -= amount;

        if (slot.amount <= 0)
        {
            slot.Clear();
        }

        OnChanged?.Invoke();

        return true;
    }

    public int GetItemCount(ItemData item)
    {
        if (item == null)
            return 0;

        int count = 0;

        foreach (InventorySlot slot in slots)
        {
            if (!slot.IsEmpty &&
                slot.item == item)
            {
                count += slot.amount;
            }
        }

        return count;
    }

    public bool HasItem(
        ItemData item,
        int amount = 1
    )
    {
        return amount > 0 &&
               GetItemCount(item) >= amount;
    }

    public int GetUsedSlotCount()
    {
        int count = 0;

        foreach (InventorySlot slot in slots)
        {
            if (!slot.IsEmpty)
                count++;
        }

        return count;
    }
}