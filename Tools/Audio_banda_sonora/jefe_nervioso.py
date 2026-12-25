"""
JEFE DEL NERVIOSO: RABIA (176 BPM, Mi menor con el tritono, Si bemol). 88 compases, 2 min.

La idea es un cortocircuito: la misma nota tres veces, demasiado rápido, y un salto al tritono (Mi Mi Mi Si bemol): un nervio que dispara
sin que nadie se lo pida. Es guitarra de surf contra neurofunk: la ola del Poliovirus y la mordida de la Rabia. En medio, el miedo al agua:
todo se calla y solo queda la torre, la caja de música y el ojo, con fiebre.
"""
import compositor_v7 as cv
import instrumentos_digestivo as id_
import instrumentos_mundos as im
import instrumentos_nervioso as iv
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Voz, escrito, fijo, relativa, segunda, tema
from generar_musica_adaptativa import bombo, caja, sint_reese, sint_sub, tom
from mesa_mundos import Espacio
from taller import arregla, callan, canal, en, figura, fondo, gol, hondo, llega, octavas, picado, sucesos

ESCALA = {4, 6, 7, 9, 11, 0, 2}
CORTO = Motivo((0, 1, 2, 3, 4, 6), (1, 1, 1, 1, 2, 2), "R! R R b2+6 4! R")

FORMA = (
    Seccion("Fiebre", "Intro", 8, "Em Em Bb Bb Em Em C B", fuerza=(0.74, 0.90)),
    Seccion("La mordida", "A", 8, "Em Bb Em B Em Bb C B", fuerza=(0.90, 0.95)),
    Seccion("Espuma", "A", 8, "Em C Em Bb Em C Am B", fuerza=(0.90, 0.96)),
    Seccion("La ola", "B", 8, "Am Em F#dim B Am Em C B", fuerza=(0.92, 0.97)),
    Seccion("Cortocircuito", "B", 8, "Em Em Bb Bb F#dim F#dim B B", fuerza=(0.84, 1.0), pausa=(7, 10, 16)),
    Seccion("Rabia", "Clímax", 8, "Em Bb Em B Em Bb C B", fuerza=(1.0,)),
    Seccion("Miedo al agua", "B", 8, "Em F#dim Em C Am Em F#dim B", fuerza=(0.72, 0.86)),
    Seccion("Convulsión", "B", 8, "Em Em Bb Bb C C B B", fuerza=(0.88, 1.0), pausa=(7, 4, 16)),
    Seccion("Todo el sistema", "Clímax", 8, "Em C Am B Em Bb C B", fuerza=(1.0,)),
    Seccion("La última descarga", "Clímax", 8, "Am Em F#dim B Am Em B B", fuerza=(1.0,)),
    Seccion("Vuelve la fiebre", "Resolución", 8, "Em Em Bb Bb Em C F#dim B", fuerza=(0.82, 0.70)),
)

