using UnityEngine;

// health and lives of the player
// every hit takes health, when health is 0 we lose a life and go back to the checkpoint
// no lives left = game over
// the shield power up blocks one hit
public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private int startLives = 3;
    [SerializeField] private float invincibleTime = 1.2f;
    [SerializeField] private Vector2 knockback = new Vector2(6f, 8f);
    [SerializeField] private GameObject shieldVisual;
    [SerializeField] private GameObject explosionPrefab;

    private int health;
    private int lives;
    private float invincibleTimer;
    private float shieldTimer;
    private bool dead;
    private PlayerController controller;
    private SpriteRenderer spriteRenderer;

    public int Health { get { return health; } }
    public int MaxHealth { get { return maxHealth; } }
    public int Lives { get { return lives; } }
    public bool HasShield { get { return shieldTimer > 0f; } }
    public float ShieldTimeLeft { get { return shieldTimer; } }

    void Awake()
    {
        health = maxHealth;
        lives = startLives;
        controller = GetComponent<PlayerController>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (shieldVisual != null) shieldVisual.SetActive(false);
    }

    void Update()
    {
        if (invincibleTimer > 0f)
        {
            invincibleTimer -= Time.deltaTime;

            // blink while invincible
            bool hidden = Mathf.FloorToInt(invincibleTimer * 12f) % 2 == 0;
            spriteRenderer.color = hidden ? new Color(1f, 0.5f, 0.5f, 0.4f) : Color.white;

            if (invincibleTimer <= 0f) spriteRenderer.color = Color.white;
        }

        if (shieldTimer > 0f)
        {
            shieldTimer -= Time.deltaTime;
            if (shieldTimer <= 0f && shieldVisual != null) shieldVisual.SetActive(false);
        }
    }

    public void TakeDamage(int amount, Vector3 hitFrom)
    {
        // just got hit, cant get hit again yet
        if (dead || invincibleTimer > 0f) return;
        if (LevelManager.Instance != null && LevelManager.Instance.Finished) return;

        // push away from what hit us
        float dir = transform.position.x < hitFrom.x ? -1f : 1f;
        controller.Knockback(new Vector2(dir * knockback.x, knockback.y));

        // shield takes the hit instead
        if (HasShield)
        {
            shieldTimer = 0f;
            shieldVisual.SetActive(false);
            invincibleTimer = 0.5f;
            SoundManager.PlaySfx(SoundManager.Sound.EnemyHit);
            return;
        }

        health -= amount;
        GameSession.DamageTaken += amount;
        invincibleTimer = invincibleTime;
        SoundManager.PlaySfx(SoundManager.Sound.PlayerHit);
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.25f, 0.3f);

        if (health <= 0) LoseLife();
    }

    // dead plane calls this when we fall into space
    public void FellOff()
    {
        if (dead) return;
        SoundManager.PlaySfx(SoundManager.Sound.PlayerHit);
        LoseLife();
    }

    private void LoseLife()
    {
        lives--;
        GameSession.LivesLost++;
        if (explosionPrefab != null) Instantiate(explosionPrefab, transform.position, Quaternion.identity);

        if (lives <= 0)
        {
            // game over
            lives = 0;
            health = 0;
            dead = true;
            spriteRenderer.enabled = false;
            GetComponent<Rigidbody2D>().simulated = false;
            if (LevelManager.Instance != null) LevelManager.Instance.PlayerDied();
            return;
        }

        // back to the checkpoint with full health
        health = maxHealth;
        invincibleTimer = invincibleTime;
        controller.Respawn();
    }

    public void Heal(int amount)
    {
        health = Mathf.Min(health + amount, maxHealth);
    }

    public void GiveShield(float time)
    {
        shieldTimer = time;
        if (shieldVisual != null) shieldVisual.SetActive(true);
    }
}
