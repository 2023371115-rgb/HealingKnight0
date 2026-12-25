"""
INSTRUMENTOS nuevos del sistema RESPIRATORIO: la Nariz, los Pulmones, las Amígdalas y el jefe del sistema. Los vientos que tocan la
frase entera (trompa, sordina, trombón baboso, fagot, pífano…) están en voces_mundos.py.

Mismas reglas de siempre: todo es síntesis, float32 con pico de 0.95 como mucho, el mismo volumen a vel = 1 y semillas fijas. Lo que
imita algo real es una EMULACIÓN; INVENTARIO, al final, dice qué le falta.
"""
from functools import lru_cache

import numpy as np

from generar_musica_adaptativa import SR, filtro, filtro_movil, hz, sierra
from instrumentos_digestivo import _granos, _pega, _t
from instrumentos_mundos import _armonicos, _burbuja, _lento, _modos, _movil_bucle, _onda, _paneo, _rng, _ruido, _salida, realce


# ================================================================ NARIZ: aire frío, moco y chasquidos de dibujo animado

@lru_cache(maxsize=2)
def ventisca(n, semilla, rafagas):
    """La ventisca, del largo del loop: un silbido que sube y baja con cada ráfaga, otro más agudo que se cuela, y nieve que raspa."""
    rng = _rng("ventisca", semilla, n)
    o = _onda(n, rafagas) ** 1.6
    o2 = _onda(n, 2 * rafagas + 1, 0.3)
    lados = []
    for lado in range(2):
        r = rng.normal(0, 1, n)
        y = _movil_bucle(r, 340 + 900 * o + 120 * o2, 5.5) * (0.25 + 0.75 * o)
        y += 0.55 * _movil_bucle(r, 1100 + 1500 * o2 * o + 300 * o, 9.0) * o * (0.4 + 0.6 * o2)
        y += 0.30 * _movil_bucle(rng.normal(0, 1, n), 3800 + 2600 * o, 0.9) * (0.15 + 0.85 * o ** 1.5)
        lados.append(y)
    y = np.stack(lados, 1)
    return (0.12 * y / (np.sqrt(np.mean(y ** 2)) + 1e-9)).astype(np.float32)


@lru_cache(maxsize=32)
def resoplido(vel=0.7, variante=0, dur=0.34):
    """Un resoplido: aire que sale por la nariz con las aletas temblando."""
    rng = _rng("resoplido", variante, round(dur, 3))
    n, t = _t(dur)
    tiembla = 0.55 + 0.45 * np.sin(2 * np.pi * np.cumsum(31 - 26 * t) / SR)
    r = rng.normal(0, 1, n)
    y = sum(g * filtro_movil(r, f * (1.15 - 0.35 * t / dur), q, "bp") for f, q, g in ((640, 3.0, 1.0), (1500, 3.5, 0.7), (3300, 2.0, 0.4)))
    return _salida(y * tiembla * np.minimum(1, t / 0.012) * np.exp(-t / (0.42 * dur)), vel, 0.03)


@lru_cache(maxsize=32)
def aspira(dur, vel=0.8, variante=0):
    """«Aaah… aaah…»: el aire entra a tirones y la voz sube con él. Termina de golpe, en lo más alto: lo que sigue es el estornudo."""
    rng = _rng("aspira", round(dur, 3), variante)
    n, t = _t(dur)
    x = t / dur
    tirones = 0.35 + 0.65 * (np.clip(np.sin(np.pi * (3.0 * x ** 1.25)), -1, 1) ** 2) ** 0.6
    f = 175 * 2 ** (1.15 * x ** 1.3 + 0.03 * _lento(rng, t, 0.05, 1.0))
    voz = np.zeros(n)
    fase = 2 * np.pi * np.cumsum(f) / SR
    for h in range(1, 26):
        fh = h * f
        voz += np.sin(h * fase) / h ** 0.5 * (1 / (1 + ((fh - 760) / 130) ** 2) + 0.7 / (1 + ((fh - 1250) / 170) ** 2) + 0.25 / (1 + ((fh - 2700) / 300) ** 2))
    aire = filtro_movil(rng.normal(0, 1, n), 700 + 2600 * x ** 1.5, 1.6, "bp")
    y = (0.55 * voz / (np.std(voz) + 1e-9) + aire / (np.std(aire) + 1e-9)) * tirones * x ** 0.9
    return _salida(y, vel, 0.004)


