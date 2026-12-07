using System.Collections;
using UnityEngine;

// old damaged platform
// when the player lands on it, it shakes, then falls down and comes back after a few seconds
public class CollapsingPlatform : MonoBehaviour
{
    [SerializeField] private Transform visual;          // only the sprite shakes, not the collider
    [SerializeField] private float shakeTime = 0.7f;
    [SerializeField] private float shakeAmount = 0.06f;
    [SerializeField] private float fallTime = 1f;
    [SerializeField] private float respawnTime = 3f;

    private Collider2D col;
    private SpriteRenderer spriteRenderer;
    private Vector3 startPosition;
    private bool collapsing;

    void Start()
    {
        col = GetComponent<Collider2D>();
        spriteRenderer = visual.GetComponent<SpriteRenderer>();
        startPosition = transform.position;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collapsing) return;
        if (collision.gameObject.CompareTag("Player") && collision.GetContact(0).normal.y < -0.5f)
        {
            StartCoroutine(Collapse());
        }
    }

    private IEnumerator Collapse()
    {
        collapsing = true;

        // shake
        float t = 0f;
        while (t < shakeTime)
        {
            t += Time.deltaTime;
            visual.localPosition = (Vector3)(Random.insideUnitCircle * shakeAmount);
            yield return null;
        }
        visual.localPosition = Vector3.zero;
        SoundManager.PlaySfx(SoundManager.Sound.Crumble);

        // fall and fade out
        col.enabled = false;
        t = 0f;
        float fallSpeed = 0f;
        while (t < fallTime)
        {
            t += Time.deltaTime;
            fallSpeed += 20f * Time.deltaTime;
            transform.position += Vector3.down * fallSpeed * Time.deltaTime;
            spriteRenderer.color = new Color(1f, 1f, 1f, 1f - t / fallTime);
            yield return null;
        }
        spriteRenderer.enabled = false;

        // come back
        yield return new WaitForSeconds(respawnTime);
        transform.position = startPosition;
        spriteRenderer.enabled = true;
        spriteRenderer.color = Color.white;
        col.enabled = true;
        collapsing = false;
    }
}
