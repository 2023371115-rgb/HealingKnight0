"""
OBRAS v7: el resto de la música de Healing Knight compuesta nota por nota, con la dirección que se aprobó en las 4
canciones de prueba (compositor_v7.py: Estómago, Pulmones, Médula, Arterias y venas).

Cada canción es una OBRA: su progresión (32 compases: Intro 4 · A 8 · B 8 · Clímax 8 · Resolución 4), su TEMA
escrito a mano y su estilo. Los ARREGLISTAS por género (sacados de las 4 aprobadas) escriben las 6 capas:
    acid (Digestivo) · trance / psy (Respiratorio) · neuro / liquid (Nervioso) · tribal / industrial (Circulatorio)
Lo que cambia de canción a canción (instrumento del tema, figuras de bajo, ambiente, batería…) va en 'op'.
Los jefes (jefe=True) suenan fuertes desde el compás 0 y doblan el tema desde la A.

PACIENTE 000 es una suite: un MOTIVO DEL HOMÚNCULO (Re-Mib-Re-Do#, una célula cromática que "crece") que muta
fase a fase, y el TEMA HEROICO (el del mapa: Re-Fa-La-Re-Do-La) que pelea contra él en la fase 4 y gana en Re MAYOR.
Una orquesta común (cuerdas, coro, metales, timbales y "células que se dividen") une las 5 canciones; el género de
cada fase pone el ritmo del órgano invadido.

Mismo BPM y tónica que la v5 de cada nivel: los remates (Victoria, Entrada, Elite…) siguen sirviendo, menos los de 4
canciones que cambiaron de escala (se rehacen con generar_musica_adaptativa.py --remates --rehacer).

Uso:
    python obras_v7.py --revisar                    (temas contra acordes, sin sintetizar)
    python obras_v7.py --preview --nivel Nervioso_Ojo
    python obras_v7.py --instalar                   (todas al juego, incluidas las 4 aprobadas)
"""
import argparse
import json
import shutil
from dataclasses import dataclass, field
from multiprocessing import Pool

import numpy as np

import compositor_v7 as cv
from compositor_v7 import (A, B, C, M, P, PRUEBAS, R, SECC, Acorde, Cancion, NotaLinea, _revisar, altura, decodificar,
                           escribir, igualar, medir, metales, mezclar, mp3, partida, sint_acid, sint_lead, subida_pulso,
                           tokens_rel, transiciones, voces_de)
from generar_musica_adaptativa import (CAPAS, SALIDA, SR, _golpe_corazon, aro, bajo_pluck, bajo_saturado, bombo, burbuja,
                                       caja, campana, canto, cencerro, filtro, filtro_bucle, flauta, grito, guardar,
                                       hz, marimba, metal, organo, palmada, platos, pluck_trance, rhodes, sint_reese, sint_sub,
                                       stab, supersaw, tambor, tom, zap)


@dataclass
class Obra:
    nombre: str
    bpm: int
    acordes: str
    tema: dict
    estilo: str            # acid, trance, psy, neuro, liquid, tribal, industrial
    swing: float = 0.0
    nombre_b: str = "B"
    jefe: bool = False
    contra: dict = None    # contramelodía (cuerdas, en Armonía)
    op: dict = field(default_factory=dict)

    @property
    def simbolos(self):
        return self.acordes.replace("|", " ").split()


def dinamica(o):
    if o.jefe:
        return ([0.9, 0.92, 0.95, 1.0] + [0.92] * 8 + list(np.linspace(0.86, 1.0, 8)) + [1.0] * 8
                + [0.95, 0.93, 0.92, 0.9])
    s = o.op.get("suave", 0.0)
    b0 = 0.75 if o.op.get("respiro") else 0.8
    return ([0.6 - s, 0.65 - s, 0.72 - s, 0.8 - s] + [0.85] * 8 + list(np.linspace(b0, 1.0, 8)) + [1.0] * 8
            + [0.88, 0.8, 0.7, 0.62])


# ================================================================ piezas comunes

EVENTOS = {   # instrumento del tema cuando no es una voz continua (nota, duración) -> señal
    "campana": lambda m, d: campana(m, round(d + 0.9, 3), 2.0, 1.2, 1.5),
    "rhodes": lambda m, d: rhodes(m, round(d + 0.5, 3)),
    "flauta": lambda m, d: flauta(m, round(d + 0.1, 3)),
    "canto": lambda m, d: canto(m, round(d + 0.3, 3), "a", 4, 0.06),
}


def poner_tema(c, o, lead, puerta=0.85, rev=0.3, eco=0.25):
    notas = c.tema("tema", escribir(o.tema))
    inst = o.op.get("instrumento")
    if inst:
        for nt in notas:
            d = c.corto(nt.inicio, nt.largo) * c.paso
            c.evento(M, EVENTOS[inst](nt.midi, d), nt.inicio, 0.5 * (1.15 if nt.acento else 1.0), 0.0, rev=rev, eco=eco)
    else:
        c.linea(M, notas, sint_lead(**{**lead, **o.op.get("lead", {})}), o.op.get("puerta", puerta), 0.5, rev=rev, eco=eco)


def poner_doble(c, o, lead, puerta=0.85):
    """El tema doblado (una octava abajo) en la capa de Combate: al pelear, el tema se oye más grande."""
    compases = o.op.get("doble", list(range(4, 12)) + list(range(20, 28)) if o.jefe else list(range(8, 12)) + list(range(20, 28)))
    parte = {k: o.tema[k] for k in compases if k in o.tema}
    if parte:
        c.linea(C, c.tema("doble", escribir(parte, o.op.get("doble_octava", -1))),
                sint_lead(**{**lead, **o.op.get("doble_lead", {})}), o.op.get("puerta", puerta), 0.5, pan=-0.15, rev=0.2, eco=0.1)


def poner_contra(c, o, brillo=2600.0):
    if o.contra:
        for nt in c.tema("contramelodía", escribir(o.contra)):
            dur = round(c.corto(nt.inicio, nt.largo) * c.paso + 0.4, 3)
            c.evento(R, supersaw(nt.midi, dur, 5, 0.12, brillo, 0.18, 0.4, 7), nt.inicio, 0.16, 0.2, rev=0.45)


def raiz_golpe(o):
    return Acorde(o.simbolos[0]).raiz_en(24)


def crashes(c, o, lista=((4, 0.5), (12, 0.45), (20, 0.6), (24, 0.32), (28, 0.3))):
    for cc, g in ((0, 0.55),) + tuple(lista) if o.jefe else lista:
        c.evento(P, platos("crash"), cc * 16, g, rev=0.3, dinamica=False)


