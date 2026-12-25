"""
REMATES de todos los temas, tocados con los instrumentos de cada mundo y con un trocito de su melodía.

    python remates.py                 los hace todos en canciones/<nivel>/
    python remates.py --mundo boca    solo los de uno (o por la clave del juego: --mundo Digestivo_Boca)

Son los mismos archivos que ya usa el juego, con el mismo largo, el mismo volumen, el mismo tempo y la misma tónica:
  Victoria            arena limpia o jefe muerto: dos compases; el golpe cae al empezar el segundo
  Elite, EliteVencido aparece un élite y cae un élite: un compás, más discretos
  Entrada             un compás que sube; el golpe cae justo cuando empieza la canción del jefe (paso 16)
                      (los jefes de cada nivel tienen la suya, y su Victoria)
  Minijefe_Victoria   compás y medio
Los de los cuatro pilotos aprobados salen en su propia carpeta y no tocan sus seis capas.
"""
import argparse
import re
import sys
from functools import partial
from pathlib import Path
from types import SimpleNamespace

import numpy as np

import compositor_v7 as cv
import instrumentos_circulatorio as ic
import instrumentos_digestivo as id_
import instrumentos_final as fi
import instrumentos_jefes as ij
import instrumentos_mundos as im
import instrumentos_nervioso as iv
import instrumentos_respiratorio as ir
import voces_mundos as vm
from generar_musica_adaptativa import SR, _mezcla_remate, bombo, caja, golpe_grave, guardar, palmada
from mesa_mundos import limitador, lufs
from taller import al_reves

AQUI = Path(__file__).resolve().parent
PICO = {"Victoria": 0.85, "Entrada": 0.85, "Minijefe_Victoria": 0.75, "Elite": 0.6, "EliteVencido": 0.6}
FUERZA = {"Victoria": -14.0, "Entrada": -13.0, "Minijefe_Victoria": -14.5, "Elite": -15.5, "EliteVencido": -16.0}      # LUFS: lo que suenan, de media, los de ahora
COLA = {"Victoria": (32, 1.6, 2.2), "Entrada": (16, 1.8, 2.6), "Minijefe_Victoria": (24, 1.6, 2.2), "Elite": (16, 1.6, 1.8), "EliteVencido": (16, 1.6, 2.0)}      # pasos, cola (s), sala (s)


# ================================================================ cómo se toca una línea

class Frase:
    """Un instrumento que toca la frase entera de un soplo (o de una cuerda): los de voces_mundos.py."""

    def __init__(self, toca):
        self.toca = toca


def _cancion(bpm):
    paso = 15 / bpm
    return SimpleNamespace(paso=paso, pausas=(), pausado=lambda s: False, corto=lambda s, largo: largo, k=lambda s: 1.0, seccion=lambda cc: "", pos=lambda cc: 0,
                           p=SimpleNamespace(muestra=lambda s: int(round(s * paso * SR)), swing=0.0))


def linea(bpm, voz, textos, g=0.5, pan=0.0, sala=0.35, octava=0, vel=0.86):
    """[(segundo, sonido, volumen, lugar, sala)] de una frase escrita ('' = compás callado)."""
    c, ev = _cancion(bpm), []
    notas = cv.escribir({i: t for i, t in enumerate(textos) if t}, octava)
    if isinstance(voz, Frase):
        return [(max(0.0, i / SR), x, g, pan, sala) for i, x in voz.toca(notas, c)]
    for k, nt in enumerate(notas):
        x = voz(nt.midi, max(0.08, round(nt.largo * c.paso, 3)), min(1.0, vel + 0.14 * nt.acento))
        ev.append((nt.inicio * c.paso, x, g, pan + (0.12 if k % 2 else -0.12), sala))
    return ev


def acorde(bpm, voz, notas, paso, largo, g=0.35, sala=0.5, vel=0.85, rasga=0.0):
    p = 15 / bpm
    return [(paso * p + k * rasga, voz(cv.nota(n), round(largo * p, 3), vel), g, (k - (len(notas.split()) - 1) / 2) * 0.25, sala) for k, n in enumerate(notas.split())]


def golpes(bpm, paso, *cosas):
    """Lo que pega junto en ese paso: (sonido, volumen) o (sonido, volumen, lugar)."""
    return [(paso * 15 / bpm, x[0], x[1], x[2] if len(x) > 2 else 0.0, 0.3) for x in cosas]


def ritmo(bpm, sonido, patron, g=0.4, desde=0, crece=0.0, sala=0.25, pan=0.0):
    """Un patrón de percusión ('x.x.X...'), que puede ir creciendo."""
    fuerza, ev = {"X": 1.0, "x": 0.72, "o": 0.45}, []
    for i, ch in enumerate(patron):
        if ch in fuerza:
            v = 1 - crece + crece * i / max(1, len(patron) - 1)
            ev.append(((desde + i) * 15 / bpm, sonido(fuerza[ch], i), g * v, pan + (0.2 if i % 2 else -0.2), sala))
    return ev


def hasta(bpm, x, g=0.5, paso=16, sala=0.3):
    """Un sonido que crece y termina justo en ese paso."""
    x = x[-int(paso * 15 / bpm * SR):]
    return [(paso * 15 / bpm - len(x) / SR, x, g, 0.0, sala)]


def suma(archivo, bpm, *partes):
    pasos, cola, sala = COLA[archivo]
    x = _mezcla_remate(int(pasos * 15 / bpm * SR + cola * SR), [e for p in partes for e in p], sala, PICO[archivo])
    return limitador(x * 10 ** ((FUERZA[archivo] - lufs(x)) / 20), PICO[archivo])


# ================================================================ las voces de cada casa

SOPLO = lambda tipo, n=2, vel=0.92: Frase(vm.viento(tipo, vel, n))
GUITARRA = Frase(vm.guitarra(gana=15, vibra=28.0))
PUA = Frase(vm.guitarra(lambda nt: (0, 7, 12), gana=22, tomas=2, abre=0.9))
yunque = lambda m, d, v: im.yunque(m, v, m % 4, 1.2)
tubo = lambda m, d, v: vm.tubo_soplado(m, d, v)
clave = lambda m, d, v: id_.clavecin(m, d, v)
organillo = lambda m, d, v: id_.organillo(m, d, v)
marimba = lambda m, d, v: id_.marimba(m, v)
arpa = lambda m, d, v: id_.arpa(m, d + 0.6, v)
hojas = lambda m, d, v: id_.pad_hojas(m, d, v)
piedra = lambda m, d, v: id_.piedra(m, v)
barro = lambda m, d, v: id_.trompa_barro(m, d, v)
caverna = lambda m, d, v: id_.pad_caverna(m, d, v)
copo = lambda m, d, v: ir.copo(m, v)
cuerdas = lambda m, d, v: ir.cuerdas(m, d, v, m % 3, 0.06, 0.25, 1.1)
corto = lambda m, d, v: ir.spiccato(m, v, m % 4, 0.13)
rueda = lambda m, d, v: ir.bajo_rodante(m, max(d, 0.1), v, 0.8)
arpegio = lambda m, d, v: iv.arpegiador(m, d, v, 0.7)
organo = lambda m, d, v: iv.organo_magico(m, d, v, m % 3, 0.7)
digital = lambda m, d, v: iv.coro_digital(m, d, v, "o", m % 3, 0.05, "a")
cajita = lambda m, d, v: iv.caja_musica(m, v, m % 5, 0.4)
limpia = lambda m, d, v: im.guitarra_limpia(m, d + 0.5, v)
eterea = lambda m, d, v: iv.voz_eterea(m, d, v, "u", "a", m % 3)
tremolo = lambda m, d, v: iv.guitarra_tremolo(m, d + 0.3, v)
pupila = lambda m, d, v: iv.pupila(m, d, v)
surf = lambda m, d, v: iv.surf(m, d, v, m % 3)
vidrio = lambda m, d, v: im.campana_vidrio(m, d + 1.2, v)
copa = lambda m, d, v: vm.vidrio_frotado(m, d, v)
coro = lambda m, d, v: ic.coro_ritual(m, d, v, "a", m % 3, 0.04)
campana = lambda m, d, v: ic.campana_bronce(m, v, m % 4, 3.5)
gigante = lambda m, d, v: ic.yunque_gigante(m, v, m % 4, 1.8)
herreros = lambda m, d, v: ic.herreros(m, d, v, "o", m % 3)
fibrina = lambda m, d, v: ic.fibrina(m, d, v, m % 4)
juguete = lambda m, d, v: fi.piano_juguete(m, v, m % 5, 0.1)
tubos = lambda m, d, v: fi.organo_castillo(m, d, v, m % 2, 0.8)
roto = lambda m, d, v: fi.coro_roto(m, d, v, "a", m % 4, 0.05, 0.4)
podrida = lambda m, d, v: fi.guitarra_podrida(m, d, v, m % 3, (0, 7))
trombones = SOPLO("trombon", 3)


def _plato(v=1.0, k=1):
    return im.plato_banda("golpe", v, k)


def _reves(seg, k=1):
    return im.plato_banda("golpe", 0.9, k)[:int(seg * SR)][::-1]


# ================================================================ los remates, uno por uno
# Cada casa: bpm, y para cada archivo una función que da sus partes. b = el bpm, ya puesto en las que lo necesitan.

def casa(bpm):
    f = {n: partial(globals()[n], bpm) for n in ("linea", "acorde", "golpes", "ritmo", "hasta")}
    return SimpleNamespace(bpm=bpm, paso=15 / bpm, compas=240 / bpm, **f)


def estomago(c):
    return {
        "Victoria": lambda: [c.linea(yunque, ("D5/2! F5/2 A5/2 D6/2 C6/2 A5/2 D6/4!", "")), c.ritmo(lambda v, k: im.tambor_hueco(33, v, k), "X..x..X...x.xxxx", 0.45), c.acorde(tubo, "D3 A3 D4 F4", 16, 14, 0.4), c.golpes(16, (im.tambor_hueco(26, 1.0, 1), 0.7), (im.lamina(1.0, 2, 1.8), 0.3), (im.chatarra(1.0, 1), 0.4), (yunque(74, 1, 1.0), 0.4))],
        "Elite": lambda: [c.linea(yunque, ("D5/2! Eb5/2 G#5/4! r/8",)), c.golpes(8, (golpe_grave(38, 1.2, 5), 0.5), (im.burbujeo(0.9, 1.0, 1), 0.5), (im.cadena(0.9, 2, 0.6), 0.3)), c.golpes(12, (im.tambor_hueco(26, 0.9, 2), 0.4))],
        "EliteVencido": lambda: [c.linea(yunque, ("D6/2! A5/2 F5/2 E5/2 D5/8!",)), c.acorde(tubo, "D3 A3 F4", 8, 7, 0.35), c.golpes(8, (im.tambor_hueco(26, 0.9, 3), 0.4), (im.lamina(0.8, 1, 1.4), 0.2))],
    }


