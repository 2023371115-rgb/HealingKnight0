"""
POLIOVIRUS, EL USURPADOR NEURONAL (jefe de la Médula): EL USURPADOR (174 BPM, Fa sostenido menor). 88 compases, 2 min 1 s.

Sube por dentro de los nervios y quiere el trono. La pelea es una carrera sobre el impulso y la canción también: dos guitarras a la vez, una
tercera aparte, que trepan una escalera (dos pasos arriba, uno atrás) sobre un galope. Cada tanto apaga una fibra: la batería se cae a la
mitad, los instrumentos se quedan a medio gesto, y hay compases donde de plano no te puedes mover. Su himno lo toca un órgano. No hay
medicina que lo cure; lo venció la vacuna, y por eso el último clímax está en La mayor.
"""
import instrumentos_mundos as im
from forma_mundos import Motivo, Seccion, relativa, segunda, tema
from mesa_mundos import Espacio
from compositor_v7 import A, B, C, M, P, R
from taller import figura
from taller_jefes import acordes, bajo, bajo_banda, bateria, capa_de_fondo, grados, guitarra, jefe, linea, llegadas, partitura, pasan, voz

ESCALA = {6, 8, 9, 11, 1, 2, 4, 5, 7}
FORMA = (
    Seccion("Entra por el nervio", "Intro", 8, "F#m F#m F#m F#m D D C# C#", fuerza=(0.82, 0.97)),
    Seccion("Sube por la médula", "A", 8, "F#m D A E F#m D Bm C#", fuerza=(0.94, 0.98)),
    Seccion("Primera fibra", "A", 8, "F#m F#m E E D D C# C#", fuerza=(0.94, 0.97)),
    Seccion("Se apaga una fibra", "B", 8, "F#m G F#m G Em F#m G C#", fuerza=(0.89, 0.94)),
    Seccion("Segunda fibra", "A", 8, "Bm G D A Bm G Em F#", fuerza=(0.95, 0.99)),
    Seccion("El himno del usurpador", "Clímax", 8, "Bm G D A Em G F# F#", fuerza=(1.0,)),
    Seccion("No te puedes mover", "B", 8, "F#m F#m C C F#m F#m C C#", fuerza=(0.92, 0.97), pausa=(7, 8, 16)),
    Seccion("Último impulso", "A", 8, "F#m D E C# F#m D E C#", fuerza=(0.96, 1.0)),
    Seccion("El trono", "Clímax", 8, "F#m D A E Bm D C# C#", fuerza=(1.0,)),
    Seccion("La vacuna", "Clímax", 8, "A E F#m D A E D,E A", fuerza=(1.0,)),
    Seccion("Lo que quedó", "Resolución", 8, "F#m F#m D D C# C# F#m F#m", fuerza=(0.92, 0.82)),
)

