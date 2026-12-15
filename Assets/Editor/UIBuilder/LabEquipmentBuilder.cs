using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// LABORATUVAR DONANIMI bölümünü ve satın alma onay kartını kurar (2.6).
///
/// Yapı (MyLabPanel altında):
///   Scroll View/Viewport/Content/EquipSection        (Content'in İLK çocuğu)
///     EquipTitle · EquipBalance · EquipExamNote
///     EquipRow_Catalyst / _Assistant / _Reagent / _Signature / _Freeze (3.4)
///       NameText · EffectText · BuyButton(PriceText) · DoneText
///   UpgradeConfirm                                   (tam ekran perde, kapalı)
///     Frame: ConfirmTitle · ConfirmName · ConfirmEffect · ConfirmCost ·
///            ConfirmBalance · ConfirmNote · ConfirmYes · ConfirmNo
///
/// <b>Satır listesi ELLE YAZILMAZ:</b> <see cref="UpgradeTable.Count"/>
/// kadar satır, kimlik sırasıyla kurulur. Yeni bir yükseltme tabloya
/// eklenirse kurucu yeniden koşturulur.
///
/// Bölüm Laboratuvarım'ın içinde olduğu için kurucu, Laboratuvarım'ın
/// kurulu olduğu sahneleri parametre alır (<see cref="Scenes"/>): bugün
/// yalnızca MainMenu. Oyun içinden Laboratuvarım'a giriş eklenirse
/// <c>MyLabBuilder.Scenes</c> ile birlikte buraya da eklenir.
///
/// Menüden: NEXUM → Laboratuvar Donanımını Kur
/// Batch:   -executeMethod LabEquipmentBuilder.Run   (rapor için -dryRun)
/// </summary>
public static class LabEquipmentBuilder
{
    private static readonly string[] Scenes =
    {
        "Assets/Scenes/MainMenu.unity",
    };

    private const string ParentPath = "Canvas/SafeAreaRoot";
    private const string PanelName = "MyLabPanel";
    private const string SectionName = "EquipSection";
    private const string ConfirmName = "UpgradeConfirm";

    private const string CardFramePath = "Assets/Art/UI/panel_lg_normal.png";
    private const string ButtonPrimaryPath = "Assets/Art/UI/btn_primary_normal.png";
    private const string ButtonGhostPath = "Assets/Art/UI/btn_ghost_normal.png";

    private static readonly Vector2 UstOrta = new Vector2(0.5f, 1f);

    // --- ölçüler (birim). Satır genişliği Laboratuvarım'ın raf satırıyla
    // AYNI (3 yuva + 2 aralık): iki bölüm aynı sütunda hizalanır.
    private static float RowWidth { get { return 3f * 240f + 2f * UITokens.SpaceLg; } }

    private const float HeaderTitleH = 60f;
    private const float HeaderBalanceH = 50f;
    private const float HeaderNoteH = 44f;

    /// <summary>
    /// Satır yüksekliği 250: düğme 150 (dokunma hedefi 144'ün üstünde, ayrı
    /// TouchArea gerekmez) ve satırlar arası boşluk içinde kalır; iki
    /// düğmenin dokunma alanı hiçbir zaman kesişmez.
    /// </summary>
    private const float EquipRowH = 250f;
    private static readonly Vector2 BuyButtonSize = new Vector2(240f, 150f);
    private const float TextColumnW = 456f;

    private const float CardWidth = 900f;
    private static readonly Vector2 ConfirmButtonSize = new Vector2(340f, 150f);

    private static string PanelPath { get { return ParentPath + "/" + PanelName; } }
    private static string ContentPath { get { return PanelPath + "/Scroll View/Viewport/Content"; } }
    private static string SectionPath { get { return ContentPath + "/" + SectionName; } }
    private static string ConfirmPath { get { return PanelPath + "/" + ConfirmName; } }
    private static string FramePath { get { return ConfirmPath + "/Frame"; } }

    [MenuItem("NEXUM/Laboratuvar Donanımını Kur")]
    public static void RunFromMenu() { Build(false); }

    public static void Run() { Build(UIBuilder.DryRunRequested); }

    public static void RunDryRun() { Build(true); }

    private static void Build(bool dryRun)
    {
        foreach (string scene in Scenes) BuildScene(scene, dryRun);
    }

