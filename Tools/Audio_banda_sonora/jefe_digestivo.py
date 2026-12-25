"""
JEFE DEL DIGESTIVO: EL HAMBRE (134 BPM, Re frigio dominante). 72 compases, 2 min 9 s.

Suena con el Sarro, el Bezoar, la Tenia y la Gran Lombriz. La idea es masticar y tragar: la melodía muerde dos veces el mismo salto torcido
(Fa sostenido, Mi bemol) y se lo traga una octava abajo. Aquí se juntan los cuatro mundos del sistema: el ácido y los tubos del Estómago,
las muelas de la Boca, la voz de la tenia y las rocas de la caverna. Sin la capa Melodía (minijefes), manda el riff de hierro y rugido.
"""
import instrumentos_digestivo as id_
import instrumentos_mundos as im
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Golpes, Linea, Motivo, Mundo, Seccion, Textura, Voz, corto, escrito, fijo, relativa, tema
from generar_musica_adaptativa import bombo, vapor
from mesa_mundos import Espacio
from taller import canal, en, figura, gol, hondo, llega, sucesos

ESCALA = {2, 3, 6, 7, 9, 10, 0}
MASTICA = Motivo((0, 2, 4, 6, 8, 11, 12), (2, 1, 2, 1, 3, 1, 4), "3! b2 3! b2 4! R R-12")
APRIETA = "X....X...X..X.X."      # la contracción del Estómago: 5, 4, 3, 2, 2

FORMA = (
    Seccion("Se abre la garganta", "Intro", 4, "D Eb D Eb", fuerza=(0.84, 0.94)),
    Seccion("Mastica", "A", 8, "D D Eb D Gm Cm Eb D", fuerza=(0.92, 0.96)),
    Seccion("La máquina del hambre", "A", 8, "D D Gm Gm Eb Eb D D", fuerza=(0.92, 0.97)),
    Seccion("Se retuerce", "B", 8, "Gm Eb Cm D Gm Eb F#dim D", fuerza=(0.88, 0.97)),
    Seccion("Lo traga", "B", 8, "Gm Gm Eb Eb Cm Cm D D", fuerza=(0.84, 1.0), pausa=(7, 8, 16)),
    Seccion("Las fauces", "Clímax", 8, "D Eb D Cm Gm Eb Cm D", fuerza=(1.0,)),
    Seccion("Te persigue", "A", 8, "Gm D Gm D Eb Cm D D", fuerza=(0.93, 0.98)),
    Seccion("Todo el estómago", "Clímax", 8, "D Gm Eb D Gm Cm Eb D", fuerza=(1.0,)),
    Seccion("Cruje", "B", 8, "D D Eb Eb D D Cm D", fuerza=(0.90, 0.95)),
    Seccion("Vuelve a tener hambre", "Resolución", 4, "D Eb Cm D", fuerza=(0.92, 0.82)),
)

