using UnityEngine;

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

    void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        currentBattery = maxBattery;

        if (spotLight == null) CreateDefaultLight();

        baseIntensity = spotLight.intensity;
        spotLight.enabled = false;
        IsOn = false;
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
        if (GameOverManager.IsGameOver || PauseManager.IsPaused) return;

        if (KeyBindings.GetDown(GameAction.Flashlight)) Toggle();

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
        if (!CanUse) return; // NOVO: Checa se pode ligar

        if (IsOn) ForceOff();
        else
        {
            if (currentBattery <= 0f) return;
            IsOn = true;
            spotLight.enabled = true;
            spotLight.intensity = baseIntensity;
            NotifyPlayer();
        }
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
}