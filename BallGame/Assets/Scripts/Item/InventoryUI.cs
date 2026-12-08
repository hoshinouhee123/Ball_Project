using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class InventoryUI : MonoBehaviour
{
    [Header("시스템 연결")]
    [SerializeField] private Inventory inventory;
    [SerializeField] private TurnManager turnManager;

    [Header("인벤토리 패널")]
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private Transform slotParent;
    [SerializeField] private InventorySlotUI slotPrefab;

    [Header("아이템 정보 UI")]
    [SerializeField] private Image selectedIcon;
    [SerializeField] private TMP_Text itemNameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text amountText;
    [SerializeField] private TMP_Text capacityText;

    [Header("버튼")]
    [SerializeField] private Button useButton;
    [SerializeField] private Button dropButton;
    [SerializeField] private Button closeButton;

    [SerializeField] private ProgressUI progressUI;

    private InventorySlotUI[] slotUIs;

    private int selectedIndex = -1;

    public bool IsOpen =>
        inventoryPanel.activeSelf;

    private void Start()
    {
        CreateSlots();

        inventory.OnChanged += Refresh;

        useButton.onClick.AddListener(UseItem);
        dropButton.onClick.AddListener(DropItem);
        closeButton.onClick.AddListener(Close);

        inventoryPanel.SetActive(false);

        Refresh();
    }

    private void OnDestroy()
    {
        if (inventory != null)
        {
            inventory.OnChanged -= Refresh;
        }
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (keyboard.iKey.wasPressedThisFrame ||
            keyboard.tabKey.wasPressedThisFrame)
        {
            Toggle();
        }

        if (keyboard.escapeKey.wasPressedThisFrame &&
            IsOpen)
        {
            Close();
        }
    }

    private void CreateSlots()
    {
        slotUIs =
            new InventorySlotUI[inventory.Capacity];

        for (int i = 0; i < inventory.Capacity; i++)
        {
            InventorySlotUI slotUI = Instantiate(
                slotPrefab,
                slotParent
            );

            slotUI.Bind(i, SelectSlot);

            slotUIs[i] = slotUI;
        }
    }

    public void Toggle()
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    public void Open()
    {
        if (!turnManager.CanAcceptInput)
            return;

        if (progressUI != null && progressUI.IsOpen)
            return;

        inventoryPanel.SetActive(true);

        Refresh();
    }

    public void Close()
    {
        inventoryPanel.SetActive(false);
    }

    private void SelectSlot(int index)
    {
        InventorySlot slot =
            inventory.GetSlot(index);

        selectedIndex =
            slot != null && !slot.IsEmpty
            ? index
            : -1;

        Refresh();
    }

    public void Refresh()
    {
        InventorySlot selectedSlot =
            inventory.GetSlot(selectedIndex);

        if (selectedSlot == null ||
            selectedSlot.IsEmpty)
        {
            selectedIndex = -1;
        }

        for (int i = 0; i < slotUIs.Length; i++)
        {
            slotUIs[i].Refresh(
                inventory.GetSlot(i),
                i == selectedIndex
            );
        }

        capacityText.text =
            $"{inventory.GetUsedSlotCount()}" +
            $"/{inventory.Capacity}";

        RefreshSelectedItem();
    }

    private void RefreshSelectedItem()
    {
        InventorySlot slot =
            inventory.GetSlot(selectedIndex);

        if (slot == null || slot.IsEmpty)
        {
            selectedIcon.enabled = false;

            itemNameText.text = "아이템 미선택";
            descriptionText.text = "";
            amountText.text = "";

            useButton.interactable = false;
            dropButton.interactable = false;

            return;
        }

        ItemData item = slot.item;

        selectedIcon.enabled = true;
        selectedIcon.sprite = item.icon;

        itemNameText.text = item.itemName;

        descriptionText.text = item.description;

        amountText.text =
            $"보유 수량 : {slot.amount}";

        useButton.interactable =
            item.itemType == ItemType.Consumable &&
            item.healAmount > 0;

        dropButton.interactable = true;
    }

    private void UseItem()
    {
        if (selectedIndex < 0)
            return;

        if (turnManager.TryUseItem(selectedIndex))
        {
            Close();
        }
    }

    private void DropItem()
    {
        if (selectedIndex < 0)
            return;

        turnManager.TryDropItem(
            selectedIndex,
            1
        );
    }
}