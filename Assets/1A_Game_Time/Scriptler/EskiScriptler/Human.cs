using Unity.VisualScripting;
using UnityEngine;

public class Human : MonoBehaviour
{
    public string name;
    public int age;
    public float weight;
    private string skinColor;
    
    public Human(string _name, int _age, float _weight)
    {
        name = _name;
        age = _age;
        weight = _weight;

    }
    
    
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    void NefesAlmak()
    {
        print("Nefes aliyor.");

    }

    void Yurumek()
    {
        print("Yuruyor.");
    }

    public void KendiniTanit()
    {
        print("Merhaba adım " + name + " yaşım " + age + "kilom ise " + weight);

    }

    
}

public class Polis : Human
{
    int sicilNo;
    int maas;


    public Polis(int _sicilNo, int _maas, string _nameBase, int _ageBase, float _weightBase):
        base(_nameBase, _ageBase, _weightBase)
    {
        sicilNo = _sicilNo;
        maas = _maas;
        
    }

    public new void KendiniTanit()
    {
        //base.KendiniTanit();
        print("Merhaba adım " + base.name + " yaşım " + base.age + " kilom ise " + base.weight + " sicilNo: " + sicilNo + " maaş: " + maas);

    }






}

    

    

















