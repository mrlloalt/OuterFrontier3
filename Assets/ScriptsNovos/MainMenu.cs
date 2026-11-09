using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.Audio;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    public string gameSceneName = "SampleScene";

    [Header("Painéis")]
    [Tooltip("Painel do menu principal. Se vazio, usa o próprio objeto onde este script está.")]
    public GameObject mainPanel;
    [Tooltip("Tela Carregar Jogo (novo).")]
    public GameObject loadPanel;
    public GameObject settingsPanel;

    [Header("Outros")]
    public FadeController fadeController;
    public AudioMixer audioMixer;

    private bool loadingGame = false;

    GameObject MainPanel
    {
        get { return mainPanel != null ? mainPanel : gameObject; }
    }

    void Start()
    {
        // Garante o estado inicial: só o menu principal visível
        ShowPanel(MainPanel);

        // Destrava a seleção (caso o menu tenha sido recarregado)
        BrushButton.SelectionLocked = false;

        // Aplica os volumes salvos (Geral, Música, Efeitos) logo que o menu abre
        VolumeSettings.ApplyAll(audioMixer);
    }

    // ---------------------------------------------------------
    // Jogo
    // ---------------------------------------------------------

    [Header("Continuar")]
    [Tooltip("Botao Continuar. Se vazio, procura 'Btn_Continuar' dentro deste objeto.")]
    public Button continueButton;

    void Awake()
    {
        if (continueButton == null)
        {
            Transform t = transform.Find("Btn_Continuar");
            if (t != null) continueButton = t.GetComponent<Button>();
        }
    }

    void OnEnable()
    {
        RefreshContinue();
    }

    /// <summary>Continuar so fica ativo se ha um jogo em andamento (voltou pro menu pelo pause sem fechar o jogo).</summary>
    public void RefreshContinue()
    {
        if (continueButton != null)
            continueButton.interactable = SaveManager.HasSession;
    }

    public void ContinueGame()
    {
        if (loadingGame || !SaveManager.HasSession) return;

        loadingGame = true;
        BrushButton.SelectionLocked = true;

        // MainMenu mora no MainMenuPanel (que pode estar desligado): a corrotina roda no FadeController
        MonoBehaviour host = fadeController != null ? (MonoBehaviour)fadeController : this;
        host.StartCoroutine(LoadSessionWithFade());
    }

    private IEnumerator LoadSessionWithFade()
    {
        if (fadeController != null)
            yield return fadeController.FadeOut();

        if (!SaveManager.BeginLoadSession())
        {
            BrushButton.SelectionLocked = false;
            loadingGame = false;
            RefreshContinue();
            if (fadeController != null)
                yield return fadeController.FadeIn();
            yield break;
        }

        yield return null;

        if (fadeController != null)
            yield return fadeController.FadeIn();
    }

    public void NewGame()
    {
        if (loadingGame) return;

        PlayerInventory.ResetAll();
        SaveManager.ResetWorldState();

        loadingGame = true;

        if (CheckpointManager.Instance != null)
            CheckpointManager.Instance.ClearCheckpoint();

        PlayerHunger.ResetSavedHunger();

        // Trava o destaque no botão clicado durante o fade
        BrushButton.SelectionLocked = true;

        StartCoroutine(LoadGameWithFade(true));
    }

    /// <summary>Carrega o save do slot (0, 1 ou 2). Usado pela tela Carregar Jogo e pelo Continuar.</summary>
    public void LoadSlot(int slot)
    {
        if (loadingGame) return;
        if (!SaveManager.HasSave(slot)) return;

        loadingGame = true;
        BrushButton.SelectionLocked = true;

        // Este script mora no MainMenuPanel, que fica DESLIGADO enquanto o painel Carregar Jogo
        // esta aberto (uma corrotina nao inicia em objeto desligado). Entao ela roda no FadeController,
        // que esta sempre ativo.
        MonoBehaviour host = fadeController != null ? (MonoBehaviour)fadeController : this;
        host.StartCoroutine(LoadSlotWithFade(slot));
    }


    private IEnumerator LoadSlotWithFade(int slot)
    {
        if (fadeController != null)
            yield return fadeController.FadeOut();

        if (!SaveManager.BeginLoad(slot))
        {
            // Falhou (arquivo ruim ou cena fora das Build Settings): volta ao menu
            BrushButton.SelectionLocked = false;
            loadingGame = false;
            if (fadeController != null)
                yield return fadeController.FadeIn();
            yield break;
        }

        yield return null;

        if (fadeController != null)
            yield return fadeController.FadeIn();
    }


    private IEnumerator LoadGameWithFade(bool newGame)
    {
        yield return StartCoroutine(
            fadeController.FadeOut()
        );

        SceneManager.LoadScene(gameSceneName);

        yield return null;

        yield return StartCoroutine(
            fadeController.FadeIn()
        );
    }

    public void QuitGame()
    {
        Debug.Log("Saindo do jogo...");
        Application.Quit();
    }

    // ---------------------------------------------------------
    // Navegação entre painéis
    // ---------------------------------------------------------

    public void OpenLoadGame() { ShowPanel(loadPanel); }
    public void CloseLoadGame() { ShowPanel(MainPanel); }

    public void OpenSettings() { ShowPanel(settingsPanel); }
    public void CloseSettings() { ShowPanel(MainPanel); }

    // Mantido só para não quebrar OnClick antigo que apontava para Settings()
    public void Settings() { OpenSettings(); }

    void ShowPanel(GameObject target)
    {
        GameObject main = MainPanel;

        // Ativa o alvo primeiro; depois desliga os outros.
        // (Este script pode estar no próprio painel principal, então
        // desligar o main não interrompe o método.)
        if (target != null) target.SetActive(true);

        if (main != null && main != target) main.SetActive(false);
        if (loadPanel != null && loadPanel != target) loadPanel.SetActive(false);
        if (settingsPanel != null && settingsPanel != target) settingsPanel.SetActive(false);
    }

    // ---------------------------------------------------------
    // Áudio
    // ---------------------------------------------------------

    public void SetMusicVolume(float volume)
    {
        // Clamp: Log10(0) = -infinito, o que quebra o AudioMixer
        audioMixer.SetFloat(
            "MusicVolume",
            Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20f
        );
    }
}