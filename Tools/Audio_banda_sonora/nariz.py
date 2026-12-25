"""
NARIZ: EL PASO DE LA VENTISCA (136 BPM, Re lidio). 80 compases, 2 min 21 s.

La idea es el estornudo: dos resoplidos, un «aah… aaah…» que resbala por semitonos, silencio, y todo sale volando. Nada marcha y nada es
épico: habanera que tropieza (3+1+2+2), trompeta con émbolo, clarinete y trombón que resbalan, y un fagot que gatea. Cuando sopla la
ráfaga toca cubrirse: la música se corta y solo queda el viento.
"""
import numpy as np

import instrumentos_digestivo as id_
import instrumentos_mundos as im
import instrumentos_respiratorio as ir
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Voz, escrito, fijo, relativa, segunda, tema
from generar_musica_adaptativa import SR, bombo, pluck_trance
from mesa_mundos import Espacio
from taller import arregla, canal, en, figura, fondo, gol, hondo, llega, octavas, solo, sucesos, turno

ESCALA = {2, 4, 6, 8, 9, 11, 1}


TIEMBLA = {"El paso": (0, 0, 2, 4), "La ventisca": (4, 0, 2, 0, 3, 0, 4, 2), "A gatas": (0, 2), "Aah… aaah…": (0, 1, 2, 2, 3, 4, 4, 8), "El último moco": (4, 2, 0, 0)}      # veces por tiempo


TURNOS = {      # con este frío no se mueven todos a la vez
    "Dos resoplidos": {"caja china": "1245678", "platillo": "1234578"}, "Cuesta resbalosa": {"bombo": "1345678", "palmadas": "24578", "caja china": "134678", "platillo": "2356"}, "La ventisca": {"palmadas": "2345678", "platillo": "134578"},
    "A cubierto": {"bombo": "13578", "caja china": "13467", "palmadas": "34678", "gotas": "257"}, "Aah… aaah…": {"bombo": "1345678", "caja china": "124678", "platillo": "34678"}, "¡Achís!": {"bombo": "1235678", "palmadas": "145678", "platillo": "2345678"},
    "A gatas": {"bombo": "13568", "caja china": "124678", "platillo": "34578", "gotas": "2357"}, "El gran resbalón": {"bombo": "1235678", "palmadas": "134678", "caja china": "1235678", "platillo": "134568"},
}


def tiritan(x, veces):
    """Las cuerdas tiritan de frío: tiemblan tantas veces por tiempo (0 = se aguantan). Antes del estornudo, cada vez más."""
    if not veces:
        return x
    e = 0.22 + 0.78 * np.abs(np.cos(np.pi * np.arange(len(x)) / SR * veces * 136 / 60)) ** 1.6
    return x * e[:, None].astype(np.float32)


RESOPLIDO = Motivo((0, 2, 6, 8), (1, 1, 2, 2), "5! 5! 6^ R+12")

FORMA = (
    Seccion("El paso", "Intro", 4, "D D E D", fuerza=(0.72, 0.9)),
    Seccion("Dos resoplidos", "A", 8, "D D D E D Bm E A", fuerza=(0.86, 0.92)),
    Seccion("Cuesta resbalosa", "A", 8, "D E D E F#m B E A", fuerza=(0.88, 0.95)),
    Seccion("La ventisca", "B", 8, "Bm E Bm E F#m C#m D E", fuerza=(0.78, 0.90)),
    Seccion("A cubierto", "B", 8, "Bm Bm F# F# G G E A", fuerza=(0.84, 0.92)),
    Seccion("Aah… aaah…", "A", 8, "D Ebdim E Fdim F#m G G#dim A", fuerza=(0.72, 1.0), pausa=(7, 8, 16)),
    Seccion("¡Achís!", "Clímax", 8, "D E D E G D E A", fuerza=(1.0,)),
    Seccion("A gatas", "B", 8, "Bm F# Bm F# G D E A", fuerza=(0.74, 0.86)),
    Seccion("Se vuelve a cargar", "A", 8, "D E A D D E C#m F#m", fuerza=(0.88, 0.98), pausa=(7, 14, 16)),
    Seccion("El gran resbalón", "Clímax", 8, "D D D E D Bm E A", fuerza=(1.0,)),
    Seccion("El último moco", "Resolución", 4, "D Bm E A", fuerza=(0.88, 0.74)),
)

