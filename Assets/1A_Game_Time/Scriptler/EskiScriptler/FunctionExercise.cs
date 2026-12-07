using NUnit.Framework.Interfaces;
using UnityEngine;

public class FunctionExercise : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        /*// Soru 1: 5 tane deðer oluþtur ve bu deðiþkenlere deðer olarak meyve isimleri ver.
        string meyve1 = "elma";
        string meyve2 = "çilek";
        string meyve3 = "karpuz";
        string meyve4 = "muz";
        string meyve5 = "kavun";

        // Soru 2: Bir metot oluþturun ve bu metod input  olarak oluþturduðumuz meyve deðiþknelrini alsin.
        // Bu deðiþkenlerin .Lenght ozelliðini kullnarak uzunluklarýný bulsun ve bunlari print etsin.

        void MeyveUzuzunluðu(string meyve)
        {
            int meyveuzunlugu = meyve.Length;
            print(meyve + " meyvesinin uzunluðu " + meyveuzunlugu);


        }

        //MeyveUzuzunluðu(meyve2);

        // Soru 3: Bir fruitful metot oluþturun ve bu metot oluþturmuþ olduðunuz bir meyveyi input olarak alsýn .
        // Bu meyveyi bir deðiþkene meyve suyu olarak kaydetsin ve bu meyve suyunu return etsin.

        string MeyveSuyu(string meyve)
        {

            string meyvesuyu = meyve + " suyu ";
            return meyvesuyu;

        }

        //Soru 4: Bir fruitful metýt ýkuyþturun ve bu metoto oluþturulmuþ olan meyve sularindan 2 tane input oalkrak alabilsin.
        //Ardindan bu meyve sularini birleþtirip bunu bir stringe kaydetsin. Ve oluþturulmuþ olan bu karisimi return etsin.

        string ComboMeyveSuyu(string meyvesuyu1, string meyvesuyu2)
        {
            string combomeyve = meyvesuyu1 + " " + meyvesuyu2 + " kokteyl'i";
            return combomeyve;
        }

        string MeyveSuyu1 = MeyveSuyu(meyve2);
        string MeyveSuyu2 = MeyveSuyu(meyve4);
        string kokteyl = ComboMeyveSuyu(MeyveSuyu1, MeyveSuyu2);
        //print("Koktely " + kokteyl);


        // Soru 5: Bir icecek bufesi metodu oluþturu. BU bufede 2 tane noraml meyve suyu 3 tane de koktely meyve suyu satilsin.
        void IcecekBufesi(string _meyve1, string _meyve2, string _meyve3, string _meyve4, string _meyve5)
        {
            print("Bu büfede bugün " + MeyveSuyu(_meyve1) + " " + MeyveSuyu(_meyve2) + " " + 
                ComboMeyveSuyu(_meyve3 , _meyve5) + " " +
                ComboMeyveSuyu(_meyve2 , _meyve4) + " " + 
                ComboMeyveSuyu(_meyve4 , _meyve3) + " yapýldý.");
        }


        IcecekBufesi(meyve1, meyve2, meyve3, meyve4, meyve5);*/





        /*string isim = "Emre";
        for (int i = 0; i < isim.Length; i++)
        {
            print(isim[i]);
        }*/

        /*void Sayac(int sayi)
        {
            for (int i = 0; i < sayi; i++)
            {
                print(i);
            }
        }*/

        void CiftSayi(int sayi)
        {
            for (int i=0; i<sayi; i++)
            {
                if (i % 2 == 0);
                {
                    print(i);
                }
              
            }
        }


        CiftSayi(21);
    }
    
   
         



}
