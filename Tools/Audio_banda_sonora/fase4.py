"""
HOMÚNCULO, FASE 4: COLAPSO CELULAR (174 BPM, de Re menor a Re mayor). 96 compases, 2 min 12 s.

Se está muriendo y tiene miedo. Hay dos ideas y pelean: el suspiro del Homúnculo, que se derrite por semitonos, y el tema del mapa del cuerpo
(Re-Fa-La-Re-Do-La), que primero es un recuerdo, luego lo van trayendo los cuatro sistemas, cada uno con sus instrumentos ya sanos, y al final
gana en Re mayor con el reino entero. En «Casi en paz» el suspiro se oye en mayor, una sola vez.
"""
import compositor_v7 as cv
import instrumentos_circulatorio as ic
import instrumentos_final as fi
import instrumentos_mundos as im
import instrumentos_nervioso as iv
import instrumentos_respiratorio as ir
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Voz, escrito, fijo, mas, relativa, tema
from generar_musica_adaptativa import bombo, caja, sint_reese, sint_sub
from mesa_mundos import Espacio
from taller import al_reves, arregla, callan, canal, en, figura, fondo, gol, hondo, llega, octavas, sucesos

ESCALA = {2, 4, 5, 7, 9, 10, 1}
HEROE = Motivo((0, 4, 6, 8, 12, 14), (4, 2, 2, 4, 2, 2), "R! 3 5 R+12! 7 5")

FORMA = (
    Seccion("Se derrite", "Intro", 8, "Dm Dm Bb Bb Gm Gm A A", fuerza=(0.80, 0.94)),
    Seccion("Pedazos", "A", 8, "Dm Bb Gm A Dm Bb Eb A", fuerza=(0.93, 0.98)),
    Seccion("Necrosis", "B", 8, "Dm Dm Fm Fm Dm Dm A A", fuerza=(0.92, 0.97)),
    Seccion("Alguien recuerda", "B", 8, "Dm F C Gm Dm Bb C A", fuerza=(0.78, 0.92)),
    Seccion("Cuatro orbes", "A", 8, "Dm Bb F C Dm Bb C A", fuerza=(0.93, 0.99)),
    Seccion("No quiere morir", "B", 8, "Dm Eb Dm Eb Gm Bbm A A", fuerza=(0.95, 1.0)),
    Seccion("El rayo", "B", 8, "A A A A Bb Bb A A", fuerza=(0.82, 1.0), pausa=(7, 4, 16)),
    Seccion("El reino entero", "Clímax", 8, "D G Bm A D G Em A", fuerza=(1.0,)),
    Seccion("Amanece", "Clímax", 8, "G A F#m Bm G A D D", fuerza=(1.0,)),
    Seccion("Casi en paz", "B", 8, "D Bm G A F#m Bm G A", fuerza=(0.72, 0.80)),
    Seccion("Todavía late", "A", 8, "Dm Bb Gm A Dm Bb Eb A", fuerza=(0.94, 0.98)),
    Seccion("Se derrite otra vez", "Resolución", 8, "Dm Dm Bb Bb Gm Gm A A", fuerza=(0.88, 0.78)),
)

