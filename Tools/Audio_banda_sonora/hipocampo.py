"""
HIPOCAMPO: LA BIBLIOTECA DE LOS RECUERDOS (174 BPM, Si bemol menor). 96 compases, 2 min 12 s.

La idea es un recuerdo incompleto: la caja de música empieza la melodía y le faltan notas; más tarde vuelve, pero una nota es otra. Solo
cerca del final se recuerda entera, y enseguida empieza a borrarse. Debajo, un break ligero que nunca se detiene: el suelo desaparece si te
quedas quieto.
"""
import compositor_v7 as cv
import instrumentos_mundos as im
import instrumentos_nervioso as iv
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Golpes, Linea, Motivo, Mundo, Seccion, Voz, escrito, fijo, relativa, segunda, tema
from generar_musica_adaptativa import bombo, caja, platos, rhodes, sint_reese
from mesa_mundos import Espacio
from taller import canal, en, figura, fondo, gol, hondo, llega, octavas, sucesos

ESCALA = {10, 0, 1, 3, 5, 6, 8}
PLIEGUE = Motivo((0, 3, 6, 10), (3, 3, 4, 6), "5 2+12 7 3")

FORMA = (
    Seccion("La puerta de la biblioteca", "Intro", 8, "Bbm Gb Bbm Gb Ebm Gb F F", fuerza=(0.68, 0.84)),
    Seccion("Un recuerdo con huecos", "A", 8, "Bbm Ebm F Ab,Bbm Bbm Ebm F Bbm", fuerza=(0.80, 0.88)),
    Seccion("Las estanterías", "A", 8, "Bbm7 Ebm7 Ab Db Gb Ebm F Bbm", fuerza=(0.86, 0.93)),
    Seccion("El suelo se borra", "B", 8, "Gb Ab Bbm Db Gb Ab F F", fuerza=(0.88, 0.96)),
    Seccion("¿Fue así?", "A", 8, "Db Ab Ebm Gb Db F Gb F", fuerza=(0.84, 0.90)),
    Seccion("El pasillo que no estaba", "B", 8, "Ebm Bbm Gb Db Ebm Bbm Cm7b5 F", fuerza=(0.76, 0.88)),
    Seccion("Las páginas vuelan", "A", 8, "Bbm Ab Gb F Bbm Ab Gb F", fuerza=(0.90, 0.97)),
    Seccion("Quieto no", "B", 8, "Gb Gb Ab Ab Adim Adim F F", fuerza=(0.82, 1.0), pausa=(7, 4, 16)),
    Seccion("El recuerdo entero", "Clímax", 8, "Bbm Ebm F Ab,Bbm Gb Ebm F Bbm", fuerza=(1.0,)),
    Seccion("Todo a la vez", "Clímax", 8, "Gb Ab Bbm Db Gb Ab F Bbm", fuerza=(1.0,)),
    Seccion("Se vuelve a borrar", "B", 8, "Bbm Gb Db Ab Ebm Gb F F", fuerza=(0.95, 0.86)),
    Seccion("La última página", "Resolución", 8, "Bbm Gb Bbm Gb Ebm F Bbm F", fuerza=(0.76, 0.66)),
)

