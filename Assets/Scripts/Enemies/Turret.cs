using UnityEngine;

// wall turret, does not move
// when the player is in range and in line of sight it turns the barrel to him and shoots
public class Turret : Enemy
{
    [SerializeField] private Transform barrel;
    [SerializeField] private float fireRate = 1.6f;
    [SerializeField] private float turnSpeed = 180f;   // degrees per second

    private float fireTimer;

    protected override void Awake()
    {
        base.Awake();
        fireTimer = fireRate;
    }

    protected override void Move()
    {
        bool alert = detection != null && detection.PlayerDetected;
        animator.SetInteger("State", alert ? 1 : 0);
        if (!alert) return;

        // turn the barrel slowly towards the player
        Vector2 toPlayer = detection.Player.position - barrel.position;
        float angle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
        Quaternion targetRotation = Quaternion.Euler(0f, 0f, angle);
        barrel.rotation = Quaternion.RotateTowards(barrel.rotation, targetRotation, turnSpeed * Time.fixedDeltaTime);

        fireTimer -= Time.fixedDeltaTime;
        if (fireTimer <= 0f)
        {
            fireTimer = fireRate;
            // shoot from the end of the barrel
            Vector3 muzzle = barrel.position + barrel.right * 0.5f;
            Shoot(muzzle, barrel.right);
        }
    }
}
