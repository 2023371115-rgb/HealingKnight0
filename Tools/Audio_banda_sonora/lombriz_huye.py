"""
LA LOMBRIZ SE ESCAPA (persecución al final del Intestino delgado): ¡NUNCA PODRÁS ALCANZARME! (144 BPM, 12/8, Si dórico). 72 compases, 2 min.

Es la misma lombriz que espera en el Intestino grueso, y lleva la misma figura (raíz, quinta, tercera, raíz), pero todavía no pelea: corre,
asoma la cabeza, se ríe y se vuelve a meter. Una giga que va siempre un paso adelante. La persiguen los instrumentos del bosque, marimba,
zampoña, ocarina y tambores de mano, y nunca la alcanzan: la válvula se cierra y ella promete esperar del otro lado.
"""
import instrumentos_digestivo as id_
from forma_mundos import Motivo, Seccion, escrito, tema
from mesa_mundos import Espacio
from compositor_v7 import A, B, C, M, P, R
from taller import figura
from taller_jefes import acordes, bajo, bateria, capa_de_fondo, jefe, linea, llegadas, partitura, pasan, voz

ESCALA = {11, 1, 2, 4, 6, 8, 9, 7, 10}
FORMA = (
    Seccion("Un montículo se mueve", "Intro", 4, "Bm Bm G F#", fuerza=(0.84, 0.95)),
    Seccion("No me alcanzas", "A", 8, "Bm Bm A A G D E F#", fuerza=(0.93, 0.97)),
    Seccion("Corre por la orilla", "A", 8, "Bm A G F# Bm A E,F# Bm", fuerza=(0.93, 0.98)),
    Seccion("Sale, se ríe y se mete", "B", 8, "Em Em Bm Bm G G F# F#", fuerza=(0.88, 0.95)),
    Seccion("Casi", "A", 8, "Bm D A E Bm D G,F# Bm", fuerza=(0.94, 0.99)),
    Seccion("Te saca la lengua", "B", 8, "D A Em Bm G D C#dim F#", fuerza=(0.88, 0.93)),
    Seccion("A todo lo que da", "Clímax", 8, "Bm A G A Bm D E,F# Bm", fuerza=(1.0,)),
    Seccion("Se cierra la válvula", "B", 8, "Em F# G A Bm C F# F#", fuerza=(0.9, 1.0), pausa=(7, 8, 16)),
    Seccion("Te espero allá", "Clímax", 8, "Bm A G F# Bm E,A G,F# Bm", fuerza=(1.0,)),
    Seccion("Se escapó", "Resolución", 4, "Bm G F# Bm", fuerza=(0.92, 0.84)),
)

