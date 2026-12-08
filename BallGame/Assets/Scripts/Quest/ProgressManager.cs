using System;
using System.Collections.Generic;
using UnityEngine;

public class ProgressManager : MonoBehaviour
{
    [Header("시스템 연결")]
    [SerializeField] private TurnManager turnManager;
    [SerializeField] private Inventory inventory;

    [Header("퀘스트 목록")]
    [SerializeField]
    private ObjectiveData[] quests =
        new ObjectiveData[0];

    [Header("업적 목록")]
    [SerializeField]
    private ObjectiveData[] achievements =
        new ObjectiveData[0];

    [Header("저장 설정")]
    [SerializeField]
    private bool saveAchievements = true;

    private int killCount;
    private bool obtainedFirstItem;

    private readonly HashSet<ObjectiveData> claimedQuests =
        new HashSet<ObjectiveData>();

    private readonly HashSet<ObjectiveData> unlockedAchievements =
        new HashSet<ObjectiveData>();

    public ObjectiveData[] Quests => quests;
    public ObjectiveData[] Achievements => achievements;

    public int KillCount => killCount;

    public bool CanOpen =>
        turnManager != null &&
        turnManager.CanAcceptInput;

    public event Action OnChanged;

    public event Action<ObjectiveData> OnAchievementUnlocked;

    public bool ObtainedFirstItem => obtainedFirstItem;

    

    private void Awake()
    {
        LoadAchievements();
    }

    private void OnEnable()
    {
        if (turnManager != null)
        {
            turnManager.OnEnemyDefeated += HandleEnemyDefeated;
        }

        if (inventory != null)
        {
            inventory.OnItemAdded += HandleItemAdded;
            inventory.OnChanged += RefreshProgress;
        }
    }

    private void Start()
    {
        if (inventory == null || turnManager == null)
        {
            Debug.LogError(
                "ProgressManager 시스템 연결을 확인하세요."
            );

            return;
        }

        obtainedFirstItem =
            obtainedFirstItem ||
            inventory.GetUsedSlotCount() > 0;

        RefreshProgress();
    }

    private void OnDisable()
    {
        if (turnManager != null)
        {
            turnManager.OnEnemyDefeated -= HandleEnemyDefeated;
        }

        if (inventory != null)
        {
            inventory.OnItemAdded -= HandleItemAdded;
            inventory.OnChanged -= RefreshProgress;
        }
    }

    private void HandleEnemyDefeated(GridUnit enemy)
    {
        killCount++;

        RefreshProgress();
    }

    private void HandleItemAdded(
        ItemData item,
        int amount
    )
    {
        if (amount > 0)
        {
            obtainedFirstItem = true;
        }

        RefreshProgress();
    }

    public int GetProgress(ObjectiveData data)
    {
        if (data == null)
            return 0;

        switch (data.objectiveType)
        {
            case ObjectiveType.DefeatEnemies:

                return killCount;

            case ObjectiveType.OwnItem:

                return inventory != null
                    ? inventory.GetItemCount(data.targetItem)
                    : 0;

            case ObjectiveType.FirstItem:

                return obtainedFirstItem ? 1 : 0;

            default:

                return 0;
        }
    }

    public bool IsCompleted(ObjectiveData data)
    {
        if (data == null)
            return false;

        return GetProgress(data) >= data.Goal;
    }

    public bool IsClaimed(ObjectiveData data)
    {
        return claimedQuests.Contains(data);
    }

    public bool IsUnlocked(ObjectiveData data)
    {
        return unlockedAchievements.Contains(data);
    }

