using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

[RequireComponent(typeof(CanvasGroup))]
public class ResultPanelEffect : MonoBehaviour
{
    [Header("UI 연결")]
    [SerializeField] private RectTransform content;
    [SerializeField] private Image flashImage;

    [Header("등장 설정")]
    [SerializeField] private float delay = 0.22f;
    [SerializeField] private float appearDuration = 0.12f;
    [SerializeField] private float slideDistance = 100f;

    [Header("충격 설정")]
    [SerializeField] private float shakeDuration = 0.24f;
    [SerializeField] private float panelShakeStrength = 15f;

    [Header("배경 페이드인")]
    [SerializeField] private Image backgroundImage;

    [SerializeField] private float backgroundFadeDuration = 0.18f;

    [Header("플래시 설정")]
    [SerializeField] private float flashDuration = 0.14f;

    [SerializeField] private float backgroundFadeDelay = 0f;

    private float originalBackgroundAlpha;

    [SerializeField]
    private float cameraShakeStrength = 0.2f;

    [SerializeField, Range(0f, 1f)]
    private float flashAlpha = 0.55f;

    private CanvasGroup canvasGroup;
    private Sequence sequence;

    private Vector2 originalPosition;
    private Vector3 originalScale;

    private bool cached;
    private bool shown;

    private void Cache()
    {
        if (cached)
            return;

        canvasGroup = GetComponent<CanvasGroup>();

        originalPosition =
            content.anchoredPosition;

        originalScale =
            content.localScale;

        if (flashImage != null)
        {
            flashImage.raycastTarget = false;
        }

        if (backgroundImage != null)
        {
            originalBackgroundAlpha =
                backgroundImage.color.a;
        }

        cached = true;
    }

    public void Show()
    {
        if (shown)
            return;

        if (content == null)
        {
            Debug.LogError(
                "Content가 연결되지 않았습니다."
            );

            gameObject.SetActive(true);
            return;
        }

        Cache();

        sequence?.Kill();

        shown = true;

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = true;

        content.anchoredPosition =
            originalPosition +
            Vector2.right * slideDistance;

        content.localScale =
            originalScale * 0.9f;

        SetFlashAlpha(0f);

        // 배경을 처음에는 투명하게 설정
        if (backgroundImage != null)
        {
            Color color = backgroundImage.color;

            color.a = 0f;

            backgroundImage.color = color;
        }

        gameObject.SetActive(true);

        sequence = DOTween.Sequence()
            .SetUpdate(true);

        // 잠깐의 정적
        sequence.AppendInterval(delay);

        // 촤락 효과음
        sequence.AppendCallback(() =>
        {
            AudioManager.Instance?.PlaySfx(
                GameSfx.Transition
            );
        });

        // 빠른 등장
        sequence.Append(
            canvasGroup.DOFade(
                1f,
                appearDuration
            ).SetEase(Ease.OutQuad)
        );

        sequence.Join(
            content.DOAnchorPos(
                originalPosition,
                appearDuration
            ).SetEase(Ease.OutExpo)
        );

        sequence.Join(
            content.DOScale(
                originalScale,
                appearDuration
            ).SetEase(Ease.OutExpo)
        );

        // 충격이 발생하는 시점 기록
        float impactTime = sequence.Duration();

        // 충격 순간
        sequence.AppendCallback(() =>
        {
            AudioManager.Instance?.PlaySfx(
                GameSfx.Impact
            );

            CameraShake.Instance?.Shake(
                cameraShakeStrength
            );

            SetFlashAlpha(flashAlpha);
        });

        // 패널 흔들림
        sequence.Append(
            content.DOShakeAnchorPos(
                shakeDuration,
                panelShakeStrength,
                12,
                90f,
                false,
                true
            )
        );

        // 크기 반동
        sequence.Join(
            content.DOPunchScale(
                originalScale * 0.06f,
                shakeDuration,
                4,
                0.6f
            )
        );

        // 플래시가 서서히 사라짐
        if (flashImage != null)
        {
            sequence.Insert(
                impactTime,
                DOVirtual.Float(
                    flashAlpha,
                    0f,
                    flashDuration,
                    SetFlashAlpha
                ).SetEase(Ease.OutQuad)
            );
        }

        // 플래시가 끝난 이후 배경 페이드인
        if (backgroundImage != null)
        {
            sequence.Insert(
                impactTime +
                flashDuration +
                backgroundFadeDelay,

                backgroundImage.DOFade(
                    originalBackgroundAlpha,
                    backgroundFadeDuration
                ).SetEase(Ease.OutQuad)
            );
        }

        sequence.OnComplete(() =>
        {
            RestoreTransform();

            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;

            SetFlashAlpha(0f);
        });
    }

    private void SetFlashAlpha(float alpha)
    {
        if (flashImage == null)
            return;

        Color color = flashImage.color;
        color.a = alpha;

        flashImage.color = color;
    }

    private void RestoreTransform()
    {
        if (!cached || content == null)
            return;

        content.anchoredPosition =
            originalPosition;

        content.localScale =
            originalScale;
    }

    private void OnDisable()
    {
        sequence?.Kill();
        sequence = null;

        if (shown)
        {
            RestoreTransform();
        }

        shown = false;

        SetFlashAlpha(0f);

        if (cached && backgroundImage != null)
        {
            Color color = backgroundImage.color;

            color.a = originalBackgroundAlpha;

            backgroundImage.color = color;
        }
    }
}