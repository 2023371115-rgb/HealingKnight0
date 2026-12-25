"""
TALLER DE JEFES: el lenguaje de las fichas, escrito más corto, para las canciones de los jefes de cada nivel.

No compone nada: la melodía, los acordes, el bajo y los ritmos de cada jefe están escritos compás por compás en su ficha. Aquí está lo
que se repetía al escribirlas: cómo se toca cada instrumento, dónde se sienta en la mesa, qué cosas pasan de fondo y cómo se llega a
una sección. Las fichas usan estos atajos:
  - partitura():  {sección: "compás | compás | …"}
  - grados():     un bajo sobre los acordes, una letra por paso: R raíz, 5ª = V, 3ª = T, 4ª = C, 7ª = S, 6ª = X, 2ª = F, 2ª menor = D,
                  octava arriba = O, quinta de abajo = L, quinta de arriba = W; minúscula = sin acento; - sigue; . calla; ^ resbala
  - bateria():    {pieza: {sección: "1010 3010 …"}}: un compás por palabra, un tiempo por letra (CELDAS, o CELDAS3 en 12/8), o el
                  compás entero escrito con X x o .
  - mesa():       un canal por renglón: capa, nombre, nivel, puesto y lo que cambie
"""
import re

import instrumentos_circulatorio as ic
import instrumentos_digestivo as id_
import instrumentos_final as fi
import instrumentos_jefes as ij
import instrumentos_mundos as im
import instrumentos_nervioso as iv
import instrumentos_respiratorio as ir
import voces_mundos as vm
from compositor_v7 import A, B, C, M, P, R, canto, sint_reese
from forma_mundos import Acordes, Frase, Golpes, Linea, Mundo, Textura, Voz, corto, fijo, relativa
from generar_musica_adaptativa import bombo, caja, palmada, rhodes, tom, vapor
from mesa_mundos import Canal
from taller import CELDAS, PUESTOS, hondo, llega, sucesos

CAPA = {"A": A, "R": R, "M": M, "B": B, "P": P, "C": C}


# ================================================================ escribir

def partitura(d):
    """{sección: "compás | compás | …"} -> {sección: (compás, …)}."""
    return {k: tuple(x.strip() for x in v.split("|")) if isinstance(v, str) else v for k, v in d.items()}


GRADOS = {"R": "R!", "r": "R", "O": "R+12!", "o": "R+12", "N": "R-12!", "n": "R-12", "V": "5!", "v": "5", "W": "5+12!", "w": "5+12", "L": "5-12!", "l": "5-12", "T": "3!", "t": "3",
          "Q": "3+12!", "q": "3+12", "C": "4!", "c": "4", "S": "7!", "s": "7", "X": "6!", "x": "6", "F": "2!", "f": "2", "D": "b2!", "d": "b2", "B": "b6!", "b": "b6", ".": "r", "-": "-"}


def _grados(palabra):
    toks = []
    for ch in palabra:
        if ch == "^":
            toks[-1] += "^"
        else:
            toks.append(GRADOS[ch])
    return " ".join(toks)


def grados(d):
    """{sección: "R..r.v.t R...…"} -> los patrones que lee relativa(). Una palabra por compás; un punto solo es un compás callado."""
    return {k: tuple("" if w == "." else _grados(w) for w in v.split()) for k, v in d.items()}


CELDAS3 = {   # un tiempo de 12/8 (tres corcheas) por letra
    "0": "...", "1": "X..", "2": "X.x", "3": "Xx.", "4": "..x", "5": ".x.", "6": "x..", "7": "xxx", "8": "x.x", "9": "..X", "a": ".xx", "b": "xx.", "c": "Xxx", "d": "..o", "e": ".oo", "f": "ooo", "g": "o..",
    "h": "X.X", "i": "XXX", "j": "X.o", "k": "x.o", "l": "o.o", "m": ".X.", "n": ".XX", "o": "Xoo", "p": "xoo", "q": "Xo.", "r": "XX.", "s": "o.x"}


def ritmo(texto, doce=False):
    """'1010 3019' o 'X.....x.X.......': un compás por palabra."""
    t = CELDAS3 if doce else CELDAS
    return tuple("" if w == "." else "".join(t[x] for x in w) if len(w) == 4 else w for w in texto.split())


# ================================================================ percusión: cómo suena y dónde se sienta cada pieza