TEMA = partitura({   # en corcheas: doce por compás
    "Un montículo se mueve": "r/3 B4/1! r/2 D5/1 r/2 B4/3 | r/3 B4/1! r/2 F#5/1! r/2 D5/3 | G4/1! B4/1 D5/1 r/3 G4/1! B4/1 D5/1 r/3 | A#4/1! C#5/1 F#5/1 A#4/1! C#5/1 F#5/1 A#5/1! F#5/1 C#5/1 E5/3!",
    "No me alcanzas": "B4/2!^ F#5/1^ D5/2^ B4/1 B4/2!^ F#5/1^ D5/3 | B4/1! D5/1 C#5/1 F#5/3! D5/1 E5/1 C#5/1 B4/3 | A4/2!^ E5/1^ C#5/2^ A4/1 A4/2!^ E5/1^ C#5/3 | A4/1! B4/1 C#5/1 E5/3! G5/1 F#5/1 E5/1 C#5/3"
                      " | G4/2!^ D5/1^ B4/2^ G4/1 B4/2! D5/1 G5/3! | F#5/2! E5/1 D5/2 A4/1 D5/3! F#5/3 | G#5/1! F#5/1 E5/1 B4/3! E5/1 F#5/1 G#5/1 B5/3! | A#5/2! F#5/1 C#5/2 F#5/1 A#4/3! r/3",
    "Corre por la orilla": "F#5/1! B5/1 F#5/1 D5/1! F#5/1 D5/1 B4/1! D5/1 F#5/1 B5/1! A5/1 F#5/1 | E5/1! A5/1 E5/1 C#5/1! E5/1 C#5/1 A4/1! C#5/1 E5/1 A5/1! G5/1 E5/1 | D5/1! G5/1 D5/1 B4/1! D5/1 B4/1 G4/1! B4/1 D5/1 G5/1! A5/1 B5/1 | C#6/2! A#5/1 F#5/2! A#5/1 C#6/3! r/3"
                           " | D6/1! C#6/1 B5/1 F#5/2! B5/1 D6/2! B5/1 F#5/3 | C#6/1! B5/1 A5/1 E5/2! A5/1 C#6/2! A5/1 E5/3 | B5/1! G#5/1 E5/1 B5/1! C#6/1 D6/1 C#6/1! A#5/1 F#5/1 E6/3! | D6/2! C#6/1 B5/2! F#5/1 B5/3! r/3",
    "Sale, se ríe y se mete": "r/3 E5/1! F#5/1 G5/1 B5/3! r/3 | r/6 B5/1! G5/1 E5/1 r/3 | r/3 D5/1! E5/1 F#5/1 B5/3! r/3 | r/6 B5/1! F#5/1 D5/1 r/3 | B4/1! D5/1 G5/1 B5/3! r/3 D5/3! | B4/1! D5/1 G5/1 D6/3! r/6"
                              " | C#5/1! F#5/1 A#5/1 C#6/1! A#5/1 F#5/1 C#5/1! F#5/1 A#5/1 C#6/1! A#5/1 F#5/1 | E6/3!^ C#6/3^ A#5/3! r/3",
    "Casi": "B4/2!^ F#5/1^ D5/2^ B4/1 D5/1! E5/1 F#5/1 B5/3! | A5/2!^ F#5/1^ D5/2^ A4/1 F#5/1! E5/1 D5/1 A5/3 | A4/2!^ E5/1^ C#5/2^ A4/1 C#5/1! D5/1 E5/1 A5/3! | G#5/2!^ E5/1^ B4/2^ E5/1 G#5/1! F#5/1 E5/1 B5/3"
            " | B5/2!^ F#5/1^ D5/2^ F#5/1 B5/2!^ F#5/1^ D5/3 | A5/2!^ F#5/1^ D5/2^ F#5/1 A5/2!^ F#5/1^ D5/3 | G5/1! A5/1 B5/1 D5/3! F#5/1! G5/1 A#5/1 C#5/3 | B4/1! D5/1 F#5/1 B5/3! F#5/3! r/3",
    "Te saca la lengua": "F#5/5! E5/1 F#5/3 A5/3 | E5/5! D5/1 E5/3 C#5/3 | G5/5! F#5/1 G5/3 B5/3 | F#5/6! D5/3 B4/3 | B5/5! A5/1 B5/3 D6/3 | A5/5! G5/1 F#5/3 D5/3 | G5/3! E5/3 C#5/3! E5/3 | F#5/3! C#5/3 A#4/3! r/3",
    "A todo lo que da": "B5/2! F#5/1 D5/2 B4/1 B5/1! C#6/1 D6/1 F#6/3! | E6/2! C#6/1 A5/2 E5/1 A5/1! B5/1 C#6/1 E6/3! | D6/2! B5/1 G5/2 D5/1 G5/1! A5/1 B5/1 D6/3! | C#6/1! D6/1 E6/1 A5/3! C#6/1! D6/1 E6/1 G6/3!"
                        " | F#6/2! B5/1 D6/2! F#5/1 B5/2! D6/1 F#6/3! | F#6/1! E6/1 D6/1 A5/1! F#5/1 A5/1 D6/2! E6/1 F#6/3 | G#5/1! B5/1 E6/1 B5/3! C#6/1! E6/1 C#6/1 A#5/3! | B5/2! F#5/1 D6/2! B5/1 F#6/3! r/3",
    "Se cierra la válvula": "E5/3! B4/3! E5/3! G5/3 | F#5/3! C#5/3! F#5/3! A#5/3 | G5/3! D5/3! G5/3! B5/3 | A5/3! E5/3! A5/3! C#6/3 | B5/2! B5/1 F#5/2! F#5/1 B5/2! B5/1 D6/3! | C6/2! C6/1 G5/2! G5/1 C6/2! C6/1 E6/3!"
                            " | C#6/1! C#6/1 C#6/1 C#6/1! C#6/1 C#6/1 E6/1! E6/1 E6/1 E6/1! E6/1 E6/1 | F#6/2! F#6/1 F#6/3! r/6",
    "Te espero allá": "B5/2! C#6/1 D6/3! F#6/3! D6/3 | E6/2! C#6/1 A5/3! E6/3! C#6/3 | D6/2! B5/1 G5/3! D6/3! B5/3 | C#6/1! A#5/1 F#5/1 C#6/1! D6/1 E6/1 C#6/1! A#5/1 F#5/1 E6/3 | D6/2! F#6/1 B5/2! D6/1 F#5/2! B5/1 D6/3!"
                      " | E6/2! G#5/1 B5/2! E6/1 C#6/2! E6/1 A5/3! | G5/1! B5/1 D6/1 B5/3! F#5/1! A#5/1 C#6/1 A#5/3! | B5/1! F#5/1 D5/1 B5/1! F#5/1 D5/1 B5/3! r/3",
    "Se escapó": "B4/2!^ F#5/1^ D5/2^ B4/1 r/6 | r/6 B4/2!^ D5/1^ B4/3 | A#4/3!^ C#5/3^ F#5/3! r/3 | r/6 B4/1!^ D5/1^ B4/1 r/3",
})
PERSIGUE = partitura({   # la marimba del caballero, medio compás detrás
    "Casi": "r/6 B4/2! F#5/1 D5/2 B4/1 | D5/1! E5/1 F#5/1 A5/3! A5/2! F#5/1 D5/2 A4/1 | r/6 A4/2! E5/1 C#5/2 A4/1 | B4/1! C#5/1 E5/1 G#5/3! G#5/2! E5/1 B4/2 E5/1 | r/3 B5/2! F#5/1 D5/2! F#5/1 B5/3 | r/3 A5/2! F#5/1 D5/2! F#5/1 A5/3 | D5/3! G5/3 C#5/3! F#5/3 | r/3 B4/1! D5/1 F#5/1 D5/3! r/3",
    "Sale, se ríe y se mete": "r/9 G5/1! E5/1 B4/1 | r/3 G4/1! B4/1 E5/1 r/6 | r/9 F#5/1! D5/1 B4/1 | r/3 F#4/1! B4/1 D5/1 r/6 | r/6 G5/1! D5/1 B4/1 r/3 | r/6 B5/1! G5/1 D5/1 B4/1! G4/1 D4/1 | r/12 | r/12"})