@lru_cache(maxsize=32)
def estornudo(vel=0.95, variante=0):
    """¡Chuuu!: el golpe de pecho, la «ch» que rompe, el chorro de aire y la voz que se cae."""
    rng = _rng("estornudo", variante)
    n, t = _t(0.95)
    y = 1.5 * np.sin(2 * np.pi * np.cumsum(52 + 85 * np.exp(-t / 0.03)) / SR) * np.exp(-t * 11)
    ch = _ruido(rng, n, [1900.0, 9500.0]) * (np.exp(-t / 0.05) + 0.4 * np.exp(-t / 0.22)) * np.minimum(1, t / 0.002)
    chorro = filtro_movil(rng.normal(0, 1, n), 420 + 2900 * np.exp(-t / 0.13), 1.4, "bp") * np.exp(-t / 0.20)
    f = 330 * 2 ** (-1.5 * np.clip(t / 0.4, 0, 1) ** 0.7)
    fase, voz = 2 * np.pi * np.cumsum(f) / SR, np.zeros(n)
    for h in range(1, 18):
        voz += np.sin(h * fase) / h ** 0.7 * (1 / (1 + ((h * f - 420) / 110) ** 2) + 0.4 / (1 + ((h * f - 900) / 150) ** 2))
    y = np.stack([y + 1.3 * ch + 1.1 * chorro + 0.8 * voz * np.exp(-t / 0.16), y + 1.3 * ch * 0.9 + 1.1 * np.roll(chorro, 260) + 0.8 * voz * np.exp(-t / 0.16)], 1)
    return _salida(np.tanh(1.1 * y), vel, 0.05)


@lru_cache(maxsize=32)
def palmada_humeda(vel=0.8, variante=0):
    """Una palmada con las manos mojadas: el chasquido, y debajo algo que se despega."""
    rng = _rng("palmada humeda", variante)
    n, t = _t(0.26)
    y = sum(_ruido(rng, n, [700.0, 3600.0]) * np.exp(-np.maximum(0, t - s) / 0.006) * (t >= s) * g for s, g in ((0.0, 0.7), (0.009, 0.8), (0.019, 1.0)))
    f = 420 + 900 * np.clip(t / 0.10, 0, 1) ** 1.6 * rng.uniform(0.85, 1.15)
    y += 0.9 * np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-((t - 0.055) / 0.030) ** 2)
    y += 0.5 * _modos(np.array([190.0, 310.0]), [1.0, 0.6], [34, 44], n, rng)
    return _salida(np.tanh(1.2 * y), vel, 0.02)


@lru_cache(maxsize=64)
def goteo_moco(vel=0.7, variante=0, midi=62):
    """Una gota espesa que se estira y se suelta: ¡blop!"""
    rng = _rng("goteo_moco", variante, midi)
    n, t = _t(0.24)
    f0 = float(hz(midi)) * rng.uniform(0.94, 1.06)
    f = f0 * (0.62 + 1.1 * np.clip(t / 0.085, 0, 1) ** 2.2)
    e = np.minimum(1, t / 0.010) * np.exp(-np.maximum(0, t - 0.07) / 0.028)
    fase = 2 * np.pi * np.cumsum(f) / SR
    y = (np.sin(fase) + 0.35 * np.sin(2 * fase) + 0.2 * np.sin(3 * fase)) * e
    y += 0.3 * _ruido(rng, n, [900.0, 3800.0]) * np.exp(-((t - 0.075) / 0.010) ** 2)
    return _salida(y, vel, 0.02)


@lru_cache(maxsize=32)
def silbato_embolo(dur, vel=0.7, de=69, a=88, variante=0):
    """Silbato de émbolo: resbala de una nota a otra con el pulso de quien se cae."""
    rng = _rng("silbato_embolo", round(dur, 3), de, a, variante)
    n, t = _t(dur + 0.05)
    x = np.clip(t / dur, 0, 1)
    f = np.asarray(hz(de + (a - de) * (0.5 - 0.5 * np.cos(np.pi * x ** 1.2)))) * 2 ** (16 * np.sin(2 * np.pi * 6.5 * t) / 1200)
    e = np.minimum(1, t / 0.02) * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.012))
    fase = 2 * np.pi * np.cumsum(f) / SR
    y = (np.sin(fase) + 0.10 * np.sin(2 * fase) + 0.07 * np.sin(3 * fase)) * e + 0.05 * _ruido(rng, n, [1500.0, 7000.0]) * e
    return _salida(y, vel, 0.02)


