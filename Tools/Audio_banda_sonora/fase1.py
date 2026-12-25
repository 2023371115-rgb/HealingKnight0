"""
HOMÚNCULO, FASE 1: PROLIFERACIÓN (132 BPM, Re menor). 72 compases, 2 min 11 s.

Todavía es una cosita rosa que quiere jugar. La idea es el mismo suspiro del castillo (Re-Do sostenido) tocado como un juego en un piano de
juguete, y que se divide de verdad: una nota por compás, dos, cuatro, ocho; un piano, dos en canon, cuatro. Lo que da miedo no es que sea malo:
es que no sabe parar. En «Se queda solo» se calla todo y lo toca el violonchelo del rey.
"""
import compositor_v7 as cv
import instrumentos_circulatorio as ic
import instrumentos_final as fi
import instrumentos_mundos as im
import instrumentos_nervioso as iv
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Voz, escrito, fijo, relativa, tema
from generar_musica_adaptativa import bombo, caja, palmada, platos, sint_sub
from mesa_mundos import Espacio
from taller import al_reves, arregla, callan, canal, en, figura, fondo, gol, hondo, llega, octavas, sucesos

ESCALA = {2, 4, 5, 7, 9, 10, 1}
MITOSIS = Motivo((0, 4, 5, 8, 12, 13), (2, 1, 1, 2, 1, 1), "R! b2-1 R 3! 2 3")

FORMA = (
    Seccion("Una célula", "Intro", 8, "Dm Dm Dm Dm Gm Gm A A", fuerza=(0.92, 1.0)),
    Seccion("Quiere jugar", "A", 8, "Dm A Dm A Gm Dm A Dm", fuerza=(1.0, 1.0)),
    Seccion("Dos", "A", 8, "Dm Gm A Dm Bb F Gm A", fuerza=(0.96, 1.0)),
    Seccion("Cuatro", "B", 8, "Eb Eb Dm Dm Eb Eb A A", fuerza=(0.86, 1.0)),
    Seccion("Cosquillas", "B", 8, "Gm C F Bb Gm Eb A A", fuerza=(0.90, 0.97)),
    Seccion("Se queda solo", "B", 8, "Dm Bb F C Gm Dm A A", fuerza=(0.70, 0.88), pausa=(7, 12, 16)),
    Seccion("Ocho", "Clímax", 8, "Dm A Dm Gm Bb F Gm A", fuerza=(0.90,)),
    Seccion("Demasiadas", "Clímax", 8, "Dm Eb Dm Eb Gm Bb A A", fuerza=(0.90,)),
    Seccion("Otra vez una", "Resolución", 8, "Dm A Dm A Gm Dm A A", fuerza=(1.0, 0.94)),
)

