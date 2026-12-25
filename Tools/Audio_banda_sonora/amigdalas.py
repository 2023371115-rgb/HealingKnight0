"""
AMÍGDALAS: LA ORDEN DE LOS CABALLEROS (136 BPM, La dórico). 80 compases, 2 min 21 s.

La idea es el juramento: la misma nota cuatro veces, con su tresillo de corneta, y la fila que se pone de pie de un salto. Empieza una
trompeta sola en el patio; cada sección suma gente (pífano, trombones, trompas) hasta que la orden entera carga a caballo.
"""
import instrumentos_mundos as im
import instrumentos_respiratorio as ir
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Frase, Golpes, Motivo, Mundo, Seccion, Voz, escrito, relativa, segunda, tema
from generar_musica_adaptativa import canto, pluck_trance
from mesa_mundos import Espacio
from taller import canal, en, figura, fondo, gol, hondo, llega, octavas, solo, sucesos

ESCALA = {9, 11, 0, 2, 4, 6, 7}
T3 = "/1.3333333"      # una nota del tresillo de corneta
JURAMENTO = Motivo((0, 4, 5.3333333, 6.6666667, 8, 12), (4, 1.3333333, 1.3333333, 1.3333333, 4, 4), "R! R R R 4! 5!")


def tres(n, acento=False):
    return " ".join(n + T3 for _ in range(3))


FORMA = (
    Seccion("Toque de diana", "Intro", 4, "Am Am D Am", fuerza=(0.72, 0.86)),
    Seccion("El juramento", "A", 8, "Am C,Am G Em,Am C G Am,D Em", fuerza=(0.84, 0.92)),
    Seccion("Pasar revista", "A", 8, "Am D Am D G D Em Am", fuerza=(0.84, 0.92)),
    Seccion("Reclutas", "B", 8, "C D G Em Am Bm C D", fuerza=(0.86, 0.98)),
    Seccion("Vigilia", "B", 8, "Am Em F C Dm Am E E", fuerza=(0.72, 0.84)),
    Seccion("El armero", "A", 8, "Am Am G G D D E E", fuerza=(0.86, 0.96)),
    Seccion("Suena el cuerno", "B", 8, "F G Am Am F G E E", fuerza=(0.80, 1.0), pausa=(7, 8, 16)),
    Seccion("¡Carga!", "Clímax", 8, "Am C G D F G Am E", fuerza=(1.0,)),
    Seccion("La orden entera", "Clímax", 8, "Am C,Am G D F G Em,E A", fuerza=(1.0,)),
    Seccion("Se cierra el portón", "B", 8, "Am G D Am C G Em Am", fuerza=(0.90, 0.76)),
    Seccion("Otra guardia", "Resolución", 4, "Am G D Em", fuerza=(0.78, 0.70)),
)

