"""
PULMONES: EL ARCHIPIÉLAGO DE LAS NUBES (138 BPM, La mixolidio). 80 compases, 2 min 19 s.

La idea son las alas: dos cuartas seguidas que abren el cielo. Todo se mueve en olas de dos compases: la corriente sube en uno y baja en
el siguiente. Trompas, flauta y cuerdas; los trombones son el barco volador, que tapa el sol a mitad de la canción y vuelve en el clímax.
"""
import instrumentos_mundos as im
import instrumentos_respiratorio as ir
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Voz, escrito, fijo, relativa, segunda, tema
from generar_musica_adaptativa import bombo, pluck_trance, tom
from mesa_mundos import Espacio
from taller import canal, figura, fondo, gol, hondo, llega, octavas, solo, sucesos

ESCALA = {9, 11, 1, 2, 4, 6, 7}
ALAS = Motivo((0, 2, 4, 12, 14), (2, 2, 8, 2, 2), "5! R+12 4+12! 3+12 5+12")

FORMA = (
    Seccion("Sobre las nubes", "Intro", 4, "Asus4 A G D", fuerza=(0.72, 0.88)),
    Seccion("La primera isla", "A", 8, "A G A E D A Bm,E A", fuerza=(0.84, 0.92)),
    Seccion("Corriente que sube", "A", 8, "D A G D Bm F#m G E", fuerza=(0.86, 0.95)),
    Seccion("Entre islas", "B", 8, "F G A A F G C#m F#m", fuerza=(0.90, 0.97)),
    Seccion("Calma en lo alto", "B", 8, "Dmaj7 A Dmaj7 A Bm7 F#m G E", fuerza=(0.74, 0.84)),
    Seccion("El barco volador", "B", 8, "Am F C G Am F Dm E", fuerza=(0.86, 1.0), pausa=(7, 12, 16)),
    Seccion("Persecución entre velas", "A", 8, "A G D A F#m Bm G E", fuerza=(0.92, 0.98)),
    Seccion("Abordaje", "Clímax", 8, "A G A E F#m D G E", fuerza=(1.0,)),
    Seccion("Por encima de todo", "Clímax", 8, "D A Bm F#m G D E E", fuerza=(1.0,)),
    Seccion("Estela de viento", "B", 8, "D A G D Bm A G E", fuerza=(0.92, 0.80)),
    Seccion("Otra isla", "Resolución", 4, "A G D E", fuerza=(0.82, 0.70)),
)

