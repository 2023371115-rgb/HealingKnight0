"""
INTESTINO GRUESO: LAS CAVERNAS DE LA SERPIENTE (130 BPM que se sienten a 65, Do frigio con la quinta rebajada). 80 compases, 2 min 28 s.

Todo pesa. El pulso va a la mitad y no cae donde se espera: los compases se parten en 5 + 5 + 6 o en 7 + 9, como quien saca los pies
del barro. El motivo es un reptar en zigzag alrededor del Sol bemol, la nota prohibida de Do, y lo toca un serpentón (un instrumento
antiguo, grave y ronco, que además tiene forma de serpiente). Está escrito en el registro grave a propósito: al nadar, el juego corta
los agudos, y así la melodía se sigue oyendo.

    La boca de la cueva 4      aire, goteras y una llamada
    Barro 8                    el tema, en el serpentón, a pasos de 5 + 5 + 6
    El rastro 8                piedras que cantan: alguien sigue unas marcas, en 7 + 9
    Los nidos 8                la serpiente arrulla a las crías; cascarones que se parten
    La galería honda 8         el vacío: gong, y algo enorme que pasa de un lado a otro
    Sube el agua 8             los acordes trepan y cada compás trae más golpes: 4, 5, 6, 8, 10, 12, 16 y a ritmo de 24
    Bajo el agua 8             todo se apaga menos el grave
    La guarida 8               clímax: el tema con todo el peso
    Se desenrosca 8            clímax: segunda melodía, en espiral, con el ácido delante
    El barro se asienta 8      lo que queda después
    Unos ojos en lo oscuro 4   el motivo, partido en pedazos, se queda mirando
"""
import numpy as np

import instrumentos_digestivo as id_
import instrumentos_mundos as im
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import (Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Textura, Transicion, Voz, corto, escrito, relativa, segunda,
                          tema)
from generar_musica_adaptativa import SR, golpe_grave
from mesa_mundos import Canal, Espacio

ESCALA = {0, 1, 3, 5, 6, 7, 8, 10}
REPTAR = Motivo((0, 5, 6, 10, 13), (5, 1, 4, 3, 3), "R+6! 4 R+6 3 4")

FORMA = (
    Seccion("La boca de la cueva", "Intro", 4, "Cdim Cdim Db Cdim", fuerza=(0.74, 0.86)),
    Seccion("Barro", "A", 8, "Cdim Cm Gb Db,Cm Cdim Ab Ebm Db,Cm", fuerza=(0.86, 0.92)),
    Seccion("El rastro", "A", 8, "Cm Db Bbm Cm Fm Gb Db Cdim", fuerza=(0.84, 0.92)),
    Seccion("Los nidos", "B", 8, "Fm Db Fm Db Bbm Gb Ab Cdim", fuerza=(0.78, 0.88)),
    Seccion("La galería honda", "B", 8, "Cm Cm Ab Ab Fm Fm Db Db", fuerza=(0.80, 0.86)),
    Seccion("Sube el agua", "A", 8, "Cm Db Ebm Fm Gb Ab Bbm G", fuerza=(0.82, 1.0), pausa=(7, 12, 16)),
    Seccion("Bajo el agua", "B", 8, "Cm Bbm Ab Gb Cm Bbm Db Cdim", fuerza=(0.80, 0.94)),
    Seccion("La guarida", "Clímax", 8, "Cdim Cm Gb Db,Cm Cdim Ab Ebm Fm,G", fuerza=(1.0,)),
    Seccion("Se desenrosca", "Clímax", 8, "Cm Cm Db Db Cm Ab Gb G", fuerza=(1.0,)),
    Seccion("El barro se asienta", "B", 8, "Cm Ab Fm Db Cm Bbm Gb Db", fuerza=(0.86, 0.78)),
    Seccion("Unos ojos en lo oscuro", "Resolución", 4, "Cdim Cdim Cm Cm", fuerza=(0.78, 0.68)),
)

