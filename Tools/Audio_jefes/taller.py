"""
TALLER DE SONIDOS para los jefes de Healing Knight: las piezas con las que se arma cada efecto (solo NumPy y SciPy).

Nada sale de un banco de sonidos: cada efecto se construye como en un estudio de foley, juntando materiales.
  aire       ruido "pintado" (viento, fuego, aliento, un latigazo): se dibuja por dónde va su tono y qué tan ancho es
  modal      un cuerpo golpeado (piedra, vidrio, metal, madera, goma): la suma de sus modos, cada uno con su caída
  golpe      el empujón grave de algo pesado
  granos     muchos pedacitos del mismo material: grava, esquirlas, cáscaras, dientes
  burbujas   aire que sube en un líquido; pocas = burbujea, muchas = baba
  mojado     carne y moco: ruido que escupe a tirones
  chispas    chasquidos al azar (fuego, electricidad)
  garganta   una voz: pulsos de la glotis que pasan por las resonancias de una boca del tamaño que se quiera
  canto      lo mismo para voces agudas y limpias (un maullido, un aullido, un quejido)
  roce       algo que se pega y se suelta muchas veces por segundo (cuero, cuerda, dientes que rechinan, un globo)
  goma       un resorte o una pelota: el tono tiembla cada vez menos
  electrico  un arco: zumbido con chispas
  sala       el lugar donde suena
Todas reciben 'r' (azar con semilla, para que cada variación salga distinta y siempre igual) y duraciones en segundos.
"""
import numpy as np
from scipy.signal import butter, sosfilt, sosfiltfilt, lfilter, fftconvolve

SR = 44100

# banco -> evento -> (variaciones, nivel, función(r, v))
RECETAS = {}


class Jefe:
    """Las recetas de un jefe: s = Jefe("Jefe_Bezoar"); s("Rebota", 4)(lambda r, v: ...)."""

    def __init__(self, banco):
        self.recetas = RECETAS.setdefault(banco, {})

    def __call__(self, evento, n=1, nivel="normal"):
        def guarda(f):
            self.recetas[evento] = (n, nivel, f)
            return f
        return guarda


def haz(banco, evento, v=0):
    """Hace la variación v (0, 1, 2...) de un sonido. Siempre sale igual: el azar depende solo de su nombre."""
    import zlib
    n, nivel, f = RECETAS[banco][evento]
    r = np.random.default_rng(zlib.crc32(f"{banco}/{evento}/{v}".encode()))
    return acaba(f(r, v), nivel)


# ====================================================================== tiempo y curvas

def N(d):
    return int(round(d * SR))


def T(d):
    return np.arange(N(d)) / SR


def curva(v, t, log=False):
    """Un número fijo o una curva [(segundo, valor), ...] evaluada en los instantes t. log: para frecuencias."""
    if np.isscalar(v):
        return np.full(len(t), float(v))
    if isinstance(v, np.ndarray):
        return v[np.minimum((t * SR).astype(int), len(v) - 1)] if len(v) != len(t) else v
    p = np.array(v, float)
    if log:
        return np.exp(np.interp(t, p[:, 0], np.log(np.maximum(p[:, 1], 1e-3))))
    return np.interp(t, p[:, 0], p[:, 1])


def cae(d, tau, ataque=0.001):
    """Entra de golpe y se apaga."""
    t = T(d)
    return np.exp(-t / tau) * np.minimum(1, t / max(ataque, 1e-5))


def sube(d, k=2.0, corte=0.012):
    """Crece hasta el final y ahí se corta (cargas): el momento más fuerte es el último."""
    t = T(d)
    return (t / d) ** k * np.minimum(1, (d - t) / corte)


def campana(d, pico=0.35, k=1.0):
    """Sube y baja (una ráfaga que pasa)."""
    x = T(d) / d
    a = np.where(x < pico, x / pico, (1 - x) / (1 - pico))
    return np.clip(np.sin(np.clip(a, 0, 1) * np.pi / 2) ** (2 * k), 0, 1)


