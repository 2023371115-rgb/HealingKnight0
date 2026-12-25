"""
EL GRAN TROMBO: EL TAPÓN (130 BPM, Re menor con La bemol). 72 compases, 2 min 13 s.

La idea es algo que se va pegando: una nota, luego dos, luego tres, y al final no pasa nada más. Es una persecución por la carótida: bombo
recto, hilos de fibrina tensos y una masa que siempre va delante. En «Las redes» toda la orquesta tiene un hueco de un tiempo que cambia de
lugar en cada compás (la salida de la red). Al final, taquicardia.
"""
import instrumentos_circulatorio as ic
import instrumentos_mundos as im
import instrumentos_respiratorio as ir
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Voz, escrito, fijo, relativa, segunda, tema
from generar_musica_adaptativa import bombo, caja, sint_sub
from mesa_mundos import Espacio
from taller import al_reves, arregla, callan, canal, en, figura, fondo, gol, hondo, llega, octavas, sucesos

ESCALA = {2, 4, 5, 7, 9, 10, 0}
TAPON = Motivo((0, 6, 7, 12, 13, 14), (3, 1, 3, 1, 1, 2), "R! R! 3 R! 3 b2+5")

FORMA = (
    Seccion("Algo viene subiendo", "Intro", 8, "Dm Dm Ab Dm Dm Bb Gm A", fuerza=(0.74, 0.92)),
    Seccion("El tapón", "A", 8, "Dm Ab Dm Bb,A Dm F Gm A", fuerza=(0.92, 0.96)),
    Seccion("Carótida arriba", "A", 8, "Dm C Bb A Dm C Bb A", fuerza=(0.91, 0.97)),
    Seccion("Émbolos", "B", 8, "Gm Dm Ab Dm Gm Eb A A", fuerza=(0.90, 0.97)),
    Seccion("Las redes", "B", 8, "Dm Dm Bb Bb Gm Gm A A", fuerza=(0.92, 0.98)),
    Seccion("Falta el aire", "B", 8, "Dm Bb Gm Ab Dm Bb A A", fuerza=(0.72, 0.92), pausa=(7, 12, 16)),
    Seccion("El tapón crece", "Clímax", 8, "Dm Ab Dm Bb,A Gm Bb Ab A", fuerza=(1.0,)),
    Seccion("Taquicardia", "Clímax", 8, "Dm Dm Ab Ab Gm Gm A A", fuerza=(1.0,)),
    Seccion("Sigue subiendo", "Resolución", 8, "Dm Ab Dm Bb,A Dm Gm A A", fuerza=(0.86, 0.74)),
)

