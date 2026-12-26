"""Sonidos de los jefes y minijefes del Sistema Respiratorio."""
from taller import *

# ============================================================================================================
# RINOVIRUS DEL CORNETE: una pelota de goma llena de moco. ¡Boing!, globos que chillan y una voz tapada de la nariz.
# Los «boing» van en las notas de su canción (Si bemol mayor).
# ============================================================================================================
s = Jefe("Jefe_RinovirusCornete")
SI, RE, FA = 116.5, 146.8, 174.6


def _nariz(r, d, f, voc=("n", "a", "n"), ronco=0.35, tam=1.15, env=None):
    """Su voz: sale por la nariz, tapada."""
    x = garganta(r, d, f, [(0, voc[0]), (d * 0.35, voc[1]), (d, voc[2])], tam, ronco, 0.25, 1, 2.2, env or [(0, 0), (d * 0.08, 1), (d * 0.7, 0.8), (d, 0)])
    return x + 0.8 * resuena(x, 1050, 5) - 0.4 * resuena(x, 620, 4)


def _suena(r, d, de, a, f=130, env=None):
    """Sonarse la nariz: las aletas que tiemblan. ¡PRRRT!"""
    p = np.cumsum(np.linspace(de, a, N(d))) / SR
    return _nariz(r, d, [(0, f), (d * 0.3, f * 1.35), (d, f * 0.85)], ("e", "a", "e"), 0.7, 1.05, env) * (0.25 + np.clip(np.sin(2 * np.pi * p), 0, 1))


def _boing(r, d, f, pega=0.6, sube_=0.35, tau=0.2, cuanto=0.32):
    return une((goma(r, d, f, (19, 8), cuanto, tau, 0.7, sube_), 0, 1.0), (pelota(r, 0.12, f * 1.9, 0.025), 0, pega), (golpe(0.16, f * 1.1, f * 0.55, 0.04), 0, 0.5 * pega))


def _moco(r, d=0.3, f=900):
    return une((chof(r, d, f, 150), 0, 1.0), (mojado(r, d, [(0, f * 1.6), (d, f * 0.7)], 0.5, 38, campana(d, 0.15)), 0.01, 0.6))


def _globo(r, d, de, a, env):
    """El globo que se estira: goma que chilla."""
    return roce(r, d, [(0, de), (d * 0.45, a * 0.92), (d * 0.6, a * 0.8), (d, a)], (820, 1650, 2700), 7, 0.06, env)


s("Entra", 1, "brutal")(lambda r, v: sala(r, une((_suena(r, 1.0, 26, 17, 145), 0, 1.0), (_boing(r, 0.8, FA), 0.95, 0.8), (_moco(r, 0.4, 700), 0.9, 0.6)), 0.4, 0.14))
s("Enfurece", 1, "brutal")(lambda r, v: sala(r, une((_suena(r, 1.1, 18, 34, 185), 0, 1.0), (_nariz(r, 1.0, [(0, 160), (1.0, 300)], ("n", "a", "e"), 0.7), 0, 0.7), (_boing(r, 0.6, RE * 2, 0.6, 0.8), 1.0, 0.7)), 0.4, 0.14))
s("Boing", 4)(lambda r, v: _boing(r, 0.6, (FA, FA * 1.122, RE, SI * 1.888)[v], 0.6, (0.35, 0.15, 0.55, 0.25)[v]))
s("BoingFuerte", 3, "brutal")(lambda r, v: une((_boing(r, 0.75, (SI, SI * 1.122, SI * 0.94)[v], 1.0, 0.5, 0.24, 0.4), 0, 1.0), (golpe(0.35, 165, 56, 0.09), 0, 0.9), (chasquido(r, 0.03, 700, 7000, 0.006), 0, 0.6), (_moco(r, 0.25, 700), 0.01, 0.4)))
s("Salta", 3)(lambda r, v: _boing(r, 0.45, (FA, RE * 1.122, FA * 0.89)[v], 0.5, 1.0, 0.16, 0.22))
s("CargaSalto", 1, "carga")(lambda r, v: suma(0.6, (_globo(r, 0.6, 620, 260, sube(0.6, 0.7)), 0, 0.9), (goma(r, 0.6, RE * 0.7, (6, 22), 0.16, 9, 0.1) * sube(0.6, 1.2), 0, 0.8)))


def _da_cuerda(r, d):
    """Se da cuerda girando cada vez más rápido antes de salir disparado."""
    p = np.cumsum(np.linspace(4, 21, N(d))) / SR
    x = aire(r, d, ([(0, 450), (d, 1900)], 0.45, 1)) * (0.15 + np.abs(np.sin(np.pi * p)) ** 3)
    g = goma(r, d, SI, (5, 21), 0.12, 99, 0.0, 0.9)
    return suma(d, (x * sube(d, 0.9), 0, 0.8), (g * sube(d, 1.1), 0, 0.8), (_globo(r, d, 280, 900, sube(d, 1.4)), 0, 0.5))


s("CargaRebote", 1, "carga")(lambda r, v: _da_cuerda(r, 0.9))
s("Lanza", 2, "brutal")(lambda r, v: une((_boing(r, 0.6, SI * (1 + 0.08 * v), 0.9, 1.2, 0.2, 0.3), 0, 1.0), (soplo(r, 0.6, [(0, 500), (0.12, 2100), (0.6, 600)], 0.6, campana(0.6, 0.2)), 0, 0.9), (golpe(0.3, 170, 60, 0.08), 0, 0.7)))


def _zumba(r):
    d, c = 1.2, 0.2
    L = d + c
    t = T(L)
    f = 58 * (1 + 0.06 * np.sin(2 * np.pi * t * 5 / d))
    late = 0.35 + 0.65 * np.abs(np.sin(np.pi * t * 10 / d)) ** 2
    ph = np.cumsum(f) / SR
    x = banda((ph % 1) * 2 - 1, 120, 2600, 1) * late
    return bucle(suma(L, (x, 0, 1.0), (aire(r, L, (900, 0.5, 1)) * late, 0, 0.6), (_globo(r, L, 210, 210, 1.0) * late, 0, 0.3)), c)


s("Zumba", 1, "bucle")(lambda r, v: _zumba(r))
s("Pega", 2)(lambda r, v: une((_moco(r, 0.3, 620 + 80 * v), 0, 1.0), (pelota(r, 0.14, 210, 0.03), 0, 0.7)))
s("Despega", 2)(lambda r, v: une((_globo(r, 0.25, 240, 520 + 60 * v, sube(0.25, 0.8, 0.01)), 0, 0.7), (burbuja(0.22, 240, 720 + 80 * v, 0.06), 0.23, 1.0), (_moco(r, 0.2, 1000), 0.23, 0.6)))
s("Golpea", 3, "herida")(lambda r, v: une((pelota(r, 0.2, 230 + 30 * v, 0.045), 0, 1.0), (chasquido(r, 0.03, 700, 8000, 0.006), 0, 0.7), (_moco(r, 0.28, 850), 0, 0.7), (goma(r, 0.35, FA, (18, 9), 0.25, 0.09, 0.3), 0.02, 0.5)))
s("Cae", 1, "fuerte")(lambda r, v: une((golpe(0.4, 140, 48, 0.1), 0, 0.9), (_moco(r, 0.45, 520), 0, 0.9), (goma(r, 0.9, SI * 0.9, (11, 5), 0.24, 0.28, 0.5, -0.5), 0.02, 0.9)))
s("Desinfla", 1)(lambda r, v: une((roce(r, 1.1, [(0, 105), (0.5, 72), (1.1, 34)], (430, 900, 1700), 4, 0.3, [(0, 0), (0.04, 1), (0.8, 0.7), (1.1, 0)]), 0, 1.0), (aire(r, 1.1, ([(0, 2600), (1.1, 900)], 0.7, 1)) * cae(1.1, 0.5, 0.03), 0, 0.5)))
s("Recupera", 1)(lambda r, v: une((_globo(r, 0.4, 260, 760, campana(0.4, 0.7)), 0, 0.7), (soplo(r, 0.4, [(0, 500), (0.4, 1800)], 0.6, campana(0.4, 0.7)), 0, 0.5), (_boing(r, 0.45, FA, 0.5, 0.7, 0.14), 0.36, 1.0)))
s("Mareado", 1)(lambda r, v: une((goma(r, 1.5, 300, (5, 3), 0.16, 0.8, 0.1, -0.9), 0, 0.7), (_nariz(r, 1.4, [(0, 170), (0.35, 215), (0.7, 160), (1.05, 190), (1.4, 105)], ("u", "o", "u"), 0.25, 1.2), 0, 1.0), (goma(r, 0.5, FA * 1.3, (14, 7), 0.2, 0.12), 0.45, 0.35), (goma(r, 0.5, FA * 1.1, (14, 7), 0.2, 0.12), 0.95, 0.3)))
s("CargaMoco", 1, "carga")(lambda r, v: suma(0.75, (aire(r, 0.75, ([(0, 700), (0.75, 2700)], 0.5, 1)) * (0.4 + 0.6 * np.abs(np.sin(np.pi * np.cumsum(np.linspace(20, 34, N(0.75))) / SR))) * sube(0.75, 0.9), 0, 0.9),
    (_nariz(r, 0.75, [(0, 90), (0.75, 230)], ("n", "n", "i"), 0.6, 1.1, [(0, 0), (0.74, 1), (0.75, 0)]), 0, 0.8)))
