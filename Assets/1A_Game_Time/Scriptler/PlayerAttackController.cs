using UnityEngine;

public class PlayerAttackController : MonoBehaviour
{
    public float hasarGucu; 
    
    private void Update()
    {
        AttackInputCheck();
    }

    private void AttackInputCheck()
    {
        if(Input.GetKeyDown(KeyCode.Space) && PlayerManager.instance.playerHealtController.alive) 
        {
            Attack();
            AudioManager.instance.AttackAudio();
        }

    }

    private void Attack()
    {
        
        PlayerManager.instance.playerAnimationController.PlayAttackAnimation();

    }







}
