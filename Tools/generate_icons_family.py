# -*- coding: utf-8 -*-
"""NEXUM simge ailesi — tek ureteç, Metal kiti dili.

NEDEN: geri tusu, duraklat (II), kapatma (X) ve ipucu birbirinden kopuktu;
bazilari Unity'nin yerlesik gorseliydi. Ayni cizgi kalinligi, ayni kose
geometrisi, ayni malzeme tek bir yerden gelsin.

TASARIM KURALI
- Kimya temasi SIMGENIN KENDISINDE degil CERCEVESINDE yasar: yuvarlak metal
  pano + ince olcu izgarasi. Glif sade ve okunakli kalir.
- Dort durum: normal / pressed / disabled / selected.
- Sabit kare, 9-slice DEGIL. Uc cozunurluk.
- Renk uydurulmaz: palet Assets/Data/Theme/NexumTheme.asset'ten okunur.

CIKTI
    Tools/ui-kit/icons/icon_<ad>_<durum>_<boy>.png
    manifest.json icindeki "simgeler" bolumu

Kullanim (proje kokunden):
    python Tools/generate_icons_family.py
"""
import json
import math
import os
import re

from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Tools", "ui-kit", "icons")
THEME = os.path.join(ROOT, "Assets", "Data", "Theme", "NexumTheme.asset")
MANIFEST = os.path.join(ROOT, "Tools", "ui-kit", "manifest.json")

SS = 4                      # superornekleme
CLEAR = (0, 0, 0, 0)
SIZES = [96, 144, 192]      # dokunma hedefi 144; ustu ve alti da uretilir

# Ansiklopedi bilesik cemberi AYNI cerceveden cikar: ayni cizgi kalinligi,
# ayni metal, ayni olcu izgarasi — yalnizca glif yoktur. Kit klasorune
# yazilir, cunku kullanimi simge degil YUZEY (250 birim kart).
KIT = os.path.join(ROOT, "Tools", "ui-kit", "C")
CEMBER_BOY = 512


THEME_CS = os.path.join(ROOT, "Assets", "Scripts", "Theme", "NexumTheme.cs")


def load_palette():
    """Palet asset'ten okunur; asset'te OLMAYAN rol icin kod varsayilani.

    Bir rol koda sonradan eklendiginde (ornek: textMuted) Unity alani
    varsayilaniyla dolduruyor ama YAML'da satir OLUSMUYOR. Ureteç yalnizca
    YAML'a bakarsa o rol yokmus gibi davranir.
    """
    s = open(THEME, encoding="utf-8").read()
    pal = {}
    blok = s[s.find("palette:"):s.find("typography:")]
    for m in re.finditer(r"(\w+): \{r: ([\d.e-]+), g: ([\d.e-]+), b: ([\d.e-]+), a: ([\d.e-]+)\}", blok):
        pal[m.group(1)] = tuple(int(round(float(x) * 255)) for x in m.groups()[1:4])

    kod = open(THEME_CS, encoding="utf-8").read()
    for m in re.finditer(r'public Color (\w+) = Hex\("#([0-9A-Fa-f]{6})"\)', kod):
        ad, hx = m.group(1), m.group(2)
        if ad in pal:
            continue
        pal[ad] = tuple(int(hx[i:i + 2], 16) for i in (0, 2, 4))
        print("palet: %s asset'te yok, kod varsayilani #%s kullanildi" % (ad, hx.upper()))

    return pal


PAL = load_palette()


def mix(c1, c2, t):
    return tuple(int(round(a + (b - a) * t)) for a, b in zip(c1, c2))


# --------------------------------------------------------------- durumlar
# Tek yerden: cerceve parlakligi, glif rengi, hale.
STATES = {
    "normal":   dict(frame=1.00, glyph="textPrimary", glow=0.00, fill=0.00),
    "pressed":  dict(frame=1.18, glyph="textPrimary", glow=0.35, fill=0.14),
    "disabled": dict(frame=0.55, glyph="textMuted",   glow=0.00, fill=0.00),
    "selected": dict(frame=1.10, glyph="textPrimary", glow=0.55, fill=0.10),
}


def disk(size, inset=0):
    m = Image.new("L", (size, size), 0)
    ImageDraw.Draw(m).ellipse([inset, inset, size - 1 - inset, size - 1 - inset], fill=255)
    return m


def halka(size, kalinlik, inset=0):
    dis = disk(size, inset)
    ic = disk(size, inset + kalinlik)
    return Image.composite(Image.new("L", (size, size), 0), dis, ic)


