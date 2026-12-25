"""
INSTRUMENTOS nuevos del sistema NERVIOSO: el Cerebro, el Hipocampo, el Ojo y el jefe del sistema.

Mismas reglas de siempre: todo es síntesis, float32 con pico de 0.95 como mucho, el mismo volumen a vel = 1 y semillas fijas. Lo que
imita algo real es una EMULACIÓN; INVENTARIO, al final, dice qué le falta. Las guitarras, los bajos y la batería de la Médula siguen
en instrumentos_mundos.py y voces_mundos.py.
"""
from functools import lru_cache

import numpy as np

from generar_musica_adaptativa import SR, cuadrada, filtro, filtro_movil, hz, sierra
from instrumentos_digestivo import _granos, _t
from instrumentos_mundos import _armonicos, _lento, _modos, _movil_bucle, _onda, _paneo, _rng, _ruido, _salida, guitarra_limpia, realce

FORMANTES = {"u": ((320, 0.9), (760, 0.35), (2300, 0.08)), "o": ((460, 1.0), (850, 0.6), (2550, 0.12)), "a": ((760, 1.0), (1220, 0.75), (2750, 0.25)),
             "e": ((480, 1.0), (1850, 0.5), (2600, 0.25)), "i": ((320, 0.8), (2250, 0.45), (3000, 0.25)), "m": ((260, 1.0), (900, 0.10), (2100, 0.04))}


def _boca(fh, vocal, ancho=1.0):
    return sum(g / (1 + ((fh - f) / ((70 + 0.075 * f) * ancho)) ** 2) for f, g in FORMANTES[vocal]) + 0.02


# ================================================================ CEREBRO: arpegios, órgano y runas

@lru_cache(maxsize=2048)
def arpegiador(midi, dur, vel=0.7, abre=0.5, variante=0):
    """El arpegiador del archimago: dos sierras y una cuadrada una octava abajo, con un filtro que pica y se cierra."""
    n, t = _t(dur + 0.10)
    f = float(hz(midi))
    x = 0.55 * sierra(np.full(n, f * 0.9965), None, 0.1) + 0.55 * sierra(np.full(n, f * 1.0035), None, 0.6) + 0.35 * cuadrada(np.full(n, f / 2))
    y = filtro_movil(x, 260 + 0.7 * f + (900 + 6200 * abre) * vel * np.exp(-t / (0.045 + 0.05 * abre)), 2.2)
    e = np.minimum(1, t / 0.002) * np.where(t < dur, np.exp(-t * 3.2), np.exp(-dur * 3.2) * np.exp(-np.maximum(0, t - dur) / 0.03))
    return _salida(np.tanh(1.2 * y) * e, vel, 0.01)


@lru_cache(maxsize=768)
def organo_magico(midi, dur, vel=0.7, variante=0, brillo=0.5):
    """Órgano de sintetizador: nueve barras de armónicos y un altavoz que gira (uno para los agudos y otro, más lento, para los graves)."""
    rng = _rng("organo_magico", midi, round(dur, 3), variante, brillo)
    n, t = _t(dur + 0.14)
    f0 = float(hz(midi))
    e = np.minimum(1, t / 0.012) * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.045))
    lados = []
    for lado in (0.0, 0.5):
        y = np.zeros(n)
        for r, g in ((0.5, 0.5), (1, 1.0), (1.5, 0.42), (2, 0.62), (3, 0.40), (4, 0.34 * brillo + 0.1), (5, 0.16 * brillo), (6, 0.20 * brillo), (8, 0.26 * brillo)):
            fh, rapido = f0 * r, 5.9 if f0 * r > 700 else 1.1
            if fh < 12000:
                giro = 2 * np.pi * (rapido * t + lado + 0.13 * variante)
                y += g * (0.80 + 0.20 * np.sin(giro)) * np.sin(2 * np.pi * fh * t + (0.55 if rapido > 2 else 0.25) * np.cos(giro) + rng.uniform(0, 6))
        lados.append(y)
    y = np.stack(lados, 1) * e[:, None]
    y += _paneo(_ruido(rng, n, [1800.0, 6000.0]) * np.exp(-t / 0.004) * 0.5, 0.0)      # el clic de la tecla
    return _salida(np.tanh(0.55 * y), vel, 0.03)


