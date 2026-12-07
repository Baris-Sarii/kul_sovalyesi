using UnityEngine;

public class IfExercise : MonoBehaviour
{
    
    void Start()
    {

        bool TekmiCiftmi(int sayi)
        {
            bool isOdd;
            if (sayi%2==0)
            {
                isOdd = false;
                print("Çift Sayi");

            }
            else
            {
                isOdd = true;
                print("Tek Sayi");
            }
            return isOdd;
        }

        //print(TekmiCiftmi(7));
        //print(TekmiCiftmi(12));

        void TekmiCiftmiSifiraDogru(int sayi)
        {
            while(sayi>0)
            {
                print("Sayi: " + sayi + " tek sayi midir ? Cevap: " + TekmiCiftmi(sayi));
                sayi--;
            }
        }

         void SekilCizici()
        {
            for(int i =1; i<7; i++)
            {
                string kayit = "";
                for(int j =0; j<i; j++)
                {
                    kayit += "-";
                }
                print(kayit);
            }
            for(int i2=5; i2>0; i2--)
            {
                string kayit2 = "";

                for(int j2=i2; j2>0; j2--)
                {
                    kayit2 += "-";
                }
                print(kayit2);
            }
        }

        //SekilCizici();

        void SolaOkCizici()
        {

            for (int i = 1; i < 7; i++)
            {
                string satir = "";
                int boslukSayisi = 6-i;
                for(int j =0; j<boslukSayisi; j++)
                {
                    satir += " ";

                }
                for (int j2 = 0; j2 < i; j2++)
                {
                    satir += "-";
                }
                print(satir);
            }
            for (int i2 = 5; i2 > 0; i2--)
            {
                string satir2 = "";
                int boslukSayisi2 = 6 - i2;
                for(int t =0; t<boslukSayisi2; t++)
                {
                    satir2 += " ";
                }
                for (int t2 = 0; t2 < i2; t2++)
                {
                    satir2 += "-";           
                
                
                }
                print(satir2);
            }
        }

        //SolaOkCizici();

        void FizzBuzz()
        {
            for(int i=0; i<100; i++)
            {
                if (i % 3 == 0 && i % 5 == 0)
                {
                    print("Sayi: " + i + " FizzBuzz");
                }
                else if (i % 3 == 0)
                {
                    print("Sayi: " + i + " Fizz");
                }
                else if (i % 5 == 0)
                {
                    print("Sayi: " + i + " Buzz");
                }
            }
        }


        void FaktoriyelBulucu(int sayi)
        {
            int faktoriyel = 1;

            for (int i=1; i<sayi+1; i++)
            {
                faktoriyel *= i;

            }
            if (faktoriyel < 100)
            {
                print(sayi + " Sayısının faktöriyeli 100'den küçük " + "Faktöriyel Sonucu: " + faktoriyel);
            }
            else if (faktoriyel > 100)
            {
                print(sayi + " Sayısının faktöriyeli  100'den büyük " + "Faktöriyel Sonucu: " + faktoriyel);
            }
            else print(sayi + " Sayısının faktöriyeli 100'e eşit " + "Faktöriyel Sonucu: " + faktoriyel);

        }


        FaktoriyelBulucu(15);






    }





    
}
