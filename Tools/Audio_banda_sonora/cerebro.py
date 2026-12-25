"""
CEREBRO: LA TORRE DEL ARCHIMAGO (174 BPM a la mitad, Mi frigio dominante). 96 compases, 2 min 12 s.

La idea es un acertijo: la melodía vuelve siempre al Mi y cada vez salta más lejos. Cada lóbulo es un piso con su propio arpegio, y mientras
se sube el Mi no se mueve: es la armonía la que cambia de piso (Mi, Do, La menor, Do sostenido menor). Arriba suenan los cuatro a la vez.
"""
import compositor_v7 as cv
import instrumentos_digestivo as id_
import instrumentos_mundos as im
import instrumentos_nervioso as iv
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Voz, escrito, fijo, relativa, tema
from generar_musica_adaptativa import bombo, caja, sint_reese, sint_sub
from mesa_mundos import Espacio
from taller import arregla, callan, canal, en, figura, fondo, gol, hondo, llega, octavas, sucesos

ESCALA = {4, 5, 8, 9, 11, 0, 2}
REGLA = Motivo((0, 2, 4, 6, 8, 10, 12, 14), (2,) * 8, "R! b2 R 3 R 5 R 7")

FORMA = (
    Seccion("El pie de la torre", "Intro", 8, "E E F E Am E F E", fuerza=(0.70, 0.86)),
    Seccion("El acertijo", "A", 8, "E Am E F,E Am Dm F E", fuerza=(0.82, 0.90)),
    Seccion("Primer piso", "A", 8, "E E C C Am Am F E", fuerza=(0.88, 0.94)),
    Seccion("Segundo piso", "B", 8, "Am Dm G#dim Am F Dm E E", fuerza=(0.80, 0.90)),
    Seccion("Escalera de caracol", "B", 8, "E G Bb Db E C Am F", fuerza=(0.84, 0.96)),
    Seccion("Tercer piso", "A", 8, "C#m A C#m A Am F Am E", fuerza=(0.82, 0.90)),
    Seccion("El vértigo", "B", 8, "F E F E F F G#dim E", fuerza=(0.82, 0.98), pausa=(7, 6, 16)),
    Seccion("Cuarto piso", "A", 8, "E Am E Am C F E E", fuerza=(0.88, 0.95)),
    Seccion("La cima", "Clímax", 8, "E F Am E Dm C F E", fuerza=(1.0,)),
    Seccion("El archimago", "Clímax", 8, "E C Am C#m A F Dm E", fuerza=(1.0,)),
    Seccion("La respuesta", "B", 8, "E Am E Am F Dm E E", fuerza=(0.86, 0.74)),
    Seccion("Vuelta al pie", "Resolución", 8, "E E F E Am E F E", fuerza=(0.78, 0.68)),
)

