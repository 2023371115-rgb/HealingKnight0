"""
BAZO: EL CEMENTERIO SAGRADO (112 BPM, Sol pentatónico menor). 72 compases, 2 min 34 s.

La idea es una procesión: el tambor cuenta cinco y los pasos cuentan cuatro. La flauta de hueso lleva el tema por las lápidas, el guardián lo
canta con todo el coro, y el nigromante lo tuerce medio tono: lo que se levanta después es la misma melodía, pero ya no es tuya.
"""
import instrumentos_circulatorio as ic
import instrumentos_mundos as im
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Voz, escrito, mas, relativa, tema
from generar_musica_adaptativa import sint_sub
from mesa_mundos import Espacio
from taller import al_reves, arregla, callan, canal, en, figura, fondo, gol, hondo, llega, octavas, sucesos

ESCALA = {7, 9, 10, 0, 2, 3, 5}
CINCO = Motivo((0, 3, 6, 10, 13), (3, 3, 4, 3, 3), "R! 7-12 R 5-12 R")

FORMA = (
    Seccion("La procesión", "Intro", 8, "Gm Gm F Gm Gm Eb F Gm", fuerza=(0.70, 0.84)),
    Seccion("Las lápidas", "A", 8, "Gm F Bb Dm,Gm Gm F Eb Dm,Gm", fuerza=(0.80, 0.88)),
    Seccion("El guardián", "A", 8, "Gm Eb Bb F Gm Cm Dm Gm", fuerza=(0.90, 0.96)),
    Seccion("El río rojo", "B", 8, "Bb F Gm Eb Bb F Cm Dm", fuerza=(0.82, 0.90)),
    Seccion("El himno", "B", 8, "Gm Cm Eb Bb Gm Cm F D", fuerza=(0.72, 0.84)),
    Seccion("El nigromante", "B", 8, "Gm Ab Gm Ab Cm Db D D", fuerza=(0.80, 1.0), pausa=(7, 12, 16)),
    Seccion("Se levantan", "Clímax", 8, "Gm Eb Cm D Gm Eb F D", fuerza=(1.0,)),
    Seccion("Tus propios aliados", "Clímax", 8, "Gm F Eb D Gm F Ab D", fuerza=(1.0,)),
    Seccion("Se cierra la tierra", "Resolución", 8, "Gm F Bb Dm,Gm Gm Eb Gm D", fuerza=(0.80, 0.68)),
)