s("Escupe", 2, "fuerte")(lambda r, v: une((_nariz(r, 0.22, [(0, 260), (0.22, 170)], ("n", "a", "o"), 0.5), 0, 0.7), (_moco(r, 0.35, 1100 + 120 * v), 0.03, 1.0), (soplo(r, 0.3, [(0, 2400), (0.3, 700)], 0.6, cae(0.3, 0.08)), 0.03, 0.6)))
s("Moco_Cae", 4)(lambda r, v: une((_moco(r, 0.28, (820, 980, 700, 1120)[v]), 0, 0.9), (mojado(r, 0.4, [(0, 1500), (0.4, 520)], 0.4, 19, campana(0.4, 0.3)), 0.03, 0.7), (burbuja(0.16, 260 + 30 * v, 640, 0.045), 0.13, 0.6)))


def _infla(r, d=1.3):
    """Tres soplidos: a cada uno la goma queda más tensa y chilla más agudo."""
    capas = []
    for i in range(3):
        a, l = d * i / 3, d / 3
        capas += [(aire(r, l, ([(0, 900 + 350 * i), (l, 1700 + 600 * i)], 0.6, 1)) * campana(l, 0.6), a, 0.5 + 0.15 * i), (_globo(r, l, 260 + 130 * i, 480 + 210 * i, campana(l, 0.8)), a, 0.6 + 0.2 * i)]
    return suma(d, *capas, (burbuja(d, 90, 260, 9) * sube(d, 1.3), 0, 0.5))


s("Infla", 1, "carga")(lambda r, v: _infla(r))
s("Presion", 1, "carga")(lambda r, v: suma(0.55, (_globo(r, 0.55, 780, 1250, sube(0.55, 0.6)) * (0.6 + 0.4 * np.sin(2 * np.pi * 27 * T(0.55))), 0, 1.0), (aire(r, 0.55, ([(0, 2500), (0.55, 5200)], 0.4, 1)) * sube(0.55, 1), 0, 0.6), (burbuja(0.55, 210, 420, 9) * sube(0.55, 1), 0, 0.4)))
s("Revienta", 2, "brutal")(lambda r, v: sala(r, une((chasquido(r, 0.02, 300, 12000, 0.003), 0, 1.0), (golpe(0.4, 240, 58, 0.08), 0, 0.9), (_moco(r, 0.45, 760 + 100 * v), 0.01, 0.8), (roce(r, 0.4, [(0, 95), (0.4, 40)], (520, 1200), 4, 0.35, cae(0.4, 0.13)), 0.02, 0.5)), 0.35, 0.14))
s("Esfera_Sale", 2)(lambda r, v: une(*[(burbuja(0.13, r.uniform(330, 520), r.uniform(700, 1000), 0.035), 0.05 * i, 0.9 - 0.12 * i) for i in range(5)], *[(pelota(r, 0.1, r.uniform(420, 640)), 0.05 * i + 0.02, 0.5) for i in range(5)]))
s("Esfera_Rebota", 4)(lambda r, v: pelota(r, 0.16, (466, 523, 587, 415)[v], 0.038))
s("Esfera_Choca", 3)(lambda r, v: une((pelota(r, 0.16, 620 + 90 * v, 0.03), 0, 1.0), (pelota(r, 0.1, 900 + 90 * v, 0.016), 0.045, 0.45), (chof(r, 0.14, 1500 + 150 * v, 280), 0, 0.45)))
s("Esfera_Truena", 2)(lambda r, v: une((chasquido(r, 0.012, 900, 10000, 0.002), 0, 0.9), (burbuja(0.12, 520 + 80 * v, 1250, 0.028), 0, 1.0)))
s("Esfera_Golpea", 2, "herida")(lambda r, v: une((pelota(r, 0.16, 330 + 40 * v, 0.035), 0, 1.0), (chof(r, 0.22, 1100, 170), 0, 0.8), (chasquido(r), 0, 0.5)))
s("CargaInvoca", 1)(lambda r, v: une((_suena(r, 0.55, 14, 30, 150, [(0, 0), (0.5, 1), (0.55, 0)]), 0, 1.0), (burbujas(r, 0.6, [(0, 20), (0.6, 110)], (260, 1100), 0.4) * sube(0.6, 0.8, 0.03), 0, 0.7)))
s("Invoca", 2)(lambda r, v: une((_nariz(r, 0.16, [(0, 210), (0.16, 330)], ("a", "a", "i"), 0.4), 0, 0.6), (aire(r, 0.22, (4300, 0.7, 1)) * cae(0.22, 0.06, 0.004), 0.15, 0.7), *[(burbuja(0.13, 380 + 90 * i, 900 + 130 * i, 0.035), 0.17 + 0.07 * i, 0.8) for i in range(4)]))
s("Muere", 1, "fuerte")(lambda r, v: une((_nariz(r, 1.3, [(0, 330), (0.2, 420), (1.3, 95)], ("a", "e", "u"), 0.4, 1.0, [(0, 0), (0.04, 1), (0.9, 0.8), (1.3, 0)]), 0, 1.0), (goma(r, 1.3, 260, (7, 13), 0.2, 0.7, 0.2, -1.2), 0, 0.6), (_infla(r, 1.0), 0.35, 0.4)))
s("Muere_Truena", 1, "brutal")(lambda r, v: sala(r, une((chasquido(r, 0.03, 250, 12000, 0.004), 0, 1.0), (golpe(0.8, 190, 38, 0.17, 0.05), 0, 1.0), (_moco(r, 0.7, 560), 0.01, 0.9), *[(_moco(r, 0.25, r.uniform(700, 1300)), 0.18 + 0.1 * i, 0.5 - 0.05 * i) for i in range(6)], (_boing(r, 0.7, FA * 1.5, 0.3, 0.6), 0.7, 0.35)), 0.6, 0.18))

# ============================================================================================================
# LA REINA DE LA TOSFERINA: viento, el «uuuup» de la tos ferina (la inspiración que silba) y hielo. Voz de mujer, fría.
# ============================================================================================================
s = Jefe("Jefe_TosFerina")


def _viento(r, d, f, env, silba=0.5):
    """Una corriente fría: el cuerpo ancho del aire y el silbido fino que lleva dentro."""
    return aire(r, d, (f, 0.75, 1.0), ([(t, 1.9 * g) for t, g in f] if isinstance(f, list) else 1.9 * f, 0.13, silba)) * curva(env, T(d))


def _uuup(r, d, de=330, a=780, env=None):
    """La inspiración de la tos ferina."""
    e = env or [(0, 0), (d * 0.15, 0.5), (d * 0.97, 1), (d, 0)]
    return suma(d, (canto(r, d, [(0, de), (d * 0.75, a * 0.85), (d, a)], [(0, "u"), (d * 0.7, "o"), (d, "a")], 0.85, 0.7, (7, 0.02), 0.45, e), 0, 1.0),
                (aire(r, d, ([(0, 900), (d, 2700)], 0.45, 1)) * curva(e, T(d)), 0, 0.75))


def _voz(r, d, f, voc=("a", "a"), env=None, aire_=0.3, brillo=0.5, vibra=(6, 0.02)):
    return canto(r, d, f, [(0, voc[0]), (d, voc[1])], 0.88, aire_, vibra, brillo, env or [(0, 0), (d * 0.1, 1), (d * 0.6, 0.8), (d, 0)])


def _escarcha(r, d, env, dens=160, f=(2400, 8500)):
    return hielo(r, d, dens, f, (0.008, 0.05), env)


def _quiebra(r, d=0.8, f=1500, grande=1.0):
    """Hielo que se rompe: el chasquido, los trozos grandes y la lluvia de astillas."""
    return une((chasquido(r, 0.03, 1200, 12000, 0.004), 0, 0.9), (modal(r, 0.4, f, VIDRIO, 0.09, 0.85, 0.08), 0, 0.8), (modal(r, 0.4, f * 0.62, PIEDRA, 0.06, 0.8, 0.08), 0, 0.7 * grande),
               (_escarcha(r, d, [(0, 1), (d * 0.5, 0.3), (d, 0)], [(0, 520), (d * 0.4, 130), (d, 15)]), 0.01, 0.9), (golpe(0.25, 210, 85, 0.05), 0, 0.5 * grande))


