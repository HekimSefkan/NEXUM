using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// PROFİL PANELİ — İLERLEME MERKEZİ (Faz 2 / 2.3).
///
/// Panel 1.x'te elle kurulmuştu: kimlik kartı + dört istatistik kartı.
/// 2.3 onun üstüne rütbeyi, XP'yi, ilerleme halkalarını, rozet duvarını,
/// mentor bölümünü ve bugün GİZLİ iki girişi (seri takvimi,
/// Laboratuvarım) ekliyor.
///
/// <b>ELLE YAPILMIŞ OLAN KORUNUR.</b> Kurucu yalnızca kendi ürettiği
/// objeleri sahipleniyor; mevcut kart, avatar, ad, e-posta ve kimlik no
/// olduğu yerde duruyor. Tek devralma <c>ProfileUnvanText</c>: sahnede
/// sabit yazılı "Baş Kimyager Adayı" duruyordu ve hiçbir veriye bağlı
/// değildi (docs/DESIGN_TOKENS.md 12.1). Artık gerçek rütbe oraya
/// yazılıyor — yeni bir satır açmak yerine yalan söyleyen satır
/// düzeltildi.
///
/// <b>Devralınan metnin sözlük bağı KALKAR.</b> Rütbe ve mentor adı
/// çalışma zamanında değiştiği için <c>LocalizedText</c> bileşeni
/// kaldırılıyor (<c>UIBuilder.RemoveComponent</c>). Anahtarı boşaltmak
/// yetmezdi: <c>NexumValidation</c> boş anahtarı FAIL sayıyor ve haklı —
/// boş anahtar "bu etiket çevrilmeyi bekliyor" demek. Metni artık
/// <c>ProfileView</c> yazıyor.
///
/// Aynı kartta İKİ satır yalan söylüyordu: unvan sabit "Baş Kimyager
/// Adayı", mentor satırı da sabit "Mentor: Marie Curie" — hangi mentor
/// seçilirse seçilsin. İkisi de gerçek kayda bağlandı.
///
/// Menüden: NEXUM → Profil Panelini Kur
/// Batch:   -executeMethod ProfileBuilder.Run
/// </summary>
public static class ProfileBuilder
{
    private const string Tag = "NEXUM_PROFILE";

    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string PanelPath = "Canvas/SafeAreaRoot/ProfilePanel";
    private const string ContentPath = PanelPath + "/Scroll View/Viewport/Content";
    private const string CardPath = ContentPath + "/HeroCard";

    // --- kit varlıkları ---------------------------------------------------
    private const string BarPath = "Assets/Art/UI/progress_fill_selected.png";
    private const string TrackPath = "Assets/Art/UI/progress_track_normal.png";
    private const string MaterialDir = "Assets/Art/UI";
    private const string SectionFramePath = "Assets/Art/UI/panel_md_normal.png";
    private const string ButtonFramePath = "Assets/Art/UI/btn_secondary_normal.png";
    private const string BadgeFramePath = "Assets/Art/UI/badge_frame_normal.png";
    private const string BadgeGlyphDir = "Assets/Art/Icons/Badges";

    /// <summary>
    /// Halka sprite'ı tarif defterindekinin AYNISI
    /// (<c>RecipeBookBuilder.RingSpritePath</c>): ikinci bir ilerleme dili
    /// açılmadı. Görsel <c>Tools/generate_ring.py</c> üretimi.
    /// </summary>
    private const string RingSpritePath = "Assets/Art/Figures/ring_progress.png";

    // --- bölüm ritmi ------------------------------------------------------
    // Bölümler mevcut StatsSection'ın ölçüsünü ve zeminini tekrarlıyor:
    // 884 genişlik, panel_md 9-dilim, beyaz alfa 0,6, başlık (0.5,1)
    // anchor'ında y = -24.
    //
    // Başlığın alt kenarı -69'da bitiyor (merkez -24, yarım yükseklik 45);
    // her bölümün İÇERİĞİ -90'dan başlıyor, yani başlıkla arası 21 birim.
    private const float SectionW = 884f;
    private const float SectionFrameAlpha = 0.6f;
    private const float HeaderBottom = 90f;

    // --- istatistik halkası ----------------------------------------------
    // Kart 430x600, merkez anchor. Halka + oran ikilisi yatayda ortalanmış:
    // halka 56, boşluk 12, oran mürekkebi ~75 -> toplam 143, yani -71,5 ile
    // +71,5 arası. Halkanın merkezi -44, oran kutusunun sol kenarı -3,5.
    //
    // RENKLER ÖLÇÜLDÜ, seçilmedi: kartın alt yuvası AÇIK MAVİ (#A2D5E8).
    // Orada beyaz yazının kontrastı 1,59 — yani okunmaz. textOnLight 8,07
    // veriyor (PixelProbe.MinContrast = 4,5). Aynı sebeple halkanın dolu
    // parçası primaryBright DEĞİL cardBackground: açık mavi üstünde açık
    // mavi görünmez.
    private static readonly Vector2 RingSize = new Vector2(56f, 56f);
    private const float RingY = -242f;

