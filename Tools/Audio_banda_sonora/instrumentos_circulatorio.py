"""
INSTRUMENTOS nuevos del sistema CIRCULATORIO: el Bazo, el Corazón, las Arterias y venas, el jefe del sistema y el Gran Trombo.

Mismas reglas de siempre: todo es síntesis, float32 con pico de 0.95 como mucho, el mismo volumen a vel = 1 y semillas fijas. Lo que
imita algo real es una EMULACIÓN; INVENTARIO, al final, dice qué le falta.
"""
from functools import lru_cache

import numpy as np
from scipy.signal import lfilter

from generar_musica_adaptativa import SR, cuadrada, filtro, filtro_movil, hz, sierra
from instrumentos_digestivo import _granos, _pega, _t
from instrumentos_mundos import TOPE, _lento, _modos, _movil_bucle, _onda, _paneo, _rng, _ruido, _salida, realce

# las bocas de un coro de voces graves: (Hz, cuánto, anchura)
BOCAS = {"u": ((300, 1.0, 70), (640, 0.40, 90), (2250, 0.07, 160)), "o": ((410, 1.0, 80), (780, 0.65, 100), (2400, 0.14, 170)), "a": ((660, 1.0, 95), (1090, 0.75, 110), (2500, 0.26, 180)),
         "e": ((420, 1.0, 80), (1720, 0.50, 130), (2450, 0.25, 180)), "i": ((290, 1.0, 70), (2050, 0.42, 140), (2800, 0.25, 190)), "m": ((240, 1.0, 60), (900, 0.09, 140), (2100, 0.03, 200))}


def _resuena(x, f, ancho):
    """Una resonancia: lo que hace una cavidad con lo que le entra."""
    r, w = np.exp(-np.pi * ancho / SR), 2 * np.pi * f / SR
    return lfilter([(1 - r) * np.sqrt(1 - 2 * r * np.cos(2 * w) + r * r)], [1, -2 * r * np.cos(w), r * r], x)


def _canta(fuente, vocal, tam=1.0):
    return sum(g * _resuena(fuente, f * tam, a) for f, g, a in BOCAS[vocal])


# ================================================================ BAZO: voces, bronce y hueso

@lru_cache(maxsize=1024)
def coro_ritual(midi, dur, vel=0.7, vocal="o", variante=0, ataque=0.12, hacia=None, ronco=0.0, voces=6, vibra=9.0):
    """Coro de voces graves que canta al unísono, como en una procesión: cada uno afina a su manera, entra un poco abajo y respira.
    hacia: la vocal a la que se abre mientras dura la nota. ronco: cuánta garganta (una octava falsa por debajo)."""
    rng = _rng("coro_ritual", midi, round(dur, 3), vocal, variante, round(ataque, 3), hacia, ronco, voces)
    n, t = _t(dur + 0.40)
    x = np.clip(t / dur, 0, 1)
    f0 = float(hz(midi))
    y = np.zeros((n, 2))
    for k in range(voces):
        tarde = 0.0 if k == 0 else rng.uniform(0.0, 0.035)
        tt = np.maximum(0, t - tarde)
        vib = vibra * rng.uniform(0.6, 1.4) * np.sin(2 * np.pi * rng.uniform(4.3, 5.5) * t + rng.uniform(0, 6)) * np.clip((tt - 0.3) / 0.6, 0, 1)
        f = f0 * 2 ** ((rng.uniform(-11, 11) * (k > 0) + vib + _lento(rng, t, 0.22, 4.0) - rng.uniform(50, 110) * np.exp(-tt / 0.055)) / 1200)
        s = sierra(f, None, rng.random())
        if ronco:
            s = s + ronco * 0.9 * sierra(f * 0.5, None, rng.random()) * (0.8 + 0.2 * np.sin(2 * np.pi * rng.uniform(22, 31) * t))
        s = filtro(s, 3400.0) + 0.05 * rng.normal(0, 1, n)
        tam = rng.uniform(0.93, 1.07)
        v = _canta(s, vocal, tam)
        if hacia:
            v = v * (1 - x) + _canta(s, hacia, tam) * x
        e = (1 - np.exp(-3.0 * tt / min(ataque, 0.5 * dur))) * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.11))
        y += _paneo(v * e, float(np.linspace(-0.8, 0.8, voces)[k]) if voces > 1 else 0.0)
    y = y / (np.std(y) + 1e-9)
    return _salida(np.tanh((0.35 + 0.5 * ronco) * y), vel, 0.05)