TEMA = {
    "La puerta de la biblioteca": ("F5/3 C6/3 r/10", "", "r/8 Ab5/4 Db5/4", "r/4 Bb5/4 Gb5/8", "Eb5/6 r/10", "r/8 Db6/3 Bb5/3 r/2", "C6/4 A5/4 F5/8", "r/12 F5/2 A5/2"),
    "Un recuerdo con huecos": ("F5/3 C6/3 r/4 Db5/6", "Eb5/6 r/10", "F5/3 r/3 A5/4! Db5/6", "r/6 C5/4 Bb4/6", "F5/3 C6/3 Ab5/4 r/6", "r/4 Gb5/3 Eb5/3 Bb4/6", "F5/3 C6/3 A5/4! Eb6/6", "Db6/6 C6/4 Bb5/6"),
    "Las estanterías": (
        "Db5/2 F5/2 Bb5/3! Ab5/1 F5/4 Db5/4", "Gb5/3! Bb5/3 Db6/2 Bb5/4 Gb5/4", "C6/3! Ab5/3 Eb5/2 C5/4 Eb5/4", "F5/6! Ab5/2 Db6/8", "Db6/3! Bb5/3 Gb5/2 Db6/2 Eb6/2 F6/4", "Gb6/4! Eb6/2 F6/2 Gb6/4 Eb6/4", "A5/3! C6/3 F6/2 Eb6/4 C6/4", "Db6/2! C6/2 Bb5/6 r/6"),
    "El suelo se borra": (      # cada nota es un escalón que ya no está
        "Bb5/1! r/1 Db6/1 r/1 Gb5/1! r/1 Bb5/1 r/1 Db5/1! r/1 Gb5/1 r/1 Bb5/2 Ab5/2", "C6/1! r/1 Eb6/1 r/1 Ab5/1! r/1 C6/1 r/1 Eb5/1! r/1 Ab5/1 r/1 C6/2 Bb5/2", "Db6/1! r/1 F6/1 r/1 Bb5/1! r/3 F5/1! r/1 Bb5/1 r/1 Db6/2 r/2", "F6/2! Db6/2 Ab5/2 F5/2 Ab5/2! Db6/2 F6/2 Ab6/2",
        "Gb6/3! Db6/3 Bb5/2 Gb5/3! Bb5/3 Db6/2", "Eb6/3! C6/3 Ab5/2 Eb5/3! Ab5/3 C6/2", "A5/1! C6/1 F6/1 C6/1 A5/1! F5/1 A5/1 C6/1 F6/1! A6/1 F6/1 C6/1 A5/1! C6/1 Eb6/1 C6/1", "F6/2! Eb6/2 C6/2 A5/2 F5/2! r/6"),
    "¿Fue así?": (      # la misma melodía, pero no
        "Ab5/3 Eb6/3 Db6/4 F5/6", "Eb5/8 Ab5/4 r/4", "Bb5/3 Eb6/3 Db6/4! Gb5/6", "Bb5/6 Ab5/4 Gb5/6", "Ab5/3 F6/3 Eb6/4 Db6/6", "C6/6 A5/4 F5/6", "Db6/4! Bb5/4 Gb5/4 Db5/4", "C5/2 F5/2 A5/2 C6/6! r/4"),
    "El pasillo que no estaba": ("Gb4/8 Bb4/4 Eb5/4", "Db5/10 Bb4/6", "Db5/4 Gb5/8 F5/4", "F5/6 Eb5/2 Db5/8", "Eb5/4 Gb5/4 Bb5/8", "Ab5/4 F5/4 Db5/8", "Eb5/4 Gb5/4 C6/6 Bb5/2", "A5/8! C6/4 r/4"),
    "Las páginas vuelan": (
        "Bb5/2! F5/1 Bb5/1 Db6/2! C6/1 Bb5/1 F6/2! Db6/1 Bb5/1 F5/2 Bb5/2", "C6/2! Ab5/1 C6/1 Eb6/2! Db6/1 C6/1 Ab6/2! Eb6/1 C6/1 Ab5/2 C6/2", "Db6/2! Bb5/1 Gb5/1 Db6/2! Eb6/1 Db6/1 Bb5/2! Gb5/1 Bb5/1 Db6/4", "C6/2! A5/1 F5/1 C6/2! Db6/1 C6/1 A5/2! C6/1 Eb6/1 F6/4",
        "F6/3! Db6/1 Bb5/2 F5/2 Db6/3! Bb5/1 F5/2 Db5/2", "Eb6/3! C6/1 Ab5/2 Eb5/2 C6/3! Ab5/1 Eb5/2 C5/2", "Db6/3! Bb5/1 Gb5/2 Db5/2 Bb5/1! Db6/1 Gb6/1 Db6/1 Bb5/1 Gb5/1 Bb5/1 Db6/1", "A5/1! C6/1 Eb6/1 F6/1 Eb6/1! C6/1 A5/1 C6/1 F6/4! r/4"),
    "Quieto no": (
        "Db6/1! r/3 Bb5/1 r/3 Gb5/1 r/3 Db5/1 r/3", "r/1 Eb5/1! r/3 Gb5/1 r/3 Bb5/1 r/6", "Eb6/1! r/3 C6/1 r/3 Ab5/1 r/3 Eb5/1 r/3", "r/1 F5/1! r/3 Ab5/1 r/3 C6/1 r/2 Eb6/1! r/3",
        "C6/1! r/1 A5/1 r/1 Eb6/1! r/1 C6/1 r/1 Gb6/1! r/1 Eb6/1 r/1 C6/1! r/1 A5/1 r/1", "Eb6/2! C6/2 A5/2 Gb5/2 Eb5/2! C5/2 A4/2 C5/2", "F5/2! A5/2 C6/2 Eb6/2 F6/2! Eb6/2 C6/2 A5/2", "F6/4! r/12"),
    "El recuerdo entero": ("F5/3 C6/3 Ab5/4 Db5/6", "Eb5/10 r/6", "F5/3 C6/3 A5/4! Db5/6", "Eb5/6 C5/4 Bb4/6", "Bb5/3! F6/3 Db6/4 Gb5/6", "Bb5/6! Gb6/4 Eb6/6", "C6/3! F6/3 Eb6/4 A5/6", "Bb5/12! r/4"),
    "Todo a la vez": ("Db6/3! Gb6/3 F6/4 Bb5/6", "Eb6/3! Ab6/3 Gb6/4 C6/6", "F6/3! Bb6/3 Ab6/4 Db6/6", "Ab6/6! F6/2 Db6/4 Ab5/4", "Bb5/2! Db6/2 Gb6/4! F6/2 Db6/2 Bb5/4", "C6/2! Eb6/2 Ab6/4! Gb6/2 Eb6/2 C6/4", "A5/2! C6/2 F6/4! Eb6/3! C6/3 A5/2", "Bb5/3! F6/3 Db6/4 Bb5/6"),
    "Se vuelve a borrar": ("F5/3 C6/3 Ab5/2 r/8", "r/6 Db6/4 Bb5/6", "F5/3 r/3 Db6/4 r/6", "C6/6 r/4 Ab5/6", "r/3 Bb5/3 Gb5/4 r/6", "Db5/8 r/8", "r/6 C6/4 A5/6", "F5/4 r/12"),
    "La última página": ("F5/3 C6/3 r/6 Db5/4", "", "r/8 Ab5/4 F5/4", "", "Gb5/6 Eb5/4 r/6", "r/4 A5/4 C6/8", "Bb5/10 r/6", "r/10 C5/3 F5/3"),
}
OTRA_VOZ = {      # lo que no estabas recordando: la segunda línea
    "Un recuerdo con huecos": ("", "r/8 Bb4/4 Gb4/4", "", "r/10 F4/6", "", "r/8 Db5/4 Bb4/4", "", "r/8 F5/4 Db5/4"), "¿Fue así?": ("r/8 Ab4/8", "C5/8 Eb5/8", "r/8 Bb4/8", "Db5/8 Bb4/8", "r/8 F5/8", "A4/8 C5/8", "r/8 Db5/8", "r/8 F4/8"),
    "El recuerdo entero": ("r/8 Bb4/4 F4/4", "Gb4/4 Bb4/4 Db5/8", "r/8 C5/4 A4/4", "Ab4/8 F4/8", "Db5/8! Bb4/8", "Gb4/4 Bb4/4 Eb5/8!", "A4/4 C5/4 F5/8!", "Db5/4 Bb4/4 F4/8"),
    "Todo a la vez": ("F5/3 C6/3 Ab5/4 Db5/6", "Eb5/6 C5/4 Ab4/6", "F5/3 C6/3 Bb5/4 Db5/6", "Eb5/6 F5/4 Ab5/6", "Bb4/4 Db5/4 Gb5/8", "C5/4 Eb5/4 Ab5/8", "F5/3 C6/3 A5/4 Eb5/6", "Db5/6 C5/4 Bb4/6"),
    "Las páginas vuelan": ("Bb4/8! Db5/8", "C5/8 Ab4/8", "Bb4/8! Gb4/8", "A4/8 C5/8", "Db5/8! F5/8", "Eb5/8 C5/8", "Db5/8! Bb4/8", "C5/8 A4/8")}

