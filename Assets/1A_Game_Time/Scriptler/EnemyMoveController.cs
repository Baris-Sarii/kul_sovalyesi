using System.Collections;
using UnityEngine;

public class EnemyMoveController : MonoBehaviour
{
    [SerializeField] EnemyManager enemyManager;
    [SerializeField] Vector2 speed;
    [SerializeField] Rigidbody2D enemyRigidbody2d;
    [SerializeField] Transform target1, target2;
    [SerializeField] float acceptable_distance;
    [SerializeField] bool enemy_movement = false;
    [SerializeField] Transform movetotarget;

    private void Start()
    {
        if (!enemy_movement) { Destroy(this); return; }
        EnemyMove(speed);
    }

    private void Update()
    {
        EnemyTargetCheck();
    }

    void EnemyMove(Vector2 speed)
    {
        enemyRigidbody2d.linearVelocity = speed;
    }

    void EnemyTargetCheck()
    {
        // Düzeltme: her karede Debug.Log kaldırıldı; hedefler atanmamışsa hata vermiyor.
        if (target1 == null || target2 == null || movetotarget == null) return;
        float target1distance = Mathf.Abs(transform.position.x - target1.position.x);
        float target2distance = Mathf.Abs(transform.position.x - target2.position.x);

        if (target1distance < acceptable_distance && movetotarget == target1)
        {
            enemyRigidbody2d.linearVelocity = Vector2.zero;
            movetotarget = target2;
            StartCoroutine(Wait());
        }
        else if (target2distance < acceptable_distance && movetotarget == target2)
        {
            enemyRigidbody2d.linearVelocity = Vector2.zero;
            movetotarget = target1;
            StartCoroutine(Wait());
        }
    }

    IEnumerator Wait()
    {
        float waittime = UnityEngine.Random.Range(0.5f, 3f);
        yield return new WaitForSeconds(waittime);
        speed *= -1;
        EnemyMove(speed);
    }
}