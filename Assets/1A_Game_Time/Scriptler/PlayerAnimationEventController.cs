using UnityEngine;

public class PlayerAnimationEventController : MonoBehaviour
{
    [SerializeField] CircleCollider2D swordCollider;


    public void ColliderOpen()
    { 
        swordCollider.enabled = true;
    
    }
    

    public void ColliderClsoe()
    {

        swordCollider.enabled=false;    
    }



}
