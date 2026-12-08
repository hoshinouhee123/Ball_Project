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

    [Header("시스템 연결")]
    [SerializeField] private TurnManager turnManager;

    public void StartGame()
    {
        if (!CanLoadScene(firstStageScene))
            return;

        RunData.Reset();

        LoadScene(firstStageScene);
    }

    public void RestartStage()
    {
        string currentScene =
            SceneManager.GetActiveScene().name;

        if (!CanLoadScene(currentScene))
            return;


        LoadScene(currentScene);
    }

    public void NextStage()
    {
        if (!CanLoadScene(nextStageScene))
            return;

        if (turnManager == null)
        {
            Debug.LogError(
                "TurnManager가 연결되지 않았습니다."
            );

            return;
        }

        if (!turnManager.SaveForNextStage(
            nextStageScene))
        {
            Debug.LogWarning(
                "다음 스테이지로 이동할 수 없습니다."
            );

            return;
        }

        LoadScene(nextStageScene);
    }

    public void MainMenu()
    {
        if (!CanLoadScene(mainMenuScene))
            return;

        RunData.Reset();

        LoadScene(mainMenuScene);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    private bool CanLoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning(
                "씬 이름이 설정되지 않았습니다."
            );

            return false;
        }

        if (!Application.CanStreamedLevelBeLoaded(
            sceneName))
        {
            Debug.LogError(
                $"씬을 불러올 수 없습니다: {sceneName}"
            );

            return false;
        }

        return true;
    }

    private void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(sceneName);
    }
}