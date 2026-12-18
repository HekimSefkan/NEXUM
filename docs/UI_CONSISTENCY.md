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

