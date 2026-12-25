"""
MOTIVOS de la banda sonora de Healing Knight: uno por mundo, escrito antes que la canción, y la comprobación de que ninguno se
repite.

Cada motivo es una pregunta y una respuesta de cuatro compases. La primera idea (CELULA: sus primeras notas) es la que tiene que
reconocerse; lo demás dice cómo sigue. Los de los cuatro pilotos aprobados no se tocan: están aquí solo para compararlos.

    python motivos.py            la tabla de parecidos: falla si dos mundos comparten una frase
    python motivos.py --oir X    los 13 motivos con el mismo instrumento, uno por archivo, en la carpeta X

La regla que se comprueba (sin importar la tonalidad: se comparan saltos, no notas; un trozo de escala no cuenta):
  - la CELULA de un mundo no aparece en ningún otro, ni en los cuatro pilotos, ni en las 26 canciones de la versión 7: ni igual,
    ni al revés, ni en espejo;
  - dos mundos nuevos no comparten 5 notas seguidas con los mismos saltos, ni 4 si además llevan el mismo ritmo;
  - con el tema completo de un piloto (de 200 a 400 notas), ni 6 notas seguidas ni 4 con el mismo ritmo; con las canciones
    viejas, ni 7 ni 5;
  - los 16 jefes de nivel (sus motivos están en jefes.py) llegaron cuando ya había 18: su idea tampoco aparece en nadie, y con otro
    motivo o piloto no comparten 8 notas seguidas ni 6 con el mismo ritmo, sin contar escalas ni arpegios. Con las canciones viejas no
    se comparan, porque ya no están en el juego.
"""
import argparse
import json
import re
from dataclasses import dataclass
from pathlib import Path

import jefes


@dataclass(frozen=True)
class Motivo:
    mundo: str                    # la clave del nivel en el juego
    nombre: str
    gesto: str                    # qué dibuja la melodía
    compases: tuple               # nota/largo en dieciseisavos (o en doceavos de compás, si pulsos = 12)
    acordes: str
    celula: int                   # cuántas de las primeras notas son la idea que se reconoce
    pulsos: int = 16


