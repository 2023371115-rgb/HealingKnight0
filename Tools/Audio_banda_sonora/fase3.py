"""
HOMÚNCULO, FASE 3: ANGIOGÉNESIS (146 BPM, Re menor). 80 compases, 2 min 11 s.

Ya se cree el rey: "soy la evolución". La idea es el bajo de los lamentos (Re, Do, Si bemol, La), que en la música antigua es el de quien va a
morir; él lo toca como una coronación, con órgano, coro y tambores. El suspiro del castillo se volvió un himno. En «Lamento» vuelve a oírse
lo que es: un violonchelo solo sobre ese bajo.
"""
import compositor_v7 as cv
import instrumentos_circulatorio as ic
import instrumentos_final as fi
import instrumentos_mundos as im
import instrumentos_nervioso as iv
import instrumentos_respiratorio as ir
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R
from forma_mundos import Acordes, Frase, Golpes, Linea, Motivo, Mundo, Seccion, Voz, escrito, fijo, relativa, segunda, tema
from generar_musica_adaptativa import bombo, sint_sub
from mesa_mundos import Espacio
from taller import al_reves, arregla, callan, canal, en, figura, fondo, gol, hondo, llega, octavas, sucesos

ESCALA = {2, 4, 5, 7, 9, 10, 1}
CORONA = Motivo((0, 6, 8, 12), (6, 2, 4, 4), "R! b2-1 R! 5")

FORMA = (
    Seccion("Crecen los vasos", "Intro", 8, "Dm C Bb A Dm C Bb A", fuerza=(0.74, 0.90)),
    Seccion("El trono de carne", "A", 8, "Dm C Bb A Dm Gm Eb A", fuerza=(0.91, 0.96)),
    Seccion("Soy la evolución", "A", 8, "Dm Bb F C Gm Dm Eb A", fuerza=(0.92, 0.97)),
    Seccion("La tos", "B", 8, "Dm Dm Eb Eb Dm Dm A A", fuerza=(0.90, 0.98)),
    Seccion("Cortar el vaso", "B", 8, "Bb C Dm Dm Bb C A A", fuerza=(0.91, 0.98), pausa=(3, 12, 16)),
    Seccion("Lamento", "B", 8, "Dm C Bb A Dm C Bb A", fuerza=(0.70, 0.90)),
    Seccion("El corazón es mío", "A", 8, "Gm Dm A Dm Gm Dm Eb A", fuerza=(0.93, 0.98), pausa=(7, 12, 16)),
    Seccion("El rey", "Clímax", 8, "Dm C Bb A Dm F Gm A", fuerza=(1.0,)),
    Seccion("Todo lo alimenta", "Clímax", 8, "Bb C Dm F Gm Dm Eb A", fuerza=(1.0,)),
    Seccion("Vuelven a crecer", "Resolución", 8, "Dm C Bb A Dm C Bb A", fuerza=(0.86, 0.74)),
)

