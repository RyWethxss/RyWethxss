# Süzül 3 geliştirici rehberi

Süzül ile başka bir oynatıcıyı bağlamanın en kısa yolu iki yerel veri dosyasıdır. Oynatıcı konumunu **now-playing.json** içine, söz kayıtlarını seçtiğin arşiv klasörüne yaz. Bu dosya biçimleri dil bağımsızdır. C#, Python veya Node.js ile kullanılabilir. Bir eklenti klasörüne kod bırakmak hiçbir programı otomatik olarak çalıştırmaz.

## Örneği çalıştırma

1. Paketi bir klasöre çıkar. Suzul.exe dosyasını aç. Kaynak paketinde önce PowerShell üzerinden `.\Build.ps1` çalıştır.
2. Ctrl + Shift + F10 ile **Oynatıcı** sekmesini aç. Söz klasörü olarak paketteki **examples** klasörünü göster. Kaynak olarak **Dosya • now-playing.json** seç ve **Uygula**'ya bas. Paneli kapat.
3. Node.js 24 kurulu bir terminalde paket kökünden `node examples/demo.mjs` çalıştır. 12 saniye boyunca örnek bir parça zaman çizelgesi yayınlanır. Ses çalınmaz. Bu demo varsayılan bağlantı dosyasını kullanır. Başka bir dosya sağlayıcısı aynı anda çalışmamalı.
4. Testten sonra önceki oynatıcını ve arşiv klasörünü tekrar seç. Spotify’a dönmek için kaynak olarak Spotify’ı seçip uygula.

## Oynatıcı bağlantısı

Süzül `%LOCALAPPDATA%\Suzul\now-playing.json` dosyasını yaklaşık 350 ms aralıklarla okur. Dosyayı en az saniyede bir ve parça değişikliği, ileri sarma, hız değişikliği veya duraklatma anlarında yenile. Önce aynı klasörde geçici dosya yazıp tek işlemle değiştir. Son güncellemeden 6 saniye sonra Süzül oturumu kapalı sayar. Konum dosyanın son yazım anına aittir. Zamanı oynatıcı konumuna ikinci kez ekleme.

```json
{
  "artist": "Süzül",
  "title": "Gece Yolculuğu",
  "album": "Örnek",
  "playing": true,
  "position": 2.45,
  "duration": 12,
  "rate": 1,
  "level": 0.62
}
```

- Başlık gereklidir. Sanatçı ve albüm eşleştirme doğruluğunu artırır.
- Zamanlar saniye cinsindedir. Bilinmeyen süre için 0, normal hız için 1 kullan. Hız 0'dan büyük ve en fazla 5 olmalı.
- İsteğe bağlı level değeri 0 ile 1 arasında anlık ses şiddetidir. Verilmezse örnek hareket kullanılır.
- `examples/player.mjs` doğrudan içe aktarılabilen bir publish fonksiyonu içerir. SUZUL_HOME ortam değişkeni yalnızca bu örneğin yazacağı yeri değiştirmek içindir. Masaüstü uygulaması kendi standart konumunu okur.

```js
import { publish } from './examples/player.mjs'
publish({artist:'Süzül', title:'Gece Yolculuğu', album:'Örnek',
         position:2.45, duration:12, playing:true})
```

Geliştirici sekmesindeki dosya yolu kopyalanabilir. Ağ dinleyicisi, parola veya API anahtarı gerekmez.

## Söz sağlayıcısı yazma

Yerel dosyalar UTF-8 olmalı. Arşiv klasörünün en üst dizini taranır. Dosya başına en fazla 16 MiB okunur. Yeni bir klasör seçerken yalnızca arşive ait dosyaların olduğu bir dizin kullan. Dosyaları bir parça başlatmadan önce hazırla. Parça çalarken değişiklik yaparsan **Sözleri yeniden oku** düğmesini kullan.

