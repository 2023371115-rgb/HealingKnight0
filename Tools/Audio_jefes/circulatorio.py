"""Sonidos de los jefes del Sistema Circulatorio."""
from taller import *

# ============================================================================================================
# T. CRUZI: un dragón. Varias gargantas a la vez, fuego que ruge y quema, alas de cuero y golpes que hunden el piso.
# ============================================================================================================
s = Jefe("Jefe_TCruzi")


def _ruge(r, d, f, abre="a", chilla=0.5, env=None):
    """El rugido: el pecho enorme abajo, la garganta rota en medio y un chillido de ave de presa encima."""
    e = env or [(0, 0), (d * 0.07, 1), (d * 0.55, 0.9), (d, 0)]
    pecho = garganta(r, d, [(0, f * 0.7), (d * 0.2, f * 1.45), (d * 0.6, f * 1.1), (d, f * 0.5)], [(0, "u"), (d * 0.18, abre), (d * 0.65, "o"), (d, "u")], 2.7, 0.7, 0.5, 3, 3.0, e)
    medio = garganta(r, d, [(0, f * 1.6), (d * 0.18, f * 3.1), (d * 0.6, f * 2.4), (d, f * 1.2)], [(0, "o"), (d * 0.2, "a"), (d, "e")], 1.6, 0.9, 0.7, 2, 2.6, e)
    ave = canto(r, d, [(0, f * 5), (d * 0.15, f * 9.5), (d * 0.6, f * 7.5), (d, f * 4)], [(0, "e"), (d * 0.3, "a"), (d, "e")], 1.0, 0.9, (27, 0.06), 0.9, e)
    return suma(d, (pecho, 0, 1.0), (medio, 0, 0.75), (ave * vaiven(r, d, 40, 0.7), 0, chilla * 0.6), (aire(r, d, ([(0, 600), (d * 0.2, 1600), (d, 500)], 0.8, 1)) * curva(e, T(d)), 0, 0.35))


def _cuero(r, d=0.4, f=420):
    """Un aletazo: el cuero que se tensa y empuja el aire."""
    return une((aire(r, d, ([(0, f * 0.6), (d * 0.3, f * 1.7), (d, f * 0.5)], 0.8, 1)) * campana(d, 0.28), 0, 1.0), (golpe(min(d, 0.3), 130, 58, 0.06), 0.05, 0.7), (roce(r, 0.12, [(0, 140), (0.12, 60)], (380, 820, 1500), 5, 0.3) * cae(0.12, 0.05), 0.04, 0.4))


def _impacto(r, d, de, a, tau, f=200):
    return une((golpe(d, de, a, tau, 0.035, 2.6), 0, 1.0), (modal(r, d, f, PIEDRA, tau * 0.5, 0.85, 0.05), 0, 0.5), (granos(r, d, [(0, 380), (d * 0.5, 50), (d, 0)], (350, 2300), (0.004, 0.02)), 0.02, 0.4), (chasquido(r, 0.03, 500, 7000, 0.006), 0, 0.5))


s("Ruge", 2, "brutal")(lambda r, v: sala(r, _ruge(r, 1.8 + 0.2 * v, (72, 64)[v]), 1.0, 0.24))
s("Enfurece", 1, "brutal")(lambda r, v: sala(r, une((_ruge(r, 2.0, 88, "a", 0.9), 0, 1.0), (fuego(r, 1.8, [(0, 0), (0.3, 1), (1.2, 0.8), (1.8, 0)]), 0.1, 0.6), (_impacto(r, 0.6, 120, 38, 0.15), 0.05, 0.5)), 1.0, 0.24))
s("Grune", 4, "reposo")(lambda r, v: une((garganta(r, 0.95 + 0.12 * v, [(0, 48 + 5 * v), (0.4, 66 + 6 * v), (0.95 + 0.12 * v, 44)], [(0, "u"), (0.4, ("r", "o", "a", "e")[v]), (0.95 + 0.12 * v, "u")], 2.5, 0.8, 0.6, 3, 2.4, [(0, 0), (0.2, 1), (0.95 + 0.12 * v, 0)]), 0, 1.0), (chispas(r, 0.8, 26, 1800, 6500), 0.1, 0.25)))
s("CargaLlamarada", 1, "carga")(lambda r, v: suma(1.0, (boca(aire(r, 1.0, ([(0, 350), (1.0, 1500)], 0.8, 1)), [(0, "u"), (1.0, "a")], 2.2) * sube(1.0, 0.9), 0, 0.9), (_ruge(r, 1.0, 52, "o", 0, [(0, 0), (0.98, 1), (1.0, 0)]), 0, 0.7), (fuego(r, 1.0, [(0, 0), (0.98, 1), (1.0, 0.9)], 0.5, 1.3), 0, 0.6)))
s("Llamarada", 2, "brutal")(lambda r, v: une((fuego(r, 1.4, [(0, 0), (0.05, 1), (0.6, 0.75), (1.4, 0)], 1.2, 1.2), 0, 1.0), (_ruge(r, 0.9, 84 + 8 * v, "a", 0.4), 0, 0.7), (golpe(0.5, 150, 42, 0.12, 0.05), 0, 0.7)))


def _llamas(r):
    d, c = 2.2, 0.4
    L = d + c
    t = T(L)
    late = 0.75 + 0.25 * np.sin(2 * np.pi * 3 * t / d) * np.sin(2 * np.pi * 5 * t / d + 1)
    return bucle(fuego(r, L, [(0, 1), (L, 1)], 1.1, 1.2) * late, c)


