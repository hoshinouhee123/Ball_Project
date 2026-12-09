using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using TMPro;

public class TurnManager : MonoBehaviour
{
    [Header("타일맵")]
    [SerializeField] private Tilemap floorTilemap;
    [SerializeField] private Tilemap wallTilemap;

    [Header("캐릭터")]
    [SerializeField] private GridUnit player;
    [SerializeField]
    private List<GridUnit> enemies =
        new List<GridUnit>();

    [Header("UI - 선택 사항")]
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private TMP_Text turnText;
    [SerializeField] private GameObject gameOverPanel;

    [Header("아이템 시스템")]
    [SerializeField] private Inventory inventory;

    [SerializeField] private WorldItem worldItemPrefab;

    [Header("스테이지 시스템")]
    [SerializeField] private StageManager stageManager;

    [Header("데이터 저장 시스템")]
    [SerializeField] private ProgressManager progressManager;

    [Header("시야 시스템")]
    [SerializeField] private FogOfWar fogOfWar;

    [Header("다이얼로그 시스템")]
    [SerializeField] private DialogueManager dialogueManager;

    public event System.Action<GridUnit> OnEnemyDefeated;

    private readonly Dictionary<GridUnit, Vector3Int>
    lastSeenPlayerCells =
        new Dictionary<GridUnit, Vector3Int>();



    private bool isBusy;
    private bool isReady;

    public int RemainingEnemies
    {
        get
        {
            int count = 0;

            foreach (GridUnit enemy in enemies)
            {
                if (enemy != null && enemy.IsAlive)
                {
                    count++;
                }
            }

            return count;
        }
    }

    public int TurnCount { get; private set; }

    public bool IsStageCleared =>
    stageManager != null &&
    stageManager.IsCleared;

    public bool CanAcceptInput =>
    isReady &&
    !isBusy &&
    player != null &&
    player.IsAlive &&
    (
        dialogueManager == null ||
        !dialogueManager.BlocksGameplay
    );

    private static readonly Vector3Int[] Directions =
    {
        Vector3Int.up,
        Vector3Int.down,
        Vector3Int.left,
        Vector3Int.right
    };