SE_RIE = partitura({   # ella
    "Corre por la orilla": "r/12 | r/6 A4/2!^ E5/1^ C#5/3 | r/12 | r/6 A#4/2!^ E5/1^ C#5/3 | r/12 | r/6 A4/2!^ E5/1^ C#5/3 | r/12 | r/6 B4/2!^ F#5/1^ D5/3",
    "Sale, se ríe y se mete": "B4/2!^ G5/1^ E5/3 r/6 | r/9 B4/3!^ | B4/2!^ F#5/1^ D5/3 r/6 | r/9 F#4/3!^ | r/6 G4/2!^ D5/1^ B4/3 | r/6 G4/2!^ D5/1^ G5/3 | A#4/3!^ C#5/3^ F#5/6 | r/12",
    "Te saca la lengua": "r/12 | r/9 A4/1!^ C#5/1^ E5/1 | r/12 | r/9 B4/1!^ D5/1^ F#5/1 | r/12 | r/9 A4/1!^ D5/1^ F#5/1 | r/12 | r/6 A#4/2!^ C#5/1^ E5/3",
    "A todo lo que da": "B4/6!^ F#5/6 | A4/6!^ E5/6 | G4/6!^ D5/6 | A4/3!^ C#5/3^ E5/6 | B4/2!^ F#5/1^ D5/3 B4/2!^ F#5/1^ D5/3 | A4/6!^ F#5/6 | G#4/6!^ A#4/6 | B4/2!^ F#5/1^ D5/3 B4/6",
    "Te espero allá": "B4/2!^ F#5/1^ D5/2^ B4/1 F#5/6 | A4/2!^ E5/1^ C#5/2^ A4/1 E5/6 | G4/2!^ D5/1^ B4/2^ G4/1 D5/6 | A#4/6!^ C#5/6 | B4/2!^ F#5/1^ D5/2^ B4/1 B4/6 | B4/6!^ A4/6 | G4/6!^ F#4/6 | B4/2!^ F#5/1^ D5/3 B4/6"})
