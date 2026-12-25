"""
RIÑÓN: EL SANTUARIO DE FILTRACIÓN (108 BPM, Si dórico). Versión 2: 64 compases, 2 min 22 s.

El motivo son cuatro notas que se hunden y vuelven a salir, y la canción entera hace lo mismo: baja hasta el fondo y vuelve a la
superficie. Es la única de las cuatro sin un silencio: el agua no se calla nunca.

    Superficie 4    la entrada de siempre                                               (de la canción de partida)
    Corriente 8     el tema en las campanas de vidrio                                   (de la canción de partida)
    El filtro 8     la segunda parte; al final el agua lo tapa todo                     (de la canción de partida, sin su pausa)
    Descenso 4      NUEVO: el motivo baja un escalón en cada compás
    El fondo 8      NUEVO: el tema al doble de lento, frotado en las copas; pulsos de 3, de 5 y de 7
    Crecida 8       primer clímax                                                       (de la canción de partida)
    Remolino 8      NUEVO: figuras de tres sobre un compás de cuatro, en canon, y los tambores de agua al frente
    Ascenso 4       NUEVO: el motivo al revés: sube
    Santuario 8     NUEVO: himno: copas frotadas arriba, campanas en cascada y el tema grave debajo
    Vuelve la calma 4   la salida de siempre                                            (de la canción de partida)
"""
import numpy as np

import instrumentos_mundos as im
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Golpes, Linea, Motivo, Mundo, Seccion, Textura, Transicion, Voz, escrito, relativa, tema
from generar_musica_adaptativa import golpe_grave
from mesa_mundos import Canal, Espacio

ESCALA = {11, 1, 2, 4, 6, 8, 9}
HUNDE = Motivo((0, 4, 8, 12), (4, 4, 4, 4), "5 3 R 2")

FORMA = (
    Seccion("Superficie", "Intro", 4, de=0, fuerza=(0.72, 0.84)),
    Seccion("Corriente", "A", 8, de=4, fuerza=(0.86, 0.9)),
    Seccion("El filtro", "B", 8, de=12, fuerza=(0.84, 0.98)),
    Seccion("Descenso", "B", 4, "Bm A G F#", fuerza=(0.9, 0.78)),
    Seccion("El fondo", "B", 8, "Em Em Bm Bm G G F# F#", fuerza=(0.78, 0.88)),
    Seccion("Crecida", "Clímax", 8, de=20, fuerza=(1.0,)),
    Seccion("Remolino", "A", 8, "Bm D E G Bm D E F#", fuerza=(0.92, 1.0)),
    Seccion("Ascenso", "B", 4, "Em G A F#", fuerza=(0.82, 1.0)),
    Seccion("Santuario", "Clímax", 8, "D A Bm G D A G F#", fuerza=(1.0,)),
    Seccion("Vuelve la calma", "Resolución", 4, de=28, fuerza=(0.92, 0.72)),
)

