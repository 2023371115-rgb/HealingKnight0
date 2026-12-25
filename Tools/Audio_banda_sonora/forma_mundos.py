"""
FORMA de los mundos de Healing Knight: canciones largas, cada una con su propia estructura. (La de la versión 2, que ahora además
deja que un mundo traiga su propio BPM, su swing y su compás, sin partir de ninguna canción anterior.)

Una canción es una lista de secciones (Seccion). Cada una dice cuántos compases dura, con qué acordes, con cuánta fuerza y si
retoma compases de la canción de partida o es música nueva. De esa lista salen el largo, el manifest y todo lo demás: aquí
no hay ningún 32 escrito.

Lo que mantiene juntas las seis capas, dure lo que dure la canción:
  - Las seis se escriben sobre la misma pista: mismo número de muestras y mismo primer tiempo.
  - Lo que se pasa del final da la vuelta al principio (colas, ecos y líneas): el loop empata.
  - El total es múltiplo de 8 compases, como pide --compases en el generador de siempre.
Lo que la ficha no puede cambiar: el BPM y el swing, y los acordes y el tema de los compases que retoma.

Lo que suena se escribe con partes: Voz (notas sueltas), Linea (una voz continua), Acordes, Golpes (percusión), Textura (lo
que no son notas) y Transicion (cómo se llega a una sección). Cada parte sale por un canal de la mesa (ver mesa_mundos.py).
"""
import os
import re
import tempfile
import zlib
from dataclasses import dataclass, field, replace
from types import SimpleNamespace
from typing import Callable

import numpy as np

import compositor_v7 as cv
import obras_v7 as ob
from compositor_v7 import RAMPA, VEL, Acorde, NotaLinea, altura, tokens_rel, voces_de
from generar_musica_adaptativa import SR, Nivel, Pista, render_linea

cv.CALIDAD.update({"aug": (0, 4, 8), "m6": (0, 3, 7, 9), "6": (0, 4, 7, 9), "add9": (0, 2, 4, 7), "madd9": (0, 2, 3, 7), "m7b5": (0, 3, 6, 10), "7sus4": (0, 5, 7, 10)})


class EnDisco(dict):
    """Los canales de una canción en archivos temporales y no en memoria: así caben dos canciones a la vez en 8 GB. El sonido es el
    mismo, muestra por muestra. Se enciende con la variable de entorno HK_DISCO=1."""

    def __setitem__(self, clave, x):
        with tempfile.TemporaryFile(dir=os.environ.get("HK_DISCO_EN")) as f:
            super().__setitem__(clave, np.memmap(f, dtype=x.dtype, mode="w+", shape=x.shape))      # nace en ceros, como lo pide Pista.bus


_APROBADAS = {   # su BPM y su swing están escritos dentro de cada función del compositor; pruebas_v2.py los compara
    "Digestivo_Estomago": (128, cv.ACORDES_ESTOMAGO, cv.TEMA_ESTOMAGO, 0.08),
    "Respiratorio_Pulmones": (138, cv.ACORDES_PULMONES, cv.TEMA_PULMONES, 0.0),
    "Nervioso_Medula": (172, cv.ACORDES_MEDULA, cv.TEMA_MEDULA, 0.0),
    "Circulatorio_ArteriasVenas": (124, cv.ACORDES_ARTERIAS, cv.TEMA_ARTERIAS, 0.0),
}


def base(nombre):
    """(BPM, acordes, tema, swing) de una canción de la v7."""
    if nombre in ob.OBRAS:
        o = ob.OBRAS[nombre]
        return o.bpm, o.acordes, o.tema, o.swing
    return _APROBADAS[nombre]


# ================================================================ la forma

CLASES = ("Intro", "A", "B", "Clímax", "Resolución")      # los nombres de sección que ya llevan los manifest de la v7


