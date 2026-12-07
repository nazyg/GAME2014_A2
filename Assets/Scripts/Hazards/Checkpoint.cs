using UnityEngine;

// beacon that saves where the player comes back after losing a life
// turns green when the player touches it
public class Checkpoint : MonoBehaviour
{
    [SerializeField] private SpriteFrameAnimator lightAnimator;   // blinking green light, off until activated
    [SerializeField] private Sprite offSprite;

    private bool activated;

    void Start()
    {
        lightAnimator.enabled = false;
        GetComponent<SpriteRenderer>().sprite = offSprite;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (activated) return;

        PlayerController player = other.GetComponent<PlayerController>();
        if (player != null)
        {
            activated = true;
            player.SetCheckpoint(transform.position + Vector3.up * 0.5f);
            lightAnimator.enabled = true;
            SoundManager.PlaySfx(SoundManager.Sound.Checkpoint);
        }
    }
}
