using UnityEngine;
using UnityEngine.UI;

// game over screen: final score, stats and achievements of the level we just played
public class GameOverUI : MonoBehaviour
{
    [SerializeField] private Text titleText;
    [SerializeField] private Text scoreText;
    [SerializeField] private Text bestText;
    [SerializeField] private Text statsText;
    [SerializeField] private Text achievementsText;
    [SerializeField] private GameObject nextLevelButton;
    [SerializeField] private Color winColor = Color.green;
    [SerializeField] private Color loseColor = Color.red;

    void Start()
    {
        bool won = GameSession.Won;

        titleText.text = won ? "MISSION COMPLETE" : "MISSION FAILED";
        titleText.color = won ? winColor : loseColor;

        // different song for win and lose
        if (SoundManager.Instance != null) SoundManager.Instance.PlayMusic(won ? "GameOverWin" : "GameOver");

        scoreText.text = GameSession.Score.ToString("000000");
        bestText.text = GameSession.NewRecord
            ? "<color=#FFCD75>NEW RECORD!</color>"
            : "BEST " + GameSession.GetBest(GameSession.CurrentLevel).ToString("000000");

        // stats
        int minutes = Mathf.FloorToInt(GameSession.PlayTime / 60f);
        int seconds = Mathf.FloorToInt(GameSession.PlayTime % 60f);
        statsText.text =
            "LEVEL      " + GameSession.CurrentLevel + "\n" +
            "TIME       " + minutes + ":" + seconds.ToString("00") + "\n" +
            "ENEMIES    " + GameSession.Kills + "/" + GameSession.TotalEnemies + "\n" +
            "CHIPS      " + GameSession.Chips + "\n" +
            "POWER UPS  " + GameSession.PowerUps + "\n" +
            "LIVES LOST " + GameSession.LivesLost + "\n" +
            "TIME BONUS " + GameSession.TimeBonus;

        // achievements, yellow = unlocked, grey = locked
        string list = "";
        list += Achievement("ESCAPED", "FINISH THE LEVEL", won);
        list += Achievement("UNTOUCHABLE", "NO DAMAGE", won && GameSession.DamageTaken == 0);
        list += Achievement("EXTERMINATOR", "DESTROY EVERY ENEMY", GameSession.TotalEnemies > 0 && GameSession.Kills >= GameSession.TotalEnemies);
        list += Achievement("COLLECTOR", "GET 10 CHIPS", GameSession.Chips >= 10);
        list += Achievement("SPEEDRUNNER", "BEAT THE PAR TIME", won && GameSession.PlayTime < GameSession.ParTime);
        achievementsText.text = list;

        // next level only after winning and if there is one
        nextLevelButton.SetActive(won && GameSession.CurrentLevel < GameSession.LevelCount);
    }

    private string Achievement(string title, string description, bool unlocked)
    {
        if (unlocked) return "<color=#FFCD75>* " + title + "</color>\n  " + description + "\n";
        return "<color=#566C86>- " + title + "\n  " + description + "</color>\n";
    }
}