@lru_cache(maxsize=256)
def garganta(midi, dur, vel=0.7, variante=0, silba=(6, 8, 9, 8)):
    """Canto de garganta: una sola persona sostiene un gruñido grave y encima silba con sus propios armónicos."""
    rng = _rng("garganta", midi, round(dur, 3), variante, silba)
    n, t = _t(dur + 0.25)
    f0 = float(hz(midi))
    f = f0 * 2 ** ((_lento(rng, t, 0.18, 5.0) - 70 * np.exp(-t / 0.05)) / 1200)
    s = sierra(f, None, 0.2) + 0.8 * sierra(f * 0.5, None, 0.6) + 0.04 * rng.normal(0, 1, n)
    pasos = np.minimum((t / dur * len(silba)).astype(int), len(silba) - 1)
    donde = filtro(np.asarray(silba, dtype=float)[pasos], 7.0)
    donde[:200] = silba[0]
    canto = filtro_movil(s, f0 * donde, 22.0, "bp")
    y = _canta(s, "o" if variante % 2 else "u") / 0.05 * 0.05
    y = y / (np.std(y) + 1e-9) + 0.8 * canto / (np.std(canto) + 1e-9)
    y = y * (0.86 + 0.14 * np.sin(2 * np.pi * rng.uniform(24, 29) * t))
    e = np.minimum(1, t / 0.06) * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.07))
    return _salida(np.tanh(0.7 * y) * e, vel, 0.04)


@lru_cache(maxsize=128)
def campana_bronce(midi, vel=0.8, variante=0, dur=4.5):
    """Campana de iglesia, fundida en bronce: el zumbido una octava abajo, la tercera menor que la hace triste y cada parcial latiendo
    contra su gemelo."""
    rng = _rng("campana_bronce", midi, variante, round(dur, 2))
    n, t = _t(dur)
    f0 = float(hz(midi))
    r = np.array([0.5, 1.0, 1.189, 1.503, 2.0, 2.51, 2.66, 3.01, 4.17, 5.43, 6.80, 8.21])
    a = np.array([0.75, 0.95, 0.80, 0.34, 1.0, 0.30, 0.26, 0.36, 0.26 * vel + 0.05, 0.20 * vel, 0.15 * vel, 0.10 * vel])
    d = np.array([0.32, 0.62, 0.80, 1.05, 1.15, 1.6, 1.8, 2.1, 3.2, 4.6, 6.2, 8.0])
    late = rng.uniform(0.25, 0.9, 12)
    y = _modos(np.concatenate([f0 * r, f0 * r + late]), np.concatenate([a, 0.55 * a]), np.concatenate([d, d * 1.04]), n, rng) * np.minimum(1, t / 0.002)
    y += _modos(np.array([410.0, 690.0, 1130.0]) * rng.uniform(0.97, 1.03), [0.8, 0.6, 0.4], [30, 38, 50], n, rng) * 0.6 + _ruido(rng, n, [900.0, 5200.0]) * np.exp(-t / 0.005) * 0.9 * vel
    return _salida(y, vel, 0.4)


@lru_cache(maxsize=32)
def huesos(vel=0.75, variante=0):
    """Dos huesos que chocan: madera no, piedra tampoco; seco, hueco y con un segundo rebote."""
    rng = _rng("huesos", variante)
    n, t = _t(0.20)
    f = rng.uniform(0.90, 1.12) * np.array([760.0, 1430.0, 2240.0, 3380.0, 4700.0])
    y = _modos(f, [1.0, 0.75, 0.45, 0.3, 0.2], [48, 60, 78, 100, 130], n, rng) + _ruido(rng, n, [1500.0, 7000.0]) * np.exp(-t / 0.0022) * 0.8
    k = int(rng.uniform(0.032, 0.055) * SR)
    y[k:] += 0.35 * y[:-k]
    return _salida(y, vel, 0.02)


@lru_cache(maxsize=32)
def sonajero(vel=0.6, variante=0, dur=0.20):
    """Sonajero de huesecillos y conchas."""
    rng = _rng("sonajero", variante, round(dur, 3))
    n, _ = _t(dur + 0.05)
    cuantos = int(170 * dur)
    y = _granos(rng, n, np.sort(dur * rng.beta(1.3, 1.9, cuantos)), rng.uniform(0.2, 1.0, cuantos), (2300.0, 7600.0), 260.0)
    return _salida(y, vel, 0.02)


