using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Aviso visual do boss: vinheta escura nas bordas que cresce em direção ao centro
/// enquanto pulsa no ritmo de um coração. Tem um "!!!" acima do player.
///
/// Funciona como um timer:
///   - Fora do armário: o tempo avança (vinheta cresce).
///   - Escondido: o tempo pausa, mas a vinheta retrai visualmente (alívio).
///   - Sai do armário: a vinheta volta rapidamente pro ponto onde o tempo parou.
///
/// O tempo lógico (progress) e o visual (visualProgress) são separados.
/// </summary>
public class BossWarningOverlay : MonoBehaviour
{
    [Header("Vinheta")]
    public Image vignette;
    public Sprite vignetteSprite;

    [Header("Progressão")]
    [Tooltip("Duração do aviso. Se 0, usa o warningDuration do BossEncounterManager.")]
    public float duration = 0f;

    [Tooltip("Escala no INÍCIO (sprite grande → buraco grande → quase nada escuro).")]
    public float startScale = 8f;

    [Tooltip("Escala no FIM (sprite menor → buraco pequeno → quase tudo escuro).")]
    public float endScale = 3f;

    [Header("Pulso (batimento)")]
    public float pulseBPM = 72f;

    [Range(0f, 0.3f)]
    public float pulseScaleAmount = 0.05f;

    [Range(0f, 0.5f)]
    public float pulseAlphaAmount = 0.15f;

    [Header("Velocidade visual (retração e volta)")]
    [Tooltip("Tempo que a vinheta leva pra retrair quando o jogador se esconde.")]
    public float retractDuration = 0.4f;

    [Tooltip("Tempo que a vinheta leva pra voltar pro ponto do timer quando o jogador sai.")]
    public float returnDuration = 0.4f;

    [Header("Alert Icon (!!!)")]
    public RectTransform alertRoot;
    public Vector3 alertWorldOffset = new Vector3(0f, 2.5f, 0f);
    public float alertBobAmount = 0.15f;
    public float alertBobSpeed = 3f;

    [Header("Fade in/out")]
    public float fadeInDuration = 0.4f;
    public float fadeOutDuration = 0.6f;

    CanvasGroup canvasGroup;
    Canvas parentCanvas;
    RectTransform canvasRect;
    Transform player;
    Camera cam;

    bool active = false;
    float progress = 0f;         // timer lógico (não retrocede)
    float visualProgress = 0f;   // visual (retrai e volta)
    float effectiveDuration = 10f;

