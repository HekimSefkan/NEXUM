using System;
using Nexum.Daily;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// GÜNLÜK BULMACA TAKVİMİ (Faz 3 / 3.3) — yalnızca MainMenu sahnesinde.
///
/// <b>Panel erişimi kararı (CLAUDE.md):</b> hub kartının TAKVİM butonundan
/// açılır; panel açma eylemi sahne yüklemesi DEĞİL (<c>MainMenuManager.OpenCalendar</c>).
/// Gün hücresine dokunmak bulmacayı açar (<see cref="DailyLauncher"/>):
/// ızgara türleri Game sahnesini yükler (bulmaca modu), ızgarasız türler
/// <c>PuzzlePanel</c>'i bu panelin ÜSTÜNDE açar.
///
/// <b>Görünüm</b> (kit sprite'ları, yeni görsel YOK):
///  - çözülmüş gün      : yeşil çerçeve + onay işareti
///  - çözülmemiş geçmiş : camgöbeği boş çerçeve (açık, "boş")
///  - bugün             : camgöbeği çerçeve + ALTIN halka, sayı altın
///  - gelecek / kilitli : gri çerçeve + kilit simgesi + sönük sayı
/// Renk TEK BAŞINA anlatmaz: çözülmüş günde işaret, kilitli günde simge var.
///
/// Geçmiş günler ücretsiz ve sınırsız. Alt sınır 3.1 epoch'u; bugün epoch'tan
/// önceyse (yayın öncesi) yalnızca bugünün ayı gezilir, 3.2 davranışı korunur.
/// </summary>
public class CalendarPanel : MonoBehaviour
{
    private const string Tag = "NEXUM_CALENDAR";

    [Serializable]
    public class Cell
    {
        public Button button;
        public Image face;
        public Image ring;
        public Image lockIcon;
        public TextMeshProUGUI number;
    }

    [Tooltip("Renkler buradan gelir (UIBuilder bağlar).")]
    public NexumTheme theme;

    public TextMeshProUGUI monthText;

    [Tooltip("Ay başlığı işareti (3.4): gösterilen ayın tüm günleri çözülmüşse görünür.")]
    public TextMeshProUGUI monthDoneText;
    public TextMeshProUGUI[] weekdayTexts;
    public Cell[] cells;

    public Button prevButton;
    public Button nextButton;

    public TextMeshProUGUI solvedText;
    public TextMeshProUGUI streakText;
    public TextMeshProUGUI longestText;
    public TextMeshProUGUI freezeText;
    public TextMeshProUGUI messageText;

    [Header("Kit sprite'ları")]
    public Sprite doneSprite;
    public Sprite openSprite;
    public Sprite lockedSprite;

    private int viewKey;
    private bool wired;

    /// <summary>Gösterilen ay (testler okur).</summary>
    public int ViewYear { get { return CalendarModel.YearOf(viewKey); } }

    public int ViewMonth { get { return CalendarModel.MonthOf(viewKey); } }

    // ------------------------------------------------------------ yaşam döngüsü

    private void Awake()
    {
        Wire();
    }

    private void OnEnable()
    {
        Wire();
        Loc.LanguageChanged += Refresh;
        DailyProgress.Changed += Refresh;

        // Açılışta gün değişmiş olabilir: seriyi uzlaştır (numune burada da devreye girer).
        DailyProgress.Refresh();
        viewKey = CalendarModel.MaxMonthKey(DailyClock.LocalToday);
        if (messageText != null) messageText.text = "";
        Refresh();
    }

    private void OnDisable()
    {
        Loc.LanguageChanged -= Refresh;
        DailyProgress.Changed -= Refresh;
    }

    /// <summary>Hücre dinleyicileri çalışma zamanında bağlanır (42 kalıcı çağrı yerine).</summary>
    private void Wire()
    {
        if (wired || cells == null) return;
        wired = true;

        for (int i = 0; i < cells.Length; i++)
        {
            int index = i;
            if (cells[i] != null && cells[i].button != null)
            {
                cells[i].button.onClick.AddListener(() => TapDay(index));
            }
        }
    }

    // ------------------------------------------------------------------ gezinme

    public void PreviousMonth()
    {
        DailyDate today = DailyClock.LocalToday;
        if (!CalendarModel.CanGoPrevious(viewKey, today, DailyCalendar.Epoch)) return;

        viewKey--;
        ClearMessage();
        Refresh();
    }

    public void NextMonth()
    {
        if (!CalendarModel.CanGoNext(viewKey, DailyClock.LocalToday)) return;

        viewKey++;
        ClearMessage();
        Refresh();
    }

    // -------------------------------------------------------------------- dokunma

    /// <summary>Hücreye dokunuldu: açılabilirse bulmaca açılır, değilse neden yazılır.</summary>
    public void TapDay(int cell)
    {
        DailyDate day;
        if (!CalendarModel.TryGetDay(ViewYear, ViewMonth, cell, out day)) return;

        if (!DailyProgress.IsPlayable(day))
        {
            if (messageText != null) messageText.text = Loc.Get(CodeStrings.CalendarDayLocked);
            return;
        }

        ClearMessage();
        DailyLauncher.Open(day);
    }

