"""
EL SARRO, EL GUARDIÁN DENTAL (jefe de la Boca): SARRO FUERTE (104 BPM con swing, Fa menor). 56 compases, 2 min 9 s.

Un gigante de piedra que habla de sí mismo y con pocas palabras. El tema está escrito con el ritmo de lo que dice: «Sarro fuerte. Sarro
duro. ¡Sarro indestructible!». Cada sílaba es un pisotón. El clavecín y el xilófono de dientes de la fortaleza le corretean alrededor con el
hilo dental hasta que le arrancan una placa: entonces se queda sin piedras, sin graves y muerto de miedo, y la canción sale corriendo de
puntillas. Las placas vuelven a crecer una por una.
"""
import instrumentos_digestivo as id_
from forma_mundos import Motivo, Seccion, escrito, relativa, tema
from mesa_mundos import Espacio
from compositor_v7 import A, B, C, M, P, R
from taller import figura
from taller_jefes import acordes, bajo, bateria, capa_de_fondo, grados, jefe, llegadas, partitura, pasan, voz

ESCALA = {5, 7, 8, 10, 0, 1, 3, 4, 6}
FORMA = (
    Seccion("Sarro", "Intro", 4, "Fm Fm Db C", fuerza=(0.86, 0.95)),
    Seccion("Fuerte y duro", "A", 8, "Fm Fm Db C Fm Bbm C Fm", fuerza=(0.94, 0.97)),
    Seccion("El hilo", "A", 8, "Fm Db Bbm C Fm Db Gb C", fuerza=(0.93, 0.98)),
    Seccion("¿Eh?", "B", 4, "Db Gdim C C", fuerza=(0.92, 0.95), pausa=(3, 4, 16)),
    Seccion("Sarro desnudo", "B", 8, "Fm C Fm C Db Ab Gdim C", fuerza=(0.90, 0.96)),
    Seccion("Le vuelve a crecer", "B", 8, "Fm Fm Gb Gb Ab Ab C C", fuerza=(0.88, 1.0), pausa=(7, 8, 16)),
    Seccion("Indestructible", "Clímax", 8, "Fm Db Ab C Fm Bbm Gb,C Fm", fuerza=(1.0,)),
    Seccion("Ja, ja, ja", "Clímax", 4, "Fm Db C Fm", fuerza=(1.0,)),
    Seccion("Siempre vuelve", "Resolución", 4, "Fm Db C Fm", fuerza=(0.93, 0.86)),
)

