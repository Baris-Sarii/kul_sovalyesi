using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    public static PlayerManager instance;  
    public PlayerMoveController playerMoveController;
    public PlayerAnimationController playerAnimationController;
    public PlayerHealtController playerHealtController;
    public PlayerAttackController playerAttackController;
    public Transform level;

    private void Awake()
    {
        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

}