@lru_cache(maxsize=32)
def plato_ahogado(vel=0.8, variante=0, dura=0.17):
    """Un platillo que se golpea y se agarra enseguida con la mano: ¡pshk!"""
    rng = _rng("plato ahogado", variante)
    n, t = _t(dura + 0.05)
    f = np.exp(rng.uniform(np.log(900), np.log(13500), 150))
    y = _modos(f, rng.uniform(0.3, 1, 150) / (1 + (f / 8000) ** 3), rng.uniform(3, 9, 150), n, rng) / 12
    y += 0.7 * _ruido(rng, n, [1700.0, 12000.0]) * np.exp(-t * 9)
    return _salida(y * np.where(t < dura, 1.0, np.exp(-np.maximum(0, t - dura) / 0.007)), vel, 0.01)


@lru_cache(maxsize=256)
def copo(midi, vel=0.6, variante=0):
    """Un copo que cae: una celesta de hielo, con el golpe apenas."""
    rng = _rng("copo", midi, variante)
    n, t = _t(1.3)
    f0 = float(hz(midi)) * 2 ** (rng.uniform(-3, 3) / 1200)
    y = _modos(f0 * np.array([1.0, 2.0, 4.02, 6.9]), [1.0, 0.18, 0.30 * vel, 0.10 * vel], [3.6, 6.0, 13.0, 30.0], n, rng)
    return _salida(y + 0.12 * _ruido(rng, n, [5000.0, 12000.0]) * np.exp(-t / 0.002), vel, 0.05)


def sint_moco(p, curva, abajo=95.0, arriba=900.0):
    """El bajo de moco: una sierra gorda detrás de un filtro que se abre tarde y se cierra con pereza («uaup»), y que resbala entre
    notas."""
    def sintetizar(d):
        n = len(d["f"])
        v = np.clip(curva(((np.arange(n) - d["W"]) / p.n) % 1.0), 0, 1)
        s = d["desde"]
        boca = np.clip(s / 0.075, 0, 1) ** 1.6 * np.exp(-np.maximum(0, s - 0.09) / 0.17)
        x = 0.8 * sierra(d["f"] * 0.997) + 0.6 * sierra(d["f"] * 1.004, None, 0.3) + 0.7 * np.sin(2 * np.pi * np.cumsum(d["f"]) / SR)
        corte = abajo * (arriba / abajo) ** np.clip((0.35 + 0.65 * v) * boca + 0.12 * d["acento"], 0, 1)
        y = filtro_movil(x, np.minimum(corte * 1.7 + d["f"], 5000), 4.5) + 0.45 * filtro_movil(x, np.minimum(corte * 3.1, 6000), 6.0, "bp")
        return filtro(np.tanh(1.7 * y * d["compuerta"] * (1 + 0.25 * d["acento"])), 38.0, "highpass")
    return sintetizar


# ================================================================ PULMONES: cuerdas, timbales y velas

