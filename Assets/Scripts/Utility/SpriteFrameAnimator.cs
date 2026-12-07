using UnityEngine;

// simple looping frame animation for props (pickups, lasers, lights, explosions)
// the player and the enemies use an Animator instead because they have states
public class SpriteFrameAnimator : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 8f;
    [SerializeField] private bool loop = true;
    [SerializeField] private SpriteRenderer target;

    private float timer;
    private int frame;

    void Update()
    {
        if (frames == null || frames.Length == 0) return;

        timer += Time.deltaTime;
        if (timer < 1f / framesPerSecond) return;
        timer = 0f;

        frame++;
        if (frame >= frames.Length)
        {
            if (!loop) return;
            frame = 0;
        }
        target.sprite = frames[frame];
    }
}
