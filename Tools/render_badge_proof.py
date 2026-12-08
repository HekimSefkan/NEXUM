# -*- coding: utf-8 -*-
"""NEXUM rozet kanit sayfasi (docs/ui-kit/badges.png).

NE GOSTERIR: dokuz rozetin gorseli, oyundaki haliyle. Rozet gorseli =
kitteki MADALYA CERCEVESI (badge_frame_normal, 9-slice) + simge ailesinden
bir glif. Yeni bir gorsel dili ACILMADI.

Sayfadaki cerceve Unity'nin Image.Type.Sliced davranisiyla cizilir
(render_ui_kit_proof.nine_slice), yani sayfada gorulen sey oyunda
gorulecek sey.

================================================================
2.3'TE DUZELTILEN DORT SEY (docs/STATUS.md 2.3 madde 2)
================================================================
1. "Tum Tepkimeler" ile "Ansiklopedi Kurdu" AYNI defter glifini
   kullaniyordu; yan yana ayirt edilemiyorlardi. Defter ansiklopediye
   kaldi, tepkime kendi glifini aldi (iki kure arasinda ok).
2. Seri rozetlerinin glifi su damlasi gibi okunuyordu; artik altinda
   BEK BORUSU olan bir Bunsen alevi.
3. 7 / 30 / 100 gun kademeleri birbirinin aynisiydi; artik BRONZ /
   GUMUS / ALTIN cerceveyle ayrisiyor (ayni madalya, farkli malzeme).
4. Glifler cerceveye gore kucuk kaliyordu; BADGE_SCALE ile buyutuldu.

================================================================
ADLAR SOZLUKTEN OKUNUR — ASCII KOPYA YOK
================================================================
Tablo eskiden adlari BURADA, elle ve ASCII olarak tutuyordu
("Ilk Sentez", "Kazasiz Bolum", "Gunluk Bulmaca"). Oyun sozlukte dogru
Turkce yaziyordu, kanit sayfasi yaziyormus gibi gorunmuyordu: iki
kaynak sessizce ayrismisti. Artik ad `Assets/Data/Localization/tr.json`
icinden ANAHTARLA okunuyor; sozluge dokunan tur kanit sayfasini da
guncellemis olur, eksik anahtar ise hata verir.

AD FONTU OXANIUM, Orbitron DEGIL: Orbitron'un ne TTF'inde ne de SDF
atlasinda Turkce harf var (olculdu — I-noktali, i-noktasiz, s/g
cengelli, u/o umlaut, c cengelli: Orbitron SDF'te 12'sinin HICBIRI yok,
Oxanium SDF'te hepsi var). Baslik Orbitron kalabilir, cunku metni
ASCII; rozet adlari kalamaz.

Oyundaki gorunurluk kurali bu sayfadan FARKLI: burasi bir tasarim
belgesi, oyun ekrani degil. Sayfa dokuzunu de gosterir; oyun yalnizca
KAZANILABILIR olanlari gosterir (ayrinti: docs/DESIGN_TOKENS.md 14.3).

Kullanim (proje kokunden):
    python Tools/generate_ui_kit.py         (cerceveler)
    python Tools/generate_icons_family.py   (glifler)
    python Tools/render_badge_proof.py
"""
import json
import os
import re
import sys

from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from generate_icons_family import PAL, ROOT, BADGE_OUT  # noqa: E402
from render_ui_kit_proof import font, nine_slice, DOCS, BG  # noqa: E402

KIT_C = os.path.join(ROOT, "Tools", "ui-kit", "C")
SOZLUK = os.path.join(ROOT, "Assets", "Data", "Localization", "tr.json")

# Rozet cercevesi: varsayilan madalya, kademeli olanlarda malzeme.
CERCEVE = {
    None: "badge_frame_normal",
    "bronze": "metal_frame_bronze",
    "silver": "metal_frame_silver",
    "gold": "metal_frame_gold",
}

