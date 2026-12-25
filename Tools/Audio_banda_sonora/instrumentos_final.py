"""
INSTRUMENTOS del PACIENTE 000: el castillo del rey demonio y las cuatro fases del Homúnculo.

La regla de este sitio es que nada es nuevo del todo: el cáncer está hecho del propio cuerpo. Por eso casi todos estos instrumentos son los
de los cuatro sistemas, enfermos: el metal va al revés, las guitarras se pudren (la afinación se cae), la campana está rajada y al coro se
le rompe la voz. Lo suyo de verdad es el violonchelo (voces_mundos.viento('chelo')) y el piano de juguete.
Mismas reglas de siempre: síntesis, float32 con pico de 0.95 como mucho, el mismo volumen a vel = 1 y semillas fijas.
"""
from functools import lru_cache

import numpy as np

import instrumentos_circulatorio as ic
import instrumentos_mundos as im
from generar_musica_adaptativa import SR, cuadrada, filtro, filtro_movil, hz, sierra
from instrumentos_digestivo import _granos, _pega, _t
from instrumentos_mundos import _lento, _modos, _movil_bucle, _onda, _paneo, _rng, _ruido, _salida, realce


# ================================================================ lo suyo

@lru_cache(maxsize=256)
def piano_juguete(midi, vel=0.75, variante=0, roto=0.0):
    """Piano de juguete: varillas de metal golpeadas por un martillo de plástico. roto: cuánto se desafina y se queda pegada la tecla."""
    rng = _rng("piano_juguete", midi, variante, roto)
    n, t = _t(1.1)
    f0 = float(hz(midi)) * 2 ** ((rng.uniform(-7, 7) + 60 * roto * rng.uniform(-1, 1)) / 1200)
    f = f0 * 2 ** (-roto * 0.9 * (1 - np.exp(-t / 0.4)) / 12)
    fase = 2 * np.pi * np.cumsum(f) / SR
    y = sum(a * np.exp(-t * d) * np.sin(r * fase + rng.uniform(0, 6)) for r, a, d in ((1.0, 1.0, 4.2), (2.76, 0.34 * vel + 0.08, 7.5), (5.40, 0.22 * vel, 13.0), (8.93, 0.10 * vel, 24.0), (2.0, 0.16, 6.0)))
    y += 0.45 * _modos(np.array([310.0, 540.0, 905.0]) * rng.uniform(0.96, 1.04), [1.0, 0.7, 0.5], [55, 70, 95], n, rng) + _ruido(rng, n, [2200.0, 8000.0]) * np.exp(-t / 0.0016) * 0.5
    if roto:      # la varilla suelta que zumba
        y += roto * 0.35 * np.sign(np.sin(fase * 1.003)) * np.exp(-t * 9) * (np.sin(2 * np.pi * 27 * t) > 0.2)
    return _salida(y, vel, 0.05)


@lru_cache(maxsize=768)
def organo_castillo(midi, dur, vel=0.75, variante=0, lleno=0.7):
    """El órgano del castillo: principal, octava, docena y mezcla aguda; cada tubo habla un poco después y con su soplo. lleno: cuántos
    registros están sacados."""
    rng = _rng("organo_castillo", midi, round(dur, 3), variante, lleno)
    n, t = _t(dur + 0.30)
    f0 = float(hz(midi))
    lados = np.zeros((n, 2))
    fila = ((0.5, 0.45, 0.075), (1.0, 1.0, 0.045), (2.0, 0.62, 0.032), (3.0, 0.40 * lleno, 0.026), (4.0, 0.42 * lleno, 0.022), (6.0, 0.24 * lleno ** 2, 0.018), (8.0, 0.26 * lleno ** 2, 0.016))
    for k, (r, g, habla) in enumerate(fila):
        fr = f0 * r * 2 ** (rng.uniform(-3.5, 3.5) / 1200)
        if fr > 7500 or g < 0.02:
            continue
        s = np.sin(2 * np.pi * fr * t + rng.uniform(0, 6)) + 0.42 * np.sin(4 * np.pi * fr * t + rng.uniform(0, 6)) * (fr < 4000) + 0.22 * np.sin(6 * np.pi * fr * t + rng.uniform(0, 6)) * (fr < 2600) + 0.10 * np.sin(8 * np.pi * fr * t) * (fr < 1900)
        e = (1 - np.exp(-t / habla)) * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / (0.05 + 0.03 / r)))
        soplo = _ruido(rng, n, [min(fr * 1.6, 9000.0), min(fr * 4, 12000.0)]) * (0.05 + 0.45 * np.exp(-t / (1.3 * habla)))
        lados += _paneo(g * (s + soplo) * e, float(((-1) ** k) * 0.12 * k))
    lados *= (1 + 0.012 * np.sin(2 * np.pi * 5.6 * t + rng.uniform(0, 6)))[:, None]
    return _salida(np.tanh(0.45 * lados), vel, 0.06)


