using UnityEngine;

public class WhileExercise : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        void PrintInput(int sayi)
        {
            while(sayi<23)
            {
                print(sayi);
                sayi++;


            }
        }

        void KuvvetYazdirici()
        {
            int sayac = 2;
            while(sayac<550)
            {
             
                print(sayac);
                sayac *= 2;

            }

        }


        //3,Baris
        void KismiMetinYazici(int uzunluk, string metin)
        {
            int sayac = 0;
            string kayit = "";
            while(sayac<uzunluk)
            {
                kayit += metin[sayac];
                sayac++;

            }

        }


        void SayiYadirici(int sayi1, int sayi2)
        {

            int sayac = sayi1;
            do
            {
                print(sayac);
                sayi1++;


            } while (sayi1 < sayi2 + 1);

        }















    }

    
}
