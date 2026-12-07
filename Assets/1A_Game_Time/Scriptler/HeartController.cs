using UnityEngine;

public class HeartController : MonoBehaviour
{
    bool heartToCollect = false;
    [SerializeField] GameObject heartCollectEffect;
    private void OnTriggerEnter2D(Collider2D collideEden)
    {
        if (collideEden.CompareTag("Player") && !heartToCollect)
        {
            heartToCollect = true;
            AudioManager.instance.HeartAudio();
            PlayerManager.instance.playerHealtController.CollectHealth(20);
            GetComponent<SpriteRenderer>().enabled = false;
            GameObject heartCollectEffectTemp = Instantiate(heartCollectEffect, transform.position, Quaternion.identity, PlayerManager.instance.level);
            Destroy(heartCollectEffectTemp, 2f);
            Destroy(gameObject, 2f);
        }
    }
}