    // --- rozet ızgarası ---------------------------------------------------
    // Hücre genişliği ve boşluk StatsGrid'den: 2 x 430 + 24 = 884.
    private const int BadgeCols = 2;
    private const float BadgeSpacing = 24f;
    private static readonly Vector2 BadgeCell = new Vector2(430f, 250f);

    /// <summary>
    /// Madalya 150, glif 96 — yani glif çerçevenin %64'ü. 2.1'in kanıt
    /// sayfasında glif çerçevenin ~%15'iydi (docs/STATUS.md 2.3). Glifin
    /// KENDİ içindeki doluluk da ölçülerek %78'e çekildi
    /// (<c>generate_icons_family.badge_glyph</c>), yani mürekkep madalyanın
    /// yarısını kaplıyor.
    /// </summary>
    private static readonly Vector2 BadgeFrameSize = new Vector2(150f, 150f);
    private static readonly Vector2 BadgeGlyphSize = new Vector2(96f, 96f);

    // --- seri takvimi (Faz 3; bugün gizli) --------------------------------
    private const int StreakCols = 10;
    private const float StreakCell = 72f;
    private const float StreakSpacing = 12f;

    // --- kimlik kartı ritmi ----------------------------------------------
    // Kart 1063x1536, çocuklar merkez anchor'lı. Mevcut satırlar:
    //   avatar 385 · ad 176 · rütbe 43 · mentor -25 · e-posta -147 · no -430
    // XP çubuğu e-posta ile kimlik numarası arasındaki 283 birimlik
    // boşluğa giriyor; iki komşuyla arası 55 ve 68 birim.
    private const float AvatarY = 385f;
    private const float XpBarY = -250f;
    private const float XpTextY = -310f;

    /// <summary>
    /// Rütbe çerçevesi avatardan (285) 60 birim büyük: her kenarda 30
    /// birim malzeme görünür. Çerçeve 9-dilim, yani bu ölçü sprite'ın
    /// kenarlığını ezmiyor.
    /// </summary>
    private static readonly Vector2 FrameSize = new Vector2(345f, 345f);

    /// <summary>
    /// Çubuk 56 birim: <c>progress_fill_selected</c>'ın kenarlığı 17+17 ve
    /// 34 birimden alçak her dolgu 9-dilimi ÇÖKERTİYOR
    /// (<c>SlicedCollapseTests</c>). Şeritteki çubukla aynı yükseklik.
    /// </summary>
    private static readonly Vector2 XpBarSize = new Vector2(600f, 56f);

    [MenuItem("NEXUM/Profil Panelini Kur")]
    public static void RunFromMenu() { Build(false); }

    public static void Run() { Build(UIBuilder.DryRunRequested); }

