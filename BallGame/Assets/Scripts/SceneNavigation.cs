using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneNavigation : MonoBehaviour
{
    [Header("씬 이름")]
    [SerializeField]
    private string mainMenuScene = "MainMenuScene";

    [SerializeField]
    private string firstStageScene = "Stage01";

    [SerializeField]
    private string nextStageScene = "Stage02";

    public void StartGame()
    {
        LoadScene(firstStageScene);
    }

    public void RestartStage()
    {
        string currentScene =
            SceneManager.GetActiveScene().name;

        LoadScene(currentScene);
    }

    public void NextStage()
    {
        LoadScene(nextStageScene);
    }

    public void MainMenu()
    {
        LoadScene(mainMenuScene);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    private void LoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning(
                "이동할 씬이 설정되지 않았습니다."
            );

            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                $"씬을 불러올 수 없습니다: {sceneName}"
            );

            return;
        }

        Time.timeScale = 1f;

        SceneManager.LoadScene(sceneName);
    }
}