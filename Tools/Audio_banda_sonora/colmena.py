"""
LA COLMENA, NAVE DE TUBERCULOSIS (jefa de los Pulmones): NOSOTROS SOMOS MULTITUD (152 BPM, Fa sostenido menor). 80 compases, 2 min 6 s.

No es alguien: son todos. Habla en frases cortas y siempre hay otra voz que repite el final. Aquí pasa lo mismo: una célula de cuatro
notas, y el eco que contesta desde el otro lado. En «La colonia debe expandirse» una célula de cinco notas da vueltas dentro de un compás
de dieciséis y nunca cae en el mismo sitio. Bombardea, se traba y recalcula, fija el blanco. Cuando queda el núcleo al descubierto solo se
oye a uno, y ese uno tiene miedo.
"""
import instrumentos_respiratorio as ir
import numpy as np
from forma_mundos import Motivo, Seccion, escrito, tema
from mesa_mundos import Espacio
from compositor_v7 import A, B, C, M, P, R
from taller import figura
from taller_jefes import acordes, bajo, bateria, capa_de_fondo, jefe, llegadas, partitura, pasan, voz

ESCALA = {6, 8, 9, 11, 1, 2, 4, 7, 5}
FORMA = (
    Seccion("Intruso detectado", "Intro", 4, "F#m F#m G F#m", fuerza=(0.84, 0.95)),
    Seccion("Nosotros", "A", 8, "F#m F#m D E F#m F#m G C#", fuerza=(0.93, 0.97)),
    Seccion("Multitud", "A", 8, "F#m A Bm C# F#m D Bm C#", fuerza=(0.95, 0.99)),
    Seccion("Dispersión", "B", 8, "F#m Em D C# Bm A G C#", fuerza=(0.92, 0.97)),
    Seccion("La colonia debe expandirse", "A", 8, "F#m F#m F#m G A A Bm C#", fuerza=(0.90, 0.99)),
    Seccion("Recalculando", "B", 8, "F#m C F#m C Bm F C# C#", fuerza=(0.92, 0.95)),
    Seccion("Aumentando presión", "Clímax", 8, "F#m D Bm C# F#m A G C#", fuerza=(1.0,)),
    Seccion("El núcleo", "B", 8, "D A Bm F#m G D C# C#", fuerza=(0.87, 0.94), pausa=(7, 8, 16)),
    Seccion("Blanco fijado", "A", 8, "F#m F#m G G A A C# C#", fuerza=(0.92, 1.0), pausa=(7, 8, 16)),
    Seccion("La supervivencia del colectivo", "Clímax", 8, "F#m D E C# Bm D G,C# F#m", fuerza=(1.0,)),
    Seccion("Conexión perdida", "Resolución", 4, "F#m G C# F#m", fuerza=(0.92, 0.84)),
)


def gira(notas, compases, empieza=0):
    """Una célula que da vueltas sin mirar la barra de compás: el acento cae siempre en su primera nota."""
    k, sale = empieza, []
    for _ in range(compases):
        sale.append(" ".join(f"{notas[(k + i) % len(notas)]}/1{'!' if (k + i) % len(notas) == 0 else ''}" for i in range(16)))
        k += 16
    return " | ".join(sale)


