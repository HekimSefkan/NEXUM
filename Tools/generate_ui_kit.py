# -*- coding: utf-8 -*-
"""NEXUM UI kiti ureteci — butonlar, cerceveler, kontroller (9-slice).

NEDEN: Bugun her buton AYRI bir PNG ve cogunda metin GORSELIN ICINDE basili.
Sonuc: yeni bir buton eklemek yeni bir gorsel uretmek demek, ceviri imkansiz,
olculer tutarsiz (522x220, 300x64, 236x55 ...). Bu uretec tek bir 9-slice
cerceveden her olcude buton cikarir ve hicbir gorselde metin TASIMAZ.

KURALLAR
- 9-SLICE: her cerceve sabit bir tuvalde cizilir, kenar paylari manifest.json
  icinde yazilir. Unity tarafinda ayni paylar sprite border'ina gecirilir;
  TEK sprite her boyutta kullanilir.
- METIN YOK: tum yazilar TMP etiketi olarak gelir (ceviri ve %85 sigma kurali).
- RENK UYDURULMAZ: palet Assets/Data/Theme/NexumTheme.asset dosyasindan okunur.
- Her bilesen dort durumda uretilir: normal / pressed / disabled / selected.

CIKTI
    Tools/ui-kit/<varyant>/<bilesen>_<durum>.png
    Tools/ui-kit/manifest.json      (boyut + border + tip)

Kullanim (proje kokunden):
    python Tools/generate_ui_kit.py
"""
import json
import os
import re

from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Tools", "ui-kit")
THEME = os.path.join(ROOT, "Assets", "Data", "Theme", "NexumTheme.asset")
THEME_CS = os.path.join(ROOT, "Assets", "Scripts", "Theme", "NexumTheme.cs")
TILE_LEVEL_CS = os.path.join(ROOT, "Assets", "Scripts", "Core", "TileLevelPalette.cs")

SS = 4          # superornekleme carpani
CLEAR = (0, 0, 0, 0)


# ---------------------------------------------------------------- palet

