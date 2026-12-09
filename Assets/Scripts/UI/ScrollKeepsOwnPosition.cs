using UnityEngine;

/// <summary>
/// "BU KAYDIRMA KENDİ KONUMUNU YÖNETİR" işareti (Faz 2 / 2.5).
///
/// <c>MainMenuManager.SwitchPanel</c> açılan panelin İÇİNDEKİ bütün
/// <c>ScrollRect</c>'leri iki kare boyunca en üste alır — paneller her
/// açılışta baştan başlamalı diye (5. tur ölçümü: profil 897, ansiklopedi
/// 1170 birim dibe kaymış açılıyordu).
///
/// Bölüm haritası bunun TERSİNİ istiyor: açılınca SIRADAKİ bölüme kayması
/// gerek (brif 2.5/2). İki istek aynı kareleri paylaştığı için sıraya
/// güvenmek kırılgandı — hangisinin son yazdığı coroutine sırasına kalırdı.
/// Bu yüzden istek SAHNEDE işaretli: sıfırlama döngüsü bu bileşeni taşıyan
/// kaydırmayı atlar.
///
/// <b>Atlayan taraf sıfırlamayı BİLMİYOR olmaz:</b> işaret yoksa eski
/// davranış aynen sürer, yani bileşeni unutmak haritanın en üstte
/// açılmasına yol açar — sessiz bir yanlış konuma değil.
///
/// Ölçüm: <c>LevelMapTests.HaritaAcilinca_SiradakiBolumeKayiyor</c> ve
/// <c>PanelScrollTests</c> (öteki panellerin sıfırlanması bozulmadı).
/// </summary>
[RequireComponent(typeof(UnityEngine.UI.ScrollRect))]
[DisallowMultipleComponent]
public class ScrollKeepsOwnPosition : MonoBehaviour
{
}
