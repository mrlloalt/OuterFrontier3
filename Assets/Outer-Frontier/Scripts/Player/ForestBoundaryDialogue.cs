using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Abre a interface real do Adulto (CraftingNpcUI) para confirmar a entrada na floresta.
/// A interface é criada pelo CraftingSceneView, no fluxo já usado pelo NPC.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public sealed class ForestBoundaryDialogue : MonoBehaviour
{
    [Header("Diálogo do Adulto")]
    [SerializeField, TextArea(2, 3)]
    private string question = "O caminho à frente leva à floresta. Quer ir agora?";
    [SerializeField] private string forestSceneName = "Forest";

    private bool hasAskedThisVisit;
    private bool enterForestAfterClosing;
    private bool sessionStarted;
    private CraftingSceneSession session;
    private PlayerMovement playerMovement;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || session != null || hasAskedThisVisit)
            return;

        if (PauseManager.IsPaused || GameOverManager.IsGameOver ||
            CraftingNpc.IsMenuOpen || SimpleDialogueUI.IsOpen)
            return;

        playerMovement = other.GetComponentInParent<PlayerMovement>();
        if (playerMovement == null)
            playerMovement = FindAnyObjectByType<PlayerMovement>();

        if (playerMovement == null)
        {
            Debug.LogError("[ForestBoundaryDialogue] PlayerMovement não encontrado.", this);
            return;
        }

        hasAskedThisVisit = true;
        enterForestAfterClosing = false;
        sessionStarted = false;

        session = new GameObject("ForestAdultDialogueSession").AddComponent<CraftingSceneSession>();
        session.Begin(this, playerMovement, BindAdultInterface, OnSessionClosed);
    }

    private bool BindAdultInterface(GameObject adultInterface)
    {
        if (adultInterface == null)
            return false;

        CraftingNpcUIReferences ui = adultInterface.GetComponent<CraftingNpcUIReferences>();
        if (ui == null || ui.homePanel == null || ui.conversationText == null ||
            ui.talkButton == null || ui.exitButton == null)
        {
            Debug.LogError("[ForestBoundaryDialogue] A interface real do Adulto está sem as referências necessárias.", this);
            return false;
        }

        // Mantém o retrato, a composição visual, as fontes e o estilo originais do Adulto.
        ui.homePanel.SetActive(true);
        if (ui.recipesPanel != null) ui.recipesPanel.SetActive(false);
        if (ui.recipeDetailsPanel != null) ui.recipeDetailsPanel.SetActive(false);

        if (ui.messageText != null)
            ui.messageText.text = string.Empty;

        ui.conversationText.text = question;

        // Reutiliza dois botões originais da tela inicial, sem criar botões ou painéis novos.
        SetButtonVisible(ui.shareFoodButton, false);
        SetButtonVisible(ui.craftButton, false);
        SetButtonVisible(ui.questionsButton, false);
        SetButtonVisible(ui.talkButton, true);
        SetButtonVisible(ui.exitButton, true);

        // Move as duas opções para os dois primeiros espaços da lista original.
        RectTransform yesRect = ui.talkButton.transform as RectTransform;
        RectTransform noRect = ui.exitButton.transform as RectTransform;
        if (yesRect != null) yesRect.anchoredPosition = new Vector2(924f, -58f);
        if (noRect != null) noRect.anchoredPosition = new Vector2(924f, -176f);

        SetButtonLabel(ui.talkButton, "SIM");
        SetButtonLabel(ui.exitButton, "NÃO");

        ui.talkButton.onClick.RemoveListener(ChooseYes);
        ui.exitButton.onClick.RemoveListener(ChooseNo);
        ui.talkButton.onClick.AddListener(ChooseYes);
        ui.exitButton.onClick.AddListener(ChooseNo);

        sessionStarted = true;
        return true;
    }

    private static void SetButtonVisible(Button button, bool visible)
    {
        if (button != null)
            button.gameObject.SetActive(visible);
    }

    private static void SetButtonLabel(Button button, string label)
    {
        if (button == null)
            return;

        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
            text.text = label;
    }

    private void ChooseYes()
    {
        if (session == null)
            return;

        enterForestAfterClosing = true;
        session.RequestClose();
    }

    private void ChooseNo()
    {
        if (session == null)
            return;

        enterForestAfterClosing = false;
        session.RequestClose();
    }

    private void OnSessionClosed()
    {
        session = null;
        playerMovement = null;

        if (enterForestAfterClosing && sessionStarted && !GameOverManager.IsGameOver)
        {
            if (SceneLoader.Instance != null)
                SceneLoader.Instance.LoadScene(forestSceneName, "Player");
            else
                SceneManager.LoadScene(forestSceneName);
        }

        enterForestAfterClosing = false;
        sessionStarted = false;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && session == null)
            hasAskedThisVisit = false;
    }

    private void OnDestroy()
    {
        if (session != null)
            session.RequestClose();
    }
}
