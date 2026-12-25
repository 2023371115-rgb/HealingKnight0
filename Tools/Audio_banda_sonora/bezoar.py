"""
BEZOAR, EL GLOTÓN (jefe del Estómago): ¡VEN A MI BARRIGA! (122 BPM, 12/8, Sol menor). 64 compases, 2 min 6 s.

Una bola de comida pegada que rueda de pared a pared, brinca, aplasta y sigue teniendo hambre. La canción rueda con él: un vals de feria
torcido en 12/8 donde la melodía sube a empujones y se deja caer. Lo cantan un fagot torpe y un organillo; cuando brinca, todo calla un
instante y cae. En la última fase, cuando ya no puede rodar y le quedan los dulces, la canción se pone en Sol mayor, demasiado dulce.
"""
import instrumentos_mundos as im
from forma_mundos import Motivo, Seccion, escrito, relativa, tema
from mesa_mundos import Espacio
from compositor_v7 import A, B, C, M, P, R
from taller import figura
from taller_jefes import acordes, bajo, bateria, capa_de_fondo, grados, jefe, linea, llegadas, partitura, pasan, voz

ESCALA = {7, 9, 10, 0, 2, 3, 5, 6}
FORMA = (
    Seccion("Algo rueda", "Intro", 4, "Gm Gm Eb D", fuerza=(0.84, 0.94)),
    Seccion("La bola", "A", 8, "Gm Gm Cm D Gm Eb Cm,D Gm", fuerza=(0.92, 0.96)),
    Seccion("Ven a mi barriga", "A", 8, "Gm Eb Cm D7 Bb F Eb D", fuerza=(0.94, 0.98)),
    Seccion("Se relame", "B", 8, "Eb Ab Eb Bb Cm Ab D7 D7", fuerza=(0.88, 0.95)),
    Seccion("Toma vuelo", "B", 4, "Cm C#dim D D", fuerza=(0.92, 1.0), pausa=(3, 8, 16)),
    Seccion("Ya se enojó", "Clímax", 8, "Gm Eb Cm D Gm Bb Eb,D Gm", fuerza=(1.0,)),
    Seccion("Como a una uva", "A", 8, "Gm Gm F F Eb Eb D D", fuerza=(0.95, 0.99)),
    Seccion("Quedan dulces", "B", 8, "G Em C D G Em C,D Gm", fuerza=(0.88, 0.94)),
    Seccion("El último rebote", "Clímax", 4, "Gm Cm Eb,D Gm", fuerza=(1.0,)),
    Seccion("Todavía tiene hambre", "Resolución", 4, "Gm Eb D D", fuerza=(0.92, 0.84)),
)

