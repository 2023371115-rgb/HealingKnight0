"""
INTESTINO DELGADO: EL BOSQUE ENCANTADO (126 BPM, Mi dórico, 12/8). 80 compases, 2 min 32 s.

La balsa manda el compás: es una barcarola, doce corcheas que se mecen de tres en tres. El motivo son tres paladas que suben y
resbalan un paso atrás hasta el Do sostenido, la nota que no es del todo de este mundo. Casi todo es de madera, caña y semilla.
El ácido del Estómago vive aquí dentro de la tenia: aparece en el quinto episodio, manda en la persecución y siempre se escapa.

    La orilla 4               la ocarina llama y el bosque contesta
    La balsa 8                el tema, en la ocarina; la marimba es la corriente
    Corriente abajo 8         la marimba toma la melodía y ya no para
    El claro de las luciérnagas 8   todo se detiene: kalimba, arpa y luces sueltas
    Algo bajo el agua 8       la voz de la tenia pasa por debajo; termina en una zambullida
    La persecución 8          zampoña a la carrera y tambores de mano
    Se escapa 8               la melodía pregunta; el arpa cae; la corriente vuelve a crecer
    Los rápidos 8             clímax: el motivo al doble de rápido, con todo el río
    Cara a cara 8             clímax: la serpiente embiste y el compás de doce se parte en ocho golpes iguales
    La estela 8               el arpa canta lo que queda en el agua
    La otra orilla 4          el motivo al doble de lento; la tenia sigue ahí abajo
"""
import numpy as np

import instrumentos_digestivo as id_
import instrumentos_mundos as im
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import (Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Textura, Transicion, Voz, corto, escrito, mas, relativa,
                          segunda, tema)
from generar_musica_adaptativa import SR, golpe_grave
from mesa_mundos import Canal, Espacio

ESCALA = {4, 6, 7, 9, 11, 1, 2}
O = 4 / 3      # una corchea de 12/8, en dieciseisavos del motor
CORRIENTE = Motivo((0, 2 * O, 3 * O, 5 * O, 6 * O, 8 * O, 9 * O), (2 * O, O, 2 * O, O, 2 * O, O, 3 * O), "R! 2 3 2 5 4 6!")
PENTA = tuple(m for m in range(52, 89) if m % 12 in (4, 7, 9, 11, 2))

FORMA = (
    Seccion("La orilla", "Intro", 4, "Em Em A A", fuerza=(0.72, 0.86)),
    Seccion("La balsa", "A", 8, "Em,A D G,Em A,Em C D Bm A,Em", fuerza=(0.84, 0.90)),
    Seccion("Corriente abajo", "A", 8, "G D Em C G D Am B", fuerza=(0.88, 0.96)),
    Seccion("El claro de las luciérnagas", "B", 8, "Cmaj7 D Cmaj7 D Am7 Bm7 Cmaj7 A", fuerza=(0.80, 0.90)),
    Seccion("Algo bajo el agua", "B", 8, "Em F Em F Em C F B", fuerza=(0.80, 0.94), pausa=(7, 8, 16)),
    Seccion("La persecución", "A", 8, "Em D Em C Am Em F B", fuerza=(0.94, 1.0)),
    Seccion("Se escapa", "B", 8, "C D Em A C D Am B", fuerza=(0.74, 0.94)),
    Seccion("Los rápidos", "Clímax", 8, "Em,A D G,Em A,Em C D Bm,C B", fuerza=(1.0,)),
    Seccion("Cara a cara", "Clímax", 8, "Em F Em F Am C B B", fuerza=(1.0,)),
    Seccion("La estela", "B", 8, "G A Em C G A Bm C,B", fuerza=(0.86, 0.76)),
    Seccion("La otra orilla", "Resolución", 4, "Em A D Bm", fuerza=(0.76, 0.66)),
)

