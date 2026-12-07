using UnityEngine;

// security robot
// walks left and right on its platform, turns at edges and walls (raycasts like in the lab)
// when it sees the player it stops, turns to him and shoots
public class PatrolRobot : Enemy
{
    [SerializeField] private float speed = 1.8f;
    [SerializeField] private float fireRate = 1.4f;

    [Header("Sensing")]
    [SerializeField] private Transform groundCheck;   // in front of the feet
    [SerializeField] private Transform wallCheck;     // in front of the body
    [SerializeField] private float groundRayLength = 0.6f;
    [SerializeField] private float wallRayLength = 0.2f;
    [SerializeField] private LayerMask groundLayer;

    // has to match the "State" int in the robot animator
    private enum RobotState { Walk = 0, Alert = 1 }

    private bool facingRight = true;   // the sprite looks right
    private float fireTimer;

    protected override void Awake()
    {
        base.Awake();
        fireTimer = fireRate * 0.5f;
    }

    protected override void Move()
    {
        // saw the player -> stop and shoot
        if (detection != null && detection.PlayerDetected)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            animator.SetInteger("State", (int)RobotState.Alert);

            bool playerOnRight = detection.Player.position.x > transform.position.x;
            if (playerOnRight != facingRight) Flip();

            fireTimer -= Time.fixedDeltaTime;
            if (fireTimer <= 0f)
            {
                fireTimer = fireRate;
                Vector3 muzzle = wallCheck.position;
                Vector2 dir = (Vector2)(detection.Player.position - muzzle);
                Shoot(muzzle, dir);
            }
            return;
        }

        animator.SetInteger("State", (int)RobotState.Walk);

        Vector2 forward = facingRight ? Vector2.right : Vector2.left;
        bool groundAhead = Physics2D.Raycast(groundCheck.position, Vector2.down, groundRayLength, groundLayer);
        bool wallAhead = Physics2D.Raycast(wallCheck.position, forward, wallRayLength, groundLayer);

        // end of the platform or a wall -> turn around
        if (!groundAhead || wallAhead)
        {
            Flip();
            forward = -forward;
        }

        rb.linearVelocity = new Vector2(forward.x * speed, rb.linearVelocity.y);
    }

    private void Flip()
    {
        facingRight = !facingRight;

        // flip the whole object so the check points move to the other side too
        Vector3 scale = transform.localScale;
        scale.x = -scale.x;
        transform.localScale = scale;
    }

    // draw the rays in the scene view
    void OnDrawGizmos()
    {
        if (groundCheck == null || wallCheck == null) return;
        Vector3 forward = transform.localScale.x > 0 ? Vector3.right : Vector3.left;
        Gizmos.color = Color.green;
        Gizmos.DrawLine(groundCheck.position, groundCheck.position + Vector3.down * groundRayLength);
        Gizmos.color = Color.red;
        Gizmos.DrawLine(wallCheck.position, wallCheck.position + forward * wallRayLength);
    }
}
