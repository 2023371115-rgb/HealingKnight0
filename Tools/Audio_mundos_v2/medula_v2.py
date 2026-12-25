"""
MÉDULA: SOBRECARGA NEURONAL (172 BPM, Mi menor). Versión 2: 96 compases, 2 min 14 s.

Una banda de rock conectada a un nervio. La forma es la de una canción de rock metida en un drum & bass: estrofas, un riff, una
calma, un solo de bajo, un quiebre a medio tiempo y la sobrecarga final.

    Reposo 4        NUEVO: una guitarra limpia sola
    Despierta 4     la entrada de siempre                                               (de la canción de partida)
    Pregunta 8      dos guitarras se reparten el tema                                   (de la canción de partida)
    Réplica 8       NUEVO: el tema desplazado, con el bajo del acorde bajando
    Medio tiempo 8  la segunda parte, con su pausa                                      (de la canción de partida)
    Sobrecarga 8    primer clímax                                                       (de la canción de partida)
    El riff 8       NUEVO: guitarras y bajo al unísono: el gancho de la canción
    Calma 8         NUEVO: segundo tema, en la guitarra limpia
    Habla el bajo 8 NUEVO: el bajo eléctrico pregunta y la guitarra limpia contesta
    Quiebre 8       NUEVO: medio tiempo pesado, golpes de tres en tres
    Se acumula 8    NUEVO: la misma subida en blancas, negras, corcheas y semicorcheas, hasta que se corta la corriente
    Descarga 12     NUEVO: el tema del principio, ahora de respuesta en respuesta, sobre el riff
    Se apaga 4      la salida de siempre                                                (de la canción de partida)
"""
from dataclasses import replace

import numpy as np

import compositor_v7 as cv
import instrumentos_mundos as im
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import (Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Textura, Transicion, Voz, corto, escrito, fijo, mas,
                          relativa, tema)
from generar_musica_adaptativa import bombo, caja, golpe_grave, sint_reese, sint_sub, subida
from mesa_mundos import Canal, Espacio

ESCALA = {4, 6, 7, 9, 11, 0, 2}
IMPULSO = Motivo((0, 2, 4, 7), (2, 2, 3, 1), "R! 3 5 4")      # Mi-Sol-Si-La: el comienzo del tema

FORMA = (
    Seccion("Reposo", "Intro", 4, "Em G Am C", fuerza=(0.74, 0.8)),
    Seccion("Despierta", "Intro", 4, de=0, fuerza=(0.8, 0.9)),
    Seccion("Pregunta", "A", 8, de=4, fuerza=(0.9, 0.94)),
    Seccion("Réplica", "A", 8, "Em D C B Am Em F B", fuerza=(0.92, 0.98)),
    Seccion("Medio tiempo", "B", 8, de=12, fuerza=(0.82, 0.98), pausa=(7, 8, 16)),
    Seccion("Sobrecarga", "Clímax", 8, de=20, fuerza=(1.0,)),
    Seccion("El riff", "A", 8, "Em Em G Am Em Em C B", fuerza=(0.96, 1.0)),
    Seccion("Calma", "B", 8, "C G D Em Am C B B", fuerza=(0.78, 0.86)),
    Seccion("Habla el bajo", "B", 8, "Em Em Am Am C C B B", fuerza=(0.86, 0.94)),
    Seccion("Quiebre", "A", 8, "Em F Em F Em G Am B", fuerza=(0.98, 1.0)),
    Seccion("Se acumula", "B", 8, "Am Am C C D D B B", fuerza=(0.8, 1.0), pausa=(7, 12, 16)),
    Seccion("Descarga", "Clímax", 12, "Em C Am B Em C D B C D Em Em", fuerza=(1.0,)),
    Seccion("Se apaga", "Resolución", 4, de=28, fuerza=(0.92, 0.74)),
)