def izgara(size, adim, kalinlik):
    """Cerceve icindeki ince olcu izgarasi — kimya/laboratuvar imzasi."""
    m = Image.new("L", (size, size), 0)
    d = ImageDraw.Draw(m)
    for x in range(0, size, adim):
        d.line([(x, 0), (x, size)], fill=255, width=kalinlik)
    for y in range(0, size, adim):
        d.line([(0, y), (size, y)], fill=255, width=kalinlik)
    return m


# ----------------------------------------------------------------- glifler
# Hepsi AYNI cizgi kalinligi (kal) ve ayni uc geometrisi ile cizilir.

def g_geri(d, S, kal, c):
    cx, cy = S * 0.54, S * 0.5
    r = S * 0.17
    d.line([(cx + r, cy), (cx - r, cy)], fill=c, width=kal)
    d.line([(cx - r, cy), (cx - r + r * 0.62, cy - r * 0.62)], fill=c, width=kal)
    d.line([(cx - r, cy), (cx - r + r * 0.62, cy + r * 0.62)], fill=c, width=kal)


def g_ileri(d, S, kal, c):
    cx, cy = S * 0.46, S * 0.5
    r = S * 0.17
    d.line([(cx - r, cy), (cx + r, cy)], fill=c, width=kal)
    d.line([(cx + r, cy), (cx + r - r * 0.62, cy - r * 0.62)], fill=c, width=kal)
    d.line([(cx + r, cy), (cx + r - r * 0.62, cy + r * 0.62)], fill=c, width=kal)


def g_duraklat(d, S, kal, c):
    cx, cy = S * 0.5, S * 0.5
    h = S * 0.16
    ara = S * 0.075
    d.line([(cx - ara, cy - h), (cx - ara, cy + h)], fill=c, width=kal)
    d.line([(cx + ara, cy - h), (cx + ara, cy + h)], fill=c, width=kal)


def g_kapat(d, S, kal, c):
    cx, cy = S * 0.5, S * 0.5
    r = S * 0.15
    d.line([(cx - r, cy - r), (cx + r, cy + r)], fill=c, width=kal)
    d.line([(cx - r, cy + r), (cx + r, cy - r)], fill=c, width=kal)


def g_onay(d, S, kal, c):
    cx, cy = S * 0.5, S * 0.52
    d.line([(cx - S * 0.16, cy), (cx - S * 0.04, cy + S * 0.12)], fill=c, width=kal)
    d.line([(cx - S * 0.04, cy + S * 0.12), (cx + S * 0.17, cy - S * 0.14)], fill=c, width=kal)


def g_ipucu(d, S, kal, c):
    """Ampul: kure + taban cizgileri. Kimya degil, evrensel 'ipucu'."""
    cx, cy = S * 0.5, S * 0.43
    r = S * 0.155
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=c, width=kal)
    # Ampulun boynu + iki tabani: cizgiler kurenin genisligini asmaz
    d.line([(cx - r * 0.45, cy + r * 0.92), (cx - r * 0.45, cy + r * 1.35)], fill=c, width=kal)
    d.line([(cx + r * 0.45, cy + r * 0.92), (cx + r * 0.45, cy + r * 1.35)], fill=c, width=kal)
    for i in range(2):
        y = cy + r * (1.55 + i * 0.52)
        d.line([(cx - r * 0.5, y), (cx + r * 0.5, y)], fill=c, width=kal)


def g_ses_acik(d, S, kal, c):
    cx, cy = S * 0.44, S * 0.5
    g = S * 0.09
    d.polygon([(cx - g, cy - g * 0.55), (cx - g * 0.25, cy - g * 0.55),
               (cx + g * 0.6, cy - g * 1.35), (cx + g * 0.6, cy + g * 1.35),
               (cx - g * 0.25, cy + g * 0.55), (cx - g, cy + g * 0.55)], outline=c, width=kal)
    for i, r in enumerate((S * 0.10, S * 0.155)):
        d.arc([cx + S * 0.07 - r, cy - r, cx + S * 0.07 + r, cy + r], -55, 55, fill=c, width=kal)


def g_ses_kapali(d, S, kal, c):
    cx, cy = S * 0.46, S * 0.5
    g = S * 0.09
    d.polygon([(cx - g, cy - g * 0.55), (cx - g * 0.25, cy - g * 0.55),
               (cx + g * 0.6, cy - g * 1.35), (cx + g * 0.6, cy + g * 1.35),
               (cx - g * 0.25, cy + g * 0.55), (cx - g, cy + g * 0.55)], outline=c, width=kal)
    x0, y0 = cx + S * 0.10, cy - S * 0.07
    d.line([(x0, y0), (x0 + S * 0.14, y0 + S * 0.14)], fill=c, width=kal)
    d.line([(x0, y0 + S * 0.14), (x0 + S * 0.14, y0)], fill=c, width=kal)


