using UnityEngine;

public class DataManager : MonoBehaviour
{
    public SaveController saveController;
    public int collectedCoinAmount = 0;
    public static DataManager instance;

    public int CollectedCoinAmount
    {
        get { return collectedCoinAmount; }
        set
        {
            collectedCoinAmount = value;
            if (MenuManager.instance != null) MenuManager.instance.CoinUpdate(collectedCoinAmount);
        }
    }

    public void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
    }

    public void CollectCoin()
    {
        CollectedCoinAmount++;
    }
}
