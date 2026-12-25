"""
CORAZÓN: LA GRAN FORJA (136 BPM, Mi menor). 80 compases, 2 min 21 s.

La idea es que el ritmo es la melodía: golpe, golpe, dos abajo y uno que salta. El corazón late debajo (68 por minuto) y toda la forja va con
él. Luego falla un golpe: el compás se parte en 7 y 9, después en 5, 6 y 5, y se para. Dos golpes lo arrancan otra vez.
"""
import instrumentos_circulatorio as ic
import instrumentos_mundos as im
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Voz, escrito, relativa, tema
from generar_musica_adaptativa import sint_sub
from mesa_mundos import Espacio
from taller import al_reves, arregla, callan, canal, en, figura, fondo, gol, hondo, llega, octavas, sucesos

ESCALA = {4, 6, 7, 9, 11, 0, 2}
MARTILLO = Motivo((0, 4, 8, 10, 12), (2, 2, 2, 2, 4), "R! R! 5-12! 5-12 3!")

FORMA = (
    Seccion("Se enciende", "Intro", 8, "Em Em D D Em C Am B", fuerza=(0.72, 0.88)),
    Seccion("El martillo", "A", 8, "Em D Em B Em D C B", fuerza=(0.88, 0.94)),
    Seccion("Los herreros", "A", 8, "Am Em Am Em C G F#dim B", fuerza=(0.90, 0.96)),
    Seccion("El fuelle", "B", 8, "Em Em C C Am Am B B", fuerza=(0.78, 0.88)),
    Seccion("Falla un golpe", "B", 8, "Em D Em D C Am B B", fuerza=(0.88, 0.95)),
    Seccion("La arritmia", "B", 8, "Em Eb Em Eb C F B B", fuerza=(0.92, 1.0), pausa=(7, 5, 16)),
    Seccion("Dos golpes", "B", 8, "Em Em C C Am D B B", fuerza=(0.72, 0.96)),
    Seccion("La gran forja", "Clímax", 8, "Em D Em B Em G C B", fuerza=(1.0,)),
    Seccion("Hierro al rojo", "Clímax", 8, "C D Em G C D B B", fuerza=(1.0,)),
    Seccion("Se enfría", "Resolución", 8, "Em D C B Em D B B", fuerza=(0.82, 0.70)),
)