TEMA = {
    "La procesión": ("", "", "r/8 C5/4! Bb4/4", "G4/8 r/8", "r/4 D5/4! C5/4 Bb4/4", "G4/12 r/4", "F4/6! G4/2 C5/8", "D4/4 F4/4 G4/8"),
    "Las lápidas": ("G4/6! F4/2 G4/4 D4/4", "F4/4 C5/4! Bb4/4 G4/4", "F4/6! G4/2 Bb4/4 F4/4", "D4/4 F4/4 G4/8", "G4/6! Bb4/2 C5/4 D5/4", "C5/4 F5/4! C5/6 Bb4/2", "Bb4/6! G4/2 Bb4/4 C5/4", "D5/4 F4/4 G4/8"),
    "El guardián": ("G4/4! G4/2 F4/2 G4/8!", "Bb4/4! Bb4/2 G4/2 Bb4/8!", "D5/4! C5/2 Bb4/2 F4/8", "C5/6! Bb4/2 C5/4 F4/4", "D5/4! D5/2 C5/2 D5/8!", "Eb5/4! C5/4 G4/8", "F5/4! D5/2 C5/2 D5/4 F4/4", "G4/12! r/4"),
    "El río rojo": ("D5/3! F5/3 D5/4 Bb4/3 C5/3", "C5/3! F5/3 C5/4 F4/3 G4/3", "Bb4/3! D5/3 F5/4 G5/3 D5/3", "Eb5/3! G5/3 Bb5/4 G5/6", "F5/3! D5/3 Bb4/4 D5/3 F5/3", "F5/3! G5/3 F5/4 C5/6", "Eb5/3! C5/3 G4/4 C5/3 Eb5/3", "F5/3! D5/3 A4/4 D5/6"),
    "El himno": ("G4/8! Bb4/8", "C5/12! Bb4/4", "G4/8 Bb4/4 Eb5/4", "D5/12! r/4", "D5/8! Eb5/4 D5/4", "C5/6! Eb5/2 G4/8", "A4/8! C5/4 F5/4", "F#4/8! A4/4 r/4"),
    "El nigromante": (
        "G4/3! Ab4/1 G4/4 D4/4! F4/4", "Ab4/3! Bb4/1 C5/4 Eb5/4! C5/4", "D5/3! Eb5/1 D5/4 Bb4/4! G4/4", "Eb5/3! F5/1 Eb5/4 C5/4! Ab4/4",
        "G4/3! Ab4/1 G4/2 Eb5/2 D5/2! C5/2 G4/4", "Ab4/3! Bb4/1 Ab4/2 F5/2 Eb5/2! Db5/2 Ab4/4", "F#5/3! G5/1 F#5/2 D5/2 C5/2! A4/2 F#4/4", "A4/2! C5/2 D5/2 F#5/2 A5/4! r/4"),
    "Se levantan": ("G5/6! F5/2 G5/4 D5/4", "G5/4 Bb5/4! G5/4 Eb5/4", "Eb5/6! F5/2 G5/4 C5/4", "D5/4 F#5/4 A5/8!", "Bb5/6! A5/2 G5/4 D5/4", "G5/4 Bb5/4! Eb6/4 Bb5/4", "C6/6! Bb5/2 A5/4 F5/4", "F#5/4 A5/4 D6/4! r/4"),
    "Tus propios aliados": (
        "D6/3! C6/3 Bb5/4 G5/3 Bb5/3", "C6/3! A5/3 F5/4 A5/3 C6/3", "G5/3! Eb6/3 Bb5/4 G5/3 Bb5/3", "A5/3! F#5/3 D5/4 F#5/6",
        "G5/2! Bb5/2 D6/2 Bb5/2 G6/4! D6/4", "F5/2! A5/2 C6/2 A5/2 F6/4! C6/4", "Ab5/2! C6/2 Eb6/2 C6/2 Ab5/4! Eb6/4", "D6/3! C6/1 A5/4 F#5/4! r/4"),
    "Se cierra la tierra": ("G4/6! F4/2 G4/8", "r/8 C5/4 Bb4/4", "F4/6! G4/2 Bb4/8", "r/8 G4/8", "D5/8! Bb4/8", "G4/6! Bb4/2 G4/8", "G4/12 r/4", "A4/4! F#4/4 D4/8"),
}
RESPONDE = {      # quien contesta desde el otro lado de la tumba
    "Las lápidas": ("", "r/8 A4/4 C5/4", "", "r/8 D4/4 Bb3/4", "", "r/8 A4/4 F4/4", "", "r/8 Bb4/4 D5/4"), "El guardián": ("r/8 D5/4 Bb4/4", "r/8 G4/4 Eb5/4", "r/8 D5/4 F5/4", "r/8 A4/4 C5/4", "r/8 Bb4/4 G4/4", "r/8 Eb5/4 C5/4", "r/8 A4/4 F4/4", "D5/4 Bb4/4 G4/8"),
    "El río rojo": ("Bb3/8! F4/8", "A3/8! C4/8", "G3/8! Bb3/8", "G3/8! Eb4/8", "F4/8! Bb3/8", "A3/8! F4/8", "G3/8! C4/8", "A3/8! F4/8"), "El himno": ("r/12 D5/4", "Eb5/8 G4/8", "r/8 G4/8", "F4/8 Bb4/8", "Bb4/8 G4/8", "Eb4/8 C5/8", "F4/8 A4/8", "D5/8 C5/4 r/4"),
    "Se levantan": ("D4/8! G4/8", "Eb4/8! Bb4/8", "C4/8! G4/8", "F#4/8! D4/8", "G4/8! Bb4/8", "Bb4/8! G4/8", "A4/8! C5/8", "D5/8! A4/4 r/4"),
    "Tus propios aliados": (      # el espejo: baja cuando el tema sube
        "G4/3! Bb4/3 D5/4 G5/3 D5/3", "F4/3! A4/3 C5/4 F5/3 A4/3", "Eb4/3! G4/3 Bb4/4 Eb5/3 G4/3", "D4/3! F#4/3 A4/4 D5/6", "D5/4! Bb4/4 G4/2! Bb4/2 D5/4", "C5/4! A4/4 F4/2! A4/2 C5/4", "Eb5/4! C5/4 Ab4/2! C5/2 Eb4/4", "F#4/4! A4/4 D5/4! r/4")}

