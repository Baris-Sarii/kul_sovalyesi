using UnityEngine;

public class Loops : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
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
            for (int i = 0; i < sayi; i++)
            {
                if (i % 2 == 0)
                {
                    print(i);
                }

            }
        }

        //CiftSayi(21);


        void  SifiraDogru(int baslangicSayisi)
        { 
            for(int i = baslangicSayisi; i>0; i--)
            {
                print(i);
            }
        
        
        }

        //SifiraDogru(15);


        void Carpim(int carpimsayisi)
        {
            for (int i = 1; i < 11; i++)
            {
                print(i * carpimsayisi);            
            
            }

        
        }

        //Carpim(5);

        void Carpim2()
        {
            for (int i = 1; i < 11; i++)
            {
                for (int j = 1; j < 10; j++)
                {
                    print(i+ " * " + j + ":" + (i * j));                
                }


            }
        }

        //Carpim2();


        void HarfBirlestirme(string kelime)
        {
            string kayit = "";
            for (int i = 0; i < kelime.Length; i++)
            {
                kayit += kelime[i];
                print(kayit);

            }
        }

        //HarfBirlestirme("Baris");

        void HarfGezici()
        {
            string isim = "Elçin";
            int sayac = 0;
            foreach (char c in isim)
            {
                print("Sayaç" +" "+ sayac +" "+ "Karekter " + c);
            }
        }
        
        //HarfGezici();


        //Bir metot olsun küçük harfleri barındıran bir kelime alsın onu büyük olarak print etsin
        void BuyukHarfYazici(string word)
        {
            string kucukkelime = word.ToLower();
            string kayit = "";
            foreach (char harf in kucukkelime)
            {
                string _harf = harf.ToString();
                kayit += _harf.ToUpper();

            }

            print(kayit);

        }

        //BuyukHarfYazici("Elçin");



        void IndexYazici(string kelime)
        {
            int sayac = 0;
            foreach(char harf in kelime)
            {
                string _harf = harf.ToString();
                sayac++;
                print(_harf + " index'i " + sayac);

            }

        }

        //IndexYazici("Baris");

        void InputBirlestirme(string kelime1, string kelime2)
        {

            string kayit = "";
            int sayac = 0;
            if(kelime1.Length == kelime2.Length)
            {
                foreach(char harf in kelime1)
                {
                    kayit += harf;
                    kayit += kelime2[sayac];
                    sayac++;
                }
                print(kayit);
                
            }
            else
            {
                print("Kelimelerin uzunlukları eşit değil.");
            }
        }

        //InputBirlestirme("Elçin", "Elif");

        void SifreGizleme(string password)
        {
            string kayit = "";

            foreach(char harf in password)
            {
                string _harf = harf.ToString();
                kayit += "*";

            }
            print(kayit);
        }


       











    }

    


}   