TEMA = {
    "Se enciende": ("", "r/12 E5/2! r/2", "r/8 D5/2! r/2 D5/2! r/2", "r/12 A4/2! A4/2", "E5/2! r/6 B4/2! r/6", "r/8 G5/2! E5/2 C5/4", "E5/4! C5/4 A4/8", "D#5/4! F#5/4 B4/8"),
    "El martillo": (
        "E5/2! r/2 E5/2! r/2 B4/2! B4/2 G5/4!", "D5/2! r/2 D5/2! r/2 A4/2! A4/2 F#5/4!", "E5/2! r/2 E5/2! r/1 B4/2! B4/2 G5/2! E5/3", "F#5/2! r/1 F#5/2! D#5/3 B4/8",
        "E5/2! r/2 E5/2! r/2 B4/2! B4/2 B5/4!", "A5/2! r/2 A5/2! r/2 F#5/2! F#5/2 D5/4!", "G5/2! r/2 G5/2! r/2 E5/2! E5/2 C5/4!", "B4/2! D#5/2 F#5/2! A5/2 B5/4! r/4"),
    "Los herreros": ("C5/4! C5/2 B4/2 A4/4! E5/4", "G5/6! F#5/2 E5/8", "E5/4! E5/2 D5/2 C5/4! A4/4", "B4/12! r/4", "G5/4! G5/2 A5/2 G5/4! E5/4", "D5/6! E5/2 G5/8", "A5/4! A5/2 G5/2 F#5/4! C5/4", "D#5/4 F#5/4 B5/4! r/4"),
    "El fuelle": ("r/8 E5/2! G5/2 F#5/4", "E5/12! r/4", "r/8 G5/2! C6/2 B5/4", "G5/12! r/4", "r/8 E5/2! A5/2 C6/4", "B5/6! A5/2 E5/8", "r/8 F#5/2! B5/2 A5/4", "F#5/6! D#5/2 B4/4 r/4"),
    "Falla un golpe": (      # siete y nueve
        "E5/2! E5/2 B4/3 G5/2! G5/2 F#5/2 E5/3", "D5/2! D5/2 A4/3 F#5/2! F#5/2 E5/2 D5/3", "E5/2! G5/2 B5/3 E6/2! D6/2 B5/2 G5/3", "F#5/2! A5/2 D6/3 A5/2! F#5/2 E5/2 D5/3",
        "E5/2! G5/2 C6/3 G5/2! E5/2 D5/2 C5/3", "E5/2! A5/2 C6/3 B5/2! A5/2 E5/2 C5/3", "D#5/2! F#5/2 B5/3 A5/2! F#5/2 D#5/2 B4/3", "B4/2! D#5/2 F#5/3 B5/9!"),
    "La arritmia": (      # cinco, seis y cinco
        "E5/1! G5/1 B5/1 r/2 G5/1! B5/1 E6/1 r/3 B5/1! G5/1 E5/1 r/2", "Eb5/1! G5/1 Bb5/1 r/2 G5/1! Bb5/1 Eb6/1 r/3 Bb5/1! G5/1 Eb5/1 r/2", "B5/2! G5/1 r/2 E6/2! B5/1 r/3 G5/2! E5/1 r/2", "Bb5/2! G5/1 r/2 Eb6/2! Bb5/1 r/3 G5/2! Eb5/1 r/2",
        "C6/1! r/2 G5/1! r/1 E5/1! r/2 G5/1! r/2 C6/1! r/2 E6/1! r/1", "C6/1! r/1 A5/1! r/2 F5/1! r/1 A5/1! r/3 C6/1! r/1 F6/1! r/2", "D#6/1! B5/1 F#5/1 D#5/1 r/1 B5/1! F#5/1 D#5/1 B4/1 r/2 F#5/1! D#5/1 B4/1 A4/1 r/1", "F#5/1! r/3 B4/1 r/11"),
    "Dos golpes": ("", "r/8 B4/8!", "r/4 C5/4! E5/8", "r/4 G5/4! E5/8", "A4/4! C5/4 E5/4! A5/4", "F#5/4! D5/4 A5/8", "B5/2! r/2 B5/2! r/2 F#5/2! F#5/2 D#6/4", "B5/2! r/2 B5/2! r/2 D#6/2! F#6/2 r/4"),
    "La gran forja": (
        "E6/2! r/2 E6/2! r/2 B5/2! B5/2 G6/4!", "F#6/2! r/2 F#6/2! r/2 D6/2! D6/2 A5/4!", "G6/2! r/2 G6/2! r/1 E6/2! E6/2 B5/2! E6/3", "D#6/2! r/1 D#6/2! F#6/3 B5/8",
        "E6/2! r/2 E6/2! r/2 B5/2! E6/2 G6/4!", "B5/2! r/2 D6/2! r/2 G6/2! F#6/2 D6/4!", "E6/2! r/2 E6/2! r/2 C6/2! C6/2 G5/4!", "F#6/2! D#6/2 B5/2! D#6/2 F#6/4! r/4"),
    "Hierro al rojo": ("G5/6! E5/2 C6/8!", "A5/6! F#5/2 D6/8!", "B5/6! G5/2 E6/6! F#6/2", "G6/8! D6/8", "E6/6! D6/2 C6/4 G5/4", "F#6/6! E6/2 D6/4 A5/4", "D#6/4! F#6/4 D#6/4! B5/4", "B5/2! r/2 B5/2! r/2 F#6/4! r/4"),
    "Se enfría": ("E5/2! r/2 E5/2! r/2 B4/4 r/4", "D5/2! r/2 D5/2! r/2 A4/4 r/4", "r/8 G4/2! G4/2 E5/4", "D#5/8! r/8", "E5/2! r/6 B4/2! r/2 G4/4", "r/8 A4/8", "B4/2! r/14", "F#4/2! r/6 B4/2! r/6"),
}
CORO = {      # los herreros contestan al martillo
    "El martillo": ("", "r/12 D5/4!", "", "r/8 B4/2! r/2 B4/4!", "", "r/12 A4/4!", "", "r/8 F#4/2! r/2 B4/4!"), "La gran forja": ("E5/8! G5/8", "F#5/8! D5/8", "B4/8! E5/8", "D#5/6! F#5/10", "G5/8! E5/8", "D5/8! G5/8", "E5/8! C5/8", "B4/4! D#5/4 F#5/4! r/4"),
    "Hierro al rojo": ("E4/2! r/2 E4/2! r/2 G4/2! G4/2 C5/4!", "F#4/2! r/2 F#4/2! r/2 A4/2! A4/2 D5/4!", "G4/2! r/2 G4/2! r/2 B4/2! B4/2 E5/4!", "D5/2! r/2 D5/2! r/2 B4/2! B4/2 G4/4!", "C5/2! r/2 C5/2! r/2 G4/2! G4/2 E5/4!", "D5/2! r/2 D5/2! r/2 A4/2! A4/2 F#5/4!", "B4/2! r/2 D#5/2! r/2 F#4/2! F#4/2 B4/4!", "D#5/2! r/2 D#5/2! r/2 B4/4! r/4"),
    "Dos golpes": ("", "", "", "", "r/8 A4/8!", "r/8 D5/8!", "B4/4! r/4 D#5/8!", "F#5/4! r/4 D#5/4! r/4")}
CUERNO = {"El fuelle": ("E4/8! B4/8", "G4/12 r/4", "C5/8! G4/8", "E4/12 r/4", "A4/8! E5/8", "C5/12 r/4", "B4/8! F#4/8", "D#4/12 r/4"), "Se enciende": ("", "", "", "", "r/8 G4/8", "E4/8! G4/8", "A4/8! C5/8", "B4/12! r/4"),
          "La gran forja": ("B5/16!", "A5/8! F#5/8", "G5/8! B5/8", "F#5/16!", "G5/8! E5/8", "D5/8! B5/8", "C6/8! G5/8", "D#5/8! B5/4 r/4"), "Los herreros": ("", "r/8 B4/4 E5/4", "", "r/4 G4/4 B4/4 E5/4", "", "r/8 B4/4 D5/4", "", "r/8 F#5/4! r/4")}

