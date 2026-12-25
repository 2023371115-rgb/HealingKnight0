"""
EL ABSCESO, EL PARANOICO (jefe de las Amígdalas): ¿QUIÉN ESTÁ AHÍ? (144 BPM, Si menor). 72 compases, 2 min.

Una bolsa cerrada que solo quiere que la dejen en paz. Su tema tiembla: dos notas pegadas que no se atreven a separarse, un silencio, otro
temblor. Afuera, la orden de los caballeros toca a la puerta: toc, toc, toc. Se canta una nana para calmarse, contiene la respiración, y
cuando los anticuerpos lo marcan entra en pánico. Las trompetas de la orden lo rodean; él, al final, sigue diciendo que no quería nada.
"""
import instrumentos_respiratorio as ir
from forma_mundos import Motivo, Seccion, escrito, tema
from mesa_mundos import Espacio
from compositor_v7 import A, B, C, M, P, R
from taller import figura
from taller_jefes import acordes, bajo, bateria, capa_de_fondo, jefe, llegadas, partitura, pasan, voz

ESCALA = {11, 1, 2, 4, 6, 7, 9, 10, 0}
T = "1.3333334"
FORMA = (
    Seccion("¿Quién está ahí?", "Intro", 4, "Bm Bm C F#", fuerza=(0.84, 0.95)),
    Seccion("No entren", "A", 8, "Bm Bm G F# Bm C F# Bm", fuerza=(0.92, 0.96)),
    Seccion("Tocan a la puerta", "A", 8, "Bm F# Bm F# Em Bm C F#", fuerza=(0.92, 0.98)),
    Seccion("Mi escondite", "B", 8, "D A Bm F#m G D Em F#", fuerza=(0.88, 0.93)),
    Seccion("Me encontraron", "Clímax", 8, "Bm G Em F# Bm D C F#", fuerza=(1.0,)),
    Seccion("No pueden verme", "B", 8, "Bm A#dim Bm A#dim Em C#dim F# F#", fuerza=(0.87, 0.97), pausa=(7, 8, 16)),
    Seccion("Dejen de fabricar esas cosas", "A", 8, "Bm Bm C C D D F# F#", fuerza=(0.94, 0.99)),
    Seccion("Marcado", "Clímax", 8, "Bm G D A Bm G Em,F# Bm", fuerza=(1.0,)),
    Seccion("Explosiones no", "Clímax", 8, "Em Bm C F# Em Bm C,F# Bm", fuerza=(1.0,)),
    Seccion("Solo quería estar tranquilo", "Resolución", 4, "Bm G F# Bm", fuerza=(0.92, 0.84)),
)