def boca(c):
    return {
        "Victoria": lambda: [c.linea(clave, ("E5/1! A4/1 D5/1! B4/1 C5/1! E5/1 A5/2! C6/1 B5/1 A5/1 G5/1 A5/2! E5/2", "A5/4! r/12")), c.ritmo(lambda v, k: id_.colmillo(v, k), "x.x.x.xxx.x.xxxx", 0.35), c.acorde(organillo, "A3 E4 A4 C5", 16, 13, 0.34), c.golpes(16, (id_.porton(1.0, 1, 33), 0.7), (id_.muela(1.0, 1), 0.5), (id_.resorte(0.9, 1, 57), 0.3))],
        "Elite": lambda: [c.linea(clave, ("E5/1! A4/1 D#5/1! A4/1 Bb4/4! r/8",)), c.golpes(8, (id_.reja(1.0, 1, 0.6), 0.5), (golpe_grave(45, 1.0, 5), 0.4)), c.golpes(12, (id_.quijada(0.9, 1), 0.45))],
        "EliteVencido": lambda: [c.linea(clave, ("A5/2! E5/2 C5/2 B4/2 A4/8!",)), c.acorde(organillo, "A3 E4 C5", 8, 7, 0.32), c.golpes(8, (id_.muela(0.9, 2), 0.45), (id_.resorte(0.8, 2, 57), 0.25))],
    }


def delgado(c):
    return {
        "Victoria": lambda: [c.linea(SOPLO("ocarina", 1), ("E5/2! F#5/1 G5/1 B5/2! C#6/2 D6/2! C#6/1 B5/1 E6/4!", "E6/6! r/10")), c.linea(marimba, ("E4/2! B4/2 E5/2 G5/2 B4/2 E5/2 G5/2 B5/2", ""), 0.4, 0.2), c.acorde(arpa, "E3 B3 E4 G4 B4", 16, 12, 0.34, rasga=0.03), c.acorde(hojas, "E4 G4 B4", 16, 14, 0.24), c.golpes(16, (id_.tronco(40, 1.0, 1), 0.6), (id_.semillas(0.9, 1, 0.3), 0.3), (id_.zambullida(0.8, 1), 0.3))],
        "Elite": lambda: [c.linea(SOPLO("ocarina", 1), ("E5/2! F5/2 Bb5/4! r/8",)), c.golpes(8, (golpe_grave(40, 1.2, 5), 0.5), (id_.cascabel(0.9, 0.9, 1), 0.45)), c.golpes(12, (id_.tronco(35, 0.9, 2), 0.4))],
        "EliteVencido": lambda: [c.linea(SOPLO("ocarina", 1), ("B5/2! G5/2 F#5/2 D5/2 E5/8!",)), c.acorde(arpa, "E3 B3 G4", 8, 7, 0.36, rasga=0.03), c.golpes(8, (id_.tronco(40, 0.9, 3), 0.4), (id_.semillas(0.8, 2, 0.25), 0.25))],
    }


def grueso(c):
    return {
        "Victoria": lambda: [c.linea(barro, ("C4/2! Eb4/2 G4/2 Ab4/2 G4/2! C5/2 Eb5/4!", "C5/8! r/8")), c.linea(piedra, ("C5/2! Eb5/2 G5/2 C6/2 G5/2 Eb5/2 G5/2 C6/2", ""), 0.4, 0.25), c.acorde(caverna, "C3 G3 C4 Eb4", 16, 14, 0.4), c.golpes(16, (id_.tambor_cueva(24, 1.0, 1), 0.8), (id_.gong(36, 1.0, 1, 4.0), 0.4), (id_.gotera(0.9, 1), 0.3))],
        "Elite": lambda: [c.linea(barro, ("Gb4/2! F4/2 C4/4! r/8",)), c.golpes(8, (id_.tambor_cueva(24, 1.0, 2), 0.5), (id_.siseo(0.9, 1.0, 1), 0.4)), c.golpes(12, (id_.lodo(0.9, 1), 0.45))],
        "EliteVencido": lambda: [c.linea(barro, ("G4/2! Eb4/2 Db4/2 Bb3/2 C4/8!",)), c.acorde(caverna, "C3 G3 Eb4", 8, 7, 0.38), c.golpes(8, (id_.tambor_cueva(24, 0.9, 3), 0.5), (id_.gotera(0.8, 2), 0.3))],
    }


def jefe_digestivo(c):
    return {
        "Victoria": lambda: [c.linea(yunque, ("D5/2! F#5/2 A5/2 D6/2 F#6/2! D6/2 A5/2! D6/2", "D6/8! r/8")), c.linea(SOPLO("serpenton", 2), ("D3/4! A3/4 D4/4! F#4/4", "D4/8! r/8"), 0.5, -0.2), c.ritmo(lambda v, k: im.tambor_hueco(31, v, k), "X..x..X.X.x.xxxx", 0.45), c.acorde(tubo, "D3 A3 D4 F#4", 16, 15, 0.42), c.golpes(16, (im.tambor_hueco(26, 1.0, 1), 0.8), (im.lamina(1.0, 1, 2.0), 0.35), (id_.porton(1.0, 2, 33), 0.5))],
        "Entrada": lambda: [c.hasta(al_reves(im.lamina(1.0, 2, 1.8), c.compas), 0.5), c.linea(yunque, ("D4/4! D4/4! Eb4/2 Eb4/2 F#4/1 G4/1 A4/1 Bb4/1",), 0.45), c.ritmo(lambda v, k: im.tambor_hueco(31, v, k), "X...X...X.X.XXXX", 0.45, crece=0.6), c.golpes(4, (im.burbujeo(1.2, 1.0, 1), 0.4)), c.golpes(16, (golpe_grave(38, 1.6, 3), 1.0), (im.lamina(1.0, 1, 2.0), 0.4), (id_.quijada(1.0, 1), 0.5), (im.tambor_hueco(26, 1.0, 2), 0.6))],
        "Minijefe_Victoria": lambda: [c.linea(yunque, ("D5/2! F#5/2 A5/2 D6/2 D6/8!", "r/16")), c.acorde(tubo, "D3 A3 F#4", 8, 13, 0.4), c.golpes(8, (im.tambor_hueco(26, 1.0, 4), 0.7), (im.lamina(0.9, 3, 1.6), 0.28))],
    }


def nariz(c):
    return {
        "Victoria": lambda: [c.linea(SOPLO("sordina", 1), ("A4/1! r/1 A4/1! r/1 B4/2^ C#5/2 D5/2! F#5/2 A5/2! F#5/2", "D5/2! r/2 D5/2! r/10")), c.linea(SOPLO("fagot", 1), ("D3/2! r/2 A3/2! r/2 D3/2! r/2 A3/2! r/2", "D3/4! r/12"), 0.45, -0.2), c.acorde(copo, "D5 F#5 A5 D6", 16, 8, 0.3, rasga=0.04), c.golpes(16, (ir.palmada_humeda(1.0, 1), 0.5), (ir.plato_ahogado(1.0, 1, 0.25), 0.4), (bombo("house"), 0.5)), c.golpes(20, (ir.goteo_moco(1.0, 1, 74), 0.5))],
        "Elite": lambda: [c.golpes(0, (ir.aspira(8 * c.paso, 1.0, 1), 0.55)), c.golpes(8, (ir.estornudo(1.0, 1), 0.7), (golpe_grave(38, 1.0, 5), 0.4)), c.linea(SOPLO("fagot", 1), ("r/8 D#3/2! D3/6!",), 0.4)],
        "EliteVencido": lambda: [c.linea(SOPLO("sordina", 1), ("A5/2!^ F#5/2 E5/2^ C#5/2 D5/2! r/2 D5/2! r/2",)), c.acorde(copo, "D5 F#5 A5", 8, 6, 0.3, rasga=0.04), c.golpes(8, (ir.palmada_humeda(0.9, 2), 0.4), (ir.goteo_moco(0.9, 2, 69), 0.4))],
    }


def traquea(c):
    return {
        "Victoria": lambda: [c.linea(SOPLO("trompeta", 3), ("G4/2! Bb4/2 D5/2 G5/2 F5/2! G5/2 A5/2 Bb5/2", "G5/10! r/6")), c.linea(trombones, ("G3/8! F3/4 D3/4", "G3/10! r/6"), 0.5, -0.2), c.linea(trombones, ("", "D4/10! r/6"), 0.4, 0.2), c.golpes(16, (ir.timbal(43, 1.0, 1), 0.6), (_plato(), 0.4), (im.golpe_aire(1.0, 1), 0.4))],
        "Elite": lambda: [c.linea(trombones, ("G3/2! Ab3/2 C#4/4! r/8",)), c.golpes(8, (golpe_grave(43, 1.2, 5), 0.5), (im.golpe_aire(1.0, 2), 0.5)), c.golpes(12, (ir.timbal(38, 0.9, 2), 0.4))],
        "EliteVencido": lambda: [c.linea(SOPLO("trompeta", 2), ("G5/2! D5/2 Bb4/2 A4/2 G4/8!",)), c.linea(trombones, ("r/8 G3/8!",), 0.4, -0.2), c.golpes(8, (ir.timbal(43, 0.9, 3), 0.4), (im.soplo(0.6, False, 0.9, 1), 0.25))],
    }