@lru_cache(maxsize=32)
def tambor_ritual(midi=34, vel=0.9, variante=0):
    """El tambor de la procesión: parche flojo, tapado con tela, y una cuerda de tripa que zumba por dentro."""
    rng = _rng("tambor_ritual", midi, variante)
    n, t = _t(0.95)
    f0 = float(hz(midi)) * 2 ** (rng.uniform(-0.12, 0.12) / 12)
    f = f0 * (1 + 0.55 * np.exp(-t / 0.030) * vel)
    fase = 2 * np.pi * np.cumsum(f) / SR
    y = np.sin(fase) * np.exp(-t * 5.4) + 0.35 * np.sin(1.59 * fase) * np.exp(-t * 9) + 0.18 * np.sin(2.3 * fase) * np.exp(-t * 14)
    tripa = filtro(rng.normal(0, 1, n), [180.0, 1500.0], "bandpass") * np.clip(np.sin(fase), 0, 1) ** 2 * np.exp(-t * 8)
    y += 0.55 * tripa / (np.std(tripa[:SR // 10]) + 1e-9) * 0.35 + _ruido(rng, n, [90.0, 900.0]) * np.exp(-t / 0.010) * 1.0 * vel
    return _salida(np.tanh(1.25 * y), vel, 0.05)


@lru_cache(maxsize=512)
def guembri(midi, dur, vel=0.85, variante=0, zumba=0.5):
    """Bajo de tres cuerdas sobre una caja forrada de piel, de los que se usan para entrar en trance: suena a cuerda y a tambor a la vez,
    y en el mástil lleva una chapa con anillas que zumban."""
    rng = _rng("guembri", midi, round(dur, 3), variante, zumba)
    n, t = _t(dur + 0.12)
    f0 = float(hz(midi))
    fase = 2 * np.pi * np.cumsum(f0 * (1 + 0.022 * np.exp(-t / 0.025))) / SR
    y = np.zeros(n)
    for h in range(1, min(int(3600 / f0), 30) + 1):
        fh = h * f0
        piel = 1 + 1.6 / (1 + ((fh - 135) / 40) ** 2) + 0.9 / (1 + ((fh - 410) / 95) ** 2)
        y += abs(np.sin(np.pi * h * 0.17)) / h ** 1.05 * piel * np.exp(-t * (2.6 + 0.011 * fh)) * np.sin(h * fase + rng.uniform(-0.4, 0.4))
    y /= np.max(np.abs(y)) + 1e-9
    golpe = np.sin(2 * np.pi * np.cumsum(118 * (1 + 0.5 * np.exp(-t / 0.01))) / SR) * np.exp(-t * 26) + 0.6 * _ruido(rng, n, [400.0, 3200.0]) * np.exp(-t / 0.006)
    anillas = filtro(rng.normal(0, 1, n), [2600.0, 7500.0], "bandpass") * np.clip(np.sin(fase), 0, 1) ** 6 * np.exp(-t * 7)
    y = y + 0.42 * vel * golpe + zumba * 0.30 * anillas / (np.std(anillas[:SR // 8]) + 1e-9) * 0.35
    y *= np.minimum(1, t / 0.002) * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.03))
    return _salida(np.tanh(1.5 * y), vel, 0.02)


@lru_cache(maxsize=32)
def murmullo(dur, vel=0.5, variante=0):
    """Alguien que reza entre dientes: aire con forma de sílabas."""
    rng = _rng("murmullo", round(dur, 3), variante)
    n, t = _t(dur)
    aire = rng.normal(0, 1, n)
    vocal = list("uoaeim")
    y, i = np.zeros(n), 0
    while i < n:
        m = int(rng.uniform(0.09, 0.24) * SR)
        k = min(m, n - i)
        w = np.sin(np.pi * np.arange(k) / m) ** 0.8
        y[i:i + k] += _canta(aire[i:i + k], vocal[int(rng.integers(0, 6))], 1.12)[:k] * w * rng.uniform(0.3, 1.0)
        if rng.random() < 0.3:      # una ese
            s = min(int(0.05 * SR), n - i)
            y[i:i + s] += filtro(aire[i:i + s], 4200.0, "highpass") * 0.010 * np.hanning(s)
        i += int(m * rng.uniform(0.8, 1.2))
    return _salida(y * np.sin(np.pi * np.clip(t / dur, 0, 1)) ** 0.6, vel, 0.05)


@lru_cache(maxsize=16)
def tierra(vel=0.7, variante=0, dur=0.9):
    """La tierra de una tumba que se mueve por dentro: retumba, se abre y caen terrones."""
    rng = _rng("tierra", variante, round(dur, 3))
    n, t = _t(dur)
    y = 1.3 * _ruido(rng, n, [38.0, 170.0]) * np.sin(np.pi * np.clip(t / dur, 0, 1)) ** 0.7
    c = int(46 * dur)
    y = y / (np.std(y) + 1e-9) + 0.9 * _granos(rng, n, np.sort(dur * rng.beta(2.2, 1.6, c)), rng.uniform(0.2, 1, c), (240.0, 1700.0), 90.0, 4)
    return _salida(y + 0.4 * _ruido(rng, n, [400.0, 2600.0]) * np.clip(t / dur, 0, 1) ** 2 * (1 - t / dur), vel, 0.06)


@lru_cache(maxsize=2)
def cementerio(n, semilla, rafagas):
    """El cementerio de noche, del largo del loop: viento entre las lápidas, una rendija que silba y rezos que no se entienden."""
    rng = _rng("cementerio", semilla, n)
    o = _onda(n, rafagas) ** 1.4
    y = np.stack([_movil_bucle(rng.normal(0, 1, n), 230 + 420 * _onda(n, rafagas, 0.22 * l), 2.0) for l in range(2)], 1)
    y = y / np.std(y) * (0.25 + 0.75 * o)[:, None]
    rendija = _movil_bucle(rng.normal(0, 1, n), 1050 + 330 * _onda(n, 2 * rafagas + 1), 34.0)
    y += _paneo(rendija / np.std(rendija) * 0.30 * o ** 2, 0.45)
    seg = n / SR
    for k in range(int(seg / 7)):
        x = murmullo(round(float(rng.uniform(1.6, 3.4)), 2), 0.6, k)
        _pega(y, x / (np.std(x) + 1e-9) * 0.42, (k + rng.uniform(0.1, 0.9)) * n / int(seg / 7), float(rng.uniform(-0.95, 0.95)))
    return (0.12 * y / (np.sqrt(np.mean(y ** 2)) + 1e-9)).astype(np.float32)


# ================================================================ CORAZÓN: la forja

@lru_cache(maxsize=128)
def yunque_gigante(midi, vel=0.9, variante=0, dur=2.2):
    """Un yunque del tamaño de una casa: afinado, con el bloque de piedra debajo que da un golpe grave."""
    rng = _rng("yunque_gigante", midi, variante, round(dur, 2))
    n, t = _t(dur)
    f0 = float(hz(midi))
    r = np.array([0.5, 1.0, 1.498, 2.0, 2.76, 3.98, 5.40, 7.1, 9.3]) * rng.uniform(0.998, 1.002, 9)
    a = np.array([0.45, 1.0, 0.30, 0.55, 0.62, 0.30, 0.42, 0.22, 0.22]) * np.array([1, 1, 1, 1, vel, vel, vel, vel, vel])
    d = np.array([1.6, 1.7, 2.3, 2.4, 3.0, 4.2, 5.4, 8.0, 11.0])
    y = _modos(np.concatenate([f0 * r, f0 * r * 1.003]), np.concatenate([a, 0.6 * a]), np.concatenate([d, d * 1.15]), n, rng)
    piedra = np.sin(2 * np.pi * np.cumsum(62 * (1 + 0.9 * np.exp(-t / 0.018))) / SR) * np.exp(-t * 13)
    y += 1.6 * vel * piedra + _ruido(rng, n, [1800.0, 9000.0]) * np.exp(-t / 0.0028) * 2.0 * vel + _ruido(rng, n, [200.0, 1400.0]) * np.exp(-t / 0.014) * 0.8 * vel
    return _salida(np.tanh(0.55 * y), vel, 0.2)


@lru_cache(maxsize=512)
def bajo_fuelle(midi, dur, vel=0.85, variante=0, abre=0.6):
    """El bajo que respira con el fuelle: una lengüeta enorme que tarda un poco en hablar y se hincha con el aire."""
    rng = _rng("bajo_fuelle", midi, round(dur, 3), variante, abre)
    n, t = _t(dur + 0.09)
    f0 = float(hz(midi))
    aire = (1 - np.exp(-t / 0.022)) * (0.80 + 0.20 * np.sin(np.pi * np.clip(t / dur, 0, 1)) ** 0.7)
    f = f0 * (1 - 0.018 * np.exp(-t / 0.028)) * (1 + 0.0015 * np.sin(2 * np.pi * 5 * t))
    s = 0.75 * cuadrada(f) + 0.6 * sierra(f, None, 0.3) + 0.35 * sierra(f * 1.004, None, 0.7)
    y = filtro_movil(s, 170 + 2.0 * f0 + (500 + 1700 * abre) * vel * aire ** 2, 1.4)
    y = np.tanh(1.7 * y * aire) + 0.35 * _resuena(s, 440.0, 160) * aire + 0.10 * _ruido(rng, n, [300.0, 2200.0]) * np.exp(-t / 0.03)
    y *= np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.022))
    return _salida(y, vel, 0.02)


@lru_cache(maxsize=16)
def fuelle(dur, vel=0.7, inhala=True, variante=0):
    """El fuelle de la forja: cuero, aire que entra o sale, y la brasa que contesta."""
    rng = _rng("fuelle", round(dur, 3), inhala, variante)
    n, t = _t(dur)
    x = np.clip(t / dur, 0, 1)
    forma = np.sin(np.pi * x ** (1.4 if inhala else 0.6)) ** 1.2
    y = filtro_movil(rng.normal(0, 1, n), (260 + 500 * x) if inhala else (900 - 560 * x), 1.6, "bp") * forma
    y = y / (np.std(y) + 1e-9) + 0.25 * _granos(rng, n, np.sort(rng.uniform(0, dur, int(16 * dur))), rng.uniform(0.2, 1, int(16 * dur)), (300.0, 1100.0), 70.0)
    return _salida(y, vel, 0.05)


@lru_cache(maxsize=256)
def herreros(midi, dur, vel=0.85, vocal="o", variante=0):
    """Los herreros: ocho gargantas que empujan la misma nota a la vez que el martillo. ¡Oh!"""
    y = coro_ritual(midi, dur, 1.0, vocal, variante, 0.018, None, 0.75, 7, 4.0).astype(np.float64)
    t = np.arange(len(y)) / SR
    y = y * (0.72 + 0.6 * np.exp(-t / 0.07))[:, None]
    return _salida(np.tanh(3.2 * realce(y, 1500.0, 4.0, 0.8)), vel, 0.04)


@lru_cache(maxsize=16)
def martillo_pilon(vel=0.95, variante=0):
    """El martillo pilón: una torre de hierro que cae, la chapa que se dobla y el vapor que sale después."""
    rng = _rng("martillo_pilon", variante)
    n, t = _t(1.05)
    y = 1.9 * np.sin(2 * np.pi * np.cumsum(43 * (1 + 1.6 * np.exp(-t / 0.020))) / SR) * np.exp(-t * 6.0)
    y += _modos(rng.uniform(0.97, 1.03) * np.array([178.0, 263.0, 391.0, 640.0, 1040.0, 1720.0, 2900.0]), [0.8, 0.7, 0.6, 0.5, 0.4, 0.3, 0.2], [9, 10, 12, 15, 19, 25, 34], n, rng) * 0.8
    y += _ruido(rng, n, [120.0, 3800.0]) * np.exp(-t / 0.012) * 1.3
    s = np.maximum(0, t - 0.13)
    y += filtro(rng.normal(0, 1, n), [2200.0, 9000.0], "bandpass") * (1 - np.exp(-s / 0.03)) * np.exp(-s / 0.16) * 0.55
    return _salida(np.tanh(1.1 * y), vel, 0.08)


@lru_cache(maxsize=32)
def maquinaria(vel=0.7, variante=0):
    """Una pieza de la máquina que encaja: clac de hierro con su holgura."""
    rng = _rng("maquinaria", variante)
    n, t = _t(0.17)
    y = _modos(rng.uniform(0.85, 1.2) * np.array([330.0, 610.0, 980.0, 1650.0, 2700.0]), [1.0, 0.8, 0.7, 0.5, 0.35], [38, 44, 55, 70, 95], n, rng) + _ruido(rng, n, [900.0, 6500.0]) * np.exp(-t / 0.003)
    k = int(rng.uniform(0.018, 0.030) * SR)
    y[k:] += 0.55 * y[:-k]
    return _salida(np.tanh(0.9 * y), vel, 0.02)


@lru_cache(maxsize=16)
def temple(dur, vel=0.7, variante=0):
    """Hierro al rojo que entra en el agua."""
    rng = _rng("temple", round(dur, 3), variante)
    n, t = _t(dur)
    hierve = 0.55 + 0.45 * np.abs(filtro(rng.normal(0, 1, n), 34.0)) / 0.03
    y = filtro_movil(rng.normal(0, 1, n), 6200 * np.exp(-t / (0.55 * dur)) + 1100, 0.9, "bp") * np.minimum(hierve, 2.0) * np.minimum(1, t / 0.012) * np.exp(-t / (0.42 * dur))
    return _salida(y, vel, 0.08)


@lru_cache(maxsize=2)
def fragua(n, semilla, soplidos):
    """La forja por dentro, del largo del loop: el fuego ruge cuando el fuelle sopla ('soplidos' por loop) y salta alguna chispa."""
    rng = _rng("fragua", semilla, n)
    sopla = _onda(n, soplidos) ** 1.3
    y = np.stack([_movil_bucle(rng.normal(0, 1, n), 130 + 330 * _onda(n, soplidos, 0.03 * l), 1.1) for l in range(2)], 1)
    y = y / np.std(y) * (0.30 + 0.70 * sopla)[:, None]
    seg = n / SR
    cuantas = int(seg * 9)
    chispas = np.zeros((n, 2))
    for k in range(6):
        m = cuantas // 6
        cuando = np.sort(rng.uniform(0, seg - 0.1, m))
        fuerza = rng.uniform(0.1, 1, m) ** 2 * (0.3 + 0.7 * sopla[(cuando * SR).astype(int)])
        chispas += _paneo(_granos(rng, n, cuando, fuerza, (1200.0, 6800.0), 190.0), float(np.linspace(-0.9, 0.9, 6)[k]))
    y += chispas / (np.std(chispas) + 1e-9) * 0.55
    y = np.tanh(0.32 * y)
    return (0.12 * y / (np.sqrt(np.mean(y ** 2)) + 1e-9)).astype(np.float32)


@lru_cache(maxsize=16)
def latido(vel=0.9, segundo=0, midi=30):
    """El corazón de verdad: lub (segundo = 0) y dub (1), más corto y un poco más alto."""
    rng = _rng("latido", segundo, midi)
    n, t = _t(0.42)
    f = float(hz(midi + 4 * segundo)) * (1 + (0.55 - 0.15 * segundo) * np.exp(-t / 0.028))
    y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * (11 + 7 * segundo)) * np.minimum(1, t / 0.006) + 0.35 * _ruido(rng, n, [60.0, 340.0]) * np.exp(-t / 0.024)
    return _salida(np.tanh(1.3 * y), vel, 0.05)


# ================================================================ ARTERIAS Y VENAS: el dragón

@lru_cache(maxsize=48)
def taiko(midi=33, vel=0.9, variante=0):
    """Tambor taiko grande: el palo, el parche tenso que baja medio tono y la sala que lo devuelve."""
    rng = _rng("taiko", midi, variante)
    n, t = _t(1.15)
    f0 = float(hz(midi)) * 2 ** (rng.uniform(-0.10, 0.10) / 12)
    fase = 2 * np.pi * np.cumsum(f0 * (1 + (0.22 + 0.40 * vel) * np.exp(-t / 0.036))) / SR
    y = np.sin(fase) * np.exp(-t * 4.0) + 0.5 * np.sin(1.593 * fase) * np.exp(-t * 7) + 0.32 * np.sin(2.136 * fase) * np.exp(-t * 10) + 0.22 * np.sin(2.653 * fase) * np.exp(-t * 13)
    y += _ruido(rng, n, [220.0, 2600.0]) * np.exp(-t / 0.011) * 1.5 * vel + 0.5 * vel * _modos(np.array([540.0, 910.0, 1480.0]) * rng.uniform(0.95, 1.05), [1.0, 0.7, 0.5], [55, 70, 95], n, rng)
    return _salida(np.tanh(1.35 * y), vel, 0.08)


@lru_cache(maxsize=32)
def aro(vel=0.75, variante=0):
    """El palo en el aro del taiko."""
    rng = _rng("aro", variante)
    n, t = _t(0.13)
    y = _modos(rng.uniform(0.94, 1.06) * np.array([890.0, 1720.0, 2650.0, 4100.0]), [1.0, 0.7, 0.5, 0.3], [70, 85, 110, 150], n, rng) + _ruido(rng, n, [1200.0, 7000.0]) * np.exp(-t / 0.002) * 0.9
    return _salida(y, vel, 0.01)


@lru_cache(maxsize=16)
def aletazo(vel=0.85, variante=0, dur=0.52):
    """Un aletazo: el cuero se tensa, empuja el aire y vuelve."""
    rng = _rng("aletazo", variante, round(dur, 3))
    n, t = _t(dur)
    x = t / dur
    empuja = np.exp(-((x - 0.30) / 0.13) ** 2) + 0.38 * np.exp(-((x - 0.72) / 0.12) ** 2)
    y = filtro_movil(rng.normal(0, 1, n), 150 + 720 * empuja, 1.0, "bp") * empuja
    y = y / (np.std(y) + 1e-9) + 1.1 * np.sin(2 * np.pi * np.cumsum(38 + 30 * empuja) / SR) * empuja
    k = int(0.22 * dur * SR)
    y[k:k + SR // 20] += 1.6 * _ruido(rng, SR // 20, [350.0, 2600.0])[:len(y[k:k + SR // 20])] * np.exp(-np.arange(len(y[k:k + SR // 20])) / SR / 0.009)
    return _salida(np.tanh(0.8 * y), vel, 0.05)


@lru_cache(maxsize=16)
def rugido(dur, vel=0.9, variante=0, midi=31):
    """El dragón ruge: tres gargantas que no se ponen de acuerdo, aire y piedras."""
    rng = _rng("rugido", round(dur, 3), variante, midi)
    n, t = _t(dur)
    x = np.clip(t / dur, 0, 1)
    forma = np.minimum(1, t / (0.12 * dur)) * (1 - x) ** 0.7
    sube = 1 + 0.45 * np.sin(np.pi * x ** 0.6) - 0.25 * x
    y = np.zeros((n, 2))
    for k in range(3):
        f = float(hz(midi)) * (1.0, 1.42, 1.93)[k] * sube * 2 ** (_lento(rng, t, 0.05, 0.9) / 12)
        s = np.tanh(2.4 * sierra(f, None, rng.random())) * (0.6 + 0.4 * np.sin(2 * np.pi * np.cumsum(rng.uniform(21, 33) * sube) / SR))
        y += _paneo(s, (-0.5, 0.0, 0.5)[k]) * (1.0, 0.7, 0.5)[k]
    aire = rng.normal(0, 1, n)
    y += _paneo(aire * 0.5, 0.0)
    boca = 380 + 620 * np.sin(np.pi * x ** 0.7)
    z = np.stack([filtro_movil(y[:, l], boca * (1 + 0.05 * l), 1.8, "bp") + 0.7 * filtro_movil(y[:, l], 2.6 * boca, 2.0, "bp") + 0.35 * filtro(y[:, l], 260.0) for l in range(2)], 1)
    return _salida(np.tanh(1.8 * z / (np.std(z) + 1e-9) * 0.6) * forma[:, None], vel, 0.08)


@lru_cache(maxsize=16)
def llamarada(dur, vel=0.85, variante=0):
    """Fuego que sale de la boca del dragón y pasa de un lado al otro."""
    rng = _rng("llamarada", round(dur, 3), variante)
    n, t = _t(dur)
    x = np.clip(t / dur, 0, 1)
    e = np.minimum(1, t / 0.05) * (1 - x) ** 1.1 * (0.75 + 0.25 * np.minimum(2, np.abs(filtro(rng.normal(0, 1, n), 26.0)) / 0.028))
    pan = np.clip((1 if variante % 2 else -1) * (0.9 - 1.8 * x), -0.9, 0.9)
    y = filtro_movil(rng.normal(0, 1, n), 420 + 2600 * (1 - x) * np.minimum(1, t / 0.08), 0.8, "bp") + 0.8 * _ruido(rng, n, [50.0, 260.0])
    y = y * e
    return _salida(np.stack([y * np.sqrt((1 - pan) / 2), y * np.sqrt((1 + pan) / 2)], 1), vel, 0.08)


@lru_cache(maxsize=2)
def viento_veloz(n, semilla, cruces):
    """Volar muy deprisa, del largo del loop: el aire en los oídos, que nunca se queda quieto."""
    rng = _rng("viento_veloz", semilla, n)
    y = np.stack([_movil_bucle(rng.normal(0, 1, n), 420 + 1300 * _onda(n, cruces, 0.17 * l) ** 1.5 + 260 * _onda(n, 7 * cruces, 0.4 * l), 1.1) for l in range(2)], 1)
    y = y / np.std(y) * (0.45 + 0.55 * _onda(n, cruces, 0.1))[:, None]
    grave = np.stack([filtro(np.concatenate([(z := rng.normal(0, 1, n))[-SR:], z]), [45.0, 190.0], "bandpass")[SR:] for _ in range(2)], 1)
    y += grave / np.std(grave) * 0.55 * (0.4 + 0.6 * _onda(n, 3 * cruces + 1))[:, None]
    return (0.12 * y / (np.sqrt(np.mean(y ** 2)) + 1e-9)).astype(np.float32)


# ================================================================ JEFE y GRAN TROMBO: sangre espesa

@lru_cache(maxsize=512)
def fibrina(midi, dur, vel=0.8, variante=0):
    """Un hilo de fibrina tensado hasta chirriar: se pellizca, se estira (la nota sube) y se pega."""
    rng = _rng("fibrina", midi, round(dur, 3), variante)
    n, t = _t(dur + 0.10)
    f0 = float(hz(midi))
    f = f0 * 2 ** ((38 * np.exp(-t / 0.018) - 14 * (1 - np.exp(-t / 0.12))) / 1200)
    fase = 2 * np.pi * np.cumsum(f) / SR
    y = np.zeros(n)
    for h in range(1, min(int(7500 / f0), 36) + 1):
        y += abs(np.sin(np.pi * h * 0.13)) / h ** 0.75 * np.exp(-t * (3.2 + 0.35 * h)) * np.sin(h * fase * np.sqrt(1 + 9e-5 * h * h) + rng.uniform(-0.5, 0.5))
    y = np.tanh(2.2 * y / (np.max(np.abs(y)) + 1e-9)) + _ruido(rng, n, [1600.0, 7500.0]) * np.exp(-t / 0.004) * 0.5 * vel
    y *= np.minimum(1, t / 0.0015) * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.018))
    return _salida(realce(y, 1150.0, 5.0, 1.3), vel, 0.02)


