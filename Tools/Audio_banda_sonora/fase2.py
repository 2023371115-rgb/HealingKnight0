"""
HOMÚNCULO, FASE 2: MUTACIÓN (142 BPM, Re, con tonos enteros y tritonos). 72 compases, 2 min 2 s.

Le salieron espinas y se burla. La idea es que el suspiro del castillo vuelve cada vez con un gen equivocado: una nota se corre al tritono, y
la frase salta de cuerpo en cuerpo (cada compás la toca otro instrumento, todos robados a los cuatro sistemas). Los compases también mutan:
cinco, cinco y seis; tres, tres, tres, tres y cuatro.
"""
import compositor_v7 as cv
import instrumentos_circulatorio as ic
import instrumentos_final as fi
import instrumentos_mundos as im
import instrumentos_nervioso as iv
import instrumentos_respiratorio as ir
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Voz, escrito, fijo, relativa, segunda, tema
from generar_musica_adaptativa import bombo, caja, platos, sint_reese, sint_sub
from mesa_mundos import Espacio
from taller import al_reves, arregla, callan, canal, en, figura, fondo, gol, hondo, llega, octavas, sucesos

ESCALA = {2, 4, 5, 7, 9, 10, 1}
GEN = Motivo((0, 2, 3, 4, 6, 8, 12), (2, 1, 1, 2, 2, 4, 4), "R! b2-1 R 3 R b2+5! 5")

FORMA = (
    Seccion("Algo cambia", "Intro", 8, "Dm Dm Daug Daug Dm Dm Abm A", fuerza=(0.74, 0.90)),
    Seccion("El gen equivocado", "A", 8, "Dm Abm Dm Abm Gm C#dim Bb A", fuerza=(0.92, 0.96)),
    Seccion("Espinas", "A", 8, "Dm Eb E F Dm Eb E A", fuerza=(0.91, 0.98)),
    Seccion("Se burla", "B", 8, "Gm C#dim Gm C#dim Bb Eb A A", fuerza=(0.88, 0.96)),
    Seccion("Tonos enteros", "B", 8, "Daug Daug Caug Caug Daug Daug Caug A", fuerza=(0.74, 0.88)),
    Seccion("Se arma de nuevo", "B", 8, "Dm Fm Abm Bm Dm Fm Abm A", fuerza=(0.84, 1.0), pausa=(7, 12, 16)),
    Seccion("Mutante", "Clímax", 8, "Dm Abm Dm Abm Gm C#dim Bb A", fuerza=(1.0,)),
    Seccion("Resistente", "Clímax", 8, "Dm Eb Dm Eb Bb Bdim A A", fuerza=(1.0,)),
    Seccion("Ya no es el mismo", "Resolución", 8, "Dm Abm Dm Abm Daug Daug A A", fuerza=(0.86, 0.74)),
)

