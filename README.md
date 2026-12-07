# Kül Şövalyesi

Unity ile yaptığım 2D bir aksiyon platform oyunu. Her koşuda rastgele üretilen bölümlerde ilerliyor, düşman kesiyor, silah topluyorsun. Ölürsen baştan başlıyorsun, ama topladığın ruhlarla kalıcı güçlendirmeler alıyorsun.

Oyun roguelite türünde. Dead Cells gibi oyunlardan esinlendim ama isimler, çizimler ve bölümler bana ait ya da pakette gelen çizimler.

## Oynamak için

Unity kurmadan oynamak için [Releases](https://github.com/Baris-Sarii/kul_sovalyesi/releases) bölümünden son sürümün zip dosyasını indir, bir klasöre çıkar ve `KulSovalyesi.exe`'yi çalıştır (Windows). Kaynaktan çalıştırmak için aşağıdaki "Çalıştırmak için" kısmına bak.

## Amaç

Köyden başlayıp üç bölgeyi geçmek ve en sonda tahtı bekleyen **Kara Şövalye**'yi yenmek.

## Nasıl oynanır

Her bölümün çıkışında bir kapı var. Kapıya varınca bir sonraki bölüme geçiyorsun. Aralardaki "geçit" alanlarında iki kapıdan birini seçerek rotanı belirliyorsun.

- Yolda düşmanları kes, sandık ve vazoları kır, altın topla.
- Silahlar sandıklardan, dükkândan ve düşmanlardan çıkıyor. İki silah ve iki yetenek taşıyabilirsin.
- İki silah yuvan doluyken yeni bir silah alırsan, hangisinin yerine geçeceğini seçiyorsun.
- Çeşmeler can yeniliyor, dükkândan altınla eşya alabilirsin.
- Öldüğünde topladığın ruhlar Ruh Sunağı'nda kalıcı güçlere dönüşüyor.

### Bölgeler

| Aşama | Seçenek 1 | Seçenek 2 |
|---|---|---|
| 1 | Çürüyen Köy | Fener Çarşısı |
| 2 | Batık Mahzenler | Kristal Oyuklar |
| 3 | Kale Surları | Çan Kulesi |
| Son | Taht Salonu (Kara Şövalye) | |

### Silahlar ve yetenekler

Kılıç, hançer, mızrak, çekiç, yay, asa ve kalkan var. Bomba, buz kesesi, okçu kulesi, bıçak yelpazesi ve şifa muskası da yetenek olarak kullanılıyor. Bazıları Ruh Sunağı'ndan açılana kadar çıkmıyor.

## Kontroller

Tuşların hepsi menüden değiştirilebiliyor (ESC → Kontroller).

| Eylem | Tuş |
|---|---|
| Hareket | A / D (ya da yön tuşları) |
| Zıplama | Boşluk |
| Yuvarlanma | Sol Shift |
| Saldırı (1. yuva) | Sol Tık (ya da J) |
| Saldırı (2. yuva) | Sağ Tık (ya da K) |
| Kalkan | F (ya da orta tık) |
| Yetenekler | Q / E |
| İksir | R |
| Etkileşim (kapı, sandık, eşya) | W |
| Harita | Tab / M |
| Duraklat / Menü | ESC / P |

Kalkan tuşunu basılı tutarsan blok yaparsın. Saldırı anında tam zamanında basarsan parry olur ve düşmanı sersemletir.

ESC ile her an oyunu duraklatıp ses ayarlarına, kontrollere, ana menüye ya da çıkışa gidebilirsin.

## Çalıştırmak için

Gereken: Unity **6000.3.11f1** (Unity Hub ile kurulabilir).

1. Repoyu klonla.
2. Unity Hub'dan projeyi aç.
3. `Assets/Roguelite/Scenes/RogueScene` sahnesini aç ve Play'e bas.

Derlenmiş sürüm istersen menüden **Roguelite → Windows Build Al** ile `Builds/KulSovalyesi` klasörüne alabilirsin. Build klasörü repoya dahil değil.

## Proje yapısı

- `Assets/Roguelite/Scripts`: oyunun kodu (oyuncu, düşmanlar, bölüm üretimi, arayüz).
- `Assets/Roguelite/Editor`: kurulum ve build araçları.
- Diğer klasörler: kullandığım hazır çizim paketleri (Cainos köy eşyaları, Miniature Army karakterleri).

## Durum

Üzerinde çalıştığım bir proje, bazı yerler yarım ya da dengesiz olabilir. Hata bulursan issue açabilirsin.