def pulmones(c):
    return {
        "Victoria": lambda: [c.linea(SOPLO("trompa", 4), ("E4/2! A4/2 D5/4! C#5/2 E5/2 A5/4!", "A5/12! r/4")), c.linea(SOPLO("flauta", 2), ("A5/1! B5/1 C#6/1 D6/1 E6/1! D6/1 C#6/1 B5/1 C#6/1! D6/1 E6/1 F#6/1 G6/1! F#6/1 E6/1 C#6/1", "E6/8! r/8"), 0.3, 0.3), c.acorde(cuerdas, "A3 E4 A4 C#5", 16, 15, 0.34), c.golpes(16, (ir.timbal(45, 1.0, 1), 0.7), (_plato(), 0.42), (ir.vela(0.9, 1, 0.9), 0.3))],
        "Elite": lambda: [c.linea(SOPLO("trompa", 3), ("A3/2! Bb3/2 Eb4/4! r/8",)), c.golpes(8, (golpe_grave(45, 1.2, 5), 0.5), (ir.timbal(40, 1.0, 2), 0.5), (ir.vela(1.0, 2, 0.9), 0.35)), c.golpes(12, (ir.timbal(40, 0.8, 3), 0.4))],
        "EliteVencido": lambda: [c.linea(SOPLO("flauta", 2), ("E6/2! C#6/2 B5/2 G5/2 A5/8!",)), c.acorde(cuerdas, "A3 E4 C#5", 8, 7, 0.34), c.golpes(8, (ir.timbal(45, 0.8, 4), 0.35), (ir.plato_crece(0.4, 0.6, 1), 0.1))],
    }


def amigdalas(c):
    return {
        "Victoria": lambda: [c.linea(SOPLO("trompeta", 3), ("A4/2! A4/1 A4/1 D5/2! E5/2 A5/2! E5/1 E5/1 A5/4!", "A5/10! r/6")), c.linea(trombones, ("A3/4! D4/4 E4/4! E4/4", "A3/10! r/6"), 0.5, -0.2), c.linea(trombones, ("", "E4/10! r/6"), 0.38, 0.25), c.ritmo(lambda v, k: ir.caja_militar(v, k % 6), "X.xxX.xxXxxxXxxx", 0.35), c.golpes(16, (ir.bombo_marcha(1.0, 1), 0.7), (ir.platos_mano(1.0, 1, 2.0), 0.4), (ir.timbal(45, 1.0, 1), 0.5)), c.golpes(20, (ir.espada(0.9, 1, 0.9), 0.25))],
        "Elite": lambda: [c.linea(trombones, ("A3/2! Bb3/2 D#4/4! r/8",)), c.ritmo(lambda v, k: ir.caja_militar(v, k % 6), "xxxxxxxxX...X...", 0.32, crece=0.6), c.golpes(8, (ir.bombo_marcha(1.0, 2), 0.6), (ir.espada(1.0, 2, 0.9), 0.3), (golpe_grave(45, 1.0, 5), 0.3))],
        "EliteVencido": lambda: [c.linea(SOPLO("trompeta", 2), ("E5/2! E5/1 D5/1 C5/2! B4/2 A4/8!",)), c.linea(trombones, ("r/8 A3/8!",), 0.4, -0.2), c.ritmo(lambda v, k: ir.caja_militar(v, k % 6), "x.xxx.xxX.......", 0.28), c.golpes(8, (ir.bombo_marcha(0.9, 3), 0.45), (ir.armadura(0.8, 1), 0.25))],
    }


def jefe_respiratorio(c):
    return {
        "Victoria": lambda: [c.linea(SOPLO("trompeta", 3), ("F4/2! A4/2 C5/2 F5/2 A5/2! F5/2 C5/2! F5/2", "F5/10! r/6")), c.linea(rueda, ("F3/1! F3/1 F4/1 F3/1 F3/1! F3/1 A3/1 F3/1 F3/1! F3/1 C4/1 F3/1 F3/1! A3/1 C4/1 F4/1", ""), 0.4), c.linea(trombones, ("", "F3/10! r/6"), 0.45, -0.2), c.linea(trombones, ("", "C4/10! r/6"), 0.4, 0.2), c.golpes(16, (ir.timbal(41, 1.0, 1), 0.7), (_plato(), 0.42), (im.soplo(1.2, False, 1.0, 1), 0.4), (bombo("psy"), 0.6))],
        "Entrada": lambda: [c.hasta(ir.ahogo(round(c.compas, 3), 1.0, 1), 0.55), c.hasta(_reves(c.compas, 2), 0.4), c.linea(rueda, ("F2/1! F2/1 F2/1 F2/1 F2/1! F2/1 F2/1 F2/1 Gb2/1! Gb2/1 Gb2/1 Gb2/1 A2/1! A2/1 C3/1 Eb3/1",), 0.5), c.ritmo(lambda v, k: caja("house", k % 4) * v, "x...x...x.x.xxxx", 0.35, crece=0.6), c.golpes(16, (golpe_grave(41, 1.6, 3), 1.0), (ir.tos(1.0, 1), 0.6), (_plato(1.0, 2), 0.45), (ir.timbal(41, 1.0, 2), 0.5))],
        "Minijefe_Victoria": lambda: [c.linea(SOPLO("trompeta", 2), ("F4/2! A4/2 C5/2 F5/2 F5/8!", "r/16")), c.linea(trombones, ("r/8 F3/8!", "r/16"), 0.45, -0.2), c.golpes(8, (ir.timbal(41, 1.0, 3), 0.6), (_plato(0.9, 3), 0.35), (im.soplo(0.9, False, 0.9, 2), 0.3))],
    }


def medula(c):
    return {
        "Victoria": lambda: [c.linea(GUITARRA, ("E4/2! G4/2 B4/2 E5/2 D5/2! E5/2 G5/2 A5/2", "B5/10! r/6")), c.linea(PUA, ("E2/2! r/2 E2/2! r/2 G2/2! r/2 A2/2! r/2", "E2/10! r/6"), 0.45), c.ritmo(lambda v, k: im.caja_banda(v, k % 5), "....X.......XxXX", 0.4), c.ritmo(lambda v, k: im.bombo_banda(v, k % 4), "X.....X.X.X.....", 0.5), c.golpes(16, (im.bombo_banda(1.0, 1), 0.7), (_plato(), 0.45), (im.descarga(1.0, 1, 0.8), 0.35))],
        "Elite": lambda: [c.linea(PUA, ("E2/2! F2/2 Bb2/4! r/8",)), c.golpes(8, (golpe_grave(40, 1.2, 5), 0.5), (im.descarga(1.0, 2, 0.6), 0.4)), c.golpes(12, (im.bombo_banda(0.9, 2), 0.4), (im.glitch(0.9, 2, 0.2), 0.25))],
        "EliteVencido": lambda: [c.linea(GUITARRA, ("B5/2! G5/2 F#5/2 D5/2 E5/8!",)), c.linea(PUA, ("r/8 E2/8!",), 0.35), c.golpes(8, (im.bombo_banda(0.9, 3), 0.4), (_plato(0.8, 3), 0.25))],
    }


def cerebro(c):
    return {
        "Victoria": lambda: [c.linea(arpegio, ("E5/1! F5/1 E5/1 G#5/1 E5/1! B5/1 E5/1 D6/1 E5/1! E6/1 G#5/1 E6/1 B5/1! E6/1 G#6/1 B6/1", "E6/2! B5/2 G#5/2 E5/2 r/8")), c.linea(organo, ("E4/4! B4/4 E5/4! G#5/4", "E5/12! r/4"), 0.4, -0.15), c.acorde(digital, "E3 B3 E4 G#4", 16, 14, 0.36), c.golpes(16, (iv.runa(1.0, 1, 64), 0.6), (im.bombo_banda(1.0, 1), 0.5), (_plato(), 0.3))],
        "Elite": lambda: [c.linea(organo, ("E4/2! F4/2 Bb4/4! r/8",)), c.golpes(8, (iv.runa(1.0, 2, 65), 0.6), (golpe_grave(40, 1.2, 5), 0.5)), c.linea(arpegio, ("r/8 F5/1! E5/1 F5/1 E5/1 Bb5/4!",), 0.35, 0.2)],
        "EliteVencido": lambda: [c.linea(arpegio, ("E6/2! B5/2 G#5/2 F5/2 E5/8!",)), c.acorde(digital, "E3 B3 G#4", 8, 7, 0.36), c.golpes(8, (iv.runa(0.9, 3, 64), 0.45))],
    }


def hipocampo(c):
    return {
        "Victoria": lambda: [c.linea(cajita, ("F5/3! C6/3 Ab5/4! Db6/2 F6/2 Ab6/2", "Bb6/4! F6/4 r/8")), c.linea(limpia, ("Bb3/4! F4/4 Db4/4! F4/4", "Bb3/12! r/4"), 0.4, -0.2), c.acorde(eterea, "Bb4 Db5 F5", 16, 13, 0.34), c.golpes(16, (bombo("liquid"), 0.6), (iv.pagina(1.0, 1, 0.8), 0.35), (_plato(0.8), 0.22))],
        "Elite": lambda: [c.linea(cajita, ("F5/3! B5/1 E5/4! r/8",)), c.hasta(iv.guitarra_al_reves(64, round(8 * c.paso, 3), 1.0), 0.45, 8), c.golpes(8, (golpe_grave(34, 1.2, 5), 0.5), (im.glitch(1.0, 1, 0.3), 0.3)), c.golpes(12, (iv.pagina(0.9, 2, 0.5), 0.35))],
        "EliteVencido": lambda: [c.linea(cajita, ("F6/2! Db6/2 C6/2 Ab5/2 Bb5/8!",)), c.acorde(eterea, "Bb4 Db5 F5", 8, 7, 0.32), c.golpes(8, (iv.pagina(0.9, 3, 0.6), 0.3), (bombo("liquid"), 0.3))],
    }


def ojo(c):
    return {
        "Victoria": lambda: [c.linea(tremolo, ("D4/3! C#4/1 F#4/4! A4/2! C#5/2 F#5/4!", "F#4/12! r/4")), c.linea(pupila, ("r/8 C#5/4! F#5/4", "A5/8! r/8"), 0.35, 0.2), c.ritmo(lambda v, k: iv.chasquido(v, k), "....x.......x...", 0.35), c.acorde(limpia, "F#3 C#4 F#4 A4", 16, 12, 0.34, rasga=0.03), c.golpes(16, (iv.contrabajo(30, 1.2, 1.0, 1), 0.7), (iv.escobilla(1.0, 1, 0.6), 0.35), (_plato(0.7), 0.18))],
        "Elite": lambda: [c.golpes(0, (iv.haz(round(8 * c.paso, 3), 1.0, -0.8, 0.6, 54), 0.45)), c.golpes(8, (iv.alarma(round(6 * c.paso, 3), 1.0, 73, 1), 0.35), (golpe_grave(42, 1.2, 5), 0.5)), c.linea(tremolo, ("r/8 D4/2! C#4/6!",), 0.45)],
        "EliteVencido": lambda: [c.linea(tremolo, ("C#5/2! A4/2 G#4/2 F4/2 F#4/8!",)), c.ritmo(lambda v, k: iv.chasquido(v, k), "..x...x.....x...", 0.3), c.golpes(8, (iv.contrabajo(30, 0.9, 1.0, 2), 0.55), (iv.escobilla(0.9, 2, 0.4), 0.25))],
    }


