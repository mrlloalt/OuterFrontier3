using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class Flashlight : MonoBehaviour
{
    [Header("Bateria")]
    public float maxBattery = 100f;
    public float currentBattery;

    [Header("Status")]
    [Tooltip("Se true, gasta menos bateria (6.67/min em vez de 10/min)")]
    public bool hasUpgrade = false;

    // NOVO: Impede de ligar a lanterna na introdução
    public static bool CanUse { get; set; } = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCanUse()
    {
        CanUse = true;
    }

    [Header("Taxas (Por Minuto)")]
    public float drainRateNormal = 10f;
    public float drainRateUpgraded = 6.67f;

    [Header("Perda de Força (Visual)")]
    [Range(0f, 1f)] public float lowBatteryThreshold = 0.20f;
    public bool dimWhenLow = true;
    [Range(0f, 1f)] public float minFlickerIntensity = 0.15f;
    public float flickerSpeed = 8f;

    [Header("Luz")]
    public Light spotLight;

    [Header("Fallback (só se spotLight vazio)")]
    public float lightRange = 25f;
    public float spotAngle = 55f;
    public float intensity = 3f;
    public Color lightColor = new Color(1f, 0.96f, 0.83f);

    public bool IsOn { get; private set; }
    public float BatteryPercent => maxBattery > 0f ? Mathf.Clamp01(currentBattery / maxBattery) : 0f;

    PlayerInventory inventory;
    float baseIntensity;
    float flickerTimer;

    [Header("Aviso de bateria crítica")]
    [SerializeField] private float lowBatteryWarningSeconds = 5f;
    [SerializeField] private float warningBlinkSpeed = 2.5f;
    private Canvas lowBatteryWarningCanvas;
    private TextMeshProUGUI lowBatteryWarningText;

    void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        currentBattery = maxBattery;

        if (spotLight == null) CreateDefaultLight();

        baseIntensity = spotLight.intensity;
        spotLight.enabled = false;
        IsOn = false;
        CreateLowBatteryWarningUI();
    }

    void CreateDefaultLight()
    {
        GameObject holder = new GameObject("FlashlightLight");
        holder.transform.SetParent(transform, false);

        GameObject lightGO = new GameObject("Light");
        lightGO.transform.SetParent(holder.transform, false);

        spotLight = lightGO.AddComponent<Light>();
        spotLight.type = LightType.Spot;
        spotLight.range = lightRange;
        spotLight.spotAngle = spotAngle;
        spotLight.intensity = intensity;
        spotLight.color = lightColor;
        spotLight.shadows = LightShadows.Soft;
    }

    void Start()
    {
        AttachLightToHand();
    }

    void LateUpdate()
    {
        PlayerMovement movement = GetComponent<PlayerMovement>();
        if (spotLight != null && movement != null)
            spotLight.transform.rotation = movement.transform.rotation;
    }

    void AttachLightToHand()
    {
        PlayerMovement movement = GetComponent<PlayerMovement>();
        Animator playerAnimator = movement != null ? movement.animator : GetComponentInChildren<Animator>(true);
        if (spotLight == null || playerAnimator == null) return;

        Transform hand = null;
        if (playerAnimator.avatar != null && playerAnimator.avatar.isValid && playerAnimator.avatar.isHuman)
            hand = playerAnimator.GetBoneTransform(HumanBodyBones.RightHand);
        if (hand == null) hand = playerAnimator.transform;

        spotLight.transform.SetParent(hand, false);
        spotLight.transform.localPosition = new Vector3(0f, 0f, 0.06f);
        spotLight.transform.localRotation = Quaternion.identity;
    }

    void Update()
    {
        // O estado de desbloqueio da introdução é a fonte de verdade.
        // Evita que o bloqueio estático fique preso após a sequência.
        if (!CanUse && StoryIntroManager.HasFinishedIntro)
            CanUse = true;

        if (GameOverManager.IsGameOver || PauseManager.IsPaused) return;

        if (KeyBindings.GetDown(GameAction.Flashlight)) Toggle();

        UpdateLowBatteryWarning();
        if (!IsOn) return;

        float currentDrain = hasUpgrade ? drainRateUpgraded : drainRateNormal;
        currentBattery -= (currentDrain / 60f) * Time.deltaTime;

        if (currentBattery <= 0f)
        {
            currentBattery = 0f;
            ForceOff();
            return;
        }

        UpdateIntensity();
    }

    void UpdateIntensity()
    {
        float percent = BatteryPercent;

        if (percent > lowBatteryThreshold)
        {
            spotLight.intensity = baseIntensity;
            return;
        }

        float intensityScale = dimWhenLow ? Mathf.InverseLerp(0f, lowBatteryThreshold, percent) : 1f;
        flickerTimer += Time.deltaTime * flickerSpeed;
        float flicker = 0.5f + 0.5f * Mathf.Sin(flickerTimer);
        float flickerMultiplier = Mathf.Lerp(minFlickerIntensity, 1f, flicker);

        spotLight.intensity = baseIntensity * intensityScale * flickerMultiplier;
    }

    public void Toggle()
    {
        // Recupera o desbloqueio caso a cena tenha mantido o estado estático antigo.
        if (!CanUse && StoryIntroManager.HasFinishedIntro)
            CanUse = true;

        if (!CanUse || GameOverManager.IsGameOver || PauseManager.IsPaused) return;

        if (IsOn)
        {
            ForceOff();
            return;
        }

        if (currentBattery <= 0f) return;

        // Reanexa a luz à mão ao ligar, independentemente da ordem de Start() na cena.
        AttachLightToHand();
        IsOn = true;
        if (spotLight != null)
        {
            spotLight.gameObject.SetActive(true);
            spotLight.enabled = true;
            spotLight.intensity = baseIntensity;
        }
        NotifyPlayer();
    }

    public void TurnOff()
    {
        ForceOff();
    }

    void ForceOff()
    {
        IsOn = false;
        if (spotLight != null) spotLight.enabled = false;
        NotifyPlayer();
    }

    void NotifyPlayer()
    {
        PlayerMovement movement = GetComponent<PlayerMovement>();
        if (movement != null) movement.SetLanternState(IsOn, IsOn);
    }

    public void Recharge(float amount)
    {
        currentBattery = Mathf.Clamp(currentBattery + amount, 0f, maxBattery);
    }
    void CreateLowBatteryWarningUI()
    {
        GameObject canvasObject = new GameObject(
            "FlashlightLowBatteryWarningCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster), typeof(CanvasGroup));
        canvasObject.layer = LayerMask.NameToLayer("UI");

        lowBatteryWarningCanvas = canvasObject.GetComponent<Canvas>();
        lowBatteryWarningCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        lowBatteryWarningCanvas.sortingOrder = 310;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GraphicRaycaster raycaster = canvasObject.GetComponent<GraphicRaycaster>();
        raycaster.enabled = false;

        CanvasGroup group = canvasObject.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        RectTransform rect = canvasObject.GetComponent<RectTransform>();
        // Mesma posição e dimensões do aviso de limite da área segura.
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 275f);
        rect.sizeDelta = new Vector2(1700f, 150f);

        GameObject textObject = new GameObject("WarningText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(canvasObject.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        lowBatteryWarningText = textObject.GetComponent<TextMeshProUGUI>();
        CraftingSceneView dialogueView = FindAnyObjectByType<CraftingSceneView>();
        lowBatteryWarningText.font = dialogueView != null && dialogueView.DialogueFont != null
            ? dialogueView.DialogueFont
            : TMP_Settings.defaultFontAsset;
        lowBatteryWarningText.fontSize = 42f;
        lowBatteryWarningText.fontStyle = FontStyles.Bold;
        lowBatteryWarningText.color = new Color(1f, 0.18f, 0.12f, 1f);
        lowBatteryWarningText.alignment = TextAlignmentOptions.Center;
        lowBatteryWarningText.textWrappingMode = TextWrappingModes.Normal;
        lowBatteryWarningText.raycastTarget = false;
        lowBatteryWarningText.text = "AVISO: A LANTERNA VAI APAGAR EM 5s";
        lowBatteryWarningText.enabled = true;
    }

    void UpdateLowBatteryWarning()
    {
        if (lowBatteryWarningCanvas == null || lowBatteryWarningText == null) return;

        float drainPerSecond = (hasUpgrade ? drainRateUpgraded : drainRateNormal) / 60f;
        float secondsRemaining = drainPerSecond > 0f ? currentBattery / drainPerSecond : float.PositiveInfinity;
        bool shouldShow = IsOn && currentBattery > 0f && secondsRemaining <= lowBatteryWarningSeconds;

        CanvasGroup group = lowBatteryWarningCanvas.GetComponent<CanvasGroup>();
        if (!shouldShow)
        {
            group.alpha = 0f;
            return;
        }

        lowBatteryWarningText.text = "AVISO: A LANTERNA VAI APAGAR EM " +
                                     Mathf.CeilToInt(Mathf.Max(0f, secondsRemaining)) + "s";
        // Pisca lentamente sem fazer a tela inteira piscar.
        group.alpha = Mathf.Lerp(0.2f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * warningBlinkSpeed));
    }

    void OnDestroy()
    {
        if (lowBatteryWarningCanvas != null)
            Destroy(lowBatteryWarningCanvas.gameObject);
    }

}