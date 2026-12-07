using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

public class AlgorithmExercise : MonoBehaviour
{
    
    void Start()
    {
     
         //Soru 1: Bilgisayarn random ureteceği sayiyi tahmin etme oyunu yap.
         // Random sayi uretmek için Random.Range() metodunu kullan.

        void SayiTahmini(int sayi)
        {
            int randomsayi = Random.Range(0, sayi+1);
            if(sayi ==randomsayi)
            {
                print("Doğru tahmin ettin");
            }
            else if (sayi != randomsayi)
            {
                print("Yanlış tahmin ettin.");
            }
        }
        //SayiTahmini(7);

        //Soru 2: Verilen string'i tersten yazdiran bir fonksiyon yaz.

        void ReverseString(string word)
        {
            string reverseword = new string(word.Reverse().ToArray());

            print(reverseword);
        }


        //ReverseString("Baris");

        void TerstenYazici(string kelime)
        {
            string terskelime = "";
            //baris
            for(int i=kelime.Length; i>0; i--)
            {
                terskelime += kelime[i-1];


            }
            print(terskelime);
        }

        //TerstenYazici("baris");

        // Soru 3: Bir metot oluşturun string bir input alsin.
        //Bu inputun en az 4 kelimeden oluşan bir cümle olduğunu biliyoruz.
        // Metodumuz bu inputun kelimlerin saayrak bir dictionarye kaydetsin.
        //(Ornek: "Emre gel dijital oyun yapalim" => {{1: "Emre"}}, {2, "gel"},
        //{3,"dijital"}, {4, "oyun"}, {5,"yapalim"} şeklinde olacak.

        void CümleSözlük(string cümle)
        {
            Dictionary<int, string> kelimeler = new Dictionary<int, string>();
            string kelimeKaydedici = "";
            int kelimeSayac = 1;

            foreach(char karekter in cümle)
            {
                if (karekter == ' ')
                {
                    kelimeler.Add(kelimeSayac, kelimeKaydedici);
                    kelimeKaydedici = "";
                    kelimeSayac++;
                }
                else { kelimeKaydedici += karekter; }

            }
            kelimeler.Add(kelimeSayac, kelimeKaydedici);
            foreach(int anahatar in kelimeler.Keys)
            {
                print("Şu an ki anahtar: " + anahatar + " değeri: " + kelimeler[anahatar]);
            }
            //print(kelimeKaydedici);


        }


        //CümleSözlük("Baris oyun geliştirme öğren.");
        
        // Soru 4: Bir metot oluşturun, bu metot bir stringi input alsin
        // ve aldiği inputun bir palindrom olup olmadiğini kontrol etsin.
        // (Plaindrom örneği: "adanada")

        void Palindrom(string kelime)
        {
            string terskelime = new string(kelime.Reverse().ToArray());
            if (kelime == terskelime)
            {
                print("Bu kelime bir palindromdur.");
            }
            else {print("Bu kelime bir palindrom değildir.");}
        }

        //Palindrom("adanada");

        // Soru 5: Bir metot oluştur ve bu metot bir string input alsin
        // ve aldiği inputun içinde hagi harften kaç tane olduğu bilgisini 
        // bir dictionaryde toplasın ve en son hangş harften kac tane var print etsin
        // Ornek: "Emre" => "e":2, "m":1 gibi

        void HarfSayaci(string kelime)
        {
            Dictionary<char, int> harfsayisi = new Dictionary<char, int>();

            foreach (char harf in kelime)
            {
                if (!harfsayisi.ContainsKey(harf))
                {
                    harfsayisi.Add(harf, 0);
                }
                harfsayisi[harf]++;
            }
            foreach(char anahtar in harfsayisi.Keys)
            {
                print(anahtar + "," + harfsayisi[anahtar]);

            }

        }

        //HarfSayaci("emre");

        // Soru 6: Bir metot oluştur bu metot bir int input alsin
        // aldiği bi inputun bir asal sayi olup olmadığını kontrol etsin
        // ve sonucu ekrana yazdirsin.

        void AsaySayiBulucu(int sayi)
        {
            for(int i = 2; i <sayi; i++)
            {
                if (sayi % i == 0)
                {
                    print(sayi + " " + i + "'ye tam bölündü, yani asal değil");
                    return;
                }
            }
            print(sayi + "bir asal sayidir.");

        }
        
        //AsaySayiBulucu(9);

        // Soru 7: Bir metot oluşturun ve bu metot bir integer değer alsin
        // aldiği bu deperin basamaklarin sayi değerini topalyip toplamı print etsin
        // Örnek: 56812 =>

        void BasamakToplayici(int sayi)
        {
            string stringSayi = sayi.ToString();
            int toplam = 0;

            foreach(char harf in stringSayi)
            {
                string stringHarf = harf.ToString();
                int intHarf = int.Parse(stringHarf);
                toplam += intHarf;

            }
            print(toplam);
        }
        // BasamakToplayici(123456)


        // Soru 8: Bir metot oluşturun ve bu metot iki tane string değer alsin
        // Bu metot kendisine verilen birinci stringin icersinde ikinci stringi
        // bulursa "1. Stringin içerisinde 2. string yer almaktadir" yazdirsin.
        // Ornek: "buzdolabi", "dolap" => "1. Stringin icerisinde 2. string yer almaktadir"


        void StringArayici(string birinciString, string ikinciString)
        {
            string kayit = "";
            foreach(char harf in birinciString)
            {
                string stringharf = harf.ToString();
                kayit += stringharf;
                if(kayit.Contains(ikinciString))
                {
                    print("Birinci string, ikinci stringi içeriyor. ");
                    break;
                }
            }

        }

        //StringArayici("buzdolabi", "dolabi");

        // Soru 9: Bir metot oluşturun ve bu metot iki tane string array alsin.
        // Bu metot içinde yeni bir array olustursun ve kendisine verilen iki input 
        // arrayin oratak elemanlarini bu yeni arrayde toplayip, en son ortak elemanlari 
        // print etsin.

        void OrtakElemanBulucu(string[] array1, string[] array2)
        {
            List<string> ortakDegerler = new List<string>();
            foreach(string str in array1)
            {
                foreach(string str2 in array2)
                {
                    if (str == str2)
                    {
                        ortakDegerler.Add(str);
                    }

                }
            }
            foreach(string ortakDeger in ortakDegerler)
            {

                print(ortakDeger);

            }
        }

        //OrtakElemanBulucu(new string[5] { "E", "a", "b", "t", "j" }, new string[9] { "h", "t", "e", "E", "a",
                                                                                    //"a","a","a","a"});
        
        // Soru 10: Bir metot oluşturun ve bu metot bir int array input olarak alsin
        // alinan bu ineteger arrayin içerisindeki en buyuk eleman bulunsun ve print edilsin.

        void EnBuyukElemanBulucu(int[] sayiarray)
        {
            int buyuksayi = 0;
            foreach(int sayi in sayiarray)
            {
                if(sayi >buyuksayi)
                {
                    buyuksayi = sayi;

                }
            }
            print("En büyük eleman: " + buyuksayi);
        }

        //EnBuyukElemanBulucu(new int[] { 1, 2, 3, 4, 5, 6 });


        // Soru 11: Bir metot oluşturun ve adina HesapMakinesi diyin.
        // Hesap makinesi 2 float input ve 1 tane string input alsin.
        // String input'un "+", "-", "*", "/" isaretlerinden biri olduğunu biliyoruz.
        // HesapMakinesi verilen isaretin cinsine göre 2 float arasinde uygun
        // matematiksel işlemi yapsin ve sonucu return etsin.

                                
        void HesapMakinesi(float sayi1, float sayi2, string stinput)
        {
            // 1. Yöntem:
            /*float sonuc = 0;
            if(stinput == "+")
            {
                sonuc = sayi1 + sayi1;
            }
            else if(stinput =="-")
            {
                sonuc == sayi1 - sayi2;
            }
            else if(stinput == "*")
            {
                sonuc == sayi1 * sayi2;
            }
            else if(stinput == "/")
            {
                sonuc == sayi1 / sayi2;
            }
            return sonuc;*/


            // 2. Yöntem (switch case):
            float sonuc = 0;
            switch (stinput)
            {
                case "+":
                    sonuc = sayi1 + sayi2;
                    break;
                case "-":
                    sonuc = sayi1 - sayi2;
                    break;
                case "*":
                    sonuc = sayi1 * sayi2;
                    break;
                case "/":
                    sonuc = sayi1 / sayi2;
                    break;
                default:
                    break;
            }
        }


            // Soru 12: Bir metot oluşturun ve bu metot bir integer array input olrak alsin.
            // Metot bu arrayin kucukten buyuğe doğru sirali olup olmadığını kontrol etsin
            // ve siraliyse bunu print ederek belirtsin.

            void ArraySiraKontrolcusu(int[] array1)
            {
                int[] siraliArray = new int[array1.Length];
                Array.Copy(array1, siraliArray, array1.Length);

                Array.Sort(array1);

                for(int i = 0; i< array1.Length; i++)
                {
                    if (array1[i] != siraliArray[i])
                    {
                        print("Array sirali değil. ");
                        return;
                    }
                }
                print("Array siralidir. ");
            }

            //ArraySiraKontrolcusu(new int[4] {1,3,2,4});

            // Soru 13: Bir metot oluşturun ve bu metot bir string list input alsin
            // Metot bu listedeki tekrar eden elemanlarin tekrar edenlerini silsin
            // Ornek: ["e", "1", "a", "ada", "e", "2", "1", => ["e", "1", "a", "ada,"2"]

            string[] TekrarSilici(string[] dumduzArray)
            {
                List<string> ulasilanElemanlar = new List<string>();

                foreach(string eleman in dumduzArray)
                {
                    if(!ulasilanElemanlar.Contains(eleman))
                    {
                        ulasilanElemanlar.Add(eleman);
                    }

                }
                string[] sonucArrayi = new string[ulasilanElemanlar.Count];
                for(int i = 0; i<ulasilanElemanlar.Count; i++)
                {
                    sonucArrayi[i] = ulasilanElemanlar[i];
                }
                return sonucArrayi;

            }
            //foreach (string str in TekrarSilici(new string[7] { "e", "1", "a", "ada", "e", "2", "1" }))
            //{
            //print(str);
            //}


            // Soru 14: Bir metot yazin ve bu metot bir dictionary deger alsin.
            // Bu dict de key isim olsun, value ise int tipinde bir liste olsun.
            // Bu listenin de index 0'ındaki değer yasi, index 1'deki değer de kiloyu temsil etsin.
            // Metodumuz 65 yasin üstünde ve 120 kilodan ağır olanlari check-up'a yonlendirsin.
            // Diğerlerini restorana göndersin.

            Dictionary<string, List<int>> kullanicilar = new Dictionary<string, List<int>>()
            { { "Emre", new List<int>() { 50, 100}}, {"Ahmet", new List<int>() { 60, 80 }},
              { "Salih", new List<int>() {20, 70}}, {"Elçin", new List<int>() { 70, 140 }},
              { "Baris", new List<int>() { 80, 126}}, { "Süheyla", new List<int>() { 90, 130 }}
            };
            
            void ChekupOrResturant(Dictionary<string, List<int>> kullanicilarListesi)
            {
                List<string> checkup = new List<string>();
                List<string> restaurant = new List<string>();

                foreach (KeyValuePair<string, List<int>> kayit in kullanicilarListesi)
                {
                    string key = kayit.Key;
                    int age = kayit.Value[0];
                    int weight = kayit.Value[1];
                    
                    if(age>65 && weight>120)
                    {
                        print("Check-up yaptırmalısın.");
                        checkup.Add(key);
                        
                    }
                    else
                    {
                        print("Restoranta gitmelisin.");
                        restaurant.Add(key);
                    }
                }
                
            }
                
            //ChekupOrResturant(kullanicilar);


            // Soru 15: Bir metot yazin bu metodun adi sansur olsun . Bu metot iki tane string input alsin.
            // Bu metot  eğer birinci inputun içerisinde ikinci input  varsa ikinci inputu yildizlayacak.
            // Ornek: "En pahali olani aldi", "olani" = "En pahali ***** aldi şeklinde.

            string Sansurleyici( string sentence, string word)
            {

                List<string> kelimelistesi = new List<string>();
                string kelimekaydedici = "";
                foreach(char harf in sentence)
                {
                    if (harf == ' ')
                    {
                        if(kelimekaydedici !=word)
                        {
                            kelimelistesi.Add(kelimekaydedici);
                            kelimekaydedici = "";
                        }
                        else
                        {
                            string sansurKelimesi = "";
                            foreach(char harf2 in word)
                            {
                                sansurKelimesi += "*";
                            }
                            kelimelistesi.Add(sansurKelimesi);
                            kelimekaydedici = "";
                    }
                        

                    }
                    else
                    {
                        kelimekaydedici += harf;
                    }
                }
                if (kelimekaydedici != word)
                {
                    kelimelistesi.Add(kelimekaydedici);
                    kelimekaydedici = "";
                }
                else
                {
                    string sansurKelimesi = "";
                    foreach (char harf2 in word)
                    {
                        sansurKelimesi += "*";
                    }
                    kelimelistesi.Add(sansurKelimesi);
                }
                string yeniCumle = "";
                for(int i =0; i< kelimelistesi.Count; i++)
                {
                    if(i!= kelimelistesi.Count-1)
                    {
                        yeniCumle += (kelimelistesi[i] + " ");
                    }
                    else
                    {
                        yeniCumle += (kelimelistesi[i]);

                    }
                }
                return yeniCumle;

            }
            print(Sansurleyici("En pahali olani aldi", "olani"));

        
    }
}