CUERDA = {      # el guembri: la cuerda que mete a los demás en trance
    "La procesión": ("R! - - r r r r r r r r r r r r r", "", "R! - - r r r r r 5 - - r r r r r", "R! - - r r r r r r r r r r r r r", "R! - - r r r R r r r 5 r r 7 r r", "R! - - r r r r r 5 - - r r r r r", "R! - - R - - 5 - - r 7 - - R - -", "R! - - r r r 5 r R - - - - r r r"),
    "Las lápidas": ("R! - - R - - 5 - - r R - - 7 - r", "R! - - 5 - - R+12 - - r 5 - - 3 - r", "R! - - R - - 3 - - r 5 - - 3 - r", "R! - - 5 - r r r R! - - 7 - 5 - r", "R! - - 7 - - R+12 - - r 7 - - 5 - r", "R! - - R - - 5 - - r R+12 - - 5 - r", "R! - - 3 - - 5 - - r 3 - - R - r", "R! - - 5 - r r r R! - r 5 7 - 5 r"),
    "El guardián": ("R! - r R r r 5 r R! - r R r 7 r 5", "R! - r R r r 5 r R! - r R r 3 r 5", "R! - r R r r 3 r R! - r 5 r 3 r R", "R! - r R r r 5 r R! - r 5 r 7 r 5", "R! - r R r r 7 r R+12! - r 7 r 5 r 7", "R! - r R r r 3 r 5! - r 3 r 2 r R", "R! - r R r r 5 r 3! - r 5 r 7 r 5", "R! - r R r 5 r 7 R! - - r r r r r"),
    "El río rojo": ("R! r 5 R r 5 R+12 r 5 r R r 5 3 r 5", "R! r 5 R r 5 R+12 r 5 r 3 r 5 R r 5", "R! r 5 R r 5 R+12 r 7 r 5 r 7 5 r 3", "R! r 5 R r 5 R+12 r 5 r 3 r 5 3 r R", "R! r 3 5 r 3 R+12 r 5 r 3 r 5 3 r R", "R! r 3 5 r 3 R+12 r 5 r 3 r 2 R r 5", "R! r 3 5 r 3 R+12 r 5 r 3 r 5 7 r 5", "R! r 3 5 r 3 R+12 r 7 r 5 r 3 5 r 7"),
    "El himno": ("R! - - - - - - - r r r r r r r r", "R! - - - - - - - r r 5 - - - r r", "R! - - - - - - - r r r r r r r r", "R! - - - - - r r 5 - - - r r r r", "R! - - - - - - - r r 7 - - - r r", "R! - - - - - - - 3 - - - r r r r", "R! - - - - - - - 5 - - - r r r r", "R! - - - - - - - r r r r r r r r"),
    "El nigromante": ("R! - - r r r R r b2 r R r r r r r", "R! - - r r r R r 5 r 3 r r r r r", "R! - - r r r R r b2 r R r 5 r b6 r", "R! - - r r r R r 3 r 5 r R+12 r 5 r", "R! r R r 5 r R r b6! r 5 r 3 r R r", "R! r R r 5 r R r 5! r 3 r 5 r R+12 r", "R! R r R 3 r 3 r 5! 5 r 5 7 r 7 r", "R! r R r 3 r 5 r R+12! r r r r r r r"),
    "Se levantan": ("R! - R R - R 5 - R R - 5 7 - 5 -", "R! - R R - R 5 - 3 R - 3 5 - 3 -", "R! - R R - R 3 - 5 R - 3 2 - R -", "R! - R 3 - 3 5 - 5 7 - 7 R+12 - 7 -", "R! - R R - R 7 - 7 5 - 7 R+12 - 7 -", "R! - R R - R 5 - R+12 5 - 3 5 - 3 -", "R! - R R - R 3 - 5 5 - 3 5 - 7 -", "R! - R 3 - 3 5 - 5 5 - r r r r r"),
    "Tus propios aliados": ("R! r R R r R 5 r R! r R 7 r 5 r 7", "R! r R R r R 5 r 3! r 3 5 r 3 r R", "R! r R R r R 3 r 5! r 5 3 r 5 r 3", "R! r R R r 3 3 r 5! r 5 7 r 5 r 3", "R! r 5 r R+12 r 5 r 7! r 5 r 3 r R r", "R! r 5 r R+12 r 5 r 3! r 5 r 3 r R r", "R! r 5 r R+12 r 5 r 3! r 5 r R+12 r 5 r", "R! r R r 3 r 3 r 5! r 5 r r r r r"),
    "Se cierra la tierra": ("R! - - R - - 5 - - r r r r r r r", "R! - - - - - - - r r r r r r r r", "R! - - R - - 3 - - r r r r r r r", "R! - - - - - r r R - - - r r r r", "R! - - - - - - - r r 5 - - 7 - r", "R! - - - - - - - r r r r r r r r", "R! - - - - - - - r r r r r r r r", "R! - - - - - 3 - 5 - - - r r r r")}
SUB = {"La procesión": ("R! - - - - - - - - - - - - - - -", "R - - - - - - - - - - - r r r r"), "Las lápidas": ("R! - - - - - r r r r R - - - r r",), "El guardián": ("R! - - - r r r r R! - - - r r r r",), "El río rojo": ("R! - - - - - r r R - - - - r r r",), "El himno": ("R! - - - - - - - - - - - - - - -",), "El nigromante": ("R! - - - - - - - - - - - - - - -", "R - - - - - - - - - - - r r r r"),
       "Se levantan": ("R! - - R - - R - - - R - - R - -", "R! - - R - - R - - - 5 - - 5 - -"), "Tus propios aliados": ("R! - - - r r R - - - r r R - - -",), "Se cierra la tierra": ("R! - - - - - - - - - - - r r r r", "R - - - - - - - r r r r r r r r")}