TEMA = partitura({
    "Entra por el nervio": "r/12 F#4/1! F#4/1 A4/2 | r/12 F#4/1! F#4/1 C#5/2 | F#4/2! r/2 A4/2! r/2 G#4/2! r/2 B4/2! r/2 | A4/2! r/2 C#5/2! r/2 B4/2! r/2 D5/2! r/2 | A4/1! A4/1 D5/1 D5/1 F#5/2! r/2 A4/1! A4/1 D5/1 D5/1 A5/2! r/2 | D5/1! D5/1 F#5/1 F#5/1 A5/2! r/2 D5/1! D5/1 F#5/1 F#5/1 D6/2! r/2"
                           " | C#5/1! C#5/1 F5/1 F5/1 G#5/1! G#5/1 F5/1 F5/1 C#5/1! C#5/1 F5/1 F5/1 G#5/1! G#5/1 C#6/1 C#6/1 | F6/2! C#6/2 G#5/2! F5/2 C#5/4! r/4",
    "Sube por la médula": "F#4/2! A4/2 G#4/2 B4/2 A4/2! C#5/2 B4/2 D5/2 | C#5/2! E5/2 D5/2 F#5/2 A5/6! r/2 | E5/2! C#5/2 E5/2 A5/2 G#5/2! E5/2 G#5/2 B5/2 | G#5/4! F#5/2 E5/2 B5/6! r/2 | A4/2! C#5/2 B4/2 D5/2 C#5/2! E5/2 D5/2 F#5/2 | F#5/2! A5/2 G#5/2 B5/2 D6/6! r/2"
                          " | D6/2! B5/2 F#5/2 B5/2 D6/2! C#6/2 B5/2 F#5/2 | G#5/2! F5/2 C#5/2 F5/2 G#5/4! r/4",
    "Primera fibra": "C#5/3! A4/3 F#4/2 C#5/2! B4/2 A4/2 B4/2 | C#5/3! E5/3 C#5/2 A4/4! r/4 | B4/3! G#4/3 E4/2 B4/2! A4/2 G#4/2 A4/2 | B4/3! E5/3 B4/2 G#4/4! r/4 | A4/3! F#4/3 D4/2 A4/2! B4/2 C#5/2 D5/2 | F#5/3! E5/3 D5/2 A4/4! r/4 | G#4/2! C#5/2 F5/2 G#5/2 F5/2! C#5/2 G#4/2 C#5/2 | B4/3! G#4/3! F4/2! C#4/4! r/4",
    "Se apaga una fibra": "C#5/12!^ A4/4^ | B4/12!^ G4/4 | C#5/8!^ F#5/8^ | D5/12! r/4 | E5/8!^ B4/8^ | A4/8!^ C#5/4^ F#5/4 | G5/8!^ D5/4^ B4/4 | G#4/4! F4/4 C#4/4! r/4",
    "Segunda fibra": "B4/2! D5/2 C#5/2 E5/2 D5/2! F#5/2 E5/2 G5/2 | F#5/2! G5/2 B5/2 D6/2 B5/6! r/2 | A5/2! F#5/2 A5/2 D6/2 C#6/2! A5/2 F#5/2 A5/2 | C#6/4! B5/2 A5/2 E5/6! r/2 | D5/2! F#5/2 E5/2 G5/2 F#5/2! A5/2 G5/2 B5/2 | B5/2! D6/2 B5/2 G5/2 D5/2! G5/2 B5/2 D6/2 | E6/3! D6/1 B5/2 G5/2 B5/3! E6/1 G6/2 E6/2 | C#6/2! A#5/2 F#5/2 A#5/2 C#6/4! r/4",
    "El himno del usurpador": "F#5/6! D5/2 B4/4! D5/4 | G5/6! F#5/2 D5/8! | A5/6! D5/2 F#5/4! A5/4 | E5/10! r/2 C#5/2 E5/2 | G5/6! E5/2 B4/4! E5/4 | B5/6! A5/2 G5/8! | A#5/4! C#6/4 F#5/4! A#5/4 | C#6/6! B5/2 A#5/4! F#5/4",
    "No te puedes mover": "F#4/1! F#4/1 r/6 A4/1! C#5/1 r/6 | r/8 C#5/1! C#5/1 r/2 F#5/2! r/2 | C5/1! C5/1 r/6 E5/1! G5/1 r/6 | r/8 G5/1! G5/1 r/2 C6/2! r/2 | A4/2! r/2 C#5/2! r/2 F#5/2! r/6 | C#5/2! r/6 A4/2! r/6 | G4/2! r/2 C5/2! r/2 E5/2! r/2 G5/2! r/2 | F5/1! F5/1 G#5/1 G#5/1 C#6/1! C#6/1 F6/1 F6/1 r/8",
    "Último impulso": "F#5/1! A5/1 C#6/1 A5/1 F#5/1! A5/1 C#6/1 F#6/1 E6/1! C#6/1 A5/1 C#6/1 B5/1! A5/1 G#5/1 E5/1 | F#5/1! A5/1 D6/1 A5/1 F#5/1! A5/1 D6/1 A5/1 F#6/4! D6/4 | G#5/1! B5/1 E6/1 B5/1 G#5/1! B5/1 E6/1 G#6/1 E6/1! B5/1 F#6/1 E6/1 C#6/1! B5/1 G#5/1 B5/1 | G#5/1! C#6/1 F6/1 C#6/1 G#5/1! C#6/1 F6/1 C#6/1 G#6/4! F6/4"
                      " | F#6/3! E6/1 C#6/2! A5/2 F#6/3! E6/1 C#6/2! A5/2 | F#6/3! D6/1 A5/2! F#5/2 D5/2! F#5/2 A5/2! D6/2 | E6/3! B5/1 G#5/2! E5/2 G#5/2! B5/2 E6/2! G#6/2 | F6/1! G#6/1 F6/1 C#6/1 G#5/1! C#6/1 G#5/1 F5/1 C#5/4! r/4",
    "El trono": "C#6/6! A5/2 F#5/4! A5/4 | D6/6! C#6/2 A5/8! | E6/6! A5/2 C#6/4! E6/4 | B5/8! G#5/4 B5/4 | D6/6! B5/2 F#5/4! B5/4 | F#6/6! E6/2 D6/8! | F6/4! G#6/4 C#6/4! F6/4 | G#6/4! F6/4 C#6/4! r/4",
    "La vacuna": "E5/4! A5/4 C#6/6! B5/2 | B5/4! G#5/4 E5/8! | C#6/4! A5/4 F#6/6! E6/2 | D6/4! C#6/2 B5/2 A5/8! | E6/4! C#6/4 A5/4! C#6/4 | E6/6! C#6/2 B5/8! | D6/4! F#6/4 E6/4! G#6/4 | A6/8! E6/4! r/4",
    "Lo que quedó": "F#4/2! A4/2 G#4/2 B4/2 A4/8! | r/8 C#5/4! A4/4 | A4/2! D5/2 C#5/2 E5/2 D5/8! | r/8 F#5/4! D5/4 | G#4/2! C#5/2 B4/2 D5/2 C#5/8! | r/8 F5/4! C#5/4 | F#5/2! r/2 C#5/2! r/2 A4/2! r/6 | F#4/4! r/12",
})
RIFF = {   # la guitarra de abajo: minúscula, con la palma sobre las cuerdas
    "Entra por el nervio": "r............... r.......r....... r...r...r...r... r...r...r.r.r.r. rrrrRrrrrrrrRrrr rrrrRrrrrrrrRrrr rrrrrrrrrrrrrrrr R.R.R.R.R.......", "Sube por la médula": "R.rrr.rrR.rrr.rr R.rrr.rrR..R..V. R.rrr.rrR.rrr.rr R.rrr.rrR..R..V. R.rrr.rrR.rrr.rr R.rrr.rrR..R..V. R..R..R.V..V..V. R..R..R.R.......",
    "Primera fibra": "R.rrR.rrR.r.r.R. rrR.rrR.V...R... R.rrR.rrR.r.r.R. rrR.rrR.V...R... R.rrR.rrR.r.r.R. rrR.rrR.V...R... R.R.R.R.V.V.V.V. R..R..R.R.......", "Se apaga una fibra": "R-------........ ........R---R--- R-------........ R---R---R------- R-------........ ........R---R--- R---R---R---R--- R...R...R.......",
    "Segunda fibra": "R.rrr.rrR.rrr.rr R.rrr.rrV..V..R. R.rrr.rrR.rrr.rr R.rrr.rrV..V..R. R.rrr.rrR.rrr.rr R.rrr.rrV..V..R. R..R..R.R..R..R. R.R.R.R.R.......", "El himno del usurpador": "R-..rrr.R-..rrr. R-..rrr.R-..V-.. R-..rrr.R-..rrr. R-..rrr.R-..V-.. R-..rrr.R-..rrr. R-..rrr.R-..V-.. R-..R-..R-..R-.. R.rrR.rrR.rrR...",
    "No te puedes mover": "RR............R. ......R.RR...... RR............R. ......R.RR...... R...R...R....... R.......R....... R...R...R...R... RrRrRrRr........", "Último impulso": "rrrrRrrrrrrrRrrr rrrrRrrrR...V... rrrrRrrrrrrrRrrr rrrrRrrrR...V... R..R..R.R..R..R. R..R..R.V..V..V. R..R..R.R..R..R. R.R.R.R.R.......",
    "El trono": "R-..rrr.R-..rrr. R-..rrr.V-..R-.. R-..rrr.R-..rrr. R-..rrr.V-..R-.. R.rrR.rrR.rrR.rr R.rrR.rrV.vvV.vv R...R...R...R... R.R.R.R.R.......", "La vacuna": "R---R---R---V--- R---R---R---V--- R---R---R---V--- R---R---R---V--- R.r.R.r.R.r.R.r. R.r.R.r.R.r.V.v. R---R---R---R--- R-------R.......",
    "Lo que quedó": "R............... ....R...R....... R............... ....R...R....... R............... ....R...R....... R...R...R....... R...............",
}
NEURO = {
    "Se apaga una fibra": "R^-----v--.....r R^-----d--...... R^-----v--.....r R^---v^---r-..r.r. R^-----v--...... R^-----v--.....r R^---v^---t^---r--- R---R---R.......", "No te puedes mover": "R--...........r. ......r.R--..... R--...........r. ......r.R--..... R--.R--.R--..... R--.....R--..... R-..R-..R-..R-.. RrRrRrRr........",
    "El himno del usurpador": "R^---r---v^---r--- R^---r---v^---t--- R^---r---v^---r--- R^---r---v^---t--- R^---r---v^---r--- R^---r---v^---t--- R---R---V---V--- R-r-V-v-R-r-V-v-", "El trono": "R^---r---v^---r--- R^---r---v^---t--- R^---r---v^---r--- R^---r---v^---t--- R-r-v-r-R-r-v-r- R-r-v-r-R-r-t-v- R---V---R---V--- R-r-V-v-R-......",
    "Entra por el nervio": "R--------------- . R--------------- . R--------------- V--------------- R---R---R---R--- R-R-R-R-........", "Último impulso": "R..r..r.R..r..r. R..r..r.V..v..v. R..r..r.R..r..r. R..r..r.V..v..v. R..r..r.R..r..r. R..r..r.V..v..v. R..r..r.R..r..r. R-r-R-r-R-......",
}

