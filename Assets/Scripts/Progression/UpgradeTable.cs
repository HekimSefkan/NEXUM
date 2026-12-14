/// <summary>
/// LABORATUVAR DONANIMI — kalıcı yükseltmelerin TEK KAYNAĞI (Faz 2 / 2.6).
///
/// Oyun tarafı (ipucu bedeli, katalizör eşiği, başlangıç taşı) değerleri
/// buradan <see cref="UpgradeService"/> üzerinden okur; başka bir yerde
/// aynı sayı SABİT yazılmaz. <c>Tools/sim_upgrades.py</c> bu dosyayı
/// <b>düzenli ifadeyle</b> okur: <c>const int</c> ve <c>int[]</c> bildirimleri
/// o biçimde kalmak zorunda.
///
/// ================================================================
/// KURAL: ÖLÇÜLEMEYEN YÜKSELTME SATILMAZ
/// ================================================================
/// Her satılan basamağın etkisi <c>Tools/sim_upgrades.py</c> ile ölçüldü
/// (referans bot 400 oyun / bölüm; yardımlı bot 1500 oyun / bölüm; eşli
/// tohumlar) ve <c>docs/upgrade_measurements.json</c>'a yazıldı.
/// <c>UpgradeTests</c> o dosyadaki tabloyu BU tabloyla karşılaştırır:
/// tablo değişip ölçüm yenilenmezse test düşer.
///
/// SATILANLAR
///   Katalizör verimi  5 → 4 → 3   (bedava Joker eşiği düşer)
///   Asistan ödeneği   ipucu taban bedeli 25 → 20 → 15
///   Fazladan reaktif  +1 başlangıç taşı
///   Defter imzası     (kozmetik: tarif defterinin altında ad + rütbe)
///
/// ASİSTAN ÖDENEĞİNİN ÖLÇÜTÜ BÜTÇE ORANIDIR (PR #38 eki)
///   Referans bot ipucu kullanmaz; kazanma oranıyla ölçmek bu yükseltmeyi
///   tanım gereği "etkisiz" gösterirdi (ilk ölçümde öyle çıktı ve yanlıştı).
///   Doğru ölçüt, yardımın bölüm bütçesine oranıdır (ECONOMY_PROPOSAL §1.4):
///   "ilk ipucu bedeli / kazanılan puan" ve "3 ipucunun toplamı / kazanılan
///   puan". <c>sim_upgrades.py</c> bunu her basamak için L1–L7'de hesaplar.
///   İlk basamak listenin EN UCUZ maddesidir (<c>UpgradeTests</c> korur):
///   iade yok, ilk seçim bilgisiz yapılıyor, yanlış ilk seçim pahalı olmamalı.
///
/// ÖLÇÜMLE ELENENLER (docs/ECONOMY_PROPOSAL.md §2.3 tablosu)
///   Yedek numune (+1 / +2 / +3 / +20 geri alma):
///     geri almanın kendisi ≈ +5 puan değerli, ama sınır nadiren dolduğu
///     için EK hak yalnızca +0,5–1,6 puan.
///   Katalizör 3. basamak (eşik 2): L7 kazanma %29 → %47 (referans bot);
///     tek bir satın alma oyunun zorluk sınıfını değiştiriyor.
///   Fazladan reaktif 2. ve 3. basamak (+2, +3): L1 ★2 oranı %90'ı geçiyor.
///   Reddedilen tablolar <c>Tools/upgrade_candidates/</c> altında; aynı
///   ölçüm <c>NEXUM_UPGRADES=&lt;dosya&gt;</c> ile yeniden alınır.
///
/// <b>SINAV MODUNDA YÜKSELTMELER KAPALIDIR</b> (<see cref="UpgradeService.ActiveFor"/>);
/// sınav modu herkes için aynı koşulda ölçülür.
/// </summary>
public static class UpgradeTable
{
    // ===================================================== TABAN DEĞERLER
    // Oyun sahnesindeki / koddaki taban sayıların TEK kaynağı: yükseltme
    // yokken oyun bunları kullanır, GridManager sabit tutmaz.

    /// <summary>İpucu birim bedeli (kullanılan ipucu + 1) × bu.</summary>
    public const int BaseHintCost = 25;

    /// <summary>Bölüm başına ipucu hakkı.</summary>
    public const int MaxHints = 3;

    /// <summary>Bedava Joker için gereken katalizör şarjı (yükseltmesiz).</summary>
    public const int BaseCatalystLimit = 5;

    /// <summary>Geri alma hakkı = bu + bölümIndeksi / 2 (yükseltmesiz).</summary>
    public const int BaseUndoFloor = 2;

    // ===================================================== SATILANLAR

    /// <summary>Katalizör verimi: her basamağın BEDAVA Joker eşiği.</summary>
    public static readonly int[] CatalystPrices = { 80, 180 };
    public static readonly int[] CatalystValues = { 4, 3 };

    /// <summary>
    /// Asistan ödeneği: her basamağın İPUCU TABAN bedeli (ipucu bedeli =
    /// (kullanılan + 1) × taban). İlk basamak listenin en ucuz maddesi.
    /// </summary>
    public static readonly int[] AssistantPrices = { 40, 80 };
    public static readonly int[] AssistantValues = { 20, 15 };

    /// <summary>Fazladan reaktif: her basamakta toplam EK başlangıç taşı.</summary>
    public static readonly int[] ReagentPrices = { 130 };
    public static readonly int[] ReagentValues = { 1 };

    /// <summary>Defter imzası (kozmetik; oyuna etkisi YOK, bu yüzden ölçüm yok).</summary>
    public static readonly int[] SignaturePrices = { 50 };

    // ===================================================== KİMLİKLER

    /// <summary>Yükseltme kimliği = <c>SaveData.upgradeTiers</c> indeksi.</summary>
    /// <remarks>
    /// Kimlikler EKRAN SIRASIDIR. PR #38 ekinde asistan araya girdi
    /// (reaktif 1 → 2, imza 2 → 3); birleşmemiş dalda alınmış basamaklar
    /// yalnızca geliştirici kayıtlarındadır (geliştirici panelinden sıfırlanır).
    /// </remarks>
    public const int CatalystId = 0;
    public const int AssistantId = 1;
    public const int ReagentId = 2;
    public const int SignatureId = 3;

    /// <summary>Kimlik sayısı; <c>upgradeTiers</c> uzunluğu.</summary>
    public const int Count = 4;

    /// <summary><c>SaveData.gameMode</c>: 1 = sınav (yükseltmeler kapalı).</summary>
    public const int ExamGameMode = 1;

    public static int[] Prices(int id)
    {
        switch (id)
        {
            case CatalystId: return CatalystPrices;
            case AssistantId: return AssistantPrices;
            case ReagentId: return ReagentPrices;
            case SignatureId: return SignaturePrices;
            default: return new int[0];
        }
    }

    /// <summary>Basamak değerleri; imzada değer yok (boş dizi).</summary>
    public static int[] Values(int id)
    {
        switch (id)
        {
            case CatalystId: return CatalystValues;
            case AssistantId: return AssistantValues;
            case ReagentId: return ReagentValues;
            default: return new int[0];
        }
    }

    /// <summary>Kimliğin basamak sayısı.</summary>
    public static int MaxTier(int id)
    {
        return Prices(id).Length;
    }

    /// <summary>Listenin TOPLAM fiyatı (arzın %90–%100'ünde olmak zorunda).</summary>
    public static int ListTotal()
    {
        int t = 0;
        for (int id = 0; id < Count; id++)
            foreach (int p in Prices(id)) t += p;
        return t;
    }
}
