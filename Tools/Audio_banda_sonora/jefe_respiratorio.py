"""
JEFE DEL RESPIRATORIO: SIN ALIENTO (145 BPM, Fa frigio dominante). 72 compases, 1 min 59 s.

Suena con el Rinovirus, la Reina de la Tosferina, la nave de tuberculosis y el Absceso. La idea es el ahogo: un semitono que no consigue
salir, dos veces, y a la tercera una quinta de golpe. La caja es una tos; el bajo rueda como en el psytrance y los metales de la Tráquea
aquí muerden. Los minijefes usan esta canción sin la capa Melodía: por eso el bajo, la tos y los trombones de Combate ya son una canción.
"""
import compositor_v7 as cv
import instrumentos_mundos as im
import instrumentos_respiratorio as ir
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Voz, escrito, fijo, relativa, tema
from generar_musica_adaptativa import bombo, canto, pluck_trance
from mesa_mundos import Espacio
from taller import canal, en, figura, fondo, gol, hondo, llega, octavas, sucesos

ESCALA = {5, 6, 9, 10, 0, 1, 3}
AHOGO = Motivo((0, 3, 4, 8, 12, 14), (3, 1, 2, 4, 2, 2), "R! b2 R 5! 4 3")

FORMA = (
    Seccion("Entra", "Intro", 4, "F Gb F Gb", fuerza=(0.86, 0.94)),
    Seccion("Primer ataque", "A", 8, "F F Gb F Bbm Ebm Gb F", fuerza=(0.92, 0.96)),
    Seccion("La tos", "A", 8, "F Ebm F Gb F Ebm Bbm Gb", fuerza=(0.92, 0.97)),
    Seccion("Se hincha", "B", 8, "Bbm Gb Ebm F Bbm Gb Ebm Cdim", fuerza=(0.86, 1.0)),
    Seccion("Sin aire", "B", 8, "F F Gb Gb F Ebm Gb Cdim", fuerza=(0.80, 0.96), pausa=(7, 8, 16)),
    Seccion("Silba", "Clímax", 8, "F Gb F Ebm Bbm Gb Ebm F", fuerza=(1.0,)),
    Seccion("Segunda fase", "A", 8, "Bbm Bbm Ebm Ebm Gb Gb F F", fuerza=(0.92, 0.98)),
    Seccion("Todo el aire", "Clímax", 8, "Bbm Gb Ebm F Bbm Ebm Gb F", fuerza=(1.0,)),
    Seccion("Casi cae", "B", 8, "Gb F Gb F Ebm Bbm Gb F", fuerza=(0.90, 0.96)),
    Seccion("Vuelve", "Resolución", 4, "F Gb F Gb", fuerza=(0.92, 0.84)),
)