@lru_cache(maxsize=512)
def armonico(midi, dur, vel=0.7, variante=0):
    """Guitarra con armónicos naturales: la cuerda apenas rozada, casi una campana, con chorus."""
    rng = _rng("armonico", midi, round(dur, 3), variante)
    n, t = _t(dur + 0.9)
    f0 = float(hz(midi)) * 2 ** (rng.uniform(-3, 3) / 1200)
    y = sum(a * np.sin(2 * np.pi * f0 * h * np.sqrt(1 + 6e-5 * h * h) * t + rng.uniform(0, 1)) * np.exp(-t * d) for h, a, d in ((1, 1.0, 1.5), (2, 0.42, 2.4), (3, 0.20, 3.6), (4, 0.10 * vel, 6.0), (5, 0.07 * vel, 9.0)))
    y += _ruido(rng, n, [2200.0, 7000.0]) * np.exp(-t / 0.003) * 0.35 * vel
    y *= np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.35))
    lados = [y + 0.6 * np.interp(np.arange(n) - (0.012 + 0.0028 * np.sin(2 * np.pi * (0.55 * t + g))) * SR, np.arange(n), y, left=0.0) for g in (0.0, 0.5)]
    return _salida(np.stack(lados, 1), vel, 0.05)


@lru_cache(maxsize=768)
def coro_digital(midi, dur, vel=0.65, vocal="o", variante=0, ataque=0.16, hacia=None):
    """Coro sintetizado: cinco cantantes hechos de armónicos que pasan por las resonancias de una vocal (puede cambiar a otra), con
    vibrato propio y aire. Entre un coro y una máquina, a propósito."""
    rng = _rng("coro_digital", midi, round(dur, 3), vocal, variante, round(ataque, 3), hacia)
    total = dur + 0.45
    n, t = _t(total)
    tc = np.arange(0, total + 0.006, 0.006)
    e = np.minimum(1, tc / min(ataque, 0.45 * dur)) ** 0.8 * np.where(tc < dur, 1.0, np.exp(-np.maximum(0, tc - dur) / 0.13))
    x = np.clip(tc / dur, 0, 1)
    f0 = float(hz(midi))
    lados = np.zeros((n, 2))
    for k in range(5):
        vib = rng.uniform(10, 22) * np.sin(2 * np.pi * rng.uniform(4.7, 5.9) * t + rng.uniform(0, 6)) * np.clip((t - 0.25) / 0.5, 0, 1)
        f = f0 * 2 ** ((rng.uniform(-9, 9) + vib + _lento(rng, t, 0.16, 3.0) - 22 * np.exp(-t / 0.05)) / 1200)
        tam = rng.uniform(0.94, 1.06)      # cada garganta es de otro tamaño
        tabla = []
        for h in range(1, min(int(6200 / f0), 44) + 1):
            fh = h * f0 / tam
            r = _boca(fh, vocal, 1.3)
            if hacia:
                r = r * (1 - x) + _boca(fh, hacia, 1.3) * x
            tabla.append(e * r / h ** 0.35 * (1 + _lento(rng, tc, 0.12, 0.10)))
        lados += _paneo(_armonicos(f, tabla, tc), float(np.linspace(-0.85, 0.85, 5)[k]))
    aire = _ruido(rng, n, [1800.0, 7500.0]) * np.interp(t, tc, e) * 0.10 * np.std(lados)
    return _salida(lados + _paneo(aire, 0.0), vel, 0.05)


@lru_cache(maxsize=128)
def runa(vel=0.8, variante=0, midi=64):
    """Una runa de piedra que se enciende: el golpe seco y, detrás, la luz que sube."""
    rng = _rng("runa", variante, midi)
    n, t = _t(1.5)
    y = _modos(rng.uniform(0.96, 1.04, 5) * np.array([148, 233, 391, 655, 1120]), [1.0, 0.8, 0.6, 0.4, 0.25], [15, 19, 26, 36, 52], n, rng)
    y += 1.0 * np.sin(2 * np.pi * np.cumsum(52 + 60 * np.exp(-t / 0.018)) / SR) * np.exp(-t * 12) + _ruido(rng, n, [600.0, 4200.0]) * np.exp(-t / 0.006) * 1.2 * vel
    f0 = float(hz(midi))
    luz = sum(g * np.sin(2 * np.pi * f0 * r * t + rng.uniform(0, 6)) for r, g in ((1, 0.5), (2.003, 0.8), (2.997, 0.6), (5.01, 0.3)))
    luz *= np.clip(t / 0.22, 0, 1) ** 1.5 * np.exp(-np.maximum(0, t - 0.22) * 3.2) * (0.8 + 0.2 * np.sin(2 * np.pi * 9 * t))
    return _salida(np.tanh(0.9 * y) + 0.32 * luz, vel, 0.05)


