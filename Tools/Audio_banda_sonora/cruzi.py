"""
T. CRUZI, EL DRAGÓN DE CHAGAS (jefe del Corazón): ¡QUE EL CORAZÓN BAILE A MI RITMO! (138 BPM, 12/8, La menor). 72 compases, 2 min 5 s.

La fragua del nivel golpea en cuatro; él no: su compás es de tres, tres, dos, dos y dos, y obliga al corazón a bailarlo. Es un son de tarima
para un dragón: jarana, arpa, quijada, dos trompetas y zapateado sobre taikos. Da latigazos, se mete a un músculo y desde ahí el pulso se
descompone (ningún compás de «Arritmia» se parte igual). Sale con alas: los cuernos, el coro y el rugido son de la segunda fase.
"""
import instrumentos_circulatorio as ic
from forma_mundos import Motivo, Seccion, escrito, tema
from mesa_mundos import Espacio
from compositor_v7 import A, B, C, M, P, R
from taller import figura
from taller_jefes import acordes, bajo, bateria, capa_de_fondo, jefe, linea, llegadas, partitura, pasan, voz

ESCALA = {9, 11, 0, 2, 4, 5, 7, 8, 10}
FORMA = (
    Seccion("Un latido de más", "Intro", 4, "Am Am F E", fuerza=(0.84, 0.95)),
    Seccion("Que el corazón baile", "A", 8, "Am Am E E Dm Am E Am", fuerza=(0.93, 0.97)),
    Seccion("El látigo", "A", 8, "C G Am E F C Dm,E Am", fuerza=(0.94, 0.98)),
    Seccion("Se metió al músculo", "B", 8, "Am Am Bb Bb Am Am E E", fuerza=(0.86, 0.94)),
    Seccion("Arritmia", "A", 8, "Am Dm Am E Am Dm F,E Am", fuerza=(0.92, 0.98)),
    Seccion("Se volvió dragón", "Clímax", 8, "Am F C G Am F E E", fuerza=(1.0,)),
    Seccion("La llamarada", "B", 8, "F G Am Am Dm F E E", fuerza=(0.90, 1.0), pausa=(7, 8, 16)),
    Seccion("El pulso morado", "A", 8, "Am Bb Am G Am Bb E E", fuerza=(0.94, 1.0)),
    Seccion("El dragón de Chagas", "Clímax", 8, "Am G F E Am G F,E Am", fuerza=(1.0,)),
    Seccion("Vuelve el ritmo", "Resolución", 4, "Dm Am E Am", fuerza=(0.92, 0.84)),
)

