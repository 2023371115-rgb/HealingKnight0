"""
BANDA SONORA de Healing Knight: las canciones de los mundos restantes, cada una en su ficha.

    Digestivo_Boca             -> boca.py                La fortaleza de los colmillos        72 compases, 2:19
    Digestivo_IntestinoDelgado -> delgado.py             El bosque encantado                  80 compases, 2:32
    Digestivo_IntestinoGrueso  -> grueso.py              Las cavernas de la serpiente         80 compases, 2:28
    Digestivo_Jefe             -> jefe_digestivo.py      El hambre                            72 compases, 2:09
    Respiratorio_Nariz         -> nariz.py               El paso de la ventisca               80 compases, 2:21
    Respiratorio_Pulmones      -> pulmones.py            El archipiélago de las nubes         80 compases, 2:19
    Respiratorio_Amigdalas     -> amigdalas.py           La orden de los caballeros           80 compases, 2:21
    Respiratorio_Jefe          -> jefe_respiratorio.py   Sin aliento                          72 compases, 1:59
    Nervioso_Cerebro           -> cerebro.py             La torre del archimago               96 compases, 2:12
    Nervioso_Hipocampo         -> hipocampo.py           La biblioteca de los recuerdos       96 compases, 2:12
    Nervioso_Ojo               -> ojo.py                 El palacio del tirano                88 compases, 2:12
    Nervioso_Jefe              -> jefe_nervioso.py       Rabia                                88 compases, 2:00
    Circulatorio_Bazo          -> bazo.py                El cementerio sagrado                72 compases, 2:34
    Circulatorio_Corazon       -> corazon.py             La gran forja                        80 compases, 2:21
    Circulatorio_ArteriasVenas -> arterias.py            La persecución del dragón            72 compases, 2:19
    Circulatorio_Jefe          -> jefe_circulatorio.py   La marea roja                        72 compases, 2:03
    Circulatorio_GranTrombo    -> gran_trombo.py         El tapón                             72 compases, 2:13
    Final_Paciente000          -> paciente.py            El castillo del rey demonio          88 compases, 2:12
    Final_Fase1                -> fase1.py               Proliferación                        72 compases, 2:11
    Final_Fase2                -> fase2.py               Mutación                             72 compases, 2:02
    Final_Fase3                -> fase3.py               Angiogénesis                         80 compases, 2:12
    Final_Fase4                -> fase4.py               Colapso celular                      96 compases, 2:12

Y los jefes de cada nivel (qué canción es de quién, en jefes.py; Rabia y Plasmodium usan la de su sistema, que se escribió para ellos):
    Digestivo_Sarro               -> sarro.py           Sarro fuerte                         56 compases, 2:09
    Digestivo_Bezoar              -> bezoar.py          ¡Ven a mi barriga!                   64 compases, 2:05
    Digestivo_Tenia               -> tenia.py           La dueña de todo esto                72 compases, 2:10
    Digestivo_Lombriz_Huye        -> lombriz_huye.py    Nunca podrás alcanzarme              72 compases, 2:00
    Digestivo_Lombriz             -> lombriz.py         ¡Apártate!                           80 compases, 2:03
    Respiratorio_RinovirusCornete -> rinovirus.py       Su Alteza Estornudísima              80 compases, 2:00
    Respiratorio_TosFerina        -> reina.py           Nadie respira sin mi permiso         64 compases, 2:01
    Respiratorio_Colmena          -> colmena.py         Nosotros somos multitud              80 compases, 2:06
    Respiratorio_Absceso          -> absceso.py         ¿Quién está ahí?                     72 compases, 2:00
    Nervioso_Poliovirus           -> poliovirus.py      El usurpador                         88 compases, 2:01
    Nervioso_Toxoplasma           -> toxoplasma.py      ¿Jugamos a las escondidas?           80 compases, 2:09
    Circulatorio_EpsteinBarr      -> epstein.py         Una propuesta para ti                56 compases, 2:00
    Circulatorio_TCruzi           -> cruzi.py           ¡Que el corazón baile a mi ritmo!    72 compases, 2:05
    Circulatorio_Ateroma          -> ateroma.py         Cinco minutitos más                  48 compases, 2:10
    Circulatorio_ProteusColonia   -> proteus.py         ¡No son cristales! ¡Son arte!        64 compases, 2:01
    Circulatorio_Calculo          -> calculo.py         Nada lo mueve                        48 compases, 2:00

Son canciones nuevas de principio a fin: no parten de ninguna anterior. De la canción que hoy tiene cada nivel solo conservan el BPM y
la tónica. Sus remates los hace remates.py.

    python banda_sonora.py --lista               la forma de cada canción, con sus tiempos, sin sintetizar
    python banda_sonora.py --revisar             notas contra acordes y registros, sin guardar
    python banda_sonora.py --mundo boca          una (los nombres son los de las fichas); se puede repetir
    python banda_sonora.py --todos               todas (unos 3 minutos cada una)

Salen dos carpetas, y ninguna es la del juego (este script no sabe instalar):
    canciones/<nivel>/   las seis capas y el manifest, con los nombres que lee AdaptiveMusic.cs
    escuchas/<nivel>/    la canción completa, la mezcla al explorar, una partida simulada y la ficha con toda la configuración
Cada canción pide entre 2 y 3 GB de memoria (con HK_DISCO=1, los lienzos van al disco). --procesos 2 hace dos a la vez
"""
import argparse
import hashlib
import json
import re
from collections.abc import Mapping
from importlib import import_module
from multiprocessing import get_context
from multiprocessing.connection import wait
from pathlib import Path