TEMA = partitura({
    "¿Quién está ahí?": "r/8 F#4/1! G4/1 F#4/1 G4/1 F#4/2! r/2 | r/12 D4/1! C#4/1 B3/2 | r/8 G4/1! A4/1 G4/1 A4/1 E4/2! r/2 | C#4/2! r/2 E4/2! r/2 F#4/1! G4/1 F#4/1 G4/1 A#4/2! r/2",
    "No entren": "F#4/1! G4/1 F#4/1 G4/1 F#4/2! r/2 D4/1! C#4/1 D4/1 C#4/1 B3/2! r/2 | r/4 F#4/1! G4/1 F#4/1 D4/1 E4/2! r/2 B3/2! r/2 | G4/1! A4/1 G4/1 A4/1 G4/2! r/2 D4/1! E4/1 D4/1 E4/1 B3/2! r/2 | A#3/2! C#4/2 F#4/2! E4/2 C#4/4! r/4"
                 " | B4/1! C#5/1 B4/1 C#5/1 B4/2! r/2 F#4/1! G4/1 F#4/1 G4/1 D4/2! r/2 | C5/1! B4/1 C5/1 B4/1 G4/2! r/2 E4/1! G4/1 C5/1 G4/1 C5/2! r/2 | C#5/3! A#4/1 F#4/2 r/2 E4/3! C#4/1 A#3/2 r/2 | B3/2! r/2 B3/1! B3/1 r/2 F#4/2! r/2 B4/2! r/2",
    "Tocan a la puerta": "r/8 D5/1! C#5/1 D5/1 E5/1 F#5/2! r/2 | r/8 C#5/1! B4/1 C#5/1 E5/1 A#4/2! r/2 | r/8 F#5/1! E5/1 F#5/1 G5/1 B5/2! r/2 | r/8 A#5/1! G5/1 F#5/1 E5/1 C#5/2! r/2 | E5/2! G5/2 B5/2! G5/2 E5/1! F#5/1 G5/1 F#5/1 E5/2! r/2"
                         " | D5/2! F#5/2 B5/2! F#5/2 D5/1! E5/1 F#5/1 E5/1 D5/2! r/2 | C5/2! E5/2 G5/2! E5/2 C6/3! G5/1 E5/2! r/2 | A#5/1! A#5/1 r/2 A#5/1! A#5/1 r/2 C#6/2! A#5/2 F#5/2! r/2",
    "Mi escondite": "F#5/4! E5/2 D5/2 A4/4 D5/4 | E5/4! D5/2 C#5/2 A4/8 | D5/4! C#5/2 B4/2 F#4/4 B4/4 | C#5/4! B4/2 A4/2 F#4/6! r/2 | B4/4! D5/2 G5/2 F#5/4 D5/4 | A4/4! D5/2 F#5/2 E5/4 D5/4 | G5/2! F#5/2 E5/2 D5/2 C#5/2! D5/2 E5/4 | C#5/4! A#4/4 r/2 F#5/1! G5/1 F#5/2 r/2",
    "Me encontraron": "B5/1! C#6/1 D6/1 C#6/1 B5/1! F#5/1 D5/1 F#5/1 B5/2! D6/2 F#6/4! | D6/1! E6/1 D6/1 B5/1 G5/1! B5/1 D6/1 B5/1 G6/3! F#6/1 E6/2! D6/2 | E6/1! F#6/1 G6/1 F#6/1 E6/1! B5/1 G5/1 B5/1 E6/2! G6/2 B6/4! | A#6/2! F#6/2 C#6/2! F#6/2 A#5/2! C#6/2 E6/4!"
                      " | F#6/1! G6/1 F#6/1 D6/1 B5/1! F#5/1 D5/1 F#5/1 B5/2! D6/2 F#6/4! | A5/1! B5/1 A5/1 F#5/1 D5/1! F#5/1 A5/1 D6/1 F#6/3! E6/1 D6/2! A5/2 | G5/1! C6/1 E6/1 C6/1 G5/1! C6/1 E6/1 G6/1 E6/2! C6/2 G5/2! E5/2 | F#5/1! A#5/1 C#6/1 E6/1 F#6/2! E6/2 C#6/2! A#5/2 F#5/2! r/2",
    "No pueden verme": "B3/3! C#4/1 D4/2 r/10 | r/8 E4/3! C#4/1 A#3/2 r/2 | D4/3! E4/1 F#4/2 r/10 | r/8 G4/3! E4/1 C#4/2 r/2 | G4/3! F#4/1 E4/2 r/2 B4/3! A4/1 G4/2 r/2 | E4/3! G4/1 C#5/2 r/2 G4/3! E4/1 C#4/2 r/2 | F#4/2! A#4/2 C#5/2! A#4/2 F#4/2! A#4/2 C#5/2! E5/2 | F#5/1! G5/1 F#5/1 G5/1 F#5/1! G5/1 F#5/1 G5/1 r/8",
    "Dejen de fabricar esas cosas": "F#5/1! F#5/1 F#5/1 r/1 F#5/2! D5/2 B4/1! B4/1 B4/1 r/1 D5/2! r/2 | F#5/1! F#5/1 F#5/1 r/1 B5/2! F#5/2 D5/2! F#5/2 B4/2! r/2 | G5/1! G5/1 G5/1 r/1 G5/2! E5/2 C5/1! C5/1 C5/1 r/1 E5/2! r/2 | G5/1! G5/1 G5/1 r/1 C6/2! G5/2 E5/2! G5/2 C5/2! r/2 | A5/1! A5/1 A5/1 r/1 A5/2! F#5/2 D5/1! D5/1 D5/1 r/1 F#5/2! r/2"
                                    " | D6/3! A5/1 F#5/2! A5/2 D6/3! A5/1 F#5/2! D5/2 | C#6/3! A#5/1 F#5/2! A#5/2 C#6/2! E6/2 C#6/2! A#5/2 | F#5/2! A#5/2 C#6/2! E6/2 F#6/4! r/4",
    "Marcado": "B4/4! D5/2 F#5/2 B5/6! A5/2 | G5/4! B5/2 D6/2 B5/8! | A5/4! F#5/2 A5/2 D6/6! C#6/2 | C#6/3! E6/1 C#6/4! A5/8! | D6/4! B5/2 D6/2 F#6/6! E6/2 | D6/3! B5/1 G5/4! B5/4! D6/4 | E6/2! B5/2 G5/2! B5/2 C#6/2! A#5/2 F#5/2! A#5/2 | B5/3! F#5/3! D5/2! B4/4! r/4",
    "Explosiones no": "B5/1! C6/1 B5/1 C6/1 B5/1! G5/1 E5/1 G5/1 B5/4! r/4 | F#5/1! G5/1 F#5/1 G5/1 F#5/1! D5/1 B4/1 D5/1 F#5/4! r/4 | E6/1! F6/1 E6/1 F6/1 E6/1! C6/1 G5/1 C6/1 E6/4! r/4 | C#6/1! D6/1 C#6/1 D6/1 C#6/1! A#5/1 F#5/1 A#5/1 C#6/4! r/4 | G6/2! E6/2 B5/2! G5/2 E6/2! F#6/2 G6/2! E6/2 | D6/2! F#6/2 B5/2! D6/2 F#5/2! B5/2 D6/2! F#6/2"
                      " | E6/2! C6/2 G5/2! C6/2 A#5/2! C#6/2 E6/2! F#6/2 | B5/1! D6/1 F#6/1 D6/1 B5/1! F#5/1 D5/1 F#5/1 B5/4! r/4",
    "Solo quería estar tranquilo": "F#4/4! E4/2 D4/2 B3/8 | D4/4! C#4/2 B3/2 G3/8 | r/4 F#4/1! G4/1 F#4/1 G4/1 F#4/2! r/2 C#4/4 | B3/8! r/8",
})
ORDEN = partitura({   # la orden de los caballeros, que se acerca
    "¿Quién está ahí?": "r/16 | r/16 | r/16 | r/16", "No entren": f"r/16 | r/8 B3/4! F#3/4 | r/16 | r/8 C#4/4! F#3/4 | r/16 | r/8 G3/4! C4/4 | r/16 | r/16", "Tocan a la puerta": f"r/4 B3/{T}! B3/{T} B3/{T} D4/4! r/4 | r/4 A#3/{T}! A#3/{T} A#3/{T} C#4/4! r/4 | r/4 B3/{T}! B3/{T} B3/{T} F#4/4! r/4 | r/4 C#4/{T}! C#4/{T} C#4/{T} F#4/4! r/4 | B3/8! E4/8 | F#4/8! D4/8 | G4/{T}! G4/{T} G4/{T} E4/4! C4/{T}! C4/{T} C4/{T} G4/4! | F#4/8! A#4/4! r/4",
    "Me encontraron": f"B4/{T}! B4/{T} B4/{T} F#4/4! B4/8! | B4/{T}! B4/{T} B4/{T} D5/4! G4/8! | B4/{T}! B4/{T} B4/{T} E5/4! G5/8! | C#5/4! F#5/4! A#4/8! | D5/{T}! D5/{T} D5/{T} B4/4! F#5/8! | D5/{T}! D5/{T} D5/{T} F#5/4! A4/8! | E5/4! C5/4! G4/8! | A#4/4! C#5/4! F#5/4! r/4",
    "Dejen de fabricar esas cosas": "r/16 | r/16 | r/16 | r/16 | r/16 | F#4/8! A4/8! | A#4/8! C#5/8! | F#4/4! A#4/4! C#5/4! r/4", "Marcado": f"F#4/8! D5/8 | D5/8! G4/8 | F#4/8! A4/8 | E5/{T}! E5/{T} E5/{T} A4/4! E5/8! | B4/8! D5/8 | G4/8! D5/8 | G4/4! B4/4 A#4/4! F#4/4 | D5/3! D5/3! B4/2! F#4/4! r/4",
    "Explosiones no": f"r/8 E5/{T}! E5/{T} E5/{T} B4/4! | r/8 D5/{T}! D5/{T} D5/{T} F#5/4! | r/8 G4/{T}! G4/{T} G4/{T} C5/4! | r/8 F#5/{T}! F#5/{T} F#5/{T} C#5/4! | E5/8! B4/8! | D5/8! B4/8! | G4/8! C#5/8! | B4/4! F#4/4! B4/4! r/4"})
