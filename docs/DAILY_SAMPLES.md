# Günlük bulmaca — bilgi türü örnekleri (3.1)

Bu belge **üreteçten otomatik yazılır** (`NEXUM → Günlük Bulmaca → Bilgi Örneklerini Yaz`); elle düzenlenmez.
Amaç: iki bilgi türünün (**Formül bilmecesi**, **Kazayı bul**) kimya içeriğini satır satır incelemek.

Kurallar (kodda zorunlu, `DailyVerifier` ve `DailyTests`):

- Yalnızca **katalogdaki** taşlar ve tarifler. Hiçbir madde, tarif ya da özellik uydurulmaz.
- **Kararsız ara ürünler** (NH, C₂, Fe₂) ve onları içeren tarifler bu türlerde YOKTUR (katalog bayrağı).
- Ek kural: bu türlerde yalnızca **atom sayısı KORUNAN** tarifler kullanılır (girdilerin atomları = ürünün atomları).
  Katalogdaki dört tarif bu ölçütü sağlamadığı için bu türlerden dışlanır — bkz. `docs/DAILY_PUZZLE.md` 4.
- Formül bilmecesinin ipucu, formülden **sayılan** atom sayısıdır; başka bilgi içermez.
- Kazayı bul'daki yanlış ürün, girdilerde **bulunmayan bir element** içerir (elementler yoktan var olmaz);
  doğru satırlar katalogdaki gerçek tariflerdir.

## Formül bilmecesi (10 örnek)

Oyuncuya hedefin adı/formülü **söylenmez**; yalnızca atom sayımı verilir. Cevap hedef taştır.

**1. 2027-01-03** (zorluk 5, en kısa çözüm 9, sınır 11)

- İpucu: *1 C · 2 H · 3 O* atomu içerir.
- Cevap: **H₂CO₃ (Karbonik Asit)**
- Tahta: `· O · · / O · O · / O H C H / O O · H`

**2. 2027-01-09** (zorluk 4, en kısa çözüm 6, sınır 9)

- İpucu: *2 H · 1 O* atomu içerir.
- Cevap: **H₂O (Su)**
- Tahta: `· · · · / Ca Cl · · / · · · O / H O H ·`

**3. 2027-01-12** (zorluk 2, en kısa çözüm 3, sınır 8)

- İpucu: *1 C · 2 O* atomu içerir.
- Cevap: **CO₂ (Karbondioksit)**
- Tahta: `· · · · / · O O · / C H · · / · · · ·`

**4. 2027-01-18** (zorluk 1, en kısa çözüm 2, sınır 8)

- İpucu: *2 N* atomu içerir.
- Cevap: **N₂ (Azot Gazı)**
- Tahta: `· · · · / · · N Na / N · · · / · · · ·`

**5. 2027-01-21** (zorluk 3, en kısa çözüm 5, sınır 9)

- İpucu: *1 C · 2 O* atomu içerir.
- Cevap: **CO₂ (Karbondioksit)**
- Tahta: `C · · · / O · · H / H · · · / · · · O`

**6. 2027-01-26** (zorluk 2, en kısa çözüm 3, sınır 8)

- İpucu: *1 C · 2 O* atomu içerir.
- Cevap: **CO₂ (Karbondioksit)**
- Tahta: `Na O · · / · · · C / · O · · / · · · ·`

**7. 2027-02-01** (zorluk 1, en kısa çözüm 2, sınır 8)

- İpucu: *1 C · 1 O* atomu içerir.
- Cevap: **CO (Karbonmonoksit)**
- Tahta: `· O · · / · · · C / · Cl · · / · · · ·`

**8. 2027-02-07** (zorluk 5, en kısa çözüm 8, sınır 10)

- İpucu: *1 C · 2 H · 3 O* atomu içerir.
- Cevap: **H₂CO₃ (Karbonik Asit)**
- Tahta: `O · Na O / · O H · / · Cl · H / · H H C`

**9. 2027-02-13** (zorluk 4, en kısa çözüm 6, sınır 9)

- İpucu: *1 C · 2 H · 3 O* atomu içerir.
- Cevap: **H₂CO₃ (Karbonik Asit)**
- Tahta: `Ca O H · / O · · · / H O O C / O · · ·`

**10. 2027-02-17** (zorluk 2, en kısa çözüm 3, sınır 8)

- İpucu: *1 C · 2 O* atomu içerir.
- Cevap: **CO₂ (Karbondioksit)**
- Tahta: `· · O · / C · · · / · · · · / · · O N`

## Kazayı bul (10 örnek)

Deney kaydındaki satırlardan biri **imkânsız bir ürün** gösterir (kaza). Oyuncu doğru ürünü üretir; hedef budur.

**1. 2027-01-01** (zorluk 4, en kısa çözüm 7, sınır 10)

  1. ✓ H + H → H₂
  2. ❌ **H₂ + O → NO** — KAZA: ürün girdilerde olmayan N elementini içeriyor; doğrusu **H₂O** (Su).