TEMA = partitura({   # en corcheas: doce por compás
    "Algo rueda": "r/6 G3/1! A3/1 Bb3/1 D4/3 | r/6 D4/1! Bb3/1 G3/1 D3/3 | r/3 Eb3/3! G3/3 Bb3/3 | A3/1! F#3/1 D3/1 A3/1! F#3/1 D3/1 C4/1! A3/1 F#3/1 Eb4/3!",
    "La bola": "G3/1! A3/1 Bb3/1 D4/3! Bb3/1 A3/1 G3/1 D3/3! | G3/1! A3/1 Bb3/1 Eb4/3! D4/1 C4/1 Bb3/1 G3/3! | C4/2! Eb4/1 G4/2 Eb4/1 F4/3! D4/1 Eb4/1 C4/1 | F#3/2! A3/1 C4/2 A3/1 D4/4! r/2"
               " | Bb3/3! D4/1 G4/2! F#4/1 G4/1 A4/1 Bb4/3! | Bb4/1! G4/1 Eb4/1 Bb3/2! C4/1 Eb4/4! D4/1 C4/1 | C4/2! Eb4/1 G4/2 Eb4/1 F#4/2! D4/1 A3/2 C4/1 | Bb3/1! A3/1 G3/1 D3/3! G3/3! r/3",
    "Ven a mi barriga": "D5/3! G4/1 A4/1 Bb4/1 D5/2! Bb4/1 G4/3 | Eb5/3! G4/1 Bb4/1 C5/1 Eb5/2! C5/1 Bb4/3 | G5/2! F5/1 Eb5/2 D5/1 C5/3! Eb5/3 | D5/1! C5/1 A4/1 F#4/3! A4/1 C5/1 Eb5/1 D5/3!"
                        " | F5/3! Bb4/1 C5/1 D5/1 F5/2! D5/1 Bb4/3 | A5/2! G5/1 F5/2 C5/1 A4/3! C5/3 | G5/1! F5/1 Eb5/1 Bb4/1! C5/1 Eb5/1 G5/1! F5/1 Eb5/1 C5/3! | D5/2! F#5/1 A5/2! F#5/1 D5/3! r/3",
    "Se relame": "G3/5!^ Bb3/1^ Eb4/6 | C4/5!^ Bb3/1^ Ab3/3 Eb3/3 | G3/3!^ Ab3/3^ Bb3/3^ C4/3^ | D4/8!^ Bb3/4 | Eb4/5!^ D4/1^ C4/3 G3/3 | Ab3/5!^ C4/1^ Eb4/6 | F#4/6!^ Eb4/3^ C4/3 | A3/3! F#3/3 D3/3! r/3",
    "Toma vuelo": "C4/1! r/2 Eb4/1! r/2 G4/1! r/2 C5/3!^ | C#4/1! r/2 E4/1! r/2 G4/1! r/2 Bb4/3!^ | D4/1! F#4/1 A4/1 D5/1! C5/1 A4/1 F#4/1! A4/1 C5/1 Eb5/3!^ | D5/2! D5/1 D5/3! r/6",
    "Ya se enojó": "G5/1! A5/1 Bb5/1 D6/3! Bb5/1 A5/1 G5/1 D5/3! | G5/1! A5/1 Bb5/1 Eb6/3! D6/1 C6/1 Bb5/1 G5/3! | C6/2! Eb6/1 G5/2 C6/1 Eb5/2! G5/1 C6/3! | A5/1! Bb5/1 A5/1 F#5/3! D5/1 F#5/1 A5/1 C6/3!"
                   " | Bb5/3! D6/3! G5/3! Bb5/3 | F5/1! G5/1 A5/1 Bb5/3! D6/1 C6/1 Bb5/1 F5/3! | Eb5/2! G5/1 Bb5/2! G5/1 F#5/2! A5/1 D6/3! | G5/3! D5/3! G5/3! r/3",
    "Como a una uva": "G3/2! r/1 G3/2! r/1 Bb3/2! A3/2 G3/2 | D4/2! r/1 D4/2! r/1 C4/2! Bb3/2 A3/2 | F3/2! r/1 F3/2! r/1 A3/2! G3/2 F3/2 | C4/2! r/1 C4/2! r/1 Bb3/2! A3/2 G3/2"
                      " | Eb3/2! r/1 G3/2! r/1 Bb3/2! G3/2 Eb3/2 | Eb4/2! r/1 Eb4/2! r/1 D4/2! C4/2 Bb3/2 | D4/2! C4/2 A3/2 F#3/2! A3/2 C4/2 | D4/3! A3/3! F#3/3! D3/2! r/1",
    "Quedan dulces": "B5/2! D6/1 B5/2 G5/1 D5/3 G5/3 | B5/2! E6/1 B5/2 G5/1 E5/3 B5/3 | C6/2! E6/1 G6/2 E6/1 C6/3 A5/3 | F#5/1! A5/1 D6/1 C6/1 A5/1 F#5/1 D5/3! r/3"
                     " | G5/1! B5/1 D6/1 G6/3! F#6/1 E6/1 D6/1 B5/3 | E6/2! D#6/1 E6/2 B5/1 G5/3! B5/3 | C6/1! B5/1 A5/1 E6/1 D6/1 C6/1 A5/1! F#5/1 A5/1 D6/3 | G5/2! Bb5/1 D6/2! Bb5/1 G5/3! r/3",
    "El último rebote": "D6/1! Bb5/1 G5/1 D6/1! Bb5/1 G5/1 D6/2! C6/2 Bb5/2 | Eb6/1! C6/1 G5/1 Eb6/1! C6/1 G5/1 Eb6/2! D6/2 C6/2 | Bb5/2! G5/1 Eb6/3! A5/2! F#5/1 D6/3! | G5/3! Bb5/3! D6/3! G6/2! r/1",
    "Todavía tiene hambre": "G3/1! A3/1 Bb3/1 D4/3! r/6 | r/3 G3/1 Bb3/1 C4/1 Eb4/3! r/3 | D4/2! C4/1 A3/2 F#3/1 D3/6 | r/6 F#3/1! G3/1 A3/1 C4/3!",
})
CONTESTA = partitura({   # el fagot repite por lo bajo lo que acaba de decir el organillo
    "Ven a mi barriga": "r/9 D3/1! Bb2/1 G2/1 | r/9 Eb3/1! F3/1 G3/1 | r/9 C3/1! D3/1 Eb3/1 | r/6 A3/1! F#3/1 D3/1 A2/3! | r/9 Bb2/1! D3/1 F3/1 | r/9 C3/1! F3/1 A3/1 | r/9 Eb3/1! G3/1 Bb3/1 | r/3 A3/1! F#3/1 D3/1 A2/3! D3/3",
    "Quedan dulces": "r/12 | r/6 G3/1! E3/1 B2/1 E3/3 | r/12 | r/6 A3/1! F#3/1 D3/1 A2/3 | r/12 | r/6 E3/1! G3/1 B3/1 E4/3 | r/12 | r/9 G3/1! D3/1 G2/1"})
