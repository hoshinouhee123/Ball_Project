using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class SettingsUI : MonoBehaviour
{
    [Header("설정창")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform content;

    [Header("볼륨 슬라이더")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider sfxSlider;

    [Header("볼륨 표시 텍스트")]
    [SerializeField] private TMP_Text masterText;
    [SerializeField] private TMP_Text bgmText;
    [SerializeField] private TMP_Text sfxText;

    [Header("등장 애니메이션")]
    [SerializeField] private float duration = 0.18f;

    [Header("슬라이드 연출")]
    [SerializeField] private float slideDistance = 1920f;

    private Vector2 originalPosition;
    
    private Sequence sequence;

    private bool isOpen;

    private void Start()
    {
        originalPosition = content.anchoredPosition;

        ConfigureSlider(masterSlider);
        ConfigureSlider(bgmSlider);
        ConfigureSlider(sfxSlider);

        masterSlider.onValueChanged.AddListener(
            ChangeMasterVolume
        );

        bgmSlider.onValueChanged.AddListener(
            ChangeBGMVolume
        );

        sfxSlider.onValueChanged.AddListener(
            ChangeSFXVolume
        );

        RefreshSliders();

        settingsPanel.SetActive(false);
    }

    private void ConfigureSlider(Slider slider)
    {
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
    }

    private void RefreshSliders()
    {
        AudioManager audio = AudioManager.Instance;

        if (audio == null)
            return;

        masterSlider.SetValueWithoutNotify(
            audio.MasterVolume
        );

        bgmSlider.SetValueWithoutNotify(
            audio.BGMVolume
        );

        sfxSlider.SetValueWithoutNotify(
            audio.SFXVolume
        );

        RefreshText();
    }

    public void Open()
    {
        if (isOpen)
            return;

        sequence?.Kill();

        isOpen = true;

        RefreshSliders();

        settingsPanel.SetActive(true);

        canvasGroup.alpha = 1f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = true;

        content.anchoredPosition =
            originalPosition +
            Vector2.right * slideDistance;

        AudioManager.Instance?.PlaySfx(
            GameSfx.Transition
        );

        sequence = DOTween.Sequence()
            .SetUpdate(true);

        sequence.Append(
            content.DOAnchorPos(
                originalPosition,
                duration
            ).SetEase(Ease.OutExpo)
        );

        sequence.OnComplete(() =>
        {
            canvasGroup.interactable = true;
        });
    }

    public void Close()
    {
        if (!isOpen)
            return;

        isOpen = false;

        AudioManager.Instance?.SaveSettings();

        sequence?.Kill();

        canvasGroup.interactable = false;

        sequence = DOTween.Sequence()
            .SetUpdate(true);

        sequence.Append(
            content.DOAnchorPos(
                originalPosition +
                Vector2.right * slideDistance,
                duration
            ).SetEase(Ease.InCubic)
        );

        sequence.OnComplete(() =>
        {
            canvasGroup.blocksRaycasts = false;

            settingsPanel.SetActive(false);

            content.anchoredPosition =
                originalPosition;
        });
    }

    private void ChangeMasterVolume(float value)
    {
        AudioManager.Instance?.SetMasterVolume(
            value
        );

        RefreshText();
    }

    private void ChangeBGMVolume(float value)
    {
        AudioManager.Instance?.SetBGMVolume(
            value
        );

        RefreshText();
    }

    private void ChangeSFXVolume(float value)
    {
        AudioManager.Instance?.SetSFXVolume(
            value
        );

        RefreshText();
    }

    private void RefreshText()
    {
        if (masterText != null)
        {
            masterText.text =
                $"{Mathf.RoundToInt(masterSlider.value * 100)}%";
        }

        if (bgmText != null)
        {
            bgmText.text =
                $"{Mathf.RoundToInt(bgmSlider.value * 100)}%";
        }

        if (sfxText != null)
        {
            sfxText.text =
                $"{Mathf.RoundToInt(sfxSlider.value * 100)}%";
        }
    }

    public void ResetSettings()
    {
        AudioManager.Instance?.ResetVolume();

        RefreshSliders();
    }

    public void TestSFX()
    {
        AudioManager.Instance?.PlaySfx(
            GameSfx.Hit
        );
    }

    private void OnDestroy()
    {
        sequence?.Kill();

        if (masterSlider != null)
        {
            masterSlider.onValueChanged.RemoveListener(
                ChangeMasterVolume
            );
        }

        if (bgmSlider != null)
        {
            bgmSlider.onValueChanged.RemoveListener(
                ChangeBGMVolume
            );
        }

        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.RemoveListener(
                ChangeSFXVolume
            );
        }
    }
}