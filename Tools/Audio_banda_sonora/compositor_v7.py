"""
COMPOSITOR v7 de Healing Knight: canciones COMPUESTAS nota por nota para las 6 capas de la música adaptativa.

Por qué existe (segunda revisión musical): en la v5/v6 el generador armaba cada canción con un ciclo de 4 acordes
que se repetía 4 veces en los 32 compases, una "melodía" que era un motivo de 6 notas movido de compás en compás
(o un arpegio), una 303 hecha con patrones al azar y la misma batería de principio a fin. Las secciones A, A', B y
B' casi no cambiaban de volumen ni de energía. Sonaba a demostración de sintetizadores, no a aventura.

Qué hace la v7 (por canción):
  - TEMA escrito a mano: frases de 4 compases con pregunta y respuesta, saltos que suben, notas largas en los puntos
    altos, una nota cumbre en el clímax y una resolución. El tema regresa transformado en cada sección (otra
    armonía, otro registro, otro ritmo).
  - ARMONÍA por secciones (no un ciclo repetido): progresiones con dominantes que empujan y cadencias.
  - FORMA de aventura en 32 compases: Intro (4) · A, el tema (8) · B, la segunda sección (8) · Clímax (8) ·
    Resolución (4). Crescendo en la B, redoble de tensión, PAUSA DRAMÁTICA de 2 tiempos y golpe en el clímax.
  - EXPLORACIÓN con composición propia en las capas que suenan explorando: Ambiente lleva un ostinato curioso y
    percusión ligera; Armonía, los acordes y una contramelodía; Melodía, el tema. Al pelear entran el Bajo (líneas
    escritas: 303, reese, rodante, EBM), la Batería (con variaciones, síncopas, redobles y cambios de ritmo) y la
    capa de Combate (stabs, el tema doblado, segunda 303 o growl, redobles y golpes), y el Ambiente se retira
    (curvas v7: ver peso()).
Por ahora son 4 canciones de PRUEBA (Estómago, Pulmones, Médula, Arterias y venas). Salen en Tools/Audio/preview/v7
y NO tocan el juego hasta que se aprueben.

Uso:
    python compositor_v7.py                       (las 4)
    python compositor_v7.py --nivel Nervioso_Medula
    python compositor_v7.py --revisar             (solo revisa los temas contra los acordes)
Necesita numpy, scipy y ffmpeg (y generar_musica_adaptativa.py en la misma carpeta).
"""
import argparse
import itertools
import json
import re
import subprocess
import zlib
from functools import lru_cache
from multiprocessing import Pool

import numpy as np

from generar_musica_adaptativa import (
    AQUI, CAPAS, REVERB, SALIDA, SR, Nivel, NotaLinea, Pista, _golpe_corazon, aro, bajo_pluck, bajo_saturado, bombo,
    burbuja, caja, campana, canto, cencerro, compuerta_ritmica, cuadrada, eco, env, envolvente_bombeo, es_compuesta, filtro,
    filtro_bucle, filtro_movil, golpe_grave, grito, guardar, hz, limitador_suave, metal, palmada, platillo_al_reves,
    platos, pluck_trance, render_linea, reverb, rhodes, rms_db, satura, sierra, sint_reese, sint_sub, stab, subida,
    supersaw, tambor, tom, zap)

PRUEBAS = AQUI / "preview" / "v7"
A, R, M, B, P, C = CAPAS   # Ambiente, Armonia, Melodia, Bajo, Percusion, Combate

# ================================================================ correcciones de la fase 1
# Cada arreglo de sonido tiene nombre y se enciende por separado: así se sabe cuál produce cada diferencia. Con todos
# apagados, las 26 canciones salen idénticas (muestra a muestra) a la v7 original. Se comprueba con comparar_v7.py.

CORRECCIONES = {   # nombre: encendida en las 22 canciones que no están aprobadas
    "armonia": True,     # el clímax entra con sus acordes (Cancion.k)
    "orquesta": True,    # la Fase 1 del Homúnculo recibe su orquesta (arreglar)
    "zumbido": True,     # el zumbido de Ambiente en neurofunk y liquid está en la tónica (estilo_neuro)
    "costura": True,     # sin chasquidos en Ambiente: ni en la unión del loop ni en cada pulso de sangre
    "paneo": True,       # el paneo también mueve los instrumentos que ya son estéreo (estereo)
    "reverb": True,      # la misma reverb con una FFT rápida: no cambia el sonido, solo lo que tarda (reverb)
    "bombeo": True,      # el bombo empuja al bajo también en neurofunk y liquid (sidechain)
    "pausa": True,       # la pausa dramática también calla las colas (Cancion.silencio)
    "sobremuestreo": True,   # la saturación de las voces continuas no ensucia los agudos (satura)
    "volumen": True,     # Combate se mide solo en los compases en que suena (mezclar)
}

# Las 4 aprobadas salen tal como se aprobaron. Para aceptar un arreglo en una de ellas, DESPUÉS de oír su A/B, se
# escribe aquí su nombre: "Nervioso_Medula": ("armonia", "costura").
ACEPTADAS = {"Digestivo_Estomago": (), "Respiratorio_Pulmones": (), "Nervioso_Medula": (), "Circulatorio_ArteriasVenas": ()}

_solo = None   # solo para comparar (ver usar_solo)


def usar_solo(nombres):
    """Para comparar y para el A/B: enciende únicamente estas correcciones, en cualquier canción, aprobada o no.
    [] = la v7 original; ["todas"] = todas. No se usa al instalar."""
    global _solo
    faltan = set(nombres) - set(CORRECCIONES) - {"todas"}
    if faltan:
        raise ValueError(f"no conozco estas correcciones: {sorted(faltan)}; hay {list(CORRECCIONES)}")
    _solo = frozenset(CORRECCIONES if "todas" in nombres else nombres)


def correcciones_de(nombre):
    """Los arreglos que lleva una canción."""
    if _solo is not None:
        return _solo
    return frozenset(ACEPTADAS[nombre] if nombre in ACEPTADAS else (k for k, encendida in CORRECCIONES.items() if encendida))


# ================================================================ teoría

NOMBRE = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}
ALTERA = {"#": 1, "b": -1, "": 0}


def nota(txt):
    """'C#5' -> 73 (C4 = 60, A4 = 69)."""
    m = re.fullmatch(r"([A-G])([#b]?)(-?\d)", txt)
    if not m:
        raise ValueError(f"nota mal escrita: {txt!r}")
    return 12 * (int(m[3]) + 1) + NOMBRE[m[1]] + ALTERA[m[2]]


CALIDAD = {"": (0, 4, 7), "m": (0, 3, 7), "7": (0, 4, 7, 10), "m7": (0, 3, 7, 10), "maj7": (0, 4, 7, 11),
           "sus4": (0, 5, 7), "sus2": (0, 2, 7), "dim": (0, 3, 6), "5": (0, 7)}


class Acorde:
    def __init__(self, simbolo):
        m = re.fullmatch(r"([A-G])([#b]?)([a-z0-9]*)", simbolo)
        if not m or m[3] not in CALIDAD:
            raise ValueError(f"acorde mal escrito: {simbolo!r}")
        self.simbolo = simbolo
        self.raiz = (NOMBRE[m[1]] + ALTERA[m[2]]) % 12
        self.intervalos = CALIDAD[m[3]]
        self.tonos = sorted({(self.raiz + i) % 12 for i in self.intervalos})
        self.tercera = next((i for i in self.intervalos if i in (3, 4)), None)

    def raiz_en(self, lo):
        """La raíz como nota MIDI entre lo y lo + 11."""
        return lo + (self.raiz - lo) % 12


def voces_de(ac, previo=None, lo=52, hi=72, n=4):
    """El acorde repartido en n voces entre lo y hi, moviéndose lo menos posible desde el anterior."""
    cand = [m for m in range(lo, hi + 1) if m % 12 in ac.tonos]
    centro = (lo + hi) / 2
    mejor, minimo = None, 1e9
    for combo in itertools.combinations(cand, min(n, len(cand))):
        pcs = {m % 12 for m in combo}
        if ac.raiz not in pcs or (ac.tercera is not None and (ac.raiz + ac.tercera) % 12 not in pcs):
            continue
        costo = sum(abs(a - b) for a, b in zip(combo, previo)) if previo else abs(np.mean(combo) - centro) * 2
        costo += 3 * sum(1 for a, b in zip(combo, combo[1:]) if b - a <= 2)       # racimos que ensucian
        costo += 1.5 * (len(combo) - len(pcs))                                     # notas repetidas
        if combo[0] < 55 and combo[1] - combo[0] < 7:                              # abajo, mejor abierto
            costo += 2
        if costo < minimo:
            mejor, minimo = combo, costo
    return [int(m) for m in mejor]


def escribir(partitura, octava=0):
    """{compás: 'D5/2 r/1 D5/1^ A5/4! ...'} -> [NotaLinea]. Cada compás tiene que sumar 16 dieciseisavos.
    /n = largo en dieciseisavos (si falta, el de antes) · ! acento · ^ resbala hasta la siguiente · . staccato."""
    notas = []
    for compas, txt in sorted(partitura.items()):
        paso, largo = 0.0, 2.0
        for tok in txt.split():
            m = re.fullmatch(r"(r|[A-G][#b]?-?\d)(?:/(\d+(?:\.\d+)?))?([!^.]*)", tok)
            if not m:
                raise ValueError(f"compás {compas}: no entiendo {tok!r}")
            if m[2]:
                largo = float(m[2])
            if m[1] != "r":
                suena = largo * (0.5 if "." in m[3] else 1.0)
                notas.append(NotaLinea(compas * 16 + paso, suena, nota(m[1]) + 12 * octava, "!" in m[3], "^" in m[3]))
            paso += largo
        if abs(paso - 16) > 1e-6:
            raise ValueError(f"compás {compas} suma {paso:g} dieciseisavos, no 16: {txt!r}")
    return notas


REL = {"R": 0, "b2": 1, "2": 2, "4": 5, "5": 7, "b6": 8, "6": 9, "7": 10}


def tokens_rel(txt):
    """Patrón relativo al acorde: 'R! r R+12^ 3 5 7 5-12 b2' (3 = la tercera del acorde que suena)."""
    out = []
    for tok in txt.split():
        if tok in ("r", "."):
            out.append(None)
            continue
        m = re.fullmatch(r"(R|b2|2|3|4|5|b6|6|7)([+-]\d+)?([!^]*)", tok)
        if not m:
            raise ValueError(f"no entiendo {tok!r} en {txt!r}")
        out.append((m[1], int(m[2] or 0), "!" in m[3], "^" in m[3]))
    return out


