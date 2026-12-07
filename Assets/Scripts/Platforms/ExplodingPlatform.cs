using System.Collections;
using UnityEngine;

// unstable reactor platform
// when the player steps on it the light blinks faster and faster, then it explodes
// the explosion hurts the player if he is still close, then the platform comes back later
public class ExplodingPlatform : MonoBehaviour
{
    [SerializeField] private float fuseTime = 1.2f;
    [SerializeField] private float respawnTime = 4f;
    [SerializeField] private float blastRadius = 1.6f;
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite warningSprite;
    [SerializeField] private GameObject explosionPrefab;

    private Collider2D col;
    private SpriteRenderer spriteRenderer;
    private bool armed;

    void Start()
    {
        col = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (armed) return;
        if (collision.gameObject.CompareTag("Player") && collision.GetContact(0).normal.y < -0.5f)
        {
            StartCoroutine(Explode());
        }
    }

    private IEnumerator Explode()
    {
        armed = true;

        // blink, faster near the end
        float t = 0f;
        float blinkTimer = 0f;
        bool warning = false;
        while (t < fuseTime)
        {
            t += Time.deltaTime;
            blinkTimer -= Time.deltaTime;
            if (blinkTimer <= 0f)
            {
                warning = !warning;
                spriteRenderer.sprite = warning ? warningSprite : normalSprite;
                blinkTimer = Mathf.Lerp(0.25f, 0.04f, t / fuseTime);
            }
            yield return null;
        }

        // boom
        Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        SoundManager.PlaySfx(SoundManager.Sound.Explosion);
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.3f, 0.3f);

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, blastRadius);
        foreach (Collider2D hit in hits)
        {
            PlayerHealth player = hit.GetComponent<PlayerHealth>();
            if (player != null) player.TakeDamage(1, transform.position);
        }

        col.enabled = false;
        spriteRenderer.enabled = false;

        // come back
        yield return new WaitForSeconds(respawnTime);
        spriteRenderer.sprite = normalSprite;
        spriteRenderer.enabled = true;
        col.enabled = true;
        armed = false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, blastRadius);
    }
}
