using UnityEngine;
using UnityEngine.EventSystems;

// on screen button for jump and fire
// uses pointer down so it reacts right when you touch (a normal Button only fires when you let go)
// IsHeld is for holding fire, WasPressed is for one jump per touch
public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] private float pressedScale = 0.9f;

    private bool pressed;
    public bool IsHeld { get; private set; }

    public void OnPointerDown(PointerEventData eventData)
    {
        pressed = true;
        IsHeld = true;
        transform.localScale = Vector3.one * pressedScale; // small press feedback
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Release();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Release();
    }

    private void Release()
    {
        IsHeld = false;
        transform.localScale = Vector3.one;
    }

    // returns true once per press
    public bool WasPressed()
    {
        if (pressed)
        {
            pressed = false;
            return true;
        }
        return false;
    }
}
