"""
ESTÓMAGO: LA CÁMARA CORROSIVA (128 BPM, Re menor). Versión 2: 72 compases, 2 min 15 s.

La idea sigue siendo la contracción: cinco golpes cada vez más juntos (5-4-3-2-2) y el compás siguiente al revés. Ahora también
la canción se contrae: las secciones se aprietan hasta el clímax.

    Goteo 4        la entrada de siempre
    Contracción 8  el tema en la voz ácida                                             (de la canción de partida)
    La tripa 8     NUEVO: los tubos preguntan abajo y el ácido contesta arriba
    Descubrimiento 8   la segunda parte, con su pausa                                  (de la canción de partida)
    La cámara 8    NUEVO: se espera el clímax y se abre un vacío: el tema, lentísimo, en yunques y tubos
    Corrosión 8    NUEVO: segundo tema, nacido de los tres golpes de yunque (3-3-2)
    Se cierra 8    NUEVO: frases de 40, 32, 24, 16 y 16 pasos: cada una empieza antes de lo que se espera
    Clímax 8       el tema con todo                                                    (de la canción de partida)
    Los dos temas 8    NUEVO: el segundo tema arriba y el primero, al doble de lento, en el órgano de tubos
    Suelta 4       la salida de siempre                                                (de la canción de partida)
"""
import numpy as np

import instrumentos_mundos as im
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import (Acordes, Golpes, Linea, Motivo, Mundo, Seccion, Textura, Transicion, Voz, corto, escrito, fijo, relativa,
                          tema)
from generar_musica_adaptativa import SR, bombo, burbuja, golpe_grave, vapor
from mesa_mundos import Canal, Espacio

ESCALA = {2, 4, 5, 7, 9, 10, 0}
APRIETA, SUELTA = "X....x...x..x.X.", "X.x.x..o...o...."
TRES = Motivo((0, 3, 6), (3, 3, 6), "R! R 5!")

FORMA = (
    Seccion("Goteo", "Intro", 4, de=0, fuerza=(0.72, 0.9)),
    Seccion("Contracción", "A", 8, de=4, fuerza=(0.84, 0.9)),
    Seccion("La tripa", "A", 8, "Dm C Bb A Gm F Eb A", fuerza=(0.82, 0.92)),
    Seccion("Descubrimiento", "B", 8, de=12, fuerza=(0.82, 0.98), pausa=(7, 8, 16)),
    Seccion("La cámara", "B", 8, "Dm Dm Bb Bb Gm Gm Eb A", fuerza=(0.72, 0.86)),
    Seccion("Corrosión", "A", 8, "Dm Eb Dm C Dm Eb Bb A", fuerza=(0.94, 1.0)),
    Seccion("Se cierra", "B", 8, "Gm Gm Gm,Bb Bb Bb,C C Eb A", fuerza=(0.78, 1.0), pausa=(7, 8, 16)),
    Seccion("Clímax", "Clímax", 8, de=20, fuerza=(1.0,)),
    Seccion("Los dos temas", "Clímax", 8, "Dm F Gm A Bb C Dm A", fuerza=(1.0,)),
    Seccion("Suelta", "Resolución", 4, de=28, fuerza=(0.95, 0.75)),
)