- Hedef (düzeltilmiş ürün): **H₂O (Su)**
- Tahta: `· · H · / Na · Ca O / · · H · / · · O ·`

**2. 2027-01-05** (zorluk 2, en kısa çözüm 3, sınır 8)

  1. ✓ H + H → H₂
  2. ❌ **H₂ + O → CaCO₃** — KAZA: ürün girdilerde olmayan C, Ca elementini içeriyor; doğrusu **H₂O** (Su).

- Hedef (düzeltilmiş ürün): **H₂O (Su)**
- Tahta: `· · · · / H · · O / · · H · / · Cl · ·`

**3. 2027-01-10** (zorluk 5, en kısa çözüm 9, sınır 11)

  1. ✓ Ca + O → CaO
  2. ✓ C + O → CO
  3. ❌ **CO + O → H₂** — KAZA: ürün girdilerde olmayan H elementini içeriyor; doğrusu **CO₂** (Karbondioksit).
  4. ✓ CaO + CO₂ → CaCO₃

- Hedef (düzeltilmiş ürün): **CO₂ (Karbondioksit)**
- Tahta: `· · Na H / O · Na · / · O · · / Na · · C`

**4. 2027-01-19** (zorluk 2, en kısa çözüm 3, sınır 8)

  1. ✓ H + H → H₂
  2. ❌ **H₂ + O → H₂CO₃** — KAZA: ürün girdilerde olmayan C elementini içeriyor; doğrusu **H₂O** (Su).

- Hedef (düzeltilmiş ürün): **H₂O (Su)**
- Tahta: `· · · Ca / · H · · / · · · · / · O · H`

**5. 2027-01-24** (zorluk 5, en kısa çözüm 7, sınır 9)

  1. ✓ Ca + O → CaO
  2. ✓ C + O → CO
  3. ✓ CO + O → CO₂
  4. ❌ **CaO + CO₂ → Fe₂O₃** — KAZA: ürün girdilerde olmayan Fe elementini içeriyor; doğrusu **CaCO₃** (Kireç Taşı).

- Hedef (düzeltilmiş ürün): **CaCO₃ (Kireç Taşı)**
- Tahta: `O H · Ca / Na · · O / · · O · / C · Cl Ca`

**6. 2027-01-27** (zorluk 2, en kısa çözüm 3, sınır 8)

  1. ✓ H + H → H₂
  2. ❌ **H₂ + O → Fe** — KAZA: ürün girdilerde olmayan Fe elementini içeriyor; doğrusu **H₂O** (Su).

- Hedef (düzeltilmiş ürün): **H₂O (Su)**
- Tahta: `· · H · / · · · · / · · O H / · · · O`

**7. 2027-02-03** (zorluk 2, en kısa çözüm 3, sınır 8)

  1. ✓ O + O → O₂
  2. ❌ **O + O₂ → CO** — KAZA: ürün girdilerde olmayan C elementini içeriyor; doğrusu **O₃** (Ozon).

- Hedef (düzeltilmiş ürün): **O₃ (Ozon)**
- Tahta: `· · O · / · O · · / O · · · / · · H ·`

**8. 2027-02-06** (zorluk 4, en kısa çözüm 6, sınır 9)

  1. ✓ H + H → H₂
  2. ✓ H₂ + O → H₂O
  3. ✓ C + O → CO
  4. ✓ CO + O → CO₂
  5. ❌ **H₂O + CO₂ → Ca** — KAZA: ürün girdilerde olmayan Ca elementini içeriyor; doğrusu **H₂CO₃** (Karbonik Asit).

- Hedef (düzeltilmiş ürün): **H₂CO₃ (Karbonik Asit)**
- Tahta: `H · · O / Ca O · · / C H · O / O · · H`

**9. 2027-02-09** (zorluk 2, en kısa çözüm 3, sınır 8)

  1. ✓ C + O → CO
  2. ❌ **CO + O → H₂O** — KAZA: ürün girdilerde olmayan H elementini içeriyor; doğrusu **CO₂** (Karbondioksit).

- Hedef (düzeltilmiş ürün): **CO₂ (Karbondioksit)**
- Tahta: `· · · · / · · · O / · · C Na / O · · ·`

**10. 2027-02-15** (zorluk 1, en kısa çözüm 2, sınır 8)

  1. ✓ Ca + O → CaO
  2. ❌ **C + O → NH₃** — KAZA: ürün girdilerde olmayan H, N elementini içeriyor; doğrusu **CO** (Karbonmonoksit).
  3. ✓ CO + O → CO₂
  4. ✓ CaO + CO₂ → CaCO₃

- Hedef (düzeltilmiş ürün): **CO (Karbonmonoksit)**
- Tahta: `O · · · / Na · · · / · · · C / · · · ·`