def jefe_nervioso(c):
    return {
        "Victoria": lambda: [c.linea(GUITARRA, ("E4/1! E4/1 E4/1 B4/1 G4/2! B4/2 E5/2! G5/2 B5/4!", "E5/10! r/6")), c.linea(surf, ("E5/1! E5/1 E5/1 E5/1 G5/1! G5/1 G5/1 G5/1 B5/1! B5/1 B5/1 B5/1 E6/1! E6/1 E6/1 E6/1", ""), 0.35, 0.25), c.linea(PUA, ("E2/4! G2/4! A2/4! B2/4!", "E2/10! r/6"), 0.45), c.ritmo(lambda v, k: im.caja_banda(v, k % 5), "....X.......XXXX", 0.4), c.golpes(16, (im.bombo_banda(1.0, 1), 0.7), (_plato(), 0.45), (im.descarga(1.0, 1, 0.8), 0.35))],
        "Entrada": lambda: [c.hasta(_reves(c.compas, 1), 0.45), c.hasta(iv.haz(round(c.compas, 3), 1.0, -0.8, 0.2, 52), 0.35), c.linea(PUA, ("E2/1! E2/1 E2/1 r/5 E2/1! E2/1 E2/1 r/1 Bb2/1! Bb2/1 Bb2/1 r/1",), 0.55), c.ritmo(lambda v, k: im.caja_banda(v, k % 5), "x...x...x.x.xxxx", 0.38, crece=0.6), c.golpes(16, (golpe_grave(40, 1.6, 3), 1.0), (iv.mordisco(1.0, 1), 0.7), (_plato(1.0, 2), 0.45), (im.descarga(1.0, 2, 0.9), 0.4))],
        "Minijefe_Victoria": lambda: [c.linea(surf, ("E5/1! E5/1 G5/1! G5/1 B5/1! B5/1 E6/1! E6/1 E6/8!", "r/16")), c.linea(PUA, ("r/8 E2/8!", "r/16"), 0.45), c.golpes(8, (im.bombo_banda(1.0, 2), 0.6), (_plato(0.9, 3), 0.38), (im.descarga(0.9, 3, 0.6), 0.28))],
    }


def rinon(c):
    return {
        "Victoria": lambda: [c.linea(vidrio, ("B4/2! D5/2 F#5/2 B5/2 A5/2! B5/2 C#6/2 F#6/2", "D6/4! B5/4 r/8")), c.acorde(copa, "B4 D5 F#5", 16, 14, 0.36), c.golpes(16, (im.golpe_sumergido(1.0, 1, 35), 0.6), (im.gota(83, 1.0, 1), 0.35)), c.golpes(20, (im.gota(90, 0.9, 2), 0.3)), c.golpes(23, (im.gota(86, 0.8, 3), 0.25))],
        "Elite": lambda: [c.linea(vidrio, ("B4/2! C5/2 F5/4! r/8",)), c.golpes(8, (im.golpe_sumergido(1.0, 2, 29), 0.6), (golpe_grave(35, 1.2, 5), 0.4)), c.golpes(12, (im.tambor_agua(47, 0.9, 1), 0.4))],
        "EliteVencido": lambda: [c.linea(vidrio, ("F#6/2! D6/2 C#6/2 A5/2 B5/8!",)), c.acorde(copa, "B4 F#5", 8, 7, 0.34), c.golpes(8, (im.golpe_sumergido(0.9, 3, 35), 0.4), (im.gota(83, 0.9, 4), 0.3))],
    }


def bazo(c):
    return {
        "Victoria": lambda: [c.linea(SOPLO("hueso", 1), ("G5/3! F5/1 G5/2 Bb5/2 C6/4! D6/4", "G5/10! r/6")), c.acorde(coro, "G3 D4 G4 Bb4", 16, 14, 0.4), c.ritmo(lambda v, k: ic.tambor_ritual(34, v, k), "X..x..X...X..X..", 0.45), c.golpes(16, (ic.taiko(31, 1.0, 1), 0.7), (campana(55, 1, 1.0), 0.5), (ic.sonajero(1.0, 1, 0.5), 0.25))],
        "Elite": lambda: [c.linea(SOPLO("hueso", 1), ("G5/2! Ab5/2 Db5/4! r/8",)), c.golpes(8, (campana(43, 1, 1.0), 0.5), (ic.tierra(1.0, 1, 1.2), 0.45), (ic.taiko(29, 1.0, 2), 0.4)), c.golpes(4, (ic.murmullo(1.4, 0.9, 1), 0.3))],
        "EliteVencido": lambda: [c.linea(SOPLO("hueso", 1), ("D6/2! Bb5/2 C6/2 F5/2 G5/8!",)), c.acorde(coro, "G3 D4 Bb4", 8, 7, 0.36), c.golpes(8, (ic.tambor_ritual(31, 1.0, 3), 0.45), (campana(55, 1, 0.8), 0.3))],
    }


def corazon(c):
    return {
        "Victoria": lambda: [c.linea(gigante, ("E4/2! r/2 E4/2! r/2 B3/2! E4/2 G4/2! B4/2", "E4/4! r/12"), 0.55), c.linea(yunque, ("E5/2! r/2 E5/2! r/2 B4/2! E5/2 G5/2! B5/2", "E6/4! r/12"), 0.3, 0.2), c.acorde(herreros, "E3 B3 E4 G4", 16, 10, 0.4), c.linea(SOPLO("cuerno", 3), ("", "E3/12! r/4"), 0.4), c.golpes(16, (ic.martillo_pilon(1.0, 1), 0.7), (ic.taiko(28, 1.0, 1), 0.5), (im.lamina(0.9, 1, 1.8), 0.22)), c.golpes(22, (ic.temple(1.4, 0.9, 1), 0.25))],
        "Elite": lambda: [c.linea(gigante, ("E4/2! E4/2! Bb4/4! r/8",)), c.golpes(8, (ic.martillo_pilon(1.0, 2), 0.6), (golpe_grave(40, 1.0, 5), 0.4)), c.golpes(12, (ic.latido(1.0, 0), 0.5)), c.golpes(14, (ic.latido(0.8, 1), 0.4))],
        "EliteVencido": lambda: [c.linea(gigante, ("B4/2! G4/2 F#4/2 D4/2 E4/8!",)), c.acorde(herreros, "E3 B3 G4", 8, 5, 0.32), c.golpes(8, (ic.martillo_pilon(0.9, 3), 0.4), (ic.temple(1.0, 0.8, 2), 0.2))],
    }


def arterias(c):
    return {
        "Victoria": lambda: [c.linea(SOPLO("cuerno", 3), ("A3/3! A4/5! C5/2 E5/2 A4/4!", "A4/12! r/4")), c.linea(corto, ("A4/2! A4/1 A4/1 C5/2! C5/1 C5/1 E5/2! E5/1 E5/1 A5/2! A5/1 A5/1", ""), 0.4, 0.2), c.acorde(cuerdas, "A3 E4 A4 C5", 16, 15, 0.32), c.acorde(coro, "A3 E4 A4", 16, 13, 0.32), c.golpes(16, (ic.taiko(29, 1.0, 1), 0.7), (ic.taiko(33, 1.0, 2), 0.5), (_plato(), 0.38), (ic.aletazo(1.0, 1, 0.7), 0.4))],
        "Elite": lambda: [c.linea(SOPLO("cuerno", 2), ("A3/2! Bb3/2 Eb4/4! r/8",)), c.golpes(8, (ic.rugido(1.2, 1.0, 1, 31), 0.5), (ic.taiko(29, 1.0, 3), 0.5)), c.golpes(4, (ic.aletazo(1.0, 2, 0.5), 0.4)), c.golpes(12, (ic.taiko(33, 0.9, 4), 0.35))],
        "EliteVencido": lambda: [c.linea(SOPLO("cuerno", 2), ("E5/2! C5/2 B4/2 G4/2 A4/8!",)), c.acorde(cuerdas, "A3 E4 C5", 8, 7, 0.34), c.golpes(8, (ic.taiko(33, 0.9, 5), 0.45), (ic.aletazo(0.9, 3, 0.6), 0.3))],
    }


def jefe_circulatorio(c):
    return {
        "Victoria": lambda: [c.linea(SOPLO("chirimia", 2), ("G#5/3! B5/3 E5/2! G#5/2 B5/2 E6/4!", "E6/10! r/6")), c.acorde(coro, "E3 B3 E4 G#4", 16, 14, 0.42), c.ritmo(lambda v, k: ic.taiko((33, 38)[k % 2], v, k % 6), "X..X..X.X.x.xxxx", 0.45), c.golpes(16, (ic.taiko(28, 1.0, 1), 0.8), (_plato(), 0.4), (ic.martillo_pilon(1.0, 1), 0.4), (ic.herreros(40, 0.5, 1.0, "a", 1), 0.35))],
        "Entrada": lambda: [c.hasta(al_reves(ic.coro_ritual(52, 1.6, 1.0, "a", 1), c.compas), 0.5), c.linea(SOPLO("chirimia", 2), ("E5/3! F5/3 G#5/2! A5/1 B5/1 C6/1 D6/1 E6/4!",), 0.45), c.ritmo(lambda v, k: ic.taiko((33, 38, 36)[k % 3], v, k % 6), "X..X..X.X.X.XXXX", 0.5, crece=0.5), c.golpes(16, (golpe_grave(40, 1.6, 3), 1.0), (ic.herreros(40, 0.6, 1.0, "a", 2), 0.5), (ic.taiko(28, 1.0, 2), 0.7), (im.lamina(1.0, 2, 1.8), 0.25))],
        "Minijefe_Victoria": lambda: [c.linea(SOPLO("chirimia", 1), ("G#5/3! B5/3 E6/2! E6/8!", "r/16")), c.acorde(coro, "E3 B3 G#4", 8, 13, 0.4), c.golpes(8, (ic.taiko(28, 1.0, 3), 0.7), (_plato(0.9, 2), 0.32), (ic.herreros(40, 0.4, 1.0, "o", 1), 0.3))],
    }


