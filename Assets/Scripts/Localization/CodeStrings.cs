using System.Collections.Generic;

/// <summary>
/// Koddan gösterilen kullanıcı metinlerinin anahtarları ve Türkçe kaynak metni.
///
/// Kod <c>Loc.Get(CodeStrings.X)</c> çağırır; buradaki Türkçe metin yalnızca
/// sözlük derlenirken (NexumLocalize) tohum olarak kullanılır. Sözlükte anahtar
/// zaten varsa EZİLMEZ — yani çeviri/düzeltme JSON'da yapılır.
///
/// Biçimlendirme gereken metinlerde <c>{0}</c>, <c>{1}</c> kullanılır ve
/// <c>Loc.Format</c> çağrılır.
/// </summary>
public static class CodeStrings
{
    // --- İpucu asistanı ---------------------------------------------------
    public const string HintExamMode = "hint.exam_mode";
    public const string HintLimitReached = "hint.limit_reached";
    public const string HintNoBudget = "hint.no_budget";
    public const string HintNoMerge = "hint.no_merge";
    public const string HintGeneric = "hint.generic";
    public const string HintFooterFree = "hint.footer_free";
    public const string HintFooter = "hint.footer";

    // --- Sistem bildirimleri ----------------------------------------------
    public const string SystemMatrixReshuffled = "system.matrix_reshuffled";

    // --- Tepkime denklemi -------------------------------------------------
    // Ok karakteri "→" (U+2192) PROJE FONTLARININ HİÇBİRİNDE YOK ve atlaslar
    // statik. Bu yüzden ok bir TMP SPRITE olarak gömülü (NexumSymbolSprites).
    // Sprite yüklenemezse sessizce değil, loglayarak düz metin kalıbına düşülür.
    public const string ReactionInputs = "reaction.inputs";
    public const string ReactionEquation = "reaction.equation";
    public const string ReactionEquationFallback = "reaction.equation_fallback";

    // --- Geçersiz birleştirme geri bildirimi (1.3) -----------------------
    // "Tepkime yok" sembolü de (✕, U+2715) fontlarda yok; ok ile AYNI
    // sayfadan gelen bir TMP sprite'ı. Sprite yoksa düz metne düşülür.
    public const string ReactionNoProduct = "reaction.no_product";
    public const string ReactionNoProductFallback = "reaction.no_product_fallback";
    public const string FeedbackNoReaction = "feedback.no_reaction";

    // --- Tarif defteri ----------------------------------------------------
    public const string RecipeDiscovered = "recipebook.discovered";
    public const string RecipeBookTitle = "recipebook.title";
    public const string RecipeBookCounter = "recipebook.counter";
    public const string RecipeBookLockedSymbol = "recipebook.locked_symbol";
    public const string RecipeBookRingValue = "recipebook.ring_value";
    public const string RecipeBookButtonLabel = "recipebook.button";

    // --- Ana menü butonları (3b: metin görselden TMP etiketine taşındı) ---
    public const string MenuPlay = "menu.play";
    public const string MenuHowToPlay = "menu.how_to_play";
    public const string MenuEncyclopedia = "menu.encyclopedia";
    public const string MenuSettings = "menu.settings";

    // --- Oyun HUD'u ------------------------------------------------------
    public const string HudTipButton = "hud.tip_button";

    // --- Ana menü hub (3b'de ekranlara girecek) ---------------------------
    // TYT/AYT soru modunun adı "KAYNAMA NOKTASI". Menüde "sınav", "deneme"
    // ve "simülasyon" kelimeleri KULLANILMAZ; Ayarlar'daki oyun modu olan
    // "SINAV" adını korur ve ikisi artık çakışmaz.
    public const string MenuBoilingPoint = "menu.boiling_point";
    public const string MenuBoilingPointStatus = "menu.boiling_point_status";
    public const string MenuDailyPuzzle = "menu.daily_puzzle";
    public const string MenuDailyPuzzleUndone = "menu.daily_puzzle_undone";
    public const string MenuEndlessLab = "menu.endless_lab";
    public const string MenuEndlessLabBest = "menu.endless_lab_best";
    public const string MenuWeeklyExperiment = "menu.weekly_experiment";
    public const string MenuWeeklyExperimentThis = "menu.weekly_experiment_this";
    public const string MenuLevelSelect = "menu.level_select";
    public const string MenuComingSoon = "menu.coming_soon";

    // --- Ana menü hub (1.7) ----------------------------------------------
    // Durum satırları GERÇEK KAYITTAN gelir; sahte değer yok.
    public const string HubHero = "hub.hero";
    public const string HubHeroStatus = "hub.hero_status";

    /// <summary>Her bölüm bitti ama yıldızlar eksik (2.5).</summary>
    public const string HubHeroStatusStars = "hub.hero_status_stars";

    /// <summary>Her bölüm üç yıldızlı; kart artık haritayı açar (2.5).</summary>
    public const string HubHeroAllStars = "hub.hero_all_stars";

    /// <summary>Kartın etiketi, haritayı açtığı hâlde (2.5).</summary>
    public const string HubHeroMap = "hub.hero_map";
    public const string HubLevelStatus = "hub.level_status";
    public const string HubRecipeStatus = "hub.recipe_status";
    public const string HubRecipeBook = "hub.recipe_book";
    public const string HubEncyclopedia = "hub.encyclopedia";
    public const string HubMyLab = "hub.my_lab";
    public const string HubLabStatus = "hub.lab_status";
    public const string HubSettings = "hub.settings";
    public const string HubHowToPlay = "hub.how_to_play";
    public const string HubMentor = "hub.mentor";
    public const string HubSound = "hub.sound";

    // --- Ansiklopedi -------------------------------------------------------
    public const string EncyclopediaSynthesis = "encyclopedia.synthesis";
    public const string EncyclopediaBasicElement = "encyclopedia.basic_element";

