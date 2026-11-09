using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Coloque no painel "Carregar Jogo" do menu principal.
///   - 3 botoes de slot (Salvamento 1, 2, 3). Clicar carrega aquele save.
///   - Ao passar o mouse / selecionar um slot, a area da direita mostra a FOTO do ultimo frame
///     antes de salvar (RawImage) + local + tempo de jogo.
///   - Slot vazio: a foto fica preta e aparece "VAZIO"; clicar nao faz nada.
///
/// Texto do botao: usa o 1o TextMeshPro filho do botao. Ex: "Salvamento 1".
/// </summary>
public class SaveSlotsPanel : MonoBehaviour
{
    [Header("Slots (3 botoes)")]
    public Button[] slotButtons = new Button[SaveManager.SlotCount];
    public MainMenu mainMenu;

    [Header("Area da direita")]
    [Tooltip("RawImage onde aparece a foto do save (o retangulo preto do layout).")]
    public RawImage preview;
    [Tooltip("Opcional: local do save (ex: FLORESTA).")]
    public TMP_Text previewLocation;
    [Tooltip("Opcional: tempo de jogo e data.")]
    public TMP_Text previewInfo;

    [Header("Apagar save")]
    [Tooltip("Botao 'Apagar Salvamento' (fica na moldura). Tambem funciona com a tecla Delete com um slot selecionado.")]
    public Button deleteButton;
    public string deleteText = "Apagar Salvamento";
    public string deleteConfirmText = "Clique de novo para apagar";
    public float confirmSeconds = 3f;

    [Header("Textos")]
    public string slotName = "Salvamento";
    public string emptySuffix = " (vazio)";

    Texture2D[] photos;
    int shownSlot = -2;   // -2 = nada mostrado ainda
    bool[] exists;
    int armedSlot = -1;
    float armedUntil;
    TMP_Text deleteLabel;

    void Awake()
    {
        if (mainMenu == null)
            mainMenu = FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include);

        if (deleteButton != null)
        {
            deleteLabel = deleteButton.GetComponentInChildren<TMP_Text>(true);
            deleteButton.onClick.AddListener(DeleteShown);
        }

        photos = new Texture2D[slotButtons.Length];
        exists = new bool[slotButtons.Length];

        for (int i = 0; i < slotButtons.Length; i++)
        {
            if (slotButtons[i] == null) continue;
            int slot = i;
            slotButtons[i].onClick.AddListener(() => OnSlotClicked(slot));
        }
    }

    void OnEnable()
    {
        Refresh();
    }

    void OnDisable()
    {
        ClearPhotos();
    }

    void OnDestroy()
    {
        ClearPhotos();
    }

    void ClearPhotos()
    {
        if (photos == null) return;
        for (int i = 0; i < photos.Length; i++)
        {
            if (photos[i] != null) Destroy(photos[i]);
            photos[i] = null;
        }
        if (preview != null) preview.texture = null;
    }

    public void Refresh()
    {
        if (photos == null) return;
        ClearPhotos();

        for (int i = 0; i < slotButtons.Length; i++)
        {
            Button b = slotButtons[i];
            if (b == null) continue;

            SaveSlotSummary s = SaveManager.GetSummary(i);
            exists[i] = s.exists;
            if (s.exists) photos[i] = SaveThumbnail.Load(i);

            TMP_Text text = b.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
                text.text = slotName + " " + (i + 1) + (s.exists ? "" : emptySuffix);
        }

        // Mostra o slot que ja esta selecionado (ou o primeiro com save)
        Disarm();
        shownSlot = -2;
        ShowSlot(CurrentSlot());
    }

    int CurrentSlot()
    {
        EventSystem es = EventSystem.current;
        GameObject cur = es != null ? es.currentSelectedGameObject : null;
        if (cur != null)
        {
            for (int i = 0; i < slotButtons.Length; i++)
                if (slotButtons[i] != null && slotButtons[i].gameObject == cur) return i;
        }
        return -1;
    }

    void Update()
    {
        int slot = CurrentSlot();

        // Tecla Delete com um slot selecionado = mesmo que clicar em Apagar
        if (slot >= 0 && Input.GetKeyDown(KeyCode.Delete)) { shownSlot = slot; DeleteShown(); }

        // Confirmacao expirou
        if (armedSlot >= 0 && Time.unscaledTime > armedUntil) Disarm();

        // Foco foi para o "Voltar" / "Apagar": mantem a ultima foto mostrada
        if (slot < 0) return;
        if (slot != shownSlot) { Disarm(); ShowSlot(slot); }
    }

    /// <summary>Apaga o slot que esta sendo mostrado. 1o clique pede confirmacao, 2o apaga.</summary>
    public void DeleteShown()
    {
        int slot = shownSlot;
        if (slot < 0 || slot >= exists.Length || !exists[slot]) return;

        if (armedSlot != slot)
        {
            armedSlot = slot;
            armedUntil = Time.unscaledTime + confirmSeconds;
            if (deleteLabel != null) deleteLabel.text = deleteConfirmText;
            return;
        }

        Disarm();
        SaveManager.Delete(slot);
        SaveThumbnail.Delete(slot);
        int keep = slot;
        Refresh();
        shownSlot = -2;
        ShowSlot(keep);

        // devolve o foco para o slot apagado (assim o botao Apagar nao fica "preso")
        if (EventSystem.current != null && slotButtons[keep] != null)
            EventSystem.current.SetSelectedGameObject(slotButtons[keep].gameObject);
    }

    void Disarm()
    {
        armedSlot = -1;
        if (deleteLabel != null) deleteLabel.text = deleteText;
    }

    void ShowSlot(int slot)
    {
        shownSlot = slot;

        if (slot < 0 || slot >= slotButtons.Length)
        {
            ShowEmpty("");
            return;
        }

        SaveSlotSummary s = SaveManager.GetSummary(slot);
        if (!s.exists)
        {
            ShowEmpty("VAZIO");
            return;
        }

        if (preview != null)
        {
            preview.texture = photos[slot];
            preview.color = photos[slot] != null ? Color.white : Color.black;
        }
        if (previewLocation != null) previewLocation.text = s.location.ToUpperInvariant();
        if (previewInfo != null) previewInfo.text = s.info;
    }

    void ShowEmpty(string message)
    {
        if (preview != null) { preview.texture = null; preview.color = Color.black; }
        if (previewLocation != null) previewLocation.text = message;
        if (previewInfo != null) previewInfo.text = "";
    }

    void OnSlotClicked(int slot)
    {
        if (slot < 0 || slot >= exists.Length || !exists[slot]) return;
        if (mainMenu != null) mainMenu.LoadSlot(slot);
    }
}
