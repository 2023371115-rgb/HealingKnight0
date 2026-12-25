"""
INSTRUMENTOS y ruidos propios de los JEFES de cada nivel: lo que hace que se sepa quién es antes de verlo.

Mismas reglas de siempre: todo es síntesis, float32 con pico de 0.95 como mucho, el mismo volumen a vel = 1 y semillas fijas. Lo que
imita algo real es una EMULACIÓN; INVENTARIO, al final, dice qué le falta.
"""
from functools import lru_cache

import numpy as np

from generar_musica_adaptativa import SR, cuadrada, filtro, filtro_movil, hz, sierra
from instrumentos_circulatorio import _canta, _resuena
from instrumentos_digestivo import _granos, _t
from instrumentos_mundos import _cuerda, _lento, _modos, _paneo, _rng, _ruido, _salida, realce


# ================================================================ con nota

@lru_cache(maxsize=2048)
def jarana(midi, dur, vel=0.8, voz=0, variante=0):
    """Guitarra pequeña de cuerdas pulsadas que se rasguea: cada voz del acorde entra unos milisegundos después de la anterior, hacia
    abajo o hacia arriba según el golpe. Seca y con mucha madera."""
    rng = _rng("jarana", midi, round(dur, 3), voz, variante)
    d = min(dur, 0.9)
    y = _cuerda(midi, d, vel, rng, 0.21, 0.16, 5200.0, 3.6, 2.2, 0.00006, cents=float(rng.uniform(-4, 4)), salida=0.05)
    n = len(y)
    t = np.arange(n) / SR
    caja = 0.5 * _resuena(y, 210, 60) + 0.6 * _resuena(y, 430, 90) + 0.4 * _resuena(y, 980, 160)
    y = y + 1.4 * caja / (np.max(np.abs(caja)) + 1e-9) * np.max(np.abs(y))
    uña = _ruido(rng, n, [2600, 9000]) * np.exp(-t / 0.004)
    y = y / (np.max(np.abs(y)) + 1e-9) + 0.20 * vel * uña / (np.max(np.abs(uña)) + 1e-9)
    orden = voz if variante % 2 == 0 else 3 - voz
    tarde = int(max(0, orden) * 0.0085 * SR)
    return _salida(np.concatenate([np.zeros(tarde), y]), vel, 0.03)


@lru_cache(maxsize=1024)
def enjambre(midi, dur, vel=0.75, variante=0):
    """Un enjambre que canta una nota: muchas alas que no se ponen de acuerdo. Sierras finas muy desafinadas que tiemblan entre 24 y 60
    veces por segundo y se cruzan de lado."""
    rng = _rng("enjambre", midi, round(dur, 3), variante)
    n, t = _t(dur + 0.10)
    f0, y = float(hz(midi)), np.zeros((n, 2))
    for k in range(9):
        c = 0.0 if k == 0 else rng.uniform(-26, 26)
        f = f0 * 2 ** ((c + _lento(rng, t, 0.07, 9.0) - 90 * np.exp(-t / 0.020)) / 1200)
        s = sierra(f, None, rng.random()) - 0.75 * sierra(f, None, rng.random())
        ala = 0.62 + 0.38 * np.sin(2 * np.pi * rng.uniform(24, 60) * t + rng.uniform(0, 6))
        y += _paneo(s * ala * (1.0 if k == 0 else 0.62), float(np.clip(rng.uniform(-1, 1) * 0.9, -1, 1)))
    e = np.minimum(1, t / 0.010) * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.030))
    y = np.stack([filtro_movil(y[:, i], 900 + 4200 * vel * np.exp(-t / 0.22) + 1500 * vel, 1.1, "lp") for i in (0, 1)], 1) * e[:, None]
    y = filtro(y, 180.0, "highpass")
    return _salida(np.tanh(1.1 * y / (np.std(y) * 3 + 1e-9)), vel, 0.012)


