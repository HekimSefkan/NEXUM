using UnityEngine;

/// <summary>
/// BÖLÜM İLERLEMESİ — "hangi bölüm hangi durumda" sorusunun TEK KAYNAĞI
/// (Faz 2 / 2.5).
///
/// Üç okuyucu var ve üçü de buradan sorar:
///   1. Hub'ın kahraman kartı (<see cref="MenuHub.NextLevelIndex"/> bunu
///      çağırır; kartın yazdığı bölüm ile açtığı bölüm ayrışamaz),
///   2. Bölüm haritasının düğümleri (<see cref="LevelNodeView"/>),
///   3. Haritanın AÇILIŞ KAYDIRMASI (<see cref="LevelMapPanel"/>) —
///      brifin "kayma hedefi = kahraman kart" şartı buradan geliyor:
///      ikisi aynı sayıyı okuduğu için eşitlik bir tesadüf değil, YAPI.
///
/// <b>Yeni ilerleme kavramı UYDURULMUYOR.</b> Kayıtta ne varsa o okunur:
/// açık bölüm <c>unlockedLevel</c>, tamamlanma ise yıldız maskesinin
/// birinci biti (<c>StarRules.Complete</c>) — ikisi de 2.2'den beri
/// yazılıyor. İkinci bir "bitirdi mi" alanı EKLENMEDİ.
///
/// <b>Bugün "açık ve tamamlanmamış" bölüm en çok BİR tanedir</b>, çünkü
/// bir bölümü bitirmek bir sonrakini açıyor. Yine de en küçüğü aranıyor:
/// geliştirici paneli ya da bozuk bir kayıt birden fazla bırakabilir ve
/// o durumda "sıradaki" sessizce en büyüğe kaymasın.
/// </summary>
public static class LevelProgress
{
    /// <summary>Oyundaki bölüm sayısı (katalogdan; ana menüde LevelManager yok).</summary>
    public static int Count
    {
        get
        {
            RecipeCatalog catalog = RecipeCatalog.Load();
            return catalog != null && catalog.levels != null ? catalog.levels.Count : 0;
        }
    }

    /// <summary>
    /// Bölüm oynanabilir mi? <c>unlockedLevel</c> "şu an oynanacak bölüm"
    /// anlamında tutuluyor (<c>LevelMenuManager</c> da onu böyle okuyor),
    /// yani ondan küçük ve ona eşit her indeks açıktır.
    /// </summary>
    public static bool IsUnlocked(int levelIndex)
    {
        if (levelIndex < 0 || levelIndex >= Count) return false;
        return levelIndex <= Mathf.Clamp(SaveService.Data.unlockedLevel, 0, Count - 1);
    }

    /// <summary>
    /// Bölüm bitirildi mi? Cevap yıldız maskesinin BİRİNCİ bitinden gelir;
    /// "bölümü tamamla" zaten o bitin tanımı (<c>StarRules.Complete</c>).
    /// </summary>
    public static bool IsCompleted(int levelIndex)
    {
        if (levelIndex < 0 || levelIndex >= Count) return false;
        return StarRules.Has(StarService.StarsFor(levelIndex), StarRules.Complete);
    }

    /// <summary>Düğümün hâli.</summary>
    public enum State
    {
        /// <summary>Kilitli: siluet + hedef formülü, önizleme açılmaz.</summary>
        Locked,

        /// <summary>Açık ama bitirilmemiş: vurgulu "sıradaki".</summary>
        Open,

        /// <summary>Tamamlanmış: en iyi yıldız + en iyi hamle.</summary>
        Completed,
    }

    public static State StateOf(int levelIndex)
    {
        if (!IsUnlocked(levelIndex)) return State.Locked;
        return IsCompleted(levelIndex) ? State.Completed : State.Open;
    }

    /// <summary>Her açık bölüm tamamlandı mı? (kahraman kartın ikinci hâli)</summary>
    public static bool AllCompleted
    {
        get
        {
            int n = Count;
            if (n <= 0) return false;

            for (int i = 0; i < n; i++)
            {
                if (!IsCompleted(i)) return false;
            }
            return true;
        }
    }

    /// <summary>Her bölüm ÜÇ yıldızlı mı? (kahraman kartın son hâli)</summary>
    public static bool AllThreeStars
    {
        get
        {
            int n = Count;
            if (n <= 0) return false;

            for (int i = 0; i < n; i++)
            {
                if (StarService.StarsFor(i) != StarRules.All) return false;
            }
            return true;
        }
    }

    /// <summary>
    /// EN AZ yıldızlı bölüm; eşitlikte EN KÜÇÜK numara (brif kuralı).
    /// Yalnızca açık bölümler arasında arar — kilitli bir bölümü
    /// "yıldızlarını tamamla" diye göstermek oynanamaz bir iş verirdi.
    /// </summary>
    public static int FewestStarsLevel
    {
        get
        {
            int n = Count;
            int enIyi = -1;
            int enAz = int.MaxValue;

            for (int i = 0; i < n; i++)
            {
                if (!IsUnlocked(i)) continue;

                int yildiz = StarRules.CountOf(StarService.StarsFor(i));
                if (yildiz >= enAz) continue;      // ">=" eşitlikte küçük numarayı korur

                enAz = yildiz;
                enIyi = i;
            }

            return enIyi < 0 ? 0 : enIyi;
        }
    }

    /// <summary>
    /// SIRADAKİ bölüm: açık ve tamamlanmamış EN KÜÇÜK bölüm. Hepsi
    /// tamamlandıysa en az yıldızlı bölüm (yani kahraman kartın
    /// "yıldızlarını tamamla" dediği bölüm).
    ///
    /// Bugünkü kaydı DEĞİŞTİRMEZ: oynamakta olan oyuncuda sonuç
    /// <c>unlockedLevel</c> ile aynıdır (ondan küçükler tamamlanmış,
    /// kendisi tamamlanmamıştır). Değişen tek şey, bitirmiş oyuncuda
    /// son bölümü sonsuza kadar göstermek yerine eksik yıldıza
    /// yönlendirmesi.
    /// </summary>
    public static int NextLevelIndex
    {
        get
        {
            int n = Count;
            if (n <= 0) return 0;

            for (int i = 0; i < n; i++)
            {
                if (IsUnlocked(i) && !IsCompleted(i)) return i;
            }

            return FewestStarsLevel;
        }
    }

    /// <summary>Bölümün en iyi hamle sayısı; hiç bitirilmediyse 0.</summary>
    public static int BestMoves(int levelIndex)
    {
        return StarService.BestMoves(levelIndex);
    }
}