PIEZAS = {   # canal: (instrumento, sonido, lo demás de Golpes, (capa, nivel, puesto, cambios))
    # Digestivo
    "barril": ("tambor hueco", lambda v, k: corto(im.tambor_hueco(33, v, k % 4), 0.34), dict(bombo=True), (P, 1.5, "bombo", dict(hueco=(32, 5000)))),
    "chatarra": ("chatarra", lambda v, k: im.chatarra(v, k % 5), {}, (P, -0.5, "caja", dict(hueco=(160, 9500)))),
    "tubos": ("tubo", lambda m, v, k: im.tubo_hueco(m, v, k % 3), dict(tonos=("R", "R", "5", "R", "R+12", "5"), lo=43, zigzag=0.45), (P, -4.5, None, dict(hueco=(120, 5000), sala=-15, cede=3))),
    "cadena": ("cadena", lambda v, k: im.cadena(v, k % 6, 0.10), {}, (P, -9.0, "agudos", dict(hueco=(3500, 14000)))),
    "quijada": ("quijada", lambda v, k: id_.quijada(v, k % 5, 0.42), {}, (P, -4.0, "madera", dict(hueco=(260, 8500)))),
    "rocas": ("roca", lambda v, k: id_.roca(v, k % 5), {}, (P, -3.0, "tambor", dict(hueco=(80, 9000), sala=-12))),
    "muelas": ("muela", lambda v, k: id_.muela(v, k % 4), {}, (C, -0.5, "hondo", {})),
    "portón": ("portón", lambda v, k: id_.porton(v, k % 4), dict(bombo=True), (P, 1.5, "bombo", dict(hueco=(32, 5000), sala=-26))),
    "colmillos": ("colmillos", lambda v, k: id_.colmillo(v, k % 4, k % 2 == 1), dict(zigzag=0.3), (P, -5.0, None, dict(hueco=(650, 15000), eq=((6500, 3.0, 0.7),), sala=-15, cede=2, pico=16))),
    "engranes": ("engranaje", lambda v, k: id_.tic(v, k % 6), dict(zigzag=0.2), (P, -9.0, "agudos", dict(hueco=(1500, 14500)))),
    "reja": ("reja", lambda v, k: id_.reja(v, k % 5, 0.55), dict(zigzag=0.2), (P, -5.0, "metal", dict(hueco=(180, 14500)))),
    "resorte": ("resorte", lambda v, k: id_.resorte(v, k % 4, 57 + 5 * (k % 3)), dict(zigzag=0.35), (P, -7.0, None, dict(hueco=(170, 6000), sala=-14, cede=3))),
    "tronco": ("tronco", lambda m, v, k: id_.tronco(m, v, k % 3), dict(tonos=("R",), lo=33, bombo=True), (P, 1.5, "bombo", dict(hueco=(34, 4500), sala=-24))),
    "manos": ("tambor de corteza", lambda v, k: id_.corteza(v, k % 5, "abierto" if v > 0.6 else "seco"), dict(zigzag=0.12, humano=4.0), (P, -1.5, None, dict(hueco=(150, 11000), eq=((240, 1.0, 1.0), (3200, 3.0, 0.7)), sala=-17, cede=3, pico=15))),
    "corteza": ("tambor de corteza", lambda v, k: id_.corteza(v, k % 5, "grave"), dict(zigzag=0.2), (P, -1.0, "tambor", dict(hueco=(55, 3500)))),
    "semillas": ("semillas", lambda v, k: id_.semillas(v, k % 7), {}, (P, -8.5, "agudos", dict(hueco=(3200, 15500)))),
    "palos": ("palos", lambda v, k: id_.palo(v, k % 3, 91 + 3 * (k % 2)), {}, (P, -7.0, "madera", dict(hueco=(900, 12000)))),
    "cueva": ("tambor de cueva", lambda v, k: id_.tambor_cueva(29, v, k % 4), dict(bombo=True), (P, 1.5, None, dict(hueco=(30, 4200), eq=((50, 1.5, 1.0), (280, -2.5, 0.9)), ancho=0.0, sala=-17, pico=15))),
    "lodo": ("lodo", lambda v, k: id_.lodo(v, k % 7), dict(zigzag=0.35, humano=5.0), (P, -5.0, None, dict(hueco=(110, 6500), eq=((380, 2.0, 0.8),), sala=-14, cede=4))),
    "cascarón": ("cascarón", lambda v, k: id_.huevo(v, k % 6), dict(zigzag=0.2), (P, -3.0, None, dict(hueco=(170, 13000), eq=((3500, 2.0, 0.7),), sala=-12, cede=3, pico=15))),
    "gong": ("gong", lambda v, k: id_.gong(36, v, k % 3, 4.0), {}, (P, -2.0, None, dict(hueco=(75, 11000), eq=((2400, 3.0, 0.7),), sala=-12, cede=4))),
    "lámina": ("lámina", lambda v, k: im.lamina(v, k % 5, 1.6), dict(zigzag=0.2), (P, -5.0, "metal", dict(hueco=(120, 9000), sala=-11))),
    "cascabel": ("cascabel", lambda v, k: id_.cascabel(0.34, v, k % 5, 34, 52), dict(zigzag=0.4), (P, -8.0, "agudos", dict(hueco=(1700, 13000)))),
    # bombos y cajas
    "martillo": ("bombo", fijo(corto(bombo("industrial"), 0.22)), dict(bombo=True), (P, 0.0, "bombo", dict(hueco=(40, 7000)))),
    "bombo": ("bombo", lambda v, k: im.bombo_banda(v, k % 4), dict(bombo=True), (P, 1.0, "bombo", dict(hueco=(36, 8000)))),
    "bombo_seco": ("bombo", fijo(bombo("psy")), dict(bombo=True), (P, 1.5, "bombo", dict(hueco=(34, 7500)))),
    "bombo_redondo": ("bombo", fijo(bombo("trance")), dict(bombo=True), (P, 1.0, "bombo", {})),
    "bombo_roto": ("bombo", fijo(bombo("dnb")), dict(bombo=True), (P, 0.5, "bombo", dict(hueco=(34, 5500)))),
    "bombo_marcha": ("bombo de marcha", lambda v, k: ir.bombo_marcha(v, k % 4), dict(bombo=True), (P, 1.0, "bombo", dict(hueco=(32, 3500), sala=-20))),
    "caja": ("caja", lambda v, k: im.caja_banda(v, k % 5), {}, (P, 0.0, "caja", dict(sala=-16))),
    "caja_rota": ("caja", lambda v, k: caja("dnb", k % 4) * v, {}, (P, -2.0, "caja", {})),
    "caja_dura": ("caja", lambda v, k: caja("industrial", k % 4) * v, {}, (P, -1.0, "caja", {})),
    "caja_militar": ("caja militar", lambda v, k: ir.caja_militar(v, k % 6), {}, (P, -2.5, "caja", dict(hueco=(200, 8500), sala=-15))),
    "toms": ("tom", lambda v, k: tom((0, 3, 7, -4, 5)[k % 5]) * v, dict(zigzag=0.35, humano=3.0), (P, -2.5, "tambor", dict(hueco=(70, 8000)))),
    "palmas": ("palmas", lambda v, k: palmada(k % 4) * v, dict(humano=6.0), (P, -5.0, "madera", dict(hueco=(500, 11000), sala=-12))),
    "charles": ("platillo", lambda v, k: im.plato_banda("abierto" if k % 7 == 6 else "cerrado", v, k % 4), {}, (P, -8.5, "agudos", dict(hueco=(3500, 14000), pan=0.2))),
    "ride": ("platillo", lambda v, k: im.plato_banda("ride", v, k % 4), {}, (P, -8.5, "agudos", dict(hueco=(2200, 14000), pan=-0.3))),
    "platos": ("platillo", lambda v, k: im.plato_banda("golpe", v, k % 4), {}, (P, -4.5, "platos", dict(hueco=(900, 14500)))),
    "platos_mano": ("platos de mano", lambda v, k: ir.platos_mano(v, k % 4, 1.8), {}, (P, -4.0, "platos", dict(hueco=(450, 12500)))),
    "agarrado": ("platillo", lambda v, k: ir.plato_ahogado(v, k % 4), {}, (P, -7.0, "platos", dict(hueco=(900, 11500)))),
    # Respiratorio
    "tos": ("tos", lambda v, k: ir.tos(v, k % 6), dict(humano=2.0), (P, -0.5, "caja", dict(hueco=(180, 10000), eq=((560, 1.5, 0.9), (2500, 1.5, 0.8))))),
    "bocanadas": ("bocanada", lambda v, k: im.golpe_aire(v, k % 5), dict(zigzag=0.3), (P, -4.0, "caja", dict(hueco=(300, 11000)))),
    "válvulas": ("válvula", lambda v, k: im.valvula(v, k), dict(zigzag=0.5), (P, -8.5, "metal", dict(hueco=(900, 13000), sala=-20))),
    "timbales": ("timbal", lambda n, v, k: ir.timbal(n, v, k % 4, 1.0), dict(tonos=("R", "5", "R", "R", "5"), lo=36, humano=3.0), (P, -2.5, "tambor", dict(hueco=(55, 3500), sala=-13))),
    "palmada_húmeda": ("palmada húmeda", lambda v, k: ir.palmada_humeda(v, k % 5), dict(zigzag=0.12, humano=3.0), (P, -4.0, "caja", dict(hueco=(180, 8500)))),
    "caja_china": ("caja china", lambda v, k: id_.palo(v, k % 4, (84, 79, 88, 84, 76)[k % 5]), dict(zigzag=0.15), (P, -8.0, "madera", {})),
    "gotas": ("gota espesa", lambda v, k: ir.goteo_moco(v, k % 6, (62, 66, 57, 69, 64, 54, 61)[k % 7]), dict(zigzag=0.45), (P, -8.0, None, dict(hueco=(180, 7000), sala=-14, cede=3))),
    "estornudos": ("estornudo", lambda v, k: ir.estornudo(v, k % 4), {}, (P, -3.0, None, dict(hueco=(160, 12000), sala=-12, cede=2, pico=15))),
    "armadura": ("armadura", lambda v, k: ir.armadura(v, k % 6), dict(zigzag=0.2), (P, -8.5, "metal", dict(hueco=(900, 9500)))),
    "cascos": ("casco", lambda v, k: ir.casco(v, k), dict(zigzag=0.3), (P, -4.5, "madera", dict(hueco=(150, 6000), sala=-18))),
    "yunque_fino": ("yunque", lambda v, k: im.yunque((76, 81, 76, 79)[k % 4], v, k % 3, 0.6), {}, (P, -5.0, "metal", dict(sala=-13))),
    # Nervioso
    "fallos": ("glitch", lambda v, k: im.glitch(v, k % 6, 0.09), dict(zigzag=0.7), (P, -6.5, None, dict(hueco=(600, 9500), sala=-18, eco=-18))),
    "descargas": ("descarga", lambda v, k: im.descarga(v, k % 5, 0.32), dict(zigzag=0.5), (P, -5.0, None, dict(hueco=(300, 11000), sala=-16, cede=3))),
    "mordiscos": ("mordisco", lambda v, k: iv.mordisco(v, k % 5), dict(zigzag=0.4), (P, -2.0, None, dict(hueco=(90, 9000), eq=((400, -1.5, 0.8), (2400, 2.0, 0.8)), sala=-16, cede=3, pico=15))),
    "escobillas": ("escobillas", lambda v, k: iv.escobilla(v, k % 6, 0.22 if v > 0.8 else 0.0), {}, (P, -4.0, "agudos", dict(hueco=(900, 13000), sala=-15))),
    "chasquidos": ("chasquidos", lambda v, k: iv.chasquido(v, k % 4), {}, (P, -4.0, "madera", dict(hueco=(600, 12000), sala=-9))),
    "reloj": ("reloj", lambda v, k: iv.reloj(v, k % 2), {}, (P, -6.0, "madera", dict(hueco=(500, 11000), sala=-10))),
    # Circulatorio
    "taiko": ("taiko", lambda v, k: ic.taiko(31, v, k % 6), dict(bombo=True), (P, 1.0, "bombo", dict(hueco=(34, 5000), sala=-16))),
    "taikos": ("taiko", lambda v, k: ic.taiko((36, 41, 38)[k % 3], v, k % 6), dict(zigzag=0.4, humano=4.0), (P, 0.0, "tambor", dict(hueco=(60, 8000), sala=-14))),
    "parches": ("tambor", lambda v, k: ic.taiko((50, 55, 53)[k % 3], v * 0.92, k % 6), dict(zigzag=0.5, humano=5.0), (P, -4.0, "tambor", dict(hueco=(120, 9500)))),
    "aros": ("aro", lambda v, k: ic.aro(v, k % 8), dict(zigzag=0.2), (P, -6.0, "madera", dict(hueco=(600, 13000)))),
    "huesos": ("huesos", lambda v, k: ic.huesos(v, k % 8), dict(zigzag=0.35, humano=5.0), (P, -5.5, "madera", dict(hueco=(600, 13000)))),
    "sonajero": ("sonajero", lambda v, k: ic.sonajero(v, k % 8), dict(humano=4.0), (P, -8.5, "agudos", dict(hueco=(2000, 14500), sala=-18))),
    "pilón": ("martillo pilón", lambda v, k: ic.martillo_pilon(v, k % 6), dict(bombo=True), (P, -1.0, None, dict(hueco=(38, 9000), eq=((280, -2.0, 0.8),), ancho=0.4, sala=-14, cede=2, pico=15))),
    "ritual": ("tambor ritual", lambda v, k: ic.tambor_ritual((31, 34)[k % 2], v, k % 6), dict(zigzag=0.12, humano=5.0), (P, 0.0, "tambor", dict(hueco=(40, 5000)))),
    "latido": ("latido", lambda v, k: ic.latido(v, 0 if v > 0.8 else 1), {}, (P, 0.0, "hondo", dict(hueco=(34, 1500)))),
    "maquinaria": ("maquinaria", lambda v, k: ic.maquinaria(v, k % 8), dict(zigzag=0.25), (P, -5.0, "metal", {})),
    "émbolos": ("embolo", lambda v, k: ic.embolo(v, k % 6), dict(zigzag=0.4), (P, -2.0, None, dict(hueco=(60, 7000), sala=-14, pico=15))),
    "plaquetas": ("plaquetas", lambda v, k: ic.plaquetas(v, k % 12), dict(zigzag=0.6), (P, -7.0, None, dict(hueco=(500, 11000), sala=-14))),
    "alas": ("aletazo", lambda v, k: ic.aletazo(v, k % 6, 0.45), dict(zigzag=0.15), (P, -4.0, None, dict(hueco=(90, 7000), sala=-14, cede=3, pico=15))),
    "gritos": ("herreros", lambda v, k: ic.herreros((43, 43, 38, 46)[k % 4], 0.22, v, ("o", "a")[k % 2], k % 3), dict(humano=3.0), (C, -2.5, "coro", dict(hueco=(150, 8500), sala=-11, cede=2, pico=15))),
    "vapor": ("vapor", lambda v, k: vapor(0.22, k % 4) * v, dict(zigzag=0.4), (P, -9.0, None, dict(hueco=(1500, 12000), sala=-16))),
    "agua": ("tambor de agua", lambda v, k: im.tambor_agua((52, 57, 48, 55)[k % 4], v, k % 4), dict(zigzag=0.3), (P, -2.5, "tambor", dict(hueco=(110, 7000)))),
    "sumergido": ("golpe sumergido", lambda v, k: im.golpe_sumergido(v, k % 4, 31), dict(bombo=True), (P, 1.0, "bombo", dict(hueco=(32, 4200), sala=-20))),
    "cristales": ("cristal", lambda v, k: ij.cristal(v, k % 6), dict(zigzag=0.5), (P, -5.0, None, dict(hueco=(1200, 13500), sala=-10, eco=-18, pico=15))),
    "cincel": ("yunque", lambda v, k: im.yunque((93, 90, 97, 86)[k % 4], v, k % 3, 0.35), dict(zigzag=0.25), (P, -7.0, "metal", dict(hueco=(900, 13000), sala=-15))),
    "goteras": ("gota", lambda v, k: im.gota((84, 88, 79, 91, 86)[k % 5], v, k % 5), dict(zigzag=0.6), (P, -9.0, None, dict(hueco=(900, 12000), sala=-8, eco=-14))),
}


