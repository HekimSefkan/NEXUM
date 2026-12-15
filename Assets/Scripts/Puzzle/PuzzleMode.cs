using System;
using System.Collections.Generic;
using Nexum.Daily;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// BULMACA MODU (Faz 3 / 3.2) — Game sahnesinin günlük bulmaca için çalışma biçimi.
///
/// <b>Yeni sahne YOK.</b> Aynı Game sahnesi yüklenir; bu sınıf "bulmaca modu
/// açık" bilgisini ve bulmaca durumunu tutar, <c>GridManager</c> / <c>LevelManager</c>
/// / <c>UIManager</c> küçük, davranışı değiştirmeyen koruyucularla ona bakar.
///
/// <b>Mod açıkken:</b>
///  - tahta üreteçten gelen SABİT tahtadır; yeni taş doğmaz (melez doğma da yok),
///  - hedefler bulmacanın hedefleridir (bölüm hedefi yerine),
///  - oyun modu ayardan bağımsız Normal'dir (serbest modda kazanma yok, sınavda x2),
///  - geri al / ipucu / Joker kapalı (bedel ve yardım bayrağı yazmaz),
///  - <b>KAYDA YALNIZCA GÜNLÜK ALANLAR YAZILIR</b> (3.3: çözülen günler, seri,
///    numune — <c>DailyProgress</c>; 3.4: günlük ödül defterleri, XP, RP ve
///    günlük rozetler — <c>DailyRewards</c>). Ömür boyu sayaçlar, tarif keşfi,
///    <c>totalSynthesis</c>, yıldız, bölüm verisi, kaza sayacı yine dokunulmaz.
///
/// <b>Ömür.</b> Mod yalnızca Game sahnesinde yaşar: başka bir sahne yüklenince
/// (<c>AppBootstrap</c>) kapanır. "Tekrar dene" aynı sahneyi yeniden yükler ve
/// mod açık kalır (tahta baştan kurulur, sınırsız, ceza yok).
/// </summary>
public static class PuzzleMode
{
    public const string Tag = "NEXUM_PUZZLE";

    public enum State { Idle, Playing, Solved, Failed }
    public enum FailReason { None, OutOfMoves, Stuck }

    /// <summary>Bulmaca modu açık mı? (GridManager / LevelManager / UIManager bunu okur.)</summary>
    public static bool Active { get; private set; }

    public static DailyPuzzle Puzzle { get; private set; }
    public static State Current { get; private set; }
    public static FailReason Reason { get; private set; }

    /// <summary>Bu oturumda kaç kez baştan denendi (1 = ilk deneme). KAYDA yazılmaz.</summary>
    public static int Attempt { get; private set; }

    public static int MovesUsed { get; private set; }
    public static int MoveLimit { get { return Puzzle != null ? Puzzle.MoveLimit : 0; } }

    /// <summary>Durum ya da hamle sayısı değişince (arayüz dinler).</summary>
    public static event Action Changed;

    private static List<LevelGoal> goals;

    // Hedefler tamamlandı ama hamle henüz sayılmadı: kazanma kontrolü Shift'in
    // ORTASINDA çalışır, hamle döngü bittikten sonra sayılır. Çözüldü kararı
    // Evaluate'te verilir ki kazandıran hamle de sayıya girsin.
    private static bool solvedPending;

    // ------------------------------------------------------------ türler

    /// <summary>Izgara üzerinde oynanan türler. Öteki ikisi ızgarasız paneldir.</summary>
    public static bool IsGridType(DailyPuzzleType type)
    {
        return type == DailyPuzzleType.TargetSynthesis
            || type == DailyPuzzleType.MissingRecipe
            || type == DailyPuzzleType.Chain;
    }

    public static string TypeName(DailyPuzzleType type)
    {
        switch (type)
        {
            case DailyPuzzleType.TargetSynthesis: return Loc.Get(CodeStrings.PuzzleTypeTarget);
            case DailyPuzzleType.MissingRecipe: return Loc.Get(CodeStrings.PuzzleTypeMissing);
            case DailyPuzzleType.FormulaRiddle: return Loc.Get(CodeStrings.PuzzleTypeFormula);
            case DailyPuzzleType.FindTheAccident: return Loc.Get(CodeStrings.PuzzleTypeAccident);
            default: return Loc.Get(CodeStrings.PuzzleTypeChain);
        }
    }

    // ------------------------------------------------------------ başlatma

    /// <summary>Bulmaca modunu açar ve Game sahnesini yükler. Izgara türü olmalı.</summary>
    public static bool Launch(DailyPuzzle puzzle)
    {
        if (puzzle == null || !IsGridType(puzzle.Type))
        {
            Debug.LogWarning($"{Tag}: ızgara türü değil, Game sahnesi açılmadı");
            return false;
        }

        Begin(puzzle);
        SceneManager.LoadScene("Game");
        return true;
    }

    /// <summary>Modu açar (sahne yüklemeden): testler ve Launch bunu kullanır.</summary>
    public static void Begin(DailyPuzzle puzzle)
    {
        Active = true;
        Puzzle = puzzle;
        Attempt = 1;
        ResetRun();
    }

    /// <summary>Modu kapatır. Başka bir sahne yüklenince AppBootstrap çağırır.</summary>
    public static void End()
    {
        Active = false;
        Puzzle = null;
        goals = null;
        Attempt = 0;
        ResetRun();
    }

    /// <summary>"Tekrar dene": sayaç artar, aynı sahne yeniden yüklenir (tahta baştan kurulur).</summary>
    public static void Retry()
    {
        if (!Active) return;
        Attempt++;
        ResetRun();
        SceneManager.LoadScene("Game");
    }