def g_ayarlar(d, S, kal, c):
    """Disli: kimya degil arayuz simgesi, cerceveyle temaya baglaniyor."""
    cx, cy = S * 0.5, S * 0.5
    r1, r2 = S * 0.095, S * 0.165
    d.ellipse([cx - r1, cy - r1, cx + r1, cy + r1], outline=c, width=kal)
    for i in range(8):
        a = math.radians(i * 45)
        d.line([(cx + math.cos(a) * r1 * 1.25, cy + math.sin(a) * r1 * 1.25),
                (cx + math.cos(a) * r2, cy + math.sin(a) * r2)], fill=c, width=kal)


def g_kisi(d, S, kal, c):
    cx = S * 0.5
    r = S * 0.072
    d.ellipse([cx - r, S * 0.36 - r, cx + r, S * 0.36 + r], outline=c, width=kal)
    d.arc([cx - S * 0.15, S * 0.47, cx + S * 0.15, S * 0.70], 180, 360, fill=c, width=kal)


def g_bilgi(d, S, kal, c):
    cx = S * 0.5
    d.ellipse([cx - kal * 0.7, S * 0.35, cx + kal * 0.7, S * 0.35 + kal * 1.4], fill=c)
    d.line([(cx, S * 0.44), (cx, S * 0.64)], fill=c, width=kal)


def g_kilit(d, S, kal, c):
    cx, cy = S * 0.5, S * 0.56
    w, h = S * 0.13, S * 0.10
    d.rectangle([cx - w, cy - h, cx + w, cy + h * 1.5], outline=c, width=kal)
    d.arc([cx - w * 0.68, cy - h * 2.6, cx + w * 0.68, cy + h * 0.2], 180, 360, fill=c, width=kal)


def g_yildiz_dolu(d, S, kal, c):
    d.polygon(_yildiz(S, 1.0), fill=c)


def g_yildiz_bos(d, S, kal, c):
    """Dolu yildiz eksi ic yildiz = temiz halka.

    PIL'in polygon(outline=...) secenegi yildiz gibi ickin kosesi olan bir
    yolda ic kenarlari da ciziyor ve glif bozuluyordu.
    """
    d.polygon(_yildiz(S, 1.0), fill=c)
    d.polygon(_yildiz(S, 1.0 - kal * 2.3 / (S * 0.175)), fill=(0, 0, 0, 0))


def _yildiz(S, olcek=1.0):
    cx, cy = S * 0.5, S * 0.52
    R, r = S * 0.175 * olcek, S * 0.088 * olcek
    p = []
    for i in range(10):
        a = math.radians(-90 + i * 36)
        rad = R if i % 2 == 0 else r
        p.append((cx + math.cos(a) * rad, cy + math.sin(a) * rad))
    return p


ICONS = {
    "back": g_geri,
    "forward": g_ileri,
    "pause": g_duraklat,
    "close": g_kapat,
    "confirm": g_onay,
    "hint": g_ipucu,
    "sound_on": g_ses_acik,
    "sound_off": g_ses_kapali,
    "settings": g_ayarlar,
    "person": g_kisi,
    "info": g_bilgi,
    "lock": g_kilit,
    "star_full": g_yildiz_dolu,
    "star_empty": g_yildiz_bos,
}


# ---------------------------------------------------------- rozet glifleri
# Rozet gorseli = kitteki MADALYA CERCEVESI (badge_frame_normal) + buradan
# bir glif. Yeni bir gorsel dili ACILMAZ: ayni cizgi kalinligi (kal), ayni
# uc geometrisi, ayni olcek (yaricap ~0.175*S) simge ailesiyle birebir.
#
# Glif CERCEVESIZ uretilir: cerceve 9-slice sprite olarak Unity'de altina
# konur, yani glifin kendi panosu olmaz (ikinci bir cerceve iki kat kenarlik
# demekti).

def g_balon(d, S, kal, c):
    """Erlenmayer: 'ilk sentez'. Kimyanin en tanidik kabi."""
    cx, cy = S * 0.5, S * 0.52
    bw, bh = S * 0.165, S * 0.15
    boyun = S * 0.055
    ust = cy - bh
    # boyun
    d.line([(cx - boyun, ust), (cx - boyun, ust - S * 0.075)], fill=c, width=kal)
    d.line([(cx + boyun, ust), (cx + boyun, ust - S * 0.075)], fill=c, width=kal)
    d.line([(cx - boyun * 1.5, ust - S * 0.075), (cx + boyun * 1.5, ust - S * 0.075)],
           fill=c, width=kal)
    # govde: iki yan duvar + taban
    d.line([(cx - boyun, ust), (cx - bw, cy + bh)], fill=c, width=kal)
    d.line([(cx + boyun, ust), (cx + bw, cy + bh)], fill=c, width=kal)
    d.line([(cx - bw, cy + bh), (cx + bw, cy + bh)], fill=c, width=kal)
    # sivi yuzeyi
    d.line([(cx - bw * 0.72, cy + bh * 0.3), (cx + bw * 0.72, cy + bh * 0.3)],
           fill=c, width=kal)