TEMA = {
    "Se abre la garganta": ("F#4/2! Eb4/2 r/12", "r/8 G4/2! Eb4/2 r/4", "F#4/2! Eb4/2 F#4/2! Eb4/2 r/8", "G4/2! A4/2 Bb4/2! A4/2 C5/2! Bb4/2 A4/2 G4/2"),
    "Mastica": (
        "F#5/2! Eb5/1 r/1 F#5/2! Eb5/1 r/1 G5/3! D5/1 D4/4", "r/2 A4/1! Bb4/1 A4/2 F#4/2 D4/2! A4/2 Eb5/2 F#5/2", "Bb5/2! G5/1 r/1 Bb5/2! G5/1 r/1 Eb6/3! Bb5/1 G5/4", "F#5/3! G5/1 F#5/2 Eb5/2 D5/4! r/4",
        "Bb5/2! G5/1 r/1 Bb5/2! G5/1 r/1 D6/3! Bb5/1 G5/4", "r/2 C5/1! D5/1 Eb5/2 G5/2 C6/2! G5/2 Eb5/2 C5/2", "Bb4/2! Eb5/2 G5/2 Bb5/2 A5/3! G5/1 F#5/2 Eb5/2", "D5/2! A4/1 D5/1 F#5/2! D5/2 A5/2! F#5/2 D5/2 r/2"),
    "La máquina del hambre": (
        "D5/1! D5/1 r/1 D5/1 F#5/1!^ r/1 Eb5/1 D5/1 r/1 A4/1 C5/1!^ D5/1 r/1 Eb5/1 D5/2", "D5/1! D5/1 r/1 D5/1 A5/1!^ r/1 G5/1 F#5/1 r/1 Eb5/1 F#5/1!^ G5/1 A5/2! F#5/2",
        "G5/1! G5/1 r/1 G5/1 Bb5/1!^ r/1 A5/1 G5/1 r/1 D5/1 F#5/1!^ G5/1 r/1 A5/1 G5/2", "Bb5/1! A5/1 G5/1 D5/1 r/2 G5/1^ A5/1 Bb5/2! C6/1 Bb5/1 A5/1 G5/1 D5/2",
        "Eb5/1! Eb5/1 r/1 Eb5/1 G5/1!^ r/1 F#5/1 Eb5/1 r/1 Bb4/1 D5/1!^ Eb5/1 r/1 G5/1 Eb5/2", "Bb5/2! G5/1 Eb5/1 r/2 G5/1^ Bb5/1 C6/2! Bb5/1 G5/1 A5/1 G5/1 Eb5/2",
        "F#5/1! A5/1 D6/1^ A5/1 F#5/1! D5/1 F#5/1 A5/1 C6/2! A5/1 F#5/1 Eb5/1 F#5/1 A5/2", "D6/2! C6/1 Bb5/1 A5/2! G5/1 F#5/1 Eb5/2! F#5/1 G5/1 D5/4"),
    "Se retuerce": (
        "G4/3!^ Bb4/1^ A4/2^ G4/2 D4/6!^ F#4/2", "G4/6!^ Bb4/2^ Eb5/4 D5/2^ Bb4/2", "C5/3!^ D5/1^ C5/2^ Bb4/2 G4/6^ Eb4/2", "F#4/8!^ A4/2^ G4/2^ F#4/4",
        "D5/3!^ Eb5/1^ D5/2^ Bb4/2 G4/4!^ Bb4/4", "Eb5/6!^ D5/2^ Bb4/4^ G4/4", "C5/4!^ A4/4^ F#4/4^ Eb5/4", "D5/10! r/6"),
    "Lo traga": (
        "D4/4! G4/4 Bb4/8!", "A4/4 G4/4 D4/8", "Eb4/4! G4/4 C5/6! Bb4/2", "Bb4/12! r/4", "C4/4! Eb4/4 G4/4 C5/4!", "D5/2! C5/2 Bb4/4 G4/8", "F#4/4! A4/4 C5/4 Eb5/4!", "D5/8! r/8"),
    "Las fauces": (
        "F#5/1! A5/1 F#5/1 Eb5/1 F#5/1! A5/1 F#5/1 Eb5/1 G5/2! D6/2 A5/4", "G5/1! Bb5/1 G5/1 Eb5/1 G5/1! Bb5/1 G5/1 Eb5/1 Bb5/2! Eb6/2 C6/2 Bb5/2", "A5/3! C6/1 D6/4! C6/1 Bb5/1 A5/2 F#5/4", "G5/2! C6/2 Eb6/4! D6/2 C6/2 G5/4",
        "D6/3! C6/1 Bb5/2 G5/2 Bb5/3! D6/1 G5/4", "Eb6/3! D6/1 Bb5/2 G5/2 Eb6/3! C6/1 Bb5/4", "C6/1! D6/1 Eb6/2 C6/2! G5/2 Eb6/1! D6/1 C6/1 Bb5/1 A5/1 Bb5/1 C6/2", "D6/2! A5/2 F#5/2! A5/2 D6/1! C6/1 A5/1 F#5/1 Eb5/2 F#5/2"),
    "Te persigue": (
        "G4/1! Bb4/1 D5/1 G5/1 r/1 D5/1 Bb4/1! G4/1 A4/1 Bb4/1 D5/1! G5/1 r/1 Bb5/1 A5/2", "F#5/1! A5/1 D5/1 F#5/1 r/1 A4/1 D5/1! F#5/1 G5/1 F#5/1 Eb5/1! D5/1 r/1 C5/1 A4/2",
        "Bb4/1! D5/1 G5/1 Bb5/1 r/1 G5/1 D5/1! Bb4/1 C5/1 D5/1 G5/1! Bb5/1 r/1 D6/1 C6/2", "A5/1! C6/1 F#5/1 A5/1 r/1 D5/1 F#5/1! A5/1 Bb5/1 A5/1 G5/1! F#5/1 r/1 Eb5/1 D5/2",
        "Eb5/2! G5/1 Bb5/1 Eb6/2! Bb5/2 G5/1! A5/1 Bb5/1 G5/1 Eb5/2! G5/2", "C5/2! Eb5/1 G5/1 C6/2! G5/2 Eb5/1! F#5/1 G5/1 Eb5/1 C5/2! Eb5/2", "D5/1! F#5/1 A5/1 C6/1 D6/1! C6/1 A5/1 F#5/1 Eb5/1! F#5/1 A5/1 C6/1 Eb6/1! C6/1 A5/1 F#5/1", "D6/2! r/2 D6/2! r/2 A5/1! F#5/1 Eb5/1 D5/1 r/4"),
    "Todo el estómago": (
        "A5/4! F#5/2 D5/2 Eb5/2! F#5/2 A5/4", "Bb5/4! G5/2 D5/2 F#5/2! G5/2 D6/4", "Eb6/6! D6/2 C6/2! Bb5/2 G5/4", "A5/2! F#5/2 D6/6! C6/2 A5/4",
        "G5/2! Bb5/2 D6/4! Eb6/2 D6/2 Bb5/4", "C6/4! Eb6/4 D6/2! C6/2 G5/4", "Bb5/2! G5/2 Eb6/4! D6/2! Bb5/2 C6/4", "D6/2! D6/2 C6/2! A5/2 F#5/2! Eb5/2 D5/2! r/2"),
    "Cruje": (
        "D4/2! r/4 D4/2 F#4/2! r/2 Eb4/2 r/2", "r/2 A4/2! r/2 G4/2 F#4/2! r/6", "Eb4/2! r/4 G4/2 Bb4/2! r/2 A4/2 r/2", "r/2 C5/2! r/2 Bb4/2 G4/4! r/4",
        "D5/2! r/2 C5/2 A4/2 F#4/2! r/2 Eb4/2 F#4/2", "r/2 A4/2! C5/2 r/2 D5/4! r/4", "Eb5/2! C5/2 G4/2! C5/2 Eb5/2! G5/2 Eb5/2 C5/2", "D5/1! C5/1 A4/1 F#4/1 Eb4/2! F#4/2 A4/2! C5/2 D5/4!"),
    "Vuelve a tener hambre": ("F#5/2! Eb5/2 r/4 F#5/2! Eb5/2 r/4", "G5/2! Eb5/2 Bb4/4 r/8", "r/4 Eb5/2! C5/2 G4/4 C5/4", "D5/2! A4/2 F#4/2! Eb4/2 D4/6! r/2"),
}
ORGANO = {      # la mandíbula de abajo: el órgano de tubos repite la mordida mientras el ácido canta otra cosa
    "Todo el estómago": ("F#4/2! Eb4/2 F#4/2! Eb4/2 G4/3! D4/1 D4/4", "G4/2! F#4/2 G4/2! Bb4/2 D5/3! Bb4/1 G4/4", "G4/2! Eb4/2 G4/2! Eb4/2 Bb4/3! G4/1 Eb4/4", "F#4/3! A4/1 D4/4! F#4/4 A4/4", "D5/2! Bb4/2 D5/2! Bb4/2 G4/3! Bb4/1 D4/4", "Eb4/2! G4/2 C5/4! G4/4 Eb4/4", "G4/2! Bb4/2 G4/2! Eb4/2 Bb4/4! G4/4", "F#4/2! F#4/2 A4/2! F#4/2 D4/6! r/2"),
    "Las fauces": ("", "", "D4/4! F#4/4 A4/8!", "", "", "", "G4/4! Eb4/4 C5/8!", "A4/4! F#4/4 D4/8!")}
