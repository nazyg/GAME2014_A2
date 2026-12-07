using UnityEngine;
using UnityEngine.UI;

// frame animation for ui images (animated icons on the menu and instructions)
public class UISpriteAnimator : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 6f;

    private Image image;
    private float timer;
    private int frame;

    void Start()
    {
        image = GetComponent<Image>();
    }

    void Update()
    {
        if (frames == null || frames.Length == 0) return;

        timer += Time.unscaledDeltaTime;
        if (timer < 1f / framesPerSecond) return;
        timer = 0f;

        frame = (frame + 1) % frames.Length;
        image.sprite = frames[frame];
    }
}