TEMA = {
    "El paso": ("", "r/8 A4/1! r/1 A4/1! r/5", "r/8 B4/2^ C#5/2 r/4", "r/4 G#4/1 A4/1 r/2 A#4/2^ B4/2^ C5/2^ C#5/2"),
    "Dos resoplidos": (
        "A4/1! r/1 A4/1! r/3 B4/2^ C#5/2 r/2 G#4/1 A4/1 r/2", "A#4/2^ B4/2^ C5/2^ C#5/2 r/4 F#5/1!^ D4/3",
        "D5/1 C#5/1 D5/1 G#5/1! r/1 A5/1 E5/2 F#5/1 C#5/1 D5/1 G#4/1 A4/2 r/2", "E5/1 D#5/1 E5/1 B4/1 r/2 G#4/2! r/2 D4/2! r/4",
        "A4/1! r/1 A4/1! r/3 C#5/2^ D5/2 r/2 B4/1 C#5/1 r/2", "D5/2^ D#5/2^ E5/2^ F5/2 r/2 F#5/2! r/1 B5/1!^ B4/2",
        "B5/1 G#5/1 E5/1 B4/1 r/2 G#5/1 F#5/1 E5/2! r/2 D5/1 E5/1 G#4/2", "A4/3! C#5/1 E5/2 C#5/2 A4/2! r/6"),
    "Cuesta resbalosa": (      # sube tres pasos y se escurre
        "D3/2^ F#3/2^ A3/2^ D4/4! C#4/1 C4/1 B3/1 A#3/1 A3/2", "E3/2^ G#3/2^ B3/2^ E4/4! D#4/1 D4/1 C#4/1 C4/1 B3/2",
        "F#3/2^ A3/2^ D4/2^ F#4/5! E4/1^ D4/2 r/2", "G#3/2^ B3/2^ E4/2^ G#4/5! F#4/1^ E4/2 r/2",
        "A4/3! G#4/1 F#4/2 E4/2 F#4/4! r/2 C#4/2", "B3/2^ D#4/2^ F#4/2 B3/2 D#4/3! F#4/1 A4/2 F#4/2",
        "G#4/3! F#4/1 E4/2 D4/2 E4/2 B3/2 G#3/2 B3/2", "C#4/4! A3/2 r/2 E4/2!^ A2/4 r/2"),
    "La ventisca": (
        "F#5/6! E5/1 F#5/1 D5/4 B4/4", "E5/1 F#5/1 G#5/1 A5/1 B5/6! G#5/2 E5/4", "D6/6! C#6/1 D6/1 B5/4 F#5/4", "G#5/1 A5/1 B5/1 C#6/1 E6/6! B5/2 G#5/4",
        "C#6/4! A5/4 F#5/2 G#5/2 A5/4", "G#5/4! E5/4 C#5/2 B4/2 E5/4", "F#5/2 A5/2 D6/2 F#6/2! E6/2 D6/2 A5/2 F#5/2", "G#5/2 B5/2 E6/6! D6/2 B5/2 r/2"),
    "A cubierto": (
        "B3/1! r/1 D4/1 r/1 F#4/1! r/3 B3/1 r/1 C#4/1 r/1 D4/1! r/3", "r/8 F#5/1! r/1 E5/1 D5/1 C#5/1 r/3", "F#3/1! r/1 A#3/1 r/1 C#4/1! r/3 F#3/1 r/1 G#3/1 r/1 A#3/1! r/3", "r/8 C#5/1! r/1 B4/1 A#4/1 G#4/1 r/3",
        "G3/1! r/1 B3/1 r/1 D4/1! r/1 G4/1! r/1 F#4/1 r/1 E4/1 r/1 D4/1! r/3", "r/4 B4/1 D5/1 G5/2! r/2 F#5/1 D5/1 B4/2 r/2", "E3/1! r/1 G#3/1 r/1 B3/1 r/1 E4/1! r/1 D4/1 r/1 B3/1 r/1 G#3/1 r/1 E4/1! r/1", "A3/2! r/2 C#4/2! r/2 E4/2! r/6"),
    "Aah… aaah…": (      # cada compás, un semitono más arriba
        "A4/2^ A#4/2^ B4/2 r/2 A4/2^ A#4/2^ B4/2 r/2", "A4/2^ B4/2^ C5/2 r/2 Eb5/1! C5/1 A4/1 C5/1 Eb5/2 r/2", "B4/2^ C5/2^ C#5/2 r/2 B4/2^ C5/2^ C#5/2 r/2", "B4/2^ C#5/2^ D5/2 r/2 F5/1! D5/1 B4/1 D5/1 F5/2 r/2",
        "C#5/2^ D5/2^ D#5/2^ E5/2 F#5/2! r/2 C#5/2^ E5/2", "D5/2^ D#5/2^ E5/2^ F5/2^ G5/2! r/2 D5/2^ F#5/2", "E5/1 F5/1 F#5/1 G5/1 G#5/2! r/2 F5/1 F#5/1 G5/1 G#5/1 B5/2! r/2", "A5/1! r/1 A5/1 r/1 A5/1 r/1 A5/1 r/9"),
    "¡Achís!": (
        "r/2 D6/1! A5/1 F#5/1 D5/1 A4/1 D5/1 F#5/1 A5/1 D6/2! C#6/1 B5/1 A5/2", "G#5/1! B5/1 E6/2! B5/1 G#5/1 E5/1 r/1 E5/1 F#5/1 G#5/1 A5/1 B5/2! r/2", "A5/1! F#5/1 r/1 A5/1 D6/2! r/1 F#6/1 E6/1 D6/1 C#6/1 D6/1 A5/2! r/2", "B5/1! G#5/1 r/1 B5/1 E6/2! r/1 G#6/1 F#6/1 E6/1 D#6/1 E6/1 B5/2! r/2",
        "D6/2! B5/1 G5/1 D5/1 G5/1 B5/1 D6/1 E6/1 D6/1 B5/1 A5/1 G5/2! r/2", "F#6/2! D6/1 A5/1 F#5/1 A5/1 D6/1 F#6/1 E6/1 C#6/1 A5/1 C#6/1 D6/2! r/2", "E6/1! r/1 E6/1! r/1 D6/1! r/1 D6/1! r/1 B5/1! r/1 B5/1! r/1 G#5/1 B5/1 D6/1 E6/1", "C#6/2! A5/1 E5/1 A5/2! r/2 E6/1!^ A4/3 r/4"),
    "A gatas": (
        "B2/2! r/2 D3/2 r/2 F#3/3! E3/1 D3/2 r/2", "C#3/2! r/2 E3/2 r/2 A#3/3! G#3/1 F#3/2 r/2", "B3/3! A3/1 F#3/2 D3/2 B2/2 C#3/2 D3/2 r/2", "C#4/3! B3/1 A#3/2 F#3/2 C#3/2 D3/2 C#3/2 r/2",
        "D3/2! G3/2 B3/3! A3/1 G3/2 B3/2 D4/4!", "F#3/2! A3/2 D4/3! C#4/1 A3/2 F#3/2 D3/4", "G#3/1! r/1 B3/1 r/1 E4/1! r/1 D4/1 r/1 B3/1! r/1 G#3/1 r/1 E3/1 r/1 F#3/1 G#3/1", "A3/2! r/2 A3/1! r/3 A4/1!^ A2/3 r/4"),
    "Se vuelve a cargar": (
        "A4/1! r/1 A4/1! r/1 F#5/2! E5/2^ F#5/2 r/2 D5/1 E5/1 r/2", "E5/2^ F5/2^ F#5/2^ G#5/2 r/2 B5/1! r/1 G#5/1 E5/1 B4/2", "C#5/1 B4/1 C#5/1 E5/1! r/1 A5/1 G#5/2 E5/1 C#5/1 E5/1 B4/1 C#5/2 r/2", "D5/1 C#5/1 D5/1 F#5/1! r/2 A5/2! r/2 F#5/1 D5/1 A4/2 r/2",
        "A4/1! r/1 A4/1! r/1 A5/2! G#5/2^ A5/2 r/2 F#5/1 G#5/1 r/2", "G#5/2^ A5/2^ A#5/2^ B5/2 r/2 E6/1! r/1 B5/1 G#5/1 E5/2", "E5/1 C#5/1 E5/1 G#5/1! r/1 C#6/1 B5/1 G#5/1 E5/2! G#5/2 C#5/2 r/2", "F#5/2! A5/1 C#6/1 A5/2! F#5/2 G#5/1 A5/1 B5/1 C#6/1 D6/1 D#6/1 r/2"),
    "El gran resbalón": (
        "A5/1! r/1 A5/1! r/3 B5/2^ C#6/2 r/2 G#5/1 A5/1 r/2", "A#5/2^ B5/2^ C6/2^ C#6/2 r/2 D6/1! r/1 F#6/1!^ D5/3", "D6/1 C#6/1 D6/1 E6/1! r/1 F#6/1 D6/2 A5/1 B5/1 C#6/1 D6/1 E6/2! r/2", "E6/1 D#6/1 E6/1 B5/1 r/2 G#5/2! r/2 E5/1 G#5/1 B5/1 D6/1 E6/2!",
        "F#6/3! E6/1 D6/2 C#6/2 D6/2! A5/2 F#5/2 A5/2", "D6/3! C#6/1 B5/2 F#5/2 B5/2! D6/2 F#6/2 D6/2", "E6/1! D6/1 B5/1 G#5/1 E6/1! D6/1 B5/1 G#5/1 E6/1! D6/1 C#6/1 B5/1 G#5/1 B5/1 D6/1 E6/1", "A5/2! r/2 A5/1! A5/1 r/2 E6/2!^ E5/2 A5/2! r/2"),
    "El último moco": ("A4/1! r/1 A4/1! r/5 B4/2^ C#5/2 r/4", "r/6 F#4/2 D4/4 r/4", "G#4/1! r/1 G#4/1! r/5 A4/2^ A#4/2^ B4/2 r/2", "C#5/1! r/3 E4/1!^ A3/3 r/8"),
}
RISITAS = {      # el clarinete se ríe de cada resbalón
    "Cuesta resbalosa": ("r/12 A5/1 F#5/1 A5/1 r/1", "r/12 B5/1 G#5/1 B5/1 r/1", "r/12 D6/1 A5/1 F#5/1 r/1", "r/12 E6/1 B5/1 G#5/1 r/1", "r/8 A5/1 C#6/1 r/6", "r/14 D#6/1 F#6/1", "r/10 E6/1 D6/1 B5/1 G#5/1 r/2", "r/14 C#6/1 E6/1"),
    "A gatas": ("r/14 F#5/1 D5/1", "", "r/14 B5/1 F#5/1", "r/14 C#6/1 A#5/1", "", "r/12 A5/1 D6/1 F#6/1 r/1", "", "r/8 E5/1 A5/1 C#6/1 r/5"),
    "Dos resoplidos": ("r/14 D6/1 A5/1", "r/9 C#6/1 A5/1 r/5", "", "r/12 B5/1 G#5/1 E5/1 r/1", "r/14 F#6/1 D6/1", "", "", "r/10 A5/1 C#6/1 E6/1 r/3")}
