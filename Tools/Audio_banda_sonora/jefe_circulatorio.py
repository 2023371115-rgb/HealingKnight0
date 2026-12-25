"""
JEFE DEL CIRCULATORIO: LA MAREA ROJA (140 BPM, Mi frigio dominante). 72 compases, 2 min 3 s.

La idea es una danza de guerra en tres, tres y dos: la sangre que baila contra ti. La chirimía la llama, el enjambre la contesta, y cada
enfermo del sistema trae su paso: la piedra (lento y pesado), el latido torcido (siete y nueve; cinco, seis y cinco) y la fiebre que vuelve
cada cuarenta y ocho horas.
"""
import instrumentos_circulatorio as ic
import instrumentos_mundos as im
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Voz, escrito, relativa, segunda, tema
from generar_musica_adaptativa import palmada, sint_sub
from mesa_mundos import Espacio
from taller import al_reves, arregla, callan, canal, en, figura, fondo, gol, hondo, llega, octavas, sucesos

ESCALA = {4, 5, 8, 9, 11, 0, 2}
MAREA = Motivo((0, 3, 6, 8, 11, 14), (3, 3, 2, 3, 3, 2), "R! 5 3 R! 5 b2")

FORMA = (
    Seccion("Sube la fiebre", "Intro", 8, "E F E F E F Dm E", fuerza=(0.76, 0.92)),
    Seccion("La marea roja", "A", 8, "E F E Dm,E Am Dm F E", fuerza=(0.92, 0.96)),
    Seccion("El enjambre", "A", 8, "F E F E Dm E F E", fuerza=(0.90, 0.97)),
    Seccion("Piedra", "B", 8, "E E F F E E Dm E", fuerza=(0.90, 0.96)),
    Seccion("Latido torcido", "B", 8, "Am G F E Am G F E", fuerza=(0.90, 1.0), pausa=(7, 12, 16)),
    Seccion("Cuarenta y ocho horas", "B", 8, "Am Am Dm Dm F F E E", fuerza=(0.74, 0.92)),
    Seccion("La marea sube", "Clímax", 8, "E F E Dm,E Am Dm F E", fuerza=(1.0,)),
    Seccion("Sangre contra sangre", "Clímax", 8, "E F G F E F Dm E", fuerza=(1.0,)),
    Seccion("Baja la marea", "Resolución", 8, "E F E Dm,E E F E E", fuerza=(0.86, 0.74)),
)