@lru_cache(maxsize=1024)
def cuerdas(midi, dur, vel=0.7, variante=0, ataque=0.14, sale=0.22, oscuro=1.0):
    """Sección de cuerdas con arco. Seis músicos que no afinan ni vibran igual, y la caja de madera de los instrumentos: las resonancias
    no se mueven con la nota, y eso es lo que las separa de un sintetizador."""
    rng = _rng("cuerdas", midi, round(dur, 3), round(vel, 2), variante, round(ataque, 3))
    n, t = _t(dur + 2.4 * sale)
    f0 = float(hz(midi))
    at = min(ataque, 0.45 * dur)
    e = (1 - np.exp(-2.6 * (t / at) ** 1.2)) * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / (sale / 2.2)))
    lados = np.zeros((n, 2))
    for k in range(6):
        vib = rng.uniform(9, 17) * np.sin(2 * np.pi * rng.uniform(4.9, 6.1) * t + rng.uniform(0, 6)) * np.clip((t - 0.12) / 0.35, 0, 1)
        f = f0 * 2 ** ((rng.uniform(-7, 7) + vib + _lento(rng, t, 0.13, 2.5) - 9 * np.exp(-t / 0.03)) / 1200)
        m = int(rng.uniform(0, 0.022) * SR) if k else 0
        x = np.r_[np.zeros(m), sierra(f, None, rng.random())[:n - m]]
        lados += _paneo(x * (1.0 if k == 0 else 0.75), float(np.linspace(-0.8, 0.8, 6)[k]))
    lados += _paneo(filtro(rng.normal(0, 1, n), [1500.0, 6500.0], "bandpass") * 0.16 * (1 + 2.5 * np.exp(-t / 0.05)), 0.0)      # la resina del arco
    corte = (1500 + 3900 * vel * oscuro) * (0.55 + 0.45 * np.clip(e, 0, 1)) + 1.2 * f0
    y = np.stack([filtro_movil(lados[:, i], corte, 0.75) for i in range(2)], 1)
    for f, db, q in ((285, 3.5, 1.6), (470, 3.0, 1.8), (1050, -2.5, 1.0), (2400, 3.5, 1.1)):
        y = realce(y, f, db, q)
    return _salida(y * e[:, None], vel, 0.03)


@lru_cache(maxsize=512)
def spiccato(midi, vel=0.75, variante=0, dur=0.13):
    """Cuerdas con el arco que rebota: cortas, con mordida al empezar y la caja que resuena un instante."""
    rng = _rng("spiccato", midi, variante, round(dur, 3))
    n, t = _t(dur + 0.22)
    f0 = float(hz(midi))
    y = np.zeros((n, 2))
    for k in range(4):
        x = sierra(np.full(n, f0 * 2 ** (rng.uniform(-6, 6) / 1200)), None, rng.random())
        y += _paneo(x, float(np.linspace(-0.6, 0.6, 4)[k]))
    y += _paneo(filtro(rng.normal(0, 1, n), [1800.0, 7000.0], "bandpass") * 1.1 * np.exp(-t / 0.012), 0.0)
    e = np.minimum(1, t / 0.006) * np.where(t < dur, np.exp(-t / (1.4 * dur)), np.exp(-dur / (1.4 * dur)) * np.exp(-np.maximum(0, t - dur) / 0.045))
    corte = f0 * 1.5 + (1700 + 4300 * vel) * np.exp(-t / 0.09)
    y = np.stack([filtro_movil(y[:, i], corte, 0.8) for i in range(2)], 1)
    for f, db, q in ((285, 4.0, 1.6), (520, 3.0, 1.8), (2300, 3.0, 1.1)):
        y = realce(y, f, db, q)
    return _salida(y * e[:, None], vel, 0.02)


@lru_cache(maxsize=256)
def timbal(midi=41, vel=0.85, variante=0, dur=1.5):
    """Timbal: el parche afinado (sus modos van casi en quintas y octavas) y el mazo de fieltro."""
    rng = _rng("timbal", midi, variante, round(dur, 2))
    n, t = _t(dur)
    f0 = float(hz(midi)) * rng.uniform(0.997, 1.003)
    f0t = np.array([1.0, 1.504, 1.98, 2.44, 2.90, 3.6]) * f0
    y = _modos(f0t, np.array([1.0, 0.72, 0.45, 0.28, 0.2, 0.12]) * np.array([1, 1, .5 + .5 * vel, vel, vel, vel]), [2.6, 3.2, 4.4, 6.5, 8.5, 12], n, rng)
    y += 0.9 * np.sin(2 * np.pi * np.cumsum(f0 * 0.52 * (1 + 0.5 * np.exp(-t / 0.02))) / SR) * np.exp(-t * 14)
    y += _ruido(rng, n, 1500.0 + 1700 * vel, "lowpass") * np.exp(-t / 0.007) * 1.1
    return _salida(np.tanh(1.1 * y), vel, 0.05)


@lru_cache(maxsize=32)
def redoble_timbal(dur, vel=0.9, midi=41, variante=0):
    """Timbal redoblado que crece hasta la llegada."""
    n, t = _t(dur)
    y, rng = np.zeros(n), _rng("redoble timbal", round(dur, 3), midi, variante)
    s = 0.0
    while s < dur - 0.03:
        x = timbal(midi, round(0.35 + 0.6 * s / dur, 1), int(rng.integers(0, 4)), 0.6)
        i = int(s * SR)
        m = min(len(x), n - i)
        y[i:i + m] += x[:m] * (0.10 + 0.9 * (s / dur) ** 1.7)
        s += rng.uniform(0.052, 0.062)
    return _salida(y, vel, 0.01)


