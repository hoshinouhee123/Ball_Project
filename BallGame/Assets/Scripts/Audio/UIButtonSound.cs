using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class UIButtonSound : MonoBehaviour
{
    [Header("버튼 효과음")]
    [SerializeField] private AudioClip clickSound;

    private Button button;

    private void OnEnable()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(PlaySound);
    }

    public void PlaySound()
    {
        if (clickSound != null)
        {
            AudioManager.Instance?.PlaySfx(clickSound);
        }
        else
        {
            AudioManager.Instance?.PlaySfx(GameSfx.ButtonClick);
        }
    }

    private void OnDisable()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(PlaySound);
        }
    }
}