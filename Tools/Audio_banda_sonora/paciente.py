"""
PACIENTE 000: EL CASTILLO DEL REY DEMONIO (160 BPM, Re menor armónico). 88 compases, 2 min 12 s.

La idea es un suspiro que se divide: Re-Do sostenido; luego dos suspiros en el mismo tiempo, luego cuatro. Lo toca un violonchelo solo,
porque el rey de este castillo nació aquí. Detrás de cada portal está una tierra que ya cruzaste, enferma: el ácido se marea, los metales van
al revés, las guitarras se pudren y los tambores van fuera de fase. En «Nació aquí» se oye quién era antes.
"""
import compositor_v7 as cv
import instrumentos_circulatorio as ic
import instrumentos_digestivo as id_
import instrumentos_final as fi
import instrumentos_mundos as im
import instrumentos_nervioso as iv
import instrumentos_respiratorio as ir
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Voz, escrito, fijo, relativa, tema
from generar_musica_adaptativa import bombo, caja, platos, sint_reese
from mesa_mundos import Espacio
from taller import al_reves, arregla, callan, canal, en, figura, fondo, gol, hondo, llega, octavas, sucesos

ESCALA = {2, 4, 5, 7, 9, 10, 1}
CELULA = Motivo((0, 6, 8, 11, 12, 14), (6, 2, 3, 1, 2, 2), "R! b2-1 R! b2-1 3 2")

FORMA = (
    Seccion("La puerta del castillo", "Intro", 8, "Dm Bb,A Gm,A Dm Gm Dm Bb A", fuerza=(0.70, 0.86)),
    Seccion("La célula", "A", 8, "Dm A Dm Gm Bb F Gm A", fuerza=(0.86, 0.93)),
    Seccion("El trono", "A", 8, "Dm Gm C F Bb Gm A A", fuerza=(0.90, 0.96)),
    Seccion("Portal de la tierra ácida", "B", 8, "Dm Dm Eb Eb Dm Dm Bb A", fuerza=(0.88, 0.94)),
    Seccion("Portal del aire", "B", 8, "Gm Gm Dm Dm Bb Bb A A", fuerza=(0.82, 0.94)),
    Seccion("Portal de los nervios", "B", 8, "Dm Fm Dm G#dim Gm Bbm A A", fuerza=(0.92, 0.98)),
    Seccion("Portal de la sangre", "B", 8, "Dm C Bb A Gm F Eb A", fuerza=(0.90, 1.0), pausa=(7, 12, 16)),
    Seccion("Nació aquí", "A", 8, "F C Dm Bb F Gm Bb A", fuerza=(0.68, 0.82)),
    Seccion("El rey demonio", "Clímax", 8, "Dm A Dm Gm Bb F Gm A", fuerza=(1.0,)),
    Seccion("Lo que pudo ser", "Clímax", 8, "Bb C Dm A Bb Gm A D", fuerza=(1.0,)),
    Seccion("Un suspiro", "Resolución", 8, "Dm Bb,A Gm,A Dm Gm Dm A A", fuerza=(0.80, 0.66)),
)

