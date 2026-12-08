using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Reutiliza o prefab de diálogo do Adulto para perguntar se o jogador deseja entrar na floresta.
/// </summary>
[DisallowMultipleComponent]
public sealed class ForestBoundaryDialogue : MonoBehaviour
{
    [Header("Diálogo do Adulto")]
    [SerializeField] private string speakerName = "ADULTO";
    [SerializeField, TextArea(2, 3)] private string question = "O caminho à frente leva à floresta. Quer ir agora?";
    [SerializeField] private string forestSceneName = "Forest";

    private bool dialogueOpen;
    private bool hasAskedThisVisit;
    private GameObject dialogueInstance;
    private Canvas dialogueCanvas;
    private CanvasGroup dialogueGroup;
    private TextMeshProUGUI dialogueText;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || dialogueOpen || hasAskedThisVisit) return;
        if (PauseManager.IsPaused || GameOverManager.IsGameOver) return;

        hasAskedThisVisit = true;
        OpenDialogue();
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
            hasAskedThisVisit = false;
    }

    private void OpenDialogue()
    {
        if (dialogueOpen) return;

        if (!CreateDialogueUI())
        {
            Debug.LogError("[ForestBoundaryDialogue] Não foi possível carregar a UI original do Adulto.");
            hasAskedThisVisit = false;
            return;
        }

        dialogueOpen = true;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        PlayerMovement.SetControlsLocked(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        dialogueText.text = question;
        dialogueGroup.alpha = 1f;
        dialogueGroup.interactable = true;
        dialogueGroup.blocksRaycasts = true;
        dialogueCanvas.enabled = true;
        dialogueInstance.SetActive(true);
    }

    private bool CreateDialogueUI()
    {
        if (dialogueInstance != null) return true;

        // Este é o mesmo prefab usado pelo AdultStatusManager para as falas automáticas.
        GameObject prefab = Resources.Load<GameObject>("UI/AdultAutomaticDialogue");
        if (prefab == null)
            return false;

        dialogueInstance = Instantiate(prefab);
        dialogueInstance.name = "AdultForestChoiceDialogue";

        // O prefab original mantém seu painel, cores, tipografia e identificação do Adulto.
        // Corrige a escala zero serializada no root do prefab para exibi-lo normalmente.
        dialogueInstance.transform.localScale = Vector3.one;

        dialogueCanvas = dialogueInstance.GetComponent<Canvas>();
        AdultDialogueUIReferences references = dialogueInstance.GetComponent<AdultDialogueUIReferences>();
        if (dialogueCanvas == null || references == null ||
            references.canvasGroup == null || references.dialogueText == null)
        {
            Destroy(dialogueInstance);
            dialogueInstance = null;
            return false;
        }

        dialogueGroup = references.canvasGroup;
        dialogueText = references.dialogueText;
        dialogueCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        dialogueCanvas.overrideSorting = true;
        dialogueCanvas.sortingOrder = 320;

        TextMeshProUGUI adultName = dialogueInstance.transform.Find("DialoguePanel/AdultName")
            ?.GetComponent<TextMeshProUGUI>();
        if (adultName != null)
            adultName.text = speakerName;

        RectTransform panel = dialogueText.transform.parent as RectTransform;
        if (panel == null)
        {
            Destroy(dialogueInstance);
            dialogueInstance = null;
            dialogueCanvas = null;
            dialogueGroup = null;
            dialogueText = null;
            return false;
        }

        // Aumenta o painel original apenas o suficiente para acomodar as duas escolhas.
        panel.sizeDelta = new Vector2(panel.sizeDelta.x, 230f);

        RectTransform messageRect = dialogueText.rectTransform;
        messageRect.anchorMin = Vector2.zero;
        messageRect.anchorMax = Vector2.one;
        messageRect.offsetMin = new Vector2(18f, 72f);
        messageRect.offsetMax = new Vector2(-18f, -48f);
        dialogueText.alignment = TextAlignmentOptions.Center;
        dialogueText.textWrappingMode = TextWrappingModes.Normal;

        Button yesButton = CreateChoiceButton(panel, "ForestYesButton", "SIM", -118f);
        yesButton.onClick.AddListener(ChooseYes);

        Button noButton = CreateChoiceButton(panel, "ForestNoButton", "NÃO", 118f);
        noButton.onClick.AddListener(ChooseNo);

        if (EventSystem.current == null)
        {
            GameObject eventSystem = new GameObject("ForestDialogueEventSystem",
                typeof(EventSystem), typeof(StandaloneInputModule));
            DontDestroyOnLoad(eventSystem);
        }

        dialogueGroup.alpha = 0f;
        dialogueGroup.interactable = false;
        dialogueGroup.blocksRaycasts = false;
        dialogueCanvas.enabled = false;
        dialogueInstance.SetActive(false);
        return true;
    }

    private Button CreateChoiceButton(RectTransform parent, string objectName, string label, float x)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(x, 10f);
        rect.sizeDelta = new Vector2(210f, 48f);

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.12f, 0.19f, 0.25f, 1f);

        Button button = buttonObject.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.82f, 0.9f, 1f, 1f);
        colors.pressedColor = new Color(0.65f, 0.76f, 0.85f, 1f);
        button.colors = colors;

        GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(buttonObject.transform, false);
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = labelObject.GetComponent<TextMeshProUGUI>();
        text.font = dialogueText.font;
        text.fontSharedMaterial = dialogueText.fontSharedMaterial;
        text.fontSize = 22f;
        text.fontStyle = FontStyles.Bold;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.text = label;
        text.raycastTarget = false;

        return button;
    }

    private void ChooseYes()
    {
        if (!dialogueOpen) return;

        CloseDialogue();
        if (SceneLoader.Instance != null)
            SceneLoader.Instance.LoadScene(forestSceneName, "Player");
        else
            SceneManager.LoadScene(forestSceneName);
    }

    private void ChooseNo()
    {
        if (!dialogueOpen) return;
        CloseDialogue();
    }

    private void CloseDialogue()
    {
        dialogueOpen = false;

        if (dialogueGroup != null)
        {
            dialogueGroup.alpha = 0f;
            dialogueGroup.interactable = false;
            dialogueGroup.blocksRaycasts = false;
        }
        if (dialogueCanvas != null)
            dialogueCanvas.enabled = false;
        if (dialogueInstance != null)
            dialogueInstance.SetActive(false);

        PlayerMovement.SetControlsLocked(false);
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }

    private void OnDestroy()
    {
        if (dialogueOpen)
        {
            PlayerMovement.SetControlsLocked(false);
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
        }

        if (dialogueInstance != null)
            Destroy(dialogueInstance);
    }
}