import numpy as np

import compositor_v7 as cv
import forma_mundos as fm
import mesa_mundos as mesa
from forma_mundos import Cancion, Textura, Transicion, componer
from generar_musica_adaptativa import CAPAS, SALIDA, SR, Pista, guardar, rms_db
from identidades import IDENTIDADES
from motivos import MOTIVOS

AQUI = Path(__file__).resolve().parent
FICHAS = {   # clave -> (archivo, nombre de la ficha)
    "boca": ("boca", "BOCA"), "delgado": ("delgado", "DELGADO"), "grueso": ("grueso", "GRUESO"), "jefe_digestivo": ("jefe_digestivo", "JEFE"),
    "nariz": ("nariz", "NARIZ"), "pulmones": ("pulmones", "PULMONES"), "amigdalas": ("amigdalas", "AMIGDALAS"), "jefe_respiratorio": ("jefe_respiratorio", "JEFE"),
    "cerebro": ("cerebro", "CEREBRO"), "hipocampo": ("hipocampo", "HIPOCAMPO"), "ojo": ("ojo", "OJO"), "jefe_nervioso": ("jefe_nervioso", "JEFE"),
    "bazo": ("bazo", "BAZO"), "corazon": ("corazon", "CORAZON"), "arterias": ("arterias", "ARTERIAS"), "jefe_circulatorio": ("jefe_circulatorio", "JEFE"), "gran_trombo": ("gran_trombo", "TROMBO"),
    "bezoar": ("bezoar", "FICHA"), "tenia": ("tenia", "FICHA"), "lombriz": ("lombriz", "FICHA"), "lombriz_huye": ("lombriz_huye", "FICHA"), "sarro": ("sarro", "FICHA"),
    "rinovirus": ("rinovirus", "FICHA"), "reina": ("reina", "FICHA"), "colmena": ("colmena", "FICHA"), "absceso": ("absceso", "FICHA"),
    "poliovirus": ("poliovirus", "FICHA"), "toxoplasma": ("toxoplasma", "FICHA"),
    "epstein": ("epstein", "FICHA"), "cruzi": ("cruzi", "FICHA"), "ateroma": ("ateroma", "FICHA"), "proteus": ("proteus", "FICHA"), "calculo": ("calculo", "FICHA"),
    "paciente": ("paciente", "PACIENTE"), "fase1": ("fase1", "FASE1"), "fase2": ("fase2", "FASE2"), "fase3": ("fase3", "FASE3"), "fase4": ("fase4", "FASE4"),
}