def gran_trombo(c):
    return {
        "Victoria": lambda: [c.linea(SOPLO("cuerno", 3), ("D4/3! r/3 D4/1! F4/1 A4/2! D5/2 F5/4!", "D5/10! r/6")), c.linea(fibrina, ("D5/1! F5/1 A5/1 D6/1 F5/1! A5/1 D6/1 F6/1 A5/1! D6/1 F6/1 A6/1 D6/1! F6/1 A6/1 D6/1", ""), 0.35, 0.25), c.acorde(cuerdas, "D3 A3 D4 F4", 16, 15, 0.36), c.golpes(16, (ic.embolo(1.0, 1), 0.7), (bombo("industrial"), 0.6), (_plato(), 0.4), (gigante(62, 1, 1.0), 0.4)), c.golpes(20, (al_reves(ic.torrente(int(1.2 * SR), 9, 2, 1, 0.2), 1.0), 0.8))],
        "Entrada": lambda: [c.hasta(ic.rugido(round(c.compas, 3), 1.0, 2, 26)[::-1].copy(), 0.5), c.hasta(_reves(c.compas, 3), 0.35), c.linea(fibrina, ("D5/1! r/3 D5/1! F5/1 r/2 D5/1! F5/1 Ab5/1 r/1 D6/1! F6/1 Ab6/1 D6/1",), 0.45), c.ritmo(lambda v, k: bombo("industrial") * v, "X...X...X.X.XXXX", 0.5, crece=0.4), c.ritmo(lambda v, k: ic.latido(v, k % 2), "X.x.X.x.XxXxXxXx", 0.4), c.golpes(16, (golpe_grave(38, 1.6, 3), 1.0), (ic.embolo(1.0, 2), 0.8), (im.lamina(1.0, 1, 1.8), 0.3))],
    }


def paciente(c):
    return {
        "Victoria": lambda: [c.linea(SOPLO("chelo", 1), ("D4/6! C#4/2 F4/3! E4/1 A4/4!", "D4/12! r/4"), 0.6), c.linea(juguete, ("r/8 F5/2! A5/2 D6/4!", "A5/2! D6/2 r/12"), 0.35, 0.25), c.acorde(tubos, "D3 A3 D4 F4", 16, 14, 0.36), c.golpes(16, (bombo("liquid"), 0.5), (campana(50, 1, 0.9), 0.4))],
        "Elite": lambda: [c.linea(SOPLO("chelo", 1), ("D4/3! C#4/1 Ab3/4! r/8",), 0.6), c.golpes(8, (fi.campana_rajada(38, 1.0, 1), 0.55), (golpe_grave(38, 1.2, 5), 0.5)), c.golpes(12, (fi.celula(1.0, 1, 57), 0.4)), c.golpes(14, (fi.celula(1.0, 2, 62), 0.4))],
        "EliteVencido": lambda: [c.linea(SOPLO("chelo", 1), ("A4/2! F4/2 E4/2 C#4/2 D4/8!",), 0.6), c.acorde(tubos, "D3 A3 F4", 8, 7, 0.34), c.golpes(8, (campana(50, 1, 0.8), 0.3))],
    }


def fase1(c):
    return {"Entrada": lambda: [c.linea(juguete, ("D5/4! D5/2! C#5/2 D5/1! F5/1 D5/1 C#5/1 D5/0.5! F5/0.5 A5/0.5 F5/0.5 D5/0.5! F5/0.5 A5/0.5 D6/0.5",), 0.55), c.ritmo(lambda v, k: fi.celula(v, k % 10, 62 + k % 7), "X...X.X.XXXXXXXX", 0.45, crece=0.4), c.hasta(fi.portal(round(c.compas, 3), 1.0, 1, 50), 0.4), c.golpes(16, (golpe_grave(38, 1.6, 3), 1.0), (fi.campana_rajada(50, 1.0, 1), 0.4), (fi.celula(1.0, 3, 50), 0.6), (_plato(0.9), 0.3))]}


def fase2(c):
    return {"Entrada": lambda: [c.linea(podrida, ("D3/2! C#3/1 D3/1 F3/2 D3/2 G#3/4! A3/2 C#4/2",), 0.5), c.hasta(fi.metal_al_reves(56, round(c.compas, 3), 1.0, 1), 0.5), c.hasta(fi.portal(round(c.compas, 3), 1.0, 2, 56), 0.35), c.ritmo(lambda v, k: ic.huesos(v, k % 8), "x..x..x.x.x.xxxx", 0.4, crece=0.5), c.golpes(16, (golpe_grave(38, 1.6, 3), 1.0), (podrida(26, 0.9, 1.0), 0.5), (iv.mordisco(1.0, 2), 0.45), (_plato(1.0, 2), 0.35))]}


def fase3(c):
    return {"Entrada": lambda: [c.linea(tubos, ("D4/4! C4/4 Bb3/4 A3/4",), 0.5), c.linea(SOPLO("cuerno", 3), ("D3/4! C3/4 Bb2/4 A2/4",), 0.45), c.hasta(ir.redoble_timbal(round(c.compas, 3), 1.0, 45, 1), 0.5), c.hasta(ir.plato_crece(round(c.compas, 3), 1.0, 1), 0.45), c.golpes(16, (golpe_grave(38, 1.6, 3), 1.0), (coro(50, 1.4, 1.0), 0.4), (coro(57, 1.4, 1.0), 0.35), (tubos(38, 1.4, 1.0), 0.4), (ic.taiko(26, 1.0, 1), 0.7), (im.lamina(1.0, 1, 2.0), 0.28))]}


def fase4(c):
    return {"Entrada": lambda: [c.linea(roto, ("D5/4! C#5/4 C5/4 B4/4",), 0.45), c.linea(SOPLO("chelo", 2), ("D4/4! C#4/4 C4/4 B3/4",), 0.45), c.hasta(fi.necrosis(round(c.compas, 3), 1.0, 1), 0.45), c.hasta(_reves(c.compas, 1), 0.35), c.ritmo(lambda v, k: im.caja_banda(v, k % 5), "x...x...x.x.xxxx", 0.38, crece=0.6), c.ritmo(lambda v, k: ic.latido(v, k % 2), "X..x...X..x.X..x", 0.4), c.golpes(16, (golpe_grave(38, 1.6, 3), 1.0), (PUA_BAJA(), 0.5), (_plato(1.0, 2), 0.45), (im.descarga(1.0, 1, 0.9), 0.35), (im.bombo_banda(1.0, 1), 0.6))]}


def PUA_BAJA():
    return im.guitarra_distorsionada(38, 1.2, 1.0, (0, 7, 12), 0.0, 0.0, 2, 0.0)


# ================================================================ los jefes de cada nivel: su Entrada y su Victoria

def doce(*compases):
    """Una frase escrita en corcheas de 12/8 (doce por compás), pasada a dieciseisavos."""
    return tuple(re.sub(r"/(\d+(?:\.\d+)?)", lambda m: f"/{float(m[1]) * 4 / 3:.7f}", t) for t in compases)


gruñe = lambda m, d, v: ic.coro_ritual(m, d, v, "a", m % 3, 0.04, None, 0.6, 5)
garganta = lambda m, d, v: ic.garganta(m, d, v, m % 4, (6, 8, 9))
bandoneon = lambda m, d, v: ij.bandoneon(m, d, v, m % 3)
jarana = lambda m, d, v: ij.jarana(m, max(d, 0.25), v, m % 4, m % 5)
enjambre = lambda m, d, v: ij.enjambre(m, d, v, m % 3)
diente = lambda m, d, v: id_.diente(m, v, m % 4)
pellizco = lambda m, d, v: id_.pizzicato(m, v, m % 3)
suena_doce = lambda c, *a, **k: ritmo(c.bpm * 0.75, *a, **k)      # el patrón, en corcheas de 12/8


def sarro(c):
    return {
        "Entrada": lambda: [c.linea(gruñe, ("F3/3! F3/1 C3/3! C3/1 F3/2! Ab3/2 C4/2! E4/2",), 0.55), c.linea(piedra, ("F4/3! F4/1 C4/3! C4/1 F4/2! Ab4/2 C5/2! E5/2",), 0.35, 0.2), c.hasta(id_.carraca(round(c.compas, 3), 1.0, 8, 44, 1), 0.3), c.ritmo(lambda v, k: id_.roca(v, k % 5), "X...X...X.X.XXXX", 0.42, crece=0.6),
                            c.golpes(16, (golpe_grave(41, 1.6, 3), 1.0), (id_.porton(1.0, 1, 29), 0.7), (id_.roca(1.0, 2), 0.6), (id_.muela(1.0, 1), 0.4))],
        "Victoria": lambda: [c.linea(clave, ("F4/2! Ab4/2 C5/2 F5/2 Ab5/1! G5/1 F5/1 E5/1 F5/2! C5/2", "F5/2! A5/2 F5/4! r/8")), c.ritmo(lambda v, k: id_.colmillo(v, k % 4), "x.x.x.xxX.X.XXXX", 0.3), c.acorde(organillo, "F3 C4 F4 A4", 16, 12, 0.34),
                             c.golpes(16, (id_.roca(1.0, 4), 0.6), (id_.porton(1.0, 2, 29), 0.6)), c.golpes(18, (id_.roca(0.9, 1), 0.4, -0.4)), c.golpes(20, (id_.roca(0.8, 3), 0.35, 0.4)), c.golpes(23, (id_.resorte(0.8, 1, 65), 0.2))],
    }


def bezoar(c):
    return {
        "Entrada": lambda: [c.hasta(ij.rueda(round(c.compas, 3), 1.0, 1), 0.6), c.linea(SOPLO("fagot", 2), doce("G3/1! A3/1 Bb3/1 D4/3! G3/1! Bb3/1 D4/1 F#4/3!"), 0.5), suena_doce(c, lambda v, k: im.tambor_hueco(33, v, k % 4), "X..x..X..XXX", 0.45, crece=0.5),
                            c.golpes(16, (golpe_grave(43, 1.6, 3), 1.0), (ij.nam(1.0, 1), 0.75), (im.tambor_hueco(26, 1.0, 1), 0.6), (im.lamina(1.0, 2, 1.8), 0.25))],
        "Victoria": lambda: [c.linea(organillo, doce("G4/1! A4/1 B4/1 D5/3! G5/1! F#5/1 E5/1 D5/3", "G5/3! B5/3 r/6")), c.linea(SOPLO("fagot", 2), doce("G3/3! D3/3 G3/3! D3/3", "G3/9! r/3"), 0.45, -0.2), suena_doce(c, lambda v, k: id_.quijada(v, k % 5, 0.3), "X..x..X.xXXX", 0.3), c.acorde(tubo, "G3 D4 G4 B4", 16, 13, 0.34),
                             c.golpes(16, (im.tambor_hueco(26, 1.0, 2), 0.7), (id_.zambullida(1.0, 1), 0.4), (im.lamina(0.9, 1, 1.8), 0.25)), c.golpes(20, (id_.semillas(0.9, 1, 0.3), 0.3)), c.golpes(24, (id_.huevo(0.8, 2), 0.25))],
    }


