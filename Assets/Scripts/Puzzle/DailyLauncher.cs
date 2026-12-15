using Nexum.Daily;
using UnityEngine;

/// <summary>
/// Bir günün bulmacasını AÇAN tek kapı (3.3): hub kartının OYNA düğmesi ve
/// takvimdeki gün hücreleri buradan geçer.
///
/// <b>Gelecek tarihli bulmaca hiçbir yoldan açılmaz</b> (<c>DailyProgress.IsPlayable</c>);
/// geçmiş günler ücretsiz ve sınırsız açılır, alt sınır puzzle epoch'tur
/// (bugün epoch'tan önceyse yalnızca bugün açılır — 3.2'deki davranış).
///
/// Izgara türleri Game sahnesini yükler (<see cref="PuzzleMode.Launch"/>),
/// ızgarasız türler MainMenu'deki <see cref="PuzzlePanel"/>'i açar:
/// panel açmak sahne yüklemesi DEĞİLDİR.
/// </summary>
public static class DailyLauncher
{
    public const string Tag = "NEXUM_DAILY";

    /// <summary>Günün bulmacası (tarihten üretilir, kaydedilmez).</summary>
    public static DailyPuzzle PuzzleFor(DailyDate day)
    {
        return DailyService.Generate(day).Puzzle;
    }

    /// <summary>Bugünün bulmacasının türü (hub kartı).</summary>
    public static DailyPuzzleType TodayType()
    {
        return PuzzleFor(DailyClock.LocalToday).Type;
    }

    public static bool Open(DailyDate day)
    {
        if (!DailyProgress.IsPlayable(day))
        {
            Debug.LogWarning($"{Tag}: {day} açılamaz (gelecek ya da epoch öncesi)");
            return false;
        }

        // Her açılışta saat gözlenir: geri alınmış saat takvimi doldurmaya
        // devam eder ama seriyi ilerletmez (DailyProgress.RecordSolved).
        DailyProgress.Refresh();

        DailyPuzzle p = PuzzleFor(day);

        if (PuzzleMode.IsGridType(p.Type)) return PuzzleMode.Launch(p);

        PuzzlePanel panel = PuzzlePanel.Instance;
        if (panel == null)
        {
            Debug.LogError($"{Tag}: PuzzlePanel yok (bu sahnede ızgarasız bulmaca açılamaz)");
            return false;
        }
        return panel.Open(p);
    }

    public static bool OpenToday()
    {
        return Open(DailyClock.LocalToday);
    }
}