@lru_cache(maxsize=16)
def plato_crece(dur, vel=0.85, variante=0):
    """Un platillo suspendido que se redobla con baquetas blandas: crece y se corta justo en la llegada."""
    rng = _rng("plato crece", round(dur, 3), variante)
    n, t = _t(dur)
    x = t / dur
    f = np.exp(rng.uniform(np.log(700), np.log(13000), 170))
    y = np.zeros((n, 2))
    for lado in range(2):
        z = _modos(f * rng.uniform(0.999, 1.001, 170), rng.uniform(0.3, 1, 170) / (1 + (f / 6500) ** 2), np.full(170, 0.25), n, rng) / 13
        z = z + 0.5 * filtro_movil(rng.normal(0, 1, n), 2200 + 6500 * x ** 1.3, 0.8, "bp")
        y[:, lado] = z * (x ** 2.3) * (1 + 0.15 * np.sin(2 * np.pi * 15.5 * t + lado))
    return _salida(y, vel, 0.006)


@lru_cache(maxsize=2)
def corrientes(n, semilla, cruces):
    """Corrientes de aire entre islas: cruzan de un lado al otro, cada una a su altura, con un silbido suave dentro."""
    rng = _rng("corrientes", semilla, n)
    y = np.zeros((n, 2))
    for k, (f0, sube, q, g) in enumerate(((380, 500, 2.2, 1.0), (900, 1100, 3.5, 0.6), (2300, 1500, 2.0, 0.35))):
        o = _onda(n, cruces + k, 0.27 * k)
        x = _movil_bucle(rng.normal(0, 1, n), f0 + sube * o, q) * (0.2 + 0.8 * o ** 1.3) * g
        pan = np.sin(2 * np.pi * ((cruces + 2 * k + 1) * np.arange(n) / n + 0.31 * k)) * 0.85
        y += np.stack([x * np.sqrt((1 - pan) / 2), x * np.sqrt((1 + pan) / 2)], 1)
    return (0.12 * y / (np.sqrt(np.mean(y ** 2)) + 1e-9)).astype(np.float32)


@lru_cache(maxsize=32)
def vela(vel=0.7, variante=0, dur=0.7):
    """Una vela que se hincha de golpe y aletea."""
    rng = _rng("vela", variante, round(dur, 3))
    n, t = _t(dur)
    y = filtro_movil(rng.normal(0, 1, n), 180 + 900 * np.exp(-t / 0.07), 1.1, "bp") * np.exp(-t / 0.10) * np.minimum(1, t / 0.010) * 1.5
    aleteo = 0.5 + 0.5 * np.sin(2 * np.pi * np.cumsum(17 - 9 * t / dur) / SR)
    y += filtro(rng.normal(0, 1, n), [300.0, 2600.0], "bandpass") * aleteo ** 3 * np.exp(-t / 0.28) * 0.7 * np.minimum(1, t / 0.06)
    y += 0.8 * np.sin(2 * np.pi * np.cumsum(70 + 40 * np.exp(-t / 0.03)) / SR) * np.exp(-t * 14)
    return _salida(y, vel, 0.05)


# ================================================================ AMÍGDALAS: caja, bronce y patio de armas

@lru_cache(maxsize=64)
def caja_militar(vel=0.85, variante=0):
    """Caja de marcha: parche muy tenso, bordones pegados y el casco de madera. Más aguda y seca que la de una banda de rock."""
    rng = _rng("caja militar", variante)
    n, t = _t(0.24)
    f = np.array([262.0, 398.0, 531.0, 688.0, 912.0]) * rng.uniform(0.99, 1.01, 5)
    y = _modos(f, np.array([1.0, 0.8, 0.55, 0.4, 0.3]) * (0.4 + 0.6 * vel), [26, 31, 37, 44, 55], n, rng)
    y += 2.0 * _ruido(rng, n, [2300.0, 11000.0]) * (np.exp(-t / 0.028) + 0.25 * np.exp(-t / 0.08)) * (1 - np.exp(-t / 0.0008))
    y += 1.4 * vel * _ruido(rng, n, [1500.0, 6000.0]) * np.exp(-t / 0.0018)
    return _salida(np.tanh(0.8 * y), vel, 0.01)