MOTIVOS = (
    Motivo("Digestivo_Boca", "La mordida",
           "Una mandíbula: cae el colmillo de arriba, sube el de abajo, cada vez más cerca (quinta, tercera) hasta que se cierran en una sola nota.",
           ("E5/1! A4/1 r/2 D5/1! B4/1 r/2 C5/4! r/4", "r/2 A4/1 B4/1 D5/1 C5/1 E5/2! F#5/1 A5/3! r/4",
            "G5/1! C5/1 r/2 F#5/1! D5/1 r/2 E5/4! r/4", "r/2 C5/1 A5/1! G5/2 E5/1 F#5/1 D5/2! B4/2 A4/4"), "Am D C G,Am", 5),
    Motivo("Digestivo_IntestinoDelgado", "La corriente",
           "Una barcarola: tres empujones de remo que suben y resbalan un paso atrás, hasta el Do sostenido, la nota encantada.",
           ("E5/2! F#5/1 G5/2 F#5/1 B5/2 A5/1 C#6/3", "B5/2 A5/1 F#5/2 E5/1 D5/3 r/1 F#5/1 A5/1",
            "G5/2! A5/1 B5/2 A5/1 D6/2 B5/1 E6/3", "C#6/2 B5/1 A5/2 F#5/1 G5/2 F#5/1 E5/3"), "Em,A D G,Em A,Em", 7, 12),
    Motivo("Digestivo_IntestinoGrueso", "El reptar",
           "Zigzag que baja: insiste en la nota prohibida (el tritono), se aparta, vuelve, y cae al fondo.",
           ("Gb4/5! F4/1 Gb4/4 Eb4/3 F4/3", "C4/10! r/6", "Gb4/5! F4/1 Gb4/4 Db5/3 Bb4/3", "Gb4/3 F4/2 Db4/3! C4/8"), "Cdim Cm Gb Db,Cm", 6),
    Motivo("Respiratorio_Nariz", "El estornudo",
           "Dos resoplidos, un «aah… aaah…» que resbala por semitonos, silencio, y el estornudo: un salto y una caída de más de una octava.",
           ("A4/1! r/1 A4/1! r/3 B4/2^ C#5/2 r/2 G#4/1 A4/1 r/2", "A#4/2^ B4/2^ C5/2^ C#5/2 r/4 F#5/1!^ D4/3",
            "D5/1 C#5/1 D5/1 G#5/1! r/1 A5/1 E5/2 F#5/1 C#5/1 D5/1 G#4/1 A4/2 r/2", "E5/1 D#5/1 E5/1 B4/1 r/2 G#4/2! r/2 D4/2! r/4"),
           "D D D E", 6),
    Motivo("Respiratorio_Pulmones", "Las alas",
           "Dos cuartas seguidas que abren el cielo de golpe, un respiro, y otra vez más arriba.",
           ("E4/2! A4/2 D5/8! C#5/2 E5/2", "B4/10 r/2 G4/2 B4/2", "E5/2! A5/2 D6/6! E6/2 C#6/2 A5/2", "B5/12 r/4"), "A G A E", 5),
    Motivo("Respiratorio_Amigdalas", "El juramento",
           "Una llamada a filas: la misma nota cuatro veces, con su tresillo de corneta, y la fila que se pone de pie de un salto.",
           ("A4/4! A4/1.3333333 A4/1.3333333 A4/1.3333333 D5/4! E5/4!", "G5/6! A5/2 E5/4 A4/4", "D5/4! D5/1.3333333 D5/1.3333333 D5/1.3333333 G5/4! A5/4!", "B5/6! A5/2 E5/8"),
           "Am C,Am G Em,Am", 6),
    Motivo("Nervioso_Cerebro", "El acertijo",
           "Una regla: vuelve siempre al Mi y cada vez salta tres semitonos más lejos. Son cuatro saltos, los cuatro lóbulos; la respuesta los recorre al revés.",
           ("E5/2! F5/2 E5/2 G#5/2 E5/2 B5/2 E5/2 D6/2", "C6/6! B5/2 r/2 G#5/2 A5/4", "E5/2! D6/2 E5/2 B5/2 E5/2 G#5/2 E5/2 F5/2", "A5/2 F5/2 E5/8! r/4"),
           "E Am E F,E", 8),
    Motivo("Nervioso_Hipocampo", "El recuerdo",
           "Un pliegue: salta, vuelve y cae al otro lado. La segunda vez una nota es otra: el recuerdo cambió.",
           ("F5/3 C6/3 Ab5/4 Db5/6", "Eb5/10 r/6", "F5/3 C6/3 A5/4! Db5/6", "Eb5/6 C5/4 Bb4/6"), "Bbm Ebm F Ab,Bbm", 5),
    Motivo("Nervioso_Ojo", "La mirada",
           "Una nota que no se aparta; parpadea un instante, y sigue mirando. Luego, un tritono hacia abajo: los pasos de quien se esconde.",
           ("D5/7! C#5/1 D5/6 r/2", "r/2 G#4/1 A4/1 F#4/4! C#5/6 r/2", "D5/7! C#5/1 F#5/6 r/2", "r/2 F5/1 G#5/1 C#5/2! A4/1 B4/1 r/8"), "F#m F#m D C#", 6),
    Motivo("Circulatorio_Bazo", "La procesión",
           "Un canto de cinco notas (pentatónico), como un rezo: se inclina, vuelve, y una sola vez levanta la vista.",
           ("G4/6! F4/2 G4/4 D4/4", "F4/4 C5/4! Bb4/4 G4/4", "F4/6! G4/2 Bb4/4 F4/4", "D4/4 F4/4 G4/8"), "Gm F Bb D,Gm", 6),
    Motivo("Circulatorio_Corazon", "El martillo",
           "Golpe, golpe, dos abajo y uno que salta como el hierro al rojo; a la tercera falta medio tiempo y todo se corre: la arritmia.",
           ("E5/2! r/2 E5/2! r/2 B4/2! B4/2 G5/4!", "D5/2! r/2 D5/2! r/2 A4/2! A4/2 F#5/4!", "E5/2! r/2 E5/2! r/1 B4/2! B4/2 G5/2! E5/3", "F#5/2! r/1 F#5/2! D#5/3 B4/8"),
           "Em D Em B", 5),
    Motivo("Circulatorio_ArteriasVenas", "El vuelo",
           "Un aletazo de una octava y un planeo que va perdiendo altura a saltos.",
           ("A4/3! A5/5! G5/3 D5/1 E5/2 C5/2", "D5/6! F5/2 E5/4 B4/4", "A4/3! C6/5! B5/2 G5/2 A5/2 E5/2", "F5/4 G5/4 A5/8!"), "Am Dm,E Am F,Am", 6),
    Motivo("Digestivo_Jefe", "El hambre",
           "Mastica dos veces lo mismo, da un tirón hacia abajo y se lo traga: una octava de golpe.",
           ("F#5/2! Eb5/1 r/1 F#5/2! Eb5/1 r/1 G5/3! D5/1 D4/4", "r/2 A4/1! Bb4/1 A4/2 F#4/2 D4/2! A4/2 Eb5/2 F#5/2", "Bb5/2! G5/1 r/1 Bb5/2! G5/1 r/1 Eb6/3! Bb5/1 G5/4", "F#5/3! G5/1 F#5/2 Eb5/2 D5/4! r/4"), "D D Eb D", 7),
    Motivo("Respiratorio_Jefe", "El ahogo",
           "Una bocanada corta, un hueco, y otra que sube más: cada vez entra menos aire.",
           ("F5/3! Gb5/1 F5/2 r/2 C6/4! Bb5/2 A5/2", "Gb5/2! F5/2 r/2 A4/2 C5/4! F5/4", "Gb5/3! A5/1 Gb5/2 r/2 Db6/4! C6/2 Bb5/2", "A5/6! Gb5/2 F5/4 r/4"), "F F Gb F", 6),
    Motivo("Nervioso_Jefe", "El cortocircuito",
           "La misma nota tres veces, demasiado rápido, y un salto al tritono: un nervio que dispara sin que nadie se lo pida.",
           ("E5/1! E5/1 E5/1 Bb5/1 A5/2! E5/2 r/2 G5/1 F#5/1 E5/2! B4/2", "D5/1! D5/1 D5/1 F5/1 Bb5/2! F5/2 r/2 F5/1 D5/1 Bb4/4!", "E5/1! E5/1 E5/1 B5/1 G5/2! E5/2 r/2 C6/1 B5/1 G5/2! E5/2", "D#5/1! D#5/1 D#5/1 F#5/1 B5/2! A5/2 F#5/4! r/4"), "Em Bb Em B", 6),
    Motivo("Circulatorio_Jefe", "La marea roja",
           "Una danza de guerra en tres, tres y dos, con un giro de muñeca al final de cada paso: la sangre que se vuelve contra uno.",
           ("G#5/3! B5/3 E5/2! F5/1 G#5/1 A5/2 B5/4", "C6/3! A5/3 F5/2! E5/1 F5/1 A5/2 C6/4", "B5/3! G#5/3 D6/2! B5/1 G#5/1 E5/2 G#5/4", "F5/3! A5/3 D6/2! B5/4 G#5/4!"), "E F E Dm,E", 7),
    Motivo("Circulatorio_GranTrombo", "El tapón",
           "Se va pegando: primero una nota, luego dos, luego tres, y al final no pasa nada más.",
           ("D5/3! r/3 D5/1! F5/3 r/2 D5/1! F5/1 Ab5/2", "C6/4! Ab5/3 C6/1 Eb6/5! C6/3", "D6/2! A5/2 F5/2 D5/2 A5/4! F5/4", "Bb5/1! D6/3 Bb5/2 F5/2 E5/4! C#5/4"), "Dm Ab Dm Bb,A", 6),
    Motivo("Final_Paciente000", "La célula",
           "Un suspiro que se divide: uno, luego dos, luego cuatro. Crece como crece el tumor, y está hecho de lamentos.",
           ("D5/12! C#5/4", "F5/6! E5/2 D5/6! C#5/2", "Bb5/3! A5/1 F5/3! E5/1 D5/3! C#5/1 F5/3! E5/1", "D5/8! A4/4 r/4"), "Dm Bb,A Gm,A Dm", 6),
)