CINCO = " | ".join((gira(("F#5", "A5", "C#6", "B5", "G#5"), 3), gira(("G5", "B5", "D6", "C#6", "A5"), 1), gira(("A5", "C#6", "E6", "D6", "B5"), 2), gira(("B5", "D6", "F#6", "E6", "C#6"), 1), "C#6/2! F6/2 G#6/2! F6/2 C#6/2! G#5/2 r/4"))
TEMA = partitura({
    "Intruso detectado": "r/8 F#5/1! F#5/1 A5/1 F#5/1 E5/2! r/2 | r/12 E5/2! r/2 | r/8 G5/1! G5/1 B5/1 G5/1 D5/2! r/2 | F#5/1! F#5/1 r/2 F#5/1! F#5/1 r/2 F#5/1! F#5/1 F#5/1 F#5/1 C#6/2! r/2",
    "Nosotros": "F#5/1! F#5/1 A5/1 F#5/1 E5/3! r/1 C#5/1! C#5/1 E5/1 C#5/1 B4/3! r/1 | F#5/1! F#5/1 A5/1 C#6/1 B5/3! r/1 A5/2! F#5/2 E5/2! r/2 | D5/1! D5/1 F#5/1 A5/1 F#5/3! r/1 D5/1! D5/1 F#5/1 D5/1 A4/3! r/1 | E5/1! E5/1 G#5/1 B5/1 G#5/3! r/1 B5/2! G#5/2 E5/2! r/2"
                " | F#5/1! F#5/1 A5/1 F#5/1 C#6/3! r/1 F#5/1! F#5/1 A5/1 F#5/1 E6/3! r/1 | C#6/2! A5/2 F#5/2! A5/2 C#6/2! E6/2 C#6/2! r/2 | D6/1! D6/1 B5/1 G5/1 D6/3! r/1 B5/1! B5/1 G5/1 D5/1 G5/3! r/1 | C#6/2! G#5/2 F5/2! G#5/2 C#5/4! r/4",
    "Multitud": "C#6/4! F#5/2 A5/2 C#6/4! E6/4 | E6/2! A5/2 C#6/4! r/2 A5/2 E5/2 A5/2 | D6/4! F#5/2 B5/2 D6/4! F#6/4 | F6/2! G#5/2 C#6/4! r/2 C#6/2 G#5/2 C#6/2 | F#6/4! C#6/2 A5/2 F#6/4! A5/2 C#6/2 | D6/2! F#6/2 D6/2 A5/2 F#5/4! A5/4 | B5/2! D6/2 F#6/2! D6/2 B5/2! D6/2 F#6/2! D6/2 | F6/3! C#6/3! G#5/2! C#6/4! r/4",
    "Dispersión": "C#6/2! A5/2 F#5/2 C#5/2 F#4/4! r/4 | r/4 B5/2! G5/2 E5/2 B4/2 E4/4! | A5/2! F#5/2 D5/2 A4/2 D4/4! r/4 | r/4 G#5/2! F5/2 C#5/2 G#4/2 C#4/4! | F#5/1! D5/1 B4/2 F#5/1! D5/1 B4/2 F#5/1! D5/1 B4/2 F#4/2! r/2 | E5/1! C#5/1 A4/2 E5/1! C#5/1 A4/2 E5/1! C#5/1 A4/2 E4/2! r/2"
                  " | B5/2! G5/2 D5/2! G5/2 B5/2! D6/2 G6/2! D6/2 | F6/2! C#6/2 G#5/2! C#6/2 F5/2! C#5/2 r/4",
    "La colonia debe expandirse": CINCO,
    "Recalculando": "F#5/1! F#5/1 r/2 F#5/1! r/3 A5/1! C#6/1 r/6 | C6/1! C6/1 r/2 C6/1! r/3 E6/1! G5/1 r/6 | F#5/1! C#6/1 A5/1 r/1 F#5/1! C#6/1 A5/1 r/1 C#6/1! F#6/1 r/2 C#6/1! r/3 | C5/1! G5/1 E5/1 r/1 C5/1! G5/1 E5/1 r/1 G5/1! C6/1 r/2 C6/1! r/3 | B5/3! r/1 B5/3! r/1 F#5/2! r/2 D5/2! r/2 | F5/3! r/1 A5/3! r/1 C6/2! r/2 F6/2! r/2"
                    " | C#5/1! F5/1 G#5/1 C#6/1 F5/1! G#5/1 C#6/1 F6/1 G#5/1! C#6/1 F6/1 G#6/1 F6/1! C#6/1 G#5/1 F5/1 | C#6/1! C#6/1 C#6/1 C#6/1 r/4 C#6/1! C#6/1 r/6",
    "Aumentando presión": "F#5/1! F#5/1 A5/1 F#5/1 C#6/4! F#5/1! F#5/1 A5/1 F#5/1 E6/4! | D6/3! A5/1 F#5/4! A5/2! D6/2 F#6/4! | B5/1! B5/1 D6/1 B5/1 F#6/4! B5/1! B5/1 D6/1 B5/1 D6/4! | C#6/3! G#5/1 F5/4! G#5/2! C#6/2 F6/4! | F#6/3! C#6/1 A5/2! C#6/2 F#6/3! C#6/1 A5/2! F#5/2 | E6/3! C#6/1 E6/2! A5/2 C#6/3! A5/1 C#6/2! E5/2"
                          " | D6/3! B5/1 G5/2! B5/2 D6/3! B5/1 G5/2! D5/2 | C#6/2! F6/2 G#5/2! C#6/2 F5/2! G#5/2 C#5/2! r/2",
    "El núcleo": "F#5/6! A5/2 D6/8 | C#6/6! B5/2 A5/8 | B5/6! D6/2 F#6/6 E6/2 | C#6/10! r/6 | B5/6! A5/2 G5/4 B5/4 | A5/6! G5/2 F#5/4 D5/4 | F5/4! G#5/4 C#6/4! F6/4 | G#6/4! F6/2 C#6/2 r/8",
    "Blanco fijado": "F#5/2! r/6 F#5/2! r/6 | F#5/2! r/2 F#5/2! r/2 A5/2! r/2 F#5/2! r/2 | G5/2! r/6 G5/2! r/2 B5/2! r/2 | G5/2! r/2 G5/2! r/2 B5/2! r/2 D6/2! r/2 | A5/2! A5/2 C#6/2! A5/2 A5/2! A5/2 E6/2! C#6/2 | A5/1! A5/1 A5/1 A5/1 C#6/2! E6/2 A5/1! A5/1 A5/1 A5/1 E6/2! C#6/2"
                     " | C#6/1! C#6/1 C#6/1 C#6/1 C#6/1! C#6/1 C#6/1 C#6/1 F6/1! F6/1 F6/1 F6/1 F6/1! F6/1 F6/1 F6/1 | G#6/1! G#6/1 G#6/1 G#6/1 G#6/1! G#6/1 G#6/1 G#6/1 r/8",
    "La supervivencia del colectivo": "C#6/1! C#6/1 F#6/1 C#6/1 A5/2! C#6/2 F#6/3! E6/1 C#6/2! A5/2 | D6/1! D6/1 F#6/1 D6/1 A5/2! D6/2 F#6/3! E6/1 D6/2! A5/2 | E6/1! E6/1 G#6/1 E6/1 B5/2! E6/2 G#6/3! F#6/1 E6/2! B5/2 | F6/2! G#6/2 F6/2! C#6/2 G#5/2! C#6/2 F6/4! | F#6/3! D6/1 B5/2! D6/2 F#6/3! D6/1 B5/2! F#5/2"
                                      " | A5/2! D6/2 F#6/2! A5/2 D6/2! F#6/2 D6/2! A5/2 | B5/2! D6/2 G6/2! D6/2 F6/2! C#6/2 G#5/2! C#6/2 | F#6/2! r/2 C#6/2! r/2 F#5/4! r/4",
    "Conexión perdida": "F#5/1! F#5/1 A5/1 F#5/1 E5/3! r/9 | r/4 D5/1! D5/1 B4/1 D5/1 r/8 | r/8 G#4/1! G#4/1 r/6 | r/12 F#4/2! r/2",
})
ECO = partitura({   # siempre hay otra voz que repite el final
    "Intruso detectado": "r/16 | r/16 | r/14 D5/2 | r/16", "Nosotros": "r/6 F#5/1! E5/1 r/6 C#5/1! B4/1 | r/6 C#6/1! B5/1 r/6 F#5/1! E5/1 | r/6 A5/1! F#5/1 r/6 D5/1! A4/1 | r/6 B5/1! G#5/1 r/6 G#5/1! E5/1 | r/6 F#5/1! C#6/1 r/6 F#5/1! E6/1 | r/14 E6/1! C#6/1 | r/6 G5/1! D6/1 r/6 D5/1! G5/1 | r/12 G#5/1! F5/1 C#5/1 r/1",
    "Multitud": "F#5/1! A5/1 C#6/1 A5/1 r/4 F#5/1! A5/1 C#6/1 A5/1 r/4 | r/4 E5/1! A5/1 C#6/1 A5/1 E5/1! A5/1 C#6/1 A5/1 r/4 | F#5/1! B5/1 D6/1 B5/1 r/4 F#5/1! B5/1 D6/1 B5/1 r/4 | r/4 G#5/1! C#6/1 F6/1 C#6/1 G#5/1! C#6/1 F6/1 C#6/1 r/4 | A5/1! C#6/1 F#6/1 C#6/1 r/4 A5/1! C#6/1 F#6/1 C#6/1 r/4 | r/8 A5/1! D6/1 F#6/1 D6/1 A5/1! F#5/1 D5/2 | D5/1! F#5/1 B5/1 F#5/1 D5/1! F#5/1 B5/1 F#5/1 D5/1! F#5/1 B5/1 F#5/1 D5/1! F#5/1 B5/1 F#5/1 | r/12 F5/1! G#5/1 C#6/2",
    "La colonia debe expandirse": " | ".join((gira(("C#5", "F#5", "A5"), 3), gira(("D5", "G5", "B5"), 1), gira(("E5", "A5", "C#6"), 2), gira(("F#5", "B5", "D6"), 1), "F5/2! G#5/2 C#6/2! G#5/2 F5/2! C#5/2 r/4")),
    "Recalculando": "r/12 C#6/1! C#6/1 r/2 | r/12 G5/1! G5/1 r/2 | r/14 C#6/1! C#6/1 | r/14 C6/1! C6/1 | r/3 B5/1! r/3 B5/1! r/2 F#5/2! r/2 D5/2! | r/3 F5/1! r/3 A5/1! r/2 C6/2! r/2 F6/2! | r/16 | r/6 C#6/1! C#6/1 r/4 C#6/1! C#6/1 r/2",
    "El núcleo": "r/16 | r/16 | r/16 | r/12 C#6/1! C#6/1 r/2 | r/16 | r/16 | r/16 | r/16", "Blanco fijado": "r/4 F#5/2! r/6 F#5/2! r/2 | r/2 F#5/1! r/3 F#5/1! r/3 A5/1! r/3 F#5/1! r/1 | r/4 G5/2! r/6 B5/2! r/2 | r/2 G5/1! r/3 G5/1! r/3 B5/1! r/3 D6/1! r/1 | r/16 | r/16 | r/16 | r/16",
    "Conexión perdida": "r/7 F#5/1! E5/1 r/7 | r/9 B4/1! D5/1 r/5 | r/12 G#4/1! G#4/1 r/2 | r/16"})
