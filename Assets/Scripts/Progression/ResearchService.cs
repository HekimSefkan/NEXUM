using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ARAŞTIRMA PUANI MUHASEBESİ — RP'nin yazıldığı tek yer (Faz 2 / 2.6).
///
/// ================================================================
/// İKİNCİ BİR DEFTER YOK
/// ================================================================
/// RP, XP'nin defterlerini PAYLAŞIR: bölüm başına ödenen XP
/// (<c>levelXpGranted</c>), keşif kümesi, quiz ödül sayacı, yıldız
/// maskeleri ve rozet listesi. Çiftlik koruması bu yüzden XP ile
/// BİREBİR aynıdır — XP vermeyen olay RP de vermez.
///
/// Kayıtta tutulan iki sayı vardır:
///   <c>researchPoints</c>  = ELDEKİ bakiye (harcanabilir)
///   <c>upgradeTiers</c>    = alınan basamaklar
/// Harcanan toplam, basamaklardan ve fiyat tablosundan HESAPLANIR
/// (<see cref="UpgradeService.SpentTotal"/>); ayrı bir "harcanan" sayaç
/// yoktur. Değişmez:
///
///     bakiye + harcanan == Derive(defterler)
///
/// <c>ResearchTests</c> bunu her kaynak için ölçer. Geliştirici paneli
/// defterleri doğrudan yazdığında <see cref="Reconcile"/> bakiyeyi yeniden
/// kurar.
///
/// <b>İade yok</b> (ECONOMY_PROPOSAL §4.2): yükseltme alındıktan sonra
/// bakiyeye geri dönmez; bu yüzden fiyat tablosu değişirse
/// <see cref="Reconcile"/> bakiyeyi yeni fiyatlara göre kurar.
/// </summary>
public static class ResearchService
{
    private const string Tag = "NEXUM_RP";

    /// <summary>Bakiye üst sınırı (bozuk veri); kayıt katmanı da kırpar.</summary>
    private const int MaxBalance = 1000000;

    public static int Balance
    {
        get { return Mathf.Max(0, SaveService.Data.researchPoints); }
    }

    /// <summary>RP'nin eklendiği TEK yer.</summary>
    private static int Credit(int amount, string neden)
    {
        if (amount <= 0) return 0;

        SaveData d = SaveService.Data;
        d.researchPoints = Mathf.Min(MaxBalance, Mathf.Max(0, d.researchPoints) + amount);
        SaveService.MarkDirty();
        Debug.Log($"{Tag}: +{amount} RP ({neden}), bakiye {d.researchPoints}");
        return amount;
    }

    /// <summary>RP'nin düşüldüğü TEK yer (yalnızca <c>UpgradeService</c> çağırır).</summary>
    internal static bool Debit(int amount)
    {
        SaveData d = SaveService.Data;
        if (amount < 0 || d.researchPoints < amount) return false;

        d.researchPoints -= amount;
        SaveService.MarkDirty();
        return true;
    }

    // ========================================================= KAYNAKLAR
    // Her çağrı, XP'nin AYNI olayının içinden yapılır; XP'yi ödeyen kodun
    // geri alınamazlık gerekçesi (ProgressionService §2) RP için de geçerli.

    /// <summary>Bölüm defteri <paramref name="oncekiXp"/>'ten <paramref name="yeniXp"/>'e çıktı.</summary>
    public static int AwardLevel(int levelIndex, int oncekiXp, int yeniXp)
    {
        if (!ResearchSources.LevelComplete) return 0;
        int fark = ResearchTable.LevelRp(levelIndex, yeniXp) - ResearchTable.LevelRp(levelIndex, oncekiXp);
        return Credit(fark, $"bolum {levelIndex}");
    }

    public static int AwardRecipe(string recipeKey)
    {
        if (!ResearchSources.RecipeDiscovery) return 0;
        return Credit(ResearchTable.RecipeRp, $"tarif {recipeKey}");
    }

    public static int AwardQuiz(string questionName)
    {
        if (!ResearchSources.QuizCorrect) return 0;
        return Credit(ResearchTable.QuizRp, $"quiz {questionName}");
    }

    public static int AwardStars(int newStarCount)
    {
        if (!ResearchSources.Stars) return 0;
        if (newStarCount <= 0) return 0;
        return Credit(newStarCount * ResearchTable.StarRp, $"{newStarCount} yildiz");
    }

    public static int AwardBadge(string badgeKey)
    {
        if (!ResearchSources.Badges) return 0;
        if (!Badges.IsAvailable(badgeKey)) return 0;
        // Günlük rozetlerin tutarı genel 20 değil, DailyRewardTable'dan (3.4).
        return Credit(ResearchTable.BadgeRpFor(badgeKey), $"rozet {badgeKey}");
    }

