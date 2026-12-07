using UnityEngine;

// background moves slower than the camera so it looks far away
// factor 0 = stuck to the world, 1 = stuck to the camera
public class Parallax : MonoBehaviour
{
    [SerializeField] private Transform cam;
    [SerializeField] private float factor = 0.8f;

    private Vector3 startPosition;

    void Start()
    {
        startPosition = transform.position;
    }

    void LateUpdate()
    {
        transform.position = new Vector3(
            startPosition.x + cam.position.x * factor,
            startPosition.y + cam.position.y * factor,
            startPosition.z);
    }
}