TEMA = {
    "Algo viene subiendo": ("", "r/12 D5/1! F5/1 Ab5/2", "", "D5/1! r/7 D5/1! F5/7", "r/8 D5/1! F5/1 A5/6", "r/8 Bb5/1! F5/1 D5/6", "G5/4! Bb5/4 D6/8!", "C#6/4! A5/4 E5/4! r/4"),
    "El tapón": (
        "D5/3! r/3 D5/1! F5/3 r/2 D5/1! F5/1 Ab5/2", "C6/4! Ab5/3 C6/1 Eb6/5! C6/3", "D6/2! A5/2 F5/2 D5/2 A5/4! F5/4", "Bb5/1! D6/3 Bb5/2 F5/2 E5/4! C#5/4",
        "D5/3! r/3 D5/1! F5/3 r/2 D5/1! F5/1 A5/2", "C6/4! A5/3 C6/1 F6/5! C6/3", "Bb5/2! G5/2 D5/2 G5/2 Bb5/4! D6/4", "C#6/3! A5/3 E5/2 C#5/4! r/4"),
    "Carótida arriba": (
        "D5/2! F5/1 A5/2! D6/1 A5/2 F5/2! A5/1 D6/2! F6/1 D6/2", "C5/2! E5/1 G5/2! C6/1 G5/2 E5/2! G5/1 C6/2! E6/1 C6/2", "Bb4/2! D5/1 F5/2! Bb5/1 F5/2 D5/2! F5/1 Bb5/2! D6/1 Bb5/2", "C#5/2! E5/1 A5/2! C#6/1 A5/2 E6/6! r/2",
        "F6/2! D6/1 A5/2! F5/1 A5/2 D6/2! A5/1 F5/2! D5/1 F5/2", "E6/2! C6/1 G5/2! E5/1 G5/2 C6/2! G5/1 E5/2! C5/1 E5/2", "D6/2! Bb5/1 F5/2! D5/1 F5/2 Bb5/2! D6/1 F6/2! D6/1 Bb5/2", "A5/2! C#6/1 E6/2! C#6/1 A5/2 E5/4! r/4"),
    "Émbolos": (
        "G5/1! r/4 Bb5/1! r/4 D6/1! r/2 Bb5/1! r/2", "r/3 A5/1! r/4 F5/1! r/3 D5/4!", "Ab5/1! r/4 C6/1! r/4 Eb6/1! r/2 C6/1! r/2", "r/3 D6/1! r/4 A5/1! r/3 F5/4!",
        "D6/1! r/2 Bb5/1! r/2 G5/1! r/3 Bb5/1! r/2 D6/1! r/2", "Eb6/1! r/2 Bb5/1! r/2 G5/1! r/3 Bb5/1! r/2 Eb6/1! r/2", "E6/1! r/1 C#6/1! r/1 A5/1! r/1 C#6/1! r/1 E6/1! r/1 C#6/1! r/1 A5/1! r/1 G5/1! r/1", "A5/2! C#6/2 E6/2 G6/2 E6/4! r/4"),
    "Las redes": (      # el hueco está en el tiempo 3, 2, 4, 1, 3, 2, 4 y al final
        "D5/1! A5/1 F5/1 A5/1 D5/1! A5/1 F5/1 A5/1 r/4 D6/1! A5/1 F5/1 A5/1", "D6/1! A5/1 F5/1 A5/1 r/4 F5/1! A5/1 D6/1 A5/1 F6/1! D6/1 A5/1 D6/1", "D6/1! Bb5/1 F5/1 Bb5/1 D6/1! Bb5/1 F5/1 Bb5/1 F6/1! D6/1 Bb5/1 D6/1 r/4", "r/4 Bb5/1! F5/1 D5/1 F5/1 Bb5/1! F5/1 D5/1 F5/1 D6/1! Bb5/1 F5/1 Bb5/1",
        "D6/1! Bb5/1 G5/1 Bb5/1 D6/1! Bb5/1 G5/1 Bb5/1 r/4 G6/1! D6/1 Bb5/1 D6/1", "G5/1! Bb5/1 D6/1 Bb5/1 r/4 D6/1! G6/1 D6/1 Bb5/1 G5/1! Bb5/1 D6/1 G6/1", "E6/1! C#6/1 A5/1 C#6/1 E6/1! C#6/1 A5/1 C#6/1 G6/1! E6/1 C#6/1 E6/1 r/4", "A5/2! C#6/2 E6/2 C#6/2 A5/4! r/4"),
    "Falta el aire": ("D5/10! C5/2 D5/4", "F5/6 D5/2 Bb4/8", "D5/10! F5/2 G5/4", "Ab5/6! G5/2 Eb5/8", "A5/10! G5/2 F5/4", "D6/6! C6/2 Bb5/8", "A5/6! G5/2 E5/8", "C#5/8! E5/4 r/4"),
    "El tapón crece": (
        "D6/3! r/3 D6/1! F6/3 r/2 D6/1! F6/1 Ab6/2", "Ab6/6! Eb6/2 C6/4 Ab5/4", "F6/2! D6/2 A5/2 D6/2 A6/4! F6/4", "D6/3! F6/1 D6/4 C#6/2! E6/2 A5/4",
        "G6/3! r/3 G6/1! D6/3 r/2 Bb5/1! D6/1 G6/2", "F6/6! D6/2 Bb5/4 F5/4", "Eb6/2! C6/2 Ab5/2 C6/2 Eb6/4! Ab6/4", "E6/4! C#6/4 A5/4! r/4"),
    "Taquicardia": (
        "D6/1! D6/1 r/2 A5/1! A5/1 r/2 F5/1! F5/1 r/2 A5/1! D6/1 F6/2", "F6/1! F6/1 r/2 D6/1! D6/1 r/2 A5/1! A5/1 r/2 D6/1! F6/1 A6/2", "Eb6/1! Eb6/1 r/2 C6/1! C6/1 r/2 Ab5/1! Ab5/1 r/2 C6/1! Eb6/1 Ab6/2", "Ab6/1! Ab6/1 r/2 Eb6/1! Eb6/1 r/2 C6/1! C6/1 r/2 Ab5/1! C6/1 Eb6/2",
        "D6/1! G6/1 D6/1 Bb5/1 D6/1! G6/1 D6/1 Bb5/1 G5/1! Bb5/1 D6/1 G6/1 D6/4!", "Bb5/1! D6/1 Bb5/1 G5/1 Bb5/1! D6/1 Bb5/1 G5/1 D5/1! G5/1 Bb5/1 D6/1 G6/4!", "E6/1! E6/1 C#6/1 C#6/1 A5/1! A5/1 C#6/1 C#6/1 E6/1! E6/1 G6/1 G6/1 E6/1! E6/1 C#6/1 C#6/1", "A5/1! r/3 C#6/1! r/3 E6/1! r/3 A6/1! r/3"),
    "Sigue subiendo": ("D5/3! r/3 D5/1! F5/3 r/6", "r/8 C5/4! Ab4/4", "D5/2! A4/2 F4/2 A4/2 D5/4 r/4", "r/4 Bb4/4! C#5/4 E5/4", "D5/8! r/8", "r/8 G4/4! Bb4/4", "C#5/6! E5/2 A4/8", "r/12 A4/1! C#5/1 E5/2"),
}
MASA = {      # lo que se le va pegando por debajo
    "El tapón": ("A4/8! F4/8", "Eb4/8! Ab4/8", "F4/8! A4/8", "D4/8! C#4/8", "A4/8! F4/8", "F4/8! A4/8", "D4/8! G4/8", "E4/8! C#4/4 r/4"), "Carótida arriba": ("D4/16!", "E4/16!", "F4/16!", "E4/12! r/4", "A4/16!", "G4/16!", "F4/16!", "E4/12! r/4"),
    "El tapón crece": ("F5/8! D5/8", "C5/8! Eb5/8", "A4/8! D5/8", "F5/8! E5/8", "D5/8! G5/8", "Bb4/8! D5/8", "C5/8! Ab4/8", "C#5/8! E5/4 r/4"), "Taquicardia": ("D5/16!", "F5/16!", "Eb5/16!", "Ab5/16!", "G5/8! D5/8", "Bb5/8! G5/8", "A4/4! C#5/4 E5/4! C#5/4", "A5/8! E5/4 r/4"),
    "Falta el aire": ("r/8 A4/8", "F4/8 D4/8", "r/8 Bb4/8", "C5/8 Ab4/8", "r/8 D5/8", "F5/8 D5/8", "r/8 C#5/8", "E4/8 G4/4 r/4"), "Émbolos": ("D4/8! G4/8", "A4/8! F4/8", "Eb4/8! Ab4/8", "A4/8! D4/8", "G4/8! D4/8", "Bb4/8! G4/8", "E4/4! G4/4 A4/4! C#5/4", "C#5/8! E5/4 r/4")}