def bateria(piezas, doce=False, **cambia):
    """{pieza: {sección o (sección, compás): "1010 …"}} -> las partes de percusión. Una pieza puede ir a otro canal: "chatarra:lejos"."""
    sale = []
    for quien, donde in piezas.items():
        pieza, _, canal = quien.partition(":")
        nombre, sonido, mas, _ = PIEZAS[pieza]
        sale.append(Golpes((canal or pieza).replace("_", " "), nombre, sonido, {k: ritmo(v, doce) if isinstance(v, str) else v for k, v in donde.items()}, **{**mas, **cambia.get(pieza, {})}))
    return tuple(sale)


# ================================================================ instrumentos: cómo se tocan y hasta dónde llegan

SOPLAN = {"silbido": (0.80, 1), "ocarina": (0.82, 1), "zampona": (0.88, 2), "serpenton": (0.90, 2), "trompeta": (0.90, 2), "sordina": (0.88, 1), "moco": (0.86, 1), "baboso": (0.88, 2), "fagot": (0.86, 1), "flautin": (0.82, 1),
          "trombon": (0.92, 3), "tuba": (0.90, 1), "pifano": (0.84, 2), "trompa": (0.90, 3), "clarinete": (0.84, 1), "flauta": (0.76, 2), "cuerno": (0.88, 2), "chirimia": (0.88, 2), "hueso": (0.88, 1), "chelo": (0.90, 1)}