def vaiven(r, d, tasa, prof=0.5):
    """Vaivén irregular alrededor de 1 (una mano, un pulmón: nada vivo es parejo). tasa: cambios por segundo."""
    n = N(d)
    m = max(4, int(d * tasa) + 4)
    return np.interp(np.arange(n), np.linspace(0, n, m), 1 + prof * r.uniform(-1, 1, m))


def suma(d, *capas):
    """
    Junta capas (sonido, segundo en que entra, fuerza). Cada capa entra con su pico en 1, así que 'fuerza' es lo que pesa
    en la mezcla. d = None: lo que dure la más larga.
    """
    if d is None:
        d = max(len(x) / SR + s for x, s, _ in capas)
    y = np.zeros(N(d))
    for x, s, g in capas:
        i = N(s)
        k = min(len(x), len(y) - i)
        if k > 0:
            y[i:i + k] += g / (np.abs(x).max() + 1e-9) * x[:k]
    return y


# ====================================================================== filtros y color

def filtro(x, tipo, f, orden=2):
    f = np.clip(np.atleast_1d(np.asarray(f, float)), 12, SR * 0.47)
    return sosfilt(butter(orden, f if len(f) > 1 else f[0], tipo, fs=SR, output="sos"), x)


def grave(x, f, orden=2): return filtro(x, "lowpass", f, orden)
def agudo(x, f, orden=2): return filtro(x, "highpass", f, orden)
def banda(x, a, b, orden=2): return filtro(x, "bandpass", (a, b), orden)


def resuena(x, f, q):
    """Una cavidad: deja pasar lo que está cerca de f."""
    w = 2 * np.pi * f / SR
    a = np.sin(w) / (2 * q)
    b = np.array([a, 0, -a]) / (1 + a)
    return lfilter(b, [1, -2 * np.cos(w) / (1 + a), (1 - a) / (1 + a)], x)


def satura(x, k=2.0):
    """Lo engorda: los graves sacan armónicos y se oyen también en la bocina de un teléfono."""
    m = np.abs(x).max() + 1e-9
    return np.tanh(k * x / m) / np.tanh(k)


def une(*capas):
    """suma() que dura lo que haga falta."""
    return suma(None, *capas)


def pico(x, a=1.0):
    return x * (a / (np.abs(x).max() + 1e-9))


def tono(x, k):
    """Más agudo y corto (k > 1) o más grave y largo (k < 1), como una cinta. k puede ser una curva."""
    n = len(x)
    if np.isscalar(k):
        return np.interp(np.arange(0, n - 1, k), np.arange(n), x)
    pos = np.cumsum(curva(k, np.arange(n) / SR))
    return np.interp(pos[pos < n - 1], np.arange(n), x)


def _marcos(x, n, salto):
    y = np.concatenate([np.zeros(n), x, np.zeros(n + salto)])
    m = (len(y) - n) // salto + 1
    return np.lib.stride_tricks.sliding_window_view(y, n)[::salto][:m], (np.arange(m) * salto - n / 2) / SR


def pasa(x, H, n=1024):
    """Filtro que cambia con el tiempo. H(f, t) -> ganancia de cada frecuencia en cada instante (marcos x bandas)."""
    salto = n // 4
    w = np.hanning(n + 1)[:-1]
    m, t = _marcos(x, n, salto)
    Y = np.fft.irfft(np.fft.rfft(m * w, axis=1) * H(np.fft.rfftfreq(n, 1 / SR), np.maximum(t, 0)), n, axis=1) * w
    y = np.zeros(len(x) + 3 * n)
    for i in range(4):   # suma con traslape, de 4 en 4
        b = Y[i::4].ravel()
        s = i * salto
        k = min(len(b), len(y) - s)
        y[s:s + k] += b[:k]
    return y[n:n + len(x)] / 1.5


def aire(r, d, *bandas, n=1024):
    """
    Ruido pintado. Cada banda es (tono en Hz, ancho en octavas, fuerza); cada uno fijo o como curva [(s, v), ...].
    El tono que sube y baja es lo que hace que un viento pase, que un látigo corte o que una llama se abra.
    """
    x = r.standard_normal(N(d))

    def H(f, t):
        lf = np.log2(np.maximum(f, 15))[None, :]
        h = 0
        for fc, ancho, g in bandas:
            c, s, a = curva(fc, t, True)[:, None], curva(ancho, t)[:, None], curva(g, t)[:, None]
            h = h + a * np.exp(-0.5 * ((lf - np.log2(c)) / s) ** 2) * 92 / np.sqrt(c * s)
        return h
    return pasa(x, H, n)


