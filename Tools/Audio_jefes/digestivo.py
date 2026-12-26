"""Sonidos de los jefes y minijefes del Sistema Digestivo."""
from taller import *

# ============================================================================================================
# SARRO: una costra de piedra sobre los dientes. Todo en él es piedra, esmalte y muelas que rechinan.
# ============================================================================================================
s = Jefe("Jefe_Sarro")


def _roca(r, d, f, tau=0.07, peso=1.0, grava=0.4):
    return suma(d, (modal(r, d, f, PIEDRA, tau, 0.88, 0.05), 0, 0.8), (golpe(d, f * 0.75, f * 0.27, tau * 1.8, 0.015), 0, peso),
                (chasquido(r, 0.015, 1500, 9000), 0, 0.5),
                (granos(r, d, [(0, 260), (d * 0.6, 25), (d, 0)], (900, 4200), (0.003, 0.014)), 0.02, grava))


def _rechina(r, d, f=480):
    q = [(0, f), (d * 0.3, f * r.uniform(1.1, 1.35)), (d * 0.7, f * r.uniform(0.85, 1.05)), (d, f * 0.8)]
    return suma(d, (roce(r, d, q, (1750, 2600, 3500), 11, 0.07) * campana(d, 0.4, 0.6), 0, 0.7),
                (roce(r, d, [(0, 40), (d, 27)], (240, 520, 900), 6, 0.3) * campana(d, 0.4, 0.5), 0, 0.9))


def _voz_sarro(r, d, f=58, abre="o"):
    return garganta(r, d, [(0, f * 0.8), (d * 0.3, f * 1.3), (d, f * 0.7)], [(0, "u"), (d * 0.35, abre), (d, "u")], 2.3, 0.7, 0.3, 2, 2.6,
                    [(0, 0), (d * 0.12, 1), (d * 0.6, 0.8), (d, 0)])


s("Entra", 1, "fuerte")(lambda r, v: sala(r, une(
    (roce(r, 1.1, [(0, 14), (1.1, 34)], (150, 310, 640, 1100), 6, 0.35) * campana(1.1, 0.7), 0, 0.7), (_voz_sarro(r, 1.0), 0.15, 0.6),
    (_roca(r, 0.7, 170, 0.12, 1.2), 1.0, 1.0), (_roca(r, 0.6, 130, 0.12, 1.2), 1.2, 0.9)), 0.7, 0.22))
s("Rechina", 3, "reposo")(lambda r, v: _rechina(r, 0.75 + 0.12 * v, (430, 520, 380)[v]))
s("CargaPisoton", 1, "carga")(lambda r, v: suma(0.9,
    (roce(r, 0.9, [(0, 15), (0.9, 62)], (140, 260, 480, 900), 6, 0.3) * sube(0.9, 1.4), 0, 0.9),
    (aire(r, 0.9, ([(0, 60), (0.9, 130)], 0.6, 1)) * sube(0.9, 2), 0, 0.8), (_rechina(r, 0.9, 420) * sube(0.9, 1), 0, 0.4)))
s("Pisoton", 3, "brutal")(lambda r, v: sala(r, une(
    (golpe(0.9, 105, 36, 0.2, 0.03, 2.4), 0, 1.0), (_roca(r, 0.8, (150, 135, 165)[v], 0.13, 0.8, 0.6), 0, 0.8),
    (granos(r, 0.8, [(0, 420), (0.5, 40), (0.8, 5)], (500, 3000), (0.004, 0.02)), 0.05, 0.4)), 0.6, 0.2))
s("CargaLanza", 1, "carga")(lambda r, v: suma(0.7,
    (granos(r, 0.7, [(0, 40), (0.7, 420)], (900, 3600), (0.003, 0.012)) * sube(0.7, 1.2), 0, 0.8),
    (roce(r, 0.7, [(0, 24), (0.7, 95)], (310, 720, 1500), 7, 0.25) * sube(0.7, 1), 0, 0.8), (_roca(r, 0.1, 500, 0.03), 0.61, 0.8)))
s("Lanza", 2)(lambda r, v: une((soplo(r, 0.35, [(0, 300), (0.12, 1100), (0.35, 350)], 0.6, campana(0.35, 0.3)), 0, 0.8),
    (_roca(r, 0.3, 300 + 60 * v, 0.05), 0, 0.8), (_voz_sarro(r, 0.32, 85, "a"), 0, 0.5)))
s("Pedazo_Choca", 4)(lambda r, v: _roca(r, 0.4, (430, 560, 380, 660)[v], 0.045, 0.7, 0.8))
s("Placa_Arranca", 2, "fuerte")(lambda r, v: une((_roca(r, 0.7, 240 - 30 * v, 0.1, 1.0, 0.9), 0.02, 1.0), (modal(r, 0.5, 2100, BARRA, 0.16, 0.6), 0.02, 0.3),
    (granos(r, 0.4, [(0, 1500), (0.4, 60)], (800, 3800), (0.002, 0.009)), 0, 0.9), (roce(r, 0.3, [(0, 210), (0.3, 50)], (420, 1050, 2100), 6, 0.3) * cae(0.3, 0.12, 0.004), 0, 0.7)))
s("Queja", 2)(lambda r, v: une((_voz_sarro(r, 0.85, (70, 62)[v], "a"), 0, 1.0), (granos(r, 0.6, [(0, 120), (0.6, 20)], (700, 2600), (0.004, 0.015)), 0.05, 0.3)))
s("Expuesto", 1, "fuerte")(lambda r, v: une((modal(r, 1.0, 1250, VIDRIO, 0.4, 0.75, 0.01) * vaiven(r, 1.0, 26, 0.7), 0, 0.6),
    (_rechina(r, 0.5, 900), 0, 0.3), (_voz_sarro(r, 1.1, 78, "a"), 0.08, 1.0)))
s("Crece", 1, "fuerte")(lambda r, v: une((granos(r, 0.45, [(0, 120), (0.42, 700), (0.45, 0)], (380, 2200), (0.004, 0.022)), 0, 0.8),
    (roce(r, 0.45, [(0, 28), (0.45, 80)], (180, 420, 900), 6, 0.3) * sube(0.45, 0.6, 0.02), 0, 0.8), (_roca(r, 0.6, 200, 0.1), 0.4, 0.9)))
s("Golpea", 3, "herida")(lambda r, v: une((_roca(r, 0.35, (260, 230, 290)[v], 0.05, 1.1, 0.3), 0, 1.0), (chof(r, 0.2, 500, 120), 0, 0.4)))
s("Muere", 1, "brutal")(lambda r, v: sala(r, une((_voz_sarro(r, 1.3, 74, "a"), 0, 0.9),
    (granos(r, 1.9, [(0, 60), (0.7, 520), (1.4, 120), (1.9, 0)], (300, 2600), (0.005, 0.03)), 0.1, 0.7),
    (_roca(r, 0.5, 260), 0.35, 0.6), (_roca(r, 0.5, 210), 0.62, 0.7), (_roca(r, 0.5, 300), 0.8, 0.5), (_roca(r, 0.6, 180), 1.02, 0.8),
    (golpe(0.9, 100, 30, 0.25, 0.04, 2.4), 1.35, 1.0), (_roca(r, 0.8, 120, 0.15, 1.2, 0.8), 1.35, 0.9)), 0.9, 0.24))

# ============================================================================================================
# BEZOAR: una bola pesadísima de comida, pelo y fibra. Todo pesa, todo está mojado, y la voz es una tripa que gruñe.
# ============================================================================================================
s = Jefe("Jefe_Bezoar")


def _masa(r, d, de, a, tau, moja=0.6, restos=0.35):
    """El golpe de la bola: el empujón, lo mojado que se aplasta y lo que se le desprende."""
    return suma(d, (golpe(d, de, a, tau, 0.028, 2.2), 0, 1.0), (chof(r, min(d, 0.4), 420, 110), 0, moja),
                (modal(r, d, a * 3.1, PARCHE, tau * 0.5, 0.7, 0.05, 0.6), 0, 0.4),
                (granos(r, d, [(0, 160), (d * 0.5, 30), (d, 0)], (260, 1500), (0.005, 0.02)), 0.03, restos))