TEMA = {
    "Entra": ("F4/1! F4/1 r/2 Gb4/2! F4/2 r/8", "Gb4/1! Gb4/1 r/2 Bb4/2! A4/2 r/4 Db5/4!", "F5/1! F5/1 r/2 Gb5/2! F5/2 r/4 C5/4!", "Db5/2! Bb4/2 Gb5/2! Db5/2 Bb5/2! A5/2 Gb5/2 Db5/2"),
    "Primer ataque": (
        "F5/3! Gb5/1 F5/2 r/2 C6/4! Bb5/2 A5/2", "Gb5/2! F5/2 r/2 A4/2 C5/4! F5/4", "Gb5/3! A5/1 Gb5/2 r/2 Db6/4! C6/2 Bb5/2", "A5/6! Gb5/2 F5/4 r/4",
        "Bb5/3! C6/1 Db6/2 r/2 F6/4! Db6/2 Bb5/2", "Gb5/2! Bb5/2 Eb6/4! Db6/2 C6/2 Bb5/4", "Db6/3! Bb5/1 Gb5/2 Bb5/2 C6/3! Db6/1 Bb5/4", "A5/2! C6/2 F5/4! A5/1 Bb5/1 A5/1 Gb5/1 F5/4"),
    "La tos": (
        "r/2 C5/1! C5/1 r/2 C5/1! C5/1 r/2 Db5/1! C5/1 A4/2 r/2", "r/2 Bb4/1! Bb4/1 r/2 Eb5/1! Eb5/1 Gb5/2! F5/1 Eb5/1 Bb4/2 r/2", "r/2 F5/1! F5/1 r/2 F5/1! F5/1 r/2 Gb5/1! F5/1 C5/2 r/2", "Db5/1! Db5/1 r/2 Gb5/1! Gb5/1 r/2 Bb5/6! Gb5/2",
        "A5/1! A5/1 r/2 C6/1! C6/1 r/2 A5/2! Gb5/1 F5/1 r/4", "Gb5/1! Gb5/1 r/2 Bb5/1! Bb5/1 r/2 Gb5/2! F5/1 Eb5/1 r/4", "Db6/1! Db6/1 r/2 Bb5/1! Bb5/1 r/2 F5/2! Gb5/1 A5/1 Bb5/4!", "Db6/2! Bb5/2 Gb5/2 Bb5/2 Db6/1! C6/1 Bb5/1 A5/1 Gb5/1 A5/1 Bb5/1 C6/1"),
    "Se hincha": (
        "Bb4/8! Db5/4 F5/4", "Gb5/10! F5/2 Db5/4", "Eb5/6! F5/2 Gb5/4 Bb5/4", "A5/12! r/4", "Db5/8! F5/4 Bb5/4", "Db6/10! Bb5/2 Gb5/4", "Gb5/4! Bb5/4 Eb6/8!", "C6/4! Eb6/4 Gb6/4! r/4"),
    "Sin aire": (
        "C5/1! r/7 Db5/1! r/7", "C5/2! A4/2 r/12", "Db5/1! r/7 Eb5/1! r/7", "Db5/2! Bb4/2 r/8 Gb4/4", "A4/4! C5/4 F5/8!", "Gb5/4! Eb5/4 Bb4/8", "Bb4/2! Db5/2 Gb5/2! Bb5/2 Db6/4! Bb5/4", "C6/2! Gb5/2 Eb5/2 C5/2 r/8"),
    "Silba": (
        "F6/3! Gb6/1 F6/2 C6/2 A5/2! C6/2 F6/4", "Gb6/2! F6/1 Db6/1 Bb5/2 Db6/2 Gb5/2! Bb5/2 Db6/4", "C6/1! A5/1 C6/1 F6/1 r/2 A5/1 C6/1 F6/2! Eb6/1 Db6/1 C6/4", "Eb6/3! Db6/1 Bb5/2 Gb5/2 Bb5/2! Eb6/2 Gb6/4",
        "F6/4! Db6/2 Bb5/2 Db6/3! F6/1 Bb6/4", "Bb6/2! A6/1 Gb6/1 Db6/2 Gb6/2 Bb5/2! Db6/2 Gb6/4", "Gb6/2! Eb6/2 Bb5/2 Eb6/2 Gb6/1! F6/1 Eb6/1 C6/1 Eb6/1! F6/1 Gb6/1 Bb6/1", "F6/2! C6/2 A5/2! F5/2 r/2 Gb6/1! F6/1 C6/4"),
    "Segunda fase": (      # tres, tres, cuatro, tres, tres
        "Bb4/3! Db5/3! F5/4 Db5/3! Bb4/3", "C5/3! Db5/3! Bb5/4 F5/3! Db5/3", "Eb5/3! Gb5/3! Bb5/4 Gb5/3! Eb5/3", "F5/3! Gb5/3! Eb6/4 Bb5/3! Gb5/3",
        "Gb5/3! Bb5/3! Db6/4 Bb5/3! Gb5/3", "A5/3! Bb5/3! Gb6/4 Db6/3! Bb5/3", "C6/3! A5/3! F5/4 A5/3! C6/3", "Eb6/2! Db6/2 C6/2! Bb5/2 A5/2! Gb5/2 F5/4!"),
    "Todo el aire": (
        "Bb5/3! Db6/1 F6/4! Eb6/2 Db6/2 Bb5/4", "Db6/3! Gb6/1 Bb6/6! Gb6/2 Db6/4", "Gb6/3! Eb6/1 Bb5/2 Eb6/2 Gb6/2! F6/2 Eb6/4", "F6/3! Gb6/1 F6/2 r/2 A6/4! Gb6/2 F6/2",
        "F6/1! Db6/1 Bb5/1 Db6/1 F6/2! Bb6/2 F6/1! Db6/1 Bb5/1 F5/1 Bb5/4", "Eb6/1! Bb5/1 Gb5/1 Bb5/1 Eb6/2! Gb6/2 Eb6/1! Bb5/1 Gb5/1 Eb5/1 Bb5/4", "Db6/2! Bb5/2 Gb6/4! F6/2! Db6/2 Bb5/4", "A5/2! C6/2 F6/2! A6/2 Gb6/2! F6/2 r/4"),
    "Casi cae": (
        "Gb3/4! Bb3/2 Db4/2 Gb4/6! F4/2", "C4/6! A3/2 F3/8", "Bb3/4! Db4/2 Gb4/2 Bb4/6! A4/2", "F4/6! C4/2 A3/8", "Eb4/3! Gb4/1 Bb4/4! Gb4/2 Eb4/2 Bb3/4", "Db4/3! F4/1 Bb4/4! F4/2 Db4/2 Bb3/4", "Db4/2! Gb4/2 Bb4/2! Db4/2 Gb4/2! Bb4/2 Db5/2! Bb4/2", "F4/2! F4/2 A4/2! A4/2 C5/4! r/4"),
    "Vuelve": ("F5/2! r/2 Gb5/2! r/2 F5/4! r/4", "r/4 Db5/2! Bb4/2 Gb4/8", "A4/2! r/2 C5/2! r/2 F5/6! r/2", "Gb5/1! F5/1 Db5/1 Bb4/1 Gb5/1! F5/1 Db5/1 Bb4/1 A4/2! Bb4/2 C5/2! Db5/2"),
}
MORDIDA = {      # el riff de los trombones: esto es lo que queda cuando el minijefe se lleva la melodía
    "Entra": ("F3/1! F3/1 r/2 F3/1! Gb3/1 r/2 F3/1! F3/1 r/2 A3/2! Gb3/2", "Gb3/1! Gb3/1 r/2 Gb3/1! A3/1 r/2 Gb3/1! Gb3/1 r/2 Bb3/2! A3/2", "F3/1! F3/1 r/2 A3/1! Bb3/1 r/2 C4/1! C4/1 r/2 Db4/2! C4/2", "Gb3/2! Bb3/2 Db4/2! Bb3/2 Gb4/2! Db4/2 Bb3/2! Gb3/2"),
    "Primer ataque": ("r/6 F3/1! F3/1 r/8", "F3/2! F3/2 Gb3/2! F3/2 r/4 A3/2! Gb3/2", "r/6 Gb3/1! Gb3/1 r/8", "r/8 F3/1! F3/1 A3/2! C4/2! A3/2", "r/6 Bb3/1! Bb3/1 r/8", "r/8 Eb3/2! Gb3/2 Bb3/2! Gb3/2", "r/6 Gb3/1! Bb3/1 r/4 Db4/2! Bb3/2", "F3/2! F3/2 r/4 A3/1! Bb3/1 A3/1 Gb3/1 F3/4!"),
    "La tos": ("F3/2! r/6 F3/2! r/4 Gb3/2!", "Eb3/2! r/6 Eb3/2! r/4 F3/2!", "F3/2! r/4 A3/2 F3/2! r/4 Gb3/2!", "Gb3/2! r/2 Bb3/2! r/2 Db4/4! Bb3/4", "F3/2! r/6 F3/2! r/2 C4/2! A3/2", "Eb3/2! r/6 Eb3/2! r/2 Bb3/2! Gb3/2", "Bb3/2! r/6 Bb3/2! r/2 Db4/2! F4/2", "Gb3/2! Bb3/2 Db4/2! Bb3/2 Gb4/4! Db4/4"),
    "Se hincha": ("Bb3/1! Bb3/1 r/6 Bb3/1! Bb3/1 r/6", "Gb3/1! Gb3/1 r/6 Gb3/1! Bb3/1 r/6", "Eb3/1! Eb3/1 r/6 Eb3/1! Gb3/1 r/6", "F3/1! F3/1 r/2 A3/1! A3/1 r/2 C4/1! C4/1 r/2 A3/2! F3/2", "Bb3/1! Bb3/1 r/2 Db4/1! Db4/1 r/2 Bb3/1! Bb3/1 r/6", "Gb3/1! Gb3/1 r/2 Bb3/1! Bb3/1 r/2 Db4/1! Db4/1 r/6", "Eb3/1! Eb3/1 r/2 Gb3/1! Gb3/1 r/2 Bb3/1! Bb3/1 r/2 Eb4/4!", "C4/2! Eb4/2 Gb4/2! Eb4/2 C4/4! r/4"),
    "Sin aire": ("", "r/12 Gb3/1! F3/3", "", "r/12 A3/1! Gb3/3", "F3/8! r/8", "Eb3/8! r/8", "Gb3/4! Bb3/4 Db4/8!", "C4/2! Eb4/2 Gb4/4! r/8"),
    "Silba": ("F3/2! r/2 F3/1! F3/1 Gb3/2 r/2 A3/2! C4/2 A3/2", "Gb3/2! r/2 Gb3/1! Gb3/1 A3/2 r/2 Bb3/2! Db4/2 Bb3/2", "F3/2! r/2 A3/1! A3/1 Bb3/2 r/2 C4/2! F4/2 C4/2", "Eb3/2! r/2 Gb3/1! Gb3/1 Bb3/2 r/2 Eb4/2! Bb3/2 Gb3/2", "Bb3/2! r/2 Bb3/1! C4/1 Db4/2 r/2 F4/2! Db4/2 Bb3/2", "Gb3/2! r/2 Bb3/1! Bb3/1 Db4/2 r/2 Gb4/2! Db4/2 Bb3/2", "Eb3/4! Gb3/4 Bb3/4! Eb4/4", "F3/2! F3/2 A3/2! C4/2 r/2 F4/1! F4/1 C4/4!"),
    "Segunda fase": ("Bb3/3! Bb3/3! Bb3/4 Db4/3! Bb3/3!", "Bb3/3! Bb3/3! F4/4 Db4/3! Bb3/3!", "Eb3/3! Eb3/3! Eb3/4 Gb3/3! Eb3/3!", "Eb3/3! Gb3/3! Bb3/4 Gb3/3! Eb3/3!", "Gb3/3! Gb3/3! Gb3/4 Bb3/3! Gb3/3!", "Gb3/3! Bb3/3! Db4/4 Bb3/3! Gb3/3!", "F3/3! F3/3! A3/4 F3/3! Gb3/3!", "F3/2! A3/2 C4/2! A3/2 F3/2! Gb3/2 F3/4!"),
    "Todo el aire": ("Bb3/4! F3/2 Bb3/2 Db4/4! Bb3/4", "Gb3/4! Db4/2 Gb3/2 Bb3/4! Db4/4", "Eb4/4! Bb3/2 Eb4/2 Gb4/4! Eb4/4", "F3/2! A3/2 C4/2! F4/2 A3/2! C4/2 F4/4!", "Bb3/1! Bb3/1 r/2 Bb3/1! Bb3/1 r/2 F4/2! Db4/2 Bb3/4!", "Eb4/1! Eb4/1 r/2 Eb4/1! Eb4/1 r/2 Bb3/2! Gb3/2 Eb3/4!", "Gb3/2! Bb3/2 Db4/4! Bb3/2! Db4/2 Gb4/4!", "F3/2! F3/2 A3/2! C4/2 Gb4/2! F4/2 r/4"),
    "Vuelve": ("F3/2! r/2 F3/2! r/2 F3/2! F3/2 r/4", "Gb3/2! r/2 Gb3/2! r/2 Bb3/4! r/4", "F3/2! r/2 F3/2! r/2 A3/2! C4/2 r/4", "Gb3/2! Bb3/2 Db4/2! Bb3/2 A3/2! Bb3/2 C4/2! Db4/2"),
}
CONTRA_AGUDO = {"Casi cae": ("r/8 Db6/2! Bb5/2 Gb5/4", "r/8 C6/2! A5/2 F5/4", "r/8 Gb6/2! Db6/2 Bb5/4", "r/8 F6/2! C6/2 A5/4", "r/8 Eb6/1 Gb6/1 Eb6/1 Bb5/1 Gb5/4", "r/8 Db6/1 F6/1 Db6/1 Bb5/1 F5/4", "Db6/1 Bb5/1 Db6/1 Gb6/1 r/4 Db6/1 Bb5/1 Db6/1 Gb6/1 r/4", "r/8 C6/2! Eb6/2 F6/4!"),
                "Se hincha": ("", "r/12 Db6/1! C6/1 Bb5/2", "", "r/8 C6/1! Bb5/1 A5/1 Gb5/1 F5/4", "", "r/12 Gb6/1! F6/1 Db6/2", "", "")}