@lru_cache(maxsize=16)
def embolo(vel=0.9, variante=0):
    """Un émbolo: un tapón que viene por el tubo, pasa y revienta contra la pared."""
    rng = _rng("embolo", variante)
    n, t = _t(0.75)
    y = 1.7 * np.sin(2 * np.pi * np.cumsum(50 * (1 + 1.3 * np.exp(-t / 0.026))) / SR) * np.exp(-t * 7.5)
    moja = filtro_movil(rng.normal(0, 1, n), 260 + 1500 * np.exp(-t / 0.05), 2.4, "bp") * np.exp(-t * 9)
    y += 0.8 * moja / (np.max(np.abs(moja)) + 1e-9) + _modos(rng.uniform(0.94, 1.06) * np.array([142.0, 236.0, 388.0, 610.0]), [0.6, 0.5, 0.35, 0.2], [13, 16, 21, 28], n, rng)
    return _salida(np.tanh(1.3 * y), vel, 0.06)


@lru_cache(maxsize=32)
def plaquetas(vel=0.6, variante=0):
    """Plaquetas que se van pegando unas a otras: chasquidos blandos en racimo."""
    rng = _rng("plaquetas", variante)
    n, _ = _t(0.16)
    m = int(rng.integers(3, 7))
    y = _granos(rng, n, np.sort(rng.uniform(0, 0.085, m)), rng.uniform(0.5, 1, m), (620.0, 2900.0), 120.0, 3)
    return _salida(y, vel, 0.02)


