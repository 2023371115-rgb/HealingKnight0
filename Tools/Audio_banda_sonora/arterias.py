"""
ARTERIAS Y VENAS: LA PERSECUCIÓN DEL DRAGÓN (124 BPM, La menor, con los tambores al doble). 72 compases, 2 min 19 s.

La idea es un aletazo: la melodía salta una octava de golpe y luego planea, perdiendo altura a saltos. Debajo, un galope que no se detiene.
Se despega, se cruza el reino, llega la tormenta, aparece la bestia (enorme, a la mitad de velocidad) y, al fondo, la capital.
"""
import instrumentos_circulatorio as ic
import instrumentos_mundos as im
import instrumentos_respiratorio as ir
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Voz, escrito, relativa, segunda, tema
from generar_musica_adaptativa import bajo_saturado, sint_sub
from mesa_mundos import Espacio
from taller import al_reves, arregla, callan, canal, en, figura, fondo, gol, hondo, llega, octavas, sucesos

ESCALA = {9, 11, 0, 2, 4, 5, 7}
ALETAZO = Motivo((0, 3, 8, 11, 12, 14), (3, 5, 3, 1, 2, 2), "R! R+12! 7 4 5 3")

FORMA = (
    Seccion("Despegue", "Intro", 8, "Am Am F G Am Am Dm E", fuerza=(0.72, 0.90)),
    Seccion("El vuelo", "A", 8, "Am Dm,E Am F,Am Am F G E", fuerza=(0.90, 0.95)),
    Seccion("Sobre el reino", "A", 8, "F C Dm Am F G Am E", fuerza=(0.88, 0.94)),
    Seccion("La tormenta", "B", 8, "Am Bb Am Bb Dm Eb E E", fuerza=(0.90, 1.0)),
    Seccion("La bestia", "B", 8, "Am F Am F Dm Bb E E", fuerza=(0.86, 0.96), pausa=(7, 12, 16)),
    Seccion("En picada", "A", 8, "Am G F E Am G F E", fuerza=(0.94, 0.98)),
    Seccion("La persecución", "Clímax", 8, "Am F C G Am F Dm E", fuerza=(1.0,)),
    Seccion("La capital", "Clímax", 8, "F G Am C F G E E", fuerza=(1.0,)),
    Seccion("Perderla de vista", "Resolución", 8, "Am Dm Am E Am F E E", fuerza=(0.84, 0.72)),
)