def _tripa(r, d, f, abre="o", ronco=0.5, burb=0.5):
    """Su voz: el rugido de un estómago, con el gas que sube por dentro."""
    g = garganta(r, d, [(0, f * 0.75), (d * 0.3, f * 1.35), (d * 0.7, f), (d, f * 0.6)], [(0, "u"), (d * 0.3, abre), (d * 0.6, "u"), (d * 0.8, "o"), (d, "u")], 2.6, ronco, 0.2, 2, 2.4,
                 [(0, 0), (d * 0.1, 0.9), (d * 0.45, 1), (d, 0)])
    borbo = np.abs(grave(r.standard_normal(N(d) + 3000), 11, 2)[3000:])   # el gas lo corta a borbotones
    borbo = 0.2 + (borbo / (borbo.mean() + 1e-9)).clip(0, 2.2)
    return suma(d, (grave(g, 1500, 1) * borbo, 0, 1.0), (burbujas(r, d, [(0, 14), (d * 0.5, 34), (d, 8)], (90, 520), 0.45, (0.02, 0.07)), 0, burb * 1.5))


s("Ruge", 2, "brutal")(lambda r, v: sala(r, _tripa(r, 1.6, (56, 50)[v], "a", 0.6, 0.6), 0.6, 0.2))
s("Burbujea", 3, "reposo")(lambda r, v: suma(0.95, (burbujas(r, 0.95, [(0, 6), (0.4, 24), (0.95, 3)], (110, 520), 0.4, (0.02, 0.08)), 0, 1.0), (_tripa(r, 0.9, 44 + 4 * v, "u", 0.4, 0.2), 0, 0.5)))
s("Jadea", 3, "reposo")(lambda r, v: suma(0.95, (boca(soplo(r, 0.95, [(0, 400), (0.4, 800), (0.95, 350)], 1.1, campana(0.95, 0.4)), [(0, "u"), (0.4, "a"), (0.95, "o")], 2.2), 0, 0.9),
    (_tripa(r, 0.8, 48 + 3 * v, "o", 0.5, 0.4), 0.1, 0.8)))


def _gira(r, d, de, a):
    """La bola que gira en su lugar cada vez más deprisa."""
    vueltas = np.cumsum(np.linspace(de, a, N(d))) / SR
    pega = np.abs(np.cos(np.pi * vueltas)) ** 6
    return satura(aire(r, d, (95, 0.7, 1), (330, 0.8, 0.45)) * (0.15 + pega), 2.0)


s("CargaRueda", 1, "carga")(lambda r, v: suma(0.7, (_gira(r, 0.7, 5, 19) * sube(0.7, 1.1), 0, 1.0),
    (roce(r, 0.7, [(0, 25), (0.7, 110)], (210, 480, 980), 6, 0.3) * sube(0.7, 1.5), 0, 0.5), (burbujas(r, 0.7, [(0, 10), (0.7, 60)], (160, 700)) * sube(0.7, 1), 0, 0.4)))
s("Arranca", 2, "fuerte")(lambda r, v: une((_masa(r, 0.4, 110, 48, 0.1), 0, 0.8), (soplo(r, 0.6, [(0, 180), (0.15, 700), (0.6, 240)], 0.8, campana(0.6, 0.22)), 0, 0.9),
    (granos(r, 0.5, [(0, 350), (0.5, 20)], (400, 1900), (0.004, 0.015)), 0.02, 0.4)))


def _rueda(r):
    d, c, vuelta = 1.92, 0.32, 0.32   # 6 vueltas por bucle; el cruce dura una vuelta
    L = d + c
    p = (T(L) % vuelta) / vuelta
    x = satura(aire(r, L, (70, 0.6, 1), (210, 0.8, 0.5)) * (0.45 + 0.9 * np.exp(-p * 7)), 2.0)
    g = granos(r, L, 90, (300, 1700), (0.004, 0.018)) * (0.3 + np.exp(-((p - 0.15) * 6) ** 2))
    return bucle(suma(L, (x, 0, 1.0), (g, 0, 0.35), (mojado(r, L, 480, 0.8, 30, np.ones(N(L))) * (0.3 + np.exp(-p * 5)), 0, 0.3)), c)


s("Rueda", 1, "bucle")(lambda r, v: _rueda(r))
s("Rebota", 4)(lambda r, v: _masa(r, 0.42, (96, 88, 104, 92)[v], (50, 46, 54, 48)[v], 0.085, 0.65, 0.4))
s("RebotaFuerte", 3, "brutal")(lambda r, v: sala(r, une((_masa(r, 0.75, (92, 84, 88)[v], (38, 34, 36)[v], 0.17, 0.6, 0.5), 0, 1.0),
    (modal(r, 0.6, 150, PIEDRA, 0.08, 0.85, 0.06), 0, 0.45), (chasquido(r, 0.03, 500, 5000, 0.006), 0, 0.5),
    (granos(r, 0.7, [(0, 300), (0.3, 70), (0.7, 5)], (250, 1800), (0.006, 0.025)), 0.05, 0.35)), 0.5, 0.18))


def _temblor(r, d, f=40, entra=0.0):
    """El piso retumba. 'entra' = lo que tarda en crecer: el que acompaña a un golpe deja que el golpe se oiga primero."""
    t = T(d)
    tiembla = 0.35 + 0.65 * np.abs(np.sin(np.pi * np.cumsum(np.linspace(13, 6, len(t))) / SR))
    x = satura(aire(r, d, (f, 0.35, 1.0), (f * 2.2, 0.5, 0.8)) * tiembla, 3.0) * np.exp(-t / (d * 0.38)) * np.minimum(1, t / 0.02)
    todo = suma(d, (x, 0, 1.0), (golpe(d, 60, 30, d * 0.3, 0.05, 2.5), 0, 0.7),
                (granos(r, d, [(0, 90), (d * 0.6, 40), (d, 0)], (180, 900), (0.006, 0.03)) * tiembla, 0.03, 0.4))
    return todo * np.minimum(1, (t + 0.01) / entra) if entra > 0 else todo


s("Temblor", 2, "fuerte")(lambda r, v: _temblor(r, 1.35, (42, 38)[v], 0.16))
s("Azota", 2, "brutal")(lambda r, v: sala(r, une((_masa(r, 0.9, 88, 30, 0.22, 0.9, 0.5), 0, 1.0), (chof(r, 0.5, 340, 90), 0.01, 0.7),
    (granos(r, 0.8, [(0, 320), (0.8, 10)], (240, 1600), (0.006, 0.025)), 0.06, 0.4)), 0.6, 0.2))
s("CargaSalto", 1, "carga")(lambda r, v: suma(0.5, (roce(r, 0.5, [(0, 30), (0.5, 85)], (170, 380, 720), 6, 0.3) * sube(0.5, 1), 0, 0.8),
    (mojado(r, 0.5, [(0, 260), (0.5, 900)], 0.7, 45, sube(0.5, 1.2)), 0, 0.8), (burbuja(0.5, 70, 150, 5) * sube(0.5, 1.6), 0, 0.6)))
s("Salta", 3)(lambda r, v: une((burbuja(0.3, 75, 210 + 20 * v, 0.12), 0, 0.9), (soplo(r, 0.35, [(0, 220), (0.35, 900)], 0.7, campana(0.35, 0.3)), 0, 0.6), (chof(r, 0.22, 520, 100), 0, 0.7)))
s("CargaLanza", 1, "carga")(lambda r, v: suma(0.45, (burbujas(r, 0.45, [(0, 25), (0.45, 130)], (150, 900), 0.4) * sube(0.45, 1.1), 0, 1.0), (_tripa(r, 0.45, 70, "a", 0.4, 0) * sube(0.45, 1), 0, 0.6)))
s("Lanza", 3)(lambda r, v: une((chof(r, 0.28, 800 + 90 * v, 140), 0, 1.0), (_tripa(r, 0.3, 92 + 8 * v, "a", 0.6, 0), 0, 0.7), (soplo(r, 0.25, [(0, 1400), (0.25, 400)], 0.7, cae(0.25, 0.07)), 0, 0.5)))
s("Suelta", 2)(lambda r, v: une(*[(chof(r, 0.18, r.uniform(700, 1200), r.uniform(150, 210)), 0.07 * i + r.uniform(0, 0.03), r.uniform(0.6, 1)) for i in range(3)]))
s("Pedazo_Cae", 4)(lambda r, v: une((chof(r, 0.24, (820, 950, 700, 1080)[v], (165, 190, 150, 205)[v]), 0, 1.0), (granos(r, 0.22, [(0, 160), (0.22, 10)], (420, 2100), (0.003, 0.012)), 0.02, 0.4)))
s("Golpea", 3, "herida")(lambda r, v: une((_masa(r, 0.35, 120 - 8 * v, 55, 0.09, 0.8, 0.2), 0, 1.0), (chasquido(r, 0.03, 500, 4500, 0.007), 0, 0.5)))
s("Onda", 2)(lambda r, v: suma(0.8, (satura(aire(r, 0.8, ([(0, 70), (0.2, 160), (0.8, 60)], 0.7, 1), ([(0, 220), (0.2, 420), (0.8, 180)], 0.7, 0.5)), 2) * campana(0.8, 0.2), 0, 0.9), (granos(r, 0.8, [(0, 420), (0.8, 40)], (280, 1700), (0.005, 0.02)) * campana(0.8, 0.2), 0, 0.8), (burbujas(r, 0.8, 40, (140, 700), 0.4) * campana(0.8, 0.3), 0, 0.5)))
s("Enfurece", 1, "brutal")(lambda r, v: sala(r, une((_tripa(r, 1.4, 74, "a", 0.8, 0.5), 0, 1.0), (_temblor(r, 1.3, 46), 0.1, 0.5)), 0.6, 0.2))
s("SeAgota", 1, "fuerte")(lambda r, v: une((_tripa(r, 1.4, 62, "a", 0.5, 0.9) * curva([(0, 1), (0.5, 0.8), (1.4, 0.3)], T(1.4)), 0, 1.0), (burbuja(1.2, 210, 62, 0.6), 0, 0.6), (_masa(r, 0.4, 70, 40, 0.1), 1.05, 0.6)))
s("Descansa", 1)(lambda r, v: une((boca(soplo(r, 1.0, [(0, 700), (1.0, 260)], 1.1, campana(1.0, 0.2)), [(0, "a"), (1.0, "u")], 2.4), 0, 0.8), (_masa(r, 0.4, 80, 44, 0.09, 0.7), 0, 0.8),
    (burbujas(r, 1.0, [(0, 20), (1.0, 3)], (100, 420), 0.3, (0.02, 0.07)), 0.1, 0.5)))