TEMA = {      # en corcheas de 12/8: cada compás suma 12
    "La orilla": ("", "r/6 B5/2 A5/1 C#6/3!", "A5/7 r/2 E5/3", "r/6 E5/2 D5/1 B4/3"),
    "La balsa": (
        "E5/2! F#5/1 G5/2 F#5/1 B5/2 A5/1 C#6/3", "B5/2 A5/1 F#5/2 E5/1 D5/3 r/1 F#5/1 A5/1",
        "G5/2! A5/1 B5/2 A5/1 D6/2 B5/1 E6/3", "C#6/2 B5/1 A5/2 F#5/1 G5/2 F#5/1 E5/3",
        "r/3 E5/2 G5/1 C6/3! B5/2 G5/1", "A5/2! F#5/1 D5/2 F#5/1 A5/4 r/2",
        "r/2 B4/1 D5/2 F#5/1 B5/2! C#6/1 D6/3", "C#6/2! A5/1 E5/2 A5/1 B5/5 r/1"),
    "Corriente abajo": (
        "G5/1! D5/1 B4/1 D5/1 G5/1 A5/1 B5/2! A5/1 G5/3", "F#5/1! D5/1 A4/1 D5/1 F#5/1 G5/1 A5/2! G5/1 F#5/3",
        "E5/1! G5/1 B5/1 E6/2 D6/1 B5/2! G5/1 B5/3", "C6/1! G5/1 E5/1 G5/1 C6/1 D6/1 E6/3! r/3",
        "D6/2! B5/1 G5/1 B5/1 D6/1 E6/2! D6/1 B5/3", "A5/1! F#5/1 D5/1 F#5/1 A5/1 D6/1 C#6/2 A5/1 F#5/3",
        "C6/2! A5/1 E5/2 A5/1 C6/1 B5/1 A5/1 E5/3", "D#6/3! B5/1 F#5/1 B5/1 D#6/2 F#6/1 B5/3"),
    "El claro de las luciérnagas": (
        "B5/6! r/2 G5/1 E5/3", "A5/6! r/2 F#5/1 D5/3", "E5/2 G5/1 B5/3! D6/2 B5/1 G5/3", "F#5/3 A5/9!",
        "C6/6! B5/2 A5/1 E5/3", "D6/6! C#6/2 B5/1 F#5/3", "E6/3! D6/3 B5/3 G5/3", "C#6/9! r/3"),
    "Algo bajo el agua": (      # la tenia: resbala de nota en nota
        "E4/5!^ F4/1^ E4/3^ D4/3^", "C4/6!^ F4/3^ G4/3^", "E4/4!^ G4/2^ F#4/3^ B3/3^", "C4/3^ A3/3^ F4/6!^",
        "G4/5!^ F#4/1^ G4/3^ B4/3^", "C5/6!^ G4/3^ E4/3^", "A4/4!^ C5/2^ A4/2^ F4/2^ C4/2^", "B3/3!^ D#4/2 r/7"),
    "La persecución": (
        "E5/1! E5/1 G5/1 B5/1! B5/1 G5/1 A5/1! G5/1 F#5/1 E5/2! r/1", "D5/1! F#5/1 A5/1 D6/1! A5/1 F#5/1 E5/1! F#5/1 G5/1 F#5/2! r/1",
        "E5/1! G5/1 B5/1 E6/2! D6/1 B5/1! D6/1 B5/1 G5/2! r/1", "C6/1! G5/1 C6/1 E6/2! C6/1 D6/1! C6/1 B5/1 G5/2 r/1",
        "A5/1! C6/1 E6/1 C6/2! A5/1 E5/1! A5/1 C6/1 B5/2! A5/1", "G5/1! B5/1 E6/1 B5/2! G5/1 E5/1! G5/1 B5/1 A5/2! G5/1",
        "F5/1! A5/1 C6/1 F6/2! E6/1 C6/1! A5/1 C6/1 F5/3!", "D#5/1! F#5/1 B5/1 D#6/1! F#6/1 D#6/1 B5/1! F#5/1 D#5/1 B4/3!"),
    "Se escapa": (
        "r/3 G5/3 E6/4! D6/2", "A5/9 r/3", "r/3 E5/3 B5/4! A5/2", "C#5/3 E5/3 A5/6!",
        "G5/2! E5/1 C5/2 E5/1 G5/2 B5/1 C6/3", "A5/2! F#5/1 D5/2 F#5/1 A5/2 C#6/1 D6/3", "E6/3! C6/3 A5/3 E5/3", "F#5/2 B5/1 D#6/3! F#6/3 r/3"),
    "Los rápidos": (      # el motivo entero, al doble de rápido
        "E5/1! F#5/1 G5/1! F#5/1 B5/1 A5/1 C#6/3! E6/3", "D6/1! A5/1 F#5/1 A5/1 F#5/1 E5/1 D5/1! F#5/1 A5/1 D6/3!",
        "G5/1! A5/1 B5/1 D6/1 B5/1 A5/1 G5/1! B5/1 D6/1 E6/3!", "C#6/1! A5/1 E5/1 A5/1 C#6/1 E6/1 B5/1! G5/1 E5/1 G5/3",
        "E6/2! C6/1 G5/1 C6/1 E6/1 D6/2! C6/1 G5/3", "F#6/2! D6/1 A5/1 D6/1 F#6/1 E6/2! D6/1 A5/3",
        "D6/2! B5/1 F#5/1 B5/1 D6/1 E6/2! C6/1 G5/1 C6/1 E6/1", "F#6/3! D#6/3 B5/3 F#5/1 B5/1 D#6/1"),
    "Cara a cara": (      # compases 3 y 4: ocho golpes iguales donde había doce, como embiste la serpiente
        "E6/3! B5/2 G5/1 E5/3! G5/1 A5/1 B5/1", "C6/3! A5/2 F5/1 C5/3! F5/1 G5/1 A5/1",
        "B5/1.5! E6/1.5 B5/1.5 G5/1.5 A5/1.5! B5/1.5 G5/1.5 E5/1.5", "F5/1.5! A5/1.5 C6/1.5 F6/1.5 E6/1.5! C6/1.5 A5/1.5 C6/1.5",
        "E6/2! C6/1 A5/2 C6/1 E6/1! D6/1 C6/1 A5/3", "G5/2! C6/1 E6/2 G6/1 E6/1! D6/1 C6/1 G5/3",
        "F#6/1! D#6/1 B5/1 F#5/1 B5/1 D#6/1 F#6/1! D#6/1 B5/1 A5/1 F#5/1 D#5/1", "B5/5! r/7"),
    "La estela": (
        "B5/4! A5/2 G5/3 D5/3", "C#6/4! B5/2 A5/3 E5/3", "G5/3 B5/3 E6/6!", "D6/2 C6/1 G5/3 E5/6",
        "D5/2 G5/1 B5/3! A5/2 G5/1 D5/3", "E5/2 A5/1 C#6/3! B5/2 A5/1 E5/3", "F#5/3 B5/3 D6/3! C#6/3", "C6/6! B5/6"),
    "La otra orilla": ("E5/4! F#5/2 G5/4 F#5/2", "B5/4 A5/2 C#6/6!", "r/3 A5/3 F#5/6", "B5/8 r/4"),      # el motivo, al doble de lento
}
LLAMADA = {      # la otra ocarina, la flauta o la zampoña: lo que contesta o sostiene
    "La orilla": ("", "", "r/9 E6/2 D6/1", ""),
    "La balsa": ("", "", "", "r/9 G5/3", "C5/12", "D5/9 r/3", "r/9 F#5/3", "E5/6 G5/5 r/1"),
    "Corriente abajo": ("B5/12!", "A5/12", "G5/6 E5/6", "G5/9 r/3", "D6/12!", "D6/6 C#6/6", "E6/12", "F#6/6! D#6/6"),
    "El claro de las luciérnagas": ("", "r/9 D6/1 E6/1 F#6/1", "", "r/6 D6/2 E6/1 F#6/3", "", "r/9 B5/3", "", "r/6 E6/6!"),
    "Algo bajo el agua": ("r/9 B5/1 r/2", "", "r/9 E6/1 r/2", "", "r/6 B5/1 r/2 B5/1 r/2", "", "C6/1 r/2 C6/1 r/2 C6/1 r/2 F6/1! r/2", ""),
    "Los rápidos": ("B4/6! E5/6", "F#5/12", "D5/6! G5/6", "E5/6 E5/6", "G5/12!", "A5/12", "B5/6! C6/6", "D#6/6! B5/6"),
    "Cara a cara": ("G5/6! B5/6", "A5/6! F5/6", "E5/12!", "C6/12!", "C6/6 E6/6!", "E6/6 C6/6!", "D#6/6! B5/6", "F#5/5! r/7"),
    "La estela": ("", "", "r/6 G5/6", "", "G5/12", "A5/12", "", "E5/6 D#5/6")}
FLAUTA = ("Corriente abajo",)
ZAMPONA = ("Algo bajo el agua",)

BAJO = {
    "La orilla": ("R! - - - - - - - - - r r", "R! - - - - - - - - - r r", "R! - - - - - - - - r r r", "R! - - - - - R - - 5 - r"),
    "La balsa": ("R! - - r r 5 R! - - r 3 5", "R! - - r r 5 R+12 - r 5 r 3", "R! - - r r 5 R! - - r 5 7", "R! - - 3 r 5 R! - - r r r",
                 "R! - - r r 5 R+12 - r 5 r 3", "R! - r 5 r r R - r 3 r 5", "R! - - r r 5 R+12 - r 7 r 5", "R! - - 3 r 5 R! - r 5 r 3"),
    "Corriente abajo": ("R! r 5 R+12 r 5 3 r 5 R r 2", "R! r 5 R+12 r 5 3 r 5 6 r 5", "R! r 3 5 r R+12 7 r 5 3 r R", "R! r 5 R+12 r 5 R! r 3 5 r 3",
                        "R! r 5 R+12 r R 5 r 3 R r 2", "R! r 3 5 r R+12 5 r 3 R r 5", "R! r 5 R+12 r 5 3 r R 2 r 3", "R! r R 3 r 3 5 r 5 R+12 r 5"),
    "El claro de las luciérnagas": ("R! - - - - - - - - - r r", "R! - - - - - 5 - - - - r", "R! - - - - - - - - 5 - r", "R! - - - - - 3 - - 5 - r"),
    "Algo bajo el agua": ("R! - - - - - r r R r r R", "R! - - - - - r r r R - -", "R! - - - - - r r R r R r", "R! - - r r R R+12^ - - R - -",
                          "R! - - r r R r r R r r R", "R! - - r r R r r R 5 r 3", "R! r R r R r R! r R r R r", "R! - - - - r r r r r r r"),
    "La persecución": ("R! r R R r 5 R! r R R+12 r 5", "R! r R R r 5 3 r R 5 r 3", "R! r R R r R+12 R! r 5 R r 7", "R! r R 5 r R R! r 3 5 r 3",
                       "R! R r R R r R! R r 5 3 r", "R! R r R R r R! 5 r 3 R r", "R! R R R R R R! R R R+12 5 3", "R! r 3 3 r 5 5 r R+12 R! R R"),
    "Se escapa": ("R! - - - - - - - - - - r", "R! - - - - - - - - 5 - r", "R! - - - - - - - - - - r", "R! - - - - - 5 - - 3 - r",
                  "R! - - r r 5 R+12 - - r r 5", "R! - - r r 5 R+12 - r 5 r 3", "R! r 3 5 r 3 R! r 3 5 r R+12", "R! r R 3 r 3 5! 5 r R+12 r R+12"),
    "Los rápidos": ("R! r R+12 5 r R R! r R+12 5 r 3", "R! r R+12 5 r R 3! r 5 R+12 r 5", "R! r R+12 5 r R R! r R+12 7 r 5", "R! r R+12 5 r 3 R! r 3 5 r 7",
                    "R! 5 R+12 r 5 3 R! r 5 3 r R", "R! 5 R+12 r 5 3 R! r 5 6 r 5", "R! r R+12 5 r 3 R! r R+12 5 r 3", "R! r R 3 r 3 5! r 5 R+12 7 5"),
    "Cara a cara": ("R! r r r R+12! r r r 5! r r r", "R! r r r R+12! r r r 5! r 3 r", "R! R+12 5 R R+12! 5 3 5", "R! R+12 5 R R+12! 5 3 R",      # ocho iguales
                    "R! r R R+12 r R 5! r R 3 r 2", "R! r R R+12 r R 5! r R 3 r 5", "R! R r 3 3 r 5! 5 r R+12 R+12 r", "R! - - - - r r r r r r r"),
    "La estela": ("R! - - r r 5 R+12 - - r r r", "R! - - r r 5 3 - - r r 5", "R! - - r r 5 R+12 - - r r 7", "R! - - r r 5 3 - - r r r",
                  "R! - - - - - 5 - - 3 - r", "R! - - - - - 5 - - 3 - r", "R! - - - - - 3 - - 5 - r", "R! - - - - - R! - - - - r"),
    "La otra orilla": ("R! - - - - - - - - - r r", "R! - - - - - - - - - r r", "R! - - - - - 5 - - - - r", "R! - - - - - - - r r r r"),
}


