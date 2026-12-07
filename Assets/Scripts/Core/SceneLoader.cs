using UnityEngine;
using UnityEngine.SceneManagement;

// the ui buttons call these to change scenes
public class SceneLoader : MonoBehaviour
{
    public const string MainMenu = "MainMenu";
    public const string Instructions = "Instructions";
    public const string LevelSelect = "LevelSelect";
    public const string GameOver = "GameOver";

    public static string LevelScene(int level)
    {
        return "Level" + level;
    }

    public void LoadScene(string sceneName)
    {
        SoundManager.PlaySfx(SoundManager.Sound.Click);
        Go(sceneName);
    }

    // back buttons use a different sound
    public void LoadSceneBack(string sceneName)
    {
        SoundManager.PlaySfx(SoundManager.Sound.Back);
        Go(sceneName);
    }

    public void LoadLevel(int level)
    {
        SoundManager.PlaySfx(SoundManager.Sound.Click);
        GameSession.CurrentLevel = level;
        Go(LevelScene(level));
    }

    public void PlayAgain()
    {
        LoadLevel(GameSession.CurrentLevel);
    }

    public void NextLevel()
    {
        LoadLevel(Mathf.Min(GameSession.CurrentLevel + 1, GameSession.LevelCount));
    }

    public static void Go(string sceneName)
    {
        Time.timeScale = 1f; // in case we come from the pause menu
        SceneManager.LoadScene(sceneName);
    }
}
