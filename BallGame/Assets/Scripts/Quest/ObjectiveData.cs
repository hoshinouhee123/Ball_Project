using UnityEngine;

public enum ObjectiveType
{
    DefeatEnemies, 
    OwnItem,     
    FirstItem      
}

[CreateAssetMenu(
    fileName = "NewObjective",
    menuName = "Progress/Objective Data"
)]
public class ObjectiveData : ScriptableObject
{
    [Header("기본 정보")]
    public string objectiveID;
    public string objectiveName;

    [TextArea(2, 5)]
    public string description;

    public Sprite icon;

    [Header("달성 조건")]
    public ObjectiveType objectiveType;

    [Min(1)]
    public int targetAmount = 1;

    public ItemData targetItem;

    [Header("퀘스트 보상")]
    public ItemData rewardItem;

    [Min(1)]
    public int rewardAmount = 1;

    public int Goal =>
        objectiveType == ObjectiveType.FirstItem
        ? 1
        : Mathf.Max(1, targetAmount);
}