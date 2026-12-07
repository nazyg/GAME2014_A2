using UnityEngine;

// destroys the object after some time (explosions)
public class AutoDestroy : MonoBehaviour
{
    [SerializeField] private float lifetime = 0.5f;

    void Start()
    {
        Destroy(gameObject, lifetime);
    }
}
