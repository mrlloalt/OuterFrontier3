using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Atualiza apenas conteúdo e visibilidade. Não recria Panels nem altera RectTransforms.</summary>
public sealed class QuestTrackerUI : MonoBehaviour
{
    [Header("Referências editáveis no prefab / Hierarchy")]
    public CanvasGroup canvasGroup;
    public TMP_Text sectionText;
    public TMP_Text titleText;
    public TMP_Text descriptionText;
    public TMP_Text overflowText;
    public QuestObjectiveRow[] objectiveRows;
    [Header("Botão de minimizar")]
    public GameObject panelRoot;
    public Button toggleButton;
    public TMP_Text toggleLabel;
    [Header("Visibilidade")]
    public bool hideInMenus = true;
    public bool hideDuringFade = true;
    public bool showLastCompletedQuest = true;

    private static QuestTrackerUI instance;
    private static bool collapsed = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        collapsed = true;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        // O diário completo usa os mesmos dados do rastreador compacto.
        if (GetComponent<QuestJournalOverlay>() == null)
            gameObject.AddComponent<QuestJournalOverlay>();
    }

    private void OnEnable()
    {
        QuestManager.OnChanged += Refresh;
        if (toggleButton != null)
        {
            toggleButton.onClick.RemoveAllListeners();
            toggleButton.onClick.AddListener(ToggleJournal);
        }
        Refresh();
        ApplyCollapsedState();
    }

    private void OnDisable()
    {
        QuestManager.OnChanged -= Refresh;
        if (toggleButton != null) toggleButton.onClick.RemoveListener(ToggleJournal);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public void ToggleCollapsed()
    {
        collapsed = !collapsed;
        ApplyCollapsedState();
    }

    public void ToggleJournal()
    {
        QuestJournalOverlay journal = GetComponent<QuestJournalOverlay>();
        if (journal != null) journal.ToggleFromHUD();
    }

    private void ApplyCollapsedState()
    {
        if (panelRoot != null) panelRoot.SetActive(!collapsed);
        // O controle permanece visível para permitir reabrir o HUD minimizado.
        if (toggleButton != null) toggleButton.gameObject.SetActive(true);
        if (toggleLabel != null) toggleLabel.text = collapsed ? "›" : "⌄";
    }

    public void Refresh()
    {
        var journal = QuestManager.Journal;
        QuestData quest = journal.ActiveQuest;
        bool allComplete = quest == null;
        if (quest == null && showLastCompletedQuest && journal.Quests.Count > 0)
            quest = journal.Quests[journal.Quests.Count - 1];
        if (sectionText != null)
        {
            sectionText.text = allComplete ? "MISSÕES CONCLUÍDAS" : "MISSÕES";
            sectionText.color = new Color(0.94f, 0.93f, 0.89f, 1f);
        }
        if (titleText != null) titleText.text = quest != null ? quest.title : "Nenhuma missão ativa";
        if (descriptionText != null) descriptionText.text = quest != null ? quest.description : "";
        int rowCount = objectiveRows?.Length ?? 0;
        for (int i = 0; i < rowCount; i++)
        {
            if (objectiveRows[i] == null) continue;
            bool visible = quest != null && i < quest.objectives.Count;
            objectiveRows[i].gameObject.SetActive(visible);
            if (visible) objectiveRows[i].Display(quest.objectives[i], journal.GetCount(quest, quest.objectives[i]), allComplete);
        }
        if (overflowText != null)
        {
            int remaining = quest != null ? quest.objectives.Count - rowCount : 0;
            overflowText.text = remaining > 0 ? "+ " + remaining + " objetivo(s) nesta missão" : "";
        }
    }

    private void LateUpdate()
    {
        if (canvasGroup == null) return;
        bool hidden = SceneManager.GetActiveScene().name == SaveManager.MenuSceneName || GameOverManager.IsGameOver;
        if (hideInMenus) hidden |= PauseManager.IsPaused || InventoryUI.IsOpen || WalkieTalkieUI.IsOpen || CraftingNpc.IsMenuOpen || StorageChest.IsChestOpen;
        if (hideDuringFade && FadeManager.Instance != null && FadeManager.Instance.fadeImage != null)
            hidden |= FadeManager.Instance.fadeImage.color.a > 0.9f;
        canvasGroup.alpha = hidden ? 0f : 1f;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;
    }
}
