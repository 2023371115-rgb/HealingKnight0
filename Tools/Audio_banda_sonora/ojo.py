"""
OJO: EL PALACIO DEL TIRANO (160 BPM, Fa sostenido menor armónico). 88 compases, 2 min 12 s.

La idea es aguantar la respiración: la guitarra barítono anda de puntillas (Re cae a Do sostenido y se queda quieta), y cada tanto pasa el
haz: todo se calla mientras cruza. Al principio pasa una vez cada ocho compases; luego cada cuatro, cada dos... hasta que te ve. La alarma
suena con las mismas dos notas de las puntillas: Re, Do sostenido.
"""
import compositor_v7 as cv
import instrumentos_mundos as im
import instrumentos_nervioso as iv
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Voz, escrito, fijo, relativa, tema
from generar_musica_adaptativa import bombo, caja, sint_reese, sint_sub
from mesa_mundos import Espacio
from taller import arregla, callan, canal, en, figura, fondo, gol, hondo, llega, octavas, sucesos

ESCALA = {6, 8, 9, 11, 1, 2, 5}
PUNTILLAS = Motivo((0, 7, 8), (7, 1, 6), "b6! 5 b6")

FORMA = (
    Seccion("La noche", "Intro", 8, "F#m F#m D C# F#m D G#dim C#", fuerza=(0.68, 0.82)),
    Seccion("De puntillas", "A", 8, "F#m F#m D C# F#m F#m Bm C#7", fuerza=(0.78, 0.86)),
    Seccion("El corredor", "A", 8, "F#m Aaug Bm F#m D Fdim G#dim C#", fuerza=(0.84, 0.92)),
    Seccion("La mirada", "B", 8, "D D C# C# Bm Bm G#dim C#", fuerza=(0.80, 0.90)),
    Seccion("Detrás de la cortina", "B", 8, "F#m D Bm C# F#m D G#dim C#", fuerza=(0.72, 0.84)),
    Seccion("Los guardias", "A", 8, "F#m Bm F#m C# D Bm G#dim C#", fuerza=(0.88, 0.96)),
    Seccion("Los espejos", "B", 8, "F#m Aaug D Fdim Bm F#m G#dim C#", fuerza=(0.82, 0.96), pausa=(7, 12, 16)),
    Seccion("¡Visto!", "Clímax", 8, "F#m D Bm C# F#m D G#dim C#", fuerza=(1.0,)),
    Seccion("La huida", "Clímax", 8, "F#m F#m D D Bm C# F#m C#", fuerza=(1.0,)),
    Seccion("Sin aliento", "B", 8, "D F#m Bm F#m D Fdim G#dim C#", fuerza=(0.86, 0.74)),
    Seccion("Otra vez la sombra", "Resolución", 8, "F#m F#m D C# F#m F#m C# C#", fuerza=(0.76, 0.66)),
)

