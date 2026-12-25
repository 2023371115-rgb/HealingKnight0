"""
RINOVIRUS DEL CORNETE, EL REY DEL ESTORNUDO (jefe de la Nariz): SU ALTEZA ESTORNUDÍSIMA (160 BPM, Si bemol mayor). 80 compases, 2 min.

Un reyecito presumido que rebota por las paredes y no puede llegar al final de su propia fanfarria: siempre le gana el estornudo. El tema
bota como una pelota (la misma nota, cada vez más seguida), se hincha por semitonos, aaah… aaah…, y revienta donde no toca. Trompeta con
émbolo, clarinete que resbala y una polca a toda velocidad. En «Mmmmm…» la presión sube ocho compases enteros antes de estallar.
"""
from forma_mundos import Motivo, Seccion, escrito, tema
from mesa_mundos import Espacio
from compositor_v7 import A, B, C, M, P, R
import instrumentos_respiratorio as ir
from taller import figura
from taller_jefes import acordes, bajo, bateria, capa_de_fondo, jefe, llegadas, partitura, pasan, voz

ESCALA = {10, 0, 2, 3, 5, 7, 9, 6, 4, 11}
FORMA = (
    Seccion("Abran paso", "Intro", 4, "Bb F Bb F7", fuerza=(0.86, 0.96)),
    Seccion("El rey rebota", "A", 8, "Bb Bb Eb F Bb Gm Cm,F Bb", fuerza=(0.94, 0.97)),
    Seccion("Atrápame, latita", "A", 8, "Gm D Gm D Eb Bb C7 F7", fuerza=(0.94, 0.98)),
    Seccion("Un regalito", "B", 8, "Eb Ebm Bb G7 Cm Cm F F", fuerza=(0.90, 0.95)),
    Seccion("Mmmmm", "B", 8, "F F#dim G G#dim A Bbdim Bdim F7", fuerza=(0.86, 1.0), pausa=(7, 8, 16)),
    Seccion("Pufff", "Clímax", 8, "Bb Eb F Bb G7 Cm F7 Bb", fuerza=(1.0,)),
    Seccion("Creo que me pasé", "B", 8, "Gm Cm D Gm Eb Cm D D", fuerza=(0.88, 0.93)),
    Seccion("Otra vez no", "A", 8, "Bb Bb Eb F Bb Gm Cm,F Bb", fuerza=(0.94, 0.98)),
    Seccion("El peor resfriado", "Clímax", 8, "Gm Eb Cm D Gm Bb Cm,D Gm", fuerza=(1.0,)),
    Seccion("Todos a estornudar", "Clímax", 8, "Bb Eb C7 F7 Bb Eb Bb,F7 Bb", fuerza=(1.0,)),
    Seccion("Abdica", "Resolución", 4, "Bb Eb F7 Bb", fuerza=(0.92, 0.86)),
)

