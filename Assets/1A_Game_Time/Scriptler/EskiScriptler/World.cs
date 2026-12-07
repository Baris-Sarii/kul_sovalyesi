using UnityEngine;
using System.Collections.Generic;

public class World : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Human baris = new Human("Baris",21,56);
        EmniyetBirimiGrubu(20);
        //GrupOlusturucu(100);

    }



    string IsimOlusturucu()
    {
        List<string> isimler = new List<string>() { "Emre", "Ahmet", "Murat", "Zeynel", "Barış", "Elçin", "Elif", "Süheyla" };
        List<string> soyadlar = new List<string>() { "Öz", "Kaz", "Saz", "Bayar", "Sarı", "Bebek", "Sultani", "Kırmızıoğlu" };
        int isimRandomIndex = Random.Range(0, isimler.Count);
        string secilenisim = isimler[isimRandomIndex];

        int soyadRandomIndex = Random.Range(0, soyadlar.Count);
        string secilensoyad = soyadlar[soyadRandomIndex];

        string isminSonHali = secilenisim + " " + secilensoyad;
        return isminSonHali;

    }

    int yasOlusturucu()
    {
        List<int> yasaraligi = new List<int>() { 10, 100 };
        int secilenYas = Random.Range(yasaraligi[0], yasaraligi[1]);
        return secilenYas;

    }

    float kiloOlusturucu()
    {
        List<float> kiloaraligi = new List<float>() { 40, 200 };
        float secilenKilo = Random.Range(kiloaraligi[0], kiloaraligi[1]);
        return secilenKilo;

    }

    void GrupOlusturucu(int grupBoyutu)
    {
       

        List<Human> grupListesi = new List<Human>();

        for (int i = 0; i < grupBoyutu; i++)
        {
            string secilenIsim = IsimOlusturucu();
            int secilenYas = yasOlusturucu();
            float secilenKilo = kiloOlusturucu();


            Human olusturulanHuman = new Human(secilenIsim, secilenYas, secilenKilo);
            grupListesi.Add(olusturulanHuman);
        }

        foreach (Human human in grupListesi)
        {
            human.KendiniTanit();
        }
    }
   

    void EmniyetBirimiGrubu(int grupBoyutu)
    {
        List<Polis> emniyetGrubu = new List<Polis>();

        for (int i = 0;i < grupBoyutu;i++)
        {
            string secilenIsim = IsimOlusturucu();
            int secilenYas = yasOlusturucu();
            float secilenKilo = kiloOlusturucu();
            int sicilNo = Random.Range(0, 9999);
            int maas = 50000;

            Polis polis = new Polis(sicilNo, maas, secilenIsim, secilenYas, secilenKilo);
            emniyetGrubu.Add(polis);
        }

        foreach(Polis polisMemuru in emniyetGrubu)
        {
            polisMemuru.KendiniTanit();
        }

    }

















}