SOPLA = {      # el bajo respira: nota, aire, nota
    "Se enciende": ("", "", "R! - - r r r r r R - - r r r r r", "R! - - r r r r r R - - r 5 - - r", "R! - - r r r R - R - - r r r r r", "R! - - r r r R - R - - r 5 - - r", "R! - - r R - - r R! - - r 5 - - r", "R! - - r R - - r 5! - - r 7 - 5 -"),
    "El martillo": ("R! - - r R - - r 5! - R - 3 - - r", "R! - - r R - - r 5! - R - 3 - 2 -", "R! - - r R - r 5 - 5 - 3 - - R r", "R! - r R - 3 - - R! - - - - - r r", "R! - - r R - - r 5! - R - 7 - 5 -", "R! - - r R - - r 5! - 3 - R - - r", "R! - - r R - - r 5! - 3 - 5 - 7 -", "R! - 3 - 5 - 7 - R+12! - - r r r r r"),
    "Los herreros": ("R! - R r r r R - 5! - r r 5 - 3 -", "R! - R r r r R - R! - r r 7 - 5 -", "R! - R r r r R - 3! - r r 5 - R -", "R! - R r r r R - 5! - r r r r r r", "R! - R r r r R - 5! - r r 3 - 5 -", "R! - R r r r R - 3! - r r 2 - R -", "R! - R r r r R - 3! - r r R - 3 -", "R! - R r 3 - 3 r 5! - 7 - r r r r"),
    "El fuelle": ("R! - - - R - 3 - r r r r r r r r", "R! - R - 5 - R+12 - 7 - 5 - 3 - 2 -", "R! - - - R - 3 - r r r r r r r r", "R! - R - 5 - R+12 - 7 - 5 - 3 - R -", "R! - - - R - 3 - r r r r r r r r", "R! - R - 5 - 7 - R+12 - 7 - 5 - 3 -", "R! - - - R - 3 - r r r r r r r r", "R! - 3 - 5 - 7 - R+12! - - - r r r r"),
    "Falla un golpe": ("R! - R - 5 - r R! - R - 3 - 5 - r", "R! - R - 5 - r R! - R - 3 - 2 - r", "R! - R - 5 - r R+12! - 7 - 5 - 3 - r", "R! - R - 5 - r 3! - R - 5 - R - r", "R! - 3 - 5 - r R+12! - 5 - 3 - R - r", "R! - 3 - 5 - r R+12! - 7 - 5 - 3 - r", "R! - 3 - 5 - r 7! - 5 - 3 - R - r", "R! - 3 - 5 - r R+12! - - - - - r r r"),
    "La arritmia": ("R! - R r r R! - R r r r R! - R r r", "R! - R r r R! - R r r r R! - R r r", "R! - R r r 5! - 5 r r r 3! - 3 r r", "R! - R r r 5! - 5 r r r 3! - 3 r r", "R! r r R r R r r 5 r r R r r 3 r", "R! r R r r R r 5 r r r R r 3 r r", "R! R 3 5 r 5! 5 3 R r r R! R 3 5 r", "R! - r r r r r r r r r r r r r r"),
    "Dos golpes": ("", "R! - - r r r r r r r r r r r r r", "R! - - r r r r r R - - r r r r r", "R! - - r r r r r R - - r 5 - - r", "R! - - r R - - r R! - - r 5 - - r", "R! - - r R - - r 3! - - r 5 - - r", "R! - - r R - - r 5! - R - 5 - 7 -", "R! - - r R - - r 5! - 7 - R+12 - r r"),
    "La gran forja": ("R! - R r R - R r 5! - R - 3 - 5 -", "R! - R r R - R r 5! - R - 3 - 2 -", "R! - R r R - r 5 R - 5 - 3 - 5 r", "R! - r R - 3 - - 5! - 5 - 7 - 5 -", "R! - R r R - R r 5! - R - 7 - 5 -", "R! - R r R - R r 5! - 3 - 2 - R -", "R! - R r R - R r 5! - 3 - 5 - 7 -", "R! - 3 - 5 - 7 - R+12! - - - r r r r"),
    "Hierro al rojo": ("R! - r R r R R - R! - r R 5 - 3 -", "R! - r R r R R - R! - r R 5 - 7 -", "R! - r R r R R - R+12! - r 7 5 - 3 -", "R! - r R r R R - 5! - r 3 2 - R -", "R! - r R r R R - 5! - r 5 3 - R -", "R! - r R r R R - 5! - r 5 7 - 5 -", "R! - r R 3 - 3 r 5! - 5 r 7 - 7 r", "R! - - r R - - r R+12! - - - r r r r"),
    "Se enfría": ("R! - - r r r r r R - - r r r r r", "R! - - r r r r r R - - r r r r r", "R! - - - - - - - r r r r r r r r", "R! - - - - - - - r r r r r r r r", "R! - - r r r r r r r r r r r r r", "R! - - - - - - - r r r r r r r r", "R! - - r r r r r r r r r r r r r", "R! - - r r r r r R - - r r r r r")}
SUB = {"Se enciende": ("R! - - - - - - - - - - - - - r r",), "El martillo": ("R! - - - r r r r R - - - - - r r",), "Los herreros": ("R! - - r r r R - - - r r r r r r",), "El fuelle": ("R! - - - - - - - - - - - - - r r", "R! - - - - - - - r r r r r r r r"), "Falla un golpe": ("R! - - - - r r R - - - - r r r r",), "La arritmia": ("R! - - r r R - - r r r R - - r r", "R! - - r r R - - r r r R - - r r"),
       "Dos golpes": ("R! - - - - - - - r r r r r r r r", "R! - - - - - - - R - - - - - r r"), "La gran forja": ("R! - - - R - - - R! - - - R - - r",), "Hierro al rojo": ("R! - - r r r R - R! - - r r r R -",), "Se enfría": ("R! - - - - - - - - - - - r r r r",)}