TEMA = partitura({
    "Abran paso": "Bb4/2! D5/1 F5/1 Bb5/6! r/2 A5/1 Bb5/1 C6/2 | A5/2! F5/1 C5/1 F5/8! r/4 | D5/2! F5/1 Bb5/1 D6/6! r/2 C6/1 D6/1 Eb6/2 | C6/2! A5/1 F5/1 Eb5/2! C5/2 A4/2! C5/2 F5/2! r/2",
    "El rey rebota": "Bb4/4! Bb4/3! Bb4/3! Bb4/2 Bb4/2 C5/1 D5/1 | F5/4! D5/2 Bb4/2 F5/2! G5/2 F5/4 | Eb5/4! Eb5/3! Eb5/3! Eb5/2 Eb5/2 F5/1 G5/1 | A5/4! F5/2 C5/2 A5/2! Bb5/2 A5/4 | Bb5/3! F5/1 D5/2 F5/2 Bb5/2! A5/2 G5/2 F5/2 | G5/3! D5/1 Bb4/2 D5/2 G5/2! F5/2 Eb5/2 D5/2"
                     " | C5/2! Eb5/2 G5/2! Eb5/2 F5/2^ F#5/2^ G5/2^ G#5/2^ | r/4 D6/2! r/2 Bb5/2! r/6",
    "Atrápame, latita": "G5/1! F#5/1 G5/1 A5/1 Bb5/2! D6/2 G5/2! Bb5/2 D5/2! G5/2 | C6/1! B5/1 C6/1 A5/1 F#5/2! A5/2 D5/2! F#5/2 A5/2 C6/2 | Bb5/1! A5/1 Bb5/1 G5/1 D5/2! G5/2 Bb5/2! D6/2 G6/4 | F#6/2! D6/2 A5/2 F#5/2 D5/4! r/4"
                        " | G5/1! F5/1 G5/1 Bb5/1 Eb6/2! Bb5/2 G5/2! Bb5/2 Eb5/4 | F5/1! E5/1 F5/1 Bb5/1 D6/2! Bb5/2 F5/2! Bb5/2 D5/4 | E5/2! G5/2 Bb5/2 C6/2 E6/2! D6/2 C6/2 Bb5/2 | A5/2! C6/2 Eb6/2! C6/2 F5/4! r/4",
    "Un regalito": "Eb3/3!^ G3/5^ Bb3/6^ G3/2 | Gb3/3!^ Bb3/5^ Eb4/8 | D4/3!^ Bb3/5^ F3/6^ D3/2 | F3/3!^ B3/5^ D4/8 | Eb4/3!^ C4/5^ G3/6^ Eb3/2 | C4/3!^ D4/1^ Eb4/4 G4/8 | F4/3!^ Eb4/5^ C4/4^ A3/4 | F3/2! r/2 A3/2! r/2 C4/2! r/6",
    "Mmmmm": "F4/4! A4/4 C5/4! A4/4 | F#4/4! A4/4 C5/4! Eb5/4 | G4/3! B4/3 D5/2 G4/3! B4/3 D5/2 | G#4/3! B4/3 D5/2 F5/3! D5/3 B4/2 | A4/2! C#5/2 E5/2 C#5/2 A4/2! C#5/2 E5/2 A5/2 | Bb4/2! C#5/2 E5/2 G5/2 Bb5/2! G5/2 E5/2 C#5/2"
             " | B4/1! D5/1 F5/1 G#5/1 B5/1! G#5/1 F5/1 D5/1 B4/1! D5/1 F5/1 G#5/1 B5/1! D6/1 F6/1 G#5/1 | C6/1! C6/1 C#6/1 C#6/1 D6/1! D6/1 Eb6/1 Eb6/1 r/8",
    "Pufff": "Bb5/2! Bb5/1 Bb5/1 F5/2! Bb5/2 D6/4! Bb5/4 | Eb6/2! D6/1 C6/1 Bb5/2! G5/2 Eb5/4! G5/4 | A5/2! A5/1 A5/1 F5/2! A5/2 C6/4! A5/4 | D6/2! C6/1 Bb5/1 A5/2! Bb5/2 F5/4! r/4 | B5/2! B5/1 B5/1 G5/2! B5/2 D6/4! F6/4 | Eb6/2! D6/1 C6/1 B5/2! C6/2 G5/4! Eb5/4"
             " | C6/2! A5/2 F5/2! A5/2 C6/2! Eb6/2 C6/2! A5/2 | Bb5/2! F5/2 D5/2! F5/2 Bb5/4! r/4",
    "Creo que me pasé": "D5/6! Bb4/2 G4/8 | Eb5/6! C5/2 G4/8 | F#4/4! A4/4 D5/6! C5/2 | Bb4/4! A4/2 G4/2 D4/6! r/2 | G4/6! Bb4/2 Eb5/8 | C5/6! Eb5/2 G5/8 | F#5/2! r/2 D5/2! r/2 A4/2! r/2 F#4/2! r/2 | C5/2^ C#5/2^ D5/2^ Eb5/2^ r/2 F#5/2! r/4",
    "Otra vez no": "Bb4/4! Bb4/3! r/1 Bb4/2! r/2 D5/2! r/2 | F5/2! r/2 F5/2! F#5/1^ G5/1^ r/4 D6/2! r/2 | Eb5/4! Eb5/3! r/1 Eb5/2! r/2 G5/2! r/2 | A5/2! r/2 A5/2! Bb5/1^ B5/1^ r/4 F6/2! r/2 | D6/3! Bb5/1 F5/2! Bb5/2 D6/3! Bb5/1 F5/2 D5/2 | Bb5/3! G5/1 D5/2! G5/2 Bb5/3! G5/1 D5/2 Bb4/2"
                   " | C5/1! D5/1 Eb5/1 F5/1 G5/2! Eb5/2 A5/1! Bb5/1 C6/1 D6/1 Eb6/2! C6/2 | D6/2! r/2 Bb5/2! r/2 F5/2! D5/2 Bb4/2! r/2",
    "El peor resfriado": "G4/3! G4/1 Bb4/2! A4/2 G4/4! D4/4 | Eb4/3! G4/1 Bb4/2! Eb5/2 D5/4! Bb4/4 | C5/3! C5/1 Eb5/2! D5/2 C5/4! G4/4 | F#4/3! A4/1 D5/2! C5/2 A4/4! F#4/4 | G4/2! Bb4/2 D5/2! G5/2 F#5/2! G5/2 D5/4 | F5/2! D5/2 Bb4/2! D5/2 F5/2! G5/2 F5/4"
                         " | Eb5/2! C5/2 G4/2! C5/2 D5/2! A4/2 F#4/2! A4/2 | G4/4! D4/4 G4/4! r/4",
    "Todos a estornudar": "F5/2! Bb5/2 D6/2! Bb5/2 F6/4! D6/4 | Eb6/2! Bb5/2 G5/2! Bb5/2 Eb6/4! G5/4 | E5/2! G5/2 C6/2! E6/2 D6/2! C6/2 Bb5/2! G5/2 | A5/2! C6/2 Eb6/2! C6/2 A5/2! F5/2 C6/4 | Bb5/4! Bb5/3! Bb5/3! Bb5/2 Bb5/2 C6/1 D6/1 | Eb6/4! Eb6/3! Eb6/3! Eb6/2 Eb6/2 D6/1 C6/1"
                          " | D6/2! Bb5/2 F5/2! D5/2 C5/2! F5/2 A5/2! C6/2 | Bb5/2! r/2 F5/2! r/2 Bb5/4! r/4",
    "Abdica": "Bb4/2! Bb4/2 Bb4/3! Bb4/4! Bb4/5! | Eb5/4! D5/2 C5/2 Bb4/8 | C5/2^ C#5/2^ D5/2^ Eb5/2^ r/8 | r/4 Bb5/2! r/2 Bb4/4! r/4",
})
CORTE = partitura({   # la corte: flautín y clarinete que lo adulan
    "El rey rebota": "r/16 | r/8 Bb5/1! C6/1 D6/1 F6/1 D6/2! r/2 | r/16 | r/8 C6/1! D6/1 Eb6/1 F6/1 C6/2! r/2 | r/16 | r/16 | r/16 | r/8 F6/1! D6/1 Bb5/1 F5/1 Bb5/2! r/2",
    "Pufff": "D6/4! F6/4 Bb6/8! | G6/4! Eb6/4 Bb5/8! | C6/4! F6/4 A6/8! | Bb6/2! A6/2 F6/2! D6/2 Bb5/4! r/4 | D6/4! G6/4 B6/8! | G6/4! Eb6/4 C6/8! | A6/4! Eb6/4 C6/4! Eb6/4 | D6/1! F6/1 Bb6/1 F6/1 D6/1! F6/1 Bb6/1 F6/1 Bb6/4! r/4",
    "Creo que me pasé": "r/16 | r/12 G5/1! Eb5/1 C5/2 | r/16 | r/8 D5/1! G5/1 Bb5/1 D6/1 r/4 | r/16 | r/12 Eb6/1! C6/1 G5/2 | r/16 | r/16",
    "Todos a estornudar": "D6/4! Bb5/4 D6/8 | G6/4! Eb6/4 Bb6/8! | G6/4! E6/4 C6/8! | Eb6/4! C6/4 A5/8! | F6/2! D6/2 F6/2! D6/2 F6/2! D6/2 Bb6/4! | G6/2! Eb6/2 G6/2! Eb6/2 G6/2! Eb6/2 Bb6/4! | F6/4! D6/4 Eb6/4! C6/4 | D6/2! r/2 Bb5/2! r/2 Bb6/4! r/4"})
