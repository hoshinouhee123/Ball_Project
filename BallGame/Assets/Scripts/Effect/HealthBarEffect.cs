using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class HealthBarEffect : MonoBehaviour
{
    [Header("대상 캐릭터")]
    [SerializeField] private GridUnit target;

    [Header("UI")]
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Slider damageSlider;
    [SerializeField] private TMP_Text hpText;

    [Header("연출 설정")]
    [SerializeField] private float healthDuration = 0.1f;
    [SerializeField] private float damageDelay = 0.25f;
    [SerializeField] private float damageDuration = 0.45f;

    private int previousHP = -1;
    private int previousMaxHP = -1;

    private Tween healthTween;
    private Tween damageTween;

    private void LateUpdate()
    {
        if (target == null ||
            healthSlider == null ||
            damageSlider == null)
        {
            return;
        }

        int currentHP = target.CurrentHP;
        int maxHP = target.MaxHP;

        // 최초 초기화 또는 최대 체력 변경
        if (previousHP == -1 ||
            previousMaxHP != maxHP)
        {
            healthTween?.Kill();
            damageTween?.Kill();

            healthSlider.maxValue = maxHP;
            damageSlider.maxValue = maxHP;

            healthSlider.value = currentHP;
            damageSlider.value = currentHP;

            previousHP = currentHP;
            previousMaxHP = maxHP;

            RefreshText();
            return;
        }

        if (currentHP == previousHP)
            return;

        healthTween?.Kill();
        damageTween?.Kill();

        // 피해를 받은 경우
        if (currentHP < previousHP)
        {
            healthTween = healthSlider
                .DOValue(currentHP, healthDuration)
                .SetEase(Ease.OutQuad);

            damageTween = damageSlider
                .DOValue(currentHP, damageDuration)
                .SetDelay(damageDelay)
                .SetEase(Ease.OutCubic);
        }
        else
        {
            // 회복
            healthSlider.value = currentHP;
            damageSlider.value = currentHP;
        }

        previousHP = currentHP;

        RefreshText();
    }

    private void RefreshText()
    {
        if (hpText != null)
        {
            hpText.text =
                $"{target.CurrentHP} / {target.MaxHP}";
        }
    }

    private void OnDisable()
    {
        healthTween?.Kill();
        damageTween?.Kill();

        previousHP = -1;
        previousMaxHP = -1;
    }
}