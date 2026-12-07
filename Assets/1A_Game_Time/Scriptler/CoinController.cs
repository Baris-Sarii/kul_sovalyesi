using UnityEngine;

public class CoinController : MonoBehaviour
{
    bool coinToCollect = false;
    [SerializeField] GameObject coinCollectEffect;
    private void OnTriggerEnter2D(Collider2D collideEden)
    {
        if(collideEden.CompareTag("Player") && !coinToCollect)
        {
            coinToCollect = true;
            AudioManager.instance.CoinAudio();
            DataManager.instance.CollectCoin();
            GetComponent<SpriteRenderer>().enabled = false;
            GameObject coinCollectEffectTemp = Instantiate(coinCollectEffect, transform.position, Quaternion.identity, PlayerManager.instance.level);
            Destroy(coinCollectEffectTemp, 2f);
            Destroy(gameObject, 2f);
        }
    }
}