TEMA = partitura({   # en corcheas: doce por compás
    "Un latido de más": "A4/3! E5/3! r/2 D5/2! E5/2 | r/12 | C5/3! A4/3! F4/2! G4/2 A4/2 | B4/3! G#4/3! E4/4! r/2",
    "Que el corazón baile": "A4/3! E5/3! C5/2! D5/2 E5/2 | F5/3! E5/3 C5/2! B4/2 A4/2 | B4/3! E5/3! D5/2! C5/2 D5/2 | G#5/3! E5/3! B4/4! r/2 | D5/3! A5/3! F5/2! G5/2 A5/2 | C6/3! A5/3 E5/2! D5/2 C5/2 | B4/3! D5/3! G#5/2! F5/2 E5/2 | A4/3! E5/3! A5/4! r/2",
    "El látigo": "E5/1! G5/1 C6/1 G5/1! C6/1 E6/1 C6/2! G5/2 E5/2 | D5/1! G5/1 B5/1 G5/1! B5/1 D6/1 B5/2! G5/2 D5/2 | C6/3!^ A5/3! E5/2! A5/2 C6/2 | B5/3!^ G#5/3! E5/4! r/2"
                 " | C6/1! A5/1 F5/1 A5/1! F5/1 C5/1 F5/2! A5/2 C6/2 | E6/1! C6/1 G5/1 C6/1! G5/1 E5/1 G5/2! C6/2 E6/2 | F6/3! D6/3! E6/2! B5/2 G#5/2 | A5/2! C6/1 E6/3! A5/3! r/3",
    "Se metió al músculo": "r/3 A3/3!^ C4/3^ E4/3 | A4/4!^ E4/2^ C4/3! r/3 | r/3 Bb3/3!^ D4/3^ F4/3 | Bb4/4!^ F4/2^ D4/3! r/3 | r/3 C4/3!^ E4/3^ A4/3 | C5/4!^ A4/2^ E4/3! r/3 | r/3 B3/3!^ E4/3^ G#4/3 | B4/3! G#4/3! E4/3! D4/3",
    "Arritmia": "A5/2! E5/1 r/2 C6/2! A5/1 r/1 E5/3! | r/1 D5/2! F5/1 A5/3! r/2 F5/1 D5/2 | C6/1! B5/1 A5/1 r/3 E5/1! A5/1 C6/1 r/3 | B5/2! G#5/2! E5/2! B4/3! E5/3 | E6/2! C6/1 r/3 A5/2! E5/1 r/3 | r/2 F5/1! A5/2 D6/1 r/1 A5/2! F5/1 D5/2 | C6/1! A5/1 F5/1 C5/3! B5/1! G#5/1 E5/1 B4/3! | A5/5! r/1 A5/2! r/4",
    "Se volvió dragón": "A4/3! E5/3! A5/6! | A5/2! G5/2 F5/2 C5/3! F5/3 | G5/3! E5/3! C6/6! | B5/2! A5/2 G5/2 D5/3! G5/3 | C6/3! A5/3! E6/6! | C6/2! D6/2 C6/2 A5/3! F5/3 | B5/3! G#5/3! E5/2! G#5/2 B5/2 | E6/3! B5/3! G#5/3! r/3",
    "La llamarada": "C5/6!^ A5/6 | B5/6!^ G5/6 | C6/9!^ B5/3 | A5/9!^ E5/3 | D5/6!^ F5/3^ A5/3 | C6/6!^ A5/3^ F5/3 | E5/2! E5/1 G#5/2! E5/1 B5/2! G#5/1 B5/2! C6/1 | B5/3! r/9",
    "El pulso morado": "A3/1! A3/1 A3/1 A4/3! A3/1! A3/1 A3/1 C5/3! | Bb3/1! Bb3/1 Bb3/1 Bb4/3! Bb3/1! Bb3/1 Bb3/1 D5/3! | A4/2! E4/1 C4/3! C5/2! A4/1 E4/3! | D5/2! B4/1 G4/3! D4/2! G4/1 B4/3!"
                       " | A4/1! A4/1 A4/1 E5/3! C5/1! C5/1 C5/1 A5/3! | Bb4/1! Bb4/1 Bb4/1 F5/3! D5/1! D5/1 D5/1 Bb5/3! | B4/1! D5/1 G#5/1 B5/3! G#4/1! B4/1 E5/1 G#5/3! | E5/2! D5/1 B4/2! G#4/1 E4/3! r/3",
    "El dragón de Chagas": "A5/3! E6/3! C6/2! D6/2 E6/2 | D6/3! B5/3! G5/2! A5/2 B5/2 | C6/3! A5/3! F5/2! G5/2 A5/2 | B5/2! G#5/1 E5/3! E6/2! D6/2 B5/2 | C6/3! E6/3! A5/2! B5/2 C6/2 | B5/3! D6/3! G5/2! B5/2 D6/2 | A5/2! C6/1 F6/3! G#5/2! B5/1 E6/3! | A5/1! A5/1 A5/1 E5/3! A5/3! r/3",
    "Vuelve el ritmo": "r/6 D5/2! F5/2 A5/2 | E5/6! C5/6 | B4/3! D5/3! G#4/2! B4/2 D5/2 | A4/6! r/6",
})
RESPONDE = partitura({   # los violines del son contestan donde las trompetas respiran
    "Que el corazón baile": "r/12 | r/6 A5/2! G5/1 E5/3 | r/12 | r/6 E5/1! G#5/1 B5/1 D6/3! | r/12 | r/6 E5/2! A5/1 C6/3 | r/12 | r/6 C6/1! B5/1 A5/1 E5/3!", "El látigo": "C5/6! E5/6 | B4/6! D5/6 | A4/3! C5/3 E5/6! | G#4/3! B4/3 E5/6! | A4/6! C5/6 | G4/6! C5/6 | F4/3! A4/3 G#4/3! B4/3 | C5/3! E5/3 A4/3! r/3",
    "Se volvió dragón": "C5/12! | A4/6! C5/6 | E5/12! | D5/6! B4/6 | E5/12! | F5/6! C5/6 | E5/6! D5/6 | B4/3! E5/3! B4/3! r/3", "El dragón de Chagas": "E5/2! C5/1 A4/2! C5/1 E5/2! A5/1 C6/3 | B5/2! G5/1 D5/2! G5/1 B5/2! G5/1 D5/3 | A5/2! F5/1 C5/2! F5/1 A5/2! F5/1 C5/3 | G#5/2! E5/1 B4/2! E5/1 G#5/2! E5/1 B4/3 | E5/2! C5/1 A4/2! C5/1 E5/2! A5/1 C6/3 | D5/2! G5/1 B5/2! G5/1 D5/2! G5/1 B5/3 | C5/2! F5/1 A5/3! B4/2! E5/1 G#5/3! | E5/3! C5/3! A4/3! r/3"})
