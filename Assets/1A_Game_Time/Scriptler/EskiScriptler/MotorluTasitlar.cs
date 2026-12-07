using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;


public abstract class MotorluTasitlar
{
    public int maxOmur;
    public int katedilenMesafe;
    public bool arizali;
    public float kalanOmur;
    public MotorluTasitlar(int _maxOmur, int _katedilenMesafe)
    {
        maxOmur = _maxOmur;
        katedilenMesafe = _katedilenMesafe;                                         
        kalanOmur = KalanOmur();
    }

    public float KalanOmur()
    {
        int kalanKMOmru = maxOmur - katedilenMesafe;
        float yuzdeKalanOmur = (float)kalanKMOmru / maxOmur;
        return yuzdeKalanOmur;


    }
    
}

public class Araba : MotorluTasitlar
{
    public int sıfırAracDegeri;
    public float boyaDurumu;
    public float saglamlikOrani;
    public int guncelDeger;
    
  

    public Araba(int _sıfırAracDegeri, float _saglamlikOrani, float _boyuDurumu,  int _maxOmur, int _katEdilenMesafe):
        base(_maxOmur, _katEdilenMesafe)
    {
        sıfırAracDegeri = _sıfırAracDegeri;
        boyaDurumu = _boyuDurumu;
        saglamlikOrani = _saglamlikOrani;

        guncelDeger = DegerHesaplama();   
        HasarHesaplayici();
    }
    
    void HasarHesaplayici()
    {
        if (saglamlikOrani < 0.4f)
        {
            arizali = true;
            guncelDeger = 0;

        }
    }

    int DegerHesaplama()
    {
        float boyaEtkisiOrani = boyaDurumu * 0.15f;
        float saglamlikEtkisiOrani = saglamlikOrani * 0.4f;
        float kalanOmurEtkisiOrani = kalanOmur * 0.45f;

        float guncelFiyatOrani = boyaEtkisiOrani + saglamlikEtkisiOrani + kalanOmurEtkisiOrani;
        int guncelFiyat = (int)(sıfırAracDegeri * guncelFiyatOrani);
        return guncelFiyat;
         
    }



}

















