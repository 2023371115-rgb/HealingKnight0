"""
INSTRUMENTOS nuevos del sistema DIGESTIVO: los de la Boca, el Intestino delgado y el Intestino grueso.

Siguen las reglas de instrumentos_mundos.py: todo es síntesis (no hay ninguna muestra grabada), instrumento(midi, dur, vel) o
golpe(vel, variante), float32 con pico de 0.95 como mucho, el mismo volumen a vel = 1 y semillas fijas. Los que llevan el nombre
de un instrumento real son EMULACIONES; INVENTARIO, al final, dice qué imita cada uno y en qué se nota que no lo es.

Lo que comparten con el piloto (el Estómago) no está aquí: el ácido, la chatarra, la cadena, el tambor hueco, los tubos y la lámina
siguen en instrumentos_mundos.py. Aquí está lo que hace que cada mundo no se parezca a él:
  Boca              hueso, resortes y mecanismos: todo es seco y corto
  Intestino delgado madera, cañas, semillas y agua que lleva: todo rueda
  Intestino grueso  piedra, barro, piel grande y bronce: todo pesa y resuena
"""
from functools import lru_cache

import numpy as np

from generar_musica_adaptativa import SR, filtro, filtro_movil, hz, sierra
from instrumentos_mundos import TOPE, _armonicos, _burbuja, _lento, _modos, _movil_bucle, _onda, _paneo, _rng, _ruido, _salida, realce


def _t(segundos):
    n = max(64, int(segundos * SR))
    return n, np.arange(n) / SR


def _granos(rng, n, cuando, fuerza, banda, caida, por_grano=3):
    """Muchos golpecitos secos (dientes que castañetean, un trinquete, una cáscara que se quiebra): cada uno son unos pocos modos
    muy cortos dentro de esa banda."""
    y = np.zeros(n)
    m = int(0.030 * SR)
    t = np.arange(m) / SR
    for s, a in zip(cuando, fuerza):
        i = int(s * SR)
        if 0 <= i < n:
            f = np.exp(rng.uniform(np.log(banda[0]), np.log(banda[1]), por_grano))
            x = sum(np.sin(2 * np.pi * fk * t + rng.uniform(0, 6)) * np.exp(-t * rng.uniform(0.7, 1.4) * caida) for fk in f)
            k = min(m, n - i)
            y[i:i + k] += a * x[:k]
    return y


def _pega(lienzo, x, i, pan=0.0, g=1.0):
    """Suma x (mono) en un lienzo estéreo del largo del loop; lo que se pasa da la vuelta."""
    n, i = len(lienzo), int(i) % len(lienzo)
    y = _paneo(x, pan) * g
    while len(y):
        k = min(len(y), n - i)
        lienzo[i:i + k] += y[:k]
        y, i = y[k:], 0


# ================================================================ BOCA: hueso, resortes y mecanismos

@lru_cache(maxsize=512)
def diente(midi, vel=0.8, variante=0):
    """Xilófono de dientes: una pieza de esmalte golpeada (modos de barra afinada, 1 : 3 : 6) con el chasquido del hueso."""
    rng = _rng("diente", midi, variante)
    n, t = _t(0.8)
    f0 = float(hz(midi)) * (1 + 0.0010 * rng.uniform(-1, 1))
    r = np.array([1.0, 3.0, 6.12, 9.7]) * (1 + 0.002 * rng.uniform(-1, 1, 4))
    y = _modos(f0 * r, [1.0, 0.62 * vel, 0.38 * vel ** 1.3, 0.15 * vel ** 2], [6.5 + f0 / 150, 17 + f0 / 70, 38 + f0 / 45, 80.0], n, rng)
    y += 0.55 * vel * _modos(rng.uniform(0.96, 1.04, 4) * np.array([1180, 1960, 3150, 4700]), [0.4, 0.55, 0.5, 0.3], [210, 260, 320, 380], n, rng)
    y += _ruido(rng, n, [2500.0, 9000.0]) * np.exp(-t / 0.0016) * 0.8 * vel
    return _salida(y, vel)


@lru_cache(maxsize=64)
def colmillo(vel=0.8, variante=0, abajo=False):
    """Un colmillo contra otro: chasquido de hueso, como una castañuela. abajo: el de la mandíbula de abajo, más grave."""
    rng = _rng("colmillo", variante, abajo)
    n, t = _t(0.12)
    f = (960.0 if abajo else 1420.0) * rng.uniform(0.95, 1.05)
    y = _modos(f * np.array([1.0, 1.47, 2.09, 2.95, 4.1]), np.array([1.0, 0.8, 0.6, 0.4, 0.25]) * np.array([1, 1, vel, vel, vel]),
               [70, 95, 130, 190, 260], n, rng)
    y += _ruido(rng, n, [1800.0, 9000.0]) * np.exp(-t / 0.0014) * 1.3 * vel
    return _salida(y, vel)


@lru_cache(maxsize=64)
def quijada(vel=0.8, variante=0, dur=0.55):
    """Quijada: una mandíbula seca golpeada con la palma; las muelas sueltas castañetean un momento."""
    rng = _rng("quijada", variante, round(dur, 3))
    n, t = _t(dur)
    ritmo = rng.uniform(33, 41)
    k = np.arange(int(dur * ritmo))
    cuando = 0.006 + k / ritmo * (1 + 0.012 * k) + rng.normal(0, 0.0016, len(k))
    y = _granos(rng, n, cuando, np.exp(-cuando * 5.2) * rng.uniform(0.65, 1.0, len(k)), (1500, 4600), 330)
    y += 0.9 * _modos(rng.uniform(0.97, 1.03, 3) * np.array([410, 880, 1390]), [1.0, 0.6, 0.45], [34, 46, 62], n, rng)
    return _salida(y, vel)


@lru_cache(maxsize=64)
def porton(vel=0.95, variante=0, midi=33):
    """Un portón de madera que se cierra: golpe grave, corto y seco. Es el bombo de la fortaleza."""
    rng = _rng("porton", midi, variante)
    n, t = _t(0.32)
    f0 = float(hz(midi))
    f = f0 * (1 + 1.25 * np.exp(-t / 0.014) * vel)
    y = 1.15 * np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 15)
    y += _modos(rng.uniform(0.97, 1.03, 5) * np.array([132, 214, 318, 497, 830]), 0.42 * np.array([1, 0.8, 0.7, 0.45 * vel, 0.3 * vel]), [24, 31, 38, 47, 60], n, rng)
    y += _ruido(rng, n, 2600.0, "lowpass") * np.exp(-t / 0.0035) * 1.5 * vel
    return _salida(np.tanh(1.6 * y), vel)


@lru_cache(maxsize=32)
def muela(vel=0.95, variante=0):
    """Dos muelas que aplastan algo: un golpe de piedra enorme y lo que cruje en medio."""
    rng = _rng("muela", variante)
    n, t = _t(0.85)
    f = 43 + 62 * np.exp(-t / 0.028)
    y = 1.5 * np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 7.5)
    y += _modos(rng.uniform(0.96, 1.04, 7) * np.array([118, 187, 263, 391, 560, 790, 1130]), 0.5 * np.array([1, .9, .8, .7, .5, .4, .3]), [13, 17, 21, 26, 33, 42, 55], n, rng)
    cuando = np.sort(0.012 + 0.30 * rng.beta(1.0, 2.2, 46))
    y += 0.55 * _granos(rng, n, cuando, np.exp(-cuando * 8) * rng.uniform(0.3, 1.0, 46), (520, 3600), 260)
    y += _ruido(rng, n, [300.0, 2400.0]) * np.exp(-t / 0.03) * 1.1 * vel
    return _salida(np.tanh(1.3 * y), vel)


