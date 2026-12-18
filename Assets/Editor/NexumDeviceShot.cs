using System.Collections.Generic;
using System.IO;
using System.Linq;
using Nexum.Daily;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// GERÇEK ekran görüntüsü: Unity'nin kendi render'ı, istenen canvas
/// boyutunda, batch mode'da.
///
/// NEDEN GEREKLİ: batch mode her zaman 640×480 yüzeyle açılır ve
/// <c>-screen-width</c> işlemez. <c>LayoutCheck</c> bu yüzden hedef boyutu
/// SafeAreaRoot'a DAYATIYOR — ama Canvas 640×480 kalıyor, yani
/// CanvasScaler'ın ölçeği ve canvas'a bağlı her hesap gerçek cihazdakinden
/// FARKLI çıkıyor. Burada Canvas bir kameraya bağlanıp kamera hedef boyutta
/// bir RenderTexture'a çizdiriliyor; böylece CanvasScaler cihazdaki gibi
/// çalışıyor ve gördüğümüz şey oyunda görülecek şey oluyor.
///
/// Sahneler DEĞİŞTİRİLMEZ: açılır, bellekte düzenlenir, render alınır,
/// kaydedilmeden kapatılır.
///
/// Batch: Unity.exe -batchmode -quit -executeMethod NexumDeviceShot.Run
///        (-nographics VERİLMEZ; render bağlamı gerekir)
/// </summary>
public static class NexumDeviceShot
{
    private const string Tag = "NEXUM_DEVICESHOT";
    // 3.6: NEXUM_SHOT_DIR ile çıktı klasörü değiştirilir (önce/sonra karşılaştırması
    // aynı ekranları ayrı klasörlere yazar); varsayılan docs/device-shots.
    private static string OutDir
    {
        get
        {
            string d = System.Environment.GetEnvironmentVariable("NEXUM_SHOT_DIR");
            return string.IsNullOrEmpty(d) ? "docs/device-shots" : d;
        }
    }

    private static readonly Vector2Int[] Boyutlar =
    {
        new Vector2Int(1080, 1920),
        new Vector2Int(1440, 1920),
    };

    /// <summary>
    /// CLAUDE.md'nin dört canvas boyutu: 1080x1920 / ~1080x2114 / ~1080x2300 / 1440x1920.
    /// <c>NEXUM_SHOT_BOYUT=4</c> ile seçilir (varsayılan iki boyut; eski görüntüler değişmez).
    /// </summary>
    private static readonly Vector2Int[] DortBoyut =
    {
        new Vector2Int(1080, 1920),
        new Vector2Int(1080, 2114),
        new Vector2Int(1080, 2300),
        new Vector2Int(1440, 1920),
    };

    public struct Ekran
    {
        public string ad;
        public string scene;
        public string[] ac;      // açılacak obje yolları (Canvas altından)
        public string[] kapa;    // kapatılacak obje yolları
        public bool tahtayiDoldur;
        public bool ansiklopediyiDoldur;
        public bool geriBildirim;

        // 1.5: quiz paneli iki hâlde gösterilir (soru / açıklamalı cevap) ve
        // duraklat kartı bilgi kartları kapalıyken de alınır.
        public int quiz;                  // 0 yok, 1 soru, 2 açıklamalı cevap
        public bool bilgiKartlariKapali;

        // 1.6b: bölüm sonu sonuç kartı. 0 yok, 1 yeni tepkimeli bölüm,
        // 2 yeni tepkime keşfedilmemiş bölüm (ikisi farklı metin gösterir).
        public int sonucKarti;

        // 1.7: ana menü hub'ı. 0 yok, 1 bugünkü bayraklar, 2 hepsi açık.
        public int hub;

        // 2.1: rütbe atlama kutlaması (sonuç kartının üstünde).
        public bool kutlama;

        // 2.2: sonuç kartındaki yıldız senaryosu.
        //   0 varsayılan (sınır aşıldı, yardımsız -> 1. ve 3. yıldız)
        //   1 üç yıldız, 2 yalnızca birinci yıldız (sınır aşıldı + ipucu)
        public int yildiz;

        // 2.5: bölüm haritası senaryosu.
        //   0 yok · 1 YENİ oyuncu · 2 ORTA (ilk üç bölüm bitmiş) · 3 hepsi ★★★
        public int harita;

        // 2.5: önizleme kartı hangi bölümle açılsın? (0 kapalı, yoksa bölüm+1)
        public int onizleme;

        // 2.5: kilitli düğüme dokunulmuş hâli (bandda uyarı satırı).
        public bool haritaKilit;

        // 2.3: profil paneli senaryosu.
        //   0 yok, 1 YENİ oyuncu (boş durumlar), 2 İLERLEMİŞ oyuncu
        public int profil;

        // 2.3: profil kaydırmasının oranı (0 en üst, 1 en dip). Rozet
        // duvarı viewport'un altında kaldığı için ayrı bir görüntü gerekli.
        public float profilKaydirma;

        // 2.3: mentor seçici profilin ÜSTÜNDE açılır.
        public bool mentorSecici;

        // 2.4: Laboratuvarım (koleksiyon vitrini).
        //   0 yok, 1 DOLU vitrin (her bileşik üretilmiş), 2 BOŞ vitrin
        public int lab;

        /// <summary>Vitrin kaydırmasının oranı (0 en üst, 1 en dip).</summary>
        public float labKaydirma;

        // 2.6: Laboratuvar Donanımı (Laboratuvarım'ın en üstü).
        //   0 yok, 1 ORTA hâl (katalizör 1. basamak alınmış, bakiye var),
        //   2 satın alma ONAY KARTI açık (katalizör 2. basamak için)
        //   3 Donmuş Numune satın alma ONAY KARTI açık (3.4)
        //   4 Donmuş Numune satırı: bir adet satın alınmış (stok 1 / 2), liste kaydırılmış
        public int donanim;

        // 3.3: günlük takvim paneli. 0 yok
        //   1 DOLU (epoch sonrası: çözülmüş / kaçırılmış / bugün / kilitli, numune kullanılmış)
        //   2 BOŞ (epoch sonrası, hiç çözüm yok)
        //   3 epoch ÖNCESİ (bugünün ayı, geçmiş kilitli)
        //   4 geliştirici panelinden SAHTE SAAT (+1 ay), panelin kendi yolu
        //   5 ayın BÜTÜN günleri çözülmüş: ay başlığında TAMAMLANDI işareti (3.4)
        public int takvim;

        // 3.3: hub günlük kartı. 0 kayıt temiz + gerçek saat · 1 çözülmemiş, seri yok ·
        //   2 çözülmüş, 4 günlük seri · 3 Donmuş Numune bildirimi
        public int hubGunluk;

        // 3.2: bulmaca ekranları. 0 yok · 1 Hedefli sentez · 2 Eksik tarif · 3 Zincir
        //      4 Formül bilmecesi · 5 Kazayı bul
        public int bulmaca;

        // 3.2: 0 oynanıyor · 1 çözüldü · 2 başarısız (hamle bitti) · 3 yanlış cevap (ızgarasız)
        public int bulmacaDurum;

        // 3.4: çözüm ekranlarında (bulmacaDurum 1) EN KÖTÜ ödül metni: ay bu çözümle
        // tamamlanır, ×10 rozeti de kazanılır -> ödül satırı + rozet + ay (üç satır).
        public bool odulAyDolu;

        // 3.5: günlük hatırlatma. 0 yok · 1 panel, AÇIK 20:00 · 2 panel, KAPALI · 3 panel, izin REDDEDİLDİ
        //      4 ana menüde izin gerekçe kartı · 5 Ayarlar, satır "20:00" · 6 Ayarlar, satır "Kapalı"
        public int hatirlatma;

        // 3.5: sonuç kartında "Kopyalandı" bildirimi görünür.
        public bool kopyalandi;

        // 3.6: Deney Föyü (öğretici) paneli. 0 yok, N = N. bölümün föyü (1..7).
        public int foy;
    }

