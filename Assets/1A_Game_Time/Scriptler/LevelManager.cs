using System.Collections.Generic;
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    public static LevelManager instance;
    int killedEnemyNumber;
    [Tooltip("0 veya altı: level'daki tüm düşmanlar öldürülmeli. Pozitif: en fazla bu kadar düşman yeterli.")]
    [SerializeField] int targetNumberOfEnemy;
    [SerializeField] List<GameObject> levels = new List<GameObject>();
    public int levelIndexNow = 0;
    private GameObject currentLevelObject;
    int currentTarget;
    int coinsAtLevelStart;
    bool levelWon;

    public void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
    }

    public void EnemyMessenger()
    {
        if (levelWon) return;
        killedEnemyNumber++;
        if (killedEnemyNumber >= currentTarget)
        {
            levelWon = true;
            MenuManager.instance.WinMenu();
        }
    }

    public void Start()
    {
        DataManager.instance.saveController.Load();
        LevelOpen();
    }

    // Yeniden oynamada (RePlay) o denemede toplanan coin'ler geri alınır: coin kasma açığı kapatıldı.
    public void RestartLevel()
    {
        DataManager.instance.CollectedCoinAmount = coinsAtLevelStart;
        LevelOpen();
    }

    public void LevelOpen()
    {
        NewLevelTransactions();
        MenuManager.instance.LevelInfoUpdate(levelIndexNow);
        if (currentLevelObject != null)
        {
            // Destroy kare sonunda çalışır; eski objenin düşmanları sayıma karışmasın diye önce kapatılıyor.
            currentLevelObject.SetActive(false);
            Destroy(currentLevelObject);
        }
        int levelIndex = CalculateLevelIndex();
        currentLevelObject = Instantiate(levels[levelIndex]);

        // Düzeltme: kazanma koşulu sabit 3 yerine level'daki gerçek düşman sayısına göre.
        int enemyCount = currentLevelObject.GetComponentsInChildren<EnemyHealthController>(true).Length;
        currentTarget = targetNumberOfEnemy > 0 ? Mathf.Min(targetNumberOfEnemy, enemyCount) : enemyCount;
        if (currentTarget <= 0) currentTarget = 1;
    }

    private int CalculateLevelIndex()
    {
        return levelIndexNow % levels.Count;
    }

    public void NextLevelOpen()
    {
        levelIndexNow++;
        LevelOpen();
    }

    private void NewLevelTransactions()
    {
        killedEnemyNumber = 0;
        levelWon = false;
        coinsAtLevelStart = DataManager.instance.CollectedCoinAmount;
        DataManager.instance.saveController.Save();
    }
}
