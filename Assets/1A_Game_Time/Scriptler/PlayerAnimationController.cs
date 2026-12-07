using UnityEngine;

public class PlayerAnimationController : MonoBehaviour
{
    public Animator kareketerAnimator;
    
    public void PlayWalkAnimation()
    {
        kareketerAnimator.SetInteger("State", 1);
    }
    
    public void PlayIdleAnimation()
    {
        kareketerAnimator.SetInteger("State", 0);
    }
    
    public void PlayAttackAnimation()
    {
        kareketerAnimator.Play("attack");
    }
    
    public void PlayDeathAnimation()
    {
        kareketerAnimator.Play("die");
    }
  
}
