using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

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

    [Header("메인 메뉴 UI")]
    [SerializeField] private Button continueButton;
    [SerializeField] private TMP_Text saveStatusText;

    private bool isLoading;

    private void Start()
    {
        RefreshContinueButton();
    }

    public void RefreshContinueButton()
    {
        if (continueButton != null)
        {
            continueButton.interactable =
                SaveSystem.HasSave;
        }
    }

    public void StartGame()
    {
        if (isLoading ||
            !CanLoadScene(firstStageScene))
        {
            return;
        }

        RunData.Reset();

        LoadScene(firstStageScene);
    }

    public void ContinueGame()
    {
        if (isLoading)
            return;

        if (!RunData.LoadFromDisk())
        {
            ShowStatus(
                "저장 데이터를 불러올 수 없습니다."
            );

            return;
        }

        string savedScene = RunData.SavedScene;

        if (!CanLoadScene(savedScene))
            return;

        LoadScene(savedScene);
    }

    public void RestartStage()
    {
        if (isLoading)
            return;

        string currentScene =
            SceneManager.GetActiveScene().name;

        if (!CanLoadScene(currentScene))
            return;

        LoadScene(currentScene);
    }

    public void NextStage()
    {
        if (isLoading ||
            !CanLoadScene(nextStageScene))
        {
            return;
        }

        if (turnManager == null)
        {
            ShowStatus(
                "TurnManager가 연결되지 않았습니다."
            );

            return;
        }

        if (!turnManager.SaveForNextStage(
            nextStageScene))
        {
            ShowStatus(
                "저장 실패 또는 클리어 조건 미충족"
            );

            return;
        }

        LoadScene(nextStageScene);
    }

    public void MainMenu()
    {
        if (isLoading ||
            !CanLoadScene(mainMenuScene))
        {
            return;
        }

        RunData.Reset();

        LoadScene(mainMenuScene);
    }
    public void FinishGame()
    {
        if (isLoading ||
            !CanLoadScene(mainMenuScene))
        {
            return;
        }

        if (turnManager == null ||
            !turnManager.IsStageCleared)
        {
            return;
        }

        if (!SaveSystem.DeleteSave())
        {
            ShowStatus(
                "저장 파일 삭제에 실패했습니다."
            );

            return;
        }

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
            ShowStatus(
                "씬 이름이 설정되지 않았습니다."
            );

            return false;
        }

        if (!Application.CanStreamedLevelBeLoaded(
            sceneName))
        {
            ShowStatus(
                $"존재하지 않는 씬: {sceneName}"
            );

            return false;
        }

        return true;
    }

    private void LoadScene(string sceneName)
    {
        isLoading = true;

        Time.timeScale = 1f;

        SceneManager.LoadScene(sceneName);
    }

    private void ShowStatus(string message)
    {
        if (saveStatusText != null)
        {
            saveStatusText.text = message;
        }

        Debug.LogWarning(message);
    }
}