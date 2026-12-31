# Patiyüz

Windows 11 için ekranın kenarlarında yaşayan üç ada ve müzikle birlikte çalan bir kedi: DJ Pati.

![Dinleme modunda DJ Pati](gorseller/dinleme-modu.png)

## Neler var

**Sağ ada (Kenar Ada):** İmleci ekranın sağ kenarına götürünce çıkar.
- Seçtiğin alanı Türkçeye çevirir, ekran görüntüsü alır, resimdeki yazıyı kopyalar
- Renk alır, bir alanı ekrana sabitler
- Hızlı not, pano ve ekran görüntüsü geçmişi, zamanlayıcı
- Alet Çantası: video indirme, kesme ve küçültme, GIF, MP3, arka plan silme, PDF araçları, QR kod

**Üst ada:** Çalan müziği gösterir ve sesle birlikte sıvı gibi dalgalanır.

**Alt ada:** Görev çubuğunun yerine geçer. Pencere önizlemesi, ses, Bluetooth ve arka plan uygulamaları içindedir.

**Dinleme modu:** Üst adadaki güneş simgesiyle açılır. Şarkının temposunu bulur; ışıklar, disko topu ve Pati ona göre oynar. Şarkı patlayınca Pati patilerini kaldırıp sallar, iki yanında arabalar drift atar, gökten para yağar. Arada iskeletler koşar, yukarıda iki yavru kedi dans eder. Arkadaki pencerelere tıklamayı engellemez. Yanıp sönen ışıklar içerir, ışığa duyarlıysan açma.

## Kurulum

[Patiyuz.exe](Patiyuz.exe) dosyasını indir ve çift tıkla. Kurulum istemez. **Tekrar çift tıklayınca kapanır** ve Windows'un görev çubuğu geri gelir.

Dosya imzalı olmadığı için Windows ilk açılışta uyarı gösterebilir. İstersen kaynaktan kendin derle, Windows'un kendi derleyicisi yeter:

```powershell
powershell -ExecutionPolicy Bypass -File "Kenar Ada\kaynak\derle.ps1"
```

`KenarAda.exe`, `AletCantasi.exe` ve `MP3Indirici.exe` dosyaları `Kenar Ada` klasöründe oluşur.

Alet Çantası ve indirme için ayrıca şunlar gerekir: Python 3 (`pymupdf`, `pillow`, `numpy`, `onnxruntime`, `yt-dlp`), ffmpeg ve Node.js. Word, Excel ve PowerPoint dosyalarını çevirmek için Microsoft Office kurulu olmalı. Arka plan silme, `Belgeler\Kenar Ada\modeller\isnet-general-use.onnx` model dosyasını arar.

Yalnızca bir bilgisayarda, Windows 11'de denendi.

## Bilmen gerekenler

- Çeviri için seçtiğin alandaki yazı Google Çeviri'ye gönderilir.
- Dinleme modu hoparlöre giden sesi anlık çözümler, kaydetmez.
- Alt ada açıkken Windows'un görev çubuğunu gizler; ayarlardan kapatılabilir.
- Yalnızca indirme hakkın olan videoları indir.

## Katkı

Depoya yalnızca sahibi yazabilir. Değişiklik önermek için depoyu çatallayıp pull request aç.

## Lisans

Kod [MIT](LICENSE) lisanslıdır. Pati'nin fotoğrafları bu lisansın dışındadır, hakları proje sahibine aittir. Diğer görseller de MIT kapsamında değildir, kaynakları [KAYNAKLAR.txt](Kenar%20Ada/kaynak/dj/KAYNAKLAR.txt) dosyasındadır.