s("Muere", 1, "brutal")(lambda r, v: sala(r, une((_tripa(r, 1.8, 74, "a", 0.8, 0.9), 0, 1.0),
    *[(chof(r, 0.3, r.uniform(400, 900), r.uniform(90, 160)), 0.75 + 0.16 * i, r.uniform(0.6, 0.9)) for i in range(5)], (_masa(r, 0.9, 90, 28, 0.24, 1.0, 0.8), 1.62, 1.0),
    (burbuja(0.5, 70, 190, 0.2), 2.15, 0.7), (burbuja(0.4, 95, 240, 0.15), 2.5, 0.4), (granos(r, 1.0, [(0, 260), (1.0, 5)], (250, 1700), (0.006, 0.025)), 1.66, 0.5)), 0.7, 0.2))

# ============================================================================================================
# TENIA: un listón mojado de varios metros, con ganchos y ventosas. Se desliza, azota y chupa; sisea en vez de gritar.
# ============================================================================================================
s = Jefe("Jefe_Tenia")


def _liston(r, d, f, tasa, env):
    """El cuerpo plano que se arrastra: segmento tras segmento."""
    p = np.cumsum(curva(tasa, T(d))) / SR % 1
    return (mojado(r, d, f, 0.8, 70, np.ones(N(d))) + 0.5 * pico(burbujas(r, d, 60, (300, 1300)))) * (0.25 + np.exp(-p * 4)) * curva(env, T(d))


def _sisea(r, d, f=74, grita=0.6, env=None):
    e = env or [(0, 0), (d * 0.1, 1), (d * 0.6, 0.8), (d, 0)]
    return suma(d, (garganta(r, d, [(0, f * 0.8), (d * 0.25, f * 1.4), (d, f * 0.7)], [(0, "i"), (d * 0.3, "a"), (d, "e")], 1.7, 0.7, 0.8, 2, 2.4, e), 0, grita),
                (aire(r, d, ([(0, 3000), (d * 0.3, 5200), (d, 2600)], 0.45, 1), (1300, 0.5, 0.4)) * vaiven(r, d, 34, 0.5) * curva(e, T(d)), 0, 0.8))


def _gancho(r, d=0.16, f=1500):
    return une((modal(r, d, f, MADERA, 0.02, 0.8, 0.05), 0, 1.0), (chasquido(r, 0.012, 2000, 10000), 0, 0.7), (modal(r, d, f * 0.3, PIEDRA, 0.025), 0, 0.5))


def _ventosa(r, d=0.3, f=380):
    """Se pega y se despega: el vacío que tira un instante y el «plop»."""
    return une((mojado(r, 0.04, [(0, f * 3), (0.04, f * 1.4)], 0.6, 120, sube(0.04, 0.8, 0.004)), 0, 0.7), (burbuja(d - 0.03, f * 0.7, f * 2.1, 0.045), 0.03, 1.0), (chasquido(r, 0.015, 700, 5000), 0.03, 0.5))


s("Entra", 1, "brutal")(lambda r, v: sala(r, une((_liston(r, 1.0, [(0, 300), (1.0, 900)], [(0, 9), (1.0, 22)], [(0, 0), (0.7, 1), (1.0, 0.4)]), 0, 0.7), (_sisea(r, 1.3, 70, 0.9), 0.7, 1.0), (chof(r, 0.4, 420, 90), 0.68, 0.8)), 0.7, 0.2))
s("Ruge", 2, "fuerte")(lambda r, v: sala(r, _sisea(r, 1.25, (72, 64)[v], 1.0), 0.6, 0.18))
s("Enfurece", 1, "brutal")(lambda r, v: sala(r, une((_sisea(r, 1.4, 92, 1.0), 0, 1.0), *[(_gancho(r, 0.14, r.uniform(1200, 1900)), 0.06 * i, 0.45) for i in range(8)], (chof(r, 0.4, 500, 95), 0, 0.6)), 0.6, 0.18))
s("Queja", 2)(lambda r, v: une((canto(r, 0.6, [(0, 520), (0.1, 820 + 90 * v), (0.6, 300)], [(0, "i"), (0.6, "e")], 0.9, 0.5, (17, 0.05), 0.8, [(0, 0), (0.03, 1), (0.6, 0)]), 0, 0.7), (mojado(r, 0.45, 800, 0.8), 0, 0.7)))
s("Repta", 1, "bucle")(lambda r, v: bucle(_liston(r, 2.2, 620, 10, 1.0), 0.2))
s("Chupa", 1, "bucle")(lambda r, v: bucle(suma(1.55, (mojado(r, 1.55, [(0, 700), (0.8, 900), (1.55, 700)], 0.5, 55, 0.5 + 0.5 * np.abs(np.sin(np.pi * T(1.55) * 5 / 1.25))), 0, 1.0),
    (burbujas(r, 1.55, 34, (240, 1000), 0.5, (0.01, 0.04)), 0, 0.7), (aire(r, 1.55, (2400, 0.4, 1)) * (0.4 + 0.6 * np.abs(np.sin(np.pi * T(1.55) * 5 / 1.25))), 0, 0.3)), 0.3))