TEMA = {
    "Fiebre": ("", "r/8 E5/1! E5/1 E5/1 Bb5/1 A5/4", "", "r/8 D5/1! D5/1 D5/1 F5/1 Bb5/4", "r/4 E5/1! E5/1 E5/1 B5/1 G5/8", "r/4 B5/1! B5/1 B5/1 D6/1 E6/8", "C6/2! G5/2 E5/2 C5/2 G5/2! E5/2 C5/4", "F#6/2! D#6/2 B5/2 A5/2 F#5/4! r/4"),
    "La mordida": (
        "E5/1! E5/1 E5/1 Bb5/1 A5/2! E5/2 r/2 G5/1 F#5/1 E5/2! B4/2", "D5/1! D5/1 D5/1 F5/1 Bb5/2! F5/2 r/2 F5/1 D5/1 Bb4/4!", "E5/1! E5/1 E5/1 B5/1 G5/2! E5/2 r/2 C6/1 B5/1 G5/2! E5/2", "D#5/1! D#5/1 D#5/1 F#5/1 B5/2! A5/2 F#5/4! r/4",
        "E5/1! E5/1 E5/1 Bb5/1 A5/2! E5/2 r/2 B5/1 D6/1 E6/2! B5/2", "F6/1! F6/1 F6/1 D6/1 Bb5/2! D6/2 r/2 F5/1 Bb5/1 D6/4!", "E6/2! C6/2 G5/2 E5/2 C6/2! G5/2 E5/4", "D#6/2! B5/2 F#5/2 D#5/2 B5/4! r/4"),
    "Espuma": (
        "E5/3! E5/1 Bb5/4 A5/2! G5/2 E5/4", "G5/3! G5/1 C6/4 B5/2! G5/2 E5/4", "E5/3! E5/1 B5/4 D6/2! B5/2 G5/4", "F5/3! F5/1 Bb5/4 D6/4! r/4",
        "G5/3! G5/1 B5/4 E6/2! D6/2 B5/4", "E6/3! C6/1 G5/4 E5/2! G5/2 C6/4", "A5/3! A5/1 C6/4 E6/2! C6/2 A5/4", "F#5/3! A5/1 B5/4 D#6/4! r/4"),
    "La ola": (
        "A5/4! C6/4 E6/6! D6/2", "B5/4! G5/4 E5/8!", "C6/4! A5/4 F#5/6! A5/2", "B5/4! F#5/4 D#5/8!",
        "E6/4! C6/4 A5/2! B5/2 C6/4", "G6/4! E6/4 B5/8!", "G5/2! A5/2 C6/4 E6/2! D6/2 C6/4", "D#6/6! C6/2 B5/4! r/4"),
    "Cortocircuito": (
        "E5/1! Bb5/1 r/2 E5/1! Bb5/1 r/6 A5/1! E5/1 r/2", "r/4 G5/1! F#5/1 E5/1 r/1 r/4 B5/1! G5/1 E5/2", "Bb5/1! F5/1 r/2 Bb5/1! F5/1 r/6 D6/1! Bb5/1 r/2", "r/4 F5/1! D5/1 Bb4/1 r/1 r/4 D6/1! F6/1 Bb5/2",
        "C6/1! A5/1 F#5/1 r/1 A5/1! F#5/1 C5/1 r/1 C6/1! A5/1 F#5/1 r/1 A5/1! C6/1 F#6/2", "F#6/1! C6/1 A5/1 r/1 C6/1! A5/1 F#5/1 r/1 A5/2! F#5/2 C5/2 A4/2", "B5/2! A5/1 B5/1 F#5/2 D#5/2 A5/2! F#5/1 A5/1 D#5/2 B4/2", "B5/1! r/3 D#6/1! r/3 F#6/1! r/7"),
    "Rabia": (
        "E6/1! E6/1 E6/1 Bb6/1 A6/2! E6/2 G6/2! F#6/1 E6/1 B5/4", "D6/1! D6/1 D6/1 F6/1 Bb6/2! F6/2 E6/2! F6/1 D6/1 Bb5/4", "E6/1! E6/1 E6/1 B6/1 G6/2! E6/2 B5/2! E6/1 G6/1 B6/4", "A6/2! F#6/2 D#6/2 B5/2 F#6/4! r/4",
        "E6/1! E6/1 E6/1 Bb6/1 A6/2! G6/2 E6/2! D6/1 B5/1 G5/4", "F6/1! F6/1 F6/1 D6/1 Bb5/2! F5/2 D6/2! F6/1 Bb6/1 F6/4", "E6/2! G6/2 C6/2 E6/2 G5/2! C6/2 E6/2 G6/2", "F#6/3! D#6/3 B5/2 D#6/4! r/4"),
    "Miedo al agua": ("B5/10! A5/2 G5/4", "F#5/10! C5/6", "E5/6! G5/2 B5/8", "C6/8! G5/8", "E6/6! D6/2 C6/4 A5/4", "B5/8! E5/8", "F#5/4 A5/4 C6/6! E6/2", "D#6/8! B5/4 r/4"),
    "Convulsión": (
        "E5/3! G5/3 B5/3! E6/3 Bb5/4!", "E6/3! B5/3 G5/3! E5/3 F#5/4", "Bb5/3! D6/3 F6/3! D6/3 E6/4!", "F6/3! D6/3 Bb5/3! F5/3 D5/4",
        "C6/2! G5/3 C6/3 E6/3! G5/3 C6/2", "E6/2! C6/3 G5/3 E5/3! G5/3 C6/2", "F#6/1! D#6/1 B5/1 A5/1 r/1 D#6/1! B5/1 A5/1 F#5/1 r/1 B5/1! A5/1 F#5/1 D#5/1 B4/2!", "B5/2! r/14"),
    "Todo el sistema": (
        "E6/2! E6/1 E6/1 Bb6/4! A6/4 G6/4", "G6/6! E6/2 C6/4 G5/4", "A5/2! A5/1 A5/1 E6/4! C6/4 A5/4", "B5/6! D#6/2 F#6/4 r/4",
        "E6/2! E6/1 E6/1 Bb6/4! A6/4 B6/4", "Bb6/6! F6/2 D6/4 Bb5/4", "E6/2! G6/2 E6/2 C6/2 G6/4! E6/4", "D#6/2! F#6/2 D#6/2 B5/2 F#6/4! r/4"),
    "La última descarga": (
        "C6/4! E6/4 A6/6! G6/2", "E6/1! E6/1 E6/1 B6/1 G6/2! E6/2 B5/4! G5/4", "A6/4! F#6/4 C6/6! A5/2", "B5/1! B5/1 B5/1 F#6/1 D#6/2! B5/2 F#5/4! r/4",
        "E6/4! C6/4 A5/4! E5/4", "E6/1! E6/1 E6/1 Bb6/1 A6/2! E6/2 G6/4! E6/4", "F#6/2! D#6/2 B5/2 A5/2 F#5/2! A5/2 B5/2 D#6/2", "F#6/2! r/2 D#6/2! r/2 B5/2! r/6"),
    "Vuelve la fiebre": ("E5/1! E5/1 E5/1 Bb5/1 A5/4 r/8", "r/8 G5/2! F#5/2 E5/4", "D5/1! D5/1 D5/1 F5/1 Bb5/4 r/8", "r/12 F5/2 D5/2", "E5/1! E5/1 E5/1 B5/1 G5/4 r/8", "r/8 C6/2! G5/2 E5/4", "r/4 A5/2 F#5/2 C5/8", "B4/6! r/10"),
}
OTRA = {      # la segunda cabeza: contesta en los huecos
    "La mordida": ("r/8 Bb4/2! A4/2 G4/4", "r/12 F4/1 Bb4/1 D5/2", "r/8 E4/2! G4/2 B4/4", "r/12 D#5/1 F#5/1 A5/2", "r/8 Bb4/2! A4/2 G4/4", "r/8 D5/2 F5/2 Bb5/4", "r/8 E4/2 G4/2 C5/4", "r/12 F#5/1 D#5/1 B4/2"),
    "Miedo al agua": ("r/8 E5/2 r/2 B4/2 r/2", "r/8 A4/2 r/2 F#4/2 r/2", "r/8 B4/2 r/2 G4/2 r/2", "r/8 E5/2 r/2 C5/2 r/2", "r/8 A4/2 r/2 E5/2 r/2", "r/8 G5/2 r/2 B4/2 r/2", "r/8 C5/2 r/2 A4/2 r/2", "r/8 F#5/2 r/2 D#5/2 r/2"),
    "Todo el sistema": ("B4/8! E5/8", "C5/8! E5/8", "E5/8! C5/8", "D#5/8 F#5/8!", "G4/8! E5/8", "F5/8! D5/8", "E5/4! G5/4 C5/4 G4/4", "F#5/4! D#5/4 B4/8"),
    "Rabia": ("", "r/12 Bb4/1! D5/1 F5/2", "", "r/12 B4/1! D#5/1 F#5/2", "", "r/12 D5/1! F5/1 Bb5/2", "C5/4! E5/4 G5/4 E5/4", "D#5/6! F#5/6 r/4")}

SUB = {
    "Fiebre": ("R! - - - - - - - - - - - - - - -", "R - - - - - - - r r r r r r r r"), "La mordida": ("R! - - - r r r r r r R - - - r r", "R! - - - r r r r R - - - r r r r"), "Espuma": ("R! - - - - - r r r r r r R - - -", "R! - - - - - - - - - r r r r r r"),
    "La ola": ("R! - - - R - - - R! - - - R - - -",), "Cortocircuito": ("R! - r r r r r r R! - r r r r r r", "R! - - - r r r r r r r r R - r r"), "Rabia": ("R! - - - r r R - - - r r R - - -", "R! - - - r r r r R - - - 5 - r r"), "Miedo al agua": ("R! - - - - - - - - - - - - - - -", "R - - - - - - - - - - - r r r r"),
    "Convulsión": ("R! - r R! - r R! - r R! - r R! - - r", "R! - r R! - r R! - r R! - r R! - r r"), "Todo el sistema": ("R! - - - - - r r R - - - r r R -", "R! - - - - - - - r r R - - - r r"), "La última descarga": ("R! - - - R - - - R! - - - R - - -", "R! - - - r r R - - - r r R - - -"), "Vuelve la fiebre": ("R! - - - - - - - - - r r r r r r", "R - - - - - - - - - - - - - - -")}