    private static void Build(bool dryRun)
    {
        UIBuilder b = UIBuilder.Begin("Profile", ScenePath, dryRun);
        NexumTheme theme = UITokens.Theme;

        GameObject card = b.FindObject(CardPath);
        if (card == null)
        {
            b.Error("kimlik kartı yok: " + CardPath);
            b.End();
            return;
        }

        // --- rütbe adı: sahnedeki sabit unvan satırı devralınır
        GameObject rank = b.Ensure(CardPath, "ProfileUnvanText", adopt: true);
        if (rank != null)
        {
            b.Apply(rank, rank.GetComponent<TextMeshProUGUI>(), tmp =>
            {
                tmp.font = theme.typography.subtitle.font;
                tmp.fontSize = theme.typography.subtitle.size;
                tmp.enableAutoSizing = false;
                tmp.alignment = TextAlignmentOptions.Center;
                // Kart BEYAZ (#E2F8FD): primaryBright orada 1,42 kontrast
                // verir, yani okunmaz. textOnLight 11,65.
                tmp.color = theme.palette.textOnLight;
                tmp.raycastTarget = false;

                // Sahnedeki sabit metin ("<color=#2ECC71>Baş Kimyager
                // Adayı</color>") temizlenir: renk artık temadan geliyor
                // ve CLAUDE.md sahneye literal hex yazılmasını yasaklıyor.
                // Satırı çalışma zamanında RankDisplay dolduruyor.
                tmp.text = "";
            });

            // Sözlük bağı KALKAR: metni artık RankDisplay yazıyor.
            // Anahtarı boşaltmak yetmez, NexumValidation boş anahtarı FAIL
            // sayıyor (boş anahtar "çevrilmeyi bekliyor" demek).
            b.RemoveComponent<LocalizedText>(rank);
        }

        // --- mentor satırı: AYNI hata, aynı düzeltme
        // Sahnede sabit "Mentor: Marie Curie" yazıyordu — hangi mentor
        // seçilmiş olursa olsun. Satır artık kayıttan doluyor
        // (ProfileView.cardMentorText + profile.mentor_line kalıbı).
        GameObject cardMentor = b.Ensure(CardPath, "ProfileMentorText", adopt: true);
        if (cardMentor != null)
        {
            b.RemoveComponent<LocalizedText>(cardMentor);

            // Yazı tipine ve puntosuna DOKUNULMUYOR (elle yapılmış olan
            // korunur); yalnızca yanlış ad temizlenir.
            b.Apply(cardMentor, cardMentor.GetComponent<TextMeshProUGUI>(), tmp =>
            {
                tmp.text = "";

                // Sahnedeki renk tema dışıydı (#007A92). Kart beyaz
                // olduğu için ikincil satır textMuted: kontrast 6,64.
                tmp.color = theme.palette.textMuted;
            });
        }

        // --- rütbe çerçevesi: avatarın ARKASINDA
        GameObject frame = b.Ensure(CardPath, "RankFrame");
        b.SetFixed(frame, UITokens.Center, FrameSize, new Vector2(0f, AvatarY));
        b.EnsureComponent<Image>(frame, i =>
        {
            i.sprite = MalzemeSprite(ProgressionTable.MaterialBronze);
            i.type = Image.Type.Sliced;
            i.fillCenter = true;
            i.color = Color.white;
            i.raycastTarget = false;
        });
        AvatarinArkasina(b, frame, card, dryRun);

        // --- XP çubuğu: iz + dolgu (şeritteki çubukla aynı teknik)
        GameObject bar = b.Ensure(CardPath, "XpBar");
        b.SetFixed(bar, UITokens.Center, XpBarSize, new Vector2(0f, XpBarY));
        b.EnsureComponent<Image>(bar, i =>
        {
            i.sprite = LoadSprite(TrackPath);
            i.type = Image.Type.Sliced;
            i.fillCenter = true;
            i.color = Color.white;
            i.raycastTarget = false;
        });

        GameObject fill = b.Ensure(CardPath + "/XpBar", "Fill");
        b.SetStretch(fill, UITokens.Zero, UITokens.One);
        b.EnsureComponent<Image>(fill, i =>
        {
            i.sprite = LoadSprite(BarPath);
            i.type = Image.Type.Filled;
            i.fillMethod = Image.FillMethod.Horizontal;
            i.fillOrigin = (int)Image.OriginHorizontal.Left;
            i.fillAmount = 0f;
            i.color = Color.white;
            i.raycastTarget = false;
        });

        // --- kesin XP: şeritte YOK, kartta VAR (kutu geniş)
        GameObject xpText = b.Ensure(CardPath, "XpText");
        b.SetFixed(xpText, UITokens.Center, new Vector2(600f, 44f), new Vector2(0f, XpTextY));
        Yazi(b, theme, xpText, theme.typography.label, theme.palette.textOnLight);

        // --- istatistik halkaları (yalnızca paydası olan iki karta)
        ProfileView.StatRing levelRing = Halka(b, theme, "StatCard_Bilesik");
        ProfileView.StatRing quizRing = Halka(b, theme, "StatCard_Teori");

        // --- rozet duvarı, mentor, gizli girişler
        ProfileView.BadgeSlot[] slots;
        GameObject badgeHint;
        RozetDuvari(b, theme, out slots, out badgeHint);

        GameObject mentorName, mentorPortrait;
        MentorBolumu(b, theme, out mentorName, out mentorPortrait);

        GameObject streak, streakEmpty;
        SeriTakvimi(b, theme, out streak, out streakEmpty);

        GameObject lab = Laboratuvarim(b, theme);

        // --- denetleyici
        GameObject panel = b.FindObject(PanelPath);
        b.EnsureComponent<ProfileView>(panel, v =>
        {
            v.rankText = Tmp(rank);
            v.xpFill = fill != null ? fill.GetComponent<Image>() : null;
            v.xpText = Tmp(xpText);
            v.rankFrame = frame != null ? frame.GetComponent<Image>() : null;

            v.materialBronze = MalzemeSprite(ProgressionTable.MaterialBronze);
            v.materialSilver = MalzemeSprite(ProgressionTable.MaterialSilver);
            v.materialGold = MalzemeSprite(ProgressionTable.MaterialGold);
            v.materialGoldPlus = MalzemeSprite(ProgressionTable.MaterialGoldPlus);

            v.levelRing = levelRing;
            v.quizRing = quizRing;

            v.badgeSlots = slots;
            v.badgeHintText = Tmp(badgeHint);

            v.cardMentorText = Tmp(cardMentor);
            v.mentorNameText = Tmp(mentorName);
            v.mentorPortrait = mentorPortrait != null
                ? mentorPortrait.GetComponent<Image>() : null;
            v.mentorSource = Object.FindObjectOfType<RegistrationManager>(true);

            v.streakSection = streak;
            v.streakEmptyState = streakEmpty;
            v.labSection = lab;
        });

        Debug.Log($"{Tag}: kimlik kartı -> rütbe + XP çubuğu ({XpBarSize.x:F0}x" +
                  $"{XpBarSize.y:F0}) + kesin XP + {FrameSize.x:F0} malzeme çerçevesi");
        Debug.Log($"{Tag}: rozet yuvası {slots.Length} (bugün görünür {GorunurRozet()}), " +
                  $"halka 2 (payda: bölüm sayısı, denenen soru)");

        b.End();
    }

