![Süzül 3 • Şarkı sözleri masaüstünde](media/kapak.png)

# Süzül 3 • Windows 11 için beta

**[Windows için indir · Suzul-3.zip](https://github.com/RyWethxss/RyWethxss/raw/refs/heads/suzul/downloads/Suzul-3.zip)**　·　[Canlı demo ve stil ayarları](https://suzul.wethxss.chatgpt.site)　·　[SHA-256](downloads/SHA256SUMS.txt)　·　[Geliştirici rehberi](GELISTIRICI.md)

Bir şarkının sözlerini okumak için açık pencereni değiştirme. **Süzül**, müzikle birlikte ilerleyen sözleri ekranında istediğin yere yerleştirir. Yazının altındaki düğmeye tıklayabilirsin. İstersen fare yaklaşınca sözler gizlenir.

![Sözlerin Süzül ile satır satır ilerleyişi](media/sozler.gif)

*Örnek sözlerle hazırlanmış bir gösterim. Manzara tanıtıma ait. Süzül, masaüstü arka planını değiştirmez.*

## İlk şarkını aç

1. Yukarıdaki bağlantıdan **Suzul-3.zip** paketini indir.
2. ZIP’i bir klasöre çıkar. Paketteki **Suzul.exe** dosyasını aç. Bu beta dijital imza taşımıyor. Windows uyarı gösterebilir. Dosyanın kaynağını ve downloads klasöründeki SHA-256 değerini kontrol et.
3. Spotify masaüstü uygulamasında bir parça çal. Sözler, ilk satırın kayıtlı zamanında görünür. Yalnızca görünümü denemek için **Ctrl + Shift + F10 → Ekranda dene** yolunu kullan.

| Kısayol | İşlev |
| --- | --- |
| Ctrl + Shift + F10 | Ayar panelini açar |
| Ctrl + Shift + F9 | Sözleri gizler veya gösterir |
| Ctrl + Shift + F7 | Bu şarkıdaki sözleri 0,2 saniye geciktirir |
| Ctrl + Shift + F8 | Bu şarkıdaki sözleri 0,2 saniye öne alır |

Saatin yanındaki yeşil yıldız simgesine sağ tıklayarak da menüyü açabilirsin.

## Bir şarkıya kendi imzanı at

![Süzül tipografi paneli](media/tipografi.png)

- **Bir şarkıda ince italik, diğerinde kalın düz yazı.** Tipografi sekmesinde font havuzunu oluştur. Yalnızca o şarkının görünümünü değiştirmek için önce **Bu parçaya sabitle** düğmesine bas. Seçimlerini JSON dosyası olarak paylaşabilirsin.
- **Sıradaki satırı uzakta gör.** Söylenme zamanı yaklaştıkça yazı büyür. Girişlerde ve belirgin müzik aralarında bu önizleme kapalıdır.
- **Eksik sözleri kendin ekle.** Söz arşivinde kendi metnini yaz. İlk satırı seç, şarkıyı dinlerken satır başladığında **Zaman ekle** düğmesine bas. Sonra **Arşive kaydet**.
- **Başka bir oynatıcı dene.** Windows’a medya bilgisi gönderen uygulamalar için Oynatıcı sekmesinden etkin oturumu seç. Geliştiriciler kendi oynatıcılarını JSON ile bağlayabilir. Örnekler ve geliştirici rehberi indirme paketinde.

## Neler bekleyebilirsin?

Windows 11 x64 üzerinde Spotify masaüstü ve örnek JSON bağlantısıyla denendi. Diğer uygulamalarda sonuç, oynatıcının Windows’a ilettiği bilgilere bağlı. Süzül birincil ekranda çalışır. Bazı özel tam ekran oyunlarda görünmeyebilir.

Zamanlı kayıt varsa satırlar müziği izler. Kelime zamanları güvenilir biçimde eşleştiğinde o an söylenen kelime vurgulanır. Bazı kayıtlarda zamanlama yaklaşık olabilir. **Satıra eşle** ile duyduğun satırın başlangıcını işaretleyebilirsin. Zamanlı söz yoksa küçük bir ses dalgası, üç nokta veya boş ekran seçebilirsin.

## Gizlilik

Süzül önce yerel söz arşivine bakar. Spotify için çevrimiçi arama varsayılan olarak açıktır. Eşleşme bulunamazsa şarkı ve sanatçı adı, gerekirse albüm ve süre [LRCLIB](https://lrclib.net/docs) hizmetine gönderilir. Diğer oynatıcılarda çevrimiçi arama ayrı bir tercihtir. Tarayıcıda video başlıkları da sorgulanabilir. Tamamen yerel kullanım için **Oynatıcı → Arşivde yoksa LRCLIB’de ara** seçeneğini kapatıp **Uygula** düğmesine bas.

Mikrofon kullanılmaz. Spotify hesap parolası istenmez. Süzül bağımsız bir Windows uygulamasıdır.

## Bir sorunla mı karşılaştın?

Bu depodaki **Issues** bölümüne oynatıcı adını, sorunun oluştuğu zamanı ve beklediğin davranışı yaz. Senkron sorunuysa şarkı, sanatçı ve yaklaşık saniye farkı yeterli. Ekran görüntüsü gerekiyorsa kişisel bilgilerini kırp.

