# -*- coding: utf-8 -*-
"""NEXUM yukseltme olcum araci (analiz, oyunu DEGISTIRMEZ) - Faz 2 / 2.6.

Sorular
-------
1. Her yukseltme basamaginin ETKISI olculebiliyor mu? (satilan her sey
   olculebilir bir sey yapmak zorunda; yoksa listeden cikar ya da etkisi
   buyutulur.)
2. TUM yukseltmeler acikken hicbir bolumde ikinci yildiz (hamle sinirinin
   altinda bitirme) kazanan oyunlarin %90'ini asiyor mu?

Degerler elle kopyalanmaz: yukseltme tablosu `UpgradeTable.cs`'ten,
hamle sinirlari `StarRules.cs`'ten, tarifler/havuzlar/hedefler Game.unity'den
okunur. Cikti `docs/upgrade_measurements.json` dosyasina da yazilir; PlayMode
testi o dosyadaki degerleri CANLI tabloyla karsilastirir (tablo degisip olcum
tekrarlanmadiysa test duser).

IKI BOT
-------
* REFERANS BOT (sim_core_loop.REFERANS_BOT, derinlik-2): ipucu / ucretli Joker
  / geri alma YOK. Katalizor verimi ve fazladan reaktif bunun uzerinden olculur.
  Tum olcum araclarinin ortak botu; yildiz sinirlari bununla kalibre edildi.
* YARDIMLI BOT ("insan vekili", derinlik-1 + yardim): acgozlu oynar; tahta
  SIKISINCA (>= 12 hucre dolu ve secilen hamle birlesme uretmiyor) bolum
  cuzdani yeterliyse IPUCU alir (derinlik-2 hamlesini gosterir); tahta
  KILITLENINCE (hamle kalmadi) cuzdan yeterliyse GERI AL (son hamleyi geri
  alir, ayni yonu bir daha denemez). Cuzdan = kazanilan - harcanan puan;
  bedeller oyundaki gibi: ipucu (kullanilan+1) x taban, geri al 50. Geri
  alma, oyundaki gibi cuzdani anlik goruntunun degerine doner ve SONRA 50
  duser. Ipucu ve geri alma etkisi bunun uzerinden olculur.

ASISTAN ODENEGI: OLCUT BUTCE ORANIDIR
--------------------------------------
Referans bot ipucu KULLANMAZ; yardimli bot da nadiren kullanir (oyun basina
~0,0-0,2). Ipucu bedelini dusuren bir yukseltmenin kazanma oranina ya da hamle
sayisina etkisi bu botlarda tanim geregi ~0 cikar; ilk olcum bu yuzden
yukseltmeyi yanlis "etkisiz" saymisti. Dogru olcut, yardimin bolum butcesine
oranidir (docs/ECONOMY_PROPOSAL.md 1.4): her basamak icin L1-L7'de
  "ilk ipucu bedeli / kazanilan puan"  ve
  "3 ipucunun toplami / kazanilan puan".
Kazanilan puan, ResearchTable.MeasuredLevelScores'tan (Tools/sim_xp.py olcumu)
okunur. Asistan basamagi, en az bir bolumde 3 ipucunun toplam orani >= 5 puan
dusuyorsa OLCULEBILIR sayilir. Kazanma orani yine raporlanir ama karar
olcutu degildir.

MODEL SINIRLARI (rapora yazilir)
--------------------------------
* Yapay oyuncu sezgiseldir; mutlak oran degil, senaryolar arasi FARK anlamlidir.
* Insan geri almayi yalniz kilitlenmede degil her yerde kullanir; vekil kullanmaz.
* Ipucu bir "derinlik-2 hamlesi" olarak modellenir; oyundaki ipucu bir birlesme
  cifti gosterir.
* Ayni tohum kumesi tum senaryolarda kullanilir (bolum li, oyun t icin tohum
  sabit); yine de oyun yollari ayrildigi icin tam eslesik degildir.

Kullanim (proje kokunden):
    python Tools/sim_upgrades.py [referans_oyun] [yardimli_oyun]
"""
import json
import os
import random
import re
import sys
import time
from collections import defaultdict
from multiprocessing import Pool

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import sim_core_loop as sim

ROOT = sim.ROOT
UPG_PATH = os.environ.get("NEXUM_UPGRADES") or os.path.join(
    ROOT, "Assets", "Scripts", "Progression", "UpgradeTable.cs")