NOMBRES = {"zampona": "zampoña", "serpenton": "serpentón", "sordina": "trompeta con émbolo", "moco": "clarinete resbaloso", "baboso": "trombón baboso", "flautin": "flautín", "trombon": "trombón", "pifano": "pífano",
           "chirimia": "chirimía", "hueso": "flauta de hueso", "chelo": "violonchelo"}
TOCAN = {   # nombre: cómo se toca cada nota (nt trae midi, i, voz, seccion…)
    "órgano de tubos": lambda nt, d, v: vm.tubo_soplado(nt.midi, d, v, nt.i % 3),
    "yunque": lambda nt, d, v: im.yunque(nt.midi, v, nt.i % 3, 1.1),
    "tubo": lambda nt, d, v: im.tubo_hueco(nt.midi, v, nt.i % 3),
    "tubo de barro": lambda nt, d, v: id_.trompa_barro(nt.midi, d, v, nt.i % 3, 0.2, 1.4, 2.0),
    "dron de hierro": lambda nt, d, v: im.dron_metal(nt.midi, d, v, 0.9, 0.85, nt.i % 4),
    "arpa de boca": lambda nt, d, v: id_.guimbarda(nt.midi, d, v, *((2.0, 0.9), (0.6, 1.9), (1.3, 2.0))[nt.i % 3], nt.i % 5),
    "xilófono de dientes": lambda nt, d, v: id_.diente(nt.midi, v, nt.i % 4),
    "clavecín": lambda nt, d, v: id_.clavecin(nt.midi, d, v, nt.i % 2),
    "organillo": lambda nt, d, v: id_.organillo(nt.midi, d, v, nt.i % 3),
    "cuerda tensa": lambda nt, d, v: id_.cuerda_tensa(nt.midi, d, v, nt.i % 3),
    "pizzicato": lambda nt, d, v: id_.pizzicato(nt.midi, v, nt.i % 3),
    "marimba": lambda nt, d, v: id_.marimba(nt.midi, v, nt.i % 3),
    "kalimba": lambda nt, d, v: id_.kalimba(nt.midi, v, nt.i % 3),
    "arpa": lambda nt, d, v: id_.arpa(nt.midi, d + 0.4, v, nt.i % 2),
    "litófono": lambda nt, d, v: id_.piedra(nt.midi, v, nt.i % 4),
    "colchón de caverna": lambda nt, d, v: id_.pad_caverna(nt.midi, d, v, nt.i % 4),
    "copo": lambda nt, d, v: ir.copo(nt.midi, v, nt.i % 5),
    "cuerdas": lambda nt, d, v: ir.cuerdas(nt.midi, d, v, nt.i % 3, 0.08, 0.2, 1.1),
    "cuerdas largas": lambda nt, d, v: ir.cuerdas(nt.midi, d, v, nt.i % 3, 0.28, 0.32, 0.9),
    "contrabajos": lambda nt, d, v: ir.cuerdas(nt.midi, d, v, nt.i % 3, 0.04, 0.1, 0.8),
    "cuerdas cortas": lambda nt, d, v: ir.spiccato(nt.midi, v, nt.i % 4, max(0.1, min(d, 0.26))),
    "tuba": lambda nt, d, v: im.tuba(nt.midi, d, v),
    "clarinetes": lambda nt, d, v: im.clarinete(nt.midi, d, v),
    "trombones": lambda nt, d, v: im.trombon(nt.midi, d, v, 2),
    "trompetas": lambda nt, d, v: im.trompeta(nt.midi, d, v, 2),
    "bajo que rueda": lambda nt, d, v: ir.bajo_rodante(nt.midi, max(d, 0.1), v, 0.65),
    "coro": lambda nt, d, v: canto(nt.midi, d, "a", 3, 0.08) * v,
    "arpegiador": lambda nt, d, v: iv.arpegiador(nt.midi, d, v, 0.6, nt.i % 3),
    "órgano mágico": lambda nt, d, v: iv.organo_magico(nt.midi, d, v, nt.i % 2, 0.6),
    "coro digital": lambda nt, d, v: iv.coro_digital(nt.midi, d, v, "o", nt.i % 3, 0.1, "a"),
    "armónicos de guitarra": lambda nt, d, v: iv.armonico(nt.midi, round(d + 0.15, 3), v, nt.i % 3),
    "guitarra limpia": lambda nt, d, v: im.guitarra_limpia(nt.midi, round(d + 0.2, 3), v),
    "pulso digital": lambda nt, d, v: im.pulso_digital(nt.midi, max(0.06, d), v),
    "caja de música": lambda nt, d, v: iv.caja_musica(nt.midi, v, nt.i % 5, 0.4),
    "voz etérea": lambda nt, d, v: iv.voz_eterea(nt.midi, d, v, "u", "a", nt.i % 3),
    "guitarra al revés": lambda nt, d, v: iv.guitarra_al_reves(nt.midi, d, v),
    "guitarra con trémolo": lambda nt, d, v: iv.guitarra_tremolo(nt.midi, round(d + 0.12, 3), v),
    "pupila": lambda nt, d, v: iv.pupila(nt.midi, d, v, nt.i % 3, 1.0),
    "contrabajo": lambda nt, d, v: iv.contrabajo(nt.midi, max(d, 0.25), v, nt.i % 4),
    "guitarra de surf": lambda nt, d, v: iv.surf(nt.midi, d, v, nt.i % 3),
    "piano eléctrico": lambda nt, d, v: rhodes(nt.midi, round(min(d, 1.6), 2)) * v,
    "coro ritual": lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "o", nt.i % 3, 0.07, "a"),
    "coro que gruñe": lambda nt, d, v: ic.coro_ritual(nt.midi, d, v, "a", nt.i % 3, 0.05, None, 0.6, 5),
    "garganta": lambda nt, d, v: ic.garganta(nt.midi, d, v, nt.i % 4, ((6, 8), (8, 9, 8), (9, 6), (5, 6, 8))[nt.i % 4]),
    "guembri": lambda nt, d, v: ic.guembri(nt.midi, max(d, 0.16), v, nt.i % 4),
    "campana de bronce": lambda nt, d, v: ic.campana_bronce(nt.midi, v, nt.i % 4, 3.6),
    "yunque gigante": lambda nt, d, v: ic.yunque_gigante(nt.midi, v, nt.i % 4, 1.5),
    "herreros": lambda nt, d, v: ic.herreros(nt.midi, max(d, 0.2), v, "a" if v > 0.95 else "o", nt.i % 3),
    "bajo de fuelle": lambda nt, d, v: ic.bajo_fuelle(nt.midi, d, v, nt.i % 3, 0.6),
    "armonio de fuelle": lambda nt, d, v: ic.bajo_fuelle(nt.midi, d, v, nt.i % 4, 0.35),
    "hilo de fibrina": lambda nt, d, v: ic.fibrina(nt.midi, d, v, nt.i % 4),
    "rugido": lambda nt, d, v: ic.rugido(d, v, nt.i % 4, nt.midi),
    "órgano del castillo": lambda nt, d, v: fi.organo_castillo(nt.midi, d, v, nt.i % 2, 0.7),
    "metal al revés": lambda nt, d, v: fi.metal_al_reves(nt.midi, d, v, nt.i % 3),
    "piano de juguete": lambda nt, d, v: fi.piano_juguete(nt.midi, v, nt.i % 4, 0.0),
    "campana de vidrio": lambda nt, d, v: im.campana_vidrio(nt.midi, round(min(d + 0.8, 2.6), 2), v),
    "copas frotadas": lambda nt, d, v: vm.vidrio_frotado(nt.midi, d, v),
    "pad de agua": lambda nt, d, v: im.pad_liquido(nt.midi, d, v, nt.i % 4),
    # propios de los jefes
    "jarana": lambda nt, d, v: ij.jarana(nt.midi, d, v, getattr(nt, "voz", 0), nt.i % 5),
    "enjambre": lambda nt, d, v: ij.enjambre(nt.midi, d, v, nt.i % 3),
    "bandoneón": lambda nt, d, v: ij.bandoneon(nt.midi, d, v, nt.i % 3),
    "sirena de nave": lambda nt, d, v: ij.nave(nt.midi, d, v, nt.i % 3),
}
REGISTRO = {   # instrumento: (nota más grave, nota más aguda) en que suena a lo que es
    "ácido": (36, 92), "bajo ácido": (28, 66), "voz de serpiente": (40, 84), "órgano de tubos": (43, 79), "yunque": (55, 92), "tubo": (38, 78), "dron de hierro": (36, 77), "tubo de barro": (31, 55), "rugido": (22, 58), "arpa de boca": (31, 57),
    "xilófono de dientes": (62, 96), "clavecín": (41, 91), "silbido": (69, 93), "organillo": (48, 86), "cuerda tensa": (31, 64), "pizzicato": (45, 82), "ocarina": (67, 91), "marimba": (45, 96), "kalimba": (57, 98), "zampoña": (67, 91), "arpa": (43, 93),
    "flauta": (58, 98), "sub": (22, 57), "colchón de caverna": (40, 64), "serpentón": (41, 76), "litófono": (52, 96), "bajo de barro": (28, 57), "trompeta con émbolo": (54, 90), "clarinete resbaloso": (48, 96), "trombón baboso": (36, 74), "fagot": (34, 74),
    "flautín": (62, 102), "trompeta": (50, 90), "trompetas": (50, 90), "tuba": (26, 58), "bajo de moco": (26, 60), "clarinetes": (46, 96), "clarinete": (48, 96), "copo": (67, 105), "cuerdas cortas": (40, 96), "contrabajos": (26, 60), "trombones": (36, 74), "trombón": (36, 76),
    "pífano": (62, 98), "trompa": (38, 82), "cuerdas": (40, 100), "cuerdas largas": (40, 96), "bajo que rueda": (24, 64), "coro": (43, 82), "arpegiador": (45, 101), "órgano mágico": (43, 96), "coro digital": (43, 92), "armónicos de guitarra": (52, 98),
    "guitarra distorsionada": (40, 94), "guitarra apagada": (33, 68), "bajo eléctrico": (24, 62), "neuro": (24, 72), "guitarra limpia": (40, 92), "pulso digital": (55, 105), "caja de música": (55, 106), "voz etérea": (55, 96), "guitarra al revés": (45, 90),
    "guitarra con trémolo": (38, 78), "pupila": (45, 90), "theremin": (52, 96), "contrabajo": (26, 60), "guitarra de surf": (45, 94), "piano eléctrico": (40, 86), "flauta de hueso": (58, 97), "coro ritual": (36, 86), "coro que gruñe": (36, 76),
    "garganta": (29, 74), "cuerno": (33, 86), "guembri": (26, 70), "campana de bronce": (46, 78), "yunque gigante": (43, 95), "herreros": (36, 78), "bajo de fuelle": (24, 78), "armonio de fuelle": (40, 82), "chirimía": (60, 94), "hilo de fibrina": (50, 98),
    "trombo": (31, 84), "violonchelo": (40, 88), "órgano del castillo": (41, 96), "metal al revés": (41, 92), "piano de juguete": (48, 102), "campana de vidrio": (55, 100), "copas frotadas": (52, 96), "pad de agua": (43, 80),
    "jarana": (43, 88), "enjambre": (40, 96), "bandoneón": (40, 92), "sirena de nave": (28, 76), "supersierra": (45, 96), "tronco": (28, 60), "timbal": (28, 62), "ácido enfermo": (36, 92),
}