@lru_cache(maxsize=32)
def reja(vel=0.85, variante=0, dur=0.5):
    """Una reja de hierro que cae: choca, rebota dos o tres veces y se queda vibrando."""
    rng = _rng("reja", variante, round(dur, 3))
    n, t = _t(dur)
    f = np.exp(rng.uniform(np.log(310), np.log(6200), 26))
    a, d = rng.uniform(0.4, 1, 26) / (1 + f / (1700 + 3600 * vel)), rng.uniform(7, 22, 26) * (0.5 / dur) ** 0.7
    golpe = _modos(f, a, d, n, rng) + _ruido(rng, n, [900.0, 7500.0]) * np.exp(-t / 0.010) * 1.4 * vel
    y = golpe.copy()
    for s, g in ((0.052, 0.42), (0.088, 0.26), (0.112, 0.16)):
        i = int(s * rng.uniform(0.92, 1.08) * SR)
        y[i:] += g * golpe[:n - i]
    y += 1.3 * np.sin(2 * np.pi * (96 * t + 1.3 * (1 - np.exp(-t * 60)))) * np.exp(-t * 19)
    return _salida(np.tanh(0.8 * y), vel)


@lru_cache(maxsize=32)
def tic(vel=0.6, variante=0):
    """Un engranaje: cada diente de la rueda es un tic, a veces más agudo (el que engancha) y a veces más grave."""
    rng = _rng("tic", variante)
    n, t = _t(0.07)
    f = (2350.0, 3100.0, 1750.0)[variante % 3] * rng.uniform(0.98, 1.02)
    y = _modos(f * np.array([1.0, 1.62, 2.41]), [1.0, 0.55, 0.3], [120, 170, 240], n, rng)
    y += 0.5 * np.sin(2 * np.pi * 410 * t) * np.exp(-t * 90) + _ruido(rng, n, [2500.0, 9500.0]) * np.exp(-t / 0.0012) * 0.8
    return _salida(y, vel)


@lru_cache(maxsize=64)
def carraca(dur, vel=0.8, de=14.0, a=42.0, variante=0):
    """Una carraca: el trinquete que tensa una trampa, cada vez más deprisa (de -> a golpes por segundo)."""
    rng = _rng("carraca", round(dur, 3), variante)
    n, t = _t(dur + 0.08)
    fase = np.cumsum(np.interp(t, [0, dur], [de, a])) / SR
    cuando = np.interp(np.arange(1, int(np.interp(dur, t, fase))), fase, t)
    y = _granos(rng, n, cuando, (0.45 + 0.55 * cuando / dur) * rng.uniform(0.8, 1.0, len(cuando)), (780, 3400), 190)
    return _salida(y, vel)


@lru_cache(maxsize=32)
def resorte(vel=0.7, variante=0, midi=57):
    """Un resorte que salta: el tono tiembla cada vez menos y detrás se oyen las vueltas del alambre."""
    rng = _rng("resorte", variante, midi)
    n, t = _t(0.7)
    f0 = float(hz(midi)) * rng.uniform(0.97, 1.03)
    f = f0 * (1 + 0.34 * np.exp(-t * 5.5) * np.sin(2 * np.pi * (15.5 - 5 * t) * t))
    fase = 2 * np.pi * np.cumsum(f) / SR
    y = (np.sin(fase) + 0.5 * np.sin(2 * fase) + 0.35 * np.sin(3.02 * fase) + 0.2 * np.sin(5.1 * fase)) * np.exp(-t * 6)
    m = int(0.045 * SR)
    barrido = np.sin(2 * np.pi * np.cumsum(np.geomspace(4200, 420, m)) / SR) * np.hanning(m)
    for k in range(9):
        i = int((0.004 + 0.052 * k) * SR)
        y[i:i + m] += 0.7 * 0.70 ** k * barrido[:max(0, n - i)]
    return _salida(y, vel)


@lru_cache(maxsize=32)
def latigo(dur=0.5, vel=0.8, variante=0):
    """El hilo dental lanzado como gancho: un silbido de aire que sube y el chasquido al engancharse. Termina en el chasquido."""
    rng = _rng("latigo", round(dur, 3), variante)
    n, t = _t(dur)
    x = np.clip(t / dur, 0, 1)
    y = filtro_movil(rng.normal(0, 1, n), 350 * (5200 / 350) ** (x ** 1.6), 3.0, "bp") * x ** 2.4
    y = 1.2 * y / (np.max(np.abs(y)) + 1e-9)
    m = int(0.012 * SR)
    y[-m:] += _ruido(rng, m, [1500.0, 9000.0]) * np.exp(-np.arange(m) / SR / 0.003) * 0.9
    return _salida(y, vel, 0.002)


@lru_cache(maxsize=1024)
def guimbarda(midi, dur, vel=0.8, de=2.0, a=1.0, variante=0):
    """Arpa de boca: una lengüeta de acero que vibra siempre en la misma nota; la boca, al moverse, hace resonar un armónico u otro.
    de, a: por dónde va la boca al empezar y al terminar (0 = «u», 1 = «a», 2 = «i»)."""
    rng = _rng("guimbarda", midi, round(dur, 3), variante, de, a)
    total = dur + 0.12
    n, t = _t(total)
    tc = np.arange(0, total + 0.004, 0.004)
    x = np.clip(tc / max(dur, 0.08), 0, 1)
    boca = de + (a - de) * (1 - np.exp(-3.0 * x)) / (1 - np.exp(-3.0))
    f1, f2 = np.interp(boca, [0, 1, 2], [330, 740, 360]), np.interp(boca, [0, 1, 2], [780, 1290, 2250])
    env = (1 - np.exp(-tc / 0.0015)) * np.where(tc < dur, 1.0, np.exp(-np.maximum(0, tc - dur) / 0.03))
    f0 = float(hz(midi))
    tabla = []
    for h in range(1, min(int(6500 / f0), 70) + 1):
        fh = h * f0
        resuena = 0.10 + 1.0 / (1 + ((fh - f1) / (60 + 0.06 * f1)) ** 2) + 0.95 / (1 + ((fh - f2) / (85 + 0.05 * f2)) ** 2)
        resuena *= 0.35 if h % 5 == 0 else 1.0      # el armónico 5 es una tercera mayor: casi callado, no choca con los acordes menores
        tabla.append(env * resuena / h ** 0.30 * np.exp(-tc * (1.6 + fh / 1500)) * (1 + _lento(rng, tc, 0.05, 0.06)))
    y = _armonicos(np.full(n, f0) * 2 ** (6 * np.exp(-t / 0.03) / 1200), tabla, tc)
    y += np.std(y) * _ruido(rng, n, [2500.0, 8000.0]) * np.exp(-t / 0.002) * 3.0 * vel
    return _salida(y, vel)


@lru_cache(maxsize=1024)
def clavecin(midi, dur, vel=0.8, variante=0, cuatro=0.42):
    """Clavecín: una púa puntea la cuerda junto al puente (fundamental flojo, muchos armónicos). cuatro: el segundo juego de cuerdas,
    una octava arriba. Al soltar la tecla se apaga de golpe y se oye caer la madera."""
    rng = _rng("clavecin", midi, round(dur, 3), variante)
    n, t = _t(dur + 0.12)
    y = np.zeros(n)
    for octava, g in ((0, 1.0), (12, cuatro)):
        f0 = float(hz(midi + octava)) * 2 ** (rng.uniform(-1.6, 1.6) / 1200)
        for h in range(1, int(10500 / f0) + 1):
            fh = h * f0 * np.sqrt(1 + 2.4e-5 * h * h)
            a = abs(np.sin(np.pi * h * 0.115)) / h ** (0.95 - 0.2 * vel) / np.sqrt(1 + (fh / 5200) ** 4) * (0.7 if h == 1 else 1.0)
            d = 1.0 + 0.95 * (fh / 1000) ** 0.9
            m = min(n, int(9.0 / d * SR) + 1)
            y[:m] += g * a * np.exp(-d * t[:m]) * np.sin(2 * np.pi * fh * t[:m] + rng.uniform(-0.5, 0.5))
    y *= np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.022))
    y /= np.max(np.abs(y)) + 1e-9
    y += _ruido(rng, n, [2200.0, 9000.0]) * np.exp(-t / 0.0015) * 0.20 * vel
    i = min(n - 8, int(dur * SR))
    y[i:] += _ruido(rng, n - i, [500.0, 2600.0]) * np.exp(-t[:n - i] / 0.006) * 0.05
    return _salida(y, vel)


