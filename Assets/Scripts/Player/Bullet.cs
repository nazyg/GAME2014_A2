using UnityEngine;

// used for the player's lasers and the enemy bullets
// fromPlayer = true hurts enemies and crates, false hurts the player
// walls and platforms (ground layer) stop the bullet
public class Bullet : MonoBehaviour
{
    [SerializeField] private bool fromPlayer = true;
    [SerializeField] private float speed = 14f;
    [SerializeField] private int damage = 1;
    [SerializeField] private float lifetime = 1.5f;
    [SerializeField] private LayerMask groundLayer;

    public void Launch(Vector2 direction)
    {
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        rb.linearVelocity = direction.normalized * speed;

        // turn the sprite to the way it flies
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        Destroy(gameObject, lifetime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (fromPlayer)
        {
            Enemy enemy = other.GetComponentInParent<Enemy>();
            if (enemy != null)
            {
                enemy.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }

            Crate crate = other.GetComponent<Crate>();
            if (crate != null)
            {
                crate.Break();
                Destroy(gameObject);
                return;
            }
        }
        else
        {
            PlayerHealth player = other.GetComponent<PlayerHealth>();
            if (player != null)
            {
                player.TakeDamage(damage, transform.position);
                Destroy(gameObject);
                return;
            }
        }

        // pickups, checkpoints and other triggers dont stop bullets
        if (other.isTrigger) return;

        // hit a wall or a platform
        if ((groundLayer.value & (1 << other.gameObject.layer)) != 0)
        {
            Destroy(gameObject);
        }
    }
}
