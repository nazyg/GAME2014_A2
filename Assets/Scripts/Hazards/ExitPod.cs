using UnityEngine;

// the escape pod at the end of the level
// reach it to finish the level
public class ExitPod : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth player = other.GetComponent<PlayerHealth>();
        if (player != null && LevelManager.Instance != null)
        {
            LevelManager.Instance.LevelComplete(player.Lives);
        }
    }
}