TEMA = {
    "La puerta del castillo": ("D5/12! C#5/4", "F5/6! E5/2 D5/6! C#5/2", "Bb5/3! A5/1 F5/3! E5/1 D5/3! C#5/1 F5/3! E5/1", "D5/8! A4/4 r/4", "Bb5/12! A5/4", "A5/6! G5/2 F5/6! E5/2", "D5/3! C5/1 Bb4/3! A4/1 D5/3! F5/1 Bb5/4", "A5/8! E5/4 C#5/4"),
    "La célula": ("D5/6! C#5/2 F5/4! E5/2 D5/2", "C#5/3! E5/1 A5/4! G5/4 E5/4", "F5/3! E5/1 D5/2 A5/2! F5/3! E5/1 D5/4", "Bb5/6! A5/2 G5/2! A5/2 Bb5/2 D6/2", "D6/6! C6/2 Bb5/4! F5/4", "C6/3! Bb5/1 A5/4! F5/4 C5/4", "Bb5/2! A5/2 G5/2 D5/2 G5/2! F5/2 E5/2 D5/2", "C#5/2! E5/2 A5/4! r/2 C#6/2 E6/2 r/2"),
    "El trono": ("D5/6! F5/2 A5/6! G5/2", "Bb5/6! G5/2 D5/4! E5/4", "E5/6! G5/2 C6/6! Bb5/2", "A5/6! C6/2 F5/4! G5/4", "D6/6! Bb5/2 F5/6! E5/2", "G5/6! Bb5/2 D6/4! E6/4", "C#6/4! A5/4 E5/4! G5/4", "A5/2! E6/2 C#6/2 G6/2 E6/4! r/4"),
    "Portal de la tierra ácida": (
        "D5/1! r/1 C#5/1 D5/1 r/2 F5/2 E5/1! r/1 D5/1 C#5/1 r/2 A4/2", "r/2 D5/1! F5/1 A5/2 G#5/2 A5/2! F5/1 D5/1 C#5/2 D5/2", "Eb5/1! r/1 D5/1 Eb5/1 r/2 G5/2 F5/1! r/1 Eb5/1 D5/1 r/2 Bb4/2", "r/2 Eb5/1! G5/1 Bb5/2 A5/2 Bb5/2! G5/1 Eb5/1 D5/2 Eb5/2",
        "A5/1! r/1 G#5/1 A5/1 r/2 D6/2 C6/1! r/1 A5/1 G#5/1 r/2 F5/2", "r/2 A5/1! D6/1 F6/2 E6/2 D6/2! A5/1 F5/1 E5/2 D5/2", "Bb5/2! D6/2 F6/1! D6/1 Bb5/2 F5/2! Bb5/2 D5/4", "C#5/2! E5/2 G5/1! E5/1 C#5/2 A4/4! r/4"),
    "Portal del aire": ("D5/8! G5/8", "Bb5/6! A5/2 G5/8", "A5/8! F5/8", "E5/2! F5/2 E5/2 C#5/2 D5/8", "F5/8! Bb5/8", "D6/6! C6/2 Bb5/8", "C#6/8! A5/8", "G5/4! F5/4 E5/4! r/4"),
    "Portal de los nervios": (
        "D5/1! D5/1 C#5/1 D5/1 F5/2! D5/2 A5/1! A5/1 G#5/1 A5/1 D6/4", "C6/1! C6/1 B5/1 C6/1 Ab5/2! F5/2 C5/1! C5/1 F5/1 Ab5/1 C6/4", "F5/1! F5/1 E5/1 F5/1 A5/2! F5/2 D6/1! D6/1 C#6/1 D6/1 F6/4", "D6/1! B5/1 G#5/1 F5/1 D5/2! F5/2 G#5/1! B5/1 D6/1 B5/1 G#5/4",
        "G5/1! Bb5/1 D6/1 Bb5/1 G5/2! D5/2 G5/1! Bb5/1 D6/1 G6/1 D6/4", "Db6/1! Bb5/1 F5/1 Db5/1 F5/2! Bb5/2 Db6/1! F6/1 Db6/1 Bb5/1 F5/4", "E6/1! C#6/1 A5/1 C#6/1 E6/1! C#6/1 A5/1 G5/1 E5/1! G5/1 A5/1 C#6/1 E6/1! G6/1 E6/1 C#6/1", "A5/2! r/2 A5/2! r/2 C#6/4! r/4"),
    "Portal de la sangre": (
        "D5/3! C#5/3 D5/2! A5/3 F5/3 E5/2", "C5/3! B4/3 C5/2! G5/3 E5/3 D5/2", "D5/3! C5/3 D5/2! F5/3 Bb5/3 A5/2", "C#5/3! B4/3 C#5/2! E5/3 A5/3 G5/2",
        "Bb5/3! A5/3 Bb5/2! D6/3 Bb5/3 A5/2", "A5/3! G5/3 A5/2! C6/3 A5/3 G5/2", "G5/3! F5/3 G5/2! Bb5/3 Eb6/3 D6/2", "C#6/3! B5/3 A5/2! E5/4! r/4"),
    "Nació aquí": ("A5/6! G5/2 C6/8", "G5/6! F5/2 E5/8", "F5/6! E5/2 A5/8", "D5/6! C5/2 F5/8", "C6/6! D6/2 C6/4 A5/4", "Bb5/6! C6/2 Bb5/4 G5/4", "F5/4! G5/4 Bb5/4 D6/4", "C#6/8! E5/4 r/4"),
    "El rey demonio": ("D6/6! C#6/2 F6/4! E6/2 D6/2", "C#6/3! E6/1 A6/4! G6/4 E6/4", "F6/3! E6/1 D6/2 A5/2! F6/3! E6/1 D6/4", "Bb5/2! D6/2 G6/6! F6/2 D6/4", "F6/6! E6/2 D6/4! Bb5/4", "A6/3! G6/1 F6/4! C6/4 A5/4", "D6/2! G6/2 F6/2 D6/2 Bb5/2! D6/2 G5/4", "E6/4! C#6/4 A5/4! r/4"),
    "Lo que pudo ser": ("D6/8! F6/4 Bb5/4", "E6/8! G6/4 C6/4", "F6/6! E6/2 D6/4 A5/4", "E6/6! D6/2 C#6/8", "D6/4! F6/4 Bb5/4! D6/4", "Bb5/4! D6/4 G6/6! F6/2", "E6/3! F6/1 E6/3! C#6/1 A5/3! C#6/1 E6/4", "F#6/8! D6/4! r/4"),
    "Un suspiro": ("D5/12! C#5/4", "F5/6! E5/2 r/8", "r/8 D5/6! C#5/2", "D5/16", "r/8 Bb4/6! A4/2", "F4/8! A4/8", "E5/12! C#5/4", "A4/8 r/8"),
}
SOMBRA = {      # la segunda célula: siempre un poco después
    "La célula": ("r/12 A4/4", "A4/8! C#5/8", "r/8 D5/8", "D5/8! G4/8", "F4/8! Bb4/8", "A4/8! C5/8", "D5/8! Bb4/8", "E5/8! A4/4 r/4"), "El trono": ("A4/8! D5/8", "D5/8! Bb4/8", "G4/8! E5/8", "C5/8! A4/8", "F5/8! D5/8", "Bb4/8! D5/8", "E5/8! C#5/8", "E5/4! G5/4 C#6/4! r/4"),
    "Nació aquí": ("r/8 A4/8", "C5/8 G4/8", "r/8 D5/8", "F4/8 Bb4/8", "r/8 C5/8", "D5/8 Bb4/8", "D5/8 F5/8", "A5/8 G5/4 r/4"), "El rey demonio": ("A5/8! D5/8", "E5/8! C#5/8", "D5/8! F5/8", "G5/8! Bb5/8", "Bb5/8! F5/8", "A5/8! C6/8", "G5/8! D5/8", "C#5/8! E5/4 r/4"),
    "Lo que pudo ser": ("F5/6! E5/2 F5/8!", "G5/6! F5/2 G5/8!", "A5/6! G5/2 F5/8!", "A5/6! G5/2 E5/8!", "Bb5/6! A5/2 F5/8!", "G5/6! F5/2 D5/8!", "C#6/8! A5/8", "A5/8! F#5/4! r/4"), "Portal de la sangre": ("r/8 D4/8", "r/8 C4/8", "r/8 F4/8", "r/8 E4/8", "r/8 G4/8", "r/8 F4/8", "r/8 Eb4/8", "A4/8! r/8")}