TEMA = {
    "Sobre las nubes": ("r/8 E4/2 A4/2 D5/4", "C#5/10 r/6", "r/6 G4/2 B4/2 D5/6", "A4/12 r/4"),
    "La primera isla": (
        "E4/2! A4/2 D5/8! C#5/2 E5/2", "B4/10 r/2 G4/2 B4/2", "E5/2! A5/2 D6/6! E6/2 C#6/2 A5/2", "B5/12 r/4",
        "A5/4! F#5/2 D5/2 F#5/6! A5/2", "E5/8 C#5/4 A4/4", "D5/3! F#5/3 B5/2 G#5/4! B5/4", "A5/12! r/4"),
    "Corriente que sube": (
        "D5/2 F#5/2 A5/2 D6/6! C#6/2 B5/2", "A5/3 B5/1 C#6/4! E5/2 A5/2 C#6/2 E6/2", "D6/6! B5/2 G5/4 B5/4", "A5/10! r/2 F#5/2 A5/2",
        "D5/2 F#5/2 B5/2 F#6/6! E6/2 D6/2", "C#6/3 D6/1 E6/4! C#6/2 A5/2 F#5/4", "B5/2 D6/2 G6/6! F#6/2 E6/2 D6/2", "E6/6! D6/2 B5/4 G#5/4"),
    "Entre islas": (
        "C5/3! F5/3 A5/2 G5/4! F5/4", "D5/3! G5/3 B5/2 A5/4! G5/4", "E5/3! A5/3 C#6/2 B5/2! C#6/2 E6/4", "E6/2 C#6/2 A5/4 r/2 E5/2 A5/2 C#6/2",
        "C6/6! A5/2 F5/4 A5/4", "D6/6! B5/2 G5/4 D6/4", "E6/4! C#6/4 G#5/4 C#6/4", "A5/8! C#6/4 B5/4"),
    "Calma en lo alto": (
        "F#5/8 A5/4 C#6/4", "E6/10 C#6/6", "D6/6 C#6/2 F#5/8", "A5/6 B5/2 C#6/8", "D6/4 F#6/8! E6/4", "C#6/8 A5/4 F#5/4", "B5/6 A5/2 G5/2 B5/2 D6/4", "E5/4 G#5/4 B5/8!"),
    "El barco volador": (
        "E3/2! A3/2 D4/8! C4/2 E4/2", "A3/10! r/2 F3/2 A3/2", "G3/2! C4/2 F4/6! E4/2 D4/2 C4/2", "B3/12! r/4",
        "A3/3! C4/1 E4/4! D4/2 C4/2 B3/2 A3/2", "C4/3! A3/1 F3/4 A3/4! C4/4", "D4/3! F4/1 A4/4! G4/2 F4/2 E4/2 D4/2", "E4/6! G#4/2 B4/4! r/4"),
    "Persecución entre velas": (
        "A5/2! E5/1 A5/1 C#6/2! B5/1 A5/1 E5/2! A5/2 C#6/4", "B5/2! G5/1 B5/1 D6/2! C#6/1 B5/1 G5/2! B5/2 D6/4", "F#6/2! D6/1 A5/1 D6/2! E6/1 F#6/1 A5/2! D6/2 F#6/4", "E6/3! C#6/1 A5/2 C#6/2 E6/4! r/4",
        "C#6/2! A5/1 F#5/1 A5/2! C#6/1 F#6/1 E6/2! C#6/2 A5/4", "D6/2! B5/1 F#5/1 B5/2! D6/1 F#6/1 D6/2! B5/2 F#5/4", "B5/1 D6/1 G6/2! D6/1 B5/1 G5/2! B5/1 D6/1 G6/2! F#6/1 E6/1 D6/2", "E6/2! B5/2 G#5/2! B5/2 E6/1! F#6/1 G#6/1 B5/1 E6/4"),
    "Abordaje": (
        "E5/2! A5/2 D6/6! C#6/2 E6/4!", "B5/6! D6/2 G5/2 B5/2 D6/4", "E6/2! C#6/2 A5/4! B5/2 A5/2 C#6/2 E6/2", "B5/3! C#6/1 D6/4! B5/4 G#5/4",
        "C#6/2! F#6/6! E6/2 C#6/2 A5/4", "D6/2! A5/2 F#5/2 A5/2 D6/6! E6/2", "D6/3! B5/3 G5/2 B5/3! D6/3 G6/2", "G#6/6! E6/2 B5/4 D6/4"),
    "Por encima de todo": (
        "F#6/10! E6/2 D6/2 A5/2", "C#6/4! E6/8! C#6/2 B5/2", "D6/2 F#6/2 B6/8! A6/2 F#6/2", "A6/6! F#6/2 C#6/4 F#6/4", "G6/4! F#6/2 E6/2 D6/4! B5/4", "A5/2 D6/2 F#6/4! A6/6! F#6/2", "G#6/3! F#6/1 E6/4 B5/2! E6/2 G#6/4", "B6/8! G#6/4 E6/4"),
    "Estela de viento": (
        "A5/6! F#5/2 D5/4 F#5/4", "E5/6! C#5/2 A4/8", "B5/6! G5/2 D5/4 G5/4", "F#5/6 D5/2 A4/8", "D6/4! B5/2 F#5/2 D5/4 F#5/4", "E5/2 A5/2 C#6/8! B5/2 A5/2", "D5/2 G5/2 B5/4! A5/4 G5/4", "G#5/10! r/6"),
    "Otra isla": ("E4/2! A4/2 D5/6! C#5/2 r/4", "r/2 G4/2 B4/2 D5/4! B4/2 G4/4", "F#4/2 A4/2 D5/10! r/2", "B4/12 r/4"),
}
RESPUESTAS = {      # lo que contesta la flauta mientras cantan las trompas
    "La primera isla": ("r/6 A5/1 B5/1 C#6/2 E6/2 A6/4", "r/4 D6/2 B5/2 G5/4 r/4", "", "r/4 G#6/2 F#6/2 E6/2 B5/2 G#5/4", "r/8 D6/2 F#6/2 A6/4", "r/8 E6/1 F#6/1 E6/1 C#6/1 A5/4", "", "r/4 C#6/2 E6/2 A6/6! r/2"),
    "Entre islas": ("r/8 F6/1 E6/1 D6/1 C6/1 A5/4", "r/8 G6/1 F#6/1 E6/1 D6/1 B5/4", "", "r/8 A6/1 G6/1 E6/1 C#6/1 A5/4", "r/8 A6/4 F6/4", "r/8 B6/4 G6/4", "", "r/4 F#6/2 C#6/2 A5/8"),
    "El barco volador": ("", "r/8 F6/2 E6/2 C6/4", "", "r/6 D6/2 G6/2 F6/2 D6/4", "", "r/8 A6/2 G6/2 F6/4", "", "")}
