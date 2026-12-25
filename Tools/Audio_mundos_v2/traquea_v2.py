"""
TRÁQUEA: LA MARCHA DEL AIRE (138 BPM, Sol dórico). Versión 2: 80 compases, 2 min 19 s.

Todo sigue siendo una respiración: los acordes se hinchan un compás y se vacían el otro. Ahora la canción entera también
respira: dos bocanadas grandes, con el aire que se acaba en medio.

    Primer aire 4   NUEVO: solo aire y un clarinete que despierta
    Despertar 4     la entrada de siempre                                               (de la canción de partida)
    Llamada 8       los trombones llaman y el clarinete contesta                        (de la canción de partida)
    Fanfarria 8     NUEVO: segundo tema, de las trompetas en su registro bueno
    Respiro 8       el clarinete solo; la garganta se empieza a cerrar, y la pausa      (de la canción de partida)
    Bocanada 8      primer clímax: trompetas a octavas y después a dos voces            (de la canción de partida)
    Dúo 8           NUEVO: clarinete y flauta, cada uno habla cuando el otro se calla
    Carrera 8       NUEVO: escalas de clarinete perseguidas por las trompetas
    Apnea 8         NUEVO: cada llamada es más corta y los jadeos más seguidos, hasta que no queda aire
    A pleno pulmón 12   NUEVO: el tema ensanchado en las trompetas y la fanfarria debajo, en los trombones
    Exhala 4        la salida de siempre                                                (de la canción de partida)
"""
import numpy as np

import instrumentos_mundos as im
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R, voces_de
from forma_mundos import (Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Textura, Transicion, escrito, fijo, mas, relativa,
                          segunda, tema)
from generar_musica_adaptativa import PUERTA_TRANCE, bajo_pluck, bombo, compuerta_ritmica, flauta, golpe_grave, pluck_trance, sint_sub, supersaw
from mesa_mundos import Canal, Espacio

ESCALA = {7, 9, 10, 0, 2, 4, 5}
PUERTA_CARRERA = [1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 1, 1]
PUERTA_ANCHA = [1, 1, 0, 1, 1, 0, 1, 0, 1, 1, 0, 1, 1, 0, 1, 0]
INHALA = Motivo((0, 3, 6), (3, 3, 2), "5-12! R 3")
ENTRA, SALE = "-.-.-.o.o.o.xxxx", "x.xxo.o.o.-.-..."      # válvulas: el aire que entra las acelera y el que sale las frena

FORMA = (
    Seccion("Primer aire", "Intro", 4, "Gm Gm Eb F", fuerza=(0.7, 0.8)),
    Seccion("Despertar", "Intro", 4, de=0, fuerza=(0.78, 0.9)),
    Seccion("Llamada", "A", 8, de=4, fuerza=(0.86, 0.92)),
    Seccion("Fanfarria", "A", 8, "Gm Bb C F Gm Bb C D", fuerza=(0.92, 0.98)),
    Seccion("Respiro", "B", 8, de=12, fuerza=(0.78, 0.95), pausa=(7, 8, 16)),
    Seccion("Bocanada", "Clímax", 8, de=20, fuerza=(1.0,)),
    Seccion("Dúo", "B", 8, "Eb Bb F C Eb F D D", fuerza=(0.78, 0.86)),
    Seccion("Carrera", "A", 8, "Gm Gm F F Eb Eb D D", fuerza=(0.92, 1.0)),
    Seccion("Apnea", "B", 8, "Gm Gm Eb Eb C C D D", fuerza=(0.9, 0.84), pausa=(7, 4, 16)),
    Seccion("A pleno pulmón", "Clímax", 12, "Bb F Gm Eb Bb F D D Eb F Gm Gm", fuerza=(1.0,)),
    Seccion("Exhala", "Resolución", 4, de=28, fuerza=(0.92, 0.72)),
)