TEMA = {
    "La tripa": (      # los tubos preguntan en el primer tiempo (ver LLAMADA); el ácido contesta en los otros tres
        "r/4 A5/2! A5/1 G5/1 F5/2 E5/2 D5/4", "r/4 G5/2! G5/1 F5/1 E5/2 D5/2 C5/4",
        "r/4 F5/2! F5/1 E5/1 D5/2 F5/2 Bb5/4", "A5/6! G5/2 E5/4 C#5/4",
        "r/4 Bb5/2! Bb5/1 A5/1 G5/2 F5/2 D5/4", "r/4 A5/2! A5/1 G5/1 F5/2 E5/2 C5/4",
        "G5/4! Bb5/4 Eb6/6^ D6/2", "C#6/4! A5/2 E5/2 A5/4 r/4"),
    "La cámara": (     # el tema de la Contracción, al doble de lento
        "D5/4! r/2 D5/2 A5/8!", "G5/4 F5/4 E5/4 F5/4", "D5/8! A4/8", "r/8 F5/4 D5/4",
        "D5/4! r/2 G5/2 D6/8!", "C6/4 Bb5/4 A5/4 G5/4", "Bb5/8 G5/8", "A5/4 r/2 A5/2 E5/4 C#5/4"),
    "Corrosión": (     # segundo tema: 3-3-2, una nota que insiste, la de arriba que la muerde y la caída
        "A5/3! A5/3 Bb5/2 A5/2 F5/2 D5/4", "G5/3! G5/3 A5/2 G5/2 Eb5/2 Bb4/4",
        "A5/3! D6/3 C6/2 A5/2 F5/2 D5/4", "E5/3! G5/3 C6/2 A5/2 G5/2 E5/4",
        "D6/3! D6/3 Eb6/2 D6/2 A5/2 F5/4", "Bb5/3! Bb5/3 C6/2 Bb5/2 G5/2 Eb5/4",
        "F5/2 Bb5/2 D6/4! C6/2 Bb5/2 A5/2 Bb5/2", "C#6/6! E6/2 A5/8"),
    "Se cierra": (     # el arranque del tema, cada vez más arriba y antes de lo esperado: entra en los pasos 0, 40, 72, 96 y 112
        "G5/2! r/1 G5/1^ D6/4 C6/2 Bb5/2 A5/2 Bb5/2", "G5/6 r/2 A5/2 Bb5/2 C6/2 D6/2",
        "D6/8 F5/2! r/1 F5/1^ D6/4", "C6/2 Bb5/2 A5/2 Bb5/2 F5/6 r/2",
        "A5/2 Bb5/2 C6/2 D6/2 G5/2! r/1 G5/1^ E6/4", "D6/2 C6/2 Bb5/2 C6/2 E6/8",
        "G5/2! r/1 G5/1^ Eb6/4 D6/2 C6/2 Bb5/2 G5/2", "A5/2! r/1 A5/1^ E6/4! r/8"),
    "Los dos temas": (      # el segundo tema, en lo alto
        "D6/3! D6/3 F6/2 D6/2 A5/2 F5/4", "C6/3! C6/3 D6/2 C6/2 A5/2 F5/4",
        "Bb5/3! D6/3 F6/2 D6/2 Bb5/2 G5/4", "C#6/3! C#6/3 D6/2 C#6/2 A5/2 E5/4",
        "D6/3! F6/3 D6/2 C6/2 Bb5/2 D6/4", "E6/3! E6/3 F6/2 E6/2 C6/2 G5/4",
        "F6/6! E6/2 D6/4 A5/4", "E6/6! C#6/2 E6/4 A5/4"),
}
ABAJO = {"Los dos temas": (      # el primer tema, al doble de lento, debajo del segundo
    "D4/4! r/2 D4/2 A4/8!", "G4/4 F4/4 E4/4 F4/4", "G4/4! r/2 G4/2 D5/8!", "C#5/4 A4/4 E4/4 A4/4",
    "D4/4! r/2 D4/2 Bb4/8!", "C5/4 Bb4/4 G4/4 E4/4", "F4/4! r/2 F4/2 D5/8!", "C#5/8 E5/8!")}
CONTRA = {"Descubrimiento": ("A4/16", "G4/16", "G4/8 F4/8", "F4/16", "A4/16", "C5/8 E5/8", "D5/16", "C#5/8 r/8")}
LLAMADA = {"La tripa": ("R! r R 5 r r r r r r r r r r r r",) * 3 + ("R! r R 5 r r r r r r r r R 5 R+12 r",)
           + ("R! r R 5 r r r r r r r r r r r r",) * 2 + ("R! r r r 5 r r r R+12 r r r r r r r", "R! r R 5 r r r r r r R r R 5 R+12! r")}

BAJO = {
    "Goteo": ("R! - - - r r r r r r r r r r r r", "R! - r r r r r r r r R^ R+12 r r r r", "R! - - - r r r r r r r r r r r r",
              "R! r r r r R r r R r r R r R 5 7"),
    "Contracción": ("R! r R r r R+12!^ R r r 7 r r R! r r r", "R! r r r r r R r r 3!^ 5 r r r R 7",
                    "R! r R r r R+12!^ R r r 5 r r 3! r 5 r", "R! r r 5 r r R r r r R+12!^ 7 5 r 3 r",
                    "R! r r R r r R+12! r R r r 7^ 5 r r r", "R! r R r 3 r 5 r r r R! r r 3 5 7",
                    "R! r r R+12!^ R r r r 3 r r 5^ R r R+12 r", "R! R r 3 r 5 r r 7! r 5 3 R r 7 5"),
    "La tripa": ("R! r R 5 r r r r r r r r r r 5 7", "R! r R 5 r r r r r r r r R r r r", "R! r R 5 r r r r R r r r r r R+12 r",
                 "R! r R 5 r r r r r r r 5 R r 5 7", "R! r R 5 r r r r 3 r r r 5 r r r", "R! r R 5 r r r r r r R r r r 3 5"),
    ("La tripa", 6): "R! - - - r r r r R - - - r r r r", ("La tripa", 7): "R! r R 5 r r r r R! r 5 r R 3 5 7",
    "Descubrimiento": ("R! - - - - - r r R^ - 5 - r r R+12 -", "R! - - - - - r r 5 - - - R r 7 r"),
    ("Descubrimiento", 6): "R! r R r R r R r R! r R r R r R r", ("Descubrimiento", 7): "R! r R r 5 r R+12 r r r r r r r r r",
    "La cámara": ("R! - - - - - - - - - - - - - r r", "R! - - - - - - - - - r r 5^ - R+12 -"),
    ("La cámara", 7): "R! - - - - - r r R r r R r R 5 7",
    "Corrosión": ("R! r r R! r r 2 r R r r 5 R r 7 r", "R! r r R! r r 5 r R r r 3 r 5 r R+12"),
    ("Corrosión", 7): "R! r R r R r R r R! R r 5 r 7 R+12 r",
    "Se cierra": "R! r R r R r R r R r R r R r R r", ("Se cierra", 7): "R! R R R R+12! r r r r r r r r r r r",
    "Clímax": ("R! R R+12 r R 5^ R+12 r R! R r 5 R r R+12 7", "R! R r R+12 r R 5^ R+12 R! r 3!^ 5 R r R+12 r"),
    ("Clímax", 7): "R! R r 3 r 5 R+12! r 7! r 5 3 R! R+12 7 5",
    "Los dos temas": ("R! r R R+12 r R R r R! r R R+12 r 5 7 r", "R! r R R+12 r R R r R! r 5 R r 3 5 r", "R! r r R r r R+12! r R r r 5 r r R+12 r",
                      "R! r R R+12 r 5 r 3 R! r R R+12 r 5 r 7", "R! r R r R+12 r R r 5! r 5 r 3 r 5 r", "R! r R R+12 r R 5 r R! r 3 r 5 r 7 R+12",
                      "R! r r R+12! r r R r R! r r R+12! r 5 3 r"),
    ("Los dos temas", 7): "R! R R+12 R R! R R+12 R R! R 5 7 R+12! 7 5 3",
    "Suelta": ("R! r R r r r R r r r r r r r R r", "R! - - - - - r r r r r r r r r r", "R! - - - - - - - r r r r r r r r",
               "R! - - - - - - - 5 - - - r r r r"),
}