    // --------------------------------------------------------------- halka

    /// <summary>
    /// İstatistik kartının ALT BANDINA ilerleme halkası + oran.
    ///
    /// <b>Bant uydurulmadı, kartın kendi resminden geliyor:</b> kart
    /// görselinin altında boş bir şerit var (görselin %84–%96'sı, 600
    /// birimlik kartta y = −206..−278). Üstündeki açık panelde başlık
    /// (−70) ve sayı (−150) duruyor; halka o ikisinin rect'ine girmiyor.
    ///
    /// Halka 64 birim, yani bandın içinde 8 birim payla duruyor; oran
    /// metni halkanın SAĞINDA, çünkü 64 birimlik halkanın ortasına
    /// "4 / 7" 30 puntoda sığmıyor (genişlik ~55, iç alan ~44).
    ///
    /// Sprite tarif defterindeki halkanın AYNISI
    /// (<see cref="RingSpritePath"/>, Radial360): ikinci bir ilerleme
    /// dili açılmadı.
    /// </summary>
    private static ProfileView.StatRing Halka(UIBuilder b, NexumTheme theme, string kart)
    {
        string kartYolu = ContentPath + "/StatsSection/StatsGrid/" + kart;
        if (b.FindObject(kartYolu) == null)
        {
            b.Error("istatistik kartı yok: " + kartYolu);
            return null;
        }

        // İZ halkası: dolgunun ARKASINDA, aynı sprite. İzsiz bir radyal
        // dolgu "yarım çember" gibi görünür, ilerleme gibi değil.
        GameObject iz = b.Ensure(kartYolu, "ProgressRingTrack");
        b.SetFixed(iz, UITokens.Center, RingSize, new Vector2(-44f, RingY));
        b.EnsureComponent<Image>(iz, i =>
        {
            i.sprite = LoadSprite(RingSpritePath);
            i.color = Color.white;
            i.type = Image.Type.Simple;
            i.preserveAspect = true;
            i.raycastTarget = false;
        });

        GameObject ring = b.Ensure(kartYolu, "ProgressRing");
        b.SetFixed(ring, UITokens.Center, RingSize, new Vector2(-44f, RingY));
        Image fill = b.EnsureComponent<Image>(ring, i =>
        {
            i.sprite = LoadSprite(RingSpritePath);
            i.color = theme.palette.cardBackground;
            i.type = Image.Type.Filled;
            i.fillMethod = Image.FillMethod.Radial360;
            i.fillOrigin = (int)Image.Origin360.Top;
            i.fillClockwise = true;
            i.preserveAspect = true;
            i.raycastTarget = false;
        });

        GameObject deger = b.Ensure(kartYolu, "RingValueText");
        b.SetFixed(deger, UITokens.Center, new Vector2(160f, 44f), new Vector2(76f, RingY));
        Yazi(b, theme, deger, theme.typography.label, theme.palette.textOnLight,
             TextAlignmentOptions.Left);

        return new ProfileView.StatRing { fill = fill, valueText = Tmp(deger) };
    }

    // ------------------------------------------------------------ bölümler

