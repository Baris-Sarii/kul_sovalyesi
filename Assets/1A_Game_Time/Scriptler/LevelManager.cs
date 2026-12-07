using JetBrains.Annotations;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    public static LevelManager instance;
    int killedEnemyNumber;
    [SerializeField] int targetNumberOfEnemy;
    [SerializeField] List<GameObject> levels = new List<GameObject>();
    public int levelIndexNow = 0;
    private GameObject currentLevelObject;
    public void Awake()
    {
        if(instance != null)
        {
            Destroy(instance);
        }
        else { instance = this; }
    }

    public void EnemyMessenger()
    {
        killedEnemyNumber++;
        if(killedEnemyNumber >= targetNumberOfEnemy)
        {
            MenuManager.instance.WinMenu();
        }

    }

    public void Start()
    {
        DataManager.instance.saveController.Load();
        LevelOpen();    
    }

    public void LevelOpen()
    {
        NewLevelTransactions();
        MenuManager.instance.LevelInfoUpdate(levelIndexNow);
        if(currentLevelObject != null)
        {
            Destroy(currentLevelObject);
        }
        int levelIndex = CalculateLevelIndex(); 

        currentLevelObject= Instantiate(levels[levelIndex]);

    }


    private int  CalculateLevelIndex()
    {

        int calculateIndex  = levelIndexNow % levels.Count;
        return calculateIndex;
    }


    public void NextLevelOpen()
    {
        levelIndexNow++;
        LevelOpen();
    }

    private void NewLevelTransactions()
    {
        killedEnemyNumber = 0;
        DataManager.instance.saveController.Save();
    }

}
