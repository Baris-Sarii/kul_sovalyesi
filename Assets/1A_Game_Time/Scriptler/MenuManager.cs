using UnityEngine;
using TMPro;

public class MenuManager : MonoBehaviour
{
    public static MenuManager instance;
    [SerializeField] TextMeshProUGUI coinText, levelInfoText;
    [SerializeField] GameObject settingsMenu, loseMenu, winMenu;

    public void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
    }
    public void  PlayAndPause()
    {
        if(Time.timeScale == 1f)
        {
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = 1f;
        }
        
    }

    public void ExitGame()
    {
        Application.Quit();
    }

    public void CoinUpdate(int newCoinAmount)
    {
        coinText.text = newCoinAmount.ToString();
    }

    public void LevelInfoUpdate(int levelIndex)
    {
        // Düzeltme: level numarası 1'den başlıyor.
        levelInfoText.text = "Level: " + (levelIndex + 1).ToString();

    }

    public void AudioButton()
    {
        AudioManager.instance.AudioSettings();
    }

    public void MusicButton()
    {
        AudioManager.instance.MusicSettings();
    }

    public void SettingsMenuClose()
    {
        if(settingsMenu.activeSelf)
        { settingsMenu.SetActive(false); }
        else {settingsMenu.SetActive(true); }
    }

    public void RePlay()
    {
        Time.timeScale = 1f;
        LevelManager.instance.RestartLevel();
        winMenu.SetActive(false);
        loseMenu.SetActive(false);
    }
    
    public void NextLevel()
    {
        Time.timeScale = 1f;
        LevelManager.instance.NextLevelOpen();
        winMenu.SetActive(false);
    }

    public void LoseMenuOpen()
    {
        loseMenu.SetActive(true);
    }

    public void WinMenu()
    {
        winMenu.SetActive(true);
    }


}
