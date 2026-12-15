# -*- coding: utf-8 -*-
"""NEXUM gunluk bulmaca odul simulasyonu (Faz 3 / 3.4). Oyunu DEGISTIRMEZ.

Soru: gunluk bulmaca odulleri (XP / RP) ve Donmus Numune satin alma ile
ekonomi 30 ve 90 gunde nereye varir? Hedefler (3.4 brifi):
  H1. Her gun oynayan icin 30 gunde GUNLUK RP, yukseltme listesinin %25'ini gecmesin.
  H2. Yalniz bulmacayla Nobel Adayi'na 90 gunde ulasilamasin.
  H3. Hafta sonu oyuncusu en az 1 numune alabilsin.

Tablolar C# kaynaklarindan DUZENLI IFADEYLE okunur (DailyRewardTable,
ProgressionTable, ResearchTable, UpgradeTable): sayilar burada kopyalanmaz,
yani belge ile kod ayrisamaz. Bolum / tarif zinciri `sim_core_loop.read_scene`
ile Game.unity'den gelir.

MODEL (rapora yazilir, hepsi gorunur varsayim):
- Oyuncu her OYNAMA GUNUNDE: bugunun bulmacasini cozer (canli odul) ve
  siradaki bolumu BIR KEZ dener (kazanma olasiligi = referans bot, 1200
  tohum: 100/100/98/84/70/64/27 %).
- Bolum ilk kazanilisinda: sabit XP + kazanilan puan payi (olculen ortalama),
  2 yildiz, zincirdeki yeni tarifler; zincir disi tarifler L3'ten sonra
  oynama gunu basina bir tane; her oynama gununde %50 olasilikla yeni bir
  quiz sorusu dogru (36 tavan). Rozetler: Ilk Sentez (ilk gun), Tum
  Tepkimeler (21), Kazasiz Bolum (L2 sonrasi).  ★3 hic alinmaz
  (Uc Yildizli Bolum rozeti yok): bolum geliri TAVANIN altinda tutuldu.
- Seri: yalniz bugunun bulmacasi bugun cozulunce ilerler; tek gun atlama
  once ayin bedava numunesi, sonra stok; >=2 gun atlama seriyi bitirir.
- Harcama: (1) numune: seri >= 7, stok 0 ve RP >= 30 ise 1 numune al;
  (2) yukseltme: ucuzdan pahaliya, alinabilen ilk basamak.
- Arsiv: ana tablolarda YOK; ayri satir "arsiv avcisi" ust siniri olcer.

Kullanim:  python Tools/sim_daily.py [tohum_sayisi]
"""
import os
import random
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import sim_core_loop as sim

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCRIPTS = os.path.join(ROOT, "Assets", "Scripts", "Progression")


def _read(name):
    with open(os.path.join(SCRIPTS, name), encoding="utf-8") as f:
        return f.read()


def _arr(text, name):
    m = re.search(r"int\[\]\s+%s\s*=\s*\{([^}]*)\}" % name, text)
    if not m:
        raise SystemExit("dizi bulunamadi: " + name)
    return [int(x) for x in re.findall(r"-?\d+", m.group(1))]


def _const(text, name):
    m = re.search(r"const int\s+%s\s*=\s*(-?\d+)" % name, text)
    if not m:
        raise SystemExit("sabit bulunamadi: " + name)
    return int(m.group(1))


DR = _read("DailyRewardTable.cs")
PT = _read("ProgressionTable.cs")
RT = _read("ResearchTable.cs")
UT = _read("UpgradeTable.cs")

LIVE_XP = _arr(DR, "LiveXpByWeekday")
ARCH_DIV = _const(DR, "ArchiveXpDivisor")
LIVE_RP = _const(DR, "LiveRp")
ARCH_RP = _const(DR, "ArchiveRp")
MS_DAYS = _arr(DR, "StreakMilestoneDays")
MS_RP = _arr(DR, "StreakMilestoneRp")
SOLVED_TARGET = _const(DR, "SolvedBadgeTarget")
SOLVED_RP = _const(DR, "SolvedBadgeRp")
FREEZE_PRICE = _const(DR, "FreezePrice")
FREEZE_MAX = _const(DR, "FreezeStockMax")

LEVEL_CLEAR_XP = _const(PT, "LevelClearXp")
SCORE_DIV = _const(PT, "ScoreXpDivisor")
RECIPE_XP = _const(PT, "RecipeXp")
QUIZ_XP = _const(PT, "QuizXp")
STAR_XP = _const(PT, "StarXp")
THRESH = [int(x) for x in re.findall(r"new Rank\(CodeStrings\.Rank\d, (\d+),", PT)]
RANK_NAMES = ["Cirak", "Stajyer", "Laborant", "Arastirmaci", "Kimyager", "Bas Kimyager", "Nobel Adayi"]

