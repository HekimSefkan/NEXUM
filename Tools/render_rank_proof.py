# -*- coding: utf-8 -*-
"""NEXUM rutbe cercevesi kanit sayfasi (docs/ui-kit/rank_frames.png).

NE GOSTERIR: yedi rutbenin kimlik kartindaki cercevesi, oyundaki
haliyle. Cerceve = kit malzeme cercevesi (metal_frame_*, 9-slice),
icinde avatar. Yeni bir gorsel dili ACILMADI.

================================================================
ESLEME ONAYLANDI (7 Aralik 2026)
================================================================
2 bronz / 2 gumus / 2 altin / 1 altin+. Gerekce olculur, secilmez:
bugunku icerigin tamamini bitiren oyuncu 5. rutbede (Kimyager) kaliyor
(RankTableTests tavan olcumu). 3/3/1 bolusumde altin 7. rutbeye duser
ve HICBIR oyuncu altin cerceveyi goremezdi. Ayrinti:
docs/DESIGN_TOKENS.md 14.1.

================================================================
TABLO KODDAN OKUNUR — ELLE KOPYA YOK
================================================================
Rutbe adlari, esikler ve malzemeler Assets/Scripts/Progression/
ProgressionTable.cs ile Assets/Data/Localization/tr.json icinden
okunuyor. Kanit sayfasi ile oyun ayrisamaz: tabloya dokunan tur bu
sayfayi da gunceller, eksik anahtar HATA verir.

AD FONTU OXANIUM: Orbitron'un ne TTF'inde ne de SDF atlasinda Turkce
harf var ("Bas Kimyager", "Arastirmaci" yanlis cizilirdi).

Kullanim (proje kokunden):
    python Tools/generate_ui_kit.py       (malzeme cerceveleri)
    python Tools/render_rank_proof.py
"""
import json
import os
import re
import sys

from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from generate_icons_family import PAL, ROOT  # noqa: E402
from render_ui_kit_proof import font, nine_slice, DOCS, BG  # noqa: E402

KIT_C = os.path.join(ROOT, "Tools", "ui-kit", "C")
SOZLUK = os.path.join(ROOT, "Assets", "Data", "Localization", "tr.json")
TABLO = os.path.join(ROOT, "Assets", "Scripts", "Progression", "ProgressionTable.cs")
AVATAR = os.path.join(ROOT, "Assets", "Art", "Avatars", "Marie_Curie.png")

# Oyundaki olculer (ProfileBuilder): cerceve 345, avatar 285.
FRAME = 200
AVATAR_W = int(FRAME * 285.0 / 345.0)
COL_W = 300
ROW_H = 330
PAD = 56
COLS = 4


def sozluk():
    s = open(SOZLUK, encoding="utf-8").read()
    return {e["key"]: e["value"] for e in json.loads(s)["entries"]}


def rutbeler():
    """ProgressionTable.Ranks satirlari: (ad anahtari, esik, malzeme)."""
    kaynak = open(TABLO, encoding="utf-8").read()

    sabitler = dict(re.findall(
        r'public const string Material(\w+)\s*=\s*"([^"]+)"', kaynak))
    anahtarlar = dict(re.findall(
        r'public const string (Rank\d)\s*=\s*"([^"]+)"',
        open(os.path.join(ROOT, "Assets", "Scripts", "Localization",
                          "CodeStrings.cs"), encoding="utf-8").read()))

    satirlar = re.findall(
        r'new Rank\(CodeStrings\.(Rank\d),\s*(\d+),\s*Material(\w+)\)', kaynak)
    if len(satirlar) != 7:
        raise SystemExit("ProgressionTable.Ranks okunamadi (%d satir)" % len(satirlar))

    out = []
    for sabit, esik, malzeme in satirlar:
        if sabit not in anahtarlar:
            raise SystemExit("CodeStrings'te yok: " + sabit)
        if malzeme not in sabitler:
            raise SystemExit("ProgressionTable'da malzeme sabiti yok: " + malzeme)
        out.append((anahtarlar[sabit], int(esik), sabitler[malzeme]))
    return out


def zemin(w, h):
    bg = Image.open(BG).convert("RGBA")
    oran = max(w / bg.width, h / bg.height)
    bg = bg.resize((int(bg.width * oran) + 1, int(bg.height * oran) + 1), Image.LANCZOS)
    bg = bg.crop((0, 0, w, h))
    return Image.alpha_composite(bg, Image.new("RGBA", (w, h), (0, 0, 0, 110)))


def cerceveli_avatar(malzeme):
    """Cerceve ONCE, avatar USTUNE — oyundaki katman sirasi bu.

    ProfileBuilder cerceveyi avatarin ARKASINA aliyor (RankFrame 345,
    avatar 285): cercevenin boyali merkezi gorunmez, yalnizca 30
    birimlik kenar halkasi gorunur. Avatari once cizmek kaniti yalan
    yapardi — 2.3'te bir kez oyle cizildi ve sayfada bos kareler cikti.
    """
    kare = Image.new("RGBA", (FRAME, FRAME), (0, 0, 0, 0))

    yol = os.path.join(KIT_C, "metal_frame_%s.png" % malzeme)
    if not os.path.exists(yol):
        raise SystemExit("kit cercevesi yok: " + yol)
    frame = Image.open(yol).convert("RGBA")
    kenar = max(2, int(min(frame.size) * 0.22))
    kare.alpha_composite(nine_slice(frame, [kenar] * 4, FRAME, FRAME))

    av = Image.open(AVATAR).convert("RGBA").resize((AVATAR_W, AVATAR_W), Image.LANCZOS)
    pay = (FRAME - AVATAR_W) // 2
    kare.alpha_composite(av, (pay, pay))
    return kare


