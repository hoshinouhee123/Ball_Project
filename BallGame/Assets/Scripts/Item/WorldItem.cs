using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(SpriteRenderer))]
public class WorldItem : MonoBehaviour
{
    [Header("아이템 정보")]
    [SerializeField] private ItemData itemData;

    [SerializeField, Min(1)]
    private int amount = 1;

    private SpriteRenderer spriteRenderer;

    private static readonly List<WorldItem> activeItems =
        new List<WorldItem>();

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        RefreshVisual();
    }

    private void OnEnable()
    {
        activeItems.Add(this);
    }

    private void OnDisable()
    {
        activeItems.Remove(this);
    }

    public void Initialize(ItemData item, int count)
    {
        itemData = item;
        amount = Mathf.Max(1, count);

        RefreshVisual();
    }

    private void RefreshVisual()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.sprite =
                itemData != null
                ? itemData.icon
                : null;
        }
    }

    public void Collect(Inventory inventory)
    {
        if (itemData == null || amount <= 0)
            return;

        int added = inventory.AddItem(
            itemData,
            amount
        );

        if (added > 0)
        {
            AudioManager.Instance?.PlaySfx(
                GameSfx.ItemPickup
            );
        }

        amount -= added;

        if (amount <= 0)
        {
            gameObject.SetActive(false);

            Destroy(gameObject);
        }
        else
        {
            Debug.Log(
                $"인벤토리 공간 부족: {amount}개 남음"
            );
        }
    }

    public static void CollectAt(
        Tilemap floor,
        Vector3Int cell,
        Inventory inventory
    )
    {
        WorldItem[] items = activeItems.ToArray();

        foreach (WorldItem worldItem in items)
        {
            if (worldItem == null ||
                !worldItem.isActiveAndEnabled)
            {
                continue;
            }

            Vector3Int itemCell =
                floor.WorldToCell(
                    worldItem.transform.position
                );

            itemCell.z = 0;

            if (itemCell == cell)
            {
                worldItem.Collect(inventory);
            }
        }
    }

    public static void RefreshVisibility(
    Tilemap floor,
    System.Func<Vector3Int, bool> isVisible
)
    {
        foreach (WorldItem worldItem in activeItems)
        {
            if (worldItem == null ||
                !worldItem.isActiveAndEnabled)
            {
                continue;
            }

            Vector3Int cell =
                floor.WorldToCell(
                    worldItem.transform.position
                );

            cell.z = 0;

            bool visible = isVisible(cell);

            if (worldItem.spriteRenderer != null)
            {
                worldItem.spriteRenderer.enabled =
                    visible;
            }
        }
    }
}