"""
TALLER: atajos para escribir las fichas de los mundos. No compone nada por su cuenta: la melodía, los acordes, el bajo y los ritmos de
cada canción siguen escritos en su ficha. Aquí está lo que se repetía en todas:
  - turno():    unos pocos compases de percusión que se turnan; cuando uno vuelve, un músico cambia algo (nunca un golpe fuerte)
  - figura():   qué voces del acorde suenan en cada paso, escrito como un ritmo
  - canal():    un canal de la mesa a partir del puesto que ya tiene ese instrumento (su hueco y su tono)
  - sucesos():  cosas sueltas del ambiente, cada una en su compás
  - llega():    cómo se entra a una sección
"""
import zlib
from dataclasses import replace

import numpy as np

from compositor_v7 import NotaLinea
from forma_mundos import Textura, Transicion
from generar_musica_adaptativa import SR, golpe_grave
from mesa_mundos import Canal


# ================================================================ ritmo

def turno(*pats, fin=None, medio=None, n=8, con="o", cambia=1, semilla=0):
    """n compases que se turnan entre los escritos. El último es 'fin' y el de la mitad 'medio', si los hay. La primera vez cada uno
    suena como está escrito; al volver, 'cambia' veces: se cuela un golpe flojo (con) donde no había, o uno flojo se quita o se corre."""
    rng, visto, sale = np.random.default_rng(zlib.crc32(repr((pats, fin, medio, n, semilla)).encode())), set(), []
    for i in range(n):
        t = fin if fin is not None and i == n - 1 else medio if medio is not None and i == n // 2 - 1 else pats[i % len(pats)]
        if t in visto and t:
            p, L = list(t), len(t)
            pulso = L // 4
            for _ in range(cambia):
                libres = [j for j in range(L) if p[j] == "." and j % pulso and p[j - 1] != con]
                flojos = [j for j in range(L) if p[j] in "xo" and j % (2 * pulso)]
                d = rng.random()
                if d < 0.55 and libres:
                    p[int(rng.choice(libres))] = con
                elif d < 0.8 and flojos:
                    p[int(rng.choice(flojos))] = "."
                elif flojos:
                    j = int(rng.choice(flojos))
                    k = (j + int(rng.choice([-1, 1]))) % L
                    if p[k] == ".":
                        p[j], p[k] = ".", p[j]
            t = "".join(p)
        visto.add(t)
        sale.append(t)
    return tuple(sale)


CELDAS = {   # un tiempo (cuatro dieciseisavos) por letra: así un compás entero se escribe con cuatro
    "0": "....", "1": "X...", "2": "X.x.", "3": "X..x", "4": "..X.", "5": "..x.", "6": "...x", "7": "xxxx", "8": ".x.x", "9": "x...", "a": "x.x.", "b": "x..x", "c": ".xx.", "d": "X.xx",
    "e": "XxX.", "f": "..xx", "g": "...X", "h": "X.X.", "i": "XXXX", "j": "xx..", "k": ".x..", "l": "x.xx", "m": "xxx.", "n": "X.oo", "o": "...o", "p": "..o.", "q": "o.o.", "r": "X..o", "s": "..oo",
    "t": "o...", "u": "X.o.", "v": "..Xx", "w": ".X..", "x": "oooo", "y": "xoxo", "z": "Xoxo", "A": "X..X", "B": "x.X.", "C": ".xxx", "D": "x..X", "E": ".X.X", "F": "X.Xx", "G": ".xX.", "H": "X.XX",
    "I": "..XX", "J": "XX..", "K": "Xxxx", "L": ".X.x", "M": "Xxx.", "N": "..Xo", "O": ".ooo", "P": "ox.x", "Q": "xo.o", "R": ".o.x", "S": "xXxX", "T": "Xx.x", "U": "x.oo", "V": ".o.o", "W": "X.ox"}


