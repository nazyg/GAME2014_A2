using UnityEngine;

// jump pad, throws the player up high when he lands on it
public class BouncePlatform : MonoBehaviour
{
    [SerializeField] private float bounceForce = 20f;
    [SerializeField] private Sprite idleSprite;
    [SerializeField] private Sprite bounceSprite;   // spring open
    [SerializeField] private SpriteRenderer spriteRenderer;

    private float bounceTimer;

    void Update()
    {
        // show the open spring for a moment
        if (bounceTimer > 0f)
        {
            bounceTimer -= Time.deltaTime;
            if (bounceTimer <= 0f) spriteRenderer.sprite = idleSprite;
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Player")) return;
        if (collision.GetContact(0).normal.y > -0.5f) return;   // only from the top

        PlayerController player = collision.gameObject.GetComponent<PlayerController>();
        player.Bounce(bounceForce);

        spriteRenderer.sprite = bounceSprite;
        bounceTimer = 0.25f;
        SoundManager.PlaySfx(SoundManager.Sound.Bounce);
    }
}
