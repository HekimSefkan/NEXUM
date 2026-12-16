# NEXUM – Yayın Kontrol Listesi

Her Google Play sürümünden önce bu listeyi baştan sona uygula. Komutlar **Windows PowerShell** içindir ve proje kökünden (`C:\Projects\NEXUM`) çalıştırılır. Unity Editor **kapalı** olmalı.

---

## 1. Teknik kontroller

### 1.1 Depo durumu
```powershell
Set-Location "C:\Projects\NEXUM"; git status --short; git log --oneline -5
```
Çalışma ağacı temiz olmalı, yayın alınacak dal `main` ile güncel olmalı.

### 1.2 Doğrulama aracı
```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -nographics -quit -projectPath "C:\Projects\NEXUM" -executeMethod NexumValidation.Run -logFile "C:\Projects\NEXUM\Logs\validate.log" | Out-Null
Select-String -Path "C:\Projects\NEXUM\Logs\validate.log" -Pattern "NEXUM_VALIDATION|error CS" | ForEach-Object { $_.Line }
```
Beklenen: `NEXUM_VALIDATION: OK`, **0 uyarı**, `error CS` yok.

Validator'ın yayınla ilgili kontrolleri: Target API "Automatic" mi, ikon slotları boş mu, versionName/versionCode varsayılan mı, `docs/privacy-policy.html` duruyor mu, atlasa giren dokularda çift sıkıştırma var mı, doku çözünürlüğü kullanıma göre yetersiz mi.

### 1.3 PlayMode testleri
```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -runTests -projectPath "C:\Projects\NEXUM" -testPlatform PlayMode -testResults "C:\Projects\NEXUM\Logs\tests.xml" -logFile "C:\Projects\NEXUM\Logs\tests.log" | Out-Null
Select-String -Path "C:\Projects\NEXUM\Logs\tests.xml" -Pattern 'result="(Passed|Failed)"' | Select-Object -First 1
Set-Location "C:\Projects\NEXUM"; git status --short
```
Hepsi geçmeli. **Not:** PlayMode testi `ProjectSettings.asset` içindeki `runInBackground` değerini 1 yapar; commit etmeden `git restore ProjectSettings/ProjectSettings.asset` ile geri al.

### 1.4 Build ayarları (build öncesi doğrula)
| Ayar | Beklenen |
|---|---|
| Scripting backend | IL2CPP |
| Target architectures | **ARM64** (ARMv7 kapalı) |
| Target API Level | **36** (Automatic değil) |
| Minimum API Level | 22 |
| Scripting define | `DOTWEEN` |
| Development Build | kapalı |
| İkon slotları | Adaptive / Round / Legacy → 18/18 dolu |
| Açılış ekranı | NEXUM logosu ekli (Unity logosu Personal lisansta kalır) |
| Ekran yönü | yalnızca Portrait |
| Paket adı | `com.hekimsefkan.nexum` |

Build scripti bu ayarları çalıştırma anında loglar (`NEXUM_BUILD_SETTINGS` satırı) — build çıktısında doğrula.

### 1.5 Sürüm numarası
Her Play yüklemesinde **versionCode benzersiz ve bir öncekinden büyük** olmalı.

1. Unity → *Edit → Project Settings → Player → Other Settings → Identification*
2. **Version** (versionName): kullanıcıya görünen sürüm, örn. `1.0` → `1.1`
3. **Bundle Version Code** (versionCode): tam sayı, örn. `1` → `2` (her yüklemede mutlaka artır)
4. Aynı versionCode ile ikinci kez yükleme yapılamaz; yanlışlıkla atlanan numaralar sorun değildir.

### 1.6 İmzalı yayın paketi (AAB) — Unity Editor'de

Play'e yüklenecek paket **imzalı olmak zorundadır** ve imzalama şifreleri depoya girmediği için bu adım Editor'de, elle yapılır.