SUB = {
    "La puerta del castillo": ("R! - - - - - - - - - - - - - - -",), "La célula": ("R! - - - - - r r r r R - - - 5 -", "R! - - - - - - - r r 5 - - - 3 -", "R! - - - r r R - - - r r 5 - - -", "R! - - - - - r r R - - - 3 - 5 -"),
    "El trono": ("R! - - r r r 5 - - r R+12 - - 5 - r", "R! - - r r r 3 - - r 5 - - R - r", "R! - - r r r 5 - - r 7 - - 5 - r", "R! - - r r r 5 - - r 3 - - R - r"), "Portal de la tierra ácida": ("R! - - - r r R! - - - r r R - - -", "r r R! - - - r r 5 - - - R - - -"), "Portal del aire": ("R! - - - - - - - - - - - - - - -",), "Portal de los nervios": ("R! - - - r r r r r r R! - - - r r", "R! - - - r r r r R! - - - 5 - - -"),
    "Portal de la sangre": ("R! - - R - - R - r r R! - - R - -",), "Nació aquí": ("R! - - - - - - - - - - - r r r r",), "El rey demonio": ("R! - - r r r R - - r 5 - - R+12 - r", "R! - - r r 5 - - r r 3 - - 2 - r", "R! - - r r r 3 - - r 5 - - 7 - r", "R! - - - 5 - - - R! - - r 5 - 3 -"),
    "Lo que pudo ser": ("R! - - - - - - - R - - - 5 - - -", "R! - - - - - - - 3 - - - 5 - - -"), "Un suspiro": ("R! - - - - - - - - - - - - - - -",)}


def _muerde(*compases):
    sale = [[(float(a), float(b), g, int(m)) for a, b, g, m in (x.split(".") for x in c.split())] for c in compases]
    return lambda i: sale[i % len(sale)]


REESE = {
    "La célula": _muerde("", "0.16.R.0", "", "0.8.R.0 8.8.R.1", "0.16.R.0", "", "0.8.R.0 8.8.5.1", "0.12.R.4"), "El trono": _muerde("0.6.R.0 10.6.5.3", "0.6.R.0 6.4.3.3", "0.8.R.0 10.6.R.3", "0.10.R.1", "0.6.R.0 10.6.R+12.3", "0.6.R.0 8.8.5.1", "0.6.R.1 8.6.3.3", "0.12.R.4"),
    "Portal de los nervios": _muerde("0.2.R!.3 6.2.R.3 10.6.R.4", "0.2.R!.3 6.2.3.3 10.6.R.2", "0.3.R!.0 4.4.R.2 11.5.5.1", "0.4.R!.2 4.4.3.2 8.8.R.4", "0.2.R!.3 6.2.5.3 10.6.R.4", "0.2.R!.3 6.2.3.3 10.6.R.2", "0.8.R!.4 8.8.5.4", "0.3.R!.3 4.3.R!.3 8.4.R!.4"),
    "El rey demonio": _muerde("0.3.R!.0 3.3.R.0 6.4.R+12.3 10.6.5.2", "0.3.R!.0 3.3.R.0 6.4.5.3 10.6.3.2", "0.3.R!.0 3.3.R.0 6.4.R.2 10.6.5.4", "0.8.R!.1 8.8.R.4", "0.3.R!.3 3.3.R.3 8.8.5.2", "0.3.R!.3 3.3.3.3 8.8.R.2", "0.4.R!.2 4.4.3.2 8.4.5.2 12.4.7.4", "0.12.R!.4"),
    "Lo que pudo ser": _muerde("0.16.R!.0", "0.16.R!.0", "0.8.R!.0 8.8.5.0", "0.8.R!.1 8.8.R.0", "0.8.R!.0 8.8.5.1", "0.8.R!.0 8.8.3.1", "0.4.R!.2 4.4.3.2 8.4.5.2 12.4.7.4", "0.12.R!.1")}