TEMA = {
    "La noche": ("", "r/8 D5/4! C#5/4", "", "r/4 G#4/2 F5/2 C#5/8", "r/8 F#5/4! C#5/4", "A4/6! F#4/2 D5/8", "r/4 B4/2 D5/2 G#5/8", "r/8 C#5/2! D5/2 C#5/2 r/2"),
    "De puntillas": (
        "D5/7! C#5/1 D5/6 r/2", "r/2 G#4/1 A4/1 F#4/4! C#5/6 r/2", "D5/7! C#5/1 F#5/6 r/2", "r/2 F5/1 G#5/1 C#5/2! A4/1 B4/1 r/8",
        "D5/7! C#5/1 A5/6 r/2", "r/2 G#5/1 F#5/1 C#5/4! A4/6 r/2", "B4/7! C#5/1 D5/6 r/2", "r/2 C#5/1 F5/1 G#5/4! B5/2 r/6"),
    "El corredor": (
        "F#4/1! r/1 F#4/1 G#4/1 A4/1! r/1 G#4/1 r/1 F#4/1! r/1 C#5/1 r/1 A4/2 r/2", "A4/1! r/1 A4/1 B4/1 C#5/1! r/1 B4/1 r/1 A4/1! r/1 F5/1 r/1 C#5/2 r/2", "B4/1! r/1 B4/1 C#5/1 D5/1! r/1 C#5/1 r/1 B4/1! r/1 F#5/1 r/1 D5/2 r/2", "C#5/2! A4/2 F#5/8! r/4",
        "A5/1! r/1 A5/1 G#5/1 F#5/1! r/1 D5/1 r/1 A5/1! r/1 F#5/1 r/1 D5/2 r/2", "G#5/1! r/1 G#5/1 F#5/1 F5/1! r/1 B4/1 r/1 G#5/1! r/1 F5/1 r/1 B4/2 r/2", "D5/1! r/1 B4/1 r/1 G#4/1! r/1 B4/1 r/1 D5/1! r/1 F5/1 r/1 G#5/2 r/2", "G#5/2! F5/2 C#5/8! r/4"),
    "La mirada": ("D5/12!^ F#5/4^", "A5/16!", "G#5/10!^ F5/6^", "C#5/12! r/4", "F#5/12!^ D5/4^", "B5/16!", "B5/6!^ G#5/4^ D5/6^", "F5/4^ C#5/8! r/4"),
    "Detrás de la cortina": ("r/4 C#4/4 F#4/4 A4/4", "F#4/8! D4/4 r/4", "r/4 D4/4 F#4/4 B4/4", "G#4/8! F4/4 r/4", "r/4 F#4/4 A4/4 C#5/4", "D5/8! A4/4 r/4", "r/4 B4/4 D5/4 G#5/4", "F5/6! G#5/2 C#5/4 r/4"),
    "Los guardias": (
        "F#4/3! F#4/1 A4/4! C#5/3! A4/1 F#4/4", "B4/3! B4/1 D5/4! F#5/3! D5/1 B4/4", "A4/3! A4/1 C#5/4! F#5/2! F5/2 F#5/2 r/2", "G#5/4! F5/4 C#5/6! r/2",
        "D5/3! D5/1 F#5/4! A5/3! F#5/1 D5/4", "F#5/3! F#5/1 D5/4! B4/3! C#5/1 D5/4", "B4/2! D5/2 G#5/2! D5/2 B5/2! G#5/2 F5/2 D5/2", "C#5/4! r/2 C#5/1 F5/1 G#5/4! r/4"),
    "Los espejos": ("D5/3! C#5/1 F#5/4 r/8", "F5/3! C#5/1 A5/4 r/8", "F#5/3! D5/1 A5/4 r/8", "G#5/3! F5/1 B5/4 r/8", "F#5/3! D5/1 B5/4! F#5/3 D5/1 B4/4", "C#6/3! A5/1 F#5/4! C#5/3 A4/1 F#4/4", "D6/2! B5/2 G#5/2 D5/2 B5/2! G#5/2 D5/2 B4/2", "C#5/2! F5/2 G#5/2 C#6/2 F5/4! r/4"),
    "¡Visto!": (
        "D6/3! C#6/1 D6/4! F#6/2 D6/2 C#6/2 A5/2", "A5/3! F#5/1 D6/4! A5/2 B5/2 A5/2 F#5/2", "B5/3! D6/1 F#6/4! D6/2 C#6/2 B5/2 F#5/2", "G#5/3! B5/1 C#6/4! F6/2 C#6/2 G#5/4",
        "D6/3! C#6/1 A5/2 C#6/2 F#6/4! C#6/4", "F#6/3! D6/1 A5/2 D6/2 A6/4! F#6/4", "G#6/2! D6/2 B5/2 D6/2 F6/2! D6/2 B5/2 G#5/2", "C#6/2! F6/2 G#6/4! F6/2 C#6/2 r/4"),
    "La huida": (
        "F#5/1! G#5/1 A5/1 C#6/1 F#6/4! C#6/2 A5/2 F#5/4", "A5/1! B5/1 C#6/1 F#6/1 A6/4! F#6/2 C#6/2 A5/4", "D6/3! C#6/1 D6/2 A5/2 F#6/4! D6/4", "A5/3! F#5/1 A5/2 D6/2 F#6/4! A6/4",
        "F#6/2! D6/1 B5/1 F#5/4! D6/2! B5/1 F#5/1 D5/4", "F6/2! C#6/1 G#5/1 F5/4! B5/2! G#5/1 F5/1 C#5/4", "F#5/2! A5/2 C#6/2 F#6/2 D6/4! C#6/4", "G#5/2! B5/2 C#6/2 F6/2 G#6/4! r/4"),
    "Sin aliento": ("F#5/8! D5/8", "C#5/12! r/4", "D5/8! B4/8", "A4/12! r/4", "r/4 A4/4 D5/4 F#5/4", "F5/8! B4/8", "D5/6! B4/4 G#4/6", "C#5/8 r/8"),
    "Otra vez la sombra": ("D5/7! C#5/1 D5/4 r/4", "r/2 G#4/1 A4/1 F#4/4! r/8", "r/8 D5/7! C#5/1", "r/8 C#5/4! G#4/4", "D5/7! C#5/1 r/8", "r/10 A4/2 F#4/4", "r/2 F4/1 G#4/1 C#5/4 r/8", "G#4/4 r/12"),
}
ESPEJO = {      # lo mismo, visto al revés
    "Los espejos": ("r/8 F#4/3! G#4/1 C#4/4", "r/8 A4/3! B4/1 F4/4", "r/8 A4/3! D5/1 F#4/4", "r/8 B4/3! D5/1 G#4/4", "B4/3! D5/1 F#4/4! B4/3 D5/1 F#5/4", "F#4/3! A4/1 C#5/4! F#4/3 A4/1 C#5/4", "G#4/2! B4/2 D5/2 G#5/2 B4/2! D5/2 G#5/2 B5/2", "F5/2! C#5/2 G#4/2 F4/2 C#5/4! r/4"),
    "El corredor": ("", "", "", "r/12 C#5/1 B4/1 A4/1 G#4/1", "", "", "", "r/12 F5/1 D5/1 C#5/1 B4/1"), "Detrás de la cortina": ("r/12 F#5/4", "r/8 A4/8", "r/12 F#5/4", "r/8 C#5/8", "r/12 A5/4", "r/8 F#5/8", "r/12 B5/4", "r/8 G#4/4 r/4"),
    "De puntillas": ("", "r/10 A4/6", "", "r/10 F4/6", "", "r/10 F#4/6", "", "r/10 F5/6"), "Los guardias": ("r/12 C#5/1 F#5/1 A5/2", "", "", "r/8 C#5/1 F5/1 G#5/6", "", "r/12 B4/1 D5/1 F#5/2", "", "r/6 G#5/1 F5/1 C#6/4 r/4")}
AGUDA = {"La huida": ("C#6/16!^", "A5/16!^", "F#6/8!^ D6/8^", "A5/16!", "B5/8!^ D6/8^", "C#6/8!^ G#5/8^", "A5/8!^ C#6/8^", "F6/12! r/4"), "¡Visto!": ("", "", "F#6/16!^", "F6/12! r/4", "", "", "D6/8!^ F6/8^", "G#6/12! r/4")}

