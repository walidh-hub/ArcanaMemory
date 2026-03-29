#!/usr/bin/env python3
"""
ArcanaMemory – Vuforia Card Generator  (20 carte uniche)
=========================================================
Output:
  board_20.png          – A3 landscape, tutte le 20 carte in griglia 5×4
  cards/card_00.png … card_19.png  – singole carte per Vuforia Target Manager

Ogni carta (pid 0-19) è TOTALMENTE UNICA:
  Layer 1 – sfondo micro-texture (8 stili, seed unico per pid)
  Layer 2 – frame interno a doppio bordo con ornamenti angolari unici
  Layer 3 – anello mid-ring (10 forme, 2 per pid parità)
  Layer 4 – motivo centrale (20 disegni distinti)
  Layer 5 – scatter accenti angolari densi (seed unico)
  Layer 6 – bordo esterno + marcatori cardinali unici per pid

Vuforia optimization:
  - Solo geometrie angolari (zero curve, zero ellissi)
  - Feature dense in OGNI zona della carta (angoli, bordi, centro)
  - Alto contrasto C_INK su C_CARD
  - Nessuna zona liscia > 6 mm²

Requisiti: pip install Pillow
Esecuzione: python generate_board.py
"""

from PIL import Image, ImageDraw, ImageFont
import math, random, os

# ══════════════════════════════════════════════════════════════════════════════
# COSTANTI GLOBALI
# ══════════════════════════════════════════════════════════════════════════════
DPI  = 300
MM   = DPI / 25.4

# A3 landscape per il board
A3_W = round(420 * MM)   # 4961 px
A3_H = round(297 * MM)   # 3508 px

MARGIN   = round( 7 * MM)
GAP      = round( 3 * MM)
LABEL_H  = round(14 * MM)

# Carta singola (carta da gioco standard)
CARD_W = round(63 * MM)   # ~744 px
CARD_H = round(88 * MM)   # ~1039 px

# Palette Art Deco alto contrasto
C_PAGE = (230, 224, 208)
C_CARD = (250, 246, 236)
C_INK  = (  8,  10,  30)
C_GOLD = (130,  98,  32)
C_SILV = ( 90,  95, 110)
C_TEX  = (200, 194, 178)   # micro-texture (basso contrasto)
C_DARK = ( 40,  45,  70)   # dettagli secondari


# ══════════════════════════════════════════════════════════════════════════════
# UTILITY GEOMETRICA
# ══════════════════════════════════════════════════════════════════════════════
def px(mm: float) -> int:
    return max(1, round(mm * MM))

def ipt(pts):
    return [(round(x), round(y)) for x, y in pts]

def rot2d(x, y, angle):
    c, s = math.cos(angle), math.sin(angle)
    return x*c - y*s, x*s + y*c

def poly_pts(cx, cy, r, n, a0=0.0):
    return [(cx + r*math.cos(2*math.pi*i/n + a0),
             cy + r*math.sin(2*math.pi*i/n + a0)) for i in range(n)]

def star_pts(cx, cy, ro, ri, n, a0=-math.pi/2):
    pts = []
    for i in range(n*2):
        r = ro if i % 2 == 0 else ri
        a = math.pi*i/n + a0
        pts.append((cx + r*math.cos(a), cy + r*math.sin(a)))
    return pts

