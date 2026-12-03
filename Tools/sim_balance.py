# -*- coding: utf-8 -*-
"""NEXUM zorluk dengesi TESHIS araci (analiz, oyunu DEGISTIRMEZ).

2.2'nin kalibrasyonu iki sorun gosterdi:
  - L3 -> L4 ucurumu: kazanma %98 -> %25, medyan hamle 8 -> 27
  - L7 sansa bagli: derinlik-2 bot L4-L6'da derinlik-1'den belirgin
    bicimde iyi, L7'de ikisi de ~%2-3

Bu arac o iki sorunun NEDENINI olcer ve secenekleri dener. Hicbir oyun
degeri degistirilmez: butun senaryolar sahneden okunan veri uzerinde,
BELLEKTE uygulanir.

Bolumler (alt komutlar):
  teshis    tarif derinligi, dogma havuzu, kaybetme sebebi, doluluk egrisi
  tavan     L7 (ve istege bagli her bolum) icin cok stratejili ust sinir
  undo      geri almali bot: gercek oyuncuya daha yakin kazanma orani
  secenek   denge kaldiraclarini olcer ve tablo basar
  hepsi     hepsini sirayla

Kullanim (proje kokunden):
    python Tools/sim_balance.py teshis [tohum]
    python Tools/sim_balance.py tavan [tohum]
    python Tools/sim_balance.py undo [tohum]
    python Tools/sim_balance.py secenek [tohum]
    python Tools/sim_balance.py hepsi [tohum]

REFERANS BOT (sim_core_loop.REFERANS_BOT)
- Butun olcumler AYNI botu kullanir: melez dogus, duvara kadar kayma,
  entropi cezasi ve KATALIZORUN BEDAVA JOKER HAKKI. Ucretli Joker ve
  ipucu YOK (ikisi de ucuncu yildizi bozar).
- Ayni bot sim_stars'ta da kullanilir; yoksa denge ve yildiz sinirlari
  birbirinden kopuk olculur.

MODEL SINIRLARI (rapora yazilir):
- Yapay oyuncu sezgiseldir; bolumler ve senaryolar ARASI fark anlamlidir.
- "Tohum" sabit bir bulmaca DEGIL, sabit bir rastgelelik akisidir: oyuncu
  farkli oynarsa dogan taslar da degisir. Bu yuzden "bu tohum
  kazanilabilir mi" sorusu ancak STRATEJI ARAYARAK yaklasik yanitlanir.
- Geri alma modeli gercek oyuncunun davranisinin bir YAKLASIMIDIR
  (cikmaza girince geri sar, baska yon dene), birebir kopyasi degil.
"""
import os
import random
import sys
from collections import defaultdict

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import sim_core_loop as sim

TOHUM_TABANI = 9000


# ====================================================================
# ORTAK
# ====================================================================

def recipe_haritalari(recipes):
    rmap = {}
    rmap_by_result = defaultdict(list)
    for a, b, res, _ in recipes:
        key = (a, b) if a < b else (b, a)
        rmap.setdefault(key, res)
        rmap_by_result[res].append((a, b, res))
    return rmap, rmap_by_result


def tarif_derinligi(recipes):
    """Her tasin EN KISA uretim derinligi. Temel element = 0."""
    urunler = set(res for _, _, res, _ in recipes)
    tum = set()
    for a, b, res, _ in recipes:
        tum |= {a, b, res}
    temeller = tum - urunler

    derinlik = {t: 0 for t in temeller}
    degisti = True
    while degisti:
        degisti = False
        for a, b, res, _ in recipes:
            if a in derinlik and b in derinlik:
                d = 1 + max(derinlik[a], derinlik[b])
                if res not in derinlik or d < derinlik[res]:
                    derinlik[res] = d
                    degisti = True
    return derinlik, temeller


def gereken_kume(level, rmap_by_result):
    """Hedefe giden butun ara urunler + temel girdiler."""
    return sim.needed_chain(level, rmap_by_result)


# ====================================================================
# 1) TESHIS
# ====================================================================