DOBLA = partitura({   # el organillo, debajo del ácido
    "Ya se enojó": "Bb4/3! G4/3! D5/3! Bb4/3 | Bb4/3! G4/3! Eb5/3! Bb4/3 | G4/3! Eb4/3! C5/3! G4/3 | F#4/3! A4/3! D5/3! A4/3 | D5/3! Bb4/3! G4/3! D5/3 | D5/3! Bb4/3! F4/3! D5/3 | G4/3! Bb4/3! A4/3! F#4/3! | Bb4/3! G4/3! D4/3! r/3",
    "El último rebote": "Bb4/3! D5/3! Bb4/2! A4/2 G4/2 | G4/3! C5/3! C5/2! Bb4/2 G4/2 | G4/3! Bb4/3! F#4/3! A4/3! | Bb4/3! D5/3! Bb4/3! D5/2! r/1"})
RIFF = partitura({   # hierro: donde aplasta
    "Ven a mi barriga": "G3/2! r/1 G3/2! r/7 | r/6 Eb3/2! r/1 Eb3/2! r/1 | C3/1! r/1 C3/1! r/2 C3/1! r/2 C3/1! r/1 Eb3/2! | D3/2! r/3 D3/1! r/1 F#3/2! r/3 | Bb3/2! r/1 Bb3/2! r/7 | r/6 F3/2! r/1 F3/2! r/1 | Eb3/4! G3/4! Bb3/4! | D3/3! F#3/3! A3/3! C4/2! r/1",
    "Toma vuelo": "C3/1! r/2 C3/1! r/2 C3/1! r/2 Eb3/3! | C#3/1! r/2 C#3/1! r/2 E3/1! r/2 G3/3! | D3/1! r/2 F#3/1! r/2 A3/1! r/2 C4/3! | D4/2! D4/1 D4/3! r/6",
    "Ya se enojó": "G3/3! r/3 G3/2! A3/1 Bb3/3! | Eb3/2! Eb3/1 r/3 Eb3/2! F3/1 G3/3! | C3/2! r/1 C3/2! D3/1 r/1 Eb3/2! r/1 G3/2! | D3/4! F#3/4! A3/3! C4/1 | G3/3! r/3 Bb3/2! A3/1 G3/3! | r/1 Bb3/2! r/1 D4/2! r/1 Bb3/2! F3/3! | Eb3/2! Eb3/1 G3/3! D3/2! D3/1 F#3/3! | G3/3! D3/3! G3/3! r/3",
    "Como a una uva": "G3/2! r/1 G3/2! r/1 r/2 Bb3/2! r/2 | G3/2! r/1 G3/2! r/1 r/2 D4/2! r/2 | F3/2! A3/2 F3/2! r/3 C4/2! r/1 | F3/2! r/1 F3/2! r/1 r/2 C4/2! r/2 | Eb3/2! r/1 Eb3/2! r/1 r/2 G3/2! r/2 | r/1 Eb3/2! r/1 G3/2! Bb3/2! G3/2 Eb3/2 | D3/2! F#3/2 A3/2! F#3/2 A3/2! C4/2 | D3/3! F#3/3! A3/3! D4/2! r/1",
    "El último rebote": "G3/3! G3/3! G3/2! A3/2 Bb3/2! | C3/2! Eb3/2 G3/2! C4/3! G3/3 | Eb3/2! G3/1 Bb3/3! D3/2! F#3/1 A3/3! | G3/3! D3/3! G3/3! G3/2! r/1"})