@lru_cache(maxsize=768)
def organillo(midi, dur, vel=0.7, variante=0):
    """Órgano pequeño de tubos de madera: algo nasal, con el soplido de cada tubo al abrirse. Corto suena a feria; largo, a capilla."""
    rng = _rng("organillo", midi, round(dur, 3), variante)
    n, t = _t(dur + 0.10)
    f0 = float(hz(midi)) * 2 ** (rng.uniform(-3, 3) / 1200)
    f = f0 * 2 ** (_lento(rng, t, 0.2, 1.2) / 1200)
    tc = np.arange(0, dur + 0.104, 0.004)
    e = (1 - np.exp(-(tc / 0.012) ** 1.4)) * np.where(tc < dur, 1.0, np.exp(-np.maximum(0, tc - dur) / 0.028))
    tabla = [e * a / (1 + (h * f0 / 4200) ** 4) * (1 - 0.25 * np.exp(-tc / (0.02 + 0.01 * h)))
             for h, a in enumerate((1.0, 0.30, 0.46, 0.10, 0.17, 0.06, 0.08), 1)]
    y = _armonicos(f, tabla, tc)
    y += _ruido(rng, n, [min(2.2 * f0, 6000.0), min(6.5 * f0, 11000.0)]) * (0.55 * vel * np.exp(-t / 0.018) + 0.012) * np.interp(t, tc, e + 0.02)
    return _salida(y, vel)


@lru_cache(maxsize=768)
def pizzicato(midi, vel=0.75, variante=0):
    """Cuerdas pellizcadas: tres músicos, casi a la vez. Paso de puntillas."""
    rng = _rng("pizzicato", midi, variante)
    n, t = _t(0.7)
    y = np.zeros((n, 2))
    for k in range(3):
        f0 = float(hz(midi)) * 2 ** (rng.uniform(-5, 5) / 1200)
        x = np.zeros(n)
        for h in range(1, int(min(7000.0, TOPE) / f0) + 1):
            fh = h * f0 * np.sqrt(1 + 6e-5 * h * h)
            cuerpo = 1 + 0.9 / (1 + ((fh - 285) / 60) ** 2) + 0.7 / (1 + ((fh - 480) / 90) ** 2)
            a = abs(np.sin(np.pi * h * 0.29)) / h ** (1.55 - 0.4 * vel) / np.sqrt(1 + (fh / 2700) ** 4) * cuerpo
            d = 6.0 + f0 / 160 + 4.2 * (fh / 1000)
            m = min(n, int(9.0 / d * SR) + 1)
            x[:m] += a * np.exp(-d * t[:m]) * np.sin(2 * np.pi * fh * t[:m] + rng.uniform(-0.5, 0.5))
        x += np.max(np.abs(x)) * _ruido(rng, n, [700.0, 3800.0]) * np.exp(-t / 0.0028) * 0.35 * vel
        i = 0 if k == 0 else int(rng.uniform(0.002, 0.009) * SR)
        y[i:] += _paneo(x[:n - i], (0.0, -0.5, 0.5)[k]) * (1.0 if k == 0 else 0.6)
    return _salida(y, vel)


@lru_cache(maxsize=512)
def cuerda_tensa(midi, dur, vel=0.85, variante=0):
    """El hilo tensado y punteado como un contrabajo de goma: el tono entra alto y cae a la nota, y la cuerda golpea la madera."""
    rng = _rng("tensa", midi, round(dur, 3), variante)
    n, t = _t(dur + 0.09)
    f0 = float(hz(midi))
    fase = 2 * np.pi * np.cumsum(f0 * 2 ** ((75 * vel * np.exp(-t / 0.028) + 5 * np.sin(2 * np.pi * 5 * t) * np.exp(-t * 2)) / 1200)) / SR
    y = np.zeros(n)
    for h in range(1, int(3600 / f0) + 1):
        fh = h * f0
        a = abs(np.sin(np.pi * h * 0.19)) / h ** (1.05 - 0.25 * vel) / np.sqrt(1 + (fh / 1500) ** 4) * (1.7 if h == 1 else 1.0)
        d = 2.2 + 5.5 * (fh / 1000) ** 0.8
        y += a * np.exp(-d * t) * np.sin(h * fase + rng.uniform(-0.4, 0.4))
    y *= np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.020))
    y /= np.max(np.abs(y)) + 1e-9
    y += 0.55 * vel * _modos([720, 1330, 2400], [1.0, 0.7, 0.4], [110, 150, 210], n, rng) + _ruido(rng, n, [900.0, 5500.0]) * np.exp(-t / 0.002) * 0.35 * vel
    return _salida(np.tanh(1.5 * y), vel)


@lru_cache(maxsize=2)
def fortaleza(n, semilla, rafagas):
    """El aire de la fortaleza, del largo del loop: corrientes que silban entre los colmillos (cada hueco en su altura) y la piedra
    vacía detrás."""
    rng = _rng("fortaleza", semilla, n)
    y = np.zeros((n, 2))
    for f, pan, fase in ((560.0, -0.7, 0.0), (840.0, 0.6, 2.1), (1130.0, 0.1, 4.0)):
        o = _onda(n, rafagas, fase) * (0.5 + 0.5 * _onda(n, 5, fase))
        x = _movil_bucle(rng.normal(0, 1, n), f * (0.92 + 0.16 * o), 16.0)
        y += _paneo(x / (np.std(x) + 1e-9) * o ** 1.6, pan) * (560.0 / f) ** 0.5
    fondo = np.stack([_movil_bucle(rng.normal(0, 1, n), np.full(n, 210.0), 0.8, "lp") for _ in range(2)], 1)
    y = y + 0.10 * fondo / (np.std(fondo) + 1e-9)
    return (0.12 * y / (np.sqrt(np.mean(y ** 2)) + 1e-9)).astype(np.float32)


# ================================================================ INTESTINO DELGADO: madera, cañas, semillas y agua

@lru_cache(maxsize=768)
def marimba(midi, vel=0.75, variante=0):
    """Marimba: lámina de palosanto con su tubo (modos 1 : 4 : 9.2) y una baqueta blanda. Redonda, y más larga cuanto más grave."""
    rng = _rng("marimba", midi, variante)
    f0 = float(hz(midi)) * (1 + 0.0008 * rng.uniform(-1, 1))
    d1 = 2.0 + f0 / 150
    n, t = _t(min(1.9, 7.0 / d1))
    y = _modos(f0 * np.array([1.0, 3.96, 9.2]), [1.0, 0.36 * vel ** 1.2, 0.15 * vel ** 1.6], [d1, 9 + f0 / 55, 34.0], n, rng)
    y *= 1 - 0.35 * np.exp(-t / 0.006)
    y += _ruido(rng, n, 1500.0, "lowpass") * np.exp(-t / 0.0045) * 0.35 * vel + _ruido(rng, n, [1500.0, 6000.0]) * np.exp(-t / 0.0022) * 0.55 * vel
    return _salida(y, vel, 0.02)