def oyna_teshis(level, recipes, rng, depth=2, max_moves=400, entropy_limit=5):
    """Bir oyun; (kazandi, hamle, sebep, doluluk_izi) dondurur."""
    rmap, rmap_by_result = recipe_haritalari(recipes)
    game = sim.referans_game(level, rmap, rng, entropy_limit=entropy_limit)
    wanted = sim.needed_chain(level, rmap_by_result)

    doluluk = []
    for _ in range(max_moves):
        doluluk.append(16 - len(game.empty_indices()))

        if game.goals_met():
            return True, game.moves, "kazandi", doluluk

        game.joker_adimi(wanted)
        best, _ = sim.search(game, wanted, depth)
        if best is None:
            if game.use_joker(wanted, force=True):
                continue
            # Hicbir yon tahtayi degistirmiyor: tahta kilitli.
            dolu = 16 - len(game.empty_indices())
            return False, game.moves, "tikandi_dolu" if dolu >= 16 else "tikandi", doluluk

        game.play(best)
        if not game.empty_indices() and not game.has_any_move():
            if game.use_joker(wanted, force=True):
                continue
            return game.goals_met(), game.moves, "tikandi_dolu", doluluk

    return game.goals_met(), game.moves, "hamle_tavani", doluluk


def teshis(recipes, levels, tohum):
    derinlik, temeller = tarif_derinligi(recipes)
    _, rmap_by_result = recipe_haritalari(recipes)

    print("=" * 78)
    print("1) TESHIS — %d tohum / bolum, derinlik-2 bot" % tohum)
    print("=" * 78)
    print()

    # --- 1a) tarif derinligi ve zincir
    print("-- 1a) Hedefin tarif derinligi ve gereken ara urun sayisi --")
    print("%-5s %-26s %8s %10s %12s %10s %8s" %
          ("bolum", "hedefler", "derinlik", "ara urun", "zincir tasi",
           "baslangic", "hedef#"))
    zincirler = {}
    for li, lv in enumerate(levels):
        hedefler = [h for h, _ in lv["goals"]]
        d = max(derinlik.get(h, 0) for h in hedefler)
        gereken = gereken_kume(lv, rmap_by_result)
        ara = sorted(t for t in gereken if t not in temeller)
        zincirler[li] = gereken
        print("%-5s %-26s %8d %10d %12d %10d %8d" %
              ("L%d" % (li + 1), ", ".join(x.replace("Tile_", "") for x in hedefler),
               d, len(ara), len(gereken), lv["start"], len(lv["goals"])))
    print()

    # --- 1b) dogma havuzu
    print("-- 1b) Dogma havuzu: tur sayisi ve ZINCIR DISI pay --")
    print("%-5s %7s %14s %28s" %
          ("bolum", "tur", "zincir disi %", "zincir disi elementler"))
    for li, lv in enumerate(levels):
        gereken = zincirler[li]
        toplam = sum(w for _, w in lv["pool"])
        disi = [(n, w) for n, w in lv["pool"] if n not in gereken]
        disi_agirlik = sum(w for _, w in disi)
        print("%-5s %7d %13.0f%% %28s" %
              ("L%d" % (li + 1), len(lv["pool"]), disi_agirlik * 100.0 / toplam,
               ", ".join("%s%d" % (n.replace("Tile_", ""), w) for n, w in disi) or "-"))
    print()

    # --- 1c) kaybetme sebebi + doluluk
    print("-- 1c) Kaybetme sebebi dagilimi ve tahta dolulugu --")
    print("%-5s %8s %10s %10s %12s %12s %12s" %
          ("bolum", "kazanma", "tikandi", "tikandi+", "hamle tav.", "ort.doluluk",
           "doluluk@10"))
    for li, lv in enumerate(levels):
        rng_taban = TOHUM_TABANI
        sayac = defaultdict(int)
        doluluk_toplam = 0.0
        doluluk_n = 0
        doluluk_10 = []
        for t in range(tohum):
            rng = random.Random(rng_taban + t)
            won, moves, sebep, iz = oyna_teshis(lv, recipes, rng)
            sayac[sebep if won else sebep] += 1
            if iz:
                doluluk_toplam += sum(iz)
                doluluk_n += len(iz)
                if len(iz) > 10:
                    doluluk_10.append(iz[10])
        kazanma = sayac["kazandi"] * 100.0 / tohum
        print("%-5s %7.0f%% %9.0f%% %9.0f%% %11.0f%% %12.1f %12.1f" %
              ("L%d" % (li + 1), kazanma,
               sayac["tikandi"] * 100.0 / tohum,
               sayac["tikandi_dolu"] * 100.0 / tohum,
               sayac["hamle_tavani"] * 100.0 / tohum,
               doluluk_toplam / max(1, doluluk_n),
               sum(doluluk_10) / max(1, len(doluluk_10))))
    print()
    print("tikandi  = hicbir yon tahtayi degistirmiyor, tahta DOLU DEGIL")
    print("tikandi+ = tahta dolu ve hamle yok")
    print("doluluk@10 = 10. hamlede dolu hucre sayisi (16 uzerinden)")
    print()