TEMA = {
    "Sube la fiebre": ("", "r/8 F5/3! A5/3 r/2", "", "r/8 C6/3! A5/3 r/2", "E5/3! G#5/3 r/10", "r/8 F5/3! A5/3 C6/2", "D6/3! A5/3 F5/2! D5/8", "E5/2! F5/2 G#5/2 B5/2 D6/4! r/4"),
    "La marea roja": (
        "G#5/3! B5/3 E5/2! F5/1 G#5/1 A5/2 B5/4", "C6/3! A5/3 F5/2! E5/1 F5/1 A5/2 C6/4", "B5/3! G#5/3 D6/2! B5/1 G#5/1 E5/2 G#5/4", "F5/3! A5/3 D6/2! B5/4 G#5/4!",
        "A5/3! C6/3 E6/2! D6/1 C6/1 B5/2 A5/4", "F6/3! D6/3 A5/2! G#5/1 A5/1 D6/2 F6/4", "C6/3! F6/3 C6/2! A5/1 F5/1 A5/2 C6/4", "B5/2! G#5/2 F5/2! E5/2 B5/4! r/4"),
    "El enjambre": (
        "A5/1! C6/1 A5/1 F5/1 A5/1! C6/1 F6/1 C6/1 A5/2! F5/2 r/4", "G#5/1! B5/1 G#5/1 E5/1 G#5/1! B5/1 E6/1 B5/1 G#5/2! E5/2 r/4", "C6/1! A5/1 F5/1 A5/1 C6/1! F6/1 C6/1 A5/1 F5/2! A5/2 C6/2 r/2", "B5/1! G#5/1 E5/1 G#5/1 B5/1! E6/1 B5/1 G#5/1 E5/4! r/4",
        "D6/1! A5/1 F5/1 A5/1 D6/1! F6/1 D6/1 A5/1 F5/2! A5/2 D6/2 r/2", "B5/1! E6/1 B5/1 G#5/1 B5/1! E6/1 G#6/1 E6/1 G#5/2! B5/2 E5/2 r/2", "A5/2! C6/2 F6/2 C6/2 A5/2! F5/2 C5/2 F5/2", "G#5/2! F5/2 E5/2 D5/2 E5/4! r/4"),
    "Piedra": ("E5/4! E5/2 F5/2 E5/8!", "r/4 B4/2 D5/2 E5/8", "F5/4! F5/2 A5/2 F5/8!", "r/4 C5/2 E5/2 F5/8", "G#5/4! G#5/2 A5/2 B5/8!", "r/4 G#5/2 F5/2 E5/8", "D5/4! F5/4 A5/4! D6/4", "B5/6! G#5/2 E5/4! r/4"),
    "Latido torcido": (      # siete y nueve, y luego cinco, seis y cinco
        "A5/2! C6/2 E6/3 D6/2! C6/2 B5/2 A5/3", "G5/2! B5/2 D6/3 C6/2! B5/2 A5/2 G5/3", "F5/2! A5/2 C6/3 B5/2! A5/2 G5/2 F5/3", "E5/2! G#5/2 B5/3 G#5/2! F5/2 E5/5",
        "A5/1! C6/1 E6/1 r/2 E6/1! C6/1 A5/1 r/3 A5/1! C6/1 E6/1 r/2", "G5/1! B5/1 D6/1 r/2 D6/1! B5/1 G5/1 r/3 G5/1! B5/1 D6/1 r/2", "F5/1! A5/1 C6/1 r/2 C6/1! A5/1 F5/1 r/3 F5/1! A5/1 C6/1 r/2", "E5/1! r/2 E5/1! r/1 G#5/1! r/2 B5/1! r/1 E6/2! r/4"),
    "Cuarenta y ocho horas": ("E5/10! F5/2 E5/4", "C5/6 D5/2 E5/8", "F5/10! G5/2 F5/4", "D5/6 E5/2 F5/8", "A5/10! G5/2 A5/4", "C6/8! A5/4 F5/4", "G#5/10! A5/2 G#5/4", "F5/4 D5/4 E5/4! r/4"),
    "La marea sube": (
        "E6/3! B5/3 G#5/2! A5/1 B5/1 D6/2 E6/4", "F6/3! C6/3 A5/2! B5/1 C6/1 E6/2 F6/4", "G#6/3! E6/3 B5/2! D6/1 E6/1 F6/2 E6/4", "D6/3! F6/3 A6/2! G#6/4 E6/4!",
        "C6/3! E6/3 A5/2! B5/1 C6/1 E6/2 A6/4", "D6/3! F6/3 D6/2! A5/1 D6/1 F6/2 A6/4", "F6/3! A6/3 F6/2! C6/1 F6/1 A6/2 C6/4", "B5/2! E6/2 G#6/4! E6/4 r/4"),
    "Sangre contra sangre": ("E6/6! F6/2 E6/2 D6/2 B5/4", "A5/4! C6/4 F6/8!", "G6/6! F6/2 D6/4 B5/4", "C6/4! F6/4 A6/4! F6/4", "E6/3! E6/3 F6/2! G#6/4 E6/4", "F6/3! F6/3 E6/2! C6/4 A5/4", "D6/3! D6/3 F6/2! A6/4 F6/4", "E6/2! r/2 G#6/2! r/2 E6/4! r/4"),
    "Baja la marea": ("G#5/3! B5/3 E5/2! r/8", "r/8 C6/3! A5/3 F5/2", "B5/3! G#5/3 D5/2! r/8", "r/8 G#5/8", "E5/6! F5/2 E5/8", "r/8 A5/4! F5/4", "G#5/6! r/10", "r/8 B4/4 E5/2 F5/2"),
}
CONTRA = {      # la otra sangre, la que era tuya
    "La marea roja": ("", "r/8 F4/4 A4/4", "", "r/8 E4/4 B4/4", "", "r/8 D5/4 A4/4", "", "r/8 E4/2 G#4/2 B4/4"), "El enjambre": ("r/12 F5/1! A5/1 F5/2", "r/12 E5/1! G#5/1 E5/2", "", "r/12 E5/1! B4/1 G#4/2", "", "", "F4/4! A4/4 C5/4! A4/4", "B4/4! G#4/4 E4/4! r/4"),
    "La marea sube": ("E5/8! G#5/8", "A4/8! C5/8", "B4/8! E5/8", "F5/8! E5/8", "C5/8! E5/8", "D5/8! F5/8", "A4/8! C5/8", "G#4/4! B4/4 E5/4! r/4"),
    "Sangre contra sangre": ("G#4/3! B4/3 E5/2! F5/1 G#5/1 E5/2 B4/4", "C5/3! A4/3 F4/2! E4/1 F4/1 A4/2 C5/4", "D5/3! B4/3 G4/2! A4/1 B4/1 D5/2 G5/4", "C5/3! A4/3 F4/2! A4/1 C5/1 F5/2 A4/4", "B4/3! G#4/3 E4/2! G#4/1 B4/1 E5/2 G#5/4", "A4/3! C5/3 F5/2! E5/1 C5/1 A4/2 F4/4", "D5/3! F5/3 A5/2! F5/1 D5/1 A4/2 D5/4", "B4/2! r/2 E5/2! r/2 G#4/4! r/4"),
    "Cuarenta y ocho horas": ("r/8 A4/8", "E4/8 C5/8", "r/8 D5/8", "A4/8 D5/8", "r/8 C5/8", "F5/8 C5/8", "r/8 B4/8", "G#4/8 B4/4 r/4")}