def load_font(pt_size: int):
    size_px = round(pt_size * DPI / 72)
    for name in ["arial.ttf","Arial.ttf","DejaVuSans.ttf",
                 "LiberationSans-Regular.ttf","Helvetica.ttf"]:
        for d in ["","C:/Windows/Fonts/",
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
            bb = draw.textbbox((0,0), text, font=font)
            draw.text((cx-(bb[2]-bb[0])//2, y), text, fill=color, font=font)
        except AttributeError:
            draw.text((cx, y), text, fill=color, font=font)


# ══════════════════════════════════════════════════════════════════════════════
# LAYER 1 – MICRO-TEXTURE  (8 stili, seed unico per pid)
# ══════════════════════════════════════════════════════════════════════════════
def draw_texture(draw, x, y, w, h, pid):
    rng  = random.Random(pid * 7919 + 137)
    ib   = px(3.5)
    step = max(px(3.5), 4)
    d    = max(2, step // 4)
    style = pid % 8

    gx = x + ib
    while gx < x + w - ib:
        gy = y + ib
        while gy < y + h - ib:
            jx = rng.randint(-step//5, step//5)
            jy = rng.randint(-step//5, step//5)
            ex, ey = int(gx+jx), int(gy+jy)
            if rng.random() < 0.45:
                if style == 0:   # X
                    draw.line([(ex-d,ey-d),(ex+d,ey+d)], fill=C_TEX, width=1)
                    draw.line([(ex+d,ey-d),(ex-d,ey+d)], fill=C_TEX, width=1)
                elif style == 1: # diamante
                    draw.polygon(ipt([(ex,ey-d),(ex+d,ey),(ex,ey+d),(ex-d,ey)]), fill=C_TEX)
                elif style == 2: # trattino H
                    draw.line([(ex-d,ey),(ex+d,ey)], fill=C_TEX, width=1)
                elif style == 3: # trattino V
                    draw.line([(ex,ey-d),(ex,ey+d)], fill=C_TEX, width=1)
                elif style == 4: # L
                    draw.line([(ex-d,ey),(ex,ey),(ex,ey+d)], fill=C_TEX, width=1)
                elif style == 5: # triangolino up
                    draw.polygon(ipt([(ex,ey-d),(ex+d,ey+d),(ex-d,ey+d)]), fill=C_TEX)
                elif style == 6: # plus
                    draw.line([(ex-d,ey),(ex+d,ey)], fill=C_TEX, width=1)
                    draw.line([(ex,ey-d),(ex,ey+d)], fill=C_TEX, width=1)
                else:            # quadratino
                    draw.rectangle([ex-d//2,ey-d//2,ex+d//2,ey+d//2], fill=C_TEX)
            gy += step
        gx += step


# ══════════════════════════════════════════════════════════════════════════════
# LAYER 5 – SCATTER ACCENTI  (densi, angolari, seed unico per pid)
# ══════════════════════════════════════════════════════════════════════════════
def draw_accents(draw, x, y, w, h, pid):
    rng    = random.Random(pid * 4481 + 317)
    ib     = px(4)
    cx, cy = x + w//2, y + h//2
    excl_r = round(min(w,h) * 0.30)

    # Set di marchi più ricco
    marks = ['+','×','L','T','Z','◇','▷','▽']
    for _ in range(rng.randint(70, 90)):
        mx = rng.randint(x+ib, x+w-ib)
        my = rng.randint(y+ib, y+h-ib)
        if math.hypot(mx-cx, my-cy) < excl_r:
            continue
        sz = rng.choice([px(1.0),px(1.0),px(1.5),px(1.5),px(2.0),px(2.5),px(3.0),px(4.0)])
        mk = rng.choice(marks)
        cl = C_INK if rng.random() > 0.28 else C_GOLD
        lw = 1 if sz <= px(2.0) else 2

        if mk == '+':
            draw.line([(mx-sz,my),(mx+sz,my)], fill=cl, width=lw)
            draw.line([(mx,my-sz),(mx,my+sz)], fill=cl, width=lw)
        elif mk == '×':
            draw.line([(mx-sz,my-sz),(mx+sz,my+sz)], fill=cl, width=lw)
            draw.line([(mx+sz,my-sz),(mx-sz,my+sz)], fill=cl, width=lw)
        elif mk == 'L':
            draw.line([(mx-sz,my),(mx,my),(mx,my+sz)], fill=cl, width=lw)
        elif mk == 'T':
            draw.line([(mx-sz,my-sz),(mx+sz,my-sz)], fill=cl, width=lw)
            draw.line([(mx,my-sz),(mx,my+sz)], fill=cl, width=lw)
        elif mk == 'Z':
            draw.line([(mx-sz,my-sz),(mx+sz,my-sz)], fill=cl, width=lw)
            draw.line([(mx+sz,my-sz),(mx-sz,my+sz)], fill=cl, width=lw)
            draw.line([(mx-sz,my+sz),(mx+sz,my+sz)], fill=cl, width=lw)
        elif mk == '◇':
            draw.polygon(ipt([(mx,my-sz),(mx+sz,my),(mx,my+sz),(mx-sz,my)]),
                         outline=cl, fill=None, width=lw)
        elif mk == '▷':
            draw.polygon(ipt([(mx-sz,my-sz),(mx+sz,my),(mx-sz,my+sz)]),
                         outline=cl, fill=None, width=lw)
        else:  # ▽
            draw.polygon(ipt([(mx-sz,my-sz),(mx+sz,my-sz),(mx,my+sz)]),
                         outline=cl, fill=None, width=lw)


# ══════════════════════════════════════════════════════════════════════════════
# LAYER 2 – FRAME INTERNO  (5 stili × 4 varianti angolari = 20 combinazioni)
# ══════════════════════════════════════════════════════════════════════════════
def draw_inner_frame(draw, x, y, w, h, pid):
    lw1 = max(3, px(0.9))
    lw2 = max(2, px(0.5))
    ib1 = px(2.0)
    ib2 = px(4.5)

    # Bordo esterno e interno
    draw.rectangle([x,    y,    x+w,    y+h   ], outline=C_INK, width=lw1)
    draw.rectangle([x+ib1,y+ib1,x+w-ib1,y+h-ib1], outline=C_INK, width=1)
    draw.rectangle([x+ib2,y+ib2,x+w-ib2,y+h-ib2], outline=C_INK, width=lw2)

    frame_style  = pid % 5         # 0-4: stile del frame
    corner_style = (pid // 5) % 4  # 0-3: stile dei corner ornament

    co = round(min(w,h) * 0.14)
    corners = [(x,y,1,1),(x+w,y,-1,1),(x,y+h,1,-1),(x+w,y+h,-1,-1)]
    for (cx_,cy_,sx,sy) in corners:
        _draw_corner(draw, cx_, cy_, co, sx, sy, corner_style, lw2)

    # Marcatori cardinali sul frame (unici per frame_style)
    _draw_cardinal_marks(draw, x, y, w, h, frame_style, pid)


def _draw_corner(draw, cx, cy, s, sx, sy, style, lw):
    if style == 0:
        # L-bracket + diamante
        draw.line(ipt([(cx+sx*s,cy),(cx,cy),(cx,cy+sy*s)]), fill=C_INK, width=lw+1)
        d = max(3, s//7)
        draw.polygon(ipt([(cx+sx*d,cy),(cx+sx*d*2,cy+sy*d),
                          (cx+sx*d,cy+sy*d*2),(cx,cy+sy*d)]), fill=C_INK)
    elif style == 1:
        # Scalini a 3 gradini
        sw = s//3
        pts = [(cx,cy)]
        for i in range(3):
            pts += [(cx+sx*sw*(i+1), cy+sy*sw*i),
                    (cx+sx*sw*(i+1), cy+sy*sw*(i+1))]
        for i in range(len(pts)-1):
            draw.line(ipt([pts[i],pts[i+1]]), fill=C_INK, width=lw+1)
    elif style == 2:
        # Freccia angolare doppia
        draw.line(ipt([(cx+sx*s,cy),(cx,cy),(cx,cy+sy*s)]), fill=C_INK, width=lw)
        a = round(s*0.35); b = round(s*0.18)
        draw.polygon(ipt([(cx+sx*a,cy+sy*b),(cx+sx*s,cy),(cx+sx*b,cy+sy*a)]),
                     outline=C_INK, fill=None, width=lw)
        a2 = round(s*0.55); b2 = round(s*0.30)
        draw.polygon(ipt([(cx+sx*a2,cy+sy*b2),(cx+sx*s,cy+sy*b2//2),
                          (cx+sx*b2,cy+sy*a2)]),
                     outline=C_INK, fill=None, width=1)
    elif style == 3:
        # Croce angolare con quadratino
        draw.line(ipt([(cx+sx*s,cy),(cx,cy),(cx,cy+sy*s)]), fill=C_INK, width=lw+1)
        d = max(3, s//6)
        x0r = min(cx+sx*d//2, cx+sx*d*2); x1r = max(cx+sx*d//2, cx+sx*d*2)
        y0r = min(cy+sy*d//2, cy+sy*d*2); y1r = max(cy+sy*d//2, cy+sy*d*2)
        draw.rectangle([round(x0r),round(y0r),round(x1r),round(y1r)], outline=C_INK, width=1)
        draw.line(ipt([(cx+sx*d*3, cy),(cx+sx*d*3, cy+sy*d)]), fill=C_INK, width=1)
        draw.line(ipt([(cx, cy+sy*d*3),(cx+sx*d, cy+sy*d*3)]), fill=C_INK, width=1)
    else:  # style == 4
        # Ventaglio a 4 linee + dot
        for i in range(1, 5):
            t = s * i // 5
            draw.line(ipt([(cx+sx*t,cy),(cx,cy+sy*t)]), fill=C_INK, width=1)
        draw.line(ipt([(cx+sx*s,cy),(cx,cy),(cx,cy+sy*s)]), fill=C_INK, width=lw)
        d = max(2, s//9)
        draw.rectangle([cx+sx*d-d, cy+sy*d-d, cx+sx*d+d, cy+sy*d+d], fill=C_INK)

    # Tick marks lungo il bordo (quantità varia per corner_style)
    ticks = 3 + style
    for i in range(1, ticks+1):
        t_ = s * i // (ticks+1)
        tl = max(2, s//8)
        draw.line(ipt([(cx+sx*t_,cy),(cx+sx*t_,cy+sy*tl)]), fill=C_INK, width=1)
        draw.line(ipt([(cx,cy+sy*t_),(cx+sx*tl,cy+sy*t_)]), fill=C_INK, width=1)


def _draw_cardinal_marks(draw, x, y, w, h, style, pid):
    """Piccoli segni cardinali al centro dei 4 lati — unici per frame_style."""
    ib  = px(2.0)
    mid_x, mid_y = x + w//2, y + h//2
    sz  = max(3, px(1.5))
    lw  = 1
    positions = [
        (mid_x, y+ib,     0),   # top
        (mid_x, y+h-ib,   math.pi),  # bottom
        (x+ib,  mid_y,    -math.pi/2),  # left
        (x+w-ib,mid_y,    math.pi/2),   # right
    ]
    shapes = [
        lambda d,px_,py_,sz_,a: d.polygon(ipt([  # triangolo
            (px_+sz_*math.cos(a-math.pi/2)*1.2,
             py_+sz_*math.sin(a-math.pi/2)*1.2),
            (px_+sz_*math.cos(a+math.pi*2/3-math.pi/2)*1.2,
             py_+sz_*math.sin(a+math.pi*2/3-math.pi/2)*1.2),
            (px_+sz_*math.cos(a-math.pi*2/3-math.pi/2)*1.2,
             py_+sz_*math.sin(a-math.pi*2/3-math.pi/2)*1.2),
        ]), fill=C_INK),
        lambda d,px_,py_,sz_,a: (
            d.line([(px_-sz_,py_),(px_+sz_,py_)], fill=C_INK, width=lw),
            d.line([(px_,py_-sz_),(px_,py_+sz_)], fill=C_INK, width=lw)),
        lambda d,px_,py_,sz_,a: d.polygon(ipt([
            (px_,py_-sz_),(px_+sz_,py_),(px_,py_+sz_),(px_-sz_,py_)
        ]), fill=C_INK),
        lambda d,px_,py_,sz_,a: (
            d.line([(px_-sz_,py_-sz_),(px_+sz_,py_+sz_)],fill=C_INK,width=lw),
            d.line([(px_+sz_,py_-sz_),(px_-sz_,py_+sz_)],fill=C_INK,width=lw)),
        lambda d,px_,py_,sz_,a: d.rectangle(
            [px_-sz_//2,py_-sz_//2,px_+sz_//2,py_+sz_//2], fill=C_INK),
    ]
    fn = shapes[style % len(shapes)]
    for (mx, my, ang) in positions:
        fn(draw, mx, my, sz*2, ang)
        # Doppia lineetta di accompagnamento
        perp = ang + math.pi/2
        for sgn in [-1, 1]:
            ox = round(sz*2.5 * math.cos(perp) * sgn)
            oy = round(sz*2.5 * math.sin(perp) * sgn)
            ax = round(sz * math.cos(ang))
            ay = round(sz * math.sin(ang))
            draw.line([(mx+ox, my+oy),(mx+ox+ax, my+oy+ay)], fill=C_GOLD, width=1)


# ══════════════════════════════════════════════════════════════════════════════
# LAYER 3 – MID-RING  (anello intermedio, 10 forme, 2 per parità pid)
# ══════════════════════════════════════════════════════════════════════════════
def draw_mid_ring(draw, cx, cy, r, pid):
    style = pid % 10
    lw    = max(1, round(r * 0.03))
    rm    = round(r * 0.68)

    if style == 0:   # ottagono
        draw.polygon(ipt(poly_pts(cx,cy,rm,8,math.pi/8)), outline=C_INK, fill=None, width=lw)
    elif style == 1: # 12-gono
        draw.polygon(ipt(poly_pts(cx,cy,rm,12,0)), outline=C_INK, fill=None, width=lw)
    elif style == 2: # stella a 8 punte
        draw.polygon(ipt(star_pts(cx,cy,rm,rm*0.75,8,-math.pi/8)),
                     outline=C_INK, fill=None, width=lw)
    elif style == 3: # quadrato doppio
        draw.polygon(ipt(poly_pts(cx,cy,rm,4,0)),   outline=C_INK, fill=None, width=lw)
        draw.polygon(ipt(poly_pts(cx,cy,rm*0.85,4,math.pi/4)), outline=C_INK, fill=None, width=1)
    elif style == 4: # esagono con raggi
        pts = poly_pts(cx,cy,rm,6,0)
        draw.polygon(ipt(pts), outline=C_INK, fill=None, width=lw)
        for p in pts:
            draw.line(ipt([(cx,cy),p]), fill=C_SILV, width=1)
    elif style == 5: # cerchio-angolare 16 punte (spikes brevi)
        spk = star_pts(cx,cy,rm,rm*0.90,16,-math.pi/2)
        draw.polygon(ipt(spk), outline=C_INK, fill=None, width=lw)
    elif style == 6: # anello tratteggiato a diamanti
        n = 20
        for i in range(n):
            a0 = 2*math.pi*i/n;  a1 = 2*math.pi*(i+0.5)/n
            p0 = (cx+rm*math.cos(a0), cy+rm*math.sin(a0))
            pm = (cx+(rm+px(2))*math.cos(a1), cy+(rm+px(2))*math.sin(a1))
            p1 = (cx+rm*math.cos(a0+2*math.pi/n), cy+rm*math.sin(a0+2*math.pi/n))
            draw.polygon(ipt([p0,pm,p1,(cx+(rm-px(2))*math.cos(a1),
                                        cy+(rm-px(2))*math.sin(a1))]),
                         fill=C_INK)
    elif style == 7: # decagono
        draw.polygon(ipt(poly_pts(cx,cy,rm,10,0)), outline=C_INK, fill=None, width=lw)
    elif style == 8: # quadrato + X interna
        draw.polygon(ipt(poly_pts(cx,cy,rm,4,math.pi/4)), outline=C_INK, fill=None, width=lw)
        pts = poly_pts(cx,cy,rm,4,math.pi/4)
        for i in range(4):
            draw.line(ipt([pts[i], pts[(i+2)%4]]), fill=C_SILV, width=1)
    else:            # triangolo stellato (stella di David angolare)
        a = poly_pts(cx,cy,rm,3,-math.pi/2)
        b = poly_pts(cx,cy,rm,3,math.pi/2)
        draw.polygon(ipt(a), outline=C_INK, fill=None, width=lw)
        draw.polygon(ipt(b), outline=C_INK, fill=None, width=lw)


# ══════════════════════════════════════════════════════════════════════════════
# LAYER 4 – 20 MOTIVI CENTRALI  (uno per pid)
# ══════════════════════════════════════════════════════════════════════════════
def draw_motif(draw, cx, cy, r, pid):
    lw = max(2, round(r * 0.045))
    _MOTIFS[pid](draw, cx, cy, r, lw)
    # dot centrale sempre presente
    d = max(3, round(r * 0.065))
    draw.rectangle([cx-d, cy-d, cx+d, cy+d], fill=C_INK)


# ── 0: Stella a 4 punte con griglia interna ──────────────────────────────────
def _motif_0(draw, cx, cy, r, lw):
    draw.polygon(ipt(star_pts(cx,cy,r,r*0.35,4,-math.pi/4)), outline=C_INK, fill=None, width=lw)
    draw.polygon(ipt(star_pts(cx,cy,r*0.55,r*0.22,4,0)), fill=C_INK)
    # griglia 3×3 interna
    g = round(r*0.30); step = g//2
    for i in range(-1,2):
        draw.line([(cx-g, cy+i*step),(cx+g, cy+i*step)], fill=C_INK, width=1)
        draw.line([(cx+i*step, cy-g),(cx+i*step, cy+g)], fill=C_INK, width=1)

# ── 1: Stella a 6 punte con ragnatela esagonale ──────────────────────────────
def _motif_1(draw, cx, cy, r, lw):
    draw.polygon(ipt(star_pts(cx,cy,r,r*0.40,6,-math.pi/2)), outline=C_INK, fill=None, width=lw)
    for ri in [r*0.30, r*0.55]:
        draw.polygon(ipt(poly_pts(cx,cy,ri,6,0)), outline=C_INK, fill=None, width=1)
    pts6 = poly_pts(cx,cy,r,6,-math.pi/2)
    for p in pts6:
        draw.line(ipt([(cx,cy),p]), fill=C_SILV, width=1)
    # triangoli interni
    a = poly_pts(cx,cy,r*0.58,3,-math.pi/2)
    b = poly_pts(cx,cy,r*0.58,3, math.pi/2)
    draw.polygon(ipt(a), outline=C_INK, fill=None, width=1)
    draw.polygon(ipt(b), outline=C_INK, fill=None, width=1)

# ── 2: Stella a 8 punte con doppio ottagono ──────────────────────────────────
def _motif_2(draw, cx, cy, r, lw):
    draw.polygon(ipt(star_pts(cx,cy,r,r*0.42,8,-math.pi/8)), outline=C_INK, fill=None, width=lw)
    draw.polygon(ipt(poly_pts(cx,cy,r*0.50,8,0)),    outline=C_INK, fill=None, width=lw-1)
    draw.polygon(ipt(poly_pts(cx,cy,r*0.30,8,math.pi/8)), outline=C_INK, fill=None, width=lw-1)
    draw.polygon(ipt(star_pts(cx,cy,r*0.28,r*0.14,8,0)), fill=C_INK)

# ── 3: Stella a 5 punte con spirale pentagonale ──────────────────────────────
def _motif_3(draw, cx, cy, r, lw):
    draw.polygon(ipt(star_pts(cx,cy,r,r*0.38,5,-math.pi/2)), outline=C_INK, fill=None, width=lw)
    for i, ri in enumerate([r*0.62, r*0.42, r*0.28]):
        draw.polygon(ipt(poly_pts(cx,cy,ri,5,-math.pi/2 + i*math.pi/5)),
                     outline=C_INK, fill=None, width=max(1,lw-1))
    draw.polygon(ipt(star_pts(cx,cy,r*0.20,r*0.10,5,0)), fill=C_INK)

# ── 4: Quadrati annidati a 45° (5 anelli) con diagonali ─────────────────────
def _motif_4(draw, cx, cy, r, lw):
    angles = [0, math.pi/4, 0, math.pi/4, 0]
    radii  = [r, r*0.78, r*0.58, r*0.40, r*0.24]
    for i, (ri, ai) in enumerate(zip(radii, angles)):
        draw.polygon(ipt(poly_pts(cx,cy,ri,4,ai)),
                     outline=C_INK, fill=None, width=lw if i==0 else max(1,lw-1))
    # Diagonali principali
    for a in [math.pi/4, -math.pi/4, math.pi*3/4, -math.pi*3/4]:
        draw.line(ipt([(cx,cy),(cx+r*math.cos(a), cy+r*math.sin(a))]),
                  fill=C_SILV, width=1)

# ── 5: Triskelion triangolare con raggi ──────────────────────────────────────
def _motif_5(draw, cx, cy, r, lw):
    n = 3; ri = r*0.38
    for i in range(n):
        a0 = 2*math.pi*i/n - math.pi/2
        a1 = 2*math.pi*(i+0.67)/n - math.pi/2
        draw.polygon(ipt([
            (cx + ri*math.cos(a0), cy + ri*math.sin(a0)),
            (cx + r*math.cos(a0),  cy + r*math.sin(a0)),
            (cx + r*math.cos(a1),  cy + r*math.sin(a1)),
            (cx + ri*math.cos(a1), cy + ri*math.sin(a1)),
        ]), outline=C_INK, fill=None, width=lw)
        # linea radiale
        draw.line(ipt([(cx,cy),(cx+r*math.cos(a0),cy+r*math.sin(a0))]),
                  fill=C_INK, width=1)
    draw.polygon(ipt(poly_pts(cx,cy,ri*0.85,6,0)), outline=C_INK, fill=None, width=1)

# ── 6: Croce maltese con bracket angolari ────────────────────────────────────
def _motif_6(draw, cx, cy, r, lw):
    aw = round(r*0.22)
    raw = [(-aw,-r),(aw,-r),(aw,-aw),(r,-aw),(r,aw),(aw,aw),
           (aw,r),(-aw,r),(-aw,aw),(-r,aw),(-r,-aw),(-aw,-aw)]
    draw.polygon(ipt([(cx+px_,cy+py_) for px_,py_ in raw]),
                 outline=C_INK, fill=None, width=lw)
    # punta a freccia su ogni braccio
    for a in [0, math.pi/2, math.pi, -math.pi/2]:
        ax_ = cx+r*math.cos(a); ay_ = cy+r*math.sin(a)
        d   = round(r*0.09)
        draw.polygon(ipt([(ax_,ay_-d),(ax_+d,ay_),(ax_,ay_+d),(ax_-d,ay_)]), fill=C_INK)
    draw.polygon(ipt(poly_pts(cx,cy,round(r*0.40),8,0)), outline=C_INK, fill=None, width=1)

# ── 7: Croce ruotata 45° con ottogoni concentrici ────────────────────────────
def _motif_7(draw, cx, cy, r, lw):
    aw = round(r*0.22); rot = math.pi/4
    raw = [(-aw,-r),(aw,-r),(aw,-aw),(r,-aw),(r,aw),(aw,aw),
           (aw,r),(-aw,r),(-aw,aw),(-r,aw),(-r,-aw),(-aw,-aw)]
    def rr(px_, py_):
        c,s = math.cos(rot),math.sin(rot)
        return cx+px_*c-py_*s, cy+px_*s+py_*c
    draw.polygon(ipt([rr(px_,py_) for px_,py_ in raw]),
                 outline=C_INK, fill=None, width=lw)
    for ri in [r*0.55, r*0.35]:
        draw.polygon(ipt(poly_pts(cx,cy,ri,8,0)), outline=C_INK, fill=None, width=max(1,lw-1))
    draw.polygon(ipt(poly_pts(cx,cy,r*0.20,4,rot)), fill=C_INK)

# ── 8: Ruota a 12 raggi con cerchio e nodi ───────────────────────────────────
def _motif_8(draw, cx, cy, r, lw):
    n = 12
    for i in range(n):
        a = 2*math.pi*i/n
        draw.line(ipt([(cx,cy),(cx+r*math.cos(a),cy+r*math.sin(a))]),
                  fill=C_INK, width=lw if i%3==0 else 1)
    draw.polygon(ipt(poly_pts(cx,cy,r,12,0)), outline=C_INK, fill=None, width=lw)
    for ri in [r*0.65, r*0.38]:
        draw.polygon(ipt(poly_pts(cx,cy,ri,12,math.pi/12)),
                     outline=C_INK, fill=None, width=1)
    # nodi ai raggi principali
    for i in range(0,12,3):
        a = 2*math.pi*i/12
        px_ = cx+r*0.65*math.cos(a); py_ = cy+r*0.65*math.sin(a)
        d = max(3, round(r*0.06))
        draw.rectangle([px_-d,py_-d,px_+d,py_+d], fill=C_INK)

# ── 9: Girante a 8 pale con ottagono ─────────────────────────────────────────
def _motif_9(draw, cx, cy, r, lw):
    n = 8; ri = r*0.32; step = 2*math.pi/n
    for i in range(n):
        a0 = step*i - math.pi/2; a1 = a0 + step*0.58
        draw.polygon(ipt([
            (cx+ri*math.cos(a0), cy+ri*math.sin(a0)),
            (cx+r*math.cos(a0),  cy+r*math.sin(a0)),
            (cx+r*math.cos(a1),  cy+r*math.sin(a1)),
            (cx+ri*math.cos(a1), cy+ri*math.sin(a1)),
        ]), outline=C_INK, fill=None, width=lw)
    draw.polygon(ipt(poly_pts(cx,cy,ri*0.90,8,0)), outline=C_INK, fill=None, width=lw)
    draw.polygon(ipt(poly_pts(cx,cy,ri*0.50,4,math.pi/4)), fill=C_INK)

# ── 10: Matrice 3×3 di diamanti con cornici ──────────────────────────────────
def _motif_10(draw, cx, cy, r, lw):
    spacing = round(r*0.60); sz = round(r*0.26)
    for row in range(-1,2):
        for col in range(-1,2):
            dcx = cx + col*spacing; dcy = cy + row*spacing
            if abs(dcx-cx) > r*1.1 or abs(dcy-cy) > r*1.1:
                continue
            draw.polygon(ipt(poly_pts(dcx,dcy,sz,4,math.pi/4)),
                         outline=C_INK, fill=None, width=lw if row==0 and col==0 else max(1,lw-1))
            inner = round(sz*0.55)
            if inner > 3:
                draw.polygon(ipt(poly_pts(dcx,dcy,inner,4,0)),
                             outline=C_INK, fill=None, width=1)

# ── 11: Bussola con 8 frecce cardinali ───────────────────────────────────────
def _motif_11(draw, cx, cy, r, lw):
    dirs  = [0, math.pi/4, math.pi/2, 3*math.pi/4,
             math.pi, 5*math.pi/4, 3*math.pi/2, 7*math.pi/4]
    major = [0, math.pi/2, math.pi, 3*math.pi/2]
    for a in dirs:
        tip_x = cx+r*math.cos(a);   tip_y = cy+r*math.sin(a)
        base  = r * (0.52 if a in major else 0.42)
        bw    = round(r * (0.13 if a in major else 0.08))
        perp  = a + math.pi/2
        draw.polygon(ipt([
            (cx+base*math.cos(a)+bw*math.cos(perp),
             cy+base*math.sin(a)+bw*math.sin(perp)),
            (tip_x, tip_y),
            (cx+base*math.cos(a)-bw*math.cos(perp),
             cy+base*math.sin(a)-bw*math.sin(perp)),
        ]), outline=C_INK, fill=(C_INK if a in major else None), width=lw)
    draw.polygon(ipt(poly_pts(cx,cy,round(r*0.22),8,math.pi/8)), fill=C_INK)
    draw.polygon(ipt(poly_pts(cx,cy,round(r*0.40),8,0)), outline=C_INK, fill=None, width=1)

# ── 12: Labirinto quadrato angolare ──────────────────────────────────────────
def _motif_12(draw, cx, cy, r, lw):
    # Anelli quadrati con interruzioni a 90°
    offsets = [r*0.90, r*0.65, r*0.42, r*0.22]
    gaps    = [1, 2, 3, 0]  # quale lato ha l'interruzione
    for ri, gap in zip(offsets, gaps):
        pts = poly_pts(cx, cy, ri, 4, math.pi/4)
        for i in range(4):
            if i == gap:
                # disegna solo metà del lato
                mp = ((pts[i][0]+pts[(i+1)%4][0])/2, (pts[i][1]+pts[(i+1)%4][1])/2)
                draw.line(ipt([pts[i], mp]), fill=C_INK, width=lw if ri==offsets[0] else max(1,lw-1))
            else:
                draw.line(ipt([pts[i],pts[(i+1)%4]]), fill=C_INK, width=lw if ri==offsets[0] else max(1,lw-1))
    # connettori radiali
    for a in [math.pi/4, 3*math.pi/4, -math.pi/4, -3*math.pi/4]:
        draw.line(ipt([(cx+offsets[1]*math.cos(a), cy+offsets[1]*math.sin(a)),
                       (cx+offsets[2]*math.cos(a), cy+offsets[2]*math.sin(a))]),
                  fill=C_INK, width=1)

# ── 13: Sunburst con raggi alternati lunghi/corti ────────────────────────────
def _motif_13(draw, cx, cy, r, lw):
    n = 24
    for i in range(n):
        a    = 2*math.pi*i/n - math.pi/2
        rlen = r if i%2==0 else r*0.68
        draw.line(ipt([(cx+r*0.28*math.cos(a), cy+r*0.28*math.sin(a)),
                       (cx+rlen*math.cos(a),   cy+rlen*math.sin(a))]),
                  fill=C_INK, width=lw if i%4==0 else 1)
    draw.polygon(ipt(poly_pts(cx,cy,round(r*0.28),12,0)), outline=C_INK, fill=None, width=lw)
    draw.polygon(ipt(poly_pts(cx,cy,round(r*0.14),6,0)),  fill=C_INK)

# ── 14: Nodo celtico angolare (5 intreccio) ───────────────────────────────────
def _motif_14(draw, cx, cy, r, lw):
    # Approssimazione angolare di un nodo celtico (sequenza di linee spezzate)
    n = 5; ri = r*0.42
    outer = poly_pts(cx,cy,r,n,-math.pi/2)
    inner = poly_pts(cx,cy,ri,n,-math.pi/2+math.pi/n)
    draw.polygon(ipt(outer), outline=C_INK, fill=None, width=lw)
    draw.polygon(ipt(inner), outline=C_INK, fill=None, width=lw)
    for i in range(n):
        draw.line(ipt([outer[i], inner[(i+2)%n]]), fill=C_INK, width=1)
        draw.line(ipt([outer[i], inner[(i+3)%n]]), fill=C_SILV, width=1)
    draw.polygon(ipt(star_pts(cx,cy,ri*0.55,ri*0.25,5,0)), fill=C_INK)

# ── 15: Spirale quadrata con anelli crescenti ────────────────────────────────
def _motif_15(draw, cx, cy, r, lw):
    # Quadrati concentrici con spigolo aperto a spirale
    n_steps = 6
    for i in range(n_steps):
        ri  = r * (0.18 + 0.82*(i/(n_steps-1)))
        ang = math.pi/4 * i / (n_steps-1)
        pts = poly_pts(cx, cy, ri, 4, ang)
        # connetti con il quadrato precedente
        if i > 0:
            prev = poly_pts(cx,cy, r*(0.18+0.82*((i-1)/(n_steps-1))), 4, math.pi/4*(i-1)/(n_steps-1))
            draw.line(ipt([prev[0], pts[0]]), fill=C_INK, width=1)
        draw.polygon(ipt(pts), outline=C_INK, fill=None, width=lw if i==n_steps-1 else max(1,lw-1))

# ── 16: Triangoli radiali a 8 settori ────────────────────────────────────────
def _motif_16(draw, cx, cy, r, lw):
    n = 8; ri = r*0.30
    for i in range(n):
        a0 = 2*math.pi*i/n - math.pi/2
        a1 = 2*math.pi*(i+0.5)/n - math.pi/2
        fill_col = C_INK if i%2==0 else None
        draw.polygon(ipt([
            (cx, cy),
            (cx+r*math.cos(a0), cy+r*math.sin(a0)),
            (cx+r*math.cos(a1), cy+r*math.sin(a1)),
        ]), outline=C_INK, fill=fill_col, width=lw)
    draw.polygon(ipt(poly_pts(cx,cy,ri,8,0)),  fill=C_CARD)  # punch-out bianco
    draw.polygon(ipt(poly_pts(cx,cy,ri,8,0)),  outline=C_INK, fill=None, width=lw)

# ── 17: Clessidra ripetuta a croce ────────────────────────────────────────────
def _motif_17(draw, cx, cy, r, lw):
    offsets = [(0,-r*0.48),(r*0.48,0),(0,r*0.48),(-r*0.48,0)]
    necks   = [(-r*0.48,0),(0,-r*0.48),(r*0.48,0),(0,r*0.48)]
    for (dx,dy),(nx,ny) in zip(offsets, necks):
        hcx,hcy = cx+dx,cy+dy; hw = round(r*0.22); hn = round(r*0.07)
        draw.polygon(ipt([
            (hcx-hw, hcy-hw),(hcx+hw, hcy-hw),
            (hcx+hn, hcy),   (hcx+hw, hcy+hw),
            (hcx-hw, hcy+hw),(hcx-hn, hcy),
        ]), outline=C_INK, fill=None, width=lw)
    draw.polygon(ipt(poly_pts(cx,cy,round(r*0.18),4,math.pi/4)), fill=C_INK)

# ── 18: Anelli a zig-zag concentrici ─────────────────────────────────────────
def _motif_18(draw, cx, cy, r, lw):
    for ring_i, ri in enumerate([r, r*0.72, r*0.48, r*0.28]):
        n  = 16 + ring_i * 4
        dr = max(px(1.5), round(ri*0.08))
        pts = []
        for i in range(n):
            a    = 2*math.pi*i/n
            ruse = ri + (dr if i%2==0 else -dr)
            pts.append((cx+ruse*math.cos(a), cy+ruse*math.sin(a)))
        pts.append(pts[0])
        draw.line(ipt(pts), fill=C_INK, width=lw if ring_i==0 else max(1,lw-1))

# ── 19: Mirino con tick-marks densi su 4 assi ────────────────────────────────
def _motif_19(draw, cx, cy, r, lw):
    # 4 linee di mira
    for a in [0, math.pi/2]:
        draw.line(ipt([(cx-r*math.cos(a), cy-r*math.sin(a)),
                       (cx+r*math.cos(a), cy+r*math.sin(a))]),
                  fill=C_INK, width=1)
    # cerchi
    for ri in [r, r*0.70, r*0.45, r*0.22]:
        draw.polygon(ipt(poly_pts(cx,cy,ri,32,0)), outline=C_INK, fill=None,
                     width=lw if ri==r else 1)
    # tick marks densi su 4 assi
    for a in [0, math.pi/2, math.pi, -math.pi/2]:
        for t in range(5, round(r), max(1,round(r//12))):
            px_  = cx + t*math.cos(a); py_ = cy + t*math.sin(a)
            perp = a + math.pi/2
            tl   = max(2, round(r*0.06)) if t % (max(1,round(r//4))) == 0 else max(1,round(r*0.03))
            draw.line(ipt([(px_+tl*math.cos(perp), py_+tl*math.sin(perp)),
                           (px_-tl*math.cos(perp), py_-tl*math.sin(perp))]),
                      fill=C_INK, width=1)
    draw.polygon(ipt(poly_pts(cx,cy,round(r*0.12),4,math.pi/4)), fill=C_INK)


_MOTIFS = [
    _motif_0, _motif_1, _motif_2, _motif_3, _motif_4,
    _motif_5, _motif_6, _motif_7, _motif_8, _motif_9,
    _motif_10,_motif_11,_motif_12,_motif_13,_motif_14,
    _motif_15,_motif_16,_motif_17,_motif_18,_motif_19,
]


# ══════════════════════════════════════════════════════════════════════════════
# DRAW_CARD  (compone tutti i layer)
# ══════════════════════════════════════════════════════════════════════════════
def draw_card(draw, x, y, w, h, pid):
    # Sfondo
    draw.rectangle([x, y, x+w, y+h], fill=C_CARD)
    # L1 – micro-texture
    draw_texture(draw, x, y, w, h, pid)
    # L2+6 – frame (bordo + angoli + marcatori)
    draw_inner_frame(draw, x, y, w, h, pid)
    # L3 – mid-ring
    cx, cy = x+w//2, y+h//2
    draw_mid_ring(draw, cx, cy, round(min(w,h)*0.28), pid)
    # L4 – motivo centrale
    draw_motif(draw, cx, cy, round(min(w,h)*0.22), pid)
    # L5 – scatter accenti (sopra tutto tranne il bordo)
    draw_accents(draw, x, y, w, h, pid)


# ══════════════════════════════════════════════════════════════════════════════
# LAYOUT HELPER
# ══════════════════════════════════════════════════════════════════════════════
def grid_cells(x0, y0, tw, th, cols, rows):
    cw = (tw - GAP*(cols-1)) // cols
    ch = (th - GAP*(rows-1)) // rows
    return [(x0+c*(cw+GAP), y0+r*(ch+GAP), cw, ch)
            for r in range(rows) for c in range(cols)]


# ══════════════════════════════════════════════════════════════════════════════
# BOARD  (A3 landscape, griglia 5×4, tutte 20 carte)
# ══════════════════════════════════════════════════════════════════════════════
def make_board() -> Image.Image:
    img  = Image.new("RGB", (A3_W, A3_H), C_PAGE)
    draw = ImageDraw.Draw(img)
    uw   = A3_W - 2*MARGIN
    zh   = A3_H - 2*MARGIN - LABEL_H

    # Titolo
    f_t = load_font(20); f_s = load_font(11)
    mid = A3_W//2
    text_centered(draw, mid, MARGIN+px(1), "ARCANA MEMORY  —  TARGET CARDS", f_t, C_INK)
    text_centered(draw, mid, MARGIN+px(10),"20 image targets unici per Vuforia Engine", f_s, C_GOLD)
    draw.line([(MARGIN, MARGIN+LABEL_H-px(1)),(A3_W-MARGIN, MARGIN+LABEL_H-px(1))],
              fill=C_GOLD, width=max(1,px(0.3)))

    cells = grid_cells(MARGIN, MARGIN+LABEL_H, uw, zh, 5, 4)
    for pid, (cx,cy,cw,ch) in enumerate(cells):
        draw_card(draw, cx, cy, cw, ch, pid)
        # numero carta in basso a destra
        f_n = load_font(7)
        text_centered(draw, cx+cw-px(5), cy+ch-px(8), f"{pid:02d}", f_n, C_GOLD)

    return img


# ══════════════════════════════════════════════════════════════════════════════
# BOARD FRONTE  (A3 portrait — Livello 1: 6 carte  /  Livello 2: 10 carte)
# ══════════════════════════════════════════════════════════════════════════════
# Dimensioni A3 portrait
P3_W = round(297 * MM)   # 3508 px
P3_H = round(420 * MM)   # 4961 px
ZONE_GAP = round(10 * MM)

def make_front() -> Image.Image:
    img  = Image.new("RGB", (P3_W, P3_H), C_PAGE)
    draw = ImageDraw.Draw(img)
    f_t  = load_font(20); f_s = load_font(11); f_n = load_font(7)
    uw   = P3_W - 2*MARGIN

    # Altezze disponibili per le due zone (tolto margini, label, separatore)
    avail = P3_H - 2*MARGIN - ZONE_GAP - 2*LABEL_H
    za_h  = round(avail * 0.40)   # zona A ~40% — 6 carte in 3×2
    zb_h  = avail - za_h          # zona B ~60% — 10 carte in 5×2

    # ── Zona A: Livello 1  (pid 0-5, 3×2) ──────────────────────────────────
    mid = P3_W // 2
    text_centered(draw, mid, MARGIN+px(1),  "LIVELLO 1", f_t, C_INK)
    text_centered(draw, mid, MARGIN+px(11), "3 coppie  —  6 carte  (pid 00-05)", f_s, C_GOLD)
    draw.line([(MARGIN, MARGIN+LABEL_H-px(1)),(P3_W-MARGIN, MARGIN+LABEL_H-px(1))],
              fill=C_GOLD, width=max(1,px(0.3)))

    ya = MARGIN + LABEL_H
    for pid, (cx,cy,cw,ch) in zip(range(0, 6), grid_cells(MARGIN, ya, uw, za_h, 3, 2)):
        draw_card(draw, cx, cy, cw, ch, pid)
        text_centered(draw, cx+cw-px(5), cy+ch-px(8), f"{pid:02d}", f_n, C_GOLD)

    # ── Separatore ──────────────────────────────────────────────────────────
    sep_y = ya + za_h + ZONE_GAP // 2
    draw.line([(MARGIN, sep_y),(P3_W-MARGIN, sep_y)], fill=C_GOLD, width=px(0.6))

    # ── Zona B: Livello 2  (pid 6-15, 5×2) ─────────────────────────────────
    yb = sep_y + ZONE_GAP // 2
    text_centered(draw, mid, yb+px(1),  "LIVELLO 2", f_t, C_INK)
    text_centered(draw, mid, yb+px(11), "5 coppie  —  10 carte  (pid 06-15)", f_s, C_GOLD)
    draw.line([(MARGIN, yb+LABEL_H-px(1)),(P3_W-MARGIN, yb+LABEL_H-px(1))],
              fill=C_GOLD, width=max(1,px(0.3)))

    yb2 = yb + LABEL_H
    for pid, (cx,cy,cw,ch) in zip(range(6, 16), grid_cells(MARGIN, yb2, uw, zb_h, 5, 2)):
        draw_card(draw, cx, cy, cw, ch, pid)
        text_centered(draw, cx+cw-px(5), cy+ch-px(8), f"{pid:02d}", f_n, C_GOLD)

    return img


# ══════════════════════════════════════════════════════════════════════════════
# BOARD RETRO  (A3 portrait — tutte 20 carte in griglia 4×5)
# ══════════════════════════════════════════════════════════════════════════════
def make_back() -> Image.Image:
    img  = Image.new("RGB", (P3_W, P3_H), C_PAGE)
    draw = ImageDraw.Draw(img)
    f_t  = load_font(20); f_s = load_font(11); f_n = load_font(7)
    uw   = P3_W - 2*MARGIN
    zh   = P3_H - 2*MARGIN - LABEL_H

    mid = P3_W // 2
    text_centered(draw, mid, MARGIN+px(1),  "LIVELLO 3  —  TUTTE LE CARTE", f_t, C_INK)
    text_centered(draw, mid, MARGIN+px(11), "10 coppie  —  20 carte  (pid 00-19)", f_s, C_GOLD)
    draw.line([(MARGIN, MARGIN+LABEL_H-px(1)),(P3_W-MARGIN, MARGIN+LABEL_H-px(1))],
              fill=C_GOLD, width=max(1,px(0.3)))

    for pid, (cx,cy,cw,ch) in enumerate(grid_cells(MARGIN, MARGIN+LABEL_H, uw, zh, 4, 5)):
        draw_card(draw, cx, cy, cw, ch, pid)
        text_centered(draw, cx+cw-px(5), cy+ch-px(8), f"{pid:02d}", f_n, C_GOLD)

    return img


# ══════════════════════════════════════════════════════════════════════════════
# EXPORT CARTE SINGOLE  (per Vuforia Target Manager)
# ══════════════════════════════════════════════════════════════════════════════
def make_cards(out_dir: str = "cards"):
    os.makedirs(out_dir, exist_ok=True)
    for pid in range(20):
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
    import sys, io
    sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
    print(f"ArcanaMemory Card Generator  -  20 carte uniche  @ {DPI} DPI")
    print()
    print("[1/4] Generazione board_front.png (A3 portrait: L1 6 carte + L2 10 carte)...")
    make_front().save("board_front.png", dpi=(DPI, DPI))
    print("      -> board_front.png  OK")
    print("[2/4] Generazione board_back.png  (A3 portrait: tutte 20 carte, griglia 4x5)...")
    make_back().save("board_back.png", dpi=(DPI, DPI))
    print("      -> board_back.png   OK")
    print("[3/4] Generazione board_20.png    (A3 landscape: reference sheet)...")
    make_board().save("board_20.png", dpi=(DPI, DPI))
    print("      -> board_20.png     OK")
    print("[4/4] Export carte singole (cards/card_00..card_19)...")
    make_cards()
    print()
    print("20 carte uniche generate.")
    print()
    print("Motivi centrali (Layer 4):")
    labels = [
        "00 – Stella 4pt + griglia interna",
        "01 – Stella 6pt + ragnatela esagonale",
        "02 – Stella 8pt + doppio ottagono",
        "03 – Stella 5pt + spirale pentagonale",
        "04 – Quadrati annidati 5 anelli 45°",
        "05 – Triskelion triangolare",
        "06 – Croce maltese + bracket angolari",
        "07 – Croce ×45° + ottogoni concentrici",
        "08 – Ruota 12 raggi + nodi",
        "09 – Girante 8 pale + ottagono",
        "10 – Matrice 3×3 diamanti",
        "11 – Bussola 8 frecce cardinali",
        "12 – Labirinto quadrato angolare",
        "13 – Sunburst 24 raggi alternati",
        "14 – Nodo celtico angolare (5)",
        "15 – Spirale quadrata 6 passi",
        "16 – Triangoli radiali 8 settori",
        "17 – Clessidra ripetuta a croce",
        "18 – Anelli zig-zag concentrici",
        "19 – Mirino con tick-mark densi",
    ]
    for l in labels:
        print(f"  {l}")
    print()
    print("Layers per carta:")
    print("  L1 micro-texture (8 stili)  L2 frame+angoli (5×4 combo)")
    print("  L3 mid-ring (10 forme)      L4 motivo unico  L5 scatter accenti")
