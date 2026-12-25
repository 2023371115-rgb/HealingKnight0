"""
TOXOPLASMA, EL TITIRITERO (jefe del Ojo): ¿JUGAMOS A LAS ESCONDIDAS? (148 BPM con swing, Re menor). 80 compases, 2 min 10 s.

Se esconde en un quiste y siempre está en otro. El tema cuenta uno, dos, tres, y se esconde: cada nota sale de un instrumento distinto y de un
lado distinto (caja de música, sintetizador, guitarra), así que hay que buscar la melodía. Luego baila una marioneta que cojea, te pide que
te quedes quietito, le molesta la luz. Cuando se acaban los juegos los tres golpes son de guitarra. Al final la melodía sale al revés: quizá
el que movía los hilos eras tú.
"""
import instrumentos_nervioso as iv
from forma_mundos import Motivo, Seccion, escrito, relativa, tema
from mesa_mundos import Espacio
from compositor_v7 import A, B, C, M, P, R
from taller import figura
from taller_jefes import acordes, bajo, bateria, capa_de_fondo, grados, guitarra, jefe, linea, llegadas, partitura, pasan, voz

ESCALA = {2, 4, 5, 7, 9, 10, 0, 1, 3}
FORMA = (
    Seccion("Se abre el telón", "Intro", 4, "Dm A7 Dm A7", fuerza=(0.84, 0.95)),
    Seccion("Las escondidas", "A", 8, "Dm Dm Bb A7 Dm Gm Edim,A7 Dm", fuerza=(0.92, 0.96)),
    Seccion("Aquí estoy, ¿o no?", "A", 8, "Dm F Gm A7 Bb F Edim A7", fuerza=(0.92, 0.97)),
    Seccion("Te veo", "B", 8, "Dm Eb Dm Eb Gm G#dim A7 A7", fuerza=(0.94, 0.98)),
    Seccion("Los hilos", "A", 8, "Gm Gm Dm Dm Bb Bb A7 A7", fuerza=(0.92, 0.97)),
    Seccion("Se acabaron los juegos", "Clímax", 8, "Dm Bb Gm A7 Dm F Eb,A7 Dm", fuerza=(1.0,)),
    Seccion("Quietito, como un ratón", "B", 8, "Dm Bbm Dm Bbm F C#dim A7 A7", fuerza=(0.87, 0.95), pausa=(7, 8, 16)),
    Seccion("Apaga esa luz", "A", 8, "Dm Eb Em F F#dim G G#dim A7", fuerza=(0.94, 1.0)),
    Seccion("El titiritero", "Clímax", 8, "Dm Gm A7 Dm Bb F Eb,A7 Dm", fuerza=(1.0,)),
    Seccion("¿Quién movía los hilos?", "B", 8, "Dm A7 Bb F Gm Dm A7 A7", fuerza=(0.90, 0.94)),
    Seccion("Baja el telón", "Resolución", 4, "Dm Eb A7 Dm", fuerza=(0.92, 0.84)),
)