def _t(*notas):
    """[(corchea, cuántas dura, voz, voces o None = todas, fuerza)] de 12/8 -> lo que piden los Acordes."""
    return [(k * O, l * O, (v,) if isinstance(v, int) else v, f) for k, l, v, f in notas]


def _rueda(dibujo, vel=0.6, largo=1.0, acentos=(0, 3, 6, 9)):
    """Una figura de doce corcheas: cada cifra es una voz del acorde (de la más grave a la más aguda; las que pasan suben octava)."""
    return _t(*[(k, largo, int(v), vel * (1.25 if k in acentos else 0.9)) for k, v in enumerate(dibujo) if v != "."])


MARIMBA = {      # la corriente: el pulso de casi toda la canción, y en cada sección lleva otra agua
    "La balsa": lambda i: _rueda(("0.21.20.21.2", "0.21.23.21.2", "0.12.10.12.3", "0.21.20.2.1.", "0.23.20.21.3", "0.21.23.1.2.", "0.12.31.20.2", "0.21.20.1.2.")[i], 0.6),
    "Algo bajo el agua": lambda i: _rueda(("0.....0.....", "0.....0..1..", "0.....0.....", "0..1..0.....", "0..0..0..0..", "0..1..0..2..", "0.10.10.20.1", "")[i], 0.55),
    "La persecución": lambda i: _rueda(("012012012012", "021021021021", "012312012312", "0120.2012.12", "021.21021.21", "012.12021.21", "010203010203", "012321012333")[i], 0.62),
    "Se escapa": lambda i: _rueda(("", "", "", "0.....1..2..", "0.21.20.21.2", "0.12.30.12.3", "012312032132", "012301230123")[i], 0.58),
    "Los rápidos": lambda i: _rueda(("021321021321", "032132012312", "023123013213", "021320123012", "032103213210", "013213203123", "021321032132", "012312331333")[i], 0.62),
    "Cara a cara": lambda i: [(2 * k, 1.6, (int(v),), 0.7) for k, v in enumerate("02120213" if i == 2 else "03120321")] if i in (2, 3) else
                   _rueda(("0..20..20..2", "1..20..21..3", "", "", "021021021021", "012012012012", "010203010203", "")[i], 0.62),
    "La estela": lambda i: _rueda(("0..2..1..2..", "0..2..3..2..", "0..1..2..3..", "0..2..1..", "0.2.1.0.2.3.", "0.1.2.3.2.1.", "0..2..3..1..", "0.....2.....")[i], 0.5),
}
ARPA = {
    "La orilla": lambda i: _t((0, 6, 0, 0.6), (1, 6, 1, 0.55), (2, 6, 2, 0.55), (3, 8, 3, 0.65)) if i % 2 == 0 else _t((6, 4, 4, 0.5), (7, 4, 3, 0.45), (8, 4, 2, 0.45)),
    "La balsa": lambda i: _t((0, 5, 0, 0.6), (3, 3, (1, 2), 0.45), (6, 5, 0, 0.55), (9, 3, (1, 3), 0.45)) if i % 2 == 0 else _t((0, 3, 0, 0.6), (2, 3, 2, 0.45), (5, 3, 3, 0.5), (8, 3, 4, 0.5), (11, 1, 5, 0.45)),
    "Corriente abajo": lambda i: _rueda(("0123.432.123", "0123.43.2.1.", "0135.531.35.", "0123454.3.2.", "0246.642.246", "01.23.45.43.", "0135.31.0135", "012345654321")[i], 0.5, 2.0),
    "El claro de las luciérnagas": lambda i: _rueda(("0.1.2.3.4.5.", "5.4.3.2.1..", "0..2..4..6..", "7.6.5.4.3.2.", "0.2.4.6.4.2.", "1.3.5.7.5.3.", "0.1.3.5.6.7.", "0..1..2..3..")[i], 0.55, 3.0),
    "Se escapa": lambda i: _rueda(("7.65.43.21.0", "6.54.32.10..", "7.5.4.2.1.0.", "0.1.2.3.4.5.", "0.2.3.5.4.3.", "0.2.3.5.6.5.", "0135.531.357", "013.135.357.")[i], 0.52, 2.5),
    "Los rápidos": lambda i: _t((0, 4, (0, 2), 0.6), (6, 4, (1, 3), 0.55)) + _rueda("...4.5...5.6" if i % 2 else "...3.4...4.5", 0.45, 1.5, ()),
    "La otra orilla": lambda i: _rueda(("0..1..2..3..", "3..2..1.....", "0..1..2..4..", "0.....2.....")[i], 0.5, 4.0),
}
KALIMBA = {      # las chispas: siempre a contratiempo de la marimba
    "La balsa": lambda i: [] if i < 4 else _rueda(("..3...3..4..", ".4...3...2..", "..4..3...5..", ".3...4.....5")[i - 4], 0.42, 1.0, ()),
    "Corriente abajo": lambda i: _rueda(("..4..5..4..3", ".4..5..4..3.", "..5..4..6..5", ".5.4..6.5...", "..6..5..4..5", ".5..4..5..6.", "..4..6..5..4", ".3..4..5..6.")[i], 0.42, 1.0, ()),
    "Los rápidos": lambda i: _rueda(("..5..4..5..6", ".6..5..4..5.", "..4..6..5..4", ".5..6..7..6.", "..6..5..6..7", ".7..6..5..6.", "..5..6..7..5", ".4..5..6..7.")[i], 0.45, 1.0, ()),
    "La otra orilla": lambda i: _rueda(("....4.....5.", "..3.....4...", "......5....4", "....3.......")[i], 0.4, 1.0, ()),
}
LENGUETA = {
    "Algo bajo el agua": lambda i: _t((0, 6, (0, 2), 0.55)) if i in (0, 2, 4) else _t((3, 6, 1, 0.45), (9, 3, 2, 0.4)) if i != 7 else [],
    "La persecución": lambda i: _t(*[(k, 2, v, 0.55) for k, v in (((0, 0), (4, 2), (8, 1)), ((2, 1), (6, 0), (10, 2)), ((0, 2), (4, 1), (8, 0)), ((3, 2), (6, 1), (9, 0)))[i % 4]]),
    "Cara a cara": lambda i: _t((0, 4, (0, 2), 0.65), (4, 4, (1, 2), 0.6), (8, 4, (0, 1), 0.6)) if i in (0, 1) else [(4 * k, 3.6, (0, 1 + k % 2), 0.6) for k in range(4)] if i in (2, 3) else
                   _t((0, 6, None, 0.6), (6, 6, None, 0.6)) if i < 7 else _t((0, 5, None, 0.7)),
    "La estela": lambda i: _t((0, 6, (0, 1), 0.45), (6, 6, (2,), 0.4)) if i % 2 == 0 else _t((3, 6, (1, 2), 0.42)),
}