    private static void ResetRun()
    {
        Current = State.Idle;
        Reason = FailReason.None;
        MovesUsed = 0;
        solvedPending = false;
        goals = null;
        if (Changed != null) Changed();
    }

    /// <summary>GridManager.Start tahtayı kurunca çağırır.</summary>
    public static void BeginPlay()
    {
        Current = State.Playing;
        Reason = FailReason.None;
        MovesUsed = 0;
        solvedPending = false;
        if (Changed != null) Changed();
    }

#if UNITY_EDITOR
    /// <summary>
    /// YALNIZCA cihaz görüntüsü aracı (edit mode, oyun çalışmıyor): ekranı
    /// belirli bir durumda göstermek için durumu doğrudan kurar. Oyun kodu
    /// çağırmaz; yayın derlemesinde yoktur.
    /// </summary>
    public static void EditorPreview(DailyPuzzle puzzle, State state, FailReason reason, int movesUsed)
    {
        Active = true;
        Puzzle = puzzle;
        Attempt = 1;
        Current = state;
        Reason = reason;
        MovesUsed = movesUsed;
        solvedPending = false;
    }
#endif

    // ------------------------------------------------------------ hedefler

    /// <summary>
    /// Bulmacanın hedeflerini bu bölümün hedef listesi yerine koyar
    /// (YALNIZCA bellekte; sahne dosyası değişmez, sahne yeniden yüklenince
    /// asıl hedefler geri gelir). LevelManager.Awake çağırır: hedef kutuları
    /// ve kazanma kontrolü böylece hiçbir değişiklik olmadan çalışır.
    /// </summary>
    public static void InstallGoals(LevelData level, GridManager grid)
    {
        if (!Active || Puzzle == null || level == null) return;

        goals = new List<LevelGoal>();
        foreach (DailyGoalEntry g in Puzzle.Goals)
        {
            GameObject prefab = FindTilePrefab(grid, g.Tile);
            if (prefab == null)
            {
                Debug.LogError($"{Tag}: hedef taşın prefab'ı yok -> {g.Tile}");
                continue;
            }
            goals.Add(new LevelGoal { targetPrefab = prefab, targetAmount = g.Amount, currentAmount = 0 });
        }
        level.levelGoals = goals;
    }

    /// <summary>Taş adından prefab: önce tarif ürünleri, sonra temel elementler.</summary>
    public static GameObject FindTilePrefab(GridManager grid, string tileName)
    {
        if (grid == null) return null;
        if (grid.recipes != null)
        {
            foreach (MergeRecipe r in grid.recipes)
            {
                if (r.resultPrefab != null && r.resultPrefab.name == tileName) return r.resultPrefab;
            }
        }
        if (grid.basicElements != null)
        {
            foreach (GameObject e in grid.basicElements)
            {
                if (e != null && e.name == tileName) return e;
            }
        }
        return null;
    }

    // ------------------------------------------------------------ oyun akışı

    /// <summary>Tahtayı değiştiren bir hamle yapıldı.</summary>
    public static void NoteMove()
    {
        if (!Active || Current != State.Playing) return;
        MovesUsed++;
        if (Changed != null) Changed();
    }

    /// <summary>
    /// Tüm hedefler tamam (GridManager.CheckWinCondition). Karar hamle
    /// sayıldıktan sonra <see cref="Evaluate"/>'te kesinleşir.
    /// </summary>
    public static void NoteSolved()
    {
        if (!Active || Current != State.Playing) return;
        solvedPending = true;
    }

    /// <summary>
    /// Hamle bittikten sonra çağrılır: çözülmediyse ve sınır dolduysa ya da
    /// tahta kilitlendiyse başarısız. Çözüldüyse hiçbir şey yapmaz (son izinli
    /// hamlede hedef tamamlanırsa bulmaca ÇÖZÜLMÜŞTÜR).
    /// </summary>
    public static void Evaluate(bool boardLocked)
    {
        if (!Active || Current != State.Playing) return;

        if (solvedPending)
        {
            solvedPending = false;
            Current = State.Solved;
            Reason = FailReason.None;

            // 3.3/3.4: kayda YALNIZCA günlük alanlar yazılır: takvim/seri/numune
            // (DailyProgress) ve ödül defterleri, XP, RP, günlük rozetler
            // (DailyRewards). Keşif, totalSynthesis, yıldızlar ve bölüm verisi
            // yine dokunulmaz. Tekrar oynanan çözülmüş gün ikinci kez bir şey
            // değiştirmez (kümeler, seri ve ödül defteri tarih başına tek kez).
            DailyRewards.Solved(Puzzle.Date);

            if (Changed != null) Changed();
            Debug.Log($"{Tag}: ÇÖZÜLDÜ {Puzzle.Date} {Puzzle.Type} hamle {MovesUsed}/{Puzzle.MoveLimit} deneme {Attempt}");
            return;
        }

        if (MovesUsed >= Puzzle.MoveLimit) Fail(FailReason.OutOfMoves);
        else if (boardLocked) Fail(FailReason.Stuck);
    }

    private static void Fail(FailReason reason)
    {
        Current = State.Failed;
        Reason = reason;
        if (Changed != null) Changed();
        Debug.Log($"{Tag}: BAŞARISIZ ({reason}) {Puzzle.Date} {Puzzle.Type} hamle {MovesUsed}/{Puzzle.MoveLimit} deneme {Attempt}");
    }
}
