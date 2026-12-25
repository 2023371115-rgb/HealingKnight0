"""
VOCES de los mundos de Healing Knight (versión 2): los instrumentos de la versión 1 tocados de un tirón, y dos nuevos.

En la versión 1 cada nota se hacía por separado: la trompeta soltaba el aire entre nota y nota y la guitarra tenía un
amplificador por nota. Aquí la línea entera es una sola interpretación (ver Frase en forma_mundos.py):
  - viento(): trompeta, trombón, tuba, clarinete y flauta ligan. La columna de aire no se corta: la afinación pasa de una nota a
    la otra (con vara, con pistones o con llaves) y solo las notas con acento o tras un silencio llevan golpe de lengua.
  - guitarra() y bajo(): una cuerda que se apaga cuando entra la siguiente y UN amplificador para toda la línea.
Nuevos, de la misma familia que los que ya tenían los mundos:
  - tubo_soplado: los tubos huecos del Estómago, soplados en vez de golpeados.
  - vidrio_frotado: las copas del Riñón, frotadas en vez de golpeadas.
Son síntesis: no hay ninguna muestra grabada. Los límites de cada uno están en INVENTARIO.
"""
from functools import lru_cache

import numpy as np
from scipy.signal import resample_poly

from generar_musica_adaptativa import SR, filtro, hz
from instrumentos_mundos import (TOPE, VIENTO_METAL, _amplificador, _armonicos, _cuerda, _lento, _modos, _paneo, _rng, _ruido,
                                 _salida, nivelar, realce)

DT = 0.003      # cada cuánto se calculan la fuerza y el brillo de un soplo (s)


def _tramos(notas, c, hueco):
    """Parte la línea donde hay un silencio de más de 'hueco' segundos (o una pausa)."""
    sale, fin = [], None
    for nt in notas:
        if c.pausado(nt.inicio):
            continue
        if fin is None or (nt.inicio - fin) * c.paso > hueco or any(fin <= a < nt.inicio for a, _ in c.pausas):
            sale.append([])
        sale[-1].append(nt)
        fin = nt.inicio + c.corto(nt.inicio, nt.largo)
    return sale


# ================================================================ viento que liga

LIGA = {      # segundos que tarda en llegar a la nota siguiente, cuánto baja el aire al pasar, y tamaño de la sección en el estéreo
    "trompeta": (0.016, 0.80, 0.35), "trombon": (0.055, 0.72, 0.5), "tuba": (0.040, 0.80, 0.0), "clarinete": (0.010, 0.93, 0.25),
    "flauta": (0.012, 0.88, 0.2),
}


def _espectro(tipo, h, f, e, vel):
    """Fuerza del armónico h cuando la nota va por f Hz y se sopla con fuerza e."""
    fh = h * f
    if tipo in VIENTO_METAL:
        p = VIENTO_METAL[tipo]
        corte = p["suave"] + (p["fuerte"] - p["suave"]) * (vel * np.clip(e, 0, 1.4)) ** 1.4
        r = fh / p["campana"]
        return r / np.sqrt(1 + r * r) / (1 + (fh / corte) ** p["pendiente"])
    if tipo == "clarinete":
        corte = 1200 + 2800 * (vel * np.clip(e, 0, 1.2)) ** 1.2
        par = 0.035 + 0.55 / (1 + np.exp(-(fh - 2400) / 450)) + 0.10 * (f > 490)
        return (1.0 if h % 2 else par) / h ** 0.75 / (1 + (fh / corte) ** 3)
    corte = 1500 + 2600 * (vel * np.clip(e, 0, 1.2))      # flauta: casi todo es la nota y su octava
    return {1: 1.0, 2: 0.42, 3: 0.16, 4: 0.07}.get(h, 0.1 / h) / (1 + (fh / corte) ** 2.5)


DATOS = {**VIENTO_METAL,
         "clarinete": dict(ataque=0.040, golpe=0.06, cuerpo=0.95, arrastre=14.0, vibrato=(0.0, 0.0, 1.0), salida=0.06, aire=0.004, campana=1500.0),
         "flauta": dict(ataque=0.050, golpe=0.10, cuerpo=0.90, arrastre=10.0, vibrato=(5.0, 13.0, 0.22), salida=0.10, aire=0.030, campana=900.0)}


