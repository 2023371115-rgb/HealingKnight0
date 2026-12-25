"""
INSTRUMENTOS de los mundos de Healing Knight (dirección musical v1).

Todo es síntesis: aquí NO hay ninguna muestra grabada. Los que llevan nombre de un instrumento real (trompeta, trombón,
clarinete, guitarra…) son EMULACIONES: imitan cómo se comporta el sonido del instrumento (qué armónicos tiene, cómo
entran, cómo se apagan), no una sierra filtrada con ese nombre. INVENTARIO, al final, dice qué es cada uno y dónde falla.

Cómo se usan:
  - Con tono: instrumento(midi, dur, vel). 'dur' es lo que dura la nota en segundos; la salida (release) va aparte.
  - vel (0 a 1) cambia el volumen Y el timbre: más fuerte es también más brillante.
  - Golpes: instrumento(vel, variante). La variante cambia el golpe, para no repetir siempre la misma muestra.
  - Devuelven float32 mono o estéreo, con pico de 0.95 como mucho y el mismo volumen a vel = 1 (ver nivelar).
  - Ningún armónico se genera por encima de 17.5 kHz y las distorsiones fuertes se calculan a 2 o 4 veces la frecuencia de
    muestreo: así no aparecen notas falsas (aliasing).
  - Las semillas son fijas: el mismo pedido da siempre las mismas muestras.
Los que ya existían en generar_musica_adaptativa.py (flauta, metal, bombo, caja, burbuja, zap…) se siguen usando de allí.
"""
import zlib
from functools import lru_cache

import numpy as np
from scipy.signal import lfilter, resample_poly, sosfilt

from generar_musica_adaptativa import SR, _sos, cuadrada, filtro, filtro_movil, hz, sierra

TOPE = 17500.0        # Hz: por encima no se genera nada
RMS_REF = 0.2         # volumen de los 50 ms más fuertes de cualquier instrumento a vel = 1


# ================================================================ herramientas

def _rng(*x):
    return np.random.default_rng(zlib.crc32(repr(x).encode()))


def nivelar(x, rms=RMS_REF, ventana=0.05, pico=0.95):
    """El mismo volumen para todos: los 50 ms más fuertes quedan al mismo RMS y el pico nunca pasa de 0.95."""
    p = np.square(x, dtype=np.float64)
    p = p if x.ndim == 1 else p.mean(axis=1)
    w = min(int(ventana * SR), len(p))
    s = np.concatenate([[0.0], np.cumsum(p)])
    fuerte = np.sqrt(max(np.max(s[w:] - s[:-w]) / w, 1e-14))
    return x * min(rms / fuerte, pico / max(np.max(np.abs(x)), 1e-9))


def _salida(x, vel, fundido=0.004):
    """Volumen por velocidad, y que nada empiece ni termine en un salto: 0.4 ms para entrar y 'fundido' para salir."""
    m, e = min(len(x), int(fundido * SR)), int(0.0004 * SR)
    w = np.ones(len(x))
    w[:e] = np.linspace(0, 1, e)
    w[-m:] = np.linspace(1, 0, m)
    y = nivelar(x) * vel ** 1.3
    return (y * (w if x.ndim == 1 else w[:, None])).astype(np.float32)


def _lento(rng, t, cada, cuanto):
    """Vaivén irregular y suave (un punto al azar cada 'cada' segundos): lo que evita que una nota suene a máquina."""
    m = int(t[-1] / cada) + 3
    return np.interp(t, np.arange(m) * cada, rng.normal(0, cuanto, m))


def _armonicos(f, tabla, tc):
    """Síntesis aditiva. f: Hz por muestra. tabla[h][k]: amplitud del armónico h + 1 en el instante tc[k]."""
    t = np.arange(len(f)) / SR
    fase = 2 * np.pi * np.cumsum(f) / SR
    y = np.zeros(len(f))
    for h, a in enumerate(tabla, 1):
        if np.max(a) > 1e-4:
            y += np.interp(t, tc, a) * np.sin(h * fase)
    return y


def _modos(f, a, d, n, rng):
    """Suma de modos que se apagan (una lámina, un tubo, un vidrio): frecuencia, fuerza y caída (1/s) de cada uno."""
    t = np.arange(n) / SR
    y = np.zeros(n)
    for fk, ak, dk in zip(f, a, d):
        if fk < TOPE:
            m = min(n, int(9.0 / dk * SR) + 1)
            y[:m] += ak * np.exp(-dk * t[:m]) * np.sin(2 * np.pi * fk * t[:m] + rng.uniform(0, 2 * np.pi))
    return y


def realce(x, f, db, q=1.0, sr=SR):
    """Ecualizador de campana (sube o baja 'db' alrededor de f)."""
    A, w = 10 ** (db / 40), 2 * np.pi * f / sr
    s = np.sin(w) / (2 * q)
    b, a = np.array([1 + s * A, -2 * np.cos(w), 1 - s * A]), np.array([1 + s / A, -2 * np.cos(w), 1 - s / A])
    return lfilter(b / a[0], a / a[0], x, axis=0)


def _paneo(x, pan):
    return np.stack([x * np.sqrt((1 - pan) / 2), x * np.sqrt((1 + pan) / 2)], 1)


def _seccion(uno, jugadores, ancho, rng):
    """Varios músicos tocando lo mismo: uno lleva la voz y los demás entran un poco después, afinan distinto y están en su
    sitio. Van más bajo que el primero: dos iguales y desafinados se anulan a ratos y la nota se queda sin cuerpo."""
    y = None
    for k in range(jugadores):
        p = uno(k, 0.0 if k == 0 else float(rng.uniform(-6, 6))) * (1.0 if k == 0 else 0.6)
        d = 0 if k == 0 else int(rng.uniform(0.004, 0.016) * SR)
        if y is None:
            y = np.zeros((len(p) + int(0.02 * SR), 2))
        y[d:d + len(p)] += _paneo(p, 0.0 if k == 0 else ancho * (1 if k % 2 else -1))
    return y


def _ruido(rng, n, banda, tipo="bandpass", orden=2):
    return filtro(rng.normal(0, 1, n), banda, tipo, orden)


# ================================================================ viento-metal (Tráquea)
# Lo que hace que un metal suene a metal: la campana casi no deja salir los graves, y al soplar más fuerte los armónicos
# altos crecen mucho más que los bajos. Por eso el brillo sigue a la envolvente de cada nota.

VIENTO_METAL = {
    # campana: Hz desde donde la campana radia bien · suave / fuerte: hasta dónde llega el brillo · golpe: acento del ataque
    "trompeta": dict(campana=950.0, suave=950.0, fuerte=4300.0, pendiente=3.2, ataque=0.020, golpe=0.50, cuerpo=0.80,
                     arrastre=30.0, vibrato=(5.4, 11.0, 0.32), salida=0.07, aire=0.010),
    "trombon": dict(campana=400.0, suave=420.0, fuerte=2000.0, pendiente=3.0, ataque=0.045, golpe=0.18, cuerpo=0.88,
                    arrastre=60.0, vibrato=(4.6, 9.0, 0.5), salida=0.11, aire=0.012),
    "tuba": dict(campana=170.0, suave=220.0, fuerte=900.0, pendiente=2.7, ataque=0.060, golpe=0.12, cuerpo=0.92,
                 arrastre=40.0, vibrato=(0.0, 0.0, 1.0), salida=0.14, aire=0.014),
}