RES_PATH = os.path.join(ROOT, "Assets", "Scripts", "Progression", "ResearchTable.cs")
STAR_PATH = os.path.join(ROOT, "Assets", "Scripts", "Progression", "StarRules.cs")
OUT_PATH = os.path.join(ROOT, "docs", "upgrade_measurements.json")

DIRECTIONS = sim.DIRECTIONS
GRID = sim.GRID
CELLS = sim.CELLS

UNDO_COST = 50
UNDO_FILLED = 14          # "kotu hamle" esigi (dolu hucre)
STUCK_FILLED = 12         # "tahta sikisti" esigi (dolu hucre)
MAX_LOOPS = 700


# ---------------------------------------------------------------- tablo okuma

def _arr(text, name, optional=False):
    m = re.search(r"int\[\]\s+%s\s*=\s*\{([^}]*)\}" % name, text)
    if not m:
        if optional:
            return []
        raise SystemExit("UpgradeTable.cs icinde int[] %s yok" % name)
    return [int(x) for x in re.findall(r"-?\d+", m.group(1))]


def _const(text, name):
    m = re.search(r"const int\s+%s\s*=\s*(-?\d+)" % name, text)
    if not m:
        raise SystemExit("UpgradeTable.cs icinde const int %s yok" % name)
    return int(m.group(1))


def load_table():
    text = open(UPG_PATH, encoding="utf-8").read()
    return dict(
        base_hint=_const(text, "BaseHintCost"),
        max_hints=_const(text, "MaxHints"),
        base_catalyst=_const(text, "BaseCatalystLimit"),
        undo_floor=_const(text, "BaseUndoFloor"),
        assistant=dict(prices=_arr(text, "AssistantPrices", True), values=_arr(text, "AssistantValues", True)),
        spare=dict(prices=_arr(text, "SparePrices", True), values=_arr(text, "SpareValues", True)),
        catalyst=dict(prices=_arr(text, "CatalystPrices"), values=_arr(text, "CatalystValues")),
        reagent=dict(prices=_arr(text, "ReagentPrices"), values=_arr(text, "ReagentValues")),
        signature=dict(prices=_arr(text, "SignaturePrices")),
    )


def load_earned():
    """Bolum basina olculen kazanilan puan (ResearchTable.MeasuredLevelScores)."""
    text = open(RES_PATH, encoding="utf-8").read()
    return _arr(text, "MeasuredLevelScores")


BUDGET_DROP_PP = 5.0   # asistan basamagi icin "olculebilir" esigi (3 ipucu orani, puan)


def budget_rows(table, earned):
    """Her ipucu taban bedeli icin ilk ipucu ve 3 ipucunun toplaminin butce orani (%)."""
    n = table["max_hints"]
    toplam_katsayi = sum(range(1, n + 1))          # (1+2+3) x taban
    rows = []
    bases = [("TABAN", table["base_hint"])] + [
        ("A%d" % (i + 1), v) for i, v in enumerate(table["assistant"]["values"])]
    for name, base in bases:
        rows.append(dict(name=name, hintBase=base,
                         hintCosts=[base * (k + 1) for k in range(n)],
                         first=[round(100.0 * base / e, 1) for e in earned],
                         three=[round(100.0 * base * toplam_katsayi / e, 1) for e in earned]))
    return rows


def load_move_limits():
    text = open(STAR_PATH, encoding="utf-8").read()
    m = re.search(r"MoveLimits\s*=\s*\{([^}]*)\}", text)
    return [int(x) for x in re.findall(r"\d+", m.group(1))]