SUB = {
    "La puerta de la biblioteca": ("R - - - - - - - - - - - - - - -", "R - - - - - - - - - - - r r r r"),
    "Un recuerdo con huecos": ("R! - - - - - r r r r R - - - 5 -", "R! - - - - - - - r r 5 - - - 3 -", "R! - - - r r 3 - - - 5 - - - r r", "R! - - - - - r r R! - - - 5 - 3 -"),
    "Las estanterías": ("R! - - r r r 5 - - r R+12 - - 7 - r", "R! - - r r r 3 - - r 5 - - 7 - r", "R! - - r r R - - r r 3 - 5 - 7 -", "R! - - - - r 5 - - - 3 - - 2 - -", "R! - - r r r R+12 - - r 5 - - 3 - r", "R! - - r r r 5 - - r 3 - - R - r", "R! - - r r 3 - - 5 - r r 7 - 5 -", "R! - - - - - r r 5 - 3 - R - r r"),
    "El suelo se borra": ("R! - r r r r R - r r r r 5 - r r", "R! - r r r r 3 - r r r r 5 - r r", "r r R! - r r r r 5 - r r R+12 - r r", "R! - r r 5 - r r 3 - r r R - r r", "R! - - r r r 5 - r r R - - r r r", "R! - - r r r 3 - r r 5 - - r r r", "R! - r r 3 - r r 5 - r r 7 - r r", "R! - - - r r r r 5 - - - r r r r"),
    "¿Fue así?": ("R! - - - - - 5 - - - r r 3 - - -", "R! - - - - - r r 5 - - - 3 - R -", "R! - - - r r 3 - - - 5 - - - r r", "R! - - - - - - - R - - - 5 - - -"),
    "El pasillo que no estaba": ("R! - - - - - - - - - - - r r r r", "R! - - - - - - - 5 - - - - - - -", "r r R! - - - - - - - - - 5 - - -", "R! - - - 5 - - - - - - - r r r r"),
    "Las páginas vuelan": ("R! - r R r r R - r r 5 - r R+12 - r", "R! - r R r r 3 - r r 5 - r 7 - r", "R! - r 5 r r R - r r 3 - r 5 - r", "R! - r R r r 3 - 5 - r 3 - r R -", "R! - r r R - r 5 - r r 3 - r 5 -", "R! - r r R - r 3 - r r 5 - r R -", "R! - r 3 - r 5 - r R+12 - r 5 - 3 -", "R! - r r 3 - r r 5 - r r r r r r"),
    "Quieto no": ("R! - r r r r r r R - r r r r r r", "r r r r R! - r r r r r r R - r r", "R! - r r r r R - r r r r 5 - r r", "r r r r R! - r r 5 - r r R+12 - r r", "R! - r r R - r r R - r r R - r r", "R! r R r R! r R r R! r R r R! r R r", "R! - - - 3 - - - 5 - - - 7 - - -", "R! - - - r r r r r r r r r r r r"),
    "El recuerdo entero": ("R! - - r r r R - - r 5 - - R+12 - r", "R! - - r r 5 - - r r 3 - - 2 - r", "R! - - r r r 3 - - r 5 - - 7 - r", "R! - - - 5 - - - R! - - r 5 - 3 -", "R! - - r r r 5 - - r R+12 - - 5 - r", "R! - - r r 3 - - r r 5 - - R+12 - r", "R! - - r r r 5 - - r 7 - - 5 - r", "R! - - - - - r r 5 - - - 3 - 2 -"),
    "Todo a la vez": ("R! - r R - r R+12 - r r 5 - r 3 - r", "R! - r R - r 5 - r r 3 - r 2 - r", "R! - r R - r R+12 - r r 7 - r 5 - r", "R! - r 5 - r 3 - r r R - r 5 - r", "R! - r R - r 5 - 3 - r 5 - r R+12 -", "R! - r R - r 3 - 5 - r 3 - r R -", "R! - r 3 - r 5 - r R+12 - r 7 - 5 -", "R! - - - 5 - - - R+12 - - - r r r r"),
    "Se vuelve a borrar": ("R! - - - - - r r r r R - - - - -", "R! - - - - - - - - - r r r r r r", "R - - - r r r r r r 5 - - - - -", "R - - - - - - - r r r r r r r r"),
    "La última página": ("R! - - - - - - - - - - - - - - -", "R - - - - - - - 5 - - - - - - -", "R! - - - - - - - - - - - r r r r", "r r r r R - - - - - - - 5 - - -", "R! - - - - - - - - - - - - - - -", "R! - - - - - - - 3 - - - 5 - - -", "R! - - - - - - - - - - - - - - -", "R! - - - - - - - 5 - - - - - - -"),
}


def _muerde(*compases):
    sale = [[(float(a), float(b), g, int(m)) for a, b, g, m in (x.split(".") for x in c.split())] for c in compases]
    return lambda i: sale[i % len(sale)]


