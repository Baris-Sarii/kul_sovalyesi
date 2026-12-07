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
            PlayerManager player = collision.GetComponent<PlayerManager>();
            // Düzeltme: ölü oyuncuya hasar verilmiyor.
            if (player != null && player.playerHealtController != null && player.playerHealtController.alive)
            {
                StartCoroutine(TetiklenmeKontrolu());
                player.playerHealtController.GetDamage(enemyManager.damageAmount, transform);
            }
        }
    }

    IEnumerator TetiklenmeKontrolu()
    {
        tetiklenebilir = false;
        yield return new WaitForSeconds(0.5f);
        tetiklenebilir = true;
    }
}