@lru_cache(maxsize=2)
def torre(n, semilla, vueltas):
    """La torre por dentro, del largo del loop: un zumbido de runas que gira y papeles que se mueven solos."""
    rng = _rng("torre", semilla, n)
    t = np.arange(n) / SR
    seg = n / SR
    y = np.zeros((n, 2))
    for k, midi in enumerate((40, 47, 52, 59, 64)):
        f = round(float(hz(midi)) * seg) / seg
        o = _onda(n, vueltas + k, 0.21 * k) ** 1.5
        pan = np.sin(2 * np.pi * ((k + 1) * np.arange(n) / n + 0.2 * k)) * 0.8
        x = (np.sin(2 * np.pi * f * t) + 0.5 * np.sin(4 * np.pi * f * t) + 0.25 * np.sin(6 * np.pi * f * t)) * o * (0.9, 0.7, 0.6, 0.45, 0.35)[k]
        y += np.stack([x * np.sqrt((1 - pan) / 2), x * np.sqrt((1 + pan) / 2)], 1)
    aire = np.stack([_movil_bucle(rng.normal(0, 1, n), 900 + 1600 * _onda(n, 2 * vueltas + 1, 0.4 * l), 2.4) for l in range(2)], 1) * _onda(n, vueltas, 0.5)[:, None]
    y = y / np.std(y) + 0.35 * aire / np.std(aire)
    return (0.12 * y / (np.sqrt(np.mean(y ** 2)) + 1e-9)).astype(np.float32)


# ================================================================ HIPOCAMPO: la caja de música, la cinta y las páginas

@lru_cache(maxsize=1024)
def caja_musica(midi, vel=0.7, variante=0, gastada=0.3):
    """Caja de música: una lengüeta de acero (modos 1 : 6.3) y el chasquido del rodillo. gastada: la cinta donde quedó grabada arrastra
    la afinación, cada vez distinto."""
    rng = _rng("caja_musica", midi, variante, gastada)
    n, t = _t(1.7)
    f0 = float(hz(midi))
    arrastra = gastada * (rng.uniform(-34, 34) + 26 * np.sin(2 * np.pi * rng.uniform(0.7, 1.9) * t + rng.uniform(0, 6)) + 9 * np.sin(2 * np.pi * rng.uniform(5, 8) * t))
    fase = 2 * np.pi * np.cumsum(f0 * 2 ** (arrastra / 1200)) / SR
    y = np.sin(fase) * np.exp(-t * 3.0) + 0.28 * np.sin(2 * fase) * np.exp(-t * 5.5) + 0.20 * vel * np.sin(6.27 * fase) * np.exp(-t * 17) + 0.10 * np.sin(3.01 * fase) * np.exp(-t * 7)
    y += _ruido(rng, n, [2600.0, 8000.0]) * np.exp(-t / 0.0016) * 0.28
    return _salida(filtro(y, 9000.0 - 4500 * gastada), vel, 0.06)


@lru_cache(maxsize=512)
def guitarra_al_reves(midi, dur, vel=0.75):
    """Guitarra limpia tocada al revés: aparece de la nada y se corta justo donde debía empezar."""
    x = guitarra_limpia(midi, round(max(dur, 0.25), 3), 0.9)
    y = x[:int(max(dur, 0.25) * SR)][::-1].copy()
    t = np.arange(len(y)) / SR
    y *= (np.clip(t / (0.9 * dur), 0, 1) ** 1.2)[:, None]
    return _salida(y, vel, 0.012)