RUEDA = {      # el bajo rueda entre bombo y bombo; nunca dos compases iguales
    "Algo viene subiendo": ("", "", "r r R r r r R r r r R r r r R r", "r r R r r r R r r r R r r r 5 r", "r r R R r r R R r r R R r r R R", "r r R R r r R R r r 5 5 r r 3 3", "r R R R r R R R r 3 3 3 r 5 5 5", "r R R R r 3 3 3 r 5 5 5 7! r r r"),
    "El tapón": ("r R R R r R R R r R R R r 3 b2 R", "r R R R r R R R r 3 3 3 r 5 5 5", "r R R R r 5 5 5 r R R R r 3 3 3", "r R R R r 3 3 3 r R R R r 3 5 7", "r R R R r R R R r 7 7 7 r 5 5 5", "r R R R r R R R r 5 5 5 r 3 3 3", "r R R R r 3 3 3 r 5 5 5 r 3 3 R", "r R R R r 3 3 3 5! r 7 r r r r r"),
    "Carótida arriba": ("r R R+12 R r R R+12 R r R 5 R r R 3 R", "r R R+12 R r R R+12 R r R 5 R r R 3 R", "r R R+12 R r R R+12 R r R 5 R r R 3 R", "r R R+12 R r R R+12 R r 3 5 3 7 r r r", "r R 5 R+12 r R 5 R+12 r R 3 5 r R 3 5", "r R 5 R+12 r R 5 R+12 r R 3 5 r R 3 5", "r R 5 R+12 r R 5 R+12 r R 3 5 r 3 5 R+12", "r R 5 R+12 r 5 3 R r R 3 5 r r r r"),
    "Émbolos": ("R! r r R r r r r R r r R r r R r", "r r R! r r R r r r r R! r 5 r R r", "R! r r R r r r r R r r R r r 5 r", "r r R! r r R r r r r R! r 3 r R r", "R! r r R r r R r r 5 r r 5 r r 3", "R! r r R r r R r r 5 r r 5 r r 3", "R! r R r 3 r 3 r 5! r 5 r 7 r 7 r", "R! r 3 r 5 r 7 r R+12! r r r r r r r"),
    "Las redes": ("R! R 5 R R R 5 R r r r r R! R 3 5", "R! R 5 R r r r r R! R 5 R 3 R 5 R", "R! R 5 R R R 5 R 3! R 5 R r r r r", "r r r r R! R 5 R R R 3 R 5 R R+12 R", "R! R 5 R R R 5 R r r r r 3! R 5 R", "R! R 5 R r r r r 3! R 5 R R+12 R 5 R", "R! R 5 R 3 R 5 R 5! 3 7 5 r r r r", "R! r 3 r 5 r 3 r R! r r r r r r r"),
    "Falta el aire": ("R! - - - - - - - r r r r r r r r", "R! - - - - - - - r r r r 5 - - -", "R! - - - - - - - r r r r r r r r", "R! - - - - - - - 5 - - - r r r r", "R! - r R r r r r R - r R r r r r", "R! - r R r r r r R - r R r 3 r 5", "R! r R R r R R r R! r R R r 3 3 r", "R! R R R 3 3 3 3 5! 5 5 5 r r r r"),
    "El tapón crece": ("r R R R r R R+12 R r R R R r 3 b2 R", "r R R R r R R+12 R r 5 5 5 r 3 3 3", "r R R R r 5 5 5 r R+12 5 3 r R 3 5", "r R R R r 5 3 R r R R R r 5 7 5", "r R R R r R R+12 R r 5 5 5 r 3 5 3", "r R R R r R R+12 R r 3 3 3 r 5 5 5", "r R R R r 5 3 R r 5 5 5 r 3 5 R+12", "r R R R r 3 3 3 5! r 7 r r r r r"),
    "Taquicardia": ("R! R R R R! R R R R! R R R 5! 5 5 5", "R! R R R R! R R R R! R R R 3! 3 3 3", "R! R R R R! R R R R! R R R 5! 5 5 5", "R! R R R R! R R R 5! 5 5 5 3! 3 3 3", "R! R 5 R R! R 5 R 3! R 5 R R! R 5 3", "R! R 5 R R! R 5 R 5! R 5 R 3! R 5 3", "R! R R R 3! 3 3 3 5! 5 5 5 7! 7 7 7", "R! r r r 3! r r r 5! r r r 7! r r r"),
    "Sigue subiendo": ("r r R R r r R R r r R r r r r r", "r r R R r r R r r r r r r r r r", "r r R R r r R R r r R r r r r r", "r r R r r r R r r r 5 r r r 3 r", "r r R r r r R r r r R r r r r r", "r r R r r r r r r r R r r r r r", "r r R r r r R r r r 5 r r r 3 r", "r r R R r r 3 3 r r 5 5 r r 7 7")}
