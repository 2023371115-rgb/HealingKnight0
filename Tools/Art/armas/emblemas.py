"""Los símbolos de cada medicamento (en unidades: caben en un círculo de radio 1, centro 0,0)."""
from sdf import *

# Color del medicamento (el del juego), su tono profundo y el color del símbolo.
MEDS = {
    # nombre:            (color,             profundo,        símbolo, color del símbolo, acento)
    'Antibiotico':      ((64, 140, 255),   (26, 70, 185),   'capsula', CREAM, (26, 70, 185)),
    'Antiviral':        ((217, 242, 255),  (60, 120, 200),  'escudo', (60, 120, 200), CREAM),
    'Antiparasitario':  ((255, 184, 26),   (196, 104, 0),   'flecha', CREAM, None),
    'Antihistaminico':  ((179, 128, 255),  (100, 55, 200),  'flor', CREAM, (255, 205, 70)),
    'Antiinflamatorio': ((255, 128, 191),  (205, 55, 125),  'copo', CREAM, None),
    'Mucolitico':       ((140, 255, 153),  (36, 150, 70),   'burbujas', CREAM, None),
    'Anticonvulsivo':   ((255, 217, 77),   (205, 140, 0),   'rayo', CREAM, None),
    'Anticoagulante':   ((64, 242, 242),   (0, 140, 150),   'gota', (225, 45, 70), None),
}


def emblem(cv, kind, cx, cy, s, fill, accent=None, ow=None, deep=None):
    """Dibuja el símbolo 'kind' centrado en (cx, cy) con radio 's' px."""
    ow = ow if ow is not None else max(3.0, s * 0.16)
    T = lambda f, ang=0.0: transform(f, cx, cy, s, ang)

    if kind == 'capsula':
        a = T(segment(-0.5, 0, 0.5, 0, 0.36), 35)
        left = T(intersect(segment(-0.5, 0, 0.5, 0, 0.36), lambda X, Y: X), 35)
        cv.fill(a, OUTLINE, grow=ow)
        cv.fill(a, fill)
        cv.fill(left, accent or fill)
        cv.fill(T(box(0, 0, ow / s * 0.5, 0.4), 35), OUTLINE)   # la raya del medio
        shine(cv, a, T(ellipse(-0.42, 0.13, 0.22, 0.08), 35), 150)
        shine(cv, a, T(ellipse(0.34, 0.13, 0.2, 0.08), 35), 200)
    elif kind == 'escudo':
        sh = T(grow(polygon([(-0.62, 0.66), (0.62, 0.66), (0.62, 0.05), (0.0, -0.8), (-0.62, 0.05)]), 0.1))
        cv.fill(sh, OUTLINE, grow=ow)
        cv.fill(sh, fill)
        cross = T(union(box(0, 0.06, 0.13, 0.46, 0.04), box(0, 0.16, 0.4, 0.13, 0.04)))
        cv.fill(cross, accent or CREAM)
        shine(cv, sh, T(ellipse(-0.36, 0.42, 0.18, 0.12, 20)), 120)
    elif kind == 'flecha':
        ar = T(grow(union(box(-0.32, 0, 0.42, 0.17), polygon([(0.02, 0.58), (0.78, 0.0), (0.02, -0.58)])), 0.07), 25)
        cv.fill(ar, OUTLINE, grow=ow)
        cv.fill(ar, fill)
        shine(cv, ar, T(ellipse(-0.3, 0.07, 0.3, 0.06), 25), 130)
    elif kind == 'flor':
        import math
        petals = [circle(0.5 * math.cos(math.radians(90 + 72 * i)), 0.5 * math.sin(math.radians(90 + 72 * i)), 0.34) for i in range(5)]
        fl = T(union(*petals))
        cv.fill(fl, OUTLINE, grow=ow)
        cv.fill(fl, fill)
        center = T(circle(0, 0, 0.3))
        cv.fill(center, OUTLINE, grow=ow * 0.7)
        cv.fill(center, accent or (255, 205, 70, 255))
        shine(cv, center, T(circle(-0.09, 0.1, 0.1)), 190)
    elif kind == 'copo':
        import math
        arms = []
        for i in range(6):
            a = math.radians(90 + 60 * i)
            ex, ey = 0.82 * math.cos(a), 0.82 * math.sin(a)
            arms.append(segment(0, 0, ex, ey, 0.12))
            mx, my = 0.5 * math.cos(a), 0.5 * math.sin(a)
            for side in (-1, 1):
                b = a + side * math.radians(48)
                arms.append(segment(mx, my, mx + 0.26 * math.cos(b), my + 0.26 * math.sin(b), 0.09))
        fl = T(union(*arms))
        cv.fill(fl, OUTLINE, grow=ow)
        cv.fill(fl, fill)
    elif kind == 'burbujas':
        bs = [(-0.2, -0.18, 0.46), (0.46, 0.3, 0.3), (-0.3, 0.62, 0.2)]
        for bx, by, br in bs:
            c = T(circle(bx, by, br))
            cv.fill(c, OUTLINE, grow=ow * (0.75 if br < 0.3 else 1.0))
            cv.fill(c, fill)
            shine(cv, c, T(ellipse(bx - br * 0.32, by + br * 0.34, br * 0.32, br * 0.2, 30)), 230)
    elif kind == 'rayo':
        bolt = T(grow(polygon([(0.2, 0.9), (-0.52, -0.04), (-0.06, -0.04), (-0.26, -0.9), (0.52, 0.12), (0.06, 0.12), (0.34, 0.9)]), 0.05))
        cv.fill(bolt, OUTLINE, grow=ow)
        cv.fill(bolt, fill)
        shine(cv, bolt, T(ellipse(0.05, 0.55, 0.09, 0.22, -40)), 150)
    elif kind == 'gota':
        drop = T(smooth_union(circle(0, -0.26, 0.56), polygon([(-0.4, -0.02), (0.0, 0.88), (0.4, -0.02)]), 0.12))
        cv.fill(drop, OUTLINE, grow=ow)
        cv.fill(drop, fill)
        cv.fill(intersect(drop, lambda X, Y: -T(circle(-0.12, -0.12, 0.56))(X, Y)), shade_of(fill, 0.78))
        shine(cv, drop, T(ellipse(-0.22, -0.18, 0.12, 0.2, 20)), 210)
    elif kind == 'cruz':
        cr = T(union(box(0, 0, 0.2, 0.62, 0.06), box(0, 0, 0.62, 0.2, 0.06)))
        cv.fill(cr, OUTLINE, grow=ow)
        cv.fill(cr, fill)
    else:
        raise ValueError(kind)