TEMA = {
    "Reposo": ("r/8 B4/4 E5/4", "D5/8 B4/8", "C5/6 E5/2 A5/8", "G5/8 E5/4 r/4"),
    "Réplica": ("r/2 E5/2! G5/2 B5/2 D6/4! B5/2 A5/2", "F#5/6! A5/2 D5/4 r/4", "r/2 C5/2! E5/2 G5/2 B5/4! G5/2 E5/2", "F#5/6! D#5/2 B4/4 r/4",
                "A5/3! C6/3 E6/2 D6/2 C6/2 B5/2 A5/2", "G5/3! B5/3 E6/2 D6/2 B5/2 G5/2 B5/2", "A5/3! C6/3 F6/4! E6/2 C6/2 A5/2",
                "D#6/4! B5/4 F#5/4 B5/4"),
    "El riff": (        # el gancho: Mi que insiste, la nota de blues y la respuesta al final de cada cuatro
        "E5/2! E5/1 G5/1 r/1 E5/1 A5/2! G5/1 E5/1 r/1 D5/1 E5/2! r/2", "E5/2! E5/1 G5/1 r/1 E5/1 Bb5/2! A5/1 G5/1 r/1 E5/1 G5/2 A5/2",
        "G5/2! G5/1 B5/1 r/1 G5/1 C6/2! B5/1 G5/1 r/1 F#5/1 G5/2! r/2", "A5/2! A5/1 C6/1 r/1 A5/1 D6/2! C6/1 A5/1 r/2 E6/4!",
        "E5/2! E5/1 G5/1 r/1 E5/1 A5/2! G5/1 E5/1 r/1 D5/1 E5/1 D5/1 B4/2", "E5/2! E5/1 G5/1 r/1 E5/1 A5/1 Bb5/1 B5/1! A5/1 r/1 G5/1 E5/2 G5/2",
        "C6/2! C6/1 B5/1 r/1 G5/1 E6/2! D6/1 C6/1 r/1 G5/1 C6/4", "D#6/2! D#6/1 B5/1 r/1 F#5/1 B5/2! F#6/8!"),
    "Calma": ("G5/6! E5/2 G5/4 C6/4", "B5/10 A5/2 G5/4", "A5/6 F#5/2 A5/4 D6/4", "B5/12 r/4",
              "C6/6! B5/2 A5/4 E5/4", "G5/6 A5/2 B5/4 C6/4", "D#6/8! B5/4 F#5/4", "B5/8 r/8"),
    "Habla el bajo": ("", "r/8 B5/2! D6/2 E6/4", "", "r/8 E6/2! D6/2 C6/4", "", "r/8 G5/2! C6/2 E6/4", "", "r/8 D#6/2! B5/2 F#5/4"),
    "Quiebre": ("B5/12! A5/2 B5/2", "C6/8! A5/8", "B5/6! G5/2 E5/8", "F5/4 A5/4 C6/8!",
                "E6/8! D6/2 B5/2 G5/4", "D6/8! B5/4 G5/4", "C6/6! E6/2 C6/4 A5/4", "B5/4 D#6/4 F#6/8!"),
    "Se acumula": (     # blancas, negras, corcheas y semicorcheas
        "A5/8! C6/8", "E6/8! A5/8", "G5/4! C6/4 E6/4! G5/4", "C6/4! B5/4 G5/4 E5/4", "D5/2! F#5/2 A5/2 D6/2! A5/2 F#5/2 A5/2! D6/2",
        "E6/2! D6/2 A5/2 F#5/2! A5/2 D6/2 E6/2! F#6/2",
        "B4/1! D#5/1 F#5/1 B5/1 D#5/1! F#5/1 B5/1 D#6/1 F#5/1! B5/1 D#6/1 F#6/1 D#6/1! B5/1 F#5/1 D#5/1", "F#6/4! D#6/2 B5/2! F#5/2 B5/2! r/4"),
    "Descarga": ("E6/2! D6/2 B5/3 A5/1 B5/2 G5/2 E5/4", "r/2 G5/2 E5/2 G5/2 C6/4! E6/4", "A5/2! E6/2 C6/3 B5/1 A5/2 C6/2 E6/4", "r/2 F#5/2 B5/2 D#6/2 F#6/8!",
                 "E6/4! B5/2 G5/2 E6/2! D6/2 B5/4", "C6/4! G5/2 E5/2 C6/2! B5/2 G5/4", "D6/4! A5/2 F#5/2 D6/2! E6/2 F#6/4", "F#6/6! D#6/2 B5/4 D#6/4",
                 "E6/8! G5/2 C6/2 E6/4", "F#6/8! A5/2 D6/2 F#6/4", "E6/6! D6/2 B5/4 G5/4", "E6/12! r/4"),
}
SOLO_BAJO = {"Habla el bajo": (
    "E2/2! r/1 E2/1 G2/2 A2/1 Bb2/1 B2/2! r/2 D3/1 B2/1 A2/1 G2/1", "E2/2! r/1 E2/1 D2/2 E2/2 r/2 G2/1 A2/1 B2/2 D3/2",
    "A2/2! r/1 A2/1 C3/2 D3/1 Eb3/1 E3/2! r/2 D3/1 C3/1 A2/1 G2/1", "A2/2! r/1 A2/1 G2/2 A2/2 r/2 C3/1 D3/1 E3/2 G3/2",
    "C3/2! r/1 C3/1 E3/2 G3/1 E3/1 D3/2! r/2 C3/1 B2/1 G2/1 E2/1", "C3/2! r/1 G2/1 E2/2 G2/2 r/2 C3/1 D3/1 E3/2 C3/2",
    "B2/2! r/1 B2/1 D#3/2 F#3/1 E3/1 D#3/2! r/2 B2/1 A2/1 F#2/1 D#2/1", "B1/2! B1/1 D#2/1 F#2/2 B2/2! A2/1 F#2/1 D#2/1 B1/1 B2/4!")}