TEMA = {
    "Crecen los vasos": ("", "r/8 C5/4! E5/4", "r/8 Bb4/4! D5/4", "r/8 A4/4! C#5/4", "A5/6! G5/2 F5/8", "G5/6! F5/2 E5/8", "F5/4! D5/4 Bb5/8!", "A5/4! G5/2 E5/2 C#5/4! r/4"),
    "El trono de carne": ("D5/6! C#5/2 D5/8!", "E5/6! D5/2 C5/4 G5/4", "F5/6! E5/2 D5/4 Bb5/4", "A5/8! G5/4 E5/4", "F5/6! E5/2 F5/4! A5/4", "Bb5/6! A5/2 G5/4 D6/4", "Bb5/6! G5/2 Eb5/4! G5/4", "A5/6! E5/2 C#5/4! r/4"),
    "Soy la evolución": ("A5/4! D6/4 F6/6! E6/2", "D6/6! C6/2 Bb5/8", "C6/4! A5/4 F5/4! A5/4", "G5/6! A5/2 G5/4 E5/4", "Bb5/4! D6/4 G6/6! F6/2", "F6/6! E6/2 D6/8", "Eb6/4! Bb5/4 G5/4! Bb5/4", "C#6/4! E6/4 A5/4! r/4"),
    "La tos": (
        "D6/1! D6/1 r/2 A5/1! A5/1 r/2 F5/4! r/4", "r/4 D5/1! F5/1 A5/1 D6/1 F6/4! r/4", "Eb6/1! Eb6/1 r/2 Bb5/1! Bb5/1 r/2 G5/4! r/4", "r/4 Eb5/1! G5/1 Bb5/1 Eb6/1 G6/4! r/4",
        "F6/1! F6/1 r/2 D6/1! D6/1 r/2 A5/1! A5/1 r/2 F5/1! F5/1 r/2", "r/2 D5/1! A5/1 r/2 F5/1! D6/1 r/2 A5/1! F6/1 D6/4!", "E6/1! E6/1 r/2 C#6/1! C#6/1 r/2 A5/1! A5/1 r/2 G5/1! G5/1 r/2", "E5/1! G5/1 A5/1 C#6/1 E6/4! C#6/4 r/4"),
    "Cortar el vaso": (
        "D6/1! Bb5/1 F5/1 Bb5/1 D6/2! F6/2 D6/1! Bb5/1 F5/1 D5/1 F5/4", "E6/1! C6/1 G5/1 C6/1 E6/2! G6/2 E6/1! C6/1 G5/1 E5/1 G5/4", "F6/1! D6/1 A5/1 D6/1 F6/2! A6/2 F6/1! D6/1 A5/1 F5/1 A5/4", "A5/2! r/2 D6/2! r/2 F6/4! r/4",
        "Bb5/1! D6/1 F6/1 D6/1 Bb5/1! F5/1 D5/1 F5/1 Bb5/2! D6/2 F6/4", "C6/1! E6/1 G6/1 E6/1 C6/1! G5/1 E5/1 G5/1 C6/2! E6/2 G6/4", "C#6/1! E6/1 A6/1 E6/1 C#6/1! A5/1 E5/1 A5/1 C#6/2! E6/2 A6/4", "E6/2! r/2 C#6/2! r/2 A5/4! r/4"),
    "Lamento": ("A5/8! F5/8", "G5/8! E5/8", "F5/6! E5/2 D5/8", "E5/6! D5/2 C#5/8", "D6/8! A5/8", "C6/6! Bb5/2 G5/8", "Bb5/6! A5/2 F5/4 D5/4", "C#5/4! E5/4 A5/4! r/4"),
    "El corazón es mío": ("G5/3! G5/3 Bb5/2! D6/4 Bb5/4", "F5/3! F5/3 A5/2! D6/4 A5/4", "E5/3! E5/3 G5/2! C#6/4 A5/4", "D6/3! D6/3 C#6/2! D6/4! r/4", "Bb5/3! Bb5/3 D6/2! G6/4 D6/4", "A5/3! A5/3 D6/2! F6/4 D6/4", "G5/3! G5/3 Bb5/2! Eb6/4 G6/4", "E6/3! C#6/3 A5/2! E5/4! r/4"),
    "El rey": ("D6/6! C#6/2 D6/4! F6/4", "E6/6! D6/2 C6/4! G6/4", "F6/6! E6/2 D6/4! Bb5/4", "E6/3! C#6/1 A5/4 C#6/3! E6/1 A6/4", "A6/6! G6/2 F6/4! D6/4", "C6/6! F6/2 A6/4! F6/4", "G6/6! F6/2 D6/4! Bb5/4", "C#6/4! E6/4 A5/4! r/4"),
    "Todo lo alimenta": ("D6/4! F6/4 Bb5/4! D6/4", "E6/4! G6/4 C6/4! E6/4", "F6/4! A6/4 D6/4! F6/4", "A6/8! F6/4 C6/4", "Bb5/4! D6/4 G6/4! D6/4", "A5/4! D6/4 F6/4! D6/4", "G6/4! Eb6/4 Bb5/4! Eb6/4", "E6/2! r/2 C#6/2! r/2 A5/4! r/4"),
    "Vuelven a crecer": ("D5/6! C#5/2 D5/8", "r/8 E5/6! D5/2", "D5/8! r/8", "r/8 C#5/4 E5/4", "F5/6! E5/2 D5/8", "r/8 G4/8", "Bb4/6! A4/2 r/8", "A4/4! C#5/4 E5/4 r/4"),
}
VENA = {      # cada vaso le trae otra voz
    "El trono de carne": ("A4/8! F4/8", "G4/8! E4/8", "D4/8! F4/8", "C#4/8! E4/8", "A4/8! D5/8", "D5/8! Bb4/8", "Eb4/8! Bb4/8", "E4/8! A4/4 r/4"), "Soy la evolución": ("F5/8! D5/8", "F5/8! D5/8", "A4/8! C5/8", "E5/8! C5/8", "D5/8! Bb4/8", "A4/8! F5/8", "G4/8! Bb4/8", "E5/4! C#5/4 A4/4! r/4"),
    "Lamento": ("r/8 D5/4 A4/4", "r/8 C5/4 G4/4", "r/8 Bb4/4 F4/4", "r/8 A4/4 E4/4", "F5/8 D5/8", "E5/8 C5/8", "D5/8 Bb4/8", "E4/4 C#5/4 E5/4! r/4"), "El corazón es mío": ("D5/8! G5/8", "D5/8! F5/8", "C#5/8! E5/8", "F5/8! A5/4 r/4", "G5/8! Bb5/8", "F5/8! A5/8", "Eb5/8! Bb5/8", "A5/8! C#5/4 r/4"),
    "El rey": ("A5/8! F5/8", "G5/8! E5/8", "F5/8! D5/8", "E5/8! C#5/8", "D5/8! A5/8", "A5/8! C6/8", "Bb5/8! G5/8", "A5/4! G5/4 E5/4! r/4"), "Todo lo alimenta": ("F5/6! E5/2 D5/8!", "G5/6! F5/2 E5/8!", "A5/6! G5/2 F5/8!", "C6/6! Bb5/2 A5/8!", "Bb5/6! A5/2 G5/8!", "A5/6! G5/2 F5/8!", "Bb5/6! Ab5/2 G5/8!", "A5/4! G5/4 E5/4! r/4")}