TEMA = {
    "Algo cambia": ("", "D5/2! C#5/1 D5/1 r/12", "", "r/8 F#5/2! F5/1 F#5/1 A#5/4", "D5/2! C#5/1 D5/1 F5/2 D5/2 r/8", "r/8 A5/2! G#5/1 A5/1 D6/4", "Ab5/2! G5/1 Ab5/1 B5/2 Ab5/2 r/8", "A5/2! G#5/1 A5/1 C#6/2 E6/2 A5/4! r/4"),
    "El gen equivocado": (
        "D5/2! C#5/1 D5/1 F5/2 D5/2 G#5/4! A5/4", "Ab5/2! G5/1 Ab5/1 B5/2 Ab5/2 D5/4! Eb5/4", "D5/2! C#5/1 D5/1 F5/2 D5/2 A5/2! G#5/1 A5/1 D6/4", "Eb6/2! D6/1 Eb6/1 B5/2 Ab5/2 Eb5/4! r/4",
        "G5/2! F#5/1 G5/1 Bb5/2 G5/2 C#6/4! D6/4", "C#6/2! C6/1 C#6/1 E6/2 C#6/2 G5/4! E5/4", "F5/2! E5/1 F5/1 Bb5/2 D6/2 F6/2! D6/2 Bb5/4", "C#6/2! A5/2 G5/2 E5/2 C#5/4! r/4"),
    "Espinas": (      # se clavan una octava más arriba, y todo sube medio tono
        "D5/1! r/1 D6/1 r/1 A5/1! r/1 F5/1 r/1 D6/2! A5/2 F5/2 D5/2", "Eb5/1! r/1 Eb6/1 r/1 Bb5/1! r/1 G5/1 r/1 Eb6/2! Bb5/2 G5/2 Eb5/2", "E5/1! r/1 E6/1 r/1 B5/1! r/1 G#5/1 r/1 E6/2! B5/2 G#5/2 E5/2", "F5/1! r/1 F6/1 r/1 C6/1! r/1 A5/1 r/1 F6/4! r/4",
        "F6/1! r/1 D6/1 r/1 A5/1! r/1 D6/1 r/1 F5/2! A5/2 D6/2 F6/2", "G6/1! r/1 Eb6/1 r/1 Bb5/1! r/1 Eb6/1 r/1 G5/2! Bb5/2 Eb6/2 G6/2", "G#6/1! r/1 E6/1 r/1 B5/1! r/1 E6/1 r/1 G#5/2! B5/2 E6/2 G#6/2", "A6/2! r/2 C#6/2! r/2 E5/4! r/4"),
    "Se burla": (      # cinco, cinco y seis
        "D6/3! Bb5/2 D6/3! Bb5/2 G5/2! Bb5/2 G5/2", "C#6/3! G5/2 C#6/3! G5/2 E5/2! G5/2 E5/2", "Bb5/3! D6/2 G6/3! D6/2 Bb5/2! D6/2 G5/2", "E6/3! C#6/2 G5/3! E5/2 C#5/4! r/2",
        "F6/3! D6/2 F6/3! D6/2 Bb5/2! D6/2 F5/2", "G6/3! Eb6/2 G6/3! Eb6/2 Bb5/2! Eb6/2 G5/2", "E6/3! C#6/2 A5/3! G5/2 E5/2! G5/2 C#6/2", "A5/5! r/5 E5/2! C#5/2 r/2"),
    "Tonos enteros": ("F#5/8! D5/8", "A#5/4! G#5/4 F#5/8", "G#5/8! E5/8", "C6/4! A#5/4 G#5/8", "D6/8! A#5/8", "F#6/4! E6/4 D6/8", "E6/4! C6/4 G#5/4 E5/4", "C#5/4! E5/4 A5/4! r/4"),
    "Se arma de nuevo": (
        "D5/1! r/7 D5/1! F5/1 r/6", "F5/1! r/3 Ab5/1! r/3 F5/1! Ab5/1 C6/1 r/5", "Ab5/1! B5/1 r/2 Ab5/1! B5/1 r/2 Eb6/1! B5/1 Ab5/1 r/5", "B5/1! D6/1 F#6/1 r/1 B5/1! D6/1 F#6/1 r/1 B5/1! D6/1 F#6/1 r/1 D6/2 B5/2",
        "D6/1! F6/1 A6/1 F6/1 D6/1! A5/1 F5/1 A5/1 D6/1! F6/1 A6/1 F6/1 D6/2! A5/2", "F6/1! C6/1 Ab5/1 C6/1 F6/1! Ab6/1 F6/1 C6/1 Ab5/1! C6/1 F6/1 Ab6/1 F6/2! C6/2", "Ab6/1! Eb6/1 B5/1 Eb6/1 Ab6/1! Eb6/1 B5/1 Eb6/1 Ab5/1! B5/1 Eb6/1 B5/1 Ab5/2! Eb6/2", "E6/2! C#6/2 A5/2 G5/2 E5/4! r/4"),
    "Mutante": (
        "D6/2! C#6/1 D6/1 F6/2 D6/2 G#6/4! A6/4", "Ab6/2! G6/1 Ab6/1 Eb6/2 B5/2 D6/4! Eb6/4", "F6/2! E6/1 F6/1 A6/2 F6/2 D6/2! F6/2 A5/4", "B5/2! Eb6/1 Ab6/1 Eb6/2 B5/2 Ab5/2! B5/2 Eb6/4",
        "G6/2! F#6/1 G6/1 D6/2 Bb5/2 C#6/4! D6/4", "E6/2! D#6/1 E6/1 G6/2 E6/2 C#6/2! E6/2 G5/4", "F6/2! E6/1 F6/1 D6/2 Bb5/2 F5/2! Bb5/2 D6/4", "C#6/2! E6/2 A6/4! G6/2 E6/2 r/4"),
    "Resistente": (      # tres, tres, tres, tres y cuatro
        "D6/3! F6/3 A6/3! F6/3 D6/4", "Eb6/3! G6/3 Bb5/3! Eb6/3 G6/4", "A6/3! F6/3 D6/3! A5/3 F6/4", "G6/3! Eb6/3 Bb5/3! G5/3 Eb6/4", "F6/3! D6/3 Bb5/3! D6/3 F6/4", "F6/3! D6/3 B5/3! D6/3 F6/2! D6/2", "E6/3! C#6/3 A5/3! C#6/3 E6/2! G6/2", "A6/2! r/2 E6/2! r/2 C#6/4! r/4"),
    "Ya no es el mismo": ("D5/2! C#5/1 D5/1 r/12", "r/8 Ab5/2! G5/1 Ab5/1 r/4", "F5/2! E5/1 F5/1 r/12", "r/8 Eb5/2! D5/1 Eb5/1 r/4", "F#5/8! r/8", "r/8 A#4/8", "C#5/6! E5/2 r/8", "r/8 A4/2! G#4/1 A4/1 r/4"),
}
OTRO = {      # lo que podría haber sido, por debajo y torcido
    "El gen equivocado": ("r/8 F4/4 A4/4", "r/8 Eb4/4 B4/4", "r/8 A4/4 F4/4", "r/8 B4/4 Ab4/4", "r/8 D5/4 Bb4/4", "r/8 E4/4 C#5/4", "r/8 D5/4 F4/4", "r/8 E4/2 G4/2 r/4"), "Tonos enteros": ("r/4 A#4/4 F#4/8", "D5/8 A#4/8", "r/4 C5/4 G#4/8", "E5/8 C5/8", "r/4 F#5/4 D5/8", "A#4/8 F#4/8", "C5/8 E5/8", "A4/4! C#5/4 E5/4! r/4"),
    "Mutante": ("A5/8! F5/8", "Eb5/8! B5/8", "A5/8! D5/8", "Eb5/8! Ab5/8", "D5/8! G5/8", "G5/8! E5/8", "D5/8! F5/8", "E5/4! C#5/4 A4/4! r/4"), "Resistente": ("A5/6! F5/6 A5/4", "G5/6! Bb5/6 G5/4", "F5/6! D5/6 A5/4", "Bb5/6! G5/6 Bb5/4", "D5/6! F5/6 D5/4", "B5/6! F5/6 D5/4", "C#5/6! E5/6 G5/4", "E5/2! r/2 A5/2! r/2 E5/4! r/4")}

