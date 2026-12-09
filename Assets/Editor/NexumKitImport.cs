using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Metal kiti sprite'larını <c>Tools/ui-kit</c> altından <c>Assets/Art/UI</c>
/// ve <c>Assets/Art/Tiles</c> altına alır ve import ayarlarını kurar.
///
/// Kit Assets DIŞINDA üretiliyor (üreteç çıktısı, build'e girmesin diye);
/// kullanılacak olanlar buradan içeri alınır. Böylece hangi sprite'ın oyuna
/// girdiği tek yerden görülür.
///
/// 9-SLICE: kenar payları <c>Tools/ui-kit/manifest.json</c> içinde sprite
/// başına yazılı; buradan okunup <c>spriteBorder</c> alanına geçirilir.
/// Elle değer girilmez.
///
/// IMPORT KURALI (CLAUDE.md "Doku import kuralı"):
///   maxTextureSize = kullanımın 1,5 katından büyük en küçük 2'nin kuvveti
///   mipmap kapalı, Read/Write kapalı, UI sprite
///
/// IDEMPOTENT: dosya ve ayarlar aynıysa hiçbir şey yazmaz.
///
/// Menüden: NEXUM → Kit Sprite'larını İçeri Al
/// Batch:   -executeMethod NexumKitImport.Run
/// </summary>
public static class NexumKitImport
{
    private const string Tag = "NEXUM_KITIMPORT";

    private const string KitRoot = "Tools/ui-kit";
    private const string UiDir = "Assets/Art/UI";
    private const string TileDir = "Assets/Art/Tiles";
    private const string IconDir = "Assets/Art/Icons/UI";

    /// <summary>Simge en büyük 192 birimde çiziliyor; 1,5 katı 288 -> 512.</summary>
    private const int IconMaxSize = 512;

    /// <summary>Taş 200 birimde çizilir; 1440 genişlikte 266 px, ×1,5 = 400 → 512.</summary>
    private const int TileMaxSize = 512;

    /// <summary>Kit çerçeveleri en çok ~1000 birim genişlikte kullanılıyor.</summary>
    private const int UiMaxSize = 512;

    /// <summary>
    /// Sprite başına istisna. <c>bg_vignette</c> tam ekran gerilen bir alfa
    /// rampası: kaynağı 512x1024 ve 512'ye kısılırsa doku import ayarı
    /// kaynağın altında kalır (validator uyarır). Yumuşak bir rampa olduğu
    /// için büyütme görünmez, ama ayar kaynağı KISITLAMAMALI.
    /// </summary>
    private static readonly Dictionary<string, int> UiMaxOverrides = new Dictionary<string, int>
    {
        { "bg_vignette", 1024 },
    };

    /// <summary>Oyuna girecek kit sprite'ları (varyant C).</summary>
    private static readonly string[] UiSprites =
    {
        "btn_primary_normal", "btn_primary_pressed", "btn_primary_disabled", "btn_primary_selected",
        "btn_secondary_normal", "btn_secondary_pressed", "btn_secondary_disabled", "btn_secondary_selected",
        "btn_ghost_normal", "btn_ghost_pressed", "btn_ghost_disabled", "btn_ghost_selected",
        "btn_destructive_normal", "btn_destructive_pressed", "btn_destructive_disabled", "btn_destructive_selected",
        "chip_normal", "chip_selected",
        "panel_lg_normal", "panel_md_normal", "panel_sm_normal", "modal_normal",
        "tab_normal", "tab_selected", "tab_disabled",
        "list_row_normal", "list_row_selected", "list_row_disabled",
        "progress_track_normal", "progress_fill_selected",
        "toast_normal", "tooltip_normal",
        "quiz_option_normal", "quiz_option_selected", "quiz_option_disabled",
        "input_field_normal", "input_field_disabled",
        "avatar_frame_normal", "badge_frame_normal",
        "icon_button_normal", "icon_button_pressed", "icon_button_disabled",
        "toggle_on_normal", "toggle_off_normal",
        "star_full_normal", "star_empty_normal",
        "level_node_locked", "level_node_open", "level_node_done",
        "slider_track", "slider_fill", "slider_knob",
        "bg_vignette", "bg_grid",
        "compound_ring_normal", "compound_ring_selected",
        "mask_circle",

        // 2.3 — rutbe cercevesi ve rozet kademesi. DORDU DE KULLANILIYOR:
        // yedi rutbe uc malzemeye + Nobel'e dagiliyor (ProgressionTable),
        // yani "kullanilmayan sprite build'e girmez" kurali saglaniyor.
        "metal_frame_bronze", "metal_frame_silver",
        "metal_frame_gold", "metal_frame_gold_plus",

        // 2.4 — Laboratuvarim vitrini. ALTISI DA KULLANILIYOR: uretilmis
        // bilesik sise (kararsiz olanlar ampul), uretilmemis yuva siluet,
        // her raf satirinin altinda tahta. Sivi sprite'lari DUZ BEYAZ ve
        // renklerini TileLevelPalette veriyor; seviye basina ayri sise
        // uretilmiyor.
        "lab_shelf", "lab_slot_empty",
        "lab_bottle_glass", "lab_bottle_liquid",
        "lab_ampoule_glass", "lab_ampoule_liquid",
    };