@lru_cache(maxsize=512)
def voz_eterea(midi, dur, vel=0.7, vocal="u", hacia="a", variante=0):
    """Una voz sin palabras, casi aire: tres veces la misma cantante, que abre la boca mientras dura la nota."""
    rng = _rng("voz_eterea", midi, round(dur, 3), vocal, hacia, variante)
    total = dur + 0.5
    n, t = _t(total)
    tc = np.arange(0, total + 0.006, 0.006)
    x = np.clip(tc / dur, 0, 1)
    e = (1 - np.exp(-(tc / min(0.12, 0.35 * dur)) ** 1.4)) * (0.80 + 0.20 * np.sin(np.pi * x)) * np.where(tc < dur, 1.0, np.exp(-np.maximum(0, tc - dur) / 0.15))
    f0 = float(hz(midi))
    lados = np.zeros((n, 2))
    for k, pan in enumerate((0.0, -0.7, 0.7)):
        vib = 26 * np.sin(2 * np.pi * (5.3 + 0.25 * k) * t + k) * np.clip((t - 0.28) / 0.45, 0, 1)
        f = f0 * 2 ** (((0, -7, 6)[k] + vib + _lento(rng, t, 0.14, 4.0) - 45 * np.exp(-t / 0.045)) / 1200)
        tabla = []
        for h in range(1, min(int(7000 / f0), 26) + 1):
            fh = h * f0 / 1.12      # boca más pequeña que la del coro
            tabla.append(e * (_boca(fh, vocal, 1.5) * (1 - x) + _boca(fh, hacia, 1.5) * x) / h ** 0.55 * (1 + _lento(rng, tc, 0.10, 0.08)))
        lados += _paneo(_armonicos(f, tabla, tc), pan) * (1.0 if k == 0 else 0.55)
    soplo = _ruido(rng, n, [2500.0, 9000.0]) * np.interp(t, tc, e) * 0.16 * np.std(lados)
    return _salida(lados + _paneo(soplo, 0.0), vel, 0.05)


@lru_cache(maxsize=32)
def pagina(vel=0.6, variante=0, dur=0.42):
    """Una página que se pasa: roce que sube, el papel que se dobla y cae."""
    rng = _rng("pagina", variante, round(dur, 3))
    n, t = _t(dur)
    x = t / dur
    y = filtro_movil(rng.normal(0, 1, n), 1400 + 4200 * np.sin(np.pi * np.clip(x * 1.15, 0, 1)) ** 1.5, 1.1, "bp") * np.sin(np.pi * np.clip(x, 0, 1) ** 0.75) ** 1.4
    cuando = np.sort(rng.uniform(0.25 * dur, 0.8 * dur, 14))
    y = y / (np.std(y) + 1e-9) * 0.5 + 1.4 * _granos(rng, n, cuando, rng.uniform(0.2, 1, 14), (1500, 6500), 380)
    y += 1.2 * filtro(rng.normal(0, 1, n), [250.0, 1200.0], "bandpass") * np.exp(-((t - 0.82 * dur) / 0.016) ** 2)
    return _salida(y, vel, 0.03)


@lru_cache(maxsize=2)
def cinta(n, semilla, vueltas):
    """Una cinta vieja que da vueltas: soplo, chasquidos y un fantasma de acorde que va y viene."""
    rng = _rng("cinta", semilla, n)
    soplo = np.stack([filtro(rng.normal(0, 1, n + SR), [1500.0, 9000.0], "bandpass")[SR:] for _ in range(2)], 1) * (0.7 + 0.3 * _onda(n, 6 * vueltas)[:, None])
    x = np.zeros((n, 2))
    idx = rng.integers(0, n, int(n / SR * 7))
    x[idx] = rng.uniform(-1, 1, (len(idx), 2)) * rng.uniform(0.05, 1, len(idx))[:, None] ** 2.5
    chasquidos = np.stack([filtro(x[:, l], [900.0, 7000.0], "bandpass") for l in range(2)], 1)
    seg, t = n / SR, np.arange(n) / SR
    fantasma = np.zeros((n, 2))
    for k, midi in enumerate((58, 61, 65, 70)):
        f = round(float(hz(midi)) * seg) / seg
        o = _onda(n, vueltas + 2 * k + 1, 0.3 * k) ** 3
        fantasma += _paneo(np.sin(2 * np.pi * f * t + 2.0 * np.sin(2 * np.pi * (11 + k) * vueltas * t / seg)) * o, (-0.6, 0.5, -0.2, 0.7)[k])
    y = 0.5 * soplo / np.std(soplo) + 1.6 * np.tanh(0.22 * chasquidos / (np.std(chasquidos) + 1e-9)) + 0.55 * fantasma / np.std(fantasma)
    return (0.12 * y / (np.sqrt(np.mean(y ** 2)) + 1e-9)).astype(np.float32)


# ================================================================ OJO: espionaje

@lru_cache(maxsize=512)
def guitarra_tremolo(midi, dur, vel=0.8, hercios=6.7):
    """Guitarra barítono con el trémolo del amplificador: el volumen late y la nota se tuerce un poco al final."""
    x = guitarra_limpia(midi, round(dur + 0.25, 3), vel).astype(np.float64)
    t = np.arange(len(x)) / SR
    late = 0.62 + 0.38 * np.tanh(2.2 * np.sin(2 * np.pi * hercios * t + 1.2))
    y = realce(realce(x * late[:, None], 220.0, 3.0, 0.9), 2600.0, 3.5, 1.0)
    return _salida(y, vel, 0.04)


