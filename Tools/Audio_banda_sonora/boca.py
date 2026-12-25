"""
BOCA: LA FORTALEZA DE LOS COLMILLOS (124 BPM, La dórico, con swing). 72 compases, 2 min 19 s.

La idea es la mordida: el motivo son dos colmillos que se acercan (Mi-La, Re-Si) y se cierran en el Do. Todo es seco y corto, de
hueso, de cuerda punteada y de mecanismo; el ácido del Estómago queda reducido a la saliva que contesta cuando se pelea.

    El puente levadizo 4      la mordida en cámara lenta: un colmillo por compás, entre cadenas
    La mordida 8              el tema, en el xilófono de dientes; las castañuelas muerden donde él calla
    El hilo 8                 el gancho: un silbido que se lanza hacia arriba en cada compás y vuelve columpiándose
    Las muelas 8              dos muelas aplastan en el primer tiempo y el clavecín pasa corriendo por el hueco
    El reloj de trampas 8     la mordida al revés: las trampas se abren, cada vez más; engranajes de 3, 4 y 5 dientes
    Carrera entre colmillos 8 sin parar: zigzag de saltos, dos acordes por compás
    El pasillo oscuro 8       la mordida al doble de lento, y algo que hace tic donde no toca
    La gran mordida 8         clímax: el tema una octava arriba, con el silbido por encima
    Las dos mandíbulas 8      clímax: la melodía baja mientras el bajo sube, hasta que chocan
    Se alza la reja 4         la salida, que deja la puerta abierta para volver a empezar
"""
import numpy as np

import instrumentos_digestivo as id_
import instrumentos_mundos as im
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import (Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Textura, Transicion, Voz, corto, escrito, relativa,
                          segunda, tema)
from generar_musica_adaptativa import SR, golpe_grave
from mesa_mundos import Canal, Espacio

ESCALA = {9, 11, 0, 2, 4, 6, 7}
MORDIDA = Motivo((0, 1, 4, 5, 8), (1, 1, 1, 1, 4), "5! R 4! 2 3!")

FORMA = (
    Seccion("El puente levadizo", "Intro", 4, "Am Am G Am,E", fuerza=(0.74, 0.9)),
    Seccion("La mordida", "A", 8, "Am D C G,Am F G Am,E Am", fuerza=(0.86, 0.92)),
    Seccion("El hilo", "A", 8, "C G D Am C G F E", fuerza=(0.86, 0.94)),
    Seccion("Las muelas", "B", 8, "Am Bb Am G F Bb E E", fuerza=(0.90, 0.98), pausa=(7, 4, 12)),
    Seccion("El reloj de trampas", "B", 8, "Dm Am Dm Am Bb C Dm E", fuerza=(0.80, 0.90)),
    Seccion("Carrera entre colmillos", "A", 8, "Am,G F,G Am,C D,E Am,G F,C Dm,E Am", fuerza=(0.92, 0.98)),
    Seccion("El pasillo oscuro", "B", 8, "Am F Dm E Am Bb F E", fuerza=(0.72, 0.90), pausa=(7, 12, 16)),
    Seccion("La gran mordida", "Clímax", 8, "Am D C G,Am F,G Am Dm,E Am", fuerza=(1.0,)),
    Seccion("Las dos mandíbulas", "Clímax", 8, "Am G F E Am F,G E Am", fuerza=(1.0,)),
    Seccion("Se alza la reja", "Resolución", 4, "Am F Dm E", fuerza=(0.92, 0.76)),
)