TEMA = {
    "La boca de la cueva": ("", "r/8 Gb4/6! F4/2", "Ab4/8 F4/8", "r/4 Eb4/4 C4/8"),
    "Barro": (
        "Gb4/5! F4/1 Gb4/4 Eb4/3 F4/3", "C4/10! r/6", "Gb4/5! F4/1 Gb4/4 Db5/3 Bb4/3", "Gb4/3 F4/2 Db4/3! C4/8",
        "Eb4/5! C4/1 Eb4/4 Gb4/3 F4/3", "Eb4/10! r/2 C4/2 Eb4/2", "Gb4/5! Ab4/1 Bb4/4 Ab4/3 Gb4/3", "F4/3 Eb4/2 Db4/3! C4/8"),
    "El rastro": (
        "C5/3! Eb5/2 r/2 G5/3! F5/2 Eb5/4", "Db5/3! F5/2 r/2 Ab5/3! Gb5/2 F5/4", "Bb5/2! Ab5/2 F5/3 r/2 Db5/3! Bb4/4", "C5/7! r/2 G4/2 C5/2 Eb5/3",
        "F5/3! Ab5/2 r/2 C6/3! Bb5/2 Ab5/4", "Gb5/3! Bb5/2 r/2 Db6/3! C6/1 Bb5/1 Gb5/4", "Ab5/2! F5/2 Db5/3 r/2 F5/3! Ab5/4", "Gb5/7! r/2 Eb5/2 C5/2 Gb4/3"),
    "Los nidos": (      # la nana de la serpiente (^ = resbala)
        "C5/6!^ Ab4/6^ F4/4^", "Ab4/6!^ F4/6 r/4", "C5/6!^ Db5/3^ C5/3^ Ab4/4^", "F4/10! r/6",
        "Db5/6!^ Bb4/6^ F4/4^", "Bb4/6!^ Gb4/6 r/4", "C5/4!^ Eb5/4^ C5/4^ Ab4/4^", "Gb4/6!^ Eb4/4^ C4/4 r/2"),
    "La galería honda": ("G3/8! C4/8", "Eb4/12! Db4/4", "C4/8! Eb4/8", "Ab4/12! r/4", "Ab4/4! F4/4 C4/8", "r/4 F4/4 Ab4/4 Bb4/4", "F4/8! Ab4/4 Eb4/4", "Db4/10! r/6"),
    "Sube el agua": (
        "C4/4! Eb4/2 G4/2 r/4 C4/2 Eb4/2", "Db4/4! F4/2 Ab4/2 r/4 Db4/2 F4/2", "Eb4/3! Gb4/3 Bb4/2 r/2 Eb4/2 Gb4/2 Bb4/2", "F4/3! Ab4/3 C5/2 r/2 F4/2 Ab4/2 C5/2",
        "Gb4/2! Bb4/2 Db5/2 Gb4/2 Bb4/2! Db5/2 Gb5/4", "Ab4/2! C5/2 Eb5/2 Ab4/2 C5/2! Eb5/2 Ab5/4",
        "Bb4/1! F5/1 Db5/1 Bb5/1 F5/1 Db5/1 Bb4/1! F5/1 Db5/1 Bb5/1 F5/1 Db5/1 F5/2! Bb5/2", "B4/1! D5/1 F5/1 B5/1 F5/1 D5/1 B4/1 D5/1 G5/4! r/4"),
    "Bajo el agua": (
        "r/2 G4/6! Eb4/4 C4/4", "r/2 F4/6! Db4/4 Bb3/4", "r/2 Eb4/4! C4/2 Eb4/4 Ab4/4", "Gb4/10! F4/2 Eb4/4",
        "r/2 C5/6! G4/4 Eb4/4", "r/2 Bb4/6! F4/4 Db4/4", "r/2 Ab4/4! F4/2 Db4/4 F4/4", "Eb4/4! Gb4/4 C5/4! r/4"),
    "La guarida": (
        "Gb4/3! F4/1 Gb4/4! Eb4/4 F4/4", "C4/4! G4/4! Eb4/2 C4/2 Eb4/4", "Gb4/3! F4/1 Gb4/1 Ab4/1 Bb4/4! Ab4/2 Bb4/2 Db5/2", "Ab4/3! F4/1 Db4/4 Eb4/2! Db4/2 C4/4",
        "Eb4/3! C4/1 Eb4/1 F4/1 Gb4/4! F4/2 Gb4/2 C5/2", "C5/4! Ab4/4! Eb4/2 Ab4/2 C5/4", "Bb4/3! Gb4/1 Bb4/1 C5/1 Db5/4! Bb4/2 Gb4/2 Eb4/2", "F4/2! Ab4/2 C5/4! B4/2! G4/2 D4/4"),
    "Se desenrosca": (      # la espiral: 5 + 4 + 7
        "C5/2! Db5/1 C5/2 Bb4/1! Eb5/3 C5/1! G4/3 C5/3", "Eb5/2! F5/1 Eb5/2 Db5/1! G5/3 Eb5/1! C5/3 Eb5/3", "F5/2! Gb5/1 F5/2 Eb5/1! Ab5/3 F5/1! Db5/3 F5/3", "Ab5/2! Gb5/1 F5/2 Eb5/1! Db5/3 C5/1! Db5/3 Ab4/3",
        "G5/2! Eb5/1 C5/2 G4/1! C5/3 Eb5/1! G5/3 C6/3", "C6/2! Ab5/1 Eb5/2 C5/1! Eb5/3 Ab5/1! C6/3 Eb6/3", "Db6/2! Bb5/1 Gb5/2 Db5/1! Gb5/3 Bb5/1! Db6/3 Gb5/3", "B5/2! G5/1 D5/2 B4/1! D5/2 F5/2 B5/4! r/2"),
    "El barro se asienta": ("C4/8! Eb4/4 G4/4", "C5/6! Bb4/2 Ab4/8", "F4/6 Ab4/2 C5/8!", "Ab4/4 F4/4 Db4/8", "Eb4/4! G4/4 C4/8", "Db4/4 F4/4 Bb4/8!", "Bb4/6! Gb4/2 Db4/8", "F4/4 Db4/4! r/8"),
    "Unos ojos en lo oscuro": ("Gb4/6! F4/2 Gb4/8", "r/6 Eb4/5 F4/5", "C4/12! r/4", "r/4 Bb3/4 C4/8"),      # el motivo, partido en pedazos
}
SEGUNDO = {      # el segundo serpentón: sostiene o contesta abajo
    "Barro": ("C4/10! r/6", "r/10 G3/3 Bb3/3", "Db4/10! r/6", "Bb3/5 Ab3/3 G3/8", "C4/10! r/6", "r/10 Ab3/3 C4/3", "Bb3/10! r/6", "Ab3/5 F3/3 G3/8"),
    "La guarida": ("C4/6! C4/4 C4/6", "G3/8! C4/8", "Db4/6! Gb4/10", "F4/8 G3/8", "C4/6! C4/4 Eb4/6", "Eb4/8! C4/8", "Gb4/6! Gb4/10", "Ab3/8! D4/8"),
    "Se desenrosca": ("C4/5! Eb4/4 G4/7", "G4/5! Eb4/4 C4/7", "Db4/5! F4/4 Ab4/7", "F4/5! Db4/4 F4/7", "C4/5! G4/4 Eb4/7", "Eb4/5! Ab4/4 C4/7", "Db4/5! Gb4/4 Bb4/7", "B3/5! D4/4 G4/5! r/2"),
    "Bajo el agua": ("", "", "", "", "Eb4/16", "Db4/16", "F4/16", "C4/12 r/4")}
ECOS = {      # las piedras contestan al serpentón desde lejos
    "Barro": ("", "r/11 Gb5/1 F5/1 Gb5/3", "", "", "", "r/11 C6/1 Bb5/1 C6/3", "", "r/8 G5/3 F5/3 Eb5/2"),
    "La galería honda": ("", "r/12 G5/4", "", "r/13 Eb6/3", "", "r/2 C6/2 r/12", "", "r/11 Ab5/2 F5/3"),
    "El barro se asienta": ("", "", "r/10 F5/3 C6/3", "", "r/8 G5/2 Eb5/2 C5/4", "", "", "r/9 Ab5/2 F5/2 Db5/3"),
    "Unos ojos en lo oscuro": ("", "Gb5/2 r/14", "r/13 G5/3", "r/12 Eb5/4")}