TEMA = partitura({
    "Se abre el telón": "D4/2! r/2 D4/2! r/2 D4/2! r/6 | r/8 E5/1! C#5/1 A4/2 r/4 | D4/2! r/2 D4/2! r/2 D4/2! r/2 A4/2 r/2 | C#5/1! E5/1 G5/1 Bb5/1 A5/2! r/2 C#5/1! E5/1 G5/1 A5/1 C#6/2! r/2",
    "Las escondidas": "D5/2! r/2 D5/2! r/2 D5/2! r/2 A5/2! r/2 | G#5/1! A5/1 r/2 F5/1! E5/1 D5/2 r/8 | D5/2! r/2 F5/2! r/2 Bb5/2! r/2 F5/2! r/2 | C#6/1! Bb5/1 r/2 G5/1! E5/1 C#5/2 r/8 | D5/2! r/2 D5/2! r/2 D5/2! A5/2 D6/2! r/2 | C#6/1! D6/1 r/2 Bb5/1! A5/1 G5/2 r/2 G5/2 Bb5/2 D6/2"
                      " | E6/2! Bb5/1 D6/1 G5/2 Bb5/2 C#6/2! G5/2 A5/2 E5/2 | F5/2! A5/2 D5/2! r/10",
    "Aquí estoy, ¿o no?": "F5/6!^ E5/2^ D5/4^ A5/4 | C6/6!^ A5/2^ F5/8 | Bb5/4!^ G5/2^ A5/2^ Bb5/4^ G5/4 | E5/10! r/6 | F5/6!^ D5/2^ Bb4/4^ D5/4 | A5/6!^ G5/2^ F5/4^ C5/4 | Bb5/3!^ G5/3^ E5/2^ Bb4/4^ E5/4 | C#5/4! E5/4 A5/4! r/4",
    "Te veo": "D6/8!^ D6/2 r/2 C#6/2 D6/2 | Eb6/8!^ Bb5/4 G5/4 | D6/8!^ A5/2 r/2 G#5/2 A5/2 | Bb5/8!^ G5/4 Eb5/4 | D6/3! D6/3! D6/2! Bb5/4! G5/4 | D6/3! D6/3! D6/2! B5/4! G#5/4 | C#6/2! E6/2 G6/2! E6/2 C#6/2! A5/2 G5/2! E5/2 | A5/1! A5/1 r/2 A5/1! A5/1 r/2 C#6/2! A5/2 r/4",
    "Los hilos": "G4/2! Bb4/1 D5/2! Bb4/1 G4/2! D5/2! G5/1 D5/2! Bb4/1 D5/2 | G5/3! D5/3! Bb4/2 D5/3! G5/3! Bb5/2 | D4/2! F4/1 A4/2! F4/1 D4/2! A4/2! D5/1 A4/2! F4/1 A4/2 | D5/3! A4/3! F4/2 A4/3! D5/3! F5/2 | Bb4/2! D5/1 F5/2! D5/1 Bb4/2! F5/2! Bb5/1 F5/2! D5/1 F5/2 | Bb5/3! F5/3! D5/2 F5/3! Bb5/3! D6/2"
                 " | A4/2! C#5/2 E5/2! G5/2 A5/2! G5/2 E5/2! C#5/2 | Bb5/1! A5/1 G5/1 E5/1 C#5/2! E5/2 A4/4! r/4",
    "Se acabaron los juegos": "D5/2! D5/2! D5/2! r/2 A5/4! F5/4 | D5/2! D5/2! D5/2! r/2 Bb5/4! F5/4 | G5/2! G5/2! G5/2! r/2 D6/4! Bb5/4 | C#6/3! E6/3! C#6/2! A5/4! G5/2 E5/2 | F5/2! A5/2 D6/2! F6/2 E6/2! D6/2 A5/4 | A5/2! C6/2 F6/4! C6/2! A5/2 F5/4 | G5/2! Bb5/2 Eb6/2! Bb5/2 C#6/2! A5/2 G5/2! E5/2 | D5/2! D5/2! D5/2! r/2 D6/4! r/4",
    "Quietito, como un ratón": "D4/2! r/2 A4/2 r/2 F4/2! r/6 | r/4 Db5/2! r/2 Bb4/2 r/2 F4/4 | E4/2! F4/2 r/2 D4/2 A4/4! r/4 | r/4 F4/2! Bb4/2 Db5/2! F5/2 r/4 | A4/3! C5/3 F4/2 A4/4! r/4 | G4/3! E4/3 C#4/2 Bb4/4! r/4 | E4/2! r/2 G4/2! r/2 A4/2! r/2 C#5/2! r/2 | E5/1! E5/1 E5/1 E5/1 C#5/1! C#5/1 E5/1 E5/1 r/8",
    "Apaga esa luz": "A5/1! D6/1 F6/1 D6/1 A5/1! D6/1 F6/1 D6/1 A6/2! F6/2 D6/2! A5/2 | G6/3! Eb6/3! Bb5/2 Eb6/3! G6/3! Bb6/2 | B5/1! E6/1 G6/1 E6/1 B5/1! E6/1 G6/1 E6/1 B6/2! G6/2 E6/2! B5/2 | C6/3! F6/3! A6/2 F6/3! C6/3! A5/2 | C6/1! A5/1 F#5/1 A5/1 C6/1! Eb6/1 F#6/1 Eb6/1 C6/1! A5/1 F#5/1 A5/1 C6/2! Eb6/2"
                     " | B5/2! D6/2 G6/2! D6/2 B5/2! D6/2 G6/2! B6/2 | D6/1! B5/1 G#5/1 B5/1 D6/1! F6/1 G#6/1 F6/1 D6/1! B5/1 G#5/1 B5/1 D6/2! F6/2 | E6/1! G6/1 E6/1 C#6/1 A5/1! C#6/1 A5/1 G5/1 E5/4! r/4",
    "El titiritero": "D5/2! D5/2! D5/2! F5/2 A5/4! D6/4 | D6/3! C6/1 Bb5/2 A5/2 G5/4! Bb5/4 | A5/2! A5/2! A5/2! C#6/2 E6/4! G6/4 | F6/3! D6/1 E6/2 C#6/2 D6/4! F5/4 | Bb5/2! D6/2 F6/2! D6/2 Bb5/2! F5/2 D5/2! F5/2 | A5/2! C6/2 F6/2! C6/2 A5/2! F5/2 C5/2! F5/2 | G5/3! Bb5/3! Eb6/2! C#6/3! G5/3! E5/2! | D5/2! D5/2! D5/2! r/2 D6/2! r/6",
    "¿Quién movía los hilos?": "A5/2! r/2 A5/2! r/2 A5/2! r/2 D5/2! r/2 | E5/1! C#5/1 r/2 G5/1! A5/1 Bb5/2 r/8 | F5/4! D5/4 Bb4/6! r/2 | C5/4! F5/4 A5/6! r/2 | Bb5/2! r/2 Bb5/2! r/2 Bb5/2! r/2 G5/2! r/2 | F5/1! E5/1 r/2 A5/1! D6/1 F6/2 r/8 | E6/4! C#6/4 A5/4! G5/4 | E5/6! C#5/2 A4/4! r/4",
    "Baja el telón": "D5/2! r/2 D5/2! r/2 D5/2! r/6 | G5/4! Bb5/4 r/8 | C#5/2! r/2 E5/2! r/2 G5/2! r/6 | D5/4! r/12",
})