1. Unity'de projeyi aç.
2. *Edit → Project Settings → Player → Publishing Settings*
   - **Custom Keystore** işaretli olmalı (depoda öyle kayıtlı).
   - **Keystore** yolu doğru mu bak: `ProjectSettings` içindeki yol **bu makineye özeldir**; başka bir bilgisayarda çalışıyorsan *Select Keystore* ile kendi dosyanı seç.
   - **Keystore password**, **Alias** ve **Alias password** alanlarını doldur.
   - ⚠️ **Unity'yi her kapatıp açtığında şifreleri yeniden girmen gerekir.** Şifreler ProjectSettings'e yazılmaz; bu bilinçli bir tercihtir (depo herkese açık). Build başarısız olur ya da paket debug anahtarıyla imzalanırsa ilk bakacağın yer burasıdır.
3. *File → Build Settings*
   - Platform: **Android** (gerekiyorsa *Switch Platform*).
   - **Build App Bundle (Google Play)** kutusunu **işaretle**.
   - *Development Build* **işaretli olmamalı**. Bu işaret
     `DEVELOPMENT_BUILD` sembolünü tanımlar ve **geliştirici panelini**
     (`Assets/Scripts/Dev/DevPanel.cs`) pakete sokar — kaydı elle
     ayarlayan bir ekran oyuncunun elinde bulunmamalı. İşaret açık
     kalmışsa `NexumValidation.Run` FAIL verir (`NEXUM_TESTKAPISI`).
4. **Build** düğmesine bas, çıktıyı `Builds` klasörüne **`NEXUM_v1.0.aab`** adıyla kaydet.
5. Cihazda denemek için aynı ekranda *Build App Bundle* kutusunu kaldırıp bir de `Builds/NEXUM_v1.0.apk` al (bu APK yalnızca kendi cihazında test içindir).
6. Doğrula:
   ```powershell
   Get-ChildItem "C:\Projects\NEXUM\Builds\NEXUM_v1.0.*" | Select-Object Name, @{n='MiB';e={[math]::Round($_.Length/1MB,2)}}, LastWriteTime
   ```
   Beklenen büyüklük ~30 MiB.

`Builds/` klasörü git'e girmez; paketleri depoya ekleme.

#### Ölçüm amaçlı (imzasız) build
Yalnızca boyut/rapor ölçmek için, imzalama gerektirmeyen batch build:
```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -nographics -quit -projectPath "C:\Projects\NEXUM" -executeMethod NexumBuild.BuildAndroidApk -logFile "C:\Projects\NEXUM\Logs\build.log" | Out-Null
Select-String -Path "C:\Projects\NEXUM\Logs\build.log" -Pattern "NEXUM_BUILD" | ForEach-Object { $_.Line }
```
Bu paketler **Play'e yüklenmez**; yalnızca ölçüm içindir.

- **İmzalı pakette izin denetimi (3.5):** imzalı APK Editor'de alındıktan sonra *NEXUM → APK Manifest
  İzinlerini Denetle* (ya da `aapt2 dump permissions <apk>`) çalıştırılır; beklenen küme tam olarak
  `VIBRATE`, `POST_NOTIFICATIONS`, `RECEIVE_BOOT_COMPLETED` (+ `<appId>.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`).
  Başka bir izin varsa yayın DURUR. Batch modda imzalı paket alınamadığı için bu denetim 3.5'te yalnızca
  Gradle'ın birleşmiş manifestinde yapıldı (`docs/manifest_3_5.md`).