BAJO = {
    "La boca de la cueva": ("R! - - - - - - - - - - - r r r r", "R! - - - - - - - - - r r r r r r", "R! - - - - - - - - - - - r r r r", "R! - - - - - - r r r R^ - - b2 - R"),
    "Barro": ("R! - - - r R - - - r R+12!^ - - 5 - -", "R! - - - - - r R - - - r r r b2^ R", "R! - - - r R - - - r 5!^ - - R - -", "R! - - r r R - - R! - - - r r 3 b2",
              "R! - - - r R - - - r R+12!^ - - 7 - 5", "R! - - - - - r R - - r r 3^ - 5 -", "R! - - 5^ r R - - - r 3 - - 5 - -", "R! - - r r 5 - R R! - r R r R+12^ - R"),
    "El rastro": ("R! r R r r r 5 R! r R r 5 r R r r", "R! r R r r r 5 R! r R r 3 r 5 r r", "R! r R r 5 r r R! r r 3 r 5 r R r", "R! - - - - r r R r R r r 5 r 7 r",
                  "R! r R r r r 5 R! r R r 5 r R+12 r r", "R! r R r r 5 r R! r R r 3 r 5 r 3", "R! r 5 r 3 r R R! r r 5 r 3 r R r", "R! - - - - r r R+12!^ - 5^ - 3^ - R - r"),
    "Los nidos": ("R! - - - - - r r r r r r 5 - - r", "R! - - - - - 5 - - - r r r r r r", "R! - - - - - r r r r r r 3 - 5 -", "R! - - - - - - - r r R^ - 5 - - r"),
    "La galería honda": ("R! - - - - - - - - - - - - - - r", "R! - - - - - - - - - - - 5^ - R -", "R! - - - - - - - - - - - - - - r", "R! - - - - - - - 5 - - - 3^ - - -"),
    "Sube el agua": ("R! - - - r r r r R - - - r r r r", "R! - - r r R - - r r R - - r r r", "R! - r R - r R - R! - r R - r R -", "R! r R r R r R r R! r R r R r R r",
                     "R! r R r 5 r R r R! r 5 r R r R+12 r", "R! r R R r R 5 r R! r R R r R 5 R", "R! R R 5 R R R 5 R! R R 5 R R R+12 5", "R! R R R R R R R R! R R R r r r r"),
    "Bajo el agua": ("R! - - - - - - r r r r r r r r r", "R! - - - - - - r r R - - - - r r", "R! - - - - - - - - - r r r r r r", "R! - - - - - - r r R - - 5 - - r"),
    "La guarida": ("R! - - R+12 r R - r R! R r R r 5 3 b2", "R! - r R r R+12 r 5 R! - - r R r b2 R", "R! - - R+12 r R - r R! R r R r 5 3 5", "R! - 5 R r R+12 r 5 R! - - r R b2 3 5",
                   "R! - - R+12 r R - r R! R r R 5 7 5 3", "R! - r R r R+12 r 5 R! - 3 r 5 r 3 R", "R! - - R+12 r 5 - r R! 3 r 5 r 7 5 3", "R! R R+12 R r R 3 5 R! R R+12 R 3 5 7 R+12"),
    "Se desenrosca": ("R! - R r r R! r R r R! - R r R+12 r 5", "R! - R r r R! r R r 5! - 3 r R r b2", "R! - R r r R! r R r R! - R r R+12 r 5", "R! - R r r 5! r 3 r R! - 5 r 3 r R",
                      "R! R R+12 r R R! r R r R! R+12 R r 5 3 b2", "R! R R+12 r R R! r R r R! R+12 R r 5 3 5", "R! R R+12 r R 5! r 3 r R! R+12 5 r 3 R 5", "R! R R+12 r R 3! r 5 r R! R R! R R+12! r r"),
    "El barro se asienta": ("R! - - - - - - - r r r r r r r r", "R! - - - - - - - - - r r 5^ - R -", "R! - - - - - - - r r r r 3 - - r", "R! - - - - - - - - - - - r r r r"),
    "Unos ojos en lo oscuro": ("R! - - - - - - - - - - - r r r r", "R! - - - - - - - r r r r r r r r", "R! - - - - - - - - - - - r r r r", "R! - - - - - - - - - r r r r r r"),
}
TROMPA = {      # el tubo de barro: un zumbido fijo que respira; es el pulso de casi toda la canción al explorar
    "La boca de la cueva": ("R! - - - - - - - - - - - r r r r", "", "R! - - - - - - - - - - - r r r r", "R! - - - - - - r r r r r r r r r"),
    "Barro": ("R! - - - - R - - - - R! - - R - -", "R! - - - - - - R - - - - R - - -", "R! - - - - R - - - - R! - - R - r", "R! - - - - R - - R! - - - - - - r"),
    "El rastro": ("R! - R - R - - R! - R - R - R - -", "R! - R - R - - R! - R - R - - R r"),
    "La galería honda": ("R! - - - - - - - - - - - - - - -", "R! - - - - - - - - - - - - - - r"),
    "Bajo el agua": ("R! - - - - - - - - - - - - - - r",),
    "La guarida": ("R! - R R - R - - R! - R - R - R -", "R! - R - - R - R R! - - R - R - -"),
    "El barro se asienta": ("R! - - - - R - - - - R - - - - -", "R! - - - - - - R - - - - - - - r"),
    "Unos ojos en lo oscuro": ("R! - - - - - - - - - - - - - r r", "", "R! - - - - - - - - - - - r r r r", ""),
}
RUGIDO = {      # la serpiente contesta: gruñe donde el tema respira
    "La boca de la cueva": lambda i: [(2, 10, "R", 1)] if i in (0, 2) else [],
    "Unos ojos en lo oscuro": lambda i: [(4, 10, "R", 1)] if i in (1, 3) else [],
    "Barro": lambda i: {1: [(10, 5, "R", 4)], 3: [(12, 4, "5-12", 1)], 5: [(10, 4, "R", 4)], 7: [(10, 6, "R", 1)]}.get(i, []),
    "El rastro": lambda i: [(9, 5, "R", 3)] if i in (3, 7) else [(5, 2, "R", 3)],
    "Los nidos": lambda i: [(8, 7, "R", 1)] if i in (3, 7) else [],
    "La galería honda": lambda i: [(0, 14, "R", 1)] if i % 2 == 0 else [(8, 7, "5-12", 1)],
    "La guarida": lambda i: [(6, 3, "R!", 2), (12, 4, "5-12", 2)] if i % 2 == 0 else [(4, 4, "R!", 1), (10, 6, "R", 2)],
    "Se desenrosca": lambda i: [(0, 2, "R!", 3), (5, 3, "R", 2), (9, 6, "5-12" if i % 2 else "R", 1)],
    "El barro se asienta": lambda i: [(4, 10, "R", 1)] if i in (3, 7) else [],
}
VOZ = {      # la voz de la tenia, ya en su casa: más grave que en el bosque
    "La guarida": ("r r r r r r r r r r R!^ - 3^ - 5^ R", "R!^ - - 5^ - - 3^ - R - r r r r r r", "r r r r r r r r r r 5!^ - R+12^ - 7^ 5", "r r r r R!^ - b2^ R r r r r R!^ - 5^ R"),
    "Se desenrosca": ("R!^ - 5^ - - 3^ - R - r r r r r r r", "r r r r r r r r r R!^ - 3^ - 5^ - R+12", "R!^ - 5^ - - 3^ - R - r r r r r r r", "r r r r r R!^ - b2^ - R^ - 5^ - - 3 -"),
}