s("Suelta", 3)(lambda r, v: une((_ventosa(r, 0.26, 420 + 70 * v), 0, 0.9), (chof(r, 0.2, 900, 170), 0.03, 0.7)))
s("Azota", 3, "fuerte")(lambda r, v: une((chasquido(r, 0.03, 900, 9000, 0.006), 0, 0.9), (chof(r, 0.35, 760 + 80 * v, 105), 0, 1.0), (golpe(0.35, 130, 52, 0.09), 0, 0.8)))
s("Latigo", 3, "fuerte")(lambda r, v: une((soplo(r, 0.26, [(0, 500), (0.2, 3200), (0.26, 1500)], 0.45, sube(0.26, 1.5, 0.03)), 0, 0.8), (chasquido(r, 0.03, 1500, 11000, 0.005), 0.23, 1.0), (chof(r, 0.28, 1000 + 120 * v, 140), 0.23, 0.8)))
s("Embiste", 2, "fuerte")(lambda r, v: une((soplo(r, 0.6, [(0, 250), (0.2, 1300), (0.6, 350)], 0.7, campana(0.6, 0.25)), 0, 1.0), (_liston(r, 0.6, 900, 26, [(0, 1), (0.6, 0)]), 0, 0.7), (_sisea(r, 0.55, 100, 0.8), 0, 0.6)))
s("Muerde", 2, "fuerte")(lambda r, v: une((soplo(r, 0.1, [(0, 700), (0.1, 2500)], 0.5, sube(0.1, 1)), 0, 0.5), (_gancho(r, 0.18, 1350), 0.09, 1.0), (_gancho(r, 0.18, 980), 0.115, 0.9), (golpe(0.25, 160, 62, 0.06), 0.09, 0.8), (mojado(r, 0.3, 700), 0.12, 0.6)))
s("Ventosa", 2, "fuerte")(lambda r, v: une((_ventosa(r, 0.4, 300 + 40 * v), 0, 1.0), (golpe(0.25, 140, 60, 0.07), 0.03, 0.7)))
s("Aturdida", 1)(lambda r, v: une((_sisea(r, 0.8, 58, 0.8, [(0, 0), (0.05, 1), (0.8, 0)]), 0, 0.6), (goma(r, 0.8, 210, (13, 5), 0.2, 0.3, 0.2), 0.05, 0.4), (chof(r, 0.3, 480, 100), 0, 0.8)))
s("Golpea", 3, "herida")(lambda r, v: une((chasquido(r, 0.04, 700, 9000, 0.008), 0, 1.0), (_liston(r, 0.35, 1000 + 120 * v, [(0, 44), (0.35, 18)], [(0, 1), (0.35, 0)]), 0, 0.9), (_gancho(r, 0.15, 1250 + 200 * v), 0.005, 0.7), (golpe(0.2, 160, 80, 0.045), 0, 0.5)))
s("Huevo", 2)(lambda r, v: une((_ventosa(r, 0.26, 560 + 60 * v), 0, 1.0), (granos(r, 0.15, 90, (1200, 3000), (0.003, 0.01)), 0.04, 0.3)))
s("Huevo_Truena", 3)(lambda r, v: une((granos(r, 0.14, [(0, 420), (0.14, 60)], (1400, 4200), (0.002, 0.008), modos=MADERA), 0, 0.8), (chof(r, 0.2, 1150, 210), 0.01, 0.8), (chasquido(r), 0, 0.6)))
s("Regenera", 1, "carga")(lambda r, v: suma(1.6, (mojado(r, 1.6, [(0, 250), (1.6, 1300)], 0.7, 40, sube(1.6, 1.3)), 0, 0.9), (roce(r, 1.6, [(0, 20), (1.6, 120)], (260, 620, 1300), 7, 0.25) * sube(1.6, 1), 0, 0.6),
    (burbujas(r, 1.6, [(0, 12), (1.6, 90)], (220, 1100)) * sube(1.6, 1), 0, 0.6), (_ventosa(r, 0.2, 500), 1.38, 0.8)))
s("CargaLluvia", 1, "carga")(lambda r, v: suma(0.8, (_liston(r, 0.8, [(0, 500), (0.8, 1200)], [(0, 12), (0.8, 34)], 1.0) * sube(0.8, 1), 0, 0.9), (_sisea(r, 0.8, 80, 0.5, [(0, 0), (0.78, 1), (0.8, 0)]), 0, 0.7)))
s("Enrosca", 1, "carga")(lambda r, v: suma(1.0, (roce(r, 1.0, [(0, 26), (1.0, 100)], (230, 520, 1050), 7, 0.25) * sube(1.0, 1), 0, 0.9), (_liston(r, 1.0, 700, [(0, 8), (1.0, 28)], 1.0) * sube(1.0, 1), 0, 0.8)))
s("CargaLatigo", 1, "carga")(lambda r, v: suma(0.6, (soplo(r, 0.6, [(0, 350), (0.6, 1600)], 0.5, sube(0.6, 1.3) * (0.4 + 0.6 * np.abs(np.sin(np.pi * np.cumsum(np.linspace(5, 16, N(0.6))) / SR)))), 0, 1.0), (mojado(r, 0.6, 700, 0.8, 50, sube(0.6, 1)), 0, 0.6)))
s("CargaEmbiste", 1, "carga")(lambda r, v: suma(0.65, (_sisea(r, 0.65, 66, 0.9, [(0, 0), (0.63, 1), (0.65, 0)]), 0, 0.9), (roce(r, 0.65, [(0, 30), (0.65, 105)], (240, 560, 1150), 7, 0.2) * sube(0.65, 1.2), 0, 0.7)))
s("CargaMuerde", 1, "carga")(lambda r, v: suma(0.6, *[(_gancho(r, 0.12, 1100 + 90 * i), 0.6 * (1 - 0.82 ** i) * 1.05, 0.4 + 0.07 * i) for i in range(9)], (_sisea(r, 0.6, 72, 0.5, [(0, 0), (0.58, 1), (0.6, 0)]), 0, 0.8)))
s("Muere", 1, "brutal")(lambda r, v: sala(r, une((_sisea(r, 1.6, 84, 1.0, [(0, 0), (0.06, 1), (0.9, 0.8), (1.6, 0)]), 0, 1.0), *[(_ventosa(r, 0.24, 700 - 45 * i), 0.5 + 0.11 * i, 0.55) for i in range(9)],
    (chof(r, 0.6, 380, 80), 1.55, 1.0), (_liston(r, 0.9, [(0, 700), (0.9, 260)], [(0, 14), (0.9, 4)], [(0, 1), (0.9, 0)]), 1.6, 0.6)), 0.7, 0.2))

# ============================================================================================================
# LA GRAN LOMBRIZ: tierra que tiembla antes de que salga, un rugido enorme y dientes que perforan.
# ============================================================================================================
s = Jefe("Jefe_Lombriz")


def _tierra(r, d, env, f=55, terrones=1.0):
    e = curva(env, T(d))
    return suma(d, (satura(aire(r, d, (f, 0.5, 1), (f * 2.6, 0.6, 0.7)) * vaiven(r, d, 17, 0.6) * e, 2.4), 0, 1.0),
                (granos(r, d, 130, (160, 1100), (0.005, 0.025), env), 0, 0.45 * terrones))


def _brama(r, d, f, abre="a", env=None, voces=2):
    """El rugido de la lombriz: áspero, cortado por los dientes que dan vueltas."""
    e = env or [(0, 0), (d * 0.08, 1), (d * 0.6, 0.85), (d, 0)]
    f *= 1.35
    x = garganta(r, d, [(0, f * 0.7), (d * 0.22, f * 1.4), (d * 0.6, f * 1.1), (d, f * 0.55)], [(0, "o"), (d * 0.25, abre), (d * 0.7, "e"), (d, "u")], 2.1, 0.75, 0.7, voces, 3.0, e)
    p = np.cumsum(curva([(0, 21), (d * 0.3, 33), (d, 15)], T(d))) / SR   # los anillos de dientes que giran dentro de la garganta
    return x * (0.55 + 0.45 * np.sin(2 * np.pi * p)) + 0.3 * pico(_dientes(r, d, [(0, 42), (d * 0.3, 66), (d, 30)], 1500)) * curva(e, T(d))


def _dientes(r, d, tasa, f=1300):
    """Los anillos de dientes que giran: un taladro de hueso."""
    ph = np.cumsum(curva(tasa, T(d), True)) / SR
    c = np.flatnonzero(np.diff(np.floor(ph), prepend=0))
    p = np.zeros(N(d))
    p[c] = r.uniform(0.4, 1, len(c))
    return resuena(p, f, 8) + 0.8 * resuena(p, f * 1.9, 8) + 0.5 * resuena(p, f * 0.42, 5)


