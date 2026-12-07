using UnityEngine;
using UnityEngine.UI;

public class EnemyHealthController : MonoBehaviour
{
    [SerializeField] private float health;
    [SerializeField] Image healthBar;
    float baslangictakihealth;
    [SerializeField] GameObject hasarEfekti;

    private void Start()
    {
        baslangictakihealth = health;
    }
    public float Health
    {
        get
        {
            return health;
        }

        set
        {

            health = value;

            if (health <= 0)
            {
                health = 0;
                Death();
            }

            health = Mathf.Clamp(value, 0, baslangictakihealth);
            HealthBarKontrolcüsü();
        }

        
    }


    public void GetDamage(float damageAmount)
    {
        
        Health -= damageAmount;
        HasarEfekti();

    }

    void HealthBarKontrolcüsü()
    {
        float kalanhealthorani = health / baslangictakihealth;
        healthBar.fillAmount = kalanhealthorani;

    }

    void Death()
    {
        LevelManager.instance.EnemyMessenger();
        transform.GetChild(0).gameObject.SetActive(false);
        Destroy(gameObject, 1f);
    }

    void HasarEfekti()
    {
        GameObject  hasarEfektiTemp = Instantiate(hasarEfekti, transform.position, Quaternion.identity, PlayerManager.instance.level);
    }


}