SUB = {"Algo viene subiendo": ("R! - - - - - - - - - - - - - - -",), "El tapón": ("R! - - - - - - - R - - - - - r r",), "Carótida arriba": ("R! - - - - - - - - - - - - - r r",), "Émbolos": ("R! - - - - r R! - - - - r R! - - r", "r r R! - - - - - r r R! - - - - r"), "Falta el aire": ("R! - - - - - - - - - - - - - - -",), "El tapón crece": ("R! - - - - - R! - - - - - R! - - -",), "Taquicardia": ("R! - - - R! - - - R! - - - R! - - -",), "Sigue subiendo": ("R! - - - - - - - - - - - - - - -",),
       "Las redes": ("R! - - - - - - r r r r r R! - - r", "R! - - r r r r r R! - - - - - - -", "R! - - - - - - - - - - r r r r r", "r r r r R! - - - - - - - - - - r", "R! - - - - - - r r r r r R! - - r", "R! - - r r r r r R! - - - - - - -", "R! - - - - - - - - - - r r r r r", "R! - - - - - - - R! - - - r r r r")}
ARRASTRE = {      # el trombo mismo: se arrastra, llega tarde a cada nota
    "Algo viene subiendo": en("345678", ("R! - - - - - - - - - - - r r r r", "R! - - - - - - - 5 - - - r r r r")), "El tapón": ("R! - - r r r R! - - - r r R! - b2 -", "R! - - - - - r r 5! - - - 3 - R -", "R! - - r r r R! - - - r r 3! - 5 -", "R! - - - 3! - r r R! - - - 5 - 7 -", "R! - - r r r R! - - - r r 7! - 5 -", "R! - - - - - r r 5! - - - 3 - R -", "R! - - - 3! - - - 5! - - - 3 - R -", "R! - - r 3! - r r R! - - - r r r r"),
    "Carótida arriba": en("2468", ("r r r r r r r r R! - - - - - r r", "r r r r r r r r R! - R! - 5 - r r")), "Émbolos": ("R! - r r r R! - r r r R! - r R! - r", "r r r R! - r r r R! - r r R! - - r", "R! - r r r R! - r r r R! - r 3! - r", "r r r R! - r r r R! - r r 5! - - r", "R! - r R! - r R! - r r 3! - r 5! - r", "R! - r R! - r R! - r r 3! - r 5! - r", "R! - 3! - 5! - 3! - R! - 3! - 5! - 7! -", "R! - - - 3! - - - 5! - - - r r r r"),
    "Falta el aire": en("5678", ("R! - - - - - - - - - - - - - - -", "R! - - - - - - - 3 - - - - - - -", "R! - - - R! - - - R! - - - 5 - - -", "R! - R! - 3! - 3! - 5! - 7! - r r r r")),
    "El tapón crece": ("R! - - r r r R! - - - r r R! - b2 -", "R! - - - - - 5! - 3! - - - R! - - -", "R! - - - 5! - - - R+12! - - - 5 - 3 -", "R! - - - 3! - - - R! - - - 5! - 7 -", "R! - - r r r R! - - - r r 3! - 5 -", "R! - - - - - 5! - 3! - - - R! - - -", "R! - - - 3! - - - 5! - - - 3! - - -", "R! - - r 3! - - r 5! - - - r r r r"),
    "Taquicardia": en("1235678", ("R! - r r R! - r r R! - r r 5! - r r", "R! - r r R! - r r R! - r r 3! - r r", "R! - r r R! - r r R! - r r 5! - r r", "", "R! - 5! - R! - 5! - 3! - 5! - R! - r r", "R! - 5! - R! - 5! - 5! - 3! - R! - r r", "R! - R! - 3! - 3! - 5! - 5! - 7! - 7! -", "R! - r r 3! - r r 5! - r r 7! - r r"))}

REPARTO = {      # quién aguanta la carrera en cada compás
    "El tapón": {"caja": "3478", "aros": "2357", "platos cerrados": "12568"}, "Carótida arriba": {"bombo recto": "123567", "platos cerrados": "35678", "aros": "1246", "taikos": "2478"}, "Émbolos": {"platos cerrados": "357", "taikos": "245678"},
    "El tapón crece": {"caja": "1235678", "platos cerrados": "13567", "aros": "248", "taikos": "24678"}, "Taquicardia": {"caja": "245678", "platos cerrados": "1356"},
}
HUECOS = ("########....####", "####....########", "############....", "....############", "########....####", "####....########", "############....", "############....")