@lru_cache(maxsize=32)
def bombo_marcha(vel=0.9, variante=0):
    """Bombo de desfile: parche ancho y flojo, mazo de lana."""
    rng = _rng("bombo marcha", variante)
    n, t = _t(0.75)
    y = np.sin(2 * np.pi * np.cumsum(47 + 34 * np.exp(-t / 0.030)) / SR) * np.exp(-t * 5.6)
    y += _modos(rng.uniform(0.98, 1.02, 4) * np.array([81.0, 118.0, 157.0, 226.0]), [0.5, 0.35, 0.25, 0.15], [8, 11, 14, 20], n, rng)
    y += _ruido(rng, n, 900.0 + 900 * vel, "lowpass") * np.exp(-t / 0.011) * 1.2
    return _salida(np.tanh(1.3 * y), vel, 0.04)


@lru_cache(maxsize=16)
def platos_mano(vel=0.9, variante=0, dur=2.0):
    """Dos platos de mano que chocan: se oye el roce antes del brillo."""
    rng = _rng("platos mano", variante, round(dur, 2))
    n, t = _t(dur)
    lados = []
    for _ in range(2):
        f = np.exp(rng.uniform(np.log(420), np.log(14000), 190))
        z = _modos(f, rng.uniform(0.3, 1, 190) / (1 + (f / 7500) ** 3) * (0.6 + 0.4 * (f > 1200)), 1.6 + 2.6 * f / 9000, n, rng) / 13
        lados.append(z * (1 - 0.5 * np.exp(-t / 0.03)) + 0.8 * _ruido(rng, n, [2500.0, 13000.0]) * np.exp(-t / 0.16))
    return _salida(np.stack(lados, 1) * np.minimum(1, t / 0.003)[:, None], vel, 0.08)


@lru_cache(maxsize=32)
def armadura(vel=0.6, variante=0):
    """Un caballero que da un paso: placas que se tocan y la malla que se asienta."""
    rng = _rng("armadura", variante)
    n, t = _t(0.30)
    y = np.zeros(n)
    for s, g in ((0.0, 1.0), (rng.uniform(0.03, 0.06), 0.6), (rng.uniform(0.08, 0.12), 0.35)):
        i = int(s * SR)
        f = np.exp(rng.uniform(np.log(1100), np.log(6200), 7))
        y[i:] += g * _modos(f, rng.uniform(0.3, 1, 7), rng.uniform(26, 60, 7), n - i, rng)
    cuando = np.sort(rng.uniform(0.02, 0.20, 26))
    y += 0.5 * _granos(rng, n, cuando, np.exp(-cuando * 9), (3800, 9000), 260)
    return _salida(y, vel, 0.02)


@lru_cache(maxsize=16)
def espada(vel=0.8, variante=0, dur=0.9):
    """Una espada que sale de la vaina: el roce que sube y la hoja que canta."""
    rng = _rng("espada", variante, round(dur, 2))
    n, t = _t(dur)
    roce = filtro_movil(rng.normal(0, 1, n), 2400 + 5200 * np.clip(t / 0.22, 0, 1) ** 1.5, 2.5, "bp") * np.clip(t / 0.18, 0, 1) ** 1.4 * np.exp(-np.maximum(0, t - 0.2) / 0.03)
    hoja = _modos(np.array([2240.0, 3390.0, 5120.0, 7450.0, 9800.0]) * rng.uniform(0.98, 1.02), [0.6, 0.8, 1.0, 0.6, 0.4], [4.5, 5.5, 7, 9, 12], n, rng)
    i = int(0.19 * SR)
    y = 1.2 * roce / (np.max(np.abs(roce)) + 1e-9)
    y[i:] += 0.5 * hoja[:n - i]
    return _salida(y, vel, 0.05)


