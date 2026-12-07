using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHealtController : MonoBehaviour
{
    [SerializeField] private float health;
    [SerializeField] Image healthBar;
    float baslangictakihealth;
    public bool alive = true;
    [SerializeField] GameObject kanEfekti;
    [SerializeField] float geriTepmeGucu;

    private void Start()
    {
        baslangictakihealth= health;
    }
    public float Health
    {
        get 
        { 
            return health; 
        }
        
        set 
        {
            health = Mathf.Clamp(value, 0, baslangictakihealth);
            
            HealthBarKontrolcusu();

            if (health <= 0)
            {
                health = 0;
                Death();
            }
            
        }
    }


    public void GetDamage(float damageAmount, Transform hasarVerenObje)
    {
        // Düzeltme: ölü oyuncu hasar almıyor, Death() birden fazla çağrılmıyor.
        if (!alive) return;
        Health -= damageAmount;
        AudioManager.instance.DamageAudio();
        GeriTepme(hasarVerenObje);
        KanEfekti();
    }

    public void CollectHealth(float healthAmount)
    {
        if (!alive) return;
        Health += healthAmount;
    }
    void HealthBarKontrolcusu()
    {
        float kalanhealthorani = health / baslangictakihealth;
        if (healthBar != null) healthBar.fillAmount = kalanhealthorani;

    }

    void Death()
    {
        if (!alive) return;
        alive = false;
        PlayerManager.instance.playerAnimationController.PlayDeathAnimation();
        StartCoroutine(LoseMenuOpenAfterDeath());
    }

    IEnumerator LoseMenuOpenAfterDeath()
    {
        yield return new WaitForSeconds(2f);
        MenuManager.instance.LoseMenuOpen();
    }


    void KanEfekti()
    {
        GameObject kanEfektiTemp = Instantiate(kanEfekti, transform.position + new Vector3(0f, 0.8f, 0f), Quaternion.identity, PlayerManager.instance.level);  //eulerAngle
        Destroy(kanEfektiTemp, 3f);
    }

    void GeriTepme(Transform hasarVerenObje)
    {
        Vector2 geriTepmeYonu = (transform.position - hasarVerenObje.position).normalized;
        Vector2 uygulanacakKuvvet = geriTepmeGucu * geriTepmeYonu;
        PlayerManager.instance.playerMoveController.karekterRigidbody.AddForce(uygulanacakKuvvet);

    }
}
