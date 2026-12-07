using UnityEngine;

public class LevelController : MonoBehaviour
{
    [SerializeField] Transform character;

    public void Start()
    {
        CameraManager.instance.cameraMoveController.hedef = character;
    }



}