s("Llamas", 1, "bucle")(lambda r, v: _llamas(r))
s("Quema", 3, "herida")(lambda r, v: une((aire(r, 0.6, ([(0, 5400), (0.6, 2400)], 0.7, 1)) * vaiven(r, 0.6, 50, 0.7) * cae(0.6, 0.18, 0.004), 0, 1.0), (chispas(r, 0.6, [(0, 700), (0.6, 40)], 1800, 8000), 0, 0.6), (fuego(r, 0.5, [(0, 0), (0.03, 1), (0.5, 0)]), 0, 0.7), (golpe(0.25, 170, 70, 0.06), 0, 0.5)))
s("CargaFuego", 1, "carga")(lambda r, v: suma(0.45, (fuego(r, 0.45, [(0, 0), (0.44, 1), (0.45, 0.9)], 0.8, 1.2), 0, 0.9), (_ruge(r, 0.45, 70, "o", 0, [(0, 0), (0.44, 1), (0.45, 0)]), 0, 0.7)))
s("EscupeFuego", 3)(lambda r, v: une((fuego(r, 0.55, [(0, 0), (0.03, 1), (0.55, 0)], 1.2), 0, 1.0), (golpe(0.3, 190, 60, 0.07), 0, 0.8), (_ruge(r, 0.35, 105 + 9 * v, "a", 0.3), 0, 0.5)))
s("Fuego_Cae", 3)(lambda r, v: une((_impacto(r, 0.45, 150 - 10 * v, 48, 0.09, 260), 0, 0.8), (fuego(r, 0.8, [(0, 0), (0.03, 1), (0.8, 0)]), 0, 1.0)))
s("CargaEmbestida", 1, "carga")(lambda r, v: suma(0.7, (_ruge(r, 0.7, 60, "o", 0.1, [(0, 0), (0.68, 1), (0.7, 0)]), 0, 1.0), (roce(r, 0.7, [(0, 24), (0.7, 95)], (260, 640, 1500), 6, 0.3) * sube(0.7, 1), 0, 0.6), *[(_impacto(r, 0.16, 120, 55, 0.04), 0.1 + 0.19 * i, 0.35 + 0.1 * i) for i in range(3)]))
s("Embiste", 2, "brutal")(lambda r, v: une((_ruge(r, 0.8, 92 + 8 * v, "a", 0.6), 0, 0.9), (soplo(r, 0.8, [(0, 250), (0.18, 1100), (0.8, 260)], 0.8, campana(0.8, 0.22)), 0, 0.9), (_impacto(r, 0.4, 125, 45, 0.1), 0, 0.7)))
s("CargaPulso", 1, "carga")(lambda r, v: suma(0.8, (aire(r, 0.8, ([(0, 55), (0.8, 120)], 0.5, 1), ([(0, 200), (0.8, 640)], 0.6, 0.6)) * sube(0.8, 1), 0, 0.9), (_cuero(r, 0.35, 380), 0.05, 0.4), (_ruge(r, 0.8, 56, "u", 0, [(0, 0), (0.78, 1), (0.8, 0)]), 0, 0.7), (burbuja(0.8, 55, 170, 9) * sube(0.8, 1.4), 0, 0.5)))
s("Pulso", 2, "brutal")(lambda r, v: sala(r, une((_impacto(r, 0.9, 118 - 8 * v, 32, 0.22, 150), 0, 1.0), (fuego(r, 0.7, [(0, 0), (0.03, 1), (0.7, 0)]), 0, 0.4)), 0.7, 0.2))
s("Onda", 2)(lambda r, v: une((satura(aire(r, 0.8, ([(0, 90), (0.15, 190), (0.8, 70)], 0.7, 1), ([(0, 400), (0.15, 800 + 90 * v), (0.8, 300)], 0.8, 0.6)), 2) * campana(0.8, 0.15), 0, 1.0), (chispas(r, 0.7, [(0, 400), (0.7, 30)], 1500, 6500), 0, 0.35)))
s("CargaLatigo", 1, "carga")(lambda r, v: suma(0.55, (soplo(r, 0.55, [(0, 220), (0.55, 1300)], 0.55, sube(0.55, 1.2)), 0, 0.9), (roce(r, 0.55, [(0, 30), (0.55, 120)], (300, 760, 1700), 6, 0.3) * sube(0.55, 1), 0, 0.7), (garganta(r, 0.55, [(0, 52), (0.55, 78)], "r", 2.4, 0.8, 0.5, 2, 2.0) * sube(0.55, 1), 0, 0.6)))
s("Latigo", 2, "brutal")(lambda r, v: une((chasquido(r, 0.04, 900, 11000, 0.006), 0, 1.0), (_impacto(r, 0.5, 140 - 8 * v, 42, 0.12, 230), 0, 1.0), (soplo(r, 0.3, [(0, 3000), (0.3, 700)], 0.45, cae(0.3, 0.09, 0.002)), 0, 0.7), (fuego(r, 0.35, [(0, 0), (0.02, 1), (0.35, 0)]), 0, 0.3)))
s("Toque", 2)(lambda r, v: une((_impacto(r, 0.35, 135, 58, 0.07, 330 + 60 * v), 0, 1.0), (roce(r, 0.3, [(0, 90), (0.3, 30)], (700, 1600, 3100), 7, 0.3) * cae(0.3, 0.12), 0.01, 0.5)))
s("SeEntierra", 1, "brutal")(lambda r, v: une((satura(aire(r, 1.2, (75, 0.6, 1), (230, 0.7, 0.7)) * vaiven(r, 1.2, 18, 0.6) * curva([(0, 0.3), (0.2, 1), (1.2, 0)], T(1.2)), 2.4), 0, 1.0), (granos(r, 1.2, [(0, 420), (1.2, 20)], (220, 1700), (0.005, 0.025)), 0, 0.6), (_ruge(r, 0.8, 78, "o", 0.2), 0, 0.5), (_cuero(r, 0.4), 0, 0.5)))
s("Aletea", 3)(lambda r, v: _cuero(r, 0.45, 380 + 60 * v))
s("Golpea", 3, "herida")(lambda r, v: une((_impacto(r, 0.4, 150 - 9 * v, 50, 0.09, 250), 0, 1.0), (_ruge(r, 0.38, 104 + 8 * v, "a", 0.5, [(0, 0), (0.015, 1), (0.38, 0)]), 0, 0.8), (fuego(r, 0.35, [(0, 0), (0.02, 1), (0.35, 0)]), 0, 0.5)))
s("Muere", 1, "brutal")(lambda r, v: sala(r, une((_ruge(r, 2.6, 82, "a", 0.9, [(0, 0), (0.05, 1), (1.2, 0.9), (2.6, 0)]), 0, 1.0), (fuego(r, 2.0, [(0, 0), (0.1, 1), (2.0, 0)], 1.0, 1.4), 0.1, 0.5), (_cuero(r, 0.5), 1.5, 0.5), (_cuero(r, 0.5, 340), 1.9, 0.5), (_impacto(r, 1.2, 110, 28, 0.3, 130), 2.5, 1.0),
    (garganta(r, 1.0, [(0, 46), (1.0, 28)], "u", 2.7, 0.6, 0.9, 2, 1.8, [(0, 0), (0.2, 1), (1.0, 0)]), 2.9, 0.4)), 1.2, 0.26))

# ============================================================================================================
# EPSTEIN-BARR: hipnotiza con cuencos que laten y contagia con un beso.
# ============================================================================================================
s = Jefe("Jefe_EpsteinBarr")