def voz(canal, instrumento, notas, **k):
    """Un instrumento de TOCAN o de los que soplan una frase entera (por su nombre en SOPLAN)."""
    if instrumento in SOPLAN:
        vel, n = SOPLAN[instrumento]
        mas = {x: k.pop(x) for x in ("suelta", "humano", "lengua", "crece") if x in k}
        if "puerta" in k:
            mas["suelta"] = k.pop("puerta")
        return Frase(canal, NOMBRES.get(instrumento, instrumento), vm.viento(instrumento, k.pop("vel", vel), k.pop("jugadores", n), **mas), notas, **k)
    return Voz(canal, instrumento, TOCAN[instrumento], notas, **{"vel": 0.84, **k})


def acordes(canal, instrumento, figuras, entre, n=3, **k):
    """El acorde repartido en voces, con un instrumento de TOCAN."""
    return Acordes(canal, instrumento, k.pop("toca", TOCAN[instrumento]), figuras, entre=entre, n=n, **k)


def linea(canal, instrumento, notas, curva=None, otro=0.4, **k):
    """Una voz continua, que resbala de nota en nota. curva: cuánto abre en cada sección."""
    p = {x: k.pop(x) for x in tuple(k) if x not in ("g", "puerta", "pan", "tema")}
    hace = {"ácido": lambda c: im.sint_corrosivo(c.p, c.curva(curva or {}, otro), **{"abajo": 420.0, "arriba": 3800.0, "q": 5.5, "dist": 2.2, "caida": 0.17, "garganta": 0.38, "abajo_octava": 0.15, **p}),
            "bajo ácido": lambda c: im.sint_corrosivo(c.p, c.curva(curva or {}, otro), **{"abajo": 130.0, "arriba": 2300.0, "q": 8.0, "dist": 2.5, "caida": 0.11, "garganta": 0.32, **p}),
            "voz de serpiente": lambda c: id_.sint_serpiente(c.p, c.curva(curva or {}, otro), **p),
            "rugido": lambda c: im.sint_rugido(c.p, **p), "sub": lambda c: im.sint_sub_redondo, "bajo de moco": lambda c: ir.sint_moco(c.p, c.curva(curva or {}, otro), **p),
            "theremin": lambda c: iv.sint_theremin(c.p, p.get("brillo", 0.3)), "trombo": lambda c: ic.sint_trombo(**{"abajo": 130.0, "arriba": 1500.0, "dist": 3.4, **p}),
            "neuro": lambda c: sint_reese(c.p, *p.get("reese", (150.0, 1700.0, 2.4, 2.4, 5200))), "ácido enfermo": lambda c: fi.sint_acido_enfermo(c.p, c.curva(curva or {}, otro), **p)}[instrumento]
    return Linea(canal, instrumento, hace, notas, **{"puerta": 0.9, **k})