    /// <summary>
    /// Rozet glifleri (2.3). Cerceve AYRI bir sprite (badge_frame_normal /
    /// metal_frame_*); buradakiler cercevesiz gliflerdir.
    ///
    /// Import kurali: rozet 160 birimde ciziliyor, 1440 genislikte 213
    /// piksel, x1,5 = 320 -> 512. Kaynak 384 oldugu icin ayar kaynagi
    /// KISITLAMIYOR (validator uyarmaz).
    /// </summary>
    private const string BadgeDir = "Assets/Art/Icons/Badges";
    private const int BadgeMaxSize = 512;

    [MenuItem("NEXUM/Kit Sprite'larını İçeri Al")]
    public static void Run()
    {
        string manifestYol = Path.Combine(KitRoot, "manifest.json");
        if (!File.Exists(manifestYol))
        {
            Debug.LogError($"{Tag}: manifest yok -> {manifestYol} (önce Tools/generate_ui_kit.py)");
            return;
        }

        Dictionary<string, Vector4> borderlar = BorderlariOku(manifestYol);

        Directory.CreateDirectory(UiDir);
        Directory.CreateDirectory(TileDir);

        int kopyalanan = 0, ayarlanan = 0, dokunulmayan = 0, eksik = 0;

        // --- UI kiti
        foreach (string ad in UiSprites)
        {
            string kaynak = Path.Combine(KitRoot, "C", ad + ".png");
            if (!File.Exists(kaynak))
            {
                Debug.LogError($"{Tag}: kit sprite'ı yok -> {kaynak}");
                eksik++;
                continue;
            }

            string hedef = UiDir + "/" + ad + ".png";
            if (Kopyala(kaynak, hedef)) kopyalanan++;

            Vector4 border;
            borderlar.TryGetValue(ad + ".png", out border);

            int maxSize;
            if (!UiMaxOverrides.TryGetValue(ad, out maxSize)) maxSize = UiMaxSize;
            if (Ayarla(hedef, maxSize, border)) ayarlanan++; else dokunulmayan++;
        }

        // --- taşlar: seviye × durum, tek çözünürlük (512)
        foreach (string kaynak in Directory.GetFiles(Path.Combine(KitRoot, "tiles"), "*_512.png"))
        {
            string ad = Path.GetFileNameWithoutExtension(kaynak).Replace("_512", "");
            string hedef = TileDir + "/" + ad + ".png";
            if (Kopyala(kaynak, hedef)) kopyalanan++;
            if (Ayarla(hedef, TileMaxSize, Vector4.zero)) ayarlanan++; else dokunulmayan++;
        }

        // --- rozet glifleri: tek çözünürlük (384), kazanılmış + kilitli
        string badgeSrc = Path.Combine(KitRoot, "badges");
        if (Directory.Exists(badgeSrc))
        {
            Directory.CreateDirectory(BadgeDir);
            foreach (string kaynak in Directory.GetFiles(badgeSrc, "*_384.png"))
            {
                string ad = Path.GetFileNameWithoutExtension(kaynak).Replace("_384", "");
                string hedef = BadgeDir + "/" + ad + ".png";
                if (Kopyala(kaynak, hedef)) kopyalanan++;
                if (Ayarla(hedef, BadgeMaxSize, Vector4.zero)) ayarlanan++; else dokunulmayan++;
            }
        }

        // --- simge ailesi: tek çözünürlük (192), sabit kare, 9-slice değil
        string iconSrc = Path.Combine(KitRoot, "icons");
        if (Directory.Exists(iconSrc))
        {
            Directory.CreateDirectory(IconDir);
            foreach (string kaynak in Directory.GetFiles(iconSrc, "*_192.png"))
            {
                string ad = Path.GetFileNameWithoutExtension(kaynak).Replace("_192", "");
                string hedef = IconDir + "/" + ad + ".png";
                if (Kopyala(kaynak, hedef)) kopyalanan++;
                if (Ayarla(hedef, IconMaxSize, Vector4.zero)) ayarlanan++; else dokunulmayan++;
            }
        }

        if (kopyalanan > 0 || ayarlanan > 0) AssetDatabase.Refresh();

        Debug.Log($"{Tag}: kopyalanan {kopyalanan}, import ayarı {ayarlanan}, " +
                  $"dokunulmayan {dokunulmayan}, eksik {eksik}");
        Debug.Log($"{Tag}: {(eksik == 0 ? "OK" : "FAIL")}");
    }