TEMA = {
    "Una célula": ("D5/2! r/14", "r/8 D5/2! r/6", "D5/2! r/6 D5/2! r/6", "D5/2! r/2 D5/2 r/2 D5/2! r/2 C#5/2 r/2", "G5/2! r/2 F#5/1 G5/1 r/10", "r/8 Bb5/2! r/2 A5/1 Bb5/1 r/2", "A5/2! r/2 G5/2 r/2 E5/2! r/2 C#5/2 r/2", "A4/1! C#5/1 E5/1 G5/1 A5/2! r/2 E5/4! r/4"),
    "Quiere jugar": (
        "D5/2! r/2 C#5/1 D5/1 r/2 F5/2! r/2 E5/1 F5/1 r/2", "E5/2! C#5/2 A4/2 r/2 C#5/2! E5/2 G5/2 r/2", "F5/2! r/2 E5/1 F5/1 r/2 A5/2! r/2 G5/1 A5/1 r/2", "G5/2! E5/2 C#5/2 r/2 A4/4! r/4",
        "Bb5/2! r/2 A5/1 Bb5/1 r/2 D6/2! r/2 Bb5/1 G5/1 r/2", "A5/2! F5/2 D5/2 r/2 F5/2! A5/2 D6/2 r/2", "C#6/2! A5/2 G5/2 E5/2 C#5/2! E5/2 G5/2 Bb5/2", "A5/2! F5/1 E5/1 D5/4! r/8"),
    "Dos": (
        "D5/1! F5/1 A5/2 D5/1! F5/1 A5/2 r/4 F5/1! A5/1 D6/2", "G5/1! Bb5/1 D6/2 G5/1! Bb5/1 D6/2 r/4 Bb5/1! D6/1 G6/2", "E5/1! A5/1 C#6/2 E5/1! A5/1 C#6/2 r/4 C#6/1! E6/1 G6/2", "F6/2! D6/2 A5/2 F5/2 D5/4! r/4",
        "D6/2! C6/1 Bb5/1 F5/4 D6/2! C6/1 Bb5/1 F5/4", "C6/2! Bb5/1 A5/1 F5/4 C6/2! Bb5/1 A5/1 C6/4", "Bb5/2! A5/1 G5/1 D5/4 G5/2! A5/1 Bb5/1 D6/4", "C#6/2! E6/2 C#6/2 A5/2 E5/4! r/4"),
    "Cuatro": (      # una, dos, cuatro, ocho
        "Eb5/8! G5/8", "Bb5/4! G5/4 Eb5/4! G5/4", "F5/2! D5/2 A5/2 F5/2 D6/2! A5/2 F5/2 A5/2", "D6/1! A5/1 F5/1 A5/1 D6/1! F6/1 D6/1 A5/1 F5/1! A5/1 D6/1 F6/1 A6/1! F6/1 D6/1 A5/1",
        "G5/8! Bb5/8", "Eb6/4! Bb5/4 G5/4! Bb5/4", "E6/2! C#6/2 A5/2 C#6/2 G5/2! A5/2 C#6/2 E6/2", "G6/1! E6/1 C#6/1 A5/1 G5/1! E5/1 C#5/1 E5/1 A4/4! r/4"),
    "Cosquillas": (
        "r/2 D6/1! r/1 Bb5/1 r/1 G5/1! r/1 r/2 D6/1! r/1 Bb5/1 r/1 D6/2", "r/2 E6/1! r/1 C6/1 r/1 G5/1! r/1 r/2 E5/1! r/1 G5/1 r/1 C6/2", "r/2 C6/1! r/1 A5/1 r/1 F5/1! r/1 r/2 A5/1! r/1 C6/1 r/1 F6/2", "D6/2! r/2 Bb5/2! r/2 F5/4! r/4",
        "r/2 G5/1! r/1 Bb5/1 r/1 D6/1! r/1 r/2 G6/1! r/1 D6/1 r/1 Bb5/2", "r/2 G5/1! r/1 Bb5/1 r/1 Eb6/1! r/1 r/2 Bb5/1! r/1 G5/1 r/1 Eb5/2", "C#5/2! E5/2 G5/2 A5/2 C#6/2! E6/2 G6/2 E6/2", "C#6/2! r/2 A5/2! r/2 E5/4! r/4"),
    "Se queda solo": ("A4/8! D5/8", "F5/6! E5/2 D5/8", "C5/8! A4/4 C5/4", "E5/6! D5/2 C5/8", "D5/8! G5/8", "F5/6! E5/2 D5/4 A4/4", "C#5/8! E5/8", "G5/6! F5/2 E5/4! r/4"),
    "Ocho": (
        "D6/2! C#6/1 D6/1 F6/2 D6/2 A5/2! D6/1 F6/1 A6/4", "E6/2! C#6/1 E6/1 A6/2 E6/2 C#6/2! E6/1 C#6/1 A5/4", "F6/2! E6/1 F6/1 A6/2 F6/2 D6/2! F6/1 D6/1 A5/4", "G6/2! D6/1 G6/1 Bb5/2 D6/2 G5/2! Bb5/1 D6/1 G6/4",
        "F6/2! D6/1 F6/1 Bb5/2 D6/2 F5/2! Bb5/1 D6/1 F6/4", "C6/2! F6/1 A6/1 F6/2 C6/2 A5/2! C6/1 F6/1 A6/4", "D6/1! Bb5/1 G5/1 Bb5/1 D6/1! G6/1 D6/1 Bb5/1 G5/1! Bb5/1 D6/1 G6/1 Bb5/1! D6/1 G6/2", "E6/2! C#6/2 A5/2! C#6/2 E6/4! r/4"),
    "Demasiadas": (
        "D6/1! A5/1 D6/1 F6/1 D6/1! A5/1 D6/1 F6/1 A6/2! F6/2 D6/4", "Eb6/1! Bb5/1 Eb6/1 G6/1 Eb6/1! Bb5/1 Eb6/1 G6/1 Bb5/2! Eb6/2 G6/4", "F6/1! D6/1 A5/1 D6/1 F6/1! D6/1 A5/1 D6/1 F6/2! A6/2 D6/4", "G6/1! Eb6/1 Bb5/1 Eb6/1 G6/1! Eb6/1 Bb5/1 Eb6/1 G6/2! Eb6/2 Bb5/4",
        "Bb5/2! D6/1 G6/1 D6/2 Bb5/2 G5/2! Bb5/1 D6/1 G6/4", "D6/2! F6/1 D6/1 Bb5/2 F5/2 Bb5/2! D6/1 F6/1 D6/4", "C#6/1! E6/1 C#6/1 A5/1 C#6/1! E6/1 C#6/1 A5/1 E6/1! G6/1 E6/1 C#6/1 E6/1! G6/1 A6/2", "A6/2! E6/2 C#6/2! A5/2 E5/4! r/4"),
    "Otra vez una": ("D5/2! r/2 C#5/1 D5/1 r/10", "r/8 C#5/2! E5/2 r/4", "F5/2! r/2 E5/1 F5/1 r/10", "r/8 A4/2! r/6", "Bb5/2! r/6 G5/2 r/6", "r/4 A5/2! F5/2 D5/2 r/6", "C#5/4! r/12", "r/12 A4/2 C#5/2"),
}
HERMANA = {      # la segunda, que copia a la primera un poco tarde
    "Dos": ("r/2 D4/1 F4/1 A4/2 D4/1 F4/1 A4/2 r/6", "r/2 G4/1 Bb4/1 D5/2 G4/1 Bb4/1 D5/2 r/6", "r/2 E4/1 A4/1 C#5/2 E4/1 A4/1 C#5/2 r/6", "r/2 F5/2! D5/2 A4/2 F4/2 D4/4 r/2", "r/2 D5/2! C5/1 Bb4/1 F4/4 D5/2! C5/1 Bb4/1 F4/2", "r/2 C5/2! Bb4/1 A4/1 F4/4 C5/2! Bb4/1 A4/1 C5/2", "r/2 Bb4/2! A4/1 G4/1 D4/4 G4/2! A4/1 Bb4/1 D5/2", "r/2 C#5/2! E5/2 C#5/2 A4/2 E4/4 r/2"),
    "Ocho": ("F5/4! D5/4 F5/4! A5/4", "C#5/4! E5/4 A5/4! E5/4", "D5/4! F5/4 A5/4! F5/4", "Bb4/4! D5/4 G5/4! D5/4", "D5/4! F5/4 Bb5/4! F5/4", "A4/4! C5/4 F5/4! C5/4", "D5/4! G5/4 Bb5/4! G5/4", "A5/4! E5/4 C#5/4! r/4"),
    "Demasiadas": ("A5/4! F5/4 D5/4! F5/4", "G5/4! Eb5/4 G5/4! Bb5/4", "A5/4! D5/4 F5/4! A5/4", "Bb5/4! G5/4 Eb5/4! G5/4", "D5/4! G5/4 D5/4! Bb4/4", "F5/4! D5/4 F5/4! Bb5/4", "E5/4! C#5/4 A5/4! E5/4", "C#5/4! E5/4 A4/4! r/4"),
    "Se queda solo": ("r/12 F4/4", "D4/8 F4/8", "r/8 F4/8", "G4/8 E4/8", "r/8 Bb4/8", "A4/8 F4/8", "r/8 A4/8", "C#5/8 A4/4 r/4"), "Quiere jugar": ("", "", "", "r/8 C#4/1! E4/1 G4/1 A4/1 C#5/4", "", "", "", "r/8 A4/1! F4/1 E4/1 C#4/1 D4/4")}