TEMA = partitura({
    "Sarro": "F3/6! C3/2 r/8 | r/8 F3/6! C3/2 | F3/4! r/4 Ab3/4! r/4 | G3/4! E3/4 C3/4! r/4",
    "Fuerte y duro": "F3/3! F3/1 C3/3! C3/1 r/8 | F3/3! F3/1 Eb3/3! Eb3/1 r/4 C3/2! Eb3/2 | F3/2! F3/2 Ab3/2! Ab3/2 Bb3/2! Ab3/2 F3/4! | E3/4! G3/4! C4/6! r/2 | C4/3! C4/1 Ab3/3! Ab3/1 r/8 | Db4/3! Db4/1 Bb3/3! Bb3/1 r/4 F3/2! Bb3/2 | C4/2! C4/2 Bb3/2! Ab3/2 G3/2! F3/2 E3/2! G3/2 | F3/4! C3/4! F3/6! r/2",
    "El hilo": "C5/1! F5/1 Ab5/1 C6/1 r/2 Bb5/1 Ab5/1 G5/2! F5/2 r/2 C5/2 | Db5/1! F5/1 Ab5/1 Db6/1 r/2 C6/1 Bb5/1 Ab5/2! F5/2 r/2 Db5/2 | Bb4/1! Db5/1 F5/1 Bb5/1 r/2 Ab5/1 G5/1 F5/2! Db5/2 F5/2 Bb5/2 | E5/1! G5/1 C6/1 E6/1 r/2 C6/2 Bb5/2! G5/2 E5/2 r/2"
               " | F5/3! C5/1 F5/2 Ab5/2 C6/3! Ab5/1 F5/2 C5/2 | Db6/3! Ab5/1 F5/2 Ab5/2 Db5/3! F5/1 Ab5/2 F5/2 | Gb5/2! Bb5/2 Db6/2! Bb5/2 Gb5/2! F5/2 Eb5/2 Db5/2 | C5/2! E5/2 G5/2! Bb5/2 C6/4! r/4",
    "¿Eh?": "r/8 F5/2!^ Db6/6 | r/8 Bb5/2!^ Db6/6 | C6/2! r/2 Bb5/2! r/2 G5/2! r/2 E5/2! r/2 | C5/2! r/14",
    "Sarro desnudo": "F5/1! r/1 F5/1 Ab5/1 G5/1! r/1 G5/1 Bb5/1 Ab5/1! G5/1 F5/1 E5/1 F5/2! r/2 | C5/1! E5/1 G5/1 C6/1 r/2 Bb5/1 G5/1 E5/3! F5/1 G5/2! r/2 | C6/2! Ab5/1 F5/1 C5/2! F5/2 Ab5/1! C6/1 F6/1 C6/1 Ab5/2! r/2 | G5/1! Ab5/1 G5/1 F5/1 E5/1! F5/1 E5/1 Db5/1 C5/2! E5/2 G5/2! r/2"
                     " | F5/3! Ab5/3! Db6/2 F6/3! Db6/3 Ab5/2! | Eb5/2! Ab5/2 C6/6! r/2 Eb6/2! C6/2 | Db6/2! r/2 Bb5/2! r/2 G5/2! r/2 Bb5/2! r/2 | C6/1! C6/1 C6/1 C6/1 Bb5/1! Bb5/1 G5/1 G5/1 E5/2! G5/2 C6/2! r/2",
    "Le vuelve a crecer": "r/12 F3/3! F3/1 | C3/3! C3/1 r/12 | r/4 Gb3/3! Gb3/1 r/4 Db3/3! Db3/1 | r/8 Bb3/3! Bb3/1 Gb3/4! | Ab3/3! Ab3/1 Eb3/3! Eb3/1 C4/3! C4/1 Ab3/4! | Eb4/3! Eb4/1 C4/3! C4/1 Ab3/3! Ab3/1 C4/4! | C4/3! C4/1 E4/3! E4/1 G4/3! G4/1 C4/2! E4/2 | G4/2! G4/2 Bb4/2! Bb4/2 r/8",
    "Indestructible": "F4/3! F4/1 C4/3! C4/1 F4/4! Ab4/4 | F4/3! F4/1 Ab4/3! Ab4/1 Db5/8! | C5/3! C5/1 Ab4/3! Ab4/1 Eb5/4! C5/4 | E5/3! E5/1 C5/3! C5/1 G4/8! | C5/3! C5/1 Ab4/3! Ab4/1 F4/4! C5/4 | Db5/3! Db5/1 Bb4/3! Bb4/1 F4/4! Db5/4 | Db5/3! Bb4/1 Gb4/4! C5/3! G4/1 E4/4! | F4/4! C4/4! F4/6! r/2",
    "Ja, ja, ja": "C5/2! r/2 Ab4/2! r/2 F4/2! r/6 | r/4 Db5/2! r/2 Ab4/2! r/2 F4/2! r/2 | C5/2! Bb4/2 G4/2! E4/2 C5/2! Bb4/2 G4/2! E4/2 | F4/2! F4/2 C4/2! C4/2 F4/4! r/4",
    "Siempre vuelve": "F3/3! F3/1 C3/6! r/6 | r/8 F3/3! F3/1 Ab3/4! | G3/3! G3/1 E3/3! E3/1 C3/6! r/2 | r/4 F3/8! r/4",
})
SE_BURLA = partitura({   # el clavecín de la fortaleza contesta donde el Sarro respira
    "Fuerte y duro": "r/8 C6/1! Ab5/1 F5/1 C5/1 F5/2! r/2 | r/8 C5/1! F5/1 Ab5/1 C6/1 r/4 | r/16 | r/12 G5/1! E5/1 C5/2 | r/8 F5/1! Ab5/1 C6/1 F6/1 C6/2! r/2 | r/8 Db6/1! Bb5/1 F5/1 Db5/1 r/4 | r/16 | r/12 C6/1! Ab5/1 F5/2",
    "Indestructible": "F5/1! Ab5/1 C6/1 Ab5/1 F5/1! Ab5/1 C6/1 Ab5/1 F5/1! Ab5/1 C6/1 F6/1 C6/2! Ab5/2 | r/2 F5/2! r/2 Ab5/2! r/4 F6/1! Db6/1 Ab5/2 | Eb5/3! Ab5/3! C6/2! Eb6/3! C6/3! Ab5/2! | C5/1! E5/1 G5/1 E5/1 C5/1! E5/1 G5/1 C6/1 E6/1! C6/1 G5/1 E5/1 C5/2! r/2"
                      " | r/4 C6/1! Ab5/1 F5/2 r/4 F6/1! C6/1 Ab5/2 | F5/2! Bb5/2 Db6/2! Bb5/2 F6/2! Db6/2 Bb5/2! F5/2 | Gb5/1! Bb5/1 Db6/1 Bb5/1 Gb5/1! Bb5/1 Db6/1 Bb5/1 E5/1! G5/1 C6/1 G5/1 E5/1! G5/1 C6/1 G5/1 | F5/1! Ab5/1 C6/1 F6/1 C6/1! Ab5/1 F5/1 C5/1 F5/4! r/4",
    "Ja, ja, ja": "r/12 F6/1! C6/1 Ab5/2 | Db5/1! F5/1 Ab5/1 Db6/1 r/12 | r/16 | r/12 C6/1! Ab5/1 F5/2",
    "Siempre vuelve": "r/8 C6/1! Ab5/1 F5/1 C5/1 F5/2! r/2 | r/2 Db5/1! F5/1 Ab5/2! r/10 | r/16 | r/12 C5/1! Ab4/1 F4/2"})
