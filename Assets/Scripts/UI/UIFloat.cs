using UnityEngine;

// moves a ui element slowly back and forth (title, menu astronaut)
public class UIFloat : MonoBehaviour
{
    [SerializeField] private Vector2 distance = new Vector2(0f, 15f);
    [SerializeField] private float speed = 1.5f;

    private RectTransform rect;
    private Vector2 startPosition;

    void Start()
    {
        rect = (RectTransform)transform;
        startPosition = rect.anchoredPosition;
    }

    void Update()
    {
        // unscaledTime so it still moves when the game is paused
        rect.anchoredPosition = startPosition + distance * Mathf.Sin(Time.unscaledTime * speed);
    }
}