def _soplado(tipo, midi, dur, vel, jugador, cents, crece):
    p = VIENTO_METAL[tipo]
    rng = _rng(tipo, midi, round(dur, 3), round(vel, 2), jugador)
    total = dur + 2.2 * p["salida"]
    t = np.arange(max(64, int(total * SR))) / SR
    tc = np.arange(0, total + 0.006, 0.003)
    at = min(p["ataque"] * (1.5 - 0.6 * vel), dur * 0.5)
    e = 1 - np.exp(-2.5 * (tc / at) ** 1.3)
    e *= p["cuerpo"] + (1 - p["cuerpo"]) * np.exp(-np.maximum(0, tc - at) / 0.11)
    e *= 1 + p["golpe"] * vel * np.exp(-(((tc - 1.2 * at) / 0.028) ** 2))
    if crece:      # respiración: crece > 0 se hincha hasta el final, crece < 0 se desinfla
        x = np.clip(tc / dur, 0, 1)
        e *= (1 - crece) + crece * x ** 1.5 if crece > 0 else 1 + crece * x ** 0.8
    e *= np.where(tc < dur, 1.0, np.exp(-np.maximum(0, tc - dur) / (p["salida"] / 3)))
    corte = p["suave"] + (p["fuerte"] - p["suave"]) * (vel * np.clip(e, 0, 1.4)) ** 1.4
    vh, vc, vr = p["vibrato"]
    desvio = cents - p["arrastre"] * np.exp(-t / 0.022) + _lento(rng, t, 0.09, 2.0)
    desvio = desvio + vc * np.sin(2 * np.pi * vh * t) * np.clip((t - vr) / 0.3, 0, 1)
    f0 = float(hz(midi))
    f = f0 * 2 ** (desvio / 1200)
    tabla = []
    for h in range(1, min(int(TOPE / f0), 48) + 1):
        fh = h * f0
        radia = (fh / p["campana"]) / np.sqrt(1 + (fh / p["campana"]) ** 2)
        tabla.append(np.maximum(0, e * radia / (1 + (fh / corte) ** p["pendiente"]) * (1 + _lento(rng, tc, 0.12, 0.08))))
    y = _armonicos(f, tabla, tc)
    fuerte = np.sqrt(np.mean(y ** 2)) + 1e-9
    banda = [p["campana"] * 0.7, min(p["campana"] * 5, 12000.0)]
    ruido = _ruido(rng, len(t), banda)
    y = y + ruido * fuerte * (0.9 * vel * np.exp(-t / 0.012) + p["aire"] * 6 * np.interp(t, tc, e))
    return y


@lru_cache(maxsize=512)
def trompeta(midi, dur, vel=0.9, jugadores=2, crece=0.0):
    """Trompeta (emulación aditiva). Ataque marcado y brillo que sube con la fuerza. Registro útil: Fa#3 a Re6 (54-86)."""
    rng = _rng("sec trompeta", midi, round(dur, 3), jugadores)
    return _salida(_seccion(lambda k, c: _soplado("trompeta", midi, dur, vel, k, c, crece), jugadores, 0.35, rng), vel)


@lru_cache(maxsize=512)
def trombon(midi, dur, vel=0.85, jugadores=3, crece=0.0):
    """Sección de trombones (emulación aditiva). Ancho, redondo y grave, con un arrastre de vara al entrar. Mi2 a Sib4 (40-70)."""
    rng = _rng("sec trombon", midi, round(dur, 3), jugadores)
    return _salida(_seccion(lambda k, c: _soplado("trombon", midi, dur, vel, k, c, crece), jugadores, 0.55, rng), vel)


@lru_cache(maxsize=512)
def tuba(midi, dur, vel=0.85, crece=0.0):
    """Tuba / trombón contrabajo (emulación aditiva), con un refuerzo del fundamental para que mueva aire en el bajo. 28-55."""
    y = _soplado("tuba", midi, dur, vel, 0, 0.0, crece)
    t = np.arange(len(y)) / SR
    cuerpo = np.clip(t / 0.05, 0, 1) * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.045))
    y = y / (np.sqrt(np.mean(y ** 2)) + 1e-9) + 0.9 * np.sin(2 * np.pi * float(hz(midi)) * t) * cuerpo
    return _salida(y, vel)


@lru_cache(maxsize=512)
def clarinete(midi, dur, vel=0.8, crece=0.0):
    """Clarinete (emulación aditiva): casi solo armónicos impares abajo, que se emparejan arriba de ~2.4 kHz; ataque suave
    y sin vibrato. Registro útil: Re3 a Sol6 (50-91)."""
    rng = _rng("clarinete", midi, round(dur, 3), round(vel, 2))
    sal = 0.06
    total = dur + 2.2 * sal
    t = np.arange(max(64, int(total * SR))) / SR
    tc = np.arange(0, total + 0.006, 0.003)
    at = min(0.045 * (1.4 - 0.5 * vel), dur * 0.5)
    e = 0.5 - 0.5 * np.cos(np.pi * np.clip(tc / at, 0, 1))
    e *= 0.93 + 0.07 * np.sin(np.pi * np.clip(tc / dur, 0, 1))
    if crece:
        x = np.clip(tc / dur, 0, 1)
        e *= (1 - crece) + crece * x ** 1.3 if crece > 0 else 1 + crece * x
    e *= np.where(tc < dur, 1.0, np.exp(-np.maximum(0, tc - dur) / (sal / 3)))
    corte = 1200 + 2800 * (vel * np.clip(e, 0, 1.2)) ** 1.2
    f0 = float(hz(midi))
    f = f0 * 2 ** ((_lento(rng, t, 0.12, 1.6) - 14 * np.exp(-t / 0.018)) / 1200)
    tabla = []
    for h in range(1, min(int(TOPE / f0), 40) + 1):
        fh = h * f0
        par = 0.035 + 0.55 / (1 + np.exp(-(fh - 2400) / 450)) + (0.10 if midi >= 71 else 0.0)
        tabla.append(np.maximum(0, (1.0 if h % 2 else par) / h ** 0.75 / (1 + (fh / corte) ** 3) * e * (1 + _lento(rng, tc, 0.15, 0.05))))
    y = _armonicos(f, tabla, tc)
    fuerte = np.sqrt(np.mean(y ** 2)) + 1e-9
    y = y + _ruido(rng, len(t), [1800.0, 7000.0]) * fuerte * (0.10 * np.exp(-t / 0.02) + 0.018 * np.interp(t, tc, e))
    return _salida(y, vel)


# ================================================================ cuerdas (Médula)
# Una cuerda pulsada: cada parcial se apaga por su cuenta (los agudos antes), la rigidez los sube un poco de afinación y
# la púa y la pastilla borran los que tienen un nodo justo ahí.

def _cuerda(midi, dur, vel, rng, pua, pastilla, tope, caida, aguda, rigidez, apagado=0.0, vibra=0.0, desde=0.0, cents=0.0, salida=0.03):
    n = max(64, int((dur + 4 * salida) * SR))
    t = np.arange(n) / SR
    f0 = float(hz(midi))
    desvio = cents + 9 * vel * np.exp(-t / 0.05) + desde * np.exp(-t / 0.04)
    desvio = desvio + vibra * np.sin(2 * np.pi * 5.6 * t) * np.clip((t - 0.2) / 0.3, 0, 1)
    fase = 2 * np.pi * np.cumsum(f0 * 2 ** (desvio / 1200)) / SR
    y = np.zeros(n)
    for h in range(1, 80):
        r = h * np.sqrt(1 + rigidez * h * h)
        fh = r * f0
        if fh > min(2.4 * tope, TOPE):
            break
        a = abs(np.sin(np.pi * h * pua)) / h ** (1.0 + 0.6 * (1 - vel)) * (0.2 + 0.8 * abs(np.sin(np.pi * h * pastilla)))
        a /= np.sqrt(1 + (fh / tope) ** 4)
        d = caida + aguda * (fh / 1000) ** 1.4 + apagado * (6 + fh / 150)
        m = min(n, int(9.0 / d * SR) + 1)
        y[:m] += a * np.exp(-d * t[:m]) * np.sin(r * fase[:m] + rng.uniform(-0.6, 0.6))
    y /= np.max(np.abs(y)) + 1e-9
    y = y + _ruido(rng, n, [1500.0, 7000.0]) * np.exp(-t / 0.003) * 0.16 * vel
    return y * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / salida))


def _amplificador(x, ganancia):
    """Previo de válvulas (dos etapas, la primera asimétrica) y caja de guitarra: corta abajo de 90 Hz y arriba de 5 kHz."""
    S = 4 * SR
    y = resample_poly(x, 4, 1)
    y = sosfilt(_sos_en(110.0, "highpass", 1, S), y) * ganancia
    y = np.tanh(y + 0.22) - np.tanh(0.22)
    y = sosfilt(_sos_en(6500.0, "lowpass", 1, S), y)
    y = resample_poly(np.tanh(2.4 * y), 1, 4)[:len(x)]
    y = filtro(filtro(y, 88.0, "highpass"), 5000.0, orden=4)
    return realce(realce(realce(y, 2500.0, 5.5, 1.0), 430.0, -5.0, 0.8), 115.0, 2.5, 0.9)


def _sos_en(corte, tipo, orden, sr):
    from scipy.signal import butter
    return butter(orden, corte, fs=sr, btype=tipo, output="sos")


