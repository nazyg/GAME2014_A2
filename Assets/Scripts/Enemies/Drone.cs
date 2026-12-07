using UnityEngine;

// flying security drone
// patrols left and right between two limits
// when it sees the player it flies over him (steering with MoveTowards) and drops shots,
// but it never leaves its patrol area
public class Drone : Enemy
{
    [SerializeField] private float patrolDistance = 4f;   // how far left/right from the start
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float chaseSpeed = 3f;
    [SerializeField] private float hoverHeight = 3f;      // stays this high over the player
    [SerializeField] private float fireRate = 1.8f;

    private Vector2 startPosition;
    private float leftLimit;
    private float rightLimit;
    private bool movingRight = true;
    private float fireTimer;
    private float bobTime;

    protected override void Awake()
    {
        base.Awake();
        startPosition = transform.position;
        leftLimit = startPosition.x - patrolDistance;
        rightLimit = startPosition.x + patrolDistance;
        fireTimer = fireRate;
        bobTime = Random.value * 5f;
    }

    protected override void Move()
    {
        Vector2 target;
        float speed;
        bool alert = detection != null && detection.PlayerDetected;

        if (alert)
        {
            // fly over the player but stay inside the limits
            target = (Vector2)detection.Player.position + Vector2.up * hoverHeight;
            target.x = Mathf.Clamp(target.x, leftLimit, rightLimit);
            target.y = Mathf.Max(target.y, startPosition.y - 1.5f);
            speed = chaseSpeed;

            fireTimer -= Time.fixedDeltaTime;
            if (fireTimer <= 0f)
            {
                fireTimer = fireRate;
                Vector3 from = transform.position + Vector3.down * 0.4f;
                Shoot(from, detection.Player.position - from);
            }
        }
        else
        {
            // normal patrol at the start height, turn at the limits
            if (movingRight && rb.position.x >= rightLimit) movingRight = false;
            else if (!movingRight && rb.position.x <= leftLimit) movingRight = true;

            bobTime += Time.fixedDeltaTime;
            float bob = Mathf.Sin(bobTime * 3f) * 0.3f;
            target = new Vector2(movingRight ? rightLimit : leftLimit, startPosition.y + bob);
            speed = patrolSpeed;
        }

        animator.SetInteger("State", alert ? 1 : 0);

        Vector2 newPosition = Vector2.MoveTowards(rb.position, target, speed * Time.fixedDeltaTime);

        // face the way it is flying (sprite looks right)
        float dx = newPosition.x - rb.position.x;
        if (dx > 0.001f) spriteRenderer.flipX = false;
        else if (dx < -0.001f) spriteRenderer.flipX = true;

        rb.MovePosition(newPosition);
    }

    // show the patrol limits in the scene view
    void OnDrawGizmosSelected()
    {
        Vector2 start = Application.isPlaying ? startPosition : (Vector2)transform.position;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(new Vector3(start.x - patrolDistance, start.y), new Vector3(start.x + patrolDistance, start.y));
    }
}