METAL = partitura({
    "¿Quién está ahí?": "r/16 | B2/2! r/14 | C3/2! r/14 | F#2/2! r/6 F#2/2! r/6", "No entren": "B2/2! r/14 | r/12 B2/2! r/2 | G2/2! r/14 | F#2/2! r/6 F#2/2! r/6 | B2/2! r/14 | C3/2! r/10 C3/2! r/2 | F#2/2! r/6 A#2/2! r/6 | B2/2! r/2 B2/1! B2/1 r/2 F#2/2! r/2 B2/2! r/2", "Tocan a la puerta": "B2/2! B2/2! B2/2! r/10 | F#2/2! F#2/2! F#2/2! r/10 | B2/2! B2/2! B2/2! r/10 | F#2/2! F#2/2! F#2/2! r/10 | E3/2! r/2 E3/2! r/2 B2/2! r/6 | B2/2! r/2 B2/2! r/2 F#3/2! r/6 | C3/2! r/2 C3/2! r/2 G3/2! r/2 E3/2! r/2 | F#3/2! F#3/2! F#3/2! r/2 C#3/2! C#3/2! F#2/2! r/2",
    "Mi escondite": "r/12 D3/2 r/2 | r/16 | r/12 B2/2 r/2 | r/16 | r/12 G2/2 r/2 | r/16 | E3/2! r/6 E3/2! r/6 | F#3/2! r/14", "Me encontraron": "B2/2! B2/1 B2/1 F#3/2! B2/2 B2/2! D3/2 F#3/2! B3/2 | G2/2! G2/1 G2/1 D3/2! G2/2 G2/2! B2/2 D3/2! G3/2 | E3/2! E3/1 E3/1 B3/2! E3/2 E3/2! G3/2 B3/2! E3/2 | F#3/3! F#3/3! A#3/2! C#4/3! A#3/3! F#3/2! | B2/3! B2/3! D3/2! F#3/3! D3/3! B2/2! | D3/3! D3/3! F#3/2! A3/3! F#3/3! D3/2! | C3/2! E3/2 G3/2! C4/2 G3/2! E3/2 C3/2! G2/2 | F#2/2! A#2/2 C#3/2! E3/2 F#3/4! r/4",
    "No pueden verme": "B2/1! r/15 | r/8 A#2/1! r/7 | B2/1! r/15 | r/8 A#2/1! r/7 | E3/1! r/7 E3/1! r/7 | C#3/1! r/7 C#3/1! r/7 | F#2/1! F#2/1 r/2 A#2/1! A#2/1 r/2 C#3/1! C#3/1 r/2 E3/1! E3/1 r/2 | F#3/2! F#3/2 F#3/2! F#3/2 r/8", "Dejen de fabricar esas cosas": "B2/1! B2/1 B2/1 r/1 B2/2! r/2 F#2/1! F#2/1 F#2/1 r/1 B2/2! r/2 | B2/3! D3/3! F#3/2! r/8 | C3/1! C3/1 C3/1 r/1 C3/2! r/2 G2/1! G2/1 G2/1 r/1 C3/2! r/2 | C3/3! E3/3! G3/2! r/8 | D3/1! D3/1 D3/1 r/1 D3/2! r/2 A2/1! A2/1 A2/1 r/1 D3/2! r/2 | D3/3! A3/3! F#3/2! D3/3! A3/3! F#3/2! | F#3/3! C#3/3! A#2/2! F#3/3! C#3/3! A#2/2! | F#2/2! A#2/2 C#3/2! E3/2 F#3/4! r/4",
    "Marcado": "B2/2! F#3/2 B2/2! F#3/2 B2/2! F#3/2 D3/2! F#3/2 | G2/2! D3/2 G2/2! D3/2 G2/2! D3/2 B2/2! D3/2 | D3/2! A3/2 D3/2! A3/2 D3/2! A3/2 F#3/2! A3/2 | A2/2! E3/2 A2/2! E3/2 A2/2! E3/2 C#3/2! E3/2 | B2/3! B2/3! F#3/2! B2/3! B2/3! D3/2! | G2/3! G2/3! D3/2! G2/3! G2/3! B2/2! | E3/2! G3/2 B3/2! G3/2 F#3/2! A#3/2 C#4/2! A#3/2 | B2/3! B2/3! F#2/2! B2/4! r/4",
    "Explosiones no": "E3/4! r/4 E3/2! G3/2 B3/2! r/2 | B2/4! r/4 B2/2! D3/2 F#3/2! r/2 | C3/4! r/4 C3/2! E3/2 G3/2! r/2 | F#2/4! r/4 F#2/2! A#2/2 C#3/2! r/2 | E3/2! E3/2 r/2 E3/2 G3/2! E3/2 B2/2! E3/2 | B2/2! B2/2 r/2 B2/2 D3/2! B2/2 F#2/2! B2/2 | C3/2! E3/2 G3/2! E3/2 F#3/2! A#3/2 C#4/2! A#3/2 | B2/2! F#3/2 B2/2! F#3/2 B2/4! r/4", "Solo quería estar tranquilo": "B2/2! r/14 | r/8 G2/2! r/6 | F#2/2! r/14 | B2/2! r/6 B2/1! r/7"})