@lru_cache(maxsize=768)
def guitarra_distorsionada(midi, dur, vel=0.9, acorde=(0,), vibra=0.0, desde=0.0, tomas=1, lado=0.0):
    """Guitarra eléctrica distorsionada (emulación). acorde: semitonos que suenan juntos: (0, 7, 12) = acorde de potencia,
    (0, -5) = la nota con su cuarta debajo, que es como se tocan los riffs. Dentro del amplificador las cuerdas se mezclan y
    aparece el gruñido; una nota sola, en cambio, se parece más a un violín eléctrico.
    vibra: vibrato en centésimas; desde: estira la cuerda desde ese desvío (bend). tomas=2: doblada a izquierda y derecha.
    Registro útil: Mi2 a Mi6 (40-88)."""
    gana, cae, cae_agudo = (12.0, 1.0, 1.5) if len(acorde) == 1 else (24.0, 0.45, 0.8) if len(acorde) == 2 else (16.0, 0.45, 0.8)
    pistas = []
    for k in range(tomas):
        rng = _rng("dist", midi, round(dur, 3), round(vel, 2), acorde, k)
        x = sum((1.0 if s >= 0 else 0.75) * _cuerda(midi + s, dur, vel, rng, 0.11 + 0.02 * k, 0.09, 5200.0, cae, cae_agudo, 7e-5,
                                                    vibra=vibra,
                                                   desde=desde, cents=float(rng.uniform(-3, 3)) * k) for s in acorde)
        pistas.append(_amplificador(x / len(acorde) ** 0.5, gana))
    y = _paneo(pistas[0], lado) if tomas == 1 else np.stack(pistas[:2], 1)
    return _salida(y, vel)


@lru_cache(maxsize=512)
def guitarra_apagada(midi, dur=0.12, vel=0.9, acorde=(0, 7), lado=0.0, variante=0):
    """Guitarra distorsionada con la palma sobre las cuerdas (palm mute, emulación): golpe corto, grave y con mordida."""
    rng = _rng("pm", midi, round(dur, 3), round(vel, 2), acorde, variante)
    x = sum(_cuerda(midi + s, dur, vel, rng, 0.08 + 0.015 * (variante % 3), 0.09, 3800.0, 5.0, 1.0, 7e-5, apagado=1.0,
                    cents=float(rng.uniform(-4, 4)), salida=0.012) for s in acorde)
    y = _amplificador(x / len(acorde) ** 0.5, 13.0)
    return _salida(_paneo(realce(y, 130.0, 4.0, 0.8), lado), vel)


@lru_cache(maxsize=768)
def guitarra_limpia(midi, dur, vel=0.75, hinchada=0.0):
    """Guitarra eléctrica limpia (emulación) con un chorus suave. hinchada: segundos que tarda en aparecer (pedal de volumen).
    Registro útil: Mi2 a Mi6 (40-88)."""
    rng = _rng("limpia", midi, round(dur, 3), round(vel, 2))
    x = _cuerda(midi, dur, vel, rng, 0.17, 0.24, 4200.0, 0.75, 1.1, 6e-5, salida=0.06)
    x = np.tanh(1.3 * realce(x, 3300.0, 5.0, 1.1))
    n = len(x)
    t = np.arange(n) / SR
    if hinchada:
        x = x * np.clip(t / hinchada, 0, 1) ** 1.5
    lados = []
    for giro in (0.0, 0.5):      # chorus: una copia que se atrasa y se adelanta, al revés en cada oído
        atraso = (0.011 + 0.0022 * np.sin(2 * np.pi * (0.65 * t + giro))) * SR
        lados.append(x + 0.55 * np.interp(np.arange(n) - atraso, np.arange(n), x, left=0.0))
    return _salida(np.stack(lados, 1), vel)


@lru_cache(maxsize=768)
def bajo_electrico(midi, dur, vel=0.85):
    """Bajo eléctrico con púa (emulación): cuerda gruesa, el roce contra los trastes y un amplificador apretado, que es lo
    que lo separa de un bajo de sintetizador. Los graves de verdad los pone aparte el sub. Mi1 a Sol3 (28-55)."""
    rng = _rng("bajo", midi, round(dur, 3), round(vel, 2))
    x = _cuerda(midi, dur, vel, rng, 0.09, 0.13, 6000.0, 0.55, 2.0, 3e-5, salida=0.025)
    x += 0.3 * vel * _modos(np.array([1870.0, 2930.0, 4100.0]) * rng.uniform(0.97, 1.03, 3), [1.0, 0.7, 0.4], [90, 120, 160], len(x), rng)
    y = resample_poly(np.tanh(6.0 * resample_poly(x, 4, 1)), 1, 4)[:len(x)]
    return _salida(realce(filtro(y, 6000.0), 750.0, 3.0, 0.9), vel)


# La batería de la banda: tocada en una sala, no de caja de ritmos. Cada golpe es un poco distinto del anterior.

@lru_cache(maxsize=64)
def bombo_banda(vel=0.95, variante=0):
    """Bombo acústico: el mazo que pega (clic), el parche que cede y la caja de madera."""
    rng = _rng("bombo banda", variante)
    n = int(0.32 * SR)
    t = np.arange(n) / SR
    y = np.sin(2 * np.pi * np.cumsum(56 + 62 * np.exp(-t / 0.016)) / SR) * np.exp(-t * 13)
    y += _modos(np.array([92.0, 141.0, 218.0]) * rng.uniform(0.985, 1.015, 3), [0.35, 0.22, 0.14], [18, 24, 32], n, rng)
    y += _ruido(rng, n, [1800.0, 5200.0]) * np.exp(-t / 0.0035) * (0.5 + 1.1 * vel)
    y += _ruido(rng, n, 420.0, "lowpass") * np.exp(-t / 0.02) * 0.9
    return _salida(np.tanh(1.5 * y), vel)


@lru_cache(maxsize=64)
def caja_banda(vel=0.9, variante=0):
    """Caja acústica: dos parches afinados distinto, los bordones que vibran detrás y un poco de sala. Los golpes suaves
    (fantasma) son casi solo bordón."""
    rng = _rng("caja banda", variante)
    n = int(0.36 * SR)
    t = np.arange(n) / SR
    f = np.array([196.0, 287.0, 366.0, 452.0, 561.0, 703.0]) * rng.uniform(0.99, 1.01, 6)
    y = _modos(f, np.array([1.0, 0.75, 0.5, 0.4, 0.3, 0.2]) * (0.35 + 0.65 * vel), [19, 24, 28, 33, 39, 46], n,
               rng) * (1 + 0.4 * np.exp(-t / 0.01))
    bordon = _ruido(rng, n, [1700.0, 9500.0]) * (np.exp(-t / 0.045) + 0.35 * np.exp(-t / 0.13)) * (1 - np.exp(-t / 0.0012))
    y += 2.1 * bordon + 1.6 * vel * _ruido(rng, n, [2500.0, 8000.0]) * np.exp(-t / 0.002)
    sala = np.zeros(n)
    for _ in range(14):
        i = int(rng.uniform(0.008, 0.07) * SR)
        sala[i:] += rng.choice([-1, 1]) * np.exp(-i / SR / 0.05) * y[:n - i]
    return _salida(np.tanh(0.75 * (y + 0.16 * filtro(sala, 5200.0))), vel)


@lru_cache(maxsize=64)
def plato_banda(tipo="cerrado", vel=0.7, variante=0):
    """Platos de bronce: cientos de parciales sin orden, que es lo que los separa del plato de caja de ritmos."""
    dur, grave, cae, ruido, cuantos = {"cerrado": (0.10, 3200, 52, 0.7, 90), "abierto": (0.55, 2600, 7, 0.45, 140),
                                       "ride": (1.1, 1700, 3.4, 0.16, 160),
                                       "golpe": (2.2, 900, 2.1, 0.5, 200)}[tipo]
    rng = _rng("plato banda", tipo, variante % 4)
    n = int(dur * SR)
    t = np.arange(n) / SR
    f = np.exp(rng.uniform(np.log(grave), np.log(14500), cuantos))
    y = _modos(f, rng.uniform(0.3, 1, cuantos) / (1 + (f / (5200 + 5000 * vel)) ** 3),
               cae * (0.6 + f / 9000 * rng.uniform(0.6, 1.4, cuantos)), n, rng) / cuantos ** 0.5
    y += ruido * _ruido(rng, n, [grave * 1.3, 13000.0]) * np.exp(-t * cae * 1.2)
    if tipo == "ride":
        y += 0.5 * vel * _modos(np.array([2870.0, 4130.0, 5320.0]), [1.0, 0.7, 0.5], [26, 34, 40], n, rng)
    return _salida(y * np.minimum(1, t / 0.0008), vel, 0.02)


# ================================================================ metal, chatarra y víscera (Estómago)