def tenia(c):
    return {
        "Entrada": lambda: [c.linea(bandoneon, ("E5/2! D#5/2 D5/2 C#5/2 C5/2! B4/2 A4/2 G#4/2",), 0.55), c.linea(pellizco, ("E3/2! r/2 E3/2! r/2 E3/2! r/2 E3/2! r/2",), 0.4, -0.2), c.ritmo(lambda v, k: id_.palo(v, k % 3, 91), "x..x..x.x.x.xxxx", 0.25, crece=0.6), c.hasta(id_.latigo(0.6, 1.0, 1), 0.5),
                            c.golpes(16, (golpe_grave(45, 1.6, 3), 1.0), (im.tambor_hueco(33, 1.0, 1), 0.5), (id_.muela(1.0, 2), 0.4)), c.acorde(bandoneon, "A3 E4 A4 C5", 16, 2, 0.5), c.golpes(16, (id_.cascabel(1.2, 1.0, 1), 0.3))],
        "Victoria": lambda: [c.linea(bandoneon, ("A4/2! C5/2 E5/2 A5/2 G#5/2! E5/2 B5/2 r/2", "")), c.acorde(bandoneon, "E3 B3 D4 G#4", 14, 1.6, 0.5), c.acorde(bandoneon, "A3 E4 A4 C#5", 16, 2.5, 0.6), c.linea(clave, ("r/8 G#5/1! A5/1 B5/1 C#6/1 D6/1! E6/1 r/2", "A5/3! r/13"), 0.35, 0.25),
                             c.ritmo(lambda v, k: id_.palo(v, k % 3, 91), "x..x..x.x.xx....", 0.25), c.golpes(14, (im.tambor_hueco(33, 0.9, 2), 0.5)), c.golpes(16, (im.tambor_hueco(26, 1.0, 1), 0.7), (id_.muela(1.0, 1), 0.4), (id_.reja(0.9, 1, 0.8), 0.25))],
    }


def lombriz(c):
    return {
        "Entrada": lambda: [c.hasta(id_.reptar(round(c.compas, 3), 1.0, 1), 0.5), c.linea(SOPLO("serpenton", 3), ("C4/2! G4/2 Eb4/2 C4/2 Db4/2! Ab4/2 F4/1! G4/1 Ab4/1 B4/1",), 0.55), c.linea(barro, ("C3/4! C3/4! Db3/4! Db3/4!",), 0.45, -0.2), c.ritmo(lambda v, k: id_.tambor_cueva(29, v, k % 4), "X...X...X.X.XXXX", 0.45, crece=0.6),
                            c.golpes(16, (golpe_grave(36, 1.6, 3), 1.0), (id_.tambor_cueva(24, 1.0, 1), 0.7), (id_.muela(1.0, 1), 0.5), (im.lamina(1.0, 2, 2.0), 0.35), (id_.lodo(1.0, 1), 0.4))],
        "Victoria": lambda: [c.linea(SOPLO("serpenton", 3), ("C4/2! G4/2 Eb4/2 C4/2 F4/2! Ab4/2 G4/4!", "C5/8! r/8")), c.linea(piedra, ("C5/1! G5/1 E5/1 C5/1 F5/1! C6/1 A5/1 F5/1 G5/1! D6/1 B5/1 G5/1 G5/1! B5/1 D6/1 G6/1", "C6/4! r/12"), 0.35, 0.25), c.acorde(tubo, "C3 G3 C4 E4", 16, 14, 0.4), c.ritmo(lambda v, k: im.tambor_hueco(31, v, k % 4), "X..x..X.X.x.xxxx", 0.42),
                             c.golpes(16, (id_.tambor_cueva(24, 1.0, 2), 0.8), (id_.gong(36, 1.0, 1, 4.0), 0.4), (im.lamina(1.0, 1, 1.8), 0.25)), c.golpes(21, (id_.lodo(1.0, 3), 0.4))],
    }


def lombriz_huye(c):
    return {
        "Entrada": lambda: [c.linea(marimba, doce("B4/2! F#5/1 D5/2 B4/1 C#5/1! D5/1 E5/1 F#5/1 G#5/1 A#5/1"), 0.55), c.hasta(id_.reptar(round(c.compas, 3), 1.0, 2), 0.35), suena_doce(c, lambda v, k: id_.corteza(v, k % 5, "abierto" if v > 0.8 else "seco"), "X..x..X.xXXX", 0.4, crece=0.5),
                            c.golpes(16, (golpe_grave(35, 1.4, 3), 0.9), (id_.tronco(35, 1.0, 1), 0.7), (id_.zambullida(1.0, 1), 0.4), (id_.cascabel(1.0, 1.0, 1), 0.3))],
        "Victoria": lambda: [c.linea(marimba, doce("B4/1! D5/1 F#5/1 B5/1! F#5/1 D5/1 E5/1! G#5/1 B5/1 E6/1! D6/1 C#6/1", "B5/6! r/6")), c.linea(SOPLO("zampona", 2), doce("r/6 G#5/3! C#6/3", "D#6/9! r/3"), 0.4, 0.2), suena_doce(c, lambda v, k: id_.corteza(v, k % 5, "abierto" if v > 0.8 else "seco"), "X.xx.xX.xX.x", 0.35), c.acorde(arpa, "B3 F#4 B4 D#5", 16, 12, 0.36, rasga=0.03),
                             c.golpes(16, (id_.tronco(35, 1.0, 2), 0.7), (id_.muela(1.0, 1), 0.3)), c.golpes(20, (id_.reptar(1.2, 0.9, 3), 0.3)), c.golpes(24, (id_.zambullida(0.9, 2), 0.35))],
    }


def rinovirus(c):
    return {
        "Entrada": lambda: [c.linea(SOPLO("sordina", 1), ("Bb4/2! D5/1 F5/1 Bb5/4! r/8",), 0.55), c.golpes(6, (ir.aspira(round(10 * c.paso, 3), 1.0, 1), 0.6)), c.ritmo(lambda v, k: ir.caja_militar(v, k % 6), "X.xxX...xxxxxxxx", 0.32, crece=0.5),
                            c.golpes(16, (ir.estornudo(1.0, 1), 0.85), (golpe_grave(46, 1.4, 3), 0.9), (ir.platos_mano(1.0, 1, 2.0), 0.4), (ir.palmada_humeda(1.0, 2), 0.4))],
        "Victoria": lambda: [c.linea(SOPLO("trompeta", 3), ("Bb4/2! D5/1 F5/1 Bb5/4! A5/1! Bb5/1 C6/2 D6/4!", "Bb5/6! r/10")), c.linea(trombones, ("Bb3/4! F3/4 Eb3/4! F3/4", "Bb3/6! r/10"), 0.45, -0.2), c.acorde(cuerdas, "Bb3 F4 Bb4 D5", 16, 8, 0.3), c.ritmo(lambda v, k: ir.caja_militar(v, k % 6), "X.xxX.xxXxxxXxxx", 0.32), c.golpes(16, (ir.bombo_marcha(1.0, 1), 0.7), (ir.platos_mano(1.0, 2, 2.0), 0.4)),
                             c.golpes(23, (ir.estornudo(0.8, 3), 0.3)), c.golpes(26, (ir.armadura(0.9, 2), 0.2))],
    }


def reina(c):
    return {
        "Entrada": lambda: [c.linea(corto, ("G4/1! A4/1 B4/1 C5/1 D5/1! Eb5/1 F5/1 G5/1 G5/1! A5/1 B5/1 C6/1 D6/1! Eb6/1 F6/1 G6/1",), 0.5), c.hasta(ir.redoble_timbal(round(c.compas, 3), 1.0, 43, 1), 0.5), c.hasta(ir.plato_crece(round(c.compas, 3), 1.0, 1), 0.35), c.linea(trombones, ("G2/8! G3/4! B3/4!",), 0.45, -0.2),
                            c.golpes(16, (golpe_grave(36, 1.6, 3), 1.0), (ir.timbal(36, 1.0, 1), 0.7), (ir.platos_mano(1.0, 1, 2.2), 0.45), (ir.tos(1.0, 1), 0.5)), c.golpes(18, (ir.tos(0.9, 2), 0.35))],
        "Victoria": lambda: [c.linea(SOPLO("trompeta", 3), ("C5/3! C5/1 Eb5/3! D5/1 C5/2! E5/2 G5/2! B5/2", "C6/10! r/6")), c.linea(SOPLO("trompa", 3), ("C4/4! G4/4 Ab4/4! G4/4", "G4/10! r/6"), 0.42, -0.2), c.acorde(cuerdas, "C3 G3 C4 E4", 16, 15, 0.36), c.linea(SOPLO("flauta", 1), ("", "r/4 E6/4!^ C6/4 r/4"), 0.3, 0.3),
                             c.golpes(16, (ir.timbal(36, 1.0, 2), 0.7), (ir.platos_mano(1.0, 1, 2.2), 0.4), (im.soplo(1.6, True, 1.0, 1), 0.4))],
    }


