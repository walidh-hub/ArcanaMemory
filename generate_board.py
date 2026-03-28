#!/usr/bin/env python3
"""
ArcanaMemory – Vuforia Board Generator
=======================================
Output: board_front.png  (Livello 1: 6 carte  +  Livello 2: 10 carte)
        board_back.png   (Livello 3: 20 carte)
Formato: A3 (297×420 mm) a 300 DPI

NOTA: ogni carta ha un design UNICO (36 totali).
Il pairing è gestito da CardManager.cs (shuffle + i/2), non dal board.

Design Vuforia-ottimizzato:
 - Solo geometrie angolari (zero curve)
 - Alto contrasto inchiostro su carta avorio
 - 36 pattern unici: 6 famiglie × 6 varianti
 - Micro-texture pseudo-casuale + accenti + /* distribuiti sulla superficie

Requisiti: pip install Pillow
Esecuzione: python generate_board.py
"""

from PIL import Image, ImageDraw, ImageFont
import math, random, os

# ══════════════════════════════════════════════════════════════════════════════
# COSTANTI
# ══════════════════════════════════════════════════════════════════════════════
DPI  = 300
MM   = DPI / 25.4

A3_W = round(297 * MM)    # 3508 px
A3_H = round(420 * MM)    # 4961 px

MARGIN   = round( 8 * MM)
GAP      = round( 3 * MM)
ZONE_GAP = round(10 * MM)
LABEL_H  = round(18 * MM)

# Palette Art Deco
C_PAGE = (234, 228, 210)
C_CARD = (252, 248, 240)
C_INK  = ( 12,  15,  38)
C_GOLD = (138, 106,  40)
C_TEX  = (205, 199, 186)   # micro-texture
C_ACC  = ( 80,  90, 120)   # accenti +/*  (blu medio, meno invasivo)


# ══════════════════════════════════════════════════════════════════════════════
# UTILITY
# ══════════════════════════════════════════════════════════════════════════════
def px(mm: float) -> int:
    return max(1, round(mm * MM))


def ipt(pts):
    return [(round(x), round(y)) for x, y in pts]


def poly_pts(cx, cy, r, n, a0=0.0):
    return [
        (cx + r * math.cos(2 * math.pi * i / n + a0),
         cy + r * math.sin(2 * math.pi * i / n + a0))
        for i in range(n)
    ]


def star_pts(cx, cy, r_out, r_in, n, a0=-math.pi / 2):
    pts = []
    for i in range(n * 2):
        r = r_out if i % 2 == 0 else r_in
        a = math.pi * i / n + a0
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def load_font(pt_size: int):
    size_px = round(pt_size * DPI / 72)
    for name in ["arial.ttf", "Arial.ttf", "DejaVuSans.ttf",
                 "LiberationSans-Regular.ttf", "Helvetica.ttf"]:
        for d in ["", "C:/Windows/Fonts/",
                  "/usr/share/fonts/truetype/dejavu/",
                  "/usr/share/fonts/truetype/liberation/"]:
            try:
                return ImageFont.truetype(os.path.join(d, name), size_px)
            except (IOError, OSError):
                pass
    return ImageFont.load_default()