TEMA = {
    "Toque de diana": (f"A4/4! r/4 {tres('A4')} E5/4!", "A5/10! r/6", f"D5/4! r/4 {tres('D5')} A5/4!", "E5/6! C5/2 A4/8"),
    "El juramento": (
        f"A4/4! {tres('A4')} D5/4! E5/4!", "G5/6! A5/2 E5/4 A4/4", f"D5/4! {tres('D5')} G5/4! A5/4!", "B5/6! A5/2 E5/8",
        "E5/3! G5/1 C6/4! B5/2 A5/2 G5/4", "D5/3! G5/1 B5/4! A5/2 G5/2 D5/4", "E5/2! A5/2 C6/4! A5/2 F#5/2 D5/4", f"E5/4! {tres('E5')} B5/4! r/4"),
    "Pasar revista": (
        "A5/3! B5/1 C6/2 E6/2 D6/3! C6/1 B5/2 A5/2", "F#6/3! E6/1 D6/2 A5/2 F#5/2! A5/2 D6/4", "E6/3! D6/1 C6/2 A5/2 E5/2! A5/2 C6/2 E6/2", "D6/1 E6/1 F#6/2! A6/4! F#6/2 D6/2 A5/4",
        "B5/3! C6/1 D6/2 G6/2 F#6/2! E6/2 D6/2 B5/2", "A5/3! D6/1 F#6/2 E6/2 D6/1! E6/1 D6/1 C6/1 A5/4", "B5/2! E6/2 G6/3! F#6/1 E6/2 B5/2 G5/4", "A5/2! E6/2 C6/2 B5/2 A5/2! r/2 A5/2! r/2"),
    "Reclutas": (      # llama el trombón, contesta la trompeta: uno más cada vez
        "C4/3! C4/1 E4/2 G4/2 C5/8!", "r/2 D5/2! F#5/2 A5/2 D6/4! A5/4", "G3/3! G3/1 B3/2 D4/2 G4/8!", "r/2 B4/2! E5/2 G5/2 B5/4! G5/4",
        "A3/2! C4/2 E4/2 A4/2 C5/4! A4/4", "r/2 D5/2! F#5/2 B5/2 D6/4! B5/4", "E4/2! G4/2 C5/4! B4/2 A4/2 G4/4", f"F#5/2! A5/2 D6/4! {tres('D6')} F#5/4"),
    "Vigilia": (
        "E5/6! D5/2 C5/4 E5/4", "D5/6 B4/2 G4/8", "A4/4 C5/4 F5/6! E5/2", "E5/10! r/2 G4/4", "A4/4! D5/4 F5/4 E5/2 D5/2", "C5/6! B4/2 A4/8", "B4/4! C5/4 D5/4 F5/4", "E5/12! r/4"),
    "El armero": (
        "A3/2! r/1 A3/1 C4/2 D4/2! r/1 E4/1 D4/2 C4/2 A3/2", "r/2 E4/2! G4/2 E4/1 D4/1 E4/4! C4/2 A3/2", "G3/2! r/1 G3/1 B3/2 D4/2! r/1 E4/1 D4/2 B3/2 G3/2", "r/2 D4/2! G4/2 F#4/1 E4/1 D4/4! B3/4",
        "D4/2! r/1 F#4/1 A4/2 G4/2! r/1 F#4/1 E4/2 D4/2 F#4/2", "r/2 A4/2! C5/2 B4/1 A4/1 F#4/4! A4/4", "E4/2! r/1 E4/1 G#4/2 B4/2! r/1 A4/1 G#4/2 E4/2 B3/2", f"E4/1! F#4/1 G#4/2 B4/4! {tres('E4')} B4/4!"),
    "Suena el cuerno": (
        "C5/4! F5/8! C5/4", "D5/4! G5/8! D5/4", "E5/2! A5/10! G5/2 E5/2", "C5/2! E5/2 A4/8 r/4", "A5/4! F5/4 C5/2 F5/2 A5/4!", "B5/4! G5/4 D5/2 G5/2 B5/4!", "G#5/2! B5/2 E5/4 G#5/2! B5/2 D6/4!", "E6/8! r/8"),
    "¡Carga!": (
        "E5/3! E5/1 A5/3! B5/1 C6/3! B5/1 A5/2 E5/2", "G5/3! G5/1 C6/3! D6/1 E6/4! C6/2 G5/2", "D6/3! B5/1 G5/3! B5/1 D6/2! E6/2 D6/2 B5/2", "A5/3! D6/1 F#6/4! E6/2 D6/2 A5/4",
        "C6/3! A5/1 F5/3! A5/1 C6/2! D6/2 C6/2 A5/2", "B5/3! D6/1 G6/4! F#6/2 D6/2 B5/4", "E6/2! C6/1 A5/1 E5/2! A5/1 C6/1 E6/2! D6/1 C6/1 B5/2 A5/2", "G#5/2! B5/2 E6/3! D6/1 B5/2! G#5/2 E5/4"),
    "La orden entera": (
        "A4/2! A4/1 A4/1 D5/4! E5/2 A5/2 C6/4!", "G5/4! E5/2 G5/2 A5/2! C6/2 E6/4!", "D5/2! D5/1 D5/1 G5/4! A5/2 B5/2 D6/4!", "F#5/2! A5/2 D6/6! C6/2 A5/4",
        "A5/4! C6/4 F6/6! E6/2", "D6/4! B5/4 G5/2! B5/2 D6/4", "E6/6! B5/2 G#5/4! B5/4", "C#6/2! A5/2 E5/4! A5/8!"),
    "Se cierra el portón": (
        "E6/3! D6/1 C6/4 A5/8", "D6/3! C6/1 B5/4 G5/8", "A5/3! B5/1 D6/4 F#5/8", "E5/3! A5/1 C6/4 B5/4 A5/4", "E6/6! D6/2 C6/2 B5/2 C6/4", "B5/6! A5/2 G5/8", "E5/2! G5/2 B5/4 A5/2 G5/2 F#5/4", "A5/8! r/8"),
    "Otra guardia": (f"A4/4! r/4 {tres('A4')} D5/4", "B4/10! r/6", f"D5/4! r/4 {tres('D5')} F#5/4", "E5/8! r/4 B4/4"),
}
PIFANO = {      # el pífano adorna por encima cuando ya hay fila
    "El juramento": ("", "r/8 E6/1 G6/1 A6/1 G6/1 E6/4", "", "r/8 B6/1 A6/1 G6/1 E6/1 B5/4", "r/8 E6/2 G6/2 C6/4", "r/8 D6/2 G6/2 B5/4", "", "r/12 B5/1 E6/1 G6/1 B6/1"),
    "La orden entera": ("r/8 A6/2 G6/2 E6/4", "C6/1 E6/1 G6/2! E6/4 A6/2 G6/2 E6/4", "r/8 D6/2 G6/2 B6/4", "A6/1! F#6/1 D6/1 F#6/1 A6/4! F#6/2 D6/2 A5/4", "F6/2! A6/2 G6/2 F6/2 A6/4 G6/2 F6/2", "G6/2! B6/2 A6/2 G6/2 D6/4 B5/4", "G6/2! F#6/2 E6/4 E6/2! G#6/2 B6/4", "A6/2! E6/2 C#6/4 A5/8!"),
    "Reclutas": ("", "", "", "", "r/8 E6/1 C6/1 A5/1 C6/1 E6/4", "", "r/8 G6/1 E6/1 C6/1 E6/1 G6/4", "r/8 A6/1 F#6/1 D6/1 F#6/1 A6/4!")}
