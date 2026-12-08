using UnityEngine;
using TMPro;
using DG.Tweening;

[RequireComponent(typeof(TextMeshPro))]
public class DamagePopup : MonoBehaviour
{
    [SerializeField] private float duration = 0.7f;
    [SerializeField] private float riseDistance = 0.65f;

    [SerializeField]
    private Color enemyDamageColor =
        Color.white;

    [SerializeField]
    private Color playerDamageColor =
        new Color(1f, 0.3f, 0.3f);

    private Sequence sequence;

    public void Play(
        int damage,
        bool isPlayer,
        int sortingLayerID
    )
    {
        TextMeshPro text = GetComponent<TextMeshPro>();

        MeshRenderer mesh =
            GetComponent<MeshRenderer>();

        if (mesh != null)
        {
            mesh.sortingLayerID = sortingLayerID;
            mesh.sortingOrder = 30;
        }

        text.text = damage.ToString();

        Color color = isPlayer
            ? playerDamageColor
            : enemyDamageColor;

        color.a = 1f;
        text.color = color;

        Vector3 originalScale = transform.localScale;

        transform.localScale = originalScale * 0.55f;

        transform.position += new Vector3(
            Random.Range(-0.1f, 0.1f),
            0f,
            0f
        );

        sequence = DOTween.Sequence();

        // 숫자가 빠르게 커짐
        sequence.Append(
            transform.DOScale(
                originalScale * 1.25f,
                0.09f
            ).SetEase(Ease.OutQuad)
        );

        // 원래 크기로 복귀
        sequence.Append(
            transform.DOScale(
                originalScale,
                0.12f
            ).SetEase(Ease.OutCubic)
        );

        // 위쪽으로 이동
        sequence.Insert(
            0f,
            transform.DOMoveY(
                transform.position.y + riseDistance,
                duration
            ).SetEase(Ease.OutQuad)
        );

        // 후반부 페이드아웃
        sequence.Insert(
            duration * 0.4f,
            DOVirtual.Float(
                1f,
                0f,
                duration * 0.6f,
                alpha =>
                {
                    Color c = text.color;
                    c.a = alpha;
                    text.color = c;
                }
            )
        );

        sequence.OnComplete(() =>
        {
            sequence = null;
            Destroy(gameObject);
        });
    }

    private void OnDestroy()
    {
        sequence?.Kill();
    }
}