@lru_cache(maxsize=32)
def casco(vel=0.8, variante=0):
    """Un casco de caballo en la tierra: hueco y seco. Tres distintos hacen un galope."""
    rng = _rng("casco", variante)
    n, t = _t(0.16)
    f = (330.0, 402.0, 288.0)[variante % 3] * rng.uniform(0.97, 1.03)
    y = _modos(f * np.array([1.0, 1.72, 2.6, 3.9]), [1.0, 0.7, 0.4, 0.2], [38, 52, 75, 110], n, rng)
    y += 0.9 * np.sin(2 * np.pi * np.cumsum(64 + 60 * np.exp(-t / 0.01)) / SR) * np.exp(-t * 26)
    y += _ruido(rng, n, [350.0, 2600.0]) * np.exp(-t / 0.012) * 0.9
    return _salida(np.tanh(1.2 * y), vel, 0.01)


@lru_cache(maxsize=16)
def estandarte(vel=0.6, variante=0, dur=1.1):
    """Una bandera al viento: tela que restalla."""
    rng = _rng("estandarte", variante, round(dur, 2))
    n, t = _t(dur)
    e = np.zeros(n)
    for s in np.cumsum(rng.uniform(0.07, 0.19, 12)):
        if s < dur - 0.05:
            e += rng.uniform(0.4, 1.0) * np.exp(-np.maximum(0, t - s) / 0.028) * (t >= s)
    y = filtro(rng.normal(0, 1, n), [420.0, 3800.0], "bandpass") * (0.12 + e) * np.sin(np.pi * np.clip(t / dur, 0, 1)) ** 0.5
    return _salida(y, vel, 0.08)


@lru_cache(maxsize=2)
def patio(n, semilla, rondas):
    """El patio de armas, del largo del loop: viento entre almenas y un murmullo de tropa que va y viene."""
    rng = _rng("patio", semilla, n)
    o = _onda(n, rondas)
    aire = np.stack([_movil_bucle(rng.normal(0, 1, n), 300 + 380 * o, 1.8) for _ in range(2)], 1) * (0.4 + 0.6 * o[:, None])
    tropa = np.zeros((n, 2))
    for f, q in ((420, 5.0), (610, 6.0), (980, 6.0), (1450, 7.0)):
        for lado in range(2):
            silabas = np.clip(_movil_bucle(rng.normal(0, 1, n), np.full(n, 3.3), 1.0) * 1.0, 0, None)
            tropa[:, lado] += _movil_bucle(rng.normal(0, 1, n), f * (1 + 0.10 * _onda(n, 60 + 7 * lado)), q) * silabas / (np.std(silabas) + 1e-9)
    y = aire / np.std(aire) + 0.35 * tropa / (np.std(tropa) + 1e-9) * (0.3 + 0.7 * _onda(n, rondas, 0.5)[:, None])
    return (0.12 * y / (np.sqrt(np.mean(y ** 2)) + 1e-9)).astype(np.float32)


# ================================================================ EL JEFE: la tos y el ahogo

@lru_cache(maxsize=64)
def tos(vel=0.9, variante=0):
    """Un golpe de tos: la glotis que se abre de golpe y el pecho que empuja. En el jefe hace de caja."""
    rng = _rng("tos", variante)
    n, t = _t(0.28)
    y = 1.1 * np.sin(2 * np.pi * np.cumsum(88 + 130 * np.exp(-t / 0.012)) / SR) * np.exp(-t * 24)
    r = rng.normal(0, 1, n)
    f = 1 + 0.10 * (variante % 4 - 1.5)
    y += sum(g * filtro_movil(r, c * f * (0.8 + 0.5 * np.exp(-t / 0.05)), q, "bp") for c, q, g in ((560, 3.5, 1.3), (1350, 4.0, 1.1), (2900, 3.0, 0.7))) * np.exp(-t / 0.055) * np.minimum(1, t / 0.0015)
    y += 0.7 * _ruido(rng, n, [2500.0, 9000.0]) * np.exp(-t / 0.018) * vel
    y *= 1 + 0.45 * np.sin(2 * np.pi * 74 * t) * np.exp(-t / 0.08)
    return _salida(np.tanh(1.4 * y), vel, 0.02)


