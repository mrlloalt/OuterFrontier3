using System.Collections;
using TMPro;
using UnityEngine;

public class SimpleDialogueUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; } = false;

    [Header("Referências")]
    public CraftingSceneView sceneView;

    [Header("Configurações")]
    public float typingSpeed = 0.03f;
    public float fadeDuration = 0.5f;

    private CanvasGroup canvasGroup;
    private TextMeshProUGUI dialogueText;
    private GameObject uiInstance;

    private bool isTyping;
    private bool canAdvance;
    private string currentFullText;
    private Coroutine typingCoroutine;

    void Awake()
    {
        SetupUI();
        Hide();
    }

    void SetupUI()
    {
        if (sceneView == null) sceneView = GetComponentInParent<CraftingSceneView>();
        if (sceneView == null) sceneView = FindAnyObjectByType<CraftingSceneView>();

        if (sceneView == null) return;

        uiInstance = sceneView.CreateInterface();
        if (uiInstance == null) return;

        var uiRefs = uiInstance.GetComponent<CraftingNpcUIReferences>();

        if (uiRefs != null && uiRefs.homePanel != null) uiRefs.homePanel.SetActive(false);

        canvasGroup = uiInstance.GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = uiInstance.AddComponent<CanvasGroup>();

        if (uiRefs != null && uiRefs.conversationText != null)
        {
            dialogueText = uiRefs.conversationText;
            dialogueText.text = "";
            dialogueText.fontSize = 46;
        }
    }

    public void Show()
    {
        IsOpen = true;
        gameObject.SetActive(true);
        if (uiInstance != null) uiInstance.SetActive(true);
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;
    }

    public void Hide()
    {
        IsOpen = false; // Libera o HUD AQUI
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }
        if (uiInstance != null) uiInstance.SetActive(false);
    }

    public void SetText(string text)
    {
        currentFullText = text;
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        typingCoroutine = StartCoroutine(TypeText());
    }

    IEnumerator TypeText()
    {
        isTyping = true;
        canAdvance = false;
        dialogueText.text = "";

        foreach (char c in currentFullText)
        {
            dialogueText.text += c;
            yield return new WaitForSecondsRealtime(typingSpeed);
        }

        isTyping = false;
        canAdvance = true;
    }

    public bool TryAdvance()
    {
        if (isTyping)
        {
            if (typingCoroutine != null) StopCoroutine(typingCoroutine);
            dialogueText.text = currentFullText;
            isTyping = false;
            canAdvance = true;
            return false;
        }
        return canAdvance;
    }

    public void FadeOut() { StartCoroutine(FadeRoutine(1f, 0f)); }

    public void FadeIn()
    {
        if (uiInstance != null) uiInstance.SetActive(true);
        StartCoroutine(FadeRoutine(0f, 1f));
    }

    IEnumerator FadeRoutine(float start, float end)
    {
        float t = 0;
        canvasGroup.alpha = start;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(start, end, t / fadeDuration);
            yield return null;
        }
        canvasGroup.alpha = end;

        if (end == 0f) canvasGroup.blocksRaycasts = false;
    }
}