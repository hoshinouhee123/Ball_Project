using System;

[Serializable]
public class SaveSlotData
{
    public string itemID;
    public int amount;
}

[Serializable]
public class SaveData
{
    public int version;

    public string sceneName;

    public int currentHP;

    public SaveSlotData[] inventorySlots;

    public int killCount;
    public bool obtainedFirstItem;

    public string[] claimedQuestIDs;
    public string[] unlockedAchievementIDs;
}