RUEDA = {      # el bajo rueda detrás de cada bombo
    "Entra": ("r R R R r R R R r R R R r R b2 b2", "r R R R r R R R r R R 3 r 5 3 R", "r R R R r R R R r R R R r 5 5 3", "r R R R r 3 3 3 r 5 5 5 r 3 b2 R"),
    "Primer ataque": ("r R R R r R R R r R R R r R R b2", "r R R R r R R 3 r R R R r b2 R r", "r R R R r R R R r 5 5 5 r R R R", "r R R R r R 3 5 r R R R r r r r", "r R R R r R R R r 5 5 5 r 3 3 3", "r R R R r 3 3 3 r 5 5 5 r R R R", "r R R R r R R R r 3 3 3 r 5 5 5", "r R R R r R R R r 3 b2 R r R R R"),
    "La tos": ("r R r R R r R r r R r R R r b2 r", "r R r R R r R r r 3 r 3 5 r 3 r", "r R r R R r R r r R r R R r 3 r", "r R r R R r R r r 5 5 5 r 3 b2 R", "r R r R R r R r r R r 3 5 r R r", "r R r R R r 3 r r R r R 5 r 3 r", "r R r R R r R r r 5 r 5 R+12 r 5 r", "r R R R r 3 3 3 r 5 5 5 r R+12 5 3"),
    "Se hincha": ("R! - - - - - - - r R R R r R R R", "R! - - - - - - - r R R R r 3 3 3", "R! - - - - - r r r R R R r 5 5 5", "r R R R r R R R r 3 3 3 r 5 5 5", "R! - - - r R R R r R R R r 3 3 3", "R! - - - r R R R r 5 5 5 r 3 3 3", "r R R R r 3 3 3 r 5 5 5 r R+12 R+12 R+12", "R R R R 3 3 3 3 5 5 5 5 r r r r"),
    "Sin aire": ("R! - - - - - r r r r r r r r R b2", "R! - - - r r r r r r r r r r r r", "R! - - - - - r r r r r r r r R b2", "R! - - - r r r r r r r r R r 3 r", "r R r r r R r r r R r r r R r r", "r R r R r R r R r R r R r R r R", "r R R R r R R R r 3 3 3 r 5 5 5", "R! R R R 3 3 3 3 r r r r r r r r"),
    "Silba": ("r R R R r R R+12 R r R R R r 3 5 R+12", "r R R R r R R+12 R r 5 5 5 r 3 b2 R", "r R R R r 5 5 5 r R R+12 R r 3 b2 R", "r R R R r R 3 5 r R R R r R+12 5 3", "r R R R r 5 R+12 5 r R R R r 3 3 3", "r R R R r 3 5 3 r R R R r 5 R+12 5", "r R R R r 3 3 3 r 5 5 5 r R+12 R+12 R+12", "r R R R r 5 5 5 r r R b2 r R R R"),
    "Segunda fase": ("R! r r R r r R r R r R! r r R r r", "R! r r R r r 5 r 5 r R! r r 3 r r", "R! r r R r r R r 3 r R! r r R r r", "R! r r 3 r r 5 r 5 r 3! r r R r r", "R! r r R r r R r R r 5! r r 3 r r", "R! r r 3 r r 5 r R+12 r 5! r r 3 r r", "R! r r R r r 3 r R r R! r r b2 r r", "R! r R r 3! r 3 r 5! r 3 r b2! r R r"),
    "Todo el aire": ("r R R+12 R r R R+12 R r R 5 R r 3 5 3", "r R R+12 R r 3 5 3 r R R R r 5 R+12 5", "r R R+12 R r R 5 R r 3 3 3 r 5 5 5", "r R R R r 3 3 3 r 5 5 5 r R+12 5 3", "r R R+12 R r R R+12 R r 5 3 R r R R R", "r R R+12 R r R 3 5 r R R+12 5 r 3 R R", "r R 3 5 r R R+12 5 r 3 5 R+12 r 5 3 R", "r R R R r 3 3 3 r b2 b2 R r r r r"),
    "Casi cae": ("R! - - - r r R R r r R R r r R R", "R! - - - r r R R r r 3 3 r r b2 b2", "R! - - - r r R R r r 5 5 r r 3 3", "R! - - - r r R R r r R R r 5 3 b2", "r R R R r r r r r R R R r r r r", "r R R R r r r r r 5 5 5 r r r r", "r R R R r 3 3 3 r R R R r 5 5 5", "R! r R r 3! r 3 r 5! r 5 r r r r r"),
    "Vuelve": ("r R R R r R R R r R R R r r r r", "r R R R r R R R r 3 3 3 r R R R", "r R R R r R R R r 5 5 5 r r r r", "r R R R r 3 3 3 r 5 5 5 r 3 b2 R"),
}