    /// <summary>
    /// Akıştaki yeni bir bölüm: çerçeve + başlık. Ölçü AÇIK
    /// <c>LayoutElement</c> ile verilir — <c>Content</c>'in dikey düzeni
    /// çocuğun boyunu sürmüyor (childControlHeight kapalı) ve sliced bir
    /// Image'in preferred değeri kenarlık toplamıdır (CLAUDE.md).
    /// </summary>
    private static GameObject Bolum(UIBuilder b, NexumTheme theme, string ad, float yukseklik,
                                    string baslikKey)
    {
        GameObject bolum = b.Ensure(ContentPath, ad);
        if (bolum == null) return null;

        b.SetFixed(bolum, new Vector2(0f, 1f), new Vector2(SectionW, yukseklik));
        b.EnsureComponent<LayoutElement>(bolum, le =>
        {
            le.minHeight = yukseklik;
            le.preferredHeight = yukseklik;
            le.minWidth = SectionW;
            le.preferredWidth = SectionW;
        });

        // Zemin, mevcut StatsSection ile aynı: panel_md, beyaz alfa 0,6.
        GameObject cerceve = b.Ensure(ContentPath + "/" + ad, "SectionFrame");
        b.SetStretch(cerceve, UITokens.Zero, UITokens.One);
        b.EnsureComponent<Image>(cerceve, i =>
        {
            i.sprite = LoadSprite(SectionFramePath);
            i.type = Image.Type.Sliced;
            i.fillCenter = true;
            i.color = new Color(1f, 1f, 1f, SectionFrameAlpha);
            i.raycastTarget = false;
        });

        GameObject baslik = b.Ensure(ContentPath + "/" + ad, "HeaderText");
        b.SetFixed(baslik, new Vector2(0.5f, 1f), new Vector2(SectionW - 24f, 90f),
                   new Vector2(0f, -24f));
        Yazi(b, theme, baslik, theme.typography.subtitle, theme.palette.primaryBright,
             TextAlignmentOptions.Center);
        Yerellestir(b, baslik, baslikKey);

        return bolum;
    }

    /// <summary>
    /// ROZET DUVARI. Yuvalar <c>Badges.All</c> ile aynı sırada ve aynı
    /// sayıda kurulur; bugün kazanılamayan rozetin yuvası KAPALI
    /// kaydedilir (hub kuralı: uygulanmamış giriş tamamen gizli).
    ///
    /// <b>Bölümün boyu görünür rozete göre hesaplanır</b>, dokuz yuvaya
    /// göre değil: gizli yuva ızgaradan düşüyor ve sabit boy verilseydi
    /// altta beş satırlık boşluk kalırdı. Faz 3 bir rozeti açtığında
    /// kurucu yeniden koşar ve boy kendiliğinden büyür.
    /// </summary>
    private static void RozetDuvari(UIBuilder b, NexumTheme theme,
                                    out ProfileView.BadgeSlot[] slots, out GameObject hint)
    {
        int gorunur = GorunurRozet();
        int satir = Mathf.Max(1, Mathf.CeilToInt(gorunur / (float)BadgeCols));
        float izgaraH = satir * BadgeCell.y + (satir - 1) * BadgeSpacing;

        // Boy ÖLÇÜLÜ: başlık altı (90) + ızgara + 16 boşluk + ipucu satırı
        // (56) + 8 alt pay = ızgara + 170.
        float yukseklik = HeaderBottom + izgaraH + 16f + 56f + 8f;

        GameObject bolum = Bolum(b, theme, "BadgesSection", yukseklik,
                                 CodeStrings.ProfileBadgesTitle);
        slots = new ProfileView.BadgeSlot[Badges.All.Length];
        hint = null;
        if (bolum == null) return;

        string bolumYolu = ContentPath + "/BadgesSection";

        GameObject izgara = b.Ensure(bolumYolu, "BadgeGrid");
        b.SetFixed(izgara, new Vector2(0.5f, 1f), new Vector2(SectionW, izgaraH),
                   new Vector2(0f, -(HeaderBottom + izgaraH * 0.5f)));
        b.EnsureComponent<GridLayoutGroup>(izgara, g =>
        {
            g.cellSize = BadgeCell;
            g.spacing = new Vector2(BadgeSpacing, BadgeSpacing);
            g.padding = new RectOffset(0, 0, 0, 0);
            g.startCorner = GridLayoutGroup.Corner.UpperLeft;
            g.startAxis = GridLayoutGroup.Axis.Horizontal;
            g.childAlignment = TextAnchor.UpperCenter;
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = BadgeCols;
        });

        for (int i = 0; i < Badges.All.Length; i++)
        {
            slots[i] = RozetYuvasi(b, theme, izgara, Badges.All[i], i);
        }

        hint = b.Ensure(bolumYolu, "BadgeHintText");
        b.SetFixed(hint, new Vector2(0.5f, 0f), new Vector2(SectionW - 48f, 56f),
                   new Vector2(0f, 36f));   // alt kenardan 8 pay
        Yazi(b, theme, hint, theme.typography.label, theme.palette.textSecondary,
             TextAlignmentOptions.Center);
    }

