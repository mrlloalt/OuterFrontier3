using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Botão do menu com "pincelada" branca atrás do texto quando selecionado.
/// Mouse, teclado e controle passam todos pela seleção do EventSystem,
/// então nunca aparecem dois botões destacados ao mesmo tempo.
/// Botão desativado (interactable = false) fica com o texto cinza e sem pincelada.
/// </summary>
[RequireComponent(typeof(Selectable))]
public class BrushButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    [Header("Referências")]
    [Tooltip("Filho 'Brush' com a pincelada. Precisa estar ACIMA do texto na Hierarchy (fica atrás).")]
    [SerializeField] Image brush;
    [Tooltip("Texto do botão (TextMeshPro ou Text legado).")]
    [SerializeField] Graphic label;

    [Header("Cores do texto")]
    [SerializeField] Color normalColor = Color.white;
    [SerializeField] Color selectedColor = Color.black;
    [Tooltip("Cor do texto quando o botão está desativado (ex: Continuar sem jogo em andamento).")]
    [SerializeField] Color disabledColor = new Color(0.45f, 0.45f, 0.45f, 1f);

    [Header("Pulinho ao selecionar")]
    [Tooltip("Escala do botão quando selecionado (1 = sem aumentar).")]
    [SerializeField] float selectedScale = 1.1f;
    [Tooltip("Quantas unidades o botão sobe quando selecionado.")]
    [SerializeField] float selectedYOffset = 10f;
    [Tooltip("Velocidade da animação (Lerp). Quanto maior, mais rápido.")]
    [SerializeField] float animationSpeed = 15f;

    [Header("Opcional (abas de Configurações)")]
    [Tooltip("Se preenchido, a pincelada continua ligada enquanto o foco estiver DENTRO deste objeto " +
             "(ex: ao mexer num slider do AudioContent). Quando o foco vai para outro botão, apaga. " +
             "Use nas abas: Áudio -> AudioContent, Gráficos -> GraphicsContent, etc.")]
    [FormerlySerializedAs("keepHighlightWhileActive")]
    [SerializeField] GameObject keepHighlightWhileInside;

    public static bool SelectionLocked { get; set; } = false;

    Selectable selectable;
    bool selected;
    bool shown;
    bool interactableShown = true;

    RectTransform rect;
    Vector2 basePos;
    Vector3 baseScale;
    bool baseSaved;

    void Reset()
    {
        // Preenche sozinho ao adicionar o componente no Inspector
        Transform b = transform.Find("Brush");
        if (b != null) brush = b.GetComponent<Image>();

        label = GetComponentInChildren<TMP_Text>();
        if (label == null) label = GetComponentInChildren<Text>();
    }

    void Awake()
    {
        selectable = GetComponent<Selectable>();
        if (brush != null) brush.raycastTarget = false;
        rect = transform as RectTransform;
    }

    void OnEnable()
    {
        selected = false;
        SaveBase();

        // Reseta o botão pra posição original (sem pulinho) ao ligar
        if (rect != null && baseSaved)
        {
            rect.anchoredPosition = basePos;
            rect.localScale = baseScale;
        }

        Apply(Compute());
    }

    void OnDisable()
    {
        // Volta ao lugar de origem (senão o botão reabre "no alto")
        if (rect != null && baseSaved)
        {
            rect.anchoredPosition = basePos;
            rect.localScale = baseScale;
        }
    }

    void SaveBase()
    {
        if (rect == null || baseSaved) return;
        basePos = rect.anchoredPosition;
        baseScale = rect.localScale;
        baseSaved = true;
    }

    void Update()
    {
        // Barato (poucos botões): reavalia todo frame para a aba acompanhar o foco
        // e para o botão reagir quando ficar ativo/desativado.
        bool on = Compute();
        bool inter = selectable == null || selectable.IsInteractable();
        if (on != shown || inter != interactableShown) Apply(on);

        // Pulinho suave (Lerp contínuo)
        if (rect != null && baseSaved)
        {
            Vector3 targetScale = shown ? new Vector3(baseScale.x * selectedScale, baseScale.y * selectedScale, baseScale.z) : baseScale;
            Vector2 targetPos = shown ? basePos + new Vector2(0f, selectedYOffset) : basePos;

            rect.localScale = Vector3.Lerp(rect.localScale, targetScale, Time.unscaledDeltaTime * animationSpeed);
            rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, targetPos, Time.unscaledDeltaTime * animationSpeed);
        }
    }

    bool Compute()
    {
        // Botão desativado nunca mostra a pincelada
        if (selectable != null && !selectable.IsInteractable()) return false;

        if (selected) return true;

        // Aba: continua acesa só enquanto o foco estiver dentro do conteúdo dela
        if (keepHighlightWhileInside != null)
        {
            EventSystem es = EventSystem.current;
            if (es != null)
            {
                GameObject current = es.currentSelectedGameObject;
                if (current != null && current.transform.IsChildOf(keepHighlightWhileInside.transform))
                    return true;
            }
        }

        return false;
    }

    void Apply(bool on)
    {
        shown = on;
        interactableShown = selectable == null || selectable.IsInteractable();

        if (brush != null) brush.enabled = on;
        if (label != null)
            label.color = !interactableShown ? disabledColor : (on ? selectedColor : normalColor);
    }

    public void OnSelect(BaseEventData eventData) { selected = true; RefreshNow(); }
    public void OnDeselect(BaseEventData eventData) { selected = false; RefreshNow(); }

    // Reage NA HORA (sem esperar o proximo Update)
    void RefreshNow()
    {
        if (!isActiveAndEnabled) return;
        bool on = Compute();
        if (on != shown) Apply(on);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // Se a seleção está trancada, o hover não troca o destaque
        if (SelectionLocked) return;

        // Mouse por cima = seleciona (mesmo caminho do teclado/controle)
        if (selectable != null && !selectable.IsInteractable()) return;
        EventSystem.current.SetSelectedGameObject(gameObject);
    }
}