CUERDA = {
    "Sube la fiebre": ("R! - r r r r r r R! - r r r r r r", "R! - r r r r r r R! - r r 5 r r r", "R! - r R r r 5 r R! - r r r r r r", "R! - r R r r 5 r R! - r 3 r r 5 r", "R! - r R r r 5 r R! - r R r r b2 r", "R! - r R r r 5 r R! - r 5 r r 3 r", "R! - r R r r 5 r 3! - r 3 r r 5 r", "R! r R r 3! r 3 r 5! r 5 r 7 r 7 r"),
    "La marea roja": ("R! - r R - r 5 r R! - r 5 - r b2 r", "R! - r R - r 5 r 3! - r 5 - r 3 r", "R! - r R - r 5 r R! - r 3 - r 5 r", "R! - r 3 - r 5 r R! - r 5 - 7 5 r", "R! - r R - r 5 r R+12! - r 7 - r 5 r", "R! - r R - r 5 r 3! - r 5 - r 3 r", "R! - r R - r 5 r R+12! - r 5 - r 3 r", "R! - r 3 - r 5 r R! r r r r r r r"),
    "El enjambre": ("R! R r R r R R r 5! 5 r 3 r R r r", "R! R r R r R R r 5! 5 r 3 r b2 r r", "R! R r R r R R r 3! 3 r 5 r R+12 r r", "R! R r R r 5 5 r R! r r r r r r r", "R! R r R r R R r 5! 5 r 3 r 5 r r", "R! R r R r R R r 5! 5 r 7 r R+12 r r", "R! r 5 r R+12 r 5 r R! r 3 r 5 r 3 r", "R! r b2 r 3 r 5 r R! r r r r r r r"),
    "Piedra": ("R! - - - R - R - R! - - - r r r r", "r r r r 5 - 7 - R+12! - 7 - 5 - - r", "R! - - - R - R - R! - - - r r r r", "r r r r 5 - 7 - R+12! - 5 - 3 - - r", "R! - - - R - R - R! - - - r r r r", "r r r r 7 - 5 - 3! - b2 - R - - r", "R! - - - 3 - - - 5! - - - 7 - - -", "R! - - - 5 - - - R! - - - r r r r"),
    "Latido torcido": ("R! - R r 5 - r R! - 5 r 3 - R - r", "R! - R r 5 - r R! - 5 r 3 - R - r", "R! - R r 5 - r R! - 5 r 3 - R - r", "R! - R r 5 - r R! - b2 - R - - r r", "R! R r r r 5! 5 r r r r R! R r r r", "R! R r r r 5! 5 r r r r R! R r r r", "R! R r r r 5! 5 r r r r 3! 3 r r r", "R! r r R! r r 5! r r 5! r 7! - r r r"),
    "Cuarenta y ocho horas": ("R! - - r r r r r R - - r r r r r", "R! - - r r r r r 5 - - r r r r r", "R! - - r r r r r R - - r r r 5 r", "R! - - r r r r r 3 - - r 5 - - r", "R! - r R r r r r R - r 5 r r r r", "R! - r R r r 5 r R - r 5 r r 3 r", "R! - r R - r 5 r R! - r R - r 5 r", "R! R r R 3! 3 r 3 5! 5 5 5 r r r r"),
    "La marea sube": ("R! - r R R r 5 r R! - r 5 5 r b2 r", "R! - r R R r 5 r 3! - r 5 5 r 3 r", "R! - r R R r 5 r 7! - r 7 5 r 3 r", "R! - r 3 3 r 5 r R! - r 5 5 7 5 r", "R! - r R R r 5 r R+12! - r 5 5 r 3 r", "R! - r R R r 5 r 3! - r 5 5 r 3 r", "R! - r R R r 5 r R+12! - r 5 5 r 3 r", "R! - r 3 3 r 5 r R! r r r r r r r"),
    "Sangre contra sangre": ("R! r R r 5 r R r R! r 5 r 3 r b2 r", "R! r R r 5 r R r 3! r 5 r 3 r R r", "R! r R r 5 r R r 3! r 5 r R+12 r 5 r", "R! r R r 5 r R r 3! r 5 r R+12 r 5 r", "R! - r R - r 5 r R! - r 5 - r 7 r", "R! - r R - r 5 r 3! - r 5 - r 3 r", "R! - r R - r 5 r 3! - r 5 - r 7 r", "R! r r r 3! r r r 5! r r r r r r r"),
    "Baja la marea": ("R! - r R - r 5 r R! - r r r r r r", "R! - r R - r 5 r r r r r r r r r", "R! - r R - r 5 r R! - r r r r r r", "R! - - - r r r r R - - - r r r r", "R! - r r r r r r R! - r r r r r r", "R! - r r r r r r r r r r r r r r", "R! - r r r r r r R! - r r r r r r", "R! - r r r r 5 r R! - r r 7 r b2 r")}
SUB = {"Sube la fiebre": ("R! - - - - - - - R! - - - - - - -",), "La marea roja": ("R! - - R - - - - R! - - - - - r r",), "El enjambre": ("R! - - - r r r r R - - - r r r r",), "Piedra": ("R! - - - - - - - R! - - - - - - -", "r r r r R - - - R! - - - - - - r"), "Latido torcido": ("R! - - - - - r R! - - - - - - - r",) * 4 + ("R! - - r r R! - - r r r R! - - r r",) * 4, "Cuarenta y ocho horas": ("R! - - - - - - - - - - - - - - -",),
       "La marea sube": ("R! - - R - - R - R! - - R - - R -",), "Sangre contra sangre": ("R! - - - R - - - R! - - - R - - -",), "Baja la marea": ("R! - - - - - - - - - - - r r r r",)}