def _cuenco(d, f, late=3.0, env=None, fr=(1, 2.71, 5.15)):
    """Un cuenco que canta: cada parcial es doble y por eso late."""
    t = T(d)
    x = sum((np.sin(2 * np.pi * np.cumsum(curva(f, t, True) * k) / SR) + np.sin(2 * np.pi * np.cumsum(curva(f, t, True) * k + late * (1 + 0.4 * i)) / SR + i)) * 0.5 ** i for i, k in enumerate(fr))
    return x * (campana(d) if env is None else curva(env, t))


def _musita(r, d, f, voc=("u", "o", "u"), env=None):
    """Su voz: casi un susurro, dos veces a la vez."""
    return sum(canto(r, d, [(0, f * k), (d * 0.5, f * k * 1.12), (d, f * k * 0.94)], [(0, voc[0]), (d * 0.5, voc[1]), (d, voc[2])], 1.0, 0.5, (4.5, 0.02), 0.25, env or [(0, 0), (d * 0.3, 1), (d, 0)]) for k in (1, 1.012, 0.5))


def _beso(r, f=520):
    """Mmm... ¡mua!"""
    return une((canto(r, 0.24, [(0, f * 0.5), (0.24, f * 0.72)], "m", 0.95, 0.1, (5, 0.01), 0.4, [(0, 0), (0.18, 1), (0.24, 0)]), 0, 0.6), (mojado(r, 0.1, [(0, 2600), (0.1, 1500)], 0.4, 110, sube(0.1, 0.8, 0.004)), 0.16, 0.7), (chasquido(r, 0.015, 1200, 7000, 0.003), 0.26, 0.9), (burbuja(0.12, f * 1.3, f * 2.9, 0.025), 0.258, 1.0),
               (canto(r, 0.26, [(0, f), (0.26, f * 0.74)], [(0, "u"), (0.08, "a"), (0.26, "a")], 0.95, 0.35, (6, 0.02), 0.5, [(0, 0), (0.02, 1), (0.26, 0)]), 0.27, 0.7))


s("Entra", 1, "fuerte")(lambda r, v: sala(r, une((_cuenco(1.9, 196, 3.0, [(0, 0), (0.05, 1), (1.9, 0)]), 0, 0.9), (_cuenco(1.6, 293.7, 4.0, [(0, 0), (0.05, 1), (1.6, 0)]), 0.35, 0.6), (_musita(r, 1.4, 262), 0.4, 0.9), (_beso(r), 1.45, 0.8)), 1.2, 0.26))
s("Murmura", 3, "reposo")(lambda r, v: une((_musita(r, 1.1, (233, 262, 208)[v]), 0, 1.0), (_cuenco(1.1, (466, 523, 415)[v], 5.0), 0, 0.3)))
s("CargaAnillo", 1, "carga")(lambda r, v: suma(0.5, (_cuenco(0.5, [(0, 262), (0.5, 440)], 14, [(0, 0), (0.48, 1), (0.5, 0)]), 0, 0.9), (aire(r, 0.5, ([(0, 700), (0.5, 2800)], 0.4, 1)) * sube(0.5, 1.2), 0, 0.5)))
s("Anillo", 3)(lambda r, v: une((_cuenco(0.8, (523, 587, 466)[v], 7, [(0, 0), (0.008, 1), (0.8, 0)]), 0, 1.0), (soplo(r, 0.6, [(0, 1100), (0.6, 2900)], 0.5, campana(0.6, 0.2)), 0, 0.6), (burbuja(0.2, 260, 620, 0.06), 0, 0.5)))
s("Perla_Choca", 4)(lambda r, v: une((modal(r, 0.2, (1175, 1397, 1047, 1568)[v], VIDRIO[:3], 0.045, 0.6, 0.01), 0, 1.0), (chof(r, 0.14, 1400, 260), 0, 0.4)))
s("Apunta", 1, "carga")(lambda r, v: suma(1.0, (canto(r, 1.0, [(0, 294), (1.0, 587)], [(0, "u"), (1.0, "o")], 1.0, 0.2, (6.5, 0.045), 0.3, [(0, 0), (0.98, 1), (1.0, 0)]), 0, 0.9), (_cuenco(1.0, [(0, 147), (1.0, 294)], 9, [(0, 0), (0.98, 1), (1.0, 0)]), 0, 0.8), (_musita(r, 1.0, 233, ("m", "m", "u"), [(0, 0), (0.98, 1), (1.0, 0)]), 0, 0.5)))
s("Infecta", 2, "fuerte")(lambda r, v: une((chasquido(r, 0.015, 1200, 7000, 0.003), 0, 0.9), (burbuja(0.12, 680 + 60 * v, 1500, 0.025), 0, 1.0), (canto(r, 0.32, [(0, 520 + 50 * v), (0.32, 385)], [(0, "u"), (0.08, "a"), (0.32, "a")], 0.95, 0.35, (6, 0.02), 0.5, [(0, 0), (0.02, 1), (0.32, 0)]), 0.012, 0.8), (_cuenco(1.1, 311 + 20 * v, 6, [(0, 0), (0.01, 1), (1.1, 0)], (1, 1.414, 2.71)), 0, 0.6)))
s("Queja", 2)(lambda r, v: une((canto(r, 0.6, [(0, 700 + 60 * v), (0.08, 880 + 60 * v), (0.6, 420)], [(0, "a"), (0.6, "u")], 0.95, 0.4, (9, 0.04), 0.7, [(0, 0), (0.02, 1), (0.6, 0)]), 0, 1.0), (_cuenco(0.6, [(0, 587), (0.6, 494)], 23, [(0, 1), (0.6, 0)]), 0, 0.4)))
s("Enfurece", 1, "brutal")(lambda r, v: sala(r, une((canto(r, 1.3, [(0, 520), (0.2, 1040), (0.9, 980), (1.3, 500)], [(0, "u"), (0.25, "a"), (1.3, "o")], 0.95, 0.5, (8, 0.05), 0.9, [(0, 0), (0.06, 1), (0.9, 0.9), (1.3, 0)]), 0, 0.9), (garganta(r, 1.2, [(0, 105), (0.25, 170), (1.2, 88)], [(0, "u"), (0.3, "a"), (1.2, "o")], 1.4, 0.7, 0.4, 2, 2.4, [(0, 0), (0.08, 1), (1.2, 0)]), 0, 0.8), (_cuenco(1.6, 185, 17, [(0, 0), (0.02, 1), (1.6, 0)], (1, 1.414, 2.71)), 0, 0.8)), 1.0, 0.24))
s("Muere", 1, "brutal")(lambda r, v: sala(r, une((canto(r, 1.8, [(0, 880), (0.2, 1100), (1.8, 175)], [(0, "a"), (0.8, "o"), (1.8, "u")], 0.95, 0.4, (6, 0.05), 0.7, [(0, 0), (0.03, 1), (1.1, 0.7), (1.8, 0)]), 0, 1.0), (_cuenco(2.2, [(0, 392), (2.2, 98)], 11, [(0, 0), (0.02, 1), (2.2, 0)]), 0, 0.7), *[(modal(r, 0.5, r.uniform(900, 2300), VIDRIO[:3], 0.08), 0.8 + 0.12 * i, 0.4) for i in range(8)], (chof(r, 0.6, 520, 95), 1.7, 0.9)), 1.2, 0.28))