TEMA = {
    "El pie de la torre": ("", "", "r/8 F5/2! E5/2 r/4", "", "r/8 E5/2! A5/2 C6/4", "B5/8 r/8", "r/4 A5/2 F5/2 C5/8", "r/8 E5/2! F5/2 E5/2 G#5/2"),
    "El acertijo": (
        "E5/2! F5/2 E5/2 G#5/2 E5/2 B5/2 E5/2 D6/2", "C6/6! B5/2 r/2 G#5/2 A5/4", "E5/2! D6/2 E5/2 B5/2 E5/2 G#5/2 E5/2 F5/2", "A5/2 F5/2 E5/8! r/4",
        "A5/2! B5/2 A5/2 C6/2 A5/2 E6/2 A5/2 F6/2", "D6/6! F5/2 r/2 A5/2 D6/4", "F5/2! C6/2 F5/2 A5/2 F5/2 E5/2 F5/2 C5/2", "G#5/2 B5/2 E5/8! r/4"),
    "Primer piso": (
        "E5/3! G#5/3 B5/2 E5/3! A5/3 G#5/2", "F5/3! G#5/3 D6/2 B5/4! r/4", "E5/3! G5/3 C6/2 E5/3! B5/3 G5/2", "A5/3! G5/3 E5/2 G5/4! r/4",
        "E5/3! A5/3 C6/2 E5/3! D6/3 C6/2", "B5/3! A5/3 E5/2 C6/4! r/4", "F5/3! A5/3 C6/2 F6/3! E6/3 C6/2", "D6/2! B5/2 G#5/2 F5/2 E5/4! r/4"),
    "Segundo piso": (
        "A4/4! C5/4 E5/6! D5/2", "F5/4! D5/4 A4/8", "B4/4! D5/4 F5/6! E5/2", "C5/10! r/2 A4/4", "C5/2! F5/2 A5/4 G#5/2 A5/2 F5/4", "D5/2! F5/2 A5/4 C6/2 A5/2 F5/4", "E5/2! G#5/2 B5/4 D6/4! B5/4", "G#5/8! r/8"),
    "Escalera de caracol": (      # el mismo escalón, cada vez una tercera más arriba; y luego, abajo de cuatro en cuatro
        "E5/1! G#5/1 B5/1 G#5/1 E5/1! B5/1 G#5/1 E5/1 F5/2! G#5/2 B5/4", "G5/1! B5/1 D6/1 B5/1 G5/1! D6/1 B5/1 G5/1 A5/2! B5/2 D6/4", "Bb5/1! D6/1 F6/1 D6/1 Bb5/1! F6/1 D6/1 Bb5/1 C6/2! D6/2 F6/4", "Db6/1! F6/1 Ab6/1 F6/1 Db6/1! Ab6/1 F6/1 Db6/1 Eb6/2! F6/2 Ab6/4",
        "G#6/2! E6/2 B5/2 G#5/2 E6/2! B5/2 G#5/2 E5/2", "G6/2! E6/2 C6/2 G5/2 E6/2! C6/2 G5/2 E5/2", "E6/2! C6/2 A5/2 E5/2 C6/2! A5/2 E5/2 C5/2", "A5/2! F5/2 C5/2 A4/2 F5/4! E5/4"),
    "Tercer piso": ("E5/6! C#5/2 G#5/8", "E5/6! A5/2 C#6/8", "E6/6! C#6/2 G#5/4 B5/4", "A5/12! r/4", "E5/6! C5/2 A5/8", "C6/6! D6/2 A5/4 F5/4", "E6/4! D6/4 C6/4 A5/4", "B5/12! r/4"),
    "El vértigo": (
        "F6/1! E6/1 r/6 F5/1! E5/1 r/6", "E6/1! D6/1 B5/1 G#5/1 r/4 E5/1! F5/1 G#5/1 B5/1 r/4", "r/4 C6/1! A5/1 F5/1 C5/1 r/4 A4/1! C5/1 F5/1 A5/1", "r/2 B5/2! G#5/2 E5/2 D5/2! B4/2 G#4/4",
        "A4/1! C5/1 F5/1 A5/1 C6/1! A5/1 F5/1 C5/1 A4/1! C5/1 F5/1 A5/1 C6/1! F6/1 r/2", "E6/3! C6/3 A5/2 F5/3! C5/3 A4/2", "B4/1! D5/1 F5/1 G#5/1 B5/1! D6/1 F6/1 G#6/1 F6/1! D6/1 B5/1 G#5/1 F5/1! D5/1 B4/1 D5/1", "E5/2! r/2 E6/2! r/10"),
    "Cuarto piso": (
        "B5/2! E6/2 G#6/4 F6/2 E6/2 B5/4", "C6/2! E6/2 A6/4 G#6/2 A6/2 E6/4", "D6/2! B5/2 G#5/4 B5/2 D6/2 E6/4", "C6/2! A5/2 E5/4 A5/2 C6/2 E6/4", "G6/3! E6/3 C6/2 G5/3! C6/3 E6/2", "F6/3! C6/3 A5/2 F5/3! A5/3 C6/2", "E6/2! D6/2 B5/2 G#5/2 F5/2! G#5/2 B5/2 D6/2", "E6/8! r/4 E5/2! F5/2"),
    "La cima": (
        "E6/2! F6/2 E6/2 G#6/2 E6/2! B5/2 E6/4", "F6/3! E6/1 C6/2 A5/2 C6/2! F6/2 A6/4", "G#6/2! A6/4 E6/2 C6/2! E6/2 A5/4", "B5/2! D6/2 E6/6! F6/2 G#6/4", "A6/4! F6/2 D6/2 F6/3! E6/1 D6/4", "G6/4! E6/2 C6/2 E6/3! D6/1 C6/4", "C6/1! D6/1 E6/1 F6/1 A5/2! C6/2 F6/2! A6/2 C6/2! F6/2", "E6/2! B5/2 G#5/2! E5/2 F5/1! G#5/1 B5/1 D6/1 E6/4!"),
    "El archimago": (
        "E5/4! G#5/4 B5/6! E6/2", "E6/4! G6/4 C6/8!", "E6/4! A5/4 C6/6! E6/2", "G#6/6! E6/2 C#6/8", "E6/2! C#6/2 A5/4 C#6/2! E6/2 A6/4", "A6/2! F6/2 C6/4 F6/2! A6/2 C6/4", "F6/3! E6/1 D6/4 A5/3! D6/1 F6/4", "E6/2! G#6/2 B6/4! G#6/2 E6/2 r/4"),
    "La respuesta": (      # el acertijo, leído al revés
        "D6/2! E5/2 B5/2 E5/2 G#5/2 E5/2 F5/2 E5/2", "A5/6! C6/2 E5/8", "F5/2! E5/2 G#5/2 E5/2 B5/2 E5/2 D6/2 E5/2", "E6/6! C6/2 A5/8", "A5/4 F5/4 C5/8", "D5/4 A5/4 F5/8", "B4/4 G#4/4 E5/8!", "r/8 E5/2 F5/2 E5/4"),
    "Vuelta al pie": ("E5/2! F5/2 r/12", "r/8 E5/2! G#5/2 r/4", "r/4 A5/2 F5/2 r/8", "E5/2! B5/2 r/12", "r/8 C6/2! A5/2 r/4", "E5/2! D6/2 B5/4 r/8", "r/4 C6/2 A5/2 F5/8", "E5/12! r/4"),
}
PREGUNTA = {      # el acertijo entero, por debajo, cuando ya se sabe la respuesta
    "El archimago": ("E4/2! F4/2 E4/2 G#4/2 E4/2 B4/2 E4/2 D5/2", "E4/2! F4/2 E4/2 G4/2 E4/2 C5/2 E4/2 B4/2", "E4/2! C5/2 E4/2 B4/2 E4/2 A4/2 E4/2 C4/2", "E4/2! C#5/2 E4/2 B4/2 E4/2 G#4/2 E4/2 C#4/2",
                     "E4/2! E5/2 E4/2 C#5/2 E4/2 B4/2 E4/2 A4/2", "F4/2! A4/2 F4/2 C5/2 F4/2 E5/2 F4/2 C5/2", "F4/2! D5/2 F4/2 A4/2 F4/2 E4/2 F4/2 D4/2", "E4/2! D5/2 E4/2 B4/2 E4/2 G#4/2 r/4"),
    "La cima": ("", "r/8 A4/2! C5/2 F5/4", "", "r/8 B4/2! D5/2 G#5/4", "", "r/8 G4/2! C5/2 E5/4", "", "")}