COAGULO = {      # la masa que se arrastra: el riff del jefe, con o sin melodía encima
    "La marea roja": ("R! - r R - r R! r r r 5 - r 5 - r", "R! - r R - r R! r r r 3 - r 5 - r", "R! - r R - r R! r r r 5 - r 7 - r", "R! - r 3 - r R! r R! - r 5 - r r r", "R! - r R - r R! r r r 7 - r 5 - r", "R! - r R - r R! r r r 3 - r 5 - r", "R! - r R - r R! r r r 5 - r 3 - r", "R! - r b2 - r R! r R! - - - r r r r"),
    "El enjambre": en("1256", ("r r r r r r r r r r r r R! - R! -", "r r r r r r r r r r r r R! - b2! -")), "Piedra": ("R! - - - R! - b2 - R! - - - - - - -", "R - - - 5! - 7 - R+12! - 7 - 5 - b2 -", "R! - - - R! - 3 - R! - - - - - - -", "R - - - 5! - 7 - R+12! - 5 - 3 - R -", "R! - - - R! - b2 - 3! - - - - - - -", "R - - - 7! - 5 - 3! - b2 - R - - -", "R! - - - 3! - - - 5! - - - 7! - - -", "R! - - - 5! - b2 - R! - - - r r r r"),
    "Latido torcido": ("R! - R! - 5 - r R! - 5 - 3 - R - r", "R! - R! - 5 - r R! - 5 - 3 - R - r", "R! - R! - 5 - r R! - 5 - 3 - R - r", "R! - R! - 5 - r R! - b2 - R - - r r", "R! - - r r 5! - - r r r R! - - r r", "R! - - r r 5! - - r r r R! - - r r", "R! - - r r 5! - - r r r 3! - - r r", "R! - r R! - r 5! - r 5! - 7! - r r r"),
    "Cuarenta y ocho horas": en("5678", ("R! - - - - - - - - - - - - - - -", "R! - - - - - - - 5 - - - - - - -", "R! - - - R - - - R! - - - R - - -", "R! - R - 3! - 3 - 5! - 5 - r r r r")),
    "La marea sube": ("R! - R! r r r R! - r r 5! - 5! r r r", "R! - R! r r r R! - r r 3! - 5! r r r", "R! - R! r r r R! - r r 7! - 5! r r r", "R! - 3! r r r R! - R! - 5! - 7! r r r", "R! - R! r r r R! - r r 7! - 5! r r r", "R! - R! r r r R! - r r 3! - 5! r r r", "R! - R! r r r R! - r r 5! - 3! r r r", "R! - 3! - 5! - 7! - R! - - - r r r r"),
    "Sangre contra sangre": en("1234678", ("R! - - r R! - - r 5! - - r 3! - b2 r", "R! - - r R! - - r 3! - - r 5! - 3 r", "R! - - r R! - - r 3! - - r 5! - 7 r", "R! - - r R! - - r 3! - - r 5! - 3 r", "", "R! - r R! - r R! - 3! - r 5! - r 3! -", "R! - r R! - r R! - 3! - r 5! - r 7! -", "R! - - - 3! - - - 5! - - - r r r r"))}

REPARTO = {      # a quién le toca bailar
    "La marea roja": {"taikos": "245678", "palmas": "13567", "parches": "1235678"}, "El enjambre": {"taikos graves": "134678", "parches": "245678", "sonajero": "1357"}, "Piedra": {"parches": "2468", "huesos": "37"}, "Latido torcido": {"parches": "3478", "sonajero": "1256"},
    "La marea sube": {"palmas": "2467", "huesos": "1358", "parches": "1235678"}, "Sangre contra sangre": {"taikos": "1234678", "palmas": "1357", "parches": "23568", "sonajero": "1246"},
}