    // --- Profil -----------------------------------------------------------
    public const string ProfileDefaultName = "profile.default_name";
    public const string ProfileNoEmail = "profile.no_email";
    public const string ProfileInvalidEmail = "profile.invalid_email";

    // --- Profil paneli (Faz 2 / 2.3) -------------------------------------

    /// <summary>Kimlik kartındaki kesin XP: "1736 / 2400 XP".</summary>
    public const string ProfileXpProgress = "profile.xp_progress";

    /// <summary>İlerleme halkasının altındaki oran: "4 / 7".</summary>
    public const string ProfileRatio = "profile.ratio";

    public const string ProfileBadgesTitle = "profile.badges_title";

    /// <summary>Rozet ızgarasının altındaki sayaç: "3 / 4 rozet".</summary>
    public const string ProfileBadgeCount = "profile.badge_count";

    // Kilitli (siluet) rozete dokununca NASIL kazanılacağı yazar. Metin
    // rozet başına: "kilitli" demek bilgi vermez.
    public const string BadgeHowFirstSynthesis = "badge.how.first_synthesis";
    public const string BadgeHowAllReactions = "badge.how.all_reactions";
    public const string BadgeHowFlawlessLevel = "badge.how.flawless_level";
    public const string BadgeHowThreeStars = "badge.how.three_stars";
    public const string BadgeHowStreak7 = "badge.how.streak_7";
    public const string BadgeHowStreak30 = "badge.how.streak_30";
    public const string BadgeHowStreak100 = "badge.how.streak_100";
    public const string BadgeHowDailyPuzzle10 = "badge.how.daily_puzzle_10";

    public const string ProfileMentorTitle = "profile.mentor_title";
    public const string ProfileMentorChange = "profile.mentor_change";

    /// <summary>
    /// Kimlik kartındaki mentor satırı: "Mentor: Marie Curie".
    ///
    /// Satır sahnede SABİT yazılıydı ("Mentor: Marie Curie"), yani hangi
    /// mentor seçilirse seçilsin aynı adı gösteriyordu. Artık kalıp:
    /// adı <see cref="ProfileView"/> kayıttan yazıyor.
    /// </summary>
    public const string ProfileMentorLine = "profile.mentor_line";

    /// <summary>Mentor seçiciyi değiştirmeden kapatma.</summary>
    public const string ProfileMentorKeep = "profile.mentor_keep";

    /// <summary>Seri takvimi başlığı (3.3'te AÇILDI).</summary>
    public const string ProfileStreakTitle = "profile.streak_title";

    /// <summary>Seri takviminin BOŞ durumu (hiç bulmaca çözülmediyse).</summary>
    public const string ProfileStreakEmpty = "profile.streak_empty";

    /// <summary>Hub şerit rozeti: kısa, {0} şu anki seri (3.3). Dar kutu: ana kalıp sığmıyor.</summary>
    public const string HubStreakBadge = "hub.streak_badge";

    /// <summary>Seri özeti: {0} şu anki, {1} en uzun seri (profil, 3.3).</summary>
    public const string ProfileStreakSummary = "profile.streak_summary";

    /// <summary>Laboratuvarım girişi ve panel başlığı (2.4). TEK ANAHTAR:
    /// profildeki bölüm başlığı ile vitrinin başlığı aynı şeyi söylüyor.</summary>
    public const string ProfileLabTitle = "profile.lab_title";

    // --- Laboratuvarım vitrini (2.4) --------------------------------------
    public const string LabOpenButton = "lab.open_button";
    public const string LabCounter = "lab.counter";
    public const string LabRingValue = "lab.ring_value";
    public const string LabShelfLevel = "lab.shelf_level";
    public const string LabUnstableTag = "lab.unstable_tag";

    // --- Laboratuvar donanımı / Araştırma Puanı (2.6) -----------------------
    public const string EquipTitle = "equip.title";
    public const string EquipBalance = "equip.balance";
    public const string EquipExamNote = "equip.exam_note";
    public const string EquipCatalystName = "equip.catalyst.name";
    public const string EquipCatalystEffect = "equip.catalyst.effect";
    public const string EquipAssistantName = "equip.assistant.name";
    public const string EquipAssistantEffect = "equip.assistant.effect";
    public const string EquipReagentName = "equip.reagent.name";
    public const string EquipReagentEffect = "equip.reagent.effect";
    public const string EquipSignatureName = "equip.signature.name";
    public const string EquipSignatureEffect = "equip.signature.effect";
    public const string EquipDone = "equip.done";
    public const string EquipPrice = "equip.price";
    public const string EquipConfirmTitle = "equip.confirm.title";
    public const string EquipConfirmCost = "equip.confirm.cost";
    public const string EquipConfirmBalance = "equip.confirm.balance";
    public const string EquipConfirmNote = "equip.confirm.note";
    public const string EquipConfirmYes = "equip.confirm.yes";
    public const string EquipConfirmNo = "equip.confirm.no";
    public const string EquipSignatureLine = "equip.signature_line";
    public const string EquipFreezeName = "equip.freeze.name";
    public const string EquipFreezeEffect = "equip.freeze.effect";
    public const string EquipFreezeStock = "equip.freeze.stock";
    public const string EquipFreezeFull = "equip.freeze.full";
    public const string HubResearchPoints = "hub.research_points";

    /// <summary>
    /// Kararsız ara ürünün ansiklopedi kartına eklenen TEK CÜMLE.
    /// Kartın kendi açıklamasının ALTINA eklenir; ayrı bir metin kutusu
    /// açılmadı, yoksa aynı not iki sahnede iki ayrı objeye bağlanırdı.
    /// </summary>
    public const string LabUnstableNote = "lab.unstable_note";

