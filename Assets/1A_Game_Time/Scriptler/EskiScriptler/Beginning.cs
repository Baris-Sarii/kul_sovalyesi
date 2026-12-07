using Unity.VisualScripting;
using UnityEngine;

public class Beginning : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

        //Function
        void GoreviniYap()
        {
            print("Corendon stajim baslayacak.");
            print("Gorusme guzel gececek.");
            print("Guzel ve ogretiçi bir calisma ortamım olacak.");
            print("Sigorta ve izin alma konusunda sorun cikmayacak.");
        }
        //GoreviniYap();
        //GoreviniYap();
        //GoreviniYap();

        void KareAlma(int karesiAlinacakSayi)
        {
            int karesiAlinmisHali = karesiAlinacakSayi * karesiAlinacakSayi;
            print("Sonuc " + karesiAlinmisHali);
        }

        void YuzdelikAl(float yuzdesiAlinacakSayi, float yuzdelikOrani)
        {
            float katsayi = yuzdelikOrani / 100f;
            float yuzdesiAlinmisHali = yuzdesiAlinacakSayi * katsayi;
            print("Sonuc  " + yuzdesiAlinmisHali);

        }

        void Sergileyici()
        {
            float carpim = BesleCarpici(4);
            print("Sonuc" + carpim);
        }

        float BesleCarpici(float carpilacaksayi)
        {
            float sonuc = carpilacaksayi * 5f;
            return sonuc; // return'den sonra fonk sonlanır.
        }

        void IcecekBufesi()
        {
            string meyveSuyu1 = MeyveSuyuYapici("karpuz");
            string meyveSuyu2 = MeyveSuyuYapici("kiraz");

            print("Bu büfede bu gün " + meyveSuyu1 + " ve " + meyveSuyu2 + " yapildi.");
        }

        string MeyveSuyuYapici(string meyve)
        {
            string Meyvesuyu = meyve + " suyu";
            return Meyvesuyu;
        }

        //print("Merhaba");
        //GoreviniYap();
        //KareAlma(5);
        //YuzdelikAl(300, 50);
        //IcecekBufesi();

        void WhileSayaci()
        {
            int sayac = 0;
            while (sayac < 20)
            {
                print(sayac);
                sayac++;

            }

        }

        //WhileSayaci();
       
        void DoWhile()
        {
            int sayac = 0;
            do
            {
                print("DoWhile " + sayac);
                sayac++;


            } while (sayac < 15);

        }


        //DoWhile();
        

        void Saydirac(int durmaNoktasi)
        {
            for (int i = 0; i<durmaNoktasi; i++)
            {
                //if (i%5 == 0)
                //{
                    //print("5'in katına denk geldi.");
                    //continue;
                //}
                //print(i);

                if(i == durmaNoktasi)
                {
                    print("Durma noktasina geldi.");
                    break;
                }

            }
        }

        //Recursive Functions

        int RevursiveSayac(int mevcutsayi, int hedefsayi)
        {
            if(mevcutsayi == hedefsayi)
            {
                return mevcutsayi;
            }
            print(mevcutsayi);
            mevcutsayi++;
            return RevursiveSayac(mevcutsayi, hedefsayi);
        }






    }

}