TEMA = {
    "Se derrite": ("D5/12! C#5/4", "C5/10! r/6", "Bb4/12! A4/4", "Ab4/8 F4/8", "G4/12! F#4/4", "F4/8 D4/8", "E4/8! G4/8", "C#5/4! E5/4 A5/4! r/4"),
    "Pedazos": (
        "D6/2! C#6/1 D6/1 r/2 A5/2 F5/2! E5/1 F5/1 r/2 D5/2", "D6/2! C6/1 D6/1 r/2 Bb5/2 F5/2! D5/1 F5/1 Bb5/4", "G5/2! F#5/1 G5/1 r/2 Bb5/2 D6/2! C#6/1 D6/1 r/2 G6/2", "E6/2! C#6/2 A5/2 G5/2 E5/4! r/4",
        "F6/2! E6/1 F6/1 r/2 D6/2 A5/2! G#5/1 A5/1 r/2 D6/2", "F6/2! D6/1 Bb5/1 F5/2 Bb5/2 D6/2! F6/1 D6/1 Bb5/4", "G6/2! Eb6/1 Bb5/1 G5/2 Bb5/2 Eb6/2! G6/1 Eb6/1 Bb5/4", "C#6/2! E6/2 A5/2! C#6/2 E5/4! r/4"),
    "Necrosis": ("A5/6! G#5/2 A5/4 D5/4", "F5/6! E5/2 D5/8", "C6/6! B5/2 C6/4 F5/4", "Ab5/6! G5/2 F5/8", "D6/6! C#6/2 D6/4 A5/4", "F6/6! E6/2 D6/8", "C#6/4! A5/4 E5/4 G5/4", "E5/8! C#5/4 r/4"),
    "Alguien recuerda": (      # el tema del mapa, de memoria
        "D5/4! F5/2 A5/2 D6/6! C6/2", "C6/4! A5/4 F5/8", "C5/4! E5/2 G5/2 C6/4! Bb5/2 G5/2", "Bb5/4! G5/4 D5/8", "D5/4! F5/2 A5/2 D6/4! E6/2 F6/2", "D6/4! Bb5/4 F5/8", "C5/4! E5/2 G5/2 C6/4! D6/2 E6/2", "C#6/6! E6/2 A5/4! r/4"),
    "Cuatro orbes": (
        "D5/4! F5/2 A5/2 D6/4! C6/2 A5/2", "Bb5/4! D6/2 F6/2 D6/4! Bb5/4", "F5/4! A5/2 C6/2 F6/4! E6/2 C6/2", "G5/4! C6/2 E6/2 G6/4! E6/4", "A5/4! D6/2 F6/2 A6/4! G6/2 F6/2", "D6/4! F6/2 Bb5/2 D6/4! F6/4", "C6/4! E6/2 G6/2 E6/4! C6/4", "E6/4! C#6/2 E6/2 A5/4! r/4"),
    "No quiere morir": (
        "D6/1! D6/1 C#6/1 D6/1 A6/2! F6/2 D6/1! D6/1 C#6/1 D6/1 A5/4", "Eb6/1! Eb6/1 D6/1 Eb6/1 Bb5/2! G5/2 Eb6/1! Eb6/1 D6/1 Eb6/1 G6/4", "F6/1! F6/1 E6/1 F6/1 D6/2! A5/2 F6/1! F6/1 E6/1 F6/1 A6/4", "G6/1! G6/1 F#6/1 G6/1 Eb6/2! Bb5/2 G5/1! G5/1 F#5/1 G5/1 Bb5/4",
        "Bb5/1! D6/1 G6/1 D6/1 Bb5/1! G5/1 D5/1 G5/1 Bb5/2! D6/2 G6/4", "Db6/1! F6/1 Bb5/1 F5/1 Db6/1! F6/1 Bb5/1 F5/1 Db6/2! Bb5/2 F5/4", "E6/1! G6/1 E6/1 C#6/1 A5/1! C#6/1 E6/1 G6/1 E6/1! C#6/1 A5/1 G5/1 E5/1! G5/1 A5/1 C#6/1", "E6/2! r/2 C#6/2! r/2 A5/4! r/4"),
    "El rayo": (      # cuatro orbes: cuatro escalones
        "A4/4! C#5/2 E5/2 A5/4! r/4", "C#5/4! E5/2 A5/2 C#6/4! r/4", "E5/4! A5/2 C#6/2 E6/4! r/4", "A5/4! C#6/2 E6/2 A6/4! r/4", "Bb5/2! D6/2 F6/2 D6/2 Bb5/2! D6/2 F6/2 Bb5/2", "D6/2! F6/2 Bb5/2 F6/2 D6/2! F6/2 Bb5/2 D6/2",
        "C#6/1! E6/1 A5/1 E6/1 C#6/1! E6/1 A5/1 E6/1 C#6/1! E6/1 A6/1 E6/1 C#6/1! E6/1 A6/1 E6/1", "A6/4! r/12"),
    "El reino entero": ("D5/4! F#5/2 A5/2 D6/4! C#6/2 A5/2", "B5/6! D6/2 G6/8!", "F#6/4! D6/2 F#6/2 B5/4! D6/4", "C#6/6! E6/2 A5/8!", "D6/4! F#6/2 A6/2 F#6/4! D6/4", "G6/6! F#6/2 D6/4! B5/4", "E6/4! G6/2 E6/2 B5/4! E6/4", "C#6/4! E6/4 A6/4! r/4"),
    "Amanece": ("B5/4! D6/4 G6/6! F#6/2", "E6/6! C#6/2 A5/4! E6/4", "F#6/6! E6/2 C#6/4! A5/4", "D6/6! C#6/2 B5/8!", "G6/4! F#6/2 D6/2 B5/4! D6/4", "E6/4! F#6/2 E6/2 C#6/4! E6/4", "D6/4! F#6/2 A6/2 D6/4! C#6/2 A5/2", "D6/12! r/4"),
    "Casi en paz": ("F#5/12! E5/4", "D5/6! C#5/2 B4/8", "B5/6! A5/2 G5/6! F#5/2", "E5/8! C#5/8", "A5/12! G#5/4", "F#5/6! E5/2 D5/8", "B4/4! D5/4 G5/8", "C#5/8! E5/4 r/4"),
    "Todavía late": ("D6/3! C#6/1 D6/2 F6/2 A5/4! D6/4", "Bb5/3! A5/1 Bb5/2 D6/2 F6/4! D6/4", "G6/3! F#6/1 G6/2 D6/2 Bb5/4! G5/4", "E6/3! D6/1 C#6/2 A5/2 E5/4! r/4", "F6/3! E6/1 F6/2 A6/2 D6/4! A5/4", "D6/3! C#6/1 D6/2 F6/2 Bb5/4! F5/4", "Eb6/3! D6/1 Eb6/2 G6/2 Bb5/4! G5/4", "C#6/3! B5/1 C#6/2 E6/2 A5/4! r/4"),
    "Se derrite otra vez": ("D5/12! C#5/4", "r/8 A4/8", "F5/8! D5/8", "r/8 Bb4/8", "G4/12! A4/4", "Bb4/8 D5/8", "E5/8! C#5/8", "A4/8! r/8"),
}
CONTRA = {      # la otra idea, siempre debajo de la que manda
    "Alguien recuerda": ("A4/8! F4/8", "A4/8 C5/8", "G4/8! E4/8", "D5/8 Bb4/8", "F4/8! A4/8", "Bb4/8 D5/8", "G4/8! C5/8", "E5/8! C#5/4 r/4"), "Cuatro orbes": ("F4/8! A4/8", "D5/8! F5/8", "A4/8! C5/8", "E5/8! C5/8", "D5/8! F5/8", "Bb4/8! D5/8", "C5/8! E5/8", "C#5/8! E5/4 r/4"),
    "El reino entero": ("F#4/8! A4/8", "D5/8! B4/8", "D5/8! F#5/8", "E5/8! C#5/8", "A4/8! D5/8", "B4/8! G4/8", "G4/8! B4/8", "E5/4! C#5/4 E5/4! r/4"), "Amanece": ("D5/6! E5/2 D5/8!", "C#5/6! D5/2 E5/8!", "A4/6! B4/2 C#5/8!", "F#5/6! E5/2 D5/8!", "B4/6! C#5/2 D5/8!", "E5/6! D5/2 C#5/8!", "F#5/6! G5/2 A5/8!", "F#5/12! r/4"),
    "Casi en paz": ("r/8 A4/8", "F#4/8 D4/8", "r/8 D5/8", "C#5/8 A4/8", "r/8 C#5/8", "D5/8 F#4/8", "D4/8 B4/8", "E4/8 A4/4 r/4"), "Todavía late": ("D4/4! F4/2 A4/2 D5/4! C5/2 A4/2", "Bb4/8! F4/8", "G4/4! Bb4/2 D5/2 G5/4! F5/2 D5/2", "C#5/8! E5/4 r/4", "D4/4! F4/2 A4/2 D5/4! C5/2 A4/2", "F5/8! D5/8", "Bb4/8! G4/8", "E5/8! C#5/4 r/4")}