def g_kitap(d, S, kal, c):
    """Defter: 'tum tepkimeler' ve 'ansiklopedi kurdu'.

    ACIK kitap denendi ve 96 birimde kutu gibi okundu (iki egik sayfa
    kenari ayni cizgi kalinliginda birlesiyor). Kapali defter + sirt +
    iki satir izi daha ayirt edilebilir.
    """
    cx, cy = S * 0.5, S * 0.5
    w, h = S * 0.145, S * 0.175
    d.rectangle([cx - w, cy - h, cx + w, cy + h], outline=c, width=kal)
    # sirt
    d.line([(cx - w * 0.42, cy - h), (cx - w * 0.42, cy + h)], fill=c, width=kal)
    # sayfa izleri
    for i in (-1, 1):
        y = cy + i * h * 0.34
        d.line([(cx - w * 0.1, y), (cx + w * 0.62, y)], fill=c, width=kal)


def g_kalkan(d, S, kal, c):
    """Kalkan: 'kazasiz bolum'. Icinde onay isareti YOK (iki glif bir arada
    cizgi yogunlugunu ikiye katliyordu, 96 birimde okunmuyor)."""
    cx, cy = S * 0.5, S * 0.5
    w, h = S * 0.145, S * 0.17
    d.line([(cx - w, cy - h * 0.75), (cx, cy - h)], fill=c, width=kal)
    d.line([(cx, cy - h), (cx + w, cy - h * 0.75)], fill=c, width=kal)
    d.line([(cx - w, cy - h * 0.75), (cx - w, cy + h * 0.1)], fill=c, width=kal)
    d.line([(cx + w, cy - h * 0.75), (cx + w, cy + h * 0.1)], fill=c, width=kal)
    d.line([(cx - w, cy + h * 0.1), (cx, cy + h)], fill=c, width=kal)
    d.line([(cx + w, cy + h * 0.1), (cx, cy + h)], fill=c, width=kal)


def g_alev(d, S, kal, c):
    """Bunsen beki: boru + bilezik + alev dili. Seri rozetleri (Faz 3).

    2.1'de govde TEK KAPALI YOL bir damlaydi ve kanit sayfasinda da
    "damla gibi okunuyor" diye isaretlendi (docs/STATUS.md 2.3 madde 2).
    Iki sey degisti:

      1. ALTINA BEK KONDU. Alevi alev yapan sey bicimi degil, altindaki
         bek: boru + bilezik + taban. Damlanin altinda bek olmaz.
      2. DIL DARALDI VE UZADI. Ilk denemede dil hala genis ve yuvarlakti
         (yari genislik 0.130, yukseklik/genislik orani 1,4) — bu oran
         bir damlanin orani. Simdi yari genislik 0.090 ve oran 2,2;
         tepe de saga kaciriliyor, cunku simetrik tepe mum alevi degil
         balon okutuyor.

    Simetrik ucgen denendi ve elendi (elmas/ok gibi okunuyordu); 2.1'deki
    eleme gecerli.
    """
    cx = S * 0.5

    # --- bek: boru (iki dikey cizgi) + bilezik + taban
    bg = S * 0.052                    # boru yari genisligi
    bust = S * 0.625                  # boru agzi
    balt = S * 0.775                  # taban
    d.line([(cx - bg, bust), (cx - bg, balt)], fill=c, width=kal)
    d.line([(cx + bg, bust), (cx + bg, balt)], fill=c, width=kal)
    # taban alevden GENIS: siluet "ayakli bek" desin, yoksa ince dil tek
    # basina mum ya da piyon okuyor (ilk olcumde %36 genislik).
    d.line([(cx - bg * 3.2, balt), (cx + bg * 3.2, balt)], fill=c, width=kal)
    # bilezik: boruyu alevden ayiran yatay cizgi
    d.line([(cx - bg * 1.9, bust), (cx + bg * 1.9, bust)], fill=c, width=kal)

    # --- alev dili: bek agzindan yukselen KAPALI yol
    noktalar = [
        (cx + S * 0.016, S * 0.205),     # uc (hafif saga kacik)
        (cx + S * 0.066, S * 0.310),
        (cx + S * 0.105, S * 0.425),     # sag omuz
        (cx + S * 0.086, S * 0.545),
        (cx + bg, bust),                 # bek agzi, sag
        (cx - bg, bust),                 # bek agzi, sol
        (cx - S * 0.086, S * 0.545),
        (cx - S * 0.100, S * 0.415),     # sol omuz
        (cx - S * 0.034, S * 0.290),
    ]
    d.line(noktalar + [noktalar[0]], fill=c, width=kal, joint="curve")