@lru_cache(maxsize=768)
def kalimba(midi, vel=0.7, variante=0):
    """Kalimba: una lengüeta de metal sobre una caja de madera; el pulgar que la suelta y un zumbido de anillas muy leve."""
    rng = _rng("kalimba", midi, variante)
    f0 = float(hz(midi)) * (1 + 0.0010 * rng.uniform(-1, 1))
    n, t = _t(1.3)
    y = _modos(f0 * np.array([1.0, 1.0025, 2.0, 5.42, 6.85]), [1.0, 0.35, 0.07, 0.44 * vel, 0.22 * vel], [3.4 + f0 / 420, 4.0 + f0 / 420, 7.0, 24.0, 33.0], n, rng)
    y += 0.10 * vel * np.sin(2 * np.pi * f0 * t) ** 9 * np.exp(-t * 9) * filtro(rng.normal(0, 1, n), [2500.0, 6500.0], "bandpass") * 5
    y += 0.30 * _modos([205, 330], [1.0, 0.6], [60, 80], n, rng) + _ruido(rng, n, [1200.0, 5000.0]) * np.exp(-t / 0.0025) * 0.35 * vel
    return _salida(y, vel, 0.02)


@lru_cache(maxsize=768)
def arpa(midi, dur, vel=0.7, variante=0):
    """Arpa: la yema del dedo pellizca la cuerda cerca del centro (ataque blando, pocos armónicos pares) y se deja sonar."""
    rng = _rng("arpa", midi, round(dur, 3), variante)
    f0 = float(hz(midi)) * 2 ** (rng.uniform(-1.5, 1.5) / 1200)
    n, t = _t(min(2.6, dur + 0.45))
    y = np.zeros(n)
    for h in range(1, int(8000 / f0) + 1):
        fh = h * f0 * np.sqrt(1 + 3e-5 * h * h)
        a = abs(np.sin(np.pi * h * 0.41)) / h ** (1.55 - 0.5 * vel) / np.sqrt(1 + (fh / 4600) ** 4)
        d = 0.9 + f0 / 700 + 2.3 * (fh / 1000)
        m = min(n, int(9.0 / d * SR) + 1)
        y[:m] += a * np.exp(-d * t[:m]) * np.sin(2 * np.pi * fh * t[:m] + rng.uniform(-0.3, 0.3))
    y *= (1 - np.exp(-t / 0.0022)) * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.13))
    y += np.max(np.abs(y)) * _ruido(rng, n, [350.0, 2200.0]) * np.exp(-t / 0.004) * 0.10 * vel
    return _salida(y, vel, 0.02)


@lru_cache(maxsize=512)
def lengueta(midi, vel=0.7, variante=0):
    """Tambor de lengüetas de acero: metal, pero blando. Cada nota trae su octava y su quinta, y late despacio."""
    rng = _rng("lengueta", midi, variante)
    f0 = float(hz(midi)) * (1 + 0.0008 * rng.uniform(-1, 1))
    n, t = _t(2.4)
    y = _modos(f0 * np.array([1.0, 1.0021, 2.0, 2.004, 3.0, 5.2, 6.9]), [1.0, 0.45, 0.34, 0.2, 0.16 * vel, 0.10 * vel, 0.05 * vel],
               [1.7 + f0 / 500, 1.9 + f0 / 500, 2.8, 3.1, 4.2, 9.0, 13.0], n, rng)
    y *= 1 - 0.6 * np.exp(-t / 0.0035)
    y += _ruido(rng, n, [300.0, 2600.0]) * np.exp(-t / 0.004) * 0.35 * vel
    return _salida(y, vel, 0.03)


@lru_cache(maxsize=256)
def tronco(midi, vel=0.85, variante=0):
    """Tronco ahuecado golpeado con una maza: grave, de madera, con la nota justa para que se entienda."""
    rng = _rng("tronco", midi, variante)
    n, t = _t(0.5)
    f0 = float(hz(midi))
    f = f0 * (1 + 0.55 * np.exp(-t / 0.010) * vel)
    y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * (8 + f0 / 40))
    y += _modos(f0 * np.array([2.38, 3.75, 5.2]) * rng.uniform(0.985, 1.015, 3), [0.42, 0.26 * vel, 0.14 * vel], [19, 28, 40], n, rng)
    y += 0.5 * vel * _modos(rng.uniform(0.97, 1.03, 3) * np.array([540, 910, 1520]), [1.0, 0.7, 0.4], [70, 95, 130], n, rng)
    y += _ruido(rng, n, 3000.0, "lowpass") * np.exp(-t / 0.003) * 0.8 * vel
    return _salida(np.tanh(1.2 * y), vel)


@lru_cache(maxsize=128)
def corteza(vel=0.8, variante=0, tipo="abierto"):
    """Tambor de corteza tocado con la mano: «grave» (la palma en el centro), «abierto» (los dedos en el borde) o «seco» (tapado)."""
    rng = _rng("corteza", variante, tipo)
    f0, d, golpe = {"grave": (88.0, 12.0, 0.7), "abierto": (196.0, 13.0, 0.9), "seco": (330.0, 38.0, 1.8)}[tipo]
    n, t = _t(0.42 if tipo != "seco" else 0.16)
    f0 *= rng.uniform(0.985, 1.015)
    f = f0 * (1 + 0.22 * np.exp(-t / 0.016) * vel)
    y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * d)
    y += _modos(f0 * np.array([1.59, 2.14, 2.30, 2.92]), [0.55, 0.4, 0.3, 0.2 * vel], np.array([1.3, 1.6, 1.9, 2.5]) * d, n, rng)
    y += _ruido(rng, n, [500.0, 5200.0]) * np.exp(-t / (0.004 if tipo != "seco" else 0.011)) * golpe * vel
    return _salida(y, vel)


@lru_cache(maxsize=64)
def semillas(vel=0.55, variante=0, dur=0.11):
    """Sonajero de semillas: no es un golpe, es un puñado que llega: entra, se amontona y para."""
    rng = _rng("semillas", variante, round(dur, 3))
    n, t = _t(dur + 0.03)
    cuando = np.clip(rng.normal(0.42 * dur, 0.20 * dur, 60), 0, dur)
    y = _granos(rng, n, cuando, rng.uniform(0.2, 1.0, 60), (3400, 9800), 420, 2)
    y += _ruido(rng, n, [3800.0, 11000.0]) * np.exp(-((t - 0.42 * dur) / (0.26 * dur)) ** 2) * 0.9
    return _salida(y, vel, 0.01)


@lru_cache(maxsize=32)
def palo(vel=0.7, variante=0, midi=93):
    """Dos palos de madera dura que se golpean."""
    rng = _rng("palo", variante, midi)
    n, t = _t(0.16)
    f0 = float(hz(midi)) * rng.uniform(0.995, 1.005)
    y = _modos(f0 * np.array([1.0, 2.71, 4.9]), [1.0, 0.35 * vel, 0.15 * vel], [38, 90, 160], n, rng)
    y += _ruido(rng, n, [1500.0, 7500.0]) * np.exp(-t / 0.0014) * 0.8 * vel
    return _salida(y, vel)


@lru_cache(maxsize=64)
def cascabel(dur, vel=0.7, variante=0, de=26.0, a=46.0):
    """El cascabel de la serpiente: sacudidas secas que se aprietan (de -> a por segundo) hasta volverse un zumbido."""
    rng = _rng("cascabel", round(dur, 3), variante)
    n, t = _t(dur + 0.05)
    x = np.clip(t / dur, 0, 1)
    fase = np.cumsum(de + (a - de) * np.sqrt(x)) / SR
    pulsos = np.clip(np.sin(2 * np.pi * fase), 0, 1) ** 2.2
    y = _ruido(rng, n, [3600.0, 10500.0]) * pulsos + 0.4 * _ruido(rng, n, [1700.0, 2900.0]) * pulsos
    return _salida(y * np.minimum(1, x / 0.25) ** 1.2 * np.minimum(1, (1.02 - x) / 0.12), vel, 0.01)