REFUNFUÑA = partitura({"El hilo": "r/8 F3/3! F3/1 C3/2! r/2 | r/12 Db3/3! Db3/1 | r/8 Bb2/3! Bb2/1 F3/2! r/2 | r/12 C3/3! C3/1 | r/8 F3/3! F3/1 C3/3! C3/1 | r/8 Db3/3! Db3/1 Ab3/3! Ab3/1 | Gb3/3! Gb3/1 r/4 Db3/3! Db3/1 r/4 | C3/3! C3/1 E3/3! E3/1 G3/4! r/4"})
RIFF = partitura({
    "Sarro": "F3/2! r/14 | r/8 F3/2! r/6 | Db3/2! r/6 Db3/2! r/6 | C3/2! r/2 C3/2! r/2 E3/2! r/2 G3/2! r/2", "Fuerte y duro": "F3/2! r/14 | r/12 C3/2! Eb3/2 | Db3/2! r/2 Db3/2! r/2 F3/2! r/2 Ab3/2! r/2 | C3/2! r/2 E3/2! r/2 G3/2! r/6 | F3/2! r/14 | r/12 F3/2! Db3/2 | C3/2! C3/2 E3/2! E3/2 G3/2! G3/2 Bb3/2! G3/2 | F3/2! r/2 C3/2! r/2 F3/2! r/6",
    "El hilo": "F3/3! F3/3! Ab3/2! r/8 | Db3/3! Db3/3! F3/2! r/8 | Bb2/3! Bb2/3! Db3/2! r/8 | C3/2! r/2 E3/2! r/2 G3/2! r/6 | F3/2! r/2 F3/1! F3/1 r/2 C3/2! r/2 F3/2! r/2 | Db3/2! r/2 Db3/1! Db3/1 r/2 Ab3/2! r/2 F3/2! r/2 | Gb3/3! Gb3/3! Bb3/2! Db4/3! Bb3/3! Gb3/2! | C3/2! E3/2 G3/2! Bb3/2 C4/2! r/6",
    "¿Eh?": "Db3/2! r/14 | r/4 G3/2! r/10 | C3/2! r/2 C3/2! r/2 E3/2! r/2 G3/2! r/2 | C3/2! r/14", "Sarro desnudo": "r/14 C4/1! C4/1 | r/6 G3/1! G3/1 r/8 | r/14 C4/1! C4/1 | r/12 G3/2! r/2 | r/8 Db4/2! r/6 | r/8 Ab3/2! r/6 | G3/2! r/2 Bb3/2! r/2 Db4/2! r/2 Bb3/2! r/2 | C3/2! r/2 E3/2! r/2 G3/2! G3/2 Bb3/2! r/2",
    "Le vuelve a crecer": "F3/2! r/14 | F3/2! r/6 F3/2! r/6 | Gb3/2! r/6 Gb3/2! r/6 | Gb3/2! r/2 Gb3/2! r/2 Bb3/2! r/6 | Ab3/2! r/2 Ab3/2! r/2 C4/2! r/2 Ab3/2! r/2 | Ab3/2! Ab3/2 r/2 C4/2! r/2 C4/2 Eb4/2! r/2 | C3/2! C3/2 E3/2! E3/2 G3/2! G3/2 C4/2! C4/2 | E4/2! E4/2 G4/2! G4/2 r/8",
    "Indestructible": "F3/2! F3/1 F3/1 C3/2! r/2 F3/2! Ab3/2 C4/2! r/2 | Db3/3! Db3/3! Ab3/2! Db3/2! F3/2 Ab3/4! | r/2 Ab3/2! r/2 Ab3/2! Eb3/2! Ab3/2 C4/2! Eb4/2 | C3/3! C3/3! E3/2! G3/3! E3/3! C3/2! | F3/1! F3/1 F3/1 F3/1 C3/4! F3/1! F3/1 F3/1 F3/1 Ab3/4! | Bb2/4! F3/4! Bb3/2! F3/2 Db3/4! | Gb3/2! Bb3/2 Db4/2! Bb3/2 C3/2! E3/2 G3/2! Bb3/2 | F3/4! C3/4! F3/4! F3/2! r/2",
    "Ja, ja, ja": "F3/2! r/2 F3/2! r/2 F3/2! r/2 F3/1! F3/1 r/2 | r/4 Db3/2! r/2 Db3/2! r/2 Db3/2! F3/2 | C3/1! C3/1 C3/2 E3/1! E3/1 E3/2 G3/1! G3/1 G3/2 Bb3/1! Bb3/1 Bb3/2 | F3/2! F3/2 C3/2! C3/2 F3/4! r/4", "Siempre vuelve": "F3/2! r/14 | r/8 Db3/2! r/6 | C3/2! r/2 C3/2! r/10 | r/4 F3/2! r/10"})