@lru_cache(maxsize=2048)
def bandoneon(midi, dur, vel=0.8, variante=0):
    """Bandoneón: dos lengüetas libres por nota, a la octava, dentro de una caja de madera. El fuelle empuja con un golpe al empezar y se
    afloja; con acento, la mano da un tirón. Se oye el botón."""
    rng = _rng("bandoneon", midi, round(dur, 3), variante)
    n, t = _t(dur + 0.09)
    f0 = float(hz(midi)) * 2 ** (rng.uniform(-3, 3) / 1200)
    v = 1 + 0.0016 * np.sin(2 * np.pi * rng.uniform(5.2, 6.0) * t) * np.clip((t - 0.25) / 0.3, 0, 1)
    s = 0.62 * cuadrada(f0 * v, None, 0.1) + 0.50 * sierra(f0 * v, None, 0.3) + 0.46 * sierra(2 * f0 * 1.0009 * v, None, 0.6) + 0.16 * sierra(f0 * 1.0025 * v, None, 0.8)
    fuelle = (1 - np.exp(-3.2 * t / 0.022)) * (0.80 + (0.10 + 0.42 * vel ** 2) * np.exp(-t / 0.075)) * (1 - 0.22 * np.clip(t / max(dur, 0.4), 0, 1))
    y = filtro_movil(s, 700 + 4700 * (vel * np.clip(fuelle, 0, 1.3)) ** 1.5, 0.8, "lp")
    y = y + 0.55 * _resuena(y, 640, 150) + 0.45 * _resuena(y, 1500, 280) + 0.25 * _resuena(y, 2700, 500)
    y = realce(y, 380, -2.5, 0.9) * fuelle * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.022))
    boton = _ruido(rng, n, [900, 4200]) * np.exp(-t / 0.0035)
    aire = _ruido(rng, n, [1500, 7000]) * fuelle * 0.02
    y = y / (np.std(y) + 1e-9) + 0.5 * boton / (np.max(np.abs(boton)) + 1e-9) + aire
    return _salida(y, vel, 0.012)


@lru_cache(maxsize=512)
def nave(midi, dur, vel=0.85, variante=0):
    """La sirena de una nave enorme: metal de sintetizador que se abre como una compuerta, con el casco que vibra debajo."""
    rng = _rng("nave", midi, round(dur, 3), variante)
    n, t = _t(dur + 0.22)
    f0, x, y = float(hz(midi)), np.clip(t / dur, 0, 1), np.zeros((n, 2))
    for k, c in enumerate((0, -9, 9, -17, 17)):
        f = f0 * 2 ** ((c + _lento(rng, t, 0.3, 2.0) - 160 * np.exp(-t / 0.045)) / 1200)
        y += _paneo(sierra(f, None, rng.random()) + (0.5 * sierra(f * 0.5, None, rng.random()) if k < 2 else 0), (0, -0.55, 0.55, -0.9, 0.9)[k])
    abre = 180 + 3400 * vel * (np.exp(-((x - 0.22) / 0.20) ** 2) + 0.28 * (1 - x))
    y = np.stack([filtro_movil(np.tanh(1.5 * y[:, i]), abre, 1.6, "lp") for i in (0, 1)], 1)
    casco = _modos(f0 * np.array([1.0, 2.76, 5.4, 8.9]) * rng.uniform(0.99, 1.01), [0.5, 0.35, 0.22, 0.1], [2.2, 3.4, 5.0, 8.0], n, rng)
    e = (1 - np.exp(-3.0 * t / 0.030)) * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.06))
    y = (y / (np.std(y) + 1e-9) + 0.5 * (casco / (np.std(casco) + 1e-9))[:, None] * 0.5) * e[:, None]
    return _salida(np.tanh(0.45 * y), vel, 0.03)


# ================================================================ sin nota: lo que hace cada jefe

