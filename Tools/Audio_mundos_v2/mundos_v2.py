"""
CUATRO MUNDOS de Healing Knight, versión 2: canciones de más de dos minutos, con forma propia y mezcla por canales.

    Digestivo_Estomago    -> estomago_v2.py   72 compases, 2:15
    Respiratorio_Traquea  -> traquea_v2.py    80 compases, 2:19
    Nervioso_Medula       -> medula_v2.py     96 compases, 2:14
    Circulatorio_Rinon    -> rinon_v2.py      64 compases, 2:22

Son PROTOTIPOS: se guardan en prototipos/ y este script no sabe instalarlos. Conservan el BPM, el swing, la tonalidad y las seis
capas, y los compases que retoman de la canción de partida llevan los mismos acordes y el mismo tema.

    python mundos_v2.py --lista                 la forma de cada mundo, con sus tiempos, sin sintetizar
    python mundos_v2.py --revisar               notas contra acordes y registros, sin guardar
    python mundos_v2.py --mundo estomago        uno (estomago, traquea, medula, rinon); se puede repetir
    python mundos_v2.py --todos                 los cuatro (~2 minutos cada uno)

Cada mundo pide unos 3 GB de memoria. Con 8 GB libres se pueden hacer dos a la vez: --procesos 2
"""
import argparse
import hashlib
import json
from multiprocessing import get_context
from multiprocessing.connection import wait
from pathlib import Path

import numpy as np

import compositor_v7 as cv
import mesa_mundos as mesa
from estomago_v2 import ESTOMAGO
from forma_mundos import Cancion, Textura, Transicion, componer
from generar_musica_adaptativa import CAPAS, SALIDA, SR, Pista, guardar, rms_db
from medula_v2 import MEDULA
from rinon_v2 import RINON
from traquea_v2 import TRAQUEA

AQUI = Path(__file__).resolve().parent
PROTOTIPOS = AQUI / "prototipos"
MUNDOS = {"estomago": ESTOMAGO, "traquea": TRAQUEA, "medula": MEDULA, "rinon": RINON}


# ================================================================ guardar (solo en prototipos/)

def carpeta_de(m, raiz=None):
    """Dónde se guarda un prototipo. Se niega a escribir en la música del juego o en cualquier carpeta Assets."""
    destino = (Path(raiz) if raiz else PROTOTIPOS).resolve() / m.nombre
    if SALIDA.resolve() in (destino, *destino.parents) or "assets" in [p.lower() for p in destino.parts]:
        raise SystemExit(f"{destino} es una carpeta del juego: los prototipos no se instalan")
    return destino


def huella(x):
    return hashlib.sha256(np.ascontiguousarray(x, dtype="<f4").tobytes()).hexdigest()


def manifest(m, c):
    """Las mismas 8 claves que ya lee el juego. Solo cambian bars, samples y el largo de sections (un nombre por compás, de los
    cinco de siempre: así, lo que busque 'Clímax' lo sigue encontrando)."""
    clase = {s.nombre: s.clase for s in m.forma}
    return {"level": m.nombre, "bpm": c.bpm, "bars": c.total, "sampleRate": SR, "samples": c.p.n, "layers": list(CAPAS), "generator": 7,
            "sections": [clase[s] for s in c.secc]}


def claridades(m, bandas, capas, x=1.0, pesos=7):
    """Cuánto se distingue cada canal (0-100) en la canción entera, con el juego a esa intensidad y con esos volúmenes por capa."""
    todo = mesa.por_bandas(cv.a_intensidad(capas, pesos, x))
    sale = {}
    for nombre, e in bandas.items():
        w = float(cv.peso(pesos, m.mesa[nombre].capa, x)) ** 2
        if w > 1e-3:
            v = mesa.claridad(e * w, np.maximum(todo, e * w))
            if v is not None:
                sale[nombre] = round(v, 1)
    return sale


def hacer(clave, raiz=None):
    m = MUNDOS[clave]
    destino = carpeta_de(m, raiz)
    c = componer(m)
    capas, bandas = mesa.mezclar(c, m, medir=True)
    destino.mkdir(parents=True, exist_ok=True)
    for capa, x in capas.items():
        guardar(destino / capa, x, True)
    (destino / "manifest.json").write_text(json.dumps(manifest(m, c), indent=2, ensure_ascii=False), encoding="utf-8")
    escucha = destino / "escucha"
    escucha.mkdir(exist_ok=True)
    guardar(escucha / "Mezcla_explorar", cv.a_intensidad(capas, 7, 0.0), True)
    guardar(escucha / "Mezcla_pelear", cv.a_intensidad(capas, 7, 1.0), True)
    guardar(escucha / "Mezcla_partida", cv.partida(capas, c.bpm, 7), True)
    barra = c.p.n / SR / c.total
    (destino / "prototipo.json").write_text(json.dumps({
        "titulo": m.titulo, "idea": m.idea, "parte_de": m.base, "version": 2, "segundos": round(c.p.n / SR, 2),
        "forma": [{"seccion": s.nombre, "clase": s.clase, "compases": s.compases, "empieza_s": round(c.inicio[s.nombre] * barra, 2),
                   "nueva": s.de < 0} for s in m.forma],
        "instrumentos": sorted({t[0] for t in c.tocado}), "claridad_al_pelear": claridades(m, bandas, capas),
        "rms_db": {capa: round(rms_db(x), 2) for capa, x in capas.items()},
        "pico": {capa: round(float(np.max(np.abs(x))), 3) for capa, x in capas.items()},
        "huella_del_audio": {capa: huella(x) for capa, x in capas.items()}}, indent=2, ensure_ascii=False), encoding="utf-8")
    return m.nombre, avisos(m, c)


