using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Collider))]
public class CollectableItem : MonoBehaviour, IInteractable
{
    public enum ItemEffectType { Nenhum, CurarSanidade, RestaurarCalor, RestaurarOxigenio, RestaurarFome }

    [Header("Dados do Item")]
    public ItemType itemType;
    public int quantity = 1;

    [Header("Efeito ao Coletar")]
    public ItemEffectType effectType = ItemEffectType.Nenhum;
    public float effectAmount = 50f;

    [Header("Respawn (Cronômetro)")]
    public bool respawns = true;
    public float respawnTime = 300f;

    private bool playerInRange = false;
    private PlayerInventory currentInventory;
    private string worldId;
    private Collider itemCollider;
    private Renderer[] itemRenderers;

    void Awake()
    {
        itemCollider = GetComponent<Collider>();
        itemRenderers = GetComponentsInChildren<Renderer>();

        if (!respawns)
        {
            worldId = SaveManager.WorldId(gameObject);
            if (SaveManager.IsCollected(worldId))
                Destroy(gameObject);
        }
    }

    public Transform GetInteractionTransform() => transform;

    public string GetInteractionName()
    {
        var def = ItemDatabase.Get(itemType);
        if (def != null && !string.IsNullOrWhiteSpace(def.displayName))
            return "Pegar " + def.displayName;

        return "Pegar " + itemType.ToString();
    }

    public void Interact()
    {
        Collect();
    }

    private void Collect()
    {
        if (currentInventory == null) return;

        currentInventory.AddItem(itemType, 0, quantity);
        ApplyEffect();

        if (InteractionUI.Instance != null)
            InteractionUI.Instance.RemoveNearby(this);

        playerInRange = false;

        if (respawns) StartCoroutine(RespawnRoutine());
        else
        {
            SaveManager.MarkCollected(worldId);
            Destroy(gameObject);
        }
    }

    IEnumerator RespawnRoutine()
    {
        if (itemCollider != null) itemCollider.enabled = false;
        foreach (Renderer r in itemRenderers) r.enabled = false;

        yield return new WaitForSeconds(respawnTime);

        foreach (Renderer r in itemRenderers) r.enabled = true;
        if (itemCollider != null) itemCollider.enabled = true;
    }

    private void ApplyEffect()
    {
        if (effectType == ItemEffectType.Nenhum) return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        switch (effectType)
        {
            case ItemEffectType.CurarSanidade: player.GetComponent<PlayerSanity>()?.RecoverSanity(effectAmount); break;
            case ItemEffectType.RestaurarCalor:
                var warmth = player.GetComponent<PlayerWarmth>();
                if (warmth != null) warmth.currentWarmth = Mathf.Min(warmth.currentWarmth + effectAmount, warmth.maxWarmth);
                break;
            case ItemEffectType.RestaurarOxigenio: player.GetComponent<PlayerOxygen>()?.RestoreOxygen(effectAmount); break;
            case ItemEffectType.RestaurarFome: player.GetComponent<PlayerHunger>()?.RestoreHunger(effectAmount); break;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            currentInventory = other.GetComponentInParent<PlayerInventory>();
            if (InteractionUI.Instance != null) InteractionUI.Instance.AddNearby(this);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            currentInventory = null;
            if (InteractionUI.Instance != null) InteractionUI.Instance.RemoveNearby(this);
        }
    }
}