@lru_cache(maxsize=64)
def lamina(vel=0.9, variante=0, dur=1.6):
    """Golpe a una lámina de metal que se bambolea: decenas de modos sin armonía; los agudos florecen después del golpe."""
    rng = _rng("lamina", variante)
    n = int(dur * SR)
    t = np.arange(n) / SR
    k = np.arange(70)
    f = np.minimum(95 * (k + 1) ** 1.12 * rng.uniform(0.96, 1.04, 70), 12000)
    a = rng.uniform(0.4, 1.0, 70) / (1 + (f / (1500 + 3500 * vel)) ** 1.6)
    d = 1.6 + f / 2300 * rng.uniform(0.7, 1.3, 70)
    y = np.zeros(n)
    for g, sel in enumerate((f < 700, (f >= 700) & (f < 2600), f >= 2600)):
        bambolea = 1 + (0.18 + 0.12 * g) * np.sin(2 * np.pi * (5.2 + 1.3 * g + 0.2 * variante) * t + rng.uniform(0, 6))
        florece = 1 - np.exp(-t / (0.001 + 0.009 * g))
        y += _modos(f[sel], a[sel], d[sel], n, rng) * bambolea * florece
    y += _ruido(rng, n, [900.0, 7000.0]) * np.exp(-t / 0.006) * 1.5 * vel
    return _salida(np.tanh(0.35 * y), vel)


@lru_cache(maxsize=64)
def yunque(midi, vel=0.9, variante=0, dur=1.0):
    """Yunque / tubo macizo afinado: el modo principal en la nota y los demás donde caen en una barra de hierro."""
    rng = _rng("yunque", midi, variante)
    n = int(dur * SR)
    t = np.arange(n) / SR
    f0 = float(hz(midi))
    r = np.array([1.0, 1.51, 2.76, 3.98, 5.40, 7.12, 8.93]) * rng.uniform(0.997, 1.003, 7)
    a = np.array([1.0, 0.35, 0.8, 0.35, 0.55, 0.25, 0.3]) * np.array([1, 1, 1, vel, vel, vel, vel])
    d = np.array([3.2, 4.0, 4.5, 6.0, 7.5, 10.0, 13.0])
    y = _modos(np.concatenate([f0 * r, f0 * r * 1.0035]), np.concatenate([a, 0.6 * a]), np.concatenate([d, d * 1.1]), n, rng)
    y += _ruido(rng, n, [2500.0, 9000.0]) * np.exp(-t / 0.0025) * 2.0 * vel
    return _salida(y, vel)


@lru_cache(maxsize=256)
def tubo_hueco(midi, vel=0.85, variante=0):
    """Golpe con la palma en la boca de un tubo: columna de aire cerrada por un lado (solo parciales impares), corta."""
    rng = _rng("tubo", midi, variante)
    n = int(0.42 * SR)
    t = np.arange(n) / SR
    f0 = float(hz(midi)) * (1 + 0.004 * rng.uniform(-1, 1))
    k = np.array([1, 3, 5, 7, 9, 11])
    y = _modos(f0 * k * (1 + 0.004 * k), 1 / k ** (1.4 - 0.5 * vel), 11 + 2.6 * k, n, rng)
    y += _ruido(rng, n, [250.0, 1800.0]) * np.exp(-t / 0.010) * 0.9 * vel
    return _salida(y, vel)


@lru_cache(maxsize=64)
def tambor_hueco(midi=33, vel=0.95, variante=0):
    """Barril vacío: la tapa da el grave, la cavidad lo sostiene y las paredes de chapa zumban un instante."""
    rng = _rng("barril", midi, variante)
    n = int(0.5 * SR)
    t = np.arange(n) / SR
    f0 = float(hz(midi))
    f = f0 * (1 + 1.1 * np.exp(-t / 0.018) * vel)
    y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 11)
    y += _modos(f0 * np.array([1.59, 2.14, 2.65, 3.16]), [0.5, 0.4, 0.25, 0.2], [13, 16, 19, 22], n, rng)
    y += _modos(rng.uniform(0.95, 1.05, 6) * np.array([290, 470, 720, 1090, 1580, 2250]), 0.26 * vel * np.array([1, .9, .8, .6, .5, .4]),
                [12, 14, 17, 21, 26, 32], n, rng)
    y += _ruido(rng, n, 1600.0, "lowpass") * np.exp(-t / 0.005) * 1.4 * vel
    return _salida(np.tanh(1.7 * y), vel)


@lru_cache(maxsize=64)
def chatarra(vel=0.85, variante=0):
    """Golpe seco a un montón de chatarra: modos amontonados que se apagan enseguida, con cuerpo grave. Hace de caja."""
    rng = _rng("chatarra", variante)
    n = int(0.34 * SR)
    t = np.arange(n) / SR
    f = np.exp(rng.uniform(np.log(260), np.log(5200), 18))
    y = _modos(f, rng.uniform(0.4, 1, 18) / (1 + f / (1800 + 3000 * vel)), rng.uniform(16, 42, 18), n, rng)
    y += _ruido(rng, n, [700.0, 6500.0]) * np.exp(-t * 26) * 1.3
    y += 1.6 * np.sin(2 * np.pi * (150 * t + 60 * (1 - np.exp(-t * 45)) / 45)) * np.exp(-t * 20)
    return _salida(np.tanh(0.8 * y), vel)


@lru_cache(maxsize=64)
def cadena(vel=0.7, variante=0, dur=0.32):
    """Cadena que cae o se arrastra: una lluvia de eslabones, cada uno un tintineo agudo muy corto."""
    rng = _rng("cadena", variante, round(dur, 3))
    n = int((dur + 0.08) * SR)
    t = np.arange(n) / SR
    y = np.zeros(n)
    golpes = np.sort(dur * rng.beta(1.1, 1.8, int(130 * dur)))
    for i in golpes:
        a = int(i * SR)
        m = min(n - a, int(0.05 * SR))
        tt = t[:m]
        f = np.exp(rng.uniform(np.log(2100), np.log(8800), 3))
        y[a:a + m] += rng.uniform(0.25, 1.0) * sum(np.sin(2 * np.pi * fk * tt + rng.uniform(0, 6)) * np.exp(-tt * rng.uniform(70,
                170)) for fk in f)
    return _salida(filtro(y, 1700.0, "highpass"), vel)


@lru_cache(maxsize=64)
def chapoteo(vel=0.6, variante=0):
    """Golpe húmedo: una palmada en algo blando y lleno de líquido. Es la parte de carne entre tanto metal."""
    rng = _rng("chapoteo", variante)
    n = int(0.24 * SR)
    t = np.arange(n) / SR
    sube = 260 + (900 + 500 * vel) * (1 - np.exp(-t / 0.035)) * (1 + 0.08 * (variante % 4))
    y = filtro_movil(rng.normal(0, 1, n), sube, 3.5, "bp") * np.exp(-t * 24) * np.minimum(1, t / 0.003)
    for _ in range(3):
        b = _burbuja(rng.uniform(230, 700), rng.uniform(0.3, 0.8), 0.25, rng)
        i = int(rng.uniform(0.0, 0.07) * SR)
        m = min(len(b), n - i)
        y[i:i + m] += b[:m]
    return _salida(np.tanh(1.3 * y), vel)


@lru_cache(maxsize=32)
def presion(dur, vel=0.9, variante=0):
    """Presión que se acumula: un silbido que sube y un quejido grave que se tensa, hasta que se suelta."""
    rng = _rng("presion", round(dur, 3), variante)
    n = int(dur * SR)
    x = np.arange(n) / n
    y = filtro_movil(rng.normal(0, 1, n), 450 * 11 ** x, 2.2, "bp") * x ** 1.8
    quejido = sierra(float(hz(26)) * (1 + 0.9 * x ** 2) * (1 + 0.02 * np.sin(2 * np.pi * 7 * x * dur)))
    y += 0.7 * filtro_movil(quejido, 180 + 700 * x ** 2, 4.0, "bp") * x ** 1.3
    return _salida(np.tanh(1.4 * y / (np.max(np.abs(y)) + 1e-9)), vel)


def _burbuja(f0, vel, sube, rng):
    """Una burbuja de aire en un líquido (modelo de Minnaert / van den Doel): un seno que sube mientras se apaga; las
    grandes son graves y duran más."""
    r = 3.0 / f0                                          # radio en metros
    d = 0.13 / r + 0.0072 * r ** -1.5
    n = int(min(0.4, 7.0 / d) * SR)
    t = np.arange(n) / SR
    fase = 2 * np.pi * f0 * (t + sube * d * t * t / 2)
    return vel * np.sin(fase) * np.exp(-d * t) * np.minimum(1, t / 0.0015)