def gol(texto, n=0):
    """'3510 3019 …' -> un compás por palabra, un tiempo por letra (ver CELDAS). Con n, la frase se alarga hasta n compases y lo que
    vuelve, vuelve cambiado."""
    p = tuple("".join(CELDAS[x] for x in w) for w in texto.split())
    return p if len(p) >= n else turno(*p, n=n, cambia=2)


def golpes(**secciones):
    """Lo mismo para varias secciones a la vez; el nombre se pasa con guiones bajos si hace falta."""
    return {k: gol(v) for k, v in secciones.items()}


def solo(n, **donde):
    """Un compás callado salvo los que se digan: solo(8, c4="....x...", c8="X.X.X.X.") (el primero es c1)."""
    return tuple(donde.get(f"c{i + 1}", "") for i in range(n))


# ================================================================ acordes

VOCES = {"*": None, "b": (0, 1), "m": (1, 2), "t": (2, 3), "c": (0, 2), "d": (1, 3)}


def figura(*txts, v=0.6, ac=0.12, puerta=1.0):
    """'0.2.1.3.' -> la figura de Acordes en la que cada paso toca esa voz. * = todas; b, m, t = las dos de abajo, de en medio y de
    arriba; - = sigue sonando; . = silencio; mayúscula no hay: el acento cae solo en los tiempos. Los textos se turnan por compás."""
    def f(i):
        t = txts[i % len(txts)]
        paso, sale = 16 / max(1, len(t)), []
        for s, ch in enumerate(t):
            if ch == "-" and sale:
                sale[-1][1] += paso
            elif ch not in ".-":
                x = s * paso
                sale.append([x, paso, VOCES[ch] if ch in VOCES else (int(ch),), round(v + ac * (x % 8 == 0) + ac / 2 * (x % 4 == 0), 2)])
        return [(a, b * puerta, vo, ve) for a, b, vo, ve in sale]
    return f


def en(cuales, x, n=8):
    """El arreglo por compases: x (una figura, unos golpes de gol() o unos patrones de bajo) solo suena en esos compases de la sección
    ('1256'); en los demás le toca a otro."""
    va = {int(k, 16) - 1 for k in cuales}
    if callable(x):
        return lambda i: x(i) if i in va else []
    return tuple(x[i % len(x)] if i in va else "" for i in range(n))


def arregla(partes, reparto):
    """Quién toca en cada compás. reparto: {sección: {canal: "1256", …}}: ese canal, en esa sección, solo suena en esos compases (vale
    para golpes escritos y para acordes). Los que no se nombran se quedan como están."""
    sale = []
    for x in partes:
        campo = "patrones" if hasattr(x, "patrones") else "figuras" if hasattr(x, "figuras") else None
        nuevo = {}
        for sec, quien in reparto.items():
            if campo and x.canal in quien and sec in getattr(x, campo):
                pat = getattr(x, campo)[sec]
                va = {int(k, 16) - 1 for k in quien[x.canal]}
                if campo == "figuras":
                    entera = pat or (lambda i: [(0, 16, None, x.vel)])
                    nuevo[sec] = (lambda i, f=entera, v=va: f(i) if i in v else [])
                else:
                    pat = (pat,) if isinstance(pat, str) else pat
                    nuevo[sec] = tuple(pat[i % len(pat)] if i in va else "" for i in range(8))
        sale.append(replace(x, **{campo: {**getattr(x, campo), **nuevo}}) if nuevo else x)
    return tuple(sale)


def callan(patrones, **secciones):
    """Lo mismo para los bajos, antes de relativa(): callan(PATRONES, El_corredor="1256") deja esa sección solo en esos compases (en el
    nombre, un guion bajo es un espacio)."""
    sale = dict(patrones)
    for clave, cuales in secciones.items():
        sec, va = clave.replace("_", " "), {int(k, 16) - 1 for k in cuales}
        pat = patrones[sec]
        sale[sec] = (lambda i, f=pat, v=va: f(i) if i in v else []) if callable(pat) else tuple(pat[i % len(pat)] if i in va else "" for i in range(8))
    return sale


