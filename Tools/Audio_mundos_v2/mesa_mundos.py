"""
MESA de mezcla de los mundos de Healing Knight (versión 2): un canal por instrumento.

En la versión 1 el volumen se medía capa por capa, y los instrumentos de una misma capa se encimaban. Aquí cada uno tiene su
canal (Canal) y la mesa pone orden:
  - HUECO: de qué a qué frecuencia suena. Debajo de ~130 Hz solo vive el bajo y el bombo; los demás se cortan.
  - NIVEL: un volumen medido como se oye (ponderación K, en sus momentos fuertes), en dB respecto al tema. No es un número a ojo.
  - LUGAR: un sitio fijo en el estéreo y una distancia (cuánta reverb).
  - CEDE: mientras suena el tema, el canal baja solo en las frecuencias del tema. Cuando el tema calla, vuelve.
  - BOMBEO: el bajo baja un instante con cada bombo.
La reverb también se limpia: no recibe graves, y se aparta mientras suena lo que la produce.
"""
import zlib
from dataclasses import dataclass
from functools import lru_cache

import numpy as np
from scipy.fft import irfft, next_fast_len, rfft
from scipy.ndimage import maximum_filter1d, minimum_filter1d, uniform_filter1d

import compositor_v7 as cv
from compositor_v7 import A
from generar_musica_adaptativa import CAPAS, SR, eco, envolvente_bombeo, filtro, filtro_movil


@dataclass(frozen=True)
class Canal:
    """Un instrumento en la mesa."""
    capa: str
    nivel: float                  # dB respecto al tema (el tema es 0)
    hueco: tuple = (130, 16000)   # Hz: lo que queda fuera se corta
    eq: tuple = ()                # ((Hz, dB, anchura), …)
    pan: float = 0.0
    ancho: float = 1.0            # 0 = en el centro, 1 = como nace, más = más abierto
    sala: float = -14.0           # dB que manda a la reverb de su capa; None = seco
    eco: float = None             # dB que manda al eco
    bombeo: float = 0.0           # cuánto baja con cada bombo (0 a 1)
    cede: float = 0.0             # dB que baja en las frecuencias del tema mientras el tema suena
    tema: bool = False            # True: es el tema; los demás le ceden
    cruza: bool = False           # True: ni las pausas ni los apagones lo cortan (transiciones)
    pico: float = 14.0            # dB que un golpe puede pasar de su volumen medio antes de que el limitador lo baje


@dataclass(frozen=True)
class Espacio:
    """El lugar donde suena: cuánto dura y qué tan oscura es la cola de cada capa, y las resonancias propias del sitio
    (Hz, segundos, dB por encima de la cola), que son las que lo hacen de metal, de tubo o de agua."""
    salas: dict                   # capa -> (segundos, Hz)
    resonancias: tuple = ()
    eco: int = 3                  # en dieciseisavos
    bombeo: float = 0.12          # segundos que tarda en volver lo que baja con el bombo
    antes: float = 0.018          # segundos de silencio antes de la reverb: separan el golpe de su cola


# ================================================================ filtros de toda la canción
# Los canales duran el loop entero y dan la vuelta. Se filtran con una FFT: una sola pasada para todos los filtros del canal.

def _bicuadrada(tipo, f, g=0.0, q=0.7071):
    w, amp = 2 * np.pi * f / SR, 10 ** (g / 40)
    s, c = np.sin(w) / (2 * q), np.cos(w)
    if tipo == "estante":      # sube o baja los agudos
        r = 2 * np.sqrt(amp) * s
        b = (amp * ((amp + 1) + (amp - 1) * c + r), -2 * amp * ((amp - 1) + (amp + 1) * c), amp * ((amp + 1) + (amp - 1) * c - r))
        a = ((amp + 1) - (amp - 1) * c + r, 2 * ((amp - 1) - (amp + 1) * c), (amp + 1) - (amp - 1) * c - r)
    elif tipo == "campana":
        b, a = (1 + s * amp, -2 * c, 1 - s * amp), (1 + s / amp, -2 * c, 1 - s / amp)
    elif tipo == "graves fuera":
        b, a = ((1 + c) / 2, -(1 + c), (1 + c) / 2), (1 + s, -2 * c, 1 - s)
    else:      # agudos fuera
        b, a = ((1 - c) / 2, 1 - c, (1 - c) / 2), (1 + s, -2 * c, 1 - s)
    return b, a


