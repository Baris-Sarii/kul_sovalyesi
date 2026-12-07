using UnityEngine;
using UnityEngine.UI;

public class EnemyHealthController : MonoBehaviour
{
    [SerializeField] private float health;
    [SerializeField] Image healthBar;
    float baslangictakihealth;
    [SerializeField] GameObject hasarEfekti;
    bool dead;

    private void Start()
    {
        baslangictakihealth = health;
    }

    public bool IsDead => dead;

    public float Health
    {
        get { return health; }
        set
        {
            if (dead) return;
            health = Mathf.Clamp(value, 0, baslangictakihealth);
            HealthBarKontrolcusu();
            if (health <= 0) Death();
        }
    }

    public void GetDamage(float damageAmount)
    {
        // Düzeltme: ölü düşman tekrar hasar alıp EnemyMessenger'ı birden fazla çağırmıyor.
        if (dead) return;
        Health -= damageAmount;
        HasarEfekti();
    }

    void HealthBarKontrolcusu()
    {
        if (healthBar == null || baslangictakihealth <= 0) return;
        healthBar.fillAmount = health / baslangictakihealth;
    }

    void Death()
    {
        if (dead) return;
        dead = true;
        if (LevelManager.instance != null) LevelManager.instance.EnemyMessenger();

        // Düzeltme: GetChild(0) bazı level'larda Model yerine HealthBar'ı kapatıyordu. Model ada göre bulunuyor.
        Transform model = transform.Find("Model");
        if (model != null) model.gameObject.SetActive(false);
        Transform bar = transform.Find("HealthBar");
        if (bar != null) bar.gameObject.SetActive(false);
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
        Destroy(gameObject, 1f);
    }

    void HasarEfekti()
    {
        if (hasarEfekti == null) return;
        Transform parent = PlayerManager.instance != null ? PlayerManager.instance.level : null;
        GameObject hasarEfektiTemp = Instantiate(hasarEfekti, transform.position, Quaternion.identity, parent);
        // Düzeltme: efekt artık yok ediliyor, sahnede birikmiyor.
        Destroy(hasarEfektiTemp, 2f);
    }
}