LAMENTO = {      # Re, Do, Si bemol, La: y nunca lo camina igual
    "Crecen los vasos": ("R! - - - - - - - - - - - r r r r", "R! - - - - - - - - - - - r r r r", "R! - - - - - - - R - - - - - r r", "R! - - - - - - - R - - - 5 - - -", "R! - r r r r R - R! - r r r r R -", "R! - r r r r R - R! - r r r r R -", "R! - r r R - r r R! - r r R - r r", "R! - R - 3! - 3 - 5! - 7 - r r r r"),
    "El trono de carne": ("R! - - r r r R - R! - - r R - 5 -", "R! - - r r r R - R! - - r 5 - 3 -", "R! - - r r r R - R! - - r 3 - 5 -", "R! - - r R - - r 5! - - r 7 - 5 -", "R! - - r r r R - R! - - r 5 - R+12 -", "R! - - r r r R - 5! - - r 3 - R -", "R! - - r r r R - 5! - - r 5 - 3 -", "R! - - r 3 - 5 - R+12! - - - r r r r"),
    "Soy la evolución": ("R! r R R r r R r 5! r 5 5 r r 3 r", "R! r R R r r R r 5! r 5 5 r r R+12 r", "R! r R R r r R r 5! r 5 5 r r 3 r", "R! r R R r r R r 3! r 3 3 r r 5 r", "R! r R R r r R r 5! r 5 5 r r 7 r", "R! r R R r r R r 5! r 5 5 r r R+12 r", "R! r R R r r R r 3! r 3 3 r r 5 r", "R! r R R 3! r 3 r 5! r r r r r r r"),
    "La tos": ("R! R r r R! R r r R! - - - r r r r", "r r r r R! R R R R! - - - r r r r", "R! R r r R! R r r R! - - - r r r r", "r r r r R! R R R R! - - - r r r r", "R! R r r R! R r r 5! 5 r r 3! 3 r r", "r r R! R r r R! R r r 5! 5 R+12! - - -", "R! R r r 3! 3 r r 5! 5 r r 7! 7 r r", "R! R 3 3 5! - - - R+12! - - - r r r r"),
    "Cortar el vaso": ("R! R R R 5 R 3 R R! R R R 5 R 3 R", "R! R R R 5 R 3 R R! R R R 5 3 R 3", "R! R R R 5 R 3 R R! R R R 5 R R+12 5", "R! r r r 5! r r r R! - - - r r r r", "R! R 5 R 3 R 5 R R! R 5 R 3 5 R+12 5", "R! R 5 R 3 R 5 R R! R 5 R 3 5 R+12 5", "R! R 5 R 3 R 5 R 5! 5 R+12 5 3 5 7 5", "R! r r r 3! r r r 5! - - - r r r r"),
    "Lamento": ("R! - - - - - - - - - - - r r r r", "R! - - - - - - - - - - - r r r r", "R! - - - - - - - - - - - r r r r", "R! - - - - - - - 5 - - - r r r r", "R! - - - - - r r R - - - - - r r", "R! - - - - - r r R - - - - - r r", "R! - - - R - - - 5! - - - 3 - - -", "R! - R - 3! - 3 - 5! - 7 - r r r r"),
    "El corazón es mío": ("R! - - R! - - R - R! r R r 5 r R r", "R! - - R! - - R - R! r R r 5 r R r", "R! - - R! - - R - 5! r 5 r 7 r 5 r", "R! - - R! - - 5 - R+12! - - - r r r r", "R! - - R! - - R - 5! r 5 r R+12 r 5 r", "R! - - R! - - R - 5! r 5 r 3 r R r", "R! - - R! - - R - 5! r 5 r 3 r 5 r", "R! - - 3! - - 5 - R+12! - - - r r r r"),
    "El rey": ("R! - R R r R R - R! - R R 5 - R+12 -", "R! - R R r R R - R! - R R 5 - 3 -", "R! - R R r R R - R! - R R 3 - 5 -", "R! - R R 3 - 3 - 5! - 5 5 7 - 5 -", "R! - R R r R R - 5! - 5 5 R+12 - 5 -", "R! - R R r R R - 5! - 5 5 3 - 5 -", "R! - R R r R R - 5! - 5 5 3 - R -", "R! - R R 3! - 5 - R+12! - - - r r r r"),
    "Todo lo alimenta": ("R! R r R R r R R 5! 5 r 5 3 r 5 5", "R! R r R R r R R 5! 5 r 5 3 r 5 5", "R! R r R R r R R 5! 5 r 5 R+12 r 5 5", "R! R r R R r R R 5! 5 r 5 3 r R R", "R! R r R R r R R 5! 5 r 5 R+12 r 5 5", "R! R r R R r R R 5! 5 r 5 3 r R R", "R! R r R R r R R 5! 5 r 5 3 r 5 5", "R! r r r 3! r r r 5! r r r r r r r"),
    "Vuelven a crecer": ("R! - - - - - - - - - - - r r r r", "R! - - - - - - - - - - - r r r r", "R! - - - - - - - - - - - r r r r", "R! - - - - - - - 5 - - - r r r r", "R! - - - - - r r R - r r r r r r", "R! - - - - - r r R - r r r r r r", "R! - - - - - - - r r r r r r r r", "R! - - - 3 - - - 5 - - - r r r r")}