TEMA = {
    "El puente levadizo": ("", "E5/2! A4/2 r/12", "D5/2! B4/2 r/12", "C5/4! r/4 E4/2 G#4/2 B4/2 D5/2"),
    "La mordida": (
        "E5/1! A4/1 r/2 D5/1! B4/1 r/2 C5/4! r/4", "r/2 A4/1 B4/1 D5/1 C5/1 E5/2! F#5/1 A5/3! r/4",
        "G5/1! C5/1 r/2 F#5/1! D5/1 r/2 E5/4! r/4", "r/2 C5/1 A5/1! G5/2 E5/1 F#5/1 D5/2! B4/2 A4/4",
        "C6/1! F5/1 r/2 B5/1! G5/1 r/2 A5/4! r/4", "r/2 B4/1 D5/1 G5/1 F#5/1 A5/2! B5/1 D6/3! r/4",
        "E5/1! A4/1 r/2 D5/1! B4/1 r/2 B4/2! C5/2 B4/2 G#4/2", "A4/2! r/2 E5/1! A4/1 r/2 C5/1! B4/1 A4/2! r/4"),
    "El hilo": (      # cada compás empieza con el gancho lanzado hacia arriba (^ = resbala) y vuelve columpiándose
        "r/2 C5/2^ G5/6! E5/2 D5/2 E5/2", "r/2 D5/2^ B5/6! A5/2 G5/2 D5/2",
        "r/2 F#5/2^ D6/6! A5/2 F#5/2 A5/2", "C6/2 B5/2 A5/2 G5/2 E5/6! r/2",
        "r/2 E5/2^ C6/6! G5/2 A5/2 B5/2", "D6/6! B5/2 G5/2 A5/2 B5/2 D6/2",
        "C6/3! A5/3 F5/2 A5/4! C6/4", "B5/6! G#5/2 E5/4 r/4"),
    "Las muelas": (      # las muelas caen en el primer tiempo: la melodía espera y cruza
        "r/4 E5/1 C5/1 A4/1 C5/1 E5/2! A5/2 r/4", "r/4 F5/1 D5/1 Bb4/1 D5/1 F5/2! Bb5/2 r/4",
        "r/6 G5/1 E5/1 C5/2! E5/2 A5/2! r/2", "r/4 G5/2! B5/1 D6/1 r/2 B5/1 G5/1 D5/4",
        "r/4 A5/1 F5/1 C5/1 F5/1 A5/2! C6/2 r/4", "r/6 D6/1 Bb5/1 F5/2! D5/2 Bb4/2! r/2",
        "E5/1! r/1 F5/1 r/1 G#5/1! r/1 B5/1 r/1 D6/1! B5/1 G#5/1 F5/1 E5/1 F5/1 G#5/1 B5/1", "E6/2! r/10 B4/1 D5/1 G#4/2!"),
    "El reloj de trampas": (      # la mordida al revés: cada trampa se abre un poco más que la anterior
        "F5/2! r/2 E5/1 G5/1 r/2 D5/1! A5/1 r/2 r/4", "C5/2! r/2 B4/1 D5/1 r/2 A4/1! E5/1 r/2 C5/2 r/2",
        "F5/2! r/2 E5/1 G5/1 r/2 D5/1! Bb5/1 r/2 A5/2 F5/2", "E5/1 F5/1 E5/1 D5/1 C5/2! r/2 B4/1! E5/1 r/2 A4/2 r/2",
        "D5/2! r/2 C5/1 F5/1 r/2 Bb4/1! G5/1 r/2 F5/2 D5/2", "E5/2! r/2 D5/1 G5/1 r/2 C5/1! A5/1 r/2 G5/2 E5/2",
        "F5/2! r/2 E5/1 A5/1 r/2 D5/1! C6/1 r/2 A5/2 F5/2", "G#5/2! r/2 F5/1 B5/1 r/2 E5/1! D6/1 r/2 B5/2! G#5/2"),
    "Carrera entre colmillos": (
        "A4/1 E5/1! D5/1 E5/1 r/1 C5/1 D5/1 E5/1 G5/2! D5/1 B4/1 r/1 D5/1 G5/2!", "A5/1 C6/1! A5/1 F5/1 r/1 A5/1 G5/1 F5/1 B5/2! G5/1 D5/1 r/1 G5/1 B5/2!",
        "C6/1 A5/1! E5/1 A5/1 r/1 C6/1 B5/1 A5/1 G5/2! E5/1 C5/1 r/1 E5/1 G5/2!", "F#5/1 A5/1! D6/1 A5/1 r/1 F#5/1 E5/1 D5/1 E5/2! G#5/2 B5/2! E5/2",
        "E6/2! C6/1 A5/1 r/1 E5/1 A5/2! D6/2! B5/1 G5/1 r/1 D5/1 G5/2!", "C6/2! A5/1 F5/1 r/1 C5/1 F5/2! E5/1 G5/1 C6/1! G5/1 r/1 E5/1 G5/2",
        "D6/1! A5/1 F5/1 A5/1 r/1 D5/1 F5/1 A5/1 G#5/1! B5/1 E6/1 B5/1 r/1 G#5/1 E5/2!", "A5/2! r/2 A5/1! E5/1 r/2 C5/1! E5/1 A4/2! r/4"),
    "El pasillo oscuro": (
        "E5/4! A4/4 D5/4 B4/4", "C5/12! r/4", "F5/4! A4/4 E5/4 C5/4", "D5/4 B4/4! r/8",
        "r/4 C5/4! B4/2 A4/2 E4/4", "r/4 D5/4! C5/2 Bb4/2 F4/4", "A4/4 C5/4! F5/4 A5/4", "G#5/6! F5/2 E5/4! r/4"),
    "La gran mordida": (
        "E6/1! A5/1 r/2 D6/1! B5/1 r/2 C6/4! A5/2 B5/2", "C6/1 B5/1 A5/2! F#5/1 A5/1 D6/2! A5/1 B5/1 C6/1 A5/1 F#5/4!",
        "G5/1! C5/1 G5/1 r/1 F#5/1! D5/1 F#5/1 r/1 E5/2! G5/2 C6/4!", "B5/1 D6/1! B5/1 G5/1 A5/1 B5/1 G5/2 E5/2! A5/2 C6/4!",
        "A5/1! C6/1 F5/1 A5/1 C6/4! B5/1! D6/1 G5/1 B5/1 D6/4!", "E6/1! A5/1 E6/1! A5/1 D6/1! B5/1 D6/1! B5/1 C6/4! r/4",
        "F5/1 A5/1 D6/2! A5/1 F5/1 D5/2 E5/1 G#5/1 B5/2! D6/2 B5/2", "C6/2! A5/1 E5/1 r/2 A5/1 B5/1 C6/2! B5/2 A5/4!"),
    "Las dos mandíbulas": (
        "E6/3! C6/1 A5/2 C6/2 E6/2! r/2 E6/2 C6/2", "D6/3! B5/1 G5/2 B5/2 D6/2! r/2 D6/2 B5/2",
        "C6/3! A5/1 F5/2 A5/2 C6/2! r/2 C6/1 B5/1 A5/2", "B5/3! G#5/1 E5/2 G#5/2 B5/2! C6/2 D6/2 B5/2",
        "C6/1! E5/1 C6/1! E5/1 B5/1! E5/1 B5/1! E5/1 A5/2! E5/2 C6/4", "A5/1! F5/1 C6/1! F5/1 A5/2! C6/2 B5/1! G5/1 D6/1! G5/1 B5/2! D6/2",
        "E6/2! D6/1 B5/1 G#5/2! B5/1 D6/1 E6/2! B5/1 G#5/1 E5/2! G#5/2", "A5/2! r/2 A5/2! r/2 A5/1! E5/1 C5/1 E5/1 A5/2! r/2"),
    "Se alza la reja": ("E5/1! A4/1 r/6 D5/1! B4/1 r/6", "C5/6! r/10", "r/8 A4/2 D5/2 F5/4", "E5/4! r/4 B4/4! r/4"),
}
# la segunda voz: lo que contesta o acompaña al tema, escrito nota por nota
SILBO = {      # el silbido vuelve en el clímax, por encima: notas largas mientras los dientes muerden
    "La gran mordida": ("A5/8! E6/6 D6/2", "D6/6! C6/2 A5/8", "G5/8! E6/8", "D6/6! B5/2 C6/8", "F5/8! G5/8", "A5/6! B5/2 C6/2 D6/2 E6/4", "F6/8! E6/8", "C6/12! r/4"),
    "Las dos mandíbulas": ("", "", "", "", "E6/12! D6/4", "C6/8! D6/8", "E6/16!", "E6/8! r/8")}
ABAJO = {      # la mandíbula de abajo: sube mientras la melodía baja (y al revés en la segunda mitad)
    "Las dos mandíbulas": ("A3/3! A3/1 C4/2 E4/2 A3/2! r/2 A3/2 B3/2", "B3/3! B3/1 D4/2 G4/2 B3/2! r/2 B3/2 C4/2", "C4/3! C4/1 F4/2 A4/2 C4/2! r/2 C4/2 D4/2",
                           "D4/3! E4/1 G#4/2 B4/2 E4/2! r/2 E4/4", "E4/4! D4/4 C4/4! A3/4", "F4/4! C4/4 G4/4! D4/4", "G#4/4! E4/4 B3/4! G#3/4", "A3/2! r/2 A3/2! r/2 A3/4! r/4"),
    "El pasillo oscuro": ("", "r/8 A4/2 G4/2 F4/4", "", "r/8 G#4/4 B4/4", "", "", "F4/8! C5/8", "E4/12! r/4")}
RESPUESTA = {      # el clavecín contesta al xilófono en la Carrera y en el Reloj
    "El reloj de trampas": ("r/12 A4/1 D5/1 F5/1 A5/1", "r/14 E5/1 A4/1", "", "r/14 C5/1 E5/1", "", "", "", ""),
    "La gran mordida": ("r/2 A4/1 E5/1 r/2 B4/1 F#5/1 r/8", "", "r/3 C5/1 r/3 D5/1 r/8", "", "", "r/12 C5/1 E5/1 A5/1 E5/1", "", "r/12 E5/1 C5/1 A4/2")}