PASOS = {      # el contrabajo: de puntillas, nunca dos compases iguales
    "La noche": ("", "", "R! r r r r r r r r r r r r r r r", "R! r r r r r r r R r r r r r r r", "R! r r r r r r r r r r r r r r r", "R! r r r r r r r 5 r r r r r r r", "R! r r r r r r r R r r r 5 r r r", "R! r r r R r r r r r r r r r 5 r"),
    "De puntillas": ("R! r r r r r 5 r R r r r r r r r", "R! r r r r r 5 r 3 r r r 2 r r r", "R! r r r r r 5 r R r r r r r 3 r", "R! r r r 3 r r r 5 r r r r r r r", "R! r r 5 r r R r r r 3 r r r 2 r", "R! r r r 5 r r 3 r r R r r r r r", "R! r r 3 r r 5 r r r R+12 r r r 5 r", "R! r r r R r r r r r 3 r 5 r 7 r"),
    "El corredor": ("R! r r R r r 5 r R r r 3 r r 2 r", "R! r r R r r 3 r R r r 3 r r R r", "R! r r 5 r r 3 r R r r 5 r r R+12 r", "R! r r r r r r r R r 2 r 3 r 5 r", "R! r r R r r 3 r 5 r r R+12 r r 5 r", "R! r r 3 r r 5 r R+12 r r 5 r r 3 r", "R! r 3 r 5 r R+12 r 5 r 3 r 5 r 3 r", "R! r r r R r r r r r r r r r r r"),
    "Detrás de la cortina": ("R! r r r r r r r r r r r r r r r", "R! r r r r r r r 5 r r r r r r r", "R! r r r r r r r r r r r 3 r r r", "R! r r r r r r r r r r r r r r r", "R! r r r r r r r 5 r r r r r r r", "R! r r r 3 r r r r r r r r r r r", "R! r r r 3 r r r 5 r r r r r r r", "R! r r r r r R r R r r r r r r r"),
    "Sin aliento": ("R! r r r r r 5 r R r r r r r r r", "R! r r r r r r r 3 r r r 2 r r r", "R! r r r 5 r r r r r r r r r r r", "R! r r r r r r r r r r r r r r r", "R! r r r 3 r r r 5 r r r r r r r", "R! r r r r r r r R r r r r r r r", "R! r r r r r r r r r r r r r r r", "R! r r r r r r r r r r r r r r r"),
    "Otra vez la sombra": ("R! r r r r r r r r r r r r r r r", "", "R! r r r r r r r r r r r r r r r", "", "R! r r r r r 5 r R r r r r r r r", "", "R! r r r r r r r r r r r r r r r", "")}
SUB = {"De puntillas": ("R! - - - r r r r r r r r r r r r", "R! - - - r r r r r r R - - - r r", "R! - - - r r r r r r r r r r r r", "R! - - - - - - - r r r r r r r r"), "El corredor": ("R! - r r r r r r R - r r r r r r", "R! - r r r r r r R - r r r r r r", "R! - r r r r r r R - r r r r r r", "R! - - - - - - - - - - - r r r r"),
       "La mirada": ("R! - - - - - - - - - - - - - - -", "R - - - - - - - - - - - r r r r"), "Detrás de la cortina": ("R! - - - - - - - r r r r r r r r", "R! - - - - - r r r r r r r r r r"), "Los guardias": ("R! - - - r r r r R - - - r r r r", "R! - - - r r 5 - - - r r r r r r"),
       "Los espejos": ("R! - - - - - r r r r r r r r r r", "R! - - - r r r r R - - - r r r r"), "¡Visto!": ("R! - - - - - - - r r R - - - r r", "R! - - - - - r r R - - - - - r r"), "La huida": ("R! - - - - - r r R - - - r r r r", "R! - - - r r R - - - r r R - - -"), "Sin aliento": ("R! - - - - - - - - - - - r r r r", "R - - - - - - - r r r r r r r r")}


def _muerde(*compases):
    sale = [[(float(a), float(b), g, int(m)) for a, b, g, m in (x.split(".") for x in c.split())] for c in compases]
    return lambda i: sale[i % len(sale)]