    /// <summary>İçerik farklıysa kopyalar; aynıysa dosyaya dokunmaz.</summary>
    private static bool Kopyala(string kaynak, string hedef)
    {
        if (File.Exists(hedef))
        {
            byte[] a = File.ReadAllBytes(kaynak);
            byte[] b = File.ReadAllBytes(hedef);
            if (a.Length == b.Length && a.SequenceEqual(b)) return false;
        }

        File.Copy(kaynak, hedef, true);
        return true;
    }

    /// <summary>Import ayarlarını kurar; zaten doğruysa dokunmaz.</summary>
    private static bool Ayarla(string yol, int maxSize, Vector4 border)
    {
        AssetDatabase.ImportAsset(yol, ImportAssetOptions.ForceUpdate);
        TextureImporter imp = AssetImporter.GetAtPath(yol) as TextureImporter;
        if (imp == null) return false;

        bool degisti = false;

        if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; degisti = true; }
        if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; degisti = true; }
        if (imp.mipmapEnabled) { imp.mipmapEnabled = false; degisti = true; }
        if (imp.isReadable) { imp.isReadable = false; degisti = true; }
        if (imp.alphaIsTransparency != true) { imp.alphaIsTransparency = true; degisti = true; }
        if (imp.maxTextureSize != maxSize) { imp.maxTextureSize = maxSize; degisti = true; }
        if (imp.spriteBorder != border) { imp.spriteBorder = border; degisti = true; }

        // SIKISTIRMA ACIK. "Uncompressed" kurali YALNIZCA atlasa giren
        // dokular icindir (cift sikistirma olmasin diye). Bu sprite'lar
        // henuz bir atlasta degil; sikistirmasiz birakmak 72 dokuyu ham
        // boyutta pakete koyar ve APK'yi onlarca MiB sisirirdi.
        TextureImporterPlatformSettings varsayilan = imp.GetDefaultPlatformTextureSettings();
        if (varsayilan.maxTextureSize != maxSize ||
            varsayilan.textureCompression != TextureImporterCompression.Compressed ||
            varsayilan.format != TextureImporterFormat.Automatic)
        {
            varsayilan.format = TextureImporterFormat.Automatic;
            varsayilan.maxTextureSize = maxSize;
            varsayilan.textureCompression = TextureImporterCompression.Compressed;
            imp.SetPlatformTextureSettings(varsayilan);
            degisti = true;
        }

        if (degisti)
        {
            imp.SaveAndReimport();
        }
        return degisti;
    }

    /// <summary>manifest.json içindeki sprite başına kenar paylarını okur.</summary>
    private static Dictionary<string, Vector4> BorderlariOku(string yol)
    {
        Dictionary<string, Vector4> sonuc = new Dictionary<string, Vector4>();
        string metin = File.ReadAllText(yol);

        // Basit tarama: "dosya.png": { ... "border": [l, b, r, t] }
        int i = 0;
        while (true)
        {
            int adBas = metin.IndexOf(".png\"", i);
            if (adBas < 0) break;

            int tirnak = metin.LastIndexOf('"', adBas);
            string ad = metin.Substring(tirnak + 1, adBas + 4 - tirnak - 1);

            int bBas = metin.IndexOf("\"border\"", adBas);
            if (bBas < 0) break;
            int kose = metin.IndexOf('[', bBas);
            int kapa = metin.IndexOf(']', kose);
            string[] parca = metin.Substring(kose + 1, kapa - kose - 1).Split(',');

            if (parca.Length == 4)
            {
                sonuc[ad] = new Vector4(
                    float.Parse(parca[0].Trim()), float.Parse(parca[1].Trim()),
                    float.Parse(parca[2].Trim()), float.Parse(parca[3].Trim()));
            }

            i = kapa;
        }

        Debug.Log($"{Tag}: manifest'ten {sonuc.Count} sprite kenar payı okundu");
        return sonuc;
    }
}