PUDRE = {      # guitarras que se aflojan
    "La puerta del castillo": ("", "", "R! - - - r r r r r r r r r r r r", "", "R! - - - r r r r R - r r r r r r", "", "R! - - - r r r r 3! - - - r r r r", "R! - - r r r r r 5! r 5 r 5! 5 5 5"),
    "Portal de los nervios": ("R! r R r r R! r r R! r R R 5! r r r", "R! r R r r R! r r R! r R R 3! r r r", "R! r R r r R! r r 5! r 5 5 R! r r r", "R! r r r 3! r r r 5! r r r r r r r", "R! r R r r R! r r R! r R R 5! r 5 r", "R! r R r r R! r r R! r R R 3! r 3 r", "R! R r R 3! 3 r 3 5! 5 r 5 7! r 7 r", "R! r r r R! r r r R! r r r r r r r"),
    "El rey demonio": en("134678", ("R! - - r r r R! - - r r r 5! - - r", "R! - - r r r 5! - - r r r 3! - - r", "R! - - r r r R! - - r r r 3! - - r", "R! - - r 3! - - r 5! - - r 7! - - r", "R! - - r r r 5! - - r r r R! - - r", "R! - - r r r 3! - - r r r 5! - - r", "R! - - r 3! - - r 5! - - r 3! - - r", "R! - - - 3! - - - 5! - - - r r r r")), "El trono": en("48", ("r r r r r r r r R! - - - 5! - - -",))}

REPARTO = {      # el castillo despierta por partes
    "La célula": {"bombo": "245678", "caja": "345678", "semillas": "35678"}, "El trono": {"bombo": "1235678", "ride": "1256", "semillas": "3478"}, "Portal de los nervios": {"caja": "1245678", "charles": "2367"},
    "El rey demonio": {"bombo": "1245678", "caja": "1234678", "ride": "256", "semillas": "1347", "taikos fuera de fase": "12678"}, "Lo que pudo ser": {"bombo": "1235678", "caja": "124567", "ride": "1356"},
}