SUB = {
    "Se derrite": ("R! - - - - - - - - - - - - - - -",), "Pedazos": ("R! - - - r r r r r r R - - - r r", "R! - - - r r r r R - - - 5 - r r"), "Necrosis": ("R! - - - - - r r r r R - - - r r", "R! - - - - - - - 5 - - - r r r r"), "Alguien recuerda": ("R! - - - - - - - - - - - r r r r",), "Cuatro orbes": ("R! - - - r r R - - - r r R - - -", "R! - - - r r r r R - - - 5 - r r"),
    "No quiere morir": ("R! - - - r r r r r r R! - - - r r", "R! - - - r r r r R! - - - 5 - r r"), "El rayo": ("R! - - - - - - - R - - - - - - -",), "El reino entero": ("R! - - - - - r r R - - - 5 - - -", "R! - - - - - r r R - - - 3 - 5 -"), "Amanece": ("R! - - - - - r r R - - - 5 - - -", "R! - - - - - r r 5 - - - 3 - R -"), "Casi en paz": ("R! - - - - - - - - - - - - - - -",), "Todavía late": ("R! - - - r r R - - - r r R - - -", "R! - - - r r r r R - - - 5 - r r"), "Se derrite otra vez": ("R! - - - - - - - - - - - - - - -",)}
ELECTRICO = {
    "Pedazos": ("R! r R R r r R r 5 r R r r 3 r R", "R! r R R r r R r 3 r R r r r 5 r", "R! r R R r r 5 r R+12 r r R r 5 r 3", "R! r R r 3 r 5 r R! r r r r r r r", "R! r R R r r R r 3 r 5 r r R r 5", "R! r R R r r 5 r R+12 r 5 r 3 r R r", "R! r R R r r R r 5! r 5 r 3 r 5 r", "R! r 3 r 5 r 7 r R+12! r r r r r r r"),
    "Cuatro orbes": ("R! r R r 5 r R+12 r R r 5 r 3 r R r", "R! r R r 5 r R+12 r R r 5 r 3 r 5 r", "R! r R r 5 r R+12 r R r 5 r 3 r 5 r", "R! r R r 5 r R+12 r R r 5 r 3 r 2 r", "R! r R R 5 r 5 5 R+12 r 5 r 3 r R r", "R! r R R 5 r 5 5 R+12 r 5 r 3 r 5 r", "R! r R R 5 r 5 5 R+12 r 5 r 3 r 5 r", "R! r R r 3 r 5 r R! r r r r r r r"),
    "No quiere morir": ("R! R R r R r R r 5 5 r R R r 3 r", "R! R R r R r 3 r 5! r 5 r 3 r R r", "R! R R r R r 5 r R+12! r 5 5 r 3 R r", "R! R R r R r 3 r 5! r 5 r 3 r R r", "R! R R r 3 r 3 r 5! 5 r 5 R+12 r 5 r", "R! R R r 3 r 3 r 5! 5 r 5 R+12 r 5 r", "R! r R R 3! r 3 3 5! r 5 5 7! r 7 7", "R! r r r 3! r r r 5! r r r r r r r"),
    "El reino entero": ("R! r R R 5 r R+12 r R r R R 5 r 7 r", "R! r R R 5 r R+12 r R r R R 3 r 5 r", "R! r R R 5 r R+12 r 5 r 5 5 3 r R r", "R! r R R 5 r 3 r R! r R R 5 r 7 r", "R! r R R 5 r R+12 r R r R R 5 r 3 r", "R! r R R 5 r R+12 r 5 r 5 5 3 r 2 r", "R! r R R 5 r R+12 r R r R R 3 r 5 r", "R! r R r 3 r 5 r R+12! r r r r r r r"),
    "Amanece": ("R! - R R 5 - R+12 - R! - R R 3 - 5 -", "R! - R R 5 - R+12 - R! - R R 3 - 5 -", "R! - R R 5 - R+12 - 5! - 5 5 3 - R -", "R! - R R 5 - R+12 - R! - 3 3 5 - R+12 -", "R! - R R 5 - R+12 - R! - R R 3 - 5 -", "R! - R R 5 - R+12 - 5! - 5 5 7 - 5 -", "R! - R R 5 - R+12 - R! - R R 5 - 3 -", "R! - - - - - - - - - - - r r r r"),
    "Todavía late": ("R! R r R R r R r 5 r R r R 3 r R", "R! R r R R r R r 3 r R r R r 5 r", "R! R r R R r 5 r R+12 r r R R 5 r 3", "R! R r R 3 r 5 r R! r r r r r r r", "R! R r R R r R r 3 r 5 r R R r 5", "R! R r R R r 5 r R+12 r 5 r 3 r R r", "R! R r R R r R r 5! r 5 r 3 r 5 r", "R! R r 3 5 r 7 r R+12! r r r r r r r"),
    "Casi en paz": ("R! - - - - - - - 5 - - - - - r r", "R! - - - - - - - 3 - - - - - r r", "R! - - - - - - - 5 - - - - - r r", "R! - - - - - - - - - - - r r r r", "R! - - - - - - - 5 - - - - - r r", "R! - - - - - - - 3 - - - - - r r", "R! - - - - - - - 5 - - - - - r r", "R! - - - - - - - 5 - - - r r r r")}


def _muerde(*compases):
    sale = [[(float(a), float(b), g, int(m)) for a, b, g, m in (x.split(".") for x in c.split())] for c in compases]
    return lambda i: sale[i % len(sale)]