@lru_cache(maxsize=48)
def celula(vel=0.8, variante=0, midi=62):
    """Una célula que se parte: se estira, hace «plop» y quedan dos."""
    rng = _rng("celula", variante, midi)
    n, t = _t(0.34)
    f0 = float(hz(midi)) * rng.uniform(0.94, 1.06)
    y = np.zeros(n)
    for ini, r, g in ((0.0, 1.0, 1.0), (0.055 + rng.uniform(0, 0.02), 1.5, 0.8), (0.062 + rng.uniform(0, 0.02), 1.26, 0.7)):
        u = np.maximum(0, t - ini)
        y += g * (t >= ini) * np.sin(2 * np.pi * f0 * r * (u + 0.35 * u ** 2 / 0.08)) * np.exp(-u / 0.034) * np.minimum(1, u / 0.0015)
    y += 0.35 * filtro_movil(rng.normal(0, 1, n), 500 + 2600 * np.exp(-t / 0.03), 3.0, "bp") * np.exp(-t / 0.028)
    return _salida(y, vel, 0.02)


# ================================================================ lo que era de otros

@lru_cache(maxsize=768)
def coro_roto(midi, dur, vel=0.7, vocal="o", variante=0, ataque=0.12, roto=0.5):
    """El coro al que se le rompe la voz: empieza junto y, a mitad de la nota, unos se caen, otros se atascan."""
    rng = _rng("coro_roto", midi, round(dur, 3), vocal, variante, round(ataque, 3), roto)
    n, t = _t(dur + 0.35)
    f0 = float(hz(midi))
    y = np.zeros((n, 2))
    for k in range(5):
        cae = k > 0 and rng.random() < roto
        desde = rng.uniform(0.35, 0.75) * dur
        tono = rng.uniform(-10, 10) + 9 * np.sin(2 * np.pi * rng.uniform(4.6, 5.6) * t) * np.clip((t - 0.3) / 0.5, 0, 1) - 70 * np.exp(-t / 0.05)
        if cae:
            tono = tono - rng.choice([100.0, 200.0, 350.0]) * roto * (1 - np.exp(-np.maximum(0, t - desde) / 0.12))
        s = filtro(sierra(f0 * 2 ** (tono / 1200), None, rng.random()), 3600.0) + 0.05 * rng.normal(0, 1, n)
        v = ic._canta(s, vocal, rng.uniform(0.93, 1.08))
        if k > 0 and rng.random() < 0.6 * roto:      # se atasca: la misma sílaba muchas veces
            v = v * np.where(t > desde, (np.mod(t, 0.055) < 0.032).astype(float), 1.0)
        y += _paneo(filtro(v, 5200.0), float(np.linspace(-0.8, 0.8, 5)[k]))
    e = (1 - np.exp(-3 * t / min(ataque, 0.5 * dur))) * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.10))
    y = y / (np.std(y) + 1e-9)
    return _salida(np.tanh(0.45 * y) * e[:, None], vel, 0.05)


@lru_cache(maxsize=256)
def metal_al_reves(midi, dur, vel=0.85, variante=0):
    """Trombones y trompetas grabados al revés: la nota crece hasta el sitio donde tendría que haber empezado, y ahí se corta."""
    base = im.trombon if midi < 66 else im.trompeta
    x = base(midi, round(dur + 0.05, 3), 0.95, 2, 0.0)[:int((dur + 0.02) * SR)].astype(np.float64)
    y = x[::-1].copy()
    t = np.arange(len(y)) / SR
    y *= (np.clip(t / (0.75 * dur), 0, 1) ** 1.3 * 0.9 + 0.1)[:, None]
    m = min(len(y), int(0.02 * SR))
    y[-m:] *= np.linspace(1, 0, m)[:, None]
    return _salida(y, vel, 0.01)


