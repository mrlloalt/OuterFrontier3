using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movimento")]
    public float walkSpeed = 4f;
    public float runSpeed = 8f;
    public float rotationSpeed = 10f;

    [Header("Pulo")]
    public float jumpForce = 6f;
    public LayerMask groundLayer;
    public float groundCheckDistance = 0.2f;
    public float groundCheckRadius = 0.3f;

    [Header("Câmera")]
    public Transform cameraTransform;

    [Header("Fome")]
    public PlayerHunger hunger;

    [Header("Animação")]
    public Animator animator;

    [Header("Estamina")]
    public float maxStamina = 100f;
    public float currentStamina;
    public float staminaDrainRate = 15f;
    public float staminaRegenRate = 10f;
    public float regenDelay = 1.5f;
    [Range(0f, 1f)] public float minStaminaToRunPercent = 0.5f;

    public bool IsExhausted { get; private set; } = false;
    private float regenTimer;

    private Rigidbody rb;
    private Vector3 moveDirection;
    private bool isGrounded;
    private bool isRunning;
    private float currentSpeed;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

        currentStamina = maxStamina;
    }

    void Update()
    {
        if (InventoryUI.IsOpen || CraftingNpc.IsMenuOpen || PauseManager.IsPaused || HidingSpot.PlayerIsHiding)
        {
            moveDirection = Vector3.zero; isRunning = false; currentSpeed = 0f;
            if (rb != null && !rb.isKinematic) rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);

            UpdateAnimator();
            HandleStamina();
            return;
        }

        HandleInput();
        CheckGrounded();
        UpdateAnimator();
        HandleStamina();

        if (KeyBindings.GetDown(GameAction.Jump) && isGrounded)
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }
    }

    void HandleInput()
    {
        float horizontal = 0f;
        float vertical = 0f;

        if (KeyBindings.GetHeld(GameAction.MoveForward)) vertical += 1f;
        if (KeyBindings.GetHeld(GameAction.MoveBack)) vertical -= 1f;
        if (KeyBindings.GetHeld(GameAction.MoveRight)) horizontal += 1f;
        if (KeyBindings.GetHeld(GameAction.MoveLeft)) horizontal -= 1f;

        bool wantsToRun = KeyBindings.GetHeld(GameAction.Run) && !IsExhausted;

        Vector3 inputDir = new Vector3(horizontal, 0f, vertical).normalized;
        bool isMoving = inputDir.magnitude >= 0.1f;

        if (hunger != null) isRunning = wantsToRun && isMoving;
        else isRunning = wantsToRun && isMoving;

        if (isMoving && cameraTransform != null)
        {
            Vector3 camForward = cameraTransform.forward; Vector3 camRight = cameraTransform.right;
            camForward.y = 0f; camRight.y = 0f; camForward.Normalize(); camRight.Normalize();
            moveDirection = (camForward * vertical + camRight * horizontal).normalized;
        }
        else moveDirection = Vector3.zero;

        currentSpeed = isRunning ? runSpeed : walkSpeed;
    }

    void HandleStamina()
    {
        if (isRunning && moveDirection.magnitude >= 0.1f)
        {
            currentStamina -= staminaDrainRate * Time.deltaTime;
            regenTimer = regenDelay;

            if (currentStamina <= 0f)
            {
                currentStamina = 0f;
                IsExhausted = true;
            }
        }
        else
        {
            if (regenTimer > 0f)
            {
                regenTimer -= Time.deltaTime;
            }
            else if (currentStamina < maxStamina)
            {
                currentStamina += staminaRegenRate * Time.deltaTime;

                if (IsExhausted && currentStamina >= (maxStamina * minStaminaToRunPercent))
                {
                    IsExhausted = false;
                }
            }
        }

        currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);
    }

    void FixedUpdate()
    {
        if (HidingSpot.PlayerIsHiding) return;
        MoveCharacter();
    }

    void MoveCharacter()
    {
        if (moveDirection.magnitude >= 0.1f)
        {
            Vector3 targetVelocity = moveDirection * currentSpeed;

            float currentYVelocity = rb.linearVelocity.y;

            // TRAVA ANTI-FOGUETE: Se não está no chão e a velocidade pra cima for maior que a do pulo, segura.
            if (!isGrounded && currentYVelocity > jumpForce)
            {
                currentYVelocity = jumpForce;
            }

            rb.linearVelocity = new Vector3(targetVelocity.x, currentYVelocity, targetVelocity.z);
            transform.rotation = Quaternion.Slerp(transform.rotation, LookRotationSmooth(moveDirection), rotationSpeed * Time.deltaTime);
        }
        else
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }
    }

    Quaternion LookRotationSmooth(Vector3 dir) => Quaternion.LookRotation(dir);

    void UpdateAnimator()
    {
        if (animator == null) return;
        float animationSpeed = isRunning ? runSpeed : (moveDirection.magnitude >= 0.1f ? walkSpeed : 0f);
        animator.SetFloat("Speed", animationSpeed);
    }

    void CheckGrounded()
    {
        isGrounded = Physics.CheckSphere(
            transform.position + Vector3.down * (groundCheckDistance * 100f), // Multipliquei por 100 por causa da sua escala gigante
            groundCheckRadius * 100f, // Multipliquei por 100 por causa da sua escala
            groundLayer
        );
    }
}