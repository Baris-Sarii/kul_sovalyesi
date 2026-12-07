using System.Collections;
using UnityEngine;
using System.Collections.Generic;


public class Galeri : MonoBehaviour
{
    List<Araba> araclar = new List<Araba>();
    void Start()
    {

        AracEkleme(1000000, 0.8f, 0.6f, 500000, 70000);
        AracEkleme(2000000, 0.4f, 0.8f, 800000, 150000);
        AracEkleme(1800000, 0.3f, 0.7f, 700000, 200000);
        AracEkleme(3000000, 0.7f, 0.5f, 870000, 25000);
        AracEkleme(2600000, 0.8f, 0.6f, 50000, 70000);
        AracEkleme(3400000, 0.2f, 0.8f, 240000, 90000);
        AracEkleme(1200000, 0.5f, 0.5f, 875000, 320000);
        Sergileme();
    }

   void Sergileme()
    {

        int arabaSayaci = 1;
        foreach (Araba araba in araclar)
        {
            AracBilgisiPrint(araba, arabaSayaci);
            arabaSayaci++;
        }


    }


    void AracBilgisiPrint(Araba araba, int arabaNumarası)
    {
        print(arabaNumarası + " araba" + " kalan ömrü: " + araba.kalanOmur + " boya durumu: " +
            araba.boyaDurumu + " sağlamlık oranı: " + araba.saglamlikOrani + " arabanın güncel durumu: " + araba.guncelDeger + " arabanın sıfır değeri: " + araba.sıfırAracDegeri);
        
    }
    
    void AracEkleme(int _sıfırAracDegeri, float _saglamlikOrani, float _boyuDurumu,
        int _maxOmur, int _katEdilenMesafe)
    {
        Araba olusturulanAraba = new Araba(_sıfırAracDegeri, _saglamlikOrani, _boyuDurumu, _maxOmur, _katEdilenMesafe);
        araclar.Add(olusturulanAraba);
    }





}