s("Entra", 1, "brutal")(lambda r, v: sala(r, une((_uuup(r, 1.0), 0, 1.0), (tose(r, 0.4, 250), 1.0, 0.9), (_viento(r, 1.4, [(0, 1700), (0.3, 1100), (1.4, 420)], [(0, 0), (0.1, 1), (1.4, 0)]), 0.98, 0.8), (_escarcha(r, 1.3, [(0, 0.3), (0.3, 1), (1.3, 0)], 110), 1.05, 0.5)), 0.9, 0.24))
s("Inhala", 1, "carga")(lambda r, v: _uuup(r, 0.95))
s("Rafaga", 3, "brutal")(lambda r, v: une((tose(r, 0.38, (250, 235, 268)[v], 0.92, 1.2), 0, 1.0), (_viento(r, 0.8, [(0, 2500), (0.12, 1600), (0.8, 520)], [(0, 0), (0.03, 1), (0.35, 0.7), (0.8, 0)], 0.35), 0.01, 0.9)))
s("Rafaga_Golpea", 2, "herida")(lambda r, v: une((golpe(0.3, 190, 66, 0.06), 0, 0.9), (aire(r, 0.35, ([(0, 1900), (0.35, 600)], 0.9, 1)) * cae(0.35, 0.08, 0.002), 0, 1.0), (chasquido(r, 0.03, 700, 7000, 0.006), 0, 0.6), (_escarcha(r, 0.3, [(0, 1), (0.3, 0)], 180), 0.01, 0.4)))
s("Rafaga_Choca", 2)(lambda r, v: une((aire(r, 0.45, ([(0, 1500 + 200 * v), (0.45, 480)], 0.8, 1)) * cae(0.45, 0.13, 0.006), 0, 1.0), (_escarcha(r, 0.4, [(0, 1), (0.4, 0)], 90), 0.02, 0.4)))
s("TosCorta", 3)(lambda r, v: une((tose(r, 0.28, (285, 262, 310)[v], 0.9), 0, 1.0), (aire(r, 0.3, ([(0, 2200), (0.3, 900)], 0.6, 1)) * cae(0.3, 0.08, 0.003), 0.01, 0.4)))


def _ventisca(r):
    d, c = 2.4, 0.4
    L = d + c
    t = T(L)
    f = 900 * 2 ** (0.55 * np.sin(2 * np.pi * t / d) + 0.25 * np.sin(2 * np.pi * 3 * t / d + 1))
    pf = [(x, f[min(int(x * SR), len(f) - 1)]) for x in np.linspace(0, L, 60)]
    x = aire(r, L, (pf, 0.6, 1.0), ([(a, 2.1 * b) for a, b in pf], 0.1, 0.55), (320, 0.7, 0.6)) * (0.7 + 0.3 * np.sin(2 * np.pi * 2 * t / d + 2))
    return bucle(suma(L, (x, 0, 1.0), (granos(r, L, 320, (3200, 8000), (0.001, 0.004)), 0, 0.22)), c)


s("Aliento", 1, "fuerte")(lambda r, v: une((boca(aire(r, 0.9, ([(0, 1500), (0.9, 900)], 1.1, 1)), [(0, "a"), (0.9, "o")], 0.9) * campana(0.9, 0.2), 0, 1.0), (_viento(r, 0.9, [(0, 700), (0.2, 1500), (0.9, 900)], [(0, 0), (0.12, 1), (0.9, 0)]), 0, 0.7), (_escarcha(r, 0.9, [(0, 0.2), (0.4, 1), (0.9, 0)], 220), 0.05, 0.6)))
s("Ventisca", 1, "bucle")(lambda r, v: _ventisca(r))
s("CargaHielo", 1, "carga")(lambda r, v: suma(1.4, (_viento(r, 1.4, [(0, 350), (1.4, 1700)], [(0, 0), (1.38, 1), (1.4, 0)]), 0, 0.9), (_escarcha(r, 1.4, [(0, 0.1), (1.4, 1)], [(0, 15), (1.4, 420)]), 0, 0.8), (_voz(r, 1.4, [(0, 240), (1.4, 350)], ("u", "u"), [(0, 0), (1.38, 1), (1.4, 0)], 0.9, 0.2), 0, 0.5)))
s("Congela", 1, "brutal")(lambda r, v: sala(r, une((chasquido(r, 0.03, 1500, 12000, 0.004), 0, 0.9), (modal(r, 1.1, 1318, VIDRIO, 0.35, 0.8, 0.004), 0.01, 0.6), (modal(r, 1.0, 1568, VIDRIO, 0.3, 0.8, 0.004), 0.03, 0.45), (golpe(0.25, 200, 82, 0.05), 0, 0.6),
    (_escarcha(r, 0.8, [(0, 1), (0.45, 0.6), (0.8, 0)], [(0, 1300), (0.3, 700), (0.8, 30)]), 0, 1.0), (roce(r, 0.45, [(0, 230), (0.45, 30)], (900, 2100, 3900), 9, 0.2) * cae(0.45, 0.2, 0.004), 0, 0.6)), 0.7, 0.2))
s("RompeHielo", 2, "fuerte")(lambda r, v: sala(r, _quiebra(r, 0.9, 1450 + 200 * v), 0.4, 0.14))
s("CargaNiebla", 1, "carga")(lambda r, v: suma(0.36, (aire(r, 0.36, ([(0, 700), (0.36, 2100)], 0.6, 1)) * sube(0.36, 0.9), 0, 1.0), (_uuup(r, 0.36, 300, 560), 0, 0.5)))
s("Niebla", 1)(lambda r, v: sala(r, une((aire(r, 1.6, ([(0, 1400), (0.4, 800), (1.6, 420)], 1.0, 1), (3600, 0.5, 0.25)) * campana(1.6, 0.2), 0, 1.0), *[(_voz(r, 1.6, f, ("u", "o"), [(0, 0), (0.5, 1), (1.6, 0)], 0.6, 0.2), 0, 0.3) for f in (311, 370, 466)]), 0.8, 0.2))
s("Niebla_Brota", 3)(lambda r, v: une((aire(r, 0.6, ([(0, 500), (0.15, 1100 + 150 * v), (0.6, 600)], 0.8, 1)) * campana(0.6, 0.2), 0, 1.0), (_escarcha(r, 0.45, [(0, 1), (0.45, 0)], 60), 0.05, 0.35)))


def _ah(r, d):
    """«Aaah... aaah... ¡AAAH...!»"""
    y = []
    for i, (a, l, f, g) in enumerate(((0, 0.24, 300, 0.45), (0.31, 0.27, 370, 0.7), (0.64, 0.36, 470, 1.0))):
        l, a = l * d, a * d
        y += [(_voz(r, l, [(0, f), (l, f * 1.35)], ("a", "a"), [(0, 0), (l * 0.5, 0.8), (l * 0.96, 1), (l, 0)], 0.5), a, g), (aire(r, l, ([(0, 1000 + 300 * i), (l, 2300 + 500 * i)], 0.5, 1)) * sube(l, 0.7, 0.02), a, g * 0.8)]
    return suma(d, *y)


s("CargaEstornudo", 1, "carga")(lambda r, v: suma(1.9, (_ah(r, 1.9), 0, 1.0), (_escarcha(r, 1.9, [(0, 0), (1.9, 1)], [(0, 5), (1.9, 260)]), 0, 0.35)))
s("Estornudo", 1, "brutal")(lambda r, v: sala(r, une((aire(r, 0.16, ([(0, 6200), (0.16, 3000)], 0.7, 1)) * cae(0.16, 0.07, 0.003), 0, 1.0), (_voz(r, 0.45, [(0, 640), (0.06, 560), (0.45, 260)], ("i", "u"), [(0, 0), (0.03, 1), (0.45, 0)], 0.5, 0.8), 0.05, 0.9), (golpe(0.6, 180, 42, 0.13, 0.05), 0.04, 0.9),
    (_viento(r, 1.4, [(0, 3000), (0.2, 1500), (1.4, 380)], [(0, 0), (0.04, 1), (0.6, 0.6), (1.4, 0)], 0.3), 0.04, 0.9), (_escarcha(r, 1.2, [(0, 1), (1.2, 0)], 240), 0.05, 0.5)), 0.7, 0.2))
s("Estornudo_Golpea", 1, "herida")(lambda r, v: une((golpe(0.5, 170, 46, 0.11), 0, 1.0), (_quiebra(r, 0.6, 1100), 0, 0.7), (aire(r, 0.5, ([(0, 2200), (0.5, 500)], 0.9, 1)) * cae(0.5, 0.12, 0.003), 0, 0.8)))
s("Agotada", 1, "fuerte")(lambda r, v: une((tose(r, 0.3, 270), 0, 0.9), (tose(r, 0.28, 250), 0.27, 0.8), (tose(r, 0.3, 225), 0.52, 0.7), (_uuup(r, 0.5, 260, 430, [(0, 0), (0.3, 0.7), (0.5, 0)]), 0.8, 0.5), (_voz(r, 0.8, [(0, 330), (0.8, 170)], ("a", "u"), [(0, 0), (0.1, 1), (0.8, 0)], 0.9, 0.3), 1.25, 0.6)))
s("Jadea", 3, "reposo")(lambda r, v: une((_uuup(r, 0.3, 290 + 25 * v, 420 + 30 * v, [(0, 0), (0.2, 0.8), (0.3, 0)]), 0, 0.7), (boca(soplo(r, 0.4, [(0, 1700), (0.4, 800)], 0.9, campana(0.4, 0.25)), [(0, "a"), (0.4, "u")], 0.9), 0.32, 0.9)))
s("Recupera", 1)(lambda r, v: une((_uuup(r, 0.5, 280, 620), 0, 0.8), (_voz(r, 0.35, [(0, 330), (0.1, 440), (0.35, 370)], ("m", "a"), None, 0.15, 0.6), 0.5, 0.9), (modal(r, 0.8, 1864, VIDRIO, 0.25, 0.6, 0.004), 0.5, 0.3), (_viento(r, 0.7, [(0, 700), (0.7, 1500)], [(0, 0), (0.4, 1), (0.7, 0)]), 0.35, 0.5)))
s("Enfurece", 1, "brutal")(lambda r, v: sala(r, une((_voz(r, 1.2, [(0, 620), (0.15, 1080), (0.7, 980), (1.2, 520)], ("i", "a"), [(0, 0), (0.05, 1), (0.8, 0.9), (1.2, 0)], 0.35, 0.95, (9, 0.035)), 0, 1.0), (garganta(r, 1.1, [(0, 190), (0.2, 300), (1.1, 160)], [(0, "i"), (0.3, "a"), (1.1, "e")], 0.95, 0.8, 0.7, 2, 2.4, [(0, 0), (0.05, 1), (1.1, 0)]), 0, 0.7),
    (_viento(r, 1.4, [(0, 800), (0.4, 2100), (1.4, 700)], [(0, 0), (0.3, 1), (1.4, 0)]), 0, 0.7), (_quiebra(r, 0.8, 1300, 0.5), 0.12, 0.5)), 0.9, 0.22))