SUB = {s: ("R! - - - - - - - - - - - - - - -",) for s in ("Crecen los vasos", "Lamento", "Vuelven a crecer")} | {"El trono de carne": ("R! - - - - - - - R! - - - - - r r",), "Soy la evolución": ("R! - - - - r r r R - - - - r r r",), "La tos": ("R! - - - - - r r R! - - - - - r r", "r r r r R! - - - - - - - - - r r"), "Cortar el vaso": ("R! - - - - - - - - - - - - - - r",), "El corazón es mío": ("R! - - R! - - R! - R! - - - - - r r",), "El rey": ("R! - - - - - - - R! - - - - - - -",), "Todo lo alimenta": ("R! - - - R - - - R! - - - R - - -",)}
TRIBUTO = {      # contrabajos, garganta y cuerno: el cuerpo entero trabajando para él
    "El trono de carne": en("2468", ("r r r r r r r r R! - R! - 5! - - -", "r r r r r r r r R! - R! - 3! - 5! -")), "Soy la evolución": ("R! r r r r r R! r r r r r 5! r 5! r", "R! r r r r r R! r r r r r 5! r 3! r", "R! r r r r r R! r r r r r 3! r 5! r", "R! r r r r r R! r R! r R! r 5! r r r", "R! r r r r r R! r r r r r 5! r 7! r", "R! r r r r r R! r r r r r 5! r R! r", "R! r r r r r R! r r r r r 3! r 5! r", "R! r R! r 3! r 3! r 5! r r r r r r r"),
    "La tos": en("124568", ("R! r r r R! r r r R! - - - r r r r", "r r r r R! R R R R! - - - r r r r")), "Cortar el vaso": ("R! r r R r r R r 5! r r 5 r r 3 r", "R! r r R r r R r 5! r r 5 r r 3 r", "R! r r R r r R r 5! r r 5 r r R r", "R! r r r R! r r r R! - - - r r r r", "R! r r R r r R r 3! r r 3 r r 5 r", "R! r r R r r R r 3! r r 3 r r 5 r", "R! r R r 3! r 3 r 5! r 5 r 7! r 7 r", "R! r r r 3! r r r 5! - - - r r r r"),
    "El corazón es mío": ("R! - r R! - r R! - r r r r 5! r r r", "R! - r R! - r R! - r r r r 5! r r r", "R! - r R! - r R! - r r r r 7! r r r", "R! - r R! - r R! - R! - - - r r r r", "R! - r R! - r R! - r r r r 5! r r r", "R! - r R! - r R! - r r r r 3! r r r", "R! - r R! - r R! - r r r r 5! r r r", "R! - r 3! - r 5! - R! - - - r r r r"),
    "El rey": en("12345678", ("R! - - r R! - R! - r r R! - 5! - - r", "R! - - r R! - R! - r r R! - 3! - - r", "R! - - r R! - R! - r r R! - 5! - - r", "R! - - - 3! - - - 5! - - - 7! - 5! -", "R! - - r R! - R! - r r 5! - R! - - r", "R! - - r R! - R! - r r 5! - 3! - - r", "R! - - r R! - R! - r r 5! - 3! - - r", "R! - - - 3! - - - 5! - - - r r r r")),
    "Todo lo alimenta": en("2345678", ("R! r R! r r r R! r 5! r 5! r r r 3! r", "R! r R! r r r R! r 5! r 5! r r r 3! r", "R! r R! r r r R! r 5! r 5! r r r R! r", "R! r r r 3! r r r 5! r r r r r r r"))}

REPARTO = {      # los vasos que lo alimentan en cada compás
    "El trono de carne": {"taikos": "245678", "timbales": "1357", "aros": "3678"}, "Soy la evolución": {"bombo": "1235678", "aros": "1256", "taikos": "2345678"}, "La tos": {"taikos": "2468"}, "Cortar el vaso": {"aros": "1256", "taikos": "123567"},
    "El corazón es mío": {"aros": "2367", "timbales": "458"}, "El rey": {"taikos": "1245678", "aros": "357", "platos cerrados": "1268"}, "Todo lo alimenta": {"bombo": "1235678", "taikos": "2345678", "platos cerrados": "3456", "aros": "127"},
}