CUERNOS = partitura({   # Combate: los cuernos graves
    "Un latido de más": "A2/2! r/10 | r/6 A2/2! r/1 A2/3! | F2/2! r/4 F2/2! r/4 | E2/3! E2/3! B2/2! B2/2 E3/2", "Que el corazón baile": "A2/3! A2/3! r/6 | r/6 C3/2! B2/2 A2/2 | E2/3! E2/3! r/6 | r/6 B2/2! G#2/2 E2/2 | D3/3! D3/3! r/2 A2/2! D3/2 | A2/3! C3/3! r/2 E3/2! C3/2 | E3/3! B2/3! G#2/2! B2/2 E3/2 | A2/3! E3/3! A2/4! r/2",
    "El látigo": "C3/2! r/7 G3/3! | G2/2! r/7 D3/3! | A2/3! E3/3! r/6 | E3/3! B2/3! E2/4! r/2 | F2/2! r/7 C3/3! | C3/2! r/7 E3/3! | D3/3! A2/3! E3/3! B2/3! | A2/2! A2/1 E3/3! A2/3! r/3", "Se metió al músculo": "A2/2! r/10 | r/9 A2/3! | Bb2/2! r/10 | r/9 Bb2/3! | A2/2! r/4 A2/2! r/4 | r/6 A2/2! r/1 C3/3! | E2/3! r/3 E2/3! r/3 | E2/3! G#2/3! B2/3! E3/3!",
    "Arritmia": "A2/2! r/3 A2/2! r/2 E3/3! | r/1 D3/2! r/3 D3/2! r/2 A2/2! | A2/1! r/5 A2/1! r/5 | E3/2! E3/2! E3/2! B2/3! B2/3! | A2/2! r/4 A2/2! r/4 | r/2 D3/2! r/3 A2/2! r/1 D3/2! | F2/3! C3/3! E2/3! B2/3! | A2/5! r/1 A2/2! r/4", "Se volvió dragón": "A2/2! A2/1 E3/2! A2/1 A3/2! E3/1 A2/3! | F2/2! F2/1 C3/2! F2/1 F3/2! C3/1 A2/3! | C3/2! C3/1 G3/2! C3/1 C4/2! G3/1 E3/3! | G2/2! G2/1 D3/2! G2/1 G3/2! D3/1 B2/3! | A2/3! C3/3! E3/3! A3/3! | F2/3! A2/3! C3/3! F3/3! | E2/2! E2/1 G#2/2! G#2/1 B2/2! B2/1 E3/3! | E3/3! B2/3! E2/3! r/3",
    "La llamarada": "F2/3! r/9 | G2/3! r/9 | A2/3! r/3 A2/3! r/3 | A2/3! r/3 C3/3! r/3 | D3/3! r/3 D3/3! r/3 | F3/3! r/3 F3/3! r/3 | E3/2! E3/1 G#3/2! G#3/1 B3/2! B3/1 D4/2! D4/1 | E4/3! r/9", "El pulso morado": "A2/3! r/3 A2/3! r/3 | Bb2/3! r/3 Bb2/3! r/3 | A2/2! A2/1 r/3 C3/2! C3/1 r/3 | G2/2! G2/1 r/3 B2/2! B2/1 r/3 | A2/1! A2/1 A2/1 E3/3! A2/1! A2/1 A2/1 C3/3! | Bb2/1! Bb2/1 Bb2/1 F3/3! Bb2/1! Bb2/1 Bb2/1 D3/3! | E2/3! G#2/3! B2/3! E3/3! | E3/2! D3/1 B2/2! G#2/1 E2/3! r/3",
    "El dragón de Chagas": "A2/3! A2/3! C3/2! D3/2 E3/2 | G2/3! G2/3! B2/2! C3/2 D3/2 | F2/3! F2/3! A2/2! B2/2 C3/2 | E2/2! G#2/1 B2/3! E3/2! D3/2 B2/2 | A2/2! E3/1 A3/3! E3/2! C3/2 A2/2 | G2/2! D3/1 G3/3! D3/2! B2/2 G2/2 | F2/3! C3/3! E2/3! B2/3! | A2/1! A2/1 A2/1 E3/3! A2/3! r/3", "Vuelve el ritmo": "D3/2! r/10 | A2/2! r/4 A2/2! r/4 | E2/3! r/3 E2/3! r/3 | A2/3! r/9"})