# (anahtar, glif, bugun kazanilabilir mi, kosul / faz, malzeme)
# Tablo Assets/Scripts/Progression/BadgeTable.cs ile AYNI sirada.
# Ad YOK: sozlukten anahtarla okunuyor.
BADGES = [
    ("badge.first_synthesis", "flask", True, "ilk birlesme", None),
    ("badge.all_reactions", "reaction", True, "21 / 21 tarif kesfi", None),
    ("badge.flawless_level", "shield", True, "kazasiz bitirilen bolum", None),
    ("badge.three_stars", "star_full", True, "bir bolumde uc yildiz", None),
    ("badge.streak_7", "flame", False, "Faz 3 — 7 gun", "bronze"),
    ("badge.streak_30", "flame", False, "Faz 3 — 30 gun", "silver"),
    ("badge.streak_100", "flame", False, "Faz 3 — 100 gun", "gold"),
    ("badge.daily_puzzle_10", "calendar", False, "Faz 3 — gunluk bulmaca", None),
    ("badge.encyclopedia", "book", False, "Faz 4 — kart okuma", None),
]

BADGE = 160          # cerceve olcusu (oyundaki kullanim)
GLYPH = 96           # glif olcusu cerceve icinde
COL_W = 300
ROW_H = 268
PAD = 56
COLS = 3


def adlar():
    """Rozet adlari sozlukten (tek kaynak). Eksik anahtar HATADIR."""
    s = open(SOZLUK, encoding="utf-8").read()
    tablo = {}
    for e in json.loads(s)["entries"]:
        tablo[e["key"]] = e["value"]

    eksik = [k for k, _, _, _, _ in BADGES if k not in tablo]
    if eksik:
        raise SystemExit("sozlukte olmayan rozet anahtari: %s" % ", ".join(eksik))

    # Zengin metin etiketi beklenmiyor; biri girerse sayfada ham gorunur.
    return {k: re.sub(r"<[^<>]{1,32}>", "", tablo[k]) for k, _, _, _, _ in BADGES}


def zemin(w, h):
    """Oyunun gercek arka plani: okunurluk gercek zeminde degerlendirilsin."""
    bg = Image.open(BG).convert("RGBA")
    oran = max(w / bg.width, h / bg.height)
    bg = bg.resize((int(bg.width * oran) + 1, int(bg.height * oran) + 1), Image.LANCZOS)
    bg = bg.crop((0, 0, w, h))
    karart = Image.new("RGBA", (w, h), (0, 0, 0, 110))
    return Image.alpha_composite(bg, karart)