    // --- Kayıt ------------------------------------------------------------
    public const string RegNoMentorChosen = "registration.no_mentor_chosen";
    public const string RegNameRequired = "registration.name_required";
    public const string RegMentorRequired = "registration.mentor_required";
    public const string RegInvalidEmail = "registration.invalid_email";
    public const string RegEmailOptional = "registration.email_optional";
    public const string RegAnonymous = "registration.anonymous";

    // --- Geri alma --------------------------------------------------------
    public const string UndoExplain = "undo.explain";

    // --- Bölüm sonu sonuç kartı (1.6b) ------------------------------------
    public const string ResultLevelLine = "result.level";
    public const string ResultLevelOnly = "result.level_only";
    public const string ResultScoreLabel = "result.score_label";
    public const string ResultMovesLabel = "result.moves_label";
    public const string ResultGoalsLabel = "result.goals_label";
    public const string ResultGoalAmount = "result.goal_amount";
    public const string ResultReactionsLabel = "result.reactions_label";
    public const string ResultNoReactions = "result.no_reactions";
    public const string ResultMoreReactions = "result.more_reactions";
    public const string ResultNext = "result.next";
    public const string ResultRestart = "result.restart";
    public const string ResultShare = "result.share";
    public const string ResultMenu = "result.menu";

    // Paylaşım metni. KİŞİSEL VERİ TAŞIMAZ: oyuncu adı, e-posta, bağlantı yok.
    public const string ShareSubject = "share.subject";
    public const string ShareText = "share.text";

    // Paylaşım başarısız olursa oyuncuya gösterilen satır. Teknik ayrıntı
    // VERMEZ (paket adı, yığın izi); oyuncunun yapabileceği tek şey
    // tekrar denemek.
    public const string ShareFailed = "share.failed";

    // --- Quiz -------------------------------------------------------------
    public const string QuizCorrect = "quiz.correct";
    public const string QuizWrong = "quiz.wrong";

    // Doğru cevap panelinin açıklamalı hâli (1.5). Kalıp sözlükte: başlık,
    // açıklama ve "dokun" ipucu farklı puntolarda dizilir, böylece çeviri
    // sırasında dizilim de ayarlanabilir. Açıklama METNİ soru başına ayrı
    // anahtardadır (QuizStrings, "quiz.soru_7.explain").
    public const string QuizCorrectExplained = "quiz.correct_explained";
    public const string QuizContinueHint = "quiz.continue_hint";

    // --- Katalizör --------------------------------------------------------
    public const string CatalystReadyLabel = "catalyst.ready_label";
    public const string CatalystChargeLabel = "catalyst.charge_label";
    public const string CatalystReadyMessage = "catalyst.ready_message";

    // --- Kombo ------------------------------------------------------------
    public const string Combo1 = "combo.single";
    public const string Combo2 = "combo.double";
    public const string Combo3 = "combo.chain";

    // --- Android geri tuşu ------------------------------------------------
    public const string BackPressAgain = "back.press_again";

    // --- Rütbe (Faz 2 / 2.1) ---------------------------------------------
    // Yedi rütbenin adı. Sıra ve eşikler ProgressionTable'da; metin yalnızca
    // burada. İsim DEĞİŞTİRİLECEKSE tek yer burasıdır.
    public const string Rank0 = "rank.apprentice";
    public const string Rank1 = "rank.trainee";
    public const string Rank2 = "rank.technician";
    public const string Rank3 = "rank.researcher";
    public const string Rank4 = "rank.chemist";
    public const string Rank5 = "rank.chief";
    public const string Rank6 = "rank.nobel";

    public const string RankUpTitle = "rank.up_title";
    public const string RankUpHint = "rank.up_hint";

    /// <summary>Kutlamada gösterilen toplam XP.</summary>
    public const string RankXpTotal = "rank.xp_total";

    /// <summary>Sonuç kartındaki deneyim satırı.</summary>
    public const string ResultXpLabel = "result.xp_label";
    public const string ResultXpValue = "result.xp_value";

    // --- Yıldızlar (Faz 2 / 2.2) -----------------------------------------
    // 2.5: "result.moves_with_limit" KALDIRILDI. Hamle çiftinin biçimi
    // artık tek yerde (MoveCount -> moves.used_of_limit); iki kalıp iki
    // dosyada durduğu sürece aynı çift ters sırada okunabiliyordu.

    /// <summary>Sonuç kartında yıldız durumu: tek satır, TEK sonraki adım.</summary>
    public const string ResultStarPerfect = "result.star_perfect";
    public const string ResultStarNeedMoves = "result.star_need_moves";
    public const string ResultStarNeedNoHelp = "result.star_need_nohelp";

    // --- Hamle sayacı (Faz 2 / 2.5) --------------------------------------
    // TEK BİÇİM: "kullandığın / sınır". Kalıbı kuran tek yer MoveCount;
    // sıra ile birim ayrı tutuluyor ki hamle kutusu birimi tekrar yazmasın.
    public const string MovesUsedOfLimit = "moves.used_of_limit";
    public const string MovesUnit = "moves.unit";

    // --- Bölüm haritası (Faz 2 / 2.5) ------------------------------------
    // Fasıl adları 9 Aralık 2026'da karara bağlandı; eşleme LevelChapters'ta.
    public const string MapChapter1 = "map.chapter_1";
    public const string MapChapter2 = "map.chapter_2";
    public const string MapChapter3 = "map.chapter_3";

    /// <summary>Sıradaki düğümün vurgu şeridi.</summary>
    public const string MapNextBadge = "map.next_badge";

    /// <summary>Kilitli düğüme dokununca çıkan satır (önizleme AÇILMAZ).</summary>
    public const string MapLockedHint = "map.locked_hint";

    /// <summary>Sonsuz Laboratuvar düğümü (Faz 5; bugün gizli).</summary>
    public const string MapEndlessLab = "map.endless_lab";