# ============================================================================================================
# EL CÁLCULO: un cristal de roca del tamaño de una casa. Piedra que cruje por dentro y agujas que suenan a vidrio.
# ============================================================================================================
s = Jefe("Jefe_Calculo")


def _mineral(r, d, f, tau=0.1, vidrio=0.5):
    return une((modal(r, d, f, PIEDRA, tau, 0.9, 0.04), 0, 1.0), (modal(r, d, f * 5.3, VIDRIO[:3], tau * 0.9, 0.7, 0.03), 0, vidrio * 0.6), (chasquido(r, 0.015, 1500, 11000, 0.003), 0, 0.6))


def _derrumbe(r, d, f=(500, 3400), dens=520):
    return granos(r, d, [(0, dens), (d * 0.4, dens * 0.3), (d, 4)], f, (0.004, 0.02)) + 0.35 * granos(r, d, [(0, dens * 0.4), (d, 3)], (2500, 8000), (0.01, 0.04), modos=VIDRIO[:3])


s("Entra", 1, "brutal")(lambda r, v: sala(r, une((roce(r, 1.0, [(0, 12), (1.0, 40)], (110, 240, 520, 980), 6, 0.35) * campana(1.0, 0.8), 0, 0.7), (golpe(1.0, 100, 28, 0.26, 0.04, 2.6), 0.95, 1.0), (_mineral(r, 0.9, 120, 0.2), 0.95, 0.8), (_derrumbe(r, 1.2), 0.97, 0.6)), 0.9, 0.24))
s("Cruje", 3, "reposo")(lambda r, v: une((roce(r, 0.7, [(0, 16 + 4 * v), (0.4, 34 + 5 * v), (0.7, 12)], (190, 430, 900, 1700), 6, 0.45) * campana(0.7, 0.4), 0, 1.0), (modal(r, 0.5, 1400 + 200 * v, VIDRIO[:3], 0.1, 0.6), 0.3, 0.3)))
s("CargaSalto", 1, "carga")(lambda r, v: suma(0.5, (roce(r, 0.5, [(0, 20), (0.5, 90)], (130, 300, 640, 1200), 6, 0.3) * sube(0.5, 0.9), 0, 1.0), (_derrumbe(r, 0.5, (300, 2000), 260)[::-1] * sube(0.5, 1), 0, 0.5), (aire(r, 0.5, ([(0, 50), (0.5, 110)], 0.6, 1)) * sube(0.5, 1), 0, 0.6)))
s("Salta", 2, "fuerte")(lambda r, v: une((_mineral(r, 0.4, 210 + 30 * v, 0.07), 0, 0.8), (soplo(r, 0.6, [(0, 160), (0.25, 620), (0.6, 220)], 0.8, campana(0.6, 0.3)), 0, 0.8), (golpe(0.3, 130, 60, 0.07), 0, 0.7), (_derrumbe(r, 0.4), 0.02, 0.4)))
s("Azota", 3, "brutal")(lambda r, v: sala(r, une((golpe(1.0, 104 - 6 * v, 28, 0.24, 0.035, 2.8), 0, 1.0), (_mineral(r, 0.8, 128 + 14 * v, 0.17, 0.6), 0, 0.9), (_derrumbe(r, 1.0), 0.03, 0.7)), 0.7, 0.22))
s("Voltea", 2, "fuerte")(lambda r, v: une(*[(_mineral(r, 0.25, r.uniform(180, 320), 0.05), 0.11 * i, 0.9 - 0.15 * i) for i in range(4)], (_derrumbe(r, 0.7, dens=340), 0, 0.6), (satura(aire(r, 0.6, (90, 0.6, 1)), 2) * campana(0.6, 0.3), 0, 0.7)))
s("Bala_Rebota", 4)(lambda r, v: une((modal(r, 0.35, (1650, 1950, 1400, 2250)[v], BARRA[:3], 0.05, 0.6, 0.02, 0.4), 0, 0.9), (chasquido(r, 0.01, 2500, 13000, 0.0015), 0, 0.9), (canto(r, 0.3, [(0, 2600 + 250 * v), (0.3, 1300)], "i", 0.5, 0.0, (5, 0), 0.0, [(0, 0), (0.01, 1), (0.3, 0)]), 0.005, 0.3)))
s("Grieta", 2, "brutal")(lambda r, v: sala(r, une((chasquido(r, 0.04, 700, 12000, 0.005), 0, 1.0), *[(_mineral(r, 0.3, r.uniform(260, 700), 0.04), 0.03 * i + r.uniform(0, 0.02), 0.8 - 0.08 * i) for i in range(7)], (golpe(0.5, 125, 42, 0.12), 0, 0.8), (_derrumbe(r, 0.9), 0.12, 0.7), (modal(r, 0.9, 1480 - 150 * v, VIDRIO[:4], 0.2, 0.7), 0.02, 0.4)), 0.5, 0.18))
s("Piedritas", 2)(lambda r, v: une((_derrumbe(r, 0.8, (900 + 150 * v, 4200), 300), 0, 1.0),))
s("Piedrita_Golpea", 2)(lambda r, v: une((_mineral(r, 0.2, 620 + 90 * v, 0.035), 0, 1.0), (golpe(0.2, 180, 80, 0.045), 0, 0.7)))
s("Golpea", 2, "herida")(lambda r, v: une((golpe(0.4, 145, 46, 0.1), 0, 1.0), (_mineral(r, 0.4, 240 + 30 * v, 0.08), 0, 0.9), (chof(r, 0.22, 700, 120), 0, 0.4)))
s("Muere", 1, "brutal")(lambda r, v: sala(r, une(*[(_mineral(r, 0.5, r.uniform(150, 520), 0.08), t0, g) for t0, g in ((0, 1.0), (0.18, 0.7), (0.42, 0.8), (0.6, 0.6), (0.72, 0.8), (0.9, 0.7))], (roce(r, 1.0, [(0, 60), (1.0, 14)], (120, 270, 600, 1300), 6, 0.4) * campana(1.0, 0.3), 0, 0.6), (golpe(1.1, 100, 26, 0.3, 0.04, 2.8), 1.0, 1.0), (_derrumbe(r, 2.0, (350, 3600), 800), 1.0, 1.0), (modal(r, 1.6, 1175, VIDRIO, 0.4, 0.75), 1.02, 0.5)), 1.0, 0.24))