def soplo(r, d, f, ancho=0.7, env=None, g=1.0):
    """Aire de una sola banda con su envolvente."""
    x = aire(r, d, (f, ancho, 1.0))
    return g * x * (campana(d) if env is None else env)


# ====================================================================== cuerpos que se golpean

VIDRIO = (1, 2.32, 4.25, 6.63, 9.38)
BARRA = (1, 2.756, 5.404, 8.933)
PIEDRA = (1, 1.41, 1.87, 2.36, 2.93, 3.7, 4.58, 5.9)
PARCHE = (1, 1.59, 2.14, 2.30, 2.65, 2.92, 3.6)
MADERA = (1, 2.42, 4.12, 6.2)


def modal(r, d, f0, modos, tau, brillo=0.7, azar=0.03, dobla=0.0, ataque=0.0006):
    """
    Un cuerpo que se golpea: cada modo con su tono y su caída (los agudos se apagan antes). brillo: cuánto suenan los
    agudos. azar: qué tan distinto es cada golpe. dobla: el tono entra alto y se asienta (piel, goma, chapa blanda).
    """
    t = T(d)
    y = np.zeros(len(t))
    for i, m in enumerate(modos):
        f = f0 * m * (1 + r.normal(0, azar))
        if f > SR * 0.45:
            break
        a = brillo ** i * r.uniform(0.6, 1.0)
        c = tau / (m ** 0.75) * r.uniform(0.8, 1.2)
        fase = 2 * np.pi * f * (t + dobla * 0.02 * (1 - np.exp(-t / 0.02)))
        y += a * np.exp(-t / c) * np.sin(fase)
    return y * np.minimum(1, t / ataque)


def golpe(d, de, a, tau, tau_f=0.03, k=2.2):
    """
    El empujón de algo pesado: un tono grave que cae de 'de' a 'a' Hz, con el cuerpo que suena encima y se apaga antes.
    k: cuántos armónicos saca.
    """
    t = T(d)
    ph = 2 * np.pi * np.cumsum(a + (de - a) * np.exp(-t / tau_f)) / SR
    x = np.sin(ph) * np.exp(-t / tau) + 0.6 * np.sin(2.63 * ph + 0.3) * np.exp(-t / (tau * 0.45)) + 0.35 * np.sin(4.12 * ph + 1) * np.exp(-t / (tau * 0.28))
    return satura(x * np.minimum(1, t / 0.0012), k)


def chasquido(r, d=0.02, a=900, b=9000, tau=0.004):
    """El instante del choque: un golpecito de ruido."""
    return banda(r.standard_normal(N(d)), a, b) * cae(d, tau, 0.0003)


def _siembra(r, d, densidad):
    """Instantes al azar según una densidad (por segundo) que puede cambiar con el tiempo."""
    t = T(d)
    return np.flatnonzero(r.random(len(t)) < curva(densidad, t) / SR)


def granos(r, d, densidad, f, tau, env=None, modos=(1, 1.52, 2.31), grupos=14, fuerte=1.3):
    """
    Muchos pedacitos del mismo material: cada uno es un golpecito con su tono (entre f[0] y f[1]) y su fuerza (casi
    todos flojos y alguno fuerte). Grava, esquirlas, cáscaras, espuma seca, palomitas.
    """
    n = N(d)
    y = np.zeros(n)
    cuando = _siembra(r, d, densidad)
    if len(cuando) == 0:
        cuando = np.array([0])
    g = r.random(len(cuando)) ** fuerte + 0.05
    if env is not None:
        g = g * curva(env, cuando / SR)
    de_quien = r.integers(0, grupos, len(cuando))
    for k in range(grupos):
        mia = de_quien == k
        if not mia.any():
            continue
        p = np.zeros(n)
        np.add.at(p, cuando[mia], g[mia] * r.choice([-1, 1], mia.sum()))
        fk = np.exp(r.uniform(np.log(f[0]), np.log(f[1])))
        tk = r.uniform(tau[0], tau[1])
        kern = modal(r, min(tk * 6, 0.6), fk, modos, tk, 0.6, 0.05, ataque=0.0002)
        y += fftconvolve(p, kern)[:n]
    return y


