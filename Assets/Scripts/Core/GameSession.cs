using UnityEngine;

// keeps the numbers of the current level so the game over scene can show them
// static so it survives scene changes
public static class GameSession
{
    public const int LevelCount = 3;

    public static int CurrentLevel = 1;
    public static int Score;
    public static int Kills;
    public static int TotalEnemies;
    public static int Chips;
    public static int PowerUps;
    public static int LivesLost;
    public static int DamageTaken;
    public static int TimeBonus;
    public static float PlayTime;
    public static float ParTime = 120f;
    public static bool Won;
    public static bool NewRecord;

    // level manager calls this when a level starts
    public static void StartLevel(int level, float parTime)
    {
        CurrentLevel = level;
        ParTime = parTime;
        Score = 0;
        Kills = 0;
        TotalEnemies = 0;
        Chips = 0;
        PowerUps = 0;
        LivesLost = 0;
        DamageTaken = 0;
        TimeBonus = 0;
        PlayTime = 0f;
        Won = false;
        NewRecord = false;
    }

    public static void AddScore(int amount)
    {
        Score += amount;
    }

    // best score and cleared levels are saved with PlayerPrefs
    public static int GetBest(int level)
    {
        return PlayerPrefs.GetInt("Best" + level, 0);
    }

    public static bool IsCleared(int level)
    {
        return PlayerPrefs.GetInt("Cleared" + level, 0) == 1;
    }

    public static void SaveResult()
    {
        if (Score > GetBest(CurrentLevel))
        {
            PlayerPrefs.SetInt("Best" + CurrentLevel, Score);
            NewRecord = true;
        }
        if (Won) PlayerPrefs.SetInt("Cleared" + CurrentLevel, 1);
        PlayerPrefs.Save();
    }
}