RITMO = bateria({
    "bombo": {"Entra por el nervio": "X............... X.......X....... X...X...X...X... X...X...X...X... X...X...X...X... X...X...X...X... X.X.X.X.X.X.X.X. X...X...X.......", "Sube por la médula": "X.......X.X..... X.....X.X..X..X. X..X....X.X..... X.....X.X..X..X. X.......X.X...X. X.X...X.X..X..X. X..X..X...X..X.. X.X.X.X.X.......",
              "Primera fibra": "X..X..X...X..X.. X.X...X.X...X... X..X..X...X..X.. X.X...X.X...X..X X..X..X...X..X.. X.X...X.X...X... X...X...X...X... X..X..X.X.......", "Se apaga una fibra": "X............... ..........X.X... X............... X.....X...X..... X............... ..........X.X... X...X.....X..... X...X...X.......",
              "Segunda fibra": "X.XX..XXX.XX..XX X.XX..X.X..X..X. X.XX..XXX.XX..XX X.XX..X.X..X..X. X.XX..XXX.XX..XX X.XX..X.X..X..X. X..X..X.X..X..X. X.X.X.X.X.......", "El himno del usurpador": "X...XXX.X...XXX. X.XXX...X...X.X. X...XXX.X...XXX. X.XXX...X.X.X.X. X...XXX.X...XXX. X.XXX...X...X.X. X...X...X...X... X.XXX.XXX.XXX...",
              "No te puedes mover": "XX............X. ......X.XX...... XX............X. ......X.XX...... X...X...X....... X.......X....... X...X...X...X... XXXXXXXX........", "Último impulso": "XxxxXxxxXxxxXxxx XxxxXxxxX...X... XxxxXxxxXxxxXxxx XxxxXxxxX...X... X..X..X.X..X..X. X..X..X.X..X..X. X.X.X.X.X.X.X.X. X.X.X.X.X.......", "El trono": "X...XXX.X...XXX. X.XXX...X.X...X. X...XXX.X...XXX. X.XXX...X.X.X.X. X.XXX.XXX.XXX.XX X.XXX.XXX.X.X.X. X...X...X...X... X.X.X.X.X.......",
              "La vacuna": "X...X...X.X.X... X..X..X.X...X... X...X...X.X.X... X..X..X.X...X.X. X.X.X.X.X.X.X.X. X..X..X.X..X..X. X...X...X...X... X.....X.X.......", "Lo que quedó": "X............... ....X...X....... X............... ....X...X....... X............... ....X...X....... X...X...X....... X..............."},
    "caja": {"Entra por el nervio": ". . . ............X... ....X.......X... ....X.......X.XX ..x...x...x...x. XxxxXxxxX.......", "Sube por la médula": "....X.......X... ....X.......X..x ....X..x....X... ....X.......X.XX ....X.......X... ....X..x....X..x ....X..X....X..X ....X...XXXX....", "Primera fibra": "....X.......X... ....X.......X... ....X.......X..x ....X.......X.XX ....X.......X... ....X..x....X... ..X...X...X...X. ....X...XXXXX...",
             "Se apaga una fibra": "........X....... ........X......x ........X....... ........X.....XX ........X....... ........X......x ........X...X... ....X.......XXXX", "Segunda fibra": "....X.......X... ....X.......X..x ....X.......X... ....X.......X.XX ....X.......X... ....X.......X..x ..X...X...X...X. ........XXXXXXXX", "El himno del usurpador": "........X....... ........X......x ........X....... ........X...X.XX ........X....... ........X......x ....X.......X... ....X...X...XXXX",
             "No te puedes mover": "...X............ ........X..X.... ...X............ ........X..X.... ......X......... ......X.......X. ..X...X...X...X. xXxXxXxX........", "Último impulso": "....X.......X... ....X.......X.X. ....X.......X... ....X.......X.X. ..X..X....X..X.. ..X..X....X..X.. .X.X.X.X.X.X.X.X ........XXXXXX..", "El trono": "........X....... ........X......x ........X....... ........X...X.XX ....X.......X... ....X.......X..X ..X...X...X...X. ........XXXXXXXX",
             "La vacuna": "....X.......X... ....X.......X..x ....X.......X... ....X.......X.XX ....X.......X... ....X..X....X..X ..X...X...X...X. ....X.......XXXX", "Lo que quedó": ". ............X... . ............X... . ............X... ......X......... ."},
    "charles": {"Primera fibra": "x.x.x.x.x.x.x.x. x.x.x.x.x...x... x.x.x.x.x.x.x.x. x.x.x.x.x...x... x.x.x.x.x.x.x.x. x.x.x.x.x...x... . .", "Último impulso": "x...x...x...x... x...x...x...x... x...x...x...x... x...x...x...x... . . . .", "Entra por el nervio": ". ............x.x. ..x...x...x...x. ..x...x...x...x. x.x.x.x.x.x.x.x. x.x.x.x.x.x.x.x. . .", "Segunda fibra": "..x...x...x...x. ..x...x...x...x. ..x...x...x...x. . ..x...x...x...x. ..x...x...x...x. . ."},
    "ride": {"Sube por la médula": "x...x...x...x... x...x.x.x...x.x. x...x...x...x... x...x.x.x...x.x. x...x...x...x... x...x.x.x...x.x. . .", "El himno del usurpador": "x...x...x...x... x...x...x...x... x...x...x...x... x...x...x...x... x...x...x...x... x...x...x...x... x.x.x.x.x.x.x.x. .", "La vacuna": "x...x...x...x... x...x...x...x... x...x...x...x... x...x...x...x... x.x.x.x.x.x.x.x. x.x.x.x.x.x.x.x. . .", "Se apaga una fibra": "x.......x....... . x.......x....... . x.......x....... . x...x...x...x... ."},
    "platos": {"Entra por el nervio": ". . . . 1000 . 1000 .", "Sube por la médula": "1000 . 1000 . 1000 . . .", "Primera fibra": "1000 . . . 1000 . . .", "Segunda fibra": "1000 . 1000 . 1000 . 1010 .", "El himno del usurpador": "1000 1000 1000 1000 1000 1000 1010 .", "Último impulso": "1000 0010 1000 0010 1000 1000 1010 .", "El trono": "1000 1000 1000 1000 1010 1010 1010 1010", "La vacuna": "1010 1000 1010 1000 1010 1010 1010 1000", "Se apaga una fibra": "1000 . . . . . . .", "Lo que quedó": "1000 . . . . . . ."},
    "toms": {"Entra por el nervio": ". . . ........X.X.X.X. . ........X..X..X. . ........X.X.XXXX", "Se apaga una fibra": ". ............X.X. . ..........X.X... . ............X.X. . ........X.X.XXXX", "El trono": ". . . . . . X...X...X...X... .", "Primera fibra": ". . . ............X.X. . . X.X.X.X.X.X.X.X. ."},
    "fallos": {"Se apaga una fibra": "............X... ......X......... ............X..X ....X........... ............X... ......X...X..... . ............XXXX", "No te puedes mover": "....X......X.... ..X.........X... ....X......X.X.. ..X..X......X... ..........X..X.. ....X.......X... .X...X...X...X.. .", "Lo que quedó": "........X....... . ........X..X.... . ........X....... . ........X...X... ....X...X......."},
    "descargas": {"Entra por el nervio": "X............... . X............... . X............... . . .", "No te puedes mover": "X............... ........X....... X............... ........X....... X............... X............... . .", "Último impulso": "X............... . X............... . . . . .", "Sube por la médula": ". ........X....... . ........X....... . ........X....... . .", "Segunda fibra": ". ........X....... . ........X....... . ........X....... . ."},
    "bombo_roto": {"Se apaga una fibra": "1000 0010 1000 0010 1000 0010 1000 1100", "El himno del usurpador": "1000 0010 1000 0010 1000 0010 1010 1010", "El trono": "1000 0010 1000 0010 1010 1010 1010 1100", "No te puedes mover": "1000 0010 1000 0010 1010 1010 1111 1100"},
})