CORRE = partitura({"Sarro desnudo": "F4/1! C5/1 Ab4/1 C5/1 F4/1! C5/1 Ab4/1 C5/1 F4/1! C5/1 Ab4/1 C5/1 F4/2! r/2 | E4/1! C5/1 G4/1 C5/1 E4/1! C5/1 G4/1 C5/1 r/8 | r/16 | r/2 E4/2! r/2 G4/2! r/2 C5/2! r/4"
                                    " | F4/3! Ab4/3! Db5/2! Ab4/3! F4/3! Db4/2! | Eb4/2! Ab4/2 r/8 C5/2! Ab4/2 | r/16 | C5/2! G4/2 E4/2! G4/2 C5/2! E5/2 G5/2! r/2"})

BAJO = {
    "Sarro": "R-----.......... ........R-----.. R---....R---.... R---V---R...rrr.", "Fuerte y duro": "R..rR...R.....r. R..rR...R...V.t. R...R...R.r.V... R...V...R.....l. R..rR...R.....r. R..rR...R...V.t. R.r.V.v.R.r.V.v. R...V...R.......", "El hilo": "R.....r.R...V... R.....r.R...V... R.....r.R...V... R...V...R.r.R... R...R.r.V...R.r. R...R.r.V...R.r. R..R..R.V..V..V. R.r.V.v.O.......",
    "¿Eh?": "R-----.......... R-----.......... R...R...R...R... R...............", "Sarro desnudo": "R...........V... ........R....... R...R...V...R... R.......R....... R..R..R.R..R..R. R.r.........V.v. R...R...R...R... R.r.R.r.V.v.R...", "Le vuelve a crecer": "R............... ....R-------.... ......R---....R- R---....R---R... R...R...R...R... R.r.....R.r.V... RrrrRrrrVvvvVvvv O.o.O.o.........",
    "Indestructible": "R..rR.r.R.r.V.v. R..rR.r.R.r.V.t. R..rR.r.R.r.V.v. R..R..R.V..V..V. R..rR.r.R.r.V.v. R..rR.r.R.r.V.t. R.r.V.v.R.r.V.v. R...V...R...R...", "Ja, ja, ja": "R...R...R...rrr. R...R...R...rrr. R.rrR.rrV.vvV.vv R.r.V.v.R.......", "Siempre vuelve": "R..rR........... ........R..rR... R...R...R------. ....R-------....",
}
RITMO = bateria({
    "barril": {"Sarro": "X............... ........X....... X.......X....... X...X...X...XXXX", "Fuerte y duro": "X..xX........... X...X.......X.X. X...X...X...X... X.......X.X..... X.XxX.....X..... X..xX...X..X..X. X.X.X.X.X.X.X.X. X.......X.......",
               "El hilo": "X.....X......... X.....X...X..X.. ..X...X.X...X... X...X...X..X..X. X.......X.X..... X.X.....X...X.X. X..X..X.X..X..X. X.X.X.X.........", "¿Eh?": "X............... ......X......... X...X...X...X... X...............",
               "Sarro desnudo": ". ............X.X. X......X..X..... ......X.......X. X..X..X.X..X..X. X.X.........X.X. X...X..X..X.X... X.......X.......", "Le vuelve a crecer": ". X............... ......X...X..... X.....X.......X. X...X...X...X... X.X.....X.X.X... X.X.X.X.X.X.X.X. XXXXXXXX........",
               "Indestructible": "X..xX..xX.X.X.X. X.....X.X....... X...X.X.X.X.X..X X..X..X.X..X..X. XXXXX...XXXXX... X.......X.X.X.X. X.X.X.X.X.X.X.X. X...X...X.......", "Ja, ja, ja": "X...X...X...x.x. ....X...X...X.X. XxxxXxxxXxxxXxxx X...X...X.......", "Siempre vuelve": "X..xX........... ........X..xX... X...X...X....... ....X.......X..."},
    "rocas": {"Sarro": "............X... X............... ....X.......X... ..X...X...X...X.", "Fuerte y duro": "........X...X... ......X...X..... ..X...X...X...X. ....X.......X.XX ......X.....X..x ......x.....X... .x.x.X.x.x.x.X.x ....X.......XXXX",
              "El hilo": "............X... .....X......X... X.........X..... ....X.X.....X... ......X...X..... ....X.......X..X ..x..x.X..x..x.X ......XXXXXX....", "Le vuelve a crecer": "X............... ....X........... X........X...... ..X...X......... X..X.....X..X... ....X.X.....X.X. .xX..xX..xX..xXX .", "¿Eh?": "............X.X. . . X...............",
              "Indestructible": "....X.......X..x ...X..X....X..X. ..X.X.....X.X... ..x..x.X..x..x.X ......X.......X. ....X.......XXXX .X.X.X.X.X.X.X.X ........XXXXXXXX", "Ja, ja, ja": "..X...X...X..... X.X...X...X...XX .X..X..X.X..X.X. ....X..X..X.X...", "Siempre vuelve": "............X... ..X............. ....X.......X... ........X......."},
    "portón": {"Indestructible": "1111 . 1111 . 1111 . 1111 1110", "Ja, ja, ja": "1111 1010 1111 1110", "Fuerte y duro": "0010 . . . . 0010 . ."}, "chatarra": {"El hilo": "0101 . 0101 0b0b . 0101 . 0ii0", "Indestructible": "0101 0b01 0101 01v1 0101 0101 0b0b 01ii", "Ja, ja, ja": "0101 0101 yyyy 0100", "Fuerte y duro": ". 0101 . . 0100 . . 0001", "Siempre vuelve": ". . 0101 ."},
    "quijada": {"Fuerte y duro": "0000 0040 . 0001 0004 . 0040 .", "El hilo": ". 0004 . 0040 0400 . . .", "¿Eh?": "0010 0010 9999 .", "Ja, ja, ja": "1110 . 7777 1100", "Siempre vuelve": "0001 . 0010 ."}, "colmillos": {"El hilo": "bcbc . . 7777 . cbcb 8888 jj00", "Sarro desnudo": "yyyy 00yy b0b0 bcbc c0c0 cbcb a7a7 7770", "Indestructible": "aaaa . . 7777 aaaa . 7777 .", "Le vuelve a crecer": ". . . . a0a0 0a0a 7777 .", "Fuerte y duro": ". . 5555 . . . 7777 ."},
    "engranes": {"Sarro desnudo": "7777 7700 0077 5c5c 7070 0707 7a7a 7700", "¿Eh?": "0000 0077 5555 .", "El hilo": "5555 . 5555 . . 5555 . ."}, "cadena": {"Fuerte y duro": "5555 . . 5050 . 5555 . 5000", "Indestructible": "5c5c . 5c5c . 5c5c 5c5c . 5000", "Siempre vuelve": "5500 0055 5500 .", "Sarro": "0000 5050 . 5555", "El hilo": ". aaaa . . aaaa . . ."},
    "resorte": {"¿Eh?": "0010 0010 . .", "Sarro desnudo": ". 0010 0001 . . . 0100 ."}, "reja": {"Le vuelve a crecer": "0010 . 0001 . 1000 . 1010 .", "Indestructible": "1000 . . . 1000 . . ."}, "muelas": {"Sarro": "1000 0010 1010 1010", "Fuerte y duro": "1000 1000 1010 1010 1000 1000 1010 1010", "El hilo": "1000 . 1000 0010 1000 . 1000 0010", "¿Eh?": "1000 . . 1000", "Le vuelve a crecer": "1000 0100 0010 1000 1010 1010 1111 1100", "Indestructible": "1010 1010 1010 1010 1010 1010 1111 1110", "Ja, ja, ja": "1110 1110 1111 1010", "Siempre vuelve": "1000 0010 1000 0100"},
}) + bateria({"resorte:latigazos": {"El hilo": "0000 0001 . 0010 . 0001 . 0001"}})

