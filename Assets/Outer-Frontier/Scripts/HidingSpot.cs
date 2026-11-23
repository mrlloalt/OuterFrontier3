using UnityEngine;

public class HidingSpot : MonoBehaviour, IInteractable
{
    [Header("Referências")]
    public Transform hideSpot;
    public Transform bossSpawnPoint;

    private bool playerInRange = false;
    public static bool PlayerIsHiding = false;
    public static Transform CurrentBossSpawnPoint;

    private bool isHiding = false;
    private Renderer[] playerRenderers;
    private PlayerMovement player;
    private Animator playerAnimator;
    private Vector3 originalPosition;

    void Awake()
    {
        PlayerIsHiding = false; isHiding = false;
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null) playerRenderers = playerObject.GetComponentsInChildren<Renderer>(true);
    }

    public Transform GetInteractionTransform() => transform;

    public string GetInteractionName()
    {
        return isHiding ? "Sair do Esconderijo" : "Se Esconder";
    }

    public void Interact()
    {
        if (!isHiding) EnterHide();
        else
        {
            if (BossEncounterManager.Instance != null && BossEncounterManager.Instance.BossIsSearching) return;
            ExitHide();
        }
    }

    void EnterHide()
    {
        if (player == null) return;
        isHiding = true; PlayerIsHiding = true; CurrentBossSpawnPoint = bossSpawnPoint;
        originalPosition = player.transform.position;

        if (hideSpot != null) player.transform.position = hideSpot.position;

        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null) { rb.linearVelocity = Vector3.zero; rb.isKinematic = true; }
        if (playerAnimator != null) playerAnimator.SetFloat("Speed", 0f);
        if (InteractionUI.Instance != null) InteractionUI.Instance.HidePrompt();
        if (playerRenderers != null) foreach (Renderer r in playerRenderers) r.enabled = false;
    }

    void ExitHide()
    {
        if (player == null) return;
        isHiding = false; PlayerIsHiding = false;
        player.transform.position = originalPosition;

        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = false;
        if (playerRenderers != null) foreach (Renderer r in playerRenderers) r.enabled = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        playerInRange = true;
        player = other.GetComponentInParent<PlayerMovement>();
        if (player != null) playerAnimator = player.animator;

        if (InteractionUI.Instance != null) InteractionUI.Instance.AddNearby(this);
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = false;

        if (InteractionUI.Instance != null) InteractionUI.Instance.RemoveNearby(this);
    }

    public static void ResetHidingState()
    {
        PlayerIsHiding = false; CurrentBossSpawnPoint = null;
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null) foreach (Renderer r in playerObject.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
    }
}