using UnityEngine;
using TMPro;
using UnityEngine.UI; // Buton tıklamaları için şart

public class EncyclopediaManager : MonoBehaviour
{
    [Header("UI Bağlantıları")]
    public GameObject cardPrefab; 
    public Transform contentArea; 

    [Header("Detay Paneli (Pop-up) Bağlantıları")]
    public GameObject detailPanel; // Ortada açılacak dev panel
    public TextMeshProUGUI detailNameText; // Başlık (Örn: Karbon (C))
    public TextMeshProUGUI detailRecipeText;
    public TextMeshProUGUI detailScoreText;
    public TextMeshProUGUI detailDescText; // O efsanevi mizahi açıklamaların

    void Start()
    {
        // Oyun başladığında pop-up paneli kapalı dursun
        if(detailPanel != null) detailPanel.SetActive(false); 
        
        LoadEncyclopedia();
    }

    public void LoadEncyclopedia()
    {
        // LİSTESİZ KURULUM: oyun sahnesindeki ansiklopedi YALNIZCA ayrıntı
        // kartı için kurulu (PANEL ERİŞİMİ kuralı, 3c/1) — kart listesi,
        // kart prefab'ı ve içerik alanı orada bilerek boş. Liste alanı yoksa
        // üretilecek liste de yoktur; sessizce değil, AÇIKÇA çıkılır.
        if (contentArea == null || cardPrefab == null) return;

        // Idempotent olsun: kartlar normalde Start'ta bir kez üretilir ve panel kapanıp açılınca korunur.
        // Bu metot ileride bir butona bağlanırsa kartlar kopyalanmasın diye eskiler önce temizlenir.
        for (int i = contentArea.childCount - 1; i >= 0; i--)
        {
            Transform oldCard = contentArea.GetChild(i);
            oldCard.SetParent(null);   // Destroy ertelendiği için hemen listeden çıkar
            Destroy(oldCard.gameObject);
        }

        ElementData[] allElements = Resources.LoadAll<ElementData>("Elements");

        foreach (ElementData element in allElements)
        {
            GameObject newCard = Instantiate(cardPrefab, contentArea);

            // Sadece Sembol ve İsmi karta basıyoruz (Çünkü diğerlerini prefab'dan sildik)
            newCard.transform.Find("SymbolText").GetComponent<TextMeshProUGUI>().text = element.symbol;
            newCard.transform.Find("NameText").GetComponent<TextMeshProUGUI>().text = element.elementName;

            // KARTA TIKLAMA ÖZELLİĞİ EKLİYORUZ (Sihir burada!)
            Button cardButton = newCard.GetComponent<Button>();
            if (cardButton != null)
            {
                // Butona tıklandığında OpenDetailPanel fonksiyonuna o anki 'element' verisini yolla
                cardButton.onClick.AddListener(() => OpenDetailPanel(element));
            }
        }
    }

    // Herhangi bir element kartına tıklanınca bu fonksiyon çalışır
    public void OpenDetailPanel(ElementData clickedElement)
    {
        // Kartlar çalışma zamanında üretildiği için sahnedeki OnClick listesinde
        // ses yok; diğer butonlarla tutarlı olsun diye koddan çalınır.
        if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonSound();

        // Seçilen elementin verilerini Pop-up paneline aktar
        detailNameText.text = clickedElement.elementName + " (" + clickedElement.symbol + ")";
        // Satır formülü değil sentez TEPKİMESİNİ gösteriyor; formül zaten başlıkta.
        // Kalıp ve ok sprite'ı denklem gösterimiyle AYNI kaynaktan gelir
        // (ReactionText): "Sentez: H + H [ok] H2". Tarifi olmayan temel
        // elementlerde (H, O, C, N, Na, Cl, Fe, Ca) sabit metin yazılır.
        // "Temel element mi?" sorusunun TEK KAYNAGI TileLevels (tarif
        // grafiginden turetilir). Eskiden burada recipe alani bos mu diye
        // bakiliyordu; ayni sonucu verir ama kaynak artik tek yerde.
        ReactionText.Bind(detailRecipeText);
        string recipeText = TileLevels.IsBasic(clickedElement)
            ? Loc.Get(CodeStrings.EncyclopediaBasicElement)
            : ReactionText.Equation(clickedElement.recipe, clickedElement.symbol);
        detailRecipeText.text = Loc.Format(CodeStrings.EncyclopediaSynthesis, recipeText);
        detailScoreText.text = $"Puan: {clickedElement.synthesisScore} | Silme: {clickedElement.jokerCost}";
        // KARARSIZ ARA URUN NOTU (2.4). Ayri bir metin kutusu acilmadi:
        // kart iki sahnede kurulu (EncyclopediaDetail + ...Game) ve yeni bir
        // obje iki kurucuya da eklenmek zorunda kalirdi. Not aciklamanin
        // ALTINA ekleniyor; kaynagi katalogdaki tek bayrak.
        string aciklama = clickedElement.description;
        if (Collection.IsUnstable(clickedElement))
        {
            aciklama += System.Environment.NewLine + System.Environment.NewLine
                        + Loc.Get(CodeStrings.LabUnstableNote);
        }
        detailDescText.text = aciklama;

        // Paneli görünür yap
        detailPanel.SetActive(true);
    }

    // Paneli Kapatmak için kullanılacak fonksiyon
    public void CloseDetailPanel()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonSound();
        detailPanel.SetActive(false);
    }
}