def chispas(r, d, densidad, a=2500, b=9000, env=None):
    """Chasquidos de fuego o de electricidad: impulsos al azar, casi todos chicos."""
    n = N(d)
    p = np.zeros(n)
    c = _siembra(r, d, densidad)
    g = r.pareto(2.2, len(c)).clip(0, 6) + 0.1
    if env is not None:
        g = g * curva(env, c / SR)
    p[c] = g * r.choice([-1, 1], len(c))
    return banda(p, a, b) + 0.4 * banda(p, a * 0.35, a)


# ====================================================================== líquidos y carne

def burbujas(r, d, densidad, f, sube_=0.25, tau=(0.012, 0.05), env=None):
    """
    Aire dentro de un líquido (modelo de Minnaert): cada burbuja es un seno que sube mientras se apaga; las grandes son
    graves y duran más. Pocas y grandes = burbujea; muchas y chicas = baba o espuma.
    """
    n = N(d)
    y = np.zeros(n)
    for i in _siembra(r, d, densidad):
        f0 = np.exp(r.uniform(np.log(f[0]), np.log(f[1])))
        ta = np.interp(np.log(f0), np.log((f[0], f[1] + 1)), (tau[1], tau[0])) * r.uniform(0.7, 1.4)
        m = min(int(ta * 7 * SR), n - i)
        if m < 8:
            continue
        t = np.arange(m) / SR
        s = sube_ * r.uniform(0.3, 1.8)
        g = r.random() ** 1.4 + 0.12
        if env is not None:
            g *= float(curva(env, np.array([i / SR]))[0])
        y[i:i + m] += g * np.sin(2 * np.pi * f0 * (t + s * t * t / (2 * ta))) * np.exp(-t / ta) * np.minimum(1, t / 0.0015)
    return y


def burbuja(d, f0, f1, tau, ataque=0.002):
    """Una sola burbuja grande: blop."""
    t = T(d)
    f = f0 + (f1 - f0) * (t / d) ** 0.8
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / tau) * np.minimum(1, t / ataque)


def mojado(r, d, f, ancho=0.8, tasa=60, env=None, seco=0.15):
    """Carne, moco, baba: ruido que sale a tirones (se despega y se vuelve a pegar 'tasa' veces por segundo)."""
    x = aire(r, d, (f, ancho, 1.0))
    m = np.abs(grave(r.standard_normal(len(x) + 2000), tasa, 2)[2000:])
    m = (m / (m.mean() + 1e-9)) ** 1.6
    return x * (seco + m.clip(0, 6) * 0.6) * (cae(d, d * 0.3) if env is None else env)


def chof(r, d=0.25, f=700, cuerpo=130):
    """Algo mojado que se estrella: el manotazo, la baba que se abre y las gotas."""
    return suma(d,
                (mojado(r, d, [(0, f * 2.6), (0.03, f), (d, f * 0.5)], 0.9, 70, cae(d, d * 0.22)), 0, 1.0),
                (golpe(d, cuerpo * 1.9, cuerpo * 0.7, d * 0.18, 0.02), 0, 0.8),
                (burbujas(r, d, [(0, 90), (d * 0.4, 30), (d, 0)], (f * 0.6, f * 2.8), 0.3, (0.006, 0.02)), 0.015, 0.45))


# ====================================================================== voces

VOCAL = {"a": (730, 1090, 2440, 3400), "e": (530, 1840, 2480, 3500), "i": (290, 2250, 2950, 3600),
         "o": (500, 840, 2410, 3300), "u": (320, 800, 2240, 3200), "m": (260, 1100, 2150, 3100),
         "n": (280, 1500, 2500, 3300), "r": (450, 1250, 1650, 3200)}
_ANCHO = (90, 120, 180, 260)
_FUERZA = (1.0, 0.72, 0.42, 0.25)