    private static ProfileView.BadgeSlot RozetYuvasi(UIBuilder b, NexumTheme theme,
                                                     GameObject izgara, Badges.Badge badge,
                                                     int index)
    {
        string izgaraYolu = ContentPath + "/BadgesSection/BadgeGrid";
        string ad = "Badge" + index;

        GameObject yuva = b.Ensure(izgaraYolu, ad);
        if (yuva == null) return null;

        // Izgara hücreyi kendisi sürüyor; yuvanın kendi rect'i yazılmaz.
        b.EnsureComponent<Image>(yuva, i =>
        {
            i.sprite = null;
            i.color = new Color(1f, 1f, 1f, 0f);
            i.raycastTarget = true;        // dokunma yuvanın tamamında
        });
        Button button = b.EnsureComponent<Button>(yuva, btn =>
        {
            btn.transition = Selectable.Transition.ColorTint;
        });

        // Çerçeve: kademeli rozet kendi malzemesini kullanır, ötekiler
        // madalyayı. Eşleme tabloda DEĞİL burada, çünkü bu bir görsel
        // karar; Badges tablosu hiçbir Unity tipine bağlı değil.
        GameObject cerceve = b.Ensure(izgaraYolu + "/" + ad, "Frame");
        b.SetFixed(cerceve, new Vector2(0.5f, 1f), BadgeFrameSize, new Vector2(0f, -8f));
        Image frame = b.EnsureComponent<Image>(cerceve, i =>
        {
            i.sprite = RozetCercevesi(badge.key);
            i.type = Image.Type.Sliced;
            i.fillCenter = true;
            i.color = Color.white;
            i.raycastTarget = false;
        });

        GameObject glif = b.Ensure(izgaraYolu + "/" + ad + "/Frame", "Glyph");
        b.SetFixed(glif, UITokens.Center, BadgeGlyphSize, Vector2.zero);
        Image glyph = b.EnsureComponent<Image>(glif, i =>
        {
            i.sprite = GlifSprite(badge.glyph, false);
            i.type = Image.Type.Simple;
            i.color = Color.white;
            i.preserveAspect = true;
            i.raycastTarget = false;
        });

        GameObject isim = b.Ensure(izgaraYolu + "/" + ad, "NameText");
        b.SetFixed(isim, new Vector2(0.5f, 0f), new Vector2(BadgeCell.x - 20f, 72f),
                   new Vector2(0f, 44f));
        Yazi(b, theme, isim, theme.typography.label, theme.palette.textPrimary,
             TextAlignmentOptions.Center);
        Yerellestir(b, isim, badge.nameKey);

        // Dokunma hedefi: hücre 400x250, yani 144 sınırının üstünde;
        // ayrı bir TouchArea GEREKMİYOR (NexumTouchTargets ölçüyor).

        // Bugün kazanılamayan rozet sahnede KAPALI kaydedilir: çalışma
        // zamanı da aynısını yapıyor, ama sahnenin kayıtlı hâli ile
        // çalışma zamanı ayrışmasın (1.7'de ölçülen hata).
        if (yuva.activeSelf != badge.available) yuva.SetActive(badge.available);

        return new ProfileView.BadgeSlot
        {
            root = yuva,
            frame = frame,
            glyph = glyph,
            glyphEarned = GlifSprite(badge.glyph, false),
            glyphLocked = GlifSprite(badge.glyph, true),
            button = button,
        };
    }

    /// <summary>
    /// MENTOR BÖLÜMÜ: seçilen mentorun portresi ve adı.
    ///
    /// Ad ve portre KOPYALANMIYOR; <c>ProfileView.mentorSource</c> kayıt
    /// ekranının kendi tablosunu gösteriyor (aynı sahnede duruyor).
    /// </summary>
    private static void MentorBolumu(UIBuilder b, NexumTheme theme,
                                     out GameObject ad, out GameObject portre)
    {
        ad = null;
        portre = null;

        GameObject bolum = Bolum(b, theme, "MentorSection", 360f,
                                 CodeStrings.ProfileMentorTitle);
        if (bolum == null) return;

        string yol = ContentPath + "/MentorSection";

        portre = b.Ensure(yol, "MentorPortrait");
        b.SetFixed(portre, UITokens.Center, new Vector2(200f, 200f), new Vector2(-250f, -40f));
        b.EnsureComponent<Image>(portre, i =>
        {
            i.type = Image.Type.Simple;
            i.color = Color.white;
            i.preserveAspect = true;
            i.raycastTarget = false;
        });

        ad = b.Ensure(yol, "MentorNameText");
        b.SetFixed(ad, UITokens.Center, new Vector2(400f, 56f), new Vector2(120f, 10f));
        Yazi(b, theme, ad, theme.typography.subtitle, theme.palette.textPrimary,
             TextAlignmentOptions.Left);

        // "Mentoru Değiştir": buton KURULU ve 144 dokunma sınırının
        // üstünde. Hedefi 2.3'te bağlanmadı — mentor seçicisi bugün kayıt
        // ekranının AKIŞININ İÇİNDE duruyor (RegistrationPanel'in çocuğu)
        // ve oradan açmak kaydı yeniden başlatırdı. Seçiciyi paylaşılan
        // bir panele çıkarmak kayıt ekranının yeniden tasarımı demek;
        // bu yüzden ayrı bir adım (docs/STATUS.md 2.3).
        GameObject degistir = b.Ensure(yol, "ChangeMentorButton");
        b.SetFixed(degistir, UITokens.Center, new Vector2(400f, 144f), new Vector2(120f, -96f));
        b.EnsureComponent<Image>(degistir, i =>
        {
            i.sprite = LoadSprite(ButtonFramePath);
            i.type = Image.Type.Sliced;
            i.fillCenter = true;
            i.color = Color.white;
            i.raycastTarget = true;
        });
        b.EnsureComponent<Button>(degistir, btn => btn.transition = Selectable.Transition.ColorTint);

        GameObject etiket = b.Ensure(yol + "/ChangeMentorButton", "Label");
        b.SetFixed(etiket, UITokens.Center, new Vector2(360f, 56f), Vector2.zero);
        // Buton koyu (#213B4A): beyaz 11,74 kontrast veriyor.
        Yazi(b, theme, etiket, theme.typography.label, theme.palette.textPrimary,
             TextAlignmentOptions.Center);
        Yerellestir(b, etiket, CodeStrings.ProfileMentorChange);
    }

