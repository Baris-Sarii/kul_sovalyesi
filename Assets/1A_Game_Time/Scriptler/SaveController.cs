using UnityEngine;

public class SaveController : MonoBehaviour
{
    public void Save()
    {
        PlayerPrefs.SetInt("coin", DataManager.instance.collectedCoinAmount);
        PlayerPrefs.SetInt("reachedLevel", LevelManager.instance.levelIndexNow);
    }
    
    public void Load()
    {
        DataManager.instance.CollectedCoinAmount = PlayerPrefs.GetInt("coin", 0);
        LevelManager.instance.levelIndexNow = PlayerPrefs.GetInt("reachedLevel", 0);
    }



}