TEMA = {
    "Primer aire": ("", "D5/16", "G5/12 F5/4", "A5/8 C6/8"),
    "Fanfarria": (      # segundo tema: tres golpes de lengua y la nota que se abre
        "D5/2! D5/1 D5/1 G5/6! A5/2 Bb5/4", "F5/8! D5/4 r/4", "E5/2! E5/1 E5/1 G5/6! Bb5/2 A5/4", "C6/10! A5/2 F5/2 r/2",
        "D5/2! D5/1 D5/1 Bb5/6! A5/2 G5/4", "D6/8! C6/4 Bb5/4", "C6/4! Bb5/2 A5/2 G5/4 E5/4", "F#5/4! A5/4 D6/8!"),
    "Dúo": (            # el clarinete; la flauta está en FLAUTA
        "G5/6 F5/2 Eb5/4 Bb4/4", "D5/6 F5/2 Bb5/8", "A5/6 G5/2 F5/4 C5/4", "E5/6 G5/2 C6/8",
        "Bb5/6 G5/2 Eb6/4 D6/4", "C6/6 A5/2 F5/4 A5/4", "D6/8 A5/4 F#5/4", "A5/12 r/4"),
    "Carrera": (        # compases impares, el clarinete corre; compases pares, las trompetas contestan
        "G5/1! A5/1 Bb5/1 C6/1 D6/1 C6/1 Bb5/1 A5/1 G5/1! A5/1 Bb5/1 A5/1 G5/1 F5/1 D5/1 F5/1", "G5/3! Bb5/3! D6/2! r/2 C6/2 Bb5/4",
        "F5/1! G5/1 A5/1 Bb5/1 C6/1 Bb5/1 A5/1 G5/1 F5/1! G5/1 A5/1 G5/1 F5/1 E5/1 C5/1 E5/1", "r/2 F5/2! A5/2 C6/2! F6/4! C6/2 A5/2",
        "Eb5/1! G5/1 Bb5/1 C6/1 D6/1 Eb6/1 D6/1 C6/1 Bb5/1! C6/1 Bb5/1 G5/1 Eb5/1 F5/1 G5/1 Bb5/1", "Eb6/6! D6/2 C6/2 Bb5/2! G5/4",
        "D5/1! F#5/1 A5/1 C6/1 D6/1 C6/1 A5/1 F#5/1 D5/1! E5/1 F#5/1 G5/1 A5/1 Bb5/1 C6/1 D6/1", "F#6/4! D6/2 A5/2 F#5/2 A5/2 D6/4!"),
    "Apnea": (          # la llamada del principio, cada vez con menos aire
        "D5/3! G5/3 Bb5/2 A5/4 r/4", "D5/3! G5/3 Bb5/4 r/6", "Eb5/3! G5/3 Bb5/2 r/8", "G5/3! Bb5/3 r/10",
        "E5/3! G5/2 r/11", "G5/3! r/13", "A5/2! r/14", "D5/1! r/15"),
    "A pleno pulmón": (
        "D6/6! Bb5/2 F5/4 Bb5/4", "C6/6! A5/2 F5/8", "Bb5/3! C6/3 D6/2 D6/4 Bb5/4", "G5/3! Bb5/3 Eb6/10!",
        "D6/3! D6/3 F6/2 D6/4 Bb5/4", "C6/3! C6/3 F6/2 C6/4 A5/4", "F#6/6! D6/2 A5/4 D6/4", "F#6/8! E6/4 D6/4",
        "Eb6/6! D6/2 C6/4 Bb5/4", "C6/6! A5/2 F5/4 A5/4", "Bb5/4! A5/2 G5/2 D6/8!", "G5/12! r/4"),
}
FLAUTA = {("Llamada", 4): "r/8 D6/2 Bb5/2 G5/2 Bb5/2", ("Llamada", 5): "r/8 E6/2 C6/2 G5/2 C6/2", ("Fanfarria", 3): "r/4 F6/2 E6/2 C6/2 A5/2 F5/2 r/2",
          "Dúo": ("r/10 Bb5/2 Eb6/4", "F6/6 D6/2 r/4 D6/2 F6/2", "C6/4 r/4 A5/2 C6/2 F6/4", "G6/6 E6/2 r/4 E6/2 G6/2",
                  "Eb6/4 r/4 G6/4 Bb6/4", "A6/6 F6/2 C6/4 F6/4", "F#6/8 D6/4 A5/4", "D6/12 r/4"),
          ("A pleno pulmón", 3): "r/6 G5/1 Bb5/1 Eb6/1 G6/1 Eb6/1 Bb5/1 G5/1 Bb5/1 Eb6/1 G6/1",
          ("A pleno pulmón", 7): "D6/1 E6/1 F#6/1 G6/1 A6/4 r/4 F#6/1 G6/1 A6/1 Bb6/1", ("A pleno pulmón", 11): "r/4 G5/1 Bb5/1 D6/1 G6/1 D6/1 Bb5/1 G5/1 D5/1 r/4"}
DEBAJO = {"A pleno pulmón": (      # la fanfarria, en los trombones, mientras las trompetas sostienen
    "r/4 F4/2! F4/1 F4/1 Bb4/6! r/2", "r/4 A4/2! A4/1 A4/1 C5/6! r/2", "r/8 D4/2! D4/1 D4/1 G4/4!", "Bb4/4 G4/4 Eb4/2! Eb4/1 Eb4/1 G4/4!",
    "r/8 F4/2! F4/1 F4/1 Bb4/4!", "r/8 A4/2! A4/1 A4/1 C5/4!", "D5/4! A4/4 F#4/4 A4/4", "D4/2! D4/1 D4/1 F#4/4 A4/8!",
    "G4/8 Bb4/8", "A4/8 C5/8", "D5/8! Bb4/8", "G4/2! G4/1 G4/1 D4/4 G3/4 r/4")}
CONTESTA = {("Despertar", 3): "r/8 C6/3 A5/3 F5/2"}
LLAMADAS = {("Llamada", 1): "r/14 D5/1 D5/1", ("Llamada", 2): "G5/2! r/14", ("Llamada", 5): "r/14 F5/1 F5/1", ("Llamada", 6): "A5/2! r/14",
            ("Llamada", 7): "r/8 A5/2! A5/2 D6/4!", ("Respiro", 6): "r/12 A5/1 A5/1 A5/2", ("Dúo", 7): "r/12 D5/1 D5/1 D5/2"}
RESPUESTA = {("Bocanada", 3): "r/8 G5/1 A5/1 Bb5/1 C6/1 D6/1 Eb6/1 r/2", ("Bocanada", 7): "r/8 A5/1 Bb5/1 C6/1 D6/1 r/2 D6/1 F#6/1"}

