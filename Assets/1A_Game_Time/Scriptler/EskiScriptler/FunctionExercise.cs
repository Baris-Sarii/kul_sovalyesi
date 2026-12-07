using NUnit.Framework.Interfaces;
using UnityEngine;

public class FunctionExercise : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        /*// Soru 1: 5 tane değer oluştur ve bu değişkenlere değer olarak meyve isimleri ver.
        string meyve1 = "elma";
        string meyve2 = "çilek";
        string meyve3 = "karpuz";
        string meyve4 = "muz";
        string meyve5 = "kavun";

        // Soru 2: Bir metot oluşturun ve bu metod input  olarak oluşturduğumuz meyve değişknelrini alsin.
        // Bu değişkenlerin .Lenght ozelliğini kullnarak uzunluklarını bulsun ve bunlari print etsin.

        void MeyveUzuzunluğu(string meyve)
        {
            int meyveuzunlugu = meyve.Length;
            print(meyve + " meyvesinin uzunluğu " + meyveuzunlugu);


        }

        //MeyveUzuzunluğu(meyve2);

        // Soru 3: Bir fruitful metot oluşturun ve bu metot oluşturmuş olduğunuz bir meyveyi input olarak alsın .
        // Bu meyveyi bir değişkene meyve suyu olarak kaydetsin ve bu meyve suyunu return etsin.

        string MeyveSuyu(string meyve)
        {

            string meyvesuyu = meyve + " suyu ";
            return meyvesuyu;

        }

        //Soru 4: Bir fruitful metıt ıkuyşturun ve bu metoto oluşturulmuş olan meyve sularindan 2 tane input oalkrak alabilsin.
        //Ardindan bu meyve sularini birleştirip bunu bir stringe kaydetsin. Ve oluşturulmuş olan bu karisimi return etsin.

        string ComboMeyveSuyu(string meyvesuyu1, string meyvesuyu2)
        {
            string combomeyve = meyvesuyu1 + " " + meyvesuyu2 + " kokteyl'i";
            return combomeyve;
        }

        string MeyveSuyu1 = MeyveSuyu(meyve2);
        string MeyveSuyu2 = MeyveSuyu(meyve4);
        string kokteyl = ComboMeyveSuyu(MeyveSuyu1, MeyveSuyu2);
        //print("Koktely " + kokteyl);


        // Soru 5: Bir icecek bufesi metodu oluşturu. BU bufede 2 tane noraml meyve suyu 3 tane de koktely meyve suyu satilsin.
        void IcecekBufesi(string _meyve1, string _meyve2, string _meyve3, string _meyve4, string _meyve5)
        {
            print("Bu büfede bugün " + MeyveSuyu(_meyve1) + " " + MeyveSuyu(_meyve2) + " " + 
                ComboMeyveSuyu(_meyve3 , _meyve5) + " " +
                ComboMeyveSuyu(_meyve2 , _meyve4) + " " + 
                ComboMeyveSuyu(_meyve4 , _meyve3) + " yapıldı.");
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