DIR = [(0, 2, "R!"), (3, 1, "R"), (4, 2, "R+12"), (6, 1, "7"), (7, 1, "5"), (8, 2, "R!"), (11, 1, "R"), (12, 1, "5"), (13, 1, "7"), (14, 2, "R+12!")]
VUELTA = [(0, 3, "R!"), (3, 1, "5"), (4, 1, "7"), (6, 2, "R+12!"), (8, 1, "R!"), (10, 1, "R"), (11, 1, "3"), (12, 2, "5"), (14, 1, "4"), (15, 1, "3")]
BAJO = {
    "Reposo": ("R! - - - - - - - - - - - r r r r",), "Despierta": ("R! - - - - - - - - - - - - - r r",), ("Despierta", 2): [(0, 6, "R!"), (8, 4, "R"), (12, 3, "5")],
    ("Despierta", 3): [(0, 6, "R!"), (8, 4, "R"), (12, 3, "5")],
    "Pregunta": lambda i: DIR if i % 2 == 0 else VUELTA,
    "Réplica": lambda i: [(0, 2, "R!"), (3, 3, "R"), (6, 2, "5"), (8, 2, "R+12!"), (11, 1, "7"), (12, 2, "5"), (14, 2, "3")] if i % 2 == 0
    else [(0, 6, "R!"), (8, 2, "R"), (10, 2, "3"), (12, 1, "5"), (13, 1, "3"), (14, 2, "2")],
    "Medio tiempo": lambda i: [(0, 6, "R!"), (6, 1, "5"), (7, 1, "7"), (8, 4, "R+12!"), (12, 2, "5"), (14, 2, "3")] if i % 2 == 0
    else [(0, 6, "R!"), (8, 3, "R"), (11, 1, "3"), (12, 2, "5"), (14, 2, "R+12")],
    "Sobrecarga": lambda i: [(0, 2, "R!"), (2, 1, "R"), (3, 1, "R+12!"), (4, 2, "R"), (6, 1, "7"), (7, 1, "5"), (8, 2, "R!"), (10, 2, "R"), (13, 1, "5"),
                             (14, 2, "R+12")] if i % 2 == 0
    else [(0, 1, "R!"), (1, 1, "R"), (2, 1, "R+12"), (3, 2, "7!"), (5, 1, "5"), (6, 1, "3"), (7, 1, "4"), (8, 4, "R!"), (12, 2, "3"), (14, 2, "5")],
    "Calma": lambda i: [(0, 8, "R!"), (10, 2, "5"), (12, 3, "R+12")] if i % 2 == 0 else [(0, 10, "R!"), (12, 2, "R"), (14, 2, "2")],
    "Quiebre": lambda i: [(0, 2, "R!"), (3, 2, "R"), (6, 2, "R!"), (9, 2, "R"), (12, 1, "R!"), (14, 1, "R"), (15, 1, "R")] if i % 4 != 3
    else [(0, 2, "R!"), (3, 2, "R"), (6, 2, "R!"), (8, 2, "R+12!"), (10, 2, "7"), (12, 2, "5"), (14, 2, "3")],
    "Se acumula": lambda i: [(0, 14, "R!")] if i < 2 else [(0, 7, "R!"), (8, 7, "R")] if i < 4 else [(s, 1.6, "R!" if s % 8 == 0 else "R") for s in range(0, 16, 2)]
    if i < 6 else [(s, 1, "R!" if s % 4 == 0 else "R") for s in range(16)] if i == 6 else [(0, 4, "R!"), (4, 4, "R")],
    "Descarga": lambda i: (DIR if i % 2 == 0 else VUELTA) if i < 8 else [(0, 3, "R!"), (3, 3, "R"), (6, 2, "R+12!"), (8, 3, "R!"), (11, 3, "5"), (14, 2, "7")]
    if i < 11 else [(0, 12, "R!")],
    "Se apaga": lambda i: [(0, 6, "R!"), (8, 4, "R"), (12, 3, "5")] if i < 2 else [(0, 14, "R!")],
}
NEURO = {      # el bajo sintético solo habla donde el eléctrico se calla
    ("Pregunta", 3): [(8, 2, "R", 2), (10, 6, "R", 4)], ("Pregunta", 7): [(8, 8, "R", 4)], ("Réplica", 3): [(10, 6, "R", 4)], ("Réplica", 7): [(8, 8, "R", 1)],
    "Medio tiempo": lambda i: [(8, 8, "R", 1)] if i % 2 else [], "Sobrecarga": lambda i: [(10, 1, "R+12", 3), (11, 3, "R", 2), (14, 2, "5", 4)] if i % 2 else [],
    ("Calma", 7): [(8, 8, "R", 0)], "Habla el bajo": lambda i: [(8, 2, "R", 3), (12, 4, "R", 2)] if i % 2 else [],
    "Quiebre": lambda i: [(8, 4, "R", 2), (12, 4, "R", 4)] if i % 2 else [(10, 6, "R", 1)], ("Descarga", 3): [(8, 8, "R", 4)], ("Descarga", 7): [(8, 8, "R", 2)],
}
RESPUESTA = {("Medio tiempo", 3): "G5/2 F#5/2 E5/2 D5/2 B4/8", ("Medio tiempo", 7): "D#5/4 F#5/4 r/8", ("Pregunta", 7): "r/8 B4/2 D#5/2 F#5/4",
             ("Réplica", 1): "r/12 F#5/2 A5/2", ("Réplica", 3): "r/12 D#5/2 F#5/2"}