RUEDA = {
    "Algo cambia": ("", "", "r r R r r r R r r r R r r r R r", "r r R R r r R R r r R R r r R R", "r R R r R r R R r R R r R r R R", "r R R r R r R R r 5 5 r 5 r R R", "r R R R r R R R r 3 3 3 r 5 5 5", "r R R R r 3 3 3 5! r 7 r r r r r"),
    "El gen equivocado": ("r R R R r R R b2+5 r R R R r 5 5 R", "r R R R r R R b2+5 r 3 3 3 r 5 5 R", "r R R R r R R b2+5 r 5 5 5 r 3 3 R", "r R R R r R R 5 r R R 3 r 5 5 5", "r R R R r R R b2+5 r 5 5 5 r 3 3 3", "r R R R r 3 3 3 r 5 5 5 r 3 3 R", "r R R R r 3 3 3 r 5 5 5 r 3 5 R", "r R R R r 3 3 3 5! r 7 r r r r r"),
    "Espinas": ("R! r R+12 r R r R+12 R r R R R+12 r 5 3 R", "R! r R+12 r R r R+12 R r R R R+12 r 5 3 R", "R! r R+12 r R r R+12 R r R R R+12 r 5 3 R", "R! r R+12 r R r R+12 R R! r 3 r 5 r r r", "r R+12 R R r R+12 R R r 5 5 R r 3 3 R", "r R+12 R R r R+12 R R r 5 5 R r 3 3 R", "r R+12 R R r R+12 R R r 5 5 R r 3 3 5", "R! r 3 r 5! r 7 r R+12! r r r r r r r"),
    "Se burla": ("R! r R 5 r R! r R 5 r R! r 3 r 5 r", "R! r R 5 r R! r R 5 r R! r 3 r 5 r", "R! r R 5 r R! r R 5 r 3! r 5 r R+12 r", "R! r R 3 r 5! r 5 3 r R! r r r r r", "R! r R 5 r R! r R 5 r R! r 3 r 5 r", "R! r R 5 r R! r R 5 r R! r 3 r 5 r", "R! r 3 5 r 7! r 5 3 r R! r 3 r 5 r", "R! r R R R r r r r r 5! r 7 r r r"),
    "Tonos enteros": ("R! - - - - - - - r r r r r r r r", "R! - - - - - - - r r r r 3 - - -", "R! - - - - - - - r r r r r r r r", "R! - - - - - - - 3 - - - r r r r", "R! - r r r r R - r r r r R - r r", "R! - r r r r 3 - r r r r R - r r", "R! r r R r r R r 3! r r 3 r r 5 r", "R! r R r 3 r 5 r R+12! r r r r r r r"),
    "Se arma de nuevo": ("R! r r r r r r r R! R r r r r r r", "R! r r r R! r r r R! R R r r r r r", "R! R r r R! R r r R! R R r r r r r", "R! R R r R! R R r R! R R r 3 r 5 r", "R! R R R R! R R R R! R R R 5! 5 3 3", "R! R R R R! R R R R! R R R 5! 5 3 3", "R! R R R 3! 3 3 3 5! 5 5 5 3! 3 R R", "R! R 3 3 5! 5 7 7 R+12! r r r r r r r"),
    "Mutante": ("R! R R R r R R b2+5 r R R R r 5 5 R", "R! R R R r R R b2+5 r 3 3 3 r 5 5 R", "R! R R R r R R b2+5 r 5 5 5 r 3 3 R", "R! R R R r R R 5 r R R 3 r 5 5 5", "R! R R R r R R b2+5 r 5 5 5 r 3 3 3", "R! R R R r 3 3 3 r 5 5 5 r 3 3 R", "R! R R R r 3 3 3 r 5 5 5 r 3 5 R", "R! R R R 3! 3 3 3 5! 5 7 7 r r r r"),
    "Resistente": ("R! R r R! R r R! R r R! R r R! r 5 r", "R! R r R! R r R! R r R! R r 3! r 5 r", "R! R r R! R r 5! 5 r 5! 5 r R! r 5 r", "R! R r R! R r 5! 5 r 5! 5 r 3! r 5 r", "R! R r R! R r 5! 5 r 5! 5 r R! r 3 r", "R! R r R! R r 3! 3 r 3! 3 r R! r 3 r", "R! R r 3! 3 r 5! 5 r 7! 7 r R+12! r 7 r", "R! r r r 3! r r r 5! r r r r r r r"),
    "Ya no es el mismo": ("r r R R r r R r r r r r r r r r", "r r R R r r R r r r r r r r r r", "r r R R r r R r r r r r r r r r", "r r R r r r R r r r r r r r r r", "R! - - - - - - - r r r r r r r r", "R! - - - - - - - r r r r r r r r", "r r R r r r R r r r 5 r r r 3 r", "r r R R r r R R r r 5 5 r r 7 7")}