RIFF = partitura({
    "Un montículo se mueve": "B2/2! r/10 | B2/2! r/4 B2/2! r/4 | G2/3! r/3 G2/3! r/3 | F#2/2! r/1 F#2/2! r/1 A#2/2! r/1 C#3/2! r/1",
    "No me alcanzas": "B2/2! B2/1 r/3 B2/2! D3/1 r/3 | r/6 F#3/2! D3/1 B2/3 | A2/2! A2/1 r/3 A2/2! C#3/1 r/3 | r/6 E3/2! C#3/1 A2/3 | G2/2! G2/1 r/3 B2/2! D3/1 r/3 | D3/3! A2/3 D3/3! F#3/3 | E3/2! E3/1 B2/3 E3/2! G#3/1 B3/3 | F#3/3! C#3/3! A#2/3! r/3",
    "Corre por la orilla": "B2/3! r/3 B2/3! r/3 | A2/3! r/3 E3/2! C#3/1 A2/3 | G2/3! r/3 G2/3! r/3 | F#2/2! A#2/1 C#3/2! E3/1 F#3/3! r/3 | B2/1! r/1 B2/1 r/3 B2/1! r/1 D3/1 F#3/3 | A2/1! r/1 A2/1 r/3 A2/1! r/1 C#3/1 E3/3 | E3/3! E3/3 F#3/3! F#3/3 | B2/2! F#2/1 B2/2! D3/1 B2/3! r/3",
    "Sale, se ríe y se mete": "E3/1! r/11 | r/3 E3/1! r/2 E3/1! r/5 | B2/1! r/11 | r/3 B2/1! r/2 B2/1! r/5 | G2/1! r/5 G2/1! r/5 | G2/1! r/2 B2/1! r/2 D3/1! r/2 G3/1! r/2 | F#2/3! F#2/3! A#2/3! A#2/3! | C#3/3! C#3/3! E3/3! r/3",
    "Casi": "B2/1! B2/1 B2/1 r/3 B2/1! B2/1 B2/1 D3/3 | D3/1! D3/1 D3/1 r/3 D3/1! D3/1 D3/1 F#3/3 | A2/1! A2/1 A2/1 r/3 A2/1! A2/1 A2/1 C#3/3 | E3/1! E3/1 E3/1 r/3 E3/1! E3/1 E3/1 G#3/3 | B2/2! D3/1 F#3/2! D3/1 B2/2! D3/1 F#3/3! | D3/2! F#3/1 A3/2! F#3/1 D3/2! F#3/1 A3/3! | G2/2! B2/1 D3/3! F#2/2! A#2/1 C#3/3! | B2/3! F#2/3! B2/3! r/3",
    "Te saca la lengua": "D3/1! r/11 | r/9 A2/1! r/2 | E3/1! r/11 | r/9 B2/1! r/2 | G2/1! r/5 G2/1! r/5 | D3/1! r/5 D3/1! r/5 | C#3/3! r/3 C#3/3! r/3 | F#2/3! A#2/3! C#3/3! r/3",
    "A todo lo que da": "B2/2! B2/1 D3/2! B2/1 F#3/2! D3/1 B2/3! | A2/2! A2/1 C#3/2! A2/1 E3/2! C#3/1 A2/3! | G2/2! G2/1 B2/2! G2/1 D3/2! B2/1 G2/3! | A2/3! C#3/3! E3/3! A3/3! | B2/1! B2/1 B2/1 D3/1! D3/1 D3/1 F#3/1! F#3/1 F#3/1 B3/3! | D3/2! A2/1 F#3/2! D3/1 A3/2! F#3/1 D3/3! | E3/2! G#3/1 B3/3! F#3/2! A#3/1 C#4/3! | B2/3! F#3/3! B3/3! r/3",
    "Se cierra la válvula": "E3/3! r/3 E3/3! r/3 | F#3/3! r/3 F#3/3! r/3 | G3/3! r/3 G3/3! r/3 | A3/3! r/3 A3/3! r/3 | B2/2! B2/1 B2/2! B2/1 B2/2! B2/1 B2/2! B2/1 | C3/2! C3/1 C3/2! C3/1 C3/2! C3/1 C3/2! C3/1 | F#3/1! F#3/1 F#3/1 F#3/1! F#3/1 F#3/1 A#3/1! A#3/1 A#3/1 A#3/1! A#3/1 A#3/1 | C#4/2! C#4/1 C#4/3! r/6",
    "Te espero allá": "B2/3! B2/3! D3/3! F#3/3! | A2/3! A2/3! C#3/3! E3/3! | G2/3! G2/3! B2/3! D3/3! | F#2/2! F#2/1 A#2/2! A#2/1 C#3/2! C#3/1 E3/3! | B2/1! r/1 B2/1 D3/1! r/1 D3/1 F#3/1! r/1 F#3/1 B3/3! | E3/3! B2/3! A2/3! E3/3! | G2/3! D3/3! F#2/3! C#3/3! | B2/2! F#2/1 B2/2! F#2/1 B2/3! r/3",
    "Se escapó": "B2/2! r/10 | G2/3! r/9 | F#2/3! r/3 A#2/3! r/3 | B2/2! r/10"})