@lru_cache(maxsize=32)
def remo(vel=0.6, variante=0):
    """Una palada: el remo entra en el agua, empuja y deja burbujas."""
    rng = _rng("remo", variante)
    n, t = _t(0.85)
    y = filtro_movil(rng.normal(0, 1, n), 2600 * np.exp(-t / 0.16) + 420, 1.3, "bp") * (1 - np.exp(-t / 0.012)) * np.exp(-t * 5.5)
    y = y / (np.max(np.abs(y)) + 1e-9)
    y += 0.5 * np.sin(2 * np.pi * (92 * t + 2.0 * (1 - np.exp(-t * 18)))) * np.exp(-t * 11)
    for s in np.sort(0.10 + 0.5 * rng.beta(1.1, 1.9, 9)):
        b = _burbuja(float(np.exp(rng.uniform(np.log(260), np.log(900)))), 0.5, 0.3, rng)
        i = int(s * SR)
        k = min(len(b), n - i)
        y[i:i + k] += 0.28 * b[:k]
    return _salida(y, vel, 0.03)


@lru_cache(maxsize=32)
def cruje(vel=0.5, variante=0, dur=0.7):
    """La madera de la balsa que se queja: se pega y se suelta muchas veces por segundo, cada vez a otra velocidad."""
    rng = _rng("cruje", variante, round(dur, 3))
    n, t = _t(dur)
    x = t / dur
    ritmo = rng.uniform(45, 70) * (1 + rng.uniform(0.3, 0.9) * np.sin(np.pi * x * rng.uniform(0.7, 1.3)))
    fase = np.cumsum(ritmo) / SR
    cuando = np.interp(np.arange(1, int(fase[-1])), fase, t)
    y = _granos(rng, n, cuando + rng.normal(0, 0.0008, len(cuando)), np.sin(np.pi * np.clip(cuando / dur, 0, 1)) ** 0.7 * rng.uniform(0.5, 1, len(cuando)), (330, 1500), 150)
    return _salida(y, vel, 0.03)


@lru_cache(maxsize=64)
def pajaro(vel=0.4, variante=0):
    """Un pájaro que no existe: dos a cuatro silbidos que resbalan, cada especie con su dibujo."""
    rng = _rng("pajaro", variante)
    n, t = _t(1.1)
    y = np.zeros(n)
    base, s = rng.uniform(1500, 2700), 0.02
    for k in range(int(rng.integers(2, 5))):
        dura = rng.uniform(0.07, 0.24)
        m = int(dura * SR)
        z = np.linspace(0, 1, m)
        f = base * 2 ** (rng.choice([-5, -2, 0, 3, 5, 7]) / 12) * (1 + rng.uniform(-0.18, 0.22) * z + 0.025 * np.sin(2 * np.pi * rng.uniform(18, 34) * z * dura))
        i = int(s * SR)
        q = min(m, n - i)
        y[i:i + q] += (np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * z) ** 0.8)[:q] * rng.uniform(0.6, 1)
        s += dura + rng.uniform(0.02, 0.09)
    return _salida(y, vel, 0.02)


@lru_cache(maxsize=2)
def bosque(n, semilla, rafagas):
    """El bosque de noche, del largo del loop: hojas que se mueven con 'rafagas' de viento, grillos que cantan por turnos y se callan
    cuando sopla fuerte."""
    rng = _rng("bosque", semilla, n)
    viento = 0.35 + 0.65 * _onda(n, rafagas, 0.3) * (0.6 + 0.4 * _onda(n, 3, 1.1))
    hojas = np.stack([_movil_bucle(rng.normal(0, 1, n), 900 + 2600 * viento, 0.9) for _ in range(2)], 1) * (0.10 + 0.30 * viento[:, None] ** 2)
    y = hojas * 0.7
    m = int(0.021 * SR)
    grano = np.hanning(m) * 1.0
    t = np.arange(m) / SR
    for g in range(5):      # cinco grillos, cada uno en su sitio y con su nota
        f, pan, cada = rng.uniform(3900, 5300), rng.uniform(-0.9, 0.9), rng.uniform(0.62, 0.98)
        x = np.sin(2 * np.pi * f * t) * grano
        s = rng.uniform(0, cada)
        while s < n / SR - 0.2:
            v = viento[int(s * SR)]
            if v < 0.62 and rng.uniform() < 0.8:
                for k in range(3):
                    _pega(y, x, (s + 0.036 * k) * SR, pan, 0.085 * (0.62 - v) / 0.3)
            s += cada * rng.uniform(0.96, 1.04)
    return (y / (np.sqrt(np.mean(y ** 2)) + 1e-9) * 0.12).astype(np.float32)


@lru_cache(maxsize=512)
def pad_hojas(midi, dur, vel=0.6, variante=0):
    """Colchón de cañas sopladas muy flojo: cada voz es media nota y media respiración."""
    rng = _rng("pad_hojas", midi, round(dur, 3), variante)
    n, t = _t(dur + 0.5)
    f0 = float(hz(midi))
    e = np.minimum(1, t / min(0.35, 0.4 * dur)) ** 1.3 * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.16))
    lados = []
    for lado in range(2):
        f = f0 * 2 ** ((rng.uniform(-5, 5) + _lento(rng, t, 0.45, 4.0)) / 1200)
        fase = 2 * np.pi * np.cumsum(f) / SR
        y = np.sin(fase) + 0.22 * np.sin(2 * fase + 1) + 0.16 * np.sin(3 * fase + 2) + 0.05 * np.sin(5 * fase)
        aire = _ruido(rng, n, [max(120.0, 0.94 * f0), 1.06 * f0], orden=1) * 1.6 + _ruido(rng, n, [2.6 * f0, min(3.6 * f0, 9000.0)]) * 0.35
        lados.append((y * (0.85 + 0.15 * _lento(rng, t, 0.6, 0.7)) + aire) * e)
    return _salida(np.stack(lados, 1), vel, 0.03)


@lru_cache(maxsize=32)
def remolino(dur, vel=0.8, variante=0):
    """El río que se acelera: agua que gira cada vez más deprisa alrededor de la cabeza y sube. Termina en lo más alto."""
    rng = _rng("remolino", round(dur, 3), variante)
    n, t = _t(dur)
    x = t / dur
    giro = 2 * np.pi * np.cumsum(1.2 + 5.5 * x ** 1.5) / SR
    agua = filtro_movil(rng.normal(0, 1, n), 260 * (2600 / 260) ** x * (1 + 0.25 * np.sin(giro)), 1.8, "bp")
    y = agua / (np.std(agua) + 1e-9) * x ** 1.9
    for s in np.sort(dur * rng.beta(2.2, 1.0, int(26 * dur))):
        b = _burbuja(float(np.exp(rng.uniform(np.log(300), np.log(1100))) * (1 + 0.8 * s / dur)), 0.5, 0.25, rng)
        i = int(s * SR)
        k = min(len(b), n - i)
        y[i:i + k] += 1.6 * s / dur * b[:k]
    lado = 0.75 * np.sin(giro + variante)
    return _salida(np.stack([y * np.sqrt((1 - lado) / 2), y * np.sqrt((1 + lado) / 2)], 1), vel, 0.006)


@lru_cache(maxsize=16)
def zambullida(vel=0.9, variante=0):
    """Algo enorme que se hunde: el golpe contra el agua, la columna que levanta y las gotas que vuelven a caer."""
    rng = _rng("zambullida", variante)
    n, t = _t(1.9)
    y = 1.5 * np.sin(2 * np.pi * np.cumsum(46 + 58 * np.exp(-t / 0.05)) / SR) * np.exp(-t * 6)
    agua = filtro_movil(rng.normal(0, 1, n), 5200 * np.exp(-t / 0.22) + 480, 0.9, "bp")
    y += 1.2 * agua / (np.max(np.abs(agua)) + 1e-9) * (1 - np.exp(-t / 0.006)) * np.exp(-t * 3.4)
    for s in 0.25 + 1.4 * rng.beta(1.2, 2.0, 34):
        b = _burbuja(float(np.exp(rng.uniform(np.log(420), np.log(2300)))), 0.5, 0.3, rng)
        i = int(s * SR)
        k = min(len(b), n - i)
        y[i:i + k] += 0.35 * np.exp(-1.2 * s) * b[:k]
    return _salida(np.tanh(1.1 * y), vel, 0.1)