# ============================================================================================================
# LA COLONIA DE PROTEUS: un muro de baba que se mueve en oleadas y fabrica cristales (estruvita).
# ============================================================================================================
s = Jefe("Jefe_ProteusColonia")


def _oleada(r, d, f=420, olas=3, env=None):
    """La colonia avanza en oleadas, como un enjambre mojado."""
    t = T(d)
    x = mojado(r, d, [(0, f), (d * 0.5, f * 1.7), (d, f)], 0.8, 38, np.ones(N(d))) + 0.6 * pico(burbujas(r, d, 70, (170, 1100), 0.35, (0.008, 0.04)))
    x = x * (0.35 + 0.65 * np.abs(np.sin(np.pi * olas * t / d)))
    return x if env is None else x * curva(env, t)


def _aguja(r, d, f, tau=0.08):
    """Un cristal de estruvita: vidrio opaco, con algo de tiza."""
    return une((modal(r, d, f, VIDRIO[:4], tau, 0.7, 0.03), 0, 1.0), (granos(r, min(d, 0.15), [(0, 500), (0.15, 20)], (1500, 5000), (0.002, 0.008)), 0, 0.4), (chasquido(r, 0.01, 2000, 12000, 0.002), 0, 0.5))


def _coro_baba(r, d, f, env=None):
    """Miles de voces mojadas a la vez."""
    x = garganta(r, d, [(0, f * 0.8), (d * 0.3, f * 1.3), (d, f * 0.7)], [(0, "u"), (d * 0.3, "o"), (d, "u")], 1.9, 0.6, 0.4, 4, 2.0, env or [(0, 0), (d * 0.12, 1), (d * 0.6, 0.8), (d, 0)])
    return x * vaiven(r, d, 18, 0.6)


s("Entra", 1, "brutal")(lambda r, v: sala(r, une((_oleada(r, 1.5, 380, 3, [(0, 0), (1.1, 1), (1.5, 0)]), 0, 0.9), (_coro_baba(r, 1.4, 74), 0.5, 1.0), *[(_aguja(r, 0.5, r.uniform(900, 1900), 0.12), 1.0 + 0.09 * i, 0.4) for i in range(5)]), 0.7, 0.2))
s("Enfurece", 1, "brutal")(lambda r, v: sala(r, une((_coro_baba(r, 1.3, 104), 0, 1.0), (_oleada(r, 1.2, 700, 6), 0, 0.8), (_aguja(r, 0.8, 1175, 0.2), 0, 0.5)), 0.6, 0.18))
s("Burbujea", 3, "reposo")(lambda r, v: une((_oleada(r, 1.0, 380 + 60 * v, 2, [(0, 0), (0.3, 1), (1.0, 0)]), 0, 1.0), (burbujas(r, 0.9, 12, (110, 420), 0.4, (0.03, 0.08)), 0.05, 0.7)))
s("Regenera", 1, "bucle")(lambda r, v: bucle(suma(2.5, (_oleada(r, 2.5, 520, 5, None) * 1.0, 0, 1.0), (granos(r, 2.5, 26, (1400, 3800), (0.01, 0.05), modos=VIDRIO[:2]), 0, 0.3)), 0.5))
s("CargaCristales", 1, "carga")(lambda r, v: suma(0.5, (hielo(r, 0.5, [(0, 20), (0.5, 520)], (1300, 4600), (0.01, 0.05)) * sube(0.5, 0.9), 0, 0.9), (roce(r, 0.5, [(0, 40), (0.5, 210)], (900, 1900, 3300), 9, 0.2) * sube(0.5, 1), 0, 0.6), (_oleada(r, 0.5, 700, 1) * sube(0.5, 0.8), 0, 0.6)))
s("Cristales", 3)(lambda r, v: une(*[(_aguja(r, 0.3, r.uniform(1200, 2500), 0.05), 0.035 * i, 0.8) for i in range(4)], (soplo(r, 0.3, [(0, 900), (0.3, 2500 + 200 * v)], 0.45, campana(0.3, 0.25)), 0, 0.7), (chof(r, 0.22, 850, 150), 0, 0.6)))
s("Cristal_Choca", 4)(lambda r, v: _aguja(r, 0.3, (1760, 2093, 1480, 2349)[v], 0.05))
s("Cristal_Cae", 2)(lambda r, v: une((_aguja(r, 0.4, 1320 + 150 * v, 0.1), 0, 0.8), (soplo(r, 0.5, [(0, 2600), (0.5, 900)], 0.4, sube(0.5, 0.8, 0.05)), 0, 0.7)))
s("Cristal_Rompe", 3, "fuerte")(lambda r, v: une((_aguja(r, 0.4, 1100 + 140 * v, 0.09), 0, 1.0), (hielo(r, 0.6, [(0, 800), (0.25, 160), (0.6, 5)], (1500, 6000), (0.008, 0.04)), 0.005, 0.9), (golpe(0.25, 165, 66, 0.05), 0, 0.6)))
s("Suelta", 2)(lambda r, v: une((chof(r, 0.35, 620 + 90 * v, 115), 0, 1.0), (burbuja(0.3, 150, 380, 0.1), 0.03, 0.6), (_oleada(r, 0.4, 700, 1, [(0, 1), (0.4, 0)]), 0.05, 0.5)))
s("Golpea", 2, "herida")(lambda r, v: une((_aguja(r, 0.4, 990 + 130 * v, 0.09), 0, 1.0), (_oleada(r, 0.4, 900, 2, [(0, 1), (0.4, 0)]), 0, 0.9), (chof(r, 0.25, 700, 130), 0, 0.5), (golpe(0.2, 150, 75, 0.05), 0, 0.5)))
s("Muere", 1, "brutal")(lambda r, v: sala(r, une((_coro_baba(r, 1.5, 112, [(0, 0), (0.04, 1), (1.0, 0.8), (1.5, 0)]), 0, 1.0), *[(_aguja(r, 0.5, r.uniform(700, 2200), 0.09), 0.35 + 0.12 * i, 0.6) for i in range(9)], (hielo(r, 1.4, [(0, 700), (0.4, 220), (1.4, 5)], (1300, 6000), (0.01, 0.06)), 1.35, 0.8), (chof(r, 0.9, 420, 80), 1.4, 1.0), (_oleada(r, 1.3, 380, 2, [(0, 1), (1.3, 0)]), 1.45, 0.6)), 0.8, 0.22))

