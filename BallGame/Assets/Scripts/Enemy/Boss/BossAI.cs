using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using TMPro;

[RequireComponent(typeof(GridUnit))]
public class BossAI : MonoBehaviour
{
    private enum BossState
    {
        Normal,
        Warning,
        Recovery
    }

    private enum AttackPattern
    {
        Cross,
        Beam
    }

    [Header("공격 예고")]
    [SerializeField] private Tilemap warningTilemap;
    [SerializeField] private Sprite warningSprite;

    [SerializeField]
    private Color warningColor =
        new Color(1f, 0.1f, 0.15f, 0.55f);

    [SerializeField]
    private Color impactColor =
        new Color(1f, 0.8f, 0.65f, 0.9f);

    [Header("십자 공격")]
    [SerializeField] private int crossDamage = 24;
    [SerializeField] private int phaseOneRange = 2;
    [SerializeField] private int phaseTwoRange = 3;

    [Header("직선 공격")]
    [SerializeField] private int beamDamage = 20;
    [SerializeField] private int beamRange = 6;

    [Header("페이즈 2")]
    [SerializeField] private int phaseTwoMeleeDamage = 15;

    [SerializeField, Range(0.1f, 0.9f)]
    private float phaseTwoThreshold = 0.5f;

    [Header("공격 주기")]
    [SerializeField, Min(0)]
    private int phaseOneCooldown = 2;

    [SerializeField, Min(0)]
    private int phaseTwoCooldown = 1;

    [Header("연출")]
    [SerializeField] private TMP_Text bossStatusText;

    [SerializeField]
    private float impactDuration = 0.16f;

    [SerializeField]
    private float cameraShakeStrength = 0.25f;

    [Header("전용 효과음 - 선택 사항")]
    [SerializeField] private AudioClip warningSound;
    [SerializeField] private AudioClip specialAttackSound;
    [SerializeField] private AudioClip phaseChangeSound;

    private GridUnit unit;

    private BossState state = BossState.Normal;

    private AttackPattern preparedPattern;

    private bool phaseTwo;
    private bool preferBeam = true;

    private int cooldown;

    private Tile warningTile;
    private Tile impactTile;

    // 공격 예고 시점에 확정되는 타일 좌표
    private readonly HashSet<Vector3Int> warningCells =
        new HashSet<Vector3Int>();

    private static readonly Vector3Int[] Directions =
    {
        Vector3Int.up,
        Vector3Int.down,
        Vector3Int.left,
        Vector3Int.right
    };

    public bool IsPhaseTwo => phaseTwo;

    public bool IsCharging =>
        state == BossState.Warning;

    private void Awake()
    {
        unit = GetComponent<GridUnit>();

        SetStatus("PHASE 1");
    }

    // TurnManager에서 보스의 턴마다 호출
    public IEnumerator TakeTurn(
        TurnManager manager,
        GridUnit player,
        Tilemap floor,
        Tilemap wall,
        Func<IEnumerator> normalTurn
    )
    {
        if (!unit.IsAlive ||
            player == null ||
            !player.IsAlive)
        {
            ClearWarning();
            yield break;
        }

        // 예고했던 공격 발동
        if (state == BossState.Warning)
        {
            yield return ExecuteSpecialAttack(player);

            yield break;
        }

        // 공격 후 경직: 이번 턴에는 행동하지 않음
        if (state == BossState.Recovery)
        {
            SetStatus("RECOVERY / 경직");

            state = BossState.Normal;

            cooldown = phaseTwo
                ? phaseTwoCooldown
                : phaseOneCooldown;

            yield return new WaitForSeconds(0.1f);

            yield break;
        }

        // 체력에 따른 페이즈 전환
        if (!phaseTwo &&
            unit.CurrentHP <=
            unit.MaxHP * phaseTwoThreshold)
        {
            yield return EnterPhaseTwo();

            // 페이즈 전환 자체가 한 턴을 사용
            yield break;
        }

        // 플레이어 시야 확보 여부
        bool canSeePlayer = GridSight.CanSee(
            unit.CurrentCell,
            player.CurrentCell,
            unit.DetectionRange,
            floor,
            wall
        );

        bool canUseSpecial = cooldown <= 0;

        if (canUseSpecial &&
            canSeePlayer &&
            PrepareSpecialAttack(manager, player, floor, wall))
        {
            // 공격 예고만 하고 이번 턴 종료
            yield break;
        }

        // 특수 공격 쿨다운 감소
        if (cooldown > 0)
        {
            cooldown--;
        }

        // 인접한 플레이어에게 근접 공격
        if (canSeePlayer &&
            GridSight.Distance(
                unit.CurrentCell,
                player.CurrentCell
            ) == 1)
        {
            SetStatus("MELEE ATTACK / 근접 공격");

            int damage = phaseTwo
                ? phaseTwoMeleeDamage
                : unit.AttackPower;

            yield return unit.Attack(
                player,
                damage
            );

            yield break;
        }

        // 기존 일반 적 AI 재사용
        SetStatus(
            canSeePlayer
                ? "TARGET DETECTED / 추적"
                : "SEARCHING / 탐색"
        );

        if (normalTurn != null)
        {
            yield return normalTurn();
        }
    }

