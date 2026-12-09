using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;
using DG.Tweening;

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

    [Header("전투 연출")]
    [SerializeField] private CombatEffects combatEffects;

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

        if (combatEffects == null)
        {
            combatEffects = GetComponent<CombatEffects>();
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

    public IEnumerator Attack(
    GridUnit target,
    int damageOverride = -1
)
    {
        if (!IsAlive ||
            target == null ||
            !target.IsAlive)
        {
            yield break;
        }

        Vector3Int direction =
            target.CurrentCell - CurrentCell;

        Face(direction);

        Vector3 origin = transform.position;

        Vector3 targetPosition =
            target.transform.position;

        targetPosition.z = origin.z;

        // 상대 위치까지 거리의 40%만큼 돌진
        Vector3 attackPosition = Vector3.Lerp(
            origin,
            targetPosition,
            0.4f
        );

        bool visible =
            spriteRenderer == null ||
            spriteRenderer.enabled;

        if (visible)
        {
            AudioManager.Instance?.PlaySfx(
                GameSfx.Attack
            );
        }

        float forwardDuration =
            Mathf.Max(0.01f, attackDuration * 0.35f);

        float returnDuration =
            Mathf.Max(0.01f, attackDuration * 0.65f);

        // 공격 방향으로 빠르게 돌진
        yield return transform.DOMove(
            attackPosition,
            forwardDuration
        )
        .SetEase(Ease.InQuad)
        .SetLink(gameObject)
        .WaitForCompletion();

        // 실제 피해 적용
        if (target.IsAlive)
        {
            int damage = damageOverride >= 0
    ? damageOverride
    : attackPower;

            target.TakeDamage(damage);
        }

        // 충격을 느낄 수 있도록 짧게 정지
        yield return new WaitForSeconds(0.035f);

        // 원래 위치로 복귀
        yield return transform.DOMove(
            origin,
            returnDuration
        )
        .SetEase(Ease.OutCubic)
        .SetLink(gameObject)
        .WaitForCompletion();

        transform.position = origin;

        // 피격 및 사망 연출 완료 대기
        if (target != null &&
            target.combatEffects != null)
        {
            yield return target.combatEffects
                .WaitForFeedback();
        }
    }

    public void TakeDamage(int damage)
    {
        if (!IsAlive || damage <= 0)
            return;

        int previousHP = CurrentHP;

        CurrentHP = Mathf.Max(
            0,
            CurrentHP - damage
        );

        int actualDamage = previousHP - CurrentHP;

        bool lethal = CurrentHP <= 0;

        Debug.Log(
            $"{gameObject.name} : {actualDamage} 피해 " +
            $"(HP {CurrentHP}/{maxHP})"
        );

        if (combatEffects != null)
        {
            combatEffects.PlayDamage(
                actualDamage,
                lethal,
                () =>
                {
                    if (lethal)
                    {
                        Die();
                    }
                }
            );
        }
        else
        {
            // 연출 컴포넌트가 없는 경우 기존 처리
            if (spriteRenderer == null ||
                spriteRenderer.enabled)
            {
                AudioManager.Instance?.PlaySfx(
                    lethal
                        ? GameSfx.Death
                        : GameSfx.Hit
                );
            }

            if (lethal)
            {
                Die();
            }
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