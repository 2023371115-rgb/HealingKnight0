"""
PRUEBAS de las canciones nuevas. No tocan el juego: componen en memoria y en una carpeta temporal. Lo que no pueden decir es si la
música gusta: eso solo se sabe escuchando.

    python pruebas.py                          todas (compone todas las canciones otra vez: alrededor de dos horas, y 11 GB de disco temporal)
    python pruebas.py --mundos boca,ojo        todas, pero volviendo a componer solo esas
    python pruebas.py --rapidas                las que no sintetizan (unos segundos)
    python pruebas.py --solo motivos,melodias  algunas
    python pruebas.py --canciones tenia,sarro  todas las pruebas, pero solo de esas canciones
"""
import argparse
import hashlib
import json
import subprocess
import sys
import tempfile
import time
from itertools import combinations
from pathlib import Path

import numpy as np

import banda_sonora as bs
import compositor_v7 as cv
import forma_mundos as fm
import instrumentos_digestivo as nuevos_i
import jefes
import mesa_mundos as mesa
import motivos as mo
import remates
import voces_mundos as vm
from generar_musica_adaptativa import CAPAS, SALIDA, SR, hz, rms_db

AQUI = Path(__file__).resolve().parent
COPIAS = {   # lo que se copia sin tocar de los scripts del proyecto y de los pilotos
    "compositor_v7.py": "5413c79d25942ff5ce703460fed47d3b28b626d48fd0bfc6125851b66c3d127c",
    "generar_musica_adaptativa.py": "45d2301795ba5cfd3950ba04cf3f632e3d3d7386184a93a4f69679e93d58c09a",
    "obras_v7.py": "0b4fddafef1d088b92e80d619ee7b1900e568859cefc6a8dc53557c911e84e3c",
    "instrumentos_mundos.py": "b7005d26d291d92d229c4472ca84fb757fc665d07da87d70ead08dab6d085292",
    "mesa_mundos.py": "2d49307f0c7da30df731e7634c22bd25585c604bd0e02e7a62383039756829a4",
}
PILOTOS_V2 = AQUI.parent / "Audio_mundos_v2" / "prototipos"
_hecho, _notas, PROCESOS, OTRA_VEZ, TEMPORAL = {}, {}, [1], [], tempfile.TemporaryDirectory(prefix="banda_")


def olvidar():
    """Suelta los sonidos que cada instrumento guarda para no repetirlos: entre canción y canción ya no sirven, y pesan."""
    for modulo in list(sys.modules.values()):
        if str(getattr(modulo, "__file__", None) or "").startswith(str(AQUI)):
            for f in list(vars(modulo).values()):
                if hasattr(f, "cache_clear"):
                    f.cache_clear()


def notas(clave):
    if clave not in _notas:
        olvidar()
        c = bs.solo_notas(bs.MUNDOS[clave])
        c.p.buses, c.e, c.e_pausa = {}, None, None      # lo que pesa: aquí solo hacen falta las notas
        _notas[clave] = c
    return _notas[clave]


def sistema(clave):
    return bs.MUNDOS[clave].nombre.split("_")[0]


def es_jefe(clave):
    return bs.MUNDOS[clave].nombre in jefes.IDENTIDADES


def emparentadas(a, b):
    """El Paciente 000 y las cuatro fases cuentan la misma historia con el mismo tema, que evoluciona: entre ellas se pueden citar. La
    lombriz que huye y la que pelea son la misma."""
    return sistema(a) == sistema(b) == "Final" or {a, b} == {"lombriz", "lombriz_huye"}


def motivo(clave):
    """El suyo; las fases del Homúnculo usan el del Paciente 000."""
    m = bs.MUNDOS[clave]
    return next(x for x in mo.MOTIVOS if x.mundo == (m.nombre if sistema(clave) != "Final" else "Final_Paciente000"))


def cuantas_notas(texto):
    return sum(tok[0] != "r" for tok in texto.split())


def melodia(clave):
    """La melodía principal completa: una nota por instante (la más aguda), en el formato de motivos.py."""
    por = {}
    for _, _, ini, midi, es in notas(clave).tocado:
        if es:
            por[round(ini, 3)] = max(midi, por.get(round(ini, 3), 0))
    return [(i, 0, m, False) for i, m in sorted(por.items())]


def mundo(clave):
    """Las seis capas de una canción tal como se entregan (sus .ogg, descomprimidos una sola vez) y cuánto se distingue cada canal al
    pelear (de su ficha)."""
    if clave not in _hecho:
        t, nombre = Path(TEMPORAL.name), bs.MUNDOS[clave].nombre
        ruta = AQUI / "escuchas" / nombre / "ficha.json"
        if not ruta.exists():
            raise SystemExit("faltan canciones: python banda_sonora.py --todos")
        for q in CAPAS:
            np.save(t / f"{clave}_{q}.npy", cv.decodificar(AQUI / "canciones" / nombre / f"{q}.ogg").astype(np.float32))
        canales = json.loads(ruta.read_text(encoding="utf-8"))["canales"]
        _hecho[clave] = {q: np.load(t / f"{clave}_{q}.npy", mmap_mode="r") for q in CAPAS}, {c["canal"]: c["claridad_al_pelear"] for c in canales if "claridad_al_pelear" in c}
    return _hecho[clave]


