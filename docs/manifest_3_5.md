# Manifest güvenlik taraması — Faz 3 / 3.5

Kaynak: `NexumBuild.ExportAndroidProject` (imzasız Gradle dışa aktarımı, Android'e özgü kod IL2CPP
dönüşümünden geçti) + Unity'nin kendi Gradle'ı (`:launcher:processReleaseManifest`, `--offline`)
→ `launcher/build/intermediates/merged_manifests/release/AndroidManifest.xml` = **birleşmiş manifest**
(pakete giren manifest). Karşılaştırma tabanı: depodaki son APK (`Builds/NEXUM_release_prep.apk`,
27 Eylül 2026; bu makinede `main` için daha yeni paket yok).

## `aapt2 dump permissions` — taban (27 Eylül 2026 APK'sı)
```
package: com.hekimsefkan.nexum
uses-permission: name='android.permission.VIBRATE'
```

## Birleşmiş manifestteki izinler — 3.5
```
<uses-permission android:name="android.permission.VIBRATE" />
<uses-permission android:name="android.permission.POST_NOTIFICATIONS" />
<uses-permission android:name="android.permission.RECEIVE_BOOT_COMPLETED" />
```
`SCHEDULE_EXACT_ALARM`, `USE_EXACT_ALARM`, `INTERNET`: **birleşmiş manifestte 0 eşleşme** (`grep -c`).

## Fark (izinler)
```diff
  <uses-permission android:name="android.permission.VIBRATE" />
+ <uses-permission android:name="android.permission.POST_NOTIFICATIONS" />
+ <uses-permission android:name="android.permission.RECEIVE_BOOT_COMPLETED" />
```

## Fark (bileşenler — yalnızca `com.unity.mobile.notifications` 2.4.3'ten gelenler)
```diff
+ <receiver android:name="com.unity.androidnotifications.UnityNotificationManager"
+     android:exported="false" />
+ <meta-data android:name="com.unity.androidnotifications.exact_scheduling"
+     android:value="0" />
+ <receiver android:name="com.unity.androidnotifications.UnityNotificationRestartReceiver"
+     android:exported="false" >
+     <intent-filter>
+         <action android:name="android.intent.action.BOOT_COMPLETED" />
+     </intent-filter>
+ </receiver>
```
İkisi de `exported="false"`; `exact_scheduling = 0` (kesin alarm kapalı). Dışarıya açılan yeni bileşen yok.
Paylaşım için eklenen bir şey yok: `<queries>` (SEND / SEND_MULTIPLE), `NativeShare*` activity/receiver/provider
**zaten** 1.6b'den beri paketteydi (`ResultShare`); metin paylaşımı aynı eklentiyi kullanır.

## Kapılar
- `NexumValidation` → `NexumManifestGate.Denetle`: kaynak taraması (proje + `Library/PackageCache` + `Packages` manifestleri,
  `.aar` içindeki manifestler, bildirim paketi ayarlarından türeyen izinler, `forceInternetPermission`); beyaz liste dışı
  izin **FAIL**. Beyaz liste: `VIBRATE`, `POST_NOTIFICATIONS`, `RECEIVE_BOOT_COMPLETED` (+ `<appId>.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`).
- `NexumBuild.BuildAndroidApk` APK üretilince `aapt2 dump permissions` çıktısını aynı listeyle karşılaştırır ve satırları loglar;
  Editor'de imzalı APK için menü: *NEXUM → APK Manifest İzinlerini Denetle*.
- **Sınır (dürüst not):** imzalı APK/AAB batch modda alınamaz (keystore şifreleri depoda yok), bu yüzden `aapt2` denetimi
  bu turda gerçek bir APK üzerinde koşmadı; yerine Gradle'ın birleşmiş manifesti okundu (yukarıda). İmzalı pakette
  menü komutunu bir kez koşturmak yayın listesine eklendi.