TEMA = {
    "Descenso": ("F#5/4 D5/4 B4/4 C#5/4", "E5/4 C#5/4 A4/4 B4/4", "D5/4 B4/4 G4/4 A4/4", "C#5/4 A#4/4 F#4/8"),
    "El fondo": ("B4/8 E5/8", "F#5/4 G5/4 F#5/8", "D5/8 B4/8", "F#4/8 A4/4 B4/4", "B4/8 D5/8", "E5/4 F#5/4 G5/8", "A#4/8 C#5/8", "F#5/12 r/4"),
    "Remolino": (       # grupos de tres dentro del compás de cuatro: primero suben y luego bajan
        "F#5/3! B5/3 D6/3 C#6/3 B5/4", "A5/3! D6/3 F#6/3 E6/3 D6/4", "G#5/3! B5/3 E6/3 D6/3 B5/4", "B5/3! D6/3 G6/3 F#6/3 D6/4",
        "D6/3! B5/3 F#5/3 B5/3 D6/4", "F#6/3! D6/3 A5/3 D6/3 F#6/4", "E6/3! B5/3 G#5/3 B5/3 E6/4", "C#6/3! A#5/3 F#5/3 A#5/3 C#6/4"),
    "Ascenso": ("E5/4 G5/4 B5/4 A5/4", "G5/4 B5/4 D6/4 E6/4", "A5/4 C#6/4 E6/4 F#6/4", "A#5/4 C#6/4 F#6/4 A#6/4"),
    "Santuario": (      # el himno
        "F#5/6! A5/2 D6/8", "C#6/6! B5/2 A5/4 E5/4", "D6/6! C#6/2 B5/4 F#5/4", "B5/6 A5/2 G5/4 B5/4",
        "A5/4! D6/4 F#6/8!", "E6/6! D6/2 C#6/4 E6/4", "D6/4! B5/4 G5/4 B5/4", "C#6/6! A#5/2 F#6/8!"),
}
GRAVE = {"Santuario": (     # el tema del principio, a lo ancho, debajo del himno
    "F#4/8 D4/8", "E4/8 C#4/8", "D4/4 F#4/4 B4/8", "B4/8 G4/8", "F#4/8 A4/8", "A4/8 C#5/8", "B4/8 D5/8", "A#4/8 C#5/8")}
CANON = {"Remolino": (      # la misma figura un tiempo después, al otro lado
    "r/4 F#4/3 B4/3 D5/3 r/3", "r/4 A4/3 D5/3 F#5/3 r/3", "r/4 G#4/3 B4/3 E5/3 r/3", "r/4 B4/3 D5/3 G5/3 r/3",
    "r/4 D5/3 B4/3 F#4/3 r/3", "r/4 F#5/3 D5/3 A4/3 r/3", "r/4 E5/3 B4/3 G#4/3 r/3", "r/4 C#5/3 A#4/3 F#4/3 r/3")}

SUB = {
    "Superficie": [(0, 15, "R")], "Corriente": lambda i: [(0, 10, "R^"), (10, 6, "5" if i % 2 else "R")], "El filtro": lambda i: [(0, 15, "R")] if i % 2 == 0 else [(0, 11, "R^"), (11, 5, "5")],
    "Descenso": [(0, 15, "R^")], "El fondo": lambda i: [(0, 16, "R^")] if i % 2 == 0 else [(0, 9, "R^"), (9, 7, "5^")],
    "Crecida": lambda i: [(0, 7, "R!^"), (7, 3, "5"), (10, 6, "R")], "Remolino": lambda i: [(0, 3, "R!"), (3, 3, "5"), (6, 3, "R+12!"), (9, 3, "5"), (12, 4, "R")],
    "Ascenso": [(0, 15, "R^")], "Santuario": lambda i: [(0, 6, "R!"), (6, 2, "5"), (8, 6, "R!"), (14, 2, "5")] if i % 2 == 0 else [(0, 10, "R!^"), (10, 6, "5")],
    "Vuelve la calma": [(0, 15, "R")],
}
PULSO = {"Corriente": lambda i: [(s, 1.8, "R") for s in (0, 6)] if i >= 4 else [], "Crecida": lambda i: [(s, 1.6, "R!" if s % 8 == 0 else "R") for s in range(0, 16, 2)],
         "Ascenso": lambda i: [(s, 1.6, "R!" if s % 8 == 0 else "R") for s in range(0, 16, 4 if i < 2 else 2)],
         "Santuario": lambda i: [(s, 1.6, "R!" if s in (0, 8) else "R") for s in (0, 3, 6, 8, 11, 14)]}


def _hondo(nt):
    """Qué tan hundida suena una campana: clara al empezar el compás y en el fondo a la mitad. En el Descenso, cada vez más; en el
    Ascenso, cada vez menos."""
    if nt.seccion == "Descenso":
        return round(0.25 + 0.2 * nt.pos, 2)
    if nt.seccion == "Ascenso":
        return round(0.5 - 0.16 * nt.pos, 2)
    if nt.seccion in ("Remolino", "Santuario"):
        return 0.1
    return round(0.6 * float(np.sin(np.pi * nt.paso / 16) ** 2), 2)