BAJO = {
    "El puente levadizo": ("R! - - - - - r r r r r r r r r r", "R! - - - r r r r r r r r r r R+12 r", "R! - - - r r r r r r R r r r 5 r",
                           "R! r r R r r 5 r R! r R r R R 3 5"),
    "La mordida": ("R! r r R+12 r r R r r r R! r 5 r 7 r", "R! r 5 r r R r r R+12! r 5 r r R 5 6", "R! r r r R+12 r 5 r r R! r r 3 r R r",
                   "R! r r 5 r r 3 r R! r 2 r 3 r 5 r", "R! r r R+12 r 5 r R r r R! r r 3 2 R", "R! r 5 r R+12 r r 5 r R! r r 3 r R 5",
                   "R! r r 5 r R r 5 R! r r 5 3 r 2 r", "R! r R r 5 r R r R+12! 7 5 r 3 2 R 5"),
    "El hilo": ("R! - - - - - 5 - - - r R+12 - - 5 -", "R! - - - - - 3 - - - r 5 - - 2 -", "R! - - - - - 5 - - - r R+12^ 7 - 5 -", "R! - - r 7 - - r 5 - - r 3 - 5 -",
                "R! - - - - - R+12 - - - r 5 - - 3 -", "R! - - - - - 5 - - - r 3 - - 5 -", "R! - r 5 - r R+12 - r 5 - r 3 - 5 -", "R! - r r 3 - r r 5 - r r R+12! 5 3 2"),
    "Las muelas": ("R! - - - - - - - r r r r R+12^ R 5 r", "R! - - - - - - - r r R r 5 r R+12 r", "R! - - - - r r R r R+12 r 5 r 3 r 2", "R! - - r R - - r 3 - - r 5 - R+12 r",
                   "R! - - - - - - - r r r r 5^ R+12 5 r", "R! - - - - r 5 - r r R r r r R+12 r", "R! r r r R+12! r r r R! r R+12 r R! 3 5 7", "R! r r r r r r r r r r r r r r r"),
    "El reloj de trampas": ("R! r r r 5 r r r R+12! r r r 5 r r r", "R! r r r 5 r r r 3! r r r 5 r r 2", "R! r r 5 r r R+12 r r 5 r r R r r 5", "r r R! r r 5 r r 7 r r 5 r r 3 r",      # sigue a la
                            "R! r r r r 5 r r r r R+12! r r r r 5", "r r r r R! r r r r 3 r r r r 5 r", "R! r r r 5 r r R+12 r r 5 r r r 3 r", "R! r r 3 r r 5 r R+12! r 7 r 5 r 3 r"),      # rueda que manda
    "Carrera entre colmillos": ("R! r 3 r 5 r R+12 r R! r 3 r 5 r 6 r", "R! r 3 r 5 r 3 r R! r 2 r 3 r 5 r", "R! R 5 r 3 r 2 r R! R 3 r 5 r R+12 r", "R! r 5 R+12 r 5 3 r R! r 5 R+12 r 5 3 2",      # camina
                                "R! r R+12 r 5 r 3 r R! r R+12 r 5 r 2 r", "R! r 5 r R+12 r 5 r R! r 3 r 5 r 3 2", "R! 2 3 r 5 r 3 r R! 2 3 r 5 r R+12 r", "R! r r r R+12! r r r 5! 3 2 R r r r r"),
    "El pasillo oscuro": ("R! - - - - - - - - - r r r r r r", "R! - - - - - - - - - r r 5 - - r", "R! - - - - - - - - - r r r r r r", "R! - - - - - - - - r r r R^ - R+12 r",
                          "R! - - - - - r r r r r r R r r r", "R! - - - - - r r r r r r R r R+12^ r", "R! - r r R - r r R - r r R r R r", "R! r R r R r R R R! R R R r r r r"),
    "La gran mordida": ("R! r R R+12 r r R r 5! r r R+12 r 7 5 3", "R! r r R r R+12 r 5 R! r 5 r R+12 r 6 5", "R! R r R+12 r R r 5 r R! r R+12 5 r 3 2", "R! r 5 r R+12 r 3 r R! r 5 R+12 r 5 3 r",
                        "R! r R+12 r R r 5 r R! r R+12 r R r 3 5", "R! R+12 r R R+12 r R R+12 r R R+12 r R! 7 5 3", "R! r 3 r 5 r R r R! r 3 r 5 r R+12 r", "R! r R+12 5 r R 3 5 R! 7 5 3 R! r 3 5"),
    "Las dos mandíbulas": ("R! r r R R! r 2 r 3! r r 3 5 r R+12 r", "R! r r R 2! r 3 r 5! r r 5 R+12 r 3 r", "R! r r 3 5! r R+12 r R! r r 5 3 r 2 r", "R! r r 3 5! r 7 r R+12! r r 7 5 r 3 r",      # sube
                           "R! r R+12 r 7! r 5 r 3! r 5 r R! r R+12 r", "R! R 5 r R+12! 5 3 r R! R 5 r R+12! 5 3 r", "R! r r 5 r r R+12 r r 7 r r 5! r 3 R", "R! r r r R! r r r R! 5 3 5 R! r r r"),
    "Se alza la reja": ("R! r r R r r r r R! r r r r r 5 r", "R! - - - - - r r r r r r r r r r", "R! - - - - - r r 5 - - - r r r r", "R! - - - r r r r r r r r r r r r"),
}
GUIMBARDA = {      # el arpa de boca: siempre la raíz; lo que cambia es la boca (ver _boca)
    "El puente levadizo": ("R! - - - r r R - r r r r r r r r", "R! - - - r r R - r r r r R r R r", "R! - - - r r R - r r r r R r R r", "R! - R - r R r R R! - R r r r r r"),
    "La mordida": ("R! r r R r r R r R! r r R r R r r", "R! r r R r r R r r r R! r r R R r"),
    "Las muelas": ("r r r r R! - - - r r R - r r r r", "r r r r R! - R - r r r r R - R r"), ("Las muelas", 7): "",
    "El pasillo oscuro": ("R! - - - - - - r r r r r r r r r", "r r r r r r r r R! - - - r r r r"), ("El pasillo oscuro", 7): "R! r r r R! r r r R! r R r r r r r",
    "La gran mordida": ("R! r r R r r R r R! r R r r R R r", "R! r r R r R R r r r R! r R r R r"),
    "Se alza la reja": ("R! - - - r r R - r r r r r r r r", "R! - - - - - r r r r r r r r r r", "R! - - - r r R - r r r r r r r r", "R! - - - - - - r r r r r r r r r"),
}
ACIDO = {      # la saliva: contesta donde la melodía respira
    "La mordida": ("r r r r r r r r r r r r R+12! 5 R r", "r r r r r r r r r r r r r r r r", "r r r r r r r r r r r r R! 3 5 r", "r r r r r r r r r r r r r r R+12! 7"),
    "Las muelas": ("R! r r r r r r r r r r r R+12! R 5 R", "R! r r r r r r r r r r r 5! 3 R r", "R! r r r r r r r r r r r r r R+12! 5", "R! r r r r r r r R! r r r r r r r"),
    ("Las muelas", 7): "R! r r r r r r r r r r r r r r r",
    "Carrera entre colmillos": ("R r R+12! R r 5 R r R r R+12! R r 5 R r", "R+12! r 5 R r R 5 r R+12! r 5 R r R 3 r"), ("Carrera entre colmillos", 7): "R+12! r r r R! r r r r r r r R r 3 5",
    "La gran mordida": ("r r R! R r r R+12! 5 r r r r 7! 5 3 R", "R! r 5 r r r r r R+12! r 5 r r r r r", "r r r R! r r r 5! r r R+12 5 r r r r", "R! r r 5 r r R+12 r r r r r 5! 3 R r"),
    ("La gran mordida", 7): "R! r R+12 r R! r 5 r R! r R+12 r 7 5 3 R",
    "Las dos mandíbulas": ("R! r r R 3 r 5 r R+12! r R+12 r R r 2 r", "R! r r R 3 r 5 r R+12! r R+12 r 5 r 3 r"), ("Las dos mandíbulas", 7): "R! r r r R! r r r R! 5 3 5 R+12! r r r",
}


