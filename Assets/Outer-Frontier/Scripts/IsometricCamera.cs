using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public class IsometricCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Posicionamento")]
    public Vector3 offset = new Vector3(1000f, 1000f, -1000f);

    [Header("Follow")]
    public float smoothSpeed = 10f;
    public bool lookAtTarget = true;

    [Header("Ângulo Isométrico")]
    public Vector3 isometricRotation = new Vector3(30f, -45f, 0f);

    [Header("Visibilidade da caverna")]
    [SerializeField] private string caveObjectName = "caverna com duas aberturas";
    [SerializeField, Range(0.05f, 0.6f)] private float caveOccludedAlpha = 0.18f;
    [SerializeField] private float caveFadeSpeed = 4f;
    [SerializeField] private float playerAimHeight = 1f;

    private GameObject caveRoot;
    private Renderer[] caveRenderers = new Renderer[0];
    private Material[][] originalMaterials = new Material[0][];
    private Material[][] fadeMaterials = new Material[0][];
    private ShadowCastingMode[] originalShadowModes = new ShadowCastingMode[0];
    private float[] currentAlphas = new float[0];
    private Bounds caveBounds;

    void Awake()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        RestoreCaveMaterials();
    }

    void Start()
    {
        transform.rotation = Quaternion.Euler(isometricRotation);
        FindTarget();
        FindCave();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RestoreCaveMaterials();
        target = null;
        FindTarget();
        FindCave();
    }

    void FindTarget()
    {
        if (target != null) return;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) target = player.transform;
    }

    void FindCave()
    {
        caveRoot = GameObject.Find(caveObjectName);
        if (caveRoot == null) return;

        caveRenderers = caveRoot.GetComponentsInChildren<Renderer>(true);
        if (caveRenderers.Length == 0) return;

        originalMaterials = new Material[caveRenderers.Length][];
        fadeMaterials = new Material[caveRenderers.Length][];
        originalShadowModes = new ShadowCastingMode[caveRenderers.Length];
        currentAlphas = new float[caveRenderers.Length];

        bool hasBounds = false;
        for (int i = 0; i < caveRenderers.Length; i++)
        {
            Renderer caveRenderer = caveRenderers[i];
            if (caveRenderer == null) continue;

            if (!hasBounds)
            {
                caveBounds = caveRenderer.bounds;
                hasBounds = true;
            }
            else
            {
                caveBounds.Encapsulate(caveRenderer.bounds);
            }

            originalMaterials[i] = caveRenderer.sharedMaterials;
            originalShadowModes[i] = caveRenderer.shadowCastingMode;
            currentAlphas[i] = 1f;

            Material[] originals = originalMaterials[i];
            Material[] copies = new Material[originals.Length];
            for (int j = 0; j < originals.Length; j++)
            {
                if (originals[j] == null) continue;

                copies[j] = new Material(originals[j]);
                ConfigureTransparentMaterial(copies[j]);
            }

            fadeMaterials[i] = copies;
            caveRenderer.sharedMaterials = copies;
        }
    }

    void ConfigureTransparentMaterial(Material material)
    {
        if (!material.HasProperty("_Surface") || !material.HasProperty("_BaseColor"))
            return;

        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", 5f);
        material.SetFloat("_DstBlend", 10f);
        material.SetFloat("_ZWrite", 0f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.DisableKeyword("_ALPHATEST_ON");
        material.renderQueue = (int)RenderQueue.Transparent;
    }

    void LateUpdate()
    {
        if (target == null)
        {
            FindTarget();
            if (target == null) return;
        }

        Vector3 desiredPosition = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.unscaledDeltaTime);

        if (lookAtTarget)
            transform.LookAt(target.position);

        UpdateCaveVisibility();
    }

    void UpdateCaveVisibility()
    {
        if (caveRoot == null || caveRenderers.Length == 0 || target == null) return;

        Vector3 playerPoint = target.position + Vector3.up * playerAimHeight;
        Vector3 toPlayer = playerPoint - transform.position;
        float playerDistance = toPlayer.magnitude;
        if (playerDistance <= 0.01f) return;

        Ray cameraRay = new Ray(transform.position, toPlayer / playerDistance);
        bool playerInsideCave = caveBounds.Contains(target.position);
        float step = caveFadeSpeed * Time.deltaTime;

        for (int i = 0; i < caveRenderers.Length; i++)
        {
            Renderer caveRenderer = caveRenderers[i];
            if (caveRenderer == null) continue;

            bool blocksPlayer = false;
            if (playerInsideCave &&
                caveRenderer.bounds.IntersectRay(cameraRay, out float hitDistance))
            {
                blocksPlayer = hitDistance < playerDistance - 0.25f;
            }

            float targetAlpha = blocksPlayer ? caveOccludedAlpha : 1f;
            currentAlphas[i] = Mathf.MoveTowards(currentAlphas[i], targetAlpha, step);
            ApplyAlpha(i, currentAlphas[i]);

            caveRenderer.shadowCastingMode = currentAlphas[i] < 0.98f
                ? ShadowCastingMode.Off
                : originalShadowModes[i];
        }
    }

    void ApplyAlpha(int rendererIndex, float alpha)
    {
        Material[] materials = fadeMaterials[rendererIndex];
        if (materials == null) return;

        for (int i = 0; i < materials.Length; i++)
        {
            Material material = materials[i];
            if (material == null || !material.HasProperty("_BaseColor")) continue;

            Color color = material.GetColor("_BaseColor");
            color.a = alpha;
            material.SetColor("_BaseColor", color);

            if (material.HasProperty("_Color"))
            {
                Color legacyColor = material.GetColor("_Color");
                legacyColor.a = alpha;
                material.SetColor("_Color", legacyColor);
            }
        }
    }

    void RestoreCaveMaterials()
    {
        for (int i = 0; i < caveRenderers.Length; i++)
        {
            Renderer caveRenderer = caveRenderers[i];
            if (caveRenderer != null)
            {
                if (originalMaterials != null && i < originalMaterials.Length && originalMaterials[i] != null)
                    caveRenderer.sharedMaterials = originalMaterials[i];

                if (originalShadowModes != null && i < originalShadowModes.Length)
                    caveRenderer.shadowCastingMode = originalShadowModes[i];
            }

            if (fadeMaterials != null && i < fadeMaterials.Length && fadeMaterials[i] != null)
            {
                for (int j = 0; j < fadeMaterials[i].Length; j++)
                {
                    if (fadeMaterials[i][j] != null)
                        Destroy(fadeMaterials[i][j]);
                }
            }
        }

        caveRoot = null;
        caveRenderers = new Renderer[0];
        originalMaterials = new Material[0][];
        fadeMaterials = new Material[0][];
        originalShadowModes = new ShadowCastingMode[0];
        currentAlphas = new float[0];
    }
}