def g_tepkime(d, S, kal, c):
    """Tepkime: iki atomlu molekul -> bilesik. "Tum Tepkimeler" rozeti.

    2.1'de bu rozet "Ansiklopedi Kurdu" ile AYNI defter glifini
    kullaniyordu ve ikisi yan yana ayirt edilemiyordu
    (docs/STATUS.md 2.3 madde 2). Defter ansiklopediye kaldi; tepkime
    kendi glifini aldi.

    Neden duz bir ok DEGIL: duz ok simge ailesinde zaten var
    (icon_forward) ve "ileri" demek. Iki molekul arasindaki ok "A'dan B
    olustu" diyor — tarif defterinin kendi dili (ReactionText
    "A + B -> C").

    Neden SOLDA IKI, SAGDA BIR kure: ilk deneme iki esit kure + oktu ve
    yatay bir seride sikisiyordu (kapsama %76 x %27, yani kare rozette
    ince bir cizgi gibi duruyordu). Girdinin iki atomu dikeyde ayrilinca
    glif yukseklik kazandi ve "birlesme" anlami da gorsellesti.
    """
    cx, cy = S * 0.5, S * 0.5

    # --- sol: iki atomlu molekul (bagli iki kure, dikeyde ayrik)
    rk = S * 0.085
    sx = cx - S * 0.225
    uy, ay = cy - S * 0.115, cy + S * 0.115
    d.line([(sx, uy), (sx, ay)], fill=c, width=kal)           # bag
    for y in (uy, ay):
        d.ellipse([sx - rk, y - rk, sx + rk, y + rk], outline=c, width=kal)

    # --- sag: bilesik (tek, daha buyuk kure)
    rb = S * 0.125
    bx = cx + S * 0.215
    d.ellipse([bx - rb, cy - rb, bx + rb, cy + rb], outline=c, width=kal)

    # --- ok: iki molekulun arasinda kalir, ucu bilesige bakar
    sol = sx + rk + kal * 0.9
    sag = bx - rb - kal * 0.9
    d.line([(sol, cy), (sag, cy)], fill=c, width=kal)
    uc = (sag - sol) * 0.42
    d.line([(sag, cy), (sag - uc, cy - uc * 0.80)], fill=c, width=kal)
    d.line([(sag, cy), (sag - uc, cy + uc * 0.80)], fill=c, width=kal)


def g_takvim(d, S, kal, c):
    """Takvim: gunluk bulmaca (Faz 3)."""
    cx, cy = S * 0.5, S * 0.52
    w, h = S * 0.165, S * 0.145
    d.rectangle([cx - w, cy - h, cx + w, cy + h], outline=c, width=kal)
    d.line([(cx - w, cy - h * 0.42), (cx + w, cy - h * 0.42)], fill=c, width=kal)
    for yon in (-0.5, 0.5):
        x = cx + yon * w
        d.line([(x, cy - h - S * 0.045), (x, cy - h + S * 0.02)], fill=c, width=kal)


BADGE_GLYPHS = {
    "flask": g_balon,
    "book": g_kitap,
    "reaction": g_tepkime,
    "shield": g_kalkan,
    "flame": g_alev,
    "calendar": g_takvim,
    "star_full": g_yildiz_dolu,
}

# Rozet 160 birimde cizilir; 1440 genislikte 213 piksel, x1,5 = 320 ->
# 384 kaynak hem kuculterek cizdirir hem import kuralini (1,5 kat)
# kisitlamaz.
BADGE_SIZES = [384]