@lru_cache(maxsize=512)
def pupila(midi, dur, vel=0.65, variante=0, veces=1.0):
    """Una pupila: el filtro se abre hasta deslumbrar y se cierra ('veces' por nota)."""
    rng = _rng("pupila", midi, round(dur, 3), variante, veces)
    n, t = _t(dur + 0.35)
    f0 = float(hz(midi))
    x = np.clip(t / dur, 0, 1)
    abre = np.sin(np.pi * np.mod(veces * x, 1.0001)) ** 2.2 * (t < dur)
    e = np.minimum(1, t / 0.05) * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.10))
    lados = []
    for lado in range(2):
        s = sum(sierra(f0 * 2 ** ((c + _lento(rng, t, 0.5, 3.0)) / 1200), None, rng.random()) for c in rng.uniform(-10, 10, 3))
        lados.append(filtro_movil(s, 220 + 0.8 * f0 + 3600 * abre * (0.94 + 0.12 * lado), 2.6))
    return _salida(np.stack(lados, 1) * e[:, None], vel, 0.05)


@lru_cache(maxsize=768)
def contrabajo(midi, dur, vel=0.8, variante=0):
    """Contrabajo pellizcado: la cuerda que cede, la caja grande y la yema del dedo."""
    rng = _rng("contrabajo", midi, round(dur, 3), variante)
    n, t = _t(dur + 0.18)
    f0 = float(hz(midi))
    f = f0 * (1 + 0.010 * np.exp(-t / 0.05))
    fase = 2 * np.pi * np.cumsum(f) / SR
    y = np.zeros(n)
    for h in range(1, min(int(4200 / f0), 26) + 1):
        a = abs(np.sin(np.pi * h * 0.21)) / h ** 1.15
        fh = h * f0
        caja = 1 + 1.4 / (1 + ((fh - 105) / 28) ** 2) + 0.7 / (1 + ((fh - 210) / 50) ** 2) + 0.4 / (1 + ((fh - 620) / 160) ** 2)
        y += a * caja * np.exp(-t * (1.7 + 0.0065 * fh)) * np.sin(h * fase + rng.uniform(-0.4, 0.4))
    y /= np.max(np.abs(y)) + 1e-9
    y += _ruido(rng, n, [500.0, 2600.0]) * np.exp(-t / 0.009) * 0.22 * vel + 0.10 * np.sin(2 * np.pi * 1.0 * f0 * t) * np.exp(-t * 3)
    y *= np.minimum(1, t / 0.0025) * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.035))
    return _salida(np.tanh(1.2 * y), vel, 0.02)


@lru_cache(maxsize=64)
def escobilla(vel=0.6, variante=0, arrastre=0.0):
    """Escobillas sobre la caja: un toque, o un arrastre en círculo (segundos)."""
    rng = _rng("escobilla", variante, round(arrastre, 3))
    dur = max(0.16, arrastre + 0.05)
    n, t = _t(dur)
    if arrastre:
        x = np.clip(t / arrastre, 0, 1)
        y = filtro_movil(rng.normal(0, 1, n), 2600 + 2400 * np.sin(np.pi * x), 0.8, "bp") * np.sin(np.pi * x) ** 1.2
    else:
        y = _ruido(rng, n, [1700.0, 9000.0]) * np.exp(-t / 0.030) * (1 - np.exp(-t / 0.0015)) + 0.35 * _modos(np.array([215.0, 330.0, 470.0]), [1.0, 0.6, 0.4], [32, 42, 55], n, rng)
    return _salida(y, vel, 0.02)


@lru_cache(maxsize=32)
def chasquido(vel=0.7, variante=0):
    """Chasquido de dedos."""
    rng = _rng("chasquido", variante)
    n, t = _t(0.12)
    f = rng.uniform(1750, 2150)
    y = _modos(f * np.array([1.0, 1.38, 2.1]), [1.0, 0.7, 0.4], [85, 110, 160], n, rng) + _ruido(rng, n, [1500.0, 7500.0]) * np.exp(-t / 0.004) * 1.2
    return _salida(y, vel, 0.01)