    /// <summary>
    /// İki hedefi olan bölümün düğümünde formülleri ayıran dizi.
    /// Ayırıcı da sözlükte: noktalı ayrım dile bağlı bir seçim.
    /// </summary>
    public const string MapGoalSeparator = "map.goal_separator";

    // --- Bölüm önizleme kartı (Faz 2 / 2.5) ------------------------------
    public const string PreviewGoalsLabel = "preview.goals_label";
    public const string PreviewReactionsLabel = "preview.reactions_label";
    public const string PreviewStarsLabel = "preview.stars_label";
    public const string PreviewStar2 = "preview.star_2";

    /// <summary>
    /// Hamle sınırı TANIMSIZ olan bölüm (StarRules.MoveLimit -1).
    /// Bugün yedi bölümün yedisinde sınır var; yeni bölüm eklenip
    /// tabloya yazılmazsa kart sahte bir sayı değil bunu gösterir.
    /// </summary>
    public const string PreviewStar2NoLimit = "preview.star_2_no_limit";
    public const string PreviewStar3 = "preview.star_3";
    public const string PreviewBestLabel = "preview.best_label";
    public const string PreviewBestNone = "preview.best_none";
    public const string PreviewStart = "preview.start";
    public const string PreviewRetry = "preview.retry";

    // --- Rozetler (Faz 2 / 2.1) ------------------------------------------
    // Verisi bugün OLMAYAN rozetlerin adı da burada: rozet tablosu tek
    // kaynak olsun, veri geldiğinde yalnızca bayrak açılsın.
    public const string BadgeFirstSynthesis = "badge.first_synthesis";
    public const string BadgeAllReactions = "badge.all_reactions";
    public const string BadgeFlawlessLevel = "badge.flawless_level";
    public const string BadgeStreak7 = "badge.streak_7";
    public const string BadgeStreak30 = "badge.streak_30";
    public const string BadgeStreak100 = "badge.streak_100";
    public const string BadgeEncyclopedia = "badge.encyclopedia";
    public const string BadgeThreeStars = "badge.three_stars";
    public const string BadgeDailyPuzzle10 = "badge.daily_puzzle_10";

    /// <summary>Sözlük tohumu: anahtar → Türkçe metin.</summary>
    // --- Bulmaca oyun ekranları (Faz 3 / 3.2) ----------------------------
    // Tür adları ve ekran metinleri. Bulmaca modu kayda HİÇBİR şey yazmaz;
    // ödüller 3.4'te tasarlanacak.
    public const string PuzzleTypeTarget = "puzzle.type.target";
    public const string PuzzleTypeMissing = "puzzle.type.missing";
    public const string PuzzleTypeFormula = "puzzle.type.formula";
    public const string PuzzleTypeAccident = "puzzle.type.accident";
    public const string PuzzleTypeChain = "puzzle.type.chain";

    /// <summary>"No {0}  {1}" — bulmaca numarası ve tarih.</summary>
    public const string PuzzleNumberDate = "puzzle.number_date";
    public const string PuzzleMovesLabel = "puzzle.moves_label";

    /// <summary>"Eksik tarif: {0}" — {0} tarif defterindeki "? + ? [ok] ?" kalıbı.</summary>
    public const string PuzzleHiddenRecipe = "puzzle.hidden_recipe";

    public const string PuzzleSolvedTitle = "puzzle.solved_title";
    public const string PuzzleOutOfMovesTitle = "puzzle.out_of_moves_title";
    public const string PuzzleStuckTitle = "puzzle.stuck_title";
    public const string PuzzleRetry = "puzzle.retry";
    public const string PuzzleClose = "puzzle.close";
    public const string PuzzleAttemptsLabel = "puzzle.attempts_label";

    // Izgarasız türler (Formül bilmecesi, Kazayı bul)
    public const string PuzzleFormulaPrompt = "puzzle.formula_prompt";
    public const string PuzzleFormulaClue = "puzzle.formula_clue";
    public const string PuzzleAccidentPrompt = "puzzle.accident_prompt";
    public const string PuzzleWrong = "puzzle.wrong";
    public const string PuzzleFormulaAnswer = "puzzle.formula_answer";
    public const string PuzzleAccidentAnswer = "puzzle.accident_answer";
    public const string PuzzleAccidentMissing = "puzzle.accident_missing";

    // Günlük bulmaca: hub kartı, takvim, Katalizör Serisi, Donmuş Numune (3.3)
    public const string DailyStatusSolved = "daily.status_solved";
    public const string DailyStreakDays = "daily.streak_days";
    public const string DailyStreakNone = "daily.streak_none";
    public const string DailyPlay = "daily.play";
    public const string DailyCalendar = "daily.calendar";
    public const string DailyFreezeNotice = "daily.freeze_notice";
    public const string CalendarTitle = "calendar.title";
    public const string CalendarMonthYear = "calendar.month_year";
    public const string CalendarSolvedCount = "calendar.solved_count";
    public const string CalendarLongest = "calendar.longest";
    public const string CalendarFreezeReady = "calendar.freeze_ready";
    public const string CalendarFreezeUsed = "calendar.freeze_used";
    public const string CalendarDayLocked = "calendar.day_locked";
    public const string CalendarMonthDone = "calendar.month_done";
    public const string CalendarFreezeStock = "calendar.freeze_stock";

