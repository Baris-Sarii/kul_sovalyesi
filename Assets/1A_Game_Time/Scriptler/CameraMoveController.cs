using UnityEngine;

public class CameraMoveController : MonoBehaviour
{
    public Transform hedef;
    public Transform mainCamera;

    private void LateUpdate()
    {
        // Düzeltme: her karede FindWithTag çağırmak yerine hedef sadece kaybolunca aranıyor.
        if (hedef == null)
        {
            if (PlayerManager.instance != null) hedef = PlayerManager.instance.transform;
            else
            {
                GameObject playerObj = GameObject.FindWithTag("Player");
                if (playerObj != null) hedef = playerObj.transform;
            }
        }
        KameraTakip();
    }

    void KameraTakip()
    {
        if (hedef == null) return;
        Vector3 yeniKameraPozisyonu = hedef.position + new Vector3(0f, 0f, -10f);
        if (mainCamera != null) mainCamera.position = yeniKameraPozisyonu;
        else transform.position = yeniKameraPozisyonu;
    }
}