def colmena(c):
    return {
        "Entrada": lambda: [c.linea(enjambre, ("F#5/1! F#5/1 A5/1 F#5/1 E5/2! r/2 G5/1! G5/1 B5/1 G5/1 C#6/1! D6/1 E6/1 F6/1",), 0.5), c.linea(enjambre, ("r/4 F#4/1! F#4/1 A4/1 F#4/1 E4/2! r/2 G4/1! G4/1 B4/1 G4/1",), 0.4, 0.4), c.hasta(ij.nave(42, round(c.compas, 3), 1.0, 1)[::-1].copy(), 0.4), c.golpes(0, (ij.radar(1.0, 1), 0.3)), c.golpes(8, (ij.radar(1.0, 2), 0.3)),
                            c.ritmo(lambda v, k: caja("house", k % 4) * v, "x...x...x.x.xxxx", 0.35, crece=0.6), c.golpes(16, (golpe_grave(42, 1.6, 3), 1.0), (ij.nave(30, 1.2, 1.0, 2), 0.6), (_plato(1.0, 2), 0.4), (im.golpe_aire(1.0, 1), 0.4))],
        "Victoria": lambda: [c.linea(SOPLO("trompeta", 3), ("F#4/2! A4/2 C#5/2 F#5/2 E5/2! F#5/2 A5/2! C#6/2", "A#5/10! r/6")), c.linea(rueda, ("F#3/1! F#3/1 F#4/1 F#3/1 F#3/1! F#3/1 A3/1 F#3/1 D3/1! D3/1 D4/1 D3/1 E3/1! E3/1 G#3/1 B3/1", ""), 0.4), c.linea(trombones, ("", "F#3/10! r/6"), 0.45, -0.2), c.linea(trombones, ("", "C#4/10! r/6"), 0.4, 0.2),
                             c.golpes(16, (ir.timbal(42, 1.0, 1), 0.7), (_plato(), 0.42), (bombo("psy"), 0.6)), c.golpes(17, (al_reves(ij.nave(54, 1.4, 1.0, 1)), 0.0), (ij.zumbido_dron(1.6, 0.9, 1), 0.25))],
    }


def absceso(c):
    return {
        "Entrada": lambda: [c.linea(SOPLO("fagot", 2), ("F#4/1! G4/1 F#4/1 G4/1 F#4/2! r/2 D4/1! C#4/1 D4/1 C#4/1 F#4/1! G4/1 A#4/1 C#5/1",), 0.55), *[c.golpes(p, (id_.palo(1.0, k, 72), 0.55), (id_.tronco(38, 0.9, k), 0.4)) for k, p in enumerate((6, 7, 14, 15))], c.hasta(ir.redoble_timbal(round(8 * c.paso, 3), 1.0, 42, 2), 0.45), c.hasta(cuerdas(66, round(c.compas, 3), 0.8)[::-1].copy(), 0.25),
                            c.golpes(16, (golpe_grave(35, 1.6, 3), 1.0), (ir.bombo_marcha(1.0, 1), 0.7), (ir.platos_mano(1.0, 1, 2.0), 0.45), (ij.susto(1.0, 2), 0.45))],
        "Victoria": lambda: [c.linea(SOPLO("trompeta", 3), ("B4/2! B4/1 B4/1 D5/2! F#5/2 E5/2! F#5/2 G5/2 A#5/2", "B5/10! r/6")), c.linea(SOPLO("trompa", 3), ("B3/4! F#4/4 G4/4! F#4/4", "D#4/10! r/6"), 0.42, -0.2), c.ritmo(lambda v, k: ir.caja_militar(v, k % 6), "X.xxX.xxXxxxXxxx", 0.35), c.acorde(cuerdas, "B3 F#4 B4 D#5", 16, 14, 0.32),
                             c.golpes(16, (ir.bombo_marcha(1.0, 2), 0.7), (ir.platos_mano(1.0, 2, 2.0), 0.4), (ir.espada(0.9, 1, 0.9), 0.2))],
    }


def poliovirus(c):
    return {
        "Entrada": lambda: [c.linea(GUITARRA, ("F#4/1! A4/1 G#4/1 B4/1 A4/1! C#5/1 B4/1 D5/1 C#5/1! E5/1 D5/1 F#5/1 E5/1! G#5/1 F5/1! G#5/1",), 0.5), c.linea(PUA, ("F#2/2! F#2/2! D2/2! D2/2! B2/2! B2/2! C#3/1! C#3/1 C#3/1! C#3/1",), 0.5, -0.2), c.hasta(_reves(c.compas, 1), 0.4), c.ritmo(lambda v, k: im.caja_banda(v, k % 5), "x...x...x.x.xxxx", 0.38, crece=0.6),
                            c.golpes(16, (golpe_grave(42, 1.6, 3), 1.0), (im.bombo_banda(1.0, 1), 0.6), (_plato(1.0, 2), 0.45), (im.descarga(1.0, 1, 0.9), 0.45))],
        "Victoria": lambda: [c.linea(GUITARRA, ("E4/2! A4/2 C#5/2 E5/2 D5/2! C#5/2 B4/2 G#4/2", "A5/10! r/6")), c.linea(organo, ("A4/4! E5/4 F#5/4! E5/4", "C#5/12! r/4"), 0.35, 0.2), c.linea(PUA, ("A2/4! C#3/4! D3/4! E3/4!", "A2/10! r/6"), 0.45), c.ritmo(lambda v, k: im.caja_banda(v, k % 5), "....X.......XXXX", 0.4), c.ritmo(lambda v, k: im.bombo_banda(v, k % 4), "X.....X.X.X.....", 0.5),
                             c.golpes(16, (im.bombo_banda(1.0, 2), 0.7), (_plato(), 0.45), (im.descarga(0.9, 2, 0.7), 0.25))],
    }


def toxoplasma(c):
    return {
        "Entrada": lambda: [c.linea(cajita, ("D5/4! D5/4! D5/4! r/4",), 0.6), c.linea(pellizco, ("D3/4! D3/4! D3/4! r/4",), 0.5, -0.2), *[c.golpes(p, (id_.palo(1.0, 1, 72), 0.4)) for p in (0, 4, 8)], c.hasta(iv.haz(round(8 * c.paso, 3), 1.0, -0.8, 0.4, 62), 0.4), c.golpes(12, (ij.risita(1.0, 1), 0.5)),
                            c.golpes(16, (golpe_grave(38, 1.6, 3), 1.0), (ij.susto(1.0, 1), 0.7), (im.descarga(1.0, 2, 0.8), 0.35), (_plato(1.0, 1), 0.35))],
        "Victoria": lambda: [c.linea(cajita, ("D6/2! A5/2 F5/2 D5/2 G#5/1! A5/1 r/2 C#6/1! D6/1 r/2", "D6/2! r/2 A5/2! r/2 D5/2! r/6")), c.linea(limpia, ("D4/4! A3/4 Bb3/4! A3/4", "D4/8! r/8"), 0.4, -0.2), c.ritmo(lambda v, k: iv.chasquido(v, k), "....x.......x...", 0.32), c.acorde(digital, "D3 A3 D4 F#4", 16, 12, 0.32), c.golpes(16, (im.bombo_banda(0.9, 1), 0.6), (iv.contrabajo(38, 1.2, 1.0, 1), 0.6)),
                             *[c.golpes(p, (id_.palo(0.9, k % 3, 84 - 5 * k), 0.3, (-0.4, 0.4)[k % 2])) for k, p in enumerate((20, 21, 22, 24, 27))], c.golpes(28, (id_.cruje(0.8, 1, 0.7), 0.2))],
    }


def epstein(c):
    return {
        "Entrada": lambda: [c.linea(SOPLO("chelo", 2), ("G3/2! C4/2 Eb4/2 G4/2 C5/4!^ B4/4",), 0.6), c.linea(coro, ("C3/8! G3/8!",), 0.35, 0.2), c.ritmo(lambda v, k: ic.huesos(v, k % 8), "x..x..x...x.x.xx", 0.35, crece=0.4), c.ritmo(lambda v, k: ic.tambor_ritual(34, v, k % 6), "X..X..X.X.X.XXXX", 0.4, crece=0.5), c.golpes(12, (ij.beso(1.0, 1), 0.6)),
                            c.golpes(16, (golpe_grave(36, 1.6, 3), 0.95), (ic.taiko(31, 1.0, 1), 0.7), (campana(48, 1, 1.0), 0.45), (ic.coro_ritual(36, 1.2, 1.0, "a", 1, 0.03), 0.4))],
        "Victoria": lambda: [c.linea(SOPLO("chelo", 2), ("G4/3! F4/1 Eb4/2 C4/2 Ab4/2! G4/2 F4/2 D4/2", "E4/10! r/6"), 0.6), c.linea(SOPLO("hueso", 1), ("", "r/2 G5/2! C6/2 E6/6! r/4"), 0.35, 0.25), c.acorde(coro, "C3 G3 C4 E4", 16, 14, 0.38), c.ritmo(lambda v, k: ic.tambor_ritual(34, v, k % 6), "X..x..X...X..X..", 0.4), c.golpes(16, (ic.taiko(31, 1.0, 2), 0.65), (campana(60, 1, 0.9), 0.35)), c.golpes(24, (ij.beso(0.8, 2), 0.25))],
    }


def cruzi(c):
    return {
        "Entrada": lambda: [c.linea(SOPLO("trompeta", 2), doce("A4/3! E5/3! C5/2! D5/2 G#5/2"), 0.5), c.linea(jarana, doce("A3/3! A3/3! A3/2! B3/2! E3/2!"), 0.5, -0.2), c.acorde(jarana, "E4 A4 C5", 0, 4, 0.35, rasga=0.008), c.acorde(jarana, "E4 A4 C5", 4, 4, 0.35, rasga=0.008), c.hasta(ic.rugido(round(c.compas, 3), 1.0, 1, 33), 0.4), suena_doce(c, lambda v, k: ic.taiko((33, 38, 36)[k % 3], v, k % 6), "X..X..X.XXXX", 0.45, crece=0.5),
                            c.golpes(16, (golpe_grave(33, 1.6, 3), 1.0), (ic.taiko(28, 1.0, 1), 0.7), (ic.llamarada(1.4, 1.0, 1), 0.5), (ic.aletazo(1.0, 1, 0.6), 0.4))],
        "Victoria": lambda: [c.linea(SOPLO("trompeta", 2), doce("A4/3! E5/3! C5/2! D5/2 E5/2", "A5/9! r/3")), c.linea(SOPLO("cuerno", 3), doce("A3/3! E4/3! F4/3! G#4/3", "C#4/9! r/3"), 0.42, -0.2), c.linea(arpa, doce("A3/1! C4/1 E4/1 A4/1! C5/1 E5/1 F5/1! D5/1 A4/1 E5/1! G#5/1 B5/1", ""), 0.4, 0.25), c.acorde(jarana, "A3 E4 A4 C#5", 16, 6, 0.5, rasga=0.012), suena_doce(c, lambda v, k: id_.palo(v, k % 3, 79), "x.xx.xX.X.X.", 0.3),
                             c.golpes(16, (ic.taiko(28, 1.0, 2), 0.7), (_plato(), 0.38)), c.golpes(20, (ic.latido(1.0, 0), 0.5)), c.golpes(21.5, (ic.latido(0.8, 1), 0.4)), c.golpes(26, (ic.latido(1.0, 0), 0.4)), c.golpes(27.5, (ic.latido(0.8, 1), 0.3))],
    }