PACIENTE = Mundo(
    nombre="Final_Paciente000", base="", bpm=160, tonica=2, escala=frozenset(ESCALA), titulo="El castillo del rey demonio",
    idea="un suspiro que se divide: uno, dos, cuatro; está hecho de lo mismo que tú", forma=FORMA, tema=TEMA,
    protagonistas=(
        Frase("violonchelo", "violonchelo", vm.viento("chelo", 0.90, 1), octavas(tema("La puerta del castillo", "La célula", "Nació aquí", "Un suspiro"), -12), tema=True),
        Voz("órgano del rey", "órgano del castillo", lambda nt, d, v: fi.organo_castillo(nt.midi, d, v, nt.i % 2, 0.8), tema("El trono"), vel=0.88, puerta=0.97, tema=True),
        Linea("ácido enfermo", "ácido", lambda c: fi.sint_acido_enfermo(c.p, c.curva({"Portal de la tierra ácida": (0.35, 0.8)}, 0.3), 320.0, 3400.0), tema("Portal de la tierra ácida"), puerta=0.72, tema=True),
        Voz("metales al revés", "metal al revés", lambda nt, d, v: fi.metal_al_reves(nt.midi, d, v, nt.i % 3), octavas(tema("Portal del aire"), 0), vel=0.90, puerta=1.0, tema=True),
        Voz("guitarra podrida", "guitarra podrida", lambda nt, d, v: fi.guitarra_podrida(nt.midi, d, v, nt.i % 3, (0,)), octavas(tema("Portal de los nervios"), -12), vel=0.90, puerta=0.92, tema=True),
        Voz("coro roto", "coro roto", lambda nt, d, v: fi.coro_roto(nt.midi, d, v, "a", nt.i % 4, 0.05, 0.6), octavas(tema("Portal de la sangre"), -12), vel=0.90, puerta=0.98, tema=True),
        Frase("violonchelo del rey", "violonchelo", vm.viento("chelo", 0.94, 3), octavas(tema("El rey demonio", "Lo que pudo ser"), -12), tema=True),
        Voz("piano de juguete", "piano de juguete", lambda nt, d, v: fi.piano_juguete(nt.midi, v, nt.i % 4, 0.0), octavas(tema("Nació aquí"), 0), vel=0.80, humano=6.0),
        Voz("órgano que dobla", "órgano del castillo", lambda nt, d, v: fi.organo_castillo(nt.midi, d, v, nt.i % 2, 0.9), tema("El rey demonio", "Lo que pudo ser"), vel=0.82, puerta=0.97),
        Voz("coro del rey", "coro roto", lambda nt, d, v: fi.coro_roto(nt.midi, d, v, "a", nt.i % 4, 0.05, 0.15), octavas(tema("El rey demonio", "Lo que pudo ser"), -12), vel=0.84, puerta=0.98),
        Frase("segunda célula", "violonchelo", vm.viento("chelo", 0.84, 1), escrito(SOMBRA, -1)),
        Linea("sub", "sub", lambda c: im.sint_sub_redondo, relativa(SUB, 26, ESCALA), puerta=0.94),
        Linea("reese", "reese", lambda c: sint_reese(c.p, 120.0, 1300.0, 2.0, 2.0, 3200), relativa(REESE, 38, ESCALA), puerta=0.92),
    ),
    secundarios=(
        Acordes("órgano", "órgano del castillo", lambda nt, d, v: fi.organo_castillo(nt.midi, d, v, nt.voz, 0.35), {"La puerta del castillo": figura("", "", "*---------------", "*---------------", "*---------------", "*---------------", "*---------------", "*-----------....", v=0.46), "La célula": figura("*---------------", v=0.48), "Portal del aire": figura("*---------------", v=0.48), "El rey demonio": figura("*-----..*-----..", "*-------*---*---", v=0.58), "Lo que pudo ser": None, "Un suspiro": figura("*---------------", "", "", "*---------------", "", "*---------------", "*---------------", "", v=0.42)}, entre=(48, 66), n=4, vel=0.56, abre=0.3, cola=0.05),
        Acordes("coro de fondo", "coro roto", lambda nt, d, v: fi.coro_roto(nt.midi, d, v, "o" if nt.seccion != "Lo que pudo ser" else "a", nt.voz, 0.25, {"Portal de la sangre": 0.7, "El trono": 0.4}.get(nt.seccion, 0.1)), {"El trono": None, "Portal de la sangre": figura("*-----*-*-----*-", v=0.55), "Nació aquí": en("5678", figura("*---------------", v=0.46)), "Lo que pudo ser": None, "El rey demonio": en("1357", figura("*---------------", v=0.58)), "Portal de la tierra ácida": en("3478", figura("*---------------", v=0.48)), "Un suspiro": en("35", figura("*---------------", v=0.42))}, entre=(50, 69), n=4, vel=0.56, abre=0.4, cola=0.12),
        Voz("células", "célula", lambda nt, d, v: fi.celula(v, nt.i % 10, nt.midi), CELULA.en({"La célula": (1, 3, 5, 7), "El trono": (0, 2, 4, 6), "El rey demonio": (0, 1, 2, 3, 4, 5, 6), "La puerta del castillo": (5, 6, 7), "Portal de la tierra ácida": (0, 4)}, 62), vel=0.80, puerta=1.0),
        Acordes("arpegio que se divide", "arpegiador", lambda nt, d, v: iv.arpegiador(nt.midi, d, v, 0.35, nt.i % 3), {"La célula": figura("0...............", "0.......1.......", "0...1...2...1...", "0.1.2.1.0.1.2.3.", "0123210301232103", "0.1.2.3.2.1.0.1.", "0...1...2...3...", "0.......1.......", v=0.48), "El trono": en("1357", figura("0.12.3.21.2.3.1.", "0.21.3.12.3.1.2.", v=0.48)), "Portal de los nervios": figura("0123....3210....", "....0123....3210", v=0.5), "El rey demonio": figura("0123210312301203", "3210123021032130", v=0.5), "Lo que pudo ser": figura("0.1.2.3.2.1.0.1.", "0.2.1.3.2.3.1.2.", v=0.5), "Portal del aire": en("5678", figura("0...2...1...3...", v=0.44))}, entre=(62, 81), n=4, abre=0.6),
        Voz("campana rajada", "campana rajada", lambda nt, d, v: fi.campana_rajada(nt.midi, v, nt.i % 4, 2.6), relativa({"Portal de la sangre": lambda i: [(0, 8, "R!"), (8, 8, "5")] if i % 2 == 0 else [(0, 16, "R!")], "El rey demonio": lambda i: [(0, 16, "R!")] if i % 2 == 0 else [], "La puerta del castillo": lambda i: [(0, 16, "R!")] if i in (0, 3, 7) else [], "El trono": lambda i: [(0, 16, "R!")] if i in (0, 4) else [], "Un suspiro": lambda i: [(0, 16, "R!")] if i in (3, 7) else []}, 50, ESCALA), vel=0.82, puerta=1.0),
        Voz("tubos torcidos", "tubo", lambda nt, d, v: im.tubo_hueco(nt.midi, v, nt.i % 4), relativa({"Portal de la tierra ácida": ("R! r r 5 r r R+12 r r 5 r R r r 3 r", "r r R! r r 5 r r R! r r 3 r r 5 r", "R! r 5 r r R r r 3! r r R r 5 r r", "r R! r r 5 r r 3 r r R! r r 7 r 5")}, 50, ESCALA), vel=0.84),
        Voz("púas podridas", "guitarra podrida", lambda nt, d, v: fi.guitarra_podrida(nt.midi, max(d, 0.10), v, nt.i % 3, (0, 7)), relativa(PUDRE, 38, ESCALA), vel=0.92, puerta=0.92),
        Linea("ácido de abajo", "ácido", lambda c: fi.sint_acido_enfermo(c.p, c.curva({"Portal de la tierra ácida": (0.2, 0.6), "El rey demonio": 0.55}, 0.2), 100.0, 1500.0), relativa({"Portal de la tierra ácida": ("R! R r R+12^ R r 3 R 5! r R r b2^ R r R", "R! r R R+12^ R r 5^ 3 R! r R r 3 r R r", "R! R r R+12^ R r 3 R 5! r R r b2^ R r R", "R! r 3 r 5! r 3 r R+12! r 5 r 3 r R r"), "El rey demonio": en("28", ("r r r r r r r r R! R r R+12^ R r 5 3",))}, 38, ESCALA), puerta=0.62),
        Voz("metal que se traga", "metal al revés", lambda nt, d, v: fi.metal_al_reves(nt.midi, d, v, nt.i % 3), relativa({"La puerta del castillo": lambda i: {1: [(8, 8, "R!")], 3: [(8, 8, "5!")], 5: [(0, 8, "R!"), (8, 8, "R!")], 7: [(0, 12, "R!")]}.get(i, []), "Portal del aire": lambda i: [(0, 8, "R!"), (8, 8, "5!")] if i % 2 else [(0, 16, "R!")], "Lo que pudo ser": lambda i: [(8, 8, "R!")] if i % 2 else [], "El rey demonio": lambda i: [(8, 8, "5!")] if i in (3, 7) else []}, 45, ESCALA), vel=0.92, puerta=1.0),
    ),
    percusion=arregla((
        Golpes("bombo", "bombo", fijo(bombo("liquid")), {      # uno, dos, cuatro, ocho
            "La célula": ("X...............", "X.......X.......", "X.......X.......", "X...X...X...X...", "X.........X.....", "X..x......X.....", "X.........X..x..", "X.X.X.X.X......."), "El trono": gol("1050 1059 3050 1005 1050 1550 3005 1100"), "Portal de los nervios": gol("3050 1505 3005 1h10 3050 1505 1h1h 1110"), "El rey demonio": gol("3050 1555 3005 1h50 1055 3h05 1551 1110"), "Lo que pudo ser": gol("1000 1005 1000 1050 1005 1000 1h1h 1000"), "Portal del aire": gol("1000 0000 1000 0000 1000 0000 1000 0010"), "Nació aquí": gol("0000 0000 0000 0000 1000 0000 1000 0000")}, bombo=True),
        Golpes("caja", "caja", lambda v, k: caja("liquid", k % 4) * v, {"La célula": gol("0000 0000 0010 0010 0101 0101 01o1 00M7"), "El trono": gol("0101 01o1 0o0v 0101 0o01 010g 0101 01K0"), "Portal de los nervios": gol("0101 0T01 010g 00M7 0101 01s1 7777 1110"), "El rey demonio": gol("01o1 0T0g 0101 0oK1 0101 01sK 0T0T 0170"), "Lo que pudo ser": gol("0010 001o 0010 0o1U 0010 001o aaaa 0000"), "Portal del aire": gol("0000 0000 0000 0000 0010 0010 001o 0077")}, pan=0.04),
        Golpes("semillas", "platillo", lambda v, k: platos("shaker") * v, {"La célula": gol("0000 0000 9999 9999 yxyx yyxy yxyx yy00"), "El trono": gol("yyyy yxyx yyxy xyxy yyyy yxyy xyyx yyy0"), "El rey demonio": gol("yyyy yyyx xyyy yxyy yyyy yyxy yyyy yy00"), "Lo que pudo ser": gol("9999 9999 9999 9999 yxyx yxyx yyyy 0000"), "Nació aquí": gol("0000 0000 0000 0000 9090 9090 9999 9000")}, pan=0.32),
        Golpes("charles", "platillo", lambda v, k: im.plato_banda("cerrado", v, k % 4), {"Portal de los nervios": gol("lama aala lmla aa00 lala lama aaaa aa00"), "Portal de la tierra ácida": gol("4444 4444 4444 4444 vvvv vvvv vvvv 4400")}, pan=0.32),
        Golpes("ride", "platillo", lambda v, k: im.plato_banda("ride", v, k % 4), {"El trono": gol("9999 9999 9990 9999 9999 9990 9999 9000"), "El rey demonio": gol("9a99 999a 99a9 9999 a999 9a99 9999 9000"), "Lo que pudo ser": gol("9999 9999 9990 9999 9999 9990 9999 9000")}, pan=-0.35),
        Golpes("barril", "tambor hueco", lambda v, k: im.tambor_hueco(31, v, k % 6), {"Portal de la tierra ácida": ("X.....X.....X...", "..X.....X.....X.", "X.....X.....X...", "..X...X.X...X.X.", "X..X..X..X..X...", "..X..X..X..X..X.", "X...X...X...X...", "X.X.X.X.X......."), "Portal de la sangre": gol("0000 0100 0000 0010 0000 0100 0000 0000")}, bombo=True),
        Golpes("chatarra", "chatarra", lambda v, k: im.chatarra(v, k % 6), {"Portal de la tierra ácida": ("....X.......X...", "....X.......X..x", "....X.......X...", "....X..x..X.X.xx", "....X.......X...", "....X..x....X..x", "....X.......X.X.", "....X.....XXXXXX")}, pan=-0.2),
        Golpes("caja que respira", "caja de marcha", lambda v, k: ir.caja_militar(v, k % 6), {"Portal del aire": ("....x.......x...", "....x.......x.xx", "....x.......x...", "....x...xxxxxxxx", "....X.......X...", "....X.......X.xx", "....X...X.xxxxxx", "XxxxXxxxX.......")}, pan=0.2),
        Golpes("taikos fuera de fase", "taiko", lambda v, k: ic.taiko((29, 36, 33, 38)[k % 4], v, k % 6), {      # cada uno cuenta otra cosa
            "Portal de la sangre": ("X..x..X..x..X..x", "..X....X....X...", "x..X..x..X..x..X", "X....X....X..X.x", "X..x.X..x.X..x.X", "..X.x..X.x..X.x.", "XxX.XxX.XxX.XxX.", "X.X.XXX.X......."), "El rey demonio": gol("1000 0050 1005 0077 1000 0050 a0a0 7700"), "Lo que pudo ser": gol("1000 1000 1000 1000 1010 1010 1111 1000")}, zigzag=0.4),
        Golpes("latido", "latido", lambda v, k: ic.latido(v, k % 2), {"La puerta del castillo": ("X..x............",), "Nació aquí": ("X..x............", "", "X..x............", "", "X..x............", "X..x............", "X..x....X..x....", ""), "Un suspiro": ("X..x............", "", "X..x............", "", "X..x............", "", "", "X..x............")}),
        Golpes("platos", "platillo", lambda v, k: im.plato_banda("golpe", v, k % 4), {**{(s, 0): "X..............." for s in ("El trono", "Portal de la tierra ácida", "Portal de los nervios", "Portal de la sangre", "El rey demonio", "Lo que pudo ser")}, ("El rey demonio", 4): "X...............", ("Lo que pudo ser", 4): "X..............."}, pan=-0.1),
    ), REPARTO),
    motivo=CELULA,
    registro={"violonchelo": (45, 84), "órgano del castillo": (43, 94), "ácido": (36, 92), "metal al revés": (43, 92), "guitarra podrida": (36, 82), "coro roto": (43, 82), "piano de juguete": (60, 96), "sub": (24, 50), "reese": (36, 64), "célula": (54, 82), "arpegiador": (55, 98), "campana rajada": (46, 66), "tubo": (46, 78)},
    ambiente=(
        fondo("castillo", "castillo", lambda c: fi.castillo(c.p.n, 1, 11, 0.3), 0.6),
        sucesos("portales", "portales", *((s, 0, 0, (lambda k=k, m=m: fi.portal(1.45, 0.9, k, m)[::-1].copy()), 0.7, 0.0) for k, (s, m) in enumerate((("Portal de la tierra ácida", 50), ("Portal del aire", 43), ("Portal de los nervios", 52), ("Portal de la sangre", 38), ("Nació aquí", 53))))),
        sucesos("lo que ya pasó", "lejos", *((s, cc, p, x, 0.7, pan) for s, cc, p, x, pan in (      # ecos de las tierras recorridas
            ("La puerta del castillo", 1, 8, lambda: id_.quijada(0.8, 1), 0.7), ("La puerta del castillo", 3, 8, lambda: iv.caja_musica(74, 0.8, 1, 0.9), -0.6), ("La puerta del castillo", 5, 8, lambda: ic.campana_bronce(50, 0.8, 1, 4.0), 0.6), ("La puerta del castillo", 6, 12, lambda: ir.tos(0.7, 1), -0.7),
            ("La célula", 1, 8, lambda: iv.runa(0.9, 1, 62), 0.7), ("La célula", 3, 12, lambda: ir.vela(0.8, 1, 0.8), -0.7), ("La célula", 6, 8, lambda: id_.gotera(0.8, 2), 0.6), ("Portal de la tierra ácida", 2, 0, lambda: id_.muela(0.8, 2), 0.7), ("Portal de la tierra ácida", 5, 8, lambda: im.burbujeo(1.4, 0.9, 2), -0.6), ("Portal del aire", 1, 8, lambda: ir.ahogo(1.4, 0.8, 1), 0.6), ("Portal del aire", 3, 8, lambda: ir.tos(0.8, 2), -0.7), ("Portal del aire", 5, 8, lambda: ir.ahogo(1.4, 0.8, 2), 0.7),
            ("Portal de los nervios", 1, 8, lambda: iv.pagina(0.9, 3, 0.7), -0.7), ("Portal de los nervios", 3, 8, lambda: iv.haz(1.4, 0.8, -0.8, 0.8, 50), 0.0), ("Portal de la sangre", 1, 8, lambda: ic.martillo_pilon(0.8, 2), 0.6), ("Portal de la sangre", 4, 8, lambda: ic.rugido(1.8, 0.8, 1, 28), -0.6), ("Nació aquí", 3, 8, lambda: iv.caja_musica(77, 0.8, 2, 0.6), 0.6), ("Nació aquí", 6, 8, lambda: iv.caja_musica(74, 0.7, 3, 0.8), -0.6),
            ("Un suspiro", 1, 12, lambda: iv.caja_musica(74, 0.7, 4, 1.0), 0.6), ("Un suspiro", 3, 8, lambda: ic.campana_bronce(50, 0.7, 2, 4.0), -0.6), ("Un suspiro", 5, 0, lambda: id_.gotera(0.8, 5), 0.7)))),
    ),
    climax=(
        llega("La célula", None, golpe=lambda: [hondo(26, 1.4, 1, 0.34)]),
        llega("El trono", lambda s: im.plato_banda("golpe", 0.8, 1)[:int(s * 44100)][::-1], 8.0, 0.3, golpe=lambda: [hondo(26, 1.4, 2, 0.4), (fi.campana_rajada(50, 1.0, 1), 0.3)]),
        llega("Portal de la tierra ácida", lambda s: fi.portal(s, 0.9, 1, 50), 20.0, 0.45, golpe=lambda: [hondo(26, 1.0, 3, 0.42), (im.lamina(0.9, 1, 1.4), 0.2)]),
        llega("Portal del aire", lambda s: fi.portal(s, 0.9, 2, 43), 20.0, 0.45, golpe=lambda: [hondo(31, 1.8, 4, 0.42)]),
        llega("Portal de los nervios", lambda s: fi.portal(s, 0.9, 3, 52), 20.0, 0.45, golpe=lambda: [hondo(26, 1.0, 5, 0.42), (im.descarga(1.0, 1, 0.8), 0.3)]),
        llega("Portal de la sangre", lambda s: fi.portal(s, 0.9, 4, 38), 20.0, 0.45, golpe=lambda: [hondo(26, 1.6, 6, 0.48), (ic.taiko(29, 1.0, 1), 0.4)]),
        llega("Nació aquí", None, golpe=lambda: [hondo(29, 2.4, 7, 0.40)]),
        llega("El rey demonio", lambda s: fi.portal(s, 1.0, 5, 50), 24.0, 0.5, golpe=lambda: [hondo(26, 2.0, 8, 0.55), (im.lamina(1.0, 2, 1.8), 0.22), (fi.campana_rajada(38, 1.0, 2), 0.4)], redoble=lambda v, k: caja("liquid", k % 4) * v, patron=("x...x...x.x.xxxx",), gr=0.35),
        llega("Lo que pudo ser", None, golpe=lambda: [hondo(22, 2.0, 9, 0.5), (im.plato_banda("golpe", 1.0, 2), 0.3)]),
        llega("Un suspiro", None, golpe=lambda: [hondo(26, 2.6, 10, 0.42)]),
        llega("La puerta del castillo", lambda s: al_reves(ic.campana_bronce(50, 0.8, 3, 4.0), s), 12.0, 0.2),
    ),
    mesa={
        "violonchelo": canal(M, 0.0, "chelo", sala=-8, tema=True), "órgano del rey": canal(M, 0.0, None, hueco=(150, 9000), eq=((1200, 1.0, 0.8),), sala=-7, tema=True), "ácido enfermo": canal(M, 0.0, None, hueco=(160, 8500), sala=-16, eco=-16, tema=True), "metales al revés": canal(M, 0.0, "trombon", hueco=(180, 9000), sala=-9, eco=-16, tema=True), "guitarra podrida": canal(M, 0.0, "guitarra", hueco=(170, 7500), eco=-18, tema=True),
        "coro roto": canal(M, 0.0, "coro", hueco=(150, 8500), eq=((900, 1.0, 0.8), (2600, 3.0, 0.8)), ancho=1.1, sala=-8, cede=0, tema=True), "violonchelo del rey": canal(M, 0.0, "chelo", hueco=(100, 9000), eq=((250, 1.0, 0.9), (1500, 2.5, 0.9), (3000, 2.0, 0.9)), sala=-9, tema=True), "piano de juguete": canal(M, -4.0, None, hueco=(300, 12000), pan=0.2, sala=-9, eco=-15), "órgano que dobla": canal(M, -4.0, None, hueco=(250, 10000), sala=-8, cede=2), "coro del rey": canal(M, -4.0, "coro", hueco=(180, 8500), cede=2), "segunda célula": canal(M, -4.0, "chelo", hueco=(90, 5500), pan=-0.35, cede=2),
        "sub": canal(B, -1.0, None, hueco=(27, 400), eq=((60, 1.0, 0.9),), ancho=0.0, sala=None, bombeo=0.5), "reese": canal(B, -3.0, "neuro", hueco=(110, 2600)),
        "órgano": canal(R, -6.0, "pad", hueco=(140, 5000), sala=-9), "coro de fondo": canal(R, -6.0, "coro"), "células": canal(R, -5.0, None, hueco=(200, 9000), sala=-10, eco=-13), "arpegio que se divide": canal(R, -6.0, "arpegio"), "campana rajada": canal(R, -5.0, None, hueco=(120, 8000), sala=-8, cede=3, pico=15), "tubos torcidos": canal(R, -4.0, None, hueco=(150, 7000), sala=-12, pico=15),
        "bombo": canal(P, 1.0, "bombo"), "caja": canal(P, 0.5, "caja", sala=-14), "semillas": canal(P, -7.5, "agudos", hueco=(3500, 13500)), "charles": canal(P, -9.0, "agudos", hueco=(3500, 14000)), "ride": canal(P, -7.0, "agudos", hueco=(2200, 13500)), "barril": canal(P, 0.0, "hondo"), "chatarra": canal(P, -2.0, None, hueco=(160, 9500), sala=-15, pico=15), "caja que respira": canal(P, -3.0, "caja", sala=-13), "taikos fuera de fase": canal(P, -1.0, "tambor", hueco=(45, 7000), sala=-12), "latido": canal(P, -6.0, None, hueco=(34, 1200), ancho=0.0, sala=-18), "platos": canal(P, -4.5, "platos", hueco=(900, 14500)),
        "púas podridas": canal(C, 0.5, None, hueco=(80, 5200), eq=((130, 1.5, 0.9), (500, -2.0, 0.8)), ancho=0.7, sala=-22, bombeo=0.25, cede=4), "ácido de abajo": canal(C, -1.0, None, hueco=(75, 4500), sala=-20, bombeo=0.3, cede=4), "metal que se traga": canal(C, -2.0, "trombon", hueco=(100, 6000), sala=-10, cede=3), "llegadas": canal(C, 0.0, "llegadas"),
        "castillo": canal(A, -7.0, None, hueco=(45, 6000), ancho=1.3, sala=-14, cede=4), "portales": canal(A, -5.0, None, hueco=(80, 9000), sala=-8, cede=3), "lejos": canal(A, -4.0, None, hueco=(120, 8000), sala=-2, eco=-12, cede=2),
    },
    cortes={("La célula", 7): "##############..", ("El trono", 7): "############....", ("Portal de la tierra ácida", 7): "############....", ("Portal de los nervios", 3): "##############..", ("Portal de los nervios", 7): "###.###.####....", ("El rey demonio", 7): "############....", ("Lo que pudo ser", 7): "############...."},
    espacio=Espacio(salas={A: (4.8, 4500), R: (4.0, 5500), M: (3.2, 6500), B: (0.4, 1500), P: (1.0, 8000), C: (1.4, 6500)}, resonancias=((146, 0.7, 2), (293, 0.5, 2)), eco=3, bombeo=0.08, antes=0.026),
)