RIFF = {      # lo que manda cuando el minijefe se queda sin melodía: hierro que muerde
    "Se abre la garganta": ("D3/2! r/2 D3/1 Eb3/1 r/10", "Eb3/2! r/2 Eb3/1 F#3/1 r/2 G3/2! Eb3/2 r/4", "D3/2! r/2 D3/1 Eb3/1 r/2 A3/2! F#3/2 r/4", "Eb3/2! D3/2 F#3/2! Eb3/2 G3/2! F#3/2 Bb3/2! A3/2"),
    "Mastica": ("D3/2! r/4 D3/1 D3/1 r/8", "D3/2! r/2 F#3/2 r/2 Eb3/2! r/2 D3/4", "Eb3/2! r/4 Eb3/1 Eb3/1 r/8", "D3/2! r/2 A3/2 r/2 F#3/2! Eb3/2 D3/4!", "G3/2! r/4 G3/1 G3/1 r/8", "C3/2! r/2 Eb3/2 r/2 G3/2! r/2 C3/4", "Eb3/2! r/2 G3/2 r/2 Bb3/2! A3/2 G3/2 Eb3/2", "D3/2! D3/2 r/4 F#3/2! Eb3/2 D3/4!"),
    "La máquina del hambre": ("D3/3! D3/3! D3/2 r/8", "r/8 D3/3! F#3/3! Eb3/2", "G3/3! G3/3! G3/2 r/8", "r/8 G3/3! Bb3/3! A3/2", "Eb3/3! Eb3/3! Eb3/2 r/8", "r/8 Eb3/3! G3/3! F#3/2", "D3/3! D3/3! A3/2 D3/3! D3/3! F#3/2", "D3/2! F#3/2 A3/2! C4/2 Bb3/2! A3/2 F#3/2! Eb3/2"),
    "Lo traga": ("G2/8! r/8", "", "Eb3/8! r/8", "", "C3/8! r/4 G2/4", "C3/8! r/8", "D3/4! F#3/4 A3/4! C4/4", "D3/8! r/8"),
    "Las fauces": ("D3/2! r/2 D3/2! Eb3/2 r/2 F#3/2! D3/2 r/2", "Eb3/2! r/2 Eb3/2! F#3/2 r/2 G3/2! Eb3/2 r/2", "D3/2! D3/1 D3/1 F#3/2! D3/2 A3/2! F#3/2 D3/4", "C3/2! C3/1 C3/1 Eb3/2! C3/2 G3/2! Eb3/2 C3/4", "G3/2! r/2 G3/2! A3/2 r/2 Bb3/2! G3/2 r/2", "Eb3/2! r/2 G3/2! Bb3/2 r/2 Eb4/2! Bb3/2 G3/2", "C3/2! Eb3/2 G3/2! C4/2 G3/2! Eb3/2 C3/4", "D3/2! F#3/2 A3/2! C4/2 D4/2! A3/2 F#3/2! Eb3/2"),
    "Todo el estómago": ("D3/1! D3/1 r/2 D3/2! r/2 Eb3/2! r/2 D3/4!", "G3/1! G3/1 r/2 G3/2! r/2 A3/2! r/2 G3/4!", "Eb3/1! Eb3/1 r/2 G3/2! r/2 Bb3/2! r/2 G3/4!", "D3/2! F#3/2 A3/4! F#3/2! A3/2 D4/4!", "G3/1! G3/1 r/2 Bb3/2! r/2 D4/2! r/2 Bb3/4!", "C3/1! C3/1 r/2 Eb3/2! r/2 G3/2! r/2 C4/4!", "Eb3/2! G3/2 Bb3/4! G3/2! Bb3/2 Eb4/4!", "D3/2! D3/2 F#3/2! A3/2 D4/2! C4/2 A3/4!"),
    "Cruje": ("r/8 D3/1! D3/1 r/6", "r/8 D3/1! Eb3/1 r/2 F#3/4!", "r/8 Eb3/1! Eb3/1 r/6", "r/8 Eb3/1! G3/1 r/2 Bb3/4!", "D3/2! r/6 D3/2! r/6", "D3/2! r/6 A3/2! F#3/2 D3/4", "C3/2! r/2 Eb3/2! r/2 G3/2! r/2 C4/4", "D3/2! r/2 F#3/2! r/2 A3/2! C4/2 D4/4!"),
    "Vuelve a tener hambre": ("D3/2! r/2 D3/1 Eb3/1 r/10", "Eb3/2! r/2 Eb3/1 F#3/1 r/10", "C3/2! r/2 C3/1 D3/1 r/2 Eb3/4! r/4", "D3/2! r/2 D3/1 Eb3/1 r/2 D3/6! r/2"),
}