def reparte(fuente, n, k):
    """De una melodía, solo una nota de cada n: las demás las tienen otros. Entre todos la completan."""
    return lambda c: [nt for i, nt in enumerate(sorted(fuente(c), key=lambda x: x.inicio)) if i % n == k]


ESCONDE = tema("Se abre el telón", "Las escondidas", "¿Quién movía los hilos?", "Baja el telón")
BURLA = partitura({   # el theremin que se asoma donde no lo buscas
    "Las escondidas": "r/16 | r/8 A5/4!^ D6/4 | r/16 | r/8 G5/4!^ C#6/4 | r/16 | r/16 | r/16 | r/6 D6/2!^ A5/2^ F5/2^ D5/4", "Los hilos": "r/12 D6/2!^ Bb5/2 | r/16 | r/12 A5/2!^ F5/2 | r/16 | r/12 F6/2!^ D6/2 | r/16 | r/16 | r/12 E6/2!^ C#6/2",
    "Se acabaron los juegos": "A5/8!^ F5/8 | Bb5/8!^ D5/8 | D6/8!^ G5/8 | E6/4!^ C#6/4^ A5/8 | D6/8!^ A5/8 | C6/8!^ F5/8 | Bb5/8!^ C#6/8 | D6/6!^ A5/2^ F5/4 r/4", "Quietito, como un ratón": "r/12 A5/4!^ | Bb5/6!^ F5/2 r/8 | r/12 D6/4!^ | Db6/6!^ Bb5/2 r/8 | r/8 C6/4!^ A5/4 | r/8 G5/4!^ E5/4 | r/16 | r/16",
    "El titiritero": "F5/8!^ A5/8 | G5/8!^ D5/8 | E5/8!^ C#6/8 | D6/8!^ F5/8 | F5/4!^ Bb5/4^ D6/8 | F5/4!^ A5/4^ C6/8 | Bb5/8!^ A5/8 | D6/6!^ A5/2^ F5/4 r/4"})