@lru_cache(maxsize=16)
def ahogo(dur, vel=0.9, variante=0):
    """El silbido de la tosferina: aire que entra por una garganta cerrada, cada vez más agudo. Termina de golpe."""
    rng = _rng("ahogo", round(dur, 3), variante)
    n, t = _t(dur)
    x = t / dur
    f = 420 * 2 ** (1.55 * x ** 1.5) * 2 ** (_lento(rng, t, 0.03, 30.0) / 1200)
    fase = 2 * np.pi * np.cumsum(f) / SR
    pito = np.sin(fase) + 0.4 * np.sin(2 * fase) + 0.2 * np.sin(3 * fase)
    aire = filtro_movil(rng.normal(0, 1, n), f * 2.0, 3.0, "bp")
    y = (0.7 * pito + 1.3 * aire / (np.std(aire) + 1e-9)) * x ** 1.3 * (0.8 + 0.2 * np.sin(2 * np.pi * 27 * t))
    return _salida(y, vel, 0.004)


@lru_cache(maxsize=1024)
def bajo_rodante(midi, dur, vel=0.85, abre=0.5):
    """El bajo que rueda en el psytrance: muy corto, con el filtro que se cierra antes de que la nota termine."""
    n, t = _t(dur + 0.03)
    f0 = float(hz(midi))
    x = sierra(np.full(n, f0), None, 0.0) * 0.9 + 0.8 * np.sin(2 * np.pi * f0 * t)
    y = filtro_movil(x, f0 * 1.6 + (500 + 2600 * abre) * np.exp(-t / 0.028) * (0.5 + 0.5 * vel), 1.6)
    e = np.minimum(1, t / 0.0015) * np.where(t < dur, np.exp(-t / (2.2 * dur)), np.exp(-1 / 2.2) * np.exp(-np.maximum(0, t - dur) / 0.006))
    return _salida(np.tanh(1.5 * y * e), vel, 0.01)


INVENTARIO = {
    "ventisca": ("Nariz", "viento con nieve", "inventado"),
    "resoplido": ("Nariz", "aire por la nariz", "inventado"),
    "aspira": ("Nariz", "el «aah» antes del estornudo", "una voz sintética, de dibujo animado a propósito"),
    "estornudo": ("Nariz", "estornudo", "de dibujo animado a propósito"),
    "palmada_humeda": ("Nariz", "palmada con las manos mojadas", "inventado"),
    "goteo_moco": ("Nariz", "gota espesa", "inventado"),
    "silbato_embolo": ("Nariz", "emulación del silbato de émbolo", "el soplo no se entrecorta"),
    "plato_ahogado": ("Nariz", "emulación de un platillo que se agarra", "siempre se agarra igual de rápido"),
    "copo": ("Nariz", "celesta de hielo", "inventado"),
    "sint_moco": ("Nariz", "bajo de moco", "sintetizador"),
    "cuerdas": ("Pulmones y otros", "emulación de una sección de cuerdas", "seis músicos, no treinta; los cambios de arco no se oyen"),
    "spiccato": ("Pulmones y otros", "emulación de cuerdas con arco que rebota", "todas las notas rebotan igual"),
    "timbal": ("Pulmones y otros", "emulación del timbal", "sin glissando de pedal"),
    "plato_crece": ("Pulmones y otros", "emulación de un platillo redoblado", "no se distinguen las baquetas"),
    "corrientes": ("Pulmones", "aire entre islas", "inventado"),
    "vela": ("Pulmones", "vela que se hincha", "inventado"),
    "caja_militar": ("Amígdalas", "emulación de la caja de marcha", "el redoble son golpes sueltos muy seguidos, sin rebote"),
    "bombo_marcha": ("Amígdalas", "emulación del bombo de desfile", "un solo mazo"),
    "platos_mano": ("Amígdalas", "emulación de los platos de mano", "parciales al azar"),
    "armadura": ("Amígdalas", "placas y malla", "inventado"),
    "espada": ("Amígdalas", "espada que sale de la vaina", "inventado"),
    "casco": ("Amígdalas", "casco de caballo", "inventado, a la manera de los cocos del cine"),
    "estandarte": ("Amígdalas", "bandera al viento", "inventado"),
    "patio": ("Amígdalas", "patio de armas", "el murmullo no dice palabras"),
    "tos": ("Jefe del Respiratorio", "golpe de tos", "inventado"),
    "ahogo": ("Jefe del Respiratorio", "silbido de la tosferina", "inventado"),
    "bajo_rodante": ("Jefe del Respiratorio", "bajo de psytrance", "sintetizador"),
}
