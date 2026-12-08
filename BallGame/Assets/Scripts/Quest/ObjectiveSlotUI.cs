using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ObjectiveSlotUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text rewardText;

    [SerializeField] private Slider progressBar;
    [SerializeField] private Button claimButton;

    private ObjectiveData data;
    private ProgressManager manager;
    private bool isAchievement;

    private Action<string> showMessage;

    public void Bind(
        ObjectiveData objective,
        ProgressManager progressManager,
        bool achievement,
        Action<string> messageCallback
    )
    {
        data = objective;
        manager = progressManager;
        isAchievement = achievement;

        showMessage = messageCallback;

        claimButton.onClick.RemoveAllListeners();
        claimButton.onClick.AddListener(ClaimReward);

        Refresh();
    }

    public void Refresh()
    {
        if (data == null || manager == null)
            return;

        nameText.text = data.objectiveName;
        descriptionText.text = data.description;

        if (icon != null)
        {
            icon.sprite = data.icon;
            icon.enabled = data.icon != null;
        }

        bool finished = isAchievement
            ? manager.IsUnlocked(data)
            : manager.IsClaimed(data);

        int progress = finished
            ? data.Goal
            : Mathf.Clamp(
                manager.GetProgress(data),
                0,
                data.Goal
            );

        progressText.text =
            $"{progress} / {data.Goal}";

        if (progressBar != null)
        {
            progressBar.minValue = 0;
            progressBar.maxValue = data.Goal;
            progressBar.value = progress;

            progressBar.interactable = false;
        }

        if (isAchievement)
        {
            RefreshAchievement();
        }
        else
        {
            RefreshQuest();
        }
    }
    private void RefreshQuest()
    {
        bool completed = manager.IsCompleted(data);
        bool claimed = manager.IsClaimed(data);

        claimButton.gameObject.SetActive(!claimed);

        claimButton.interactable =
            completed && !claimed;

        if (data.rewardItem != null)
        {
            rewardText.text =
                $"보상: {data.rewardItem.itemName}" +
                $" × {Mathf.Max(1, data.rewardAmount)}";
        }
        else
        {
            rewardText.text = "아이템 보상 없음";
        }

        if (claimed)
        {
            statusText.text = "완료";
        }
        else if (completed)
        {
            statusText.text = "보상 수령 가능";
        }
        else
        {
            statusText.text = "진행 중";
        }
    }

    private void RefreshAchievement()
    {
        bool unlocked = manager.IsUnlocked(data);

        claimButton.gameObject.SetActive(false);

        rewardText.text = "";

        statusText.text = unlocked
            ? "달성 완료"
            : "미달성";
    }

    private void ClaimReward()
    {
        manager.TryClaimReward(
            data,
            out string message
        );

        showMessage?.Invoke(message);

        Refresh();
    }
}