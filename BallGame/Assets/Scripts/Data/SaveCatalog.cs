using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "SaveCatalog",
    menuName = "Save/Save Catalog"
)]
public class SaveCatalog : ScriptableObject
{
    [Header("모든 아이템")]
    public ItemData[] items;

    [Header("모든 퀘스트와 업적")]
    public ObjectiveData[] objectives;

    public Dictionary<string, ItemData> BuildItemMap()
    {
        Dictionary<string, ItemData> map =
            new Dictionary<string, ItemData>();

        foreach (ItemData item in items)
        {
            if (item == null)
                continue;

            if (string.IsNullOrWhiteSpace(item.itemID))
            {
                throw new Exception(
                    $"아이템 ID가 비어 있습니다: {item.name}"
                );
            }

            if (map.ContainsKey(item.itemID))
            {
                throw new Exception(
                    $"중복 아이템 ID: {item.itemID}"
                );
            }

            map.Add(item.itemID, item);
        }

        return map;
    }

    public Dictionary<string, ObjectiveData>
        BuildObjectiveMap()
    {
        Dictionary<string, ObjectiveData> map =
            new Dictionary<string, ObjectiveData>();

        foreach (ObjectiveData data in objectives)
        {
            if (data == null)
                continue;

            if (string.IsNullOrWhiteSpace(
                data.objectiveID))
            {
                throw new Exception(
                    $"목표 ID가 비어 있습니다: {data.name}"
                );
            }

            if (map.ContainsKey(data.objectiveID))
            {
                throw new Exception(
                    $"중복 목표 ID: {data.objectiveID}"
                );
            }

            map.Add(data.objectiveID, data);
        }

        return map;
    }
}