SUSURRO = {"Primer piso": ("", "r/8 F5/2 E5/2 B4/4", "", "r/8 A5/2 G5/2 E5/4", "", "r/8 E5/2 C5/2 A4/4", "", ""), "El acertijo": ("", "r/8 E5/4 C5/4", "", "r/4 C5/4 B4/8", "", "r/8 F5/4 D5/4", "", "r/4 D5/4 B4/8"),
           "Cuarto piso": ("r/8 E5/8", "r/8 C5/8", "r/8 B4/8", "r/8 E5/8", "E5/8 G5/8", "F5/8 C5/8", "B4/8 D5/8", "G#4/16")}


def _neuro(*compases):
    """El bajo que muerde: (paso, largo, grado, movimiento del filtro) escrito como 'paso.largo.grado.mov'."""
    sale = []
    for c in compases:
        sale.append([(float(a), float(b), g, int(m)) for a, b, g, m in (x.split(".") for x in c.split())])
    return lambda i: sale[i % len(sale)]


NEURO = {
    "Primer piso": _neuro("0.3.R!.0 6.2.R.3 10.2.b2.3 12.4.R.1", "0.2.R!.3 3.2.R.3 8.6.R.2", "0.3.R!.0 6.2.R.3 10.2.5.3 12.4.R.1", "0.2.R!.3 4.2.R+12.3 8.3.5.0 12.4.R.4", "0.3.R!.1 6.2.3.3 10.6.R.2", "0.2.R!.3 3.3.R.0 8.2.5.3 11.5.R.1", "0.4.R!.0 6.2.R.3 8.4.3.1 14.2.5.3", "0.2.R!.3 4.2.R.3 8.2.R+12.3 10.6.R.2"),
    "Escalera de caracol": _neuro("0.8.R!.1 8.8.R.2", "0.8.R!.1 8.4.R.2 12.4.5.3", "0.8.R!.2 8.8.R.4", "0.4.R!.2 4.4.5.2 8.8.R.4", "0.6.R!.0 6.2.R.3 8.8.R.1", "0.6.R!.0 8.4.5.2 12.4.R.2", "0.4.R!.3 4.4.R.2 8.8.5.1", "0.4.R!.2 4.4.R.2 8.4.5.4 12.4.R.4"),
    "El vértigo": _neuro("0.2.R!.3 8.2.R.3", "0.3.R!.0 8.3.R.0", "0.2.R!.3 6.2.5.3 8.2.R.3 14.2.5.3", "2.2.R!.3 6.2.R.3 8.6.R.2", "0.4.R!.2 4.4.R.2 8.4.R.4 12.4.R.4", "0.3.R!.3 3.3.R.3 6.2.R.3 8.3.5.3 11.3.5.3 14.2.3.3", "0.8.R!.4 8.8.R.4", "0.2.R!.3 4.2.R!.3"),
    "La cima": _neuro("0.3.R!.0 3.3.R.3 6.2.R+12.3 8.4.R.2 14.2.5.3", "0.2.R!.3 3.2.R.3 6.4.R.1 11.2.5.3 13.3.R.0", "0.4.R!.2 6.2.R+12.3 8.3.R.0 12.2.5.3 14.2.3.3", "0.2.R!.3 2.2.R.3 6.2.b2.3 8.8.R.4", "0.3.R!.0 4.4.5.2 8.3.R.0 12.4.R+12.4", "0.3.R!.3 3.3.5.3 6.2.R.3 8.6.R.2 14.2.5.3", "0.4.R!.1 6.2.R.3 8.4.3.1 14.2.5.3", "0.2.R!.3 4.2.R!.3 8.2.R!.3 12.4.R!.4"),
    "El archimago": _neuro("0.6.R!.1 6.2.R.3 8.6.R.2 14.2.5.3", "0.4.R!.2 4.2.R.3 8.4.5.2 12.4.R.4", "0.6.R!.0 6.2.R+12.3 8.4.R.2 12.4.3.1", "0.4.R!.4 6.2.R.3 8.8.R.2", "0.3.R!.3 3.3.R.3 6.4.5.1 12.4.R.2", "0.6.R!.1 8.3.R.0 11.3.5.0 14.2.R.3", "0.4.R!.2 4.4.3.2 8.4.5.2 12.4.R.4", "0.2.R!.3 4.2.R!.3 8.4.R!.4"),
}
SUB = {s: ("R! - - - - - - - - - - - - - r r", "R! - - - - - r r R - - - - - 5 -") for s in ("El acertijo", "Primer piso", "Tercer piso", "Cuarto piso", "La cima", "El archimago", "Escalera de caracol")} | {
    "El pie de la torre": ("R! - - - - - - - - - - - - - - -", "", "R! - - - - - - - - - - - - - - -", ""), "Segundo piso": ("R! - - - - - r r 5 - - - - - r r", "R! - - - - - - - - - 3 - 2 - R -"), "El vértigo": ("R! - - - r r r r R - - - r r r r",), "La respuesta": ("R! - - - - - - - - - - - r r r r",), "Vuelta al pie": ("R! - - - - - - - - - - - - - - -", "")}
