using UnityEngine;

// camera follows the player smoothly and stays inside the level limits
// also has a small screen shake for hits and explosions
public class CameraFollow : MonoBehaviour
{
    public static CameraFollow Instance { get; private set; }

    [SerializeField] private Transform target;
    [SerializeField] private float smoothSpeed = 6f;
    [SerializeField] private Vector2 offset = new Vector2(2f, 1.5f);

    [Header("Level Limits (camera center)")]
    [SerializeField] private float minX = 0f;
    [SerializeField] private float maxX = 100f;
    [SerializeField] private float minY = 3f;
    [SerializeField] private float maxY = 12f;

    private Vector3 followPosition;
    private float shakeTimer;
    private float shakeAmount;

    void Awake()
    {
        Instance = this;
        followPosition = transform.position;
    }

    void LateUpdate()
    {
        if (target != null)
        {
            Vector3 desired = new Vector3(target.position.x + offset.x, target.position.y + offset.y, transform.position.z);
            desired.x = Mathf.Clamp(desired.x, minX, maxX);
            desired.y = Mathf.Clamp(desired.y, minY, maxY);
            followPosition = Vector3.Lerp(followPosition, desired, smoothSpeed * Time.deltaTime);
        }

        // shake = small random offset for a short time
        Vector3 shake = Vector3.zero;
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;
            shake = (Vector3)(Random.insideUnitCircle * shakeAmount);
        }

        transform.position = new Vector3(followPosition.x + shake.x, followPosition.y + shake.y, transform.position.z);
    }

    public void Shake(float amount = 0.2f, float time = 0.25f)
    {
        shakeAmount = amount;
        shakeTimer = time;
    }

    // jump straight to the target (after respawn)
    public void SnapToTarget()
    {
        if (target == null) return;
        followPosition = new Vector3(
            Mathf.Clamp(target.position.x + offset.x, minX, maxX),
            Mathf.Clamp(target.position.y + offset.y, minY, maxY),
            transform.position.z);
    }
}