MOTIVOS += tuple(Motivo(**x) for x in jefes.MOTIVOS)      # los jefes de cada nivel

LA_MISMA = {"Digestivo_Lombriz", "Digestivo_Lombriz_Huye"}      # la lombriz que huye y la que pelea: comparten la figura a propósito
PILOTOS = ("Digestivo_Estomago", "Respiratorio_Traquea", "Nervioso_Medula", "Circulatorio_Rinon")
SEMI = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}


def notas(compases, pulsos=16):
    """[(inicio, largo, midi, acento)] en dieciseisavos."""
    sale = []
    for cc, txt in enumerate(compases):
        paso = 0.0
        for tok in txt.split():
            m = re.fullmatch(r"(?:r|([A-G])([#b]?)(-?\d))(?:/(\d+(?:\.\d+)?))([!^.]*)", tok)
            if not m:
                raise ValueError(f"no entiendo {tok!r}")
            largo = float(m[4]) * 16 / pulsos
            if m[1]:
                midi = 12 * (int(m[3]) + 1) + SEMI[m[1]] + {"#": 1, "b": -1, "": 0}[m[2]]
                sale.append((cc * 16 + paso, largo, midi, "!" in m[5]))
            paso += largo
        if abs(paso - 16) > 1e-6:
            raise ValueError(f"el compás {txt!r} suma {paso * pulsos / 16:g} y no {pulsos}")
    return sale