### 1.7 Cihazda duman testi
- Uygulama açılıyor, açılış logosu görünüyor.
- Launcher ikonu doğru (adaptive maske düzgün kırpıyor).
- Bir bölüm baştan sona oynanıyor; kazanma ve oyun sonu ekranları çalışıyor.
- Ses açma/kapama, ilerleme sıfırlama çalışıyor.
- Profil ekranındaki sayaçlar güncelleniyor.
- **Günlük hatırlatma (3.5):** Android 13+ cihazda ikinci oturumda gerekçe kartı çıkıyor, İZİN VER sistem iznini
  istiyor, reddedilince kendiliğinden bir daha sorulmuyor; Ayarlar → HATIRLATMA anahtarı açılınca yeniden soruyor.
  Bildirim seçilen saatte (birkaç dakika kayabilir) geliyor, günde en fazla 1; bulmaca çözülünce o günün
  bildirimi gelmiyor; cihaz yeniden başlatılınca plan korunuyor; durum çubuğundaki küçük ikon (beyaz erlenmeyer) doğru.
- **Bulmaca PAYLAŞ (3.5):** paylaşım menüsü açılıyor, metin panoya da kopyalanıyor ("Kopyalandı"), metinde cevap yok.
- **Bölüm sonu PAYLAŞ butonu HEDEF API SEVİYESİNDE gerçek cihazda test
  edilecek** — paylaşım menüsü açılıyor mu, görsel doğru mu, hedef
  uygulamaya gidiyor mu? Menü açılmazsa oyun çökmemeli, kart açık kalıp
  "Paylaşım açılamadı" satırını göstermeli.
  > Bu madde neden ayrı: paylaşımı **NativeShare v1.5.5** yapıyor ve paket
  > 10 Mayıs 2026'da **arşivlendi** — Android'in paylaşım/`<queries>`
  > davranışı yeni bir API seviyesinde değişirse **üstten düzeltme
  > gelmeyecek**, düzeltmek bize kalır (MIT, kaynak depoda:
  > `Assets/Plugins/NativeShare`). Ayrıntı: `docs/ASSET_LICENSES.md`.

---

## 2. Google Play Console adımları

### 2.1 İlk sürümde bir kez
- [ ] Geliştirici hesabı doğrulaması tamam.
- [ ] Uygulama oluştur: ad, varsayılan dil, uygulama/oyun ve ücretsiz/ücretli seçimi.
- [ ] **Mağaza ikonu:** `Tools/store/icon_store_512.png` (512×512, 32-bit PNG).
- [ ] **Öne çıkan görsel:** `Tools/store/feature_graphic_1024x500.png` (1024×500).
- [ ] **Ekran görüntüleri:** en az 2, en fazla 8 telefon görüntüsü.
- [ ] Kısa açıklama (en çok 80 karakter) ve tam açıklama.
- [ ] **Gizlilik politikası URL'si:** `https://hekimsefkan.github.io/NEXUM/privacy-policy.html`
- [ ] **Data safety** formu: veri toplanmıyor, paylaşılmıyor (uygulamanın internet izni yok).
  Bildirimler **yerel** (cihazda planlanır, hiçbir veri çıkmaz); izinler yalnızca `VIBRATE`,
  `POST_NOTIFICATIONS`, `RECEIVE_BOOT_COMPLETED` (3.5; kesin alarm izni YOK).
- [ ] İçerik derecelendirme anketi.
- [ ] Hedef kitle ve içerik beyanı.
- [ ] Reklam beyanı: uygulama reklam içermiyor.
- [ ] Uygulama erişimi: giriş gerekmiyor.
- [ ] **İmzalama:** release keystore ile imzalanmış AAB (aşağıdaki uyarıyı oku).
- [ ] Bireysel geliştirici hesabıysa: kapalı test şartı (12 test kullanıcısı / 14 gün) tamam.

### 2.2 Her sürümde
- [ ] versionCode artırıldı (1.5).
- [ ] Yeni `.aab` yüklendi.
- [ ] Sürüm notları (tüm diller için) yazıldı.
- [ ] Test kanalında denendi, sonra üretime yükseltildi.
- [ ] Gizlilik politikası hâlâ doğru mu? (Yeni veri toplayan bir özellik eklendiyse önce politikayı güncelle.)