SIN_PLACAS = ("El hilo", "¿Eh?", "Sarro desnudo")      # con placas lo empuja un tubo de barro; sin ellas, un hilo

FICHA = jefe(
    nombre="Digestivo_Sarro", titulo="Sarro fuerte", idea="un gigante de piedra que habla de sí mismo con pocas palabras, y que sin sus placas sale corriendo", bpm=104, tonica=5, escala=ESCALA, swing=0.10, forma=FORMA, tema=TEMA,
    protagonistas=(
        voz("piedra que habla", "coro que gruñe", tema("Sarro", "Fuerte y duro", "Le vuelve a crecer", "Indestructible", "Ja, ja, ja", "Siempre vuelve"), tema=True, vel=0.9), voz("piedra que habla", "litófono", tema("Sarro", "Fuerte y duro", "Le vuelve a crecer", "Indestructible", "Ja, ja, ja", "Siempre vuelve", octava=1), g=0.8, vel=0.95),
        voz("clavecín", "clavecín", tema("El hilo"), tema=True, vel=0.88), voz("silbido", "silbido", tema("¿Eh?", "Sarro desnudo"), tema=True), voz("de puntillas", "xilófono de dientes", tema("Sarro desnudo", "¿Eh?"), vel=0.86),
        voz("se burla", "clavecín", escrito(SE_BURLA), vel=0.86), voz("refunfuña", "coro que gruñe", escrito(REFUNFUÑA), vel=0.86),
        bajo("tubo de barro", "tubo de barro", {k: v for k, v in BAJO.items() if k not in SIN_PLACAS}, 35, ESCALA, vel=0.92, puerta=0.85), bajo("cuerda tensa", "cuerda tensa", {k: BAJO[k] for k in SIN_PLACAS}, 35, ESCALA, vel=0.88, puerta=0.8),
        bajo("bajo ácido", "bajo ácido", {k: BAJO[k] for k in ("El hilo", "Le vuelve a crecer")}, 35, ESCALA, puerta=0.7, curva={"El hilo": (0.2, 0.45), "Le vuelve a crecer": (0.05, 0.8)}),
        bajo("sub", "sub", {k: BAJO[k] for k in ("Sarro", "Fuerte y duro", "Indestructible", "Ja, ja, ja", "Siempre vuelve", "Le vuelve a crecer")}, 35, ESCALA),
    ),
    secundarios=(
        acordes("pellizcos", "pizzicato", {"Sarro desnudo": figura("................", "........0.1.2.1.", "0.1.2.1.0.1.2.1.", "*.......*.......", "................", "..*..*..*.......", "*...*...*...*...", "................", v=0.64), "El hilo": figura("..*...*...*...*.", v=0.6), "¿Eh?": figura("............*...", v=0.6), "Siempre vuelve": figura("........0..1..2.", v=0.55)}, entre=(57, 74)),
        acordes("losas", "dron de hierro", {"Sarro": figura("*-----..........", "........*-----..", v=0.55), "Fuerte y duro": figura("*---*---........", "*---*---....*---", v=0.62), "Le vuelve a crecer": figura("*---------------", "........*-------", "*-------........", "*---....*---*---", v=0.5), "Indestructible": figura("*---*---*---*---", "*-----*-*-------", "*---------*-*-*-", "*--*--*-*--*--*-", v=0.76), "Ja, ja, ja": figura("*-..*-..*-......", v=0.76), "Siempre vuelve": figura("*---*-----......", v=0.5), "El hilo": figura("*-----..........", v=0.5)}, entre=(50, 66), abre=0.5),
        acordes("organillo", "organillo", {"Fuerte y duro": figura("..............*.", "..............*.", "..*...*...*...*.", v=0.6), "Indestructible": figura("..*...*...*...*.", "....*.......*...", "*..*..*.*..*..*.", "................", "..*...*...*...*.", "*...*...*.*.*...", v=0.62), "Ja, ja, ja": figura("..*...*...*.....", "......*...*...*.", v=0.62), "Sarro desnudo": figura("................", "................", "................", "*...*...*...*...", "*..*..*.*..*..*.", "*.*.........*.*.", "................", "*.*.*.*.*.......", v=0.6), "Le vuelve a crecer": figura("................", "................", "................", "................", "..*...*...*...*.", "*..*..*.........", "*.*.*.*.*.*.*.*.", "................", v=0.6)}, entre=(58, 75), puerta=0.6, abre=0.4),
        voz("riff", "tubo", escrito(RIFF), g=0.8, vel=0.88), voz("riff", "dron de hierro", escrito(RIFF), vel=0.88, puerta=0.85), voz("corre", "marimba", escrito(CORRE), vel=0.86),
        voz("arpa de boca", "arpa de boca", relativa(grados({"El hilo": "r...r.r.R...r.r. r.r.R...r...R.r.", "Sarro desnudo": "R.r.R.r.R.r.R...", "Fuerte y duro": "........R.r.r.R. ........r..r..r."}), 36, ESCALA), vel=0.84, puerta=0.9),
    ),
    percusion=RITMO, motivo=Motivo((0, 3, 4, 7), (3, 1, 3, 1), "R! R 5-12! 5-12"),
    ambiente=(
        capa_de_fondo("la boca vacía", "aire", lambda c: id_.fortaleza(c.p.n, 11, 9), 0.6),
        pasan("piedras y muelas", "lejos", {
            "Sarro": "0.8 muela .9 -.3 | 1.0 roca .8 .5 | 2.8 muela .9 .3 | 3.12 roca .8 -.5", "Fuerte y duro": "0.12 roca .6 .5 | 2.8 cadena .5 -.5 | 4.12 roca .6 -.5 | 6.8 cadena .5 .5", "El hilo": "0.4 latigo .7 .5 | 2.4 latigo .7 -.5 | 4.4 latigo .7 .5 | 6.4 latigo .8 -.5", "¿Eh?": "0.8 resorte .7 .4 | 1.8 resorte .7 -.4 | 2.0 roca .9 0",
            "Sarro desnudo": "0.0 gota .7 .5 | 1.8 colmillo .6 -.5 | 3.0 gota .7 -.5 | 4.8 colmillo .6 .5 | 6.0 gota .7 .4 | 7.0 colmillo .7 0", "Le vuelve a crecer": "0.0 cruje .9 -.4 | 1.0 roca .8 .4 | 2.0 cruje .9 .4 | 3.0 roca .9 -.4 | 4.0 cruje 1 0 | 5.0 roca .9 .5 | 6.0 muela .9 0", "Indestructible": "0.0 roca .7 .6 | 4.0 roca .7 -.6", "Siempre vuelve": "0.8 roca .8 -.4 | 1.4 cadena .6 .5 | 3.4 muela .9 0"}),
        *bateria({"colmillos:mastica lejos": {"Sarro": "9000 0090 9090 9999", "Fuerte y duro": "0099 0909 9999 9900 0099 0909 aaaa 9900", "El hilo": "a0a0 0a0a a0a0 aaaa a0a0 0a0a bcbc aa00", "¿Eh?": "9000 0090 9999 .", "Sarro desnudo": "aaaa aaaa aaaa bcbc aaaa aaaa 7777 aa00", "Le vuelve a crecer": "9000 9090 9090 9999 aaaa aaaa 7777 9900", "Indestructible": "a9a9 a9a9 a9a9 bcbc a9a9 a9a9 aaaa 9990", "Ja, ja, ja": "9990 9990 aaaa 9900", "Siempre vuelve": "9900 0099 9900 0900"}}),
    ),
    climax=llegadas({
        "Sarro": "- > hondo:29 .45 + muela .7", "Fuerte y duro": "carraca 10 .35 > hondo:29 .48 + muela .7 + roca .5", "El hilo": "carraca 8 .35 > hondo:29 .4 + reja .35", "¿Eh?": "- > hondo:25 .42 + grieta .6", "Sarro desnudo": "- > reja .4 + cristal .25",
        "Le vuelve a crecer": "- > hondo:29 .4 + roca .5", "Indestructible": "presion 16 .45 6 > hondo:29 .58 + muela .9 + roca .7 + lamina .35", "Ja, ja, ja": "rugido 8 .4 > hondo:29 .5 + muela .8 + roca .6", "Siempre vuelve": "- > hondo:29 .46 + roca .6 + muela .5"}),
    mesa_="""
        M piedra_que_habla 0 coro tema hueco=120-9000 eq=600/1.5/.8,2400/3/.8 ancho=1.0 sala=-11
        M clavecín 0 clavecín tema eco=-20
        M silbido 0 flautín tema hueco=380-10000
        M de_puntillas -3 xilófono pan=.15 cede=2
        M se_burla -4 clavecín pan=.35 cede=3
        M refunfuña -4 coro pan=-.35 hueco=120-7000 ancho=1.0 cede=3
        B tubo_de_barro 0 bajo hueco=38-3000 eq=90/2/.9,420/-1/.8,1300/2/.9
        B cuerda_tensa 0 bajo hueco=38-3400
        B bajo_ácido -1 bajo hueco=60-3400
        B sub -4 sub
        R pellizcos -4.5 marcato
        R losas -6.5 hierro
        R organillo -6 organillo hueco=200-5000 cede=4 eco=no
        C riff 0 riff
        C corre -3 madera pan=-.3 cede=3
        C arpa_de_boca -4 boca pan=.3
        C latigazos -6 - hueco=200-9000 sala=-13 cede=3
        C llegadas 0 llegadas
        P colmillos -3 - hueco=650-16000 eq=6500/4/.7 sala=-14 cede=2 pico=16
        P cadena -7 agudos hueco=2800-16000
        P chatarra 0.5 caja hueco=160-13000
        A aire -9 textura hueco=180-8000
        A lejos -3 lejos sala=-7
        A mastica_lejos -8 golpes_lejanos hueco=400-10000
    """,
    espacio=Espacio(salas={A: (2.8, 5500), R: (1.7, 5500), M: (1.5, 6500), B: (0.4, 1500), P: (0.9, 7500), C: (1.3, 6500)}, resonancias=((349, 0.35, 2), (698, 0.3, 2)), eco=3, bombeo=0.11),
    cortes={("Fuerte y duro", 7): "##############..", ("El hilo", 7): "############....", ("Indestructible", 7): "##############.."},
)