BAJO = {
    "¿Quién está ahí?": "r..r............ ........r..r.... r..r....r..r.... R.......R...R...", "No entren": "R..r....R..r.... R..r....R.r.V... R..r....R..r.... R...V...R...V... R..r..R.R..r.... R..r..R.V..v.... R..R..R.V..V..V. R...R.r.V...R...", "Tocan a la puerta": "R.R.R.......r.r. R.R.R.......v.v. R.R.R.......r.r. R.R.R.....t.v.t. R...R...V...V... R...R...V...V... R..R..V.R..R..V. R.R.R...V.V.R...", "Mi escondite": "R-------V------- R-------V------- R-------V------- R-------V------- R-------T------- R-------V------- R---R---V---V--- R---R...........",
    "Me encontraron": "R.rrV.rrR.rrV.t. R.rrV.rrR.rrV.t. R.rrV.rrR.rrV.t. R..R..T.V..T..R. RrrRrrVrRrrRrrTr RrrRrrVrRrrRrrTr R.t.V.o.V.t.R.v. R.t.V.s.O.......", "No pueden verme": "R............... ........R....... R............... ........R....... R.......R....... R.......R....... R.r.T.t.V.v.S.s. O.o.O.o.........", "Dejen de fabricar esas cosas": "R.r.R...V.v.R... R..R..V.R..rV... R.r.R...V.v.R... R..R..V.R..rV... R.r.R...V.v.R... R..R..V.R..R..T. R..R..V.R..R..T. R.t.V.s.O.......",
    "Marcado": "R.v.R.v.R.v.T.v. R.v.R.v.R.v.T.v. R.v.R.v.R.v.T.v. R.v.R.v.R.v.T.v. R..R..V.R..R..T. R..R..V.R..R..T. R.t.V.t.R.t.V.t. R..R..R.R.......", "Explosiones no": "R---....R.t.V... R---....R.t.V... R---....R.t.V... R---....R.t.V... R.r..rR.T.r.V.r. R.r..rR.T.r.V.r. R.t.V.t.R.t.V.t. R.v.R.v.R.......", "Solo quería estar tranquilo": "R-------........ ........R------- R-------........ R-------........",
}
RITMO = bateria({
    "latido": {"¿Quién está ahí?": "X..x............ ........X..x.... X..x....X..x.... X..x....X..xX..x", "No entren": "X..x....X..x.... X..x....X..x.... X..x....X..x.... X..x.....X..x... X..x..X..x...... X..x..X..x..X..x ..X..x....X..x.. X..x............", "No pueden verme": "X..x............ ........X..x.... X..x....X..x.... X..x....X..x.... X..x..X..x..X..x X..x..X..x..X..x X.x.X.x.X.x.X.x. XxXxXxXx........", "Mi escondite": "x..o............ . x..o............ . x..o............ . x..o....x..o.... X..x....X..x....", "Solo quería estar tranquilo": "X..x............ ........X..x.... X..x............ x..o............"},
    "bombo_marcha": {"No entren": ". . . X.......X....... X.....X.X....... X.....X.X..X.... X..X..X.X..X..X. X...X.X.X...X...", "Tocan a la puerta": "X.X.X........... X.X.X........... X.X.X.......X... X.X.X.....X.X.X. X...X...X...X... X...X...X...X.X. X..X..X.X..X..X. X.X.X...X.X.X...", "Me encontraron": "X...X.X.X...X.X. X..X..X.X...X... X...X..XX...X... X.X.X...X..X..X. X..X..X.X..X..X. XX..X...XX..X... X...X...X..X..X. X.X.X.X.X.......", "Dejen de fabricar esas cosas": "X...X...X...X... X..X..X...X.X... X...X...X...X... X..X..X...X.X.X. X...X...X...X... X..X..X.X..X..X. X..X..X.X..X..X. X.X.X.X.X.......",
                     "Marcado": "X...X...X...X.X. X...X..XX...X... X...X...X...X.X. X..X..X.X...X... X..X..X.X..X..X. X..X..X.X..X.XX. X.X.X.X.X.X.X.X. X..X..X.X.......", "Explosiones no": "X.......X...X... X.......X.X.X... X.......X...X... X.......X.X.X.X. X.X..XX.X.X.X.X. X.X..XX.X.X.X.X. X.X.X.X.X.X.X.X. X...X...X.......", "¿Quién está ahí?": ". . . X.......X...X...", "Solo quería estar tranquilo": ". . . ."},
    "caja_china:toc toc": {"¿Quién está ahí?": "X.X.X........... . X.X.X........... ....X.X.X.......", "No entren": ". . X.X.X........... . . ........X.X.X... . .", "Tocan a la puerta": "X.X.X........... X.X.X........... X.X.X........... X.X.X........... ............X.X. ............X.X. . X.X.X...X.X.X...", "No pueden verme": ". X.X.X........... . X.X.X........... . . . .", "Solo quería estar tranquilo": ". . . ........X.X.X..."},
    "caja_militar": {"Tocan a la puerta": ". . ............xx.x ..........xxxxxx ....X.......X..x ....X..x....X.xx ..X..X....X..X.. ......XX......XX", "Me encontraron": "..X...X...X...X. ....X..x....X.XX ..X..X....X..X.. ....X.X...X.X..X ....X.......XXXX ..X...X..X..X..X x.x.X.x.x.x.X.x. ........XXXXXX..", "Dejen de fabricar esas cosas": "....X.......X... ..X...X.....X.xx ....X.......X... ..X...X.....X.XX ....X.......X..x ..X..X....X..X.. ....X..X....X..X ........XXXXXXXX", "Marcado": "x.xxX.xxx.xxX.xx x.xxX.xxx.xxXxxx x.xxX.xxx.xxX.xx x.xxX.xxXxxxXxxx ....X..X....X..X ....X..X....X.XX xxXxxxXxxxXxxxXx ........XXXXXXXX",
                     "Explosiones no": "....X.........xx ....X.........XX ....X.........xx ....X.......XXXX ..X...X...X...X. ..X...X...X..XX. x.X.x.X.x.X.x.X. ....X...XXXX....", "No pueden verme": ". . . . . . x...x...x...x... xxxxxxxx........", "No entren": ". . . . ....X........... ....X.......x... ....X..X....X..X ............XXXX"},
    "armadura": {"Tocan a la puerta": "........x...x... ........x...x... ........x...x... ........x.x.x.x. . . . .", "Marcado": "..x...x...x...x. . ..x...x...x...x. . . . . .", "No pueden verme": "............x... ....x........... ............x... ....x........... . . . ."}, "timbales": {"Me encontraron": "X.......X....... X...........X... X.......X....... X.....X.X..X..X. X.......X....... X.......X..X.... X...X...X...X... XXXXXXXX........", "Marcado": "X.......X....... X.......X...X.X. X.......X....... X.......X..X..X. X..X..X......... X..X..X......... X.X.X.X.X.X.X.X. X..X..X.X.......", "Explosiones no": "X............... X............... X............... X.......X.X.X.X. X.......X....... X.......X....... X...X...X...X... X...X...X.......", "No pueden verme": ". . . . x............... x............... x.x.x.x.x.x.x.x. xxxxxxxx........"},
    "platos_mano": {"Me encontraron": "1000 1000 1000 0010 1000 1000 1000 .", "Marcado": "1000 1000 1000 1000 1000 1000 1010 1000", "Explosiones no": "1000 1000 1000 1000 1000 1000 1010 .", "Dejen de fabricar esas cosas": "1000 . 1000 . 1000 . 1000 ."}, "cascos": {"Marcado": ". x.xxx.xxx.xxx.xx . x.xxx.xxx.xxx.xx . . . .", "Tocan a la puerta": ". . . . x...x...x...x... x...x...x...x.x. x.x.x.x.x.x.x.x. ."}, "charles": {"Me encontraron": "x.x.x.x.x.x.x.x. . x.xxx.xxx.xxx.xx . xxxxxxxxxxxxxxxx . . .", "Dejen de fabricar esas cosas": "..x...x...x...x. . ..x...x...x...x. . ..xx..xx..xx..xx . xxxxxxxxxxxxxxxx .", "Explosiones no": ". . . . ..xx..xx..xx..xx . x.x.x.x.x.x.x.x. ."},
    "toms": {"Explosiones no": "......X.X.X..... ......X.X.X..... ......X.X.X..... ......X.X....... . . . ."},
}, timbales={"tonos": ("R",)})