BAJO = {
    "Un latido de más": "R..R..R.R.V. R.....R..... R..R..T.R.V. R..V..R.T.V.", "Que el corazón baile": "R..V..R.V.T. R..R..V.T.R. R..V..R.S.V. R..V..R...l. R..V..R.T.V. R..T..V.T.R. R..V..T.V.S. R..V..O...l.", "El látigo": "R..r..V..T.. R..r..V..T.. R..V..O.V.T. R..V..T.R.l. R..r..V..T.. R..r..V..T.. R..V..R..V.. R..V..R..l..", "Se metió al músculo": "R........... ......V..... R........... ......V..... R.....V..... R.....T..... R..R..V..V.. R..T..V..S..",
    "Arritmia": "R....R...V.. .R.....R.V.. R.....V..... R.R.R.V..V.. R.....V..... ..R....V..R. R..V..R..V.. R.....R.....", "Se volvió dragón": "R.rR.rR.rV.v R.rR.rR.rV.t R.rR.rR.rV.v R.rR.rR.rV.t R.rT.tV.vO.o R.rT.tV.vO.v R.rV.vR.rV.v R..V..R.....", "La llamarada": "R........... R........... R.....V..... R.....T..... R.....V..... R.....T..... R.rR.rT.tV.v R...........",
    "El pulso morado": "Rrr...Rrr... Rrr...Rrr... R.rV..R.rT.. R.rV..R.rT.. RrrV..RrrT.. RrrV..RrrT.. RrrVvvRrrTtt R.tV.tR.....", "El dragón de Chagas": "R..R..T.C.V. R..R..T.C.V. R..R..T.C.V. R.tV..O.S.V. R.rV.vO.V.T. R.rV.vO.V.T. R..V..R..V.. RrrV..R.....", "Vuelve el ritmo": "R..V..R.T.V. R.....V..... R..V..R.T.V. R...........",
}
RITMO = bateria({
    "taiko": {"Un latido de más": "X..X..X.X.X. X..x..X..x.x X..X..X.X.X. X..X..X.X.X.", "Que el corazón baile": "X..X..X...X. X..X....X... X..X..X...X. X..X..X.X... X..X..X...X. X..X....X.X. X..X..X.X.X. X..X..X.....", "El látigo": "X..x..X..... X..x..X..X.. X..X..X.X.X. X..X..X..... X..x..X..... X..x..X..X.. X..X..X..X.. X.XX..X.....", "Se metió al músculo": "X........... ......X..... X........... ......X..X.. X.....X..... X..X..X..... X..X..X..X.. X.XX.XX.XX.X",
              "Arritmia": "X....X...X.. .X.....X.X.. X.....X..... X.X.X.X..X.. X.....X..... ..X....X..X. X..X..X..X.. X.....X.....", "Se volvió dragón": "X.XX..X.XX.. X.XX..X..X.X X.XX..X.XX.. X.X.X.X.X.X. X.XX.XX.XX.X X.X.X.X..X.. X..X..X.X.X. X..X..X.....", "La llamarada": "X........... X........X.. X.....X..... X.....X..... X..X..X..X.. X..X..X..X.. X.XX.XX.XX.X X...........", "El pulso morado": "X.....X..... X.....X..... X.X...X.X... X.X...X.X... X..X..X..X.. X..X..X..X.. XXXX..XXXX.. X.XX.XX.....",
              "El dragón de Chagas": "X..X..X.X.X. X..X..X.X.X. X..X..X.X.X. X.XX..X.X.X. X.XX.XX.X.X. X.XX.XX.X.X. X..X..X..X.. XXXX..X.....", "Vuelve el ritmo": "X..X..X.X.X. X.....X..... X..X..X.X.X. X..........."},
    "palos:tarima": {"Un latido de más": ". ...x..x.x.x. . x.xx.xx.x.x.", "Que el corazón baile": "x.xx.xxxx.xx x.xx.xX.X.X. x.xx.xxxx.xx X.X.X.xxxxxx x.xx.xxxx.xx x.xx.xX.X.X. xxxxxxX.X.X. X..X..X.....", "El látigo": "...x.....x.x . ...x.....x.x xxxxxxX..... ...x.....x.x . X.xX.xX.xX.x .", "Arritmia": "xx.x.xx.x.xx .xx.xx..xx.x xxx...xxx... x.x.x.xxxxxx xx.x..xx.x.. ..xx.x.xx.xx xxxx..xxxx.. xxxxxx......", "El dragón de Chagas": "x.xx.xX.X.X. x.xx.xX.X.X. x.xx.xX.X.X. xxxxxxX.X.X. xxxxxxX.X.X. xxxxxxX.X.X. xxxXxxxxxXxx xxxX..X.....", "El pulso morado": "...X.....X.. ...X.....X.. . . xxxX..xxxX.. xxxX..xxxX.. xxxxxxxxxxxx .", "Vuelve el ritmo": "x..x..x.x.x. . x..x..x.x.x. ."},
    "quijada": {"Que el corazón baile": "X..........." " . X........... ......X..... X........... . X........... ......X.....", "El látigo": ". ......X..... . ......X..... . ......X..... . ......X.....", "Se volvió dragón": "X........... . X........... . X........... . X.....X..... .", "El dragón de Chagas": "X........... X........... X........... ......X..... X........... X........... X.....X..... .", "Un latido de más": "X........... . ......X..... ."},
    "taikos": {"Que el corazón baile": ". ......x.xXxx . ......X.X.XX . ......x.xXxx . ......XxxXXX", "El látigo": "......X..X.X ......X..X.X ...X..X.X.X. ......XxxXxx ......X..X.X ......X..X.X ..X..X..X..X ......XXXXXX", "Se volvió dragón": "...X.x...X.x ...X.x..X.XX ...X.x...X.x .X.X.X.X.X.X ..x..X..x..X .X.X.X..XxxX .x..x..X.X.X ......XXXXXX", "La llamarada": ". . . ......x..x.x ..x..x..x..x ..x..x..x..x xxxxxxxxxxxx .", "El pulso morado": "...X.....X.. ...X.....X.. .x.X.x.x.X.x .x.X.x.x.X.x ..xX.x..xX.x ..xX.x..xX.x ....XX....XX ......XXXXXX",
               "El dragón de Chagas": "..xX.x.X.X.X ..xX.x.X.X.X ..xX.x.X.X.X .xx.xx.X.X.X ..X..X.X.X.X ..X..X.X.X.X .xx.xx.xx.xx ......XXXXXX", "Arritmia": ". ............ ...X.....X.. ........XxXx ...X.....X.. . .x..x..x..x ......X.XXXX", "Se metió al músculo": ". . . . ...x.....x.. ...x.....x.x .x..x..x..x. ......xxxXXX"},
    "parches": {"El látigo": "xxxXxxxxxXxx . . . xxxXxxxxxXxx . . .", "Se volvió dragón": ". xxxxxxxxxxxx . xxxxxxxxxxxx . xxxxxxxxxxxx xxXxxXxxXxxX .", "El dragón de Chagas": ". xxxxxxxxxxxx . xxxxxxxxxxxx . xxxxxxxxxxxx xxXxxXxxXxxX .", "La llamarada": ". . . . x..x..x..x.. x..x..x..x.. xxXxxXxxXxxX .", "Que el corazón baile": ". . ..x..x.x.x.x . . . ..x..x.x.x.x ."},
    "sonajero": {"Que el corazón baile": "xooxooxoxoxo . xooxooxoxoxo . xooxooxoxoxo . xooxooxoxoxo .", "El látigo": "xooxooxooxoo . xooxooxoxoxo . xooxooxooxoo . . .", "El dragón de Chagas": "xooxooxoxoxo . xooxooxoxoxo . xooxooxoxoxo . . .", "Se volvió dragón": "xooxooxooxoo . xooxooxooxoo . xooxooxooxoo . . .", "Se metió al músculo": "x........... ...x.....x.. x........... ...x.....x.. x..x..x..x.. x..x..x..x.. . ."},
    "aros": {"El látigo": ". . . ........x.x. . . . ........x.x.", "Arritmia": "..x...x...x. x...x...x... ....x.....x. .x.x.x...... ....x.....x. x...x.x...x. . ...x..x.....", "El pulso morado": ". . x..x..x..x.. x..x..x..x.. . . ..x..x..x..x ."},
    "platos": {"Se volvió dragón": "1000 0010 1000 0010 1000 1000 1000 1000", "El dragón de Chagas": "1000 1000 1000 1010 1000 1000 1010 0100", "La llamarada": "1000 1000 1000 . 1000 1000 . 1000", "El pulso morado": ". . . . 0101 0101 . ."},
    "alas": {"Se volvió dragón": "X.....X..... X.....X..... X.....X..... X.....X..... X..X..X..X.. X..X..X..X.. X..X..X..X.. X...........", "El dragón de Chagas": "...X.....X.. ...X.....X.. ...X.....X.. ...X.....X.. ...X.....X.. ...X.....X.. . .", "La llamarada": "X.....X..... X.....X..... X.....X..... X.....X..... X..X..X..X.. X..X..X..X.. . ."},
    "latido": {"Un latido de más": "X..o........ X..o..X..o.. X..o........ X..o..X.oX.o", "Se metió al músculo": "X..o........ X..o...X..o. .X..o....... X..o..X..o.. X.o....X..o. ..X..o.X..o. X..o.X..o.X. X.oX.oX.oX.o", "Arritmia": "X..o.....X.. .X..o....... X..o...X..o. ..X..o...... X..o.X..o... ...X..o..X.. X..o..X..o.. X..o........", "El pulso morado": "X..o..X..o.. X..o..X..o.. X..o..X..o.. X..o..X..o.. X..o..X..o.. X..o..X..o.. XoXoXoXoXoXo X...........", "Vuelve el ritmo": "X..o........ X..o..X..o.. X..o..X..o.. X..o........"},
    "gritos": {"Se volvió dragón": ". ......X.X... . ......X.X... . ......X.X... . ......X.....", "El dragón de Chagas": "......X.X.X. . ......X.X.X. . ......X.X.X. . X..X..X..X.. ...X..X.....", "Que el corazón baile": ". . . ........X.X. . . . ........X..."},
}, doce=True)