class Fichas(Mapping):
    """Las fichas de todas las canciones; cada una se lee la primera vez que se pide. 'solo' deja a la vista unas cuantas (para probarlas)."""
    solo = None

    def __getitem__(self, clave):
        archivo, nombre = FICHAS[clave]
        return getattr(import_module(archivo), nombre)

    def __iter__(self):
        return (k for k in FICHAS if (self.solo is None or k in self.solo) and (AQUI / f"{FICHAS[k][0]}.py").exists())

    def __len__(self):
        return sum(1 for _ in self)


MUNDOS = Fichas()
NOMBRE_CAPA = {"Armonia": "Armonía", "Melodia": "Melodía", "Percusion": "Percusión"}


# ================================================================ guardar (nunca en el juego)

def carpeta_de(m, que, raiz=None):
    """Dónde se guarda. Se niega a escribir en la música del juego o en cualquier carpeta Assets."""
    destino = (Path(raiz) if raiz else AQUI).resolve() / que / m.nombre
    if SALIDA.resolve() in (destino, *destino.parents) or "assets" in [p.lower() for p in destino.parts]:
        raise SystemExit(f"{destino} es una carpeta del juego: este script no instala canciones")
    return destino


def huella(x):
    return hashlib.sha256(np.ascontiguousarray(x, dtype="<f4").tobytes()).hexdigest()


def manifest(m, c):
    """Las mismas 8 claves que ya lee el juego. sections lleva un nombre por compás, de los cinco de siempre."""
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


def minuto(s):
    return f"{int(s + 1e-3) // 60}:{int(s + 1e-3) % 60:02d}"


def ficha(m, c, claro=None):
    """La configuración de instrumentos y efectos, sacada de la propia ficha: no hay nada escrito a mano que pueda quedarse viejo."""
    barra = c.p.n / SR / c.total
    toca = {}
    for nombre, canal, _, midi, _ in c.tocado:
        toca.setdefault(canal, {}).setdefault(nombre, [midi, midi])
        toca[canal][nombre] = [min(toca[canal][nombre][0], midi), max(toca[canal][nombre][1], midi)]
    golpes = {p.canal: p.nombre for p in m.partes() if isinstance(p, fm.Golpes)}
    canales = []
    for canal, q in m.mesa.items():
        canales.append({
            "capa": q.capa, "canal": canal, "instrumentos": {k: [nota(a), nota(b)] for k, (a, b) in toca.get(canal, {}).items()} or {golpes.get(canal, canal): []},
            "nivel_db": q.nivel, "hueco_hz": list(q.hueco), "ecualizador": [list(e) for e in q.eq], "pan": q.pan, "ancho": q.ancho,
            "reverb_db": q.sala, "eco_db": q.eco, "bombeo": q.bombeo, "cede_al_tema_db": q.cede, "tema": q.tema,
            **({"claridad_al_pelear": claro[canal]} if claro and canal in claro else {})})
    e = m.espacio
    return {
        "nivel": m.nombre, "titulo": m.titulo, "idea": m.idea, "bpm": c.bpm, "swing": m.swing, "compas": "12/8" if m.pulsos == 12 else "4/4",
        "compases": c.total, "segundos": round(c.p.n / SR, 2),
        "forma": [{"seccion": s.nombre, "clase": s.clase, "compases": s.compases, "empieza_s": round(c.inicio[s.nombre] * barra, 2),
                   "acordes": " ".join(a.simbolo if a.simbolo == b.simbolo else f"{a.simbolo},{b.simbolo}"
                                       for a, b in c.medios[c.inicio[s.nombre]:c.inicio[s.nombre] + s.compases])} for s in m.forma],
        "canales": canales,
        "espacio": {"reverb_por_capa": {k: {"segundos": a, "corte_hz": b} for k, (a, b) in e.salas.items()},
                    "resonancias_hz": [r[0] for r in e.resonancias], "eco_dieciseisavos": round(float(e.eco), 3), "bombeo_s": e.bombeo}}