    // 특수 공격 준비
    private bool PrepareSpecialAttack(
        TurnManager manager,
        GridUnit player,
        Tilemap floor,
        Tilemap wall
    )
    {
        if (!EnsureWarningTiles(floor, wall))
            return false;

        AttackPattern firstPattern =
            phaseTwo && preferBeam
                ? AttackPattern.Beam
                : AttackPattern.Cross;

        // 우선 선택한 패턴 시도
        if (TryPreparePattern(
            firstPattern,
            manager,
            player
        ))
        {
            return true;
        }

        // 페이즈 2에서는 다른 패턴도 시도
        if (phaseTwo)
        {
            AttackPattern secondPattern =
                firstPattern == AttackPattern.Cross
                    ? AttackPattern.Beam
                    : AttackPattern.Cross;

            return TryPreparePattern(
                secondPattern,
                manager,
                player
            );
        }

        return false;
    }

    private bool TryPreparePattern(
        AttackPattern pattern,
        TurnManager manager,
        GridUnit player
    )
    {
        ClearWarning();

        if (pattern == AttackPattern.Cross)
        {
            BuildCrossPattern(manager);
        }
        else
        {
            BuildBeamPattern(manager, player);
        }

        // 플레이어가 공격 범위에 없다면 사용하지 않음
        if (!warningCells.Contains(
            player.CurrentCell))
        {
            ClearWarning();

            return false;
        }

        // 한 칸 이동해서 회피할 수 있는지 확인
        if (!HasSafeEscape(manager, player))
        {
            ClearWarning();

            return false;
        }

        preparedPattern = pattern;

        state = BossState.Warning;

        // 다음에는 다른 공격을 우선 선택
        preferBeam =
            pattern == AttackPattern.Cross;

        // 경고 타일 표시
        foreach (Vector3Int cell in warningCells)
        {
            warningTilemap.SetTile(
                cell,
                warningTile
            );
        }

        SetStatus(
            pattern == AttackPattern.Cross
                ? "WARNING / ANNIHILATION"
                : "WARNING / FOCUSED BEAM"
        );

        PlaySound(
            warningSound,
            GameSfx.Transition
        );

        return true;
    }

    // 십자 공격 범위 계산
    private void BuildCrossPattern(
        TurnManager manager
    )
    {
        int range = phaseTwo
            ? phaseTwoRange
            : phaseOneRange;

        foreach (Vector3Int direction in Directions)
        {
            AddRay(
                manager,
                unit.CurrentCell,
                direction,
                range
            );
        }
    }

    // 직선 집중 사격 범위 계산
    private void BuildBeamPattern(
        TurnManager manager,
        GridUnit player
    )
    {
        Vector3Int delta =
            player.CurrentCell -
            unit.CurrentCell;

        Vector3Int direction;

        // 같은 세로줄에 있는 경우
        if (delta.x == 0 && delta.y != 0)
        {
            direction = new Vector3Int(
                0,
                Math.Sign(delta.y),
                0
            );
        }
        // 같은 가로줄에 있는 경우
        else if (delta.y == 0 && delta.x != 0)
        {
            direction = new Vector3Int(
                Math.Sign(delta.x),
                0,
                0
            );
        }
        else
        {
            // 대각선 위치에는 직선 공격 사용 불가
            return;
        }

        AddRay(
            manager,
            unit.CurrentCell,
            direction,
            beamRange
        );
    }

    // 특정 방향으로 공격 범위 생성
    private void AddRay(
        TurnManager manager,
        Vector3Int origin,
        Vector3Int direction,
        int range
    )
    {
        for (int i = 1; i <= range; i++)
        {
            Vector3Int cell =
                origin + direction * i;

            // 벽 또는 맵 외부에서 공격 범위 차단
            if (!manager.IsWalkable(cell))
                break;

            warningCells.Add(cell);
        }
    }