s("Entra", 1, "brutal")(lambda r, v: sala(r, une((_tierra(r, 1.2, [(0, 0.2), (0.35, 1), (1.2, 0)]), 0, 0.9), (golpe(0.8, 100, 32, 0.2, 0.04, 2.4), 0.3, 1.0), (_brama(r, 1.7, 62), 0.38, 1.0)), 0.8, 0.22))
s("Enfurece", 1, "brutal")(lambda r, v: sala(r, une((_brama(r, 1.6, 78), 0, 1.0), (_dientes(r, 1.2, [(0, 18), (1.2, 46)]) * campana(1.2, 0.6), 0.1, 0.35)), 0.8, 0.2))
s("Arrastra", 1, "bucle")(lambda r, v: bucle(suma(2.3, (_tierra(r, 2.3, 1.0, 62, 1.2), 0, 1.0), (mojado(r, 2.3, 420, 0.8, 24, 0.5 + 0.5 * np.sin(2 * np.pi * T(2.3) * 4 / 2.0) ** 2), 0, 0.4)), 0.3))
s("Tiembla", 1, "carga")(lambda r, v: suma(1.0, (_tierra(r, 1.0, [(0, 0.1), (0.98, 1), (1.0, 0.4)], 50) * sube(1.0, 1.0, 0.02), 0, 1.0), (burbuja(1.0, 34, 62, 9) * sube(1.0, 1.5), 0, 0.5)))
s("CargaCola", 1, "carga")(lambda r, v: suma(0.95, (_tierra(r, 0.95, 1.0, 58) * sube(0.95, 1), 0, 0.8), (soplo(r, 0.95, [(0, 160), (0.95, 700)], 0.6, sube(0.95, 1.6)), 0, 0.7), (roce(r, 0.95, [(0, 20), (0.95, 80)], (190, 430, 900), 6, 0.3) * sube(0.95, 1), 0, 0.5)))
s("Coletazo", 2, "brutal")(lambda r, v: une((soplo(r, 0.4, [(0, 250), (0.12, 1100), (0.4, 300)], 0.6, campana(0.4, 0.3)), 0, 0.7), (golpe(0.6, 115, 36, 0.14, 0.03, 2.4), 0.06, 1.0), (chof(r, 0.4, 420, 95), 0.06, 0.7), (_tierra(r, 0.6, [(0, 1), (0.6, 0)]), 0.06, 0.6)))
s("Muerde", 2, "brutal")(lambda r, v: une((_brama(r, 0.5, 96), 0, 0.7), (golpe(0.4, 140, 48, 0.09), 0.1, 0.9), *[(modal(r, 0.15, r.uniform(700, 1500), MADERA, 0.02), 0.09 + 0.012 * i, 0.6) for i in range(5)], (chof(r, 0.3, 520, 110), 0.12, 0.6)))
s("Salta", 2, "fuerte")(lambda r, v: une((_tierra(r, 0.7, [(0, 1), (0.7, 0)], 70, 1.4), 0, 0.9), (soplo(r, 0.7, [(0, 180), (0.3, 750), (0.7, 260)], 0.7, campana(0.7, 0.3)), 0, 0.7), (_brama(r, 0.7, 84), 0.02, 0.6)))
s("Embiste", 2, "fuerte")(lambda r, v: une((soplo(r, 0.8, [(0, 150), (0.25, 620), (0.8, 180)], 0.8, campana(0.8, 0.25)), 0, 0.9), (_tierra(r, 0.8, [(0, 1), (0.8, 0)], 64), 0, 0.9), (_brama(r, 0.8, 88), 0, 0.7)))
s("Clava", 2, "brutal")(lambda r, v: sala(r, une((golpe(0.8, 110, 30, 0.2, 0.035, 2.6), 0, 1.0), (_tierra(r, 0.9, [(0, 1), (0.9, 0)], 52, 1.5), 0, 0.8), (modal(r, 0.5, 170, PIEDRA, 0.07), 0, 0.5)), 0.6, 0.2))
s("Cansada", 1)(lambda r, v: une((garganta(r, 1.3, [(0, 52), (0.4, 66), (1.3, 34)], [(0, "u"), (0.4, "o"), (1.3, "u")], 3.0, 0.4, 0.9, 2, 1.8, [(0, 0), (0.25, 1), (1.3, 0)]), 0, 1.0), (_tierra(r, 0.6, [(0, 0.8), (0.6, 0)]), 0.1, 0.3)))
s("Entierra", 2, "fuerte")(lambda r, v: une((_tierra(r, 1.1, [(0, 1), (0.5, 0.7), (1.1, 0)], 60, 1.6), 0, 1.0), (_dientes(r, 0.7, [(0, 34), (0.7, 14)], 900) * cae(0.7, 0.35), 0, 0.4), (mojado(r, 0.7, [(0, 700), (0.7, 200)], 0.8, 40), 0, 0.5)))
s("Golpea", 3, "herida")(lambda r, v: une((golpe(0.35, 135 - 8 * v, 50, 0.08), 0, 0.8), (_tierra(r, 0.45, [(0, 1), (0.45, 0)], 85, 2.2), 0, 1.0), (_dientes(r, 0.25, [(0, 70), (0.25, 30)], 1100 + 150 * v) * cae(0.25, 0.08, 0.002), 0, 0.8), (chasquido(r, 0.03, 500, 4500, 0.007), 0, 0.5)))
s("Huye", 2, "fuerte")(lambda r, v: une((_brama(r, 1.3, (92, 84)[v], "e"), 0, 1.0), (_tierra(r, 1.2, [(0, 0.4), (0.4, 1), (1.2, 0)]), 0.1, 0.7)))
s("Llama", 1)(lambda r, v: une(*[(_brama(r, 0.45, 104 - 10 * i, "o"), 0.34 * i, 0.8 + 0.2 * i) for i in range(2)], (_tierra(r, 0.8, [(0, 0.6), (0.8, 0)]), 0, 0.3)))
s("Cola_Asoma", 2)(lambda r, v: une((_tierra(r, 0.5, [(0, 0.3), (0.12, 1), (0.5, 0)], 80, 1.5), 0, 0.9), (chof(r, 0.3, 620, 120), 0.08, 0.7), (soplo(r, 0.3, [(0, 400), (0.3, 1300)], 0.5, campana(0.3, 0.4)), 0.08, 0.5)))
s("Taladro", 2, "fuerte")(lambda r, v: une((_dientes(r, 0.8, [(0, 26), (0.3, 60), (0.8, 42)], 1200 + 150 * v) * campana(0.8, 0.3), 0, 0.8), (_tierra(r, 0.8, [(0, 0.5), (0.3, 1), (0.8, 0)], 75), 0, 0.8), (roce(r, 0.8, [(0, 90), (0.8, 150)], (600, 1400, 2700), 6, 0.2) * campana(0.8, 0.3), 0, 0.4)))
s("Taladro_Golpea", 2, "fuerte")(lambda r, v: une((_dientes(r, 0.3, 52, 1500) * cae(0.3, 0.12), 0, 0.8), (golpe(0.3, 150, 60, 0.07), 0, 0.9), (chof(r, 0.25, 900, 140), 0, 0.6)))
s("Escupe", 2)(lambda r, v: une((_brama(r, 0.4, 105 + 8 * v), 0, 0.7), (chof(r, 0.35, 720, 120), 0.04, 1.0), (soplo(r, 0.35, [(0, 1300), (0.35, 420)], 0.7, cae(0.35, 0.1)), 0.04, 0.5)))
s("Acido_Cae", 3)(lambda r, v: une((chof(r, 0.28, 900 + 100 * v, 150), 0, 1.0), (aire(r, 0.7, (4200, 0.6, 1)) * vaiven(r, 0.7, 40, 0.7) * cae(0.7, 0.22, 0.03), 0.03, 0.5), (burbujas(r, 0.6, [(0, 70), (0.6, 10)], (500, 1800)), 0.05, 0.4)))
s("Quema", 2)(lambda r, v: une((aire(r, 0.55, ([(0, 5200), (0.55, 2600)], 0.6, 1)) * vaiven(r, 0.55, 45, 0.7) * cae(0.55, 0.18, 0.005), 0, 1.0), (chispas(r, 0.5, [(0, 420), (0.5, 40)], 2200, 8000), 0, 0.5), (burbujas(r, 0.4, 70, (500, 1700)), 0.03, 0.4)))
s("Muere", 1, "brutal")(lambda r, v: sala(r, une((_brama(r, 2.2, 72, "a", [(0, 0), (0.08, 1), (1.4, 0.8), (2.2, 0)]), 0, 1.0), (_dientes(r, 1.4, [(0, 44), (1.4, 7)]) * cae(1.4, 0.7), 0.3, 0.35),
    (golpe(1.0, 95, 27, 0.28, 0.04, 2.6), 1.95, 1.0), (_tierra(r, 1.3, [(0, 1), (1.3, 0)], 48, 1.6), 1.95, 0.9)), 1.0, 0.24))
s = Jefe("Jefe_Lombriz_Huye")
s("Muere", 1, "brutal")(lambda r, v: sala(r, une((_brama(r, 1.8, 80, "a", [(0, 0), (0.08, 1), (1.1, 0.8), (1.8, 0)]), 0, 1.0), (_tierra(r, 1.2, [(0, 1), (1.2, 0)], 50, 1.5), 1.4, 0.9)), 0.9, 0.22))

# ============================================================================================================
# CANDIDA (minijefe): un hongo. Fibra seca que cruje al crecer, bolsas de esporas que soplan polvo y un susurro.
# ============================================================================================================
s = Jefe("Jefe_Candida")


def _fibra(r, d, de, a, env=None):
    """La hifa que crece: fibras que se estiran y truenan."""
    e = env if env is not None else campana(d, 0.6, 0.7)
    return suma(d, (roce(r, d, [(0, de), (d, a)], (640, 1250, 2300), 7, 0.4) * e, 0, 0.8), (granos(r, d, 170, (700, 3200), (0.003, 0.012), modos=MADERA) * e, 0, 0.9))