# ============================================================================================================
# EL ATEROMA: grasa espesa con cal encima. Hierve despacio, escupe con cada latido y truena como costra.
# ============================================================================================================
s = Jefe("Jefe_Ateroma")


def _manteca(r, d, f=(70, 300), dens=9, env=None):
    """Grasa que hierve: burbujas enormes y lentas que se tardan en romper."""
    x = burbujas(r, d, dens, f, 0.55, (0.05, 0.14)) + 0.45 * pico(mojado(r, d, 300, 0.8, 16, np.ones(N(d))))
    return x if env is None else x * curva(env, T(d))


def _costra(r, d=0.4, f=300, g=1.0):
    return une((modal(r, d, f, PIEDRA, 0.05, 0.85, 0.05), 0, g), (granos(r, d, [(0, 420), (d * 0.5, 50), (d, 0)], (700, 3300), (0.003, 0.014)), 0, 0.7), (chasquido(r, 0.015, 900, 8000, 0.003), 0, 0.6))


def _gordo(r, d, f, voc=("o", "u"), env=None):
    """Una voz con la garganta llena de grasa."""
    x = garganta(r, d, [(0, f * 0.85), (d * 0.3, f * 1.25), (d, f * 0.7)], [(0, "u"), (d * 0.3, voc[0]), (d, voc[1])], 2.4, 0.45, 0.25, 2, 2.0, env or [(0, 0), (d * 0.12, 1), (d * 0.6, 0.8), (d, 0)])
    return grave(x, 1300, 1) * vaiven(r, d, 10, 0.5)


s("Entra", 1, "brutal")(lambda r, v: sala(r, une((_manteca(r, 1.6, env=[(0, 0.2), (1.2, 1), (1.6, 0)]), 0, 0.8), (_gordo(r, 1.4, 58), 0.4, 1.0), (_costra(r, 0.6, 210), 0.95, 0.7), (golpe(0.6, 110, 38, 0.16), 0.95, 0.8)), 0.7, 0.2))
s("Burbujea", 3, "reposo")(lambda r, v: _manteca(r, 1.0, (75 + 10 * v, 320), 10, [(0, 0), (0.2, 1), (0.8, 0.8), (1.0, 0)]))
s("CargaGrasa", 1, "carga")(lambda r, v: suma(0.6, (burbuja(0.6, 60, 165, 9) * sube(0.6, 1), 0, 0.9), (_manteca(r, 0.6, (100, 420), 24) * sube(0.6, 0.8), 0, 0.9), (mojado(r, 0.6, [(0, 220), (0.6, 750)], 0.7, 22, sube(0.6, 1)), 0, 0.7)))
s("Escupe", 3)(lambda r, v: une((chof(r, 0.45, 440 + 50 * v, 88), 0, 1.0), (burbuja(0.35, 95 + 10 * v, 290, 0.12), 0, 0.8), (golpe(0.35, 140, 50, 0.09), 0, 0.7)))
s("Grasa_Cae", 4)(lambda r, v: une((chof(r, 0.36, (460, 520, 400, 580)[v], 95), 0, 1.0), (burbuja(0.25, 130, 260, 0.08), 0.07, 0.5)))
s("Espumosas", 2)(lambda r, v: une((burbujas(r, 0.8, [(0, 60), (0.4, 260), (0.8, 20)], (500, 2600), 0.4, (0.004, 0.014)), 0, 1.0), (_manteca(r, 0.8, (120, 420), 14), 0, 0.6), (chof(r, 0.3, 600 + 80 * v, 110), 0, 0.5)))
s("Coagulo", 2)(lambda r, v: une((mojado(r, 0.25, [(0, 900), (0.25, 280)], 0.7, 35, campana(0.25, 0.3)), 0, 0.8), (roce(r, 0.3, [(0, 100), (0.3, 24)], (240, 560, 1050), 6, 0.3) * campana(0.3, 0.4), 0, 0.7), (golpe(0.4, 125, 48 + 6 * v, 0.1), 0.14, 1.0), (chof(r, 0.35, 460, 95), 0.14, 0.7)))
s("Queja", 2)(lambda r, v: une((_gordo(r, 0.8, 76 + 8 * v, ("a", "u")), 0, 1.0), (_costra(r, 0.35, 340), 0, 0.5)))
s("Rompe", 1, "brutal")(lambda r, v: sala(r, une((_costra(r, 0.7, 190, 1.0), 0, 1.0), (_costra(r, 0.5, 280), 0.09, 0.8), (golpe(0.6, 125, 38, 0.15), 0, 0.9), (chof(r, 0.7, 420, 85), 0.12, 0.9), (_gordo(r, 1.1, 92, ("a", "o")), 0.12, 0.8), (_manteca(r, 0.9, env=[(0, 1), (0.9, 0)]), 0.2, 0.5)), 0.6, 0.18))
s("Muere", 1, "brutal")(lambda r, v: sala(r, une((_gordo(r, 1.7, 84, ("a", "u"), [(0, 0), (0.05, 1), (1.1, 0.8), (1.7, 0)]), 0, 1.0), *[(_costra(r, 0.4, r.uniform(180, 420)), 0.3 + 0.2 * i, 0.7) for i in range(5)], (chof(r, 1.0, 360, 72), 1.55, 1.0), (golpe(0.8, 105, 32, 0.2), 1.55, 0.8), (_manteca(r, 1.4, (60, 260), 12, [(0, 1), (1.4, 0)]), 1.6, 0.6)), 0.8, 0.2))

# ============================================================================================================
# PLASMODIUM: el paludismo. Un zumbido de mosquito, la fiebre que sube y glóbulos que revientan.
# ============================================================================================================
s = Jefe("Jefe_Plasmodium")


def _mosquito(r, d, f, env=None, cerca=0.02):
    """Las alas del mosquito: un hilo agudo que nunca se queda en su lugar."""
    t = T(d)
    g = curva(f, t, True) * vaiven(r, d, 7, 0.05) * (1 + cerca * np.sin(2 * np.pi * 11 * t))
    ph = np.cumsum(g) / SR
    x = np.tanh(1.8 * np.sin(2 * np.pi * ph)) + 0.5 * np.sin(4 * np.pi * ph + 1) + 0.35 * np.sin(6 * np.pi * ph) + 0.2 * np.sin(10 * np.pi * ph)
    x = x * (0.8 + 0.2 * np.sin(2 * np.pi * 27 * t)) * vaiven(r, d, 5, 0.35)
    return x * (campana(d, 0.45) if env is None else curva(env, t))