def _fuelle(nt):
    """Cómo mueve la boca quien sopla el tubo: las notas largas laten; las cortas van de «u» a «o»."""
    if nt.largo >= 8:
        return dict(de=0.0, a=1.3, late=round(nt.largo / 2.5))
    return (dict(de=0.0, a=1.0), dict(de=1.2, a=0.2), dict(de=0.3, a=1.8))[nt.i % 3]


PIEDRAS = {      # el litófono que acompaña: cada figura cojea de una manera distinta
    "Barro": lambda i: [(s, 1, (v,), 0.62 if s in (0, 5, 10) else 0.46) for s, v in (((0, 0), (5, 1), (10, 2), (13, 1)), ((0, 0), (3, 2), (7, 1), (9, 2)), ((0, 1), (5, 2), (8, 0), (10, 2)), ((3, 1), (5, 0), (11, 2), (14, 1)))[i % 4]],
    "Los nidos": lambda i: [(s, 1, (v,), 0.55 if s % 6 == 0 else 0.42) for s, v in (((0, 0), (3, 2), (6, 1), (9, 2), (12, 0), (14, 2)), ((0, 1), (3, 2), (6, 0), (12, 2)), ((2, 2), (6, 1), (9, 0), (12, 2), (13, 1)), ((0, 0), (6, 2), (9, 1), (11, 2)))[i % 4]],
    "Bajo el agua": lambda i: [(s, 1, (v,), 0.5) for s, v in (((0, 0), (7, 2)), ((3, 1), (9, 0)), ((0, 2), (5, 1), (10, 0)), ((7, 2), (12, 1)))[i % 4]],
    "La guarida": lambda i: [(s, 1, (v,), 0.66 if s in (0, 8) else 0.5) for s, v in zip((0, 3, 5, 8, 9, 11, 13, 15), (0, 1, 2, 0, 2, 1, 2, 1) if i % 2 == 0 else (0, 2, 1, 1, 0, 2, 0, 2))],
    "Se desenrosca": lambda i: [(s, 1, (v,), 0.68 if s in (0, 5, 9) else 0.5) for s, v in zip((0, 2, 3, 5, 7, 9, 11, 13, 15), (0, 2, 1, 0, 2, 1, 2, 0, 2) if i % 2 == 0 else (2, 1, 0, 2, 0, 1, 0, 2, 1))],
}
PAD = {s: None for s in ("La boca de la cueva", "Barro", "Los nidos", "La galería honda", "Bajo el agua", "El barro se asienta", "Unos ojos en lo oscuro")}
TUBOS = {      # el órgano de tubos del Estómago, muy al fondo de la cueva
    "Sube el agua": lambda i: [(0, 15 if i < 7 else 11, None, 0.5 + 0.05 * i)],
    "La guarida": lambda i: [(0, 5.5, None, 0.75), (6, 9.5, None, 0.7)] if i % 2 == 0 else [(0, 7.5, None, 0.75), (8, 7.5, None, 0.7)],
    "Se desenrosca": lambda i: [(0, 4.5, None, 0.78), (5, 3.5, None, 0.7), (9, 6.5, None, 0.74)] if i < 7 else [(0, 4.5, None, 0.8), (5, 3.5, None, 0.75), (9, 4.5, None, 0.8)],
}


def _marea(c, valores, monto, cada=2):
    f, n = c.curva(valores), c.total / cada
    return lambda x: f(x) + monto * (0.5 - 0.5 * np.cos(2 * np.pi * n * x))


