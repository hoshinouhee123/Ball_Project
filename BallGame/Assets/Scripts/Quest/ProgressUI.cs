using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using DG.Tweening;

public class ProgressUI : MonoBehaviour
{
    [Header("시스템 연결")]
    [SerializeField] private ProgressManager manager;
    [SerializeField] private InventoryUI inventoryUI;

    [Header("메인 패널")]
    [SerializeField] private GameObject progressPanel;

    [Header("퀘스트 영역")]
    [SerializeField] private GameObject questList;
    [SerializeField] private Transform questContent;

    [Header("업적 영역")]
    [SerializeField] private GameObject achievementList;
    [SerializeField] private Transform achievementContent;

    [Header("슬롯 프리팹")]
    [SerializeField] private ObjectiveSlotUI slotPrefab;

    [Header("버튼")]
    [SerializeField] private Button questTab;
    [SerializeField] private Button achievementTab;
    [SerializeField] private Button closeButton;

    [Header("추가 UI - 선택 사항")]
    [SerializeField] private TMP_Text summaryText;
    [SerializeField] private TMP_Text notificationText;

    [Header("알림 연출")]
    [SerializeField] private float notificationSlideDistance = 600f;

    private Vector2 notificationOrigin;
    private Sequence notificationTween;

    private readonly List<ObjectiveSlotUI> slots =
        new List<ObjectiveSlotUI>();

    private bool showingAchievements;

    private Coroutine notificationRoutine;

    public bool IsOpen =>
        progressPanel != null &&
        progressPanel.activeSelf;

    private void Start()
    {
        CreateSlots(
            manager.Quests,
            questContent,
            false
        );

        CreateSlots(
            manager.Achievements,
            achievementContent,
            true
        );

        questTab.onClick.AddListener(OpenQuests);

        achievementTab.onClick.AddListener(
            OpenAchievements
        );

        closeButton.onClick.AddListener(Close);

        manager.OnChanged += Refresh;

        manager.OnAchievementUnlocked +=
            HandleAchievementUnlocked;

        progressPanel.SetActive(false);

        if (notificationText != null)
        {
            notificationOrigin =
        notificationText.rectTransform.anchoredPosition;

            notificationText.gameObject.SetActive(false);
        }

        Refresh();
    }

    private void OnDestroy()
    {
        notificationTween?.Kill();

        if (manager != null)
        {
            manager.OnChanged -= Refresh;

            manager.OnAchievementUnlocked -=
                HandleAchievementUnlocked;
        }
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (keyboard.qKey.wasPressedThisFrame)
        {
            if (IsOpen && !showingAchievements)
                Close();
            else
                OpenQuests();
        }
        else if (keyboard.jKey.wasPressedThisFrame)
        {
            if (IsOpen && showingAchievements)
                Close();
            else
                OpenAchievements();
        }

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (IsOpen)
                Close();
        }
    }

    private void CreateSlots(
        ObjectiveData[] objectives,
        Transform parent,
        bool achievement
    )
    {
        foreach (ObjectiveData data in objectives)
        {
            if (data == null)
                continue;

            ObjectiveSlotUI slot = Instantiate(
                slotPrefab,
                parent
            );

            slot.Bind(
                data,
                manager,
                achievement,
                ShowMessage
            );

            slots.Add(slot);
        }
    }

    public void OpenQuests()
    {
        OpenTab(false);
    }

    public void OpenAchievements()
    {
        OpenTab(true);
    }

    private void OpenTab(bool achievement)
    {
        if (!manager.CanOpen)
            return;

        if (inventoryUI != null &&
            inventoryUI.IsOpen)
        {
            return;
        }

        showingAchievements = achievement;

        progressPanel.SetActive(true);

        questList.SetActive(!achievement);
        achievementList.SetActive(achievement);

        questTab.interactable = achievement;
        achievementTab.interactable = !achievement;

        Refresh();
    }

    public void Close()
    {
        progressPanel.SetActive(false);
    }

    private void Refresh()
    {
        foreach (ObjectiveSlotUI slot in slots)
        {
            if (slot != null)
            {
                slot.Refresh();
            }
        }

        if (summaryText == null)
            return;

        ObjectiveData[] objectives =
            showingAchievements
            ? manager.Achievements
            : manager.Quests;

        int completed = 0;
        int total = 0;

        foreach (ObjectiveData data in objectives)
        {
            if (data == null)
                continue;

            total++;

            bool finished = showingAchievements
                ? manager.IsUnlocked(data)
                : manager.IsClaimed(data);

            if (finished)
                completed++;
        }

        summaryText.text =
            $"{completed} / {total} 완료";
    }

    private void HandleAchievementUnlocked(
    ObjectiveData data
)
    {
        AudioManager.Instance?.PlaySfx(
            GameSfx.Achievement
        );

        ShowMessage(
            $"업적 달성!\n{data.objectiveName}"
        );
    }

    public void ShowMessage(string message)
    {
        if (notificationText == null)
        {
            Debug.Log(message);
            return;
        }

        if (notificationRoutine != null)
        {
            StopCoroutine(notificationRoutine);
        }

        notificationRoutine = StartCoroutine(
            NotificationRoutine(message)
        );
    }

    private IEnumerator NotificationRoutine(string message)
    {
        notificationTween?.Kill();

        RectTransform rect =
            notificationText.rectTransform;

        notificationText.text = message;

        rect.anchoredPosition =
            notificationOrigin +
            Vector2.right * notificationSlideDistance;

        notificationText.gameObject.SetActive(true);

        notificationTween = DOTween.Sequence()
            .SetUpdate(true);

        // 빠른 등장
        notificationTween.Append(
            rect.DOAnchorPos(
                notificationOrigin,
                0.25f
            ).SetEase(Ease.OutExpo)
        );

        // 알림 유지
        notificationTween.AppendInterval(2.5f);

        // 퇴장
        notificationTween.Append(
            rect.DOAnchorPos(
                notificationOrigin +
                Vector2.right * notificationSlideDistance,
                0.2f
            ).SetEase(Ease.InCubic)
        );

        yield return notificationTween.WaitForCompletion();

        notificationTween = null;

        notificationText.gameObject.SetActive(false);

        rect.anchoredPosition = notificationOrigin;

        notificationRoutine = null;
    }
}