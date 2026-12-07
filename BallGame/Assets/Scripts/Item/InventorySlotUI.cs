using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InventorySlotUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text amountText;
    [SerializeField] private Button button;
    [SerializeField] private GameObject selectionFrame;

    public void Bind(
        int index,
        Action<int> onClick
    )
    {
        button.onClick.RemoveAllListeners();

        button.onClick.AddListener(
            () => onClick?.Invoke(index)
        );
    }

    public void Refresh(
        InventorySlot slot,
        bool selected
    )
    {
        bool hasItem =
            slot != null && !slot.IsEmpty;

        icon.enabled = hasItem;

        if (hasItem)
        {
            icon.sprite = slot.item.icon;

            amountText.text =
                slot.amount > 1
                ? slot.amount.ToString()
                : "";
        }
        else
        {
            icon.sprite = null;
            amountText.text = "";
        }

        if (selectionFrame != null)
        {
            selectionFrame.SetActive(
                selected && hasItem
            );
        }
    }
}