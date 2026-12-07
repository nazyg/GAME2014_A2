using UnityEngine;

// anti gravity platform that floats up and down (sine wave)
// it sinks a little when the player stands on it
public class FloatingPlatform : MonoBehaviour
{
    [SerializeField] private float floatHeight = 0.3f;
    [SerializeField] private float floatSpeed = 2f;
    [SerializeField] private float sinkAmount = 0.35f;
    [SerializeField] private float sinkSpeed = 2f;

    private Rigidbody2D rb;
    private Vector2 startPosition;
    private float sink;          // 0 = normal, 1 = fully pushed down
    private bool playerOnTop;
    private float timeOffset;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        startPosition = transform.position;
        timeOffset = startPosition.x; // platforms next to each other dont float the same
    }

    void FixedUpdate()
    {
        sink = Mathf.MoveTowards(sink, playerOnTop ? 1f : 0f, sinkSpeed * Time.fixedDeltaTime);

        float y = Mathf.Sin((Time.time + timeOffset) * floatSpeed) * floatHeight - sink * sinkAmount;
        rb.MovePosition(startPosition + Vector2.up * y);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player") && collision.GetContact(0).normal.y < -0.5f)
            playerOnTop = true;
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player")) playerOnTop = false;
    }
}