GRAVE = {
    "Se abre la garganta": ("R! - r r R r b2 r r r r r r r r r", "R! - r r R r r r R! - r r r r r r", "R! - r r R r b2 r R! - r r R r r r", "R! r R r R! r R r 3! r 3 r 5! r 5 r"),
    "Mastica": ("R! r r R r R r r R! r r r 5^ R r r", "R! r r R r r 3 r 5! r r R r b2 r R", "R! r r R r R r r R! r r r 5^ R+12 r r", "R! r r R r 5 r r R! r b2 r R r r r", "R! r r R r R r r R! r r r 5^ R r 3", "R! r r R r r 3 r 5! r r 3 r R r r", "R! r r 5 r r R r 5! r r 4 r 3 r R", "R! r r R r R r r R! r R r b2 r R r"),
    "La máquina del hambre": ("R! r R+12 R r R r R+12^ R r R r R+12 r R b2", "R! r R r R+12^ R r R r 3 r 3 5^ R r R", "R! r R+12 R r R r R+12^ R r 5 r R+12 r R 3", "R! r R r 3^ 5 r R r R+12 r 5 3^ R r R", "R! r R+12 R r R r R+12^ R r R r 5 r R 3", "R! r R r 5^ R r R r R+12 r 5 3^ R r 5", "R! R r R R+12^ R r R 3! 3 r 3 5^ 3 r b2", "R! r R r 3! r 3 r 5! r 5 r R+12! 5 3 b2"),
    "Se retuerce": ("R! - - - r r r r R^ 5 - - r r r r", "R! - - - r r r r r r r r 5^ R - r", "R! - - - r r r r R^ 3 - - r r r r", "R! - - - r r R r R r r r b2^ R - r", "R! - - R r r r R! - - R r r 5 - r", "R! - - R r r r 5! - - R r r 3 - r", "R! - R - 3 - 3 - R! - R - 3 - 3 -", "R! - - - 5! - - - R! R R R r r r r"),
    "Lo traga": ("R! - - - - - - - - - r r r r r r", "", "R! - - - - - - - - - r r r r r r", "r r r r r r r r r r r r 5 - - -", "R! - - - - - r r R - r r R - r r", "R! - - r R - - r R - - r R - - r", "R! r R r R r R r R r R r R r R r", "R! - - - - - - - r r r r r r r r"),
    "Las fauces": ("R! r R R+12^ R r R r R! r R R+12^ R r 5 b2", "R! r R R+12^ R r 5 r R! r 3 5^ R r 3 5", "R! R r R 5^ R r R 3! 3 r 3 5^ 3 r R", "R! R r R 5^ R r R 3! 3 r 5 R+12^ 5 r 3", "R! r R R+12^ R r 3 r 5! r 5 R+12^ 5 r 3 R", "R! r R R+12^ R r 5 r R+12! r 5 3^ R r 3 5", "R! r 3 r 5! r R+12 r 5! r 3 r R! r 3 5", "R! r R r 5! r 5 r R+12! 5 3 R b2! r R r"),
    "Te persigue": ("R! r R r R r R r R! r R r 5 r 3 r", "R! r R r R r R r 5! r 5 r 3 r b2 r", "R! r R r 3 r 3 r 5! r 5 r R+12 r 5 r", "R! r R r 3 r 3 r R! r b2 r R r 5 r", "R! r r R r r R r 5! r r 5 r r 3 r", "R! r r R r r R r 5! r r 3 r r R r", "R! R R r R! R R r 3! 3 3 r 5! 5 5 r", "R! r r r R! r r r R! 5 3 b2 R! r r r"),
    "Todo el estómago": ("R! r R+12^ R r R r R+12^ R r 3 r 5 r b2 r", "R! r R+12^ R r R r R+12^ R r 5 r 3 r 5 r", "R! r R+12^ R r 5 r R+12^ R r 5 r 3 r R r", "R! R r R 3! 3 r 3 5! 5 r 5 R+12! 5 3 b2", "R! r R+12^ R r 3 r R+12^ 5 r 5 r 3 r R r", "R! r R+12^ R r 3 r 5 r 3 r 5 R+12^ 5 r 3", "R! r 3 r 5! r 3 r R+12! r 5 r 3! r 5 r", "R! r R r 5! r 5 r 3! r b2 r R! r r r"),
    "Cruje": ("R! r r r r r r R r r r r r r R r", "R! r r r r r r R r r r r 3 r b2 r", "R! r r r r r r R r r r r r r 5 r", "R! r r r r r r R r r 5 r r R r r", "R! r r R r r r r R! r r R r r r r", "R! r r R r r 5 r r 5 r r R r r r", "R! r R r 3! r 3 r 5! r 5 r 3! r R r", "R! r R r 3! r 3 r 5! r R+12 r R! r r r"),
    "Vuelve a tener hambre": ("R! - r r R r b2 r R! - r r r r r r", "R! - r r R r r r r r r r r r r r", "R! - r r R r 3 r 5! - r r r r r r", "R! - r r R r b2 r R! - - - r r r r"),
}
RUGIDO = {"Mastica": en("48", ("R! - - - - - - - 5 - - - r r r r",)), "Se retuerce": ("R! - - - - - - - - - r r r r r r", "", "R! - - - - - 3 - - - r r r r r r", "R! - - - b2 - - - R - - - r r r r", "", "R! - - - - - - - 5 - - - r r r r", "R! - - - 3 - - - 5 - - - - - - -", "R! - - - - - - - - - r r r r r r"),
          "Lo traga": ("R! - - - - - - - r r r r r r r r", "r r r r r r r r 5! - - - - - r r", "R! - - - - - - - r r r r r r r r", "r r r r r r r r 5! - - - - - - -", "R! - - - 3 - - - r r r r r r r r", "R! - - - 5 - - - r r r r r r r r", "R! - - - - - - - 3 - - - - - - -", "R! - - - - - - - r r r r r r r r"),
          "Las fauces": en("2468", ("r r r r r r r r r r r r R! - - -",)), "Todo el estómago": en("1357", ("r r r r r r r r r r R! - - - r r",)), "Cruje": en("1357", ("R! - - - - - r r r r r r r r r r",)), "Te persigue": en("24", ("r r r r r r r r 5! - - - R - - -",))}