NEURO = {
    "Se derrite": _muerde("", "8.8.R.0", "", "8.8.R.1", "0.16.R.0", "0.16.R.1", "0.8.R.2 8.8.R.2", "0.4.R!.4 4.4.R!.4 8.4.R!.3"), "Pedazos": _muerde("4.2.R!.3 8.2.R.3 12.4.R.4", "4.4.R!.2 10.2.3.3 12.4.5.1", "4.2.R!.3 6.2.R+12.3 12.4.5.4", "0.2.R!.3 6.2.5.3 8.4.R!.4", "4.4.R!.4 10.2.R.3 13.3.7.0", "4.2.R!.3 8.4.3.2 12.4.R.4", "0.4.R!.1 4.4.3.1 8.4.5.1 12.4.R+12.4", "0.4.R!.3 8.4.R.4"),
    "Necrosis": _muerde("0.6.R!.1 8.3.R.0 12.4.R.2", "0.6.R!.1 8.8.5.2", "0.6.R!.0 6.2.R.3 10.6.R.4", "0.8.R!.2 8.4.R!.3", "0.6.R!.1 8.3.3.0 12.4.5.3", "0.6.R!.1 8.3.5.3 12.4.3.2", "0.4.R!.2 4.4.3.2 8.8.5.4", "0.8.R!.4 8.4.R!.3"),
    "No quiere morir": _muerde("4.2.R!.3 7.1.R.0 8.2.5.3 12.4.R.4", "4.2.R!.3 6.2.3.3 8.4.5.2 13.3.R.0", "4.2.R!.3 7.1.R.0 8.4.R+12.4 12.4.5.2", "4.2.R!.3 6.2.3.3 8.4.5.2 13.3.R.0", "4.4.R!.4 8.2.3.3 12.4.5.4", "4.4.R!.2 8.4.5.2 12.4.R+12.4", "0.4.R!.2 4.4.3.2 8.4.5.2 12.4.7.4", "0.4.R!.4 4.4.3.4 8.4.R!.3"),
    "El rayo": _muerde("", "", "0.16.R.0", "0.16.R.1", "0.8.R!.1 8.8.R.2", "0.8.R!.2 8.8.R.4", "0.4.R!.4 4.4.R!.4 8.4.R!.4 12.4.R!.4", "0.4.R!.3"), "Todavía late": _muerde("4.2.R!.3 8.2.R.3 12.4.R.4", "4.4.R!.2 10.2.3.3 12.4.5.1", "0.3.R!.0 4.4.R.2 11.5.5.1", "0.2.R!.3 6.2.5.3 8.4.R!.4", "4.4.R!.4 10.2.R.3 13.3.7.0", "0.3.R!.0 4.4.3.2 12.4.R.4", "0.4.R!.1 4.4.3.1 8.4.5.1 12.4.R+12.4", "0.4.R!.3 8.4.R.4")}
RIFF = {
    "Pedazos": ("r r r r R! r r R r R R r 5! r r r", "r r r r R! r r R r R R r 3! r r r", "r r r r R! r r R R! r r R r r R r", "R! r R R r R R r 5! r r r r r r r", "r r r r R! r R R r R r r 3! r 5 r", "r r r r R! r r R R! r R r 3! r r r", "R! r r R r R 3! r r 3 r 3 5! r r r", "R! r R R 5! r 5 5 R! r r r r r r r"),
    "Necrosis": ("R! r r r r r R R R! r r r r r r r", "R! r r r r r R R 5! r r r r r r r", "R! r r r r r R R R! r R R r r r r", "R! r r r r r R r 3! r r r R! r r r", "R! r r r r r R R 3! r r r r r 5 5", "R! r r r r r R R 5! r r r 3! r r r", "R! r r r 3! r r r 5! r 5 5 r 5 5 r", "R! r r r r r R R R! r r r r r r r"),
    "No quiere morir": ("R! R R r R R r R 5! 5 5 r R! r 3 r", "R! R R r R R r R 3! 3 3 r 5! r r r", "R! R R r R R r R 5! r 5 5 R! r r R", "R! R R r R R r R 3! 3 3 r 5! r r r", "R! R R r 3! 3 3 r 5! 5 5 r R! r r r", "R! R R r 3! 3 3 r 5! 5 5 r R! r r r", "R! R r R 3! 3 r 3 5! 5 r 5 7! r 7 r", "R! r r r 3! r r r 5! r r r r r r r"),
    "Cuatro orbes": en("5678", ("R! - - r R! - r r 5! - - r 5! - r r", "R! - - r R! - r r 5! - - r 3! - r r")), "Todavía late": en("1235678", ("R! r r R r R R r r r R! r 5! r r r", "R! r r R r R R r r r R! r 3! r r r", "R! r r R r R R r r r R! r 5! r 3 r", "R! r R R r R R r 5! r r r r r r r")),
    "El reino entero": ("R! - - r R! - R! - r r R! - 5! - - r", "R! - - r R! - R! - r r R! - 3! - - r", "R! - - r R! - R! - r r 5! - 3! - - r", "R! - - - 3! - - - 5! - - - 3! - 5! -", "R! - - r R! - R! - r r R! - 5! - - r", "R! - - r R! - R! - r r 5! - 3! - - r", "R! - - r R! - R! - r r R! - 3! - - r", "R! - - - 3! - - - 5! - - - r r r r"),
    "Amanece": en("12345678", ("R! - - - - - r r 5! - - - - - r r", "R! - - - - - r r 5! - - - - - r r", "R! - - - - - r r 3! - - - - - r r", "R! - - - - - r r 5! - - - 3! - - -", "R! - - - - - r r 5! - - - - - r r", "R! - - - - - r r 3! - - - 5! - - -", "R! - - - - - r r 5! - - - - - r r", "R! - - - - - - - - - - - r r r r"))}
SANO = lambda *cc: tema("Cuatro orbes", compases=cc)

REPARTO = {      # el cuerpo se cae... y se levanta
    "Pedazos": {"bombo eléctrico": "1256", "caja eléctrica": "3478", "charles": "2367"}, "Necrosis": {"charles": "2467", "caja eléctrica": "37"}, "Cuatro orbes": {"bombo": "2345678", "caja": "345678", "charles": "4678", "caja eléctrica": "5678"},
    "No quiere morir": {"bombo": "1234678", "caja": "1235678", "charles": "1267", "caja eléctrica": "156"}, "El reino entero": {"bombo": "1235678", "bombo eléctrico": "12567", "caja": "1234678", "caja eléctrica": "126", "charles": "1267", "ride": "3458"},
    "Amanece": {"bombo eléctrico": "13567", "caja eléctrica": "2367", "ride": "123567"}, "Todavía late": {"bombo": "1235678", "bombo eléctrico": "367", "caja": "1245678", "charles": "1356"},
}

