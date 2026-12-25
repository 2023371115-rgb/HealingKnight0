"""
EPSTEIN-BARR, EL INFILTRADO (jefe del Bazo): UNA PROPUESTA PARA TI (112 BPM, Do menor). 56 compases, 2 min.

La enfermedad del beso. No amenaza: invita. Es un caballero de voz grave que canta un bolero al oído, un violonchelo sobre tambores de mano,
claves de hueso y un bajo que no se separa de ti; de vez en cuando, un beso. Su melodía empieza en una nota larga y se deja caer. En «Todos
tenemos un lado oscuro» es la misma, puesta de cabeza: sube, gruñe y muerde. Las dos acaban cantando a la vez.
"""
import instrumentos_circulatorio as ic
from forma_mundos import Motivo, Seccion, escrito, tema
from mesa_mundos import Espacio
from compositor_v7 import A, B, C, M, P, R
from taller import figura
from taller_jefes import acordes, bajo, bateria, capa_de_fondo, jefe, llegadas, partitura, pasan, voz

ESCALA = {0, 2, 3, 5, 7, 8, 10, 11, 1, 4}
FORMA = (
    Seccion("Buenas noches, caballero", "Intro", 4, "Cm Fm G7 Cm", fuerza=(0.86, 0.94)),
    Seccion("Una propuesta", "A", 8, "Cm Fm Bb7 Eb Ab Ddim G7 Cm", fuerza=(0.92, 0.95)),
    Seccion("Ven", "A", 8, "Cm C7 Fm Bb7 Eb Ab Ddim,G7 Cm", fuerza=(0.94, 0.97)),
    Seccion("El beso", "B", 8, "Eb Cm Ab Bb7 Eb C7 Fm G7", fuerza=(0.88, 0.94)),
    Seccion("Todos tenemos un lado oscuro", "Clímax", 8, "Cm Db Cm Db Fm Cm Ddim G7", fuerza=(1.0,)),
    Seccion("Quédate para siempre", "B", 8, "Cm Cm Bb Bb Ab Ab G G", fuerza=(0.90, 1.0), pausa=(7, 8, 16)),
    Seccion("Dejen de escuchar a esa máquina", "Clímax", 8, "Cm Fm Bb Eb Ab Fm G Cm", fuerza=(1.0,)),
    Seccion("Permanecer oculto", "Resolución", 4, "Cm Fm G7 Cm", fuerza=(0.92, 0.86)),
)