BAJO_CONTRA = {      # el trombón empuja debajo en los puntos altos
    "¡Achís!": ("D3/2!^ A3/2 r/4 D4/2!^ D3/2 r/4", "E3/2!^ B3/2 r/4 E4/2!^ E3/2 r/4", "F#3/2!^ D4/2 r/4 A3/2!^ F#3/2 r/4", "G#3/2!^ E4/2 r/4 B3/2!^ G#3/2 r/4", "G3/4!^ D4/4 B3/4!^ G3/4", "A3/4!^ D4/4 F#4/4!^ D4/4", "E4/2! r/2 D4/2! r/2 B3/2! r/2 G#3/4!", "A3/4! r/4 C#4/2!^ A2/4 r/2"),
    "El gran resbalón": ("D3/2^ F#3/2^ A3/2^ D4/6! r/4", "r/8 A3/2^ D4/2^ F#4/4!^", "D4/4 A3/4 F#3/4! A3/4", "G#3/2^ B3/2^ E4/4! D4/4 B3/4", "A3/4! F#3/4 D3/4! F#3/4", "B3/4! F#3/4 D4/4! B3/4", "G#3/4! E3/4 B3/4! D4/4", "C#4/2! r/2 C#4/2! r/2 A4/2!^ A2/4 r/2")}
RAFAGA = {      # el flautín, llevado por la ventisca
    "La ventisca": ("r/8 B5/1 C#6/1 D6/1 E6/1 F#6/2 B6/2", "r/10 E6/1 D6/1 C#6/1 B5/1 A5/1 G#5/1", "r/8 D6/1 E6/1 F#6/1 G#6/1 A6/2 D7/2", "r/10 G#6/1 F#6/1 E6/1 D6/1 C#6/1 B5/1", "F#6/8! C#6/8", "E6/8! G#6/8", "A6/6! F#6/2 D6/8", "E6/1 F#6/1 G#6/1 A6/1 B6/1 A6/1 G#6/1 F#6/1 E6/2 r/6"),
    "El último moco": ("", "r/4 D6/1 B5/1 F#5/1 r/9", "", "r/10 E6/1 A5/1 C#6/1 r/3")}