def _campana(cola):
    return lambda nt, d, v: im.campana_vidrio(nt.midi, round(max(d + 1.0, cola), 3), v, _hondo(nt))


def deriva(cada, orden, largo, fuerza=0.6):
    """Un ostinato que cae cada 'cada' dieciseisavos sin hacer caso del compás; vuelve a empezar en cada sección."""
    def figura(i):
        return [(s - i * 16, largo, (orden[(s // cada) % len(orden)],), fuerza) for s in range(i * 16, i * 16 + 16) if s % cada == 0]
    return figura


def _agua(c):
    """El agua, siempre: dos corrientes, burbujas grandes y el rumor de la masa. En el fondo se oye más grave."""
    n, s = c.p.n, c.p.n / 44100
    honda = c.curva({"Descenso": (0.0, 0.8), "El fondo": 1.0, "Crecida": 0.0}, 0.0)
    x = np.arange(n) / n
    v = honda(x)[:, None]
    c.continua("corriente", im.corriente(n, 1, 40, 420, 1500, 16, 6, fondo_de_agua=0.06) * (1 - 0.6 * v), 0.8)
    c.continua("corriente", im.corriente(n, 2, 90, 1300, 4600, 24, 10, fondo_de_agua=0.0) * (1 - 0.8 * v), 0.8)
    c.continua("burbujas", im.lluvia_burbujas(n, 2, int(3.6 * s), 700, 2800, racimo=6) * (1 - 0.5 * v), 1.0)
    c.continua("hondura", im.lluvia_burbujas(n, 5, int(0.9 * s), 150, 380, racimo=3, abre=0.6) * (0.5 + v), 1.0)
    c.continua("hondura", im.corriente(n, 7, 20, 120, 420, 8, 4, fondo_de_agua=0.9) * (0.45 + 0.55 * v), 0.8)
    # el rocío solo existe arriba: es lo que hace que volver a la superficie se note
    rocio = im.corriente(n, 11, 150, 4200, 8800, 32, 12, c.curva({
        "Superficie": 0.6, "Corriente": 0.6, "El filtro": (0.6, 0.1), "Crecida": 1.0, "Remolino": 0.8, "Ascenso": (0.15, 1.0), "Santuario": 1.0, "Vuelve la calma": (0.8, 0.6)}), 0.0)
    c.continua("rocío", rocio)
    c.continua("espuma", rocio[::-1] * c.por_muestra({"Crecida": 1.0, "Remolino": 0.7, "Santuario": 1.0})[:, None])


def _turbulencia(c):
    """El agua que se revuelve: empuja en cada tiempo y crece hacia los clímax."""
    f = c.curva({"Corriente": 0.3, "El filtro": (0.3, 0.6), "El fondo": 0.25, "Crecida": 1.0, "Remolino": (0.7, 1.0), "Ascenso": (0.4, 0.9), "Santuario": 0.9, "Vuelve la calma": (0.4, 0.0)})
    t = c.total * 4
    c.continua("turbulencia", im.corriente(c.p.n, 9, 95, 300, 1700, 2 * c.total, 48, lambda x: f(x) * (0.25 + 0.75 * (1 - (x * t) % 1.0) ** 1.5), 0.25))


RINON = Mundo(
    nombre="Circulatorio_Rinon_SantuarioDeFiltracion", base="Circulatorio_Rinon", titulo="El santuario de filtración",
    idea="campanas de vidrio que se hunden y vuelven a la superficie entre corrientes", forma=FORMA, tema=TEMA,
    protagonistas=(
        Voz("campanas", "campana de vidrio", _campana(2.2), tema("Superficie", "Corriente", "El filtro", "Descenso", "Crecida", "Remolino", "Ascenso", "Vuelve la calma"),
            vel=0.82, tema=True),
        Voz("copas", "copas frotadas", lambda nt, d, v: vm.vidrio_frotado(nt.midi, d, v, 0.5 if nt.seccion == "El fondo" else 0.0), tema("El fondo", "Santuario"), puerta=1.0,
            vel=0.84, tema=True),
        Voz("campanas dobles", "campana de vidrio", lambda nt, d, v: im.campana_vidrio(nt.midi, round(max(d + 0.8, 1.8), 3), v, 0.0), tema("Santuario"), vel=0.8),
        Voz("eco del motivo", "campana de vidrio", _campana(2.0), HUNDE.en({"Superficie": (0, 1, 3), "El filtro": (1, 3, 5), "Vuelve la calma": (0, 2)}, 71), vel=0.6),
        Voz("canon", "campana de vidrio", lambda nt, d, v: im.campana_vidrio(nt.midi, 1.6, v, 0.3), escrito(CANON), vel=0.75),
        Linea("sub", "sub", lambda c: im.sint_sub_redondo, relativa(SUB, 28, ESCALA), puerta=0.96),
    ),
    secundarios=(
        Acordes("pad", "pad líquido", lambda nt, d, v: im.pad_liquido(nt.midi, d, v, nt.voz),
                {s: None for s in ("Superficie", "Corriente", "El filtro", "Descenso", "Crecida", "Remolino", "Ascenso", "Santuario", "Vuelve la calma")}, entre=(52, 69), n=3, vel=0.75, abre=0.45),
        Acordes("vidrios", "campana de vidrio", lambda nt, d, v: im.campana_vidrio(nt.midi, 1.8, v, 0.35),
                {s: deriva(5, (0, 2, 1, 3), 5) for s in ("Corriente", "El filtro", "El fondo", "Crecida")}, entre=(62, 81), n=4, abre=0.6),
        Acordes("cascada", "campana de vidrio", lambda nt, d, v: im.campana_vidrio(nt.midi, 1.1, v, 0.0),
                {"Santuario": lambda i: [(k, 1, (v,), 0.8 if k % 4 == 0 else 0.5) for k, v in enumerate((7, 6, 5, 4, 3, 2, 1, 0) if i % 2 else (0, 1, 2, 3, 4, 5, 6, 7))]
                 if i % 2 == 0 else [(8 + k, 1, (v,), 0.6) for k, v in enumerate((7, 5, 6, 4, 5, 3, 4, 2))]}, entre=(66, 81), n=4, abre=0.6),
        Voz("campana grave", "campana de vidrio", lambda nt, d, v: im.campana_vidrio(nt.midi, round(d + 1.4, 3), v, 0.25), escrito(GRAVE), vel=0.85),
        Voz("campana grave", "campana de vidrio", lambda nt, d, v: im.campana_vidrio(nt.midi, round(d + 0.9, 3), v, 0.5), tema("Crecida", octava=-1), vel=0.8),
        Textura("turbulencia", _turbulencia),
        Linea("pulso", "sub", lambda c: im.sint_sub_redondo, relativa(PULSO, 40, ESCALA), puerta=0.6),
    ),
    percusion=(
        Golpes("golpe sumergido", "golpe sumergido", lambda v, k: im.golpe_sumergido(v, k % 4), {
            "Superficie": ("X...............", "X.........x.....", "X...............", "X.........x..x.."), "Corriente": ("X.........x.....", "X.............x.", "X.........x.....", "X.....x.......x."),
            "El filtro": ("X...............", "X.........x.....", "X.....x.........", "X.........x..x.."), "Descenso": ("X...............", "X...............", "X.......x.......", "X...............",),
            "El fondo": ("X......x......x.", ".....x......x...", "...x......x.....", ".x......x......x"),       # cada 7: no coincide con el compás
            "Crecida": ("X.....x...X.....", "X.....x...X...x."), ("Crecida", 7): "X..x..X..x..X.x.", "Remolino": ("X..x..X..x..X...", "X..x..X..x..X.x."),
            "Ascenso": ("X...............", "X.......X.......", "X...X...X...X...", "X.X.X.X.X.X.X.X."), "Santuario": ("X.....x.X.....x.", "X.........X..x.."),
            "Vuelve la calma": ("X.........x.....", "X...............", "X...............", "")}, bombo=True),
        Golpes("tambor de agua", "tambor de agua", lambda v, k: im.tambor_agua(52 - 2 * (k % 3), v, k % 4), {
            ("Superficie", 3): "............o.o.", "Corriente": ("........x.......", "........x.....o."), ("Corriente", 7): "........x..o.xxo", "El filtro": ("........x...o...", "........x......."),
            ("El filtro", 7): "....o...x..o.oo.", "El fondo": ("..........x.....", "", "....x...........", "..............o."), "Crecida": ("....o...X.....o.", "....o...X..o..o."),
            ("Crecida", 7): "....o...X.x.XxXx", "Santuario": ("....x.......x...", "....x.......x.o."), ("Santuario", 7): "....x...x.x.xxxx", "Vuelve la calma": ("........x.......", "........o.......", "", "")},
               zigzag=0.12),
        Golpes("solo de tambores", "tambor de agua", lambda v, k: im.tambor_agua(48 + (0, 7, 3, 10, 5, 12, 3)[k % 7], v, k % 4), {      # el Remolino es suyo
            "Remolino": ("..xo.xo..xo.xoxo", "x.ox.oxx.ox.oxox", "..xo.xo..xo.xXoX", "xoxxoxxoxxoxxoxX"), ("Remolino", 7): "XoxXoxXoxXoxXXXX"}, zigzag=0.45),
        Golpes("gotas", "gota", lambda m, v, k: im.gota(m, v, k % 5), {      # cada 3 dieciseisavos: la figura da la vuelta cada 3 compases
            "Superficie": ("", "o.....o.....o...", "..o.....o.....o.", "....o.....o....."), "Corriente": ("x..o..x..o..x..o", "..x..o..x..o..x.", ".o..x..o..x..o.."),
            "El filtro": ("x.....o.....x...", "..o.....x.....o.", "....x.....o....."), "El fondo": ("x..o..x..o..x..o", "..o..x..o..x..o.", ".x..o..x..o..x.."),
            "Crecida": ("x.ox.ox.ox.ox.ox", ".ox.ox.ox.ox.ox.", "ox.ox.ox.ox.ox.o"), "Ascenso": ("x...o...x...o...", "x.o.x.o.x.o.x.o.", "x.oxx.oxx.oxx.ox", "xoxoxoxoxxxxxxxx"),
            "Santuario": ("..x...x...x...x.", "..x..x..x...x..x"), "Vuelve la calma": ("x..o..x..o..x..o", "..o..o..o..o....", "o.....o.........", "")},
               tonos=("R", "5", "R+12", "3", "5+12", "R+12", "3+12"), lo=66, zigzag=0.55),
        Golpes("tambores rápidos", "tambor de agua", lambda v, k: im.tambor_agua(50 + (0, 5, 2, 7, 3)[k % 5], v, k % 4), {
            "Corriente": ("", "..o...o...o...o."), "El filtro": ("......o.......o.",), "Crecida": ("xoxoxoxoxoxoxoxo", "xoxxoxoxxoxoxxox"), "Ascenso": ("", "x.......x...x...", "x.o.x.o.x.o.x.o.", "xoxoxoxoxxxxxxxx"),
            "Santuario": ("x.ox.ox.x.ox.ox.", "x.ox.ox.xoxoxoxo")}, zigzag=0.5),
        Golpes("gotas rápidas", "gota", lambda m, v, k: im.gota(m, v, k % 5), {("Crecida", 3): "........xxxxxxxx", ("Crecida", 7): "xxxxxxxxxxxxxxxx" * 2, "Remolino": ("", "", "", "x.xx.xx.x.xx.xx.")},
               tonos=("R+12", "3", "5", "R", "5+12"), lo=66, zigzag=0.8),
    ),
    motivo=HUNDE,
    registro={"campana de vidrio": (54, 98), "copas frotadas": (54, 90), "sub": (28, 53), "pad líquido": (52, 69), "gota": (66, 100)},
    ambiente=(
        Textura("agua", _agua),
        Voz("campanas hundidas", "campana de vidrio", lambda nt, d, v: im.campana_vidrio(nt.midi, 3.6, v, 1.0),
            HUNDE.en({"Superficie": (1,), "Corriente": (1, 4), "El filtro": (0, 4), "Descenso": (3,), "El fondo": (1, 3, 5, 7), "Crecida": (3,), "Ascenso": (0,), "Vuelve la calma": (1, 3)}, 59), vel=0.6),
        Acordes("gotas lejanas", "gota", lambda nt, d, v: im.gota(nt.midi, v, nt.i % 5),
                {s: deriva(3, (0, 2, 1, 3, 2), 2, 0.55) for s in ("Corriente", "El filtro", "Crecida", "Santuario", "Vuelve la calma")}, entre=(68, 86), n=4, abre=0.6),
    ),
    climax=(
        Transicion("Corriente", "llegadas", lambda s: im.burbujeo(s, 0.8, 2), 10.0, 0.3),
        Transicion("El filtro", "llegadas", lambda s: im.burbujeo(s, 0.7, 1), 8.0, 0.2),
        Transicion("Descenso", "llegadas", golpe=lambda: [(im.golpe_sumergido(1.0, 2, 26), 0.6), (im.burbujeo(2.6, 0.9, 3)[::-1], 0.4)]),
        Transicion("Crecida", "llegadas", lambda s: im.burbujeo(s, 1.0), 28.0, 0.5,
                   golpe=lambda: [(im.golpe_sumergido(1.0, 1, 26), 0.8), (golpe_grave(26, 2.0, 3), 0.25), *((im.campana_vidrio(m, 3.0, 0.9), 0.16) for m in (62, 69, 74, 78, 86))],
                   redoble=lambda v, k: im.tambor_agua(45 + (k % 8) * 2, v, k % 4), patron=("x..x..x..x..x...", "x.x.x.x.xxxxxxxx"), g_redoble=0.5),
        Transicion("Remolino", "llegadas", lambda s: im.burbujeo(s, 0.9, 4), 8.0, 0.3, golpe=lambda: [(im.golpe_sumergido(1.0, 0, 28), 0.5)]),
        Transicion("Santuario", "llegadas", lambda s: im.burbujeo(s, 1.0, 5), 32.0, 0.6,
                   golpe=lambda: [(im.golpe_sumergido(1.0, 1, 26), 0.8), (golpe_grave(26, 2.4, 3), 0.35), *((im.campana_vidrio(m, 3.6, 1.0), 0.18) for m in (62, 66, 69, 74, 81, 86, 90))]),
        Transicion("Vuelve la calma", "llegadas", golpe=lambda: [(im.burbujeo(3.2, 0.8, 6)[::-1], 0.3)]),
    ),
    mesa={
        # Melodía
        "campanas": Canal(M, 0.0, (330, 16500), ((2500, 2.0, 0.8), (7000, 6.0, 0.6)), sala=-12, eco=-18, tema=True),
        "copas": Canal(M, 0.0, (300, 15000), ((1500, 1.5, 0.8), (5500, 5.0, 0.6)), sala=-10, tema=True),
        "campanas dobles": Canal(M, -4.0, (600, 16500), ((7500, 6.0, 0.6),), pan=0.15, sala=-12),
        "eco del motivo": Canal(M, -8.0, (420, 12000), pan=0.45, sala=-8, eco=-12),
        "canon": Canal(M, -4.0, (300, 12000), pan=-0.45, sala=-11),
        # Armonía
        "pad": Canal(R, -7.5, (170, 3600), ((800, -2.5, 0.8),), ancho=1.5, sala=-12, cede=4),
        "vidrios": Canal(R, -6.0, (420, 16000), ((6500, 6.0, 0.6),), ancho=1.3, sala=-11, cede=3),
        "cascada": Canal(R, -4.5, (700, 16500), ((7500, 6.0, 0.6),), ancho=1.4, sala=-11, eco=-16, cede=3),
        # Bajo
        "sub": Canal(B, -0.5, (30, 420), ((60, 1.0, 0.9),), ancho=0.0, sala=None, bombeo=0.45),
        # Percusión
        "golpe sumergido": Canal(P, 1.5, (32, 1600), ((50, 1.5, 1.0), (260, -3.0, 0.9)), ancho=0.0, sala=-24, pico=14),
        "tambor de agua": Canal(P, -1.0, (130, 4000), ((190, 1.5, 1.0), (1600, 3.0, 0.9)), sala=-13, pico=14),
        "solo de tambores": Canal(P, -1.5, (120, 5000), ((1800, 3.0, 0.9),), sala=-15, cede=2, pico=14),
        "gotas": Canal(P, -5.0, (380, 16500), ((7000, 7.0, 0.6),), sala=-11, eco=-16, cede=3),
        # Combate
        "turbulencia": Canal(C, -4.0, (420, 14000), ((5000, 8.0, 0.5),), ancho=1.4, sala=-18, cede=4),
        "espuma": Canal(C, -9.0, (3200, 17000), ancho=1.6, sala=-16),
        "tambores rápidos": Canal(C, -5.0, (170, 5000), ((1800, 3.0, 0.9),), sala=-18, cede=3),
        "gotas rápidas": Canal(C, -4.5, (500, 16500), ((7000, 6.0, 0.6),), sala=-13),
        "campana grave": Canal(C, -2.5, (180, 7000), pan=-0.25, sala=-12, cede=2),
        "pulso": Canal(C, -4.5, (55, 700), ((220, 1.5, 0.9),), ancho=0.0, sala=None, bombeo=0.4),
        "llegadas": Canal(C, -0.5, (34, 14000), ((300, -2.0, 0.8),), sala=-11, cruza=True, pico=15),
        # Ambiente: el agua, por tamaños
        "corriente": Canal(A, -5.5, (450, 15000), ((5000, 6.0, 0.5),), ancho=1.3, sala=-20, cede=4),
        "burbujas": Canal(A, -8.0, (600, 14000), ((5000, 4.0, 0.6),), ancho=1.2, sala=-10, cede=3),
        "hondura": Canal(A, -7.5, (70, 900), sala=-16, cede=2),
        "rocío": Canal(A, -10.0, (3200, 17000), ancho=1.5, sala=-14),
        "campanas hundidas": Canal(A, -7.5, (170, 3000), pan=-0.35, sala=-4, cede=2),
        "gotas lejanas": Canal(A, -10.0, (600, 16000), ((7000, 5.0, 0.6),), sala=-5, eco=-10, cede=3),
    },
    espacio=Espacio(
        salas={A: (4.5, 4500), R: (3.2, 5000), M: (2.6, 7000), B: (0.6, 900), P: (1.3, 4500), C: (1.7, 5500)},
        resonancias=((247, 0.8, 3), (370, 0.7, 3), (494, 0.6, 3)), eco=6, bombeo=0.2, antes=0.026),
    filtros={R: ({"El filtro": (1.0, 0.55), "Descenso": (0.55, 0.3), "El fondo": (0.35, 0.5), "Ascenso": (0.5, 1.0)}, 350.0, 1.2),
             M: ({"El filtro": (1.0, 0.75), "Descenso": (0.8, 0.5), "El fondo": (0.6, 0.75), "Ascenso": (0.7, 1.0)}, 700.0, 0.9),
             P: ({"El filtro": (1.0, 0.7), "Descenso": (0.6, 0.35), "El fondo": (0.4, 0.55), "Ascenso": (0.5, 1.0)}, 300.0, 1.2),
             C: ({"El filtro": (1.0, 0.7), "Descenso": (0.6, 0.4), "El fondo": (0.45, 0.6), "Ascenso": (0.6, 1.0)}, 300.0, 1.1)},
)