def _psico(i):
    """El arpegio que marea: siete notas por vuelta sobre dieciséis pasos, nunca cae dos veces igual."""
    v = (0, 2, 4, 3, 5, 1, 6)
    return [(s, 1, (v[(16 * i + s) % 7],), 0.66 if s % 4 == 0 else 0.5) for s in range(16) if (16 * i + s) % 7 != 5]


JEFE = Mundo(
    nombre="Respiratorio_Jefe", base="", bpm=145, tonica=5, escala=frozenset(ESCALA), titulo="Sin aliento",
    idea="algo enorme que te quita el aire: ahoga, tose y silba", forma=FORMA, tema=TEMA,
    protagonistas=(
        Frase("trompetas", "trompeta", vm.viento("trompeta", vel=0.94, jugadores=3, suelta=0.84), tema("Entra", "Primer ataque", "La tos", "Sin aire", "Segunda fase", "Vuelve"), tema=True),
        Frase("trompetas", "trompeta", vm.viento("trompeta", vel=0.96, jugadores=3, suelta=0.84), octavas(tema("Silba", "Todo el aire")), tema=True),
        Frase("trompas", "trompa", vm.viento("trompa", vel=0.94, jugadores=3), octavas(tema("Se hincha")), tema=True),
        Frase("trombones", "trombón", vm.viento("trombon", vel=0.95, jugadores=3), tema("Casi cae"), tema=True),
        Linea("filo", "sintetizador", lambda c: cv.sint_lead("super", 1500.0, 3.4, ataque=0.004, caida=0.16, sosten=0.42, dist=1.8, voces=4, desafino=0.006), tema("Silba", "Todo el aire", "Segunda fase"), puerta=0.8),
        Frase("chillido", "flautín", vm.viento("flautin", vel=0.8, jugadores=1), escrito(CONTRA_AGUDO)),
        Voz("rueda", "bajo que rueda", lambda nt, d, v: ir.bajo_rodante(nt.midi, d, v, 0.5 if nt.seccion in ("Sin aire", "Se hincha") else 0.72), relativa(RUEDA, 29, ESCALA), vel=0.86, puerta=0.82),
        Linea("sub", "sub", lambda c: im.sint_sub_redondo, relativa({s: ("R! - - - - - - - - - - - - - r r",) for s in ("Se hincha", "Sin aire", "Casi cae")}, 29, ESCALA), puerta=0.9),
    ),
    secundarios=(
        Acordes("coro", "coro", lambda nt, d, v: canto(nt.midi, d, "a", 3, 0.10) * v, {"Se hincha": None, "Silba": figura("*---*---*-------", "*-------*---*---", v=0.62), "Todo el aire": figura("*-------*-------", "*---*---*---*---", v=0.66), "Casi cae": figura("*-----------....", v=0.6), "Entra": figura("", "", "*-------........", "*---*---*-*-*-*-", v=0.55),
                                                                                           "Sin aire": figura("", "", "", "", "*---------------", "*---------------", "*---*---*---*---", "*-*-*-*-", v=0.55)}, entre=(53, 72), n=3, abre=0.4),
        Acordes("cuerdas", "cuerdas cortas", lambda nt, d, v: ir.spiccato(nt.midi, v, nt.i % 4, 0.09), {
            "Entra": figura("b.b.m.b.t.b.m.bb", v=0.6), "Primer ataque": en("2468", figura("b..b..m.b..b.t..", "b..m..t.b.m.t.m.", "b..b..m.t..m.b..", "b.m.t.m.b.......", "", "b.b.b.m.m.m.t.t.", "", "bmtbmtbm........", v=0.62)), "La tos": figura("..b...b...b..tm.", "..m...t...m.t.b.", v=0.6), "Segunda fase": figura("b..m..t...m..b..", "b..t..m...t..m..", v=0.62),
            "Todo el aire": en("3478", figura("bmtmbmtmbmtmbmtb", "btmtbtmtbmbtmtbt", v=0.6)), "Vuelve": figura("b.b.m.b.t.b.....", v=0.6), "Silba": en("2467", figura("b.tmb.tmb.tmbtmt", "bt.mbt.mbtm.tmbt", v=0.6))}, entre=(53, 74), n=4, abre=0.5, humano=3.0),
        Acordes("coral", "trombones", lambda nt, d, v: im.trombon(nt.midi, d, v, 2, 0.35), {"Primer ataque": figura("*---............", "........*---....", v=0.6), "Se hincha": None, "Segunda fase": figura("*-----*---*-----", "*-----*---*-----", v=0.55), "Todo el aire": figura("*-------*---*---", v=0.6), "Sin aire": figura("*-------........", v=0.5)}, entre=(48, 67), n=3, vel=0.6, abre=0.5),
        Frase("mordida", "trombón", vm.viento("trombon", vel=0.96, jugadores=3, suelta=0.8), escrito(MORDIDA)),
        Acordes("mareo", "pluck", lambda nt, d, v: pluck_trance(nt.midi, d, 1.0) * v, {"Primer ataque": en("1357", _psico), "Silba": en("1358", _psico), "Todo el aire": en("12567", _psico), "Segunda fase": en("2468", _psico), "Casi cae": en("5678", _psico)} | {"Sin aire": figura("", "", "", "", "0.......1.......", "0...1...2...1...", "0.1.2.3.2.1.2.3.", "01234567", v=0.5), "La tos": figura("0...2...1...3.2.", "..1...3...2.4.1.", v=0.55), "Se hincha": figura("0..1..2..3..4..5", "5..4..3..2..1..0", v=0.5)},
                entre=(65, 82), n=4, abre=0.65),
        Acordes("golpes de metal", "trombones", lambda nt, d, v: im.trombon(nt.midi, d, v, 3), {"Primer ataque": en("2457", figura("*-......*-......", "*-....*-....*-..", v=0.8)), "La tos": figura("*-..............", "*-......*-......", "*-..............", "*-..*-..*---*---", v=0.8), "Silba": en("13478", figura("*-....*-*-......", "*-..*-..*-....*-", v=0.84)),
                                                                                             "Todo el aire": en("1468", figura("*-......*-..*-..", "*-..*-..*-......", v=0.84)), "Casi cae": figura("*---....*-......", v=0.76)}, entre=(41, 60), n=3, abre=0.5),
    ),
    percusion=(
        Golpes("bombo", "bombo", fijo(bombo("psy")), {
            "Entra": gol("1111 1111 1111 1h1h"), "Primer ataque": gol("1111 1115 1111 1190 1111 1151 1111 1110"), "La tos": gol("1015 1b11 1019 1111 1015 1b01 1111 1hhh"), "Se hincha": gol("1000 1000 1010 1111 1010 1010 1111 hhh0"), "Sin aire": gol("1000 0000 1000 0009 1000 1010 1111 hh00"),
            "Silba": gol("1111 1112 1111 1b11 1111 1115 1111 1191"), "Segunda fase": gol("3415 34a1 3415 1341 3415 341a 3411 hhh1"), "Todo el aire": gol("1111 1121 1115 1111 1h11 1h11 1111 1h10"), "Casi cae": gol("1000 1010 1000 1015 1010 1010 1111 1110"), "Vuelve": gol("1111 1110 1111 1111")}, bombo=True),
        Golpes("tos", "tos", lambda v, k: ir.tos(v, k % 6), {      # de dos en dos, y a veces un ataque entero
            "Entra": gol("0101 0101 0101 01TK"), "Primer ataque": gol("0101 010j 0101 0T0a 0101 0b01 0101 01TT"), "La tos": gol("0j0J 0J0j 0j0J 0J7K 0j0J 0J0J 0J07 iiii"), "Se hincha": gol("0000 0001 0000 0101 0001 0101 0101 aaTi"), "Sin aire": gol("0000 000J 0000 00JJ 0001 0010 0101 T7J0"),
            "Silba": gol("0101 01v1 010j 0T01 0101 0b01 0T0T MMMK"), "Segunda fase": gol("0015 0g10 0015 0g1a 0015 0g10 0101 MMMM"), "Todo el aire": gol("0101 0b0T 0101 0TJK 0T01 0T01 0101 TTTi"), "Casi cae": gol("0010 0010 0010 00TJ 0010 0010 0101 11K0"), "Vuelve": gol("0101 0J00 0101 0TKi")}, humano=2.0),
        Golpes("palmas", "caja", lambda v, k: ir.caja_militar(v * 0.9, k % 5), {
            "Primer ataque": gol("0000 0101 0000 0100 0101 0000 0101 0000"), "Silba": gol("0101 0101 0101 01sK 0101 0101 0101 xx7i"), "Todo el aire": gol("0101 010s 0101 0n0K 0101 0101 01sM e7ei"), "Segunda fase": gol("00s1 0s1o 00s1 0s1K 00s1 0s1o 0101 7777"), "Se hincha": gol("0000 0000 0000 000x 0000 00xx xxxx 77i0"), "Vuelve": gol("0101 0000 0101 0077"), "Casi cae": gol("0000 0000 0000 0077 0000 0000 xxxx a770")}, pan=0.1),
        Golpes("platillo", "platillo", lambda v, k: im.plato_banda("abierto" if k % 4 == 3 else "cerrado", v, k % 4), {
            "Entra": gol("4444 4444 4444 44BB"), "Primer ataque": gol("4444 aaaa 4444 444v SSSS 44G4 aaaa 4400"), "La tos": gol("B4B4 4B4B B4B4 44v4 B4B4 4BB4 4444 B4v0"), "Silba": gol("SSSS 4444 aaaa SS4v 4B4B BSSS aaaa 4400"), "Segunda fase": gol("bcab bcaa bcab bcba bcab cbab aaaa 7777"),
            "Todo el aire": gol("SSSS 0000 4444 aaKv SBSB aaaa 4444 44K0"), "Casi cae": gol("0004 0044 0004 0444 4444 4444 4444 4400"), "Vuelve": gol("4444 4400 4444 4444"), "Se hincha": gol("0000 0005 0005 5555 5555 5555 aaaa 7770")}, pan=-0.28),
        Golpes("válvulas", "válvula", lambda v, k: im.valvula(v, k), {"Primer ataque": gol("l0lm 0000 l0lm 5bcm 0000 5b0l l0lm 0000"), "Segunda fase": gol("Cxbk ck5b Cxbk bk5l ckcb Cxbk aaaa 0000"), "Sin aire": gol("5000 0500 0050 0005 5050 0505 5555 aa00"), "Silba": gol("0l0m l0m0 0l0m l0m7 0l0m l0m0 lmlm 0000")}, zigzag=0.6),
        Golpes("timbales", "timbal", lambda n, v, k: ir.timbal(n, v, k % 4, 1.0), {"Se hincha": gol("1000 1000 1009 10aa 1010 1019 1a1a 7770"), "Casi cae": gol("1009 1000 1009 1099 1099 1099 1a1a 1110"), "Sin aire": gol("1000 0000 1000 0000 1000 1000 1010 1100"), "Entra": gol("1000 1000 1010 1a1a")}, tonos=("R",), lo=36, humano=2.0),
        Golpes("platos", "platos de mano", lambda v, k: ir.platos_mano(v, k % 4, 1.7), {"Primer ataque": gol("1000 0000 0000 0000 1000 0000 0000 0000"), "La tos": gol("1000 0000 0000 0000 0000 0000 0000 0010"), "Se hincha": gol("1000 0000 0000 1000 1000 0000 0000 0000"), "Silba": gol("1000 0000 1000 0000 1000 0000 1000 0000"), "Segunda fase": gol("1000 0000 1000 0000 1000 0000 1000 0000"),
                                                                                            "Todo el aire": gol("1000 1000 0000 1000 1000 0000 1000 0010"), "Casi cae": gol("1000 0000 1000 0000 0000 0000 0000 0000"), "Vuelve": gol("1000 0000 0000 0000")}, pan=0.05),
    ),
    motivo=AHOGO,
    registro={"trompeta": (50, 90), "trompa": (44, 80), "trombón": (38, 75), "sintetizador": (55, 96), "flautín": (62, 100), "bajo que rueda": (26, 60), "sub": (26, 48), "coro": (45, 80), "cuerdas cortas": (45, 84), "trombones": (38, 72), "pluck": (60, 102), "timbal": (33, 55)},
    ambiente=(
        fondo("pecho", "pecho", lambda c: ir.corrientes(c.p.n, 3, 9), 0.6),
        sucesos("respiraciones", "ahogos", *((s, cc, 0, (lambda k=k, i=i: im.soplo(1.5, i, 0.9, k)), 0.8, -0.5 if k % 2 else 0.5) for k, (s, cc, i) in enumerate((("Entra", 0, True), ("Entra", 2, False), ("Primer ataque", 3, True), ("Primer ataque", 7, False), ("La tos", 1, True), ("La tos", 5, False), ("Se hincha", 0, True), ("Se hincha", 2, True), ("Se hincha", 4, True),
                 ("Se hincha", 6, True), ("Sin aire", 1, False), ("Sin aire", 3, False), ("Sin aire", 5, True), ("Silba", 3, True), ("Segunda fase", 1, True), ("Segunda fase", 5, False), ("Todo el aire", 3, True), ("Casi cae", 1, False), ("Casi cae", 3, False), ("Casi cae", 5, True), ("Vuelve", 1, True)))),
                ("Sin aire", 0, 8, lambda: ir.tos(0.7, 2), 0.7, 0.5), ("Sin aire", 2, 8, lambda: ir.tos(0.7, 3), 0.7, -0.5), ("Sin aire", 6, 0, lambda: ir.ahogo(1.4, 0.8, 1), 0.6, 0.3), ("Casi cae", 7, 8, lambda: ir.ahogo(0.7, 0.8, 2), 0.6, -0.3)),
        Golpes("válvulas lejanas", "válvula", lambda v, k: im.valvula(v, k), {s: gol(t) for s, t in {"Entra": "b5b5 b5a0 b5b5 aaaa", "Primer ataque": "b5a0 b509 5b5a a990 b5a5 9b09 b5b5 9990", "La tos": "0j0j j0j0 0j0j jj77 0j0j j00j jjjj aaaa", "Se hincha": "9000 9009 9090 9999 9099 9999 aaaa 7770", "Sin aire": "9000 0900 0090 0009 9090 0909 9999 aa00",
                                                                                              "Silba": "b5b5 a5b9 b5a5 bbaa b5b5 5b5b aaaa 7700", "Segunda fase": "b5cb b5a9 cbb5 9caa b5cb a5b9 aaaa 7777", "Todo el aire": "aaaa laaa alal aa77 abab baba aaaa aa00", "Casi cae": "9090 9000 9090 9009 9999 9999 aaaa a990", "Vuelve": "b5b5 b500 b5b5 aaaa"}.items()}, zigzag=0.6),
    ),
    climax=(
        llega("Primer ataque", lambda s: ir.ahogo(s, 0.9, 3), 8.0, 0.4, golpe=lambda: [hondo(29, 1.2, 1, 0.42)]),
        llega("La tos", None, golpe=lambda: [(ir.tos(1.0, 1), 0.6), hondo(29, 1.0, 2, 0.35)], redoble=lambda v, k: ir.tos(v, k % 6), patron=("........x.x.xxxx",), gr=0.4),
        llega("Se hincha", lambda s: im.soplo(s, True, 1.0, 4), 16.0, 0.6, golpe=lambda: [hondo(22, 2.0, 3, 0.5)]),
        llega("Sin aire", lambda s: im.soplo(s, False, 1.0, 5), 8.0, 0.4, golpe=lambda: [hondo(29, 1.8, 4, 0.45)]),
        llega("Silba", lambda s: ir.ahogo(s, 1.0, 0), 20.0, 0.75, golpe=lambda: [hondo(29, 1.8, 5, 0.48), (ir.estornudo(0.9, 4), 0.45), (im.lamina(0.9, 1, 1.4), 0.3)]),
        llega("Segunda fase", lambda s: ir.plato_crece(s, 0.9, 1), 8.0, 0.35, golpe=lambda: [hondo(22, 1.2, 6, 0.4)]),
        llega("Todo el aire", lambda s: ir.ahogo(s, 1.0, 4), 16.0, 0.55, golpe=lambda: [hondo(22, 1.8, 7, 0.48), (im.lamina(0.9, 3, 1.4), 0.3)], redoble=lambda v, k: ir.timbal(41, v, k % 4, 0.5), patron=("x...x...x.x.xxxx",), gr=0.35),
        llega("Casi cae", None, golpe=lambda: [hondo(18, 2.0, 8, 0.5), (im.lamina(0.8, 2, 1.6), 0.3)]),
        llega("Vuelve", lambda s: ir.plato_crece(s, 0.9, 5), 10.0, 0.35, golpe=lambda: [hondo(29, 1.0, 9, 0.38)]),
        llega("Entra", lambda s: ir.ahogo(s, 0.8, 5), 8.0, 0.35, golpe=lambda: [hondo(29, 1.0, 10, 0.35)]),
    ),
    mesa={
        "trompetas": canal(M, 0.0, "trompeta", hueco=(240, 13000), sala=-15, eco=-22, tema=True), "trompas": canal(M, 0.0, "trompa", hueco=(140, 6500), tema=True), "trombones": canal(M, 0.0, "trombon", tema=True), "filo": canal(M, -4.0, "lead", hueco=(420, 11000), ancho=1.2, eco=-18), "chillido": canal(M, -5.0, "flauta", pan=0.3, eco=-16),
        "rueda": canal(B, 0.5, "bajo", hueco=(38, 3400), bombeo=0.55), "sub": canal(B, -2.0, "sub"),
        "coro": canal(R, -6.0, "coro", cede=4), "cuerdas": canal(R, -5.0, None, hueco=(180, 8500), ancho=1.3, sala=-16, cede=4), "coral": canal(R, -7.0, "trombon", hueco=(150, 3000), ancho=1.4, cede=5),
        "bombo": canal(P, 2.0, "bombo", hueco=(34, 7500)), "tos": canal(P, -0.5, "caja", hueco=(180, 10000), eq=((560, 1.5, 0.9), (2500, 1.5, 0.8))), "palmas": canal(P, -4.5, "caja"), "platillo": canal(P, -8.0, "agudos", pan=-0.28), "válvulas": canal(P, -8.5, "metal", hueco=(900, 13000), sala=-20), "timbales": canal(P, -2.5, "tambor", hueco=(60, 3400)), "platos": canal(P, -5.0, "platos", hueco=(500, 14000)),
        "mordida": canal(C, -1.0, "trombon", pan=-0.15, sala=-17, cede=4), "mareo": canal(C, -4.5, "arpegio", eco=-16, bombeo=0.3), "golpes de metal": canal(C, -3.0, None, hueco=(95, 4800), eq=((1600, 2.0, 0.9),), pan=0.2, ancho=1.3, sala=-16, cede=4), "llegadas": canal(C, 0.0, "llegadas"),
        "pecho": canal(A, -9.0, None, hueco=(220, 9000), ancho=1.3, sala=-18, cede=4), "ahogos": canal(A, -4.5, None, hueco=(200, 10000), sala=-8, cede=3), "válvulas lejanas": canal(A, -9.0, "golpes lejanos", hueco=(700, 11000)),
    },
    cortes={("Primer ataque", 3): "############.###", ("La tos", 7): "#.#.#.##########", ("Todo el aire", 7): "############....", ("Casi cae", 7): "############...."},
    espacio=Espacio(salas={A: (3.0, 6000), R: (1.9, 5500), M: (1.4, 7500), B: (0.3, 1500), P: (0.6, 8500), C: (1.1, 7000)}, resonancias=((349, 0.35, 2), (698, 0.3, 2)), eco=3, bombeo=0.09),
)