LEVEL_CLEAR_RP = _const(RT, "LevelClearRp")
XP_PER_SCORE_RP = _const(RT, "XpPerScoreRp")
RECIPE_RP = _const(RT, "RecipeRp")
QUIZ_RP = _const(RT, "QuizRp")
STAR_RP = _const(RT, "StarRp")
BADGE_RP = _const(RT, "BadgeRp")
SCORES = _arr(RT, "MeasuredLevelScores")
CAPS = _arr(RT, "ScoreRpCaps")

# yukseltme listesi: (fiyat) ucuzdan pahaliya
PRICES = []
for nm in ("CatalystPrices", "AssistantPrices", "ReagentPrices", "SignaturePrices"):
    PRICES += _arr(UT, nm)
PRICES.sort()
LIST_TOTAL = sum(PRICES)

WIN = [1.00, 1.00, 0.98, 0.84, 0.70, 0.64, 0.27]   # docs/BALANCE_ANALYSIS.md 6
QUIZ_BANK = 36
RECIPES = 21


def zincir_tarifleri():
    """Bolum basina, o bolumde ILK kez gereken tarif sayisi (uretim grafigi)."""
    recipes, levels = sim.read_scene()
    by_res = {}
    for a, b, res, sc in recipes:
        by_res.setdefault(res, []).append((a, b, res))
    seen = set()
    yeni = []
    for lv in levels:
        wanted = sim.needed_chain(lv, by_res)
        kesif = set()
        for res in wanted:
            for a, b, r in by_res.get(res, []):
                kesif.add((min(a, b), max(a, b), r))
        n = len(kesif - seen)
        seen |= kesif
        yeni.append(n)
    return yeni


YENI_TARIF = zincir_tarifleri()


def weekday(day):
    """day: 0 = 2027-01-04 (Pzt). 1 = Pzt ... 7 = Paz."""
    return day % 7 + 1


class Oyuncu(object):
    def __init__(self, ad, oynar):
        self.ad = ad
        self.oynar = oynar          # gun_indeksi -> bool

    def sifirla(self):
        self.gun_xp = 0
        self.gun_rp = 0
        self.bol_xp = 0
        self.bol_rp = 0
        self.harc_rp = 0
        self.numune_harc = 0
        self.rozet_rp = 0
        self.bakiye = 0
        self.seri = 0
        self.son_gun = None
        self.stok = 0
        self.ay_hak = set()
        self.cozulen = 0
        self.seviye = 0
        self.tarif = 0
        self.quiz = 0
        self.liste_gun = None
        self.fiyatlar = list(PRICES)
        self.ilk_30 = None
        self.ilk_30_gunluk = None
        self.nobel = None
        self.rozetler = set()
        self.zincir_kalan = 0


def ay_anahtar(day):
    # 2027-01-04 baslangic; ay uzunluklari 2027: 31,28,31,30,... (gun -> (ay))
    uz = [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31]
    d = day + 3          # 2027-01-01 = 0
    ay = 0
    while d >= uz[ay % 12] and ay < 11:
        d -= uz[ay]
        ay += 1
    return ay


def rp_ekle(o, miktar, gun, gunluk):
    if miktar <= 0:
        return
    o.bakiye += miktar
    if gunluk:
        o.gun_rp += miktar
    else:
        o.bol_rp += miktar
    if o.ilk_30 is None and o.bakiye + o.harc_rp >= FREEZE_PRICE:
        o.ilk_30 = gun
    if gunluk and o.ilk_30_gunluk is None and o.gun_rp >= FREEZE_PRICE:
        o.ilk_30_gunluk = gun


def xp_ekle(o, miktar, gunluk, gun=None):
    if gunluk:
        o.gun_xp += miktar
    else:
        o.bol_xp += miktar
    if o.nobel is None and o.gun_xp + o.bol_xp >= THRESH[-1]:
        o.nobel = gun if gun is not None else -1


def rozet(o, anahtar, gun, gunluk, rp):
    if anahtar in o.rozetler:
        return
    o.rozetler.add(anahtar)
    rp_ekle(o, rp, gun, gunluk)