TUBA = {
    "Algo rueda": "R.....r..... R........v.. R.....t..... R..v..R..t.v", "La bola": "R.....V..... R.....V..t.v R..v..R..... R.r...V.v... R.....V..... R...V...R... R..V..R.t.v. R.....rrrlll",
    "Se relame": "R----....... ......V--... R--------t.. ...R--..V--. R----....... ........V--. R----tV----- R..V..R..l..", "Quedan dulces": "R----------- ........l... R----------- ....V...R... . R---......l. R---R---R--- R..V........",
    "Todavía tiene hambre": "R.....V..... . R.....V..t.. R........v..",
}
ACIDO = {
    "Ven a mi barriga": "R.rV.rO.rV.t R.rV.r^O.rV.. r.R..R.r..T. R..R.rV..T.r R.rV.rO.rV.t R.RR.r..V... R...V...O... R..R..VvtRrr", "Toma vuelo": "R..R..R..O-- R..R..R..O-- R.rT.tV.vO-- RrrR--......",
    "Ya se enojó": "RrrO.rRrrV.r R.RRr.O.OVv. R..RR..V..T. R...V...O.VT RrrO.rRrrV.r R.r.O.V..T.. RR.VV.RR.TT. R..R..R.....", "Como a una uva": "R..R..R.r.r. R..R..V.v.t. R.r.R.V..t.. R..R..V.v.tt R..R..R.r.r. .R..R.V.v.t. R.r.r.R.t.v. R..V..T..R..",
    "El último rebote": "R..R..O.r.v. R.r.O.v..t.. RrrVrrRrrVrr R..R..R..O..",
}
GRUÑE = {"Algo rueda": "R-----...... . R-----...... ......V-----", "Se relame": ". ......R----- . ......V----- . ......R----- R-----V----- R-----------", "Quedan dulces": ". ......R--... . ......R--... . ......V--... . ......R-----", "Todavía tiene hambre": "......R----- . ......V----- ......R-----"}
LENGUA = {"La bola": "..r..r..r..r ..r..r..rv.r", "Se relame": "R.....r..... ..r..r......", "Quedan dulces": "...r.....r.. ...r..v..r..", "Todavía tiene hambre": "..r..r...... ........r..r", "Algo rueda": ". ..r..r......"}

