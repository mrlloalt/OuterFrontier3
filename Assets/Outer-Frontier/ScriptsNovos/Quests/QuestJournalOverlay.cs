using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Diário visual de missões. Lê o QuestJournal existente e não altera regras nem salvamentos.
/// A interface é criada em runtime para não exigir reconstrução manual das cenas.
/// </summary>
[DisallowMultipleComponent]
public sealed class QuestJournalOverlay : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private static readonly Color White = new Color(0.94f, 0.93f, 0.89f, 1f);
    private static readonly Color Muted = new Color(0.72f, 0.72f, 0.70f, 1f);
    private static readonly Color PanelBlack = new Color(0.015f, 0.015f, 0.016f, 0.94f);
    private static readonly Color RowBlack = new Color(0.12f, 0.12f, 0.13f, 0.96f);

    private GameObject overlay;
    private RectTransform missionListContent;
    private RectTransform objectiveListContent;
    private TMP_Text detailTitle;
    private TMP_Text detailDescription;
    private TMP_Text detailStatus;
    private Sprite dialogueBrush;
    private Sprite optionBrush;
    private Sprite panelBrush;
    private int selectedIndex = -1;
    private readonly List<GameObject> missionRows = new List<GameObject>();
    private readonly List<GameObject> objectiveRows = new List<GameObject>();
    private float previousTimeScale = 1f;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;

    private void Awake()
    {
        dialogueBrush = Resources.Load<Sprite>("UI/Crafting/DialogueBrush");
        optionBrush = Resources.Load<Sprite>("UI/Crafting/OptionBrush");
        panelBrush = Resources.Load<Sprite>("UI/HUD/hud_inventory_window");
        BuildInterface();
        overlay.SetActive(false);
    }

    private void OnEnable()
    {
        QuestManager.OnChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        QuestManager.OnChanged -= Refresh;
        if (IsOpen) Close();
    }

    private void Update()
    {
        if (IsOpen && PauseManager.IsPaused)
        {
            Close();
            return;
        }

        if (KeyBindings.IsRebinding || KeyBindings.RebindEndedThisFrame) return;
        if (!KeyBindings.GetDown(GameAction.QuestJournal)) return;

        if (IsOpen) Close();
        else Open();
    }

    private void OnDestroy()
    {
        if (IsOpen) Close();
    }

    private void BuildInterface()
    {
        overlay = CreateUIObject("QuestJournalOverlay", transform, Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero);
        Image dim = overlay.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.76f);
        dim.raycastTarget = true;

        RectTransform frame = CreateUIObject("JournalFrame", overlay.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero);
        frame.sizeDelta = new Vector2(1480f, 820f);
        Image frameImage = frame.gameObject.AddComponent<Image>();
        frameImage.sprite = panelBrush != null ? panelBrush : dialogueBrush;
        frameImage.color = frameImage.sprite != null ? Color.white : PanelBlack;
        frameImage.type = Image.Type.Simple;
        frameImage.raycastTarget = true;

        RectTransform header = CreateUIObject("JournalHeader", frame,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f), new Vector2(1370f, 88f));
        header.anchoredPosition = new Vector2(0f, -46f);
        Image headerImage = header.gameObject.AddComponent<Image>();
        headerImage.sprite = optionBrush;
        headerImage.color = optionBrush != null ? Color.white : RowBlack;
        TMP_Text headerText = CreateText("HeaderText", header, "▾   ▤   MISSÕES",
            new Vector2(34f, -7f), new Vector2(1150f, 70f), 42f, White, FontStyles.Bold);
        headerText.alignment = TextAlignmentOptions.MidlineLeft;

        Button closeButton = CreateButton("CloseButton", header, "X",
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-24f, 0f), new Vector2(58f, 58f));
        closeButton.onClick.AddListener(Close);

        TMP_Text listHeading = CreateText("MissionListHeading", frame, "LISTA DE MISSÕES",
            new Vector2(76f, -155f), new Vector2(430f, 44f), 23f, White, FontStyles.Bold);
        listHeading.alignment = TextAlignmentOptions.MidlineLeft;

        ScrollRect missionScroll = CreateScrollView("MissionScroll", frame,
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(68f, -210f), new Vector2(455f, 520f), out missionListContent);
        missionScroll.scrollSensitivity = 35f;

        RectTransform divider = CreateUIObject("Divider", frame,
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(2f, 575f));
        divider.anchoredPosition = new Vector2(550f, -165f);
        Image dividerImage = divider.gameObject.AddComponent<Image>();
        dividerImage.color = new Color(1f, 1f, 1f, 0.35f);

        detailStatus = CreateText("MissionStatus", frame, "MISSÃO ATUAL",
            new Vector2(600f, -155f), new Vector2(770f, 34f), 18f,
            new Color(0.82f, 0.82f, 0.79f, 1f), FontStyles.Bold);
        detailTitle = CreateText("MissionTitle", frame, "Missão",
            new Vector2(600f, -195f), new Vector2(770f, 58f), 36f, White, FontStyles.Bold);
        detailDescription = CreateText("MissionDescription", frame, "",
            new Vector2(600f, -258f), new Vector2(770f, 100f), 21f, Muted, FontStyles.Normal);
        detailDescription.alignment = TextAlignmentOptions.TopLeft;

        TMP_Text objectivesHeading = CreateText("ObjectivesHeading", frame, "OBJETIVOS",
            new Vector2(600f, -370f), new Vector2(770f, 34f), 20f, White, FontStyles.Bold);
        objectivesHeading.alignment = TextAlignmentOptions.MidlineLeft;

        ScrollRect objectiveScroll = CreateScrollView("ObjectiveScroll", frame,
            new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(594f, -414f), new Vector2(790f, 300f), out objectiveListContent);
        objectiveScroll.scrollSensitivity = 30f;

        TMP_Text hint = CreateText("JournalHint", frame, "J  FECHAR DIÁRIO",
            new Vector2(0f, 0f), new Vector2(1370f, 32f), 16f, Muted, FontStyles.Normal);
        hint.alignment = TextAlignmentOptions.MidlineRight;
        hint.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        hint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        hint.rectTransform.pivot = new Vector2(0.5f, 0f);
        hint.rectTransform.anchoredPosition = new Vector2(0f, 24f);
    }

    private void Open()
    {
        if (PauseManager.IsPaused || GameOverManager.IsGameOver ||
            SceneManager.GetActiveScene().name == SaveManager.MenuSceneName ||
            InventoryUI.IsOpen || WalkieTalkieUI.IsOpen || CraftingNpc.IsMenuOpen ||
            StorageChest.IsChestOpen) return;

        previousTimeScale = Time.timeScale;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        IsOpen = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        overlay.SetActive(true);
        Refresh();
        overlay.transform.SetAsLastSibling();
    }

    private void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (overlay != null) overlay.SetActive(false);
        if (!PauseManager.IsPaused)
        {
            Time.timeScale = previousTimeScale;
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
        }
    }

    private void Refresh()
    {
        if (missionListContent == null || objectiveListContent == null) return;
        QuestJournal journal = QuestManager.Journal;
        if (journal.Quests.Count == 0)
        {
            selectedIndex = -1;
            RenderMissionList(journal);
            RenderDetails(null, journal);
            return;
        }

        if (selectedIndex < 0 || selectedIndex >= journal.Quests.Count)
        {
            QuestData active = journal.ActiveQuest;
            selectedIndex = active != null ? IndexOf(journal, active) : journal.Quests.Count - 1;
        }
        RenderMissionList(journal);
        RenderDetails(journal.Quests[selectedIndex], journal);
    }

    private int IndexOf(QuestJournal journal, QuestData quest)
    {
        for (int i = 0; i < journal.Quests.Count; i++)
            if (journal.Quests[i] == quest) return i;
        return 0;
    }

    private void RenderMissionList(QuestJournal journal)
    {
        ClearRows(missionRows, missionListContent);
        for (int i = 0; i < journal.Quests.Count; i++)
        {
            int index = i;
            QuestData quest = journal.Quests[i];
            bool complete = journal.IsComplete(quest);
            string prefix = i == selectedIndex ? "▾  " : "›  ";
            string suffix = complete ? "   ✓" : "";
            Button row = CreateButton("Mission_" + i, missionListContent,
                prefix + quest.title + suffix, Vector2.zero, Vector2.one,
                Vector2.zero, new Vector2(0f, 72f));
            LayoutElement layout = row.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 72f;
            layout.minHeight = 72f;
            TMP_Text label = row.GetComponentInChildren<TMP_Text>();
            label.fontSize = 25f;
            label.fontStyle = i == selectedIndex ? FontStyles.Bold : FontStyles.Normal;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.margin = new Vector4(22f, 0f, 12f, 0f);
            row.onClick.AddListener(() =>
            {
                selectedIndex = index;
                Refresh();
            });
            missionRows.Add(row.gameObject);
        }
    }

    private void RenderDetails(QuestData quest, QuestJournal journal)
    {
        ClearRows(objectiveRows, objectiveListContent);
        if (quest == null)
        {
            detailStatus.text = "SEM MISSÕES";
            detailTitle.text = "Nenhuma missão disponível";
            detailDescription.text = "As missões aparecerão aqui quando forem adicionadas ao catálogo.";
            return;
        }

        bool complete = journal.IsComplete(quest);
        detailStatus.text = complete ? "MISSÃO CONCLUÍDA" :
            (quest.actNumber > 0 ? "ATO " + quest.actNumber + (string.IsNullOrWhiteSpace(quest.actTitle) ? "" : "  •  " + quest.actTitle) : "MISSÃO ATUAL");
        detailTitle.text = quest.title;
        detailDescription.text = quest.description;

        foreach (QuestData.Objective objective in quest.objectives)
        {
            int count = journal.GetCount(quest, objective);
            bool objectiveComplete = complete || count >= objective.RequiredAmount;
            RectTransform row = CreateUIObject("Objective_" + objective.id, objectiveListContent,
                Vector2.zero, Vector2.one, new Vector2(0f, 1f), Vector2.zero);
            LayoutElement layout = row.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 58f;
            layout.minHeight = 58f;
            Image background = row.gameObject.AddComponent<Image>();
            background.color = new Color(1f, 1f, 1f, 0.055f);
            background.raycastTarget = false;

            TMP_Text bullet = CreateText("Bullet", row, "•",
                new Vector2(18f, -5f), new Vector2(28f, 48f), 24f, White, FontStyles.Bold);
            bullet.alignment = TextAlignmentOptions.MidlineLeft;
            TMP_Text description = CreateText("ObjectiveDescription", row, objective.description,
                new Vector2(50f, -5f), new Vector2(570f, 48f), 20f,
                objectiveComplete ? new Color(0.77f, 0.81f, 0.77f, 1f) : White, FontStyles.Normal);
            description.alignment = TextAlignmentOptions.MidlineLeft;
            string progress = objectiveComplete ? "✓" : count + "/" + objective.RequiredAmount;
            TMP_Text countText = CreateText("ObjectiveProgress", row, progress,
                new Vector2(650f, -5f), new Vector2(100f, 48f), 23f, White, FontStyles.Bold);
            countText.alignment = TextAlignmentOptions.MidlineRight;
            objectiveRows.Add(row.gameObject);
        }
    }

    private void ClearRows(List<GameObject> rows, RectTransform parent)
    {
        for (int i = 0; i < rows.Count; i++)
            if (rows[i] != null) Destroy(rows[i]);
        rows.Clear();
    }

    private ScrollRect CreateScrollView(string name, Transform parent, Vector2 anchorMin,
        Vector2 anchorMax, Vector2 position, Vector2 size, out RectTransform content)
    {
        RectTransform root = CreateUIObject(name, parent, anchorMin, anchorMax,
            new Vector2(0f, 1f), size);
        root.anchoredPosition = position;
        ScrollRect scroll = root.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        RectTransform viewport = CreateUIObject("Viewport", root, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero);
        Image viewportImage = viewport.gameObject.AddComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.015f);
        viewportImage.raycastTarget = true;
        Mask mask = viewport.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        content = CreateUIObject("Content", viewport, new Vector2(0f, 1f), Vector2.one,
            new Vector2(0f, 1f), new Vector2(0f, 0f));
        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.padding = new RectOffset(0, 8, 2, 8);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport;
        scroll.content = content;
        return scroll;
    }

    private Button CreateButton(string name, Transform parent, string text,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
    {
        RectTransform rect = CreateUIObject(name, parent, anchorMin, anchorMax,
            new Vector2(0f, 1f), size);
        rect.anchoredPosition = position;
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = optionBrush;
        image.color = optionBrush != null ? Color.white : RowBlack;
        image.raycastTarget = true;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
        colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
        colors.selectedColor = Color.white;
        button.colors = colors;

        TMP_Text label = CreateText("Label", rect, text,
            new Vector2(0f, 0f), Vector2.zero, 23f, White, FontStyles.Normal);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        label.rectTransform.offsetMin = new Vector2(28f, 0f);
        label.rectTransform.offsetMax = new Vector2(-12f, 0f);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        return button;
    }

    private TMP_Text CreateText(string name, Transform parent, string value,
        Vector2 position, Vector2 size, float fontSize, Color color, FontStyles style)
    {
        RectTransform rect = CreateUIObject(name, parent, new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(0f, 1f), size);
        rect.anchoredPosition = position;
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.fontStyle = style;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private RectTransform CreateUIObject(string name, Transform parent, Vector2 anchorMin,
        Vector2 anchorMax, Vector2 pivot, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        return rect;
    }
}