TEMA = partitura({
    "Buenas noches, caballero": "r/8 G3/2! C4/2 Eb4/4 | F4/6!^ Eb4/2 C4/4 r/4 | r/8 B3/2! D4/2 F4/4 | Eb4/6!^ D4/2 C4/4 r/4",
    "Una propuesta": "G4/6!^ F4/1^ Eb4/1 C4/4 Eb4/4 | Ab4/6!^ G4/1^ F4/1 C4/8 | F4/6!^ Eb4/1^ D4/1 Bb3/4 D4/4 | G4/10! r/2 Eb4/2 G4/2 | C5/6!^ Bb4/1^ Ab4/1 Eb4/4 Ab4/4 | Ab4/4! F4/4 D4/4! F4/4 | B3/4! D4/2 F4/2 Ab4/4! G4/4 | Eb4/4! D4/2 Eb4/2 C4/6! r/2",
    "Ven": "r/2 G5/2! C6/4 Eb6/4!^ D6/2^ C6/2 | Bb5/6!^ G5/2 E5/8 | r/2 F5/2! Ab5/4 C6/4!^ Bb5/2^ Ab5/2 | Ab5/6!^ F5/2 D5/8 | r/2 Eb5/2! G5/4 Bb5/4!^ Ab5/2^ G5/2 | C6/6!^ Bb5/2 Ab5/4! Eb5/4 | F5/3! Ab5/3! D6/2 B5/3! G5/3! F5/2 | Eb5/4! G5/4 C5/4! r/4",
    "El beso": "Bb4/8!^ G4/8 | C5/8!^ G4/4^ Eb4/4 | C5/6!^ Bb4/2^ Ab4/4^ C5/4 | D5/12! r/4 | Eb5/8!^ Bb4/8 | E5/8!^ C5/4^ G4/4 | F5/6!^ Eb5/2^ C5/4^ Ab4/4 | B4/8! D5/4! r/4",
    "Todos tenemos un lado oscuro": "C4/6! D4/1 Eb4/1 G4/4! Eb4/4 | Db4/6! Eb4/1 F4/1 Ab4/8! | G4/6! Ab4/1 Bb4/1 C5/4! G4/4 | Ab4/6! Bb4/1 C5/1 Db5/8! | C5/6! Db5/1 Eb5/1 F5/4! C5/4 | Eb5/6! D5/1 C5/1 G4/8! | F4/3! Ab4/3! D5/2! F5/4! D5/4 | B4/3! D5/3! F5/2! G5/4! r/4",
    "Quédate para siempre": "G5/2! r/2 G5/2! r/2 G5/4! Eb5/4 | C5/2! r/2 Eb5/2! r/2 G5/6! r/2 | F5/2! r/2 F5/2! r/2 F5/4! D5/4 | Bb5/4! F5/2 D5/2 F5/6! r/2 | Eb5/2! r/2 Eb5/2! r/2 C5/4! Ab4/4 | Ab5/3! Eb5/3! C5/2! Eb5/6! r/2 | B4/2! D5/2 F5/2! Ab5/2 G5/2! F5/2 D5/2! B4/2 | G5/2! G5/2 B5/2! B5/2 r/8",
    "Dejen de escuchar a esa máquina": "G5/6! F5/1 Eb5/1 C5/4! Eb5/4 | Ab5/6! G5/1 F5/1 C6/8! | Bb5/6! Ab5/1 F5/1 D5/4! F5/4 | G5/4! Bb5/4 Eb6/8! | C6/6! Bb5/1 Ab5/1 Eb5/4! Ab5/4 | F5/3! Ab5/3! C6/2! F6/4! C6/4 | D6/3! B5/3! G5/2! F5/2! G5/2 B5/2! D6/2 | C6/4! G5/4 Eb5/2! C5/2! r/4",
    "Permanecer oculto": "G4/6!^ F4/1^ Eb4/1 C4/8 | Ab4/6!^ G4/1^ F4/1 C4/4 r/4 | B3/4! D4/4 F4/4! G4/4 | C4/8! r/8",
})
AL_OIDO = partitura({   # el violonchelo contesta por debajo
    "Ven": "C4/8!^ G3/8 | E4/8!^ C4/8 | F4/8!^ C4/8 | D4/8!^ Bb3/8 | G4/8!^ Eb4/8 | C4/6!^ Bb3/2 Ab3/8 | D4/8!^ B3/8 | C4/4! G3/4 C4/4! r/4", "El beso": "r/16 | r/12 C4/2!^ D4/2 | Eb4/8!^ C4/8 | F4/4! D4/4 Bb3/8 | r/16 | r/12 G3/2!^ Bb3/2 | C4/8!^ F4/8 | G4/6! F4/2 D4/4 r/4",
    "Quédate para siempre": "r/8 C4/4!^ G3/4 | r/16 | r/8 Bb3/4!^ F3/4 | r/16 | r/8 Ab3/4!^ Eb4/4 | C4/8!^ Eb4/8 | D4/4! F4/4 G4/4! D4/4 | B3/4! D4/4 r/8",
    "Dejen de escuchar a esa máquina": "C4/6! D4/1 Eb4/1 G4/4! C5/4 | F4/6! G4/1 Ab4/1 C5/8! | D4/6! Eb4/1 F4/1 Bb4/4! F4/4 | Eb4/4! G4/4 Bb4/8! | Ab4/6! Bb4/1 C5/1 Eb5/4! C5/4 | F4/3! C5/3! Ab4/2! F4/4! Ab4/4 | G4/3! B4/3! D5/2! F5/2! D5/2 B4/2! G4/2 | C5/4! G4/4 C4/2! C4/2! r/4"})