ONDA, CAIDA = [(0, 0, 1), (3, 1, 0.7), (6, 2, 0.7), (8, 3, 0.9), (11, 2, 0.6), (14, 1, 0.6)], [(2, 3, 0.9), (4, 2, 0.7), (7, 1, 0.7), (10, 0, 0.9), (13, 1, 0.6)]
TRINO, GOTEO = [(0, 2, 0.8), (1, 3, 0.6), (2, 2, 0.7), (3, 3, 0.6), (4, 2, 0.8), (10, 1, 0.6), (12, 0, 0.7)], [(0, 3, 0.8), (8, 1, 0.6)]
LENGUA = [(0, 2, 0.9), (1, 2, 0.6), (2, 2, 0.6), (6, 3, 0.8), (8, 2, 0.9), (9, 2, 0.6), (10, 2, 0.6), (14, 1, 0.7)]
CORRE = [(k, (0, 1, 2, 3, 2, 1)[k % 6], 0.8 if k % 6 == 0 else 0.5) for k in range(16)]
TRESILLO = [(k * 8 / 3, (3, 2, 1, 2, 1, 0)[k], 0.8 if k % 3 == 0 else 0.6) for k in range(6)]
LEJOS = {     # las flautas del fondo: el pulso de cada sección al explorar, un dibujo por compás (paso, voz, fuerza)
    "Despertar": ((), GOTEO, GOTEO, ONDA), "Llamada": (ONDA, CAIDA, GOTEO, TRINO, CAIDA, ONDA, TRINO, GOTEO), "Fanfarria": (LENGUA, GOTEO, LENGUA, (), LENGUA, CAIDA, LENGUA, ()),
    "Respiro": (GOTEO, (), CAIDA, (), GOTEO, CAIDA, ONDA, ()), "Bocanada": (TRINO, ONDA, CAIDA, TRINO, ONDA, TRINO, CAIDA, GOTEO), "Carrera": ((), CORRE, (), CORRE, (), CORRE, (), LENGUA),
    "A pleno pulmón": (TRESILLO, ONDA, TRESILLO, (), LENGUA, TRESILLO, LENGUA, (), GOTEO, TRESILLO, GOTEO, ()), "Exhala": (CAIDA, GOTEO, (), ())}

PAR = lambda i: 0.8 if i % 2 == 0 else -0.8      # los compases pares se hinchan (inhalar) y los impares se vacían (exhalar)
TRES_TRES_DOS = lambda i: [(0, 2.6, "R!"), (3, 2.6, "R"), (6, 1.8, "R"), (8, 2.6, "R!"), (11, 2.6, "5"), (14, 1.8, "R")]
LARGA = lambda i: [(0, 15, "R!")]

TUBA = {
    "Primer aire": lambda i: [(0, 14, "R")] if i else [], "Despertar": LARGA, "Llamada": TRES_TRES_DOS,
    "Fanfarria": lambda i: [(0, 3, "R!"), (4, 2, "5"), (8, 3, "R!"), (12, 2, "5"), (14, 2, "R+12")] if i % 4 != 3 else [(0, 6, "R!"), (8, 6, "5")],
    "Respiro": LARGA, "Bocanada": lambda i: [(0, 2.6, "R!"), (3, 2.6, "R+12"), (6, 1.8, "R"), (8, 2.6, "R!"), (11, 2.6, "5"), (14, 1.8, "R+12")],
    "Dúo": lambda i: [(0, 10, "R"), (12, 4, "5")] if i % 2 == 0 else [(0, 14, "R")],
    "Carrera": lambda i: [(0, 6, "R!")] if i % 2 == 0 else [(0, 2.6, "R!"), (3, 2.6, "R"), (6, 1.8, "R"), (10, 5, "5")],
    "Apnea": lambda i: [[(0, 2, "R!"), (3, 2, "R"), (8, 2, "R"), (11, 2, "R")], [(0, 2, "R!"), (3, 2, "R"), (10, 2, "R")],
                        [(0, 2, "R!"), (3, 2, "R"), (8, 2, "R")], [(0, 2, "R!"), (3, 2, "R")], [(0, 2, "R!"), (3, 2, "R")], [(0, 2, "R!")],
                        [(0, 2, "R")], []][i],
    "A pleno pulmón": lambda i: [(0, 6, "R!"), (6, 2, "5"), (8, 6, "R!"), (14, 2, "5")] if i < 8 else [(0, 12, "R!"), (12, 4, "5")] if i < 11 else [(0, 12, "R!")],
    "Exhala": lambda i: LARGA(i) if i < 2 else [(0, 8, "R!"), (8, 6, "5")],
}
TUBO = {**{s.nombre: lambda i: [(0, 16 if i % 4 != 3 else 11, "R")] for s in FORMA},      # el aire del fondo, ligado de compás a compás: lo grave al explorar
        "Fanfarria": lambda i: [(0, 7.5, "R"), (8, 8, "5-12")], "Dúo": lambda i: [(0, 12, "R"), (12, 4 if i % 4 != 3 else 2, "5-12")], "Carrera": [(s, 3, "R" if s != 8 else "5-12") for s in (0, 4, 8, 12)],
        "Apnea": lambda i: [(0, 15.5 - 2 * i, "R")] if i < 6 else []}
CONTRATIEMPO = {"Llamada": "r r R+12 r r r R+12 r r r R+12 r r r R+12 r", "Bocanada": "r R R+12 R r R R+12 R r R R+12 R r R R+12 R",
                "Carrera": "r R R+12 R r R R+12 R r R R+12 R r R R+12 R", "Fanfarria": "r r R+12 r r r R+12 r r r R+12 r r r R+12 r"}


def _golpes_de_metal(i):
    return ((0, 2.4, None, 0.95), (3, 2.4, None, 0.85), (6, 1.8, None, 0.85))


