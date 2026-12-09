using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using DG.Tweening;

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

    private Tween spawnTween;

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
        amount = count;

        RefreshVisual();

        PlaySpawnEffect();
    }

    private void PlaySpawnEffect()
    {
        spawnTween?.Kill();

        Vector3 originalScale = transform.localScale;

        transform.localScale =
            originalScale * 0.1f;

        spawnTween = transform
            .DOScale(originalScale, 0.25f)
            .SetEase(Ease.OutBack)
            .SetLink(gameObject);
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

    public void Collect(
    Inventory inventory,
    System.Action<ItemData, int> onCollected = null
)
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

            PlayPickupEffect(inventory.transform);

            // 아이템 획득 대화 등록
            onCollected?.Invoke(itemData, added);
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
    Inventory inventory,
    System.Action<ItemData, int> onCollected = null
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

            if (itemCell != cell)
                continue;

            worldItem.Collect(
                inventory,
                onCollected
            );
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

    private void PlayPickupEffect(Transform target)
    {
        if (spriteRenderer == null ||
            spriteRenderer.sprite == null ||
            target == null)
        {
            return;
        }

        GameObject effect =
            new GameObject("ItemPickupEffect");

        effect.transform.position =
            transform.position;

        effect.transform.localScale =
            transform.lossyScale;

        SpriteRenderer effectRenderer =
            effect.AddComponent<SpriteRenderer>();

        effectRenderer.sprite =
            spriteRenderer.sprite;

        effectRenderer.color =
            spriteRenderer.color;

        effectRenderer.sortingLayerID =
            spriteRenderer.sortingLayerID;

        effectRenderer.sortingOrder = 25;

        Vector3 targetPosition =
            target.position + Vector3.up * 0.45f;

        Sequence sequence = DOTween.Sequence();

        sequence.SetLink(effect);

        // 플레이어 쪽으로 이동
        sequence.Append(
            effect.transform.DOMove(
                targetPosition,
                0.22f
            ).SetEase(Ease.InQuad)
        );

        // 크기가 작아지면서 흡수
        sequence.Join(
            effect.transform.DOScale(
                Vector3.zero,
                0.22f
            ).SetEase(Ease.InBack)
        );

        sequence.Join(
            effectRenderer.DOFade(
                0f,
                0.22f
            )
        );

        sequence.OnComplete(() =>
        {
            Destroy(effect);
        });
    }
}