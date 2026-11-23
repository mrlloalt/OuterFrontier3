using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class InteractionUI : MonoBehaviour
{
    public static InteractionUI Instance;

    [Header("Referências da UI")]
    public GameObject promptObject;
    public TMP_Text promptText;
    public TMP_Text actionText; // NOVO AQUI

    [Header("Configurações")]
    public Vector3 offset = new Vector3(0f, 2f, 0f);

    [Header("Flutuação (Bobbing)")]
    public float bobSpeed = 3f;
    public float bobAmount = 10f;

    private List<IInteractable> nearbyInteractables = new List<IInteractable>();
    private IInteractable currentInteractable;
    private Transform currentTarget;

    private Camera mainCamera;
    private RectTransform parentCanvasRect;
    private Transform playerTransform;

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
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) playerTransform = player.transform;
    }

    void Update()
    {
        if (PauseManager.IsPaused || InventoryUI.IsOpen || CraftingNpc.IsMenuOpen)
        {
            HidePrompt();
            return;
        }

        UpdateClosestTarget();

        if (currentTarget != null && currentInteractable != null)
        {
            if (KeyBindings.GetDown(GameAction.Interact))
            {
                currentInteractable.Interact();
            }
        }
    }

    void UpdateClosestTarget()
    {
        if (nearbyInteractables.Count == 0)
        {
            HidePrompt();
            return;
        }

        if (playerTransform == null) return;

        IInteractable closest = null;
        float closestDistance = Mathf.Infinity;

        for (int i = nearbyInteractables.Count - 1; i >= 0; i--)
        {
            if (nearbyInteractables[i] as MonoBehaviour == null)
                nearbyInteractables.RemoveAt(i);
        }

        foreach (var interactable in nearbyInteractables)
        {
            MonoBehaviour mb = interactable as MonoBehaviour;
            if (mb == null || !mb.gameObject.activeInHierarchy) continue;

            float dist = Vector3.Distance(playerTransform.position, mb.transform.position);
            if (dist < closestDistance)
            {
                closestDistance = dist;
                closest = interactable;
            }
        }

        if (closest != null)
        {
            // Se mudou de alvo, atualiza os textos
            if (currentInteractable != closest)
            {
                currentInteractable = closest;
                currentTarget = closest.GetInteractionTransform();

                if (promptText != null)
                    promptText.text = KeyBindings.Get(GameAction.Interact).DisplayName();

                if (actionText != null)
                    actionText.text = currentInteractable.GetInteractionName();
            }
        }
        else
        {
            HidePrompt();
        }
    }

    void LateUpdate()
    {
        if (PauseManager.IsPaused || InventoryUI.IsOpen || CraftingNpc.IsMenuOpen) return;

        if (currentTarget != null && promptObject != null && mainCamera != null && parentCanvasRect != null)
        {
            Vector3 worldPos = currentTarget.position + offset;
            Vector3 screenPos = mainCamera.WorldToScreenPoint(worldPos);

            if (screenPos.z > 0)
            {
                if (!promptObject.activeSelf) promptObject.SetActive(true);

                Vector2 localPoint;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    parentCanvasRect, screenPos, null, out localPoint
                );

                float bobY = Mathf.Sin(Time.unscaledTime * bobSpeed) * bobAmount;
                promptObject.GetComponent<RectTransform>().localPosition = localPoint + new Vector2(0f, bobY);
            }
            else
            {
                if (promptObject.activeSelf) promptObject.SetActive(false);
            }
        }
    }

    public void AddNearby(IInteractable target)
    {
        if (!nearbyInteractables.Contains(target))
            nearbyInteractables.Add(target);
    }

    public void RemoveNearby(IInteractable target)
    {
        if (nearbyInteractables.Contains(target))
            nearbyInteractables.Remove(target);
    }

    public void HidePrompt()
    {
        currentTarget = null;
        currentInteractable = null;
        if (promptObject != null)
            promptObject.SetActive(false);
        if (actionText != null)
            actionText.text = "";
    }
}