# ====================================================================
# 2) UST SINIR: cok stratejili arama
# ====================================================================

def oyna_strateji(level, recipes, rng, depth, gurultu, karar_rng=None,
                  max_moves=400):
    """Derinlik + degerlendirmeye gurultu ekleyen oyuncu.

    KARAR gurultusu AYRI bir rastgelelik kaynagindan gelir (karar_rng),
    oyunun kendi akisindan (rng) DEGIL. Boylece butun denemeler AYNI
    tohumla baslar ve yalnizca OYNANIS farklilasir; dogan taslar da o
    farkli oynanisin sonucu olarak degisir — oyundaki gercek durum
    budur. Gurultu oyun rng'sinden cekilseydi her deneme bastan farkli
    bir akis olurdu ve "bu tohum kazanilabilir mi" sorusu olculemezdi.
    """
    rmap, rmap_by_result = recipe_haritalari(recipes)
    game = sim.referans_game(level, rmap, rng)
    wanted = sim.needed_chain(level, rmap_by_result)

    for _ in range(max_moves):
        if game.goals_met():
            return True, game.moves

        game.joker_adimi(wanted)
        if gurultu <= 0:
            best, _ = sim.search(game, wanted, depth)
        else:
            best, en_iyi = None, None
            for d in sim.DIRECTIONS:
                anlik = game.cells[:]
                uretilen = dict(game.produced)
                changed, merged, gained = game.shift(d)
                if changed:
                    for k, v in gained.items():
                        game.produced[k] += v
                    deger = sim.evaluate(game, wanted) + merged * 25
                    deger += karar_rng.uniform(-gurultu, gurultu)
                    if en_iyi is None or deger > en_iyi:
                        best, en_iyi = d, deger
                game.cells = anlik
                game.produced = defaultdict(int, uretilen)

        if best is None:
            if game.use_joker(wanted, force=True):
                continue
            return False, game.moves
        game.play(best)
        if not game.empty_indices() and not game.has_any_move():
            if game.use_joker(wanted, force=True):
                continue
            return game.goals_met(), game.moves

    return game.goals_met(), game.moves


# Strateji kumesi: iki derinlik + artan gurultu. Gurultu, degerlendirmeye
# eklenen rastgele sapmadir (evaluate ~1000'lik hedef primi kullaniyor,
# yani 40-200 arasi gurultu "bazen ikinci en iyi hamleyi sec" demek).
STRATEJILER = [
    ("d1", 1, 0.0),
    ("d2", 2, 0.0),
    ("d2+g40", 2, 40.0),
    ("d2+g80", 2, 80.0),
    ("d2+g160", 2, 160.0),
    ("d1+g80", 1, 80.0),
]
TEKRAR = 4          # gurultulu stratejiler tohum basina kac kez denenir


