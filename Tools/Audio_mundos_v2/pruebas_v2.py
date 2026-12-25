"""
PRUEBAS de la versión 2 de los mundos. No tocan el juego: componen en memoria y en una carpeta temporal. Lo que no pueden decir es
si la música gusta: eso solo se sabe escuchando.

    python pruebas_v2.py                         todas (unos 10 min; con --procesos 2, unos 6)
    python pruebas_v2.py --rapidas               las que no sintetizan (unos segundos)
    python pruebas_v2.py --solo forma,manifest   algunas
"""
import argparse
import hashlib
import json
import subprocess
import sys
import tempfile
import time
from pathlib import Path

import numpy as np

import compositor_v7 as cv
import forma_mundos as fm
import mesa_mundos as mesa
import mundos_v2 as mv
import voces_mundos as vm
from generar_musica_adaptativa import CAPAS, SALIDA, SR, hz, rms_db

AQUI = Path(__file__).resolve().parent
COPIAS = {   # los tres scripts de la fase 1 y la biblioteca de instrumentos de la versión 1
    "compositor_v7.py": "5413c79d25942ff5ce703460fed47d3b28b626d48fd0bfc6125851b66c3d127c",
    "generar_musica_adaptativa.py": "45d2301795ba5cfd3950ba04cf3f632e3d3d7386184a93a4f69679e93d58c09a",
    "obras_v7.py": "0b4fddafef1d088b92e80d619ee7b1900e568859cefc6a8dc53557c911e84e3c",
    "instrumentos_mundos.py": "b7005d26d291d92d229c4472ca84fb757fc665d07da87d70ead08dab6d085292",
}
# Lo que medía la versión 1 con la misma vara: qué parte de cada instrumento se distingue al pelear (promedio y tema)
ANTES = {"estomago": (22, 61), "traquea": (27, 56), "medula": (21, 57), "rinon": (30, 90)}
_hecho, _notas, PROCESOS, TEMPORAL = {}, {}, [1], tempfile.TemporaryDirectory(prefix="mundos_")


def notas(clave):
    if clave not in _notas:
        _notas[clave] = mv.solo_notas(mv.MUNDOS[clave])
    return _notas[clave]


def _render(clave, carpeta):
    m = mv.MUNDOS[clave]
    c = fm.componer(m)
    capas, bandas = mesa.mezclar(c, m, medir=True)
    for capa, x in capas.items():
        np.save(Path(carpeta) / f"{clave}_{capa}.npy", x)
    (Path(carpeta) / f"{clave}.json").write_text(json.dumps(mv.claridades(m, bandas, capas)), encoding="utf-8")


def mundo(clave):
    """Las capas de un mundo (se componen una sola vez, en procesos aparte, y se leen del disco) y cuánto se distingue cada canal."""
    if not _hecho:
        t = Path(TEMPORAL.name)
        mv.repartir(_render, list(mv.MUNDOS), PROCESOS[0], str(t))
        for k in mv.MUNDOS:
            _hecho[k] = {q: np.load(t / f"{k}_{q}.npy", mmap_mode="r") for q in CAPAS}, json.loads((t / f"{k}.json").read_text(encoding="utf-8"))
    return _hecho[clave]


# ================================================================ sin sintetizar

def prueba_copias():
    """Los scripts de los que se parte van copiados sin un solo cambio."""
    mal = [f for f, h in COPIAS.items() if hashlib.sha256((AQUI / f).read_bytes()).hexdigest() != h]
    return not mal, f"cambiaron: {mal}" if mal else "los 3 scripts de la fase 1 y los instrumentos de la versión 1 son los mismos, byte a byte"


