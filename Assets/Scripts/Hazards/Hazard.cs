using UnityEngine;

// anything that hurts the player when he touches it (spikes, laser beam, electric floor)
// needs a trigger collider
public class Hazard : MonoBehaviour
{
    [SerializeField] private int damage = 1;

    void OnTriggerStay2D(Collider2D other)
    {
        PlayerHealth player = other.GetComponent<PlayerHealth>();
        if (player != null) player.TakeDamage(damage, transform.position);
    }
}