    /// <summary>
    /// SERİ TAKVİMİ (Faz 3) — kurulu ama GİZLİ.
    ///
    /// Otuz gün, 10 sütun. Bugün hepsi boş: kayıtta gün serisi alanı YOK
    /// ve uydurulmuş bir geçmiş gösterilmez. Boş durum metni takvimin
    /// üstünde duruyor, böylece bayrak açıldığı gün ekran "otuz gri kutu"
    /// değil, ne olduğunu söyleyen bir bölüm oluyor.
    /// </summary>
    private static void SeriTakvimi(UIBuilder b, NexumTheme theme,
                                    out GameObject bolum, out GameObject bosDurum)
    {
        // Boy: başlık altı (90) + boş durum satırı (48) + 20 boşluk +
        // ızgara (240) + 24 alt pay = 422.
        bosDurum = null;
        bolum = Bolum(b, theme, "StreakSection", 422f, CodeStrings.ProfileStreakTitle);
        if (bolum == null) return;

        string yol = ContentPath + "/StreakSection";

        GameObject izgara = b.Ensure(yol, "StreakGrid");
        float izgaraW = StreakCols * StreakCell + (StreakCols - 1) * StreakSpacing;
        float izgaraH = 3f * StreakCell + 2f * StreakSpacing;
        b.SetFixed(izgara, new Vector2(0.5f, 1f), new Vector2(izgaraW, izgaraH),
                   new Vector2(0f, -(158f + izgaraH * 0.5f)));
        b.EnsureComponent<GridLayoutGroup>(izgara, g =>
        {
            g.cellSize = new Vector2(StreakCell, StreakCell);
            g.spacing = new Vector2(StreakSpacing, StreakSpacing);
            g.padding = new RectOffset(0, 0, 0, 0);
            g.childAlignment = TextAnchor.UpperCenter;
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = StreakCols;
        });

        for (int i = 0; i < 30; i++)
        {
            GameObject gun = b.Ensure(yol + "/StreakGrid", "Day" + i);
            b.EnsureComponent<Image>(gun, im =>
            {
                im.sprite = LoadSprite(SectionFramePath);
                im.type = Image.Type.Sliced;
                im.fillCenter = true;
                im.color = new Color(1f, 1f, 1f, 0.25f);
                im.raycastTarget = false;
            });
        }

        bosDurum = b.Ensure(yol, "StreakEmptyText");
        b.SetFixed(bosDurum, new Vector2(0.5f, 1f), new Vector2(SectionW - 48f, 48f),
                   new Vector2(0f, -(HeaderBottom + 24f)));
        Yazi(b, theme, bosDurum, theme.typography.label, theme.palette.textSecondary,
             TextAlignmentOptions.Center);
        Yerellestir(b, bosDurum, CodeStrings.ProfileStreakEmpty);

        if (bolum.activeSelf != HubFeatures.Streak) bolum.SetActive(HubFeatures.Streak);
    }