def _soplo_ligado(tipo, notas, vel, jugador, cents, crece):
    """Un músico toca una frase: notas = [(segundos, dura, midi, acento, ligada con la anterior)]. -> mono"""
    p, (glis, valle, _) = DATOS[tipo], LIGA[tipo]
    rng = _rng(tipo, "frase", tuple((round(a, 3), round(b, 3), m) for a, b, m, *_ in notas), jugador)
    total = notas[-1][0] + notas[-1][1] + 2.4 * p["salida"]
    tc = np.arange(0, total + 2 * DT, DT)
    e, tono = np.zeros(len(tc)), np.zeros(len(tc))
    vh, vc, vr = p["vibrato"]
    for k, (ini, dura, midi, acento, ligada) in enumerate(notas):
        sigue = k + 1 < len(notas) and notas[k + 1][4]
        fin = notas[k + 1][0] if sigue else ini + dura
        aqui = (tc >= ini) & (tc < (fin if sigue else total + 1))
        x = tc[aqui] - ini
        fuerza = (0.86 + 0.14 * acento) * (1 + 0.03 * rng.normal())
        if ligada:
            forma = 1 - (1 - valle) * np.exp(-((x - 0.3 * glis) / (0.9 * glis + 0.008)) ** 2)
            entra = 0.0
        else:
            at = min(p["ataque"] * (1.5 - 0.6 * vel), dura * 0.5)
            forma = 1 - np.exp(-2.5 * (x / at) ** 1.3)
            forma = forma * (1 + p["golpe"] * (0.6 + 0.6 * acento) * np.exp(-(((x - 1.2 * at) / 0.028) ** 2)))
            entra = p["arrastre"]
        forma = forma * (p["cuerpo"] + (1 - p["cuerpo"]) * np.exp(-x / 0.14))
        if dura > 0.45:      # una nota larga vive: crece un poco y se asienta
            forma = forma * (0.93 + 0.10 * np.sin(np.pi * np.clip(x / dura, 0, 1) ** 0.8))
        if crece:
            z = np.clip(x / dura, 0, 1)
            forma = forma * ((1 - crece) + crece * z ** 1.5 if crece > 0 else 1 + crece * z ** 0.8)
        if not sigue:
            forma = forma * np.where(x < dura, 1.0, np.exp(-np.maximum(0, x - dura) / (p["salida"] / 3)))
        e[aqui] = forma * fuerza
        desvio = -entra * np.exp(-x / 0.022)
        desvio = desvio + vc * np.sin(2 * np.pi * vh * x) * np.clip((x - vr) / 0.3, 0, 1)
        tono[aqui] = midi + desvio / 100
        if ligada:      # la afinación llega desde la nota de antes
            tono[aqui] += (notas[k - 1][2] - midi) * (1 - 1 / (1 + np.exp(-(x - 0.5 * glis) / (glis / 5 + 1e-4))))
    tono += (cents + _lento(rng, tc, 0.10, 1.8)) / 100
    t = np.arange(int(total * SR)) / SR
    f = np.asarray(hz(np.interp(t, tc, tono)))
    fc = np.asarray(hz(tono))
    tabla = []
    for h in range(1, min(int(TOPE / fc.min()), 48) + 1):
        a = _espectro(tipo, h, fc, e, vel) * e * np.clip((TOPE - h * fc) / 900, 0, 1)
        tabla.append(np.maximum(0, a * (1 + _lento(rng, tc, 0.13, 0.07))))
    y = _armonicos(f, tabla, tc)
    fuerte = np.sqrt(np.mean(y ** 2)) + 1e-9
    banda = [p["campana"] * 0.7, min(p["campana"] * 5, 12000.0)] if tipo in VIENTO_METAL else [1800.0, 7000.0]
    lengua = np.zeros(len(t))
    for ini, dura, _, acento, ligada in notas:
        if not ligada:
            i = int(ini * SR)
            m = min(len(t) - i, int(0.08 * SR))
            lengua[i:i + m] += np.exp(-np.arange(m) / SR / 0.012) * (0.5 + 0.5 * acento)
    aire = _ruido(rng, len(t), banda)
    return y + aire * fuerte * (0.8 * vel * lengua + p["aire"] * 6 * np.interp(t, tc, e))