def tavan(recipes, levels, tohum, bolumler=None):
    print("=" * 78)
    print("2) UST SINIR — tohum basina %d strateji (gurultululer x%d tekrar)" %
          (len(STRATEJILER), TEKRAR))
    print("=" * 78)
    print()
    print("Soru: tohumlarin ne kadari HERHANGI bir stratejiyle kazanilabilir?")
    print("Tek bot %3 kazanirken bu sayi da dusuk kaliyorsa sorun BECERI")
    print("degil DOGMA demektir. Sayi LOWER BOUND'dur: denenmemis bir")
    print("strateji daha iyisini bulabilir.")
    print()

    hedef = list(bolumler) if bolumler else list(range(len(levels)))
    print("%-5s %8s %8s %12s %14s %12s" %
          ("bolum", "d1", "d2", "HERHANGI", "beceri payi", "kazanc"))

    for li in hedef:
        lv = levels[li]
        d1 = d2 = herhangi = 0

        for t in range(tohum):
            kazanan = False
            for si, (ad, depth, gurultu) in enumerate(STRATEJILER):
                tekrar = TEKRAR if gurultu > 0 else 1
                bu_strateji = False
                for r in range(tekrar):
                    # Oyun akisi HER denemede ayni tohumdan baslar; yalnizca
                    # karar gurultusu degisir.
                    rng = random.Random(TOHUM_TABANI + t)
                    # Tohum SABIT bir formulden; hash() kullanilmaz, yoksa
                    # kosular arasi tekrarlanabilirlik kaybolur
                    # (PYTHONHASHSEED surece ozel).
                    karar_rng = random.Random(777000 + r * 1013 + si * 97)
                    won, _ = oyna_strateji(lv, recipes, rng, depth, gurultu,
                                           karar_rng)
                    if won:
                        bu_strateji = True
                        break
                if ad == "d1" and bu_strateji:
                    d1 += 1
                if ad == "d2" and bu_strateji:
                    d2 += 1
                if bu_strateji:
                    kazanan = True
            if kazanan:
                herhangi += 1

        od1 = d1 * 100.0 / tohum
        od2 = d2 * 100.0 / tohum
        oh = herhangi * 100.0 / tohum
        print("%-5s %7.0f%% %7.0f%% %11.0f%% %13.0f %11.0f" %
              ("L%d" % (li + 1), od1, od2, oh, od2 - od1, oh - od2))
    print()
    print("beceri payi = d2 - d1 (iyi oynamanin odulu)")
    print("kazanc      = HERHANGI - d2 (botun kacirdigi, yani botun kusuru)")
    print()


# ====================================================================
# 3) GERI ALMALI BOT
# ====================================================================

def oyna_undo(level, recipes, rng, depth, undo_hakki, max_moves=400):
    """Cikmaza girince GERI SARAN oyuncu — gercek oyuncuya daha yakin.

    Model: hamle yok kaldiginda son hamleyi geri alir ve o dugumde
    DAHA ONCE DENENMEMIS bir yon dener. Rastgelelik durumu da geri
    sarilir, cunku oyunda geri alma tahtayi hamle oncesine donduruyor
    ve sonraki dogumlar yeniden gerceklesiyor.

    Oyundaki hak: GridManager.currentUndoLimit = 2 + bolumIndeksi / 2.
    """
    rmap, rmap_by_result = recipe_haritalari(recipes)
    game = sim.referans_game(level, rmap, rng)
    wanted = sim.needed_chain(level, rmap_by_result)

    # Anlik goruntu katalizor durumunu DA tutar: geri sarma bedava Joker
    # hakkini geri vermeli, yoksa geri alan bot sonsuz hak uretir.
    gecmis = []          # (cells, produced, empty_shifts, moves_since_spawn, moves, rngstate, denenen, katalizor)
    kalan_undo = undo_hakki

    for _ in range(max_moves):
        if game.goals_met():
            return True, game.moves, undo_hakki - kalan_undo

        game.joker_adimi(wanted)
        best, _ = sim.search(game, wanted, depth)

        if best is None:
            # Bedava hak once harcanir: undo hakkindan ucuz.
            if game.use_joker(wanted, force=True):
                continue
            if kalan_undo <= 0 or not gecmis:
                return False, game.moves, undo_hakki - kalan_undo

            # geri sar
            cells, uretilen, es, mss, mv, durum, denenen, kat = gecmis.pop()
            game.cells = cells[:]
            game.produced = defaultdict(int, uretilen)
            game.empty_shifts = es
            game.moves_since_spawn = mss
            game.moves = mv
            game.free_jokers, game.catalyst_charge = kat
            rng.setstate(durum)
            kalan_undo -= 1

            # denenmemis bir yon bul
            alternatif = None
            for d in sim.DIRECTIONS:
                if d in denenen:
                    continue
                anlik = game.cells[:]
                changed, _, _ = game.shift(d)
                game.cells = anlik
                if changed:
                    alternatif = d
                    break
            if alternatif is None:
                continue
            denenen.add(alternatif)
            gecmis.append((cells, uretilen, es, mss, mv, durum, denenen, kat))
            game.play(alternatif)
            continue

        gecmis.append((game.cells[:], dict(game.produced), game.empty_shifts,
                       game.moves_since_spawn, game.moves, rng.getstate(), {best},
                       (game.free_jokers, game.catalyst_charge)))
        if len(gecmis) > 40:
            gecmis.pop(0)

        game.play(best)
        if not game.empty_indices() and not game.has_any_move():
            if kalan_undo > 0 and gecmis:
                continue        # bir sonraki turda geri sarma dali calisir
            return game.goals_met(), game.moves, undo_hakki - kalan_undo

    return game.goals_met(), game.moves, undo_hakki - kalan_undo


