using UnityEngine;
using UnityEngine.Tilemaps;
using TMPro;

public class StageManager : MonoBehaviour
{
    [Header("스테이지 정보")]
    [SerializeField] private string stageName = "폐쇄된 시설";

    [Header("탈출구")]
    [SerializeField] private Transform exitPoint;

    [Header("클리어 조건")]
    [SerializeField] private bool requireAllEnemies = true;

    [SerializeField] private ItemData requiredItem;

    [SerializeField, Min(1)]
    private int requiredAmount = 1;

    [Header("퀘스트 조건 - 선택 사항")]
    [SerializeField] private ProgressManager progressManager;

    [SerializeField] private ObjectiveData requiredQuest;

    [Header("목표 UI")]
    [SerializeField] private TMP_Text objectiveText;

    [SerializeField] private TMP_Text exitHintText;

    [Header("클리어 UI")]
    [SerializeField] private GameObject clearPanel;

    [SerializeField] private TMP_Text resultText;

    private TurnManager turnManager;
    private GridUnit player;
    private Inventory inventory;
    private Tilemap floorTilemap;

    private Vector3Int exitCell;

    private int totalEnemies;
    private bool initialized;

    public bool IsCleared { get; private set; }

    private void Awake()
    {
        IsCleared = false;

        if (clearPanel != null)
            clearPanel.SetActive(false);

        if (exitHintText != null)
            exitHintText.text = "";
    }

    public void Initialize(
        TurnManager manager,
        GridUnit playerUnit,
        Inventory playerInventory,
        Tilemap floor
    )
    {
        turnManager = manager;
        player = playerUnit;
        inventory = playerInventory;
        floorTilemap = floor;

        if (exitPoint == null || clearPanel == null)
        {
            Debug.LogError(
                "탈출구 또는 클리어 패널이 연결되지 않았습니다."
            );

            return;
        }

        if (requiredQuest != null &&
            progressManager == null)
        {
            Debug.LogError(
                "ProgressManager를 연결해야 합니다."
            );

            return;
        }

        exitCell = floorTilemap.WorldToCell(
            exitPoint.position
        );

        exitCell.z = 0;

        if (!turnManager.IsWalkable(exitCell))
        {
            Debug.LogError(
                "탈출구를 이동 가능한 바닥 타일에 배치하세요."
            );

            return;
        }

        totalEnemies = turnManager.RemainingEnemies;

        initialized = true;

        inventory.OnChanged += RefreshObjective;

        if (progressManager != null)
        {
            progressManager.OnChanged += RefreshObjective;
        }

        RefreshObjective();
    }

    private void OnDestroy()
    {
        if (inventory != null)
        {
            inventory.OnChanged -= RefreshObjective;
        }

        if (progressManager != null)
        {
            progressManager.OnChanged -= RefreshObjective;
        }
    }

    private bool EnemyConditionMet()
    {
        return !requireAllEnemies ||
               turnManager.RemainingEnemies == 0;
    }

    private bool ItemConditionMet()
    {
        if (requiredItem == null)
            return true;

        return inventory.HasItem(
            requiredItem,
            Mathf.Max(1, requiredAmount)
        );
    }

    private bool QuestConditionMet()
    {
        if (requiredQuest == null)
            return true;

        return progressManager != null &&
               progressManager.IsClaimed(requiredQuest);
    }

    public bool CanClear()
    {
        if (!initialized)
            return false;

        return EnemyConditionMet() &&
               ItemConditionMet() &&
               QuestConditionMet();
    }
    public bool TryClear()
    {
        if (!initialized || IsCleared)
            return false;

        RefreshObjective();

        if (!player.IsAlive)
            return false;

        if (player.CurrentCell != exitCell)
            return false;

        if (!CanClear())
            return false;

        ClearStage();

        return true;
    }
    public void RefreshObjective()
    {
        if (!initialized || IsCleared)
            return;

        string objective = $"MISSION : {stageName}\n";

        if (requireAllEnemies)
        {
            int defeated =
                totalEnemies -
                turnManager.RemainingEnemies;

            objective +=
                $"적 처치 : {defeated}/{totalEnemies}\n";
        }

        if (requiredItem != null)
        {
            int count = inventory.GetItemCount(
                requiredItem
            );

            objective +=
                $"{requiredItem.itemName} : " +
                $"{count}/{requiredAmount}\n";
        }

        if (requiredQuest != null)
        {
            string state = QuestConditionMet()
                ? "완료"
                : "미완료";

            objective +=
                $"{requiredQuest.objectiveName} : {state}\n";
        }

        objective += CanClear()
            ? "탈출구로 이동하세요."
            : "탈출 조건을 충족하세요.";

        if (objectiveText != null)
        {
            objectiveText.text = objective;
        }

        if (exitHintText != null)
        {
            if (player.CurrentCell != exitCell)
            {
                exitHintText.text = "";
            }
            else if (!CanClear())
            {
                exitHintText.text =
                    "아직 탈출 조건을 충족하지 못했습니다.";
            }
            else
            {
                exitHintText.text = "탈출 준비 완료";
            }
        }
    }

    private void ClearStage()
    {
        IsCleared = true;

        int defeated =
            totalEnemies -
            turnManager.RemainingEnemies;

        if (resultText != null)
        {
            resultText.text =
                $"작전명 : {stageName}\n\n" +
                $"소요 턴 : {turnManager.TurnCount}\n" +
                $"처치한 적 : {defeated}/{totalEnemies}\n" +
                $"남은 체력 : " +
                $"{player.CurrentHP}/{player.MaxHP}";
        }

        if (exitHintText != null)
        {
            exitHintText.text = "";
        }

        if (objectiveText != null)
        {
            objectiveText.text = "MISSION COMPLETE";
        }

        ResultPanelEffect effect =
    clearPanel.GetComponent<ResultPanelEffect>();

        if (effect != null)
        {
            effect.Show();
        }
        else
        {
            clearPanel.SetActive(true);
        }

        Debug.Log("STAGE CLEAR");
    }
}