    /// <summary>
    /// Bugünün bulmacası (CANLI) ilk kez ödendi: gün başına <c>DailyRewardTable.LiveRp</c>.
    /// Arşiv çözümü RP vermez (<c>ArchiveRp</c> = 0); bu yüzden yalnızca canlı yol çağırır.
    /// </summary>
    public static int AwardDailyLive(string dayKey)
    {
        if (!ResearchSources.DailyPuzzle) return 0;
        return Credit(DailyRewardTable.LiveRp, $"gunluk {dayKey}");
    }

    // ================================================== DEFTERLERDEN TÜRETME

    /// <summary>
    /// Bugüne kadar KAZANILMIŞ toplam RP (harcama düşülmeden): yalnızca
    /// kayıttaki defterlerden hesaplanır. Bakiye + harcanan buna eşit
    /// olmak zorundadır.
    /// </summary>
    public static int Derive(int recipeCount)
    {
        SaveData d = SaveService.Data;
        int toplam = 0;

        if (ResearchSources.LevelComplete && d.levelXpGranted != null)
        {
            for (int i = 0; i < d.levelXpGranted.Count; i++)
                toplam += ResearchTable.LevelRp(i, d.levelXpGranted[i]);
        }

        if (ResearchSources.RecipeDiscovery)
        {
            int kesif = d.discoveredRecipes != null ? d.discoveredRecipes.Count : 0;
            if (recipeCount > 0) kesif = Mathf.Min(kesif, recipeCount);
            toplam += kesif * ResearchTable.RecipeRp;
        }

        if (ResearchSources.QuizCorrect)
            toplam += Mathf.Max(0, d.quizXpPaid) * ResearchTable.QuizRp;

        if (ResearchSources.Stars && d.levelStars != null)
        {
            for (int i = 0; i < d.levelStars.Count; i++)
                toplam += StarRules.CountOf(StarRules.Sanitize(d.levelStars[i])) * ResearchTable.StarRp;
        }

        if (ResearchSources.Badges && d.badges != null)
        {
            for (int i = 0; i < d.badges.Count; i++)
                if (Badges.IsAvailable(d.badges[i])) toplam += ResearchTable.BadgeRpFor(d.badges[i]);
        }

        // Günlük bulmaca (3.4): CANLI ödenen gün sayısı. Arşiv RP vermez.
        if (ResearchSources.DailyPuzzle && d.dailyRewardLiveDays != null)
            toplam += d.dailyRewardLiveDays.Count * DailyRewardTable.LiveRp;

        return toplam;
    }

    /// <summary>
    /// Bakiyeyi defterlerden yeniden kurar: <c>Derive − Harcanan</c>
    /// (0'ın altına inmez). Geriye dönük hesabın, geliştirici panelinin ve
    /// fiyat tablosu değişen sürümlerin ortak yolu.
    /// </summary>
    public static int Reconcile(int recipeCount)
    {
        SaveData d = SaveService.Data;
        int hedef = Mathf.Max(0, Derive(recipeCount) - UpgradeService.SpentTotal());
        d.researchPoints = Mathf.Min(MaxBalance, hedef);
        SaveService.MarkDirty();
        return d.researchPoints;
    }

    // ============================================= GERİYE DÖNÜK HESAP (GÖÇ)

    /// <summary>
    /// Mevcut oyuncu sıfır RP ile karşılaşmasın: bakiye KAYITLI defterlerden
    /// kurulur (<see cref="Reconcile"/>). Bir kez çalışır
    /// (<c>rpBackfillDone</c>). Kayıtlı veri olmayan hiçbir şey
    /// uydurulmaz: bölüm puan payı yoktur (XP'nin geriye dönük hesabı da
    /// puan payı vermez), yıldız yalnızca birinci yıldızdır.
    ///
    /// Bu hesap XP, yıldız ve rozet geriye dönük hesaplarından SONRA
    /// koşmalıdır (<c>ProgressionBootstrap</c> sırayı kuruyor); o
    /// hesapların içinde canlı yoldan yazılan RP, burada MUTLAK değerle
    /// ezilir — iki kez sayılmaz.
    /// </summary>
    public static int RunBackfillOnce(int recipeCount)
    {
        SaveData d = SaveService.Data;
        if (d.rpBackfillDone == 1) return 0;

        int bakiye = Reconcile(recipeCount);
        d.rpBackfillDone = 1;
        SaveService.SaveNow();

        Debug.Log($"{Tag}: geriye donuk hesap -> kazanilan {Derive(recipeCount)}, " +
                  $"harcanan {UpgradeService.SpentTotal()}, bakiye {bakiye}");
        return bakiye;
    }
}
