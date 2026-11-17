using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CollectableItem : MonoBehaviour
{
    public enum ItemEffectType
    {
        Nenhum,
        CurarSanidade,
        RestaurarCalor,
        RestaurarOxigenio,
        RestaurarFome
    }

    [Header("Dados do Item")]
    [Tooltip("Qual item do enum ele é (pra puxar o ícone e nome no inventário)")]
    public ItemType itemType;
    public int quantity = 1;

    [Header("Efeito ao Coletar (Configurar no Inspector)")]
    [Tooltip("O que acontece quando o jogador pega este item?")]
    public ItemEffectType effectType = ItemEffectType.Nenhum;

    [Tooltip("Quanto de status este item recupera (se tiver efeito).")]
    public float effectAmount = 50f;

    private bool playerInRange = false;
    private PlayerInventory currentInventory;
    private string worldId;

    void Awake()
    {
        // Sistema de Save: se já foi pego, some
        worldId = SaveManager.WorldId(gameObject);
        if (SaveManager.IsCollected(worldId))
            Destroy(gameObject);
    }

    void Update()
    {
        if (PauseManager.IsPaused || CraftingNpc.IsMenuOpen || StorageChest.IsChestOpen)
            return;

        if (playerInRange && KeyBindings.GetDown(GameAction.Interact))
        {
            Collect();
        }
    }

    private void Collect()
    {
        if (currentInventory == null) return;

        // 1. Adiciona no Inventário
        currentInventory.AddItem(itemType, 0, quantity);

        // 2. Aplica o Efeito (se tiver)
        ApplyEffect();

        // 3. Salva no sistema de Save
        SaveManager.MarkCollected(worldId);

        // 4. Esconde o prompt e destrói o objeto
        if (InteractionUI.Instance != null)
            InteractionUI.Instance.HidePrompt();

        Destroy(gameObject);
    }

    private void ApplyEffect()
    {
        if (effectType == ItemEffectType.Nenhum) return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        switch (effectType)
        {
            case ItemEffectType.CurarSanidade:
                var sanity = player.GetComponent<PlayerSanity>();
                if (sanity != null) sanity.RecoverSanity(effectAmount);
                break;

            case ItemEffectType.RestaurarCalor:
                var warmth = player.GetComponent<PlayerWarmth>();
                if (warmth != null) warmth.currentWarmth = Mathf.Min(warmth.currentWarmth + effectAmount, warmth.maxWarmth);
                break;

            case ItemEffectType.RestaurarOxigenio:
                var oxygen = player.GetComponent<PlayerOxygen>();
                if (oxygen != null) oxygen.RestoreOxygen(effectAmount);
                break;

            case ItemEffectType.RestaurarFome:
                var hunger = player.GetComponent<PlayerHunger>();
                if (hunger != null) hunger.RestoreHunger(effectAmount);
                break;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            currentInventory = other.GetComponentInParent<PlayerInventory>();

            if (InteractionUI.Instance != null)
                InteractionUI.Instance.ShowPrompt(transform);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            currentInventory = null;

            if (InteractionUI.Instance != null)
                InteractionUI.Instance.HidePrompt();
        }
    }
}