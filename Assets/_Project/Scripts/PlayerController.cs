using UnityEngine;
using UnityEngine.InputSystem;

public enum ControlScheme { Player1, Player2 }

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Управление")]
    public ControlScheme scheme = ControlScheme.Player1;

    [Header("Движение")]
    [SerializeField] float moveSpeed = 8f;
    [SerializeField] float acceleration = 90f;
    [SerializeField] float deceleration = 110f;

    [Header("Прыжок")]
    [SerializeField] float jumpVelocity = 15f;
    [SerializeField] float baseGravity = 4f;
    [SerializeField] float fallGravityMultiplier = 1.6f;
    [SerializeField] float jumpCutGravityMultiplier = 3f;
    [SerializeField] float maxFallSpeed = 25f;
    [SerializeField] float coyoteTime = 0.1f;
    [SerializeField] float jumpBufferTime = 0.1f;

    [Header("Рывок")]
    [Tooltip("Открыт ли рывок. Открывается предметом-способностью.")]
    public bool dashUnlocked = false;
    [SerializeField] float dashSpeed = 24f;
    [SerializeField] float dashDuration = 0.2f;
    [SerializeField] float dashCooldown = 0.4f;
    [SerializeField] float dashBufferTime = 0.1f;
    [SerializeField] Color dashColor = new Color(0.4f, 0.9f, 1f);

    [Header("Земля")]
    [SerializeField] LayerMask groundLayer;

    Rigidbody2D rb;
    BoxCollider2D col;
    SpriteRenderer sr;
    Color baseColor = Color.white;

    InputAction moveAction;
    InputAction jumpAction;
    InputAction dashAction;
    InputAction attackAction;

    float moveInput;
    float coyoteCounter;
    float jumpBufferCounter;
    bool isGrounded;

    int facing = 1;
    bool isDashing;
    float dashTimer;
    float dashCooldownCounter;
    float dashBufferCounter;
    int dashDir = 1;
    bool airDashAvailable = true;
    float stunTimer;

    public int Facing => facing;
    public bool IsGrounded => isGrounded;
    public bool IsDashing => isDashing;
    public bool IsStunned => stunTimer > 0f;

    public event System.Action AttackPressed;

    public void UnlockDash()
    {
        dashUnlocked = true;
        GameProgress.DashUnlocked = true;
    }

    void Reset()
    {
        groundLayer = LayerMask.GetMask("Ground");
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<BoxCollider2D>();
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) baseColor = sr.color;
        if (groundLayer.value == 0) groundLayer = LayerMask.GetMask("Ground");

        // Без трения: персонаж не «залипает» на стенах при прыжке с упором в блок.
        // Разгоном и торможением на земле управляет сам скрипт.
        col.sharedMaterial = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };

        // Способности общие и сохраняются между сценами
        if (GameProgress.DashUnlocked) dashUnlocked = true;

        BuildInput();
    }

    void Start()
    {
        // Игроки не мешают друг другу физически
        foreach (var other in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
        {
            if (other != this) Physics2D.IgnoreCollision(col, other.col, true);
        }
    }

    void BuildInput()
    {
        moveAction = new InputAction("Move", InputActionType.Value, expectedControlType: "Axis");
        jumpAction = new InputAction("Jump", InputActionType.Button);
        dashAction = new InputAction("Dash", InputActionType.Button);
        attackAction = new InputAction("Attack", InputActionType.Button);

        if (scheme == ControlScheme.Player1)
        {
            moveAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/a")
                .With("Positive", "<Keyboard>/d");
            moveAction.AddBinding("<Gamepad>/leftStick/x");
            jumpAction.AddBinding("<Keyboard>/space");
            jumpAction.AddBinding("<Gamepad>/buttonSouth");
            dashAction.AddBinding("<Keyboard>/leftShift");
            dashAction.AddBinding("<Gamepad>/buttonEast");
            attackAction.AddBinding("<Keyboard>/j");
            attackAction.AddBinding("<Gamepad>/buttonWest");
        }
        else
        {
            moveAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/leftArrow")
                .With("Positive", "<Keyboard>/rightArrow");
            jumpAction.AddBinding("<Keyboard>/upArrow");
            dashAction.AddBinding("<Keyboard>/rightShift");
            attackAction.AddBinding("<Keyboard>/rightCtrl");
            attackAction.AddBinding("<Keyboard>/slash");
        }

        jumpAction.performed += _ => jumpBufferCounter = jumpBufferTime;
        dashAction.performed += _ => dashBufferCounter = dashBufferTime;
        attackAction.performed += _ => AttackPressed?.Invoke();
    }

    void OnEnable()
    {
        moveAction.Enable();
        jumpAction.Enable();
        dashAction.Enable();
        attackAction.Enable();
    }

    void OnDisable()
    {
        moveAction.Disable();
        jumpAction.Disable();
        dashAction.Disable();
        attackAction.Disable();
    }

    void Update()
    {
        moveInput = moveAction.ReadValue<float>();
        if (Mathf.Abs(moveInput) > 0.01f) facing = moveInput > 0f ? 1 : -1;
    }

    void FixedUpdate()
    {
        CheckGround();
        UpdateTimers();

        if (stunTimer > 0f)
        {
            ApplyGravity();
            return;
        }

        TryStartDash();

        if (isDashing)
        {
            DoDash();
            return;
        }

        Move();
        Jump();
        ApplyGravity();
    }

    // Отбрасывание при получении урона
    public void ApplyKnockback(Vector2 velocity, float stunTime)
    {
        if (isDashing) EndDash(false);
        stunTimer = stunTime;
        rb.linearVelocity = velocity;
    }

    // Сброс состояния при возрождении
    public void ResetState()
    {
        isDashing = false;
        stunTimer = 0f;
        dashBufferCounter = 0f;
        jumpBufferCounter = 0f;
        coyoteCounter = 0f;
        dashCooldownCounter = 0f;
        airDashAvailable = true;
        if (sr != null) sr.color = baseColor;
        rb.linearVelocity = Vector2.zero;
    }

    // Стоит ли персонаж на земле обеими «ногами» (не на самом краю)
    public bool IsStandingSecurely()
    {
        if (!isGrounded) return false;
        Bounds b = col.bounds;
        float inset = 0.05f;
        Vector2 left = new Vector2(b.min.x + inset, b.min.y + 0.1f);
        Vector2 right = new Vector2(b.max.x - inset, b.min.y + 0.1f);
        RaycastHit2D hitLeft = Physics2D.Raycast(left, Vector2.down, 0.3f, groundLayer);
        RaycastHit2D hitRight = Physics2D.Raycast(right, Vector2.down, 0.3f, groundLayer);
        return hitLeft.collider != null && hitRight.collider != null;
    }

    void CheckGround()
    {
        Bounds b = col.bounds;
        Vector2 center = new Vector2(b.center.x, b.min.y - 0.05f);
        Vector2 size = new Vector2(b.size.x * 0.9f, 0.1f);
        isGrounded = Physics2D.OverlapBox(center, size, 0f, groundLayer) != null;
        if (isGrounded && !isDashing) airDashAvailable = true;
    }

    void UpdateTimers()
    {
        float dt = Time.fixedDeltaTime;
        coyoteCounter = isGrounded ? coyoteTime : coyoteCounter - dt;
        jumpBufferCounter -= dt;
        dashBufferCounter -= dt;
        dashCooldownCounter -= dt;
        stunTimer -= dt;
    }

    void TryStartDash()
    {
        if (isDashing || !dashUnlocked) return;
        if (dashBufferCounter <= 0f || dashCooldownCounter > 0f) return;
        if (!isGrounded && !airDashAvailable) return;

        if (!isGrounded) airDashAvailable = false;
        isDashing = true;
        dashTimer = dashDuration;
        dashBufferCounter = 0f;
        dashDir = Mathf.Abs(moveInput) > 0.01f ? (moveInput > 0f ? 1 : -1) : facing;
        facing = dashDir;
        if (sr != null) sr.color = dashColor;
    }

    void DoDash()
    {
        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(dashDir * dashSpeed, 0f);
        dashTimer -= Time.fixedDeltaTime;
        if (dashTimer <= 0f) EndDash(true);
    }

    void EndDash(bool keepMomentum)
    {
        isDashing = false;
        dashCooldownCounter = dashCooldown;
        if (keepMomentum) rb.linearVelocity = new Vector2(dashDir * moveSpeed, 0f);
        if (sr != null) sr.color = baseColor;
    }

    void Move()
    {
        float target = moveInput * moveSpeed;
        float rate = Mathf.Abs(target) > 0.01f ? acceleration : deceleration;
        Vector2 v = rb.linearVelocity;
        v.x = Mathf.MoveTowards(v.x, target, rate * Time.fixedDeltaTime);
        rb.linearVelocity = v;
    }

    void Jump()
    {
        if (jumpBufferCounter > 0f && coyoteCounter > 0f)
        {
            Vector2 v = rb.linearVelocity;
            v.y = jumpVelocity;
            rb.linearVelocity = v;
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
        }
    }

    void ApplyGravity()
    {
        float vy = rb.linearVelocity.y;
        bool jumpHeld = jumpAction.IsPressed();

        if (vy < 0f)
            rb.gravityScale = baseGravity * fallGravityMultiplier;
        else if (vy > 0f && !jumpHeld)
            rb.gravityScale = baseGravity * jumpCutGravityMultiplier;
        else
            rb.gravityScale = baseGravity;

        if (vy < -maxFallSpeed)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -maxFallSpeed);
    }

    void OnDrawGizmosSelected()
    {
        var c = GetComponent<BoxCollider2D>();
        if (c == null) return;
        Bounds b = c.bounds;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(new Vector3(b.center.x, b.min.y - 0.05f, 0), new Vector3(b.size.x * 0.9f, 0.1f, 0));
    }
}
