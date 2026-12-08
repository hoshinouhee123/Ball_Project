using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

public class GridUnit : MonoBehaviour
{
    [Header("기본 스탯")]
    [SerializeField, Min(1)] private int maxHP = 100;
    [SerializeField, Min(1)] private int attackPower = 10;

    [Header("행동 설정")]
    [SerializeField] private float moveDuration = 0.12f;
    [SerializeField] private float attackDuration = 0.15f;

    [Header("적 감지 범위")]
    [SerializeField, Min(1)] private int detectionRange = 8;

    [Header("캐릭터 이미지")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private bool spriteFacesRight = false;

    [Header("아이템 드롭")]
    [SerializeField] private ItemData dropItem;

    [SerializeField, Range(0f, 1f)]
    private float dropChance = 1f;

    [SerializeField, Min(1)]
    private int dropAmount = 1;

    public ItemData DropItem => dropItem;
    public float DropChance => dropChance;
    public int DropAmount => dropAmount;

    private Tilemap floorTilemap;

    public Vector3Int CurrentCell { get; private set; }

    public int CurrentHP { get; private set; }

    public int MaxHP => maxHP;
    public int AttackPower => attackPower;
    public int DetectionRange => detectionRange;

    public bool IsAlive => CurrentHP > 0;

    public void Initialize(Tilemap floor)
    {
        floorTilemap = floor;

        CurrentHP = maxHP;

        if (spriteRenderer == null)
        {
            spriteRenderer =
                GetComponentInChildren<SpriteRenderer>();
        }

        CurrentCell =
            floorTilemap.WorldToCell(transform.position);

        CurrentCell = new Vector3Int(
            CurrentCell.x,
            CurrentCell.y,
            0
        );

        Vector3 position =
            floorTilemap.GetCellCenterWorld(CurrentCell);

        position.z = transform.position.z;

        transform.position = position;
    }

    public void Face(Vector3Int direction)
    {
        if (spriteRenderer == null)
            return;

        if (direction.x == 0)
            return;

        spriteRenderer.flipX = spriteFacesRight
            ? direction.x < 0
            : direction.x > 0;
    }

    public IEnumerator MoveTo(Vector3Int targetCell)
    {
        Vector3Int direction =
            targetCell - CurrentCell;

        Face(direction);

        if (spriteRenderer == null || spriteRenderer.enabled)
        {
            AudioManager.Instance?.PlaySfx(
                GameSfx.Move
            );
        }

        Vector3 targetPosition =
            floorTilemap.GetCellCenterWorld(targetCell);

        targetPosition.z = transform.position.z;

        yield return SlideTo(
            targetPosition,
            moveDuration
        );

        CurrentCell = targetCell;
    }

    public IEnumerator Attack(GridUnit target)
    {
        if (target == null || !target.IsAlive)
            yield break;

        Face(target.CurrentCell - CurrentCell);

        if (spriteRenderer == null || spriteRenderer.enabled)
        {
            AudioManager.Instance?.PlaySfx(
                GameSfx.Attack
            );
        }

        Vector3 originalPosition = transform.position;

        Vector3 enemyPosition = target.transform.position;
        enemyPosition.z = originalPosition.z;

        Vector3 attackPosition = Vector3.Lerp(
            originalPosition,
            enemyPosition,
            0.35f
        );

        yield return SlideTo(
            attackPosition,
            attackDuration * 0.5f
        );

        target.TakeDamage(attackPower);

        yield return SlideTo(
            originalPosition,
            attackDuration * 0.5f
        );
    }

    public void TakeDamage(int damage)
    {
        if (!IsAlive || damage <= 0)
            return;

        CurrentHP = Mathf.Max(
            0,
            CurrentHP - damage
        );

        if (spriteRenderer == null ||
            spriteRenderer.enabled)
        {
            AudioManager.Instance?.PlaySfx(
                CurrentHP <= 0
                    ? GameSfx.Death
                    : GameSfx.Hit
            );
        }

        Debug.Log(
            $"{gameObject.name} : {damage} 피해 " +
            $"(HP {CurrentHP}/{maxHP})"
        );

        if (CurrentHP <= 0)
        {
            Die();
        }
    }

    public void Heal(int amount)
    {
        if (!IsAlive)
            return;

        CurrentHP = Mathf.Min(
            maxHP,
            CurrentHP + Mathf.Max(0, amount)
        );
    }

    private void Die()
    {
        Debug.Log($"{gameObject.name} 사망");

        gameObject.SetActive(false);
    }

    private IEnumerator SlideTo(
        Vector3 targetPosition,
        float duration
    )
    {
        Vector3 startPosition = transform.position;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            transform.position = Vector3.Lerp(
                startPosition,
                targetPosition,
                t
            );

            yield return null;
        }

        transform.position = targetPosition;
    }

    public void RestoreHP(int savedHP)
    {
        CurrentHP = Mathf.Clamp(
            savedHP,
            1,
            maxHP
        );
    }

    public void SetVisible(bool visible)
    {
        if (spriteRenderer == null)
        {
            spriteRenderer =
                GetComponentInChildren<SpriteRenderer>();
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = visible;
        }
    }
}