def load_palette():
    """Palet asset'ten okunur; asset'te OLMAYAN rol icin kod varsayilani.

    Bir rol koda sonradan eklendiginde (ornek: textMuted, scrim, 2.3'te
    metalBronze / metalSilver) Unity alani varsayilaniyla dolduruyor ama
    YAML'da satir OLUSMUYOR. Yalnizca YAML'a bakan ureteç o rol yokmus
    gibi davranir ve patlar. Kurali generate_icons_family.py zaten
    uyguluyordu; tek kaynak olsun diye burasi da ayni yoldan okur.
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

    eksik = {"primary", "primaryBright", "secondary", "danger", "success", "warning",
             "textPrimary", "textSecondary", "textOnLight", "panelBackground",
             "cardBackground", "metalBronze", "metalSilver"} - set(pal)
    if eksik:
        raise SystemExit("NexumTheme paletinde eksik rol: %s" % ", ".join(sorted(eksik)))
    return pal


PAL = load_palette()


def load_tile_level_roles():
    """Seviye -> palet rolu: TEK KAYNAK TileLevelPalette.cs.

    Merdivenin rengi onceden BU DOSYADA yaziliydi. Vitrin (2.4) ayni rengi
    calisma zamaninda istedigi icin tablo C# tarafina tasindi; burada
    ayristirilir. Rol adi paletle eslesmiyorsa sessizce gecilmez.
    """
    s = open(TILE_LEVEL_CS, encoding="utf-8").read()
    m = re.search(r"string\[\]\s+Roles\s*=\s*\{(.*?)\};", s, re.S)
    if not m:
        raise SystemExit("TileLevelPalette.cs icinde Roles dizisi bulunamadi")

    roller = re.findall(r'"(\w+)"', m.group(1))
    if not roller:
        raise SystemExit("TileLevelPalette.cs Roles dizisi bos")

    eksik = [r for r in roller if r not in PAL]
    if eksik:
        raise SystemExit("TileLevelPalette.cs rolu paletle eslesmiyor: %s"
                         % ", ".join(eksik))

    print("seviye renkleri TileLevelPalette.cs'ten: %s" % ", ".join(roller))
    return dict((i + 1, r) for i, r in enumerate(roller))


def rgba(name, alpha=1.0):
    r, g, b = PAL[name]
    return (r, g, b, int(round(255 * alpha)))


def mix(c1, c2, t):
    return tuple(int(round(a + (b - a) * t)) for a, b in zip(c1, c2))


# ------------------------------------------------------------- sekiller

def body_mask(w, h, radius=0, chamfer=0):
    """Govde maskesi: yuvarlatilmis ya da pahli dikdortgen (L kanali)."""
    m = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(m)
    if chamfer > 0:
        c = chamfer
        d.polygon([(c, 0), (w - c, 0), (w, c), (w, h - c),
                   (w - c, h), (c, h), (0, h - c), (0, c)], fill=255)
    elif radius > 0:
        d.rounded_rectangle([0, 0, w - 1, h - 1], radius=radius, fill=255)
    else:
        d.rectangle([0, 0, w - 1, h - 1], fill=255)
    return m


def inner_mask(w, h, radius, chamfer, inset):
    """Govdenin her kenardan <inset> birim iceri cekilmis hali.

    MinFilter ile asindirma yapmak cekirdek buyudukce cok yavas (57x57'ye
    kadar cikiyordu); ayni sonuc ic sekli dogrudan cizerek elde edilir.
    """
    if inset <= 0:
        return body_mask(w, h, radius, chamfer)

    iw, ih = w - 2 * inset, h - 2 * inset
    m = Image.new("L", (w, h), 0)
    if iw <= 0 or ih <= 0:
        return m
    ic = body_mask(iw, ih, max(0, radius - inset), max(0, chamfer - inset))
    m.paste(ic, (inset, inset))
    return m


def ring_mask(w, h, radius, chamfer, thickness):
    """Cerceve seridi maskesi."""
    dis = body_mask(w, h, radius, chamfer)
    ic = inner_mask(w, h, radius, chamfer, thickness)
    return Image.composite(Image.new("L", (w, h), 0), dis, ic)


def glow(mask, radius, strength):
    """Maskenin disina tasan yumusak parilti (L kanali)."""
    g = mask.filter(ImageFilter.GaussianBlur(radius))
    return g.point(lambda v: int(min(255, v * strength)))


# --------------------------------------------------------------- stiller
# Her varyant ayni bilesen ailesini FARKLI bir tasarim yorumuyla cizer.

VARIANTS = {
    "A": {
        "ad": "Cizgi",
        "aciklama": "Ince cizgi agirlikli analitik cihaz paneli: 2 birim kenarlik, "
                    "pahli koseler, duz koyu zemin, parilti yok denecek kadar az.",
        "corner": "chamfer", "corner_size": 10,
        "border": 2, "fill_alpha": 0.92, "glow": 0.0, "glow_radius": 0,
        "inner_line": False, "bezel": 0.0, "ticks": True,
        "gradient": 0.0, "emboss": 0.0, "emboss_px": 0,
    },
    "B": {
        "ad": "Cam",
        "aciklama": "Cam yuzey agirlikli: yuvarlatilmis koseler, yari saydam zemin, "
                    "ustte ic parilti seridi, disarida yumusak hale.",
        "corner": "radius", "corner_size": 20,
        "border": 3, "fill_alpha": 0.52, "glow": 1.0, "glow_radius": 11,
        "inner_line": True, "bezel": 0.0, "ticks": False,
        "gradient": 0.0, "emboss": 0.0, "emboss_px": 0,
    },
    "C": {
        "ad": "Metal",
        "aciklama": "Metal cerceve agirlikli: kalin pahli bezel, acik-koyu gecisli "
                    "kenarlik, ice cokmus koyu zemin.",
        "corner": "chamfer", "corner_size": 14,
        "border": 8, "fill_alpha": 1.0, "glow": 0.18, "glow_radius": 4,
        "inner_line": False, "bezel": 1.0, "ticks": False,
        # --- 2d-2'de eklenen derinlik: duz dolgu yerine metal plaka
        "gradient": 0.34,      # zemin ust/alt parlaklik farki (0 = duz dolgu)
        "emboss": 0.55,        # ic kenarda ust vurgu + alt golge gucu
        "emboss_px": 2,        # kabartma seridi kalinligi (birim)
    },
}

# Uretilecek varyant(lar). Varyant C (Metal) secildi; A ve B tarih olarak
# tabloda kalir ama artik uretilmez.
ACTIVE_VARIANTS = ["C"]

# Durum -> (zemin rengi rolu, kenarlik rengi rolu, zemin parlaklik carpani, genel alfa)
STATES = {
    "normal":   dict(fill="cardBackground", edge="primary",       lift=1.00, alpha=1.00),
    "pressed":  dict(fill="cardBackground", edge="primaryBright", lift=0.72, alpha=1.00),
    "disabled": dict(fill="panelBackground", edge="textSecondary", lift=0.85, alpha=0.45),
    "selected": dict(fill="cardBackground", edge="primaryBright", lift=1.28, alpha=1.00),
}

# Rol -> kenarlik rengini degistiren bilesenler
# Her sey camgobegi olmasin: BIRINCIL eylem camgobegi (primary), IKINCIL
# eylem ALTIN (warning) — hiyerarsi renkten de okunur. Ucu de paletten.
#
# 2.3: RUTBE/KADEME MALZEMELERI. Bronz ve gumus palete YENI ROL olarak
# eklendi (NexumTheme + NexumPalette, PaletteTests ikisini bagliyor);
# ALTIN icin yeni rol ACILMADI, cunku altin zaten "warning" (#FFD700) ve
# 7.2'de ikincil eylem rengi olarak secilmisti.
ROLE_EDGE = {
    "primary": "primary",
    "bronze": "metalBronze",
    "silver": "metalSilver",
    "gold": "warning",
    "secondary": "warning",
    "ghost": "textSecondary",
    "destructive": "danger",
    "success": "success",
    "warning": "warning",
    "info": "secondary",
}


def frame(w, h, variant, state, role="primary", fill_role=None, ghost=False):
    """9-slice cerceve: kenar detayi KENAR SERIDINDE kalir, merkez duz."""
    v = VARIANTS[variant]
    st = STATES[state]

    W, H = w * SS, h * SS
    radius = v["corner_size"] * SS if v["corner"] == "radius" else 0
    chamfer = v["corner_size"] * SS if v["corner"] == "chamfer" else 0
    bw = max(1, int(v["border"] * SS))

    img = Image.new("RGBA", (W, H), CLEAR)

    govde = body_mask(W, H, radius, chamfer)
    kenar = ring_mask(W, H, radius, chamfer, bw)

    edge_role = ROLE_EDGE.get(role, "primary")
    edge_col = PAL[edge_role] if state != "disabled" else PAL["textSecondary"]

    # MALZEME rollerinde (rutbe cerceveleri) "selected" = PARLATILMIS metal.
    # Camgobegine karistirmak altini soluk sari-yesile cekiyordu ve en ust
    # rutbenin cercevesi (gold_plus) bir altindakinden DAHA SONUK
    # goruluyordu (2.3 kanit sayfasinda olculdu). Ustunluk TON
    # DEGISTIREREK degil, AYNI tonu daha cok isiklandirarak anlatilir:
    # kenar azicik beyazlatilir, dis parilti guclendirilir. Bu roller
    # YALNIZCA MATERIALS tarafindan kullaniliyor; baska sprite etkilenmez.
    metal = role in ("bronze", "silver", "gold")
    parilti_carpani = 1.0

    if state in ("pressed", "selected"):
        if metal:
            edge_col = mix(edge_col, (255, 255, 255), 0.14)
            parilti_carpani = 2.0
        else:
            edge_col = mix(edge_col, PAL["primaryBright"], 0.45)

    # --- dis parilti: yalnizca GOVDENIN DISINDA. Govdenin uzerine de dusseydi
    # hayalet (ghost) buton dolu gorunurdu.
    if v["glow"] > 0 and state != "disabled":
        g = glow(govde, v["glow_radius"] * SS, v["glow"])
        g = Image.composite(Image.new("L", (W, H), 0), g, govde)
        kat = Image.new("RGBA", (W, H), edge_col + (0,))
        kat.putalpha(g.point(lambda x: min(255, int(x * 0.55 * parilti_carpani))))
        img = Image.alpha_composite(img, kat)

    # --- zemin: duz dolgu DEGIL, dikey gradyanli metal plaka.
    # Gradyan 9-slice'ta merkezle birlikte dikeyde gerilir; dogrusal oldugu
    # icin gerilince bozulmaz (desen degil, gecis).
    fill_col = PAL[fill_role or st["fill"]]
    fill_col = tuple(min(255, int(c * st["lift"])) for c in fill_col)
    zemin_alpha = 0.0 if ghost else v["fill_alpha"]
    ic = inner_mask(W, H, radius, chamfer, bw)

    if zemin_alpha > 0:
        g = v.get("gradient", 0.0)
        if g > 0:
            ust = mix(fill_col, (255, 255, 255), g * 0.55)
            alt = mix(fill_col, (0, 0, 0), g * 0.45)
            if state == "pressed":
                ust, alt = alt, ust          # basiliyken isik yer degistirir
            plaka = Image.new("RGBA", (W, H), CLEAR)
            pd = ImageDraw.Draw(plaka)
            for yy in range(H):
                t = yy / max(1, H - 1)
                pd.line([(0, yy), (W, yy)], fill=mix(ust, alt, t) + (255,))
        else:
            plaka = Image.new("RGBA", (W, H), fill_col + (255,))

        plaka.putalpha(ic.point(lambda x: int(x * zemin_alpha)))
        img = Image.alpha_composite(img, plaka)

    # --- kenarlik
    kat = Image.new("RGBA", (W, H), edge_col + (0,))
    kat.putalpha(kenar)
    img = Image.alpha_composite(img, kat)

    # --- bezel: kenarligin ust yarisi acik, alt yarisi koyu (metal)
    if v["bezel"] > 0:
        ust = Image.new("L", (W, H), 0)
        ImageDraw.Draw(ust).rectangle([0, 0, W, H // 2], fill=255)
        if state == "pressed":
            # basiliyken isik kaynagi altta kalir
            ust = Image.eval(ust, lambda x: 255 - x)
        acik = Image.new("RGBA", (W, H), mix(edge_col, (255, 255, 255), 0.55) + (0,))
        acik.putalpha(Image.composite(kenar, Image.new("L", (W, H), 0), ust)
                      .point(lambda x: int(x * 0.75 * v["bezel"])))
        img = Image.alpha_composite(img, acik)

        koyu = Image.new("RGBA", (W, H), mix(edge_col, (0, 0, 0), 0.55) + (0,))
        koyu.putalpha(Image.composite(Image.new("L", (W, H), 0), kenar, ust)
                      .point(lambda x: int(x * 0.65 * v["bezel"])))
        img = Image.alpha_composite(img, koyu)

    # --- kabartma: ic kenarin USTUNDE acik, ALTINDA koyu bir serit. Basili
    # durumda ikisi YER DEGISTIRIR; yani buton gercekten iceri coker,
    # yalnizca rengi koyulasmaz.
    if v.get("emboss", 0) > 0 and state != "disabled":
        ep = max(1, int(v["emboss_px"] * SS))
        ustSerit = Image.new("L", (W, H), 0)
        altSerit = Image.new("L", (W, H), 0)
        ImageDraw.Draw(ustSerit).rectangle([0, bw, W, bw + ep], fill=255)
        ImageDraw.Draw(altSerit).rectangle([0, H - bw - ep, W, H - bw], fill=255)
        bos = Image.new("L", (W, H), 0)
        ustSerit = Image.composite(ustSerit, bos, ic)
        altSerit = Image.composite(altSerit, bos, ic)

        acikSerit, koyuSerit = (altSerit, ustSerit) if state == "pressed" else (ustSerit, altSerit)
        guc = v["emboss"]

        kat = Image.new("RGBA", (W, H), (255, 255, 255, 0))
        kat.putalpha(acikSerit.point(lambda x: int(x * guc * 0.55)))
        img = Image.alpha_composite(img, kat)

        kat = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        kat.putalpha(koyuSerit.point(lambda x: int(x * guc * 0.70)))
        img = Image.alpha_composite(img, kat)

    # --- ic parilti seridi: UST KENAR SERIDINDE kalir (9-slice'ta yatay gerilir)
    if v["inner_line"] and state != "disabled":
        serit = Image.new("L", (W, H), 0)
        kalin = max(2, int(bw * 1.1))
        ImageDraw.Draw(serit).rectangle([0, bw, W, bw + kalin], fill=255)
        serit = Image.composite(serit, Image.new("L", (W, H), 0), ic)
        kat = Image.new("RGBA", (W, H), PAL["primaryBright"] + (0,))
        kat.putalpha(serit.point(lambda x: int(x * 0.70)))
        img = Image.alpha_composite(img, kat)

    # --- kose isaretleri: cihaz paneli dili. 9-slice'ta KOSE karolarinda
    # kaldiklari icin gerilmezler.
    if v.get("ticks") and state != "disabled":
        d = ImageDraw.Draw(img)
        uz = int(v["corner_size"] * SS * 1.9)
        kal = max(2, bw)
        ic_renk = mix(edge_col, PAL["primaryBright"], 0.5) + (235,)
        pay = bw * 3
        for sx, sy in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
            x = pay if sx > 0 else W - pay
            y = pay if sy > 0 else H - pay
            d.line([(x, y), (x + sx * uz, y)], fill=ic_renk, width=kal)
            d.line([(x, y), (x, y + sy * uz)], fill=ic_renk, width=kal)

    img = img.resize((w, h), Image.LANCZOS)
    if st["alpha"] < 1.0:
        a = img.split()[3].point(lambda x: int(x * st["alpha"]))
        img.putalpha(a)
    return img


def border_payi(variant, w=None, h=None):
    """9-slice kenar payi: kose geometrisi + kenarlik + parilti.

    Pay sprite'in YARISINI gecemez (Unity de gecemez): ince cubuklarda
    (ilerleme cubugu, kaydirici izi) otomatik kisilir.
    """
    v = VARIANTS[variant]
    pay = int(v["corner_size"] + v["border"] + v["glow_radius"] + 2)
    if w is not None:
        pay = min(pay, (w - 1) // 2)
    if h is not None:
        pay = min(pay, (h - 1) // 2)
    return max(0, pay)


# ------------------------------------------------------- sabit sekiller

def icon_button(size, variant, state):
    """Yuvarlak ikon butonu (geri, duraklat, kapat, ses). 9-slice DEGIL."""
    v = VARIANTS[variant]
    st = STATES[state]
    S = size * SS
    img = Image.new("RGBA", (S, S), CLEAR)
    d = ImageDraw.Draw(img)

    edge = PAL["primary"] if state != "disabled" else PAL["textSecondary"]
    if state in ("pressed", "selected"):
        edge = PAL["primaryBright"]
    bw = max(2, int(v["border"] * SS))

    fill = tuple(min(255, int(c * st["lift"])) for c in PAL["cardBackground"])
    d.ellipse([0, 0, S - 1, S - 1], fill=fill + (int(255 * v["fill_alpha"]),))
    d.ellipse([0, 0, S - 1, S - 1], outline=edge + (255,), width=bw)
    if v["inner_line"] and state != "disabled":
        d.arc([bw * 2, bw * 2, S - 1 - bw * 2, S - 1 - bw * 2], 200, 340,
              fill=PAL["primaryBright"] + (110,), width=max(1, bw // 2))

    img = img.resize((size, size), Image.LANCZOS)
    if st["alpha"] < 1.0:
        img.putalpha(img.split()[3].point(lambda x: int(x * st["alpha"])))
    return img


def star(size, dolu, variant, state):
    S = size * SS
    img = Image.new("RGBA", (S, S), CLEAR)
    d = ImageDraw.Draw(img)
    import math
    c = S / 2.0
    dis, ic = S * 0.46, S * 0.19
    noktalar = []
    for i in range(10):
        a = math.radians(-90 + i * 36)
        r = dis if i % 2 == 0 else ic
        noktalar.append((c + r * math.cos(a), c + r * math.sin(a)))

    renk = PAL["warning"] if dolu else PAL["textSecondary"]
    if state == "disabled":
        renk = PAL["textSecondary"]
    d.polygon(noktalar, fill=(renk + (235,)) if dolu else CLEAR,
              outline=renk + (255,), width=max(2, int(VARIANTS[variant]["border"] * SS * 0.7)))
    img = img.resize((size, size), Image.LANCZOS)
    if STATES[state]["alpha"] < 1.0:
        img.putalpha(img.split()[3].point(lambda x: int(x * STATES[state]["alpha"])))
    return img


def level_node(size, durum, variant):
    """Bolum dugumu: kilitli / acik / tamamlanmis."""
    v = VARIANTS[variant]
    S = size * SS
    img = Image.new("RGBA", (S, S), CLEAR)
    d = ImageDraw.Draw(img)
    chamfer = int(v["corner_size"] * SS * 0.9)

    renk = {"locked": PAL["textSecondary"],
            "open": PAL["primary"],
            "done": PAL["success"]}[durum]
    zemin = PAL["panelBackground"] if durum == "locked" else PAL["cardBackground"]

    m = body_mask(S, S, 0, chamfer)
    kat = Image.new("RGBA", (S, S), zemin + (0,))
    kat.putalpha(m.point(lambda x: int(x * (0.6 if durum == "locked" else v["fill_alpha"]))))
    img = Image.alpha_composite(img, kat)

    kenar = ring_mask(S, S, 0, chamfer, max(2, int(v["border"] * SS)))
    kat = Image.new("RGBA", (S, S), renk + (0,))
    kat.putalpha(kenar)
    img = Image.alpha_composite(img, kat)

    if durum == "done":
        d = ImageDraw.Draw(img)
        d.line([(S * 0.30, S * 0.52), (S * 0.45, S * 0.68), (S * 0.72, S * 0.34)],
               fill=PAL["success"] + (255,), width=max(3, int(S * 0.055)))
    return img.resize((size, size), Image.LANCZOS)


def toggle(w, h, variant, acik, state):
    v = VARIANTS[variant]
    st = STATES[state]
    W, H = w * SS, h * SS
    img = Image.new("RGBA", (W, H), CLEAR)
    r = H // 2
    renk = PAL["success"] if acik else PAL["textSecondary"]
    if state == "disabled":
        renk = PAL["textSecondary"]

    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, W - 1, H - 1], radius=r,
                        fill=PAL["cardBackground"] + (int(255 * v["fill_alpha"]),),
                        outline=renk + (255,), width=max(2, int(v["border"] * SS)))
    kx = W - r if acik else r
    d.ellipse([kx - r * 0.66, r - r * 0.66, kx + r * 0.66, r + r * 0.66],
              fill=renk + (255,))
    img = img.resize((w, h), Image.LANCZOS)
    if st["alpha"] < 1.0:
        img.putalpha(img.split()[3].point(lambda x: int(x * st["alpha"])))
    return img


def ring(size, variant, kalinlik_orani=0.105):
    """Ilerleme halkasi — mevcut ring_progress.png'nin varyant dili."""
    v = VARIANTS[variant]
    S = size * SS
    img = Image.new("RGBA", (S, S), CLEAR)
    d = ImageDraw.Draw(img)
    c = S / 2.0
    dis = S * 0.47
    kal = S * kalinlik_orani * (1.6 if v["bezel"] > 0 else 1.0)
    d.ellipse([c - dis, c - dis, c + dis, c + dis], fill=(255, 255, 255, 255))
    d.ellipse([c - dis + kal, c - dis + kal, c + dis - kal, c + dis - kal], fill=CLEAR)
    return img.resize((size, size), Image.LANCZOS)