SUB = {"Algo cambia": ("R! - - - - - - - - - - - - - - -",), "El gen equivocado": ("R! - - - - - - - R - - - - - r r",), "Espinas": ("R! - - - r r r r R - - - r r r r",), "Se burla": ("R! - - r r R! - - r r R! - - - r r",), "Tonos enteros": ("R! - - - - - - - - - - - - - - -",), "Se arma de nuevo": ("R! - - - - - - - - - - - r r r r",), "Mutante": ("R! - - - - - r r R - - - - - r r",), "Resistente": ("R! - r R! - r R! - r R! - r R! - - r",), "Ya no es el mismo": ("R! - - - - - - - - - - - r r r r",)}
MUERDE = {      # la guitarra podrida: cada compás se le cae un pedazo
    "El gen equivocado": en("2468", ("r r r r r r r r R! r R r b2+5! r 5 r", "r r r r r r r r 5! r 5 r 3! r r r")), "Espinas": ("R! r r r R! r r r R! r R r 5! r 3 r", "R! r r r R! r r r R! r R r 5! r 3 r", "R! r r r R! r r r R! r R r 5! r 3 r", "R! r r r R! r r r R! r r r r r r r", "r r R! r r r R! r 5! r r r 3! r r r", "r r R! r r r R! r 5! r r r 3! r r r", "r r R! r r r R! r 5! r r r 3! r r r", "R! r r r 5! r r r R! r r r r r r r"),
    "Se burla": en("23567", ("R! r r R r R! r r R r 5! r 3 r R r", "R! r r 3 r R! r r 3 r 5! r 5 r 3 r")), "Se arma de nuevo": en("4567", ("R! R R r R! R R r R! R R r 3! r r r", "R! r R R r R R r 5! r 5 5 r 3 3 r")),
    "Mutante": ("R! R r R r R R r b2+5! r b2+5 r 5! r r r", "R! R r R r R R r b2+5! r b2+5 r 5! r r r", "R! R r R r R R r 5! r 5 r 3! r r r", "R! R r R r R R r 3! r 3 r 5! r r r", "R! R r R r R R r b2+5! r b2+5 r 5! r r r", "R! R r R r R R r 5! r 5 r 3! r r r", "R! R r R r 3 3 r 5! r 5 r 3! r 5 r", "R! r 3 r 5! r 7 r R! r r r r r r r"),
    "Resistente": en("1245678", ("R! r R R! r R 5! r 5 5! r 5 R! r r r", "R! r R R! r R 5! r 5 3! r 3 R! r r r", "R! r R R! r R 5! r 5 5! r 5 3! r 5 r", "R! r R 3! r 3 5! r 5 7! r 7 R+12! r r r"))}

REPARTO = {      # los genes que se apagan
    "El gen equivocado": {"caja": "2345678", "charles": "14568", "huesos": "2367"}, "Espinas": {"bombo": "1235678", "charles": "5678", "caja": "2468"}, "Se burla": {"charles": "2367", "taikos": "4578"},
    "Mutante": {"bombo": "1235678", "charles": "13567", "huesos": "2468", "taikos": "245678"}, "Resistente": {"charles": "2357", "taikos": "1345678"},
}