def lluvia_burbujas(n, semilla, cuantas, grave, agudo, sube=0.12, racimo=4, abre=0.9):
    """Textura del largo del loop: racimos de burbujas repartidos al azar, en estéreo y dando la vuelta al loop."""
    rng = _rng("burbujas", semilla)
    y = np.zeros((n, 2), np.float64)
    puestas = 0
    while puestas < cuantas:
        ini, pan = rng.integers(0, n), rng.uniform(-abre, abre)
        base = np.exp(rng.uniform(np.log(grave), np.log(agudo)))
        for _ in range(int(rng.integers(1, racimo + 1))):
            x = _burbuja(base * rng.uniform(0.8, 1.35), rng.uniform(0.2, 1.0), sube * rng.uniform(0.3, 1.6), rng)
            idx = (ini + np.arange(len(x))) % n
            y[idx] += _paneo(x, float(np.clip(pan + rng.uniform(-0.15, 0.15), -1, 1)))
            ini += int(rng.uniform(0.02, 0.11) * SR)
            puestas += 1
    return nivelar(y).astype(np.float32)


def _movil_bucle(x, corte, q, tipo="bp"):
    """filtro_movil para algo que dura todo el loop: se calienta con el último segundo y así empata al dar la vuelta."""
    m = SR
    q = np.broadcast_to(np.asarray(q, dtype=float), (len(x),))
    return filtro_movil(np.concatenate([x[-m:], x]), np.concatenate([corte[-m:], corte]), np.concatenate([q[-m:], q]), tipo)[m:]


def _onda(n, ciclos, fase=0.0):
    """0..1 que va y viene 'ciclos' veces en el loop (enteros: empata)."""
    return 0.5 - 0.5 * np.cos(2 * np.pi * (ciclos * np.arange(n) / n + fase))


@lru_cache(maxsize=16)
def burbujeo(dur, vel=0.9, variante=0):
    """Burbujas que se juntan y suben: cada vez más seguidas y más agudas. Termina en lo más alto."""
    rng = _rng("burbujeo", round(dur, 3), variante)
    n = int(dur * SR)
    y = np.zeros((n, 2))
    s = 0.0
    while s < dur - 0.05:
        x = s / dur
        b = _burbuja(260 * 7 ** x * rng.uniform(0.85, 1.2), (0.25 + 0.75 * x) * rng.uniform(0.6, 1.0), 0.18, rng)
        i = int(s * SR)
        m = min(len(b), n - i)
        y[i:i + m] += _paneo(b[:m], float(rng.uniform(-0.8, 0.8)))
        s += 0.16 * (1 - x) ** 1.5 + 0.018
    x = np.arange(n) / n
    soplo = filtro_movil(rng.normal(0, 1, n), 200 * 9 ** x, 1.6, "bp") * x ** 2
    return _salida(nivelar(y) * (0.3 + 0.7 * x[:, None]) + 0.35 * nivelar(soplo)[:, None], vel, 0.03)


def lecho_acido(n, semilla, contracciones):
    """El estómago por dentro: un gruñido grave y burbujas espesas que se juntan cuando aprieta y se separan cuando suelta,
    'contracciones' veces por loop."""
    rng = _rng("lecho", semilla)
    def aprieta(x):
        return (0.5 - 0.5 * np.cos(2 * np.pi * contracciones * x)) ** 1.6
    a = aprieta(np.arange(n) / n)
    vaga = np.interp(np.arange(n), np.linspace(0, n, 97), np.concatenate([(v := rng.uniform(0, 1, 96)), v[:1]]))
    grunido = np.stack([_movil_bucle(rng.normal(0, 1, n), 110 + 330 * a * (0.5 + 0.8 * v), 7.0) for v in (vaga, vaga[::-1])], 1)
    grunido = np.tanh(1.8 * nivelar(grunido) * (0.3 + 0.7 * a)[:, None] / RMS_REF * 0.35)
    burbujas = corriente(n, f"acido {semilla}", 26, 170, 760, contracciones, contracciones // 4, lambda x: 0.12 + 0.88 * aprieta(x), 0.0)
    return nivelar(0.55 * nivelar(grunido) + burbujas).astype(np.float32)


def metal_que_cruje(n, semilla, contracciones, midi=38):
    """Una plancha enorme que se queja cada vez que la cámara aprieta: parciales sin armonía, por pares que baten, y los más
    agudos solo asoman en lo más fuerte de la contracción. Dura el loop."""
    rng = _rng("cruje", semilla)
    x = np.arange(n) / n
    y = np.zeros((n, 2))
    base = round(float(hz(midi)) * n / SR)      # en ciclos por loop, para que empate
    for r, g in ((2.0, 0.2), (3.0, 0.14), (5.40, 0.35), (8.93, 0.5), (11.3, 0.35), (13.34, 0.55), (18.6, 0.5), (24.8, 0.35), (31.2, 0.25)):
        for lado in range(2):
            fuerza = (0.5 - 0.5 * np.cos(2 * np.pi * (contracciones * x + rng.uniform(-0.09, 0.09)))) ** (1.2 + r / 7)
            ciclos = round(base * r)
            late = int(rng.integers(25, 110))
            una, otra = rng.uniform(0, 6), rng.uniform(0, 6)
            y[:, lado] += g * fuerza * (np.sin(2 * np.pi * ciclos * x + una) + np.sin(2 * np.pi * (ciclos + late) * x + otra))
    return nivelar(y, ventana=0.5).astype(np.float32)


@lru_cache(maxsize=256)
def dron_metal(midi, dur, vel=0.8, abre=0.5, hierro=1.0, variante=0):
    """Dron industrial: una sierra que hace zumbar una estructura de hierro. Manda la nota (se entiende el acorde) y encima
    vibran parciales metálicos que baten despacio. abre (0-1): cuánto se abre el filtro a mitad de la nota.
    hierro: cuánto suenan esos parciales, que no son armónicos (en un acorde basta con que los tenga la voz de abajo)."""
    rng = _rng("dron", midi, round(dur, 3), variante)
    n = int((dur + 0.35) * SR)
    t = np.arange(n) / SR
    f0 = float(hz(midi))
    # En medio va lo que manda, igual en los dos lados: si solo hubiera una sierra distinta en cada oído, en un teléfono
    # (que las suma) se anularían a ratos.
    centro = sierra(f0, n, rng.random()) + 0.5 * sierra(f0 * 0.5, n, rng.random())
    lados = []
    for lado in range(2):
        x = centro + 0.6 * sierra(f0 * (1.0025 if lado else 0.9975), n, rng.random())
        corte = 260 + (500 + 2100 * abre * vel) * np.sin(np.pi * np.clip(t / dur, 0, 1)) ** 1.5
        y = filtro_movil(x, corte, 3.2)
        metalicos = np.zeros(n)
        for r, g in ((2.76, 0.20), (4.07, 0.10), (5.40, 0.13), (6.80, 0.05)):
            if f0 * r < TOPE:
                fase, late, desfase = rng.uniform(0, 6), rng.uniform(0.3, 1.1), rng.uniform(0, 6)
                metalicos += (g * np.sin(2 * np.pi * f0 * r * (1 + 0.0015 * lado) * t + fase)
                              * (0.6 + 0.4 * np.sin(2 * np.pi * late * t + desfase)))
        lados.append(y + hierro * metalicos)
    e = np.clip(t / 0.12, 0, 1) * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.09))
    return _salida(np.tanh(0.8 * np.stack(lados, 1)) * e[:, None], vel)


# ================================================================ aire (Tráquea)

@lru_cache(maxsize=128)
def soplo(dur, inhala=True, vel=0.8, variante=0):
    """Aire que pasa por un tubo vivo: ruido por tres resonancias que se mueven. Al inhalar suben y termina de golpe; al
    exhalar bajan y se vacía."""
    rng = _rng("soplo", round(dur, 3), inhala, variante)
    n = int(dur * SR)
    x = np.arange(n) / n
    curva = x ** 1.4 if inhala else (1 - x) ** 1.2
    lados = []
    for lado in range(2):
        r = rng.normal(0, 1, n)
        y = sum(g * filtro_movil(r, (a + (b - a) * curva) * (1 + 0.03 * lado), q, "bp")
                for a, b, q, g in ((420, 760, 3.0, 1.0), (1150, 1900, 3.5, 0.8), (2500, 4300, 2.5, 0.55)))
        lados.append(y * (1 + 0.25 * _lento(rng, x * dur, 0.03, 1.0)))
    e = (np.sin(np.pi * np.clip(x, 0, 1) ** 1.7) ** 1.2 if inhala else np.minimum(1, x * dur / 0.05) * (1 - x) ** 1.3)
    return _salida(np.stack(lados, 1) * e[:, None], vel, 0.02)


