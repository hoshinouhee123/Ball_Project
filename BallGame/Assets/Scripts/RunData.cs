using System;
using System.Collections.Generic;
using UnityEngine;

public static class RunData
{
    private static SaveData checkpoint;

    public static bool HasData =>
        checkpoint != null;

    public static string SavedScene =>
        HasData ? checkpoint.sceneName : "";

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        Reset();
    }

    private static SaveCatalog GetCatalog()
    {
        SaveCatalog catalog =
            Resources.Load<SaveCatalog>(
                "SaveCatalog"
            );

        if (catalog == null)
        {
            throw new Exception(
                "Resources/SaveCatalog.asset이 없습니다."
            );
        }

        return catalog;
    }

    public static bool Save(
        string nextScene,
        GridUnit player,
        Inventory inventory,
        ProgressManager progress
    )
    {
        try
        {
            SaveCatalog catalog = GetCatalog();

            var itemMap = catalog.BuildItemMap();
            var objectiveMap =
                catalog.BuildObjectiveMap();

            InventorySlot[] slots =
                inventory.CaptureSlots();

            SaveData data = new SaveData
            {
                version = 1,

                sceneName = nextScene,

                currentHP = player.CurrentHP,

                killCount = progress.KillCount,

                obtainedFirstItem =
                    progress.ObtainedFirstItem,

                inventorySlots =
                    new SaveSlotData[slots.Length],

                claimedQuestIDs = EncodeObjectives(
                    progress.CaptureClaimedQuests(),
                    objectiveMap
                ),

                unlockedAchievementIDs =
                    EncodeObjectives(
                        progress.CaptureAchievements(),
                        objectiveMap
                    )
            };

            for (int i = 0; i < slots.Length; i++)
            {
                InventorySlot slot = slots[i];

                if (slot == null || slot.IsEmpty)
                {
                    data.inventorySlots[i] =
                        new SaveSlotData
                        {
                            itemID = "",
                            amount = 0
                        };

                    continue;
                }

                string id = slot.item.itemID;

                if (string.IsNullOrWhiteSpace(id) ||
                    !itemMap.TryGetValue(
                        id, out ItemData registeredItem
                    ) ||
                    registeredItem != slot.item)
                {
                    throw new Exception(
                        $"카탈로그에 등록되지 않은 아이템: " +
                        slot.item.itemName
                    );
                }

                data.inventorySlots[i] =
                    new SaveSlotData
                    {
                        itemID = id,
                        amount = slot.amount
                    };
            }

            Decode(data);

            if (!SaveSystem.Save(data))
                return false;

            checkpoint = data;

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError(
                $"RunData 저장 실패: {e.Message}"
            );

            return false;
        }
    }

    private static string[] EncodeObjectives(
        ObjectiveData[] objectives,
        Dictionary<string, ObjectiveData> map
    )
    {
        List<string> ids = new List<string>();

        foreach (ObjectiveData data in objectives)
        {
            if (data == null)
                continue;

            string id = data.objectiveID;

            if (string.IsNullOrWhiteSpace(id) ||
                !map.TryGetValue(
                    id, out ObjectiveData registered
                ) ||
                registered != data)
            {
                throw new Exception(
                    $"카탈로그에 등록되지 않은 목표: " +
                    data.name
                );
            }

            ids.Add(id);
        }

        return ids.ToArray();
    }

    private class DecodedData
    {
        public InventorySlot[] slots;

        public ObjectiveData[] claimedQuests;

        public ObjectiveData[] achievements;
    }

    private static DecodedData Decode(SaveData data)
    {
        if (data == null ||
            data.version != 1 ||
            string.IsNullOrWhiteSpace(data.sceneName) ||
            data.currentHP <= 0 ||
            data.killCount < 0 ||
            data.inventorySlots == null ||
            data.inventorySlots.Length == 0)
        {
            throw new Exception(
                "올바르지 않은 저장 데이터입니다."
            );
        }

        SaveCatalog catalog = GetCatalog();

        var itemMap = catalog.BuildItemMap();
        var objectiveMap =
            catalog.BuildObjectiveMap();

        DecodedData decoded = new DecodedData();

        decoded.slots =
            new InventorySlot[
                data.inventorySlots.Length
            ];

        for (int i = 0;
             i < data.inventorySlots.Length;
             i++)
        {
            SaveSlotData saved =
                data.inventorySlots[i];

            decoded.slots[i] =
                new InventorySlot();

            if (saved == null)
                continue;

            if (string.IsNullOrEmpty(saved.itemID) &&
                saved.amount == 0)
            {
                continue;
            }

            if (saved.amount <= 0 ||
                string.IsNullOrWhiteSpace(
                    saved.itemID) ||
                !itemMap.TryGetValue(
                    saved.itemID, out ItemData item))
            {
                throw new Exception(
                    $"복원할 수 없는 슬롯: {i}"
                );
            }

            if (saved.amount >
                Mathf.Max(1, item.maxStack))
            {
                throw new Exception(
                    $"아이템 중첩 제한 초과: " +
                    saved.itemID
                );
            }

            decoded.slots[i].item = item;

            decoded.slots[i].amount =
                saved.amount;
        }

        decoded.claimedQuests =
            DecodeObjectives(
                data.claimedQuestIDs,
                objectiveMap
            );

        decoded.achievements =
            DecodeObjectives(
                data.unlockedAchievementIDs,
                objectiveMap
            );

        return decoded;
    }

    private static ObjectiveData[] DecodeObjectives(
        string[] ids,
        Dictionary<string, ObjectiveData> map
    )
    {
        if (ids == null)
        {
            throw new Exception(
                "목표 저장 데이터가 누락되었습니다."
            );
        }

        List<ObjectiveData> result =
            new List<ObjectiveData>();

        foreach (string id in ids)
        {
            if (string.IsNullOrWhiteSpace(id) ||
                !map.TryGetValue(
                    id, out ObjectiveData objective))
            {
                throw new Exception(
                    $"존재하지 않는 목표 ID: {id}"
                );
            }

            result.Add(objective);
        }

        return result.ToArray();
    }

    public static bool LoadFromDisk()
    {
        if (!SaveSystem.TryLoad(
            out SaveData data))
        {
            return false;
        }

        try
        {
            Decode(data);

            if (!Application.CanStreamedLevelBeLoaded(
                data.sceneName))
            {
                throw new Exception(
                    $"존재하지 않는 씬: {data.sceneName}"
                );
            }

            checkpoint = data;

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError(
                $"저장 데이터 검사 실패: {e.Message}"
            );

            return false;
        }
    }

    public static bool Restore(
        string currentScene,
        GridUnit player,
        Inventory inventory,
        ProgressManager progress
    )
    {
        if (!HasData)
            return true;

        if (checkpoint.sceneName != currentScene)
        {
            Debug.LogError(
                "저장된 스테이지와 현재 씬이 다릅니다."
            );

            return false;
        }

        try
        {
            DecodedData decoded =
                Decode(checkpoint);

            if (!inventory.RestoreSlots(
                decoded.slots))
            {
                return false;
            }

            player.RestoreHP(
                checkpoint.currentHP
            );

            progress.RestoreProgress(
                checkpoint.killCount,
                checkpoint.obtainedFirstItem,
                decoded.claimedQuests,
                decoded.achievements
            );

            Debug.Log(
                $"체크포인트 복원 완료: {currentScene}"
            );

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError(
                $"데이터 복원 실패: {e.Message}"
            );

            return false;
        }
    }

    public static void Reset()
    {
        checkpoint = null;
    }
}