def lock_overlay(size, variant):
    """Kilit katmani — mevcut lock_icon.png'nin varyant dili."""
    S = size * SS
    img = Image.new("RGBA", (S, S), CLEAR)
    d = ImageDraw.Draw(img)
    bw = max(2, int(VARIANTS[variant]["border"] * SS))
    gw, gh = S * 0.60, S * 0.42
    gx, gy = (S - gw) / 2, S * 0.50
    d.rounded_rectangle([gx, gy, gx + gw, gy + gh],
                        radius=S * 0.07, outline=(255, 255, 255, 255), width=bw)
    kw = S * 0.34
    d.arc([(S - kw) / 2, gy - S * 0.30, (S + kw) / 2, gy + S * 0.10],
          180, 360, fill=(255, 255, 255, 255), width=bw)
    return img.resize((size, size), Image.LANCZOS)


# -------------------------------------------------------- bilesen tablosu
# (ad, tip, genislik, yukseklik, rol/ek)
#   tip "frame" -> 9-slice; digerleri sabit sekil
COMPONENTS = [
    ("btn_primary",     "frame", 320, 96,  dict(role="primary")),
    ("btn_secondary",   "frame", 280, 80,  dict(role="secondary")),
    ("btn_ghost",       "frame", 280, 80,  dict(role="ghost", ghost=True)),
    ("btn_destructive", "frame", 280, 80,  dict(role="destructive")),
    ("chip",            "frame", 180, 56,  dict(role="secondary")),
    ("panel_lg",        "frame", 420, 300, dict(role="primary", fill_role="panelBackground")),
    ("panel_md",        "frame", 300, 220, dict(role="primary", fill_role="panelBackground")),
    ("panel_sm",        "frame", 220, 150, dict(role="primary", fill_role="panelBackground")),
    ("modal",           "frame", 360, 260, dict(role="primaryBright", fill_role="panelBackground")),
    ("tab",             "frame", 200, 72,  dict(role="secondary")),
    ("list_row",        "frame", 420, 92,  dict(role="secondary", fill_role="panelBackground")),
    ("progress_track",  "frame", 320, 36,  dict(role="ghost", fill_role="panelBackground")),
    ("progress_fill",   "frame", 320, 36,  dict(role="primary", fill_role="primary")),
    ("toast",           "frame", 420, 84,  dict(role="primaryBright", fill_role="panelBackground")),
    ("tooltip",         "frame", 320, 120, dict(role="secondary", fill_role="panelBackground")),
    ("quiz_option",     "frame", 400, 88,  dict(role="secondary")),
    ("badge_frame",     "frame", 160, 160, dict(role="warning", fill_role="panelBackground")),
    ("avatar_frame",    "frame", 200, 200, dict(role="primary", fill_role="cardBackground")),
    ("input_field",     "frame", 400, 88,  dict(role="ghost", fill_role="cardBackground")),
]

