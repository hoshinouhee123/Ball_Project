using UnityEngine;

public enum ItemType
{
    Consumable,
    Material,
    Quest
}

[CreateAssetMenu(
    fileName = "NewItem",
    menuName = "Items/Item Data"
)]
public class ItemData : ScriptableObject
{
    [Header("기본 정보")]
    public string itemName;

    [TextArea(2, 5)]
    public string description;

    public Sprite icon;
    public ItemType itemType;

    [Header("중첩 설정")]
    [Min(1)]
    public int maxStack = 99;

    [Header("소비 아이템 효과")]
    [Min(0)]
    public int healAmount = 0;

    [Header("저장용 고유 ID")]
    public string itemID;
}