@lru_cache(maxsize=16)
def nam(vel=0.9, variante=0):
    """¡Ñam!: una boca enorme que se cierra sobre algo y se lo traga."""
    rng = _rng("nam", variante)
    n, t = _t(0.62)
    f = rng.uniform(92, 112) * (1 + 0.55 * np.exp(-((t - 0.09) / 0.06) ** 2))
    s = sierra(f, None, 0.2) + 0.25 * rng.normal(0, 1, n) * np.exp(-t / 0.10)
    a, m = np.exp(-((t - 0.10) / 0.055) ** 2), np.clip((t - 0.15) / 0.03, 0, 1) * np.exp(-np.maximum(0, t - 0.18) / 0.05)
    boca = _canta(s, "i") * np.exp(-t / 0.03) + 1.5 * _canta(s, "a") * a + 0.8 * _canta(s, "m") * m
    boca = boca / (np.max(np.abs(boca)) + 1e-9)
    muerde = _granos(rng, n, np.sort(rng.uniform(0.145, 0.185, 5)), rng.uniform(0.5, 1, 5), (500.0, 2600.0), 80.0)
    tt = np.maximum(0, t - 0.32)
    traga = np.sin(2 * np.pi * np.cumsum(150 + 330 * np.clip(tt / 0.10, 0, 1) ** 2) / SR) * np.exp(-((t - 0.37) / 0.040) ** 2)
    golpe = np.sin(2 * np.pi * 58 * t) * np.where(t > 0.15, np.exp(-(t - 0.15) * 16), 0)
    return _salida(np.tanh(1.2 * (boca + 0.55 * muerde / (np.max(np.abs(muerde)) + 1e-9) + 0.7 * traga + 0.6 * golpe)), vel, 0.05)


@lru_cache(maxsize=32)
def rueda(dur, vel=0.85, variante=0):
    """Una bola enorme que rueda de una pared a otra: retumba a cada vuelta, cada vez más seguido, y lo que trae pegado cruje."""
    rng = _rng("rueda", round(dur, 3), variante)
    n, t = _t(dur)
    x = t / dur
    fase = np.cumsum((3.2 + 6.5 * x) / SR)
    vuelta = np.exp(-((fase % 1.0) / 0.22) ** 1.2)
    y = filtro(rng.normal(0, 1, n), [38, 170], "bandpass", 2) * (0.35 + 0.95 * vuelta)
    y = y / (np.max(np.abs(y)) + 1e-9)
    golpes = np.flatnonzero(np.diff(np.floor(fase)) > 0) / SR
    y = y + 0.32 * _granos(rng, n, np.concatenate([golpes + rng.uniform(0, 0.03, len(golpes)) for _ in range(3)]), rng.uniform(0.3, 1, 3 * len(golpes)), (260.0, 1700.0), 60.0)
    y = np.tanh(1.7 * y * (0.25 + 0.75 * x ** 1.2)) * np.minimum(1, (dur - t) / 0.02)
    lado = (1 if variante % 2 else -1) * (2 * x - 1) * 0.85
    return _salida(np.stack([y * np.sqrt((1 - lado) / 2), y * np.sqrt((1 + lado) / 2)], 1), vel, 0.02)


@lru_cache(maxsize=16)
def bostezo(dur, vel=0.85, variante=0):
    """Un bostezo enorme: la voz sube despacio con la boca cada vez más abierta y se deja caer."""
    rng = _rng("bostezo", round(dur, 3), variante)
    n, t = _t(dur)
    x = t / dur
    f = rng.uniform(78, 92) * 2 ** ((9 * np.sin(np.pi * np.clip(x * 1.05, 0, 1) ** 0.75) - 5 * np.clip((x - 0.7) / 0.3, 0, 1) + _lento(rng, t, 0.15, 0.10)) / 12)
    s = sierra(f, None, 0.1) + 0.6 * sierra(f * 1.004, None, 0.5) + 0.5 * rng.normal(0, 1, n) * (0.25 + 0.5 * x)
    a = np.sin(np.pi * np.clip(x, 0, 1)) ** 1.5
    y = _canta(s, "o") * (1 - a) + 1.3 * _canta(s, "a") * a
    e = np.clip(x / 0.25, 0, 1) ** 1.3 * np.clip((1 - x) / 0.22, 0, 1) ** 0.8
    y = y / (np.std(y) + 1e-9) * e
    return _salida(np.tanh(0.6 * y), vel, 0.05)