def guitarra(canal, notas, apagada=False, tema=False, **k):
    """La guitarra distorsionada: cantando, o con la palma sobre las cuerdas."""
    if apagada:
        return Frase(canal, "guitarra apagada", vm.guitarra(lambda nt: (0, 7, 12) if nt.acento else (0, 7), **{"gana": 22, "tomas": 2, "abre": 0.9, "puerta": 0.9, "pua": 2.0, "hueco": 4.0, "apagada": lambda nt: not nt.acento, **k}), notas, tema=tema)
    return Frase(canal, "guitarra distorsionada", vm.guitarra(**{"gana": 14, "vibra": 28.0, **k}), notas, tema=tema)


def bajo_banda(canal, notas, **k):
    """El bajo eléctrico con púa: una sola cuerda para toda la línea."""
    return Frase(canal, "bajo eléctrico", vm.bajo(**k), notas)


# ================================================================ la mesa, un canal por renglón

SITIOS = {   # lo que falta en PUESTOS: el sitio que ya les funcionó a estos instrumentos
    "ácido": dict(hueco=(300, 9500), eq=((950, 1.5, 0.8), (3300, 1.5, 1.0)), sala=-17, eco=-22), "serpiente": dict(hueco=(160, 7000), eq=((1300, 2.0, 0.9),), sala=-13, eco=-18), "tubos": dict(hueco=(150, 5500), eq=((420, 1.5, 0.9),), sala=-11),
    "yunque": dict(hueco=(150, 12000), sala=-11, eco=-20), "riff": dict(hueco=(75, 5200), eq=((130, 1.5, 0.9), (700, 1.5, 0.9), (2200, 2.0, 0.9)), sala=-19, cede=4), "rugido": dict(hueco=(90, 4500), sala=-17, cede=4),
    "hierro": dict(hueco=(170, 3600), eq=((900, -3.0, 0.8),), ancho=1.5, sala=-16, cede=5), "barro": dict(hueco=(110, 3400), ancho=0.6, sala=-14, cede=4), "organillo": dict(hueco=(220, 7500), eq=((900, 1.5, 0.9),), sala=-13, eco=-22),
    "clavecín": dict(hueco=(240, 14000), eq=((3200, 2.0, 0.8),), sala=-15), "madera": dict(hueco=(240, 12000), eq=((3000, 3.5, 0.7),), sala=-13, eco=-22), "xilófono": dict(hueco=(330, 14000), eq=((1200, 1.5, 0.9), (4500, 3.0, 0.7)), sala=-15, eco=-24),
    "arpa": dict(hueco=(200, 11000), eq=((2900, 3.0, 0.7),), sala=-12, eco=-20), "piedra": dict(hueco=(230, 12000), eq=((3000, 2.5, 0.7),), sala=-10, eco=-16), "serpentón": dict(hueco=(140, 7000), eq=((330, 1.5, 0.9), (1500, 3.0, 0.8)), sala=-11, eco=-20),
    "sordina": dict(hueco=(300, 11000), eq=((1300, 2.0, 0.9), (3000, 1.5, 0.9)), sala=-15, eco=-22), "flautín": dict(hueco=(500, 13500), eq=((2600, 1.5, 0.9),), sala=-13, eco=-22), "hielo": dict(hueco=(900, 13000), sala=-9),
    "chirimía": dict(hueco=(380, 11000), eq=((1100, -1.0, 0.9), (3000, 0.5, 0.9)), sala=-12, eco=-20), "fibrina": dict(hueco=(280, 10500), sala=-14, eco=-20), "trombo": dict(hueco=(110, 7000), eq=((400, -1.0, 0.8), (1800, 2.5, 0.8)), sala=-14),
    "órgano": dict(hueco=(160, 8000), eq=((1400, 1.5, 0.9),), sala=-10, eco=-24), "vidrio": dict(hueco=(300, 13000), eq=((2800, 1.5, 0.8),), sala=-9, eco=-16), "copas": dict(hueco=(240, 9000), sala=-8, eco=-18), "bandoneón": dict(hueco=(190, 8500), eq=((1100, 1.5, 0.9), (2800, 1.5, 0.9)), sala=-14),
    "jarana": dict(hueco=(260, 13000), eq=((3500, 2.0, 0.8),), ancho=1.4, sala=-16, cede=4), "enjambre": dict(hueco=(240, 9500), eq=((900, -1.5, 0.8), (3000, 1.5, 0.8)), ancho=1.3, sala=-14, eco=-18), "nave": dict(hueco=(60, 5000), eq=((1500, 2.0, 0.8),), ancho=0.8, sala=-13, cede=3),
    "guembri": dict(hueco=(44, 4800), eq=((85, 1.5, 0.9), (330, -2.0, 0.8), (1500, 2.0, 0.8)), ancho=0.0, sala=-24, bombeo=0.25, cede=4), "contrabajo": dict(hueco=(46, 4200), eq=((95, 1.5, 0.9), (350, -1.5, 0.8), (1700, 2.0, 0.8)), ancho=0.0, sala=-20, bombeo=0.2, cede=3),
    "eléctrico": dict(hueco=(60, 4200), eq=((110, 2.0, 0.9), (420, -2.5, 0.8), (1300, 1.0, 0.8)), ancho=0.0, sala=None, bombeo=0.4, cede=5), "púa": dict(hueco=(85, 5400), eq=((130, 1.5, 0.9), (500, -2.0, 0.8)), ancho=1.3, sala=-28, bombeo=0.25, cede=4),
    "campana": dict(hueco=(150, 9000), eq=((500, -1.5, 0.8),), sala=-7, cede=4, pico=15), "marcato": dict(hueco=(180, 8500), ancho=1.3, sala=-16, cede=4), "metales": dict(hueco=(110, 5200), eq=((1600, 2.0, 0.9),), ancho=1.3, sala=-16, cede=4),
    "voz": dict(hueco=(260, 9000), eq=((2400, 1.5, 0.9),), sala=-8, eco=-14), "textura": dict(hueco=(150, 8000), ancho=1.3, sala=-18, cede=4), "boca": dict(hueco=(110, 5000), sala=-18, cede=4), "juguete": dict(hueco=(320, 13000), eq=((3000, 1.5, 0.8),), sala=-13, eco=-20),
}


def _valor(x):
    if "/" in x:
        return tuple(tuple(float(y) for y in z.split("/")) for z in x.split(","))
    if re.fullmatch(r"\d+-\d+", x):
        return tuple(float(y) for y in x.split("-"))
    return None if x == "no" else float(x)