@lru_cache(maxsize=64)
def golpe_aire(vel=0.9, variante=0):
    """Bocanada a presión: el aire que se abre paso de golpe. Hace de caja en la Tráquea."""
    rng = _rng("golpe aire", variante)
    n = int(0.30 * SR)
    t = np.arange(n) / SR
    y = filtro_movil(rng.normal(0, 1, n), 380 + (1700 + 900 * vel) * np.exp(-t / 0.045), 1.3, "bp") * np.exp(-t * 15) * np.minimum(1,
            t / 0.004)
    y += 0.5 * _ruido(rng, n, [3000.0, 9000.0]) * np.exp(-t * 32) * vel
    y += 0.4 * np.sin(2 * np.pi * (120 * t + 80 * (1 - np.exp(-t * 40)) / 40)) * np.exp(-t * 26)
    return _salida(y, vel)


@lru_cache(maxsize=64)
def valvula(vel=0.6, variante=0):
    """Una válvula que se cierra: chasquido de lengua en la boca de un tubo."""
    rng = _rng("valvula", variante)
    n = int(0.085 * SR)
    t = np.arange(n) / SR
    f = np.array([430, 1180, 2350, 3900]) * (1 + 0.09 * ((variante % 5) - 2))
    y = _modos(f, [1.0, 0.8, 0.45, 0.25], [55, 70, 95, 130], n, rng) + _ruido(rng, n, [1200.0, 6000.0]) * np.exp(-t / 0.003) * 0.9
    return _salida(y, vel)


# ================================================================ electricidad (Médula)

@lru_cache(maxsize=64)
def descarga(vel=0.9, variante=0, dur=0.5):
    """Descarga eléctrica: chispas al azar cada vez más separadas sobre el zumbido de un arco."""
    rng = _rng("descarga", variante, round(dur, 3))
    n = int(dur * SR)
    t = np.arange(n) / SR
    x = np.zeros(n)
    i = 0.0
    while i < dur:
        x[int(i * SR)] = rng.choice([-1, 1]) * rng.uniform(0.3, 1) * np.exp(-2.2 * i / dur)
        i += rng.exponential(0.0016 + 0.02 * (i / dur) ** 2)
    y = sum(g * filtro(x, [a, b], "bandpass") for a, b, g in ((900, 2200, 14), (2800, 5200, 12), (6000, 11000, 10)))
    arco = sum(np.sin(2 * np.pi * 82.41 * k * t) / k ** 0.7 for k in range(3, 30, 2)) * (rng.random(n // 220 + 1) > 0.35).repeat(220)[:n]
    y += 0.10 * filtro(arco, [500.0, 5000.0], "bandpass") * np.exp(-t * 3.5 / dur)
    return _salida(y, vel)


@lru_cache(maxsize=64)
def glitch(vel=0.7, variante=0, dur=0.11):
    """Fallo digital: un tono que salta de escalón en escalón y se corta a trozos. Los escalones son de tono y de volumen;
    no baja la frecuencia de muestreo, así que no mete aliasing."""
    rng = _rng("glitch", variante, round(dur, 3))
    n = int(dur * SR)
    trozos = int(rng.integers(4, 9))
    paso = n // trozos + 1
    f = np.repeat(float(hz(64)) * 2 ** (rng.choice([0, 3, 7, 10, 12, 15, 19, 24], trozos) / 12), paso)[:n]
    g = np.repeat(rng.choice([0.0, 0.5, 1.0, 1.0], trozos), paso)[:n]
    borde = filtro(g, 700.0)
    y = cuadrada(f) if variante % 2 else np.sin(2 * np.pi * np.cumsum(f) / SR + 2.0 * np.sin(2 * np.pi * np.cumsum(f * 1.5) / SR))
    return _salida(filtro(y * borde, 9000.0), vel)


@lru_cache(maxsize=512)
def pulso_digital(midi, dur, vel=0.7, ancho=0.25):
    """Pulso de chip para arpegios: onda de pulso estrecha sin aliasing, con el filtro que se cierra rápido."""
    n = int((dur + 0.03) * SR)
    t = np.arange(n) / SR
    f = float(hz(midi))
    x = 0.5 * (sierra(f, n) - sierra(f, n, ancho))
    y = filtro_movil(x, 700 + (2500 + 4500 * vel) * np.exp(-t / 0.06), 1.0)
    return _salida(y * np.minimum(1, t / 0.002) * np.exp(-t * 7) * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / 0.008)), vel)


def zumbido_electrico(n, midi, semilla, veces=48):
    """Un cable con corriente: zumba en la nota pedida a rachas (se enciende y se corta 'veces' veces por loop, nunca es un
    pedal fijo) y suelta chispas. Dura el loop."""
    rng = _rng("transformador", semilla)
    seg = n / SR
    t = np.arange(n) / SR
    f = round(float(hz(midi)) * seg) / seg
    y = sum(g * np.sin(2 * np.pi * f * k * t + rng.uniform(0, 6)) * (0.55 + 0.45 * np.sin(2 * np.pi * int(rng.integers(3,
            40)) * t / seg + rng.uniform(0, 6)))
            for k, g in ((1, 0.35), (2, 0.4), (3, 0.5), (5, 0.4), (7, 0.32), (9, 0.24), (11, 0.18), (15, 0.12), (21, 0.07)))
    racha = np.zeros(n)
    for i in np.sort(rng.integers(0, n, veces)):
        largo = int(rng.uniform(0.12, 0.75) * SR)
        idx = (i + np.arange(largo)) % n
        racha[idx] = np.maximum(racha[idx], rng.uniform(0.35, 1.0) * np.linspace(1, 0.25, largo))
    w = int(0.006 * SR)
    acumulada = np.concatenate([[0.0], np.cumsum(np.concatenate([racha, racha[:w]]))])
    racha = (acumulada[w:w + n] - acumulada[:n]) / w
    x = np.zeros((n, 2))
    idx = rng.integers(0, n, int(seg * 9))
    x[idx] = rng.uniform(-1, 1, (len(idx), 2)) * rng.uniform(0.1, 1, len(idx))[:, None] ** 2
    m = SR
    chispas = sosfilt(_sos([2200.0, 9000.0], "bandpass", 2), np.concatenate([x[-m:], x]), axis=0)[m:] * 10
    return (nivelar(y * racha)[:, None] * 0.8 + chispas * 0.5).astype(np.float32)


# ================================================================ agua y vidrio (Riñón)

@lru_cache(maxsize=512)
def campana_vidrio(midi, dur, vel=0.75, hundida=0.0):
    """Copa de vidrio golpeada: los modos de una copa (1 : 2.32 : 4.25 : 6.63 : 9.38), cada uno doble, así que late.
    hundida (0-1): la misma campana bajo el agua: más oscura, un poco más grave y ondulante."""
    rng = _rng("vidrio", midi, round(dur, 3), round(hundida, 2))
    n = int(dur * SR)
    t = np.arange(n) / SR
    f0 = float(hz(midi))
    baja = hundida * (18 + 10 * np.sin(2 * np.pi * 0.8 * t + rng.uniform(0, 6))) * (1 - np.exp(-t / 0.15))
    fase = 2 * np.pi * np.cumsum(f0 * 2 ** (-baja / 1200)) / SR
    y = np.zeros((n, 2))
    for r, a, d in ((1.0, 1.0, 0.75), (2.32, 0.42, 1.5), (4.25, 0.30, 2.6), (6.63, 0.16, 4.2), (9.38, 0.09, 6.5)):
        if f0 * r > TOPE:
            break
        a = a * (vel ** (0.4 * r ** 0.5)) / (1 + (f0 * r / (9000 * (1 - 0.88 * hundida))) ** 2.5)
        una = rng.uniform(0, 6)      # los dos oídos y los dos modos de cada par arrancan juntos, como al golpear de verdad
        for s in (0, 1):
            otra = una + rng.uniform(-0.6, 0.6)
            y[:, s] += a * np.exp(-d * t) * (np.sin(r * fase + una) + 0.7 * np.sin(r * (1.0016 + 0.0006 * s) * fase + otra))
    y += (_ruido(rng, n, [4000.0, 12000.0]) * np.exp(-t / 0.0018) * 1.1 * vel * (1 - hundida))[:, None]
    e = np.minimum(1, t / (0.0015 + 0.03 * hundida)) * np.clip((dur - t) / min(0.5, 0.4 * dur), 0, 1) ** 1.5
    return _salida(y * e[:, None], vel)