CAMINA = {      # el bajo eléctrico piensa en voz alta
    "El acertijo": ("R! r r R r r b2 r R r r 5 r r 3 r", "R! r r R r r 3 r 5 r r 3 r r 2 r", "R! r r 5 r r 7 r R+12 r r 7 r r 5 r", "R! r r R r r 5 r R! r r r r r r r", "R! r r 3 r r 5 r R+12 r r 5 r r 3 r", "R! r r R r r 3 r 5 r r 3 r r R r", "R! r r 5 r r 3 r R r r 3 r r 5 r", "R! r r r R r r r R! r r 3 5 r 7 r"),
    "Segundo piso": ("R! r r r R r 3 r 5 r r r 3 r R r", "R! r r r R r 3 r 5 r r r 3 r 2 r", "R! r r r 3 r 5 r R+12 r r r 5 r 3 r", "R! r r r R r r r r r 5 r 6 r 7 r", "R! r 3 r 5 r 6 r R+12 r 6 r 5 r 3 r", "R! r 3 r 5 r 7 r R+12 r 7 r 5 r 3 r", "R! r b2 r R r 3 r 5 r 7 r 5 r 3 r", "R! r r r R! r r r R r r r r r r r"),
    "Tercer piso": ("R! - - - - - r r R - - 5 - - 3 -", "R! - - - - - r r 5 - - 3 - - R -", "R! - - - - - r r R - - 3 - - 5 -", "R! - - - - - - - r r 5 - 3 - 2 -", "R! - - - - - r r 5 - - R - - 3 -", "R! - - - - - r r 5 - - 3 - - 2 -", "R! - - - 3 - - - 5 - - - 7 - - -", "R! - - - - - - - r r r r r r r r"),
    "Cuarto piso": ("R! r R r r r R r r r R r 3 r 5 r", "R! r R r r r 3 r r r 5 r 3 r R r", "R! r R r r r 5 r r r 7 r 5 r 3 r", "R! r R r r r R r 5 r r r 3 r 2 r", "R! r R r r r 3 r r r 5 r R+12 r 5 r", "R! r R r r r 5 r r r 5 r 3 r R r", "R! r b2 r R r 3 r 5 r 3 r b2 r R r", "R! r r r R r r r r r r r R r b2 r"),
}
RIFF = {      # la guitarra apagada: solo enciende las runas, no manda
    "Primer piso": en("2468", ("R! R r R r R R r R! R r b2 r R r r", "R! R r R r R R r 5! 5 r 3 r R r r", "R! R r R r R R r 3! 3 r 5 r R r r", "R! R r R r R R r R! b2 R r 5! 3 b2 R")),
    "La cima": ("R! R R r R R b2 r R! R R r 5 r 3 r", "R! R r R R r R R! r R R r 3! 3 r 5", "R! r R R r R R r 5! r 5 5 r 3 3 r", "R! R r R! R r b2! r R! R R R 5! 5 3 b2", "R! R R r R R 3 r 5! 5 5 r R r 3 r", "R! R r R R r 5 5! r 5 3 r R! R r R", "R! r R R r 3 3 r 5! r 5 5 r 3 3 R", "R! r r r R! r r r R! r r r 5! 3 b2 R"),
    "El archimago": en("1357", ("R! r r R r r R r r R! r r R r 5 r", "R! r r R r r 3 r r 5! r r 3 r R r")), "El vértigo": en("4567", ("r r R! R r r R! R r r R! R r r R! R", "R! R r R! R r R! R r R! R r R! R 5 3")), "Escalera de caracol": en("5678", ("R! r r r R r r r R! r r r R r R r", "R! r R r R! r R r R! r R r 5! r 5 r"))}

PISOS = {      # el arpegio de cada piso, en siete más nueve
    "El pie de la torre": figura("0.1.2.3.2.1.0.1.", "0.1.2.3.4.3.2.1.", "0.1.2.3.2.1.0.2.", "0.2.1.3.2.4.3.1.", v=0.5),
    "Primer piso": en("13567", figura("0123210123432102", "0212031302123021", "0132013201320132", "0.21.32.13.24.31", v=0.54)),
    "Segundo piso": figura("0..1..2..3..2.1.", "..3..2..1..0....", v=0.48),
    "Cuarto piso": en("12478", figura("0246420246864202", "7531357531357135", "0.4.2.6.4.7.5.3.", "0415263748372615".replace("8", "7"), v=0.5)),
    "La cima": en("13578", figura("0123210123432102", "7654345678765434".replace("8", "7"), "0246420246764202", "7531357531357135", v=0.52)),
    "El archimago": en("2468", figura("0246753102467531", "0123456765432101", v=0.52)),
    "La respuesta": figura("..3...2...1...0.", "....3.....2.....", "..2...3...1...2.", "0.......1.......", v=0.46), "Vuelta al pie": figura("0.1.2.3.2.1.0.1.", "........0.1.2.1.", "0.1.2.3.4.3.2.1.", "................", v=0.46),
}

REPARTO = {      # quién toca en cada compás de cada piso
    "El acertijo": {"bombo": "1345678", "caja": "245678", "charles": "2367"},
    "Primer piso": {"golpe electrónico": "1356", "caja": "1235678", "charles": "2467"},
    "Escalera de caracol": {"bombo": "1345678", "golpe electrónico": "12378", "caja": "5678", "charles": "3478"},
    "Tercer piso": {"bombo": "35678", "caja": "34678", "charles": "5678", "ride": "1234"},
    "El vértigo": {"caja": "2467", "charles": "567", "fallos": "12348"},
    "Cuarto piso": {"bombo": "1245678", "caja": "1235678", "charles": "3478"},
    "La cima": {"bombo": "1245678", "golpe electrónico": "124567", "caja": "1245678", "charles": "157", "ride": "246"},
    "El archimago": {"bombo": "1234678", "golpe electrónico": "12678", "caja": "1234678", "charles": "1267", "ride": "356"},
}