PAD = {s: None for s in ("La orilla", "Corriente abajo", "El claro de las luciérnagas", "Algo bajo el agua", "Se escapa", "Los rápidos", "La estela", "La otra orilla")}
TENIA = {      # en Combate: la serpiente que contesta desde el agua (en «Algo bajo el agua» lleva ella el tema)
    "La balsa": ("", "", "", "r r r r r r r r r R!^ - R", "", "r r r r r r r r r 5!^ - R", "", "r r r r r r R!^ - 3^ R - -"),
    "Corriente abajo": ("", "r r r r r r r r r R! - -", "", "r r r r r r R!^ - 5^ R - -", "", "r r r r r r r r r 3!^ - R", "", "r r r R!^ - - 5^ - - R+12 - -"),
    "El claro de las luciérnagas": ("", "R!^ - - - - - 5 - - - - -", "", "R!^ - - - 5^ - R - - - - -", "", "R!^ - - - - - 3 - - - - -", "", "R!^ - - 5^ - - R+12^ - - 5 - -"),
    "Se escapa": ("5!^ - - 3^ - - R - - - - -", "", "", "", "", "r r r r r r r r r R!^ - 5", "", "R!^ - 3^ 5^ - 3^ R+12 - - 5^ - R"),
    "La persecución": ("r r r r r r r r r R!^ 3^ 5", "r r r r r r R!^ - 3^ R - -", "r r r r r r r r r 5!^ 3^ R", "R!^ - - 5^ - - r r r r r r",
                       "r r r r r r r r r R!^ 3^ 5", "r r r r r r 5!^ - 3^ R - -", "R!^ - R+12^ - 5^ - 3^ - R^ - R -", "R!^ - - 3^ - - 5^ - - R+12 - -"),
    "Los rápidos": ("r r r r r r r r r r r r", "r r r r r r R!^ - - 5^ - R", "r r r r r r r r r r r r", "R!^ - 5^ R - - r r r r r r",
                    "r r r r r r r r r R!^ 5^ R", "R!^ - - - - - r r r r r r", "r r r R!^ - 3^ R - - r r r", "R!^ - - 3^ - - 5^ - - R+12 - -"),
    "La estela": ("", "", "", "r r r r r r 5!^ - - R - -", "", "", "", "R!^ - - - - - 3^ - - R - -"),
    "La otra orilla": ("", "R!^ - - - - - 5^ - - - - -", "", "r r r R!^ - - 3^ - - R - -"),      # sigue ahí abajo
    "Cara a cara": ("r r r r r r R!^ - 5^ 3^ - R", "R!^ - - - 5^ - - - R^ - - -", "R!^ - 5^ - R+12^ - 5 -", "R!^ - 3^ - 5^ - R -",
                    "R!^ - - 5^ - R r r r r r r", "R!^ - - 5^ - 3 r r r r r r", "R!^ - 3^ - 5^ - R+12^ - 5^ - 3 -", "R!^ - - 5^ - 3 r r r r r r"),
}
ACIDO = {      # el mismo ácido del Estómago, ahora dentro del agua: empuja en la persecución y en el duelo
    "La persecución": ("R! r R+12 R r R+12 R! r R+12 5 r R", "R! r R+12 R r R+12 3! r R 5 r 3", "R! r R+12 R r R+12 R! r 5 7 r 5", "R! r R+12 5 r R R! r 3 5 r R+12"),
    "Los rápidos": ("r r r R! R+12 R r r r R! R+12 5", "r r r R! R+12 R r r r 5! 3 R", "r r r R! R+12 R r r r 7! 5 R", "r r r 3! 5 R r r r R! 3 5"),
    "Cara a cara": ("R! r R r R+12! r R r 5! r R r", "R! r R r R+12! r R r 5! r 3 r", "R! R+12 R R+12 R! R+12 5 R+12", "R! R+12 R 5 R! R+12 3 5",
                    "R! R R+12 R R R+12 R! R 5 3 R 2", "R! R R+12 R R R+12 R! R 5 3 R 5", "R! 3 5 R+12 5 3 R! 3 5 R+12 5 3", "R! r r r r r r r r r r r"),
}


def _oleada(c, valores, monto, cada=2):
    f, n = c.curva(valores), c.total / cada
    return lambda x: f(x) + monto * (0.5 - 0.5 * np.cos(2 * np.pi * n * x))


