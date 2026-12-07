using UnityEngine;

// things the player can collect
// chip = points, health = +1 hp, shield = blocks one hit, triple shot / rapid fire = new weapon for some seconds
public class Pickup : MonoBehaviour
{
    public enum Type { Chip, Health, Shield, TripleShot, RapidFire }

    [SerializeField] private Type type = Type.Chip;
    [SerializeField] private int points = 50;
    [SerializeField] private float shieldTime = 10f;
    [SerializeField] private float bobHeight = 0.12f;
    [SerializeField] private float bobSpeed = 3f;
    [SerializeField] private LayerMask groundLayer;

    private Vector3 startPosition;
    private float bobOffset;

    void Start()
    {
        startPosition = transform.position;
        bobOffset = Random.value * 6f;
    }

    void Update()
    {
        // float up and down
        float y = Mathf.Sin((Time.time + bobOffset) * bobSpeed) * bobHeight;
        transform.position = startPosition + Vector3.up * y;
    }

    // loot dropped by a flying enemy falls to the ground first
    public void DropToGround()
    {
        RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, 15f, groundLayer);
        if (hit.collider != null) transform.position = hit.point + Vector2.up * 0.6f;
        startPosition = transform.position;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth player = other.GetComponent<PlayerHealth>();
        if (player == null) return;

        GameSession.AddScore(points);

        switch (type)
        {
            case Type.Chip:
                GameSession.Chips++;
                SoundManager.PlaySfx(SoundManager.Sound.Chip);
                break;
            case Type.Health:
                player.Heal(1);
                GameSession.PowerUps++;
                SoundManager.PlaySfx(SoundManager.Sound.Heal);
                break;
            case Type.Shield:
                player.GiveShield(shieldTime);
                GameSession.PowerUps++;
                SoundManager.PlaySfx(SoundManager.Sound.PowerUp);
                break;
            case Type.TripleShot:
                player.GetComponent<PlayerShooter>().GiveWeapon(PlayerShooter.Weapon.TripleShot);
                GameSession.PowerUps++;
                SoundManager.PlaySfx(SoundManager.Sound.PowerUp);
                break;
            case Type.RapidFire:
                player.GetComponent<PlayerShooter>().GiveWeapon(PlayerShooter.Weapon.RapidFire);
                GameSession.PowerUps++;
                SoundManager.PlaySfx(SoundManager.Sound.PowerUp);
                break;
        }

        Destroy(gameObject);
    }
}