# --------------------------------------------------- malzeme cerceveleri (2.3)
# TEK AILE, IKI KULLANIM: kimlik kartindaki rutbe cercevesi ve rozet
# duvarindaki 7/30/100 gun kademesi. Ikisi de "ayni madalya, farkli
# malzeme" demek istiyor; iki ayri sprite ailesi acmak ayni seyi iki
# dilde anlatmak olurdu.
#
# 9-slice oldugu icin tek olcu (200) iki kullanimi da karsilar: rozet
# cercevesi 160, avatar cercevesi 200+ birimde ciziliyor.
#
# Nobel Adayi icin DORDUNCU BIR MALZEME ACILMADI: altinin kitin kendi
# "selected" durumu (hale + %10 parlaklik) ile vurgulanmis hali.
MATERIALS = [
    ("metal_frame_bronze",    "bronze", "normal"),
    ("metal_frame_silver",    "silver", "normal"),
    ("metal_frame_gold",      "gold",   "normal"),
    ("metal_frame_gold_plus", "gold",   "selected"),
]

MATERIAL_SIZE = 200


ICONS = [
    ("icon_button", "icon", 96),
    ("ring_progress", "ring", 256),
    ("lock_overlay", "lock", 128),
]


# ======================================================================
# TASLAR - IKI KATMANLI: metal tutucu + isiyan numune
# ======================================================================
# TESHIS (2d-2b): tek katmanli tas butonlarla ayni malzemedendi ve tahta
# tus takimi gibi okunuyordu. Tas, arayuz kromundan AYRI bir malzeme
# sinifi olmali.
#
#   DIS katman - Metal kitinin cercevesi: ayni pah, ayni kenar vurgusu,
#                ayni kabartma. Tasi arayuze BAGLAR.
#   IC katman  - Isiyan madde alani: radyal gradyan, derinlik. Tasi
#                arayuzden AYIRIR. "Tutucu icindeki numune".
#
# Seviye UC SINYALLE anlatilir (renk tek basina asla):
#   1) ic alanin isima yogunlugu
#   2) kose centigi sayisi (0 / 1 / 2 / 3)
#   3) cerceve kalinligi ve malzemesi (mat -> fircalanmis -> parlak)
# Gri tonlamaya cevrildiginde bile ayirt edilebilir (kanit seridi).

TILE_SIZES = [256, 384, 512]        # tas 200 birimde cizilir: 1:1 ustu

# IC ALAN DORT SEVIYEDE DE AYNI (2d-3a duzeltme, madde 2.1).
# Onceki surumde isima yogunlugu seviyeyle artiyordu; olculen "duz ic alan"
# L1'de 190, L4'te 70 birimdi ve en uzun formuller (CaCO3, Fe2O3) tam da en
# dar seviyede kaliyordu. Artik ic alan SABIT; tum susleme (centik, kenarlik,
# malzeme, kuyu golgesi) bu alanin DISINDAKI seritte yasiyor.
TILE_CONTENT = 0.80                       # ic duz alan / tas kenari (200 -> 160)
TILE_BAND = (1.0 - TILE_CONTENT) / 2.0    # susleme seridi: her kenarda %10


def luminans(c):
    """WCAG bagil luminansi."""
    def f(v):
        v /= 255.0
        return v / 12.92 if v <= 0.03928 else ((v + 0.055) / 1.055) ** 2.4
    return 0.2126 * f(c[0]) + 0.7152 * f(c[1]) + 0.0722 * f(c[2])


def kontrast(a, b):
    la, lb = luminans(a), luminans(b)
    if la < lb:
        la, lb = lb, la
    return (la + 0.05) / (lb + 0.05)


def hedefe_cek(taban, hedef_l):
    """Palet rengini siyaha/beyaza karistirip hedef luminansa getirir.

    RENK UYDURULMAZ kurali korunuyor: hue palet rolunden gelir, yalnizca
    parlaklik kabul kriterine gore ayarlanir.
    """
    kutup = (0, 0, 0) if luminans(taban) > hedef_l else (255, 255, 255)
    lo, hi = 0.0, 1.0
    for _ in range(60):
        t = (lo + hi) / 2
        if (luminans(mix(taban, kutup, t)) > hedef_l) == (luminans(taban) > hedef_l):
            lo = t
        else:
            hi = t
    return mix(taban, kutup, (lo + hi) / 2)


# --- SEVIYE MERDIVENI
# Hedefler (kullanici, madde 2.4): komsu seviyeler >= 1,6:1 · L1<->L4 >= 3:1 ·
# bos hucre <-> dolu tas >= 2,5:1 · ayrica formul BEYAZ (madde 2.2), yani ic
# alanda beyaz >= 4,5:1 olmali.
#
# BU DORDU IC ALANDA AYNI ANDA SAGLANAMAZ. Beyaz metin ic alani
# L <= 0,183 ile sinirlar; siyahtan (0,05) o tavana kadar olan araligin
# dinamigi 4,67x'tir, oysa 2,5 x 1,6^3 = 10,24 gerekir. Aritmetik rapordadir.
# Cozum: merdiven METNIN OLMADIGI cercevede tasinir; ic alan tek ve koyu
# kalir. Boylece dordu de saglanir ve madde 2.1 ("susleme ic alanin disinda")
# ile ayni yone bakar.
#
# Merdiven en USTTEN cakiliyor: L4 altinin (warning #FFD700) kendi
# luminansinda birakiliyor (cizilmis serit ortalamasi 0,436) ve asagi dogru
# 1,75 adimla iniliyor. Tersi denendi ve L4 hedefi altin hue'suyla
# ulasilamadi; kalibrasyon cerceveyi beyaza itiyordu.
TILE_LADDER = {1: 0.0396, 2: 0.1067, 3: 0.2243, 4: 0.4300}   # cizilmis serit luminansi
TILE_CORE_L = 0.105                                       # ic alan (sabit)
TILE_EMPTY_L = 0.005                                      # bos hucre kuyusu
TILE_WHITE_MAX_L = 0.183                                  # beyaz 4,5:1 tavani

# Seviye -> palet rolu BURADA YAZILI DEGIL. 2.4'te laboratuvar vitrinindeki
# sisenin sivisi ayni rengi tasiyor, yani renk calisma zamaninda da gerekli;
# tablo Assets/Scripts/Core/TileLevelPalette.cs'e tasindi ve buradan OKUNUYOR
# (ayni yon NexumTheme.cs icin zaten gecerliydi). Degerler degismedi.
TILE_LEVEL_ROLES = load_tile_level_roles()

TILE_LEVELS = {
    1: dict(notch=0, border=7,  sheen=0.10, hue=TILE_LEVEL_ROLES.get(1), material="mat"),
    2: dict(notch=1, border=8,  sheen=0.22, hue=TILE_LEVEL_ROLES.get(2), material="fircalanmis"),
    3: dict(notch=2, border=9,  sheen=0.34, hue=TILE_LEVEL_ROLES.get(3), material="fircalanmis"),
    4: dict(notch=3, border=11, sheen=0.48, hue=TILE_LEVEL_ROLES.get(4), material="parlak"),
}

# Tablonun iki yani ayni seviyelerden olusmali: C# tarafina besinci bir rol
# eklenip uretec guncellenmezse .get(5) hic sorulmaz ve sapma SESSIZ kalirdi.
if sorted(TILE_LEVEL_ROLES) != sorted(TILE_LEVELS):
    raise SystemExit("TileLevelPalette.cs %d seviye tanimliyor, uretec %d bekliyor"
                     % (len(TILE_LEVEL_ROLES), len(TILE_LEVELS)))

TILE_CORE = hedefe_cek(PAL["cardBackground"], TILE_CORE_L)
TILE_EMPTY = hedefe_cek(PAL["cardBackground"], TILE_EMPTY_L)

# Ilk tahmin; asagidaki kalibrasyon bunu CIZILMIS sonuca gore duzeltir.
for _s, _c in TILE_LEVELS.items():
    _c["frame"] = hedefe_cek(PAL[_c["hue"]], TILE_LADDER[_s])

TILE_STATES = {
    "normal":     dict(edge=1.00, core=1.00, halo=0.00, accent=None),
    "selected":   dict(edge=1.15, core=1.18, halo=0.80, accent="primaryBright"),
    "merging":    dict(edge=1.25, core=1.70, halo=1.00, accent="textPrimary"),
    # YENI DOGAN TASIN GOREVI KENDINI DUYURMAK. Ilk surumde normal'den
    # SONUKTU (0.72 / 0.70) ve tas gorulmeden birlesiyordu; tersine cevrildi.
    # Calisma zamaninda bu sprite dogum animasyonu suresince gosterilip
    # normale doner — SURE DEGISMEZ, yalnizca gorsel.
    "newborn":    dict(edge=1.30, core=1.45, halo=0.70, accent="primaryBright"),
    "discovered": dict(edge=1.10, core=1.10, halo=0.55, accent="warning"),
}


def _beyaz_icin_kis(renk):
    """Durum carpani ic alani beyazin okunamayacagi kadar acarsa geri ceker.

    "merging" core carpani 1,70; ham uygulandiginda ic alan L=0,33'e cikiyor
    ve beyaz metin 2,8:1'e dusuyordu. Tavan TILE_WHITE_MAX_L ile sabit.
    """
    if luminans(renk) <= TILE_WHITE_MAX_L:
        return renk
    return hedefe_cek(renk, TILE_WHITE_MAX_L)