s("Corona_Cruje", 2)(lambda r, v: une((_quiebra(r, 0.5, 1900 + 250 * v, 0.3), 0, 0.9), (modal(r, 0.9, 1244, BARRA, 0.3, 0.6, 0.01), 0, 0.5), (roce(r, 0.4, [(0, 40), (0.4, 95)], (1300, 2900, 4700), 9, 0.3) * campana(0.4), 0.05, 0.5)))
s("Corona_Rompe", 1, "brutal")(lambda r, v: sala(r, une((_quiebra(r, 1.2, 1250, 1.0), 0, 1.0), (modal(r, 1.6, 932, BARRA, 0.5, 0.7, 0.02), 0, 0.7), (modal(r, 1.4, 1175, BARRA, 0.4, 0.7, 0.02), 0.06, 0.5), *[(modal(r, 0.4, r.uniform(1800, 3200), BARRA, 0.09, 0.6), 0.35 + 0.14 * i, 0.45 - 0.05 * i) for i in range(6)]), 0.8, 0.2))
s("Golpea", 2, "herida")(lambda r, v: une((golpe(0.28, 175, 72, 0.055), 0, 0.9), (chasquido(r, 0.03, 900, 9000, 0.006), 0, 0.8), (_quiebra(r, 0.35, 1700 + 200 * v, 0.4), 0, 0.7)))


def _vuela(r):
    d, c = 2.6, 0.4
    L = d + c
    t = T(L)
    x = aire(r, L, (420, 0.8, 1.0), (1500, 0.3, 0.35)) * (0.6 + 0.4 * np.sin(2 * np.pi * 2 * t / d))
    tela = mojado(r, L, 2300, 0.5, 13, np.ones(N(L)), 0.02) * (0.5 + 0.5 * np.sin(2 * np.pi * 3 * t / d) ** 2)
    return bucle(suma(L, (x, 0, 1.0), (tela, 0, 0.3)), c)


s("Vuela", 1, "bucle")(lambda r, v: _vuela(r))
s("Muere", 1, "brutal")(lambda r, v: sala(r, une((tose(r, 0.35, 240), 0, 0.8), (tose(r, 0.33, 215), 0.33, 0.7), (_uuup(r, 0.9, 260, 900), 0.66, 0.9), (_voz(r, 1.5, [(0, 700), (0.3, 620), (1.5, 190)], ("a", "u"), [(0, 0), (0.05, 1), (1.5, 0)], 0.6, 0.6), 1.55, 1.0),
    (_quiebra(r, 1.4, 1100), 1.75, 0.8), (_quiebra(r, 1.0, 1700, 0.4), 2.15, 0.5), (_viento(r, 2.0, [(0, 1600), (2.0, 260)], [(0, 0), (0.1, 1), (2.0, 0)]), 1.55, 0.7)), 1.0, 0.24))

# ============================================================================================================
# LA COLMENA: una nave viva. Un motor hecho de miles de alas; avisa con sirenas, marca con pitidos y truena.
# ============================================================================================================
s = Jefe("Jefe_Colmena")


def _alas(r, d, f, n=12, aletea=26, env=None):
    """El enjambre: muchas alas que no se ponen de acuerdo."""
    t = T(d)
    y = np.zeros(len(t))
    base = curva(f, t, True)
    for _ in range(n):
        k = base * r.uniform(0.82, 1.22) * vaiven(r, d, 11, 0.09)
        ph = np.cumsum(k) / SR + r.random()
        am = 0.45 + 0.55 * np.abs(np.sin(np.pi * (aletea * r.uniform(0.7, 1.3) * t + r.random()))) * vaiven(r, d, 5, 0.6)
        y += ((ph % 1) * 2 - 1) * am
    y = banda(y, 260, 5200, 1)
    return y if env is None else y * curva(env, t)


def _motor(r, d, f, turbina=1.0, env=None):
    t = T(d)
    k = curva(f, t, True)
    ph = np.cumsum(k) / SR
    x = np.tanh(2.2 * np.sin(2 * np.pi * ph) + 0.8 * np.sin(4 * np.pi * ph + 0.6)) + 0.4 * ((ph * 3 % 1) - 0.5)
    x = x * (0.75 + 0.25 * np.sin(2 * np.pi * ph / 4)) + 0.10 * turbina * np.sin(2 * np.pi * ph * 14.5) + 0.35 * pico(aire(r, d, (700, 0.8, 1)))
    return x if env is None else x * curva(env, t)


def _sirena(r, d, f1, f2, cada=0.2, env=None):
    """La alarma de la nave: dos notas de bocina."""
    t = T(d)
    f = np.where((t / cada).astype(int) % 2 == 0, f1, f2) * (1 + 0.004 * np.sin(2 * np.pi * 6 * t))
    ph = np.cumsum(f) / SR
    x = banda(np.tanh(3 * np.sin(2 * np.pi * ph) + np.sin(4 * np.pi * ph)), 300, 3800, 1)
    return x * (campana(d, 0.2, 0.3) if env is None else curva(env, t))


def _pitido(d, f, tau=None):
    t = T(d)
    return (np.sin(2 * np.pi * f * t) + 0.35 * np.sin(6 * np.pi * f * t)) * np.minimum(1, t / 0.002) * np.minimum(1, (d - t) / 0.004) * (np.exp(-t / tau) if tau else 1)


def _estalla(r, d=1.0, f=90):
    """Una explosión: el golpe, el fuego que se abre y los pedazos."""
    return une((golpe(d, f * 1.7, f * 0.42, d * 0.18, 0.05, 2.6), 0, 1.0), (aire(r, d, ([(0, 2200), (0.06, 900), (d, 180)], 1.1, 1)) * cae(d, d * 0.2, 0.003), 0, 1.0), (chasquido(r, 0.03, 400, 9000, 0.006), 0, 0.7),
               (chispas(r, d, [(0, 700), (d * 0.6, 60), (d, 0)], 900, 5000), 0.02, 0.35))


s("Entra", 1, "brutal")(lambda r, v: sala(r, une((_motor(r, 1.8, [(0, 24), (1.2, 52), (1.8, 48)], 1.0, [(0, 0), (1.1, 1), (1.8, 0)]), 0, 0.9), (_alas(r, 1.8, [(0, 120), (1.2, 210), (1.8, 180)], 14, 26, [(0, 0), (1.0, 1), (1.8, 0)]), 0, 0.8), (_sirena(r, 1.2, 233, 174.6, 0.6, [(0, 0), (0.08, 1), (1.0, 0.8), (1.2, 0)]), 0.6, 0.6)), 0.9, 0.2))
s("Enfurece", 1, "brutal")(lambda r, v: sala(r, une((_motor(r, 1.4, [(0, 46), (1.4, 92)], 1.4, [(0, 0.5), (1.1, 1), (1.4, 0)]), 0, 0.9), (_alas(r, 1.4, [(0, 180), (0.7, 330), (1.4, 260)], 16, 34, [(0, 0.3), (0.5, 1), (1.4, 0)]), 0, 1.0), (_sirena(r, 1.2, 466, 370, 0.15), 0.1, 0.5)), 0.7, 0.18))


def _motor_bucle(r):
    d, c = 2.0, 0.3
    L = d + c
    t = T(L)
    x = _motor(r, L, 50.0, 0.8)
    return bucle(suma(L, (x, 0, 1.0), (_alas(r, L, 170, 14, 25), 0, 0.55), (aire(r, L, (260, 0.8, 1)) * (0.7 + 0.3 * np.sin(2 * np.pi * 3 * t / d)), 0, 0.4)), c)