def orquesta(c, o, coro=True, celulas=True, metales_climax=True, cuerdas=True):
    """PACIENTE 000: la orquesta común de la suite (une las 5 canciones). Cuerdas graves en corcheas que empujan,
    coro en la B y el clímax, 'células que se dividen' (el motivo Re-Mib-Re-Do# sobre la raíz de cada acorde, en otra
    voz cada 2 compases), metales en los golpes del clímax y timbales al cerrar secciones."""
    pa = c.paso
    if cuerdas:
        for cc in range(4, 32):
            r = c.acordes[cc].raiz_en(38)
            for s in range(0, 16, 2):
                m = r if s % 4 == 0 else (r + 7 if s % 8 == 2 else r + 12)
                c.evento(R, supersaw(m, round(pa * 1.6, 3), 5, 0.1, 1400.0, 0.01, 0.08, 3), cc * 16 + s, 0.09 if s % 4 == 0 else 0.07, 0.0, rev=0.3)
    if coro:
        prev = None
        for cc in range(12, 28):
            v = voces_de(c.acordes[cc], prev, 55, 74, 4)
            prev = v
            dur = round(c.corto(cc * 16, 16) * pa + 0.4, 3)
            for j, m in enumerate(v):
                c.evento(R, canto(m, dur, "a", 3, 0.25), cc * 16, 0.06, (j - 1.5) * 0.3, rev=0.55)
    if celulas:
        for cc in range(12, 28, 2):
            r = c.acordes[cc].raiz_en(62)
            for k, s in enumerate((4, 6, 8, 10)):
                c.evento(R, supersaw(r + (0, 1, 0, -1)[k], round(pa * 2, 3), 5, 0.1, 2400.0, 0.02, 0.1, 5), cc * 16 + s, 0.08,
                         0.35 if (cc // 2) % 2 else -0.35, rev=0.4, eco=0.2)
    if metales_climax:
        prev = None
        for cc in (20, 22, 24, 26):
            v = voces_de(c.acordes[cc], prev, 50, 67, 4)
            prev = v
            for j, m in enumerate(v):
                c.evento(C, metales(m, round(pa * 6, 3)), cc * 16, 0.1, (j - 1.5) * 0.3, rev=0.35)
    for cc in (11, 27):
        for k in range(8):
            c.evento(C, tom(-6), cc * 16 + 8 + k, 0.2 + 0.05 * k, 0.0, rev=0.3, dinamica=False)


# ================================================================ ACID (Digestivo)

CURVA_ACID = ([0.1, 0.15, 0.2, 0.28] + [0.35, 0.38, 0.4, 0.42, 0.45, 0.48, 0.5, 0.55]
              + [0.5, 0.55, 0.6, 0.66, 0.72, 0.78, 0.85, 0.92] + [1.0, 0.95, 1.0, 0.95, 1.0, 0.97, 1.0, 1.0] + [0.7, 0.5, 0.35, 0.2])
CURVA_ACID_JEFE = [0.6, 0.65, 0.7, 0.75] + [0.7] * 8 + list(np.linspace(0.7, 0.95, 8)) + [1.0] * 8 + [0.85, 0.8, 0.75, 0.7]


def estilo_acid(c, o):
    op, pa, secs = o.op, c.paso, range(32)
    poner_tema(c, o, dict(onda="cuadrada", base=1100, monto=4.0, ataque=0.004, caida=0.16, sosten=0.25, q=2.5, dist=1.4,
                          vib_hz=5.5, vib_cents=10), rev=0.25, eco=0.25)

    # ---- la 303 escrita
    pats = {**cv.ACID, **op.get("acid", {})}
    pedal = {k: o.simbolos[0] for k in range(4)} if op.get("pedal", True) and not o.jefe else None

    def patron(cc):
        sec, pos = c.seccion(cc), c.pos(cc)
        if sec == "Intro":
            return pats["C"] if o.jefe else pats["intro2" if (pedal and cc % 2) else "intro1"]
        if sec == "B":
            return pats["fin"] if cc == 15 else pats["B"]
        if sec == "Clímax":
            return pats["fin"] if cc == 27 else pats["C"]
        if cc in (7, 11):
            return pats["fin"]
        return pats["C"] if o.jefe and pos >= 4 else pats["A"]
    abajo, arriba, q, dist, caida = op.get("filtro", (180.0, 2600.0, 7.5, 2.5, 0.16))
    c.linea(B, c.bajo_rel(secs, patron, op.get("bajo_lo", 36), pedal=pedal),
            sint_acid(c, op.get("curva", CURVA_ACID_JEFE if o.jefe else CURVA_ACID), abajo, arriba, q, dist, caida, op.get("onda", "sierra")),
            0.55, 0.5, bombeo=True, eco=0.06)

    # ---- armonía
    brillo = {"Intro": 1200, "A": 1600, "B": 2200, "Clímax": 3000, "Resolución": 1400}
    extra = 600 if o.jefe else op.get("brillo_extra", 0)
    c.acordes_pad(R, secs, 0.1, lambda cc: brillo[c.seccion(cc)] + extra, lo=50, hi=70, ataque=0.35, salida=0.7)
    poner_contra(c, o)

    # ---- ambiente (explorar)
    n = c.p.n
    t = np.arange(n) / n
    clase = op.get("ambiente", "estomago")
    corte = {"estomago": 140.0, "boca": 700.0, "delgado": 220.0, "grueso": 90.0, "jefe": 120.0}[clase]
    ruido = filtro_bucle(c.rng.normal(0, 1, n), corte) * 6 * (0.55 + 0.45 * np.sin(2 * np.pi * 4 * t))
    c.p.continua(A, (ruido * c.e_pausa).astype(np.float32), 0.06 if clase == "boca" else 0.15)
    for _ in range(24 if clase == "grueso" else 48):
        s = float(c.rng.uniform(0, 512))
        ac = c.acordes[int(s // 16) % 32]
        if clase in ("boca", "grueso"):
            x = campana(ac.raiz_en(74) + int(c.rng.choice([0, 7, 12])), 0.4, 2.0, 0.8, 8.0)   # gota
        else:
            x = burbuja(ac.raiz_en(62) + int(c.rng.choice([0, 7, 12])), 0.15)
        c.evento(A, x, s, 0.1, float(c.rng.uniform(-0.8, 0.8)), rev=0.4)
    hacer = {"burbuja": lambda m: burbuja(m, round(pa * 2.2, 3)),
             "campana": lambda m: campana(m, round(pa * 3, 3), 1.41, 1.6, 3.5),
             "marimba": lambda m: marimba(m, round(pa * 3, 3))}[op.get("ostinato", "burbuja")]
    prev = None
    for cc in range(2, 32):
        v = voces_de(c.acordes[cc], prev, 57, 74, 3)
        prev = v
        for s, m in zip((0, 3, 6, 8, 11, 14), (v[0], v[2], v[1], v[0] + 12, v[2], v[1])):
            c.evento(A, hacer(m), cc * 16 + s, 0.22 if s in (0, 8) else 0.15, 0.4 if s % 2 else -0.4, rev=0.25, eco=0.3)
    for cc in range(4, 32):
        c.golpes(A, cc, "o.x.o.x.o.x.o.x.", platos("shaker"), 0.16, jitter=0.15)
        c.golpes(A, cc, "............x...", aro(), 0.18)

    # ---- batería
    K, CL, CH, OH, CB, RD = bombo(op.get("bombo", "house")), palmada(0), platos("cerrado"), platos("abierto"), cencerro(), platos("ride")
    for cc in secs:
        sec, pos = c.seccion(cc), c.pos(cc)
        if sec == "Intro" and not o.jefe:
            c.golpes(P, cc, "X.......X......." if cc < 2 else "X...X...X...X...", K, 0.9, kick=True)
            c.golpes(P, cc, "..x...x...x...x." if cc < 2 else "xo.oxo.oxo.oxo.o", CH, 0.35, jitter=0.1)
            if cc == 3:
                c.golpes(P, cc, "....X.......XxXX", CL, 0.5)
            continue
        if sec == "Resolución" and not o.jefe:
            c.golpes(P, cc, "X...X...X...X..." if cc < 31 else "X.......X.......", K, 0.95, kick=True)
            c.golpes(P, cc, "xo.oxo.oxo.oxo.o", CH, 0.33, jitter=0.1)
            if cc < 30:
                c.golpes(P, cc, "....X.......X...", CL, 0.55)
                c.golpes(P, cc, "..X...X...X...X.", OH, 0.28)
            if cc == 31:
                c.golpes(P, cc, "............x.xx", CL, 0.45)
            continue
        fin8, fin4 = pos == 7, pos % 4 == 3
        c.golpes(P, cc, "X...X...X...X..." if sec in ("A", "Intro", "Resolución") or fin8 else "X...X...X...X.x.", K, 1.0, kick=True)
        clap = "....X.......X.XX" if fin4 and not fin8 else "....X.......X..."
        if o.jefe and sec == "Clímax" and pos >= 4:
            clap = "X...X...X...X..."          # palmadas en cada tiempo al final (jefe)
        c.golpes(P, cc, clap, CL, 0.6)
        c.golpes(P, cc, "..X...X...X...X.", OH, 0.32)
        c.golpes(P, cc, "xo.oxo.oxo.oxo.o", CH, 0.32, jitter=0.12)
        if sec == "Clímax":
            c.golpes(P, cc, "....X.......X...", caja("house", 1), 0.35)
            c.golpes(P, cc, "X.x.X.x.X.x.X.x.", RD, 0.12, pan=-0.3)
        if sec in ("B", "Clímax") and op.get("cencerro", True):
            c.golpes(P, cc, "...X..x....X....", CB, 0.22, pan=0.35, eco=0.2)
        if fin8:
            for j, s in enumerate((12, 13, 14, 15)):
                c.evento(P, tom(4 - j * 3), cc * 16 + s, 0.45, -0.4 + j * 0.25, rev=0.2, dinamica=False)
    crashes(c, o)

    # ---- combate
    if op.get("stab") == "organo":
        hacer = lambda m: organo(m, round(pa * 2, 3))
    else:
        oscuro = op.get("stab") == "oscuro"
        hacer = lambda m: stab(m, round(pa * 1.6, 3), oscuro)
    pats_st = {"A": "X..x..x...x.....", "B": "x.....x.x.....x.", "Clímax": "X..x..x.X..x..x."}
    if o.jefe:
        pats_st["Intro"] = "X..x..x.X..x..x."
    c.stabs(C, secs, pats_st, hacer, 0.13, eco=0.15, bombeo=True)
    c.stabs(C, (28, 29), {"Resolución": "X.......x......."}, hacer, 0.11, bombeo=True)
    poner_doble(c, o, dict(onda="sierra", base=900, monto=3.0, ataque=0.005, caida=0.25, sosten=0.4, q=1.2, dist=1.8,
                           vib_cents=8, desafino=0.006))
    acid2 = op.get("acid2", "r r R+12! R r R+12 7^ 5 r 3! R r R+12^ 7 5 r")
    compases2 = (list(range(4, 19)) if o.jefe else list(range(12, 19))) + list(range(20, 28))
    curva2 = ([0.0] * 4 + list(np.linspace(0.3, 0.6, 8)) if o.jefe else [0.0] * 12) + [0.3, 0.38, 0.46, 0.54, 0.62, 0.7, 0.78, 0.6] + [1.0] * 8 + [0.4, 0.2, 0.1, 0.0]
    c.linea(C, c.bajo_rel(compases2, lambda cc: acid2, 48), sint_acid(c, curva2, 300.0, 3800.0, 9.0, 2.0, 0.12, "cuadrada"),
            0.55, 0.3, pan=0.3, eco=0.2)
    transiciones(c, C, raiz_golpe(o), caja("house", 4))


# ================================================================ TRANCE y PSY (Respiratorio)

FIG_TRANCE = {"rodante": "r R R R r R R R r R R R r R R R+12", "galope": "R r R R R r R R R r R R R r R R+12",
              "psy": "r R R R r R R R r R R R r R R R", "fin": "r R R r r R R r r R R r r R+12 5 3"}


def estilo_trance(c, o):
    op, pa, secs = o.op, c.paso, range(32)
    psy = o.estilo == "psy"
    respiro = op.get("respiro", not o.jefe)
    if psy:
        lead = dict(onda="sierra", base=1500, monto=4.0, ataque=0.003, caida=0.12, sosten=0.3, q=2.0, dist=1.8, vib_cents=8, desafino=0.006)
    else:
        lead = dict(onda="super", base=1800, monto=1.4, ataque=0.02, caida=0.45, sosten=0.55, q=0.8, dist=1.1, vib_hz=5.0,
                    vib_cents=16, vib_retraso=0.3, desafino=0.007, voces=3)
    poner_tema(c, o, lead, puerta=0.8 if psy else 0.96, rev=0.35, eco=0.3)

    # ---- bajo rodante (o "bum-ba-ba-ba" psy); se calla en el respiro
    figura = op.get("bajo", "psy" if psy else "rodante")

    def bajo_de(cc):
        sec = c.seccion(cc)
        if (sec == "B" and respiro) or (cc < 2 and not o.jefe):
            return None
        if (sec == "Intro" or cc >= 30) and not o.jefe:
            return "r r R r r r R r r r R r r r R r"
        if c.pos(cc) % 4 == 3 and not psy:
            return FIG_TRANCE["fin"]
        return FIG_TRANCE[figura]
    for nt in c.bajo_rel(secs, bajo_de, op.get("bajo_lo", 33)):
        c.evento(B, bajo_pluck(nt.midi, round(pa * (0.6 if psy else 0.9), 3), 2.2 if psy else 1.0, 20.0 if psy else 12.0),
                 nt.inicio, 0.5, bombeo=True)

    # ---- armonía: pads que respiran, "trancegate" en la A
    gate = op.get("gate", [1, 0, 1, 1, 0, 1, 0, 1, 1, 0, 1, 0, 1, 1, 0, 1])
    c.acordes_pad(R, range(0, 4), 0.1, 1500, lo=52, hi=72, ataque=0.1 if o.jefe else 0.8, salida=0.8, voces=7)
    c.acordes_pad(R, range(4, 12), 0.11, 2400, lo=52, hi=72, ataque=0.05, salida=0.3, voces=7, compuerta=gate)
    c.acordes_pad(R, range(12, 20), 0.1, 3400, lo=50, hi=76, n=5, ataque=0.6 if respiro else 0.05, salida=0.9, voces=7,
                  rev=0.6, compuerta=None if respiro else gate)
    c.acordes_pad(R, range(20, 28), 0.11, 4200, lo=50, hi=76, n=5, ataque=0.08, salida=0.6, voces=7, rev=0.5)
    c.acordes_pad(R, range(28, 32), 0.1, 1800, lo=52, hi=72, ataque=0.5 if not o.jefe else 0.1, salida=0.8, voces=7)
    poner_contra(c, o)

    # ---- ambiente (explorar): aire, arpegio suave en corcheas, percusión ligera
    n = c.p.n
    t = np.arange(n) / n
    clase = op.get("ambiente", "aire")
    banda = {"aire": [500, 3000], "nariz": [900, 5000], "amigdalas": [300, 1500], "psy": [400, 2500]}[clase]
    aire = filtro_bucle(c.rng.normal(0, 1, n), banda, "bandpass") * (0.15 + 0.85 * np.sin(np.pi * 16 * t) ** 2)
    c.p.continua(A, (aire * c.e_pausa).astype(np.float32), 0.22, rev=0.3)
    if clase == "nariz":   # el silbidito de los pelos de la nariz al inhalar
        silbido = filtro_bucle(c.rng.normal(0, 1, n), [2300, 2700], "bandpass") * np.sin(np.pi * 16 * t) ** 4
        c.p.continua(A, (silbido * c.e_pausa).astype(np.float32), 0.15, rev=0.3)
    prev = None
    for cc in secs:
        v = voces_de(c.acordes[cc], prev, 57, 76, 4)
        prev = v
        for k, s in enumerate(range(0, 16, 2)):
            m = v[(0, 2, 1, 3, 0, 2, 1, 2)[k] % len(v)]
            c.evento(A, pluck_trance(m, round(pa * 2.5, 3), 0.55), cc * 16 + s, 0.16 if k % 4 == 0 else 0.11,
                     0.3 if k % 2 else -0.3, rev=0.35, eco=0.4)
    for cc in range(4, 32):
        c.golpes(A, cc, "o.x.o.x.o.x.o.x.", platos("shaker"), 0.14, jitter=0.15)
        if cc % 2:
            c.golpes(A, cc, "............x...", aro(), 0.12)

    # ---- batería
    K, CL, CH, OH, RD, SN = bombo("psy" if psy else "trance"), palmada(1), platos("cerrado"), platos("abierto"), platos("ride"), caja("house", 2)
    for cc in secs:
        sec, pos = c.seccion(cc), c.pos(cc)
        if sec == "B" and respiro:
            if cc < 16:
                c.golpes(P, cc, "....x.......x...", CL, 0.35)
            continue
        if (sec == "Intro" or cc >= 30) and not o.jefe:
            c.golpes(P, cc, "X...X...X...X...", K, 0.75 if sec == "Intro" else 0.85, kick=True)
            if cc >= 2:
                c.golpes(P, cc, "..x...x...x...x.", CH, 0.3)
            if cc == 31:
                c.golpes(P, cc, "............xxxx", SN, 0.35)
            continue
        c.golpes(P, cc, "X...X...X...X...", K, 1.0, kick=True)
        c.golpes(P, cc, "....X.......X...", CL, 0.55)
        if not (sec == "B" and not respiro):
            c.golpes(P, cc, "..X...X...X...X.", OH, 0.3)
        c.golpes(P, cc, "xoxoxoxoxoxoxoxo" if psy else "xo.oxo.oxo.oxo.o", CH, 0.3, jitter=0.1)
        if sec == "Clímax":
            c.golpes(P, cc, "x.x.x.x.x.x.x.x.", RD, 0.12, pan=0.3)
            c.golpes(P, cc, "....X.......X...", SN, 0.3)
        if pos % 8 == 7:
            c.golpes(P, cc, "........x.x.xxxx", SN, 0.45)
        elif pos % 4 == 3:
            c.golpes(P, cc, "............xxxx", SN, 0.4)
    crashes(c, o)

    # ---- combate: arpegio que empuja (psy: además una 303 aguda), el tema doblado, la subida
    prev = None
    sel = list(range(4, 12)) if o.jefe else list(range(8, 12))
    for cc in sel + list(range(16, 30)):
        v = voces_de(c.acordes[cc], prev, 64, 79, 4)
        prev = v
        ext = v + [m + 12 for m in v]
        suave = 0.6 if c.seccion(cc) == "B" and respiro else 1.0
        for s, idx in enumerate((0, 1, 2, 3, 2, 1, 2, 3, 0, 1, 2, 4, 3, 2, 1, 2)):
            c.evento(C, pluck_trance(ext[idx], round(pa * 1.2, 3), 1.3), cc * 16 + s, (0.13 if s % 4 == 0 else 0.1) * suave,
                     0.35 * np.sin(s * 0.8), rev=0.15, eco=0.2, bombeo=True)
    poner_doble(c, o, dict(onda="super", base=2600, monto=1.2, ataque=0.01, caida=0.5, sosten=0.6, q=0.7, dist=1.2,
                           vib_cents=10, desafino=0.009, voces=5) if not psy else
                dict(onda="sierra", base=1100, monto=3.0, ataque=0.003, caida=0.15, sosten=0.35, q=1.5, dist=2.0, vib_cents=6, desafino=0.008),
                puerta=0.96 if not psy else 0.8)
    if psy:
        curva = [0.3] * 4 + list(np.linspace(0.4, 0.7, 8)) + list(np.linspace(0.5, 0.9, 8)) + [1.0] * 8 + [0.6, 0.5, 0.4, 0.35]
        c.linea(C, c.bajo_rel(range(32), lambda cc: "R+12! r R+12 7^ R+12 r 5 R+12! r 3 R+12^ 7 R+12! r 5 3", 48),
                sint_acid(c, curva, 400.0, 4200.0, 9.0, 2.2, 0.1, "cuadrada"), 0.5, 0.28, pan=0.3, eco=0.2)
    transiciones(c, C, raiz_golpe(o), caja("house", 2))


# ================================================================ NEURO y LIQUID (Nervioso)

REESE_EXTRA = {
    "memoria": [(0, 6, "R", 3), (7, 3, "5", 0), (10, 6, "R", 1)],
    "jefe": [(0, 2, "R", 1), (3, 2, "R+12", 3), (6, 1, "R", 2), (7, 3, "b2", 1), (10, 2, "R", 2), (12, 1, "R+12", 3), (13, 3, "5", 4)],
    "sigilo": [(0, 8, "R", 0), (10, 6, "R", 3)],
}


def estilo_neuro(c, o):
    op, pa, secs = o.op, c.paso, range(32)
    liquid = o.estilo == "liquid"
    lead = dict(onda="sierra", base=1300, monto=5.0, ataque=0.002, caida=0.09, sosten=0.22, q=2.2, dist=2.0, vib_hz=6.0,
                vib_cents=8, vib_retraso=0.15, desafino=0.008)
    poner_tema(c, o, lead, puerta=0.72, rev=0.4 if liquid else 0.25, eco=0.35 if liquid else 0.3)

    # ---- reese escrito + sub
    figuras = {**cv.REESE, **REESE_EXTRA}
    por_sec = {"Intro": "drone", "A": "A", "B": "B", "Clímax": "C", "Resolución": "res", **op.get("reese", {})}
    notas = []
    for cc in secs:
        sec = c.seccion(cc)
        nombre = "drone" if (sec == "Intro" and cc < 2 and not o.jefe) else por_sec[sec] if sec != "Intro" or not o.jefe else por_sec["A"]
        if sec == "Intro" and cc >= 2 and not o.jefe:
            nombre = por_sec["A"]
        ac = c.acordes[cc]
        raiz = ac.raiz_en(36)
        for s, largo, tok, mov in figuras[nombre]:
            notas.append(NotaLinea(cc * 16 + s, largo, altura(tokens_rel(tok)[0], ac, raiz), False, False, mov))
    abajo, rango, q, dist = op.get("reese_filtro", (140.0, 900.0, 1.4, 1.6) if liquid else (160.0, 1700.0, 2.2, 2.2))
    bombeo = "bombeo" in c.correcciones
    c.linea(B, notas, sint_reese(c.p, abajo, rango, q, dist, 1500.0 if liquid else None), 0.92, 0.45 if liquid else 0.55, bombeo=bombeo)
    c.linea(B, [NotaLinea(nt.inicio, nt.largo, nt.midi - 12) for nt in notas], sint_sub, 0.95, 0.5 if liquid else 0.4, bombeo=bombeo)

    # ---- armonía
    brillo = {"Intro": 1200, "A": 1500, "B": 1900, "Clímax": 2500, "Resolución": 1300}
    c.acordes_pad(R, secs, 0.1, lambda cc: brillo[c.seccion(cc)] + (300 if o.jefe else 0), lo=50, hi=69, ataque=0.25 if not liquid else 0.5, salida=0.5)
    for nt in c.tema("respuesta", escribir(op.get("respuesta", {}))):
        c.evento(R, rhodes(nt.midi, round(nt.largo * pa + 0.4, 3)), nt.inicio, 0.35, 0.2, rev=0.4, eco=0.3)
    poner_contra(c, o)

    # ---- ambiente (explorar)
    n = c.p.n
    seg = n / SR
    tt = np.arange(n) / SR
    clase = op.get("ambiente", "medula")
    base_f = {"medula": 55.0, "cerebro": 60.0, "hipocampo": 48.0, "ojo": 40.0, "jefe": 50.0}[clase]
    if "zumbido" in c.correcciones:   # esas frecuencias caen entre dos notas: mejor la tónica, en el registro del sub
        base_f = float(hz(raiz_golpe(o)))
    zumbido = sum(np.sin(2 * np.pi * round(f * seg) / seg * tt) / k for k, f in enumerate((base_f, base_f * 2, base_f * 3, base_f * 4), 1))
    filtrar = filtro_bucle if "costura" in c.correcciones else filtro   # filtro() arranca en frío y no empata con el final
    zumbido = filtrar(zumbido, 600.0) * (0.6 + 0.4 * np.sin(2 * np.pi * 8 * tt / seg))
    c.p.continua(A, (zumbido * c.e_pausa).astype(np.float32), 0.08 if clase == "ojo" else 0.15)
    if clase in ("cerebro", "medula", "jefe"):
        for k in range(48 if clase == "cerebro" else 40):
            c.evento(A, zap(k % 4), float(c.rng.uniform(0, 512)), 0.08, float(c.rng.uniform(-0.8, 0.8)), rev=0.4)
    if clase == "hipocampo":   # recuerdos al revés que crecen
        for k in range(12):
            ac = c.acordes[(k * 8 // 3) % 32]
            x = campana(ac.raiz_en(72) + int(c.rng.choice([0, 3, 7, 4])) % 12, 1.4, 2.0, 1.5, 1.5)[::-1]
            c.evento(A, x, float(c.rng.uniform(0, 512)), 0.12, float(c.rng.uniform(-0.6, 0.6)), rev=0.6)
    if clase == "ojo":   # gotitas húmedas y un tono finito que va y viene
        for _ in range(16):
            s = float(c.rng.uniform(0, 512))
            c.evento(A, campana(c.acordes[int(s // 16) % 32].raiz_en(76), 0.5, 2.0, 0.6, 7.0), s, 0.07, float(c.rng.uniform(-0.8, 0.8)), rev=0.7)
    hacer = {"rhodes": lambda m: rhodes(m, round(pa * 3, 3)), "campana": lambda m: campana(m, round(pa * 4, 3), 2.0, 1.2, 2.0)}[
        op.get("ostinato", "rhodes")]
    prev = None
    for cc in range(2, 32):
        v = voces_de(c.acordes[cc], prev, 52, 71, 4)
        prev = v
        for s, idx in zip((0, 4, 6, 8, 12), (0, 2, 3, 1, 2)):
            c.evento(A, hacer(v[idx]), cc * 16 + s, 0.2, 0.3 if s % 8 else -0.3, rev=0.4, eco=0.3)
    for cc in range(4, 32):
        c.golpes(A, cc, "....x.......x...", aro(), 0.18)
        c.golpes(A, cc, "o.o.o.o.o.o.o.o.", platos("shaker"), 0.12, jitter=0.15)

    # ---- batería: breakbeat; medio tiempo en la B; el liquid es más suave (aro y ride)
    K = bombo("liquid" if liquid else "dnb")
    SN = caja("liquid", 0) if liquid else caja("dnb", 0)
    SG = caja("liquid", 2) if liquid else caja("dnb", 2)
    CH, OH, RD = platos("cerrado"), platos("abierto"), platos("ride")
    roto = o.jefe and o.estilo == "neuro"
    for cc in secs:
        sec, pos = c.seccion(cc), c.pos(cc)
        if sec == "Intro" and not o.jefe:
            if cc < 2:
                c.golpes(P, cc, "X...............", K, 0.7, kick=True)
            else:
                c.golpes(P, cc, "X.........X.....", K, 0.75, kick=True)
                c.golpes(P, cc, "....X.......X...", SN, 0.5)
            c.golpes(P, cc, "x.o.x.o.x.o.x.o.", CH, 0.3)
            continue
        if sec == "B":
            c.golpes(P, cc, "X.....x.........", K, 0.9, kick=True)
            c.golpes(P, cc, "........X.......", SN, 0.75)
            c.golpes(P, cc, "x.x.x.x.x.x.x.x.", RD, 0.18, pan=0.3, jitter=0.1)
            if cc == 15:
                c.golpes(P, cc, "........X...XxXX", SN, 0.6)
            continue
        if cc >= 30 and not o.jefe:
            c.golpes(P, cc, "X.......x.......", K, 0.85, kick=True)
            c.golpes(P, cc, "........X.......", SN, 0.6)
            c.golpes(P, cc, "x.o.x.o.x.o.x.o.", CH, 0.3)
            if cc == 31:
                c.golpes(P, cc, "............xXXX", SN, 0.5)
            continue
        if roto:   # batería partida (jefe): el bombo cambia de lugar cada compás
            k = ("X.........X.....", "X..X......X..X..", "X.....X...X.....", "X.........X.X...")[pos % 4]
        else:
            k = "X.........X....." if pos % 2 == 0 else "X.........X..X.."
        c.golpes(P, cc, k, K, 1.0, kick=True)
        c.golpes(P, cc, "....X.......X...", SN, 0.8 if not liquid else 0.6)
        c.golpes(P, cc, ".......o.o....o." if not roto else "..o....o.o.o..o.", SG, 0.35)
        c.golpes(P, cc, "xoxoxoxoxoxoxoxo" if sec == "Clímax" and not liquid else "x.o.x.o.x.o.x.o.", CH, 0.3, jitter=0.12)
        c.golpes(P, cc, "..............x.", OH, 0.25)
        if sec == "Clímax" or liquid:
            c.golpes(P, cc, "x...x...x...x...", RD, 0.12)
        if pos % 8 == 7:
            c.golpes(P, cc, "........xXxXXxXX", SN, 0.55)
        elif pos % 4 == 3:
            c.golpes(P, cc, "............XxXX", SN, 0.5)
    crashes(c, o)

    # ---- combate: stabs, growl que "habla", el tema doblado, chispas, transiciones
    pats_st = {"A": "...X..x....X..x.", "B": "X.......X.......", "Clímax": "X..X..x.X..X.x.."}
    if o.jefe:
        pats_st["Intro"] = "X..X..x.X..X.x.."
    if liquid:
        c.stabs(C, secs, {k: v for k, v in pats_st.items() if k != "B"}, lambda m: rhodes(m, round(pa * 2, 3)), 0.18, lo=55, hi=72, eco=0.3)
    else:
        c.stabs(C, secs, pats_st, lambda m: stab(m, round(pa * 1.8, 3), True), 0.12, lo=52, hi=69, eco=0.15)
    if not liquid:
        growl = []
        for cc in (list(range(4, 12)) if o.jefe else []) + list(range(20, 28)):
            ac = c.acordes[cc]
            raiz = ac.raiz_en(48)
            for s, largo, tok, mov in ((4, 2, "R", 2), (6, 2, "3", 1), (10, 2, "5-12", 2), (12, 4, "R", 4)):
                growl.append(NotaLinea(cc * 16 + s, largo, altura(tokens_rel(tok)[0], ac, raiz), False, False, mov))
        c.linea(C, growl, sint_reese(c.p, 400.0, 2600.0, 3.0, 2.8), 0.85, 0.35, pan=-0.2)
    poner_doble(c, o, dict(onda="cuadrada", base=900, monto=4.0, ataque=0.002, caida=0.1, sosten=0.3, q=1.8, dist=2.6, vib_cents=5)
                if not liquid else dict(onda="sierra", base=800, monto=2.0, ataque=0.01, caida=0.3, sosten=0.5, q=0.9, dist=1.3, vib_cents=10),
                puerta=0.72)
    if not liquid:
        for cc in (20, 22, 24, 26):
            c.evento(C, zap(cc % 4), cc * 16, 0.35, 0.5, rev=0.3, dinamica=False)
    transiciones(c, C, raiz_golpe(o), caja("liquid", 3) if liquid else caja("dnb", 3))


# ================================================================ TRIBAL e INDUSTRIAL (Circulatorio)

BAJO_TRIBAL = {
    "Intro1": "R! r r r r r r r R r r r r r r r", "Intro2": "R r R r R r R r R r R r R r R r",
    "A": "R! r R R R! r R R R! r R R R! r R R", "B": "R! r r R r r R r R! r r R r r R r",
    "Clímax": "R! r R R+12 R! r R R+12 R! r R R+12 R! r R+12 R", "Resolución": "R! r r r R r r r R! r r r R r r r",
}


def estilo_tribal(c, o):
    op, pa, secs = o.op, c.paso, range(32)
    industrial = o.estilo == "industrial"
    lead = dict(onda="sierra", base=550, monto=3.2, ataque=0.07, caida=0.5, sosten=0.6, q=0.9, dist=1.25, vib_hz=5.0,
                vib_cents=14, vib_retraso=0.22, desafino=0.004, cuchara=0.03)
    poner_tema(c, o, lead, puerta=0.9, rev=0.35, eco=0.15)

    # ---- bajo: EBM saturado (industrial) o redondo (tribal)
    figs = {**BAJO_TRIBAL, **op.get("bajo", {})}

    def bajo_de(cc):
        sec = c.seccion(cc)
        if sec == "Intro":
            return figs["A"] if o.jefe else figs["Intro1" if cc < 2 else "Intro2"]
        return figs[sec]
    ebm = op.get("ebm", industrial or o.jefe)
    for nt in c.bajo_rel(secs, bajo_de, 33):
        x = bajo_saturado(nt.midi, round(pa * 0.85, 3), 1.2, 14.0) if ebm else bajo_pluck(nt.midi, round(pa * 1.4, 3), 0.7, 7.0)
        c.evento(B, x, nt.inicio, 0.5 * (1.25 if nt.acento else 1.0), bombeo=True)

    # ---- armonía: coro sobre cuerdas graves
    vocal = {"Intro": "o", "A": "o", "B": "a", "Clímax": "a", "Resolución": "u", **op.get("vocales", {})}
    prev = None
    for cc in secs:
        v = voces_de(c.acordes[cc], prev, 52, 71, 4)
        prev = v
        dur = round(c.corto(cc * 16, 16) * pa + 0.5, 3)
        for j, m in enumerate(v):
            c.evento(R, canto(m, dur, vocal[c.seccion(cc)], 3, 0.3), cc * 16, 0.08, (j - 1.5) * 0.3, rev=0.55)
    c.acordes_pad(R, secs, 0.08, 900, lo=40, hi=57, n=3, ataque=0.5, salida=0.6, voces=5, rev=0.4)
    poner_contra(c, o)

    # ---- ambiente (explorar)
    n = c.p.n
    t = np.arange(n) / n
    clase = op.get("ambiente", "arterias")
    if clase == "rinon":   # agua que corre por los filtros
        agua = filtro_bucle(c.rng.normal(0, 1, n), [900, 3500], "bandpass") * (0.6 + 0.4 * np.sin(2 * np.pi * 6 * t))
        c.p.continua(A, (agua * c.e_pausa).astype(np.float32), 0.12, rev=0.3)
        for _ in range(40):
            s = float(c.rng.uniform(0, 512))
            c.evento(A, campana(c.acordes[int(s // 16) % 32].raiz_en(74), 0.4, 2.0, 0.8, 8.0), s, 0.08, float(c.rng.uniform(-0.8, 0.8)), rev=0.6)
    else:
        golpes_por_vuelta = 64 if clase != "trombo" else 128
        pulso = 0.35 + 0.65 * np.exp(-((t * golpes_por_vuelta) % 1.0) * 5)
        if "costura" in c.correcciones:   # antes subía 9 dB en una sola muestra
            pulso = 0.35 + (pulso - 0.35) * subida_pulso(n, golpes_por_vuelta)
        corte = {"arterias": 320.0, "bazo": 220.0, "corazon": 260.0, "trombo": 200.0, "guerra": 260.0}[clase]
        sangre = filtro_bucle(c.rng.normal(0, 1, n), corte) * 4 * pulso
        c.p.continua(A, (sangre * c.e_pausa).astype(np.float32), 0.25)
        latido_g = 0.6 if clase == "corazon" else 0.4
        for cc in secs:
            for s in (0, 8):
                c.evento(A, _golpe_corazon(1.0), cc * 16 + s, latido_g, rev=0.2)
                c.evento(A, _golpe_corazon(0.6), cc * 16 + s + 1.0, latido_g, rev=0.2)
    hacer = {"campana": lambda m: campana(m, 1.2, 1.41, 1.8, 3.0), "marimba": lambda m: marimba(m, round(pa * 3, 3))}[
        op.get("ostinato", "campana")]
    prev = None
    for cc in range(2, 32):
        v = voces_de(c.acordes[cc], prev, 64, 81, 3)
        prev = v
        for s, idx in zip((0, 3, 8, 11), (0, 2, 1, 2)):
            c.evento(A, hacer(v[idx]), cc * 16 + s, 0.13, 0.4 if s % 2 else -0.4, rev=0.45, eco=0.3)
    for cc in range(4, 32):
        c.golpes(A, cc, "x..x..x...x.....", tambor("djembe_tono", 0), 0.14, jitter=0.15)
        c.golpes(A, cc, "o.o.o.o.o.o.o.o.", platos("shaker"), 0.1, jitter=0.15)

    # ---- batería: taikos ceremoniales, caja de fierro, metales; bombo industrial en el clímax (o siempre)
    TK = [tambor("taiko", v) for v in range(3)]
    SU, SN, K, MT = tambor("surdo", 1), caja("industrial", 0), bombo("industrial"), metal(620.0, 5.0, 1)
    DJ = tambor("djembe_golpe", 0)
    latido = op.get("latido", False)
    bombo_siempre = op.get("bombo_siempre", False)
    for cc in secs:
        sec, pos = c.seccion(cc), c.pos(cc)
        if (sec == "Intro" or cc >= 30) and not o.jefe:
            c.golpes(P, cc, "X.x.....X.x.....", TK[0], 0.9, kick=True)
            if cc in (3, 31):
                c.golpes(P, cc, "............x.xX", SU, 0.6)
            continue
        if sec == "B" and not latido:
            c.golpes(P, cc, "X.....X.....X...", TK[1], 0.95, kick=True)
            c.golpes(P, cc, "..x..x..x..x..x.", SU, 0.45)
            c.golpes(P, cc, "........X.......", SN, 0.7)
            c.golpes(P, cc, "o.o.o.o.o.o.o.o.", platos("shaker"), 0.15)
            if bombo_siempre:
                c.golpes(P, cc, "X.......X.......", K, 0.8, kick=True)
            if cc == 15:
                c.golpes(P, cc, "........XxXxXXXX", TK[2], 0.6)
            continue
        if latido:   # Corazón: el taiko hace lub-dub cada 2 tiempos (68 por minuto) y los djembes bailan encima
            c.golpes(P, cc, "X.x.....X.x.....", TK[0], 1.0, kick=True)
            c.golpes(P, cc, "...x.xx....x.x.x", DJ, 0.35, jitter=0.1)
            c.golpes(P, cc, "....x.......x...", SN, 0.6)
        else:
            c.golpes(P, cc, "X..x..x.X..o.x.x", TK[0], 0.95, kick=True)
            c.golpes(P, cc, "....x.......x...", SU, 0.5)
            c.golpes(P, cc, "....X.......X...", SN, 0.75)
        c.golpes(P, cc, "..X...X...X...X." if sec == "Clímax" else "..o...o...o...o.", MT, 0.3 if sec == "Clímax" else 0.22, pan=0.3)
        if sec == "Clímax" or bombo_siempre or (o.jefe and sec == "A"):
            c.golpes(P, cc, "X...X...X...X...", K, 0.9, kick=True)
        if pos % 8 == 7:
            for j, s in enumerate(range(8, 16)):
                c.evento(P, tom(3 - j), cc * 16 + s, 0.4 + 0.05 * j, -0.4 + j * 0.1, rev=0.25, dinamica=False)
        elif pos % 4 == 3:
            c.golpes(P, cc, "............XxXX", TK[2], 0.55)
    crashes(c, o, ((4, 0.45), (12, 0.45), (20, 0.6), (24, 0.32), (28, 0.3)))

    # ---- combate: metales con el ritmo de la ceremonia, el tema doblado, gritos de la tribu, transiciones
    pats_st = {"A": "X.....X.....X...", "B": "X..x..X...x.X...", "Clímax": "X..X..X.X..X..X."}
    if o.jefe:
        pats_st["Intro"] = "X..X..X.X..X..X."
    c.stabs(C, secs, pats_st, lambda m: metales(m, round(pa * 2.5, 3)), 0.1, lo=52, hi=69, n=4, rev=0.3)
    c.stabs(C, (28, 29), {"Resolución": "X.......X......."}, lambda m: metales(m, round(pa * 3, 3)), 0.09, lo=52, hi=69, n=4, rev=0.3)
    poner_doble(c, o, dict(onda="sierra", base=420, monto=2.8, ataque=0.06, caida=0.6, sosten=0.65, q=0.8, dist=1.5,
                           vib_cents=10, desafino=0.006, voces=3, cuchara=0.03), puerta=0.9)
    if op.get("grito", True):
        for cc in (20, 24) if not o.jefe else (4, 12, 20, 24):
            c.evento(C, grito("a" if cc % 8 else "e", cc % 3), cc * 16, 0.4, rev=0.4, dinamica=False)
    transiciones(c, C, raiz_golpe(o), tambor("surdo", 2))


ESTILOS = {"acid": estilo_acid, "trance": estilo_trance, "psy": estilo_trance, "neuro": estilo_neuro,
           "liquid": estilo_neuro, "tribal": estilo_tribal, "industrial": estilo_tribal}
# estilo: (eco en dieciseisavos, (cuánto baja lo que lleva bombeo con cada bombo, segundos en volver)). En neuro y liquid
# decía 0.25 y 0.18, pero ninguna capa los usaba; con 0.5 y 0.36 el bombo queda ~11 dB por encima del bajo (antes, 9).
MEZCLA = {"acid": (3, (0.32, 0.12)), "trance": (3, (0.5, 0.16)), "psy": (3, (0.35, 0.1)), "neuro": (3, (0.5, 0.1)),
          "liquid": (6, (0.36, 0.12)), "tribal": (4, (0.3, 0.14)), "industrial": (4, (0.3, 0.14))}


def arreglar(o):
    c = Cancion(o.nombre, o.bpm, o.acordes, dinamica(o), o.swing, nombre_b=o.nombre_b)
    ESTILOS[o.estilo](c, o)
    orq = o.op.get("orquesta")   # dict() = la orquesta con sus valores de siempre (Fase 1); un dict vacío cuenta como False
    if orq or (orq is not None and "orquesta" in c.correcciones):
        orquesta(c, o, **orq)
    return c


# ================================================================ LAS OBRAS

OBRAS = {}


def obra(*args, **kw):
    o = Obra(*args, **kw)
    OBRAS[o.nombre] = o


# ---------------------------------------------------------------- DIGESTIVO

# Boca (secreto): juguetona y con rebote. La dórico (el Fa# brillante), vaivén La menor – Re mayor.
obra("Digestivo_Boca", 124, "Am D Am D | Am D C G Am D F E | F G Am Am F G E E | Am D C G F G E E | Am D Am E", {
    2: "A4/2. C5/2. E5/2. r/10",
    3: "r/8 F#5/4 A5/4",
    4: "A4/2.! C5/2. E5/2. A5/3 G5/1 F#5/2 E5/2 D5/2",
    5: "F#5/4 r/2 A5/2 F#5/2 D5/2 E5/4",
    6: "E5/2.! G5/2. C6/2. E6/3 D6/1 C6/2 B5/2 A5/2",
    7: "B5/4 r/2 D6/2 B5/2 G5/2 A5/4",
    8: "A4/2.! C5/2. E5/2. A5/3 G5/1 F#5/2 E5/2 D5/2",
    9: "F#5/4 r/2 A5/2 B5/2 C6/2 D6/4",
    10: "C6/3! A5/1 F5/4 G5/2 A5/2 C6/4",
    11: "B5/4 G#5/4 E5/4 B4/4",
    12: "A5/2.! r/2 A5/2. r/2 C6/4 A5/4",
    13: "B5/2.! r/2 B5/2. r/2 D6/4 B5/4",
    14: "C6/4 B5/2 A5/2 E5/4 A5/4",
    15: "C6/8 B5/4 A5/4",
    16: "A5/2.! r/2 A5/2. r/2 C6/4 D6/4",
    17: "D6/2.! r/2 D6/2. r/2 B5/4 G5/4",
    18: "G#5/4 B5/4 E6/8",
    19: "E6/2 D6/2 B5/4 r/8",
    24: "C6/3! A5/1 F5/4 G5/2 A5/2 C6/4",
    25: "D6/3! B5/1 G5/4 A5/2 B5/2 D6/4",
    26: "E6/4 D6/2 B5/2 G#5/4 B5/4",
    27: "E6/12 r/4",
    28: "A5/2. C6/2. E6/4 r/8",
    29: "F#5/8 D5/8",
    30: "E5/8 A4/8",
    31: "r/8 G#4/4 B4/4",
}, "acid", swing=0.2, nombre_b="B · descubrimiento",
    op=dict(pedal=False, ambiente="boca", bajo_lo=45, onda="cuadrada", filtro=(300.0, 1900.0, 5.5, 1.8, 0.12),
            lead=dict(base=1300, caida=0.12), puerta=0.7))
OBRAS["Digestivo_Boca"].tema.update(cv.repetir(OBRAS["Digestivo_Boca"].tema, 4, 7, 20))

# Intestino delgado: groove que fluye (los nutrientes viajan). Mi dórico.
obra("Digestivo_IntestinoDelgado", 126, "Em7 A Em7 A | Em G A Em Em G D B | C D Em Em C D B B | G A Em Em C D B B | Em A Em B", {
    2: "B4/1 E5/2 G5/1 B5/4 r/8",
    3: "C#6/8 r/8",
    4: "B4/1 E5/2! G5/1 B5/3 A5/1 G5/2 E5/2 D5/2 F#5/2",
    5: "G5/3! r/1 B5/2 A5/2 G5/2 D5/2 E5/4",
    6: "C#6/3! r/1 E6/2 D6/2 C#6/2 B5/2 A5/4",
    7: "G5/2 F#5/2 E5/12",
    8: "B4/1 E5/2! G5/1 B5/3 A5/1 G5/2 E5/2 D5/2 F#5/2",
    9: "G5/3! r/1 B5/2 D6/2 E6/2 D6/2 B5/4",
    10: "A5/3! r/1 F#5/2 A5/2 D6/4 E6/4",
    11: "D#6/6 B5/2 F#5/4 B5/4",
    12: "E5/6 G5/4 C6/6",
    13: "D6/6 A5/4 F#5/6",
    14: "G5/8 B5/8",
    15: "E6/12 r/4",
    16: "E6/6 D6/4 C6/6",
    17: "A5/6 B5/4 D6/6",
    18: "D#6/8 F#6/8",
    19: "B5/4 A5/4 r/8",
    24: "G5/1 C6/2! E6/1 G6/3 F#6/1 E6/2 C6/2 B5/2 D6/2",
    25: "F#6/3! r/1 A6/2 G6/2 F#6/2 E6/2 D6/4",
    26: "D#6/3! r/1 F#6/2 E6/2 D#6/2 C#6/2 B5/4",
    27: "F#6/8 D#6/4 B5/4",
    28: "E6/8 B5/4 G5/4",
    29: "C#6/8 A5/8",
    30: "G5/8 E5/8",
    31: "r/8 F#5/4 D#5/4",
}, "acid", swing=0.16, nombre_b="B · el viaje",
    contra={12: "G4/16", 13: "F#4/16", 14: "E4/8 G4/8", 15: "B4/16", 16: "G4/16", 17: "A4/8 F#4/8", 18: "F#4/16", 19: "D#4/8 r/8"},
    op=dict(pedal=False, ambiente="delgado", lead=dict(base=1000, caida=0.2), stab="organo",
            acid={"A": "R! R R+12^ R R! R 3 R 5^ R+12 R R 7! R+12^ R 5-12", "B": "R! R R+12 R R^ 5 R+12! R R 3 5^ 7 R! R R+12 7"}))
OBRAS["Digestivo_IntestinoDelgado"].tema.update(cv.repetir(OBRAS["Digestivo_IntestinoDelgado"].tema, 4, 7, 20))

# Intestino grueso: oscuro y amenazante (una cueva). Do menor con el Reb frigio; la célula Do-Reb-Do es la amenaza.
obra("Digestivo_IntestinoGrueso", 130, "Cm Db Cm Db | Cm Ab Bb Cm Cm Ab Fm G | Ab Bb Fm Cm Ab Bb Db G | Fm Ab Bb Cm Fm Db G G | Cm Db Cm G", {
    2: "C5/3 Db5/1 C5/4 r/8",
    4: "C5/3! Db5/1 C5/2 G4/2 Bb4/2 C5/2 Eb5/4",
    5: "Eb5/3! F5/1 Eb5/2 C5/2 Ab4/4 C5/4",
    6: "D5/3! Eb5/1 D5/2 Bb4/2 F5/4 D5/4",
    7: "Eb5/4 D5/4 C5/8",
    8: "C5/3! Db5/1 C5/2 G4/2 Bb4/2 C5/2 Eb5/4",
    9: "Eb5/3! F5/1 G5/2 Ab5/2 C6/8",
    10: "Ab5/4 G5/2 F5/2 C5/4 F5/4",
    11: "B4/4 D5/4 G5/4 F5/4",
    12: "C6/6 Bb5/2 Ab5/4 Eb5/4",
    13: "D6/6 C6/2 Bb5/4 F5/4",
    14: "C6/4 Ab5/4 F5/4 Ab5/4",
    15: "G5/12 r/4",
    16: "C6/6 Bb5/2 Ab5/4 C6/4",
    17: "D6/6 Eb6/2 F6/4 D6/4",
    18: "F6/8 Ab5/4 Db6/4",
    19: "D6/4 B5/4 r/8",
    20: "F5/3! Gb5/1 F5/2 C5/2 Eb5/2 F5/2 Ab5/4",
    21: "Ab5/3! Bb5/1 C6/2 Eb6/2 C6/4 Ab5/4",
    22: "Bb5/3! C6/1 D6/2 F6/2 D6/4 Bb5/4",
    23: "C6/3! Db6/1 C6/2 G5/2 Bb5/2 C6/2 Eb6/4",
    24: "F6/4 Eb6/2 C6/2 Ab5/4 F5/4",
    25: "Db6/6 F6/2 Eb6/4 Db6/4",
    26: "D6/4 B5/4 G5/4 B5/4",
    27: "D6/8 B5/8",
    28: "C6/8 G5/4 Eb5/4",
    29: "F5/8 Ab5/4 F5/4",
    30: "Eb5/8 C5/8",
    31: "r/8 B4/4 D5/4",
}, "acid", nombre_b="B · la cueva",
    op=dict(ambiente="grueso", bombo="techno", cencerro=False, ostinato="campana", stab="oscuro", filtro=(150.0, 1800.0, 9.0, 4.0, 0.1),
            lead=dict(onda="sierra", base=700, monto=3.0, dist=2.0, caida=0.22, q=1.6)))

# Jefe digestivo: peligro y grandeza. Re frigio dominante (Re mayor con Mib): la cadencia Mib → Re es la tensión.
obra("Digestivo_Jefe", 134, "D Eb D Eb | D Eb Cm D D Eb Bb Eb | Gm Eb Cm D Gm Eb Bb Eb | D Eb Cm D Gm Bb Eb Eb | D Eb D Eb", {
    0: "D5/2! F#5/2 A5/2 G5/1 F#5/1 Eb5/8",
    2: "D5/2! F#5/2 A5/2 G5/1 F#5/1 Eb5/8",
    4: "D5/2! F#5/2 A5/2 G5/1 F#5/1 Eb5/4 D5/4",
    5: "G5/2! Bb5/2 Eb6/4 D6/2 C6/2 Bb5/4",
    6: "G5/2! C6/2 Eb6/4 D6/2 C6/2 G5/4",
    7: "F#5/4 Eb5/2 D5/2 A4/8",
    8: "D5/2! F#5/2 A5/2 G5/1 F#5/1 Eb5/4 D5/4",
    9: "G5/2! Bb5/2 Eb6/4 F6/2 G6/2 Eb6/4",
    10: "F6/4! D6/2 Bb5/2 F5/4 D6/4",
    11: "Eb6/6 D6/2 C6/4 Bb5/4",
    12: "G5/4! r/2 Bb5/2 D6/4 C6/4",
    13: "Bb5/4! r/2 G5/2 Eb6/8",
    14: "C6/4 Eb6/4 G5/8",
    15: "F#5/8 A5/8",
    16: "G5/4! r/2 Bb5/2 D6/4 G6/4",
    17: "G6/4 F6/2 Eb6/2 Bb5/8",
    18: "D6/8 F6/8",
    19: "G6/4 Eb6/4 r/8",
    24: "G5/2! Bb5/2 D6/4 C6/2 Bb5/2 A5/4",
    25: "F5/2! Bb5/2 D6/4 F6/4 D6/4",
    26: "G6/8 F6/4 Eb6/4",
    27: "Bb5/4 Eb6/4 G6/8",
    28: "D6/8 A5/4 F#5/4",
    29: "G5/8 Eb5/8",
    30: "F#5/8 D5/8",
    31: "r/8 G5/4 Bb5/4",
}, "acid", swing=0.06, jefe=True, nombre_b="B · la amenaza",
    op=dict(ambiente="jefe", filtro=(260.0, 2900.0, 8.5, 4.5, 0.12), lead=dict(onda="sierra", base=1500, dist=2.0, q=1.8)))
OBRAS["Digestivo_Jefe"].tema.update(cv.repetir(OBRAS["Digestivo_Jefe"].tema, 4, 7, 20))

# ---------------------------------------------------------------- RESPIRATORIO

# Nariz: el aire que entra; asombro y ligereza. Re lidio (el Sol# que flota), Re – Mi/Re.
obra("Respiratorio_Nariz", 136, "D E D E | D E Bm A D E F#m A | Bm G D A Bm G E A | G A F#m Bm G A D D | D E D A", {
    2: "r/8 A4/4 D5/4",
    3: "E5/8 G#5/8",
    4: "A4/6 D5/2 E5/4 F#5/4",
    5: "G#5/6 F#5/2 E5/4 B4/4",
    6: "D5/6 C#5/2 B4/4 F#5/4",
    7: "E5/12 r/4",
    8: "A4/6 D5/2 E5/4 F#5/4",
    9: "G#5/6 A5/2 B5/4 E6/4",
    10: "C#6/6 B5/2 A5/4 F#5/4",
    11: "E5/8 C#5/4 E5/4",
    12: "F#5/8 B5/4 D6/4",
    13: "D6/6 B5/2 G5/8",
    14: "A5/8 F#5/4 A5/4",
    15: "E5/12 C#5/4",
    16: "F#5/8 B5/4 D6/4",
    17: "D6/6 E6/2 F#6/8",
    18: "E6/8 B5/4 G#5/4",
    19: "A5/4 C#6/4 r/8",
    20: "B5/6 D6/2 E6/4 F#6/4",
    21: "C#6/6 B5/2 A5/4 E6/4",
    22: "C#6/6 E6/2 F#6/8",
    23: "D6/6 C#6/2 B5/4 F#5/4",
    24: "B5/6 D6/2 E6/4 F#6/4",
    25: "E6/6 F#6/2^ A6/8",
    26: "F#6/8 E6/4 D6/4",
    27: "A5/8 D6/8",
    28: "F#5/8 A5/8",
    29: "G#5/8 B5/8",
    30: "A5/12 r/4",
    31: "r/8 C#5/4 E5/4",
}, "trance", nombre_b="B · respiro", op=dict(respiro=True, bajo="galope", ambiente="nariz", lead=dict(base=1600)))

# Tráquea: el tubo que sube; trance clásico que empuja. Sol dórico.
obra("Respiratorio_Traquea", 138, "Gm F Gm F | Gm C Bb F Gm C Dm D | Eb F Gm Gm Eb F D D | Bb F Gm Eb Bb F D D | Gm C Gm D", {
    2: "D5/3 G5/3 Bb5/2 r/8",
    4: "D5/3! G5/3 Bb5/2 A5/2 G5/2 F5/2 G5/2",
    5: "E5/3! G5/3 C6/2 Bb5/2 A5/2 G5/2 E5/2",
    6: "D5/3! F5/3 Bb5/2 C6/2 D6/4 Bb5/2",
    7: "C6/6 A5/2 F5/8",
    8: "D5/3! G5/3 Bb5/2 A5/2 G5/2 F5/2 G5/2",
    9: "E5/3! G5/3 C6/2 D6/2 E6/4 C6/2",
    10: "F6/4 E6/2 D6/2 A5/4 D6/4",
    11: "F#6/8 D6/4 A5/4",
    12: "G5/12 Bb5/4",
    13: "A5/8 C6/4 F6/4",
    14: "D6/8 Bb5/4 G5/4",
    15: "A5/8 G5/8",
    16: "G5/6 Bb5/4 Eb6/6",
    17: "F6/6 E6/4 C6/6",
    18: "D6/8 F#6/8",
    19: "F#6/4 D6/4 r/8",
    20: "D6/3! G5/3 Bb5/2 A5/2 G5/2 F5/2 G5/2",
    21: "E5/3! G5/3 C6/2 Bb5/2 A5/2 G5/2 E5/2",
    22: "D5/3! F5/3 Bb5/2 C6/2 D6/4 Bb5/2",
    23: "C6/6 Bb5/2 G5/8",
    24: "D6/3! F6/3 D6/2 C6/2 Bb5/2 A5/2 Bb5/2",
    25: "C6/3! F6/3 E6/2 F6/2 G6/4 F6/2",
    26: "F#6/4 E6/2 D6/2 A5/4 D6/4",
    27: "F#6/8 D6/8",
    28: "D6/8 Bb5/4 G5/4",
    29: "E5/8 G5/8",
    30: "G5/12 r/4",
    31: "r/8 F#5/4 A5/4",
}, "trance", nombre_b="B · respiro", op=dict(respiro=True))

# Amígdalas (secreto): campanitas de vidrio, misteriosas y bonitas. La dórico.
obra("Respiratorio_Amigdalas", 136, "Am G Am G | Am G D Am Am G F E | F G Am D F G E E | D F C G D F E E | Am G Am E", {
    2: "E5/4 A5/4 r/8",
    4: "E5/4 A5/4 B5/2 C6/2 B5/4",
    5: "D6/4 B5/4 G5/4 A5/4",
    6: "F#5/4 A5/4 D6/6 C6/2",
    7: "B5/4 A5/12",
    8: "E5/4 A5/4 B5/2 C6/2 B5/4",
    9: "D6/4 B5/4 D6/4 G6/4",
    10: "F6/4 E6/4 C6/4 A5/4",
    11: "G#5/4 B5/4 E6/8",
    12: "A5/8 C6/8",
    13: "B5/8 D6/8",
    14: "C6/4 B5/4 A5/4 E5/4",
    15: "F#5/12 A5/4",
    16: "A5/8 C6/4 F6/4",
    17: "D6/8 G6/8",
    18: "E6/8 B5/4 G#5/4",
    19: "B5/4 E6/4 r/8",
    20: "F#5/4 A5/4 D6/4 E6/4",
    21: "F6/4 C6/4 A5/4 C6/4",
    22: "E6/4 G6/4 E6/4 C6/4",
    23: "D6/8 B5/8",
    24: "F#6/4 E6/4 D6/4 A5/4",
    25: "C6/4 F6/4 A6/8",
    26: "B5/4 E6/4 G#6/8",
    27: "E6/16",
    28: "C6/8 A5/8",
    29: "B5/8 G5/8",
    30: "A5/12 r/4",
    31: "r/8 B4/4 G#4/4",
}, "trance", nombre_b="B · respiro",
    op=dict(respiro=True, instrumento="campana", ambiente="amigdalas", suave=0.05, doble_octava=-1))

# Jefe respiratorio: frenético y psicodélico. Fa frigio dominante (Fa mayor con Solb).
obra("Respiratorio_Jefe", 145, "F Gb F Gb | F Gb Ebm F F Gb Db Gb | Bbm Gb Ebm F Bbm Db Gb Gb | F Gb Ebm F Bbm Db Gb Gb | F Gb F Gb", {
    0: "F5/2! A5/2 C6/2 Bb5/1 A5/1 Gb5/8",
    2: "F5/2! A5/2 C6/2 Bb5/1 A5/1 Gb5/8",
    4: "F5/2! A5/2 C6/2 Bb5/1 A5/1 Gb5/4 F5/4",
    5: "Bb5/2! Db6/2 Gb6/4 F6/2 Eb6/2 Db6/4",
    6: "Gb5/2! Bb5/2 Eb6/4 Db6/2 Bb5/2 Gb5/4",
    7: "A5/4 Gb5/2 F5/2 C5/8",
    8: "F5/2! A5/2 C6/2 Bb5/1 A5/1 Gb5/4 F5/4",
    9: "Bb5/2! Db6/2 Gb6/4 F6/2 Eb6/2 F6/4",
    10: "Ab5/4 F5/2 Db6/2 C6/4 Ab5/4",
    11: "Bb5/8 Gb5/4 Db6/4",
    12: "F5/4! r/2 Db6/2 Bb5/4 F5/4",
    13: "Gb5/4! r/2 Db6/2 Bb5/8",
    14: "Eb6/4 Db6/4 Bb5/8",
    15: "A5/8 C6/8",
    16: "F5/4! r/2 Db6/2 F6/8",
    17: "F6/4 Eb6/4 Db6/8",
    18: "Gb6/8 Db6/8",
    19: "Bb5/4 Db6/4 r/8",
    24: "Bb5/2! Db6/2 F6/4 Eb6/2 Db6/2 C6/4",
    25: "Db6/2! F6/2 Ab6/4 Gb6/2 F6/2 Db6/4",
    26: "Gb6/8 F6/4 Db6/4",
    27: "Bb5/4 Db6/4 Gb6/8",
    28: "C6/8 A5/4 F5/4",
    29: "Db6/8 Bb5/8",
    30: "A5/8 F5/8",
    31: "r/8 Bb5/4 Db6/4",
}, "psy", jefe=True, nombre_b="B · tensión", op=dict(respiro=False, ambiente="psy"))
OBRAS["Respiratorio_Jefe"].tema.update(cv.repetir(OBRAS["Respiratorio_Jefe"].tema, 4, 7, 20))

# ---------------------------------------------------------------- NERVIOSO

# Cerebro: eléctrico, inteligente y peligroso. Mi frigio (el Fa a medio tono).
obra("Nervioso_Cerebro", 174, "Em F Em F | Em F G Em Em F Dm B | Am C G Em Am C F B | Em F G Em C F B B | Em F Em B", {
    2: "E5/2! B5/2 G5/2 F5/2 E5/8",
    4: "E5/2! B5/2 G5/2 F5/2 E5/4 B4/4",
    5: "r/2 A5/2 C6/2 F6/4! E6/2 C6/4",
    6: "B5/2! D6/2 G6/3 F6/1 D6/2 B5/2 G5/4",
    7: "r/2 E5/2 G5/2 B5/2 E6/8!",
    8: "E5/2! B5/2 G5/2 F5/2 E5/4 B4/4",
    9: "r/2 A5/2 C6/2 F6/4! G6/2 F6/4",
    10: "F6/4! E6/2 D6/2 A5/4 F5/4",
    11: "D#6/6! B5/2 F#5/4 B5/4",
    12: "A5/4! r/4 C6/2 B5/2 A5/4",
    13: "G5/4! r/4 E6/2 D6/2 C6/4",
    14: "B5/8 D6/8",
    15: "r/16",
    16: "A5/4! r/4 C6/2 E6/2 G6/4",
    17: "E6/4! r/4 G6/2 E6/2 C6/4",
    18: "F6/8 A5/8",
    19: "F#6/4 D#6/4 r/8",
    24: "E6/2! G6/2 C6/2 B5/2 C6/4 E6/4",
    25: "F6/2! A6/2 F6/2 E6/2 C6/4 A5/4",
    26: "D#6/4 F#6/4 D#6/4 B5/4",
    27: "F#6/16",
    28: "E6/8 B5/4 G5/4",
    29: "F5/8 A5/8",
    30: "G5/8 E5/8",
    31: "r/8 D#5/4 F#5/4",
}, "neuro", nombre_b="B · medio tiempo", op=dict(ambiente="cerebro", respuesta={15: "G5/2 F5/2 E5/2 D5/2 B4/8", 19: "D#5/4 F#5/4 r/8"}))
OBRAS["Nervioso_Cerebro"].tema.update(cv.repetir(OBRAS["Nervioso_Cerebro"].tema, 4, 7, 20))

# Hipocampo: la memoria; melancólico. Campanas de vidrio con mucho eco y recuerdos al revés. Sib menor.
obra("Nervioso_Hipocampo", 174, "Bbm Gb Bbm Gb | Bbm Gb Db Ab Bbm Gb Ebm F | Gb Ab Db Bbm Gb Ab F F | Gb Ab Bbm Db Gb Ab F F | Bbm Gb Bbm F", {
    2: "F5/6 Db6/4 r/6",
    4: "F5/6 Db6/4 C6/2 Bb5/4",
    5: "Bb5/6 Gb5/4 Ab5/2 Bb5/4",
    6: "Ab5/6 F5/4 Db5/2 Eb5/4",
    7: "C5/8 Eb5/8",
    8: "F5/6 Db6/4 C6/2 Bb5/4",
    9: "Bb5/6 Db6/4 Eb6/2 F6/4",
    10: "Gb6/6 F6/4 Eb6/2 Bb5/4",
    11: "A5/8 C6/8",
    12: "Db6/12 Bb5/4",
    13: "C6/8 Eb6/8",
    14: "F6/8 Ab5/8",
    15: "Db6/12 r/4",
    16: "Db6/8 Gb6/8",
    17: "Eb6/8 C6/8",
    18: "C6/8 A5/8",
    19: "F5/4 A5/4 r/8",
    20: "Bb5/6 F6/4 Eb6/2 Db6/4",
    21: "C6/6 Eb6/4 Db6/2 C6/4",
    22: "Db6/6 F6/4 Eb6/2 Db6/4",
    23: "Ab5/8 F6/8",
    24: "Bb5/6 Db6/4 Gb6/6",
    25: "Eb6/6 Ab6/10",
    26: "F6/8 C6/8",
    27: "A5/8 C6/4 F6/4",
    28: "Db6/8 F5/8",
    29: "Bb5/8 Gb5/8",
    30: "F5/12 r/4",
    31: "r/8 A4/4 C5/4",
}, "neuro", nombre_b="B · recuerdos",
    op=dict(instrumento="campana", ambiente="hipocampo", ostinato="campana", reese={"A": "memoria", "Clímax": "A"}))

# Ojo (secreto): sigilo y misterio con alma. Fa# menor armónico (el Mi# que inquieta).
obra("Nervioso_Ojo", 160, "F#m D F#m C# | F#m D Bm C# F#m D A C# | Bm E A D Bm E C# C# | D E A F#m D E C# C# | F#m D F#m C#", {
    2: "C#5/6 F#5/4 r/6",
    4: "C#5/6 F#5/4 E#5/2 F#5/4",
    5: "A5/6 F#5/4 D5/2 E5/4",
    6: "D5/6 F#5/4 B5/2 A5/4",
    7: "G#5/8 E#5/8",
    8: "C#5/6 F#5/4 E#5/2 F#5/4",
    9: "A5/6 B5/4 C#6/2 D6/4",
    10: "E6/6 C#6/4 A5/2 B5/4",
    11: "E#5/8 G#5/4 C#6/4",
    12: "D6/8 B5/4 F#5/4",
    13: "G#5/8 B5/4 E6/4",
    14: "C#6/12 A5/4",
    15: "F#5/12 r/4",
    16: "D6/8 F#6/8",
    17: "E6/8 B5/8",
    18: "E#6/8 G#5/8",
    19: "C#6/4 G#5/4 r/8",
    20: "F#5/6 A5/4 D6/2 C#6/4",
    21: "B5/6 G#5/4 E5/2 F#5/4",
    22: "C#6/6 E6/4 D6/2 C#6/4",
    23: "A5/8 F#5/8",
    24: "F#6/6 E6/4 D6/2 A5/4",
    25: "G#6/6 F#6/4 E6/2 B5/4",
    26: "E#6/8 C#6/8",
    27: "G#5/8 C#6/8",
    28: "C#6/8 A5/8",
    29: "F#5/8 D5/8",
    30: "C#5/12 r/4",
    31: "r/8 E#4/4 G#4/4",
}, "liquid", swing=0.08, nombre_b="B · esperanza",
    op=dict(instrumento="rhodes", ambiente="ojo", suave=0.08, reese={"Intro": "sigilo", "A": "sigilo", "B": "B", "Clímax": "A", "Resolución": "sigilo"}))

# Jefe nervioso: peligro, batería partida, growl. Mi menor con el tritono (Sib): amenaza.
obra("Nervioso_Jefe", 176, "Em F Em Bb | Em F C B Em F Bb B | Am F Em Em Am Bb B B | Em F C B Am Bb B B | Em F Em B", {
    0: "E5/2! F5/2 E5/2 B4/2 Bb4/8",
    2: "E5/2! F5/2 E5/2 B4/2 Bb4/8",
    4: "E5/2! F5/2 E5/2 B4/2 Bb4/2 B4/2 E5/4",
    5: "r/2 A5/2 C6/2 F6/4! E6/2 C6/4",
    6: "G5/2! C6/2 E6/2 D6/2 C6/2 G5/2 E5/4",
    7: "D#5/2 F#5/2 B5/12!",
    8: "E5/2! F5/2 E5/2 B4/2 Bb4/2 B4/2 E5/4",
    9: "r/2 A5/2 C6/2 F6/2 G6/4! F6/4",
    10: "F6/4! D6/2 Bb5/2 F5/4 D6/4",
    11: "D#6/6! F#6/2 B5/8",
    12: "A5/4! r/4 E6/2 C6/2 A5/4",
    13: "F6/4! r/4 C6/2 A5/2 F5/4",
    14: "G5/8 E5/8",
    15: "r/16",
    16: "A5/4! r/4 E6/2 G6/2 E6/4",
    17: "F6/4! r/4 D6/2 Bb5/2 F6/4",
    18: "D#6/8 F#6/8",
    19: "F#6/4 D#6/4 r/8",
    24: "A5/2! C6/2 E6/2 D6/2 C6/2 A5/2 E6/4",
    25: "Bb5/2! D6/2 F6/4 D6/2 Bb5/2 F6/4",
    26: "D#6/4 F#6/4 D#6/4 B5/4",
    27: "F#6/16",
    28: "E6/8 B5/4 G5/4",
    29: "A5/8 F5/8",
    30: "G5/8 E5/8",
    31: "r/8 D#5/4 F#5/4",
}, "neuro", jefe=True, nombre_b="B · medio tiempo",
    op=dict(ambiente="jefe", lead=dict(dist=2.4, base=1500), reese={"A": "jefe", "Clímax": "jefe"},
            respuesta={15: "G5/2 F5/2 E5/2 D5/2 B4/8"}))
OBRAS["Nervioso_Jefe"].tema.update(cv.repetir(OBRAS["Nervioso_Jefe"].tema, 4, 7, 20))

# ---------------------------------------------------------------- CIRCULATORIO

# Bazo: la aldea; sangre espesa que pasa despacio, calidez y ceremonia. Flauta de madera. Sol dórico.
obra("Circulatorio_Bazo", 112, "Gm C Gm C | Gm Bb C Gm Gm Bb F D | Eb F Gm C Eb F D D | Bb F C Gm Eb F D D | Gm C Gm D", {
    2: "D5/4 G5/2 A5/2 Bb5/8",
    4: "D5/4! G5/2 A5/2 Bb5/4 A5/2 G5/2",
    5: "F5/4 D5/4 Bb4/4 C5/4",
    6: "E5/4! G5/2 A5/2 C6/4 Bb5/2 G5/2",
    7: "A5/4 G5/12",
    8: "D5/4! G5/2 A5/2 Bb5/4 A5/2 G5/2",
    9: "F5/4 D5/2 F5/2 Bb5/4 C6/4",
    10: "C6/4! A5/2 F5/2 A5/4 C6/4",
    11: "F#5/4 A5/4 D6/8",
    12: "G5/8 Bb5/4 Eb6/4",
    13: "F6/8 C6/4 A5/4",
    14: "D6/4 Bb5/4 G5/8",
    15: "E5/8 G5/8",
    16: "Bb5/8 Eb6/4 G6/4",
    17: "F6/8 A5/8",
    18: "F#5/8 A5/4 D6/4",
    19: "D6/4 A5/4 r/8",
    20: "D6/4! F6/2 D6/2 Bb5/4 F5/4",
    21: "C6/4! A5/2 C6/2 F6/8",
    22: "E6/4! C6/2 G5/2 E6/4 G6/4",
    23: "D6/8 Bb5/4 G5/4",
    24: "G6/8 Eb6/4 Bb5/4",
    25: "F6/4 C6/2 A5/2 C6/4 F6/4",
    26: "F#6/8 D6/4 A5/4",
    27: "A5/4 D6/4 F#6/8",
    28: "D6/8 Bb5/8",
    29: "G5/8 E5/8",
    30: "G5/12 r/4",
    31: "r/8 F#5/4 A5/4",
}, "tribal", nombre_b="B · ceremonia",
    op=dict(instrumento="flauta", ambiente="bazo", ostinato="marimba", ebm=False, vocales={"Intro": "o", "A": "o"},
            doble_lead=dict(base=500)))

# Corazón: poderoso y heroico; el latido (lub-dub cada 2 tiempos) y un coro que canta el tema. Mi menor.
obra("Circulatorio_Corazon", 136, "Em Em C B | Em C G D Em C Am B | C D G Em C D B B | C D Em G Am C B B | Em C B B", {
    2: "E5/1 G5/7 r/8",
    3: "F#5/8 r/8",
    4: "B4/1 E5/7! G5/4 F#5/4",
    5: "E5/1 G5/7! C6/4 B5/4",
    6: "D5/1 G5/7! B5/4 A5/4",
    7: "F#5/8 A5/4 D6/4",
    8: "B4/1 E5/7! G5/4 A5/4",
    9: "E5/1 G5/7! C6/4 E6/4",
    10: "C6/1 E6/7! D6/4 C6/4",
    11: "B5/1 D#6/7! F#6/8",
    12: "G5/8 C6/4 E6/4",
    13: "F#6/8 D6/4 A5/4",
    14: "B5/8 D6/8",
    15: "E6/12 r/4",
    16: "E6/8 G6/8",
    17: "F#6/8 D6/8",
    18: "D#6/8 B5/8",
    19: "F#6/4 D#6/4 r/8",
    20: "G5/1 C6/7! E6/4 D6/4",
    21: "A5/1 D6/7! F#6/4 E6/4",
    22: "B5/1 E6/7! G6/4 F#6/4",
    23: "D6/8 B5/8",
    24: "C6/1 E6/7! C6/4 A5/4",
    25: "E6/1 G6/7! E6/4 C6/4",
    26: "D#6/1 F#6/7! D#6/4 B5/4",
    27: "F#6/16",
    28: "E6/8 B5/8",
    29: "G5/8 E5/8",
    30: "F#5/16",
    31: "r/8 D#5/4 F#5/4",
}, "tribal", nombre_b="B · el pulso",
    op=dict(instrumento="canto", ambiente="corazon", latido=True, ostinato="marimba", ebm=False, vocales={"Intro": "u", "A": "u"}))

# Riñón (secreto): planta de agua; tranquila, el agua se filtra. Campanas de vidrio. Si dórico.
obra("Circulatorio_Rinon", 108, "Bm E Bm E | Bm D A E Bm D G F# | G A D Bm G A F# F# | D A E Bm G A F# F# | Bm E Bm F#", {
    2: "F#5/4 B5/4 r/8",
    4: "F#5/4 B5/4 C#6/2 D6/2 C#6/4",
    5: "A5/4 F#5/4 D5/4 E5/4",
    6: "C#6/4 E6/4 A5/4 B5/4",
    7: "G#5/8 B5/8",
    8: "F#5/4 B5/4 C#6/2 D6/2 C#6/4",
    9: "A5/4 D6/4 E6/2 F#6/2 E6/4",
    10: "D6/4 B5/4 G5/4 A5/4",
    11: "A#5/8 C#6/8",
    12: "B5/12 D6/4",
    13: "C#6/8 E6/8",
    14: "F#6/8 D6/8",
    15: "D6/12 r/4",
    16: "B5/8 D6/8",
    17: "E6/8 C#6/8",
    18: "A#5/8 C#6/8",
    19: "F#6/4 C#6/4 r/8",
    20: "F#6/4 A5/4 D6/2 E6/2 F#6/4",
    21: "E6/4 C#6/4 A5/4 E6/4",
    22: "E6/4 G#5/4 B5/4 E6/4",
    23: "D6/8 F#6/8",
    24: "D6/4 G5/4 B5/4 D6/4",
    25: "E6/4 C#6/4 E6/4 A6/4",
    26: "F#6/8 C#6/8",
    27: "A#5/8 F#6/8",
    28: "F#6/8 D6/8",
    29: "B5/8 G#5/8",
    30: "B5/12 r/4",
    31: "r/8 A#4/4 C#5/4",
}, "industrial", nombre_b="B · el filtro",
    op=dict(instrumento="campana", ambiente="rinon", suave=0.08, grito=False, vocales={"B": "o", "Clímax": "o"},
            doble_lead=dict(base=380, dist=1.2)))

# El Gran Trombo (su tema de jefe): una máquina enorme y pesada. Re menor con el Lab (tritono) del locrio.
obra("Circulatorio_GranTrombo", 130, "Dm Eb Dm Ab | Dm Eb Bb Ab Dm Eb Gm A | Gm Ab Bb Dm Gm Ab A A | Dm Eb Bb Ab Gm Bb A A | Dm Eb Dm A", {
    0: "D5/2! D5/2 F5/2 D5/2 Ab5/8",
    2: "D5/2! D5/2 F5/2 D5/2 Ab5/8",
    4: "D5/2! D5/2 F5/2 D5/2 Ab5/4 G5/4",
    5: "G5/2! G5/2 Bb5/2 G5/2 Eb6/4 D6/4",
    6: "F5/2! F5/2 Bb5/2 F5/2 D6/4 C6/4",
    7: "Eb5/4 C5/4 Ab4/8",
    8: "D5/2! D5/2 F5/2 D5/2 Ab5/4 G5/4",
    9: "G5/2! G5/2 Bb5/2 Eb6/2 G6/4 F6/4",
    10: "D6/4 Bb5/4 G5/4 D6/4",
    11: "C#6/4 E6/4 A6/8",
    12: "Bb5/4! r/4 D6/4 G5/4",
    13: "C6/4! r/4 Eb6/4 Ab5/4",
    14: "D6/8 F6/8",
    15: "A5/12 r/4",
    16: "Bb5/4! r/4 D6/4 G6/4",
    17: "C6/4! r/4 Eb6/4 Ab6/4",
    18: "C#6/8 E6/8",
    19: "E6/4 C#6/4 r/8",
    24: "G5/2! G5/2 Bb5/2 G5/2 D6/4 C6/4",
    25: "Bb5/2! Bb5/2 D6/2 F6/2 D6/4 Bb5/4",
    26: "C#6/4 E6/4 A6/8",
    27: "E6/16",
    28: "D6/8 A5/8",
    29: "G5/8 Eb5/8",
    30: "F5/8 D5/8",
    31: "r/8 C#5/4 E5/4",
}, "industrial", jefe=True, nombre_b="B · la máquina",
    op=dict(ambiente="trombo", bombo_siempre=True, grito=False, lead=dict(base=900, dist=2.2, ataque=0.01, caida=0.3, cuchara=0.0)))
OBRAS["Circulatorio_GranTrombo"].tema.update(cv.repetir(OBRAS["Circulatorio_GranTrombo"].tema, 4, 7, 20))

# Jefe circulatorio: tambores de guerra, la tribu contra la máquina. Mi frigio dominante (Mi mayor con Fa).
obra("Circulatorio_Jefe", 140, "E F E F | E F Dm E E F C F | Am Dm F E Am Dm F F | E F Dm E Am C F F | E F E F", {
    0: "E5/3! E5/1 B5/4 r/8",
    2: "E5/3! E5/1 B5/4 r/8",
    4: "E5/3! E5/1 B5/4 A5/2 G#5/2 F5/2 G#5/2",
    5: "A5/3! A5/1 C6/4 B5/2 A5/2 F5/4",
    6: "D5/3! D5/1 A5/4 F5/2 E5/2 D5/4",
    7: "G#5/8 B5/8",
    8: "E5/3! E5/1 B5/4 A5/2 G#5/2 F5/2 G#5/2",
    9: "A5/3! A5/1 C6/4 F6/8",
    10: "E6/3! E6/1 G6/4 E6/2 D6/2 C6/4",
    11: "A5/8 C6/4 F6/4",
    12: "A5/4! r/2 C6/2 E6/8",
    13: "F6/4! r/2 D6/2 A5/8",
    14: "C6/8 A5/8",
    15: "G#5/8 B5/8",
    16: "A5/4! r/2 C6/2 E6/4 A6/4",
    17: "F6/4! r/2 D6/2 F6/8",
    18: "C6/8 F6/8",
    19: "A5/4 C6/4 r/8",
    24: "A5/3! A5/1 E6/4 D6/2 C6/2 B5/2 C6/2",
    25: "C6/3! C6/1 G6/4 F6/2 E6/2 D6/2 E6/2",
    26: "A6/8 F6/4 C6/4",
    27: "F6/8 A5/8",
    28: "E6/8 B5/4 G#5/4",
    29: "A5/8 F5/8",
    30: "G#5/8 E5/8",
    31: "r/8 A5/4 C6/4",
}, "tribal", jefe=True, nombre_b="B · la batalla", op=dict(ambiente="guerra"))
OBRAS["Circulatorio_Jefe"].tema.update(cv.repetir(OBRAS["Circulatorio_Jefe"].tema, 4, 7, 20))

# ---------------------------------------------------------------- PACIENTE 000 (la suite)
# Motivo del Homúnculo: Re-Mib-Re-Do# (una célula cromática que crece). Tema heroico: Re-Fa-La-Re-Do-La (el del mapa).

# Antes y después de la pelea: misterio y, al final, resolución (el Fa# de Re mayor en la resolución).
obra("Final_Paciente000", 160, "Dm Bb Dm A | Dm Bb Gm A Dm Bb Eb A | F C Dm Bb F C A A | Bb C Dm F Gm Bb A A | Dm Eb D A", {
    2: "D5/4 Eb5/4 D5/4 C#5/4",
    3: "C#5/8 r/8",
    4: "D5/4 Eb5/4 D5/4 C#5/4",
    5: "D5/8 F5/4 Bb5/4",
    6: "Bb5/4 A5/4 G5/4 D5/4",
    7: "C#5/8 E5/8",
    8: "D5/4 Eb5/4 D5/4 C#5/4",
    9: "D5/8 F5/4 A5/4",
    10: "G5/4 Bb5/4 Eb6/4 D6/4",
    11: "C#6/8 A5/8",
    12: "F5/2 A5/2 C6/2 F6/6 E6/2 C6/2",
    13: "G5/8 E5/4 C5/4",
    14: "D5/2 F5/2 A5/2 D6/6 C6/2 A5/2",
    15: "Bb5/8 F5/8",
    16: "F5/2 A5/2 C6/2 F6/6 G6/2 A6/2",
    17: "G6/8 E6/4 C6/4",
    18: "E6/8 C#6/4 A5/4",
    19: "A5/4 E5/4 r/8",
    20: "F5/2 Bb5/2 D6/2 F6/6 D6/2 Bb5/2",
    21: "G5/2 C6/2 E6/2 G6/6 E6/2 C6/2",
    22: "A5/2 D6/2 F6/2 A6/6 G6/2 F6/2",
    23: "F6/8 C6/8",
    24: "G5/2 Bb5/2 D6/2 G6/6 F6/2 D6/2",
    25: "F6/8 D6/4 Bb5/4",
    26: "E6/8 C#6/4 A5/4",
    27: "C#6/8 E6/8",
    28: "D6/8 A5/8",
    29: "G5/8 Bb5/8",
    30: "F#5/12 r/4",
    31: "r/8 C#5/4 E5/4",
}, "liquid", swing=0.08, nombre_b="B · esperanza",
    op=dict(instrumento="rhodes", ambiente="ojo", suave=0.05, orquesta=dict(coro=True, celulas=False, metales_climax=False, cuerdas=False),
            reese={"Intro": "sigilo", "A": "sigilo", "B": "B", "Clímax": "A", "Resolución": "sigilo"}))

# Fase 1 · PROLIFERACIÓN: misterio y amenaza. La célula entra en voces nuevas (se divide) sobre el acid oscuro.
obra("Final_Fase1", 132, "Dm Eb Dm Eb | Dm Eb Dm Bb Dm Eb Gm A | Gm Eb Dm Dm Gm Eb A A | Dm Eb Dm Ab Dm Eb A A | Dm Eb Dm A", {
    0: "D4/4 Eb4/4 D4/4 C#4/4",
    2: "D5/4 Eb5/4 D5/4 C#5/4",
    4: "D5/4! Eb5/4 D5/4 C#5/4",
    5: "D5/8 G5/4 Bb5/4",
    6: "A5/4! Bb5/4 A5/4 G#5/4",
    7: "A5/8 F5/8",
    8: "D5/4! Eb5/4 D5/4 C#5/4",
    9: "D5/4 G5/4 Bb5/4 D6/4",
    10: "D6/4! Eb6/4 D6/4 C#6/4",
    11: "D6/8 C#6/8",
    12: "G5/4! Ab5/4 G5/4 F#5/4",
    13: "G5/8 Bb5/8",
    14: "D6/4! Eb6/4 D6/4 C#6/4",
    15: "D6/8 A5/8",
    16: "G5/4! Ab5/4 G5/4 F#5/4",
    17: "Bb5/8 Eb6/8",
    18: "E6/4! F6/4 E6/4 D#6/4",
    19: "E6/4 C#6/4 r/8",
    20: "D5/2! D6/2 Eb6/4 D6/4 C#6/4",
    21: "D6/8 Bb5/4 G5/4",
    22: "A5/4! Bb5/4 A5/4 G#5/4",
    23: "Ab5/8 Eb6/8",
    24: "D6/4! Eb6/4 D6/4 C#6/4",
    25: "Eb6/8 G6/8",
    26: "E6/4! F6/4 E6/4 C#6/4",
    27: "A5/8 E6/8",
    28: "D6/8 A5/8",
    29: "G5/8 Eb5/8",
    30: "D5/4 Eb5/4 D5/4 C#5/4",
    31: "D5/8 C#5/8",
}, "acid", jefe=True, nombre_b="B · se divide",
    op=dict(ambiente="grueso", bombo="techno", cencerro=False, ostinato="campana", stab="oscuro", filtro=(150.0, 2000.0, 9.0, 4.0, 0.1),
            lead=dict(onda="sierra", base=650, monto=3.0, dist=2.0, caida=0.25, q=1.4), orquesta=dict()))

# Fase 2 · MUTACIÓN: adrenalina. El motivo muta (tonos enteros, tritonos) sobre el psytrance.
obra("Final_Fase2", 142, "Dm Eb Dm Eb | Dm Eb Cm Dm Dm Eb Bb A | Gm Ab Bb A Gm Ab Eb A | Dm Eb Cm Dm Bb Ab Eb A | Dm Eb Dm A", {
    0: "D5/2! Eb5/2 D5/2 C#5/2 D5/8",
    2: "D5/2! Eb5/2 D5/2 C#5/2 D5/8",
    4: "D5/2! Eb5/2 D5/2 C#5/2 D5/2 F5/2 A5/4",
    5: "G5/2! Ab5/2 G5/2 F#5/2 G5/2 Bb5/2 Eb6/4",
    6: "C6/2! Db6/2 C6/2 B5/2 C6/2 Eb6/2 G6/4",
    7: "A5/8 D6/8",
    8: "D5/2! E5/2 F5/2 E5/2 D5/2 A5/2 D6/4",
    9: "G5/2! A5/2 Bb5/2 A5/2 G5/2 Bb5/2 Eb6/4",
    10: "F5/2! G5/2 Ab5/2 G5/2 F5/2 Bb5/2 D6/4",
    11: "E6/4 C#6/4 A5/4 E5/4",
    12: "G5/2! Db6/2 G5/2 Db6/2 D6/8",
    13: "Ab5/2! D6/2 Ab5/2 D6/2 Eb6/8",
    14: "F5/4 Bb5/4 D6/4 F6/4",
    15: "E6/8 C#6/8",
    16: "G5/2! A5/2 Bb5/2 C6/2 D6/8",
    17: "Eb6/4 C6/4 Ab5/8",
    18: "Bb5/4 Eb6/4 G6/8",
    19: "E6/4 A6/4 r/8",
    24: "D6/2! Eb6/2 D6/2 C6/2 Bb5/2 D6/2 F6/4",
    25: "C6/2! Db6/2 C6/2 Bb5/2 Ab5/2 C6/2 Eb6/4",
    26: "G6/4 F6/4 Eb6/4 Bb5/4",
    27: "C#6/4 E6/4 A6/8",
    28: "D6/8 A5/8",
    29: "G5/8 Bb5/8",
    30: "D5/2 Eb5/2 D5/2 C#5/2 D5/8",
    31: "r/8 E5/4 C#5/4",
}, "psy", jefe=True, nombre_b="B · muta", op=dict(respiro=False, ambiente="psy", orquesta=dict(coro=True, celulas=True)))
OBRAS["Final_Fase2"].tema.update(cv.repetir(OBRAS["Final_Fase2"].tema, 4, 7, 20))

# Fase 3 · ANGIOGÉNESIS: grandeza y desesperación. Bajo de lamento (Re-Do-Sib-La), coro y tambores de guerra.
obra("Final_Fase3", 146, "Dm C Bb A | Dm C Bb A Gm Bb A A | F C Dm Bb Gm Eb A A | Dm C Bb A Gm Eb A A | Dm C Bb A", {
    2: "D5/8 F5/8",
    3: "E5/8 C#5/8",
    4: "A5/8! G5/4 F5/4",
    5: "E5/8 G5/4 C6/4",
    6: "D6/8! C6/4 Bb5/4",
    7: "A5/4 Bb5/4 A5/4 G#5/4",
    8: "Bb5/8! A5/4 G5/4",
    9: "F5/8 Bb5/4 D6/4",
    10: "E6/8! D6/4 C#6/4",
    11: "A5/16",
    12: "C6/8! A5/4 F5/4",
    13: "G5/8 C6/4 E6/4",
    14: "F6/8! E6/4 D6/4",
    15: "D6/12 r/4",
    16: "D6/8! Bb5/4 G5/4",
    17: "G5/8 Bb5/4 Eb6/4",
    18: "E6/4! F6/4 E6/4 D#6/4",
    19: "E6/4 C#6/4 r/8",
    20: "D6/8! C6/4 A5/4",
    21: "G5/8 C6/4 E6/4",
    22: "F6/8! E6/4 D6/4",
    23: "E6/4 F6/4 E6/4 C#6/4",
    24: "D6/8! G6/8",
    25: "G6/8 Eb6/4 Bb5/4",
    26: "A6/8! E6/8",
    27: "C#6/16",
    28: "D6/8 A5/8",
    29: "G5/8 E5/8",
    30: "F5/8 D5/8",
    31: "C#5/8 E5/8",
}, "tribal", jefe=True, nombre_b="B · la sangre", op=dict(ambiente="guerra", orquesta=dict(coro=False, celulas=True)))

# Fase 4 · COLAPSO CELULAR: heroísmo y clímax. El tema heroico pelea contra la célula y, en el clímax, gana en RE MAYOR.
obra("Final_Fase4", 174, "Dm Eb Dm A | Dm Bb C A Dm Bb Gm A | Bb C Dm Dm Bb C A A | D G A D Bm G A A | D G D A", {
    0: "D5/2! Eb5/2 D5/2 C#5/2 D5/8",
    2: "D5/2! Eb5/2 D5/2 C#5/2 D5/8",
    3: "E5/8 C#5/8",
    4: "D5/2! F5/2 A5/2 D6/6 C6/2 A5/2",
    5: "Bb5/4 F5/4 D5/4 F5/4",
    6: "C5/2! E5/2 G5/2 C6/6 Bb5/2 G5/2",
    7: "A5/4 C#6/4 E6/8",
    8: "D5/2! F5/2 A5/2 D6/6 E6/2 F6/2",
    9: "F6/8 D6/4 Bb5/4",
    10: "G5/2! Bb5/2 D6/2 G6/6 F6/2 D6/2",
    11: "E6/4 C#6/4 A5/8",
    12: "F5/2 Gb5/2 F5/2 E5/2 r/8",
    13: "r/8 C6/2 E6/2 G6/4",
    14: "A5/2 Bb5/2 A5/2 G#5/2 r/8",
    15: "r/8 D6/2 F6/2 A6/4",
    16: "F5/2 Gb5/2 F5/2 E5/2 r/8",
    17: "r/8 C6/2 E6/2 G6/4",
    18: "E6/4 C#6/4 E6/4 A6/4",
    19: "C#6/4 E6/4 r/8",
    20: "D5/2! F#5/2 A5/2 D6/6 C#6/2 A5/2",
    21: "B5/4 G5/4 D5/4 G5/4",
    22: "A5/2! C#6/2 E6/2 A6/6 G6/2 E6/2",
    23: "F#6/8 D6/8",
    24: "B5/2! D6/2 F#6/2 D6/6 C#6/2 B5/2",
    25: "D6/4 G6/4 B5/8",
    26: "C#6/4 E6/4 A6/8",
    27: "E6/16",
    28: "F#6/8 D6/8",
    29: "B5/8 G5/8",
    30: "A5/12 r/4",
    31: "r/8 E5/4 C#5/4",
}, "neuro", jefe=True, nombre_b="B · la pelea",
    op=dict(ambiente="jefe", lead=dict(onda="super", voces=3, base=1600, monto=2.0, caida=0.3, sosten=0.5, dist=1.4),
            orquesta=dict(coro=True, celulas=True), reese={"A": "jefe", "Clímax": "C"}))


# ================================================================ generar e instalar

LAS4 = list(cv.CANCIONES)   # las 4 aprobadas (compositor_v7.py)


def _componer(nombre):
    if nombre in OBRAS:
        o = OBRAS[nombre]
        c = arreglar(o)
        return c, mezclar(c, *MEZCLA[o.estilo])
    fabrica, eco_pasos, bombeo_cfg = cv.CANCIONES[nombre]
    c = fabrica()
    return c, mezclar(c, eco_pasos, bombeo_cfg)


def _manifest(nombre, bpm, muestras):
    return json.dumps({"level": nombre, "bpm": bpm, "bars": 32, "sampleRate": SR, "samples": muestras, "layers": list(CAPAS),
                       "generator": 7, "sections": SECC}, indent=2, ensure_ascii=False)


def preview_aprobada(nombre):
    """El manifest de la preview de una de las 4 aprobadas, o None si no es la que se aprobó: le faltan capas, no mide lo
    que debe o se hizo con correcciones que esa canción todavía no tiene aceptadas (una prueba A/B)."""
    try:
        datos = json.loads((PRUEBAS / nombre / "manifest.json").read_text(encoding="utf-8"))
    except (OSError, ValueError):
        return None
    completa = all((PRUEBAS / nombre / f"{capa}.ogg").exists() for capa in CAPAS)
    largo = round(32 * 16 * (60 / datos["bpm"] / 4) * SR)
    return datos if completa and datos["samples"] == largo and set(datos.get("corrections", ())) == set(cv.correcciones_de(nombre)) else None


def trabajar(tarea):
    """('preview' | 'instalar', nombre): compone, mezcla y guarda (en preview/v7 o en el juego) + una escucha."""
    modo, nombre = tarea
    datos = preview_aprobada(nombre) if modo == "instalar" and nombre in LAS4 else None
    if datos:
        # Las 4 aprobadas se instalan tal cual se escucharon (no se vuelven a sintetizar).
        destino = SALIDA / nombre
        destino.mkdir(parents=True, exist_ok=True)
        for capa in CAPAS:
            shutil.copyfile(PRUEBAS / nombre / f"{capa}.ogg", destino / f"{capa}.ogg")
        (destino / "manifest.json").write_text(_manifest(nombre, datos["bpm"], datos["samples"]), encoding="utf-8")
        return nombre, [], None
    c, capas = _componer(nombre)
    destino = (SALIDA if modo == "instalar" else PRUEBAS) / nombre
    destino.mkdir(parents=True, exist_ok=True)
    for capa, x in capas.items():
        guardar(destino / capa, x, True)
    manifest = _manifest(nombre, c.bpm, c.p.n)
    if modo == "preview":   # la preview apunta con qué correcciones se hizo; el manifest del juego no cambia
        manifest = json.dumps({**json.loads(manifest), "corrections": sorted(c.correcciones)}, indent=2, ensure_ascii=False)
    (destino / "manifest.json").write_text(manifest, encoding="utf-8")
    escucha = PRUEBAS / "escuchas"
    escucha.mkdir(parents=True, exist_ok=True)
    o = OBRAS.get(nombre)
    if o is not None and o.jefe:
        mp3(escucha / f"{nombre}.mp3", igualar(sum(capas[k] * float(peso(7, k, 1.0)) for k in CAPAS)))
    else:
        victoria = SALIDA / nombre / "Victoria.ogg"
        vic = decodificar(victoria) if victoria.exists() else None
        mp3(escucha / f"{nombre}.mp3", igualar(partida(capas, c.bpm, 7, vic)))
    return nombre, _revisar(nombre, c.acordes, c.temas), medir(capas, c.bpm, 7)


def peso(version, capa, x):
    return cv.peso(version, capa, x)


def revisar_obras(nombres):
    for nombre in nombres:
        if nombre not in OBRAS:
            continue
        o = OBRAS[nombre]
        acordes = [Acorde(a) for a in o.simbolos]
        partes = [("tema", escribir(o.tema))]
        if o.contra:
            partes.append(("contramelodía", escribir(o.contra)))
        if o.op.get("respuesta"):
            partes.append(("respuesta", escribir(o.op["respuesta"])))
        avisos = _revisar(nombre, acordes, partes)
        print(nombre, "sin avisos" if not avisos else "\n  " + "\n  ".join(avisos))


def main():
    ap = argparse.ArgumentParser(description="Música v7 de Healing Knight: el resto de las canciones")
    ap.add_argument("--nivel", action="append", help="una o varias (si no, todas)")
    ap.add_argument("--revisar", action="store_true", help="temas contra acordes, sin sintetizar")
    ap.add_argument("--preview", action="store_true", help="a Tools/Audio/preview/v7 (no toca el juego)")
    ap.add_argument("--instalar", action="store_true", help="al juego (Resources/MusicAdaptive), incluidas las 4 aprobadas")
    ap.add_argument("--procesos", type=int, default=2)
    args = ap.parse_args()
    nombres = args.nivel or (list(OBRAS) + (LAS4 if args.instalar else []))
    for n in nombres:
        if n not in OBRAS and n not in LAS4:
            ap.error(f"no conozco {n}")
    if args.revisar or not (args.preview or args.instalar):
        revisar_obras(nombres)
        return
    modo = "instalar" if args.instalar else "preview"
    with Pool(min(args.procesos, len(nombres))) as pool:
        for nombre, avisos, medida in pool.imap_unordered(trabajar, [(modo, n) for n in nombres]):
            print(f"== {nombre}", flush=True)
            for a in avisos:
                print("  aviso:", a)
            if medida:
                print("  ", json.dumps(medida, ensure_ascii=False), flush=True)


if __name__ == "__main__":
    main()
