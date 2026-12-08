using UnityEngine;

public class MenuBGMTrigger : MonoBehaviour
{
    public void Play()
    {
        Debug.Log("BGM 버튼 클릭 감지");

        if (AudioManager.Instance == null)
        {
            Debug.LogError(
                "AudioManager가 존재하지 않습니다."
            );

            return;
        }

        AudioManager.Instance.PlayMainMenuBGM();
    }
}