GOMA = {      # el bajo de goma: rebota
    "Una célula": ("", "", "R! r r r r r r r R! r r r r r r r", "R! r r r R r r r R! r r r R r r r", "R! r r R r r R r R! r r r r r r r", "R! r r R r r R r R! r r R r r R r", "R! r r R r r R r 5! r r 5 r r 3 r", "R! r R r 3 r 5 r R+12! r r r r r r r"),
    "Quiere jugar": ("R! r r r 5 r r r R! r r r 5 r R r", "R! r r r 5 r r r R! r 5 r 3 r R r", "R! r r r 5 r r r R! r r r 5 r 3 r", "R! r r r 5 r r r R! r 3 r 5 r 7 r", "R! r r r 5 r r r R! r r r 5 r R r", "R! r r r 5 r r r R! r 5 r R+12 r 5 r", "R! r r r 5 r r r 7! r 5 r 3 r R r", "R! r 3 r 5 r r r R! r r r r r r r"),
    "Dos": ("R! r R+12 r r R r r R! r R+12 r r R r 5", "R! r R+12 r r R r r R! r R+12 r r 5 r 3", "R! r R+12 r r R r r R! r R+12 r r 5 r 7", "R! r R+12 r 5 r 3 r R! r r r 5 r R r", "R! r R+12 r r R r r 5! r R+12 r r 5 r 3", "R! r R+12 r r R r r 5! r R+12 r r 5 r R", "R! r R+12 r r R r r 3! r R+12 r r 3 r 5", "R! r 3 r 5 r 7 r R+12! r r r r r r r"),
    "Cuatro": ("R! - - - - - - - R - - - - - r r", "R! - - - r r r r R! - - - r r r r", "R! r R r 5 r R r R! r R r 5 r 3 r", "R! R R+12 R 5 R R+12 R R! R R+12 R 5 3 R r", "R! - - - - - - - R - - - - - r r", "R! - - - r r r r 5! - - - r r r r", "R! r R r 5 r R r 7! r 5 r 3 r R r", "R! R R+12 R 5 5 3 3 R! r r r r r r r"),
    "Cosquillas": ("R! r r r r r 5 r R r r r r 5 r 3", "R! r r r r r 5 r R r r r r 5 r 3", "R! r r r r r 5 r R r r r r 5 r R", "R! r r r 5! r r r R! r r r r r r r", "R! r r r r r 5 r R r r r r 3 r 5", "R! r r r r r 5 r R r r r r 5 r 3", "R! r R r 3 r 3 r 5! r 5 r 7 r 7 r", "R! r r r 5! r r r R! r r r r r r r"),
    "Ocho": ("R! R R+12 R 5 R R+12 R R! R R+12 R 5 R 3 R", "R! R R+12 R 5 R R+12 R R! R R+12 5 3 R 5 3", "R! R R+12 R 5 R R+12 R 3! 3 R+12 3 5 3 R R", "R! R R+12 R 5 R R+12 R R! R R+12 R 3 R 5 R", "R! R R+12 R 5 R R+12 R 5! 5 R+12 5 3 5 R 5", "R! R R+12 R 5 R R+12 R 3! 3 R+12 3 5 3 R 3", "R! R R+12 R 3 3 R+12 3 5! 5 R+12 5 3 3 R R", "R! R 3 3 5! 5 7 7 R+12! r r r r r r r"),
    "Demasiadas": ("R! r R R r R R r R! r R R r 5 5 r", "R! r R R r R R r R! r R R r 3 3 r", "R! r R R r R R r 5! r 5 5 r 3 3 r", "R! r R R r R R r 5! r 5 5 r R+12 R+12 r", "R! R r R R r R r 3! 3 r 3 5 r 5 r", "R! R r R R r R r 5! 5 r 5 3 r R r", "R! R R R 3! 3 3 3 5! 5 5 5 7! 7 7 7", "R! r 3 r 5! r 7 r R+12! r r r r r r r"),
    "Se queda solo": ("R! - - - - - - - r r r r r r r r", "R! - - - - - - - r r r r r r r r", "R! - - - - - - - r r r r r r r r", "R! - - - - - - - 5 - - - r r r r", "R! - - - - - - - r r r r r r r r", "R! - - - - - - - 3 - - - r r r r", "R! - r r R r r r R! - r r R r r r", "R! r R r 3 r 5 r 7! r R+12 r r r r r"),
    "Otra vez una": ("R! r r r 5 r r r R! r r r r r r r", "R! r r r r r r r 5 r r r 3 r r r", "R! r r r 5 r r r R! r r r r r r r", "R! r r r 5 r r r r r r r r r r r", "R! r r r 3 r r r R! r r r r r r r", "R! r r r r r r r 5 r r r R r r r", "R! r r r 5 r r r R! r r r r r r r", "R! r r r 3 r r r 5! r r r 7 r r r")}