FASE2 = Mundo(
    nombre="Final_Fase2", base="", bpm=142, tonica=2, escala=frozenset(ESCALA), titulo="Mutación",
    idea="la misma frase con un gen equivocado, saltando de cuerpo en cuerpo", forma=FORMA, tema=TEMA,
    protagonistas=(
        Linea("ácido", "ácido", lambda c: fi.sint_acido_enfermo(c.p, c.curva({"El gen equivocado": (0.5, 0.8), "Se burla": 0.7, "Algo cambia": (0.3, 0.6)}, 0.4), 340.0, 3600.0), tema("Algo cambia"), puerta=0.74, tema=True),
        Linea("cuerpo de ácido", "ácido", lambda c: fi.sint_acido_enfermo(c.p, c.curva({"El gen equivocado": (0.5, 0.8)}, 0.5), 340.0, 3600.0), tema("El gen equivocado", compases=(0, 4)), puerta=0.78, tema=True),
        Voz("cuerpo de guitarra", "guitarra podrida", lambda nt, d, v: fi.guitarra_podrida(nt.midi, d, v, nt.i % 3, (0,)), octavas(tema("El gen equivocado", compases=(1, 5)), -12), vel=0.92, puerta=0.94, tema=True),
        Frase("cuerpo de moco", "clarinete viscoso", vm.viento("moco", 0.92, 2), tema("El gen equivocado", compases=(2, 6)), tema=True),
        Linea("cuerpo eléctrico", "sintetizador", lambda c: cv.sint_lead("super", 1500.0, 3.0, ataque=0.003, caida=0.12, sosten=0.5, dist=2.2, voces=3, desafino=0.007), tema("El gen equivocado", compases=(3, 7)), puerta=0.80, tema=True),
        Voz("espinas", "hilo de fibrina", lambda nt, d, v: ic.fibrina(nt.midi, max(d, 0.11), v, nt.i % 4), tema("Espinas", "Se arma de nuevo"), vel=0.92, puerta=0.92, tema=True),
        Frase("burla", "trompeta con émbolo", vm.viento("sordina", 0.92, 2), octavas(tema("Se burla"), -12), tema=True),
        Voz("tonos", "coro roto", lambda nt, d, v: fi.coro_roto(nt.midi, d, v, "u", nt.i % 4, 0.14, 0.5), tema("Tonos enteros"), vel=0.88, puerta=1.0, tema=True),
        Linea("mutante", "sintetizador", lambda c: cv.sint_lead("super", 1700.0, 2.8, ataque=0.003, caida=0.14, sosten=0.55, dist=2.6, voces=3, desafino=0.008, vib_cents=14.0), tema("Mutante", "Resistente", "Ya no es el mismo"), puerta=0.84, tema=True),
        Voz("mutante de abajo", "guitarra podrida", lambda nt, d, v: fi.guitarra_podrida(nt.midi, d, v, nt.i % 3, (0,)), octavas(tema("Mutante", "Resistente"), -12), vel=0.88, puerta=0.92),
        Voz("espinas del mutante", "hilo de fibrina", lambda nt, d, v: ic.fibrina(nt.midi, max(d, 0.11), v, nt.i % 4), segunda(tema("Mutante", "Se burla"), 3), vel=0.80, puerta=0.9),
        Voz("lo que era", "piano de juguete", lambda nt, d, v: fi.piano_juguete(nt.midi, v, nt.i % 5, 0.8), escrito(OTRO, 1), vel=0.80, humano=8.0),
        Voz("bajo que rueda", "bajo rodante", lambda nt, d, v: ir.bajo_rodante(nt.midi, max(d, 0.09), v, 0.55), relativa(RUEDA, 31, ESCALA), vel=0.88, puerta=0.95),
        Linea("sub", "sub", lambda c: sint_sub, relativa(SUB, 26, ESCALA), puerta=0.92),
    ),
    secundarios=(
        Acordes("tejido", "coro roto", lambda nt, d, v: fi.coro_roto(nt.midi, d, v, "o", nt.voz, 0.2, 0.5), {"Algo cambia": figura("*---------------", v=0.48), "El gen equivocado": en("1357", figura("*-------*-------", v=0.52)), "Tonos enteros": figura("*---------------", v=0.48), "Se arma de nuevo": figura("*---------------", v=0.52), "Mutante": figura("*-------*-------", v=0.58), "Ya no es el mismo": figura("*---------------", v=0.46)}, entre=(50, 69), n=4, vel=0.54, abre=0.4, cola=0.08),
        Acordes("hélice", "arpegiador", lambda nt, d, v: iv.arpegiador(nt.midi, d, v, 0.55, nt.i % 3), {"El gen equivocado": figura("0..1..2.3..2..1.", "3..2..1.0..1..2.", v=0.5), "Espinas": en("1234", figura("0123.012.3210.32", v=0.5)), "Se burla": figura("0.12.3.21.0.1.2.", "3.21.0.12.3.2.1.", v=0.5), "Tonos enteros": figura("0..1..2..1..0.1.", "2..1..0..1..2.1.", v=0.46), "Se arma de nuevo": figura("0...............", "0...1...........", "0.1.2...........", "0123............", "0123210.........", "0123210321......", "012321032103210.", "0123....", v=0.5), "Mutante": en("2468", figura("0123321001233210", v=0.52)), "Resistente": figura("012012012012.123", "210210210210.321", v=0.52)}, entre=(62, 82), n=4, abre=0.65),
        Acordes("órgano torcido", "órgano mágico", lambda nt, d, v: iv.organo_magico(nt.midi, d, v, nt.voz, 0.8), {"El gen equivocado": figura("..*...*...*...*.", v=0.52), "Espinas": figura("*...*...*.*.*...", "*...*...*...*.*.", v=0.54), "Se burla": figura("*..*.*..*.*.*.*.", v=0.54), "Resistente": figura("*..*..*..*..*...", v=0.58), "Mutante": figura("*.*...*.*...*.*.", v=0.56)}, entre=(52, 68), n=3, vel=0.54, abre=0.4),
        Voz("genes", "célula", lambda nt, d, v: fi.celula(v, nt.i % 10, nt.midi), GEN.en({"El gen equivocado": (1, 3, 5), "Algo cambia": (3, 5, 7), "Mutante": (0, 2, 4, 6), "Ya no es el mismo": (0, 2)}, 62), vel=0.82, puerta=1.0),
        Voz("púas podridas", "guitarra podrida", lambda nt, d, v: fi.guitarra_podrida(nt.midi, max(d, 0.10), v, nt.i % 3, (0, 7)), relativa(MUERDE, 38, ESCALA), vel=0.92, puerta=0.9),
        Linea("gruñido", "gruñido neuro", lambda c: sint_reese(c.p, 400.0, 2600.0, 3.2, 3.0), relativa({"El gen equivocado": lambda i: [(4, 4, "R", 2)] if i % 2 == 0 else [], "Espinas": lambda i: [(12, 4, "R", 4)] if i in (3, 7) else [], "Se burla": lambda i: [(10, 6, "R", 4)] if i in (1, 5) else [], "Mutante": lambda i: [(12, 4, "R", 4)] if i % 2 else [(6, 2, "R", 3)], "Resistente": lambda i: [(12, 4, "5", 2)] if i % 2 else []}, 45, ESCALA), puerta=0.86),
        Voz("metal que se traga", "metal al revés", lambda nt, d, v: fi.metal_al_reves(nt.midi, d, v, nt.i % 3), relativa({"Tonos enteros": lambda i: [(0, 16, "R!")] if i % 2 else [], "Espinas": lambda i: [(8, 8, "R!")] if i == 3 else [], "Resistente": lambda i: [(0, 12, "R!")] if i in (3,) else []}, 45, ESCALA), vel=0.9, puerta=1.0),
    ),
    percusion=arregla((
        Golpes("bombo", "bombo", fijo(bombo("psy")), {"Algo cambia": gol("0000 0000 1000 1010 1010 1011 1111 1110"), "El gen equivocado": gol("1111 1111 1111 1112 1111 1111 1111 1110"), "Espinas": gol("1111 1111 1111 1100 1111 1111 1111 1110"), "Se burla": ("X....X....X...X.", "X....X....X...X.", "X....X....X.X...", "X....X....X.....", "X....X....X...X.", "X....X....X...X.", "X....X....X.X.X.", "X....X....X.X..."), "Tonos enteros": gol("1000 0000 1000 0000 1000 1000 1010 1100"), "Se arma de nuevo": gol("1000 1010 1111 1111 1111 1111 hhhh 1100"), "Mutante": gol("1111 1112 1111 1112 1111 1112 1111 1110"), "Resistente": ("X..X..X..X..X...",) * 6 + ("X..X..X..X..X.X.", "X...X...X......."), "Ya no es el mismo": gol("1010 1000 1010 0000 1000 0000 1010 1111")}, bombo=True),
        Golpes("caja", "caja", lambda v, k: caja("industrial", k % 4) * v, {"El gen equivocado": gol("0101 0101 0101 0103 0101 0101 0101 0170"), "Espinas": gol("0101 0101 0101 0070 0101 0101 0101 0070"), "Se burla": ("...X....X....X..", "...X....X....X..", "...X....X....X..", "...X....X.xxxx..", "...X....X....X..", "...X....X....X..", "...X....X....XXX", "...X....X......."), "Se arma de nuevo": gol("0000 0000 0001 0101 0101 0101 aaaa 7700"), "Mutante": gol("0101 010U 0101 0117 0101 010U 0101 1170"), "Resistente": ("...X.....X....X.", "...X.....X....X.", "...X.....X....X.", "...X.....X..XXXX", "...X.....X....X.", "...X.....X....X.", "..XX..XX..XX..XX", "..X...X...X.....")}, pan=0.03),
        Golpes("charles", "platillo", lambda v, k: platos("abierto" if v > 0.95 else "cerrado") * v, {"El gen equivocado": gol("vvvv vvvv vvvv v000 vvvv vvvv vvvv 0000"), "Espinas": gol("4444 4444 4444 0000 vvvv vvvv vvvv 0000"), "Se burla": ("x.x.xx.x.xx.x.x.",), "Mutante": gol("vvvv 4v4v vvvv 4v00 vvvv 4v4v vvvv 0000"), "Resistente": ("x.Xx.Xx.Xx.Xx.X.",), "Se arma de nuevo": gol("0000 0000 4040 4444 4444 4444 vvvv 0000")}, pan=0.3),
        Golpes("huesos", "huesos", lambda v, k: ic.huesos(v, k % 8), {"El gen equivocado": gol("b8b8 8b8b b8b8 7000 b8b8 8b8b b8b8 7000"), "Espinas": gol("yyyy yyyy yyyy 7000 yyyy yyyy 7777 0000"), "Mutante": gol("8b8b b8b8 8b8b 7777 8b8b b8b8 8b8b 0000"), "Ya no es el mismo": gol("0050 0000 0005 0000 0500 0000 0050 0005"), "Algo cambia": gol("0000 0050 0005 0050 0505 5050 5555 7770")}, pan=-0.35, zigzag=0.3),
        Golpes("mitosis", "célula", lambda v, k: fi.celula(v, k % 10, (62, 68, 65, 74)[k % 4]), {"Algo cambia": gol("1000 0010 1000 0101 1010 0101 a0a0 7700"), "Se burla": ("..x....x....x..x",), "Tonos enteros": gol("0050 0005 0500 0050 5000 0505 5050 7770"), "Se arma de nuevo": gol("0000 0050 0505 5555 8888 8888 7777 7700"), "Resistente": ("..x..x..x..x..xx",), "Ya no es el mismo": gol("0010 0000 0100 0000 0001 0000 0010 0000")}, zigzag=0.6),
        Golpes("taikos", "taiko", lambda v, k: ic.taiko((29, 36, 33)[k % 3], v, k % 6), {"Se burla": ("X....X....X.x...", "X....X....X.x.x.", "X....X....X.x...", "X..x.X..x.XxXxXx"), "Mutante": gol("1005 1050 1005 1077 1005 1050 a0a0 7700"), "Resistente": ("X.xX.xX.xX.xX...", "X.xX.xX.xX.xX.xx", "X.xX.xX.xX.xX...", "X.xX.xX.xX.xXXXX"), "Se arma de nuevo": gol("0000 0000 0000 0004 0004 0014 0a0a 7700")}, zigzag=0.35),
        Golpes("fallos", "glitch", lambda v, k: im.glitch(v, k % 6), {"El gen equivocado": gol("0005 0050 0500 5050 0005 0050 5500 0000"), "Se arma de nuevo": gol("0a00 00a0 000a 0a0a a0a0 0a0a aaaa 0000"), "Mutante": gol("00a0 0a00 000a b0b0 0a00 00a0 a0a0 0000"), "Algo cambia": gol("000a 0000 0a00 0000 00a0 000a 0b0b 0000"), "Ya no es el mismo": gol("000b 0000 0b00 0000 00b0 0000 0b00 00bb")}, zigzag=0.7),
        Golpes("platos", "platillo", lambda v, k: im.plato_banda("golpe", v, k % 4), {**{(s, 0): "X..............." for s in ("El gen equivocado", "Espinas", "Se burla", "Mutante", "Resistente")}, ("Mutante", 4): "X...............", ("Resistente", 4): "X..............."}, pan=-0.1),
    ), REPARTO),
    motivo=GEN,
    registro={"ácido": (48, 92), "guitarra podrida": (36, 84), "clarinete viscoso": (55, 92), "sintetizador": (55, 96), "hilo de fibrina": (52, 96), "trompeta con émbolo": (54, 84), "coro roto": (43, 92), "piano de juguete": (60, 98), "bajo rodante": (28, 62), "sub": (24, 50), "arpegiador": (55, 100), "órgano mágico": (45, 80), "célula": (54, 86), "gruñido neuro": (40, 68), "metal al revés": (43, 70)},
    ambiente=(
        fondo("castillo", "castillo", lambda c: fi.castillo(c.p.n, 3, 10, 0.8), 0.5),
        sucesos("huesos que crecen", "lejos", *((s, cc, p, (lambda k=k: fi.necrosis(1.2, 0.8, k)), 0.6, pan) for k, (s, cc, p, pan) in enumerate((("Algo cambia", 0, 8, 0.6), ("Algo cambia", 2, 0, -0.6), ("Tonos enteros", 1, 0, 0.7), ("Tonos enteros", 3, 8, -0.7), ("Tonos enteros", 5, 0, 0.5), ("Ya no es el mismo", 1, 0, -0.6), ("Ya no es el mismo", 4, 8, 0.7)))),
                *((s, cc, p, x, 0.6, pan) for s, cc, p, x, pan in (("Algo cambia", 2, 0, lambda: fi.portal(1.6, 0.8, 8, 56), 0.0), ("Tonos enteros", 0, 0, lambda: iv.voz_eterea(66, 2.4, 0.8, "u", "a", 1)[::-1].copy(), -0.5), ("Tonos enteros", 4, 0, lambda: iv.voz_eterea(70, 2.4, 0.8, "u", "a", 2)[::-1].copy(), 0.5), ("Ya no es el mismo", 5, 0, lambda: iv.voz_eterea(66, 2.4, 0.7, "u", "a", 0)[::-1].copy(), 0.4)))),
        Golpes("latido", "latido", lambda v, k: ic.latido(v, k % 2), {"Algo cambia": ("X..x............", "X..x............", "X..x...X..x.....", "X..x...X..x....."), "Tonos enteros": ("X..x............", "X....x..........", "X..x............", ""), "Ya no es el mismo": ("X..x............", "", "X....x..........", "")}),
    ),
    climax=(
        llega("El gen equivocado", lambda s: fi.portal(s, 0.9, 9, 50), 12.0, 0.4, golpe=lambda: [hondo(26, 1.2, 1, 0.42), (im.descarga(0.9, 1, 0.5), 0.25)], redoble=lambda v, k: caja("industrial", k % 4) * v, patron=("........x.x.xxxx",), gr=0.3),
        llega("Espinas", None, golpe=lambda: [hondo(26, 1.0, 2, 0.4), (ic.fibrina(50, 0.8, 1.0, 1), 0.3)]),
        llega("Se burla", None, golpe=lambda: [hondo(31, 1.0, 3, 0.4), (iv.mordisco(1.0, 1), 0.35)]),
        llega("Tonos enteros", None, golpe=lambda: [hondo(26, 2.4, 4, 0.42), (fi.campana_rajada(50, 1.0, 1), 0.3)]),
        llega("Se arma de nuevo", None, golpe=lambda: [hondo(26, 1.2, 5, 0.4), (fi.celula(1.0, 3, 50), 0.4)]),
        llega("Mutante", None, golpe=lambda: [hondo(26, 1.6, 6, 0.52), (im.lamina(1.0, 2, 1.6), 0.2), (im.descarga(1.0, 2, 0.7), 0.3)]),
        llega("Resistente", lambda s: im.plato_banda("golpe", 0.9, 3)[:int(s * 44100)][::-1], 8.0, 0.35, golpe=lambda: [hondo(26, 1.4, 7, 0.5), (fi.campana_rajada(38, 1.0, 3), 0.35)]),
        llega("Ya no es el mismo", None, golpe=lambda: [hondo(26, 2.0, 8, 0.4)]),
        llega("Algo cambia", lambda s: fi.portal(s, 0.6, 10, 50), 10.0, 0.22),
    ),
    mesa={
        "ácido": canal(M, 0.0, None, hueco=(200, 9000), sala=-14, eco=-16, tema=True), "cuerpo de ácido": canal(M, 0.0, None, hueco=(200, 9000), sala=-16, eco=-18, tema=True), "cuerpo de guitarra": canal(M, 0.0, "guitarra", eco=-20, tema=True), "cuerpo de moco": canal(M, 0.0, "clarinete", sala=-12, eco=-20, tema=True), "cuerpo eléctrico": canal(M, 0.0, "lead", eco=-20, tema=True), "espinas": canal(M, 0.0, None, hueco=(280, 10500), sala=-13, eco=-18, tema=True), "burla": canal(M, 0.0, "trompeta", hueco=(300, 10000), sala=-13, eco=-20, tema=True), "tonos": canal(M, 0.0, "coro", hueco=(180, 9000), ancho=1.1, sala=-6, eco=-16, cede=0, tema=True), "mutante": canal(M, 0.0, "lead", eco=-20, tema=True),
        "mutante de abajo": canal(M, -4.0, "guitarra", hueco=(150, 5500), pan=-0.2, cede=2), "espinas del mutante": canal(M, -6.0, None, hueco=(300, 9000), pan=0.35, sala=-13, cede=3), "lo que era": canal(M, -5.0, None, hueco=(500, 12000), pan=-0.35, sala=-9, eco=-14),
        "bajo que rueda": canal(B, 0.0, "bajo", hueco=(48, 3200), bombeo=0.55), "sub": canal(B, -4.5, "sub", hueco=(26, 82), bombeo=0.7),
        "tejido": canal(R, -6.0, "coro"), "hélice": canal(R, -5.5, "arpegio"), "órgano torcido": canal(R, -6.0, "pad", hueco=(200, 6500)), "genes": canal(R, -4.5, None, hueco=(200, 9000), sala=-12, eco=-14, pico=15),
        "bombo": canal(P, 1.0, "bombo"), "caja": canal(P, -0.5, "caja", hueco=(140, 10000), sala=-16), "charles": canal(P, -9.5, "agudos", hueco=(3500, 14000)), "huesos": canal(P, -5.5, "madera"), "mitosis": canal(P, -3.5, None, hueco=(180, 9000), sala=-13, pico=15), "taikos": canal(P, -2.0, "tambor", hueco=(48, 7000), sala=-14), "fallos": canal(P, -7.0, None, hueco=(600, 9500), sala=-18, eco=-18), "platos": canal(P, -3, "platos", hueco=(900, 13500)),
        "púas podridas": canal(C, 0.0, None, hueco=(80, 5400), eq=((130, 1.5, 0.9), (500, -2.0, 0.8)), ancho=0.7, sala=-22, bombeo=0.3, cede=4), "gruñido": canal(C, -2.5, None, hueco=(240, 4800), pan=-0.2, sala=-20, cede=4), "metal que se traga": canal(C, -2.0, "trombon", hueco=(100, 6000), sala=-10, cede=3), "llegadas": canal(C, 0.0, "llegadas"),
        "castillo": canal(A, -8.0, None, hueco=(45, 7000), ancho=1.3, sala=-14, cede=4), "lejos": canal(A, -4.5, None, hueco=(150, 9000), sala=-4, eco=-12, cede=2), "latido": canal(A, -7.0, None, hueco=(34, 1200), ancho=0.0, sala=-18, cede=0),
    },
    cortes={("El gen equivocado", 3): "############....", ("El gen equivocado", 7): "############....", ("Espinas", 3): "############....", ("Espinas", 7): "############....", ("Se burla", 3): "##############..", ("Mutante", 3): "#######.########", ("Mutante", 7): "############....", ("Resistente", 7): "###.###.####...."},
    espacio=Espacio(salas={A: (3.4, 5000), R: (2.0, 6500), M: (1.7, 7500), B: (0.3, 1500), P: (0.8, 8500), C: (0.9, 7000)}, resonancias=((146, 0.6, 2), (415, 0.6, 2)), eco=3, bombeo=0.12, antes=0.018),
)