@lru_cache(maxsize=16)
def ronquido(dur, vel=0.8, variante=0):
    """Un ronquido: el aire entra a tirones por la garganta floja y sale con un silbidito."""
    rng = _rng("ronquido", round(dur, 3), variante)
    n, t = _t(dur)
    x = t / dur
    entra = np.clip(x / 0.10, 0, 1) * np.clip((0.56 - x) / 0.06, 0, 1)
    tiron = np.clip(np.sin(2 * np.pi * np.cumsum(27 + 10 * x + _lento(rng, t, 0.05, 2.5)) / SR), 0, 1) ** 1.6
    s = rng.normal(0, 1, n) * tiron + 0.7 * sierra(58 + 14 * x, None, 0.3) * tiron
    y = (_resuena(s, 230, 70) + 0.8 * _resuena(s, 520, 90) + 0.35 * _resuena(s, 1500, 260)) * entra
    y = y / (np.max(np.abs(y)) + 1e-9)
    sale = np.clip((x - 0.62) / 0.05, 0, 1) * np.clip((1 - x) / 0.20, 0, 1)
    silba = np.sin(2 * np.pi * np.cumsum(1050 - 330 * np.clip((x - 0.62) / 0.38, 0, 1)) / SR) + 0.6 * _ruido(rng, n, [900, 2600])
    return _salida(np.tanh(1.5 * y) + 0.16 * silba * sale, vel, 0.04)


@lru_cache(maxsize=16)
def beso(vel=0.85, variante=0):
    """Un beso: los labios que aspiran, se despegan y suenan."""
    rng = _rng("beso", variante)
    n, t = _t(0.24)
    aspira = filtro_movil(rng.normal(0, 1, n), 1100 + 2600 * np.clip(t / 0.085, 0, 1) ** 2, 5.0, "bp") * np.clip(t / 0.02, 0, 1) * (t < 0.088)
    tt = np.maximum(0, t - 0.088)
    despega = np.where(t >= 0.088, np.sin(2 * np.pi * np.cumsum(620 + 1500 * np.exp(-tt / 0.010)) / SR) * np.exp(-tt / 0.016), 0)
    labio = _granos(rng, n, [0.086, 0.090, 0.097], [1.0, 0.7, 0.4], (900.0, 3800.0), 150.0)
    return _salida(0.35 * aspira / (np.max(np.abs(aspira)) + 1e-9) + despega + 0.6 * labio, vel, 0.02)


@lru_cache(maxsize=16)
def grieta(vel=0.9, variante=0):
    """Una piedra enorme que se raja: el chasquido corre por dentro, se abre y caen esquirlas."""
    rng = _rng("grieta", variante)
    n, t = _t(1.35)
    corre = np.sort(np.concatenate([0.16 * rng.random(16) ** 0.6, rng.uniform(0.17, 0.85, 22) ** 1.0]))
    y = _granos(rng, n, corre, np.where(corre < 0.17, rng.uniform(0.6, 1, len(corre)), rng.uniform(0.08, 0.35, len(corre)) * np.exp(-2.2 * corre)), (420.0, 5200.0), 95.0, 4)
    y = y / (np.max(np.abs(y)) + 1e-9)
    tt = np.maximum(0, t - 0.16)
    abre = np.where(t >= 0.16, np.exp(-tt * 9), 0)
    cuerpo = _modos(np.array([61.0, 97.0, 171.0, 263.0, 402.0]) * rng.uniform(0.95, 1.05), [1.0, 0.8, 0.55, 0.4, 0.25], [7, 9, 13, 18, 24], n, rng)
    rompe = _ruido(rng, n, [300, 7000]) * abre
    y = y + 0.75 * np.roll(cuerpo, int(0.16 * SR)) * (t >= 0.16) + 0.55 * rompe / (np.max(np.abs(rompe)) + 1e-9)
    return _salida(np.tanh(1.3 * y), vel, 0.10)