SUB = {"Quiere jugar": ("R! - - - r r r r R - - - r r r r",), "Dos": ("R! - - - - - r r R - - - - - r r",), "Cuatro": ("R! - - - - - - - - - - - - - r r",), "Cosquillas": ("R! - - - r r r r r r R - - - r r",), "Se queda solo": ("R! - - - - - - - - - - - - - - -",), "Ocho": ("R! - - - R - - - R - - - R - - -",), "Demasiadas": ("R! - - - r r R - - - r r R - - -",), "Otra vez una": ("R! - - - - - - - r r r r r r r r",)}
FIEBRE = {      # el ácido: lo primero que aprende de ti
    "Dos": en("2468", ("r r r r r r r r R! R r R+12^ R r 5 3",)), "Quiere jugar": en("3478", ("r r r r r r r r R! r r R+12^ R r 5 r", "R! r r R+12^ R r 5 r R! r r r r r r r")), "Otra vez una": en("2468", ("r r r r r r r r R! r r R+12^ R r r r",)), "Cuatro": en("3478", ("R! r R r 5 r R+12^ r R! r R r 3 r 5 r", "R! R R+12^ R 5 R R+12^ R R! R 3 5 R+12^ 5 3 R")), "Cosquillas": en("1256", ("R! r r R+12^ R r 5 r R! r r R+12^ R r 3 r", "R! r r R+12^ R r 5 r 3! r r 3 5 r 5 r")),
    "Ocho": ("R! R r R+12^ R r 5 R R! r R 3^ 5 r R+12 R", "R! R r R+12^ R r 5 R 3! r 3 5^ 3 r R R", "R! R r R+12^ R r 5 R R! r R b2^ R r 5 3", "R! R r R+12^ R r 3 R 5! r 5 R+12^ 5 r 3 R", "R! R r R+12^ R r 5 R 3! r 3 5^ 3 r R 5", "R! R r R+12^ R r 5 R R! r R 3^ 5 r 3 R", "R! r 3 r R+12^ r 5 r 3! r 5 r R+12^ r 5 r", "R! R 3 3 5! 5 7 7 R+12! r r r r r r r"),
    "Demasiadas": ("R! R+12^ R R+12^ R R+12^ R 5 R! R+12^ R 5 3 R 5 3", "R! R+12^ R R+12^ R R+12^ R 5 3! 3+12^ 3 5 3 R 5 3", "R! R+12^ R R+12^ R R+12^ R 5 5! 5+12^ 5 3 5 3 R 5", "R! R+12^ R R+12^ R R+12^ R 3 5! 5+12^ 5 3 R 3 5 3", "R! r R+12^ R r R+12^ R r 3! r 3 5 r 5 3 r", "R! r R+12^ R r R+12^ R r 5! r 5 3 r 3 R r", "R! R 3 3 5! 5 3 3 5! 5 7 7 R+12! 7 5 3", "R! r 3 r 5! r 7 r R+12! r r r r r r r")}