CORO = partitura({"Todos tenemos un lado oscuro": "C3/6! D3/1 Eb3/1 G3/4! Eb3/4 | Db3/6! Eb3/1 F3/1 Ab3/8! | G3/6! Ab3/1 Bb3/1 C4/4! G3/4 | Ab3/6! Bb3/1 C4/1 Db4/8! | C4/6! Db4/1 Eb4/1 F4/4! C4/4 | Eb4/6! D4/1 C4/1 G3/8! | F3/3! Ab3/3! D4/2! F4/4! D4/4 | B3/3! D4/3! F4/2! G4/4! r/4",
                  "Dejen de escuchar a esa máquina": "G4/8! C4/8! | Ab4/8! F4/8! | F4/8! D4/8! | G4/8! Eb4/8! | Eb4/8! C4/8! | C4/8! F4/8! | D4/8! G4/8! | G4/4! Eb4/4 C4/4! r/4", "Quédate para siempre": "r/16 | r/8 G3/8!^ | r/16 | r/8 F3/8!^ | r/16 | r/8 Eb3/8!^ | G3/8!^ B3/8 | D4/4! F4/4 r/8"})
GRAVES = partitura({   # Combate: cuernos y golpes
    "Buenas noches, caballero": "C3/2! r/14 | r/8 F3/2! r/6 | G3/2! r/14 | r/8 C3/2! r/6", "Una propuesta": "r/12 C3/2! r/2 | r/12 F3/2! r/2 | r/12 Bb2/2! r/2 | Eb3/2! r/6 Eb3/2! r/6 | r/12 Ab3/2! r/2 | D3/2! r/6 F3/2! r/6 | G3/2! r/6 G3/2! r/6 | C3/2! r/6 C3/2! r/6", "Ven": "C3/3! r/3 C3/2! r/8 | C3/3! r/3 E3/2! r/8 | F3/3! r/3 F3/2! r/8 | Bb2/3! r/3 D3/2! r/8 | Eb3/3! r/3 Eb3/2! r/8 | Ab3/3! r/3 Eb3/2! r/8 | D3/3! F3/3! r/2 G3/3! B3/3! r/2 | C3/3! G3/3! C3/2! r/8",
    "El beso": "r/16 | r/12 C3/2! r/2 | r/16 | Bb2/2! r/6 F3/2! r/6 | r/16 | r/12 E3/2! r/2 | F3/2! r/6 C3/2! r/6 | G3/2! r/6 G3/2! r/6", "Todos tenemos un lado oscuro": "C3/2! C3/1 C3/1 r/2 C3/2 G3/2! C3/2 Eb3/2! C3/2 | Db3/2! Db3/1 Db3/1 r/2 Db3/2 Ab3/4! F3/4! | C3/2! C3/1 C3/1 r/2 C3/2 G3/2! C3/2 Eb3/2! G3/2 | Db3/3! Ab3/3! F3/2! Db3/4! r/4 | F3/2! F3/1 F3/1 r/2 F3/2 C4/2! F3/2 Ab3/2! F3/2 | C3/3! G3/3! Eb3/2! C3/3! G3/3! C3/2! | D3/2! F3/2 Ab3/2! D4/2 Ab3/2! F3/2 D3/4! | G3/3! B3/3! D4/2! F4/4! r/4",
    "Quédate para siempre": "C3/2! r/14 | r/8 C3/2! r/6 | Bb2/2! r/14 | r/8 Bb2/2! r/6 | Ab2/2! r/6 Ab2/2! r/6 | Ab2/2! r/6 Eb3/2! r/6 | G3/2! G3/2 r/4 G3/2! G3/2 r/4 | B3/2! B3/2 D4/2! D4/2 r/8", "Dejen de escuchar a esa máquina": "C3/2! G3/2 C3/2! Eb3/2 G3/4! C3/4! | F3/2! C4/2 F3/2! Ab3/2 C4/4! F3/4! | Bb2/2! F3/2 Bb2/2! D3/2 F3/4! Bb3/4! | Eb3/2! Bb3/2 Eb3/2! G3/2 Bb3/4! Eb3/4! | Ab2/3! Eb3/3! Ab3/2! C4/4! Ab3/4! | F3/3! C4/3! Ab3/2! F3/4! C3/4! | G3/3! D4/3! B3/2! G3/2! B3/2 D4/2! F4/2 | C3/4! G3/4! C3/2! C3/2! r/4", "Permanecer oculto": "C3/2! r/14 | F3/2! r/14 | G3/2! r/6 G3/2! r/6 | C3/2! r/14"})

