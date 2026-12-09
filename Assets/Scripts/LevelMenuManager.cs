using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Bölüm haritasının ESKİ denetleyicisi; 2.5'te DEVREDİYOR.
///
/// Düğümlerin sprite'ını ve rengini eskiden bu script yazıyordu
/// (<c>UpdateLevelButtons</c>: tamamlanmış yeşil, güncel mavi, kilitli
/// gri). 2.5'te düğümün üç durumu <see cref="LevelNodeView"/>'ın işi —
/// orada yıldız, en iyi hamle, "SIRADAKİ" şeridi ve kilit simgesi de
/// var ve hepsi <see cref="LevelProgress"/>'ten geliyor.
///
/// <b>İki yazıcı bırakılmadı:</b> aynı <c>Image</c>'ı iki kural
/// sürdüğü sürece hangisinin son yazdığı sahne/çağrı sırasına kalırdı.
/// Bu yüzden buradaki çizim kodu kaldırıldı; <c>UpdateLevelButtons</c>
/// yalnızca düğümlere "kendini çiz" diyor. Metot DURUYOR çünkü
/// dışarıdan çağrılıyor (<c>LevelMapPanel.Refresh</c> ve görüntü aracı
/// <c>NexumDeviceShot.HaritayiDoldur</c> haritayı yeniden çizdiriyor).
///
/// <c>levelButtons</c> dizisi sahnede bağlı duruyor ve düğümleri
/// bulmanın yolu olmaya devam ediyor.
/// </summary>
public class LevelMenuManager : MonoBehaviour
{
    [Header("Bölüm Butonları")]
    public Button[] levelButtons;

    void Start()
    {
        UpdateLevelButtons();
    }

    /// <summary>
    /// Düğümlere kendilerini güncel kayda göre çizdirir. Durum kuralı
    /// BURADA DEĞİL (<see cref="LevelNodeView.Apply"/>).
    /// </summary>
    public void UpdateLevelButtons()
    {
        if (levelButtons == null) return;

        for (int i = 0; i < levelButtons.Length; i++)
        {
            if (levelButtons[i] == null) continue;

            LevelNodeView view = levelButtons[i].GetComponent<LevelNodeView>();
            if (view != null) view.Apply();
        }
    }

    /// <summary>
    /// Bölümü doğrudan başlatır. <b>2.5'te sahnede BAĞLI DEĞİL:</b>
    /// düğüme dokunmak artık önizleme kartını açıyor
    /// (<c>LevelMapPanel.TapLevel</c>) ve bölümü oradaki "BAŞLA"
    /// başlatıyor. Metot kaldırılmadı; kilit kontrolüyle birlikte
    /// çalışan tek satırlık bir giriş noktası ve ileride (ör. "son
    /// bölüme devam et" kısayolu) yeniden bağlanabilir.
    /// </summary>
    public void SelectLevelAndPlay(int levelIndex)
    {
        if (!LevelProgress.IsUnlocked(levelIndex))
        {
            Debug.Log("Bu seviye henüz kilitli!");
            return;
        }

        SaveService.Data.selectedLevel = levelIndex;
        SaveService.SaveNow();
        SceneManager.LoadScene("Game");
    }
}