FUELLES = {      # el mismo fuelle, roto y muy fuerte
    "Los herreros": en("13568", ("r r r r R! r r r r r R r 3! r r r", "r r r r R! r r r r r R r 5! r r r")), "Falla un golpe": ("R! r R r r r r R! r R r r r R r r", "R! r R r r r r R! r R r r r 3 r r", "R! r R r r r r 5! r 5 r r r 3 r r", "R! r R r r r r 3! r 3 r r r R r r", "R! r 3 r 5 r r R! r 3 r 5 r 3 r r", "R! r 3 r 5 r r 7! r 5 r 3 r R r r", "R! r 3 r 5 r r 7! r 5 r 3 r R r r", "R! r 3 r 5 r r R! - - - - - - - r"),
    "La arritmia": en("124567", ("R! R r r r R! R r r r r R! R r r r", "R! R r r r R! R r r r r R! R r r r", "R! r r r r r r r r r r r r r r r", "R! R r r r 5! 5 r r r r 3! 3 r r r", "R! r r R! r R! r r 5! r r R! r r 3! r", "R! r R! r r 5! r R! r r r 3! r R! r r", "R! R R R r 3! 3 3 3 r r 5! 5 5 5 r")),
    "La gran forja": ("R! r r r R! r r r 5! r 5 r 3! r r r", "R! r r r R! r r r 5! r 5 r 3! r r r", "R! r r r R! r r 5! r 5 r 3! r r R r", "R! r r R! r 3 r r 5! r r r r r r r", "R! r r r R! r r r 5! r 5 r 7! r r r", "R! r r r R! r r r 5! r 5 r 2! r r r", "R! r r r R! r r r 5! r 5 r 7! r r r", "R! r 3 r 5! r 7 r R! r r r r r r r"),
    "Hierro al rojo": en("2468", ("R! r r R r R r r R! r r R r r r r", "R! r r R r R r r 5! r r 3 r r r r", "R! r r R r R r r 5! r r 5 r r 7 r", "R! r r r R! r r r R! r r r r r r r"))}

REPARTO = {      # turnos de trabajo
    "El martillo": {"taikos": "245678", "parches": "13567", "cadenas": "2468"}, "Los herreros": {"pilón": "1234678", "parches": "2457", "engranes": "134567", "cadenas": "367"}, "Falla un golpe": {"parches": "35678", "cadenas": "2467"},
    "La gran forja": {"parches": "12467", "cadenas": "1357", "engranes": "1235678"}, "Hierro al rojo": {"parches": "345678", "cadenas": "246", "engranes": "12567"},
}
LATE = "X..x....X..x...."      # lub, dub: 68 por minuto

