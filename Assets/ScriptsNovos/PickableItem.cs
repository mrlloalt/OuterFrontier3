using UnityEngine;

/// <summary>
/// Anexado a qualquer GameObject 3D no cenário que o jogador possa pegar.
/// Utiliza o sistema de gatilhos 3D e se integra com a InteractionUI existente.
/// Itens já coletados (e salvos) não reaparecem ao carregar um save.
/// </summary>
[RequireComponent(typeof(Collider))]
public class PickableItem : MonoBehaviour
{
    [Header("Identificação do Item")]
    [Tooltip("Define qual é a categoria/função deste item.")]
    public ItemType itemType;

    [Tooltip("Nome amigável que aparecerá na mensagem da tela.")]
    public string itemName = "Item";

    [Tooltip("ID único caso seja uma chave.")]
    public int itemID = 1;

    [Header("Efeito de Restauração")]
    [Tooltip("Quantidade de status que este item recupera.")]
    public float restoreAmount = 50f;

    [Min(1)] public int quantity = 1;
    private bool playerInRange = false;
    private PlayerInventory currentInventory;
    private string worldId;

    void Awake()
    {
        // Se este item já foi coletado (num save carregado ou antes de trocar de cena), some
        worldId = SaveManager.WorldId(gameObject);
        if (SaveManager.IsCollected(worldId))
            Destroy(gameObject);
    }

    void Update()
    {

        if (PauseManager.IsPaused || CraftingNpc.IsMenuOpen)
            return;

        if (playerInRange && KeyBindings.GetDown(GameAction.Interact))
        {
            Collect();
        }
    }

    private void Collect()
    {
        if (currentInventory != null)
        {
            float amount = itemType == ItemType.MedicalKit || itemType == ItemType.WarmDrink || itemType == ItemType.OxygenTank
                ? restoreAmount
                : quantity;
            currentInventory.AddItem(itemType, itemID, amount);

            SaveManager.MarkCollected(worldId);

            if (InteractionUI.Instance != null)
            {
                InteractionUI.Instance.HidePrompt();
            }

            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;

            currentInventory = other.GetComponentInParent<PlayerInventory>();

            if (InteractionUI.Instance != null)
            {
                InteractionUI.Instance.ShowPrompt(transform);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            currentInventory = null;

            if (InteractionUI.Instance != null)
            {
                InteractionUI.Instance.HidePrompt();
            }
        }
    }
}
