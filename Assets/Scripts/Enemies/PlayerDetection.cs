using UnityEngine;

// lets an enemy "see" the player (same idea as the lab)
// 1. detection radius: is the player close enough
// 2. line of sight: draw a line to the player, if a wall/platform is in the way we cant see him
public class PlayerDetection : MonoBehaviour
{
    [SerializeField] private float detectionRange = 7f;
    [SerializeField] private LayerMask obstacleLayer;   // ground blocks the view

    private Transform player;

    public bool PlayerDetected { get; private set; }
    public Transform Player { get { return player; } }

    void Start()
    {
        GameObject go = GameObject.FindWithTag("Player");
        if (go != null) player = go.transform;
    }

    void Update()
    {
        PlayerDetected = false;
        if (player == null || !player.gameObject.activeInHierarchy) return;

        // detection radius
        float distance = Vector2.Distance(transform.position, player.position);
        if (distance > detectionRange) return;

        // line of sight
        RaycastHit2D hit = Physics2D.Linecast(transform.position, player.position, obstacleLayer);
        PlayerDetected = hit.collider == null;
    }

    // yellow circle = range, green line = can see the player, red = blocked
    void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        if (player != null)
        {
            Gizmos.color = PlayerDetected ? Color.green : Color.red;
            Gizmos.DrawLine(transform.position, player.position);
        }
    }
}