@lru_cache(maxsize=32)
def glissando(notas, dur, vel=0.7, sube=True):
    """Un dedo que recorre las cuerdas del arpa: 'notas' repartidas en 'dur' segundos, cada vez más juntas. Termina en la última."""
    orden = sorted(notas, reverse=not sube)
    cuando = dur * np.linspace(0, 1, len(orden)) ** 0.8
    n = int((dur + 0.02) * SR)
    y = np.zeros(n)
    for k, (s, midi) in enumerate(zip(cuando, orden)):
        x = arpa(midi, 0.5, round(0.45 + 0.4 * k / len(orden), 2), k % 2).astype(np.float64)
        i = int(s * SR)
        m = min(len(x), n - i)
        if m > 0:
            y[i:i + m] += x[:m]
    return _salida(y, vel, 0.02)


# ================================================================ INTESTINO GRUESO: piedra, barro, piel y bronce

@lru_cache(maxsize=512)
def piedra(midi, vel=0.75, variante=0):
    """Litófono: una estalactita afinada (modos de barra libre, 1 : 2.76 : 5.4). Canta poco y se apaga pronto."""
    rng = _rng("piedra", midi, variante)
    n, t = _t(0.9)
    f0 = float(hz(midi)) * (1 + 0.0012 * rng.uniform(-1, 1))
    y = _modos(f0 * np.array([1.0, 1.004, 2.757, 5.404, 8.93]), [1.0, 0.3, 0.42 * vel, 0.24 * vel, 0.10 * vel], [6.5 + f0 / 260, 7.5 + f0 / 260, 15 + f0 / 120, 30.0, 55.0], n, rng)
    y += 0.45 * vel * _modos(rng.uniform(0.96, 1.04, 3) * np.array([640, 1480, 2550]), [1.0, 0.8, 0.5], [150, 190, 260], n, rng)
    y += _ruido(rng, n, [1200.0, 6000.0]) * np.exp(-t / 0.002) * 0.6 * vel
    return _salida(y, vel)


@lru_cache(maxsize=64)
def roca(vel=0.85, variante=0):
    """Dos rocas que chocan: un crujido seco, el cuerpo grave de la más grande y la arenilla que cae. Hace de caja en la cueva."""
    rng = _rng("roca", variante)
    n, t = _t(0.5)
    y = _modos(rng.uniform(0.95, 1.05, 8) * np.array([148, 231, 352, 540, 815, 1240, 1870, 2650]), np.array([1.1, 0.9, 0.9, 0.8, 0.7, 0.55, 0.4, 0.3]) * np.array([1, 1, 1, 1, 1, vel, vel, vel]),
               [17, 21, 27, 36, 48, 64, 85, 110], n, rng)
    y += _ruido(rng, n, [600.0, 5200.0]) * np.exp(-t / 0.009) * 1.5 * vel
    cuando = np.sort(0.03 + 0.30 * rng.beta(1.0, 2.6, 26))
    y += 0.20 * _granos(rng, n, cuando, np.exp(-cuando * 9) * rng.uniform(0.3, 1, 26), (1100, 5200), 260)
    return _salida(np.tanh(0.9 * y), vel)


@lru_cache(maxsize=64)
def tambor_cueva(midi=29, vel=0.95, variante=0):
    """Un tambor enorme al fondo de una cueva: la piel, el aire que mueve y la bóveda que lo sostiene."""
    rng = _rng("cueva", midi, variante)
    n, t = _t(1.1)
    f0 = float(hz(midi))
    f = f0 * (1 + 0.75 * np.exp(-t / 0.026) * vel)
    y = 1.2 * np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 5.2)
    y += _modos(f0 * np.array([1.59, 2.14, 2.30, 2.65, 2.92, 3.6]) * rng.uniform(0.99, 1.01, 6), [0.55, 0.42, 0.3, 0.26, 0.2, 0.14], [8, 10, 12, 14, 17, 21], n, rng)
    y += 0.35 * vel * _modos(rng.uniform(0.95, 1.05, 4) * np.array([235, 372, 610, 980]), [1.0, 0.8, 0.5, 0.3], [18, 24, 33, 45], n, rng)
    y += _ruido(rng, n, 1100.0, "lowpass") * np.exp(-t / 0.012) * 1.1 * vel
    return _salida(np.tanh(1.3 * y), vel, 0.03)


@lru_cache(maxsize=32)
def gong(midi=38, vel=0.85, variante=0, dur=5.0):
    """Gong de bronce: el golpe es sordo y el brillo llega después, creciendo; dentro laten muchos parciales sin armonía."""
    rng = _rng("gong", midi, variante, round(dur, 2))
    n, t = _t(dur)
    f0 = float(hz(midi))
    r = np.concatenate([[1.0, 1.006, 1.51, 1.99, 2.43, 2.95], np.sort(rng.uniform(3.2, 26.0, 44))])
    f = f0 * r
    a = np.concatenate([[1.0, 0.7, 0.7, 0.8, 0.55, 0.5], rng.uniform(0.25, 0.7, 44) / (1 + f[6:] / (500 + 1500 * vel)) ** 1.2])
    d = 0.55 + 1.9 * (f / 1500) ** 0.8
    y = np.zeros(n)
    for fk, ak, dk in zip(f, a, d):
        if fk < TOPE:
            llega = 0.004 + 0.16 * min(1.0, fk / 1400)
            y += ak * (1 - np.exp(-t / llega)) * np.exp(-dk * t) * np.sin(2 * np.pi * fk * (t + 0.0009 * np.exp(-t / 0.5)) + rng.uniform(0, 6.28))
    y += 1.4 * _ruido(rng, n, 420.0, "lowpass") * np.exp(-t / 0.02)
    return _salida(y, vel, 0.4)


@lru_cache(maxsize=64)
def lodo(vel=0.7, variante=0):
    """Un pie que se hunde y sale del barro: el golpe blando, el hueco que se llena y el «glop» de la burbuja."""
    rng = _rng("lodo", variante)
    n, t = _t(0.42)
    sube = rng.uniform(0.75, 1.25)
    f = 78 + 230 * sube * np.clip((t - 0.055) / 0.13, 0, 1) ** 1.8
    glop = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-((t - 0.13) / 0.052) ** 2)
    y = np.sin(2 * np.pi * (70 * t + 1.6 * (1 - np.exp(-t * 40)))) * np.exp(-t * 17) + 0.95 * glop
    masa = filtro_movil(rng.normal(0, 1, n), 260 + 900 * np.clip((t - 0.03) / 0.17, 0, 1), 4.0, "bp")
    y += 0.55 * masa / (np.max(np.abs(masa)) + 1e-9) * (np.exp(-t / 0.03) + 0.8 * np.exp(-((t - 0.145) / 0.04) ** 2))
    return _salida(np.tanh(1.2 * y), vel, 0.02)


@lru_cache(maxsize=32)
def huevo(vel=0.8, variante=0):
    """Un cascarón que se parte: quiebres muy juntos y algo blando debajo. Hace de caja en los nidos."""
    rng = _rng("huevo", variante)
    n, t = _t(0.30)
    cuando = np.concatenate([[0.0], np.sort(0.003 + 0.075 * rng.beta(0.9, 2.0, 16))])
    y = _granos(rng, n, cuando, np.exp(-cuando * 22) * rng.uniform(0.5, 1, 17), (1250, 6400), 210, 4)
    y += 0.9 * _modos(rng.uniform(0.97, 1.03, 3) * np.array([172, 268, 455]), [1.0, 0.6, 0.4], [24, 33, 46], n, rng)
    y += _ruido(rng, n, [500.0, 3200.0]) * np.exp(-t / 0.028) * 0.55 * vel
    return _salida(y, vel)