def undo_bolumu(recipes, levels, tohum):
    print("=" * 78)
    print("3) GERI ALMALI BOT — %d tohum / bolum" % tohum)
    print("=" * 78)
    print()
    print("Oyundaki hak: 2 + bolumIndeksi/2 (L1-2: 2, L3-4: 3, L5-6: 4, L7: 5)")
    print()
    print("%-5s %12s %14s %12s %14s" %
          ("bolum", "undo'suz", "undo'lu", "fark", "ort. undo"))

    for li, lv in enumerate(levels):
        hak = 2 + li // 2
        yok = var = 0
        undo_toplam = 0
        for t in range(tohum):
            rng = random.Random(TOHUM_TABANI + t)
            w1, _ = sim.play_reference(lv, recipes, rng, depth=2)
            if w1:
                yok += 1

            rng = random.Random(TOHUM_TABANI + t)
            w2, _, kullanilan = oyna_undo(lv, recipes, rng, 2, hak)
            if w2:
                var += 1
                undo_toplam += kullanilan

        print("%-5s %11.0f%% %13.0f%% %11.0f %14.1f" %
              ("L%d" % (li + 1), yok * 100.0 / tohum, var * 100.0 / tohum,
               (var - yok) * 100.0 / tohum,
               undo_toplam / max(1, var)))
    print()


# ====================================================================
# 4) SECENEKLER
# ====================================================================

def havuz_kayir(level, gereken, carpan):
    """Zincirdeki elementlerin agirligini carpar (kopya dondurur)."""
    yeni = dict(level)
    yeni["pool"] = [(n, max(1, int(round(w * carpan)))) if n in gereken else (n, w)
                    for n, w in level["pool"]]
    return yeni


def havuz_zayiflat(level, gereken, f):
    """Zincir DISI elementlerin agirligini f ile carpar.

    f = 1.0 bugun, f = 0.0 "havuzu kucult" (D senaryosu). Aradaki
    degerler kademeli ayardir: havuzdan tur SILMEDEN tikayici taslarin
    doguma payini azaltir. Tur silmek oyun hissini daha sert degistirir
    (oyuncu o elementi bir daha hic gormez).
    """
    yeni = dict(level)
    kalan = []
    for n, w in level["pool"]:
        if n in gereken:
            kalan.append((n, w))
        else:
            yw = int(round(w * f))
            if yw > 0:
                kalan.append((n, yw))
    yeni["pool"] = kalan if kalan else level["pool"]
    return yeni


def havuz_kucult(level, gereken):
    """Zincir DISI elementleri havuzdan cikarir."""
    yeni = dict(level)
    kalan = [(n, w) for n, w in level["pool"] if n in gereken]
    yeni["pool"] = kalan if kalan else level["pool"]
    return yeni


def baslangic_arttir(level, fark):
    yeni = dict(level)
    yeni["start"] = max(1, level["start"] + fark)
    return yeni


def hedef_azalt(level):
    """Birden fazla hedefi olan bolumde hedef SAYISINI bire indirir."""
    yeni = dict(level)
    yeni["goals"] = level["goals"][:1]
    return yeni