    void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null)
            canvasRect = parentCanvas.GetComponent<RectTransform>();

        SetupVignette();

        if (alertRoot != null)
            alertRoot.gameObject.SetActive(false);

        cam = Camera.main;
    }

    void SetupVignette()
    {
        if (vignette == null) return;

        if (vignetteSprite != null)
            vignette.sprite = vignetteSprite;
        else if (vignette.sprite == null)
            vignette.sprite = GenerateVignetteSprite();

        RectTransform vRect = vignette.rectTransform;
        vRect.anchorMin = new Vector2(0.5f, 0.5f);
        vRect.anchorMax = new Vector2(0.5f, 0.5f);
        vRect.pivot = new Vector2(0.5f, 0.5f);
        vRect.anchoredPosition = Vector2.zero;

        vignette.raycastTarget = false;
        vignette.color = new Color(0f, 0f, 0f, 1f);
    }

    void Update()
    {
        if (!active) return;

        UpdateProgress();
        UpdateVignette();
        UpdateAlert();
    }

    void UpdateProgress()
    {
        // =========================================================
        // 1. TIMER LÓGICO (progress)
        // =========================================================
        // Sempre avança enquanto o aviso está ativo. O jogador se esconder
        // NÃO pausa o tempo — o boss vai chegar de qualquer jeito no fim
        // do warningDuration. É o que dá a sensação de "tempo escorrendo".
        float normalSpeed = effectiveDuration > 0f ? 1f / effectiveDuration : 1f;
        progress = Mathf.MoveTowards(progress, 1f, Time.deltaTime * normalSpeed);

        // =========================================================
        // 2. PROGRESSO VISUAL (visualProgress)
        // =========================================================
        // Escondido: retrai rápido pra 0 (alívio).
        // Fora: sobe rápido de volta pro ponto do timer (progress).
        float targetVisual = HidingSpot.PlayerIsHiding ? 0f : progress;

        float visualSpeed = HidingSpot.PlayerIsHiding
            ? 1f / Mathf.Max(0.0001f, retractDuration)
            : 1f / Mathf.Max(0.0001f, returnDuration);

        visualProgress = Mathf.MoveTowards(
            visualProgress,
            targetVisual,
            Time.deltaTime * visualSpeed
        );
    }

    void UpdateVignette()
    {
        if (vignette == null) return;

        float canvasDiag = canvasRect != null
     ? canvasRect.rect.size.magnitude * 1.2f   // 20% de folga
     : Mathf.Sqrt(Screen.width * Screen.width + Screen.height * Screen.height) * 1.2f;

        // Usa o VISUAL, não o lógico
        float baseScale = Mathf.Lerp(startScale, endScale, visualProgress);

        float hb = HeartbeatPattern(Time.time);
        float scaleWithPulse = baseScale * (1f + hb * pulseScaleAmount);

        vignette.rectTransform.sizeDelta = new Vector2(
            canvasDiag * scaleWithPulse,
            canvasDiag * scaleWithPulse
        );

        float alpha = 1f - (hb * pulseAlphaAmount);
        vignette.color = new Color(0f, 0f, 0f, alpha);
    }

    void UpdateAlert()
    {
        if (alertRoot == null) return;

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
            else return;
        }

        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Vector3 worldPos = player.position + alertWorldOffset;
        Vector3 screenPos = cam.WorldToScreenPoint(worldPos);

        if (screenPos.z <= 0f)
        {
            if (alertRoot.gameObject.activeSelf)
                alertRoot.gameObject.SetActive(false);
            return;
        }

        float bob = Mathf.Sin(Time.time * alertBobSpeed) * alertBobAmount;
        screenPos.y += bob;

        Vector2 localPoint;

        if (parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, screenPos, null, out localPoint
            );
        }
        else
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, screenPos, parentCanvas.worldCamera, out localPoint
            );
        }

        alertRoot.anchoredPosition = localPoint;

        if (!alertRoot.gameObject.activeSelf)
            alertRoot.gameObject.SetActive(true);
    }

    float HeartbeatPattern(float t)
    {
        if (pulseBPM <= 0f) return 0f;

        float beatPeriod = 60f / pulseBPM;
        float phase = (t % beatPeriod) / beatPeriod;

        float lub = Mathf.Exp(-Mathf.Pow((phase - 0f) * 15f, 2f));
        float dub = 0.7f * Mathf.Exp(-Mathf.Pow((phase - 0.25f) * 15f, 2f));

        return Mathf.Clamp01(lub + dub);
    }

    public void ShowWarning()
    {
        if (active) return;

        // Garante que o objeto está ativo antes de rodar a Coroutine
        gameObject.SetActive(true);

        active = true;
        progress = 0f;
        visualProgress = 0f;

        effectiveDuration = duration > 0f
            ? duration
            : (BossEncounterManager.Instance != null
                ? BossEncounterManager.Instance.warningDuration
                : 10f);

        if (alertRoot != null)
            alertRoot.gameObject.SetActive(true);

        StartCoroutine(FadeIn());
    }

    public void HideWarning()
    {
        if (!active) return;
        StartCoroutine(FadeOutAndHide());
    }

    IEnumerator FadeIn()
    {
        float t = 0f;
        while (t < fadeInDuration)
        {
            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Clamp01(t / fadeInDuration);
            yield return null;
        }
        canvasGroup.alpha = 1f;
    }

    IEnumerator FadeOutAndHide()
    {
        float startAlpha = canvasGroup.alpha;
        float t = 0f;

        while (t < fadeOutDuration)
        {
            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t / fadeOutDuration);
            yield return null;
        }

        canvasGroup.alpha = 0f;
        active = false;
        progress = 0f;
        visualProgress = 0f;

        if (alertRoot != null)
            alertRoot.gameObject.SetActive(false);
    }

    public static Sprite GenerateVignetteSprite(
    int size = 512,
    float innerRadius = 0.06f,
    float outerRadius = 0.18f
)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float maxDist = size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 pos = new Vector2(x + 0.5f, y + 0.5f);
                float dist = Vector2.Distance(pos, center) / maxDist;

                float alpha = Mathf.SmoothStep(
                    0f, 1f,
                    Mathf.InverseLerp(innerRadius, outerRadius, dist)
                );

                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}