CORAZON = Mundo(
    nombre="Circulatorio_Corazon", base="", bpm=136, tonica=4, escala=frozenset(ESCALA), titulo="La gran forja",
    idea="un martillo que marca el paso de todo; falla un golpe y la forja se vuelve loca", forma=FORMA, tema=TEMA,
    protagonistas=(
        Voz("yunques", "yunque gigante", lambda nt, d, v: ic.yunque_gigante(nt.midi, v, nt.i % 4, 1.5), octavas(tema("Se enciende", "El martillo", "Falla un golpe", "La arritmia", "La gran forja", "Se enfría"), -12), vel=0.90, tema=True),
        Voz("herreros", "herreros", lambda nt, d, v: ic.herreros(nt.midi, max(d, 0.2), v, "a" if v > 0.95 else "o", nt.i % 3), octavas(tema("Los herreros"), -12), vel=0.88, puerta=0.96, tema=True),
        Frase("cuerno", "cuerno", vm.viento("cuerno", 0.90, 2), octavas(tema("El fuelle", "Dos golpes", "Hierro al rojo"), -12), tema=True),
        Voz("yunques de arriba", "yunque gigante", lambda nt, d, v: ic.yunque_gigante(nt.midi, v, nt.i % 4, 0.8), tema("El martillo", "Falla un golpe", "La gran forja", "Dos golpes"), vel=0.72),
        Voz("coro de la forja", "herreros", lambda nt, d, v: ic.herreros(nt.midi, max(d, 0.2), v, "a" if v > 0.95 else "o", nt.i % 3), escrito(CORO, -1), vel=0.84, puerta=0.96),
        Frase("cuerno lejano", "cuerno", vm.viento("cuerno", 0.82, 2), escrito(CUERNO, -1)),
        Voz("bajo de fuelle", "bajo de fuelle", lambda nt, d, v: ic.bajo_fuelle(nt.midi, d, v, nt.i % 3, 0.6), relativa(SOPLA, 28, ESCALA), vel=0.86, puerta=0.94),
        Linea("sub", "sub", lambda c: sint_sub, relativa(SUB, 28, ESCALA), puerta=0.92),
    ),
    secundarios=(
        Acordes("armonio", "armonio de fuelle", lambda nt, d, v: ic.bajo_fuelle(nt.midi, d, v, nt.voz, 0.25), {
            "Se enciende": figura("", "", "*-------........", "*-------........", "*-----..*-----..", "*-----..*-----..", "*---------------", "*-----------....", v=0.5), "El martillo": figura("....*-......*-..", "....*-......*---", v=0.5), "Los herreros": figura("*-----..*-----..", "*---------------", v=0.54), "El fuelle": figura("*-------........", "........*-------", "*---*-------....", "....*-----------", "*-------*---....", "..*-----..*-----", "*-----------*---", "*-----..........", v=0.5), "Falla un golpe": figura("*---...*-----...", "*---...*--*--...", "*------*-----...", "*---...*-------.", "*-*-...*-----...", "*--*...*--*--...", "*---...*---*---.", "*------*--------", v=0.54), "La arritmia": figura("*--..*---..*--..", "*--..*---..*--..", "*--..*---..*--..", "*--..*---..*--..", "*..*.*..*..*..*.", "*.*..*.*...*.*..", "****.****..****.", "*...*", v=0.54),
            "Dos golpes": figura("", "*-----..........", "*-------........", "....*-------....", "*-------*-------", "*-----*---------", "*---*---*---*---", "*-*-*---*-*-....", v=0.52), "La gran forja": figura("*---*---*-*-*---", "*---*---*-*-*-*-", v=0.58), "Hierro al rojo": figura("*-----*-*-----*-", "*---------------", "*---*---*-----*-", "*-------*-------", "*-----*-*---*---", "*--*--*-*-------", "*---*---*---*---", "*-*-*---*-*-....", v=0.58), "Se enfría": figura("*-------........", "........*-------", "*---------------", "....*-----......", "*-----......*---", "........*-------", "*-----------....", "*-----..........", v=0.46)}, entre=(48, 67), n=4, vel=0.55, abre=0.45),
        Acordes("aprendices", "martillitos", lambda nt, d, v: ic.yunque_gigante(nt.midi, v, nt.i % 4, 0.45), {      # yunques pequeños que siguen al grande
            "Se enciende": en("345678", figura("....0.......1...", "....2.......1...", "..0...1...2...1.", "0.1.2.1.0.1.2.3.", v=0.44)), "El martillo": figura("..0...1...2...1.", "..1...2...3...2.", "..0.1...2.1...3.", "..3.2.1.........", v=0.46), "Los herreros": en("2478", figura("0.1.2.3.2.1.0.1.", "..3.2.1.0.1.2.3.", v=0.46)), "El fuelle": figura("0...1...2...3...", "", "0..1..2.3.......", "......3.2.1.0...", "0.1...2...3.2.1.", "", "3..2..1.0..1..2.", "....0.1.2.3.....", v=0.42), "Falla un golpe": figura("..0..1...2..1..0", "..2..1...0..1..2", "0..1.2.......3.1", ".0.1.2...3.2.1..", "..0.1..2....3..2", "3..2.1...0.1.2..", "..0.1.2..3.2.1.0", "0.1.2.3.........", v=0.46), "La arritmia": en("356", figura("...01...12...23.", v=0.46)),
            "Dos golpes": figura("", "", "0.......1.......", "0...2...1...3...", "0.1.2.3.2.1.0.1.", "3.2.1.0.1.2.3.2.", "0123.123.012.321", "3210.321........", v=0.44), "Hierro al rojo": figura("0.12.3.21.2.3.1.", "3.21.0.12.1.0.2.", "0123..12..0123..", "3.2.1.0.1.2.3.2.", v=0.5), "La gran forja": en("48", figura("........0123.123", v=0.5)), "Se enfría": figura("....1...........", "....2...........", "0.......1.......", "", v=0.42)}, entre=(64, 82), n=4, abre=0.6, humano=4.0),
        Acordes("voces del fondo", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "o", nt.voz, 0.2, "a" if nt.seccion in ("La gran forja", "Hierro al rojo") else None, 0.0, 4), {"El fuelle": None, "La gran forja": figura("*---------------", v=0.58), "Hierro al rojo": None, "Dos golpes": en("345678", figura("*---------------", v=0.5)), "La arritmia": en("1234", figura("*---------------", v=0.5)), "Se enfría": en("3478", figura("*---------------", v=0.46))}, entre=(45, 62), n=3, vel=0.56, abre=0.4, cola=0.12),
        Voz("fuelles rotos", "bajo de fuelle", lambda nt, d, v: ic.bajo_fuelle(nt.midi, max(d, 0.14), v, nt.i % 3, 1.0), relativa(FUELLES, 40, ESCALA), vel=0.92, puerta=0.9),
        Voz("fuelles rotos quinta", "bajo de fuelle", lambda nt, d, v: ic.bajo_fuelle(nt.midi + 7, max(d, 0.14), v, 3 + nt.i % 3, 0.9), relativa(FUELLES, 40, ESCALA), vel=0.78, puerta=0.9),
        Voz("órdenes", "herreros", lambda nt, d, v: ic.herreros(nt.midi, 0.20, v, ("o", "a", "e")[nt.i % 3], nt.i % 3), relativa({"Falla un golpe": lambda i: [(0, 2, "R+12!"), (7, 2, "R+12!")] if i % 2 else [(7, 2, "5!")], "La arritmia": lambda i: [(5, 1, "R+12!"), (11, 1, "5!")] if i < 6 else [], "La gran forja": lambda i: [(8, 2, "R+12!"), (10, 2, "R+12")] if i % 2 == 0 else [(12, 2, "5!")], "Hierro al rojo": lambda i: [(4, 2, "R+12!"), (12, 2, "R+12!")] if i % 2 else []}, 38, ESCALA), vel=0.92),
    ),
    percusion=arregla((
        Golpes("pilón", "martillo pilón", lambda v, k: ic.martillo_pilon(v, k % 6), {      # el martillo grande
            "Se enciende": gol("0000 0000 0000 0000 1000 0000 1000 0010"), "El martillo": ("X...X...........", "X...X...........", "X...X...........", "X..X............", "X...X...........", "X...X...........", "X...X...........", "X...X...X......."), "Los herreros": gol("1010 1010 1010 1000 1010 1010 1010 1011"), "El fuelle": gol("1000 0000 1000 0000 1000 0000 1000 0010"), "Falla un golpe": ("X......X........", "X......X........", "X......X......x.", "X......X........", "X......X........", "X......X......x.", "X......X........", "X......X........"),
            "La arritmia": ("X....X.....X....", "X....X.....X....", "X....X.....X....", "X....X.....X....", "X..X.X..X..X..X.", "X.X..X.X...X.X..", "X....X.....X....", "X..............."), "Dos golpes": gol("1000 0000 1000 1000 1010 1010 1110 1110"), "La gran forja": ("X...X...X...X...", "X...X...X...X...", "X...X..X...X....", "X..X....X.......", "X...X...X...X...", "X...X...X...X...", "X...X...X...X...", "X...X...X......."), "Hierro al rojo": ("X.....X.X.....X.", "X.....X.X.....X.", "X.....X.X...X...", "X.....X.X.....X.", "X.....X.X.....X.", "X.....X.X.....X.", "X...X...X...X...", "X...X...X......."), "Se enfría": gol("1000 1000 1000 0000 1000 0000 1000 1010")}, bombo=True),
        Golpes("taikos", "taiko", lambda v, k: ic.taiko((33, 37, 35)[k % 3], v, k % 6), {
            "El martillo": gol("0053 0053 0053 0057 0053 0053 0a53 0a7i"), "Los herreros": ("X..x..x.X..x..x.", "X..x..x.X..x.xx.", "X..x..x.X..x..x.", "X..x..x.X.x.xxxx", "X..x..x.X..x..x.", "X..x.xx.X..x..x.", "X..x..x.X.xxX.x.", "X.x.X.x.X...xxxx"), "Falla un golpe": ("X.x.x..X.x.x.x..", "X.x.x..X.x.x.xx.", "X.x.xx.X.x.x.x..", "X.x.x..X.xx.x.x.", "X.x.x..X.x.x.x..", "X.xx.x.X.x.x.xx.", "X.x.xx.X.xxx.xxx", "X.x.x..X........"),
            "La arritmia": ("X.x..X.x.x.X.x..", "X.x..X.xx..X.xx.", "Xx...Xx....Xx...", "X.x..X.x.x.X.x.x", "x..x.x..x..x..x.", "x.x..x.x...x.x..", "xxxx.xxxx..xxxx.", ""), "Dos golpes": gol("0000 0000 0000 0000 0a0a 0a0a 7a7a 7777"), "La gran forja": ("x.x.x.x.XxX.X.xx", "x.x.x.x.XxX.X.x.", "x.x.x.xXxX.X.xx.", "x..x.x..X.xxX.xx", "x.x.x.x.XxX.X.xx", "x.xxx.x.XxX.X.x.", "x.x.x.xxX.XxX.xx", "XxxxXxxxX......."), "Hierro al rojo": ("X..xx.X.X..xx.X.", "X..xx.X.X.xxx.X.", "X..xx.X.X..xX.xx", "X.xxx.X.X..xx.X.", "X..xx.X.X..xx.X.", "X..xx.X.X.xxx.Xx", "XxxxXxxxXxxxXxxx", "X.x.X.x.X.......")}, zigzag=0.3, humano=5.0),
        Golpes("parches", "tambor", lambda v, k: ic.taiko((50, 55, 52)[k % 3], v * 0.9, k % 6), {"El martillo": gol("oRoR oRoq oRoR 7000 oRoR oRoq oRRo x000"), "Los herreros": gol("0q0q 0qRq 0q0q R0R0 0q0q RqRq 0qRo x000"), "El fuelle": gol("0000 00qR 0000 00Rq 0000 00qR 0000 0qqx"), "Falla un golpe": ("..o.o.o..o.o.o.o",), "La gran forja": gol("oxox xoxo oxox x0xx oxox xoxo xxxx 7000"), "Hierro al rojo": gol("RqRq qRqR RqRq xxxx RqRq qRqR xxxx a000")}, zigzag=0.5, humano=6.0),
        Golpes("engranes", "maquinaria", lambda v, k: ic.maquinaria(v, k % 8), {      # la máquina, siempre en dieciseisavos
            "Se enciende": gol("0000 0000 9090 9090 9999 9999 a9a9 aaaa"), "El martillo": gol("ayaa aaya ayaa a000 ayaa aaya yaya y000"), "Los herreros": gol("bab9 bab9 bab9 b000 bab9 abab bbbb b000"), "El fuelle": gol("9090 9000 9090 9000 9090 9000 9999 9000"), "Falla un golpe": ("x.x.x.xx.x.x.x.x", "x.xxx.xx.x.xxx.x"), "La arritmia": ("x.xx.x.xxx.x.xx.", "xx.x.xx.x..xx.x.", "x....x.....x....", "x.xx.x.xxx.x.xx.", "", "", "xxxxxxxxxxxxxxxx", ""), "Dos golpes": gol("0000 0000 9000 9000 9090 9999 aaaa a000"), "La gran forja": gol("yaya ayay yaya a000 yaya ayay yyyy 7000"), "Hierro al rojo": gol("bbbb abab bbbb baba bbbb abab yyyy a000"), "Se enfría": gol("9090 9000 9000 0000 9000 0000 0000 0000")}, pan=-0.3, zigzag=0.25),
        Golpes("cadenas", "cadena", lambda v, k: im.cadena(v, k % 8), {"El martillo": gol("0009 0009 0009 0007 0009 0009 0099 0000"), "Los herreros": gol("0909 0900 0909 0000 0909 0900 0909 0000"), "Falla un golpe": ("......x........x",), "La gran forja": gol("0909 0909 0900 0000 0909 0909 9999 0000"), "Hierro al rojo": gol("9009 9009 9090 9009 9009 9009 0000 0000"), "La arritmia": ("...x.......x....", "........x.....x.")}, pan=0.35, zigzag=0.2),
        Golpes("láminas", "lámina", lambda v, k: im.lamina(v, k % 4, 1.4), {**{(s, 0): "X..............." for s in ("El martillo", "Los herreros", "La gran forja", "Hierro al rojo")}, ("La gran forja", 4): "X...............", ("Hierro al rojo", 4): "X..............."}, pan=-0.15),
    ), REPARTO),
    motivo=MARTILLO,
    registro={"yunque gigante": (47, 95), "herreros": (38, 74), "cuerno": (40, 80), "bajo de fuelle": (28, 78), "sub": (28, 48), "armonio de fuelle": (43, 76), "martillitos": (59, 92), "coro ritual": (40, 70)},
    ambiente=(
        fondo("fragua", "fragua", lambda c: ic.fragua(c.p.n, 1, 40), 0.35),
        Golpes("corazón", "latido", lambda v, k: ic.latido(v, 0 if v > 0.8 else 1), {      # el de verdad: en la arritmia se adelanta, se salta uno y se para
            "Se enciende": (LATE, "X..x............", "", LATE, "........X..x....", "X..x............", LATE, "........X..x...."), "El martillo": ("X..x............", "", "X..x............", "........X..x....", "X..x............", "", "X..x............", "X..x....X..x...."), "Los herreros": ("", "", "", LATE, "", "", "", ""), "El fuelle": (LATE, "........X..x....", "", "X..x............", LATE, "", "X..x............", "........X..x...."), "La gran forja": ("X..x............", "", "", "X..x............"), "Hierro al rojo": ("", "........X..x....", "", ""), "Se enfría": (LATE, "X..x............", LATE, "", "X..x............", "", "........X..x....", LATE), "Falla un golpe": ("X..x...X..x.....", "X..x...X..x.....", "X..x...X..x..X.x", "X..x...X..x....."), "La arritmia": ("X..x.X..x..X..x.", "X..x.X..x..X..x.", "X....X..x.......", "X..x.X.....X..x.", "X.xX.x..X.xX.x..", "XxXxXxXxXxXxXxXx", "xxxxxxxxxxxxxxxx", ""), "Dos golpes": ("X...............", "X..x............", "X..x....X..x....", LATE, LATE, LATE, LATE, LATE)}),
        sucesos("fuelles", "fuelle", *((s, cc, p, (lambda k=k: ic.fuelle(1.7, 0.8, k % 2 == 0, k)), 0.8, 0.5 if k % 2 else -0.5) for k, (s, cc, p) in enumerate([("Se enciende", c, p) for c in range(0, 8, 2) for p in (0, 16)] + [("El fuelle", c, 0) for c in range(8)] + [("Dos golpes", c, 0) for c in range(1, 5)] + [("Se enfría", c, 0) for c in range(8)]))),
        sucesos("agua y hierro", "lejos", ("Se enciende", 3, 8, lambda: ic.temple(1.6, 0.8, 1), 0.6, 0.6), ("El fuelle", 1, 8, lambda: ic.temple(1.8, 0.8, 2), 0.6, -0.6), ("El fuelle", 5, 8, lambda: ic.temple(1.8, 0.8, 3), 0.6, 0.6), ("La arritmia", 7, 0, lambda: ic.temple(1.6, 0.9, 4), 0.7, 0.0), ("Se enfría", 1, 8, lambda: ic.temple(2.2, 0.9, 5), 0.8, -0.5), ("Se enfría", 5, 8, lambda: ic.temple(2.2, 0.8, 6), 0.7, 0.5), ("Los herreros", 3, 8, lambda: ic.temple(1.2, 0.8, 7), 0.5, 0.6)),
    ),
    climax=(
        llega("El martillo", None, golpe=lambda: [hondo(28, 1.4, 1, 0.42), (ic.yunque_gigante(40, 1.0, 1, 2.6), 0.4)], redoble=lambda v, k: ic.taiko((33, 37, 35)[k % 3], v, k % 6), patron=("........x.x.xxxx",), gr=0.4),
        llega("Los herreros", None, golpe=lambda: [hondo(33, 1.2, 2, 0.38), (ic.herreros(45, 0.5, 1.0, "o", 1), 0.35)]),
        llega("El fuelle", lambda s: ic.fuelle(s, 0.9, True, 9), 12.0, 0.35, golpe=lambda: [hondo(28, 2.0, 3, 0.40), (ic.temple(1.6, 0.9, 8), 0.2)]),
        llega("Falla un golpe", lambda s: al_reves(im.lamina(0.9, 1, 1.6), s), 8.0, 0.3, golpe=lambda: [hondo(28, 1.0, 4, 0.40), (ic.yunque_gigante(40, 1.0, 2, 2.0), 0.35)]),
        llega("La arritmia", None, golpe=lambda: [hondo(28, 1.0, 5, 0.42), (im.lamina(1.0, 2, 1.4), 0.25)]),
        llega("Dos golpes", None, golpe=lambda: [hondo(24, 2.4, 6, 0.6), (ic.martillo_pilon(1.0, 3), 0.5)]),
        llega("La gran forja", lambda s: ic.fuelle(s, 1.0, True, 10), 14.0, 0.4, golpe=lambda: [hondo(28, 1.8, 7, 0.52), (ic.yunque_gigante(40, 1.0, 3, 2.8), 0.5), (im.lamina(1.0, 3, 1.8), 0.25)], redoble=lambda v, k: ic.taiko((33, 37, 35)[k % 3], v, k % 6), patron=("....x.x.xxxxxxxx",), gr=0.45),
        llega("Hierro al rojo", None, golpe=lambda: [hondo(24, 1.8, 8, 0.50), (ic.herreros(43, 0.7, 1.0, "a", 2), 0.35), (im.lamina(1.0, 1, 1.8), 0.22)]),
        llega("Se enfría", None, golpe=lambda: [hondo(28, 2.2, 9, 0.42), (ic.temple(2.6, 1.0, 9), 0.35)]),
        llega("Se enciende", lambda s: ic.fuelle(s, 0.8, True, 11), 14.0, 0.25),
    ),
    mesa={
        "yunques": canal(M, 0.0, None, hueco=(130, 9500), eq=((260, 0.0, 0.8), (1300, 1.5, 0.8)), sala=-10, tema=True, pico=15), "herreros": canal(M, 0.0, "coro", hueco=(120, 8500), eq=((600, 1.5, 0.8), (2400, 3.0, 0.8)), ancho=1.1, sala=-11, cede=0, tema=True), "cuerno": canal(M, 0.0, "cuerno", hueco=(120, 7000), tema=True),
        "yunques de arriba": canal(M, -6.0, "metal", hueco=(700, 10500), pan=0.3), "coro de la forja": canal(M, -4.0, "coro", hueco=(150, 7000), sala=-11, cede=3), "cuerno lejano": canal(M, -5.0, "cuerno", pan=-0.35, sala=-6, cede=3),
        "bajo de fuelle": canal(B, 0.0, "bajo", hueco=(50, 3600), eq=((90, 1.5, 0.9), (330, -2.0, 0.8), (1200, 1.5, 0.8))), "sub": canal(B, -4.0, "sub", hueco=(28, 85)),
        "armonio": canal(R, -6.0, "pad", hueco=(170, 5000), ancho=1.4), "aprendices": canal(R, -4.0, "metal", hueco=(500, 10500), sala=-12), "voces del fondo": canal(R, -6.5, "coro"),
        "pilón": canal(P, 1.0, "bombo", hueco=(34, 5500), eq=((52, 1.5, 1.0), (280, -3.0, 0.9)), sala=-16), "taikos": canal(P, -1.0, "tambor", hueco=(55, 6000), sala=-13), "parches": canal(P, -4.0, "tambor", hueco=(120, 6500)), "engranes": canal(P, -6.0, "metal", hueco=(400, 9500), sala=-20), "cadenas": canal(P, -10.5, "agudos", hueco=(1800, 11500), sala=-16), "láminas": canal(P, -2.5, "platos", hueco=(400, 11000)),
        "fuelles rotos": canal(C, 0.0, None, hueco=(75, 5500), eq=((130, 1.5, 0.9), (480, -2.0, 0.8), (2200, 2.0, 0.8)), ancho=0.6, sala=-24, bombeo=0.25, cede=4), "fuelles rotos quinta": canal(C, -4.0, None, hueco=(150, 5000), pan=0.3, sala=-24, bombeo=0.25, cede=4), "órdenes": canal(C, -2.0, "coro", hueco=(150, 8000), sala=-10, cede=2, pico=15), "llegadas": canal(C, 0.0, "llegadas"),
        "fragua": canal(A, -8.0, None, hueco=(90, 9000), ancho=1.3, sala=-20, cede=4), "corazón": canal(A, -8.5, None, hueco=(34, 1200), ancho=0.0, sala=-20, cede=0), "fuelle": canal(A, -7.0, None, hueco=(180, 7000), sala=-14, cede=3), "lejos": canal(A, -7.0, None, hueco=(500, 11000), sala=-10, cede=2),
    },
    cortes={("El martillo", 3): "############....", ("El martillo", 7): "############....", ("Los herreros", 7): "############....", ("La arritmia", 2): "####.#####.####.", ("La arritmia", 3): "####.#####.####.", ("La gran forja", 3): "##############..", ("La gran forja", 7): "############....", ("Hierro al rojo", 7): "###.###.####...."},
    espacio=Espacio(salas={A: (3.6, 5000), R: (2.4, 6000), M: (2.0, 7000), B: (0.4, 1500), P: (1.3, 7500), C: (1.4, 6500)}, resonancias=((164, 0.6, 2), (330, 0.5, 2)), eco=3, bombeo=0.08, antes=0.022),
)
