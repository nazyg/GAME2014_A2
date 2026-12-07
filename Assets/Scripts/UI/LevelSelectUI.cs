using UnityEngine;
using UnityEngine.UI;

// level select screen, shows the best score of each level and if it was cleared
public class LevelSelectUI : MonoBehaviour
{
    [SerializeField] private Text[] bestTexts;          // one per level
    [SerializeField] private GameObject[] clearedIcons; // one per level

    void Start()
    {
        for (int i = 0; i < bestTexts.Length; i++)
        {
            int level = i + 1;
            bestTexts[i].text = "BEST " + GameSession.GetBest(level).ToString("000000");
            clearedIcons[i].SetActive(GameSession.IsCleared(level));
        }
    }
}
