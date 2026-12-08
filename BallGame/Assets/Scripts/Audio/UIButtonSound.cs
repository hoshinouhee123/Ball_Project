using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class UIButtonSound : MonoBehaviour
{
    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();

        button.onClick.AddListener(PlaySound);
    }

    private void PlaySound()
    {
        AudioManager.Instance?.PlaySfx(
            GameSfx.ButtonClick
        );
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(
                PlaySound
            );
        }
    }
}