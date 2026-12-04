"""
Agranda dibujos (sprites) para que se vean NÍTIDOS en el juego, con inteligencia artificial (Real-ESRGAN, su modelo
para caricatura "realesr-animevideov3"), cuidando la transparencia.

    python Tools/Art/agrandar.py <factor> <archivo.png o carpeta> ...

Ejemplos:
    python Tools/Art/agrandar.py 2 Assets/_Project/Art/Jefes/TCruzi/TCruzi_Derrotado01.png
    python Tools/Art/agrandar.py 2 Assets/_Project/Art/Jefes/TCruzi          (todos los PNG de esa carpeta)
    python Tools/Art/agrandar.py 2 dibujo.png --salida prueba                (no toca el original: guarda en prueba/)

Por qué: la cámara muestra 100 píxeles por unidad a 1080p. Un dibujo con menos píxeles por unidad (sobre todo los
cuadros de una hoja de animación, que salen chicos al cortarla) se estira en la pantalla y se ve borroso. Agrandado
con el modelo ya trae los píxeles que la pantalla necesita, con orillas limpias.

Qué hace con cada PNG:
  1. Lo agranda exactamente <factor> veces (de 1 a 4; el modelo agranda x4 y luego se ajusta con Lanczos).
  2. La transparencia también la agranda el modelo, y lo casi transparente queda transparente (sin halo).
  3. Multiplica spritePixelsToUnits de su .meta por el mismo factor, así en el juego MIDE LO MISMO
     (con --sin-meta no lo toca). Si la textura está recortada en Unity (Sprite Mode = Multiple), también agranda
     cada recorte (rect y border) para que sigan tomando el mismo pedazo del dibujo. Si el código fija los píxeles
     por unidad de ese dibujo (por ejemplo PrefabSetup.HomunculusPpu), cámbialo ahí también.
  4. Sobrescribe el PNG: haz commit antes por si quieres regresar, y no lo corras dos veces sobre el mismo dibujo.
Se salta los dibujos cuyos sprites tienen contorno o malla hechos a mano en el Sprite Editor (habría que rehacerlos).

Necesita: pip install onnxruntime numpy pillow
El modelo (modelos/realesr-animevideov3.onnx) es Real-ESRGAN de Xintao Wang, pasado a ONNX; licencia BSD 3-Clause
en modelos/LICENCIA_Real-ESRGAN.txt.
"""
import argparse
import math
import os
import re
import sys
import time
from pathlib import Path

import numpy as np
from PIL import Image