class Scenario:
    """Bir yukseltme basamagi kombinasyonu (basamak 0 = hic alinmadi)."""

    def __init__(self, table, assistant=0, spare=0, catalyst=0, reagent=0):
        self.t = table
        self.assistant, self.spare, self.catalyst, self.reagent = assistant, spare, catalyst, reagent

    def name(self):
        parts = []
        for k in ("assistant", "spare", "catalyst", "reagent"):
            v = getattr(self, k)
            if v:
                parts.append("%s%d" % (k[0].upper(), v))
        return "+".join(parts) if parts else "TABAN"

    def hint_base(self):
        v = self.t["assistant"]["values"]
        return v[self.assistant - 1] if self.assistant > 0 else self.t["base_hint"]

    def extra_undos(self):
        v = self.t["spare"]["values"]
        return v[self.spare - 1] if self.spare > 0 else 0

    def catalyst_limit(self):
        v = self.t["catalyst"]["values"]
        return v[self.catalyst - 1] if self.catalyst > 0 else self.t["base_catalyst"]

    def extra_tiles(self):
        v = self.t["reagent"]["values"]
        return v[self.reagent - 1] if self.reagent > 0 else 0

    def undo_limit(self, li):
        return self.t["undo_floor"] + li // 2 + self.extra_undos()

    def spec(self):
        return dict(assistant=self.assistant, spare=self.spare,
                    catalyst=self.catalyst, reagent=self.reagent)


# ---------------------------------------------------------------- oyun modeli

class UGame(sim.Game):
    """sim_core_loop.Game + kazanilan puan + katalizor esigi + anlik goruntu."""

    def __init__(self, level, rmap, rng, skor, cat_limit):
        self.skor = skor
        self.earned = 0
        self.cat_limit = cat_limit
        super().__init__(level, rmap, rng, "hybrid", "full", 5,
                         catalyst=True, joker_threshold=13)

    def add_catalyst_charge(self, syntheses):
        if syntheses <= 0:
            return
        self.catalyst_charge += syntheses
        while self.catalyst_charge >= self.cat_limit:
            self.catalyst_charge -= self.cat_limit
            self.free_jokers += 1

    def play(self, direction):
        """sim_core_loop.Game.play (melez) + kazanilan puan muhasebesi."""
        changed, merged, gained = self.shift(direction)
        if not changed:
            return False
        self.moves += 1
        for k, v in gained.items():
            self.produced[k] += v
            self.earned += v * self.skor.get(k, 0)

        if merged > 0:
            self.add_catalyst_charge(merged)
            self.spawn()
            self.empty_shifts = 0
            self.moves_since_spawn = 0
        else:
            self.moves_since_spawn += 1
            if self.moves_since_spawn >= 2:
                self.spawn()
                self.moves_since_spawn = 0
            if self.entropy_limit:
                self.empty_shifts += 1
                if self.empty_shifts >= self.entropy_limit:
                    self.spawn()
                    self.empty_shifts = 0
                    self.moves_since_spawn = 0
        return True

    def snap(self):
        return (self.cells[:], dict(self.produced), self.empty_shifts,
                self.moves_since_spawn, self.moves, self.catalyst_charge,
                self.free_jokers, self.earned)

    def restore(self, s):
        (cells, produced, self.empty_shifts, self.moves_since_spawn, self.moves,
         self.catalyst_charge, self.free_jokers, self.earned) = s
        self.cells = cells[:]
        self.produced = defaultdict(int, produced)


def search_top(game, wanted, depth, banned):
    """sim_core_loop.search ile ayni; yalniz ust duzeyde yasakli yon atlanir."""
    best_dir, best_val = None, None
    for d in DIRECTIONS:
        if d in banned:
            continue
        snapshot = game.cells[:]
        produced = dict(game.produced)
        changed, merged, gained = game.shift(d)
        if changed:
            for k, v in gained.items():
                game.produced[k] += v
            if depth <= 1:
                value = sim.evaluate(game, wanted) + merged * 25
            else:
                _, child = sim.search(game, wanted, depth - 1)
                value = (child if child is not None else sim.evaluate(game, wanted)) + merged * 25
            if best_val is None or value > best_val:
                best_dir, best_val = d, value
        game.cells = snapshot
        game.produced = defaultdict(int, produced)
    return best_dir, best_val


def _any_merge(game):
    """Tahtada bir kaydirmayla birlesme olusabilir mi?"""
    for d in DIRECTIONS:
        snapshot = game.cells[:]
        changed, merged, _ = game.shift(d)
        game.cells = snapshot
        if changed and merged > 0:
            return True
    return False


def _merges_of(game, d):
    snapshot = game.cells[:]
    changed, merged, _ = game.shift(d)
    game.cells = snapshot
    return merged if changed else 0