def kenar_luminansi(malzeme):
    """Cercevenin kenar seridindeki ortalama luminans (0-255)."""
    im = Image.open(os.path.join(KIT_C, "metal_frame_%s.png" % malzeme)).convert("RGBA")
    w, h = im.size
    px = im.load()
    ornek = [px[w // 2, y] for y in range(4, 12)]
    ornek = [p for p in ornek if p[3] > 200]
    if not ornek:
        raise SystemExit("kenar okunamadi: " + malzeme)
    r = sum(p[0] for p in ornek) / len(ornek)
    g = sum(p[1] for p in ornek) / len(ornek)
    b = sum(p[2] for p in ornek) / len(ornek)
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def merdiven_kontrol():
    """MERDIVEN ARTAN OLMALI — goz karari degil, olcum.

    Rutbe yukseldikce cerceve daha parlak okunmali. 2.3'te gold_plus
    kitin "selected" durumundan geliyordu ve o durum kenari camgobegine
    karistirdigi icin EN UST rutbe bir altindakinden sonuk cikiyordu.
    Bu kontrol o hatanin geri gelmesini engeller.
    """
    sira = ["bronze", "silver", "gold", "gold_plus"]
    degerler = [(m, kenar_luminansi(m)) for m in sira]
    for m, l in degerler:
        print("  kenar luminansi %-10s %5.1f" % (m, l))

    for (a, la), (b, lb) in zip(degerler, degerler[1:]):
        if lb <= la:
            raise SystemExit("MERDIVEN BOZUK: %s (%.1f) >= %s (%.1f)" % (a, la, b, lb))
    return degerler


def main():
    os.makedirs(DOCS, exist_ok=True)
    merdiven_kontrol()
    s = sozluk()
    tablo = rutbeler()

    baslik = font("Orbitron-Bold.ttf", 40)
    altbaslik = font("Oxanium-Medium.ttf", 24)
    ad_f = font("Oxanium-SemiBold.ttf", 26)
    not_f = font("Oxanium-Regular.ttf", 20)

    basliklar = [
        (baslik, "NEXUM — RUTBE CERCEVELERI (2.3)", "textPrimary"),
        (altbaslik, "Kimlik kartindaki avatarin arkasindaki malzeme rutbeden "
                    "gelir. Cerceveler kit uretecinden (metal_frame_*, 9-slice).",
         "textSecondary"),
        (altbaslik, "Esleme ONAYLANDI (7 Aralik 2026): 2 bronz / 2 gumus / 2 altin / "
                    "1 altin+. Bugunku icerigin tavani 5. rutbe, yani altin ULASILABILIR.",
         "textSecondary"),
        (altbaslik, "Tablo koddan okundu (ProgressionTable.Ranks + tr.json); "
                    "bu sayfada elle yazilmis ad, esik ya da malzeme yok.",
         "textSecondary"),
    ]

    satir = (len(tablo) + COLS - 1) // COLS
    olcer = ImageDraw.Draw(Image.new("RGBA", (8, 8)))
    gerek = max(olcer.textbbox((0, 0), m, font=f)[2] for f, m, _ in basliklar)
    w = max(PAD * 2 + COLS * COL_W, int(gerek) + PAD * 2)
    izgara_sol = (w - COLS * COL_W) // 2
    h = PAD * 2 + 176 + satir * ROW_H + 60

    sayfa = zemin(w, h)
    d = ImageDraw.Draw(sayfa)

    y = PAD
    for f, metin, rol in basliklar:
        d.text((PAD, y), metin, font=f, fill=PAL[rol] + (255,))
        y += 54 if f is baslik else 32

    for i, (key, esik, malzeme) in enumerate(tablo):
        cx = izgara_sol + (i % COLS) * COL_W + COL_W // 2
        cy = PAD + 176 + (i // COLS) * ROW_H

        sayfa.alpha_composite(cerceveli_avatar(malzeme), (cx - FRAME // 2, cy))

        if key not in s:
            raise SystemExit("sozlukte olmayan rutbe anahtari: " + key)
        ad = re.sub(r"<[^<>]{1,32}>", "", s[key])

        for metin, f, rol, dy in (
                (ad, ad_f, "textPrimary", 14),
                ("%d XP" % esik, not_f, "textSecondary", 50),
                (malzeme, not_f, "primaryBright", 76)):
            kutu = d.textbbox((0, 0), metin, font=f)
            d.text((cx - (kutu[2] - kutu[0]) // 2, cy + FRAME + dy), metin,
                   font=f, fill=PAL[rol] + (255,))

    cikti = os.path.join(DOCS, "rank_frames.png")
    sayfa.convert("RGB").save(cikti)
    print("yazildi: %s (%dx%d, %d rutbe)" % (cikti, w, h, len(tablo)))


if __name__ == "__main__":
    main()