BAJO = {
    "Un montículo se mueve": "R........... R.....R..... R..R..R..R.. R..R..RrrRrr", "No me alcanzas": "R..r..R..v.. R..r..V..t.v R..r..R..v.. R..r..V..t.v R..r..R..v.. R..V..R..V.. R.rV.vR.rV.v R..V..R..l..", "Corre por la orilla": "R.....R..... R.....V.t.r. R.....R..... R..T..V..... R.r...R.r.v. R.r...R.r.v. R..V..R..V.. R..V..R.....",
    "Sale, se ríe y se mete": "R........... ...R..R..... R........... ...R..R..... R.....R..... R..T..V..O.. R..R..R..R.. RrrRrrR.....", "Casi": "R.rR.r..R.rt R.rR.r..R.rt R.rR.r..R.rt R.rR.r..R.rt R.tV.tR.tV.t R.tV.tR.tV.t R.tV..R.tV.. R..V..R.....", "Te saca la lengua": "R........... ......V..... R........... ......V..... R.....R..... R.....V..... R..R..R..R.. R..V..R.....",
    "A todo lo que da": "R.rV.rO.rV.r R.rV.rO.rV.r R.rV.rO.rV.r R.rT.rV.rO.r RrrTttVvvOoo R.rV.rO.rV.r R.rV.vR.rV.v R..V..O.....", "Se cierra la válvula": "R.....R..... R.....R..... R.....R..... R.....R..... R.rR.rR.rR.r R.rR.rR.rR.r RrrRrrTttTtt V.vV........",
    "Te espero allá": "R..r..T..V.. R..r..T..V.. R..r..T..V.. R.rT.tV.vS.s R.rT.tV.vO.o R..V..R..V.. R..V..R..V.. R.rV.rR.....", "Se escapó": "R........... R.....V..... R..R..R..... R...........",
}
RITMO = bateria({
    "tronco": {"Un montículo se mueve": "X........... X.....X..... X..X..X..X.. X..X..XXXXXX", "No me alcanzas": "X..X..X..X.. X.....X.X... X..X..X..X.. X..X.X..X..X X..X..X..X.. X...X...X... X.XX.XX.XX.X X..X..X.....", "Corre por la orilla": "X.....X..... X..X.....X.X X.....X..... X..X..X..X.. X.X...X.X... X.X...X.X..X X..X..X..X.. X..X..X.....",
               "Sale, se ríe y se mete": "X........... . X........... ......X..... X.....X..... X..X..X..X.. X..X..X..X.. XxxXxxX.....", "Casi": "X.XX.X..X.X. X..X.XX..... X.XX.X..X.X. X..X.XX..X.. X..X..X..X.. X.X.X.X.X.X. X..X..X..X.. X..X..X.....", "Te saca la lengua": "X........... . X........... ......X..... X.....X..... X........X.. X..X..X..X.. X..X..X.....",
               "A todo lo que da": "X.XX.XX.XX.X X.XX.XX..X.. X.XX.XX.XX.X X..X..X.XX.X XXXXXXXXXXXX X.XX.X..X..X X..X..X..X.. X..X..X.....", "Se cierra la válvula": "X.....X..... X.....X..... X..X..X..X.. X..X..X..X.. X.XX.XX.XX.X X.XX.XX.XX.X XXXXXXXXXXXX X.XX........", "Te espero allá": "X..X..X..X.. X..X.XX..X.. X..X..X..X.. X.XX.XX.XX.X X.X.X.X.X.X. X..X..X..X.. X..X..X..X.. X.XX.XX.....",
               "Se escapó": "X........... X.....X..... X..X..X..... X..........."},
    "manos": {"No me alcanzas": "..xX.x..xX.x ..xX.xx.xX.. ..xX.x..xX.x .xx.x.xx.x.. ..xX.x..xX.x ..x.xx..x.xx xXxxXxxXxxXx .xxX.xxXxxXx", "Corre por la orilla": "xxxXxxxxxXxx . xxxXxxxxxXxx .xx.xx.xx.xx x.xX.xx.xX.x . xxxXxxxxxXxx ...X..XxxXxx", "Casi": "...X.....X.. xxxXxxxxxXxx ...X.....X.. xxxXxxxxxXxx x.xX.xx.xX.x x.xX.xx.xX.x xXxxXxxXxxXx ......XXXXXX",
              "Sale, se ríe y se mete": ". ...x..x..... . ...x..x..x.. . . xXxxXxxXxxXx .", "Te saca la lengua": "...x.....x.. ......x.xx.x ...x.....x.. . ...x.....x.. ......x.xx.x x..x..x..x.. ......XxxXxx", "A todo lo que da": "xxxXxxxxxXxx xxxXxxxxxXxx . xXxxXxxXxxXx xxxXxxxxxXxx . xXxxXxxXxxXx .", "Te espero allá": "...X.xx..X.x ...X.xx..X.x xxxXxxxxxXxx . .x.x.x.x.x.x xxxXxxxxxXxx xXxxXxxXxxXx ......XXXXXX"},
    "semillas": {"No me alcanzas": "oxooxooxooxo . oxooxooxooxo . . . oxooxooxooxo .", "Corre por la orilla": ". xooxooxooxoo . . xooxooxooxoo . . .", "Te saca la lengua": "x.xx.xx.xx.x . x.xx.xx.xx.x . x.xx.xx.xx.x . . .", "A todo lo que da": "xxxxxxxxxxxx . xxxxxxxxxxxx . xxxxxxxxxxxx xxxxxxxxxxxx . .", "Casi": "x.xx.xx.xx.x . x.xx.xx.xx.x . . . . ."},
    "palos": {"Corre por la orilla": "..x..x..x..x . . x.x.x.x.x.x. ..x..x..x..x . . .", "Sale, se ríe y se mete": "......x..... x..x........ ......x..... x..x........ .x..x..x..x. . . .", "Se cierra la válvula": "...x.....x.. ...x.....x.. ..x..x..x..x ..x..x..x..x x.xx.xx.xx.x x.xx.xx.xx.x xxxxxxxxxxxx .", "Te espero allá": ". . ..x..x..x..x . x.xx.xx.xx.x . . .", "Casi": ". . . . ..x..x..x..x . . ."},
    "corteza": {"No me alcanzas": "X.....X..... . X.....X..... . X.....X..... . X..X..X..X.. .", "Casi": "X.....X.X... . X.....X.X... . X..X..X..X.. X..X..X..X.. X.....X..... .", "A todo lo que da": "X..X..X..X.. X..X..X..X.. X..X..X..X.. X.X.X.X.X.X. X..X..X..X.. X..X..X..X.. X..X..X..X.. X..X..X.....", "Te espero allá": "X..X..X..X.. X..X..X..X.. X..X..X..X.. X.XX.XX.XX.X X..X..X..X.. X..X..X..X.. X.....X..... X..X..X.....", "Se cierra la válvula": ". . X.....X..... X.....X..... X..X..X..X.. X..X..X..X.. X.XX.XX.XX.X X.XX........"},
    "chatarra": {"A todo lo que da": "...X.....X.. ...X.....X.x ...X.....X.. ...X..X..X.X ...X.....X.x ...X.....X.. ..X..X..X..X ......XXXXXX", "Te espero allá": "...X.....X.. ...X.....X.. ...X.....X.. ..X..X..X..X ...X.....X.x ...X.....X.. ...X.....X.. ......XXXXXX", "Casi": "...X.....X.. ...X.....X.. ...X.....X.x ...X..X..X.. ...X.....X.. ...X.....X.. ..X..X..X..X .", "Se cierra la válvula": ". . . . ...X.....X.. ...X.....X.. ..X..X..X..X .", "No me alcanzas": ". . . ...........X . . ...X.....X.. ......XxxXxx"},
    "cascabel:su cola": {"Un montículo se mueve": "X........... . ......X..... .", "Sale, se ríe y se mete": "......X..... . ......X..... . . ......X..... . .", "Te saca la lengua": ". ......X..... . ......X..... . ......X..... . .", "Se escapó": "......X..... . ......X..... .", "Corre por la orilla": ". ......X..... . . . ......X..... . ."},
}, doce=True, tronco={"lo": 35}) + bateria({"muelas:golpes hondos": {"No me alcanzas": "1000 . 1000 . 1000 . 1000 .", "A todo lo que da": "1000 1000 1000 1000 1000 1000 1010 1000", "Te espero allá": "1000 1000 1000 1000 1000 1000 1010 1010", "Casi": "1000 . 1000 . 1000 . 1000 .", "Se cierra la válvula": "1000 1000 1000 1000 1010 1010 1111 1100", "Corre por la orilla": "1000 . 1000 . 1000 . 1000 ."}}, doce=True)