METAL = partitura({   # Combate: los trombones, que le empujan el estornudo
    "Abran paso": "Bb2/2! r/14 | F3/2! r/6 F3/2! r/6 | Bb2/2! r/14 | F3/2! r/2 F3/2! r/2 A3/2! r/2 C4/2! r/2", "El rey rebota": "r/2 Bb3/2 r/2 Bb3/2 r/2 Bb3/2 r/2 Bb3/2 | Bb3/2! r/6 D4/2! r/6 | r/2 G3/2 r/2 G3/2 r/2 G3/2 r/2 G3/2 | A3/2! r/6 C4/2! r/6 | Bb3/2! r/2 F3/2! r/2 Bb3/2! r/2 D4/2! r/2 | G3/2! r/2 D3/2! r/2 G3/2! r/2 Bb3/2! r/2 | C3/2! r/2 Eb3/2! r/2 F3/2! F3/2 A3/2! A3/2 | r/4 Bb3/2! r/2 Bb2/2! r/6",
    "Atrápame, latita": "G3/2! r/4 G3/1 G3/1 D3/2! r/6 | D3/2! r/4 D3/1 D3/1 A3/2! r/6 | G3/2! r/4 G3/1 G3/1 Bb3/2! r/2 D4/2! r/2 | F#3/2! r/2 A3/2! r/2 D3/4! r/4 | Eb3/2! r/4 Eb3/1 Eb3/1 Bb3/2! r/6 | Bb2/2! r/4 Bb2/1 Bb2/1 F3/2! r/6 | C3/2! r/2 E3/2! r/2 G3/2! r/2 Bb3/2! r/2 | A3/2! F3/2 C3/2! F3/2 A3/4! r/4",
    "Un regalito": "r/12 Bb3/2! r/2 | r/12 Bb3/2! r/2 | r/12 F3/2! r/2 | r/8 B3/2! r/2 B3/2! r/2 | r/12 G3/2! r/2 | r/12 G3/2! r/2 | A3/2! r/6 A3/2! r/6 | F3/2! F3/2 A3/2! A3/2 C4/2! r/6", "Mmmmm": "F3/2! r/14 | F#3/2! r/6 F#3/2! r/6 | G3/2! r/6 G3/2! r/6 | G#3/2! r/2 G#3/2! r/2 B3/2! r/2 D4/2! r/2 | A3/2! r/2 A3/2! r/2 C#4/2! r/2 E4/2! r/2 | Bb3/2! Bb3/2 C#4/2! C#4/2 E4/2! E4/2 C#4/2! C#4/2 | B3/1! B3/1 B3/1 B3/1 D4/1! D4/1 D4/1 D4/1 F4/1! F4/1 F4/1 F4/1 D4/1! D4/1 D4/1 D4/1 | Eb4/2! Eb4/2 Eb4/2! Eb4/2 r/8",
    "Pufff": "Bb2/2! F3/2 Bb3/2! F3/2 Bb2/2! F3/2 Bb3/2! D4/2 | Eb3/2! Bb3/2 G3/2! Bb3/2 Eb3/2! Bb3/2 G3/2! Eb3/2 | F3/2! C4/2 A3/2! C4/2 F3/2! C4/2 A3/2! F3/2 | Bb3/3! Bb3/3! F3/2! D3/2! F3/2 Bb3/2! r/2 | G3/2! D4/2 B3/2! D4/2 G3/2! D4/2 B3/2! G3/2 | C3/2! G3/2 Eb3/2! G3/2 C4/2! G3/2 Eb3/2! C3/2 | F3/3! F3/3! A3/2! C4/3! C4/3! Eb4/2! | D4/2! Bb3/2 F3/2! Bb3/2 Bb2/4! r/4",
    "Creo que me pasé": "G3/2! r/14 | r/8 C3/2! r/6 | D3/2! r/14 | r/8 G3/2! r/6 | Eb3/2! r/14 | r/8 C3/2! r/6 | D3/2! r/2 F#3/2! r/2 A3/2! r/2 D4/2! r/2 | D3/2! r/8 D4/2! r/4", "Otra vez no": "Bb2/2! r/5 Bb2/2! r/1 F3/2! r/4 | Bb2/2! r/2 Bb2/2! r/6 Bb3/2! r/2 | Eb3/2! r/5 Eb3/2! r/1 Bb3/2! r/4 | F3/2! r/2 F3/2! r/6 A3/2! r/2 | Bb3/3! Bb3/3! F3/2! Bb3/3! Bb3/3! D3/2! | G3/3! G3/3! D3/2! G3/3! G3/3! Bb2/2! | C3/2! Eb3/2 G3/2! Eb3/2 F3/2! A3/2 C4/2! A3/2 | Bb3/2! r/2 F3/2! r/2 D3/2! F3/2 Bb2/2! r/2",
    "El peor resfriado": "G2/2! G2/1 G2/1 r/2 G2/2 Bb2/2! A2/2 G2/2! r/2 | Eb3/2! Eb3/1 Eb3/1 r/2 Eb3/2 G3/2! F3/2 Eb3/2! r/2 | C3/2! C3/1 C3/1 r/2 C3/2 Eb3/2! D3/2 C3/2! r/2 | D3/2! D3/1 D3/1 r/2 D3/2 F#3/2! E3/2 D3/2! C3/2 | G2/3! D3/3! G3/2! Bb3/3! G3/3! D3/2! | Bb2/3! F3/3! Bb3/2! D4/3! Bb3/3! F3/2! | C3/2! G3/2 Eb3/2! G3/2 D3/2! A3/2 F#3/2! A3/2 | G3/4! D3/4! G2/4! r/4",
    "Todos a estornudar": "Bb2/2! r/2 F3/2! r/2 Bb2/2! r/2 F3/2! r/2 | Eb3/2! r/2 Bb3/2! r/2 Eb3/2! r/2 Bb3/2! r/2 | C3/2! E3/2 G3/2! Bb3/2 C4/2! Bb3/2 G3/2! E3/2 | F3/2! A3/2 C4/2! Eb4/2 C4/2! A3/2 F3/2! C3/2 | Bb2/4! Bb2/3! Bb2/3! Bb2/2 Bb2/2 F3/2! | Eb3/4! Eb3/3! Eb3/3! Eb3/2 Eb3/2 Bb3/2! | D3/2! F3/2 Bb3/2! F3/2 F3/2! A3/2 C4/2! Eb4/2 | Bb3/2! r/2 F3/2! r/2 Bb2/4! r/4", "Abdica": "Bb2/2! r/14 | Eb3/2! r/14 | F3/2! r/6 r/8 | r/4 Bb3/2! r/2 Bb2/4! r/4"})