NAVE = partitura({   # la sirena de la nave
    "Intruso detectado": "F#2/12! r/4 | r/16 | G2/12! r/4 | r/8 F#2/8!", "Nosotros": "F#2/4! r/12 | r/12 F#2/4! | D3/4! r/12 | r/12 E3/4! | F#2/4! r/12 | r/12 F#2/4! | G2/6! r/10 | C#3/4! r/4 C#3/4! r/4", "Multitud": "F#2/8! F#3/8! | A2/8! E3/8! | B2/8! F#3/8! | C#3/8! G#3/8! | F#2/3! F#2/3! A2/2! C#3/8! | D3/3! D3/3! F#3/2! A3/8! | B2/3! B2/3! D3/2! F#3/8! | C#3/4! F3/4! G#3/4! r/4",
    "Dispersión": "r/8 F#2/4! r/4 | r/12 E2/4! | r/8 D3/4! r/4 | r/12 C#3/4! | B2/2! r/2 B2/2! r/2 B2/2! r/2 F#3/2! r/2 | A2/2! r/2 A2/2! r/2 A2/2! r/2 E3/2! r/2 | G2/8! D3/8! | C#3/8! G#3/4! r/4", "La colonia debe expandirse": "F#2/16! | r/16 | F#2/8! C#3/8! | G2/16! | A2/8! E3/8! | r/8 A2/8! | B2/8! F#3/8! | C#3/4! F3/4! G#3/4! r/4",
    "Recalculando": "F#2/2! r/14 | C3/2! r/14 | F#2/2! r/6 F#2/2! r/6 | C3/2! r/6 C3/2! r/6 | B2/4! B2/4! F#3/4! D3/4! | F3/4! F3/4! C3/4! A2/4! | C#3/8! G#2/8! | C#3/4! r/4 C#3/2! r/6", "Aumentando presión": "F#2/6! F#2/2! A2/4! C#3/4! | D3/6! D3/2! F#3/4! A3/4! | B2/6! B2/2! D3/4! F#3/4! | C#3/6! C#3/2! F3/4! G#3/4! | F#2/3! C#3/3! F#3/2! F#2/3! C#3/3! A2/2! | A2/3! E3/3! A3/2! A2/3! E3/3! C#3/2! | G2/3! D3/3! G3/2! G2/3! D3/3! B2/2! | C#3/4! G#3/4! F3/4! C#3/2! r/2",
    "El núcleo": "D3/6! r/10 | r/16 | B2/6! r/10 | r/8 F#2/6! r/2 | G2/6! r/10 | D3/6! r/10 | C#3/8! C#3/8! | C#3/4! C#3/4! r/8", "Blanco fijado": "F#2/4! r/12 | F#2/4! r/4 F#2/4! r/4 | G2/4! r/12 | G2/4! r/4 G2/4! r/4 | A2/4! E3/4! A2/4! E3/4! | A2/4! E3/4! A3/4! E3/4! | C#3/2! C#3/2 C#3/2! C#3/2 F3/2! F3/2 F3/2! F3/2 | G#3/2! G#3/2 G#3/2! G#3/2 r/8",
    "La supervivencia del colectivo": "F#2/2! C#3/2 F#3/4! C#3/4! A2/4! | D3/2! A3/2 F#3/4! D3/4! A2/4! | E3/2! B3/2 G#3/4! E3/4! B2/4! | C#3/3! C#3/3! F3/2! G#3/4! F3/4! | B2/2! F#3/2 D3/4! B2/4! F#3/4! | D3/2! A3/2 F#3/4! D3/4! A3/4! | G2/4! D3/4! C#3/4! G#3/4! | F#2/4! C#3/4! F#2/4! r/4", "Conexión perdida": "F#2/8! r/8 | r/8 G2/6! r/2 | C#3/6! r/10 | r/8 F#2/6! r/2"})