GARRA = {      # la cuerda distorsionada: las manos que salen de la tierra
    "La procesión": ("", "R! r r r r r r r r r r r r r r r", "", "R! r r r r r R r r r r r r r r r", "R! r r r r r r r r r R r r r r r", "R! r r r r r r r 5 r r r r r r r", "R! r r R r r r r r r R r r r r r", "R! r r R r r R r r r 5 r r 7 r r"),
    "El guardián": en("2468", ("r r r r r r r r R! r r R r r R r",)), "El nigromante": en("5678", ("R! r r R r r R r R! r r R r r R r", "R! r r R r r R r 5! r r 3 r r R r", "R! r R r 3! r 3 r 5! r 5 r 7! r 7 r", "R! r r r r r r r R! r r r r r r r")),
    "Se levantan": ("R! r r R r r R! r r r R r r R r r", "R! r r R r r R! r r r 5 r r 3 r r", "R! r r R r r R! r r r 3 r r 5 r r", "R! r r 3 r r 5! r r r 7 r r R+12 r r", "R! r r R r r R! r r r 7 r r 5 r r", "R! r r R r r 5! r r r 3 r r R r r", "R! r r R r r 3! r r r 5 r r 7 r r", "R! r r 3 r r 5! r r r r r r r r r"),
    "Tus propios aliados": en("235678", ("R! r r R r r R r 3! r r 3 r r R r", "R! r r R r r R r 5! r r 5 r r 3 r", "R! r R r R r R r 5! r 5 r 5 r 7 r", "R! r R r R r R r 3! r 3 r 3 r 5 r", "R! r R r R r R r b2! r b2 r b2 r R r", "R! r r r 3! r r r 5! r r r r r r r"))}

REPARTO = {      # quién acompaña a los muertos en cada compás
    "Las lápidas": {"tambores": "1235678", "huesos": "2478", "sonajero": "3567"}, "El guardián": {"taikos": "135678", "huesos": "36", "sonajero": "2457"}, "El río rojo": {"pasos": "1346", "tambores": "2456", "huesos": "12357"},
    "El nigromante": {"tambores": "13467", "sonajero": "2468"}, "Se levantan": {"huesos": "2367", "sonajero": "1458", "parches": "12468"}, "Tus propios aliados": {"tambores": "1235678", "parches": "13568", "huesos": "2467"},
}