BOMBO = {      # un break partido: nunca dos compases seguidos iguales
    "Reposo": ("", "X...............", "X...............", "X.........X....."), "Despierta": ("X...............", "X.........x.....", "X.........X.....", "X..x......X....."),
    "Pregunta": ("X.....x...X.....", "X..X......X..x..", "X.....x...X.....", "X..X.......X..X."), ("Pregunta", 7): "X..X...X..X..X..",
    "Réplica": ("X..X......X.....", "X.....X...X..X..", "X..X......X.....", "X.X.......X.X..."), ("Réplica", 7): "X..X..X...X.X.X.",
    "Medio tiempo": ("X.....x.........", "X.........x..x.."), ("Medio tiempo", 6): "X.....X...X.....",
    "Sobrecarga": ("X.x...x...X..x..", "X..X..x...X.....", "X.x...x...X..x..", "X..X...X..X..X.."),
    "El riff": ("X.xX...X...X.X..", "X.xX...X...X..X.", "X.xX...X...X.X..", "X.xX...X....X..."), ("El riff", 7): "X.xX...X........",
    "Calma": ("X.........x.....", "X..............."), ("Calma", 7): "X.......x...x...", "Habla el bajo": ("X.....x...X.....", "X.......X.X..X..", "X.....x...X..x..", "X..X....X.X.....", "X.......X.......", "X..X..X.X...X...", "X...x...X..x....", "X.X.X.X.X..X..X."),
    "Quiebre": ("X..X..X..X..X...", "X..X..X..X..X.xX"), ("Quiebre", 3): "X..X..X.X.X.X.X.", ("Quiebre", 7): "X..X..X.X.X.XXXX",
    "Se acumula": ("X...............", "X...............", "X.......X.......", "X.......X.......", "X...X...X...X...", "X...X...X...X...", "X.X.X.X.X.X.X.X.", "X...X...X.X....."),
    "Descarga": ("X..X..x...X..x..", "X.....X...X.X...", "X..X..x...X..x..", "X..X...X..X..X.."), **{("Descarga", i): "X.....X...X..X.." for i in (8, 9)},
    ("Descarga", 10): "X..X..X...X.X.X.", ("Descarga", 11): "X...............", "Se apaga": ("X.........X.....", "X.........X.....", "X.......x.......", "X..............."),
}


def _cuarta(nt):
    """Los riffs van a dos cuerdas: la nota y la cuarta de abajo (o la quinta, si la cuarta se sale de la escala)."""
    return next(((0, -s) for s in (5, 7) if (nt.midi - s) % 12 in ESCALA), (0,)) if nt.largo >= 2 else (0,)


