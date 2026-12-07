using UnityEngine;

// the player's blaster
// weapon pickups change it for some seconds: triple shot or rapid fire
public class PlayerShooter : MonoBehaviour
{
    public enum Weapon { Blaster, TripleShot, RapidFire }

    [SerializeField] private Bullet bulletPrefab;
    [SerializeField] private Vector2 muzzleOffset = new Vector2(0.55f, 0.02f);
    [SerializeField] private float blasterRate = 0.3f;   // seconds between shots
    [SerializeField] private float rapidRate = 0.1f;
    [SerializeField] private float spreadAngle = 12f;    // for triple shot
    [SerializeField] private float powerUpTime = 12f;

    private Weapon weapon = Weapon.Blaster;
    private float cooldown;
    private float weaponTimer;

    public Weapon CurrentWeapon { get { return weapon; } }
    public float WeaponTimeLeft { get { return weaponTimer; } }

    void Update()
    {
        if (cooldown > 0f) cooldown -= Time.deltaTime;

        // power up runs out -> back to the normal blaster
        if (weapon != Weapon.Blaster)
        {
            weaponTimer -= Time.deltaTime;
            if (weaponTimer <= 0f) weapon = Weapon.Blaster;
        }
    }

    // returns true if a shot was fired (for the shoot animation)
    public bool TryShoot(bool facingRight)
    {
        if (cooldown > 0f) return false;

        Vector2 dir = facingRight ? Vector2.right : Vector2.left;
        Vector3 pos = transform.position + new Vector3(muzzleOffset.x * dir.x, muzzleOffset.y, 0f);

        switch (weapon)
        {
            case Weapon.TripleShot:
                Fire(pos, dir);
                Fire(pos, Quaternion.Euler(0f, 0f, spreadAngle) * dir);
                Fire(pos, Quaternion.Euler(0f, 0f, -spreadAngle) * dir);
                cooldown = blasterRate;
                break;
            case Weapon.RapidFire:
                Fire(pos, dir);
                cooldown = rapidRate;
                break;
            default:
                Fire(pos, dir);
                cooldown = blasterRate;
                break;
        }

        SoundManager.PlaySfx(SoundManager.Sound.Shoot);
        return true;
    }

    private void Fire(Vector3 pos, Vector2 dir)
    {
        Bullet bullet = Instantiate(bulletPrefab, pos, Quaternion.identity);
        bullet.Launch(dir);
    }

    // weapon pickups call this
    public void GiveWeapon(Weapon newWeapon)
    {
        weapon = newWeapon;
        weaponTimer = powerUpTime;
    }
}