def altura(tok, ac, raiz):
    nombre, mas = tok[0], tok[1]
    semis = (ac.tercera if ac.tercera is not None else 7) if nombre == "3" else REL[nombre]
    return raiz + semis + mas


# ================================================================ instrumentos nuevos

def sint_lead(onda="sierra", base=1200.0, monto=3.0, ataque=0.005, caida=0.2, sosten=0.3, q=1.0, dist=1.3,
              vib_hz=5.5, vib_cents=10.0, vib_retraso=0.2, desafino=0.004, voces=2, cuchara=0.0):
    """Voz solista para render_linea (legato y slides): osciladores desafinados, filtro con envolvente
    (ataque → caída → sostén), vibrato que entra después del ataque (como un cantante) y, con 'cuchara', la nota
    entra un poquito abajo (así suenan los metales)."""
    def sintetizar(d):
        f, desde, acc = d["f"], d["desde"], d["acento"]
        t = np.arange(len(f)) / SR
        vib = np.exp(np.log(2) * vib_cents / 1200 * np.sin(2 * np.pi * vib_hz * t) * np.clip((desde - vib_retraso) / 0.3, 0, 1))
        ff = f * vib
        if cuchara:
            ff = ff * (1 - cuchara * np.exp(-desde / 0.03))
        if onda == "super":
            x = sum(sierra(ff * (1 + k * desafino), None, 0.17 * j) for j, k in enumerate(np.linspace(-1, 1, voces))) / np.sqrt(voces)
        elif onda == "cuadrada":
            x = cuadrada(ff * (1 - desafino)) + cuadrada(ff * (1 + desafino), None, 0.31)
        else:
            x = sierra(ff * (1 - desafino)) + sierra(ff * (1 + desafino), None, 0.31)
        forma = np.minimum(1, desde / ataque) * (sosten + (1 - sosten) * np.exp(-np.maximum(0, desde - ataque) / caida))
        corte = np.minimum(base * (1 + monto * forma * (1 + 0.4 * acc)), 15000)
        y = satura(filtro_movil(x, corte, q) * dist, dist, d.get("sobre", 1))
        return filtro(y * d["compuerta"] * (1 + 0.2 * acc), 70.0, "highpass")
    return sintetizar


def sint_acid(c, curva, abajo, arriba, q, dist, caida, onda="sierra"):
    """La 303 con el filtro AUTOMATIZADO por compás ('curva', 0 cerrado … 1 abierto): cerrada en la intro, se abre en
    la B (tensión) y queda abierta en el clímax (liberación)."""
    curva = np.asarray(curva, dtype=float)

    def sintetizar(d):
        total = len(d["f"])
        x = ((np.arange(total) - d["W"]) / c.p.n) % 1.0 * 32
        i = np.floor(x).astype(int) % 32
        fr = x - np.floor(x)
        v = curva[i] * (1 - fr) + curva[(i + 1) % 32] * fr
        corte_base = abajo * (arriba / abajo) ** np.clip(v, 0, 1)
        acc = d["acento"]
        envf = np.exp(-d["desde"] / (caida * (1 - 0.4 * acc)))
        corte = np.minimum(corte_base * (1 + (2.5 + 2.5 * acc) * envf), 12000)
        osc = sierra(d["f"]) if onda == "sierra" else cuadrada(d["f"]) * 1.4
        y = filtro_movil(filtro_movil(osc, corte, q + 3 * acc), corte, 0.6)
        y = y * d["compuerta"] * (1 + 0.45 * acc)
        return filtro(filtro(satura(y * dist, dist, d.get("sobre", 1)), 35.0, "highpass"), 8500.0)
    return sintetizar


@lru_cache(maxsize=512)
def metales(midi, dur, brillo=1.0):
    """Metales sintetizados (trompetas, cornos): dos sierras y una octava abajo, la nota entra un poquito abajo y el
    filtro se abre con el soplido. Para los acordes heroicos."""
    n = max(2, int(dur * SR))
    t = np.arange(n) / SR
    f = float(hz(midi)) * (1 - 0.02 * np.exp(-t / 0.03))
    x = sierra(f * 0.997) + sierra(f * 1.003, None, 0.4) + 0.4 * sierra(f * 0.5, None, 0.2)
    soplo = np.minimum(1, t / 0.04) * (0.5 + 0.5 * np.exp(-t / 0.3))
    y = filtro_movil(x, 350 + 2800 * brillo * soplo, 1.1)
    return (satura(y * 1.5, 1.6) * env(n, 0.008, 0.08)).astype(np.float32)


# ================================================================ la canción

SECC = ["Intro"] * 4 + ["A"] * 8 + ["B"] * 8 + ["Clímax"] * 8 + ["Resolución"] * 4
INICIO = {"Intro": 0, "A": 4, "B": 12, "Clímax": 20, "Resolución": 28}
VEL = {"X": 1.0, "x": 0.72, "o": 0.42, "-": 0.25}
RAMPA = int(0.004 * SR)   # al terminar la pausa el volumen vuelve en 4 ms (así no truena)


class Cancion:
    """32 compases con su progresión, su dinámica (volumen de la composición por compás) y la pausa dramática."""

    def __init__(self, nombre, bpm, acordes, dinamica, swing=0.0, pausa=(19, 8, 16), nombre_b="B"):
        self.nombre, self.bpm = nombre, bpm
        self.correcciones = correcciones_de(nombre)
        self.p = Pista(Nivel(bpm, 0, [], [], [], [], "v7", "", swing, 7), 32)
        self.p.balance = "paneo" in self.correcciones
        self.p.sobre = 2 if "sobremuestreo" in self.correcciones else 1
        self.acordes = [Acorde(a) for a in acordes.replace("|", " ").split()]
        if len(self.acordes) != 32 or len(dinamica) != 32:
            raise ValueError(f"{nombre}: {len(self.acordes)} acordes y {len(dinamica)} valores de dinámica (deben ser 32)")
        self.pausa = pausa
        self.nombre_b = nombre_b
        self.rng = np.random.default_rng(zlib.crc32(nombre.encode()))
        self.e = self._envolvente(dinamica)
        self.e_pausa = self._envolvente([1.0] * 32)
        self.temas = []   # (nombre, notas) para revisarlos contra los acordes

    @property
    def paso(self):
        return self.p.paso

    def seccion(self, c):
        return SECC[c % 32]

    def pos(self, c):
        return c - INICIO[self.seccion(c)]

    def _envolvente(self, valores):
        n = self.p.n
        x = np.arange(n) / n * 32
        i = np.floor(x).astype(int)
        fr = (x - i).astype(np.float32)
        v = np.asarray(valores, dtype=np.float32)
        e = v[i % 32] * (1 - fr) + v[(i + 1) % 32] * fr
        c, a, b = self.pausa
        i0, i1 = self.p.muestra(c * 16 + a), self.p.muestra(c * 16 + b)
        r = int(0.03 * SR)
        e[i0 - r:i0] *= np.linspace(1, 0, r, dtype=np.float32)
        e[i0:i1] = 0
        e[i1:i1 + RAMPA] *= np.linspace(0, 1, RAMPA, dtype=np.float32)
        return e

    def silencio(self):
        """La pausa para la mezcla ya hecha: baja en 30 ms, calla las colas (reverb, eco y salida de los acordes) y vuelve
        justo ANTES del golpe, para no tocarle el ataque."""
        c, a, b = self.pausa
        i0, i1, r = self.p.muestra(c * 16 + a), self.p.muestra(c * 16 + b), int(0.03 * SR)
        e = np.ones(self.p.n, np.float32)
        e[i0 - r:i0] = np.linspace(1, 0, r)
        e[i0:i1 - RAMPA] = 0
        e[i1 - RAMPA:i1] = np.linspace(0, 1, RAMPA)
        return e

    def pausado(self, s):
        c, a, b = self.pausa
        return c * 16 + a <= s % 512 < c * 16 + b

    def k(self, s):
        i = self.p.muestra(s) % self.p.n
        if "armonia" in self.correcciones:
            # La pausa termina en una rampa que arranca en 0: lo que entraba justo ahí (los acordes del compás 20, el
            # golpe del clímax) leía volumen 0 y no sonaba. Esas notas leen el volumen del final de la rampa.
            fin = self.p.muestra(self.pausa[0] * 16 + self.pausa[2]) % self.p.n
            if fin <= i < fin + RAMPA:
                i = fin + RAMPA
        return float(self.e[i % self.p.n])

    def corto(self, s, largo):
        """Si una nota choca con la pausa, se acorta: así la pausa queda en silencio de verdad."""
        c, a, _ = self.pausa
        ini = c * 16 + a
        return max(0.5, ini - s) if s < ini < s + largo else largo

    def evento(self, capa, x, s, g=1.0, pan=0.0, rev=0.0, eco=0.0, bombeo=False, dinamica=True, cruza_pausa=False):
        if not cruza_pausa and self.pausado(s):
            return
        self.p.poner(capa, x, s, g * (self.k(s) if dinamica else 1.0), pan, rev, eco, bombeo)

    def marca_bombo(self, s):
        """Este golpe empuja el "sidechain" (las capas con bombeo bajan con él)."""
        if not self.pausado(s):
            self.p.bombos.append(self.p.muestra(s) % self.p.n)

    def linea(self, capa, notas, sintetizar, puerta, g, pan=0.0, rev=0.0, eco=0.0, bombeo=False):
        y = render_linea(self.p, notas, sintetizar, puerta) * self.e
        self.p.continua(capa, y.astype(np.float32), g, pan, rev, eco, bombeo)

    def tema(self, nombre, notas):
        self.temas.append((nombre, notas))
        return notas

    def golpes(self, capa, c, patron, sonido, g=1.0, pan=0.0, rev=0.0, eco=0.0, kick=False, jitter=0.0):
        """Un compás de batería: 'X' fuerte, 'x' normal, 'o' fantasma, '-' muy suave, '.' nada. El largo del
        patrón decide la rejilla (16 = dieciseisavos, 32 = fusas, 12 = tresillos)."""
        paso = 16 / len(patron)
        for i, ch in enumerate(patron):
            if ch == ".":
                continue
            v = VEL[ch] * ((1 + float(self.rng.uniform(-jitter, jitter))) if jitter else 1.0)
            s = c * 16 + i * paso
            if self.pausado(s):
                continue
            self.p.poner(capa, sonido, s, g * v, pan, rev, eco)
            if kick:
                self.marca_bombo(s)

    def acordes_pad(self, capa, compases, g, brillo, lo=52, hi=72, n=4, ataque=0.3, salida=0.6, voces=5, ancho=0.16,
                    rev=0.5, compuerta=None, bombeo=False):
        """Acordes largos (cuerdas / pads) con conducción de voces. brillo: número o función del compás."""
        prev = None
        for c in compases:
            v = voces_de(self.acordes[c], prev, lo, hi, n)
            prev = v
            dur = round(self.corto(c * 16, 16) * self.paso + salida, 3)
            br = float(brillo(c) if callable(brillo) else brillo)
            for j, m in enumerate(v):
                x = supersaw(m, dur, voces, ancho, br, ataque, salida, j)
                if compuerta is not None:
                    x = x * compuerta_ritmica(self.p, len(x), compuerta)[:, None]
                self.evento(capa, x, c * 16, g, (j - (n - 1) / 2) * 0.3, rev=rev, bombeo=bombeo)

    def stabs(self, capa, compases, patrones, hacer, g, lo=57, hi=74, n=3, rev=0.15, eco=0.0, bombeo=False):
        """Acordes cortos con ritmo (patrón por sección)."""
        prev = None
        for c in compases:
            pat = patrones.get(self.seccion(c))
            if not pat:
                continue
            v = voces_de(self.acordes[c], prev, lo, hi, n)
            prev = v
            for i, ch in enumerate(pat):
                if ch == ".":
                    continue
                for j, m in enumerate(v):
                    self.evento(capa, hacer(m), c * 16 + i * 16 / len(pat), g * VEL[ch], (j - (n - 1) / 2) * 0.35,
                                rev=rev, eco=eco, bombeo=bombeo)

    def bajo_rel(self, compases, patron_de, lo, largo=1.0, pedal=None):
        """Notas de un bajo escrito en relación al acorde (patrón por compás) -> [NotaLinea]."""
        notas = []
        for c in compases:
            pat = patron_de(c)
            if not pat:
                continue
            ac = Acorde(pedal[c]) if pedal and c in pedal else self.acordes[c]
            raiz = ac.raiz_en(lo)
            toks = tokens_rel(pat)
            paso = 16 / len(toks)
            for i, tok in enumerate(toks):
                if tok:
                    notas.append(NotaLinea(c * 16 + i * paso, largo * paso, altura(tok, ac, raiz), tok[2], tok[3]))
        return notas