def _susurro(r, d, voc=("u", "a", "u"), alto=1.0, env=None):
    x = np.zeros(N(d))
    for i in range(3):
        x += boca(aire(r, d, (1700 * alto, 1.0, 1)) * vaiven(r, d, 9, 0.7), [(0, voc[0]), (d * (0.3 + 0.12 * i), voc[1]), (d, voc[2])], 0.8 + 0.25 * i)
    return x * (campana(d, 0.35, 0.8) if env is None else curva(env, T(d)))


def _polvo(r, d, f=900, tau=0.12):
    """¡Puf!: la bolsa que se vacía."""
    return une((aire(r, d, ([(0, f * 2), (0.05, f), (d, f * 0.45)], 0.9, 1)) * cae(d, tau, 0.004), 0, 1.0), (golpe(min(d, 0.25), 190, 80, 0.04), 0, 0.5),
               (granos(r, d, [(0, 700), (d, 30)], (2500, 7500), (0.001, 0.004)) * cae(d, tau * 1.6), 0.01, 0.35))


s("Entra", 1, "fuerte")(lambda r, v: sala(r, une((_fibra(r, 1.2, 22, 130), 0, 1.0), (_susurro(r, 1.5), 0.35, 1.0), (_polvo(r, 0.6, 800, 0.16), 1.15, 0.7)), 0.7, 0.2))
s("Enfurece", 1, "brutal")(lambda r, v: sala(r, une((_susurro(r, 1.2, ("i", "a", "e"), 1.5), 0, 0.9), (garganta(r, 1.1, [(0, 120), (0.25, 210), (1.1, 95)], [(0, "i"), (0.3, "a"), (1.1, "e")], 1.2, 0.8, 0.9, 2, 2.2, [(0, 0), (0.08, 1), (1.1, 0)]), 0, 0.8),
    (_fibra(r, 1.0, 40, 190), 0, 0.8)), 0.6, 0.18))
s("Golpea", 2, "herida")(lambda r, v: une((modal(r, 0.3, 390 + 70 * v, MADERA, 0.05, 0.9, 0.05), 0, 1.0), (_fibra(r, 0.35, 260, 60, cae(0.35, 0.12, 0.003)), 0, 0.9), (golpe(0.2, 190, 92, 0.05), 0, 0.5), (chasquido(r, 0.02, 1200, 10000, 0.003), 0, 0.7)))
s("Crece", 2)(lambda r, v: _fibra(r, 0.5, 35, 170 + 40 * v))
s("CargaEsporas", 1, "carga")(lambda r, v: suma(0.5, (aire(r, 0.5, ([(0, 350), (0.5, 1500)], 0.6, 1)) * sube(0.5, 1.2), 0, 0.9), (roce(r, 0.5, [(0, 55), (0.5, 230)], (520, 1100, 1900), 7, 0.2) * sube(0.5, 1), 0, 0.7)))
s("Esporas", 2)(lambda r, v: _polvo(r, 0.55, 950 + 150 * v, 0.13))
s("Espora_Cae", 3)(lambda r, v: _polvo(r, 0.22, 1500 + 250 * v, 0.045))
s("CargaHifas", 1, "carga")(lambda r, v: suma(0.55, (_fibra(r, 0.55, 25, 160, sube(0.55, 1.1)), 0, 1.0), (aire(r, 0.55, (75, 0.6, 1)) * sube(0.55, 1.2), 0, 0.6)))
s("Hifa_Crece", 3, "fuerte")(lambda r, v: une((soplo(r, 0.3, [(0, 350), (0.22, 1900), (0.3, 1200)], 0.5, campana(0.3, 0.6)), 0, 0.7), (_fibra(r, 0.4, 70 + 15 * v, 260, cae(0.4, 0.16, 0.01)), 0, 0.9), (modal(r, 0.25, 300 + 40 * v, MADERA, 0.05, 0.85), 0, 0.8), (golpe(0.25, 150, 65, 0.05), 0, 0.6)))
s("Hifa_Techo", 2, "fuerte")(lambda r, v: une((_fibra(r, 0.6, 210, 60, cae(0.6, 0.3, 0.02)), 0, 0.9), (soplo(r, 0.5, [(0, 2200), (0.5, 450)], 0.5, campana(0.5, 0.4)), 0.05, 0.7), (modal(r, 0.25, 260, MADERA, 0.05), 0.5, 0.7)))
s("Hifa_Rompe", 3)(lambda r, v: une((modal(r, 0.2, (620, 720, 540)[v], MADERA, 0.028, 0.9, 0.05), 0, 1.0), (chasquido(r, 0.02, 1200, 10000, 0.003), 0, 0.8), (granos(r, 0.25, [(0, 500), (0.25, 30)], (900, 3600), (0.002, 0.009), modos=MADERA), 0.005, 0.6)))
s("Hifa_Pica", 2)(lambda r, v: une((modal(r, 0.12, 900 + 150 * v, MADERA, 0.02), 0, 0.9), (chof(r, 0.18, 1100, 170), 0, 0.8), (soplo(r, 0.1, [(0, 3400), (0.1, 1400)], 0.4, cae(0.1, 0.03, 0.002)), 0, 0.5)))
s("Parche_Arranca", 2)(lambda r, v: une((granos(r, 0.4, [(0, 1700), (0.4, 120)], (1100, 4200), (0.001, 0.005)) * cae(0.4, 0.2, 0.003), 0, 0.9), (mojado(r, 0.3, 900, 0.7), 0, 0.7), (_fibra(r, 0.35, 320, 80, cae(0.35, 0.15, 0.004)), 0, 0.5), (modal(r, 0.2, 420 + 60 * v, MADERA, 0.04), 0, 0.5)))
s("Muere", 1, "brutal")(lambda r, v: sala(r, une((_susurro(r, 1.9, ("a", "o", "u"), 0.9, [(0, 0), (0.1, 1), (1.9, 0)]), 0, 0.9), (_fibra(r, 1.6, 190, 22, cae(1.6, 0.8, 0.02)), 0, 1.0),
    *[(modal(r, 0.2, r.uniform(280, 620), MADERA, 0.04), 0.35 + 0.17 * i, 0.6) for i in range(6)], (_polvo(r, 0.9, 600, 0.26), 1.45, 1.0)), 0.8, 0.22))

# ============================================================================================================
# H. PYLORI MADRE (minijefe): una hélice que gira y taladra, látigos, y una burbuja de amoniaco que la protege.
# ============================================================================================================
s = Jefe("Jefe_HPyloriMadre")


def _helice(r, d, giro, f=900, env=None):
    """Los flagelos que giran: el aire cortado 'giro' veces por segundo."""
    ph = np.cumsum(curva(giro, T(d), True)) / SR
    corta = 0.12 + np.clip(np.sin(2 * np.pi * ph), 0, 1) ** 2
    x = suma(d, (aire(r, d, (f, 0.6, 1)) * corta, 0, 1.0), (resuena(np.diff(np.floor(ph), prepend=0), 310, 4), 0, 0.6))
    return x if env is None else x * curva(env, T(d))


def _fizz(r, d, tau=0.2):
    """Amoniaco: gas que sale en burbujitas."""
    return une((aire(r, d, (5200, 0.6, 1)) * vaiven(r, d, 50, 0.6) * cae(d, tau, 0.01), 0, 0.8), (burbujas(r, d, [(0, 160), (d, 20)], (900, 3200), 0.4, (0.004, 0.012)) * cae(d, tau * 1.3, 0.005), 0, 0.7))


s("Entra", 1, "brutal")(lambda r, v: sala(r, une((_helice(r, 1.3, [(0, 7), (0.9, 40), (1.3, 30)], 800, [(0, 0), (0.8, 1), (1.3, 0)]), 0, 0.9), (chof(r, 0.45, 480, 100), 0.7, 0.9),
    (garganta(r, 1.0, [(0, 70), (0.25, 120), (1.0, 66)], [(0, "u"), (0.3, "e"), (1.0, "o")], 1.7, 0.7, 0.4, 2, 2.4, [(0, 0), (0.1, 1), (1.0, 0)]), 0.72, 1.0)), 0.6, 0.2))