BRAVA = {      # la guimbarda de pelear: una octava abajo, mordiendo cada nota
    "El puente levadizo": ("R! - - - - - r r r r R r r r r r", "R! - - - r r R r r r r r r r R r", "R! - - - r r R r r r R r r r R r", "R! r R r R! r R r R! R r R R! R R R"),
    "Se alza la reja": ("R! r r R r r r r R! - - - r r r r", "R! - - - - - r r r r R r r r r r", "R! - - - r r r r R - - - r r r r", "R! - - - - - - - r r r r r r r r"),
    "La mordida": ("r r r R! r r R r r r r R! r r r r", "R! r r r r r R r r r R! r r r r r", "r r r R! r r R r r r R! r r r r r", "R! r r r r R! r r R! r r r r R r r"),
    "El hilo": ("r r r r r r r r r r R! r r R r r", "r r r r r r r r R! r r r R r r r"),
    "El reloj de trampas": ("R! r R r r r R r R! r R r r r R r", "R! r R r r r R r R! r r R r r R r", "R! r r R r r R r r R r r R r r R", "r r R! r r R r r R r r R r r R r",
                            "R! r r r r R! r r r r R! r r r r R!", "r r r r R! r r r r R! r r r r R! r", "R! r R r R! r R r R! r R r R! r R r", "R! R r R R! r R R r R R! r R R R! r"),
    "Carrera entre colmillos": ("R! r r R r R r R R! r r R r R r r", "R! r R r R r r R R! r r R r r R r", "R! R r R r r R r R! r r R R r R r", "R! r r R R! r r R R! r r R R! r R r"), ("Carrera entre colmillos", 7): "R! r r r R! r r r R! R R r r r r r",
    "El pasillo oscuro": ("R! - - - r r r r r r r r r r r r", "", "R! - - - r r r r r r R r r r r r", "r r r r r r r r R! - - - r r r r"), ("El pasillo oscuro", 6): "R! r r r R! r r r R! r r r R! r r r", ("El pasillo oscuro", 7): "R! r R r R! r R r R! R R R r r r r",
    "Las dos mandíbulas": ("R! r r R R r R r R! r R r R r r r", "R! r r R R r r r R r R! r R r r r", "R! r r R R r R r R! r r R r r R R", "R! r r R r r R r R! r r R r r R r",
                           "r R! r R r R! r R r r r r R! r R r", "r R! r R r r R! r r R! r R r r R! r", "R! r R R R! r R R R! r R R R! R R R", "R! r r r R! r r r R! R R R R! r r r"),
}


def _boca(nt):
    """Por dónde se mueve la boca del arpa: abierta en los acentos largos, cerrada en los cortos, y cada vez distinta."""
    if nt.largo >= 3:
        return ((2.0, 0.6), (0.1, 1.6), (1.2, 0.0))[nt.i % 3]
    return ((2.0, 1.2), (0.4, 1.1), (1.0, 1.9), (0.2, 0.7))[nt.i % 4]


def _salpica(i):
    """Las cuerdas pellizcadas en La mordida: de puntillas, siempre donde el tema no está."""
    return ([(3, 1, (0,), 0.62), (6, 1, (1, 2), 0.72), (11, 1, (0,), 0.6), (14, 1, (1, 2), 0.74)], [(0, 1, (0,), 0.72), (6, 1, (1, 2), 0.6), (12, 1, (0,), 0.62), (14, 1, (1, 2), 0.72)],
            [(3, 1, (0, 1), 0.62), (7, 1, (2,), 0.6), (12, 1, (1,), 0.66), (14, 1, (0, 2), 0.72)], [(0, 1, (0,), 0.7), (1, 1, (1, 2), 0.55), (8, 1, (0,), 0.7), (14, 1, (1, 2), 0.7)])[i % 4]


