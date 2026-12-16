using System.Collections.Generic;
using Nexum.Daily;
using UnityEngine;

/// <summary>
/// GÜNLÜK BULMACA ÖDÜL KÖPRÜSÜ (Faz 3 / 3.4): bir bulmaca çözüldüğünde
/// takvimi (<see cref="DailyProgress"/>), XP/RP defterlerini
/// (<c>ProgressionService.AwardDaily</c>), rozetleri (<c>Badges.EvaluateDaily</c>)
/// ve ay tamamlama işaretini TEK çağrıda birbirine bağlar.
///
/// Neden ayrı sınıf: <c>Nexum.Progression</c> takvimi bilmez, <c>DailyProgress</c>
/// XP bilmez; ikisini birleştiren yer burası (<c>ProgressionBootstrap</c> ile
/// aynı desen). <c>DailyProgress.RecordSolved</c> bilerek SAF kaldı: takvim ve
/// seri testleri ödülden bağımsız.
///
/// <b>Çağrı sırası ZORUNLU:</b> önce <c>DailyProgress.RecordSolved(gün)</c>
/// (seri güncellensin), sonra <see cref="Claim"/> (rozet "en uzun seri"yi
/// okur). Her iki çözüm yolu da (<c>PuzzleMode.Evaluate</c>, <c>PuzzlePanel.Choose</c>)
/// bu sırayı <see cref="Solved"/> ile izler.
/// </summary>
public static class DailyRewards
{
    private const string Tag = "NEXUM_DAILY_REWARD";

    /// <summary>Son çözümün sonucu (sonuç kartları okur). Her <see cref="Claim"/> yeniden kurar.</summary>
    public struct Result
    {
        /// <summary>XP/RP ödendi mi? false = hiçbir şey ödenmedi (tekrar, saat geri, kapalı).</summary>
        public bool Paid;
        public bool Live;
        public int Xp;
        public int Rp;

        /// <summary>Bu çözümle YENİ kazanılan rozetlerin anahtarları.</summary>
        public List<string> NewBadges;

        /// <summary>Bu çözümle ay tamamlandıysa o ayın yılı/ayı (yoksa 0).</summary>
        public int MonthYear;
        public int MonthNumber;
    }

    /// <summary>Son sonuç; hiç çözüm olmadıysa boş.</summary>
    public static Result Last { get; private set; }

    /// <summary>Tek çağrı: takvim + ödül + rozet + ay işareti. Sonucu <see cref="Last"/>'a da yazar.</summary>
    public static Result Solved(string dateText)
    {
        DailyProgress.RecordSolved(dateText);
        return Claim(dateText);
    }

    /// <summary>
    /// <c>RecordSolved</c>'dan SONRA çağrılır. Ödeme kurallarının tamamı
    /// <c>ProgressionService.AwardDaily</c> ve <c>DailyRewardTable</c>'dadır;
    /// burada yalnızca takvim bilgisi (haftanın günü, bugün mü, saat geri mi)
    /// toplanıp aktarılır.
    /// </summary>
    public static Result Claim(string dateText)
    {
        Result r = new Result { NewBadges = new List<string>() };

        DailyDate day;
        if (!DailyDate.TryParse(dateText, out day))
        {
            Last = r;
            return r;
        }

        DailyDate today = DailyClock.LocalToday;
        if (day.UnixDays > today.UnixDays)
        {
            Last = r;     // gelecek gün zaten kaydedilmez, ödenmez
            return r;
        }

        bool isToday = day.UnixDays == today.UnixDays;
        bool rolledBack = DailyProgress.ClockRolledBack;

        ProgressionService.DailyAward a = ProgressionService.AwardDaily(
            day.ToString(), day.Weekday, isToday, rolledBack);
        r.Paid = a.Paid;
        r.Live = a.Live;
        r.Xp = a.Xp;
        r.Rp = a.Rp;

        // Saat geri alınmış oturumda rozet de, ay işareti de ödül sayılır: değerlendirilmez.
        if (!rolledBack)
        {
            r.NewBadges = Badges.EvaluateDaily(DailyProgress.LongestStreak, DailyProgress.SolvedCount);

            if (DailyProgress.MarkMonthIfComplete(day))
            {
                r.MonthYear = day.Year;
                r.MonthNumber = day.Month;
            }
        }

        if (a.Paid || r.NewBadges.Count > 0 || r.MonthNumber > 0) SaveService.SaveNow();

        Debug.Log($"{Tag}: {dateText} -> odendi={r.Paid} canli={r.Live} +{r.Xp} XP +{r.Rp} RP " +
                  $"rozet=[{string.Join(",", r.NewBadges)}] ay={(r.MonthNumber > 0 ? r.MonthYear + "-" + r.MonthNumber : "-")}");
        Last = r;
        return r;
    }

    /// <summary>Sonuç kartının ödül satırı: "+20 XP · +3 RP" (RP yoksa yalnızca XP); ödül yoksa boş.</summary>
    public static string RewardLine(Result r)
    {
        if (!r.Paid || (r.Xp <= 0 && r.Rp <= 0)) return string.Empty;
        if (r.Rp > 0) return Loc.Format(CodeStrings.DailyRewardXpRp, r.Xp, r.Rp);
        return Loc.Format(CodeStrings.DailyRewardXp, r.Xp);
    }

    /// <summary>
    /// Sonuç kartının TAM ödül metni: ödül satırı + (varsa) yeni rozet + (varsa)
    /// tamamlanan ay. Hiçbiri yoksa boş: kart satırı gizler ("ödül yoksa satır çıkmaz").
    /// </summary>
    public static string RewardText(Result r)
    {
        List<string> satirlar = new List<string>();

        string ilk = RewardLine(r);
        if (ilk.Length > 0) satirlar.Add(ilk);

        if (r.NewBadges != null)
        {
            foreach (string key in r.NewBadges)
            {
                Badges.Badge badge;
                if (Badges.TryGet(key, out badge))
                    satirlar.Add(Loc.Format(CodeStrings.DailyRewardBadge, Loc.Get(badge.nameKey)));
            }
        }

        if (r.MonthNumber > 0)
        {
            string ay = Loc.Format(CodeStrings.CalendarMonthYear,
                                   Loc.Get(CodeStrings.CalendarMonthPrefix + r.MonthNumber), r.MonthYear);
            satirlar.Add(Loc.Format(CodeStrings.DailyRewardMonth, ay));
        }

        return string.Join("\n", satirlar.ToArray());
    }
}
