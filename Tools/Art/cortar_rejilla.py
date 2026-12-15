"""Corta una hoja por REJILLA fija (para hojas donde los dibujos se tocan, como el Homúnculo con sus vasos).
Ejemplo: python Tools/Art/cortar_rejilla.py hoja.png 3 4 1 Assets/_Project/Art/Jefes/Homunculo Homunculo1_Normal01 ... Homunculo1_Ataca06
Quita los pedacitos del cuadro vecino que se meten en la celda y el tinte verde de los brillos.
Corta una hoja por rejilla fija. Todos los cuadros comparten el mismo recorte (relativo a su celda),
así la animación no brinca. uso: rejilla.py hoja filas cols escala outdir nombre1 nombre2 ... ('-' = celda vacía)"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image
sys.path.insert(0, str(Path(__file__).resolve().parent))
from quitar_fondo_verde import quitar_fondo  # noqa
hoja, filas, cols, k, out = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), float(sys.argv[4]), Path(sys.argv[5])
nombres = sys.argv[6:]
img = quitar_fondo(Image.open(hoja).convert("RGB"))
W, H = img.size
cw, ch = W / cols, H / filas
from scipy import ndimage
def limpiar(im):
    a = np.array(im)
    vis = a[..., 3] > 30
    lab, n = ndimage.label(vis)
    h, w = vis.shape
    for i in range(1, n + 1):
        m = lab == i
        ys, xs = np.nonzero(m)
        borde = ys.min() == 0 or xs.min() == 0 or ys.max() == h - 1 or xs.max() == w - 1
        if borde and m.sum() < 0.01 * h * w:
            a[m, 3] = 0   # pedacito del cuadro vecino que se metió en esta celda
    # quitar el tinte verde de bordes y brillos semitransparentes
    semi = a[..., 3] < 250
    r, g, b = a[..., 0].astype(int), a[..., 1].astype(int), a[..., 2].astype(int)
    tope = np.maximum(r, b)
    fix = semi & (g > tope)
    a[..., 1][fix] = tope[fix]
    return Image.fromarray(a)
cells = []
for i, n in enumerate(nombres):
    r, c = divmod(i, cols)
    if n == "-": continue
    cells.append((n, limpiar(img.crop((round(c * cw), round(r * ch), round(c * cw) + int(cw), round(r * ch) + int(ch))))))
x0 = y0 = 10**9; x1 = y1 = 0
for n, c in cells:
    a = np.asarray(c.getchannel("A")) > 60
    ys, xs = np.nonzero(a)
    x0, y0, x1, y1 = min(x0, xs.min()), min(y0, ys.min()), max(x1, xs.max() + 1), max(y1, ys.max() + 1)
box = (max(0, x0 - 2), max(0, y0 - 2), min(int(cw), x1 + 2), min(int(ch), y1 + 2))
out.mkdir(parents=True, exist_ok=True)
for n, c in cells:
    c = c.crop(box)
    if k != 1: c = c.resize((round(c.width * k), round(c.height * k)), Image.LANCZOS)
    c.save(out / f"{n}.png")
print(Path(hoja).name, "->", len(cells), "cuadros", c.size)