RIFF = {
    "Te veo": "R-..rrr.R-..rrr. R-..rrr.V...R... R-..rrr.R-..rrr. R-..rrr.V...R... R..R..R.r.r.R... R..R..R.r.r.R... R.R.V.V.R.R.T.T. RR..RR..R.R.....", "Se acabaron los juegos": "R.R.R...rrR.rrR. R.R.R...rrR.rrR. R.R.R...rrR.rrR. R..R..R.V.V.T.T. R.rrR.rrR.rrV.V. R.rrR.rrR.rrV.V. R.R.V.V.R.R.V.V. R.R.R...R.......",
    "Apaga esa luz": "R...r.r.R...r.r. R..R..R.R..R..R. R...r.r.R...r.r. R..R..R.R..R..R. R.r.R.r.R.r.R.r. R.r.R.r.V.v.V.v. rrrrRrrrrrrrRrrr R.R.R.R.R.......", "El titiritero": "R.R.R.r.R-..R-.. R.rrR.rrV.vvR.rr R.R.R.r.R-..R-.. R.rrR.rrV.vvR.rr R.R.V.V.R.R.V.V. R.R.V.V.R.R.V.V. R..R..R.R..R..R. R.R.R...R.......",
}
CUERDITAS = {   # Combate cuando no hay guitarras: la cuerda grave que lo mueve
    "Se abre el telón": "R............... ........V...R... R............... R...T...V...S...", "Las escondidas": "R...........V... ......R.....r... R...........V... ......R.....r... R...........V... ......R...r.r... R...T...V...S... R...V...R.......", "Aquí estoy, ¿o no?": "R.......r....... ....V.......R... R.......r....... ....V...S...V... R.......r....... ....V.......R... R...T...V...T... R...T...V.......", "Los hilos": "R..r..R..r..R... R..R..R.R..R..R. R..r..R..r..R... R..R..R.R..R..R. R..r..R..r..R... R..R..R.R..R..R. R.T.V.S.R.T.V.S. R...V...R.......",
    "Quietito, como un ratón": "R............... ........V....... R............... ........V....... R.......V....... R.......V....... R...T...V...S... RrRrRrRr........", "¿Quién movía los hilos?": "R...........V... ......R.....r... R.......V....... R.......V....... R...........V... ......R.....r... R...T...V...S... R...V...R.......", "Baja el telón": "R............... ....R...V....... R...T...V....... R...............",
}
BAJO = {
    "Se abre el telón": "R...R...R....... ........V...R... R...R...R...V... R.t.V.s.R.t.V.s.", "Las escondidas": "R...R...R...V... R.....r.V....... R...T...V...T... R.....t.V....... R...R...R.v.O... R.....v.R.t.V... R...T...R...V... R...V...R.......", "Aquí estoy, ¿o no?": "R...T...V...X... R...V...R...T... R...T...V...T... R...V...S...V... R...T...V...X... R...V...R...T... R...T...V...T... R...V...R.......", "Te veo": "R-------R...r.r. R-------R...V... R-------R...r.r. R-------R...V... R..R..R.V...R... R..R..R.V...R... R.r.T.t.V.v.S.s. RR..RR..R.......",
    "Los hilos": "R..r..R..r..V..v R..R..V.V..V..R. R..r..R..r..V..v R..R..V.V..V..R. R..r..R..r..V..v R..R..V.V..V..R. R...T...V...S... R...V...R.......", "Se acabaron los juegos": "R.R.R...R.rrV.v. R.R.R...R.rrV.t. R.R.R...R.rrV.v. R..R..T.V.v.S.s. R.r.V.v.R.r.T.t. R.r.V.v.R.r.T.t. R.t.V.t.R.t.V.t. R.R.R...R.......",
    "Quietito, como un ratón": "R............... ......V......... R...........r... ......V.....R... R.......V....... R.......V....... R...T...V...S... O...O...........", "Apaga esa luz": "R...R...V...R... R..R..V.R..R..V. R...R...V...R... R..R..V.R..R..V. R...T...V...T... R...T...V...T... R.r.T.t.V.v.T.t. R.v.R.v.R.......", "El titiritero": "R.R.R.r.V...R... R.r.V.v.R.r.T.t. R.R.R.r.V...R... R.r.V.v.R.r.T.t. R.v.O.v.R.v.T.v. R.v.O.v.R.v.T.v. R..R..T.R..R..T. R.R.R...R.......",
    "¿Quién movía los hilos?": "R...R...R...V... R.....r.V....... R-------V------- R-------V------- R...R...R...V... R.....r.V....... R---T---V---S--- R---V---R.......", "Baja el telón": "R...R...R....... R-------........ R...R...R....... R-------........",
}
RITMO = bateria({
    "bombo": {"Se abre el telón": "X...X...X....... . X...X...X....... X...X...X.X.X.X.", "Las escondidas": "X...X...X....... X.....X......... X.......X..X.... X..X......X..... X...X...X..X..X. ..X...X...X.X... X.....X.X.....X. X...X...X.......", "Aquí estoy, ¿o no?": "X.......X.X..... X.....X......... X...X.....X..X.. X.....X...X..... X..X..X...X..X.. X.X...X....X.X.. X...X.X.X...X.X. X...X...X.......", "Te veo": "X.......XX..X... X.....X...X..... X.......XX..X... X.....X...X..X.. X..X..X...X..... X..X..X...X..X.. X...X...X...X... XX..XX..X.......",
              "Los hilos": "X..x..X..x..X... X..X..X...X..... X..x..X..x..X... X..X..X...X..X.. X..x..X..x..X... X..X..X...X..... X...X...X...X... X...X...X.......", "Se acabaron los juegos": "X.X.X...X.XX..X. X.X.X...X..X..X. X.X.X...X.XX..X. X..X..X...X.X.X. X.XXX.XXX.XXX.X. X.XXX.XXX.X.X.X. X.X.X.X.X.X.X.X. X.X.X...X.......", "Apaga esa luz": "X...X...X...X... X..X..X.X..X..X. X...X...X...X... X..X..X.X..X..X. X...X.X.X...X.X. X...X.X.X...X.X. X.X.X.X.X.X.X.X. X.X.X.X.X.......",
              "El titiritero": "X.X.X...X...X.X. X.XXX...X.XXX... X.X.X...X...X.X. X.XXX...X.XXX.X. X.X.X.X.X.X.X.X. X..X..X.X..X..X. X..X..X.X..X..X. X.X.X...X.......", "¿Quién movía los hilos?": "X...X.....X...X. ..X...X...X..... X............... ........X....... X.X...X.X....X.. X....X..X...X... X...X...X...X... X...............", "Baja el telón": "X...X...X....... . X...X...X....... X...............", "Quietito, como un ratón": ". . . . . . X...X...X...X... XXXXXXXX........"},
    "caja": {"Las escondidas": "............X... ........X.....x. ....X.......X... ........X.....xx ............X... ........X....... ....X.......X... ........xxxxXXXX", "Aquí estoy, ¿o no?": "....X.......X... ....X.......X..x ....X.......X... ....X.......X.xx ....X.......X... ....X..x....X... ..x...X...x...X. ........xxxxXXXX", "Te veo": "....X.......X... ........X......x ....X.......X... ........X.....XX ....X.......X... ....X.......X..x ..X...X...X...X. ..X...X...X.XXXX",
             "Los hilos": "......x.......X. ....X.......X..x ......x.......X. ....X.......X.xx ......x.......X. ....X.......X..x ..X...X...X...X. ........xxxxXXXX", "Se acabaron los juegos": "......X.....X... ......X.....X..x ......X.....X... ....X...X...X.XX ....X.......X... ....X.......X..X ..X...X...X...X. ......X...XXXXXX", "Apaga esa luz": "....X.......X... ..X...X...X...X. ....X.......X... ..X...X...X...X. ..X..X....X..X.. ..X..X....X..X.. .X.X.X.X.X.X.X.X ........XXXXXXXX", "El titiritero": "......X.....X... ....X.......X..X ......X.....X... ....X.......X.XX ..X...X...X...X. ....X..X....X..X ..X..X..X..X..XX ......X...XXXXXX", "¿Quién movía los hilos?": ". ........x....... . . . ........x....... ....x.......x... ............xxxx"},
    "escobillas": {"Se abre el telón": ". ........X..x.x.. . x...x...x...x...", "Las escondidas": "x...x..xx...x..x x..xx...x..xx... x.x...x.x.x...x. xx..x.xx....x.x. x.xx..x.x.xx..x. ..xx..xx..xx..xx x.x.x.x.x.x.x.x. .", "Aquí estoy, ¿o no?": "x..xx..xx..xx..x . x..xx..xx..xx..x . x..xx..xx..xx..x . x.x.x.x.x.x.x.x. .", "Quietito, como un ratón": "X.......x....... . x..x......x..... .....x.......x.. x...x...x...x... ..x...x.x...x... x.x.x.x.x.x.x.x. xxxxxxxx........", "¿Quién movía los hilos?": "x...x..xx...x..x ..x...x..xx..... X.......x....... .....X.....x..x. x.xx..x.x.xx..x. . . .", "Baja el telón": ". X............... . ."},
    "chasquidos": {"Las escondidas": "....X.......X... . ....X.......X... . ....X.......X... . . .", "Se abre el telón": "....X.......X... . ....X.......X... .", "Quietito, como un ratón": "....X........... ............X... ....X........... ............X... ....X.......X... ....X.......X... . .", "¿Quién movía los hilos?": "....X.......X... . . . ....X.......X... . . .", "Baja el telón": "....X.......X... . ....X.......X... ."}, "palos:marioneta": {"Los hilos": "x..x..x..x..x.x. x..x..x.x..x..x. x..x..x..x..x.x. x..x..x.x..x..x. x..x..x..x..x.x. x..x..x.x..x..x. x.x.x.x.x.x.x.x. .", "Se abre el telón": "X...X...X....... . X...X...X....... .", "¿Quién movía los hilos?": ". . x.......x....... x.......x....... . . x...x...x...x... .", "Baja el telón": "X...X...X....... . X...X...X....... .", "Quietito, como un ratón": ". . . . x..x............ x..x............ . ."},
    "ride": {"Aquí estoy, ¿o no?": ". x...x..xx...x..x . x...x..xx...x..x . x...x..xx...x..x . .", "Se acabaron los juegos": "x...x...x...x... x...x...x...x... x...x...x...x... . x.x.x.x.x.x.x.x. x.x.x.x.x.x.x.x. . .", "El titiritero": "x...x...x...x... . x...x...x...x... . x.x.x.x.x.x.x.x. x.x.x.x.x.x.x.x. . ."}, "charles": {"Te veo": "..x...x...x...x. . ..x...x...x...x. . x.x.x.x.x.x.x.x. x.x.x.x.x.x.x.x. . .", "Apaga esa luz": "x.xxx.xxx.xxx.xx . x.xxx.xxx.xxx.xx . ..x...x...x...x. ..x...x...x...x. xxxxxxxxxxxxxxxx ."},
    "platos": {"Te veo": "1000 . 1000 . 1000 1000 . .", "Se acabaron los juegos": "1000 1000 1000 0010 1000 1000 1010 1000", "El titiritero": "1000 1000 1000 1000 1010 1010 1010 1000", "Apaga esa luz": "1000 1010 1000 1010 1000 1000 1000 ."}, "fallos": {"Te veo": "........X....... . ........X..X.... . . . . ............XX..", "Apaga esa luz": ". ..X.........X... . ....X......X.... . . . ............X.X.", "Las escondidas": ". . . ............X... . . . ."}, "toms": {"Te veo": ". ............X.X. . ..........X.X.X. . . . .", "Se acabaron los juegos": ". . . XXXX....XXXX.... . . . .", "El titiritero": ". ............XXXX . ........XXXXXXXX . . . ."},
    "bombo_roto": {"Te veo": "1000 0010 1000 0010 1000 1000 1010 1100", "Se acabaron los juegos": "1110 1110 1110 1010 1010 1010 1111 1110", "El titiritero": "1110 1010 1110 1010 1010 1010 1010 1110"},
})