RITMO = bateria({   # la bola tropieza: cada compás apoya en otro sitio
    "bombo_marcha": {"Algo rueda": "X........... X.....X..... X.....X..X.. X..X..XXXXXX", "La bola": "X.....X..... X.....X..X.. X..X.....X.. X.X...X.X... X.....X..... X...X...X... X..X..X.X.X. X.....X.....",
               "Ven a mi barriga": "X....xX....x X....xX..X.X X..X.X..X.X. X.X..X.X..X. X....xX....x X.XX....X.XX X...X...X... X..X..X.....", "Se relame": "X........... ......X..... X........X.. ...X....X... X........... ........X... X....X...... X..X..X..X..",
               "Toma vuelo": "X..X..X..X.. X.X.X.X.X.X. XXXXXXXXXXXX X.XX........", "Ya se enojó": "X..X.XX..X.. X.XX..X.XX.. X..XX..X..X. X...X...X.XX X..X.XX..X.. X.X.X.X..X.. XX.XX.XX.XX. X..X..X.....",
               "Como a una uva": "X..X..X.X.X. X..X..X.X.X. X.X.X.X..X.. X..X..X.X.XX X..X..X.X.X. .X..X.X.X.X. X.X.X.X.X.X. X..X..X..X..", "Quedan dulces": ". ........x... . ....x...x... . ..x......... x.x.x....... X..X........",
               "El último rebote": "X..X..X.X.X. X.X.X.X..X.. XXXXXXXXXXXX X..X..X..X..", "Todavía tiene hambre": "X.....X..... . X.....X..X.. X........X.."},
    "agarrado": {"Ven a mi barriga": "1111 1111 . . 1111 1111 . .", "Ya se enojó": "1111 1111 . . 1111 1111 . 1110", "El último rebote": "1111 . . 1111"},
    "caja": {"La bola": "...X.....X.. ...X....X... ......X....x ....X.....X. ...X.....X.x ..X...X...X. .....x.x.x.x ......XxxXxx", "Ven a mi barriga": "...X.....X.x ...X.....X.. .....X....X. ...X.X...X.X ...X.....X.x ...X..X..... ..X...X...X. ........XXXX",
                 "Se relame": ". ...X........ . .........X.X . ...X..X..... . ......x..xXX", "Toma vuelo": "...X.....X.. .X.X.X.X.X.X X..X..X..X.. .", "Ya se enojó": "...X.....X.X ...X..x..X.. ..X..X.X..X. ..X...X...X. ...X.....X.X .X.X.X.X.X.. ..X..X..X..X ......XXXXXX",
                 "Como a una uva": "..x..x.x.x.x ......x.x.x. .x.x.x...x.x ..x..x.x.x.x . x..x........ .x.x.x.x.x.x XxxXxxXxxXxx", "Quedan dulces": ". . . . . . . ......XXXXXX", "El último rebote": "..x..x.xXx.x .x.x.x..X..X X..X..X..X.. ...X..X..XXX", "Todavía tiene hambre": "...X........ . ...X.....X.. .", "Algo rueda": ". . ...X........ ......xxxXXX"},
    "cadena": {"La bola": ". . ..x..x..x..x ..x..x..x..x . x.x.x.x.x.x. . .", "Ven a mi barriga": "7777 7777 . . 7777 7777 . .", "Ya se enojó": "7777 7777 . . 7777 7777 . .", "Toma vuelo": "4444 . 7777 .", "El último rebote": "7777 . 7777 .", "Se relame": "...x........ . .....x...... . x........... . ...x..x..x.. ."},
    "semillas": {"La bola": "ffff ffff . . ffff . . .", "Quedan dulces": "x.x.x.x.x.x. . . x.x.x.x.x.x. . x.x.x.x.x.x. . .", "Como a una uva": "x.xx.xx.x.x. . . x.xx.xx.x.x. . . . .", "Todavía tiene hambre": "ffff . ffff ."},
    "quijada": {"La bola": ". .....X...... . ........X... . . ...........X .", "Ven a mi barriga": ". . ..X......... . . . . .", "Quedan dulces": "..x...x...x. . x...x...x... ......x.x.x. ..x...x...x. x.x......... .x.x.x.x.x.x .", "Ya se enojó": ". . .....X...... . . . . ."},
    "tubos": {"Ven a mi barriga": ". . x.x..x.x..x. x..x.x..x.x. . . .x.x.x.x.x.x .", "Como a una uva": ". .x.x.x...... . . .x.x.x...... x..x..x..x.. . .", "Se relame": ".x.......... . . x.....x..... . ...x..x..x.. . ."},
    "lodo": {"Se relame": "......X..... X........... ...X.....X.. X.....X..... ...X........ X....X...... ......X..... .", "La bola": ". . . . ......x..... . . ."},
    "rocas": {"Algo rueda": ". ...X........ . ...X..X.....", "Toma vuelo": "X........... X........... X.....X..... .", "Ya se enojó": "X........... . X........... ......X..... X........... . X.....X..... X.....X.....", "Como a una uva": "X..X........ . . X..X........ . . X..X........ X..X.....X.X", "El último rebote": "X.....X..... . X..X..X..X.. X..X..X..X.."},
    "muelas": {"Ven a mi barriga": "1000 . . 1000 . 1000 . .", "Ya se enojó": "1010 0010 . 1000 1010 . 1010 1110", "Como a una uva": "1000 . 1000 . . 1000 . 1111", "El último rebote": "1010 1000 1010 1111", "La bola": ". . . 0010 . . . 0100", "Se relame": "1000 . . . 1000 . . .", "Quedan dulces": ". . . 0010 . . . 1100"},
}, doce=True)