FASE3 = Mundo(
    nombre="Final_Fase3", base="", bpm=146, tonica=2, escala=frozenset(ESCALA), titulo="Angiogénesis",
    idea="se corona rey sobre el bajo de los que van a morir", forma=FORMA, tema=TEMA,
    protagonistas=(
        Voz("órgano", "órgano del castillo", lambda nt, d, v: fi.organo_castillo(nt.midi, d, v, nt.i % 2, 0.9), tema("El trono de carne", "La tos", "El rey"), vel=0.90, puerta=0.96, tema=True),
        Frase("cuernos", "cuerno", vm.viento("cuerno", 0.94, 3), octavas(tema("Soy la evolución", "El corazón es mío"), -12), tema=True),
        Voz("vasos", "hilo de fibrina", lambda nt, d, v: ic.fibrina(nt.midi, max(d, 0.11), v, nt.i % 4), tema("Cortar el vaso"), vel=0.92, puerta=0.94, tema=True),
        Frase("violonchelo", "violonchelo", vm.viento("chelo", 0.92, 1), octavas(tema("Crecen los vasos", "Lamento", "Vuelven a crecer"), -12), tema=True),
        Voz("coro", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "a", nt.i % 3, 0.05, None, 0.2, 7), octavas(tema("Todo lo alimenta"), -12), vel=0.92, puerta=0.98, tema=True),
        Voz("coro que lo corona", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "a", nt.i % 3, 0.05, None, 0.15, 6), octavas(tema("El rey", "Soy la evolución", "El corazón es mío"), -12), vel=0.84, puerta=0.97),
        Voz("cuerdas de arriba", "cuerdas", lambda nt, d, v: ir.cuerdas(nt.midi, d, v, nt.i % 3, 0.07, 0.18, 1.2), tema("Soy la evolución", "El corazón es mío", "Todo lo alimenta"), vel=0.80, puerta=1.0),
        Voz("otra vena", "cuerdas", lambda nt, d, v: ir.cuerdas(nt.midi, d, v, nt.i % 3, 0.10, 0.2, 0.9), escrito({k: v for k, v in VENA.items() if k in ("El trono de carne", "Soy la evolución", "Lamento", "El corazón es mío")}), vel=0.76, puerta=1.0),
        Frase("cuerno de la corona", "cuerno", vm.viento("cuerno", 0.92, 2), escrito({k: v for k, v in VENA.items() if k in ("El rey", "Todo lo alimenta")}, -1)),
        Voz("bajo de fuelle", "bajo de fuelle", lambda nt, d, v: ic.bajo_fuelle(nt.midi, d, v, nt.i % 3, 0.7), relativa(LAMENTO, 28, ESCALA), vel=0.88, puerta=0.94),
        Linea("sub", "sub", lambda c: sint_sub, relativa(SUB, 26, ESCALA), puerta=0.93),
    ),
    secundarios=(
        Acordes("órgano lleno", "órgano del castillo", lambda nt, d, v: fi.organo_castillo(nt.midi, d, v, nt.voz, 0.55), {"Crecen los vasos": en("5678", figura("*---------------", v=0.5)), "Soy la evolución": figura("*-----*-*-----*-", v=0.55), "La tos": figura("*---*---*-------", "....*---*-------", "*---*---*-------", "....*---*-------", "*---*---*---*---", "..*-..*-..*-*---", "*---*---*---*---", "*---*---*---....", v=0.56), "El corazón es mío": figura("*--*--*-*-------", v=0.56), "El rey": figura("*---------------", "*-------*---*---", v=0.60), "Todo lo alimenta": figura("*---*---*---*---", v=0.60), "Lamento": en("5678", figura("*---------------", v=0.46)), "Vuelven a crecer": figura("*---------------", "", v=0.44)}, entre=(48, 67), n=4, vel=0.56, abre=0.3, cola=0.05),
        Acordes("galería", "coro ritual", lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "o", nt.voz, 0.22, "a" if nt.seccion in ("El rey", "Todo lo alimenta") else None, 0.0, 4), {"El trono de carne": None, "Lamento": None, "El rey": None, "Cortar el vaso": en("3478", figura("*---------------", v=0.54)), "Todo lo alimenta": en("1357", figura("*---------------", v=0.6)), "Crecen los vasos": figura("*---------------", v=0.46), "Vuelven a crecer": en("5678", figura("*---------------", v=0.44))}, entre=(47, 66), n=4, vel=0.58, abre=0.4, cola=0.12),
        Acordes("sangre que corre", "cuerdas cortas", lambda nt, d, v: ir.spiccato(nt.midi, v, nt.i % 4, 0.10), {"El trono de carne": figura("0.1.2.1.0.1.2.1.", "0.1.2.3.2.1.0.1.", v=0.48), "Soy la evolución": figura("0.120.120.120.12", "2.102.102.102.10", v=0.52), "Cortar el vaso": en("124567", figura("0..0..0.1..1..1.", "2..2..2.1..1..1.", v=0.5)), "El corazón es mío": figura("0..0..0.1.1.2.2.", v=0.54), "El rey": figura("0121012101210121", "2101210121012321", v=0.52), "Todo lo alimenta": figura("0.12.1210.12.121", "1.23.2321.23.232", v=0.54), "Crecen los vasos": en("5678", figura("0...1...2...1...", "0.1.2.1.0.1.2.1.", v=0.44)), "La tos": en("5678", figura("0.0.1.1.2.2.1.1.", v=0.5))}, entre=(50, 69), n=4, abre=0.45, humano=4.0),
        Voz("vasos que se abren", "célula", lambda nt, d, v: fi.celula(v, nt.i % 10, nt.midi), CORONA.en({"El trono de carne": (0, 2, 4, 6), "Crecen los vasos": tuple(range(1, 8)), "Lamento": (4, 5, 6), "Vuelven a crecer": (0, 1, 2, 3), "El corazón es mío": (0, 1, 4, 5)}, 57), vel=0.80, puerta=1.0),
        Voz("tributo", "guembri", lambda nt, d, v: ic.guembri(nt.midi, max(d, 0.2), v, nt.i % 4, 1.4), relativa(TRIBUTO, 38, ESCALA), vel=0.94),
        Frase("cuernos graves", "cuerno", vm.viento("cuerno", 0.94, 3), relativa(TRIBUTO, 38, ESCALA)),
        Voz("toses", "tos", lambda nt, d, v: ir.tos(v, nt.i % 5), relativa({"La tos": ("R! r r r R! r r r r r r r r r r r", "r r r r r r r r R! r r r r r r r", "R! r r r R! r r r r r r r r r r r", "r r r r r r r r R! r r r r r r r", "R! r r r r r r r R! r r r r r r r", "r r r r r r r r r r r r R! r r r", "R! r r r r r r r R! r r r r r r r", "")}, 50, ESCALA), vel=0.9),
        Voz("gritos", "herreros", lambda nt, d, v: ic.herreros(nt.midi, 0.22, v, ("o", "a")[nt.i % 2], nt.i % 3), relativa({"El corazón es mío": lambda i: [(0, 2, "R+12!"), (3, 2, "R+12!"), (6, 2, "5!")], "Todo lo alimenta": lambda i: [(4, 2, "R+12!"), (12, 2, "R+12!")] if i % 2 else [], "El rey": lambda i: [(14, 2, "5!")] if i % 2 else []}, 38, ESCALA), vel=0.92),
    ),
    percusion=arregla((
        Golpes("bombo", "bombo", fijo(bombo("tribal")), {"Crecen los vasos": gol("0000 1000 1000 1010 1000 1010 1010 1110"), "El trono de carne": gol("1010 1010 1011 1010 1010 1010 1011 1100"), "Soy la evolución": ("X..X..X.X..X..X.", "X..X..X.X..X..X.", "X..X..X.X..X..X.", "X..X..X.X.X.X...", "X..X..X.X..X..X.", "X..X..X.X..X..X.", "X..X..X.X..X..X.", "X.X.X.X.X......."), "La tos": ("X...X...X.......", "....XXXXX.......", "X...X...X.......", "....XXXXX.......", "X...X...X...X...", "..X...X...X.X...", "X.X.X.X.X.X.X.X.", "XXXXX...X......."), "Cortar el vaso": gol("1111 1111 1111 1110 1111 1111 hhhh 1110"), "Lamento": gol("1000 1000 1000 1000 1000 1000 1010 1110"), "El corazón es mío": ("X..X..X.X...X...", "X..X..X.X...X...", "X..X..X.X...X...", "X..X..X.X.......", "X..X..X.X...X...", "X..X..X.X...X...", "X..X..X.X...X.X.", "X..X..X.X......."), "El rey": gol("1h1h 1h1h 1h1h 1111 1h1h 1h1h 1h1h 1110"), "Todo lo alimenta": gol("AAAA AAAA AAAA 1110 AAAA AAAA AAAA 1110"), "Vuelven a crecer": gol("1000 1000 1000 1010 1000 0000 1000 1010")}, bombo=True),
        Golpes("taikos", "taiko", lambda v, k: ic.taiko((29, 36, 33)[k % 3], v, k % 6), {"Crecen los vasos": gol("0000 0000 0000 0004 0004 0014 0a0a 7770"), "El trono de carne": gol("0304 0304 0a04 0a77 0304 0304 0a0a 7700"), "Soy la evolución": ("x.Xx.Xx.x.Xx.Xx.", "x.Xx.Xx.x.XxXXx.", "x.Xx.Xx.x.Xx.Xx.", "XxXxXxXxX.......", "x.Xx.Xx.x.Xx.Xx.", "x.Xx.Xx.x.XxXXx.", "x.Xx.Xx.x.Xx.Xx.", "XxxxXxxxX......."), "La tos": gol("0000 0072 0000 0072 0000 5552 0000 iS20"), "Cortar el vaso": gol("MaMa MaMa MaMK 1110 MaMa MaMK KKKK 1110"), "Lamento": gol("0000 0000 0000 0004 0004 000a 0a0a 7770"), "El corazón es mío": ("X..X..X.x.x.X.x.", "X..X..X.x.x.X.xx", "X..X..X.x.x.X.x.", "X..X..X.XxXxXxXx", "X..X..X.x.x.X.x.", "X..X..X.x.x.X.xx", "X..X..X.xxxxXxxx", "XxxXxxXxX......."), "El rey": gol("KGKG KGKx KGKG KGii KGKG KGKx KGKG KK00"), "Todo lo alimenta": gol("HlHl HlHF HlHl HFKi HlHl HlHF KKKK h110"), "Vuelven a crecer": gol("0004 0000 0004 0000 0004 0000 0004 000a")}, zigzag=0.4, humano=4.0),
        Golpes("timbales", "timbal", lambda v, k: ir.timbal((38, 45, 43, 38)[k % 4], v, k % 4), {"El trono de carne": gol("1000 1000 1000 1077 1000 1000 1000 1110"), "El corazón es mío": gol("1010 1010 1010 7710 1010 1010 7777 1110"), "El rey": gol("1010 1010 1010 1077 1010 1010 1010 7710"), "Todo lo alimenta": gol("1000 1000 1000 1777 1000 1000 1000 1110"), "La tos": gol("0000 7720 0000 7720 1111 0000 7777 1110"), "Crecen los vasos": gol("0000 0000 0000 0000 1000 1000 1000 7770")}, pan=0.1),
        Golpes("aros", "aro", lambda v, k: ic.aro(v, k % 8), {"El trono de carne": gol("9999 9999 9999 9900 9999 9999 9999 0000"), "Soy la evolución": ("x.xx.xx.x.xx.xx.",), "Cortar el vaso": gol("bbbb bbbb bbbb 0000 bbbb bbbb 7777 0000"), "El corazón es mío": gol("8888 8888 8888 0000 8888 8888 7777 0000"), "El rey": gol("yyyy yyyy yyyy yy00 yyyy yyyy yyyy 0000"), "Todo lo alimenta": gol("CCCC CCCC CCCC CC00 CCCC CCCC CCCC 0000")}, pan=-0.35, zigzag=0.2),
        Golpes("platos cerrados", "platillo", lambda v, k: im.plato_banda("cerrado", v, k % 4), {"El rey": gol("yyyy yyyy yyyy yy00 yyyy yyyy yyyy 0000"), "Todo lo alimenta": gol("aaaa aaaa aaaa aa00 aaaa aaaa 7777 0000"), "Soy la evolución": gol("9999 9999 9999 9900 9999 9999 9999 0000")}, pan=0.35),
        Golpes("latido", "latido", lambda v, k: ic.latido(v, k % 2), {"Crecen los vasos": ("X..x....X..x....",), "Lamento": ("X..x............", "", "X..x............", "", "X..x....X..x....", "X..x....X..x....", "X..x....X..x....", ""), "El corazón es mío": ("X..x....X..x....",), "Vuelven a crecer": ("X..x....X..x....", "X..x............")}),
        Golpes("platos", "platillo", lambda v, k: im.plato_banda("golpe", v, k % 4), {**{(s, 0): "X..............." for s in ("El trono de carne", "Soy la evolución", "Cortar el vaso", "El corazón es mío", "El rey", "Todo lo alimenta")}, ("La tos", 1): "........X.......", ("La tos", 3): "........X.......", ("El rey", 4): "X...............", ("Todo lo alimenta", 3): "X...............", ("Todo lo alimenta", 6): "X..............."}, pan=-0.1),
    ), REPARTO),
    motivo=CORONA,
    registro={"órgano del castillo": (43, 94), "cuerno": (33, 86), "hilo de fibrina": (55, 95), "violonchelo": (43, 80), "coro ritual": (43, 84), "cuerdas": (45, 96), "bajo de fuelle": (26, 62), "sub": (24, 48), "cuerdas cortas": (45, 82), "célula": (50, 74), "guembri": (33, 62), "tos": (48, 64), "herreros": (38, 66)},
    ambiente=(
        fondo("torrente", "torrente", lambda c: ic.torrente(c.p.n, 3, 160, 4, 0.35), 0.5),
        fondo("castillo", "castillo", lambda c: fi.castillo(c.p.n, 4, 10, 0.5), 0.5),
        sucesos("lo que respira cerca", "lejos", *((s, cc, p, x, 0.6, pan) for s, cc, p, x, pan in (("Crecen los vasos", 0, 0, lambda: ic.rugido(2.6, 0.8, 1, 26), 0.0), ("Crecen los vasos", 3, 8, lambda: ir.ahogo(1.4, 0.8, 1), 0.6), ("Lamento", 1, 8, lambda: ir.ahogo(1.4, 0.8, 2), -0.6), ("Lamento", 3, 0, lambda: ic.campana_bronce(45, 0.8, 1, 4.5), 0.5), ("Lamento", 7, 0, lambda: ic.campana_bronce(45, 0.8, 2, 4.5), -0.5), ("Vuelven a crecer", 2, 8, lambda: ic.rugido(2.4, 0.8, 2, 26), -0.5), ("Vuelven a crecer", 6, 8, lambda: ir.ahogo(1.4, 0.8, 3), 0.6), ("Cortar el vaso", 3, 12, lambda: ic.embolo(1.0, 2), 0.0)))),
    ),
    climax=(
        llega("El trono de carne", lambda s: ir.plato_crece(s, 0.9, 6), 10.0, 0.35, golpe=lambda: [hondo(26, 1.8, 1, 0.5), (im.lamina(0.9, 1, 1.8), 0.18)], redoble=lambda v, k: ir.timbal((38, 45)[k % 2], v, k % 4), patron=("....x.x.xxxxxxxx",), gr=0.35),
        llega("Soy la evolución", None, golpe=lambda: [hondo(26, 1.6, 2, 0.48), (ic.taiko(29, 1.0, 2), 0.35)]),
        llega("La tos", None, golpe=lambda: [hondo(26, 1.0, 3, 0.45), (ir.tos(1.0, 3), 0.4)]),
        llega("Cortar el vaso", lambda s: ir.plato_crece(s, 0.8, 7), 8.0, 0.35, golpe=lambda: [hondo(22, 1.2, 4, 0.42)]),
        llega("Lamento", None, golpe=lambda: [hondo(26, 2.8, 5, 0.48), (ic.campana_bronce(38, 1.0, 3, 4.5), 0.3)]),
        llega("El corazón es mío", None, golpe=lambda: [hondo(31, 1.4, 6, 0.46), (ic.herreros(43, 0.5, 1.0, "a", 1), 0.35)], redoble=lambda v, k: ic.taiko((29, 36, 33)[k % 3], v, k % 6), patron=("....xxxxxxxxxxxx",), gr=0.4),
        llega("El rey", lambda s: ir.plato_crece(s, 1.0, 8), 12.0, 0.45, golpe=lambda: [hondo(26, 2.0, 7, 0.55), (im.lamina(1.0, 2, 2.0), 0.22), (ic.martillo_pilon(1.0, 3), 0.3)]),
        llega("Todo lo alimenta", None, golpe=lambda: [hondo(22, 1.8, 8, 0.52), (im.lamina(1.0, 3, 1.8), 0.2)]),
        llega("Vuelven a crecer", None, golpe=lambda: [hondo(26, 2.4, 9, 0.44)]),
        llega("Crecen los vasos", lambda s: al_reves(ic.campana_bronce(50, 0.8, 4, 4.0), s), 10.0, 0.22),
    ),
    mesa={
        "órgano": canal(M, 0.0, None, hueco=(170, 10000), eq=((1300, 1.5, 0.8),), sala=-7, tema=True), "cuernos": canal(M, 2.0, "cuerno", hueco=(120, 8000), eq=((300, 1.0, 0.9), (1300, 3.0, 0.9), (2800, 2.0, 0.9)), tema=True), "vasos": canal(M, 0.0, None, hueco=(280, 10500), sala=-13, eco=-18, tema=True), "violonchelo": canal(M, 0.0, "chelo", sala=-7, tema=True), "coro": canal(M, 0.0, "coro", hueco=(150, 9000), eq=((900, 1.0, 0.8), (2700, 3.0, 0.8)), ancho=1.1, sala=-8, cede=0, tema=True),
        "coro que lo corona": canal(M, -3.5, "coro", hueco=(170, 8500), cede=2), "cuerdas de arriba": canal(M, -4.0, "cuerdas", hueco=(500, 12500), cede=2), "otra vena": canal(M, -5.0, "cuerdas", hueco=(170, 7000), pan=0.35), "cuerno de la corona": canal(M, -4.0, "cuerno", pan=-0.35, cede=3),
        "bajo de fuelle": canal(B, 0.0, "bajo", hueco=(46, 3400)), "sub": canal(B, -4.0, "sub", hueco=(25, 80)),
        "órgano lleno": canal(R, -5.5, "pad", hueco=(130, 6000), sala=-8), "galería": canal(R, -6.0, "coro"), "sangre que corre": canal(R, -4.5, "cuerdas", hueco=(200, 10000), sala=-15), "vasos que se abren": canal(R, -5.0, None, hueco=(180, 9000), sala=-11, eco=-14, pico=15),
        "bombo": canal(P, 1.0, "bombo", hueco=(32, 6000), sala=-20), "taikos": canal(P, 0.0, "tambor", hueco=(50, 8000), sala=-12), "timbales": canal(P, -2.0, "tambor", hueco=(55, 4500), sala=-10), "aros": canal(P, -6.5, "madera", hueco=(600, 13000)), "platos cerrados": canal(P, -9.0, "agudos", hueco=(3500, 14000)), "latido": canal(P, -6.0, None, hueco=(34, 1200), ancho=0.0, sala=-18), "platos": canal(P, -4.5, "platos", hueco=(700, 14000)),
        "tributo": canal(C, 0.0, None, hueco=(65, 6000), eq=((450, -2.0, 0.8), (1800, 2.0, 0.8)), ancho=0.6, sala=-20, bombeo=0.2, cede=4), "cuernos graves": canal(C, -1.0, "cuerno", hueco=(75, 5500), cede=3), "toses": canal(C, -2.0, None, hueco=(150, 9000), sala=-10, cede=2, pico=15), "gritos": canal(C, -3.0, "coro", hueco=(150, 8500), sala=-11, cede=2, pico=15), "llegadas": canal(C, 0.0, "llegadas"),
        "torrente": canal(A, -9.0, None, hueco=(50, 6500), ancho=1.3, sala=-20, cede=4), "castillo": canal(A, -10.0, None, hueco=(45, 6000), ancho=1.3, sala=-14, cede=4), "lejos": canal(A, -5.0, None, hueco=(60, 8000), sala=-4, cede=2),
    },
    cortes={("El trono de carne", 7): "############....", ("Soy la evolución", 3): "##############..", ("Soy la evolución", 7): "############....", ("La tos", 0): "############....", ("La tos", 2): "############....", ("El rey", 7): "############....", ("Todo lo alimenta", 7): "###.###.####...."},
    espacio=Espacio(salas={A: (4.4, 4500), R: (3.8, 6000), M: (3.2, 7000), B: (0.4, 1500), P: (1.8, 7500), C: (1.9, 6500)}, resonancias=((146, 0.7, 2), (293, 0.5, 2)), eco=3, bombeo=0.07, antes=0.026),
)
