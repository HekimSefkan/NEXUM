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
///   Fazladan reaktif  +1 başlangıç taşı
///   Defter imzası     (kozmetik: tarif defterinin altında ad + rütbe)
///
/// ÖLÇÜMLE ELENENLER (docs/ECONOMY_PROPOSAL.md §2.3 tablosu)
///   Asistan ödeneği (ipucu 25 → 20 → 15; hatta ipucu hakkı 3 → 6):
///     kazanma oranı ve hamle sayısında ±1 puan gürültüsünün ALTINDA;
///     ipucu oyuncunun geri-al cüzdanını yiyor, ucuzlatınca bile fark yok.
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
    public static readonly int[] CatalystPrices = { 100, 230 };
    public static readonly int[] CatalystValues = { 4, 3 };

    /// <summary>Fazladan reaktif: her basamakta toplam EK başlangıç taşı.</summary>
    public static readonly int[] ReagentPrices = { 170 };
    public static readonly int[] ReagentValues = { 1 };

    /// <summary>Defter imzası (kozmetik; oyuna etkisi YOK, bu yüzden ölçüm yok).</summary>
    public static readonly int[] SignaturePrices = { 50 };

    // ===================================================== KİMLİKLER

    /// <summary>Yükseltme kimliği = <c>SaveData.upgradeTiers</c> indeksi.</summary>
    public const int CatalystId = 0;
    public const int ReagentId = 1;
    public const int SignatureId = 2;

    /// <summary>Kimlik sayısı; <c>upgradeTiers</c> uzunluğu.</summary>
    public const int Count = 3;

    /// <summary><c>SaveData.gameMode</c>: 1 = sınav (yükseltmeler kapalı).</summary>
    public const int ExamGameMode = 1;

    public static int[] Prices(int id)
    {
        switch (id)
        {
            case CatalystId: return CatalystPrices;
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
