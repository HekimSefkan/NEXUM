using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// RÜTBENİN EKRANA YAZILDIĞI TEK YER (Faz 2 / 2.3).
///
/// ================================================================
/// NEDEN AYRI BİR SINIF
/// ================================================================
/// Rütbe iki ekranda birden görünüyor: ana menüdeki profil şeridi
/// (<see cref="MenuHub"/>) ve profil panelindeki kimlik kartı
/// (<see cref="ProfileView"/>). 2.1'de hesap şeridin içindeydi; 2.3'te
/// kimlik kartı da aynı şeyi gösterecekti ve <b>en kolay yol o üç satırı
/// kopyalamaktı</b>. Kopyalansaydı iki ekran bugün aynı şeyi yazardı ama
/// bir sonraki değişiklikte — çubuğun son rütbede dolu kalması, adın
/// büyük harfe çevrilmesi, malzemenin değişmesi — yalnızca biri
/// güncellenir ve ayrışma SESSİZ olurdu: iki ekran aynı anda görünmüyor.
///
/// Bu yüzden rütbeyi ekrana yazan kod BURADA, tek nüsha. İki çağıran da
/// yalnızca hangi alanları doldurduğunu söylüyor.
///
/// <b>Ölçüm:</b> <c>RankSingleSourceTests</c> iki yarıyı birlikte
/// çiviliyor — (1) hub şeridi ile kimlik kartı aynı XP'de aynı metni ve
/// aynı doluluğu gösteriyor, (2) <c>ProgressionService.RankNameKey</c> /
/// <c>RankProgress01</c> / <c>RankMaterial</c> okuyan dosya sayısı BİR.
/// İkincisi olmadan birincisi yarın yanlış olabilir.
///
/// ================================================================
/// SAYI NEREDE YAZILI, NEREDE DEĞİL
/// ================================================================
/// Hub şeridinde kesin XP sayısı YOK, yalnızca çubuk var: şeritteki kutu
/// 190 birim ve "1736/2400" orada 30 puntoda %88 doluluk demek, yani %85
/// kuralının üstü (2.1'de ölçüldü). Kesin sayı kimlik kartının işi —
/// kartta kutu geniş. Aynı kod iki yeri de sürüyor; fark yalnızca
/// <see cref="Slots.xpText"/>'in dolu olup olmaması.
/// </summary>
public static class RankDisplay
{
    /// <summary>
    /// Çağıranın doldurduğu alanlar. Hepsi OPSİYONEL: null olan alan
    /// atlanır, böylece şerit (ad + çubuk) ile kart (ad + çubuk + sayı +
    /// çerçeve) aynı çağrıyı kullanır.
    /// </summary>
    public struct Slots
    {
        public TextMeshProUGUI rankText;
        public Image xpFill;

        /// <summary>Kesin XP sayısı — yalnızca kimlik kartında.</summary>
        public TextMeshProUGUI xpText;

        /// <summary>Rütbe malzemesini taşıyan çerçeve — kimlik kartında.</summary>
        public Image materialFrame;

        public Sprite bronze;
        public Sprite silver;
        public Sprite gold;
        public Sprite goldPlus;
    }

    /// <summary>
    /// Bugünkü rütbenin ADI. Rütbe adını başka bir ekranda (ör. tarif defteri
    /// imzası) göstermek isteyen buradan okur: <c>RankNameKey</c>'i okuyan
    /// tek dosya burası kalır (<c>RankSingleSourceTests</c>).
    /// </summary>
    public static string RankName()
    {
        return Loc.Get(ProgressionService.RankNameKey);
    }

    /// <summary>Rütbe adı, XP çubuğu, kesin XP ve çerçeve malzemesi.</summary>
    public static void Apply(Slots slots)
    {
        if (slots.rankText != null)
        {
            slots.rankText.text = RankName();
        }

        if (slots.xpFill != null)
        {
            slots.xpFill.fillAmount = ProgressionService.RankProgress01;
        }

        if (slots.xpText != null)
        {
            slots.xpText.text = XpMetni();
        }

        if (slots.materialFrame != null)
        {
            Sprite malzeme = MalzemeSprite(ProgressionService.RankMaterial, slots);
            if (malzeme != null) slots.materialFrame.sprite = malzeme;
        }
    }

    /// <summary>
    /// Kesin XP metni. Son rütbede "sonraki eşik" YOK; orada "4120 XP"
    /// yazılır, "4120 / -1" değil.
    /// </summary>
    public static string XpMetni()
    {
        int sonraki = ProgressionService.NextThreshold;
        if (sonraki < 0) return Loc.Format(CodeStrings.RankXpTotal, ProgressionService.Xp);

        return Loc.Format(CodeStrings.ProfileXpProgress, ProgressionService.Xp, sonraki);
    }

    /// <summary>
    /// Malzeme adı -> sprite. Ad <c>ProgressionTable</c>'dan geliyor;
    /// orası hiçbir Unity tipine bağlı değil, eşleme bu yüzden burada.
    ///
    /// Tanınmayan ad SESSİZCE geçmez: eşleme tabloya eklenmeden yeni bir
    /// malzeme tanımlanırsa çerçeve eski malzemede kalırdı.
    /// </summary>
    private static Sprite MalzemeSprite(string malzeme, Slots slots)
    {
        switch (malzeme)
        {
            case ProgressionTable.MaterialBronze: return slots.bronze;
            case ProgressionTable.MaterialSilver: return slots.silver;
            case ProgressionTable.MaterialGold: return slots.gold;
            case ProgressionTable.MaterialGoldPlus: return slots.goldPlus;
        }

        Debug.LogError($"RankDisplay: taninmayan cerceve malzemesi \"{malzeme}\"");
        return null;
    }
}