ACECHA = {      # el bajo que acecha: al principio solo asoma; cuando te ven, muerde
    "De puntillas": _muerde("", "", "", "10.6.R.0", "", "", "", "8.8.R.1"), "El corredor": _muerde("", "14.2.3.3", "", "8.8.R.1", "", "14.2.5.3", "", "4.12.R.1"),
    "La mirada": _muerde("0.16.R!.0", "0.8.R.2 8.8.R.0", "0.16.R!.0", "0.6.R.3 8.4.R.2", "0.16.R!.0", "0.8.R.2 8.8.R.4", "0.8.R!.2 8.8.3.2", "0.4.R!.3 4.8.R.1"),
    "Los guardias": _muerde("0.3.R!.0 4.4.R.2 8.3.5.0 12.4.R.3", "0.3.R!.0 4.4.3.2 8.3.5.3 12.4.R.1", "0.3.R!.3 4.4.R.2 8.2.R+12.3 10.6.R.2", "0.6.R!.1 6.2.R.3 8.6.5.4", "0.3.R!.0 4.4.R.2 8.3.3.0 12.4.5.3", "0.3.R!.0 4.4.5.2 8.3.R.3 12.4.3.1", "0.4.R!.2 4.4.3.2 8.4.5.2 12.4.R+12.4", "0.4.R!.3 6.2.R.3 8.4.R!.4"),
    "Los espejos": _muerde("0.8.R!.1", "0.8.R!.1", "0.6.R!.0 6.2.R.3", "0.6.R!.0 6.2.3.3", "0.4.R!.2 8.4.5.2", "0.4.R!.2 8.4.3.2", "0.8.R!.4 8.8.R.4", "0.8.R!.4 8.4.R.3"),
    "¡Visto!": _muerde("0.2.R!.3 3.1.R.0 4.2.R+12.3 7.1.5.0 8.6.R.4", "0.2.R!.3 3.1.R.0 6.2.3.3 8.4.5.2 13.3.R.3", "0.4.R!.2 6.2.R.3 8.2.5.3 11.5.R.1", "0.2.R!.3 2.2.R.3 6.2.b2.3 8.8.R.4", "0.3.R!.0 3.3.R.3 6.2.R+12.3 8.4.R.2 14.2.5.3", "0.3.R!.0 4.4.3.2 8.3.5.0 12.4.R+12.4", "0.4.R!.4 4.4.3.4 8.4.5.4 12.4.R+12.4", "0.2.R!.3 4.2.R!.3 8.4.R!.4"),
    "La huida": _muerde("0.1.R!.0 1.1.R.3 3.1.R.0 4.2.5.3 7.1.R.3 8.2.R!.3 11.1.R.0 12.4.3.2", "0.1.R!.0 1.1.R.3 3.1.R.0 4.2.R+12.3 7.1.5.3 8.6.R.4", "0.2.R!.3 3.2.R.3 6.2.5.3 9.2.R.3 12.4.3.2", "0.2.R!.3 3.2.R.3 6.2.3.3 8.8.R.4", "0.1.R!.0 1.1.R.3 3.1.R.0 6.2.5.3 8.2.R!.3 10.6.3.2", "0.3.R!.3 4.3.3.3 8.8.5.4", "0.2.R!.3 3.1.R.0 4.2.3.3 7.1.3.0 8.2.5.3 11.1.5.0 12.4.R+12.4", "0.2.R!.3 4.2.R!.3 8.4.R!.4"),
}
RIFF = {      # palma apagada, muy abajo: los guardias llevan botas
    "La noche": ("r r r r r r r r R! r r r r r r r", "R! r r r r r R r r r r r r r r r", "r r r r r r r r R! r r R r r r r", "R! r r r r r r r 5 r r R r r r r", "R! r r r r r R r r r R r r r r r", "R! r r R r r r r r r r r R r R r", "R! r r r r r R r R r r R r r r r", "R! r r R r r R r 5! r 5 r 5 r 5 r"),
    "Otra vez la sombra": ("R! r r R r r R r r r r r r r r r", "r r r r r r r r R! r r R r r r r", "R! r r r r r r r r r R r R r r r", "5! r r r r r r r r r r r r r r r", "R! r r R r r r r R r r r r r r r", "r r r r R! r r r r r r r r r R r", "5! r r r r r r r 5 r r r r r r r", "R! r r r r r r r r r R r r r r r"),
    "Los guardias": ("R! r r R R! r r r R! r r R 5! r r r", "R! r r R R! r r r 3! r r 3 R! r r r", "R! r r R R! r r r R! r R r 5! r R r", "R! r r r r r r r R! r R R 5! r r r", "R! r r R R! r r r 5! r r 5 R! r r r", "R! r r R 3! r r r R! r r R 5! r r r", "R! r R r 3! r 3 r 5! r 5 r 3! r 3 r", "R! r r r r r R R R! r r r r r r r"),
    "¡Visto!": ("R! R r R R r R! R r R R r 5! r 3 r", "R! r R R r R R! r R R r R 3! r 5 r", "R! R r R R r R! R r 5 5 r 3! r R r", "R! R R r R! R R r b2! r b2 r R! r r r", "R! R r R R r 5! 5 r R R r R! r 3 r", "R! r R R r R 3! r 3 5 r 5 R! r 5 r", "R! r R r 3! r 3 r 5! r 5 r 3! r 5 r", "R! r r r R! r r r R! R R R r r r r"),
    "La huida": en("23467", ("R! R R r R! R R r R! R R r 5! 5 r r", "R! R r R R! r R R 5! 5 r 5 3! r R r", "R! R R r R! R R r 3! 3 3 r 5! r 5 r", "R! r R R r R R! r 5 5 r 5 R! r r r", "R! R r R 3! 3 r 3 5! 5 r 5 R! r R r")), "El corredor": en("48", ("r r r r r r r r R! r r R 5! r r r",))}

REPARTO = {      # quién se atreve a moverse en cada compás
    "De puntillas": {"bombo": "3578", "escobillas": "1267", "chasquidos": "234678"},
    "El corredor": {"bombo": "3567", "escobillas": "1267", "chasquidos": "1235", "charles": "567", "caja": "267"},
    "Los guardias": {"bombo": "123678", "caja": "123678", "caja electrónica": "26", "escobillas": "36", "chasquidos": "17", "charles": "367"},
    "Los espejos": {"bombo": "24678", "escobillas": "1357", "charles": "68", "caja": "5678", "chasquidos": "134"},
    "¡Visto!": {"bombo": "1245678", "caja": "1234678", "caja electrónica": "126", "charles": "1267", "ride": "256"},
    "La huida": {"bombo": "1245678", "caja": "1234678", "caja electrónica": "2467", "charles": "1246", "ride": "56"},
}