FICHA = jefe(
    nombre="Nervioso_Toxoplasma", titulo="¿Jugamos a las escondidas?", idea="un titiritero que cuenta hasta tres y se esconde: cada nota de su melodía sale de un lugar distinto", bpm=148, tonica=2, escala=ESCALA, swing=0.09, forma=FORMA, tema=TEMA,
    protagonistas=(
        voz("escondite de la izquierda", "caja de música", reparte(ESCONDE, 3, 0), tema=True, vel=0.94), voz("escondite de la derecha", "pupila", reparte(ESCONDE, 3, 1), tema=True, vel=0.9, puerta=0.9), voz("escondite de en medio", "guitarra limpia", reparte(ESCONDE, 3, 2), tema=True, vel=0.92),
        linea("la voz", "theremin", tema("Aquí estoy, ¿o no?"), tema=True, puerta=0.97), voz("la marioneta", "armónicos de guitarra", tema("Los hilos"), tema=True, vel=0.92), voz("el ratón", "guitarra con trémolo", tema("Quietito, como un ratón"), tema=True, vel=0.9), voz("la luz", "arpegiador", tema("Apaga esa luz"), tema=True, vel=0.9, puerta=0.85),
        guitarra("guitarra", tema("Te veo", "Se acabaron los juegos"), tema=True), voz("órgano de feria", "órgano mágico", tema("El titiritero"), tema=True, vel=0.92), guitarra("guitarra que dobla", tema("El titiritero", octava=-1)), voz("órgano que dobla", "órgano mágico", tema("Se acabaron los juegos", octava=-1), vel=0.86),
        linea("se asoma", "theremin", escrito(BURLA), puerta=0.95),
        bajo("contrabajo", "contrabajo", BAJO, 32, ESCALA, vel=0.88), bajo("sub", "sub", {k: BAJO[k] for k in ("Te veo", "Se acabaron los juegos", "Apaga esa luz", "El titiritero")}, 32, ESCALA), bajo("neuro", "neuro", {k: BAJO[k] for k in ("Te veo", "Se acabaron los juegos", "El titiritero")}, 32, ESCALA),
    ),
    secundarios=(
        acordes("cuerdas de guitarra", "guitarra limpia", {"Las escondidas": figura("................", "..........*.*...", v=0.58), "Aquí estoy, ¿o no?": figura("....*..*....*...", "..*...*.....*..*", v=0.6), "Los hilos": figura("......*.......*.", "*..*..*.........", v=0.6), "Quietito, como un ratón": figura("..........0.1.2.", "................", v=0.55), "Apaga esa luz": figura("..*...*...*...*.", "................", v=0.62), "¿Quién movía los hilos?": figura("................", "................", "0..1..2..1..0...", "0..1..2..1..0...", v=0.55)}, entre=(55, 73), abre=0.5),
        acordes("cortinas", "coro digital", {"Aquí estoy, ¿o no?": None, "Se acabaron los juegos": None, "El titiritero": None, "Te veo": figura("*-------........", "*---------------", v=0.6), "Quietito, como un ratón": figura("*---------------", "................", v=0.45), "¿Quién movía los hilos?": figura("*---------------", v=0.5), "Baja el telón": figura("*-------........", v=0.5), "Se abre el telón": figura("................", "*---------------", v=0.45)}, entre=(53, 71), vel=0.58, abre=0.55),
        acordes("organillo de feria", "órgano mágico", {"Los hilos": figura("*..*..*..*..*...", "................", v=0.55), "El titiritero": figura("..*...*...*...*.", "*..*..*.*..*..*.", v=0.62), "Las escondidas": figura("*...*...*.......", "................", v=0.5), "Apaga esa luz": figura("*-------........", "*---*---*---*---", v=0.55), "Se acabaron los juegos": figura("*.*.*...........", "........*...*...", v=0.6)}, entre=(58, 76), puerta=0.7, abre=0.45),
        guitarra("púa", relativa(grados(RIFF), 38, ESCALA), apagada=True), voz("cuerda que mueve", "guitarra con trémolo", relativa(grados(CUERDITAS), 38, ESCALA), vel=0.88),
    ),
    percusion=RITMO, motivo=Motivo((0, 4, 8, 12), (2, 2, 2, 2), "R! R! R! 5!"),
    ambiente=(
        capa_de_fondo("la noche del palacio", "noche", lambda c: iv.noche(c.p.n, 29, 9), 0.6),
        pasan("el teatro vacío", "lejos", {
            "Se abre el telón": "0.12 risita .7 .6 | 1.0 cruje .8 -.4 | 2.12 risita .7 -.6", "Las escondidas": "1.8 risita .7 -.7 | 3.8 risita .7 .7 | 7.10 risita .8 0", "Aquí estoy, ¿o no?": "3.10 risita .6 -.6 | 5.8 cruje .6 .5", "Te veo": "0.0 haz .7 0 | 2.0 haz .7 0 | 4.0 alarma .4 0", "Los hilos": "1.8 cruje .7 .5 | 3.8 cruje .7 -.5 | 5.8 cruje .7 .4",
            "Quietito, como un ratón": "0.0 tictac .9 .4 | 0.8 tictac .9 .4 | 1.0 tictac .9 .4 | 1.8 tictac .9 .4 | 2.0 tictac .9 .4 | 3.10 risita .7 -.5 | 5.8 risita .7 .5 | 6.0 cruje .8 0", "Apaga esa luz": "0.0 vidrio .7 .5 | 2.0 vidrio .7 -.5 | 4.0 vidrio .7 .5 | 6.0 vidrio .7 -.5", "¿Quién movía los hilos?": "1.8 risita .6 -.7 | 3.8 cruje .6 .5 | 5.8 risita .6 .7", "Baja el telón": "0.12 risita .7 0 | 1.8 cruje .8 .4 | 3.4 tictac .8 .3"}),
        *bateria({"reloj:tictac lejano": {"Se abre el telón": "9090 9090 9090 9090", "Las escondidas": "9090 0909 9090 0909 9090 0909 9999 9000", "Aquí estoy, ¿o no?": "9009 0090 9009 0090 9009 0090 9090 9900", "Te veo": "9999 0000 9999 0000 a0a0 a0a0 aaaa 9900", "Los hilos": "x..x..x..x..x... x..x..x.x..x..x. x..x..x..x..x... x..x..x.x..x..x. x..x..x..x..x... x..x..x.x..x..x. aaaa 9900", "Se acabaron los juegos": "9990 9990 9990 b5b5 aaaa aaaa 7777 9990", "Quietito, como un ratón": "9090 9090 9090 9090 9090 9090 9999 aa00",
                                            "Apaga esa luz": "7a7a b5b5 7a7a b5b5 aaaa aaaa 7777 9900", "El titiritero": "9990 a5a5 9990 a5a5 aaaa aaaa b5b5 9990", "¿Quién movía los hilos?": "9090 0909 9000 9000 9090 0909 9999 9000", "Baja el telón": "9090 9000 9090 9000"}}),
    ),
    climax=llegadas({
        "Se abre el telón": "- > hondo:26 .35", "Las escondidas": "haz 10 .25 > hondo:26 .38 + plato .25", "Aquí estoy, ¿o no?": "- > hondo:26 .38", "Te veo": "haz 12 .4 > hondo:26 .5 + susto .5 + plato .45", "Los hilos": "- > hondo:31 .38", "Se acabaron los juegos": "metal 14 .42 > hondo:26 .56 + plato .55 + descarga .4 > toms x...x...x.x.xxxx .4",
        "Quietito, como un ratón": "- > hondo:26 .4", "Apaga esa luz": "haz 16 .45 > hondo:26 .5 + cristal .6 + plato .45", "El titiritero": "plato 16 .42 > hondo:26 .56 + plato .55 + campana:62 .35", "¿Quién movía los hilos?": "- > hondo:26 .4 + plato .25", "Baja el telón": "- > hondo:26 .42 + roca .3"}),
    mesa_="""
        M escondite_de_la_izquierda 0 juguete tema pan=-.6 eco=-14
        M escondite_de_la_derecha 0 lead tema pan=.6 eco=-14
        M escondite_de_en_medio 0 limpia tema pan=0 eco=-16
        M la_voz 0 lead tema hueco=240-8500 sala=-7 eco=-13
        M la_marioneta 0 limpia tema hueco=240-12000 eco=-16
        M el_ratón 0 limpia tema hueco=130-9500 sala=-9 eco=-15
        M la_luz 0 lead tema hueco=280-12500 eco=-15
        M guitarra 0 guitarra tema hueco=200-8500 eco=-20
        M órgano_de_feria 0 órgano tema hueco=200-9500
        M guitarra_que_dobla -3.5 guitarra hueco=170-7000 pan=-.25 cede=2
        M órgano_que_dobla -4.5 órgano pan=.25 cede=2
        M se_asoma -5 lead pan=.45 sala=-6 eco=-12 cede=2
        B contrabajo 0 contrabajo
        B sub -4 sub
        B neuro -3 neuro
        R cuerdas_de_guitarra -5 limpia hueco=180-9000 ancho=1.5 cede=4
        R cortinas -6.5 coro ancho=1.5
        R organillo_de_feria -6.5 órgano hueco=200-6000 ancho=1.3 cede=4 eco=no
        C púa 0.5 púa
        C cuerda_que_mueve -1.5 limpia hueco=90-6500 pan=-.2 cede=3 sala=-12
        C llegadas 0 llegadas
        P marioneta -3 madera hueco=500-12000 sala=-11
        A noche -10 textura hueco=120-9000
        A lejos -3 lejos sala=-6
        A tictac_lejano -7 golpes_lejanos hueco=500-10500 sala=-6
    """,
    espacio=Espacio(salas={A: (2.8, 5500), R: (1.9, 6500), M: (1.6, 7500), B: (0.4, 1500), P: (0.8, 8000), C: (1.1, 6500)}, resonancias=((294, 0.25, 1), (587, 0.22, 1)), eco=3, bombeo=0.09),
    cortes={("Las escondidas", 7): "######..########", ("Aquí estoy, ¿o no?", 7): "############....", ("Los hilos", 7): "############....", ("Se acabaron los juegos", 7): "############....", ("El titiritero", 7): "##########......"},
)
