using UnityEngine;

public class SwordCollisionController : MonoBehaviour
{
    private float lastHitTime = -999f;
    [SerializeField] private float hitCooldown = 0.3f;
    private void OnTriggerEnter2D(Collider2D carpistirilanCollider)
    {

        if(carpistirilanCollider.tag == "Enemy" && !carpistirilanCollider.isTrigger)
        {
            if (Time.time - lastHitTime < hitCooldown)
                return;
            
            lastHitTime = Time.time;

            carpistirilanCollider.GetComponent<RootFinder>().Root.GetComponent<EnemyManager>().
                enemyHealthController.GetDamage(PlayerManager.instance.playerAttackController.hasarGucu);

            
        }
        
    }
}
