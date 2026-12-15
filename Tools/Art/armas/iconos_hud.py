"""Íconos del HUD (128 x 128): corazón, escudo, estrella, cerebro, reloj y jefe."""
import math
from sdf import *

RED = (238, 68, 85)
SKY = (102, 217, 255)
YELLOW = (255, 212, 77)
PINK = (255, 150, 190)
PURPLE = (160, 90, 220)


def heart(size=128):
    S = size / 128.0
    cv = Canvas(size, size)
    f = transform(union(box(0, -0.16, 0.5, 0.5, 0.12, 45), circle(-0.36, 0.2, 0.47), circle(0.36, 0.2, 0.47)), 64 * S, 66 * S, 52 * S)
    cv.fill(f, OUTLINE, grow=8 * S)
    cv.fill(f, rgb(RED))
    cv.fill(intersect(f, lambda X, Y: -shift(f, -8 * S, 8 * S)(X, Y)), shade_of(RED, 0.7))
    shine(cv, f, ellipse(40 * S, 88 * S, 13 * S, 8 * S, 35), 225)
    shine(cv, f, circle(30 * S, 74 * S, 3.6 * S), 210)
    return cv.image()


def shield(size=128):
    S = size / 128.0
    cv = Canvas(size, size)
    c = 64 * S
    outer = circle(c, c, 54 * S)
    cv.fill(outer, OUTLINE, grow=7 * S)
    cv.fill(outer, rgb(SKY))
    cv.fill(intersect(outer, lambda X, Y: -circle(c - 9 * S, c + 9 * S, 54 * S)(X, Y)), shade_of(SKY, 0.7))
    inner = circle(c, c, 35 * S)
    cv.fill(inner, OUTLINE, grow=6 * S)
    cv.fill(inner, CREAM)
    cross = union(box(c, c, 9 * S, 25 * S, 2.5 * S), box(c, c, 25 * S, 9 * S, 2.5 * S))
    cv.fill(cross, OUTLINE)
    shine(cv, outer, ellipse(38 * S, 92 * S, 12 * S, 6 * S, 40), 220)
    return cv.image()


def star(size=128):
    S = size / 128.0
    cv = Canvas(size, size)
    pts = []
    for i in range(10):
        a = math.radians(90 + 36 * i)
        rr = 0.95 if i % 2 == 0 else 0.44
        pts.append((rr * math.cos(a), rr * math.sin(a)))
    f = transform(grow(polygon(pts), 0.08), 64 * S, 60 * S, 52 * S)
    cv.fill(f, OUTLINE, grow=7 * S)
    cv.fill(f, rgb(YELLOW))
    cv.fill(intersect(f, lambda X, Y: -shift(f, -7 * S, 7 * S)(X, Y)), (236, 150, 34, 255))
    shine(cv, f, ellipse(52 * S, 82 * S, 9 * S, 5 * S, 30), 230)
    return cv.image()


def brain(size=128):
    S = size / 128.0
    cv = Canvas(size, size)
    blobs = [(-0.42, 0.18, 0.4), (-0.12, 0.42, 0.38), (0.24, 0.42, 0.38), (0.5, 0.12, 0.38), (0.3, -0.22, 0.4),
             (-0.12, -0.2, 0.42), (-0.5, -0.12, 0.34), (0.12, 0.05, 0.45)]
    f = transform(union(*[circle(x, y, r) for x, y, r in blobs]), 64 * S, 68 * S, 50 * S)
    stem = transform(box(0.18, -0.62, 0.15, 0.26, 0.1, -15), 64 * S, 68 * S, 50 * S)
    cv.fill(stem, OUTLINE, grow=6 * S)
    cv.fill(stem, (230, 120, 160, 255))
    cv.fill(f, OUTLINE, grow=7 * S)
    cv.fill(f, rgb(PINK))
    cv.fill(intersect(f, lambda X, Y: -shift(f, -7 * S, 7 * S)(X, Y)), shade_of(PINK, 0.74))
    T = lambda pts: transform(polyline(pts, 0.045), 64 * S, 68 * S, 50 * S)
    for line in ([(0.02, 0.78), (0.0, 0.4), (0.06, 0.05), (0.0, -0.3)],
                 [(-0.55, 0.3), (-0.3, 0.2), (-0.32, -0.05)],
                 [(0.35, 0.6), (0.38, 0.28), (0.62, 0.18)],
                 [(0.3, 0.0), (0.4, -0.25), (0.25, -0.45)],
                 [(-0.6, -0.2), (-0.35, -0.3), (-0.2, -0.5)]):
        cv.fill(T(line), OUTLINE)
    shine(cv, f, ellipse(44 * S, 98 * S, 10 * S, 5 * S, 25), 210)
    return cv.image()