def boca(x, vocales, tam=1.0, ancho=1.0, aire_=0.03):
    """
    Pasa x por una boca. vocales: "a" o [(s, "u"), (s, "a"), ...] (va de una a otra). tam: tamaño del animal
    (1 = una persona; 2 = el doble de grande, resonancias a la mitad; 0.6 = un gatito).
    """
    if isinstance(vocales, str):
        vocales = [(0, vocales)]
    ts = [p[0] for p in vocales]
    F = np.array([VOCAL[p[1]] for p in vocales], float) / tam

    def H(f, t):
        h = np.full((len(t), len(f)), aire_)
        for j in range(4):
            fc = np.exp(np.interp(t, ts, np.log(F[:, j])))[:, None]
            b = _ANCHO[j] * ancho / np.sqrt(tam)
            h = h + _FUERZA[j] / np.sqrt(1 + ((f[None, :] - fc) / b) ** 2) ** 1.5
        return h
    return pasa(x, H, 1024)


def garganta(r, d, f0, vocales="a", tam=1.6, ronco=0.4, aire_=0.35, voces=2, muerde=2.0, env=None):
    """
    Un rugido o un gruñido: cuerdas vocales que dan pulsos disparejos (ronco: qué tanto se atropellan) con el aire que se
    cuela en cada pulso, por una boca del tamaño del animal. voces: gargantas a la vez. muerde: distorsión.
    """
    t = T(d)
    y = np.zeros(len(t))
    for v in range(voces):
        f = curva(f0, t, True) * (1 if v == 0 else r.uniform(0.47, 0.53) if v % 2 else r.uniform(1.02, 1.06))
        f = f * vaiven(r, d, 9, 0.05 + 0.05 * ronco)
        rapido = grave(r.standard_normal(len(t)), 60)
        f = f * (1 + ronco * 0.10 * rapido / (rapido.std() + 1e-9))
        ph = np.cumsum(np.maximum(f, 8)) / SR + r.random()
        ciclo = np.floor(ph).astype(int)
        frac = ph - ciclo
        amp = 1 - ronco * 0.75 * r.random(ciclo.max() + 2)
        amp *= 1 - ronco * 0.45 * (np.arange(len(amp)) % 2)
        a = amp[ciclo]
        pulso = np.where(frac < 0.55, np.sin(np.pi * frac / 0.55) ** 2 * (0.4 + frac), 0) - 0.17
        pulso = np.diff(pulso, prepend=pulso[0]) * SR / np.maximum(f, 20) * 0.35 + pulso
        escape = r.standard_normal(len(t)) * (0.25 + np.where(frac < 0.6, 1, 0.1)) * aire_
        y += a * (pulso + escape) * (1 if v == 0 else 0.7)
    y = boca(y, vocales, tam)
    if env is not None:
        y = y * curva(env, t)
    return satura(y, muerde) if muerde else y


def canto(r, d, f0, vocales="a", tam=1.0, aire_=0.08, vibra=(5.5, 0.012), brillo=0.55, env=None):
    """Una voz limpia y aguda (maullido, aullido, quejido, risa): armónicos por una boca. brillo: 0 oscura, 1 chillona."""
    t = T(d)
    f = curva(f0, t, True) * (1 + vibra[1] * np.sin(2 * np.pi * vibra[0] * t + r.uniform(0, 6))) * vaiven(r, d, 14, 0.012)
    ph = 2 * np.pi * np.cumsum(f) / SR
    y = np.zeros(len(t))
    for h in range(1, 40):
        if f.min() * h > SR * 0.42:
            break
        y += np.sin(h * ph + r.uniform(0, 6)) * h ** (-2.1 + 1.5 * brillo) * (f * h < SR * 0.45)
    y = y + aire_ * r.standard_normal(len(t)) * (0.6 + 0.4 * np.sin(ph))
    y = boca(y, vocales, tam)
    if env is not None:
        y = y * curva(env, t)
    return y