CONTRA = {      # las trompetas y las trompas, por debajo del vuelo
    "Por encima de todo": ("D4/2! F#4/2 B4/8! A4/2 F#4/2", "E4/4! A4/4 C#5/8", "F#4/2! B4/2 D5/8! C#5/2 B4/2", "A4/4! C#5/4 F#5/8!", "D5/2! B4/2 G4/4 B4/2 D5/2 G5/4", "F#5/4! D5/4 A4/8", "B4/2! E5/2 G#5/8! F#5/2 E5/2", "E5/4! B4/4 G#4/4 E4/4"),
    "Corriente que sube": ("F#4/8 A4/8", "E4/8 C#4/8", "D4/6 G4/2 B4/8", "F#4/12 r/4", "D4/8 F#4/8", "A4/8 C#4/8", "G4/4 B4/4 D5/8", "G#4/8 E4/8"),
    "Estela de viento": ("r/8 A4/2 D5/2 F#5/4", "", "r/8 D4/2 G4/2 B4/4", "", "r/8 F#4/2 B4/2 D5/4", "", "r/8 G4/2 B4/2 D5/4", "E4/12 r/4")}
BARCO = {      # los trombones del barco contestan en el abordaje
    "Abordaje": ("", "G3/2! D4/2 G4/8! F#4/2 D4/2", "", "E3/2! B3/2 E4/8! D4/2 B3/2", "F#3/4! A3/4 C#4/8", "", "G3/3! B3/3 D4/2 G4/8!", "E4/3! D4/1 B3/4 G#3/8!"),
    "Persecución entre velas": ("", "", "", "A3/2! E4/2 A4/6! r/6", "", "", "", "E3/2! B3/2 E4/6! r/6")}

HONDOS = {
    "Sobre las nubes": ("R! - - - - - - - - - - - - - - -", "R! - - - - - - - - - - - r r r r"),
    "La primera isla": ("R! - - - - - - - 5 - - - R+12 - - -", "R! - - - - - - - 5 - - - 3 - 2 -", "R! - - - 5 - - - R+12 - - - 5 - - -", "R! - - - - - r r 5 - - - R - 5 -"),
    "Corriente que sube": ("R! - - - 3 - - - 5 - - - R+12 - - -", "R+12! - - - 5 - - - 3 - - - R - - -"),
    "Entre islas": ("R! - R - r r R - r r R - 5 - R -", "R! - R - r r R - 5 - 3 - R - 5 -", "R! - R - r r R+12 - r r 5 - 3 - R -", "R! - R - r r 5 - r r R+12 - 5 - 3 -"),
    "Calma en lo alto": ("R! - - - - - - - - - - - - - - -", "R - - - - - - - 5 - - - - - - -"),
    "El barco volador": ("R! - - R - - R - - - - - 5 - 3 -", "R! - - R - - R - - - - - R - 5 -", "R! - - R - - R - - - 5 - R+12 - 5 -", "R! - - R - - R - R - R - R - R -"),
    "Persecución entre velas": ("R! r R R+12 r R R r R! r R R+12 r 5 3 r", "R! r R R+12 r R R r R! r 5 R+12 r 5 R r", "R! r R R+12 r R R r R! R r R+12 r 3 5 r"),
    "Abordaje": ("R! - R - r r R - R+12! - 5 - R - 5 -", "R! - R - r r R - 5! - R - 3 - 5 -", "R! - R r R - R r R+12! - R+12 r 5 - 3 -"),
    "Por encima de todo": ("R! - - R - - 5 - R+12! - - 5 - - 3 -", "R! - - R - - 3 - 5! - - 3 - - 2 -", "R! - - 5 - - R+12 - R+12! - - 5 - - R -"),
    "Estela de viento": ("R! - - - - - - - 5 - - - - - - -", "R! - - - - - - - - - - - 5 - 3 -"),
    "Otra isla": ("R! - - - - - - - - - - - r r r r", "R! - - - - - - - 5 - - - - - - -"),
}
OLA = {      # la corriente: sube un compás y baja en el siguiente, y en cada sección con otro oleaje
    "Sobre las nubes": figura("0...1...2...3...", "4...3...2...1...", v=0.5),
    "La primera isla": figura("0.1.2.3.4.5.6.7.", "7.6.5.4.3.2.1.0.", v=0.54),
    "Corriente que sube": figura("0123456745671234", "7654321043210123", v=0.52),
    "Entre islas": figura("0..2..4..5..6.7.", "7..5..4..3..2.0.", v=0.56),
    "Calma en lo alto": figura("0.....2.....4...", "..5.....4.....3.", v=0.46),
    "El barco volador": figura("0.1.0.2.0.3.0.2.", "0.1.0.2.0.4.3.1.", v=0.5),
    "Estela de viento": figura("7..6..5..4..3.2.", "1..2..3..4..5.4.", v=0.52),
    "Otra isla": figura("0...2...4...6...", "7...5...3...1...", v=0.48),
}


