using UnityEngine;

public static class RunData
{
    private static string targetScene;

    private static int savedHP;

    private static InventorySlot[] savedInventory;

    private static int savedKillCount;
    private static bool savedFirstItem;

    private static ObjectiveData[] savedClaimedQuests;
    private static ObjectiveData[] savedAchievements;

    public static bool HasData { get; private set; }

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        Reset();
    }

    public static void Save(
        string nextScene,
        GridUnit player,
        Inventory inventory,
        ProgressManager progress
    )
    {
        targetScene = nextScene;

        savedHP = player.CurrentHP;

        savedInventory = inventory.CaptureSlots();

        savedKillCount = progress.KillCount;
        savedFirstItem = progress.ObtainedFirstItem;

        savedClaimedQuests =
            progress.CaptureClaimedQuests();

        savedAchievements =
            progress.CaptureAchievements();

        HasData = true;

        Debug.Log(
            $"플레이 데이터 저장 완료: {nextScene}"
        );
    }

    public static bool Restore(
        string currentScene,
        GridUnit player,
        Inventory inventory,
        ProgressManager progress
    )
    {
        if (!HasData || targetScene != currentScene)
            return true;

        if (!inventory.RestoreSlots(savedInventory))
        {
            Debug.LogError(
                "인벤토리 데이터 복원에 실패했습니다."
            );

            return false;
        }

        player.RestoreHP(savedHP);

        progress.RestoreProgress(
            savedKillCount,
            savedFirstItem,
            savedClaimedQuests,
            savedAchievements
        );

        Debug.Log(
            $"플레이 데이터 복원 완료: {currentScene}"
        );

        return true;
    }

    public static void Reset()
    {
        HasData = false;

        targetScene = null;

        savedHP = 0;
        savedInventory = null;

        savedKillCount = 0;
        savedFirstItem = false;

        savedClaimedQuests = null;
        savedAchievements = null;
    }
}