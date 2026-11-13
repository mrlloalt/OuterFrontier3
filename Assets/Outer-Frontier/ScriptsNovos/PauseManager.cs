using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseManager : MonoBehaviour
{
    public GameObject pausePanel;
    public string menuSceneName = "MainMenu";

    private bool isPaused = false;
    public static bool IsPaused { get; private set; } = false;

    void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
    }

    void Update()
    {
        // No menu principal o Esc não abre o pause
        if (SceneManager.GetActiveScene().name == menuSceneName) return;
        if (PauseSettingsMenu.EscapeConsumedThisFrame) return;
        if (PauseSaveMenu.EscapeConsumedThisFrame) return;
        if (CraftingNpc.IsMenuOpen || CraftingNpc.EscapeConsumedThisFrame)
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
            TogglePause();
    }

    void TogglePause()
    {
        if (isPaused) ResumeGame();
        else PauseGame();
    }

    void PauseGame()
    {
        isPaused = true;
        IsPaused = true;
        pausePanel.SetActive(true);
        BrushButton.SelectionLocked = false;
        Time.timeScale = 0f;
    }

    /// <summary>Ligue no OnClick do botão "Continuar".</summary>
    public void Resume()
    {
        if (!isPaused) return;
        ResumeGame();
    }

    void ResumeGame()
    {
        isPaused = false;
        IsPaused = false;
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
    }

    /// <summary>Ligue no OnClick do botão "Menu principal".</summary>
    public void ReturnToMenu()
    {
        SaveManager.CaptureSession();
        // Despausa por completo antes de sair
        ResumeGame();

        // Reaproveita o fade que o GameOverManager já faz ao voltar pro menu
        if (GameOverManager.Instance != null)
            GameOverManager.Instance.ReturnToMenu();
        else
            SceneManager.LoadScene(menuSceneName);
    }
}