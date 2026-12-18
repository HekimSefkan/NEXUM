# NEXUM – Durum Notu

**Tarih:** 18 Aralık 2026 · **Dal:** `ui-consistency-3-6` (Faz 3 / 3.6 — Faz 3 kapanışı)

> **FAZ 3 / 3.6 — FAZ 3 KAPANIŞI: GERİ DÜĞMESİ VE PANEL TUTARLILIĞI (PR açık, MERGE EDİLMEDİ — cihaz testi bekliyor).**
> Cihazda her panelin geri düğmesi farklı boyut/konumdaydı; kök neden `HowToPlayPanel`/`ProfilePanel` kökündeki
> `AspectRatioFitter` (Envelope paneli ekrandan büyütüp düğmeyi dışarı itiyor). Tek standart: `PanelStandard` +
> `StandardBackButton` + `BackButtonBuilder` (120 / sol 50 · üst 40 / TouchArea 144), üç panel sınıfı, arka plan
> `Backdrop` çocuğunda. Düzeltmeler: Deney Föyü (literal `\n\n`, metin–görsel çakışması, palet dışı panel, tek satır düğme),
> Profil ("Ekle" kit stili, alt kart kesilmesi, kaydırma çubukları), iki eski başlıkta literal `\n`, Game'de
> `AssistantPanel` SafeArea içine, Ayarlar "Hatırlatma" harf düzeni, "Kopyalandı" bandı sonuç kartlarının İÇİNE (kart 1140).
> **Dört yeni `NexumValidation` kapısı (FAIL, `NexumUiGate`):** geri/panel standardı, güvenli alan, taşma (glif sınırlarıyla
> görsel çakışması dâhil), literal `\n`; dokuz negatif kontrol düştü. **Test yalıtımı:** tüm fixture'lar `NexumTestBase`'ten
> türer (temiz geçici kayıt + gerçek editör kaydı yedek/geri yazma); Unity PlayMode koşucusu `ITestAction`'ı ÇAĞIRMIYOR
> (ölçüldü), bu yüzden taban sınıf. Taban, gerçek kayıttan sızan iki test varsayımını açığa çıkardı (düzeltildi).
> Gizlilik politikası "cihazda saklananlar" listesi Faz 3 verileriyle güncellendi (AYRI commit).
> **Ölçüm:** tam PlayMode süiti (grafikli, `-nographics` YOK) 502/502, 0 atlanan (yeni: `TestSaveIsolationTests`, `BackButtonStandardTests`, `TutorialFitTests`); doğrulayıcı (`RunAsRelease`) OK 0 uyarı (kurucu taraması 0 sapma + UI kapısı dâhil);
> render'lar tr+en, 4 canvas boyutu, 74 ekran = 592 görüntü incelendi; kanıt `docs/device-shots/tutarlilik/`
> (`once/` 108, `karsilastirma/` 108 yan yana, `sonra/` en kötü iki boyut). Ayrıntı ve verilen kararlar:
> `docs/UI_CONSISTENCY.md`, `docs/DESIGN_TOKENS.md` 17. **Açık:** Kayıt ekranında "LABORATUVARA GİR" iki satıra
> kırılıyor ve "Mentor seçilmedi… / Ayrıntıları Gör >" sıkışık (kapsam dışı, eski ekran), iki eski kayıt anahtarının
> İngilizcesi Türkçe; yerel "Development Build" işareti açıkken ham `NexumValidation.Run` FAIL verir (`RunAsRelease` kullanılır);
> imzalı APK'da `aapt2` denetimi hâlâ Editor'de elle. **Sonraki:** Faz 4.