    public static readonly Ekran[] Ekranlar =
    {
        new Ekran { ad = "ana-menu", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MainMenuPanel" },
                    kapa = new[] { "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel" },
                    hub = 1 },

        // Faz 2/3/5 bayrakları açıldığında hub'ın nasıl duracağı: yerleşim
        // o gün yeniden ölçülmesin diye bugünden görüntüleniyor.
        new Ekran { ad = "ana-menu-tum-bayraklar", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MainMenuPanel" },
                    kapa = new[] { "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel" },
                    hub = 2 },

        new Ekran { ad = "ayarlar", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/SettingsPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel" },
                    hatirlatma = 6 },

        new Ekran { ad = "nasil-oynanir", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/HowToPlayPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel" } },

        new Ekran { ad = "tarif-defteri", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/RecipeBookPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel" } },

        new Ekran { ad = "oyun", scene = "Assets/Scenes/Game.unity",
                    ac = new string[0],
                    kapa = new[] { "PausePanel", "QuizPanel", "GameOverPanel", "LevelCompletePanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel" },
                    tahtayiDoldur = true },

        new Ekran { ad = "gecersiz-birlestirme", scene = "Assets/Scenes/Game.unity",
                    ac = new string[0],
                    kapa = new[] { "PausePanel", "QuizPanel", "GameOverPanel", "LevelCompletePanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel" },
                    tahtayiDoldur = true, geriBildirim = true },

        new Ekran { ad = "ansiklopedi", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/EncyclopediaPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ProfilePanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/EncyclopediaPanel/ElementDetailPanel" },
                    ansiklopediyiDoldur = true },

        new Ekran { ad = "mentor-karti", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/RegistrationPanel",
                                 "SafeAreaRoot/RegistrationPanel/MentorDetailPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ProfilePanel", "SafeAreaRoot/EncyclopediaPanel",
                                   "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/RegistrationPanel/IDCardPanel" } },

        new Ekran { ad = "quiz", scene = "Assets/Scenes/Game.unity",
                    ac = new[] { "QuizPanel" },
                    kapa = new[] { "PausePanel", "GameOverPanel", "LevelCompletePanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel" },
                    tahtayiDoldur = true, quiz = 1 },

        new Ekran { ad = "quiz-aciklama", scene = "Assets/Scenes/Game.unity",
                    ac = new[] { "QuizPanel" },
                    kapa = new[] { "PausePanel", "GameOverPanel", "LevelCompletePanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel" },
                    tahtayiDoldur = true, quiz = 2 },

        new Ekran { ad = "duraklat", scene = "Assets/Scenes/Game.unity",
                    ac = new[] { "PausePanel" },
                    kapa = new[] { "QuizPanel", "GameOverPanel", "LevelCompletePanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel" },
                    tahtayiDoldur = true },

        // 1.6a: kurucu sapması düzeltilirken "görünür sonuç değişmedi"
        // iddiası bu üç ekranın piksel karşılaştırmasıyla kanıtlanıyor.
        // Sapan kurucuların dokunduğu her obje bu karelerde görünüyor:
        // Backdrop + 21 LockIcon + BackButton (tarif defteri, iki sahne) ve
        // CloseButton (ansiklopedi ayrıntı kartı, iki sahne).
        new Ekran { ad = "tarif-defteri-oyun", scene = "Assets/Scenes/Game.unity",
                    ac = new[] { "SafeAreaRoot/RecipeBookPanel" },
                    kapa = new[] { "PausePanel", "QuizPanel", "GameOverPanel", "LevelCompletePanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel", "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true },

        new Ekran { ad = "ansiklopedi-detay", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/EncyclopediaPanel",
                                 "SafeAreaRoot/EncyclopediaPanel/ElementDetailPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ProfilePanel", "SafeAreaRoot/LevelSelectionPanel" },
                    ansiklopediyiDoldur = true },

        new Ekran { ad = "ansiklopedi-detay-oyun", scene = "Assets/Scenes/Game.unity",
                    ac = new[] { "SafeAreaRoot/ElementDetailPanel" },
                    kapa = new[] { "PausePanel", "QuizPanel", "GameOverPanel", "LevelCompletePanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel", "SafeAreaRoot/RecipeBookPanel" },
                    tahtayiDoldur = true },

        new Ekran { ad = "sonuc-karti", scene = "Assets/Scenes/Game.unity",
                    ac = new[] { "LevelCompletePanel" },
                    kapa = new[] { "PausePanel", "QuizPanel", "GameOverPanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, sonucKarti = 1 },

        new Ekran { ad = "sonuc-karti-tepkimesiz", scene = "Assets/Scenes/Game.unity",
                    ac = new[] { "LevelCompletePanel" },
                    kapa = new[] { "PausePanel", "QuizPanel", "GameOverPanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, sonucKarti = 2 },

        // 2.2: sonuç kartının üç yıldız hâli. Varsayılan görüntü
        // (sonuc-karti) zaten 1. ve 3. yıldızı gösteriyor — yıldızların
        // BAĞIMSIZ olduğunu en iyi o anlatıyor.
        new Ekran { ad = "sonuc-karti-uc-yildiz", scene = "Assets/Scenes/Game.unity",
                    ac = new[] { "LevelCompletePanel" },
                    kapa = new[] { "PausePanel", "QuizPanel", "GameOverPanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, sonucKarti = 1, yildiz = 1 },

        new Ekran { ad = "sonuc-karti-tek-yildiz", scene = "Assets/Scenes/Game.unity",
                    ac = new[] { "LevelCompletePanel" },
                    kapa = new[] { "PausePanel", "QuizPanel", "GameOverPanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, sonucKarti = 1, yildiz = 2 },

        // --- 2.5 bölüm haritası: üç oyuncu hâli + önizleme + kilitli düğüm.
        // Harita üç farklı oyuncuda farklı görünüyor; durumları
        // geliştirici panelinin HAZIR DURUMLARI kuruyor, yani render'da
        // görülen durum cihazda tek dokunuşla kurulabilen durumla aynı.
        new Ekran { ad = "bolum-haritasi-yeni", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/LevelSelectionPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ProfilePanel", "SafeAreaRoot/EncyclopediaPanel" },
                    harita = 1 },

        new Ekran { ad = "bolum-haritasi-orta", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/LevelSelectionPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ProfilePanel", "SafeAreaRoot/EncyclopediaPanel" },
                    harita = 2 },

        new Ekran { ad = "bolum-haritasi-bitmis", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/LevelSelectionPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ProfilePanel", "SafeAreaRoot/EncyclopediaPanel" },
                    harita = 3 },

        new Ekran { ad = "bolum-onizleme", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/LevelSelectionPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ProfilePanel", "SafeAreaRoot/EncyclopediaPanel" },
                    harita = 2, onizleme = 4 },

        new Ekran { ad = "bolum-haritasi-kilitli", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/LevelSelectionPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ProfilePanel", "SafeAreaRoot/EncyclopediaPanel" },
                    harita = 2, haritaKilit = true },

        // 2.1: rütbe atlama anı. Kutlama sonuç kartının ÜSTÜNDE duruyor;
        // görüntü ikisini birlikte gösteriyor ki perdenin kartı nasıl
        // örttüğü görülebilsin.
        new Ekran { ad = "rutbe-atlama", scene = "Assets/Scenes/Game.unity",
                    ac = new[] { "LevelCompletePanel", "RankUpPanel" },
                    kapa = new[] { "PausePanel", "QuizPanel", "GameOverPanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, sonucKarti = 1, kutlama = true },

        // --- 2.3 profil paneli: iki oyuncu hâli + rozet duvarı + mentor seçici
        new Ekran { ad = "profil-yeni", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/ProfilePanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/MentorPickerPanel" },
                    profil = 1 },

        new Ekran { ad = "profil-ilerlemis", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/ProfilePanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/MentorPickerPanel" },
                    profil = 2 },

        // 3.6: profilin EN ALTI. Kaydırma sonunda son bölüm tam görünmeli (cihaz bulgusu:
        // "LABORATUVAR İSTATİSTİKLERİ kartı ekranın altında kesiliyor").
        new Ekran { ad = "profil-dip", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/ProfilePanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/MentorPickerPanel" },
                    profil = 2, profilKaydirma = 1f },

        new Ekran { ad = "profil-rozetler", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/ProfilePanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/MentorPickerPanel" },
                    profil = 2, profilKaydirma = 1f },

        new Ekran { ad = "profil-seri", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/ProfilePanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/MentorPickerPanel", "SafeAreaRoot/MyLabPanel" },
                    profil = 2, profilKaydirma = 1f },

        new Ekran { ad = "profil-seri-bos", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/ProfilePanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/MentorPickerPanel", "SafeAreaRoot/MyLabPanel" },
                    profil = 1, profilKaydirma = 1f },

        new Ekran { ad = "takvim-dolu", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/CalendarPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/MentorPickerPanel", "SafeAreaRoot/MyLabPanel" },
                    takvim = 1 },

        new Ekran { ad = "takvim-bos", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/CalendarPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/MentorPickerPanel", "SafeAreaRoot/MyLabPanel" },
                    takvim = 2 },

        new Ekran { ad = "takvim-epoch-oncesi", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/CalendarPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/MentorPickerPanel", "SafeAreaRoot/MyLabPanel" },
                    takvim = 3 },

        new Ekran { ad = "takvim-saat-kaydirilmis", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/CalendarPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/MentorPickerPanel", "SafeAreaRoot/MyLabPanel" },
                    takvim = 4 },

        new Ekran { ad = "takvim-ay-tamam", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/CalendarPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/MentorPickerPanel", "SafeAreaRoot/MyLabPanel" },
                    takvim = 5 },

        new Ekran { ad = "bulmaca-formul-cozuldu", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MainMenuPanel" },
                    kapa = new[] { "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel" },
                    hub = 1, bulmaca = 4, bulmacaDurum = 1, odulAyDolu = true },

        new Ekran { ad = "ana-menu-gunluk-cozulmedi", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MainMenuPanel" },
                    kapa = new[] { "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/MentorPickerPanel", "SafeAreaRoot/MyLabPanel" },
                    hub = 1, hubGunluk = 1 },

        new Ekran { ad = "ana-menu-gunluk-cozuldu", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MainMenuPanel" },
                    kapa = new[] { "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/MentorPickerPanel", "SafeAreaRoot/MyLabPanel" },
                    hub = 1, hubGunluk = 2 },

        new Ekran { ad = "ana-menu-numune", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MainMenuPanel" },
                    kapa = new[] { "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/MentorPickerPanel", "SafeAreaRoot/MyLabPanel" },
                    hub = 1, hubGunluk = 3 },

        // --- 3.6: kayıt ekranı (logo ↔ başlık bindirmesi ölçümü; kayıtsız oyuncunun ilk ekranı)
        new Ekran { ad = "kayit", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/RegistrationPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/ProfilePanel" } },

        new Ekran { ad = "mentor-secici", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/ProfilePanel", "SafeAreaRoot/MentorPickerPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel" },
                    profil = 2, mentorSecici = true },

        // --- 2.4 Laboratuvarım: dolu raf, boş raf, alt raflar (ampuller
        // 2. rafta duruyor, yani ilk karede görünüyorlar).
        new Ekran { ad = "laboratuvarim-dolu", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MyLabPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ProfilePanel", "SafeAreaRoot/EncyclopediaPanel",
                                   "SafeAreaRoot/LevelSelectionPanel", "SafeAreaRoot/MentorPickerPanel" },
                    lab = 1 },

        new Ekran { ad = "laboratuvarim-bos", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MyLabPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ProfilePanel", "SafeAreaRoot/EncyclopediaPanel",
                                   "SafeAreaRoot/LevelSelectionPanel", "SafeAreaRoot/MentorPickerPanel" },
                    lab = 2 },

        new Ekran { ad = "donanim", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MyLabPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ProfilePanel", "SafeAreaRoot/EncyclopediaPanel",
                                   "SafeAreaRoot/LevelSelectionPanel", "SafeAreaRoot/MentorPickerPanel" },
                    lab = 1, donanim = 1 },

        new Ekran { ad = "donanim-onay", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MyLabPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ProfilePanel", "SafeAreaRoot/EncyclopediaPanel",
                                   "SafeAreaRoot/LevelSelectionPanel", "SafeAreaRoot/MentorPickerPanel" },
                    lab = 1, donanim = 2 },

        new Ekran { ad = "donanim-numune", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MyLabPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ProfilePanel", "SafeAreaRoot/EncyclopediaPanel",
                                   "SafeAreaRoot/LevelSelectionPanel", "SafeAreaRoot/MentorPickerPanel" },
                    lab = 1, donanim = 4, labKaydirma = 0.18f },

        new Ekran { ad = "donanim-numune-onay", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MyLabPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ProfilePanel", "SafeAreaRoot/EncyclopediaPanel",
                                   "SafeAreaRoot/LevelSelectionPanel", "SafeAreaRoot/MentorPickerPanel" },
                    lab = 1, donanim = 3 },

        new Ekran { ad = "laboratuvarim-alt-raflar", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MyLabPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel",
                                   "SafeAreaRoot/HowToPlayPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ProfilePanel", "SafeAreaRoot/EncyclopediaPanel",
                                   "SafeAreaRoot/LevelSelectionPanel", "SafeAreaRoot/MentorPickerPanel" },
                    lab = 1, labKaydirma = 1f },

        new Ekran { ad = "duraklat-bilgi-kapali", scene = "Assets/Scenes/Game.unity",
                    ac = new[] { "PausePanel" },
                    kapa = new[] { "QuizPanel", "GameOverPanel", "LevelCompletePanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel" },
                    tahtayiDoldur = true, bilgiKartlariKapali = true },

        // --- 3.2 bulmaca ekranları: beş tür + çözüldü + başarısız (+ ızgarasız yanlış cevap)
        new Ekran { ad = "bulmaca-hedefli", scene = "Assets/Scenes/Game.unity",
                    ac = new string[0],
                    kapa = new[] { "QuizPanel", "GameOverPanel", "LevelCompletePanel", "PausePanel", "RankUpPanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, bilgiKartlariKapali = true, bulmaca = 1 },
        new Ekran { ad = "bulmaca-eksik-tarif", scene = "Assets/Scenes/Game.unity",
                    ac = new string[0],
                    kapa = new[] { "QuizPanel", "GameOverPanel", "LevelCompletePanel", "PausePanel", "RankUpPanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, bilgiKartlariKapali = true, bulmaca = 2 },
        new Ekran { ad = "bulmaca-zincir", scene = "Assets/Scenes/Game.unity",
                    ac = new string[0],
                    kapa = new[] { "QuizPanel", "GameOverPanel", "LevelCompletePanel", "PausePanel", "RankUpPanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, bilgiKartlariKapali = true, bulmaca = 3 },
        new Ekran { ad = "bulmaca-cozuldu", scene = "Assets/Scenes/Game.unity",
                    ac = new string[0],
                    kapa = new[] { "QuizPanel", "GameOverPanel", "LevelCompletePanel", "PausePanel", "RankUpPanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, bilgiKartlariKapali = true, bulmaca = 3, bulmacaDurum = 1 },
        new Ekran { ad = "bulmaca-cozuldu-ay-rozet", scene = "Assets/Scenes/Game.unity",
                    ac = new string[0],
                    kapa = new[] { "QuizPanel", "GameOverPanel", "LevelCompletePanel", "PausePanel", "RankUpPanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, bilgiKartlariKapali = true, bulmaca = 3, bulmacaDurum = 1,
                    odulAyDolu = true },
        new Ekran { ad = "bulmaca-basarisiz", scene = "Assets/Scenes/Game.unity",
                    ac = new string[0],
                    kapa = new[] { "QuizPanel", "GameOverPanel", "LevelCompletePanel", "PausePanel", "RankUpPanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, bilgiKartlariKapali = true, bulmaca = 1, bulmacaDurum = 2 },
        new Ekran { ad = "bulmaca-formul", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MainMenuPanel" },
                    kapa = new[] { "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel" },
                    hub = 1, bulmaca = 4 },
        new Ekran { ad = "bulmaca-formul-yanlis", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MainMenuPanel" },
                    kapa = new[] { "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel" },
                    hub = 1, bulmaca = 4, bulmacaDurum = 3 },
        new Ekran { ad = "bulmaca-kaza", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MainMenuPanel" },
                    kapa = new[] { "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel" },
                    hub = 1, bulmaca = 5 },
        new Ekran { ad = "bulmaca-kaza-cozuldu", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MainMenuPanel" },
                    kapa = new[] { "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel" },
                    hub = 1, bulmaca = 5, bulmacaDurum = 1 },

        // --- 3.5 günlük hatırlatma ve paylaşım
        new Ekran { ad = "hatirlatma-acik", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/ReminderPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/MentorPickerPanel", "SafeAreaRoot/MyLabPanel",
                                   "SafeAreaRoot/CalendarPanel" },
                    hatirlatma = 1 },
        new Ekran { ad = "hatirlatma-kapali", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/ReminderPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/MentorPickerPanel", "SafeAreaRoot/MyLabPanel",
                                   "SafeAreaRoot/CalendarPanel" },
                    hatirlatma = 2 },
        new Ekran { ad = "hatirlatma-reddedildi", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/ReminderPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel",
                                   "SafeAreaRoot/MentorPickerPanel", "SafeAreaRoot/MyLabPanel",
                                   "SafeAreaRoot/CalendarPanel" },
                    hatirlatma = 3 },
        new Ekran { ad = "hatirlatma-gerekce", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MainMenuPanel", "ReminderPrompt" },
                    kapa = new[] { "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel" },
                    hub = 1, hatirlatma = 4 },
        new Ekran { ad = "ayarlar-hatirlatma-acik", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/SettingsPanel" },
                    kapa = new[] { "SafeAreaRoot/MainMenuPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel" },
                    hatirlatma = 5 },
        new Ekran { ad = "bulmaca-cozuldu-kopyalandi", scene = "Assets/Scenes/Game.unity",
                    ac = new string[0],
                    kapa = new[] { "QuizPanel", "GameOverPanel", "LevelCompletePanel", "PausePanel", "RankUpPanel",
                                   "TutorialPanel", "HypothesisPanel", "UndoPanel", "FocusPanel",
                                   "SafeAreaRoot/AssistantPanel", "SafeAreaRoot/RecipeBookPanel",
                                   "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, bilgiKartlariKapali = true, bulmaca = 3, bulmacaDurum = 1,
                    kopyalandi = true },
        new Ekran { ad = "bulmaca-formul-cozuldu-kopyalandi", scene = "Assets/Scenes/MainMenu.unity",
                    ac = new[] { "SafeAreaRoot/MainMenuPanel" },
                    kapa = new[] { "SafeAreaRoot/SettingsPanel", "SafeAreaRoot/HowToPlayPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ProfilePanel",
                                   "SafeAreaRoot/EncyclopediaPanel", "SafeAreaRoot/LevelSelectionPanel" },
                    hub = 1, bulmaca = 4, bulmacaDurum = 1, kopyalandi = true },
        new Ekran { ad = "foy-1", scene = "Assets/Scenes/Game.unity",
                    ac = new[] { "TutorialPanel" },
                    kapa = new[] { "PausePanel", "QuizPanel", "GameOverPanel", "LevelCompletePanel",
                                   "HypothesisPanel", "UndoPanel", "FocusPanel", "SafeAreaRoot/AssistantPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, foy = 1 },
        new Ekran { ad = "foy-2", scene = "Assets/Scenes/Game.unity",
                    ac = new[] { "TutorialPanel" },
                    kapa = new[] { "PausePanel", "QuizPanel", "GameOverPanel", "LevelCompletePanel",
                                   "HypothesisPanel", "UndoPanel", "FocusPanel", "SafeAreaRoot/AssistantPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, foy = 2 },
        new Ekran { ad = "foy-3", scene = "Assets/Scenes/Game.unity",
                    ac = new[] { "TutorialPanel" },
                    kapa = new[] { "PausePanel", "QuizPanel", "GameOverPanel", "LevelCompletePanel",
                                   "HypothesisPanel", "UndoPanel", "FocusPanel", "SafeAreaRoot/AssistantPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, foy = 3 },
        new Ekran { ad = "foy-4", scene = "Assets/Scenes/Game.unity",
                    ac = new[] { "TutorialPanel" },
                    kapa = new[] { "PausePanel", "QuizPanel", "GameOverPanel", "LevelCompletePanel",
                                   "HypothesisPanel", "UndoPanel", "FocusPanel", "SafeAreaRoot/AssistantPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, foy = 4 },
        new Ekran { ad = "foy-5", scene = "Assets/Scenes/Game.unity",
                    ac = new[] { "TutorialPanel" },
                    kapa = new[] { "PausePanel", "QuizPanel", "GameOverPanel", "LevelCompletePanel",
                                   "HypothesisPanel", "UndoPanel", "FocusPanel", "SafeAreaRoot/AssistantPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, foy = 5 },
        new Ekran { ad = "foy-6", scene = "Assets/Scenes/Game.unity",
                    ac = new[] { "TutorialPanel" },
                    kapa = new[] { "PausePanel", "QuizPanel", "GameOverPanel", "LevelCompletePanel",
                                   "HypothesisPanel", "UndoPanel", "FocusPanel", "SafeAreaRoot/AssistantPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, foy = 6 },
        new Ekran { ad = "foy-7", scene = "Assets/Scenes/Game.unity",
                    ac = new[] { "TutorialPanel" },
                    kapa = new[] { "PausePanel", "QuizPanel", "GameOverPanel", "LevelCompletePanel",
                                   "HypothesisPanel", "UndoPanel", "FocusPanel", "SafeAreaRoot/AssistantPanel",
                                   "SafeAreaRoot/RecipeBookPanel", "SafeAreaRoot/ElementDetailPanel" },
                    tahtayiDoldur = true, foy = 7 },
    };

    /// <summary>Süzgeç virgülle ayrılmış parçalar olabilir; ad herhangi birini içerirse eşleşir.
    /// Başında '=' olan parça TAM ad ister ("=ayarlar" yalnızca "ayarlar").</summary>
    private static bool SuzgeceUyar(string ad, string suzgec)
    {
        foreach (string parca in suzgec.Split(','))
        {
            string p = parca.Trim();
            if (p.Length == 0) continue;
            if (p[0] == '=') { if (ad == p.Substring(1)) return true; }
            else if (ad.Contains(p)) return true;
        }
        return false;
    }

    [MenuItem("NEXUM/Gerçek Ekran Görüntüsü Al")]
    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        int alinan = 0;

        // Tek ekranı yeniden çekmek için süzgeç (ad parçası):
        // NEXUM_SHOT=bolum-haritasi ... -executeMethod NexumDeviceShot.Run
        string suzgec = System.Environment.GetEnvironmentVariable("NEXUM_SHOT");

        // 3.3: dil ve boyut seçimi. NEXUM_SHOT_DIL=tr|en|both (varsayılan: kayıttaki dil,
        // dosya adına sonek EKLENMEZ), NEXUM_SHOT_BOYUT=4 (dört canvas boyutu).
        string dilSecimi = System.Environment.GetEnvironmentVariable("NEXUM_SHOT_DIL");
        Vector2Int[] boyutlar = System.Environment.GetEnvironmentVariable("NEXUM_SHOT_BOYUT") == "4"
            ? DortBoyut : Boyutlar;
        string kayitYedegi = SaveService.ExportRaw();
        Loc.Language eskiDil = Loc.Current;
        Loc.Language[] diller =
            dilSecimi == "both" ? new[] { Loc.Language.Turkish, Loc.Language.English }
            : dilSecimi == "en" ? new[] { Loc.Language.English }
            : dilSecimi == "tr" ? new[] { Loc.Language.Turkish }
            : new[] { Loc.Current };
        bool dilSoneki = !string.IsNullOrEmpty(dilSecimi);

        foreach (Ekran e in Ekranlar)
        {
            if (!string.IsNullOrEmpty(suzgec) && !SuzgeceUyar(e.ad, suzgec)) continue;

            foreach (Loc.Language dil in diller)
            foreach (Vector2Int boy in boyutlar)
            {
                Loc.SetLanguage(dil);
                Scene scene = EditorSceneManager.OpenScene(e.scene, OpenSceneMode.Single);
                GameObject canvasGo = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Canvas");
                if (canvasGo == null)
                {
                    Debug.LogError($"{Tag}: Canvas yok -> {e.scene}");
                    continue;
                }

                Hazirla(canvasGo.transform, e);
                if (e.tahtayiDoldur) { TahtayiDoldur(scene); HedefleriDoldur(); }
                if (e.ansiklopediyiDoldur) AnsiklopediyiDoldur(canvasGo.transform);
                if (e.geriBildirim) GeriBildirimiDoldur(canvasGo.transform);
                if (e.quiz > 0) QuiziDoldur(canvasGo.transform, e.quiz == 2);
                if (e.foy > 0) FoyuDoldur(e.foy - 1);
                if (e.sonucKarti > 0) SonucKartiniDoldur(e.sonucKarti == 1, e.yildiz);
                if (e.harita > 0) HaritayiDoldur(e);
                if (e.hub > 0) HubuDoldur(e.hub == 2, e.hubGunluk);
                if (e.profil > 0) ProfiliDoldur(e);
                if (e.takvim > 0) TakvimiDoldur(e);
                if (e.lab > 0) LaboratuvariDoldur(e);
                if (e.donanim > 0) DonanimiDoldur(e);
                if (e.kutlama) KutlamayiDoldur();
                if (e.bulmaca > 0) BulmacaDoldur(scene, canvasGo.transform, e);
                if (e.hatirlatma > 0) HatirlatmayiDoldur(canvasGo.transform, e);
                if (e.kopyalandi) KopyalandiyiGoster();
                BilgiKartiniAyarla(canvasGo.transform, e.bilgiKartlariKapali);

                string dilEki = dilSoneki ? (dil == Loc.Language.English ? "-en" : "-tr") : "";
                string yol = $"{OutDir}/{e.ad}{dilEki}_{boy.x}x{boy.y}.png";
                Ekran ekran = e;
                Transform kok = canvasGo.transform;
                System.Action son = null;
                if (ekran.profilKaydirma > 0f)
                {
                    son = () => PaneliKaydir(kok, "ProfilePanel", ekran.profilKaydirma);
                }
                else if (ekran.labKaydirma > 0f)
                {
                    son = () => PaneliKaydir(kok, "MyLabPanel", ekran.labKaydirma);
                }
                else if (ekran.harita > 0)
                {
                    // Kayma EN SONDA: layout ancak canvas güncellendikten
                    // sonra içeriğin gerçek yüksekliğini biliyor. Hedef
                    // doldurma sırasında hesaplandı (kayıt o sırada
                    // temsilî; burada geri yüklenmiş olabilir).
                    son = HaritayiKaydir;
                }
                if (Cek(canvasGo, boy, yol, son)) alinan++;
            }
        }

        Loc.SetLanguage(eskiDil);
        Nexum.Notify.ReminderService.Notifier = null;
        SaveService.ImportRaw(kayitYedegi);
        DailyClock.Current = new SystemDailyClock();

        PuzzleMode.End();   // edit mode'da kurulan önizleme durumu kalmasın
        TahtaKesiti();
        PaylasimGorseli();
        Debug.Log($"{Tag}: {alinan} görüntü -> {OutDir}");
        Debug.Log($"{Tag}: OK");
    }

    /// <summary>
    /// PAYLAŞIM GÖRSELİ (1.6b): oyuncunun paylaşacağı dosyanın ta kendisi.
    ///
    /// Ayrı bir çizim yolu DEĞİL — <c>ResultShare.Render</c> çağrılır, yani
    /// PR'a eklenen görsel ile cihazda üretilen görsel aynı koddan çıkar.
    /// Kart edit mode'da <see cref="SonucKartiniDoldur"/> ile gerçek
    /// değerlerle dolduruluyor.
    /// </summary>
    private static void PaylasimGorseli()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);
        GameObject canvasGo = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Canvas");
        if (canvasGo == null) { Debug.LogError($"{Tag}: Canvas yok"); return; }

        Ekran e = Ekranlar.First(x => x.ad == "sonuc-karti");
        Hazirla(canvasGo.transform, e);
        TahtayiDoldur(scene);
        HedefleriDoldur();
        SonucKartiniDoldur(true, 0);

        Texture2D png = ResultShare.Render();
        if (png == null) { Debug.LogError($"{Tag}: paylaşım görseli üretilemedi"); return; }

        string yol = $"{OutDir}/paylasim_{png.width}x{png.height}.png";
        File.WriteAllBytes(yol, png.EncodeToPNG());
        Object.DestroyImmediate(png);

        Debug.Log($"{Tag}: {yol}  {ResultShare.Width}x{ResultShare.Height} (ResultShare.Render)");
    }

    /// <summary>
    /// 4x4 tahtanın 1:1 (birim = piksel) kesiti. Seviye merdiveni ÇERÇEVEDE
    /// taşınıyor ve çerçeve ince bir eleman: ölçüm sayısının vaat ettiği
    /// ayrımın gözle de okunduğu buradan görülür. Dört seviye + boş hücre
    /// aynı karede.
    /// </summary>
    private static void TahtaKesiti()
    {
        string kaynak = $"{OutDir}/oyun_1080x1920.png";
        if (!File.Exists(kaynak))
        {
            Debug.LogError($"{Tag}: {kaynak} yok");
            return;
        }

        byte[] ham = File.ReadAllBytes(kaynak);
        Texture2D tam = new Texture2D(2, 2, TextureFormat.RGB24, false);
        if (!tam.LoadImage(ham)) { Object.DestroyImmediate(tam); return; }

        // GridBoard: 900x900, anchor (0.5, 0.41666666) -> merkez ekranın
        // ALTINDAN 800 birim. Texture2D'de de y=0 alttadır, yani kesit
        // doğrudan 350..1250 aralığı; "üstten" hesaplamak kareyi kaydırıyordu.
        const int x0 = 90, w = 900, h = 900, y0 = 350;

        Texture2D kes = new Texture2D(w, h, TextureFormat.RGB24, false);
        kes.SetPixels(tam.GetPixels(x0, y0, w, h));
        kes.Apply();

        string yol = $"{OutDir}/detay_tahta-1-1.png";
        File.WriteAllBytes(yol, kes.EncodeToPNG());
        Debug.Log($"{Tag}: {yol}  {w}x{h} (1:1)");

        Object.DestroyImmediate(kes);
        Object.DestroyImmediate(tam);
    }

    public static void Hazirla(Transform canvas, Ekran e)
    {
        foreach (string p in e.kapa)
        {
            Transform t = canvas.Find(p);
            if (t != null) t.gameObject.SetActive(false);
        }
        foreach (string p in e.ac)
        {
            Transform t = canvas.Find(p);
            if (t != null)
            {
                t.gameObject.SetActive(true);
                t.localScale = Vector3.one;      // panel geçişi tween'i ölçeği 0'da bırakmış olabilir
            }
        }

        MetinleriDoldur(canvas);
    }

    /// <summary>
    /// Yerelleştirilmiş etiketler çalışma zamanında yazılıyor; edit mode'da
    /// BOŞ görünüyorlardı, yani cihaz görüntüleri buton yazılarını hiç
    /// göstermiyordu. Sözlük burada da okunur — görüntü ne gösteriyorsa
    /// oyuncunun göreceği metin odur.
    /// </summary>
    public static void MetinleriDoldur(Transform canvas)
    {
        foreach (LocalizedText loc in canvas.GetComponentsInChildren<LocalizedText>(true))
        {
            if (loc == null || string.IsNullOrEmpty(loc.key)) continue;

            TMP_Text tmp = loc.GetComponent<TMP_Text>();
            if (tmp == null) continue;

            string metin = Loc.Get(loc.key);
            if (!string.IsNullOrEmpty(metin)) tmp.text = metin;
        }
    }

    /// <summary>
    /// Geçersiz birleştirme mesajı çalışma zamanında doluyor; görüntüde
    /// görünsün diye METNİ AYNI KAYNAKTAN (ReactionText + Loc) kurulur.
    /// </summary>
    public static void GeriBildirimiDoldur(Transform canvas)
    {
        Transform panel = canvas.Find("SafeAreaRoot/InvalidMergePanel");
        if (panel == null) return;

        CanvasGroup grup = panel.GetComponent<CanvasGroup>();
        if (grup != null) grup.alpha = 1f;

        TMP_Text satir = panel.GetComponentInChildren<TMP_Text>(true);
        if (satir == null) return;

        NexumTheme tema = AssetDatabase.LoadAssetAtPath<NexumTheme>(NexumTheme.AssetPath);
        satir.spriteAsset = Resources.Load<TMP_SpriteAsset>(ReactionText.SpriteAssetResource);
        string denklem = tema != null
            ? ReactionText.NoReactionColored("N", "Cl", tema.palette.textSecondary, tema.palette.warning)
            : ReactionText.NoReaction("N", "Cl");
        satir.text = denklem + "   " + Loc.Get(CodeStrings.FeedbackNoReaction);
    }

    /// <summary>
    /// Quiz paneli çalışma zamanında doluyor; edit mode'da soru ve şıklar
    /// "New Text" görünüyordu. İki hâl de GERÇEK veriden kurulur:
    ///  - soru hâli: bankadaki EN UZUN soru (en kötü durum)
    ///  - cevap hâli: EN UZUN açıklama + şıklar gizli + kutu 800x700
    ///    (UIManager.ProvideFeedbackRoutine ile aynı düzen, metin
    ///     UIManager.BuildCorrectFeedback ile aynı kaynak)
    /// </summary>
    /// <summary>
    /// 3.6: Deney Föyü paneli. <c>UIManager.ShowTutorialPanel</c> özeldir ve
    /// GridManager'a bağlıdır; ekrana giren alanlar (başlık, içerik, iki
    /// büyük görsel) burada AYNI kurallarla doldurulur — içerik olduğu gibi
    /// (kaçış karakterlerine dokunmadan) yazılır, yani föyde \n\n harfi
    /// harfine varsa görüntüde de görünür.
    /// </summary>
    public static void FoyuDoldur(int seviye)
    {
        UIManager ui = Object.FindObjectOfType<UIManager>(true);
        LevelManager lm = Object.FindObjectOfType<LevelManager>(true);
        if (ui == null || lm == null || seviye < 0 || seviye >= lm.levels.Count)
        {
            Debug.LogError($"{Tag}: föy kurulamadı (UIManager/LevelManager/bölüm {seviye})");
            return;
        }

        LevelData d = lm.levels[seviye];
        if (!string.IsNullOrEmpty(d.tutorialTitle)) ui.tutorialTitleText.text = d.tutorialTitle;
        if (!string.IsNullOrEmpty(d.tutorialContent)) ui.tutorialContentText.text = d.tutorialContent;

        if (d.tutorialLargeSprite1 != null)
        {
            ui.largeImage1.sprite = d.tutorialLargeSprite1;
            ui.largeImage1.color = Color.white;
            ui.largeImage1.gameObject.SetActive(true);
        }
        else ui.largeImage1.gameObject.SetActive(false);

        if (d.tutorialLargeSprite2 != null)
        {
            ui.largeImage2.sprite = d.tutorialLargeSprite2;
            ui.largeImage2.color = Color.white;
            ui.largeImage2.gameObject.SetActive(true);
        }
        else ui.largeImage2.gameObject.SetActive(false);
    }

    public static void QuiziDoldur(Transform canvas, bool cevapli)
    {
        UIManager ui = Object.FindObjectOfType<UIManager>(true);
        if (ui == null) { Debug.LogError($"{Tag}: UIManager yok"); return; }

        TMP_Text soru = ui.questionTextUI;
        if (soru == null) { Debug.LogError($"{Tag}: questionTextUI atanmamış"); return; }

        List<ChemistryQuiz> banka = AssetDatabase.FindAssets("t:ChemistryQuiz")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<ChemistryQuiz>)
            .Where(q => q != null)
            .ToList();
        if (banka.Count == 0) { Debug.LogError($"{Tag}: quiz bankası boş"); return; }

        soru.spriteAsset = Resources.Load<TMP_SpriteAsset>(ReactionText.SpriteAssetResource);

        if (!cevapli)
        {
            ChemistryQuiz q = banka.OrderByDescending(x => x.questionText.Length).First();
            soru.text = q.questionText;

            for (int i = 0; i < ui.optionTexts.Length && i < q.options.Length; i++)
            {
                if (ui.optionTexts[i] != null) ui.optionTexts[i].text = q.options[i];
            }
            Debug.Log($"{Tag}_QUIZ: soru hâli -> {q.name} ({q.questionText.Length} krk)");
            return;
        }

        // --- açıklamalı cevap hâli
        ChemistryQuiz enUzun = banka
            .OrderByDescending(x => Loc.Get(x.ExplanationKey).Length)
            .First();

        foreach (GameObject btn in ui.optionButtonObjects)
        {
            if (btn != null) btn.SetActive(false);
        }

        RectTransform rect = soru.rectTransform;
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, 700f);
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, 0f);

        string metin = Loc.Format(CodeStrings.QuizCorrectExplained,
                                  Loc.Get(CodeStrings.QuizCorrect),
                                  Loc.Get(enUzun.ExplanationKey),
                                  Loc.Get(CodeStrings.QuizContinueHint));
        soru.text = metin;

        Debug.Log($"{Tag}_QUIZ: cevap hâli -> {enUzun.name} " +
                  $"(açıklama {Loc.Get(enUzun.ExplanationKey).Length} krk)");
    }

    /// <summary>
    /// Ana menü hub'ı: görünürlük ve durum satırları çalışma zamanında
    /// doluyor (<c>MenuHub.Apply</c>, OnEnable'da). Edit mode'da kart
    /// boş ve yıldızlar açık görünüyordu. GERÇEK KOD YOLU çağrılır;
    /// burada yalnızca bayraklar kurulur.
    /// </summary>
    public static void HubuDoldur(bool tumBayraklar, int gunluk = 0)
    {
        MenuHub hub = Object.FindObjectOfType<MenuHub>(true);
        if (hub == null) { Debug.LogError($"{Tag}: MenuHub yok"); return; }

        if (tumBayraklar) HubFeatures.TumunuAc();
        else HubFeatures.Varsayilana();

        // 2.1: şerit artık rütbe ve XP çubuğu gösteriyor. Sıfır XP'li bir
        // kayıtta çubuk boş çıkar ve görüntü hiçbir şey anlatmaz; bu yüzden
        // TEMSİLİ bir ilerleme kuruluyor (tahta ve sonuç kartı da aynı
        // şekilde dolduruluyor). KAYIT GERİ YÜKLENİR.
        string yedek = SaveService.ExportRaw();
        try
        {
            // 3.3: günlük alanlar TEMİZ başlar (editör kaydında artık seri kalmasın);
            // senaryolar sabit bir saatle kurulur, render her çalıştırmada aynı çıkar.
            GunlukKaydiTemizle();
            if (gunluk > 0) GunlukHubDurumu(gunluk);

            SaveService.Data.xp = 620;      // 3. rütbe (Laborant) ortası
            SaveService.Data.researchPoints = 245;   // 2.6: şeritteki RP çipi
            if (gunluk == 3) SahteSaat(D(2027, 3, 12));   // iki gün sonra: Numune devreye girer
            hub.Apply();
            Debug.Log($"{Tag}_HUB: tumBayraklar={tumBayraklar}, " +
                      $"XP={ProgressionService.Xp} rutbe={ProgressionService.RankIndex} " +
                      $"cubuk=%{ProgressionService.RankProgress01 * 100f:F0}");
        }
        finally
        {
            HubFeatures.Varsayilana();   // sonraki ekranı etkilemesin
            DailyClock.Current = new SystemDailyClock();
        }

        // Kayıt geri yüklenir AMA şerit ekranda dolu kalır: Apply bir daha
        // çağrılmıyor, yani metin ve çubuk render anına kadar duruyor.
        SaveService.ImportRaw(yedek);
    }

    // ------------------------------------------------------ günlük seri (3.3)

    private static DailyDate D(int y, int m, int d) { return new DailyDate(y, m, d); }

    /// <summary>Sabit saat: yerel gün + öğlen UTC. Yalnızca ileri gidilirse geri alma koruması tetiklenmez.</summary>
    private static void SahteSaat(DailyDate gun)
    {
        DailyClock.Current = new FixedDailyClock(gun, (long)gun.UnixDays * 86400L + 43200L);
    }

    /// <summary>O günün saatinde bulmacayı çözer (sıralı çağrılmalı: saat yalnız ileri gider).</summary>
    private static void GunuCoz(DailyDate gun)
    {
        SahteSaat(gun);
        DailyProgress.RecordSolved(gun);
    }

    private static void GunlukKaydiTemizle()
    {
        SaveData d = SaveService.Data;
        d.dailySolvedDays.Clear();
        d.streakCurrent = 0;
        d.streakLongest = 0;
        d.streakLastDay = "";
        d.freezeUsedMonths.Clear();
        d.latestUtcSeconds = 0;
        d.freezeNoticePending = 0;
    }

    /// <summary>Hub günlük kart senaryoları. 1 çözülmemiş · 2 çözülmüş, 4 günlük seri · 3 numune.</summary>
    private static void GunlukHubDurumu(int senaryo)
    {
        DailyDate bugun = D(2027, 3, 10);
        if (senaryo == 1) { SahteSaat(bugun); return; }
        if (senaryo == 2)
        {
            for (int i = 3; i >= 0; i--) GunuCoz(bugun.AddDays(-i));
            return;
        }

        // 3: dün çözüldü, bugün (ve bu ay ilk kez) bir gün atlandı -> Numune seriyi korur.
        GunuCoz(D(2027, 3, 9));
        GunuCoz(D(2027, 3, 10));
        // 11'i atla; saat 12'ye çevrilince (hub Apply öncesi) Numune devreye girer.
    }

    /// <summary>
    /// İlerlemiş oyuncunun karışık geçmişi: 5 günlük seri, tek gün atlanıp Numune,
    /// iki gün atlanıp kırılma, yeniden 6 gün, bir gün daha Numune ihtiyacı (kullanılmış
    /// ay) ve son 6 gün; bugün çözülmemiş.
    /// </summary>
    private static void ProfilSeriGecmisi()
    {
        DailyDate bugun = D(2027, 3, 10);
        int[] cozulen = { -24, -23, -22, -21, -20, -18, -17, -16, -13, -12, -11, -10, -9, -8, -6, -5, -4, -3, -2, -1 };
        foreach (int ofset in cozulen) GunuCoz(bugun.AddDays(ofset));
        SahteSaat(bugun);
        DailyProgress.Refresh();
    }

    /// <summary>
    /// TAKVİM PANELİ (3.3). Panel OnEnable'ı edit mode'da çalışmaz; aynı yol
    /// yansımayla çağrılır (ay bugüne kurulur, seri uzlaştırılır, hücreler çizilir).
    /// Kayıt geçici: ekran alındıktan sonra geri yüklenir.
    /// </summary>
    public static void TakvimiDoldur(Ekran e)
    {
        CalendarPanel panel = Object.FindObjectOfType<CalendarPanel>(true);
        if (panel == null) { Debug.LogError($"{Tag}: CalendarPanel yok"); return; }

        string yedek = SaveService.ExportRaw();
        try
        {
            SaveService.ImportRaw(null);
            GunlukKaydiTemizle();

            switch (e.takvim)
            {
                case 1:
                {
                    // Mart 2027: 1-3 çözüldü (seri 3), 4 atlandı -> Numune korudu, 5-6 çözüldü,
                    // 7 atlandı (Numune bu ay bitti) -> seri kırıldı, 8-9 çözüldü (seri 2), bugün 10.
                    foreach (int g in new[] { 1, 2, 3, 5, 6, 8, 9 }) GunuCoz(D(2027, 3, g));
                    SahteSaat(D(2027, 3, 10));
                    break;
                }
                case 2:
                    SahteSaat(D(2027, 3, 10));
                    break;
                case 3:
                    SahteSaat(D(2026, 12, 15));
                    break;
                case 5:
                {
                    // Ocak 2027'nin 1-30'u çözülmüş (takvim), son gün (bugün) GERÇEK yoldan çözülür:
                    // DailyRewards.Solved ay işaretini kendisi yazar.
                    for (int g = 1; g <= 30; g++) SaveService.Data.dailySolvedDays.Add(D(2027, 1, g).ToString());
                    SahteSaat(D(2027, 1, 31));
                    DailyRewards.Solved(D(2027, 1, 31).ToString());
                    break;
                }
                default:
                    DevPanel.SaatiGercegeDondur();
                    DevPanel.SaatiAyKaydir(1);    // panelin kendi yolu: bugün + 1 ay
                    break;
            }

            System.Reflection.MethodInfo ac = typeof(CalendarPanel).GetMethod(
                "OnEnable", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            ac.Invoke(panel, null);

            Debug.Log($"{Tag}_TAKVIM: senaryo={e.takvim} bugun={DailyClock.LocalToday} " +
                      $"ay={panel.ViewMonth}/{panel.ViewYear} seri={DailyProgress.CurrentStreak} " +
                      $"en uzun={DailyProgress.LongestStreak} cozulen={DailyProgress.SolvedCount} " +
                      $"numune hazir={DailyProgress.FreezeAvailableThisMonth}");

            System.Reflection.MethodInfo kapat = typeof(CalendarPanel).GetMethod(
                "OnDisable", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            kapat.Invoke(panel, null);
        }
        finally
        {
            DevPanel.SaatiGercegeDondur();
            DailyClock.Current = new SystemDailyClock();
            SaveService.ImportRaw(yedek);
        }
    }

    /// <summary>
    /// PROFİL PANELİ (2.3): iki oyuncu hâli, rozet duvarı ve mentor seçici.
    ///
    /// Panel değerlerini ÇALIŞMA ZAMANINDA dolduruyor; edit mode'da kart
    /// boş, halkalar sıfır, rozetlerin hepsi kilitli görünürdü — yani
    /// görüntü hiçbir şey anlatmazdı. Hub ile AYNI yöntem: kayıt dışarı
    /// alınır, temsilî değerler yazılır, panelin KENDİ kodu çağrılır
    /// (<c>ProfileManager.LoadProfileData</c> + <c>ProfileView.Apply</c>),
    /// sonra kayıt geri yüklenir. Ekranda kalan şey gerçek kod yolundan
    /// çıkmış olur.
    ///
    /// İKİ HÂL ayrı çekiliyor çünkü boş durumlar da bir tasarım kararı:
    /// yeni oyuncuda XP çubuğu boş, halkalar 0, rozetlerin tamamı siluet.
    /// </summary>
    public static void ProfiliDoldur(Ekran e)
    {
        ProfileManager profile = Object.FindObjectOfType<ProfileManager>(true);
        ProfileView view = Object.FindObjectOfType<ProfileView>(true);
        if (view == null) { Debug.LogError($"{Tag}: ProfileView yok"); return; }

        string yedek = SaveService.ExportRaw();
        try
        {
            SaveService.ImportRaw(null);
            SaveData d = SaveService.Data;
            d.xpBackfillDone = 1;
            d.starBackfillDone = 1;
            d.recipeBackfillDone = 1;
            d.rankCelebrated = ProgressionTable.Ranks.Length - 1;

            if (e.profil == 1)
            {
                // YENİ OYUNCU: hiçbir şey kazanılmamış. Ad bile yok —
                // kart varsayılan adı gösterir.
                d.avatarIndex = 0;
            }
            else
            {
                // İLERLEMİŞ OYUNCU: 5. rütbenin (Kimyager) ortası, yani
                // ALTIN çerçeve; bugünkü içeriğin tavanı da orası.
                d.playerName = "Zeynep";
                d.avatarIndex = 3;
                d.xp = 1750;
                d.unlockedLevel = 5;
                d.maxLevelUnlocked = 5;
                d.quizAttempts = 18;
                d.quizCorrect = 14;
                d.totalSynthesis = 212;

                foreach (Badges.Badge b in Badges.All)
                {
                    if (!b.available) continue;
                    if (b.key == Badges.AllReactions) continue;   // biri eksik kalsın
                    if (!d.badges.Contains(b.key)) d.badges.Add(b.key);
                }
            }

            // 3.3: seri takvimi. YENİ oyuncuda boş durum, İLERLEMİŞ oyuncuda karışık
            // bir geçmiş (seri, atlanan gün, Numune, kırılma). Saat sabit.
            GunlukKaydiTemizle();
            if (e.profil == 2) ProfilSeriGecmisi();
            else SahteSaat(D(2027, 3, 10));

            if (profile != null) profile.LoadProfileData();
            view.Apply();

            Debug.Log($"{Tag}_PROFIL: senaryo={e.profil} XP={ProgressionService.Xp} " +
                      $"rutbe={ProgressionService.RankIndex} malzeme={ProgressionService.RankMaterial} " +
                      $"rozet={Badges.EarnedCount}/{Badges.AvailableCount}");

            if (e.mentorSecici)
            {
                MentorPicker picker = Object.FindObjectOfType<MentorPicker>(true);
                if (picker == null) Debug.LogError($"{Tag}: MentorPicker yok");
                else picker.Open();
            }
        }
        finally
        {
            SaveService.ImportRaw(yedek);
            DailyClock.Current = new SystemDailyClock();
        }

        // Kaydırma BURADA yapılmaz: canvas hâlâ batch mode'un 640×480'i,
        // viewport ölçüsü cihazdakinden farklı. Cek() hedef boyuta
        // geçtikten sonra çağırıyor.
    }

    /// <summary>
    /// LABORATUVARIM (2.4). Vitrin iki hâlde görüntüleniyor: DOLU (her
    /// bileşiğin üreticilerinden biri keşfedilmiş) ve BOŞ (hiç keşif yok,
    /// siluet yuvalar). Kayıt geçici: görüntü alındıktan sonra geri yüklenir.
    ///
    /// Keşif ELLE YAZILMAZ — katalogdaki tariflerden geçilir; vitrin
    /// içeriğini de aynı yerden türettiği için görüntü her zaman bugünkü
    /// tarif tablosunu gösterir.
    /// </summary>
    public static void LaboratuvariDoldur(Ekran e)
    {
        MyLabPanel panel = Object.FindObjectOfType<MyLabPanel>(true);
        if (panel == null) { Debug.LogError($"{Tag}: MyLabPanel yok"); return; }

        string yedek = SaveService.ExportRaw();
        try
        {
            SaveService.ImportRaw(null);
            SaveService.Data.recipeBackfillDone = 1;   // uydurma veri gelmesin

            if (e.lab == 1)
            {
                RecipeCatalog catalog = RecipeCatalog.Load();
                if (catalog == null) Debug.LogError($"{Tag}: RecipeCatalog yok");
                else
                {
                    HashSet<string> gorulen = new HashSet<string>();
                    foreach (RecipeCatalog.Entry kayit in catalog.entries)
                    {
                        if (gorulen.Add(kayit.productName)) RecipeBook.Discover(kayit.key);
                    }
                }
            }

            panel.Refresh();

            Debug.Log($"{Tag}_LAB: senaryo={e.lab} uretilen={Collection.ProducedCount}/" +
                      $"{Collection.TotalCount} kararsiz=" +
                      string.Join(",", Collection.Slots().Where(x => x.unstable)
                                                 .Select(x => x.tileName)));
        }
        finally
        {
            SaveService.ImportRaw(yedek);
        }
    }

    /// <summary>
    /// LABORATUVAR DONANIMI (2.6): bölümün ORTA hâli ve onay kartı.
    ///
    /// Görüntü GERÇEK KOD YOLUNDAN çıkar: satın alma
    /// <c>UpgradeService.TryPurchase</c> ile yapılır, bölüm
    /// <c>LabEquipmentSection.Refresh</c> ile, kart
    /// <c>RequestPurchase</c> ile açılır. Yalnızca girdiler temsilîdir
    /// (bakiye, alınmış ilk katalizör basamağı); kayıt sonra geri yüklenir.
    /// </summary>
    public static void DonanimiDoldur(Ekran e)
    {
        LabEquipmentSection bolum = Object.FindObjectOfType<LabEquipmentSection>(true);
        if (bolum == null) { Debug.LogError($"{Tag}: LabEquipmentSection yok"); return; }

        string yedek = SaveService.ExportRaw();
        try
        {
            SaveService.ImportRaw(null);
            SaveService.Data.recipeBackfillDone = 1;
            SaveService.Data.playerName = "Kimyager";
            SaveService.Data.researchPoints = UpgradeTable.CatalystPrices[0] + 260;   // ilk basamak alındıktan sonra 260 kalsın
            UpgradeService.TryPurchase(UpgradeTable.CatalystId);

            bolum.Refresh();
            if (e.donanim == 2) bolum.RequestPurchase(UpgradeTable.CatalystId);
            if (e.donanim == 4)
            {
                SaveService.Data.researchPoints += DailyRewardTable.FreezePrice;
                UpgradeService.TryBuyFreeze();
                bolum.Refresh();
            }
            if (e.donanim == 3) bolum.RequestPurchase(LabEquipmentSection.FreezeRowId);

            Debug.Log($"{Tag}_DONANIM: senaryo={e.donanim} bakiye={ResearchService.Balance} " +
                      $"katalizorBasamak={UpgradeService.TierOf(UpgradeTable.CatalystId)} " +
                      $"kartAcik={bolum.IsConfirmOpen}");
        }
        finally
        {
            SaveService.ImportRaw(yedek);
        }
    }

    /// <summary>
    /// Rozet duvarı viewport'un ALTINDA kalıyor (içerik ~4100 birim).
    /// Kaydırma elle yazılıyor çünkü edit mode'da ScrollRect'in kendi
    /// sürüklemesi yok; <c>ContentSizeFitter</c> süren rect'te
    /// <c>ForceRebuildLayoutImmediate</c> YASAK olduğu için yalnızca
    /// <c>anchoredPosition</c> yazılır.
    /// </summary>
    private static void PaneliKaydir(Transform canvas, string panel, float oran)
    {
        ScrollRect scroll = canvas.GetComponentsInChildren<ScrollRect>(true)
            .FirstOrDefault(sr => sr.transform.parent != null &&
                                  sr.transform.parent.name == panel);
        if (scroll == null || scroll.content == null || scroll.viewport == null)
        {
            Debug.LogError($"{Tag}: {panel} ScrollRect bulunamadi");
            return;
        }

        Canvas.ForceUpdateCanvases();
        float pay = Mathf.Max(0f, scroll.content.rect.height - scroll.viewport.rect.height);
        scroll.content.anchoredPosition =
            new Vector2(scroll.content.anchoredPosition.x, pay * Mathf.Clamp01(oran));

        Debug.Log($"{Tag}_KAYDIRMA: {panel} oran={oran:F2} icerik={scroll.content.rect.height:F0} " +
                  $"viewport={scroll.viewport.rect.height:F0} y={scroll.content.anchoredPosition.y:F0}");
    }

    /// <summary>
    /// Sonuç kartı: değerleri ÇALIŞMA ZAMANINDA doluyor, edit mode'da kart
    /// boş görünürdü. Görüntü GERÇEK KOD YOLUNDAN üretilir —
    /// <c>ResultCard.Fill</c> çağrılır, yalnızca girdileri (bölüm, sayaçlar)
    /// burada kurulur. Böylece görüntü, oyuncunun göreceğinin ta kendisidir.
    /// </summary>
    public static void SonucKartiniDoldur(bool tepkimeli, int yildizSenaryo)
    {
        ResultCard card = Object.FindObjectOfType<ResultCard>(true);
        if (card == null) { Debug.LogError($"{Tag}: ResultCard yok"); return; }

        // Fill() LevelManager.Instance'ı okuyor; edit mode'da Awake koşmadığı
        // için elle bağlanır.
        LevelManager lm = Object.FindObjectOfType<LevelManager>(true);
        if (lm == null) { Debug.LogError($"{Tag}: LevelManager yok"); return; }

        LevelManager.Instance = lm;
        lm.currentLevelIndex = Mathf.Clamp(2, 0, Mathf.Max(0, lm.levels.Count - 1));

        LevelRun.Reset();
        LevelRun.AddScore(1240);

        // 2.2: YILDIZ SENARYOSU. Hamle sayısı ve yardım bayrakları
        // kuruluyor, maske GERÇEK KURALDAN (StarRules) hesaplanıyor —
        // görüntüdeki yıldızlar oyunun verdiğiyle aynı.
        int sinir = StarRules.MoveLimit(lm.currentLevelIndex);
        int hamle = yildizSenaryo == 1 ? Mathf.Max(1, sinir - 4) : 37;
        for (int i = 0; i < hamle; i++) LevelRun.CountMove();

        if (yildizSenaryo == 2) LevelRun.NoteHint();

        LevelRun.NoteStars(StarRules.Evaluate(lm.currentLevelIndex, hamle,
                                              LevelRun.HintUsed, LevelRun.PaidJokerUsed, true));

        if (tepkimeli)
        {
            RecipeCatalog catalog = RecipeCatalog.Load();
            int eklenen = 0;
            if (catalog != null)
            {
                foreach (RecipeCatalog.Entry entry in catalog.entries)
                {
                    if (entry == null || string.IsNullOrEmpty(entry.key)) continue;
                    LevelRun.NoteDiscovery(entry.key);
                    if (++eklenen >= 5) break;      // 4 satır + "+1 daha"
                }
            }
        }

        // 2.1: "+N XP" satırı. Tutar UYDURULMAZ, tablodan hesaplanır —
        // kazanma ekranında ödenecek olanın aynısı (ProgressionService
        // çağrılmıyor ki görüntü alma kaydı değiştirmesin).
        LevelRun.NoteXp(ProgressionTable.LevelClearXp +
                        ProgressionService.ScoreXp(LevelRun.EarnedScore));

        card.Fill();
        Debug.Log($"{Tag}_SONUC: bölüm={lm.currentLevelIndex + 1} puan={LevelRun.EarnedScore} " +
                  $"hamle={LevelRun.Moves}/{sinir} tepkime={LevelRun.NewRecipes.Count} " +
                  $"xp={LevelRun.XpAwarded} yildiz={StarRules.CountOf(LevelRun.Stars)}/3 " +
                  $"(maske {LevelRun.Stars})");
    }

    /// <summary>
    /// 2.5 BÖLÜM HARİTASI. Durumu geliştirici panelinin HAZIR
    /// DURUMLARIYLA kuruyor (<c>DevPanel.HaritaDurumu</c>): render'da
    /// görülen hâl, cihazda tek dokunuşla kurulabilen hâlin ta kendisi.
    /// Kayıt yedeklenip geri yüklenir.
    ///
    /// Edit mode'da <c>OnEnable</c> koşmaz, bu yüzden GERÇEK KOD YOLU
    /// elle çağrılıyor: <c>LevelMapPanel.Refresh</c>, yıldız satırları,
    /// kilitli dokunuş (<c>TapLevel</c>) ve önizleme kartı
    /// (<c>Open</c>). Kayma en sonda (<see cref="HaritayiKaydir"/>),
    /// çünkü içeriğin yüksekliği ancak canvas güncellendikten sonra
    /// biliniyor.
    /// </summary>
    public static void HaritayiDoldur(Ekran e)
    {
        LevelMapPanel panel = Object.FindObjectOfType<LevelMapPanel>(true);
        if (panel == null) { Debug.LogError($"{Tag}: LevelMapPanel yok"); return; }

        haritaPanel = panel;
        haritaKaymaHedefi = 0;

        string yedek = SaveService.ExportRaw();
        try
        {
            DevPanel.HaritaDurumu(e.harita - 1 >= 0 ? HazirDurum(e.harita) : 0);

            // Önizleme kartı tarif KEŞFİYLE doluyor: boş kayıtta bütün
            // satırlar "? + ? -> ?" olurdu ve görüntü kartın ne
            // gösterdiğini anlatmazdı.
            if (e.onizleme > 0) DevPanel.TumBilesikleriKesfet();

            panel.Refresh();
            foreach (LevelNodeStars d in Object.FindObjectsOfType<LevelNodeStars>(true)) d.Apply();

            haritaKaymaHedefi = LevelProgress.NextLevelIndex;

            if (e.haritaKilit)
            {
                int kilitli = KilitliBolum();
                if (kilitli >= 0)
                {
                    panel.TapLevel(kilitli);          // gerçek kod yolu
                    haritaKaymaHedefi = kilitli;
                }
            }

            if (e.onizleme > 0)
            {
                int bolum = Mathf.Clamp(e.onizleme - 1, 0, LevelProgress.Count - 1);
                panel.previewCard.Open(bolum);
                haritaKaymaHedefi = bolum;
            }

            Debug.Log($"{Tag}_HARITA: senaryo={e.harita} dugum={panel.NodeCount} " +
                      $"siradaki={LevelProgress.NextLevelIndex + 1} " +
                      $"kayma={haritaKaymaHedefi + 1} " +
                      $"onizleme={(e.onizleme > 0 ? e.onizleme.ToString() : "-")}");
        }
        finally
        {
            SaveService.ImportRaw(yedek);
        }
    }

    private static LevelMapPanel haritaPanel;
    private static int haritaKaymaHedefi;

    /// <summary>Ekran senaryosu -> DevPanel hazır durumu.</summary>
    private static int HazirDurum(int harita)
    {
        switch (harita)
        {
            case 1: return 0;      // yeni oyuncu
            case 2: return 1;      // orta
            default: return 3;     // hepsi üç yıldızlı
        }
    }

    /// <summary>İlk KİLİTLİ bölüm (yoksa -1).</summary>
    private static int KilitliBolum()
    {
        for (int i = 0; i < LevelProgress.Count; i++)
        {
            if (!LevelProgress.IsUnlocked(i)) return i;
        }
        return -1;
    }

    /// <summary>
    /// Haritayı hedef bölüme kaydırır. Cek() bunu canvas güncellemeleri
    /// bittikten SONRA çağırıyor; hedef doldurma sırasında hesaplandı
    /// (kayıt o sırada temsilî, burada geri yüklenmiş durumda).
    /// </summary>
    private static void HaritayiKaydir()
    {
        if (haritaPanel == null) return;

        // DÜZEN ELLE TETİKLENİYOR: harita içeriği VerticalLayoutGroup +
        // ContentSizeFitter ile diziliyor ve bu bileşenler EDIT MODUNDA
        // kendiliğinden koşmuyor; render'da bütün satırlar y=0'da üst üste
        // kalıp kaydırmayla ekranın dışına çıkıyordu (harita BOŞ çıktı).
        // ForceRebuildLayoutImmediate YASAK (boyutu fitter sürüyor), bu yüzden
        // işaretleyip canvas'ı güncelliyoruz.
        if (haritaPanel.content != null)
            LayoutRebuilder.MarkLayoutForRebuild(haritaPanel.content);
        Canvas.ForceUpdateCanvases();

        haritaPanel.ScrollToLevel(haritaKaymaHedefi);

        RectTransform ic = haritaPanel.content;
        string tani = "icerik yok";
        if (ic != null)
        {
            Transform ilk = ic.childCount > 0 ? ic.GetChild(0) : null;
            RectTransform ilkR = ilk as RectTransform;
            Graphic g = ilk != null ? ilk.GetComponentInChildren<Graphic>(true) : null;
            tani = $"icerik={ic.rect.width:F0}x{ic.rect.height:F0} " +
                   $"cocuk={ic.childCount} " +
                   $"ilk={(ilk != null ? ilk.name : "-")}@" +
                   $"{(ilkR != null ? ilkR.anchoredPosition.y.ToString("F0") : "-")} " +
                   $"grafik={(g != null ? g.name : "-")} " +
                   $"cull={(g != null && g.canvasRenderer != null ? g.canvasRenderer.cull.ToString() : "-")} " +
                   $"alfa={(g != null && g.canvasRenderer != null ? g.canvasRenderer.GetAlpha().ToString("F2") : "-")}";
        }

        Debug.Log($"{Tag}_KAYDIRMA: harita hedef={haritaKaymaHedefi + 1} " +
                  $"y={haritaPanel.ScrollY:F0} {tani}");
    }

    /// <summary>
    /// Rütbe kutlaması: GERÇEK KOD YOLU çağrılır
    /// (<c>RankUpPanel.ShowIfPending</c>), yalnızca girdisi (bekleyen bir
    /// rütbe atlaması) kurulur. Kayıt yedeklenip geri yüklenir —
    /// görüntü alma oyuncunun kaydını değiştirmez.
    ///
    /// Kartın ölçek tween'i edit mode'da İŞLEMEZ, yani kart 0 ölçekte
    /// kalıp görünmez olurdu. Tween öldürülüp BİTİŞ durumu yazılıyor:
    /// görüntü oyuncunun kutlamanın sonunda gördüğü karedir.
    /// </summary>
    public static void KutlamayiDoldur()
    {
        RankUpPanel panel = Object.FindObjectOfType<RankUpPanel>(true);
        if (panel == null) { Debug.LogError($"{Tag}: RankUpPanel yok"); return; }

        string yedek = SaveService.ExportRaw();
        try
        {
            SaveService.Data.xp = ProgressionTable.Ranks[4].threshold;   // 5. rütbe
            SaveService.Data.rankCelebrated = 3;

            panel.gameObject.SetActive(true);
            bool acildi = panel.ShowIfPending();

            if (panel.card != null)
            {
                DG.Tweening.DOTween.Kill(panel.card.transform);
                panel.card.transform.localScale = Vector3.one;
            }

            Debug.Log($"{Tag}_KUTLAMA: acildi={acildi} rutbe={ProgressionService.RankIndex + 1}" +
                      $"/{ProgressionTable.Ranks.Length} xp={ProgressionService.Xp}");
        }
        finally
        {
            SaveService.ImportRaw(yedek);
        }
    }

    /// <summary>
    /// Bilgi kartı: bilgi metni de çalışma zamanında doluyor. Ayar kapalı
    /// istendiğinde kart parçaları UIManager'ın yaptığı gibi gizlenir.
    /// </summary>
    public static void BilgiKartiniAyarla(Transform canvas, bool kapali)
    {
        UIManager ui = Object.FindObjectOfType<UIManager>(true);
        if (ui == null) return;

        if (ui.factTextUI != null && ui.allFacts != null && ui.allFacts.Count > 0)
        {
            ChemistryFact f = ui.allFacts.FirstOrDefault(x => x != null);
            if (f != null) ui.factTextUI.text = f.factText;
        }

        if (ui.flashcardObjects == null) return;
        foreach (GameObject go in ui.flashcardObjects)
        {
            if (go != null) go.SetActive(!kapali);
        }
    }

    /// <summary>
    /// Hedef satırı: beherler çalışma zamanında doğuyor, edit mode'da
    /// görünmüyorlardı — bu yüzden 3c'ye kadar hiçbir cihaz görüntüsünde
    /// hedef kutusu YOKTU. Artık görüntü de hedefi gösteriyor.
    /// </summary>
    public static void HedefleriDoldur()
    {
        LevelManager lm = Object.FindObjectOfType<LevelManager>(true);
        Transform goals = Object.FindObjectsOfType<RectTransform>(true)
            .FirstOrDefault(r => r.name == "GoalsContainer");
        GameObject kutuPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Prefabs/GoalTilePrefab.prefab");
        if (lm == null || goals == null || kutuPrefab == null || lm.levels.Count == 0) return;

        for (int i = goals.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(goals.GetChild(i).gameObject);
        }

        foreach (var hedef in lm.levels[0].levelGoals)
        {
            if (hedef.targetPrefab == null) continue;

            GameObject kutu = (GameObject)PrefabUtility.InstantiatePrefab(kutuPrefab, goals);
            RectTransform slot = kutu.transform.Find("TileSlot") as RectTransform;
            if (slot == null) continue;

            GameObject tas = (GameObject)PrefabUtility.InstantiatePrefab(hedef.targetPrefab, slot);
            RectTransform rt = tas.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(200f, 200f);
                rt.anchoredPosition = Vector2.zero;
                float olcek = slot.rect.width / 200f;
                rt.localScale = new Vector3(olcek, olcek, 1f);
            }

            TMPro.TMP_Text sayac = kutu.transform.Find("CountText").GetComponent<TMPro.TMP_Text>();
            if (sayac != null) sayac.text = "0 / " + hedef.targetAmount;
        }
    }

    // ===================================================== 3.2 bulmaca ekranları

    /// <summary>
    /// Bulmaca ekranını GERÇEK bileşenlerle doldurur: üst bant
    /// <c>PuzzleHud.Populate</c>, sonuç kartı <c>PuzzleResultPanel.Show</c>,
    /// ızgarasız panel <c>PuzzlePanel.Open/Choose</c> — görüntüdeki metin ve
    /// yerleşim cihazdakinin ta kendisi. Tahta ve hedefler bulmacanın kendi
    /// tahtası/hedefleri.
    /// </summary>
    /// <summary>
    /// Hatırlatma ekranları (3.5): durum GERÇEK kayıt alanlarından okunur (ReminderService),
    /// edit mode'da OnEnable çalışmadığı için Refresh elle çağrılır. Kayıt Run sonunda geri yüklenir.
    /// </summary>
    public static void HatirlatmayiDoldur(Transform canvas, Ekran e)
    {
        bool acik = e.hatirlatma == 1 || e.hatirlatma == 5;
        SaveService.Data.reminderEnabled = acik ? 1 : 0;
        SaveService.Data.reminderMinutes = Nexum.Notify.ReminderTable.DefaultMinutes;
        SaveService.Data.notifPermission = e.hatirlatma == 3 ? 2 : (acik ? 1 : 0);

        // Edit mode'da gerçek bildirici yok: izin durumunu okuyan ince bir yer tutucu (hiçbir şey planlamaz).
        Nexum.Notify.ReminderService.Notifier = new ShotNotifier
        {
            state = e.hatirlatma == 3 ? Nexum.Notify.PermissionState.Denied
                  : acik ? Nexum.Notify.PermissionState.Granted : Nexum.Notify.PermissionState.Unknown,
        };

        foreach (ReminderPanel p in canvas.GetComponentsInChildren<ReminderPanel>(true)) p.Refresh();
        foreach (ReminderEntryRow r in canvas.GetComponentsInChildren<ReminderEntryRow>(true)) r.Refresh();
    }

    private sealed class ShotNotifier : Nexum.Notify.INotifier
    {
        public Nexum.Notify.PermissionState state;
        public bool PermissionRequired { get { return true; } }
        public Nexum.Notify.PermissionState Permission { get { return state; } }
        public void RequestPermission(System.Action<Nexum.Notify.PermissionState> done) { if (done != null) done(state); }
        public void CancelAll() { }
        public void Schedule(int id, Nexum.Daily.DailyDate day, int minuteOfDay, string title, string body) { }
    }

    /// <summary>"Kopyalandı" bildirimi (3.5): DailyShareActions.ShowCopied'ın zamanlayıcısı edit mode'da çalışmaz.</summary>
    public static void KopyalandiyiGoster()
    {
        PuzzleResultPanel game = Object.FindObjectOfType<PuzzleResultPanel>(true);
        PuzzlePanel menu = Object.FindObjectOfType<PuzzlePanel>(true);
        foreach (TMPro.TextMeshProUGUI t in new[] { game != null ? game.shareToast : null,
                                                   menu != null ? menu.resultShareToast : null })
        {
            if (t == null) continue;
            t.text = Loc.Get(CodeStrings.ShareCopied);
            t.gameObject.SetActive(true);
        }
    }

    public static void BulmacaDoldur(Scene scene, Transform canvas, Ekran e)
    {
        DailyPuzzleType tur = e.bulmaca == 1 ? DailyPuzzleType.TargetSynthesis
                            : e.bulmaca == 2 ? DailyPuzzleType.MissingRecipe
                            : e.bulmaca == 3 ? DailyPuzzleType.Chain
                            : e.bulmaca == 4 ? DailyPuzzleType.FormulaRiddle
                            : DailyPuzzleType.FindTheAccident;

        DailyCatalog cat = DailyService.Catalog();
        Nexum.Daily.DailyResult r = null;
        Nexum.Daily.DailyDate d;
        Nexum.Daily.DailyDate.TryParse("2027-01-01", out d);
        for (int i = 0; i < 60 && r == null; i++)
        {
            Nexum.Daily.DailyResult aday = Nexum.Daily.DailyGenerator.Generate(d.AddDays(i), cat);
            if (aday.Puzzle.Type == tur) r = aday;
        }
        if (r == null) { Debug.LogError($"{Tag}: bulmaca bulunamadı {tur}"); return; }
        Nexum.Daily.DailyPuzzle p = r.Puzzle;

        // 3.4: çözüm ekranlarında ödül satırı GERÇEK koddan gelir (DailyRewards.Solved):
        // geçici kayıt + sabit saat (bulmacanın günü = bugün -> canlı ödül), sonra geri yüklenir.
        string odulYedegi = SaveService.ExportRaw();
        try
        {
            if (e.bulmacaDurum == 1) OdulHazirla(p, e.odulAyDolu);

            if (e.bulmaca <= 3) GridBulmacasiniDoldur(p, e);
            else BilgiBulmacasiniDoldur(p, e);
        }
        finally
        {
            SaveService.ImportRaw(odulYedegi);
            DailyClock.Current = new SystemDailyClock();
        }

        Debug.Log($"{Tag}_BULMACA: {p.Summary()} durum={e.bulmacaDurum}");
    }

    /// <summary>
    /// Çözüm ekranı için temiz kayıt + bulmacanın günü "bugün". <paramref name="ayDolu"/>:
    /// ayın diğer günleri takvimde çözülmüş sayılır; bu çözüm ayı tamamlar ve ×10 rozetini
    /// kazandırır (sonuç kartının EN UZUN metni).
    /// </summary>
    private static void OdulHazirla(Nexum.Daily.DailyPuzzle p, bool ayDolu)
    {
        SaveService.ImportRaw(null);
        SaveService.Data.recipeBackfillDone = 1;
        GunlukKaydiTemizle();

        DailyDate gun;
        DailyDate.TryParse(p.Date, out gun);
        if (ayDolu)
        {
            int say = DailyDate.DaysInMonth(gun.Year, gun.Month);
            for (int g = 1; g <= say; g++)
            {
                DailyDate t = new DailyDate(gun.Year, gun.Month, g);
                if (t.UnixDays == gun.UnixDays || t.UnixDays < DailyCalendar.Epoch.UnixDays) continue;
                SaveService.Data.dailySolvedDays.Add(t.ToString());
            }
        }
        SahteSaat(gun);
    }

    private static void GridBulmacasiniDoldur(Nexum.Daily.DailyPuzzle p, Ekran e)
    {
        PuzzleMode.State durum = e.bulmacaDurum == 1 ? PuzzleMode.State.Solved
                               : e.bulmacaDurum == 2 ? PuzzleMode.State.Failed
                               : PuzzleMode.State.Playing;
        int hamle = e.bulmacaDurum == 1 ? p.ShortestSolution
                  : e.bulmacaDurum == 2 ? p.MoveLimit
                  : Mathf.Max(1, p.ShortestSolution / 2);
        if (durum == PuzzleMode.State.Solved) DailyRewards.Solved(p.Date);
        PuzzleMode.EditorPreview(p, durum,
            e.bulmacaDurum == 2 ? PuzzleMode.FailReason.OutOfMoves : PuzzleMode.FailReason.None, hamle);

        // Tahta: bulmacanın kendi tahtası
        Transform board = Object.FindObjectsOfType<RectTransform>(true).FirstOrDefault(r => r.name == "GridBoard");
        for (int i = 0; board != null && i < board.childCount && i < p.Board.Length; i++)
        {
            Transform hucre = board.GetChild(i);
            for (int j = hucre.childCount - 1; j >= 0; j--) Object.DestroyImmediate(hucre.GetChild(j).gameObject);
            if (string.IsNullOrEmpty(p.Board[i])) continue;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + p.Board[i] + ".prefab");
            if (prefab == null) continue;
            GameObject tas = (GameObject)PrefabUtility.InstantiatePrefab(prefab, hucre);
            tas.transform.localScale = Vector3.one;
            tas.transform.localPosition = Vector3.zero;
        }

        // Hedefler: bulmacanın hedefleri ("kazanılan / istenen")
        Transform goals = Object.FindObjectsOfType<RectTransform>(true).FirstOrDefault(r => r.name == "GoalsContainer");
        GameObject kutuPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/GoalTilePrefab.prefab");
        if (goals != null && kutuPrefab != null)
        {
            for (int i = goals.childCount - 1; i >= 0; i--) Object.DestroyImmediate(goals.GetChild(i).gameObject);
            foreach (Nexum.Daily.DailyGoalEntry g in p.Goals)
            {
                GameObject hedef = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + g.Tile + ".prefab");
                if (hedef == null) continue;

                GameObject kutu = (GameObject)PrefabUtility.InstantiatePrefab(kutuPrefab, goals);
                RectTransform slot = kutu.transform.Find("TileSlot") as RectTransform;
                if (slot == null) continue;
                GameObject tas = (GameObject)PrefabUtility.InstantiatePrefab(hedef, slot);
                RectTransform rt = tas.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(200f, 200f);
                    rt.anchoredPosition = Vector2.zero;
                    float olcek = slot.rect.width / 200f;
                    rt.localScale = new Vector3(olcek, olcek, 1f);
                }
                TMPro.TMP_Text sayac = kutu.transform.Find("CountText").GetComponent<TMPro.TMP_Text>();
                if (sayac != null) sayac.text = (e.bulmacaDurum == 1 ? g.Amount : 0) + " / " + g.Amount;
            }
        }

        // Üst bant + normal HUD'un gizlenmesi: PuzzleHud'un kendi yolu
        PuzzleHud hud = Object.FindObjectOfType<PuzzleHud>(true);
        if (hud == null) { Debug.LogError($"{Tag}: PuzzleHud yok"); return; }
        hud.Populate();
        foreach (GameObject go in hud.hiddenInPuzzle) if (go != null) go.SetActive(false);

        // Sonuç kartı (çözüldü / başarısız)
        if (e.bulmacaDurum == 1 || e.bulmacaDurum == 2)
        {
            PuzzleResultPanel panel = Object.FindObjectOfType<PuzzleResultPanel>(true);
            if (panel == null) { Debug.LogError($"{Tag}: PuzzleResultPanel yok"); return; }
            panel.gameObject.SetActive(true);
            panel.Show();
            if (panel.card != null)
            {
                DG.Tweening.DOTween.Kill(panel.card.transform);
                panel.card.transform.localScale = Vector3.one;
            }
        }
    }

    private static void BilgiBulmacasiniDoldur(Nexum.Daily.DailyPuzzle p, Ekran e)
    {
        PuzzlePanel panel = Object.FindObjectOfType<PuzzlePanel>(true);
        if (panel == null) { Debug.LogError($"{Tag}: PuzzlePanel yok"); return; }

        panel.gameObject.SetActive(true);
        panel.Open(p);

        if (e.bulmacaDurum == 3) panel.Choose((panel.CorrectIndex + 1) % panel.OptionCount);
        if (e.bulmacaDurum == 1)
        {
            panel.Choose((panel.CorrectIndex + 1) % panel.OptionCount);   // bir yanlış, sonra doğru: deneme 2
            panel.Choose(panel.CorrectIndex);
        }

        foreach (GameObject kart in new[] { panel.card, panel.resultCard })
        {
            if (kart == null) continue;
            DG.Tweening.DOTween.Kill(kart.transform);
            kart.transform.localScale = Vector3.one;
        }
    }

    /// <summary>
    /// Ansiklopedi kartları da çalışma zamanında doğuyor; liste edit mode'da
    /// boştu. Görüntü gerçek kart sayısıyla alınsın diye doldurulur.
    /// </summary>
    public static void AnsiklopediyiDoldur(Transform canvas)
    {
        Transform content = canvas.Find("SafeAreaRoot/EncyclopediaPanel/Scroll View/Viewport/Content");
        GameObject kart = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ElementCard.prefab");
        if (content == null || kart == null) return;

        for (int i = content.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(content.GetChild(i).gameObject);
        }

        foreach (string guid in AssetDatabase.FindAssets("t:ElementData"))
        {
            ElementData veri = AssetDatabase.LoadAssetAtPath<ElementData>(
                AssetDatabase.GUIDToAssetPath(guid));
            if (veri == null) continue;

            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(kart, content);
            TMPro.TMP_Text sembol = go.transform.Find("SymbolText").GetComponent<TMPro.TMP_Text>();
            TMPro.TMP_Text isim = go.transform.Find("NameText").GetComponent<TMPro.TMP_Text>();
            if (sembol != null) sembol.text = veri.symbol;
            if (isim != null) isim.text = veri.elementName;
        }
    }

    /// <summary>Oyun ekranı için tahtaya dört seviyeden taş yerleştirir.</summary>
    public static void TahtayiDoldur(Scene scene)
    {
        GridManager grid = Object.FindObjectOfType<GridManager>(true);
        if (grid == null) return;

        var cellsField = typeof(GridManager).GetField("cells",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var cells = cellsField != null ? cellsField.GetValue(grid) as List<Transform> : null;

        // Hücreler Start'ta kuruluyor; edit mode'da yoklar. GridBoard'un
        // çocukları doğrudan kullanılır.
        Transform board = Object.FindObjectsOfType<RectTransform>(true)
            .FirstOrDefault(r => r.name == "GridBoard");
        if (board == null) return;

        string[] dizilim =
        {
            "Tile_H", "Tile_O", "Tile_H2O", "Tile_C",
            "Tile_Na", "Tile_Cl", "Tile_O2", "Tile_N",
            "Tile_Fe2O3", "Tile_CaO", "Tile_H", "Tile_O",
            "Tile_CO2", "Tile_N2", "Tile_Ca", "Tile_CaCO3",
        };

        for (int i = 0; i < board.childCount && i < dizilim.Length; i++)
        {
            Transform hucre = board.GetChild(i);
            for (int j = hucre.childCount - 1; j >= 0; j--) Object.DestroyImmediate(hucre.GetChild(j).gameObject);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + dizilim[i] + ".prefab");
            if (prefab == null) continue;

            GameObject tas = (GameObject)PrefabUtility.InstantiatePrefab(prefab, hucre);
            tas.transform.localScale = Vector3.one;
            tas.transform.localPosition = Vector3.zero;
        }

        // Tahtanın bir hücresi boş kalsın: dolu/boş ayrımı görülebilsin
        if (board.childCount > 7)
        {
            Transform bos = board.GetChild(7);
            for (int j = bos.childCount - 1; j >= 0; j--) Object.DestroyImmediate(bos.GetChild(j).gameObject);
        }
    }

    /// <summary>
    /// Canvas'ı geçici olarak bir kameraya bağlar, hedef boyutta
    /// RenderTexture'a çizdirir ve PNG yazar.
    /// </summary>
    /// <param name="sonHazirlik">
    /// Canvas HEDEF BOYUTA geçtikten sonra, render'dan hemen önce
    /// çalışır. Kaydırma gibi viewport ölçüsüne bağlı işler buraya
    /// girer: Run döngüsünde canvas hâlâ batch mode'un 640×480'i
    /// olduğu için orada ölçülen viewport cihazdakinden farklı
    /// (2.3'te ölçüldü: profil viewport'u 4532, içerik 4110 — yani
    /// kaydırma payı 0 çıkıyordu ve rozet görüntüsü kaymıyordu).
    /// </param>
    private static bool Cek(GameObject canvasGo, Vector2Int boy, string yol,
                            System.Action sonHazirlik = null)
    {
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        if (canvas == null) return false;

        RenderMode eskiMod = canvas.renderMode;
        Camera eskiKamera = canvas.worldCamera;
        float eskiMesafe = canvas.planeDistance;

        GameObject kameraGo = new GameObject("NexumShotCamera");
        Camera kamera = kameraGo.AddComponent<Camera>();
        kamera.orthographic = true;
        kamera.clearFlags = CameraClearFlags.SolidColor;
        kamera.backgroundColor = new Color(0.02f, 0.05f, 0.08f, 1f);
        kamera.nearClipPlane = 0.1f;
        kamera.farClipPlane = 1000f;
        kamera.transform.position = new Vector3(0f, 0f, -500f);

        RenderTexture rt = new RenderTexture(boy.x, boy.y, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 1;
        kamera.targetTexture = rt;

        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = kamera;
        canvas.planeDistance = 100f;

        // SafeArea scripti kendi hesabını dayatmasın: gerçek cihazda güvenli
        // alan tam ekran olabilir, burada ölçüm netliği için kapatılıyor.
        Transform safe = canvasGo.transform.Find("SafeAreaRoot");
        MonoBehaviour safeArea = safe != null
            ? safe.GetComponents<MonoBehaviour>().FirstOrDefault(m => m != null && m.GetType().Name == "SafeArea")
            : null;
        if (safeArea != null) safeArea.enabled = false;

        Canvas.ForceUpdateCanvases();
        foreach (TMP_Text t in canvasGo.GetComponentsInChildren<TMP_Text>(true)) t.ForceMeshUpdate();
        Canvas.ForceUpdateCanvases();

        if (sonHazirlik != null)
        {
            sonHazirlik();
            Canvas.ForceUpdateCanvases();
        }

        kamera.Render();

        RenderTexture onceki = RenderTexture.active;
        RenderTexture.active = rt;
        Texture2D png = new Texture2D(boy.x, boy.y, TextureFormat.RGB24, false);
        png.ReadPixels(new Rect(0, 0, boy.x, boy.y), 0, 0);
        png.Apply();
        RenderTexture.active = onceki;

        File.WriteAllBytes(yol, png.EncodeToPNG());
        Debug.Log($"{Tag}: {yol}  canvas {canvas.pixelRect.width:F0}x{canvas.pixelRect.height:F0}  " +
                  $"scaleFactor {canvas.scaleFactor:F3}" +
                  (scaler != null ? $"  referans {scaler.referenceResolution.x:F0}x{scaler.referenceResolution.y:F0}" : ""));

        Object.DestroyImmediate(png);
        kamera.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(kameraGo);

        canvas.renderMode = eskiMod;
        canvas.worldCamera = eskiKamera;
        canvas.planeDistance = eskiMesafe;
        return true;
    }
}