ELECTRICO = {
    "La mordida": ("R! R R r r r R r 5 r R r r 3 r R", "R! R R r r r R r 3 r R r r r 5 r", "R! R R r r r 5 r R+12 r r R r 5 r 3", "R! R R r r r R r 5! r 3 r R r r r", "R! R R r r r R r 7 r 5 r r R r 5", "R! R R r r r 5 r R+12 r 5 r 3 r R r", "R! r R r 3 r 3 r 5! r 5 r R+12 r 5 r", "R! r R r 5 r 3 r R! r r r r r r r"),
    "Espuma": ("R! - - - - - r r r r r r R r 2 r", "R! - - - - - r r r r 5 r 3 r R r", "R! - - - - - r r r r r r 5 r 7 r", "R! - - - - - r r R! r r r r r r r", "R! - - - - - r r r r R r 3 r 5 r", "R! - - - - - r r r r 5 r r 3 r R", "R! - - - - - r r 5 r 3 r R r 5 r", "R! - - - - - r r R! r r r r r r r"),
    "La ola": ("R! r R r 3 r 5 r R+12! r 5 r 3 r 5 r", "R! r R r 3 r 5 r R+12! r 5 r 3 r R r", "R! r R r 3 r R r 3! r 5 r R+12 r 5 r", "R! r R r 3 r 5 r 7! r 5 r 3 r 2 r", "R! r R r 5 r 3 r R! r 3 r 5 r R+12 r", "R! r R r 5 r 7 r R+12! r 7 r 5 r 3 r", "R! r R r 3 r 5 r R+12! r 5 r 3 r R r", "R! r R r 3 r 5 r R! r r r r r r r"),
    "Miedo al agua": ("R! - - - - - - - - - - - 5 - - -", "R! - - - - - - - - - - - 3 - - -", "R! - - - - - - - 5 - - - 3 - 2 -", "R! - - - - - - - - - - - - - - -", "R! - - - - - - - 5 - - - - - - -", "R! - - - - - - - - - - - 2 - R -", "R! - - - 3 - - - 5 - - - 3 - - -", "R! - - - 5 - - - R+12! - - - r r r r"),
    "Rabia": ("R! R R r R r R r 5 5 r R R r 3 r", "R! R R r R r 3 r 5! r 5 r 3 r R r", "R! R R r R r 5 r R+12! r 5 5 r 3 R r", "R! r R R r R 5 r R! r R r r r r r", "R! R R r R r R+12 r 7 7 r 5 5 r 3 r", "R! R R r 3 r 3 r 5! 5 r 5 R+12 r 5 r", "R! r R R r R 3! r 3 3 r 5! r 5 R+12 r", "R! r R R 3! r 3 3 R! r r r r r r r"),
    "Todo el sistema": ("R! r R R r R r 5 R! r R r 3 r 5 r", "R! r R R r R r 3 5! r 5 r 3 r R r", "R! r R R r R r 5 R+12! r 5 r 3 r 5 r", "R! r R r 3 r 5 r R! r r r r r r r", "R! r R R r R r 5 7! r 7 r 5 r 3 r", "R! r R R r R r 3 5! r R+12 r 5 r 3 r", "R! r R r 3 r 3 r 5! r 5 r R+12 r 5 r", "R! r R R 3! r 3 3 5! r r r r r r r"),
    "La última descarga": ("R! r 3 r 5 r R+12 r 5! r 3 r R r 5 r", "R! R R r R r 5 r R+12! r 5 r 3 r R r", "R! r 3 r 5 r R+12 r 5! r 3 r R r 3 r", "R! R R r 5 r 3 r R! r r r r r r r", "R! r 3 r 5 r R+12 r 7! r 5 r 3 r R r", "R! R R r R r 5 r 7! r 5 r 3 r 2 r", "R! r R r 3 r 3 r 5! r 5 r 7 r 7 r", "R! r r r R! r r r R! r r r r r r r")}


def _muerde(*compases):
    sale = [[(float(a), float(b), g, int(m)) for a, b, g, m in (x.split(".") for x in c.split())] for c in compases]
    return lambda i: sale[i % len(sale)]


