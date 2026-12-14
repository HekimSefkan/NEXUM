using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// LABORATUVAR DONANIMI — SAHNEDEKİ DAVRANIŞ VE SIĞMA (Faz 2 / 2.6).
///
/// Davranış: fiyat butonu SATIN ALMAZ (onay kartı açar), vazgeçmek ve geri
/// tuşu hiçbir şey harcamaz, yetmeyen bakiyede kart açılmaz, kalıcı
/// dinleyiciler doğru kimliğe bağlı. Çip ve imza: bakiye profil şeridine,
/// ad + rütbe defterin altına yazılıyor.
///
/// Sığma: dört canvas boyutu × iki dil, %85 doluluk + genişlik kuralı;
/// nesne listesi elle yazılmaz, bölümün satırları ve kartın metinleri
/// canlı nesnelerden gezilir.
/// </summary>
public class LabEquipmentTests
{
    private const string Tag = "NEXUM_EQUIP_TEST";

    private static readonly Loc.Language[] Diller = { Loc.Language.Turkish, Loc.Language.English };

    private string yedek;
    private Loc.Language onceki;
    private MonoBehaviour bolum;
    private Transform panel;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yedek = SaveService.ExportRaw();
        SaveService.ImportRaw(null);
        SaveService.Data.recipeBackfillDone = 1;
        SaveService.Data.xpBackfillDone = 1;
        SaveService.Data.rpBackfillDone = 1;
        SaveService.Data.playerName = "Test Kimyager";
        onceki = Loc.Current;

        SceneManager.LoadScene("MainMenu");
        yield return null;
        yield return new WaitForSeconds(0.8f);