FASE4 = Mundo(
    nombre="Final_Fase4", base="", bpm=174, tonica=2, escala=frozenset(ESCALA), titulo="Colapso celular",
    idea="el suspiro se derrite y el tema del cuerpo vuelve, trozo a trozo, hasta ganar en mayor", forma=FORMA, tema=TEMA,
    protagonistas=(
        Frase("violonchelo", "violonchelo", vm.viento("chelo", 0.92, 1), octavas(tema("Se derrite", "Casi en paz", "Se derrite otra vez"), 0), tema=True),
        Voz("guitarra podrida", "guitarra podrida", lambda nt, d, v: fi.guitarra_podrida(nt.midi, d, v, nt.i % 3, (0,)), octavas(tema("Pedazos", "No quiere morir", "Todavía late"), -12), vel=0.92, puerta=0.92, tema=True),
        Voz("coro que se cae", "coro roto", lambda nt, d, v: fi.coro_roto(nt.midi, d, v, "a", nt.i % 4, 0.05, 0.8), octavas(tema("Necrosis"), -12), vel=0.92, puerta=0.98, tema=True),
        Frase("flauta del recuerdo", "flauta", vm.viento("flauta", 0.90, 1), tema("Alguien recuerda"), tema=True),
        Voz("orbe digestivo", "yunque", lambda nt, d, v: im.yunque(nt.midi, v, nt.i % 4, 1.0), octavas(SANO(0, 1), 0), vel=0.92, tema=True),
        Frase("orbe respiratorio", "trompeta", vm.viento("trompeta", 0.94, 3), octavas(SANO(2, 3), -12), tema=True),
        Frase("orbe nervioso", "guitarra distorsionada", vm.guitarra(gana=15, vibra=30.0), octavas(SANO(4, 5), -12), tema=True),
        Voz("orbe circulatorio", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "a", nt.i % 3, 0.04, None, 0.1, 7), octavas(SANO(6, 7), -12), vel=0.92, puerta=0.98, tema=True),
        Linea("el rayo", "sintetizador", lambda c: cv.sint_lead("super", 1500.0, 3.0, ataque=0.004, caida=0.2, sosten=0.6, dist=1.8, voces=5, desafino=0.007), tema("El rayo"), puerta=0.9, tema=True),
        Frase("trompetas del reino", "trompeta", vm.viento("trompeta", 0.96, 3), octavas(tema("El reino entero", "Amanece"), -12), tema=True),
        Voz("coro del reino", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "a", nt.i % 3, 0.04, None, 0.0, 7), octavas(tema("El reino entero", "Amanece"), -12), vel=0.86, puerta=0.98),
        Frase("guitarra del reino", "guitarra distorsionada", vm.guitarra(gana=14, vibra=32.0), octavas(tema("El reino entero", "Amanece"), -12)),
        Voz("cuerdas del reino", "cuerdas", lambda nt, d, v: ir.cuerdas(nt.midi, d, v, nt.i % 3, 0.06, 0.18, 1.2), mas(tema("El reino entero", "Amanece", "El rayo"), octavas(SANO(4, 5, 6, 7), 0)), vel=0.80, puerta=1.0),
        Linea("doble roto", "sintetizador", lambda c: cv.sint_lead("super", 1700.0, 2.6, ataque=0.003, caida=0.12, sosten=0.45, dist=2.4, voces=3, desafino=0.010), tema("Pedazos", "No quiere morir", "Todavía late"), puerta=0.78),
        Frase("la otra idea", "trompa", vm.viento("trompa", 0.90, 3), escrito({k: v for k, v in CONTRA.items() if k != "Casi en paz"})),
        Voz("piano de juguete", "piano de juguete", lambda nt, d, v: fi.piano_juguete(nt.midi, v, nt.i % 5, 0.1), mas(octavas(tema("Casi en paz"), 12), escrito({"Casi en paz": CONTRA["Casi en paz"]}, 1)), vel=0.76, humano=7.0),
        Frase("bajo eléctrico", "bajo eléctrico", vm.bajo(gana=8.0), relativa(ELECTRICO, 26, ESCALA)),
        Linea("sub", "sub", lambda c: sint_sub, relativa(SUB, 26, ESCALA), puerta=0.92),
        Linea("neuro", "neuro", lambda c: sint_reese(c.p, 150.0, 2000.0, 2.8, 2.8, 5400), relativa(NEURO, 38, ESCALA), puerta=0.9),
    ),
    secundarios=(
        Acordes("órgano", "órgano del castillo", lambda nt, d, v: fi.organo_castillo(nt.midi, d, v, nt.voz, 0.5), {"Se derrite": en("345678", figura("*---------------", v=0.48)), "Necrosis": figura("*-----..*-------", v=0.55), "El reino entero": None, "Amanece": None, "El rayo": figura("*---------------", v=0.54), "Pedazos": figura("*..*..*.....*.*.", "*..*..*...*.....", v=0.54), "No quiere morir": figura("*...*..*..*.*...", "*...*..*....*.*.", v=0.56), "Casi en paz": en("5678", figura("*---------------", v=0.42)), "Todavía late": figura("*..*..*.*..*..*.", v=0.54), "Se derrite otra vez": figura("*---------------", "", v=0.44)}, entre=(49, 68), n=4, vel=0.58, abre=0.3, cola=0.04),
        Acordes("coro", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "o", nt.voz, 0.2, "a" if nt.seccion in ("El reino entero", "Amanece") else None, 0.0, 4), {"Alguien recuerda": None, "Cuatro orbes": en("345678", figura("*---------------", v=0.54)), "El reino entero": None, "Amanece": None, "El rayo": en("345678", figura("*---------------", v=0.54)), "Casi en paz": None}, entre=(50, 69), n=4, vel=0.58, abre=0.4, cola=0.1),
        Acordes("sangre nueva", "arpegiador", lambda nt, d, v: iv.arpegiador(nt.midi, d, v, 0.5, nt.i % 3), {"Alguien recuerda": figura("0..1..2..1..2.3.", "0..2..1..3..2.1.", v=0.44), "Cuatro orbes": figura("0.12.3.21.2.3.1.", "0.21.3.12.3.1.2.", v=0.5), "El reino entero": figura("0123210312301203", "3210123021032130", v=0.52), "Amanece": figura("0.123.210.123.21", "3.210.123.210.12", v=0.52), "El rayo": figura("0...1...2...3...", "0.1.2.3.0.1.2.3.", "0.1.2.3.2.1.0.1.", "0123012301230123", "0123210301232103", "3210321032103210", "0123012301230123", "", v=0.5), "Necrosis": en("48", figura("........32103210", v=0.5)), "Casi en paz": figura("0.....1.....2...", "..3.....2.....1.", v=0.38)}, entre=(62, 83), n=4, abre=0.65),
        Frase("púa", "guitarra apagada", vm.guitarra(lambda nt: (0, 7, 12) if nt.acento else (0, 7), gana=24, tomas=2, abre=0.9, puerta=0.9, pua=2.0, hueco=4.0, apagada=lambda nt: not nt.acento and nt.largo < 2), relativa(RIFF, 38, ESCALA)),
        Linea("gruñido", "gruñido neuro", lambda c: sint_reese(c.p, 400.0, 2600.0, 3.2, 3.0), relativa({"Pedazos": lambda i: [(2, 2, "R", 3)] if i % 2 == 0 else [], "Necrosis": lambda i: [(8, 8, "R", 4)] if i % 2 == 1 else [], "No quiere morir": lambda i: [(10, 2, "R", 3), (14, 2, "5", 3)] if i % 2 == 0 else [], "Todavía late": lambda i: [(14, 2, "R", 3)] if i % 2 else []}, 47, ESCALA), puerta=0.86),
        Voz("órdenes", "herreros", lambda nt, d, v: ic.herreros(nt.midi, 0.20, v, ("o", "a")[nt.i % 2], nt.i % 3), relativa({"El reino entero": lambda i: [(4, 2, "R+12!"), (12, 2, "R+12!")] if i % 2 else [], "Cuatro orbes": lambda i: [(0, 2, "R+12!"), (8, 2, "R+12!")] if i in (6, 7) else [], "El rayo": lambda i: [(0, 2, "R+12!")] if i < 4 else [(0, 2, "R+12!"), (8, 2, "R+12!")] if i < 7 else []}, 38, ESCALA), vel=0.92),
    ),
    percusion=arregla((
        Golpes("bombo", "bombo", lambda v, k: im.bombo_banda(v, k % 4), {
            "Se derrite": gol("0000 0000 1000 0000 1000 1000 1010 1100"), "Pedazos": gol("1050 1505 1050 1h10 3050 1505 3055 1010"), "Necrosis": gol("1000 0050 1005 1000 1500 0050 1h50 1010"), "Alguien recuerda": gol("1000 0000 1000 0000 1000 0000 1000 1010"), "Cuatro orbes": gol("1000 1000 1050 1005 3050 1505 3055 1110"), "No quiere morir": gol("3055 1h55 3055 1h10 1505 3h05 1551 1110"),
            "El rayo": gol("1000 1000 1010 1010 1111 1111 hhhh 1000"), "El reino entero": gol("3050 1505 3055 1h10 3050 1h05 3055 1110"), "Amanece": gol("1000 1050 1005 1000 1050 1005 1111 1000"), "Casi en paz": gol("0000 0000 0000 0000 0000 0000 1000 1000"), "Todavía late": gol("1050 3005 1550 1h10 1050 3005 1h1h 1010"), "Se derrite otra vez": gol("1000 0000 1000 0000 1000 0000 1000 1010")}, bombo=True),
        Golpes("bombo eléctrico", "bombo", fijo(bombo("dnb")), {"Pedazos": gol("1000 1005 1000 1010 1000 1005 1005 1010"), "Necrosis": gol("1000 0000 1000 0000 1000 0000 1000 1010"), "No quiere morir": gol("1005 1005 1005 1010 1005 1005 1051 1010"), "El reino entero": gol("1005 1005 1005 1010 1005 1005 1051 1010"), "Amanece": gol("1000 1000 1000 1000 1000 1000 1010 1000"), "Todavía late": gol("1005 1005 1000 1010 1005 1005 1010 1010"), "Cuatro orbes": gol("0000 0000 1000 1000 1005 1005 1005 1010")}),
        Golpes("caja", "caja", lambda v, k: im.caja_banda(v, k % 5), {
            "Pedazos": gol("0101 01o1 0101 0117 0101 0T0g 0101 0177"), "Necrosis": gol("0010 0010 001o 0011 0010 0o10 0010 00Mi"), "Cuatro orbes": gol("0000 0000 0010 001o 0101 01o1 0101 0177"), "No quiere morir": gol("0101 0T01 0101 0117 01s1 010g 0T0T 1110"), "El rayo": gol("0000 0000 0000 0010 0101 0101 yyii 1000"), "El reino entero": gol("0101 01o1 0o0g 0117 0101 01s1 0T0T 1110"), "Amanece": gol("0010 001o 0010 0o1U 0010 001o 0a0a 1000"), "Todavía late": gol("0101 010T 0101 0117 01o1 0101 0T01 0177")}, pan=0.04),
        Golpes("caja eléctrica", "caja", lambda v, k: caja("dnb", k % 4) * v, {"Pedazos": gol("0101 0101 0101 0100 0101 0101 0101 0100"), "Necrosis": gol("0010 0010 0010 0010 0010 0010 0010 0000"), "Cuatro orbes": gol("0000 0000 0010 0010 0101 0101 0101 0100"), "No quiere morir": gol("0101 0101 0101 0100 0101 0101 0101 0100"), "El reino entero": gol("0101 0101 0101 0100 0101 0101 0101 0100"), "Amanece": gol("0010 0010 0010 0010 0010 0010 0000 0000")}),
        Golpes("taikos", "taiko", lambda v, k: ic.taiko((29, 36, 33)[k % 3], v, k % 6), {"Cuatro orbes": gol("0000 0000 0000 0000 0000 0000 KGKG KK00"), "El rayo": gol("1000 1000 1010 1010 1111 1212 aiai 1000"), "El reino entero": gol("1000 0050 1000 0077 1000 0050 1000 1110"), "Amanece": gol("1000 1000 1000 1000 1000 1000 1010 1000"), "Alguien recuerda": gol("0000 0000 0000 0000 0004 0000 0004 0077")}, zigzag=0.3),
        Golpes("charles", "platillo", lambda v, k: im.plato_banda("abierto" if k % 5 == 4 else "cerrado", v, k % 4), {"Pedazos": gol("aaaa lama aaaa aa00 aala lama aaaa aa00"), "Necrosis": gol("9090 9999 9090 9900 9999 9099 9999 9000"), "Cuatro orbes": gol("9090 9090 9999 9999 aala lama aaaa aa00"), "No quiere morir": gol("lama aala lmla aa00 lala lama aaaa aa00"), "El reino entero": gol("aala lama aaal lmaa lala aama lama aa00"), "Todavía late": gol("lala aaaa lama aa00 aala lama aaaa aa00"), "El rayo": gol("0000 0000 9000 9090 9999 aaaa 7777 0000")}, pan=0.32),
        Golpes("ride", "platillo", lambda v, k: im.plato_banda("ride", v, k % 4), {"El reino entero": gol("9999 9999 9999 9990 9999 9999 9999 9000"), "Amanece": gol("9a99 999a 99a9 9999 a999 9a99 9999 9000"), "Casi en paz": gol("0000 0000 0000 0000 9000 9000 9090 9000")}, pan=-0.35),
        Golpes("platos", "platillo", lambda v, k: im.plato_banda("golpe", v, k % 4), {**{(s, 0): "X..............." for s in ("Pedazos", "Necrosis", "Cuatro orbes", "No quiere morir", "El reino entero", "Amanece", "Todavía late")}, **{("Cuatro orbes", i): "X..............." for i in (2, 4, 6)}, ("El reino entero", 4): "X...............", ("Amanece", 4): "X...............", ("Amanece", 7): "X..............."}, pan=-0.1),
        Golpes("se cae", "célula", lambda v, k: fi.celula(v, k % 10, (62, 57, 53, 50)[k % 4]), {"Se derrite": gol("5000 0050 0500 0005 5050 0505 5555 7770"), "Necrosis": gol("0050 0500 0005 5000 0050 0505 5050 0000"), "Se derrite otra vez": gol("0050 0000 0500 0000 0005 0000 5000 0050"), "Pedazos": gol("0005 0000 0050 0000 0500 0000 5050 0000")}, zigzag=0.6),
        Golpes("fallos", "glitch", lambda v, k: im.glitch(v, k % 6), {"Pedazos": gol("0050 0005 0500 b000 0005 0050 b0b0 0000"), "Necrosis": gol("0a00 000a 00a0 b000 000a 0a00 a0a0 0000"), "No quiere morir": gol("000a 0a00 00a0 b0b0 0a00 000a aaaa 0000"), "Todavía late": gol("0005 0050 0500 0000 5000 0005 5050 0000")}, zigzag=0.7),
    ), REPARTO),
    motivo=HEROE,
    registro={"violonchelo": (48, 86), "guitarra podrida": (36, 84), "coro roto": (45, 82), "flauta": (58, 92), "yunque": (60, 92), "trompeta": (52, 84), "guitarra distorsionada": (52, 84), "coro ritual": (45, 84), "sintetizador": (60, 96), "cuerdas": (56, 96), "trompa": (48, 82), "piano de juguete": (55, 100), "bajo eléctrico": (26, 60), "sub": (24, 48), "neuro": (36, 64), "órgano del castillo": (45, 78), "arpegiador": (57, 100), "guitarra apagada": (36, 62), "gruñido neuro": (42, 70), "herreros": (38, 66)},
    ambiente=(
        fondo("castillo", "castillo", lambda c: fi.castillo(c.p.n, 5, 12, 0.6), 0.5),
        sucesos("se deshace", "lejos", *((s, cc, p, (lambda k=k, d=d: fi.necrosis(d, 0.9, k + 10)), 0.7, pan) for k, (s, cc, p, d, pan) in enumerate((("Se derrite", 0, 8, 1.4, 0.6), ("Se derrite", 2, 0, 1.4, -0.6), ("Se derrite", 4, 8, 1.6, 0.5), ("Se derrite", 6, 0, 1.6, -0.5), ("Necrosis", 1, 8, 1.2, 0.7), ("Necrosis", 3, 8, 1.2, -0.7), ("Necrosis", 5, 8, 1.2, 0.6), ("Casi en paz", 3, 8, 1.6, -0.6), ("Se derrite otra vez", 1, 0, 1.6, 0.6), ("Se derrite otra vez", 3, 0, 1.6, -0.6), ("Se derrite otra vez", 6, 0, 1.8, 0.0))))),
        Golpes("latido", "latido", lambda v, k: ic.latido(v, k % 2), {"Se derrite": ("X..x............", "X....x..........", "X..x............", "", "X..x....X..x....", "X....x..X..x....", "X..x....X..x....", ""), "Alguien recuerda": ("X..x............", "", "X..x............", ""), "Casi en paz": ("X..x............", "", "X...x...........", "", "X....x..........", "", "", ""), "Se derrite otra vez": ("X..x............", "X....x..........", "X..x............", "")}),
        sucesos("los orbes", "orbes", *(("El rayo", cc, 0, (lambda k=k, m=m: iv.runa(1.0, k, m)), 0.8, pan) for k, (cc, m, pan) in enumerate(((0, 57, -0.6), (1, 61, -0.2), (2, 64, 0.2), (3, 69, 0.6)))), ("El rayo", 4, 0, lambda: iv.haz(4.0, 1.0, -0.4, 0.4, 57), 0.7, 0.0)),
    ),
    climax=(
        llega("Pedazos", lambda s: im.plato_banda("golpe", 0.9, 1)[:int(s * 44100)][::-1], 10.0, 0.4, golpe=lambda: [hondo(26, 1.2, 1, 0.46), (im.descarga(1.0, 1, 0.7), 0.3)], redoble=lambda v, k: im.caja_banda(v, k % 5), patron=("x...x...x.x.xxxx",), gr=0.35),
        llega("Necrosis", None, golpe=lambda: [hondo(26, 1.6, 2, 0.46), (fi.necrosis(1.2, 1.0, 1), 0.25)]),
        llega("Alguien recuerda", None, golpe=lambda: [hondo(26, 2.4, 3, 0.42)]),
        llega("Cuatro orbes", None, golpe=lambda: [hondo(26, 1.4, 4, 0.42), (iv.runa(1.0, 1, 62), 0.4)], redoble=lambda v, k: im.caja_banda(v, k % 5), patron=("........x.x.xxxx",), gr=0.3),
        llega("No quiere morir", None, golpe=lambda: [hondo(26, 1.2, 5, 0.48), (iv.mordisco(1.0, 2), 0.35), (im.descarga(1.0, 2, 0.7), 0.3)]),
        llega("El rayo", None, golpe=lambda: [hondo(21, 2.4, 6, 0.5)]),
        llega("El reino entero", None, golpe=lambda: [hondo(26, 2.2, 7, 0.60), (im.lamina(1.0, 1, 2.0), 0.22), (im.plato_banda("golpe", 1.0, 2), 0.35), (ic.campana_bronce(62, 1.0, 1, 4.5), 0.35)]),
        llega("Amanece", lambda s: ir.plato_crece(s, 1.0, 9), 12.0, 0.4, golpe=lambda: [hondo(31, 2.0, 8, 0.5), (ic.campana_bronce(67, 1.0, 2, 4.5), 0.3)]),
        llega("Casi en paz", None, golpe=lambda: [hondo(26, 2.6, 9, 0.38)]),
        llega("Todavía late", lambda s: fi.portal(s, 0.9, 11, 50), 20.0, 0.4, golpe=lambda: [hondo(26, 1.4, 10, 0.48), (im.descarga(1.0, 3, 0.7), 0.3)], redoble=lambda v, k: im.caja_banda(v, k % 5), patron=("........xxxxxxxx",), gr=0.3),
        llega("Se derrite otra vez", None, golpe=lambda: [hondo(26, 2.4, 11, 0.42), (fi.necrosis(1.6, 1.0, 2), 0.25)]),
        llega("Se derrite", lambda s: al_reves(ic.campana_bronce(50, 0.8, 5, 4.0), s), 12.0, 0.2),
    ),
    mesa={
        "violonchelo": canal(M, 0.0, "chelo", sala=-8, tema=True), "guitarra podrida": canal(M, 0.0, "guitarra", hueco=(170, 7500), eco=-20, tema=True), "coro que se cae": canal(M, 0.0, "coro", hueco=(150, 8500), eq=((900, 1.0, 0.8), (2600, 3.0, 0.8)), ancho=1.1, sala=-9, cede=0, tema=True), "flauta del recuerdo": canal(M, 0.0, "flauta", sala=-7, eco=-14, tema=True), "orbe digestivo": canal(M, 0.0, "metal", hueco=(400, 13000), sala=-11, tema=True), "orbe respiratorio": canal(M, 0.0, "trompeta", tema=True), "orbe nervioso": canal(M, 0.0, "guitarra", hueco=(200, 8000), eco=-20, tema=True),
        "orbe circulatorio": canal(M, 0.0, "coro", hueco=(150, 9000), eq=((900, 1.0, 0.8), (2700, 3.0, 0.8)), ancho=1.1, sala=-9, cede=0, tema=True), "el rayo": canal(M, 0.0, "lead", eco=-16, tema=True), "trompetas del reino": canal(M, 1.5, "trompeta", hueco=(260, 13000), tema=True), "coro del reino": canal(M, -4.5, "coro", hueco=(170, 8500), cede=2), "guitarra del reino": canal(M, -3.0, "guitarra", hueco=(170, 6500), pan=-0.25, cede=2), "cuerdas del reino": canal(M, -5.0, "cuerdas", hueco=(500, 12500), cede=2),
        "doble roto": canal(M, -4.0, "lead", hueco=(700, 10500), pan=0.25), "la otra idea": canal(M, -4.0, "trompa", pan=-0.35, cede=3), "piano de juguete": canal(M, -5.0, None, hueco=(350, 12500), pan=0.25, sala=-8, eco=-13),
        "bajo eléctrico": canal(B, 0.0, None, hueco=(62, 4200), eq=((110, 2.0, 0.9), (420, -2.5, 0.8), (1300, 1.0, 0.8)), ancho=0.0, sala=None, bombeo=0.4, cede=5), "sub": canal(B, -3.0, "sub", hueco=(25, 90)), "neuro": canal(B, -2.0, "neuro", hueco=(120, 3400)),
        "órgano": canal(R, -6.0, "pad", hueco=(150, 6000), sala=-10), "coro": canal(R, -6.0, "coro", ancho=1.5), "sangre nueva": canal(R, -5.5, "arpegio"),
        "bombo": canal(P, 1.0, "bombo", hueco=(34, 8000)), "bombo eléctrico": canal(P, -2.0, "bombo", hueco=(32, 5000)), "caja": canal(P, 0.5, "caja", sala=-17), "caja eléctrica": canal(P, -1.0, "caja"), "taikos": canal(P, -2.0, "tambor", hueco=(48, 7000), sala=-13), "charles": canal(P, -8.5, "agudos", hueco=(3500, 14500)), "ride": canal(P, -8.0, "agudos", hueco=(2200, 14000)), "platos": canal(P, -4.5, "platos", hueco=(900, 14500)), "se cae": canal(P, -4.0, None, hueco=(180, 9000), sala=-13, pico=15), "fallos": canal(P, -6.5, None, hueco=(600, 9500), sala=-18, eco=-18),
        "púa": canal(C, 0.5, None, hueco=(80, 5400), eq=((130, 1.5, 0.9), (500, -2.0, 0.8)), ancho=1.35, sala=-28, bombeo=0.25, cede=4), "gruñido": canal(C, -2.0, None, hueco=(260, 4800), pan=-0.2, sala=-20, cede=4), "órdenes": canal(C, -3.0, "coro", hueco=(150, 8500), sala=-11, cede=2, pico=15), "llegadas": canal(C, 0.0, "llegadas"),
        "castillo": canal(A, -9.0, None, hueco=(45, 6000), ancho=1.3, sala=-14, cede=4), "lejos": canal(A, -4.5, None, hueco=(60, 8000), sala=-6, cede=2), "latido": canal(A, -7.0, None, hueco=(34, 1200), ancho=0.0, sala=-18, cede=0), "orbes": canal(A, -4.0, None, hueco=(150, 9000), sala=-6, cede=2),
    },
    cortes={("Pedazos", 3): "############....", ("Pedazos", 7): "############....", ("Necrosis", 3): "############....", ("Necrosis", 7): "############....", ("Cuatro orbes", 7): "############....", ("No quiere morir", 3): "#######.########", ("No quiere morir", 7): "###.###.####....", ("El reino entero", 7): "############....", ("Todavía late", 3): "############....", ("Todavía late", 7): "############...."},
    espacio=Espacio(salas={A: (3.8, 5000), R: (2.6, 6500), M: (2.2, 7500), B: (0.3, 1500), P: (0.9, 8500), C: (1.0, 7000)}, resonancias=((146, 0.6, 2), (293, 0.5, 2)), eco=3, bombeo=0.09, antes=0.020),
)