def saltos(ns):
    return [b[2] - a[2] for a, b in zip(ns, ns[1:])]


def distancias(ns):
    return [round(b[0] - a[0], 2) for a, b in zip(ns, ns[1:])]


def comun(a, b):
    """La racha más larga de elementos iguales y seguidos: (cuántos, dónde en a, dónde en b)."""
    mejor, fila = (0, 0, 0), {}
    for i, x in enumerate(a):
        nueva = {}
        for j, y in enumerate(b):
            if x == y:
                nueva[j] = fila.get(j - 1, 0) + 1
                if nueva[j] > mejor[0]:
                    mejor = (nueva[j], i - nueva[j] + 1, j - nueva[j] + 1)
        fila = nueva
    return mejor


def pilotos():
    """Los temas completos de los cuatro pilotos aprobados (con sus secciones nuevas), sacados de sus fichas."""
    d = json.loads((Path(__file__).resolve().parent / "pilotos.json").read_text(encoding="utf-8"))
    return {k: [(i, 0, midi, False) for i, midi in v["tema"]] for k, v in d.items()}


def version7():
    """Los temas de las canciones de la versión 7, que son las que hay hoy en el juego."""
    import compositor_v7 as cv
    import forma_mundos as fm
    import obras_v7 as ob
    temas = {**{k: o.tema for k, o in ob.OBRAS.items()}, **{k: x[2] for k, x in fm._APROBADAS.items()}}
    return {f"{k} (v7)": [(nt.inicio, nt.largo, nt.midi, nt.acento) for nt in cv.escribir(t)] for k, t in temas.items()}


def escala(x):
    """Un trozo que solo sube o solo baja por grados seguidos: no es de nadie."""
    return all(0 < v <= 2 for v in x) or all(-2 <= v < 0 for v in x)


ACORDES = [{0, 4, 7}, {0, 3, 7}, {0, 3, 6}, {0, 4, 8}, {0, 4, 7, 10}, {0, 3, 7, 10}, {0, 4, 7, 11}, {0, 3, 6, 10}, {0, 3, 6, 9}, {0, 3, 7, 11}]


def arpegio(x):
    """Un trozo que solo recorre las notas de un acorde (tríada o séptima): tampoco es de nadie."""
    suma, tonos = 0, {0}
    for v in x:
        suma += v
        tonos.add(suma % 12)
    return any({(t - r) % 12 for t in tonos} <= ac for r in range(12) for ac in ACORDES)


def frase_comun(na, nb):
    """La frase más larga que comparten dos melodías enteras, sin contar escalas ni arpegios, que son de todos: (notas con los mismos
    saltos, notas con los mismos saltos y el mismo ritmo, dónde empieza cada una). Con ritmo, un arpegio solo se perdona si va a notas
    iguales: con un ritmo propio ya es un gesto."""
    sa, sb, da, db = saltos(na), saltos(nb), distancias(na), distancias(nb)
    libre = (0, 0, 0)
    ritmo = (0, 0, 0)
    fila, fila_r = {}, {}
    for i in range(len(sa)):
        nueva, nueva_r = {}, {}
        for j in range(len(sb)):
            if sa[i] != sb[j]:
                continue
            n = nueva[j] = fila.get(j - 1, 0) + 1
            if n + 1 > libre[0]:
                x = sa[i - n + 1:i + 1]
                if not escala(x) and not arpegio(x):
                    libre = (n + 1, i - n + 1, j - n + 1)
            if da[i] == db[j]:
                r = nueva_r[j] = fila_r.get(j - 1, 0) + 1
                if r + 1 > ritmo[0]:
                    x, y = sa[i - r + 1:i + 1], da[i - r + 1:i + 1]
                    if not ((escala(x) or arpegio(x)) and len(set(y)) == 1):
                        ritmo = (r + 1, i - r + 1, j - r + 1)
        fila, fila_r = nueva, nueva_r
    return libre, ritmo


