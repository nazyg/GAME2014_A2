using UnityEngine;
using UnityEngine.InputSystem;

// moves the astronaut with the joystick, jumps and shoots with the buttons
// and picks the right animation (idle, run, jump, fall, shoot)
// keyboard also works so we can test on the pc: A/D or arrows, space = jump, J or X = shoot
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float jumpForce = 13f;

    [Header("Controls")]
    [SerializeField] private Joystick joystick;
    [SerializeField] private TouchButton jumpButton;
    [SerializeField] private TouchButton fireButton;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.2f;
    [SerializeField] private LayerMask groundLayer;

    // has to match the numbers in the "State" parameter in the animator
    private enum PlayerState { Idle = 0, Run = 1, Jump = 2, Fall = 3, Shoot = 4 }

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private PlayerShooter shooter;
    private bool isGrounded;
    private Vector3 respawnPoint;
    private float controlLockTimer;   // after getting hit we cant move for a moment
    private float shootPoseTimer;     // keeps the shoot animation for a moment

    public bool FacingRight { get { return !spriteRenderer.flipX; } }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        shooter = GetComponent<PlayerShooter>();

        // first respawn point is where the player starts
        respawnPoint = transform.position;
    }

    void Update()
    {
        // small circle under the feet to see if we are on the ground
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

        // level is over, stop moving
        if (LevelManager.Instance != null && LevelManager.Instance.Finished)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            UpdateAnimation(0f);
            return;
        }

        if (shootPoseTimer > 0f) shootPoseTimer -= Time.deltaTime;

        // got knocked back, wait before the controls work again
        if (controlLockTimer > 0f)
        {
            controlLockTimer -= Time.deltaTime;
            UpdateAnimation(0f);
            return;
        }

        Keyboard kb = Keyboard.current;

        // left / right from the joystick
        float x = joystick != null ? joystick.Horizontal : 0f;
        if (kb != null && x == 0f)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x = -1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x = 1f;
        }
        rb.linearVelocity = new Vector2(x * moveSpeed, rb.linearVelocity.y);

        // turn to the way we are moving
        if (x > 0.01f) spriteRenderer.flipX = false;
        else if (x < -0.01f) spriteRenderer.flipX = true;

        // jump only if we are on the ground
        bool jumpPressed = jumpButton != null && jumpButton.WasPressed();
        if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame))
            jumpPressed = true;

        if (jumpPressed && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            SoundManager.PlaySfx(SoundManager.Sound.Jump);
        }

        // hold the fire button to keep shooting
        bool fireHeld = fireButton != null && fireButton.IsHeld;
        if (kb != null && (kb.jKey.isPressed || kb.xKey.isPressed)) fireHeld = true;

        if (fireHeld && shooter.TryShoot(FacingRight))
        {
            shootPoseTimer = 0.2f;
        }

        UpdateAnimation(x);
    }

    private void UpdateAnimation(float x)
    {
        PlayerState state;

        if (!isGrounded)
        {
            // going up = jump, going down = fall
            state = rb.linearVelocity.y > 0.1f ? PlayerState.Jump : PlayerState.Fall;
        }
        else if (shootPoseTimer > 0f && Mathf.Abs(x) < 0.1f)
        {
            state = PlayerState.Shoot;
        }
        else if (Mathf.Abs(x) > 0.1f)
        {
            state = PlayerState.Run;
        }
        else
        {
            state = PlayerState.Idle;
        }

        animator.SetInteger("State", (int)state);
    }

    // bounce pad calls this
    public void Bounce(float force)
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, force);
    }

    // checkpoint calls this
    public void SetCheckpoint(Vector3 point)
    {
        respawnPoint = point;
    }

    // player health calls this when an enemy hits us
    public void Knockback(Vector2 force)
    {
        rb.linearVelocity = force;
        controlLockTimer = 0.3f;
    }

    // back to the last checkpoint
    public void Respawn()
    {
        transform.SetParent(null); // in case we were standing on a moving platform
        transform.position = respawnPoint;
        rb.linearVelocity = Vector2.zero;
        controlLockTimer = 0f;
        if (CameraFollow.Instance != null) CameraFollow.Instance.SnapToTarget();
    }

    // so i can see the ground check circle in the scene view
    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