def transiciones(c, capa, raiz, redoble):
    """Lo que convierte el cambio de sección en un acontecimiento (en la capa de Combate):
    redoble que crece (negras → corcheas → semicorcheas → fusas), subida de ruido que atraviesa la pausa, platillo al
    revés y el GOLPE del clímax; y platillos al revés hacia la A y la B."""
    pa = c.paso
    for cc, pat in ((16, "x...x...x...x..."), (17, "x.x.x.x.x.x.x.x."), (18, "xxxxxxxxxxxxxxxx"), (19, "x" * 16 + "." * 16)):
        for i, ch in enumerate(pat):
            if ch == ".":
                continue
            s = cc * 16 + i * 16 / len(pat)
            c.evento(capa, redoble, s, 0.2 + 0.75 * ((s - 256) / 56) ** 1.6, 0.0, rev=0.25, dinamica=False)
    c.evento(capa, subida(32 * pa, 7, 1.3), 18 * 16, 0.45, rev=0.3, dinamica=False)
    r = platillo_al_reves(16 * pa)
    c.evento(capa, r, 20 * 16 - len(r) / SR / pa, 0.5, rev=0.2, dinamica=False)
    c.evento(capa, golpe_grave(raiz, 2.0, 3), 20 * 16, 1.0, rev=0.45, dinamica=False)
    c.evento(capa, platos("crash"), 20 * 16, 0.55, rev=0.3, dinamica=False)
    for cc in (4, 12):
        r = platillo_al_reves(8 * pa)
        c.evento(capa, r, cc * 16 - len(r) / SR / pa, 0.3, rev=0.2, dinamica=False)


def subida_pulso(n, vueltas, segundos=0.005):
    """0..1 que sube en 5 ms al empezar cada una de las 'vueltas' del loop: un pulso que entra de golpe truena."""
    return np.minimum(1, (np.arange(n) / n * vueltas) % 1.0 * (n / SR / vueltas) / segundos)


def repetir(partitura, desde, hasta, destino):
    """Copia los compases desde..hasta (incluido) de una partitura a partir de 'destino'."""
    return {destino + k - desde: partitura[k] for k in range(desde, hasta + 1) if k in partitura}


# ================================================================ ESTÓMAGO · acid house, 128 BPM, Re menor
# "El ácido despierta": extraño (Re frigio con Mib en la intro), aventurero (salto de quinta del tema) y con groove.
# Intro Dm Eb · A (tema) Dm Bb C Dm / Dm Bb Gm A · B (descubrimiento, sube a Fa mayor) F C Gm Bb / F C Bb A ·
# Clímax (el tema con otra armonía, Bb C: épico) · Resolución Dm Eb Dm A (la dominante regresa a la intro).

ACORDES_ESTOMAGO = "Dm Eb Dm Eb | Dm Bb C Dm Dm Bb Gm A | F C Gm Bb F C Bb A | Bb C Dm A Bb C Gm A | Dm Eb Dm A"
CONTRA_ESTOMAGO = {12: "A4/16", 13: "G4/16", 14: "G4/8 F4/8", 15: "F4/16", 16: "A4/16", 17: "C5/8 E5/8", 18: "D5/16",
                   19: "C#5/8 r/8"}

TEMA_ESTOMAGO = {
    0: "D5/8 r/8",
    2: "D5/2 r/1 D5/1^ A5/8 r/4",
    4: "D5/2! r/1 D5/1^ A5/4 G5/2 F5/2 E5/2 F5/2",
    5: "D5/6 r/2 F5/2 E5/2 D5/2 C5/2",
    6: "E5/2! r/1 E5/1^ C6/4 Bb5/2 A5/2 G5/2 F5/2",
    7: "E5/4 D5/8 r/4",
    8: "D5/2! r/1 D5/1^ A5/4 G5/2 F5/2 E5/2 F5/2",
    9: "D5/6 r/2 F5/2 G5/2 A5/2 Bb5/2",
    10: "D6/4! C6/2 Bb5/2 A5/2 G5/2 Bb5/2 A5/2",
    11: "E5/4 C#5/2 E5/2 A5/8",
    12: "F5/2! r/1 F5/1^ C6/4 A5/2 G5/2 F5/2 G5/2",
    13: "G5/6 r/2 E5/2 F5/2 G5/2 A5/2",
    14: "Bb5/4 A5/2 G5/2 D5/4 G5/4",
    15: "F5/8 D5/4 F5/4",
    16: "F5/2! r/1 F5/1^ C6/4 A5/2 G5/2 F5/2 G5/2",
    17: "G5/6 r/2 C6/2 D6/2 E6/2 C6/2",
    18: "D6/4! C6/2 Bb5/2 A5/4 G5/4",
    19: "E5/2 A5/2 C#6/4 r/8",
    20: "D5/2! r/1 D5/1^ A5/4 G5/2 F5/2 E5/2 F5/2",
    21: "E5/6 r/2 G5/2 F5/2 E5/2 D5/2",
    22: "F5/2! r/1 F5/1^ D6/4 C6/2 Bb5/2 A5/2 G5/2",
    23: "A5/4 C#6/4 E6/8!",
    24: "F5/2! r/1 F5/1^ D6/4 C6/2 Bb5/2 A5/2 Bb5/2",
    25: "G5/2! r/1 G5/1^ E6/4 D6/2 C6/2 Bb5/2 C6/2",
    26: "A5/2! r/1 A5/1^ F6/4 E6/2 D6/2 C6/2 D6/2",
    27: "E6/8! C#6/4 A5/4",
    28: "D6/8 A5/4 F5/4",
    29: "G5/8 Eb5/4 D5/4",
    30: "D5/12 r/4",
    31: "r/8 E5/2 C#5/2 A4/4",
}

ACID = {   # 303 escrita (relativa al acorde): R raíz, 3 tercera, 5 quinta, 7 séptima; ! acento, ^ slide
    "intro1": "R! r r R r r R+12^ R r R! r r R r 3 r",
    "intro2": "R! r r R r b2^ R r r R! r r R+12 r b2 r",        # sobre Mib el bajo sigue en Re (pedal)
    "A":      "R! R R+12^ R r R! 3 R 5^ R+12 R r 7! R+12^ R 5-12",
    "fin":    "R! R R+12 R R! R 3 5 R+12! 7 5 3 R! R+12 7 5",
    "B":      "R! r R+12 R R^ 5 R+12! r R 3 5^ 7 R! r R+12 7",
    "C":      "R! R+12 R R+12! R 5^ R+12 R R! R+12 3 R+12! R 7^ R+12 5",
}