TROMBO = Mundo(
    nombre="Circulatorio_GranTrombo", base="", bpm=130, tonica=2, escala=frozenset(ESCALA), titulo="El tapón",
    idea="se va pegando, una nota cada vez, hasta que no pasa nada más", forma=FORMA, tema=TEMA,
    protagonistas=(
        Linea("la masa", "trombo", lambda c: ic.sint_trombo(260.0, 2600.0, 3.0), octavas(tema("El tapón", "El tapón crece"), -12), puerta=0.92, tema=True),
        Frase("cuernos", "cuerno", vm.viento("cuerno", 0.92, 3), octavas(tema("El tapón", "El tapón crece"), -12)),
        Voz("fibrina", "hilo de fibrina", lambda nt, d, v: ic.fibrina(nt.midi, d, v, nt.i % 4), tema("Algo viene subiendo", "Carótida arriba", "Las redes", "Taquicardia", "Sigue subiendo"), vel=0.90, puerta=0.95, tema=True),
        Voz("golpes de émbolo", "yunque gigante", lambda nt, d, v: ic.yunque_gigante(nt.midi, v, nt.i % 4, 0.9), octavas(tema("Émbolos"), -12), vel=0.92, tema=True),
        Voz("sin aire", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "u", nt.i % 3, 0.18, "o"), tema("Falta el aire"), vel=0.88, puerta=1.0, tema=True),
        Voz("fibrina de los émbolos", "hilo de fibrina", lambda nt, d, v: ic.fibrina(nt.midi, max(d, 0.12), v, nt.i % 4), tema("Émbolos", "El tapón"), vel=0.78, puerta=0.9),
        Voz("coro que se suma", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "a", nt.i % 3, 0.05, None, 0.3, 7), octavas(tema("El tapón crece", "Taquicardia"), -12), vel=0.86, puerta=0.95),
        Voz("masa de abajo", "cuerdas", lambda nt, d, v: ir.cuerdas(nt.midi, d, v, nt.i % 3, 0.10, 0.2, 0.9), escrito(MASA), vel=0.80, puerta=1.0),
        Voz("bajo que rueda", "bajo rodante", lambda nt, d, v: ir.bajo_rodante(nt.midi, max(d, 0.10), v, 0.45), relativa(RUEDA, 33, ESCALA), vel=0.88, puerta=0.95),
        Linea("sub", "sub", lambda c: sint_sub, relativa(SUB, 27, ESCALA), puerta=0.92),
    ),
    secundarios=(
        Acordes("cuerdas tensas", "cuerdas cortas", lambda nt, d, v: ir.spiccato(nt.midi, v, nt.i % 4, 0.10), {"Algo viene subiendo": en("5678", figura("0.0.0.0.1.1.1.1.", "0.0.1.1.2.2.1.1.", "0.1.2.1.0.1.2.3.", "0123012301230...", v=0.5)), "El tapón": figura("0.1.0.1.2.1.0.1.", "0.1.2.1.0.1.2.1.", "2.1.0.1.2.3.2.1.", "0.2.1.2.0.2.1.2.", v=0.52), "Carótida arriba": figura("0..1..2.0..1..2.", "2..1..0.2..1..3.", v=0.54), "Émbolos": en("5678", figura("0..0..0...0..0..", "1..1..1...1..1..", "0.1.0.1.0.1.0.1.", "0.1.2.3.........", v=0.55)), "Falta el aire": en("5678", figura("0.......1.......", "0...1...2...1...", "0.1.2.1.0.1.2.1.", "012301230123....", v=0.46)), "El tapón crece": figura("0120120120120120", "2102102102102101", "0121012101210121", "0123210.0123....", v=0.52), "Taquicardia": figura("00..11..22..11..", "11..22..33..22..", v=0.55), "Sigue subiendo": en("1357", figura("0.0.0.0.1.1.....", v=0.46))}, entre=(52, 70), n=4, abre=0.45, humano=4.0),
        Acordes("cielo cerrado", "cuerdas", lambda nt, d, v: ir.cuerdas(nt.midi, d, v, nt.voz, 0.28, 0.35, 0.6), {"Algo viene subiendo": figura("*---------------", v=0.5), "El tapón": figura("*-------*-------", "*---------------", v=0.52), "Carótida arriba": en("1357", figura("*---------------", v=0.5)), "Las redes": figura("*-------....*---", "*---....*-------", "*-----------....", "....*-----------", "*-------....*---", "*---....*-------", "*-----------....", "*-------*---....", v=0.52), "Falta el aire": None, "El tapón crece": None, "Taquicardia": figura("*---*---*---*---", v=0.56), "Sigue subiendo": figura("*---------------", "*-------........", v=0.46), "Émbolos": figura("*-....*-....*-..", "...*-....*-.....", v=0.54)}, entre=(50, 68), n=4, vel=0.56, abre=0.35, cola=0.10),
        Acordes("voces", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "o", nt.voz, 0.2, "a" if nt.seccion == "El tapón crece" else None, 0.0, 4), {"El tapón crece": None, "Falta el aire": en("5678", figura("*---------------", v=0.5)), "El tapón": en("48", figura("*-------*-------", v=0.54)), "Algo viene subiendo": en("34", figura("*---------------", v=0.48))}, entre=(45, 62), n=3, vel=0.56, abre=0.4, cola=0.1),
        Linea("el trombo", "trombo", lambda c: ic.sint_trombo(105.0, 1100.0, 3.6), relativa(ARRASTRE, 38, ESCALA), puerta=0.93),
        Golpes("émbolos", "embolo", lambda v, k: ic.embolo(v, k % 6), {("El tapón", 1): "........X.......", ("El tapón", 5): "........X.......", "Émbolos": ("X....X....X..X..", "...X....X...X...", "X....X....X..X..", "...X....X...X...", "X..X..X...X..X..", "X..X..X...X..X..", "X...X...X...X...", "X.......X......."), ("Algo viene subiendo", 2): "X...............", ("Algo viene subiendo", 5): "........X.......", ("El tapón crece", 1): "X.....X.........", ("El tapón crece", 5): "X.....X.........", ("Carótida arriba", 3): "........X.......", ("Carótida arriba", 7): "........X.......", ("Taquicardia", 7): "X...X...X...X..."}, zigzag=0.4),
        Voz("sirena", "rugido", lambda nt, d, v: ic.rugido(d, v, nt.i % 4, nt.midi), relativa({"El tapón crece": lambda i: [(8, 8, "R!")] if i in (1, 5) else [], "Taquicardia": lambda i: [(0, 12, "R!")] if i in (0, 4) else []}, 38, ESCALA), vel=0.85),
    ),
    percusion=arregla((
        Golpes("bombo recto", "bombo", fijo(bombo("industrial")), {      # la carrera
            "Algo viene subiendo": gol("0000 0000 1000 1000 1010 1010 1111 1110"), "El tapón": gol("1111 1111 1111 1112 1111 1111 1111 1110"), "Carótida arriba": gol("1111 1111 1111 1110 1111 1111 1111 1110"), "Émbolos": ("X....X....X..X..", "...X....X...X...", "X....X....X..X..", "...X....X...X...", "X..X..X...X..X..", "X..X..X...X..X..", "X.X.X.X.X.X.X.X.", "X...X...X......."),
            "Las redes": gol("1101 1011 1110 0111 1101 1011 1110 1110"), "Falta el aire": gol("0000 0000 0000 0000 1000 1010 1111 hhh0"), "El tapón crece": gol("1111 1111 1111 111h 1111 1111 1111 1110"), "Taquicardia": gol("2222 2222 2222 2222 1111 1111 hhhh 1111"), "Sigue subiendo": gol("1111 1010 1111 1010 1010 1000 1010 1111")}, bombo=True),
        Golpes("caja", "caja", lambda v, k: caja("industrial", k % 4) * v, {"El tapón": gol("0101 0101 0101 0107 0101 0101 0101 0177"), "Carótida arriba": gol("0101 0101 0101 0107 0101 010x 0101 0077"), "Las redes": gol("0100 0001 0100 0101 0100 0001 0100 0100"), "El tapón crece": gol("0101 010U 0101 0117 0101 010U 0101 0177"), "Taquicardia": gol("0000 0101 0101 0101 0101 0101 7777 1111"), "Émbolos": gol("0000 0000 0000 0001 0101 0101 aaaa 0077"), "Falta el aire": gol("0000 0000 0000 0000 0000 0001 0101 aa70")}, pan=0.03),
        Golpes("taikos", "taiko", lambda v, k: ic.taiko((36, 41, 38)[k % 3], v, k % 6), {"El tapón": gol("0G0G 0G0x 0G0G 0Gii 0G0G 0G0x 0G0G 00ii"), "Carótida arriba": ("..xx..xx..xx..xx", "..xx..xx..xx.xxx", "..xx..xx..xx..xx", "X.X.X.xxxx......", "x.xx..xx..xx..xx", "..xx..xx..xx.xxx", "..xx..xx..xx..xx", "XxXxXxXx........"), "Émbolos": ("....xx....xx..xx", "xx....xx..xx..xx", "....xx....xx..xx", "xx....xx..xx..xx", ".xx.xx.x.xx.xx.x", ".xx.xx.x.xx.xx.x", "XxXxXxXxXxXxXxXx", "X.X.X.X.X......."), "El tapón crece": gol("KGKG KGKx KGKG KGii KGKG KGKx KGKG KK00"), "Taquicardia": gol("7070 7077 7070 7777 KKKK KKKK iiii 1111"), "Falta el aire": gol("0000 0000 0000 000a 000a 0a0a a7a7 7770"), "Algo viene subiendo": gol("0000 0000 0000 0005 0005 0055 5555 KKK0")}, zigzag=0.4, humano=4.0),
        Golpes("aros", "aro", lambda v, k: ic.aro(v, k % 8), {"El tapón": gol("8888 888C 8888 8800 8888 888C 8888 8000"), "Carótida arriba": gol("bbbb bbbb bbbb b000 bbbb bbbb bbbb 0000"), "El tapón crece": gol("CCCC CCCC CCCC CC00 CCCC CCCC CCCC 0000"), "Las redes": gol("CC0C C0CC CCC0 0CCC CC0C C0CC CCC0 0000"), "Algo viene subiendo": gol("0000 0000 5555 5555 8888 8888 CCCC CCC0"), "Sigue subiendo": gol("5555 5500 5555 0000 5050 0000 0505 5555")}, pan=-0.35, zigzag=0.2),
        Golpes("platos cerrados", "platillo", lambda v, k: im.plato_banda("abierto" if v > 0.95 else "cerrado", v, k % 4), {"El tapón": gol("4444 4444 4444 4400 4444 4444 4444 4000"), "Carótida arriba": gol("vvvv vvvv vvvv v000 vvvv vvvv vvvv 0000"), "Las redes": gol("4404 4044 4440 0444 4404 4044 4440 0000"), "El tapón crece": gol("vvvv vvvv vvvv vv00 vvvv vvvv vvvv 0000"), "Taquicardia": gol("4444 4444 4444 4444 vvvv vvvv 7777 4444"), "Émbolos": gol("0000 0000 4040 0404 4444 4444 7777 0000")}, pan=0.32),
        Golpes("plaquetas", "plaquetas", lambda v, k: ic.plaquetas(v, k % 12), {"Algo viene subiendo": gol("5050 0505 5055 5505 5555 5555 8888 7770"), "Émbolos": gol("0505 5050 0505 5050 5555 5555 7777 0000"), "Falta el aire": gol("5000 0050 0500 0005 5050 0505 5555 7770"), "Las redes": gol("8808 8088 8880 0888 8808 8088 8880 0000"), "Sigue subiendo": gol("5050 0500 5005 0050 5000 0500 0050 5555"), "Taquicardia": gol("0808 0808 0808 0808 0000 0000 0000 0000")}, zigzag=0.6),
        Golpes("platos", "platillo", lambda v, k: im.plato_banda("golpe", v, k % 4), {**{(s, 0): "X..............." for s in ("El tapón", "Carótida arriba", "Émbolos", "Las redes", "El tapón crece", "Taquicardia")}, ("El tapón crece", 4): "X...............", ("Taquicardia", 4): "X..............."}, pan=-0.1),
    ), REPARTO),
    motivo=TAPON,
    registro={"trombo": (36, 84), "cuerno": (40, 84), "hilo de fibrina": (55, 95), "yunque gigante": (60, 84), "coro ritual": (43, 86), "cuerdas": (45, 84), "bajo rodante": (30, 62), "rugido": (22, 52), "sub": (26, 48), "cuerdas cortas": (47, 82)},
    ambiente=(
        fondo("torrente", "torrente", lambda c: ic.torrente(c.p.n, 2, 144, 3, 0.8), 0.4),
        Golpes("latido", "latido", lambda v, k: ic.latido(v, 0 if v > 0.8 else 1), {"Algo viene subiendo": ("X..x............", "X..x............", "X..x....X..x....", "X..x....X..x...."), "Falta el aire": ("X..x............", "............X..x", "X..x............", "", "X..x....X..x....", "X..x....X..x....", "X.x.X.x.X.x.X.x.", "XxXxXxXxXxXx...."), "Taquicardia": ("X.x.X.x.X.x.X.x.",) * 6 + ("XxXxXxXxXxXxXxXx", "X...X...X...X..."), "Sigue subiendo": ("X..x....X..x....", "X..x............")}),
        sucesos("lo que viene detrás", "lejos", *((s, cc, p, (lambda k=k: ic.embolo(0.9, k)), 0.6, pan) for k, (s, cc, p, pan) in enumerate((("Algo viene subiendo", 1, 0, 0.7), ("Algo viene subiendo", 3, 4, -0.7), ("Falta el aire", 0, 8, 0.6), ("Falta el aire", 2, 8, -0.6), ("Falta el aire", 3, 8, 0.6), ("Sigue subiendo", 1, 8, -0.7), ("Sigue subiendo", 4, 8, 0.7), ("Sigue subiendo", 5, 8, -0.5)))),
                *((s, cc, p, (lambda k=k, d=d: ic.rugido(d, 0.8, k, 26)), 0.5, pan) for k, (s, cc, p, d, pan) in enumerate((("Algo viene subiendo", 0, 0, 3.0, 0.0), ("Falta el aire", 1, 0, 2.6, -0.6), ("Falta el aire", 5, 0, 2.6, 0.6), ("Sigue subiendo", 3, 0, 2.6, 0.5))))),
        sucesos("hilos que se tensan", "lejos", *((s, cc, p, (lambda k=k, m=m: ic.fibrina(m, 0.9, 0.8, k)), 0.5, pan) for k, (s, cc, p, m, pan) in enumerate((("Falta el aire", 0, 12, 86, 0.7), ("Falta el aire", 1, 10, 81, -0.7), ("Falta el aire", 2, 14, 89, 0.5), ("Falta el aire", 3, 6, 80, -0.5), ("Sigue subiendo", 2, 12, 86, 0.6), ("Sigue subiendo", 5, 4, 82, -0.6))))),
    ),
    climax=(
        llega("El tapón", lambda s: al_reves(im.lamina(0.9, 1, 1.6), s), 8.0, 0.3, golpe=lambda: [hondo(26, 1.6, 1, 0.5), (ic.embolo(1.0, 1), 0.4), (im.lamina(0.9, 2, 1.6), 0.18)], redoble=lambda v, k: caja("industrial", k % 4) * v, patron=("....x.x.xxxxxxxx",), gr=0.3),
        llega("Carótida arriba", lambda s: ir.plato_crece(s, 0.9, 4), 8.0, 0.35, golpe=lambda: [hondo(26, 1.0, 2, 0.4)]),
        llega("Émbolos", None, golpe=lambda: [hondo(31, 1.0, 3, 0.45), (ic.martillo_pilon(1.0, 1), 0.35)]),
        llega("Las redes", None, golpe=lambda: [hondo(26, 1.0, 4, 0.42), (ic.fibrina(50, 0.9, 1.0, 2), 0.3)]),
        llega("Falta el aire", None, golpe=lambda: [hondo(26, 3.0, 5, 0.6), (ic.embolo(1.0, 3), 0.5), (im.lamina(1.0, 3, 2.2), 0.2)]),
        llega("El tapón crece", None, golpe=lambda: [hondo(26, 2.0, 6, 0.58), (im.lamina(1.0, 1, 2.0), 0.24), (ic.rugido(1.8, 1.0, 7, 26), 0.35)]),
        llega("Taquicardia", lambda s: ir.plato_crece(s, 1.0, 5), 10.0, 0.4, golpe=lambda: [hondo(26, 1.4, 7, 0.5), (im.lamina(0.9, 2, 1.6), 0.2)]),
        llega("Sigue subiendo", None, golpe=lambda: [hondo(26, 2.4, 8, 0.45), (ic.embolo(1.0, 5), 0.3)]),
        llega("Algo viene subiendo", lambda s: ic.fuelle(s, 0.8, True, 13), 10.0, 0.22),
    ),
    mesa={
        "la masa": canal(M, 0.0, None, hueco=(130, 7000), eq=((400, -1.0, 0.8), (1800, 2.5, 0.8)), sala=-14, tema=True), "cuernos": canal(M, -2.5, "cuerno", hueco=(140, 7500), pan=0.2, cede=0), "fibrina": canal(M, 0.0, None, hueco=(260, 9000), sala=-13, eco=-19, tema=True), "golpes de émbolo": canal(M, 0.0, None, hueco=(180, 10000), sala=-9, eco=-16, tema=True, pico=15), "sin aire": canal(M, 0.0, "coro", hueco=(160, 8000), ancho=1.1, sala=-5, cede=0, tema=True),
        "fibrina de los émbolos": canal(M, -5.0, None, hueco=(400, 10000), pan=-0.3, sala=-13, eco=-18), "coro que se suma": canal(M, -3.0, "coro", hueco=(160, 8500), cede=2), "masa de abajo": canal(M, -5.0, "cuerdas", hueco=(140, 6500), pan=-0.3),
        "bajo que rueda": canal(B, 0.0, "bajo", hueco=(48, 3000), bombeo=0.6), "sub": canal(B, -4.0, "sub", hueco=(26, 80), bombeo=0.75),
        "cuerdas tensas": canal(R, -4.0, "cuerdas", hueco=(200, 10000), sala=-16), "cielo cerrado": canal(R, -6.0, "cuerdas", hueco=(180, 6500), ancho=1.5), "voces": canal(R, -6.0, "coro"),
        "bombo recto": canal(P, 1.5, "bombo", hueco=(32, 6000)), "caja": canal(P, -1.0, "caja", hueco=(140, 9500), sala=-15), "taikos": canal(P, -1.5, "tambor", hueco=(70, 7500), sala=-14), "aros": canal(P, -7.0, "madera", hueco=(600, 10000)), "platos cerrados": canal(P, -11.0, "agudos", hueco=(3200, 11500)), "plaquetas": canal(P, -6.0, "madera", hueco=(400, 9000), sala=-14), "platos": canal(P, -5.5, "platos", hueco=(700, 11500)),
        "el trombo": canal(C, 0.0, None, hueco=(60, 4200), eq=((130, 1.5, 0.9), (480, -2.0, 0.8), (1700, 1.5, 0.8)), ancho=0.6, sala=-22, bombeo=0.45, cede=4), "émbolos": canal(C, -0.5, None, hueco=(36, 6000), ancho=0.6, sala=-13, cede=2, pico=15), "sirena": canal(C, -0.5, None, hueco=(90, 7000), sala=-10, cede=4), "llegadas": canal(C, 0.0, "llegadas"),
        "torrente": canal(A, -8.5, None, hueco=(50, 6000), ancho=1.3, sala=-20, cede=4), "latido": canal(A, -6.5, None, hueco=(34, 1200), ancho=0.0, sala=-20, cede=0), "lejos": canal(A, -5.0, None, hueco=(60, 9000), sala=-5, cede=2),
    },
    cortes={**{("Las redes", i): h for i, h in enumerate(HUECOS)}, ("El tapón", 3): "##############..", ("El tapón", 7): "############....", ("Carótida arriba", 3): "##############..", ("Carótida arriba", 7): "############....", ("El tapón crece", 7): "############....", ("Taquicardia", 7): "###.###.###.###."},
    espacio=Espacio(salas={A: (3.6, 4500), R: (2.4, 6000), M: (2.0, 7000), B: (0.3, 1500), P: (1.0, 7500), C: (1.4, 6000)}, resonancias=((146, 0.6, 2), (415, 0.5, 2)), eco=3, bombeo=0.14, antes=0.018),
)
