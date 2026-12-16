using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenuUI : MonoBehaviour
{
    public GameObject pausePanel;
    public Button resumeButton;
    public Button exitToMenuButton;

    public static bool IsGamePaused { get; private set; } = false;

    private void Start()
    {
        IsGamePaused = false;

        if (pausePanel != null) pausePanel.SetActive(false);

        if (resumeButton != null)
        {
            resumeButton.onClick.AddListener(ResumeGame);
        }

        if (exitToMenuButton != null)
        {
            exitToMenuButton.onClick.AddListener(ExitToMainMenu);
        }
    }

    private void Update()
    {
        if (GameInput.Instance != null && GameInput.Instance.GetPausePressed())
        {
            TogglePause();
        }
    }

    public void TogglePause()
    {
        if (IsGamePaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    private void PauseGame()
    {
        IsGamePaused = true;

        if (pausePanel != null)
        {
            pausePanel.SetActive(true);
        }
    }

    public void ResumeGame()
    {
        IsGamePaused = false;

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
    }

    public async void ExitToMainMenu()
    {
        IsGamePaused = false;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (resumeButton != null) resumeButton.interactable = false;
        if (exitToMenuButton != null) exitToMenuButton.interactable = false;

        if (NetworkManagerUI.Instance != null)
        {
            await NetworkManagerUI.Instance.LeaveAndShutdownToMenu();
        }
        else if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
            Destroy(NetworkManager.Singleton.gameObject);
        }

        await Task.Yield();
        await Task.Yield();

        //Грузинское меню
        SceneManager.LoadScene("MainScene");
    }
}