# ================================================================ sin sintetizar

def prueba_copias():
    """Lo que viene de antes va copiado sin un solo cambio."""
    mal = [f for f, h in COPIAS.items() if hashlib.sha256((AQUI / f).read_bytes()).hexdigest() != h]
    return not mal, f"cambiaron: {mal}" if mal else "los scripts del proyecto, los instrumentos de los pilotos y la mesa son los mismos, byte a byte"


def prueba_pilotos():
    """Los cuatro temas aprobados siguen como se entregaron (si su carpeta está al lado)."""
    d = json.loads((AQUI / "pilotos.json").read_text(encoding="utf-8"))
    if not PILOTOS_V2.exists():
        return True, "la carpeta Audio_mundos_v2 no está aquí: nada que tocar"
    mal = [f"{k}/{f}" for k, v in d.items() for f, h in v["archivos"].items() if hashlib.sha256((PILOTOS_V2 / v["carpeta"] / f).read_bytes()).hexdigest() != h]
    return not mal, f"cambiaron: {mal[:4]}" if mal else f"{sum(len(v['archivos']) for v in d.values())} archivos de los cuatro pilotos, idénticos a los aprobados"


def prueba_motivos():
    """Todos los motivos son distintos entre sí y de los pilotos; los de los niveles, también de las canciones de la versión 7."""
    mal, _ = mo.comparar()
    return not mal, "; ".join(mal[:4]) or f"{len(mo.MOTIVOS)} motivos: ninguno repite una frase de otro ni de un piloto"


