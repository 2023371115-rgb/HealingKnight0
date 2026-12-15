"""Dibujo vectorial con campos de distancia (SDF) para sprites de caricatura: contorno grueso, colores planos,
sombra interna y brillo. Coordenadas en píxeles con Y hacia ARRIBA. Una figura es una función f(X, Y) -> distancia
(negativa adentro)."""
import numpy as np
from PIL import Image

OUTLINE = (45, 12, 22, 255)
CREAM = (255, 245, 230, 255)
WHITE = (255, 255, 255, 255)


def rgb(c, a=255):
    return (int(c[0]), int(c[1]), int(c[2]), a if len(c) < 4 else c[3])


def mix(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3)) + (255,)


def shade_of(c, k=0.72):
    """Tono de sombra: más oscuro y un poco hacia el morado (sombras de caricatura)."""
    r, g, b = c[:3]
    return (int(r * k * 0.92 + 12), int(g * k * 0.86), int(b * k + 26 * (1 - k)), 255)


class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.rgba = np.zeros((h, w, 4), np.float64)
        ys, xs = np.mgrid[0:h, 0:w]
        self.X = xs + 0.5
        self.Y = (h - ys) - 0.5

    def cover(self, f, grow=0.0):
        return np.clip(0.5 - (f(self.X, self.Y) - grow), 0.0, 1.0)

    def paint(self, cov, color):
        a = cov * (color[3] / 255.0 if len(color) > 3 else 1.0)
        c = np.array(color[:3], np.float64) / 255.0
        da = self.rgba[..., 3]
        oa = a + da * (1 - a)
        safe = np.maximum(oa, 1e-9)[..., None]
        self.rgba[..., :3] = (c * a[..., None] + self.rgba[..., :3] * (da * (1 - a))[..., None]) / safe
        self.rgba[..., 3] = oa

    def fill(self, f, color, grow=0.0):
        self.paint(self.cover(f, grow), color)

    def image(self):
        out = np.clip(self.rgba * 255.0 + 0.5, 0, 255).astype(np.uint8)
        return Image.fromarray(out, 'RGBA')


# ---------- figuras ----------

def circle(cx, cy, r):
    return lambda X, Y: np.hypot(X - cx, Y - cy) - r


def ellipse(cx, cy, rx, ry, ang=0.0):
    ca, sa = np.cos(np.radians(ang)), np.sin(np.radians(ang))

    def f(X, Y):
        x, y = X - cx, Y - cy
        u, v = x * ca + y * sa, -x * sa + y * ca
        k = np.hypot(u / rx, v / ry)
        return (k - 1.0) * min(rx, ry)
    return f


def box(cx, cy, hw, hh, r=0.0, ang=0.0):
    ca, sa = np.cos(np.radians(ang)), np.sin(np.radians(ang))

    def f(X, Y):
        x, y = X - cx, Y - cy
        u, v = np.abs(x * ca + y * sa), np.abs(-x * sa + y * ca)
        qx, qy = u - (hw - r), v - (hh - r)
        return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r
    return f


def segment(ax, ay, bx, by, r):
    def f(X, Y):
        px, py = X - ax, Y - ay
        dx, dy = bx - ax, by - ay
        h = np.clip((px * dx + py * dy) / max(dx * dx + dy * dy, 1e-9), 0, 1)
        return np.hypot(px - dx * h, py - dy * h) - r
    return f


def polyline(points, r):
    segs = [segment(points[i][0], points[i][1], points[i + 1][0], points[i + 1][1], r) for i in range(len(points) - 1)]
    return union(*segs)


def polygon(points, r=0.0):
    pts = [(float(x), float(y)) for x, y in points]

    def f(X, Y):
        d = np.full(X.shape, np.inf)
        s = np.ones(X.shape)
        n = len(pts)
        j = n - 1
        for i in range(n):
            vi, vj = pts[i], pts[j]
            ex, ey = vj[0] - vi[0], vj[1] - vi[1]
            wx, wy = X - vi[0], Y - vi[1]
            h = np.clip((wx * ex + wy * ey) / max(ex * ex + ey * ey, 1e-9), 0, 1)
            bx, by = wx - ex * h, wy - ey * h
            d = np.minimum(d, bx * bx + by * by)
            c1 = Y >= vi[1]
            c2 = Y < vj[1]
            c3 = ex * wy > ey * wx
            flip = (c1 & c2 & c3) | (~c1 & ~c2 & ~c3)
            s = np.where(flip, -s, s)
            j = i
        return s * np.sqrt(d) - r
    return f


def union(*fs):
    def f(X, Y):
        d = fs[0](X, Y)
        for g in fs[1:]:
            d = np.minimum(d, g(X, Y))
        return d
    return f


def smooth_union(a, b, k):
    def f(X, Y):
        da, db = a(X, Y), b(X, Y)
        h = np.clip(0.5 + 0.5 * (db - da) / k, 0, 1)
        return db * (1 - h) + da * h - k * h * (1 - h)
    return f


def intersect(*fs):
    def f(X, Y):
        d = fs[0](X, Y)
        for g in fs[1:]:
            d = np.maximum(d, g(X, Y))
        return d
    return f


def subtract(a, b):
    return lambda X, Y: np.maximum(a(X, Y), -b(X, Y))


def shift(f, dx, dy):
    return lambda X, Y: f(X - dx, Y - dy)


def grow(f, d):
    return lambda X, Y: f(X, Y) - d


def half_plane(nx, ny, c):
    """Adentro donde nx*x + ny*y > c."""
    n = np.hypot(nx, ny)
    return lambda X, Y: (c - (nx * X + ny * Y)) / n


def transform(f, cx, cy, scale, ang=0.0):
    """Lleva una figura hecha en unidades (centro 0,0) a píxeles: centro (cx, cy), 'scale' px por unidad."""
    ca, sa = np.cos(np.radians(ang)), np.sin(np.radians(ang))

    def g(X, Y):
        x, y = (X - cx) / scale, (Y - cy) / scale
        u, v = x * ca + y * sa, -x * sa + y * ca
        return f(u, v) * scale
    return g


# ---------- piezas con estilo ----------

def part(cv, f, color, outline=8.0, shade=True, shade_dir=(1, -1), shade_size=0.0, shade_color=None, line=OUTLINE):
    """Una pieza: contorno, relleno y una franja de sombra pegada a la orilla de abajo a la derecha."""
    if outline > 0:
        cv.fill(f, line, grow=outline)
    cv.fill(f, color)
    if shade and shade_size > 0:
        sx, sy = shade_dir
        n = np.hypot(sx, sy)
        dx, dy = sx / n * shade_size, sy / n * shade_size
        band = intersect(f, lambda X, Y: -f(X + dx, Y + dy))
        cv.fill(band, shade_color or shade_of(color))


def shine(cv, f_clip, f_shine, alpha=200):
    cv.fill(intersect(f_clip, f_shine), (255, 255, 255, alpha))


def save(img, path, size=None):
    if size is not None:
        img = img.resize(size, Image.LANCZOS)
    img.save(path, optimize=True)
    return img