s("Motor", 1, "bucle")(lambda r, v: _motor_bucle(r))
s("Zumba", 3, "reposo")(lambda r, v: _alas(r, 1.0, [(0, 150 + 25 * v), (0.45, 235 + 30 * v), (1.0, 140 + 20 * v)], 14, 24 + 3 * v, [(0, 0), (0.4, 1), (1.0, 0)]))
s("CargaRafaga", 1, "carga")(lambda r, v: suma(0.7, (_motor(r, 0.7, [(0, 40), (0.7, 125)], 2.2) * sube(0.7, 1), 0, 0.9), (_alas(r, 0.7, [(0, 180), (0.7, 420)], 10, 40) * sube(0.7, 1.2), 0, 0.7), (aire(r, 0.7, ([(0, 900), (0.7, 3600)], 0.4, 1)) * sube(0.7, 1.4), 0, 0.5)))
s("Rafaga", 4)(lambda r, v: une((zap(r, 0.18, (1500, 1750, 1350, 1600)[v], 150, 2.2, 0.045), 0, 0.8), (chof(r, 0.2, 1100, 160), 0, 0.7), (_alas(r, 0.22, 380, 6, 60) * cae(0.22, 0.07), 0, 0.5), (golpe(0.18, 190, 80, 0.035), 0, 0.7)))
s("Espora_Cae", 3)(lambda r, v: une((canto(r, 0.4, [(0, 980 + 90 * v), (0.4, 430)], "u", 0.7, 0.15, (9, 0.02), 0.2, [(0, 0), (0.03, 1), (0.4, 0)]), 0, 0.7), (burbuja(0.12, 260, 520, 0.04), 0, 0.8), (_alas(r, 0.3, 300, 5, 40, [(0, 0.8), (0.3, 0)]), 0, 0.4)))
s("Espora_Choca", 3)(lambda r, v: une((chof(r, 0.2, 1000 + 130 * v, 170), 0, 1.0), (granos(r, 0.16, [(0, 260), (0.16, 20)], (1200, 3800), (0.002, 0.008)), 0, 0.4)))
s("Espora_Revienta", 3, "fuerte")(lambda r, v: une((golpe(0.4, 185, 62, 0.08), 0, 0.9), (chof(r, 0.35, 720 + 90 * v, 130), 0, 1.0), (aire(r, 0.5, ([(0, 1800), (0.5, 500)], 0.9, 1)) * cae(0.5, 0.12, 0.003), 0, 0.7)))


def _marca(r, d, de, a, fijo=0.0):
    """La mira que te busca: pitidos cada vez más juntos y, al final, el tono fijo."""
    capas, t0, cada = [], 0.0, de
    while t0 < d - fijo - 0.02:
        capas.append((_pitido(min(0.045, cada * 0.6), 1244.5), t0, 0.6 + 0.4 * t0 / d))
        cada = max(0.05, de + (a - de) * (t0 + cada) / d)
        t0 += cada
    if fijo:
        capas.append((_pitido(fijo, 1661.2), d - fijo, 1.0))
    return suma(d, *capas, (_alas(r, d, [(0, 200), (d, 330)], 6, 40) * sube(d, 1.2), 0, 0.35), (_motor(r, d, [(0, 60), (d, 95)]) * sube(d, 1.5), 0, 0.4))


s("Misil_Apunta", 1, "carga")(lambda r, v: _marca(r, 0.8, 0.17, 0.09))
s("Misil_Fijo", 1, "carga")(lambda r, v: _marca(r, 0.45, 0.075, 0.05, 0.16))
s("Misil_Sale", 2, "fuerte")(lambda r, v: une((_estalla(r, 0.35, 110), 0, 0.7), (aire(r, 1.0, ([(0, 500), (0.15, 1900), (1.0, 700)], 0.8, 1)) * curva([(0, 0), (0.05, 1), (1.0, 0)], T(1.0)) * vaiven(r, 1.0, 34, 0.4), 0, 1.0), (_motor(r, 0.9, [(0, 95), (0.9, 150 + 20 * v)], 1.5, [(0, 1), (0.9, 0)]), 0, 0.5)))
s("Misil_Explota", 2, "brutal")(lambda r, v: sala(r, une((_estalla(r, 1.1, 88 - 8 * v), 0, 1.0), (chof(r, 0.5, 520, 100), 0.02, 0.5)), 0.6, 0.18))
s("AvisoBombardeo", 1, "carga")(lambda r, v: suma(0.8, (_sirena(r, 0.8, 587, 440, 0.133, [(0, 0.5), (0.78, 1), (0.8, 0)]), 0, 0.9), (_motor(r, 0.8, [(0, 45), (0.8, 78)]) * sube(0.8, 1), 0, 0.7)))
s("CargaEnjambre", 1, "carga")(lambda r, v: suma(0.8, (_alas(r, 0.8, [(0, 130), (0.8, 400)], 16, 32) * sube(0.8, 0.9), 0, 1.0), (granos(r, 0.8, [(0, 20), (0.8, 260)], (900, 3200), (0.002, 0.008)) * sube(0.8, 1), 0, 0.4)))
s("Enjambre", 2, "fuerte")(lambda r, v: une((chof(r, 0.35, 700, 120), 0, 0.7), (_alas(r, 1.1, [(0, 330 + 40 * v), (0.3, 460), (1.1, 240)], 18, 36, [(0, 0), (0.05, 1), (0.5, 0.8), (1.1, 0)]), 0, 1.0), *[(burbuja(0.12, 330 + 60 * i, 760 + 80 * i, 0.03), 0.05 * i, 0.4) for i in range(5)]))
s("Falla", 2)(lambda r, v: une((_motor(r, 0.8, [(0, 62), (0.8, 22)], 0.6, [(0, 1), (0.8, 0)]) * (vaiven(r, 0.8, 19, 1.0) > 0.75), 0, 1.0), (electrico(r, 0.5, 60, 300, 1.0, [(0, 1), (0.5, 0)]), 0, 0.6), (golpe(0.3, 170, 70, 0.06), 0, 0.5)))
s("Golpea", 2, "herida")(lambda r, v: une((modal(r, 0.45, 250 + 40 * v, (1, 1.83, 2.71, 4.1, 5.6), 0.12, 0.9), 0, 1.0), (_alas(r, 0.45, [(0, 420), (0.45, 230)], 10, 48, [(0, 1), (0.45, 0)]), 0, 0.8), (golpe(0.22, 165, 78, 0.05), 0, 0.6), (chasquido(r, 0.02, 1200, 9000, 0.004), 0, 0.6)))
s("Muere", 1, "brutal")(lambda r, v: sala(r, une((_motor(r, 2.4, [(0, 88), (0.4, 70), (2.4, 11)], 1.6, [(0, 1), (1.8, 0.7), (2.4, 0)]) * vaiven(r, 2.4, 9, 0.6), 0, 0.9), (_alas(r, 2.2, [(0, 420), (2.2, 110)], 16, 30, [(0, 1), (1.4, 0.5), (2.2, 0)]), 0, 0.7), (_sirena(r, 1.2, 466, 370, 0.15, [(0, 0.7), (1.2, 0)]), 0, 0.4),
    (_estalla(r, 0.6, 120), 0.5, 0.6), (_estalla(r, 0.6, 105), 1.0, 0.7), (_estalla(r, 1.5, 70), 2.2, 1.0)), 0.9, 0.2))

# ============================================================================================================
# EL ABSCESO: pus a presión dentro de una bolsa caliente. Late, se hincha, chilla por donde se escapa y revienta.
# ============================================================================================================
s = Jefe("Jefe_Absceso")


def _pus(r, d, f=420, espeso=0.5):
    """Algo muy espeso que se mueve por dentro."""
    return suma(d, (mojado(r, d, f, 0.7, 26, np.ones(N(d))), 0, 1.0), (burbujas(r, d, 26, (110, 480), 0.3, (0.02, 0.07)), 0, espeso))


def _late(r, f=62, moja=0.5):
    uno = une((golpe(0.24, f * 1.7, f, 0.05, 0.02), 0, 1.0), (_pus(r, 0.24, 380) * cae(0.24, 0.07, 0.01), 0, moja))
    dos = une((golpe(0.22, f * 2.1, f * 1.25, 0.04, 0.02), 0, 1.0), (_pus(r, 0.2, 520) * cae(0.2, 0.05, 0.01), 0, moja))
    return une((uno, 0, 1.0), (dos, 0.21, 0.7))


def _fuga(r, d, de, a, env):
    """Por donde se le escapa: un hilo de presión que chilla."""
    return suma(d, (roce(r, d, [(0, de), (d, a)], (1200, 2300, 3600), 8, 0.08, env), 0, 0.7), (aire(r, d, ([(0, de * 3), (d, a * 3.4)], 0.4, 1)) * curva(env, T(d)), 0, 0.8))


def _gime(r, d, f, voc=("o", "u"), env=None):
    return garganta(r, d, [(0, f), (d * 0.3, f * 1.35), (d, f * 0.75)], [(0, "u"), (d * 0.3, voc[0]), (d, voc[1])], 2.0, 0.5, 0.5, 2, 2.0, env or [(0, 0), (d * 0.1, 1), (d * 0.6, 0.8), (d, 0)])


