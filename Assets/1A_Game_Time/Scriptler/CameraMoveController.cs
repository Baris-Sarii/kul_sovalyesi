using UnityEngine;

public class CameraMoveController : MonoBehaviour
{
    public Transform hedef;
    public Transform mainCamera;

    
    private void LateUpdate()
    {
        
        GameObject playerObj = GameObject.FindWithTag("Player");

        if (playerObj != null)
        {
            hedef = playerObj.transform;
            KameraTakip();
        }
        else
        {
            hedef = null;
        }
    }

    void KameraTakip()
    {
        if (hedef == null) return;
        Vector3 yeniKameraPozisyonu = hedef.position + new Vector3(0f, 0f, -10f);

        if (mainCamera != null)
        {
            mainCamera.position = yeniKameraPozisyonu;
        }
        else
        {
            transform.position = yeniKameraPozisyonu;
        }

    }


}