CULEBRA = {"Las fauces": ("A4/8!^ G4/4^ F#4/4", "G4/8!^ Bb4/4^ A4/4", "F#4/6!^ A4/2^ D5/8", "Eb5/8!^ C5/4^ G4/4", "D5/6!^ Eb5/2^ D5/4^ Bb4/4", "G4/8!^ Eb4/8", "C5/4!^ Eb5/4^ D5/4^ C5/4", "A4/8!^ F#4/8"),
           "Te persigue": ("", "r/8 F#4/2!^ A4/2^ D5/4", "", "r/8 A4/2!^ C5/2^ F#5/4", "Bb4/4!^ G4/4^ Eb4/8", "G4/4!^ Eb4/4^ C5/8", "A4/4!^ C5/4^ Eb5/4^ C5/4", "D5/8! r/8"),
           "Vuelve a tener hambre": ("", "r/8 G4/2!^ Bb4/2^ Eb5/4", "", "r/8 F#4/4!^ A4/4")}

JEFE = Mundo(
    nombre="Digestivo_Jefe", base="", bpm=134, tonica=2, escala=frozenset(ESCALA), titulo="El hambre",
    idea="una boca enorme que mastica, traga y vuelve a tener hambre", forma=FORMA, tema=TEMA,
    protagonistas=(
        Linea("ácido", "ácido", lambda c: im.sint_corrosivo(c.p, c.curva({"Se abre la garganta": (0.2, 0.5), "Mastica": (0.5, 0.62), "La máquina del hambre": (0.42, 0.8), "Las fauces": 0.8, "Te persigue": (0.55, 0.8), "Todo el estómago": 0.86, "Vuelve a tener hambre": (0.7, 0.35)}, 0.4), 420.0, 3800.0, q=5.5, dist=2.2, caida=0.17, garganta=0.38, abajo_octava=0.15),
              tema("Se abre la garganta", "Mastica", "La máquina del hambre", "Las fauces", "Te persigue", "Todo el estómago", "Vuelve a tener hambre"), tema=True),
        Linea("tenia", "voz de la tenia", lambda c: id_.sint_serpiente(c.p, c.curva({"Se retuerce": (0.5, 0.95)}, 0.6)), tema("Se retuerce"), puerta=0.96, tema=True),
        Voz("órgano solo", "órgano de tubos", lambda nt, d, v: vm.tubo_soplado(nt.midi, d, v, 0), tema("Lo traga"), vel=0.86, puerta=0.97, tema=True),
        Voz("yunque solo", "yunque", lambda nt, d, v: im.yunque(nt.midi, v, nt.i % 3, 1.1), tema("Cruje"), vel=0.84, tema=True), Voz("yunque solo", "tubo", lambda nt, d, v: im.tubo_hueco(nt.midi, v, nt.i % 3), tema("Cruje", octava=-1), 0.8, vel=0.84),
        Voz("órgano", "órgano de tubos", lambda nt, d, v: vm.tubo_soplado(nt.midi, d, v, 1), escrito(ORGANO), vel=0.84),
        Linea("bajo ácido", "bajo ácido", lambda c: im.sint_corrosivo(c.p, c.curva({"Se abre la garganta": (0.1, 0.35), "Mastica": (0.28, 0.42), "La máquina del hambre": (0.35, 0.65), "Se retuerce": (0.1, 0.4), "Lo traga": (0.05, 0.45), "Las fauces": 0.6, "Te persigue": (0.4, 0.62), "Todo el estómago": 0.64, "Cruje": (0.2, 0.5), "Vuelve a tener hambre": (0.4, 0.1)}, 0.3),
                                                                      130.0, 2300.0, q=8.0, dist=2.5, caida=0.11, garganta=0.32), relativa(GRAVE, 36, ESCALA), puerta=0.66),
    ),
    secundarios=(
        Acordes("hierro", "dron de hierro", lambda nt, d, v: im.dron_metal(nt.midi, d, v, 0.7 if nt.seccion in ("Las fauces", "Todo el estómago") else 0.45, 0.8 if nt.voz == 0 else 0.15, nt.voz),
                {"Se abre la garganta": None, "Mastica": figura("*--.....*-------", "*-------*--.....", v=0.68), "Se retuerce": None, "Las fauces": en("13468", figura("*-.*-.*---......", "*-.*-.*---..*-..", v=0.8)), "Todo el estómago": en("23578", figura("*-----*-*-------", "*---*---*---*---", v=0.72)), "Vuelve a tener hambre": figura("*---------......", v=0.6), "Te persigue": en("5678", figura("*---*---*---*---", v=0.62))}, entre=(50, 67), n=3, abre=0.5),
        Acordes("tubos soplados", "órgano de tubos", lambda nt, d, v: vm.tubo_soplado(nt.midi, d, v, nt.voz), {"La máquina del hambre": figura("..*...*...*...*.", "..*..*..*..*..*.", "*.....*.....*...", "..*...*...*.*.*.", v=0.62), "Lo traga": None, "Te persigue": en("1234", figura("*..*..*.*..*..*.", "*..*..*...*.*...", v=0.62)), "Cruje": figura("", "*-------........", v=0.58)}, entre=(50, 67), n=3, vel=0.6, abre=0.45),
        Voz("tubo de barro", "tubo de barro", lambda nt, d, v: id_.trompa_barro(nt.midi, d, v, nt.i % 3, 0.2, 1.4, 2.0), relativa({"Cruje": ("R! - - - - - - - - - - - r r r r", "", "R! - - - - - - - - - - - r r r r", ""), "Se retuerce": en("1357", ("R! - - - - - - - - - - - - - - -",)), "Se abre la garganta": ("R! - - - - - - - r r r r r r r r",)}, 38, ESCALA), vel=0.8, puerta=0.97),
        Voz("riff", "tubo", lambda nt, d, v: im.tubo_hueco(nt.midi, v, nt.i % 3), escrito(RIFF), 0.8, vel=0.88), Voz("riff", "dron de hierro", lambda nt, d, v: im.dron_metal(nt.midi, d, v, 0.95, 0.9, nt.i % 4), escrito(RIFF), 1.0, vel=0.86, puerta=0.9),
        Linea("rugido", "rugido", lambda c: im.sint_rugido(c.p), relativa(RUGIDO, 36, ESCALA), puerta=0.92),
        Linea("culebra", "voz de la tenia", lambda c: id_.sint_serpiente(c.p, c.curva({"Las fauces": 0.8, "Te persigue": (0.5, 0.9)}, 0.6)), escrito(CULEBRA), puerta=0.95),
        Voz("arpa de boca", "arpa de boca", lambda nt, d, v: id_.guimbarda(nt.midi, d, v, *((2.0, 0.9), (0.6, 1.9), (1.3, 2.0))[nt.i % 3], nt.i % 5), relativa({"La máquina del hambre": en("2468", ("R! r r R r r R r R! r r R r R r r", "r R! r R r r R! r r R! r r R r R r")), "Mastica": en("3478", ("r r R! r r r R r r r R! r r r R r",)), "Te persigue": en("1357", ("R r R! r R r R! r R r R! r R r R r",))}, 38, ESCALA), vel=0.86, puerta=0.9),
    ),
    percusion=(
        Golpes("barril", "tambor hueco", lambda v, k: corto(im.tambor_hueco(33, v, k % 4), 0.34), {
            "Se abre la garganta": gol("1000 1000 1k00 X".replace("X", "1111")), "Mastica": (APRIETA, "X..x..X..x..x.X.", "X....x..X....x..", "X..X..X...X.....", APRIETA, "X..X..x...X..x..", "X.x..X...x..X.x.", "X...X...X.X.X..."),
            "La máquina del hambre": gol("1111 1115 1111 1h11 1111 1511 1111 hhhh"), "Se retuerce": gol("1000 0010 1000 0014 3010 1030 1111 1000"), "Lo traga": gol("1000 0000 1000 0009 1000 1010 1111 1000"), "Las fauces": (APRIETA, "X.x.X..X..X.x.X.", "X..X..X...X..x..", "X...X...X..X..X.", APRIETA, "X..X..X.X..X..X.", "X.X...X.X.X...X.", "X...X...X.X.XXXX"),
            "Te persigue": gol("1111 1111 1115 1131 A411 14A4 hhhh 11h0"), "Todo el estómago": gol("1411 1431 1411 1111 1431 1411 11hh h1h1"), "Cruje": ("X......X........", "X......X....X...", "X......X......X.", "X......X..X.....", "X..X....X..X....", "X..X..X...X.....", "X.X.X.X.X.X.X.X.", "X.X.X.X.X.XXX..."), "Vuelve a tener hambre": gol("1010 1000 1010 1000")}, bombo=True),
        Golpes("martillo", "bombo", fijo(corto(bombo("industrial"), 0.22)), {"La máquina del hambre": gol("1111 1111 1111 1110"), "Las fauces": gol("1010 1010 1111 1110 1010 1010 1111 1110"), "Todo el estómago": gol("1111 1110 1111 1111 1111 1110 1111 1010"), "Te persigue": gol("1111 1110")}),
        Golpes("chatarra", "chatarra", lambda v, k: im.chatarra(v, k % 5), {
            "Se abre la garganta": gol("0000 0010 0000 0077"), "Mastica": gol("0101 010o 0101 01fK 0101 0j01 010g 0ThK"), "La máquina del hambre": gol("0101 01b1 0101 0v0K 0101 0101 0b01 MMMM"), "Se retuerce": gol("0010 0000 0010 0005 0010 001f 0101 0000"), "Las fauces": gol("0101 01bT 010j 0b0T 0101 0T01 01v1 T7KK"),
            "Te persigue": gol("0101 0101 0b01 01sK 0010 0t10 0101 0KJ0"), "Todo el estómago": gol("0101 01v1 0b01 0T0K 0101 0b0T 0101 0K0K"), "Cruje": gol("0010 001f 0010 05J0 0101 0100 aTaT 77K0"), "Vuelve a tener hambre": gol("0101 0010 0101 0000")}, pan=0.06),
        Golpes("tubos", "tubo", lambda m, v, k: im.tubo_hueco(m, v, k % 3), {
            "Mastica": gol("0000 5bk5 0000 5b0a 0000 k5b5 0000 aaaa"), "La máquina del hambre": gol("bcba 0000 bcbc 0000 cbab 0000 lmlm 7777"), "Las fauces": gol("0000 bcba 0000 cbcb 0000 lmbc 0000 yyyy"), "Te persigue": gol("5555 0000 c5c5 0000 bcba bcab 0000 aa00"), "Todo el estómago": gol("cbab 0000 bcba 0000 cbcb 0000 lblb 0000"),
            "Cruje": gol("0b00 05b0 0b0c 5050 b0b0 5b5b 9999 aaaa"), "Se abre la garganta": gol("0000 0000 00b5 aaaa")}, tonos=("R", "R", "5", "R", "R+12", "5"), lo=43, zigzag=0.45),
        Golpes("cadena", "cadena", lambda v, k: im.cadena(v, k % 6, 0.10), {
            "Mastica": gol("5555 pppp 55c5 5555 pp5p 5555 5c5c aa00"), "La máquina del hambre": gol("4444 qqqq 4444 yyyy 4B4B qqqq 4444 7777"), "Se retuerce": gol("0005 0500 0050 5005 0505 5050 5555 5500"), "Las fauces": gol("4444 aaaa SSSS 4444 BB4B aaaa 4444 yyyy"), "Te persigue": gol("aaaa lmlm aaaa llll 5555 5c5c 7777 aa00"), "Todo el estómago": gol("SSSS 4444 aaaa BBBB SSSS 4444 yyyy 4400")}, pan=-0.2),
        Golpes("quijada", "quijada", lambda v, k: id_.quijada(v, k % 5, 0.4), {"Mastica": gol("0004 0000 0004 0010 0004 0000 0040 0100"), "La máquina del hambre": gol("0000 0040 0000 0004 0000 0400 0000 0004"), "Se retuerce": gol("0001 0000 0100 0001 0000 0010 0101 0000"), "Las fauces": gol("0040 0004 0000 0400 0040 0004 0000 0000"), "Lo traga": gol("0000 0001 0000 0010 0000 0100 0101 0000"), "Cruje": gol("0100 0000 0100 0000 0040 0004 0404 0000")}, pan=0.3),
        Golpes("rocas", "roca", lambda v, k: id_.roca(v, k % 5), {"Cruje": gol("1005 0050 1009 0500 1050 0505 1111 1110"), "Se retuerce": gol("1000 0090 1000 0900 1090 0010 1010 1000"), "Lo traga": gol("1000 0000 1000 0000 1000 0010 1010 1000"), "Todo el estómago": gol("1000 1000 1000 0010 1000 1000 1010 1010")}, pan=-0.15),
        Golpes("lámina", "lámina", lambda v, k: im.lamina(v, k % 5, 1.6), {(s, 0): "X..............." for s in ("Mastica", "La máquina del hambre", "Se retuerce", "Te persigue", "Cruje", "Vuelve a tener hambre")} | {("Las fauces", 4): "X...............", ("Todo el estómago", 4): "X..............."}, zigzag=0.2),
        Golpes("vapor", "vapor", lambda v, k: vapor(0.22, k % 4) * v, {"La máquina del hambre": gol("0004 0040 0004 0400 0004 0040 0404 0000"), "Te persigue": gol("0000 0004 0000 0004 0040 0400 0000 0000"), "Las fauces": gol("0400 0000 0004 0000 0400 0000 0040 0000")}, zigzag=0.4),
    ),
    motivo=MASTICA,
    registro={"ácido": (57, 90), "voz de la tenia": (55, 82), "órgano de tubos": (45, 77), "yunque": (57, 88), "tubo": (40, 76), "bajo ácido": (33, 66), "dron de hierro": (40, 77), "tubo de barro": (33, 55), "rugido": (31, 58), "arpa de boca": (33, 55)},
    ambiente=(
        Textura("tripa", lambda c: c.continua("tripa", (im.lecho_acido(c.p.n, 5, 18).T * (0.6 + 0.4 * c.e_pausa)).T)),
        sucesos("la guarida del hambre", "lejos",
                ("Se abre la garganta", 0, 0, lambda: id_.muela(0.9, 0), 0.8, 0.0), ("Se abre la garganta", 1, 8, lambda: im.cadena(0.7, 1, 1.4), 0.6, 0.5), ("Se abre la garganta", 2, 8, lambda: id_.carraca(0.8, 0.8, 10, 30, 1), 0.6, -0.5), ("Mastica", 3, 12, lambda: id_.muela(0.8, 1), 0.7, 0.4), ("Mastica", 7, 12, lambda: id_.muela(0.8, 2), 0.7, -0.4),
                ("La máquina del hambre", 3, 8, lambda: im.presion(0.9, 0.7, 1), 0.5, 0.5), ("Se retuerce", 0, 0, lambda: id_.reptar(3.0, 0.9, 1), 0.9, -0.5), ("Se retuerce", 2, 0, lambda: id_.cascabel(1.6, 0.8, 1), 0.7, 0.6), ("Se retuerce", 4, 0, lambda: id_.reptar(3.0, 0.9, 2), 0.9, 0.5), ("Se retuerce", 6, 0, lambda: id_.cascabel(1.8, 0.9, 2), 0.7, -0.6),
                ("Lo traga", 0, 8, lambda: id_.lodo(0.9, 1), 0.8, 0.3), ("Lo traga", 1, 8, lambda: im.burbujeo(1.2, 0.8, 1), 0.6, -0.4), ("Lo traga", 3, 0, lambda: id_.lodo(0.9, 2), 0.8, -0.3), ("Lo traga", 5, 8, lambda: im.burbujeo(1.4, 0.9, 2), 0.7, 0.4), ("Cruje", 1, 4, lambda: id_.muela(0.8, 3), 0.7, 0.5), ("Cruje", 3, 4, lambda: id_.muela(0.8, 0), 0.7, -0.5), ("Cruje", 5, 4, lambda: id_.reja(0.7, 2, 1.0), 0.6, 0.5),
                ("Vuelve a tener hambre", 1, 8, lambda: id_.reptar(2.4, 0.8, 3), 0.8, 0.4), ("Vuelve a tener hambre", 2, 0, lambda: im.cadena(0.7, 3, 1.4), 0.6, -0.5)),
        Golpes("dientes lejanos", "colmillos", lambda v, k: id_.colmillo(v, k % 4, k % 2 == 1), {"Se abre la garganta": gol("0a00 00a0 0a0a aaaa"), "Mastica": gol("j0j0 00aa j0j0 0f0f j0j0 0jj0 jjjj aa00"), "La máquina del hambre": gol("bcba bc00 cbab 00cb bcba cb00 aaaa 7700"), "Lo traga": gol("0000 0j00 0000 00j0 0000 j0j0 jjjj 9900"), "Las fauces": gol("j0jj jj0j aaaa j0j0 j0jj jj0j aaaa 7700"), "Te persigue": gol("aaaa a0a0 aaaa 0a0a bcbc cbcb 7777 aa00"),
                                                                                                                 "Todo el estómago": gol("jj0j j0jj aaaa jjjj jj0j j0jj yyyy aa00"), "Cruje": gol("0j00 00j0 0j0j 0000 j0j0 0j0j aaaa 9900"), "Vuelve a tener hambre": gol("j0j0 00j0 j000 0000"), "Se retuerce": gol("9000 0009 0090 9000 0909 9090 9999 9000")}, pan=0.5),
    ),
    climax=(
        Golpes("muelas", "muela", lambda v, k: id_.muela(v, k % 4), {"Mastica": gol("1000 0000 1000 0000 1000 0000 1000 0000"), "Las fauces": gol("1010 1010 1000 1010 1010 1010 1000 1111"), "Todo el estómago": gol("1000 0010 1000 0010 1000 0010 1010 1000"), "Lo traga": gol("1000 0000 1000 0000 1000 0000 1010 1000"), "Cruje": gol("1000 0000 1000 0000 1000 1000 1010 1010")}),
        llega("Mastica", lambda s: id_.carraca(s, 0.9, 10, 46, 1), 12.0, 0.45, golpe=lambda: [hondo(26, 1.2, 1, 0.4)]),
        llega("La máquina del hambre", lambda s: im.presion(s, 0.9, 1), 12.0, 0.35, golpe=lambda: [hondo(26, 1.0, 2, 0.35)]),
        llega("Se retuerce", lambda s: id_.siseo(s, 0.9, 1), 12.0, 0.4, golpe=lambda: [hondo(19, 1.8, 3, 0.45)]),
        llega("Lo traga", None, golpe=lambda: [hondo(19, 2.2, 4, 0.5), (id_.muela(1.0, 1), 0.6)]),
        llega("Las fauces", lambda s: im.presion(s, 1.0, 2), 32.0, 0.5, golpe=lambda: [hondo(26, 1.8, 5, 0.48), (im.lamina(1.0, 1, 2.0), 0.4), (id_.muela(1.0, 2), 0.7)], redoble=lambda v, k: im.chatarra(v, k % 5) if k % 3 == 2 else im.tubo_hueco(45 + k % 5, v, k % 3), patron=("x...x...x...x...", "x..x..x........."), gr=0.45),
        llega("Te persigue", lambda s: id_.carraca(s, 1.0, 16, 50, 2), 8.0, 0.45, golpe=lambda: [hondo(19, 1.2, 6, 0.4)]),
        llega("Todo el estómago", lambda s: im.presion(s, 1.0, 3), 14.0, 0.45, golpe=lambda: [hondo(26, 1.8, 7, 0.46), (im.lamina(1.0, 3, 2.0), 0.4)]),
        llega("Cruje", None, golpe=lambda: [hondo(26, 1.8, 8, 0.48), (id_.reja(1.0, 1, 1.2), 0.4)]),
        llega("Vuelve a tener hambre", lambda s: id_.carraca(s, 0.9, 40, 12, 3), 8.0, 0.35, golpe=lambda: [hondo(26, 1.0, 9, 0.35)]),
        llega("Se abre la garganta", lambda s: im.presion(s, 0.9, 1), 10.0, 0.3, golpe=lambda: [hondo(26, 1.2, 10, 0.4)]),
    ),
    mesa={
        "ácido": canal(M, 0.0, None, hueco=(300, 9500), eq=((950, 1.5, 0.8), (3300, 1.5, 1.0)), sala=-17, eco=-22, tema=True), "tenia": canal(M, 0.0, None, hueco=(170, 7000), eq=((1300, 2.0, 0.9),), sala=-12, eco=-18, tema=True), "órgano solo": canal(M, 0.0, None, hueco=(150, 5500), eq=((420, 1.5, 0.9),), sala=-9, tema=True),
        "yunque solo": canal(M, 0.0, None, hueco=(150, 12000), sala=-10, eco=-18, tema=True), "órgano": canal(M, -3.5, None, hueco=(150, 5000), pan=-0.2, sala=-13, cede=3),
        "bajo ácido": canal(B, 0.0, "bajo", hueco=(34, 3000)),
        "hierro": canal(R, -6.5, None, hueco=(170, 3600), eq=((900, -3.0, 0.8),), ancho=1.5, sala=-16, cede=5), "tubos soplados": canal(R, -6.0, None, hueco=(170, 3400), eq=((900, -2.0, 0.8),), ancho=1.4, sala=-13, cede=4), "tubo de barro": canal(R, -5.0, None, hueco=(110, 3400), ancho=0.6, sala=-14, cede=4),
        "barril": canal(P, 1.5, "bombo", hueco=(32, 5000)), "martillo": canal(P, -3.0, "bombo", hueco=(60, 7000)), "chatarra": canal(P, -0.5, "caja", hueco=(160, 9500)), "tubos": canal(P, -4.5, None, hueco=(120, 5000), sala=-15, cede=3), "cadena": canal(P, -9.0, "agudos", hueco=(3500, 14000)), "quijada": canal(P, -4.5, "madera", hueco=(260, 8500)), "rocas": canal(P, -3.0, "tambor", hueco=(80, 7000), sala=-12), "lámina": canal(P, -5.0, "metal", hueco=(120, 9000), sala=-11), "vapor": canal(P, -9.0, None, hueco=(1500, 12000), sala=-16),
        "riff": canal(C, 0.0, None, hueco=(75, 5200), eq=((130, 1.5, 0.9), (700, 1.5, 0.9), (2200, 2.0, 0.9)), sala=-19, cede=4), "rugido": canal(C, -2.5, None, hueco=(90, 4500), sala=-17, cede=4), "culebra": canal(C, -4.5, None, hueco=(220, 6000), pan=-0.35, sala=-14, cede=4), "arpa de boca": canal(C, -4.5, None, hueco=(110, 5000), pan=0.35, sala=-18, cede=4), "muelas": canal(C, -0.5, "hondo"), "llegadas": canal(C, 0.0, "llegadas"),
        "tripa": canal(A, -8.0, None, hueco=(120, 5000), ancho=1.3, sala=-20, cede=4), "lejos": canal(A, -4.0, None, hueco=(90, 8000), sala=-6, cede=3), "dientes lejanos": canal(A, -8.5, "golpes lejanos", hueco=(600, 11000)),
    },
    cortes={("Mastica", 7): "##############..", ("La máquina del hambre", 7): "##############..", ("Te persigue", 7): "##..##..####....", ("Todo el estómago", 7): "##############..", ("Cruje", 1): "############...."},
    espacio=Espacio(salas={A: (3.4, 5000), R: (2.0, 5000), M: (1.4, 6500), B: (0.4, 1500), P: (0.75, 7500), C: (1.3, 6000)}, resonancias=((294, 0.45, 2), (588, 0.4, 3), (1180, 0.3, 3)), eco=3, bombeo=0.10),
)