@lru_cache(maxsize=2)
def _z(largo):
    return np.exp(-2j * np.pi * np.arange(largo // 2 + 1) / largo).astype(np.complex64)


def _respuesta(filtros, largo):
    """Lo que hacen juntos varios filtros a cada frecuencia."""
    z = _z(largo)
    h = np.ones(len(z), np.complex64)
    for b, a in filtros:
        h *= ((b[2] * z + b[1]) * z + b[0]) / ((a[2] * z + a[1]) * z + a[0])
    return h


def filtrar(x, filtros):
    """x por esos filtros. Se rodea con lo que viene antes y después al dar la vuelta, así el loop empata."""
    n, m = len(x), SR // 2
    largo = next_fast_len(n + 2 * m, real=True)
    h = _respuesta(filtros, largo)
    sale = np.empty((n, 2), np.float32)
    for lado in range(2):
        y = np.concatenate([x[-m:, lado], x[:, lado], x[:largo - n - m, lado]]).astype(np.float32)
        sale[:, lado] = irfft(rfft(y) * h, largo)[m:m + n]
    return sale


# ================================================================ medir como se oye

PONDERA = (_bicuadrada("estante", 1500.0, 4.0), _bicuadrada("graves fuera", 38.0, q=0.5))      # ponderación K (ITU BS.1770)


def _energia(x, ventana):
    """Energía media de cada ventana (sin solapar)."""
    w = int(ventana * SR)
    k = len(x) // w
    return np.square(x[:k * w], dtype=np.float64).sum(axis=1).reshape(k, w).mean(axis=1)


def volumen(x):
    """Qué tan fuerte se oye un canal en sus momentos fuertes (dB): el percentil 95 de sus ventanas de 100 ms con sonido. Así un
    golpe suelto y una nota larga se comparan por lo que se oyen, no por lo que callan."""
    e = _energia(filtrar(x, PONDERA), 0.1)
    vivas = e[e > e.max() * 1e-4]
    return 10 * np.log10(np.percentile(vivas, 95) + 1e-14) - 0.691 if len(vivas) else -100.0


def lufs(x):
    """Volumen integrado (LUFS, ITU BS.1770): ventanas de 400 ms que se solapan, sin contar los silencios."""
    e = _energia(filtrar(x, PONDERA), 0.1)
    z = np.convolve(e, np.ones(4) / 4, "valid")
    z = z[10 * np.log10(z + 1e-14) - 0.691 > -70]
    if not len(z):
        return -100.0
    z = z[10 * np.log10(z + 1e-14) > 10 * np.log10(z.mean()) - 10]
    return float(10 * np.log10(z.mean()) - 0.691)


# ================================================================ lo que hace cada canal

def ecualizar(x, canal):
    """El hueco del canal y su tono."""
    grave, agudo = canal.hueco
    filtros = [_bicuadrada("graves fuera", grave, q=q) for q in ((0.541, 1.307) if grave > 60 else (0.707,))]      # 24 o 12 dB por octava
    if agudo < 17000:
        filtros.append(_bicuadrada("agudos fuera", agudo))
    return filtrar(x, filtros + [_bicuadrada("campana", f, db, q) for f, db, q in canal.eq])


def abrir(x, ancho, pan):
    """Ancho y lugar en el estéreo. Cambiar de lugar no cambia el volumen."""
    medio, lado = (x[:, 0] + x[:, 1]) / 2, (x[:, 0] - x[:, 1]) / 2 * ancho
    return np.stack([(medio + lado) * np.float32(np.sqrt(1 - pan)), (medio - lado) * np.float32(np.sqrt(1 + pan))], 1)


BANDAS = np.geomspace(120, 11000, 31)      # un tercio de octava, más o menos lo que separa el oído


class Llave:
    """El tema visto por bandas: dónde y cuándo suena. Los demás canales lo usan para apartarse."""
    N, SALTO = 2048, 512

    def __init__(self, x):
        self.n = len(x)
        F = self._bloques(x.mean(axis=1))
        f = np.fft.rfftfreq(self.N, 1 / SR)
        self.cual = [np.flatnonzero((f >= a * 0.97) & (f < b * 1.03)) for a, b in zip(BANDAS, BANDAS[1:])]
        E = np.stack([(np.abs(F[:, k]) ** 2).sum(axis=1) for k in self.cual])
        db = 10 * np.log10(E + 1e-12)
        fuerte = np.percentile(db.max(axis=0), 90)
        s = np.clip((db - (fuerte - 24)) / 18, 0, 1)      # 0 si la banda está 24 dB por debajo de lo fuerte; 1 si está cerca
        sube = maximum_filter1d(s, 3, axis=1, mode="wrap")
        for i in range(1, 2 * sube.shape[1]):             # baja despacio (unos 90 ms): sin eso, tiembla
            j = i % sube.shape[1]
            sube[:, j] = np.maximum(sube[:, j], sube[:, j - 1] * 0.88)
        centros = np.sqrt(BANDAS[1:] * BANDAS[:-1])
        g = np.stack([np.interp(np.log(np.maximum(f, 20)), np.log(centros), sube[:, i], left=0, right=0) for i in range(sube.shape[1])])
        self.sitio = uniform_filter1d(uniform_filter1d(g, 5, axis=1), 3, axis=0, mode="wrap").astype(np.float32)

    def _bloques(self, x):
        k = int(np.ceil(self.n / self.SALTO))
        idx = (np.arange(k)[:, None] * self.SALTO + np.arange(self.N) - self.N // 2) % self.n
        self.vent = np.hanning(self.N + 1)[:-1].astype(np.float32)
        return np.fft.rfft(x[idx].astype(np.float32) * self.vent, axis=1).astype(np.complex64)

    def apartar(self, x, db):
        """x con hasta 'db' menos, solo donde y cuando suena el tema."""
        g = 10 ** (-db / 20 * self.sitio)
        sale = np.zeros_like(x, dtype=np.float32)
        for lado in range(2):
            y = np.fft.irfft(self._bloques(x[:, lado]) * g, self.N, axis=1) * self.vent
            total, w = np.zeros(self.n), np.zeros(self.n)
            m = self.N // 2
            for j in range(self.N // self.SALTO):      # los bloques que no se pisan van seguidos: se suman de una vez
                parte, ini = y[j::self.N // self.SALTO].reshape(-1), (j * self.SALTO - m) % self.n
                v2 = np.tile(self.vent ** 2, len(parte) // self.N)
                while len(parte):
                    q = min(len(parte), self.n - ini)
                    total[ini:ini + q] += parte[:q]
                    w[ini:ini + q] += v2[:q]
                    parte, v2, ini = parte[q:], v2[q:], 0
            sale[:, lado] = total / np.maximum(w, 1e-6)
        return sale


# ================================================================ el lugar

def cola(espacio, capa, semilla):
    """La respuesta del lugar: unos rebotes sueltos, y después ruido que se apaga por bandas (los medios graves, antes: son los
    que embarran) más las resonancias propias del sitio."""
    seg, oscuro = espacio.salas[capa]
    n = int((seg + espacio.antes) * SR)
    t = np.maximum(0.0, np.arange(n) / SR - espacio.antes)
    ini = int(espacio.antes * SR)
    rng = np.random.default_rng([semilla, int(seg * 100)])
    lados = []
    for _ in range(2):
        z = rng.normal(0, 1, n)
        r = sum(filtro(z, banda, tipo) * np.exp(-6.9 * t / (seg * dura)) * g for banda, tipo, dura, g in (
            ([220.0, 520.0], "bandpass", 0.55, 0.8), ([520.0, 3000.0], "bandpass", 1.0, 1.0),
            (3000.0, "highpass", 0.6, 0.8)))
        r = filtro(filtro(r, float(oscuro)), 260.0, "highpass")
        r[:ini] = 0
        r *= np.minimum(1, t / 0.012)      # la cola entra un poco después que los rebotes
        r /= np.sqrt(np.sum(r ** 2)) + 1e-12
        for _ in range(7):
            r[ini + int(rng.uniform(0.0, 0.055) * SR)] += rng.choice([-1, 1]) * rng.uniform(0.08, 0.2)
        for f, dura, db in espacio.resonancias:
            if f < oscuro:
                r += (10 ** (db / 20) * 13.8 / (SR * dura) * np.exp(-6.9 * t / dura) * (t > 0)
                      * np.sin(2 * np.pi * f * t + rng.uniform(0, 2 * np.pi)))
        lados.append(r)
    return np.stack(lados, 1)


def reverberar(x, h):
    """x por la respuesta h; la cola da la vuelta al loop."""
    n = len(x)
    largo = next_fast_len(n + len(h) - 1, real=True)
    y = irfft(rfft(x.astype(np.float64), largo, axis=0) * rfft(h[:n], largo, axis=0), largo, axis=0)
    y[:len(h) - 1] += y[n:n + len(h) - 1]
    return y[:n]


def _apartar_cola(y, seco, cuanto):
    """La reverb baja mientras suena lo que la produce y asoma en los huecos."""
    e = np.sqrt(np.maximum(0.0, uniform_filter1d(np.square(seco).mean(axis=1), int(0.04 * SR), mode="wrap")))
    e = np.clip(e / (np.percentile(e, 95) + 1e-9), 0, 1)
    return y * (1 - cuanto * uniform_filter1d(e, int(0.08 * SR), mode="wrap"))[:, None]


def garganta(x, abre, cerrado, q):
    """Un filtro que se cierra y se abre a lo largo de la canción. abre(x): 1 = abierto."""
    n, m = len(x), SR
    v = np.clip(abre(np.arange(n) / n), 0, 1)
    corte = cerrado * (18000.0 / cerrado) ** v
    res = 0.707 + (q - 0.707) * (1 - v)
    return np.stack([filtro_movil(np.r_[x[-m:, k], x[:, k]], np.r_[corte[-m:], corte], np.r_[res[-m:], res])[m:] for k in range(2)], 1)


def compuerta(c, cortes):
    """1 donde suena y 0 en los apagones. Baja en los 5 ms de antes y vuelve justo antes del golpe que sigue."""
    e = np.ones(c.p.n)
    for (seccion, cc), pat in cortes.items():
        cc = c.compases_de(seccion, (cc,))[0]
        for i, ch in enumerate(pat):
            if ch == ".":
                e[c.p.muestra(cc * 16 + i * 16 / len(pat)):c.p.muestra(cc * 16 + (i + 1) * 16 / len(pat))] = 0
    w = int(0.005 * SR)
    s = np.concatenate([[0.0], np.cumsum(np.concatenate([e, e[:w]]))])
    return (s[w:w + c.p.n] - s[:c.p.n]) / w


def limitador(x, techo):
    """Baja el volumen un instante alrededor de cada pico que pase de 'techo'. No deforma la onda, y da la vuelta al loop."""
    pico = np.max(np.abs(x), axis=1)
    if pico.max() <= techo:
        return x
    w = int(0.010 * SR) | 1
    g = minimum_filter1d(np.minimum(1.0, techo / np.maximum(pico, 1e-9)), w, mode="wrap")
    return x * uniform_filter1d(g, w, mode="wrap")[:, None]


# ================================================================ mezclar

FINAL = -14.8      # LUFS de la mezcla con todo sonando: el mismo volumen que los prototipos de la versión 1
TOPE = 0.92        # el pico más alto: al comprimir a OGG suben hasta un 5 %


def _canal(c, nombre, canal, baja, llave):
    """Un canal con todo menos su reverb: hueco, tono, volumen, sitio, bombeo y lo que cede al tema."""
    crudo = c.p.buses.pop((nombre, "seco"), None)
    if crudo is None or not crudo.any():
        return None
    y = abrir(ecualizar(crudo, canal), canal.ancho, canal.pan)
    y *= np.float32(10 ** ((canal.nivel - volumen(y)) / 20))
    e = _energia(y, 0.1)
    y = limitador(y, np.sqrt(np.percentile(e[e > e.max() * 1e-4], 95)) * 10 ** (canal.pico / 20))
    if canal.bombeo:
        y *= (1 - canal.bombeo * (1 - baja))[:, None]
    if canal.cede and llave is not None:
        y = llave.apartar(y, canal.cede)
    return y.astype(np.float32)


def mezclar(c, m, medir=False):
    """Las seis capas del mundo, listas para guardar. medir: además, la energía por bandas de cada canal ya en su sitio (para saber
    qué tapa a qué; ver claridad)."""
    p, esp = c.p, m.espacio
    semilla = zlib.crc32(c.nombre.encode()) % 1000
    baja = envolvente_bombeo(p, 1.0, esp.bombeo)
    abierta, calla = compuerta(c, m.cortes), c.silencio()
    temas = {k: _canal(c, k, canal, baja, None) for k, canal in m.mesa.items() if canal.tema}      # primero el tema: los demás le ceden
    llave = Llave(sum(y for y in temas.values() if y is not None))
    capas, bandas = {}, {}
    for capa in CAPAS:
        se_corta, sigue = np.zeros((p.n, 2)), np.zeros((p.n, 2))
        for cruza, destino in ((False, se_corta), (True, sigue)):
            envio, rebote = np.zeros((p.n, 2), np.float32), np.zeros((p.n, 2), np.float32)
            for nombre, canal in m.mesa.items():
                if canal.capa != capa or canal.cruza != cruza:
                    continue
                y = temas.pop(nombre) if canal.tema else _canal(c, nombre, canal, baja, llave)
                if y is None:
                    continue
                destino += y
                if canal.sala is not None:
                    envio += np.float32(10 ** (canal.sala / 20)) * y
                if canal.eco is not None:
                    rebote += np.float32(10 ** (canal.eco / 20)) * y
                if medir:
                    bandas[nombre] = por_bandas(y)
            seco = destino.astype(np.float32)
            if rebote.any():
                rebote = _apartar_cola(eco(rebote, p.paso, esp.eco), seco, 0.4)
                destino += rebote
                envio += (0.3 * rebote).astype(np.float32)
            if envio.any():
                destino += _apartar_cola(reverberar(envio, cola(esp, capa, semilla)), seco, 0.45 if capa != A else 0.2)
        if capa in m.filtros:
            curva, cerrado, q = m.filtros[capa]
            se_corta = garganta(se_corta, c.curva(curva, 1.0), cerrado, q)
        if capa != A:      # Ambiente sigue de fondo en las pausas y en los apagones
            se_corta *= (abierta * calla)[:, None]
        capas[capa] = (se_corta + sigue).astype(np.float32)
    k = 10 ** ((FINAL - lufs(cv.a_intensidad(capas, 7, 1.0))) / 20)
    capas = _sin_clipping({capa: x * np.float32(k) for capa, x in capas.items()})
    return (capas, {nombre: e * np.float32(k * k) for nombre, e in bandas.items()}) if medir else capas


def _sin_clipping(capas):
    """La suma de las capas no pasa de TOPE a ninguna intensidad: donde pasaría, bajan juntas unos milisegundos. Se mira con los
    volúmenes de la v7 y con los de la v5, porque desde aquí no se ve cuáles tiene puestos el juego (ver compositor_v7.peso)."""
    g = np.ones(len(next(iter(capas.values()))))
    for pesos in (5, 7):
        for x in np.linspace(0, 1, 11):      # a media intensidad la suma puede ser mayor que con todo sonando
            pico = np.max(np.abs(cv.a_intensidad(capas, pesos, x)), axis=1)
            g = np.minimum(g, TOPE / np.maximum(pico, TOPE))
    w = int(0.010 * SR) | 1
    g = uniform_filter1d(minimum_filter1d(g, w, mode="wrap"), w, mode="wrap").astype(np.float32)
    return {capa: x * g[:, None] for capa, x in capas.items()}


# ================================================================ cuánto se distingue cada instrumento

OIDO = np.geomspace(45, 15000, 41)


def por_bandas(x, salto=1024, n=4096):
    """La energía de una señal en 40 bandas, cada 23 ms y en cada oído."""
    k = max(1, (len(x) - n) // salto)
    vent, f = np.hanning(n).astype(np.float32), np.fft.rfftfreq(n, 1 / SR)
    sel = [np.flatnonzero((f >= a) & (f < b)) if ((f >= a) & (f < b)).any() else np.array([np.argmin(np.abs(f - (a + b) / 2))])
           for a, b in zip(OIDO, OIDO[1:])]
    sale = np.zeros((40, k, 2), np.float32)
    for lado in range(2):
        for a in range(0, k, 512):
            b = min(k, a + 512)
            idx = np.arange(a, b)[:, None] * salto + np.arange(n)
            S = np.abs(np.fft.rfft(x[idx, lado].astype(np.float32) * vent, axis=1)) ** 2
            sale[:, a:b, lado] = np.stack([S[:, s].sum(axis=1) for s in sel])
    return sale


def claridad(uno, todo):
    """Qué parte de un instrumento se oye por encima de todo lo demás en los momentos en que suena: 100 = entero, 0 = tapado.
    uno y todo: por_bandas() del instrumento y de la mezcla completa."""
    fc = np.sqrt(OIDO[1:] * OIDO[:-1])
    peso = (10 ** ((4.0 / (1 + (1500 / fc) ** 2) - 10 * np.log10(1 + (60 / fc) ** 4)) / 10))[:, None, None]
    fuerza = (uno * peso).sum(axis=(0, 2))
    if not fuerza.max() > 0:
        return None
    activo = fuerza > np.percentile(fuerza[fuerza > fuerza.max() * 1e-6], 95) * 0.01
    e, resto = uno[:, activo], np.maximum(todo - uno, 0)[:, activo] + 1e-14
    sobresale = (10 * np.log10(e / resto + 1e-9)).max(axis=2)
    w = (e * peso).sum(axis=2)
    w = w ** 0.3 * (w > w.max(axis=0) * 10 ** -2.5)
    return float(((w * np.clip((sobresale + 6) / 12, 0, 1)).sum(axis=0) / (w.sum(axis=0) + 1e-12)).mean() * 100)