BAJO = {
    "Buenas noches, caballero": "R-----..R.....v. R-----..R.....t. R-----..R.....v. R-----..R...l...", "Una propuesta": "R..v..R.R..v..t. R..v..R.R..v..t. R..v..R.R..v..t. R..v..R.V..t..r. R..v..R.R..v..t. R...T...V...T... R...T...V...S... R..v..R.R...l...", "Ven": "R.rv..R.V.rv..t. R.rv..R.V.rv..t. R.rv..R.V.rv..t. R.rv..R.V.rv..t. R.rv..R.V.rv..t. R.rv..R.V.rv..t. R..T..V.R..T..S. R.v.R...R.......",
    "El beso": "R-------....V--- R-------....V--- R-------....V--- R---....R---.... R-------....V--- R-------....T--- R---....V---.... R---V---R.......", "Todos tenemos un lado oscuro": "R.rr..r.R.r.T.r. R.rr..r.R.r.V.v. R.rr..r.R.r.T.v. R..R..V.R.rr.... R.rr..r.R.r.T.r. R..R..V.R..R..V. R.t.V.t.R.t.V.t. R..T..V.S.......",
    "Quédate para siempre": "R..v..o.v..t..r. R..v..o.v..t..r. R..v..o.v..t..r. R..v..o.v..t..r. R..v..o.v..t..r. R..v..o.v..t..v. RrvvooVvRrttvvss R.r.V.v.........", "Dejen de escuchar a esa máquina": "RrvvR.r.VvooV.t. RrvvR.r.VvooV.t. RrvvR.r.VvooV.t. RrvvR.r.VvooV.t. R..V..O.V..T..R. R..V..O.V..T..R. RrttV.v.RrttV.v. R.v.R.v.R.r.....", "Permanecer oculto": "R-----..R.....v. R-----..R.....t. R---T---V---S--- R-------........",
}
RITMO = bateria({
    "ritual": {"Buenas noches, caballero": "X..x..X.X...x... X..x..X.X...x.x. X..x..X.X...x... X..x..X.X.x.x.x.", "Una propuesta": "X..x..X.X..x..x. X..x..X.X...x.x. X..x..X.X..x..x. X...x.X...x.X... X..x..X.X..x..x. X...X...X...X... X..x..X.X..x..X. X.x.X...X.......", "Ven": "X.xx..X.X.xx..x. X..x..X.X.x.x.x. X.xx..X.X.xx..x. X..xX..xX...X... X.xx..X.X.xx..x. X..x..X.X.x.x.x. X..X..X.X..X..X. X.x.X...X.......",
               "El beso": "X............... ......x.X....... X............... ....x...X...x... X............... ......x.X....... X...x...X...x... X.x.x.x.X.......", "Quédate para siempre": "X..x..x.x..x..x. X..x..x.x.x.x.x. X..x..x.x..x..x. X..x..x.x.x.xxx. X..x..X.x..x..X. X..x..X.x.X.x.X. XxxxXxxxXxxxXxxx X.X.X.X.........", "Permanecer oculto": "X..x..X.X...x... X..x..X......... X...x...X...x... X..............."},
    "taiko": {"Ven": "1000 1000 1000 1000 1000 1000 1010 1010", "Todos tenemos un lado oscuro": "X..X..X.X...X... X..X..X.....X.X. X..X..X.X...X... X.....X.X.X..... X..X..X.X...X... X..X..X.X..X..X. X.X.X.X.X.X.X.X. X..X..X.X.......", "Quédate para siempre": ". . . . 1000 1000 1111 h100", "Dejen de escuchar a esa máquina": "X...X.X.X...X... X...X.X.X.X.X... X...X.X.X...X... X...X.X.X.XXX.X. X..X..X.X..X..X. X..X..X.X..X..X. X.X.X.X.X.X.X.X. X...X...X.X.....", "Una propuesta": "1000 . 1000 . 1000 . 1000 .", "El beso": "1000 . . . 1000 . . 1010"},
    "taikos": {"Todos tenemos un lado oscuro": "....x..X....x.X. ....X.....XX.... ....x..X....x.X. ...X..X.....XXXX ....x..X....x.X. ...X..X....X..X. .x.X.x.X.x.X.x.X ....X.......XXXX", "Dejen de escuchar a esa máquina": "..x...x...X...xx ....X..x....X.XX ..x...x...X...xx ....X..xX..x..XX ..X..X....X..X.. ..X..X....X..XXX .X.X.X.X.X.X.X.X ....X......XXXXX", "Ven": ". ............x.xx . ............X.XX . ............x.xx . ........xxxxXXXX"},
    "huesos": {"Buenas noches, caballero": ". ....X.X......... . ....X.X.........", "Una propuesta": "X..X..X...X.X... X..X..X...X.X... X..X..X...X.X... X..X..X...X.X... X..X..X...X.X... X...X...X...X... X..X..X...X.X... X..X..X.........", "Ven": "X..X..X...X.X... ....X.X...X..X.. X..X..X...X.X... ....X.X...X..X.. X..X..X...X.X... ....X.X...X..X.. X..X..X.X..X..X. .", "Quédate para siempre": "....X.X......... ....X.X...X..X.. ....X.X......... ....X.X...X..X.. X..X..X...X.X... X..X..X...X.X... X.X.X.X.X.X.X.X. .", "Dejen de escuchar a esa máquina": "X..X..X...X.X... ....X.X...X..X.. X..X..X...X.X... ....X.X...X..X.. . . x.x.x.x.x.x.x.x. ."},
    "sonajero": {"Una propuesta": "x.xxx.xxx.xxx.xx . x.xxx.xxx.xxx.xx . x.xxx.xxx.xxx.xx . x.x.x.x.x.x.x.x. .", "Ven": "xxxxxxxxxxxxxxxx . xxxxxxxxxxxxxxxx . xxxxxxxxxxxxxxxx . . .", "Quédate para siempre": ". x.xxx.xxx.xxx.xx . x.xxx.xxx.xxx.xx . xxxxxxxxxxxxxxxx . .", "Dejen de escuchar a esa máquina": "xxxxxxxxxxxxxxxx . xxxxxxxxxxxxxxxx . x.xxx.xxx.xxx.xx . . .", "El beso": "x.......x....... . x.......x....... . x...x...x...x... . x...x...x...x... ."},
    "palmas": {"Ven": "....X.......X... . ....X.......X... . ....X.......X... . . ....X...........", "Todos tenemos un lado oscuro": "....X.......X... . ....X.......X... . ....X.......X... . . .", "Dejen de escuchar a esa máquina": "....X.......X... ....X.......X... ....X.......X... ....X.......X.X. ....X.......X... ....X.......X... . ."},
    "parches": {"Todos tenemos un lado oscuro": "x.xxx.xxx.xxx.xx . x.xxx.xxx.xxx.xx ........xxxxxxxx xxxxXxxxxxxxXxxx . x.X.x.X.x.X.x.X. .", "Dejen de escuchar a esa máquina": ". xxxxXxxxxxxxXxxx . xxxxXxxxxxxxXxxx . xxxxXxxxxxxxXxxx . .", "Una propuesta": ". ..........x.xx.. . ............xxxx . . . .", "Quédate para siempre": ". . . . ..x...x...x...x. ..x...x...x...x. xxxxxxxxxxxxxxxx xxxxxxxx........"},
    "platos": {"Todos tenemos un lado oscuro": "1000 0010 1000 0010 1000 1000 . .", "Dejen de escuchar a esa máquina": "1000 0010 1000 0010 1000 1000 1010 ."}, "latido": {"El beso": "X..x............ X..x............ X..x............ X..x....X..x.... X..x............ X..x............ X..x....X..x.... X..x....X..x....", "Buenas noches, caballero": "X..x............ . X..x............ .", "Permanecer oculto": "X..x............ X..x............ X..x............ x..o............"},
    "gritos": {"Todos tenemos un lado oscuro": ". ............X.X. . ............X.X. . . ........X.X.X.X. ....X...X.......", "Dejen de escuchar a esa máquina": "............X... ............X.X. ............X... ............X.X. . . ....X...X...X... ."},
})