s("Entra", 1, "brutal")(lambda r, v: sala(r, une((_late(r, 55), 0, 0.8), (_late(r, 58), 0.5, 0.9), (_pus(r, 1.6) * sube(1.6, 0.8, 0.2), 0, 0.6), (_gime(r, 1.2, 72), 0.85, 1.0), (chof(r, 0.5, 420, 85), 0.85, 0.8)), 0.6, 0.18))
s("Marcado", 1, "fuerte")(lambda r, v: une((_gime(r, 0.6, 128, ("a", "o")), 0, 1.0), (_fuga(r, 0.5, 620, 900, [(0, 0), (0.1, 1), (0.5, 0)]), 0, 0.5), (chof(r, 0.25, 700, 130), 0, 0.6)))
s("Late", 3, "reposo")(lambda r, v: _late(r, 58 + 4 * v, 0.7))
s("CargaEscupe", 1, "carga")(lambda r, v: suma(0.6, (_fuga(r, 0.6, 380, 980, [(0, 0.1), (0.59, 1), (0.6, 0)]), 0, 0.8), (_pus(r, 0.6, 520, 0.8) * sube(0.6, 0.9), 0, 0.9), (burbuja(0.6, 75, 190, 9) * sube(0.6, 1.3), 0, 0.6)))
s("Escupe", 3)(lambda r, v: une((chof(r, 0.35, 780 + 90 * v, 130), 0, 1.0), (aire(r, 0.3, ([(0, 2800), (0.3, 800)], 0.6, 1)) * cae(0.3, 0.07, 0.003), 0, 0.6), (_gime(r, 0.3, 118 + 8 * v, ("a", "u")), 0, 0.5)))
s("EscupeGrande", 2, "fuerte")(lambda r, v: une((chof(r, 0.55, 560 + 70 * v, 90), 0, 1.0), (golpe(0.4, 160, 48, 0.1), 0, 0.8), (_fuga(r, 0.45, 1100, 420, [(0, 1), (0.45, 0)]), 0, 0.5), (_gime(r, 0.5, 88, ("a", "u")), 0, 0.7)))
s("Gota_Cae", 4)(lambda r, v: une((chof(r, 0.26, (760, 900, 640, 1020)[v], 150), 0, 1.0), (burbuja(0.18, 190 + 20 * v, 420, 0.05), 0.05, 0.4)))
s("Encapsula", 1, "fuerte")(lambda r, v: une((roce(r, 0.3, [(0, 130), (0.3, 40)], (280, 640, 1200), 6, 0.25, [(0, 0.4), (0.25, 1), (0.3, 0.6)]), 0, 0.8), (_pus(r, 0.35, 600) * campana(0.35, 0.6), 0, 0.8), (golpe(0.45, 130, 50, 0.11), 0.27, 1.0), (modal(r, 0.35, 190, PARCHE, 0.09), 0.27, 0.8), (chasquido(r, 0.03, 500, 6000, 0.006), 0.27, 0.5)))
s("SeAbre", 1, "brutal")(lambda r, v: une((chof(r, 0.6, 520, 90), 0, 1.0), (granos(r, 0.3, [(0, 1300), (0.3, 150)], (500, 2300), (0.002, 0.009)) * cae(0.3, 0.12, 0.003), 0, 0.6), (_fuga(r, 0.9, 1250, 380, [(0, 0), (0.02, 1), (0.9, 0)]), 0, 0.7), (_gime(r, 0.8, 120, ("a", "o")), 0.02, 0.8)))
s("Llama", 1)(lambda r, v: une((_gime(r, 0.45, 96, ("o", "u")), 0, 0.8), (_gime(r, 0.6, 118, ("a", "u")), 0.38, 1.0), (_late(r, 66), 0.1, 0.5)))
s("Golpea", 2, "herida")(lambda r, v: une((_fuga(r, 0.35, 1150, 480, [(0, 1), (0.08, 0.7), (0.35, 0)]), 0, 0.9), (chof(r, 0.35, 520 + 80 * v, 105), 0, 0.9), (_pus(r, 0.4, 600, 1.0) * cae(0.4, 0.15, 0.003), 0, 0.8), (golpe(0.25, 150, 62, 0.055), 0, 0.6)))
s("Muere", 1, "brutal")(lambda r, v: sala(r, une((_gime(r, 1.0, 132, ("a", "o")), 0, 0.9), (_fuga(r, 0.95, 500, 1500, [(0, 0.2), (0.94, 1), (0.95, 0)]), 0, 0.8), (_estalla(r, 0.9, 92), 0.94, 0.9), (chof(r, 0.9, 480, 80), 0.94, 1.0), *[(chof(r, 0.24, r.uniform(500, 1100), r.uniform(120, 190)), 1.2 + 0.12 * i, 0.55 - 0.05 * i) for i in range(7)], (_pus(r, 1.2, 380) * cae(1.2, 0.5), 1.1, 0.5)), 0.6, 0.18))

# ============================================================================================================
# EL MASTOCITO (minijefe): una célula tuya que se asusta de todo. Vocecita chillona, comezón y gránulos de palomita.
# ============================================================================================================
s = Jefe("Jefe_Mastocito")


def _vocecita(r, d, f, voc, env=None, brillo=0.6, aire_=0.12, vibra=(8, 0.02)):
    return canto(r, d, f, voc, 0.62, aire_, vibra, brillo, env or [(0, 0), (0.02, 1), (d * 0.7, 0.8), (d, 0)])


def _palomita(r, f=900):
    return une((chasquido(r, 0.01, 900, 9000, 0.002), 0, 0.8), (burbuja(0.09, f, f * 1.7, 0.018, 0.0008), 0, 1.0), (modal(r, 0.08, f * 2.1, MADERA, 0.008), 0, 0.4))


def _achis(r, f=520, g=1.0):
    return une((_vocecita(r, 0.14, [(0, f * 0.8), (0.14, f * 1.3)], "a"), 0, 0.7), (aire(r, 0.18, ([(0, 6800), (0.18, 3600)], 0.6, 1)) * cae(0.18, 0.06, 0.004), 0.13, 0.9 * g), (_vocecita(r, 0.25, [(0, f * 1.9), (0.06, f * 1.7), (0.25, f * 0.9)], [(0, "i"), (0.25, "u")]), 0.16, 1.0))


s("Entra", 1, "fuerte")(lambda r, v: une((_vocecita(r, 0.28, [(0, 380), (0.1, 420), (0.28, 760)], [(0, "e"), (0.28, "i")]), 0, 1.0), *[(_palomita(r, r.uniform(700, 1300)), 0.3 + 0.07 * i, 0.7) for i in range(6)], (_vocecita(r, 0.55, [(0, 720), (0.15, 880), (0.55, 420)], [(0, "a"), (0.55, "o")], None, 0.75, 0.2, (11, 0.05)), 0.62, 1.0)))
s("Enfurece", 1, "fuerte")(lambda r, v: une((garganta(r, 0.9, [(0, 230), (0.3, 340), (0.9, 270)], [(0, "e"), (0.4, "i"), (0.9, "a")], 0.72, 0.8, 0.4, 2, 2.6, [(0, 0), (0.06, 1), (0.75, 0.9), (0.9, 0)]), 0, 1.0), *[(golpe(0.12, 210, 110, 0.03), 0.1 + 0.14 * i, 0.6) for i in range(5)], (granos(r, 0.9, [(0, 40), (0.9, 220)], (800, 2200), (0.004, 0.012), modos=MADERA) * campana(0.9, 0.7), 0, 0.5)))
s("Golpea", 2, "herida")(lambda r, v: une((pelota(r, 0.2, 350 + 60 * v, 0.05), 0, 1.0), (_vocecita(r, 0.16, [(0, 900 + 80 * v), (0.16, 640)], [(0, "a"), (0.16, "i")]), 0.01, 0.7), (_palomita(r, 1100), 0, 0.6), (golpe(0.16, 210, 110, 0.035), 0, 0.5)))
s("CargaEstornudo", 1, "carga")(lambda r, v: suma(0.9, *[(_vocecita(r, 0.24 + 0.06 * i, [(0, 380 + 90 * i), (0.24 + 0.06 * i, 560 + 150 * i)], "a", [(0, 0), (0.2 + 0.06 * i, 1), (0.24 + 0.06 * i, 0)], 0.6, 0.5), 0.29 * i, 0.5 + 0.25 * i) for i in range(3)], (aire(r, 0.9, ([(0, 1100), (0.9, 3200)], 0.5, 1)) * sube(0.9, 1.2), 0, 0.5)))
s("Estornuda", 2, "fuerte")(lambda r, v: une((aire(r, 0.18, ([(0, 6800), (0.18, 3600)], 0.6, 1)) * cae(0.18, 0.06, 0.003), 0, 0.9), (_vocecita(r, 0.3, [(0, 990 + 90 * v), (0.06, 900 + 80 * v), (0.3, 460)], [(0, "i"), (0.3, "u")]), 0.02, 1.0), (golpe(0.3, 190, 70, 0.07), 0, 0.7), (soplo(r, 0.5, [(0, 2400), (0.5, 700)], 0.7, cae(0.5, 0.14)), 0, 0.6)))
s("Gota_Cae", 3)(lambda r, v: chof(r, 0.18, 1200 + 180 * v, 220))
s("CargaNube", 1, "carga")(lambda r, v: suma(0.8, (aire(r, 0.8, ([(0, 600), (0.8, 2300)], 0.5, 1)) * sube(0.8, 0.8), 0, 0.9), (_vocecita(r, 0.8, [(0, 300), (0.8, 620)], "u", [(0, 0), (0.78, 1), (0.8, 0)], 0.3, 0.4), 0, 0.7), (roce(r, 0.8, [(0, 140), (0.8, 460)], (700, 1500, 2600), 7, 0.1) * sube(0.8, 1.2), 0, 0.4)))
s("Nube", 2)(lambda r, v: une((aire(r, 0.8, ([(0, 1900), (0.1, 1100 + 150 * v), (0.8, 600)], 0.9, 1)) * cae(0.8, 0.22, 0.02), 0, 1.0), (_vocecita(r, 0.2, [(0, 520), (0.2, 300)], [(0, "u"), (0.2, "o")], None, 0.3, 0.6), 0, 0.5), (granos(r, 0.7, [(0, 260), (0.7, 10)], (3000, 8000), (0.001, 0.004)), 0.02, 0.3)))
s("CargaGranulos", 1, "carga")(lambda r, v: suma(0.8, *[(_palomita(r, 520 + 45 * i), 0.8 * (1 - 0.86 ** i) * 1.06, 0.4 + 0.045 * i) for i in range(13)], (_vocecita(r, 0.8, [(0, 340), (0.8, 700)], "m", [(0, 0), (0.78, 1), (0.8, 0)], 0.6, 0.1, (14, 0.04)), 0, 0.7)))
s("Granulos", 2, "fuerte")(lambda r, v: une(*[(_palomita(r, r.uniform(620, 1500)), 0.028 * i + r.uniform(0, 0.012), r.uniform(0.6, 1)) for i in range(10)], (golpe(0.25, 200, 80, 0.05), 0, 0.7), (_vocecita(r, 0.3, [(0, 700 + 80 * v), (0.3, 480)], "a"), 0, 0.6)))
s("Granulo_Choca", 3)(lambda r, v: _palomita(r, (820, 1000, 680)[v]))
s("Polen", 2)(lambda r, v: une((soplo(r, 0.8, [(0, 900), (0.4, 2100), (0.8, 1300)], 0.6), 0, 0.8), (granos(r, 0.8, 70, (2600, 6200), (0.01, 0.04), campana(0.8), VIDRIO[:2]), 0, 0.5)))
s("Comezon", 3)(lambda r, v: une((granos(r, 0.4, 700, (1500 + 200 * v, 4200), (0.001, 0.004)) * np.abs(np.sin(np.pi * T(0.4) * (15 + 2 * v))) ** 1.5, 0, 1.0), (_vocecita(r, 0.35, [(0, 480), (0.12, 640), (0.24, 520), (0.35, 700)], [(0, "i"), (0.35, "e")], None, 0.6, 0.15, (16, 0.06)), 0.03, 0.6)))
s("Alivio", 2)(lambda r, v: une((_vocecita(r, 0.7, [(0, 620), (0.12, 680), (0.7, 330 - 20 * v)], [(0, "a"), (0.4, "o"), (0.7, "m")], [(0, 0), (0.05, 1), (0.7, 0)], 0.35, 0.5, (5, 0.015)), 0, 1.0)))
s("Irrita", 2)(lambda r, v: une((_vocecita(r, 0.3, [(0, 420), (0.3, 640 + 70 * v)], [(0, "m"), (0.3, "i")], None, 0.85, 0.1, (19, 0.05)), 0, 1.0), (burbujas(r, 0.3, 60, (500, 1600)), 0, 0.4)))
s("Muere", 1, "fuerte")(lambda r, v: sala(r, une((_vocecita(r, 0.5, [(0, 500), (0.15, 760), (0.5, 640)], "a", [(0, 0), (0.3, 1), (0.5, 0)], 0.4, 0.6), 0, 0.7), (_vocecita(r, 1.5, [(0, 640), (0.25, 600), (1.5, 230)], [(0, "a"), (0.8, "o"), (1.5, "m")], [(0, 0), (0.06, 1), (0.7, 0.6), (1.5, 0)], 0.3, 0.6, (4.5, 0.02)), 0.5, 1.0),
    *[(modal(r, 1.2, f, VIDRIO, 0.4, 0.5, 0.002), 0.95 + 0.14 * i, 0.3) for i, f in enumerate((523, 659, 784, 1047))]), 0.7, 0.18))