TEMA = {
    "Despegue": ("", "r/8 A4/3! E5/5", "r/8 F4/3! C5/5", "r/8 G4/3! D5/5", "A4/3! E5/5! C5/4 A4/4", "r/8 C5/3! A5/5!", "F5/6! E5/2 D5/8", "B4/4! E5/4 G#5/4! r/4"),
    "El vuelo": (
        "A4/3! A5/5! G5/3 D5/1 E5/2 C5/2", "D5/6! F5/2 E5/4 B4/4", "A4/3! C6/5! B5/2 G5/2 A5/2 E5/2", "F5/4 G5/4 A5/8!",
        "A4/3! A5/5! G5/2 A5/2 C6/2 A5/2", "C6/6! A5/2 F5/4 C5/4", "D5/3! B5/5! A5/2 G5/2 D5/2 B4/2", "G#4/4 B4/4 E5/4! r/4"),
    "Sobre el reino": ("A5/6! C6/2 F5/8", "G5/6! C6/2 E6/8!", "F6/4! E6/2 D6/2 A5/8", "C6/6! B5/2 A5/4 E5/4", "A5/6! C6/2 F6/8!", "D6/6! B5/2 G5/8", "A5/4! C6/4 E6/4! C6/4", "B5/6! G#5/2 E5/4 r/4"),
    "La tormenta": (
        "E5/2! A5/2 C6/2 A5/2 E5/2! C5/2 A4/4", "F5/2! Bb5/2 D6/2 Bb5/2 F5/2! D5/2 Bb4/4", "A5/2! C6/2 E6/2 C6/2 A5/2! E5/2 C5/4", "Bb5/2! D6/2 F6/2 D6/2 Bb5/2! F5/2 D5/4",
        "A5/1! D6/1 F6/1 D6/1 A5/1! D6/1 F6/1 D6/1 A5/2! F5/2 D5/4", "Bb5/1! Eb6/1 G6/1 Eb6/1 Bb5/1! Eb6/1 G6/1 Eb6/1 Bb5/2! G5/2 Eb5/4", "B5/1! E6/1 G#6/1 E6/1 B5/1! E6/1 G#6/1 E6/1 B5/2! G#5/2 E5/2 D5/2", "E5/2! G#5/2 B5/2 D6/2 E6/4! r/4"),
    "La bestia": ("A4/6! B4/2 C5/8!", "C5/6! A4/2 F4/8", "A4/6! C5/2 E5/8!", "F5/6! E5/2 C5/8", "D5/6! F5/2 A5/8!", "Bb5/8! F5/4 D5/4", "E5/6! F5/2 G#5/8", "B5/4! G#5/4 E5/4 r/4"),
    "En picada": (
        "E6/1! D6/1 C6/1 B5/1 A5/2! C6/2 E5/4! A5/4", "D6/1! C6/1 B5/1 A5/1 G5/2! B5/2 D5/4! G5/4", "C6/1! B5/1 A5/1 G5/1 F5/2! A5/2 C5/4! F5/4", "B5/1! A5/1 G#5/1 F5/1 E5/2! G#5/2 B4/4! E5/4",
        "C6/2! E6/2 A5/4 E6/2! C6/2 A5/4", "B5/2! D6/2 G5/4 D6/2! B5/2 G5/4", "A5/2! C6/2 F5/4 C6/2! A5/2 F5/4", "G#5/2! B5/2 E6/8! r/4"),
    "La persecución": (
        "A5/3! E6/5! C6/3 A5/1 B5/2 C6/2", "F5/3! C6/5! A5/3 F5/1 G5/2 A5/2", "G5/3! E6/5! C6/3 G5/1 C6/2 D6/2", "B5/3! G6/5! D6/3 B5/1 D6/4",
        "E6/6! F6/2 E6/4 C6/4", "C6/6! A5/2 F6/8!", "D6/3! F6/5! A6/4! F6/4", "G#6/6! E6/2 B5/4! r/4"),
    "La capital": ("C6/6! A5/2 F6/8!", "B5/6! D6/2 G6/8!", "E6/4! C6/4 A6/6! G6/2", "G6/8! E6/8", "F6/6! E6/2 C6/4 A5/4", "D6/6! B5/2 G6/4! D6/4", "E6/4! B5/4 G#5/4! B5/4", "E6/2! r/2 E6/2! r/2 G#6/4! r/4"),
    "Perderla de vista": ("A4/3! A5/5! G5/4 E5/4", "D5/6! F5/2 A5/8", "A4/3! C6/5! B5/2 A5/2 E5/4", "G#5/8! B4/8", "r/8 A4/3! A5/5", "F5/8! C5/8", "r/8 B4/3! E5/5", "D5/4 B4/4 G#4/4 r/4"),
}
OTRO = {      # el otro jinete
    "El vuelo": ("r/8 E5/8", "A4/8 G#4/8", "r/8 E5/4 C5/4", "A4/8 C5/8", "r/8 E5/4 C5/4", "F4/8! A4/8", "r/8 G4/4 B4/4", "B4/8 r/8"), "Sobre el reino": ("F4/8! A4/8", "E4/8! G4/8", "D5/8! F4/8", "E4/8! C5/8", "C5/8! A4/8", "B4/8! D5/8", "C5/8! E5/8", "G#4/8! B4/4 r/4"),
    "La persecución": ("C5/8! E5/8", "A4/8! C5/8", "E5/8! G5/8", "D5/8! B4/8", "A4/3! A5/5! G5/4 E5/4", "F4/3! F5/5! E5/4 C5/4", "A4/3! D5/5! F5/4 A5/4", "B4/8! E5/4 r/4"),
    "La capital": ("F4/2! F4/1 F4/1 A4/4! C5/8", "G4/2! G4/1 G4/1 B4/4! D5/8", "A4/2! A4/1 A4/1 C5/4! E5/8", "G4/2! G4/1 G4/1 C5/4! E5/8", "A4/2! A4/1 A4/1 C5/4! F5/8", "B4/2! B4/1 B4/1 D5/4! G5/8", "G#4/2! G#4/1 G#4/1 B4/4! E5/8", "B4/2! r/2 B4/2! r/2 E5/4! r/4"),
    "En picada": ("A4/4! E4/4 A4/4! C5/4", "G4/4! D4/4 G4/4! B4/4", "F4/4! C5/4 A4/4! F4/4", "E4/4! B4/4 G#4/4! E4/4", "A4/8! E5/8", "G4/8! D5/8", "F4/8! C5/8", "B4/12! r/4")}

GALOPE = {      # las cuerdas, al galope: una corchea y dos semicorcheas, y nunca en el mismo sitio
    "Despegue": en("5678", figura("0.000.000.110.11", "0.000.110.220.11", "0.110.110.220.22", "0.002.223.33....", v=0.5)), "El vuelo": figura("0.110.110.220.11", "0.220.111.222.11", "0.110.221.332.21", "0.330.221.11....", v=0.54), "Sobre el reino": figura("0.1.2.1.0.1.2.3.", "0.12.12.0.12.32.", v=0.5), "La tormenta": figura("00.00.0011.11.11", "00.00.0022.22.11", "0011001122332233", "3322332211221100", "0123012301230123", "3210321032103210", "0101121223233232", "0.0.1.1.2.......", v=0.55),
    "La bestia": figura("0.0.0.0.0.0.0.0.", "0.0.0.0.1.1.1.1.", v=0.44), "En picada": figura("3.332.221.110.00", "3.322.211.100.00", v=0.55), "La persecución": figura("0.220.220.330.22", "0.110.220.110.33", "0.221.332.221.11", "0.330.223.331.22", v=0.56), "La capital": figura("0.120.120.120.12", "0.230.230.230.23", "0.120.130.120.13", "0.321.320.321.32", v=0.55), "Perderla de vista": en("1234", figura("0.110.11........", "0.220.11........", v=0.48))}