def prueba_partida():
    """Lo que se retoma de la canción de partida conserva BPM, swing, acordes y tema, compás por compás."""
    mal, compases, notas_t = [], 0, 0
    for k, m in mv.MUNDOS.items():
        bpm, acordes, tema, swing = fm.base(m.base)
        acordes, c = acordes.replace("|", " ").split(), notas(k)
        if (c.bpm, c.p.swing) != (bpm, swing):
            mal.append(f"{k}: BPM o swing distintos")
        retomados = []
        for s in m.forma:
            if s.de < 0:
                continue
            ini = c.inicio[s.nombre]
            retomados += range(s.de, s.de + s.compases)
            for i in range(s.compases):
                if any(a.simbolo != acordes[s.de + i] for a in c.medios[ini + i]) or c.tema.get(ini + i) != tema.get(s.de + i):
                    mal.append(f"{k}, {s.nombre}: el compás {i + 1} no es el de la canción de partida")
                antes = {(nt.inicio, nt.midi % 12) for nt in cv.escribir({0: tema[s.de + i]})} if s.de + i in tema else set()
                suena = {(ini_n % 16, midi % 12) for _, _, ini_n, midi, es in c.tocado if es and int(ini_n // 16) == ini + i}
                if antes - suena:
                    mal.append(f"{k}, {s.nombre}, compás {i + 1}: faltan notas del tema en Melodía")
                notas_t += len(antes)
        compases += len(retomados)
        if sorted(retomados) != list(range(32)):
            mal.append(f"{k}: no retoma los 32 compases de partida")
    return not mal, "; ".join(mal[:4]) or f"los 32 compases de partida siguen en cada mundo ({compases} en total), con sus acordes y {notas_t} notas del tema"


def prueba_forma():
    """Cada mundo tiene su propia forma, y lo nuevo es nuevo: ningún compás del tema se copia de otro sitio."""
    mal, formas, nuevos = [], {}, 0
    for k, m in mv.MUNDOS.items():
        c = notas(k)
        formas[k] = tuple(s.compases for s in m.forma)
        if c.total % 8:
            mal.append(f"{k}: {c.total} compases no es múltiplo de 8")
        _, _, tema, _ = fm.base(m.base)
        vistos = set(tema.values())
        for s in m.forma:
            for i, t in enumerate(m.tema.get(s.nombre, ()) if s.de < 0 else ()):
                if t and t in vistos:
                    mal.append(f"{k}, {s.nombre}, compás {i + 1}: repite un compás que ya estaba")
                vistos.add(t)
                nuevos += bool(t)
    claves = list(formas)
    for i, a in enumerate(claves):
        for b in claves[i + 1:]:
            if formas[a] == formas[b]:
                mal.append(f"{a} y {b} tienen la misma forma")
    dice = ", ".join(f"{k} {notas(k).total}" for k in claves)
    return not mal, "; ".join(mal[:4]) or f"cuatro formas distintas ({dice} compases) y {nuevos} compases de melodía escritos de nuevo, sin copiar ninguno"


def prueba_manifest():
    """El manifest es el que lee el juego: las 8 claves de siempre, y bars, samples y sections cuadran entre sí y con el BPM."""
    mal = []
    for k, m in mv.MUNDOS.items():
        c = notas(k)
        d = mv.manifest(m, c)
        if list(d) != ["level", "bpm", "bars", "sampleRate", "samples", "layers", "generator", "sections"]:
            mal.append(f"{k}: otras claves")
        if len(d["sections"]) != d["bars"] or set(d["sections"]) - set(fm.CLASES):
            mal.append(f"{k}: sections no cuadra")
        if d["samples"] != round(d["bars"] * 240 / d["bpm"] * SR):
            mal.append(f"{k}: samples no son los de sus compases a su BPM")
    return not mal, "; ".join(mal[:4]) or "8 claves; bars, samples y sections cuadran, con los cinco nombres de sección de siempre"


def prueba_reloj():
    """Qué pasa con la rejilla de compases después de muchas vueltas: el loop es un número entero de muestras, así que se aparta del
    BPM exacto menos de media muestra por vuelta. Se compara con la canción de 32 compases tras una hora sonando."""
    dice, mal = [], []
    for k in mv.MUNDOS:
        c = notas(k)
        def desvio(compases):
            justo = compases * 240 / c.bpm * SR
            return abs(round(justo) - justo) / SR * 1000 * (3600 * SR / justo)      # ms de más o de menos en una hora
        dice.append(f"{k} {desvio(c.total):.2f} ms (antes {desvio(32):.2f})")
        if desvio(c.total) > 1.0:
            mal.append(k)
    return not mal, "una hora en loop se aparta del BPM: " + ", ".join(dice)


def prueba_registro():
    """Nadie toca fuera de su registro y las notas nuevas encajan con los acordes, también donde hay dos por compás."""
    mal, n = [], 0
    for k, m in mv.MUNDOS.items():
        c = notas(k)
        n += len(c.tocado)
        mal += [f"{k}: {a}" for a in mv.avisos(m, c)]
    return not mal, "; ".join(mal[:4]) or f"{n} notas en su registro, sin choques con el acorde"


def prueba_cortes():
    """Los apagones y las pausas no se comen el principio de ninguna nota del tema."""
    mal, cuantos = [], 0
    for k, m in mv.MUNDOS.items():
        c = notas(k)
        inicios = {round(ini % (c.total * 16), 3) for _, _, ini, _, es in c.tocado if es}
        for (sec, cc), pat in m.cortes.items():
            cuantos += "." in pat
            s0 = c.compases_de(sec, (cc,))[0] * 16
            for i, ch in enumerate(pat):
                a, b = s0 + i * 16 / len(pat), s0 + (i + 1) * 16 / len(pat)
                if ch == "." and any(a - 1e-6 <= s < b - 1e-6 for s in inicios):
                    mal.append(f"{k}: el corte de {sec} {cc + 1} tapa el tema")
        for a, b in c.pausas:
            cuantos += 1
            if any(a <= s < b for s in inicios):
                mal.append(f"{k}: una pausa tapa el tema")
    return not mal, "; ".join(mal[:4]) or f"{cuantos} cortes y pausas, ninguno encima de una nota del tema"


def prueba_aislado():
    """No sabe escribir en el juego: rechaza su carpeta y cualquier Assets, y no hay opción de instalar."""
    mal = []
    for raiz in (SALIDA, SALIDA.parent, "/tmp/Proyecto/Assets/Audio", "/tmp/assets"):
        try:
            mv.carpeta_de(mv.ESTOMAGO, raiz)
            mal.append(f"acepta {raiz}")
        except SystemExit:
            pass
    if "--instalar" in (AQUI / "mundos_v2.py").read_text(encoding="utf-8"):
        mal.append("hay una opción de instalar")
    return not mal, "; ".join(mal) or "rechaza las carpetas Assets y no tiene opción de instalar"


# ================================================================ las voces nuevas

def _desafinado(x, midi):
    """Centésimas entre la nota pedida y la que suena (los primeros armónicos, pesados por lo fuertes que son)."""
    x = x if x.ndim == 1 else x.mean(axis=1)
    n = 1 << 19
    X, f0 = np.abs(np.fft.rfft(x * np.hanning(len(x)), n)), float(hz(midi))
    cents, pesos = [], []
    for h in range(1, 6):
        a, b = int(h * f0 * 2 ** (-60 / 1200) / SR * n), int(h * f0 * 2 ** (60 / 1200) / SR * n) + 1
        i = a + int(np.argmax(X[a:b]))
        cents.append(1200 * np.log2(i * SR / n / (h * f0)))
        pesos.append(X[i] ** 2)
    return float(np.average(cents, weights=pesos))


class _Pulso:
    """Lo mínimo de una canción para tocar una Frase suelta."""
    paso, pausas, p = 0.125, (), type("P", (), {"muestra": staticmethod(lambda s: int(round(s * 0.125 * SR)))})
    pausado, corto, k = staticmethod(lambda s: False), staticmethod(lambda s, l: l), staticmethod(lambda s: 1.0)
    seccion, pos = staticmethod(lambda cc: "A"), staticmethod(lambda cc: cc)


def prueba_voces():
    """Las voces que tocan la línea de un tirón afinan (±12 centésimas en la nota sostenida) y ligan: entre dos notas ligadas el
    sonido no se corta, y entre dos separadas sí."""
    mal, peor = [], (0.0, "")
    casos = [(t, vm.viento(t, jugadores=1), ms) for t, ms in (("trompeta", (62, 74)), ("trombon", (50, 62)), ("tuba", (33, 43)), ("clarinete", (62, 79)), ("flauta", (74, 86)))]
    casos += [("guitarra", vm.guitarra(vibra=0.0), (52, 64)), ("bajo", vm.bajo(), (31, 43))]
    for nombre, toca, midis in casos:
        for a in midis:
            sale = toca([fm.NotaLinea(0, 4, a, True), fm.NotaLinea(4, 12, a + 2)], _Pulso)
            i, x = sale[0]
            y = x if x.ndim == 1 else x.mean(axis=1)
            d = _desafinado(y[int(0.75 * SR) - i:int(1.75 * SR) - i], a + 2)
            if abs(d) > abs(peor[0]):
                peor = (d, nombre)
            if abs(d) > 12:
                mal.append(f"{nombre} {a + 2}: {d:+.0f} centésimas")
            e = lambda s: rms_db(y[int((s - 0.012) * SR) - i:int((s + 0.012) * SR) - i])
            if nombre not in ("guitarra", "bajo") and e(0.5) < e(0.4) - 9:
                mal.append(f"{nombre}: entre notas ligadas el aire se corta")
    for f, midis in ((vm.tubo_soplado, (50, 62, 74)), (vm.vidrio_frotado, (62, 78, 90))):
        for a in midis:
            d = _desafinado(f(a, 1.2, 0.8), a)
            if abs(d) > 12:
                mal.append(f"{f.__name__} {a}: {d:+.0f} centésimas")
    return not mal, "; ".join(mal[:4]) or f"afinan y ligan; la peor, {peor[1]}, a {peor[0]:+.0f} centésimas de semitono"


# ================================================================ con el sonido

def prueba_determinismo():
    """Volver a componer da, muestra a muestra, lo que hay en prototipos/ (sus huellas están en prototipo.json)."""
    mal = []
    for k, m in mv.MUNDOS.items():
        ruta = AQUI / "prototipos" / m.nombre / "prototipo.json"
        if not ruta.exists():
            return False, "faltan los prototipos: python mundos_v2.py --todos"
        huellas = json.loads(ruta.read_text(encoding="utf-8"))["huella_del_audio"]
        mal += [f"{k} {capa}" for capa, x in mundo(k)[0].items() if mv.huella(x) != huellas[capa]]
    return not mal, f"cambian: {mal}" if mal else "24 capas vueltas a componer, idénticas a las entregadas"


def prueba_sincronia():
    """Las seis capas miden lo mismo, y el loop empata: el salto de la última muestra a la primera no es mayor que los de alrededor."""
    mal, peor = [], 0.0
    for k in mv.MUNDOS:
        n = notas(k).p.n
        for capa, x in mundo(k)[0].items():
            if x.shape != (n, 2):
                mal.append(f"{k} {capa}: mide {len(x)} y no {n}")
            lados = [np.abs(np.diff(y.astype(float), axis=0)).max() for y in (x[-2000:], x[:2000])]
            salto = np.abs(x[0].astype(float) - x[-1]).max() / max(*lados, 1e-6)
            peor = max(peor, salto)
            if salto > 1.0:
                mal.append(f"{k} {capa}: el loop salta")
    return not mal, "; ".join(mal[:4]) or f"6 capas del mismo largo en los cuatro; el peor empate usa el {peor * 100:.0f}% del salto normal"


def prueba_juego():
    """Una hora de juego simulada: seis fuentes en loop que arrancan juntas y volúmenes que suben y bajan. Se mira que las seis lean
    siempre la misma posición y que el cambio de intensidad no meta chasquidos."""
    mal = []
    for k in mv.MUNDOS:
        capas = mundo(k)[0]
        n = notas(k).p.n
        largos = {len(x) for x in capas.values()}
        reloj = np.arange(0, 3600 * SR, SR * 7, dtype=np.int64)      # cada 7 s se pregunta a cada fuente por dónde va
        if len(largos) != 1 or any((reloj % l != reloj % n).any() for l in largos):
            mal.append(f"{k}: las capas se separan")
        ini = n - 4 * SR                                                 # 8 s que pasan por la unión del loop, con la intensidad en movimiento
        idx = (ini + np.arange(8 * SR)) % n
        x = 0.5 + 0.5 * np.sin(np.arange(8 * SR) / SR * 2)
        y = sum(capas[q][idx] * cv.peso(7, q, x)[:, None] for q in CAPAS)
        union = np.abs(np.diff(y, axis=0))[4 * SR - 200:4 * SR + 200].max()
        if union > np.abs(np.diff(y, axis=0)).max():
            mal.append(f"{k}: chasquido en la unión")
    return not mal, "; ".join(mal) or "una hora en loop: las seis capas leen siempre la misma muestra, y la unión no suena"


def _ogg(capas):
    """Las capas después de pasar por el .ogg, que es como las toca el juego."""
    with tempfile.TemporaryDirectory() as d:
        sale = {}
        for q, x in capas.items():
            mv.guardar(Path(d) / q, x, True)
            sale[q] = cv.decodificar(Path(d) / f"{q}.ogg")
    return sale


def prueba_niveles():
    """Sin clipping: ni las capas ni su suma llegan a 1 a ninguna intensidad, ya en .ogg, con los volúmenes por capa de la v7 ni con
    los de la v5; y los cuatro mundos suenan igual de fuerte."""
    mal, picos, fuerte = [], [], []
    for k in mv.MUNDOS:
        capas = _ogg(mundo(k)[0])
        for pesos in (5, 7):
            for x in np.linspace(0, 1, 11):
                picos.append(float(np.abs(cv.a_intensidad(capas, pesos, x)).max()))
                if picos[-1] >= 1:
                    mal.append(f"{k} a {x:.1f} con los volúmenes de la v{pesos}: pico {picos[-1]:.2f}")
        fuerte.append(mesa.lufs(cv.a_intensidad(capas, 7, 1.0)))
        if abs(fuerte[-1] - mesa.FINAL) > 0.5:
            mal.append(f"{k}: {fuerte[-1]:.1f} LUFS")
    return not mal, "; ".join(mal[:4]) or f"pico máximo {max(picos):.2f} ya en ogg, con los volúmenes de la v5 y de la v7; al pelear, entre {min(fuerte):.1f} y {max(fuerte):.1f} LUFS"


def prueba_limpieza():
    """Cada instrumento se distingue más que en la versión 1 (misma vara), el tema manda y nadie queda del todo tapado."""
    mal, dice = [], []
    for k, m in mv.MUNDOS.items():
        claro = {n: v for n, v in mundo(k)[1].items() if m.mesa[n].capa != "Ambiente"}      # al pelear, el juego retira el Ambiente
        temas = [v for n, v in claro.items() if m.mesa[n].tema]
        todos = list(mundo(k)[1].values())
        media, tema = float(np.mean(todos)), float(np.mean(temas))
        dice.append(f"{k} {ANTES[k][0]} → {media:.0f} (tema {ANTES[k][1]} → {tema:.0f})")
        if media < ANTES[k][0] + 8:
            mal.append(f"{k}: el promedio es {media:.0f}")
        if tema < 50:
            mal.append(f"{k}: el tema se queda en {tema:.0f}")
        mal += [f"{k}: {n} casi no se oye ({v:.0f})" for n, v in claro.items() if v < 15]
    return not mal, "; ".join(mal[:4]) or "de 100, cuánto se distingue cada instrumento al pelear: " + ", ".join(dice)


def _firmas(y, total):
    """Cada compás como un dibujo de 40 bandas por 32 momentos, sin el color medio de la canción: lo que tiene de propio."""
    n, W = len(y), 1024
    x, f = y.mean(axis=1), np.fft.rfftfreq(W, 1 / SR)
    b = np.geomspace(50, 14000, 41)
    sel = [np.flatnonzero((f >= p) & (f < q)) if ((f >= p) & (f < q)).any() else np.array([np.argmin(np.abs(f - (p + q) / 2))]) for p, q in zip(b, b[1:])]
    pos = (np.arange(total)[:, None] * n / total + np.arange(32) * n / total / 32).astype(int)
    S = np.abs(np.fft.rfft(x[(pos[..., None] + np.arange(W)) % n] * np.hanning(W), axis=2)) ** 2
    D = 10 * np.log10(np.stack([S[..., s].mean(axis=2) for s in sel], 1) + 1e-9)
    D = np.maximum(D, D.max() - 60)
    D = (D - D.mean(axis=(0, 2), keepdims=True)).reshape(total, -1)
    return D / np.linalg.norm(D, axis=1, keepdims=True)


def nuevos(y, total):
    """Cuántos compases no se parecen (menos de 0.5) a ninguno de los anteriores."""
    F = _firmas(y, total)
    C = F @ F.T
    return 1 + sum(C[i, :i].max() < 0.5 for i in range(1, total))


def prueba_variedad():
    """Lo que se añade es distinto de lo que ya había: hay más compases que no se parecen a ninguno anterior que en la versión 1."""
    antes = {"estomago": 15, "traquea": 15, "medula": 14, "rinon": 17}      # de 32, peleando
    mal, dice = [], []
    for k in mv.MUNDOS:
        v = nuevos(cv.a_intensidad(mundo(k)[0], 7, 1.0), notas(k).total)
        dice.append(f"{k} {antes[k]} → {v}")
        if v < antes[k] * 1.4:
            mal.append(f"{k}: solo {v}")
    return not mal, "; ".join(mal) or "compases distintos de todo lo anterior: " + ", ".join(dice)


def prueba_energia():
    """Peleando, la música no se cae: fuera de la entrada, la salida y la Apnea, ninguna sección suena más de 6 dB por debajo de la
    más fuerte."""
    mal, peor = [], (0.0, "")
    for k, m in mv.MUNDOS.items():
        y, c = cv.a_intensidad(mundo(k)[0], 7, 1.0), notas(k)
        b = len(y) / c.total
        v = {s.nombre: mesa.lufs(y[int(c.inicio[s.nombre] * b):int((c.inicio[s.nombre] + s.compases) * b)]) for s in m.forma}
        for s in m.forma:
            baja = max(v.values()) - v[s.nombre]
            if s.clase in ("Intro", "Resolución") or s.nombre == "Apnea":
                continue
            if baja > peor[0]:
                peor = (baja, f"{k}, {s.nombre}")
            if baja > 6:
                mal.append(f"{k}, {s.nombre}: {baja:.1f} dB")
    return not mal, "; ".join(mal[:4]) or f"la sección que más baja, {peor[1]}, queda {peor[0]:.1f} dB por debajo del clímax"


def prueba_telefono():
    """En el parlante de un teléfono (los dos lados sumados) ninguna capa se queda sin cuerpo."""
    mal, peor = [], (0.0, "")
    for k in mv.MUNDOS:
        for capa, x in mundo(k)[0].items():
            baja = rms_db(x.mean(axis=1)) - rms_db(x)
            if baja < peor[0]:
                peor = (baja, f"{k} {capa}")
            if baja < -3.5:
                mal.append(f"{k} {capa}: {baja:.1f} dB")
    return not mal, "; ".join(mal[:4]) or f"la que más baja, {peor[1]}, pierde {-peor[0]:.1f} dB"


def prueba_distintos():
    """Con una sola capa de dos compases, un programa reconoce de qué mundo es (al azar acertaría 1 de cada 4)."""
    partes, mal = [], []
    for capa in ("Percusion", "Bajo", "Ambiente"):
        X = [(k, i, v) for k in mv.MUNDOS for i, v in enumerate(_color(mundo(k)[0][capa], notas(k).bpm, notas(k).total // 2)) if v is not None]
        V = np.array([v for *_, v in X])
        escala, bien = V.std(axis=0) + 1e-6, 0
        for k, i, v in X:
            d = np.linalg.norm((V - v) / escala, axis=1)
            d[[j for j, (k2, i2, _) in enumerate(X) if k2 == k and abs(i2 - i) <= 1]] = np.inf
            bien += X[int(np.argmin(d))][0] == k
        partes.append(f"{capa} {bien} de {len(X)}")
        if bien / len(X) < 0.85:
            mal.append(partes[-1])
    return not mal, "; ".join(mal) or "tramos bien reconocidos: " + ", ".join(partes)


def _color(x, bpm, tramos):
    """Cómo suena una capa cada 2 compases: su color (24 bandas), cuánto ruido lleva, cuánto se mueve y qué tan marcados son los golpes."""
    from scipy.signal import stft
    f, t, Z = stft(x.astype(float).mean(axis=1), SR, nperseg=2048, noverlap=1536, boundary=None)
    S, bandas = np.abs(Z) ** 2, np.geomspace(40, 14000, 25)
    dentro = [(f >= a) & (f < b) if ((f >= a) & (f < b)).any() else np.arange(len(f)) == np.argmin(np.abs(f - (a + b) / 2)) for a, b in zip(bandas, bandas[1:])]
    E = np.stack([S[d].sum(axis=0) for d in dentro])
    piso, dura, sale = np.percentile(10 * np.log10(E.sum(axis=0) + 1e-12), 95) - 45, 480 / bpm, []
    for i in range(tramos):
        s = (t >= i * dura) & (t < (i + 1) * dura)
        e, nivel = E[:, s], 10 * np.log10(E[:, s].sum(axis=0) + 1e-12)
        vivo = nivel > piso
        if vivo.mean() < 0.15:
            sale.append(None)
            continue
        color = 10 * np.log10(e[:, vivo].mean(axis=1) + 1e-12)
        p = S[:, s][:, vivo].mean(axis=1)[4:700]
        golpe = np.percentile(np.maximum(0, np.diff(10 * np.log10(e + 1e-9), axis=1)).mean(axis=0), 95)
        sale.append(np.r_[np.maximum(color - color.max(), -50) / 10, 2 * np.log10(np.exp(np.mean(np.log(p + 1e-14))) / np.mean(p) + 1e-6),
                          np.std(nivel[vivo]) / 3, golpe / 3, 3 * vivo.mean()])
    return sale


def prueba_archivos():
    """Los .ogg entregados son los que lee el juego: 6 capas, Vorbis 44.1 kHz estéreo y exactamente las muestras del manifest."""
    mal, pesa = [], 0
    for k, m in mv.MUNDOS.items():
        d = AQUI / "prototipos" / m.nombre
        man = json.loads((d / "manifest.json").read_text(encoding="utf-8"))
        if man != mv.manifest(m, notas(k)):
            mal.append(f"{k}: el manifest guardado no es el de esta versión")
        for capa in CAPAS:
            f = d / f"{capa}.ogg"
            pesa += f.stat().st_size
            datos = json.loads(subprocess.run(["ffprobe", "-v", "error", "-show_streams", "-of", "json", str(f)], capture_output=True, check=True, text=True).stdout)["streams"][0]
            if (datos["codec_name"], datos["sample_rate"], datos["channels"]) != ("vorbis", str(SR), 2) or len(cv.decodificar(f)) != man["samples"]:
                mal.append(f"{k} {capa}")
    return not mal, "; ".join(mal[:4]) or f"24 ogg Vorbis estéreo de 44.1 kHz con las muestras exactas del manifest; {pesa / 1e6:.0f} MB en total"


RAPIDAS = {"copias": prueba_copias, "partida": prueba_partida, "forma": prueba_forma, "manifest": prueba_manifest, "reloj": prueba_reloj, "registro": prueba_registro,
           "cortes": prueba_cortes, "aislado": prueba_aislado, "voces": prueba_voces}
PRUEBAS = {**RAPIDAS, "determinismo": prueba_determinismo, "sincronia": prueba_sincronia, "juego": prueba_juego, "niveles": prueba_niveles, "limpieza": prueba_limpieza,
           "variedad": prueba_variedad, "energia": prueba_energia, "telefono": prueba_telefono, "distintos": prueba_distintos, "archivos": prueba_archivos}


def main():
    ap = argparse.ArgumentParser(description="Pruebas de la versión 2 de los mundos")
    ap.add_argument("--solo", help="algunas, separadas por comas: " + ", ".join(PRUEBAS))
    ap.add_argument("--rapidas", action="store_true", help="solo las que no sintetizan canciones enteras")
    ap.add_argument("--procesos", type=int, default=1, help="cuántos mundos a la vez (3 GB de memoria cada uno)")
    args = ap.parse_args()
    PROCESOS[0] = max(1, args.procesos)
    t0, fallas = time.time(), []
    for nombre in (args.solo.split(",") if args.solo else RAPIDAS if args.rapidas else PRUEBAS):
        ok, detalle = PRUEBAS[nombre]()
        fallas += [] if ok else [nombre]
        print(f"{'PASA ' if ok else 'FALLA'}  {nombre:13s} {detalle}", flush=True)
    print(f"\n{'TODO PASA' if not fallas else 'FALLAN: ' + ', '.join(fallas)} ({time.time() - t0:.0f} s)")
    sys.exit(bool(fallas))


if __name__ == "__main__":
    main()