def viento(tipo, vel=0.84, jugadores=2, crece=None, suelta=0.94, humano=6.0, lengua=None):
    """Quien toca una Frase con un instrumento de viento. crece(sección, compás): >0 las notas largas se hinchan, <0 se vacían.
    lengua(nota) -> True si se articula: si no, solo llevan golpe de lengua los acentos, las repetidas y las que vienen de un silencio."""
    ancho = LIGA[tipo][2]

    def toca(notas, c):
        sale = []
        for grupo in _tramos(notas, c, 0.03):
            t0 = grupo[0].inicio
            seg = []
            for k, nt in enumerate(grupo):
                ligada = k > 0 and not nt.acento and nt.midi != grupo[k - 1].midi and not (lengua and lengua(nt))
                sigue = grupo[k + 1] if k + 1 < len(grupo) else None
                dura = c.corto(nt.inicio, nt.largo) * c.paso * (suelta if sigue is None or sigue.acento or sigue.midi == nt.midi else 1.0)
                seg.append(((nt.inicio - t0) * c.paso, dura, nt.midi, float(nt.acento), ligada))
            cc = int(t0 // 16)
            cr = crece(c.seccion(cc), c.pos(cc)) if crece else 0.0
            rng = _rng(tipo, round(t0, 2), len(grupo))
            y = None
            for j in range(jugadores):
                x = _soplo_ligado(tipo, seg, vel, j, 0.0 if j == 0 else float(rng.uniform(-6, 6)), cr) * (1.0 if j == 0 else 0.6)
                d = 0 if j == 0 else int(rng.uniform(0.004, 0.014) * SR)
                if y is None:
                    y = np.zeros((len(x) + int(0.02 * SR), 2))
                y[d:d + len(x)] += _paneo(x, 0.0 if j == 0 else ancho * (1 if j % 2 else -1))
            fuerza = (vel + 0.12 * max(nt.acento for nt in grupo)) ** 1.3 * c.k(t0)
            i = c.p.muestra(t0) + int(rng.uniform(-0.5, 0.5) * humano / 1000 * SR)
            sale.append((i, _salida(y, 1.0) * np.float32(fuerza)))
        return sale
    return toca


# ================================================================ cuerda y un solo amplificador

def _pegar(largo, trozos, choca=0.007):
    """Junta las notas de una sola cuerda: cada una se apaga cuando entra la siguiente."""
    y = np.zeros(largo)
    for k, (i, x) in enumerate(trozos):
        tope = trozos[k + 1][0] - i if k + 1 < len(trozos) else largo - i
        m = min(len(x), tope + int(choca * SR), largo - i)
        if m <= 0:
            continue
        z = x[:m].copy()
        r = min(m, int(choca * SR))
        if m < len(x):
            z[-r:] *= np.linspace(1, 0, r)
        y[i:i + m] += z
    return y


def guitarra(cuerdas=None, vel=0.88, gana=14.0, tomas=1, abre=0.8, lado=0.0, vibra=24.0, humano=5.0, apagada=None, hueco=0.0, puerta=1.0,
             pua=1.0):
    """Quien toca una Frase con la guitarra distorsionada. cuerdas(nota) -> semitonos que suenan juntos ((0,) = una sola).
    apagada(nota) -> True si va con la palma sobre las cuerdas. tomas = 2: grabada dos veces, una a cada lado (abre).
    hueco: dB que se quitan alrededor de 1.9 kHz, donde canta el tema. puerta: cuánto dura cada nota de lo escrito. pua: cuánto
    se oye la púa contra la cuerda."""
    def toca(notas, c):
        sale = []
        for grupo in _tramos(notas, c, 0.30):
            t0 = grupo[0].inicio
            n = int(((grupo[-1].inicio + grupo[-1].largo - t0) * c.paso + 0.5) * SR)
            pistas = []
            for toma in range(tomas):
                rng = _rng("amp", round(t0, 2), len(grupo), toma)
                trozos = []
                for k, nt in enumerate(grupo):
                    v = min(1.0, vel + 0.12 * nt.acento)
                    dura = c.corto(nt.inicio, nt.largo) * c.paso * (1.0 if nt.slide else puerta)
                    antes = grupo[k - 1] if k else None
                    viene = 100.0 * (antes.midi - nt.midi) if antes is not None and antes.slide else 0.0
                    muda = bool(apagada and apagada(nt))
                    x = 0.0
                    for s in (cuerdas(nt) if cuerdas else (0,)):
                        una = _cuerda(nt.midi + s, dura * (0.8 if muda else 1.0), v, rng, (0.08 if muda else 0.11) + 0.02 * toma, 0.09,
                                      3800.0 if muda else 5200.0, 5.0 if muda else 0.5, 1.0, 7e-5, apagado=1.0 if muda else 0.0,
                                      vibra=vibra if nt.largo * c.paso > 0.32 and not muda else 0.0, desde=viene,
                                      cents=float(rng.uniform(-3, 3)), salida=0.012 if muda else 0.03)
                        x = x + una * (1.0 if s >= 0 else 0.75)
                    m = min(len(x), int(0.012 * SR))
                    x[:m] += _ruido(rng, m, [1200.0, 6500.0]) * np.exp(-np.arange(m) / SR / 0.0022) * 0.30 * pua * v
                    i = int(((nt.inicio - t0) * c.paso + 0.004 + float(np.clip(rng.normal(0, 0.5), -1, 1)) * humano / 1000) * SR)
                    trozos.append((max(0, i), x * v * (1.15 if muda else 1.0) / len(cuerdas(nt) if cuerdas else (0,)) ** 0.5))
                y = _amplificador(_pegar(n, trozos), gana)
                if hueco:
                    y = realce(y, 1900.0, -hueco, 0.7)
                pistas.append(nivelar(y))
            y = _paneo(pistas[0], lado) if tomas == 1 else _paneo(pistas[0], -abre) + _paneo(pistas[1], abre)
            sale.append((c.p.muestra(t0) - int(0.004 * SR), _salida(y, 1.0) * np.float32(c.k(t0))))
        return sale
    return toca


def bajo(vel=0.84, gana=6.0, humano=4.0, puerta=0.95):
    """Quien toca una Frase con el bajo eléctrico: una cuerda gruesa, el roce de los trastes y un amplificador para toda la línea."""
    def toca(notas, c):
        sale = []
        for grupo in _tramos(notas, c, 0.30):
            t0 = grupo[0].inicio
            n = int(((grupo[-1].inicio + grupo[-1].largo - t0) * c.paso + 0.4) * SR)
            rng = _rng("bajo amp", round(t0, 2), len(grupo))
            trozos = []
            for k, nt in enumerate(grupo):
                v = min(1.0, vel + 0.14 * nt.acento)
                antes = grupo[k - 1] if k else None
                viene = 100.0 * (antes.midi - nt.midi) if antes is not None and antes.slide else 0.0
                x = _cuerda(nt.midi, c.corto(nt.inicio, nt.largo) * c.paso * puerta, v, rng, 0.09, 0.13, 6000.0, 0.55, 2.0, 3e-5,
                            desde=viene, salida=0.02)
                x += 0.3 * v * _modos(np.array([1870.0, 2930.0, 4100.0]) * rng.uniform(0.97, 1.03, 3), [1.0, 0.7, 0.4], [90, 120, 160], len(x), rng)
                i = int(((nt.inicio - t0) * c.paso + 0.003 + float(np.clip(rng.normal(0, 0.5), -1, 1)) * humano / 1000) * SR)
                trozos.append((max(0, i), x * v))
            y = _pegar(n, trozos)
            y = resample_poly(np.tanh(gana * resample_poly(y, 4, 1)), 1, 4)[:n]
            y = realce(filtro(y, 5000.0), 750.0, 2.5, 0.9)
            sale.append((c.p.muestra(t0) - int(0.003 * SR), _salida(y, 1.0) * np.float32(c.k(t0))))
        return sale
    return toca


# ================================================================ dos instrumentos nuevos

@lru_cache(maxsize=256)
def tubo_soplado(midi, dur, vel=0.8, variante=0):
    """Un tubo de hierro soplado por la boca: columna de aire cerrada (sobre todo parciales impares), el soplido que se oye y
    la chapa que vibra con él. Notas largas: el órgano de la cámara corrosiva."""
    rng = _rng("tubo soplado", midi, round(dur, 3), variante)
    sal = 0.22
    n = int((dur + 2 * sal) * SR)
    t = np.arange(n) / SR
    tc = np.arange(0, dur + 2 * sal + 0.01, 0.005)
    f0 = float(hz(midi))
    at = min(0.09, dur * 0.3)
    e = np.clip(tc / at, 0, 1) ** 0.8 * np.where(tc < dur, 1.0, np.exp(-np.maximum(0, tc - dur) / (sal / 2.5)))
    lados = []
    for lado in range(2):
        f = f0 * 2 ** ((_lento(rng, t, 0.2, 2.5) + (3.0 if lado else -3.0) - 22 * np.exp(-t / 0.04)) / 1200)
        tabla = []
        for h in range(1, min(int(TOPE / f0), 25) + 1):
            fh = h * f0
            a = (1.0 if h % 2 else 0.22) / h ** 1.05 / (1 + (fh / (900 + 2600 * vel)) ** 2.4)
            tabla.append(np.maximum(0, a * e * (1 + _lento(rng, tc, 0.16, 0.09))))
        y = _armonicos(f, tabla, tc)
        fuerte = np.sqrt(np.mean(y ** 2)) + 1e-9
        chapa = sum(np.sin(2 * np.pi * f0 * r * t + rng.uniform(0, 6)) * g for r, g in ((2.76, 0.05), (5.40, 0.035), (8.93, 0.02)) if f0 * r < TOPE)
        aire = _ruido(rng, n, [max(300.0, f0 * 1.5), min(9000.0, f0 * 9)])
        ee = np.interp(t, tc, e)
        lados.append(y + chapa * ee * fuerte * 3 + aire * fuerte * (0.10 * ee + 0.45 * np.exp(-t / 0.05)))
    return _salida(np.stack(lados, 1), vel, 0.02)


@lru_cache(maxsize=256)
def vidrio_frotado(midi, dur, vel=0.75, hundida=0.0):
    """El borde de una copa frotado con el dedo mojado (armónica de cristal): entra despacio, casi un seno, y late al ritmo de
    la vuelta del dedo. Sostiene lo que la campana de vidrio deja caer."""
    rng = _rng("frotado", midi, round(dur, 3), round(hundida, 2))
    sal = 0.45
    n = int((dur + 2 * sal) * SR)
    t = np.arange(n) / SR
    f0 = float(hz(midi))
    at = min(0.22, dur * 0.4)
    e = np.sin(np.pi / 2 * np.clip(t / at, 0, 1)) ** 2 * np.where(t < dur, 1.0, np.exp(-np.maximum(0, t - dur) / (sal / 2.2)))
    vuelta = rng.uniform(3.4, 4.6)
    y = np.zeros((n, 2))
    for s in (0, 1):
        f = f0 * 2 ** ((_lento(rng, t, 0.25, 2.0) - hundida * 16 * (1 - np.exp(-t / 0.3))) / 1200)
        fase = 2 * np.pi * np.cumsum(f) / SR
        late = 1 - 0.14 * (0.5 + 0.5 * np.sin(2 * np.pi * vuelta * t + 1.3 * s)) * np.clip(t / 0.4, 0, 1)
        for h, a in ((1, 1.0), (2, 0.16), (3, 0.09), (4, 0.035), (5, 0.02)):
            if h * f0 < TOPE:
                y[:, s] += a * (0.4 + 0.6 * vel) ** (h - 1) / (1 + (h * f0 / (7000 * (1 - 0.8 * hundida))) ** 3) * np.sin(h * fase + 0.7 * h * s) * late
    roce = _ruido(rng, n, [f0 * 1.8, min(f0 * 5, 14000.0)]) * 0.018 * vel
    return _salida((y + roce[:, None]) * e[:, None], vel, 0.02)


# ================================================================ inventario

INVENTARIO = (   # función, mundo, qué es, cómo se hace, qué le falta
    ("viento('trompeta')", "Tráquea", "emulación", "la trompeta de la versión 1, ligada: un soplo por frase", "sin sordina ni efectos de lengua"),
    ("viento('trombon')", "Tráquea", "emulación", "el trombón de la versión 1; la vara resbala entre notas ligadas", "los resbalones son cortos"),
    ("viento('tuba')", "Tráquea", "emulación", "la tuba de la versión 1, ligada", "sin el refuerzo de graves: lo pone un sub aparte"),
    ("viento('clarinete')", "Tráquea", "emulación", "el clarinete de la versión 1, ligado", "sin ruido de llaves"),
    ("viento('flauta')", "Tráquea", "emulación", "aditiva con soplido y vibrato; sustituye a la de la v7 en las frases", "sin golpes de lengua dobles"),
    ("guitarra()", "Médula", "emulación", "las cuerdas de la versión 1 con un amplificador para toda la línea", "sin armónicos de púa ni palanca"),
    ("bajo()", "Médula", "emulación", "el bajo de la versión 1 con un amplificador para toda la línea", "sin slap"),
    ("tubo_soplado", "Estómago", "emulación", "columna de aire cerrada, soplido y chapa", "el soplido no cambia de vocal"),
    ("vidrio_frotado", "Riñón", "emulación", "armónica de cristal: casi un seno que late", "sin el chirrido de cuando el dedo se seca"),
)