def mesa(texto, *partes):
    """Un renglón por canal: capa nombre nivel puesto [tema] [cruza] [pan=…] [eco=…] [hueco=300-9000] [eq=950/1.5/.8,3300/2/1]. Las piezas de
    percusión que no se nombran salen en su sitio de siempre."""
    sale = {}
    for r in texto.strip().splitlines():
        t = r.split()
        if not t:
            continue
        capa, nombre, nivel, puesto = t[:4]
        k = {**SITIOS.get(puesto, {}), **PUESTOS.get(puesto, {})} if puesto != "-" else {}
        if puesto in SITIOS:
            k = dict(SITIOS[puesto])
        for x in t[4:]:
            a, _, b = x.partition("=")
            k[a] = _valor(b) if b else True
        if k.get("tema"):
            k["cede"] = 0.0
        sale[nombre.replace("_", " ")] = Canal(CAPA[capa], float(nivel), **k)
    usados = {p.canal for p in partes if hasattr(p, "canal")}
    for pieza, (_, _, _, (capa, nivel, puesto, k)) in PIEZAS.items():
        nombre = pieza.replace("_", " ")
        if nombre in usados and nombre not in sale:
            sale[nombre] = Canal(capa, nivel, **{**(PUESTOS.get(puesto) or {}), **k})
    return sale


def sube_baja(m, **db):
    """La misma mesa con algunos canales más altos o más bajos: sube_baja(mesa, caja=-2)."""
    from dataclasses import replace
    return {n: replace(q, nivel=q.nivel + db.get(n.replace(" ", "_"), 0.0)) for n, q in m.items()}


# ================================================================ lo que pasa de fondo y cómo se llega a una sección

COSAS = {   # nombre: sonido número i
    "muela": lambda i: id_.muela(0.85, i % 4), "cadena": lambda i: im.cadena(0.75, i % 6, 1.3), "carraca": lambda i: id_.carraca(0.8, 0.8, 10, 30, i), "presion": lambda i: im.presion(0.9, 0.7, i), "reptar": lambda i: id_.reptar(2.6, 0.9, i),
    "cascabel": lambda i: id_.cascabel(1.6, 0.8, i), "lodo": lambda i: id_.lodo(0.9, i % 7), "burbujas": lambda i: im.burbujeo(1.3, 0.85, i), "reja": lambda i: id_.reja(0.75, i % 5, 1.0), "roca": lambda i: id_.roca(0.85, i % 8), "gota": lambda i: id_.gotera(0.8, i % 6),
    "pajaro": lambda i: id_.pajaro(0.8, i), "remo": lambda i: id_.remo(0.8, i % 6), "zambullida": lambda i: id_.zambullida(0.85, i), "siseo": lambda i: id_.siseo(1.4, 0.8, i), "cria": lambda i: id_.cria(0.7, i % 6), "colmillo": lambda i: id_.colmillo(0.85, i % 4, i % 2 == 1),
    "latigo": lambda i: id_.latigo(0.5, 0.85, i % 5), "resorte": lambda i: id_.resorte(0.8, i % 4, 57 + 3 * (i % 4)), "gong": lambda i: id_.gong(36, 0.7, i % 3, 4.0), "cruje": lambda i: id_.cruje(0.8, i % 7), "huevo": lambda i: id_.huevo(0.8, i % 6),
    "resoplido": lambda i: ir.resoplido(0.85, i % 6, 0.5), "aspira": lambda i: ir.aspira(1.1, 0.85, i % 4), "estornudo": lambda i: ir.estornudo(0.9, i % 4), "goteo": lambda i: ir.goteo_moco(0.85, i % 6, 54 + 4 * (i % 5)), "embolo": lambda i: ir.silbato_embolo(0.8, 0.75, 69, 90, i),
    "embolo_baja": lambda i: ir.silbato_embolo(0.9, 0.75, 88, 62, i), "tos": lambda i: ir.tos(0.9, i % 6), "ahogo": lambda i: ir.ahogo(1.3, 0.85, i % 4), "vela": lambda i: ir.vela(0.8, i % 4), "armadura": lambda i: ir.armadura(0.85, i % 6), "espada": lambda i: ir.espada(0.8, i % 3),
    "estandarte": lambda i: ir.estandarte(0.8, i % 4), "soplo": lambda i: im.soplo(1.4, i % 2 == 0, 0.8, i % 4), "aire": lambda i: im.golpe_aire(0.85, i % 5),
    "chispa": lambda i: im.descarga(0.85, i % 5, 0.6), "glitch": lambda i: im.glitch(0.85, i % 6, 0.2), "pagina": lambda i: iv.pagina(0.85, i % 6), "haz": lambda i: iv.haz(1.6, 0.75, -0.9 if i % 2 else 0.9, 0.9 if i % 2 else -0.9), "alarma": lambda i: iv.alarma(1.2, 0.8, 66, i % 3),
    "mordisco": lambda i: iv.mordisco(0.85, i % 5), "tictac": lambda i: iv.reloj(0.9, i % 2), "dedos": lambda i: iv.chasquido(0.85, i % 4), "runa": lambda i: iv.runa(0.85, i % 4, 64),
    "murmullo": lambda i: ic.murmullo(1.8, 0.8, i % 5), "tierra": lambda i: ic.tierra(0.85, i % 5), "hueso": lambda i: ic.huesos(0.85, i % 8), "fuelle": lambda i: ic.fuelle(1.3, 0.8, i % 2 == 0, i % 4), "temple": lambda i: ic.temple(1.2, 0.8, i % 4), "rugido": lambda i: ic.rugido(1.8, 0.85, i % 4),
    "llamarada": lambda i: ic.llamarada(1.3, 0.8, i % 6), "ala": lambda i: ic.aletazo(0.85, i % 6), "latido": lambda i: ic.latido(0.9, i % 2), "embolia": lambda i: ic.embolo(0.85, i % 6), "plaquetas": lambda i: ic.plaquetas(0.85, i % 12), "campana": lambda i: ic.campana_bronce(57, 0.7, i % 4, 4.0),
    "celula": lambda i: fi.celula(0.8, i % 10, 62), "portal": lambda i: fi.portal(1.6, 0.8, i % 4), "necrosis": lambda i: fi.necrosis(1.2, 0.8, i % 4), "corriente": lambda i: im.golpe_sumergido(0.8, i % 4),
    "nam": lambda i: ij.nam(0.9, i % 5), "rueda": lambda i: ij.rueda(1.6, 0.85, i % 4), "bostezo": lambda i: ij.bostezo(1.9, 0.85, i % 4), "ronquido": lambda i: ij.ronquido(1.5, 0.8, i % 4), "beso": lambda i: ij.beso(0.85, i % 5), "grieta": lambda i: ij.grieta(0.9, i % 5),
    "radar": lambda i: ij.radar(0.8, i % 3), "dron": lambda i: ij.zumbido_dron(1.8, 0.8, i % 4), "risita": lambda i: ij.risita(0.8, i % 5), "susto": lambda i: ij.susto(0.9, i % 4), "bala": lambda i: ij.misil(1.4, 0.85, i % 3), "vidrio": lambda i: im.campana_vidrio(84 + 3 * (i % 4), 1.6, 0.7),
    "cristal": lambda i: ij.cristal(0.85, i % 6),
}


def pasan(nombre, canal, donde):
    """Cosas que pasan: {sección: "compás.paso cosa volumen lugar | …"}."""
    lista, veces = [], {}
    for sec, txt in donde.items():
        for x in txt.split("|"):
            cuando, que, g, pan = x.split()
            cc, paso = cuando.split(".")
            i = veces[que] = veces.get(que, -1) + 1
            lista.append((sec, int(cc), int(paso), (lambda q=que, j=i: COSAS[q](j)), float(g), float(pan)))
    return sucesos(nombre, canal, *lista)