def _fondo(c):
    n = c.p.n
    c.continua("río", im.corriente(n, 21, 46, 190, 1250, 10, 5, fondo_de_agua=0.20))
    x = id_.bosque(n, 3, c.total // 8)
    lleno = c.por_muestra({"La orilla": 1.0, "La balsa": 0.7, "Corriente abajo": 0.5, "El claro de las luciérnagas": 1.0, "Algo bajo el agua": (0.8, 0.25), "La persecución": 0.3,
                           "Se escapa": (0.7, 0.4), "Los rápidos": 0.3, "Cara a cara": 0.25, "La estela": (0.6, 0.9), "La otra orilla": 1.0})
    c.continua("bosque", (x.T * lleno).T)


def _animales(c):
    """Pájaros que contestan donde la melodía calla, y el cascabel de la tenia: siempre un poco más cerca, hasta que se la ve."""
    for k, (sec, cc, paso, g) in enumerate((("La orilla", 0, 2, 0.9), ("La orilla", 0, 9, 0.7), ("La orilla", 2, 13, 0.6), ("La balsa", 1, 13, 0.6), ("La balsa", 5, 13, 0.7), ("Corriente abajo", 3, 13, 0.5),
                                            ("El claro de las luciérnagas", 0, 8, 0.8), ("El claro de las luciérnagas", 3, 6, 0.8), ("El claro de las luciérnagas", 5, 14, 0.5), ("Se escapa", 1, 12, 0.7),
                                            ("Se escapa", 3, 12, 0.5), ("La estela", 3, 9, 0.7), ("La estela", 6, 14, 0.6), ("La otra orilla", 1, 2, 0.8), ("La otra orilla", 3, 11, 0.9))):
        c.evento("pájaros", id_.pajaro(0.7, k % 9), c.compases_de(sec, (cc,))[0] * 16 + paso, g, (-0.8, 0.7, -0.3, 0.9, -0.6, 0.4)[k % 6])
    for sec, cc, paso, dura, g, pan in (("El claro de las luciérnagas", 7, 10, 0.8, 0.35, 0.8), ("Algo bajo el agua", 0, 8, 0.9, 0.5, 0.8), ("Algo bajo el agua", 2, 8, 1.0, 0.65, -0.7), ("Algo bajo el agua", 4, 0, 0.8, 0.8, 0.4),
                                        ("Algo bajo el agua", 5, 8, 0.9, 0.9, -0.2), ("Algo bajo el agua", 6, 8, 1.0, 1.0, 0.0), ("Se escapa", 0, 0, 1.2, 0.5, -0.6), ("La estela", 1, 8, 1.0, 0.3, 0.9)):
        c.evento("cascabel lejos", id_.cascabel(dura, 0.7, cc % 4), c.compases_de(sec, (cc,))[0] * 16 + paso, g, pan)


def _luces(c):
    """Las luciérnagas: notas sueltas y muy agudas de kalimba que se encienden en cualquier sitio del claro."""
    rng = np.random.default_rng(41)
    for cc in c.compases_de("El claro de las luciérnagas"):
        ac = c.acordes[cc]
        for s in np.sort(rng.choice(24, 5, replace=False)):
            midi = 84 + int(rng.integers(0, 14))
            midi = min(range(84, 98), key=lambda m: (abs(m - midi) + 50 * (m % 12 not in ac.tonos)))
            c.evento("luces", id_.kalimba(midi, round(float(rng.uniform(0.35, 0.7)), 2), int(rng.integers(0, 3))), cc * 16 + s * 2 / 3, 1.0, float(rng.uniform(-0.95, 0.95)))


def _subida(seg):
    return id_.remolino(seg, 0.9, 1)


def _ola(seg):
    return np.float32(0.9) * id_.remolino(seg, 0.8, 2)


DELGADO = Mundo(
    nombre="Digestivo_IntestinoDelgado", base="", bpm=126, pulsos=12, tonica=4, escala=frozenset(ESCALA), titulo="El bosque encantado",
    idea="una barcarola: la balsa se mece en 12/8 y algo enorme nada debajo", forma=FORMA, tema=TEMA,
    protagonistas=(
        Frase("ocarina", "ocarina", vm.viento("ocarina", vel=0.82, jugadores=1, humano=6.0), tema("La orilla", "La balsa", "Se escapa", "Los rápidos", "La otra orilla"), tema=True),
        Voz("marimba solo", "marimba", lambda nt, d, v: id_.marimba(nt.midi, v, nt.i % 3), tema("Corriente abajo"), vel=0.84, tema=True, humano=3.0),
        Voz("marimba solo", "marimba", lambda nt, d, v: id_.marimba(nt.midi, v, nt.i % 3), segunda(tema("Corriente abajo"), 3), 0.5, vel=0.7, humano=5.0),
        Voz("kalimba solo", "kalimba", lambda nt, d, v: id_.kalimba(nt.midi, v, nt.i % 3), tema("El claro de las luciérnagas"), vel=0.84, tema=True),
        Linea("tenia solo", "voz de la tenia", lambda c: id_.sint_serpiente(c.p, _oleada(c, {"Algo bajo el agua": (0.35, 0.85)}, 0.2), 190.0, 1700.0), tema("Algo bajo el agua"), puerta=0.96, tema=True),
        Frase("zampoña", "zampoña", vm.viento("zampona", vel=0.88, jugadores=2, suelta=0.72, humano=5.0, lengua=lambda nt: True), tema("La persecución", "Cara a cara"), tema=True),
        Voz("arpa solo", "arpa", lambda nt, d, v: id_.arpa(nt.midi, d + 0.5, v, nt.i % 2), tema("La estela"), vel=0.82, puerta=1.0, tema=True),
        Voz("doble de madera", "marimba", lambda nt, d, v: id_.marimba(nt.midi, v, nt.i % 3), mas(tema("Los rápidos", octava=-1), tema("Cara a cara", octava=-1)), vel=0.8, humano=3.0),
        Frase("llamada", "ocarina", vm.viento("ocarina", vel=0.7, jugadores=1, humano=8.0),
              escrito({k: v for k, v in LLAMADA.items() if k not in FLAUTA + ZAMPONA + ("Cara a cara",)})),
        Frase("flauta", "flauta", vm.viento("flauta", vel=0.72, jugadores=2, humano=8.0), escrito({k: LLAMADA[k] for k in FLAUTA + ("Cara a cara",)})),
        Frase("susto", "zampoña", vm.viento("zampona", vel=0.75, jugadores=1, suelta=0.6), escrito({k: LLAMADA[k] for k in ZAMPONA})),
        Voz("bajo de madera", "marimba grave", lambda nt, d, v: corto(id_.marimba(nt.midi, v, nt.i % 3), min(1.8, d + 0.25)), relativa(BAJO, 28, ESCALA), vel=0.86, puerta=1.0),
        Linea("sub", "sub", lambda c: im.sint_sub_redondo, relativa(BAJO, 28, ESCALA), puerta=0.86),
    ),
    secundarios=(
        Acordes("marimba", "marimba", lambda nt, d, v: id_.marimba(nt.midi, v, nt.i % 3), MARIMBA, entre=(52, 69), n=4, abre=0.28, humano=4.0),
        Acordes("arpa", "arpa", lambda nt, d, v: id_.arpa(nt.midi, d, v, nt.i % 2), ARPA, entre=(52, 68), n=4, abre=0.35),
        Acordes("kalimba", "kalimba", lambda nt, d, v: id_.kalimba(nt.midi, v, nt.i % 3), KALIMBA, entre=(57, 72), n=4, abre=0.4),
        Acordes("lengüetas", "tambor de lengüetas", lambda nt, d, v: corto(id_.lengueta(nt.midi, v, nt.i % 2), min(2.2, d + 0.6)), LENGUETA, entre=(52, 66), n=3, abre=0.35),
        Acordes("cañas", "colchón de cañas", lambda nt, d, v: id_.pad_hojas(nt.midi, d, v, nt.voz), PAD, entre=(52, 67), n=3, vel=0.6, abre=0.5),
        Linea("tenia", "voz de la tenia", lambda c: id_.sint_serpiente(c.p, _oleada(c, {"La balsa": 0.2, "La estela": 0.15, "La otra orilla": 0.05, "Corriente abajo": 0.35, "El claro de las luciérnagas": 0.1, "Se escapa": 0.35, "La persecución": (0.4, 0.8), "Los rápidos": 0.6, "Cara a cara": (0.6, 1.0)}, 0.25), 200.0, 1900.0),
              relativa(TENIA, 45, ESCALA), puerta=0.95),
        Linea("ácido", "ácido", lambda c: im.sint_corrosivo(c.p, _oleada(c, {"La persecución": (0.25, 0.5), "Los rápidos": 0.45, "Cara a cara": (0.5, 0.75)}, 0.2), 170.0, 2600.0, q=7.0, dist=2.2, caida=0.10, garganta=0.5, abajo_octava=0.25),
              relativa(ACIDO, 40, ESCALA), puerta=0.5),
    ),
    percusion=(
        Golpes("tronco", "tronco", lambda m, v, k: id_.tronco(m, v, k % 3), {
            "La orilla": ("X...........", "", "X.....x.....", "X.....X..x.x"),
            "La balsa": ("X.....X.....", "X.....X..x..", "X....x.X....", "X.....X...X.", "X..x..X.....", "X.....X..X..", "X....xX.....", "X..X..X..X.X"),
            "Corriente abajo": ("X..x..X...X.", "X..x..X.X...", "X.....X...X.", "X..X..X.X.X.", "X..x..X...Xx", "X.xx..X.X...", "X.....X.x.X.", "X.X.X.X..X.X"),
            "El claro de las luciérnagas": ("X...........", "......x.....", "X...........", "......x..x..", "X...........", "......x.....", "X.....x.....", "X..........."),
            "Algo bajo el agua": ("X....x......", "X....x...x..", "X....x......", "X....X..x...", "X....x.x....", "X....X...X..", "X....X.X.X.X", "X..........."),
            "La persecución": ("X.xX.xX.xX.x", "X.X.X.X..X..", "X.xX..X.xX.x", "X.X.X.X.xX.x", "XX.X..XX.X.x", "X.XxX.X..Xx.", "XxxX..XxxX..", "X.X.X.XXXXXX"),
            "Se escapa": ("X...........", "", "X...........", "......X.....", "X.....x.....", "X....x..x...", "X..x..X.x.x.", "X.X.X.X.XX.X"),
            "Los rápidos": ("X..X..X.X.X.", "X..X.xX..X..", "X.X.X.X..X..", "X..X..X.X.XX", "X.xX..X..Xx.", "X.X.X.XxxX..", "X..X.xX.X.X.", "X.X.X.X.X.XX"),
            "Cara a cara": ("X...X...X...", "X...X...X..X", "X.X.X.X.", "X.XXX.X.", "X....X.X.X..", "X....X.XX.X.", "X.XX.XX.XX.X", "X..........."),
            "La estela": ("X.....x.....", "X.....x..x..", "X.....x.....", "X....x......", "X...........", "X...........", "X.....x.....", "X.....X....."),
            "La otra orilla": ("X...........", "", "X...........", "")}, tonos=("R",), lo=33, bombo=True),
        Golpes("manos", "tambor de corteza", lambda v, k: id_.corteza(v, k % 5, "abierto"), {
            ("La orilla", 3): ".........x.x", "La balsa": (".....x...x..", "..x..x...x.x", ".....x..x...", "..x......x..", ".....x...x.x", "..x.x....x..", ".....x..x..x", "..x..x.x.x.x"),
            "Corriente abajo": ("..x.xx.x.x.x", ".x..x..x.x.x", "..x.xx.x.xx.", ".xx.x..x.x.x", "..x..x.x.x.x", ".x..xx.x.xx.", "..x.xx.x.x.x", ".x.x.x.xx.xx"),
            "Algo bajo el agua": ("", ".......x.x..", "", "..x....x..xx", "", "..x..x.x..x.", ".x.x..x.x.x.", ""),
            "La persecución": (".xx.xx.xx.xx", ".x.x.x.xx.xx", ".xx.xx.x..x.", ".xxx.x.x..x.", "..x.xx..x.xx", ".x...x..x..x", ".x..xx.x..xx", ".x.x.x......"),
            "Se escapa": ("", "", "", "", ".....x...x..", "..x..x...x.x", "..x.xx..x.x.", ".xx.xx.x..x."),
            "Los rápidos": (".xx.x..x.x.x", "..x.x.x.x.xx", ".x.x.x.xx.x.", "..x.xx.x.x..", ".x..xx.xx.x.", ".x.x.x....x.", "..x.x..x.x.x", ".x.x.x.x.x.."),
            "Cara a cara": ("..x..x.x..x.", ".x.x..x.x.x.", ".x.x.x.x", ".x...x.x", ".xx..xx.x.xx", ".xx.xx..x.xx", ".x..x..x..x.", ""),
            "La estela": (".....x......", "..x..x......", ".....x...x..", "..x.........", "", "", "", "")}, pan=0.18, zigzag=0.12, humano=4.0),
        Golpes("manos", "tambor de corteza", lambda v, k: id_.corteza(v, k % 5, "seco"), {
            "La balsa": ("...X.....X..", "...X.....X..", "...X......X.", "...X....X...", "...X.....X..", "...X.....X..", "...X......X.", "...X..x..X.."),
            "Corriente abajo": ("...X....X...", "...X......X.", "...X....X.x.", "...X..x...X.", "...X....X...", "...X......Xx", "...X....X.X.", "..X.X....X.."),
            "La persecución": ("...X.....X..", "..X...X....X", "...X.X...X..", "....X....X.X", "...X..X..X..", "..X.X....X.X", "..X..X..X..X", "....X...X.X."),
            ("Se escapa", 5): "...x.....x..", ("Se escapa", 6): "...X.....X..", ("Se escapa", 7): "...X..X..XXX",
            "Los rápidos": ("...X....X...", "...X.....X..", "..X.X....X..", "...X...X..X.", "...X..X..X..", "..X.X..X.X.X", "...X....X..X", "....X...XXXX"),
            "Cara a cara": ("..X...X...X.", "..X...X...XX", "..X...X.", "..X...XX", "...X..X....X", "...X....X..X", "..X..X..X..X", "")}, pan=-0.12, humano=3.0),
        Golpes("semillas", "semillas", lambda v, k: id_.semillas(v, k % 7), {
            ("La orilla", 2): "x..x..x..x..", ("La orilla", 3): "x..x.xx.xx.x", "La balsa": ("..x..x..x..x", "..x..x..x.xx", "..x..x..x..x", "x.xx.xx.x..x"), "Corriente abajo": ("XoxXoxXoXoXo", "xoxxoxXoXoXx", "XoxXoxXoXoXo", "XoxXoxXoXoxx"),
            "El claro de las luciérnagas": ("o.....o.....", "o.....o..o.."), "Algo bajo el agua": ("", "", "", "", "o..o..o..o..", "o..o..o..o..", "o.oo.oo.oo.o", ""),
            "La persecución": ("XooXooXooXoo", "XoXoXoXooXoo", "XoxXoxXoxXox", "XoXoXoXooXxx", "XoxoXoxoXoxoXoxoXoxoXoxo", "XoxoXoxoXoxoXoxoXoxoXoxo", "XoxoXoxoXoxoXoxoXoxoXoxo", "XxxxXxxxXxxxXxxxXxxxXxxx"), "Se escapa": ("", "", "o.....o.....", "o..o..o..o..", "x.ox.ox.ox.o", "x.ox.ox.oxoo", "xoxxoxxoxxox", "xxxxxxxxxxxx"),
            "Los rápidos": ("XoxXoxXoXoXo", "XoxXooXoxXox", "XoXoXoXooXxx", "XoxXoxXoXoXo"), "Cara a cara": ("XoooXoooXooo", "XoooXoooXoxx", "XoXoXoXo", "XoXoXoXx", "XoxXoxXoxXox", "XoxXoxXoxXxx", "XxxXxxXxxXxx", ""),
            "La estela": ("x..o..x..o..", "x..o..x..o.o", "x..o..x..o..", "x.....o.....", "o..o..o..o..", "o..o..o..o..", "o.....o.....", ""), "La otra orilla": ("o.....o.....", "", "", "")}, pan=0.45),
        Golpes("palos", "palos", lambda v, k: id_.palo(v, k % 3, 91 + 3 * (k % 2)), {
            "La balsa": ("", "", "", "...........x", "x....x..x...", "..x....x....", "x....x..x...", "..x....x..x."), "Corriente abajo": ("x..x..x.x.x.", "x..x..x.x..x", "..xx..x.x.x.", "x.x.x.x..x.."),
            "La persecución": ("x..x.x..x.x.", "x.x.x.x..x.."), "Los rápidos": ("x.x..x.x..x.", "x..x.x..x.x.", ".x.x..x.x..x", "x.x.x.x..x.x"), "Cara a cara": ("x...x...x...", "x...x...x...", "x..x..x.", "x..x.x..", "x.x..x.x..x.", "x..x.x..x.x.", "x.xx.xx.xx.x", "")}, pan=-0.5),
        Golpes("cañas huecas", "caña", lambda m, v, k: im.tubo_hueco(m, v, k % 3), {      # los tubos del Estómago, aquí son cañas
            "Corriente abajo": ("..x....x....", "", "..x..x......", ".......x..x."), "La persecución": ("x..x..x..x..", "..x..x..x..x", "x.x..x.x..x.", "x..xx..xx..x"), "Los rápidos": ("..x..x..x..x", "x...x...x...", "..x..x..x..x", "x..x.x.x.x.."),
            "Cara a cara": ("x..xx..xx..x", ".x..x..x..x.", "xx.xx.xx", "x.xx.xxx", "..x..x..x..x", "x...x...x...", "xxx...xxx...", ""), "La estela": ("", "......x.....", "", "...x........")}, tonos=("R", "5", "R", "5", "3", "R+12"), lo=52, zigzag=0.5),
        Golpes("cadena", "cadena", lambda v, k: im.cadena(v, k % 6, 0.12), {      # el poco hierro que queda: la que amarra la balsa
            **{(s, 0): "X..........." for s in ("La balsa", "Se escapa", "La estela")}, "La persecución": ("...x.....x..", "...x.....x.x"), "Los rápidos": ("...x.....x..", "...x..x..x.."), "Cara a cara": ("..x...x...x.", "..x...x...xx", ".x.x.x.x", ".x.x.x.x", "...x.....x..", "...x..x..x..", "...x..x..x..", "")}, pan=0.35),
        Golpes("platillo de agua", "remo", lambda v, k: id_.remo(v, k % 6), {
            **{(s, 0): "X..........." for s in ("La balsa", "Corriente abajo", "La persecución", "Los rápidos", "Cara a cara", "La estela")}, ("Corriente abajo", 4): "X...........", ("Los rápidos", 4): "X...........", ("La persecución", 4): "X...........", ("Cara a cara", 4): "X..........."}, zigzag=0.2),
    ),
    motivo=CORRIENTE,
    registro={"ocarina": (69, 91), "marimba": (52, 93), "kalimba": (57, 98), "voz de la tenia": (45, 76), "zampoña": (69, 91), "arpa": (52, 91), "flauta": (72, 91), "marimba grave": (28, 52), "sub": (28, 52),
              "tambor de lengüetas": (52, 78), "colchón de cañas": (52, 67), "ácido": (40, 76), "tronco": (33, 44), "caña": (52, 78)},
    ambiente=(
        Textura("río y bosque", _fondo),
        Textura("pájaros y cascabel", _animales),
        Textura("luciérnagas", _luces),
        Golpes("balsa", "remo", lambda v, k: id_.remo(v, k % 6), {      # el pulso al explorar: la palada, y la balsa que se queja al volver
            "La orilla": ("", "X...........", "X.....x.....", "X.....x....."), "La balsa": ("X.....x.....",), "Corriente abajo": ("X..o..x..o..", "X..o..x..o.."), "El claro de las luciérnagas": ("x...........", "", "x...........", ""),
            "Algo bajo el agua": ("x...........", "", "x...........", "......x.....", "x...........", "......x.....", "x.....x.....", ""), "La persecución": ("X..x..X..x..",), "Se escapa": ("x...........", "", "x...........", "", "X.....x.....", "X.....x.....", "X..o..x..o..", "X..x..X..x.."),
            "Los rápidos": ("X..x..X..x..",), "Cara a cara": ("X...x...x...", "X...x...x...", "X.x.x.x.", "X.x.x.x.", "X..x..X..x..", "X..x..X..x..", "X..x..X..x..", "X..........."), "La estela": ("X.....x.....",), "La otra orilla": ("x...........", "x...........", "x...........", "")}, zigzag=0.45),
        Golpes("balsa", "madera de la balsa", lambda v, k: id_.cruje(v, k % 7, 0.5), {
            "La orilla": ("......x.....", "......o.....", "", ""), "La balsa": ("...o........", ".........o..", "...o........", "........o..."), "El claro de las luciérnagas": ("", "...o........", "", ".........o.."),
            "Algo bajo el agua": ("......x.....", "...o........", "........x...", ""), "La estela": (".........o..", "", "...o........", ""), "La otra orilla": ("......o.....", "...x........", "", "......o.....")}, zigzag=0.6),
        Voz("eco del bosque", "ocarina", lambda nt, d, v: id_.pad_hojas(nt.midi, d, v, 5), CORRIENTE.en({"La orilla": (0,), "El claro de las luciérnagas": (1,)}, 69), vel=0.7),
    ),
    climax=(
        Golpes("tambores grandes", "tambor de corteza", lambda v, k: id_.corteza(v, k % 5, "grave"), {
            "La orilla": ("X...........", "", "X.....X.....", "X..X..X..X.."), "La balsa": ("X.....x.....", "X.....X.....", "X....x.X....", "X.....X..x.."), "El claro de las luciérnagas": ("X...........", "......X.....", "X.....x.....", "X.....X..X.."),
            "Corriente abajo": ("X..X..X.X.X.", "X.....X.X...", "X..X..X.X.X.", "X.X.X.X..X.."), "Se escapa": ("X...........", "......x.....", "X...........", "X.....X.....", "X.....X.....", "X..X..X.....", "X..X..X.X.X.", "X.X.X.XXXXXX"), "La estela": ("X.....x.....", "", "X...........", ""), "La otra orilla": ("X...........", "......x.....", "X...........", "......x..x.."), "Algo bajo el agua": ("X....X......", "", "X....X...X..", "..........XX", "X....X.X....", "X....X...X.X", "X.X..X.X.X..", "X..........."),
            "La persecución": ("X..X..X..X..", "X.X.X.X..X..", "X.X..XX.X..X", "X.X.X.X..XXX"), "Los rápidos": ("X..X..X.X.X.", "X..X..X.XX.X", "X.X.X.X..X..", "X..X..X..XXX", "X..X..X..X..", "X.X.X.X..X.X", "X..X..X.X.X.", "X.X.X.XXXXXX"), "Cara a cara": ("X...X...X...", "X...X...X.XX", "X.X.X.X.", "XXX.XXX.", "X..X..X..X..", "X..X.XX..X.X", "XX.XX.XX.XX.", "X...........")}, zigzag=0.25),
        Golpes("cascabel", "cascabel", lambda v, k: id_.cascabel(0.42, v, k % 5, 34, 52), {
            "La persecución": ("", ".........X..", "", "......X.....", "", ".........X..", "X.....X.....", "X..X..X..X.."), "Los rápidos": ("", "......X.....", "", "X...........", "", "......X.....", "", "X..X..X..X.."),
            "Cara a cara": ("X...........", "X...X...X...", "X...X...", "X...X...", "......X.....", "......X.....", "X..X..X..X..", "")}, zigzag=0.4),
        Transicion("La balsa", "llegadas", lambda s: id_.glissando(PENTA, s, 0.7), 8.0, 0.4),
        Transicion("Corriente abajo", "llegadas", _subida, 12.0, 0.4, golpe=lambda: [(golpe_grave(28, 0.8, 1), 0.3)]),
        Transicion("El claro de las luciérnagas", "llegadas", lambda s: id_.glissando(PENTA, s, 0.7), 10.0, 0.5),
        Transicion("Algo bajo el agua", "llegadas", lambda s: id_.cascabel(s, 0.8, 2), 12.0, 0.35, golpe=lambda: [(golpe_grave(28, 1.6, 2), 0.4)]),
        Transicion("La persecución", "llegadas", _subida, 7.0, 0.6, golpe=lambda: [(id_.zambullida(1.0, 1), 0.8), (golpe_grave(28, 1.2, 3), 0.35)]),
        Transicion("Se escapa", "llegadas", _ola, 8.0, 0.35, golpe=lambda: [(id_.zambullida(1.0, 2), 0.9)]),
        Transicion("Los rápidos", "llegadas", _subida, 32.0, 0.5, golpe=lambda: [(id_.zambullida(1.0, 3), 0.8), (golpe_grave(28, 1.6, 4), 0.35)],
                   redoble=lambda v, k: id_.corteza(v, k % 5, "abierto" if k % 3 else "grave"), patron=("X..X..X..X..", "X.XX.XX.XXXX", "X.XX.XXXXXXX"), g_redoble=0.55),
        Transicion("Cara a cara", "llegadas", lambda s: id_.cascabel(s, 1.0, 3, 20, 60), 12.0, 0.4, golpe=lambda: [(id_.zambullida(0.9, 4), 0.6), (golpe_grave(28, 1.4, 5), 0.35)]),
        Transicion("La estela", "llegadas", lambda s: id_.glissando(PENTA, s, 0.8, False), 9.0, 0.6, golpe=lambda: [(id_.zambullida(1.0, 5), 0.8)]),
        Transicion("La orilla", "llegadas", lambda s: id_.glissando(PENTA, s, 0.5), 8.0, 0.2),
    ),
    mesa={
        # Melodía
        "ocarina": Canal(M, 0.0, (380, 12000), ((3000, 4.0, 0.7),), sala=-11, eco=-17, tema=True),
        "marimba solo": Canal(M, 0.5, (240, 12000), ((3000, 4.0, 0.7),), sala=-13, eco=-22, tema=True),
        "kalimba solo": Canal(M, 0.0, (300, 13000), ((3200, 3.0, 0.7),), sala=-9, eco=-12, tema=True),
        "tenia solo": Canal(M, 0.0, (110, 7000), ((900, 2.0, 0.9),), sala=-14, eco=-20, tema=True),
        "zampoña": Canal(M, 0.0, (380, 13000), ((2600, 3.5, 0.7),), sala=-14, eco=-22, tema=True),
        "arpa solo": Canal(M, 0.0, (260, 12000), ((2900, 3.0, 0.7),), sala=-10, eco=-16, tema=True),
        "doble de madera": Canal(M, -6.0, (220, 9000), ((2800, 3.0, 0.7),), pan=0.2, sala=-15, cede=2),
        "llamada": Canal(M, -6.0, (380, 9000), pan=0.45, sala=-7, eco=-12, cede=2),
        "flauta": Canal(M, -7.0, (420, 9000), pan=-0.35, sala=-9, cede=3),
        "susto": Canal(M, -6.0, (420, 10000), pan=-0.5, sala=-8, eco=-10, cede=2),
        # Armonía
        "marimba": Canal(R, -5.0, (170, 7000), ((2600, 3.0, 0.7),), pan=-0.2, ancho=1.4, sala=-16, cede=4),
        "arpa": Canal(R, -5.0, (170, 10000), ((2900, 3.0, 0.7),), pan=0.25, ancho=1.4, sala=-12, cede=4),
        "kalimba": Canal(R, -7.0, (400, 12000), ((3200, 3.0, 0.7),), ancho=1.5, sala=-12, eco=-14, cede=4),
        "lengüetas": Canal(R, -5.5, (170, 7000), pan=-0.1, ancho=1.4, sala=-13, cede=4),
        "cañas": Canal(R, -8.0, (170, 3400), ((600, -2.0, 0.8),), ancho=1.6, sala=-12, cede=5),
        # Bajo: la madera da la nota y el golpe; el sub, el peso
        "bajo de madera": Canal(B, 0.0, (45, 2600), ((160, 1.5, 0.9), (420, -2.0, 0.8)), ancho=0.0, sala=None, bombeo=0.35, cede=5),
        "sub": Canal(B, -1.5, (34, 260), ancho=0.0, sala=None, bombeo=0.5),
        # Percusión
        "tronco": Canal(P, 2.0, (34, 4500), ((62, 1.5, 1.0), (300, -2.5, 0.9)), ancho=0.0, sala=-24, pico=15),
        "manos": Canal(P, -1.5, (150, 11000), ((240, 1.0, 1.0), (3200, 3.0, 0.7)), sala=-17, cede=3, pico=15),
        "semillas": Canal(P, -8.0, (3200, 16500), sala=-22),
        "palos": Canal(P, -7.5, (900, 12000), sala=-14, cede=2),
        "cañas huecas": Canal(P, -7.0, (190, 4500), sala=-16, cede=3),
        "cadena": Canal(P, -8.0, (3800, 16500), sala=-18),
        "platillo de agua": Canal(P, -6.0, (250, 11000), sala=-13, cede=3),
        # Combate: la tenia y lo que la persigue
        "tenia": Canal(C, -2.5, (100, 5200), ((800, 1.5, 0.9),), pan=0.3, sala=-16, eco=-20, cede=4),
        "ácido": Canal(C, -3.0, (110, 4500), ((1300, 1.5, 0.9),), pan=-0.35, sala=-20, bombeo=0.3, cede=4),
        "tambores grandes": Canal(C, 0.5, (55, 3500), ((95, 1.5, 0.9), (330, -2.0, 0.8)), sala=-17, pico=15),
        "cascabel": Canal(C, -7.0, (1700, 13000), sala=-15),
        "llegadas": Canal(C, -1.0, (34, 11000), ((300, -2.0, 0.8),), sala=-13, cruza=True, pico=15),
        # Ambiente
        "río": Canal(A, -7.0, (170, 8000), ((2200, 3.0, 0.7),), ancho=1.4, sala=-24, cede=5),
        "bosque": Canal(A, -11.0, (500, 9000), ancho=1.4, sala=-20, cede=4),
        "pájaros": Canal(A, -8.0, (900, 9000), sala=-3, eco=-8),
        "cascabel lejos": Canal(A, -8.0, (1700, 11000), sala=-4),
        "luces": Canal(A, -9.0, (900, 12000), sala=-5, eco=-10),
        "balsa": Canal(A, -6.0, (110, 6500), sala=-10, cede=3),
        "eco del bosque": Canal(A, -8.0, (380, 6000), pan=0.4, sala=-2),
    },
    espacio=Espacio(
        salas={A: (2.8, 5500), R: (1.9, 6000), M: (1.8, 7500), B: (0.3, 1500), P: (0.8, 7500), C: (1.2, 6500)},
        resonancias=((330, 0.30, 1), (494, 0.28, 1), (740, 0.24, 2)), eco=4 * O, bombeo=0.12),
)