FILA = {      # las trompas y los trombones, por debajo
    "¡Carga!": ("A3/4! C4/4 E4/4! C4/4", "C4/4! E4/4 G4/8!", "B3/4! D4/4 G4/4! D4/4", "D4/4! F#4/4 A4/8!", "F3/4! A3/4 C4/4! F4/4", "G3/4! B3/4 D4/8!", "A3/2! E4/2 C4/4! A3/2! C4/2 E4/4", "E4/4! B3/4 G#3/4! B3/4"),
    "La orden entera": (f"A3/4! {tres('A3')} D4/4! E4/4!", "G4/6! E4/2 A4/4! E4/4", f"D4/4! {tres('D4')} G4/4! B4/4!", "A4/6! F#4/2 D4/8", f"F3/4! {tres('F3')} C4/4! F4/4!", "B3/4! D4/4 G4/8!", "G4/4! E4/4 G#4/4! B4/4", "A4/4! E4/4 C#4/8!"),
    "Vigilia": ("A3/8 C4/8", "G3/8 B3/8", "F3/8 A3/8", "G3/8 C4/8", "D4/8 A3/8", "E4/8 C4/8", "G#3/8 B3/8", "B3/6 G#3/6 r/4"),
    "Se cierra el portón": ("", "r/8 B3/4! D4/4", "", "r/8 E4/4! C4/4", "", "r/8 D4/4! B3/4", "", f"r/4 {tres('A3')} E4/8!")}
LLAMADAS = {
    "El juramento": ("", "", "", "r/8 E5/1! E5/1 G5/2 B5/4!", "", "", "", ""), "Pasar revista": ("", "r/8 A4/1! A4/1 D5/2 F#5/4!", "", "", "r/8 G4/1! G4/1 B4/2 D5/4!", "", "", "r/8 E5/1! E5/1 A5/2 E5/4!"),
    "El armero": ("", "r/12 A4/1! C5/1 E5/2!", "", "r/12 G4/1! B4/1 D5/2!", "", "r/12 A4/1! D5/1 F#5/2!", "", ""), "Suena el cuerno": ("", "", "r/4 E4/1! E4/1 A4/2 C5/4! r/4", "r/8 A4/1! A4/1 C5/2 E5/4!", "", "", "E5/1! E5/1 G#5/2 B5/4! E5/1! E5/1 G#5/2 B5/4!", ""),
    "¡Carga!": ("", "r/8 E5/1! E5/1 E5/2 G5/4!", "", "r/8 F#5/1! F#5/1 F#5/2 A5/4!", "", "r/8 D5/1! D5/1 D5/2 G5/4!", "", "r/8 E5/1! E5/1 G#5/2 B5/4!")}

TUBA = {
    "Toque de diana": ("", "R! - - - r r r r r r r r r r r r", "", "R! - - - r r r r 5 - - - r r r r"),
    "El juramento": ("R! - - r 5 - - r R! - - r 5 - 3 r", "R! - - - - - - r 5 - - r 3 - 5 r", "R! - - - - - - - 3 - - - 5 - - -", "R! - - r 5 - - r R! - - r r r r r", "R! - r r r r R r 3! - r r r r 5 r", "R! - - - 5 - - - - - 3 - 2 - R -", "R! - 2 - 3 - - r R! - 3 - 5 - - r", "R! - - r R! - - r r r r r r r r r"),
    "Pasar revista": ("R! - r r 5 - r r R! - r r 5 - r r", "R! - r r r r r r 3 - r r 5 - r r", "R! - - - - - - - r r r r r r r r", "R! - - - r r r r R! - 7 - 6 - 5 r", "R! - r r 3 - r r 5! - r r 3 - 2 r", "R! - - - - - 5 - 3 - - - r r r r", "R! - r R r r 3 - r 5 r r 3 - r r", "R! - r r R! - r R R - r r r r r r"),
    "Reclutas": ("R! - - - r r R r R! - 5 - R - - r", "R! - r r R - r r R! - r r 5 - 3 -", "R! - - - r r R r R! - 5 - R+12 - - r", "R! - r r R - r r 5! - 3 - 2 - R r"),
    "Vigilia": ("R! - - - - - - - - - - - r r r r", "R! - - - - - - - 5 - - - - - - -"),
    "El armero": ("R! - r R r r R - r R r r R - 5 r", "R! - r R r r 3 - r 5 r r 7 - 5 r"),
    "Suena el cuerno": ("R! - - - - - - - - - - - 5 - - -", "R! - - - - - - - - - - - R - - -", "R! - - r R - - r R - - r R - - r", "R! - - r R - - r 5 - - r 5 - - r"), ("Suena el cuerno", 6): "R! r R r R! r R r R! r R r R! r R r", ("Suena el cuerno", 7): "R! - - - R! - r r r r r r r r r r",
    "¡Carga!": ("R! - r r r r r r R! - r r r r r r", "R! - r r 5 - r r R+12! - 5 - 3 - R r", "", "R! - r r 5 - r r R! - 2 - 3 - 5 r", "R! - - - - - - - r r r r r r r r", "R! - r r 3 - r r 5! - r r 3 - 2 r", "", "R! - - r R! - - r 5! - - r 3 - 2 r"),
    "La orden entera": ("R! - - r 5 - - r R! - - r 5 - 3 r", "R! - - - - - - - R! - - - - - - -", "R! - 2 - 3 - 5 - R! - - r 5 - 3 -", "R! - r r R+12 - r r R! - r r R+12! - 5 -", "R! - - - 5 - - - R+12! - - - 5 - 3 -", "R! - - r R - 2 - 3! - - r 3 - 5 -", "R! - - - - r 5 - R! - - - - r 5 -", "R! - - r 5 - - r R! - - - - - - -"),
    "Se cierra el portón": ("R! - r r r r r r 5 - r r r r r r", "R! - - - - - r r r r r r 3 - r r", "R! - r r r r r r r r r r 5 - - -", "R! - - - - - - - r r r r r r r r", "R! - r r 5 - r r 3 - r r r r r r", "R! - - - - - - - - - r r r r r r", "R! - - - r r r r 5 - - - r r r r", "R! - - - - - - - - - - - r r r r"),
    "Otra guardia": ("R! - - - r r r r r r r r r r r r", "R! - - - - - - - r r r r r r r r"),
}
GALOPE = {      # el sintetizador galopa: larga, corta, corta
    "¡Carga!": ("R! r R R R r R R R! r R R R r 5 5", "", "R! r R R 5 r 5 5 R! r R R 3 r 3 3", "R! r r r R r R R r r r r R+12 r 5 5", "R! r R R R r 5 5 R+12! r R+12 5 5 r 3 3", "", "R! R r R R! R r R 3! 3 r 3 5! 5 r 5", "R! r R R 3! r 3 3 5! r 5 5 R+12! r r r"),
    "La orden entera": ("", "R! r r R R r r R R! r R r 5 r R r", "", "R! r r R r r R r 5! r r 5 r r 3 r", "R! r R r r r R r 5! r 5 r r r 3 r", "", "R! r r R R r r R 3! r 3 r 5 r R+12 r", ""),
    "El armero": ("R! r r R r r R r r R r r R r r R", "R! r r R r r R r r R r r 7 r 5 r"),
    ("Suena el cuerno", 4): "R! r r r R r r r R r r r R r r r", ("Suena el cuerno", 5): "R! r R r R r R r R r R r R r R r", ("Suena el cuerno", 6): "R! R R R R! R R R R! R R R R! R R R",
    "Reclutas": ("", "R! r R R r R R r R! r R R r R 5 r", "", "R! r R R r R R r R! r 5 5 r 3 R r"),
}