def play_one(level, li, ctx, rng, sc, bot, move_limit):
    """Bir oyun. Dondurur: dict(won, moves, hints, undos)."""
    rmap, by_result, skor = ctx
    lv = dict(level)
    lv["start"] = level["start"] + sc.extra_tiles()
    g = UGame(lv, rmap, rng, skor, sc.catalyst_limit())
    wanted = sim.needed_chain(lv, by_result)

    helped = bot == "yardimli"
    depth = 1 if helped else 2
    max_hints = ctx_max_hints[0]
    undo_limit = sc.undo_limit(li)
    hint_base = sc.hint_base()

    spent = 0
    used_hints = used_undos = 0
    stack = []                 # (anlik goruntu, harcanan, yon)
    banned = set()

    def result(won):
        return dict(won=bool(won), moves=g.moves, hints=used_hints, undos=used_undos,
                    star2=bool(won and g.moves <= move_limit), earned=g.earned)

    def try_undo():
        nonlocal spent, used_undos, banned
        if not helped or not stack or used_undos >= undo_limit:
            return False
        if g.earned - spent < UNDO_COST:
            return False
        state, spent_then, direction = stack.pop()
        g.restore(state)
        spent = spent_then + UNDO_COST          # once goruntuye don, SONRA bedel
        used_undos += 1
        banned = {direction}
        return True

    for _ in range(MAX_LOOPS):
        if g.goals_met():
            return result(True)
        if g.moves >= 400:
            break

        g.joker_adimi(wanted)

        best, _val = search_top(g, wanted, depth, banned)
        if best is None:
            if g.use_joker(wanted, force=True):
                continue
            if try_undo():
                continue
            return result(g.goals_met())

        if helped and best is not None and (CELLS - len(g.empty_indices())) >= STUCK_FILLED:
            if _merges_of(g, best) == 0 and used_hints < max_hints:
                cost = (used_hints + 1) * hint_base
                if g.earned - spent >= cost:
                    d2, _ = search_top(g, wanted, 2, banned)
                    if d2 is not None:
                        best = d2
                        spent += cost
                        used_hints += 1

        state = g.snap()
        before_spent = spent
        if not g.play(best):
            # ucretli ya da yasakli yon bir sey degistirmedi: yasakla, devam
            banned = banned | {best}
            if len(banned) >= 4:
                return result(g.goals_met())
            continue
        stack.append((state, before_spent, best))
        banned = set()

        if not g.empty_indices() and not g.has_any_move():
            if g.use_joker(wanted, force=True):
                continue
            if try_undo():
                continue
            return result(g.goals_met())

        # KOTU HAMLEYI GERI AL: tahta neredeyse dolu (>= 14) ve hicbir yone
        # birlesme kalmadiysa insan oyuncu son hamleyi geri alir.
        if helped and (CELLS - len(g.empty_indices())) >= UNDO_FILLED \
                and g.free_jokers == 0 and not _any_merge(g):
            if try_undo():
                continue

    return result(g.goals_met())


ctx_max_hints = [3]


# ---------------------------------------------------------------- calistirma

_G = {}


def _init(table, limits, scene_payload, runs_ref, runs_help):
    _G["table"] = table
    _G["limits"] = limits
    _G["recipes"], _G["levels"] = scene_payload
    recipes = _G["recipes"]
    rmap, by_result, skor = {}, defaultdict(list), {}
    for a, b, res, sc in recipes:
        key = (a, b) if a < b else (b, a)
        if key not in rmap:
            rmap[key] = res
        by_result[res].append((a, b, res))
    # urun puani: urunu ureten ILK tarifin puani (GridManager da oyle)
    for a, b, res, sc in recipes:
        skor.setdefault(res, sc)
    _G["ctx"] = (rmap, by_result, skor)
    ctx_max_hints[0] = table["max_hints"]


def _job(args):
    sc_spec, bot, li, t0, t1 = args
    sc = Scenario(_G["table"], **sc_spec)
    level = _G["levels"][li]
    out = dict(n=0, wins=0, star2=0, moves=0, hints=0, undos=0, hints_all=0, undos_all=0)
    for t in range(t0, t1):
        rng = random.Random(77000 + li * 100003 + t)
        r = play_one(level, li, _G["ctx"], rng, sc, bot, _G["limits"][li])
        out["n"] += 1
        out["hints_all"] += r["hints"]
        out["undos_all"] += r["undos"]
        if r["won"]:
            out["wins"] += 1
            out["moves"] += r["moves"]
            out["hints"] += r["hints"]
            out["undos"] += r["undos"]
            if r["star2"]:
                out["star2"] += 1
    return (sc_spec_key(sc_spec), bot, li), out