def _globulo(r, f=520, d=0.22):
    """Un glóbulo rojo que revienta: membrana tensa y líquido."""
    return une((chasquido(r, 0.012, 700, 8000, 0.0025), 0, 0.7), (burbuja(d, f * 0.7, f * 1.9, d * 0.2), 0, 0.9), (chof(r, d, f * 2, f * 0.35), 0.003, 0.8))


def _fiebre(r, d, env):
    """El calor: aire que tiembla y notas pegadas que suben."""
    t = T(d)
    y = sum(np.sin(2 * np.pi * np.cumsum(curva([(0, f), (d, f * 1.7)], t, True) * (1 + 0.01 * np.sin(2 * np.pi * (5 + i) * t))) / SR) for i, f in enumerate((233, 247, 349, 370)))
    return suma(d, (y * curva(env, t), 0, 0.8), (aire(r, d, ([(0, 700), (d, 3000)], 0.6, 1)) * vaiven(r, d, 15, 0.5) * curva(env, t), 0, 0.7))


s("Entra", 1, "fuerte")(lambda r, v: sala(r, une((_mosquito(r, 1.6, [(0, 780), (0.8, 560), (1.2, 640), (1.6, 520)], [(0, 0), (0.8, 1), (1.6, 0)]), 0, 0.9), (_globulo(r, 420, 0.35), 1.15, 0.8), (garganta(r, 1.0, [(0, 95), (0.25, 150), (1.0, 82)], [(0, "i"), (0.3, "e"), (1.0, "u")], 1.3, 0.7, 0.6, 2, 2.4, [(0, 0), (0.1, 1), (1.0, 0)]), 1.1, 1.0)), 0.7, 0.2))
s("Zumba", 4, "reposo")(lambda r, v: _mosquito(r, 1.0 + 0.1 * v, [(0, (560, 610, 520, 660)[v]), (0.4, (640, 540, 600, 580)[v]), (1.0, (540, 600, 500, 620)[v])]))
s("Grieta", 3)(lambda r, v: une((granos(r, 0.2, [(0, 600), (0.2, 30)], (900, 3600), (0.002, 0.009), modos=MADERA), 0, 0.8), (chof(r, 0.28, 760 + 90 * v, 130), 0, 0.9), (modal(r, 0.2, 430 + 50 * v, PARCHE, 0.04, 0.7, 0.04, 0.4), 0, 0.6)))
s("Globulo", 4)(lambda r, v: _globulo(r, (520, 600, 460, 680)[v]))
s("CargaFiebre", 1, "carga")(lambda r, v: suma(1.4, (_fiebre(r, 1.4, [(0, 0.05), (1.38, 1), (1.4, 0)]), 0, 1.0), (burbujas(r, 1.4, [(0, 6), (1.4, 120)], (260, 1500)) * sube(1.4, 0.9), 0, 0.6), *[(golpe(0.18, 110, 60, 0.05), t0, 0.35 + 0.35 * t0) for t0 in (0.1, 0.42, 0.7, 0.93, 1.11, 1.25)]))
s("Revienta", 1, "brutal")(lambda r, v: sala(r, une((golpe(0.6, 150, 42, 0.13), 0, 0.9), (chof(r, 0.6, 560, 95), 0, 1.0), *[(_globulo(r, r.uniform(380, 760)), 0.03 + 0.045 * i, 0.6) for i in range(9)], (_fiebre(r, 0.7, [(0, 1), (0.7, 0)]), 0, 0.5)), 0.5, 0.16))
s("Merozoitos", 2)(lambda r, v: une(*[(burbuja(0.12, r.uniform(420, 700), r.uniform(900, 1400), 0.03), 0.045 * i, 0.8) for i in range(8)], (_mosquito(r, 0.7, [(0, 900 + 80 * v), (0.7, 640)], [(0, 0), (0.05, 1), (0.7, 0)]), 0, 0.5)))
s("SeEsconde", 2)(lambda r, v: une((mojado(r, 0.45, [(0, 1500), (0.45, 420)], 0.6, 45, campana(0.45, 0.4)), 0, 0.9), (burbuja(0.4, 480 + 50 * v, 150, 0.16), 0, 0.8), (modal(r, 0.25, 210, PARCHE, 0.05), 0.33, 0.6)))
s("CargaEsporas", 1, "carga")(lambda r, v: suma(0.6, (_mosquito(r, 0.6, [(0, 480), (0.6, 980)], [(0, 0), (0.58, 1), (0.6, 0)]), 0, 1.0), (burbujas(r, 0.6, [(0, 12), (0.6, 110)], (300, 1500)) * sube(0.6, 0.8), 0, 0.6)))
s("Esporas", 3)(lambda r, v: une(*[(soplo(r, 0.14, [(0, 2600), (0.14, 1100)], 0.4, cae(0.14, 0.04, 0.003)), 0.04 * i, 0.7) for i in range(3)], (_mosquito(r, 0.3, [(0, 1050 + 90 * v), (0.3, 620)], [(0, 0), (0.01, 1), (0.3, 0)]), 0, 0.7), (chof(r, 0.2, 1000, 180), 0, 0.5)))
s("Espora_Choca", 3)(lambda r, v: une((modal(r, 0.12, 1500 + 220 * v, MADERA, 0.016), 0, 0.9), (_mosquito(r, 0.14, [(0, 1250 + 120 * v), (0.14, 700)], [(0, 1), (0.14, 0)]), 0, 0.8), (chof(r, 0.12, 1600, 320), 0, 0.4)))
s("Muere", 1, "brutal")(lambda r, v: sala(r, une((garganta(r, 1.2, [(0, 130), (0.15, 190), (1.2, 60)], [(0, "e"), (0.3, "a"), (1.2, "u")], 1.4, 0.8, 0.6, 2, 2.4, [(0, 0), (0.04, 1), (0.8, 0.7), (1.2, 0)]), 0, 0.9), (_mosquito(r, 2.0, [(0, 820), (0.6, 900), (2.0, 170)], [(0, 1), (1.2, 0.8), (2.0, 0)], 0.06), 0, 0.7), *[(_globulo(r, r.uniform(300, 720), 0.28), 0.5 + 0.11 * i, 0.7) for i in range(9)], (chof(r, 0.7, 480, 85), 1.55, 1.0), (_fiebre(r, 1.0, [(0, 0.7), (1.0, 0)])[::1], 1.5, 0.3)), 0.8, 0.2))

# ============================================================================================================
# EL GRAN TROMBO: un tapón amarrado con sogas de fibrina. Cruje como barco, empuja como martillo y late con el corazón.
# ============================================================================================================
s = Jefe("Jefe_GranTrombo")


