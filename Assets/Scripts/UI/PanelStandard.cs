using UnityEngine;

/// <summary>
/// ARAYÜZ STANDARDI (3.6) — geri düğmesi ve panel boyut sınıfları için TEK kaynak.
/// Kurucular, kapılar (<c>NexumValidation</c>) ve testler aynı sabitleri okur;
/// ikinci bir tablo tutulmaz. Gerekçe ve tablo: <c>docs/DESIGN_TOKENS.md</c> 17,
/// <c>docs/UI_CONSISTENCY.md</c>.
///
/// Ölçüler 1080 birimlik tasarım genişliğindedir. Canvas Expand modunda
/// olduğu için genişlik hiçbir zaman 1080'in altına düşmez.
/// </summary>
public static class PanelStandard
{
    // ------------------------------------------------------------------ geri düğmesi

    /// <summary>Geri düğmesinin objesinin adı. Kurucu adla bulur, kapı adla arar.</summary>
    public const string BackName = "BackButton";

    /// <summary>Görünen simgenin kenarı (birim). Dokunma alanı BUNDAN bağımsız (144).</summary>
    public const float BackSize = 120f;

    /// <summary>Simgenin sol kenarının SafeArea sol kenarına uzaklığı.</summary>
    public const float BackMarginLeft = 50f;

    /// <summary>Simgenin üst kenarının SafeArea üst kenarına uzaklığı.</summary>
    public const float BackMarginTop = 40f;

    /// <summary>Dokunma alanı (saydam <c>TouchArea</c> çocuğu). Grafik BÜYÜTÜLMEZ.</summary>
    public const float BackTouch = 144f;

    /// <summary>Kök anchor: panelin sol üst köşesi (pivot ortada).</summary>
    public static readonly Vector2 BackAnchor = new Vector2(0f, 1f);

    /// <summary>Anchor'a göre merkez konumu: sol 50 + yarım boy, üst 40 + yarım boy.</summary>
    public static Vector2 BackCenter
    {
        get { return new Vector2(BackMarginLeft + BackSize * 0.5f, -(BackMarginTop + BackSize * 0.5f)); }
    }

    /// <summary>
    /// Geri simgesini AYNI görsel olarak kullanan ama geri düğmesi OLMAYAN
    /// adım düğmeleri ("‹ ay ›", "‹ saat ›"). Kapı bunları standart dışı saymaz.
    /// </summary>
    public static readonly string[] Steppers = { "PrevButton", "NextButton", "EarlierButton", "LaterButton" };

    // ------------------------------------------------------------------ SafeArea dışı paneller

    /// <summary>
    /// SafeArea'nın DIŞINDA kalan modal/karartma panellerinde (Canvas'ın doğrudan çocukları) etkileşimli
    /// ya da metin objesi, ekranın üstünden bu kadar uzakta bitmeli (tipik çentik / durum çubuğu bandı).
    /// </summary>
    public const float OutsideSafeTop = 160f;

    /// <summary>Alt kenardan bu kadar içeride başlamalı (tipik hareket çubuğu bandı).</summary>
    public const float OutsideSafeBottom = 100f;

    // ------------------------------------------------------------------ panel sınıfları

    /// <summary>Panelin üç sınıfı. Bunların dışında panel biçimi YOK.</summary>
    public enum PanelClass
    {
        /// <summary>Ebeveyni (SafeAreaRoot ya da Canvas) tamamen kaplar: stretch, ofset 0.</summary>
        FullScreen = 0,

        /// <summary>Ortada sabit boyutlu kart; genişlik <see cref="ModalMaxWidth"/> ya da altı.</summary>
        ModalCard = 1,

        /// <summary>Tam genişlikte ama yüksekliği ekranın bir kısmı olan sayfa (alt bant, yarım sayfa).</summary>
        SubPage = 2,

        /// <summary>Hiçbirine uymuyor — kapı bunu FAIL sayar.</summary>
        None = 3,
    }

    /// <summary>Modal kartın en geniş hâli: 1080 tabanında her yandan 60 boşluk.</summary>
    public const float ModalMaxWidth = 960f;

    /// <summary>Kartın ekran kenarından en az uzaklığı (1080 tabanı).</summary>
    public const float ModalMargin = 60f;

    /// <summary>Tolerans (birim): anchor/ofset yuvarlama farkları.</summary>
    private const float Tol = 1.5f;

    /// <summary>
    /// Panelin kayıtlı anchor ve boyutundan sınıfını söyler.
    /// <paramref name="parentSize"/> ebeveynin referans boyutu (1080×1920 tabanı).
    /// </summary>
    public static PanelClass Classify(Vector2 anchorMin, Vector2 anchorMax, Vector2 sizeDelta,
                                      Vector2 parentSize)
    {
        bool stretchX = anchorMax.x - anchorMin.x > 0.99f;
        bool stretchY = anchorMax.y - anchorMin.y > 0.99f;

        float w = stretchX ? parentSize.x + sizeDelta.x : sizeDelta.x;
        float h = stretchY ? parentSize.y + sizeDelta.y : sizeDelta.y;

        bool fullW = w >= parentSize.x - Tol;
        bool fullH = h >= parentSize.y - Tol;

        if (fullW && fullH) return PanelClass.FullScreen;
        if (fullW) return PanelClass.SubPage;
        if (w > 0f && w <= ModalMaxWidth + Tol && h > 0f) return PanelClass.ModalCard;
        return PanelClass.None;
    }
}