@lru_cache(maxsize=16)
def cristal(vel=0.85, variante=0):
    """Un cristal que crece o que se quiebra: agujas de vidrio, muy agudas, que caen una detrás de otra."""
    rng = _rng("cristal", variante)
    n, _ = _t(0.75)
    y = np.zeros(n)
    for k in range(7):
        i = int((0.0 if k == 0 else rng.uniform(0.01, 0.30)) * SR)
        f = float(rng.uniform(1900, 4600))
        x = _modos(f * np.array([1.0, 2.32, 3.9]), [1.0, 0.5, 0.25], [15, 22, 34], n - i, rng) * (1.0 if k == 0 else rng.uniform(0.2, 0.7))
        y[i:] += x
    y = y / (np.max(np.abs(y)) + 1e-9) + 0.4 * _granos(rng, n, [0.0, 0.004, 0.011], [1.0, 0.7, 0.5], (2500.0, 9000.0), 220.0)
    return _salida(y, vel, 0.06)


@lru_cache(maxsize=8)
def radar(vel=0.8, variante=0):
    """El eco de un sónar que busca: un golpe de tono puro y tres respuestas cada vez más lejanas."""
    rng = _rng("radar", variante)
    n, t = _t(1.5)
    f, y = (1244.5, 1108.7, 1318.5)[variante % 3], np.zeros((n, 2))
    for k, (s, g, pan) in enumerate(((0.0, 1.0, 0.0), (0.27, 0.42, 0.7), (0.54, 0.24, -0.7), (0.81, 0.13, 0.4))):
        tt = np.maximum(0, t - s)
        z = np.sin(2 * np.pi * f * (1 - 0.004 * k) * tt) * np.exp(-tt * 7.5) * (t >= s) * np.minimum(1, tt / 0.004)
        y += _paneo(filtro(z, 6000.0 / (1 + k)) * g, pan)
    return _salida(y + 0.004 * rng.normal(0, 1, (n, 2)) * np.exp(-3 * t)[:, None], vel, 0.05)


@lru_cache(maxsize=16)
def zumbido_dron(dur, vel=0.8, variante=0):
    """Un dron que pasa por encima: viene, cruza y se va, con el tono que se cae al pasar."""
    rng = _rng("zumbido_dron", round(dur, 3), variante)
    n, t = _t(dur)
    x = 2 * t / dur - 1
    cerca = 1 / (1 + (2.6 * x) ** 2)
    f = rng.uniform(118, 150) * (1 - 0.13 * np.tanh(4 * x))
    y = sum(sierra(f * k, None, rng.random()) * a for k, a in ((1.0, 1.0), (1.012, 0.8), (2.01, 0.5), (3.02, 0.3)))
    y = filtro_movil(y, 500 + 3200 * cerca, 1.3, "bp") * (0.75 + 0.25 * np.sin(2 * np.pi * 38 * t)) * cerca
    lado = np.clip((1 if variante % 2 else -1) * 1.1 * x, -0.95, 0.95)
    return _salida(np.stack([y * np.sqrt((1 - lado) / 2), y * np.sqrt((1 + lado) / 2)], 1), vel, 0.05)


@lru_cache(maxsize=16)
def risita(vel=0.8, variante=0):
    """Una risita entre dientes, que baja: ji, ji, ji, ji."""
    rng = _rng("risita", variante)
    n, t = _t(0.85)
    y = np.zeros(n)
    f0 = rng.uniform(300, 390)
    for k in range(int(rng.integers(4, 6))):
        i, m = int((0.02 + 0.135 * k) * SR), int(0.10 * SR)
        tt = np.arange(m) / SR
        s = sierra(f0 * 0.93 ** k * (1 + 0.10 * np.exp(-tt / 0.02)), None, 0.1) * np.clip((tt - 0.018) / 0.01, 0, 1) + 0.7 * rng.normal(0, 1, m) * np.exp(-tt / 0.018)
        z = _canta(s, "i") * np.exp(-tt / 0.045)
        k2 = min(m, n - i)
        y[i:i + k2] += (z / (np.max(np.abs(z)) + 1e-9) * (1 - 0.10 * k))[:k2]
    return _salida(y, vel, 0.04)


