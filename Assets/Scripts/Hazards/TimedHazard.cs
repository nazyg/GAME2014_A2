using UnityEngine;

// turns a hazard on and off with a timer (laser barriers, electric floors)
// it flickers a bit before turning on so the player has a warning
public class TimedHazard : MonoBehaviour
{
    [SerializeField] private GameObject beam;          // the part that hurts (has the Hazard + trigger)
    [SerializeField] private float onTime = 2f;
    [SerializeField] private float offTime = 2f;
    [SerializeField] private float warningTime = 0.6f;
    [SerializeField] private float startDelay = 0f;    // so two lasers next to each other are not in sync
    [SerializeField] private bool playSound = true;

    private Collider2D beamCollider;
    private SpriteRenderer beamRenderer;
    private float timer;
    private bool isOn;

    void Start()
    {
        beamCollider = beam.GetComponent<Collider2D>();
        beamRenderer = beam.GetComponent<SpriteRenderer>();
        timer = offTime + startDelay;
        SetOn(false);
    }

    void Update()
    {
        timer -= Time.deltaTime;

        if (!isOn)
        {
            // warning: flicker the beam but it does not hurt yet
            if (timer < warningTime)
            {
                beamRenderer.enabled = Mathf.FloorToInt(timer * 15f) % 2 == 0;
                beamRenderer.color = new Color(1f, 1f, 1f, 0.35f);
            }

            if (timer <= 0f)
            {
                SetOn(true);
                timer = onTime;
                if (playSound && beamRenderer.isVisible) SoundManager.PlaySfx(SoundManager.Sound.Laser);
            }
        }
        else if (timer <= 0f)
        {
            SetOn(false);
            timer = offTime;
        }
    }

    private void SetOn(bool on)
    {
        isOn = on;
        beamCollider.enabled = on;
        beamRenderer.enabled = on;
        beamRenderer.color = Color.white;
    }
}