PULSO = {
    "Despegue": ("", "", "R! r r r r r r r R r r r r r r r", "R! r r r R r r r R r r r R r r r", "R! r R r R r R r R! r R r R r R r", "R! r R r R r R r R! r 5 r 5 r 5 r", "R! r R R r R R r R! r R R r R R r", "R! R R R 3! 3 3 3 5! 5 5 5 r r r r"),
    "El vuelo": ("R! r R R R r R R R! r R R 5 r 5 5", "R! r R R R r R R R! r R R R r 5 5", "R! r R R R r 7 7 R! r R R 5 r 7 7", "R! r R R 5 r 5 5 R! r R R R r r r", "R! r R R R r R R 7! r 7 7 5 r 5 5", "R! r R R R r 5 5 R! r 3 3 5 r 5 5", "R! r R R R r R R 5! r 5 5 3 r 3 3", "R! r R R 3 r 3 3 5! r 5 5 r r r r"),
    "Sobre el reino": ("R! r r r R r R r R! r r r 5 r 5 r", "R! r r r R r R r 3! r r r 5 r 5 r", "R! r r r R r R r R! r r r 7 r 5 r", "R! r r r R r R r 5! r r r 3 r 2 r", "R! r r r R r R r 5! r r r 3 r 5 r", "R! r r r R r R r 3! r r r 5 r 7 r", "R! r r r R r R r 5! r r r 7 r 5 r", "R! r R r 3 r 3 r 5! r 5 r r r r r"),
    "La tormenta": ("R! R r R R r R R R! r R R r R 5 5", "R! R r R R r R R R! r R R r R 3 3", "R! R r R R r R R 3! r 3 3 r 3 5 5", "R! R r R R r R R 5! r 5 5 r 5 3 3", "R! R R R R! R R R 3! 3 3 3 5! 5 5 5", "R! R R R R! R R R 3! 3 3 3 5! 5 5 5", "R! R R R 3! 3 3 3 5! 5 5 5 7! 7 7 7", "R! r R r 3! r 5 r 7! r r r r r r r"),
    "La bestia": ("R! - - - - - - - R - - - r r R r", "R! - - - - - - - R - - - r r 5 r", "R! - - - - - - - 5 - - - r r 3 r", "R! - - - - - - - R - - - r r 7 r", "R! - - - - - - - 5 - - - 3 - R -", "R! - - - - - - - 3 - - - R - 3 -", "R! - - - R - - - 3! - - - 3 - - -", "R! - - - 5! - - - R+12! - - - r r r r"),
    "En picada": ("R! r R R 5 r 5 5 3! r 3 3 R r R R", "R! r R R 5 r 5 5 3! r 3 3 R r R R", "R! r R R 5 r 5 5 3! r 3 3 R r R R", "R! r R R 5 r 5 5 3! r 3 3 5 r 7 7", "R! R r R R r R r 5! 5 r 5 5 r 5 r", "R! R r R R r R r 5! 5 r 5 5 r 3 r", "R! R r R R r R r 3! 3 r 3 5 r 5 r", "R! r 3 r 5! r 7 r R+12! r r r r r r r"),
    "La persecución": ("R! r R R r R R r R! r R R r 5 5 r", "R! r R R r R R r 3! r 3 3 r 5 5 r", "R! r R R r R R r 5! r 5 5 r 3 3 r", "R! r R R r R R r 3! r 3 3 r 5 7 r", "R! r R R r R R r 7! r 7 7 r 5 5 r", "R! r R R r R R r 5! r 5 5 r 3 3 r", "R! r R R r 3 3 r 5! r 5 5 r 3 R r", "R! r R R 3! r 3 3 5! r 5 5 r r r r"),
    "La capital": ("R! r R R R r R R 5! r 5 5 R r R R", "R! r R R R r R R 5! r 5 5 7 r 5 5", "R! r R R R r R R 7! r 7 7 5 r 5 5", "R! r R R R r R R 3! r 3 3 5 r 5 5", "R! r R R R r R R 3! r 3 3 5 r 5 5", "R! r R R R r R R 5! r 5 5 3 r 5 5", "R! r R R 3 r 3 3 5! r 5 5 7 r 7 7", "R! r r r R! r r r R! r r r r r r r"),
    "Perderla de vista": ("R! r R R R r R R R r r r r r r r", "R! r R R R r r r r r r r r r r r", "R! r R R R r R R R r r r r r r r", "R! - - - - - r r r r r r r r r r", "R! - - - - - r r r r r r r r r r", "R! - - - - - r r 5 - - - r r r r", "R! - - - - - - - r r r r r r r r", "R! - - - - - r r r r r r r r r r")}