    // Günlük bulmaca ödülleri (3.4)
    public const string DailyRewardXp = "daily.reward_xp";
    public const string DailyRewardXpRp = "daily.reward_xp_rp";
    public const string DailyRewardBadge = "daily.reward_badge";
    public const string DailyRewardMonth = "daily.reward_month";
    // Günlük hatırlatma ve paylaşım (3.5)
    public const string ReminderTitle = "reminder.title";
    public const string ReminderBodyNeutral = "reminder.body_neutral";
    public const string ReminderBodyStreak = "reminder.body_streak";
    public const string ReminderChannelName = "reminder.channel_name";
    public const string ReminderChannelDesc = "reminder.channel_desc";
    public const string ReminderEntryLabel = "reminder.entry_label";
    public const string ReminderPanelTitle = "reminder.panel_title";
    public const string ReminderToggleLabel = "reminder.toggle_label";
    public const string ReminderTimeLabel = "reminder.time_label";
    public const string ReminderStateOff = "reminder.state_off";
    public const string ReminderDeniedHint = "reminder.denied_hint";
    public const string ReminderNote = "reminder.note";
    public const string ReminderPromptTitle = "reminder.prompt_title";
    public const string ReminderPromptBody = "reminder.prompt_body";
    public const string ReminderPromptAllow = "reminder.prompt_allow";
    public const string ReminderPromptLater = "reminder.prompt_later";
    public const string ShareDailyMoves = "share.daily_moves";
    public const string ShareDailyStreak = "share.daily_streak";
    public const string ShareCopied = "share.copied";
    public const string CalendarWeekdayPrefix = "calendar.weekday.";   // + 1..7 (Pzt..Paz)
    public const string CalendarMonthPrefix = "calendar.month.";       // + 1..12