# GLIF OLCEGI (2.3) — TEK CARPAN DEGIL, GLIF BASINA OLCUM.
#
# Simge ailesinde glif yaricapi 0.175*S'tir, cunku orada glifin KENDI panosu
# var (yuvarlak metal cerceve + izgara) ve glif o panonun icinde durmak
# zorunda. Rozette cerceve AYRI bir sprite, yani tuval bastan sona glife
# ait; 0.175 orani orada gereksiz bir ic pay birakiyordu ve glif cercevenin
# kucuk bir lekesi gibi duruyordu (docs/STATUS.md 2.3 madde 2).
#
# ILK DENEME TEK CARPANDI (1.70) ve yetmedi: cizim alanini buyutmek her
# glifi ayni oranda buyutur, ama gliflerin KENDI doluluklari cok farkli.
# Olculdu — kitap tuvalin %50'sini, alev %89'unu kullaniyordu; yan yana
# duran iki rozetten biri otekinin yarisi kadar gorunuyordu. "Glifler
# buyutulsun" maddesi tek bir carpanla kapanmiyor.
#
# SIMDIKI KURAL: her glif, EN BUYUK KENARI tuvalin BADGE_FILL'i kadar
# olacak sekilde buyutulur. Olcek elle yazilmaz, olculur: glif bir kez
# cizilir, sinir kutusu okunur, olcek ondan hesaplanir ve glif o olcekle
# yeniden cizilir. Sonuc, dokuz rozetin ekranda AYNI agirlikta durmasi.
#
# Buyutme SEKLI DEGISTIRMEZ: ayni glif, S*olcek kenarli bir tuvale cizilip
# ORTASI kirpilir. Yeniden ornekleme yok; cizgi kalinligi da sekille
# birlikte buyudugu icin (kal = B*0.052) kalem/sekil orani simge ailesiyle
# AYNI kalir.
#
# BADGE_FILL neden 0.78: madalya cercevesinin ic alani kenarliktan sonra
# tuvalin ~%80'i. 0.78 glifi o alana oturtuyor ve hicbiri kenara degmiyor
# (uretec her glif icin kapsamayi basar, degen glif HATADIR).
BADGE_FILL = 0.78

# Olcum dongusunun ust siniri. Tek gecis yeter (olcek dogrusal), ikinci
# gecis yalnizca cizgi kalinliginin bbox'a kattigi payi duzeltir.
BADGE_FIT_PASSES = 2

BADGE_OUT = os.path.join(ROOT, "Tools", "ui-kit", "badges")

# Rozet durumu IKI tane: kazanilmis (parlak glif) ve kilitli (sonuk glif).
# Simge ailesinin durum tablosundan okunur, ikinci bir renk tanimlanmaz.
BADGE_STATES = ("normal", "disabled")


def _ciz(B, ad, durum):
    """Glifi B kenarli saydam bir tuvale cizer."""
    img = Image.new("RGBA", (B, B), CLEAR)
    kal = max(2, int(B * 0.052))
    BADGE_GLYPHS[ad](ImageDraw.Draw(img), B, kal, PAL[STATES[durum]["glyph"]] + (255,))
    return img


def _bbox_orani(img):
    """Glifin sinir kutusunun tuvale orani (genislik, yukseklik)."""
    kutu = img.getchannel("A").point(lambda v: 255 if v > 8 else 0).getbbox()
    if kutu is None:
        return 0.0, 0.0
    w, h = img.size
    return (kutu[2] - kutu[0]) / float(w), (kutu[3] - kutu[1]) / float(h)


def badge_glyph(size, ad, durum, dolum=None):
    """Cercevesiz glif: saydam zemin, simge ailesiyle ayni kalem/sekil orani.

    OLCEK OLCULUR, YAZILMAZ: glif once 1:1 cizilip sinir kutusu okunur,
    sonra "en buyuk kenar tuvalin `dolum` kadari olsun" diyen olcekle
    yeniden cizilir. Boylece dokuz glif ekranda ayni agirlikta durur.

    BUYUTME YONTEMI: glif S*olcek kenarli bir tuvale, S*olcek olcusuyle
    cizilir; sonra tuvalin ORTASINDAN S x S kirpilir. Araya yeniden
    ornekleme girmiyor (kirpma piksel kopyasidir) ve cizgi kalinligi
    olcekle buyudugu icin kalem/sekil orani bozulmaz.
    """
    if dolum is None:
        dolum = BADGE_FILL

    S = size * SS

    # 1:1 olcum -> olcek. Cizgi kalinligi bbox'a pay kattigi icin olcum
    # BADGE_FIT_PASSES kez yinelenir; ikinci gecis farki kapatiyor.
    olcek = 1.0
    for _ in range(BADGE_FIT_PASSES):
        gx, gy = _bbox_orani(_ciz(int(round(S * olcek)), ad, durum))
        enbuyuk = max(gx, gy)
        if enbuyuk <= 0:
            raise SystemExit("bos glif: %s" % ad)
        # Tuval olcek kati buyuduyunde glifin SON tuvaldeki orani
        # (bbox orani x olcek) olur; hedef dolum.
        olcek *= dolum / (enbuyuk * olcek)

    B = int(round(S * olcek))
    buyuk = _ciz(B, ad, durum)

    pay = (B - S) // 2
    if pay < 0:
        raise SystemExit("glif tuvali kuculdu: %s (olcek %.2f)" % (ad, olcek))
    img = buyuk.crop((pay, pay, pay + S, pay + S))
    return img.resize((size, size), Image.LANCZOS), olcek


