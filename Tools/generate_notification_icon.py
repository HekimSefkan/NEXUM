# -*- coding: utf-8 -*-
"""NEXUM bildirim ikonu — beyaz, tek renk, basit erlen silueti (Faz 3 / 3.5).

Android durum cubugundaki KUCUK bildirim ikonu yalnizca alfa kanalini
kullanir (sistem tek renge boyar): bu yuzden sekil TAM BEYAZ ve disi TAM
SEFFAF (alfa 0) cizilir; renk, gradyan ya da metin yok. Unity'nin bildirim
paketi kaynak doku icin kare, en az 48 px, okunabilir (Read/Write acik)
ve alfali olmasini ister; 96 px cizilir (4x superornekleme + LANCZOS),
paket yogunluk klasorlerine kendisi indirir.

Tasarim: dudak + dar boyun + konik govde (erlen), govdede "sivi seviyesi"
yarigi — kucukken de erlen okunsun diye. Hicbir gorsel buyutulmez.

Cikti: Assets/Art/Icons/Notification/nexum_notify_small.png

Kullanim (proje kokunden):
    python Tools/generate_notification_icon.py
"""
import os

from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Art", "Icons", "Notification", "nexum_notify_small.png")

PARAMS = {
    "size": 96,          # cikti kenari (piksel)
    "ss": 4,             # superornekleme carpani
    "lip_w": 0.40,       # agiz dudagi genisligi (kenar orani)
    "lip_h": 0.07,       # dudak yuksekligi
    "neck_w": 0.24,      # boyun genisligi
    "top": 0.10,         # sekil ust kenari
    "neck_bottom": 0.40, # boyun/govde gecisi
    "base_w": 0.74,      # taban genisligi
    "bottom": 0.90,      # sekil alt kenari
    "corner": 0.07,      # taban kose yuvarlama
    "gap_y": 0.66,       # sivi seviyesi yarigi (dikey merkez)
    "gap_h": 0.045,      # yarik yuksekligi
}


def build(p):
    s = p["size"] * p["ss"]
    img = Image.new("L", (s, s), 0)
    d = ImageDraw.Draw(img)

    def px(v):
        return v * s

    cx = 0.5
    # dudak
    d.rounded_rectangle(
        [px(cx - p["lip_w"] / 2), px(p["top"]), px(cx + p["lip_w"] / 2), px(p["top"] + p["lip_h"])],
        radius=px(p["lip_h"] / 2), fill=255)
    # boyun
    d.rectangle(
        [px(cx - p["neck_w"] / 2), px(p["top"] + p["lip_h"] * 0.5),
         px(cx + p["neck_w"] / 2), px(p["neck_bottom"] + 0.02)], fill=255)
    # konik govde
    d.polygon([
        (px(cx - p["neck_w"] / 2), px(p["neck_bottom"])),
        (px(cx + p["neck_w"] / 2), px(p["neck_bottom"])),
        (px(cx + p["base_w"] / 2), px(p["bottom"] - p["corner"])),
        (px(cx - p["base_w"] / 2), px(p["bottom"] - p["corner"])),
    ], fill=255)
    # taban (yuvarlak koseler)
    d.rounded_rectangle(
        [px(cx - p["base_w"] / 2), px(p["bottom"] - p["corner"] * 2.4),
         px(cx + p["base_w"] / 2), px(p["bottom"])],
        radius=px(p["corner"]), fill=255)
    # sivi seviyesi yarigi: seffaf serit (erlen kimligini guclendirir)
    d.rectangle([0, px(p["gap_y"] - p["gap_h"] / 2), s, px(p["gap_y"] + p["gap_h"] / 2)], fill=0)
    # yarigin ustunu dar bir "sivi yuzeyi" sekli degil, govdenin icine alin
    mask = img.resize((p["size"], p["size"]), Image.LANCZOS)

    # sivi seviyesi yarigi yalnizca govdeyi keser: boynu degil. Boyun yarikta kalmamali.
    # (gap_y 0.66 > neck_bottom 0.40: boyun yarigin ustunde, sorun yok)

    out = Image.new("RGBA", (p["size"], p["size"]), (255, 255, 255, 0))
    px_data = []
    for a in mask.getdata():
        # tam beyaz + alfa; neredeyse bos pikseller TAM 0 (Linear uzayda gri kutu olmasin)
        px_data.append((255, 255, 255, 0 if a < 8 else a))
    out.putdata(px_data)
    return out


def main():
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    img = build(PARAMS)
    img.save(OUT)
    a = img.getchannel("A")
    solid = sum(1 for v in a.getdata() if v > 0)
    print("yazildi:", OUT, img.size, "dolu piksel %", round(100.0 * solid / (img.size[0] * img.size[1]), 1))


if __name__ == "__main__":
    main()