REPARTO = {      # las que nacen en cada compás
    "Quiere jugar": {"palmas": "245678", "charles": "35678"}, "Dos": {"bombo": "1235678", "charles": "1256", "caja de juguete": "3478"}, "Cosquillas": {"palmas": "1235678", "charles": "2367"}, "Ocho": {"caja de juguete": "245678", "charles": "12567", "palmas": "134678"}, "Demasiadas": {"bombo": "1234678", "palmas": "1235678", "charles": "3478"},
}

FASE1 = Mundo(
    nombre="Final_Fase1", base="", bpm=132, tonica=2, escala=frozenset(ESCALA), titulo="Proliferación",
    idea="quiere jugar y no sabe parar: una, dos, cuatro, ocho", forma=FORMA, tema=TEMA,
    protagonistas=(
        Voz("piano de juguete", "piano de juguete", lambda nt, d, v: fi.piano_juguete(nt.midi, v, nt.i % 5, {"Demasiadas": 0.45, "Cuatro": 0.2, "Otra vez una": 0.3}.get(nt.seccion, 0.05)), tema("Una célula", "Quiere jugar", "Dos", "Cuatro", "Cosquillas", "Ocho", "Demasiadas", "Otra vez una"), vel=0.86, humano=4.0, tema=True),
        Frase("violonchelo", "violonchelo", vm.viento("chelo", 0.90, 1), octavas(tema("Se queda solo"), -12), tema=True),
        Voz("segunda", "piano de juguete", lambda nt, d, v: fi.piano_juguete(nt.midi, v, nt.i % 5, 0.3), escrito({k: v for k, v in HERMANA.items() if k in ("Dos", "Quiere jugar")}), vel=0.78, humano=7.0),
        Linea("la que creció", "sintetizador", lambda c: cv.sint_lead("cuadrada", 1000.0, 3.2, ataque=0.004, caida=0.12, sosten=0.35, vib_cents=12.0, dist=1.6), octavas(tema("Ocho", "Demasiadas", "Cuatro"), -12), puerta=0.74),
        Voz("células que cantan", "coro roto", lambda nt, d, v: fi.coro_roto(nt.midi, d, v, "u", nt.i % 4, 0.05, 0.3), escrito({k: v for k, v in HERMANA.items() if k in ("Ocho", "Demasiadas")}), vel=0.80, puerta=0.94),
        Frase("segundo violonchelo", "violonchelo", vm.viento("chelo", 0.80, 1), escrito({"Se queda solo": HERMANA["Se queda solo"]}, -1)),
        Voz("bajo de goma", "bajo de goma", lambda nt, d, v: iv.contrabajo(nt.midi, max(d, 0.16), v, nt.i % 4), relativa(GOMA, 28, ESCALA), vel=0.88, humano=3.0),
        Linea("sub", "sub", lambda c: sint_sub, relativa(SUB, 26, ESCALA), puerta=0.9),
    ),
    secundarios=(
        Acordes("cajita", "caja de música", lambda nt, d, v: iv.caja_musica(nt.midi, v, nt.i % 5, 0.5), {"Quiere jugar": figura("....0...1...2...", "..0...1...2...1.", v=0.46), "Dos": figura("..0.1.2...1.2.3.", "0.1.2.1.0.1.2.3.", v=0.48), "Cuatro": figura("0...............", "0.......1.......", "0...1...2...1...", "0.1.2.1.0.1.2.3.", v=0.5), "Cosquillas": figura("0...1...2...3...", "3...2...1...0...", v=0.46), "Ocho": figura("0123210312301203", "3210123021032130", v=0.48), "Demasiadas": figura("0123012301230123", "0321032103210321", v=0.48), "Una célula": en("5678", figura("0.......1.......", "0...1...2...1...", v=0.42)), "Otra vez una": figura("....0...........", "", "........1.......", "", v=0.42)}, entre=(67, 86), n=4, abre=0.65, humano=3.0),
        Acordes("organito", "órgano del castillo", lambda nt, d, v: fi.organo_castillo(nt.midi, d, v, nt.voz, 0.5), {"Quiere jugar": figura("*...*...*...*...", "*...*...*.*.*...", v=0.5), "Dos": figura("*..*..*...*..*..", "*..*..*...*...*.", v=0.5), "Cuatro": figura("*---------------", "*-------*-------", "*---*---*---*---", "*.*.*.*.*.*.*.*.", v=0.52), "Cosquillas": figura("..*...*...*...*.", v=0.5), "Ocho": figura("*.**.*.**.*.*.*.", "*.**.*.**.**.**.", v=0.56), "Demasiadas": figura("*-*-*-*-*---*---", "*-*-*-*-*-*-*-*-", v=0.56)}, entre=(52, 69), n=3, vel=0.54, abre=0.3),
        Acordes("coro que mira", "coro roto", lambda nt, d, v: fi.coro_roto(nt.midi, d, v, "u", nt.voz, 0.25, 0.15), {"Se queda solo": None, "Cuatro": figura("*---------------", v=0.48), "Demasiadas": figura("*---------------", v=0.54), "Una célula": en("5678", figura("*---------------", v=0.42)), "Otra vez una": en("2468", figura("*---------------", v=0.42)), "Ocho": en("5678", figura("*---------------", v=0.52))}, entre=(53, 71), n=4, vel=0.52, abre=0.4, cola=0.1),
        Voz("divisiones", "célula", lambda nt, d, v: fi.celula(v, nt.i % 10, nt.midi), MITOSIS.en({"Quiere jugar": (3, 7), "Dos": (1, 3, 5, 7), "Cuatro": tuple(range(8)), "Cosquillas": (0, 1, 2, 4, 5), "Ocho": tuple(range(7)), "Demasiadas": tuple(range(7)), "Una célula": (2, 3, 6), "Otra vez una": (1, 3, 5)}, 62), vel=0.82, puerta=1.0),
        Linea("ácido que aprende", "ácido", lambda c: fi.sint_acido_enfermo(c.p, c.curva({"Dos": 0.35, "Quiere jugar": 0.3, "Otra vez una": 0.25, "Cuatro": (0.3, 0.8), "Cosquillas": (0.35, 0.5), "Ocho": (0.5, 0.7), "Demasiadas": (0.6, 0.95)}, 0.2), 110.0, 2000.0), relativa(FIEBRE, 38, ESCALA), puerta=0.6),
        Voz("guiño podrido", "guitarra podrida", lambda nt, d, v: fi.guitarra_podrida(nt.midi, max(d, 0.12), v, nt.i % 3, (0, 7)), relativa({"Una célula": lambda i: {1: [(8, 1, "R!")], 2: [(8, 1, "R!")], 3: [(8, 1, "R!"), (12, 1, "R")], 4: [(4, 1, "R!")], 5: [(4, 1, "R!"), (12, 1, "R")], 6: [(4, 1, "R!"), (12, 1, "R!")], 7: [(8, 1, "R!"), (10, 1, "R"), (12, 1, "R!"), (13, 1, "R"), (14, 1, "5!")]}.get(i, []), "Ocho": lambda i: [(4, 2, "R!"), (12, 2, "R!")] if i % 2 else [(4, 2, "R!")], "Demasiadas": lambda i: [(0, 2, "R!"), (3, 2, "R!"), (6, 2, "5!"), (12, 3, "R!")], "Cuatro": lambda i: [(0, 8, "R!")] if i in (3, 7) else []}, 38, ESCALA), vel=0.9),
    ),
    percusion=arregla((
        Golpes("bombo", "bombo", fijo(bombo("house")), {"Una célula": gol("0000 0000 1000 1010 1000 1010 1111 1110"), "Quiere jugar": gol("1010 1010 1010 1011 1010 1010 1010 1100"), "Dos": gol("1111 1111 1111 1110 1111 1111 1111 1110"), "Cuatro": gol("1000 1010 1111 2222 1000 1010 1111 hhh0"), "Cosquillas": gol("1000 1000 1000 1110 1000 1000 1111 1110"), "Ocho": gol("1111 1111 1111 1112 1111 1111 1111 1110"), "Demasiadas": gol("1111 1111 1111 1112 1212 1212 hhhh 1110"), "Se queda solo": gol("0000 0000 0000 0000 0000 0000 1010 1110"), "Otra vez una": gol("1010 1000 1010 1000 1010 1000 1010 1110")}, bombo=True),
        Golpes("palmas", "palmas", lambda v, k: palmada(k % 4) * v, {"Quiere jugar": gol("0101 0101 0101 0107 0101 0101 0101 0110"), "Dos": gol("0101 0101 0101 0100 0101 0101 0101 0070"), "Cosquillas": gol("0A0A 0A0A 0A0A 0110 0A0A 0A0A 0101 1100"), "Ocho": gol("0101 0103 0101 0107 0101 0103 0101 1170"), "Demasiadas": gol("0101 0103 0101 0107 0A0A 0A0A 7777 1170"), "Cuatro": gol("0000 0000 0101 0101 0000 0000 0101 aaa0")}, pan=0.1, humano=6.0),
        Golpes("caja de juguete", "caja", lambda v, k: caja("house", k % 4) * v, {"Dos": gol("0a0b 0a0b 0a0b 7700 0a0b 0a0b 0a0b 7700"), "Ocho": gol("abab abab abab 7777 abab abab yyyy 7700"), "Demasiadas": gol("yxyx yxyx yxyx 7777 yxyx yxyx iiii 7700"), "Cuatro": gol("0000 0000 0000 yyyy 0000 0000 aaaa iii0")}, pan=-0.15, humano=5.0),
        Golpes("charles", "platillo", lambda v, k: platos("abierto" if v > 0.95 else "cerrado") * v, {"Quiere jugar": gol("5555 5555 5555 5500 5555 5555 5555 5000"), "Dos": gol("4444 4444 4444 4400 4444 4444 4444 4000"), "Cosquillas": gol("8888 8888 8888 8000 8888 8888 8888 0000"), "Ocho": gol("vvvv vvvv vvvv vv00 vvvv vvvv vvvv 0000"), "Demasiadas": gol("4444 vvvv 4444 vvvv vvvv vvvv 7777 0000")}, pan=0.3),
        Golpes("mitosis", "célula", lambda v, k: fi.celula(v, k % 10, (62, 69, 65, 74)[k % 4]), {      # una, dos, cuatro, ocho, dieciséis
            "Una célula": gol("1000 1010 1111 2222 1000 1010 aaaa 7700"), "Quiere jugar": gol("0000 0044 0000 5555 0000 0044 0000 7770"), "Cuatro": gol("1000 1010 1111 aaaa 1000 1010 aaaa 7770"), "Cosquillas": gol("5858 8585 5858 7700 5858 8585 7777 1110"), "Ocho": gol("5555 8888 5555 7777 5858 8585 7777 1110"), "Demasiadas": gol("8888 8888 8888 7777 7777 7777 7777 7770"), "Otra vez una": gol("0010 0000 0100 0000 0001 0000 0010 0000")}, zigzag=0.6),
        Golpes("huesecillos", "huesos", lambda v, k: ic.huesos(v, k % 8), {"Quiere jugar": gol("b0b0 b0b0 b0b0 ba00 b0b0 b0b0 b0b0 b000"), "Cosquillas": gol("5b5b 5b5b 5b5b 7000 5b5b 5b5b 7777 0000"), "Demasiadas": gol("bbbb bbbb bbbb 7777 bbbb bbbb 7777 0000")}, pan=-0.35, zigzag=0.25),
        Golpes("platos", "platillo", lambda v, k: im.plato_banda("golpe", v, k % 4), {**{(s, 0): "x..............." for s in ("Quiere jugar", "Dos", "Ocho", "Demasiadas")}, ("Demasiadas", 4): "X..............."}, pan=-0.1),
    ), REPARTO),
    motivo=MITOSIS,
    registro={"piano de juguete": (48, 94), "violonchelo": (45, 82), "sintetizador": (52, 86), "coro roto": (48, 84), "bajo de goma": (26, 62), "sub": (24, 48), "caja de música": (60, 100), "órgano del castillo": (45, 78), "célula": (54, 82), "ácido": (36, 72), "guitarra podrida": (36, 60)},
    ambiente=(
        fondo("castillo", "castillo", lambda c: fi.castillo(c.p.n, 2, 12, 1.0), 0.5),
        Golpes("latido", "latido", lambda v, k: ic.latido(v, k % 2), {"Una célula": ("X..x............",), "Se queda solo": ("X..x............", "", "X..x............", "", "X..x............", "X..x............", "X..x....X..x....", "X..x....X..x...."), "Otra vez una": ("X..x............", "")}),
        sucesos("risas de tejido", "lejos", *((s, cc, p, (lambda k=k: al_reves(fi.piano_juguete(74 + 3 * (k % 4), 0.9, k, 0.8), 0.9)), 0.7, pan) for k, (s, cc, p, pan) in enumerate((("Una célula", 0, 6, 0.7), ("Una célula", 1, 0, -0.7), ("Una célula", 5, 0, 0.6), ("Cosquillas", 3, 12, -0.6), ("Se queda solo", 1, 8, 0.7), ("Se queda solo", 3, 8, -0.7), ("Se queda solo", 5, 8, 0.6), ("Otra vez una", 1, 0, -0.6), ("Otra vez una", 3, 12, 0.7), ("Otra vez una", 6, 8, -0.7))))),
    ),
    climax=(
        llega("Quiere jugar", None, golpe=lambda: [hondo(26, 1.0, 1, 0.34), (fi.celula(1.0, 1, 50), 0.4)]),
        llega("Dos", None, golpe=lambda: [hondo(26, 1.0, 2, 0.36), (fi.celula(1.0, 2, 57), 0.4)]),
        llega("Cuatro", None, golpe=lambda: [hondo(27, 1.8, 3, 0.42), (fi.campana_rajada(51, 1.0, 1), 0.3)]),
        llega("Cosquillas", None, golpe=lambda: [hondo(31, 1.0, 4, 0.36)]),
        llega("Se queda solo", None, golpe=lambda: [hondo(26, 2.4, 5, 0.42)]),
        llega("Ocho", lambda s: fi.portal(s, 0.9, 6, 50), 14.0, 0.4, golpe=lambda: [hondo(26, 1.4, 6, 0.5), (im.lamina(0.9, 1, 1.4), 0.15)], redoble=lambda v, k: caja("house", k % 4) * v, patron=("x...x...x.x.xxxx",), gr=0.4),
        llega("Demasiadas", None, golpe=lambda: [hondo(26, 1.4, 7, 0.5), (im.descarga(1.0, 1, 0.6), 0.25), (fi.campana_rajada(50, 1.0, 2), 0.3)]),
        llega("Otra vez una", None, golpe=lambda: [hondo(26, 2.0, 8, 0.4)]),
        llega("Una célula", lambda s: fi.portal(s, 0.6, 7, 50), 10.0, 0.2),
    ),
    mesa={
        "piano de juguete": canal(M, 0.0, None, hueco=(260, 13500), eq=((900, -2.0, 0.8), (3300, 4.5, 0.7)), sala=-12, eco=-20, tema=True), "violonchelo": canal(M, 0.0, "chelo", sala=-7, tema=True), "segunda": canal(M, -4.5, None, hueco=(220, 9000), pan=-0.4, sala=-11, eco=-18, cede=2), "la que creció": canal(M, -3.5, "lead", hueco=(240, 7500), pan=0.15, cede=2), "células que cantan": canal(M, -5.0, "coro", hueco=(250, 7000), pan=0.3), "segundo violonchelo": canal(M, -4.0, "chelo", hueco=(90, 5000), pan=-0.35, cede=2),
        "bajo de goma": canal(B, 0.0, None, hueco=(46, 4000), eq=((95, 2.0, 0.9), (350, -1.5, 0.8), (1500, 1.5, 0.8)), ancho=0.0, sala=-24, bombeo=0.3, cede=4), "sub": canal(B, -4.0, "sub", hueco=(26, 85)),
        "cajita": canal(R, -4.0, None, hueco=(700, 12500), ancho=1.4, sala=-10, eco=-14, cede=4), "organito": canal(R, -6.0, "pad", hueco=(200, 5500), sala=-16), "coro que mira": canal(R, -6.5, "coro"), "divisiones": canal(R, -4.0, None, hueco=(200, 9000), sala=-12, eco=-14, pico=15),
        "bombo": canal(P, 1.0, "bombo"), "palmas": canal(P, -1.5, "madera", hueco=(500, 12000), sala=-14), "caja de juguete": canal(P, -2.0, "caja", hueco=(250, 12000)), "charles": canal(P, -5.0, "agudos", hueco=(3800, 15000)), "mitosis": canal(P, -2.5, None, hueco=(180, 9000), sala=-13, pico=15), "huesecillos": canal(P, -5.0, "madera"), "platos": canal(P, -5.0, "platos", hueco=(900, 14500)),
        "ácido que aprende": canal(C, 0.0, None, hueco=(75, 7500), eq=((130, 1.0, 0.9), (600, -2.5, 0.8), (2600, 3.5, 0.8)), sala=-22, bombeo=0.35, cede=4), "guiño podrido": canal(C, -2.5, None, hueco=(90, 5000), ancho=0.6, sala=-20, cede=4), "llegadas": canal(C, 0.0, "llegadas"),
        "castillo": canal(A, -8.0, None, hueco=(45, 7000), ancho=1.3, sala=-14, cede=4), "latido": canal(A, -7.0, None, hueco=(34, 1200), ancho=0.0, sala=-18, cede=0), "lejos": canal(A, -5.0, None, hueco=(250, 9000), sala=-4, eco=-12, cede=2),
    },
    cortes={("Quiere jugar", 7): "############....", ("Dos", 3): "############....", ("Dos", 7): "############....", ("Cosquillas", 3): "############....", ("Cosquillas", 7): "############....", ("Ocho", 3): "##############..", ("Ocho", 7): "############....", ("Demasiadas", 7): "############...."},
    espacio=Espacio(salas={A: (3.8, 5000), R: (2.4, 6500), M: (2.0, 7500), B: (0.4, 1500), P: (0.9, 8500), C: (1.0, 7000)}, resonancias=((146, 0.6, 2), (293, 0.5, 2)), eco=3, bombeo=0.09, antes=0.020),
)