def estomago():
    c = Cancion("Digestivo_Estomago", 128,
                ACORDES_ESTOMAGO,
                [0.55, 0.6, 0.66, 0.75] + [0.85] * 7 + [0.9] + [0.8, 0.82, 0.84, 0.86, 0.9, 0.93, 0.96, 1.0]
                + [1.0] * 8 + [0.88, 0.78, 0.68, 0.6], swing=0.08, nombre_b="B · descubrimiento")
    pa = c.paso
    secs = range(32)

    # ---- Melodía: el tema (lead cuadrado con resonancia, salto de quinta con slide: "¡uop!")
    c.linea(M, c.tema("tema", escribir(TEMA_ESTOMAGO)),
            sint_lead("cuadrada", base=1100, monto=4.0, ataque=0.004, caida=0.16, sosten=0.25, q=2.5, dist=1.4,
                      vib_hz=5.5, vib_cents=10), 0.85, 0.5, rev=0.25, eco=0.25)

    # ---- Bajo: la 303 escrita; el filtro abre en la B y se queda abierto en el clímax
    def patron(cc):
        sec = c.seccion(cc)
        if sec == "Intro":
            return ACID["intro1" if cc % 2 == 0 else "intro2"]
        if sec == "B":
            return ACID["fin"] if cc == 15 else ACID["B"]
        if sec == "Clímax":
            return ACID["fin"] if cc == 27 else ACID["C"]
        return ACID["fin"] if cc in (7, 11) else ACID["A"]
    curva = ([0.1, 0.15, 0.2, 0.28] + [0.35, 0.38, 0.4, 0.42, 0.45, 0.48, 0.5, 0.55]
             + [0.5, 0.55, 0.6, 0.66, 0.72, 0.78, 0.85, 0.92] + [1.0, 0.95, 1.0, 0.95, 1.0, 0.97, 1.0, 1.0] + [0.7, 0.5, 0.35, 0.2])
    pedal = {0: "Dm", 1: "Dm", 2: "Dm", 3: "Dm"}
    c.linea(B, c.bajo_rel(secs, patron, 36, pedal=pedal), sint_acid(c, curva, 180.0, 2600.0, 7.5, 2.5, 0.16), 0.55, 0.5,
            bombeo=True, eco=0.06)

    # ---- Armonía: cuerdas cálidas (se abren por sección) y una contramelodía en la B
    brillo = {"Intro": 1200, "A": 1600, "B": 2200, "Clímax": 3000, "Resolución": 1400}
    c.acordes_pad(R, secs, 0.1, lambda cc: brillo[c.seccion(cc)], lo=50, hi=70, ataque=0.35, salida=0.7)
    for nt in c.tema("contramelodía", escribir(CONTRA_ESTOMAGO)):
        dur = round(c.corto(nt.inicio, nt.largo) * pa + 0.4, 3)
        c.evento(R, supersaw(nt.midi, dur, 5, 0.12, 2600.0, 0.18, 0.4, 7), nt.inicio, 0.16, 0.2, rev=0.45)

    # ---- Ambiente (explorar): el estómago que revuelve, burbujas, un ostinato curioso en tresillo y percusión ligera
    n = c.p.n
    t = np.arange(n) / n
    ruido = filtro_bucle(c.rng.normal(0, 1, n), 140.0) * 6 * (0.55 + 0.45 * np.sin(2 * np.pi * 4 * t))
    c.p.continua(A, (ruido * c.e_pausa).astype(np.float32), 0.15)   # fondo: debajo del ostinato
    for _ in range(48):
        s = float(c.rng.uniform(0, 512))
        ac = c.acordes[int(s // 16) % 32]
        c.evento(A, burbuja(ac.raiz_en(62) + int(c.rng.choice([0, 7, 12])), 0.15), s, 0.1, float(c.rng.uniform(-0.8, 0.8)), rev=0.4)
    prev = None
    for cc in range(2, 32):
        v = voces_de(c.acordes[cc], prev, 57, 74, 3)
        prev = v
        for s, m in zip((0, 3, 6, 8, 11, 14), (v[0], v[2], v[1], v[0] + 12, v[2], v[1])):
            c.evento(A, burbuja(m, pa * 2.2), cc * 16 + s, 0.22 if s in (0, 8) else 0.15, 0.4 if s % 2 else -0.4, rev=0.25, eco=0.3)
    for cc in range(4, 32):
        c.golpes(A, cc, "o.x.o.x.o.x.o.x.", platos("shaker"), 0.16, jitter=0.15)
        c.golpes(A, cc, "............x...", aro(), 0.18)

    # ---- Percusión: house con variaciones, cencerro en B y clímax, ride en el clímax, toms al cerrar cada sección
    K, CL, CH, OH, CB, RD = bombo("house"), palmada(0), platos("cerrado"), platos("abierto"), cencerro(), platos("ride")
    for cc in secs:
        sec, pos = c.seccion(cc), c.pos(cc)
        if sec == "Intro":
            c.golpes(P, cc, "X.......X......." if cc < 2 else "X...X...X...X...", K, 0.9, kick=True)
            c.golpes(P, cc, "..x...x...x...x." if cc < 2 else "xo.oxo.oxo.oxo.o", CH, 0.35, jitter=0.1)
            if cc == 3:
                c.golpes(P, cc, "....X.......XxXX", CL, 0.5)
            continue
        if sec == "Resolución":
            c.golpes(P, cc, "X...X...X...X..." if cc < 31 else "X.......X.......", K, 0.95, kick=True)
            c.golpes(P, cc, "xo.oxo.oxo.oxo.o", CH, 0.33, jitter=0.1)
            if cc < 30:
                c.golpes(P, cc, "....X.......X...", CL, 0.55)
                c.golpes(P, cc, "..X...X...X...X.", OH, 0.28)
            if cc == 31:
                c.golpes(P, cc, "............x.xx", CL, 0.45)
            continue
        fin8, fin4 = pos == 7, pos % 4 == 3
        c.golpes(P, cc, "X...X...X...X..." if sec == "A" or fin8 else "X...X...X...X.x.", K, 1.0, kick=True)
        c.golpes(P, cc, "....X.......X.XX" if fin4 and not fin8 else "....X.......X...", CL, 0.6)
        c.golpes(P, cc, "..X...X...X...X.", OH, 0.32)
        c.golpes(P, cc, "xo.oxo.oxo.oxo.o", CH, 0.32, jitter=0.12)
        if sec == "Clímax":
            c.golpes(P, cc, "....X.......X...", caja("house", 1), 0.35)
            c.golpes(P, cc, "X.x.X.x.X.x.X.x.", RD, 0.12, pan=-0.3)
        if sec in ("B", "Clímax"):
            c.golpes(P, cc, "...X..x....X....", CB, 0.22, pan=0.35, eco=0.2)
        if fin8:
            for j, s in enumerate((12, 13, 14, 15)):
                c.evento(P, tom(4 - j * 3), cc * 16 + s, 0.45, -0.4 + j * 0.25, rev=0.2, dinamica=False)
    for cc, g in ((4, 0.5), (12, 0.5), (20, 0.6), (24, 0.32), (28, 0.3)):
        c.evento(P, platos("crash"), cc * 16, g, rev=0.3, dinamica=False)

    # ---- Combate: stabs de acid house, el tema doblado abajo, una segunda 303 que contesta y las transiciones
    c.stabs(C, secs, {"A": "X..x..x...x.....", "B": "x.....x.x.....x.", "Clímax": "X..x..x.X..x..x."},
            lambda m: stab(m, round(pa * 1.6, 3)), 0.13, eco=0.15, bombeo=True)
    c.stabs(C, (28, 29), {"Resolución": "X.......x......."}, lambda m: stab(m, round(pa * 1.6, 3)), 0.11, bombeo=True)
    doble = {k: TEMA_ESTOMAGO[k] for k in list(range(8, 12)) + list(range(20, 28))}
    c.linea(C, c.tema("doble", escribir(doble, -1)),
            sint_lead("sierra", base=900, monto=3.0, ataque=0.005, caida=0.25, sosten=0.4, q=1.2, dist=1.8, vib_cents=8,
                      desafino=0.006), 0.85, 0.5, pan=-0.15, rev=0.2, eco=0.1)
    acid2 = "r r R+12! R r R+12 7^ 5 r 3! R r R+12^ 7 5 r"
    curva2 = [0.0] * 12 + [0.3, 0.38, 0.46, 0.54, 0.62, 0.7, 0.78, 0.6] + [1.0] * 8 + [0.4, 0.2, 0.1, 0.0]
    c.linea(C, c.bajo_rel(list(range(12, 19)) + list(range(20, 28)), lambda cc: acid2, 48),
            sint_acid(c, curva2, 300.0, 3800.0, 9.0, 2.0, 0.12, "cuadrada"), 0.55, 0.3, pan=0.3, eco=0.2)
    transiciones(c, C, 26, caja("house", 4))
    return c


# ================================================================ PULMONES · trance, 138 BPM, La menor
# "Alas de aire": libertad y espacio. Tema que sube por saltos (La → Mi → La → Do) y vuela hasta Sol6 en el clímax.
# Intro Am F E · A (tema) Am F C G / Am F C E · B = RESPIRO (sin bombo: pads abiertos y el tema largo y emotivo,
# mientras en Combate crece el redoble) F G Em Am / F G Am E · Clímax (el DROP) · Resolución F G Am E.

ACORDES_PULMONES = "Am Am F E | Am F C G Am F C E | F G Em Am F G Am E | Am F C G F G Am Am | F G Am E"

TEMA_PULMONES = {
    0: "A4/12 r/4",
    2: "r/8 E5/4 A5/4",
    3: "B5/8 G#5/8",
    4: "E5/6^ A5/4 B5/2 C6/4",
    5: "C6/6 A5/4 F5/2 A5/4",
    6: "G5/6 E5/4 G5/2 C6/4",
    7: "B5/8 D6/4 B5/4",
    8: "E5/6^ A5/4 B5/2 C6/4",
    9: "C6/6 D6/4 E6/2 F6/4",
    10: "E6/6 D6/4 C6/2 G5/4",
    11: "G#5/8 B5/4 E6/4",
    12: "A5/12 C6/4",
    13: "B5/8 G5/4 D6/4",
    14: "E6/8 D6/4 B5/4",
    15: "C6/12 E5/4",
    16: "A5/6 C6/4^ F6/6",
    17: "E6/6 D6/4 B5/6",
    18: "C6/8 A5/4 E6/4",
    19: "E6/4 G#5/4 r/8",
    24: "C6/6 D6/4 E6/2 F6/4",
    25: "D6/6 B5/4 D6/2^ G6/4",
    26: "E6/8 C6/4 A5/4",
    27: "C6/4 B5/4 A5/4 E5/4",
    28: "A5/8 C6/8",
    29: "B5/8 D6/8",
    30: "C6/12 r/4",
    31: "r/8 B4/4 G#4/4",
}
TEMA_PULMONES.update(repetir(TEMA_PULMONES, 4, 7, 20))


def pulmones():
    c = Cancion("Respiratorio_Pulmones", 138,
                ACORDES_PULMONES,
                [0.6, 0.65, 0.72, 0.8] + [0.85] * 8 + [0.75, 0.78, 0.8, 0.83, 0.86, 0.9, 0.95, 1.0] + [1.0] * 8
                + [0.88, 0.78, 0.7, 0.62], nombre_b="B · respiro")
    pa = c.paso
    secs = range(32)

    # ---- Melodía: el tema en un supersaw suave, legato, con vibrato tardío y slides en los saltos grandes
    c.linea(M, c.tema("tema", escribir(TEMA_PULMONES)),
            sint_lead("super", base=1800, monto=1.4, ataque=0.02, caida=0.45, sosten=0.55, q=0.8, dist=1.1, vib_hz=5.0,
                      vib_cents=16, vib_retraso=0.3, desafino=0.007, voces=3), 0.96, 0.5, rev=0.35, eco=0.3)

    # ---- Bajo rodante (contratiempos en semicorcheas); se calla en el respiro y regresa con el drop
    def bajo_de(cc):
        sec = c.seccion(cc)
        if sec == "B" or cc < 2:
            return None
        if sec == "Intro" or cc >= 30:
            return "r r R r r r R r r r R r r r R r"
        if c.pos(cc) % 4 == 3:
            return "r R R r r R R r r R R r r R+12 5 3"
        return "r R R R r R R R r R R R r R R R+12"
    for nt in c.bajo_rel(secs, bajo_de, 33):
        c.evento(B, bajo_pluck(nt.midi, round(pa * 0.9, 3), 1.0, 12.0), nt.inicio, 0.5, bombeo=True)

    # ---- Armonía: pads que respiran; "trancegate" en la A (ritmo para explorar), abiertos y anchos en el respiro y el clímax
    gate = [1, 0, 1, 1, 0, 1, 0, 1, 1, 0, 1, 0, 1, 1, 0, 1]
    c.acordes_pad(R, range(0, 4), 0.1, 1500, lo=52, hi=72, ataque=0.8, salida=0.8, voces=7)
    c.acordes_pad(R, range(4, 12), 0.11, 2400, lo=52, hi=72, ataque=0.05, salida=0.3, voces=7, compuerta=gate)
    c.acordes_pad(R, range(12, 20), 0.1, 3400, lo=50, hi=76, n=5, ataque=0.6, salida=0.9, voces=7, rev=0.6)
    c.acordes_pad(R, range(20, 28), 0.11, 4200, lo=50, hi=76, n=5, ataque=0.08, salida=0.6, voces=7, rev=0.5)
    c.acordes_pad(R, range(28, 32), 0.1, 1800, lo=52, hi=72, ataque=0.5, salida=0.8, voces=7)

    # ---- Ambiente (explorar): aire que entra y sale cada 2 compases, arpegio suave en corcheas y percusión ligera
    n = c.p.n
    t = np.arange(n) / n
    aire = filtro_bucle(c.rng.normal(0, 1, n), [500, 3000], "bandpass") * (0.15 + 0.85 * np.sin(np.pi * 16 * t) ** 2)
    c.p.continua(A, (aire * c.e_pausa).astype(np.float32), 0.22, rev=0.3)   # fondo: debajo del arpegio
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

    # ---- Percusión: trance; en el respiro solo palmas suaves; fills al cerrar frases
    K, CL, CH, OH, RD, SN = bombo("trance"), palmada(1), platos("cerrado"), platos("abierto"), platos("ride"), caja("house", 2)
    for cc in secs:
        sec, pos = c.seccion(cc), c.pos(cc)
        if sec == "B":
            if cc < 16:
                c.golpes(P, cc, "....x.......x...", CL, 0.35)
            continue
        if sec == "Intro" or cc >= 30:
            c.golpes(P, cc, "X...X...X...X...", K, 0.75 if sec == "Intro" else 0.85, kick=True)
            if cc >= 2:
                c.golpes(P, cc, "..x...x...x...x.", CH, 0.3)
            if cc == 31:
                c.golpes(P, cc, "............xxxx", SN, 0.35)
            continue
        c.golpes(P, cc, "X...X...X...X...", K, 1.0, kick=True)
        c.golpes(P, cc, "....X.......X...", CL, 0.55)
        c.golpes(P, cc, "..X...X...X...X.", OH, 0.3)
        c.golpes(P, cc, "xo.oxo.oxo.oxo.o", CH, 0.3, jitter=0.1)
        if sec == "Clímax":
            c.golpes(P, cc, "x.x.x.x.x.x.x.x.", RD, 0.12, pan=0.3)
            c.golpes(P, cc, "....X.......X...", SN, 0.3)
        if pos % 8 == 7:
            c.golpes(P, cc, "........x.x.xxxx", SN, 0.45)
        elif pos % 4 == 3:
            c.golpes(P, cc, "............xxxx", SN, 0.4)
    for cc, g in ((4, 0.5), (12, 0.4), (20, 0.6), (24, 0.32), (28, 0.3)):
        c.evento(P, platos("crash"), cc * 16, g, rev=0.35, dinamica=False)

    # ---- Combate: arpegio de semicorcheas que empuja, el tema doblado en el clímax y la subida al drop
    prev = None
    for cc in list(range(8, 12)) + list(range(16, 20)) + list(range(20, 30)):
        v = voces_de(c.acordes[cc], prev, 64, 79, 4)
        prev = v
        ext = v + [m + 12 for m in v]
        suave = 0.6 if c.seccion(cc) == "B" else 1.0
        for s, idx in enumerate((0, 1, 2, 3, 2, 1, 2, 3, 0, 1, 2, 4, 3, 2, 1, 2)):
            c.evento(C, pluck_trance(ext[idx], round(pa * 1.2, 3), 1.3), cc * 16 + s, (0.13 if s % 4 == 0 else 0.1) * suave,
                     0.35 * np.sin(s * 0.8), rev=0.15, eco=0.2, bombeo=True)
    c.linea(C, c.tema("doble", escribir({k: TEMA_PULMONES[k] for k in range(20, 28)}, -1)),
            sint_lead("super", base=2600, monto=1.2, ataque=0.01, caida=0.5, sosten=0.6, q=0.7, dist=1.2, vib_cents=10,
                      desafino=0.009, voces=5), 0.96, 0.5, pan=0.1, rev=0.3, eco=0.15)
    transiciones(c, C, 33, caja("house", 2))
    return c


# ================================================================ MÉDULA · neurofunk, 172 BPM, Mi menor
# "Impulso": peligro y adrenalina. Tema eléctrico y sincopado (Mi-Sol-Si que cae por grados), armonía con la
# dominante mayor (Si) que tensa. Intro Em C B · A Em C Am B / Em C D B · B = MEDIO TIEMPO (bombo en 1, caja en 3,
# pregunta del tema y respuesta) C D Em Em / C D B B · Clímax (doble tiempo, growl) · Resolución Em C B B.

ACORDES_MEDULA = "Em Em C B | Em C Am B Em C D B | C D Em Em C D B B | Em C Am B Em C D B | Em C B B"
RESPUESTA_MEDULA = {15: "G5/2 F#5/2 E5/2 D5/2 B4/8", 19: "D#5/4 F#5/4 r/8"}

TEMA_MEDULA = {
    2: "r/8 E5/2 G5/2 B5/4",
    3: "F#5/8 r/8",
    4: "E5/2! G5/2 B5/3 A5/1 G5/2 F#5/2 E5/4",
    5: "r/2 G5/2 E5/2 G5/2 C6/6! B5/2",
    6: "A5/2! C6/2 E6/3 D6/1 C6/2 B5/2 A5/4",
    7: "r/2 F#5/2 D#5/2 F#5/2 B5/8!",
    8: "E5/2! G5/2 B5/3 A5/1 G5/2 F#5/2 E5/4",
    9: "r/2 G5/2 E5/2 G5/2 C6/2 D6/2^ E6/4!",
    10: "F#6/4! E6/2 D6/2 A5/4 D6/4",
    11: "D#6/6! B5/2 F#5/4 B5/4",
    12: "E6/4! r/4 G5/2 E5/2 C6/4",
    13: "D6/4! r/4 A5/2 F#5/2 D6/4",
    14: "E6/8 B5/4 G5/4",
    15: "r/16",
    16: "E6/4! r/4 G5/2 E5/2 C6/4",
    17: "F#6/4! r/4 D6/2 A5/2 F#6/4",
    18: "D#6/8! F#6/8",
    19: "F#6/4 D#6/4 r/8",
    28: "B5/8 G5/4 E5/4",
    29: "E5/8 G5/8",
    30: "F#5/16",
}
TEMA_MEDULA.update(repetir(TEMA_MEDULA, 4, 11, 20))

REESE = {   # (paso, largo, nota relativa, movimiento del filtro: 0 abre, 1 vaivén 1/8, 2 vaivén 1/16, 3 cierra, 4 tresillo)
    "drone": [(0, 16, "R", 0)],
    "A": [(0, 3, "R", 0), (3, 3, "R", 1), (6, 2, "R+12", 3), (8, 3, "R", 2), (11, 3, "5", 1), (14, 2, "R", 4)],
    "B": [(0, 6, "R", 1), (6, 2, "R+12", 3), (8, 8, "R", 2)],
    "C": [(0, 2, "R", 0), (2, 1, "R+12", 3), (3, 3, "R", 1), (6, 1, "R+12", 3), (7, 3, "R", 2), (10, 2, "5", 1),
          (12, 2, "R+12", 3), (14, 2, "7", 4)],
    "res": [(0, 8, "R", 1), (8, 8, "R", 3)],
}


def medula():
    c = Cancion("Nervioso_Medula", 172,
                ACORDES_MEDULA,
                [0.6, 0.65, 0.72, 0.8] + [0.88] * 8 + [0.8, 0.82, 0.84, 0.86, 0.9, 0.93, 0.97, 1.0] + [1.0] * 8
                + [0.88, 0.8, 0.7, 0.62], nombre_b="B · medio tiempo")
    pa = c.paso
    secs = range(32)

    # ---- Melodía: lead eléctrico, mordido y corto
    c.linea(M, c.tema("tema", escribir(TEMA_MEDULA)),
            sint_lead("sierra", base=1300, monto=5.0, ataque=0.002, caida=0.09, sosten=0.22, q=2.2, dist=2.0, vib_hz=6.0,
                      vib_cents=8, vib_retraso=0.15, desafino=0.008), 0.72, 0.5, rev=0.25, eco=0.3)

    # ---- Bajo: reese escrito (ritmo de 3+3+2 que empuja) + sub
    notas = []
    for cc in secs:
        sec = c.seccion(cc)
        pat = {"Intro": "drone" if cc < 2 else "A", "A": "A", "B": "B", "Clímax": "C", "Resolución": "res"}[sec]
        ac = c.acordes[cc]
        raiz = ac.raiz_en(36)
        for s, largo, tok, mov in REESE[pat]:
            notas.append(NotaLinea(cc * 16 + s, largo, altura(tokens_rel(tok)[0], ac, raiz), False, False, mov))
    bombeo = "bombeo" in c.correcciones
    c.linea(B, notas, sint_reese(c.p, 160.0, 1700.0, 2.2, 2.2), 0.92, 0.55, bombeo=bombeo)
    c.linea(B, [NotaLinea(nt.inicio, nt.largo, nt.midi - 12) for nt in notas], sint_sub, 0.95, 0.4, bombeo=bombeo)

    # ---- Armonía: pads oscuros y, en la B, una respuesta de rhodes cuando el tema calla
    brillo = {"Intro": 1200, "A": 1500, "B": 1900, "Clímax": 2500, "Resolución": 1300}
    c.acordes_pad(R, secs, 0.1, lambda cc: brillo[c.seccion(cc)], lo=50, hi=69, ataque=0.25, salida=0.5)
    for nt in c.tema("respuesta", escribir(RESPUESTA_MEDULA)):
        c.evento(R, rhodes(nt.midi, round(nt.largo * pa + 0.4, 3)), nt.inicio, 0.35, 0.2, rev=0.4, eco=0.3)

    # ---- Ambiente (explorar): zumbido eléctrico, chispas, rhodes curioso en medio tiempo y percusión ligera
    n = c.p.n
    seg = n / SR
    tt = np.arange(n) / SR
    zumbido = sum(np.sin(2 * np.pi * round(f * seg) / seg * tt) / k for k, f in enumerate((55.0, 110.0, 165.0, 220.0), 1))
    filtrar = filtro_bucle if "costura" in c.correcciones else filtro   # filtro() arranca en frío y no empata con el final
    zumbido = filtrar(zumbido, 600.0) * (0.6 + 0.4 * np.sin(2 * np.pi * 8 * tt / seg))
    c.p.continua(A, (zumbido * c.e_pausa).astype(np.float32), 0.15)
    for k in range(40):
        c.evento(A, zap(k % 4), float(c.rng.uniform(0, 512)), 0.08, float(c.rng.uniform(-0.8, 0.8)), rev=0.4)
    prev = None
    for cc in range(2, 32):
        v = voces_de(c.acordes[cc], prev, 52, 71, 4)
        prev = v
        for s, idx in zip((0, 4, 6, 8, 12), (0, 2, 3, 1, 2)):
            c.evento(A, rhodes(v[idx], round(pa * 3, 3)), cc * 16 + s, 0.2, 0.3 if s % 8 else -0.3, rev=0.4, eco=0.3)
    for cc in range(4, 32):
        c.golpes(A, cc, "....x.......x...", aro(), 0.18)
        c.golpes(A, cc, "o.o.o.o.o.o.o.o.", platos("shaker"), 0.12, jitter=0.15)

    # ---- Percusión: breakbeat (dos pasos con notas fantasma); medio tiempo en la B; fills y redobles
    K, SN, SG, CH, OH, RD = bombo("dnb"), caja("dnb", 0), caja("dnb", 2), platos("cerrado"), platos("abierto"), platos("ride")
    for cc in secs:
        sec, pos = c.seccion(cc), c.pos(cc)
        if sec == "Intro":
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
        if cc >= 30:
            c.golpes(P, cc, "X.......x.......", K, 0.85, kick=True)
            c.golpes(P, cc, "........X.......", SN, 0.6)
            c.golpes(P, cc, "x.o.x.o.x.o.x.o.", CH, 0.3)
            if cc == 31:
                c.golpes(P, cc, "............xXXX", SN, 0.5)
            continue
        c.golpes(P, cc, "X.........X....." if pos % 2 == 0 else "X.........X..X..", K, 1.0, kick=True)
        c.golpes(P, cc, "....X.......X...", SN, 0.8)
        c.golpes(P, cc, ".......o.o....o.", SG, 0.35)
        c.golpes(P, cc, "xoxoxoxoxoxoxoxo" if sec == "Clímax" else "x.o.x.o.x.o.x.o.", CH, 0.3, jitter=0.12)
        c.golpes(P, cc, "..............x.", OH, 0.25)
        if sec == "Clímax":
            c.golpes(P, cc, "x...x...x...x...", RD, 0.12)
        if pos % 8 == 7:
            c.golpes(P, cc, "........xXxXXxXX", SN, 0.55)
        elif pos % 4 == 3:
            c.golpes(P, cc, "............XxXX", SN, 0.5)
    for cc, g in ((4, 0.5), (12, 0.5), (20, 0.6), (24, 0.32), (28, 0.3)):
        c.evento(P, platos("crash"), cc * 16, g, rev=0.3, dinamica=False)

    # ---- Combate: stabs, growl que "habla" en el clímax, el tema doblado, chispas y transiciones
    c.stabs(C, secs, {"A": "...X..x....X..x.", "B": "X.......X.......", "Clímax": "X..X..x.X..X.x.."},
            lambda m: stab(m, round(pa * 1.8, 3), True), 0.12, lo=52, hi=69, eco=0.15)
    growl = []
    for cc in range(20, 28):
        ac = c.acordes[cc]
        raiz = ac.raiz_en(48)
        for s, largo, tok, mov in ((4, 2, "R", 2), (6, 2, "3", 1), (10, 2, "5-12", 2), (12, 4, "R", 4)):
            growl.append(NotaLinea(cc * 16 + s, largo, altura(tokens_rel(tok)[0], ac, raiz), False, False, mov))
    c.linea(C, growl, sint_reese(c.p, 400.0, 2600.0, 3.0, 2.8), 0.85, 0.35, pan=-0.2)
    c.linea(C, c.tema("doble", escribir({k: TEMA_MEDULA[k] for k in range(20, 28)}, -1)),
            sint_lead("cuadrada", base=900, monto=4.0, ataque=0.002, caida=0.1, sosten=0.3, q=1.8, dist=2.6, vib_cents=5),
            0.72, 0.45, pan=0.15, rev=0.2, eco=0.1)
    for cc in (20, 22, 24, 26):
        c.evento(C, zap(cc % 4), cc * 16, 0.35, 0.5, rev=0.3, dinamica=False)
    transiciones(c, C, 28, caja("dnb", 3))
    return c


# ================================================================ ARTERIAS Y VENAS · industrial + tribal, 124 BPM, La menor
# "La gran corriente": monumental y heroico. Tema de metales con ritmo con puntillo (ta-da TAA), coro, taikos
# ceremoniales y bajo EBM al galope (la sangre empujada). Intro = latido (dos por compás: 62 por minuto)
# Am F E · A Am F G Am / Am F Dm E · B = CEREMONIA (taikos en 3 contra 2, coro, sube a Do) F G C Am / F G E E ·
# Clímax: el tema una octava arriba, bombo industrial en negras y el tema original en los metales · Resolución Am F E E.

ACORDES_ARTERIAS = "Am Am F E | Am F G Am Am F Dm E | F G C Am F G E E | Am F G C Am F Dm E | Am F E E"

TEMA_ARTERIAS = {
    0: "A4/8 r/8",
    2: "r/8 A4/3! E5/1 E5/4",
    3: "G#5/4 B5/4 E5/8",
    4: "A4/3! E5/1 E5/4 D5/2 C5/2 D5/4",
    5: "C5/3! A4/1 F5/8 E5/4",
    6: "D5/3! B4/1 G5/4 F5/2 E5/2 D5/4",
    7: "E5/12 r/4",
    8: "A4/3! E5/1 E5/4 D5/2 C5/2 D5/4",
    9: "C5/3! A4/1 F5/4 G5/2 A5/2 C6/4",
    10: "D6/8! C6/2 A5/2 F5/4",
    11: "E5/3! G#5/1 B5/4 E6/8",
    12: "F5/3! C5/1 C6/8 A5/4",
    13: "G5/3! D5/1 D6/8 B5/4",
    14: "C6/4! B5/2 A5/2 G5/4 E5/4",
    15: "A5/12 r/4",
    16: "F5/3! C5/1 C6/8 A5/4",
    17: "G5/3! D5/1 D6/4 E6/4 D6/4",
    18: "E6/8! B5/4 G#5/4",
    19: "E5/4 r/12",
    20: "A5/3! E6/1 E6/4 D6/2 C6/2 D6/4",
    21: "C6/3! A5/1 F6/8 E6/4",
    22: "D6/3! B5/1 G6/4 F6/2 E6/2 D6/4",
    23: "E6/12 r/4",
    24: "A5/3! E6/1 E6/4 D6/2 C6/2 D6/4",
    25: "C6/3! A5/1 F6/4 E6/2 D6/2 C6/4",
    26: "D6/8! F6/4 A6/4",
    27: "B5/3! E6/1 G#6/4 E6/8",
    28: "A5/16",
    29: "F5/8 A5/8",
    30: "G#5/8 B5/8",
    31: "E5/8 r/8",
}


def arterias():
    c = Cancion("Circulatorio_ArteriasVenas", 124,
                ACORDES_ARTERIAS,
                [0.6, 0.65, 0.72, 0.8] + [0.85] * 8 + [0.82, 0.84, 0.86, 0.88, 0.9, 0.93, 0.96, 1.0] + [1.0] * 8
                + [0.88, 0.8, 0.7, 0.62], nombre_b="B · ceremonia")
    pa = c.paso
    secs = range(32)

    # ---- Melodía: metales heroicos (el filtro se abre con el soplido, la nota entra un poquito abajo)
    c.linea(M, c.tema("tema", escribir(TEMA_ARTERIAS)),
            sint_lead("sierra", base=550, monto=3.2, ataque=0.07, caida=0.5, sosten=0.6, q=0.9, dist=1.25, vib_hz=5.0,
                      vib_cents=14, vib_retraso=0.22, desafino=0.004, cuchara=0.03), 0.9, 0.5, rev=0.35, eco=0.15)

    # ---- Bajo EBM: latido en la intro, galope en la A, síncopa en la ceremonia, galope con octavas en el clímax
    def bajo_de(cc):
        sec = c.seccion(cc)
        if sec == "Intro":
            return "R! r r r r r r r R r r r r r r r" if cc < 2 else "R r R r R r R r R r R r R r R r"
        if sec == "B":
            return "R! r r R r r R r R! r r R r r R r"
        if sec == "Clímax":
            return "R! r R R+12 R! r R R+12 R! r R R+12 R! r R+12 R"
        if sec == "Resolución":
            return "R! r r r R r r r R! r r r R r r r"
        return "R! r R R R! r R R R! r R R R! r R R"
    for nt in c.bajo_rel(secs, bajo_de, 33):
        c.evento(B, bajo_saturado(nt.midi, round(pa * 0.85, 3), 1.2, 14.0), nt.inicio, 0.5 * (1.25 if nt.acento else 1.0), bombeo=True)

    # ---- Armonía: coro ("o" al explorar, "a" en la ceremonia y el clímax) sobre cuerdas graves
    vocal = {"Intro": "o", "A": "o", "B": "a", "Clímax": "a", "Resolución": "u"}
    prev = None
    for cc in secs:
        v = voces_de(c.acordes[cc], prev, 52, 71, 4)
        prev = v
        dur = round(c.corto(cc * 16, 16) * pa + 0.5, 3)
        for j, m in enumerate(v):
            c.evento(R, canto(m, dur, vocal[c.seccion(cc)], 3, 0.3), cc * 16, 0.08, (j - 1.5) * 0.3, rev=0.55)
    c.acordes_pad(R, secs, 0.08, 900, lo=40, hi=57, n=3, ataque=0.5, salida=0.6, voces=5, rev=0.4)

    # ---- Ambiente (explorar): la sangre que corre empujada por el corazón, latido, metales de tubería y percusión ligera
    n = c.p.n
    t = np.arange(n) / n
    pulso = 0.35 + 0.65 * np.exp(-((t * 64) % 1.0) * 5)
    if "costura" in c.correcciones:   # antes subía 9 dB en una sola muestra
        pulso = 0.35 + (pulso - 0.35) * subida_pulso(n, 64)
    sangre = filtro_bucle(c.rng.normal(0, 1, n), 320.0) * 4 * pulso
    c.p.continua(A, (sangre * c.e_pausa).astype(np.float32), 0.25)
    for cc in secs:
        for s in (0, 8):
            c.evento(A, _golpe_corazon(1.0), cc * 16 + s, 0.4, rev=0.2)
            c.evento(A, _golpe_corazon(0.6), cc * 16 + s + 1.0, 0.4, rev=0.2)
    prev = None
    for cc in range(2, 32):
        v = voces_de(c.acordes[cc], prev, 64, 81, 3)
        prev = v
        for s, idx in zip((0, 3, 8, 11), (0, 2, 1, 2)):
            c.evento(A, campana(v[idx], 1.2, 1.41, 1.8, 3.0), cc * 16 + s, 0.13, 0.4 if s % 2 else -0.4, rev=0.45, eco=0.3)
    for cc in range(4, 32):
        c.golpes(A, cc, "x..x..x...x.....", tambor("djembe_tono", 0), 0.14, jitter=0.15)
        c.golpes(A, cc, "o.o.o.o.o.o.o.o.", platos("shaker"), 0.1, jitter=0.15)

    # ---- Percusión: taikos ceremoniales, caja de fierro, metales; bombo industrial solo en el clímax
    TK = [tambor("taiko", v) for v in range(3)]
    SU, SN, K, MT = tambor("surdo", 1), caja("industrial", 0), bombo("industrial"), metal(620.0, 5.0, 1)
    for cc in secs:
        sec, pos = c.seccion(cc), c.pos(cc)
        if sec == "Intro" or cc >= 30:
            c.golpes(P, cc, "X.x.....X.x.....", TK[0], 0.9, kick=True)
            if cc in (3, 31):
                c.golpes(P, cc, "............x.xX", SU, 0.6)
            continue
        if sec == "B":
            c.golpes(P, cc, "X.....X.....X...", TK[1], 0.95, kick=True)
            c.golpes(P, cc, "..x..x..x..x..x.", SU, 0.45)
            c.golpes(P, cc, "........X.......", SN, 0.7)
            c.golpes(P, cc, "o.o.o.o.o.o.o.o.", platos("shaker"), 0.15)
            if cc == 15:
                c.golpes(P, cc, "........XxXxXXXX", TK[2], 0.6)
            continue
        c.golpes(P, cc, "X..x..x.X..o.x.x", TK[0], 0.95, kick=True)
        c.golpes(P, cc, "....x.......x...", SU, 0.5)
        c.golpes(P, cc, "....X.......X...", SN, 0.75)
        c.golpes(P, cc, "..X...X...X...X." if sec == "Clímax" else "..o...o...o...o.", MT, 0.3 if sec == "Clímax" else 0.22, pan=0.3)
        if sec == "Clímax":
            c.golpes(P, cc, "X...X...X...X...", K, 0.9, kick=True)
        if pos % 8 == 7:
            for j, s in enumerate(range(8, 16)):
                c.evento(P, tom(3 - j), cc * 16 + s, 0.4 + 0.05 * j, -0.4 + j * 0.1, rev=0.25, dinamica=False)
        elif pos % 4 == 3:
            c.golpes(P, cc, "............XxXX", TK[2], 0.55)
    for cc, g in ((4, 0.45), (12, 0.45), (20, 0.6), (24, 0.32), (28, 0.3)):
        c.evento(P, platos("crash"), cc * 16, g, rev=0.35, dinamica=False)

    # ---- Combate: acordes de metales con el ritmo de la ceremonia, el tema original en los metales en el clímax,
    #      gritos de la tribu y las transiciones (redoble de tambor grave)
    c.stabs(C, secs, {"A": "X.....X.....X...", "B": "X..x..X...x.X...", "Clímax": "X..X..X.X..X..X."},
            lambda m: metales(m, round(pa * 2.5, 3)), 0.1, lo=52, hi=69, n=4, rev=0.3)
    c.stabs(C, (28, 29), {"Resolución": "X.......X......."}, lambda m: metales(m, round(pa * 3, 3)), 0.09, lo=52, hi=69, n=4, rev=0.3)
    c.linea(C, c.tema("doble", escribir(repetir(TEMA_ARTERIAS, 4, 11, 20))),
            sint_lead("sierra", base=420, monto=2.8, ataque=0.06, caida=0.6, sosten=0.65, q=0.8, dist=1.5, vib_cents=10,
                      desafino=0.006, voces=3, cuchara=0.03), 0.9, 0.5, pan=-0.15, rev=0.3, eco=0.1)
    for cc in (20, 24):
        c.evento(C, grito("a", cc % 3), cc * 16, 0.4, rev=0.4, dinamica=False)
    transiciones(c, C, 33, tambor("surdo", 2))
    return c


CANCIONES = {"Digestivo_Estomago": (estomago, 3, (0.32, 0.12)), "Respiratorio_Pulmones": (pulmones, 3, (0.5, 0.16)),
             "Nervioso_Medula": (medula, 3, (0.5, 0.1)), "Circulatorio_ArteriasVenas": (arterias, 4, (0.3, 0.14))}

# Lo que se revisa contra los acordes sin sintetizar nada (--revisar).
PARTITURAS = {
    "Digestivo_Estomago": (ACORDES_ESTOMAGO, {"tema": TEMA_ESTOMAGO, "contramelodía": CONTRA_ESTOMAGO}),
    "Respiratorio_Pulmones": (ACORDES_PULMONES, {"tema": TEMA_PULMONES}),
    "Nervioso_Medula": (ACORDES_MEDULA, {"tema": TEMA_MEDULA, "respuesta": RESPUESTA_MEDULA}),
    "Circulatorio_ArteriasVenas": (ACORDES_ARTERIAS, {"tema": TEMA_ARTERIAS}),
}


# ================================================================ mezcla

VOL_V7 = {"Ambiente": -25.0, "Armonia": -24.0, "Melodia": -21.0, "Bajo": -21.0, "Percusion": -19.5, "Combate": -23.0}

# Combate calla en parte del loop. Medido en el loop entero, cuanto más calla más fuerte sale cuando toca (hasta 4.6 dB de
# diferencia entre canciones). -21 en los compases en que suena es lo que ya tiene la canción de en medio del catálogo.
VOL_ACTIVO = {"Combate": -21.0}


def rms_activo_db(x, compases=32):
    """RMS (dB) solo de los compases en que la capa suena: no cuentan los que quedan 10 dB por debajo del promedio (la
    misma compuerta que usa la medida LUFS)."""
    largo = len(x) / compases
    v = np.array([np.mean(np.square(x[int(i * largo):int((i + 1) * largo)], dtype=np.float64)) for i in range(compases)])
    return 10 * np.log10(np.mean(v[v > np.mean(v) / 10]) + 1e-24)


def mezclar(c, eco_pasos=3, bombeo=(0.3, 0.12)):
    """Igual que componer() del generador: reverb y eco por capa, bombeo (sidechain), cada capa a su volumen y la
    mezcla completa a ~-17 dB RMS (como las demás canciones)."""
    p = c.p
    env_b = envolvente_bombeo(p, *bombeo)
    semilla = zlib.crc32(c.nombre.encode()) % 1000
    rapida = "reverb" in c.correcciones
    capas = {}
    for capa in CAPAS:
        total = np.zeros((p.n, 2))
        for pre in ("", "b"):
            seco = p.buses.get((capa, pre + "seco"))
            if seco is None:
                continue
            y = seco.astype(np.float64)
            rv = p.buses.get((capa, pre + "rev"))
            if rv is not None:
                y += reverb(rv, *REVERB[capa], semilla=semilla, rapida=rapida)
            ec = p.buses.get((capa, pre + "eco"))
            if ec is not None:
                e = eco(ec, p.paso, eco_pasos)
                y += e + 0.3 * reverb(e, *REVERB[capa], semilla=semilla + 1, rapida=rapida)
            if pre == "b":
                y *= env_b[:, None]
            total += y
        corte = {"Bajo": 30.0, "Percusion": 30.0, "Ambiente": 45.0, "Combate": 40.0}.get(capa, 90.0)
        total = filtro_bucle(total, corte, "highpass")
        if capa in ("Percusion", "Combate"):
            total = limitador_suave(total, 0.45)
        if "pausa" in c.correcciones and capa not in (A, C):   # Combate trae la subida que cruza la pausa; Ambiente es el
            total *= c.silencio()[:, None]                     # fondo que siempre suena: sin su cola, explorar se corta en seco
        capas[capa] = total
    for capa, objetivo in VOL_V7.items():
        if np.max(np.abs(capas[capa])) > 0:
            medida = rms_db(capas[capa])
            if "volumen" in c.correcciones and capa in VOL_ACTIVO:
                objetivo, medida = VOL_ACTIVO[capa], rms_activo_db(capas[capa])
            capas[capa] *= 10 ** ((objetivo - medida) / 20)
    suma = sum(capas.values())
    k = 10 ** ((-16.9 - rms_db(suma)) / 20)
    k = min(k, 1.3 / max(np.max(np.abs(suma)), 1e-9), min(0.98 / max(np.max(np.abs(x)), 1e-9) for x in capas.values()))
    return {capa: (x * k).astype(np.float32) for capa, x in capas.items()}


# ================================================================ cómo suenan en el juego (curvas de capas)

def _rampa(a, b, x):
    t = np.clip((np.asarray(x, dtype=float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def peso(version, capa, x):
    """Volumen de cada capa según la intensidad. v5 = AdaptiveMusic.LayerWeight de hoy. v7 = propuesta: el Ambiente
    (la composición de exploración) se retira al pelear y la Melodía se oye más al explorar."""
    x = np.asarray(x, dtype=float)
    if version >= 7:
        return {A: 1 - 0.7 * _rampa(0.3, 0.9, x), R: 0.8 + 0.2 * _rampa(0, 0.5, x), M: 0.7 + 0.3 * _rampa(0.2, 0.6, x),
                B: _rampa(0.12, 0.4, x), P: _rampa(0.3, 0.6, x), C: _rampa(0.6, 0.92, x)}[capa]
    return {A: 1 - 0.3 * _rampa(0.6, 1, x), R: 0.7 + 0.3 * _rampa(0, 0.3, x), M: 0.45 + 0.55 * _rampa(0.3, 0.7, x),
            B: _rampa(0.15, 0.45, x), P: _rampa(0.3, 0.6, x), C: _rampa(0.65, 0.95, x)}[capa]


def a_intensidad(capas, version, x, segundos=None):
    total = sum(capas[capa] * float(peso(version, capa, x)) for capa in CAPAS)
    if segundos:
        total = np.resize(total, (int(segundos * SR), 2))
    return total


GUION = [(0.0, 0.0, "Explorando"), (26.0, 0.38, "Enemigos cerca"), (40.0, 0.75, "Arena"), (58.0, 1.0, "Última oleada"),
         (78.0, 0.0, "¡Arena limpia! (victoria) y a explorar")]


def partida(capas, bpm, version, victoria=None, segundos=106.0, guion=GUION):
    """Una partida simulada con la misma lógica del juego: la intensidad sube en 1.2 s, espera 3 s y baja en 4 s; al
    limpiar la arena suena la Victoria en el siguiente tiempo, la canción baja mientras tanto y se calma pronto."""
    n = int(segundos * SR)
    dt = 0.01
    tiempos = np.arange(0, segundos, dt)
    t_vic = guion[-1][0]
    beat = 60.0 / bpm
    at = np.ceil(t_vic / beat) * beat
    largo_vic = len(victoria) / SR if victoria is not None else 0.0
    inten, espera, duck = 0.0, 0.0, 1.0
    I, D = [], []
    for tt in tiempos:
        meta = [g for t0, g, _ in guion if t0 <= tt][-1]
        if victoria is not None and abs(tt - t_vic) < dt / 2:
            espera = tt + 1.0
        if meta >= inten:
            inten = min(meta, inten + dt / 1.2)
            if meta > 0.05:
                espera = max(espera, tt + 3.0)
        elif tt > espera:
            inten = max(meta, inten - dt / 4.0)
        bajando = victoria is not None and at - 0.05 <= tt < at + largo_vic - 0.25
        duck = max(0.22, duck - dt / 0.15) if bajando else min(1.0, duck + dt / 0.6)
        I.append(inten)
        D.append(duck)
    m = np.arange(n) / SR
    duck_s = np.interp(m, tiempos, D)
    total = np.zeros((n, 2))
    for capa in CAPAS:
        w = peso(version, capa, np.interp(m, tiempos, I))
        total += np.resize(capas[capa], (n, 2)) * (w * duck_s)[:, None]
    if victoria is not None:
        i = int(at * SR)
        k = min(len(victoria), n - i)
        total[i:i + k] += victoria[:k]
    return total


def igualar(x, objetivo=-18.0):
    """Mismo volumen (RMS) y picos redondeados: así se comparan las versiones con justicia."""
    x = x * 10 ** ((objetivo - rms_db(x)) / 20)
    return np.tanh(x * 1.1) / 1.1


# ================================================================ medir

def medir(capas, bpm, version):
    """Para el informe: volumen por sección explorando y peleando, y cuánto se repite la armonía cada 8 compases
    (parecido del "color" de notas de cada compás con el de 8 compases después: 1 = igualito)."""
    barra = 60.0 / bpm * 4 * SR
    out = {}
    for nombre, x in (("explorar", 0.0), ("pelear", 1.0)):
        mono = a_intensidad(capas, version, x).mean(axis=1)
        rms = [rms_db(mono[int(i * barra):int((i + 1) * barra)]) for i in range(32)]
        por_sec = {}
        for i, s in enumerate(SECC):
            por_sec.setdefault(s, []).append(10 ** (rms[i] / 10))
        out[nombre] = {s: round(10 * np.log10(np.mean(v)), 1) for s, v in por_sec.items()}
    mono = a_intensidad(capas, version, 1.0).mean(axis=1)
    cromas = []
    for i in range(32):
        seg = mono[int(i * barra):int((i + 1) * barra)]
        X = np.abs(np.fft.rfft(seg * np.hanning(len(seg)))) ** 2
        f = np.fft.rfftfreq(len(seg), 1 / SR)
        sel = (f > 80) & (f < 3000)
        clase = np.round(12 * np.log2(f[sel] / 440.0)).astype(int) % 12
        v = np.bincount(clase, weights=X[sel], minlength=12)
        cromas.append(v / (np.linalg.norm(v) + 1e-12))
    out["repite_cada_8"] = round(float(np.mean([cromas[i] @ cromas[(i + 8) % 32] for i in range(32)])), 3)
    return out


def revisar(c):
    """Notas largas o en tiempo fuerte que no son del acorde ni una tensión (9a, 6a, 7a, 11a en menor)."""
    return _revisar(c.nombre, c.acordes, c.temas)


def revisar_partitura(nombre):
    acordes, partes = PARTITURAS[nombre]
    return _revisar(nombre, [Acorde(a) for a in acordes.replace("|", " ").split()],
                    [(k, escribir(v)) for k, v in partes.items()])


def _revisar(cancion, acordes, temas):
    avisos = []
    for nombre, notas in temas:
        for nt in notas:
            s = nt.inicio % 512
            cc, paso = int(s // 16), s % 16
            if not (paso % 4 == 0 or nt.largo >= 4):
                continue
            ac = acordes[cc]
            rel = (nt.midi - ac.raiz) % 12
            permitido = {2, 9} | ({5, 10} if ac.tercera == 3 else {11} if ac.tercera == 4 else set())
            if nt.midi % 12 not in ac.tonos and rel not in permitido:
                avisos.append(f"{cancion} {nombre}: compás {cc} paso {paso:g}, nota {nt.midi} sobre {ac.simbolo} (+{rel})")
    return avisos


# ================================================================ guardar

def decodificar(ruta):
    a = subprocess.run(["ffmpeg", "-v", "error", "-i", str(ruta), "-f", "s16le", "-ac", "2", "-ar", str(SR), "-"],
                       capture_output=True, check=True).stdout
    return (np.frombuffer(a, np.int16).astype(np.float32) / 32768).reshape(-1, 2)


def mp3(ruta, x, segundos=None):
    x = np.asarray(x, dtype=np.float64)
    if segundos:
        x = x[:int(segundos * SR)].copy()
        f = int(1.5 * SR)
        x[-f:] *= np.linspace(1, 0, f)[:, None]
    datos = (np.clip(x, -1, 1) * 32767).astype("<i2").tobytes()
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "s16le", "-ar", str(SR), "-ac", "2", "-i", "-", "-b:a", "128k",
                    str(ruta)], input=datos, check=True)


def hacer(nombre):
    """Compone, mezcla y guarda una canción de prueba + sus escuchas (explorar, pelear y partida) y, si ya hay una
    versión en el juego, la partida con ella para comparar."""
    fabrica, eco_pasos, bombeo_cfg = CANCIONES[nombre]
    c = fabrica()
    capas = mezclar(c, eco_pasos, bombeo_cfg)
    carpeta = PRUEBAS / nombre
    carpeta.mkdir(parents=True, exist_ok=True)
    for capa, x in capas.items():
        guardar(carpeta / capa, x, True)
    (carpeta / "manifest.json").write_text(json.dumps({
        "level": nombre, "bpm": c.bpm, "bars": 32, "sampleRate": SR, "samples": c.p.n, "layers": list(CAPAS),
        "generator": 7, "sections": SECC, "corrections": sorted(c.correcciones)}, indent=2, ensure_ascii=False), encoding="utf-8")

    actual = SALIDA / nombre
    victoria = decodificar(actual / "Victoria.ogg") if (actual / "Victoria.ogg").exists() else None
    escucha = carpeta / "escucha"
    escucha.mkdir(exist_ok=True)
    mp3(escucha / f"{nombre}_v7_explorar.mp3", igualar(a_intensidad(capas, 7, 0.0, 48)), 48)
    mp3(escucha / f"{nombre}_v7_pelear.mp3", igualar(a_intensidad(capas, 7, 1.0)))
    mp3(escucha / f"{nombre}_v7_partida.mp3", igualar(partida(capas, c.bpm, 7, victoria)))
    instalada = None
    if all((actual / f"{capa}.ogg").exists() for capa in CAPAS):   # la del juego puede ser la v5 o ya una v7
        version = 7 if es_compuesta(nombre) else 5
        viejas = {capa: decodificar(actual / f"{capa}.ogg") for capa in CAPAS}
        mp3(escucha / f"{nombre}_{'instalada_v7' if version == 7 else 'v5'}_partida.mp3", igualar(partida(viejas, c.bpm, version, victoria)))
        instalada = {"version": version, **medir(viejas, c.bpm, version)}
    return nombre, revisar(c), medir(capas, c.bpm, 7), instalada


def main():
    ap = argparse.ArgumentParser(description="Canciones compuestas (v7) de prueba para Healing Knight")
    ap.add_argument("--nivel", choices=list(CANCIONES), action="append", help="una o varias (si no, las 4)")
    ap.add_argument("--revisar", action="store_true", help="solo revisa los temas contra los acordes (rápido)")
    ap.add_argument("--procesos", type=int, default=2)
    args = ap.parse_args()
    nombres = args.nivel or list(CANCIONES)
    if args.revisar:
        for nombre in nombres:
            avisos = revisar_partitura(nombre)
            print(nombre, "sin avisos" if not avisos else "\n  " + "\n  ".join(avisos))
        return
    with Pool(min(args.procesos, len(nombres))) as pool:
        for nombre, avisos, v7, instalada in pool.imap_unordered(hacer, nombres):
            print(f"== {nombre}")
            for a in avisos:
                print("  aviso:", a)
            print("  v7:", json.dumps(v7, ensure_ascii=False))
            print("  en el juego:", json.dumps(instalada, ensure_ascii=False) if instalada else "nada instalado", flush=True)


if __name__ == "__main__":
    main()