    // 플레이어에게 회피 가능한 칸이 있는지 검사
    private bool HasSafeEscape(
        TurnManager manager,
        GridUnit player
    )
    {
        foreach (Vector3Int direction in Directions)
        {
            Vector3Int cell =
                player.CurrentCell + direction;

            if (!manager.IsWalkable(cell))
                continue;

            // 다른 적이 점유한 칸 제외
            if (manager.GetEnemyAt(cell) != null)
                continue;

            // 공격 범위에 포함된 칸 제외
            if (warningCells.Contains(cell))
                continue;

            return true;
        }

        return false;
    }

    // 예고한 특수 공격 발동
    private IEnumerator ExecuteSpecialAttack(
        GridUnit player
    )
    {
        int damage =
            preparedPattern == AttackPattern.Cross
                ? crossDamage
                : beamDamage;

        SetStatus(
            preparedPattern == AttackPattern.Cross
                ? "ANNIHILATION PROTOCOL"
                : "FOCUSED BEAM"
        );

        // 예고 타일을 밝은 충격 타일로 변경
        foreach (Vector3Int cell in warningCells)
        {
            warningTilemap.SetTile(
                cell,
                impactTile
            );
        }

        PlaySound(
            specialAttackSound,
            GameSfx.Impact
        );

        // 예고 범위 안에 남아 있는지 확인
        bool hit =
            warningCells.Contains(
                player.CurrentCell
            );

        if (hit)
        {
            player.TakeDamage(damage);
        }
        else
        {
            // 피격 시에는 기존 CombatEffects가
            // 카메라 흔들림을 담당
            CameraShake.Instance?.Shake(
                cameraShakeStrength
            );

            Debug.Log("보스 특수 공격 회피 성공");
        }

        yield return new WaitForSeconds(
            Mathf.Max(0.01f, impactDuration)
        );

        // 공격 타일 제거
        ClearWarning();

        // 기존 피격 및 사망 연출 종료 대기
        CombatEffects feedback =
            player.GetComponent<CombatEffects>();

        if (feedback != null)
        {
            yield return feedback.WaitForFeedback();
        }

        state = BossState.Recovery;

        SetStatus("SYSTEM OVERHEAT / 과열");
    }

    // 페이즈 2 전환
    private IEnumerator EnterPhaseTwo()
    {
        phaseTwo = true;

        cooldown = 0;
        preferBeam = true;

        SetStatus("LIMITER RELEASED");

        PlaySound(
            phaseChangeSound,
            GameSfx.Impact
        );

        CameraShake.Instance?.Shake(0.35f);

        Debug.Log("ARGUS PHASE 2");

        yield return new WaitForSeconds(0.4f);

        SetStatus("PHASE 2");
    }

    // 경고 타일 생성
    private bool EnsureWarningTiles(
        Tilemap floor,
        Tilemap wall
    )
    {
        if (warningTilemap == null ||
            warningSprite == null ||
            warningTilemap == floor ||
            warningTilemap == wall)
        {
            Debug.LogWarning(
                "BossAI의 Warning Tilemap과 " +
                "Warning Sprite를 확인하세요."
            );

            return false;
        }

        if (warningTile == null)
        {
            warningTile =
                ScriptableObject.CreateInstance<Tile>();

            warningTile.sprite = warningSprite;
            warningTile.color = warningColor;

            warningTile.colliderType =
                Tile.ColliderType.None;
        }

        if (impactTile == null)
        {
            impactTile =
                ScriptableObject.CreateInstance<Tile>();

            impactTile.sprite = warningSprite;
            impactTile.color = impactColor;

            impactTile.colliderType =
                Tile.ColliderType.None;
        }

        return true;
    }

    private void ClearWarning()
    {
        if (warningTilemap != null &&
            warningTile != null)
        {
            foreach (Vector3Int cell in warningCells)
            {
                warningTilemap.SetTile(cell, null);
            }
        }

        warningCells.Clear();
    }

    private void SetStatus(string message)
    {
        if (bossStatusText != null)
        {
            bossStatusText.text = message;
        }
    }

    private void PlaySound(
        AudioClip clip,
        GameSfx fallback
    )
    {
        if (clip != null)
        {
            AudioManager.Instance?.PlaySfx(clip);
        }
        else
        {
            AudioManager.Instance?.PlaySfx(fallback);
        }
    }

    private void OnDisable()
    {
        ClearWarning();

        if (unit != null && !unit.IsAlive)
        {
            SetStatus("ARGUS / SYSTEM OFFLINE");
        }
    }

    private void OnDestroy()
    {
        if (warningTile != null)
            Destroy(warningTile);

        if (impactTile != null)
            Destroy(impactTile);
    }
}