def capa_de_fondo(nombre, canal, hace, calla=0.4):
    """Una textura del largo de la canción."""
    return Textura(nombre, lambda c: c.continua(canal, (hace(c).T * (calla + (1 - calla) * c.e_pausa)).T))


SUBEN = {   # lo que crece antes de llegar: (segundos, variante)
    "presion": lambda s, i: im.presion(s, 0.95, i), "carraca": lambda s, i: id_.carraca(s, 0.95, 12, 50, i), "siseo": lambda s, i: id_.siseo(s, 0.9, i), "remolino": lambda s, i: id_.remolino(s, 0.9, i), "burbujas": lambda s, i: im.burbujeo(s, 0.95, i), "cascabel": lambda s, i: id_.cascabel(s, 0.9, i, 20, 60),
    "aspira": lambda s, i: ir.aspira(s, 0.95, i), "ahogo": lambda s, i: ir.ahogo(s, 0.95, i), "timbal": lambda s, i: ir.redoble_timbal(s, 0.95, 41, i), "plato": lambda s, i: ir.plato_crece(s, 0.9, i), "embolo": lambda s, i: ir.silbato_embolo(s, 0.8, 57, 93, i), "soplo": lambda s, i: im.soplo(s, True, 0.9, i),
    "haz": lambda s, i: iv.haz(s, 0.8), "portal": lambda s, i: fi.portal(s, 0.85, i), "fuelle": lambda s, i: ic.fuelle(s, 0.9, True, i), "rugido": lambda s, i: ic.rugido(s, 0.95, i % 4), "llamarada": lambda s, i: ic.llamarada(s, 0.9, i % 6), "metal": lambda s, i: fi.metal_al_reves(50, s, 0.9, i % 3),
    "rueda": lambda s, i: ij.rueda(s, 0.9, i % 4), "misil": lambda s, i: ij.misil(s, 0.9, i % 3), "bostezo": lambda s, i: ij.bostezo(s, 0.9, i % 4),
}
PEGAN = {   # lo que golpea al llegar
    "hondo": lambda i, a=26: hondo(a, 1.6, 20 + i, 1.0)[0], "muela": lambda i, a=0: id_.muela(1.0, i % 4), "lamina": lambda i, a=0: im.lamina(1.0, i % 5, 2.0), "platos": lambda i, a=0: ir.platos_mano(1.0, i % 4, 2.4), "gong": lambda i, a=36: id_.gong(a, 0.9, i % 3, 4.5), "reja": lambda i, a=0: id_.reja(1.0, i % 5, 1.2),
    "timbal": lambda i, a=41: ir.timbal(a, 1.0, i % 4, 1.8), "taiko": lambda i, a=31: ic.taiko(a, 1.0, i % 6), "pilon": lambda i, a=0: ic.martillo_pilon(1.0, i % 6), "estornudo": lambda i, a=0: ir.estornudo(1.0, i % 4), "roca": lambda i, a=0: id_.roca(1.0, i % 8), "campana": lambda i, a=57: ic.campana_bronce(a, 0.9, i % 4, 4.5),
    "yunque": lambda i, a=57: ic.yunque_gigante(a, 1.0, i % 4, 2.2), "descarga": lambda i, a=0: im.descarga(1.0, i % 5, 0.9), "zambullida": lambda i, a=0: id_.zambullida(1.0, i % 4), "embolo": lambda i, a=0: ic.embolo(1.0, i % 6), "plato": lambda i, a=0: im.plato_banda("golpe", 1.0, i % 4), "sumergido": lambda i, a=0: im.golpe_sumergido(1.0, i % 4),
    "llamarada": lambda i, a=0: ic.llamarada(1.4, 1.0, i % 6), "rugido": lambda i, a=31: ic.rugido(1.8, 1.0, i % 4, a), "nam": lambda i, a=0: ij.nam(1.0, i % 5), "susto": lambda i, a=0: ij.susto(1.0, i % 4), "grieta": lambda i, a=0: ij.grieta(1.0, i % 5), "tos": lambda i, a=0: ir.tos(1.0, i % 6), "cristal": lambda i, a=0: ij.cristal(1.0, i % 6),
    "alas": lambda i, a=0: ic.aletazo(1.0, i % 6, 0.6), "beso": lambda i, a=0: ij.beso(1.0, i % 5),
}


def llegadas(donde, canal="llegadas"):
    """{sección: "lo que sube, pasos y volumen > lo que pega[:nota] volumen + … > pieza que redobla, patrón (compases separados por /) y volumen"};
    un guion es nada. Ej.: "presion 12 .45 > hondo:26 .4 + muela .6 > caja x...x...x.x.xxxx .45"."""
    sale = []
    for i, (sec, txt) in enumerate(donde.items()):
        a, b, c = ([x.strip() for x in txt.split(">")] + ["-", "-"])[:3]
        k = {}
        if a != "-":
            que, dura, g, *mas = a.split()
            k.update(sube=lambda s, q=que, j=i: SUBEN[q](s, j), dura=float(dura), g=float(g), antes=float(mas[0]) if mas else 0.0)
        if b != "-":
            def pega(b=b, i=i):
                y = []
                for j, x in enumerate(b.split("+")):
                    que, g = x.split()
                    que, _, nota = que.partition(":")
                    y.append((PEGAN[que](i + j, *([int(nota)] if nota else [])), float(g)))
                return y
            k["golpe"] = pega
        if c != "-":
            pieza, pat, g = c.split()
            nombre, sonido, mas, _ = PIEZAS[pieza]
            k.update(redoble=(lambda v, n, f=sonido: f(45 + n % 5, v, n)) if mas.get("tonos") else sonido, patron=tuple(pat.split("/")), gr=float(g))
        sale.append(llega(sec, canal=canal, **k))
    return tuple(sale)


# ================================================================ la ficha entera

def jefe(nombre, titulo, idea, bpm, tonica, escala, forma, tema, protagonistas, secundarios, percusion, ambiente, climax, mesa_, espacio, motivo=None, **k):
    """Un jefe es un mundo como los demás: solo se le llenan el registro de sus instrumentos y los canales de su percusión."""
    partes = (*percusion, *protagonistas, *secundarios, *ambiente, *climax)
    nombres = {p.nombre for p in partes if hasattr(p, "nombre")}
    return Mundo(nombre=nombre, base="", bpm=bpm, tonica=tonica, escala=frozenset(escala), titulo=titulo, idea=idea, forma=forma, tema=tema, protagonistas=protagonistas, secundarios=secundarios, percusion=percusion,
                 ambiente=ambiente, climax=climax, motivo=motivo, registro={n: r for n, r in REGISTRO.items() if n in nombres}, mesa=mesa(mesa_, *partes), espacio=espacio, **k)


def bajo(canal, instrumento, patrones, lo, escala, **k):
    """Un bajo escrito con grados()."""
    notas = relativa(grados(patrones), lo, escala)
    return linea(canal, instrumento, notas, **k) if instrumento in ("bajo ácido", "sub", "bajo de moco", "trombo", "neuro", "rugido", "voz de serpiente", "ácido") else voz(canal, instrumento, notas, **k)