        bolum = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == "LabEquipmentSection");
        Assert.IsNotNull(bolum, "LabEquipmentSection yok (LabEquipmentBuilder koşturuldu mu?)");

        MonoBehaviour lab = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == "MyLabPanel");
        Assert.IsNotNull(lab, "MyLabPanel yok");
        panel = lab.transform;

        lab.gameObject.SetActive(true);
        lab.transform.localScale = Vector3.one;
        yield return null;
    }

    [TearDown]
    public void GeriYukle()
    {
        Loc.SetLanguage(onceki);
        SaveService.ImportRaw(yedek);
    }

    // --- Assembly-CSharp tipleri Reflect üzerinden (test derlemesi onları göremez)

    private void Yenile() { Reflect.Call(bolum, "Refresh"); }

    private bool KartAcik { get { return Reflect.Get<bool>(bolum, "IsConfirmOpen"); } }

    private int Bekleyen { get { return Reflect.Get<int>(bolum, "PendingId"); } }

    private GameObject KartKok { get { return Reflect.Get<GameObject>(bolum, "confirmRoot"); } }

    private TMP_Text Alan(string ad) { return Reflect.Get<TMP_Text>(bolum, ad); }

    private List<object> Satirlar()
    {
        List<object> sonuc = new List<object>();
        foreach (object r in (System.Collections.IEnumerable)Reflect.Get(bolum, "rows")) sonuc.Add(r);
        return sonuc;
    }

    private static int Id(object satir) { return Reflect.Get<int>(satir, "id"); }
    private static Button Al(object satir) { return Reflect.Get<Button>(satir, "buyButton"); }
    private static TMP_Text Yazi(object satir, string ad) { return Reflect.Get<TMP_Text>(satir, ad); }

    private static string Efekt(int id, int tier) { return Reflect.Call<string>("UpgradeText", "Effect", id, tier); }
    private static string Ad(int id) { return Reflect.Call<string>("UpgradeText", "Name", id); }

    private Button Dugme(string yol)
    {
        Transform t = panel.Find(yol);
        Assert.IsNotNull(t, "yok: " + yol);
        Button b = t.GetComponent<Button>();
        Assert.IsNotNull(b, "Button yok: " + yol);
        return b;
    }

    // ===================================================== yapı

    [UnityTest]
    public IEnumerator HerYukseltmeninSatiriVar_Tablodan()
    {
        Yenile();
        yield return null;

        List<object> satirlar = Satirlar();
        Assert.AreEqual(UpgradeTable.Count, satirlar.Count, "satır sayısı tabloyla aynı olmalı");
        for (int id = 0; id < UpgradeTable.Count; id++)
        {
            object r = satirlar[id];
            Assert.AreEqual(id, Id(r));
            Assert.IsNotNull(Yazi(r, "nameText"), "ad bağlı değil: " + id);
            Assert.IsNotNull(Yazi(r, "effectText"), "etki bağlı değil: " + id);
            Assert.IsNotNull(Al(r), "buton bağlı değil: " + id);
            Assert.IsNotNull(Yazi(r, "priceText"), "fiyat bağlı değil: " + id);
            Assert.IsNotNull(Yazi(r, "doneText"), "tamam etiketi bağlı değil: " + id);
            Assert.AreEqual(Ad(id), Yazi(r, "nameText").text);
        }
        Assert.IsNotNull(KartKok, "onay kartı bağlı değil");
        Assert.IsFalse(KartKok.activeSelf, "onay kartı KAPALI başlamalı");
    }

    /// <summary>Bölüm raf listesinin ÜSTÜNDE ve raflar yerinde.</summary>
    [UnityTest]
    public IEnumerator BolumRaflarinUstunde()
    {
        Transform content = bolum.transform.parent;
        Assert.AreEqual(0, bolum.transform.GetSiblingIndex(), "donanım bölümü listenin ilk çocuğu olmalı");
        Assert.IsTrue(content.GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith("Slot_")),
                      "raf yuvaları kaybolmuş");
        yield return null;
    }

    // ===================================================== onay adımı

    [UnityTest]
    public IEnumerator FiyatButonuSatinAlmaz_OnayKartiAcar_VazgecHarcamaz()
    {
        SaveService.Data.researchPoints = 1000;
        Yenile();

        // GERÇEK yoldan: butonun kalıcı dinleyicisi
        Al(Satirlar()[UpgradeTable.CatalystId]).onClick.Invoke();
        yield return null;

        Assert.IsTrue(KartAcik, "fiyat butonu onay kartını açmadı");
        Assert.AreEqual(UpgradeTable.CatalystId, Bekleyen, "kalıcı dinleyici yanlış kimliğe bağlı");
        Assert.AreEqual(1000, ResearchService.Balance, "onaydan ÖNCE puan harcandı");
        Assert.AreEqual(0, UpgradeService.TierOf(UpgradeTable.CatalystId));

        Dugme("UpgradeConfirm/Frame/ConfirmNo").onClick.Invoke();
        yield return null;

        Assert.IsFalse(KartAcik, "VAZGEÇ kartı kapatmadı");
        Assert.AreEqual(1000, ResearchService.Balance, "VAZGEÇ puan harcadı");
        Assert.AreEqual(0, UpgradeService.TierOf(UpgradeTable.CatalystId));
    }

    [UnityTest]
    public IEnumerator Onay_TamFiyatiDuserBasamakVerir_KartKapanir()
    {
        SaveService.Data.researchPoints = 1000;
        Yenile();

        Al(Satirlar()[UpgradeTable.CatalystId]).onClick.Invoke();
        Dugme("UpgradeConfirm/Frame/ConfirmYes").onClick.Invoke();
        yield return null;

        Assert.IsFalse(KartAcik);
        Assert.AreEqual(1000 - UpgradeTable.CatalystPrices[0], ResearchService.Balance);
        Assert.AreEqual(1, UpgradeService.TierOf(UpgradeTable.CatalystId));

        // ikinci onay tek başına ikinci satın alma yapmaz
        Dugme("UpgradeConfirm/Frame/ConfirmYes").onClick.Invoke();
        yield return null;
        Assert.AreEqual(1, UpgradeService.TierOf(UpgradeTable.CatalystId), "kart kapalıyken onay satın aldı");
        Assert.AreEqual(1000 - UpgradeTable.CatalystPrices[0], ResearchService.Balance);
    }

    [UnityTest]
    public IEnumerator YetersizBakiye_KartAcilmaz_DugmeKapali()
    {
        SaveService.Data.researchPoints = UpgradeTable.CatalystPrices[0] - 1;
        Yenile();
        yield return null;

        Assert.IsFalse(Al(Satirlar()[UpgradeTable.CatalystId]).interactable, "alınamayan satırın butonu açık");

        Reflect.Call(bolum, "RequestPurchase", UpgradeTable.CatalystId);
        Assert.IsFalse(KartAcik, "bakiye yetmezken kart açıldı");
        Assert.AreEqual(UpgradeTable.CatalystPrices[0] - 1, ResearchService.Balance);
    }

    [UnityTest]
    public IEnumerator PanelKapaninca_BekleyenKartKapanir_PuanHarcanmaz()
    {
        SaveService.Data.researchPoints = 1000;
        Yenile();
        Reflect.Call(bolum, "RequestPurchase", UpgradeTable.ReagentId);
        Assert.IsTrue(KartAcik);

        panel.gameObject.SetActive(false);
        yield return null;
        panel.gameObject.SetActive(true);
        yield return null;

        Assert.IsFalse(KartAcik, "kapanıp açılınca eski kart kaldı");
        Assert.AreEqual(-1, Bekleyen);
        Assert.AreEqual(1000, ResearchService.Balance);
    }

    [UnityTest]
    public IEnumerator SonBasamak_TamamYazarButonGizlenir()
    {
        SaveService.Data.researchPoints = 100000;
        for (int id = 0; id < UpgradeTable.Count; id++)
            while (UpgradeService.TryPurchase(id) == UpgradeService.PurchaseResult.Ok) { }

        Yenile();
        yield return null;

        foreach (object r in Satirlar())
        {
            Assert.IsTrue(Yazi(r, "doneText").gameObject.activeSelf, $"{Id(r)}: TAMAM görünmüyor");
            Assert.IsFalse(Al(r).gameObject.activeSelf, $"{Id(r)}: tamamlanan satırın butonu duruyor");
        }
    }

    [UnityTest]
    public IEnumerator SinavModu_NotGorunur_DigerModlardaGizli()
    {
        SaveService.Data.gameMode = UpgradeTable.ExamGameMode;
        Yenile();
        Assert.IsTrue(Alan("examNoteText").gameObject.activeSelf, "sınav modunda not yok");

        SaveService.Data.gameMode = 0;
        Yenile();
        Assert.IsFalse(Alan("examNoteText").gameObject.activeSelf);
        yield return null;
    }

    // ===================================================== etki cümlesi

    [Test]
    public void EtkiCumlesi_MevcutVeSonrakiDegeriYazar()
    {
        Loc.SetLanguage(Loc.Language.Turkish);

        // beklenen metin AYNI kalıptan kurulur: ok denklem gösterimiyle aynı sprite
        string beklenen = Loc.Format(CodeStrings.EquipCatalystEffect,
            Reflect.Call<string>("ReactionText", "Equation",
                UpgradeTable.BaseCatalystLimit.ToString(), UpgradeTable.CatalystValues[0].ToString()));
        Assert.AreEqual(beklenen, Efekt(UpgradeTable.CatalystId, 0));

        // son basamakta yalnızca MEVCUT değer var
        int son = UpgradeTable.MaxTier(UpgradeTable.CatalystId);
        string tSon = Efekt(UpgradeTable.CatalystId, son);
        StringAssert.Contains(UpgradeTable.CatalystValues[son - 1].ToString(), tSon);
        Assert.AreEqual(Loc.Format(CodeStrings.EquipCatalystEffect,
                                   UpgradeTable.CatalystValues[son - 1].ToString()), tSon);
    }

    // ===================================================== çip ve imza

    [UnityTest]
    public IEnumerator ProfilSeridi_BakiyeyiYazar()
    {
        SaveService.Data.researchPoints = 345;
        MonoBehaviour hub = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == "MenuHub");
        Assert.IsNotNull(hub, "MenuHub yok");
        TMP_Text chip = Reflect.Get<TMP_Text>(hub, "researchPointsText");
        Assert.IsNotNull(chip, "RP çipi bağlı değil");

        Reflect.Call(hub, "Apply");
        yield return null;

        Assert.AreEqual(Loc.Format(CodeStrings.HubResearchPoints, 345), chip.text);
        Assert.IsFalse(chip.raycastTarget, "çip dokunmayı yakalamamalı");
    }

    [UnityTest]
    public IEnumerator DefterImzasi_YalnizcaSatinAlininca_AdVeRutbe()
    {
        MonoBehaviour defter = Object.FindObjectsOfType<MonoBehaviour>(true)
            .FirstOrDefault(m => m != null && m.GetType().Name == "RecipeBookPanel");
        Assert.IsNotNull(defter, "RecipeBookPanel yok");
        TMP_Text imza = Reflect.Get<TMP_Text>(defter, "signatureText");
        Assert.IsNotNull(imza, "imza alanı bağlı değil");

        defter.gameObject.SetActive(true);
        defter.transform.localScale = Vector3.one;
        Reflect.Call(defter, "Refresh");
        yield return null;
        Assert.IsFalse(imza.gameObject.activeSelf, "imza satın alınmadan görünüyor");

        SaveService.Data.researchPoints = 100000;
        UpgradeService.TryPurchase(UpgradeTable.SignatureId);
        Reflect.Call(defter, "Refresh");
        yield return null;

        Assert.IsTrue(imza.gameObject.activeSelf);
        StringAssert.Contains("Test Kimyager", imza.text);
        StringAssert.Contains(Reflect.Call<string>("RankDisplay", "RankName"), imza.text);
    }

    // ===================================================== sığma

    [UnityTest]
    public IEnumerator Metinler_DortBoyutIkiDilde_Siginiyor()
    {
        RectTransform safeRoot = LayoutCheck.PrepareSafeRoot();
        Assert.IsNotNull(safeRoot, "SafeAreaRoot yok");

        List<string> asanlar = new List<string>();
        List<string> tablo = new List<string>();

        Transform kart = KartKok.transform;
        KartKok.SetActive(true);

        foreach (Vector2 canvas in LayoutCheck.CanvasSizes)
        {
            LayoutCheck.SetCanvasSize(safeRoot, canvas);
            yield return null;

            foreach (Loc.Language dil in Diller)
            {
                Loc.SetLanguage(dil);
                yield return null;
                string ekran = $"{canvas.x:F0}x{canvas.y:F0} [{dil}]";

                // --- bölüm başlıkları: en kötü hâl 5 basamaklı bakiye
                Olc(asanlar, tablo, ekran, "Title", Metin(bolum.transform, "EquipTitle"),
                    Loc.Get(CodeStrings.EquipTitle), true);
                Olc(asanlar, tablo, ekran, "Balance", Alan("balanceText"),
                    Loc.Format(CodeStrings.EquipBalance, 99999), true);
                Olc(asanlar, tablo, ekran, "ExamNote", Alan("examNoteText"),
                    Loc.Get(CodeStrings.EquipExamNote), true);

                // --- satırlar: her basamak durumu
                foreach (object r in Satirlar())
                {
                    int id = Id(r);
                    int max = UpgradeTable.MaxTier(id);
                    Olc(asanlar, tablo, ekran, "Name/" + id, Yazi(r, "nameText"), Ad(id), true);

                    for (int tier = 0; tier <= max; tier++)
                    {
                        Olc(asanlar, tablo, ekran, $"Effect/{id}/t{tier}", Yazi(r, "effectText"),
                            Efekt(id, tier), false);
                    }

                    foreach (int fiyat in UpgradeTable.Prices(id))
                    {
                        Olc(asanlar, tablo, ekran, "Price/" + id, Yazi(r, "priceText"),
                            Loc.Format(CodeStrings.EquipPrice, fiyat), true);
                    }
                    Olc(asanlar, tablo, ekran, "Done/" + id, Yazi(r, "doneText"),
                        Loc.Get(CodeStrings.EquipDone), true);
                }

                // --- onay kartı: en kötü hâl 5 basamaklı bakiyeden düşüş
                Olc(asanlar, tablo, ekran, "ConfirmTitle", Metin(kart, "Frame/ConfirmTitle"),
                    Loc.Get(CodeStrings.EquipConfirmTitle), true);
                Olc(asanlar, tablo, ekran, "ConfirmNote", Metin(kart, "Frame/ConfirmNote"),
                    Loc.Get(CodeStrings.EquipConfirmNote), false);
                Olc(asanlar, tablo, ekran, "ConfirmYes", Metin(kart, "Frame/ConfirmYes/Label"),
                    Loc.Get(CodeStrings.EquipConfirmYes), true);
                Olc(asanlar, tablo, ekran, "ConfirmNo", Metin(kart, "Frame/ConfirmNo/Label"),
                    Loc.Get(CodeStrings.EquipConfirmNo), true);
                Olc(asanlar, tablo, ekran, "ConfirmCost", Alan("confirmCostText"),
                    Loc.Format(CodeStrings.EquipConfirmCost, 99999), true);
                Olc(asanlar, tablo, ekran, "ConfirmBalance", Alan("confirmBalanceText"),
                    Loc.Format(CodeStrings.EquipConfirmBalance,
                        Reflect.Call<string>("ReactionText", "Equation", "99999", "99769")), true);

                for (int id = 0; id < UpgradeTable.Count; id++)
                {
                    Olc(asanlar, tablo, ekran, "ConfirmName/" + id, Alan("confirmNameText"), Ad(id), true);
                    for (int tier = 0; tier < UpgradeTable.MaxTier(id); tier++)
                    {
                        Olc(asanlar, tablo, ekran, $"ConfirmEffect/{id}/t{tier}", Alan("confirmEffectText"),
                            Efekt(id, tier), false);
                    }
                }
            }
        }

        KartKok.SetActive(false);

        Debug.Log($"{Tag}: ölçülen {tablo.Count} metin, aşan {asanlar.Count}, " +
                  $"sınır %{LayoutCheck.MaxFillRatio * 100f:F0}");
        foreach (string s in tablo.OrderByDescending(Doluluk).Take(10)) Debug.Log($"{Tag}_EN_KOTU: {s}");

        Assert.IsEmpty(asanlar, "sığmayan metin: " + string.Join(" | ", asanlar.Take(8)));
    }

    // ------------------------------------------------------------ yardımcı

    private static TMP_Text Metin(Transform kok, string yol)
    {
        Transform t = kok.Find(yol);
        Assert.IsNotNull(t, "yok: " + yol);
        TMP_Text tmp = t.GetComponent<TMP_Text>();
        Assert.IsNotNull(tmp, "TMP yok: " + yol);
        return tmp;
    }

    private static void Olc(List<string> asanlar, List<string> tablo, string ekran,
                            string etiket, TMP_Text tmp, string metin, bool tekSatir)
    {
        if (tmp == null || string.IsNullOrWhiteSpace(metin)) return;

        float y = LayoutCheck.FillRatio(tmp, metin);
        float x = LayoutCheck.FillRatioWidth(tmp, metin);
        int satir = LayoutCheck.LineCount(tmp, metin);

        tablo.Add($"{ekran} {etiket,-24} \"{Kisalt(metin)}\" " +
                  $"kutu {tmp.rectTransform.rect.width:F0}x{tmp.rectTransform.rect.height:F0} " +
                  $"y%{y * 100f:F0} x%{x * 100f:F0} satır {satir}");

        if (y > LayoutCheck.MaxFillRatio)
            asanlar.Add($"{ekran} {etiket} yükseklik %{y * 100f:F0}");
        if (tekSatir && x > LayoutCheck.MaxFillRatio)
            asanlar.Add($"{ekran} {etiket} genişlik %{x * 100f:F0}");
        if (tekSatir && satir > 1)
            asanlar.Add($"{ekran} {etiket} {satir} satıra kırıldı");
    }

    private static float Doluluk(string satir)
    {
        int i = satir.IndexOf("y%");
        float v;
        return i >= 0 && float.TryParse(new string(satir.Substring(i + 2)
            .TakeWhile(char.IsDigit).ToArray()), out v) ? v : 0f;
    }

    private static string Kisalt(string s)
    {
        s = s.Replace(System.Environment.NewLine, " / ").Replace("\n", " / ");
        return s.Length <= 60 ? s : s.Substring(0, 60) + "…";
    }
}