> **FAZ 3 / 3.5 — GÜNLÜK HATIRLATMA VE PAYLAŞIM (PR açık, MERGE EDİLMEDİ — cihaz testi bekliyor).**
> Günlük hatırlatma bildirimi (yerel, günde en fazla 1, ufuk 7 gün, varsayılan KAPALI, 07:00–23:00 / 30 dk,
> varsayılan 20:00) ve bulmaca sonuç kartında PAYLAŞ (saf metin: 🟦/⬜ + hamle ya da ❌ + ✅, tarih, seri ≥ 2'de
> "⚗️ Seri N"; cevap/element/formül ASLA yok). Paket `com.unity.mobile.notifications` 2.4.3; kesin alarm YOK;
> manifest izinleri yalnızca `VIBRATE`, `POST_NOTIFICATIONS`, `RECEIVE_BOOT_COMPLETED` — beyaz liste kapısı
> `NexumValidation`'da (FAIL) + APK `aapt2` denetimi. İzin akışı: ilk oturumda kart yok, ikinci oturumda bir kez
> (ŞİMDİ DEĞİL / İZİN VER), reddedilince kendiliğinden bir daha sorulmaz. **Kayıt v10.** Ayarlar'a "HATIRLATMA ›" satırı +
> ayrı Hatırlatma paneli (yalnız MainMenu); sonuç kartları 760×1040. Gizlilik politikası güncellendi (ayrı commit).
> **Ölçüm:** tam PlayMode (grafikli) 493/493 (29 yeni test); doğrulayıcı OK 0 uyarı; kurucu taraması 0 sapma, ikinci
> koşu boş diff; negatif kontroller 4/4 düştü (çözümde iptal ×2 yol, paylaşım metnine ürün adı, beyaz liste dışı izin).
> **Manifest kanıtı:** `docs/manifest_3_5.md` (Gradle birleşmiş manifesti birebir; taban APK yalnız `VIBRATE`).
> Ayrıntı ve verilen kararlar: `docs/DAILY_PUZZLE.md` §15. **Açık:** imzalı APK'da `aapt2` denetimi Editor'de bir kez
> koşturulmalı (batch'te imzalı paket alınamaz); ana menü sonuç kartında "Kopyalandı" bandı hub ikonuna kısa süre biner
> (kozmetik); İngilizce hatırlatma bildirim metinleri el yazısı (Faz 6'da gözden geçirilir). **Sonraki:** Faz 4.

> **FAZ 3 / 3.4 — GÜNLÜK BULMACA ÖDÜLLERİ VE RP HARCAMASI (PR açık, MERGE EDİLMEDİ — cihaz testi bekliyor).**
> Günlük bulmaca artık XP + RP veriyor (`DailyRewardTable`, `DailyRewards`): bugünün bulmacası
> haftanın gününe göre 15/15/20/20/25/25/30 XP + 3 RP, arşiv yarım XP + 0 RP; her tarih BİR kez;
> saati geri alınmış oturumda ödül/rozet/ay işareti yok. 7/30/100 gün seri rozetleri (10/25/50 RP)
> ve "Günlük Bulmaca ×10" rozeti (0 RP) açıldı; ay tamamlama kayda yazılır ve takvim başlığında
> "TAMAMLANDI" işareti çıkar. Sonuç kartlarında "+20 XP · +3 RP" (+ yeni rozet + ay satırları;
> ödül yoksa satır yok). **Yeni harcama:** Donmuş Numune, Laboratuvarım'da 30 RP, en fazla 2 stok,
> onay kartı, iade yok; kullanım sırası önce ayın hakkı sonra stok. **Kayıt v9.** RP'nin ikinci defteri
> yine YOK (`bakiye + harcanan = türeyen`). Bulmaca modu izolasyonu: yalnız günlük + ödül alanları
> yazılabilir (keşif/sentez/yıldız/bölüm verisi dokunulmaz). **Benzetim (`Tools/sim_daily.py`):** her gün
> oynayanın 30 günlük günlük RP'si 125 (liste %22; hedef ≤ %25), yalnız bulmaca XP'si 90 günde en çok
> 1920 (Nobel Adayı 4000), hafta sonu oyuncusu 35. günde numune alabilir — değer ayarı gerekmedi.
> **Ölçüm:** tam PlayMode süiti (grafikli) 464/464 (19 yeni test dâhil), 0 atlanan; doğrulayıcı OK 0 uyarı; kurucu taraması 0 sapma, ikinci koşu boş diff; negatif kontroller
> 3/3 düştü (tek seferlik koruma, arşiv RP=0, stok tavanı). Ayrıntı ve verilen kararlar:
> `docs/DAILY_PUZZLE.md` §14. **Açık:** İngilizce `daily.reward_xp*`/`equip.freeze.stock` kalıp metinleri dil-bağımsız;
> RP, liste (560) bitince yalnız numuneye harcanır → **Faz 4 yeni harcama yerleri getirmeli**; ay tamamlama
> için özel ansiklopedi kartı Faz 4. **Sonraki:** Faz 4.

> **FAZ 3 / 3.3 — SERİ, TAKVİM, DONMUŞ NUMUNE, HUB KARTI (PR açık, MERGE EDİLMEDİ — cihaz testi bekliyor).**
> Hub'a Günlük Bulmaca kartı AÇILDI (OYNA + TAKVİM, kendi tam genişlik satırı); üst şeritte
> "Seri N" rozeti; profilde "SON 30 GÜN" ızgarası. Seri çekirdeği saf C# (`DailyStreak`),
> saat tek kapıdan (`IDailyClock`), kayıt v8. Yalnızca bugünün bulmacası bugün çözülünce seri
> ilerler; tek gün atlama ayda bir Donmuş Numune ile korunur; saat geri alınırsa seri ilerlemez.
> Takvim paneli (yalnız MainMenu) beş durum + ay gezinmesi; epoch öncesi yalnızca bugünün ayı.
> **Hata düzeltmesi:** hub'dan açılan panellerin ekrandaki geri butonu artık açan ekrana döner
> (`GoBack`); Laboratuvarım hub girişi kökten ana menüye atıyordu. **Font:** Oxanium atlasına
> `â î û Â Î Û` + sözlük karakter kapısı (FAIL). **Altyapı:** `UIBuilder.NoteUpdate` — görünürlük
> bayrağı çevirmek artık "güncellendi" sayılıyor. Geliştirici paneli: sahte saat, seriyi sıfırla,
> Numune yenile. **Ödül/RP YOK** (3.4). **Ölçüm:** tam PlayMode süiti (grafikli) bkz. PR gövdesi,
> doğrulayıcı OK 0 uyarı, kurucu taraması 0 sapma; negatif kontroller 4/4 düştü. Ayrıntı ve
> verilen kararlar: `docs/DAILY_PUZZLE.md` §13. **Açık:** İngilizce `puzzle.*`/çoğu `hub.*`
> Türkçe (Faz 6); hub satır yükseklikleri yeniden kesildi (cihazda bakılacak).
> **Sonraki:** 3.4 ödül + RP arzı/harcama yerleri.

> **FAZ 3 / 3.2 — BULMACA OYUN EKRANLARI (PR açık, MERGE EDİLMEDİ — cihaz testi bekliyor).**
> (3.2 anında hub kartı gizliydi; 3.3'te açıldı.) Ekranlara geliştirici panelinden de girilir (logoya 5 dokunuş →
> GÜNLÜK BULMACA). Izgara türleri (Hedefli sentez, Eksik tarif, Zincir) Game sahnesinde
> **bulmaca modunda** (`PuzzleMode`; yeni sahne yok): sabit tahta, doğma/entropi/geri al/
> ipucu kapalı, üst bant (tür, no/tarih, hamle "kullandığın / sınır"), Eksik tarifte
> "? + ? → ?" satırı, çözülünce ölçülü kutlama + sonuç kartı, başarısızlıkta sınırsız
> TEKRAR DENE. Izgarasız türler (Formül bilmecesi, Kazayı bul) MainMenu'de `PuzzlePanel`.
> **Bulmaca modu kayda HİÇBİR ŞEY yazmaz** (ödüller 3.4). **Ölçüm:** tam PlayMode süiti
> (grafikli) 394/394 (385 + 9 yeni), doğrulayıcı OK 0 uyarı, kurucu taraması 21 kurucu 0
> sapma; negatif kontroller 4/4 düştü (keşif+`totalSynthesis` koruması, melez doğma
> koruması, kazandıran hamlenin sayılması, sahne değişince modun kapanması). Render'lar:
> `docs/device-shots/bulmaca-*`. Ayrıntı ve verilen kararlar: `docs/DAILY_PUZZLE.md` §11.
> **Sonraki:** 3.3 hub kartı/takvim, 3.4 ödül + kayıt + seri + RP arzı/harcama yerleri.

> **FAZ 3 / 3.1 — GÜNLÜK BULMACA ALTYAPISI (PR açık, MERGE EDİLMEDİ; görsel yok).**
> Tarihten üretilen, kaydedilmeyen bulmaca çekirdeği: saf C# `Nexum.Daily`
> derlemesi (motora ve oyun derlemelerine bağlı DEĞİL → kişisel zorluk ayarı
> ve `UnityEngine.Random` derlenemez). Yerel gün → FNV-1a 64 → PCG32; üreteç
> sürümü 1; epoch 2027-01-01. Beş tür (Hedefli sentez · Eksik tarif · Formül
> bilmecesi · Kazayı bul · Zincir), zorluk yalnızca haftanın gününden
> (Pzt 1 … Paz 5), hamle sınırı = BFS en kısa çözüm + pay (6/5/4/3/2).
> **730 gün: %100 çözülebilir, 730 benzersiz içerik, gün başına ort. 0,25 ms
> (en kötü 15 ms).** Altın dosya `docs/daily_golden.txt` (60 tarih + katalog
> parmak izi). **BULGU:** katalogdaki 4 tarif atom sayısını korumuyor
> (C₂+O₂→CO, Cl₂+Na→NaCl, H₂+N₂→NH₃, NH₃+O₂→NO); oyuna dokunulmadı, bilgi
> türlerinden (Formül bilmecesi, Kazayı bul) dışlandı — düzeltmek oyun
> dengesini değiştirir, ayrı onay ister. **Ölçüm:** tam PlayMode süiti
> (grafikli) 385/385 (355 + 30 yeni), doğrulayıcı OK 0 uyarı (yeni kapı:
> önümüzdeki 60 gün üretilir ve doğrulanır, altın dosya tutarlı), benzetim
> gerçek oyunla hücre hücre aynı (480 kaydırma, 0 fark). Ayrıntı ve verilen
> kararlar: `docs/DAILY_PUZZLE.md`; örnekler: `docs/DAILY_SAMPLES.md`.
> **Sonraki:** günlük bulmaca ekranı + kayıt/seri + RP arzı ve harcama
> yerleri BİRLİKTE (Faz 3 kabul kriteri aşağıda aynen geçerli).
> RP kaynağı bayrağı (`ResearchSources.DailyPuzzle`) bu adımda KAPALI kaldı.


> **FAZ 2 / 2.6 — ARAŞTIRMA PUANI EKONOMİSİ (PR açık, MERGE EDİLMEDİ — cihaz testi bekliyor).**
> RP, XP'nin defterlerinden **türetilir** (ikinci defter yok):
> bakiye + harcanan = türetilen, her kaynakta ve karışık akışta ölçülü
> (`ResearchTests`). Kaynaklar: bölüm 15 + puan payı (bölüm tavanlı),
> tarif 8, quiz 3, yıldız 3, rozet 20; günlük bulmaca ve ansiklopedi
> bayrakları KAPALI. **Yeni arz tavanı 576 RP; yükseltme listesi 560 RP
> (%97,2).** Dört yükseltme: Asistan Ödeneği (2 basamak: ipucu taban
> bedeli 25 → 20 → 15, 40/80 RP — listenin en ucuz maddesi), Katalizör
> Verimi (2 basamak: 5 → 4 → 3, 80/180 RP), Fazladan Reaktif (1 basamak,
> +1 başlangıç taşı, 130 RP), Defter İmzası (kozmetik, 50 RP). **Her
> basamak simülasyonla ölçüldü** (`docs/upgrade_measurements.json`): C1
> +7,2 pp, C2 +16,2 pp kazanma, R1 −3,6 hamle; **asistan bütçe oranıyla**
> (referans bot ipucu kullanmaz, kazanma oranı ölçüt olamaz): L4–L7'de 3
> ipucunun bölüm bütçesindeki payı A2'de −15 ile −29 puan; tüm yükseltmeler
> açıkken ★2 en çok %86,2 (sınır %90). Yedek numune ölçülebilir etki
> vermediği için SATILMIYOR. İade yok; **sınav modunda yükseltmeler kapalı**
> (`UpgradeService.ActiveFor`). `totalScore` KALDIRILDI (`saveVersion` 7).
> Ekran: Laboratuvarım → "Laboratuvar Donanımı" (onay kartıyla satın
> alma), profil şeridinde RP çipi, tarif defterinde imza. **Ölçüm:**
> tam PlayMode süiti (grafikli) 355/355, 0 atlanan; doğrulayıcı OK, 0
> uyarı; builder sweep 19 kurucu sapma 0. Yeni testler
> (`ResearchTests`, `UpgradeTests`, `LabEquipmentTests`, DevPanel ve geri
> tuşu eklemeleri) temiz ağaçta negatif kontrolle düşürüldü. Ayrıntı,
> elenen adaylar ve tasarımdan sapmalar: `docs/ECONOMY_PROPOSAL.md` 2–4.
>
> **FAZ 3 KABUL KRİTERİ (bağlayıcı): günlük bulmaca turu RP ARZINI ve
> YENİ HARCAMA YERLERİNİ BİRLİKTE getirmek zorunda.** Liste bugünkü arza
> sığıyor (560/576); tamamlayan oyuncuda RP susar. Yalnızca günlük
> bulmaca (10 RP/gün, `ResearchSources.DailyPuzzle`) eklenirse ölü para
> birimini daha hızlı biriktiririz. Faz 3 turu ölçümlü yeni madde(ler)
> (`UpgradeTable` + `sim_upgrades.py`) olmadan RP kaynağını açamaz.
> **Faz 3 notu:** seri rozeti (`StreakBadge`, gizli) profil şeridinde RP
> çipiyle aynı sağ bölgeyi paylaşıyor; açılırken yerleşim yeniden ölçülmeli.


> **FAZ 2 / 2.3 — PROFİL PANELİ İLERLEME MERKEZİ OLDU (PR #35 birleşti).**
> Kimlik kartında rütbe + kesin XP + rütbeye göre metal çerçeve,
> istatistiklerin altında paydası olan ikisine halka, dört kazanılabilir
> rozetin duvarı, mentor bölümü ve "Mentoru Değiştir" seçici. Seri
> takvimi (Faz 3) **kurulu ama GİZLİ**; Laboratuvarım 2.4'te AÇILDI.
>
> **RÜTBE TEK KAYNAK.** `RankDisplay` — ana menü şeridi, kimlik kartı ve
> kutlama paneli üçü de onu çağırıyor. Ölçüm iki parçalı: aynı XP'de
> aynı değer (16 nokta) **ve** `ProgressionService`'in rütbe
> özelliklerini okuyan dosya sayısının BİR olması. İkincisi bu turda
> gerçek bir ikinci okuyucu yakaladı (`RankUpPanel`).
>
> **RÜTBE → MALZEME EŞLEMESİ 7 ARALIK 2026'DA ONAYLANDI:** 2 bronz /
> 2 gümüş / 2 altın / 1 altın+. Kanıt sayfası
> `docs/ui-kit/rank_frames.png`. Değişecekse eşleme tek yerde
> (`ProgressionTable.Ranks`) ve `RankTableTests` merdiveni ölçüyor.
>
> **ADI DEĞİŞTİRİLEN YOK.** Varsayılan ad "Baş Kimyager" → "Gözlemci";
> göç GEREKMİYOR, çünkü varsayılan ad kayda hiç yazılmıyor (sözlükten
> okunuyor). Oyuncunun yazdığı bir ada dokunulmadı.
>
> **HAMLE SINIRLARI 8 ARALIK 2026'DA ONAYLANDI** (2.2'den devredilen
> son madde): 8 · 11 · 16 · 37 · 30 · 38 · 43.

> **FAZ 2 / 2.5 — BÖLÜM SEÇİM EKRANI (FAZ 2 KAPANDI).**
> Harita artık üç fasla bölünmüş, kaydırılabilir bir yol:
> **I. İlk Sentezler (1–3) · II. Oksitler ve Gazlar (4–5) ·
> III. Karbonat Kimyası (6–7)**. Eşleme tek yerde
> (`UI/LevelChapters.cs`) ve tablo bölümlerin tamamını kapsamazsa
> kurucu DURUR.
>
> **DÜĞÜMÜN ÜÇ HÂLİ, TEK YAZICI.** Tamamlanan yıldızını ve
> "27 / 37 hamle"yi gösterir; sıradaki bölüm "SIRADAKİ" şeridiyle
> vurgulanır; kilitli düğüm **karanlık değil** — siluet kapsül, hedef
> formülü ve kilit simgesi; dokununca "Önce Bölüm N tamamlanmalı" der,
> önizleme AÇMAZ. `LevelMenuManager`'ın eski çizim kodu kaldırıldı
> (aynı `Image`'ı iki kural sürüyordu).
>
> **ÖNİZLEME KARTI KEŞFİ BOZMAZ.** Açık bölüme dokunmak hedefleri
> (kendi taş görselleriyle), gereken tepkimeleri, yıldız koşullarını ve
> en iyi sonucu gösteren bir kart açıyor. Tepkimeler **üretim
> grafiğinden** türetiliyor; keşfedilmemiş olan `? + ? → ?` (defterle
> aynı dil, denklem yine `ReactionText`). Ölçüm iki yönlü: boş kayıtta
> hiçbir ürün formülü sızmıyor, her tarif keşfedilmişken hepsi yazılıyor.
>
> **HAMLE SAYACI HER YERDE "kullandığın / sınır".** 2.2'de sonuç
> kartının kutusu `37/33` yazarken AYNI kartın yıldız satırı "Hamle
> sınırı 33 — sen 37 hamlede bitirdin" diyordu. Kalıp tek yerde
> (`MoveCount`), eski anahtar kaldırıldı ve bir **dosya taraması**
> başka dosyanın kendi kalıbını kurmasını kapı yapıyor — asıl düzeltme
> bu taramadır.
>
> **KAHRAMAN KARTIN ÜÇ HÂLİ.** Oynanacak bölüm varsa onu başlatır;
> hepsi bitmiş ama yıldız eksikse "Bölüm N · yıldızları tamamla" der ve
> o bölümü başlatır; hepsi ★★★ ise "Tüm bölümler üç yıldızlı" yazıp
> **haritayı açar** (etiket de "BÖLÜM HARİTASI" olur). Metnin tek
> yazıcısı hâlâ `LocalizedText`; kod yalnızca anahtarı seçiyor.
>
> **DÜĞÜMLER TAŞINDI, YENİDEN YARATILMADI** (`fileID` korundu);
> `managed.json`'daki 28 yıldız kaydı yeni yollara göçürüldü ve
> düğümün yolu tek kaynak oldu (`LevelMapBuilder.NodePath`).
> Sütunlar ±150 — ±250'de kapsül, geri tuşunun dokunma alanını 74 birim
> keserdi ve kesişme kaydırma konumuna bağlı olurdu.
>
> **Sonsuz Laboratuvar** düğümü kurulu ama satırı gizli (Faz 5) ve
> üzerinde **buton yok**: çağıracak hedef olmadan buton koymak "bağlı
> ama hiçbir şey yapmayan buton" demekti.
>
> **ÖLÇÜM İKİ GERÇEK HATA BULDU.** (1) Tepkime listesi tek sütunda
> **kırpılıyordu**: TMP satırı 66 birim, L7'nin on tepkimesi 662 birim
> istiyor, kutu 460 (%144). Punto küçültmek yasak, kutuyu 780 yapmak
> kartı 1838 birime taşıyor — liste **iki sütuna** alındı (5+5, sütun
> 414, doluluk %72). (2) İki hedefli düğümün hedef satırı 50 puntoda
> %97 dolduruyordu; 40'a indi (%78). İkisi de tahminle değil ölçümle
> çıktı ve ölçüm fail'leri `scratch/tests1.xml` içinde duruyor.
>
> **İKİ YAZICI BULUNDU VE KALDIRILDI.** Yedi düğümün hedef satırında
> eski bir otomatik çeviri bağı (`LocalizedText`,
> "mainmenu.levelN.text_tmp") duruyordu ve sözlükteki eski metni
> `LevelNodeView.Apply`'ın üstüne yazıyordu: **4. bölüm oyuncuya
> "F₂CO₃ / NH₃" diyordu, doğrusu "Fe₂O₃ · NH₃"**. Bileşenleri kurucu
> kaldırıyor; kapı `LevelMapTests.DugumMetni_TekYazicidan_Geliyor`
> (iki yönlü: çeviri bileşeni yok + ekrandaki metin katalogdan
> türetilenin ta kendisi). **Artık okunmayan yedi sözlük anahtarı**
> (`mainmenu.level1..7.text_tmp`) duruyor; silinmedi, sonraki sözlük
> turunda temizlenecek.
>
> **RENDER İKİ HATA DAHA BULDU (sığma ölçümünün göremediği).** Kartın
> içeriği üstten aşağı bir imleçle diziliyor, ama `StartButton`,
> `CloseButton` ve hedef `Symbol`/`Amount` parçaları **merkez
> anchor'da** kalmıştı: butonlar kartın **695 birim altına**, yani
> ekranın dışına düşüyordu (**BAŞLA butonu hiç görünmüyordu**),
> semboller yuvasının 73-115 birim altına taşıp "GEREKEN TEPKİMELER"
> başlığıyla çakışıyordu. Sığma testi kutunun doluluğuna bakar,
> kutunun NEREDE olduğuna bakmaz — yeşil geçiyordu. Kapı:
> `LevelMapFitTests.OnizlemeKarti_ParcalariYerinde`. Ayrıca render
> aracı haritayı **boş** çekiyordu (edit modunda LayoutGroup koşmuyor);
> `HaritayiKaydir` artık düzeni işaretleyip canvas'ı güncelliyor.
> Ayrıntı: `docs/DESIGN_TOKENS.md` **16.18 / 16.19**.
>
> **ÜÇÜNCÜ HATA: HARİTA HİÇ ÇİZİLMİYORDU.** Kaydırma alanının maskesi
> alfa 0 bir grafikle kurulmuştu; `Mask` stencil'i o grafiği çizerek
> yazdığı ve shader alfası ~0 pikseli attığı için **kaydırma içindeki
> her şey görünmezdi** — oyunda da. Düğümler, fasıl başlıkları, hiçbiri
> ekrana gelmiyordu; bütün rect'ler yerli yerindeydi, sığma ölçümleri
> yeşildi. Alfa 1 oldu (diğer dört panelde zaten öyle). Kapı **render
> tabanlı**: `LevelMapFitTests.HaritaDugumu_EkranaCiziliyor` aynı kareyi
> düğüm açık/kapalı çekip karşılaştırır (negatif kontrol:
> `açık #142331 / kapalı #142331 fark=0,000`).
> Ayrıntı: `docs/DESIGN_TOKENS.md` **16.20**.
>
> **Geliştirici panelinde dört hazır durum:** YENİ · ORTA · BİTMİŞ ·
> ★★★. Hamle sayıları sınırdan türetiliyor; XP defterlerine ve ömür
> boyu sayaçlara dokunmuyor. `NexumDeviceShot` render'ları da bu
> durumlardan kuruyor (beş yeni ekran).
>
> Ayrıntı: `docs/DESIGN_TOKENS.md` **16**.

> **SONRAKİ ADIM — 2.6: ARAŞTIRMA PUANI EKONOMİSİ** (Faz 3'ten ÖNCE).
> Tasarım 25 Kasım 2026'da onaylandı (`docs/ECONOMY_PROPOSAL.md`), kod
> YOK. Üç bağlayıcı karar duruyor: bölüm skoru bölüm içi cüzdan olarak
> KALIR (ipucu/geri al/Joker bedelleri değişmez, RP yalnızca KALICI
> yükseltmelerin para birimi), **iade yok**, ve yükseltme listesi
> bugünkü arzın altında kalır (arz 491 RP, liste 470 RP).
>
> **ÖNERİ YENİDEN TÜRETİLMELİ:** belgedeki arz hesabı 3 Aralık denge
> turundan ÖNCEki kazanma oranlarına ve 2.2'nin eski hamle sınırlarına
> dayanıyor. Uygulama turu ilk işi olarak `Tools/sim_xp.py` +
> `sim_stars.py` çıktılarıyla arzı yeniden ölçer; yükseltmeler
> `baseHintCost` / `currentUndoLimit` / `CatalystChargeLimit` /
> `startingTileCount` değerlerine bağlanacağı için **oyun hissini
> değiştirir ve kendi analiz + onay turunu ister**.
>
> **Hub dikey bütçesi:** bugün 1624, bütün bayraklar açıkken 1828
> (< 1920, kaydırma yok). Faz 3 (günlük bulmaca, seri takvimi) ve Faz 5
> (Kaynama Noktası, Sonsuz Laboratuvar) bayrakları açıldığında bu
> **SafeArea dahil** yeniden ölçülür: güvenli alan uzun telefonlarda
> 1920'nin tamamını vermiyor.

> **FAZ 2 / 2.4 — LABORATUVARIM AÇILDI (koleksiyon vitrini).**
> Profilde "VİTRİNİ AÇ"; raflarda oyuncunun ÜRETTİĞİ 18 bileşik, dört
> seviye rafı, üstte "{n} / 18 bileşik üretildi" sayacı ve halka.
> Dolu şişeye dokunmak ansiklopedi kartını açar, geri tuşu profile
> döner. `HubFeatures.Lab` artık açık.
>
> **İÇERİK TEK KAYNAK.** Liste elle yazılmaz: koleksiyon
> `RecipeCatalog`'un ÜRÜNLERİ (temel elementler yok), "üretildi" bilgisi
> ise tarif defterinin keşif kaydı — **ikinci bir kayıt alanı yok** ve
> kayıt alanlarını tarayan bir test bunu kapı yapıyor. Mevcut oyuncuda
> defterin geriye dönük doldurması ne verdiyse vitrin onu gösterir.
>
> **KARARSIZ ARA ÜRÜNLER: NH · C₂ · Fe₂** (8 Aralık 2026 kararı,
> başka taş eklenmez/çıkarılmaz). Vitrinde KALIYORLAR — oyuncu onları
> gerçekten üretti — ama mühürlü **ampul** olarak, altlarında
> "KARARSIZ ARA ÜRÜN" etiketiyle; ansiklopedi kartlarının açıklamasına
> tek cümlelik not ekleniyor (tr + en). Bayrak tek yerde:
> `RecipeCatalog.TileInfo.unstable`.
>
> **ÜRETİLMEMİŞ BİLEŞİĞİN FORMÜLÜ GÖSTERİLMEZ** (siluet yuva) —
> defterdeki `? + ? → ?` ile aynı dil, keşif bozulmasın.
>
> **SIVI RENGİ = SEVİYE RENGİ**, tek kaynaktan
> (`Core/TileLevelPalette.cs`; tablo Python üretecinden koda taşındı,
> `generate_ui_kit.py` artık rolleri oradan okuyor — taşımanın hiçbir
> şeyi değiştirmediği 171 sprite'ın bit birebir aynı üretilmesiyle
> gösterildi). Görseller kit üretecinden, Metal kiti dilinde; yeni
> görsel dil açılmadı.
>
> **YENİ ŞİŞE ANİMASYONU.** Vitrin açılınca son ziyaretten beri eklenen
> şişeler kısa bir "yerine oturma" hareketiyle gelir; **her şişe
> yalnızca bir kez**. Mühür `SaveData.seenCompounds` (`saveVersion` 6) ve
> animasyon BAŞLARKEN vurulur — panel hareketin ortasında kapanırsa şişe
> ikinci kez oynamaz. Göçte mevcut keşiflerin HEPSİ görüldü sayılır
> (animasyon yağmuru yok). Bu kayıt **üretim kaydı değil**: silinirse
> animasyon tekrar oynar, hiçbir bileşik üretilmemiş olmaz.
>
> **HUB GİRİŞİ: KENDİ SATIRINDA, TAM GENİŞLİK.** Üç eşit kart (317 birim)
> ölçümde sığmadı — ANSİKLOPEDİ %120, TARİF DEFTERİ %132, LABORATUVARIM
> %155 (sınır %85), yani yalnızca yeni kart değil mevcut ikisi de
> taşıyordu. Uygulanan düzen: bilgi satırı bugünkü iki kartla kaldı,
> Laboratuvarım altta 1000 birimlik `LabRow`'da (%28) ve alt satırında
> "{n} / 18 bileşik" yazıyor. Dikey bütçe (ölçülen satır yığını)
> bugün 1504, hepsi açık 1708; dolgu dahil 1624 / 1828 < 1920 —
> kaydırma yok. Panel yalnızca `MainMenu`'de.
>
> **Geliştirici panelinde iki vitrin düğmesi:** "tüm bileşikleri keşfet"
> ve "görüldü bilgisini sıfırla". İkisi de XP'ye ve çiftlik defterlerine
> dokunmaz.
>
> Ayrıntı: `docs/DESIGN_TOKENS.md` **15**.

> **PR #35 EKİ (7 Aralık 2026) — ORBITRON ÇEKİLDİ + GELİŞTİRİCİ PANELİ.**
>
> **Orbitron metin rollerinden gitti.** 2d-1'in kararı belgede kalmıştı:
> tema asset'i Orbitron'a bağlıydı, çünkü `NexumThemeBuilder.Bind`
> yalnızca **boş** rolü yazıyordu. Beş kurucu commit'i Orbitron'u geri
> getirmiş, sapma kapısı yakalamamıştı (kurucu ile sahne anlaşıyordu,
> anlaşmayan taraf karardı). Ekranda bozuk olan dört metin:
> "TARİF DEFTERİ", "DENEYİ BAŞLAT", "TEBRİKLER!", "RÜTBE ATLADIN" —
> Türkçe harfleri LiberationSans fallback'i çiziyordu. Kanıt:
> dinamik fallback atlasının önbelleğinde tam olarak `Ğ ğ İ ı Ş ş`
> duruyordu. 12 bileşen Oxanium-SemiBold oldu; **kalıcı kapı**
> `NexumFontGate` (tema rolü + her TMP bileşeni, ihlal FAIL) ve atlas
> testi artık bileşenin GERÇEK fontunu okuyor.
> Ayrıntı: `docs/DESIGN_TOKENS.md` **14.10**.
>
> **Geliştirici paneli** cihaz testi için kuruldu: XP, açık bölüm,
> bölüm başına yıldız, rozet ve "kaydı sıfırla". Yayın sürümünde YOK
> (`NexumTestGates` ölçüyor), sahneye obje KOYMAZ, çiftlik defterlerini
> ve ömür boyu sayaçları DELMEZ. Kullanımı aşağıda, §4/6.
> Ayrıntı: `docs/DESIGN_TOKENS.md` **14.11**.

> **DENGE UYGULAMASI BİRLEŞTİ (PR #34).** L4–L7'nin zincir dışı doğma ağırlıkları
> zayıflatıldı (**L4 f=0,25 · L5 f=0,35 · L6 f=0,50 · L7 f=0,00**;
> L1–L3 değişmedi). Kazanma oranı %42/%39/%25/%6 → **%84/%70/%64/%27**
> (referans bot, 1200 tohum). Yalnızca `spawnWeight` DEĞERLERİ yazıldı
> (17 satır); tarif tablosu, hedef bileşikler, başlangıç taşı, puanlama
> ve bedeller değişmedi.
>
> **L4 f=0,25'te KALIYOR (8 Aralık 2026 kararı).** f=0 L4'ü %91'e
> çıkarıyor, yani L4 → L5 adımı 21 puan oluyor ve L4 L3'ten ayrışmıyor.
> Ayrıca zincir dışı taş tamamen ölü yük değil: katalizörün bedava
> Joker'i seyrek kalan yalnız taşı temizliyor.
> Bkz. `docs/BALANCE_ANALYSIS.md` 6.8.
>
> **ÖNCE ÖLÇÜM DÜZELTİLDİ:** bot katalizörün bedava Joker hakkını
> kullanmıyordu. **Referans bot** (`sim_core_loop.REFERANS_BOT`)
> kuruldu; `sim_balance`, `sim_stars` ve `sim_xp` üçü de onu kullanıyor.
> Bu tek başına L4'ü %30 → %41 çıkardı, yani onaylanan f değerleri
> hedef eğriyi 6–13 puan aşıyordu ve brifin kuralı gereği her bölümde
> **bir basamak zayıf** f seçildi.
>
> **L7 karar kuralının (c) dalına düştü:** f=0 ile %26,9, eşik %35.
> Kural (b) (f=0 + zincir ağırlığı ×1,5/×2) **matematiksel olarak
> etkisiz** çıktı — f=0 sonrası havuz tamamen zincir olduğu için bütün
> ağırlıkları sabitle çarpmak dağılımı değiştirmiyor (üç ölçüm birebir
> %26,9). İçerik değişikliği (tek hedef, %42,6) UYGULANMADI; kullanıcı
> **%27'yi kabul etti**. L7 artık şansa bağlı değil: beceri payı
> 0 → +10, iyi oyuncunun tavanı %16 → %66.
>
> **HAMLE SINIRLARI YENİDEN KALİBRE EDİLDİ ve 8 ARALIK 2026'DA
> ONAYLANDI:** 8 · 11 · 16 · 37 · 30 · 38 · 43 (eski onaylı tablo
> 8 · 11 · 15 · 33 · 29 · 28 · 37). Kazanılmış yıldızlar silinmiyor
> (maske OR ile birikir; `StarTests.SinirDegisse_KazanilmisYildizDusmez`).
> Rütbe eşikleri değişmedi, süre tahminleri kısaldı
> (`docs/DESIGN_TOKENS.md` 12.2).
>
> **FAZ 2 / 2.2 BİRLEŞTİ (PR #32).** Üç yıldız sistemi: kurallar, hamle
> sınırları (ölçümle kalibre), kayıt sürüm 5, sonuç kartı · hub · bölüm
> haritası.
>
> **FAZ 2 / 2.1 BİRLEŞTİ (PR #31).** XP, rütbe ve rozet sistemi; rütbe
> adları/eşikleri, rozet listesi/görselleri ve Araştırma Puanı tasarımı
> 25 Kasım 2026'da onaylandı (`docs/DESIGN_TOKENS.md` 12,
> `docs/ui-kit/badges.png`, `docs/ECONOMY_PROPOSAL.md` 4). Araştırma
> Puanı için **kod yazılmadı** — uygulama ayrı bir adım.
>
> **FAZ 1 TAMAMLANDI.** Oyuncunun gördüğü bilgi katmanı bitti: tepkime denklemi, tarif defteri, geçersiz birleştirme geri bildirimi, istatistik onarımı, quiz öğrenme katmanı, bölüm sonu sonuç kartı + paylaşım ve ana menü hub'ı.

Bu belge projeye ara verirken bırakılan durumu özetler. Ayrıntılı kurallar ve alınan kararlar için `CLAUDE.md`, yayın adımları için `docs/RELEASE_CHECKLIST.md`.

---

## 1. Bugün itibarıyla tamamlananlar

**Mobil yerleşim ve ölçek**
- CanvasScaler her iki sahnede Scale With Screen Size, 1080×1920, Screen Match Mode = **Expand**.
- Yalnızca Portrait; Android en-boy oranı Custom + max 2.4.
- **SafeArea:** `Core/SafeArea.cs` Canvas altındaki tam ekran köke eklendi, HUD onun çocuğu; arka planlar ve tam ekran karartma katmanları dışarıda.
- HUD kümesi (Goals, Score, Joker, Undo, Hint) GridBoard ile aynı anchor'da → aradaki boşluklar her ekran boyutunda sabit.
- Profil, quiz, bölüm tamamlandı, ayarlar ve "nasıl oynanır" panelleri dört SafeAreaRoot boyutunda (1080×1920 / ~1080×2114 / ~1080×2300 / 1440×1920) taşma ve çakışma olmadan doğrulandı.
- Panel kaydırması her açılışta en üstten başlar (`ResetScrollPositionsNextFrame`); regresyon testi var.

**Dosya düzeni ve altyapı**
- `Assets/Art` (Atlases / Avatars / Figures / Icons), `Assets/Audio`, `Assets/Data`, `Assets/Editor`, `Tools/`, `docs/` ayrımı yapıldı; `Resources` yalnızca kodla yüklenenleri tutuyor.
- `.gitattributes` ile satır sonları LF'e sabitlendi; `Builds/`, paketler ve ekran görüntüleri git dışında.
- `AppBootstrap`: 60 FPS, sahne yüklenince `timeScale = 1`, arka plana geçince `PlayerPrefs.Save`.
- **Doğrulama aracı** `Assets/Editor/NexumValidation.cs`: kopuk referans, null alan, NaN rect, UnityEvent hedefi, bölüm çözülebilirliği, doku/ikon/yayın kontrolleri. Beklenen sonuç: `OK`, 0 uyarı.
- **PlayMode testleri** (`Assets/Tests/PlayMode`): panel kaydırma, girdi kilidi, geri tuşu, kayıt uyarısı, yerleşim ölçümü, çekirdek döngü, kayıt göçü, lokalizasyon, tepkime denklemi, ok kalibrasyonu, tarif defteri, sonuç kartı, menü hub'ı, ilerleme (XP/rütbe/rozet) — toplam **192 test** (2.1 itibarıyla).

**Doku, ses ve boyut**
- Doku import kuralı (kullanımın 1,5 katı, çalışma zamanı atamaları dahil) tüm dokulara uygulandı.
- Sprite Atlas V2: `NexumMenuUI` (25 sprite) + `NexumGameUI` (9 sprite); atlasa girenlerde çift sıkıştırma giderildi.
- Ses import kuralı (süreye göre Streaming / Compressed / Decompress) uygulandı.
- ARMv7 kaldırıldı, Target API 36 sabitlendi → **APK 47,19 → 29,92 MiB**.

**İkon ve mağaza paketi**
- Uygulama ikonu `Tools/generate_icons.py` ile vektör olarak çizildi (master 1024, adaptive ön plan/arka plan 432, legacy ve round 512); Android'in 18 ikon slotu `NexumIconSetup` ile dolduruldu.
- Açılış ekranına NEXUM logosu eklendi (Unity logosu Personal lisansta kalıyor).
- Mağaza ikonu (512×512, 32-bit RGBA) ve öne çıkan görsel (1024×500) üretildi.
- Gizlilik politikası `docs/privacy-policy.html` (TR + EN) yazıldı; yayın kontrol listesi `docs/RELEASE_CHECKLIST.md`.
- Oyun içi logolar yeni görsel dille yeniden üretildi (`NEXUM_logo.png` 1366×320, `NEXUM_logo-.png` 512×519, ikisi de şeffaf).

**Oyun içi davranış düzeltmeleri**
- **Girdi kilidi:** modal panel (tutorial, pause, quiz, oyun sonu, kazanma, hipotez, undo) açıkken swipe ve klavye girdisi işlenmiyor.
- **Geri tuşu:** Android geri hareketi tüm ekranlarda ele alınıyor; menüde panel kapanır, kökte "çıkmak için tekrar bas", oyunda duraklat/modal davranışı.
- **Kayıt doğrulaması:** isim kırpılır, 2–20 karakter; hatalar `nameWarningText`, e-posta hataları `emailWarningText` alanında; sarsıntı + hata sesi.
- **Ansiklopedi verisi:** `Fe₂O₃`, `NH₃` ve `NH` metinleri düzeltildi; satır "Formül:" yerine "Sentez:", temel elementlerde "Sentez: Temel element".
- **İkinci şans akışı:** hak quiz paneli açıldığı anda tükeniyor; yanlış cevapta oyun sonu ekranına dönülüyor, sınırsız canlanma kapandı.
- **Kimya:** `CaO + CO₂ → CaCO₃` düzeltmesi ve yinelenen `CO + O` tarifinin kaldırılması; 15 tarifin bilimsel ipucu metni yazıldı.
- **Ses:** duraklat menüsündeki "Devam Et" / "Ana Menü" ve "Yeniden Başlat" butonları artık ses veriyor (kare korumasıyla çift ses yok).
- **Profil istatistikleri:** etiketler veriye uyduruldu, "LABORATUVAR KAZASI" gerçek veri gösteriyor (oyun başına bir kez artar).
- **Skor × hedef ve kombo yazısı** çakışmaları ölçümle giderildi.

---

## 1b. Ürün dönemi (Faz 0 ve Faz 1)

**Faz 0 — altyapı**
- **SaveService** (`Assets/Scripts/Save`, `Nexum.Save` asmdef): şemalı, sürümlü tek kayıt katmanı. Eski `PlayerPrefs` anahtarlarından göç, alan bazında onarım, kirli bayrakla yazma. `PlayerPrefs` yalnızca bu dosyada kullanılabilir (validator zorunlu kılar); testler için `ExportRaw` / `ImportRaw` kapısı var. **Güncel sürüm: 3** (sürüm 3: quiz yanlış cevap havuzu; eski kayda geriye dönük doldurma YAPILMAZ).
- **Lokalizasyon** (`Assets/Scripts/Localization`, `Nexum.Localization` asmdef): JSON sözlük (`Assets/Data/Localization/tr.json`, `en.json`) → `LocalizationTable` asset'i; `Loc.Get` / `Loc.Format`, `LocalizedText` bileşeni, dil değişince olay. Sözlükte **100 anahtar**; İngilizce çeviri Faz 6'ya bırakıldı (anahtarlar var, metinler Türkçe tohum).
- **UIBuilder** (`Assets/Editor/UIBuilder`): sahne yapısı elle YAML ile değil idempotent kurucularla kurulur. Kayıt dosyası `managed.json`, `-dryRun` desteği, oluşturulan/güncellenen/dokunulmayan raporu. Nokta anchor'lı objelerde **`SetFixed(anchor, size, anchoredPosition)`** kullanılır; `SetFixed` + `SetRectPosition` ikilisi dosyayı değiştirmese de her koşuda "güncellendi" raporluyordu.
- **Tema tokenları:** `NexumTheme` asset'i → `UITokens` → kurucular. Renk/punto/boşluk doğrudan yazılmaz.

**Faz 1 — oyuncunun gördüğü bilgi katmanı**
- **Tepkime denklemi** (Adım 1): her birleşmede "H₂ + O → H₂O" birleşmenin olduğu hücrenin üstünde. 8 etiketlik havuz, çakışma hâlinde satır kaydırma, kombo bandına girmeme. *(PR #19 — cihazda onaylandı, birleşti.)*
- **Ok sembolü** (Adım 2): "→" (U+2192) proje fontlarının hiçbirinde yok ve atlaslar statik; ok `Tools/generate_arrow.py` ile çizilip TMP sprite asset'i olarak gömüldü (`Assets/Resources/Sprite Assets/NexumSymbols.asset`). Ölçüm: **punto'nun %40'ı boy, merkez sapması %0,0** (4 canvas boyutu × 2 dil). Sprite yüklenemezse hata loglanıp `->` kalıbına düşülür.
- **Tek kaynak kuralı:** `ReactionText` — denklem gösterimi, tarif defteri ve ansiklopedi kartı aynı kalıbı ve aynı sprite'ı kullanır. Kalıplar sözlükte (`reaction.inputs`, `reaction.equation`).
- **Tarif defteri** (Adım 2): 21 tarifin listesi, keşif sayacı, ilerleme halkası; keşfedilmemiş satırlarda `? + ? → ?` + kilit ikonu (`Tools/generate_lock.py`). Erişim ana menüden ve duraklat menüsünden. Keşif ilk birleşmede kaydedilir; mevcut oyunculara **geriye dönük doldurma** üretim grafiğinden türetilir (bir bileşiği tek bir tarif üretiyorsa o tarif zorunludur; birden fazla üretici varsa hiçbiri sayılmaz).
- **Sistem bildirimi** artık kombo bandını kullanmıyor: yeni tarif keşfi ile kombo yazısı aynı karede doğduğu için bildirim tahtanın altındaki kendi bandına alındı.
- **Ana menü hub'ı** (Adım 1.7): logo · profil şeridi · kahraman kart · ikili kart · mod satırı · bilgi satırı · ikon şeridi. Yerleşim AKAR (`VerticalLayoutGroup` + açık `LayoutElement`): uygulanmamış giriş tamamen gizli, gizli giriş boşluk bırakmıyor. Görünürlüğün tek kaynağı `HubFeatures`; Faz 2/3/5 bir özelliği bitirince orada tek satır değişir. Durum satırları gerçek kayıttan ("Bölüm 4 · kaldığın yerden", "4 / 7 açık", "10 / 21 tepkime") — sahte değer yok. Ses ikonu Ayarlar'la aynı kayıt alanlarını yazar. Ölçüm: bugünkü hâl 1310, tüm bayraklar açık 1514 birim (ikisi de 1920'ye sığıyor, kaydırma yok).
- **Quiz öğrenme katmanı** (Adım 1.5): 36 sorunun tamamında açıklama (sözlükte, anahtar asset adından türetilir); doğru cevap panelinde başlık + açıklama + "dokun" ipucu, bekleme en az 2 sn / dokununca / en çok 10 sn. Yanlış cevaplanan sorular `SaveData.quizWrongPool`'a girer ve sonraki quizlerde **1/3 oranında** öncelik kazanır (`QuizSelector`); aynı soru üst üste sorulmaz, havuz yalnızca kesinleşmiş cevapla değişir. Banka 16 → **36 soru** (`NexumQuizBank`, idempotent), etiketli (konu · zorluk · ilgili bileşik) — etiketler Faz 5 soru modu için, o mod kurulmadı. Soru puntosu pişirildi (auto-size kapalı, 46). **Bilgi Kartları ayarı** duraklat kartındaki "BİLİYOR MUYDUN?" bölümüne bağlandı. Kimya doğruluğu `docs/QUIZ_REVIEW.md` tablosunda onay bekliyor.

**Faz 2 — ilerleme ve ödül katmanı**
- **XP, rütbe ve rozet** (Adım 2.1, PR açık): `Assets/Scripts/Progression`
  (`Nexum.Progression` asmdef) — XP tablosu, yedi rütbe, dokuz rozet.
  Derleme hiçbir oyun tipine bağlı değil; bölüm/tarif/quiz sayıları
  `ProgressionBootstrap` üzerinden parametre olarak geliyor.
  - **XP kaynakları:** bölüm tamamlama (60 + kazanılan/5), tarif keşfi (30),
    quiz ilk doğru cevabı (12). Yıldız / günlük bulmaca / ansiklopedi
    kaynakları `XpSources` tablosunda TANIMLI ama kapalı.
  - **Çiftlik yok:** bölüm XP'si "en iyi sonuç" defteri (`levelXpGranted`);
    aynı bölümü tekrar bitirmek 0 XP, daha iyi bitirmek yalnızca farkı
    veriyor. Quiz soru başına bir kez ödüyor (`quizXpAwarded` +
    `quizXpPaid` tavanı).
  - **Geri alınan hamle XP bırakmaz** — anlık görüntüyle değil YAPIYLA:
    XP'nin hiçbir yazıcısı geri alınabilir bir ana bağlı değil.
  - **Kayıt sürüm 4:** `xp`, `levelXpGranted`, `quizXpAwarded`,
    `quizXpPaid`, `badges`, `rankCelebrated`, `xpBackfillDone`. Geriye
    dönük hesap yalnızca kaydedilmiş veriden (tamamlanmış bölüm, keşfedilen
    tarif, `quizCorrect`); puan payı verilmez çünkü bölüm başına kazanılan
    puan hiç kaydedilmedi.
  - **Kutlama** `RankUpPanel`: iki sahnede de kurulu, ölçülü (tam ekran
    parlama yok, döngü yok, dokununca kapanır, **bir kez** gösterilir).
  - **Görünür yerler:** sonuç kartında "+N XP" satırı (kart 1500 → 1600),
    hub profil şeridinde rütbe adı + XP çubuğu.
  - **Rozet görselleri** `docs/ui-kit/badges.png` — kullanıcı onayı bekliyor;
    glifler henüz `Assets`'e alınmadı (rozet duvarı 2.3'ün işi).
  - **Araştırma Puanı** `docs/ECONOMY_PROPOSAL.md` — tasarım onaylandı,
    kod yazılmadı.
- **Üç yıldız** (Adım 2.2, PR açık): `Progression/StarRules` (kural) +
  `StarService` (muhasebe).
  - **Bit maskesi, sayı değil:** ★2 kaçıp ★3 kazanılabiliyor ve ekranda
    doğru yuva doluyor.
  - Katalizörün **bedava** Joker hakkı ★3'ü bozmuyor; geri alma hamleyi
    geri alıyor ama yardım bayrağını almıyor; **serbest modda yıldız yok**
    (ölçüldü: orada kazanma ekranı zaten gelmiyor).
  - **Hamle sınırları ölçümle** (`Tools/sim_stars.py`, 2000 tohum,
    derinlik-2): kazanan oyunların %75'i. Botun gücü sınırı değiştirmiyor
    (±1 hamle), yani çözücüye duyarsız.
  - Kayıt sürüm 5: `levelStars` (OR ile birikir), `levelBestMoves` (MIN),
    `starBackfillDone`. Geriye dönük hesap yalnızca ★1 verir.
  - Yıldız XP'si yıldız başına bir kez (maskeden bedava çiftlik koruması).
  - Görünür yerler: sonuç kartı (yıldızlar + "37/15" hamle kutusu + tek
    satırlık yönlendirme), hub kahraman kart, bölüm haritası düğümleri.

---

## 2. Son ölçülen paket ve build ayarları

| | Değer |
|---|---|
| APK (ölçüm build'i) | 31.533.648 bayt (**30,07 MiB**) |
| AAB (ölçüm build'i) | 31.444.764 bayt (**29,99 MiB**) |
| Karşılaştırma: v1 | 46.535.160 bayt (44,38 MiB) |
| Dokular | toplam kullanıcı asset'inin ~%90'ı |

| Ayar | Değer |
|---|---|
| Scripting backend | IL2CPP |
| Target architectures | **ARM64** (`AndroidTargetArchitectures: 2`) |
| Target API Level | **36** |
| Minimum API Level | 22 |
| Paket adı | `com.hekimsefkan.nexum` |
| versionName / versionCode | 1.0 / 1 |
| Ekran yönü | Portrait |
| İmzalama | Custom keystore (yol + alias ProjectSettings'te, **şifreler depoda değil**) |

> Yayın paketi batch mode'da alınmaz: imzalı AAB Unity Editor'de üretilir (`RELEASE_CHECKLIST.md` 1.6). `NexumBuild` ile alınan paketler yalnızca ölçüm içindir.

---

## 3. Açık maddeler

### (a) Teknik
- **`extractNativeLibs` / custom gradle template** — AAB indirme boyutu için `false` tercih edilir; custom gradle template Unity sürüm yükseltmelerinde elle bakım gerektirdiği için uygulanmadı.
- **Kaynak çözünürlüğü yetersiz görseller** — avatarlar (1024 kaynak / 724 birim kullanım), `arkaplan` (941×1672), `grid.png` (783), `gamepanel` (1536). Import ayarıyla çözülmez; daha büyük kaynak görsel gerekir. Validator bu durumda bilerek uyarmaz.
- **Kombo yazısının konumu** — şu an grid ile skor arasındaki sabit bantta (merkez y = 328). Oyun hissi bozuk bulunursa hazır alternatif: `UIManager.ShowComboText` içinde sabit `posY` yerine `spawnPosition.y`'yi `Mathf.Clamp` ile banda sıkıştırmak; yazı birleşmenin yüksekliğinde doğar, yalnızca sınırı aşmaz.
- **Beher etiketi** — `BeakerGoalPrefab`'ın `AmountText` kutusu 120×80 ama TMP iki satır için 91 birim istiyor; etiket kabın 22 birim altına taşıyor. Skor yatayda kaydırılarak çözüldü, prefab'a dokunulmadı.

### (b) Oyun mantığı

**FAZ 4 — KİMYA DOĞRULUĞU TURU (karar: 15 Aralık 2026, henüz yapılmadı):**
- **Atom sayısını korumayan 4 tarif:** C₂ + O₂ → CO, Cl₂ + Na → NaCl, H₂ + N₂ → NH₃, NH₃ + O₂ → NO. **Kararsız ara ürünler (NH, C₂, Fe₂) ile birlikte TEK turda** ele alınacak; ayrı ayrı düzeltilmez.
- **Zincirleme etkiler (tur bunların hepsini kapsamak zorunda):** L4 hedef yolu (NH₃); taş seviyeleri; denge (`Tools/sim_balance.py`, `docs/BALANCE_ANALYSIS.md`) ve yıldız hamle sınırlarının yeniden kalibresi; XP/RP tahminleri (arz tavanı ve yükseltme listesi oranı); günlük bulmaca üreteci — katalog değişince geçmiş bulmacalar değişmesin diye **dondurulmuş katalogla üreteç sürüm 2** (sürüm 1 eski kataloğu taşır; `docs/DAILY_PUZZLE.md` 7).
- **Kabul edilen eksik (Faz 4'te çözülene kadar):** tarif defteri bugün bu dört tarifi denklem gibi gösteriyor; atom sayısı tutmayan denklemler öğretici bir eksik olarak kabul edildi. Günlük bulmacanın bilgi türleri (Formül bilmecesi, Kazayı bul) bu dört tarifi ve kararsız ara ürünleri zaten dışlıyor.
- **Bulmaca numarasının başlangıç tarihi yayın gününe çekilecek (Faz 7).** Yalnız numara değişir; içerik tarihten üretildiği için aynı kalır. *Not (3.1 uygulaması):* tür takvimi bulmaca numarasından türüyor (`DailySchedule.TypeFor`), yani başlangıç tarihi kayarsa günün TÜRÜ de kayar; içerik tohumu tarihten geldiği için tahta/hedef aynı kalsa bile tür değişirse bulmaca değişir. Bu, Faz 7'den önce karara bağlanmalı: ya tür takvimi tarihten (sabit eski epoch'tan) hesaplanır ya da değişiklik üreteç sürümü artırılarak yapılır.


**13. turda kapandı (dal: `core-loop`, PR açık — cihaz testi bekliyor):**
- **Kayma** — taşlar duvara / engele kadar kayıyor; aynı hamlede üretilen bileşik ikinci kez birleşmiyor.
- **Spawn** — melez kural: birleşmesiz her 2 hamlede bir taş, her modda. Entropi ceza taşı yalnızca Normal + Sınav modunda.
- **Aynı element tarifleri** — N+N→N₂, Cl+Cl→Cl₂, C+C→C₂ ve tüketicileri eklendi (tablo 21 satır). Na₂ / Ca₂ bilerek eklenmedi.
- **Undo** — skor, hedef sayaçları, entropi, spawn sayacı ve toplam sentez geri alınıyor; geçersiz hamle snapshot bırakmıyor.
- **Kazanma ekranı** — `hasWon` bayrağıyla bir kez tetikleniyor.
- ~~**`TotalScore`**~~ — 13. turda canlandırıldı, **2.6'da KALDIRILDI** (ölü kayıttı; yerini Araştırma Puanı aldı).
- **`Shift()` refactor'ü** — dört kopya blok tek döngüde; parmak izi testiyle davranışın aynı kaldığı kanıtlandı.

**Faz 2'ye devredilenler:**
- **Yıldızlar (2.2).** Üç yıldızlık yer hem kahraman kartta hem bölüm sonu sonuç kartında KURULU ama `HubFeatures.Stars` / `ResultCard.starsEnabled` ile gizli. Yıldız XP'si (`ProgressionTable.StarXp = 20`) ve "Üç Yıldızlı Bölüm" rozeti de tanımlı ama `XpSources.Stars` / `Badges` ile kapalı; 2.2'de tek satır açılır.
- ~~**XP'nin kaynağı — KURAL.**~~ **2.1'de UYGULANDI:** XP `LevelRun.EarnedScore`'dan besleniyor, `HubFeatures.RankAndXp` açıldı.
- ~~**`totalScore` hâlâ ÖLÜ-KAYIT.**~~ **2.6'da KALDIRILDI** (`saveVersion` 7, alan ve `AddLevelScore` silindi); yerini Araştırma Puanı aldı.
- ~~**L4–L7 dengesi — ANALİZ BİTTİ, uygulama bekliyor.**~~
  **3 Aralık 2026'da UYGULANDI** (`balance-apply`, PR açık). Teşhis
  (kaybetmelerin %100'ü tahta dolması; L3 → L4 adımı dört şeyi aynı
  anda değiştiriyor) ve seçenek tabloları `docs/BALANCE_ANALYSIS.md`
  1–5'te; uygulama, referans bot ve L7 kararı 6'da. Kalan tek açık
  madde: cihaz testi. Hamle sınırı tablosu 8 Aralık 2026'da
  ONAYLANDI ve **L4 f=0,25'te KALIYOR** (aynı gün);
  bkz. `docs/BALANCE_ANALYSIS.md` 6.8.

**2.1'de ONAYLANAN (25 Kasım 2026):**
- **Rütbe adları ve eşikleri** — `docs/DESIGN_TOKENS.md` 12.1 / 12.2.
  Çırak 0 · Stajyer 150 · Laborant 400 · Araştırmacı 800 · Kimyager 1400 ·
  Baş Kimyager 2400 · Nobel Adayı 4000. Üç çelişki de karara bağlandı:
  "Baş Kimyager" merdivende kaldı, "Doçent" alınmadı, "Stajyer Kimyager"
  ölçüm sonucu "Stajyer"e kısaldı.
- **Rozet listesi ve görselleri** — `docs/ui-kit/badges.png`,
  `docs/DESIGN_TOKENS.md` 12.4. Dokuz rozet; üçü açık, altısı tanımlı ama
  kazanılamaz. Glifler `Tools/ui-kit/badges/` altında, **Assets'e 2.3'te
  alınacak** (bugün rozeti gösteren ekran yok).
- **Araştırma Puanı tasarımı** — `docs/ECONOMY_PROPOSAL.md` bölüm 4.
  Üç karar: kozmetik kapsamda ama yalnızca kitten üretilebilenler
  (mentor portre seti listeden düştü), **iade yok**, ve liste bugünkü
  arza sığar (arz 491 RP, liste 470 RP). **KOD YAZILMADI** — uygulama
  ayrı bir adım ve oyun hissini değiştiren kısmı (ipucu bedeli, geri
  alma hakkı, katalizör eşiği, başlangıç taşı yükseltmelere bağlanıyor)
  kendi analiz + onay turunu ister.

2.1'de onay bekleyen bir şey KALMADI; PR #31 birleşti.

**2.2'de UYGULANDI:** üç yıldız. `HubFeatures.Stars`,
`ResultCard.starsEnabled` ve `XpSources.Stars` açıldı; "Üç Yıldızlı
Bölüm" rozeti kazanılabilir oldu. Hamle sınırları 8 / 11 / 15 / 33 /
29 / 28 / 37 — **25 Kasım 2026'da ONAYLANDI**
(`docs/DESIGN_TOKENS.md` 13.3).

**2.2'den ONAY BEKLEYEN TEK ŞEY:** cihaz testi; PR #32 birleştirilmedi.

**2.3'e devredilenler:** profil panelinin yeniden yapımı (rozet duvarı,
kesin XP sayısı, **varsayılan oyuncu adının düzeltilmesi**).
**HEPSİ 5 Aralık 2026'da KAPANDI** — aşağıdaki liste ne istendiğini ve
ne yapıldığını birlikte tutuyor.

**2.3 için açık maddeler (2.2'de kayda geçirildi) — KAPANDI:**

1. **Varsayılan oyuncu adı** `CodeStrings.ProfileDefaultName`:
   "Baş Kimyager" → **"Gözlemci"**. Gerekçe: "Baş Kimyager" 6. rütbenin
   adı; adsız oyuncuda profil şeridinde ad ve rütbe alt alta çakışıyor
   (`docs/device-shots/ana-menu_1080x1920.png`). "Gözlemci" kayıt
   ekranındaki "Gözlemci Kaydı (İsimsiz Ağ)" metniyle de tutarlı.
2. **Rozet düzeltmeleri** (`Tools/generate_icons_family.py` →
   `docs/ui-kit/badges.png`):
   - "Tüm Tepkimeler" ile "Ansiklopedi Kurdu" **aynı defter glifini**
     kullanıyor; ikisi yan yana ayırt edilemiyor. "Tüm Tepkimeler"
     tepkime/ok glifi almalı (ok sembolü zaten
     `Tools/generate_arrow.py` ile çizili).
   - Seri rozetlerinin glifi damla gibi okunuyor; **Bunsen alevi**
     olmalı.
   - 7 / 30 / 100 gün kademeleri aynı görünüyor; **bronz / gümüş /
     altın çerçeveyle** ayrışmalı.
   - Glifler çerçeveye göre küçük kalıyor; **büyütülmeli**.
   - Sözlükteki rozet adlarında **Türkçe harfler doğrulanmalı**
     (kanıt sayfası ASCII çiziyor, oyundaki TMP etiketi değil).
3. **Rozet görünürlük kuralı:** özelliği henüz olmayan rozetler (gün
   serisi, günlük bulmaca, ansiklopedi) oyunda **GİZLİ** — hub'daki
   "uygulanmamış giriş tamamen gizli" kuralıyla aynı. Kazanılabilir
   ama henüz kazanılmamış olanlar **siluet** gösterilir. (Kanıt sayfası
   hepsini gösteriyor; o bir tasarım belgesi, oyun ekranı değil.)
Rozet duvarı için üç somut adım `docs/DESIGN_TOKENS.md` 12.4 sonunda:
glifleri `NexumKitImport` ile içeri al, `NexumAtlasBuilder` listesine
ekle, çerçeve zaten içeride. Rozetler 2.1'den beri sessizce kazanılıyor,
yani duvar açıldığında geçmiş hazır.
Sonuncusu artık bir AÇIK MADDE, tasarım sorusu değil: rütbe merdiveni
"Baş Kimyager"i içerecek şekilde onaylandı, `CodeStrings.ProfileDefaultName`
ise hâlâ aynı metni varsayılan oyuncu adı olarak kullanıyor; adsız
oyuncuda ikisi şeritte alt alta görünüyor
(`docs/device-shots/ana-menu_1080x1920.png`).

**2.3'ün cevapları (5 Aralık 2026):**

1. **Varsayılan ad** "Gözlemci" oldu. **Göç YAZILMADI ve bu bir eksik
   değil:** varsayılan ad kayda hiçbir zaman yazılmıyor, adsız oyuncuda
   ekran onu sözlükten okuyor (`CodeStrings.ProfileDefaultName`). Yani
   "Baş Kimyager"i kaydında taşıyan tek oyuncu onu KENDİ YAZMIŞ
   olandır — brifin "kendi seçtiği adı ASLA değiştirme" kuralı gereği
   dokunulmadı. Göç kodu yazmak, ayırt edilemeyen iki durumu aynı
   saymak olurdu.
2. **Rozet düzeltmelerinin hepsi yapıldı:** "Tüm Tepkimeler" kendi
   tepkime/ok glifini aldı; seri rozetleri Bunsen alevi; 7/30/100
   bronz/gümüş/altın çerçeveyle ayrıştı; glifler tuvalin %78'ini
   dolduracak şekilde ÖLÇÜLEREK büyütüldü; Türkçe harfler kanıt
   sayfasında artık sözlükten okunuyor (ASCII kopya yok).
   Glifler `Assets/Art/Icons/Badges` altına alındı ve
   `NexumAtlasBuilder` listesine girdi (12.4'ün üç adımı tamam).
3. **Görünürlük kuralı uygulandı:** kazanılabilir-kazanılmamış rozet
   siluet (dokununca nasıl kazanılacağı yazıyor), özelliği olmayan
   rozet TAMAMEN gizli. Bugün duvarda dört rozet var.
   Ölçüm: `BadgeWallTests`.

**2.3'te ayrıca bulunup düzeltilenler (brifte yoktu):**
- **Kimlik kartında İKİNCİ bir yalan satırı vardı:** "Mentor: ..."
  sahneye elle yazılmıştı ve gerçek mentoru göstermiyordu. Artık
  kayıttan okunuyor.
- **En üst rütbenin çerçevesi bir altındakinden SÖNÜK çıkıyordu:**
  `gold_plus` kitin "selected" durumundan geliyordu, o durum kenarı
  camgöbeğine karıştırıyor. Metal rollerinde üstünlük artık tonu
  değiştirerek değil ışıklandırarak anlatılıyor; merdiven luminansla
  ölçülüyor (`Tools/render_rank_proof.py` artmıyorsa hata verir).
- **Pivot merkez tuzağı:** (0.5,1) anchor'da `y = -8` yazmak 150
  birimlik çerçevenin üst yarısını hücrenin dışına taşırıyordu
  (dokuz rozet yuvası + iki buton).

**Faz 3'e devredilenler:** günlük bulmaca kartı ve gün serisi rozeti (kurulu, `HubFeatures.DailyPuzzle` / `Streak` ile gizli). Günlük bulmaca, `docs/ECONOMY_PROPOSAL.md`'ye göre Araştırma Puanı'nın tek YENİLENEBİLİR kaynağı olacak. **Kabul kriteri (2.1'de karara bağlandı):** günlük bulmaca turu RP ARZINI ve YENİ YÜKSELTME MADDELERİNİ birlikte getirir. Tek başına arz eklemek, %100 tamamlayan oyuncuda zaten susan para birimini daha hızlı biriktirmek demek olur (ECONOMY_PROPOSAL 2.4, madde 3).

**Faz 5'e devredilenler:** KAYNAMA NOKTASI · SONSUZ LAB · HAFTANIN DENEYİ mod kartları ve mentor ikonu (kurulu, gizli). Quiz bankasındaki 36 sorunun etiketleri (konu · zorluk · ilgili bileşik) KAYNAMA NOKTASI'nın süzme verisi olarak hazır.

**Faz 6'ya ertelenenler:** İngilizce çeviri (sözlükte 184 anahtar, 165'i çevrilmedi) ve `docs/NEXT_3B.md`'deki görsel/temizlik notları.

**Açık kalanlar:**
- ~~**L4–L7 dengesi**~~ — **uygulandı** (`docs/BALANCE_ANALYSIS.md` 6).
  Yeniden ayarlananlar bitti: yıldız hamle sınırları (8 Aralık 2026'da
  ONAYLANDI), rütbe süre tahminleri, bölüm çözülebilirliği kapısı.
- **L7 %27'de kaldı** (hedef eğri %45 diyordu). Yalnızca spawn
  ağırlığıyla ulaşılabilen tavan bu; %45 ancak hedef sayısını bire
  indirerek gelir (%42,6) ve bu içerik değişikliği **bilinçli olarak
  yapılmadı**. İleride istenirse ölçüm hazır: `BALANCE_ANALYSIS` 6.3.
- **Joker / revive silme hatası** — `DOKill` ile iptal olan `Destroy`.
- **Entropi uyarısının yanlış metne yazılması.**
- **İstatistiklerin anlamı** — "TEORİK BAŞARI" yalnızca ikinci şans quizi cevaplanınca değişiyor; "LABORATUVAR KAZASI" oyuncuya ne anlattığı tasarım kararı bekliyor.
- **İçerik işleri** — mentor ipucu özelliği ve ansiklopedi metinlerinin genişletilmesi. (Bilgi kartları ayarı 1.5'te bağlandı, quiz bankası 36 soruya çıktı.)

### (c) Yayın
- **Play Console adımları** — mağaza listesi, içerik derecelendirme anketi, Data safety formu, hedef kitle ve reklam beyanı, gizlilik politikası URL'si. Tüm adımlar `docs/RELEASE_CHECKLIST.md` bölüm 2'de.
- **Gizlilik politikası yayını** — `docs/privacy-policy.html` depoda hazır; GitHub Pages **henüz açılmadı**. Açıldığında adres: `https://hekimsefkan.github.io/NEXUM/privacy-policy.html`
- **Ekran görüntüleri** — en az 2, en çok 8 telefon görüntüsü gerekiyor; henüz alınmadı. Editor'den almak için *NEXUM → Ekran Görüntüsü Al (1080×1920)* (`Ctrl+Shift+S`).
- **Mağaza görselleri** — ikon (512×512, 32-bit) ve öne çıkan görsel (1024×500) hazır: `Tools/store/`.
- ⚠️ **Keystore uyarısı** — release keystore dosyası ve şifreleri kaybedilirse bu uygulamaya **bir daha güncelleme yayınlanamaz**. Keystore depoya konmaz, en az iki güvenli yerde yedeklenir, şifreler parola yöneticisinde tutulur. Unity her açılışta şifreleri yeniden ister.

---

## 4. Yeniden başlarken

1. **Önce oku:** proje kökündeki `CLAUDE.md` (kurallar, alınan kararlar, kapsam dışı listesi) ve bu dosya.
2. **Unity Editor kapalı olmalı** — `.unity`, `.prefab`, `.asset` ve `ProjectSettings` düzenlemelerinden önce teyit edilir.
3. **Doğrulama komutları** (Windows PowerShell, proje kökünden):
   ```powershell
   & "C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -nographics -quit -projectPath "C:\Projects\NEXUM" -executeMethod NexumValidation.Run -logFile "C:\Projects\NEXUM\Logs\validate.log" | Out-Null
   Select-String -Path "C:\Projects\NEXUM\Logs\validate.log" -Pattern "NEXUM_VALIDATION|error CS" | ForEach-Object { $_.Line }
   ```
   ```powershell
   & "C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -runTests -projectPath "C:\Projects\NEXUM" -testPlatform PlayMode -testResults "C:\Projects\NEXUM\Logs\tests.xml" -logFile "C:\Projects\NEXUM\Logs\tests.log" | Out-Null
   Set-Location "C:\Projects\NEXUM"; git status --short
   ```
   Beklenen: `NEXUM_VALIDATION: OK` + 0 uyarı, PlayMode **192/192** (2.1 ölçümü). PlayMode testi `ProjectSettings.asset` içindeki `runInBackground` değerini 1 yapar; commit etmeden `git restore` ile geri alınır.
4. **Dal ve PR akışı:** `main`'den yeni bir dal aç (`git switch -c <konu>`), her adımı ayrı commit et, push edip PR aç. Cihazda görsel doğrulama gerektiren değişiklikler kullanıcı test etmeden birleştirilmez; belge/ayar değişiklikleri validator + testler temizse birleştirilebilir. `main`'e doğrudan commit, force push ve geçmiş yeniden yazma yok.
6. **Geliştirici paneli (cihazda ilerlemeyi ayarlamak için).**
   Yalnızca **Development Build** işaretiyle alınan pakette ve
   editörde vardır; yayın paketinde derlenmez.
   - **Açılış:** logoya **3 saniye içinde 5 kez** dokun (hem ana menüde
     hem oyunda; logo iki sahnede de `Logo` adında). Beşinci dokunuşta
     panel açılır, tekrar beş kez dokunmak kapatır. Yavaş dokunmak
     açmaz — pencere dolunca sayma baştan başlar.
   - **Ne ayarlanır:** XP (kutudan, ±100 ile ya da yedi rütbe eşiğinden
     tek dokunuşla), kaç bölüm açık, bölüm başına üç yıldızın her biri
     (bit bit, kaldırmak da dahil), dört kazanılabilir rozet, rütbe
     kutlamasının tekrar gösterilmesi.
   - **Ne ayarlanmaz ve NEDEN:** `available = false` rozetler (Faz 3/4)
     — oyunun üretemeyeceği bir kayıt doğardı. Ömür boyu sayaçlar
     (sentez, kaza, quiz) ve çiftlik defterleri — panel XP'yi doğrudan
     yazar, kazanma yollarını taklit etmez. Yani panelle 4000 XP'ye
     çıkmak, aynı bölümü tekrar bitirince XP kazandırmaz.
   - **"KAYDI SIFIRLA"** iki adımlı onayla `SaveService.ResetAll()`
     çağırır: profil, ilerleme, yıldız, rozet ve ayarların hepsi gider.
   - Paket almak için Build Settings → **Development Build** açılır;
     **yayın paketi bu işaret KAPALI alınır**
     (`docs/RELEASE_CHECKLIST.md`). İşaret açık kalırsa validator FAIL
     verir.

7. **Ölçmeden düzeltme yok:** yerleşim sorunlarında `Assets/Tests/PlayMode/LayoutProbeTests.cs` çalışma zamanı dikdörtgenlerini referans birimiyle loglar; sahnedeki kayıtlı değerler TMP ve layout grupları yüzünden yanıltabilir.