def senaryo_olc(level, recipes, tohum, depth=2):
    kazanan = 0
    hamleler = []
    for t in range(tohum):
        rng = random.Random(TOHUM_TABANI + t)
        won, moves = sim.play_reference(level, recipes, rng, depth=depth)
        if won:
            kazanan += 1
            hamleler.append(moves)
    hamleler.sort()
    medyan = hamleler[len(hamleler) // 2] if hamleler else 0
    return kazanan * 100.0 / tohum, medyan


def beceri_payi(level, recipes, tohum):
    d1, _ = senaryo_olc(level, recipes, tohum, depth=1)
    d2, _ = senaryo_olc(level, recipes, tohum, depth=2)
    return d2 - d1


def secenekler(recipes, levels, tohum):
    _, rmap_by_result = recipe_haritalari(recipes)

    SENARYOLAR = [
        ("A  bugun", lambda lv, g: lv, False),
        ("B  zincir x1,5", lambda lv, g: havuz_kayir(lv, g, 1.5), False),
        ("C  zincir x2", lambda lv, g: havuz_kayir(lv, g, 2.0), False),
        ("D  havuz kucult", lambda lv, g: havuz_kucult(lv, g), False),
        ("E  +1 baslangic tasi", lambda lv, g: baslangic_arttir(lv, 1), False),
        ("F  +2 baslangic tasi", lambda lv, g: baslangic_arttir(lv, 2), False),
        ("G  tek hedef *", lambda lv, g: hedef_azalt(lv), True),
    ]

    print("=" * 78)
    print("4) SECENEKLER — %d tohum / bolum / senaryo" % tohum)
    print("=" * 78)
    print()
    print("* ile isaretli senaryo ICERIK degisikligidir (hedef bilesikler).")
    print()

    for ad, uygula, icerik in SENARYOLAR:
        satir_k, satir_b, satir_m = [], [], []
        for li, lv in enumerate(levels):
            gereken = gereken_kume(lv, rmap_by_result)
            yeni = uygula(lv, gereken)
            k, m = senaryo_olc(yeni, recipes, tohum)
            b = beceri_payi(yeni, recipes, max(200, tohum // 2))
            satir_k.append(k)
            satir_b.append(b)
            satir_m.append(m)

        print("%-22s %s" % (ad + ("  [ICERIK]" if icerik else ""),
                            "  ".join("L%d" % (i + 1) for i in range(len(levels)))))
        print("%-22s %s" % ("   kazanma",
                            "  ".join("%3.0f%%" % x for x in satir_k)))
        print("%-22s %s" % ("   beceri payi",
                            "  ".join("%+3.0f " % x for x in satir_b)))
        print("%-22s %s" % ("   medyan hamle",
                            "  ".join("%4d " % x for x in satir_m)))
        print()


# ====================================================================
# 5) KALIBRASYON: hedef egriye oturtma
# ====================================================================

# Hedef egri (derinlik-2 bot). Gerekce docs/BALANCE_ANALYSIS.md 2'de:
# hicbir adim ~15 puandan fazla dusmemeli ve her bolum beceriyi
# odullendirmeli.
HEDEF_EGRI = [100, 98, 95, 80, 70, 60, 45]

# Taranan zayiflatma carpanlari (zincir disi dogma agirligi).
CARPANLAR = [1.0, 0.75, 0.5, 0.35, 0.25, 0.15, 0.0]


def herhangi_orani(level, recipes, tohum):
    """Tohumlarin ne kadari HERHANGI bir stratejiyle kazanilabiliyor?

    Bolum 2'deki ust sinir olcumunun tek bolume uygulanmis hali: oyun
    akisi her denemede AYNI tohumdan baslar, yalnizca karar gurultusu
    degisir.
    """
    kazanan = 0
    for t in range(tohum):
        for si, (ad, depth, gurultu) in enumerate(STRATEJILER):
            tekrar = TEKRAR if gurultu > 0 else 1
            bulundu = False
            for r in range(tekrar):
                rng = random.Random(TOHUM_TABANI + t)
                karar_rng = random.Random(777000 + r * 1013 + si * 97)
                won, _ = oyna_strateji(level, recipes, rng, depth, gurultu, karar_rng)
                if won:
                    bulundu = True
                    break
            if bulundu:
                kazanan += 1
                break
    return kazanan * 100.0 / tohum


def kalibre(recipes, levels, tohum):
    _, rmap_by_result = recipe_haritalari(recipes)

    print("=" * 78)
    print("5) KALIBRASYON — zincir disi dogma agirligi x f, %d tohum" % tohum)
    print("=" * 78)
    print()
    print("Hedef egri (derinlik-2 bot): " +
          " ".join("L%d %d%%" % (i + 1, h) for i, h in enumerate(HEDEF_EGRI)))
    print()

    print("%-5s %s" % ("bolum", "  ".join("f=%.2f" % f for f in CARPANLAR)))
    tablo = {}
    for li, lv in enumerate(levels):
        gereken = gereken_kume(lv, rmap_by_result)
        satir = []
        for f in CARPANLAR:
            yeni = havuz_zayiflat(lv, gereken, f) if f < 1.0 else lv
            k, _ = senaryo_olc(yeni, recipes, tohum)
            satir.append(k)
        tablo[li] = satir
        print("%-5s %s" % ("L%d" % (li + 1),
                           "  ".join("%5.0f%%" % x for x in satir)))
    print()

    print("-- Hedefe en yakin carpan --")
    print("%-5s %8s %10s %10s %12s %12s" %
          ("bolum", "hedef", "en iyi f", "kazanma", "beceri payi", "medyan"))
    secim = {}
    for li, lv in enumerate(levels):
        gereken = gereken_kume(lv, rmap_by_result)
        hedef = HEDEF_EGRI[li]
        en_iyi_f, en_iyi_fark = None, None
        for f, k in zip(CARPANLAR, tablo[li]):
            fark = abs(k - hedef)
            if en_iyi_fark is None or fark < en_iyi_fark:
                en_iyi_f, en_iyi_fark = f, fark
        yeni = havuz_zayiflat(lv, gereken, en_iyi_f) if en_iyi_f < 1.0 else lv
        k, m = senaryo_olc(yeni, recipes, tohum)
        b = beceri_payi(yeni, recipes, max(200, tohum // 2))
        secim[li] = (en_iyi_f, k, b, m)
        print("%-5s %7d%% %10.2f %9.0f%% %+11.0f %12d" %
              ("L%d" % (li + 1), hedef, en_iyi_f, k, b, m))
    print()

    print("-- Secilen carpanlarla yeni dogma havuzlari --")
    for li, lv in enumerate(levels):
        gereken = gereken_kume(lv, rmap_by_result)
        f = secim[li][0]
        yeni = havuz_zayiflat(lv, gereken, f) if f < 1.0 else lv
        eski_s = " ".join("%s%d" % (n.replace("Tile_", ""), w) for n, w in lv["pool"])
        yeni_s = " ".join("%s%d" % (n.replace("Tile_", ""), w) for n, w in yeni["pool"])
        if eski_s == yeni_s:
            print("L%d  (degismedi)  %s" % (li + 1, eski_s))
        else:
            print("L%d  f=%.2f" % (li + 1, f))
            print("    eski: %s" % eski_s)
            print("    yeni: %s" % yeni_s)
    print()

    print("-- L7 icin birlesik senaryolar --")
    l7 = levels[6]
    g7 = gereken_kume(l7, rmap_by_result)
    denemeler = [
        ("bugun", l7),
        ("f=0 (havuz kucult)", havuz_zayiflat(l7, g7, 0.0)),
        ("f=0 + 2 az baslangic", baslangic_arttir(havuz_zayiflat(l7, g7, 0.0), -2)),
        ("f=0 + 3 az baslangic", baslangic_arttir(havuz_zayiflat(l7, g7, 0.0), -3)),
        ("f=0 + tek hedef *", hedef_azalt(havuz_zayiflat(l7, g7, 0.0))),
        ("f=0 + tek hedef + 2 az *",
         baslangic_arttir(hedef_azalt(havuz_zayiflat(l7, g7, 0.0)), -2)),
    ]
    print("%-28s %10s %12s %10s %12s" %
          ("senaryo", "kazanma", "beceri payi", "medyan", "HERHANGI"))
    for ad, lv in denemeler:
        k, m = senaryo_olc(lv, recipes, tohum)
        b = beceri_payi(lv, recipes, max(200, tohum // 2))
        h = herhangi_orani(lv, recipes, max(150, tohum // 3))
        print("%-28s %9.0f%% %+11.0f %10d %11.0f%%" % (ad, k, b, m, h))
    print()
    print("* ICERIK degisikligi (hedef bilesikler).")
    print()


# ====================================================================

def main():
    komut = sys.argv[1] if len(sys.argv) > 1 else "hepsi"
    tohum = int(sys.argv[2]) if len(sys.argv) > 2 and sys.argv[2].isdigit() else 400

    recipes, levels = sim.read_scene()

    if komut in ("teshis", "hepsi"):
        teshis(recipes, levels, tohum)
    if komut in ("tavan", "hepsi"):
        tavan(recipes, levels, max(100, tohum // 4))
    if komut in ("undo", "hepsi"):
        undo_bolumu(recipes, levels, tohum)
    if komut in ("secenek", "hepsi"):
        secenekler(recipes, levels, tohum)
    if komut in ("kalibre", "hepsi"):
        kalibre(recipes, levels, tohum)

    print("Not: yapay oyuncu sezgiseldir; bolumler ve senaryolar ARASI fark")
    print("     anlamlidir, mutlak oran degil.")
    print("Not: tohum sabit bir bulmaca degil sabit bir rastgelelik akisidir;")
    print("     farkli oynanis farkli dogum uretir.")


if __name__ == "__main__":
    main()
