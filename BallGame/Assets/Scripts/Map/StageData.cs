using UnityEngine;

[CreateAssetMenu(
    fileName = "NewStage",
    menuName = "Stage/Stage Data"
)]
public class StageData : ScriptableObject
{
    [Header("스테이지 정보")]
    public string stageName;

    [TextArea(3, 8)]
    public string missionDescription;

    [Header("스테이지 시작 대화")]
    public DialogueData introDialogue;

    [Header("적 처치 조건")]
    public bool requireAllEnemies = true;

    [Min(0)]
    public int requiredEnemyKills = 0;

    [Header("아이템 조건")]
    public ItemData requiredItem;

    [Min(1)]
    public int requiredAmount = 1;

    [Header("퀘스트 조건")]
    public ObjectiveData requiredQuest;
}