using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BÖLÜM HARİTASI DÜĞÜMÜNÜN DURUMU (Faz 2 / 2.5).
///
/// Üç durum, <see cref="LevelProgress.StateOf"/>'tan — düğüm kendi
/// ilerleme kuralını YAZMAZ:
///   TAMAMLANDI -> "done" kapsülü, yıldızlar + en iyi hamle görünür
///   AÇIK       -> "open" kapsülü; SIRADAKİ bölümse vurgu şeridi
///   KİLİTLİ    -> "locked" kapsülü: KARANLIK DEĞİL siluet; hedef
///                 formülü OKUNUR kalır, üstünde küçük kilit simgesi
///
/// <b>Kilitli düğüm neden karanlık değil.</b> Harita bir vitrin: oyuncu
/// "sırada ne var" sorusunun cevabını görmeli, yoksa ilerlemek için bir
/// neden kalmaz. Kilitli düğüme dokunmak önizleme AÇMAZ (o keşfi
/// bozardı), yalnızca hangi bölümün tamamlanması gerektiğini söyler —
/// kararı <see cref="LevelMapPanel.TapLevel"/> verir.
///
/// <b>Hedef formülü ELLE YAZILMAZ.</b> Metin katalogdan geliyor
/// (<see cref="LevelPlan.Goals"/>); sahnede pişirilseydi tarif tablosu
/// değişince düğüm yanlış bileşiği gösterirdi ve bunu hiçbir ölçüm
/// söylemezdi. Punto kurucuda pişirilmiş (çalışma zamanı auto-size yok):
/// tek hedefli bölümde büyük, iki hedefli bölümde küçük.
///
/// <b>Kapsülün Image'ını YALNIZCA bu bileşen yazar.</b> 2.2'ye kadar
/// <c>LevelMenuManager.UpdateLevelButtons</c> da sprite ve renk
/// yazıyordu; iki yazıcı aynı alanı farklı kurala göre sürüyordu. O
/// metot artık buraya devrediyor (tek kaynak).
/// </summary>
public class LevelNodeView : MonoBehaviour
{
    [Tooltip("Bu düğümün bölüm indeksi (0 tabanlı).")]
    public int levelIndex;

    [Tooltip("Kapsülün kendi Image'ı (durum sprite'ı buraya yazılır).")]
    public Image fill;

    [Tooltip("Düğümün butonu; kilitli bölümde de ETKİN kalır (mesaj verir).")]
    public Button button;

    [Tooltip("Hedef formülü; metin LevelPlan'den gelir.")]
    public TextMeshProUGUI goalText;

    [Tooltip("\"27 / 37 hamle\"; yalnızca tamamlanmış bölümde görünür.")]
    public TextMeshProUGUI bestText;

    [Tooltip("\"SIRADAKİ\" vurgu şeridi; yalnızca sıradaki bölümde açık.")]
    public GameObject nextBadge;

    [Tooltip("Kilit simgesi; yalnızca kilitli bölümde açık.")]
    public GameObject lockIcon;

    [Header("Durum görselleri")]
    public Sprite doneSprite;
    public Sprite openSprite;
    public Sprite lockedSprite;

    [Header("Metin renkleri")]
    [Tooltip("Açık / tamamlanmış bölümde hedef formülünün rengi.")]
    public Color goalColor = Color.white;

    [Tooltip("Kilitli bölümde hedef formülünün rengi (sönük ama okunur).")]
    public Color goalLockedColor = Color.gray;

    /// <summary>Son çizilen durum (test ve ölçüm için).</summary>
    public LevelProgress.State State { get; private set; }

    /// <summary>Son çizimde "sıradaki" miydi? (test için)</summary>
    public bool IsNext { get; private set; }

    private void OnEnable()
    {
        Apply();
    }

    /// <summary>Düğümü güncel kayda göre çizer.</summary>
    public void Apply()
    {
        State = LevelProgress.StateOf(levelIndex);
        IsNext = levelIndex == LevelProgress.NextLevelIndex;

        if (fill != null)
        {
            Sprite hedef = State == LevelProgress.State.Completed ? doneSprite
                         : State == LevelProgress.State.Open ? openSprite
                         : lockedSprite;
            if (hedef != null) fill.sprite = hedef;

            // Renk sprite'ın KENDİSİNDE: kit üreteci üç durumu ayrı çiziyor
            // (level_node_done/open/locked). Burada ayrıca tint vermek
            // rengin ikinci bir kaynağı olurdu.
            fill.color = Color.white;
        }

        if (goalText != null)
        {
            goalText.text = GoalLine();
            goalText.color = State == LevelProgress.State.Locked ? goalLockedColor : goalColor;
        }

        // En iyi sonuç yalnızca TAMAMLANMIŞ bölümde: açık ama oynanmamış
        // bölümde "0 / 37" yazmak sahte veri olurdu.
        if (bestText != null)
        {
            int enIyi = LevelProgress.BestMoves(levelIndex);
            bool goster = State == LevelProgress.State.Completed && enIyi > 0;
            if (bestText.gameObject.activeSelf != goster) bestText.gameObject.SetActive(goster);
            if (goster) bestText.text = MoveCount.ForLevel(levelIndex, enIyi, true);
        }

        // Vurgu TEK KAYNAKTAN: kahraman kartın açtığı bölümle aynı
        // (LevelProgress.NextLevelIndex). İkisi ayrı hesaplansaydı menüde
        // "Bölüm 4" yazarken haritada 5. düğüm vurgulanabilirdi.
        if (nextBadge != null && nextBadge.activeSelf != IsNext) nextBadge.SetActive(IsNext);

        bool kilitli = State == LevelProgress.State.Locked;
        if (lockIcon != null && lockIcon.activeSelf != kilitli) lockIcon.SetActive(kilitli);
    }

    /// <summary>
    /// Hedef formülleri, katalog sırasıyla: "H₂CO₃ · CaCO₃".
    /// Ayırıcı sözlükte (dil değişince orada değişir).
    /// </summary>
    private string GoalLine()
    {
        System.Collections.Generic.List<LevelPlan.Goal> hedefler = LevelPlan.Goals(levelIndex);
        if (hedefler.Count == 0) return string.Empty;

        string ayirici = Loc.Get(CodeStrings.MapGoalSeparator);
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < hedefler.Count; i++)
        {
            if (i > 0) sb.Append(ayirici);
            sb.Append(hedefler[i].symbol);
        }
        return sb.ToString();
    }
}