def _kapsama(img):
    """Glifin tuvali ne kadar kullandigi: (genislik%, yukseklik%, kenara degdi mi)."""
    kutu = img.getchannel("A").point(lambda v: 255 if v > 8 else 0).getbbox()
    if kutu is None:
        return 0.0, 0.0, False
    w, h = img.size
    degdi = kutu[0] <= 0 or kutu[1] <= 0 or kutu[2] >= w or kutu[3] >= h
    return (kutu[2] - kutu[0]) / float(w), (kutu[3] - kutu[1]) / float(h), degdi


def uret_rozetler():
    os.makedirs(BADGE_OUT, exist_ok=True)
    kayit = {}
    tasan = []
    for ad in BADGE_GLYPHS:
        for durum in BADGE_STATES:
            for boy in BADGE_SIZES:
                dosya = "badge_%s_%s_%d.png" % (ad, durum, boy)
                img, olcek = badge_glyph(boy, ad, durum)
                img.save(os.path.join(BADGE_OUT, dosya))
                kayit[dosya] = {"tip": "sabit", "boyut": [boy, boy],
                                "glif": ad, "durum": durum, "olcek": round(olcek, 3),
                                "border": [0, 0, 0, 0]}
                if durum == "normal":
                    gx, gy, degdi = _kapsama(img)
                    print("  rozet glifi %-10s olcek x%.2f  kapsama %%%.0f x %%%.0f%s"
                          % (ad, olcek, gx * 100, gy * 100,
                             "  KENARA DEGDI" if degdi else ""))
                    if degdi:
                        tasan.append(ad)

    if tasan:
        raise SystemExit("rozet glifi tuvale sigmadi (BADGE_FILL dusurulmeli): %s"
                         % ", ".join(sorted(set(tasan))))

    print("rozet glifleri: %d sprite -> %s (hedef dolum %%%.0f, glif basina olculdu)"
          % (len(kayit), BADGE_OUT, BADGE_FILL * 100))
    return kayit