def ateroma(c):
    return {
        "Entrada": lambda: [c.golpes(0, (ij.bostezo(round(10 * c.paso, 3), 1.0, 1), 0.55)), c.linea(SOPLO("cuerno", 3), ("r/6 F#3/2! A3/2^ C#4/2^ C4/2! F4/2",), 0.5), c.hasta(im.presion(round(8 * c.paso, 3), 1.0, 1), 0.35), c.ritmo(lambda v, k: ic.taiko((33, 38)[k % 2], v, k % 6), "X.......X.X.XXXX", 0.42, crece=0.5),
                            c.golpes(16, (golpe_grave(30, 1.8, 3), 1.0), (ic.martillo_pilon(1.0, 1), 0.7), (ij.grieta(1.0, 1), 0.35), (ic.herreros(42, 0.6, 1.0, "o", 1), 0.4), (id_.zambullida(1.0, 1), 0.3))],
        "Victoria": lambda: [c.linea(SOPLO("cuerno", 3), ("F#3/3! A3/1 C#4/3! E4/1 D4/2! C#4/2 G#3/2! C#4/2", "F#4/10! r/6")), c.linea(fibrina, ("F#5/1! A5/1 C#6/1 A5/1 F#5/1! A5/1 C#6/1 E6/1 D6/1! F#6/1 D6/1 A5/1 C#6/1! F6/1 C#6/1 G#5/1", ""), 0.32, 0.25), c.acorde(coro, "F#3 C#4 F#4 A#4", 16, 14, 0.38), c.golpes(16, (ic.taiko(28, 1.0, 1), 0.7), (_plato(), 0.35), (gigante(66, 1, 0.9), 0.3)),
                             c.golpes(18, (al_reves(ic.torrente(int(1.4 * SR), 9, 2, 1, 0.3), 1.2), 0.35)), c.golpes(25, (ij.bostezo(0.9, 0.7, 2), 0.2))],
    }


def proteus(c):
    return {
        "Entrada": lambda: [c.linea(vidrio, ("A4/1! B4/1 C#5/1 D5/1 E5/1! F#5/1 G5/1 A5/1 A5/1! B5/1 C#6/1 D6/1 E6/1! F#6/1 G6/1 A6/1",), 0.45), c.linea(SOPLO("chelo", 2), ("A2/8! C#3/4! E3/4!",), 0.5, -0.2), c.ritmo(lambda v, k: im.yunque((93, 90)[k % 2], v, k % 3, 0.35), "X...X...X.X.XXXX", 0.25, crece=0.6), c.ritmo(lambda v, k: im.tambor_agua((45, 50)[k % 2], v, k % 4), "X...X...X.X.XXXX", 0.35, crece=0.6),
                            c.golpes(16, (golpe_grave(38, 1.6, 3), 0.95), (ij.cristal(1.0, 1), 0.55), (campana(62, 1, 1.0), 0.4), (im.golpe_sumergido(1.0, 1, 33), 0.6), (_plato(0.9, 1), 0.25))],
        "Victoria": lambda: [c.linea(vidrio, ("A5/2! G5/1 F#5/1 E5/2! F#5/2 D5/2! F#5/2 A5/2! C#6/2", "D6/4! A5/2 F#5/2 r/8")), c.linea(corto, ("D4/2! A4/2 C#4/2 A4/2 B3/2! F#4/2 A3/2! E4/2", "D4/2! r/14"), 0.4, -0.2), c.acorde(copa, "D4 A4 D5 F#5", 16, 14, 0.34), c.acorde(coro, "D3 A3 D4", 16, 12, 0.28), c.golpes(16, (im.golpe_sumergido(1.0, 2, 33), 0.6), (ij.cristal(1.0, 3), 0.4)),
                             c.golpes(19, (ij.cristal(0.9, 4), 0.35, -0.4)), c.golpes(22, (ij.cristal(0.8, 2), 0.3, 0.4)), c.golpes(26, (im.gota(86, 0.8, 3), 0.25))],
    }


def calculo(c):
    return {
        "Entrada": lambda: [*[c.golpes(p, (ic.martillo_pilon(1.0, k), 0.55 + 0.1 * k), (ic.taiko(28, 1.0, k), 0.6), (id_.roca(1.0, k), 0.35)) for k, p in enumerate((0, 5, 10))], c.linea(garganta, ("Bb2/5! Gb2/5! F2/6!",), 0.55), c.linea(SOPLO("cuerno", 3), ("Bb2/5! Gb3/5! A3/6!",), 0.45, -0.2), c.hasta(ij.rueda(round(8 * c.paso, 3), 1.0, 2), 0.4),
                            c.golpes(16, (golpe_grave(34, 1.8, 3), 1.0), (ic.martillo_pilon(1.0, 4), 0.7), (ic.taiko(26, 1.0, 1), 0.7), (gigante(58, 1, 1.0), 0.4), (ij.grieta(1.0, 2), 0.3))],
        "Victoria": lambda: [c.linea(SOPLO("cuerno", 3), ("Bb3/4! F4/4! Gb4/4! Eb4/2 F4/2", "Bb4/10! r/6")), c.linea(piedra, ("Bb5/1! F5/1 D5/1 F5/1 Bb5/1! F5/1 D5/1 F5/1 Gb5/1! Eb5/1 Bb4/1 Eb5/1 F5/1! A5/1 C6/1 F6/1", "Bb5/3! F5/2 D5/2 Bb4/2 r/7"), 0.35, 0.25), c.acorde(coro, "Bb2 F3 Bb3 D4", 16, 14, 0.4), c.golpes(16, (ic.taiko(26, 1.0, 2), 0.7), (ij.grieta(1.0, 3), 0.5), (id_.roca(1.0, 1), 0.5)),
                             *[c.golpes(p, (id_.roca(0.9 - 0.08 * k, k % 5), 0.35 - 0.04 * k, (-0.5, 0.5)[k % 2])) for k, p in enumerate((18, 19.5, 21, 23.5, 26))], c.golpes(27, (im.gota(82, 0.9, 1), 0.25))],
    }


CASAS = {      # la clave del nivel en el juego: (bpm, sus remates)
    "Digestivo_Estomago": (128, estomago), "Digestivo_Boca": (124, boca), "Digestivo_IntestinoDelgado": (126, delgado), "Digestivo_IntestinoGrueso": (130, grueso), "Digestivo_Jefe": (134, jefe_digestivo),
    "Respiratorio_Nariz": (136, nariz), "Respiratorio_Traquea": (138, traquea), "Respiratorio_Pulmones": (138, pulmones), "Respiratorio_Amigdalas": (136, amigdalas), "Respiratorio_Jefe": (145, jefe_respiratorio),
    "Nervioso_Medula": (172, medula), "Nervioso_Cerebro": (174, cerebro), "Nervioso_Hipocampo": (174, hipocampo), "Nervioso_Ojo": (160, ojo), "Nervioso_Jefe": (176, jefe_nervioso),
    "Circulatorio_Rinon": (108, rinon), "Circulatorio_Bazo": (112, bazo), "Circulatorio_Corazon": (136, corazon), "Circulatorio_ArteriasVenas": (124, arterias), "Circulatorio_Jefe": (140, jefe_circulatorio), "Circulatorio_GranTrombo": (130, gran_trombo),
    "Digestivo_Sarro": (104, sarro), "Digestivo_Bezoar": (122, bezoar), "Digestivo_Tenia": (132, tenia), "Digestivo_Lombriz_Huye": (144, lombriz_huye), "Digestivo_Lombriz": (156, lombriz),
    "Respiratorio_RinovirusCornete": (160, rinovirus), "Respiratorio_TosFerina": (126, reina), "Respiratorio_Colmena": (152, colmena), "Respiratorio_Absceso": (144, absceso),
    "Nervioso_Poliovirus": (174, poliovirus), "Nervioso_Toxoplasma": (148, toxoplasma),
    "Circulatorio_EpsteinBarr": (112, epstein), "Circulatorio_TCruzi": (138, cruzi), "Circulatorio_Ateroma": (88, ateroma), "Circulatorio_ProteusColonia": (126, proteus), "Circulatorio_Calculo": (96, calculo),
    "Final_Paciente000": (160, paciente), "Final_Fase1": (132, fase1), "Final_Fase2": (142, fase2), "Final_Fase3": (146, fase3), "Final_Fase4": (174, fase4),
}


def _pide(clave):
    """Los remates que busca AdaptiveMusic.cs en la carpeta de cada canción."""
    if clave.endswith("_Jefe"):
        return "Entrada", "Victoria", "Minijefe_Victoria"
    if clave == "Circulatorio_GranTrombo" or set(CASAS[clave][1](casa(120))) == {"Entrada", "Victoria"}:      # el Gran Trombo y los jefes de cada nivel
        return "Entrada", "Victoria"
    return ("Entrada",) if clave.startswith("Final_Fase") else ("Victoria", "Elite", "EliteVencido")


PIDE = {clave: _pide(clave) for clave in CASAS}


def muestras(clave, archivo):
    """Lo que dura ese remate: los compases de la canción más su cola."""
    pasos, cola, _ = COLA[archivo]
    return int(pasos * 15 / CASAS[clave][0] * SR + cola * SR)


def hacer(clave):
    """{archivo: sonido} de esa canción."""
    bpm, f = CASAS[clave]
    return {archivo: suma(archivo, bpm, *partes()) for archivo, partes in f(casa(bpm)).items()}


def main():
    ap = argparse.ArgumentParser(description="Los remates de cada mundo")
    ap.add_argument("--mundo", help="solo uno: la clave del juego o el nombre de su función (boca, ojo…)")
    ap.add_argument("--en", type=Path, default=AQUI / "canciones", help="carpeta donde se dejan (dentro, una por nivel)")
    args = ap.parse_args()
    for clave, (bpm, f) in CASAS.items():
        if args.mundo and args.mundo not in (clave, f.__name__):
            continue
        carpeta = args.en / clave
        carpeta.mkdir(parents=True, exist_ok=True)
        for archivo, x in hacer(clave).items():
            guardar(carpeta / archivo, x, True)
        print(clave, "listo")


if __name__ == "__main__":
    sys.exit(main())