    private static void BuildScene(string scene, bool dryRun)
    {
        UIBuilder b = UIBuilder.Begin("LabEquipment", scene, dryRun);
        NexumTheme theme = UITokens.Theme;

        GameObject panel = b.FindObject(PanelPath);
        if (panel == null)
        {
            b.Error($"{PanelPath} yok (once NEXUM -> Laboratuvarimi Kur)");
            b.End();
            return;
        }

        // Panel açıkken ARF / LayoutGroup kurucunun rect'lerini ezer (MyLabBuilder ile aynı
        // gerekçe); kurulum boyunca kapalı tutulur.
        if (!dryRun && panel.activeSelf) panel.SetActive(false);

        LabEquipmentSection section = KurBolum(b, theme, dryRun);
        LabEquipmentSection controller = KurOnay(b, theme, section, dryRun);

        MyLabPanel lab = panel.GetComponent<MyLabPanel>();
        if (!dryRun && lab != null && controller != null)
        {
            b.Apply(panel, lab, p => p.equipment = controller);
        }

        b.End();
    }

    // ------------------------------------------------------------- bölüm

    private static LabEquipmentSection KurBolum(UIBuilder b, NexumTheme theme, bool dryRun)
    {
        GameObject section = b.Ensure(ContentPath, SectionName);
        if (section == null) return null;

        float imlec = 0f;
        float w = RowWidth;

        GameObject title = b.Ensure(SectionPath, "EquipTitle");
        Satir(b, title, w, HeaderTitleH, ref imlec);
        b.EnsureComponent<TextMeshProUGUI>(title, tmp => ApplyText(tmp, theme,
            theme.typography.subtitle, theme.palette.primaryBright, TextAlignmentOptions.Left));
        EnsureLocalized(b, title, CodeStrings.EquipTitle);

        GameObject balance = b.Ensure(SectionPath, "EquipBalance");
        Satir(b, balance, w, HeaderBalanceH, ref imlec);
        b.EnsureComponent<TextMeshProUGUI>(balance, tmp => ApplyText(tmp, theme,
            theme.typography.body, theme.palette.textPrimary, TextAlignmentOptions.Left));

        GameObject note = b.Ensure(SectionPath, "EquipExamNote");
        Satir(b, note, w, HeaderNoteH, ref imlec);
        b.EnsureComponent<TextMeshProUGUI>(note, tmp => ApplyText(tmp, theme,
            theme.typography.label, theme.palette.warning, TextAlignmentOptions.Left));
        EnsureLocalized(b, note, CodeStrings.EquipExamNote);
        if (!dryRun && note != null && note.activeSelf) note.SetActive(false);

        imlec += theme.spacing.sm;

        List<LabEquipmentSection.Row> rows = new List<LabEquipmentSection.Row>();
        for (int id = 0; id < UpgradeTable.Count; id++)
        {
            rows.Add(KurSatir(b, theme, id, w, ref imlec));
            imlec += theme.spacing.md;
        }

        // Donmuş Numune (3.4): yükseltme değil tüketim malzemesi; aynı ekranda,
        // yükseltmelerin ARDINDAN, aynı satır ve onay kartıyla.
        rows.Add(KurSatir(b, theme, LabEquipmentSection.FreezeRowId, w, ref imlec));
        imlec += theme.spacing.md;

        float toplam = imlec;
        b.SetFixed(section, UstOrta, new Vector2(w, toplam));
        b.EnsureComponent<LayoutElement>(section, el =>
        {
            el.minHeight = toplam;
            el.preferredHeight = toplam;
            el.preferredWidth = w;
        });

        if (!dryRun && section.transform.GetSiblingIndex() != 0)
        {
            section.transform.SetSiblingIndex(0);   // raf listesinin ÜSTÜNDE
        }

        LabEquipmentSection controller = b.EnsureComponent<LabEquipmentSection>(section, c =>
        {
            c.theme = theme;
            c.balanceText = Tmp(balance);
            c.examNoteText = Tmp(note);
            c.rows = rows.ToArray();
        });

        if (!dryRun && controller != null)
        {
            foreach (LabEquipmentSection.Row r in rows)
            {
                if (r.buyButton == null) continue;
                BaglaInt(r.buyButton, controller, controller.RequestPurchase, r.id);
            }
        }

        return controller;
    }