FICHA = jefe(
    nombre="Respiratorio_Absceso", titulo="¿Quién está ahí?", idea="un paranoico encerrado que tiembla cada vez que la orden de los caballeros toca a su puerta", bpm=144, tonica=11, escala=ESCALA, forma=FORMA, tema=TEMA,
    protagonistas=(
        voz("fagot", "fagot", tema("¿Quién está ahí?", "No entren", "Solo quería estar tranquilo"), tema=True), voz("clarinete", "clarinete", tema("Tocan a la puerta", "Mi escondite"), tema=True), voz("pánico", "flautin", tema("Me encontraron"), tema=True), voz("pánico", "cuerdas cortas", tema("Me encontraron", octava=-1), g=0.9, vel=0.92),
        voz("violonchelo", "chelo", tema("No pueden verme"), tema=True), voz("regaños", "sordina", tema("Dejen de fabricar esas cosas"), tema=True), voz("trompetas", "trompeta", tema("Marcado"), tema=True), voz("violines", "cuerdas cortas", tema("Explosiones no"), tema=True, vel=0.94, puerta=0.9), voz("violines", "flautin", tema("Explosiones no"), g=0.5),
        voz("la orden", "trompa", escrito(ORDEN)),
        bajo("contrabajos", "contrabajos", BAJO, 28, ESCALA, vel=0.88, puerta=0.8), bajo("bajo que rueda", "bajo que rueda", {k: BAJO[k] for k in ("Tocan a la puerta", "Me encontraron", "Dejen de fabricar esas cosas", "Marcado", "Explosiones no")}, 28, ESCALA, vel=0.9, puerta=0.85), bajo("sub", "sub", {k: BAJO[k] for k in ("¿Quién está ahí?", "No entren", "Mi escondite", "No pueden verme", "Marcado", "Explosiones no")}, 28, ESCALA),
    ),
    secundarios=(
        acordes("de puntillas", "cuerdas cortas", {"No entren": figura("..0...1...2.....", "..0..1..2..1....", "................", "0.1.2.1.0.......", v=0.56), "Tocan a la puerta": figura("........*...*...", "................", "........*...*...", "*...*...*...*...", v=0.6), "Dejen de fabricar esas cosas": figura("..*...*...*...*.", "*..*..*.........", v=0.66), "Marcado": figura("*.*.*.*.*.*.*.*.", "*.**..*.*.**..*.", v=0.66), "Me encontraron": figura("..*...*...*...*.", "................", v=0.66)}, entre=(54, 72), abre=0.45),
        acordes("temblor", "cuerdas", {"¿Quién está ahí?": figura("*---------------", v=0.42), "No pueden verme": figura("*-----..........", "........*-----..", v=0.5), "Me encontraron": figura("*---*---*---*---", v=0.68), "Explosiones no": figura("*---....*-------", v=0.68), "Solo quería estar tranquilo": figura("*-------........", v=0.5), "No entren": figura("................", "........*-------", v=0.48)}, entre=(55, 73), abre=0.5),
        acordes("anticuerpos", "copo", {"Mi escondite": figura("0...1...2...1...", "..2...1...0.....", v=0.6), "Dejen de fabricar esas cosas": figura("0120120120120120", "................", "2102102102102102", "................", v=0.62), "Marcado": figura("................", "0.1.2.1.0.1.2.1.", v=0.6), "Tocan a la puerta": figura("................", "................", "................", "................", "0..1..2..1..0...", v=0.55), "Explosiones no": figura("..........2.1.0.", v=0.6)}, entre=(76, 94), abre=0.5),
        voz("golpes", "trombones", escrito(METAL), vel=0.92, puerta=0.75), voz("golpes", "trompetas", escrito(METAL, octava=1), g=0.6, vel=0.88, puerta=0.7),
    ),
    percusion=RITMO, motivo=Motivo((0, 1, 2, 3, 4), (1, 1, 1, 1, 2), "5! b6 5 b6 5!"),
    ambiente=(
        capa_de_fondo("al otro lado del muro", "muro", lambda c: ir.patio(c.p.n, 23, 9), 0.6),
        pasan("alguien ronda", "lejos", {
            "¿Quién está ahí?": "0.12 armadura .7 .6 | 1.4 soplo .6 0 | 2.12 armadura .7 -.6 | 3.8 soplo .7 0", "No entren": "1.12 armadura .6 .6 | 3.12 estandarte .5 -.5 | 5.0 susto .5 0 | 6.12 armadura .6 -.6", "Tocan a la puerta": "0.10 armadura .7 -.6 | 2.10 armadura .7 .6 | 5.8 estandarte .6 .5 | 7.12 espada .5 0",
            "Mi escondite": "0.0 soplo .6 0 | 1.10 tictac .8 .3 | 2.0 soplo .6 0 | 3.10 tictac .8 .3 | 4.0 soplo .6 0 | 5.10 tictac .8 .3 | 7.8 armadura .7 .6", "Me encontraron": "0.0 espada .6 .6 | 4.0 espada .6 -.6", "No pueden verme": "0.8 armadura .8 .7 | 1.12 soplo .7 0 | 2.8 armadura .8 -.7 | 3.12 soplo .7 0 | 5.0 armadura .8 .5 | 6.0 soplo .8 0",
            "Dejen de fabricar esas cosas": "1.8 vidrio .6 .6 | 3.8 vidrio .6 -.6 | 5.8 vidrio .6 .6", "Marcado": "0.0 estandarte .6 .5 | 4.0 estandarte .6 -.5", "Explosiones no": "0.4 embolia .7 .5 | 1.4 embolia .7 -.5 | 2.4 embolia .7 .5 | 3.4 embolia .7 -.5", "Solo quería estar tranquilo": "0.8 soplo .7 0 | 1.12 armadura .6 .6 | 3.8 soplo .7 0"}),
        *bateria({"caja_militar:ronda lejana": {"¿Quién está ahí?": ". 9000 0009 9090", "No entren": "9009 0000 9009 9090 9009 0090 9090 9000", "Tocan a la puerta": "0099 0099 0099 0077 a0a0 a0a0 aaaa 9900", "Mi escondite": "9000 0000 0090 0000 9000 0000 9090 0900", "Me encontraron": "a5a5 a5a5 a5a5 7777 a5a5 a5a5 7777 9900", "No pueden verme": "0009 0900 0009 0900 9009 9009 aaaa 7700", "Dejen de fabricar esas cosas": "7070 9090 7070 9090 7070 a5a5 7777 9900", "Marcado": "7a7a 7a7a 7a7a 7777 a5a5 a5a5 7777 9900", "Explosiones no": "0077 0077 0077 0077 a5a5 a5a5 7777 9900", "Solo quería estar tranquilo": "9000 0009 0900 0000"}}),
    ),
    climax=llegadas({
        "¿Quién está ahí?": "- > hondo:29 .38", "No entren": "soplo 10 .4 > hondo:29 .42 + susto .3", "Tocan a la puerta": "- > hondo:29 .42", "Mi escondite": "- > hondo:26 .36", "Me encontraron": "ahogo 8 .4 > hondo:29 .56 + susto .85 + platos .5", "No pueden verme": "- > hondo:29 .42 + susto .4",
        "Dejen de fabricar esas cosas": "aspira 10 .4 2 > hondo:29 .46 + susto .7 + platos .35", "Marcado": "timbal 16 .45 > hondo:29 .54 + platos .55 + timbal:35 .5 > caja_militar x...x...x.x.xxxx .4", "Explosiones no": "plato 12 .4 > hondo:28 .58 + embolo .8 + susto .6 + platos .4", "Solo quería estar tranquilo": "- > hondo:29 .44 + susto .3"}),
    mesa_="""
        M fagot 0 fagot tema eco=-20
        M clarinete 0 clarinete tema eco=-18
        M pánico 0 flautín tema hueco=300-14000
        M violonchelo 0 chelo tema eco=-18
        M regaños 0 sordina tema
        M trompetas 0 trompeta tema hueco=240-13000 eco=-23
        M violines 0 cuerdas tema hueco=280-13000 ancho=1.1 sala=-13
        M la_orden -4 trompa pan=.3 cede=2 hueco=130-7000 sala=-9
        B contrabajos 0 contrabajo hueco=55-3600
        B bajo_que_rueda -2.5 bajo hueco=45-3200
        B sub -3 sub
        R de_puntillas -5 marcato
        R temblor -6 cuerdas
        R anticuerpos -7 hielo ancho=1.4 eco=-14 cede=3
        P toc_toc -2 madera hueco=300-11000 sala=-10
        C golpes -.5 trombon hueco=70-6500 pan=-.1 cede=4 ancho=1.2
        C llegadas 0 llegadas
        P platos_mano -1.5 platos hueco=450-13500
        A muro -8 textura hueco=180-7500
        A lejos -3 lejos sala=-6
        A ronda_lejana -8 golpes_lejanos hueco=250-9000 sala=-4
    """,
    espacio=Espacio(salas={A: (3.0, 5500), R: (1.7, 6500), M: (1.5, 7500), B: (0.4, 1500), P: (0.8, 8000), C: (1.4, 6500)}, resonancias=((247, 0.28, 1), (494, 0.24, 1)), eco=3, bombeo=0.10),
    cortes={("Me encontraron", 7): "##############..", ("Marcado", 7): "############....", ("Explosiones no", 7): "############...."},
)