def sc_spec_key(spec):
    return "%d%d%d%d" % (spec["assistant"], spec["spare"], spec["catalyst"], spec["reagent"])


def scenarios(table):
    ls = []

    def add(**kw):
        ls.append(kw)

    base = dict(assistant=0, spare=0, catalyst=0, reagent=0)
    add(**base)
    for key, n in (("assistant", len(table["assistant"]["values"])),
                   ("spare", len(table["spare"]["values"])),
                   ("catalyst", len(table["catalyst"]["values"])),
                   ("reagent", len(table["reagent"]["values"]))):
        for tier in range(1, n + 1):
            s = dict(base)
            s[key] = tier
            add(**s)
    full = dict(assistant=len(table["assistant"]["values"]),
                spare=len(table["spare"]["values"]),
                catalyst=len(table["catalyst"]["values"]),
                reagent=len(table["reagent"]["values"]))
    add(**full)
    return ls, full


def main():
    runs_ref = int(sys.argv[1]) if len(sys.argv) > 1 else 400
    runs_help = int(sys.argv[2]) if len(sys.argv) > 2 else 1200
    table = load_table()
    limits = load_move_limits()
    recipes, levels = sim.read_scene()
    scs, full = scenarios(table)

    print("== YUKSELTME OLCUMU: referans %d oyun, yardimli %d oyun / bolum / senaryo ==" %
          (runs_ref, runs_help))
    print("tablo:", json.dumps({k: v for k, v in table.items()}, ensure_ascii=False))
    print("hamle sinirlari:", limits)

    jobs = []
    chunk_ref, chunk_help = 50, 150
    for spec in scs:
        for li in range(len(levels)):
            for bot, runs, chunk in (("referans", runs_ref, chunk_ref), ("yardimli", runs_help, chunk_help)):
                for t0 in range(0, runs, chunk):
                    jobs.append((spec, bot, li, t0, min(runs, t0 + chunk)))

    t_start = time.time()
    agg = defaultdict(lambda: dict(n=0, wins=0, star2=0, moves=0, hints=0, undos=0,
                                   hints_all=0, undos_all=0))
    procs = int(os.environ.get("NEXUM_PROCS") or max(1, (os.cpu_count() or 4) - 1))
    with Pool(processes=procs, initializer=_init,
              initargs=(table, limits, (recipes, levels), runs_ref, runs_help)) as pool:
        for key, out in pool.imap_unordered(_job, jobs, chunksize=1):
            a = agg[key]
            for k, v in out.items():
                a[k] += v
    print("sure: %.0f sn" % (time.time() - t_start))

    names = {sc_spec_key(s): Scenario(table, **s).name() for s in scs}

    def row(spec, bot):
        k = sc_spec_key(spec)
        wins, star2, win_mv = [], [], []
        for li in range(len(levels)):
            a = agg[(k, bot, li)]
            wins.append(100.0 * a["wins"] / a["n"] if a["n"] else 0)
            star2.append(100.0 * a["star2"] / a["wins"] if a["wins"] else 0)
            win_mv.append(a["moves"] / a["wins"] if a["wins"] else 0)
        return wins, star2, win_mv

    report = dict(runs_ref=runs_ref, runs_help=runs_help, table=table, moveLimits=limits,
                  scenarios=[], full=full)
    for bot in ("referans", "yardimli"):
        print()
        print("--- BOT: %s ---" % bot)
        print("%-22s %s" % ("senaryo / olcut", "   ".join("   L%d" % (i + 1) for i in range(len(levels)))))
        for spec in scs:
            k = sc_spec_key(spec)
            wins, star2, win_mv = row(spec, bot)
            hints = [agg[(k, bot, li)]["hints_all"] / max(1, agg[(k, bot, li)]["n"]) for li in range(len(levels))]
            undos = [agg[(k, bot, li)]["undos_all"] / max(1, agg[(k, bot, li)]["n"]) for li in range(len(levels))]
            print("%-22s kazanma%% %s" % (names[k], "  ".join("%5.1f" % w for w in wins)))
            print("%-22s *2 oran%% %s" % ("", "  ".join("%5.1f" % w for w in star2)))
            print("%-22s ort.ham. %s" % ("", "  ".join("%5.1f" % w for w in win_mv)))
            if bot == "yardimli":
                print("%-22s ipucu/oy %s" % ("", "  ".join("%5.2f" % w for w in hints)))
                print("%-22s geri/oy  %s" % ("", "  ".join("%5.2f" % w for w in undos)))
            report["scenarios"].append(dict(spec=spec, bot=bot, name=names[k], win=wins,
                                            star2=star2, moves=win_mv, hints=hints, undos=undos))

    # --- tum yukseltmeler acik: *2 tavani ----------------------------------
    kf = sc_spec_key(full)
    mx = 0
    for bot in ("referans", "yardimli"):
        _, star2, _ = row(full, bot)
        mx = max(mx, max(star2))
    report["maxStar2PctAllUpgrades"] = mx

    # --- her satilan basamagin TEK BASINA olculebilir etkisi ---------------
    # olculebilir = referans botta bir bolumde kazanma >= +2 puan YA DA
    # kazanan oyunun ortalama hamlesi >= 1 hamle dusuyor.
    base_w, _, base_m = row(scs[0], "referans")
    earned = load_earned()
    brows = budget_rows(table, earned)
    report["budget"] = dict(earned=earned, maxHints=table["max_hints"], rows=brows,
                            dropThresholdPp=BUDGET_DROP_PP)
    brow = {r["name"]: r for r in brows}
    effects = []
    for spec in scs[1:-1]:
        w, _, m = row(spec, "referans")
        dw = max(a - b for a, b in zip(w, base_w))
        dm = max(b - a for a, b in zip(m, base_m))
        nm = names[sc_spec_key(spec)]
        if spec["assistant"] > 0:
            # asistan: karar olcutu BUTCE ORANI (kazanma orani yalniz bilgi)
            b0, b1 = brow["TABAN"], brow[nm]
            drop = max(a - b for a, b in zip(b0["three"], b1["three"]))
            effects.append(dict(name=nm, maxWinGainPp=round(dw, 1), maxMoveDrop=round(dm, 1),
                                measurable=bool(drop >= BUDGET_DROP_PP),
                                basis="butce", maxBudgetDropPp=round(drop, 1)))
        else:
            effects.append(dict(name=nm, maxWinGainPp=round(dw, 1),
                                maxMoveDrop=round(dm, 1), measurable=bool(dw >= 2.0 or dm >= 1.0),
                                basis="oyun", maxBudgetDropPp=0.0))
    report["tierEffects"] = effects
    report["listTotalRp"] = sum(sum(table[k]["prices"]) for k in
                                ("assistant", "spare", "catalyst", "reagent", "signature"))
    print("liste toplami: %d RP" % report["listTotalRp"])
    print()
    print("--- ASISTAN: yardimin bolum butcesine orani (%) ---")
    print("%-8s %-6s %s" % ("basamak", "olcut", "   ".join("   L%d" % (i + 1) for i in range(len(earned)))))
    print("%-8s %-6s %s" % ("", "puan", "   ".join("%5d" % e for e in earned)))
    for r in brows:
        print("%-8s %-6s %s" % (r["name"] + "(%d)" % r["hintBase"], "ilk", "  ".join("%5.1f" % v for v in r["first"])))
        print("%-8s %-6s %s" % ("", "3 ipucu", "  ".join("%5.1f" % v for v in r["three"])))
    print()
    for e in effects:
        if e.get("basis") == "butce":
            print("  %-8s 3 ipucu orani en cok -%.1f pp (esik %.0f) [butce olcutu] -> %s" % (
                e["name"], e["maxBudgetDropPp"], BUDGET_DROP_PP,
                "OLCULEBILIR" if e["measurable"] else "OLCULEMEZ"))
        else:
            print("  %-8s en cok kazanma +%.1f pp, en cok hamle dususu %.1f -> %s" % (
                e["name"], e["maxWinGainPp"], e["maxMoveDrop"], "OLCULEBILIR" if e["measurable"] else "OLCULEMEZ"))
    print()
    print("TUM YUKSELTMELER ACIK: en yuksek *2 orani = %.1f%% (sinir %%90)" % mx)

    with open(OUT_PATH, "w", encoding="utf-8") as f:
        json.dump(report, f, ensure_ascii=False, indent=1)
    print("yazildi:", OUT_PATH)


if __name__ == "__main__":
    main()