@lru_cache(maxsize=512)
def gota(midi, vel=0.7, variante=0):
    """Gota afinada: el choque, la burbuja que sube hasta la nota y a veces una segunda más pequeña."""
    rng = _rng("gota", midi, variante)
    n = int(0.42 * SR)
    t = np.arange(n) / SR
    f0 = float(hz(midi))
    f = f0 * (1 - 0.24 * np.exp(-t / 0.011))
    y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * (15 + f0 / 260)) * np.minimum(1, t / 0.002)
    if variante % 3:
        i = int(rng.uniform(0.055, 0.095) * SR)
        t2 = t[:n - i]
        y[i:] += 0.38 * np.sin(2 * np.pi * np.cumsum(1.5 * f0 * (1 - 0.2 * np.exp(-t2 / 0.008))) / SR) * np.exp(-t2 * 38)
    y += _ruido(rng, n, [2000.0, 9000.0]) * np.exp(-t / 0.0016) * 0.5 * vel
    return _salida(y, vel)


@lru_cache(maxsize=64)
def golpe_sumergido(vel=0.9, variante=0, midi=31):
    """Un golpe grave bajo el agua: no tiene chasquido, empuja y deja burbujas detrás."""
    rng = _rng("sumergido", variante, midi)
    n = int(0.8 * SR)
    t = np.arange(n) / SR
    f0 = float(hz(midi))
    y = np.sin(2 * np.pi * np.cumsum(f0 * (1 + 0.9 * np.exp(-t / 0.05))) / SR) * np.exp(-t * 6.0) * (1 - np.exp(-t / 0.006))
    y += 0.5 * _ruido(rng, n, 260.0, "lowpass") * np.exp(-t * 9) * (1 - np.exp(-t / 0.012)) * 6
    for _ in range(4):
        b = _burbuja(rng.uniform(260, 620), rng.uniform(0.05, 0.13) * vel, 0.2, rng)
        i = int(rng.uniform(0.07, 0.3) * SR)
        m = min(len(b), n - i)
        y[i:i + m] += b[:m]
    return _salida(filtro(np.tanh(1.2 * y), 900.0), vel)


@lru_cache(maxsize=128)
def tambor_agua(midi=52, vel=0.75, variante=0):
    """Tambor de agua: la piel mojada sube de tono al golpear, y todo está amortiguado."""
    rng = _rng("tambor agua", midi, variante)
    n = int(0.38 * SR)
    t = np.arange(n) / SR
    f = float(hz(midi)) * (0.86 + 0.16 * (1 - np.exp(-t / 0.05)) + 0.02 * np.sin(2 * np.pi * 9 * t))
    fase = 2 * np.pi * np.cumsum(f) / SR
    y = np.sin(fase) * np.exp(-t * 13) + 0.28 * np.sin(1.59 * fase) * np.exp(-t * 22)
    y += _ruido(rng, n, 1300.0, "lowpass") * np.exp(-t / 0.012) * 0.9 * vel
    return _salida(filtro(y, 1500.0 + 1200 * vel), vel)


@lru_cache(maxsize=256)
def pad_liquido(midi, dur, vel=0.7, variante=0):
    """Pad de agua: voces suaves que se desafinan y se mecen cada una por su cuenta, tras un filtro que ondula."""
    rng = _rng("pad liquido", midi, round(dur, 3), variante)
    n = int((dur + 1.3) * SR)
    t = np.arange(n) / SR
    f0 = float(hz(midi))

    def voz(lejos):
        cents = lejos + 7 * np.sin(2 * np.pi * rng.uniform(0.16, 0.42) * t + rng.uniform(0, 6))
        fase = 2 * np.pi * np.cumsum(f0 * 2 ** (cents / 1200)) / SR
        mece = 0.7 + 0.3 * np.sin(2 * np.pi * rng.uniform(0.2, 0.6) * t + rng.uniform(0, 6))
        return mece * sum(np.sin(h * fase) / h ** 1.5 for h in range(1, 9) if h * f0 < TOPE)
    centro = 1.3 * voz(0.0)      # la misma en los dos lados; las otras dos, a cada lado de la nota y distintas en cada oído
    lados = []
    for lado in range(2):
        y = centro + voz(-5.0) + voz(5.0)
        ola = 0.5 + 0.5 * np.sin(2 * np.pi * 0.31 * t + (1.6 if lado else 0.0))
        lados.append(filtro_movil(y, 420 + 1500 * ola * vel, 1.6))
    e = np.sin(np.pi / 2 * np.clip(t / min(0.7, dur / 2), 0, 1)) ** 2 * np.where(t < dur, 1.0,
                                                                                 np.cos(np.pi / 2 * np.clip((t - dur) / 1.28, 0, 1)) ** 2)
    return _salida(np.stack(lados, 1) * e[:, None], vel)


def corriente(n, semilla, por_segundo, grave, agudo, vueltas, cruces, fuerza=None, fondo_de_agua=0.12):
    """Agua que corre, del largo del loop. No es ruido filtrado (eso suena a viento): son miles de burbujas pequeñas, que es
    lo que se oye en un arroyo. Su tamaño cambia 'vueltas' veces por loop y el conjunto cruza de un lado al otro 'cruces'
    veces. fuerza(x): volumen según el punto del loop (0 a 1)."""
    rng = _rng("corriente", semilla)
    y = np.zeros((n, 2))
    cuantas = int(por_segundo * n / SR)
    donde = np.sort(rng.uniform(0, 1, cuantas))
    tamano = 0.5 - 0.5 * np.cos(2 * np.pi * (vueltas * donde + 0.15 * np.sin(2 * np.pi * (vueltas + 1) * donde)))
    pan = 0.8 * np.cos(2 * np.pi * cruces * donde) + rng.uniform(-0.2, 0.2, cuantas)
    vol = rng.uniform(0.1, 1.0, cuantas) ** 1.5 * (0.45 + 0.55 * np.sin(np.pi * (cruces * 2 + 1) * donde) ** 2)
    if fuerza is not None:
        vol = vol * fuerza(donde)
    for x, k, p, v, d in zip(donde, tamano, pan, vol, rng.normal(0, 0.32, cuantas)):
        if v > 1e-3:
            b = _burbuja(float(np.clip(grave * (agudo / grave) ** k * np.exp(d), 90.0, 9000.0)), v, float(rng.uniform(0.05, 0.3)), rng)
            i = int(x * n)
            if i + len(b) <= n:
                y[i:i + len(b)] += _paneo(b, float(np.clip(p, -1, 1)))
            else:
                y[(i + np.arange(len(b))) % n] += _paneo(b, float(np.clip(p, -1, 1)))
    y = nivelar(y, ventana=0.5)
    if fondo_de_agua:      # debajo, muy bajo, el rumor de la masa de agua
        rumor = np.stack([_movil_bucle(rng.normal(0, 1, n), 160 + 240 * _onda(n, vueltas, 0.3 * k), 0.8) for k in range(2)], 1)
        y += fondo_de_agua * nivelar(rumor, ventana=0.5) * (1.0 if fuerza is None else fuerza(np.arange(n) / n)[:, None])
    return nivelar(y, ventana=0.5).astype(np.float32)


# ================================================================ voces continuas (para render_linea: tienen slides)

def sint_corrosivo(p, curva, abajo=130.0, arriba=2600.0, q=8.0, dist=3.2, caida=0.13, garganta=0.35, abajo_octava=0.45):
    """Bajo acid corrosivo: una 303 con el filtro en movimiento constante y, en paralelo, dos formantes que lo hacen sonar a
    tripa. curva(x): cuánto se abre el filtro (0-1) según el punto del loop (x de 0 a 1). abajo_octava: la cuadrada que suena
    una octava abajo (en la melodía, poca: con mucha, el tema parece bajar una octava)."""
    def sintetizar(d):
        x = ((np.arange(len(d["f"])) - d["W"]) / p.n) % 1.0
        v = np.clip(curva(x), 0, 1)
        acc = d["acento"]
        envf = np.exp(-d["desde"] / (caida * (1 - 0.35 * acc)))
        base = abajo * (arriba / abajo) ** v
        corte = np.minimum(base * (1 + (2.2 + 2.6 * acc) * envf), 11000)
        osc = 0.75 * sierra(d["f"]) + abajo_octava * cuadrada(d["f"] * 0.5)
        y = filtro_movil(filtro_movil(osc, corte, q + 3 * acc), corte * 1.05, 0.7)
        boca = sum(g * filtro_movil(osc, f1 + (f2 - f1) * v, 5.0, "bp") for f1, f2, g in ((330, 760, 1.0), (820, 1250, 0.6)))
        y = (y + garganta * 2.0 * boca) * d["compuerta"] * (1 + 0.4 * acc)
        y = resample_poly(np.tanh(dist * resample_poly(y, 2, 1)), 1, 2)[:len(y)]
        return filtro(filtro(y, 35.0, "highpass"), 7500.0)
    return sintetizar


