using UnityEngine;

// put on platforms that move so the player rides with them
// the player becomes a child of the platform while he stands on top of it
public class CarryPlayer : MonoBehaviour
{
    void OnCollisionEnter2D(Collision2D collision)
    {
        // normal.y < -0.5 means the player is on top of us
        if (collision.gameObject.CompareTag("Player") && collision.GetContact(0).normal.y < -0.5f)
        {
            collision.transform.SetParent(transform);
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player") && collision.transform.parent == transform)
        {
            collision.transform.SetParent(null);
        }
    }

    // if the platform gets turned off while the player is on it
    void OnDisable()
    {
        foreach (PlayerController player in GetComponentsInChildren<PlayerController>())
        {
            player.transform.SetParent(null);
        }
    }
}
