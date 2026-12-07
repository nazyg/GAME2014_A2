using UnityEngine;

// one script for all the moving platforms (from the lab), pick the type in the inspector
// horizontal / vertical / diagonal go back and forth, custom follows waypoints
public class MovingPlatform : MonoBehaviour
{
    public enum MovementType { Horizontal, Vertical, Diagonal, Custom }

    [SerializeField] private MovementType movementType = MovementType.Horizontal;
    [SerializeField] private float distance = 3f;
    [SerializeField] private float speed = 2f;
    [SerializeField] private Vector2[] customPoints;   // offsets from the start position

    private Rigidbody2D rb;
    private Vector2 startPosition;
    private int pointIndex;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        startPosition = transform.position;
    }

    void FixedUpdate()
    {
        Vector2 newPosition;

        if (movementType == MovementType.Custom)
        {
            newPosition = FollowPoints();
        }
        else
        {
            // PingPong goes 0 -> distance -> 0 -> ...
            float t = Mathf.PingPong(Time.time * speed, distance);
            newPosition = startPosition + GetDirection() * t;
        }

        rb.MovePosition(newPosition);
    }

    private Vector2 GetDirection()
    {
        switch (movementType)
        {
            case MovementType.Vertical: return Vector2.up;
            case MovementType.Diagonal: return new Vector2(1f, 1f).normalized;
            default: return Vector2.right;
        }
    }

    private Vector2 FollowPoints()
    {
        if (customPoints == null || customPoints.Length == 0) return rb.position;

        Vector2 target = startPosition + customPoints[pointIndex];
        Vector2 newPosition = Vector2.MoveTowards(rb.position, target, speed * Time.fixedDeltaTime);

        // reached the point -> go to the next one (loops back to the first)
        if (Vector2.Distance(newPosition, target) < 0.01f)
        {
            pointIndex = (pointIndex + 1) % customPoints.Length;
        }
        return newPosition;
    }

    // draw the path in the scene view
    void OnDrawGizmos()
    {
        Vector2 start = Application.isPlaying ? startPosition : (Vector2)transform.position;
        Gizmos.color = Color.magenta;
        if (movementType == MovementType.Custom)
        {
            if (customPoints == null) return;
            for (int i = 0; i < customPoints.Length; i++)
            {
                Vector2 a = start + customPoints[i];
                Vector2 b = start + customPoints[(i + 1) % customPoints.Length];
                Gizmos.DrawLine(a, b);
            }
        }
        else
        {
            Gizmos.DrawLine(start, start + GetDirection() * distance);
        }
    }
}