def sint_rugido(p, bajo=300.0, alto=900.0, dist=3.0):
    """Rugido de tripa: una sierra grave y áspera por dos formantes que se abren y se cierran con el ritmo (mov, como el reese)."""
    def sintetizar(d):
        desde, mov, paso = d["desde"], d["mov"], p.paso
        abre = np.select([mov == 0, mov == 1, mov == 2, mov == 3],
                         [np.minimum(1, desde / (4 * paso)), 0.5 - 0.5 * np.cos(2 * np.pi * desde / (4 * paso)),
                          0.5 - 0.5 * np.cos(2 * np.pi * desde / (2 * paso)), np.exp(-desde / (3 * paso))],
                         0.5 - 0.5 * np.cos(2 * np.pi * desde / (8 * paso / 3)))
        rng = _rng("rugido", len(desde))
        aspero = 1 + 0.35 * filtro(rng.normal(0, 1, len(desde)), 45.0) * 12
        x = (sierra(d["f"] * 0.996) + sierra(d["f"] * 1.005, None, 0.4)) * aspero + 0.25 * rng.normal(0, 1, len(desde))
        y = filtro_movil(x, bajo + (alto - bajo) * abre, 6.0, "bp") + 0.7 * filtro_movil(x, 950 + 1300 * abre, 6.0, "bp")
        y = y * d["compuerta"]
        y = resample_poly(np.tanh(dist * resample_poly(y, 2, 1)), 1, 2)[:len(y)]
        return filtro(filtro(y, 75.0, "highpass"), 5500.0)
    return sintetizar


def sint_sub_redondo(d):
    """Subgrave redondo del Riñón: un seno con un poco de segundo y tercer armónico, para que también se oiga en un teléfono."""
    fase = 2 * np.pi * np.cumsum(d["f"]) / SR
    suave = filtro(d["compuerta"], 9.0)
    y = np.sin(fase) + 0.30 * np.sin(2 * fase) + 0.10 * np.sin(3 * fase)
    return filtro(np.tanh(1.1 * y) * suave * (1 + 0.15 * d["acento"]), 700.0)


# ================================================================ inventario
# tipo: "emulación" imita un instrumento o un sonido real; "síntesis" es un sonido diseñado que no pretende serlo. Ninguno es
# una muestra grabada. El límite es lo que le falta a la imitación (en las síntesis no hay nada que imitar).

INVENTARIO = [
    # (función, mundo, tipo, método, registro MIDI, papel, límite conocido)
    ("trompeta", "Tráquea", "emulación", "aditiva: el brillo sigue a la fuerza de cada nota", "54-86", "la melodía del clímax y las llamadas",
     "no liga una nota con otra; sola y larga se nota sintética"),
    ("trombon", "Tráquea", "emulación", "aditiva: sección con arrastre de vara", "40-70", "llamadas, acordes y respuestas",
     "sin glissandos largos ni sordina"),
    ("tuba", "Tráquea", "emulación", "aditiva con refuerzo del fundamental", "28-55", "el bajo",
     "ese refuerzo la acerca a un bajo de sintetizador"),
    ("clarinete", "Tráquea", "emulación", "aditiva de armónicos impares", "50-91", "respuestas, la melodía de la B y las carreras",
     "sin ruido de llaves ni ligados"),
    ("guitarra_distorsionada", "Médula", "emulación", "cuerda por parciales, válvulas y caja", "40-88", "el tema y los acordes de potencia",
     "una nota sola y larga recuerda a un violín eléctrico; por eso los riffs van a dos cuerdas"),
    ("guitarra_apagada", "Médula", "emulación", "la misma cuerda, amortiguada", "40-52", "el riff de Combate",
     "no se oye la mano rozar las cuerdas"),
    ("guitarra_limpia", "Médula", "emulación", "cuerda por parciales y chorus", "40-88", "arpegios y notas que aparecen de la nada",
     "todas las notas nacen igual de limpias"),
    ("bajo_electrico", "Médula", "emulación", "cuerda gruesa, trastes y amplificador", "28-55", "el riff",
     "sin slides ni slap; los graves más hondos los pone un sub aparte"),
    ("bombo_banda", "Médula", "emulación", "parche, caja de madera y mazo", "golpe", "bombo", "el peso de abajo lo suma el bombo de la v7"),
    ("caja_banda", "Médula", "emulación", "parches, bordones y sala", "golpe", "caja, con golpes fantasma", "sin redoble de rebote"),
    ("plato_banda", "Médula", "emulación", "cientos de parciales y ruido", "golpe", "charles, ride y plato",
     "el plato largo es el menos logrado: parciales al azar y ruido"),
    ("lamina", "Estómago", "emulación", "70 modos sin armonía", "golpe", "abre cada sección", "siempre se golpea en el mismo punto"),
    ("yunque", "Estómago", "emulación", "modos de una barra de hierro", "50-86", "el motivo de tres golpes", "sin el rebote del martillo"),
    ("tubo_hueco", "Estómago", "emulación", "columna de aire cerrada", "38-67", "ritmo con notas", "sin el roce de la palma"),
    ("tambor_hueco", "Estómago", "emulación", "tapa, cavidad y chapa", "28-45", "la contracción; hace de bombo", "una sola forma de golpearlo"),
    ("chatarra", "Estómago", "síntesis", "modos cortos y ruido", "golpe", "hace de caja", ""),
    ("cadena", "Estómago", "síntesis", "granos agudos al azar", "golpe", "hace de charles", ""),
    ("chapoteo", "Estómago", "síntesis", "ruido húmedo y burbujas", "golpe", "golpes blandos: la parte de carne", ""),
    ("presion", "Estómago", "síntesis", "silbido y quejido que suben", "efecto", "crece antes del clímax", ""),
    ("lecho_acido", "Estómago", "síntesis", "gruñido resonante y burbujas espesas", "textura", "el fondo que aprieta y suelta", ""),
    ("lluvia_burbujas", "Estómago y Riñón", "emulación", "burbujas de Minnaert", "textura", "burbujas sueltas, espesas o claras",
     "no revientan en la superficie"),
    ("metal_que_cruje", "Estómago", "síntesis", "parciales sin armonía que baten", "textura", "el fondo: se hincha en cada contracción", ""),
    ("dron_metal", "Estómago", "síntesis", "sierra y parciales de hierro", "33-77", "los acordes", ""),
    ("sint_corrosivo", "Estómago", "síntesis", "303 con dos formantes", "28-89", "la melodía y el bajo", ""),
    ("sint_rugido", "Estómago", "síntesis", "sierra áspera por formantes", "26-56", "rugidos de tripa en Combate", ""),
    ("soplo", "Tráquea", "síntesis", "ruido por tres resonancias móviles", "efecto", "la respiración del fondo y las bocanadas", ""),
    ("golpe_aire", "Tráquea", "síntesis", "ruido con barrido y golpe grave", "golpe", "hace de caja", ""),
    ("valvula", "Tráquea", "síntesis", "chasquido en un tubo", "golpe", "hace de charles; se acelera al inhalar", ""),
    ("descarga", "Médula", "síntesis", "chispas y arco afinado en Mi", "efecto", "el clímax y los apagones", ""),
    ("glitch", "Médula", "síntesis", "tono a saltos y cortado", "golpe", "adornos del fondo y la batería", ""),
    ("pulso_digital", "Médula", "síntesis", "pulso estrecho", "50-96", "impulsos que cruzan de un oído al otro, y arpegios", ""),
    ("zumbido_electrico", "Médula", "síntesis", "armónicos a rachas y chispas", "textura", "el fondo: un cable con corriente", ""),
    ("campana_vidrio", "Riñón", "emulación", "modos de una copa, por pares", "54-98", "melodía, motivo y acordes; se hunde bajo el agua",
     "el golpe de la baqueta es solo un clic"),
    ("gota", "Riñón", "emulación", "burbuja que sube hasta la nota", "60-100", "percusión afinada", "siempre cae en agua quieta"),
    ("tambor_agua", "Riñón", "emulación", "piel que sube de tono", "45-64", "hace de caja; se acelera en Combate", "la piel siempre cede igual"),
    ("corriente", "Riñón", "emulación", "miles de burbujas de Minnaert", "textura", "el agua que corre", "sin salpicaduras ni oleaje"),
    ("golpe_sumergido", "Riñón", "síntesis", "grave sin chasquido y burbujas", "26-40", "hace de bombo", ""),
    ("burbujeo", "Riñón", "síntesis", "burbujas cada vez más seguidas y agudas", "efecto", "crece antes del clímax", ""),
    ("pad_liquido", "Riñón", "síntesis", "voces que se mecen tras un filtro", "45-76", "los acordes", ""),
    ("sint_sub_redondo", "Riñón", "síntesis", "seno con dos armónicos", "24-51", "el bajo", ""),
]