NEURO = {
    "La mordida": _muerde("4.2.R!.3 8.2.R.3 12.4.R.4", "4.4.R!.2 10.2.3.3 12.4.5.1", "4.2.R!.3 6.2.R+12.3 12.4.5.4", "4.2.R!.3 8.8.R.2", "4.4.R!.4 10.2.R.3 13.3.7.0", "4.2.R!.3 8.4.3.2 12.4.R.4", "0.4.R!.1 4.4.3.1 8.4.5.1 12.4.R+12.4", "0.4.R!.3 8.4.R.4"),
    "Espuma": _muerde("0.6.R!.1 8.3.R.0 12.4.R.2", "0.6.R!.1 8.8.5.2", "0.6.R!.0 6.2.R.3 10.6.R.4", "0.8.R!.2 8.4.R!.3", "0.6.R!.1 8.3.3.0 12.4.5.3", "0.6.R!.1 8.3.5.3 12.4.3.2", "0.4.R!.2 4.4.3.2 8.8.5.4", "0.8.R!.4 8.4.R!.3"),
    "Cortocircuito": _muerde("0.2.R!.3 4.2.R!.3 12.2.4.3", "4.3.R!.0 12.4.R.4", "0.2.R!.3 4.2.R!.3 12.2.3.3", "4.3.R!.0 12.4.R.2", "0.3.R!.3 4.3.R.3 8.3.R!.3 12.4.3.4", "0.3.R!.3 4.3.3.3 8.8.R.2", "0.8.R!.4 8.8.R.4", "0.1.R!.3 4.1.R!.3 8.1.R!.3"),
    "Rabia": _muerde("4.2.R!.3 7.1.R.0 8.2.5.3 12.4.R.4", "4.2.R!.3 6.2.3.3 8.4.5.2 13.3.R.0", "4.2.R!.3 7.1.R.0 8.4.R+12.4 12.4.5.2", "0.2.R!.3 2.2.R.3 6.2.5.3 8.4.R!.4", "4.4.R!.4 8.2.7.3 12.4.5.4", "4.4.R!.2 8.4.5.2 12.4.R+12.4", "0.4.R!.2 6.2.3.3 8.2.3.3 11.3.5.0", "0.4.R!.4 4.4.3.4 8.4.R!.3"),
    "Convulsión": _muerde("0.3.R!.3 6.3.R!.3 12.4.4.4", "3.3.R!.3 9.3.R!.3 12.4.R.2", "0.3.R!.3 6.3.5!.3 12.4.4.4", "3.3.R!.3 9.3.3!.3 12.4.R.2", "0.2.R!.3 5.3.R.3 8.3.R!.3 13.3.5.3", "0.2.R!.3 5.3.3.3 8.3.R!.3 13.3.R.3", "0.5.R!.4 5.5.R!.4 10.4.R!.4 14.2.R.3", "0.3.R!.4"),
    "Todo el sistema": _muerde("0.6.R!.1 6.2.R.3 8.6.R.2 14.2.5.3", "0.4.R!.2 4.4.R.2 8.8.5.4", "0.6.R!.1 6.2.R+12.3 8.6.5.2 14.2.3.3", "0.4.R!.3 4.4.3.2 8.4.R!.4", "0.6.R!.0 6.2.7.3 8.6.5.2 14.2.R.3", "0.4.R!.2 4.4.3.2 8.8.R.4", "0.4.R!.1 4.4.3.1 8.4.5.1 12.4.R+12.4", "0.4.R!.4 4.4.3.4 8.4.5!.4"),
    "La última descarga": _muerde("8.4.R!.2 12.4.5.4", "0.4.R!.3 6.2.R.3 8.8.R.4", "8.4.R!.2 12.4.3.4", "0.4.R!.3 6.2.5.3 8.4.R!.4", "8.4.3!.2 12.4.R.4", "0.4.R!.3 6.2.4.3 8.8.R.2", "0.4.R!.1 4.4.3.1 8.4.5.2 12.4.7.4", "0.3.R!.3 4.3.R!.3 8.3.R!.4"),
}
RIFF = {      # la mano derecha: tres golpes de púa y un acorde, como el nervio que dispara
    "Fiebre": en("45678", ("R! R R r r r r r r r r r r r r r", "R! R R r r r r r R! R R r r r r r", "R! R R r 5! r r r R! R R r 5! r r r", "R! R R r R! R R r R! R R r R! R R r", "R! r r r R! r r r R! r r r r r r r")),
    "La mordida": ("r r r r R! r r R r R R r 5! r r r", "r r r r R! r r R r R R r 3! r r r", "r r r r R! r r R R! r r R r r R r", "R! r R R r R R r 5! r r r r r r r", "r r r r R! r r R r R R r 7! r r r", "r r r r R! r r R R! r R r 3! r r r", "R! r r R r R 3! r r 3 r 3 5! r r r", "R! r R R 5! r 5 5 R! r r r r r r r"),
    "Espuma": ("R! r r r r r R R R! r r r r r r r", "R! r r r r r R R 5! r r r r r r r", "R! r r r r r R R R! r R R r r r r", "R! r r r r r R r b2! r r r R! r r r", "R! r r r r r R R 3! r r r r r 5 5", "R! r r r r r R R 5! r r r 3! r r r", "R! r r r 3! r r r 5! r 5 5 r 5 5 r", "R! r r r r r R R R! r r r r r r r"),
    "Rabia": ("R! R R r R R r R 5! 5 5 r R! r 3 r", "R! R R r R R r R 3! 3 3 r 5! r r r", "R! R R r R R r R 5! r 5 5 R! r r R", "R! r R R r R R r R! r r r r r r r", "R! R R r R R r R 7! 7 7 r 5! r 5 r", "R! R R r 3! 3 3 r 5! 5 5 r R! r r r", "R! R r R R r 3! 3 r 3 3 r 5! 5 r 5", "R! R R R 3! 3 3 3 R! r r r r r r r"),
    "Convulsión": ("R! R r R! R r R! R r R! R r b2! r r r", "R! R r R! R r R! R r R! R r R! r R r", "R! R r R! R r 5! 5 r 5! 5 r b2! r r r", "R! R r R! R r 3! 3 r 3! 3 r R! r R r", "R! r R R r R! R r R! R r R! R r 5! r", "R! r R R r 3! 3 r R! R r 5! 5 r R! r", "R! R R R r R! R R R r R! R R R 5! r", "R! r r r r r r r r r r r r r r r"),
    "Todo el sistema": ("R! r r R r r R r R! r r R r R r r", "R! r r R r r R r 5! r r 5 r 3 r r", "R! r r R r r R r 3! r r 3 r 5 r r", "R! r R R r R R r R! r r r r r r r", "R! r r R r r R r 7! r r 7 r 5 r r", "R! r r R r r R r 3! r r 3 r 5 r 5", "R! r R r 3! r 3 r 5! r 5 r R! r 5 r", "R! R R R 3! 3 3 3 5! r r r r r r r"),
    "La última descarga": en("2468", ("R! R R r R R r R 5! 5 5 r R! r r r", "R! R R r R r R r R! r r r r r r r", "R! R R r R R r R b2! b2 b2 r R! r r r", "R! r r r R! r r r R! r r r r r r r"))}

REPARTO = {      # quién ataca en cada compás: la rabia no es pareja
    "La mordida": {"bombo eléctrico": "1256", "caja eléctrica": "3478", "charles": "2367"},
    "Espuma": {"bombo eléctrico": "1357", "caja eléctrica": "37", "charles": "2467"},
    "La ola": {"ride": "12567"},
    "Rabia": {"bombo": "1234678", "bombo eléctrico": "267", "caja": "1234678", "caja eléctrica": "126", "charles": "1267"},
    "Todo el sistema": {"bombo eléctrico": "1357", "caja eléctrica": "1256", "charles": "2467"},
    "La última descarga": {"bombo": "1234678", "bombo eléctrico": "2467", "ride": "137"},
}

