using UnityEngine;

// base class for every enemy (robot, drone, turret)
// has health, gets hurt by the player's lasers, explodes and drops loot when it dies
// touching it hurts the player
public abstract class Enemy : MonoBehaviour
{
    [SerializeField] protected int maxHealth = 2;
    [SerializeField] protected int damage = 1;
    [SerializeField] protected int scoreValue = 100;
    [SerializeField] protected GameObject explosionPrefab;
    [SerializeField] protected Bullet bulletPrefab;   // only for enemies that shoot

    protected Rigidbody2D rb;
    protected SpriteRenderer spriteRenderer;
    protected Animator animator;
    protected PlayerDetection detection;   // optional, only enemies that need to see the player have it

    private int health;
    private float flashTimer;
    private bool dead;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        detection = GetComponent<PlayerDetection>();
        health = maxHealth;
    }

    protected virtual void Start()
    {
        // count the enemies for the "kill them all" achievement
        GameSession.TotalEnemies++;
    }

    protected virtual void Update()
    {
        // white flash after a hit
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            spriteRenderer.color = flashTimer > 0f ? new Color(1f, 0.45f, 0.45f) : Color.white;
        }
    }

    protected virtual void FixedUpdate()
    {
        Move();
    }

    // every enemy moves in its own way
    protected abstract void Move();

    public void TakeDamage(int amount)
    {
        if (dead) return;
        health -= amount;
        flashTimer = 0.1f;
        SoundManager.PlaySfx(SoundManager.Sound.EnemyHit);

        if (health <= 0) Die();
    }

    protected virtual void Die()
    {
        dead = true;
        GameSession.Kills++;
        GameSession.AddScore(scoreValue);

        if (explosionPrefab != null) Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        SoundManager.PlaySfx(SoundManager.Sound.Explosion);
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.12f, 0.15f);

        // random loot
        LootDropper loot = GetComponent<LootDropper>();
        if (loot != null) loot.Drop();

        Destroy(gameObject);
    }

    // shoots a bullet from a point towards a direction
    protected void Shoot(Vector3 from, Vector2 direction)
    {
        if (bulletPrefab == null) return;
        Bullet bullet = Instantiate(bulletPrefab, from, Quaternion.identity);
        bullet.Launch(direction);

        // only play the sound if we are on the screen
        if (spriteRenderer.isVisible) SoundManager.PlaySfx(SoundManager.Sound.EnemyShoot);
    }

    // touching the enemy hurts the player (stay so it works again after the invincible time)
    protected virtual void OnCollisionStay2D(Collision2D collision)
    {
        PlayerHealth player = collision.gameObject.GetComponent<PlayerHealth>();
        if (player != null) player.TakeDamage(damage, transform.position);
    }

    protected virtual void OnTriggerStay2D(Collider2D other)
    {
        PlayerHealth player = other.GetComponent<PlayerHealth>();
        if (player != null) player.TakeDamage(damage, transform.position);
    }
}
