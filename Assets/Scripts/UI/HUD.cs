using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// in game ui: score, lives, health bar, current weapon and the pause menu
// also shows the level name and a short story line when the level starts
public class HUD : MonoBehaviour
{
    [SerializeField] private PlayerHealth player;
    [SerializeField] private PlayerShooter shooter;

    [Header("UI")]
    [SerializeField] private Text scoreText;
    [SerializeField] private Text livesText;
    [SerializeField] private Text weaponText;
    [SerializeField] private HealthBar healthBar;
    [SerializeField] private GameObject pausePanel;

    [Header("Level Intro")]
    [SerializeField] private CanvasGroup banner;
    [SerializeField] private Text bannerTitle;
    [SerializeField] private Text bannerStory;
    [SerializeField] private float bannerTime = 3.5f;

    void Start()
    {
        pausePanel.SetActive(false);

        LevelManager level = LevelManager.Instance;
        bannerTitle.text = "LEVEL " + level.LevelNumber + "\n" + level.LevelName;
        bannerStory.text = level.StoryText;
        StartCoroutine(ShowBanner());
    }

    void Update()
    {
        scoreText.text = GameSession.Score.ToString("000000");
        livesText.text = "x" + player.Lives;
        healthBar.SetHealth(player.Health, player.MaxHealth);

        // weapon and power up timers
        string weapon = "BLASTER";
        if (shooter.CurrentWeapon == PlayerShooter.Weapon.TripleShot)
            weapon = "<color=#EF7D57>TRIPLE " + Mathf.CeilToInt(shooter.WeaponTimeLeft) + "</color>";
        else if (shooter.CurrentWeapon == PlayerShooter.Weapon.RapidFire)
            weapon = "<color=#FFCD75>RAPID " + Mathf.CeilToInt(shooter.WeaponTimeLeft) + "</color>";

        if (player.HasShield)
            weapon += "  <color=#41A6F6>SHIELD " + Mathf.CeilToInt(player.ShieldTimeLeft) + "</color>";

        weaponText.text = weapon;
    }

    private IEnumerator ShowBanner()
    {
        banner.alpha = 1f;
        yield return new WaitForSeconds(bannerTime);

        // fade out
        float t = 0f;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            banner.alpha = 1f - t / 0.6f;
            yield return null;
        }
        banner.gameObject.SetActive(false);
    }

    // pause button
    public void Pause()
    {
        SoundManager.PlaySfx(SoundManager.Sound.Click);
        pausePanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void Resume()
    {
        SoundManager.PlaySfx(SoundManager.Sound.Back);
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
    }
}
