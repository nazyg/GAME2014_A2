using UnityEngine;
using UnityEngine.UI;

// health bar at the top of the screen (from the lab)
// the fill image is a "Filled" image so fillAmount 1 = full, 0 = empty
public class HealthBar : MonoBehaviour
{
    [SerializeField] private Image fillImage;
    [SerializeField] private Color fullColor = Color.green;
    [SerializeField] private Color lowColor = Color.red;

    public void SetHealth(int current, int max)
    {
        float percent = (float)current / max;
        fillImage.fillAmount = percent;

        // green when full, red when almost dead
        fillImage.color = Color.Lerp(lowColor, fullColor, percent);
    }
}