def _respira(c):
    """La respiración, de principio a fin: despierta, acompaña, jadea en los clímax y se acaba en la Apnea."""
    pa = c.paso

    def soplo(sec, cc, paso, dura, entra, fuerza, k, g=0.38):
        c.evento("respiración", im.soplo(round(dura * pa, 3), entra, fuerza, k % 5), c.compases_de(sec, (cc,))[0] * 16 + paso, g)
    for cc in (0, 2):                # dormida: cada soplo dura dos compases
        soplo("Primer aire", cc, 0, 30, cc == 0, 0.8, cc, 0.5)
    for sec in ("Despertar", "Llamada", "Exhala"):
        for cc in range(c.secc.count(sec)):
            soplo(sec, cc, 0, 14.5, cc % 2 == 0, 0.8, cc)
    for cc in range(8):      # entre llamada y llamada de las trompetas, una bocanada corta
        soplo("Fanfarria", cc, 11 if cc % 4 == 3 else 14, 5 if cc % 4 == 3 else 2, True, 0.9, cc)
    for sec in ("Respiro", "Dúo"):
        for cc in (0, 2, 4):
            soplo(sec, cc, 0, 29, cc % 4 == 0, 0.8, cc)
        soplo(sec, 6, 0, 20, False, 0.9, 2)
    for cc in range(8):
        soplo("Bocanada", cc, 0, 7.5, True, 0.95, cc)
        soplo("Bocanada", cc, 8, 7.5, False, 0.95, cc + 1)
        for s in (0, 4, 8, 12):      # corriendo se jadea
            soplo("Carrera", cc, s, 3.6, s % 8 == 0, 0.9 if s % 8 else 1.0, cc + s // 4)
    for cc in (0, 4):                # a pleno pulmón, cada respiración dura dos compases
        soplo("A pleno pulmón", cc, 0, 30, True, 1.0, cc)
        soplo("A pleno pulmón", cc + 2, 0, 30, False, 1.0, cc + 1)
    soplo("A pleno pulmón", 8, 0, 30, True, 0.9, 1)
    soplo("A pleno pulmón", 10, 0, 30, False, 0.9, 2)
    for cc, pasos in enumerate(((10,), (4, 12), (4, 12), (2, 7, 12), (2, 7, 12), (0, 4, 8, 12), (0, 3, 6, 9))):      # cada vez entra menos aire, y más seguido
        for s in pasos:
            soplo("Apnea", cc, s, 5.4 - 0.55 * cc, True, 0.95 - 0.06 * cc, cc + s, 0.5)
    for sec, cc in (("Llamada", 3), ("Llamada", 7), ("Fanfarria", 3), ("Bocanada", 3)):      # en los cortes solo queda el ahogo
        soplo(sec, cc, 13, 3, True, 1.0, cc, 0.6)
    for sec in ("Bocanada", "A pleno pulmón"):      # y justo antes de cada clímax, la bocanada
        c.evento("respiración", im.soplo(round(5.5 * pa, 3), True, 1.0, 9), c.inicio[sec] * 16 - 5.5, 0.62, dinamica=False, cruza=True)


def _pad(c):
    """Cuerdas de trance que se abren y se cierran a pulsos, muy abiertas: lo que queda del género debajo de los metales."""
    previo = None
    brillo = {"Respiro": 1700, "Bocanada": 3400, "Dúo": 1500, "Carrera": 3200, "A pleno pulmón": 3600}
    for cc in range(c.total):
        sec = c.seccion(cc)
        if sec not in brillo or (sec == "A pleno pulmón" and c.pos(cc) > 7):      # el final es de los metales solos
            previo = None
            continue
        voces = previo = voces_de(c.acordes[cc], previo, 58, 77, 3)
        dura = round(c.corto(cc * 16, 16) * c.paso + 0.25, 3)
        for j, midi in enumerate(voces):
            x = supersaw(midi, dura, 5, 0.16, float(brillo[sec]), 0.08, 0.25, j)
            puerta = {"Bocanada": PUERTA_TRANCE if c.pos(cc) < 4 else PUERTA_ANCHA, "Carrera": PUERTA_CARRERA, "A pleno pulmón": None if c.pos(cc) < 4 else PUERTA_ANCHA}.get(sec)
            if puerta:
                x = x * compuerta_ritmica(c.p, len(x), puerta)[:, None]
            c.evento("pad", x, cc * 16, 0.3, (j - 1) * 0.5)


def _acorde_metales(notas, dura=1.4):
    largo, sale = 0, []
    for m in notas:
        sale.append(0.5 * im.trombon(m, dura, 1.0, 2) if m < 66 else 0.42 * im.trompeta(m, dura, 1.0, 2))
        largo = max(largo, len(sale[-1]))
    y = np.zeros((largo, 2))
    for x in sale:
        y[:len(x)] += x
    return y


ARCO = lambda sec, i: {"Primer aire": 0.6, "Respiro": 0.35 if i % 2 == 0 else -0.35}.get(sec, 0.0)

TRAQUEA = Mundo(
    nombre="Respiratorio_Traquea_MarchaDelAire", base="Respiratorio_Traquea", titulo="La marcha del aire",
    idea="metales de cine y trance que pelean por no quedarse sin aire", forma=FORMA, tema=TEMA,
    protagonistas=(
        Frase("trombón", "trombón", vm.viento("trombon", 0.86, 3),
              mas(tema("Llamada", compases=(0, 1, 2, 3, 5), pasos=(0, 8), octava=-1), tema("Llamada", compases=(4,), pasos=(8, 16), octava=-1), tema("Despertar", compases=(2,), pasos=(0, 8), octava=-1),
                  tema("Apnea", octava=-1), tema("Exhala", compases=(2, 3), octava=-1)), tema=True),
        Frase("clarinete", "clarinete", vm.viento("clarinete", 0.84, 1, ARCO),
              mas(tema("Primer aire", "Respiro", "Dúo"), tema("Llamada", compases=(0, 1, 2, 3, 5), pasos=(8, 16)), tema("Llamada", compases=(4,), pasos=(0, 8)), tema("Llamada", compases=(6, 7)),
                  tema("Exhala", compases=(0, 1)), tema("Carrera", compases=(0, 2, 4, 6))), tema=True),
        Frase("trompetas", "trompeta", vm.viento("trompeta", 0.86, 2, lengua=lambda nt: nt.largo >= 3),
              mas(tema("Fanfarria", "Bocanada", "A pleno pulmón"), tema("Carrera", compases=(1, 3, 5, 7))), tema=True),
        Frase("octava", "trompeta", vm.viento("trompeta", 0.82, 2, lengua=lambda nt: nt.largo >= 3),
              mas(tema("Bocanada", compases=range(4), octava=-1), segunda(tema("Bocanada", compases=range(4, 8))), tema("A pleno pulmón", compases=range(8), octava=-1),
                  segunda(tema("A pleno pulmón", compases=range(8, 12))), tema("Llamada", compases=(6, 7), octava=-1))),
        Frase("flauta", "flauta", vm.viento("flauta", 0.84, 1), escrito(FLAUTA)),
        Frase("respuesta", "clarinete", vm.viento("clarinete", 0.9, 1), mas(escrito(RESPUESTA), escrito(CONTESTA))),
        Frase("tuba", "tuba", vm.viento("tuba", 0.86, 1), relativa(TUBA, 31, ESCALA)),
        Linea("sub", "sub", lambda c: sint_sub, relativa(TUBA, 31, ESCALA), puerta=0.9),
        Frase("bajo electro", "bajo electro",
              lambda notas, c: [(c.p.muestra(nt.inicio), bajo_pluck(nt.midi, round(nt.largo * c.paso * 0.8, 3), 1.3, 14.0) * np.float32(c.k(nt.inicio)))
                                for nt in notas if not c.pausado(nt.inicio)], relativa(CONTRATIEMPO, 31, ESCALA)),
    ),
    secundarios=(
        Acordes("coral", "trombón", lambda nt, d, v: im.trombon(nt.midi, d, v, 2, PAR(nt.pos)),
                {**{s: lambda i: ((0, 15, None),) for s in ("Despertar", "Exhala")}, "Llamada": lambda i: ((0, 15, None),) if i % 2 == 0 else ((0, 7, None), (8, 6, None, 0.55)),
                 "Respiro": lambda i: ((0, 15, None),) if i < 4 else ((0, 7, None), (8, 7, None))}, entre=(50, 65), n=3, vel=0.66, abre=0.5),
        Acordes("coral", "trombón", lambda nt, d, v: im.trombon(nt.midi, d, v, 2),
                {"Fanfarria": lambda i: ((0, 15, None, 0.7),) if i in (4, 5, 6) else ((4, 2, None, 0.8), (12, 2, None, 0.8)) if i % 4 != 3 else ((0, 6, None, 0.8), (8, 6, None, 0.75)),
                 "Bocanada": lambda i: ((0, 5.5, None, 0.75), (6, 1.6, None, 0.6), (8, 7.5, None, 0.7)) if i < 4 else ((0, 9.5, None, 0.75), (10, 1.6, None, 0.6), (12, 3.5, None, 0.7)),
                 "A pleno pulmón": lambda i: [(s, d, None, 0.75 if s in (0, 8) else 0.6) for s, d in ((0, 2), (3, 2), (6, 1.5), (8, 2), (11, 2), (14, 1.5))] if i < 4
                 else [(0, 15, None, 0.6)] if i < 8 else [(0, 7, None, 0.8), (8, 7, None, 0.8)] if i < 11 else [(0, 15, None, 0.8)]}, entre=(50, 65), n=3, abre=0.5),
        Acordes("maderas", "clarinete", lambda nt, d, v: im.clarinete(nt.midi, d, v, PAR(nt.pos)),
                {"Apnea": lambda i: ((0, max(2, 12 - 2 * i), None),) if i < 6 else (), "Dúo": lambda i: [(2 * k, 2, (v,), 0.7 if k % 4 == 0 else 0.55) for k, v in enumerate((0, 1, 2, 1, 0, 2, 1, 2) if i % 2 == 0 else (2, 1, 0, 1, 2, 0, 1, 0))]},
                entre=(58, 72), n=3, vel=0.6, abre=0.5),
        Textura("pad", _pad),
        Frase("contracanto", "trombón", vm.viento("trombon", 0.88, 3), escrito(DEBAJO)),
        Frase("llamadas", "trompeta", vm.viento("trompeta", 0.9, 1), escrito(LLAMADAS)),
        Acordes("golpes de metal", "trombón", lambda nt, d, v: im.trombon(nt.midi, d, v, 2),
                {"Llamada": lambda i: ((10, 1.6, None, 0.85), (13, 1.6, None, 0.8)) if i % 2 else (), "Bocanada": _golpes_de_metal,
                 "Carrera": lambda i: ((0, 1.6, None, 0.95), (3, 1.6, None, 0.85), (6, 1.6, None, 0.85), (10, 3, None, 0.8)) if i % 2 else (),
                 "Fanfarria": lambda i: ((6, 1.6, None, 0.85), (14, 1.6, None, 0.8)) if i % 4 != 3 else (),
                 "Apnea": lambda i: ((0, 1.5, None, 0.9),) if i in (0, 2, 4, 6, 7) else (),
                 "Despertar": lambda i: ((0, 3, None, 0.75),) if i % 2 == 0 else (),
                 "A pleno pulmón": lambda i: _golpes_de_metal(i) if i in (4, 5) else ((0, 3, None, 0.9), (8, 3, None, 0.8)) if i in (8, 9, 10) else ()}, entre=(46, 62), n=3, abre=0.5),
        Acordes("arpegio", "arpegio trance", lambda nt, d, v: pluck_trance(nt.midi, 0.16) * np.float32(v),
                {"Carrera": lambda i: [(k, 1, (v,), 0.9 if k % 4 == 0 else 0.6) for k, v in enumerate((0, 1, 2, 3, 2, 1, 2, 3) * 2)],
                 "Bocanada": lambda i: [(k, 1, (v,), 0.9 if k % 4 == 0 else 0.6) for k, v in enumerate((0, 1, 2, 3, 2, 1, 2, 3) * 2 if i < 4 else (3, 1, 2, 0, 3, 1, 2, 0, 3, 2, 3, 1, 3, 0, 3, 1))],
                 "Dúo": lambda i: [(2 * k, 2, (v,), 0.6) for k, v in enumerate((0, 1, 2, 3, 2, 1, 2, 3))],
                 "A pleno pulmón": lambda i: [(k * 4 / 3, 1.2, (v,), 0.9 if k % 3 == 0 else 0.6) for k, v in enumerate((3, 2, 1, 0, 1, 2, 3, 2, 1, 0, 1, 2))] if i < 8 else ()}, entre=(67, 82), n=4, abre=0.55),
    ),
    percusion=(
        Golpes("bombo", "bombo", fijo(bombo("trance")), {
            "Primer aire": ("", "X.......x.......", "X...............", "X.......x..x...."), "Despertar": ("X...............", "X.......x.......", "X.......x.......", "X..x..X...X..x.."),
            "Llamada": ("X..x..X...X.....", "X..x..X...x..X..", "X..x..X...X..x..", "X..x..X..X......", "X...X..X..X..X..", "X..X....X.X.....", "X...X..X..X.X...", "X..X..X..X..X..."),
            "Fanfarria": ("X..X..X...X..X..", "X..X..X...X...X.", "X..X..X...X..X..", "X.....X.X.......", "X...X...X..X..X.", "X...X..X..X...X.", "X...X...X..X..X.", "X...X...X.X.XX.."),
            ("Respiro", 4): "X.......X.......", ("Respiro", 5): "X.......X.......", ("Respiro", 6): "X...X...X...X...",
            ("Respiro", 7): "X.X.X.X.........", "Bocanada": ("X...X...X...X...", "X...X...X..X..X.", "X...X...X...X.X.", "X...X...X.X.....", "X..X..X.X...X...", "X...X..X..X.X.X.", "X..X..X.X..X..X.", "X...X...X.X....."), "Dúo": ("X.........x.....", "X.............x.", "X......x..x.....", "X.....x.......x."),
            "Carrera": ("X...X...X...X...", "X..X..X...X..X..", "X...X...X...X..X", "..X.X...X...X...", "X...X...X...X...", "X...X..X..X.X...", "X...X...X.X.X.X.", "X..X..X..X..XXXX"),
            "Apnea": ("X..x....X.......", "X..x......x.....", "X..x............", "X.....x.........", "X...............", "X...............", "x...............", "X" + "." * 15),
            "A pleno pulmón": ("X..X..X.X..X..X.", "X..X..X...X.X...", "X..X..X.X..X..X.", "X...X..X..X.X.X.", "X.X...X...X..X..", "X..X..X...X.X.X.", "X..X..X.X..X.X..", "X.X.X.X.X..X..XX",
                               "X.....x...X.....", "X.........X..x..", "X.....x...X..X..", "X..............."), "Exhala": ("X..x..X...X.....", "X..x..X.........", "X...............", "")}, bombo=True),
        Golpes("bocanada", "golpe de aire", lambda v, k: im.golpe_aire(v, k % 5), {
            ("Primer aire", 3): "............o...", "Despertar": ("", "", "............o...", "....x.......x..o"),
            "Llamada": ("....X.......X...", "....X.......X..o", "....X.....o.X...", "....X...X.......", "....X..o....X.o.", "....X.......X.xx", "....X..o....X...", "....X..X..X....."),
            "Fanfarria": ("....X.......X...", "....X..o....X...", "....X.......X.o.", "....X...X.....oo", "....X..o....X..o", "....X.....o.X...", "....X..o....X.oo", "....X...X...XXXX"),
            "Respiro": ("........o.......", "........x......."), ("Respiro", 6): "....X.......X...", ("Respiro", 7): "....X...........",
            "Bocanada": ("....X..o....X...", "....X.......X.o.", "....X.....o.X...", "....X...X.X.....", "....X..o....X..o", "....X.......X.xx", "....X..o..o.X...", "....X..X..X....."), "Dúo": ("", "............o..."),
            "Carrera": ("....X.......X...", "....X...X.......", "....X..o....X...", "....X.......X.oo", "....X.....o.X...", "....X..X....X...", "....X.x.....X.x.", "....X..X..X.XXXX"),
            "A pleno pulmón": ("....X.......X..o", "....X....o..X...", "....X..o....X.o.", "....X.....o.X.xx", "....X.......X...", "....X..o..o.X...", "....X...o...X..o", "....X...X.X.XXXX",
                               "........X.......", "........X.....o.", "........X...x.xx", ""), "Exhala": ("....x.......x...", "....x...........", "", "")}),
        Golpes("válvulas", "válvula", lambda v, k: im.valvula(v, k % 5), {
            "Primer aire": ("", "", "o...o...o...o...", ENTRA), "Despertar": ("-...-...o...o...", "o...o...-...-...", ENTRA, SALE), "Llamada": (ENTRA, SALE),
            "Fanfarria": ("x...x...x...x...", "x...x...x...x.x.", "x.x.x.x.x.x.x.x.", "x.x.x.x.x.......", "x..xx..xx..xx..x", "x..xx..xx.xxx.x.", "x..xx..xx..xx..x", "x.xxx.xxxxxxxxxx"), "Respiro": ("-...-...o...o...", "o...o...-...-..."), ("Respiro", 6): ENTRA,
            ("Respiro", 7): "x.x.xxxx........", "Bocanada": ("x.xxx.xxx.xxx.xx", "x.xxx.xxx.xxx.x.", "xxx.xxx.xxx.xxx.", "x.xxx.xxx.......", "x.xx.xx.x.xx.xx.", "x.xx.xx.x.xx.xxx",
                         "xx.xx.xx.xx.xx.x", "x.xx.xx........."), "Dúo": ("o..o..o.o..o..o.", "o..o..o...o..o.."),
            "Carrera": ("xoxoxoxoxoxoxoxo", "x...x...x.x.xxxx", "xoxoxoxoxoxoxoxo", "..x.x.x.x.x.x.x.", "xxoxxoxxoxxoxxox", "x..x..x..x..x..x", "xxoxxoxxoxxoxxox", "x.x.x.x.xxxxxxxx"), "Apnea": ("x...x...x...x...", "x...x...x...x...", "x.....x.....x...", "x.......x.......",
                                                                        "x.......x.......", "x...............", "x...............", ""),
            "A pleno pulmón": ("x.x.x.x.x.x.x.x.", "x.x.x.xxx.x.x.x.", "x.x.x.x.x.x.x.xx", "xxx.x.xxx.x.xxx.", "x.xxx.x.x.xxx.x.", "x.x.xxx.x.x.xxx.", "x.xxx.xxx.xxx.xx", "xxxxxxxxxxxxxxxx",
                               "x...x...x...x...", "x...x...x...x.x.", "x...x...x.x.x.x.", ""),
            "Exhala": (ENTRA, SALE, "-...-...-.......", "")}, zigzag=0.35),
        Golpes("fuelle", "fuelle", lambda v, k: im.soplo(0.62, k % 2 == 0, v, k % 5), {
            ("Despertar", 1): "x.......o.......", "Respiro": ("X.......X.......", "X...x...X...x..."), ("Respiro", 6): "X...X...X...X...",
            ("Respiro", 7): "X..X..X.........", "Dúo": ("x.......x.......",), ("Exhala", 2): "x.......o......."}, zigzag=0.25),
        Golpes("fuelle", "jadeo", lambda v, k: im.soplo(0.24, True, v, k % 5), {"Apnea": (      # el aire no llega: cada vez más seguido y más corto
            "", "............x...", "....x.......x...", "....x.....x...x.", "x...x...x...x...", "x..x..x..x..x...", "x.x.x.x.x.x.x...", "")}, zigzag=0.2),
        Golpes("anillos", "anillos", lambda v, k: im.valvula(v, 4 - k % 5), {      # los anillos de la tráquea, recorridos de corrido
            ("Llamada", 3): "." * 16 + "xoxoxoxoxxxx....", ("Bocanada", 3): "." * 16 + "xoxoxoxoxxxx....", ("Carrera", 3): "." * 16 + "xoxoxoxoxoxoxoxo",
            ("Dúo", 3): "." * 16 + "ooooxxxxoooo....", ("Exhala", 0): "xoxoxoxo" + "." * 24}, zigzag=0.7),
    ),
    motivo=INHALA,
    registro={"trompeta": (54, 91), "trombón": (43, 74), "tuba": (29, 55), "sub": (29, 55), "clarinete": (57, 91), "flauta": (62, 96),
              "bajo electro": (31, 55), "arpegio trance": (67, 91)},
    ambiente=(
        Textura("respiración", _respira),
        Acordes("flautas lejanas", "flauta", lambda nt, d, v: flauta(nt.midi, 0.24) * np.float32(v),
                {s: lambda i, f=f: [(paso, 2, (v,), g) for paso, v, g in f[i]] for s, f in LEJOS.items()}, entre=(67, 84), n=4),
        Frase("tubo lejano", "tuba", vm.viento("tuba", 0.6, 1, lambda sec, i: 0.4 if i % 2 == 0 else -0.4), relativa(TUBO, 43, ESCALA)),
        Golpes("válvulas lejanas", "válvula", lambda v, k: im.valvula(v, k % 5),
               {"Llamada": ("..o...o...o..oo.", "..o...o..o......"), "Fanfarria": ("o..o..o.o..o..o.", "..o..o..o..o....", "o..o..o.o..o.oo."), "Respiro": ("....o.......o...", ""),
                "Bocanada": ("o.o...o.o.o...o.", "..o.o...o.oo...."), "Dúo": ("..o.....o.......", "......o.....o..."), "Carrera": ("o.o.o.o.o.o.o.o.", "o..o..o..o..o.o."),
                "A pleno pulmón": ("o..o..o.o..o..o.", "..oo..o...oo..o.")}, zigzag=0.5),
    ),
    climax=(
        Transicion("Llamada", "llegadas", lambda s: im.soplo(s, True, 0.9, 7), 8.0, 0.3),
        Transicion("Fanfarria", "llegadas", lambda s: im.soplo(s, True, 0.95, 4), 6.0, 0.35,
                   golpe=lambda: [(_acorde_metales((43, 50, 55, 58)), 0.55), (golpe_grave(31, 1.2, 3), 0.25)]),
        Transicion("Bocanada", "llegadas", lambda s: im.soplo(s, True, 1.0, 9), 5.5, 0.5,
                   golpe=lambda: [(_acorde_metales((46, 53, 62, 70, 74, 77)), 0.6), (golpe_grave(34, 1.6, 3), 0.3), (im.soplo(1.6, False, 1.0, 3), 0.3)],
                   redoble=lambda v, k: im.golpe_aire(v, k % 5), patron=("x.......x.......", "x..x..x.x..x..x.", "x..x..x.x..x..x.", "xxxxxxxx........"), g_redoble=0.5),
        Transicion("Carrera", "llegadas", lambda s: im.soplo(s, True, 1.0, 2), 12.0, 0.4,
                   redoble=lambda v, k: im.valvula(v, k % 5), patron=("....x...x.x.xxxx",), g_redoble=0.5, golpe=lambda: [(golpe_grave(31, 1.0, 5), 0.25)]),
        Transicion("Apnea", "llegadas", golpe=lambda: [(im.soplo(2.2, False, 1.0, 1), 0.45), (golpe_grave(31, 1.6, 2), 0.3)]),
        Transicion("A pleno pulmón", "llegadas", lambda s: im.soplo(s, True, 1.0, 9), 7.0, 0.6,
                   golpe=lambda: [(_acorde_metales((46, 53, 58, 65, 70, 74), 1.8), 0.7), (golpe_grave(34, 2.0, 3), 0.35), (im.soplo(2.0, False, 1.0, 3), 0.3)]),
        Transicion("Exhala", "llegadas", golpe=lambda: [(im.soplo(3.0, False, 0.9, 6), 0.3)]),
    ),
    mesa={
        # Melodía: cada protagonista tiene su sitio
        "trompetas": Canal(M, 0.0, (330, 13000), ((1100, 1.5, 0.9), (3200, 1.5, 1.0)), pan=0.04, sala=-15, eco=-24, tema=True),
        "trombón": Canal(M, 0.0, (150, 7000), ((450, 1.5, 0.9), (1600, 2.0, 0.9)), pan=-0.18, sala=-15, tema=True),
        "clarinete": Canal(M, -0.5, (250, 9000), ((1500, 1.5, 0.9),), pan=0.18, sala=-13, eco=-20, tema=True),
        "octava": Canal(M, -4.0, (260, 8000), pan=-0.22, sala=-15),
        "flauta": Canal(M, -4.0, (520, 13000), pan=-0.38, sala=-10, eco=-18),
        "respuesta": Canal(M, -4.0, (400, 9000), pan=0.45, sala=-12),
        # Armonía
        "coral": Canal(R, -5.0, (165, 3500), ((800, -2.5, 0.8),), ancho=1.4, sala=-13, cede=4),
        "maderas": Canal(R, -6.0, (230, 4000), ancho=1.5, sala=-11, cede=4),
        "pad": Canal(R, -7.5, (380, 9000), ((1200, -3.0, 0.7), (6000, 2.0, 0.8)), ancho=1.6, sala=-14, bombeo=0.5, cede=5),
        "contracanto": Canal(R, -4.0, (150, 5000), ((420, 2.0, 0.9),), pan=-0.3, sala=-14, cede=2),
        # Bajo: la tuba pone el carácter y el sub, el peso
        "tuba": Canal(B, -2.0, (70, 1800), ((240, 1.5, 0.9), (700, -2.0, 0.8)), ancho=0.0, sala=-24, bombeo=0.35, cede=4),
        "sub": Canal(B, -5.0, (32, 95), ancho=0.0, sala=None, bombeo=0.6),
        "bajo electro": Canal(B, -4.0, (75, 3200), ((900, -3.0, 0.8),), ancho=0.0, sala=None, bombeo=0.7, cede=5),
        # Percusión
        "bombo": Canal(P, 2.0, (34, 7000), ((55, 1.5, 1.0), (280, -4.0, 0.9)), ancho=0.0, sala=None, pico=15),
        "bocanada": Canal(P, -1.0, (190, 16000), ((220, 1.5, 1.0), (8000, 3.0, 0.6)), pan=-0.05, sala=-16, cede=2, pico=15),
        "válvulas": Canal(P, -6.5, (1100, 16500), ((4000, 3.0, 0.8), (9000, 6.0, 0.6)), sala=-22, cede=2),
        "fuelle": Canal(P, -6.0, (350, 9000), sala=-16, cede=3),
        "anillos": Canal(P, -6.5, (700, 14000), sala=-14),
        # Combate
        "llamadas": Canal(C, -2.0, (420, 11000), pan=0.55, sala=-9, eco=-14, cede=2),
        "golpes de metal": Canal(C, -1.0, (130, 5500), ((1700, 2.0, 0.9),), pan=-0.12, ancho=1.3, sala=-16, cede=4),
        "arpegio": Canal(C, -4.5, (900, 16000), ((5000, 2.0, 0.8), (9000, 3.0, 0.6)), ancho=1.4, sala=-16, eco=-16, bombeo=0.4, cede=5),
        "llegadas": Canal(C, 0.0, (36, 13000), ((300, -2.0, 0.8),), sala=-13, cruza=True, pico=15),
        # Ambiente
        "respiración": Canal(A, -6.0, (260, 12000), ancho=1.3, sala=-12, cede=4),
        "tubo lejano": Canal(A, -9.0, (65, 900), ancho=0.6, sala=-10),
        "flautas lejanas": Canal(A, -6.5, (500, 11000), pan=-0.35, ancho=1.2, sala=-5, eco=-12, cede=4),
        "válvulas lejanas": Canal(A, -8.5, (900, 12000), sala=-6),
    },
    espacio=Espacio(
        salas={A: (2.6, 6000), R: (2.0, 5500), M: (1.7, 7500), B: (0.5, 1500), P: (0.7, 8000), C: (1.4, 7500)},
        resonancias=((588, 0.3, 2), (1174, 0.25, 3), (1764, 0.2, 3), (2640, 0.15, 3)), eco=3, bombeo=0.13),
    cortes={("Llamada", 3): "#######.", ("Llamada", 7): "#######.", ("Fanfarria", 3): "#######.", ("Bocanada", 3): "#######.", ("Bocanada", 7): "######.#",
            ("Carrera", 1): "####.###", ("Carrera", 3): ".#######", ("Fanfarria", 1): "#######."},
    filtros={R: ({"Respiro": (1.0, 0.5), "Apnea": (1.0, 0.1)}, 420.0, 2.0), B: ({"Respiro": (1.0, 0.6), "Apnea": (1.0, 0.3)}, 160.0, 1.4),
             P: ({"Respiro": (1.0, 0.7), "Apnea": (1.0, 0.25)}, 700.0, 1.3)},
)