MODEL = Path(__file__).resolve().parent / "modelos" / "realesr-animevideov3.onnx"
TILE = 320   # pedazos de 320 px (con orilla de 24) para que las imágenes grandes no se acaben la memoria
PAD = 24
NEIGHBORS = ((-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (-1, 1), (1, -1), (1, 1))

_session = None


def session():
    global _session
    if _session is None:
        try:
            import onnxruntime as ort
        except ImportError:
            sys.exit("Falta onnxruntime. Instálalo con:  pip install onnxruntime numpy pillow")
        if not MODEL.exists():
            sys.exit(f"No encuentro el modelo: {MODEL}")
        opts = ort.SessionOptions()
        opts.intra_op_num_threads = os.cpu_count() or 2
        _session = ort.InferenceSession(str(MODEL), opts, providers=["CPUExecutionProvider"])
    return _session


def run_model(rgb):
    """rgb: alto x ancho x 3 (0..1) -> 4 veces más grande."""
    x = np.ascontiguousarray(rgb.transpose(2, 0, 1)[None], dtype=np.float32)
    y = session().run(None, {"x": x})[0][0]
    return np.clip(y.transpose(1, 2, 0), 0.0, 1.0)


def super_resolve(rgb):
    """Como run_model, pero por pedazos si la imagen es grande (cada pedazo con orilla para que no se noten las uniones)."""
    h, w, _ = rgb.shape
    if h * w <= TILE * TILE * 2:
        return run_model(rgb)
    out = np.zeros((h * 4, w * 4, 3), np.float32)
    for y0 in range(0, h, TILE):
        for x0 in range(0, w, TILE):
            y1, x1 = min(h, y0 + TILE), min(w, x0 + TILE)
            py0, px0, py1, px1 = max(0, y0 - PAD), max(0, x0 - PAD), min(h, y1 + PAD), min(w, x1 + PAD)
            piece = run_model(rgb[py0:py1, px0:px1])
            oy, ox = (y0 - py0) * 4, (x0 - px0) * 4
            out[y0 * 4:y1 * 4, x0 * 4:x1 * 4] = piece[oy:oy + (y1 - y0) * 4, ox:ox + (x1 - x0) * 4]
    return out


def shift(a, dy, dx):
    """La imagen recorrida (dy, dx) sin dar la vuelta por las orillas (lo que entra queda en 0)."""
    out = np.zeros_like(a)
    h, w = a.shape[:2]
    src_y, dst_y = (slice(0, h - dy), slice(dy, h)) if dy >= 0 else (slice(-dy, h), slice(0, h + dy))
    src_x, dst_x = (slice(0, w - dx), slice(dx, w)) if dx >= 0 else (slice(-dx, w), slice(0, w + dx))
    out[dst_y, dst_x] = a[src_y, src_x]
    return out


def bleed(rgb, alpha, steps=PAD):
    """Los píxeles transparentes toman el color de los visibles de al lado: así la orilla no sale verde ni negra."""
    known = alpha >= 0.02
    if known.all() or not known.any():
        return rgb
    out = np.where(known[..., None], rgb, 0.0).astype(np.float32)
    for _ in range(steps):
        unknown = ~known
        if not unknown.any():
            break
        acc = np.zeros_like(out)
        count = np.zeros(known.shape, np.float32)
        for dy, dx in NEIGHBORS:
            k = shift(known, dy, dx)
            acc += shift(out, dy, dx) * k[..., None]
            count += k
        grow = unknown & (count > 0)
        out[grow] = acc[grow] / count[grow][:, None]
        known = known | grow
    if not known.all():
        out[~known] = out[known].mean(axis=0)
    return out


def upscale(image, factor):
    size = (max(1, round(image.width * factor)), max(1, round(image.height * factor)))
    has_alpha = image.mode in ("RGBA", "LA", "PA") or (image.mode == "P" and "transparency" in image.info)
    if not has_alpha:
        big = Image.fromarray((super_resolve(np.asarray(image.convert("RGB"), np.float32) / 255.0) * 255.0 + 0.5).astype(np.uint8), "RGB")
        return big if big.size == size else big.resize(size, Image.LANCZOS)

    a = np.asarray(image.convert("RGBA"), np.float32) / 255.0
    alpha = a[..., 3]
    big_rgb = super_resolve(bleed(a[..., :3], alpha))
    big_alpha = super_resolve(np.repeat(alpha[..., None], 3, axis=2)).mean(axis=2)
    big = Image.fromarray((np.dstack([big_rgb, big_alpha]) * 255.0 + 0.5).astype(np.uint8), "RGBA")
    if big.size != size:
        big = big.resize(size, Image.LANCZOS)
    pixels = np.asarray(big).copy()
    pixels[pixels[..., 3] < 6] = 0   # lo casi transparente, transparente del todo (sin halo)
    return Image.fromarray(pixels, "RGBA")


def read_meta(png):
    meta = png.with_name(png.name + ".meta")
    if not meta.exists():
        return meta, None
    with open(meta, encoding="utf-8", newline="") as f:
        return meta, f.read()


def has_hand_made_shapes(text):
    """¿Algún sprite trae contorno, forma física o malla dibujados a mano? (listas no vacías en el .meta)"""
    return re.search(r"^\s+(outline|physicsShape|vertices|bones):[ \t]*\r?$", text, re.M) is not None


def scale_rects(text, factor, size):
    """Agranda los recortes de cada sprite (rect: hacia afuera, para no cortar el dibujo; border: redondeado)."""
    width, height = size
    lines = text.split("\n")
    out, i, changed = [], 0, 0
    while i < len(lines):
        line = lines[i]
        m = re.match(r"^(\s+)rect:[ \t]*\r?$", line)
        if m:
            indent, fields, j = len(m.group(1)), {}, i + 1
            while j < len(lines):
                f = re.match(r"^(\s+)(\w+): ([-0-9.eE+]+)[ \t]*\r?$", lines[j])
                if not f or len(f.group(1)) <= indent:
                    break
                fields[f.group(2)] = float(f.group(3))
                j += 1
            if all(k in fields for k in ("x", "y", "width", "height")):
                x0 = max(0, math.floor(fields["x"] * factor))
                y0 = max(0, math.floor(fields["y"] * factor))
                x1 = min(width, math.ceil((fields["x"] + fields["width"]) * factor))
                y1 = min(height, math.ceil((fields["y"] + fields["height"]) * factor))
                new = {"x": x0, "y": y0, "width": x1 - x0, "height": y1 - y0}
                out.append(line)
                for k in range(i + 1, j):
                    f = re.match(r"^(\s+)(\w+): [^\r]*(\r?)$", lines[k])
                    out.append(f"{f.group(1)}{f.group(2)}: {new[f.group(2)]}{f.group(3)}" if f and f.group(2) in new else lines[k])
                changed += 1
                i = j
                continue
        b = re.match(r"^(\s+(?:border|spriteBorder): )\{x: ([-0-9.eE+]+), y: ([-0-9.eE+]+), z: ([-0-9.eE+]+), w: ([-0-9.eE+]+)\}(\r?)$", line)
        if b and any(float(v) != 0 for v in b.groups()[1:5]):
            vals = [round(float(v) * factor) for v in b.groups()[1:5]]
            line = f"{b.group(1)}{{x: {vals[0]}, y: {vals[1]}, z: {vals[2]}, w: {vals[3]}}}{b.group(6)}"
        out.append(line)
        i += 1
    return "\n".join(out), changed


def fix_meta(meta, text, factor, new_size):
    """Multiplica los píxeles por unidad (el dibujo mide lo mismo en el juego) y agranda los recortes de Unity.
    Devuelve una nota para la consola."""
    m = re.search(r"^(\s*spritePixelsToUnits: )([-0-9.eE+]+)[ \t]*\r?$", text, re.M)
    if not m:
        return "su .meta no tiene píxeles por unidad"
    old = float(m.group(2))
    new = old * factor
    text = text[:m.start(2)] + f"{new:.7g}" + text[m.end(2):]
    text, rects = scale_rects(text, factor, new_size)
    with open(meta, "w", encoding="utf-8", newline="") as f:
        f.write(text)
    note = f"px por unidad {old:g} -> {new:.7g}"
    if re.search(r"^\s*spriteMode: 2[ \t]*\r?$", text, re.M):
        note += f", {rects} recorte(s) agrandado(s)"
    limit = re.search(r"^\s*maxTextureSize: (\d+)", text, re.M)
    if limit and max(new_size) > int(limit.group(1)):
        note += f"  ¡OJO! mide más que su Max Size ({limit.group(1)}): súbelo en Unity o se encoge"
    return note


def collect(paths):
    files = []
    for p in map(Path, paths):
        if p.is_dir():
            files += sorted(q for q in p.glob("*.png") if q.is_file())
        elif p.suffix.lower() == ".png" and p.is_file():
            files.append(p)
        else:
            print(f"(no es PNG ni carpeta, lo salto) {p}")
    return files


def main():
    parser = argparse.ArgumentParser(description="Agranda dibujos con Real-ESRGAN para que se vean nítidos.")
    parser.add_argument("factor", type=float, help="cuántas veces más grande (de 1 a 4; lo normal: 2)")
    parser.add_argument("rutas", nargs="+", help="PNG o carpetas con PNG")
    parser.add_argument("--sin-meta", action="store_true", help="no cambiar los píxeles por unidad del .meta")
    parser.add_argument("--salida", help="carpeta donde guardar las copias agrandadas (no toca los originales ni su .meta)")
    args = parser.parse_args()
    if not 1.0 < args.factor <= 4.0:
        sys.exit("El factor va de 1 a 4 (por ejemplo 2 o 2.5).")
    files = collect(args.rutas)
    if not files:
        sys.exit("No encontré PNG.")
    out_dir = Path(args.salida) if args.salida else None
    if out_dir:
        out_dir.mkdir(parents=True, exist_ok=True)

    for png in files:
        meta, text = read_meta(png)
        if text and not out_dir and not args.sin_meta and has_hand_made_shapes(text):
            print(f"{png.name}: sus sprites tienen contorno o malla hechos a mano en Unity; lo salto (habría que rehacerlos)")
            continue
        start = time.time()
        with Image.open(png) as image:
            image.load()
            before = image.size
            big = upscale(image, args.factor)
        target = out_dir / png.name if out_dir else png
        big.save(target, optimize=True)
        note = ""
        if not out_dir and not args.sin_meta:
            note = fix_meta(meta, text, args.factor, big.size) if text else "sin .meta (Unity lo crea al abrir el proyecto)"
        print(f"{png.name}: {before[0]}x{before[1]} -> {big.width}x{big.height} ({time.time() - start:.1f} s)  {note}".rstrip(), flush=True)


if __name__ == "__main__":
    main()