@dataclass(frozen=True)
class Seccion:
    nombre: str
    clase: str                    # cómo la conoce el juego: una de CLASES
    compases: int
    acordes: str = ""             # "Dm C": uno por compás · "Dm,C": dos en el mismo compás. Vacío: los de la canción de partida
    de: int = -1                  # primer compás de la canción de partida que retoma (acordes y tema); -1 = música nueva
    fuerza: tuple = (1.0,)        # volumen de la composición: igual en toda la sección, de… a…, o uno por compás
    pausa: tuple = ()             # (compás de la sección, paso, paso): ahí calla todo menos el fondo


class Cancion(cv.Cancion):
    """La canción de un mundo: sus compases, sus acordes, su volumen y sus silencios, sobre una pista del largo que pida la forma."""

    def __init__(self, m):
        bpm, acordes, tema, swing = (m.bpm, "", {}, m.swing) if m.bpm else base(m.base)      # con BPM propio, toda la música es nueva
        partida = [Acorde(a) for a in acordes.replace("|", " ").split()]
        self.pulsos = m.pulsos
        self.nombre, self.bpm, self.forma, self.correcciones = m.nombre, bpm, m.forma, frozenset(cv.CORRECCIONES)
        self.secc, self.inicio, self.medios, self.pausas, self.tema, rampas = [], {}, [], [], {}, []
        for s in m.forma:
            ini = len(self.secc)
            if s.nombre in self.inicio or s.clase not in CLASES:
                raise ValueError(f"{m.nombre}: {s.nombre} se repite o su clase no es una de {CLASES}")
            self.inicio[s.nombre] = ini
            self.secc += [s.nombre] * s.compases
            if s.de >= 0:
                medios = [(a, a) for a in partida[s.de:s.de + s.compases]]
                self.tema.update({ini + i: tema[s.de + i] for i in range(s.compases) if s.de + i in tema})
            else:
                medios = [tuple(Acorde(x) for x in (a.split(",") * 2)[:2]) for a in s.acordes.split()]
                texto = m.tema.get(s.nombre, ())
                if texto and len(texto) != s.compases:
                    raise ValueError(f"{m.nombre}: el tema de {s.nombre} tiene {len(texto)} compases y la sección {s.compases}")
                self.tema.update({ini + i: t for i, t in enumerate(texto) if t})
            if len(medios) != s.compases:
                raise ValueError(f"{m.nombre}: {s.nombre} tiene {len(medios)} acordes para {s.compases} compases")
            self.medios += medios
            v = s.fuerza if len(s.fuerza) == s.compases else np.linspace(s.fuerza[0], s.fuerza[-1], s.compases + 1)
            rampas += list(zip(v, v if len(s.fuerza) == s.compases else v[1:]))
            if s.pausa:
                cc, a, b = s.pausa
                self.pausas.append(((ini + cc % s.compases) * 16 + a, (ini + cc % s.compases) * 16 + b))
        self.total = len(self.secc)
        if self.total % 8:
            raise ValueError(f"{m.nombre}: {self.total} compases; el juego y el generador trabajan en múltiplos de 8")
        self.acordes = [a for a, _ in self.medios]
        self.p = Pista(Nivel(bpm, 0, [], [], [], [], "mundo", "", swing, 7), self.total)
        self.p.balance, self.p.sobre = True, 2
        if os.environ.get("HK_DISCO") == "1":
            self.p.buses = EnDisco()
        self.e_pausa = self._con_pausas(np.ones(self.p.n, np.float32))
        self.e = self._con_pausas(self._suave(np.array(rampas, dtype=np.float32)))
        self.registro, self.tocado, self.canales = m.registro, [], set(m.mesa)

    # ---- dónde estamos
    def seccion(self, cc):
        return self.secc[cc % self.total]

    def pos(self, cc):
        return cc - self.inicio[self.seccion(cc)]

    def acorde(self, s):
        """El acorde que suena en ese dieciseisavo."""
        return self.medios[int(s // 16) % self.total][int(s % 16 >= 8)]

    def compases_de(self, nombre, cuales=None):
        """Los compases de una sección; cuales: posiciones dentro de ella (-1 = el último)."""
        ini, n = self.inicio[nombre], self.secc.count(nombre)
        return [ini + i % n for i in (range(n) if cuales is None else cuales)]

    def por_seccion(self, valores, otro=0.0):
        """{sección: valor, (de, a) o uno por compás} -> un valor al empezar y otro al terminar cada compás."""
        v = np.full((self.total, 2), float(otro))
        for nombre, x in valores.items():
            cs = self.compases_de(nombre)
            x = (x, x) if np.ndim(x) == 0 else x
            if len(x) == len(cs) and len(cs) > 2:
                v[cs, 0] = v[cs, 1] = x
            else:
                r = np.linspace(x[0], x[-1], len(cs) + 1)
                v[cs, 0], v[cs, 1] = r[:-1], r[1:]
        return v

    def curva(self, valores, otro=0.0):
        """Lo mismo como función del punto del loop (x de 0 a 1): para mover un filtro a lo largo de la canción."""
        v = self.por_seccion(valores, otro)

        def f(x):
            z = np.mod(x, 1.0) * self.total
            i = np.minimum(z.astype(int), self.total - 1)
            return v[i, 0] + (v[i, 1] - v[i, 0]) * (z - i)
        return f

    def por_muestra(self, valores, otro=0.0):
        """Lo mismo, una muestra detrás de otra y con los saltos redondeados: para subir y bajar una textura."""
        return self._suave(self.por_seccion(valores, otro).astype(np.float32))

    # ---- leer notas
    def escribir(self, partitura, octava=0):
        """Como cv.escribir, pero un mundo en 12/8 (pulsos = 12) cuenta doce corcheas por compás en vez de dieciséis semicorcheas."""
        if self.pulsos != 16:
            partitura = {cc: re.sub(r"/(\d+(?:\.\d+)?)", lambda x: f"/{float(x[1]) * 16 / self.pulsos:.9f}", t) for cc, t in partitura.items()}
        return cv.escribir(partitura, octava)

    # ---- volumen y silencios
    def _suave(self, rampas):
        """Un volumen por muestra a partir del que tiene cada compás al empezar y al terminar; los saltos se redondean en 12 ms."""
        n, m = self.p.n, int(0.012 * SR)
        z = np.arange(n) / n * self.total
        i = np.minimum(z.astype(int), self.total - 1)
        e = rampas[i, 0] + (rampas[i, 1] - rampas[i, 0]) * (z - i).astype(np.float32)
        s = np.cumsum(np.concatenate([[0.0], e, e[:m]]))
        return ((s[m:n + m] - s[:n]) / m).astype(np.float32)

    def _con_pausas(self, e):
        for a, b in self.pausas:
            i0, i1, r = self.p.muestra(a), self.p.muestra(b), int(0.03 * SR)
            e[i0 - r:i0] *= np.linspace(1, 0, r, dtype=np.float32)
            e[i0:i1] = 0
            e[np.arange(i1, i1 + RAMPA) % self.p.n] *= np.linspace(0, 1, RAMPA, dtype=np.float32)
        return e

    def silencio(self):
        """Las pausas para la mezcla ya hecha: callan también las colas y vuelven justo antes del golpe que sigue."""
        e = np.ones(self.p.n, np.float32)
        for a, b in self.pausas:
            i0, i1, r = self.p.muestra(a), self.p.muestra(b), int(0.03 * SR)
            e[i0 - r:i0] *= np.linspace(1, 0, r, dtype=np.float32)
            e[i0:i1 - RAMPA] = 0
            e[i1 - RAMPA:i1] = np.linspace(0, 1, RAMPA)
        return e

    def pausado(self, s):
        s = s % (self.total * 16)
        return any(a <= s < b for a, b in self.pausas)

    def k(self, s):
        i = self.p.muestra(s) % self.p.n
        for _, b in self.pausas:      # lo que entra justo al terminar una pausa lee el volumen que hay después de la rampa
            fin = self.p.muestra(b) % self.p.n
            if fin <= i < fin + RAMPA:
                i = fin + RAMPA
        return float(self.e[i % self.p.n])

    def corto(self, s, largo):
        """Si una nota choca con una pausa, se acorta."""
        for a, _ in self.pausas:
            if s < a < s + largo:
                return max(0.5, a - s)
        return largo

    # ---- escribir en un canal
    def evento(self, canal, x, s, g=1.0, pan=0.0, dinamica=True, cruza=False):
        """Pone un sonido en un canal, en el dieciseisavo s. dinamica: sigue el volumen de la composición."""
        if canal not in self.canales:
            raise ValueError(f"{self.nombre}: la mesa no tiene el canal {canal!r}")
        if cruza or not self.pausado(s):
            self.p.poner(canal, x, s, g * (self.k(s) if dinamica else 1.0), float(np.clip(pan, -1, 1)))

    def continua(self, canal, x, g=1.0):
        """Pone en un canal algo que ya mide todo el loop."""
        if canal not in self.canales:
            raise ValueError(f"{self.nombre}: la mesa no tiene el canal {canal!r}")
        self.p.continua(canal, x.astype(np.float32), g)


# ================================================================ escribir

def tema(*secciones, compases=None, pasos=(0, 16), octava=0):
    """Las notas del tema en esas secciones (todas si no se dice): sirve para repartirlo entre instrumentos. compases:
    posiciones dentro de la sección; pasos: entre qué dieciseisavos empiezan."""
    def notas(c):
        en = {cc for s in (secciones or c.inicio) for cc in c.compases_de(s, compases)}
        return [nt for nt in c.escribir({cc: t for cc, t in c.tema.items() if cc in en}, octava) if pasos[0] <= nt.inicio % 16 < pasos[1]]
    return notas


def escrito(partitura, octava=0):
    """{sección: ("D5/4 r/12", …)}: una línea escrita nota por nota; '' = compás callado; {(sección, compás): "…"} uno suelto."""
    def notas(c):
        por_compas = {}
        for clave, textos in partitura.items():
            if isinstance(clave, tuple):
                por_compas[c.compases_de(clave[0], (clave[1],))[0]] = textos
            else:
                por_compas.update({cc: t for cc, t in zip(c.compases_de(clave), textos) if t})
        return c.escribir(por_compas, octava)
    return notas


def grado(token, ac, raiz, escala):
    """Como altura(), pero los grados de paso (2, 4, 6 y 7) se ajustan a la escala: sobre Do, en Mi menor, el 7 es Si y no
    Si bemol. escala: las notas (0-11) de la tonalidad."""
    m = altura(token, ac, raiz)
    if token[0] in ("2", "4", "6", "7") and m % 12 not in escala and m % 12 not in ac.tonos:
        m += 1 if (m + 1) % 12 in escala else -1
    if token[0] == "5" and m % 12 not in ac.tonos and (m - 1) % 12 in ac.tonos:      # en un acorde disminuido, la quinta es la suya
        m -= 1
    return m


def rejilla(txt, largo=1.0):
    """'R! r 5^ .' -> [(paso, largo, token)]: un patrón de pasos iguales (r = silencio; - = sigue la nota de antes)."""
    toks = txt.split()
    paso, sale = 16 / len(toks), []
    for i, tk in enumerate(toks):
        if tk == "-" and sale:
            sale[-1][1] += paso
        elif tk not in ("r", ".", "-"):
            sale.append([i * paso, largo * paso, tk])
    return [tuple(x) for x in sale]


def relativa(patrones, lo, escala, pedal=()):
    """Una línea escrita sobre los acordes. patrones: {sección: ("R! r 5 …", …) que se turnan, o f(compás de la sección) ->
    [(paso, largo, "R+12!^", movimiento)]}; {(sección, compás): …} manda sobre la sección. pedal: secciones en que la raíz se
    queda en la del primer acorde."""
    def notas(c):
        salida = []
        for cc in range(c.total):
            s, i = c.seccion(cc), c.pos(cc)
            pat = patrones.get((s, i), patrones.get((s, i - c.secc.count(s)), patrones.get(s)))
            if not pat:
                continue
            if callable(pat):
                pat = pat(i)
            elif isinstance(pat, (tuple, list)) and isinstance(pat[0], (str, list)):
                pat = pat[i % len(pat)]
            if not pat:
                continue
            for paso, largo, txt, *mov in rejilla(pat) if isinstance(pat, str) else pat:
                ac = c.acordes[c.inicio[s]] if s in pedal else c.acorde(cc * 16 + paso)
                tok = tokens_rel(txt)[0]
                salida.append(NotaLinea(cc * 16 + paso, largo, grado(tok, ac, ac.raiz_en(lo), escala), tok[2], tok[3], mov[0] if mov else 0))
        return salida
    return notas


@dataclass(frozen=True)
class Motivo:
    """La firma del mundo: unos pasos, unos largos (en dieciseisavos) y unos grados sobre el acorde que suene."""
    pasos: tuple
    largos: tuple
    grados: str

    def en(self, lugares, lo, desde=0, escala=1.0):
        """El motivo en {sección: compases de la sección}, desde ese paso y con ese tamaño (0.5 = el doble de rápido)."""
        toks = tokens_rel(self.grados)

        def notas(c):
            sale = []
            for seccion, cuales in lugares.items():
                for cc in c.compases_de(seccion, cuales):
                    for s, largo, tk in zip(self.pasos, self.largos, toks):
                        ac = c.acorde(cc * 16 + desde + s * escala)
                        sale.append(NotaLinea(cc * 16 + desde + s * escala, largo * escala, altura(tk, ac, ac.raiz_en(lo)), tk[2], tk[3]))
            return sale
        return notas


def segunda(fuente, lejos=3):
    """Otra voz para acompañar esas notas: la nota del acorde más cercana que quede al menos 'lejos' semitonos por debajo."""
    def notas(c):
        return [replace(nt, midi=next(m for m in range(nt.midi - lejos, nt.midi - lejos - 12, -1) if m % 12 in c.acorde(nt.inicio).tonos))
                for nt in _lista(fuente, c)]
    return notas


def mas(*fuentes):
    """Junta varias fuentes de notas en una."""
    return lambda c: [nt for f in fuentes for nt in (f(c) if callable(f) else f)]


# ================================================================ las partes

def _lista(notas, c):
    return sorted(notas(c) if callable(notas) else notas, key=lambda nt: nt.inicio)


def _anotar(c, nombre, canal, notas, es_tema=False):
    """Apunta lo que toca cada instrumento y no deja que se salga de su registro."""
    lo, hi = c.registro[nombre]
    for nt in notas:
        if not lo <= nt.midi <= hi:
            raise ValueError(f"{c.nombre}: {nombre} toca la nota {nt.midi} en {c.seccion(int(nt.inicio // 16))}, compás "
                             f"{c.pos(int(nt.inicio // 16)) + 1}, y su registro es {lo}-{hi}")
        c.tocado.append((nombre, canal, nt.inicio, nt.midi, es_tema))


def pulso(nombre, i, ms):
    """Lo que un músico se adelanta o se atrasa en cada nota, en segundos (siempre lo mismo para la misma nota)."""
    return ms / 1000 * float(np.clip(np.random.default_rng([zlib.crc32(nombre.encode()), i]).normal(0, 0.5), -1, 1)) if ms else 0.0


@dataclass(frozen=True)
class Voz:
    """Un instrumento de notas sueltas. toca(nota, segundos, fuerza) -> sonido; la nota trae midi, largo, paso, seccion, pos,
    viene (semitonos desde la nota anterior si llegaba resbalando) e i (cuántas lleva)."""
    canal: str
    nombre: str
    toca: Callable
    notas: object                 # [NotaLinea] o f(canción) -> [NotaLinea]
    g: float = 1.0
    pan: float = 0.0
    puerta: float = 0.92
    vel: float = 0.78
    acento: float = 0.16
    humano: float = 0.0           # ms que se adelanta o se atrasa cada nota
    tema: bool = False            # True: lleva la melodía principal

    def tocar(self, c):
        notas, previa = _lista(self.notas, c), None
        _anotar(c, self.nombre, self.canal, notas, self.tema)
        for i, nt in enumerate(notas):
            cc = int(nt.inicio // 16)
            viene = previa.midi - nt.midi if previa is not None and previa.slide else 0
            info = SimpleNamespace(midi=nt.midi, largo=nt.largo, paso=nt.inicio % 16, seccion=c.seccion(cc), pos=c.pos(cc), viene=viene, i=i)
            dur = round(c.corto(nt.inicio, nt.largo) * c.paso * self.puerta, 3)
            x = self.toca(info, dur, round(min(1.0, self.vel + self.acento * nt.acento), 2))
            c.evento(self.canal, x, nt.inicio + pulso(self.nombre, i, self.humano) / c.paso if self.humano else nt.inicio, self.g, self.pan)
            previa = nt


@dataclass(frozen=True)
class Linea:
    """Una voz continua (con slides). sintetizar(canción) -> la función que recibe render_linea."""
    canal: str
    nombre: str
    sintetizar: Callable
    notas: object
    g: float = 1.0
    puerta: float = 0.85
    pan: float = 0.0
    tema: bool = False

    def tocar(self, c):
        notas = _lista(self.notas, c)
        _anotar(c, self.nombre, self.canal, notas, self.tema)
        # una nota solo resbala si la siguiente llega justo detrás: si no, se quedaría sonando hasta que llegara
        fin = notas[0].inicio + c.total * 16 if notas else 0
        notas = [replace(nt, slide=False) if nt.slide and (sig.inicio if sig else fin) - nt.inicio - nt.largo > 0.05 else nt
                 for nt, sig in zip(notas, [*notas[1:], None])]
        y = render_linea(c.p, notas, self.sintetizar(c), self.puerta) * c.e
        c.continua(self.canal, np.stack([y * np.sqrt((1 - self.pan) / 2), y * np.sqrt((1 + self.pan) / 2)], 1), self.g)


@dataclass(frozen=True)
class Frase:
    """Un músico que toca toda la línea de un tirón: las notas ligadas salen del mismo soplo o de la misma cuerda, y todo pasa por
    el mismo amplificador. toca(notas, canción) -> [(muestra, sonido)]. Ver voces_mundos.py."""
    canal: str
    nombre: str
    toca: Callable
    notas: object
    g: float = 1.0
    tema: bool = False

    def tocar(self, c):
        notas = _lista(self.notas, c)
        _anotar(c, self.nombre, self.canal, notas, self.tema)
        for i, x in self.toca(notas, c):
            c.p.poner(self.canal, x, i / SR / c.paso, self.g, recto=True)


@dataclass(frozen=True)
class Acordes:
    """El acorde que suena, en n voces que se mueven lo menos posible. figuras: {sección: figura}; una figura es None (el acorde
    entero, lo que dure) o una función (compás de la sección) -> [(paso, largo, voces o None = todas, fuerza)]."""
    canal: str
    nombre: str
    toca: Callable                # (nota, segundos, fuerza) -> sonido; la nota trae además voz
    figuras: dict
    entre: tuple = (50, 70)
    n: int = 4
    g: float = 1.0
    vel: float = 0.7
    puerta: float = 1.0
    cola: float = 0.0             # segundos que se suman a cada nota
    abre: float = 0.3             # separación entre voces en el estéreo
    humano: float = 0.0

    def tocar(self, c):
        previo, i = None, 0
        for cc in range(c.total):
            seccion, pos = c.seccion(cc), c.pos(cc)
            if seccion not in self.figuras:
                previo = None
                continue
            uno, dos = c.medios[cc]
            voces = [voces_de(uno, previo, *self.entre, self.n)]
            voces.append(voces[0] if dos is uno or dos.simbolo == uno.simbolo else voces_de(dos, voces[0], *self.entre, self.n))
            previo, partido = voces[1], voces[0] is not voces[1]
            figura = self.figuras[seccion]
            entero = ((0, 8, None), (8, 8, None)) if partido else ((0, 16, None),)
            for paso, largo, cuales, *vel in (figura(pos) if figura else entero):
                s, v = cc * 16 + paso, voces[int(paso >= 8)]
                for j in (range(self.n) if cuales is None else cuales):
                    midi = v[j % self.n] + 12 * (j // self.n)
                    _anotar(c, self.nombre, self.canal, [NotaLinea(s, largo, midi)])
                    nt = SimpleNamespace(midi=midi, largo=largo, paso=paso, seccion=seccion, pos=pos, viene=0, i=i, voz=j)
                    x = self.toca(nt, round(c.corto(s, largo) * c.paso * self.puerta + self.cola, 3), round(vel[0] if vel else self.vel, 2))
                    c.evento(self.canal, x, s + pulso(self.nombre, i, self.humano) / c.paso if self.humano else s, self.g,
                             (j % self.n - (self.n - 1) / 2) * self.abre)
                    i += 1


@dataclass(frozen=True)
class Golpes:
    """Percusión escrita. patrones: {sección: un compás, o varios que se turnan}; {(sección, compás): …} manda sobre la sección
    (-1 = el último). X fuerte, x normal, o fantasma, - muy suave. sonido(fuerza, cuántos van); con tonos (grados sobre el
    acorde que se van turnando), sonido(midi, fuerza, cuántos van)."""
    canal: str
    nombre: str
    sonido: Callable
    patrones: dict
    g: float = 1.0
    pan: float = 0.0
    zigzag: float = 0.0           # va de un lado al otro
    bombo: bool = False           # True: empuja a los canales que bombean
    tonos: tuple = ()
    lo: int = 48
    humano: float = 0.0

    def patron(self, c, cc):
        s, i = c.seccion(cc), c.pos(cc)
        v = self.patrones.get((s, i), self.patrones.get((s, i - c.secc.count(s)), self.patrones.get(s)))
        return v if v is None or isinstance(v, str) else v[i % len(v)]

    def tocar(self, c):
        k = 0
        for cc in range(c.total):
            pat = self.patron(c, cc)
            for i, ch in enumerate(pat or ""):
                s = cc * 16 + i * 16 / len(pat)
                if ch == "." or c.pausado(s):
                    continue
                if self.tonos:
                    ac = c.acorde(s)
                    midi = altura(tokens_rel(self.tonos[k % len(self.tonos)])[0], ac, ac.raiz_en(self.lo))
                    _anotar(c, self.nombre, self.canal, [NotaLinea(s, 1, midi)])
                    x = self.sonido(midi, VEL[ch], k)
                else:
                    x = self.sonido(VEL[ch], k)
                c.evento(self.canal, x, s + pulso(self.nombre, k, self.humano) / c.paso if self.humano else s, self.g,
                         self.pan + self.zigzag * (1 if k % 2 else -1))
                if self.bombo:
                    c.marca_bombo(s)
                k += 1


def fijo(x):
    """Para usar en Golpes un sonido de los que ya existían (no cambia de timbre con la fuerza, solo de volumen)."""
    return lambda v, k: x * np.float32(v)


def corto(x, segundos):
    """El mismo sonido, apagado antes (un golpe grave muy largo tapa al siguiente)."""
    n = int(segundos * SR)
    return (x[:n] * np.linspace(1, 0, min(n, len(x))) ** 0.7).astype(np.float32)


@dataclass(frozen=True)
class Textura:
    """Lo que no son notas ni golpes (agua que corre, una respiración, chispas): una función que escribe en la canción."""
    nombre: str
    escribe: Callable

    def tocar(self, c):
        self.escribe(c)


@dataclass(frozen=True)
class Transicion:
    """Cómo se llega a una sección: qué redobla antes, qué crece hasta su primer tiempo y qué golpea justo ahí. El canal por el
    que sale tiene que cruzar los silencios."""
    a: str
    canal: str
    sube: Callable = None         # (segundos) -> sonido que termina en la llegada
    dura: float = 8.0             # dieciseisavos que tarda
    g_sube: float = 0.5
    antes: float = 0.0            # dieciseisavos de silencio entre lo que crece y la llegada
    golpe: Callable = None        # () -> [(sonido, volumen)]
    redoble: Callable = None      # (fuerza, cuántos van) -> sonido
    patron: tuple = ()            # los compases de antes; el último es el que toca la llegada
    g_redoble: float = 0.7
    crece: tuple = (0.35, 1.0)

    def tocar(self, c):
        llega = c.inicio[self.a] * 16
        if self.sube:
            x = self.sube(round(self.dura * c.paso, 3))
            c.p.poner(self.canal, x, (llega % (c.total * 16)) - self.antes - len(x) / SR / c.paso, self.g_sube, recto=True)
        if self.golpe:
            for x, g in self.golpe():
                c.evento(self.canal, x, llega, g, dinamica=False, cruza=True)
        k, total = 0, 16 * len(self.patron)
        for j, pat in enumerate(self.patron):
            for i, ch in enumerate(pat):
                if ch != ".":
                    va = 16 * j + i * 16 / len(pat)
                    s = (llega - total + va) % (c.total * 16)
                    g = self.crece[0] + (self.crece[1] - self.crece[0]) * (va / total) ** 1.4
                    c.evento(self.canal, self.redoble(VEL[ch], k), s, self.g_redoble * g, 0.3 if k % 2 else -0.3, dinamica=False)
                    k += 1


# ================================================================ el mundo

@dataclass(frozen=True)
class Mundo:
    nombre: str
    base: str                     # la canción de la v7 de la que salen BPM, swing y los compases que se retoman
    titulo: str
    idea: str
    forma: tuple                  # las secciones, en orden
    tema: dict                    # {sección nueva: un texto por compás}: la melodía principal de lo que no se retoma
    protagonistas: tuple
    secundarios: tuple
    percusion: tuple
    motivo: Motivo
    registro: dict                # instrumento -> (nota más grave, nota más aguda)
    ambiente: tuple
    climax: tuple                 # las transiciones y lo que solo suena en los puntos altos
    mesa: dict                    # canal -> Canal (ver mesa_mundos.py)
    espacio: object               # el lugar donde suena (Espacio, en mesa_mundos.py)
    cortes: dict = field(default_factory=dict)      # (sección, compás) -> "####.#..": apagones de todas las capas menos Ambiente
    filtros: dict = field(default_factory=dict)     # capa -> ({sección: cuánto abre}, Hz cerrado, resonancia)
    bpm: float = 0                # si trae BPM, el mundo no parte de ninguna canción anterior: base no se usa
    swing: float = 0.0            # cuánto se atrasan los dieciseisavos impares
    pulsos: int = 16              # en cuántas partes se escribe el compás: 16, o 12 si es de 12/8
    tonica: int = 0               # 0 = Do, 1 = Do sostenido…
    escala: frozenset = frozenset()      # las notas (0-11) de la tonalidad

    def partes(self):
        return (*self.percusion, *self.protagonistas, *self.secundarios, *self.ambiente, *self.climax)


def componer(m):
    """Escribe el mundo en los canales de su mesa (sin mezclar)."""
    for campo in ("forma", "protagonistas", "percusion", "mesa"):
        if not getattr(m, campo):
            raise ValueError(f"{m.nombre}: la ficha no trae {campo}, y aquí no hay nada por defecto")
    c = Cancion(m)
    for parte in m.partes():
        parte.tocar(c)
    return c