def tose(r, d=0.35, f=230, tam=0.9, fuerza=1.0):
    """Una tos: la glotis que revienta, el aire con forma de «a» y la voz que se quiebra."""
    ex = aire(r, d, (1500 / tam, 1.2, [(0, 1), (0.03, 0.75), (d, 0.05)]), (420 / tam, 0.7, [(0, 0.7), (d * 0.4, 0.3), (d, 0)]))
    ex = boca(ex, [(0, "a"), (d * 0.6, "o")], tam, 1.6, 0.25) * cae(d, d * 0.24, 0.002)
    vz = garganta(r, d, [(0, f * 1.35), (0.06, f), (d, f * 0.6)], [(0, "a"), (d, "o")], tam, 0.9, 0.5, 1, 1.5,
                  [(0, 0), (0.03, 0.4), (0.09, 1), (d * 0.7, 0.25), (d, 0)])
    return suma(d, (pico(ex), 0, 1.0), (golpe(d, 190, 85, 0.03), 0, 0.6 * fuerza), (pico(vz), 0, 0.55), (chasquido(r, 0.02, 700, 6000), 0, 0.5))


# ====================================================================== roce, goma, electricidad

def roce(r, d, tasa, modos, q=9, azar=0.12, env=None, duro=0.0):
    """
    Se pega y se suelta (cuero que se estira, una cuerda bajo tensión, dientes que rechinan, un globo que se frota).
    tasa: veces por segundo (20-90 = cruje; 300-1500 = chilla). modos: Hz de lo que hace sonar.
    """
    t = T(d)
    f = curva(tasa, t, True) * vaiven(r, d, 24, azar)
    ph = np.cumsum(f * (1 + azar * 0.5 * r.standard_normal(len(t)))) / SR
    c = np.floor(ph).astype(int)
    salto = np.flatnonzero(np.diff(c, prepend=c[0]))
    p = np.zeros(len(t))
    p[salto] = r.uniform(0.35, 1.0, len(salto))
    y = np.zeros(len(t))
    for i, m in enumerate(modos):
        y += resuena(p, m * r.uniform(0.97, 1.03), q) * 0.8 ** i
    if duro:
        y += duro * agudo(p, 2500)
    return y if env is None else y * curva(env, t)


def goma(r, d, f, tiembla=(17, 8), cuanto=0.32, tau=0.2, cuerpo=0.6, sube_=0.0):
    """
    ¡BOING!: el tono da vueltas alrededor de su nota, cada vez más despacio y menos (tiembla = de cuántas a cuántas por
    segundo). sube_: cuánto se va para arriba al soltarse.
    """
    t = T(d)
    vueltas = np.cumsum(tiembla[1] + (tiembla[0] - tiembla[1]) * np.exp(-t / (d * 0.4))) / SR
    baila = cuanto * np.exp(-t / (tau * 1.5)) * np.sin(2 * np.pi * vueltas + np.pi / 2)
    g = f * 2 ** (sube_ * (1 - np.exp(-t / (d * 0.35)))) * (1 + baila)
    ph = 2 * np.pi * np.cumsum(g) / SR
    y = np.sin(ph + 0.9 * np.exp(-t / 0.08) * np.sin(2 * ph)) + 0.42 * np.sin(2 * ph + 0.4) + 0.2 * np.sin(3 * ph) + 0.09 * np.sin(5.1 * ph)
    y *= np.exp(-t / tau) * np.minimum(1, t / 0.002)
    parche = modal(r, d, f * 1.7, PARCHE, 0.05, 0.75, 0.04, 0.5)
    return y + cuerpo * parche


def pelota(r, d=0.14, f=520, tau=0.035):
    """Una pelotita de goma que rebota: «pok»."""
    t = T(d)
    x = np.sin(2 * np.pi * np.cumsum(f * (1 + 0.55 * np.exp(-t / 0.008))) / SR) * np.exp(-t / tau)
    return x * np.minimum(1, t / 0.0008) + 0.45 * modal(r, d, f * 2.37, (1, 1.62, 2.4), tau * 0.6, 0.6) + 0.35 * suma(d, (chasquido(r, 0.012, 900, 5000, 0.003), 0, 1))


