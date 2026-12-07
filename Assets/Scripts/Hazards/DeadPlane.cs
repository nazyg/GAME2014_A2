using UnityEngine;

// big invisible trigger under the level (open space)
// player falls in -> loses a life and goes back to the checkpoint
// anything else that falls in gets destroyed
public class DeadPlane : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth player = other.GetComponent<PlayerHealth>();
        if (player != null)
        {
            player.FellOff();
            return;
        }

        if (other.GetComponentInParent<Enemy>() != null)
        {
            Destroy(other.GetComponentInParent<Enemy>().gameObject);
        }
    }
}