@lru_cache(maxsize=16)
def reloj(vel=0.6, golpe=0):
    """El reloj del palacio: tic, tac."""
    rng = _rng("reloj", golpe)
    n, t = _t(0.18)
    f = (2650.0, 1980.0)[golpe % 2] * rng.uniform(0.99, 1.01)
    y = _modos(f * np.array([1.0, 1.71, 2.64]), [1.0, 0.5, 0.3], [60, 90, 130], n, rng) + 0.5 * _modos(np.array([310.0, 520.0]) * (1.0, 0.85)[golpe % 2], [1.0, 0.6], [45, 60], n, rng)
    return _salida(y + _ruido(rng, n, [2500.0, 9000.0]) * np.exp(-t / 0.0012) * 0.7, vel, 0.01)


@lru_cache(maxsize=32)
def haz(dur, vel=0.7, de=-0.9, a=0.9, midi=54):
    """El haz que barre la sala: un zumbido con luz que cruza de un lado al otro y pasa por encima de ti a la mitad."""
    rng = _rng("haz", round(dur, 3), de, a, midi)
    n, t = _t(dur)
    x = t / dur
    cerca = np.exp(-((x - 0.5) / 0.17) ** 2)
    f0 = float(hz(midi)) * 2 ** (-0.6 * np.tanh((x - 0.5) * 7) / 12)
    s = sierra(f0 * 0.996, None, 0.1) + sierra(f0 * 1.004, None, 0.6) + 0.6 * sierra(f0 * 2.005, None, 0.3)
    y = filtro_movil(s, 260 + 4200 * cerca, 3.5) * (0.12 + 0.88 * cerca) + 0.5 * filtro_movil(rng.normal(0, 1, n), 900 + 4500 * cerca, 2.0, "bp") * cerca
    pan = np.clip(de + (a - de) * x, -0.95, 0.95)
    e = np.sin(np.pi * np.clip(x, 0, 1)) ** 0.4
    return _salida(np.stack([y * np.sqrt((1 - pan) / 2), y * np.sqrt((1 + pan) / 2)], 1) * e[:, None], vel, 0.05)


@lru_cache(maxsize=32)
def alarma(dur, vel=0.8, midi=66, variante=0):
    """La alarma: dos notas que aúllan, con la bocina saturada."""
    rng = _rng("alarma", round(dur, 3), midi, variante)
    n, t = _t(dur)
    f = float(hz(midi)) * 2 ** (7 / 12 * (0.5 - 0.5 * np.cos(2 * np.pi * 1.35 * t)))
    y = np.tanh(2.0 * (sierra(f, None, 0.0) + 0.6 * sierra(f * 1.007, None, 0.4)))
    y = filtro_movil(y, 900 + 1.8 * f, 2.0, "bp") + 0.35 * y
    return _salida(filtro(y, 7000.0) * np.minimum(1, t / 0.03), vel, 0.05)


@lru_cache(maxsize=2)
def noche(n, semilla, paseos):
    """La noche del palacio, del largo del loop: grillos muy lejos, aire en los corredores y un zumbido que vigila."""
    rng = _rng("noche", semilla, n)
    seg, t = n / SR, np.arange(n) / SR
    y = np.zeros((n, 2))
    for k in range(4):
        f, ritmo, o = rng.uniform(4100, 5200), round(rng.uniform(13, 19) * seg) / seg, _onda(n, paseos + k, rng.random()) ** 2
        canta = np.clip(np.sin(2 * np.pi * ritmo * t), 0, 1) ** 3 * (np.sin(2 * np.pi * round(1.3 * seg + k) / seg * t) > 0.1)
        y += _paneo(np.sin(2 * np.pi * f * t) * filtro(canta, 60.0) * o * 0.35, float(rng.uniform(-0.9, 0.9)))
    aire = np.stack([_movil_bucle(rng.normal(0, 1, n), 210 + 260 * _onda(n, paseos, 0.25 * l), 2.8) for l in range(2)], 1) * (0.3 + 0.7 * _onda(n, paseos)[:, None])
    y = y / (np.std(y) + 1e-9) * 0.5 + aire / np.std(aire)
    f = round(float(hz(42)) * seg) / seg
    y += _paneo((np.sin(2 * np.pi * f * t) + 0.5 * np.sin(4 * np.pi * f * t)) * (0.4 + 0.6 * _onda(n, 2 * paseos + 1)) * 0.6, 0.0)
    return (0.12 * y / (np.sqrt(np.mean(y ** 2)) + 1e-9)).astype(np.float32)