def icon(size, ad, durum):
    """Tek simge. Cerceve = yuvarlak metal pano + ince izgara."""
    st = STATES[durum]
    S = size * SS
    img = Image.new("RGBA", (S, S), CLEAR)

    kenar = max(2, int(S * 0.055))
    cerceve_renk = tuple(min(255, int(c * st["frame"])) for c in PAL["textSecondary"])
    zemin = mix(PAL["cardBackground"], (0, 0, 0), 0.15)

    # --- dis hale (durum)
    if st["glow"] > 0:
        g = disk(S, kenar // 2).filter(ImageFilter.GaussianBlur(int(S * 0.045)))
        kat = Image.new("RGBA", (S, S), PAL["primaryBright"] + (0,))
        kat.putalpha(g.point(lambda v: int(v * st["glow"])))
        img = Image.alpha_composite(img, kat)

    # --- pano zemini
    govde = disk(S, kenar)
    kat = Image.new("RGBA", (S, S), zemin + (0,))
    kat.putalpha(govde)
    img = Image.alpha_composite(img, kat)

    # --- OLCU IZGARASI: kimya/laboratuvar imzasi cercevede yasiyor
    izg = Image.composite(izgara(S, max(4, int(S * 0.085)), max(1, int(S * 0.008))),
                          Image.new("L", (S, S), 0), govde)
    kat = Image.new("RGBA", (S, S), PAL["primary"] + (0,))
    kat.putalpha(izg.point(lambda v: int(v * 0.22 * st["frame"])))
    img = Image.alpha_composite(img, kat)

    # --- durum dolgusu
    if st["fill"] > 0:
        kat = Image.new("RGBA", (S, S), PAL["primary"] + (0,))
        kat.putalpha(govde.point(lambda v: int(v * st["fill"])))
        img = Image.alpha_composite(img, kat)

    # --- metal halka: ust yarida acik, altta koyu (kit bezeliyle ayni dil)
    ring = halka(S, kenar, kenar // 2)
    kat = Image.new("RGBA", (S, S), cerceve_renk + (0,))
    kat.putalpha(ring)
    img = Image.alpha_composite(img, kat)

    yari = Image.new("L", (S, S), 0)
    ImageDraw.Draw(yari).rectangle([0, 0, S, S // 2], fill=255)
    kat = Image.new("RGBA", (S, S), mix(cerceve_renk, (255, 255, 255), 0.55) + (0,))
    kat.putalpha(Image.composite(ring, Image.new("L", (S, S), 0), yari).point(lambda v: int(v * 0.55)))
    img = Image.alpha_composite(img, kat)
    kat = Image.new("RGBA", (S, S), mix(cerceve_renk, (0, 0, 0), 0.45) + (0,))
    kat.putalpha(Image.composite(Image.new("L", (S, S), 0), ring, yari).point(lambda v: int(v * 0.5)))
    img = Image.alpha_composite(img, kat)

    # --- GLIF: hepsi ayni cizgi kalinligi
    kal = max(2, int(S * 0.052))
    glif = Image.new("RGBA", (S, S), CLEAR)
    ICONS[ad](ImageDraw.Draw(glif), S, kal, PAL[st["glyph"]] + (255,))
    img = Image.alpha_composite(img, glif)

    return img.resize((size, size), Image.LANCZOS)


def uret_maske():
    """Dairesel kirpma maskesi: BEYAZ DOLU DAIRE.

    Gorsel degildir — hicbir yerde CIZILMEZ (showMaskGraphic kapali).
    Unity'nin Mask bileseni cocuklari bu seklin alfasina gore kirpar;
    profil portresi boylece daire olur. Ayni superornekleme, ayni
    kenar yumusakligi.
    """
    os.makedirs(KIT, exist_ok=True)
    S = CEMBER_BOY * SS
    img = Image.new("RGBA", (S, S), CLEAR)
    ImageDraw.Draw(img).ellipse([0, 0, S - 1, S - 1], fill=(255, 255, 255, 255))
    img = img.resize((CEMBER_BOY, CEMBER_BOY), Image.LANCZOS)
    dosya = "mask_circle.png"
    img.save(os.path.join(KIT, dosya))
    print("maske: 1 sprite -> %s" % KIT)
    return {dosya: {"tip": "maske", "boyut": [CEMBER_BOY, CEMBER_BOY],
                    "border": [0, 0, 0, 0]}}


def uret_cember():
    """Bilesik cemberi: simge cercevesinin glifsiz hali (ansiklopedi karti)."""
    os.makedirs(KIT, exist_ok=True)
    ICONS["_cember"] = lambda d, S, kal, c: None
    kayit = {}
    for durum in ("normal", "selected"):
        dosya = "compound_ring_%s.png" % durum
        icon(CEMBER_BOY, "_cember", durum).save(os.path.join(KIT, dosya))
        kayit[dosya] = {"tip": "sabit", "boyut": [CEMBER_BOY, CEMBER_BOY],
                        "simge": "cember", "durum": durum, "border": [0, 0, 0, 0]}
    del ICONS["_cember"]
    print("bilesik cemberi: %d sprite -> %s" % (len(kayit), KIT))
    return kayit


def uret():
    os.makedirs(OUT, exist_ok=True)
    kayit = {}

    for ad in ICONS:
        for durum in STATES:
            for boy in SIZES:
                dosya = "icon_%s_%s_%d.png" % (ad, durum, boy)
                icon(boy, ad, durum).save(os.path.join(OUT, dosya))
                kayit[dosya] = {"tip": "sabit", "boyut": [boy, boy],
                                "simge": ad, "durum": durum, "border": [0, 0, 0, 0]}

    print("simgeler: %d sprite -> %s" % (len(kayit), OUT))

    kayit.update(uret_cember())
    kayit.update(uret_maske())
    rozetler = uret_rozetler()

    if os.path.exists(MANIFEST):
        man = json.load(open(MANIFEST, encoding="utf-8"))
    else:
        man = {}
    man["simgeler"] = {
        "aciklama": "Tek ureteçten simge ailesi. Kimya temasi glifte DEGIL "
                    "cercevede: yuvarlak metal pano + ince olcu izgarasi. "
                    "Ayni cizgi kalinligi, ayni kose geometrisi, ayni malzeme. "
                    "Sabit kare, 9-slice degil.",
        "durumlar": list(STATES.keys()),
        "cozunurlukler": SIZES,
        "sprites": kayit,
    }
    man["rozetler"] = {
        "aciklama": "Rozet gorseli = kitteki madalya cercevesi "
                    "(badge_frame_normal, 9-slice) + buradan bir glif. "
                    "Glif CERCEVESIZ uretilir; cerceve Unity'de altina konur. "
                    "Cizgi kalinligi ve olcek simge ailesiyle birebir.",
        "durumlar": list(BADGE_STATES),
        "cozunurlukler": BADGE_SIZES,
        "sprites": rozetler,
    }
    with open(MANIFEST, "w", encoding="utf-8") as f:
        json.dump(man, f, ensure_ascii=False, indent=2)
    print("manifest: %s" % MANIFEST)


uret()