def oleada(c, valores, monto):
    """Cuánto abre un filtro: lo que pide cada sección más una contracción cada dos compases."""
    f, n = c.curva(valores), c.total / 2
    return lambda x: f(x) + monto * (0.5 - 0.5 * np.cos(2 * np.pi * n * x))


def _contesta(i):
    """El rugido contesta donde el tema respira."""
    return {1: [(6, 2, "R", 2)], 3: [(12, 3, "R", 1)], 5: [(6, 2, "3", 2)], 7: [(8, 6, "5-12", 4)]}.get(i, [])


RUGIDO = {"Contracción": _contesta,
          "La tripa": lambda i: [(0, 2, "R!", 3), (2, 1, "R", 3), (3, 2, "5", 3)] if i != 6 else [(0, 14, "R", 1)],
          "Descubrimiento": lambda i: [(10, 5, "R", 1)] if i % 2 else [],
          "La cámara": lambda i: [(8, 7, "R", 4)] if i % 2 else [(10, 3, "5-12", 2)] if i in (2, 6) else [],
          "Corrosión": lambda i: [(12, 2, "R", 3), (14, 2, "5", 3)] if i % 2 else [],
          "Se cierra": lambda i: [(0, 15, "R", 1)] if i in (3, 5, 6) else [],
          "Clímax": lambda i: [(2, 2, "R", 2), (6, 2, "3", 2), (10, 2, "R", 3)] if i % 2 == 0 else [(13, 3, "5-12", 4)],
          "Los dos temas": lambda i: [(0, 4, "R!", 0), (8, 7, "5" if i % 2 else "R", 1)]}
AGUDO = {     # la segunda 303: contesta en los huecos, a la derecha y arriba
    "Contracción": ("", "r r r r r r r r r r r r r r r r", "", "r r r r r r r r r r r r R+12! 5 3 R"),
    ("Contracción", 5): "r r r r r r R+12! 7 r r r r r r r r",
    "Corrosión": ("r r r r r r r r r r r r R+12! R 5 R+12", "r r r r r r r r r r r r 5! R 3 5"),
    "Los dos temas": ("R r 5 r R+12! r 5 r R r 5 r R+12! r 3+12 r", "R r 5 r R+12! r 5 r 3 r 5 r R+12! r 7 r"),
}


def _tripa(i):
    """Burbujas afinadas: suben mientras aprieta y bajan cuando suelta."""
    pasos = zip((0, 5, 9, 12, 14), (0, 1, 2, 3, 4)) if i % 2 == 0 else zip((0, 2, 4, 7, 11), (4, 3, 2, 1, 0))
    return [(s, 2, (v,), 0.9 if s == 0 else 0.62) for s, v in pasos]


BURBUJAS = {     # el pulso de cada sección al explorar: (paso, largo, voz, fuerza)
    "Goteo": lambda i: [(s, 2, (v,), 0.7) for s, v in (((0, 0), (9, 2)), ((4, 1), (11, 2)), ((0, 2), (7, 1)), ((2, 0), (5, 1), (9, 2), (12, 1)))[i]],
    "Contracción": _tripa,
    "Descubrimiento": lambda i: [(s + 2 * (i % 2), 2, (v,), 0.8 if s == 0 else 0.6) for s, v in ((0, 0), (4, 1), (8, 2), (12, 1))],
    "Corrosión": lambda i: [(s, 2, (v,), 0.85 if s in (0, 8) else 0.6) for s, v in zip((0, 3, 6, 8, 11, 14), (0, 1, 2, 2, 1, 0) if i % 2 else (0, 1, 2, 0, 1, 2))],
    "Se cierra": lambda i: [(16 * k / (2 + i), 1.5, (k % 3,), 0.5 + 0.05 * i) for k in range(2 + i)],      # una burbuja más en cada compás
    "Clímax": lambda i: [(s / 2, 1, v, f) for s, _, v, f in _tripa(i)] + [(8 + s / 2, 1, v, f) for s, _, v, f in _tripa(i + 1)],
    "Los dos temas": lambda i: [(k * 8 / 3, 2, ((k + i) % 3,), 0.8 if k % 3 == 0 else 0.6) for k in range(6)],
    "Suelta": lambda i: [(s, 2, (v,), 0.7 - 0.12 * i) for s, v in ((0, 2), (5, 1), (9, 0), (14, 1))[:4 - i]],
}