    public static readonly Dictionary<string, string> All = new Dictionary<string, string>
    {
        [HintExamMode] = "<color=red>SINAV MODU AKTİF!</color>\nSınav modunda laboratuvar asistanından yardım alamazsın. Kendi bilgine güvenmelisin Baş Kimyager!",
        [HintLimitReached] = "Bu laboratuvar seansındaki tüm asistan haklarını (3/3) tükettin Baş Kimyager! Artık kendi kimya bilgine güvenmelisin.",
        [HintNoBudget] = "Laboratuvar bütçemiz yetersiz! Asistanın {0}. ipucunu verebilmesi için <color=red>{1} puana</color> ihtiyacın var.",
        [HintNoMerge] = "Şu an matriste yapılabilecek hiçbir kimyasal sentez göremiyorum! Parçalamayı veya Geri Almayı denemelisin.",
        [HintGeneric] = "Bu iki elementi birleştirmek harika bir fikir olabilir!",
        [HintFooterFree] = "\n\n<size=80%><color=#FFD700>Serbest Mod: ipuçları bedava ve sınırsız</color></size>",
        [HintFooter] = "\n\n<size=80%><color=#FFD700>Kalan İpucu Hakkın: {0} | Sonraki Bedel: {1} Puan</color></size>",

        [SystemMatrixReshuffled] = "MATRİS YENİDEN DÜZENLENDİ",
        [ReactionInputs] = "{0} + {1}",
        [ReactionEquation] = "{0} <sprite=\"NexumSymbols\" name=\"arrow\"> {1}",
        [ReactionEquationFallback] = "{0} -> {1}",
        [ReactionNoProduct] = "<sprite=\"NexumSymbols\" name=\"nope\">",
        [ReactionNoProductFallback] = "X",
        [FeedbackNoReaction] = "Bu ikisi tepkimeye girmiyor.",

        [RecipeDiscovered] = "YENİ TEPKİME KAYDEDİLDİ",
        [RecipeBookTitle] = "TARİF DEFTERİ",
        [RecipeBookCounter] = "{0} / {1} tepkime keşfedildi",
        [RecipeBookLockedSymbol] = "?",
        [RecipeBookRingValue] = "{0}/{1}",

        // 2.4 vitrin. SAYACIN BIRIMI "bileşik": defterin sayacı "tepkime"
        // sayıyor ve ikisi aynı ekranda olmasa da aynı dili konuşuyor;
        // birim yazılmasaydı "8 / 18" iki farklı şeyi anlatırdı.
        [LabOpenButton] = "VİTRİNİ AÇ",
        [LabCounter] = "{0} / {1} bileşik üretildi",
        [LabRingValue] = "{0}/{1}",
        [LabShelfLevel] = "{0}. SEVİYE",
        [LabUnstableTag] = "KARARSIZ ARA ÜRÜN",

        // 2.6 laboratuvar donanımı. "RP" iki dilde de aynı kısaltma
        // (Research Points); satırdaki etki metni MEVCUT -> SONRAKİ değerini
        // ok sprite'ıyla yazar (ReactionText.Equation), yani "5 -> 4".
        [EquipTitle] = "LABORATUVAR DONANIMI",
        [EquipBalance] = "Araştırma Puanı: {0} RP",
        [EquipExamNote] = "Sınav modunda donanım çalışmaz.",
        [EquipCatalystName] = "Katalizör Verimi",
        [EquipCatalystEffect] = "Bedava Joker için sentez sayısı: {0}",
        [EquipAssistantName] = "Asistan Ödeneği",
        [EquipAssistantEffect] = "İpucu taban bedeli: {0}",
        [EquipReagentName] = "Fazladan Reaktif",
        [EquipReagentEffect] = "Bölüm başında ek taş: {0}",
        [EquipSignatureName] = "Defter İmzası",
        [EquipSignatureEffect] = "Tarif defterinin altına adın ve rütben yazılır.",
        [EquipDone] = "TAMAM",
        [EquipPrice] = "{0} RP",
        [EquipConfirmTitle] = "SATIN ALINSIN MI?",
        [EquipConfirmCost] = "Bedel: {0} RP",
        [EquipConfirmBalance] = "Bakiye: {0} RP",
        [EquipConfirmNote] = "Satın alınan donanım iade edilmez.",
        [EquipConfirmYes] = "SATIN AL",
        [EquipConfirmNo] = "VAZGEÇ",
        [EquipSignatureLine] = "{0} - {1}",
        [EquipFreezeName] = "Donmuş Numune",
        [EquipFreezeEffect] = "Atladığın bir günde serini korur. Yedek: {0}",
        [EquipFreezeStock] = "{0} / {1}",
        [EquipFreezeFull] = "DOLU",
        [HubResearchPoints] = "{0} RP",
        [LabUnstableNote] = "Kararsız ara ürün: gerçekte yalnızca çok kısa süre " +
                            "var olabilir, şişede saklanamaz.",
        [RecipeBookButtonLabel] = "TARİF DEFTERİ",

        [MenuPlay] = "OYNA",
        [MenuHowToPlay] = "NASIL OYNANIR",
        [MenuEncyclopedia] = "ANSİKLOPEDİ",
        [MenuSettings] = "AYARLAR",

        [HudTipButton] = "İPUCU",

        [HubHero] = "DENEYİ BAŞLAT",
        [HubHeroStatus] = "Bölüm {0} · kaldığın yerden",
        [HubHeroStatusStars] = "Bölüm {0} · yıldızları tamamla",
        // "★★★" YAZILMIYOR: yıldız karakteri (U+2605) proje fontlarının
        // hiçbirinde yok ve atlaslar statik (ok sembolünde yaşanan sorun;
        // AtlasCoversAllDisplayedTextTests düşerdi). Üç yıldız kartın
        // KENDİ yıldız görsellerinde zaten dolu görünüyor.
        [HubHeroAllStars] = "Tüm bölümler üç yıldızlı",
        [HubHeroMap] = "BÖLÜM HARİTASI",
        [HubLevelStatus] = "{0} / {1} açık",
        [HubRecipeStatus] = "{0} / {1} tepkime",
        [HubRecipeBook] = "TARİF DEFTERİ",
        [HubEncyclopedia] = "ANSİKLOPEDİ",
        [HubMyLab] = "LABORATUVARIM",
        [HubLabStatus] = "{0} / {1} bileşik",
        [HubSettings] = "Ayarlar",
        [HubHowToPlay] = "Nasıl Oynanır",
        [HubMentor] = "Mentor",
        [HubSound] = "Ses",
        [MenuBoilingPoint] = "KAYNAMA NOKTASI",
        [MenuBoilingPointStatus] = "En iyi: {0}/{1} doğru",
        [MenuDailyPuzzle] = "GÜNLÜK BULMACA",
        [MenuDailyPuzzleUndone] = "Bugün çözülmedi",
        [MenuEndlessLab] = "SONSUZ LAB",
        [MenuEndlessLabBest] = "En iyi: {0} birleşme",
        [MenuWeeklyExperiment] = "HAFTANIN DENEYİ",
        [MenuWeeklyExperimentThis] = "Bu hafta: {0}",
        [MenuLevelSelect] = "BÖLÜM SEÇİMİ",
        [MenuComingSoon] = "Yakında",

        [EncyclopediaSynthesis] = "Sentez: {0}",
        [EncyclopediaBasicElement] = "Temel element",

        // 2.3: eski varsayilan "Baş Kimyager" 6. rütbenin ADIYDI; adsız
        // oyuncuda profil şeridinde ad ve rütbe alt alta aynı metni
        // yazıyordu (docs/device-shots/ana-menu_1080x1920.png). "Gözlemci"
        // kayıt ekranındaki "Gözlemci Kaydı (İsimsiz Ağ)" metniyle tutarlı.
        // RankTableTests varsayılan adın hiçbir rütbe adıyla çakışmadığını
        // ölçüyor.
        [ProfileDefaultName] = "Gözlemci",
        [ProfileNoEmail] = "E-posta bağlanmadı",
        [ProfileInvalidEmail] = "<color=red>Kabul edilmeyen E-Posta formatı!</color>",

        // 2.3 — profil paneli
        [ProfileXpProgress] = "{0} / {1} XP",
        [ProfileRatio] = "{0} / {1}",
        [ProfileBadgesTitle] = "ROZETLER",
        [ProfileBadgeCount] = "{0} / {1} rozet",

        [BadgeHowFirstSynthesis] = "İlk birleştirmeni yap",
        [BadgeHowAllReactions] = "21 tepkimenin hepsini keşfet",
        [BadgeHowFlawlessLevel] = "Bir bölümü kaza yapmadan bitir",
        [BadgeHowStreak7] = "Günlük bulmacayı 7 gün üst üste çöz",
        [BadgeHowStreak30] = "Günlük bulmacayı 30 gün üst üste çöz",
        [BadgeHowStreak100] = "Günlük bulmacayı 100 gün üst üste çöz",
        [BadgeHowDailyPuzzle10] = "10 günlük bulmaca çöz",
        [BadgeHowThreeStars] = "Bir bölümde üç yıldızı da al",

        [ProfileMentorLine] = "Mentor: {0}",
        [ProfileMentorTitle] = "MENTOR",
        [ProfileMentorChange] = "Mentoru Değiştir",
        [ProfileMentorKeep] = "Vazgeç",
        [ProfileStreakTitle] = "SON 30 GÜN",
        [ProfileStreakEmpty] = "Seri henüz başlamadı",
        [ProfileStreakSummary] = "Seri: {0} gün, en uzun: {1} gün",
        [HubStreakBadge] = "Seri {0}",
        [ProfileLabTitle] = "LABORATUVARIM",

        [RegNoMentorChosen] = "<color=#ADB5BD>Mentor seçilmedi...</color>",
        [RegNameRequired] = "Kimyager adını yazmalısın",
        [RegMentorRequired] = "Önce bir mentor seç",
        [RegInvalidEmail] = "<color=red>Kabul edilmeyen E-Posta formatı!</color>",
        [RegEmailOptional] = "<color=#ADB5BD>Laboratuvar Kaydı (İsteğe Bağlı) - İlerlemeni farklı cihazlarda taşı</color>",
        [RegAnonymous] = "Gözlemci Kaydı (İsimsiz Ağ)",

        [UndoExplain] = "Kimyada bazı reaksiyonlar geri döndürülebilir. Bu işlem matrisi bir önceki hamleye geri alır.\n\nBedeli: <color={0}>{1} Puan</color>\nKalan Hakkın: <color={2}>{3}</color>",

        [ResultLevelLine] = "BÖLÜM {0} · {1}",
        [ResultLevelOnly] = "BÖLÜM {0}",
        [ResultScoreLabel] = "KAZANILAN PUAN",
        [ResultMovesLabel] = "HAMLE",
        [ResultGoalsLabel] = "ÜRETİLEN",
        [ResultGoalAmount] = "x{0}",
        [ResultReactionsLabel] = "YENİ TEPKİMELER",
        [ResultNoReactions] = "Bu bölümde yeni tepkime keşfetmedin.",
        [ResultMoreReactions] = "+{0} tepkime daha",
        [ResultNext] = "SONRAKİ BÖLÜM",
        [ResultRestart] = "TEKRAR OYNA",
        [ResultShare] = "PAYLAŞ",
        [ResultMenu] = "ANA MENÜ",
        [ShareSubject] = "NEXUM",
        [ShareText] = "NEXUM laboratuvarında bir bölümü tamamladım!",
        [ShareFailed] = "Paylaşım açılamadı. Daha sonra tekrar dene.",

        [QuizCorrect] = "<color=green>TEBRİKLER! DOĞRU CEVAP.</color>\nMatris temizleniyor, laboratuvara geri dönüyorsun!",
        [QuizWrong] = "<color=red>MAALESEF YANLIŞ CEVAP!</color>\nLaboratuvar tamamen kilitlendi.",
        [QuizCorrectExplained] = "{0}\n\n<size=72%>{1}</size>\n\n<size=58%><color=#ADB5BD>{2}</color></size>",
        [QuizContinueHint] = "Devam etmek için ekrana dokun",

        [CatalystReadyLabel] = "<color=#2ECC71>BEDAVA PARÇALAMA ×{0}</color>",
        [CatalystChargeLabel] = "KATALİZÖR ŞARJI {0}/{1}",
        [CatalystReadyMessage] = "<color=#2ECC71>KATALİZÖR HAZIR! Joker'i bir kez bedava kullanabilirsin.</color>",

        [Combo1] = "BAŞARILI SENTEZ!",
        [Combo2] = "ÇİFTE BAĞ!",
        [Combo3] = "ZİNCİRLEME REAKSİYON!",

        [BackPressAgain] = "Çıkmak için tekrar basın",

        // Rütbe adları — ONAYLANDI (25 Kasım 2026; bkz. docs/DESIGN_TOKENS.md 12.2).
        // "Stajyer" bilerek kısa: uzun hâli ("Stajyer Kimyager") profil
        // şeridindeki 300 birimlik kutuyu %99 dolduruyor (sınır %85).
        [Rank0] = "Çırak",
        [Rank1] = "Stajyer",
        [Rank2] = "Laborant",
        [Rank3] = "Araştırmacı",
        [Rank4] = "Kimyager",
        [Rank5] = "Baş Kimyager",
        [Rank6] = "Nobel Adayı",

        [RankUpTitle] = "RÜTBE ATLADIN",
        [RankUpHint] = "Devam etmek için dokun",

        [RankXpTotal] = "{0} XP",

        [ResultXpLabel] = "DENEYİM",
        [ResultXpValue] = "+{0} XP",

        // 2.5: hamle sayacı tek biçim. Sıra "kullandığın / sınır";
        // birim ayrı kalıpta (kutuda "HAMLE" etiketi zaten var).
        [MovesUsedOfLimit] = "{0} / {1}",
        [MovesUnit] = "{0} hamle",

        // 2.5: bölüm haritası
        [MapChapter1] = "I. İlk Sentezler",
        [MapChapter2] = "II. Oksitler ve Gazlar",
        [MapChapter3] = "III. Karbonat Kimyası",
        [MapNextBadge] = "SIRADAKİ",
        // Bölüm numarasına Türkçe ek GETİRİLMİYOR ("1'i" doğru ama "2'i"
        // yanlış; ek sayının son hecesine göre değişiyor ve kalıpta
        // çözülemez). Edilgen çatı her sayıda doğru.
        [MapLockedHint] = "Önce Bölüm {0} tamamlanmalı",
        [MapEndlessLab] = "SONSUZ LABORATUVAR",
        [MapGoalSeparator] = " · ",

        // 2.5: bölüm önizleme kartı
        [PreviewGoalsLabel] = "HEDEF",
        [PreviewReactionsLabel] = "GEREKEN TEPKİMELER",
        [PreviewStarsLabel] = "YILDIZLAR",
        [PreviewStar2] = "{0} içinde bitir",
        [PreviewStar2NoLimit] = "Bu bölümde hamle sınırı yok",
        [PreviewStar3] = "İpucu ve ücretli Joker kullanma",
        [PreviewBestLabel] = "EN İYİ SONUÇ",
        [PreviewBestNone] = "Henüz oynamadın",
        [PreviewStart] = "BAŞLA",
        [PreviewRetry] = "TEKRAR DENE",
        [ResultStarPerfect] = "Üç yıldız! Kusursuz sentez.",
        // 2.5: TERS SIRA DÜZELTİLDİ. Eskiden "Hamle sınırı 33 — sen 37
        // hamlede bitirdin" yazıyordu, yani aynı kartın hamle kutusu
        // (37/33) ile satırı aynı çifti ters sırada okuyordu. Artık {0}
        // MoveCount'tan geliyor ve her yerde kullandığın/sınır.
        [ResultStarNeedMoves] = "{0} — sınırı aşmadan bitir",
        [ResultStarNeedNoHelp] = "Yardımsız bitir: ipucu ve ücretli Joker yok",

        [BadgeFirstSynthesis] = "İlk Sentez",
        [BadgeAllReactions] = "Tüm Tepkimeler",
        [BadgeFlawlessLevel] = "Kazasız Bölüm",
        [BadgeStreak7] = "7 Gün Seri",
        [BadgeStreak30] = "30 Gün Seri",
        [BadgeStreak100] = "100 Gün Seri",
        [BadgeEncyclopedia] = "Ansiklopedi Kurdu",
        [BadgeThreeStars] = "Üç Yıldızlı Bölüm",
        [BadgeDailyPuzzle10] = "Günlük Bulmaca x10",

        [PuzzleTypeTarget] = "Hedefli sentez",
        [PuzzleTypeMissing] = "Eksik tarif",
        [PuzzleTypeFormula] = "Formül bilmecesi",
        [PuzzleTypeAccident] = "Kazayı bul",
        [PuzzleTypeChain] = "Zincir",
        [PuzzleNumberDate] = "No {0}  {1}",
        [PuzzleMovesLabel] = "HAMLE",
        [PuzzleHiddenRecipe] = "Eksik tarif: {0}",
        [PuzzleSolvedTitle] = "ÇÖZÜLDÜ",
        [PuzzleOutOfMovesTitle] = "HAMLE BİTTİ",
        [PuzzleStuckTitle] = "TAHTA KİLİTLENDİ",
        [PuzzleRetry] = "TEKRAR DENE",
        [PuzzleClose] = "KAPAT",
        [PuzzleAttemptsLabel] = "DENEME",
        [PuzzleFormulaPrompt] = "Hangi bileşik?",
        [PuzzleFormulaClue] = "Atom sayıları: {0}",
        [PuzzleAccidentPrompt] = "Deney kaydındaki bir satır kimyasal olarak imkânsız. Hangisi?",
        [PuzzleWrong] = "Olmadı, tekrar dene",
        [PuzzleFormulaAnswer] = "Doğru: {0}",
        [PuzzleAccidentAnswer] = "Doğrusu: {0}",
        [PuzzleAccidentMissing] = "{0} elementi girdilerde yok; yoktan var olmaz.",

        [DailyStatusSolved] = "Bugün çözüldü",
        [DailyStreakDays] = "{0} gün seri",
        [DailyStreakNone] = "Seriye başla",
        [DailyPlay] = "OYNA",
        [DailyCalendar] = "TAKVİM",
        [DailyFreezeNotice] = "Donmuş Numune serini korudu",
        [CalendarTitle] = "BULMACA TAKVİMİ",
        [CalendarMonthYear] = "{0} {1}",
        [CalendarSolvedCount] = "{0} bulmaca çözüldü",
        [CalendarLongest] = "En uzun seri: {0} gün",
        [CalendarFreezeReady] = "Donmuş Numune hazır",
        [CalendarFreezeUsed] = "Donmuş Numune bu ay kullanıldı",
        [CalendarDayLocked] = "Bu gün henüz açılamaz",
        [CalendarMonthDone] = "TAMAMLANDI",
        [CalendarFreezeStock] = "Yedek: {0}",
        [DailyRewardXp] = "+{0} XP",
        [DailyRewardXpRp] = "+{0} XP · +{1} RP",
        [DailyRewardBadge] = "Yeni rozet: {0}",
        [DailyRewardMonth] = "{0} tamamlandı",
        [ReminderTitle] = "NEXUM · Günlük deney",
        [ReminderBodyNeutral] = "Bugünün deneyi seni bekliyor.",
        [ReminderBodyStreak] = "Serin {0} gün — bugünün deneyi seni bekliyor.",
        [ReminderChannelName] = "Günlük hatırlatma",
        [ReminderChannelDesc] = "Günlük bulmacayı hatırlatan, günde en fazla bir bildirim.",
        [ReminderEntryLabel] = "HATIRLATMA",
        [ReminderPanelTitle] = "HATIRLATMA",
        [ReminderToggleLabel] = "Günlük hatırlatma",
        [ReminderTimeLabel] = "Saat",
        [ReminderStateOff] = "Kapalı",
        [ReminderDeniedHint] = "Bildirim izni verilmedi. Sistem ayarlarından açabilirsin.",
        [ReminderNote] = "Günde en fazla bir bildirim. Bildirimler cihazında planlanır.",
        [ReminderPromptTitle] = "Günlük hatırlatma ister misin?",
        [ReminderPromptBody] = "Günde en fazla bir bildirim gelir. Bildirimler cihazında planlanır; hiçbir veri cihazından çıkmaz.",
        [ReminderPromptAllow] = "İZİN VER",
        [ReminderPromptLater] = "ŞİMDİ DEĞİL",
        [ShareDailyMoves] = "hamle",
        [ShareDailyStreak] = "Seri",
        [ShareCopied] = "Kopyalandı",
        [CalendarWeekdayPrefix + "1"] = "Pzt",
        [CalendarWeekdayPrefix + "2"] = "Sal",
        [CalendarWeekdayPrefix + "3"] = "Çar",
        [CalendarWeekdayPrefix + "4"] = "Per",
        [CalendarWeekdayPrefix + "5"] = "Cum",
        [CalendarWeekdayPrefix + "6"] = "Cmt",
        [CalendarWeekdayPrefix + "7"] = "Paz",
        [CalendarMonthPrefix + "1"] = "Ocak",
        [CalendarMonthPrefix + "2"] = "Şubat",
        [CalendarMonthPrefix + "3"] = "Mart",
        [CalendarMonthPrefix + "4"] = "Nisan",
        [CalendarMonthPrefix + "5"] = "Mayıs",
        [CalendarMonthPrefix + "6"] = "Haziran",
        [CalendarMonthPrefix + "7"] = "Temmuz",
        [CalendarMonthPrefix + "8"] = "Ağustos",
        [CalendarMonthPrefix + "9"] = "Eylül",
        [CalendarMonthPrefix + "10"] = "Ekim",
        [CalendarMonthPrefix + "11"] = "Kasım",
        [CalendarMonthPrefix + "12"] = "Aralık",
    };
}