# ================================================================ mirar sin sintetizar

def solo_notas(m):
    """La canción con todas sus notas, sin hacer ningún sonido (tarda un segundo)."""
    import forma_mundos as fm
    antes = Pista.poner, fm.render_linea
    Pista.poner = lambda *a, **k: None
    fm.render_linea = lambda p, *a, **k: np.zeros(p.n, np.float32)
    try:
        c = Cancion(m)
        for parte in m.partes():
            if not isinstance(parte, (Textura, Transicion, fm.Frase)):
                parte.tocar(c)
            elif isinstance(parte, fm.Frase):
                fm._anotar(c, parte.nombre, parte.canal, fm._lista(parte.notas, c), parte.tema)
        return c
    finally:
        Pista.poner, fm.render_linea = antes


def avisos(m, c):
    """Notas nuevas que caen en tiempo fuerte y no son del acorde ni una tensión. Lo que viene de la canción de partida no se revisa."""
    partida = {c.inicio[s.nombre] + i for s in m.forma if s.de >= 0 for i in range(s.compases)}
    sale = set()
    for nombre, _, ini, midi, _ in c.tocado:
        ac = c.acorde(ini)
        rel = (midi - ac.raiz) % 12
        vale = {2, 9, 10} | ({5} if ac.tercera == 3 else {11} if ac.tercera == 4 else set())
        cc = int(ini // 16)
        if ini % 4 == 0 and cc not in partida and midi % 12 not in ac.tonos and rel not in vale:
            sale.add(f"{c.seccion(cc)}, compás {c.pos(cc) + 1}, paso {ini % 16:g}: {nombre} toca {midi} sobre {ac.simbolo}")
    return sorted(sale)


def ficha(m):
    c = solo_notas(m)
    barra = c.p.n / SR / c.total
    minuto = lambda s: f"{int(s + 1e-3) // 60}:{int(s + 1e-3) % 60:02d}"
    lineas = [f"{m.titulo} · {m.nombre}", f"  {c.bpm} BPM, {c.total} compases, {minuto(round(c.p.n / SR))}, {c.p.n} muestras por capa, {len(m.mesa)} canales, "
              f"{len(c.tocado)} notas", f"  {m.idea}"]
    for s in m.forma:
        i = c.inicio[s.nombre]
        lineas.append(f"    {minuto(i * barra):>5}  {s.nombre:16s} {s.compases:2d} compases  {'nueva' if s.de < 0 else 'de la canción de partida':24s} "
                      + " ".join(a.simbolo if a.simbolo == b.simbolo else f"{a.simbolo},{b.simbolo}" for a, b in c.medios[i:i + s.compases]))
    return "\n".join(lineas)


def _trabajo(clave, raiz):
    nombre, notas = hacer(clave, raiz)
    print(f"{nombre}: listo en {(Path(raiz) if raiz else PROTOTIPOS).name}/{nombre}", *notas, sep="\n   ", flush=True)


def repartir(trabajo, claves, procesos, *extra):
    """Hace cada mundo en un proceso propio, que al acabar devuelve toda su memoria, y `procesos` a la vez. Si uno muere, casi siempre
    por falta de memoria, para y lo dice en vez de quedarse esperando."""
    ctx, faltan, vivos = get_context("spawn"), list(claves), {}
    while faltan or vivos:
        while faltan and len(vivos) < max(1, procesos):
            clave = faltan.pop(0)
            p = ctx.Process(target=trabajo, args=(clave, *extra))
            p.start()
            vivos[p.sentinel] = clave, p
        for s in wait(list(vivos)):
            clave, p = vivos.pop(s)
            p.join()
            if p.exitcode:
                for _, otro in vivos.values():
                    otro.terminate()
                raise SystemExit(f"{clave} no terminó (código {p.exitcode}). Cada mundo pide unos 3 GB de memoria: prueba con --procesos 1")


def main():
    ap = argparse.ArgumentParser(description="Los mundos de Healing Knight, versión 2 (no instala nada)")
    ap.add_argument("--mundo", choices=list(MUNDOS), action="append", help="uno o varios")
    ap.add_argument("--todos", action="store_true")
    ap.add_argument("--lista", action="store_true", help="solo enseña las formas")
    ap.add_argument("--revisar", action="store_true", help="busca notas fuera de registro o del acorde, sin guardar")
    ap.add_argument("--salida", help="otra carpeta para los prototipos (nunca la del juego)")
    ap.add_argument("--procesos", type=int, default=1, help="cuántos a la vez (3 GB de memoria cada uno)")
    args = ap.parse_args()
    claves = list(MUNDOS) if args.todos or not args.mundo else args.mundo
    if args.lista:
        print("\n\n".join(ficha(MUNDOS[k]) for k in claves))
        return
    if args.revisar:
        for k in claves:
            c = solo_notas(MUNDOS[k])
            print(f"{MUNDOS[k].nombre}: {len(c.tocado)} notas en su registro;", "; ".join(avisos(MUNDOS[k], c)) or "todo encaja con los acordes")
        return
    if not (args.todos or args.mundo):
        ap.error("di qué mundo (--mundo estomago) o --todos")
    repartir(_trabajo, claves, args.procesos, args.salida)


if __name__ == "__main__":
    main()