CEREBRO = Mundo(
    nombre="Nervioso_Cerebro", base="", bpm=174, tonica=4, escala=frozenset(ESCALA), titulo="La torre del archimago",
    idea="una torre que piensa: cuatro pisos, cuatro acertijos, y el mismo Mi en todos", forma=FORMA, tema=TEMA,
    protagonistas=(
        Voz("arpegio solo", "arpegiador", lambda nt, d, v: iv.arpegiador(nt.midi, d, v, 0.62, nt.i % 3), tema("El pie de la torre", "El acertijo", "Escalera de caracol", "El vértigo", "Vuelta al pie"), vel=0.82, puerta=0.9, tema=True),
        Linea("voz del acertijo", "sintetizador", lambda c: cv.sint_lead("cuadrada", 900.0, 3.2, ataque=0.006, caida=0.22, sosten=0.45, vib_cents=9.0), tema("Primer piso"), puerta=0.84, tema=True),
        Voz("órgano solo", "órgano mágico", lambda nt, d, v: iv.organo_magico(nt.midi, d, v, nt.i % 2, 0.7), tema("Segundo piso", "El archimago"), vel=0.84, puerta=0.97, tema=True),
        Voz("coro solo", "coro digital", lambda nt, d, v: iv.coro_digital(nt.midi, d, v, "o", nt.i % 2, 0.10, "a"), tema("Tercer piso"), vel=0.86, puerta=0.98, tema=True),
        Voz("armónicos", "armónicos de guitarra", lambda nt, d, v: iv.armonico(nt.midi, round(d + 0.15, 3), v, nt.i % 3), tema("Cuarto piso", "La respuesta"), vel=0.84, humano=4.0, tema=True),
        Frase("guitarra", "guitarra distorsionada", vm.guitarra(gana=13, vibra=28.0), octavas(tema("La cima"), 0), tema=True),
        Voz("doble de arriba", "arpegiador", lambda nt, d, v: iv.arpegiador(nt.midi, d, v, 0.8, 1), tema("La cima", "El archimago"), vel=0.7, puerta=0.7),
        Voz("pregunta", "arpegiador", lambda nt, d, v: iv.arpegiador(nt.midi, d, v, 0.45, 2), escrito(PREGUNTA), vel=0.78, puerta=0.86),
        Voz("susurro", "coro digital", lambda nt, d, v: iv.coro_digital(nt.midi, d, v, "u", nt.i % 2, 0.12), escrito(SUSURRO), vel=0.66),
        Frase("bajo eléctrico", "bajo eléctrico", vm.bajo(), relativa(CAMINA, 28, ESCALA)),
        Linea("sub", "sub", lambda c: sint_sub, relativa(callan(SUB, El_acertijo="134578", Tercer_piso="1345678", La_cima="1245678", El_archimago="1234678"), 28, ESCALA), puerta=0.94),
        Linea("neuro", "neuro", lambda c: sint_reese(c.p, 150.0, 1700.0, 2.4, 2.4, 5200), relativa(callan(NEURO, Primer_piso="1235678", La_cima="1245678", El_archimago="1234678"), 40, ESCALA), puerta=0.92),
    ),
    secundarios=(
        Acordes("arpegio del piso", "arpegiador", lambda nt, d, v: iv.arpegiador(nt.midi, d, v, 0.35, nt.i % 3), PISOS, entre=(59, 76), n=4, abre=0.55, puerta=1.0),
        Acordes("órgano", "órgano mágico", lambda nt, d, v: iv.organo_magico(nt.midi, d, v, nt.voz, 0.3), {"El acertijo": figura("*-----..*-......", "*-----------....", v=0.5), "Primer piso": figura("*...*..*....*...", "..*..*....*..*..", v=0.52), "Escalera de caracol": None, "La cima": figura("*---*---*---*---", "*-------*---*---", v=0.52), "El vértigo": figura("*-......*-......", "*-..............", "*-....*-*-....*-", "..*...*.*-------", "*---*---*---*---", "*-.*-.*-*-.*-.*-", "****************", "*...*...", v=0.55)}, entre=(52, 69), n=3, vel=0.55, abre=0.5),
        Acordes("coro", "coro digital", lambda nt, d, v: iv.coro_digital(nt.midi, d, v, ("u", "o", "a")[nt.voz % 3] if nt.seccion in ("La cima", "El archimago") else "u", nt.voz, 0.28), {"El pie de la torre": figura("", "", "*---------------", "*-----------....", "", "", "*---------------", "*-----------....", v=0.5), "Tercer piso": None, "La cima": None, "El archimago": None, "La respuesta": figura("*---------------", "*-----------....", v=0.5), "Segundo piso": figura("", "", "", "", "*---------------", "*---------------", "*---------------", "*-------........", v=0.5), "Vuelta al pie": figura("", "", "*---------------", "", "*---------------", "", "", "*-----------....", v=0.46)},
                entre=(52, 72), n=4, vel=0.58, abre=0.35, cola=0.1),
        Acordes("guitarra limpia", "guitarra limpia", lambda nt, d, v: im.guitarra_limpia(nt.midi, d, v), {"Tercer piso": figura("0..1..2..3..2.1.", "0..2..1..3..1.2.", v=0.52), "El archimago": figura("*---------------", "*-------*-------", v=0.6), "La respuesta": figura("0---1---2---3---", v=0.5), "El acertijo": figura("", "0..1..2.3.......", "", "0..2..1.3.......", v=0.5)}, entre=(52, 71), n=4, vel=0.6, cola=0.3, abre=0.55, humano=4.0),
        Frase("riff", "guitarra apagada", vm.guitarra(lambda nt: (0, 7, 12) if nt.acento else (0, 7), gana=22, tomas=2, abre=0.9, puerta=0.9, pua=2.0, hueco=4.0, apagada=lambda nt: not nt.acento), relativa(RIFF, 40, ESCALA)),
        Linea("gruñido", "gruñido neuro", lambda c: sint_reese(c.p, 380.0, 2500.0, 3.0, 2.8), relativa({"La cima": lambda i: [(12, 4, "R", 4)] if i % 2 == 1 else [], "El archimago": lambda i: [(8, 3, "5", 2), (13, 3, "R", 4)] if i % 2 == 0 else [], "El vértigo": lambda i: [(8, 4, "R", 2)] if i in (1, 3, 5) else [], "Primer piso": lambda i: [(13, 3, "R", 4)] if i in (1, 3, 5) else []}, 48, ESCALA), puerta=0.85),
        Acordes("chispas de tinta", "pulso digital", lambda nt, d, v: im.pulso_digital(nt.midi, 0.07, v), {"Primer piso": en("2468", figura("..01..12..23..32", v=0.55)), "Escalera de caracol": figura("0123012301230123", "3210321032103210", "0213021302130213", "3120312031203120", v=0.5), "La cima": en("2468", figura("0.12.32.0.23.12.", "3.21.01.3.10.21.", v=0.6)), "El archimago": en("1357", figura("01230123.1230123", "3210.2103210.210", v=0.56)), "El vértigo": en("5678", figura("0.1.2.3.0.1.2.3.", "0123012301230123", "3210321032103210", "0123", v=0.56)), "Cuarto piso": en("3567", figura("3.2.1.0.3.2.1.0.", "..3...2...1...0.", v=0.5)), "Segundo piso": en("5678", figura("....0.1.....2.3.", v=0.5)), "Tercer piso": en("3478", figura("..0...1...2...3.", v=0.46)), "El acertijo": en("4", figura("........01232101", v=0.5))}, entre=(71, 90), n=4, abre=0.7),
    ),
    percusion=arregla((
        Golpes("bombo", "bombo", lambda v, k: im.bombo_banda(v, k % 4), {
            "El pie de la torre": gol("0000 0000 0000 0000 1000 0000 1000 0010"), "El acertijo": gol("1000 1005 1000 1090 1005 1000 1090 1050"), "Primer piso": gol("3005 1050 3050 1500 3005 1059 3050 5110"), "Segundo piso": gol("1000 0000 1000 0009 1000 1000 1090 1000"), "Escalera de caracol": gol("1005 1005 1050 1059 1505 1505 1h05 1h1h"),
            "Tercer piso": gol("1000 1000 1005 1000 1000 1005 1090 1000"), "El vértigo": gol("1010 1009 1510 0511 1111 A4w1 hhhh 1100"), "Cuarto piso": gol("1500 1005 1500 1050 3500 3050 1505 1000"), "La cima": gol("3015 1050 3050 1505 3005 1550 3055 1h1h"), "El archimago": gol("3050 1505 3055 1005 3050 1h05 1051 1110"), "La respuesta": gol("1000 0000 1000 0000 1000 1000 0000 0000"), "Vuelta al pie": gol("0000 1000 0000 0000 1000 0000 1000 0000")}, bombo=True),
        Golpes("golpe electrónico", "bombo", fijo(bombo("dnb")), {"Primer piso": gol("1000 1000 1000 1500 1000 1000 1000 0110"), "La cima": gol("1005 1000 1050 1005 1005 1050 1005 1h1h"), "El archimago": gol("1050 1005 1055 1005 1050 1505 1051 1110"), "Escalera de caracol": gol("1000 1000 1000 1000 1505 1505 1h05 1h1h"), "El vértigo": gol("1010 1000 1010 0011 1111 1001 hhhh 1100")}),
        Golpes("caja", "caja", lambda v, k: im.caja_banda(v, k % 5), {      # a la mitad: cae en el tercer tiempo
            "El acertijo": gol("0010 0010 0o10 001o 0010 0o10 0010 00M7"), "Primer piso": gol("0o1o 0o10 001U o010 0o1o 0R10 0o1o 00Mi"), "Segundo piso": gol("0000 0000 0000 0000 0010 001o 0010 0077"), "Escalera de caracol": gol("0010 001o 0010 0o1o 0o10 0o1x 0010 xx7i"), "Tercer piso": gol("0010 0010 001o 0010 0010 001o 0010 009f"),
            "El vértigo": gol("0010 001o 0010 001s 0101 010x xxxx M700"), "Cuarto piso": gol("0o1o 0010 0o1U 001o 0o1o 0o10 001x 00sK"), "La cima": gol("0o1o 0o1U 0R1o 0o1K 0o1o 0T1o 0o1U 0101"), "El archimago": gol("0101 01o1 0o0g 0010 0101 01s1 0T0T 1M70")}, pan=0.03),
        Golpes("charles", "platillo", lambda v, k: im.plato_banda("abierto" if k % 7 == 6 else "cerrado", v, k % 4), {
            "El acertijo": gol("9090 9099 9a90 9090 9099 9090 a9a0 9900"), "Primer piso": gol("aaaa aa9a a9aa aaa0 aaaa lama aa9a aa00"), "Escalera de caracol": gol("9999 9999 aaaa aaaa lama aala mama 7770"), "Tercer piso": gol("9090 9999 9090 9990 9090 999a 9999 9900"), "Cuarto piso": gol("ycyc aaaa ycyc aaya yyaa ycya aaaa 7700"),
            "La cima": gol("aaaa 0000 aaaa 0a0a 7777 0000 a0a0 aa00"), "El archimago": gol("aala lama aaal 9090 lala aama lama 9900"), "El vértigo": gol("9000 9009 9090 0999 aaaa bcba 7777 9000"), "Segundo piso": gol("0000 0090 0000 0090 9090 9090 9999 9000")}, pan=0.3),
        Golpes("ride", "platillo", lambda v, k: im.plato_banda("ride", v, k % 4), {"La cima": gol("0000 9999 0000 9990 0000 9999 9999 0000"), "Tercer piso": gol("9099 9099 9990 9099 9099 9990 9099 9000"), "El archimago": gol("9999 9a99 9999 0000 9999 99a9 9999 0000")}, pan=-0.35),
        Golpes("runas", "runa", lambda v, k: iv.runa(v, k % 4, (64, 71, 76, 68)[k % 4]), {      # una runa se enciende en cada piso
            "El acertijo": gol("1000 0000 0010 0000 1000 0000 0010 0000"), "Primer piso": gol("1000 0000 0000 0000 1000 0000 0000 0010"), "Segundo piso": gol("1000 0000 1000 0000 1000 0000 1000 0010"), "Escalera de caracol": gol("1000 1000 1000 1000 1000 1000 1000 1010"), "Tercer piso": gol("1000 0000 0000 0010 1000 0000 0000 0000"),
            "Cuarto piso": gol("1000 0000 1000 0000 1000 0000 1000 0000"), "La cima": gol("1000 0000 1000 0000 1000 0000 1000 0000"), "El archimago": gol("1000 1000 1000 1000 1000 1000 1000 1000"), "El vértigo": gol("1000 1000 1000 0010 1000 1000 1000 1000")}, zigzag=0.25),
        Golpes("fallos", "glitch", lambda v, k: im.glitch(v, k % 6), {"Primer piso": gol("000a 0000 0a00 0000 00a0 0000 000a 0b0b"), "Escalera de caracol": gol("0050 0500 0005 5050 0505 5005 0550 5555"), "La cima": gol("000a 0050 0000 05a0 0000 00a5 5000 b0b0"), "El vértigo": gol("0a00 00a0 a000 0a0a aa00 00aa aaaa a000"), "Cuarto piso": gol("0005 0000 0050 0000 0500 0000 0005 0b00")}, zigzag=0.7),
        Golpes("platos", "platillo", lambda v, k: im.plato_banda("golpe", v, k % 4), {**{(s, 0): "X..............." for s in ("Primer piso", "Escalera de caracol", "Cuarto piso", "La cima", "El archimago")}, ("La cima", 4): "X...............", ("El archimago", 4): "X...............", ("El vértigo", 4): "x..............."}, pan=-0.1),
    ), REPARTO),
    motivo=REGLA,
    registro={"arpegiador": (47, 101), "sintetizador": (55, 92), "órgano mágico": (45, 96), "coro digital": (45, 92), "armónicos de guitarra": (55, 96), "guitarra distorsionada": (52, 94), "bajo eléctrico": (28, 60), "sub": (28, 48), "neuro": (38, 66), "guitarra limpia": (45, 88), "guitarra apagada": (38, 62), "gruñido neuro": (46, 72), "pulso digital": (64, 104)},
    ambiente=(
        fondo("torre", "torre", lambda c: iv.torre(c.p.n, 1, 4), 0.7),
        Golpes("mecanismo", "engranaje", lambda v, k: id_.tic(v, (0, 3, 6, 1)[k % 4]), {      # la torre piensa: cada piso tiene su reloj
            "El pie de la torre": gol("9000 0090 0009 0000 9090 0009 9009 9099"), "El acertijo": gol("9099 0909 9090 0a00 9909 9090 0909 9900"), "Primer piso": gol("b5b0 5b05 b5a0 0b5a b5b5 05b0 b05a 9990"), "Segundo piso": gol("9000 0900 0090 0009 9090 0909 9999 9000"), "Escalera de caracol": gol("9999 9999 aaaa aaaa 9a9a a9a9 aaaa 7777"),
            "Tercer piso": gol("9009 0090 0900 9000 9009 0090 0900 9000"), "El vértigo": gol("9090 9999 9090 aaaa aaaa bcba 7777 9000"), "Cuarto piso": gol("a0a0 0a0a a0a9 0a90 aa0a 0aa0 a9a9 9000"), "La cima": gol("aaaa 9a9a aa9a a9a0 aaaa 9a9a aaaa 9000"), "El archimago": gol("9999 9090 9999 9900 9999 9090 9999 9000"), "La respuesta": gol("9000 0090 0900 0009 9000 0000 0090 0000"), "Vuelta al pie": gol("0090 9000 0000 0900 0009 0000 9000 0000")}, pan=0.45, zigzag=0.25),
        sucesos("runas lejanas", "lejos", *((s, cc, p, (lambda k=k, m=m: iv.runa(0.8, k, m)), 0.8, pan) for k, (s, cc, p, m, pan) in enumerate((("El pie de la torre", 0, 0, 64, 0.0), ("El pie de la torre", 2, 0, 65, 0.6), ("El pie de la torre", 4, 0, 69, -0.6), ("El pie de la torre", 6, 0, 65, 0.4), ("El acertijo", 3, 8, 64, -0.5), ("Segundo piso", 1, 8, 62, 0.6), ("Segundo piso", 3, 8, 69, -0.6),
                 ("Tercer piso", 3, 8, 73, 0.6), ("Tercer piso", 7, 8, 71, -0.6), ("La respuesta", 1, 0, 69, 0.5), ("La respuesta", 4, 0, 65, -0.5), ("La respuesta", 6, 0, 64, 0.0), ("Vuelta al pie", 1, 0, 64, 0.5), ("Vuelta al pie", 4, 0, 69, -0.5), ("Vuelta al pie", 7, 0, 64, 0.0)))),
                ("Segundo piso", 0, 0, lambda: iv.haz(2.6, 0.6, 0.9, -0.9, 45), 0.4, 0.0), ("Escalera de caracol", 0, 0, lambda: iv.haz(2.6, 0.7, -0.9, 0.9, 52), 0.45, 0.0), ("Escalera de caracol", 4, 0, lambda: iv.haz(2.6, 0.7, 0.9, -0.9, 52), 0.45, 0.0)),
    ),
    climax=(
        llega("El acertijo", lambda s: im.plato_banda("golpe", 0.8, 1)[:int(s * 44100)][::-1], 8.0, 0.3, golpe=lambda: [hondo(28, 1.2, 1, 0.32)]),
        llega("Primer piso", None, golpe=lambda: [hondo(28, 1.0, 2, 0.36)], redoble=lambda v, k: im.caja_banda(v, k % 5), patron=("........x.x.xxxx",), gr=0.35),
        llega("Segundo piso", None, golpe=lambda: [hondo(21, 2.0, 3, 0.42)]),
        llega("Escalera de caracol", lambda s: iv.haz(s, 0.9, -0.9, 0.2, 52), 16.0, 0.4, golpe=lambda: [hondo(28, 1.0, 4, 0.35)]),
        llega("Tercer piso", None, golpe=lambda: [hondo(25, 1.8, 5, 0.4), (iv.runa(1.0, 2, 73), 0.5)]),
        llega("El vértigo", lambda s: im.plato_banda("golpe", 0.8, 2)[:int(s * 44100)][::-1], 10.0, 0.35, golpe=lambda: [hondo(29, 1.2, 6, 0.4)]),
        llega("Cuarto piso", None, golpe=lambda: [hondo(28, 1.6, 7, 0.45), (iv.runa(1.0, 1, 76), 0.5), (im.descarga(0.9, 1, 0.8), 0.25)]),
        llega("La cima", lambda s: iv.haz(s, 1.0, -0.6, 0.6, 64), 24.0, 0.5, golpe=lambda: [hondo(28, 1.8, 8, 0.48), (im.descarga(1.0, 2, 0.9), 0.3)], redoble=lambda v, k: im.caja_banda(v, k % 5), patron=("x...x...x.x.xxxx",), gr=0.4),
        llega("El archimago", lambda s: im.plato_banda("golpe", 0.9, 3)[:int(s * 44100)][::-1], 14.0, 0.4, golpe=lambda: [hondo(28, 2.0, 9, 0.48), (iv.runa(1.0, 0, 64), 0.6), (im.lamina(0.8, 2, 1.6), 0.25)]),
        llega("La respuesta", None, golpe=lambda: [hondo(28, 1.8, 10, 0.36)]),
        llega("El pie de la torre", lambda s: iv.haz(s, 0.7, 0.6, -0.6, 52), 14.0, 0.25),
    ),
    mesa={
        "arpegio solo": canal(M, 0.0, "lead", hueco=(260, 11000), eco=-14, tema=True), "voz del acertijo": canal(M, 0.0, "lead", eco=-18, tema=True), "órgano solo": canal(M, 0.0, None, hueco=(200, 9000), eq=((1400, 1.5, 0.9),), sala=-12, eco=-22, tema=True), "coro solo": canal(M, 0.0, "coro", ancho=0.9, sala=-8, cede=0, eco=-18, tema=True),
        "armónicos": canal(M, 0.0, "limpia", hueco=(280, 12000), sala=-10, eco=-14, tema=True), "guitarra": canal(M, 0.0, "guitarra", hueco=(240, 8500), eco=-20, tema=True), "doble de arriba": canal(M, -0.5, "arpegio", hueco=(900, 13000), pan=0.35), "pregunta": canal(M, -4.5, "arpegio", hueco=(240, 8000), pan=-0.3, cede=3), "susurro": canal(M, -6.5, "coro", hueco=(300, 6000), pan=0.35),
        "bajo eléctrico": canal(B, -0.5, None, hueco=(70, 3600), eq=((110, 2.0, 0.9), (420, -3.0, 0.8), (1100, -1.0, 0.8)), ancho=0.0, sala=None, bombeo=0.35, cede=5), "sub": canal(B, -4.0, "sub", hueco=(28, 90)), "neuro": canal(B, -1.5, "neuro"),
        "arpegio del piso": canal(R, -5.0, "arpegio", hueco=(240, 11000)), "órgano": canal(R, -7.5, "pad", hueco=(180, 5000)), "coro": canal(R, -6.0, "coro", ancho=1.5), "guitarra limpia": canal(R, -6.0, "limpia", hueco=(180, 8000), ancho=1.4, cede=4),
        "bombo": canal(P, 1.0, "bombo", hueco=(36, 8000)), "golpe electrónico": canal(P, -2.0, "bombo", hueco=(34, 5000)), "caja": canal(P, 0.0, "caja", hueco=(150, 11000), sala=-14), "charles": canal(P, -5.5, "agudos", hueco=(3500, 14000)), "ride": canal(P, -7.0, "agudos", hueco=(2200, 14000)), "runas": canal(P, -2.5, "tambor", hueco=(60, 9000), sala=-10), "fallos": canal(P, -6.0, None, hueco=(600, 9000), sala=-18, eco=-18), "platos": canal(P, -5.0, "platos", hueco=(900, 14500)),
        "riff": canal(C, 0.0, None, hueco=(85, 5200), eq=((130, 1.5, 0.9), (500, -2.0, 0.8)), ancho=1.3, sala=-28, bombeo=0.25, cede=4), "gruñido": canal(C, -2.0, None, hueco=(260, 4500), pan=-0.2, sala=-20, cede=4), "chispas de tinta": canal(C, -5.0, "arpegio", hueco=(700, 12000), eco=-14), "llegadas": canal(C, 0.0, "llegadas"),
        "torre": canal(A, -8.5, None, hueco=(75, 6000), ancho=1.3, sala=-14, cede=4), "mecanismo": canal(A, -4.0, "golpes lejanos", hueco=(600, 10000)), "lejos": canal(A, -5.0, None, hueco=(90, 8000), sala=-5, cede=2),
    },
    cortes={("El acertijo", 7): "########........", ("Primer piso", 7): "##############..", ("Tercer piso", 7): "############....", ("El vértigo", 2): "###.#######.####", ("La cima", 3): "########.#######", ("La cima", 7): "#.#.#.#.########", ("El archimago", 3): "####.###########", ("El archimago", 7): "############....", ("Vuelta al pie", 3): "########........", ("El pie de la torre", 6): "############...."},
    espacio=Espacio(salas={A: (4.0, 6000), R: (2.4, 6500), M: (1.9, 7500), B: (0.3, 1500), P: (0.9, 8000), C: (1.1, 7000)}, resonancias=((330, 0.6, 2), (660, 0.5, 2)), eco=3, bombeo=0.09, antes=0.022),
)
