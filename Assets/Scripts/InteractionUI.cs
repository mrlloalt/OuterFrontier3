using UnityEngine;
using TMPro;

public class InteractionUI : MonoBehaviour
{
    public static InteractionUI Instance;

    [Header("Referências da UI")]
    public GameObject promptObject;
    public TMP_Text promptText;

    [Header("Configurações")]
    public Vector3 offset = new Vector3(0f, 2f, 0f);

    [Header("Flutuação (Bobbing)")]
    public float bobSpeed = 3f;
    public float bobAmount = 10f;

    private Transform currentTarget;
    private Camera mainCamera;
    private RectTransform parentCanvasRect;

    void Awake()
    {
        Instance = this;
        mainCamera = Camera.main;

        if (promptObject != null)
        {
            Canvas canvas = promptObject.GetComponentInParent<Canvas>();
            if (canvas != null) parentCanvasRect = canvas.GetComponent<RectTransform>();
        }

        if (promptText == null && promptObject != null)
            promptText = promptObject.GetComponentInChildren<TMP_Text>(true);
    }

    void Start()
    {
        HidePrompt();
    }

    void LateUpdate()
    {
        // Esconde o prompt se o jogo estiver pausado ou em menus
        if (PauseManager.IsPaused || InventoryUI.IsOpen || CraftingNpc.IsMenuOpen)
        {
            if (promptObject != null && promptObject.activeSelf)
                promptObject.SetActive(false);

            return;
        }

        // Lógica normal de posicionamento
        if (currentTarget != null && promptObject != null && mainCamera != null && parentCanvasRect != null)
        {
            Vector3 worldPos = currentTarget.position + offset;
            Vector3 screenPos = mainCamera.WorldToScreenPoint(worldPos);

            if (screenPos.z > 0)
            {
                if (!promptObject.activeSelf)
                    promptObject.SetActive(true);

                // =========================================================
                // AQUI ESTÁ O FIX: Força a atualização do texto sempre que o prompt
                // estiver visível, garantindo que se você trocou a tecla no pause,
                // ele vai mostrar a nova tecla imediatamente ao despausar.
                // =========================================================
                string currentKey = KeyBindings.Get(GameAction.Interact).DisplayName();
                if (promptText != null && promptText.text != currentKey)
                {
                    promptText.text = currentKey;
                }

                Vector2 localPoint;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    parentCanvasRect,
                    screenPos,
                    null,
                    out localPoint
                );

                float bobY = Mathf.Sin(Time.unscaledTime * bobSpeed) * bobAmount;

                promptObject.GetComponent<RectTransform>().localPosition = localPoint + new Vector2(0f, bobY);
            }
            else
            {
                if (promptObject.activeSelf)
                    promptObject.SetActive(false);
            }
        }
    }

    public void ShowPrompt(Transform target)
    {
        if (PauseManager.IsPaused || InventoryUI.IsOpen || CraftingNpc.IsMenuOpen) return;

        currentTarget = target;
        if (promptText != null)
            promptText.text = KeyBindings.Get(GameAction.Interact).DisplayName();
    }

    public void HidePrompt()
    {
        currentTarget = null;
        if (promptObject != null)
            promptObject.SetActive(false);
    }
}