    private void Start()
    {
        isReady = false;
        isBusy = false;
        TurnCount = 0;

        if (floorTilemap == null ||
            wallTilemap == null ||
            player == null)
        {
            Debug.LogError(
                "타일맵 또는 플레이어가 연결되지 않았습니다."
            );

            return;
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        if (inventory == null)
        {
            inventory = player.GetComponent<Inventory>();
        }

        if (inventory == null)
        {
            Debug.LogError("Player에 Inventory가 없습니다.");
            return;
        }

        player.Initialize(floorTilemap);

        HashSet<Vector3Int> occupiedCells =
            new HashSet<Vector3Int>();

        if (!IsWalkable(player.CurrentCell))
        {
            Debug.LogError(
                "플레이어가 이동 불가능한 타일에 있습니다."
            );

            return;
        }

        occupiedCells.Add(player.CurrentCell);

        foreach (GridUnit enemy in enemies)
        {
            if (enemy == null)
                continue;

            enemy.Initialize(floorTilemap);

            if (!IsWalkable(enemy.CurrentCell) ||
                !occupiedCells.Add(enemy.CurrentCell))
            {
                Debug.LogError(
                    $"{enemy.name}의 배치 위치가 잘못되었습니다."
                );

                return;
            }
        }

        if (progressManager == null)
        {
            Debug.LogError(
                "ProgressManager가 연결되지 않았습니다."
            );

            return;
        }

        string currentScene =
            SceneManager.GetActiveScene().name;

        bool restored = RunData.Restore(
            currentScene,
            player,
            inventory,
            progressManager
        );

        if (!restored)
        {
            isReady = false;
            return;
        }

        if (stageManager != null)
        {
            stageManager.Initialize(
                this,
                player,
                inventory,
                floorTilemap
            );
        }

        if (fogOfWar != null)
        {
            fogOfWar.Initialize(
                floorTilemap,
                wallTilemap,
                player,
                enemies
            );
        }

        // 스테이지 시작 대화
        if (stageManager != null &&
            stageManager.IntroDialogue != null)
        {
            if (dialogueManager == null)
            {
                Debug.LogError(
                    "DialogueManager가 연결되지 않았습니다."
                );

                return;
            }

            bool started = dialogueManager.Play(
                stageManager.IntroDialogue
            );

            if (!started)
            {
                Debug.LogError(
                    "스테이지 시작 대화를 재생할 수 없습니다."
                );

                return;
            }
        }


        isReady = true;

        RefreshUI();

        if (!RunData.HasData)
        {
            bool saved = RunData.Save(
                currentScene,
                player,
                inventory,
                progressManager
            );

            if (!saved)
            {
                Debug.LogError(
                    "초기 체크포인트 저장 실패"
                );
            }
        }
    }

    public void TryPlayerAction(Vector3Int direction)
    {
        if (!CanAcceptInput)
            return;

        if (direction == Vector3Int.zero)
        {
            isBusy = true;

            StartCoroutine(PlayerTurn(direction));

            return;
        }

        if (direction.z != 0 ||
            Mathf.Abs(direction.x) +
            Mathf.Abs(direction.y) != 1)
        {
            return;
        }

        player.Face(direction);

        Vector3Int targetCell =
            player.CurrentCell + direction;

        if (!IsWalkable(targetCell))
            return;

        isBusy = true;

        StartCoroutine(PlayerTurn(direction));
    }

    private IEnumerator PlayerTurn(Vector3Int direction)
    {
        TurnCount++;

        if (direction != Vector3Int.zero)
        {
            Vector3Int targetCell =
                player.CurrentCell + direction;

            GridUnit targetEnemy =
                GetEnemyAt(targetCell);

            if (targetEnemy != null)
            {
                yield return player.Attack(targetEnemy);

                if (!targetEnemy.IsAlive)
                {
                    DropEnemyLoot(targetEnemy);

                    OnEnemyDefeated?.Invoke(targetEnemy);
                }
            }
            else
            {
                yield return player.MoveTo(targetCell);

                PickupItems();
            }
        }
        else
        {
            yield return null;
        }

        yield return FinishTurn();
    }

    private IEnumerator FinishTurn()
    {
        RefreshUI();

        // 플레이어 행동 이후 시야 갱신
        if (fogOfWar != null)
        {
            fogOfWar.RefreshVision();
        }

        // 아이템 획득 대화 처리
        if (stageManager != null)
        {
            while (
                stageManager.TryDequeueItemDialogue(
                    out DialogueData itemDialogue
                )
            )
            {
                yield return PlayDialogueAndWait(
                    itemDialogue
                );
            }
        }

        // 모든 적 행동
        foreach (GridUnit enemy in enemies)
        {
            if (!player.IsAlive)
                break;

            if (enemy == null || !enemy.IsAlive)
                continue;

            yield return EnemyTurn(enemy);

            if (fogOfWar != null)
            {
                fogOfWar.RefreshVision();
            }

            RefreshUI();
        }

        // 플레이어 사망 판정
        if (!player.IsAlive)
        {
            GameOver();

            yield break;
        }

        // 스테이지 클리어 판정
        if (stageManager != null &&
            stageManager.TryClear())
        {
            // 조작 제한 유지
            isReady = false;

            RefreshUI();

            // 스테이지 종료 대화
            yield return PlayDialogueAndWait(
                stageManager.ClearDialogue
            );

            // 대화 종료 후 결과창 연출 시작
            stageManager.ShowClearPanel();

            isBusy = false;

            yield break;
        }

        // 일반적인 턴 종료
        isBusy = false;

        RefreshUI();

        Debug.Log($"{TurnCount}턴 종료");
    }

    public bool SpawnWorldItem(
        ItemData item,
        int amount,
        Vector3Int cell
    )
    {
        if (item == null || amount <= 0)
            return false;

        if (worldItemPrefab == null)
        {
            Debug.LogError(
                "WorldItem 프리팹이 연결되지 않았습니다."
            );

            return false;
        }

        Vector3 position =
            floorTilemap.GetCellCenterWorld(cell);

        WorldItem worldItem = Instantiate(
            worldItemPrefab,
            position,
            Quaternion.identity
        );

        worldItem.Initialize(item, amount);

        return true;
    }

    private void DropEnemyLoot(GridUnit enemy)
    {
        if (enemy.DropItem == null)
            return;

        if (enemy.DropChance <= 0f)
            return;

        if (enemy.DropChance >= 1f ||
            Random.value < enemy.DropChance)
        {
            SpawnWorldItem(
                enemy.DropItem,
                enemy.DropAmount,
                enemy.CurrentCell
            );
        }
    }

    private void PickupItems()
    {
        WorldItem.CollectAt(
            floorTilemap,
            player.CurrentCell,
            inventory,
            HandleItemCollected
        );
    }

    public bool TryUseItem(int slotIndex)
    {
        if (!CanAcceptInput)
            return false;

        InventorySlot slot =
            inventory.GetSlot(slotIndex);

        if (slot == null || slot.IsEmpty)
            return false;

        ItemData item = slot.item;

        if (item.itemType != ItemType.Consumable)
            return false;

        if (item.healAmount <= 0)
            return false;

        if (player.CurrentHP >= player.MaxHP)
        {
            Debug.Log("이미 체력이 가득 찼습니다.");
            return false;
        }

        isBusy = true;

        StartCoroutine(
            UseItemTurn(slotIndex, item)
        );

        return true;
    }

    private IEnumerator UseItemTurn(
        int slotIndex,
        ItemData item
    )
    {
        if (!inventory.RemoveItem(slotIndex, 1))
        {
            isBusy = false;
            yield break;
        }

        TurnCount++;

        player.Heal(item.healAmount);

        AudioManager.Instance?.PlaySfx(
            GameSfx.ItemUse
        );

        Debug.Log(
            $"{item.itemName} 사용: " +
            $"체력 {item.healAmount} 회복 효과"
        );

        RefreshUI();

        yield return new WaitForSeconds(0.1f);

        yield return FinishTurn();
    }

    public bool TryDropItem(
    int slotIndex,
    int amount = 1
)
    {
        if (!CanAcceptInput)
            return false;

        InventorySlot slot =
            inventory.GetSlot(slotIndex);

        if (slot == null ||
            slot.IsEmpty ||
            amount <= 0 ||
            slot.amount < amount)
        {
            return false;
        }

        bool spawned = SpawnWorldItem(
            slot.item,
            amount,
            player.CurrentCell
        );

        if (!spawned)
            return false;

        inventory.RemoveItem(
            slotIndex,
            amount
        );

        return true;
    }

    private IEnumerator NormalEnemyTurn(GridUnit enemy)
    {
        Vector3Int enemyCell =
            enemy.CurrentCell;

        Vector3Int playerCell =
            player.CurrentCell;

        int distance = GridSight.Distance(
            enemyCell,
            playerCell
        );

        bool canSeePlayer = GridSight.CanSee(
            enemyCell,
            playerCell,
            enemy.DetectionRange,
            floorTilemap,
            wallTilemap
        );

        Vector3Int targetCell;

        if (canSeePlayer)
        {
            lastSeenPlayerCells[enemy] = playerCell;

            if (distance == 1)
            {
                yield return enemy.Attack(player);
                yield break;
            }

            targetCell = playerCell;
        }
        else
        {
            if (!lastSeenPlayerCells.TryGetValue(
                enemy,
                out targetCell))
            {
                yield break;
            }

            if (enemyCell == targetCell)
            {
                lastSeenPlayerCells.Remove(enemy);

                yield break;
            }
        }

        Vector3Int direction = FindPathDirection(
            enemyCell,
            targetCell
        );

        if (direction == Vector3Int.zero)
            yield break;

        Vector3Int nextCell =
            enemyCell + direction;

        if (GetEnemyAt(nextCell) != null)
            yield break;

        if (nextCell == player.CurrentCell)
            yield break;

        if (IsWalkable(nextCell))
        {
            yield return enemy.MoveTo(nextCell);
        }

        if (!canSeePlayer &&
            enemy.CurrentCell == targetCell)
        {
            lastSeenPlayerCells.Remove(enemy);
        }
    }

    public bool IsWalkable(Vector3Int cell)
    {
        if (!floorTilemap.HasTile(cell))
            return false;

        if (wallTilemap.HasTile(cell))
            return false;

        return true;
    }

    public GridUnit GetEnemyAt(Vector3Int cell)
    {
        foreach (GridUnit enemy in enemies)
        {
            if (enemy == null || !enemy.IsAlive)
                continue;

            if (enemy.CurrentCell == cell)
            {
                return enemy;
            }
        }

        return null;
    }

    private int GetDistance(
        Vector3Int a,
        Vector3Int b
    )
    {
        return Mathf.Abs(a.x - b.x) +
               Mathf.Abs(a.y - b.y);
    }

    private Vector3Int FindPathDirection(
        Vector3Int start,
        Vector3Int goal
    )
    {
        Queue<Vector3Int> queue =
            new Queue<Vector3Int>();

        Dictionary<Vector3Int, Vector3Int> firstSteps =
            new Dictionary<Vector3Int, Vector3Int>();

        queue.Enqueue(start);

        firstSteps.Add(start, Vector3Int.zero);

        while (queue.Count > 0)
        {
            Vector3Int current = queue.Dequeue();

            foreach (Vector3Int direction in Directions)
            {
                Vector3Int next = current + direction;

                if (firstSteps.ContainsKey(next))
                    continue;

                if (!IsWalkable(next))
                    continue;

                Vector3Int firstDirection =
                    current == start
                    ? direction
                    : firstSteps[current];

                if (next == goal)
                {
                    return firstDirection;
                }

                if (GetEnemyAt(next) != null)
                    continue;

                firstSteps.Add(
                    next,
                    firstDirection
                );

                queue.Enqueue(next);
            }
        }

        return Vector3Int.zero;
    }

    public void RefreshUI()
    {
        if (hpText != null)
        {
            hpText.text =
                $"HP : {player.CurrentHP}/{player.MaxHP}";
        }

        if (turnText != null)
        {
            turnText.text = $"TURN : {TurnCount}";
        }
    }

    private void GameOver()
    {
        isReady = false;
        isBusy = false;

        RefreshUI();

        Debug.Log("GAME OVER");

        if (gameOverPanel != null)
        {
            ResultPanelEffect effect =
                gameOverPanel.GetComponent<ResultPanelEffect>();

            if (effect != null)
            {
                effect.Show();
            }
            else
            {
                gameOverPanel.SetActive(true);
            }
        }
    }

    public bool SaveForNextStage(string nextScene)
    {
        if (stageManager == null ||
            !stageManager.IsCleared)
        {
            return false;
        }

        if (player == null ||
            !player.IsAlive ||
            inventory == null ||
            progressManager == null)
        {
            return false;
        }

        return RunData.Save(
            nextScene,
            player,
            inventory,
            progressManager
        );
    }

    private void HandleItemCollected(
    ItemData item,
    int amount
)
    {
        if (stageManager == null)
            return;

        stageManager.QueueItemDialogue(
            item,
            amount
        );
    }

    private IEnumerator PlayDialogueAndWait(
    DialogueData data
)
    {
        if (data == null)
            yield break;

        if (dialogueManager == null)
        {
            Debug.LogWarning(
                "DialogueManager가 연결되지 않았습니다."
            );

            yield break;
        }

        // 다른 대화가 진행 중이라면 종료까지 대기
        while (dialogueManager.BlocksGameplay)
        {
            yield return null;
        }

        // 새 대화 시작
        if (!dialogueManager.Play(data))
        {
            Debug.LogWarning(
                $"대화 재생 실패: {data.name}"
            );

            yield break;
        }

        // 모든 대화가 종료될 때까지 대기
        while (dialogueManager.BlocksGameplay)
        {
            yield return null;
        }
    }

    private IEnumerator EnemyTurn(GridUnit enemy)
    {
        if (enemy == null ||
            !enemy.IsAlive ||
            !player.IsAlive)
        {
            yield break;
        }

        // 보스 AI 컴포넌트 확인
        BossAI boss = enemy.GetComponent<BossAI>();

        if (boss != null && boss.isActiveAndEnabled)
        {
            // 기존 마지막 목격 위치 시스템 유지
            if (GridSight.CanSee(
                enemy.CurrentCell,
                player.CurrentCell,
                enemy.DetectionRange,
                floorTilemap,
                wallTilemap))
            {
                lastSeenPlayerCells[enemy] =
                    player.CurrentCell;
            }

            // 보스 전용 행동 실행
            yield return boss.TakeTurn(
                this,
                player,
                floorTilemap,
                wallTilemap,
                () => NormalEnemyTurn(enemy)
            );
        }
        else
        {
            // 일반 적 행동 실행
            yield return NormalEnemyTurn(enemy);
        }
    }
}