PIZZICATO = {
    "La mordida": _salpica,
    "El reloj de trampas": lambda i: [(s, 1, (v,), 0.72 if s % 8 == 0 else 0.55) for s, v in ((0, 0), (3, 2), (6, 1), (9, 2), (12, 0), (15, 1))] if i % 2 == 0 else
                           [(s, 1, (v,), 0.7 if s == 2 else 0.55) for s, v in ((2, 1), (5, 2), (8, 0), (11, 1), (14, 2))],
    "Carrera entre colmillos": lambda i: [(s, 1, (v,), 0.75 if s % 8 == 0 else 0.55) for s, v in zip((0, 2, 3, 6, 8, 10, 11, 14), (0, 1, 2, 1, 0, 2, 1, 2) if i % 2 else (0, 2, 1, 2, 0, 1, 2, 1))],
    "El pasillo oscuro": lambda i: {0: [(14, 1, (2,), 0.5)], 2: [(10, 1, (1,), 0.5), (11, 1, (2,), 0.5)], 3: [(13, 1, (0,), 0.55)], 5: [(2, 1, (2,), 0.55), (3, 1, (1,), 0.5)],
                                    6: [(s, 1, (s // 2 % 3,), 0.45 + 0.02 * s) for s in range(0, 16, 2)], 7: [(s, 1, (s % 3,), 0.5 + 0.03 * s) for s in range(12)]}.get(i, []),
    "Las dos mandíbulas": lambda i: [(0, 1, None, 0.8), (3, 1, None, 0.65), (8, 1, None, 0.75), (12, 1, None, 0.65)] if i < 4 else [(s, 1, (s // 2 % 3,), 0.7 if s % 4 == 0 else 0.55) for s in range(0, 16, 2)],
}
ARPEGIO = {      # el clavecín que acompaña
    "El puente levadizo": lambda i: [(0, 6, None, 0.6)] if i in (1, 2) else [(8, 2, (0,), 0.55), (10, 2, (1,), 0.55), (12, 2, (2,), 0.6), (14, 2, (3,), 0.65)] if i == 3 else [],
    "El hilo": lambda i: [(s, 2, (v,), 0.72 if s == 0 else 0.55) for s, v in zip((0, 3, 4, 7, 8, 11, 12, 15), ((0, 2, 1, 3, 2, 1, 3, 2), (0, 1, 3, 2, 1, 3, 2, 0), (0, 3, 2, 1, 3, 2, 1, 2))[i % 3])],
    "La gran mordida": lambda i: [(s, 2, (v,), 0.7 if s in (0, 8) else 0.52) for s, v in zip((0, 2, 3, 6, 8, 10, 11, 14), (0, 2, 3, 1, 0, 3, 2, 1) if i % 2 else (0, 3, 2, 3, 0, 2, 1, 3))],
    "Se alza la reja": lambda i: [(0, 8, None, 0.6)] if i < 3 else [(0, 4, (0, 1), 0.6), (4, 4, (2,), 0.5), (8, 4, (3,), 0.5)],
}
ORGANILLO = {
    "Las muelas": lambda i: [(0, 3, None, 0.8), (8, 1, (1, 2), 0.55), (10, 1, (0, 2), 0.6)] if i < 6 else [(s, 1, None, 0.6 + 0.02 * s) for s in range(0, 16, 4)] if i == 6 else [(0, 2, None, 0.8)],
    "El pasillo oscuro": lambda i: [(0, 15, None, 0.6)] if i < 7 else [(0, 11, None, 0.75)],
    "Carrera entre colmillos": lambda i: [(s, 1, None, 0.62) for s in ((4, 12), (4, 7, 13), (2, 6, 10), (4, 12, 14), (3, 6, 11), (4, 10, 14), (4, 7, 12, 15))[i]] if i < 7 else [(0, 2, None, 0.8), (4, 2, None, 0.7)],
    "La gran mordida": lambda i: [(s, l, None, 0.7) for s, l in (((2, 1.5), (6, 1), (12, 3)), ((0, 5), (8, 5)), ((2, 1), (6, 1), (10, 1), (14, 1)), ((0, 7), (8, 7)), ((3, 1), (6, 1), (11, 1), (14, 1)),
                                                               ((0, 1.5), (4, 1.5), (8, 1.5), (12, 3)), ((0, 6), (8, 6)), ((2, 1), (6, 1), (8, 1), (12, 3)))[i]],
    "Las dos mandíbulas": lambda i: [(s, l, None, 0.78 if s % 8 == 0 else 0.62) for s, l in (((0, 2.5), (3, 1), (8, 3), (12, 2)), ((0, 2.5), (3, 1), (10, 1), (12, 3)), ((0, 2.5), (3, 1), (6, 1), (11, 1), (14, 1)), ((0, 3), (4, 3), (8, 3), (12, 3)),
                                                               ((1, 1), (3, 1), (5, 1), (7, 1), (12, 3)), ((1, 1), (3, 1), (6, 1), (9, 1), (11, 1), (14, 1)), ((0, 7), (8, 7)), ((0, 2), (4, 2), (8, 1), (12, 2)))[i]],
}


def _ruedas(vueltas):
    """Tres engranajes de 3, 4 y 5 dientes girando a la vez: solo coinciden de vez en cuando."""
    return {d: tuple("".join("x" if (16 * i + s) % d == 0 else "." for s in range(16)) for i in range(vueltas)) for d in (3, 4, 5)}


RUEDAS = _ruedas(8)


def _fondo(c):
    n = c.p.n
    x = id_.fortaleza(n, 1, c.total // 8)
    c.continua("aire", (x.T * (0.5 + 0.5 * c.e_pausa)).T)


def _lejos(c):
    """Lo que pasa en otras salas: rejas que caen, cadenas, muelas que aplastan a otro."""
    for sec, cc, paso, x, g, pan in (
            ("El puente levadizo", 0, 0, im.cadena(0.7, 1, 1.6), 0.7, -0.4), ("El puente levadizo", 1, 8, im.cadena(0.6, 3, 1.2), 0.5, 0.5), ("La mordida", 3, 12, id_.reja(0.5, 1, 0.9), 0.55, 0.7),
            ("El hilo", 2, 12, im.cadena(0.6, 4, 0.8), 0.5, -0.7), ("El hilo", 7, 8, id_.resorte(0.5, 2, 52), 0.5, 0.6), ("El reloj de trampas", 3, 14, id_.reja(0.5, 2, 0.9), 0.5, -0.7),
            ("El pasillo oscuro", 1, 6, id_.reja(0.6, 0, 1.2), 0.8, 0.75), ("El pasillo oscuro", 3, 9, id_.carraca(0.7, 0.6, 9, 15, 2), 0.7, -0.7), ("El pasillo oscuro", 4, 14, im.cadena(0.7, 2, 1.4), 0.7, 0.4),
            ("Las dos mandíbulas", 3, 12, im.cadena(0.6, 5, 0.9), 0.5, 0.6), ("Se alza la reja", 1, 4, id_.carraca(1.2, 0.6, 16, 7, 3), 0.7, 0.4), ("Se alza la reja", 2, 0, im.cadena(0.6, 0, 1.6), 0.6, -0.4)):
        c.evento("lejos", x, c.compases_de(sec, (cc,))[0] * 16 + paso, g, pan)
    for cc in c.compases_de("Las muelas", range(7)):      # al explorar no hay percusión: las muelas se oyen en la sala de al lado
        c.evento("lejos", id_.muela(0.8, cc % 4), cc * 16, 1.0, 0.0)


def _arrastre(seg):
    return id_.carraca(seg, 0.9, 10, 46, 1)


BOCA = Mundo(
    nombre="Digestivo_Boca", base="", bpm=124, swing=0.2, tonica=9, escala=frozenset(ESCALA), titulo="La fortaleza de los colmillos",
    idea="trampas de hueso y hierro: dos mandíbulas que se cierran, y alguien ágil que pasa por el hueco", forma=FORMA, tema=TEMA,
    protagonistas=(
        Voz("dientes", "xilófono de dientes", lambda nt, d, v: id_.diente(nt.midi, v, nt.i % 4),
            tema("El puente levadizo", "La mordida", "Carrera entre colmillos", "La gran mordida", "Las dos mandíbulas", "Se alza la reja"), vel=0.80, tema=True),
        Voz("clavecín", "clavecín", lambda nt, d, v: id_.clavecin(nt.midi, d, v, nt.i % 2), tema("Las muelas", "El reloj de trampas"), vel=0.80, puerta=1.0, tema=True),
        Frase("silbido", "silbido", vm.viento("silbido", vel=0.8, jugadores=1, humano=4.0), tema("El hilo"), tema=True),
        Voz("hilo", "hilo tenso", lambda nt, d, v: id_.clavecin(nt.midi, d, v, nt.i % 2, 0.0), lambda c: [nt for nt in tema("El hilo", octava=-1)(c) if nt.largo >= 3], vel=0.8),
        Voz("organillo solo", "organillo", lambda nt, d, v: id_.organillo(nt.midi, d, v, nt.i % 2), tema("El pasillo oscuro"), vel=0.78, puerta=0.98, tema=True),
        Frase("silbo", "silbido", vm.viento("silbido", vel=0.75, jugadores=1, humano=4.0), escrito(SILBO)),
        Voz("respuesta", "clavecín", lambda nt, d, v: id_.clavecin(nt.midi, d, v, nt.i % 2), escrito(RESPUESTA), vel=0.7),
        Voz("bajo", "cuerda tensa", lambda nt, d, v: id_.cuerda_tensa(nt.midi, d, v, nt.i % 3), relativa(BAJO, 33, ESCALA), vel=0.82, puerta=0.86),
    ),
    secundarios=(
        Acordes("pizzicato", "pizzicato", lambda nt, d, v: id_.pizzicato(nt.midi, v, nt.i % 3), PIZZICATO, entre=(55, 72), n=3, abre=0.35, humano=4.0),
        Acordes("arpegio", "clavecín", lambda nt, d, v: id_.clavecin(nt.midi, d, v, nt.i % 2), ARPEGIO, entre=(52, 72), n=4, abre=0.3),
        Acordes("organillo", "organillo", lambda nt, d, v: id_.organillo(nt.midi, d, v, nt.voz), ORGANILLO, entre=(50, 67), n=3, abre=0.4),
        Voz("guimbarda", "arpa de boca", lambda nt, d, v: id_.guimbarda(nt.midi, d, v, *_boca(nt), nt.i % 3), relativa(GUIMBARDA, 38, ESCALA), vel=0.78, puerta=0.95),
        Voz("contracanto", "organillo", lambda nt, d, v: id_.organillo(nt.midi, d, v, 3), escrito({"El pasillo oscuro": ABAJO["El pasillo oscuro"]}), vel=0.7),
        Voz("mandíbula de abajo", "clavecín", lambda nt, d, v: id_.clavecin(nt.midi, d, v, 1, 0.6), escrito({"Las dos mandíbulas": ABAJO["Las dos mandíbulas"]}), vel=0.85),
        Voz("guimbarda brava", "arpa de boca", lambda nt, d, v: id_.guimbarda(nt.midi, d, v, *((2.0, 0.9), (0.6, 1.9), (1.3, 2.0))[nt.i % 3], 3 + nt.i % 2), relativa(BRAVA, 33, ESCALA), vel=0.88, puerta=0.9),
        Linea("saliva", "ácido", lambda c: im.sint_corrosivo(c.p, c.curva({"La mordida": 0.42, "Las muelas": (0.35, 0.6), "Carrera entre colmillos": (0.45, 0.6), "La gran mordida": 0.6, "Las dos mandíbulas": 0.66}, 0.3),
                                                             240.0, 3400.0, q=7.0, dist=2.2, caida=0.075, garganta=0.30, abajo_octava=0.12), relativa(ACIDO, 57, ESCALA), puerta=0.45),
    ),
    percusion=(
        Golpes("portón", "portón", lambda v, k: id_.porton(v, k % 4), {
            "El puente levadizo": ("X.......x.......", "X.....x...x.....", "X.....X...x.....", "X..x..X.X.x.x.xx"),
            "La mordida": ("X.....X...X.....", "X..X....X.....X.", "X.....X..X..X...", "X..X..X.X...X...", "X.X...X...X.....", "X..X....X.X..X..", "X.....X.X..X..X.", "X.X...X.X...X.X."),
            "El hilo": ("X.....x.....X...", "X.....x.....X.x.", "X.....x...x.X...", "X...X...X.....x.", "X.....x.....X..x", "X.....x..x..X...", "X..X..X..X..X.X.", "X...X..X..X.X.XX"),
            "Las muelas": ("X.......X.X.....", "X.........X..X..", "X.....xxX....X..", "X..X....X.....x.", "X.......X.X..X..", "X....X..X....x.x", "X...X...X.X.XXXX", "X..............."),
            "El reloj de trampas": ("X...X...X...X...", "X...X...X...X..x", "X..X..X..X..X..X", "..X..X..X..X..X.", "X....X....X....X", "....X....X....X.", "X...X..X..X...X.", "X..X..X.X.X.X.X."),
            "Carrera entre colmillos": ("X..X..X.X..X..X.", "X.X...X..XX...X.", "X..X.X..X..X.X..", "X..X..X.X.X.X...", "XX..X..XX..X..X.", "X..XX...X.XX..X.", "X.XX..X.X.XX.XX.", "X...X...X.X.X..."),
            "El pasillo oscuro": ("X...............", "..........x.....", "X...............", "............x..x", "X.....x.........", "X.........x.....", "X...X...X...X...", "X.X.X.XXX.XX...."),
            "La gran mordida": ("X..X..X...X..X..", "X..X....X.X..X..", "X.....X.X..X..X.", "X..X..X.X.....X.", "X.X...X.X.X...X.", "X...X...X...X...", "X..X..X..X..X.X.", "X..X..X.X.X.XXXX"),
            "Las dos mandíbulas": ("X..XX.X.X...X.X.", "X..XX...X.X.X...", "X..XX.X.X..X..XX", "X..X..X.X..X..X.", "X.X.X.X.X...X...", "X.X.X...X.X.X...", "X...X.X.X.XXX.X.", "X...X...XXXXX..."),
            "Se alza la reja": ("X.....x.X.......", "X.........x.....", "X.......x.......", "X.....x.x.......")}, bombo=True),
        Golpes("quijada", "quijada", lambda v, k: id_.quijada(v, k % 5, 0.45), {
            "El puente levadizo": ("............o...", "............x...", "............o...", "....o.......x..x"),
            "La mordida": ("............X...", "....x......X....", "............X.x.", "....x.....X....x", "......x.....X...", "....x......X..x.", "..........X....x", "....x..X....X.X."),
            "El hilo": ("......X.........", "......X.......x.", "......X.....x...", "....X.......X...", "......X......x..", "......X..x....x.", "......X.....X..x", "....X.....X..X.x"),
            "Las muelas": ("............X...", "..........X....x", "............X.x.", "......X.....X...", "............X...", "..........X...X.", "....X.......X...", "................"),
            "El reloj de trampas": ("............o...", "............x...", ".........x......", "........x.....x.", "..........x.....", ".........x....x.", ".......x......x.", "....x...x...X.X."),
            "Carrera entre colmillos": ("....X.......X...", "....X...X....X..", "..X....X..X....X", "....X...X...X.X.", "...X..X....X...X", "....X.X.....X..x", "....X..X....X..X", "....X...X...X.xX"),
            ("El pasillo oscuro", 3): "............o...", ("El pasillo oscuro", 6): "....o.......x...",
            "La gran mordida": ("....X.......X...", "....X..x....X...", "....X.....X....x", "....X......X.X..", "....X..X....X..X", "..X...X...X...X.", "....X...X.X...X.", "....X..X....XxXX"),
            "Las dos mandíbulas": ("......X.....X...", "......X...X...x.", "......X.....X.x.", "....X..X..X.X..X", ".X.X.X.X....X...", ".X.X..X..X.X..X.", "..X...X....X..XX", "X...X.......X..."),
            "Se alza la reja": ("............x...", "............o...", "....x...........", "............x...")}, pan=0.1, zigzag=0.08),
        Golpes("colmillos", "colmillos", lambda v, k: id_.colmillo(v, k % 4, k % 2 == 1), {      # de dos en dos: arriba, abajo
            ("El puente levadizo", 1): "....x.x.........", ("El puente levadizo", 2): "....x.x.........", ("El puente levadizo", 3): "....xx..........",
            "La mordida": ("..xx..xx.....x.X", "xx..........xx..", "..xx..xx.....xx.", "xx..........x.X.", "..xx..xx.....x.X", "xx..........xxX.", "..xx..xx........", "..xx..xx....xXXX"),
            "El hilo": ("xx..............", "xx............xx", "xx..............", "............xx..", "xx..............", "............xx.x", "..........xx....", "............XxXx"),
            "Las muelas": ("..............xx", "..............xx", "............x.xx", "...........xxx..", "..............xx", "..............xx", ".x.x.x.x........", "X..............."),
            "El reloj de trampas": ("..xx..xx..xx....", "..xx..xx..xx....", "..xx..xx..xx....", "......xx..xx..xx", "..xx..xx..xx....", "..xx..xx..xx....", "..xx..xx..xx..xx", "..xx..xx..xx..xx"),
            "Carrera entre colmillos": ("x...x.......x...", "x...x.......x..x", "x...x.......x...", "x...x...xx..xx..", "...x...x...x...x", "...x...x...x..xx", "x...x...x...x...", "..xx..xx....XXXX"),
            ("El pasillo oscuro", 1): "............xx..", ("El pasillo oscuro", 4): "xx..............", ("El pasillo oscuro", 6): "..............xx", ("El pasillo oscuro", 7): "X...X...X.X.....",
            "La gran mordida": ("..xx..xx........", "..............xx", "...x...x......xx", "xx..........xx..", "............xx..", "............xXxX", "....xx......xx..", "....xx......XXXX"),
            "Las dos mandíbulas": (".xx....x..xx....", ".xx....x..xx...x", ".xx....x..xx....", ".xx....x...x...x", ".x.x.x.x....xx..", ".x.x..xx.x.x..xx", "...xx.xx..xx..xx", "..xx..xx....X..."),
            "Se alza la reja": ("..xx......xx....", "......xx........", "", "....xx......xx..")}, zigzag=0.4),
        Golpes("mecanismo", "engranaje", lambda v, k: id_.tic(v, k % 6), {
            "El puente levadizo": ("x...x...x...x...", "x...x...x.o.x...", "x...x...x.o.x.o.", "x.x.x.x.xxxxxxxx"),
            "La mordida": ("x.x.x.x.x.x.x.x.", "x.x.xox.x.x.x.xo", "x.x.x.xox.x.x.x.", "x.xox.x.x.xox.xx"), "El hilo": ("x...x...x...x.x.", "x...x..ox...x...", "x...x...x.x.x...", "x..ox...x...x.oo"),
            "Las muelas": ("....x.x.x.x.x.x.", "....x.x.x.xox.x.", "....x.x.x.x.x.xx", "....x.xox.x.x.x."), ("Las muelas", 6): "xxxxxxxxxxxxxxxx", ("Las muelas", 7): "x...............",
            "Carrera entre colmillos": ("xoxxxoxxxoxxxoxx", "xoxxxoxoxoxxxoxx", "xxoxxoxxoxxoxxox", "xoxxxoxxxoxoxoxo"), ("Carrera entre colmillos", 7): "x.x.xxxxx.x.xxxx",
            "La gran mordida": ("x.xxx.xxx.xxx.xx", "x.xxxoxxx.xxx.xx", "xxx.xxx.xxx.xxxx", "x.xxx.xxx.xoxoxo"), "Las dos mandíbulas": ("x..xx.x.x.x.x.x.", "x..xx.x.x.xxx.x.", "x..xx.x.x.x.x.xx", "x..xx.x.xxxxx.x."),
            ("Las dos mandíbulas", 4): "x.x.x.x.x.x.x.x.", ("Las dos mandíbulas", 5): "x.x.x.xxx.x.x.xx", ("Las dos mandíbulas", 6): "x.xxx.xxx.xxx.xx", ("Las dos mandíbulas", 7): "x...x...xxxxx...",
            "Se alza la reja": ("x.x.x.x.x.x.x...", "x...x...x...x...", "x...x...x.......", "x.......x.......")}, pan=-0.35),
        Golpes("cadena", "cadena", lambda v, k: im.cadena(v, k % 6, 0.09), {
            "El hilo": ("......x.......x.", "......x...x...x."), "Las muelas": ("......x...x.....", "......x.......x."), ("Las muelas", 7): "",
            "Carrera entre colmillos": ("..x...x...x...x.", "..x...x...x.x.x."), "La gran mordida": ("..x...x...x...x.", "..x.x.x...x...x."), "Las dos mandíbulas": ("......x...x...x.", "......x...x.x.x.")}, pan=0.4),
        Golpes("reja", "reja", lambda v, k: id_.reja(v, k % 5, 0.6), {
            **{(s, 0): "X..............." for s in ("La mordida", "Las muelas", "Carrera entre colmillos", "La gran mordida", "Las dos mandíbulas", "Se alza la reja")},
            ("El hilo", 0): "x...............", ("Las muelas", 4): "x...............", ("Las muelas", 7): "X...............", ("La gran mordida", 4): "x...............", ("Las dos mandíbulas", 4): "X...............",
            ("Las dos mandíbulas", 7): "X...X.......X..."}, zigzag=0.15),
        Golpes("resorte", "resorte", lambda v, k: id_.resorte(v, k % 4, 57 + 5 * (k % 3)), {
            ("La mordida", 1): "............x...", ("La mordida", 5): "............x...", ("El hilo", 3): "..............x.", ("Carrera entre colmillos", 3): "..............x.", ("La gran mordida", 5): "............x...",
            ("El pasillo oscuro", 3): "........x.......", ("Se alza la reja", 1): "..........o....."}, pan=-0.2, zigzag=0.35),
        Voz("firma", "tubo", lambda nt, d, v: im.tubo_hueco(nt.midi, v, nt.i % 3), MORDIDA.en({"Las muelas": (1, 3, 5), "Las dos mandíbulas": (3,)}, 45, escala=0.5, desde=8), vel=0.8),      # los tubos del Estómago, muy al fondo
    ),
    motivo=MORDIDA,
    registro={"xilófono de dientes": (64, 90), "clavecín": (44, 91), "silbido": (69, 91), "hilo tenso": (57, 76), "organillo": (50, 84), "cuerda tensa": (33, 64), "pizzicato": (55, 79),
              "arpa de boca": (33, 50), "ácido": (57, 88), "tubo": (45, 72)},
    ambiente=(
        Textura("aire entre los colmillos", _fondo),
        Textura("otras salas", _lejos),
        Golpes("engranajes", "engranaje", lambda v, k: id_.tic(v, (2, 0, 5, 3, 8, 1)[k % 6]), {      # el pulso de cada sección al explorar
            "El puente levadizo": ("x...x...x...x...", "x...x...x...x...", "x...x...x...x...", "x...x...x.x.x.x."), "La mordida": ("x.......x.......", "x.......x...x...", "x.......x.......", "x...x...x......."),
            "El hilo": ("x...........o...", "x.......o......."), "Las muelas": ("......x...x...x.", "......x...x.x.x."), ("Las muelas", 6): "x...x...x.x.xxxx", ("Las muelas", 7): "",
            "El reloj de trampas": RUEDAS[4], "Carrera entre colmillos": ("x.x.x.x.x.x.x.x.", "x.xxx.x.x.xxx.x."), "El pasillo oscuro": (".......x........", "...x.......x....", "..........x.....", ".....x.....x.x.x"),
            ("El pasillo oscuro", 7): "x.x.x.x.xxxx....", "La gran mordida": ("x...x...x...x...", "x...x...x.x.x..."), "Las dos mandíbulas": ("x..x....x...x...", "x..x....x..xx..."), "Se alza la reja": ("x...x...x...x...", "x.....x.....x...", "x.......x.......", "x..............."),
        }, pan=-0.55),
        Golpes("ruedas", "engranaje", lambda v, k: id_.tic(v, 3 * (k % 4)), {"El reloj de trampas": RUEDAS[3]}, pan=0.55),
        Golpes("ruedas", "engranaje", lambda v, k: id_.tic(v, 3 * (k % 4) + 1), {"El reloj de trampas": RUEDAS[5]}, pan=0.1),
        Voz("dientes lejanos", "xilófono de dientes", lambda nt, d, v: id_.diente(nt.midi, v, nt.i % 4), MORDIDA.en({"El puente levadizo": (0,), "El hilo": (3,), "Las muelas": (2,), "El pasillo oscuro": (4,), "Se alza la reja": (2,)}, 69, desde=4), vel=0.6),
    ),
    climax=(
        Golpes("muelas", "muela", lambda v, k: id_.muela(v, k % 4), {
            "Las muelas": ("X...............", "X...............", "X...............", "X.......x......."), "La gran mordida": ("X...............", "", "X...............", ""), "Las dos mandíbulas": ("X.......X.......", "X.......X......."),
            ("Las dos mandíbulas", 7): "X...X...X...X..."}),
        Golpes("chatarra", "chatarra", lambda v, k: im.chatarra(v, k % 5), {
            "La mordida": ("....x.......x...", "....x..o......x.", "....x.....o.x...", "......x..o..x..x"), "El hilo": ("......x.....o...", "......x...o...x.", "......x.....x...", "....x..o....x..x"),
            "Las muelas": ("....x.......x...", "......x.....x..x", "....x.....x.....", "....x..x....x.x."), ("Las muelas", 7): "", "El reloj de trampas": ("....x.......x...", "....x.......x..o", ".........x......", "........x.....x."), "Carrera entre colmillos": ("..x..x.x..x..x.x", "..x.X..x..x.X..x", "x..x..X...x..xX.", "..xxX...x..xX.X.", "..x..x.x..x..xxx", "x.x.X.x...x.X.x.", "..x.X..x..x.X..x", "x...X...x.x.X..."), "La gran mordida": ("..x.X..x..x.X..x", "...xX.x...x.X...", "..x.X..xx...X.xx", "....X..X...xX.X.", "x.x.X.x.x.x.X.x.", "..X...X...X...X.", "..x.X..x..x.X..x", "x.x.X..X..x.XXXX"),
            "Las dos mandíbulas": ("....X..X....X..X", "....X.x...X.X...", "....X..X....X.XX", "..X.X..X..X.X..X", ".X.X.X.X...xX...", ".X.X..X..X.X..X.", "..X.x.X.x..X..XX", "X...X...X...X...")}, pan=-0.12),
        Golpes("látigos", "látigo", lambda v, k: id_.latigo(0.363, v, k % 5), {      # el hilo sale disparado un momento antes de cada nota larga y se engancha con ella
            "El hilo": (".x..............",) * 3 + ("",) + (".x..............",) * 2 + (".............x..", "")}, zigzag=0.5),
        Golpes("trampas", "reja", lambda v, k: id_.reja(v, k % 5, 0.45), {      # las trampas que saltan donde nadie las espera
            "El reloj de trampas": ("............X...", "", "..........X.....", "", "X...............", "....X...........", "", ".......X......X."),
            ("Carrera entre colmillos", 2): "..........X.....", ("Carrera entre colmillos", 5): "............X...", ("El pasillo oscuro", 2): ".............x..", ("El pasillo oscuro", 5): "..............x."}, zigzag=0.35),
        Transicion("La mordida", "llegadas", _arrastre, 12.0, 0.45, golpe=lambda: [(golpe_grave(29, 0.9, 1), 0.35)]),
        Transicion("El hilo", "llegadas", lambda s: id_.latigo(s, 0.9, 1), 6.0, 0.6),
        Transicion("Las muelas", "llegadas", _arrastre, 16.0, 0.5, golpe=lambda: [(id_.muela(1.0, 1), 0.7)], redoble=lambda v, k: id_.colmillo(v, k % 4, k % 2 == 1), patron=("x...x...x.x.xxxx",), g_redoble=0.4),
        Transicion("El reloj de trampas", "llegadas", lambda s: im.presion(s, 0.7, 1)[::-1] * np.float32(0.9), 6.0, 0.2, golpe=lambda: [(id_.resorte(0.9, 1, 50), 0.6)]),
        Transicion("Carrera entre colmillos", "llegadas", _arrastre, 16.0, 0.5, golpe=lambda: [(golpe_grave(29, 1.0, 2), 0.35)], redoble=lambda v, k: im.chatarra(v, k % 5), patron=("........x.x.xxXX",), g_redoble=0.35),
        Transicion("La gran mordida", "llegadas", lambda s: im.presion(s, 1.0, 2), 40.0, 0.4, golpe=lambda: [(id_.muela(1.0, 2), 0.8), (golpe_grave(26, 1.6, 3), 0.35), (id_.reja(1.0, 3, 1.4), 0.4)],
                   redoble=lambda v, k: id_.porton(v, k % 4, 40 + k % 7), patron=("x...x...x...x...", "x.x.x.xxx.xx...."), g_redoble=0.45),
        Transicion("Las dos mandíbulas", "llegadas", _arrastre, 12.0, 0.45, golpe=lambda: [(id_.muela(1.0, 0), 0.7), (id_.reja(1.0, 4, 1.2), 0.35)]),
        Transicion("Se alza la reja", "llegadas", lambda s: id_.carraca(s, 0.8, 30, 12, 4), 8.0, 0.25),
        Transicion("El puente levadizo", "llegadas", lambda s: im.cadena(0.7, 5, s), 10.0, 0.2),
    ),
    mesa={
        # Melodía: el tema manda en el centro
        "dientes": Canal(M, 0.0, (330, 14000), ((1200, 1.5, 0.9), (4500, 3.0, 0.7)), sala=-15, eco=-24, tema=True),
        "clavecín": Canal(M, 0.0, (240, 14000), ((3200, 2.0, 0.8),), pan=-0.08, sala=-15, tema=True),
        "silbido": Canal(M, -2.0, (380, 9000), sala=-11, eco=-16, tema=True),
        "organillo solo": Canal(M, -1.0, (220, 7000), ((900, 1.5, 0.9),), sala=-10, eco=-18, tema=True),
        "hilo": Canal(M, -7.0, (200, 6000), pan=0.3, sala=-16, cede=3),
        "silbo": Canal(M, -7.0, (450, 9000), pan=0.28, sala=-10, eco=-16, cede=2),
        "respuesta": Canal(M, -5.0, (300, 9000), pan=-0.4, sala=-14, cede=2),
        # Armonía: a los lados
        "pizzicato": Canal(R, -5.0, (170, 4200), ((330, 1.5, 0.9),), ancho=1.4, sala=-15, cede=4),
        "arpegio": Canal(R, -7.5, (170, 6500), ((900, -2.0, 0.8),), pan=0.22, ancho=1.3, sala=-15, cede=5),
        "organillo": Canal(R, -8.0, (170, 3200), ((900, -3.0, 0.8),), pan=-0.18, ancho=1.4, sala=-13, cede=5),
        "guimbarda": Canal(R, -5.0, (150, 5200), ((1500, 2.0, 0.8),), pan=-0.32, sala=-18, cede=4),
        "contracanto": Canal(R, -6.0, (190, 3600), pan=0.35, sala=-12, cede=3),
        "mandíbula de abajo": Canal(R, -4.0, (170, 4500), ((500, 1.5, 0.9),), pan=0.18, sala=-16, cede=4),
        # Bajo
        "bajo": Canal(B, 1.0, (36, 2800), ((85, 1.5, 0.9), (380, -2.0, 0.8), (1300, 2.0, 0.9)), ancho=0.0, sala=None, bombeo=0.45, cede=5),
        # Percusión: cada pieza en su altura
        "portón": Canal(P, 1.5, (32, 5000), ((56, 2.0, 1.0), (300, -3.0, 0.9)), ancho=0.0, sala=-26, pico=15),
        "quijada": Canal(P, -3.0, (260, 9000), ((1700, 1.5, 0.8),), sala=-16, cede=3, pico=15),
        "colmillos": Canal(P, -4.0, (650, 16500), ((6500, 4.0, 0.7),), sala=-15, cede=2, pico=16),
        "mecanismo": Canal(P, -8.0, (1500, 16500), ((7500, 4.0, 0.7),), sala=-22),
        "cadena": Canal(P, -8.0, (3800, 17000), ((8500, 3.0, 0.6),), sala=-22),
        "reja": Canal(P, -4.5, (180, 16500), ((6000, 3.0, 0.7),), sala=-13, cede=3),
        "resorte": Canal(P, -7.0, (170, 6000), sala=-14, cede=3),
        "firma": Canal(P, -9.0, (120, 3500), pan=0.25, sala=-14, cede=3),
        # Combate
        "saliva": Canal(C, -3.5, (240, 6500), ((1400, 2.0, 0.9),), pan=0.42, sala=-18, eco=-20, cede=4),
        "guimbarda brava": Canal(C, -4.5, (110, 4600), ((700, 1.5, 0.8),), pan=-0.38, sala=-20, cede=4),
        "látigos": Canal(C, -7.0, (900, 12000), sala=-14, cede=3),
        "trampas": Canal(C, -5.0, (180, 11000), sala=-12, cede=3, pico=15),
        "muelas": Canal(C, 0.0, (34, 4500), ((240, -2.0, 0.8),), ancho=0.0, sala=-20, pico=15),
        "chatarra": Canal(C, -4.0, (170, 9000), sala=-18, cede=3, pico=15),
        "llegadas": Canal(C, -1.0, (34, 12000), ((300, -2.0, 0.8),), sala=-15, cruza=True, pico=15),
        # Ambiente: lo que se oye al explorar
        "aire": Canal(A, -10.0, (180, 6000), ancho=1.3, sala=-20, cede=4),
        "lejos": Canal(A, -4.5, (90, 7000), sala=-3, cede=3),
        "engranajes": Canal(A, -10.0, (700, 11000), sala=-8, cede=2, pico=12),
        "ruedas": Canal(A, -10.5, (700, 11000), sala=-8, cede=2, pico=12),
        "dientes lejanos": Canal(A, -7.0, (380, 7000), pan=0.5, sala=-1),
    },
    cortes={("Carrera entre colmillos", 7): "############....", ("Las dos mandíbulas", 7): "##..##..######.."},      # la fortaleza muerde: todo calla de golpe
    espacio=Espacio(
        salas={A: (2.2, 5500), R: (1.2, 5500), M: (1.1, 7500), B: (0.3, 1500), P: (0.55, 8000), C: (0.9, 6500)},
        resonancias=((690, 0.25, 2), (1240, 0.22, 3), (2150, 0.18, 3)), eco=3, bombeo=0.10),
)
