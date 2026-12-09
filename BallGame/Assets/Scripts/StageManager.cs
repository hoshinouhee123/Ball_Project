using UnityEngine;
using UnityEngine.Tilemaps;
using TMPro;
using System.Collections.Generic;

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

    [Header("스테이지 데이터")]
    [SerializeField] private StageData stageData;

    [TextArea(3, 8)]
    [SerializeField] private string missionDescription;

    [SerializeField, Min(0)]
    private int requiredEnemyKills;



    public DialogueData IntroDialogue =>
        stageData != null
            ? stageData.introDialogue
            : null;

    private TurnManager turnManager;
    private GridUnit player;
    private Inventory inventory;
    private Tilemap floorTilemap;

    private Vector3Int exitCell;

    private int totalEnemies;
    private bool initialized;

    // 재생 대기 중인 아이템 획득 대화
    private readonly Queue<DialogueData> pendingDialogues =
        new Queue<DialogueData>();

    // 이미 발생한 아이템 대화 기록
    private readonly HashSet<int> triggeredItemDialogues =
        new HashSet<int>();

    // 스테이지 종료 대화
    public DialogueData ClearDialogue =>
        stageData != null
            ? stageData.clearDialogue
            : null;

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
        pendingDialogues.Clear();

        triggeredItemDialogues.Clear();

        ApplyStageData();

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

        if (!requireAllEnemies &&
    requiredEnemyKills > totalEnemies)
        {
            Debug.LogWarning(
                "임무에 필요한 적 처치 수가 " +
                "현재 스테이지의 적 수보다 많습니다."
            );
        }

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
        // 모든 적 처치가 조건인 경우
        if (requireAllEnemies)
        {
            return turnManager.RemainingEnemies == 0;
        }

        // 일정 수 이상의 적 처치가 조건인 경우
        int defeated =
            totalEnemies -
            turnManager.RemainingEnemies;

        return defeated >= requiredEnemyKills;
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

        string objective =
            $"<b>{stageName}</b>\n\n";

        // 스테이지 미션 설명
        if (!string.IsNullOrWhiteSpace(
            missionDescription))
        {
            objective += missionDescription + "\n\n";
        }

        int defeated =
            totalEnemies -
            turnManager.RemainingEnemies;

        // 적 처치 조건
        if (requireAllEnemies ||
            requiredEnemyKills > 0)
        {
            int targetKills = requireAllEnemies
                ? totalEnemies
                : requiredEnemyKills;

            bool completed = EnemyConditionMet();

            string mark = completed ? "" : "";

            objective +=
                $"{mark} 적 처치 : " +
                $"{Mathf.Min(defeated, targetKills)}" +
                $"/{targetKills}\n";
        }

        // 아이템 조건
        if (requiredItem != null)
        {
            int count = inventory.GetItemCount(
                requiredItem
            );

            string mark = ItemConditionMet()
                ? ""
                : "";

            objective +=
                $"{mark} {requiredItem.itemName} : " +
                $"{Mathf.Min(count, requiredAmount)}" +
                $"/{requiredAmount}\n";
        }

        // 퀘스트 조건
        if (requiredQuest != null)
        {
            string mark = QuestConditionMet()
                ? ""
                : "";

            string state = QuestConditionMet()
                ? "완료"
                : "미완료";

            objective +=
                $"{mark} {requiredQuest.objectiveName} : " +
                $"{state}\n";
        }

        // 탈출구 안내
        objective += CanClear()
            ? "\n<color=#C8C8C8>목표 지점으로 이동하세요.</color>"
            : "\n목표 조건을 충족하세요.";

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
                    "아직 조건을 충족하지 못했습니다.";
            }
            else
            {
                exitHintText.text =
                    "조건 완료";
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

        

        Debug.Log("STAGE CLEAR");
    }

    private void ApplyStageData()
    {
        // 데이터가 없다면 기존 Inspector 설정 유지
        if (stageData == null)
            return;

        stageName = stageData.stageName;

        missionDescription =
            stageData.missionDescription;

        requireAllEnemies =
            stageData.requireAllEnemies;

        requiredEnemyKills = Mathf.Max(
            0,
            stageData.requiredEnemyKills
        );

        requiredItem =
            stageData.requiredItem;

        requiredAmount = Mathf.Max(
            1,
            stageData.requiredAmount
        );

        requiredQuest =
            stageData.requiredQuest;
    }

    public void QueueItemDialogue(
    ItemData item,
    int amount
)
    {
        if (stageData == null ||
            stageData.itemDialogues == null ||
            item == null ||
            amount <= 0)
        {
            return;
        }

        for (int i = 0;
             i < stageData.itemDialogues.Length;
             i++)
        {
            ItemDialogueTrigger trigger =
                stageData.itemDialogues[i];

            if (trigger == null)
                continue;

            // 획득한 아이템이 지정 아이템인지 확인
            if (trigger.triggerItem != item)
                continue;

            if (trigger.dialogue == null)
                continue;

            // 이미 재생했거나 등록된 대화인지 확인
            if (triggeredItemDialogues.Contains(i))
                continue;

            triggeredItemDialogues.Add(i);

            pendingDialogues.Enqueue(
                trigger.dialogue
            );
        }
    }

    public bool TryDequeueItemDialogue(
    out DialogueData dialogue
)
    {
        dialogue = null;

        if (pendingDialogues.Count == 0)
            return false;

        dialogue = pendingDialogues.Dequeue();

        return true;
    }

    public void ShowClearPanel()
    {
        if (!IsCleared || clearPanel == null)
            return;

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
    }
}