def tile(size, level, state):
    """Tek tas sprite'i. Metin YOK - formul TMP etiketi olarak ustune gelir.

    Katmanlar (disaridan ice):
      hale (durum) · cerceve + malzeme bezeli · kose centikleri ·
      kuyu golgesi (SERIT ICINDE) · IC ALAN (duz, sabit olcu, sabit renk)
    """
    cfg = TILE_LEVELS[level]
    st = TILE_STATES[state]

    S = size * SS
    chamfer = int(size * 0.13 * SS)
    bw = int(cfg["border"] * SS * size / 256.0)
    band = int(round(TILE_BAND * S))         # susleme seridi kalinligi
    img = Image.new("RGBA", (S, S), CLEAR)

    edge_col = tuple(min(255, int(c * st["edge"])) for c in cfg["frame"])
    ic_col = _beyaz_icin_kis(
        tuple(min(255, int(c * (1.0 + (st["core"] - 1.0) * 0.35))) for c in TILE_CORE))

    govde = body_mask(S, S, 0, chamfer)
    ic_maske = inner_mask(S, S, 0, chamfer, band)     # IC ALAN: her seviyede ayni
    bos = Image.new("L", (S, S), 0)

    # --- dis hale (durum)
    if st["halo"] > 0:
        hcol = PAL[st["accent"]] if st["accent"] else edge_col
        g = glow(govde, int(size * 0.05 * SS), st["halo"])
        g = Image.composite(bos, g, govde)
        kat = Image.new("RGBA", (S, S), hcol + (0,))
        kat.putalpha(g.point(lambda x: int(x * 0.75)))
        img = Image.alpha_composite(img, kat)

    # --- SERIT ZEMINI: susleme seridi dogrudan SEVIYE RENGI.
    # Onceki surumde burasi mix(edge_col, siyah, 0.45) idi; seridin
    # ortalama luminansi seviye renginden kopuyor ve komsu seviyeler
    # 1,48:1'e kadar sikisiyordu (olcum raporda). Zemin seviye rengi
    # olunca serit ortalamasi dogrusal olarak kontrol edilebiliyor.
    taban = Image.new("RGBA", (S, S), edge_col + (0,))
    taban.putalpha(govde)
    img = Image.alpha_composite(img, taban)

    # --- CERCEVE: dis kenardaki metal serit
    cerceve = ring_mask(S, S, 0, chamfer, bw)
    kat = Image.new("RGBA", (S, S), edge_col + (0,))
    kat.putalpha(cerceve)
    img = Image.alpha_composite(img, kat)

    # bezel: malzeme farki burada (mat / fircalanmis / parlak)
    malzeme = {"mat": 0.40, "fircalanmis": 0.62, "parlak": 0.88}[cfg["material"]]
    yari = Image.new("L", (S, S), 0)
    ImageDraw.Draw(yari).rectangle([0, 0, S, S // 2], fill=255)

    kat = Image.new("RGBA", (S, S), mix(edge_col, (255, 255, 255), 0.62) + (0,))
    kat.putalpha(Image.composite(cerceve, bos, yari).point(lambda x: int(x * malzeme)))
    img = Image.alpha_composite(img, kat)
    # Alt golge 0.60 -> 0.42: eski deger seridin ortalama luminansini o kadar
    # asagi cekiyordu ki L4 hedefi ALTIN HUE ILE ULASILAMIYORDU (kalibrasyon
    # cerceveyi #FFFFFE'ye itiyordu). Golge hala var, merdiven de tavana carpmiyor.
    kat = Image.new("RGBA", (S, S), mix(edge_col, (0, 0, 0), 0.42) + (0,))
    kat.putalpha(Image.composite(bos, cerceve, yari).point(lambda x: int(x * malzeme * 0.9)))
    img = Image.alpha_composite(img, kat)

    # --- ince spekuler vurgu: ust kenarda dar parlama seridi
    sp = max(2, bw // 4)
    sperit = Image.new("L", (S, S), 0)
    ImageDraw.Draw(sperit).rectangle([0, int(bw * 0.22), S, int(bw * 0.22) + sp], fill=255)
    sperit = Image.composite(sperit, bos, govde)
    kat = Image.new("RGBA", (S, S), (255, 255, 255, 0))
    kat.putalpha(sperit.point(lambda x: int(x * cfg["sheen"])))
    img = Image.alpha_composite(img, kat)

    # --- KOSE CENTIGI: seviye SAYIDAN okunur (renksiz sinyal).
    # Centik SERIT ICINDE kalir: uzunlugu band - bw ile sinirli.
    if cfg["notch"] > 0:
        d = ImageDraw.Draw(img)
        kal = max(2, int(bw * 0.5))
        pay = int(bw * 1.5)
        boy = max(kal, int((band - pay) * 0.70))
        ara = int(kal * 2.4)
        ccol = mix(edge_col, PAL["textPrimary"], 0.5) + (245,)
        for sx, sy in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
            for i in range(cfg["notch"]):
                o = pay + i * ara
                x = o if sx > 0 else S - o
                y = pay if sy > 0 else S - pay
                d.line([(x, y), (x, y + sy * boy)], fill=ccol, width=kal)

    # --- KUYU GOLGESI: ic alanin HEMEN DISINDA, serit icinde.
    # Ic alana girmez; boylece duz alan olcusu seviyeden bagimsiz kalir.
    golge_kal = max(2, band // 4)
    golge = Image.composite(bos, inner_mask(S, S, 0, chamfer, band - golge_kal), ic_maske)
    kat = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    kat.putalpha(golge.point(lambda x: int(x * 0.55)))
    img = Image.alpha_composite(img, kat)

    # --- IC ALAN: DUZ dolgu, dort seviyede ayni renk ve ayni olcu
    kat = Image.new("RGBA", (S, S), ic_col + (0,))
    kat.putalpha(ic_maske)
    img = Image.alpha_composite(img, kat)

    return img.resize((size, size), Image.LANCZOS)


def serit_luminansi(size, level, state="normal"):
    """Cizilmis tasin susleme seridinin ortalama luminansi.

    Kabul kriteri bu deger uzerinden olculur: hue, bezel ve malzeme
    kompozisyondan SONRA ne verirse o. Nihai PNG'den olcumle birebir ayni
    tanim (Assets/Tests/PlayMode/TileContrastTests.cs ve raporda da bu).
    """
    im = tile(size, level, state).convert("RGBA")
    px = im.load()
    w, h = im.size
    ic = int(round(w * TILE_BAND))
    t = [0, 0, 0]
    n = 0
    for y in range(h):
        for x in range(w):
            if ic <= x < w - ic and ic <= y < h - ic:
                continue
            q = px[x, y]
            if q[3] < 200:
                continue
            t[0] += q[0]
            t[1] += q[1]
            t[2] += q[2]
            n += 1
    return luminans(tuple(v // n for v in t))


def kalibre_et(size=128, tur=22):
    """Seviye renklerini, CIZILMIS seridin luminansi merdivene otursun diye
    ayarlar. Bezel ve malzeme kompozisyonu luminansi kaydirdigi icin ham
    hue'yu hedefe cekmek yetmiyordu (L2<->L3 1,48:1 olculmustu)."""
    for sev, hedef in TILE_LADDER.items():
        taban = PAL[TILE_LEVELS[sev]["hue"]]
        lo, hi = 0.002, 0.999
        for _ in range(tur):
            orta = (lo + hi) / 2
            TILE_LEVELS[sev]["frame"] = hedefe_cek(taban, orta)
            if serit_luminansi(size, sev) < hedef:
                lo = orta
            else:
                hi = orta
        TILE_LEVELS[sev]["frame"] = hedefe_cek(taban, (lo + hi) / 2)


def tile_empty(size):
    """Bos hucre: cerceve yok, ic alan yok — sadece koyu bir kuyu.

    Olcum (madde 2.4): bos kuyu ile dolu tasin ic alani arasinda >= 2,5:1.
    """
    S = size * SS
    chamfer = int(size * 0.13 * SS)
    band = int(round(TILE_BAND * S))
    img = Image.new("RGBA", (S, S), CLEAR)
    govde = body_mask(S, S, 0, chamfer)
    bos = Image.new("L", (S, S), 0)

    kat = Image.new("RGBA", (S, S), TILE_EMPTY + (0,))
    kat.putalpha(govde)
    img = Image.alpha_composite(img, kat)

    # Ustte ic golge, altta cok hafif vurgu: cukur hissi.
    # Gecis DIKEY GRADYAN; sert yari-yariya maske tam orta yukseklikte
    # gorunur bir dikis birakiyordu (gri tonlamada daha da belli oluyordu).
    ust = Image.linear_gradient("L").resize((S, S)).point(lambda v: 255 - v)
    alt = Image.linear_gradient("L").resize((S, S))
    kenar = Image.composite(bos, govde, inner_mask(S, S, 0, chamfer, band))

    kat = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    kat.putalpha(Image.composite(kenar, bos, ust).point(lambda x: int(x * 0.75)))
    img = Image.alpha_composite(img, kat)

    kat = Image.new("RGBA", (S, S), mix(TILE_EMPTY, (255, 255, 255), 0.30) + (0,))
    kat.putalpha(Image.composite(kenar, bos, alt).point(lambda x: int(x * 0.35)))
    img = Image.alpha_composite(img, kat)

    return img.resize((size, size), Image.LANCZOS)



def uret_taslar(manifest):
    klasor = os.path.join(OUT, "tiles")
    os.makedirs(klasor, exist_ok=True)
    kayit = {}

    kalibre_et()
    for sev in sorted(TILE_LEVELS):
        print("  tas L%d serit luminansi %.4f (hedef %.3f)  cerceve #%02X%02X%02X"
              % (sev, serit_luminansi(256, sev), TILE_LADDER[sev],
                 *TILE_LEVELS[sev]["frame"]))

    for boy in TILE_SIZES:
        for seviye in TILE_LEVELS:
            for durum in TILE_STATES:
                img = tile(boy, seviye, durum)
                dosya = "tile_L%d_%s_%d.png" % (seviye, durum, boy)
                img.save(os.path.join(klasor, dosya))
                kayit[dosya] = {"tip": "sabit", "boyut": [boy, boy], "seviye": seviye,
                                "durum": durum, "border": [0, 0, 0, 0]}

        dosya = "tile_empty_%d.png" % boy
        tile_empty(boy).save(os.path.join(klasor, dosya))
        kayit[dosya] = {"tip": "sabit", "boyut": [boy, boy], "seviye": 0,
                        "durum": "empty", "border": [0, 0, 0, 0]}

    manifest["taslar"] = {
        "aciklama": "Iki katmanli: dis metal tutucu + ic duz numune alani. "
                    "IC ALAN DORT SEVIYEDE DE AYNI olcude ve ayni renkte; "
                    "seviye merdiveni metnin olmadigi CERCEVEDE tasiniyor "
                    "(centik sayisi 0/1/2/3, kalinlik, malzeme, luminans). "
                    "Renk tek basina ayirt edici degil: gri tonlamada da ayrisir.",
        "ic_alan_orani": TILE_CONTENT,
        "merdiven_luminans": dict((str(k), v) for k, v in TILE_LADDER.items()),
        "ic_alan_luminans": TILE_CORE_L,
        "bos_hucre_luminans": TILE_EMPTY_L,
        "seviyeler": dict((str(k), dict((a, b) for a, b in v.items() if a != "frame"))
                          for k, v in TILE_LEVELS.items()),
        "sprites": kayit,
    }
    print("taslar: %d sprite -> %s" % (len(kayit), klasor))



# ======================================================================
# LABORATUVARIM VITRINI (2.4) - raf, sise, ampul, bos yuva
# ======================================================================
# YENI GORSEL DIL ACILMADI: pah olcusu, kenarlik kalinligi ve bezel Metal
# kitinin (varyant C) kendi degerlerinden gelir; plaka ve bos yuva
# renkleri TASIN kalibre edilmis degerlerini (TILE_CORE / TILE_EMPTY)
# paylasir.
#
# SIVI AYRI BIR SPRITE ve DUZ BEYAZ cizilir: rengi calisma zamaninda
# Image.color ile verilir ve TileLevelPalette'ten gelir (seviye renginin
# tek kaynagi). Boylece seviye basina ayri sise sprite'i uretmek
# gerekmiyor ve renk iki yerde tanimlanmiyor.
#
# SISE ve AMPUL AYNI KUTUDA, AYNI GOVDEDE ve AYNI PLAKADA: raf hizasi ve
# formul etiketinin yeri tur degistirince KAYMAZ. Ayrim USTTE:
#   sise  -> metal kapak (acilip kapanabilir)
#   ampul -> cekilip muhurlenmis cam uc + muhur bilezigi, KAPAK YOK
# Renk tek basina ayirt edici degil (tas dilindeki kural): ucun silueti
# ve yuvadaki "kararsiz ara urun" etiketi iki ayri sinyaldir.

VITRIN_SLOT = (240, 320)       # birim: yuvanin grafik alani

# KAYNAK OLCUSU 1,5x BIRIM (360x480), 2x DEGIL.
#
# Doku import kurali maxTextureSize'i "en buyuk kullanimin 1,5 kati" ile
# baglar ve kit sprite'larinda bu deger 512. 2x (480x640) kaynak 512'yi
# ASARDI: ayar kaynagi kisitlar, validator uyarirdi. 1,5x hem 512'nin
# altinda kalir hem de en genis ekranda (1440) hala KUCULTME olur:
# 240 birim orada 320 piksel, kaynak 360.
VITRIN_OUT = (360, 480)

V_BODY = (40, 200, 108, 310)   # sise govdesi: x0, x1, y0, y1
V_BODY_CHAMFER = 16

# AMPUL GOVDESI DAHA DAR. Ilk denemede sise govdesiyle ayniydi ve dar
# boyunla arasindaki omuz neredeyse yatay bir kama oluyordu: huni ya da
# mum gibi okunuyordu (on izlemede goruldu). Ampul gercekten de ince
# govdeli bir kaptir; dar govde hem dogru hem okunur.
V_AMP_BODY = (64, 176, 116, 310)
V_AMP_BODY_CHAMFER = 12

V_CAP = (84, 156, 0, 34)       # sise kapagi (metal)
V_NECK = (98, 142, 30, 72)     # sise boynu

# Ampulun ustu: cekilip ERITILEREK KAPATILMIS cam. Sivri bir uc degil,
# DUZ ve dar bir kutuk — kapatilmis olmanin okunabilir isareti bu.
V_TIP_X = (116, 124)           # kutugun genisligi (duz tepe)
V_TIP_TOP_Y = 14
V_AMP_NECK_X = (108, 132)      # boyun
V_AMP_TAPER_Y = 46             # boyun -> kutuk gecisi
V_AMP_NECK_Y = 92              # boynun omuza baglandigi yer

V_LIQUID_TOP = 136             # sise doluluk cizgisi
V_AMP_LIQUID_TOP = 142         # ampul (govdesi daha asagida basliyor)
V_LIQUID_BOTTOM = 308

# Plaka: formul TMP etiketinin zemini. DIKEY YERI IKISINDE DE AYNI, yani
# vitrinde formul satiri tur degistirince kaymiyor; yalnizca genislik
# govdeye uyuyor. Kurucu etiket kutusunu buradan alir.
V_PLATE = (56, 184, 188, 258)
V_AMP_PLATE = (76, 164, 188, 258)
V_PLATE_CHAMFER = 8

V_SHELF = (420, 48)


def _vs(x):
    """Birim -> cizim pikseli (SS kati)."""
    return int(round(x * SS))


def vitrin_govdesi(kind):
    """Turun govde dikdortgeni ve pah olcusu."""
    if kind == "bottle":
        return V_BODY, V_BODY_CHAMFER
    return V_AMP_BODY, V_AMP_BODY_CHAMFER


def vitrin_plakasi(kind):
    """Turun formul plakasi (birim). Kurucu TMP kutusunu buradan olcer."""
    return V_PLATE if kind == "bottle" else V_AMP_PLATE


def vitrin_silueti(kind):
    """Cam govdenin TEK PARCA konturu (birim koordinat).

    Tek polygon olmasi onemli: kontur `outline` ile tek seferde cizilince
    boyun/omuz birlesme yerlerinde ic dikis cizgisi olusmuyor.
    """
    (bx0, bx1, by0, by1), c = vitrin_govdesi(kind)
    govde_sag = [(bx1, by0), (bx1, by1 - c), (bx1 - c, by1)]
    govde_sol = [(bx0 + c, by1), (bx0, by1 - c), (bx0, by0)]

    if kind == "bottle":
        nx0, nx1, ny0, ny1 = V_NECK
        ust = [(nx0, ny0), (nx1, ny0), (nx1, ny1)]
        kapanis = [(nx0, ny1)]
    else:
        tx0, tx1 = V_TIP_X
        nx0, nx1 = V_AMP_NECK_X
        ust = [(tx0, V_TIP_TOP_Y), (tx1, V_TIP_TOP_Y),
               (nx1, V_AMP_TAPER_Y), (nx1, V_AMP_NECK_Y)]
        kapanis = [(nx0, V_AMP_NECK_Y), (nx0, V_AMP_TAPER_Y)]

    return ust + govde_sag + govde_sol + kapanis


def _v_mask(W, H, pts, outline_px=0):
    """Verilen konturun dolgu ya da kontur maskesi (L kanali)."""
    m = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(m)
    nokta = [(_vs(x), _vs(y)) for x, y in pts]
    if outline_px > 0:
        d.polygon(nokta, fill=0, outline=255, width=outline_px)
    else:
        d.polygon(nokta, fill=255)
    return m


def _v_liquid_mask(W, H, kind):
    """Sivi: govdenin IC maskesinin doluluk cizgisi altinda kalan kismi."""
    bw = max(1, int(VARIANTS["C"]["border"] * SS))
    (x0, x1, y0, y1), c = vitrin_govdesi(kind)

    ic = Image.new("L", (W, H), 0)
    ic.paste(inner_mask(_vs(x1 - x0), _vs(y1 - y0), 0, _vs(c), bw),
             (_vs(x0), _vs(y0)))

    ust = V_LIQUID_TOP if kind == "bottle" else V_AMP_LIQUID_TOP
    bant = Image.new("L", (W, H), 0)
    ImageDraw.Draw(bant).rectangle([0, _vs(ust), W, _vs(V_LIQUID_BOTTOM)], fill=255)
    return Image.composite(ic, Image.new("L", (W, H), 0), bant)


def _v_cikti(img):
    return img.resize(VITRIN_OUT, Image.LANCZOS)


def vitrin_sivi(kind):
    """Sivi sprite'i: DUZ BEYAZ, alfa 255.

    Neden duz: calisma zamaninda Image.color ile boyaniyor, yani ciktiya
    tam olarak TileLevelPalette.Of(level) rengi dusuyor. Icine parlaklik
    gecisi konsaydi "sivinin rengi seviye rengidir" iddiasi olculemez
    olurdu (hangi piksel?). Menisk ve cam parlamasi CAM sprite'indedir.
    """
    W, H = _vs(VITRIN_SLOT[0]), _vs(VITRIN_SLOT[1])
    img = Image.new("RGBA", (W, H), (255, 255, 255, 0))
    img.putalpha(_v_liquid_mask(W, H, kind))
    return _v_cikti(img)


def vitrin_cam(kind):
    """Cam sprite'i: kontur, kapak/muhur, menisk, parlama ve plaka.

    Govdenin ici SAYDAM kalir (sivi arkadan gorunur); yalnizca PLAKA
    opaktir, cunku formul TMP etiketi onun uzerine biniyor ve beyaz
    metnin kontrasti sivinin rengine BAGLI OLMAMALI. Plaka rengi tasin
    ic alani ile ayni (TILE_CORE): o deger beyaz icin 4,5:1 tavanina gore
    kalibre edilmisti.
    """
    v = VARIANTS["C"]
    W, H = _vs(VITRIN_SLOT[0]), _vs(VITRIN_SLOT[1])
    bw = max(1, int(v["border"] * SS))

    pts = vitrin_silueti(kind)
    siluet = _v_mask(W, H, pts)
    kontur = _v_mask(W, H, pts, outline_px=bw)

    img = Image.new("RGBA", (W, H), CLEAR)

    # --- dis parilti (kitin kendi degerleri)
    g = glow(siluet, v["glow_radius"] * SS, v["glow"])
    g = Image.composite(Image.new("L", (W, H), 0), g, siluet)
    kat = Image.new("RGBA", (W, H), PAL["secondary"] + (0,))
    kat.putalpha(g.point(lambda x: min(255, int(x * 0.55))))
    img = Image.alpha_composite(img, kat)

    # --- cam govde: cok sonuk dolgu (bos sise de cam gibi okunsun)
    kat = Image.new("RGBA", (W, H), PAL["secondary"] + (0,))
    kat.putalpha(siluet.point(lambda x: int(x * 0.10)))
    img = Image.alpha_composite(img, kat)

    # --- menisk: sivinin ust yuzeyi (sivi sprite'i duz oldugu icin BURADA)
    dolu = V_LIQUID_TOP if kind == "bottle" else V_AMP_LIQUID_TOP
    menisk = Image.new("L", (W, H), 0)
    ImageDraw.Draw(menisk).rectangle([0, _vs(dolu - 2), W, _vs(dolu + 2)], fill=255)
    menisk = Image.composite(menisk, Image.new("L", (W, H), 0), siluet)
    kat = Image.new("RGBA", (W, H), (255, 255, 255, 0))
    kat.putalpha(menisk.point(lambda x: int(x * 0.55)))
    img = Image.alpha_composite(img, kat)

    # --- cam parlamasi: sol ic kenarda dikey serit
    (x0, x1, y0, y1), _ = vitrin_govdesi(kind)
    parlama = Image.new("L", (W, H), 0)
    ImageDraw.Draw(parlama).rectangle(
        [_vs(x0 + 18), _vs(y0 + 16), _vs(x0 + 30), _vs(y1 - 36)], fill=255)
    parlama = Image.composite(parlama, Image.new("L", (W, H), 0), siluet)
    parlama = parlama.filter(ImageFilter.GaussianBlur(3 * SS))
    kat = Image.new("RGBA", (W, H), (255, 255, 255, 0))
    kat.putalpha(parlama.point(lambda x: int(x * 0.45)))
    img = Image.alpha_composite(img, kat)

    # --- cam konturu
    kat = Image.new("RGBA", (W, H), PAL["secondary"] + (0,))
    kat.putalpha(kontur.point(lambda x: int(x * 0.92)))
    img = Image.alpha_composite(img, kat)

    # --- ust: SISEDE metal kapak, AMPULDE hic metal yok.
    #
    # Ampule once gumus bir muhur bilezigi konmustu; on izlemede cam ucun
    # ustunde duran bir mum fitili gibi okundu. Asil isaret zaten
    # METALIN YOKLUGU: sise acilip kapanabilir (kapak), ampul eritilerek
    # KAPATILMIS (cekilmis cam kutuk, kapak yok). Ucun tepesine erimis
    # camin parlamasi konuyor.
    d = ImageDraw.Draw(img)
    if kind == "bottle":
        gumus = PAL["metalSilver"]
        cx0, cx1, cy0, cy1 = V_CAP
        orta = (cy0 + cy1) / 2.0
        d.rectangle([_vs(cx0), _vs(cy0), _vs(cx1), _vs(orta)],
                    fill=mix(gumus, (255, 255, 255), 0.45) + (255,))
        d.rectangle([_vs(cx0), _vs(orta), _vs(cx1), _vs(cy1)],
                    fill=mix(gumus, (0, 0, 0), 0.35) + (255,))
    else:
        tx0, tx1 = V_TIP_X
        d.rectangle([_vs(tx0), _vs(V_TIP_TOP_Y), _vs(tx1), _vs(V_TIP_TOP_Y + 5)],
                    fill=(255, 255, 255, 215))

    # --- PLAKA: formulun zemini (opak, tasin ic alaniyla ayni renk)
    px0, px1, py0, py1 = vitrin_plakasi(kind)
    plaka = Image.new("L", (W, H), 0)
    plaka.paste(body_mask(_vs(px1 - px0), _vs(py1 - py0), 0, _vs(V_PLATE_CHAMFER)),
                (_vs(px0), _vs(py0)))
    kat = Image.new("RGBA", (W, H), TILE_CORE + (0,))
    kat.putalpha(plaka)
    img = Image.alpha_composite(img, kat)

    plakaKenar = Image.new("L", (W, H), 0)
    plakaKenar.paste(ring_mask(_vs(px1 - px0), _vs(py1 - py0), 0,
                               _vs(V_PLATE_CHAMFER), max(1, bw // 2)),
                     (_vs(px0), _vs(py0)))
    kat = Image.new("RGBA", (W, H), PAL["secondary"] + (0,))
    kat.putalpha(plakaKenar.point(lambda x: int(x * 0.70)))
    img = Image.alpha_composite(img, kat)

    return _v_cikti(img)


def vitrin_bos_yuva():
    """Uretilmemis bilesigin yuvasi: SILUET. Formul YOK (kesfi bozmasin).

    Siluet sisenin kendi konturu; dolgu rengi tasin BOS HUCRE kuyusuyla
    ayni (TILE_EMPTY), kontur sonuk metin rolunde (textMuted). Boylece
    "burasi dolacak" denir, ne ile dolacagi soylenmez — defterin
    "? + ? -> ?" diliyle ayni.
    """
    W, H = _vs(VITRIN_SLOT[0]), _vs(VITRIN_SLOT[1])
    pts = vitrin_silueti("bottle")
    siluet = _v_mask(W, H, pts)
    bw = max(1, int(VARIANTS["C"]["border"] * SS) // 2)
    kontur = _v_mask(W, H, pts, outline_px=bw)

    img = Image.new("RGBA", (W, H), CLEAR)

    kat = Image.new("RGBA", (W, H), TILE_EMPTY + (0,))
    kat.putalpha(siluet.point(lambda x: int(x * 0.92)))
    img = Image.alpha_composite(img, kat)

    # Kontur TAM OPAK: ilk denemede 0,80 alfa ile textMuted, koyu dolgunun
    # uzerinde kaybolmustu ve yuva "delik" gibi okunuyordu (on izlemede
    # olculdu). Yuva bos ama VAR; sinirini gostermesi gerekiyor.
    kat = Image.new("RGBA", (W, H), PAL["textMuted"] + (0,))
    kat.putalpha(kontur)
    img = Image.alpha_composite(img, kat)

    return _v_cikti(img)


def vitrin_raf(variant):
    """Raf tahtasi: 9-slice, YATAYDA gerilir.

    Kitin kendi cercevesinden turetilir; uzerine iki serit eklenir: ustte
    isik alan raf YUZEYI, altta on dudak golgesi. Ikisi de KENAR
    SERIDINDE kalir, yani gerilince bozulmaz.
    """
    w, h = V_SHELF
    img = frame(w, h, variant, "normal", role="ghost", fill_role="panelBackground")

    v = VARIANTS[variant]
    bw = max(1, int(v["border"]))
    ic = inner_mask(w, h, 0, v["corner_size"], bw)

    yuzey = Image.new("L", (w, h), 0)
    ImageDraw.Draw(yuzey).rectangle([0, bw, w, bw + 3], fill=255)
    yuzey = Image.composite(yuzey, Image.new("L", (w, h), 0), ic)
    kat = Image.new("RGBA", (w, h), PAL["secondary"] + (0,))
    kat.putalpha(yuzey.point(lambda x: int(x * 0.55)))
    img = Image.alpha_composite(img, kat)

    dudak = Image.new("L", (w, h), 0)
    ImageDraw.Draw(dudak).rectangle([0, h - bw - 5, w, h - bw], fill=255)
    dudak = Image.composite(dudak, Image.new("L", (w, h), 0), ic)
    kat = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    kat.putalpha(dudak.point(lambda x: int(x * 0.45)))
    img = Image.alpha_composite(img, kat)

    return img


def uret_vitrin(variant, klasor, kayit, manifest):
    """Vitrin sprite'larini uretir ve manifest kaydina yazar."""
    boy = list(VITRIN_OUT)

    for kind, ad in (("bottle", "lab_bottle"), ("ampoule", "lab_ampoule")):
        vitrin_cam(kind).save(os.path.join(klasor, ad + "_glass.png"))
        kayit[ad + "_glass.png"] = {
            "tip": "sabit", "boyut": boy, "border": [0, 0, 0, 0], "tur": kind,
        }
        vitrin_sivi(kind).save(os.path.join(klasor, ad + "_liquid.png"))
        kayit[ad + "_liquid.png"] = {
            "tip": "sabit", "boyut": boy, "border": [0, 0, 0, 0], "tur": kind,
            "not": "DUZ BEYAZ; rengini calisma zamaninda TileLevelPalette verir",
        }

    vitrin_bos_yuva().save(os.path.join(klasor, "lab_slot_empty.png"))
    kayit["lab_slot_empty.png"] = {"tip": "sabit", "boyut": boy, "border": [0, 0, 0, 0]}

    vitrin_raf(variant).save(os.path.join(klasor, "lab_shelf.png"))
    pay = border_payi(variant, V_SHELF[0], V_SHELF[1])
    kayit["lab_shelf.png"] = {"tip": "9slice", "boyut": list(V_SHELF), "border": [pay] * 4}

    # GEOMETRI MANIFESTE YAZILIR. Formul etiketinin yeri cizimin icinde
    # tanimli; kurucu ayni sayilari ELLE yazsaydi plaka kaydiginda etiket
    # yerinde kalirdi. Olculer BIRIM (yuva kutusu VITRIN_SLOT olcusunde
    # cizildiginde gecerli); kurucu kendi yuva olcusune oranlar.
    manifest["vitrin"] = {
        "aciklama": "Laboratuvarim vitrini (2.4): raf, sise, ampul, bos yuva. "
                    "Sivi AYRI sprite ve duz beyaz; rengini calisma zamaninda "
                    "TileLevelPalette verir. Sise ve ampul ayni kutuda, plakanin "
                    "DIKEY yeri ayni.",
        "yuva": list(VITRIN_SLOT),
        "kaynak": list(VITRIN_OUT),
        "plaka": {
            "bottle": list(V_PLATE),
            "ampoule": list(V_AMP_PLATE),
        },
        "govde": {
            "bottle": list(V_BODY),
            "ampoule": list(V_AMP_BODY),
        },
        "raf": list(V_SHELF),
    }

    return 6


def uret():
    manifest = {"varyantlar": {}, "not": "border = [sol, alt, sag, ust] (Unity spriteBorder sirasi)"}

    for vk in ACTIVE_VARIANTS:
        v = VARIANTS[vk]
        klasor = os.path.join(OUT, vk)
        os.makedirs(klasor, exist_ok=True)
        kayit = {"ad": v["ad"], "aciklama": v["aciklama"], "sprites": {}}

        for ad, tip, w, h, ek in COMPONENTS:
            for durum in STATES:
                img = frame(w, h, vk, durum, **ek)
                dosya = "%s_%s.png" % (ad, durum)
                img.save(os.path.join(klasor, dosya))
                pay = border_payi(vk, w, h)
                kayit["sprites"][dosya] = {
                    "tip": "9slice", "boyut": [w, h], "border": [pay, pay, pay, pay],
                }

        for durum in STATES:
            img = icon_button(96, vk, durum)
            dosya = "icon_button_%s.png" % durum
            img.save(os.path.join(klasor, dosya))
            kayit["sprites"][dosya] = {"tip": "sabit", "boyut": [96, 96], "border": [0, 0, 0, 0]}

            for dolu, etiket in ((False, "empty"), (True, "full")):
                img = star(72, dolu, vk, durum)
                dosya = "star_%s_%s.png" % (etiket, durum)
                img.save(os.path.join(klasor, dosya))
                kayit["sprites"][dosya] = {"tip": "sabit", "boyut": [72, 72], "border": [0, 0, 0, 0]}

            for acik, etiket in ((False, "off"), (True, "on")):
                img = toggle(120, 56, vk, acik, durum)
                dosya = "toggle_%s_%s.png" % (etiket, durum)
                img.save(os.path.join(klasor, dosya))
                kayit["sprites"][dosya] = {"tip": "sabit", "boyut": [120, 56], "border": [0, 0, 0, 0]}

        for durum in ("locked", "open", "done"):
            img = level_node(140, durum, vk)
            dosya = "level_node_%s.png" % durum
            img.save(os.path.join(klasor, dosya))
            kayit["sprites"][dosya] = {"tip": "sabit", "boyut": [140, 140], "border": [0, 0, 0, 0]}

        # --- malzeme cerceveleri (rutbe + rozet kademesi)
        for ad, rol, durum in MATERIALS:
            img = frame(MATERIAL_SIZE, MATERIAL_SIZE, vk, durum,
                        role=rol, fill_role="panelBackground")
            dosya = ad + ".png"
            img.save(os.path.join(klasor, dosya))
            mpay = border_payi(vk, MATERIAL_SIZE, MATERIAL_SIZE)
            kayit["sprites"][dosya] = {
                "tip": "9slice", "boyut": [MATERIAL_SIZE, MATERIAL_SIZE],
                "border": [mpay] * 4, "malzeme": rol, "durum": durum,
            }

        # --- laboratuvar vitrini (2.4): raf, sise, ampul, bos yuva
        uret_vitrin(vk, klasor, kayit["sprites"], manifest)

        img = ring(256, vk)
        img.save(os.path.join(klasor, "ring_progress.png"))
        kayit["sprites"]["ring_progress.png"] = {"tip": "sabit", "boyut": [256, 256], "border": [0, 0, 0, 0]}

        img = lock_overlay(128, vk)
        img.save(os.path.join(klasor, "lock_overlay.png"))
        kayit["sprites"]["lock_overlay.png"] = {"tip": "sabit", "boyut": [128, 128], "border": [0, 0, 0, 0]}

        # Kaydirici: iz + dolgu + topuz
        img = frame(320, 24, vk, "normal", role="ghost", fill_role="panelBackground")
        img.save(os.path.join(klasor, "slider_track.png"))
        spay = border_payi(vk, 320, 24)
        kayit["sprites"]["slider_track.png"] = {"tip": "9slice", "boyut": [320, 24], "border": [spay] * 4}
        img = frame(320, 24, vk, "selected", role="primary", fill_role="primary")
        img.save(os.path.join(klasor, "slider_fill.png"))
        kayit["sprites"]["slider_fill.png"] = {"tip": "9slice", "boyut": [320, 24], "border": [spay] * 4}
        img = icon_button(56, vk, "normal")
        img.save(os.path.join(klasor, "slider_knob.png"))
        kayit["sprites"]["slider_knob.png"] = {"tip": "sabit", "boyut": [56, 56], "border": [0, 0, 0, 0]}

        manifest["varyantlar"][vk] = kayit
        print("%s (%s): %d sprite -> %s" % (vk, v["ad"], len(kayit["sprites"]), klasor))

    uret_taslar(manifest)

    os.makedirs(OUT, exist_ok=True)
    yol = os.path.join(OUT, "manifest.json")

    # VAR OLAN ANAHTARLAR KORUNUR. generate_icons_family.py manifest'e
    # "simgeler" ve "rozetler" bolumlerini EKLIYOR; burasi dosyayi bastan
    # yazsa o iki bolum sessizce dusuyordu (yalnizca "once kit, sonra
    # simgeler" sirasinda dogru sonuc veriyordu).
    if os.path.exists(yol):
        eski = json.load(open(yol, encoding="utf-8"))
        for k, v in eski.items():
            if k not in manifest:
                manifest[k] = v

    # LF ile yazilir (depo kurali, .gitattributes). Varsayilan metin modu
    # Windows'ta CRLF yaziyor ve manifest her koshuda "degismis" gorunuyordu.
    with open(yol, "w", encoding="utf-8", newline=chr(10)) as f:
        json.dump(manifest, f, ensure_ascii=False, indent=2)
    print("manifest: %s" % os.path.join(OUT, "manifest.json"))
    return manifest


if __name__ == "__main__":
    uret()