s("Enfurece", 1, "brutal")(lambda r, v: sala(r, une((_helice(r, 1.2, [(0, 16), (1.2, 62)], 1100, [(0, 0.3), (0.9, 1), (1.2, 0)]), 0, 0.9), (garganta(r, 1.1, [(0, 100), (0.2, 165), (1.1, 88)], [(0, "e"), (0.3, "a"), (1.1, "e")], 1.6, 0.8, 0.4, 2, 2.8, [(0, 0), (0.06, 1), (1.1, 0)]), 0, 1.0)), 0.6, 0.2))
s("Golpea", 2, "herida")(lambda r, v: une((_helice(r, 0.4, [(0, 62), (0.4, 24)], 1100 + 150 * v) * cae(0.4, 0.13, 0.003), 0, 1.0), (chasquido(r, 0.03, 900, 9000, 0.006), 0, 0.8), (golpe(0.22, 165, 78, 0.05), 0, 0.6), (_fizz(r, 0.3, 0.08), 0, 0.4)))
s("Burbuja_Golpe", 3)(lambda r, v: une((burbuja(0.24, 330 + 45 * v, 250 + 45 * v, 0.055), 0, 1.0), (modal(r, 0.24, 610 + 60 * v, (1, 1.9, 3.1), 0.05, 0.6), 0, 0.5), (_fizz(r, 0.15, 0.05), 0, 0.3)))
s("Burbuja_Rompe", 1, "brutal")(lambda r, v: sala(r, une((chasquido(r, 0.04, 400, 7000, 0.008), 0, 0.9), (golpe(0.4, 210, 62, 0.09), 0, 0.9), (burbuja(0.4, 260, 900, 0.09), 0.01, 0.6), (_fizz(r, 1.0, 0.33), 0.02, 0.9), (burbujas(r, 0.7, [(0, 130), (0.7, 10)], (300, 1600)), 0.03, 0.6)), 0.5, 0.16))
s("Burbuja_Arma", 1)(lambda r, v: une((modal(r, 0.6, 640, (1, 1.9, 3.1), 0.18, 0.6), 0, 0.7), (burbuja(0.6, 190, 430, 0.5) * campana(0.6, 0.15), 0, 0.8), (_fizz(r, 0.7, 0.3), 0, 0.7), (soplo(r, 0.5, [(0, 700), (0.5, 2200)], 0.6, campana(0.5, 0.3)), 0, 0.6)))
s("CargaLatigo", 1, "carga")(lambda r, v: suma(0.55, (_helice(r, 0.55, [(0, 7), (0.55, 34)], 900) * sube(0.55, 1), 0, 1.0), (mojado(r, 0.55, [(0, 400), (0.55, 1000)], 0.7, 45, sube(0.55, 1.2)), 0, 0.5)))
s("Latigo", 3, "fuerte")(lambda r, v: une((soplo(r, 0.16, [(0, 600), (0.16, 3600)], 0.4, sube(0.16, 1.2, 0.01)), 0, 0.7), (chasquido(r, 0.03, 1300, 11000, 0.005), 0.15, 1.0), (_helice(r, 0.3, 38 + 5 * v, 1300) * cae(0.3, 0.1), 0.15, 0.7), (chof(r, 0.25, 900 + 80 * v, 130), 0.15, 0.7)))
s("Entierra", 1, "fuerte")(lambda r, v: une((_helice(r, 0.9, [(0, 44), (0.9, 16)], 600) * campana(0.9, 0.2), 0, 0.9), (mojado(r, 0.9, [(0, 900), (0.9, 220)], 0.8, 45), 0, 0.9), (burbuja(0.9, 240, 70, 0.4), 0, 0.5)))
s("Excava", 1, "carga")(lambda r, v: suma(1.9, (_helice(r, 1.9, [(0, 12), (1.9, 46)], 420) * sube(1.9, 0.9), 0, 0.9), (satura(aire(r, 1.9, (70, 0.6, 1), (240, 0.6, 0.6)) * vaiven(r, 1.9, 18, 0.6), 2.2) * sube(1.9, 0.9), 0, 1.0), (granos(r, 1.9, [(0, 30), (1.9, 240)], (200, 1300), (0.005, 0.02)) * sube(1.9, 0.8), 0, 0.5)))
s("Sale", 2, "brutal")(lambda r, v: une((chof(r, 0.5, 520 + 70 * v, 95), 0, 1.0), (golpe(0.5, 130, 46, 0.12), 0, 0.9), (_helice(r, 0.6, 48, 1000) * cae(0.6, 0.22), 0, 0.7), (burbujas(r, 0.6, [(0, 120), (0.6, 10)], (200, 1300)), 0.02, 0.5)))
s("CargaCrias", 1, "carga")(lambda r, v: suma(0.5, (mojado(r, 0.5, [(0, 350), (0.5, 1100)], 0.7, 38, sube(0.5, 1)), 0, 1.0), (garganta(r, 0.5, [(0, 80), (0.5, 135)], "o", 1.7, 0.5, 0.4, 1, 1.8) * sube(0.5, 1.2), 0, 0.6)))
s("Crias", 2)(lambda r, v: une(*[(burbuja(0.16, r.uniform(280, 380), r.uniform(700, 950), 0.04), 0.12 * i, 0.9) for i in range(3)], *[(chof(r, 0.16, 1100, 200), 0.12 * i, 0.6) for i in range(3)],
    *[(canto(r, 0.14, [(0, 900), (0.05, 1400), (0.14, 1000)], "i", 0.5, 0.1, env=[(0, 0), (0.02, 1), (0.14, 0)]), 0.16 + 0.12 * i, 0.4) for i in range(3)]))
s("Quema", 2)(lambda r, v: une((aire(r, 0.5, ([(0, 5600), (0.5, 3000)], 0.55, 1)) * vaiven(r, 0.5, 48, 0.7) * cae(0.5, 0.16, 0.004), 0, 1.0), (burbujas(r, 0.4, 90, (700, 2300)), 0.02, 0.5), (chof(r, 0.2, 1000, 160), 0, 0.5)))
s("Ulcera_Abre", 2, "fuerte")(lambda r, v: une((chof(r, 0.4, 600, 105), 0, 1.0), (granos(r, 0.3, [(0, 1200), (0.3, 120)], (600, 2600), (0.002, 0.009)) * cae(0.3, 0.13, 0.003), 0, 0.7), (_fizz(r, 0.7, 0.22), 0.05, 0.6)))
s("Chorro_Avisa", 2)(lambda r, v: une((burbujas(r, 0.9, [(0, 15), (0.9, 110)], (160, 900), 0.4) * sube(0.9, 0.8, 0.05), 0, 1.0), (aire(r, 0.9, ([(0, 300), (0.9, 1200)], 0.6, 1)) * sube(0.9, 1.5, 0.05), 0, 0.6)))
s("Chorro", 2, "fuerte")(lambda r, v: une((golpe(0.35, 170, 60, 0.08), 0, 0.7), (aire(r, 1.1, ([(0, 700), (0.08, 2100), (0.8, 1500), (1.1, 500)], 0.9, 1)) * vaiven(r, 1.1, 26, 0.45) * curva([(0, 0), (0.03, 1), (0.75, 0.75), (1.1, 0)], T(1.1)), 0, 1.0), (burbujas(r, 1.1, [(0, 120), (1.1, 25)], (350, 1800)), 0, 0.5)))
s("Muere", 1, "brutal")(lambda r, v: sala(r, une((garganta(r, 1.5, [(0, 95), (0.2, 150), (1.5, 45)], [(0, "e"), (0.3, "a"), (1.5, "u")], 1.8, 0.8, 0.4, 3, 2.6, [(0, 0), (0.06, 1), (1.0, 0.7), (1.5, 0)]), 0, 1.0), (_helice(r, 1.7, [(0, 52), (1.7, 5)], 900, [(0, 1), (1.7, 0.1)]), 0, 0.8),
    (chof(r, 0.6, 430, 85), 1.45, 1.0), (_fizz(r, 1.1, 0.4), 1.5, 0.7)), 0.7, 0.2))

# ============================================================================================================
# C. DIFFICILE (minijefe): cápsulas duras llenas de esporas, como maracas, y dos toxinas que hacen glup.
# ============================================================================================================
s = Jefe("Jefe_CDifficile")


def _maraca(r, d, sacude, f=(2300, 5600), env=None):
    """Esporas sueltas dentro de una cáscara dura."""
    p = (np.cumsum(curva(sacude, T(d), True)) / SR) % 1
    x = granos(r, d, 900, f, (0.0015, 0.005)) * (0.04 + np.exp(-((p - 0.2) / 0.12) ** 2))
    x = x + 0.5 * resuena(x, 780, 5)
    return x if env is None else x * curva(env, T(d))


