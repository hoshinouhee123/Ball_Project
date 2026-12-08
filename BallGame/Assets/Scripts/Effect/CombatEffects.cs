using System;
using System.Collections;
using UnityEngine;
using DG.Tweening;

public class CombatEffects : MonoBehaviour
{
    [Header("캐릭터 설정")]
    [SerializeField] private bool isPlayer;
    [SerializeField] private Transform visualPivot;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("데미지 팝업")]
    [SerializeField] private DamagePopup damagePopupPrefab;
    [SerializeField]
    private Vector3 popupOffset =
        new Vector3(0f, 0.65f, 0f);

    [Header("피격 설정")]
    [SerializeField]
    private Color hitColor =
        new Color(1f, 0.25f, 0.25f);

    [SerializeField] private float hitDuration = 0.15f;
    [SerializeField] private float shakeStrength = 0.08f;

    [Header("사망 설정")]
    [SerializeField] private float deathDuration = 0.3f;

    [Header("카메라")]
    [SerializeField] private float cameraShakeStrength = 0.12f;

    [Header("플레이어 전용 효과음")]
    [SerializeField] private AudioClip playerDamageSound;

    private Sequence effectSequence;

    private Vector3 originalPosition;
    private Vector3 originalScale;
    private Color originalColor;

    private bool initialized;

    private void Awake()
    {
        if (visualPivot == null || spriteRenderer == null)
        {
            Debug.LogWarning(
                $"{name}: CombatEffects 연결을 확인하세요."
            );

            return;
        }

        originalPosition = visualPivot.localPosition;
        originalScale = visualPivot.localScale;
        originalColor = spriteRenderer.color;

        initialized = true;
    }

    public void PlayDamage(
        int damage,
        bool lethal,
        Action onFinished = null
    )
    {
        // 시야 밖에서는 연출을 재생하지 않음
        if (!initialized || !spriteRenderer.enabled)
        {
            onFinished?.Invoke();
            return;
        }

        effectSequence?.Kill();

        ResetVisual();

        SpawnDamagePopup(damage);
        PlayDamageSound(lethal);

        // 플레이어가 맞았을 때만 카메라 흔들기
        if (isPlayer)
        {
            CameraShake.Instance?.Shake(
                lethal
                    ? cameraShakeStrength * 2f
                    : cameraShakeStrength
            );
        }

        // 피격 순간 붉게 변경
        spriteRenderer.color = new Color(
            hitColor.r,
            hitColor.g,
            hitColor.b,
            originalColor.a
        );

        effectSequence = DOTween.Sequence();

        // 색상 복원
        effectSequence.Append(
            spriteRenderer.DOColor(
                originalColor,
                hitDuration
            ).SetEase(Ease.OutQuad)
        );

        // 캐릭터 흔들림
        effectSequence.Join(
            visualPivot.DOShakePosition(
                hitDuration,
                new Vector3(
                    shakeStrength,
                    shakeStrength * 0.4f,
                    0f
                ),
                12,
                90f
            )
        );

        // 사망 연출
        if (lethal)
        {
            effectSequence.Append(
                visualPivot.DOScale(
                    originalScale * 0.05f,
                    deathDuration
                ).SetEase(Ease.InBack)
            );

            effectSequence.Join(
                spriteRenderer.DOFade(
                    0f,
                    deathDuration
                ).SetEase(Ease.InQuad)
            );
        }

        effectSequence.OnComplete(() =>
        {
            effectSequence = null;

            if (!lethal)
            {
                ResetVisual();
            }

            onFinished?.Invoke();
        });
    }

    private void SpawnDamagePopup(int damage)
    {
        if (damagePopupPrefab == null)
            return;

        DamagePopup popup = Instantiate(
            damagePopupPrefab,
            transform.position + popupOffset,
            Quaternion.identity
        );

        popup.Play(
            damage,
            isPlayer,
            spriteRenderer.sortingLayerID
        );
    }

    private void PlayDamageSound(bool lethal)
    {
        if (isPlayer && playerDamageSound != null)
        {
            AudioManager.Instance?.PlaySfx(
                playerDamageSound
            );

            return;
        }

        AudioManager.Instance?.PlaySfx(
            lethal
                ? GameSfx.Death
                : GameSfx.Hit
        );
    }

    // 공격자가 피격 연출이 끝날 때까지 대기
    public IEnumerator WaitForFeedback()
    {
        Sequence current = effectSequence;

        if (current != null && current.IsActive())
        {
            yield return current.WaitForCompletion();
        }
    }

    private void ResetVisual()
    {
        if (!initialized)
            return;

        visualPivot.localPosition = originalPosition;
        visualPivot.localScale = originalScale;
        spriteRenderer.color = originalColor;
    }

    private void OnDisable()
    {
        effectSequence?.Kill();
        effectSequence = null;

        ResetVisual();
    }
}