def sint_theremin(p, brillo=0.25):
    """La mirada: una voz eléctrica que no se corta entre nota y nota (resbala) y tiembla cada vez más mientras se queda quieta."""
    def sintetizar(d):
        n = len(d["f"])
        t = np.arange(n) / SR
        f = filtro(d["f"], 9.0)      # la mano tarda en llegar
        f = f * 2 ** ((26 * np.clip((d["desde"] - 0.12) / 0.5, 0, 1) * np.sin(2 * np.pi * 5.6 * t)) / 1200)
        fase = 2 * np.pi * np.cumsum(f) / SR
        y = np.sin(fase) + brillo * np.sin(2 * fase) + 0.5 * brillo * np.sin(3 * fase) + 0.25 * brillo * np.sin(4 * fase)
        e = filtro(d["compuerta"], 14.0)
        return np.tanh(1.1 * y * e * (1 + 0.15 * d["acento"]))
    return sintetizar


# ================================================================ JEFE: la rabia

@lru_cache(maxsize=2)
def _resorte_de_reverb(variante=0):
    """El muelle de un amplificador viejo: ecos muy juntos en los que los graves llegan tarde (por eso hace "pliu")."""
    rng = _rng("muelle", variante)
    n = int(0.62 * SR)
    f = np.fft.rfftfreq(n, 1 / SR)
    y = np.zeros(n)
    for k in range(1, 9):
        vuelta, tarda = 0.034 * k + 0.0007 * variante, 0.011 * k * np.minimum(1, f / 4200) ** 2
        fase = -2 * np.pi * (f * vuelta + np.cumsum(tarda) * (f[1] - f[0]))
        y += np.fft.irfft(np.where((f > 180) & (f < 4600), 1.0, 0.0) * np.exp(1j * fase), n) * (-0.72) ** k * rng.uniform(0.8, 1.1)
    return (y / np.sqrt(np.sum(y ** 2))).astype(np.float32)


@lru_cache(maxsize=512)
def surf(midi, dur, vel=0.8, variante=0):
    """Guitarra de surf: la púa pegada al puente y el muelle mojado. Está pensada para picar la misma nota muy deprisa."""
    x = guitarra_limpia(midi, round(dur + 0.03, 3), vel).astype(np.float64)
    n = len(x) + int(0.5 * SR)
    y = np.zeros((n, 2))
    y[:len(x)] = realce(realce(x, 2900.0, 6.0, 0.8), 380.0, -4.0, 0.8)
    for lado in range(2):
        m = np.fft.irfft(np.fft.rfft(y[:, lado], 2 * n) * np.fft.rfft(_resorte_de_reverb(lado), 2 * n), 2 * n)[:n]
        y[:, lado] = np.tanh(1.6 * (y[:, lado] + 0.42 * m))
    return _salida(y, vel, 0.05)


@lru_cache(maxsize=16)
def mordisco(vel=0.9, variante=0):
    """Una mordida: los dientes que chocan y el gruñido que se queda dentro de la boca."""
    rng = _rng("mordisco", variante)
    n, t = _t(0.52)
    f = 74.0 * 2 ** (rng.uniform(-2, 2) / 12) * (1 + 0.35 * np.exp(-t / 0.05) - 0.20 * t / 0.5)
    s = np.tanh(2.6 * (sierra(f * (1 + 0.05 * filtro(rng.normal(0, 1, n), 70.0) * 6), None, 0.2) + 0.7 * cuadrada(f * 0.5)))
    gru = filtro_movil(s, 1250 * np.exp(-t / 0.13) + 330, 3.2, "bp") + 0.6 * filtro_movil(s, 2500 * np.exp(-t / 0.10) + 800, 3.0, "bp")
    dientes = _modos(rng.uniform(0.96, 1.04) * np.array([1240.0, 2130.0, 3380.0, 5200.0]), [1.0, 0.8, 0.5, 0.3], [70, 95, 130, 180], n, rng) + _ruido(rng, n, [1500.0, 8000.0]) * np.exp(-t / 0.003)
    y = 1.1 * gru / np.max(np.abs(gru)) * np.exp(-t / 0.19) + 0.9 * dientes / np.max(np.abs(dientes))
    return _salida(y, vel, 0.05)


@lru_cache(maxsize=32)
def espuma(vel=0.6, variante=0, dur=0.16):
    """Espuma en los dientes: burbujas mínimas que revientan todas a la vez."""
    rng = _rng("espuma", variante, round(dur, 3))
    n, t = _t(dur + 0.04)
    y = np.zeros(n)
    for _ in range(int(90 * dur) + 6):
        i, f = int(rng.uniform(0, dur) * SR), rng.uniform(2300, 7800)
        m = min(n - i, int(0.012 * SR))
        u = np.arange(m) / SR
        y[i:i + m] += np.sin(2 * np.pi * (f * u + 9000 * u * u)) * np.exp(-u / 0.0022) * rng.uniform(0.2, 1.0)
    return _salida(y + 0.25 * _ruido(rng, n, [3500.0, 11000.0]) * np.exp(-t / (0.5 * dur)), vel, 0.02)