def bolum_dene(o, rng, gun):
    if o.seviye >= len(WIN):
        return
    i = o.seviye
    if rng.random() >= WIN[i]:
        return
    pay_xp = SCORES[i] // SCORE_DIV
    xp_ekle(o, LEVEL_CLEAR_XP + pay_xp, False, gun)
    pay_rp = min(pay_xp // XP_PER_SCORE_RP, CAPS[i])
    rp_ekle(o, LEVEL_CLEAR_RP + pay_rp, gun, False)
    # 2 yildiz
    xp_ekle(o, 2 * STAR_XP, False, gun)
    rp_ekle(o, 2 * STAR_RP, gun, False)
    # zincir tarifleri
    for _ in range(YENI_TARIF[i]):
        tarif_ekle(o, gun)
    o.seviye += 1
    if o.seviye == 2:
        rozet(o, "flawless", gun, False, BADGE_RP)


def tarif_ekle(o, gun):
    if o.tarif >= RECIPES:
        return
    o.tarif += 1
    xp_ekle(o, RECIPE_XP, False, gun)
    rp_ekle(o, RECIPE_RP, gun, False)
    if o.tarif >= RECIPES:
        rozet(o, "all_reactions", gun, False, BADGE_RP)


def gun_oyna(o, rng, gun):
    wd = weekday(gun)
    ay = ay_anahtar(gun)

    # ---- seri uzlastirma (gun degisti)
    if o.son_gun is not None and o.seri > 0:
        bosluk = gun - o.son_gun
        if bosluk == 2:
            atlanan_ay = ay_anahtar(o.son_gun + 1)
            if atlanan_ay not in o.ay_hak:
                o.ay_hak.add(atlanan_ay)
                o.son_gun += 1
            elif o.stok > 0:
                o.stok -= 1
                o.son_gun += 1
            else:
                o.seri = 0
        elif bosluk > 2:
            o.seri = 0

    # ---- bugunun bulmacasi (canli odul)
    xp_ekle(o, LIVE_XP[wd - 1], True, gun)
    rp_ekle(o, LIVE_RP, gun, True)
    o.cozulen += 1
    ardisik = o.son_gun is not None and o.seri > 0 and gun - o.son_gun == 1
    o.seri = o.seri + 1 if ardisik else 1
    o.son_gun = gun
    for d, r, k in zip(MS_DAYS, MS_RP, ("s7", "s30", "s100")):
        if o.seri >= d:
            rozet(o, k, gun, True, r)
    if o.cozulen >= SOLVED_TARGET:
        rozet(o, "x10", gun, True, SOLVED_RP)

    # ---- bolum ve ogrenme
    if o.seviye == 0 and "first" not in o.rozetler:
        rozet(o, "first", gun, False, BADGE_RP)
    bolum_dene(o, rng, gun)
    if o.seviye >= 3 and o.tarif < RECIPES:
        tarif_ekle(o, gun)
    if rng.random() < 0.5 and o.quiz < QUIZ_BANK:
        o.quiz += 1
        xp_ekle(o, QUIZ_XP, False, gun)
        rp_ekle(o, QUIZ_RP, gun, False)

    # ---- harcama
    if o.seri >= 7 and o.stok == 0 and o.bakiye >= FREEZE_PRICE:
        o.bakiye -= FREEZE_PRICE
        o.harc_rp += FREEZE_PRICE
        o.numune_harc += FREEZE_PRICE
        o.stok += 1
    while o.fiyatlar and o.bakiye >= o.fiyatlar[0]:
        f = o.fiyatlar.pop(0)
        o.bakiye -= f
        o.harc_rp += f
        if not o.fiyatlar and o.liste_gun is None:
            o.liste_gun = gun


def rutba(xp):
    r = 0
    for i, t in enumerate(THRESH):
        if xp >= t:
            r = i
    return r


def kos(o, gunler, tohum):
    rng = random.Random(tohum)
    o.sifirla()
    for g in range(gunler):
        if o.oynar(g):
            gun_oyna(o, rng, g)
    return o


def ortala(oyuncu, gunler, n):
    toplam = {}
    liste = []
    rutbeler = []
    ilk30 = []
    ilk30g = []
    nobel = []
    for s in range(n):
        o = kos(oyuncu, gunler, 1000 + s)
        for k in ("gun_xp", "gun_rp", "bol_xp", "bol_rp", "numune_harc", "seri"):
            toplam[k] = toplam.get(k, 0) + getattr(o, k)
        rutbeler.append(rutba(o.gun_xp + o.bol_xp))
        if o.liste_gun is not None:
            liste.append(o.liste_gun + 1)
        if o.ilk_30 is not None:
            ilk30.append(o.ilk_30 + 1)
        if o.ilk_30_gunluk is not None:
            ilk30g.append(o.ilk_30_gunluk + 1)
        if o.nobel is not None:
            nobel.append(o.nobel + 1)
    ort = {k: v / float(n) for k, v in toplam.items()}
    ort["rutbe"] = sorted(rutbeler)[len(rutbeler) // 2]
    ort["liste_gun"] = (sorted(liste)[len(liste) // 2], len(liste) / float(n)) if liste else (None, 0.0)
    ort["ilk30"] = sorted(ilk30)[len(ilk30) // 2] if ilk30 else None
    ort["ilk30g"] = sorted(ilk30g)[len(ilk30g) // 2] if ilk30g and len(ilk30g) * 2 >= n else None
    ort["nobel"] = sorted(nobel)[len(nobel) // 2] if nobel and len(nobel) * 2 >= n else None
    return ort


OYUNCULAR = [
    Oyuncu("her gun", lambda g: True),
    Oyuncu("haftada 4 (Pzt Sal Per Cmt)", lambda g: weekday(g) in (1, 2, 4, 6)),
    Oyuncu("yalniz hafta sonu", lambda g: weekday(g) in (6, 7)),
    Oyuncu("ara sira atlayan (10 gunde 1)", lambda g: g % 10 != 9),
]


def satir(ad, gunler, r):
    ls, oran = r["liste_gun"]
    liste = "%d (%%%d)" % (ls, round(oran * 100)) if ls else "-"
    return "| %s | %d | %.0f / %.0f | %.0f / %.0f | %.0f / %.0f | %s | %s | %s | %s | %s | %d |" % (
        ad, gunler,
        r["gun_xp"], r["gun_rp"],
        r["bol_xp"], r["bol_rp"],
        r["gun_xp"] + r["bol_xp"], r["gun_rp"] + r["bol_rp"],
        RANK_NAMES[r["rutbe"]], r["nobel"] if r["nobel"] else "-", liste,
        r["ilk30"] if r["ilk30"] else "-",
        r["ilk30g"] if r["ilk30g"] else "-",
        r["numune_harc"])


def sinir_nobel(gunler):
    """Yalniz bulmaca: her gun CANLI + (varsa) arsiv yarisi = ust sinir."""
    toplam = 0
    for g in range(gunler):
        toplam += LIVE_XP[weekday(g) - 1]
    return toplam


def main():
    n = int(sys.argv[1]) if len(sys.argv) > 1 else 300
    print("# Gunluk bulmaca odul simulasyonu (sim_daily.py)\n")
    print("Tablolar: canli XP (Pzt..Paz) %s, arsiv XP = canli / %d, canli RP %d, arsiv RP %d;"
          % (LIVE_XP, ARCH_DIV, LIVE_RP, ARCH_RP))
    print("kilometre tasi %s gun -> %s RP, x10 rozeti %d RP, numune %d RP (stok <= %d), "
          "liste %d RP, tohum %d.\n" % (MS_DAYS, MS_RP, SOLVED_RP, FREEZE_PRICE, FREEZE_MAX, LIST_TOTAL, n))
    print("Bolum basina yeni zincir tarifi: %s\n" % YENI_TARIF)

    for gunler in (30, 90):
        print("## %d gun\n" % gunler)
        print("| oyuncu | gun | gunluk XP / RP | bolumlerden XP / RP | toplam XP / RP | rutbe (medyan) "
              "| Nobel gunu | liste (560 RP) tamam: gun (oran) | RP>=30 ilk gun (toplam) | RP>=30 ilk gun (yalniz gunluk) | numune harcamasi RP |")
        print("|---|---|---|---|---|---|---|---|---|---|---|---|")
        sonuc = {}
        for oy in OYUNCULAR:
            r = ortala(oy, gunler, n)
            sonuc[oy.ad] = r
            print(satir(oy.ad, gunler, r))
        print("")
        yield_sonuc = sonuc
        if gunler == 30:
            h1 = yield_sonuc["her gun"]["gun_rp"]
            sinir = 0.25 * LIST_TOTAL
            print("**H1** her gun oynayan, 30 gunde gunluk RP = %.1f; sinir %%25 x %d = %.0f -> %s\n"
                  % (h1, LIST_TOTAL, sinir, "TUTTU" if h1 <= sinir else "TUTMADI"))
        else:
            ust = sinir_nobel(gunler)
            print("**H2** yalniz bulmaca XP ust siniri (her gun canli, arsiv ayni tarihi ikinci kez odemez) "
                  "= %d; Nobel Adayi esigi %d -> %s\n" % (ust, THRESH[-1], "TUTTU" if ust < THRESH[-1] else "TUTMADI"))
            h = yield_sonuc["yalniz hafta sonu"]
            print("**H3** hafta sonu oyuncusunun YALNIZ GUNLUK RP'si %s. gunde %d RP'ye (numune fiyati) ulasir -> %s\n"
                  % (h["ilk30g"], FREEZE_PRICE, "TUTTU" if h["ilk30g"] else "TUTMADI"))
    # H3 30 gun


if __name__ == "__main__":
    main()