BAJO = {
    "Intruso detectado": "R............... ........R....... R............... R.r.R.r.R.r.R.r.", "Nosotros": ".rr..rr..rr..rrr .rr..rr.V.v.R.r. .rr..rr..rr..rrr .rr..rr.V.v.T.t. .rr..rr..rr..vvv R.r.V.v.O.o.V.v. .rr..rr..rr..rrr R.r.V.v.R.......", "Multitud": ".rrr.rrr.rrr.rrr .rrr.rrr.vvv.ttt .rrr.rrr.rrr.rrr .rrr.rrr.vvv.ttt .rrr.rrr.rrr.rrr .rrr.rrr.vvv.ooo .rr..rr..tt..vv. R..R..V.R.......",
    "Dispersión": "........R.r.R.r. ............R.r. ........R.r.R.r. ............R.r. R.r.R.r.R.r.V.v. R.r.R.r.R.r.V.v. R.R.V.V.R.R.T.T. R.R.V.V.O.......", "La colonia debe expandirse": "R............... R.......R....... R...R...R...R... R...R...R...R.r. .rr..rr..rr..rr. .rr..rr..vv..vv. .rrr.rrr.vvv.ttt R.r.V.v.R.......",
    "Recalculando": "R.r....R........ R.r....R........ R...R...R.r.R... R...R...R.r.R... R..rR..rV...T... R..rT..tV...O... RrrrTtttVvvvTttt R.r.....R.......", "Aumentando presión": ".rrr.rrr.vvv.rrr .rrr.rrr.vvv.ttt .rrr.rrr.vvv.rrr .rrr.rrr.ttt.vvv RrrOrrVrRrrOrrTr RrrOrrVrRrrOrrTr RrrOrrVrRrrOrrTr R.R.V.V.R.R.....",
    "El núcleo": "R............... ........R....... R............... ........R....... R.......R....... R.......R....... R...R...R...R... R.r.R.r.........", "Blanco fijado": "R............... R.......R....... R............... R.......R...R... R.r.R.r.R.r.R.r. RrrrR.r.RrrrR.r. RrrrRrrrTtttTttt VvvvVvvv........",
    "La supervivencia del colectivo": "RrrrOrrrRrrrVvvv RrrrOrrrRrrrVvvv RrrrOrrrRrrrVvvv R.rrT.ttV.vvO.oo RrrOrrVrRrrOrrTr RrrOrrVrRrrOrrTr R.v.O.v.R.v.O.v. R...V...R.......", "Conexión perdida": "R.r.....R....... ....R........... R............... ............R...",
}
RITMO = bateria({
    "bombo_seco": {"Intruso detectado": "X............... ........X....... X............... X...X...X...XXXX", "Nosotros": "X...X...X...X... X...X...X..X..X. X...X...X...X... X...X...X.X...X. X...X...X...X... X..X..X.X..X..X. X...X...X...X... X...X...X.......", "Multitud": "X...X...X...X... X...X...X..X..X. X...X...X...X... X...X..X..X..X.. X...X...X...X... X..X..X.X...X... X.X.X.X.X.X.X.X. X..X..X.X.......",
                   "Dispersión": "........X....... ............X... ........X..X.... ............X..X X..xX..xX..xX... X..xX..xX..xX.X. X.......X....... X...X...X.X.....", "La colonia debe expandirse": ". X............... X.......X....... X.......X...X... X...X...X...X... X...X...X..X..X. X..X..X.X..X..X. X.X.X.X.X.......", "Recalculando": "X.X....X........ X.X....X.....X.. X...X...X.X.X... X...X...X.X.X... X..XX..XX...X... X..XX..XX...X.X. X...X...X...X... X.X.....X.......",
                   "Aumentando presión": "X...X...X...X... X..XX...X..XX... X...X...X...X... X..XX...X.X.X.X. X..X..X.X..X..X. X..X..X.X..X..X. X..X..X.X..X..X. X.X.X.X.X.......", "Blanco fijado": "X............... X.......X....... X............... X.......X...X... X...X...X...X... X...X...X...X... X.X.X.X.X.X.X.X. XXXXXXXX........", "La supervivencia del colectivo": "X...X...X...X... X...X...X..XX... X...X...X...X... X..X..X.X..X..X. X..XX..XX..XX..X X.X.X...X.X.X... X.X.X.X.X.X.X.X. X...X...X.......",
                   "El núcleo": ". . . . X............... ........X....... X...X...X...X... X.X.X.X.........", "Conexión perdida": "X............... ....X........... ........X....... ."},
    "caja_dura": {"Nosotros": "....X.......X... ....X.......X..x ....X.......X... ....X.......X.XX ....X.......X... ......X.X.....X. ....X.......X... ....X...XXXX....", "Multitud": "....X.......X... ....X.......X..x ....X.......X... ....X....X..X.X. ....X.......X... ......X...X.X... .x.X.x.X.x.X.x.X ........XXXXXXXX", "Dispersión": ". . ............X..X . ....X.......X... ....X.......X.XX ....X.......X... ....X...XXXX....", "Recalculando": "......X......... ......X......X.. ..X...X.....X... ..X...X.....X... ....X.......X..X ....X.......X.XX ..X...X...X...X. ....X...........",
                  "Aumentando presión": "....X.......X... ....X..X....X... ....X.......X... ....X..X..X.XXXX ....X..X....X..X ....X..X....X..X ..X..X..X..X..X. ........XXXXXXXX", "La supervivencia del colectivo": "....X.......X... ....X.......X..x ....X.......X... ..X...X...X...XX ....X..x....X..x ...X...X...X...X .X.X.X.X.X.X.X.X ....X...XXXX....", "La colonia debe expandirse": ". . . ............X... ....X.......X... ....X.......X..x ..X..X....X..X.. ....X...XXXX....", "Blanco fijado": ". . . . ....X.......X... ....X.......X... ....X...X...X.X. ."},
    "charles": {"Nosotros": "..x...x...x...x. ..x...x...x...x. . ..x...x...x...x. ..xx..xx..xx..xx . ..x...x...x...x. .", "Multitud": "..xx..xx..xx..xx . ..xx..xx..xx..xx . xxxxxxxxxxxxxxxx . x.x.x.x.x.x.x.x. .", "La colonia debe expandirse": ". ..x...x...x...x. . ..x...x...x...x. xxxxxxxxxxxxxxxx xxxxxxxxxxxxxxxx . .", "Aumentando presión": "x.xxx.xxx.xxx.xx . x.xxx.xxx.xxx.xx . xxxxxxxxxxxxxxxx xxxxxxxxxxxxxxxx . .", "La supervivencia del colectivo": "x.xxx.xxx.xxx.xx . x.xxx.xxx.xxx.xx . xxxxxxxxxxxxxxxx . . ."},
    "válvulas": {"Intruso detectado": "............x.x. . ............x.x. x.x.x.x.x.x.x.x.", "Dispersión": "x..x..x......... ....x..x..x..... x..x..x......... ....x..x..x..... . . x...x...x...x... .", "El núcleo": "............x... . ............x... . ....x.......x... ....x.......x... x...x...x...x... .", "Conexión perdida": "........x..x.... . ....x........... ."},
    "fallos": {"Recalculando": "....X.....X..... ...X......X..X.. .......X........ .......X........X . . ............XXXX .....X.....X.X.X", "Nosotros": ". ............X... . . . ............X... . .", "Conexión perdida": "......X...X..... ........X.....X. ...X........X... X...............", "La colonia debe expandirse": ". ...........X.... . .....X.......... . . . ."},
    "bocanadas": {"Dispersión": "........X....... ............X... ........X....... ............X... . . . .", "El núcleo": "........X....... . ........X....... . ........X....... ........X....... . ."}, "platos": {"Nosotros": "1000 . . . 1000 . . .", "Multitud": "1000 . . . 1000 . . 1000", "Aumentando presión": "1000 0010 1000 . 1000 1000 1000 .", "La supervivencia del colectivo": "1000 1000 1000 0010 1000 1000 1010 0010", "La colonia debe expandirse": ". . . . 1000 . 1000 .", "Dispersión": "0010 0001 0010 0001 1000 . 1000 ."},
    "toms": {"Dispersión": "........X.X.X... ............X.X. ........X.X.X... . . . X.X.X.X.x.x.x.x. .", "Aumentando presión": ". ..........X.X.X. . . . . . XXXXXXXX........", "Blanco fijado": ". ........X....... . ........X...X... X.......X....... X.....X.X.....X. XxxxXxxxXxxxXxxx ."}, "latido": {"El núcleo": "X..x............ X..x............ X..x............ X..x............ X..x....X..x.... X..x....X..x.... X..xX..xX..xX..x X..xX..x........"},
})