ALTERNA = lambda lado: (lambda c: [nt for nt in tema("Pregunta", octava=-1)(c) if (nt.inicio % 16 >= 8) == bool(lado)]
                        + [nt for nt in tema("Réplica", octava=-1)(c) if (int(nt.inicio // 16) % 2 == 1) == bool(lado)]
                        + [nt for nt in tema("Descarga", compases=range(4, 8), octava=-1)(c) if (nt.inicio % 16 >= 8) == bool(lado)])
CENTRO = mas(tema("Medio tiempo", compases=range(4), pasos=(0, 8), octava=-1), tema("Medio tiempo", compases=range(4, 8), pasos=(0, 8)),
             tema("Sobrecarga", "El riff", "Quiebre", "Se acumula", octava=-1), tema("Descarga", compases=(0, 1, 2, 3, 8, 9, 10, 11), octava=-1))


def _chugs(i):
    """El riff de la palma: apretado donde el tema sostiene, y callado donde el tema se mueve."""
    return ((0, "R!"), (3, "R"), (4, "R"), (6, "R!"), (9, "R"), (10, "R")) if i % 2 == 0 else ((0, "R!"), (3, "R"), (4, "R"), (6, "R!"), (9, "R"), (12, "R!"), (14, "R"), (15, "R"))


RIFF = {
    ("Despierta", 2): [(0, 2, "R!"), (8, 1, "R"), (10, 1, "R")], ("Despierta", 3): [(0, 2, "R!"), (6, 1, "R"), (8, 1, "R"), (10, 1, "R"), (12, 1, "R"), (14, 1, "R")],
    "Se acumula": lambda i: [[(0, 1, "R!"), (8, 1, "R")], [(0, 1, "R!"), (4, 1, "R"), (8, 1, "R!"), (12, 1, "R")]][i // 2] if i < 4
    else [(s, 1, "R!" if s % 8 == 0 else "R") for s in range(0, 16, 2)] if i < 6 else [(s, 1, "R!" if s % 4 == 0 else "R") for s in range(16 if i == 6 else 8)],
    "Pregunta": lambda i: [(s, 1 if t == "R" else 2, t) for s, t in _chugs(i)] if i >= 4 else [],
    "Réplica": lambda i: [(0, 2, "R!"), (3, 1, "R"), (4, 1, "R"), (6, 2, "R!")] if i % 2 else [],
    "Sobrecarga": lambda i: [(s, 1 if t == "R" else 2, t) for s, t in _chugs(i)],
    "Quiebre": lambda i: [(0, 2, "R!"), (2, 1, "R"), (3, 2, "R!"), (5, 1, "R"), (6, 2, "R!"), (8, 1, "R"), (9, 2, "R!"), (11, 1, "R"), (12, 2, "R!"), (14, 1, "R"), (15, 1, "R")],
    "Descarga": lambda i: [(s, 1 if t == "R" else 2, t) for s, t in _chugs(i + 1)] if i < 8 else [(0, 6, "R!"), (6, 2, "R!"), (8, 8, "R!")] if i < 11 else [(0, 14, "R!")],
    "Medio tiempo": lambda i: [(0, 7, "R!"), (8, 7, "R!")] if i % 2 else [(0, 14, "R!")] if i < 7 else [],
}
CORTES = {("Pregunta", 3): "############.#.#", ("Pregunta", 7): "##########..##.#", ("Medio tiempo", 3): "############....", ("Sobrecarga", 3): "############.##.",
          ("Sobrecarga", 7): "####.#####..##..", ("El riff", 3): "##########..####", ("Se acumula", 7): "#####.#.#.#....."}


def _electricidad(c):
    c.continua("electricidad", im.zumbido_electrico(c.p.n, 40, 3, int(48 * c.total / 32)) * c.e_pausa[:, None] ** 0.5, 1.0)
    rng = np.random.default_rng(31)
    for k in range(60):
        c.evento("chispas", im.glitch(0.8, k % 12), float(np.floor(rng.uniform(0, c.total * 16))), 0.45, float(rng.uniform(-0.8, 0.8)))
    for k, (sec, cc, paso) in enumerate((("Despierta", 1, 14), ("Pregunta", 5, 14), ("Réplica", 3, 12), ("Medio tiempo", 2, 14), ("El riff", 1, 14), ("Calma", 3, 12),
                                         ("Habla el bajo", 4, 8), ("Quiebre", 1, 14), ("Se apaga", 1, 12))):
        c.evento("chispas", im.descarga(0.6, k % 5, 0.7), c.compases_de(sec, (cc,))[0] * 16 + paso, 0.8, -0.5 if k % 2 else 0.5)
    for (sec, cc), pat in CORTES.items():      # en cada apagón, la chispa
        for i, ch in enumerate(pat):
            if ch == ".":
                s = c.compases_de(sec, (cc,))[0] * 16 + i * 16 / len(pat)
                c.evento("chispas", im.descarga(0.9, (cc + i) % 5, 0.16), s, 1.0, 0.6 if i % 2 else -0.6, cruza=True)


def _pulsos(c):
    """Trenes de pulsos que cruzan de un oído al otro; al acumularse, cada vez más seguidos."""
    previo = None
    donde = {"Despierta": (2, 10), "Pregunta": (2, 10), "Réplica": (6, 14), "Medio tiempo": (2, 10), "Sobrecarga": (2, 6, 10, 14), "Calma": (10,), "Habla el bajo": (12,),
             "Descarga": (2, 6, 10, 14), "Se apaga": (2,)}
    for cc in range(c.total):
        sec, i = c.seccion(cc), c.pos(cc)
        pasos = ((8,), (8,), (0, 8), (0, 8), (0, 4, 8, 12), (0, 4, 8, 12), tuple(range(0, 16, 2)), (0, 4))[i] if sec == "Se acumula" else donde.get(sec, ())
        voces = previo = cv.voces_de(c.acordes[cc], previo, 64, 83, 4)
        for k, s in enumerate(pasos):
            ida = (k + cc) % 2 == 0
            for j in range(5):
                m = voces[j % 4] + 12 * (j // 4) if ida else voces[3 - j % 4]
                c.evento("impulsos", im.pulso_digital(m, 0.06, round(0.45 + 0.11 * j, 2)), cc * 16 + s + 0.5 * j, 1.0, (j - 2) * (0.42 if ida else -0.42))


def _sobrecarga(s):
    """Ruido que sube y una descarga al revés: las chispas se van juntando hasta que salta."""
    s = round(s, 3)
    return subida(s, 7, 1.2) * 0.5 + im.descarga(1.0, 2, s)[::-1] * 0.6


ARPEGIO = lambda i: [(s, 5, (v,)) for s, v in zip(range(0, 16, 2), (0, 2, 1, 3, 2, 3, 1, 2))]
ABIERTO = lambda i: [(s, 6, (v,)) for s, v in zip((0, 3, 6, 8, 11, 14), (0, 2, 3, 1, 3, 2))]

MEDULA = Mundo(
    nombre="Nervioso_Medula_SobrecargaNeuronal", base="Nervioso_Medula", titulo="Sobrecarga neuronal",
    idea="una banda de rock conectada a un nervio: guitarras que se contestan sobre un drum & bass que se corta", forma=FORMA, tema=TEMA,
    protagonistas=(
        Frase("guitarra izquierda", "guitarra distorsionada", vm.guitarra(_cuarta, gana=22), ALTERNA(0), tema=True),
        Frase("guitarra derecha", "guitarra distorsionada", vm.guitarra(_cuarta, gana=22), ALTERNA(1), tema=True),
        Frase("guitarra centro", "guitarra distorsionada", vm.guitarra(_cuarta, gana=22), CENTRO, tema=True),
        Frase("guitarra aguda", "guitarra distorsionada", vm.guitarra(gana=12, vibra=30.0), mas(tema("Sobrecarga"), tema("Descarga", compases=(0, 1, 2, 3, 8, 9, 10, 11)))),
        Voz("guitarra limpia", "guitarra limpia", lambda nt, d, v: im.guitarra_limpia(nt.midi, round(d + 0.3, 3), v),
            mas(tema("Reposo", "Despierta", "Calma", "Habla el bajo", "Se apaga"), tema("Medio tiempo", pasos=(8, 16), octava=-1)), vel=0.86, humano=5, tema=True),
        Frase("bajo eléctrico", "bajo eléctrico", vm.bajo(),
              mas(relativa(BAJO, 28, ESCALA), escrito(SOLO_BAJO), lambda c: [replace(nt, midi=nt.midi - 36) for nt in tema("El riff")(c)])),
        Linea("sub", "sub", lambda c: sint_sub, relativa({**{s.nombre: lambda i: [(0, 16, "R")] for s in FORMA}, "Habla el bajo": lambda i: [(0, 7, "R")],
                                                         "El riff": lambda i: [(0, 6, "R"), (6, 4, "R"), (11, 4, "R")]}, 28, ESCALA), puerta=0.94),
    ),
    secundarios=(
        Linea("neuro", "neuro", lambda c: sint_reese(c.p, 170.0, 2100.0, 2.6, 2.6), relativa(NEURO, 40, ESCALA), puerta=0.93),
        Acordes("arpegio limpio", "guitarra limpia", lambda nt, d, v: im.guitarra_limpia(nt.midi, d, v),
                {"Despierta": ARPEGIO, "Pregunta": ARPEGIO, "Réplica": ABIERTO, "Sobrecarga": ARPEGIO, "Calma": ABIERTO, "Descarga": ARPEGIO, "Se apaga": ARPEGIO},
                entre=(52, 74), n=4, vel=0.62, cola=0.25, abre=0.5, humano=4),
        Acordes("acordes limpios", "guitarra limpia", lambda nt, d, v: im.guitarra_limpia(nt.midi, d, v, 0.45),
                {s: None for s in ("Reposo", "Medio tiempo", "Habla el bajo", "Quiebre", "Se acumula")}, entre=(52, 72), n=3, vel=0.8, cola=0.5, abre=0.7),
        Voz("respuesta", "guitarra limpia", lambda nt, d, v: im.guitarra_limpia(nt.midi, round(d + 0.3, 3), v), escrito(RESPUESTA), vel=0.85, humano=5),
        Frase("riff", "guitarra apagada",
              vm.guitarra(lambda nt: (0, 7, 12) if nt.acento else (0, 7), gana=24, tomas=2, abre=0.9, puerta=0.9, pua=2.0, hueco=4.0, apagada=lambda nt: not nt.acento),
              mas(relativa(RIFF, 40, ESCALA), lambda c: [replace(nt, midi=nt.midi - 24) for nt in tema("El riff")(c)])),
        Linea("gruñido", "gruñido neuro", lambda c: sint_reese(c.p, 400.0, 2600.0, 3.0, 2.8),
              relativa({"Sobrecarga": lambda i: [(12, 4, "R", 4)] if i % 2 == 0 else [], "Quiebre": lambda i: [(13, 3, "5", 2)] if i % 4 == 1 else [],
                        "Descarga": lambda i: [(12, 4, "R", 4)] if i in (0, 2, 4, 6) else []}, 48, ESCALA), puerta=0.85),
        Acordes("arpegio digital", "arpegio digital", lambda nt, d, v: im.pulso_digital(nt.midi, 0.07, v),
                {s: lambda i: [(k, 1, (v,), 0.85 if k % 4 == 0 else 0.55) for k, v in enumerate((0, 1, 2, 4, 3, 2, 1, 2) * 2)] for s in ("Habla el bajo",)}
                | {"Calma": lambda i: [(2 * k, 1, (v,), 0.6) for k, v in enumerate((0, 1, 2, 3, 2, 1, 2, 3))]}, entre=(64, 82), n=4, abre=0.6),
    ),
    percusion=(
        Golpes("bombo", "bombo de banda", lambda v, k: im.bombo_banda(v, k % 4), BOMBO, bombo=True, humano=2),
        Golpes("bombo", "bombo de apoyo", fijo(corto(bombo("dnb"), 0.2)), BOMBO, 0.22),
        Golpes("caja", "caja de banda", lambda v, k: im.caja_banda(v, k % 5), {
            ("Reposo", 3): "............o...", "Despierta": ("", "", "....x.......x...", "....x.......x.xx"),
            "Pregunta": ("....X..o.o..X..o", "..o.X..o.o..X.o.", "....X..o.o..X..o", "....X.o...x..X.x"), ("Pregunta", 7): "....X..o.X..X.xX",
            "Réplica": ("....X..o....X.o.", "....X....o..X..o", "....X..o....X.o.", "....X....o.xX..."), ("Réplica", 7): "....X..X..x.XxXX",
            "Medio tiempo": ("...o....X....o.o", "......o.X..o..o."), ("Medio tiempo", 3): "...o....X...XxXX", ("Medio tiempo", 7): "....XxXX........",
            "Sobrecarga": ("....X..o.o..X.oo", ".o..X..o.o.oX..x", "....X..o.o..X.oo", "....X..x..X.XxXX"), "El riff": ("....X....o..X...", "....X..o....X.o."),
            ("El riff", 3): "....X.......X.xX", ("El riff", 7): "....X...X.xXXXXX", "Calma": ("........o.......", "........x.....o."), ("Calma", 7): "........x...x.xx",
            "Habla el bajo": ("....X.......X...", "....X..o....X..o", "....X.....o.X...", "....X..o.o..X.oo", "........X.......", "....X..o....X.o.", "....X.......X..o", "....X...X...XXXX"),
            "Quiebre": ("........X.......", "........X.....o."), ("Quiebre", 3): "........X...X.X.", ("Quiebre", 7): "........X.x.XXXX",
            "Se acumula": ("", "........x.......", "....x.......x...", "....x.......x...", "x...x...x...x...", "x.x.x.x.x.x.x.x.", "", "X.X.X.X.X.XXX..."),
            "Descarga": ("....X..o.o..X.o.", "....X..o..o.X..o", "....X..o.o..X.o.", "....X..x..X.XxXX"), ("Descarga", 10): "....X..X..X.XXXX", ("Descarga", 11): "",
            "Se apaga": ("....x..o....x...", "....x.......x...", "........x.......", "............xxxx")}, humano=3),
        Golpes("charles", "charles", lambda v, k: im.plato_banda("cerrado", v, k), {
            "Despierta": ("", "x...x...x...x...", "x.o.x.o.x.o.x.o.", "x.o.x.o.x.o.x.o."), "Pregunta": ("x.o.x.oxx.o.xoo.", "x.o.x.o.x.ooxoxo"),
            "Réplica": ("x.x.x.x.x.x.x.x.", "x.x.x.oxx.x.x.x."), "Sobrecarga": ("xoxoxoxoxoxoxoxo", "xoxxxoxoxoxxxoxo"), "El riff": ("", "", "", "", "x.x.x.x.x.x.x.x."),
            "Habla el bajo": ("x.oox.oox.oox.oo", "x.oox.oox.oox.xo", "x.oox.oox.oox.oo", "x.oox.x.x.oox.xx", "x...x...x...x...", "x.x.x.x.x.x.x.x.", "x.x.x.oxx.x.x.ox", "xxxxxxxxxxxx...."), "Descarga": ("x.x.x.x.x.x.x.x.", "x.xxx.x.x.xxx.x."), "Se apaga": ("x.o.x.o.x.o.x.o.", "x...x...x...x...", "", "")},
               humano=3),
        Golpes("ride", "ride", lambda v, k: im.plato_banda("ride", v, k), {"Medio tiempo": "x..x..x.x..x..x.", "Calma": ("x.....x...x.....", "x..x..x...x...o."), "Quiebre": "x...x...x...x...",
                                                                          **{("Descarga", i): "x...x...x...x..." for i in (8, 9, 10)}}, humano=3),
        Golpes("platos", "charles abierto", lambda v, k: im.plato_banda("abierto", v, k), {
            "Pregunta": ("", "..............x."), "Réplica": ("..............x.", ""), "Sobrecarga": ("..x.......x.....", "..............x."), "El riff": ("x...x...x...x...", "x...x...x...x...", "x...x...x...x...", "x...x...x......."),
            "Descarga": ("......x.........", "..............x.")}, 0.6),
        Golpes("platos", "plato", lambda v, k: im.plato_banda("golpe", v, k), {(s, 0): "X..............." for s in ("Pregunta", "Réplica", "Medio tiempo", "Sobrecarga", "El riff", "Quiebre",
                                                                                                             "Descarga", "Se apaga")}
               | {("Sobrecarga", 4): "x...............", ("Descarga", 4): "x...............", ("Descarga", 8): "X...............", ("Descarga", 11): "X...............",
                  ("El riff", 4): "x..............."}, zigzag=0.3),
        Golpes("glitch", "glitch", lambda v, k: im.glitch(v, 1 + k % 9, 0.075), {
            ("Pregunta", 3): ".............xxx", "Réplica": ("", "......x........."), "Medio tiempo": ("", "......x........."), "Habla el bajo": ("..............xx", "......xx........"),
            "Sobrecarga": ("......x.......x.", ".........x......"), "Quiebre": ("", "..........x.x.xx")}, zigzag=0.6),
    ),
    motivo=IMPULSO,
    registro={"guitarra distorsionada": (52, 90), "guitarra apagada": (40, 66), "guitarra limpia": (50, 88), "bajo eléctrico": (28, 56), "neuro": (40, 64),
              "sub": (28, 40), "gruñido neuro": (48, 67), "arpegio digital": (64, 95)},
    ambiente=(
        Textura("electricidad", _electricidad),
        Textura("trenes de impulsos", _pulsos),
        Voz("limpia lejana", "guitarra limpia", lambda nt, d, v: im.guitarra_limpia(nt.midi, round(d + 0.5, 3), v),
            IMPULSO.en({"Reposo": (1,), "Despierta": (0, 1), "Pregunta": (1, 5), "Réplica": (1, 3), "Sobrecarga": (5,), "Calma": (3, 7), "Quiebre": (3,), "Se apaga": (1, 3)}, 52, desde=4),
            vel=0.55),
    ),
    climax=(
        Transicion("Pregunta", "llegadas", lambda s: subida(s, 5, 0.9), 8.0, 0.2),
        Transicion("Réplica", "llegadas", lambda s: im.descarga(0.8, 3, s)[::-1], 8.0, 0.3),
        Transicion("Medio tiempo", "llegadas", lambda s: subida(s, 5, 0.9), 8.0, 0.2),
        Transicion("Sobrecarga", "llegadas", _sobrecarga, 24.0, 0.55,
                   golpe=lambda: [(im.guitarra_distorsionada(40, 2.0, 1.0, (0, 7, 12), tomas=2), 0.5), (golpe_grave(28, 1.6, 3), 0.3), (im.descarga(1.0, 1, 0.9), 0.35)],
                   redoble=lambda v, k: caja("dnb", 3) * np.float32(v), patron=("x.......x...x...", "x..x..x.x..x..x.", "x.xxx.xxx.xxxxxx", "x" * 16 + "." * 16), g_redoble=0.3),
        Transicion("El riff", "llegadas", golpe=lambda: [(golpe_grave(28, 1.2, 4), 0.3)]),
        Transicion("Calma", "llegadas", golpe=lambda: [(im.descarga(0.9, 4, 1.4), 0.4), (golpe_grave(28, 1.6, 2), 0.25)]),
        Transicion("Quiebre", "llegadas", lambda s: im.descarga(1.0, 2, s)[::-1], 12.0, 0.45,
                   golpe=lambda: [(im.guitarra_distorsionada(40, 1.4, 1.0, (0, 7, 12), tomas=2), 0.55), (golpe_grave(28, 1.8, 3), 0.4)]),
        Transicion("Descarga", "llegadas", _sobrecarga, 40.0, 0.6, antes=4.0,      # aquí el último tiempo es silencio de verdad
                   golpe=lambda: [(im.guitarra_distorsionada(40, 2.4, 1.0, (0, 7, 12), tomas=2), 0.6), (golpe_grave(28, 2.0, 3), 0.4), (im.descarga(1.0, 1, 1.2), 0.45)],
                   redoble=lambda v, k: caja("dnb", 3) * np.float32(v), patron=("xxxxxxxxxxxxxxxx", "................"), g_redoble=0.3),
        Transicion("Se apaga", "llegadas", golpe=lambda: [(im.descarga(0.7, 0, 1.6), 0.3)]),
    ),
    mesa={
        # Melodía
        "guitarra izquierda": Canal(M, 0.0, (170, 7500), ((420, -2.0, 0.8), (2700, -2.5, 0.8)), pan=-0.32, sala=-18, eco=-22, tema=True),
        "guitarra derecha": Canal(M, 0.0, (170, 7500), ((420, -2.0, 0.8), (2700, -2.5, 0.8)), pan=0.32, sala=-18, eco=-22, tema=True),
        "guitarra centro": Canal(M, 0.0, (170, 7500), ((420, -2.0, 0.8), (2700, -2.5, 0.8)), sala=-17, eco=-22, tema=True),
        "guitarra aguda": Canal(M, -3.5, (500, 9000), pan=0.12, sala=-14, eco=-16),
        "guitarra limpia": Canal(M, -0.5, (180, 11000), ((3200, 1.5, 0.9),), pan=0.05, sala=-11, eco=-15, tema=True),
        # Armonía
        "arpegio limpio": Canal(R, -5.5, (230, 10000), ((900, -2.5, 0.8), (5000, 2.0, 0.8)), ancho=1.4, sala=-13, cede=5),
        "acordes limpios": Canal(R, -5.0, (190, 7000), ((900, -2.0, 0.8),), ancho=1.5, sala=-8, cede=4),
        "respuesta": Canal(R, -4.0, (300, 9000), pan=0.45, sala=-11, eco=-14, cede=2),
        # Bajo
        "bajo eléctrico": Canal(B, -1.0, (75, 3600), ((110, 2.0, 0.9), (420, -3.0, 0.8), (1100, -2.0, 0.8), (2600, 1.5, 1.0)), ancho=0.0, sala=None, bombeo=0.4, cede=5),
        "sub": Canal(B, -5.5, (30, 80), ancho=0.0, sala=None, bombeo=0.65),
        "neuro": Canal(B, -2.5, (140, 3000), ((800, -2.5, 0.8),), sala=None, bombeo=0.5, cede=6),
        # Percusión
        "bombo": Canal(P, 1.0, (36, 8000), ((62, 2.0, 1.0), (320, -5.0, 0.9), (3500, 2.0, 1.0)), ancho=0.0, sala=-30, pico=15),
        "caja": Canal(P, 0.0, (150, 12000), ((200, 2.0, 1.0), (900, -3.0, 0.8)), sala=-17, cede=2, pico=15),
        "charles": Canal(P, -9.5, (3500, 16000), pan=0.3, sala=-26),
        "ride": Canal(P, -8.0, (2200, 16000), pan=-0.35, sala=-20),
        "platos": Canal(P, -5.0, (900, 16000), ((3000, -2.0, 0.8),), pan=-0.1, ancho=1.3, sala=-16, cede=3),
        "glitch": Canal(P, -5.5, (600, 9000), sala=-18, eco=-18),
        # Combate
        "riff": Canal(C, 0.5, (85, 5200), ((130, 1.5, 0.9), (500, -2.0, 0.8)), ancho=1.3, sala=-28, bombeo=0.25, cede=4),
        "gruñido": Canal(C, -1.5, (260, 4500), pan=-0.15, sala=-20, cede=4),
        "arpegio digital": Canal(C, -5.0, (900, 12000), ancho=1.4, sala=-16, eco=-14, cede=5),
        "llegadas": Canal(C, -0.5, (34, 14000), ((300, -2.0, 0.8),), sala=-15, cruza=True, pico=15),
        # Ambiente
        "electricidad": Canal(A, -7.0, (75, 8000), sala=-22, cede=4),
        "chispas": Canal(A, -8.0, (500, 15000), sala=-14, cruza=True),
        "impulsos": Canal(A, -5.0, (500, 11000), ancho=1.2, sala=-14, eco=-14, cede=4),
        "limpia lejana": Canal(A, -4.5, (200, 6000), pan=-0.4, sala=-3, eco=-10, cede=2),
    },
    espacio=Espacio(salas={A: (2.0, 7000), R: (1.7, 6500), M: (1.1, 7000), B: (0.3, 1500), P: (0.55, 9000), C: (0.8, 7500)}, eco=3, bombeo=0.09),
    cortes=CORTES,
)