@lru_cache(maxsize=32)
def cria(vel=0.4, variante=0):
    """Una cría que llama desde el nido: dos quejidos cortos y agudos."""
    rng = _rng("cria", variante)
    n, t = _t(0.30)
    y = np.zeros(n)
    s = 0.005
    for k in range(2):
        m = int(rng.uniform(0.05, 0.10) * SR)
        z = np.linspace(0, 1, m)
        f = rng.uniform(1350, 1950) * (1 + 0.45 * np.sin(np.pi * z ** 0.7)) * (1 + 0.03 * np.sin(2 * np.pi * 75 * z * m / SR))
        fase = 2 * np.pi * np.cumsum(f) / SR
        i = int(s * SR)
        q = min(m, n - i)
        y[i:i + q] += ((np.sin(fase) + 0.35 * np.sin(2 * fase) + 0.12 * np.sin(3 * fase)) * np.sin(np.pi * z) ** 0.7)[:q]
        s += m / SR + rng.uniform(0.015, 0.05)
    return _salida(y, vel, 0.01)


@lru_cache(maxsize=32)
def siseo(dur, vel=0.6, variante=0, sube=True):
    """El siseo de la serpiente: aire entre los colmillos, que tiembla un poco."""
    rng = _rng("siseo", round(dur, 3), variante, sube)
    n, t = _t(dur)
    x = np.clip(t / dur, 0, 1)
    e = x ** 1.8 * np.minimum(1, (1.001 - x) / 0.05) if sube else np.minimum(1, x / 0.12) * (1 - x) ** 1.3
    y = filtro_movil(rng.normal(0, 1, n), 4300 + 2700 * x, 2.2, "bp") + 0.35 * _ruido(rng, n, [2300.0, 3600.0])
    return _salida(y * e * (0.86 + 0.14 * np.sin(2 * np.pi * 27 * t)), vel, 0.01)


@lru_cache(maxsize=32)
def reptar(dur, vel=0.7, variante=0):
    """El cuerpo de la serpiente contra la roca: escamas que rascan a pulsos y una masa grave que se arrastra. Cruza de un lado a otro."""
    rng = _rng("reptar", round(dur, 3), variante)
    n, t = _t(dur)
    x = t / dur
    fase = np.cumsum(9 + 8 * np.sin(np.pi * x) + _lento(rng, t, 0.3, 1.2)) / SR
    pulso = 0.25 + 0.75 * np.clip(np.sin(2 * np.pi * fase), 0, 1) ** 1.5
    escamas = filtro_movil(rng.normal(0, 1, n), 1100 + 1500 * np.sin(np.pi * x), 1.6, "bp") * pulso
    masa = _ruido(rng, n, [70.0, 260.0]) * (0.6 + 0.4 * pulso)
    y = (escamas / (np.std(escamas) + 1e-9) * 0.55 + masa / (np.std(masa) + 1e-9)) * np.sin(np.pi * x) ** 1.2
    lado = np.linspace(-0.85, 0.85, n) * (1 if variante % 2 == 0 else -1)
    return _salida(np.stack([y * np.sqrt((1 - lado) / 2), y * np.sqrt((1 + lado) / 2)], 1), vel, 0.05)


@lru_cache(maxsize=64)
def gotera(vel=0.5, variante=0):
    """Una gota que cae en un charco de la cueva, sin nota clara."""
    rng = _rng("gotera", variante)
    n, t = _t(0.35)
    f0 = rng.uniform(720, 1500)
    f = f0 * (1 + 0.9 * np.clip((t - 0.012) / 0.03, 0, 1) ** 2)
    y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-np.maximum(0, t - 0.012) * 42) * (t > 0.010)
    y += _ruido(rng, n, [1500.0, 7000.0]) * np.exp(-t / 0.002) * 0.45
    return _salida(y, vel, 0.02)


@lru_cache(maxsize=512)
def trompa_barro(midi, dur, vel=0.8, variante=0, de=0.0, a=1.0, late=0.0):
    """Un tubo largo de barro soplado con los labios flojos (parecido a un didyeridú): un zumbido grave fijo y la boca que lo va
    cambiando de vocal (0 = «u», 1 = «o»/«a», 2 = «i»). late: pulsos de respiración por nota."""
    rng = _rng("trompa_barro", midi, round(dur, 3), variante, de, a, late)
    total = dur + 0.20
    n, t = _t(total)
    tc = np.arange(0, total + 0.005, 0.005)
    x = np.clip(tc / dur, 0, 1)
    boca = de + (a - de) * (0.5 - 0.5 * np.cos(np.pi * x))
    f1, f2 = np.interp(boca, [0, 1, 2], [260, 560, 330]), np.interp(boca, [0, 1, 2], [640, 1020, 1750])
    e = (1 - np.exp(-(tc / 0.035) ** 1.3)) * np.where(tc < dur, 1.0, np.exp(-np.maximum(0, tc - dur) / 0.06))
    if late:
        e = e * (0.58 + 0.42 * np.cos(2 * np.pi * late * x) ** 2)
    f0 = float(hz(midi))
    f = f0 * 2 ** ((_lento(rng, t, 0.18, 5.0) - 35 * np.exp(-t / 0.05)) / 1200)
    tabla = []
    for h in range(1, min(int(3800 / f0), 60) + 1):
        fh = h * f0
        resuena = 0.14 + 1.0 / (1 + ((fh - f1) / (70 + 0.08 * f1)) ** 2) + 0.7 / (1 + ((fh - f2) / (110 + 0.06 * f2)) ** 2)
        resuena *= 0.35 if h % 5 == 0 else 1.0      # como en la guimbarda: sin tercera mayor que choque
        tabla.append(e * resuena * (1.0 if h % 2 else 0.55) / h ** 0.55 * (2.2 if h == 1 else 1.0) * (1 + _lento(rng, tc, 0.09, 0.12)))
    y = _armonicos(f, tabla, tc)
    y += np.std(y) * _ruido(rng, n, [300.0, 1900.0]) * 0.22 * np.interp(t, tc, e)
    return _salida(np.tanh(1.2 * y / (np.max(np.abs(y)) + 1e-9)), vel, 0.03)


@lru_cache(maxsize=512)
def pad_caverna(midi, dur, vel=0.6, variante=0):
    """El aire de la cueva puesto en una nota: voces graves y oscuras que baten entre sí y se mecen despacio."""
    rng = _rng("pad_caverna", midi, round(dur, 3), variante)
    n, t = _t(dur + 0.7)
    f0 = float(hz(midi))
    e = np.minimum(1, t / min(0.5, 0.45 * dur)) * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.22))
    lados = []
    for lado in range(2):
        x = sum(sierra(f0 * 2 ** ((c + _lento(rng, t, 0.7, 5.0)) / 1200)) for c in rng.uniform(-9, 9, 2))
        y = filtro_movil(x, 330 + 260 * (0.5 + 0.5 * np.sin(2 * np.pi * rng.uniform(0.11, 0.24) * t + rng.uniform(0, 6))) + 0.6 * f0, 1.1)
        lados.append(y * (0.82 + 0.18 * np.sin(2 * np.pi * rng.uniform(0.3, 0.7) * t + rng.uniform(0, 6))) * e)
    return _salida(np.stack(lados, 1), vel, 0.05)