    private static LabEquipmentSection.Row KurSatir(UIBuilder b, NexumTheme theme, int id,
                                                    float w, ref float imlec)
    {
        string ad = "EquipRow_" + RowSuffix(id);
        string rowPath = SectionPath + "/" + ad;

        GameObject row = b.Ensure(SectionPath, ad);
        if (row == null) return new LabEquipmentSection.Row { id = id };

        b.SetFixed(row, UstOrta, new Vector2(w, EquipRowH), new Vector2(0f, -(imlec + EquipRowH * 0.5f)));
        b.EnsureComponent<Image>(row, image =>
        {
            image.sprite = null;
            image.color = theme.palette.panelBackground;
            image.raycastTarget = false;
        });
        imlec += EquipRowH;

        float solX = -w * 0.5f + UITokens.PanelPadding + TextColumnW * 0.5f;

        GameObject name = b.Ensure(rowPath, "NameText");
        b.SetFixed(name, UITokens.Center, new Vector2(TextColumnW, 50f), new Vector2(solX, 78f));
        b.EnsureComponent<TextMeshProUGUI>(name, tmp => ApplyText(tmp, theme,
            theme.typography.body, theme.palette.textPrimary, TextAlignmentOptions.Left));

        GameObject effect = b.Ensure(rowPath, "EffectText");
        // 130 birim: iki satırlık etki cümlesinde ok sprite'ı satırı yükseltiyor,
        // 97 birim istiyor; 110'da %88 doluyordu (ölçüldü).
        b.SetFixed(effect, UITokens.Center, new Vector2(TextColumnW, 130f), new Vector2(solX, -30f));
        b.EnsureComponent<TextMeshProUGUI>(effect, tmp => ApplyText(tmp, theme,
            theme.typography.label, theme.palette.textSecondary, TextAlignmentOptions.TopLeft,
            true));

        float butonX = w * 0.5f - UITokens.PanelPadding - BuyButtonSize.x * 0.5f;

        GameObject buy = b.Ensure(rowPath, "BuyButton");
        b.SetFixed(buy, UITokens.Center, BuyButtonSize, new Vector2(butonX, 0f));
        b.EnsureComponent<Image>(buy, image =>
        {
            image.sprite = LoadSprite(ButtonPrimaryPath);
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.color = Color.white;
            image.raycastTarget = true;
        });
        Button buyButton = b.EnsureComponent<Button>(buy, button => button.transition = Selectable.Transition.ColorTint);

        GameObject price = b.Ensure(rowPath + "/BuyButton", "PriceText");
        b.SetFixed(price, UITokens.Center, new Vector2(BuyButtonSize.x - 48f, 60f), Vector2.zero);
        b.EnsureComponent<TextMeshProUGUI>(price, tmp => ApplyText(tmp, theme,
            theme.typography.label, theme.palette.textPrimary, TextAlignmentOptions.Center));

        GameObject done = b.Ensure(rowPath, "DoneText");
        b.SetFixed(done, UITokens.Center, new Vector2(BuyButtonSize.x - 24f, 60f), new Vector2(butonX, 0f));
        b.EnsureComponent<TextMeshProUGUI>(done, tmp => ApplyText(tmp, theme,
            theme.typography.body, theme.palette.primaryBright, TextAlignmentOptions.Center));

        return new LabEquipmentSection.Row
        {
            id = id,
            root = row,
            nameText = Tmp(name),
            effectText = Tmp(effect),
            priceText = Tmp(price),
            doneText = Tmp(done),
            buyButton = buyButton,
        };
    }

    private static string RowSuffix(int id)
    {
        switch (id)
        {
            case UpgradeTable.CatalystId: return "Catalyst";
            case UpgradeTable.AssistantId: return "Assistant";
            case UpgradeTable.ReagentId: return "Reagent";
            case UpgradeTable.SignatureId: return "Signature";
            case LabEquipmentSection.FreezeRowId: return "Freeze";
            default: return "Id" + id;
        }
    }

    // ------------------------------------------------------- onay kartı