@lru_cache(maxsize=16)
def susto(vel=0.95, variante=0):
    """Un sobresalto: todas las cuerdas a la vez en notas pegadas, y el aire que se queda en la garganta."""
    rng = _rng("susto", variante)
    n, t = _t(0.85)
    y = np.zeros((n, 2))
    for k in range(10):
        f = float(hz(74 + k * 1.0 + rng.uniform(-0.3, 0.3))) * (1 + 0.02 * np.exp(-t / 0.03))
        y += _paneo(sierra(f, None, rng.random()), float(rng.uniform(-0.8, 0.8)))
    y = filtro(y, 6200.0) * (np.minimum(1, t / 0.004) * np.exp(-t / 0.16))[:, None]
    aire = filtro_movil(rng.normal(0, 1, n), 700 + 1900 * np.clip(t / 0.18, 0, 1), 2.0, "bp") * np.exp(-((t - 0.10) / 0.08) ** 2)
    golpe = np.sin(2 * np.pi * np.cumsum(48 + 60 * np.exp(-t / 0.02)) / SR) * np.exp(-t * 9)
    y = y / (np.max(np.abs(y)) + 1e-9) + (0.30 * aire / (np.max(np.abs(aire)) + 1e-9) + 0.7 * golpe)[:, None]
    return _salida(np.tanh(1.2 * y), vel, 0.08)


@lru_cache(maxsize=16)
def misil(dur, vel=0.9, variante=0):
    """Un misil que ya te encontró: el motor crece, el pitido de la marca se aprieta y termina justo al llegar."""
    rng = _rng("misil", round(dur, 3), variante)
    n, t = _t(dur)
    x = t / dur
    motor = filtro_movil(rng.normal(0, 1, n), 260 + 3400 * x ** 2.2, 1.6, "bp") * (0.15 + 0.85 * x ** 1.8)
    motor = motor / (np.max(np.abs(motor)) + 1e-9)
    fase = np.cumsum((5 + 19 * x ** 1.5) / SR)
    pita = np.sin(2 * np.pi * 1480 * t) * ((fase % 1.0) < 0.42) * (0.35 + 0.65 * x)
    pita = filtro(pita, [700, 5200], "bandpass")
    silba = np.sin(2 * np.pi * np.cumsum(420 + 900 * x ** 2) / SR) * x ** 2
    return _salida(np.tanh(1.4 * motor + 0.42 * pita + 0.35 * silba) * np.minimum(1, (dur - t) / 0.006), vel, 0.004)


INVENTARIO = {
    "jarana": ("Corazón", "emulación de una guitarra pequeña rasgueada", "una sola cuerda por voz"),
    "enjambre": ("Pulmones", "un enjambre que canta", "inventado"),
    "bandoneon": ("Intestino delgado", "emulación de un bandoneón", "suena igual abriendo que cerrando"),
    "nave": ("Pulmones", "sirena de una nave", "inventado"),
    "nam": ("Estómago", "una boca que muerde y traga", "inventado"),
    "rueda": ("Estómago", "una bola enorme que rueda", "inventado"),
    "bostezo": ("Arterias y venas", "emulación de un bostezo", "una sola garganta"),
    "ronquido": ("Arterias y venas", "emulación de un ronquido", "una sola garganta"),
    "beso": ("Bazo", "emulación de un beso", "inventado"),
    "grieta": ("Riñón", "piedra que se raja", "inventado"),
    "cristal": ("Riñón", "agujas de cristal", "inventado"),
    "radar": ("Pulmones", "un sónar", "inventado"),
    "zumbido_dron": ("Pulmones", "un dron que pasa", "inventado"),
    "risita": ("Ojo", "una risita", "inventado"),
    "susto": ("Amígdalas", "cuerdas que asustan", "inventado"),
    "misil": ("Pulmones", "un misil que se acerca", "inventado"),
}