FICHA = jefe(
    nombre="Respiratorio_Colmena", titulo="Nosotros somos multitud", idea="una nave que piensa con miles de cabezas: nunca habla una sola y siempre hay otra que repite el final", bpm=152, tonica=6, escala=ESCALA, forma=FORMA, tema=TEMA,
    protagonistas=(
        voz("enjambre", "enjambre", tema("Intruso detectado", "Nosotros", "Blanco fijado", "La supervivencia del colectivo", "Conexión perdida"), tema=True, vel=0.86, puerta=0.86), voz("trompetas", "trompeta", tema("Multitud", "Aumentando presión"), tema=True), voz("célula", "arpegiador", tema("Dispersión", "La colonia debe expandirse", "Recalculando"), tema=True, vel=0.88, puerta=0.8),
        voz("uno solo", "flauta", tema("El núcleo"), tema=True), voz("eco", "arpegiador", escrito(ECO), vel=0.84, puerta=0.7), voz("enjambre que dobla", "enjambre", tema("Multitud", "Aumentando presión"), g=0.9, vel=0.84), voz("trompetas que doblan", "trompeta", tema("La supervivencia del colectivo", octava=-1)),
        bajo("bajo que rueda", "bajo que rueda", BAJO, 30, ESCALA, vel=0.9, puerta=0.85), bajo("sub", "sub", {k: BAJO[k] for k in ("Intruso detectado", "Dispersión", "El núcleo", "Blanco fijado", "Aumentando presión", "Conexión perdida")}, 30, ESCALA),
    ),
    secundarios=(
        acordes("panal", "enjambre", {"Intruso detectado": figura("*---------------", v=0.45), "Nosotros": figura("*-------........", "........*-------", v=0.55), "Multitud": figura("*-*---*-*-*---*-", "*---*---*---*---", v=0.66), "La colonia debe expandirse": None, "Aumentando presión": figura("*---*---*---*---", "*-*---*-*-*---*-", v=0.7), "La supervivencia del colectivo": figura("*---*---*---*---", v=0.72), "Blanco fijado": figura("*---............", "*---....*---....", v=0.6), "Conexión perdida": figura("*-------........", v=0.45), "Dispersión": figura("*-------........", "................", v=0.55)}, entre=(54, 72), vel=0.55, abre=0.55),
        acordes("pulmón", "cuerdas largas", {"El núcleo": None, "Aumentando presión": None, "La supervivencia del colectivo": None, "Recalculando": figura("*-..............", "*-..............", "*---*---........", "*---*---........", "*-------*-------", v=0.6)}, entre=(52, 71), vel=0.62, abre=0.5),
        acordes("circuitos", "arpegiador", {"El núcleo": figura("0...1...2...1...", "..0...1...2.....", v=0.55), "Blanco fijado": figura("................", "..0.1.2.1.0.1.2.", "................", "0.1.2.1.0.1.2.1.", "0120120120120120", "2102102102102102", "................", v=0.6), "Intruso detectado": figura("0..1..2..1..0...", "................", v=0.5), "Conexión perdida": figura("0..1..2.........", "................", v=0.5)}, entre=(66, 84), abre=0.5),
        voz("la nave", "sirena de nave", escrito(NAVE), vel=0.92, puerta=0.92), voz("la nave", "trombones", escrito(NAVE, octava=1), g=0.45, vel=0.9, puerta=0.85),
    ),
    percusion=RITMO, motivo=Motivo((0, 1, 2, 3, 4), (1, 1, 1, 1, 3), "R! R 3 R 7!"),
    ambiente=(
        capa_de_fondo("los motores", "motores", lambda c: ir.corrientes(c.p.n, 19, 12) + 0.35 * np.stack([np.sin(2 * np.pi * 46.25 * np.arange(c.p.n) / 44100)] * 2, 1).astype("float32") * 0.05, 0.6),
        pasan("la nave vigila", "lejos", {
            "Intruso detectado": "0.0 radar .9 0 | 1.0 radar .9 0 | 2.0 radar .9 0 | 3.0 alarma .5 0", "Nosotros": "0.12 radar .6 .5 | 2.8 dron .6 -.5 | 4.12 radar .6 -.5 | 6.8 dron .6 .5", "Multitud": "1.8 dron .7 .5 | 3.8 dron .7 -.5 | 5.8 dron .7 .5", "Dispersión": "0.0 bala .6 -.6 | 1.4 bala .6 .6 | 2.0 bala .6 -.6 | 3.4 bala .6 .6 | 4.0 dron .7 0 | 6.0 dron .7 0",
            "La colonia debe expandirse": "0.0 radar .7 0 | 1.8 dron .6 -.5 | 2.8 dron .6 .5 | 3.8 dron .7 -.5 | 4.8 dron .7 .5 | 5.8 dron .7 0", "Recalculando": "0.8 glitch .7 .5 | 1.8 glitch .7 -.5 | 2.14 radar .6 0 | 3.14 glitch .7 .5 | 4.8 alarma .4 0 | 7.4 radar .7 0", "Aumentando presión": "0.0 dron .6 -.5 | 4.0 dron .6 .5",
            "El núcleo": "0.8 soplo .7 0 | 2.8 soplo .7 0 | 4.8 soplo .7 0 | 6.0 radar .6 0", "Blanco fijado": "0.4 radar .8 0 | 2.4 radar .8 0 | 5.0 alarma .5 0", "La supervivencia del colectivo": "0.0 alarma .4 0 | 4.0 dron .6 0", "Conexión perdida": "0.8 glitch .7 .4 | 1.12 radar .7 0 | 2.12 glitch .6 -.4 | 3.4 radar .5 0"}),
        *bateria({"válvulas:obreras": {"Intruso detectado": "9090 0909 9090 aaaa", "Nosotros": "a9a9 a9a9 a9a9 aaaa a9a9 bcb9 a9a9 9900", "Multitud": "7a7a 7a7a 7a7a bcbc 7a7a bcbc 7777 9900", "Dispersión": "bb00 0bb0 bb00 0bb0 b9b9 b9b9 aaaa 9900", "La colonia debe expandirse": "x....x....x....x ....x....x....x. ...x....x....x.. ..x....x....x... x..x..x..x..x..x ..x..x..x..x..x. x.x.x.x.x.x.x.x. aa00", "Recalculando": "j00j j00j jj0j jj0j b0b0 b0b0 7777 j000",
                                                  "Aumentando presión": "7a7a 7a7a 7a7a aaaa bcbc bcbc bcbc 9900", "El núcleo": "9000 0090 9000 0090 9090 9090 9999 aa00", "Blanco fijado": "9000 9090 9000 9099 aaaa a7a7 7777 7700", "La supervivencia del colectivo": "7a7a 7a7a 7a7a bcbc 7777 a7a7 7777 9900", "Conexión perdida": "j000 0j00 00j0 9000"}}),
    ),
    climax=llegadas({
        "Intruso detectado": "- > hondo:30 .42", "Nosotros": "plato 8 .3 > hondo:30 .45 + plato .4", "Multitud": "soplo 12 .4 > hondo:30 .46 + platos .4", "Dispersión": "misil 14 .42 > hondo:26 .45 + embolo .5", "La colonia debe expandirse": "- > hondo:30 .4", "Recalculando": "- > hondo:30 .4 + descarga .35",
        "Aumentando presión": "misil 20 .5 > hondo:30 .56 + platos .5 + lamina .35 > caja_dura x...x...x.x.xxxx .35", "El núcleo": "- > hondo:26 .46 + descarga .4 + zambullida .3", "Blanco fijado": "plato 6 .25 8 > hondo:30 .42", "La supervivencia del colectivo": "misil 24 .55 > hondo:30 .6 + platos .55 + embolo .7 + descarga .4", "Conexión perdida": "- > hondo:30 .46 + descarga .4"}),
    mesa_="""
        M enjambre 0 enjambre tema hueco=260-10500
        M trompetas 0 trompeta tema hueco=240-13000 eco=-22
        M célula 0 lead tema hueco=240-11500 eco=-16
        M uno_solo 0 flauta tema sala=-7 eco=-12
        M eco -4.5 arpegio pan=.55 eco=-14 cede=2
        M enjambre_que_dobla -4.5 enjambre pan=-.25 cede=2
        M trompetas_que_doblan -1.5 trompeta pan=.2 cede=2
        B bajo_que_rueda 0 bajo hueco=38-3400
        B sub -4 sub
        R panal -6.5 enjambre hueco=180-5500 ancho=1.5 cede=4 eco=no
        R pulmón -5.5 cuerdas
        R circuitos -7 arpegio
        C la_nave 0 nave
        C llegadas 0 llegadas
        P charles -11 agudos hueco=3500-12000 pan=.2
        P platos -4.5 platos hueco=800-11500
        P caja_dura -1.5 caja hueco=150-10000
        P válvulas -9 metal hueco=900-10500 sala=-20
        A motores -9 textura hueco=40-8000
        A lejos -3.5 lejos sala=-7
        A obreras -8 golpes_lejanos hueco=700-11000
    """,
    espacio=Espacio(salas={A: (3.0, 6000), R: (2.0, 6500), M: (1.6, 7500), B: (0.4, 1500), P: (0.8, 8500), C: (1.8, 6000)}, resonancias=((370, 0.28, 1), (740, 0.24, 1)), eco=3, bombeo=0.09),
    cortes={("Nosotros", 7): "############....", ("Multitud", 7): "############....", ("Aumentando presión", 7): "##############..", ("La supervivencia del colectivo", 7): "############...."},
)