    /// <summary>
    /// Onay kartı. Yükseklik elle yazılmaz: içerik yukarıdan aşağı bir
    /// imleçle diziliyor, çerçeve imleçten hesaplanıyor
    /// (<c>LevelMapBuilder.KurKart</c> ile aynı yöntem).
    /// </summary>
    private static LabEquipmentSection KurOnay(UIBuilder b, NexumTheme theme,
                                               LabEquipmentSection section, bool dryRun)
    {
        GameObject card = b.Ensure(PanelPath, ConfirmName);
        if (card == null) return section;

        b.SetStretch(card, UITokens.Zero, UITokens.One);
        b.EnsureComponent<Image>(card, image =>
        {
            // Perde: sabit alfalı düz katman (kutlama paneliyle aynı kural).
            // Raycast AÇIK: kart açıkken arkadaki satırlara dokunulmamalı.
            image.sprite = null;
            image.color = new Color(theme.palette.scrim.r, theme.palette.scrim.g,
                                    theme.palette.scrim.b, 0.78f);
            image.raycastTarget = true;
        });

        Sprite cerceve = LoadSprite(CardFramePath);
        float pay = UITokens.PanelFrameInset(cerceve) + UITokens.PanelPadding;
        float ic = CardWidth - 2f * pay;

        GameObject frame = b.Ensure(ConfirmPath, "Frame");
        if (frame == null) return section;

        float imlec = pay;

        GameObject title = KartSatiri(b, theme, "ConfirmTitle", ic, 70f, ref imlec,
                                      theme.typography.title, theme.palette.textPrimary);
        EnsureLocalized(b, title, CodeStrings.EquipConfirmTitle);
        imlec += theme.spacing.sm;

        GameObject name = KartSatiri(b, theme, "ConfirmName", ic, 56f, ref imlec,
                                     theme.typography.subtitle, theme.palette.primaryBright);
        GameObject effect = KartSatiri(b, theme, "ConfirmEffect", ic, 110f, ref imlec,
                                       theme.typography.label, theme.palette.textSecondary, true);
        imlec += theme.spacing.sm;

        GameObject cost = KartSatiri(b, theme, "ConfirmCost", ic, 50f, ref imlec,
                                     theme.typography.body, theme.palette.textPrimary);
        // 96 birim: "a → b" denklemindeki ok bir TMP sprite'ı ve satırı
        // yükseltiyor; 50 birimde 36 punto %143 doluyordu (ölçüldü).
        GameObject balance = KartSatiri(b, theme, "ConfirmBalance", ic, 96f, ref imlec,
                                        theme.typography.body, theme.palette.textPrimary);
        imlec += theme.spacing.sm;

        GameObject note = KartSatiri(b, theme, "ConfirmNote", ic, 44f, ref imlec,
                                     theme.typography.label, theme.palette.textSecondary);
        EnsureLocalized(b, note, CodeStrings.EquipConfirmNote);
        imlec += theme.spacing.md;

        // --- butonlar: yan yana, aralıklı (dokunma alanları kesişmesin)
        float toplam = ConfirmButtonSize.x * 2f + theme.spacing.md;
        float butonY = -(imlec + ConfirmButtonSize.y * 0.5f);

        GameObject yes = b.Ensure(FramePath, "ConfirmYes");
        b.SetFixed(yes, UstOrta, ConfirmButtonSize,
                   new Vector2(-toplam * 0.5f + ConfirmButtonSize.x * 0.5f, butonY));
        b.EnsureComponent<Image>(yes, image =>
        {
            image.sprite = LoadSprite(ButtonPrimaryPath);
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.color = Color.white;
            image.raycastTarget = true;
        });
        Button yesButton = b.EnsureComponent<Button>(yes,
            button => button.transition = Selectable.Transition.ColorTint);
        GameObject yesLabel = Metin(b, theme, yes, "Label",
                                    new Vector2(ConfirmButtonSize.x - 48f, 70f),
                                    theme.typography.label, theme.palette.textPrimary);
        EnsureLocalized(b, yesLabel, CodeStrings.EquipConfirmYes);

        GameObject no = b.Ensure(FramePath, "ConfirmNo");
        b.SetFixed(no, UstOrta, ConfirmButtonSize,
                   new Vector2(toplam * 0.5f - ConfirmButtonSize.x * 0.5f, butonY));
        b.EnsureComponent<Image>(no, image =>
        {
            image.sprite = LoadSprite(ButtonGhostPath);
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.color = Color.white;
            image.raycastTarget = true;
        });
        Button noButton = b.EnsureComponent<Button>(no,
            button => button.transition = Selectable.Transition.ColorTint);
        GameObject noLabel = Metin(b, theme, no, "Label",
                                   new Vector2(ConfirmButtonSize.x - 48f, 70f),
                                   theme.typography.label, theme.palette.textPrimary);
        EnsureLocalized(b, noLabel, CodeStrings.EquipConfirmNo);

        imlec += ConfirmButtonSize.y + pay;

        b.SetFixed(frame, UITokens.Center, new Vector2(CardWidth, imlec), Vector2.zero);
        b.EnsureComponent<Image>(frame, image =>
        {
            image.sprite = cerceve;
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.color = Color.white;
            image.raycastTarget = true;
        });

        if (section != null)
        {
            b.Apply(section.gameObject, section, c =>
            {
                c.confirmRoot = card;
                c.confirmNameText = Tmp(name);
                c.confirmEffectText = Tmp(effect);
                c.confirmCostText = Tmp(cost);
                c.confirmBalanceText = Tmp(balance);
            });

            if (!dryRun)
            {
                Bagla(yesButton, section, section.ConfirmPurchase);
                Bagla(noButton, section, section.CloseConfirm);
            }
        }

        // Kart KAPALI kurulur; satın alma düğmesi açar.
        if (!dryRun && card.activeSelf) card.SetActive(false);

        // Kart panelin EN ÜSTÜNDE çizilir (perde her şeyi örtsün).
        if (!dryRun && card.transform.GetSiblingIndex() != card.transform.parent.childCount - 1)
        {
            card.transform.SetAsLastSibling();
        }

        return section;
    }