REESE = {
    "Las estanterías": _muerde("0.6.R.0 10.6.5.3", "0.6.R.0 6.4.3.3", "0.8.R.0 10.6.R.3", "0.10.R.1", "0.6.R.0 10.6.R+12.3", "0.6.R.0 8.8.5.1", "0.6.R.1 8.6.3.3", "0.10.R.1"),
    "El suelo se borra": _muerde("0.2.R!.3 6.2.R.3 12.2.5.3", "0.2.R!.3 6.2.3.3 12.2.5.3", "2.2.R!.3 8.2.5.3 12.2.R+12.3", "0.2.R!.3 4.2.5.3 8.2.3.3 12.2.R.3", "0.3.R!.0 6.2.5.3 10.3.R.0", "0.3.R!.0 6.2.3.3 10.3.5.0", "0.8.R!.4 8.8.R.4", "0.4.R!.2 8.4.5.2"),
    "Las páginas vuelan": _muerde("0.3.R!.0 6.2.R.3 10.2.5.3 13.3.R+12.0", "0.3.R!.0 6.2.3.3 10.6.5.2", "0.4.R!.2 6.2.R.3 10.2.3.3 13.3.5.0", "0.8.R!.1 8.8.R.4", "0.3.R!.3 4.4.R.2 11.5.5.1", "0.3.R!.3 4.4.R.2 11.5.R.1", "0.8.R!.4 8.8.5.4", "0.4.R!.2 4.4.3.2 8.4.5.3"),
    "Quieto no": _muerde("0.2.R!.3 8.2.R.3", "4.2.R!.3 12.2.R.3", "0.2.R!.3 6.2.R.3 12.2.R.3", "4.2.R!.3 8.2.5.3 12.2.R.3", "0.8.R!.4 8.8.R.4", "0.8.R!.2 8.8.R.2", "0.16.R!.4", "0.4.R!.3"),
    "El recuerdo entero": _muerde("0.6.R!.0 6.4.R.3 10.6.5.1", "0.6.R!.1 10.6.3.0", "0.6.R!.0 6.4.3.3 10.6.5.1", "0.8.R!.1 8.8.R.2", "0.6.R!.0 6.4.R.3 10.6.5.1", "0.6.R!.1 10.6.5.0", "0.8.R!.2 8.8.R.4", "0.10.R!.1"),
    "Todo a la vez": _muerde("0.3.R!.0 3.3.R.0 6.4.R+12.3 10.6.5.2", "0.3.R!.0 3.3.R.0 6.4.5.3 10.6.3.2", "0.3.R!.0 3.3.R.0 6.4.R.2 10.6.5.4", "0.8.R!.1 8.8.R.4", "0.3.R!.3 3.3.R.3 8.8.5.2", "0.3.R!.3 3.3.3.3 8.8.R.2", "0.4.R!.2 4.4.3.2 8.4.5.2 12.4.7.4", "0.10.R!.1"),
}
ARPEGIO = {      # el arpegio del recuerdo: cada vuelta cambia de orden, como si no se acordara
    "Un recuerdo con huecos": figura("0..1..2..1..2.3.", "..0..1....3..2..", "0..2..1..3..1.2.", "....1..2..3.....", v=0.46), "Las estanterías": figura("0.1.2.3.1.2.3.2.", "0.2.1.3.2.1.3.1.", "0.1.3.2.1.3.2.3.", "2.1.0.1.2.3.2.1.", v=0.48),
    "El suelo se borra": en("12356", figura("0123.123.012.321", ".123.012.321.210", "01.312.301.230.2", "", "0132.132.013.213", "3210.321.032.103", v=0.5)), "¿Fue así?": figura("0..2..3..1..2.0.", "1..3..2..0..1.3.", "2..0..1..3..0.2.", "3..1..0..2..3.1.", v=0.46),
    "Las páginas vuelan": en("1245678", figura("0123212301232123", "3210121032101210", "", "0213203102132031", "0123012312301230", "3021302130213021", "0321032103210321", "0123....0123....", v=0.5)), "Quieto no": figura("0...1...2...3...", "..3...2...1...0.", "0...2...1...3...", "..1...3...0...2.", "0.1.2.0.1.2.0.1.", "0120120120120120", "0123012301230123", "0123", v=0.5),
    "El recuerdo entero": figura("0.12.3.21.2.3.1.", "0.21.3.12.3.1.2.", "1.23.0.32.1.0.2.", "2.10.3.01.2.3.1.", v=0.48), "Todo a la vez": en("134578", figura("0123210312301203", "", "3210123021032130", "0231023102310231", "0123.3210.0123.3", "", "3.21.0.12.3.21.0", "0.1.2.3.........", v=0.5)), "Se vuelve a borrar": figura("0..1..2.........", "......3..2..1...", "0.....1.........", "...2......0.....", "", "3.....1.........", "", "......0.........", v=0.44),
}