@lru_cache(maxsize=2)
def cueva(n, semilla, respiros):
    """La cueva, del largo del loop: aire que entra y sale de una galería ('respiros' veces) y un fondo que no se mueve."""
    rng = _rng("cueva", semilla, n)
    o = _onda(n, respiros)
    aire = np.stack([_movil_bucle(rng.normal(0, 1, n), 240 + 420 * o, 2.6) for _ in range(2)], 1) * (0.35 + 0.65 * o[:, None] ** 1.5)
    fondo = np.stack([_movil_bucle(rng.normal(0, 1, n), np.full(n, 120.0), 0.9, "lp") for _ in range(2)], 1)
    y = aire / (np.std(aire) + 1e-9) + 0.55 * fondo / (np.std(fondo) + 1e-9)
    return (0.12 * y / (np.sqrt(np.mean(y ** 2)) + 1e-9)).astype(np.float32)


# ================================================================ la criatura: suena en los dos intestinos

def sint_serpiente(p, curva, abajo=170.0, arriba=1500.0, dist=2.4, siseo=0.10):
    """La voz de la tenia: una sierra que se arrastra por tres formantes que nunca están quietos, con un siseo pegado. Pide notas
    ligadas (resbala de una a otra). curva(x): cuánto abre la boca en cada punto del loop."""
    def sintetizar(d):
        n = len(d["f"])
        x = ((np.arange(n) - d["W"]) / p.n) % 1.0
        v = np.clip(curva(x), 0, 1)
        rng = _rng("serpiente", n)
        ondula = 0.5 - 0.5 * np.cos(2 * np.pi * np.minimum(d["desde"], 4.0) / (6 * p.paso))
        f = d["f"] * 2 ** (14 * np.sin(2 * np.pi * 4.3 * np.arange(n) / SR) * np.clip(d["desde"] / 0.4, 0, 1) / 1200)
        x1 = 0.7 * sierra(f * 0.997) + 0.7 * sierra(f * 1.004, None, 0.3)
        centro = abajo * (arriba / abajo) ** np.clip(0.55 * v + 0.45 * v * ondula, 0, 1)
        y = filtro_movil(x1, centro * 2.2, 1.0) * 0.55
        for m, q, g in ((1.0, 5.0, 1.0), (2.35, 6.0, 0.75), (3.9, 7.0, 0.4)):
            y = y + g * filtro_movil(x1, np.minimum(centro * m, 7000), q, "bp")
        aire = filtro(rng.normal(0, 1, n), [3200.0, 8200.0], "bandpass") * siseo * (0.4 + 0.6 * ondula)
        y = (y + aire * 2.2) * d["compuerta"] * (1 + 0.3 * d["acento"])
        from scipy.signal import resample_poly
        y = resample_poly(np.tanh(dist * resample_poly(y, 2, 1)), 1, 2)[:n]
        return filtro(filtro(y, 45.0, "highpass"), 7500.0)
    return sintetizar


def eq_suave(x, *campanas):
    """Un sonido pasado por una o varias campanas de ecualización (f, dB, anchura)."""
    for f, db, q in campanas:
        x = realce(x, f, db, q)
    return x.astype(np.float32)


INVENTARIO = {
    # nombre: (de qué mundo, qué es, en qué se nota que es síntesis)
    "diente": ("Boca", "xilófono de esmalte: barra afinada con chasquido de hueso", "el golpe es siempre en el centro de la pieza; un xilófono real cambia de color según dónde se pegue"),
    "colmillo": ("Boca", "chasquido de dos colmillos, como una castañuela", "inventado"),
    "quijada": ("Boca", "emulación de la quijada, el instrumento hecho con una mandíbula cuyas muelas castañetean", "las muelas suenan todas parecidas"),
    "porton": ("Boca", "bombo de madera seco", "inventado"), "muela": ("Boca", "piedra que aplasta y cruje", "inventado"),
    "reja": ("Boca", "reja de hierro que cae y rebota", "inventado"), "tic": ("Boca", "diente de engranaje", "inventado"),
    "carraca": ("Boca", "emulación de la carraca de madera", "gira a velocidad perfecta"), "resorte": ("Boca", "resorte que salta", "inventado, de dibujo animado a propósito"),
    "latigo": ("Boca", "hilo lanzado como gancho", "inventado"), "fortaleza": ("Boca", "corrientes de aire entre los colmillos", "inventado"),
    "guimbarda": ("Boca", "emulación del arpa de boca: lengüeta fija y resonancia de la boca", "cambia de nota con los acordes; una real tiene una sola"),
    "clavecin": ("Boca", "emulación del clavecín con dos juegos de cuerdas", "sin la caja de resonancia grande; en acordes graves suena más delgado que uno real"),
    "organillo": ("Boca", "emulación de un órgano pequeño de tubos de madera", "todos los tubos atacan igual"),
    "pizzicato": ("Boca", "emulación de tres cuerdas pellizcadas", "falta el cuerpo de una sección grande"),
    "cuerda_tensa": ("Boca", "bajo de cuerda de goma", "inventado; el ataque recuerda al contrabajo punteado"),
    "marimba": ("Intestino delgado", "emulación de la marimba con baqueta blanda", "sin trémolo de dos baquetas"),
    "kalimba": ("Intestino delgado", "emulación de la kalimba", "el zumbido de las anillas es más limpio que el real"),
    "arpa": ("Intestino delgado", "emulación del arpa", "las cuerdas vecinas no resuenan entre sí"),
    "lengueta": ("Intestino delgado", "emulación del tambor de lengüetas de acero", "la caja apenas se oye"),
    "tronco": ("Intestino delgado", "tronco ahuecado", "emulación libre del tambor de hendidura"),
    "corteza": ("Intestino delgado", "tambor de mano", "tres golpes posibles; una mano real tiene muchos más"),
    "semillas": ("Intestino delgado", "sonajero de semillas", "emulación del maracón"), "palo": ("Intestino delgado", "claves de madera", "emulación"),
    "cascabel": ("Intestino delgado y grueso", "cascabel de serpiente", "inventado a partir del ritmo de uno real"),
    "remo": ("Intestino delgado", "palada en el agua", "inventado"), "cruje": ("Intestino delgado", "madera de la balsa", "inventado"),
    "pajaro": ("Intestino delgado", "pájaros que no existen", "inventado"), "bosque": ("Intestino delgado", "hojas y grillos", "inventado"),
    "pad_hojas": ("Intestino delgado", "colchón de cañas y aire", "inventado"),
    "remolino": ("Intestino delgado", "agua que gira y sube", "inventado"), "zambullida": ("Intestino delgado", "la criatura que se hunde", "inventado"),
    "glissando": ("Intestino delgado", "barrido de arpa", "el arpa de arriba, sin pedales"),
    "piedra": ("Intestino grueso", "emulación del litófono", "todas las piedras son del mismo grosor"),
    "tambor_cueva": ("Intestino grueso", "tambor de piel muy grande", "emulación libre"), "roca": ("Intestino grueso", "dos rocas que chocan", "inventado"),
    "gong": ("Intestino grueso", "emulación de un gong grave", "el brillo crece menos que en uno real al golpearlo muy fuerte"),
    "lodo": ("Intestino grueso", "pisada en el barro", "inventado"), "huevo": ("Intestino grueso", "cascarón que se parte", "inventado"),
    "cria": ("Intestino grueso", "cría en el nido", "inventado"), "siseo": ("Intestino grueso", "siseo", "inventado"),
    "reptar": ("Intestino grueso", "cuerpo que se arrastra", "inventado"), "gotera": ("Intestino grueso", "gota en un charco", "inventado"),
    "trompa_barro": ("Intestino grueso", "tubo de barro soplado, parecido a un didyeridú", "sin respiración circular audible"),
    "pad_caverna": ("Intestino grueso", "colchón grave", "sintetizador"), "cueva": ("Intestino grueso", "aire de la cueva", "inventado"),
    "sint_serpiente": ("Intestino delgado y grueso", "la voz de la tenia", "sintetizador con formantes"),
}