def electrico(r, d, f=58, densidad=260, brillo=1.0, env=None):
    """Un arco eléctrico: el zumbido de la corriente, el aire que se rompe a su ritmo y las chispas."""
    t = T(d)
    fr = curva(f, t, True) * vaiven(r, d, 30, 0.06)
    ph = np.cumsum(fr) / SR
    zum = np.sign(np.sin(2 * np.pi * ph)) * (0.5 + 0.5 * np.abs(np.sin(2 * np.pi * ph))) * vaiven(r, d, 45, 0.5)
    zum = banda(zum, 90, 3200, 1)
    arco = banda(r.standard_normal(len(t)), 1400, 7500) * np.abs(np.sin(np.pi * ph)) ** 6 * vaiven(r, d, 60, 0.7)
    y = 0.5 * pico(zum) + 0.55 * brillo * pico(arco) + 0.7 * brillo * pico(chispas(r, d, densidad))
    return y if env is None else y * curva(env, t)


def zap(r, d=0.22, de=3400, a=180, indice=5.0, tau=0.07):
    """Un rayo corto: una sirena que se cae de golpe, deshecha en frecuencia modulada."""
    t = T(d)
    f = a + (de - a) * np.exp(-t / (d * 0.18))
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = np.sin(ph + indice * np.exp(-t / (d * 0.4)) * np.sin(1.414 * ph)) * cae(d, tau)
    return x + 0.5 * pico(chispas(r, d, [(0, 900), (d, 60)])) * cae(d, tau * 1.6)


def fuego(r, d, env, sopla=1.0, chispa=1.0):
    """Llamas: el rugido grave del aire que se quema, el soplido que se abre y lo que chisporrotea."""
    e = curva(env, T(d))
    ruge = aire(r, d, ([(0, 130), (d, 170)], 0.7, 1.0), (360, 0.8, 0.7)) * vaiven(r, d, 22, 0.55)
    hoja = aire(r, d, ([(t, 500 + 1500 * curva(env, np.array([t]))[0]) for t in np.linspace(0, d, 12)], 1.1, 1.0)) * vaiven(r, d, 14, 0.35)
    return satura(e * (ruge + 0.75 * sopla * hoja), 1.5) + 0.35 * chispa * pico(chispas(r, d, 120, 1800, 7000, env)) * np.sqrt(e)


def hielo(r, d, densidad, f=(1800, 7500), tau=(0.02, 0.12), env=None):
    """Hielo que cruje o se forma: agujas de vidrio."""
    return granos(r, d, densidad, f, tau, env, VIDRIO[:3], 18, 1.6)


# ====================================================================== lugar, bucles y volumen

def sala(r, x, seg=0.6, mezcla=0.2, corte=3500):
    """El lugar: la cola que deja un golpe en un estómago, una cueva o un salón de hielo."""
    n = int(seg * 1.3 * SR)
    t = np.arange(n) / SR
    ir = grave(r.standard_normal(n), corte, 1) * np.exp(-t * 6.9 / seg) * np.minimum(1, t / 0.006)
    ir /= np.sqrt((ir ** 2).sum()) + 1e-9
    y = fftconvolve(x, ir)
    y[:len(x)] += x * 0
    return np.concatenate([x, np.zeros(n - 1)]) * (1 - 0.4 * mezcla) + y * mezcla * 1.6


def bucle(x, cruza=0.3):
    """Hace que el final empate con el principio: los últimos 'cruza' segundos se funden con el arranque."""
    c = int(cruza * SR)
    y = x[:-c].copy()
    k = np.linspace(0, 1, c)
    y[:c] = x[:c] * np.sin(k * np.pi / 2) + x[-c:] * np.cos(k * np.pi / 2)
    return y


def _pesoK():
    import math
    f0, G, Q = 1681.974450955533, 3.999843853973347, 0.7071752369554196
    K = math.tan(math.pi * f0 / SR); Vh = 10 ** (G / 20); Vb = Vh ** 0.4996667741545416
    a0 = 1 + K / Q + K * K
    b1 = [(Vh + Vb * K / Q + K * K) / a0, 2 * (K * K - Vh) / a0, (Vh - Vb * K / Q + K * K) / a0]
    a1 = [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0]
    f0, Q = 38.13547087602444, 0.5003270373238773
    K = math.tan(math.pi * f0 / SR); a0 = 1 + K / Q + K * K
    return b1, a1, [1, -2, 1], [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0]


_K = _pesoK()


