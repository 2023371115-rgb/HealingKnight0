"""Bombas, misiles e íconos de medicamento (sprites de caricatura). Lo usa Tools/Art/generar_armas.py."""
import math
from sdf import *
from emblemas import MEDS, emblem

GENERIC = ((236, 236, 240), (150, 150, 165), 'cruz', CREAM, None)


def body_ball(cv, cx, cy, r, color, ow):
    ball = circle(cx, cy, r)
    cv.fill(ball, OUTLINE, grow=ow)
    cv.fill(ball, rgb(color))
    # Sombra: media luna abajo a la derecha.
    cv.fill(intersect(ball, lambda X, Y: -circle(cx - r * 0.2, cy + r * 0.2, r * 0.98)(X, Y)), shade_of(color, 0.74))
    # Brillo: óvalo arriba a la izquierda y un puntito.
    shine(cv, ball, ellipse(cx - r * 0.42, cy + r * 0.46, r * 0.3, r * 0.17, 35), 215)
    shine(cv, ball, circle(cx - r * 0.7, cy + r * 0.12, r * 0.07), 200)
    return ball


def bomb(name, size=256):
    color, deep, kind, sym, accent = MEDS.get(name, GENERIC)
    S = size / 256.0
    cv = Canvas(size, size)
    ow = 11 * S
    cx, cy, r = 124 * S, 112 * S, 88 * S
    # Mecha (detrás de la tapa): cuerda curva con contorno, y su punta encendida.
    fuse_pts = [(128 * S, 200 * S), (134 * S, 222 * S), (150 * S, 234 * S), (170 * S, 236 * S), (184 * S, 228 * S)]
    fuse = polyline(fuse_pts, 6 * S)
    cv.fill(fuse, OUTLINE, grow=6 * S)
    cv.fill(fuse, (196, 150, 98, 255))
    cv.fill(intersect(fuse, lambda X, Y: -shift(fuse, -2 * S, 2.5 * S)(X, Y)), (150, 100, 60, 255))
    tip = circle(186 * S, 228 * S, 9 * S)
    cv.fill(tip, OUTLINE, grow=4 * S)
    cv.fill(tip, (255, 150, 40, 255))
    cv.fill(circle(184 * S, 230 * S, 4.5 * S), (255, 236, 140, 255))
    # Cuerpo.
    body_ball(cv, cx, cy, r, color, ow)
    # Tapa metálica con dos remaches.
    cap = box(126 * S, 196 * S, 34 * S, 17 * S, 8 * S, -6)
    part(cv, cap, (226, 228, 238, 255), outline=ow * 0.9, shade_size=7 * S, shade_color=(160, 162, 182, 255))
    shine(cv, cap, ellipse(114 * S, 204 * S, 16 * S, 4 * S, -6), 220)
    for rx in (106, 146):
        rv = circle(rx * S, (196 + (126 - rx) * math.tan(math.radians(6)) * -1) * S, 4.2 * S)
        cv.fill(rv, OUTLINE)
    # Símbolo del medicamento.
    emblem(cv, kind, cx + 2 * S, cy - 4 * S, r * 0.56, rgb(sym), accent and rgb(accent), ow=7 * S)
    return cv.image()


def med_icon(name, size=128):
    color, deep, kind, sym, accent = MEDS.get(name, GENERIC)
    S = size / 128.0
    cv = Canvas(size, size)
    ow = 7 * S
    cx, cy, r = 64 * S, 64 * S, 54 * S
    body_ball(cv, cx, cy, r, color, ow)
    emblem(cv, kind, cx + 1 * S, cy - 1 * S, r * 0.6, rgb(sym), accent and rgb(accent), ow=4.5 * S)
    return cv.image()


def missile(name, w=400, h=200):
    color, deep, kind, sym, accent = MEDS.get(name, GENERIC)
    S = w / 400.0
    cv = Canvas(w, h)
    ow = 10 * S
    cy = 100 * S
    fin_col = rgb(deep)
    # Aletas de atrás (arriba y abajo) y la tobera.
    for sgn in (1, -1):
        fin = grow(polygon([(96 * S, cy + sgn * 26 * S), (150 * S, cy + sgn * 26 * S), (112 * S, cy + sgn * 78 * S), (70 * S, cy + sgn * 80 * S)]), 6 * S)
        part(cv, fin, fin_col, outline=ow, shade_size=8 * S, shade_dir=(1, -sgn))
    noz = grow(polygon([(44 * S, cy + 22 * S), (82 * S, cy + 30 * S), (82 * S, cy - 30 * S), (44 * S, cy - 22 * S)]), 4 * S)
    part(cv, noz, (120, 116, 140, 255), outline=ow * 0.9, shade_size=7 * S, shade_color=(80, 74, 100, 255))
    # Cuerpo: cápsula del color del medicamento.
    bodyf = segment(118 * S, cy, 268 * S, cy, 44 * S)
    cv.fill(bodyf, OUTLINE, grow=ow)
    cv.fill(bodyf, rgb(color))
    cv.fill(intersect(bodyf, lambda X, Y: (cy - 20 * S) - Y), shade_of(color, 0.76))
    shine(cv, bodyf, box(186 * S, cy + 27 * S, 66 * S, 6 * S, 6 * S), 190)
    # Franja crema cerca de la cola.
    band = intersect(bodyf, box(126 * S, cy, 10 * S, 60 * S))
    cv.fill(band, OUTLINE, grow=4 * S)
    cv.fill(band, CREAM)
    cv.fill(intersect(band, lambda X, Y: (cy - 20 * S) - Y), (222, 206, 196, 255))
    # Punta crema (con su propio contorno = la raya que la separa del cuerpo).
    nose = intersect(ellipse(284 * S, cy, 86 * S, 44 * S), lambda X, Y: 276 * S - X)
    nose = intersect(ellipse(282 * S, cy, 90 * S, 44 * S), half_plane(1, 0, 270 * S))
    cv.fill(nose, OUTLINE, grow=ow)
    cv.fill(nose, CREAM)
    cv.fill(intersect(nose, lambda X, Y: (cy - 20 * S) - Y), (222, 206, 196, 255))
    shine(cv, nose, ellipse(318 * S, cy + 22 * S, 26 * S, 6 * S, -12), 230)
    # Ventanilla con el símbolo.
    win = circle(206 * S, cy + 2 * S, 31 * S)
    cv.fill(win, OUTLINE, grow=7 * S)
    cv.fill(win, CREAM)
    emblem(cv, kind, 206 * S, cy + 1 * S, 23 * S, rgb(deep) if sym == CREAM else rgb(sym), accent and rgb(accent), ow=4 * S)
    return cv.image()