BAZO = Mundo(
    nombre="Circulatorio_Bazo", base="", bpm=112, tonica=7, escala=frozenset(ESCALA), titulo="El cementerio sagrado",
    idea="una procesión: el tambor cuenta cinco, los pasos cuentan cuatro, y alguien despierta a los muertos", forma=FORMA, tema=TEMA,
    protagonistas=(
        Frase("flauta de hueso", "flauta de hueso", vm.viento("hueso", 0.88, 1), mas(octavas(tema("Las lápidas", "Se cierra la tierra", "La procesión"), 12), tema("El río rojo")), tema=True),
        Voz("coro solo", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "o", nt.i % 3, 0.07, "a"), octavas(tema("El guardián", "Se levantan", "Tus propios aliados"), -12), vel=0.88, puerta=0.98, tema=True),
        Voz("himno", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "u", nt.i % 3, 0.16, "o"), tema("El himno"), vel=0.86, puerta=1.0, tema=True),
        Voz("nigromante", "garganta", lambda nt, d, v: ic.garganta(nt.midi, d, v, nt.i % 4, ((6, 8), (8, 9, 8), (9, 6), (5, 6, 8))[nt.i % 4]), octavas(tema("El nigromante"), -12), vel=0.9, puerta=0.98, tema=True),
        Frase("flauta alta", "flauta de hueso", vm.viento("hueso", 0.86, 1), tema("Se levantan", "Tus propios aliados", "El nigromante")),
        Frase("cuernos", "cuerno", vm.viento("cuerno", 0.86, 2), escrito({k: v for k, v in RESPONDE.items() if k in ("El guardián", "Se levantan", "Tus propios aliados")}, -1)),
        Voz("respuesta", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "m", nt.i % 3, 0.10, "o"), escrito({k: v for k, v in RESPONDE.items() if k in ("Las lápidas", "El río rojo", "El himno")}), vel=0.74, puerta=0.98),
        Voz("guembri", "guembri", lambda nt, d, v: ic.guembri(nt.midi, max(d, 0.16), v, nt.i % 4), relativa(CUERDA, 31, ESCALA), vel=0.84, humano=5.0),
        Linea("sub", "sub", lambda c: sint_sub, relativa(SUB, 31, ESCALA), puerta=0.92),
    ),
    secundarios=(
        Acordes("voces graves", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, {"El nigromante": "e", "Se levantan": "a", "Tus propios aliados": "a"}.get(nt.seccion, "o"), nt.voz, 0.25, None, 0.0, 4), {
            "La procesión": figura("", "*---------------", "", "*---------------", "*---------------", "*---------------", "*---------------", "*---------------", v=0.5), "El guardián": figura("*-------*-------", "*---------------", v=0.58), "El nigromante": figura("*---------------", v=0.54), "Se levantan": None, "Tus propios aliados": figura("*-----*---*-----", "*-------*-------", v=0.62), "Se cierra la tierra": figura("*---------------", "", "*---------------", "*---------------", "*---------------", "*---------------", "*---------------", "*---------------", v=0.48)}, entre=(43, 62), n=4, vel=0.6, abre=0.35, cola=0.15),
        Voz("rezo en cinco", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, ("o", "m", "o", "e", "o")[nt.i % 5], nt.i % 3, 0.02, None, 0.0, 4, 3.0), CINCO.en({"Las lápidas": (0, 1, 2, 4, 5, 6), "El río rojo": tuple(range(8)), "Tus propios aliados": (0, 1, 2, 3), "La procesión": (4, 5, 6, 7), "Se cierra la tierra": (0, 2, 4)}, 48), vel=0.70, puerta=0.66),
        Voz("campana", "campana de bronce", lambda nt, d, v: ic.campana_bronce(nt.midi, v, nt.i % 4, 4.2), relativa({"La procesión": lambda i: [(0, 16, "R!")] if i % 2 == 0 else [], "Las lápidas": lambda i: [(0, 16, "R!")] if i in (0, 4) else [], "El guardián": lambda i: [(0, 8, "R!"), (8, 8, "5")] if i in (0, 3, 4, 7) else [], "El himno": lambda i: [(0, 16, "R!")] if i % 2 == 0 else [(8, 8, "5")], "El nigromante": lambda i: [(0, 8, "R!"), (8, 8, "b2")] if i in (0, 2) else [], "Se levantan": lambda i: [(0, 8, "R!"), (8, 8, "3")] if i % 2 == 0 else [(0, 16, "5!")], "Tus propios aliados": lambda i: [(0, 6, "R!"), (6, 10, "5")] if i % 2 == 0 else [], "Se cierra la tierra": lambda i: [(0, 16, "R!")] if i in (0, 2, 4, 6) else []}, 55, ESCALA), vel=0.80, puerta=1.0),
        Acordes("dron", "garganta", lambda nt, d, v: ic.garganta(nt.midi, d, v, nt.i % 4, (6, 8, 9, 8) if nt.i % 2 else (8, 6, 5, 6)), {"La procesión": figura("0---------------", "0---------------", v=0.5), "Las lápidas": en("1357", figura("0---------------", v=0.46)), "El himno": en("37", figura("0---------------", v=0.46)), "Se levantan": figura("0---------------", v=0.5)}, entre=(36, 50), n=2, vel=0.5, abre=0.2, cola=0.1),
        Voz("garras", "guembri", lambda nt, d, v: ic.guembri(nt.midi, max(d, 0.2), v, nt.i % 4, 1.6), relativa(GARRA, 43, ESCALA), vel=0.9, humano=4.0),
        Frase("cuernos de rito", "cuerno", vm.viento("cuerno", 0.9, 2), relativa({"El nigromante": lambda i: [(0, 10, "R!"), (10, 6, "b2")] if i in (0, 2) else [(0, 12, "5!")] if i in (4, 6) else [], "Se levantan": lambda i: [(0, 6, "R!"), (6, 4, "5"), (10, 6, "R+12")] if i in (0, 4) else [(10, 6, "R!")] if i in (2, 6) else [], "El guardián": lambda i: [(8, 8, "R!")] if i in (0, 4) else []}, 38, ESCALA)),
    ),
    percusion=arregla((
        Golpes("tambores", "tambor ritual", lambda v, k: ic.tambor_ritual((31, 34)[k % 2], v, k % 6), {      # cinco golpes por compás: 3, 3, 4, 3, 3
            "Las lápidas": ("X..x..X...x..x..", "X..x..X...X..o..", "X..x..x...X..x..", "X..o..X...x.xX.."), "El guardián": ("X..X..X...X..X..", "X..x..X...X..X.x", "X..X..x...X..X..", "X..X..X.x.X.xX.x"), "El río rojo": ("X..x..x...x..x..", "x..X..x...X..x..", "X..x..x.o.x..x..", "x..X..x...X.xx.."),
            "El nigromante": ("..x..x...X..x..X", "..x..x...X..x..X", "X..x..X...x..x..", "..x..x...X..x..X", "X..X..X...X..X..", "X..X..X...X..X..", "X..X..X.X.X.XX.X", "X.....X.....XXXX"), "Se levantan": ("X..X..X...X..X..", "X..X..X...X..XX.", "X..X..X.x.X..X..", "X..X..X...XX.X.X"), "Tus propios aliados": ("X..X..X...X..X..", "X..X.xX...X..X..", "X..X..X...X.xX..", "X.X..X..X.X..X.X"), "Se cierra la tierra": ("X..x..x.........", "", "X..x............", "", "x..o............", "", "", "")}, zigzag=0.12, humano=5.0),
        Golpes("pasos", "taiko", lambda v, k: ic.taiko(31, v, k % 4), {      # los pies: cuatro
            "La procesión": gol("1111 1111 1111 1111 1111 1111 1111 1110"), "Las lápidas": gol("1010 1010 1010 1010 1010 1010 1010 1010"), "El guardián": gol("1111 1010 1111 1010 1111 1010 1111 1011"), "El río rojo": gol("1010 0000 1010 1010 0000 1010 0000 0000"), "El himno": gol("1000 1000 1000 1000 1000 1000 1000 1010"), "Se levantan": gol("1010 1111 1010 1110 1010 1111 1111 1100"), "Tus propios aliados": gol("1111 1010 1111 1110 1212 1212 1212 1110"), "Se cierra la tierra": gol("1010 1000 1010 1000 1000 1000 1000 1000")}, bombo=True, humano=3.0),
        Golpes("taikos", "taiko", lambda v, k: ic.taiko((36, 40, 38)[k % 3], v, k % 6), {"El guardián": gol("0004 0014 0004 0077 0004 0014 0004 0002"), "El nigromante": gol("0000 0000 0000 0004 0004 0014 0a0a 7777"), "Se levantan": gol("0201 0014 0201 0177 0201 0014 0a0a 1200"), "Tus propios aliados": gol("0a01 0201 0a01 0177 0y0y 0y0y 7777 2200")}, zigzag=0.4, humano=5.0),
        Golpes("parches", "tambor", lambda v, k: ic.taiko(52 + (0, 3, 5)[k % 3], v * 0.9, k % 6), {"El río rojo": gol("0R0R qR0R 0R0q 0R0R 0RqR 0R0R R0R0 0Rqx"), "Se levantan": gol("RoRo oRoR RoRo xxx0 RoRo oRoR xoxo x700"), "Tus propios aliados": gol("oRoR RoRo oRoR xx70 RoRo oRoR xxxx x000"), "El guardián": gol("0R0R 0q0R 0R0R 0qxx 0R0R 0q0R 0R0R 0000")}, zigzag=0.5, humano=6.0),
        Golpes("huesos", "huesos", lambda v, k: ic.huesos(v, k % 8), {"Las lápidas": gol("9ka0 k00k 9ka0 ka0k 9k0k 0k9k 90ka ka77"), "El guardián": gol("0k0k 0k0b 0k0k kkkk 0k0k 0k0b 0kkk 7000"), "El río rojo": gol("kkbk bkkb kbkk kkbk bkkb kkbk kbkb bbbb"), "El nigromante": gol("000k 00k0 000k 0k00 k0k0 kkkk 7777 7000"), "Se levantan": gol("bkbk kbkb bkbk 7777 bkbk kbkb xxxx 7000"), "Tus propios aliados": gol("bbkb kbbk bbkb 7k7k bkbk kbkb 7777 7000"), "Se cierra la tierra": gol("0000 000k 0000 00k0 0000 0k00 0000 000k")}, pan=-0.3, zigzag=0.35, humano=5.0),
        Golpes("sonajero", "sonajero", lambda v, k: ic.sonajero(v, k % 8), {"La procesión": gol("0000 0000 9000 9000 9090 9090 9090 9999"), "Las lápidas": gol("9999 9999 9999 9990 9999 9999 9999 9900"), "El guardián": gol("9a9a 9a9a 9a9a 9a90 9a9a 9a9a 9a9a 9000"), "El río rojo": gol("yyyy yyyy yyyy yyyy yyyy yyyy yyyy yyy0"), "El nigromante": gol("9000 0090 9000 0900 9090 9090 aaaa 7000"), "Se levantan": gol("aaaa aaaa aaaa aa70 aaaa aaaa 7777 7000"), "Tus propios aliados": gol("a9a9 a9a9 a9a9 a970 aaaa aaaa 7777 7000")}, pan=0.35, humano=4.0),
        Golpes("coro de guerra", "coro ritual", lambda v, k: ic.herreros((43, 43, 38, 46)[k % 4], 0.22, v, ("o", "a")[k % 2], k % 3), {"Se levantan": gol("0000 0001 0000 0011 0000 0001 0000 1100"), "Tus propios aliados": gol("0001 0001 0001 0010 0101 0101 0101 1100"), "El guardián": gol("0000 0001 0000 0010 0000 0001 0000 0000")}, humano=3.0),
    ), REPARTO),
    motivo=CINCO,
    registro={"flauta de hueso": (60, 92), "coro ritual": (38, 81), "garganta": (31, 72), "cuerno": (36, 78), "guembri": (29, 68), "sub": (29, 52), "campana de bronce": (50, 74)},
    ambiente=(
        fondo("cementerio", "cementerio", lambda c: ic.cementerio(c.p.n, 1, 5), 0.6),
        sucesos("la tierra se mueve", "tierra", *((s, cc, p, (lambda k=k, d=d: ic.tierra(0.9, k, d)), 0.9, pan) for k, (s, cc, p, d, pan) in enumerate((("La procesión", 3, 8, 1.4, -0.5), ("La procesión", 7, 0, 1.4, 0.5), ("Las lápidas", 3, 8, 1.2, 0.6), ("El himno", 2, 8, 1.5, -0.6), ("El himno", 5, 8, 1.5, 0.6), ("El himno", 7, 0, 2.0, 0.0), ("El nigromante", 1, 0, 1.6, -0.4), ("El nigromante", 3, 0, 1.6, 0.4), ("El nigromante", 5, 0, 1.8, -0.3), ("El nigromante", 6, 0, 2.0, 0.3), ("Se cierra la tierra", 1, 0, 1.6, 0.5), ("Se cierra la tierra", 3, 0, 1.6, -0.5), ("Se cierra la tierra", 6, 8, 2.0, 0.0))))),
        sucesos("campanas lejanas", "lejos", *((s, cc, p, (lambda m=m, k=k: ic.campana_bronce(m, 0.8, k, 5.0)), 0.8, pan) for k, (s, cc, p, m, pan) in enumerate((("La procesión", 1, 8, 50, 0.5), ("La procesión", 5, 8, 50, -0.5), ("El río rojo", 0, 0, 53, 0.6), ("El río rojo", 4, 0, 53, -0.6), ("El himno", 1, 0, 55, 0.4), ("El himno", 4, 0, 50, -0.4), ("Se cierra la tierra", 1, 8, 50, 0.6), ("Se cierra la tierra", 5, 8, 50, -0.6))))),
        sucesos("rezos", "murmullos", *((s, cc, 0, (lambda k=k: ic.murmullo(3.6, 0.8, k)), 0.7, pan) for k, (s, cc, pan) in enumerate((("La procesión", 0, -0.7), ("La procesión", 4, 0.7), ("Las lápidas", 2, 0.8), ("Las lápidas", 6, -0.8), ("El himno", 0, 0.7), ("El himno", 4, -0.7), ("El nigromante", 0, -0.8), ("El nigromante", 2, 0.8), ("El nigromante", 4, -0.5), ("Se cierra la tierra", 0, 0.8), ("Se cierra la tierra", 4, -0.8))))),
    ),
    climax=(
        llega("Las lápidas", None, golpe=lambda: [hondo(31, 1.6, 1, 0.32)]),
        llega("El guardián", None, golpe=lambda: [hondo(31, 1.8, 2, 0.45), (im.lamina(0.7, 2, 1.8), 0.12)], redoble=lambda v, k: ic.taiko((36, 40, 38)[k % 3], v, k % 6), patron=("........x.x.xxxx",), gr=0.4),
        llega("El río rojo", lambda s: al_reves(ic.sonajero(0.9, 1, 1.4), s), 10.0, 0.25, golpe=lambda: [hondo(34, 1.4, 3, 0.34)]),
        llega("El himno", None, golpe=lambda: [hondo(31, 2.6, 4, 0.42)]),
        llega("El nigromante", lambda s: al_reves(ic.campana_bronce(55, 1.0, 1, 4.0), s), 14.0, 0.4, golpe=lambda: [hondo(31, 2.4, 5, 0.44), (ic.tierra(1.0, 9, 2.0), 0.3)]),
        llega("Se levantan", None, golpe=lambda: [hondo(31, 2.2, 6, 0.55), (ic.tierra(1.0, 10, 1.8), 0.4), (im.lamina(0.9, 1, 2.2), 0.18), (ic.campana_bronce(43, 1.0, 2, 4.5), 0.4)]),
        llega("Tus propios aliados", lambda s: al_reves(ic.coro_ritual(55, 1.6, 0.9, "a", 1), s), 8.0, 0.4, golpe=lambda: [hondo(31, 1.8, 7, 0.5), (im.lamina(0.9, 3, 1.8), 0.15)], redoble=lambda v, k: ic.taiko((36, 40, 38)[k % 3], v, k % 6), patron=("....x.x.x.x.xxxx",), gr=0.45),
        llega("Se cierra la tierra", None, golpe=lambda: [hondo(31, 2.4, 8, 0.42), (ic.tierra(1.0, 11, 2.2), 0.3)]),
        llega("La procesión", lambda s: al_reves(ic.campana_bronce(50, 0.9, 3, 4.0), s), 14.0, 0.22),
    ),
    mesa={
        "flauta de hueso": canal(M, 0.0, "flauta", hueco=(420, 12000), sala=-7, eco=-14, tema=True), "coro solo": canal(M, 0.0, "coro", hueco=(130, 8000), eq=((620, 1.5, 0.8), (2600, 3.0, 0.8)), ancho=1.1, sala=-8, cede=0, tema=True), "himno": canal(M, 0.0, "coro", hueco=(150, 8000), ancho=1.1, sala=-5, cede=0, tema=True), "nigromante": canal(M, 0.0, "coro", hueco=(110, 9000), eq=((1200, 2.0, 0.8),), ancho=1.0, sala=-7, eco=-14, cede=0, tema=True),
        "flauta alta": canal(M, -5.5, "flauta", hueco=(600, 12500), pan=0.3, sala=-7, eco=-14), "cuernos": canal(M, -3.5, "cuerno", pan=-0.3, cede=3), "respuesta": canal(M, -5.0, "coro", hueco=(160, 5500), pan=0.35),
        "guembri": canal(B, 0.0, None, hueco=(46, 4500), eq=((85, 1.5, 0.9), (330, -2.0, 0.8), (1500, 2.0, 0.8)), ancho=0.0, sala=-22, bombeo=0.2, cede=4), "sub": canal(B, -4.5, "sub", hueco=(28, 85)),
        "voces graves": canal(R, -5.5, "coro", hueco=(120, 5500)), "rezo en cinco": canal(R, -5.0, "coro", hueco=(200, 6500), ancho=1.2, sala=-10), "campana": canal(R, -4.0, None, hueco=(160, 9000), eq=((500, -1.5, 0.8), (2200, 1.5, 0.8)), sala=-6, cede=4, pico=15), "dron": canal(R, -8.0, None, hueco=(60, 5000), ancho=1.3, sala=-12, cede=4),
        "tambores": canal(P, 0.0, "tambor", hueco=(48, 5000), sala=-11), "pasos": canal(P, -1.0, "bombo", hueco=(34, 3500), sala=-14), "taikos": canal(P, -2.0, "tambor", hueco=(60, 7000), sala=-11), "parches": canal(P, -5.0, "tambor", hueco=(120, 8000)), "huesos": canal(P, -5.0, "madera", hueco=(500, 13000)), "sonajero": canal(P, -8.5, "agudos", hueco=(2000, 14000), sala=-17), "coro de guerra": canal(P, -4.0, "coro", hueco=(150, 7000), sala=-10, cede=2, pico=15),
        "garras": canal(C, -1.0, None, hueco=(75, 5500), eq=((500, -2.0, 0.8), (1800, 2.0, 0.8)), ancho=0.6, sala=-20, cede=4), "cuernos de rito": canal(C, -2.0, "cuerno", hueco=(80, 4000), cede=3), "llegadas": canal(C, 0.0, "llegadas"),
        "cementerio": canal(A, -8.0, None, hueco=(120, 8000), ancho=1.4, sala=-14, cede=4), "tierra": canal(A, -5.0, None, hueco=(38, 4000), sala=-12, cede=3), "lejos": canal(A, -5.0, "lejos", hueco=(150, 5000)), "murmullos": canal(A, -9.0, None, hueco=(250, 8000), sala=-8, cede=3),
    },
    cortes={("Las lápidas", 7): "############....", ("El guardián", 3): "##############..", ("El guardián", 7): "############....", ("El nigromante", 1): "######..######..", ("Se levantan", 3): "############....", ("Se levantan", 7): "############....", ("Tus propios aliados", 3): "############....", ("Tus propios aliados", 7): "############...."},
    espacio=Espacio(salas={A: (5.0, 4500), R: (4.0, 5000), M: (3.4, 6000), B: (0.6, 1500), P: (2.0, 6500), C: (2.2, 5500)}, resonancias=((196, 0.7, 2), (392, 0.5, 2)), eco=3, bombeo=0.05, antes=0.030),
)