@lru_cache(maxsize=2)
def torrente(n, semilla, latidos, vueltas, espeso=0.5):
    """La sangre en una arteria grande, del largo del loop: empuja con cada latido y, cuanto más espesa, más grave y más lenta."""
    rng = _rng("torrente", semilla, n, espeso)
    fase = (latidos * np.arange(n) / n) % 1.0
    empuja = np.exp(-fase / 0.22) * (1 - np.exp(-fase / 0.03)) + 0.45 * np.exp(-np.maximum(0, fase - 0.34) / 0.16) * (fase > 0.34)
    empuja = 0.30 + 0.70 * empuja / empuja.max()
    y = np.stack([_movil_bucle(rng.normal(0, 1, n), (190 - 80 * espeso) + (620 - 330 * espeso) * empuja * (0.6 + 0.4 * _onda(n, vueltas, 0.3 * l)), 1.3) for l in range(2)], 1)
    y = y / np.std(y) * empuja[:, None]
    seg = n / SR
    for k in range(int(seg * (1.2 + 1.5 * espeso))):
        x = plaquetas(0.7, k % 12)
        _pega(y, x / (np.max(np.abs(x)) + 1e-9) * rng.uniform(0.2, 1.1), rng.uniform(0, n), float(rng.uniform(-0.9, 0.9)))
    return (0.12 * y / (np.sqrt(np.mean(y ** 2)) + 1e-9)).astype(np.float32)