    /// <summary>LABORATUVARIM girişi (2.4) — kurulu, bugün GİZLİ.</summary>
    private static GameObject Laboratuvarim(UIBuilder b, NexumTheme theme)
    {
        // Boy 260: başlık -69'da bitiyor, buton (144) alttan 20 payla
        // -96..-240 arasına oturuyor. 200 olsaydı buton başlığa girerdi.
        GameObject bolum = Bolum(b, theme, "LabSection", 260f, CodeStrings.ProfileLabTitle);
        if (bolum == null) return null;

        GameObject button = b.Ensure(ContentPath + "/LabSection", "LabButton");
        b.SetFixed(button, new Vector2(0.5f, 0f), new Vector2(400f, 144f),
                   new Vector2(0f, 20f));
        b.EnsureComponent<Image>(button, i =>
        {
            i.sprite = LoadSprite(ButtonFramePath);
            i.type = Image.Type.Sliced;
            i.fillCenter = true;
            i.color = Color.white;
            i.raycastTarget = true;
        });
        b.EnsureComponent<Button>(button, btn => btn.transition = Selectable.Transition.ColorTint);

        if (bolum.activeSelf != HubFeatures.Lab) bolum.SetActive(HubFeatures.Lab);
        return bolum;
    }

    // ------------------------------------------------------------- parçalar

    /// <summary>Bugün kazanılabilir (yani ekranda görünecek) rozet sayısı.</summary>
    private static int GorunurRozet()
    {
        return Badges.AvailableCount;
    }

    /// <summary>
    /// Rozet çerçevesi: 7/30/100 gün kademeleri malzemeyle ayrışır
    /// (bronz / gümüş / altın), ötekiler madalya çerçevesini kullanır.
    /// </summary>
    private static Sprite RozetCercevesi(string badgeKey)
    {
        switch (badgeKey)
        {
            case Badges.Streak7: return MalzemeSprite(ProgressionTable.MaterialBronze);
            case Badges.Streak30: return MalzemeSprite(ProgressionTable.MaterialSilver);
            case Badges.Streak100: return MalzemeSprite(ProgressionTable.MaterialGold);
            default: return LoadSprite(BadgeFramePath);
        }
    }

    private static Sprite GlifSprite(string glif, bool kilitli)
    {
        string durum = kilitli ? "disabled" : "normal";
        return LoadSprite($"{BadgeGlyphDir}/badge_{glif}_{durum}.png");
    }

    /// <summary>
    /// Çerçeveyi avatarın hemen ÖNÜNE değil ARKASINA koyar. Çerçevenin
    /// içi dolu (9-dilim, fillCenter); avatarın önünde kalsaydı portreyi
    /// kapatırdı. Kardeş sırası zaten doğruysa DOKUNULMAZ — yoksa kurucu
    /// her koşuda "güncellendi" raporlar ve idempotans kanıtı okunamaz.
    /// </summary>
    private static void AvatarinArkasina(UIBuilder b, GameObject frame, GameObject card,
                                         bool dryRun)
    {
        if (frame == null || dryRun) return;

        Transform avatar = card.transform.Find("ProfileAvatarImage");
        if (avatar == null) return;

        int hedef = avatar.GetSiblingIndex();
        if (frame.transform.GetSiblingIndex() < hedef) return;

        frame.transform.SetSiblingIndex(hedef);
    }

    private static void Yazi(UIBuilder b, NexumTheme theme, GameObject go,
                             NexumTheme.TypeStyle stil, Color renk)
    {
        Yazi(b, theme, go, stil, renk, TextAlignmentOptions.Center);
    }

    private static void Yazi(UIBuilder b, NexumTheme theme, GameObject go,
                             NexumTheme.TypeStyle stil, Color renk,
                             TextAlignmentOptions hiza)
    {
        b.EnsureComponent<TextMeshProUGUI>(go, tmp =>
        {
            tmp.font = stil.font;
            tmp.fontSize = stil.size;
            tmp.enableAutoSizing = false;
            tmp.alignment = hiza;
            tmp.color = renk;
            tmp.raycastTarget = false;
        });
    }

    /// <summary>
    /// SABİT metin sözlüğe bağlanır. Çalışma zamanında değişen metinler
    /// (rütbe, XP, oran, mentor adı, rozet ipucu) buradan GEÇMEZ: onları
    /// script yazıyor ve <c>NexumLocalize</c> script alanının işaret
    /// ettiği TMP'yi zaten atlıyor.
    /// </summary>
    private static void Yerellestir(UIBuilder b, GameObject go, string key)
    {
        if (go == null) return;
        b.EnsureComponent<LocalizedText>(go, loc => loc.key = key);
    }

    /// <summary>
    /// Malzeme adı -> kit sprite'ı. Ad <c>ProgressionTable</c>'dan gelir;
    /// dosya adı kuralı kitin kendi adlandırması (metal_frame_&lt;ad&gt;).
    /// </summary>
    private static Sprite MalzemeSprite(string malzeme)
    {
        return LoadSprite($"{MaterialDir}/metal_frame_{malzeme}.png");
    }

    private static TextMeshProUGUI Tmp(GameObject go)
    {
        return go != null ? go.GetComponent<TextMeshProUGUI>() : null;
    }

    private static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
