# NEXUM – Arayüz tutarlılığı (Faz 3 / 3.6)

Bu belge 3.6'nın envanterini, standardını ve kapılarını tutar. **Envanter düzeltmeden ÖNCE
çıkarıldı** (bu bölüm o commit'in kendisidir); "sonra" sütunu düzeltmelerle doldurulur.

Envanter `NEXUM → UI Envanteri Yaz` (`NexumUiInventory`, salt okunur) ile üretilir: iki sahnede
bütün panelleri ve geri/kapat düğmelerini **SAHNEDE KAYITLI** değerlerden, 1080×1920 referans
canvas'ında hesaplar. `SÜRÜLÜR` = panel ya da atası `AspectRatioFitter` / `LayoutGroup` /
`ContentSizeFitter` taşıyor, yani çalışma zamanında rect kayıtlı değerden farklı olabilir.

## 1. Kök neden (cihaz bulgusu: "yuvarlak düğmenin yarısı ekranın dışında")

`HowToPlayPanel` ve `ProfilePanel`'in **kökünde** `AspectRatioFitter` (EnvelopeParent, 0.5628) var:
arka plan görseli panelin kendi `Image`'ında duruyor. Envelope, paneli ekranı **kaplayacak şekilde
BÜYÜTÜR** — ekran 9:16'dan uzunsa panel ekrandan GENİŞ olur ve soldan taşar. Geri düğmesi panelin
sol üst köşesine bağlı olduğu için düğme de ekranın dışına çıkar:

| canvas | düğmenin görünen kısmı (önce) |
|---|---|
| 1080×1920 | tam görünür (kayıtlı değerler bu boyutta doğru) |
| 1080×2114 / 1080×2300 | yarısı kesilir (görüntü: `tutarlilik/once/nasil-oynanir-tr_1080x2300.png`) |
| 1440×1920 | HİÇ görünmez (`tutarlilik/once/nasil-oynanir-tr_1440x1920.png`) |

Yeni panellerde (Tarif Defteri, Laboratuvarım, Takvim, Hatırlatma) arka plan `Backdrop` ÇOCUĞUNDA ve
panel kökü sabit stretch; o yüzden onlarda yok. Eski paneller aynı kalıba geçmediği için tutarsızlık
yalnızca konum/boyut değil, **bu panellerde düğme kullanılamaz** da çıkıyordu.

## 2. Envanter (ÖNCE)

Sürülen `ARF` bileşenleri (sahne | yol | mod | oran):

```
MainMenu | Canvas/Background | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
MainMenu | Canvas/SafeAreaRoot/LevelSelectionPanel/LevelMap/MapBG | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
MainMenu | Canvas/SafeAreaRoot/RegistrationPanel/BG | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
MainMenu | Canvas/SafeAreaRoot/HowToPlayPanel | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
MainMenu | Canvas/SafeAreaRoot/EncyclopediaPanel | None | 1.3333 | enabled=True | sprite=-
MainMenu | Canvas/SafeAreaRoot/EncyclopediaPanel/BG | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
MainMenu | Canvas/SafeAreaRoot/SettingsPanel/GlassBackground/CardContent | FitInParent | 0.6219 | enabled=False | sprite=-
MainMenu | Canvas/SafeAreaRoot/ProfilePanel | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
MainMenu | Canvas/SafeAreaRoot/RecipeBookPanel/Backdrop | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
MainMenu | Canvas/SafeAreaRoot/MyLabPanel/Backdrop | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
MainMenu | Canvas/SafeAreaRoot/CalendarPanel/Backdrop | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
MainMenu | Canvas/SafeAreaRoot/ReminderPanel/Backdrop | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
Game | Canvas/Background | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
Game | Canvas/SafeAreaRoot/GridBoard | WidthControlsHeight | 1 | enabled=False | sprite=grid
Game | Canvas/SafeAreaRoot/RecipeBookPanel/Backdrop | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
```

## MainMenu

### Paneller
| yol | boyut (1080×1920) | çapa | ofset | SafeArea içinde | sürülür |
|---|---|---|---|---|---|
| Canvas/SafeAreaRoot/MainMenuPanel | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/MainMenuPanel/HubRoot/DailyPuzzleCard | 448×230 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ448×230 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/MainMenuPanel/HubRoot/DualRow/LevelSelectCard | 100×100 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ100×100 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/MainMenuPanel/HubRoot/ModeRow/BoilingPointCard ·kapalı | 293×160 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ293×160 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/MainMenuPanel/HubRoot/ModeRow/EndlessLabCard ·kapalı | 293×160 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ293×160 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/MainMenuPanel/HubRoot/ModeRow/WeeklyExperimentCard ·kapalı | 293×160 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ293×160 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/MainMenuPanel/HubRoot/LabRow/MyLabCard | 100×100 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ100×100 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/LevelSelectionPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/LevelSelectionPanel/LevelMap/LevelPreviewCard ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/RegistrationPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/RegistrationPanel/MentorDetailPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/RegistrationPanel/IDCardPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/HowToPlayPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/HowToPlayPanel/GuidePopupPanel ·kapalı | 800×1285.3 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0.4×-57.3 / Δ800×1285.3 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/EncyclopediaPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/EncyclopediaPanel/ElementDetailPanel | 800×1285 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 24×0 / Δ800×1285 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/SettingsPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/ProfilePanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/ProfilePanel/EmailUpdatePanel ·kapalı | 808.9×600.2 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | -7×-6 / Δ808.9×600.2 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/RecipeBookPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/MentorPickerPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/MyLabPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/CalendarPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/ReminderPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/ReminderPanel/Card | 900×670 | (0.5,1)–(0.5,1) p(0.5,0.5) | 0×-595 / Δ900×670 | evet |  |
| Canvas/ReminderPrompt/Card | 900×554 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ900×554 | hayır |  |
| Canvas/RankUpPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/RankUpPanel/Card | 760×620 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ760×620 | hayır |  |
| Canvas/PuzzlePanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/PuzzlePanel/Card | 920×1500 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ920×1500 | hayır |  |
| Canvas/PuzzlePanel/Result/Card | 760×1040 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ760×1040 | hayır |  |

### Geri / kapat düğmeleri
| yol | boyut | çapa | konum | sprite | TouchArea | SafeArea içinde | renk | aktif |
|---|---|---|---|---|---|---|---|---|
| Canvas/Background | 1080×4549 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst -1314.5 | nexum_background | yok | hayır | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/LevelSelectionPanel/LevelMap/MapBG | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst 0 | nexum_background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/LevelSelectionPanel/LevelMap/LevelPreviewCard/Frame/CloseButton | 150×150 | (0.5,1)–(0.5,1) p(0.5,0.5) | sol 757 · üst 1505 | btn_ghost_normal | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/LevelSelectionPanel/LevelMap/LevelPreviewCard/Frame/CloseButton/Icon | 72×72 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | sol 796 · üst 1544 | icon_back_normal | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/LevelSelectionPanel/BackButton | 150×150 | (0,1)–(0,1) p(0,1) | sol 14 · üst 18 | icon_back_normal | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/RegistrationPanel/BG | 1080×4548.7 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst -1314.3 | nexum_background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/RegistrationPanel/MentorDetailPanel/BackButton | 150×150 | (1,1)–(1,1) p(0,1) | sol 896 · üst 26 | icon_back_normal | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/HowToPlayPanel | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst 0 | nexum_background | yok | evet | #FFFFFFFF | hayır |
| Canvas/SafeAreaRoot/HowToPlayPanel/BackButton | 150×150 | (0,1)–(0,1) p(0,1) | sol 14 · üst 18 | icon_back_normal | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/HowToPlayPanel/GuidePopupPanel/BackButton (1) | 100×100 | (0,1)–(0,1) p(0,1) | sol 840.4 · üst 374.6 | icon_close_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/EncyclopediaPanel/BG | 1080×4548.7 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst -1314.3 | nexum_background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/EncyclopediaPanel/BackButton | 150×150 | (0,1)–(0,1) p(0,1) | sol 14 · üst 18 | icon_back_normal | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/SettingsPanel/GlassBackground | 904×1810 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | sol 88 · üst 55 | panel_lg_normal | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/SettingsPanel/BackButton | 150×150 | (0,1)–(0,1) p(0,1) | sol 14 · üst 18 | icon_back_normal | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/ProfilePanel | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst 0 | nexum_background | yok | evet | #FFFFFFFF | hayır |
| Canvas/SafeAreaRoot/ProfilePanel/Scroll View | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst 0 | Background | yok | evet | #FFFFFF00 | evet |
| Canvas/SafeAreaRoot/ProfilePanel/Scroll View/Scrollbar Horizontal | 1063×20 | (0,0)–(1,0) p(0,0) | sol 0 · üst 1900 | Background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/ProfilePanel/Scroll View/Scrollbar Vertical | 20×1903 | (1,0)–(1,1) p(1,1) | sol 1060 · üst 0 | Background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/ProfilePanel/BackButton | 150×150 | (0,1)–(0,1) p(0,1) | sol 14 · üst 18 | icon_back_normal | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/ProfilePanel/EmailUpdatePanel/CancelButton | 220×100 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | sol 533 · üst 1057.7 | btn_ghost_normal | 220×144 | evet | #00FF34FF | evet |
| Canvas/SafeAreaRoot/RecipeBookPanel/Backdrop | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst 0 | nexum_background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/RecipeBookPanel/BackButton | 120×120 | (0.12,0.96)–(0.12,0.96) p(0.5,0.5) | sol 69.6 · üst 26.4 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/MentorPickerPanel/Frame/CloseButton | 360×144 | (0.5,0)–(0.5,0) p(0.5,0.5) | sol 360 · üst 1358 | btn_secondary_normal | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/MyLabPanel/Backdrop | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst 0 | nexum_background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/MyLabPanel/BackButton | 120×120 | (0.12,0.96)–(0.12,0.96) p(0.5,0.5) | sol 69.6 · üst 26.4 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/CalendarPanel/Backdrop | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst 0 | nexum_background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/CalendarPanel/BackButton | 120×120 | (0,1)–(0,1) p(0.5,0.5) | sol 50 · üst 40 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/CalendarPanel/PrevButton | 120×120 | (0.5,1)–(0.5,1) p(0.5,0.5) | sol 150 · üst 210 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/ReminderPanel/Backdrop | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst 0 | nexum_background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/ReminderPanel/BackButton | 120×120 | (0,1)–(0,1) p(0.5,0.5) | sol 50 · üst 40 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/ReminderPanel/Card/EarlierButton | 120×120 | (0.5,1)–(0.5,1) p(0.5,0.5) | sol 442 · üst 492 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/PuzzlePanel/Card/CloseButton | 420×120 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | sol 330 · üst 1540 | btn_secondary_normal | 420×144 | hayır | #FFFFFFFF | evet |
| Canvas/PuzzlePanel/Result/Card/CloseButton | 420×120 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | sol 330 · üst 1295 | btn_primary_normal | 420×144 | hayır | #FFFFFFFF | evet |

## Game

### Paneller
| yol | boyut (1080×1920) | çapa | ofset | SafeArea içinde | sürülür |
|---|---|---|---|---|---|
| Canvas/SafeAreaRoot/RecipeBookPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/ElementDetailPanel ·kapalı | 800×1285 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ800×1285 | evet |  |
| Canvas/SafeAreaRoot/InvalidMergePanel | 1000×58 | (0.5,0.42)–(0.5,0.42) p(0.5,0.5) | 0×-751 / Δ1000×58 | evet |  |
| Canvas/FocusPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/AssistantPanel ·kapalı | 1080×350 | (0.5,0)–(0.5,0) p(0.5,0.5) | 0×175 / Δ1080×350 | hayır |  |
| Canvas/TutorialPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/PausePanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/UndoPanel ·kapalı | 1080×1495.2 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×29.6 / Δ1080×1495.2 | hayır |  |
| Canvas/HypothesisPanel ·kapalı | 1080×1472 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×50 / Δ1080×1472 | hayır |  |
| Canvas/QuizPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/LevelCompletePanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/LevelCompletePanel/ResultCard | 920×1600 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ920×1600 | hayır |  |
| Canvas/GameOverPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/RankUpPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/RankUpPanel/Card | 760×620 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ760×620 | hayır |  |
| Canvas/PuzzleResultPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/PuzzleResultPanel/Card | 760×1040 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ760×1040 | hayır |  |

### Geri / kapat düğmeleri
| yol | boyut | çapa | konum | sprite | TouchArea | SafeArea içinde | renk | aktif |
|---|---|---|---|---|---|---|---|---|
| Canvas/Background | 1080×4549 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst -1314.5 | nexum_background | yok | hayır | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/PressureMeter/FillBackround | 589.7×71.5 | (0,0)–(1,1) p(0.5,0.5) | sol 250.3 · üst 1693 | — | yok | evet | #000000FF | evet |
| Canvas/SafeAreaRoot/RecipeBookPanel/Backdrop | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst 0 | nexum_background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/RecipeBookPanel/BackButton | 120×120 | (0.12,0.96)–(0.12,0.96) p(0.5,0.5) | sol 69.6 · üst 26.4 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/ElementDetailPanel/CloseButton | 100×100 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | sol 849 · üst 285 | icon_close_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/AssistantPanel/CloseHintButton | 220×60 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | sol 430 · üst 1793 | — | 220×144 | hayır | #1D8047FF | evet |
| Canvas/UndoPanel/CancelButton | 242.2×61.4 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | sol 598.1 · üst 1279.9 | — | 242.2×144 | hayır | #00FF3400 | evet |
| Canvas/HypothesisPanel/CancelButton | 242.2×52.9 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | sol 597.9 · üst 1259.2 | — | 242.2×144 | hayır | #00FF3400 | evet |


---

# SONRA — standart, düzeltmeler, kapılar (3.6)

## 3. Standart

**Tek geri düğmesi.** Bileşen `StandardBackButton`, değerler `PanelStandard` (tek kaynak), yazan
`BackButtonBuilder.Ensure`. Görsel boyut **120**, sol üst **(50, 40)** (1080 tabanı, SafeArea'ya göre),
TouchArea **144×144** (grafik büyütülmez), kit simgesi `icon_back_normal` + `btn_ghost_normal`, renk
palet rolünden. Hiçbir panel kendi geri düğmesini ayrı boyutlandırmaz; boyutu değiştirmek tek yerde
(`PanelStandard.BackSize`) yapılır, kapı ve test aynı sabitleri okur.

**Panel sınıfları (en çok 3).** `PanelStandard.Classify` her paneli sınıflar; dördüncü bir biçim FAIL:

| sınıf | tanım | örnekler |
|---|---|---|
| tam ekran | ebeveyni tamamen kaplar (stretch, ofset 0) | Ayarlar, Profil, Ansiklopedi, Nasıl Oynanır, Tarif Defteri, Laboratuvarım, Takvim, Hatırlatma, Bölüm Haritası |
| alt sayfa | tam genişlik, yüksekliği ekranın parçası | Deney Föyü içeriği, Asistan bandı, hipotez/geri al sayfaları |
| modal kart | ortada sabit boyut, genişlik ≤ 960 (kenardan ≥ 60) | Sonuç kartları, Rütbe atlama, Quiz, e-posta kartı, element ayrıntı kartı |

**Geri düğmesi yalnız tam ekran ve alt sayfa panellerinde** bulunur. Modal kartlardaki KAPAT/İPTAL
düğmeleri (metinli düğmeler, X simgeleri) geri düğmesi DEĞİL: kartın içindeki eylemdir, standardın dışındadır
(karar K3). Tarih/saat gezginleri (`PrevButton`, `NextButton`, `EarlierButton`, `LaterButton`) da geri
simgesini yeniden kullanıyor ama geri DEĞİL; `PanelStandard.Steppers` listesiyle muaf.

**Arka plan ayrı çocukta.** Panel kökünde `AspectRatioFitter` YASAK (kök neden, §1); tam ekran arka plan
`Backdrop` çocuğunda (`PanelBackdropBuilder`). `AspectRatioFitter(Envelope)` yalnız tam taşma adlarında
(`Background`, `Backdrop`, `BG`, `MapBG`, `GlassBackground`, `BackgroundTreatment`) serbest.

## 4. Cihaz bulgularının düzeltmesi

| bulgu | kök neden | düzeltme | kanıt |
|---|---|---|---|
| Geri düğmesi yarım ekran dışı (liste ekranları, Profil) | panel kökünde ARF(Envelope) | `PanelBackdropBuilder`: arka plan `Backdrop` çocuğuna, kök sabit stretch; düğme `BackButtonBuilder` ile standart | `BackButtonStandardTests` (4 canvas) + `UI kapısı/geri` |
| Deney Föyü: literal "\n\n" | `tr.json`/sahne verisinde kaçışlı satır sonu | gerçek satır sonu; metin sözlük + sahne verisi; kapı yeni | kapı (4) + `TutorialFitTests` |
| Föy: metin–görsel çakışması | metin ve görseller aynı alanı paylaşıyordu | `TutorialPanelBuilder`: başlık / gövde (bant 560, föy 1: %92 → %79) / görsel ayrı, tek imleçli bantlara kondu | `TutorialFitTests`, kapı (3) |
| Föy: gri açık panel | panel çerçevesi paletten değil | kit 9-slice çerçeve (`panel_lg_normal`), beyaz renk | `TutorialFitTests` |
| "DENEYİ BAŞLAT" iki satır | düğme genişliği | düğme genişliği ve etiket tek satıra sığacak şekilde (tr + en) | `TutorialFitTests` |
| Profil "Ekle" düğmesi küçük/gri | varsayılan Unity düğmesi | `ProfilePolishBuilder`: kit stili 150×64 | render `profil-ilerlemis` |
| Profil alt kartı ekran altında kesik | içerik alt boşluğu yok, yatay kaydırma çubuğu viewport'u kısıyordu | alt dolgu 64, yatay çubuk kaldırıldı, viewport/çubuk rect'leri | render `profil-dip` |
| Asistan kapat düğmesi alt hareket bandında | `AssistantPanel` SafeArea dışında | `AssistantPanelBuilder`: `SafeAreaRoot` altına taşındı, renk palet `scrim` | kapı (2), `AssistantPanelBuilder` ilk koşu boş diff |
| Ayarlar "HATIRLATMA" büyük harf | tek satır farklı yazım | "Hatırlatma" (diğer satırlarla aynı düzen) | render `ayarlar` |
| Bulmaca sonuç kartı "Kopyalandı" hub ikonuna biniyor | yazı kartın DIŞINDA (kartın hemen altı) yüzüyordu | yazı kartın içinde kendi yuvasında (kapat düğmesinin altı), kart 1040 → 1140 | render `bulmaca-formul-cozuldu-kopyalandi` |
| Literal `\n` iki eski başlıkta (`levelselectionpanel`, `registrationpanel`) | sözlükte kaçışlı yazılmış | gerçek satır sonu, tablo yeniden pişirildi | kapı (4) |

## 5. Yeni `NexumValidation` kapıları (hepsi FAIL, `UI kapısı/…`)

Kod: `Assets/Editor/NexumUiGate.cs` (tek başına rapor: `NexumUiGate.Run` → `Logs/ui_gate.txt`).

1. **Geri / panel standardı.** `BackButton` adlı ya da geri simgeli her düğme `StandardBackButton` taşır ve
   `MatchesStandard`; SafeArea içinde; panelin sınıfı tam ekran/alt sayfa; kökünde etkin `AspectRatioFitter` yok;
   her panel üç sınıftan birine uyar.
2. **Güvenli alan.** SafeArea dışındaki düğme/metin, dört canvas boyutunda üstten 160 / alttan 100 birimlik
   hareket bandına girmez; kayıtlı konumları dört boyutta canvas içinde kalır. Tam ekran arka planlar açıkça muaf.
3. **Taşma.** TMP'nin istediği yükseklik kutudan büyükse FAIL; aynı paneldeki bir görselle gerçek glif sınırları
   çakışırsa FAIL (kutu değil, `GetTextInfo` glif sınırı: kutu geniş ama metin kısa olabilir).
4. **Literal `\n`.** TMP metninde, MonoBehaviour string alanlarında ve sözlük (tr + en) girdilerinde.

**Negatif kontroller** (temiz ağaçta yapıldı, geri alındı, `git status` ile doğrulandı; kontrol değişikliği
hiçbir commit'e girmedi): geri boyutu 120 → 150; `Backdrop` yeniden adlandırma; panel boyutu sınıf dışı;
panel köküne `AspectRatioFitter` (EnvelopeParent); `AssistantPanel`'i canvas dışına itmek; bir kutuyu üst banda
çıkarmak; föy gövde kutusunu 120'ye indirmek; föy görselini metnin altına kaydırmak (−300'de düşer, −500'de
yanlış alarm vermez); sözlüğe literal `\n`. Her biri kapıyı FAIL etti. Yeni PlayMode testleri için:
gövde bandı 480'e geri → föy 1 %92 düştü; ortak taban sınıfı kaldırılınca yalıtım testleri düştü;
`EncyclopediaPanel`'e ARF → `BackButtonStandardTests` düştü (690 birim ekran dışı).

## 6. Test yalıtımı (ortak temiz kayıt tabanı)

Her PlayMode fixture'ı `NexumTestBase`'ten türer: `[UnitySetUp]` her testten ÖNCE geçici temiz kayıt kurar
(`TestSaveIsolation.BeginTest`), gerçek editör kaydı ilk testte yedeklenir (ayrıca `Library/NexumTestSaveBackup.json`,
çökme kurtarma için `pending` bayrağıyla) ve süit bitince geri yazılır (`SetUpFixture` + eşitlik kontrolü).
**Ölçülen bulgu:** Unity'nin PlayMode koşucusu NUnit `ITestAction`'ı (assembly ya da sınıf düzeyinde) ÇAĞIRMIYOR —
bu yüzden kanca değil taban sınıf. Kapı: `TestSaveIsolationTests.HerFixture_OrtakTabandanTuruyor` tüm test
derlemesini tarar; tabansız fixture düşer. 3.5'in "gösterildi" önkoşulları (`reminderPromptShown = 1`)
iki testten kaldırıldı.

## 7. Verilen kararlar

- **K1 – Standart ölçü:** 120 görsel / 144 dokunma, sol-üst (50, 40). Tarif Defteri/Laboratuvarım'ın eski
  yüzdelik (0.12, 0.96) konumu terk edildi; Takvim/Hatırlatma zaten bu değerdeydi. En çok kullanılan değer seçildi.
- **K2 – Arka plan çocuğu:** eski paneller (Nasıl Oynanır, Profil, Ansiklopedi, Kayıt, Bölüm Haritası) yeni panellerin
  `Backdrop` kalıbına geçirildi; ARF'li kök bir daha kurulamaz (kapı).
- **K3 – Kapat düğmeleri kapsam dışı:** modal kartlardaki KAPAT/İPTAL metinli düğmeler ve X simgeleri geri düğmesi
  değil (kartın içinde eylem). Standardı onlara da uygulamak kartları bozardı; belgelendi, kapı bunları saymaz.
- **K4 – Adım düğmeleri muaf:** Prev/Next/Earlier/Later geri simgesini ok olarak kullanıyor, geri değil.
- **K5 – AssistantPanel SafeArea içine alındı:** alt kapat düğmesi hareket bandındaydı (kapı gerçek hata buldu).
  Bedeli: alt çentikli cihazlarda band bir miktar yukarı çıkar (cihazda bakılacak).
- **K6 – `NexumValidation.RunAsRelease`:** yerel "Development Build" işareti (`EditorUserBuildSettings.development`,
  Library'de, geliştirici panelini cihazda görmek için açık tutuluyor) test kapısını (`DEVELOPMENT_BUILD`) düşürüyordu.
  Kapı bilerek gevşetilmedi; `RunAsRelease` bayrağı koşu boyunca kapatıp geri yazar. Yayın kapısı değişmedi.
- **K7 – Görsel kanıt boyutu:** "önce" (27 ekran × 4 boyut, 152 MB) tam çözünürlük; "sonra" yalnız en kötü iki
  boyutta (1080×2300 ve 1440×1920) tam çözünürlük + dört boyutun hepsi için yan yana karşılaştırma (yarım ölçek). "Sonra" ve karşılaştırma
  görselleri yalnız KANIT olduğu için 256 renge indirildi (boyut yarıya düştü; `.git` zaten 900 MB'ın üstünde).
  Her boyut ve iki dil (tr + en) yerelde tek tek incelendi; depoya şişkinlik yüklememek için hepsi eklenmedi.
- **K8 – "Kopyalandı":** her iki sonuç kartında (ana menü `PuzzlePanelBuilder`, oyun `PuzzleHudBuilder`) yazı kartın İÇİNDE,
  kapat düğmesinin altındaki yuvada; kart 1040 → 1140, satırlar +50 yukarı. Oyundaki kartta yazı kartın dışında tahta karoları
  üzerine biniyordu, aynı kalıba çekildi.
## 8. Geri düğmeleri: önce → sonra

Envanter yeniden çıkarıldı (`NexumUiInventory`). Her geri düğmesinin boyutu / konumu / TouchArea hâli (kayıtlı değerler, 1080×1920):

| sahne | düğme | önce (boyut · konum · TouchArea) | sonra (boyut · konum · TouchArea) |
|---|---|---|---|
| Game | `RecipeBookPanel/BackButton` | 120×120 · sol 69.6 · üst 26.4 · 144×144 | 120×120 · sol 50 · üst 40 · 144×144 |
| MainMenu | `CalendarPanel/BackButton` | 120×120 · sol 50 · üst 40 · 144×144 | 120×120 · sol 50 · üst 40 · 144×144 |
| MainMenu | `EncyclopediaPanel/BackButton` | 150×150 · sol 14 · üst 18 · yok | 120×120 · sol 50 · üst 40 · 144×144 |
| MainMenu | `HowToPlayPanel/BackButton` | 150×150 · sol 14 · üst 18 · yok | 120×120 · sol 50 · üst 40 · 144×144 |
| MainMenu | `HowToPlayPanel/GuidePopupPanel/BackButton (1)` | 100×100 · sol 840.4 · üst 374.6 · 144×144 | 100×100 · sol 840.4 · üst 374.6 · 144×144 |
| MainMenu | `LevelSelectionPanel/BackButton` | 150×150 · sol 14 · üst 18 · yok | 120×120 · sol 50 · üst 40 · 144×144 |
| MainMenu | `MyLabPanel/BackButton` | 120×120 · sol 69.6 · üst 26.4 · 144×144 | 120×120 · sol 50 · üst 40 · 144×144 |
| MainMenu | `ProfilePanel/BackButton` | 150×150 · sol 14 · üst 18 · yok | 120×120 · sol 50 · üst 40 · 144×144 |
| MainMenu | `RecipeBookPanel/BackButton` | 120×120 · sol 69.6 · üst 26.4 · 144×144 | 120×120 · sol 50 · üst 40 · 144×144 |
| MainMenu | `RegistrationPanel/MentorDetailPanel/BackButton` | 150×150 · sol 896 · üst 26 · yok | 120×120 · sol 50 · üst 40 · 144×144 |
| MainMenu | `ReminderPanel/BackButton` | 120×120 · sol 50 · üst 40 · 144×144 | 120×120 · sol 50 · üst 40 · 144×144 |
| MainMenu | `SettingsPanel/BackButton` | 150×150 · sol 14 · üst 18 · yok | 120×120 · sol 50 · üst 40 · 144×144 |

Sürülen `AspectRatioFitter` bileşenleri (SONRA) — panel köklerinde işleyen hiçbiri yok (`EncyclopediaPanel` kökündeki bileşenin modu `None`, yani etkisiz; kapı yalnız mod ≠ None olanı yasaklar); Envelope yalnız tam taşma adlarında. `GuidePopupPanel/BackButton (1)` modal kartın X düğmesi (K3), standardın dışında:

```
MainMenu | Canvas/Background | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
MainMenu | Canvas/SafeAreaRoot/LevelSelectionPanel/LevelMap/MapBG | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
MainMenu | Canvas/SafeAreaRoot/RegistrationPanel/BG | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
MainMenu | Canvas/SafeAreaRoot/HowToPlayPanel/Backdrop | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
MainMenu | Canvas/SafeAreaRoot/EncyclopediaPanel | None | 1.3333 | enabled=True | sprite=-
MainMenu | Canvas/SafeAreaRoot/EncyclopediaPanel/BG | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
MainMenu | Canvas/SafeAreaRoot/SettingsPanel/GlassBackground/CardContent | FitInParent | 0.6219 | enabled=False | sprite=-
MainMenu | Canvas/SafeAreaRoot/ProfilePanel/Backdrop | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
MainMenu | Canvas/SafeAreaRoot/RecipeBookPanel/Backdrop | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
MainMenu | Canvas/SafeAreaRoot/MyLabPanel/Backdrop | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
MainMenu | Canvas/SafeAreaRoot/CalendarPanel/Backdrop | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
MainMenu | Canvas/SafeAreaRoot/ReminderPanel/Backdrop | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
Game | Canvas/Background | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
Game | Canvas/SafeAreaRoot/GridBoard | WidthControlsHeight | 1 | enabled=False | sprite=grid
Game | Canvas/SafeAreaRoot/RecipeBookPanel/Backdrop | EnvelopeParent | 0.5628 | enabled=True | sprite=nexum_background
```

## 9. Envanter (SONRA)

Ham çıktı (`Logs/ui_inventory.md`), düzeltmelerden sonra; panel ve düğme tabloları:

## MainMenu

### Paneller
| yol | boyut (1080×1920) | çapa | ofset | SafeArea içinde | sürülür |
|---|---|---|---|---|---|
| Canvas/SafeAreaRoot/MainMenuPanel | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/MainMenuPanel/HubRoot/DailyPuzzleCard | 448×230 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ448×230 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/MainMenuPanel/HubRoot/DualRow/LevelSelectCard | 100×100 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ100×100 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/MainMenuPanel/HubRoot/ModeRow/BoilingPointCard ·kapalı | 293×160 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ293×160 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/MainMenuPanel/HubRoot/ModeRow/EndlessLabCard ·kapalı | 293×160 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ293×160 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/MainMenuPanel/HubRoot/ModeRow/WeeklyExperimentCard ·kapalı | 293×160 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ293×160 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/MainMenuPanel/HubRoot/LabRow/MyLabCard | 100×100 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ100×100 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/LevelSelectionPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/LevelSelectionPanel/LevelMap/LevelPreviewCard ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/RegistrationPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/RegistrationPanel/MentorDetailPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/RegistrationPanel/IDCardPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/HowToPlayPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/HowToPlayPanel/GuidePopupPanel ·kapalı | 800×1285.3 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0.4×-57.3 / Δ800×1285.3 | evet |  |
| Canvas/SafeAreaRoot/EncyclopediaPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/EncyclopediaPanel/ElementDetailPanel | 800×1285 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 24×0 / Δ800×1285 | evet | SÜRÜLÜR |
| Canvas/SafeAreaRoot/SettingsPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/ProfilePanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/ProfilePanel/EmailUpdatePanel ·kapalı | 808.9×600.2 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | -7×-6 / Δ808.9×600.2 | evet |  |
| Canvas/SafeAreaRoot/RecipeBookPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/MentorPickerPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/MyLabPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/CalendarPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/ReminderPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/ReminderPanel/Card | 900×670 | (0.5,1)–(0.5,1) p(0.5,0.5) | 0×-595 / Δ900×670 | evet |  |
| Canvas/ReminderPrompt/Card | 900×554 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ900×554 | hayır |  |
| Canvas/RankUpPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/RankUpPanel/Card | 760×620 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ760×620 | hayır |  |
| Canvas/PuzzlePanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/PuzzlePanel/Card | 920×1500 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ920×1500 | hayır |  |
| Canvas/PuzzlePanel/Result/Card | 760×1140 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ760×1140 | hayır |  |

### Geri / kapat düğmeleri
| yol | boyut | çapa | konum | sprite | TouchArea | SafeArea içinde | renk | aktif |
|---|---|---|---|---|---|---|---|---|
| Canvas/Background | 1080×4549 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst -1314.5 | nexum_background | yok | hayır | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/LevelSelectionPanel/LevelMap/MapBG | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst 0 | nexum_background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/LevelSelectionPanel/LevelMap/LevelPreviewCard/Frame/CloseButton | 150×150 | (0.5,1)–(0.5,1) p(0.5,0.5) | sol 757 · üst 1505 | btn_ghost_normal | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/LevelSelectionPanel/LevelMap/LevelPreviewCard/Frame/CloseButton/Icon | 72×72 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | sol 796 · üst 1544 | icon_back_normal | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/LevelSelectionPanel/BackButton | 120×120 | (0,1)–(0,1) p(0.5,0.5) | sol 50 · üst 40 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/RegistrationPanel/BG | 1080×4548.7 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst -1314.3 | nexum_background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/RegistrationPanel/MentorDetailPanel/BackButton | 120×120 | (0,1)–(0,1) p(0.5,0.5) | sol 50 · üst 40 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/HowToPlayPanel/Backdrop | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst 0 | nexum_background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/HowToPlayPanel/BackButton | 120×120 | (0,1)–(0,1) p(0.5,0.5) | sol 50 · üst 40 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/HowToPlayPanel/GuidePopupPanel/BackButton (1) | 100×100 | (0,1)–(0,1) p(0,1) | sol 840.4 · üst 374.6 | icon_close_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/EncyclopediaPanel/BG | 1080×4548.7 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst -1314.3 | nexum_background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/EncyclopediaPanel/BackButton | 120×120 | (0,1)–(0,1) p(0.5,0.5) | sol 50 · üst 40 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/SettingsPanel/GlassBackground | 904×1810 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | sol 88 · üst 55 | panel_lg_normal | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/SettingsPanel/BackButton | 120×120 | (0,1)–(0,1) p(0.5,0.5) | sol 50 · üst 40 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/ProfilePanel/Backdrop | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst 0 | nexum_background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/ProfilePanel/Scroll View | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst 0 | Background | yok | evet | #FFFFFF00 | evet |
| Canvas/SafeAreaRoot/ProfilePanel/Scroll View/Scrollbar Vertical | 20×1920 | (1,0)–(1,1) p(1,1) | sol 1060 · üst 0 | Background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/ProfilePanel/BackButton | 120×120 | (0,1)–(0,1) p(0.5,0.5) | sol 50 · üst 40 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/ProfilePanel/EmailUpdatePanel/CancelButton | 220×100 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | sol 533 · üst 1057.7 | btn_ghost_normal | 220×144 | evet | #00FF34FF | evet |
| Canvas/SafeAreaRoot/RecipeBookPanel/Backdrop | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst 0 | nexum_background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/RecipeBookPanel/BackButton | 120×120 | (0,1)–(0,1) p(0.5,0.5) | sol 50 · üst 40 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/MentorPickerPanel/Frame/CloseButton | 360×144 | (0.5,0)–(0.5,0) p(0.5,0.5) | sol 360 · üst 1358 | btn_secondary_normal | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/MyLabPanel/Backdrop | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst 0 | nexum_background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/MyLabPanel/BackButton | 120×120 | (0,1)–(0,1) p(0.5,0.5) | sol 50 · üst 40 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/CalendarPanel/Backdrop | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst 0 | nexum_background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/CalendarPanel/BackButton | 120×120 | (0,1)–(0,1) p(0.5,0.5) | sol 50 · üst 40 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/CalendarPanel/PrevButton | 120×120 | (0.5,1)–(0.5,1) p(0.5,0.5) | sol 150 · üst 210 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/ReminderPanel/Backdrop | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst 0 | nexum_background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/ReminderPanel/BackButton | 120×120 | (0,1)–(0,1) p(0.5,0.5) | sol 50 · üst 40 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/ReminderPanel/Card/EarlierButton | 120×120 | (0.5,1)–(0.5,1) p(0.5,0.5) | sol 442 · üst 492 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/PuzzlePanel/Card/CloseButton | 420×120 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | sol 330 · üst 1540 | btn_secondary_normal | 420×144 | hayır | #FFFFFFFF | evet |
| Canvas/PuzzlePanel/Result/Card/CloseButton | 420×120 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | sol 330 · üst 1245 | btn_primary_normal | 420×144 | hayır | #FFFFFFFF | evet |

## Game

### Paneller
| yol | boyut (1080×1920) | çapa | ofset | SafeArea içinde | sürülür |
|---|---|---|---|---|---|
| Canvas/SafeAreaRoot/RecipeBookPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | evet |  |
| Canvas/SafeAreaRoot/ElementDetailPanel ·kapalı | 800×1285 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ800×1285 | evet |  |
| Canvas/SafeAreaRoot/InvalidMergePanel | 1000×58 | (0.5,0.42)–(0.5,0.42) p(0.5,0.5) | 0×-751 / Δ1000×58 | evet |  |
| Canvas/SafeAreaRoot/AssistantPanel ·kapalı | 1080×350 | (0.5,0)–(0.5,0) p(0.5,0.5) | 0×175 / Δ1080×350 | evet |  |
| Canvas/FocusPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/TutorialPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/PausePanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/UndoPanel ·kapalı | 1080×1495.2 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×29.6 / Δ1080×1495.2 | hayır |  |
| Canvas/HypothesisPanel ·kapalı | 1080×1472 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×50 / Δ1080×1472 | hayır |  |
| Canvas/QuizPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/LevelCompletePanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/LevelCompletePanel/ResultCard | 920×1600 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ920×1600 | hayır |  |
| Canvas/GameOverPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/RankUpPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/RankUpPanel/Card | 760×620 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ760×620 | hayır |  |
| Canvas/PuzzleResultPanel ·kapalı | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | 0×0 / Δ0×0 | hayır |  |
| Canvas/PuzzleResultPanel/Card | 760×1140 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | 0×0 / Δ760×1140 | hayır |  |

### Geri / kapat düğmeleri
| yol | boyut | çapa | konum | sprite | TouchArea | SafeArea içinde | renk | aktif |
|---|---|---|---|---|---|---|---|---|
| Canvas/Background | 1080×4549 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst -1314.5 | nexum_background | yok | hayır | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/PressureMeter/FillBackround | 589.7×71.5 | (0,0)–(1,1) p(0.5,0.5) | sol 250.3 · üst 1693 | — | yok | evet | #000000FF | evet |
| Canvas/SafeAreaRoot/RecipeBookPanel/Backdrop | 1080×1920 | (0,0)–(1,1) p(0.5,0.5) | sol 0 · üst 0 | nexum_background | yok | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/RecipeBookPanel/BackButton | 120×120 | (0,1)–(0,1) p(0.5,0.5) | sol 50 · üst 40 | icon_back_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/ElementDetailPanel/CloseButton | 100×100 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | sol 849 · üst 285 | icon_close_normal | 144×144 | evet | #FFFFFFFF | evet |
| Canvas/SafeAreaRoot/AssistantPanel/CloseHintButton | 220×60 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | sol 430 · üst 1793 | — | 220×144 | evet | #1D8047FF | evet |
| Canvas/UndoPanel/CancelButton | 242.2×61.4 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | sol 598.1 · üst 1279.9 | — | 242.2×144 | hayır | #00FF3400 | evet |
| Canvas/HypothesisPanel/CancelButton | 242.2×52.9 | (0.5,0.5)–(0.5,0.5) p(0.5,0.5) | sol 597.9 · üst 1259.2 | — | 242.2×144 | hayır | #00FF3400 | evet |


