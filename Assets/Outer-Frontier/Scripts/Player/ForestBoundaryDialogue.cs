using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Abre uma pergunta de diálogo ao jogador quando ele entra no marcador LimiteFloresta.
/// </summary>
[DisallowMultipleComponent]
public sealed class ForestBoundaryDialogue : MonoBehaviour
{
    [Header("Diálogo")]
    [SerializeField] private string speakerName = "ADULTO";
    [SerializeField, TextArea(2, 3)] private string question = "O caminho à frente leva à floresta. Quer ir agora?";
    [SerializeField] private string forestSceneName = "Forest";

    private bool dialogueOpen;
    private bool hasAskedThisVisit;
    private Canvas dialogueCanvas;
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

        dialogueOpen = true;
        PlayerMovement.SetControlsLocked(true);
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        CreateDialogueUI();
        dialogueCanvas.enabled = true;
    }

    private void CreateDialogueUI()
    {
        if (dialogueCanvas != null) return;

        GameObject canvasObject = new GameObject("ForestBoundaryDialogueCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        dialogueCanvas = canvasObject.GetComponent<Canvas>();
        dialogueCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        dialogueCanvas.sortingOrder = 320;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform root = canvasObject.GetComponent<RectTransform>();
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;

        GameObject panel = CreateUIObject("DialoguePanel", root);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 1f);
        panelRect.anchorMax = new Vector2(0.5f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.anchoredPosition = new Vector2(0f, -55f);
        panelRect.sizeDelta = new Vector2(1120f, 300f);

        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0.035f, 0.045f, 0.055f, 0.94f);

        TextMeshProUGUI speaker = CreateText("Speaker", panelRect, speakerName, 30f,
            FontStyles.Bold, new Color(0.85f, 0.76f, 0.55f));
        SetRect(speaker.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(1000f, 48f));

        TextMeshProUGUI message = CreateText("Question", panelRect, question, 36f,
            FontStyles.Normal, Color.white);
        SetRect(message.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(1040f, 100f));
        message.alignment = TextAlignmentOptions.Center;

        Button yesButton = CreateChoiceButton("SimButton", panelRect, "SIM", new Vector2(-150f, -105f));
        yesButton.onClick.AddListener(ChooseYes);

        Button noButton = CreateChoiceButton("NoButton", panelRect, "NÃO", new Vector2(150f, -105f));
        noButton.onClick.AddListener(ChooseNo);

        if (EventSystem.current == null)
        {
            GameObject eventSystem = new GameObject("ForestDialogueEventSystem",
                typeof(EventSystem), typeof(StandaloneInputModule));
            DontDestroyOnLoad(eventSystem);
        }

        dialogueCanvas.enabled = false;
    }

    private Button CreateChoiceButton(string objectName, RectTransform parent, string label, Vector2 position)
    {
        GameObject buttonObject = CreateUIObject(objectName, parent);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(230f, 66f);

        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.18f, 0.22f, 0.25f, 1f);

        Button button = buttonObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.22f, 0.27f, 0.3f, 1f);
        colors.highlightedColor = new Color(0.34f, 0.4f, 0.43f, 1f);
        colors.pressedColor = new Color(0.12f, 0.16f, 0.18f, 1f);
        button.colors = colors;

        TextMeshProUGUI text = CreateText("Label", rect, label, 30f, FontStyles.Bold, Color.white);
        SetRect(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return button;
    }

    private static GameObject CreateUIObject(string objectName, Transform parent)
    {
        GameObject obj = new GameObject(objectName, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private static TextMeshProUGUI CreateText(string objectName, Transform parent, string value,
        float fontSize, FontStyles style, Color color)
    {
        GameObject obj = CreateUIObject(objectName, parent);
        TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        return text;
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private void ChooseYes()
    {
        if (!dialogueOpen) return;

        dialogueOpen = false;
        if (dialogueCanvas != null) dialogueCanvas.enabled = false;
        RestorePlayerControls();

        if (SceneLoader.Instance != null)
            SceneLoader.Instance.LoadScene(forestSceneName, string.Empty);
        else
            SceneManager.LoadScene(forestSceneName);
    }

    private void ChooseNo()
    {
        if (!dialogueOpen) return;

        dialogueOpen = false;
        if (dialogueCanvas != null) dialogueCanvas.enabled = false;
        RestorePlayerControls();
    }

    private void RestorePlayerControls()
    {
        PlayerMovement.SetControlsLocked(false);
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }

    private void OnDestroy()
    {
        if (dialogueOpen) RestorePlayerControls();
        if (dialogueCanvas != null) Destroy(dialogueCanvas.gameObject);
    }
}