def rozet(glif_ad, kazanilmis, malzeme):
    """Cerceve + glif. Cerceve 9-slice, glif ortalanir."""
    kare = Image.new("RGBA", (BADGE, BADGE), (0, 0, 0, 0))

    yol = os.path.join(KIT_C, CERCEVE[malzeme] + ".png")
    frame = Image.open(yol).convert("RGBA")
    pay = max(2, int(min(frame.size) * 0.22))
    kare.alpha_composite(nine_slice(frame, [pay] * 4, BADGE, BADGE))

    durum = "normal" if kazanilmis else "disabled"
    yol = os.path.join(BADGE_OUT, "badge_%s_%s_384.png" % (glif_ad, durum))
    glif = Image.open(yol).convert("RGBA").resize((GLYPH, GLYPH), Image.LANCZOS)
    kare.alpha_composite(glif, ((BADGE - GLYPH) // 2, (BADGE - GLYPH) // 2))

    if not kazanilmis:
        # Kilitli rozet SOLUK: cerceve de sonuyor, yalnizca glif degil.
        sol = Image.new("RGBA", (BADGE, BADGE), (0, 0, 0, 0))
        sol.alpha_composite(kare)
        alpha = sol.getchannel("A").point(lambda v: int(v * 0.45))
        sol.putalpha(alpha)
        return sol

    return kare


def main():
    os.makedirs(DOCS, exist_ok=True)
    ad_tablo = adlar()

    satir = (len(BADGES) + COLS - 1) // COLS

    baslik = font("Orbitron-Bold.ttf", 40)        # metni ASCII
    altbaslik = font("Oxanium-Medium.ttf", 24)
    ad_f = font("Oxanium-SemiBold.ttf", 24)       # Turkce harf GEREKLI
    not_f = font("Oxanium-Regular.ttf", 20)

    basliklar = [
        (baslik, "NEXUM — ROZETLER (2.3)", "textPrimary"),
        (altbaslik, "Cerceve: kit madalya cercevesi (badge_frame_normal, 9-slice); "
                    "kademeli rozetlerde bronz / gumus / altin malzeme.", "textSecondary"),
        (altbaslik, "Glif: simge ailesi, ayni cizgi kalinligi; her glif tuvalin "
                    "%78'ini dolduracak sekilde OLCULEREK buyutuldu.", "textSecondary"),
        (altbaslik, "Adlar sozlukten (tr.json) okundu — bu sayfada ASCII kopya yok. "
                    "Solmus olanlar oyunda GIZLI; bu sayfa tasarim belgesi.", "textSecondary"),
    ]

    # SAYFA GENISLIGI OLCULUR: daha once 1240 sabitti ve uzayan baslik
    # satiri sessizce kenardan tasiyordu (kirpilan metin kanit degildir).
    olcer = ImageDraw.Draw(Image.new("RGBA", (8, 8)))
    gerek = max(olcer.textbbox((0, 0), m, font=f)[2] for f, m, _ in basliklar)
    w = max(PAD * 2 + COLS * COL_W, int(gerek) + PAD * 2)
    izgara_sol = (w - COLS * COL_W) // 2
    h = PAD * 2 + 176 + satir * ROW_H + 150

    sayfa = zemin(w, h)
    d = ImageDraw.Draw(sayfa)

    y = PAD
    for f, metin, rol in basliklar:
        d.text((PAD, y), metin, font=f, fill=PAL[rol] + (255,))
        y += 54 if f is baslik else 32

    for i, (key, glif, acik, kosul, malzeme) in enumerate(BADGES):
        cx = izgara_sol + (i % COLS) * COL_W + COL_W // 2
        cy = PAD + 176 + (i // COLS) * ROW_H

        sayfa.alpha_composite(rozet(glif, acik, malzeme), (cx - BADGE // 2, cy))

        ad = ad_tablo[key]
        renk = PAL["textPrimary"] if acik else PAL["textMuted"]
        kutu = d.textbbox((0, 0), ad, font=ad_f)
        d.text((cx - (kutu[2] - kutu[0]) // 2, cy + BADGE + 12), ad,
               font=ad_f, fill=renk + (255,))

        kutu = d.textbbox((0, 0), kosul, font=not_f)
        d.text((cx - (kutu[2] - kutu[0]) // 2, cy + BADGE + 46), kosul,
               font=not_f, fill=PAL["textSecondary" if acik else "textMuted"] + (255,))

        gorunurluk = "oyunda: gorunur" if acik else "oyunda: GIZLI"
        kutu = d.textbbox((0, 0), gorunurluk, font=not_f)
        d.text((cx - (kutu[2] - kutu[0]) // 2, cy + BADGE + 72), gorunurluk,
               font=not_f, fill=PAL["success" if acik else "textMuted"] + (255,))

    # --- MALZEME MERDIVENI: ayni cerceve, dort malzeme, tam parlaklikta.
    # Kademeli rozetler sayfada SOLUK ciziliyor (bugun kazanilamazlar) ve
    # solgunlukta bronz ile gumusu ayirt etmek zor; malzeme karari bu
    # seritte, kazanilmis parlaklikta gosteriliyor.
    my = PAD + 176 + satir * ROW_H + 10
    d.text((PAD, my), "MALZEME MERDIVENI — rutbe cercevesi ve seri kademesi "
                      "ayni aileyi kullanir", font=altbaslik,
           fill=PAL["textPrimary"] + (255,))

    merdiven = [("bronze", "bronz"), ("silver", "gumus"),
                ("gold", "altin"), (None, "madalya")]
    mb = 104
    for i, (malzeme, ad) in enumerate(merdiven):
        mx = PAD + i * (mb + 72)
        yol = os.path.join(KIT_C, (CERCEVE[malzeme] if malzeme else
                                   "metal_frame_gold_plus") + ".png")
        if malzeme is None:
            ad = "altin+ (Nobel)"
        fr = Image.open(yol).convert("RGBA")
        pay = max(2, int(min(fr.size) * 0.22))
        sayfa.alpha_composite(nine_slice(fr, [pay] * 4, mb, mb), (mx, my + 40))
        d.text((mx, my + 40 + mb + 8), ad, font=not_f,
               fill=PAL["textSecondary"] + (255,))

    cikti = os.path.join(DOCS, "badges.png")
    sayfa.convert("RGB").save(cikti)
    print("rozet kanit sayfasi -> %s (%dx%d)" % (cikti, w, h))
    for key, glif, acik, _, malzeme in BADGES:
        print("  %-26s %-9s %-7s %s" % (ad_tablo[key], glif,
                                        malzeme or "madalya",
                                        "kazanilabilir" if acik else "gizli"))


if __name__ == "__main__":
    main()