def text_centered(draw, cx, y, text, font, color):
    try:
        draw.text((cx, y), text, fill=color, font=font, anchor="mt")
    except TypeError:
        try:
            bb = draw.textbbox((0, 0), text, font=font)
            draw.text((cx - (bb[2] - bb[0]) // 2, y), text, fill=color, font=font)
        except AttributeError:
            draw.text((cx, y), text, fill=color, font=font)


# ══════════════════════════════════════════════════════════════════════════════
# LAYOUT
# ══════════════════════════════════════════════════════════════════════════════
def grid_cells(x0, y0, tw, th, cols, rows):
    cw = (tw - GAP * (cols - 1)) // cols
    ch = (th - GAP * (rows - 1)) // rows
    return [
        (x0 + c * (cw + GAP), y0 + r * (ch + GAP), cw, ch)
        for r in range(rows) for c in range(cols)
    ]


# ══════════════════════════════════════════════════════════════════════════════
# MICRO-TEXTURE  (sfondo pseudo-casuale, non ripetitivo)
# ══════════════════════════════════════════════════════════════════════════════
def draw_texture(draw, x, y, w, h, pid):
    rng  = random.Random(pid * 6131 + 42)
    ib   = px(4)
    step = max(px(3.8), 3)
    d    = max(2, step // 5)
    t    = pid % 3

    gx = x + ib
    while gx < x + w - ib:
        gy = y + ib
        while gy < y + h - ib:
            jx = rng.randint(-step // 4, step // 4)
            jy = rng.randint(-step // 4, step // 4)
            ex, ey = int(gx + jx), int(gy + jy)
            if rng.random() < 0.50:
                if t == 0:
                    draw.line([(ex-d, ey-d), (ex+d, ey+d)], fill=C_TEX, width=1)
                    draw.line([(ex+d, ey-d), (ex-d, ey+d)], fill=C_TEX, width=1)
                elif t == 1:
                    draw.polygon(
                        ipt([(ex, ey-d), (ex+d, ey), (ex, ey+d), (ex-d, ey)]),
                        fill=C_TEX)
                else:
                    draw.line([(ex-d, ey), (ex+d, ey)], fill=C_TEX, width=1)
                    draw.line([(ex,   ey), (ex,   ey+d)], fill=C_TEX, width=1)
            gy += step
        gx += step


# ══════════════════════════════════════════════════════════════════════════════
# ACCENTI  +  e  *  (scatter casuale, unico per carta)
# Aggiungono feature locali distribuite su tutta la superficie → Vuforia rating ↑
# ══════════════════════════════════════════════════════════════════════════════
def draw_accents(draw, x, y, w, h, pid):
    rng     = random.Random(pid * 3571 + 99)
    ib      = px(5)
    cx, cy  = x + w // 2, y + h // 2
    excl_r  = round(min(w, h) * 0.32)       # zona libera attorno al motivo centrale
    n_marks = rng.randint(55, 75)            # denso: molti tentativi

    for _ in range(n_marks):
        mx = rng.randint(x + ib, x + w - ib)
        my = rng.randint(y + ib, y + h - ib)

        if math.hypot(mx - cx, my - cy) < excl_r:
            continue

        # Mix di dimensioni: per lo più piccoli, alcuni più visibili
        sz   = rng.choice([
            px(1.0), px(1.0), px(1.5), px(1.5), px(2.0),
            px(2.5), px(3.0), px(4.0), px(5.0),
        ])
        mark = rng.choice(['+', '+', '*', '*', '+'])   # 60% +, 40% *
        clr  = C_INK if rng.random() > 0.30 else C_GOLD

        lw = 1 if sz <= px(2.5) else 2

        if mark == '+':
            draw.line([(mx - sz, my), (mx + sz, my)], fill=clr, width=lw)
            draw.line([(mx, my - sz), (mx, my + sz)], fill=clr, width=lw)
        else:
            # Asterisco a 3 assi (6 raggi angolari)
            for angle in [0, math.pi / 3, 2 * math.pi / 3]:
                ax = round(sz * math.cos(angle))
                ay = round(sz * math.sin(angle))
                draw.line([(mx - ax, my - ay), (mx + ax, my + ay)],
                          fill=clr, width=lw)


# ══════════════════════════════════════════════════════════════════════════════
# BORDO CARTA
# ══════════════════════════════════════════════════════════════════════════════
def draw_card_border(draw, x, y, w, h, pid):
    lw1 = max(3, px(0.9))
    lw2 = max(2, px(0.5))
    ib  = px(2.3)

    draw.rectangle([x,    y,    x + w,    y + h   ], outline=C_INK, width=lw1)
    draw.rectangle([x+ib, y+ib, x+w-ib,  y+h-ib  ], outline=C_INK, width=lw2)

    co = round(min(w, h) * 0.135)
    for (cx_, cy_, sx, sy) in [
        (x,     y,      1,  1),
        (x + w, y,     -1,  1),
        (x,     y + h,  1, -1),
        (x + w, y + h, -1, -1),
    ]:
        _corner_orn(draw, cx_, cy_, co, sx, sy, pid, lw2)


def _corner_orn(draw, cx, cy, s, sx, sy, pid, lw):
    family = pid % 6
    ticks  = 3 + (pid // 6) % 4    # 3..6 tick (varia per variante)

    if family < 2:
        # L-bracket + diamante
        draw.line(
            ipt([(cx + sx*s, cy), (cx, cy), (cx, cy + sy*s)]),
            fill=C_INK, width=lw + 1)
        d = max(3, s // 7)
        draw.polygon(
            ipt([(cx+sx*d, cy), (cx+sx*d*2, cy+sy*d),
                 (cx+sx*d, cy+sy*d*2), (cx, cy+sy*d)]),
            fill=C_INK)

    elif family < 4:
        # Scalini
        sw  = s // 3
        pts = [(cx, cy)]
        for i in range(3):
            pts += [(cx + sx*sw*(i+1), cy + sy*sw*i),
                    (cx + sx*sw*(i+1), cy + sy*sw*(i+1))]
        for i in range(len(pts) - 1):
            draw.line(ipt([pts[i], pts[i+1]]), fill=C_INK, width=lw + 1)

    else:
        # Freccia angolare
        draw.line(
            ipt([(cx + sx*s, cy), (cx, cy), (cx, cy + sy*s)]),
            fill=C_INK, width=lw)
        a = round(s * 0.35); b = round(s * 0.18)
        draw.polygon(
            ipt([(cx+sx*a, cy+sy*b), (cx+sx*s, cy), (cx+sx*b, cy+sy*a)]),
            outline=C_INK, fill=None, width=lw)

    for i in range(1, ticks):
        t_ = s * i // ticks
        tl = max(2, s // 9)
        draw.line(ipt([(cx+sx*t_, cy), (cx+sx*t_, cy+sy*tl)]),
                  fill=C_INK, width=1)
        draw.line(ipt([(cx, cy+sy*t_), (cx+sx*tl, cy+sy*t_)]),
                  fill=C_INK, width=1)


# ══════════════════════════════════════════════════════════════════════════════
# 36 MOTIVI CENTRALI  —  6 famiglie × 6 varianti
#   pid % 6  → famiglia   (0…5)
#   pid // 6 → variante   (0…5)
# ══════════════════════════════════════════════════════════════════════════════
def draw_motif(draw, cx, cy, r, pid):
    family, variant = pid % 6, pid // 6
    lw = max(2, round(r * 0.040))
    [_m0_star, _m1_nested, _m2_cross,
     _m3_chevron, _m4_hex, _m5_diamond][family](draw, cx, cy, r, variant, lw)
    d = max(2, round(r * 0.055))
    draw.rectangle([cx - d, cy - d, cx + d, cy + d], fill=C_INK)


# ── M0: Stelle a N punte  [4, 5, 6, 7, 8, 10] ────────────────────────────────
def _m0_star(draw, cx, cy, r, v, lw):
    n  = [4, 5, 6, 7, 8, 10][v]
    a0 = -math.pi / 2
    draw.polygon(
        ipt(star_pts(cx, cy, r, r * 0.38, n, a0)),
        outline=C_INK, fill=None, width=lw)
    inner_n = max(4, n)
    draw.polygon(
        ipt(poly_pts(cx, cy, r * 0.43, inner_n, a0 + math.pi / n)),
        outline=C_INK, fill=None, width=max(1, lw - 1))
    draw.polygon(
        ipt(star_pts(cx, cy, r * 0.27, r * 0.13, n, a0 + math.pi / n)),
        fill=C_INK)


# ── M1: Quadrati annidati ruotati  (rings/rotation_step variano per variante) ─
_M1_PARAMS = [
    # (rings, rot_step_fraction_of_pi)
    (2, 1/4),   # v=0: 2 anelli, ruota di π/4
    (3, 1/4),   # v=1: 3 anelli, ruota di π/4
    (4, 1/4),   # v=2: 4 anelli, ruota di π/4
    (2, 1/8),   # v=3: 2 anelli, ruota di π/8  (cambio di stile)
    (3, 1/3),   # v=4: 3 anelli, ruota di π/3
    (4, 1/6),   # v=5: 4 anelli, ruota di π/6
]

def _m1_nested(draw, cx, cy, r, v, lw):
    rings, rot_frac = _M1_PARAMS[v]
    rot_step = math.pi * rot_frac
    for i in range(rings):
        ri    = r * (0.28 + 0.72 * i / (rings - 1)) if rings > 1 else r
        angle = rot_step * i
        draw.polygon(
            ipt(poly_pts(cx, cy, ri, 4, angle)),
            outline=C_INK, fill=None,
            width=lw if i == rings - 1 else max(1, lw - 1))
    for p in poly_pts(cx, cy, r, 4, rot_step * (rings - 1)):
        draw.line(ipt([(cx, cy), p]), fill=C_INK, width=max(1, lw - 1))


# ── M2: Croce angolare  (6 varianti: orientamento + dettagli) ─────────────────
def _m2_cross(draw, cx, cy, r, v, lw):
    # v 0..2: croce diritta  |  v 3..5: croce ruotata 45°
    rotation = 0 if v < 3 else math.pi / 4
    detail   = v % 3   # 0=semplice, 1=punte diamante, 2=ottogono interno

    aw = round(r * 0.22)
    cs, sn = math.cos(rotation), math.sin(rotation)

    # 12-point cross polygon (ruotato)
    def rot(px_, py_):
        return (cx + px_*cs - py_*sn, cy + px_*sn + py_*cs)

    raw = [
        (-aw, -r), ( aw, -r),
        ( aw, -aw), ( r, -aw),
        ( r,  aw), ( aw,  aw),
        ( aw,  r), (-aw,  r),
        (-aw,  aw), (-r,  aw),
        (-r, -aw), (-aw, -aw),
    ]
    draw.polygon(ipt([rot(px_, py_) for px_, py_ in raw]),
                 outline=C_INK, fill=None, width=lw)

    if detail >= 1:    # diamanti alle punte
        d = round(r * 0.09)
        for angle in [rotation - math.pi/2, rotation, rotation + math.pi/2, rotation + math.pi]:
            ax = cx + r * math.cos(angle); ay = cy + r * math.sin(angle)
            draw.polygon(
                ipt([(ax, ay-d), (ax+d, ay), (ax, ay+d), (ax-d, ay)]),
                fill=C_INK)
    if detail >= 2:    # ottogono interno
        draw.polygon(
            ipt(poly_pts(cx, cy, round(r * 0.42), 8, rotation)),
            outline=C_INK, fill=None, width=max(1, lw - 1))


# ── M3: Girante a settori  [4, 5, 6, 7, 8, 10 pale] ─────────────────────────
def _m3_chevron(draw, cx, cy, r, v, lw):
    n    = [4, 5, 6, 7, 8, 10][v]
    step = 2 * math.pi / n
    ri   = r * 0.32
    for i in range(n):
        a0 = step * i - math.pi / 2
        a1 = a0 + step * 0.60
        draw.polygon(
            ipt([(cx + ri * math.cos(a0), cy + ri * math.sin(a0)),
                 (cx + r  * math.cos(a0), cy + r  * math.sin(a0)),
                 (cx + r  * math.cos(a1), cy + r  * math.sin(a1)),
                 (cx + ri * math.cos(a1), cy + ri * math.sin(a1))]),
            outline=C_INK, fill=None, width=lw)
    draw.polygon(
        ipt(poly_pts(cx, cy, round(ri * 0.9), 8, 0)),
        outline=C_INK, fill=None, width=lw)


# ── M4: Esagono con triangoli  (orientamento e anelli concentrici variano) ────
_M4_PARAMS = [
    # (rings, base_angle)
    (1, 0.0),           # v=0
    (2, 0.0),           # v=1
    (3, 0.0),           # v=2
    (1, math.pi / 6),   # v=3: hexagon ruotato (flat-top)
    (2, math.pi / 6),   # v=4
    (3, math.pi / 6),   # v=5
]

def _m4_hex(draw, cx, cy, r, v, lw):
    n = 6
    rings, a0 = _M4_PARAMS[v]
    outer = poly_pts(cx, cy, r, n, a0)
    draw.polygon(ipt(outer), outline=C_INK, fill=None, width=lw)
    for p in outer:
        draw.line(ipt([(cx, cy), p]), fill=C_INK, width=max(1, lw - 1))
    for ri_i in range(rings):
        ri    = r * (ri_i + 1) / (rings + 1)
        off   = a0 + math.pi / 6 * ri_i
        h_pts = poly_pts(cx, cy, ri, n, off)
        draw.polygon(ipt(h_pts), outline=C_INK, fill=None, width=1)
        for p in h_pts:
            draw.line(ipt([(cx, cy), p]), fill=C_INK, width=1)


# ── M5: Configurazioni di diamanti  (1..6 diamanti in pattern diversi) ────────
def _m5_diamond(draw, cx, cy, r, v, lw):
    configs = [
        # v=0: 1 grande al centro
        ([(0, 0)], r * 0.56),
        # v=1: 2 affiancati
        ([(-r*0.42, 0), (r*0.42, 0)], r * 0.38),
        # v=2: 3 a triangolo
        ([(-r*0.40, -r*0.38), (r*0.40, -r*0.38), (0, r*0.42)], r * 0.34),
        # v=3: 4 a quadrato
        ([(-r*0.38, -r*0.38), (r*0.38, -r*0.38),
          (-r*0.38,  r*0.38), (r*0.38,  r*0.38)], r * 0.28),
        # v=4: 1 grande + 4 piccoli agli angoli
        ([(0, 0),
          (-r*0.55, -r*0.55), (r*0.55, -r*0.55),
          (-r*0.55,  r*0.55), (r*0.55,  r*0.55)], r * 0.24),
        # v=5: 5 a croce (centro + 4 cardinali)
        ([(0, 0),
          (0, -r*0.52), (r*0.52, 0), (0, r*0.52), (-r*0.52, 0)], r * 0.25),
    ]
    positions, sz = configs[v]
    for (dx, dy) in positions:
        dcx, dcy = cx + dx, cy + dy
        draw.polygon(
            ipt(poly_pts(dcx, dcy, sz, 4, math.pi / 4)),
            outline=C_INK, fill=None, width=lw)
        inner_sz = sz * 0.52
        if inner_sz > 4:
            draw.polygon(
                ipt(poly_pts(dcx, dcy, inner_sz, 4, 0)),
                outline=C_INK, fill=None, width=max(1, lw - 1))
            for p in poly_pts(dcx, dcy, inner_sz, 4, 0):
                draw.line(ipt([(dcx, dcy), p]), fill=C_INK, width=1)


# ══════════════════════════════════════════════════════════════════════════════
# DRAW_CARD
# ══════════════════════════════════════════════════════════════════════════════
def draw_card(draw, x, y, w, h, pid):
    draw.rectangle([x, y, x + w, y + h], fill=C_CARD)
    draw_texture(draw, x, y, w, h, pid)
    draw_motif(draw, x + w // 2, y + h // 2, round(min(w, h) * 0.28), pid)
    draw_accents(draw, x, y, w, h, pid)
    draw_card_border(draw, x, y, w, h, pid)   # bordo sempre sopra tutto


# ══════════════════════════════════════════════════════════════════════════════
# ETICHETTE ZONA
# ══════════════════════════════════════════════════════════════════════════════
def draw_zone_label(draw, x, y, w, title, subtitle):
    f_t = load_font(22)
    f_s = load_font(13)
    mid = x + w // 2
    text_centered(draw, mid, y + px(2),  title,    f_t, C_INK)
    text_centered(draw, mid, y + px(11), subtitle, f_s, C_GOLD)
    draw.line([(x + px(10), y + LABEL_H - px(1)),
               (x + w - px(10), y + LABEL_H - px(1))],
              fill=C_GOLD, width=max(1, px(0.3)))


# ══════════════════════════════════════════════════════════════════════════════
# PAGINE
# ══════════════════════════════════════════════════════════════════════════════
def make_front() -> Image.Image:
    """
    Fronte: Zona A (Livello 1, 6 carte, pid 0-5)
          + Zona B (Livello 2, 10 carte, pid 6-15)
    """
    img  = Image.new("RGB", (A3_W, A3_H), C_PAGE)
    draw = ImageDraw.Draw(img)
    uw   = A3_W - 2 * MARGIN

    avail = A3_H - 2 * MARGIN - ZONE_GAP - 2 * LABEL_H
    za_h  = round(avail * 0.38)
    zb_h  = avail - za_h

    # ── Zona A: pid 0..5 ────────────────────────────────────────────────────
    draw_zone_label(draw, MARGIN, MARGIN, uw, "LIVELLO  1", "3 coppie  ·  6 carte")
    ya = MARGIN + LABEL_H
    for pid, (cx, cy, cw, ch) in zip(
            range(0, 6),
            grid_cells(MARGIN, ya, uw, za_h, 3, 2)):
        draw_card(draw, cx, cy, cw, ch, pid)

    # ── Separatore ──────────────────────────────────────────────────────────
    sep_y = ya + za_h + ZONE_GAP // 2
    draw.line([(MARGIN, sep_y), (A3_W - MARGIN, sep_y)],
              fill=C_GOLD, width=px(0.6))

    # ── Zona B: pid 6..15 ───────────────────────────────────────────────────
    yb_lbl = sep_y + ZONE_GAP // 2
    draw_zone_label(draw, MARGIN, yb_lbl, uw, "LIVELLO  2", "5 coppie  ·  10 carte")
    yb = yb_lbl + LABEL_H
    for pid, (cx, cy, cw, ch) in zip(
            range(6, 16),
            grid_cells(MARGIN, yb, uw, zb_h, 5, 2)):
        draw_card(draw, cx, cy, cw, ch, pid)

    return img


def make_back() -> Image.Image:
    """Retro: Zona C (Livello 3, 20 carte, pid 16-35)."""
    img  = Image.new("RGB", (A3_W, A3_H), C_PAGE)
    draw = ImageDraw.Draw(img)
    uw   = A3_W - 2 * MARGIN
    zh   = A3_H - 2 * MARGIN - LABEL_H

    draw_zone_label(draw, MARGIN, MARGIN, uw, "LIVELLO  3", "10 coppie  ·  20 carte")
    for pid, (cx, cy, cw, ch) in zip(
            range(16, 36),
            grid_cells(MARGIN, MARGIN + LABEL_H, uw, zh, 5, 4)):
        draw_card(draw, cx, cy, cw, ch, pid)

    return img


# ══════════════════════════════════════════════════════════════════════════════
# EXPORT CARTE SINGOLE  (per Vuforia Target Manager)
# Salva 36 PNG in  cards/card_00.png … card_35.png
# Dimensioni: 63×88 mm a 300 DPI  (proporzioni carta da gioco standard)
# ══════════════════════════════════════════════════════════════════════════════
CARD_W = round(63 * MM)   # ~744 px
CARD_H = round(88 * MM)   # ~1039 px


def make_cards(out_dir: str = "cards"):
    os.makedirs(out_dir, exist_ok=True)
    for pid in range(36):
        img  = Image.new("RGB", (CARD_W, CARD_H), C_CARD)
        draw = ImageDraw.Draw(img)
        draw_card(draw, 0, 0, CARD_W, CARD_H, pid)
        path = os.path.join(out_dir, f"card_{pid:02d}.png")
        img.save(path, dpi=(DPI, DPI))
        print(f"  {path}")


# ══════════════════════════════════════════════════════════════════════════════
# MAIN
# ══════════════════════════════════════════════════════════════════════════════
if __name__ == "__main__":
    print(f"ArcanaMemory Board Generator  –  A3 @ {DPI} DPI  ({A3_W}×{A3_H} px)")
    print()
    print("[1/3] Generazione fronte (Livello 1 + 2)...")
    make_front().save("board_front.png", dpi=(DPI, DPI))
    print("      → board_front.png  ✓")
    print("[2/3] Generazione retro  (Livello 3)...")
    make_back().save("board_back.png", dpi=(DPI, DPI))
    print("      → board_back.png   ✓")
    print("[3/3] Export carte singole (cards/card_00..card_35)...")
    make_cards()
    print()
    print("36 design unici generati (pid 0-35).")
    print("Il pairing è gestito da CardManager.cs (shuffle + i/2) — confermato.")
    print()
    print("Mappa pid → livello:")
    print("  Livello 1: pid  0-5   (6  carte, famiglie 0-5 variante 0)")
    print("  Livello 2: pid  6-15  (10 carte, famiglie 0-5 varianti 1-2)")
    print("  Livello 3: pid 16-35  (20 carte, famiglie 0-5 varianti 2-5)")
    print()
    print("Famiglie motivi:")
    print("  M0 (pid%6=0) – Stelle a 4/5/6/7/8/10 punte")
    print("  M1 (pid%6=1) – Quadrati annidati (2-4 anelli, rotation step diverso)")
    print("  M2 (pid%6=2) – Croce angolare (diritta/ruotata 45° × 3 dettagli)")
    print("  M3 (pid%6=3) – Girante a 4/5/6/7/8/10 pale")
    print("  M4 (pid%6=4) – Esagono con triangoli (pointy/flat-top × 3 anelli)")
    print("  M5 (pid%6=5) – Diamanti: 1/2/3/4/5 + croce")