def ficha_md(d):
    """La ficha de una canción para leerla: su identidad y su motivo, la forma, los canales de la mesa con sus efectos y el lugar donde suena."""
    i = IDENTIDADES[d["nivel"]]
    piloto = next((x.mundo for x in IDENTIDADES.values() if x.sistema == i.sistema and x.estado == "piloto aprobado"), None)
    mo = next(x for x in MOTIVOS if x.mundo == ("Final_Paciente000" if d["nivel"].startswith("Final") else d["nivel"]))
    letras = dict(zip("CDEFGAB", "Do Re Mi Fa Sol La Si".split()))
    idea = " ".join(letras[a] + b + o for a, b, o in re.findall(r"\b([A-G])([#b]?)(\d)/", " ".join(mo.compases))[:mo.celula])
    alto = lambda x: x[0].upper() + x[1:]
    db = lambda x: "no" if x is None else f"{x:+g} dB"
    lado = lambda p: "centro" if abs(p) < 0.03 else f"{abs(p) * 100:.0f} % {'izquierda' if p < 0 else 'derecha'}"
    s = [f"# {d['titulo']} ({d['nivel']})", "", f"{alto(d['idea'])}.", "", "| | |", "|---|---|",
         f"| Duración | {d['compases']} compases, {minuto(round(d['segundos']))} |",
         f"| Tempo | {d['bpm']} BPM, {i.compas} |",
         f"| Tonalidad | {i.tonica} {i.modo} |",
         f"| Ritmo | {alto(i.ritmo)} |",
         f"| Protagonistas | {', '.join(i.protagonistas)} |",
         f"| Motivo | «{mo.nombre}»: {idea}. {mo.gesto} |",
         f"| {f'Frente a su piloto ({piloto})' if piloto else 'Lo que la distingue'} | {alto(i.distinto)} |", "",
         "## La forma", "", "| Empieza | Sección | Compases | Tipo | Acordes |", "|---|---|---|---|---|"]
    s += [f"| {minuto(x['empieza_s'])} | {x['seccion']} | {x['compases']} | {x['clase']} | {x['acordes']} |" for x in d["forma"]]
    s += ["", "## Los canales", "", "El nivel es en decibelios respecto al tema, medido como se oye. «Cede» es cuánto se aparta el canal en las frecuencias del tema mientras el tema suena. "
          "La claridad (0 a 100) es qué parte del canal se distingue al pelear, con todo sonando.", ""]
    for capa in CAPAS:
        s += [f"### {NOMBRE_CAPA.get(capa, capa)}", "", "| Canal | Instrumentos | Nivel | Suena entre | Ecualizador | Lugar | Ancho | Reverb | Eco | Cede | Baja con el bombo | Claridad |", "|" + "---|" * 12]
        for q in (q for q in d["canales"] if q["capa"] == capa):
            quien = ", ".join(f"{n} ({r[0]} a {r[1]})" if r else n for n, r in q["instrumentos"].items())
            s.append(f"| {q['canal']}{' (tema)' if q['tema'] else ''} | {quien} | {db(q['nivel_db'])} | {q['hueco_hz'][0]} a {q['hueco_hz'][1]} Hz | {', '.join(f'{e[1]:+g} dB en {e[0]} Hz' for e in q['ecualizador']) or 'plano'} "
                     f"| {lado(q['pan'])} | {q['ancho']:g} | {db(q['reverb_db'])} | {db(q['eco_db'])} | {q['cede_al_tema_db']:g} dB | {q['bombeo'] * 100:.0f} % | {q.get('claridad_al_pelear', '')} |")
        s.append("")
    e = d["espacio"]
    s += ["## El lugar", "", "| Capa | La reverb dura | Corta los agudos en |", "|---|---|---|"]
    s += [f"| {NOMBRE_CAPA.get(k, k)} | {v['segundos']} s | {v['corte_hz']} Hz |" for k, v in e["reverb_por_capa"].items()]
    s += ["", f"Resonancias propias del sitio: {', '.join(f'{x:g} Hz' for x in e['resonancias_hz'])}. El eco vuelve cada {e['eco_dieciseisavos']:g} dieciseisavos.", "",
          "## Las capas", "", "| Capa | Volumen medio (RMS) | Pico |", "|---|---|---|"]
    s += [f"| {NOMBRE_CAPA.get(k, k)} | {d['rms_db'][k]} dB | {d['pico'][k]} |" for k in CAPAS]
    return "\n".join(s) + "\n"