def fuerza(x, tau=0.1, en=None):
    """Qué tan fuerte se oye (dB, ponderación K, con la rapidez del oído). en='media': para bucles."""
    y = lfilter(_K[2], _K[3], lfilter(_K[0], _K[1], x))
    a = np.exp(-1 / (tau * SR))
    e = lfilter([1 - a], [1, -a], np.concatenate([y * y, np.zeros(2000)]))
    return 10 * np.log10((np.median(e) if en == "media" else e.max()) + 1e-12) - 0.691


def limita(x, techo=0.86):
    """Limitador: baja solo los picos que se pasan, sin aplastar lo demás."""
    n = 64
    m = np.abs(x)
    k = int(np.ceil(len(m) / n))
    p = np.pad(m, (0, k * n - len(m))).reshape(k, n).max(1)
    p = np.maximum.reduce([np.roll(p, i) for i in (-2, -1, 0, 1, 2)])
    g = np.minimum(1, techo / np.maximum(p, 1e-9))
    g = np.convolve(np.pad(g, 3, mode="edge"), np.ones(7) / 7, "valid")
    return np.clip(x * np.interp(np.arange(len(x)), np.arange(k) * n + n / 2, g), -techo, techo)


# A qué volumen queda cada tipo de sonido (dB, ver 'fuerza'). El juego le baja lo suyo a cada evento al tocarlo.
NIVEL = {"brutal": -8.8, "fuerte": -10.0, "herida": -12.5, "normal": -11.5, "carga": -12.0, "reposo": -12.0, "bucle": -15.0}


# Cuánto más bajito puede oírse en una bocina chica (teléfono, laptop: casi nada debajo de 280 Hz) que en unos audífonos.
CHICA = 7.5


def _para_bocina_chica(x):
    """Si casi todo es grave, baja lo de abajo de 140 Hz: el golpe se sigue sintiendo, pero ya no se lleva todo."""
    for _ in range(3):
        sobra = fuerza(x) - fuerza(agudo(x, 280)) - CHICA
        if sobra <= 0.2:
            break
        abajo = sosfiltfilt(butter(2, 140, "lowpass", fs=SR, output="sos"), x)
        x = x - (1 - 10 ** (-min(sobra, 9) / 20)) * abajo
    return x


def acaba(x, nivel="normal", corte=26):
    """Limpia (sin graves que no se oyen, sin chasquidos al empezar ni al terminar) y lo deja a su volumen."""
    es_bucle = nivel == "bucle"
    x = np.asarray(x, float)
    if es_bucle:   # filtrado en círculo: que siga empatando
        X = np.fft.rfft(x)
        f = np.fft.rfftfreq(len(x), 1 / SR)
        X = X * np.minimum(1, (f / corte) ** 2)
        x = np.fft.irfft(X, len(x))
        sobra = min(max(0, fuerza(x, en="media") - fuerza(agudo(x, 280), en="media") - CHICA), 14)
        x = np.fft.irfft(X * (1 - (1 - 10 ** (-sobra / 20)) / (1 + (f / 140) ** 4)), len(x))
    else:
        x = agudo(x, corte)
        e = np.abs(x)   # quita la cola que ya no se oye
        fin = np.flatnonzero(e > e.max() * 0.0012)
        if nivel != "carga" and len(fin):
            x = x[:min(len(x), fin[-1] + int(0.02 * SR))]
        if nivel == "carga":   # crece siempre: lo más fuerte es el final
            x = x * np.linspace(0.45, 1, len(x)) ** 2
        x = _para_bocina_chica(x)
        if nivel in ("brutal", "fuerte", "herida"):
            x = satura(x, 2.0 if nivel == "brutal" else 1.4)
        a, b = int(0.0012 * SR), min(int(0.012 * SR), len(x) // 3)
        x[:a] *= np.linspace(0, 1, a)
        x[-b:] *= np.linspace(1, 0, b) ** 1.5
    x = pico(x, 0.86)
    for _ in range(3):   # si es muy corto o muy picudo no se exprime de más
        quiere = NIVEL[nivel] - fuerza(x, en="media" if es_bucle else None)
        if abs(quiere) < 0.15:
            break
        g = 10 ** (min(quiere, 6.0) / 20)
        x = limita(x * g) if g > 1 else x * g
    return x