def octavas(fuente, mas=-12):
    """Las mismas notas en otra octava."""
    def notas(c):
        return [NotaLinea(nt.inicio, nt.largo, nt.midi + mas, nt.acento, nt.slide, nt.mov) for nt in fuente(c)]
    return notas


def picado(fuente, cada=1.0, sigue=0.72):
    """Las mismas notas, picadas: cada una se toca muchas veces seguidas (una cada 'cada' dieciseisavos). La primera lleva el acento."""
    def notas(c):
        sale = []
        for nt in fuente(c):
            k = 0
            while k * cada < nt.largo - 1e-6:
                sale.append(NotaLinea(nt.inicio + k * cada, min(cada, nt.largo - k * cada) * sigue, nt.midi, nt.acento and k == 0 or (nt.inicio + k * cada) % 4 == 0 and nt.acento, False, nt.mov))
                k += 1
        return sale
    return notas


def tramo(fuente, *lugares):
    """De una fuente de notas, solo las de esas secciones o de esos (sección, compás)."""
    def notas(c):
        en = {cc for x in lugares for cc in (c.compases_de(x[0], (x[1],)) if isinstance(x, tuple) else c.compases_de(x))}
        return [nt for nt in fuente(c) if int(nt.inicio // 16) in en]
    return notas


# ================================================================ ambiente y llegadas

def sucesos(nombre, canal, *lista):
    """Cosas que pasan: (sección, compás, paso, sonido o función que lo hace, volumen, lugar)."""
    def escribe(c):
        for sec, cc, paso, x, g, pan in lista:
            c.evento(canal, x() if callable(x) else x, c.compases_de(sec, (cc,))[0] * 16 + paso, g, pan)
    return Textura(nombre, escribe)


def fondo(nombre, canal, hace, calla=0.5):
    """Una textura del largo de la canción. hace(c) -> sonido; en las pausas baja a 'calla'."""
    def escribe(c):
        c.continua(canal, (hace(c).T * (calla + (1 - calla) * c.e_pausa)).T)
    return Textura(nombre, escribe)


def llega(a, sube=None, dura=12.0, g=0.45, golpe=None, redoble=None, patron=(), gr=0.4, canal="llegadas", antes=0.0, crece=(0.35, 1.0)):
    """Cómo se entra a una sección. golpe: función que da [(sonido, volumen)]."""
    return Transicion(a, canal, sube, dura, g, antes=antes, golpe=golpe, redoble=redoble, patron=tuple(patron), g_redoble=gr, crece=crece)


def hondo(midi=26, seg=1.4, semilla=1, g=0.35):
    """El golpe grave de siempre debajo de una llegada."""
    return golpe_grave(midi, seg, semilla), g


def al_reves(x, seg=None):
    """Un sonido al revés (crece y se corta), de esos segundos."""
    if seg:
        x = x[:int(seg * SR)]
    y = x[::-1].copy()
    m = min(len(y), int(0.004 * SR))
    y[-m:] = (y[-m:].T * np.linspace(1, 0, m)).T
    return y


# ================================================================ la mesa: el puesto de cada instrumento

PUESTOS = {   # hueco (Hz), tono ((Hz, dB, anchura), …), y lo demás de Canal que ese instrumento necesita siempre
    # vientos
    "trompeta": dict(hueco=(300, 13000), eq=((1100, 1.5, 0.9), (3200, 1.5, 1.0)), sala=-14),
    "trombon": dict(hueco=(150, 7000), eq=((450, 1.5, 0.9), (1600, 2.0, 0.9)), sala=-14),
    "trompa": dict(hueco=(140, 5200), eq=((350, 1.5, 0.9), (1300, 2.0, 0.9)), sala=-10),
    "tuba": dict(hueco=(60, 1800), eq=((240, 1.5, 0.9), (700, -2.0, 0.8)), ancho=0.0, sala=-24, bombeo=0.3, cede=4),
    "clarinete": dict(hueco=(230, 9000), eq=((1500, 1.5, 0.9),), sala=-13),
    "flauta": dict(hueco=(480, 13000), sala=-10),
    "fagot": dict(hueco=(90, 5000), eq=((480, 2.0, 0.9), (1200, 1.5, 0.9)), sala=-15),
    "cuerno": dict(hueco=(110, 5000), eq=((300, 1.5, 0.9), (1100, 2.5, 0.9)), sala=-9),
    # cuerdas y voces
    "cuerdas": dict(hueco=(180, 9000), eq=((900, -2.0, 0.8), (3000, 1.5, 0.8)), ancho=1.4, sala=-12, cede=4),
    "chelo": dict(hueco=(80, 7500), eq=((250, 1.5, 0.9), (1500, 1.5, 0.9), (3000, 1.0, 0.9)), sala=-11),
    "coro": dict(hueco=(150, 7000), eq=((700, -1.5, 0.8), (2800, 2.0, 0.8)), ancho=1.4, sala=-8, cede=4),
    # guitarras y sintetizadores
    "guitarra": dict(hueco=(170, 7500), eq=((420, -2.0, 0.8), (2700, -2.0, 0.8)), sala=-17),
    "limpia": dict(hueco=(180, 11000), eq=((3200, 1.5, 0.9),), sala=-12),
    "arpegio": dict(hueco=(260, 13000), eq=((900, -2.5, 0.8), (5000, 2.0, 0.8)), ancho=1.4, sala=-14, cede=5),
    "pad": dict(hueco=(170, 4500), eq=((800, -2.5, 0.8),), ancho=1.5, sala=-12, cede=5),
    "lead": dict(hueco=(240, 10000), eq=((1400, 1.5, 0.9), (3200, 1.5, 0.9)), sala=-14),
    # graves
    "bajo": dict(hueco=(36, 2800), eq=((85, 1.5, 0.9), (380, -2.0, 0.8), (1300, 1.5, 0.9)), ancho=0.0, sala=None, bombeo=0.45, cede=5),
    "sub": dict(hueco=(28, 110), ancho=0.0, sala=None, bombeo=0.6),
    "neuro": dict(hueco=(120, 3200), eq=((800, -2.0, 0.8),), sala=None, bombeo=0.5, cede=6),
    # percusión
    "bombo": dict(hueco=(32, 6500), eq=((56, 2.0, 1.0), (300, -4.0, 0.9)), ancho=0.0, sala=-28, pico=15),
    "caja": dict(hueco=(150, 12000), eq=((200, 2.0, 1.0), (900, -2.0, 0.8)), sala=-17, cede=2, pico=15),
    "agudos": dict(hueco=(3200, 16500), eq=((8000, 2.0, 0.7),), sala=-22),
    "madera": dict(hueco=(420, 14000), eq=((2500, 2.0, 0.8),), sala=-15, cede=2, pico=15),
    "tambor": dict(hueco=(75, 5000), eq=((120, 1.5, 0.9), (420, -2.0, 0.8), (2200, 2.5, 0.8)), sala=-15, cede=2, pico=15),
    "metal": dict(hueco=(350, 14000), eq=((3000, 1.5, 0.8),), sala=-14, cede=3, pico=15),
    "platos": dict(hueco=(900, 16500), eq=((3000, -2.0, 0.8),), ancho=1.3, sala=-15, cede=3),
    "hondo": dict(hueco=(34, 4500), eq=((240, -2.0, 0.8),), ancho=0.0, sala=-20, pico=15),
    "llegadas": dict(hueco=(34, 13000), eq=((300, -2.0, 0.8),), sala=-14, cruza=True, pico=15),
    # ambiente
    "aire": dict(hueco=(180, 9000), ancho=1.3, sala=-18, cede=4),
    "lejos": dict(hueco=(180, 7000), sala=-3, cede=2),
    "golpes lejanos": dict(hueco=(150, 9000), sala=-6, cede=2, pico=13),
}


def canal(capa, nivel, puesto=None, **k):
    """Un canal en el puesto de un instrumento; lo que se diga de más manda."""
    return Canal(capa, nivel, **{**PUESTOS.get(puesto, {}), **k})