def parecido(na, nb):
    """(notas seguidas con los mismos saltos, notas seguidas con los mismos saltos y el mismo ritmo), sin contar trozos de escala."""
    sa, sb = saltos(na), saltos(nb)
    n, i, _ = comun(sa, sb)
    r, j, _ = comun(list(zip(sa, distancias(na))), list(zip(sb, distancias(nb))))
    return (0 if escala(sa[i:i + n]) else n + 1), (0 if escala(sa[j:j + r]) else r + 1)


def comparar():
    """[lo que incumple la regla], {(mundo, otro): notas en común}."""
    from itertools import combinations
    mal, tabla = [], {}
    mios = {m.mundo: (notas(m.compases, m.pulsos), m.celula) for m in MOTIVOS}
    jefe = set(jefes.IDENTIDADES)
    pares = [(a, b, mios[a][0], mios[b][0], *((8, 6) if {a, b} & jefe else (5, 4))) for a, b in combinations(mios, 2)]
    pares += [(a, b, x[0], nb, *((8, 6) if a in jefe else (6, 4))) for a, x in mios.items() for b, nb in pilotos().items()]
    pares += [(a, b, x[0], nb, 7, 5) for a, x in mios.items() for b, nb in version7().items() if a not in jefe]
    for a, b, na, nb, tope, tope_ritmo in pares:
        if {a, b} == LA_MISMA:
            continue
        n, r = parecido(na, nb) if not {a, b} & jefe else tuple(x[0] for x in frase_comun(na, nb))
        tabla[a, b] = n
        if n >= tope or r >= tope_ritmo:
            i = comun(saltos(na), saltos(nb))[1]
            mal.append(f"{a} y {b}: {n} notas iguales, {r} con el mismo ritmo {saltos(na)[i:i + n - 1]}")
    for a, (na, cel) in mios.items():
        idea = saltos(na)[:cel - 1]
        for b, nb in {**{k: v[0] for k, v in mios.items() if k != a and {a, k} != LA_MISMA}, **pilotos(), **({} if a in jefe else version7())}.items():
            sb = saltos(nb)
            for nombre, x in (("igual", idea), ("al revés", [-v for v in idea[::-1]]), ("en espejo", [-v for v in idea])):
                if any(sb[k:k + len(x)] == x for k in range(len(sb))):
                    mal.append(f"la idea de {a} aparece {nombre} en {b}")
    return mal, tabla


def oir(m, bpm):
    """El motivo con un instrumento neutro (una celesta sencilla), igual para todos: que se juzgue solo la melodía."""
    import numpy as np
    from generar_musica_adaptativa import SR
    ns, paso = notas(m.compases, m.pulsos), 15 / bpm
    y = np.zeros(int((64 * paso + 1.5) * SR))
    for ini, largo, midi, acento in ns:
        t = np.arange(int((largo * paso + 0.9) * SR)) / SR
        f = 440 * 2 ** ((midi - 69) / 12)
        x = sum(a * np.exp(-t * d) * np.sin(2 * np.pi * f * k * t) for k, a, d in ((1, 1.0, 2.2), (2, 0.35, 3.5), (3, 0.12, 6.0), (4, 0.10, 8.0)))
        x *= np.minimum(1, t / 0.003) * np.where(t < largo * paso, 1, np.exp(-(t - largo * paso) / 0.12)) * (1.0 if acento else 0.78)
        i = int(ini * paso * SR)
        y[i:i + len(x)] += x[:len(y) - i]
    return (0.8 * y / np.max(np.abs(y))).astype(np.float32)


def main():
    ap = argparse.ArgumentParser(description="Los motivos de los mundos y su comparación")
    ap.add_argument("--oir", help="carpeta donde guardar un .ogg por motivo")
    args = ap.parse_args()
    if args.oir:
        import numpy as np
        from generar_musica_adaptativa import guardar
        from identidades import IDENTIDADES
        Path(args.oir).mkdir(parents=True, exist_ok=True)
        for m in MOTIVOS:
            x = oir(m, IDENTIDADES[m.mundo].bpm)
            guardar(Path(args.oir) / m.mundo, np.stack([x, x], 1), True)
        return
    mal, tabla = comparar()
    peor = sorted(tabla.items(), key=lambda e: -e[1])[:12]
    for (a, b), n in peor:
        print(f"  {n} notas seguidas en común: {a} · {b}")
    print("\n".join(mal) if mal else "ningún motivo repite la frase de otro mundo, de un piloto ni de la versión 7")
    raise SystemExit(bool(mal))


if __name__ == "__main__":
    main()