SUB = {"Despegue": ("R! - - - - - - - - - - - - - - -",), "El vuelo": ("R! - - - - - r r R - - - - - r r",), "Sobre el reino": ("R! - - - - - - - - - - - - - r r",), "La tormenta": ("R! - - - r r R - - - r r R - - -", "R! - - - - - - - R - - - - - r r"), "La bestia": ("R! - - - - - - - - - - - - - - -",), "En picada": ("R! - - - 5 - - - 3 - - - R - - -", "R! - - - r r r r 5 - - - r r r r"), "La persecución": ("R! - - - - r r r R - - - - r r r",), "La capital": ("R! - - - R - - - 5 - - - R - - -",), "Perderla de vista": ("R! - - - - - - - - - - - r r r r",)}
GARRAS = {      # chelos y contrabajos raspados: lo que viene detrás
    "El vuelo": en("3478", ("r r r r r r r r R! r R r 5! r r r", "r r r r r r r r R! r R r R! r r r")), "La tormenta": ("R! r r R r r R r R! r r 5 r r 5 r", "R! r r R r r R r R! r r 3 r r 3 r", "R! r r R r r R r 3! r r 3 r r 5 r", "R! r r R r r R r 5! r r 3 r r R r", "R! r R r R! r R r 3! r 3 r 5! r 5 r", "R! r R r R! r R r 3! r 3 r 5! r 5 r", "R! r R r 3! r 3 r 5! r 5 r 7! r 7 r", "R! r r r R! r r r R! r r r r r r r"),
    "La bestia": ("R! - r r r r r r R! - r r r r r r", "R! - r r r r r r 5! - r r 3! - r r", "R! - r r r r r r R! - r r r r r r", "R! - r r r r r r 3! - r r 5! - r r", "R! - r r R! - r r 3! - r r R! - r r", "R! - r r R! - r r 5! - r r 3! - r r", "R! - r r R! - r r 3! - r r 5! - r r", "R! - r r 3! - r r R+12! - r r r r r r"),
    "En picada": en("12345678", ("R! r r R! r r 5! r r r r r r r r r", "R! r r R! r r 5! r r r r r r r r r", "R! r r R! r r 5! r r r r r r r r r", "R! r r R! r r 5! r r r 3! r r r r r", "R! r R r r r R r 5! r 5 r r r 5 r", "R! r R r r r R r 5! r 5 r r r 3 r", "R! r R r r r R r 3! r 3 r r r 5 r", "R! r 3 r 5! r 7 r R! r r r r r r r")),
    "La persecución": en("135678", ("R! r r R r r R r r r R! r r r R! r", "R! r r R r r R r 3! r r 3 r r 3 r", "R! r r R r r R r 5! r r 5 r r 3 r", "R! r R r 3! r 3 r 5! r r r r r r r")), "La capital": en("2468", ("R! r r r R! r r r 5! r r r R! r r r", "R! r r r R! r r r 3! r r r 5! r r r", "R! r r r R! r r r 5! r r r 3! r r r", "R! r r r R! r r r R! r r r r r r r"))}

REPARTO = {      # cómo se reparten el galope
    "El vuelo": {"taikos graves": "1235678", "taikos": "24678", "aros": "1357", "platos cerrados": "5678"}, "Sobre el reino": {"taikos graves": "13578", "aros": "2468", "taikos": "3478"}, "La tormenta": {"taikos": "1245678", "aros": "36"},
    "En picada": {"taikos graves": "1234678", "aros": "1357", "platos cerrados": "2468"}, "La persecución": {"taikos": "1234678", "aros": "257", "platos cerrados": "13678"}, "La capital": {"taikos graves": "12345678", "taikos": "2345678", "aros": "146", "platos cerrados": "1256"},
}