---

## 3. Keystore uyarısı

> **Release keystore dosyanı ve şifrelerini kaybedersen bu uygulamaya bir daha güncelleme yayınlayamazsın.**
> Google Play, güncellemenin ilk sürümle aynı anahtarla imzalanmasını şart koşar.

- Keystore dosyasını **depoya koyma** (`.gitignore` `*.keystore` ve `*.jks` dosyalarını engeller).
- En az iki ayrı güvenli yerde yedekle (ör. şifreli disk + parola yöneticisi).
- Şifreleri parola yöneticisinde sakla; düz metin dosyada tutma.
- Play App Signing'i açarsan Google imzalama anahtarını saklar; yükleme anahtarı kaybolursa sıfırlama talep edilebilir. Yine de yedek şart.

---

## 4. Ekran görüntüleri

Play en az 2, en fazla 8 telefon ekran görüntüsü ister (kenar 320–3840 px, oran 2:1'i aşmamalı).

**Editor'den almak için:** Game sekmesindeki çözünürlük listesine `+` ile **1080×1920** ekleyip seç, Play'e bas, istediğin ekranı aç ve **NEXUM → Ekran Görüntüsü Al (1080×1920)** komutunu (kısayol `Ctrl+Shift+S`) çalıştır. Görüntü `Tools/store/screenshots/ekran_yyyyAAgg_ssddss.png` olarak kaydedilir (klasör git'te yok sayılır). Komut yalnızca Play modunda çalışır, dosya birkaç kare sonra diske yazılır ve Game view farklı bir çözünürlükteyse konsola uyarı düşer.

**Cihazdan almak için (daha doğal sonuç):** APK'yı kur, oyna, **Güç + Ses Kısma** tuşlarına bas.

Önerilen sıra: oyun ekranı → deney föyü → bölüm haritası → ansiklopedi → profil (istersen quiz ekranını da ekle).

## 5. Mağaza görsellerini yeniden üretme

```powershell
Set-Location "C:\Projects\NEXUM"; python Tools\generate_icons.py
```
İkon ve mağaza görselleri `Tools/generate_icons.py` ile üretilir; renk, harf ve alt başlık scriptin başındaki `PARAMS` ve `FEATURE` sözlüklerinden değiştirilir. Uygulama ikonu görselleri değişirse slotları yeniden uygula:

```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -nographics -quit -projectPath "C:\Projects\NEXUM" -executeMethod NexumIconSetup.Apply -logFile "C:\Projects\NEXUM\Logs\icons.log" | Out-Null
```

## 6. Oyun içi "Açık kaynak lisansları" bölümü

Yayından önce oyunun içinde (Ayarlar altında) bir **Açık kaynak
lisansları** bölümü bulunmalı. `docs/ASSET_LICENSES.md`'deki **tüm**
girdiler orada listelenecek:

- **NativeShare** (yasirkula) — MIT
- **Oxanium**, **Orbitron** — SIL Open Font License (OFL)
- **LiberationSans** (TMP varsayılanı) — SIL Open Font License (OFL)
- **DOTween** (Demigiant) — kendi lisansı

Kural: `ASSET_LICENSES.md`'ye yeni bir girdi eklendiğinde oyun içindeki
liste de güncellenir; iki yerin ayrışmaması için liste tek kaynaktan
üretilmeli.

---

## Varlık lisansı — KAPANDI (kaldırıldı)

`Assets/Art/Figures/hint_assistant.png` Vecteezy kaynaklıydı (varlık no
65428683) ve lisansı doğrulanamadı; görsel 3c/3'ten beri kullanılmıyordu,
bu yüzden dosya ve `.meta`'sı **silindi** (PR #38). Yayın için bu varlıktan
doğan atıf ya da lisans işi kalmadı. Ayrıntı: `docs/ASSET_LICENSES.md`
"Kaldırılan varlıklar".