    private void ClearMessage()
    {
        if (messageText != null) messageText.text = "";
    }

    // ------------------------------------------------------------------- görünüm

    public void Refresh()
    {
        if (cells == null) return;

        DailyDate today = DailyClock.LocalToday;

        // Ay sınırlarına kırp (saat değiştiyse gösterilen ay dışarıda kalabilir)
        int min = CalendarModel.MinMonthKey(today, DailyCalendar.Epoch);
        int max = CalendarModel.MaxMonthKey(today);
        if (viewKey < min) viewKey = min;
        if (viewKey > max) viewKey = max;

        if (monthText != null)
        {
            monthText.text = Loc.Format(CodeStrings.CalendarMonthYear,
                Loc.Get(CodeStrings.CalendarMonthPrefix + ViewMonth), ViewYear);
        }

        if (weekdayTexts != null)
        {
            for (int i = 0; i < weekdayTexts.Length && i < CalendarModel.Columns; i++)
            {
                if (weekdayTexts[i] != null)
                    weekdayTexts[i].text = Loc.Get(CodeStrings.CalendarWeekdayPrefix + (i + 1));
            }
        }

        // Ay tamamlama işareti (3.4): kayda yazılmış "tamamlandı" bilgisinden, ay başına.
        // Renk tek başına anlatmaz: işaret bir METİN ("TAMAMLANDI").
        if (monthDoneText != null)
        {
            bool tamam = DailyProgress.IsMonthCompleted(ViewYear, ViewMonth);
            monthDoneText.gameObject.SetActive(tamam);
            monthDoneText.text = Loc.Get(CodeStrings.CalendarMonthDone);
        }

        for (int i = 0; i < cells.Length; i++) DrawCell(i);

        if (prevButton != null) prevButton.interactable = CalendarModel.CanGoPrevious(viewKey, today, DailyCalendar.Epoch);
        if (nextButton != null) nextButton.interactable = CalendarModel.CanGoNext(viewKey, today);

        DrawSummary();
    }

    private void DrawCell(int index)
    {
        Cell c = cells[index];
        if (c == null) return;

        DailyDate day;
        bool inMonth = CalendarModel.TryGetDay(ViewYear, ViewMonth, index, out day);

        // Ay dışındaki hücre: görünmez ve dokunulamaz
        if (c.button != null)
        {
            c.button.interactable = inMonth;
            Graphic raycast = c.button.targetGraphic;
            if (raycast != null) raycast.raycastTarget = inMonth;
        }
        SetShown(c.face, inMonth);
        SetShown(c.number, inMonth);
        if (!inMonth)
        {
            SetShown(c.ring, false);
            SetShown(c.lockIcon, false);
            return;
        }

        DailyProgress.DayState state = DailyProgress.StateOf(day);

        Sprite sprite = openSprite;
        bool ring = false;
        bool lockShown = false;
        Color numberColor = theme != null ? theme.palette.textPrimary : Color.white;

        switch (state)
        {
            case DailyProgress.DayState.Solved:
                sprite = doneSprite;
                break;

            case DailyProgress.DayState.TodaySolved:
                sprite = doneSprite;
                ring = true;
                if (theme != null) numberColor = theme.palette.warning;
                break;

            case DailyProgress.DayState.Today:
                sprite = openSprite;
                ring = true;
                if (theme != null) numberColor = theme.palette.warning;
                break;

            case DailyProgress.DayState.Missed:
                sprite = openSprite;
                break;

            case DailyProgress.DayState.Locked:
                sprite = lockedSprite;
                lockShown = true;
                if (theme != null) numberColor = theme.palette.textSecondary;
                break;
        }

        if (c.face != null) c.face.sprite = sprite;
        if (c.number != null)
        {
            c.number.text = day.Day.ToString();
            c.number.color = numberColor;
        }
        SetShown(c.ring, ring);
        SetShown(c.lockIcon, lockShown);
    }

    private void DrawSummary()
    {
        int streak = DailyProgress.CurrentStreak;

        if (solvedText != null)
            solvedText.text = Loc.Format(CodeStrings.CalendarSolvedCount, DailyProgress.SolvedCount);

        if (streakText != null)
        {
            streakText.text = streak > 0
                ? Loc.Format(CodeStrings.DailyStreakDays, streak)
                : Loc.Get(CodeStrings.DailyStreakNone);
        }

        if (longestText != null)
            longestText.text = Loc.Format(CodeStrings.CalendarLongest, DailyProgress.LongestStreak);

        if (freezeText != null)
        {
            string metin = Loc.Get(DailyProgress.FreezeAvailableThisMonth
                ? CodeStrings.CalendarFreezeReady
                : CodeStrings.CalendarFreezeUsed);

            // Satın alınmış yedek numune (3.4): ayın bedava hakkından SONRA kullanılır.
            int stok = DailyProgress.FreezeStock;
            if (stok > 0) metin += " · " + Loc.Format(CodeStrings.CalendarFreezeStock, stok);
            freezeText.text = metin;
        }
    }

    private static void SetShown(Graphic g, bool shown)
    {
        if (g != null && g.enabled != shown) g.enabled = shown;
    }
}