# ============================================================================================================
# LA DIFTERIA (minijefe): una membrana gris como cuero mojado que tapa la garganta. Cruje, se estira y se desgarra.
# ============================================================================================================
s = Jefe("Jefe_Difteria")


def _cuero(r, d, de, a, env, f=320):
    return suma(d, (roce(r, d, [(0, de), (d, a)], (f, f * 2.1, f * 3.9, f * 6.1), 6, 0.3, env), 0, 1.0), (mojado(r, d, f * 2.4, 0.6, 32, np.ones(N(d))) * curva(env, T(d)), 0, 0.4))


def _desgarra(r, d=0.4, f=700):
    """Cuero que se rasga: cada vez más rápido."""
    return suma(d, (granos(r, d, [(0, 250), (d, 1500)], (f, f * 5), (0.0015, 0.007)) * sube(d, 0.5, 0.02), 0, 1.0), (_cuero(r, d, 45, 170, [(0, 0.3), (d * 0.95, 1), (d, 0)]), 0, 0.8))


def _ahogada(r, d, f, voc=("u", "o", "u"), env=None):
    """Una voz a la que no le pasa el aire."""
    x = garganta(r, d, [(0, f * 0.8), (d * 0.3, f * 1.3), (d, f * 0.7)], [(0, voc[0]), (d * 0.35, voc[1]), (d, voc[2])], 1.5, 0.8, 1.1, 2, 2.0, env or [(0, 0), (d * 0.12, 1), (d * 0.6, 0.8), (d, 0)])
    return grave(x, 1500, 1) * vaiven(r, d, 16, 0.45)


s("Entra", 1, "brutal")(lambda r, v: sala(r, une((_cuero(r, 1.1, 16, 62, [(0, 0), (0.9, 1), (1.1, 0)]), 0, 1.0), (_ahogada(r, 1.3, 78), 0.5, 1.0), (golpe(0.5, 130, 46, 0.12), 1.02, 0.7)), 0.7, 0.2))
s("Enfurece", 1, "brutal")(lambda r, v: sala(r, une((_ahogada(r, 1.2, 118, ("o", "a", "o")), 0, 1.0), (_desgarra(r, 0.7), 0.1, 0.8)), 0.6, 0.18))
s("Golpea", 2, "herida")(lambda r, v: une((_cuero(r, 0.35, 230, 45, [(0, 1), (0.35, 0)], 330 + 40 * v), 0, 1.0), (modal(r, 0.25, 185 + 25 * v, PARCHE, 0.05, 0.85), 0, 0.9), (chasquido(r, 0.035, 600, 8000, 0.007), 0, 0.9), (golpe(0.2, 150, 75, 0.045), 0, 0.5)))
s("Membrana_Cruje", 3, "reposo")(lambda r, v: _cuero(r, 0.9 + 0.1 * v, 22 + 6 * v, 46 + 8 * v, [(0, 0), (0.35, 1), (0.85, 0)], 300 + 30 * v))
s("CargaFragmentos", 1, "carga")(lambda r, v: suma(0.7, (_cuero(r, 0.7, 28, 130, [(0, 0.2), (0.69, 1), (0.7, 0)], 360), 0, 1.0), (aire(r, 0.7, ([(0, 300), (0.7, 1100)], 0.6, 1)) * sube(0.7, 1.3), 0, 0.5)))
s("Fragmentos", 2)(lambda r, v: une((granos(r, 0.22, [(0, 1600), (0.22, 200)], (850, 4200), (0.0015, 0.007)) * cae(0.22, 0.09, 0.003), 0, 0.9), (modal(r, 0.2, 210 + 30 * v, PARCHE, 0.04), 0, 0.8), (soplo(r, 0.35, [(0, 700), (0.35, 1700)], 0.5, campana(0.35, 0.2)), 0, 0.7), (_cuero(r, 0.25, 170, 60, [(0, 1), (0.25, 0)]), 0, 0.5)))
s("Fragmento_Cae", 3)(lambda r, v: une((chof(r, 0.2, 620 + 80 * v, 140), 0, 0.9), (modal(r, 0.15, 260 + 40 * v, PARCHE, 0.03), 0, 0.8)))
s("CargaFoco", 1, "carga")(lambda r, v: suma(0.9, (_cuero(r, 0.9, 18, 88, [(0, 0.1), (0.88, 1), (0.9, 0)], 270), 0, 1.0), (burbujas(r, 0.9, [(0, 8), (0.9, 70)], (160, 700)) * sube(0.9, 0.9), 0, 0.5)))
s("Foco_Brota", 2, "fuerte")(lambda r, v: une((_cuero(r, 0.6, 130, 34, [(0, 1), (0.6, 0)], 290 + 40 * v), 0, 0.9), (golpe(0.35, 140, 52, 0.09), 0, 0.8), (chof(r, 0.35, 520, 110), 0, 0.8)))
s("Foco_Rompe", 2, "fuerte")(lambda r, v: une((chasquido(r, 0.03, 600, 8000, 0.006), 0, 0.8), (chof(r, 0.35, 700, 120), 0, 0.9), (granos(r, 0.4, [(0, 1700), (0.4, 120)], (620 + 100 * v, 3400), (0.0015, 0.007)) * cae(0.4, 0.16, 0.003), 0, 1.0), (_cuero(r, 0.4, 180, 40, [(0, 1), (0.4, 0)]), 0, 0.7)))
s("CargaToxina", 1, "carga")(lambda r, v: suma(0.7, (_ahogada(r, 0.7, 84, ("u", "u", "o"), [(0, 0), (0.68, 1), (0.7, 0)]), 0, 0.9), (burbujas(r, 0.7, [(0, 15), (0.7, 90)], (200, 900), 0.4) * sube(0.7, 0.9), 0, 0.7)))
s("Toxina", 2)(lambda r, v: une((_ahogada(r, 0.35, 130 + 12 * v, ("o", "a", "u")), 0, 0.8), (aire(r, 0.4, ([(0, 1500), (0.4, 500)], 0.7, 1)) * cae(0.4, 0.12, 0.004), 0, 0.8), (chof(r, 0.3, 560, 120), 0, 0.7)))
s("Toxina_Choca", 2)(lambda r, v: une((chof(r, 0.25, 700 + 100 * v, 140), 0, 1.0), (aire(r, 0.4, (3200, 0.6, 1)) * vaiven(r, 0.4, 40, 0.7) * cae(0.4, 0.12, 0.01), 0, 0.5)))
s("Nube", 2)(lambda r, v: une((aire(r, 1.0, ([(0, 500), (0.25, 1200 + 150 * v), (1.0, 450)], 0.8, 1)) * campana(1.0, 0.2), 0, 1.0), (_ahogada(r, 0.8, 92, ("u", "o", "u")), 0, 0.6)))
s("Muere", 1, "brutal")(lambda r, v: sala(r, une((_ahogada(r, 1.3, 120, ("a", "o", "u"), [(0, 0), (0.05, 1), (0.9, 0.7), (1.3, 0)]), 0, 0.9), (_desgarra(r, 0.6, 500), 0.4, 0.8), (_desgarra(r, 0.7, 420), 1.0, 1.0), (chof(r, 0.6, 440, 85), 1.65, 1.0), (golpe(0.6, 115, 38, 0.15), 1.65, 0.8),
    (boca(soplo(r, 1.0, [(0, 600), (0.3, 2000), (1.0, 900)], 0.9), [(0, "u"), (0.4, "a"), (1.0, "a")], 1.0), 1.9, 0.6)), 0.7, 0.2))