def nota(midi):
    return "Do Do# Re Mib Mi Fa Fa# Sol Sol# La Sib Si".split()[midi % 12] + str(midi // 12 - 1)


def hacer(clave, raiz=None):
    m = MUNDOS[clave]
    destino, escucha = carpeta_de(m, "canciones", raiz), carpeta_de(m, "escuchas", raiz)
    c = componer(m)
    capas, bandas = mesa.mezclar(c, m, medir=True)
    destino.mkdir(parents=True, exist_ok=True)
    escucha.mkdir(parents=True, exist_ok=True)
    for capa, x in capas.items():
        guardar(destino / capa, x, True)
    (destino / "manifest.json").write_text(json.dumps(manifest(m, c), indent=2, ensure_ascii=False), encoding="utf-8")
    guardar(escucha / "Cancion_completa", cv.a_intensidad(capas, 7, 1.0), True)
    guardar(escucha / "Mezcla_explorar", cv.a_intensidad(capas, 7, 0.0), True)
    guardar(escucha / "Mezcla_partida", cv.partida(capas, c.bpm, 7), True)
    d = ficha(m, c, claridades(m, bandas, capas))
    d["rms_db"] = {capa: round(rms_db(x), 2) for capa, x in capas.items()}
    d["pico"] = {capa: round(float(np.max(np.abs(x))), 3) for capa, x in capas.items()}
    d["huella_del_audio"] = {capa: huella(x) for capa, x in capas.items()}
    (escucha / "ficha.json").write_text(json.dumps(d, indent=1, ensure_ascii=False), encoding="utf-8")
    (escucha / "FICHA.md").write_text(ficha_md(d), encoding="utf-8")
    return m.nombre, avisos(m, c)


# ================================================================ mirar sin sintetizar

def solo_notas(m):
    """La canción con todas sus notas, sin hacer ningún sonido (tarda un segundo)."""
    antes = Pista.poner, fm.render_linea
    Pista.poner = lambda *a, **k: None
    fm.render_linea = lambda p, *a, **k: np.zeros(p.n, np.float32)
    try:
        c = Cancion(m)
        for parte in m.partes():
            if isinstance(parte, fm.Frase):
                fm._anotar(c, parte.nombre, parte.canal, fm._lista(parte.notas, c), parte.tema)
            elif not isinstance(parte, (Textura, Transicion)):
                parte.tocar(c)
        return c
    finally:
        Pista.poner, fm.render_linea = antes


def avisos(m, c, crudo=False):
    """Notas que caen en tiempo fuerte y suenan a error. No lo son: las del acorde, sus tensiones, la cuarta aumentada de un acorde
    mayor si es de la escala (color lidio), la novena menor del acorde de dominante, y las apoyaturas (chocan y resuelven por grado)."""
    sale, voces = set(), {}
    for nombre, canal, ini, midi, _ in c.tocado:
        voces.setdefault((nombre, canal), []).append((ini, midi))

    def encaja(ini, midi):
        ac = c.acorde(ini)
        rel, mayor = (midi - ac.raiz) % 12, ac.tercera == 4
        return (midi % 12 in ac.tonos or rel in (2, 9, 10) or (rel == 5 and not mayor) or (rel == 11 and mayor)
                or (rel == 6 and mayor and midi % 12 in m.escala) or (rel == 1 and mayor and (ac.raiz - m.tonica) % 12 == 7))

    for (nombre, _), ns in voces.items():
        ns.sort()
        for i, (ini, midi) in enumerate(ns):
            if abs(ini / 4 - round(ini / 4)) > 1e-6 or encaja(ini, midi):
                continue
            despues = next(((s, x) for s, x in ns[i + 1:] if s > ini), None)
            if despues and 1 <= abs(despues[1] - midi) <= 2 and despues[0] - ini <= 6 and encaja(*despues):
                continue
            cc = int(ini // 16)
            ac = c.acorde(ini)
            sale.add((f"{c.seccion(cc)}, compás {c.pos(cc) + 1}, paso {ini % 16:g}: {nombre} toca {nota(midi)} sobre {ac.simbolo}", (midi - ac.raiz) % 12, ac.tercera == 4))
    return sorted(sale) if crudo else [x[0] for x in sorted(sale)]


def lista(m):
    c = solo_notas(m)
    barra = c.p.n / SR / c.total
    lineas = [f"{m.titulo} · {m.nombre}", f"  {c.bpm} BPM, {c.total} compases, {minuto(round(c.p.n / SR))}, {c.p.n} muestras por capa, {len(m.mesa)} canales, "
              f"{len(c.tocado)} notas", f"  {m.idea}"]
    for s in m.forma:
        i = c.inicio[s.nombre]
        lineas.append(f"    {minuto(i * barra):>5}  {s.nombre:26s} {s.compases:2d} compases  {s.clase:11s} "
                      + " ".join(a.simbolo if a.simbolo == b.simbolo else f"{a.simbolo},{b.simbolo}" for a, b in c.medios[i:i + s.compases]))
    return "\n".join(lineas)


def _trabajo(clave, raiz):
    nombre, notas = hacer(clave, raiz)
    print(f"{nombre}: listo en canciones/ y escuchas/", *notas, sep="\n   ", flush=True)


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
                raise SystemExit(f"{clave} no terminó (código {p.exitcode}). Cada canción pide entre 3 y 4 GB de memoria: prueba con --procesos 1")


def main():
    ap = argparse.ArgumentParser(description="Las canciones de los mundos de Healing Knight (no instala nada)")
    ap.add_argument("--mundo", choices=list(MUNDOS), action="append", help="uno o varios")
    ap.add_argument("--todos", action="store_true")
    ap.add_argument("--lista", action="store_true", help="solo enseña las formas")
    ap.add_argument("--revisar", action="store_true", help="busca notas fuera de registro o del acorde, sin guardar")
    ap.add_argument("--salida", help="otra carpeta (nunca la del juego)")
    ap.add_argument("--procesos", type=int, default=1, help="cuántos a la vez (entre 3 y 4 GB de memoria cada uno)")
    args = ap.parse_args()
    claves = list(MUNDOS) if args.todos or not args.mundo else args.mundo
    if args.lista:
        print("\n\n".join(lista(MUNDOS[k]) for k in claves))
        return
    if args.revisar:
        for k in claves:
            c = solo_notas(MUNDOS[k])
            print(f"{MUNDOS[k].nombre}: {len(c.tocado)} notas en su registro;", "; ".join(avisos(MUNDOS[k], c)) or "todo encaja con los acordes")
        return
    if not (args.todos or args.mundo):
        ap.error("di qué mundo (--mundo boca) o --todos")
    repartir(_trabajo, claves, args.procesos, args.salida)


if __name__ == "__main__":
    main()