def clock(size=128):
    S = size / 128.0
    cv = Canvas(size, size)
    c = 64 * S
    for sx in (-1, 1):
        bell = circle(c + sx * 34 * S, 98 * S, 15 * S)
        cv.fill(bell, OUTLINE, grow=6 * S)
        cv.fill(bell, rgb(RED))
    face = circle(c, 58 * S, 46 * S)
    cv.fill(face, OUTLINE, grow=7 * S)
    cv.fill(face, rgb(RED))
    cv.fill(intersect(face, lambda X, Y: -circle(c - 6 * S, 64 * S, 46 * S)(X, Y)), shade_of(RED, 0.7))
    inner = circle(c, 58 * S, 34 * S)
    cv.fill(inner, OUTLINE, grow=5 * S)
    cv.fill(inner, CREAM)
    cv.fill(segment(c, 58 * S, c, 82 * S, 4.5 * S), OUTLINE)
    cv.fill(segment(c, 58 * S, c + 17 * S, 50 * S, 4.5 * S), OUTLINE)
    cv.fill(circle(c, 58 * S, 6 * S), (238, 68, 85, 255))
    shine(cv, face, ellipse(38 * S, 84 * S, 9 * S, 5 * S, 40), 220)
    return cv.image()


def boss(size=128):
    """Germen enojado con corona (ícono del jefe cuando no hay dibujo)."""
    S = size / 128.0
    cv = Canvas(size, size)
    c = (64 * S, 56 * S)
    knobs = []
    for i in range(9):
        a = math.radians(90 + 40 * i)
        knobs.append(segment(0, 0, 0.84 * math.cos(a), 0.84 * math.sin(a), 0.07))
        knobs.append(circle(0.86 * math.cos(a), 0.86 * math.sin(a), 0.15))
    spikes = transform(union(*knobs), c[0], c[1], 48 * S)
    bodyf = transform(circle(0, 0, 0.66), c[0], c[1], 48 * S)
    col = rgb(PURPLE)
    cv.fill(spikes, OUTLINE, grow=6 * S)
    cv.fill(spikes, shade_of(PURPLE, 0.8))
    cv.fill(bodyf, OUTLINE, grow=7 * S)
    cv.fill(bodyf, col)
    cv.fill(intersect(bodyf, lambda X, Y: -shift(bodyf, -7 * S, 7 * S)(X, Y)), shade_of(PURPLE, 0.72))
    # Ojos enojados.
    for sx in (-1, 1):
        eye = ellipse(c[0] + sx * 13 * S, c[1] + 2 * S, 8.5 * S, 10 * S)
        cv.fill(eye, OUTLINE, grow=3.5 * S)
        cv.fill(eye, CREAM)
        cv.fill(circle(c[0] + sx * 11 * S, c[1] - 0.5 * S, 4.2 * S), OUTLINE)
        cv.fill(segment(c[0] + sx * 24 * S, c[1] + 16 * S, c[0] + sx * 5 * S, c[1] + 9 * S, 3.6 * S), OUTLINE)
    mouth = intersect(ellipse(c[0], c[1] - 17 * S, 13 * S, 7 * S), lambda X, Y: Y - (c[1] - 17 * S))
    cv.fill(mouth, OUTLINE, grow=3 * S)
    cv.fill(mouth, (120, 20, 50, 255))
    for fx in (-6, 6):
        cv.fill(polygon([(c[0] + (fx - 3) * S, c[1] - 17 * S), (c[0] + (fx + 3) * S, c[1] - 17 * S), (c[0] + fx * S, c[1] - 23 * S)]), CREAM)
    # Corona.
    crown = grow(polygon([(40 * S, 104 * S), (88 * S, 104 * S), (94 * S, 124 * S), (78 * S, 112 * S), (64 * S, 126 * S), (50 * S, 112 * S), (34 * S, 124 * S)]), 2 * S)
    cv.fill(crown, OUTLINE, grow=5 * S)
    cv.fill(crown, rgb(YELLOW))
    cv.fill(intersect(crown, lambda X, Y: 108 * S - Y), (236, 150, 34, 255))
    shine(cv, bodyf, ellipse(c[0] - 16 * S, c[1] + 18 * S, 8 * S, 4.5 * S, 35), 200)
    return cv.image()