def _mece(i):
    """Las cuerdas respiran con la ola: se hinchan en el compás que sube y ceden en el que baja."""
    return [(0, 16, None, 0.74 if i % 2 == 0 else 0.58)]


PULMONES = Mundo(
    nombre="Respiratorio_Pulmones", base="", bpm=138, tonica=9, escala=frozenset(ESCALA), titulo="El archipiélago de las nubes",
    idea="islas que flotan: el aire te sube, te baja y te lleva, y un barco enorme tapa el sol", forma=FORMA, tema=TEMA,
    protagonistas=(
        Frase("trompas", "trompa", vm.viento("trompa", vel=0.88, jugadores=3), octavas(tema("Sobre las nubes", "La primera isla", "Entre islas", "Otra isla")), tema=True),
        Frase("flauta", "flauta", vm.viento("flauta", vel=0.84, jugadores=1), tema("Corriente que sube", "Calma en lo alto", "Persecución entre velas"), tema=True),
        Frase("clarinete", "clarinete", vm.viento("clarinete", vel=0.84, jugadores=1), tema("Estela de viento"), tema=True),
        Frase("trombones", "trombón", vm.viento("trombon", vel=0.92, jugadores=3), tema("El barco volador"), tema=True),
        Frase("trompetas", "trompeta", vm.viento("trompeta", vel=0.92, jugadores=2), octavas(tema("Abordaje")), tema=True),
        Voz("violines", "violines", lambda nt, d, v: ir.cuerdas(nt.midi, d, v, nt.i % 3, 0.07, 0.16, 1.15), tema("Por encima de todo"), vel=0.86, puerta=1.0, tema=True),
        Frase("flauta alta", "flauta", vm.viento("flauta", vel=0.8, jugadores=1), tema("Abordaje", "Por encima de todo")),
        Frase("clarinete doble", "clarinete", vm.viento("clarinete", vel=0.76, jugadores=1), octavas(tema("Corriente que sube", "Persecución entre velas"))),
        Frase("respuestas", "flauta", vm.viento("flauta", vel=0.74, jugadores=1), escrito(RESPUESTAS)),
        Frase("contracanto", "trompa", vm.viento("trompa", vel=0.86, jugadores=3), escrito(CONTRA)),
        Voz("contrabajos", "contrabajos", lambda nt, d, v: ir.cuerdas(nt.midi, d, v, nt.i % 3, 0.05, 0.10, 0.8), relativa(HONDOS, 33, ESCALA), vel=0.80, puerta=0.96),
        Linea("sub", "sub", lambda c: im.sint_sub_redondo, relativa(HONDOS, 33, ESCALA), puerta=0.92),
    ),
    secundarios=(
        Acordes("cuerdas", "cuerdas", lambda nt, d, v: ir.cuerdas(nt.midi, d, v, nt.voz, 0.30, 0.35, 0.85), {s: _mece for s in ("Sobre las nubes", "La primera isla", "Corriente que sube", "Calma en lo alto", "Estela de viento", "Otra isla", "Por encima de todo", "Abordaje")} | {"El barco volador": None},
                entre=(50, 72), n=4, abre=0.35, cola=0.15),
        Acordes("oleaje", "clarinetes", lambda nt, d, v: im.clarinete(nt.midi, d, v), OLA, entre=(52, 70), n=4, abre=0.45, puerta=1.6, humano=4.0),
        Acordes("trémolo", "cuerdas cortas", lambda nt, d, v: ir.spiccato(nt.midi, v, nt.i % 4, 0.09), {      # el ostinato de las velas
            "Entre islas": figura("b.bm.m.tb.b.m.t.", "b.bm.m.t.t.m.b.m", v=0.58), "Persecución entre velas": figura("bbmbtbmbbbmbtbmt", "bbmbtbmbbtmbbmtm", "bbmtbbmtbbmtbmtm", v=0.56), "Abordaje": figura("b.mbt.mbb.mbt.mt", "b.mbt.mbbmtmbmtt", v=0.56),
            "El barco volador": figura("", "", "", "............bmtt", "b...b...b...b...", "b...b...b.b.b.b.", "b.b.b.b.b.b.b.b.", "bbbbbbbbbbbb....", v=0.56)}, entre=(48, 69), n=4, abre=0.5, humano=3.0),
        Acordes("coral", "trompa", lambda nt, d, v: im.trombon(nt.midi, d, v * 0.9, 2, 0.25), {"Entre islas": None, "Por encima de todo": None, "Abordaje": figura("*-------*---*---", "*-------*-------", v=0.62)}, entre=(48, 67), n=3, vel=0.6, abre=0.5),
        Voz("segunda flauta", "flauta", lambda nt, d, v: im.clarinete(nt.midi, d, v), segunda(tema("Calma en lo alto"), 5), vel=0.6),
        Acordes("destellos", "pluck", lambda nt, d, v: pluck_trance(nt.midi, d, 0.8) * v, {      # la electrónica de la Tráquea, vuelta brillo de sol en las nubes
            "Persecución entre velas": figura("0.3.1.4.2.5.3.6.", "6.3.5.2.4.1.3.0.", v=0.54), "Abordaje": figura("0123.4.5.321.4.6", "6543.2.1.234.5.7", v=0.52), "Por encima de todo": figura("7.5.6.4.5.3.4.2.", "0.2.1.3.2.4.3.5.", v=0.54), "Entre islas": figura("", "..4..5..6..7....", "", "..7..5..4..2....", v=0.5)},
            entre=(64, 80), n=4, abre=0.6),
        Frase("barco", "trombón", vm.viento("trombon", vel=0.95, jugadores=3), escrito(BARCO)),
        Acordes("golpes de metal", "trombón", lambda nt, d, v: im.trombon(nt.midi, d, v, 2), {
            "La primera isla": figura("", "", "", "........*-..*-..", "", "", "", "....*-..*---....", v=0.72), "Corriente que sube": figura("", "", "", "....*-....*-*-..", "", "", "", "*---..*-*---....", v=0.74), "Entre islas": figura("*-....*-....*-..", "*-....*-..*-....", v=0.76),
            "El barco volador": figura("*--...*-........", "*--...*-....*-..", v=0.8), "Calma en lo alto": figura("*-------........", "", "........*-------", "....*-----......", v=0.55), "Persecución entre velas": figura("*-......*-....*-", "*-....*-..*-....", v=0.76), "Por encima de todo": figura("*--...*-*-......", "*--...*-....*-*-", v=0.78), "Estela de viento": figura("*---............", "", v=0.6)}, entre=(45, 64), n=3, abre=0.5),
        Frase("llamadas", "trompeta", vm.viento("trompeta", vel=0.85, jugadores=2, suelta=0.8), escrito({
            "La primera isla": ("", "", "", "r/6 E5/1! E5/1 G#5/2 B5/6!", "", "", "", "r/6 A4/1! A4/1 C#5/2 E5/6!"), "Corriente que sube": ("", "", "", "r/6 A4/1! A4/1 D5/2 F#5/6!", "", "", "", "r/6 B4/1! B4/1 E5/2 G#5/6!"),
            "Persecución entre velas": ("", "r/8 D5/1! D5/1 G5/2 B5/4!", "", "", "", "r/8 F#5/1! F#5/1 B5/2 D6/4!", "", ""), "Entre islas": ("", "", "r/8 A4/1! A4/1 E5/2 A5/4!", "", "", "", "", "r/8 C#5/1! C#5/1 F#5/2 A5/4!")})),
    ),
    percusion=(
        Golpes("timbales", "timbal", lambda n, v, k: ir.timbal(n, v, k % 4, 1.1), {
            "Sobre las nubes": gol("9000 0000 9000 009a"), "La primera isla": gol("1090 000a 1009 0099 1a00 0090 1005 1aa7"), "Corriente que sube": gol("1590 0109 19a0 00aa 1051 9019 1a1a uu77"), "Entre islas": gol("35a1 34ka 15b1 3aa0 35a1 1abh 353a 3517"),
            "Calma en lo alto": gol("9000 0000 0000 0090 9000 0000 0009 009f"), "El barco volador": gol("3400 3409 350a 34a7 34a0 34b9 Taa7 hhh0"), "Persecución entre velas": gol("191a h595 1919 1abb 11a5 191k h1h1 1177"), "Abordaje": gol("3511 142a 1b1h 35A1 14h9 1135 h1h1 hehi"),
            "Por encima de todo": gol("1014 152a 1b01 4a1a 1110 1549 h4h1 1MMi"), "Estela de viento": gol("1000 0090 1005 0000 1090 0009 1000 9000"), "Otra isla": gol("1000 0000 9000 0000")}, tonos=("R", "R", "5", "R", "5"), lo=36, humano=3.0),
        Golpes("bombo", "bombo", fijo(bombo("trance")), {"Entre islas": gol("1015 103k 3010 1115 1019 1305 1016 1100"), "Persecución entre velas": gol("1111 1112 1131 1110 1111 1b11 1115 1100"), "Abordaje": gol("1111 1116 1b11 1121 1111 1131 1112 1190"),
                                                         "Por encima de todo": gol("1030 1510 3015 1019 1103 1510 1111 1110"), "El barco volador": gol("1000 1000 1005 1090 1000 1010 1111 1110"), "Corriente que sube": gol("1005 1090 1000 1019 1050 1090 1010 1111")}, bombo=True),
        Golpes("tambores", "tambor", lambda v, k: tom((0, 3, 7, -4, 5)[k % 5]) * v, {
            "Entre islas": gol("0bka 0b59 09ca 0b0m 0bkb 095a 0cka 0b77"), "El barco volador": gol("00aa 00a5 0a0a 0077 00ab 0ba5 aaaa aaa0"), "Persecución entre velas": gol("555c 5c55 5b5a 5577 5c5c 55c5 5a5a 57v7"),
            "Abordaje": gol("8k59 ccaL 5b8a cBaL 8a5c 5cBa a7a7 5aTi"), "Por encima de todo": gol("05a9 0bka 09cb 0a9a 05b9 0b5a 9a9a 0aai"), "Corriente que sube": gol("0000 0000 0000 00b7 0000 0000 0000 0aa7"), "La primera isla": gol("0000 0000 0000 000f 0000 0000 0000 00a7")}, zigzag=0.35, humano=3.0),
        Golpes("caja", "caja", lambda v, k: ir.caja_militar(v * 0.8, k % 5), {"Persecución entre velas": gol("0101 0x0n 010U 01o1 0r01 010W 0o0n 01yz"), "Abordaje": gol("010u 0r0n 010W 0ron 010u 01sn 0r0n 01ei"), "Entre islas": gol("0909 090Q 0t09 0909 09t9 090Q 0909 097K"),
                                                                                    "Por encima de todo": gol("0010 001s 0014 0t1t 0010 0s1o 001U 0T7K")}, pan=0.08),
        Golpes("ride", "platillo", lambda v, k: im.plato_banda("ride", v, k % 4), {"Corriente que sube": gol("9999 999a 9a99 9990 a999 9a9a 9999 aaa0"), "Entre islas": gol("bcba bc9c cbba bca0 bcbc abba bcba aaa0"), "Persecución entre velas": gol("aaaa lama aala aaa0 lala amal aaaa aa00"),
                                                                                       "Abordaje": gol("aaaa ala7 aaaa laa0 aala alam aaaa aa00"), "Por encima de todo": gol("9a9a a9a9 9aaa a990 9a9a aa9a 9999 9900")}, pan=-0.3),
        Golpes("platos", "platillo", lambda v, k: ir.platos_mano(v, k % 4, 2.2), {      # en la cresta de cada ola
            "La primera isla": solo(8, c3="x...............", c5="x..............."), "Corriente que sube": solo(8, c1="x...............", c5="X...............", c7="x..............."), "Entre islas": solo(8, c1="X...............", c3="x...............", c5="X...............", c7="x..............."),
            "El barco volador": solo(8, c1="X...............", c5="X..............."), "Persecución entre velas": solo(8, c1="X...............", c4="........x.......", c5="X..............."), "Abordaje": solo(8, c1="X...............", c2="........x.......", c3="X...............", c5="X...............", c7="X.......x......."),
            "Por encima de todo": solo(8, c1="X...............", c3="X...............", c5="X...............", c6="........X.......", c7="X..............."), "Estela de viento": solo(8, c1="x...............", c5="x...............")}, pan=0.1),
    ),
    motivo=ALAS,
    registro={"trompa": (40, 80), "flauta": (60, 98), "clarinete": (50, 94), "trombón": (38, 74), "trompeta": (54, 87), "violines": (55, 100), "contrabajos": (28, 57), "sub": (28, 57), "cuerdas": (45, 84), "clarinetes": (48, 96), "cuerdas cortas": (45, 80), "pluck": (60, 100), "timbal": (33, 55), "copo": (72, 103)},
    ambiente=(
        fondo("corrientes", "corrientes", lambda c: ir.corrientes(c.p.n, 1, 5), 0.8),
        Acordes("brillos", "copo", lambda nt, d, v: ir.copo(nt.midi, v, nt.i % 3), {s: figura(*f, v=0.46) for s, f in {
            "Sobre las nubes": ("......3...1.....", "....2.......0...", "..3.....1.......", "........2...3..."), "La primera isla": ("............2.3.", "..1.............", "..........3...2.", "....0..........."), "Calma en lo alto": ("..3..1....2.....", "......0...3..1..", "....2.....1...3.", "..0....3........"),
            "Corriente que sube": ("..............01", "23..............", "..............12", "3..............."), "Estela de viento": ("....3.2.1.0.....", "", "......3.2.1.0...", ""), "Otra isla": ("....0...1.......", "..2.....3.......", "......2.........", "....1...0......."), "El barco volador": ("", "............3..1", "", ".........2..0...")}.items()},
                entre=(76, 93), n=4, abre=0.7, humano=9.0),
        Golpes("pulso del aire", "bocanada", lambda v, k: im.golpe_aire(v, k % 5), {      # lo que late al explorar
            "La primera isla": gol("9090 0009 9005 0090 9009 0050 9090 0999"), "Corriente que sube": gol("9595 5090 9059 0a09 9509 9050 95a9 0aa7"), "Entre islas": gol("b5a0 b505 95b0 9a09 b50a 0b59 b5b5 9990"), "El barco volador": gol("b500 b509 950a b590 b0a0 95b9 aaaa aaa0"),
            "Persecución entre velas": gol("9999 999a 9b99 9990 9a99 99b9 a9a9 9900"), "Abordaje": gol("9999 9c99 99b9 9a90 9999 b99a 9b99 9900"), "Por encima de todo": gol("90b0 95a0 b059 9009 9b90 95a5 9999 9990"), "Estela de viento": gol("9000 0090 9005 0000 0900 9000 0009 9000")}, zigzag=0.4),
        Frase("trompa lejana", "trompa", vm.viento("trompa", vel=0.7, jugadores=1), escrito({"Sobre las nubes": ("", "r/8 E4/2 A4/2 D5/4", "C#5/4 r/12", ""), "Calma en lo alto": ("", "", "", "r/8 E4/2 A4/2 D5/4", "C#5/6 r/10", "", "", ""), "Otra isla": ("", "", "r/8 E4/2 A4/2 D5/4", "B4/8 r/8")})),
        sucesos("velas y jarcias", "velas",
                *((s, cc, p, (lambda k=k, g=g: ir.vela(g, k)), g, pan) for k, (s, cc, p, g, pan) in enumerate((("Sobre las nubes", 0, 0, 0.8, -0.5), ("Sobre las nubes", 2, 8, 0.6, 0.6), ("La primera isla", 3, 8, 0.6, 0.5), ("Corriente que sube", 0, 0, 0.7, -0.6), ("Corriente que sube", 4, 0, 0.6, 0.6),
                    ("Entre islas", 1, 8, 0.6, 0.5), ("Calma en lo alto", 2, 8, 0.6, -0.5), ("El barco volador", 0, 0, 1.0, 0.3), ("El barco volador", 2, 0, 0.9, -0.3), ("El barco volador", 4, 0, 1.0, 0.5), ("El barco volador", 6, 0, 0.9, -0.5), ("Persecución entre velas", 0, 0, 0.8, 0.6), ("Persecución entre velas", 4, 0, 0.8, -0.6),
                    ("Estela de viento", 0, 0, 0.8, 0.4), ("Estela de viento", 4, 0, 0.6, -0.5), ("Otra isla", 1, 0, 0.7, 0.5))))),
    ),
    climax=(
        llega("La primera isla", lambda s: ir.plato_crece(s, 0.8, 1), 12.0, 0.35, golpe=lambda: [hondo(28, 1.2, 1, 0.3)]),
        llega("Corriente que sube", lambda s: im.soplo(s, True, 0.9, 4), 14.0, 0.5, golpe=lambda: [(ir.vela(1.0, 3), 0.5)]),
        llega("Entre islas", lambda s: ir.plato_crece(s, 0.9, 2), 14.0, 0.4, golpe=lambda: [hondo(29, 1.2, 2, 0.32)]),
        llega("Calma en lo alto", lambda s: im.soplo(s, False, 0.8, 5), 8.0, 0.35),
        llega("El barco volador", lambda s: ir.redoble_timbal(s, 0.9, 33), 16.0, 0.5, golpe=lambda: [hondo(21, 2.2, 3, 0.5), (ir.platos_mano(0.9, 3), 0.35)]),
        llega("Persecución entre velas", lambda s: ir.plato_crece(s, 0.9, 3), 8.0, 0.4, golpe=lambda: [hondo(28, 1.2, 4, 0.35)], antes=4.0),
        llega("Abordaje", lambda s: ir.plato_crece(s, 1.0, 4), 24.0, 0.5, golpe=lambda: [hondo(28, 1.8, 5, 0.42), (im.lamina(0.8, 2, 1.4), 0.25)], redoble=lambda v, k: ir.timbal(40, v, k % 4, 0.6), patron=("x...x...x.x.xxxx",), gr=0.35),
        llega("Por encima de todo", lambda s: ir.plato_crece(s, 1.0, 5), 16.0, 0.5, golpe=lambda: [hondo(26, 1.8, 6, 0.4)]),
        llega("Estela de viento", lambda s: im.soplo(s, False, 1.0, 6), 12.0, 0.45, golpe=lambda: [(ir.vela(1.0, 5), 0.6)]),
        llega("Otra isla", lambda s: im.soplo(s, True, 0.8, 7), 12.0, 0.35),
        llega("Sobre las nubes", lambda s: im.soplo(s, True, 0.8, 8), 12.0, 0.3),
    ),
    mesa={
        "trompas": canal(M, 0.0, "trompa", hueco=(140, 6500), eco=-22, tema=True), "flauta": canal(M, -0.5, "flauta", pan=0.05, eco=-18, tema=True), "clarinete": canal(M, 0.0, "clarinete", eco=-20, tema=True), "trombones": canal(M, 0.0, "trombon", sala=-12, tema=True),
        "trompetas": canal(M, 0.0, "trompeta", sala=-12, eco=-24, tema=True), "violines": canal(M, 0.0, "cuerdas", hueco=(300, 13000), ancho=1.2, sala=-10, cede=0, tema=True), "flauta alta": canal(M, -5.0, "flauta", pan=-0.15), "clarinete doble": canal(M, -5.0, "clarinete", pan=-0.2),
        "respuestas": canal(M, -4.5, "flauta", pan=-0.38, eco=-16), "contracanto": canal(R, -3.0, "trompa", pan=-0.25, cede=2),
        "contrabajos": canal(B, -2.0, None, hueco=(55, 1800), eq=((110, 1.5, 0.9), (320, -2.0, 0.8)), ancho=0.2, sala=-20, bombeo=0.3, cede=4), "sub": canal(B, -3.0, "sub", hueco=(28, 120)),
        "cuerdas": canal(R, -6.0, "cuerdas", ancho=1.5, sala=-10), "oleaje": canal(R, -6.5, "clarinete", ancho=1.5, sala=-12, cede=4), "trémolo": canal(R, -5.0, None, hueco=(170, 8000), ancho=1.3, sala=-15, cede=4), "coral": canal(R, -7.0, "trombon", hueco=(150, 2600), ancho=1.4, cede=4), "segunda flauta": canal(R, -8.0, "clarinete", pan=0.35, sala=-9),
        "timbales": canal(P, -0.5, "tambor", hueco=(55, 3600), sala=-13), "bombo": canal(P, 0.0, "bombo"), "tambores": canal(P, -4.0, "tambor", ancho=1.2), "caja": canal(P, -5.0, "caja"), "ride": canal(P, -10.0, "agudos", hueco=(2200, 16000), pan=-0.3), "platos": canal(P, -4.0, "platos", hueco=(500, 14000)),
        "destellos": canal(C, -4.5, "arpegio", eco=-16), "barco": canal(C, -1.5, "trombon", pan=0.25, cede=3), "golpes de metal": canal(C, -2.0, None, hueco=(120, 5200), eq=((1600, 2.0, 0.9),), ancho=1.3, sala=-14, cede=4), "llamadas": canal(C, -3.0, "trompeta", pan=0.5, sala=-9, eco=-14, cede=2), "llegadas": canal(C, 0.0, "llegadas"),
        "corrientes": canal(A, -8.0, None, hueco=(240, 11000), ancho=1.2, sala=-18, cede=4), "brillos": canal(A, -9.0, None, hueco=(700, 15000), ancho=1.4, sala=-5, eco=-12, cede=2), "pulso del aire": canal(A, -8.5, "golpes lejanos", hueco=(160, 9000)),
        "trompa lejana": canal(A, -5.0, "trompa", pan=0.4, sala=-1, cede=2), "velas": canal(A, -6.0, None, hueco=(120, 9000), sala=-9, cede=2),
    },
    cortes={("Entre islas", 7): "###########.####", ("Persecución entre velas", 3): "############.###", ("Abordaje", 7): "#######.########"},
    espacio=Espacio(salas={A: (4.0, 6500), R: (2.8, 6000), M: (2.2, 7500), B: (0.6, 1500), P: (1.2, 7500), C: (1.8, 7000)}, eco=6, bombeo=0.14, antes=0.024),
)