FICHA = jefe(
    nombre="Circulatorio_TCruzi", titulo="¡Que el corazón baile a mi ritmo!", idea="un son de tarima para un dragón: tres, tres, dos, dos y dos, y el corazón tiene que bailarlo", bpm=138, tonica=9, escala=ESCALA, pulsos=12, forma=FORMA, tema=TEMA,
    protagonistas=(
        voz("trompetas", "trompetas", tema("Un latido de más", "Que el corazón baile", "Se volvió dragón", "El dragón de Chagas"), tema=True, vel=0.9), voz("chirimía", "chirimia", tema("El látigo"), tema=True), voz("violonchelo", "chelo", tema("Se metió al músculo", "El pulso morado"), tema=True),
        voz("flauta de hueso", "hueso", tema("Arritmia"), tema=True, suelta=0.75), linea("la llama", "trombo", tema("La llamarada"), tema=True, abajo=260.0, arriba=3600.0, puerta=0.96), voz("arpa", "arpa", tema("Vuelve el ritmo"), tema=True, vel=0.9),
        voz("violines", "cuerdas", escrito(RESPONDE), vel=0.84, puerta=0.85), voz("cuernos que doblan", "cuerno", tema("Se volvió dragón", "El dragón de Chagas", octava=-1)),
        bajo("arpa grande", "arpa", {k: v.replace("l", "v") for k, v in BAJO.items()}, 45, ESCALA, vel=0.94), bajo("leona", "guembri", {k: BAJO[k] for k in ("Se metió al músculo", "Arritmia")}, 33, ESCALA, vel=0.9), bajo("sub", "sub", BAJO, 33, ESCALA),
    ),
    secundarios=(
        acordes("jarana", "jarana", {"Un latido de más": figura("*..*..*.*.*.", "*..*..*.*.*.", v=0.55), "Que el corazón baile": figura("*.**.**.*.*.", "*.**.***.*.*", "*.**.**.*.*.", "***.*.*.*.*.", v=0.62), "El látigo": figura("*.**.**.**.*", "*..*.**..*.*", "*.**.**.*.*.", "*..*..*.....", v=0.6), "Arritmia": figura("*....*...*..", ".*.....*.*..", "*.....*.....", "*.*.*.*..*..", "*.....*.....", "..*....*..*.", "*..*..*..*..", "*.....*.....", v=0.64),
                                      "Se volvió dragón": figura("*.**.**.**.*", "**.**.**.**.", v=0.6), "El dragón de Chagas": figura("*.**.**.*.*.", "*.**.***.*.*", "*.**.**.*.*.", "***.*.*.*.*.", "******.*.*.*", "*.**.***.*.*", "*..*..*..*..", "****..*.....", v=0.64), "Vuelve el ritmo": figura("*..*..*.*.*.", "*...........", v=0.52), "El pulso morado": figura("...*.....*..", "...*.....*..", ".*.*.*.*.*.*", ".*.*.*.*.*.*", "****..****..", "****..****..", "************", "*.**.**.....", v=0.6)}, entre=(57, 75), n=4, abre=0.55),
        acordes("arpa que corre", "arpa", {"Que el corazón baile": figura("012012012012", "............", "210210210210", "............", v=0.6), "El látigo": figura("............", "0.12.10.12.1", v=0.6), "Se metió al músculo": figura("..........0.", "1.2.........", v=0.55), "La llamarada": figura("012012012012", "210210210210", v=0.6), "Se volvió dragón": figura("012210012210", v=0.6), "El dragón de Chagas": figura("012012012012", "210012210012", v=0.6)}, entre=(62, 81), abre=0.5),
        acordes("coro", "coro ritual", {"Se volvió dragón": None, "El dragón de Chagas": None, "La llamarada": None, "Se metió al músculo": figura("*-----------", v=0.5), "El pulso morado": figura("*-----......", v=0.5), "Un latido de más": figura("............", "*-----------", v=0.45)}, entre=(48, 67), vel=0.6, abre=0.55),
        voz("cuernos graves", "cuerno", escrito(CUERNOS), suelta=0.8), linea("rugido", "rugido", escrito(partitura({k: v for k, v in {"Se volvió dragón": "A1/12!^ | F1/12!^ | C2/12!^ | G1/12!^ | A1/12!^ | F1/12!^ | E1/12!^ | E1/9! r/3", "El dragón de Chagas": "A1/12!^ | G1/12!^ | F1/12!^ | E1/12!^ | A1/12!^ | G1/12!^ | F1/6!^ E1/6 | A1/9! r/3"}.items()})), puerta=0.98),
    ),
    percusion=RITMO, motivo=Motivo((0, 4, 8, 10.667, 13.333), (4, 4, 2.6, 2.6, 2.6), "R! 5! 3! 4 5"),
    ambiente=(
        capa_de_fondo("la fragua del corazón", "fragua", lambda c: ic.fragua(c.p.n, 41, 30), 0.5),
        pasan("el dragón", "lejos", {
            "Un latido de más": "0.0 latido .9 0 | 1.0 rugido .5 -.4 | 2.8 ala .6 .4", "Que el corazón baile": "1.8 temple .5 .5 | 3.8 ala .5 -.5 | 5.8 temple .5 -.5 | 7.8 latido .8 0", "El látigo": "0.0 latigo .8 -.5 | 1.8 latigo .8 .5 | 4.0 latigo .8 .5 | 5.8 latigo .8 -.5 | 7.8 llamarada .4 0", "Se metió al músculo": "0.0 tierra .8 -.4 | 2.0 tierra .8 .4 | 4.0 rugido .4 -.5 | 6.0 rugido .5 .5",
            "Arritmia": "1.0 latido .8 -.3 | 3.0 latido .8 .3 | 5.0 latido .8 0 | 6.8 tierra .7 0", "Se volvió dragón": "0.0 llamarada .6 -.5 | 2.0 llamarada .6 .5 | 4.0 llamarada .6 -.5 | 6.0 llamarada .6 .5", "La llamarada": "0.0 llamarada .8 -.6 | 2.0 llamarada .8 .6 | 4.0 llamarada .8 -.6 | 5.8 llamarada .8 .6", "El pulso morado": "0.4 tierra .7 -.5 | 1.4 tierra .7 .5 | 2.4 tierra .7 -.5 | 3.4 tierra .7 .5 | 4.4 tierra .7 0 | 5.4 tierra .7 0",
            "El dragón de Chagas": "0.0 llamarada .5 .5 | 3.0 llamarada .5 -.5 | 6.0 llamarada .6 0", "Vuelve el ritmo": "0.0 latido .9 0 | 1.0 latido .9 0 | 2.0 latido .8 0 | 3.0 fuelle .6 .3"}),
        *bateria({"aros:tarima lejana": {"Un latido de más": "x..x..x.x.x. . x..x..x.x.x. 7777", "Que el corazón baile": "x.xx.xx.x.x. 0066 x.xx.xx.x.x. 6666 x.xx.xx.x.x. 0066 7777 6600", "El látigo": "8080 0066 8080 6600 8080 0066 7777 6600", "Se metió al músculo": "6000 0600 0060 0600 6060 0606 7070 7777", "Arritmia": "x....x...x.. .x.....x.x.. 6060 x.x.x.x..x.. 6060 ..x....x..x. 7777 6000",
                                             "Se volvió dragón": "7070 8080 7070 8080 7878 8787 7777 6600", "La llamarada": "6000 6000 6060 6060 6666 6666 7777 6000", "El pulso morado": "0606 0606 5a5a 5a5a 7676 7676 7777 8800", "El dragón de Chagas": "xxxxxxx.x.x. x.xx.xx.x.x. xxxxxxx.x.x. x.xx.xx.x.x. xxxxxxx.x.x. x.xx.xx.x.x. 7777 7600", "Vuelve el ritmo": "x..x..x.x.x. 6000 x..x..x.x.x. 6000"}}, doce=True),
    ),
    climax=llegadas({
        "Un latido de más": "- > hondo:33 .36", "Que el corazón baile": "fuelle 12 .4 > hondo:33 .44 + taiko:31 .5", "El látigo": "- > hondo:36 .42 + taiko:31 .4", "Se metió al músculo": "- > hondo:33 .45 + roca .5", "Arritmia": "fuelle 10 .35 > hondo:33 .42", "Se volvió dragón": "rugido 16 .5 > hondo:33 .56 + llamarada .5 + taiko:31 .7 + platos .4 > taikos x..x..x..xxx .42",
        "La llamarada": "llamarada 12 .42 > hondo:29 .5 + llamarada .5", "El pulso morado": "- > hondo:33 .46 + taiko:31 .5", "El dragón de Chagas": "rugido 16 .48 6 > hondo:33 .58 + taiko:31 .75 + alas .5 + platos .45", "Vuelve el ritmo": "- > hondo:26 .42 + campana:57 .4"}),
    mesa_="""
        M trompetas 0 trompeta tema hueco=280-12500 ancho=1.2
        M chirimía 0 chirimía tema hueco=300-11500
        M violonchelo 0 chelo tema eco=-22
        M flauta_de_hueso 0 flauta tema eco=-17
        M la_llama 0 trombo tema hueco=150-8500
        M arpa 0 arpa tema
        M violines -5 cuerdas hueco=280-9500 cede=4
        M cuernos_que_doblan -3.5 cuerno cede=2
        B arpa_grande 0 - hueco=75-6000 eq=130/2.5/.8,400/-1.5/.8,2200/2/.8 ancho=0 sala=-17 bombeo=.2 cede=3
        B leona -1 guembri
        B sub -3 sub
        R jarana -3.5 jarana
        R arpa_que_corre -6 arpa ancho=1.4 cede=4
        R coro -6 coro
        C cuernos_graves -1 cuerno hueco=80-6000 cede=3
        C rugido -5 rugido hueco=90-3600
        C llegadas 0 llegadas
        P tarima -5 madera hueco=300-12000 sala=-17
        P quijada -1 madera hueco=260-10000 sala=-12
        P alas -.5 - hueco=90-8000 sala=-12 cede=2 pico=15
        A fragua -9 textura hueco=120-8000
        A lejos -3 lejos sala=-7
        A tarima_lejana -8 golpes_lejanos hueco=500-10500
    """,
    espacio=Espacio(salas={A: (3.2, 5000), R: (2.0, 6500), M: (1.7, 7000), B: (0.4, 1500), P: (0.9, 7500), C: (1.5, 6000)}, resonancias=((220, 0.3, 1), (330, 0.28, 1)), eco=4, bombeo=0.09),
    cortes={("Que el corazón baile", 3): "##########..", ("El látigo", 7): "#########...", ("Se volvió dragón", 7): "#########...", ("El dragón de Chagas", 7): "#########..."},
)