HIPOCAMPO = Mundo(
    nombre="Nervioso_Hipocampo", base="", bpm=174, tonica=10, escala=frozenset(ESCALA), titulo="La biblioteca de los recuerdos",
    idea="una biblioteca que recuerda mal: la melodía tiene huecos, vuelve con una nota cambiada, y el suelo no espera", forma=FORMA, tema=TEMA,
    protagonistas=(
        Voz("caja de música", "caja de música", lambda nt, d, v: iv.caja_musica(nt.midi, v, nt.i % 5, {"Se vuelve a borrar": 0.9, "La última página": 0.7, "Quieto no": 0.15, "El suelo se borra": 0.12}.get(nt.seccion, 0.35)), tema("La puerta de la biblioteca", "Un recuerdo con huecos", "El suelo se borra", "Quieto no", "Se vuelve a borrar", "La última página"), vel=0.84, tema=True),
        Voz("guitarra limpia", "guitarra limpia", lambda nt, d, v: im.guitarra_limpia(nt.midi, round(d + 0.2, 3), v), tema("Las estanterías"), vel=0.85, humano=5.0, tema=True),
        Voz("voz", "voz etérea", lambda nt, d, v: iv.voz_eterea(nt.midi, d, v, "u", "a", nt.i % 3), tema("¿Fue así?", "El recuerdo entero", "Todo a la vez"), vel=0.86, puerta=1.0, tema=True),
        Voz("guitarra al revés", "guitarra al revés", lambda nt, d, v: iv.guitarra_al_reves(nt.midi, d, v), tema("El pasillo que no estaba"), vel=0.9, puerta=1.0, tema=True),
        Linea("hilo de tinta", "sintetizador", lambda c: cv.sint_lead("super", 1100.0, 3.0, ataque=0.005, caida=0.18, sosten=0.45, dist=1.2, voces=3, desafino=0.004), tema("Las páginas vuelan"), puerta=0.86, tema=True),
        Voz("caja que acompaña", "caja de música", lambda nt, d, v: iv.caja_musica(nt.midi, v, nt.i % 5, 0.2), octavas(tema("El recuerdo entero"), 12), vel=0.74),
        Voz("otra voz", "guitarra limpia", lambda nt, d, v: im.guitarra_limpia(nt.midi, round(d + 0.3, 3), v, 0.12), escrito(OTRA_VOZ), vel=0.76, humano=5.0),
        Linea("sub", "sub", lambda c: im.sint_sub_redondo, relativa(SUB, 27, ESCALA), puerta=0.94),
        Linea("reese tibio", "reese", lambda c: sint_reese(c.p, 130.0, 1100.0, 1.8, 1.9, 2600), relativa(REESE, 39, ESCALA), puerta=0.92),
    ),
    secundarios=(
        Acordes("piano eléctrico", "piano eléctrico", lambda nt, d, v: rhodes(nt.midi, round(min(d, 1.6), 2)) * v, {
            "La puerta de la biblioteca": figura("*---------------", "", "*---------------", "........*-------", v=0.46), "Un recuerdo con huecos": figura("*-----..*-......", "..*-------......", "*-....*-----....", "........*-*-....", v=0.52), "Las estanterías": figura("*-.*-...*-.*-...", "..*-..*-...*-.*-", "*-....*-..*-....", "*-..*-..*-------", v=0.55),
            "¿Fue así?": figura("*-----*-----....", "..*---..*---....", v=0.5), "El recuerdo entero": figura("*-.*-..*-..*-...", "*-..*-..*-.*-...", "..*-.*-..*-..*-.", "*---*---*---....", v=0.58), "Todo a la vez": en("2468", figura("*-..*-..*-..*-..", "*-.*-.*-*-.*-.*-", v=0.58)), "Se vuelve a borrar": figura("*-------........", "....*-------....", "*-----..........", "", v=0.48), "La última página": figura("*---------------", "", "*---------------", "", v=0.44)}, entre=(50, 68), n=4, abre=0.4, humano=5.0),
        Acordes("aire de voces", "coro digital", lambda nt, d, v: iv.coro_digital(nt.midi, d, v, "u", nt.voz, 0.3), {"El pasillo que no estaba": None, "¿Fue así?": None, "El recuerdo entero": None, "Todo a la vez": None, "La puerta de la biblioteca": figura("", "*---------------", "", "*---------------", "*---------------", "", "*---------------", "*-------........", v=0.46), "Quieto no": en("5678", figura("*---------------", v=0.5)), "El suelo se borra": en("4578", figura("*---------------", "*-------*-------", v=0.5))}, entre=(53, 72), n=4, vel=0.52, abre=0.35, cola=0.1),
        Acordes("arpegio del recuerdo", "pulso digital", lambda nt, d, v: im.pulso_digital(nt.midi, 0.10, v), ARPEGIO, entre=(65, 82), n=4, abre=0.6),
        Acordes("lomos", "arpegiador", lambda nt, d, v: iv.arpegiador(nt.midi, d, v, 0.35, nt.i % 3), {"El suelo se borra": en("3478", figura("b.t.b.t.b.t.b.t.", "b..t..b..t..b.t.", v=0.54)), "Las páginas vuelan": en("1357", figura("*..*..*...*..*..", "*..*...*..*...*.", v=0.54)), "Todo a la vez": en("1357", figura("*..*..*...*..*..", "*..*...*..*...*.", v=0.54)), "Quieto no": en("5678", figura("*...*...*...*...", "*.*.*.*.*.*.*.*.", "****************", "****", v=0.54))}, entre=(54, 72), n=4, abre=0.5),
        Voz("coro cortado", "coro digital", lambda nt, d, v: iv.coro_digital(nt.midi, d, v, ("a", "o", "u")[nt.i % 3], nt.i % 2, 0.012), relativa({"El suelo se borra": en("2468", ("r r r r R+12! r r 5 r r r r R+12! r 3 r",)), "Las páginas vuelan": en("2468", ("R+12! r 5 r r r R+12 r r r 3 r 5! r r r",)), "Todo a la vez": en("2468", ("r r R+12! r r r 5 r R+12! r r r 3 r 5 r",)), "Quieto no": en("1234", ("r r r r r r r r r r r r R+12! r r r",))}, 51, ESCALA), vel=0.8, puerta=0.7),
        Voz("apoyatura", "caja de música", lambda nt, d, v: iv.caja_musica(nt.midi, v, nt.i % 5, 0.3), segunda(tema("Quieto no", "El suelo se borra"), 3), vel=0.66),
    ),
    percusion=(
        Golpes("bombo", "bombo", fijo(bombo("liquid")), {      # el suelo: nunca dos compases iguales
            "Un recuerdo con huecos": gol("1000 1050 1005 1000 1050 1005 1500 1055"), "Las estanterías": gol("1050 1059 3050 1005 1050 1550 3005 1500"), "El suelo se borra": gol("1505 1050 0510 1111 3050 3005 1051 1000"), "¿Fue así?": gol("1050 1000 1055 1005 1050 1090 1005 1500"),
            "El pasillo que no estaba": gol("1000 0000 1000 0050 1000 1000 1050 1000"), "Las páginas vuelan": gol("3050 1505 3055 1051 1h50 3005 1551 1110"), "Quieto no": gol("1010 0101 1015 0111 1111 hhhh 1111 1000"), "El recuerdo entero": gol("1050 3005 1000 0000 1550 3050 1000 1010"), "Todo a la vez": gol("3050 1555 3o3o 1h1h 1055 3h05 1111 1010"),
            "Se vuelve a borrar": gol("1050 1000 0050 1000 0000 1000 0000 0000"), "La puerta de la biblioteca": gol("0000 0000 0000 0000 0000 0000 1000 0010")}, bombo=True),
        Golpes("caja", "caja", lambda v, k: caja("liquid", k % 4) * v, {
            "Un recuerdo con huecos": gol("0000 0010 0100 0001 0010 0100 0001 0101"), "Las estanterías": gol("0101 01o1 0o0v 0101 0o01 010g 0101 01K0"), "El suelo se borra": gol("0101 0g01 010s 0M00 0101 01s1 0o0g yyMi"), "¿Fue así?": gol("0101 0o01 0101 010s 0101 01o1 0101 0100"),
            "El pasillo que no estaba": gol("0010 0000 0010 000s 0010 0000 001o 00aM"), "Las páginas vuelan": gol("0101 0oK1 010g 0o0K 0101 01s1 0T0v 0101"), "Quieto no": gol("0000 0010 0000 0100 0a0a aaaa xxxx K000"), "El recuerdo entero": gol("0101 01o1 0010 000s 01s1 010v 0010 0100"), "Todo a la vez": gol("01o1 0T0g 0010 0o1K 0101 01sK 1T1T 0100"), "Se vuelve a borrar": gol("0101 0100 0001 0000 0010 0000 0000 0000")}, pan=0.04),
        Golpes("caja de madera", "caja", lambda v, k: im.caja_banda(v * 0.8, k % 5), {"Las estanterías": gol("0101 0101 0101 0101 0101 0101 0101 0100"), "Las páginas vuelan": gol("0101 0101 0101 0101 0101 0101 0101 0101"), "El recuerdo entero": gol("0101 0101 0000 0000 0101 0101 0000 0100"), "Todo a la vez": gol("0101 0101 0101 0101 0101 0101 0101 0100")}, pan=-0.04),
        Golpes("semillas", "platillo", lambda v, k: platos("shaker") * v, {
            "Un recuerdo con huecos": gol("aaaa 0a0a aa0a a0a0 aaaa 0aaa aa0a aaa0"), "Las estanterías": gol("yyyy yxyx yyxy xyxy yyyy yxyy xyyx yyy0"), "El suelo se borra": gol("a0a0 0a0a aa00 00aa lmlm mlml yyyy a000"), "¿Fue así?": gol("aaaa lala aaaa a0a0 aaaa alal aaaa aa00"), "El pasillo que no estaba": gol("9000 0090 0900 0009 9009 0990 9999 9000"),
            "Las páginas vuelan": gol("yyyy yyxy 0a0a a0a0 yyyy xyxy 7777 7700"), "Quieto no": gol("0a00 00a0 a000 000a aaaa 7777 7777 0000"), "El recuerdo entero": gol("yxyx yyxy a0a0 0000 yxyx yyyx a0a0 yy00"), "Todo a la vez": gol("yyyy yyyx 9090 0909 yyyy yyxy 7777 yy00"), "Se vuelve a borrar": gol("aaaa a0a0 aa00 00a0 a000 0000 0a00 0000"), "La última página": gol("9090 0909 9000 0099 9090 0900 0090 9999"), "La puerta de la biblioteca": gol("0000 0000 0000 0000 9000 0090 9090 9999")}, pan=0.32),
        Golpes("ride", "platillo", lambda v, k: im.plato_banda("ride", v, k % 4), {"Las estanterías": gol("9999 9999 9990 9999 9999 9990 9999 9000"), "Las páginas vuelan": gol("0000 0000 99a9 9999 0000 0000 9999 9000"), "El recuerdo entero": gol("0000 0000 9000 9000 9999 99a9 9000 9000"), "Todo a la vez": gol("9a9a 9999 0000 0000 9a9a 99a9 9999 9000")}, pan=-0.35),
        Golpes("páginas", "página", lambda v, k: iv.pagina(v, k % 6, 0.34), {      # las páginas llevan el contratiempo
            "Las estanterías": gol("0050 0000 0005 0000 0050 0000 0500 0000"), "Las páginas vuelan": gol("5005 0050 0500 5050 0505 5005 5555 5000"), "¿Fue así?": gol("0000 0500 0000 0050 0000 0005 0000 0050"), "Todo a la vez": gol("0050 0500 0005 0050 0500 0005 0550 0000"), "El suelo se borra": gol("0000 0005 0000 0050 0500 0000 0000 0005")}, zigzag=0.55),
        Golpes("fallos", "glitch", lambda v, k: im.glitch(v, k % 6, 0.09), {"El suelo se borra": gol("0005 0050 0500 0005 0000 0055 0b0b 0aaa"), "¿Fue así?": gol("0000 000a 0000 0a00 0000 0000 00a0 000a"), "El pasillo que no estaba": gol("0000 00b0 0000 0b00 0000 000b 0b00 00ba"), "Quieto no": gol("00a0 0a00 a000 00a0 0a0a a0a0 aaaa 0000"), "Se vuelve a borrar": gol("0000 000b 00a0 0b00 000a b000 0a00 00b0")}, zigzag=0.7),
        Golpes("platos", "platillo", lambda v, k: im.plato_banda("golpe", v, k % 4), {(s, 0): "X..............." for s in ("Las estanterías", "El suelo se borra", "Las páginas vuelan", "El recuerdo entero", "Todo a la vez")} | {("El recuerdo entero", 4): "x...............", ("Todo a la vez", 4): "x..............."}, pan=-0.1),
    ),
    motivo=PLIEGUE,
    registro={"caja de música": (55, 105), "guitarra limpia": (45, 92), "voz etérea": (57, 96), "guitarra al revés": (50, 88), "sintetizador": (55, 96), "sub": (26, 52), "reese": (38, 66), "piano eléctrico": (45, 80), "coro digital": (45, 84), "pulso digital": (60, 100), "arpegiador": (48, 88)},
    ambiente=(
        fondo("cinta", "cinta", lambda c: iv.cinta(c.p.n, 1, 3), 0.8),
        Golpes("pasos en la madera", "página", lambda v, k: iv.escobilla(v, k % 6), {      # al explorar, algo sigue caminando
            "La puerta de la biblioteca": gol("9000 0090 9000 0090 9090 0009 9090 9999"), "Un recuerdo con huecos": gol("9099 0909 9009 9090 9909 0990 9099 9900"), "Las estanterías": gol("a9a9 9a9a a99a 9a99 aa9a 9aa9 a9a9 9990"), "El suelo se borra": gol("9090 0909 9900 0099 9b9b b9b9 aaaa 9000"), "¿Fue así?": gol("9099 9909 0999 9090 9909 9099 9990 9900"),
            "El pasillo que no estaba": gol("9000 0009 0090 0900 9009 0090 9090 9000"), "Las páginas vuelan": gol("aa9a a9aa 9aaa aa9a a9aa 9aa9 aaaa 9900"), "Quieto no": gol("9090 0909 9090 0909 9999 aaaa 7777 0000"), "El recuerdo entero": gol("a9a9 9a9a a99a 9999 a9a9 99a9 9aa9 9900"), "Todo a la vez": gol("aa9a 9aa9 a9aa 9999 aa9a a9a9 aaaa 9900"), "Se vuelve a borrar": gol("9099 9000 0090 9000 0009 0000 0900 0000"), "La última página": gol("0090 0000 9000 0000 0009 0000 0900 0000")}, pan=0.4, zigzag=0.3),
        Voz("eco de otra sala", "caja de música", lambda nt, d, v: iv.caja_musica(nt.midi, v, nt.i % 5, 0.8), escrito({"La puerta de la biblioteca": ("", "r/8 F5/3 C6/3 r/2", "", "", "r/8 Eb5/8", "", "", ""), "¿Fue así?": ("r/10 F5/3 C6/3", "Ab5/4 r/12", "", "", "r/10 F5/3 C6/3", "A5/4 r/12", "", ""), "El pasillo que no estaba": ("", "r/8 F5/3 C6/3 r/2", "", "r/8 Ab5/8", "", "r/8 F5/3 C6/3 r/2", "", ""), "La última página": ("", "r/8 F5/3 C6/3 r/2", "", "r/8 Db5/8", "", "", "", "")}), vel=0.7),
        sucesos("páginas sueltas", "lejos", *((s, cc, p, (lambda k=k: iv.pagina(0.8, k, 0.7)), 0.8, pan) for k, (s, cc, p, pan) in enumerate((("La puerta de la biblioteca", 0, 8, 0.6), ("La puerta de la biblioteca", 3, 0, -0.6), ("La puerta de la biblioteca", 5, 8, 0.3), ("Un recuerdo con huecos", 1, 8, -0.5), ("Un recuerdo con huecos", 5, 0, 0.6), ("¿Fue así?", 1, 8, 0.5), ("¿Fue así?", 5, 8, -0.6),
                 ("El pasillo que no estaba", 0, 0, 0.6), ("El pasillo que no estaba", 2, 8, -0.6), ("El pasillo que no estaba", 5, 0, 0.4), ("Se vuelve a borrar", 1, 8, -0.4), ("Se vuelve a borrar", 5, 8, 0.6), ("La última página", 1, 0, -0.5), ("La última página", 3, 8, 0.5), ("La última página", 7, 0, 0.0)))),
                ("El pasillo que no estaba", 1, 0, lambda: iv.voz_eterea(65, 1.8, 0.6, "a", "u", 2)[::-1].copy(), 0.6, -0.4), ("El pasillo que no estaba", 4, 0, lambda: iv.voz_eterea(70, 1.8, 0.6, "a", "u", 1)[::-1].copy(), 0.6, 0.4), ("Quieto no", 5, 0, lambda: iv.voz_eterea(72, 2.6, 0.7, "a", "u", 0)[::-1].copy(), 0.6, 0.0)),
    ),
    climax=(
        llega("Un recuerdo con huecos", lambda s: iv.pagina(0.9, 7, s), 8.0, 0.4, golpe=lambda: [hondo(34, 1.0, 1, 0.28)]),
        llega("Las estanterías", lambda s: im.plato_banda("golpe", 0.8, 1)[:int(s * 44100)][::-1], 10.0, 0.3, golpe=lambda: [hondo(34, 1.0, 2, 0.32)]),
        llega("El suelo se borra", lambda s: iv.guitarra_al_reves(66, s, 1.0), 8.0, 0.4, golpe=lambda: [hondo(30, 1.2, 3, 0.36)]),
        llega("¿Fue así?", lambda s: iv.voz_eterea(65, s, 0.8, "a", "u", 0)[::-1].copy(), 10.0, 0.4, golpe=lambda: [hondo(25, 1.4, 4, 0.34)]),
        llega("El pasillo que no estaba", None, golpe=lambda: [hondo(27, 2.2, 5, 0.42)]),
        llega("Las páginas vuelan", lambda s: iv.pagina(1.0, 8, s), 14.0, 0.5, golpe=lambda: [hondo(34, 1.2, 6, 0.38)], redoble=lambda v, k: caja("liquid", k % 4) * v, patron=("........x.x.xxxx",), gr=0.3),
        llega("Quieto no", None, golpe=lambda: [hondo(30, 1.4, 7, 0.4)]),
        llega("El recuerdo entero", lambda s: iv.voz_eterea(77, s, 0.9, "a", "u", 1)[::-1].copy(), 12.0, 0.45, golpe=lambda: [hondo(34, 1.8, 8, 0.45), (im.plato_banda("golpe", 0.9, 2), 0.3)]),
        llega("Todo a la vez", lambda s: im.plato_banda("golpe", 0.9, 3)[:int(s * 44100)][::-1], 14.0, 0.35, golpe=lambda: [hondo(30, 1.6, 9, 0.42)]),
        llega("Se vuelve a borrar", lambda s: iv.pagina(0.9, 9, s), 10.0, 0.35, golpe=lambda: [hondo(34, 1.4, 10, 0.3)]),
        llega("La última página", lambda s: iv.guitarra_al_reves(65, s, 0.8), 12.0, 0.25),
        llega("La puerta de la biblioteca", lambda s: iv.pagina(0.8, 10, s), 8.0, 0.3),
    ),
    mesa={
        "caja de música": canal(M, 0.0, None, hueco=(330, 12000), eq=((1050, -2.5, 0.8), (2700, 4.0, 0.8)), sala=-9, eco=-13, tema=True), "guitarra limpia": canal(M, 0.0, "limpia", hueco=(220, 11000), sala=-11, eco=-15, tema=True), "voz": canal(M, 0.0, None, hueco=(300, 11000), eq=((1000, -3.0, 0.9), (2500, 3.5, 0.8)), ancho=0.9, sala=-8, eco=-16, tema=True),
        "guitarra al revés": canal(M, 0.0, "limpia", hueco=(200, 9000), sala=-9, eco=-14, tema=True), "hilo de tinta": canal(M, 0.0, "lead", hueco=(260, 9500), eco=-16, tema=True), "caja que acompaña": canal(M, -8.0, None, hueco=(900, 13000), pan=0.25, sala=-9, eco=-14), "otra voz": canal(M, -5.0, "limpia", hueco=(200, 8000), pan=-0.35, sala=-11, eco=-16, cede=2),
        "sub": canal(B, -1.0, None, hueco=(28, 400), eq=((60, 1.0, 0.9),), ancho=0.0, sala=None, bombeo=0.5), "reese tibio": canal(B, -3.0, "neuro", hueco=(110, 2200)),
        "piano eléctrico": canal(R, -6.0, None, hueco=(170, 6500), eq=((900, -3.5, 0.8), (3000, 2.0, 0.8)), ancho=1.4, sala=-12, cede=4), "aire de voces": canal(R, -7.5, "coro", ancho=1.5), "arpegio del recuerdo": canal(R, -6.0, "arpegio", hueco=(420, 11000), eco=-15), "lomos": canal(R, -6.5, "arpegio", hueco=(200, 7000), pan=0.2),
        "bombo": canal(P, 1.0, "bombo"), "caja": canal(P, 0.0, "caja", eq=((200, 2.0, 1.0), (900, -3.0, 0.8), (2500, 2.5, 0.8)), sala=-15), "caja de madera": canal(P, -2.5, "caja", sala=-16), "semillas": canal(P, -9.0, "agudos", hueco=(3500, 13500)), "ride": canal(P, -10.0, "agudos", hueco=(2200, 13000)), "páginas": canal(P, -4.5, "metal", hueco=(700, 11000), sala=-15), "fallos": canal(P, -6.5, None, hueco=(600, 9000), sala=-16, eco=-16), "platos": canal(P, -6.5, "platos", hueco=(900, 12500)),
        "coro cortado": canal(C, -3.5, "coro", hueco=(220, 7000), ancho=1.2, sala=-15, eco=-14, cede=3), "apoyatura": canal(C, -6.0, None, hueco=(420, 11000), pan=0.4, sala=-10, eco=-16), "llegadas": canal(C, 0.0, "llegadas"),
        "cinta": canal(A, -10.0, None, hueco=(180, 9000), ancho=1.3, sala=-20, cede=3), "pasos en la madera": canal(A, -6.0, "golpes lejanos", hueco=(200, 9000)), "eco de otra sala": canal(A, -5.5, None, hueco=(330, 6000), pan=-0.4, sala=-1, eco=-9, cede=2), "lejos": canal(A, -6.5, None, hueco=(250, 9000), sala=-6, cede=2),
    },
    cortes={("Un recuerdo con huecos", 3): "############....", ("El suelo se borra", 2): "######..######..", ("El suelo se borra", 7): "##########......", ("Las páginas vuelan", 7): "############....", ("Quieto no", 1): "##..##..##..##..", ("Quieto no", 3): "##..##..##..####", ("El recuerdo entero", 3): "############....", ("Todo a la vez", 3): "##############..", ("Todo a la vez", 7): "############....", ("Se vuelve a borrar", 3): "######....######"},
    espacio=Espacio(salas={A: (4.2, 5500), R: (2.8, 6000), M: (2.4, 7000), B: (0.4, 1500), P: (0.8, 8000), C: (1.6, 6500)}, resonancias=((233, 0.7, 2), (466, 0.5, 2)), eco=3, bombeo=0.10, antes=0.024),
)