TUBA = {
    "El paso": ("", "R! - - - r r r r r r r r r r r r", "R! - - - r r r r r r r r r r r r", "R! - r 5 r r R r r r r r r r r r"),
    "Dos resoplidos": ("R! - r 5 R+12 r 5 r R! - r 5 3 r 2 r", "R! - r 5 R+12 r r r r r r r R r 5 r", "R! - r 3 5 r 3 r R! - r 5 R+12 r 5 r", "R! - r 5 3 r 2 r R! r r r 5 r 6 r",      # habanera
                       "R! r 5 r R+12 r r 5 R! r r r 3 r 5 r", "R! - - - 5 r r r R! r 3 r 5 r r r", "R+12! r 5 r 3 r R r r r R r 5 r 7 r", "R! r r r R! r r r R! r r r r r r r"),
    "Cuesta resbalosa": ("R! - - r r r 5 - - r r r 3 r 5 r", "R! r r r r r r r r r r r r r r r", "R! - - r r r 3 - - r r r R r r r", "R! r r r r r r r r r r r r r r r",      # tresillo, que patina
                         "R! r r 3 r r 5 r r R+12 r r 5 r 3 r", "R! - - - - r 5 - - - - r 3 r 2 r", "R! r R r r r 5 r R+12! r R+12 r r r 5 r", "R! r r r 5 r r r R! - - - r r r r"),
    "La ventisca": ("R! - r R - r R - r 5 - r 5 - 3 -", "R! - r R - r 5 - r R+12 - r 7 - 5 -", "R! r r r R r r r R! r R r 5 r 3 r", "R! - r 5 - r 3 - r 5 - r R+12 - r r", "R! - - - 5 - - - R! - r 3 - r 5 -", "R! - r R - r 3 - r 5 - r 3 - 2 -", "R! r 5 r R+12 r 5 r R! r 5 r 3 r 5 r", "R! r R r R! r R r R! r R r r r r r"),
    "A cubierto": ("R! r r r 5 r r r R! r r r r r r r", "R! r r r r r r r r r r r r r r r", "R! r r r 3 r r r R! r r r r r r r", "R! r r r r r r r r r r r r r r r", "R! r 5 r r r R r 3 r r r r r r r", "R! r r r r r 5 r r r r r r r r r", "R! r 3 r 5 r R+12 r R! r 3 r 5 r r r", "R! r r r 5! r r r R! r r r r r r r"),
    "Aah… aaah…": ("R! r r r R r r r R! r r r R r r r", "R! r r r R r r r R! r r r R r R r", "R! r R r R r R r R! r R r R r R r", "R! r R r R r R r R! r R r R R R r", "R! R r R R r R R R! r R R r R R r", "R! R r R R r R R R! r R R r R R R", "R! R R R R R R R R! R R R R R R R", "R! r R r R r R r r r r r r r r r"),
    "¡Achís!": ("R! r r r 5 r r r R! r r r 5 r r r", "R! r r r 5 r r r 3! r r r 5 r 3 r", "", "", "R! r r r 3 r r r 5! r r r 3 r 2 r", "R! r r r 5 r r 3 R! r r r 5 r 6 r", "", "R! r r r r r r r r r r r r r r r"),      # polca
    "A gatas": ("R! - r r r r r r r r r r 5 r r r", "R! - r r r r r r r r r r r r 5 r", "R! - r r r r 3 r r r r r r r r r", "R! - r r r r r r r r 5 r r r r r", "R! - r r 3 - r r 5 - r r r r r r", "R! - r r r r r r 3 - r r 2 - r r", "R! r r r 5 r r r R! r r r 5 r r r", "R! r r r R! r r r r r r r r r r r"),
    "Se vuelve a cargar": ("R! r r R r r r r 5 r r R r r r r", "R! r r R r r 5 r R+12! r r 5 r r r r", "R! r r 3 r r r r 5 r r 3 r r 2 r", "R! r r R r 5 r r R! r R r 3 r 5 r",      # charlestón
                           "R! r r R r r r r r r 5 r R+12 r 5 r", "R! r 3 r 5 r r 3 r r R r r r 5 r", "R! r r 5 r r R+12 r r 5 r r R r r r", "R! r R r 3! r 3 r 5! r 5 r r r r r"),
    "El gran resbalón": ("R! - r 5 R+12 r 5 r R! r 5 r R+12 r 5 r", "R! - r r r r r r r r r r r r r r", "R! r 5 r r R r 5 R! r 3 r 5 r R+12 r", "R! r r r r r r r r r r r r r r r",
                         "R+12! r 5 r 3 r 5 r R! r 3 r 5 r 7 r", "R! r r r r r r r r r r r r r r r", "", "R! r r r R! r r r r r r r r r r r"),
    "El último moco": ("R! - r 5 R+12 r r r r r r r r r r r", "R! - - - r r r r r r r r r r r r", "R! - r 3 5 r r r r r r r r r r r", "R! - - - r r r r r r 5 r r r r r"),
}
MOCO = {
    "Cuesta resbalosa": ("", "R!^ R+12 - r r r 7^ 5 - r r r 5^ R - r", "", "R! r r R!^ R+12 - r r 5^ R - r r r 3 r", "", "R!^ R+12 - - - - 5^ R - - - - 3^ R - -", "", "R! r r r R! r r r R+12!^ R - - r r r r"),
    ("La ventisca", 6): "R! - - - - - - - - - - - r r r r", ("La ventisca", 7): "R!^ - - - - - - - R+12 - - - r r r r",
    "Aah… aaah…": ("", "", "", "", "R! r r r R+12^ R r r R! r r r R+12^ R r r", "R! r r r R+12^ R r r R! r r r R+12^ R r r", "R! r R+12^ R R! r R+12^ R R! r R+12^ R R! r R+12^ R", "R! r R+12 r R! r R+12 r r r r r r r r r"),
    "¡Achís!": ("", "", "R!^ R+12 R r 5^ R r r R! r 5 r R+12^ 5 R r", "R! r r R+12^ R r 5 r R! r r R+12^ 7 5 3 2", "", "", "R!^ R+12 R r R!^ R+12 R r 3!^ 5 R r 3!^ 5 R+12 r", "R! r r r R+12!^ R r r 5! r r r r r r r"),
    "El gran resbalón": ("", "R! - - - r r R+12^ R - r r r r r r r", "", "R! r R+12^ R r r 7 r R! r 5^ R+12 5 3 2 R", "", "R!^ R+12 - - r 5^ 3 - R!^ R+12 - - 5 3 2 R", "R! r r r R+12!^ R r r R! r r r R+12!^ 5 3 2", "R! r r r R! r r r R+12!^ 5 3 R R! r r r"),
}

HABANERA = figura("*..**.*.*..**.*.", "*..**...*.......", "..*.*.*...*.*.*.", "*..**.*.........", "*..*..*.*..**.*.", "........*..**.*.", "..**..*...**..*.", "*...*...*.......", v=0.62)


