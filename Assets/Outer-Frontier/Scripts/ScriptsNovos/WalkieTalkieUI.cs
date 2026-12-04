using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WalkieTalkieUI : MonoBehaviour
{
    public static bool CanUseWalkieTalkie = false;
    public static bool IsOpen { get; private set; } = false;

    [Header("Referências")]
    public CraftingSceneView sceneView;

    private GameObject uiInstance;
    private PlayerMovement playerMovement;
    private Rigidbody playerRb;

    void Start()
    {
        CanUseWalkieTalkie = false;
        IsOpen = false;

        playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement != null)
            playerRb = playerMovement.GetComponent<Rigidbody>();

        if (sceneView == null) sceneView = FindAnyObjectByType<CraftingSceneView>();
    }

    void Update()
    {
        if (!CanUseWalkieTalkie || IsOpen || PauseManager.IsPaused || SimpleDialogueUI.IsOpen) return;

        if (Input.GetKeyDown(KeyCode.C))
        {
            OpenUI();
        }
    }

    void OpenUI()
    {
        if (sceneView == null)
        {
            Debug.LogError("O sceneView está nulo no WalkieTalkieUI!");
            return;
        }

        IsOpen = true;

        // --- PARADA FORÇADA DO PLAYER ---
        if (playerMovement != null)
        {
            playerMovement.enabled = false;
            playerMovement.StopMovement();
        }
        if (playerRb != null)
        {
            playerRb.linearVelocity = Vector3.zero;
            playerRb.angularVelocity = Vector3.zero;
        }

        // Instancia a UI do CraftingSceneView (ela monta os botões e posições perfeitas)
        uiInstance = sceneView.CreateInterface();
        if (uiInstance == null)
        {
            Debug.LogError("Erro ao criar interface do Walkie Talkie.");
            CloseUI();
            return;
        }

        var uiRefs = uiInstance.GetComponent<CraftingNpcUIReferences>();
        if (uiRefs != null)
        {
            // Deixa a tela de opções visível
            uiRefs.homePanel.SetActive(true);

            // Muda o texto de conversa
            if (uiRefs.conversationText != null)
            {
                uiRefs.conversationText.text = "Estou na escuta garoto!";
            }

            // --- ESCONDE OS BOTÕES QUE NÃO VAMOS USAR ---
            if (uiRefs.craftButton != null) uiRefs.craftButton.gameObject.SetActive(false);
            if (uiRefs.shareFoodButton != null) uiRefs.shareFoodButton.gameObject.SetActive(false);
            if (uiRefs.talkButton != null) uiRefs.talkButton.gameObject.SetActive(false);

            // --- REUTILIZA O BOTÃO DE INFORMAÇÕES ---
            if (uiRefs.questionsButton != null)
            {
                uiRefs.questionsButton.gameObject.SetActive(true);
                var label = uiRefs.questionsButton.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null) label.text = "Checar status do adulto";

                // Limpa os cliques antigos e coloca a nova ação
                uiRefs.questionsButton.onClick.RemoveAllListeners();
                uiRefs.questionsButton.onClick.AddListener(() => {
                    if (uiRefs.conversationText != null)
                        uiRefs.conversationText.text = "Estou ferido, mas aguento firme. Como você está aí fora?";
                });
            }

            // --- REUTILIZA O BOTÃO DE SAIR COMO DESLIGAR ---
            if (uiRefs.exitButton != null)
            {
                uiRefs.exitButton.gameObject.SetActive(true);
                var label = uiRefs.exitButton.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null) label.text = "Desligar comunicador";

                uiRefs.exitButton.onClick.RemoveAllListeners();
                uiRefs.exitButton.onClick.AddListener(CloseUI);
            }
        }
    }

    void CloseUI()
    {
        IsOpen = false;
        if (playerMovement != null) playerMovement.enabled = true;
        if (uiInstance != null) Destroy(uiInstance);
    }
}