JEFE = Mundo(
    nombre="Circulatorio_Jefe", base="", bpm=140, tonica=4, escala=frozenset(ESCALA), titulo="La marea roja",
    idea="una danza de guerra en tres, tres y dos: la sangre se vuelve contra uno", forma=FORMA, tema=TEMA,
    protagonistas=(
        Frase("chirimía", "chirimía", vm.viento("chirimia", 0.88, 2), tema("Sube la fiebre", "La marea roja", "Latido torcido", "La marea sube", "Baja la marea"), tema=True),
        Voz("enjambre", "hilo de fibrina", lambda nt, d, v: ic.fibrina(nt.midi, d, v, nt.i % 4), tema("El enjambre"), vel=0.90, puerta=0.95, tema=True),
        Voz("piedra", "herreros", lambda nt, d, v: ic.herreros(nt.midi, max(d, 0.2), v, "a" if v > 0.95 else "o", nt.i % 3), octavas(tema("Piedra"), -12), vel=0.88, puerta=0.95, tema=True),
        Frase("flauta de la fiebre", "flauta de hueso", vm.viento("hueso", 0.88, 1), octavas(tema("Cuarenta y ocho horas"), 12), tema=True),
        Voz("coro de sangre", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "a", nt.i % 3, 0.04, None, 0.35, 7), octavas(tema("Sangre contra sangre"), -12), vel=0.90, puerta=0.97, tema=True),
        Frase("chirimía de arriba", "chirimía", vm.viento("chirimia", 0.84, 1), tema("Sangre contra sangre")),
        Voz("coro que dobla", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "a", nt.i % 3, 0.04, None, 0.2, 5), octavas(tema("La marea sube"), -12), vel=0.80, puerta=0.95),
        Voz("hilo que corta", "hilo de fibrina", lambda nt, d, v: ic.fibrina(nt.midi, d, v, nt.i % 4), segunda(tema("La marea roja", "Latido torcido"), 3), vel=0.76, puerta=0.9),
        Frase("cuerno contrario", "cuerno", vm.viento("cuerno", 0.88, 2), escrito(CONTRA, -1)),
        Voz("guembri", "guembri", lambda nt, d, v: ic.guembri(nt.midi, max(d, 0.14), v, nt.i % 4, 0.8), relativa(CUERDA, 28, ESCALA), vel=0.88, humano=4.0),
        Linea("sub", "sub", lambda c: sint_sub, relativa(SUB, 28, ESCALA), puerta=0.92),
    ),
    secundarios=(
        Acordes("coro", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "a" if nt.seccion in ("La marea sube", "Sangre contra sangre") else "o", nt.voz, 0.10, None, 0.0, 4), {
            "Sube la fiebre": figura("", "*---------------", "", "*---------------", "*-------*-------", "*-------*-------", "*---*---*---*---", "*---*---*---....", v=0.52), "La marea roja": figura("*--*--*-*-------", "*--*--*-*--*--*-", v=0.56), "El enjambre": figura("*-......*-......", "*-......*-..*-..", v=0.56), "Piedra": None, "Latido torcido": figura(*(("*---...*-----...",) * 4 + ("*--..*---..*--..",) * 4), v=0.56), "Cuarenta y ocho horas": None, "La marea sube": figura("*--*--*-*--*--*-", "*--*--*-*---*-*-", v=0.60), "Sangre contra sangre": figura("*---*---*---*---", v=0.60), "Baja la marea": figura("*--*--*-........", "*---------------", v=0.50)}, entre=(47, 66), n=4, vel=0.58, abre=0.35, cola=0.08),
        Voz("rezo en tres", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, ("e", "a", "o", "e", "a", "o")[nt.i % 6], nt.i % 3, 0.012, None, 0.3, 4, 3.0), MAREA.en({"La marea roja": (1, 3, 5, 7), "El enjambre": (0, 2, 4, 6), "Sube la fiebre": (4, 5, 6, 7), "La marea sube": (0, 2, 4, 6), "Baja la marea": (0, 2)}, 40), vel=0.80, puerta=0.62),
        Acordes("telaraña", "hilo de fibrina", lambda nt, d, v: ic.fibrina(nt.midi, d, v, nt.i % 4), {"Sube la fiebre": figura("0..1..2.0..1..2.", "2..1..0.2..1..3.", v=0.46), "La marea roja": en("2468", figura("..01..12..23..12", "..32..21..10..21", v=0.5)), "Piedra": figura("........0.1.2.3.", "0.1.2.3.........", v=0.46), "Cuarenta y ocho horas": figura("0.....1.....2...", "..3.....2.....1.", v=0.40), "La marea sube": figura("0123.123.012.321", "3210.210.321.012", v=0.52), "Sangre contra sangre": en("1357", figura("0.12.12.0.23.23.", v=0.52)), "Latido torcido": en("5678", figura("...01...12...23.", v=0.5)), "Baja la marea": figura("........0..1..2.", "", v=0.42)}, entre=(64, 83), n=4, abre=0.6),
        Voz("campana", "campana de bronce", lambda nt, d, v: ic.campana_bronce(nt.midi, v, nt.i % 4, 3.2), relativa({"Piedra": lambda i: [(0, 16, "R!")] if i % 2 == 0 else [], "Cuarenta y ocho horas": lambda i: [(0, 16, "R!")] if i % 2 == 0 else [(8, 8, "5")], "Sangre contra sangre": lambda i: [(0, 8, "R!"), (8, 8, "5")] if i % 2 == 0 else [(0, 16, "3!")], "Sube la fiebre": lambda i: [(0, 16, "R!")] if i % 2 == 0 else [], "Baja la marea": lambda i: [(0, 16, "R!")] if i % 2 == 0 else []}, 52, ESCALA), vel=0.80, puerta=1.0),
        Linea("coágulo", "trombo", lambda c: ic.sint_trombo(130.0, 1500.0, 3.4), relativa(COAGULO, 40, ESCALA), puerta=0.90),
        Voz("gritos", "herreros", lambda nt, d, v: ic.herreros(nt.midi, 0.18, v, ("o", "a", "e")[nt.i % 3], nt.i % 3), relativa({"La marea roja": lambda i: [(14, 2, "R+12!")] if i % 2 else [(3, 1, "R+12"), (6, 2, "R+12!")], "El enjambre": lambda i: [(12, 2, "5!"), (14, 2, "R+12!")] if i % 2 == 0 else [], "Latido torcido": lambda i: [(0, 2, "R+12!"), (7, 2, "5!")] if i < 4 else [(0, 1, "R+12!"), (5, 1, "R+12!"), (11, 1, "R+12!")], "La marea sube": lambda i: [(6, 2, "R+12!"), (14, 2, "5!")], "Sangre contra sangre": lambda i: [(4, 2, "R+12!"), (12, 2, "R+12!")] if i % 2 else []}, 38, ESCALA), vel=0.92),
        Frase("cuernos graves", "cuerno", vm.viento("cuerno", 0.94, 3), relativa({"Piedra": lambda i: [(0, 8, "R!"), (8, 8, "b2")] if i in (0, 4) else [(8, 8, "R!")] if i in (2, 6) else [], "La marea sube": lambda i: [(8, 8, "R!")] if i in (1, 5) else [], "Sangre contra sangre": lambda i: [(0, 6, "R!"), (6, 10, "5")] if i in (0, 2, 4) else [], "Cuarenta y ocho horas": lambda i: [(0, 16, "R!")] if i in (4, 6) else []}, 40, ESCALA)),
    ),
    percusion=arregla((
        Golpes("taikos graves", "taiko", lambda v, k: ic.taiko(29, v, k % 6), {
            "Sube la fiebre": gol("0000 1000 1000 1010 1010 1010 1111 1111"), "La marea roja": ("X..X..X.X..X..X.", "X..X..X.X..X.xX.", "X..X..X.X..X..X.", "X..X..X.X.X.X...", "X..X..X.X..X..X.", "X..X..X.X..X.xX.", "X..X..X.X..X..X.", "X..X..X.X......."), "El enjambre": gol("1010 1010 1011 1000 1010 1010 1111 1000"), "Piedra": gol("1010 0010 1010 0010 1010 0010 1111 1010"), "Latido torcido": ("X...X..X...X....",) * 3 + ("X...X..X.X......",) + ("X....X.....X....",) * 3 + ("X..X..X..X.X....",), "Cuarenta y ocho horas": gol("1000 1000 1000 1010 1010 1010 1111 hhh0"),
            "La marea sube": ("X..X..X.X..X..X.", "X..X..X.X..X.XX.", "X..X..X.X..X..X.", "X..X..X.X.X.X.X.", "X..X..X.X..X..X.", "X..X..X.X..X.XX.", "X..X..X.X..X..X.", "X.X.X.X.X......."), "Sangre contra sangre": ("X...X...X...X...", "X...X...X...X.X.", "X...X...X...X...", "X...X...X...X.X.", "X..X..X.X..X..X.", "X..X..X.X..X..X.", "X..X..X.X..X.XX.", "X...X...X......."), "Baja la marea": ("X..x..x.X.......", "X..x..x.........", "X..x..x.X.......", "X.......X.......", "X.......X.......", "X...............", "X.......X.......", "X.....x.X...x.x.")}, bombo=True),
        Golpes("taikos", "taiko", lambda v, k: ic.taiko((36, 41, 38)[k % 3], v, k % 6), {"Sube la fiebre": gol("0000 0000 0000 000a 000a 0a0a 0a0a KKKK"), "La marea roja": ("..x..x.x..x..x.x", "..x..x.x..x.xx.x", "..x..x.x..x..x.x", "..x..x.x.x.x.xXX", "..x..x.x..x..x.x", "..x.xx.x..x.xx.x", "..x..x.x..x..x.x", "..x..x.x..XXXXXX"), "El enjambre": gol("Kaaa Kaaa KaKa K0MM Kaaa Kaaa KKKK K0ii"), "Piedra": gol("0004 00a7 0004 00a7 0004 00a7 0a0a aai7"), "Latido torcido": ("..x...X..x...x.x",) * 3 + ("..x...X..x..XXXX",) + ("..x....x.....x..",) * 3 + (".xX.xX.xX.xXXXXX",), "La marea sube": ("x.Xx.Xx.x.Xx.Xx.", "x.Xx.Xx.x.XxXXx.", "x.Xx.Xx.x.Xx.Xx.", "x.Xx.Xx.XXx.XXx.", "x.Xx.Xx.x.Xx.Xx.", "x.Xx.Xx.x.XxXXx.", "x.Xx.Xx.x.Xx.Xx.", "XxXxXxXxX......."), "Sangre contra sangre": gol("0G0G 0G0i 0G0G 0Gii 0c0c 0c0i cccc KKi0"), "Cuarenta y ocho horas": gol("0000 0000 0000 0007 000a 0a0a a7a7 KKK0")}, zigzag=0.4, humano=4.0),
        Golpes("parches", "tambor", lambda v, k: ic.taiko((50, 55, 53)[k % 3], v * 0.92, k % 6), {"La marea roja": ("o.xo.xo.o.xo.xo.",), "El enjambre": gol("yyyy yxyy yyxy yyy0 yyyy yxyy xxxx x000"), "Piedra": gol("000a 0007 000a 0077 000a 0007 0a0a 7700"), "Latido torcido": ("x.xx.x.x.xx.x.x.",) * 4 + ("x.x..x.xx..x.x..",) * 4, "La marea sube": gol("yxyx xyxy yxyx xxxx yxyx xyxy yxyx 7000"), "Sangre contra sangre": gol("RqRq qRqR RqRq xxxx yxyx xyxy xxxx 7000")}, zigzag=0.5, humano=5.0),
        Golpes("palmas", "palmas", lambda v, k: palmada(k % 4) * v, {"La marea roja": ("...x..x....x..x.",), "La marea sube": ("...X..X....X..X.",), "Sangre contra sangre": gol("0101 0101 0101 0102 0101 0101 0101 0000"), "El enjambre": gol("0001 0001 0001 0000 0001 0001 0000 0000")}, pan=0.2, humano=6.0),
        Golpes("huesos", "huesos", lambda v, k: ic.huesos(v, k % 8), {"La marea roja": ("x.xx.xx.x.xx.xx.",), "Piedra": gol("000k 0k0k 000k 0kkk 000k 0k0k 0k0k kkkk"), "La marea sube": ("xxxx.xxxxx.xxxx.",), "Sube la fiebre": gol("0000 000k 000k 0k0k k0k0 k0kk kkkk 7777")}, pan=-0.35, zigzag=0.3, humano=4.0),
        Golpes("sonajero", "sonajero", lambda v, k: ic.sonajero(v, k % 8), {"El enjambre": gol("aaaa aaaa aaaa aaa0 aaaa aaaa 7777 7000"), "La marea roja": gol("9999 9999 9999 9990 9999 9999 9999 9900"), "Latido torcido": ("x.x.x..x.x.x.x..",) * 4 + ("x.x..x.x...x.x..",) * 4, "Sangre contra sangre": gol("aaaa aaaa aaaa aa00 aaaa aaaa 7777 7000"), "Cuarenta y ocho horas": gol("9000 9000 9090 9090 9999 9999 aaaa 7770"), "Baja la marea": gol("9990 9000 9900 0000 9000 0000 0900 0090")}, pan=0.35),
        Golpes("pilón", "martillo pilón", lambda v, k: ic.martillo_pilon(v, k % 6), {"Piedra": gol("1000 0000 1000 0000 1000 0000 1010 1000"), "La marea sube": gol("1000 0000 1000 0000 1000 0000 1000 0000"), "Sangre contra sangre": gol("1000 0010 1000 0010 1000 0000 1000 1010")}),
        Golpes("platos", "platillo", lambda v, k: im.plato_banda("golpe", v, k % 4), {**{(s, 0): "X..............." for s in ("La marea roja", "El enjambre", "Piedra", "Latido torcido", "La marea sube", "Sangre contra sangre")}, ("La marea sube", 4): "X...............", ("Sangre contra sangre", 4): "X..............."}, pan=-0.1),
    ), REPARTO),
    motivo=MAREA,
    registro={"chirimía": (62, 94), "hilo de fibrina": (52, 96), "herreros": (38, 76), "flauta de hueso": (68, 97), "coro ritual": (38, 82), "cuerno": (40, 76), "guembri": (28, 62), "sub": (28, 50), "campana de bronce": (50, 72), "trombo": (38, 66)},
    ambiente=(
        fondo("torrente", "torrente", lambda c: ic.torrente(c.p.n, 1, 144, 4, 0.55), 0.4),
        Golpes("latido", "latido", lambda v, k: ic.latido(v, 0 if v > 0.8 else 1), {"Sube la fiebre": ("X..x............", "X..x............", "X..x....X..x....", "X..x....X..x...."), "Latido torcido": ("X..x...X..x.....",) * 4 + ("X..x.X..x..X..x.",) * 4, "Cuarenta y ocho horas": ("X..x............", "X..x............", "X..x....X..x....", "X..x....X..x....", "X..x....X..x....", "X.x.X.x.X.x.X.x.", "X.x.X.x.X.x.X.x.", "XxXxXxXxXxXx...."), "Baja la marea": ("X..x....X..x....", "X..x............")}),
        sucesos("lo que viene por el tubo", "lejos", *((s, cc, p, (lambda k=k: ic.embolo(0.8, k)), 0.6, pan) for k, (s, cc, p, pan) in enumerate((("Sube la fiebre", 1, 0, 0.7), ("Sube la fiebre", 3, 0, -0.7), ("Piedra", 1, 0, 0.6), ("Piedra", 3, 0, -0.6), ("Piedra", 5, 0, 0.6), ("Cuarenta y ocho horas", 1, 8, -0.6), ("Cuarenta y ocho horas", 3, 8, 0.6), ("Baja la marea", 3, 0, -0.7), ("Baja la marea", 5, 8, 0.7)))),
                *((s, cc, 0, (lambda k=k: ic.murmullo(3.2, 0.8, k + 20)), 0.6, pan) for k, (s, cc, pan) in enumerate((("Cuarenta y ocho horas", 0, 0.7), ("Cuarenta y ocho horas", 2, -0.7), ("Cuarenta y ocho horas", 4, 0.5), ("Sube la fiebre", 0, -0.6), ("Baja la marea", 4, 0.6))))),
    ),
    climax=(
        llega("La marea roja", None, golpe=lambda: [hondo(28, 1.6, 1, 0.48), (im.lamina(0.9, 1, 1.6), 0.18)], redoble=lambda v, k: ic.taiko((36, 41, 38)[k % 3], v, k % 6), patron=("....x.x.xxxxxxxx",), gr=0.45),
        llega("El enjambre", None, golpe=lambda: [hondo(29, 1.0, 2, 0.4), (ic.fibrina(65, 0.6, 1.0, 1), 0.25)]),
        llega("Piedra", None, golpe=lambda: [hondo(28, 2.0, 3, 0.55), (ic.martillo_pilon(1.0, 1), 0.4), (im.lamina(0.9, 2, 1.8), 0.18)]),
        llega("Latido torcido", lambda s: al_reves(im.lamina(0.9, 3, 1.6), s), 8.0, 0.3, golpe=lambda: [hondo(33, 1.2, 4, 0.42)]),
        llega("Cuarenta y ocho horas", None, golpe=lambda: [hondo(33, 2.6, 5, 0.5), (ic.campana_bronce(45, 1.0, 1, 4.0), 0.35)]),
        llega("La marea sube", lambda s: al_reves(ic.coro_ritual(64, 1.4, 1.0, "a", 1), s), 10.0, 0.4, golpe=lambda: [hondo(28, 1.8, 6, 0.55), (im.lamina(1.0, 1, 1.8), 0.22), (ic.martillo_pilon(1.0, 2), 0.35)], redoble=lambda v, k: ic.taiko((36, 41, 38)[k % 3], v, k % 6), patron=("....xxxxxxxxxxxx",), gr=0.45),
        llega("Sangre contra sangre", None, golpe=lambda: [hondo(28, 1.8, 7, 0.52), (ic.herreros(40, 0.7, 1.0, "a", 2), 0.35), (im.lamina(1.0, 3, 1.8), 0.2)]),
        llega("Baja la marea", None, golpe=lambda: [hondo(28, 2.2, 8, 0.42), (ic.embolo(1.0, 5), 0.3)]),
        llega("Sube la fiebre", lambda s: al_reves(ic.campana_bronce(52, 0.9, 2, 3.6), s), 12.0, 0.25),
    ),
    mesa={
        "chirimía": canal(M, 0.0, None, hueco=(380, 11000), eq=((1100, -1.0, 0.9), (3000, 0.5, 0.9)), sala=-12, eco=-20, tema=True), "enjambre": canal(M, 0.0, None, hueco=(280, 10500), sala=-14, eco=-20, tema=True), "piedra": canal(M, 0.0, "coro", hueco=(110, 8500), eq=((550, 1.5, 0.8), (2400, 3.0, 0.8)), ancho=1.1, sala=-11, cede=0, tema=True), "flauta de la fiebre": canal(M, 0.0, "flauta", hueco=(420, 12000), sala=-7, eco=-14, tema=True),
        "coro de sangre": canal(M, 0.0, "coro", hueco=(150, 9000), eq=((900, 1.0, 0.8), (2700, 3.0, 0.8)), ancho=1.1, sala=-10, cede=0, tema=True), "chirimía de arriba": canal(M, -6.0, None, hueco=(700, 11000), pan=0.3, sala=-10, eco=-18), "coro que dobla": canal(M, -4.0, "coro", hueco=(150, 7000), cede=2), "hilo que corta": canal(M, -6.0, None, hueco=(250, 9000), pan=-0.35, sala=-14, cede=3), "cuerno contrario": canal(M, -4.0, "cuerno", pan=-0.35, cede=3),
        "guembri": canal(B, 0.0, None, hueco=(46, 4800), eq=((85, 1.5, 0.9), (330, -2.0, 0.8), (1500, 2.0, 0.8)), ancho=0.0, sala=-24, bombeo=0.25, cede=4), "sub": canal(B, -4.0, "sub", hueco=(28, 85)),
        "coro": canal(R, -5.0, "coro"), "rezo en tres": canal(R, -5.0, "coro", hueco=(200, 7000), ancho=1.2, sala=-12), "telaraña": canal(R, -6.0, "arpegio", hueco=(350, 12000), eco=-16), "campana": canal(R, -5.0, None, hueco=(150, 9000), eq=((500, -1.5, 0.8),), sala=-7, cede=4, pico=15),
        "taikos graves": canal(P, 1.0, "bombo", hueco=(34, 5000), sala=-16), "taikos": canal(P, 0.0, "tambor", hueco=(60, 8000), sala=-14), "parches": canal(P, -4.0, "tambor", hueco=(120, 9500)), "palmas": canal(P, -5.0, "madera", hueco=(500, 11000), sala=-12), "huesos": canal(P, -6.0, "madera", hueco=(600, 13000)), "sonajero": canal(P, -8.5, "agudos", hueco=(2000, 14500), sala=-18), "pilón": canal(P, -2.0, None, hueco=(38, 9000), eq=((280, -2.0, 0.8),), ancho=0.4, sala=-14, cede=2, pico=15), "platos": canal(P, -5.0, "platos", hueco=(800, 14000)),
        "coágulo": canal(C, 0.5, None, hueco=(75, 5200), eq=((140, 1.5, 0.9), (480, -2.0, 0.8), (2000, 1.5, 0.8)), ancho=0.6, sala=-24, bombeo=0.3, cede=4), "gritos": canal(C, -2.5, "coro", hueco=(150, 8500), sala=-11, cede=2, pico=15), "cuernos graves": canal(C, -2.0, "cuerno", hueco=(80, 5500), cede=3), "llegadas": canal(C, 0.0, "llegadas"),
        "torrente": canal(A, -9.0, None, hueco=(60, 7000), ancho=1.3, sala=-20, cede=4), "latido": canal(A, -8.0, None, hueco=(34, 1200), ancho=0.0, sala=-20, cede=0), "lejos": canal(A, -6.0, None, hueco=(60, 6000), sala=-7, cede=2),
    },
    cortes={("La marea roja", 3): "##############..", ("La marea roja", 7): "############....", ("El enjambre", 3): "############....", ("El enjambre", 7): "############....", ("Piedra", 1): "###.############", ("Latido torcido", 4): "###..###...###..", ("Latido torcido", 6): "###..###...###..", ("La marea sube", 7): "############....", ("Sangre contra sangre", 3): "##############..", ("Sangre contra sangre", 7): "###.###.####...."},
    espacio=Espacio(salas={A: (3.4, 5000), R: (2.2, 6500), M: (1.8, 7500), B: (0.4, 1500), P: (1.2, 8000), C: (1.2, 7000)}, resonancias=((164, 0.6, 2), (330, 0.5, 2)), eco=3, bombeo=0.08, antes=0.020),
)