ARTERIAS = Mundo(
    nombre="Circulatorio_ArteriasVenas", base="", bpm=124, tonica=9, escala=frozenset(ESCALA), titulo="La persecución del dragón",
    idea="un aletazo de una octava y un planeo, sobre un galope que no se detiene", forma=FORMA, tema=TEMA,
    protagonistas=(
        Frase("cuernos de guerra", "cuerno", vm.viento("cuerno", 0.92, 3), octavas(tema("Despegue", "El vuelo", "En picada"), -12), tema=True),
        Voz("cuerdas", "cuerdas", lambda nt, d, v: ir.cuerdas(nt.midi, d, v, nt.i % 3, 0.09, 0.2, 1.1), tema("Sobre el reino", "Perderla de vista"), vel=0.86, puerta=1.0, tema=True),
        Voz("arcos de tormenta", "cuerdas cortas", lambda nt, d, v: ir.spiccato(nt.midi, v, nt.i % 4, max(0.10, min(d, 0.3))), tema("La tormenta"), vel=0.90, puerta=0.9, tema=True),
        Voz("la bestia", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "o", nt.i % 3, 0.12, "a", 0.5, 7), octavas(tema("La bestia"), -12), vel=0.92, puerta=1.0, tema=True),
        Voz("coro", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "a", nt.i % 3, 0.06, None, 0.0, 7), octavas(tema("La persecución", "La capital"), -12), vel=0.90, puerta=0.99, tema=True),
        Frase("cuernos con el coro", "cuerno", vm.viento("cuerno", 0.92, 3), octavas(tema("La persecución", "La capital"), -12)),
        Voz("cuerdas de arriba", "cuerdas", lambda nt, d, v: ir.cuerdas(nt.midi, d, v, nt.i % 3, 0.07, 0.18, 1.2), tema("La persecución", "La capital", "En picada", "El vuelo"), vel=0.74, puerta=1.0),
        Voz("otro jinete", "cuerdas", lambda nt, d, v: ir.cuerdas(nt.midi, d, v, nt.i % 3, 0.09, 0.2, 0.9), escrito({k: v for k, v in OTRO.items() if k in ("El vuelo", "Sobre el reino", "En picada")}, 0), vel=0.72, puerta=1.0),
        Frase("otro cuerno", "cuerno", vm.viento("cuerno", 0.88, 2), escrito({k: v for k, v in OTRO.items() if k in ("La persecución", "La capital")}, -1)),
        Voz("bajo que galopa", "bajo pulsante", lambda nt, d, v: bajo_saturado(nt.midi, round(max(d, 0.10), 3), 1.3 if v > 0.95 else 0.9, 9.0) * v, relativa(PULSO, 33, ESCALA), vel=0.84, puerta=0.92),
        Linea("sub", "sub", lambda c: sint_sub, relativa(SUB, 28, ESCALA), puerta=0.94),
    ),
    secundarios=(
        Acordes("galope de cuerdas", "cuerdas cortas", lambda nt, d, v: ir.spiccato(nt.midi, v, nt.i % 4, 0.11), GALOPE, entre=(50, 68), n=4, abre=0.45, humano=5.0),
        Acordes("cielo", "cuerdas", lambda nt, d, v: ir.cuerdas(nt.midi, d, v, nt.voz, 0.3, 0.35, 0.7), {"Despegue": figura("*---------------", v=0.5), "El vuelo": figura("*---------------", v=0.5), "Sobre el reino": en("5678", figura("*---------------", v=0.5)), "La bestia": figura("*---------------", "*-------*-------", v=0.52), "La persecución": None, "La capital": None, "Perderla de vista": figura("*---------------", v=0.48)}, entre=(52, 70), n=4, vel=0.58, abre=0.35, cola=0.12),
        Acordes("voces del reino", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "o", nt.voz, 0.22, "a", 0.0, 4), {"Sobre el reino": None, "La capital": figura("*-------*-------", v=0.6), "La tormenta": en("5678", figura("*-------*-------", v=0.56)), "Despegue": en("5678", figura("*---------------", v=0.46))}, entre=(52, 70), n=3, vel=0.54, abre=0.4, cola=0.12),
        Voz("garras", "cuerdas raspadas", lambda nt, d, v: ir.spiccato(nt.midi, v, nt.i % 4, 0.20), relativa(GARRAS, 38, ESCALA), vel=0.92),
        Voz("garras de abajo", "cuerdas raspadas", lambda nt, d, v: ir.spiccato(nt.midi, v, 4 + nt.i % 4, 0.24), octavas(relativa(GARRAS, 38, ESCALA), -12), vel=0.92),
        Frase("llamadas", "cuerno", vm.viento("cuerno", 0.94, 2), relativa({"La tormenta": lambda i: [(8, 3, "R!"), (11, 5, "5!")] if i in (1, 3) else [], "La bestia": lambda i: [(0, 12, "R!")] if i in (0, 2, 4, 6) else [], "La persecución": lambda i: [(8, 3, "R!"), (11, 5, "R+12!")] if i in (3, 7) else [], "En picada": lambda i: [(8, 8, "5!")] if i in (3,) else []}, 45, ESCALA)),
        Golpes("rugidos", "rugido", lambda v, k: ic.rugido(1.9, v, k % 4, 29 + (0, 2, -1)[k % 3]), {("La bestia", 0): "X...............", ("La bestia", 3): "........X.......", ("La bestia", 6): "X...............", ("La tormenta", 7): "........X.......", ("La persecución", 3): "........x.......", ("La capital", 3): "........x.......", ("En picada", 7): "....x..........."}, zigzag=0.4),
        Golpes("llamaradas", "llamarada", lambda v, k: ic.llamarada(1.1, v, k % 6), {("El vuelo", 3): "........X.......", ("En picada", 1): "........X.......", ("En picada", 5): "........X.......", ("La persecución", 1): "........X.......", ("La persecución", 5): "........X.......", ("La capital", 1): "............X...", ("La capital", 5): "............X...", ("La tormenta", 3): "........X......."}),
    ),
    percusion=arregla((
        Golpes("taikos graves", "taiko", lambda v, k: ic.taiko(31, v, k % 6), {
            "Despegue": gol("0000 0000 1000 1000 1010 1010 1110 1111"), "El vuelo": gol("1515 1511 1515 1100 1515 1511 1515 1130"), "Sobre el reino": gol("1010 1010 1010 1011 1010 1010 1010 1111"), "La tormenta": gol("1515 1515 1515 1511 1111 1111 7i7i 1110"), "La bestia": gol("1000 1000 1000 1010 1000 1010 1010 1110"), "En picada": ("X..X..X.........", "X..X..X.........", "X..X..X.........", "X..X..X...X.X...", "X.x.x.x.X.x.x.x.", "X.x.x.x.X.x.x.x.", "X.x.x.x.X.x.x.x.", "X.x.X.x.X......."), "La persecución": gol("1h15 1515 1h15 1511 1h15 1515 1h1h 1110"), "La capital": gol("1212 1211 1212 1211 1212 1211 1h1h 1110"), "Perderla de vista": gol("1010 1000 1010 0000 1000 0000 1000 0000")}, bombo=True),
        Golpes("taikos", "taiko", lambda v, k: ic.taiko((38, 43, 40)[k % 3], v, k % 6), {      # el galope
            "Despegue": gol("0000 0000 0000 0000 0c0c 0c0c dddd dddi"), "El vuelo": gol("ldld ldlF ldld ldK0 ldld ldFl lFlF lFi0"), "Sobre el reino": gol("l0l0 l0lc l0l0 lcld l0l0 l0lc ldld ldKi"), "La tormenta": gol("HlHl HlHF HlHl FFHi KyKy KyKy KKKK HH10"), "La bestia": gol("000c 00cc 000c 0ccc 0c0c 0ccc cccc c700"), "En picada": ("....xx.xX.xxX.xx", "....xx.xX.xxX.xx", "....xx.xX.xxX.xx", "....xx.xX.xxXxxx", "XxxxX.xxXxxxX.xx", "XxxxX.xxXxxxX.xx", "XxxxX.xxXxxxXxxx", "X.X.X.X.X......."), "La persecución": gol("HlHl HlFl HlHl HFKi HlHl HlFl KyKy KKi0"), "La capital": gol("HlHl HFHl HlHl HlKi HlHl HFHl KyKy h1h0"), "Perderla de vista": gol("l0l0 l000 l000 0000 000c 0000 000c 0000")}, zigzag=0.45, humano=4.0),
        Golpes("aros", "aro", lambda v, k: ic.aro(v, k % 8), {"El vuelo": gol("kkkk k8k8 kkkk k800 kkkk k8k8 8888 8000"), "Sobre el reino": gol("0909 0909 0999 0909 0909 0999 0909 9900"), "La tormenta": gol("5555 5555 5555 5557 7777 7777 0000 0000"), "En picada": gol("0099 0099 0099 0007 8888 8888 8888 0000"), "La persecución": gol("bbbb bbab bbbb bb00 bbbb bbab 7777 0000"), "La capital": gol("b9b9 b9b9 b9b9 b900 baba baba 7777 0000"), "Despegue": gol("0000 9000 9090 9090 9999 9999 aaaa aa00")}, pan=-0.35, zigzag=0.2),
        Golpes("timbales", "timbal", lambda v, k: ir.timbal((45, 40, 45, 52)[k % 4] - 0, v, k % 4), {"El vuelo": gol("1000 0000 1000 0077 1000 0000 1000 0011"), "Sobre el reino": gol("1000 1000 1000 0011 1000 1000 1000 1000"), "La tormenta": gol("1007 1007 1007 1777 1000 1000 1000 1110"), "La bestia": gol("0010 0010 0010 0110 0010 0010 1010 1110"), "La persecución": gol("1000 1000 1000 1077 1000 1000 1010 7710"), "La capital": gol("1010 1010 1010 1077 1010 1010 7777 1110")}, pan=0.1),
        Golpes("platos cerrados", "platillo", lambda v, k: im.plato_banda("cerrado", v, k % 4), {"El vuelo": gol("yyyy yyxy yyyy yy00 yyyy yyxy yyyy 7000"), "En picada": gol("0000 0000 0000 0000 yyyy yyyy yyyy 0000"), "La persecución": gol("yxyx yyxy yxyx yyy0 yxyx yyxy 7777 7000"), "La capital": gol("yyyx yxyy yyyx yy00 yyyx yxyy 7777 0000"), "Sobre el reino": gol("9999 9999 9999 9990 9999 9999 9999 9000")}, pan=0.35),
        Golpes("platos", "platillo", lambda v, k: im.plato_banda("golpe", v, k % 4), {**{(s, 0): "X..............." for s in ("El vuelo", "Sobre el reino", "La tormenta", "La bestia", "En picada", "La persecución", "La capital")}, **{(s, 4): "X..............." for s in ("La tormenta", "La persecución", "La capital", "En picada")}, ("La capital", 2): "X...............", ("La capital", 6): "X..............."}, pan=-0.1),
    ), REPARTO),
    motivo=ALETAZO,
    registro={"cuerno": (40, 82), "cuerdas": (48, 96), "cuerdas cortas": (45, 94), "coro ritual": (40, 82), "bajo pulsante": (28, 62), "sub": (26, 48), "cuerdas raspadas": (24, 64)},
    ambiente=(
        fondo("viento", "viento", lambda c: ic.viento_veloz(c.p.n, 1, 3), 0.6),
        Golpes("alas", "aletazo", lambda v, k: ic.aletazo(v, k % 6, 0.5), {      # las alas marcan el compás; cuando apura, dos por compás
            "Despegue": gol("1000 1000 1000 1000 1010 1010 1010 1010"), "El vuelo": gol("1000 1000 1000 1000 1000 1000 1000 1010"), "Sobre el reino": gol("1000 0010 1000 0010 1000 0010 1000 0010"), "La tormenta": gol("1010 1000 1010 1000 1010 1010 1010 1000"), "La bestia": gol("1000 1000 1000 1000 1000 1000 1010 1000"), "En picada": gol("0010 0010 0010 0010 1010 1010 1010 1000"), "La persecución": gol("1000 1000 1000 1010 1000 1000 1010 1000"), "La capital": gol("1000 1000 1000 1010 1000 1000 1010 1000"), "Perderla de vista": gol("1000 1000 1000 1000 1000 0010 1000 0010")}, zigzag=0.15),
        sucesos("la bestia a lo lejos", "lejos", *((s, cc, p, (lambda k=k, d=d: ic.rugido(d, 0.8, k, 28)), 0.8, pan) for k, (s, cc, p, d, pan) in enumerate((("Despegue", 1, 0, 2.4, 0.7), ("Despegue", 5, 0, 2.4, -0.7), ("Sobre el reino", 3, 8, 2.2, 0.7), ("Sobre el reino", 7, 0, 2.2, -0.6), ("La tormenta", 1, 8, 2.0, 0.6), ("Perderla de vista", 1, 8, 2.6, -0.7), ("Perderla de vista", 5, 0, 3.0, 0.7))))),
        sucesos("truenos", "lejos", *(("La tormenta", cc, p, (lambda k=k: im.lamina(0.9, k, 2.2)), 0.6, pan) for k, (cc, p, pan) in enumerate(((0, 0, -0.6), (2, 8, 0.6), (4, 0, -0.4), (6, 0, 0.5))))),
    ),
    climax=(
        llega("El vuelo", lambda s: ir.plato_crece(s, 0.9, 1), 12.0, 0.35, golpe=lambda: [hondo(33, 1.4, 1, 0.42), (ic.aletazo(1.0, 7, 0.7), 0.4)], redoble=lambda v, k: ic.taiko((38, 43, 40)[k % 3], v, k % 6), patron=("....x.x.x.xxxxxx",), gr=0.4),
        llega("Sobre el reino", None, golpe=lambda: [hondo(29, 1.6, 2, 0.40), (ic.aletazo(1.0, 8, 0.8), 0.4)]),
        llega("La tormenta", lambda s: al_reves(im.lamina(1.0, 1, 2.0), s), 12.0, 0.3, golpe=lambda: [hondo(33, 1.4, 3, 0.44), (im.lamina(1.0, 2, 2.0), 0.25)]),
        llega("La bestia", None, golpe=lambda: [hondo(33, 2.8, 4, 0.6), (ic.rugido(2.6, 1.0, 5, 29), 0.45), (im.lamina(1.0, 3, 2.2), 0.2)]),
        llega("En picada", lambda s: ir.redoble_timbal(s, 0.9, 40, 1), 8.0, 0.4, golpe=lambda: [hondo(33, 1.2, 5, 0.44), (ic.aletazo(1.0, 9, 0.7), 0.4)]),
        llega("La persecución", lambda s: ir.plato_crece(s, 1.0, 2), 14.0, 0.45, golpe=lambda: [hondo(33, 1.8, 6, 0.52), (ic.llamarada(1.4, 1.0, 1), 0.35)], redoble=lambda v, k: ic.taiko((38, 43, 40)[k % 3], v, k % 6), patron=("....xxxxxxxxxxxx",), gr=0.45),
        llega("La capital", lambda s: ir.plato_crece(s, 1.0, 3), 10.0, 0.4, golpe=lambda: [hondo(29, 1.8, 7, 0.5), (im.lamina(0.9, 1, 1.8), 0.18)]),
        llega("Perderla de vista", None, golpe=lambda: [hondo(33, 2.4, 8, 0.44), (ic.aletazo(1.0, 10, 0.9), 0.4)]),
        llega("Despegue", lambda s: ic.fuelle(s, 0.8, True, 12), 12.0, 0.25),
    ),
    mesa={
        "cuernos de guerra": canal(M, 0.0, "cuerno", hueco=(120, 7500), eq=((300, 1.0, 0.9), (1300, 3.0, 0.9), (2800, 2.0, 0.9)), tema=True), "cuerdas": canal(M, 0.0, "cuerdas", ancho=0.9, cede=0, tema=True), "arcos de tormenta": canal(M, 0.0, "cuerdas", ancho=0.9, hueco=(220, 11000), cede=0, tema=True), "la bestia": canal(M, 0.0, "coro", hueco=(90, 8000), eq=((500, 1.5, 0.8), (2400, 3.0, 0.8)), ancho=1.1, cede=0, tema=True), "coro": canal(M, 0.0, "coro", hueco=(160, 9000), eq=((900, 1.0, 0.8), (2700, 3.0, 0.8)), ancho=1.1, sala=-9, cede=0, tema=True),
        "cuernos con el coro": canal(M, -3.0, "cuerno", hueco=(140, 7500), pan=-0.2, cede=0), "cuerdas de arriba": canal(M, -4.0, "cuerdas", hueco=(500, 12500), cede=2), "otro jinete": canal(M, -5.0, "cuerdas", hueco=(170, 7000), pan=0.35), "otro cuerno": canal(M, -4.0, "cuerno", pan=0.35, cede=3),
        "bajo que galopa": canal(B, 0.0, "bajo", hueco=(48, 3400)), "sub": canal(B, -4.5, "sub", hueco=(28, 82)),
        "galope de cuerdas": canal(R, -4.0, "cuerdas", hueco=(200, 10000), sala=-15), "cielo": canal(R, -6.5, "cuerdas", hueco=(180, 7000), ancho=1.5), "voces del reino": canal(R, -6.0, "coro"),
        "taikos graves": canal(P, 1.0, "bombo", hueco=(34, 5500), sala=-15), "taikos": canal(P, 0.0, "tambor", hueco=(60, 8000), sala=-13), "aros": canal(P, -6.0, "madera", hueco=(600, 13000)), "timbales": canal(P, -2.5, "tambor", hueco=(60, 4500), sala=-11), "platos cerrados": canal(P, -11.0, "agudos", hueco=(3500, 12500)), "platos": canal(P, -5.0, "platos", hueco=(700, 12500)),
        "garras": canal(C, 0.0, "cuerdas", hueco=(90, 7000), eq=((450, -1.5, 0.8), (2200, 3.0, 0.8)), sala=-18, bombeo=0.2), "garras de abajo": canal(C, -2.0, None, hueco=(45, 2500), ancho=0.4, sala=-24, bombeo=0.3, cede=4), "llamadas": canal(C, -2.0, "cuerno", hueco=(110, 6500), pan=-0.3, cede=2), "rugidos": canal(C, -4.0, None, hueco=(60, 7000), sala=-10, cede=4), "llamaradas": canal(C, -6.0, None, hueco=(90, 11000), sala=-14, cede=3), "llegadas": canal(C, 0.0, "llegadas"),
        "viento": canal(A, -10.0, None, hueco=(110, 8000), ancho=1.4, sala=-22, cede=4), "alas": canal(A, -3.0, None, hueco=(38, 5000), sala=-16, cede=3, pico=15), "lejos": canal(A, -7.0, None, hueco=(70, 5000), sala=-3, cede=2),
    },
    cortes={("El vuelo", 3): "##############..", ("El vuelo", 7): "############....", ("Sobre el reino", 7): "############....", ("La tormenta", 7): "############....", ("En picada", 3): "###########.####", ("En picada", 7): "############....", ("La persecución", 7): "############....", ("La capital", 7): "###.###.####...."},
    espacio=Espacio(salas={A: (3.6, 5500), R: (2.8, 6500), M: (2.6, 7500), B: (0.4, 1500), P: (1.6, 7500), C: (1.8, 6500)}, resonancias=((220, 0.6, 2), (440, 0.4, 2)), eco=3, bombeo=0.07, antes=0.024),
)