def _capsula(r, d=0.14, f=950, tau=0.022):
    return une((modal(r, d, f, (1, 1.71, 2.9, 4.4), tau, 0.7, 0.04), 0, 1.0), (chasquido(r, 0.01, 1800, 10000, 0.002), 0, 0.6))


def _glup(r, d=0.3, f=190):
    return une((burbuja(d, f, f * 2.6, d * 0.3), 0, 1.0), (chof(r, d, f * 4, f * 0.8), 0.02, 0.6))


s("Entra", 1, "fuerte")(lambda r, v: sala(r, une((_maraca(r, 1.1, [(0, 5), (1.1, 15)]) * sube(1.1, 0.7), 0, 0.8), *[(_capsula(r, 0.2, 620 + 130 * i, 0.04), 1.05 + 0.09 * i, 0.9) for i in range(4)], (garganta(r, 0.9, [(0, 95), (0.2, 135), (0.9, 80)], [(0, "u"), (0.3, "o"), (0.9, "e")], 1.4, 0.6, 0.3, 2, 2.4, [(0, 0), (0.1, 1), (0.9, 0)]), 1.05, 0.9)), 0.5, 0.16))
s("Enfurece", 1, "brutal")(lambda r, v: sala(r, une((_maraca(r, 1.1, [(0, 11), (1.1, 26)], env=[(0, 1), (0.9, 1), (1.1, 0)]), 0, 0.8), (garganta(r, 1.0, [(0, 125), (0.2, 185), (1.0, 105)], [(0, "e"), (0.25, "a"), (1.0, "e")], 1.35, 0.8, 0.35, 2, 2.8, [(0, 0), (0.06, 1), (1.0, 0)]), 0, 1.0)), 0.5, 0.16))
s("Golpea", 2, "herida")(lambda r, v: une((_capsula(r, 0.28, 560 + 90 * v, 0.055), 0, 1.0), (_maraca(r, 0.4, 14) * cae(0.4, 0.14, 0.003), 0, 0.9), (golpe(0.2, 175, 84, 0.045), 0, 0.6)))
s("CargaDispersa", 1, "carga")(lambda r, v: suma(1.4, (_maraca(r, 1.4, [(0, 4), (1.4, 26)]) * sube(1.4, 0.8), 0, 0.9), (roce(r, 1.4, [(0, 22), (1.4, 130)], (420, 950, 1800), 7, 0.2) * sube(1.4, 1.2), 0, 0.6), (burbuja(1.4, 90, 210, 9) * sube(1.4, 1.4), 0, 0.4)))
s("Dispersa", 1, "brutal")(lambda r, v: une((_capsula(r, 0.3, 520, 0.06), 0, 1.0), (golpe(0.35, 170, 58, 0.08), 0, 0.8), *[(_maraca(r, 0.45, 13 + 2 * i, (2000 + 500 * i, 5000 + 700 * i)) * cae(0.45, 0.2), 0.03 + 0.05 * i, 0.6) for i in range(4)], *[(soplo(r, 0.4, [(0, 500 + 150 * i), (0.4, 1500 + 200 * i)], 0.5), 0.03 + 0.05 * i, 0.45) for i in range(4)]))
s("CargaToxina", 1, "carga")(lambda r, v: suma(0.5, (burbujas(r, 0.5, [(0, 20), (0.5, 90)], (150, 700), 0.5) * sube(0.5, 1), 0, 1.0), (mojado(r, 0.5, [(0, 300), (0.5, 900)], 0.7, 35, sube(0.5, 1.2)), 0, 0.6)))
s("Toxina", 2)(lambda r, v: une((_glup(r, 0.32, (185, 235)[v]), 0, 1.0), (soplo(r, 0.25, [(0, 1500), (0.25, 500)], 0.7, cae(0.25, 0.08)), 0.02, 0.5)))
s("Toxina_Nube", 2)(lambda r, v: une((_glup(r, 0.3, 160 + 30 * v), 0, 0.8), (aire(r, 0.9, ([(0, 900), (0.2, 2400), (0.9, 1300)], 0.7, 1)) * vaiven(r, 0.9, 30, 0.5) * campana(0.9, 0.2), 0.03, 1.0)))
s("Toxina_Quema", 2)(lambda r, v: une((aire(r, 0.45, ([(0, 4600), (0.45, 2500)], 0.6, 1)) * vaiven(r, 0.45, 45, 0.7) * cae(0.45, 0.15, 0.004), 0, 0.9), (burbujas(r, 0.4, 110, (450, 1700)), 0, 0.8)))
s("CargaEsporas", 1, "carga")(lambda r, v: _maraca(r, 0.5, [(0, 8), (0.5, 28)]) * sube(0.5, 0.8))
s("Esporas", 2)(lambda r, v: une((_maraca(r, 0.3, 7) * cae(0.3, 0.12), 0, 0.9), (soplo(r, 0.25, [(0, 600), (0.25, 2200)], 0.5, campana(0.25, 0.3)), 0, 0.6), (_capsula(r, 0.14, 820 + 120 * v), 0, 0.8)))
s("Espora_Cae", 3)(lambda r, v: une(*[(_capsula(r, 0.09, (1500, 1750, 1320)[v] * (1 + 0.05 * i), 0.012), t0, g) for i, (t0, g) in enumerate(((0, 1.0), (0.085, 0.5), (0.135, 0.28)))]))
s("Espora_Rompe", 3)(lambda r, v: une((_capsula(r, 0.12, (1150, 980, 1320)[v], 0.018), 0, 1.0), (granos(r, 0.16, [(0, 700), (0.16, 40)], (1600, 4800), (0.0015, 0.006), modos=MADERA), 0.004, 0.8)))
s("Espora_Germina", 2)(lambda r, v: une((_capsula(r, 0.12, 1000), 0, 0.7), (mojado(r, 0.4, [(0, 500), (0.4, 1500 + 200 * v)], 0.6, 55, campana(0.4, 0.5)), 0.02, 0.9), (burbuja(0.35, 210, 620, 0.12), 0.05, 0.7)))
s("Membrana_Rompe", 2, "fuerte")(lambda r, v: une((granos(r, 0.3, [(0, 900), (0.3, 80)], (500, 2600), (0.002, 0.01)), 0, 0.8), (chof(r, 0.4, 560, 105), 0, 1.0), (_capsula(r, 0.2, 560), 0, 0.6)))
s("Membrana_Crece", 2)(lambda r, v: une((mojado(r, 0.6, [(0, 350), (0.6, 900 + 150 * v)], 0.7, 42, campana(0.6, 0.6)), 0, 1.0), (burbujas(r, 0.6, 45, (250, 900)), 0, 0.5)))
s("Grupo_Avisa", 3)(lambda r, v: une((_maraca(r, 0.4, (15, 18, 13)[v]) * sube(0.4, 0.5, 0.03), 0, 1.0), (_capsula(r, 0.1, 900 + 180 * v), 0.36, 0.5)))
s("Grupo_Embiste", 2)(lambda r, v: une((soplo(r, 0.4, [(0, 400), (0.12, 1500), (0.4, 500)], 0.6, campana(0.4, 0.25)), 0, 0.9), (_maraca(r, 0.4, 21 + 4 * v) * campana(0.4, 0.3), 0, 0.8)))
s("Grupo_Salta", 2)(lambda r, v: une((burbuja(0.2, 170 + 30 * v, 430 + 50 * v, 0.07), 0, 0.9), (_maraca(r, 0.2, 9) * cae(0.2, 0.07), 0, 0.6)))
s("Grupo_Cae", 2)(lambda r, v: une((_capsula(r, 0.18, 520 + 80 * v, 0.04), 0, 0.9), (golpe(0.22, 175, 78, 0.045), 0, 0.8), (_maraca(r, 0.2, 8) * cae(0.2, 0.06), 0.01, 0.5)))
s("Muere", 1, "brutal")(lambda r, v: sala(r, une((garganta(r, 1.2, [(0, 130), (0.15, 175), (1.2, 55)], [(0, "e"), (0.2, "a"), (1.2, "u")], 1.45, 0.8, 0.35, 2, 2.6, [(0, 0), (0.05, 1), (0.8, 0.7), (1.2, 0)]), 0, 0.9), *[(_capsula(r, 0.2, r.uniform(450, 1100), 0.04), 0.4 + 0.13 * i, 0.7) for i in range(6)],
    (granos(r, 1.3, [(0, 40), (0.7, 900), (1.3, 10)], (1700, 5200), (0.0015, 0.006)), 0.45, 0.8), (_glup(r, 0.6, 105), 1.15, 0.9)), 0.6, 0.18))