OJO = Mundo(
    nombre="Nervioso_Ojo", base="", bpm=160, tonica=6, escala=frozenset(ESCALA), titulo="El palacio del tirano",
    idea="infiltrarse: puntillas, silencio, y un haz que pasa cada vez más seguido hasta que te ve", forma=FORMA, tema=TEMA,
    protagonistas=(
        Voz("guitarra barítono", "guitarra con trémolo", lambda nt, d, v: iv.guitarra_tremolo(nt.midi, round(d + 0.12, 3), v), octavas(tema("De puntillas", "El corredor", "Los espejos", "Otra vez la sombra"), -12), vel=0.86, humano=4.0, tema=True),
        Voz("pupila", "pupila", lambda nt, d, v: iv.pupila(nt.midi, d, v, nt.i % 3, 1.0), tema("La noche", "Detrás de la cortina", "Sin aliento"), vel=0.86, puerta=1.0, tema=True),
        Linea("la mirada", "theremin", lambda c: iv.sint_theremin(c.p, 0.3), tema("La mirada"), puerta=0.96, tema=True),
        Frase("guardia", "guitarra distorsionada", vm.guitarra(gana=15, vibra=20.0), octavas(tema("Los guardias"), -12), tema=True),
        Frase("guitarra", "guitarra distorsionada", vm.guitarra(gana=16, vibra=30.0), octavas(tema("¡Visto!", "La huida"), -12), tema=True),
        Linea("doble eléctrico", "sintetizador", lambda c: cv.sint_lead("cuadrada", 1300.0, 3.0, ataque=0.004, caida=0.2, sosten=0.5, vib_cents=8.0), tema("¡Visto!", "La huida"), puerta=0.84),
        Voz("espejo", "pupila", lambda nt, d, v: iv.pupila(nt.midi, d, v, nt.i % 3, 1.0), escrito(ESPEJO), vel=0.8, puerta=1.0),
        Linea("ojo abierto", "theremin", lambda c: iv.sint_theremin(c.p, 0.45), escrito(AGUDA), puerta=0.96),
        Voz("contrabajo", "contrabajo", lambda nt, d, v: iv.contrabajo(nt.midi, max(d, 0.32), v, nt.i % 4), relativa(PASOS, 28, ESCALA), vel=0.86, humano=4.0),
        Linea("sub", "sub", lambda c: sint_sub, relativa(callan(SUB, El_corredor="13567", Los_guardias="12367", **{"¡Visto!": "12568", "La_huida": "134568"}), 29, ESCALA), puerta=0.92),
        Linea("acecho", "neuro", lambda c: sint_reese(c.p, 130.0, 1500.0, 2.4, 2.3, 4200), relativa(callan(ACECHA, Los_guardias="1234678", Los_espejos="245678", **{"¡Visto!": "1235678", "La_huida": "1245678"}), 41, ESCALA), puerta=0.9),
    ),
    secundarios=(
        Acordes("cuerdas de seda", "guitarra limpia", lambda nt, d, v: im.guitarra_limpia(nt.midi, d, v, 0.35), {      # guitarra de ambiente: aparece, no ataca
            "La noche": figura("", "*---------------", "", "*---------------", "", "*---------------", "*---------------", "*-------........", v=0.5), "De puntillas": figura("....*-----......", "........*-------", "....*-----......", "........*---....", v=0.5), "La mirada": figura("*-------........", "........*-------", v=0.5), "Detrás de la cortina": figura("*---------------", "........*-------", v=0.46),
            "Los espejos": figura("0..1..2..3..2.1.", "3..2..1..0..1.2.", v=0.5), "Sin aliento": figura("*---------------", "....*-----------", v=0.5), "Otra vez la sombra": figura("", "........*-------", "", "*-----------....", v=0.48)}, entre=(50, 69), n=4, vel=0.55, cola=0.5, abre=0.55, humano=6.0),
        Acordes("cortinajes", "voces digitales", lambda nt, d, v: iv.coro_digital(nt.midi, d, v, "u", nt.voz, 0.3), {"La mirada": None, "¡Visto!": None, "La huida": None, "Los guardias": figura("*---------------", "*-------*-------", v=0.5), "Los espejos": en("5678", figura("*---------------", v=0.5)), "Sin aliento": en("12356", figura("*---------------", v=0.48)), "La noche": en("5678", figura("*---------------", v=0.44))}, entre=(49, 68), n=4, vel=0.54, abre=0.35, cola=0.1),
        Acordes("lámparas", "pulso digital", lambda nt, d, v: im.pulso_digital(nt.midi, 0.06, v), {      # un punto de luz que se enciende cada tanto
            "La noche": en("34678", figura("0.......1.......", "......2.........", "0...1...2...3...", v=0.5)), "De puntillas": figura("..0.....2.......", "......1.....3...", "..0.....3.......", "....1.2.........", "..2.....0.......", "......3.....1...", "..1..2..3.......", "0.1.2.3.........", v=0.5),
            "El corredor": en("123567", figura("..01..23..12..30", "..12..30..21..03", "..23..10..32..01", v=0.5)), "Los guardias": en("3478", figura("0123....0123....", "....3210........", v=0.5)), "Los espejos": en("5678", figura("0123321001233210", "3210012332100123", "0213021332103210", "012301230123....", v=0.5)), "¡Visto!": en("2468", figura("0.12.30.1.23.01.", "0123012301230123", v=0.54)), "La huida": en("1358", figura("0123012301230123", "3210321032103210", "0213021302130213", "012301230123....", v=0.54)), "Detrás de la cortina": en("2468", figura("........0.......", "..........1.2...", v=0.44)), "Sin aliento": en("347", figura("....0.......1...", v=0.44))}, entre=(68, 86), n=4, abre=0.75),
        Acordes("cuerdas graves", "supersierra", lambda nt, d, v: iv.arpegiador(nt.midi, d, v, 0.25, nt.i % 3), {"El corredor": en("1235", figura("b..b..b...b..b..", "b..b..b..b..b...", v=0.5)), "Los guardias": en("1256", figura("m...m...m...m.m.", "m...m.m.m...m...", v=0.52)), "La huida": figura("b.bb.bb.b.bb.bb.", "bb.bb.b.bb.bb.b.", v=0.54), "¡Visto!": en("1357", figura("*.....*...*.....", "*..*......*..*..", v=0.56))}, entre=(49, 66), n=4, abre=0.45),
        Frase("botas", "guitarra apagada", vm.guitarra(lambda nt: (0, 7, 12) if nt.acento else (0, 7), gana=22, tomas=2, abre=0.9, puerta=0.9, pua=2.0, hueco=4.0, apagada=lambda nt: not nt.acento), relativa(RIFF, 42, ESCALA)),
        Linea("alarma que muerde", "gruñido neuro", lambda c: sint_reese(c.p, 420.0, 2600.0, 3.0, 2.8), relativa({"¡Visto!": lambda i: [(8, 4, "b6", 4), (12, 4, "5", 4)] if i in (0, 4) else [(14, 2, "R", 3)] if i in (1, 5) else [], "La huida": lambda i: [(12, 2, "5", 3), (14, 2, "R", 3)] if i in (1, 3, 6) else [], "Los guardias": lambda i: [(8, 8, "R", 0)] if i in (3, 7) else []}, 49, ESCALA), puerta=0.85),
    ),
    percusion=arregla((
        Golpes("bombo", "bombo", fijo(bombo("dnb")), {
            "La noche": gol("0000 1000 0000 1000 1000 1000 1000 1010"), "Otra vez la sombra": gol("1000 0000 1000 0000 1000 0000 0000 1000"), "De puntillas": gol("1000 0000 1000 0050 1000 0000 1000 0010"), "El corredor": gol("1005 1000 1005 1000 1050 1005 1010 1000"), "La mirada": gol("1000 0000 1000 0000 1000 0000 1000 0010"), "Detrás de la cortina": gol("3000 0000 3000 0000 3000 0000 3000 0030"), "Los guardias": gol("1500 1005 1500 1000 1500 1050 1010 1000"),
            "Los espejos": gol("1000 1000 1000 1005 1010 1010 1111 1000"), "¡Visto!": gol("3050 1505 3055 1051 1h50 3005 1111 1110"), "La huida": gol("1050 3005 1055 1h50 3050 1505 1551 1110"), "Sin aliento": gol("1000 1000 0000 1000 0000 1000 0000 0000")}, bombo=True),
        Golpes("caja", "caja", lambda v, k: im.caja_banda(v, k % 5), {
            "El corredor": gol("0000 0010 0000 0010 0000 0010 001o 0077"), "Los guardias": gol("0010 0o10 0010 001M 0010 0o1o 0a0a 1077"), "Los espejos": gol("0000 0000 0000 0000 0010 0010 xx77 i000"), "¡Visto!": gol("0101 01o1 0o0g 0101 01s1 010v 0a0a 1010"), "La huida": gol("0101 0oK1 0101 01s1 010g 0101 0T0T 10M0")}, pan=0.04),
        Golpes("caja electrónica", "caja", lambda v, k: caja("dnb", k % 4) * v, {"¡Visto!": gol("0101 0101 0101 0101 0101 0101 0000 0000"), "La huida": gol("0101 0101 0101 0101 0101 0101 0101 0000"), "Los guardias": gol("0010 0010 0010 0010 0010 0010 0000 0000")}),
        Golpes("escobillas", "escobillas", lambda v, k: iv.escobilla(v, k % 6, 0.22 if v > 0.8 else 0.0), {
            "La noche": gol("0000 9000 0900 9090 9090 9a90 909a a9aa"), "Otra vez la sombra": gol("9a90 9000 9090 0900 9000 0090 9000 0900"), "De puntillas": gol("9a9a 9a99 a99a 9a00 9a9a 99a9 a9a9 9000"), "El corredor": gol("bb9a b9ab ab9b b000 b9bb abab bbbb b000"), "Detrás de la cortina": gol("1000 0000 1000 0000 1000 0000 1000 0000"), "Los guardias": gol("a9a9 a9aa 9a9a a900 a9a9 aa9a aaaa 9000"), "Los espejos": gol("9090 9099 9090 9099 a9a9 a9aa aaaa 7000"), "La mirada": gol("1000 0000 0000 0000 1000 0000 0000 0000"), "Sin aliento": gol("9a90 9000 9090 0000 9900 0090 0000 0000")}, pan=-0.2),
        Golpes("chasquidos", "chasquidos", lambda v, k: iv.chasquido(v, k % 4), {      # dos y cuatro, como en una película de espías
            "La noche": gol("0001 0001 0000 0101 0001 0101 0101 0105"), "Otra vez la sombra": gol("0101 0100 0001 0101 0000 0001 0100 0001"), "De puntillas": gol("0101 0101 0101 0100 0101 0101 0101 0015"), "El corredor": gol("0101 0101 0101 0000 0101 0101 0101 0000"), "Los guardias": gol("0101 0100 0101 0000 0101 0100 0101 0000"), "Sin aliento": gol("0101 0001 0100 0000 0001 0000 0000 0000"), "Los espejos": gol("0010 0010 0010 0010 0101 0101 0000 0000")}, pan=0.25),
        Golpes("charles", "platillo", lambda v, k: im.plato_banda("abierto" if k % 9 == 8 else "cerrado", v, k % 4), {
            "El corredor": gol("0909 0909 0909 0000 0a0a 0a0a aaaa 0000"), "Los guardias": gol("aaaa aa9a aaaa a000 aaaa a9aa lama 0000"), "¡Visto!": gol("aala lama aaal lmaa lala aama 7777 aa00"), "La huida": gol("lama aala lmla aaal lala lama aaaa aa00"), "Los espejos": gol("0000 0000 0000 0000 9999 aaaa 7777 9000"), "La mirada": gol("9000 0090 9000 0090 9090 0909 9999 0000")}, pan=0.32),
        Golpes("ride", "platillo", lambda v, k: im.plato_banda("ride", v, k % 4), {"¡Visto!": gol("9999 9999 9990 9999 9999 9999 9999 0000"), "La huida": gol("9a99 999a 99a9 9999 a999 9a99 9999 0000")}, pan=-0.35),
        Golpes("platos", "platillo", lambda v, k: im.plato_banda("golpe", v, k % 4), {(s, 0): "X..............." for s in ("Los guardias", "¡Visto!", "La huida")} | {("¡Visto!", 4): "X...............", ("La huida", 4): "X..............."}, pan=-0.1),
        Golpes("cerrojos", "glitch", lambda v, k: im.glitch(v, k % 6, 0.08), {"El corredor": gol("0000 000a 0000 0b00 0000 00a0 0000 000b"), "Los espejos": gol("00a0 000a 00a0 000a 0a0a a0a0 aaaa 0000"), "¡Visto!": gol("000a 0a00 00a0 b0b0 0a00 000a aaaa 0000"), "La huida": gol("00a0 0a00 000a a0a0 00a0 0a0a b0b0 0000"), "La mirada": gol("0000 000b 0000 0b00 0000 000b 00b0 0000")}, zigzag=0.7),
    ), REPARTO),
    motivo=PUNTILLAS,
    registro={"guitarra con trémolo": (42, 74), "pupila": (49, 88), "theremin": (60, 95), "guitarra distorsionada": (42, 84), "sintetizador": (64, 94), "contrabajo": (28, 57), "sub": (28, 50), "neuro": (39, 66), "guitarra limpia": (45, 82), "voces digitales": (45, 80), "pulso digital": (62, 104), "supersierra": (45, 78), "guitarra apagada": (38, 66), "gruñido neuro": (46, 72)},
    ambiente=(
        fondo("noche", "noche", lambda c: iv.noche(c.p.n, 1, 4), 0.6),
        Golpes("reloj", "reloj", lambda v, k: iv.reloj(v, k % 2), {s: gol(t) for s, t in {      # tic, tac: el único que no tiene miedo
            "La noche": "9090 9090 9090 9090 9090 9090 9090 9099", "De puntillas": "9090 9090 9090 9000 9090 9090 9090 9900", "El corredor": "9999 9999 9999 9000 9999 9999 9999 9000", "La mirada": "9000 9000 9000 9000 9000 9000 9090 9090", "Detrás de la cortina": "9090 9090 9090 9090 9090 9090 9999 9900",
            "Los guardias": "9999 9999 9999 9000 9999 9999 aaaa 9000", "Los espejos": "9009 0090 9009 0090 9999 aaaa 7777 9000", "Sin aliento": "9999 9990 9090 9090 9090 9000 9000 9000", "Otra vez la sombra": "9090 9090 9090 9090 9090 9090 9090 9090"}.items()}, pan=0.45),
        sucesos("el haz", "haz", *((s, cc, p, (lambda d=d, a=a, z=z, m=m: iv.haz(d, 0.8, a, z, m)), g, 0.0) for s, cc, p, d, a, z, m, g in (      # cada vez más seguido
            ("La noche", 3, 0, 2.8, -0.9, 0.9, 42, 0.8), ("La noche", 7, 0, 2.8, 0.9, -0.9, 42, 0.8), ("De puntillas", 3, 8, 2.0, -0.9, 0.9, 49, 0.9), ("De puntillas", 7, 8, 2.0, 0.9, -0.9, 49, 0.9), ("El corredor", 3, 0, 1.6, -0.9, 0.9, 54, 0.9), ("El corredor", 7, 0, 1.6, 0.9, -0.9, 49, 0.9),
            ("La mirada", 0, 0, 2.9, -0.9, 0.9, 50, 0.9), ("La mirada", 2, 0, 2.9, 0.9, -0.9, 49, 0.9), ("La mirada", 4, 0, 2.9, -0.9, 0.9, 47, 0.9), ("La mirada", 6, 0, 1.5, 0.9, -0.9, 50, 0.9), ("La mirada", 7, 0, 1.5, -0.9, 0.9, 53, 0.9),
            ("Detrás de la cortina", 3, 8, 2.4, 0.9, -0.9, 41, 0.6), ("Detrás de la cortina", 7, 8, 2.4, -0.9, 0.9, 41, 0.6), ("Los guardias", 3, 8, 1.5, -0.9, 0.9, 53, 0.8), ("Los guardias", 7, 8, 1.5, 0.9, -0.9, 53, 0.8), ("Los espejos", 1, 8, 1.2, -0.9, 0.9, 57, 0.8), ("Los espejos", 3, 8, 1.2, 0.9, -0.9, 59, 0.8), ("Los espejos", 5, 0, 1.2, -0.9, 0.9, 61, 0.8), ("Los espejos", 6, 0, 1.2, 0.9, -0.9, 62, 0.8),
            ("Sin aliento", 1, 8, 2.4, 0.9, -0.9, 42, 0.6), ("Sin aliento", 5, 8, 2.4, -0.9, 0.9, 41, 0.6), ("Otra vez la sombra", 3, 0, 2.8, -0.9, 0.9, 42, 0.7), ("Otra vez la sombra", 7, 0, 2.6, 0.9, -0.9, 42, 0.7)))),
        sucesos("alarma", "alarma", ("¡Visto!", 0, 0, lambda: iv.alarma(2.8, 0.9, 73, 0), 0.8, 0.0), ("¡Visto!", 3, 8, lambda: iv.alarma(1.4, 0.9, 73, 1), 0.6, 0.4), ("¡Visto!", 4, 0, lambda: iv.alarma(2.8, 0.9, 73, 2), 0.7, -0.4), ("La huida", 0, 0, lambda: iv.alarma(2.8, 0.8, 73, 0), 0.4, 0.6), ("La huida", 4, 0, lambda: iv.alarma(2.8, 0.7, 73, 1), 0.28, -0.7), ("Sin aliento", 1, 0, lambda: iv.alarma(2.8, 0.6, 73, 2), 0.12, 0.8)),
        Golpes("corazón propio", "bombo", lambda v, k: bombo("dnb") * v * (0.7 if k % 2 else 1.0), {"Detrás de la cortina": gol("3000 3000 3000 3000 3030 3030 3030 3300"), "Sin aliento": gol("3030 3030 3000 3000 3000 3000 3000 0000"), "Otra vez la sombra": gol("0000 0000 3000 0000 0000 0000 3000 0000"), "La noche": gol("0000 0000 3000 0000 3000 0000 3000 3000")}),
    ),
    climax=(
        llega("De puntillas", None, golpe=lambda: [hondo(30, 1.0, 1, 0.26)]),
        llega("El corredor", lambda s: im.plato_banda("golpe", 0.7, 1)[:int(s * 44100)][::-1], 8.0, 0.25, golpe=lambda: [hondo(30, 0.9, 2, 0.28)]),
        llega("La mirada", None, golpe=lambda: [hondo(26, 2.4, 3, 0.46), (iv.pupila(74, 2.4, 0.9, 0, 1.0), 0.25)]),
        llega("Detrás de la cortina", None, golpe=lambda: [hondo(30, 1.8, 4, 0.36)]),
        llega("Los guardias", lambda s: im.plato_banda("golpe", 0.8, 2)[:int(s * 44100)][::-1], 8.0, 0.3, golpe=lambda: [hondo(30, 1.2, 5, 0.42)], redoble=lambda v, k: im.caja_banda(v, k % 5), patron=("........x.x.xxxx",), gr=0.3),
        llega("Los espejos", lambda s: iv.guitarra_al_reves(66, s, 0.9), 8.0, 0.35, golpe=lambda: [hondo(30, 1.2, 6, 0.36)]),
        llega("¡Visto!", None, golpe=lambda: [hondo(30, 1.8, 7, 0.5), (im.descarga(1.0, 1, 0.9), 0.35), (im.plato_banda("golpe", 1.0, 1), 0.35)]),
        llega("La huida", lambda s: iv.haz(s, 1.0, -0.6, 0.6, 66), 16.0, 0.4, golpe=lambda: [hondo(30, 1.4, 8, 0.46), (im.descarga(0.9, 2, 0.6), 0.25)], redoble=lambda v, k: im.caja_banda(v, k % 5), patron=("x...x...xxxxxxxx",), gr=0.35),
        llega("Sin aliento", None, golpe=lambda: [hondo(26, 2.2, 9, 0.42)]),
        llega("Otra vez la sombra", lambda s: iv.haz(s, 0.6, 0.9, -0.9, 42), 14.0, 0.25),
        llega("La noche", lambda s: iv.guitarra_al_reves(61, s, 0.7), 10.0, 0.22),
    ),
    mesa={
        "guitarra barítono": canal(M, 0.0, "limpia", hueco=(110, 9500), eq=((220, 1.5, 0.9), (560, -2.0, 0.9), (2600, 3.0, 0.8)), sala=-9, eco=-15, tema=True), "pupila": canal(M, 0.0, "lead", hueco=(180, 9500), eq=((900, -2.0, 0.9), (2900, 2.5, 0.8)), sala=-9, eco=-14, tema=True), "la mirada": canal(M, 0.0, "lead", hueco=(240, 8000), sala=-6, eco=-13, tema=True),
        "guardia": canal(M, 0.0, "guitarra", hueco=(130, 6500), eco=-22, tema=True), "guitarra": canal(M, 0.0, "guitarra", hueco=(200, 8000), eco=-20, tema=True), "doble eléctrico": canal(M, -5.0, "lead", hueco=(500, 9500), pan=0.2, eco=-20), "espejo": canal(M, -4.5, "lead", hueco=(170, 7000), pan=-0.4, sala=-8, eco=-13, cede=2), "ojo abierto": canal(M, -8.0, "lead", hueco=(400, 9000), pan=0.3, sala=-6, eco=-14, cede=3),
        "contrabajo": canal(B, 0.0, None, hueco=(48, 4200), eq=((95, 1.5, 0.9), (350, -1.5, 0.8), (1700, 2.0, 0.8)), ancho=0.0, sala=-20, bombeo=0.2, cede=3), "sub": canal(B, -4.5, "sub", hueco=(28, 95)), "acecho": canal(B, -2.0, "neuro", hueco=(110, 3000)),
        "cuerdas de seda": canal(R, -5.0, "limpia", hueco=(180, 8000), ancho=1.5, sala=-7, cede=4), "cortinajes": canal(R, -7.0, "coro", ancho=1.5), "lámparas": canal(R, -5.5, "arpegio", hueco=(700, 12000), sala=-9, eco=-10), "cuerdas graves": canal(R, -6.0, "arpegio", hueco=(170, 5500)),
        "bombo": canal(P, 1.0, "bombo", hueco=(34, 5500)), "caja": canal(P, 0.0, "caja", sala=-15), "caja electrónica": canal(P, -4.0, "caja"), "escobillas": canal(P, -4.0, "agudos", hueco=(900, 13000), sala=-15), "chasquidos": canal(P, -4.0, "madera", hueco=(600, 12000), sala=-9), "charles": canal(P, -7.5, "agudos", hueco=(3500, 14000)), "ride": canal(P, -7.5, "agudos", hueco=(2200, 13500)), "platos": canal(P, -4.5, "platos", hueco=(900, 14500)), "cerrojos": canal(P, -7.0, None, hueco=(600, 9000), sala=-14, eco=-16),
        "botas": canal(C, 0.0, None, hueco=(85, 5000), eq=((130, 1.5, 0.9), (500, -2.0, 0.8)), ancho=1.3, sala=-26, bombeo=0.25, cede=4), "alarma que muerde": canal(C, -2.5, None, hueco=(260, 4500), pan=-0.2, sala=-18, cede=4), "llegadas": canal(C, 0.0, "llegadas"),
        "noche": canal(A, -11.0, None, hueco=(110, 9000), ancho=1.4, sala=-16, cede=4), "reloj": canal(A, -7.0, "golpes lejanos", hueco=(500, 10000), sala=-10), "haz": canal(A, -4.0, None, hueco=(70, 7000), sala=-12, cruza=True, cede=3), "alarma": canal(A, -1.0, None, hueco=(400, 7000), sala=-6, eco=-14, cede=4), "corazón propio": canal(A, -7.0, None, hueco=(36, 900), ancho=0.0, sala=-20),
    },
    cortes={("De puntillas", 3): "########........", ("De puntillas", 7): "##########......", ("El corredor", 3): "############....", ("El corredor", 7): "##############..", ("Los guardias", 3): "############....", ("Los guardias", 7): "############....", ("Los espejos", 0): "########..######", ("Los espejos", 1): "######..########", ("Los espejos", 3): "############....", ("Los espejos", 4): "##.####.##.#####", ("El corredor", 1): "#####.########..", ("El corredor", 4): "#########.#.####", ("¡Visto!", 2): "######..#######.", ("¡Visto!", 7): "############....", ("Los guardias", 4): "##########.#####", ("La huida", 2): "##.########.####", ("La huida", 7): "############...."},
    espacio=Espacio(salas={A: (3.8, 5000), R: (2.6, 5500), M: (2.0, 7000), B: (0.5, 1800), P: (1.0, 8000), C: (1.0, 6500)}, resonancias=((185, 0.6, 2), (370, 0.5, 2)), eco=3, bombeo=0.08, antes=0.026),
)