@lru_cache(maxsize=2)
def fiebre(n, semilla, jadeos, olas):
    """El cuerpo con fiebre, del largo del loop: un jadeo que no descansa ('jadeos' por loop) y los nervios que zumban por olas."""
    rng = _rng("fiebre", semilla, n)
    seg, t = n / SR, np.arange(n) / SR
    fase = (jadeos * t / seg) % 1.0
    entra, sale = np.sin(np.pi * np.clip(fase / 0.42, 0, 1)) ** 1.5, np.sin(np.pi * np.clip((fase - 0.48) / 0.40, 0, 1)) ** 1.2
    aire = np.stack([_movil_bucle(rng.normal(0, 1, n), 1500 * entra + 780 * sale + 420, 2.4) for _ in range(2)], 1)
    y = aire / np.std(aire) * (0.45 * entra + 0.9 * sale)[:, None] * (0.45 + 0.55 * _onda(n, olas))[:, None]
    for k, midi in enumerate((40, 46, 52)):
        f = round(float(hz(midi)) * seg) / seg
        z = np.sign(np.sin(2 * np.pi * f * t)) * np.clip(np.sin(2 * np.pi * round(seg * (23 + 6 * k)) / seg * t), 0, 1) ** 4
        z = filtro(np.concatenate([z[-SR:], z]), [350.0, 3200.0], "bandpass")[SR:]
        y += _paneo(z / np.std(z) * 0.5 * _onda(n, olas + k + 1, 0.3 * k) ** 2, (-0.7, 0.0, 0.7)[k])
    y = np.tanh(0.30 * y / np.std(y))
    return (0.12 * y / (np.sqrt(np.mean(y ** 2)) + 1e-9)).astype(np.float32)


INVENTARIO = {
    "surf": ("Jefe nervioso", "emulación de una guitarra de surf con reverb de muelle", "la mano derecha pica siempre igual de firme"),
    "mordisco": ("Jefe nervioso", "mordida y gruñido", "inventado"),
    "espuma": ("Jefe nervioso", "espuma", "inventado"),
    "fiebre": ("Jefe nervioso", "jadeo y nervios", "inventado"),
    "arpegiador": ("Cerebro", "arpegio de sintetizador", "sintetizador"),
    "organo_magico": ("Cerebro", "emulación de un órgano eléctrico con altavoz giratorio", "el altavoz siempre gira a la misma velocidad"),
    "armonico": ("Cerebro", "emulación de armónicos de guitarra", "no se oye la mano"),
    "coro_digital": ("Cerebro y otros", "coro sintetizado", "vocales sin palabras; se nota que es una máquina, a propósito"),
    "runa": ("Cerebro", "runa de piedra", "inventado"),
    "torre": ("Cerebro", "la torre por dentro", "inventado"),
    "caja_musica": ("Hipocampo", "emulación de una caja de música en una cinta vieja", "todas las lengüetas son iguales"),
    "guitarra_al_reves": ("Hipocampo", "guitarra al revés", "es la guitarra limpia invertida"),
    "voz_eterea": ("Hipocampo", "voz sin palabras", "no respira ni pronuncia"),
    "pagina": ("Hipocampo", "página", "inventado"),
    "cinta": ("Hipocampo", "cinta gastada", "inventado"),
    "guitarra_tremolo": ("Ojo", "emulación de guitarra barítono con trémolo", "el trémolo es del amplificador, no de la mano"),
    "pupila": ("Ojo", "sintetizador que abre y cierra", "sintetizador"),
    "contrabajo": ("Ojo", "emulación del contrabajo pellizcado", "sin el golpe de la cuerda contra el mástil"),
    "escobilla": ("Ojo", "emulación de escobillas", "el arrastre no sigue la mano"),
    "chasquido": ("Ojo", "chasquido de dedos", "inventado"),
    "reloj": ("Ojo", "reloj", "inventado"),
    "haz": ("Ojo", "el haz que barre", "inventado"),
    "alarma": ("Ojo", "alarma", "inventado"),
    "noche": ("Ojo", "noche de palacio", "inventado"),
    "sint_theremin": ("Ojo", "emulación de un theremin", "la afinación llega siempre a su sitio"),
}