AMIGDALAS = Mundo(
    nombre="Respiratorio_Amigdalas", base="", bpm=136, tonica=9, escala=frozenset(ESCALA), titulo="La orden de los caballeros",
    idea="un cuartel al amanecer: una trompeta sola, luego una fila, luego la orden entera, y la carga", forma=FORMA, tema=TEMA,
    protagonistas=(
        Frase("corneta", "trompeta", vm.viento("trompeta", vel=0.86, jugadores=1), tema("Toque de diana", "Otra guardia"), tema=True),
        Frase("trompetas", "trompeta", vm.viento("trompeta", vel=0.92, jugadores=3, suelta=0.9), tema("El juramento"), tema=True),
        Frase("trompetas", "trompeta", vm.viento("trompeta", vel=0.92, jugadores=3, suelta=0.9), tema("Reclutas", compases=(1, 3, 5, 7)), tema=True),
        Frase("trompetas", "trompeta", vm.viento("trompeta", vel=0.95, jugadores=3, suelta=0.86), octavas(tema("¡Carga!", "La orden entera")), tema=True),
        Frase("trombones", "trombón", vm.viento("trombon", vel=0.92, jugadores=3), tema("Reclutas", compases=(0, 2, 4, 6)), tema=True),
        Frase("trombones", "trombón", vm.viento("trombon", vel=0.92, jugadores=3, suelta=0.86), tema("El armero"), tema=True),
        Frase("pífano solo", "pífano", vm.viento("pifano", vel=0.84, jugadores=2), tema("Pasar revista", "Se cierra el portón"), tema=True),
        Frase("trompas", "trompa", vm.viento("trompa", vel=0.88, jugadores=3), octavas(tema("Vigilia", "Suena el cuerno")), tema=True),
        Frase("pífano", "pífano", vm.viento("pifano", vel=0.82, jugadores=2), tema("¡Carga!")), Frase("pífano", "pífano", vm.viento("pifano", vel=0.8, jugadores=2), escrito(PIFANO)),
        Voz("tuba", "tuba", lambda nt, d, v: im.tuba(nt.midi, d, v), relativa(TUBA, 31, ESCALA), vel=0.86, puerta=0.86),
        Voz("galope", "bajo de sintetizador", lambda nt, d, v: ir.bajo_rodante(nt.midi, d, v, 0.55), relativa(GALOPE, 33, ESCALA), vel=0.84, puerta=0.8),
    ),
    secundarios=(
        Acordes("coral", "trombones", lambda nt, d, v: im.trombon(nt.midi, d, v, 2, 0.15), {
            "Toque de diana": figura("", "*---------------", "", "*-----------....", v=0.5), "El juramento": figura("*---*---*---*---", "*-----*-*-------", "*---*---*---*-*-", "*-------*---....", v=0.6), "Vigilia": None,
            "Reclutas": figura("....*---....*---", "*-----*-*---*---", v=0.58), "Suena el cuerno": figura("*---------------", "*---------------", "*-------*-------", "*---*---*---....", v=0.6), "La orden entera": figura("*---*---*---*---", "*-----*-*---*---", "*---*-*-*---*---", "*-------*-----..", v=0.66),
            "Se cierra el portón": figura("*-------........", "*-----------....", v=0.5), "Otra guardia": figura("*-----------....", "*---------------", v=0.48)}, entre=(48, 67), n=4, abre=0.45, cola=0.04),
        Acordes("contratiempo", "trombones", lambda nt, d, v: im.trombon(nt.midi, d, v * 0.72, 2), {      # los metales de atrás marcan el paso a contratiempo
            "Pasar revista": figura("..*...*...*...*.", "..*...*...*.*.*.", "..*..**...*...*.", "..*...*.*.*.....", v=0.58), "El juramento": figura("", "", "", "........0.1.2.1."), "Se cierra el portón": figura("..*...*...*.....", "..*...*.........", v=0.5),
            "¡Carga!": en("156", figura("..*...*...*...*.", "..*.*.*...*.*.*.", v=0.6))}, entre=(54, 71), n=3, abre=0.5, humano=4.0),
        Acordes("caballeros", "coro de caballeros", lambda nt, d, v: canto(nt.midi, d + 0.15, "a" if nt.seccion in ("¡Carga!", "La orden entera") else "o", 4, 0.06 if d < 0.6 else 0.16) * v, {      # la orden canta
            "Vigilia": None, "Reclutas": figura("*---------------", v=0.5), "¡Carga!": en("3478", figura("*-------*-------", "*---*---*---*---", v=0.6)), "La orden entera": en("2468", figura("*---------------")), "Toque de diana": figura("", "", "*---------------", "*---------------", v=0.45)}, entre=(43, 62), n=4, vel=0.6, abre=0.3),
        Acordes("pellizco de cuerdas", "cuerdas cortas", lambda nt, d, v: ir.spiccato(nt.midi, v, nt.i % 4, 0.09), {"El armero": en("125678", figura("b.bt.b.tb.bt.b.t", "b.bt.btb..bt.btt", "", "", "b..tb..tb.t.b..t", "b..bt..bt.b.t.b.", "bbtbbtbbtbbtbtbt", "b...b...b...b...", v=0.58)), "¡Carga!": en("3578", figura("b.btb.btb.btb.bt", "b.tbb.tbb.tbt.tt", v=0.6)), "Suena el cuerno": figura("", "", "", "", "b...b...b...b...", "b.b.b.b.b.b.b.b.", "bbbbbbbbbbbbbbbb", "b.b.", v=0.56)},
                entre=(50, 71), n=4, abre=0.5, humano=3.0),
        Frase("segunda fila", "trompeta", vm.viento("trompeta", vel=0.8, jugadores=2, suelta=0.9), segunda(tema("El juramento"), 3)),
        Frase("fila", "trombón", vm.viento("trombon", vel=0.92, jugadores=3), escrito(FILA)),
        Frase("llamadas", "trompeta", vm.viento("trompeta", vel=0.85, jugadores=2, suelta=0.8), escrito(LLAMADAS)),
        Acordes("golpes de metal", "trombones", lambda nt, d, v: im.trombon(nt.midi, d, v, 3), {
            "El juramento": figura("*-..*...*...*...", "*-....*.*-......", "*-..*...*...*-*-", "*-......*-*-*...", v=0.78), "Pasar revista": figura("*-......*-......", "*-....*...*-....", v=0.7), "Reclutas": figura("*-....*-*-......", "..*...*...*-*-..", "*-....*-*-....*-", "*-*-..*-..*-*-..", v=0.76),
            "El armero": figura("*..*..*..*..*...", "*..*..*..*..*.*.", v=0.76), "¡Carga!": en("13578", figura("*-..*-..*-..*-*-", "*-....*-*-....*-", "*-..*-*-..*-*-..", "*-*-..*-*-*-....", "*-------*-......", "", "*..*..*..*..*...", "*-..*-..*.*.....", v=0.8)), "La orden entera": en("124678", figura("*...*...*...*...", "*-....*-*-..*-..", "", "*-..*-*-*-......", "", "*-....*-....*-..", "*---*---*---*---", "*-..*-*-*-......", v=0.78))}, entre=(43, 60), n=3, abre=0.5),
        Acordes("destellos", "pluck", lambda nt, d, v: pluck_trance(nt.midi, d, 0.9) * v, {"¡Carga!": en("2468", figura("0.12.3.21.23.4.3", "4.32.1.23.45.6.5", "", "0123.2.1.234.5.4", "", "7.65.4.3.2.1.2.3", "", "0.1.2.3.45674567", v=0.54)), "La orden entera": en("1357", figura("0.2.4.6.5.3.1.2.", "", "6.4.2.0.1.3.5.7.", "", "0.1.2.4.5.4.2.1.", "", "7.5.4.2.4.5.7.5.", v=0.54)), "El armero": figura("", "", "", "", "0..2..3..2..1.3.", "3..2..0..1..2.3.", "0.2.3.2.0.2.3.4.", "0.2.3.4.5.4.3.2.", v=0.5)},
                entre=(64, 80), n=4, abre=0.6),
    ),
    percusion=(
        Golpes("bombo", "bombo de marcha", lambda v, k: ir.bombo_marcha(v, k % 4), {
            "Toque de diana": gol("0000 1000 0000 1010"), "El juramento": gol("1010 1019 0000 1110 1500 1000 0019 1100"), "Pasar revista": gol("1010 1005 0000 0010 1019 0000 1510 1hh0"), "Reclutas": gol("1010 1115 1019 1111 1510 1115 1019 1110"), "Vigilia": gol("1000 0000 1000 0000 1000 0000 1010 1111"),
            "El armero": gol("3410 341a 3410 3419 3414 34h1 3411 3hh1"), "Suena el cuerno": gol("1000 1000 1010 1010 1010 1010 1111 1100"), "¡Carga!": gol("1111 0000 1131 1151 1000 131h 0110 1hh1"), "La orden entera": gol("1011 0010 1019 1510 1000 1111 0h0h 1110"), "Se cierra el portón": gol("1010 1000 0010 1000 1010 0000 1000 0010"),
            "Otra guardia": gol("1000 0000 1000 0000")}, bombo=True),
        Golpes("caja", "caja militar", lambda v, k: ir.caja_militar(v, k % 6), {
            "Toque de diana": gol("0000 0000 0000 009a"), "El juramento": gol("1Tab 1TM0 0000 007i 13Ty 1b00 0b0b e0M7"), "Pasar revista": gol("3b3b 0b00 0000 Ta00 TbMb 0000 7777 M9M0"), "Reclutas": gol("0101 0T0T 0b0b 1bT7 01sM 0TTa 0K0K Mye7"), "Vigilia": gol("0000 0000 0000 000s 0000 000x x0x0 xxxx"),
            "El armero": gol("0T0T 0000 010b 0TKa TaTa 0000 T0TM MMMi"), "Suena el cuerno": gol("xx00 xxs0 xxxx xxxx 7777 7777 iiii i700"), "¡Carga!": gol("TTTT 0000 1T1T 0a7K 0101 3TbT 0000 i7ii"), "La orden entera": gol("1TaT 0000 TaTM 007i 000T 0101 e7ey 1Mii"),
            "Se cierra el portón": gol("9b9b 9b90 90b0 ba90 9b00 9000 90b0 0000"), "Otra guardia": gol("0000 0000 009a 0000")}, pan=0.06),
        Golpes("platos", "platos de mano", lambda v, k: ir.platos_mano(v, k % 4, 1.8), {
            "El juramento": solo(8, c1="X...............", c3="x...............", c5="X...............", c8="........X......."), "Pasar revista": solo(8, c1="x...............", c5="x...............", c8="X.......X......."), "Reclutas": solo(8, c1="X...............", c4="x...............", c7="X..............."), "Suena el cuerno": solo(8, c1="x...............", c3="X...............", c5="X..............."),
            "¡Carga!": gol("1000 1000 1010 1000 1010 1000 1010 1111"), "La orden entera": gol("1010 1000 1010 1000 1010 1000 1010 1010"), "Se cierra el portón": solo(8, c1="x...............")}, pan=-0.1),
        Golpes("timbales", "timbal", lambda n, v, k: ir.timbal(n, v, k % 4, 1.0), {
            "Toque de diana": gol("9000 0000 9000 00aa"), "El juramento": gol("1000 0009 1000 00aa 1000 0099 1090 aa77"), "Reclutas": gol("1010 1a1a 1010 1aaa 1010 1a1a 11aa 1777"), "Vigilia": gol("9000 0000 0000 0009 9000 0000 0000 0077"), "Suena el cuerno": gol("1000 1000 1010 1aaa 1a1a aaaa 7777 7700"),
            "¡Carga!": gol("1000 1b1a 1000 1a77 1000 1b1b 7777 1010"), "La orden entera": gol("1a19 10aa 1a19 1a77 1a19 1aaa 1a1a 1aii"), "Se cierra el portón": gol("9000 0000 9000 0009 0000 0000 0000 9000")}, tonos=("R", "5", "R", "R", "5"), lo=36, humano=3.0),
        Golpes("pasos de hierro", "armadura", lambda v, k: ir.armadura(v, k % 6), {      # la tropa anda: dos pasos por compás
            "El juramento": gol("9090 9099 9090 9900 9090 909a 9099 9900"), "Pasar revista": gol("9999 9999 999a 9990 9999 9a99 9999 9900"), "Reclutas": gol("9000 9090 9090 9999 9999 999a a9a9 aaaa"), "El armero": gol("5555 0000 5555 0000 c5c5 5555 0000 cccc"), "La orden entera": gol("0000 a999 0000 99a9 9999 0000 aaaa 0000"),
            "Se cierra el portón": gol("9090 9090 9090 9000 9090 9000 9000 0000")}, pan=0.25, zigzag=0.2),
        Golpes("yunque", "yunque", lambda v, k: im.yunque((76, 81, 76, 79)[k % 4], v, k % 3, 0.6), {"El armero": gol("0500 0040 0500 0b00 0500 0050 0502 0400"), ("Suena el cuerno", 6): "X...X...X...X..."}, pan=-0.3),
        Golpes("cascos", "casco", lambda v, k: ir.casco(v, k), {"¡Carga!": gol("WWWW 0000 WWWW 0000 WWzW 0000 WWWW zzzz"), ("Suena el cuerno", 4): "............o.oo", ("Suena el cuerno", 5): "o.oo....o.oo.ooo", ("Suena el cuerno", 6): "o.ooo.oox.xxx.xx", "La orden entera": gol("1010 0000 1b1b 0000 1b1b 0000 1b1b 0000")}, zigzag=0.3),
    ),
    motivo=JURAMENTO,
    registro={"trompeta": (52, 89), "trombón": (38, 75), "pífano": (64, 96), "trompa": (44, 80), "tuba": (28, 55), "bajo de sintetizador": (28, 60), "trombones": (40, 72), "coro de caballeros": (40, 70), "cuerdas cortas": (45, 82), "pluck": (60, 100), "timbal": (33, 55)},
    ambiente=(
        fondo("patio", "patio", lambda c: ir.patio(c.p.n, 1, 6), 0.7),
        Golpes("caja en la muralla", "caja militar", lambda v, k: ir.caja_militar(v * 0.8, k % 6), {      # al explorar, la guardia sigue marcando el paso
            "Toque de diana": gol("0000 0000 9baa 0000"), "El juramento": gol("9baa 9b90 9baa 90ba 9b9b 9a90 9baa 9000"), "Pasar revista": gol("b9b9 b9ba b9b7 aab0 bab9 b9ab b9a9 9090"), "Reclutas": gol("0909 0a0a 090b 9ba0 0909 0a9a 0b0b aaa0"), "Vigilia": gol("9000 0009 0000 9000 0000 0009 9000 0000"),
            "El armero": gol("0a0a 0b09 090b 0aba a0a0 0b0b a0a9 9990"), "Suena el cuerno": gol("7000 7090 7070 7090 7777 7777 aaaa 9000"), "¡Carga!": gol("llll lll7 9l9l lbla llll blll llal 9990"), "La orden entera": gol("9baa 9b9b abaa 9bb0 9ba9 a9a9 9b9b 9a90"), "Se cierra el portón": gol("9b90 9000 90b0 b900 9b00 0000 9000 0000"), "Otra guardia": gol("0000 9ba0 0000 9000")}, pan=0.45),
        Golpes("ronda", "armadura", lambda v, k: ir.armadura(v, k % 6), {"Toque de diana": gol("9090 9090 9090 9000"), "Vigilia": gol("9000 9000 9000 9000 9000 9000 9000 0000"), "Otra guardia": gol("9090 9090 9090 9000"), "Se cierra el portón": gol("9090 9090 9090 9090 9090 9000 9000 0000")}, zigzag=0.5),
        Frase("eco del toque", "trompeta", vm.viento("trompeta", vel=0.7, jugadores=1), escrito({"Toque de diana": ("", f"r/12 E5/4!", "A5/6 r/10", ""), "Vigilia": ("", "", "", f"r/4 {tres('E4')} A4/8", "", "", "", ""), "Otra guardia": ("", f"r/8 {tres('G4')} D5/4", "", "")})),
        sucesos("el patio", "lejos", *((s, cc, p, f, g, pan) for s, cc, p, f, g, pan in (
            ("Toque de diana", 0, 8, lambda: ir.estandarte(0.7, 0), 0.7, 0.5), ("Toque de diana", 2, 0, lambda: ir.estandarte(0.6, 1), 0.6, -0.6), ("El juramento", 7, 12, lambda: ir.espada(0.7, 1), 0.7, 0.4), ("Pasar revista", 3, 8, lambda: ir.estandarte(0.7, 2), 0.6, -0.5), ("Reclutas", 0, 8, lambda: ir.armadura(0.8, 2), 0.7, 0.6),
            ("Vigilia", 1, 8, lambda: ir.estandarte(0.6, 3), 0.7, 0.6), ("Vigilia", 3, 0, lambda: ir.espada(0.5, 2), 0.4, -0.6), ("Vigilia", 5, 8, lambda: ir.estandarte(0.6, 4), 0.7, -0.4), ("El armero", 1, 14, lambda: im.yunque(81, 0.7, 1, 0.9), 0.6, 0.5), ("El armero", 3, 14, lambda: im.yunque(76, 0.7, 2, 0.9), 0.6, -0.5), ("El armero", 5, 14, lambda: im.yunque(83, 0.7, 0, 0.9), 0.6, 0.5),
            ("Suena el cuerno", 0, 0, lambda: ir.estandarte(0.8, 5), 0.8, 0.5), ("Suena el cuerno", 3, 8, lambda: ir.estandarte(0.8, 6), 0.8, -0.5), ("Se cierra el portón", 7, 8, lambda: im.lamina(0.8, 3, 1.6), 0.8, 0.0), ("Otra guardia", 1, 0, lambda: ir.estandarte(0.6, 7), 0.6, 0.5)))),
    ),
    climax=(
        llega("El juramento", None, golpe=lambda: [hondo(28, 1.0, 1, 0.3)], redoble=lambda v, k: ir.caja_militar(v, k % 6), patron=("........xxxxxxxx",), gr=0.4),
        llega("Pasar revista", None, golpe=lambda: [hondo(28, 0.9, 2, 0.25)], redoble=lambda v, k: ir.caja_militar(v, k % 6), patron=("............xxxx",), gr=0.35),
        llega("Reclutas", lambda s: ir.plato_crece(s, 0.8, 1), 8.0, 0.35, golpe=lambda: [hondo(29, 1.0, 3, 0.3)]),
        llega("Vigilia", lambda s: im.soplo(s, False, 0.7, 1), 8.0, 0.3),
        llega("El armero", lambda s: ir.espada(0.9, 0, s), 6.0, 0.5, golpe=lambda: [(im.yunque(69, 0.95, 1, 1.4), 0.5), hondo(28, 1.0, 4, 0.32)]),
        llega("Suena el cuerno", lambda s: ir.plato_crece(s, 0.9, 2), 10.0, 0.4, golpe=lambda: [hondo(24, 1.6, 5, 0.4)]),
        llega("¡Carga!", lambda s: ir.espada(1.0, 3, s), 8.0, 0.8, golpe=lambda: [hondo(26, 1.8, 6, 0.42), (ir.platos_mano(1.0, 3), 0.45)]),
        llega("La orden entera", lambda s: ir.plato_crece(s, 1.0, 4), 12.0, 0.45, golpe=lambda: [hondo(26, 1.6, 7, 0.38)]),
        llega("Se cierra el portón", None, golpe=lambda: [(im.lamina(0.9, 2, 1.8), 0.35), hondo(26, 1.4, 8, 0.32)]),
        llega("Otra guardia", lambda s: im.soplo(s, True, 0.7, 2), 8.0, 0.25),
        llega("Toque de diana", lambda s: im.soplo(s, True, 0.7, 3), 10.0, 0.25),
    ),
    mesa={
        "corneta": canal(M, 0.0, "trompeta", sala=-9, eco=-14, tema=True), "trompetas": canal(M, 0.0, "trompeta", hueco=(240, 13000), eco=-24, tema=True), "trombones": canal(M, 0.0, "trombon", pan=-0.06, tema=True), "pífano solo": canal(M, -1.0, None, hueco=(500, 11000), eq=((2600, 1.5, 0.9),), sala=-12, eco=-20, tema=True),
        "trompas": canal(M, 0.0, "trompa", hueco=(140, 6500), eco=-22, tema=True), "pífano": canal(M, -5.0, "flauta", pan=0.3, sala=-12), "segunda fila": canal(M, -5.0, "trompeta", pan=-0.3, cede=2),
        "tuba": canal(B, -0.5, "tuba"), "galope": canal(B, -1.5, "bajo", hueco=(38, 3200)),
        "coral": canal(R, -6.0, "trombon", hueco=(150, 3800), ancho=1.4, sala=-11, cede=5), "contratiempo": canal(R, -6.5, "trombon", hueco=(220, 5000), ancho=1.4, cede=4), "caballeros": canal(R, -5.5, "coro", cede=4), "pellizco de cuerdas": canal(R, -4.5, None, hueco=(180, 8500), ancho=1.3, sala=-15, cede=4),
        "bombo": canal(P, 1.0, "bombo", hueco=(32, 3500), sala=-20), "caja": canal(P, -2.5, "caja", hueco=(200, 8500), sala=-15), "platos": canal(P, -3.0, "platos", hueco=(450, 12000)), "timbales": canal(P, -3.0, "tambor", hueco=(60, 3400), sala=-14), "pasos de hierro": canal(P, -8.5, "metal", hueco=(900, 9500)), "yunque": canal(P, -4.5, "metal", sala=-13),
        "cascos": canal(P, -4.5, "madera", hueco=(150, 6000), sala=-18),
        "fila": canal(C, -2.0, "trombon", pan=-0.25, cede=4), "llamadas": canal(C, -3.5, "trompeta", pan=0.5, sala=-9, eco=-14, cede=2), "golpes de metal": canal(C, -1.5, None, hueco=(105, 5000), eq=((1600, 2.0, 0.9),), pan=0.12, ancho=1.3, sala=-16, cede=4), "destellos": canal(C, -4.5, "arpegio", hueco=(420, 9500)), "llegadas": canal(C, 0.0, "llegadas"),
        "patio": canal(A, -9.0, None, hueco=(220, 7000), ancho=1.4, sala=-16, cede=4), "caja en la muralla": canal(A, -8.0, "golpes lejanos", hueco=(220, 8000), sala=-4), "ronda": canal(A, -9.0, "golpes lejanos", hueco=(700, 10000)), "eco del toque": canal(A, -5.0, "trompeta", pan=-0.4, sala=-2, eco=-8, cede=2), "lejos": canal(A, -6.0, None, hueco=(200, 9000), sala=-7, cede=2),
    },
    cortes={("El juramento", 7): "############.###", ("Reclutas", 7): "#######.########", ("La orden entera", 7): "###.###.########", ("Pasar revista", 7): "##########..##..", ("El armero", 3): "##############..",
            ("¡Carga!", 3): "##############..", ("¡Carga!", 7): "###.##.#########", ("La orden entera", 3): "##############..", ("Se cierra el portón", 5): "############...."},
    espacio=Espacio(salas={A: (3.2, 6000), R: (2.0, 5500), M: (1.7, 7500), B: (0.5, 1500), P: (0.9, 7500), C: (1.3, 7000)}, resonancias=((262, 0.4, 2), (524, 0.3, 2)), eco=4, bombeo=0.12),
)