FICHA = jefe(
    nombre="Circulatorio_EpsteinBarr", titulo="Una propuesta para ti", idea="un infiltrado de voz suave que canta un bolero al oído, y su lado oscuro: la misma melodía puesta de cabeza", bpm=112, tonica=0, escala=ESCALA, forma=FORMA, tema=TEMA,
    protagonistas=(
        voz("violonchelo", "chelo", tema("Buenas noches, caballero", "Una propuesta", "Permanecer oculto"), tema=True), voz("flauta de hueso", "hueso", tema("Ven"), tema=True), voz("coro que invita", "coro ritual", tema("El beso"), tema=True, vel=0.88, puerta=0.97), voz("hilo", "hilo de fibrina", tema("Quédate para siempre"), tema=True, vel=0.88),
        voz("chirimía", "chirimia", tema("Todos tenemos un lado oscuro", "Dejen de escuchar a esa máquina"), tema=True), voz("al oído", "chelo", escrito(AL_OIDO)), voz("coro oscuro", "coro que gruñe", escrito(CORO), vel=0.92, puerta=0.95),
        bajo("guembri", "guembri", BAJO, 33, ESCALA, vel=0.9), bajo("sub", "sub", {k: BAJO[k] for k in ("Ven", "El beso", "Todos tenemos un lado oscuro", "Dejen de escuchar a esa máquina", "Quédate para siempre")}, 33, ESCALA),
    ),
    secundarios=(
        acordes("fuelle", "armonio de fuelle", {"Buenas noches, caballero": figura("*---------------", v=0.5), "Una propuesta": figura("....*...*...*...", "..*.*.*.*.*.*.*.", "*-------*-------", v=0.55), "Ven": figura("*-----*-*-------", "....*...*...*...", v=0.58), "Quédate para siempre": figura("*---------------", v=0.46), "Permanecer oculto": figura("*-------........", v=0.45), "Dejen de escuchar a esa máquina": figura("*--*--*-*--*--*-", "*-----*-*---*---", v=0.66)}, entre=(52, 70), abre=0.45),
        acordes("coro", "coro ritual", {"El beso": None, "Todos tenemos un lado oscuro": figura("*-------*-------", v=0.62), "Dejen de escuchar a esa máquina": None, "Ven": figura("................", "*-------........", v=0.5)}, entre=(48, 67), vel=0.58, abre=0.5),
        acordes("hilos", "hilo de fibrina", {"Una propuesta": figura("0.1.2...........", "........2.1.0...", v=0.55), "Ven": figura("0.1.2.1.0.1.2.1.", "................", v=0.56), "El beso": figura("0..1..2..1..0...", "..0..1..2..1....", v=0.52), "Todos tenemos un lado oscuro": figura("0120120120120120", "................", v=0.6), "Dejen de escuchar a esa máquina": figura("................", "2102102102102102", v=0.6), "Buenas noches, caballero": figura("................", "0.1.2.1.........", v=0.5)}, entre=(64, 82), abre=0.5),
        voz("campana", "campana de bronce", escrito(partitura({"Buenas noches, caballero": "C4/16! | r/16 | G4/16! | r/16", "El beso": "G4/16! | r/16 | C5/16! | r/16 | G4/16! | r/16 | C5/16! | r/16", "Todos tenemos un lado oscuro": "C4/16! | r/16 | C4/16! | r/16 | C4/16! | r/16 | D4/16! | r/16", "Permanecer oculto": "C4/16! | r/16 | G4/16! | C4/16!"})), vel=0.8),
        voz("cuernos graves", "cuerno", escrito(GRAVES), suelta=0.8),
    ),
    percusion=RITMO, motivo=Motivo((0, 6, 7, 8, 12), (6, 1, 1, 4, 4), "5! 4 3 R 3"),
    ambiente=(
        capa_de_fondo("el cementerio de noche", "noche", lambda c: ic.cementerio(c.p.n, 37, 8), 0.6),
        pasan("susurros", "lejos", {
            "Buenas noches, caballero": "0.8 murmullo .7 .5 | 2.8 beso .8 -.4", "Una propuesta": "1.12 beso .7 .5 | 3.8 murmullo .6 -.5 | 5.12 beso .7 -.5 | 7.8 murmullo .6 .5", "Ven": "1.12 beso .7 .6 | 3.12 beso .7 -.6 | 5.12 beso .7 .4", "El beso": "0.12 beso .9 .3 | 2.12 beso .9 -.3 | 3.8 murmullo .7 .5 | 4.12 beso .9 .5 | 6.12 beso .9 -.5",
            "Todos tenemos un lado oscuro": "0.0 tierra .8 -.5 | 2.0 tierra .8 .5 | 4.0 rugido .5 0", "Quédate para siempre": "0.8 murmullo .7 -.6 | 2.8 murmullo .7 .6 | 4.8 murmullo .8 -.4 | 5.12 beso .8 .4 | 6.0 latido .9 0", "Dejen de escuchar a esa máquina": "0.0 tierra .8 .5 | 4.0 tierra .8 -.5", "Permanecer oculto": "0.12 beso .8 .4 | 1.8 murmullo .7 -.4 | 3.8 beso .9 0"}),
        *bateria({"huesos:claves lejanas": {"Buenas noches, caballero": "x..x..x...x.x... . x..x..x...x.x... .", "Una propuesta": "9000 0009 9000 0099 9000 0009 9090 9000", "Ven": "x..x..x...x.x... 0909 x..x..x...x.x... 0909 x..x..x...x.x... 0909 aaaa 9900", "El beso": "x..x..x......... ..........x.x... x..x..x......... ..........x.x... x..x..x......... ..........x.x... x..x..x...x.x... 9900", "Todos tenemos un lado oscuro": "a5a5 b0b0 a5a5 bbbb a5a5 b5b5 aaaa 9900",
                                              "Quédate para siempre": "x..x..x...x.x... x..x..x...x.x... x..x..x...x.x... x..x..x...x.x... x.xx..x.x.x.x.x. x.xx..x.x.x.x.x. 7777 9900", "Dejen de escuchar a esa máquina": "7a7a b5b5 7a7a b5b5 bcbc bcbc 7777 9900", "Permanecer oculto": "x..x..x...x.x... . 9090 9000"}}),
    ),
    climax=llegadas({
        "Buenas noches, caballero": "- > hondo:24 .35 + beso .4", "Una propuesta": "fuelle 12 .35 > hondo:24 .4", "Ven": "- > hondo:24 .42 + taiko:31 .4", "El beso": "- > hondo:27 .36 + beso .7 + campana:67 .3", "Todos tenemos un lado oscuro": "rugido 14 .45 > hondo:24 .56 + taiko:31 .6 + campana:48 .45 > taikos x..x..x..x..xxxx .4",
        "Quédate para siempre": "- > hondo:24 .4", "Dejen de escuchar a esa máquina": "metal 14 .4 6 > hondo:24 .56 + taiko:31 .7 + platos .45", "Permanecer oculto": "- > hondo:24 .42 + campana:48 .4"}),
    mesa_="""
        M violonchelo 0 chelo tema eco=-18
        M flauta_de_hueso 0 flauta tema eco=-15
        M coro_que_invita 0 coro tema hueco=150-8500 eq=2600/3/.8 ancho=1.1 sala=-8 eco=-18
        M hilo 0 fibrina tema eco=-16
        M chirimía 0 chirimía tema hueco=260-11000
        M al_oído -4 chelo pan=-.35 cede=3
        M coro_oscuro -3.5 coro hueco=90-7500 eq=550/1.5/.8,2400/3/.8 ancho=1.1 cede=2
        B guembri 0 guembri
        B sub -4 sub
        R fuelle -5.5 pad hueco=170-5500 ancho=1.3
        R coro -6 coro
        R hilos -6.5 arpegio hueco=350-11500 eco=-16
        R campana -5 campana
        C cuernos_graves -.5 cuerno hueco=80-6000 cede=3
        C llegadas 0 llegadas
        P palmas -2.5 madera hueco=600-11500 sala=-12
        A noche -10 textura hueco=150-8000
        A lejos -2.5 lejos sala=-6
        A claves_lejanas -8 golpes_lejanos hueco=500-10500
    """,
    espacio=Espacio(salas={A: (3.4, 5000), R: (2.4, 5500), M: (2.0, 6500), B: (0.4, 1500), P: (1.0, 7000), C: (1.8, 5500)}, resonancias=((196, 0.3, 1), (392, 0.25, 1)), eco=4, bombeo=0.11),
    cortes={("Una propuesta", 7): "##############..", ("Ven", 7): "############....", ("Todos tenemos un lado oscuro", 7): "############....", ("Dejen de escuchar a esa máquina", 7): "############...."},
)