FICHA = jefe(
    nombre="Digestivo_Lombriz_Huye", titulo="Nunca podrás alcanzarme", idea="una giga que va siempre un paso adelante: asoma la cabeza, se ríe y se vuelve a meter", bpm=144, tonica=11, escala=ESCALA, pulsos=12, forma=FORMA, tema=TEMA,
    protagonistas=(
        voz("marimba", "marimba", tema("Un montículo se mueve", "Corre por la orilla"), tema=True, vel=0.88), linea("su voz", "voz de serpiente", tema("No me alcanzas", "Casi", "Se escapó"), curva={"No me alcanzas": (0.5, 0.8), "Casi": (0.6, 0.95)}, otro=0.4, tema=True, puerta=0.93),
        voz("ocarina", "ocarina", tema("Sale, se ríe y se mete"), tema=True), voz("zampoña", "zampona", tema("Te saca la lengua", "A todo lo que da", "Te espero allá"), tema=True, suelta=0.8), voz("piedra", "litófono", tema("Se cierra la válvula"), tema=True, vel=0.9),
        voz("el caballero", "marimba", escrito(PERSIGUE), vel=0.86), linea("se ríe", "voz de serpiente", escrito(SE_RIE), curva={"A todo lo que da": 0.9, "Te espero allá": 0.95}, otro=0.6, puerta=0.92),
        voz("marimba que dobla", "marimba", tema("A todo lo que da", "Te espero allá", octava=-1), vel=0.86),
        bajo("cuerda tensa", "cuerda tensa", BAJO, 35, ESCALA, vel=0.88, puerta=0.85), bajo("bajo ácido", "bajo ácido", {k: BAJO[k] for k in ("Casi", "A todo lo que da", "Se cierra la válvula", "Te espero allá")}, 35, ESCALA, puerta=0.68, curva={"Casi": (0.3, 0.45), "A todo lo que da": 0.55, "Se cierra la válvula": (0.15, 0.85), "Te espero allá": 0.6}),
    ),
    secundarios=(
        acordes("arpa", "arpa", {"No me alcanzas": figura("0.1.2.0.1.2.", "............", v=0.62), "Te saca la lengua": figura("0.12.10.12.1", v=0.62), "Corre por la orilla": figura("*.....*.....", "............", v=0.6), "Te espero allá": figura("012012012012", "210210210210", v=0.6), "Un montículo se mueve": figura("0..1..2..1..", v=0.55), "Se escapó": figura("0..1..2.....", v=0.55)}, entre=(59, 76), abre=0.45),
        acordes("kalimba", "kalimba", {"Sale, se ríe y se mete": figura("............", "0.1.2.1.0.1.", v=0.62), "Casi": figura("..0..1..2..1", v=0.6), "A todo lo que da": figura("0.1.2.0.1.2.", v=0.6)}, entre=(71, 88), abre=0.5),
        acordes("cañas", "clarinetes", {"Se cierra la válvula": figura("*.....*.....", "*.....*.....", "*..*..*..*..", "*..*..*..*..", "*.**.**.**.*", "*.**.**.**.*", "************", "*.**........", v=0.62)}, entre=(54, 72), puerta=0.8),
        acordes("colchón de cañas", "colchón de caverna", {"No me alcanzas": None, "Te saca la lengua": None, "Casi": None, "Corre por la orilla": None, "Sale, se ríe y se mete": None}, entre=(47, 63), vel=0.55, abre=0.5),
        voz("tambor afinado", "tubo", escrito(RIFF, octava=1), g=0.8, vel=0.88), voz("tambor afinado", "cuerda tensa", escrito(RIFF), vel=0.9, puerta=0.8),
    ),
    percusion=RITMO, motivo=Motivo((0, 2.667, 4, 6.667, 8), (2.6, 1.3, 2.6, 1.3, 4), "R! 5 3 R R!"),
    ambiente=(
        capa_de_fondo("el río del íleon", "río", lambda c: id_.bosque(c.p.n, 31, 10), 0.6),
        pasan("la lombriz bajo el agua", "lejos", {
            "Un montículo se mueve": "0.0 reptar .8 -.5 | 1.0 tierra .8 .4 | 2.8 zambullida .5 0", "No me alcanzas": "1.8 remo .6 .5 | 3.8 lodo .7 -.5 | 5.8 remo .6 -.5 | 7.8 lodo .7 .5", "Corre por la orilla": "0.0 reptar .7 -.6 | 2.0 remo .6 .5 | 4.0 reptar .7 .6 | 6.0 remo .6 -.5",
            "Sale, se ríe y se mete": "0.12 zambullida .6 -.5 | 2.12 zambullida .6 .5 | 4.8 cascabel .5 -.5 | 5.12 zambullida .6 0", "Casi": "0.0 reptar .7 -.7 | 2.0 reptar .7 .7 | 4.0 reptar .7 -.7 | 6.0 reptar .7 .7", "Te saca la lengua": "0.8 pajaro .5 .6 | 2.8 pajaro .5 -.6 | 4.8 pajaro .5 .4 | 6.0 cascabel .5 0",
            "A todo lo que da": "0.0 remo .7 -.5 | 2.0 remo .7 .5 | 4.0 remo .7 -.5 | 6.0 zambullida .5 0", "Se cierra la válvula": "0.0 cruje .8 -.4 | 1.0 cruje .8 .4 | 2.0 cruje .9 -.4 | 3.0 cruje .9 .4 | 4.0 presion .8 -.3 | 5.0 presion .9 .3", "Te espero allá": "0.0 reptar .7 0 | 4.0 reptar .7 0", "Se escapó": "0.8 reptar .8 .5 | 1.8 zambullida .7 .3 | 3.0 gota .6 -.4 | 3.8 cascabel .5 .6"}),
        *bateria({"palos:carrera lejana": {"Un montículo se mueve": "0600 0606 6666 7777", "No me alcanzas": "8686 8800 8686 8800 8686 5555 7777 6600", "Corre por la orilla": "6868 0066 6868 8888 5a5a 0066 7777 6600", "Sale, se ríe y se mete": "0066 6600 0066 6600 6060 6666 7777 6600", "Casi": "8088 8088 8088 8088 a8a8 a8a8 7777 6600", "Te saca la lengua": "6060 0606 6060 0606 6060 0666 6666 7700",
                                              "A todo lo que da": "7878 7878 7878 aaaa 7777 7878 8888 6600", "Se cierra la válvula": "6060 6060 6666 6666 8888 8888 7777 8600", "Te espero allá": "8686 8686 8686 7777 a5a5 8686 7777 6600", "Se escapó": "8600 0066 6060 0600"}}, doce=True),
    ),
    climax=llegadas({
        "Un montículo se mueve": "- > hondo:35 .35 + zambullida .3", "No me alcanzas": "remolino 12 .4 > hondo:35 .42 + muela .4", "Corre por la orilla": "- > hondo:35 .4", "Sale, se ríe y se mete": "siseo 10 .3 > hondo:28 .42 + zambullida .35", "Casi": "cascabel 12 .4 > hondo:35 .44 + muela .4",
        "Te saca la lengua": "- > hondo:26 .4 + cristal .2", "A todo lo que da": "remolino 16 .45 > hondo:35 .5 + muela .6 + platos .35 > corteza x..x..x..xxx .4", "Se cierra la válvula": "- > hondo:28 .45 + reja .4", "Te espero allá": "presion 16 .42 6 > hondo:35 .52 + muela .7 + reja .5 + platos .35", "Se escapó": "- > hondo:35 .42 + reja .5"}),
    mesa_="""
        M marimba 0 madera tema
        M su_voz 0 serpiente tema
        M ocarina 0 madera tema hueco=380-12000 eco=-17
        M zampoña 0 madera tema hueco=380-13000 eq=2600/2.5/.7
        M piedra 0 piedra tema
        M el_caballero -4 madera pan=-.35 cede=3
        M se_ríe -4.5 serpiente pan=.35 cede=3
        M marimba_que_dobla -4 madera cede=2 pan=-.15
        B cuerda_tensa 0 bajo hueco=36-3000
        B bajo_ácido -.5 bajo hueco=55-3600
        R arpa -5 arpa ancho=1.4 cede=4
        R kalimba -7 madera ancho=1.5 cede=4 hueco=400-12000
        R cañas -4.5 clarinete ancho=1.3 cede=3
        R colchón_de_cañas -8 pad hueco=150-3000
        C tambor_afinado -.5 riff
        C su_cola -5 agudos hueco=1700-13000
        C golpes_hondos -1 hondo
        C llegadas 0 llegadas
        A río -9 textura hueco=300-9000
        A lejos -3.5 lejos sala=-7
        A carrera_lejana -8 golpes_lejanos hueco=500-10000
    """,
    espacio=Espacio(salas={A: (2.6, 5500), R: (1.7, 6500), M: (1.4, 7000), B: (0.35, 1500), P: (0.7, 8000), C: (1.2, 6500)}, resonancias=((330, 0.3, 1), (494, 0.28, 1)), eco=4, bombeo=0.10),
    cortes={("No me alcanzas", 7): "#########...", ("Corre por la orilla", 7): "#########...", ("A todo lo que da", 7): "#########..."},
)