FICHA = jefe(
    nombre="Nervioso_Poliovirus", titulo="El usurpador", idea="dos guitarras que trepan por la médula a toda velocidad, y compases enteros en los que no te puedes mover", bpm=174, tonica=6, escala=ESCALA, forma=FORMA, tema=TEMA,
    protagonistas=(
        guitarra("guitarra", tema("Entra por el nervio", "Sube por la médula", "Primera fibra", "Segunda fibra", "La vacuna"), tema=True), guitarra("segunda guitarra", segunda(tema("Sube por la médula", "Segunda fibra", "La vacuna"))), guitarra("guitarra sola", tema("Último impulso", "No te puedes mover"), tema=True, vibra=34.0),
        linea("la voz del nervio", "theremin", tema("Se apaga una fibra"), tema=True, puerta=0.97), voz("órgano", "órgano mágico", tema("El himno del usurpador", "El trono", "Lo que quedó"), tema=True, vel=0.9, puerta=0.95), voz("órgano que dobla", "órgano mágico", tema("La vacuna", octava=-1), vel=0.86), guitarra("guitarras del trono", tema("El himno del usurpador", "El trono", octava=-1)),
        bajo_banda("bajo eléctrico", relativa(grados(RIFF), 30, ESCALA)), bajo("neuro", "neuro", NEURO, 30, ESCALA, puerta=0.95), bajo("sub", "sub", RIFF, 30, ESCALA),
    ),
    secundarios=(
        acordes("órgano de fondo", "órgano mágico", {"Sube por la médula": figura("*-------*-------", v=0.5), "Segunda fibra": figura("*-------*---*---", v=0.55), "Primera fibra": figura("..*...*...*...*.", v=0.55), "Último impulso": figura("*---*---*---*---", v=0.6), "Entra por el nervio": figura("*---------------", v=0.42), "No te puedes mover": figura("**............*.", "......*.**......", v=0.62), "Lo que quedó": figura("*---------------", "................", v=0.45)}, entre=(54, 72), abre=0.5),
        acordes("coro", "coro digital", {"El himno del usurpador": None, "El trono": None, "La vacuna": None, "Se apaga una fibra": None}, entre=(55, 74), vel=0.62, abre=0.55),
        acordes("impulsos", "arpegiador", {"Sube por la médula": figura("0.1.2.1.0.1.2.1.", "................", v=0.55), "Primera fibra": figura("................", "0121012101210121", v=0.55), "Segunda fibra": figura("0120120120120120", "................", v=0.58), "Se apaga una fibra": figura("0.......1.......", "..2.....1.......", v=0.5), "La vacuna": figura("0121012101210121", v=0.58), "Entra por el nervio": figura("0...............", "0.......1.......", "0...1...2...1...", "0...1...2...1...", "0.1.2.1.0.1.2.1.", "0.1.2.1.0.1.2.1.", "0121012101210121", "0.1.2.1.0.......", v=0.55), "Último impulso": figura("................", "2.1.0.2.1.0.2.1.", v=0.55), "Lo que quedó": figura("0..1..2..1......", "................", v=0.5)}, entre=(66, 85), abre=0.5),
        guitarra("púa", relativa(grados(RIFF), 40, ESCALA), apagada=True),
    ),
    percusion=RITMO, motivo=Motivo((0, 2, 4, 6, 8, 10), (2, 2, 2, 2, 2, 2), "R! 3 2 4 3! 5"),
    ambiente=(
        capa_de_fondo("corriente en la fibra", "corriente", lambda c: im.zumbido_electrico(c.p.n, 42, 17, 44), 0.6),
        pasan("chispas en la vaina", "lejos", {
            "Entra por el nervio": "0.8 chispa .9 -.6 | 2.8 chispa .9 .6 | 4.12 chispa .9 -.3 | 6.8 haz .5 0", "Sube por la médula": "1.8 chispa .7 .6 | 3.8 chispa .7 -.6 | 5.8 chispa .7 .5", "Primera fibra": "0.0 haz .5 0 | 3.8 chispa .7 .6 | 5.8 chispa .7 -.6", "Se apaga una fibra": "0.8 glitch .8 .5 | 2.8 glitch .8 -.5 | 4.8 chispa .7 .4 | 6.8 glitch .8 0",
            "Segunda fibra": "1.8 chispa .7 -.6 | 3.8 chispa .7 .6 | 5.8 chispa .7 -.5", "El himno del usurpador": "0.0 haz .5 0 | 4.0 haz .5 0", "No te puedes mover": "0.4 chispa .9 .6 | 1.4 glitch .8 -.5 | 2.4 chispa .9 -.6 | 3.4 glitch .8 .5 | 4.8 chispa .9 0 | 6.0 haz .6 0", "Último impulso": "0.0 chispa .8 .5 | 2.0 chispa .8 -.5 | 4.0 haz .5 0", "El trono": "0.0 haz .5 0 | 4.0 chispa .7 .5", "La vacuna": "0.0 vidrio .5 .5 | 2.0 vidrio .5 -.5 | 4.0 vidrio .5 .5", "Lo que quedó": "0.8 chispa .7 .5 | 2.8 glitch .7 -.5 | 4.8 chispa .6 .4 | 6.8 glitch .6 0"}),
        *bateria({"fallos:nodos": {"Entra por el nervio": "9000 0090 9090 9090 9999 9999 aaaa 9900", "Sube por la médula": "a0a0 0a0a a0a0 0a0a a0a0 0a0a aaaa 9900", "Primera fibra": "b5a0 0b5a b5a0 0b5a b5a0 0b5a 7777 9900", "Se apaga una fibra": "9000 0090 0900 0009 9000 0090 9009 9000", "Segunda fibra": "a0a0 0a0a a0a0 0a0a a0a0 0a0a aaaa 9900", "El himno del usurpador": "9090 9099 9090 9099 9090 9099 9999 aaaa", "No te puedes mover": "9009 0900 9009 0900 9090 9000 9999 9900",
                                      "Último impulso": "7070 0707 7070 0707 b5b5 b5b5 7777 9900", "El trono": "9090 9099 9090 9099 aaaa aaaa 9999 9900", "La vacuna": "a5a5 a5a5 a5a5 a5a5 7777 7777 aaaa 9900", "Lo que quedó": "9000 0090 9000 0090 9000 0090 9090 9000"}}),
    ),
    climax=llegadas({
        "Entra por el nervio": "- > hondo:30 .38 + descarga .4", "Sube por la médula": "haz 14 .35 > hondo:30 .5 + plato .5 + descarga .35", "Primera fibra": "- > hondo:30 .42 + plato .35", "Se apaga una fibra": "- > hondo:26 .5 + descarga .6", "Segunda fibra": "misil 16 .42 > hondo:28 .5 + plato .45", "El himno del usurpador": "metal 14 .42 > hondo:28 .55 + plato .5 + campana:59 .3",
        "No te puedes mover": "- > hondo:30 .52 + descarga .7", "Último impulso": "misil 20 .5 8 > hondo:30 .55 + plato .5 + descarga .4", "El trono": "metal 16 .45 > hondo:30 .56 + plato .5 + campana:66 .3", "La vacuna": "plato 16 .45 > hondo:33 .55 + platos .6 > toms x...x...x.x.xxxx .4", "Lo que quedó": "- > hondo:30 .5 + descarga .4"}),
    mesa_="""
        M guitarra 0 guitarra tema hueco=200-8500 eco=-20 pan=-.15
        M segunda_guitarra -2 guitarra hueco=200-8000 eco=-22 pan=.35 cede=0
        M guitarra_sola 0 guitarra tema hueco=220-9000 eco=-18
        M la_voz_del_nervio 0 lead tema hueco=240-8500 sala=-7 eco=-12
        M órgano 0 órgano tema hueco=200-9500
        M órgano_que_dobla -4 órgano cede=2
        M guitarras_del_trono -4 guitarra hueco=170-6500 pan=-.2 cede=2
        B bajo_eléctrico 0 eléctrico
        B neuro -3 neuro
        B sub -4 sub
        R órgano_de_fondo -7 pad hueco=180-5000
        R coro -6 coro ancho=1.5
        R impulsos -4.5 arpegio eco=-16
        P ride -6 agudos hueco=2200-14000 pan=-.3
        C púa 0.5 púa
        C llegadas 0 llegadas
        A corriente -11 textura hueco=50-6000
        A lejos -3.5 lejos sala=-7
        A nodos -8 golpes_lejanos hueco=600-10000
    """,
    espacio=Espacio(salas={A: (2.6, 6000), R: (1.8, 6500), M: (1.4, 7500), B: (0.35, 1500), P: (0.7, 8500), C: (0.9, 7000)}, resonancias=((370, 0.22, 1), (740, 0.2, 1)), eco=3, bombeo=0.07),
    cortes={("Sube por la médula", 7): "############....", ("Primera fibra", 7): "############....", ("Segunda fibra", 7): "############....", ("Último impulso", 7): "############...."},
)