    public void RefreshProgress()
    {
        bool newAchievement = false;

        foreach (ObjectiveData data in achievements)
        {
            if (data == null)
                continue;

            if (IsUnlocked(data))
                continue;

            if (!IsCompleted(data))
                continue;

            unlockedAchievements.Add(data);

            newAchievement = true;

            if (saveAchievements &&
                !string.IsNullOrWhiteSpace(data.objectiveID))
            {
                PlayerPrefs.SetInt(
                    GetSaveKey(data),
                    1
                );
            }

            Debug.Log(
                $"업적 달성: {data.objectiveName}"
            );

            OnAchievementUnlocked?.Invoke(data);
        }

        if (newAchievement && saveAchievements)
        {
            PlayerPrefs.Save();
        }

        OnChanged?.Invoke();
    }

    public bool TryClaimReward(
        ObjectiveData data,
        out string message
    )
    {
        message = "";

        if (data == null ||
            Array.IndexOf(quests, data) < 0)
        {
            message = "잘못된 퀘스트입니다.";
            return false;
        }

        if (!CanOpen)
        {
            message = "현재 행동 중입니다.";
            return false;
        }

        if (IsClaimed(data))
        {
            message = "이미 보상을 받았습니다.";
            return false;
        }

        if (!IsCompleted(data))
        {
            message = "아직 조건을 달성하지 못했습니다.";
            return false;
        }

        int rewardAmount = Mathf.Max(
            1,
            data.rewardAmount
        );

        if (data.rewardItem != null &&
            !CanFitItem(data.rewardItem, rewardAmount))
        {
            message = "인벤토리 공간이 부족합니다.";
            return false;
        }

        claimedQuests.Add(data);

        if (data.rewardItem != null)
        {
            inventory.AddItem(
                data.rewardItem,
                rewardAmount
            );
        }

        message =
            $"퀘스트 완료: {data.objectiveName}";

        Debug.Log(message);

        RefreshProgress();

        return true;
    }

    private bool CanFitItem(
        ItemData item,
        int amount
    )
    {
        int remaining = amount;
        int maxStack = Mathf.Max(1, item.maxStack);

        for (int i = 0; i < inventory.Capacity; i++)
        {
            InventorySlot slot = inventory.GetSlot(i);

            if (slot.IsEmpty)
            {
                remaining -= maxStack;
            }
            else if (slot.item == item)
            {
                remaining -= Mathf.Max(
                    0,
                    maxStack - slot.amount
                );
            }

            if (remaining <= 0)
                return true;
        }

        return false;
    }

    private string GetSaveKey(ObjectiveData data)
    {
        return "ACHIEVEMENT_" + data.objectiveID;
    }

    private void LoadAchievements()
    {
        if (!saveAchievements)
            return;

        foreach (ObjectiveData data in achievements)
        {
            if (data == null ||
                string.IsNullOrWhiteSpace(data.objectiveID))
            {
                continue;
            }

            if (PlayerPrefs.GetInt(
                GetSaveKey(data), 0
            ) == 1)
            {
                unlockedAchievements.Add(data);
            }
        }
    }

    public ObjectiveData[] CaptureClaimedQuests()
    {
        ObjectiveData[] result =
            new ObjectiveData[claimedQuests.Count];

        claimedQuests.CopyTo(result);

        return result;
    }

    public ObjectiveData[] CaptureAchievements()
    {
        ObjectiveData[] result =
            new ObjectiveData[unlockedAchievements.Count];

        unlockedAchievements.CopyTo(result);

        return result;
    }

    public void RestoreProgress(
        int savedKills,
        bool savedFirstItem,
        ObjectiveData[] savedQuests,
        ObjectiveData[] savedAchievements
    )
    {
        killCount = Mathf.Max(0, savedKills);

        obtainedFirstItem = savedFirstItem;

        claimedQuests.Clear();

        if (savedQuests != null)
        {
            foreach (ObjectiveData quest in savedQuests)
            {
                if (quest != null)
                {
                    claimedQuests.Add(quest);
                }
            }
        }

        if (savedAchievements != null)
        {
            foreach (ObjectiveData achievement
                     in savedAchievements)
            {
                if (achievement != null)
                {
                    unlockedAchievements.Add(achievement);
                }
            }
        }

        RefreshProgress();
    }
}