TUBA = {
    "Abran paso": "R---....R---.... R-------......v. R---....R---.... R...V...R.r.v...", "El rey rebota": "R...R..R..R.R... R.......V....... R...R..R..R.R... R.......V..t..v. R...V...R...V... R..R..V.R....... R.r.V.v.R.r.V.v. ....R...R.......", "Atrápame, latita": "R...V...R...V... R..R..R......v.. R.....v.R.....V. R.......V....... R...V...R.t.V... R..R..R.V..V..V. R...V...T...V... R.r.V.v.R.......",
    "Un regalito": "R-------........ R-------........ R-------........ R-------....V--- R-------........ R-------....V--- R---....R---.... R...R...R.......", "Creo que me pasé": "R-------........ ........R------- R-------........ ........R------- R-------........ ........R------- R...R...R...R... R...........R...", "Abdica": "R-------........ R-------....V--- R---............ ....R...R---....",
}
MOCO = {
    "Un regalito": "R^-----r--...... R^-----v--...... R^-----r--..v--- R^-----v--...... R^-----r--...... R^-----v--..o--- R^---v--R^---t-- R.r.R.r.O.......", "Mmmmm": "R............... R.......R....... R...R...R...R... R...R...R...R... R.r.R.r.R.r.R.r. R.r.R.r.R.r.R.r. RrrrRrrrRrrrRrrr O.o.O.o.........", "Pufff": "R.rrV.vvR.rrV.vv R.rrV.vvR.rrV.vv R.rrV.vvR.rrV.vv R.rrV.vvR.t.V... R.rrV.vvR.rrV.vv R.rrV.vvR.rrV.vv R.rrT.ttV.vvS.ss R.v.R.v.R.......",
    "Otra vez no": "R......rR.r..... R...R.......R... R......rR.r..... R...R.......R... R.r.V.v.R.r.V.v. R.r.V.v.R.r.V.v. R.t.V.t.R.t.V.t. R...R...R.v.R...", "El peor resfriado": "R.rr..r.T.f.R... R.rr..r.T.f.R... R.rr..r.T.f.R... R.rr..r.T.f.R.s. R..V..O.T..R..V. R..V..O.T..R..V. R.v.T.v.R.v.T.v. R...V...R.......", "Todos a estornudar": "R.rrV.vvR.rrV.vv R.rrV.vvR.rrV.vv R.t.V.s.O.s.V.t. R.t.V.s.O.s.V.t. R...R..R..R.r.V. R...R..R..R.r.V. R.v.T.v.R.v.T.v. R...V...R.......",
}
RITMO = bateria({   # una polca que se tropieza: ningún compás pisa igual que el de antes
    "bombo_seco": {"Abran paso": "X............... X.......X....... X............... X...X...X...X...", "El rey rebota": "X...X..X..X.X... X.......X....... X...X..X..X.X... X.......X..X..X. X.....X.X.....X. X..X..X.X....... X...X...X.X.X.X. ....X...X.......",
                   "Atrápame, latita": "X.......X....... X..X..X......... X.....X.X.....X. X...........X... X.X.....X.X..... X..X..X.X..X..X. X...X...X...X... X.X.X.X.........", "Un regalito": "X............... X.........X..... X...X........... X...........X..X X............... ......X...X..... X.......X....... X...X...X.......",
                   "Mmmmm": "X............... ........X....... X.......X....... X..X....X..X.... X...X...X...X... X...X...X...X... X.X.X.X.X.X.X.X. X.X.X.X.........", "Pufff": "X...X.X.X...X.X. X..X..X.X...X... X...X...X..X..X. X.X...X.X....... X...X.X.X...X.X. XX..X...XX..X... X..X..X.X..X..X. X...X...X.......",
                   "Creo que me pasé": "X............... ..........X..... ....X........... ........X....... X............... ..........X..... X...X...X...X... X...........X...", "Otra vez no": "X......X..X..... X...X.......X... X......X..X..... X...X.......X... X..X..X.X..X..X. X.....X.X.....X. X.X.X.X.X.X.X.X. X...X...X.X.X...",
                   "El peor resfriado": "X.x....xX.X..... X.x....xX.....X. X..xX...X.X..... X.x...X.X..X..X. X..X..X.X..X..X. X.X.X...X.X.X... XxX.XxX.XxX.XxX. X...X...X.......", "Todos a estornudar": "X...X...X..X..X. X.X.X...X.X.X... X..X..X.X..X..X. XxxxXxxxXxxxXxxx X...X..X..X.X... X...X..X..X.X.X. X...X...X...X... X...X...X.......", "Abdica": "X...X..X..X.X... X............... X............... ....X...X......."},
    "caja_militar": {"Abran paso": "xoxoxoxo........ xxxx............ xoxoxoxoxoxoxoxo xxxxxxxxXxxxXxxx", "El rey rebota": "..x...x......... ....X.X.....X.X. ..x...x......... ....X.X.X..x..x. ..X...X...X...X. ....X..x....X..x x.x.x.x.x.x.x.x. ........X.......", "Atrápame, latita": "..X...X...X...X. ........X.X.XXXX ....X..x....X..x ....X.X.X....... ..X..xX...X..xX. ......X......X.. ..X...X...X...X. ........XXXXXXXX",
                     "Mmmmm": ". . ....x.......x... ..x...x...x...x. x.x.x.x.x.x.x.x. ..xx..xx..xx..xx xxxxxxxxxxxxxxxx XXXXXXXX........", "Pufff": "..X...X...X...X. ....X..x....XX.. ..X..X....X..X.. ..X.X...X.XXXXXX ..X...X...X...X. ..X...XX..X...XX ..X.X..X..X.X..X ....X...XXXXXXXX", "Otra vez no": "..........X..... .......xxx...... ..........X..... .......xxx...... ..X..X....X..X.. ....X..X....X..X x.X.x.X.x.X.x.X. ..X...X...X.XXXX",
                     "Todos a estornudar": "..X...X......... ....X..x....X.XX ..X..X..X..X..X. xXxXxXxXxXxXxXxX ..........X...X. ..........X..XXX ..X..x..X..x..X. ..X...X...XXXXXX", "Abdica": "xxxx............ . x...x........... ........xxxx...."},
    "caja": {"El peor resfriado": "........X....... ........X..x.... ....X.......X... ......X...X..... ....X.......X..x ...X...X...X...X .X...X...X...X.. ....X.......XXXX", "Creo que me pasé": ". ............x... . ........x....... . ............x... . ..........X.....", "Un regalito": "........X....... . ........X......x ....X.......X... ........X....... ............X... ....X.......X... .......XX.XX...."},
    "palmada_húmeda": {"El rey rebota": "....X.......X... . ....X.......X... . ....X.......X... ....X.X.....X... . .", "Un regalito": "........X....... . ....X........... . ........X....... . . ......X.X.X.....", "Otra vez no": "............X... . ............X... . ....X.......X... . . .", "Pufff": "....X.......X... . ....X.......X... . ....X..X....X... ....X.......X... . ."},
    "caja_china": {"Atrápame, latita": "xxxx....xxxx.... x.x.x.x......... . . ....xxxx....xxxx . . .", "Creo que me pasé": "x............... . .....x..x....... . ..........x..... . x...x...x...x... .", "El rey rebota": ". ..x.x........... . . . . . .", "Todos a estornudar": ". . x.x.x.x.x.x.x.x. . . . . ."}, "gotas": {"Un regalito": "....x.....x..... x.......x.x..... ......x.......x. ..x.....x....... ....x..x..x..x.. x.......x....... ......x...x...x. .", "Creo que me pasé": "........x....... ....x........... . ..x.......x..... ......x......... . x.......x....... ."},
    "agarrado": {"El rey rebota": ". ............X... . ............X... . . . ........X.......", "Pufff": "............X... . ............X... . . ............X... . .", "Todos a estornudar": "............X... . . . . . ............X... .", "Otra vez no": "............X... . ............X... . . . . ."}, "charles": {"Atrápame, latita": "..x...x...x...x. . x...x...x...x... . ..x...x...x...x. . xxxxxxxxxxxxxxxx .", "Pufff": "..x...x...x...x. . x.xxx.xxx.xxx.xx . ..x...x...x...x. . x..x..x.x..x..x. .", "El peor resfriado": "x.x.x.x.x.x.x.x. . x.x.x.x.x.x.x.x. . xxxxxxxxxxxxxxxx . . .", "Mmmmm": ". . . . ..x...x...x...x. ..x...x...x...x. xxxxxxxxxxxxxxxx ."},
    "platos_mano": {"Abran paso": "1000 . 1000 .", "El rey rebota": "1000 . . . 1000 . . 0010", "Pufff": "1000 0010 1000 . 1000 0010 1000 .", "El peor resfriado": "1000 . 1000 . 1000 . 1000 .", "Todos a estornudar": "1010 1010 1000 1000 1000 1000 1010 0010", "Atrápame, latita": "1000 . . . 1000 . . ."},
    "estornudos": {"El rey rebota": ". . . . . . . 0100", "Pufff": "1000 . . . . . . .", "Otra vez no": ". 0001 . 0001 . . . .", "Creo que me pasé": ". . . . . . . 00g0", "Todos a estornudar": "1000 0010 1000 0010 1000 1000 . .", "Abdica": ". . . 0100", "El peor resfriado": "1000 . . . 1000 . . ."},
    "timbales": {"Abran paso": "xxxx............ ........xxxxxxxx xxxx............ xxxxxxxxXXXXXXXX", "Mmmmm": "x............... x.......x....... x.......x....... x...x...x...x... x.x.x.x.x.x.x.x. x.x.x.x.x.x.x.x. xxxxxxxxxxxxxxxx xxxxxxxx........", "El peor resfriado": "X.......X....... X...........X... X.......X....... X.....X.X..X..X. X..X..X......... X.......X.X.X... X.X.X.X.X.X.X.X. X...X...X.......",
                 "Todos a estornudar": "X.......X....... X...X........... X..X..X.X..X..X. X...X...X...X... X...X..X..X.X... X............... X.......X....... X...X...X.......", "Abdica": "xxxx............ . x............... ....X..........."},
}, charles={"zigzag": 0.1}, timbales={"tonos": ("R",)})