def sint_trombo(abajo=110.0, arriba=900.0, dist=3.0):
    """El trombo, para render_linea: una masa que se arrastra, pastosa; el filtro llega tarde a cada nota."""
    def sintetizar(d):
        f = d["f"]
        t = np.arange(len(f)) / SR
        s = sierra(f * 0.996, None, 0.1) + sierra(f * 1.005, None, 0.5) + 0.9 * cuadrada(f * 0.5) + 0.5 * sierra(f * 1.498, None, 0.7) * np.clip(d["acento"], 0, 1)
        llega = 1 - np.exp(-np.maximum(0, d["desde"]) / 0.09)
        corte = abajo + (arriba - abajo) * llega * (0.55 + 0.45 * d["acento"]) * (0.86 + 0.14 * np.sin(2 * np.pi * 3.1 * t))
        y = filtro_movil(np.tanh(1.2 * s), corte, 2.0)
        return np.tanh(dist * y) * filtro(d["compuerta"], 30.0)
    return sintetizar


INVENTARIO = {
    "coro_ritual": ("Bazo y jefes", "emulación de un coro de voces graves", "vocales sin palabras; no hay consonantes ni respiraciones"),
    "garganta": ("Bazo y Paciente 000", "emulación de canto de garganta", "un solo cantante, sin cambiar de aire"),
    "campana_bronce": ("Bazo", "emulación de una campana de iglesia", "el badajo siempre pega en el mismo sitio"),
    "guembri": ("Bazo", "emulación de un guembri", "las anillas zumban siempre igual"),
    "huesos": ("Bazo", "huesos que chocan", "inventado"),
    "sonajero": ("Bazo", "sonajero de huesecillos", "inventado"),
    "tambor_ritual": ("Bazo", "tambor de procesión con bordón", "un solo punto de golpe"),
    "murmullo": ("Bazo", "rezos entre dientes", "no son palabras"),
    "tierra": ("Bazo", "tierra que se abre", "inventado"),
    "cementerio": ("Bazo", "el cementerio de noche", "inventado"),
    "yunque_gigante": ("Corazón", "yunque gigante afinado", "un yunque de verdad no afina así"),
    "bajo_fuelle": ("Corazón", "bajo de lengüeta movido por un fuelle", "inventado"),
    "fuelle": ("Corazón", "fuelle de cuero", "inventado"),
    "herreros": ("Corazón", "coro de herreros", "gritan una vocal, no palabras"),
    "martillo_pilon": ("Corazón", "martillo pilón de vapor", "inventado"),
    "maquinaria": ("Corazón", "piezas que encajan", "inventado"),
    "temple": ("Corazón", "hierro al rojo en el agua", "inventado"),
    "fragua": ("Corazón", "la forja por dentro", "inventado"),
    "latido": ("Corazón", "los dos ruidos del corazón", "sin soplo"),
    "taiko": ("Arterias y jefes", "emulación de un taiko grande", "un solo punto de golpe"),
    "aro": ("Arterias", "el palo en el aro", "un solo punto de golpe"),
    "aletazo": ("Arterias", "aletazo", "inventado"),
    "rugido": ("Arterias", "rugido de dragón", "inventado"),
    "llamarada": ("Arterias", "fuego que cruza", "inventado"),
    "viento_veloz": ("Arterias", "el aire al volar", "inventado"),
    "fibrina": ("Jefe y Gran Trombo", "hilo de fibrina tensado", "inventado"),
    "embolo": ("Gran Trombo", "émbolo", "inventado"),
    "plaquetas": ("Gran Trombo", "plaquetas que se pegan", "inventado"),
    "torrente": ("Jefe y Gran Trombo", "sangre que empuja con cada latido", "inventado"),
    "sint_trombo": ("Gran Trombo", "bajo pastoso que llega tarde", "inventado"),
}
