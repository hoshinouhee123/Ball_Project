
using UnityEngine;
using DG.Tweening;

public class SilhouetteTransition : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private RectTransform transitionPanel;
    [SerializeField] private RectTransform wipeMask;
    [SerializeField] private RectTransform finalImage;

    [Header("Transition Settings")]
    [SerializeField] private float duration = 1.2f;
    [SerializeField] private Ease ease = Ease.Linear;

    private Tween wipeTween;

    private void Start()
    {
        ResetTransition();
    }

    private void SetupRectTransforms()
    {
        Canvas.ForceUpdateCanvases();

        float screenWidth = transitionPanel.rect.width;

        wipeMask.anchorMin = new Vector2(1f, 0f);
        wipeMask.anchorMax = new Vector2(1f, 1f);
        wipeMask.pivot = new Vector2(1f, 0.5f);
        wipeMask.anchoredPosition = Vector2.zero;

        wipeMask.sizeDelta = Vector2.zero;

        finalImage.anchorMin = new Vector2(1f, 0f);
        finalImage.anchorMax = new Vector2(1f, 1f);
        finalImage.pivot = new Vector2(1f, 0.5f);
        finalImage.anchoredPosition = Vector2.zero;

        finalImage.sizeDelta = new Vector2(screenWidth, 0f);
    }

    public void PlayTransition()
    {
        wipeTween?.Kill();

        SetupRectTransforms();

        float screenWidth = transitionPanel.rect.width;

        wipeMask.gameObject.SetActive(true);

        wipeTween = wipeMask
            .DOSizeDelta(
                new Vector2(screenWidth, 0f),
                duration
            )
            .SetEase(ease)
            .SetUpdate(true);
    }

    public void ReverseTransition()
    {
        wipeTween?.Kill();

        wipeTween = wipeMask
            .DOSizeDelta(Vector2.zero, duration)
            .SetEase(ease)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                wipeMask.gameObject.SetActive(false);
            });
    }

    public void ResetTransition()
    {
        wipeTween?.Kill();

        SetupRectTransforms();

        wipeMask.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        wipeTween?.Kill();
    }
}