- **LRC** için `Sanatçı - Parça.lrc` adını veya `[ar:Sanatçı]` ve `[ti:Parça]` etiketlerini kullan. Zaman damgaları `[01:24.50]` biçimindedir. Boş zaman etiketleri müzik arasını belirtir.
- **JSON** için tek şarkı nesnesi, nesne dizisi veya tracks dizisi olan bir nesne kabul edilir. Başlık ve sanatçı, baştaki ve sondaki boşluklar ve harf büyüklüğü göz ardı edilerek karşılaştırılır. Sanatçısız kayıtlarda yalnızca başlık eşleşir. Albüm belirtilirse o da eşleşmelidir. Bir kayıt ya lrc metni ya da lines dizisi taşımalıdır.
- **lines** içinde time, end ve words/ends alanları parçanın başından itibaren saniyedir. Noktalı sayı kullan. Kelimeler boşlukla ayrılır. Her kelime için bir başlangıç gerekir. Bitişler isteğe bağlıdır. Tutarsız zamanlar veya sözcük sayısı eşleşmezse ilgili satır bir bütün olarak gösterilebilir.
- Süzül editörü sanatçı ve başlıktan türetilmiş kimlikle bir `.suzul.json` dosyası yazar. Aynı sanatçı ve başlık için bu dosya önceliklidir. Aynı parçaya ait farklı albüm kayıtlarını ayrı ayrı yönetmek için albüm alanı olan bir katalog kullan. Yedekler .bak uzantılıdır.

```json
{
  "artist": "Süzül",
  "title": "Gece Yolculuğu",
  "lines": [
    {"time":1.2,"end":4.2,"text":"Yıldızlar usulca süzülür",
     "words":[1.2,1.86,2.64],"ends":[1.75,2.5,4.14]},
    {"time":4.2,"end":7.1,"text":"Gökyüzü bir adım ötede"}
  ]
}
```

## SQLite örneği

`examples/ornek.db` örnek kayıtlarla hazırdır. Özel veritabanı oluşturmak için Node.js 24 ile şu komutları paket kökünden kullan. Ek paket kurulumu gerekmez.

```powershell
node examples/sqlite.mjs init kendi.db
node examples/sqlite.mjs export kendi.db yayin/sozler.json
```

İlk komut yeni bir SQLite dosyası oluşturur ve iki örnek ekler. İkincisi JSON üretir. **Oynatıcı** sekmesinde arşiv olarak yayin klasörünü seç. Süzül JSON çıktısını okur. Veritabanındaki değişiklikler için tekrar dışa aktar. Örnek betik mevcut çıkış dosyasının üzerine yazmaz. Önceki çıktıyı arşiv dışına yedekleyip yeniden aktarabilirsin.

`node examples/sqlite.mjs import kendi.db yeni-kayitlar.json` ile yeni kayıtlar eklenir. Sanatçı, başlık ve albüm üçlüsü benzersiz olmalıdır. Tekrarlı kayıt işlem grubunu geri alır. Kendi servisinin aynı JSON biçimini üretmesi yeterlidir.

## Görünüm ve kaynak kodu

Tipografi sekmesinden bir stili dışa aktararak tam ayar listesini edin. `examples/Gece-Stili.json` bir örnektir. FontMode alanı 0 için otomatik, 1 için sabit, 2 için havuz seçer. FontPool içinde kurulu yazı tipi adları noktalı virgülle ayrılır. Yeni stil içe aktarılınca belirtilmeyen alanlarda varsayılanlar kullanılır. Dosyalar kullanıcı adı veya yazı tipi dosyası içermez.

| Dosya | Görev |
| --- | --- |
| App.cs ve Controller.cs | Oynatma takibi, satır geçişleri, katmanlar ve kısayollar |
| Lyrics.cs | Windows medya oturumları, LRCLIB, zaman doğrulama |
| Engine.cs | JSON oynatıcı bağlantısı, arşiv ve dosya biçimleri |
| TypeStyles.cs, Prefs.cs ve Mood.cs | Yazı tipi seçimi, kişisel stiller ve renk seçimi |
| Stage.cs ve Meter.cs | WPF çizimi ve Spotify ses seviyesi |
| Panel.xaml, Panel.cs ve Workshop.cs | Ayarlar ve söz düzenleyici |
| Sync.cs | Şarkı bazlı zamanlama |

Kaynak paketinde derleme için `.\Build.ps1`, testler için `.\RunTests.ps1` kullan. Yeni bir oynatıcıyı doğrudan koda eklemek için Playback.Read içinde bir Song döndür. Arşiv kaynağı için Library.Find yönteminin döndürdüğü zaman sıralı Line dizisini örnek al. Uzak sağlayıcı ekleyeceksen kullanıcının çevrimiçi arama seçimine ve iptal sinyallerine uy.