    // ------------------------------------------------------------ yardımcı

    /// <summary>Bölüm içinde üstten dizilen tam genişlikli satır.</summary>
    private static void Satir(UIBuilder b, GameObject go, float genislik, float yukseklik, ref float imlec)
    {
        if (go != null)
        {
            b.SetFixed(go, UstOrta, new Vector2(genislik, yukseklik),
                       new Vector2(0f, -(imlec + yukseklik * 0.5f)));
        }
        imlec += yukseklik;
    }

    private static GameObject KartSatiri(UIBuilder b, NexumTheme theme, string ad, float genislik,
                                         float yukseklik, ref float imlec,
                                         NexumTheme.TypeStyle style, Color color, bool wrap = false)
    {
        GameObject go = b.Ensure(FramePath, ad);
        if (go != null)
        {
            b.SetFixed(go, UstOrta, new Vector2(genislik, yukseklik),
                       new Vector2(0f, -(imlec + yukseklik * 0.5f)));
            b.EnsureComponent<TextMeshProUGUI>(go, tmp => ApplyText(tmp, theme, style, color,
                                                                    TextAlignmentOptions.Center, wrap));
        }
        imlec += yukseklik;
        return go;
    }

    private static GameObject Metin(UIBuilder b, NexumTheme theme, GameObject parent, string ad,
                                    Vector2 size, NexumTheme.TypeStyle style, Color color)
    {
        if (parent == null) return null;

        GameObject go = b.Ensure(Yol(parent), ad);
        if (go == null) return null;

        b.SetFixed(go, UITokens.Center, size, Vector2.zero);
        b.EnsureComponent<TextMeshProUGUI>(go, tmp => ApplyText(tmp, theme, style, color,
                                                                TextAlignmentOptions.Center));
        return go;
    }

    private static string Yol(GameObject go)
    {
        string yol = go.name;
        Transform t = go.transform;
        while (t.parent != null)
        {
            t = t.parent;
            yol = t.name + "/" + yol;
        }
        return yol;
    }

    private static TextMeshProUGUI Tmp(GameObject go)
    {
        return go != null ? go.GetComponent<TextMeshProUGUI>() : null;
    }

    private static void ApplyText(TextMeshProUGUI tmp, NexumTheme theme,
                                  NexumTheme.TypeStyle style, Color color,
                                  TextAlignmentOptions align, bool wrap = false)
    {
        tmp.font = style.font;
        tmp.fontSize = style.size;
        tmp.enableAutoSizing = false;
        // Kod ile eklenen TMP'de kırma KAPALI geliyor (ölçüldü: 797670947).
        // Çok satırlı etki cümleleri açıkça AÇIK, tek satırlıklar açıkça KAPALI
        // yazılır; varsayılana bırakılan alan, kutunun dışına (butonun
        // altına) taşıyan tek satır olarak çıktı.
        tmp.enableWordWrapping = wrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.alignment = align;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.spriteAsset = Resources.Load<TMP_SpriteAsset>(ReactionText.SpriteAssetResource);
    }

    private static void EnsureLocalized(UIBuilder b, GameObject go, string key)
    {
        if (go == null) return;
        b.EnsureComponent<LocalizedText>(go, loc => loc.key = key);
    }

    private static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void Bagla(Button button, Object target, UnityEngine.Events.UnityAction action)
    {
        if (button == null) return;

        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            if (button.onClick.GetPersistentTarget(i) == target &&
                button.onClick.GetPersistentMethodName(i) == action.Method.Name) return;
        }
        UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorUtility.SetDirty(button);
    }

    private static void BaglaInt(Button button, Object target,
                                 UnityEngine.Events.UnityAction<int> action, int arg)
    {
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            if (button.onClick.GetPersistentTarget(i) != target) continue;
            if (button.onClick.GetPersistentMethodName(i) != action.Method.Name) continue;
            return;
        }
        UnityEventTools.AddIntPersistentListener(button.onClick, action, arg);
        EditorUtility.SetDirty(button);
    }
}