def _fondo(c):
    n = c.p.n
    c.continua("cueva", id_.cueva(n, 5, c.total // 4))
    agua = im.corriente(n, 33, 60, 140, 700, 6, 3, fondo_de_agua=0.35)
    sube = c.por_muestra({"La galería honda": (0.0, 0.12), "Sube el agua": (0.12, 1.0), "Bajo el agua": (1.0, 0.55), "La guarida": 0.25, "Se desenrosca": 0.25, "El barro se asienta": (0.4, 0.05)})
    c.continua("agua", (agua.T * sube).T)


def _lejos(c):
    """Lo que hay en las otras galerías: goteras sin ritmo, el cuerpo que pasa, un siseo."""
    rng = np.random.default_rng(7)
    for cc in range(c.total):
        if c.seccion(cc) in ("Bajo el agua",):
            continue
        for s in np.sort(rng.uniform(0, 16, 2 if c.seccion(cc) in ("La boca de la cueva", "La galería honda", "Unos ojos en lo oscuro") else 1)):
            c.evento("goteras", id_.gotera(round(float(rng.uniform(0.4, 0.8)), 2), int(rng.integers(0, 12))), cc * 16 + float(s), 1.0, float(rng.uniform(-0.9, 0.9)))
    for sec, cc, paso, dura, g, v in (("La boca de la cueva", 0, 4, 3.0, 0.7, 0), ("El rastro", 3, 9, 1.6, 0.6, 1), ("La galería honda", 1, 0, 3.4, 1.0, 0), ("La galería honda", 5, 0, 3.4, 1.0, 1), ("Bajo el agua", 3, 0, 3.0, 0.6, 2),
                                      ("El barro se asienta", 3, 8, 2.8, 0.7, 3), ("Unos ojos en lo oscuro", 2, 0, 3.0, 0.6, 2)):
        c.evento("reptar", id_.reptar(dura, 0.8, v), c.compases_de(sec, (cc,))[0] * 16 + paso, g)
    for sec, cc, paso, dura, g, pan in (("La boca de la cueva", 3, 6, 1.0, 0.6, 0.7), ("El rastro", 7, 8, 0.9, 0.6, -0.6), ("Los nidos", 3, 10, 0.9, 0.7, 0.5), ("La galería honda", 7, 9, 1.2, 0.8, -0.7), ("Unos ojos en lo oscuro", 1, 0, 0.8, 0.8, 0.0),
                                        ("Unos ojos en lo oscuro", 3, 8, 1.2, 1.0, 0.0)):
        c.evento("reptar", id_.siseo(dura, 0.6, cc % 3, False), c.compases_de(sec, (cc,))[0] * 16 + paso, 0.6 * g, pan)


def _crias(c):
    """Los nidos: crías que se llaman unas a otras, cada una desde su huevo; cuando la nana termina se callan."""
    rng = np.random.default_rng(11)
    for sec, cada in (("El rastro", 0.4), ("Los nidos", 2.6), ("El barro se asienta", 0.5)):
        for cc in c.compases_de(sec):
            for _ in range(rng.poisson(cada)):
                c.evento("crías", id_.cria(round(float(rng.uniform(0.4, 0.75)), 2), int(rng.integers(0, 10))), cc * 16 + float(rng.uniform(0, 15)), 1.0, float(rng.uniform(-0.95, 0.95)))


def _cada_vez_mas(grande=False):
    """La inundación en los tambores: 4, 5, 6, 8, 10, 12, 16 y 24 golpes por compás."""
    cuantos = (4, 5, 6, 8, 10, 12, 16, 24)
    return tuple("".join(("X" if j == 0 or j == n // 2 else "x") if not grande else ("X" if j in (0, n // 2) else ".") for j in range(n))[:n if k < 7 else 18] + ("." * 6 if k == 7 else "")
                 for k, n in enumerate(cuantos))


GRUESO = Mundo(
    nombre="Digestivo_IntestinoGrueso", base="", bpm=130, tonica=0, escala=frozenset(ESCALA), titulo="Las cavernas de la serpiente",
    idea="la guarida: barro, piedra y agua que sube, a paso de plomo", forma=FORMA, tema=TEMA,
    protagonistas=(
        Frase("serpentón", "serpentón", vm.viento("serpenton", vel=0.88, jugadores=2, humano=8.0),
              tema("La boca de la cueva", "Barro", "La galería honda", "Bajo el agua", "La guarida", "El barro se asienta", "Unos ojos en lo oscuro"), tema=True),
        Voz("piedra sola", "litófono", lambda nt, d, v: id_.piedra(nt.midi, v, nt.i % 4), tema("El rastro", "Sube el agua"), vel=0.86, tema=True, humano=4.0),
        Linea("serpiente sola", "voz de la tenia", lambda c: id_.sint_serpiente(c.p, _marea(c, {"Los nidos": (0.45, 0.6)}, 0.15), 260.0, 1500.0, dist=1.5, siseo=0.05), tema("Los nidos"), puerta=0.97, tema=True),
        Linea("ácido solo", "ácido", lambda c: im.sint_corrosivo(c.p, _marea(c, {"Se desenrosca": (0.55, 0.85)}, 0.15), 260.0, 3000.0, q=6.0, dist=2.4, caida=0.15, garganta=0.55, abajo_octava=0.18), tema("Se desenrosca"), puerta=0.8, tema=True),
        Voz("piedra que dobla", "litófono", lambda nt, d, v: id_.piedra(nt.midi, v, nt.i % 4), lambda c: [nt for nt in tema("Se desenrosca")(c) if nt.acento] + tema("La guarida", octava=1)(c), vel=0.82),
        Frase("segundo serpentón", "serpentón", vm.viento("serpenton", vel=0.8, jugadores=1, humano=9.0), escrito(SEGUNDO)),
        Voz("eco de piedra", "litófono", lambda nt, d, v: id_.piedra(nt.midi, v, nt.i % 4), escrito(ECOS), vel=0.72),
        Linea("bajo de barro", "bajo de barro",
              lambda c: im.sint_corrosivo(c.p, _marea(c, {"La boca de la cueva": 0.05, "Barro": (0.22, 0.34), "El rastro": 0.30, "Los nidos": 0.08, "La galería honda": (0.05, 0.18), "Sube el agua": (0.2, 0.75), "Bajo el agua": (0.02, 0.10),
                                                          "La guarida": 0.55, "Se desenrosca": (0.55, 0.72), "El barro se asienta": (0.25, 0.08), "Unos ojos en lo oscuro": 0.05}, 0.16),
                                          95.0, 1500.0, q=5.0, dist=2.6, caida=0.22, garganta=0.42, abajo_octava=0.30), relativa(BAJO, 31, ESCALA), puerta=0.9),
        Linea("sub", "sub", lambda c: im.sint_sub_redondo, relativa(BAJO, 31, ESCALA), puerta=0.9),
    ),
    secundarios=(
        Voz("tubo de barro", "tubo de barro", lambda nt, d, v: id_.trompa_barro(nt.midi, d, v, nt.i % 3, **_fuelle(nt)), relativa(TROMPA, 36, ESCALA), vel=0.8, puerta=0.96),
        Acordes("piedras", "litófono", lambda nt, d, v: id_.piedra(nt.midi, v, nt.i % 4), PIEDRAS, entre=(55, 72), n=3, abre=0.4, humano=5.0),
        Acordes("aire de caverna", "colchón de caverna", lambda nt, d, v: id_.pad_caverna(nt.midi, d, v, nt.voz), PAD, entre=(43, 61), n=3, vel=0.7, abre=0.6),
        Acordes("órgano lejano", "órgano de tubos", lambda nt, d, v: vm.tubo_soplado(nt.midi, d, v, nt.voz), TUBOS, entre=(46, 63), n=3, abre=0.5),
        Linea("rugido", "rugido", lambda c: im.sint_rugido(c.p, 190.0, 760.0, 2.6), relativa(RUGIDO, 36, ESCALA), puerta=0.92),
        Linea("tenia", "voz de la tenia", lambda c: id_.sint_serpiente(c.p, _marea(c, {"La guarida": 0.6, "Se desenrosca": 0.8}, 0.2), 170.0, 1700.0), relativa(VOZ, 48, ESCALA), puerta=0.95),
    ),
    percusion=(
        Golpes("tambor de cueva", "tambor de cueva", lambda v, k: id_.tambor_cueva(29, v, k % 4), {
            "La boca de la cueva": ("X...............", "", "X...............", "X.........x....."),
            "Barro": ("X....X....X.....", "X......X........", "X....X....X..x..", "X....x..X.......", "X....X....X.....", "X......X......x.", "X..X.X....X.....", "X....x..X..X.X.."),
            "El rastro": ("X......X........", "X......X.....x..", "X......X........", "X......X..x..x..", "X......X....X...", "X...x..X........", "X......X..X.....", "X......X..x.x.xx"),
            "Los nidos": ("X...............", "......x.........", "X...............", "......x.....x...", "X...............", "......x.........", "X.....x.........", "X.....x.....X..."),
            "La galería honda": ("X...............", "", "X...............", "........x.......", "X...............", "", "X.......x.......", "X.........x.x.x."),
            "Sube el agua": ("X.......x.......", "X.......X.......", "X.......X.......", "X...X...X...X...", "X...X...X...X...", "X..X..X.X..X..X.", "X.X.X.X.X.X.X.X.", "XXXXXXXXX......."),
            "Bajo el agua": ("X...............", ".........x......", "X...............", ".........x......", "X...............", ".........x......", "X......x........", "X...X...X......."),
            "La guarida": ("X..X..X..X...X..", "X...X..X..X.X...", "X..X..X..X..X.X.", "X....X....X.X.X.", "X..X..X..X...X..", "X...X..X..X.X..X", "X..X..XX.X..X.X.", "X.X.X.X.X.XXX.XX"),
            "Se desenrosca": ("X....X...X...X..", "X....X...X.X.X..", "X....X...X...X.X", "X....X...X..XX..", "X.X..X.X.X...X..", "X.X..X.X.X.X.X..", "X....X...X.X.X.X", "X.X..X...X.XXX.."),
            "El barro se asienta": ("X....x..........", "X......x........", "X....x..........", "X...............", "X....x..........", "X......x........", "X...............", "X.........x....."),
            "Unos ojos en lo oscuro": ("X...............", "", "X...............", "")}, bombo=True),
        Golpes("roca", "roca", lambda v, k: id_.roca(v, k % 5), {
            "Barro": ("........X.......", "..........X.....", "........X.......", "...........X....", "........X....x..", "..........X.....", "........X.......", "..........X..x.x"),
            "El rastro": (".....x......X...", ".....x........X.", ".....x......X...", "............X..x", ".....x......X...", "..........X...x.", ".....x......X...", "....x.....X..X.."),
            ("La galería honda", 3): "............x...", ("La galería honda", 7): "............X...",
            "Sube el agua": ("........X.......", "........X.......", "........X.......", "....X.......X...", "....X.......X...", "....X.......X.X.", "....X...X...X...", "X...X...X......."),
            "La guarida": ("........X.......", "........X......x", "....x...X.......", "........X...x...", "........X.....x.", "........X.......", "....x...X....x..", "....X...X...X.X."),
            "Se desenrosca": ("......X......X..", "......X......X.x", "...x..X......X..", "......X...x..X..", "......X..x...X..", "......X......X.X", "...x..X......X..", "......X..X..X..."),
            ("El barro se asienta", 1): "..........x.....", ("El barro se asienta", 5): "..........x....."}, pan=0.08),
        Golpes("lodo", "lodo", lambda v, k: id_.lodo(v, k % 7), {
            "Barro": ("..x....x....x...", "...x....x....x..", "..x....x....x..x", "...x...x.....x..", "..x....x...x....", "...x....x...x.x.", "..x....x....x...", "...x...x..x...x."),
            "El rastro": ("...x......x..x..", "...x......x.....", "...x.x....x..x..", "....x.....x.....", "...x......x..x..", "..x...x...x.....", "...x......x..x..", "..x...x....x...."),
            ("Los nidos", 3): "..........x.....", ("Los nidos", 7): "..........x.x...", "La guarida": ("..x..x....x...x.", "..x...x....x....", "..x..x....x..x..", "...x...x....x.x."), "Se desenrosca": ("...x...x...x...x", "..x....x...x..x."),
            "El barro se asienta": ("..........x.....", "....x........x..", "..........x..x..", "......x.........", "..........x.....", "....x........x..", "........x.......", "......x...x.....")}, zigzag=0.35, humano=6.0),
        Golpes("piedritas", "piedra suelta", lambda v, k: corto(id_.piedra((84, 91, 87, 96)[k % 4], v, k % 4), 0.10), {
            "Barro": ("x....x....x..x..", "x..x...x.x..x...", "x....x....x..x.x", "x..x.x..x..x...."), "El rastro": ("x.x.x..x.x.x.x..", "x.x.x..x.x.x..x.", "x.x..x.x.x..x.x.", "x..x.x.x.x.x.x.x"),
            "Los nidos": ("x..x..x..x..x.x.", "x..x..x.....x...", "..x...x..x..xx..", "x..x..x..x.x...."), "Sube el agua": _cada_vez_mas(), "La guarida": ("x.xx.x.xx.x.xx.x", "x.x.xx.x.xx.x.xx", "xx.x.xx.x.xx.x.x", "x.xx.x.x.xx.x.xx"),
            "Se desenrosca": ("x.xx.xx.xx.x.xx.", "x.xx.xx.xx.xx.x.", "xxx..xx.xx.x.xx.", "x.xx.xxx.xx.xxxx"), "El barro se asienta": ("x....x....x.....", "x......x........", "..x....x....x...", "x...............")}, pan=-0.45, zigzag=0.2),
        Golpes("cascarón", "cascarón", lambda v, k: id_.huevo(v, k % 6), {
            "Los nidos": ("............X...", "...x............", "............X..x", ".........x......", "............X...", "...x........x...", "............X.x.", "......X..x..X...")}, pan=0.3, zigzag=0.25),
        Golpes("cadena", "cadena", lambda v, k: im.cadena(v, k % 6, 0.45), {
            "Barro": ("..............x.", "", "", "............x..."), "La galería honda": ("", "....x...........", "", ""), "La guarida": ("", "............x...", "", "....x..........."), "Se desenrosca": ("", ".............x..")}, pan=0.45),
        Golpes("barril", "tambor hueco", lambda v, k: corto(im.tambor_hueco(38 + 3 * (k % 3), v, k % 4), 0.3), {      # los barriles del Estómago, medio enterrados
            "El rastro": ("...........x....", ".........x.x....", "...........x....", ".........x......"), "La guarida": ("..............x.", "......x.......xx", "..............x.", ".......x....x..."), "Se desenrosca": ("...x...x.......x", "...x...x..x....x")}, pan=-0.3, zigzag=0.15),
        Golpes("gong", "gong", lambda v, k: id_.gong(36, v, k % 3, 4.5), {
            **{(s, 0): "X..............." for s in ("Barro", "La galería honda", "La guarida", "Se desenrosca", "El barro se asienta")}, ("La boca de la cueva", 2): "x...............", ("La galería honda", 4): "x...............",
            ("Se desenrosca", 4): "x...............", ("Unos ojos en lo oscuro", 0): "x..............."}),
    ),
    motivo=REPTAR,
    registro={"serpentón": (53, 74), "litófono": (55, 91), "voz de la tenia": (48, 77), "ácido": (60, 90), "bajo de barro": (31, 56), "sub": (31, 56), "tubo de barro": (36, 49), "colchón de caverna": (43, 61),
              "órgano de tubos": (46, 63), "rugido": (29, 52)},
    ambiente=(
        Textura("cueva y agua", _fondo),
        Textura("otras galerías", _lejos),
        Textura("crías", _crias),
        Golpes("pasos", "lodo", lambda v, k: id_.lodo(v, k % 7), {      # al explorar, los pasos del caballero en el barro llevan el compás
            "La boca de la cueva": ("", "....x.......x...", "..x.......x.....", "....x.....x....."), "Barro": ("x....x....x.....", "x......x........", "x....x....x..x..", "x....x..x......."), "El rastro": ("x......x........", "x......x.....x.."),
            "Los nidos": ("o...............", "......o.........", "o...........o...", "......o........."), "La galería honda": ("x...............", "........x......."), "La guarida": ("X..x..x..X...x..", "X...x..x..x.x..."), "Se desenrosca": ("X....x...x...x..",),
            "El barro se asienta": ("x....x....x.....", "x......x........", "x....x..........", "x.......x......."), "Unos ojos en lo oscuro": ("x....x..........", "", "x...............", "")}, zigzag=0.25, humano=8.0),
        Golpes("marea", "ola en la roca", lambda v, k: id_.remo(v, k % 6), {
            "Sube el agua": ("X...............", "X.......x.......", "X.......X.......", "X....X....X.....", "X...X...X...X...", "X...X...X...X...", "X.X.X.X.X.X.X.X.", "XXXXXXXXX......."), "Bajo el agua": ("X...............", "........x.......")}, zigzag=0.5),
        Voz("reptar lejano", "litófono", lambda nt, d, v: id_.piedra(nt.midi, v, nt.i % 4), REPTAR.en({"La boca de la cueva": (0,), "Bajo el agua": (7,)}, 67), vel=0.6),
    ),
    climax=(
        Golpes("mazos", "roca", lambda v, k: id_.roca(v, 5 + k % 4), {
            "Barro": ("............x...", "", "............x...", "......x........."), "El rastro": ("", "............x...", "", "......x.......x."), "La guarida": ("....X.......X...", "....X.......X.x.", "....X.....X.X...", "....X.X.....X.X."),
            "Se desenrosca": ("...X.......X....", "...X.......X...X", "...X..X....X....", "...X.....X.X..X.")}, zigzag=0.35),
        Golpes("tambores", "tambor de corteza", lambda v, k: id_.corteza(v, k % 5, "grave"), {
            "La boca de la cueva": ("X...............", "", "X.........x.....", "X.....x...x.x.xx"), "Unos ojos en lo oscuro": ("X....x..........", "", "X...............", "..........x....."),
            "Barro": ("..........X..X..", "....x...........", "..........X..X..", "..........X.X.X."), "El rastro": ("X.x.X..X.x.X.x..", "X.x.X..X.x.X..x."), "Los nidos": ("", "", "", "......x.....x..."), "La galería honda": ("", "..........x.x...", "", "..........x.x.xx"),
            "Sube el agua": _cada_vez_mas(True), "Bajo el agua": ("X......x........", "X........x......"), ("Bajo el agua", 7): "x.x.x.x.x.x.....", "La guarida": ("X.xX.xX.X.xX.xX.", "X.xX.xX.X.X.XxX.", "X.xX.xX.X.xX.xXx", "XxX.XxX.X.XXX.XX"),
            "Se desenrosca": ("X.xx.X.x.X.x.X.x", "X.xx.X.x.X.xxX.x", "Xx.x.Xx..X.x.X.x", "X.xx.X.xxX.xXXxX"), ("El barro se asienta", 7): "..........x.x.xx"}, zigzag=0.25),
        Golpes("siseos", "siseo", lambda v, k: id_.siseo(0.45, v, k % 3), {
            "La guarida": ("", "............X...", "", "....X.......X..."), "Se desenrosca": (".....X..........", ".....X.......X..", ".....X..........", ".........X....X."), "Los nidos": ("", "", "", "..........x....."), ("El rastro", 7): "........x......."}, zigzag=0.6),
        Transicion("Barro", "llegadas", lambda s: id_.siseo(s, 0.8, 1), 10.0, 0.3, golpe=lambda: [(golpe_grave(24, 1.6, 1), 0.45)]),
        Transicion("El rastro", "llegadas", lambda s: id_.reptar(s, 0.8, 1), 14.0, 0.4),
        Transicion("Los nidos", "llegadas", lambda s: id_.cascabel(s, 0.7, 1), 10.0, 0.25, golpe=lambda: [(id_.huevo(1.0, 3), 0.5)]),
        Transicion("La galería honda", "llegadas", lambda s: im.presion(s, 0.8, 1)[::-1] * np.float32(0.9), 8.0, 0.25, golpe=lambda: [(golpe_grave(24, 2.6, 2), 0.6)]),
        Transicion("Sube el agua", "llegadas", lambda s: id_.reptar(s, 0.8, 2), 12.0, 0.4, golpe=lambda: [(golpe_grave(24, 1.2, 3), 0.35)]),
        Transicion("Bajo el agua", "llegadas", lambda s: id_.remolino(s, 1.0, 4), 40.0, 0.5, antes=4.0, golpe=lambda: [(id_.zambullida(1.0, 6), 0.8), (golpe_grave(24, 2.4, 4), 0.55)]),
        Transicion("La guarida", "llegadas", lambda s: id_.cascabel(s, 1.0, 3, 14, 60), 28.0, 0.5, golpe=lambda: [(id_.roca(1.0, 3), 0.7), (golpe_grave(24, 2.4, 5), 0.55), (id_.gong(33, 1.0, 2, 4.0), 0.4)],
                   redoble=lambda v, k: id_.tambor_cueva(31 + k % 4, v, k % 4), patron=("x.......x...x...", "x...x...x.x.x.xx"), g_redoble=0.5),
        Transicion("Se desenrosca", "llegadas", lambda s: id_.siseo(s, 1.0, 2), 12.0, 0.45, golpe=lambda: [(golpe_grave(24, 1.8, 6), 0.45), (id_.roca(1.0, 1), 0.6)]),
        Transicion("El barro se asienta", "llegadas", lambda s: id_.reptar(s, 0.9, 0), 10.0, 0.4, golpe=lambda: [(golpe_grave(24, 2.8, 7), 0.55)]),
        Transicion("La boca de la cueva", "llegadas", lambda s: id_.siseo(s, 0.7, 0), 8.0, 0.18),
    ),
    mesa={
        # Melodía: en el registro grave, para que sobreviva bajo el agua
        "serpentón": Canal(M, 0.0, (150, 7000), ((330, 1.5, 0.9), (1500, 3.0, 0.8)), sala=-10, eco=-20, tema=True),
        "piedra sola": Canal(M, 0.0, (230, 12000), ((3000, 2.5, 0.7),), sala=-9, eco=-14, tema=True),
        "serpiente sola": Canal(M, -1.0, (170, 7000), ((1300, 2.0, 0.8),), sala=-9, eco=-16, tema=True),
        "ácido solo": Canal(M, 0.0, (230, 8500), ((2200, 1.5, 0.8),), sala=-14, eco=-20, tema=True),
        "piedra que dobla": Canal(M, -6.0, (420, 11000), pan=0.3, sala=-11, cede=2),
        "segundo serpentón": Canal(M, -6.0, (150, 4500), pan=-0.35, sala=-11, cede=3),
        "eco de piedra": Canal(M, -7.0, (420, 9000), pan=0.55, sala=-2, eco=-8),
        # Armonía
        "tubo de barro": Canal(R, -4.5, (140, 3600), ((560, 1.5, 0.8),), pan=0.15, ancho=1.2, sala=-15, cede=5),
        "piedras": Canal(R, -6.0, (230, 11000), ((3000, 3.5, 0.7),), ancho=1.5, sala=-11, eco=-16, cede=3),
        "aire de caverna": Canal(R, -7.0, (140, 2600), ((420, -2.0, 0.8),), ancho=1.6, sala=-12, cede=5),
        "órgano lejano": Canal(R, -7.5, (150, 3000), ((900, -2.0, 0.8),), ancho=1.5, sala=-8, cede=5),
        # Bajo
        "bajo de barro": Canal(B, 0.0, (42, 2200), ((110, 1.5, 0.9), (420, -3.0, 0.8), (1100, 1.5, 0.8)), ancho=0.0, sala=None, bombeo=0.45, cede=6),
        "sub": Canal(B, -2.5, (30, 200), ancho=0.0, sala=None, bombeo=0.55),
        # Percusión
        "tambor de cueva": Canal(P, 2.0, (30, 4200), ((50, 1.5, 1.0), (280, -2.5, 0.9)), ancho=0.0, sala=-17, pico=15),
        "roca": Canal(P, -0.5, (130, 13000), ((220, 1.5, 1.0), (3200, 4.0, 0.7)), sala=-10, cede=3, pico=15),
        "lodo": Canal(P, -5.0, (110, 6500), ((380, 2.0, 0.8),), sala=-14, cede=4),
        "piedritas": Canal(P, -7.5, (900, 14000), ((5200, 3.0, 0.7),), sala=-12, eco=-20),
        "cascarón": Canal(P, -3.0, (170, 13000), ((3500, 2.0, 0.7),), sala=-12, cede=3, pico=15),
        "cadena": Canal(P, -8.0, (1700, 16500), sala=-9),
        "barril": Canal(P, -3.5, (80, 3500), sala=-14, cede=3),
        "gong": Canal(P, -1.5, (75, 11000), ((2400, 3.0, 0.7),), sala=-12, cede=4),
        # Combate
        "rugido": Canal(C, -3.0, (90, 3200), ((620, 2.0, 0.9),), pan=-0.3, sala=-14, bombeo=0.25, cede=5),
        "tenia": Canal(C, -3.5, (130, 6000), ((1100, 2.0, 0.8),), pan=0.35, sala=-14, eco=-18, cede=4),
        "mazos": Canal(C, -1.5, (140, 11000), sala=-12, cede=3, pico=15),
        "tambores": Canal(C, 0.0, (55, 3200), ((95, 1.5, 0.9), (330, -2.0, 0.8)), sala=-14, pico=15),
        "siseos": Canal(C, -6.5, (2300, 13000), sala=-12),
        "llegadas": Canal(C, -0.5, (28, 11000), ((300, -2.0, 0.8),), sala=-11, cruza=True, pico=15),
        # Ambiente
        "cueva": Canal(A, -10.0, (170, 3000), ancho=1.4, sala=-18, cede=4),
        "agua": Canal(A, -7.0, (140, 3500), ancho=1.4, sala=-20, cede=5),
        "goteras": Canal(A, -7.0, (500, 9000), sala=0, eco=-8),
        "reptar": Canal(A, -5.0, (90, 7000), ancho=1.2, sala=-6, cede=3),
        "crías": Canal(A, -9.0, (900, 9000), sala=-4),
        "pasos": Canal(A, -5.5, (90, 4500), ((380, 2.0, 0.8),), sala=-9, cede=3),
        "marea": Canal(A, -5.0, (110, 6500), sala=-10, cede=3),
        "reptar lejano": Canal(A, -8.0, (420, 7000), pan=-0.5, sala=0),
    },
    espacio=Espacio(
        salas={A: (4.8, 4200), R: (3.0, 4200), M: (2.8, 5200), B: (0.4, 1200), P: (1.8, 5500), C: (2.0, 5000)},
        resonancias=((311, 0.55, 2), (466, 0.5, 2), (622, 0.4, 2)), eco=5, bombeo=0.16),
    filtros={R: ({**{s.nombre: 1.0 for s in FORMA}, "Sube el agua": (1.0, 0.42), "Bajo el agua": (0.30, 0.42)}, 320.0, 1.6), P: ({**{s.nombre: 1.0 for s in FORMA}, "Bajo el agua": (0.22, 0.5)}, 260.0, 1.2),
             M: ({**{s.nombre: 1.0 for s in FORMA}, "Bajo el agua": (0.45, 0.62)}, 480.0, 1.1)},
)