def _fondo(c):
    n = c.p.n
    x = 0.8 * im.lecho_acido(n, 1, c.total // 2) + 0.7 * im.metal_que_cruje(n, 1, c.total // 2)
    c.continua("fondo", (x.T * (0.5 + 0.5 * c.e_pausa)).T)
    c.continua("fondo", im.lluvia_burbujas(n, 1, int(1.5 * n / SR), 160, 620, racimo=4), 0.45)


def _lejos(c):
    """Cosas que pasan en algún rincón: una lámina que se dobla, una cadena que se arrastra."""
    for k, (sec, cc, paso) in enumerate((("Contracción", 3, 8), ("Descubrimiento", 2, 12), ("La cámara", 1, 4), ("La cámara", 5, 8),
                                         ("Corrosión", 3, 12), ("Se cierra", 1, 8), ("Los dos temas", 5, 4), ("Suelta", 1, 8))):
        s = c.compases_de(sec, (cc,))[0] * 16 + paso
        c.evento("lejos", im.lamina(0.35, k % 4, 2.2) if k % 2 else im.cadena(0.6, k % 6, 0.6), s, 0.8, -0.6 if k % 2 else 0.6)


AMORTIGUA = np.float32(0.9)

ESTOMAGO = Mundo(
    nombre="Digestivo_Estomago_CamaraCorrosiva", base="Digestivo_Estomago", titulo="La cámara corrosiva",
    idea="acid industrial: una fábrica viva que aprieta y suelta", forma=FORMA, tema=TEMA,
    protagonistas=(
        Linea("ácido", "ácido",
              lambda c: im.sint_corrosivo(c.p, oleada(c, {
                  "Goteo": 0.25, "Contracción": 0.42, "La tripa": 0.48, "Descubrimiento": (0.45, 0.62), "Corrosión": (0.62, 0.74),
                  "Se cierra": (0.45, 0.85), "Clímax": 0.76, "Los dos temas": 0.82, "Suelta": (0.5, 0.3)}, 0.14),
                                          420.0, 3600.0, q=5.0, dist=2.0, caida=0.17, garganta=0.35, abajo_octava=0.10),
              tema("Goteo", "Contracción", "La tripa", "Descubrimiento", "Corrosión", "Se cierra", "Clímax", "Los dos temas", "Suelta"),
              tema=True),
        Voz("yunque solo", "yunque", lambda nt, d, v: im.yunque(nt.midi, v, nt.i % 3, 1.7), tema("La cámara"), vel=0.8, tema=True),
        Voz("yunque solo", "tubo", lambda nt, d, v: im.tubo_hueco(nt.midi, v, nt.i % 3), tema("La cámara", octava=-1), 0.8, vel=0.8),
        Voz("yunque", "yunque", lambda nt, d, v: im.yunque(nt.midi, v, nt.i % 3, 0.8),
            lambda c: [nt for nt in tema("Clímax", octava=-1)(c) if nt.acento], vel=0.85),
        Voz("llamada", "tubo", lambda nt, d, v: im.tubo_hueco(nt.midi, v, nt.i % 3), relativa(LLAMADA, 43, ESCALA), vel=0.82),
        Voz("llamada", "tubo", lambda nt, d, v: im.yunque(nt.midi + 12, v, nt.i % 3, 0.5), relativa(LLAMADA, 43, ESCALA), 0.35, vel=0.8),
        Voz("órgano solo", "órgano de tubos", lambda nt, d, v: vm.tubo_soplado(nt.midi, d, v, 0), escrito(ABAJO), vel=0.82, tema=True),
        Linea("bajo ácido", "bajo ácido",
              lambda c: im.sint_corrosivo(c.p, oleada(c, {
                  "Goteo": 0.05, "Contracción": 0.25, "La tripa": 0.3, "Descubrimiento": (0.3, 0.5), "La cámara": (0.02, 0.2),
                  "Corrosión": 0.46, "Se cierra": (0.2, 0.7), "Clímax": 0.55, "Los dos temas": 0.55, "Suelta": (0.35, 0.05)}, 0.22),
                                          130.0, 2200.0, q=8.0, dist=2.4, caida=0.12, garganta=0.32), relativa(BAJO, 36, ESCALA, ("Goteo",)),
              puerta=0.62),
    ),
    secundarios=(
        Acordes("hierro", "dron de hierro",
                lambda nt, d, v: im.dron_metal(nt.midi, d, v, {"Clímax": 0.8, "Corrosión": 0.7}.get(nt.seccion, 0.4),
                                               0.8 if nt.voz == 0 else 0.1, nt.voz),
                {"Goteo": None, "Contracción": None, "Descubrimiento": None, "Suelta": None,
                 "Corrosión": lambda i: ((0, 2, None, 0.9), (3, 2, None, 0.8), (6, 2, None, 0.8), (10, 4, None, 0.65)),
                 "Clímax": lambda i: ((0, 2.5, None, 0.9), (3, 2.5, None, 0.8), (6, 9, None, 0.8)),
                 "Los dos temas": lambda i: ((0, 7.5, None, 0.75), (8, 7.5, None, 0.7))}, entre=(50, 67), n=3, abre=0.5),
        Acordes("órgano", "órgano de tubos", lambda nt, d, v: vm.tubo_soplado(nt.midi, d, v, nt.voz),
                {"La tripa": None, "La cámara": None, "Se cierra": None}, entre=(50, 67), n=3, vel=0.6, abre=0.45),
        Voz("contracanto", "dron de hierro", lambda nt, d, v: im.dron_metal(nt.midi, d, v, 0.8, 0.12, 7), escrito(CONTRA), vel=0.8),
        Linea("rugido", "rugido", lambda c: im.sint_rugido(c.p), relativa(RUGIDO, 38, ESCALA), puerta=0.9),
        Linea("ácido dos", "ácido dos",
              lambda c: im.sint_corrosivo(c.p, oleada(c, {"Contracción": 0.4, "Corrosión": 0.65, "Los dos temas": 0.5}, 0.2), 500.0, 4200.0,
                                          q=6.0, dist=2.6, caida=0.08, garganta=0.1, abajo_octava=0.0), relativa(AGUDO, 62, ESCALA), puerta=0.55),
    ),
    percusion=(
        Golpes("barril", "tambor hueco", lambda v, k: corto(im.tambor_hueco(33, v, k % 4), 0.34), {
            "Goteo": ("X...............", "x.........x.....", "X......x........", "X..x..X..x.x.x.."),
            "Contracción": (APRIETA, SUELTA, "X....x...x......", "X..x..X..x..x.X.", "X.x..x...x..x.X.", "X.x.x..x......o.", "X....x..X....x..", "X..x..X..x.x.xxX"),
            "La tripa": ("X.xx......X.....", "X.xx....x.....x.", "X.xx..x...X.....", "X.xx.......xX.x.", "X.xx....X.......", "X.xx..x....x..x.", "X.......X.......",
                         "X.xx....X.xx.xXx"),
            "Descubrimiento": ("X.....X.........", "X..X......X.....", "X.....X....x....", "X..X......X..x..", "X.....X...X.....", "X..X..X...X.....",
                               "X...X...X...X...", "X..X..X........."),
            "La cámara": ("X..x............", "X..x......x.....", "X..x..........x.", "X..x....X.......", "X..x............", "X..x..x...x.....", "X..x..x...X..x..",
                          "X..x..X..x..X.x."),
            "Corrosión": ("X...X...X...X...", "X...X...X..xX...", "X...X...X...X.x.", "X...X..XX...X...", "X...X...X...X...", "X..xX...X..xX...", "X...X...X.X.X...",
                          "X...X...X.X.X.xX"),
            "Se cierra": ("X.........x.....", "..x.....x...x...", "x.x.x.x.X.......", "x.....x...x...x.", "x.x.x.x.X.....x.", "..x...x.x.x.x.x.", "X...x...x.x.x.x.",
                          "X.x.xxxX........"),      # cada frase es un acelerón que termina donde empieza la siguiente
            "Clímax": (APRIETA, "X.x.x.X...x.x.X.", "X....x..X...x.X.", "X..X..X..X.X.XXX", "X.X..x...x..x.X.", "X..x..X...X.x.X.", "X....x...xX.x.X.", "X..X..X..X.xxXXX"),
            "Los dos temas": ("X..X..X...X..X..", "X..X..X...X.X.X.", "X..X..X.X..X..X.", "X...X..X..X.X.X.", "X.X...X...X..X..", "X..X..X...X.X.XX", "X..X..X.X.X.X.X.",
                              "X..X..X..X..X.XX"),
            "Suelta": ("X....x...x..x...", "X.x.x..o........", "X..x............", "X..x............")}, bombo=True),
        Golpes("chatarra", "chatarra", lambda v, k: im.chatarra(v, k % 5), {
            ("Goteo", 3): "............o.xx",
            "Contracción": ("....X.......X...", "....X.......X..o", "....X.....o.X...", "....X......oX.o.", "....X..o....X...", "....X.......X.x.", "....X....o..X...",
                            "....X....x..X.xX"),
            "La tripa": ("............X...", "............X..o", "............X...", "........o...X.o.", "....o.......X...", "............X.oo", "........X.......", "....x.......X.xX"),
            "Descubrimiento": ("........X.......", "........X.....o.", "........X...o...", "........X...x.xx", "....o...X.......", "........X...x.xx", "....X.......X...",
                               "....X..x........"),
            ("La cámara", 7): "........o...x.xX",
            "Corrosión": ("....X.......X...", "....X..o....X.o.", "....X.....o.X...", "....X..o..x.X.x.", "....X.......X..x", "....X..x....X.o.", "....X...o...X...",
                          "....X.x...x.X.XX"),
            "Clímax": ("....X..o....X...", "....X..x....X.x.", "....X.....o.X..o", "....X...X..X.XXX", "....X..o....X.o.", "....X....x..X...", "....X..x....X.xx",
                       "....X..XX..XXXXX"),
            "Los dos temas": ("....X.......X..x", "....X..o....X...", "....X.....x.X...", "....X..x....X.x.", "....X.......X.o.", "....X..o..x.X...", "....X...x...X.x.",
                              "....X..X..X.XXXX"),
            "Suelta": ("....x.......x...", "....x.......o...", "", "")}),
        Golpes("tubos", "tubo", lambda m, v, k: im.tubo_hueco(m, v, k % 3), {
            "Goteo": ("", "..x..x..........", "......x..x..x...", "..x..x..x..x..x."),
            "Contracción": ("..x..x......x...", "......x..x......", "..x..x..x.......", "......x..x.xx.x.", "..xx.x......x..x", "x.....x..x......", "..x..x..x..x....", "x..x..x..x.x.x.."),
            "Descubrimiento": ("x.xx..x.x.xx..x.", "x..x..x...x.x...", "x.xx..x.x..x..x.", "x..x..x..xx.x.x.", "x.x..xx.x.x..xx.", "x..x..x...x.xxx.", "xx.xx.xxx.xx.xx.", "x.xx..x........."),
            ("La cámara", 6): "......x.......x.", ("La cámara", 7): "..x..x..x..x.xx.",
            "Corrosión": ("x..x..x.x..x..x.", "x..x..x...xx..x.", "x..x..x.x..x.x..", "x..x..x..x..x.xx", "..x..x..x..x..x.", "x.x..x..x.x..x..", "..x..x..x..x..xx", "x..x..x.xxx.x.x."),
            ("Se cierra", 5): "x..x..x..x..x..x", ("Se cierra", 6): "x.xx.xx.x.xx.xx.", ("Se cierra", 7): "xxxxxxx.........",
            "Clímax": ("x.xxx.xx.xxx.xxx", "xx.xx.xxx.xx.xxx", "x.xxx.xxx.x.xxx.", "xxx.xxx.xxx.x.x.", "x.xx.xx.x.xx.xx.", "xx.xxx.xxx.xx.xx", "x.xxx.xx.xxx.xxx", "xxxx.xxxx.xx.xxx"),
            "Los dos temas": ("..x...x...x...x.", "..x...x...x.x.x.", "x.xx.xx.xx.x", "x.xx.xx.xx.x", "..x..x....x..x..", "..x...x...x...xx", "x.xx.xx.xx.x", "xxxxxxxxxxxx"),
            "Suelta": ("x..x..x.x..x..x.", "..x..x..x.......", "x..x............", "")},
               tonos=("R", "R", "5", "R", "R+12", "5"), lo=43, zigzag=0.45),
        Golpes("cadena", "cadena", lambda v, k: im.cadena(v, k % 6, 0.10), {
            "Goteo": ("", "............o...", "", "..o...o...o...o."),
            "Contracción": ("..x...x...x...x.", "..x...x..ox...x.", "..x...x...x...x.", "..x...x...x.o.x.", "..x.o.x...x.o.x.", "..x...x.oox...x.", "..x.o.x...x.o.xx", "..x...x...x...xx"),
            "La tripa": ("o.x.o.x.o.x.o.x.", "o.x.o.x.o.x.o.xx", "....o.x.o.x.o.x.", "....o.x.o.x.xxxx", "x.o.x.o.x.o.x.o.", "x.o.x.o.x.oox.oo", "x...............", "o.x.o.x.o.x.xxxx"),
            "Descubrimiento": ("......x.......x.", "......x...o...x.", "..x...x.......x.", "......x...x.o.x.", "..x...x...x...x.", "..x...x.o.x...x.", "..x.o.x.o.x.o.x.", "..x...x........."),
            "Corrosión": ("x.o.x.o.x.o.x.o.", "x.o.x.oox.o.x.oo", "x.o.x.o.x.x.x.o.", "x.oox.o.x.o.x.xx", "..x...x...x...x.", "..x.oox...x.oox.", "..x...x...x...xx", "x.xxx.xxx.xxx.xx"),
            "Clímax": ("..x.o.x.o.x.o.x.", "..x.o.x.oox.o.xx", "x.x.x.x.x.x.x.x.", "..x.o.xxo.x.o.xx", "..xx..xx..xx..xx", "..x.o.x.oox.o.x.", "x.x.xxx.x.x.xxx.", "..x...x...x...xx"),
            "Los dos temas": ("..x...x...x...x.", "..x..ox...x..ox.", "x..x..x..x..", "x..x..x..x..", "..x.x.x...x.x.x.", "..x...x.oox...x.", "x..x..x..x..", "x.xx.xx.xx.x"),
            "Suelta": ("..x...x...x...x.", "..o...o...o.....", "", "")}),
        Golpes("chapoteo", "chapoteo", lambda v, k: im.chapoteo(v, k % 6), {
            "Goteo": (".......o........", "", "...........x....", ""), "Contracción": (".......x........", "..........x.....", "...x............", ".......x........", "..........x.....", ""),
            "La tripa": ("......x.........", "......x...x.....", ".........x......", "......x.....x..."), "Descubrimiento": ("...x............", "....x...........", "..............x."),
            "La cámara": ("..........o.....", "", "......o.........", "..........o....."), "Clímax": (".......x........", "...o............", "..........x....."),
            "Los dos temas": ("...............x", "", ".......x........", "")}, zigzag=0.3),
        Voz("firma", "yunque", lambda nt, d, v: im.yunque(nt.midi, v, nt.i % 3, 0.9), TRES.en(
            {"Goteo": (2,), "Contracción": (0, 4), "Descubrimiento": (0,), "Corrosión": (0, 2, 4, 6), "Clímax": (0, 2, 4, 6),
             "Los dos temas": (0, 4), "Suelta": (0,)}, 60), vel=0.86),
        Golpes("lámina", "lámina", lambda v, k: im.lamina(v, k % 5, 1.8), {
            **{(s, 0): "X..............." for s in ("Contracción", "Descubrimiento", "Corrosión", "Los dos temas", "Suelta")},
            ("La tripa", 0): "x...............", ("Clímax", 4): "X...............", ("Los dos temas", 4): "x..............."}, zigzag=0.2),
        Golpes("martillo", "martillo", fijo(corto(bombo("industrial"), 0.2)), {
            "La cámara": ("X...............", "X.......X......."), "Corrosión": ("..........X...X.", "..............X."),
            ("Se cierra", 0): "X...............", ("Se cierra", 2): "........X.......", ("Se cierra", 4): "........X.......", ("Se cierra", 6): "X...............",
            ("Se cierra", 7): "X...............",
            "Clímax": ("....X.......X...", "....X.......X..X"), "Los dos temas": ("X.......X.......", "X.......X.....X.")}),
        Golpes("vapor", "vapor", lambda v, k: vapor(0.22, k % 4) * np.float32(v), {
            "Contracción": ("......X.........", "..............X."), "Corrosión": ("..............X.", ""), "Clímax": ("", "..........X.....")}),
    ),
    motivo=TRES,
    registro={"ácido": (57, 89), "yunque": (57, 88), "tubo": (43, 74), "órgano de tubos": (50, 76), "bajo ácido": (36, 64), "dron de hierro": (50, 77),
              "rugido": (31, 57), "ácido dos": (62, 90), "burbuja": (57, 88)},
    ambiente=(
        Textura("gruñido, burbujas y metal", _fondo),
        Textura("rincones", _lejos),
        Acordes("burbujas", "burbuja", lambda nt, d, v: burbuja(nt.midi, 0.28) * np.float32(v),
                BURBUJAS, entre=(60, 76), n=3, abre=0.5),
        Voz("yunques lejanos", "yunque", lambda nt, d, v: im.yunque(nt.midi, v, nt.i % 3, 1.4), TRES.en(
            {"Goteo": (1, 3), "Contracción": (6,), "La tripa": (3, 7), "Descubrimiento": (4,), "Se cierra": (0,), "Suelta": (2,)}, 60), vel=0.5),
    ),
    climax=(
        Transicion("Contracción", "llegadas", lambda s: im.presion(s, 0.8, 2), 8.0, 0.35),
        Transicion("Descubrimiento", "llegadas", lambda s: im.presion(s, 0.8, 1), 8.0, 0.3),
        Transicion("La cámara", "llegadas", lambda s: im.presion(s, 1.0, 1)[::-1] * AMORTIGUA, 8.0, 0.5,      # al revés: se espera el golpe y se desinfla
                   golpe=lambda: [(im.lamina(1.0, 3, 3.0), 0.8), (golpe_grave(26, 2.4, 3), 0.5), (im.tambor_hueco(29, 1.0), 0.6)],
                   redoble=lambda v, k: im.tubo_hueco(45 + k % 5, v, k % 3), patron=("x...x...x...x...", "x.x.x.x........."), g_redoble=0.4),
        Transicion("Corrosión", "llegadas", lambda s: im.presion(s, 0.9, 3), 12.0, 0.4, golpe=lambda: [(golpe_grave(26, 1.2, 4), 0.35)]),
        Transicion("Clímax", "llegadas", lambda s: im.presion(s, 1.0), 40.0, 0.5,
                   golpe=lambda: [(im.lamina(1.0, 1, 2.6), 0.75), (golpe_grave(26, 2.0, 3), 0.4), (im.tambor_hueco(29, 1.0), 0.6)],
                   redoble=lambda v, k: im.chatarra(v, k % 5) if k % 5 == 4 else im.tubo_hueco(45 + k % 5, v, k % 3),
                   patron=("x...x...x...x...", "x..x..x..x..x.x.", APRIETA + "................"), g_redoble=0.6),
        Transicion("Los dos temas", "llegadas", lambda s: im.lamina(0.8, 2, 2.0)[:int(s * SR)][::-1] * AMORTIGUA, 12.0, 0.5),
        Transicion("Suelta", "llegadas", lambda s: im.presion(s, 0.7, 2)[::-1] * AMORTIGUA, 6.0, 0.15),
    ),
    mesa={
        # Melodía: el tema manda en el centro
        "ácido": Canal(M, 0.0, (330, 9000), ((950, 1.5, 0.8), (3300, 1.5, 1.0)), sala=-17, eco=-22, tema=True),
        "yunque solo": Canal(M, 0.0, (240, 12000), sala=-9, eco=-16, tema=True),
        "órgano solo": Canal(M, -1.5, (170, 5000), ((420, 1.5, 0.9), (1400, -2.0, 0.8)), pan=-0.12, ancho=0.7, sala=-15, tema=True),
        "llamada": Canal(M, -1.0, (120, 6000), ((240, 2.0, 1.0),), pan=-0.3, sala=-16),
        "yunque": Canal(M, -4.0, (520, 12000), pan=0.35, sala=-14, cede=2),
        # Armonía: a los lados
        "hierro": Canal(R, -7.0, (170, 3600), ((900, -3.0, 0.8),), ancho=1.5, sala=-16, cede=5),
        "órgano": Canal(R, -6.0, (170, 3200), ((900, -2.0, 0.8),), ancho=1.4, sala=-13, cede=4),
        "contracanto": Canal(R, -5.0, (220, 3200), pan=0.35, sala=-15, cede=3),
        # Bajo: dueño de lo que hay entre 60 y 250 Hz
        "bajo ácido": Canal(B, 1.0, (38, 2600), ((90, 1.5, 0.9), (420, -3.0, 0.8), (1000, -4.0, 0.7)), ancho=0.0, sala=None, bombeo=0.55, cede=6),
        # Percusión: cada pieza en su altura
        "barril": Canal(P, 2.5, (32, 5000), ((58, 2.0, 1.0), (300, -4.0, 0.9)), ancho=0.0, sala=None, pico=15),
        "chatarra": Canal(P, -1.0, (170, 9000), ((210, 2.0, 1.0), (900, -2.0, 0.8)), pan=0.06, sala=-18, cede=2, pico=15),
        "tubos": Canal(P, -6.5, (190, 4500), sala=-20, cede=3),
        "cadena": Canal(P, -7.0, (3800, 16500), ((8500, 5.0, 0.6),), pan=-0.4, sala=-26),
        "chapoteo": Canal(P, -9.5, (260, 3000), pan=0.3, sala=-20, cede=3),
        "firma": Canal(P, -2.0, (420, 16500), ((7000, 3.0, 0.6),), pan=0.22, sala=-12, eco=-20),
        "lámina": Canal(P, -2.0, (240, 16500), ((7500, 4.0, 0.6),), sala=-14, cede=3),
        # Combate: contesta, no dobla
        "martillo": Canal(C, 0.0, (40, 3500), ((220, -3.0, 0.8),), ancho=0.0, sala=None),
        "rugido": Canal(C, -1.5, (95, 2400), ((650, 2.0, 0.9),), pan=-0.35, sala=-20, bombeo=0.3, cede=4),
        "ácido dos": Canal(C, -3.0, (600, 9000), ((2600, 2.0, 0.9),), pan=0.55, sala=-18, eco=-15, cede=3),
        "vapor": Canal(C, -5.5, (2500, 14000), pan=-0.5, sala=-18),
        "llegadas": Canal(C, -0.5, (34, 12000), ((300, -2.5, 0.8),), sala=-14, cruza=True, pico=15),
        # Ambiente: lo que se oye al explorar
        "fondo": Canal(A, -7.0, (62, 6000), ((120, 3.0, 0.7),), ancho=1.3, sala=-20, cede=4),
        "burbujas": Canal(A, -6.0, (300, 7000), ancho=1.2, sala=-10, eco=-14, cede=3),
        "yunques lejanos": Canal(A, -7.0, (420, 9000), pan=-0.45, sala=-2),
        "lejos": Canal(A, -9.0, (300, 9000), sala=-3),
    },
    espacio=Espacio(
        salas={A: (3.0, 5000), R: (1.9, 5000), M: (1.4, 6500), B: (0.4, 1500), P: (0.7, 7500), C: (1.2, 6500)},
        resonancias=((444, 0.45, 3), (584, 0.4, 3), (1180, 0.35, 5), (1795, 0.3, 5), (2330, 0.3, 6), (3170, 0.25, 6)), eco=3, bombeo=0.11),
)