@lru_cache(maxsize=512)
def guitarra_podrida(midi, dur, vel=0.85, variante=0, acorde=(0, 7)):
    """La guitarra de la Médula, podrida: la cuerda se afloja mientras suena y el amplificador escupe."""
    rng = _rng("guitarra_podrida", midi, round(dur, 3), variante, acorde)
    x = im.guitarra_distorsionada(midi, round(dur + 0.12, 3), vel, acorde, 0.0, 0.0, 1, 0.0)
    x = (x if x.ndim == 1 else x.mean(axis=1)).astype(np.float64)
    n = len(x)
    t = np.arange(n) / SR
    cae = 1 - 0.035 * np.clip(t / max(dur, 0.1), 0, 1) ** 1.6 + 0.004 * np.sin(2 * np.pi * 3.3 * t + rng.uniform(0, 6))
    y = np.interp(np.cumsum(cae) - cae[0], np.arange(n), x)
    escupe = (filtro(rng.normal(0, 1, n), 38.0) > -0.012).astype(float)
    y = np.round(y * (0.35 + 0.65 * filtro(escupe, 180.0)) * 22) / 22
    return _salida(filtro(np.tanh(1.8 * y), 6800.0), vel, 0.03)


@lru_cache(maxsize=64)
def campana_rajada(midi, vel=0.8, variante=0, dur=2.8):
    """La campana del cementerio, rajada: ya no canta, zumba; la grieta choca consigo misma."""
    rng = _rng("campana_rajada", midi, variante, round(dur, 2))
    n, t = _t(dur)
    f0 = float(hz(midi))
    r = np.array([0.52, 1.0, 1.16, 1.47, 2.07, 2.61, 3.13, 4.31, 5.6, 7.3]) * rng.uniform(0.99, 1.01, 10)
    y = _modos(np.concatenate([f0 * r, f0 * r * 1.013]), np.concatenate([a := np.array([0.6, 1.0, 0.8, 0.5, 0.8, 0.45, 0.5, 0.35, 0.3, 0.2]), 0.7 * a]), np.concatenate([d := np.array([0.9, 1.6, 2.0, 2.6, 2.9, 3.6, 4.5, 6, 8, 11]), d]), n, rng)
    grieta = np.clip(np.sin(2 * np.pi * f0 * t), 0.6, 1) - 0.6
    y = y + 1.4 * filtro(rng.normal(0, 1, n), [900.0, 5200.0], "bandpass") * grieta * np.exp(-t * 3.4) * 2 + _ruido(rng, n, [800.0, 6000.0]) * np.exp(-t / 0.004)
    return _salida(np.tanh(0.8 * y), vel, 0.25)


def sint_acido_enfermo(p, curva, abajo=130.0, arriba=2300.0):
    """El ácido del Estómago con fiebre: la misma voz, pero la afinación se marea y la boca no cierra bien. Para render_linea."""
    base = im.sint_corrosivo(p, curva, abajo, arriba, 9.0, 3.4, 0.15, 0.5, 0.4)

    def sintetizar(d):
        t = np.arange(len(d["f"])) / SR
        marea = 2 ** ((38 * np.sin(2 * np.pi * 0.73 * t) * np.sin(2 * np.pi * 3.7 * t) - 26 * np.clip(d["desde"] / 0.5, 0, 1)) / 1200)
        return base({**d, "f": d["f"] * marea})
    return sintetizar


# ================================================================ el sitio

@lru_cache(maxsize=16)
def portal(dur, vel=0.8, variante=0, midi=50):
    """Un portal que se abre: un acorde que nadie escribió, tragado hacia dentro, y el aire del otro lado."""
    rng = _rng("portal", round(dur, 3), variante, midi)
    n, t = _t(dur)
    x = t / dur
    y = np.zeros((n, 2))
    for k, m in enumerate((0, 1, 6, 7, 13, 18)):
        f = float(hz(midi + m)) * 2 ** ((rng.uniform(-20, 20) + 180 * (x ** 2) * (1 if k % 2 else -1)) / 1200)
        s = sierra(f, None, rng.random())
        y += _paneo(filtro_movil(s, 260 + 2600 * x ** 2, 1.4) * x ** 1.6, float(np.sin(1.7 * k)) * 0.8)
    aire = filtro_movil(rng.normal(0, 1, n), 300 + 3800 * x ** 1.5, 1.8, "bp") * x ** 1.3
    giro = np.sin(2 * np.pi * np.cumsum(0.7 + 5.5 * x ** 2) / SR)
    y = y / (np.std(y) + 1e-9) + np.stack([aire * (0.6 + 0.4 * giro), aire * (0.6 - 0.4 * giro)], 1) / (np.std(aire) + 1e-9) * 0.7
    return _salida(np.tanh(0.6 * y), vel, 0.02)


