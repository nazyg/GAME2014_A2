using System.Collections;
using UnityEngine;

// platform with spikes under it
// every few seconds it shakes as a warning and then flips upside down,
// so the spikes are on top and the player has to get off
public class FlipPlatform : MonoBehaviour
{
    [SerializeField] private float stayTime = 3f;      // time before each flip
    [SerializeField] private float warningTime = 0.6f;
    [SerializeField] private float flipTime = 0.35f;
    [SerializeField] private float startDelay = 0f;

    private Rigidbody2D rb;
    private float angle;   // 0 = safe side up, 180 = spikes up

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        StartCoroutine(FlipLoop());
    }

    private IEnumerator FlipLoop()
    {
        yield return new WaitForSeconds(startDelay);

        while (true)
        {
            yield return new WaitForSeconds(stayTime - warningTime);

            // warning wiggle
            float t = 0f;
            while (t < warningTime)
            {
                t += Time.fixedDeltaTime;
                rb.MoveRotation(angle + Mathf.Sin(t * 60f) * 4f);
                yield return new WaitForFixedUpdate();
            }

            // flip 180 degrees
            float from = angle;
            float to = angle + 180f;
            t = 0f;
            while (t < flipTime)
            {
                t += Time.fixedDeltaTime;
                rb.MoveRotation(Mathf.Lerp(from, to, t / flipTime));
                yield return new WaitForFixedUpdate();
            }
            angle = to % 360f;
            rb.MoveRotation(angle);
        }
    }
}