JEFE = Mundo(
    nombre="Nervioso_Jefe", base="", bpm=176, tonica=4, escala=frozenset(ESCALA), titulo="Rabia",
    idea="un nervio que dispara solo: tres golpes en la misma nota y un salto al tritono", forma=FORMA, tema=TEMA,
    protagonistas=(
        Voz("surf", "guitarra de surf", lambda nt, d, v: iv.surf(nt.midi, d, v, nt.i % 3), picado(tema("La ola")), vel=0.80, puerta=1.0, tema=True),
        Voz("surf final", "guitarra de surf", lambda nt, d, v: iv.surf(nt.midi, d, v, nt.i % 3), picado(octavas(tema("La última descarga", compases=(0, 2, 4)), 0)), vel=0.80, puerta=1.0, tema=True),
        Linea("cable pelado", "sintetizador", lambda c: cv.sint_lead("super", 1500.0, 3.2, ataque=0.003, caida=0.12, sosten=0.5, dist=2.2, voces=3, desafino=0.006, vib_cents=16.0), tema("Fiebre", "La mordida", "Cortocircuito", "Vuelve la fiebre"), puerta=0.80, tema=True),
        Linea("espuma eléctrica", "sintetizador", lambda c: cv.sint_lead("cuadrada", 850.0, 4.0, ataque=0.004, caida=0.16, sosten=0.45, dist=2.6, voces=2, vib_cents=20.0), tema("Espuma"), puerta=0.86, tema=True),
        Frase("guitarra", "guitarra distorsionada", vm.guitarra(gana=18, vibra=34.0), octavas(tema("Rabia", "Todo el sistema"), -12), tema=True),
        Frase("guitarra final", "guitarra distorsionada", vm.guitarra(gana=18, vibra=34.0), octavas(tema("La última descarga", compases=(1, 3, 5, 6, 7)), -12), tema=True),
        Linea("doble de arriba", "sintetizador", lambda c: cv.sint_lead("super", 1700.0, 2.6, ataque=0.003, caida=0.12, sosten=0.45, dist=1.6, voces=3, desafino=0.006), tema("Rabia", "Todo el sistema", "Convulsión"), puerta=0.78),
        Frase("convulsión", "guitarra distorsionada", vm.guitarra(gana=20, vibra=0.0), octavas(tema("Convulsión"), -12), tema=True),
        Linea("miedo", "theremin", lambda c: iv.sint_theremin(c.p, 0.35), tema("Miedo al agua"), puerta=0.97, tema=True),
        Voz("caja que tiembla", "caja de música", lambda nt, d, v: iv.caja_musica(nt.midi, v, nt.i % 5, 0.8), escrito({"Miedo al agua": OTRA["Miedo al agua"]}, 1), vel=0.8),
        Linea("segunda cabeza", "sintetizador", lambda c: cv.sint_lead("cuadrada", 700.0, 3.4, ataque=0.004, caida=0.14, sosten=0.4, dist=2.0), escrito({k: v for k, v in OTRA.items() if k != "Miedo al agua"}), puerta=0.8),
        Frase("bajo eléctrico", "bajo eléctrico", vm.bajo(gana=9.0), relativa(ELECTRICO, 28, ESCALA)),
        Linea("sub", "sub", lambda c: sint_sub, relativa(SUB, 28, ESCALA), puerta=0.92),
        Linea("neuro", "neuro", lambda c: sint_reese(c.p, 160.0, 2100.0, 2.8, 2.8, 5600), relativa(callan(NEURO, La_mordida="12345678", Rabia="1234678", Todo_el_sistema="1235678"), 40, ESCALA), puerta=0.9),
    ),
    secundarios=(
        Acordes("órgano enfermo", "órgano mágico", lambda nt, d, v: iv.organo_magico(nt.midi, d, v, nt.voz, 0.8), {      # con esto se sostiene también cuando falta la melodía
            "La mordida": figura("*..*..*.....*.*.", "*..*..*...*.....", "*..*..*.....*...", "*-..*...*-......", v=0.56), "La ola": figura("..*...*...*...*.", "..*...*.*.*...*.", v=0.56), "Rabia": figura("*...*..*..*.*...", "*...*..*....*.*.", "*...*..*..*...*.", "*-*-*-..*-......", v=0.58), "Cortocircuito": figura("*.......*.......", "....*.......*...", v=0.56),
            "La última descarga": en("134578", figura("..*...*...*...*.", "*-..*-..*-......", v=0.56)), "Todo el sistema": en("2468", figura("*...*...*.*.*...", v=0.56)), "Vuelve la fiebre": figura("*-------........", "", v=0.5), "Fiebre": en("5678", figura("*-----..........", "*---*---*---*---", "*---*---*---....", "*-......*-......", v=0.5))}, entre=(52, 69), n=3, vel=0.56, abre=0.5),
        Acordes("coro", "coro digital", lambda nt, d, v: iv.coro_digital(nt.midi, d, v, "a" if nt.seccion == "Todo el sistema" else "o", nt.voz, 0.22), {"Miedo al agua": None, "Todo el sistema": None, "Fiebre": en("3478", figura("*---------------", v=0.5)), "Espuma": figura("*---------------", "........*-------", v=0.52), "Convulsión": en("5678", figura("*---------------", "*---------------", "*---------------", "*---", v=0.55))}, entre=(52, 71), n=4, vel=0.6, abre=0.35, cola=0.08),
        Acordes("nervios", "arpegiador", lambda nt, d, v: iv.arpegiador(nt.midi, d, v, 0.6, nt.i % 3), {"Espuma": en("1357", figura("0.12.30.1.23.01.", "3.21.03.2.10.32.", v=0.52)), "Rabia": en("2468", figura("0123.0123.012301", "3210.3210.321032", v=0.52)), "Todo el sistema": en("1357", figura("0123210123210123", "3210123210123210", v=0.52)), "Cortocircuito": figura("0123............", "........0123....", "3210............", "........3210....", "0120120120120120", "0120120120120120", "0123012301230123", "0...1...2.......", v=0.54), "Miedo al agua": figura("0...1...2...3...", "3...2...1...0...", v=0.4), "La mordida": en("48", figura("........32103210", v=0.52)), "La ola": en("48", figura("....0123....3210", v=0.52)), "Fiebre": en("1234", figura("0.......1.......", "..2.......3.....", v=0.44)), "Vuelve la fiebre": figura("0...1.......2...", "..3.....1.......", v=0.44)}, entre=(64, 83), n=4, abre=0.65),
        Frase("púa", "guitarra apagada", vm.guitarra(lambda nt: (0, 7, 12) if nt.acento else (0, 7), gana=24, tomas=2, abre=0.9, puerta=0.9, pua=2.0, hueco=4.0, apagada=lambda nt: not nt.acento), relativa(callan(RIFF, Rabia="1235678", Todo_el_sistema="1245678"), 40, ESCALA)),
        Linea("gruñido", "gruñido neuro", lambda c: sint_reese(c.p, 400.0, 2600.0, 3.2, 3.0), relativa({"La mordida": lambda i: [(2, 2, "R", 3)] if i % 2 == 0 else [(14, 2, "4", 3)], "Rabia": lambda i: [(10, 2, "R", 3), (14, 2, "5", 3)] if i % 2 == 0 else [], "Espuma": lambda i: [(8, 8, "R", 4)] if i % 2 == 1 else [], "Todo el sistema": lambda i: [(12, 4, "R", 4)] if i % 2 == 1 else [], "La última descarga": lambda i: [(4, 4, "R", 2)] if i in (0, 2, 4) else [], "La ola": lambda i: [(14, 2, "R", 3)] if i in (3, 7) else []}, 49, ESCALA), puerta=0.86),
    ),
    percusion=arregla((
        Golpes("bombo", "bombo", lambda v, k: im.bombo_banda(v, k % 4), {
            "Fiebre": gol("0000 0000 1000 0000 1000 1000 1010 1000"), "La mordida": gol("1050 1505 1050 1h10 3050 1505 3055 1010"), "Espuma": gol("1000 0050 1005 1000 1500 0050 1h50 1010"), "La ola": gol("1020 1020 1025 1h20 1020 1025 1020 1h10"), "Cortocircuito": gol("1000 0101 1000 0101 1110 1110 1111 1110"),
            "Rabia": gol("3055 1h55 3055 1h10 1505 3h05 1551 1h10"), "Miedo al agua": gol("1000 0000 1000 0000 1000 0000 1000 0010"), "Convulsión": ("X..X..X..X..X...", "X..X..X..X..X.X.", "X..X..X..X..X...", "X..X..X..X..X.X.", "X.X..X..X..X..X.", "X.X..X..X..X..X.", "XXXX.XXXX.XXXXX.", "X..............."), "Todo el sistema": gol("1000 0050 1005 1h10 1500 0505 1111 1h10"), "La última descarga": gol("1020 3050 1025 1h10 1020 3h05 1111 1110"), "Vuelve la fiebre": gol("1000 0000 1000 0000 1000 0050 1000 0000")}, bombo=True),
        Golpes("bombo eléctrico", "bombo", fijo(bombo("dnb")), {"La mordida": gol("1000 1005 1000 1010 1000 1005 1005 1010"), "Rabia": gol("1005 1005 1005 1010 1005 1005 1051 1010"), "Todo el sistema": gol("1000 0000 1005 1010 1000 0000 1111 1010"), "Espuma": gol("1000 0000 1000 0000 1000 0000 1000 1010"), "La última descarga": gol("0000 1005 0000 1010 0000 1005 1111 1110")}),
        Golpes("caja", "caja", lambda v, k: im.caja_banda(v, k % 5), {
            "La mordida": gol("0101 01o1 0101 010T 0101 0T0g 0101 0177"), "Espuma": gol("0010 0010 001o 0011 0010 0o10 0010 00Mi"), "La ola": gol("0201 0201 0201 0207 0201 0201 0201 0277"), "Cortocircuito": gol("0100 0001 0100 0001 0a0a 0a0a 7777 1110"), "Rabia": gol("0101 0T01 0101 0117 01s1 010g 0T0T 0117"),
            "Convulsión": ("...X.....X......", "...X.....X...xxx", "...X.....X......", "...X.....X...xxx", "..X..X.....X..X.", "..X..X.....X..X.", "...X....X....XXX", ""), "Todo el sistema": gol("0010 001o 0010 0117 0010 0o1o aaaa 0177"), "La última descarga": gol("0201 0101 0201 0117 0201 01s1 7777 1110")}, pan=0.04),
        Golpes("caja eléctrica", "caja", lambda v, k: caja("dnb", k % 4) * v, {"La mordida": gol("0101 0101 0101 0101 0101 0101 0101 0100"), "Rabia": gol("0101 0101 0101 0100 0101 0101 0101 0100"), "Todo el sistema": gol("0010 0010 0010 0100 0010 0010 0000 0100"), "Espuma": gol("0010 0010 0010 0010 0010 0010 0010 0000")}),
        Golpes("timbales de surf", "tom", lambda v, k: tom((0, 1, 2)[k % 3]) * v, {"La ola": gol("0000 0000 0000 7000 0000 0000 0000 7700"), "La última descarga": gol("0000 0000 0000 0000 0000 0000 0000 0000"), "Cortocircuito": gol("0070 7000 0070 7000 0000 0000 0000 0000"), "Fiebre": gol("0000 0000 0000 0000 0000 0000 0000 7777")}, zigzag=0.5),
        Golpes("charles", "platillo", lambda v, k: im.plato_banda("abierto" if k % 5 == 4 else "cerrado", v, k % 4), {"La mordida": gol("aaaa lama aaaa aa00 aala lama aaaa aa00"), "Espuma": gol("9090 9999 9090 9900 9999 9099 9999 9000"), "Rabia": gol("lama aala lmla aa00 lala lama aaaa aa00"), "Todo el sistema": gol("9090 lala 9090 aa00 0909 llll 7777 aa00"), "Cortocircuito": gol("9000 0009 9000 0009 9090 9090 9999 9990"), "Fiebre": gol("0000 0000 9000 9000 9090 9090 9999 7777"), "Convulsión": ("x..x..x..x..x...",) * 7 + ("",)}, pan=0.32),
        Golpes("ride", "platillo", lambda v, k: im.plato_banda("ride", v, k % 4), {"La ola": gol("9a9a 9a9a 9a9a 9a90 9a9a 9a9a 9a9a 9000"), "La última descarga": gol("9a9a 0000 9a9a 0000 9a9a 0000 9999 0000")}, pan=-0.35),
        Golpes("platos", "platillo", lambda v, k: im.plato_banda("golpe", v, k % 4), {**{(s, 0): "X..............." for s in ("La mordida", "Espuma", "La ola", "Rabia", "Convulsión", "Todo el sistema", "La última descarga")}, **{(s, 4): "X..............." for s in ("La ola", "Rabia", "Todo el sistema", "La última descarga")}}, pan=-0.1),
        Golpes("mordiscos", "mordisco", lambda v, k: iv.mordisco(v, k % 5), {"La mordida": gol("0010 0000 0010 0001 0010 0000 0010 0010"), "Espuma": gol("0000 0100 0000 0010 0000 0100 0000 0010"), "Rabia": gol("0010 0001 0010 0010 0010 0001 0010 0010"), "Cortocircuito": gol("0100 1000 0100 1000 0101 0101 1010 0000"), "Todo el sistema": gol("0001 0000 0001 0000 0001 0000 0001 0010"), "Convulsión": ("............X...", "", "............X...", "", "......X.......X.", "......X.......X.", "", "X...............")}, zigzag=0.4),
        Golpes("espuma", "espuma", lambda v, k: iv.espuma(v, k % 8), {"Espuma": gol("00a0 0a0a 00aa 0a00 aa0a 0aa0 a0aa 0000"), "La mordida": gol("000a 0000 00a0 0000 000a 0000 00a0 0000"), "Rabia": gol("0a00 00a0 0a00 0000 00a0 0a00 a0a0 0000"), "Vuelve la fiebre": gol("0a00 0000 00a0 0000 0a00 0000 000a 0000")}, zigzag=0.7),
        Golpes("fallos", "glitch", lambda v, k: im.glitch(v, k % 6), {"Cortocircuito": gol("0050 a000 00a0 5000 00b0 b000 bbbb 0000"), "Convulsión": gol("0a00 00a0 0a00 00a0 a0a0 0a0a aaaa 0000"), "Todo el sistema": gol("000a 00a0 000a 0000 0a00 00a0 aaaa 0000"), "Miedo al agua": gol("0000 000a 0000 0a00 0000 00a0 0000 000a")}, zigzag=0.7),
    ), REPARTO),
    motivo=CORTO,
    registro={"guitarra de surf": (52, 94), "sintetizador": (52, 96), "guitarra distorsionada": (46, 84), "theremin": (60, 90), "caja de música": (64, 96), "bajo eléctrico": (28, 60), "sub": (28, 50), "neuro": (38, 66), "órgano mágico": (45, 80), "coro digital": (45, 82), "arpegiador": (58, 100), "guitarra apagada": (38, 64), "gruñido neuro": (46, 72)},
    ambiente=(
        fondo("fiebre", "fiebre", lambda c: iv.fiebre(c.p.n, 1, 175, 5), 0.7),
        fondo("zumbido", "zumbido", lambda c: im.zumbido_electrico(c.p.n, 28, 7, 60), 0.5),
        Golpes("dientes que castañean", "diente", lambda v, k: id_.colmillo(v, k % 5), {"Fiebre": gol("7000 0070 0700 0077 7070 0707 7777 0000"), "Miedo al agua": gol("7000 0000 0070 0000 0700 0000 0007 0000"), "Vuelve la fiebre": gol("0070 0000 7000 0000 0007 0000 0700 0070"), "Cortocircuito": gol("0000 7000 0000 7000 0000 0000 0000 0000"), "La ola": gol("0000 0000 0000 0007 0000 0000 0000 0007")}, pan=0.4, zigzag=0.4),
        sucesos("lo que mordió antes", "lejos", ("Miedo al agua", 0, 0, lambda: iv.runa(0.9, 0, 64), 0.8, -0.5), ("Miedo al agua", 1, 8, lambda: iv.haz(2.4, 0.7, -0.9, 0.9, 42), 0.6, 0.0), ("Miedo al agua", 2, 8, lambda: iv.runa(0.9, 1, 71), 0.7, 0.5), ("Miedo al agua", 4, 0, lambda: iv.pagina(0.9, 2, 0.8), 0.6, 0.6), ("Miedo al agua", 5, 8, lambda: iv.haz(2.4, 0.7, 0.9, -0.9, 45), 0.6, 0.0), ("Miedo al agua", 6, 0, lambda: iv.mordisco(0.8, 3), 0.5, -0.7),
                ("Fiebre", 1, 0, lambda: iv.mordisco(0.8, 1), 0.6, 0.7), ("Fiebre", 3, 0, lambda: iv.mordisco(0.8, 4), 0.6, -0.7), ("Vuelve la fiebre", 1, 0, lambda: iv.mordisco(0.8, 2), 0.5, -0.6), ("Vuelve la fiebre", 3, 0, lambda: iv.runa(0.9, 2, 65), 0.6, 0.6), ("Vuelve la fiebre", 5, 0, lambda: iv.mordisco(0.8, 0), 0.5, 0.7),
                ("Todo el sistema", 0, 0, lambda: iv.alarma(2.6, 0.8, 71, 0), 0.4, 0.5), ("Todo el sistema", 4, 0, lambda: iv.alarma(2.6, 0.8, 71, 1), 0.4, -0.5), ("Rabia", 3, 8, lambda: iv.alarma(1.3, 0.8, 71, 2), 0.35, 0.6)),
    ),
    climax=(
        llega("La mordida", lambda s: im.plato_banda("golpe", 0.8, 1)[:int(s * 44100)][::-1], 8.0, 0.35, golpe=lambda: [hondo(28, 1.0, 1, 0.42), (iv.mordisco(1.0, 0), 0.5)], redoble=lambda v, k: im.caja_banda(v, k % 5), patron=("x...x...x.x.xxxx",), gr=0.35),
        llega("Espuma", None, golpe=lambda: [hondo(28, 1.4, 2, 0.42), (iv.espuma(1.0, 1, 0.6), 0.3)]),
        llega("La ola", lambda s: im.plato_banda("golpe", 0.9, 2)[:int(s * 44100)][::-1], 10.0, 0.4, golpe=lambda: [hondo(33, 1.2, 3, 0.4), (iv.surf(57, 0.9, 1.0, 1), 0.4)]),
        llega("Cortocircuito", None, golpe=lambda: [hondo(28, 1.0, 4, 0.42), (im.descarga(1.0, 1, 0.8), 0.4)]),
        llega("Rabia", None, golpe=lambda: [hondo(28, 1.6, 5, 0.5), (im.descarga(1.0, 2, 0.7), 0.35), (iv.mordisco(1.0, 2), 0.5)]),
        llega("Miedo al agua", None, golpe=lambda: [hondo(28, 2.6, 6, 0.46), (im.lamina(0.8, 1, 1.6), 0.2)]),
        llega("Convulsión", lambda s: iv.haz(s, 0.9, -0.5, 0.5, 52), 16.0, 0.4, golpe=lambda: [hondo(28, 1.0, 7, 0.45), (im.descarga(1.0, 3, 0.6), 0.35)], redoble=lambda v, k: im.caja_banda(v, k % 5), patron=("x...x...xxxxxxxx",), gr=0.35),
        llega("Todo el sistema", None, golpe=lambda: [hondo(28, 1.8, 8, 0.5), (im.descarga(1.0, 4, 0.9), 0.35), (iv.runa(1.0, 3, 64), 0.4)]),
        llega("La última descarga", lambda s: im.plato_banda("golpe", 0.9, 3)[:int(s * 44100)][::-1], 10.0, 0.4, golpe=lambda: [hondo(33, 1.4, 9, 0.46), (iv.surf(57, 0.9, 1.0, 2), 0.4)]),
        llega("Vuelve la fiebre", None, golpe=lambda: [hondo(28, 2.0, 10, 0.4), (im.lamina(0.8, 3, 1.4), 0.2)]),
        llega("Fiebre", lambda s: iv.guitarra_al_reves(64, s, 0.8), 10.0, 0.25),
    ),
    mesa={
        "surf": canal(M, 0.0, "limpia", hueco=(260, 12000), eq=((2800, 2.0, 0.8),), sala=-15, tema=True), "surf final": canal(M, 0.0, "limpia", hueco=(280, 12000), eq=((2800, 2.0, 0.8),), sala=-15, tema=True), "cable pelado": canal(M, 0.0, "lead", hueco=(260, 9500), eco=-20, tema=True), "espuma eléctrica": canal(M, 0.0, "lead", hueco=(240, 8000), eco=-18, tema=True),
        "guitarra": canal(M, 0.0, "guitarra", hueco=(200, 8000), eco=-22, tema=True), "guitarra final": canal(M, 0.0, "guitarra", hueco=(200, 8000), eco=-22, tema=True), "doble de arriba": canal(M, -4.0, "lead", hueco=(700, 10500), pan=0.25), "convulsión": canal(M, 0.0, "guitarra", hueco=(170, 7500), tema=True), "miedo": canal(M, 0.0, "lead", hueco=(240, 8000), sala=-6, eco=-12, tema=True),
        "caja que tiembla": canal(M, -4.0, None, hueco=(400, 11000), pan=-0.35, sala=-8, eco=-12), "segunda cabeza": canal(M, -4.0, "lead", hueco=(180, 6000), pan=-0.4, cede=3),
        "bajo eléctrico": canal(B, 0.0, None, hueco=(65, 4200), eq=((110, 2.0, 0.9), (420, -2.5, 0.8), (1300, 1.0, 0.8)), ancho=0.0, sala=None, bombeo=0.4, cede=5), "sub": canal(B, -4.0, "sub", hueco=(28, 92)), "neuro": canal(B, -2.0, "neuro", hueco=(130, 3600)),
        "órgano enfermo": canal(R, -5.0, "pad", hueco=(200, 6500), sala=-16), "coro": canal(R, -6.0, "coro", ancho=1.5), "nervios": canal(R, -5.5, "arpegio", hueco=(420, 12000)),
        "bombo": canal(P, 1.0, "bombo", hueco=(36, 8000)), "bombo eléctrico": canal(P, -2.0, "bombo", hueco=(34, 5000)), "caja": canal(P, 0.5, "caja", sala=-17), "caja eléctrica": canal(P, -3.5, "caja"), "timbales de surf": canal(P, -2.5, "tambor", hueco=(70, 8000)), "charles": canal(P, -9.0, "agudos", hueco=(3500, 14500)), "ride": canal(P, -8.5, "agudos", hueco=(2200, 14000)), "platos": canal(P, -4.5, "platos", hueco=(900, 15500)),
        "mordiscos": canal(P, -2.0, None, hueco=(90, 9000), eq=((400, -1.5, 0.8), (2400, 2.0, 0.8)), sala=-16, cede=3, pico=15), "espuma": canal(P, -8.0, "agudos", hueco=(2000, 14000)), "fallos": canal(P, -6.0, None, hueco=(600, 9500), sala=-18, eco=-18),
        "púa": canal(C, 0.5, None, hueco=(85, 5400), eq=((130, 1.5, 0.9), (500, -2.0, 0.8)), ancho=1.35, sala=-28, bombeo=0.25, cede=4), "gruñido": canal(C, -2.0, None, hueco=(260, 4800), pan=-0.2, sala=-20, cede=4), "llegadas": canal(C, 0.0, "llegadas"),
        "fiebre": canal(A, -7.5, None, hueco=(260, 8000), ancho=1.3, sala=-18, cede=4), "zumbido": canal(A, -13.0, None, hueco=(50, 3000), ancho=1.2, sala=-20, cede=4), "dientes que castañean": canal(A, -4.5, "golpes lejanos", hueco=(600, 11000)), "lejos": canal(A, -3.5, None, hueco=(90, 8000), sala=-7, cede=2),
    },
    cortes={("La mordida", 3): "############....", ("La mordida", 7): "############....", ("Espuma", 3): "############....", ("Espuma", 7): "############....", ("Cortocircuito", 0): "##..##..###.####", ("Cortocircuito", 2): "##..##..###.####", ("Rabia", 3): "############....", ("Rabia", 4): "#######.########", ("Todo el sistema", 5): "##########..####", ("La última descarga", 4): "###.#######.####", ("Rabia", 7): "############....", ("Todo el sistema", 3): "############....", ("Todo el sistema", 7): "############....", ("La última descarga", 3): "############....", ("La última descarga", 7): "###.###.###....."},
    espacio=Espacio(salas={A: (2.8, 5500), R: (1.6, 7000), M: (1.4, 8000), B: (0.3, 1500), P: (0.8, 8500), C: (0.9, 7000)}, resonancias=((330, 0.5, 2), (466, 0.5, 2)), eco=3, bombeo=0.10, antes=0.016),
)
