using System.Collections;
using UnityEngine;

public class EnemyCollisionController : MonoBehaviour
{
    public EnemyManager enemyManager;
    bool tetiklenebilir = true;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player") && tetiklenebilir && !collision.isTrigger)
        {
            StartCoroutine(TetiklenmeKontrolü());
            PlayerManager player = collision.GetComponent<PlayerManager>();
            if (player != null && player.playerHealtController != null)
            {
                player.playerHealtController.GetDamage(enemyManager.damageAmount, transform);
            }
        }
    }

    IEnumerator TetiklenmeKontrolü()
    {
        tetiklenebilir = false;
        yield return new WaitForSeconds(0.5f);
        tetiklenebilir = true;
    }

}