FICHA = jefe(
    nombre="Digestivo_Bezoar", titulo="¡Ven a mi barriga!", idea="una bola enorme y glotona que rueda, brinca, aplasta y sigue teniendo hambre", bpm=122, tonica=7, escala=ESCALA, pulsos=12, forma=FORMA, tema=TEMA,
    protagonistas=(
        voz("fagot", "fagot", tema("Algo rueda", "La bola", "Todavía tiene hambre"), tema=True, suelta=0.78),
        voz("organillo", "organillo", tema("Ven a mi barriga"), tema=True, puerta=0.86),
        voz("baboso", "baboso", tema("Se relame"), tema=True),
        voz("serpentón", "serpenton", tema("Toma vuelo", "Como a una uva"), tema=True),
        linea("ácido", "ácido", tema("Ya se enojó", "El último rebote"), curva={"Ya se enojó": (0.7, 0.86), "El último rebote": (0.85, 0.95)}, tema=True, puerta=0.86),
        voz("dulces", "xilófono de dientes", tema("Quedan dulces"), tema=True), voz("dulces", "kalimba", tema("Quedan dulces"), g=0.55),
        voz("fagot bajo", "fagot", escrito(CONTESTA), suelta=0.7), voz("organillo que dobla", "organillo", escrito(DOBLA), puerta=0.8),
        bajo("tuba", "tuba", TUBA, 31, ESCALA, puerta=0.8, vel=0.86), bajo("bajo ácido", "bajo ácido", ACIDO, 31, ESCALA, puerta=0.7, curva={"Ven a mi barriga": (0.3, 0.55), "Toma vuelo": (0.3, 0.9), "Ya se enojó": 0.62, "Como a una uva": (0.4, 0.6), "El último rebote": 0.7}),
    ),
    secundarios=(
        acordes("feria", "organillo", {"Algo rueda": figura("...*.....*..", "............"), "La bola": figura("...*.....*..", ".**.**.**.**", "......*....*", "....*.....*.", ".**.**.**.**", "..*...*...*.", ".*.*.*......", "...*........", v=0.62), "Se relame": figura("...*........", "......**....", v=0.55), "Quedan dulces": figura("*.*.*.*.*.*.", "............", "*.*.*.*.*.*.", "......*.*.*.", "............", "*.*.*.*.*.*.", "..*...*...*.", "*..*........", v=0.6), "Todavía tiene hambre": figura("...*.....*..", v=0.56), "Como a una uva": figura("..*..*.*.*.*", "............", ".*.*.*...*.*", "............", v=0.6)}, entre=(58, 74), puerta=0.55, abre=0.4),
        acordes("pellizcos", "pizzicato", {"La bola": figura("............", "...0..1.2.1.", "0..1..2..1..", "............", "0.1.2.1.0.1.", "............"), "Se relame": figura("0.12.10.12.1", "............", "0..1..2..1..", "0.1.2.0.1.2."), "Ven a mi barriga": figura("............", ".**.**.**.**", "*...*...*...", "............", v=0.66), "Todavía tiene hambre": figura("0..1..2..1.."), "Quedan dulces": figura("............", "0.1.2.0.1.2.", "............", "............", "0.1.2.0.1.2.", "............", v=0.66), "Algo rueda": figura("0..1..2..1..", v=0.5)}, entre=(55, 70)),
        acordes("hierro", "dron de hierro", {"Ven a mi barriga": figura("*-----*-----", "*-----------", "*--*--......", "......*-----", v=0.6), "Toma vuelo": None, "Ya se enojó": figura("*-*---*-*---", v=0.75), "El último rebote": figura("*--*--*-*-*-", v=0.75), "Como a una uva": figura("*--*--*-----", v=0.6), "Se relame": figura("*-----------", v=0.45)}, entre=(50, 66), abre=0.5),
        acordes("campanitas", "xilófono de dientes", {"Como a una uva": figura("012021012021", "210120210120", v=0.6), "Ya se enojó": figura("..0..1..2..1", v=0.55)}, entre=(74, 90)),
        voz("riff", "tubo", escrito(RIFF), g=0.8, vel=0.88), voz("riff", "dron de hierro", escrito(RIFF), vel=0.86, puerta=0.85),
        linea("tripa que ruge", "rugido", relativa(grados(GRUÑE), 31, ESCALA), puerta=0.92),
        voz("arpa de boca", "arpa de boca", relativa(grados(LENGUA), 36, ESCALA), vel=0.84, puerta=0.9),
    ),
    percusion=RITMO, motivo=Motivo((0, 1.333, 2.667, 4, 8, 9.333, 10.667, 12), (1.3, 1.3, 1.3, 4, 1.3, 1.3, 1.3, 4), "R! 2 3 5! 3 2 R 5-12!"),
    ambiente=(
        capa_de_fondo("el estómago por dentro", "jugo", lambda c: im.lecho_acido(c.p.n, 7, 16), 0.6),
        pasan("la guarida del glotón", "lejos", {
            "Algo rueda": "0.0 rueda .9 0 | 1.8 burbujas .6 .5 | 2.4 nam .7 -.4 | 3.8 rueda .8 0", "La bola": "1.12 lodo .6 .5 | 3.8 rueda .8 0 | 5.12 burbujas .5 -.5 | 7.8 nam .7 .3", "Ven a mi barriga": "3.8 rueda .7 0 | 7.12 nam .7 -.3",
            "Se relame": "0.8 burbujas .7 -.5 | 2.12 lodo .7 .4 | 3.8 nam .8 0 | 5.8 burbujas .7 .5 | 7.12 lodo .7 -.4", "Toma vuelo": "0.0 rueda .8 0 | 2.0 rueda .9 0", "Ya se enojó": "3.8 rueda .7 0", "Como a una uva": "1.12 lodo .6 .5 | 3.12 lodo .6 -.5 | 5.12 lodo .6 .4 | 7.0 rueda .8 0",
            "Quedan dulces": "0.0 vidrio .5 .6 | 1.8 nam .6 -.4 | 3.8 vidrio .5 -.6 | 5.8 nam .6 .4 | 6.0 vidrio .5 .5", "Todavía tiene hambre": "0.8 nam .7 -.3 | 1.8 burbujas .7 .4 | 2.8 rueda .9 0 | 3.12 nam .6 .3"}),
        *bateria({"colmillos:mastica lejos": {"Algo rueda": "0505 0050 0505 5555", "La bola": "5050 0505 5050 5555 5050 0505 5055 5500", "Ven a mi barriga": "5555 5050 5555 0505 5555 5050 5555 0000", "Se relame": "0500 0050 0505 0000", "Toma vuelo": "5555 5555 7777 0000", "Ya se enojó": "5a5a 5a5a 5a5a 7777 5a5a 5a5a 5a5a 0000",
                                              "Como a una uva": ".x..x..x.x.x", "Quedan dulces": "5555 5a5a 5555 5a5a 5555 5a5a 5555 0000", "El último rebote": "7777 7777 7777 0000", "Todavía tiene hambre": "0505 0050 0505 0050"}}, doce=True),
    ),
    climax=llegadas({
        "Algo rueda": "rueda 10 .4 > hondo:31 .4", "La bola": "carraca 8 .3 > hondo:31 .4 + muela .5", "Ven a mi barriga": "rueda 14 .45 > hondo:31 .42 + reja .3 > chatarra x..x..x..xxx .35", "Se relame": "- > hondo:27 .4 + nam .6", "Toma vuelo": "burbujas 12 .4 > hondo:24 .35",
        "Ya se enojó": "embolo 16 .32 6 > hondo:31 .5 + muela .8 + lamina .35 + roca .5", "Como a una uva": "rueda 12 .45 > hondo:31 .45 + muela .6", "Quedan dulces": "- > hondo:31 .35 + cristal .3", "El último rebote": "embolo 10 .3 2 > hondo:31 .5 + muela .8 + lamina .35 > chatarra x..x..x..xxx .4", "Todavía tiene hambre": "- > hondo:31 .42 + nam .6 + muela .5"}),
    mesa_="""
        M fagot 0 fagot tema eco=-24
        M organillo 0 organillo tema
        M baboso 0 trombon tema hueco=150-6500 eco=-22
        M serpentón 0 serpentón tema
        M ácido 0 ácido tema
        M dulces 0 xilófono tema sala=-11
        M fagot_bajo -5 fagot pan=-.35 cede=3
        M organillo_que_dobla -5 organillo pan=.25 cede=3
        B tuba -.5 tuba
        B bajo_ácido 0 bajo hueco=34-3000
        R feria -5 organillo hueco=200-5000 cede=4 eco=no
        R pellizcos -4.5 marcato
        R hierro -7 hierro
        R campanitas -7 xilófono cede=3 pan=.2
        C riff -.5 riff
        C tripa_que_ruge -3 rugido
        C arpa_de_boca -4 boca pan=.3
        C llegadas 0 llegadas
        A jugo -7.5 textura hueco=120-6500
        A lejos -3.5 lejos sala=-7
        A mastica_lejos -8 golpes_lejanos hueco=600-11000
    """,
    espacio=Espacio(salas={A: (3.0, 5000), R: (1.7, 5200), M: (1.3, 6500), B: (0.4, 1500), P: (0.7, 7500), C: (1.2, 6000)}, resonancias=((294, 0.4, 2), (588, 0.35, 2)), eco=4, bombeo=0.11),
    cortes={("La bola", 7): "#########...", ("Ven a mi barriga", 7): "#########...", ("Ya se enojó", 7): "#########..."},
)