def _soga(r, d, de, a, env=None, f=210):
    """Fibrina bajo tensión: una soga de barco."""
    return roce(r, d, [(0, de), (d, a)], (f, f * 2.3, f * 4.4, f * 7), 7, 0.35, env if env is not None else [(0, 0), (d * 0.3, 1), (d * 0.8, 0.8), (d, 0)])


def _tanido(r, d, f):
    """La soga que se suelta de golpe."""
    return une((modal(r, d, f, (1, 2.01, 3.03, 4.08, 5.2), d * 0.28, 0.75, 0.01, 0.5), 0, 1.0), (chasquido(r, 0.015, 900, 9000, 0.003), 0, 0.6))


def _corazon(f=52, fuerte=1.0, junto=0.22):
    return une((golpe(0.3, f * 1.9, f, 0.07, 0.022), 0, fuerte), (golpe(0.25, f * 2.3, f * 1.3, 0.05, 0.02), junto, 0.7 * fuerte))


def _masa(r, d, f, voc=("o", "u"), env=None):
    """Su voz: tan grave que se oyen los pulsos uno por uno, con las sogas que rechinan encima."""
    e = env or [(0, 0), (d * 0.1, 1), (d * 0.6, 0.85), (d, 0)]
    x = garganta(r, d, [(0, f * 0.45), (d * 0.25, f * 0.72), (d, f * 0.36)], [(0, "u"), (d * 0.3, voc[0]), (d, voc[1])], 2.7, 0.45, 0.3, 2, 2.8, e)
    return suma(d, (x, 0, 1.0), (_soga(r, d, 46, 120, e, 260), 0, 0.55), (_soga(r, d, 30, 74, e, 390), 0, 0.4))


s("Entra", 1, "brutal")(lambda r, v: sala(r, une((_corazon(46), 0, 0.8), (_corazon(48), 0.6, 0.9), (_soga(r, 1.4, 14, 46), 0.3, 0.7), (_masa(r, 1.8, 54), 0.9, 1.0), (golpe(1.0, 100, 28, 0.26, 0.04), 0.9, 0.9)), 1.0, 0.24))
s("Cruje", 3, "reposo")(lambda r, v: une((_soga(r, 0.95, 16 + 4 * v, 40 + 6 * v, None, 190 + 25 * v), 0, 1.0), (mojado(r, 0.8, 300, 0.7, 20), 0.05, 0.4)))
s("Cerca", 1, "brutal")(lambda r, v: sala(r, une((_corazon(56), 0, 0.9), (_corazon(56), 0.42, 1.0), (_masa(r, 1.2, 70, ("a", "o")), 0.5, 1.0), (_soga(r, 0.9, 30, 100), 0.1, 0.6)), 0.7, 0.2))
s("Enfurece", 1, "brutal")(lambda r, v: sala(r, une((_masa(r, 1.6, 78, ("a", "o")), 0, 1.0), *[(_tanido(r, 0.6, f), 0.12 + 0.13 * i, 0.6) for i, f in enumerate((147, 131, 110))], (golpe(0.8, 115, 34, 0.2), 0, 0.8)), 0.9, 0.22))
s("Taquicardia", 1, "brutal")(lambda r, v: une(*[(_corazon(58 + 2 * i, 0.7 + 0.05 * i, 0.13), t0, 0.6 + 0.07 * i) for i, t0 in enumerate((0, 0.42, 0.78, 1.09, 1.36, 1.60))], (_soga(r, 1.8, 20, 120, [(0, 0.1), (1.7, 1), (1.8, 0)]), 0, 0.5)))
s("CargaEmbolos", 1, "carga")(lambda r, v: suma(0.5, (satura(aire(r, 0.5, ([(0, 90), (0.5, 210)], 0.6, 1)), 2) * sube(0.5, 1), 0, 0.9), (_soga(r, 0.5, 28, 110, [(0, 0.1), (0.49, 1), (0.5, 0)]), 0, 0.8), (burbuja(0.5, 60, 140, 9) * sube(0.5, 1), 0, 0.6)))
s("Embolos", 3, "fuerte")(lambda r, v: une((golpe(0.5, 140 - 8 * v, 40, 0.12), 0, 1.0), (chof(r, 0.45, 420 + 40 * v, 88), 0, 0.9), (soplo(r, 0.45, [(0, 900), (0.45, 250)], 0.8, cae(0.45, 0.12, 0.004)), 0, 0.6)))
s("CargaRed", 1, "carga")(lambda r, v: suma(0.9, (_soga(r, 0.9, 18, 150, [(0, 0.1), (0.88, 1), (0.9, 0)]), 0, 1.0), (_soga(r, 0.9, 24, 200, [(0, 0.1), (0.88, 1), (0.9, 0)], 330), 0, 0.7), (aire(r, 0.9, ([(0, 200), (0.9, 900)], 0.6, 1)) * sube(0.9, 1.3), 0, 0.5)))
s("Red", 2, "brutal")(lambda r, v: une(*[(_tanido(r, 0.7, f * (1 + 0.06 * v)), 0.03 * i, 0.8) for i, f in enumerate((110, 147, 165, 220))], (soplo(r, 0.6, [(0, 400), (0.15, 1500), (0.6, 400)], 0.7, campana(0.6, 0.22)), 0, 0.9), (golpe(0.4, 130, 46, 0.1), 0, 0.7)))
s("Embolia", 1, "brutal")(lambda r, v: sala(r, une((_corazon(44, 1.0, 0.3), 0, 0.7), (_masa(r, 1.8, 48, ("o", "u")), 0.25, 1.0), (_fiebre(r, 1.6, [(0, 0), (0.4, 1), (1.6, 0)]), 0.2, 0.3), (golpe(1.0, 95, 26, 0.28, 0.05), 0.25, 1.0), (chof(r, 0.8, 330, 75), 0.27, 0.6)), 0.9, 0.22))
s("Muere", 1, "brutal")(lambda r, v: sala(r, une((_masa(r, 2.2, 74, ("a", "u"), [(0, 0), (0.05, 1), (1.4, 0.8), (2.2, 0)]), 0, 1.0), *[(_tanido(r, 0.7, r.uniform(98, 260)), 0.25 + 0.2 * i, 0.6) for i in range(7)], (_corazon(50, 0.9, 0.24), 0.5, 0.5), (chof(r, 1.0, 340, 70), 1.9, 1.0), (golpe(1.1, 98, 26, 0.3, 0.05), 1.9, 0.9), (soplo(r, 1.6, [(0, 1500), (1.6, 300)], 0.9, cae(1.6, 0.5, 0.02)), 1.95, 0.6)), 1.1, 0.24))