# ============================================================================================================
# EL VSR (minijefe): células de gelatina que se funden en una sola masa. Entre más junta, más grave. ¡Bloop!
# ============================================================================================================
s = Jefe("Jefe_VSR")


def _bloop(r, d, f, sube_=1.9, tau=0.1):
    return une((burbuja(d, f, f * sube_, tau, 0.004), 0, 1.0), (burbuja(d * 0.8, f * 1.52, f * 1.52 * sube_, tau * 0.6, 0.004), 0.01, 0.4), (mojado(r, d, f * 4.5, 0.6, 45), 0, 0.5))


def _gelatina(r, d, f, tasa=(12, 6)):
    """La masa que tiembla como gelatina."""
    return goma(r, d, f, tasa, 0.18, d * 0.35, 0.15) * vaiven(r, d, 20, 0.3)


s("Entra", 1, "fuerte")(lambda r, v: une(*[(_bloop(r, 0.3, 420 - 45 * i, 1.7, 0.09), 0.17 * i, 0.6 + 0.07 * i) for i in range(6)], (_bloop(r, 0.6, 95, 1.6, 0.2), 1.05, 1.0), (_gelatina(r, 0.8, 120), 1.08, 0.7), (golpe(0.4, 140, 50, 0.1), 1.05, 0.7)))
s("Enfurece", 1, "brutal")(lambda r, v: une((garganta(r, 1.1, [(0, 90), (0.25, 160), (1.1, 80)], [(0, "u"), (0.3, "o"), (1.1, "u")], 1.8, 0.5, 0.3, 3, 2.2, [(0, 0), (0.1, 1), (0.7, 0.9), (1.1, 0)]) * vaiven(r, 1.1, 15, 0.5), 0, 1.0), (burbujas(r, 1.1, [(0, 30), (0.6, 80), (1.1, 10)], (180, 1000), 0.5, (0.01, 0.04)), 0, 0.7), (_gelatina(r, 1.0, 105), 0.05, 0.5)))
s("Golpea", 2, "herida")(lambda r, v: une((_gelatina(r, 0.55, 150 + 20 * v, (15, 7)), 0, 1.0), (_bloop(r, 0.3, 210 + 30 * v, 0.6, 0.1), 0, 0.9), (chof(r, 0.25, 700, 130), 0, 0.5)))
s("Fusiona", 3)(lambda r, v: une((_bloop(r, 0.45, 170 - 15 * v, 0.55, 0.16), 0, 1.0), (mojado(r, 0.4, [(0, 1300), (0.4, 450)], 0.6, 40, cae(0.4, 0.15, 0.004)), 0, 0.7), (_gelatina(r, 0.6, 150), 0.04, 0.5)))
s("Separa", 2)(lambda r, v: une((_bloop(r, 0.3, 260 + 40 * v, 2.3, 0.07), 0, 1.0), (_bloop(r, 0.26, 340 + 40 * v, 2.3, 0.06), 0.08, 0.8), (chof(r, 0.28, 900, 150), 0, 0.7), (roce(r, 0.2, [(0, 260), (0.2, 70)], (420, 980, 1900), 6, 0.2) * cae(0.2, 0.08, 0.003), 0, 0.5)))
s("Virion_Choca", 3)(lambda r, v: une((_bloop(r, 0.14, 480 + 80 * v, 1.8, 0.03), 0, 1.0), (chof(r, 0.14, 1400, 240), 0, 0.5)))
s("Celula_Truena", 3)(lambda r, v: une((chasquido(r, 0.015, 700, 8000, 0.003), 0, 0.7), (chof(r, 0.32, 760 + 90 * v, 135), 0, 1.0), (_bloop(r, 0.25, 300 + 40 * v, 2.6, 0.06), 0.01, 0.7)))
s("CargaGolpe", 1, "carga")(lambda r, v: suma(0.7, (goma(r, 0.7, 105, (5, 20), 0.2, 99, 0.0, 0.8) * sube(0.7, 1), 0, 0.9), (mojado(r, 0.7, [(0, 350), (0.7, 1000)], 0.7, 40, sube(0.7, 1)), 0, 0.8)))
s("GolpeMasa", 3, "fuerte")(lambda r, v: une((golpe(0.4, 145, 46, 0.1), 0, 1.0), (chof(r, 0.4, 480 + 60 * v, 100), 0, 1.0), (_gelatina(r, 0.6, 118 + 8 * v), 0.03, 0.6)))
s("CargaEmbiste", 1, "carga")(lambda r, v: suma(0.7, (roce(r, 0.7, [(0, 35), (0.7, 150)], (300, 720, 1450), 6, 0.2) * sube(0.7, 1), 0, 0.7), (_pus(r, 0.7, 700) * sube(0.7, 1), 0, 0.8), (burbuja(0.7, 240, 110, 9) * sube(0.7, 1.2), 0, 0.6)))
s("Embiste", 2)(lambda r, v: une((_bloop(r, 0.35, 130 + 20 * v, 3.0, 0.1), 0, 0.9), (soplo(r, 0.45, [(0, 350), (0.12, 1200), (0.45, 400)], 0.7, campana(0.45, 0.25)), 0, 0.8), (mojado(r, 0.4, 800, 0.8), 0, 0.6)))
s("CargaOnda", 1, "carga")(lambda r, v: suma(0.9, (_pus(r, 0.9, 500) * sube(0.9, 0.9), 0, 0.8), (burbuja(0.9, 60, 165, 9) * sube(0.9, 1.1), 0, 0.8), (burbujas(r, 0.9, [(0, 10), (0.9, 90)], (200, 1000)) * sube(0.9, 0.9), 0, 0.6)))
s("Onda", 2, "fuerte")(lambda r, v: une((golpe(0.5, 125, 42, 0.13), 0, 1.0), (satura(aire(r, 0.7, ([(0, 200), (0.2, 520), (0.7, 180)], 0.7, 1)), 1.6) * campana(0.7, 0.2), 0, 0.8), (_gelatina(r, 0.6, 95 + 10 * v), 0.03, 0.7), (chof(r, 0.35, 500, 100), 0, 0.6)))
s("Escupe", 2)(lambda r, v: une((_bloop(r, 0.22, 320 + 50 * v, 2.2, 0.05), 0, 0.9), (chof(r, 0.22, 1100, 180), 0, 0.8)))
s("Gota_Cae", 3)(lambda r, v: une((_bloop(r, 0.22, (290, 350, 250)[v], 1.9, 0.055), 0, 1.0), (chof(r, 0.16, 1100, 240), 0, 0.35)))
s("Muere", 1, "brutal")(lambda r, v: une((garganta(r, 1.2, [(0, 130), (0.2, 165), (1.2, 48)], [(0, "a"), (0.4, "o"), (1.2, "u")], 1.9, 0.5, 0.3, 3, 2.0, [(0, 0), (0.05, 1), (0.8, 0.7), (1.2, 0)]) * vaiven(r, 1.2, 14, 0.5), 0, 0.9), *[(_bloop(r, 0.3, r.uniform(180, 460), r.uniform(1.6, 2.6), 0.08), 0.5 + 0.12 * i, 0.7) for i in range(9)],
    (chof(r, 0.7, 460, 85), 1.6, 1.0), (_gelatina(r, 1.0, 88), 1.63, 0.5), (burbujas(r, 1.0, [(0, 90), (1.0, 5)], (200, 1200)), 1.65, 0.5)))