def _copos(i):
    """La nieve: una celesta que cae despacio, distinta en cada compás."""
    caen = ((0, 3), (5, 2), (9, 1), (14, 0)), ((2, 2), (7, 1), (12, 3)), ((1, 3), (4, 2), (8, 3), (13, 1)), ((3, 1), (10, 2))
    return [(s, 2, (v,), 0.5) for s, v in caen[i % 4]]


NARIZ = Mundo(
    nombre="Respiratorio_Nariz", base="", bpm=136, tonica=2, escala=frozenset(ESCALA), titulo="El paso de la ventisca",
    idea="un paso de montaña donde todo resbala: se aguanta la respiración, se aguanta un poco más, y se estornuda", forma=FORMA, tema=TEMA,
    protagonistas=(
        Frase("sordina", "trompeta con émbolo", vm.viento("sordina", vel=0.86, jugadores=1, suelta=0.86), tema("Dos resoplidos", "Aah… aaah…"), tema=True),
        Frase("sordina", "trompeta con émbolo", vm.viento("sordina", vel=0.86, jugadores=1, suelta=0.86), tema("A cubierto", compases=(1, 3, 5)), tema=True),
        Frase("clarinete", "clarinete resbaloso", vm.viento("moco", vel=0.84, jugadores=1), tema("El paso", "La ventisca", "Se vuelve a cargar", "El último moco"), tema=True),
        Frase("trombón", "trombón baboso", vm.viento("baboso", vel=0.86, jugadores=2), tema("Cuesta resbalosa"), tema=True),
        Frase("fagot", "fagot", vm.viento("fagot", vel=0.84, jugadores=1, suelta=0.8), tema("A gatas"), tema=True),
        Frase("fagot", "fagot", vm.viento("fagot", vel=0.86, jugadores=1, suelta=0.8), tema("A cubierto", compases=(0, 2, 4, 6, 7)), tema=True),
        Frase("flautín", "flautín", vm.viento("flautin", vel=0.82, jugadores=1), tema("¡Achís!", "El gran resbalón"), tema=True),
        Frase("trompetas", "trompeta", vm.viento("trompeta", vel=0.88, jugadores=2, suelta=0.85), octavas(tema("¡Achís!", "El gran resbalón")), tema=False),
        Frase("risitas", "clarinete resbaloso", vm.viento("moco", vel=0.72, jugadores=1, suelta=0.7), escrito(RISITAS)),
        Frase("ráfaga", "flautín", vm.viento("flautin", vel=0.7, jugadores=1), escrito(RAFAGA)),
        Voz("tuba", "tuba", lambda nt, d, v: im.tuba(nt.midi, d, v), relativa(TUBA, 31, ESCALA), vel=0.82, puerta=0.8),
        Linea("moco", "bajo de moco", lambda c: ir.sint_moco(c.p, c.curva({"Cuesta resbalosa": (0.4, 0.7), "Aah… aaah…": (0.1, 1.0), "¡Achís!": 0.75, "El gran resbalón": (0.7, 0.95)}, 0.45)), relativa(MOCO, 31, ESCALA), puerta=0.9),
    ),
    secundarios=(
        Acordes("maderas", "clarinetes", lambda nt, d, v: im.clarinete(nt.midi, d, v), {
            "Dos resoplidos": HABANERA, "Cuesta resbalosa": figura("....*.....*...*.", "...*..*......*..", "....**......**..", "..*..*..*..*....", "...*....*..*..*.", "......*...*...*.", "..*.*.....*.*...", "*.......*.......", v=0.6), "A cubierto": figura("....*.......*...", "", "....*.......*.*.", "", v=0.6),
            "Aah… aaah…": figura("*---....*---....", "*---....*-*-....", "*-..*-..*-..*-..", "*-..*-..*-*-*-..", "*.*.*.*.*.*.*.*.", "*.*.*.*.*.*.*.*.", "****************", "*.*.*.*.", v=0.58),
            "A gatas": figura("....*..*........", "......*...*.....", "....*.......*.*.", "..*..*..........", "....*..*....*...", "....*.....*..*..", "*.*.*.*.*.*.....", "*...*...........", v=0.55), "Se vuelve a cargar": figura("..**....*.*.....", "....*.*.......**", "..*...*..*..*...", "*.*.....*.*.*...", "...**..*....**..", "..*..*....*..*..", "*..*.*..*..*.*..", "*.*.*.*.*.*.....", v=0.62), "El último moco": figura("*..*....*.......", "*.......", v=0.55)},
            entre=(55, 76), n=3, abre=0.5, humano=5.0),
        Acordes("cuerdas", "cuerdas que tiritan", lambda nt, d, v: tiritan(ir.cuerdas(nt.midi, d, v, nt.voz, 0.04, 0.14, 1.7), TIEMBLA[nt.seccion][nt.pos % len(TIEMBLA[nt.seccion])]), {"El paso": None, "La ventisca": None, "A gatas": figura("*---------------", "0-1-2-3-2-1-....", v=0.5), "Aah… aaah…": None, "El último moco": None},
                entre=(59, 81), n=4, vel=0.62, abre=0.35),
        Acordes("hielo", "copo", lambda nt, d, v: ir.copo(nt.midi, v, nt.i % 5), {      # carámbanos que tintinean
            "El paso": figura("0...1...2...3...", "", "3...2...1...0...", "0.1.2.3.........", v=0.5), "Dos resoplidos": en("48", figura("........3.2.1.0.", v=0.5)), "Cuesta resbalosa": en("2468", figura("....3..2..1..0..", "..0..1..2..3....", v=0.5)),
            "La ventisca": en("2478", figura("........0.2.1.3.", "3.1.2.0.........", "....0123....3210", "3210............", v=0.52)), "Aah… aaah…": figura("0...............", "......1.........", "............2...", "0.......3.......", "", "", "", "3210............", v=0.52),
            "A gatas": en("37", figura("......3.....1...", v=0.45)), "El último moco": figura("0..1..2..3......", "3..2..1..0......", v=0.46)}, entre=(74, 94), n=4, abre=0.6, humano=5.0),
        Acordes("remolino", "pluck", lambda nt, d, v: pluck_trance(nt.midi, d, 0.8) * v, {      # la electrónica de la Tráquea, hecha nieve que gira
            "La ventisca": en("13567", figura("0123210332101230", "1232103212301231", "3.2.1.0.1.2.3.2.", "0.1.2.3.2.1.0.1.", v=0.55)), "¡Achís!": en("1256", figura("0.12.32.0.23.12.", ".012.301.123.210", v=0.55)), "El gran resbalón": en("2468", figura("01.23.10.12.30.1", "0.123.0.3.210.12", v=0.55))}, entre=(64, 83), n=4, abre=0.6),
        Acordes("polca", "cuerdas cortas", lambda nt, d, v: ir.spiccato(nt.midi, v, nt.i % 3), {"¡Achís!": en("3478", figura("..*...*...*...*.", "..*...*...*.*.*.", v=0.66)), "El gran resbalón": en("1357", figura("..*...*...*..**.", "..*..**...*...*.", v=0.66)),
                                                                                                  "Dos resoplidos": figura("", "", "..0...1...2...1.", "..0...2.........", v=0.5)}, entre=(57, 76), n=3, abre=0.5, humano=4.0),
        Voz("segundo clarinete", "clarinetes", lambda nt, d, v: im.clarinete(nt.midi, d, v), segunda(tema("Se vuelve a cargar"), 3), vel=0.66),
        Frase("empujones", "trombón baboso", vm.viento("baboso", vel=0.88, jugadores=2), escrito(BAJO_CONTRA)),
        Acordes("golpes de metal", "trombones", lambda nt, d, v: im.trombon(nt.midi, d, v, 2), {
            "Dos resoplidos": figura("", "............*...", "", "..........*.*...", v=0.75), "La ventisca": en("1246", figura("*.....*...*.....", "*.....*.....*.*.", v=0.75)), "A cubierto": figura("*...............", "........*.......", "*...............", "........*...*...", v=0.8),
            "Aah… aaah…": figura("", "", "", "", "*.......*.......", "*.......*.......", "*...*...*...*...", "*.*.*.*.", v=0.75), "Cuesta resbalosa": figura("........*..*....", "......*.....*...", v=0.72),
            "A gatas": figura("", "", "", "............*...", v=0.6), "Se vuelve a cargar": figura("*..*......*.....", "......*..*..*...", v=0.76), "El gran resbalón": en("12478", figura("*..*..*...*.*...", "..........*...*.", "*..*..*..*..*...", "*.*...*.*.....*.", v=0.8))}, entre=(48, 65), n=3, abre=0.5),
    ),
    percusion=arregla((
        Golpes("bombo", "bombo", fijo(bombo("liquid")), {
            "El paso": gol("0000 0000 1000 1015"), "Dos resoplidos": gol("3500 3019 3510 1110 3505 3516 1019 1110"), "Cuesta resbalosa": gol("A405 A40a A005 14w1 A409 1450 h0h0 1110"), "La ventisca": gol("A4w1 A015 14w1 A4wa A401 A4w1 1411 hhh0"),
            "A cubierto": gol("1010 0000 1019 0050 3010 0500 1111 1110"), "Aah… aaah…": gol("1000 1010 1010 1111 1111 1111 hhhh hh00"), "¡Achís!": gol("1010 1015 1019 1510 1016 1051 1111 1110"), "A gatas": gol("1000 0005 1000 0090 1005 1010 1000 1100"),
            "Se vuelve a cargar": gol("3030 301a 3090 1b05 3005 2016 1305 hhh0"), "El gran resbalón": gol("3515 1d10 3519 1h11 3516 h111 1111 1dh1"), "El último moco": gol("3010 1000 3000 1000")}, bombo=True),
        Golpes("palmadas", "palmada húmeda", lambda v, k: ir.palmada_humeda(v, k % 5), {
            "Dos resoplidos": gol("0100 010g 0105 0110 0101 0b01 0100 0110"), "Cuesta resbalosa": gol("0101 0106 0105 0b01 0101 010h 0101 010n"), "La ventisca": gol("0101 0105 0b01 0101 010h 0101 0151 0101"), "A cubierto": gol("0000 0000 0001 0400 0101 0004 0101 4440"),
            "¡Achís!": gol("0101 010f 0040 0151 410h 0b04 2222 0110"), "A gatas": gol("0000 000a 0000 0000 0000 0000 0909 0000"), "Se vuelve a cargar": gol("0060 0106 0051 0h00 0100 010b 0040 0110"), "El gran resbalón": gol("0b01 010f 0101 44g1 0105 010h 4444 010I"),
            "El último moco": gol("0909 0000 0900 0000")}, zigzag=0.12, humano=3.0),
        Golpes("caja china", "caja china", lambda v, k: id_.palo(v, k % 4, (84, 79, 88, 84, 76)[k % 5]), {      # la habanera que tropieza
            "El paso": gol("0000 ba00 0000 babb"), "Dos resoplidos": gol("baba ba9c bab0 5900 baba cbba babl a900"), "Cuesta resbalosa": gol("b5k9 0b5k b50b 95k0 b5b5 05k9 a0a0 9900"), "A cubierto": gol("5555 000k 5a50 0k0b a5a5 00a0 aaaa 9990"),
            "Aah… aaah…": gol("9090 9099 9999 999a aaaa aaal 7777 7700"), "A gatas": gol("0a09 0a05 05a5 0909 0a05 0a09 a5a5 9900"), "Se vuelve a cargar": gol("0c0c b00b 0ca0 9c09 k0kb 0cb0 abab aaa0"), "El gran resbalón": gol("baba acba bala acac baca cbba aaaa ba9c"),
            "El último moco": gol("ba00 0000 b000 0000")}, pan=-0.35, zigzag=0.15),
        Golpes("platillo", "platillo", lambda v, k: im.plato_banda("cerrado", v, k % 4), {
            "Dos resoplidos": gol("5555 555c 5550 5055 5555 5c55 55c5 5550"), "Cuesta resbalosa": gol("5555 0000 5556 0000 9999 9a9a 5555 5500"), "La ventisca": gol("lmlm 0000 lmmm 5555 aaaa 0000 llll mmm0"), "Aah… aaah…": gol("0000 0000 5555 5555 aaaa aaaa 7777 aa00"),
            "¡Achís!": gol("0000 4B4B yyyy 44B4 0000 aaaa SSSS 4440"), "A gatas": gol("0090 0005 0500 0090 5050 0505 5555 0000"), "Se vuelve a cargar": gol("aaaa lama aala mama aaaa alam aaaa aaa0"), "El gran resbalón": gol("TBTB 0000 aaaa BBBB 0000 TTBB yyyy TB00")}, pan=0.3),
        Golpes("platillo agarrado", "platillo", lambda v, k: ir.plato_ahogado(v, k % 4), {
            ("Dos resoplidos", 1): "............X...", ("Dos resoplidos", 3): "..........X.....", ("Dos resoplidos", 7): "........X.......", ("Cuesta resbalosa", 7): "........X.......", "A cubierto": turno("X...............", "........X.......", fin="X...X...X......."),
            "¡Achís!": solo(8, c2="............X...", c4="............X...", c6="............X...", c7="X...X...X...X...", c8="X...X...X......."), ("A gatas", 7): "X...X...X.......", ("Se vuelve a cargar", 5): "........X.......",
            "El gran resbalón": solo(8, c2="..........X.....", c4="......X.........", c8="X...X...X...X..."), ("El último moco", 3): "....X..........."}, pan=0.12),
        Golpes("gotas", "gota espesa", lambda v, k: ir.goteo_moco(v, k % 6, (62, 66, 57, 69, 64, 54, 61)[k % 7]), {
            "Dos resoplidos": turno("..............x.", "........x.......", "......x.........", "............x.x."), "Cuesta resbalosa": turno("............x.x.", "..........x.x...", "......x.......x."), "A gatas": turno("..x.......x.....", "......x.......xx", "..x....x........"),
            "A cubierto": turno("..........x.....", ""), "El último moco": ("..........x.....", "x.......x.......", "......x.........", "..x.....x...x.xx"), "Se vuelve a cargar": turno("......x.......x.", ".......x....x...")}, zigzag=0.45),
    ), TURNOS),
    motivo=RESOPLIDO,
    registro={"trompeta con émbolo": (56, 90), "clarinete resbaloso": (50, 94), "trombón baboso": (38, 74), "fagot": (34, 70), "flautín": (62, 100), "trompeta": (50, 86), "tuba": (28, 55), "bajo de moco": (28, 60),
              "clarinetes": (50, 90), "cuerdas que tiritan": (50, 90), "pluck": (60, 90), "cuerdas cortas": (50, 82), "trombones": (40, 70), "copo": (70, 100)},
    ambiente=(
        fondo("ventisca", "ventisca", lambda c: ir.ventisca(c.p.n, 1, 9), 0.8),
        Acordes("copos", "copo", lambda nt, d, v: ir.copo(nt.midi, v, nt.i % 3), {s: _copos for s in ("El paso", "Dos resoplidos", "A cubierto", "A gatas", "Se vuelve a cargar", "El último moco")} | {"Cuesta resbalosa": figura("3..2..1..0......", "..3..2..1..0....", v=0.5)},
                entre=(74, 93), n=4, abre=0.7, humano=8.0),
        Golpes("pasos en la nieve", "nieve", lambda v, k: ir.resoplido(v, k % 6, 0.16), {      # al explorar, el pulso lo llevan los resoplidos
            "El paso": ("", "........x.x.....", "", "x.x.............")}, zigzag=0.3),
        Golpes("caja lejana", "caja china", lambda v, k: id_.palo(v, k % 4, (79, 84, 76)[k % 3]), {s: p for s, p in {
            "Dos resoplidos": gol("ba00 00ba b0a0 0b00 b900 0a0b ba0c 9990"), "Cuesta resbalosa": gol("90b9 b990 0b0a 9b09 b00b 9a90 90ba 9900"), "La ventisca": gol("b5k9 b505 95k9 b5ka b509 95k9 b555 aaa0"), "A cubierto": gol("9900 000a 9090 000a 99a0 0909 aa99 9990"),
            "¡Achís!": gol("5555 555c 55c5 5550 5c55 5555 9999 9990"), "A gatas": gol("9500 90a0 9505 0990 95a0 0095 9999 9900"), "Se vuelve a cargar": gol("ba00 bab9 9c0b ba0a b9b9 0cba abab aaa0"), "El gran resbalón": gol("baba 9cb9 ba0c 9c9c b9ba cb0a aaaa ba00")}.items()}, pan=0.4),
        sucesos("lo que pasa en el paso", "lejos",
                ("El paso", 0, 4, lambda: ir.resoplido(0.8, 0), 0.8, -0.5), ("El paso", 1, 0, lambda: ir.resoplido(0.7, 1), 0.6, 0.5), ("Cuesta resbalosa", 7, 8, lambda: ir.silbato_embolo(0.5, 0.7, 86, 62), 0.6, 0.6), ("La ventisca", 0, 0, lambda: ir.vela(0.7, 1), 0.5, -0.6),
                ("La ventisca", 4, 0, lambda: ir.vela(0.7, 2), 0.5, 0.6), ("A cubierto", 1, 12, lambda: ir.aspira(0.7, 0.6, 2), 0.7, 0.5), ("A cubierto", 3, 12, lambda: ir.aspira(0.8, 0.7, 3), 0.8, -0.5), ("A gatas", 1, 12, lambda: ir.goteo_moco(0.8, 2, 54), 0.7, 0.6),
                ("A gatas", 5, 0, lambda: ir.resoplido(0.7, 3), 0.7, -0.6), ("Se vuelve a cargar", 3, 12, lambda: ir.resoplido(0.7, 4), 0.6, 0.5), ("El último moco", 1, 8, lambda: ir.silbato_embolo(0.45, 0.6, 81, 57), 0.6, -0.4), ("El último moco", 3, 8, lambda: ir.estornudo(0.5, 3), 0.6, 0.5)),
    ),
    climax=(
        Golpes("redoble de caja", "caja", lambda v, k: ir.caja_militar(v * 0.85, k % 5), {
            "¡Achís!": gol("0000 5a5f 0b0a 0000 0000 0aaa 0000 hhh0"), "El gran resbalón": gol("0000 0000 0b5a 7aaa 0000 0b0b 0000 hhKh"), "La ventisca": gol("0000 0000 6595 5595 0000 0000 bbbb 7777"),
            "Se vuelve a cargar": solo(8, c4="............x.xx", c7="x...x...x.x.x.x.", c8="x.x.x.x.xxxxxx..")}, pan=0.1),
        llega("Dos resoplidos", lambda s: ir.resoplido(0.8, 5, s), 5.0, 0.4, golpe=lambda: [hondo(26, 0.8, 1, 0.3)]),
        llega("Cuesta resbalosa", lambda s: ir.silbato_embolo(s, 0.8, 57, 81), 8.0, 0.35, golpe=lambda: [(ir.palmada_humeda(1.0, 1), 0.5)]),
        llega("La ventisca", lambda s: im.soplo(s, True, 1.0, 1), 16.0, 0.6, golpe=lambda: [hondo(28, 1.2, 2, 0.35), (ir.vela(1.0, 0), 0.6)]),
        llega("A cubierto", lambda s: im.soplo(s, False, 0.9, 2), 8.0, 0.4, golpe=lambda: [(ir.plato_ahogado(1.0, 2), 0.5)]),
        llega("Aah… aaah…", lambda s: ir.aspira(s, 0.7, 1), 7.0, 0.35),
        llega("¡Achís!", lambda s: ir.aspira(s, 1.0, 0), 13.0, 0.75, golpe=lambda: [(ir.estornudo(1.0, 0), 1.0), hondo(26, 1.8, 3, 0.4), (ir.platos_mano(0.9, 1), 0.35)]),
        llega("A gatas", None, golpe=lambda: [(ir.silbato_embolo(0.8, 0.7, 86, 50), 0.35)]),
        llega("Se vuelve a cargar", lambda s: ir.resoplido(0.9, 2, s), 6.0, 0.4, golpe=lambda: [hondo(26, 0.8, 4, 0.28)]),
        llega("El gran resbalón", lambda s: ir.aspira(s, 1.0, 4), 10.0, 0.6, golpe=lambda: [(ir.estornudo(1.0, 1), 0.9), hondo(26, 1.6, 5, 0.38), (ir.platos_mano(0.9, 2), 0.35)]),
        llega("El último moco", lambda s: ir.silbato_embolo(s, 0.8, 86, 57), 8.0, 0.35, golpe=lambda: [(ir.goteo_moco(1.0, 1, 50), 0.6)]),
        llega("El paso", lambda s: im.soplo(s, True, 0.8, 3), 10.0, 0.35),
    ),
    mesa={
        "sordina": canal(M, 0.0, None, hueco=(300, 11000), eq=((1300, 2.0, 0.9), (3000, 1.5, 0.9)), sala=-15, eco=-22, tema=True),
        "clarinete": canal(M, 0.0, "clarinete", pan=0.08, eco=-22, tema=True), "trombón": canal(M, 0.0, "trombon", pan=-0.08, tema=True), "fagot": canal(M, 0.0, "fagot", eco=-24, tema=True),
        "flautín": canal(M, -2.0, None, hueco=(500, 14000), pan=0.1, sala=-13, eco=-22, tema=True), "trompetas": canal(M, -1.5, "trompeta", pan=-0.06, cede=2),
        "risitas": canal(M, -6.0, "clarinete", pan=0.45, sala=-11), "ráfaga": canal(M, -7.0, "flauta", pan=-0.42, eco=-16, cede=2),
        "maderas": canal(R, -6.0, "clarinete", ancho=1.4, cede=5), "cuerdas": canal(R, -7.5, "cuerdas", hueco=(320, 9500)), "hielo": canal(R, -7.5, "metal", hueco=(900, 12500), sala=-9), "remolino": canal(R, -6.0, "arpegio", hueco=(420, 9500)), "polca": canal(R, -5.0, None, hueco=(200, 8000), ancho=1.3, sala=-15, cede=4),
        "segundo clarinete": canal(R, -6.0, "clarinete", pan=-0.3, cede=3),
        "tuba": canal(B, -1.0, "tuba"), "moco": canal(B, 0.0, "bajo", hueco=(34, 3600), eq=((85, 1.5, 0.9), (420, -2.0, 0.8), (1200, 2.0, 0.9))),
        "bombo": canal(P, 0, "bombo"), "palmadas": canal(P, -4.5, "caja", hueco=(180, 8500)), "caja china": canal(P, -9, "madera"), "platillo": canal(P, -12.5, "agudos", hueco=(3200, 13500), pan=0.3), "platillo agarrado": canal(P, -8, "platos", hueco=(900, 11500)), "gotas": canal(P, -8.5, None, hueco=(180, 7000), sala=-14, cede=3),
        "empujones": canal(C, -2.5, "trombon", pan=-0.3, cede=4), "golpes de metal": canal(C, -3.0, None, hueco=(130, 5500), eq=((1700, 2.0, 0.9),), pan=0.2, ancho=1.3, sala=-16, cede=4), "redoble de caja": canal(C, -6.0, "caja", sala=-18), "llegadas": canal(C, 0.0, "llegadas"),
        "ventisca": canal(A, -8.0, None, hueco=(260, 11000), ancho=1.4, sala=-20, cede=4), "copos": canal(A, -8.0, None, hueco=(600, 15000), ancho=1.4, sala=-5, eco=-12, cede=2), "pasos en la nieve": canal(A, -7.0, "golpes lejanos"),
        "caja lejana": canal(A, -11.0, "golpes lejanos", sala=-4), "lejos": canal(A, -5.0, None, hueco=(150, 9000), sala=-5, cede=2),
    },
    cortes={("A cubierto", 0): "#############...", ("A cubierto", 1): "#######.#####...", ("A cubierto", 2): "#############...", ("A cubierto", 3): "#######.#####...", ("A cubierto", 6): "###############.", ("A cubierto", 7): "##.###.###......",      # pasa la ráfaga: todos a cubierto
            ("Dos resoplidos", 7): "##########......", ("Cuesta resbalosa", 7): "##############..", ("¡Achís!", 6): "#.#.#.#.#.#.####", ("El gran resbalón", 1): "########.#######"},
    espacio=Espacio(salas={A: (3.0, 6500), R: (1.6, 6000), M: (1.3, 7500), B: (0.4, 1500), P: (0.6, 8000), C: (1.1, 7000)}, resonancias=((830, 0.25, 2), (1660, 0.2, 3)), eco=3, bombeo=0.12),
)
