using System.Collections;
using UnityEngine;

// one in every level scene
// starts the level stats, counts the time and ends the level (win or lose)
public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [SerializeField] private int levelNumber = 1;
    [SerializeField] private string levelName = "HANGAR BAY";
    [TextArea] [SerializeField] private string storyText = "";
    [SerializeField] private float parTime = 120f;   // finish faster than this for a time bonus
    [SerializeField] private float endDelay = 2f;

    public int LevelNumber { get { return levelNumber; } }
    public string LevelName { get { return levelName; } }
    public string StoryText { get { return storyText; } }
    public bool Finished { get; private set; }

    void Awake()
    {
        Instance = this;
        // reset in Awake, enemies add themselves in Start
        GameSession.StartLevel(levelNumber, parTime);
    }

    void Update()
    {
        if (!Finished) GameSession.PlayTime += Time.deltaTime;
    }

    // exit pod calls this
    public void LevelComplete(int livesLeft)
    {
        if (Finished) return;
        Finished = true;
        GameSession.Won = true;

        // bonus points: lives left and how fast you were
        int lifeBonus = livesLeft * 500;
        GameSession.TimeBonus = Mathf.Max(0, Mathf.RoundToInt((parTime - GameSession.PlayTime) * 10f));
        GameSession.AddScore(lifeBonus + GameSession.TimeBonus);

        SoundManager.PlaySfx(SoundManager.Sound.LevelComplete);
        StartCoroutine(EndLevel());
    }

    // player health calls this when there are no lives left
    public void PlayerDied()
    {
        if (Finished) return;
        Finished = true;
        GameSession.Won = false;
        SoundManager.PlaySfx(SoundManager.Sound.GameOver);
        StartCoroutine(EndLevel());
    }

    private IEnumerator EndLevel()
    {
        yield return new WaitForSecondsRealtime(endDelay);
        GameSession.SaveResult();
        SceneLoader.Go(SceneLoader.GameOver);
    }
}