FICHA = jefe(
    nombre="Respiratorio_RinovirusCornete", titulo="Su Alteza Estornudísima", idea="un reyecito que rebota por las paredes y nunca logra terminar su fanfarria: siempre le gana el estornudo", bpm=160, tonica=10, escala=ESCALA, forma=FORMA, tema=TEMA,
    protagonistas=(
        voz("sordina", "sordina", tema("Abran paso", "El rey rebota", "Otra vez no", "Abdica"), tema=True), voz("clarinete", "moco", tema("Atrápame, latita", "Mmmmm", "Creo que me pasé"), tema=True), voz("baboso", "baboso", tema("Un regalito"), tema=True),
        voz("trompetas", "trompeta", tema("Pufff", "El peor resfriado", "Todos a estornudar"), tema=True), voz("trombones que doblan", "trombon", tema("El peor resfriado", octava=-1), g=0.9), voz("la corte", "flautin", escrito(CORTE)),
        bajo("tuba", "tuba", TUBA, 31, ESCALA, puerta=0.8), bajo("moco", "bajo de moco", MOCO, 31, ESCALA, puerta=0.8, curva={"Un regalito": (0.4, 0.75), "Mmmmm": (0.05, 1.0), "Pufff": 0.7, "Otra vez no": (0.4, 0.65), "El peor resfriado": 0.72, "Todos a estornudar": 0.75}),
    ),
    secundarios=(
        acordes("polca", "cuerdas cortas", {"El rey rebota": figura("*...*..*..*.*...", "..*...*...*...*.", "*...*..*..*.*...", "....*.*.....*.*.", "..*...*...*...*.", "..*..*....*..*..", "*...*...*...*...", "................", v=0.66), "Atrápame, latita": figura("..*...*...*...*.", "*..*..*.........", "..*.*...*.*.....", "*...*...*.......", "..*..**...*..**.", "*..*..*.*..*..*.", "..*...*...*...*.", "*.*.*.*.........", v=0.66), "Pufff": figura("..*...*...*...*.", "..**..*...**..*.", "*...*...*..*..*.", "*.*...*.*.......", "..*...*...*...*.", "**..*...**..*...", "*..*..*.*..*..*.", "*...*...*.......", v=0.72), "Otra vez no": figura("............*...", "*...*...........", "............*...", "*...*...........", "*..*..*.*..*..*.", "..*...*...*...*.", "................", "*...*...*.*.*...", v=0.66), "Todos a estornudar": figura("*.*.*.*.*.*.*.*.", "..*...*...*...*.", "*..*..*.*..*..*.", "****************", "*...*..*..*.*...", "*...*..*..*.*...", "..*...*...*...*.", "*...*...*.......", v=0.7), "Mmmmm": figura("*...............", "*.......*.......", "*...*...*...*...", "*...*...*...*...", "*.*.*.*.*.*.*.*.", "*.*.*.*.*.*.*.*.", "****************", "********........", v=0.66)}, entre=(55, 74), abre=0.45),
        acordes("clarinetes", "clarinetes", {"Un regalito": figura("*-----..........", "......0.1.2.1.0.", v=0.62), "Creo que me pasé": figura("*---------------", "........*-------", "*-------*---*---", "................", "*-----*---------", v=0.55), "Atrápame, latita": figura("0.......2.......", v=0.6), "Abdica": figura("*---------......", v=0.55), "El peor resfriado": figura("*---*---*---*---", v=0.66), "Abran paso": figura("*-------*-*-*-*-", "*-------........", v=0.62)}, entre=(53, 72), abre=0.4),
        acordes("cristales", "copo", {"Creo que me pasé": figura("0.1.2.1.........", "........2.1.0...", "0..1..2..1......", "............0.1.", "..0...1...2...1.", "0.1.2...........", "................", "0123............", v=0.62), "El rey rebota": figura("............0121", "................", v=0.6), "Todos a estornudar": figura("0120120120120120", v=0.58), "Mmmmm": figura("................", "................", "0...1...2...1...", "0..1..2..1..0.1.", "0.1.2.1.0.1.2.1.", "0.1.2.1.0.1.2.1.", "0121012101210121", "01210121........", v=0.6)}, entre=(76, 93)),
        voz("empujones", "trombones", escrito(METAL), vel=0.9, puerta=0.75),
    ),
    percusion=RITMO, motivo=Motivo((0, 4, 7, 10, 12, 14, 15), (4, 3, 3, 2, 2, 1, 1), "R! R! R! R R 2 3"),
    ambiente=(
        capa_de_fondo("viento en el cornete", "viento", lambda c: ir.ventisca(c.p.n, 17, 10), 0.6),
        pasan("la nariz por dentro", "lejos", {
            "Abran paso": "0.8 resoplido .7 -.4 | 2.8 resoplido .7 .4", "El rey rebota": "1.12 goteo .6 .5 | 3.12 goteo .6 -.5 | 6.8 aspira .7 0", "Atrápame, latita": "0.0 embolo .5 -.6 | 2.8 embolo .5 .6 | 4.0 embolo_baja .5 -.6 | 6.8 resoplido .7 .5", "Un regalito": "0.8 goteo .8 -.5 | 1.8 goteo .8 .5 | 3.0 goteo .8 -.3 | 4.8 goteo .8 .4 | 5.8 goteo .8 -.5 | 7.8 goteo .8 0",
            "Mmmmm": "0.0 soplo .6 0 | 2.0 aspira .6 -.3 | 4.0 aspira .7 .3 | 6.0 aspira .8 0", "Pufff": "3.12 resoplido .6 .5 | 7.8 resoplido .6 -.5", "Creo que me pasé": "0.12 goteo .7 .4 | 2.0 resoplido .7 -.4 | 4.12 goteo .7 -.4 | 6.0 resoplido .6 .4 | 7.0 aspira .6 0", "Otra vez no": "1.4 aspira .6 -.3 | 3.4 aspira .6 .3 | 6.0 goteo .6 .5", "El peor resfriado": "0.0 soplo .6 0 | 4.0 soplo .6 0", "Abdica": "1.8 goteo .7 .4 | 2.0 aspira .7 0"}),
        *bateria({"caja_militar:desfile lejano": {"Abran paso": "xxxx 7070 xxxx 7777", "El rey rebota": "0070 0000 0070 0007 0070 0070 9999 0000", "Atrápame, latita": "a0a0 0a0a a0a0 aaaa a0a0 0a0a aaaa 9900", "Un regalito": "0009 0090 0009 0099 0009 0090 9090 9900", "Mmmmm": "9000 9090 9090 9999 aaaa aaaa 7777 7700", "Pufff": "a7a7 a7a7 a7a7 7777 a7a7 a7a7 7777 9900", "Creo que me pasé": "9000 0009 0090 0009 9000 0009 9999 9000", "Otra vez no": "0070 0700 0070 0700 a7a7 a7a7 7777 9900",
                                                     "El peor resfriado": "b5b5 b5b5 b5b5 7777 b5b5 b5b5 7777 9900", "Todos a estornudar": "a7a7 a7a7 7777 7777 b5b5 b5b5 aaaa 9900", "Abdica": "7000 0009 9000 0900"}}),
    ),
    climax=llegadas({
        "Abran paso": "plato 8 .3 > hondo:34 .4 + platos .4", "El rey rebota": "timbal 10 .35 > hondo:34 .42 + platos .35", "Atrápame, latita": "embolo 6 .3 > hondo:31 .4 + plato .35", "Un regalito": "- > hondo:27 .42", "Mmmmm": "- > hondo:29 .4", "Pufff": "aspira 16 .5 > hondo:34 .58 + estornudo .85 + platos .55",
        "Creo que me pasé": "- > hondo:31 .42 + plato .3", "Otra vez no": "embolo 8 .3 > hondo:34 .42 + plato .35", "El peor resfriado": "timbal 14 .42 > hondo:31 .55 + estornudo .6 + platos .5 > caja x...x...x.x.xxxx .4", "Todos a estornudar": "plato 12 .4 > hondo:34 .52 + estornudo .7 + platos .5 > caja_militar x...x...x.x.xxxx .35", "Abdica": "- > hondo:34 .42 + platos .3"}),
    mesa_="""
        M sordina 0 sordina tema
        M clarinete 0 clarinete tema eco=-22
        M baboso 0 trombon tema
        M trompetas 0 trompeta tema hueco=240-13000 eco=-24
        M trombones_que_doblan -3.5 trombon cede=2 pan=-.15
        M la_corte -5 flautín pan=.3 cede=2
        B tuba -.5 tuba
        B moco 0 bajo hueco=34-3600 eq=85/1.5/.9,420/-2/.8,1200/2/.9
        R polca -4.5 marcato hueco=200-8500
        R clarinetes -6 clarinete ancho=1.4 cede=4
        R cristales -7.5 hielo ancho=1.4 eco=-14 cede=3
        C empujones -1 trombon hueco=100-6500 pan=-.1 cede=4 ancho=1.2
        C llegadas 0 llegadas
        P platos_mano -2 platos hueco=450-13500
        A viento -8 textura hueco=260-11000
        A lejos -3.5 lejos sala=-7
        A desfile_lejano -8 golpes_lejanos hueco=250-9000
    """,
    espacio=Espacio(salas={A: (2.4, 6500), R: (1.5, 7000), M: (1.3, 8000), B: (0.35, 1500), P: (0.7, 8500), C: (1.1, 7000)}, resonancias=((466, 0.25, 1), (932, 0.22, 1)), eco=3, bombeo=0.09),
    cortes={("El rey rebota", 7): "....######....##", ("Atrápame, latita", 7): "############....", ("Pufff", 7): "############....", ("Todos a estornudar", 7): "##############.."},
)