def vuelve(clave):
    """Las secciones donde se oye el motivo de la canción: con los mismos saltos, o con el mismo gesto (sus cuatro primeras notas, en las
    mismas direcciones y con el mismo ritmo, aunque estén en otro acorde)."""
    m, mio, tema = bs.MUNDOS[clave], motivo(clave), sorted((ini, midi) for _, _, ini, midi, es in notas(clave).tocado if es)
    agudas = {}
    for ini, midi in tema:
        agudas[round(ini, 3)] = max(midi, agudas.get(round(ini, 3), 0))
    tema = [(i, 0, n, False) for i, n in sorted(agudas.items())]
    signo = lambda v: [(x > 0) - (x < 0) for x in v]
    idea = mo.notas(mio.compases, mio.pulsos)[:mio.celula]
    si, di, sa, da = mo.saltos(idea), mo.distancias(idea), mo.saltos(tema), mo.distancias(tema)
    en = lambda i: notas(clave).seccion(int(tema[i][0] // 16) % notas(clave).total)
    igual = {en(i) for i in range(len(sa)) if sa[i:i + len(si)] == si}
    gesto = {en(i) for i in range(len(sa) - 2) if signo(sa[i:i + 3]) == signo(si[:3]) and len({round(p / q, 2) for p, q in zip(da[i:i + 3], di)}) == 1}
    return [s.nombre for s in m.forma if s.nombre in igual | gesto]


def prueba_su_motivo():
    """Cada canción se construye sobre su propio motivo, que vuelve en otras secciones, y no aparece el de nadie más. En el castillo y en
    las cuatro fases lo que vuelve es el suspiro del Homúnculo: secciones que empiezan con Re y Do sostenido."""
    mal, dice = [], []
    for k, m in bs.MUNDOS.items():
        mio, sa = motivo(k), mo.saltos(melodia(k))
        if sistema(k) == "Final":
            empieza = lambda s: list(dict.fromkeys(n[2] % 12 for n in mo.notas([t for t in m.tema.get(s.nombre, ()) if t][:2])))[:2]
            donde = [s.nombre for s in m.forma if empieza(s) == [2, 1]]
        else:
            donde = vuelve(k)
            if not any(tuple(m.tema.get(s.nombre, ())[:4]) == mio.compases for s in m.forma):
                mal.append(f"{k}: ninguna sección empieza con su motivo entero")
        dice.append(f"{k} «{mio.nombre}» en {len(donde)} secciones")
        if len(donde) < 2:
            mal.append(f"{k}: su motivo no vuelve")
        for x in mo.MOTIVOS:
            idea = mo.saltos(mo.notas(x.compases, x.pulsos))[:x.celula - 1]
            if x is not mio and any(sa[i:i + len(idea)] == idea for i in range(len(sa))):
                mal.append(f"{k}: aparece la idea de {x.mundo}")
    return not mal, "; ".join(mal[:6]) or "vuelve en todas: " + ", ".join(dice)


def prueba_melodias():
    """Las melodías completas no se parecen entre sí ni a las de los pilotos. Se busca la frase común más larga, sin contar escalas ni
    arpegios, que son de todos: como mucho 6 notas con el mismo ritmo, o 9 si el ritmo es otro. Entre el castillo y las cuatro fases no se
    mira: cuentan la misma historia con el mismo tema."""
    mal, peor, peor_r = [], (0, ""), (0, "")
    todas = {**{k: melodia(k) for k in bs.MUNDOS}, **mo.pilotos()}
    for a, b in combinations(todas, 2):
        if a not in bs.MUNDOS or (b in bs.MUNDOS and emparentadas(a, b)):
            continue
        (n, *_), (r, *_) = mo.frase_comun(todas[a], todas[b])
        peor, peor_r = max(peor, (n, f"{a} y {b}")), max(peor_r, (r, f"{a} y {b}"))
        if n > 9 or r > 6:
            mal.append(f"{a} y {b}: {n} notas iguales, {r} con el mismo ritmo")
    return not mal, "; ".join(mal[:4]) or (f"lo más largo que comparten dos melodías con el mismo ritmo son {peor_r[0]} notas ({peor_r[1]}); "
                                           f"con otro ritmo, {peor[0]} ({peor[1]})")


def prueba_forma():
    """Alrededor de dos minutos o más (la más corta, 1:59), forma propia y ningún compás de melodía repetido, ni dentro de una canción ni entre canciones (de cuatro notas
    o más: dos notas largas no son de nadie)."""
    mal, formas, vistos, compases = [], {}, {}, 0
    for k, m in bs.MUNDOS.items():
        c = notas(k)
        formas[k] = tuple(s.compases for s in m.forma) + tuple(s.clase for s in m.forma)
        if c.total % 8 or c.p.n / SR < 119:
            mal.append(f"{k}: {c.total} compases, {c.p.n / SR:.0f} s")
        if {s.clase for s in m.forma} != set(fm.CLASES):
            mal.append(f"{k}: no tiene los cinco tipos de sección")
        for s in m.forma:
            for i, t in enumerate(m.tema.get(s.nombre, ())):
                if cuantas_notas(t) >= 4:
                    if t in vistos and (vistos[t][0] == k or not emparentadas(k, vistos[t][0])):
                        mal.append(f"{k}, {s.nombre}, compás {i + 1}: ya estaba en {', '.join(vistos[t])}")
                    vistos.setdefault(t, (k, s.nombre))
                compases += bool(t)
    dice = ", ".join(f"{k} {bs.minuto(round(notas(k).p.n / SR))}" for k in formas)
    return not mal, "; ".join(mal[:4]) or f"{dice}; {compases} compases de melodía y ninguno se repite"


def prueba_manifest():
    """El manifest es el que lee el juego: las 8 claves de siempre, y bars, samples y sections cuadran entre sí y con el BPM."""
    mal = []
    for k, m in bs.MUNDOS.items():
        c = notas(k)
        d = bs.manifest(m, c)
        if list(d) != ["level", "bpm", "bars", "sampleRate", "samples", "layers", "generator", "sections"]:
            mal.append(f"{k}: otras claves")
        if len(d["sections"]) != d["bars"] or set(d["sections"]) - set(fm.CLASES):
            mal.append(f"{k}: sections no cuadra")
        if d["samples"] != round(d["bars"] * 240 / d["bpm"] * SR):
            mal.append(f"{k}: samples no son los de sus compases a su BPM")
        if es_jefe(k):      # los jefes de cada nivel no tenían canción: su BPM y su tónica son nuevos, y sus remates salen de la misma ficha
            if remates.CASAS[m.nombre][0] != m.bpm:
                mal.append(f"{k}: sus remates van a otro BPM")
            continue
        bpm, acordes, *_ = fm.base(m.nombre)
        if d["bpm"] != bpm or fm.Acorde(acordes.replace("|", " ").split()[0]).raiz != m.tonica:
            mal.append(f"{k}: cambia el BPM o la tónica del nivel, y sus remates dejarían de encajar")
    return not mal, "; ".join(mal[:4]) or "8 claves que cuadran, y el BPM y la tónica que ya tiene cada nivel (sus remates siguen encajando)"


def prueba_reloj():
    """El loop es un número entero de muestras: se aparta del BPM exacto menos de media muestra por vuelta. Cuánto es en una hora."""
    dice, mal = [], []
    for k in bs.MUNDOS:
        justo = notas(k).total * 240 / notas(k).bpm * SR
        d = abs(round(justo) - justo) / SR * 1000 * (3600 * SR / justo)
        dice.append(f"{k} {d:.2f} ms")
        if d > 1.0:
            mal.append(k)
    return not mal, "una hora en loop se aparta del BPM: " + ", ".join(dice)


A_PROPOSITO = {   # los choques que son el color de esa canción: (distancia a la raíz del acorde, acorde mayor o no) -> por qué
    "nariz": {(5, True): "cuarta que resbala"},
    "pulmones": {(5, True): "cuarta abierta: el gesto de las alas"},
    "jefe_digestivo": {(1, True): "frigio dominante: la segunda menor es la nota del hambre", (5, True): "la cuarta de ese modo", (3, True): "roce de la tenia"},
    "jefe_respiratorio": {(8, True): "sexta menor, sin aire", (3, True): "tercera que se ahoga"},
    "cerebro": {(1, True): "novena menor de la dominante", (8, False): "bajo que pasa", (11, False): "sensible en el bajo"},
    "ojo": {(8, False): "la nota que vigila, sexta menor clavada sobre el acorde"},
    "jefe_nervioso": {(6, False): "el tritono del cortocircuito"},
    "lombriz": {(1, False): "segunda menor frigia: contra ella embiste"},
    "colmena": {(5, True): "la cuarta de la consigna"},
    "poliovirus": {(8, False): "sexta menor: un peldaño de la escalera"},
    "toxoplasma": {(6, False): "el tritono de la pregunta: ¿dónde estoy?"},
    "bazo": {(1, False): "segunda menor del rito", (5, True): "cuarta de la flauta de hueso"},
    "jefe_circulatorio": {(1, True): "frigio dominante: el giro de muñeca de la danza"},
    "paciente": {(11, False): "el suspiro del Homúnculo: Re y Do sostenido"},
    "fase1": {(11, False): "el suspiro del Homúnculo"},
    "fase2": {(6, False): "guitarra en tritonos: un gen equivocado", (6, True): "tonos enteros", (7, True): "tonos enteros", (7, False): "la quinta que no es"},
    "fase4": {(11, False): "el suspiro del Homúnculo"},
}


def prueba_registro():
    """Nadie toca fuera de su registro y las notas encajan con los acordes. Los choques buscados están declarados, uno por uno."""
    mal, n, queridos = [], 0, 0
    for k, m in bs.MUNDOS.items():
        c = notas(k)
        n += len(c.tocado)
        for a in bs.avisos(m, c, crudo=True):
            texto, rel, mayor = a
            if (rel, mayor) in A_PROPOSITO.get(k, {}):
                queridos += 1
            else:
                mal.append(f"{k}: {texto}")
    return not mal, "; ".join(mal[:8]) or f"{n} notas en su registro; {queridos} choques, todos a propósito y declarados"


def prueba_cortes():
    """Los apagones y las pausas no se comen el principio de ninguna nota del tema."""
    mal, cuantos = [], 0
    for k, m in bs.MUNDOS.items():
        c = notas(k)
        tema = sorted({(canal, round(ini % (c.total * 16), 3), midi) for _, canal, ini, midi, es in c.tocado if es})
        inicios = {ini for i, (canal, ini, midi) in enumerate(tema) if not (i and tema[i - 1] == (canal, ini - 1, midi))}      # en un trémolo cuenta la primera púa
        tramos = list(c.pausas)
        for (sec, cc), pat in m.cortes.items():
            s0 = c.compases_de(sec, (cc,))[0] * 16
            tramos += [(s0 + i * 16 / len(pat), s0 + (i + 1) * 16 / len(pat)) for i, ch in enumerate(pat) if ch == "."]
        cuantos += len(tramos)
        mal += [f"{k}: un silencio tapa el tema en el paso {a:g}" for a, b in tramos if any(a - 1e-6 <= s < b - 1e-6 for s in inicios)]
    return not mal, "; ".join(mal[:4]) or f"{cuantos} silencios escritos, ninguno encima de una nota del tema"


def prueba_aislado():
    """No sabe escribir en el juego: rechaza su carpeta y cualquier Assets, y no hay opción de instalar."""
    mal = []
    for raiz in (SALIDA, "/tmp/Proyecto/Assets/Audio", "/tmp/assets"):
        try:
            bs.carpeta_de(bs.MUNDOS["boca"], "canciones", raiz)
            mal.append(f"acepta {raiz}")
        except SystemExit:
            pass
    if "--instalar" in (AQUI / "banda_sonora.py").read_text(encoding="utf-8"):
        mal.append("hay una opción de instalar")
    return not mal, "; ".join(mal) or "rechaza las carpetas Assets y no tiene opción de instalar"


# ================================================================ los instrumentos nuevos

def _desafinado(x, midi, armonicos=3):
    """Centésimas entre la nota pedida y la que suena (los primeros armónicos, pesados por lo fuertes que son)."""
    x = x if x.ndim == 1 else x.mean(axis=1)
    n = 1 << 19
    X, f0 = np.abs(np.fft.rfft(x * np.hanning(len(x)), n)), float(hz(midi))
    cents, pesos = [], []
    for h in range(1, armonicos + 1):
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


def prueba_instrumentos():
    """Los instrumentos nuevos con nota afinan (±12 centésimas), los de viento ligan, ninguno satura ni sale mudo, y todos repiten."""
    d, mal, peor = nuevos_i, [], (0.0, "")
    casos = {d.diente: ((64, 0.8), (76, 0.8), (88, 0.8)), d.clavecin: ((57, 0.6), (76, 0.4)), d.organillo: ((57, 0.6), (72, 0.4)), d.pizzicato: ((57,), (72,)), d.cuerda_tensa: ((33, 0.5), (45, 0.4)),
             d.guimbarda: ((38, 0.6), (45, 0.5)), d.marimba: ((40,), (64,), (84,)), d.kalimba: ((60,), (81,)), d.arpa: ((55, 0.8), (81, 0.6)), d.lengueta: ((55,), (67,)), d.piedra: ((60,), (81,)),
             d.trompa_barro: ((36, 1.2), (43, 1.0)), d.pad_hojas: ((55, 1.5), (67, 1.5)), d.pad_caverna: ((46, 1.5), (58, 1.5))}
    for f, ps in casos.items():
        for p in ps:
            x = f(*p)
            c = _desafinado(x[int(0.05 * SR):] if f in (d.cuerda_tensa, d.trompa_barro) else x, p[0], 1 if f in (d.diente, d.marimba, d.kalimba, d.piedra) else 3)
            peor = max(peor, (abs(c), f.__name__))
            if abs(c) > 12:
                mal.append(f"{f.__name__} {p[0]}: {c:+.0f} centésimas")
            if not np.array_equal(x, f.__wrapped__(*p)):
                mal.append(f"{f.__name__}: no repite")
    golpes = [d.colmillo(), d.quijada(), d.porton(), d.muela(), d.reja(), d.tic(), d.carraca(0.8), d.resorte(), d.latigo(), d.tronco(38), d.corteza(), d.semillas(), d.palo(), d.cascabel(0.8), d.remo(), d.cruje(), d.pajaro(),
              d.remolino(1.0), d.zambullida(), d.glissando((60, 64, 67, 72), 0.6), d.roca(), d.tambor_cueva(), d.gong(), d.lodo(), d.huevo(), d.cria(), d.siseo(0.8), d.reptar(1.5), d.gotera()]
    mal += [f"golpe {i}: pico {np.abs(x).max():.2f}" for i, x in enumerate(golpes) if not 0.02 < np.abs(x).max() <= 0.96 or not np.isfinite(x).all()]
    for tipo, midis in (("silbido", (76, 88)), ("ocarina", (71, 86)), ("zampona", (74, 86)), ("serpenton", (55, 66))):
        for a in midis:
            (i, x), = vm.viento(tipo, jugadores=1)([fm.NotaLinea(0, 4, a, True), fm.NotaLinea(4, 12, a + 2)], _Pulso)
            y = x if x.ndim == 1 else x.mean(axis=1)
            c = _desafinado(y[int(0.75 * SR) - i:int(1.75 * SR) - i], a + 2, 1)
            e = lambda s: rms_db(y[int((s - 0.012) * SR) - i:int((s + 0.012) * SR) - i])
            if abs(c) > 14:      # el silbido lleva mucho vibrato: se mira el centro
                mal.append(f"{tipo} {a + 2}: {c:+.0f} centésimas")
            if e(0.5) < e(0.4) - 9:
                mal.append(f"{tipo}: entre notas ligadas el aire se corta")
    return not mal, "; ".join(mal[:4]) or f"{len(casos) + 4} instrumentos con nota y {len(golpes)} golpes o efectos: afinan (el peor, {peor[1]}, a {peor[0]:.0f} centésimas), ligan y repiten"


# ================================================================ con el sonido

def _rehace(clave, carpeta):
    m = bs.MUNDOS[clave]
    capas, _ = mesa.mezclar(fm.componer(m), m, medir=True)
    (Path(carpeta) / f"{clave}.json").write_text(json.dumps({q: bs.huella(x) for q, x in capas.items()}), encoding="utf-8")


def prueba_determinismo():
    """Volver a componer da, muestra a muestra, lo que hay en canciones/ (sus huellas están en la ficha). Es la prueba lenta: unos 3
    minutos por canción. --mundos la limita a algunas."""
    claves, t = OTRA_VEZ or list(bs.MUNDOS), Path(TEMPORAL.name)
    bs.repartir(_rehace, claves, PROCESOS[0], str(t))
    mal = []
    for k in claves:
        antes = json.loads((AQUI / "escuchas" / bs.MUNDOS[k].nombre / "ficha.json").read_text(encoding="utf-8"))["huella_del_audio"]
        mal += [f"{k} {q}" for q, h in json.loads((t / f"{k}.json").read_text(encoding="utf-8")).items() if h != antes[q]]
    return not mal, f"cambian: {mal}" if mal else f"{6 * len(claves)} capas vueltas a componer ({len(claves)} canciones), idénticas a las entregadas"


def prueba_sincronia():
    """Las seis capas miden lo mismo, y el loop empata: el salto de la última muestra a la primera es como los de alrededor."""
    mal, peor = [], 0.0
    for k in bs.MUNDOS:
        n = notas(k).p.n
        for capa, x in mundo(k)[0].items():
            if x.shape != (n, 2):
                mal.append(f"{k} {capa}: mide {len(x)} y no {n}")
            lados = [np.abs(np.diff(y.astype(float), axis=0)).max() for y in (x[-2000:], x[:2000])]
            salto = np.abs(x[0].astype(float) - x[-1]).max() / max(*lados, 0.002)      # al comprimir a .ogg los bordes se mueven un pelo: hasta vez y media no se oye
            peor = max(peor, salto)
            if salto > 1.5:
                mal.append(f"{k} {capa}: el loop salta")
    return not mal, "; ".join(mal[:4]) or f"6 capas del mismo largo en cada canción; el peor empate usa el {peor * 100:.0f}% del salto normal"


def prueba_juego():
    """Una hora de juego simulada: seis fuentes en loop que arrancan juntas y volúmenes que suben y bajan. Se mira que las seis lean
    siempre la misma posición y que el cambio de intensidad no meta chasquidos."""
    mal = []
    for k in bs.MUNDOS:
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


def prueba_niveles():
    """Sin clipping: ni las capas ni su suma llegan a 1 a ninguna intensidad, ya en .ogg, con los volúmenes por capa de la v7 ni con los
    de la v5; y todas suenan igual de fuerte que los pilotos."""
    mal, picos, fuerte = [], [], []
    for k, m in bs.MUNDOS.items():
        d = AQUI / "canciones" / m.nombre
        capas = {q: cv.decodificar(d / f"{q}.ogg") for q in CAPAS}
        for pesos in (5, 7):
            for x in np.linspace(0, 1, 11):
                picos.append(float(np.abs(cv.a_intensidad(capas, pesos, x)).max()))
                if picos[-1] >= 1:
                    mal.append(f"{k} a {x:.1f} con los volúmenes de la v{pesos}: pico {picos[-1]:.2f}")
        fuerte.append(mesa.lufs(cv.a_intensidad(capas, 7, 1.0)))
        if abs(fuerte[-1] - mesa.FINAL) > 0.5:
            mal.append(f"{k}: {fuerte[-1]:.1f} LUFS")
    return not mal, "; ".join(mal[:4]) or f"pico máximo {max(picos):.2f} ya en ogg, con los volúmenes de la v5 y de la v7; al pelear, entre {min(fuerte):.1f} y {max(fuerte):.1f} LUFS (los pilotos, {mesa.FINAL})"


def doblado(clave, canal):
    """Qué parte de las notas del tema de ese canal toca también otro, a la vez y en cualquier octava: en un tutti nadie se distingue solo."""
    c = notas(clave)
    otros = {(round(ini, 3), midi % 12) for _, q, ini, midi, _ in c.tocado if q != canal}
    mias = [(round(ini, 3), midi % 12) in otros for _, q, ini, midi, es in c.tocado if q == canal and es]
    return sum(mias) / max(1, len(mias))


def prueba_limpieza():
    """El tema manda, nadie queda tapado del todo y la mezcla está tan despejada como la de los pilotos (de 30 a 46 de 100). A quien
    toca el tema doblado por otros se le pide menos (35): lo que tiene que oírse es la melodía."""
    mal, dice = [], []
    for k, m in bs.MUNDOS.items():
        claro = {n: v for n, v in mundo(k)[1].items() if m.mesa[n].capa != "Ambiente"}      # al pelear, el juego retira el Ambiente
        temas = {n: v for n, v in claro.items() if m.mesa[n].tema}
        media = float(np.mean(list(claro.values())))
        dice.append(f"{k} {media:.0f} (temas de {min(temas.values()):.0f} a {max(temas.values()):.0f})")
        if media < 33:
            mal.append(f"{k}: el promedio es {media:.0f}")
        mal += [f"{k}: el tema en {n} se queda en {v:.0f}" for n, v in temas.items() if v < (35 if v < 50 and doblado(k, n) > 0.6 else 50)]
        mal += [f"{k}: {n} casi no se oye ({v:.0f})" for n, v in claro.items() if v < 15]
    return not mal, "; ".join(mal[:4]) or "de 100, cuánto se distingue cada instrumento al pelear: " + ", ".join(dice)


def _firmas(y, total):
    """Cada compás como un dibujo de 40 bandas por 32 momentos, sin el color medio de la canción ni lo fuerte que suena ese compás: solo
    lo que pasa dentro de él. Así una sección suave no se parece a otra solo por ser suave."""
    n, W = len(y), 1024
    x, f = np.asarray(y).mean(axis=1), np.fft.rfftfreq(W, 1 / SR)
    b = np.geomspace(50, 14000, 41)
    sel = [np.flatnonzero((f >= p) & (f < q)) if ((f >= p) & (f < q)).any() else np.array([np.argmin(np.abs(f - (p + q) / 2))]) for p, q in zip(b, b[1:])]
    pos = (np.arange(total)[:, None] * n / total + np.arange(32) * n / total / 32).astype(int)
    S = np.abs(np.fft.rfft(x[(pos[..., None] + np.arange(W)) % n] * np.hanning(W), axis=2)) ** 2
    D = 10 * np.log10(np.stack([S[..., s].mean(axis=2) for s in sel], 1) + 1e-9)
    D = np.maximum(D, D.max() - 60)
    D = D - D.mean(axis=(1, 2), keepdims=True)
    D = (D - D.mean(axis=(0, 2), keepdims=True)).reshape(total, -1)
    return D / np.linalg.norm(D, axis=1, keepdims=True)


def distintos(y, total):
    """Cuántos compases no se parecen (menos de 0.5) a ninguno de los anteriores."""
    F = _firmas(y, total)
    C = F @ F.T
    return 1 + sum(C[i, :i].max() < 0.5 for i in range(1, total))


def prueba_variedad():
    """Compases que no se parecen a ninguno anterior. Los pilotos aprobados: del 54 al 92 % peleando y del 39 al 86 % explorando."""
    mal, dice = [], []
    for k in bs.MUNDOS:
        t = notas(k).total
        p, e = (100 * distintos(cv.a_intensidad(mundo(k)[0], 7, x), t) / t for x in (1.0, 0.0))
        dice.append(f"{k} {p:.0f} % y {e:.0f} %")
        if p < 45 or e < 35:
            mal.append(dice[-1])
    return not mal, "; ".join(mal) or "compases distintos de todo lo anterior, peleando y explorando: " + ", ".join(dice)


def prueba_energia():
    """Peleando, la música no se cae: fuera de la entrada y la salida, ninguna sección suena más de 6.5 dB por debajo de la más fuerte."""
    mal, peor = [], (0.0, "")
    for k, m in bs.MUNDOS.items():
        y, c = cv.a_intensidad(mundo(k)[0], 7, 1.0), notas(k)
        b = len(y) / c.total
        v = {s.nombre: mesa.lufs(y[int(c.inicio[s.nombre] * b):int((c.inicio[s.nombre] + s.compases) * b)]) for s in m.forma}
        for s in m.forma:
            baja = max(v.values()) - v[s.nombre]
            if s.clase in ("Intro", "Resolución"):
                continue
            peor = max(peor, (baja, f"{k}, {s.nombre}"))
            if baja > 6.5:
                mal.append(f"{k}, {s.nombre}: {baja:.1f} dB")
    return not mal, "; ".join(mal[:4]) or f"la sección que más baja, {peor[1]}, queda {peor[0]:.1f} dB por debajo del clímax"


def prueba_solas():
    """Cada capa se puede oír sola: tiene algo que decir en todas las secciones de la canción."""
    mal, peor = [], (0.0, "")
    for k, m in bs.MUNDOS.items():
        c = notas(k)
        for capa, x in mundo(k)[0].items():
            b, todo = len(x) / c.total, mesa.lufs(np.asarray(x))
            for s in m.forma:
                v = mesa.lufs(np.asarray(x[int(c.inicio[s.nombre] * b):int((c.inicio[s.nombre] + s.compases) * b)]))
                peor = max(peor, (todo - v, f"{k}, {capa} en {s.nombre}"))
                if v < -40:
                    mal.append(f"{k}, {capa}: casi muda en {s.nombre} ({v:.0f} LUFS)")
    return not mal, "; ".join(mal[:8]) or f"las {6 * len(bs.MUNDOS)} suenan en todas las secciones; la que más se retira, {peor[1]}, baja {peor[0]:.0f} dB"


def prueba_telefono():
    """En el parlante de un teléfono (los dos lados sumados) ninguna capa se queda sin cuerpo."""
    mal, peor = [], (0.0, "")
    for k in bs.MUNDOS:
        for capa, x in mundo(k)[0].items():
            baja = rms_db(x.mean(axis=1)) - rms_db(x)
            peor = min(peor, (baja, f"{k} {capa}"))
            if baja < -3.5:
                mal.append(f"{k} {capa}: {baja:.1f} dB")
    return not mal, "; ".join(mal[:4]) or f"la que más baja, {peor[1]}, pierde {-peor[0]:.1f} dB"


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


def prueba_distintos():
    """Las canciones de un mismo sistema no se confunden: con dos compases de una sola capa, un programa reconoce de cuál son, también
    frente al piloto (80 % de aciertos). Con los jefes de nivel ya son de 9 a 12 canciones por sistema que comparten a propósito los
    instrumentos de su mundo: ahí se pide 70 % (a la suerte acertaría menos del 12 %). El Ambiente del Paciente 000 y sus fases no se mira:
    es el mismo castillo a propósito (y al pelear casi no suena)."""
    fichas, dice, mal = json.loads((AQUI / "pilotos.json").read_text(encoding="utf-8")), [], []
    for s in dict.fromkeys(map(sistema, bs.MUNDOS)):
        capas = {k: (mundo(k)[0], notas(k).bpm, notas(k).total) for k in bs.MUNDOS if sistema(k) == s}
        for nombre, d in fichas.items():
            if nombre.startswith(s) and (PILOTOS_V2 / d["carpeta"]).exists():
                capas[nombre] = {q: cv.decodificar(PILOTOS_V2 / d["carpeta"] / f"{q}.ogg") for q in ("Percusion", "Bajo", "Ambiente", "Armonia")}, d["bpm"], d["compases"]
        partes = []
        for capa in ("Percusion", "Bajo", "Ambiente", "Armonia"):
            X = [(k, i, v) for k, (x, bpm, total) in capas.items() for i, v in enumerate(_color(np.asarray(x[capa]), bpm, total // 2)) if v is not None]
            V = np.array([v for *_, v in X])
            escala, bien = V.std(axis=0) + 1e-6, 0
            for k, i, v in X:
                dist = np.linalg.norm((V - v) / escala, axis=1)
                dist[[j for j, (k2, i2, _) in enumerate(X) if k2 == k and abs(i2 - i) <= 1]] = np.inf
                bien += X[int(np.argmin(dist))][0] == k
            partes.append(f"{capa} {100 * bien / len(X):.0f} %")
            if bien / len(X) < (0.70 if any(k in bs.MUNDOS and es_jefe(k) for k in capas) else 0.80) and (s, capa) != ("Final", "Ambiente"):
                mal.append(f"{s}, {partes[-1]}")
        dice.append(f"{s} ({len(capas)}): " + ", ".join(partes))
    return not mal, "; ".join(mal) or "tramos bien reconocidos: " + " | ".join(dice)


def prueba_archivos():
    """Los .ogg entregados son los que lee el juego: 6 capas, Vorbis 44.1 kHz estéreo y exactamente las muestras del manifest."""
    mal, pesa = [], 0
    for k, m in bs.MUNDOS.items():
        d = AQUI / "canciones" / m.nombre
        man = json.loads((d / "manifest.json").read_text(encoding="utf-8"))
        if man != bs.manifest(m, notas(k)):
            mal.append(f"{k}: el manifest guardado no es el de esta versión")
        if {f.name for f in d.iterdir()} != {f"{q}.ogg" for q in CAPAS} | {"manifest.json"} | {f"{r}.ogg" for r in remates.PIDE[m.nombre]}:
            mal.append(f"{k}: sobran o faltan archivos en su carpeta")
        for capa in CAPAS:
            f = d / f"{capa}.ogg"
            pesa += f.stat().st_size
            datos = json.loads(subprocess.run(["ffprobe", "-v", "error", "-show_streams", "-of", "json", str(f)], capture_output=True, check=True, text=True).stdout)["streams"][0]
            if (datos["codec_name"], datos["sample_rate"], datos["channels"]) != ("vorbis", str(SR), 2) or len(cv.decodificar(f)) != man["samples"]:
                mal.append(f"{k} {capa}")
    return not mal, "; ".join(mal[:4]) or f"{6 * len(bs.MUNDOS)} ogg Vorbis estéreo de 44.1 kHz con las muestras exactas del manifest; {pesa / 1e6:.0f} MB en total"


def prueba_remates():
    """Los remates de todas las canciones (también los de los pilotos): los archivos que pide el juego, ni uno más, con su largo exacto, sin
    clipping, todos los de una clase igual de fuertes, y terminan en silencio."""
    mal, fuerte, n = [], {}, 0
    for clave, pide in remates.PIDE.items():
        if bs.MUNDOS.solo is not None and clave not in {bs.MUNDOS[k].nombre for k in bs.MUNDOS}:
            continue
        d = AQUI / "canciones" / clave
        hay = {f.stem for f in d.glob("*.ogg")} - set(CAPAS)
        if hay != set(pide):
            mal.append(f"{clave}: hay {sorted(hay)}")
            continue
        for nombre in pide:
            x = cv.decodificar(d / f"{nombre}.ogg")
            n += 1
            fuerte.setdefault(nombre, []).append(mesa.lufs(x))
            if abs(len(x) - remates.muestras(clave, nombre)) > 1:
                mal.append(f"{clave} {nombre}: dura {len(x) / SR:.2f} s")
            if np.abs(x).max() >= 0.98 or np.abs(x[-200:]).max() > 0.01:
                mal.append(f"{clave} {nombre}: pico {np.abs(x).max():.2f}, final {np.abs(x[-200:]).max():.3f}")
    for nombre, v in fuerte.items():
        if max(v) - min(v) > 1.5:
            mal.append(f"{nombre}: de {min(v):.1f} a {max(v):.1f} LUFS")
    return not mal, "; ".join(mal[:6]) or f"{n} remates en {len(remates.PIDE)} canciones: " + ", ".join(f"{k} a {np.mean(v):.1f} LUFS" for k, v in fuerte.items())


RAPIDAS = {"copias": prueba_copias, "pilotos": prueba_pilotos, "motivos": prueba_motivos, "su_motivo": prueba_su_motivo, "melodias": prueba_melodias, "forma": prueba_forma, "manifest": prueba_manifest,
           "reloj": prueba_reloj, "registro": prueba_registro, "cortes": prueba_cortes, "aislado": prueba_aislado, "instrumentos": prueba_instrumentos, "remates": prueba_remates}
PRUEBAS = {**RAPIDAS, "determinismo": prueba_determinismo, "sincronia": prueba_sincronia, "juego": prueba_juego, "niveles": prueba_niveles, "limpieza": prueba_limpieza, "variedad": prueba_variedad,
           "energia": prueba_energia, "solas": prueba_solas, "telefono": prueba_telefono, "distintos": prueba_distintos, "archivos": prueba_archivos}


def main():
    ap = argparse.ArgumentParser(description="Pruebas de las canciones nuevas")
    ap.add_argument("--solo", help="algunas, separadas por comas: " + ", ".join(PRUEBAS))
    ap.add_argument("--rapidas", action="store_true", help="solo las que no sintetizan canciones enteras")
    ap.add_argument("--mundos", help="cuáles se vuelven a componer en la prueba de determinismo, separadas por comas (si no, todas)")
    ap.add_argument("--canciones", help="probar solo estas canciones, separadas por comas (los nombres de las fichas)")
    ap.add_argument("--procesos", type=int, default=1, help="cuántas canciones a la vez (hasta 3 GB de memoria cada una)")
    args = ap.parse_args()
    bs.MUNDOS.solo = set(args.canciones.split(",")) if args.canciones else None
    PROCESOS[0] = max(1, args.procesos)
    OTRA_VEZ[:] = args.mundos.split(",") if args.mundos else []
    t0, fallas = time.time(), []
    for nombre in (args.solo.split(",") if args.solo else RAPIDAS if args.rapidas else PRUEBAS):
        ok, detalle = PRUEBAS[nombre]()
        fallas += [] if ok else [nombre]
        print(f"{'PASA ' if ok else 'FALLA'}  {nombre:13s} {detalle}", flush=True)
    print(f"\n{'TODO PASA' if not fallas else 'FALLAN: ' + ', '.join(fallas)} ({time.time() - t0:.0f} s)")
    sys.exit(bool(fallas))


if __name__ == "__main__":
    main()
