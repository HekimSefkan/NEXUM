using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BÖLÜM HARİTASI DÜĞÜMLERİNE YILDIZ (Faz 2 / 2.2).
///
/// Her <c>LevelN</c> kapsülünün ALTINA üç yıldızlık küçük bir satır
/// kurar ve <see cref="LevelNodeStars"/> bileşenini bağlar.
///
/// <b>Kapsülün İÇİNE değil ALTINA.</b> Kapsül 400x150 ve içinde bölüm
/// hedefi yazıyor; yıldızı içeri koymak metinle yarışırdı. 2.5'te her
/// kapsül kendi satırında duruyor (330 birim) ve satırın içinde yıldız
/// satırına da en iyi hamle satırına da yer ayrılmış durumda.
///
/// <b>Yıldızlar raycast YAKALAMAZ.</b> Kapsülün dokunma alanının
/// dışındalar ve <c>raycastTarget = false</c>; ne butonu çalarlar ne
/// de dokunma hedefi taramasına girerler.
///
/// <b>Düğümün YOLU buradan sorulmuyor, <see cref="LevelMapBuilder"/>'dan
/// soruluyor.</b> 2.5'te kapsüller <c>MapBG</c> altından kaydırma
/// içeriğine taşındı; yolu iki kurucu ayrı ayrı yazsaydı taşıma biri
/// için kırılır ve bu kurucu yıldızları bulamadığını ancak koşarken
/// söylerdi. Bölüm SAYISI da elle yazılmıyor (<see cref="LevelProgress"/>
/// -> tarif kataloğu).
///
/// Menüden: NEXUM → Bölüm Haritası Yıldızlarını Kur
/// Batch:   -executeMethod LevelMapStarsBuilder.Run
/// </summary>
public static class LevelMapStarsBuilder
{
    private const string Tag = "NEXUM_MAPSTARS";

    private const string ScenePath = "Assets/Scenes/MainMenu.unity";

    private const string StarEmptyPath = "Assets/Art/UI/star_empty_normal.png";
    private const string StarFullPath = "Assets/Art/UI/star_full_normal.png";

    private static readonly Vector2 StarSize = new Vector2(36f, 36f);
    private const float StarSpacing = 44f;

    [MenuItem("NEXUM/Bölüm Haritası Yıldızlarını Kur")]
    public static void RunFromMenu() { Build(false); }

    public static void Run() { Build(UIBuilder.DryRunRequested); }

    private static void Build(bool dryRun)
    {
        UIBuilder b = UIBuilder.Begin("LevelMapStars", ScenePath, dryRun);

        Sprite bos = LoadSprite(StarEmptyPath);
        Sprite dolu = LoadSprite(StarFullPath);
        int kurulan = 0;
        int nodeCount = LevelProgress.Count;

        for (int n = 1; n <= nodeCount; n++)
        {
            string nodePath = LevelMapBuilder.NodePath(n - 1);

            if (b.FindObject(nodePath) == null)
            {
                b.Error("bölüm düğümü yok: " + nodePath);
                continue;
            }

            GameObject row = b.Ensure(nodePath, "Stars");

            // İLK dry-run'da Ensure null döner (obje henüz yok, kuru
            // koşuda yaratılmıyor). Çocukları o turda kurmaya kalkmak
            // "ebeveyn bulunamadı" hatası üretir ve sapma taramasını
            // kırmızıya çevirir; kurucu bir kez gerçek koşturulduktan
            // sonra bu dal hiç çalışmaz.
            if (row == null) continue;

            // Satırın y'si de LevelMapBuilder'da: kapsülün altındaki
            // bandı o kurucu paylaştırıyor (yıldız -95, en iyi hamle -150).
            b.SetFixed(row, UITokens.Center, new Vector2(3f * StarSpacing, StarSize.y),
                       new Vector2(0f, LevelMapBuilder.StarsY));

            Image[] images = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject star = b.Ensure(nodePath + "/Stars", "Star" + i);
                b.SetFixed(star, UITokens.Center, StarSize,
                           new Vector2((i - 1) * StarSpacing, 0f));
                images[i] = b.EnsureComponent<Image>(star, image =>
                {
                    // Sahnede BOŞ kaydedilir; dolu hâli çalışma zamanında
                    // LevelNodeStars yazar (kayıttan okunur).
                    image.sprite = bos;
                    image.type = Image.Type.Simple;
                    image.color = Color.white;
                    image.preserveAspect = true;
                    image.raycastTarget = false;
                });
            }

            int index = n - 1;
            b.EnsureComponent<LevelNodeStars>(row, s =>
            {
                s.levelIndex = index;
                s.stars = images;
                s.fullSprite = dolu;
                s.emptySprite = bos;
            });

            kurulan++;
        }

        Debug.Log($"{Tag}: {kurulan}/{nodeCount} düğüme yıldız satırı " +
                  $"({StarSize.x:F0} birim, hatve {StarSpacing:F0}, " +
                  $"y={LevelMapBuilder.StarsY:F0})");

        b.End();
    }

    private static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