@lru_cache(maxsize=16)
def necrosis(dur, vel=0.7, variante=0):
    """Tejido que se muere: chisporrotea, se encoge y se cae a pedazos."""
    rng = _rng("necrosis", round(dur, 3), variante)
    n, t = _t(dur)
    c = int(120 * dur)
    y = _granos(rng, n, np.sort(dur * rng.beta(1.2, 1.5, c)), rng.uniform(0.1, 1, c) ** 1.5, (500.0, 5200.0), 130.0)
    y = y / (np.std(y) + 1e-9) + 0.8 * _ruido(rng, n, [45.0, 210.0]) / 0.05 * 0.05 * np.sin(np.pi * np.clip(t / dur, 0, 1)) + 0.35 * filtro_movil(rng.normal(0, 1, n), 3600 * np.exp(-t / (0.6 * dur)) + 500, 1.2, "bp")
    return _salida(y * np.sin(np.pi * np.clip(t / dur, 0, 1)) ** 0.5, vel, 0.06)


@lru_cache(maxsize=8)
def castillo(n, semilla, respiros, vivo=0.5):
    """El castillo por dentro, del largo del loop: es tejido, así que respira; y en el fondo se oyen, muy lejos, cosas que ya pasaron.
    vivo: cuánto se mueve la carne."""
    rng = _rng("castillo", semilla, n, respiros, vivo)
    seg, t = n / SR, np.arange(n) / SR
    o = _onda(n, respiros) ** 1.5
    y = np.stack([_movil_bucle(rng.normal(0, 1, n), 120 + 300 * _onda(n, respiros, 0.06 * l), 1.5) for l in range(2)], 1)
    y = y / np.std(y) * (0.30 + 0.70 * o)[:, None]
    for k, midi in enumerate((26, 38, 39, 44)):
        f = round(float(hz(midi)) * seg) / seg
        z = np.sin(2 * np.pi * f * t) + 0.4 * np.sin(4 * np.pi * f * t + 1.0) + 0.2 * np.sin(6 * np.pi * f * t)
        y += _paneo(z * _onda(n, respiros + k + 1, 0.3 * k) ** 2 * 0.40, (0.0, -0.4, 0.4, 0.0)[k])
    for k in range(int(seg * (0.7 + 2.2 * vivo))):
        x = celula(0.7, k % 10, 50 + (k * 5) % 17)
        _pega(y, x / (np.max(np.abs(x)) + 1e-9) * rng.uniform(0.15, 0.8), rng.uniform(0, n), float(rng.uniform(-0.9, 0.9)))
    y = np.tanh(0.33 * y)
    return (0.12 * y / (np.sqrt(np.mean(y ** 2)) + 1e-9)).astype(np.float32)


INVENTARIO = {
    "piano_juguete": ("Fase 1 y castillo", "emulación de un piano de juguete", "todas las teclas pesan igual"),
    "organo_castillo": ("Castillo y Fase 3", "emulación de un órgano de tubos", "sin cambio de registros a mitad de nota"),
    "celula": ("Las cuatro fases", "una célula que se parte", "inventado"),
    "coro_roto": ("Castillo y fases", "coro al que se le rompe la voz", "a propósito"),
    "metal_al_reves": ("Castillo y Fase 2", "metales de la Tráquea al revés", "a propósito"),
    "guitarra_podrida": ("Castillo y Fase 2", "guitarra de la Médula desafinándose", "a propósito"),
    "campana_rajada": ("Castillo", "campana rajada", "a propósito"),
    "sint_acido_enfermo": ("Castillo y Fase 2", "ácido del Estómago con fiebre", "a propósito"),
    "portal": ("Castillo", "un portal que se abre", "inventado"),
    "necrosis": ("Fase 4", "tejido que se cae", "inventado"),
    "castillo": ("Castillo y fases", "el castillo por dentro", "inventado"),
}
