"""
EL ATEROMA, EL SEDENTARIO (jefe de las Arterias): CINCO MINUTITOS MÁS (88 BPM con swing, Fa# menor). 48 compases, 2 min 11 s.

Una placa de grasa que solo quiere que la dejen dormir, aunque tape toda la arteria. Todo pesa y llega tarde: el bajo se arrastra, la tarola
cae cuando puede y su voz es una masa que resbala de nota en nota y termina la frase antes de tiempo porque le dio sueño. Le cantan una
nana, ronca… y se rompe. Lo que sale es un coágulo muy despierto: la misma melodía, ahora con cuernos y herreros. «Nadie me mueve.»
"""
import instrumentos_circulatorio as ic
from forma_mundos import Motivo, Seccion, escrito, tema
from mesa_mundos import Espacio
from compositor_v7 import A, B, C, M, P, R
from taller import figura
from taller_jefes import acordes, bajo, bateria, capa_de_fondo, jefe, linea, llegadas, partitura, pasan, voz

ESCALA = {6, 8, 9, 11, 1, 2, 4, 0, 5, 7}
FORMA = (
    Seccion("Cinco minutitos más", "Intro", 4, "F#m F#m D C#", fuerza=(0.84, 0.94)),
    Seccion("El sedentario", "A", 8, "F#m F#m A B F#m F#m D C#", fuerza=(0.93, 0.97)),
    Seccion("Otra rebanada", "A", 8, "F#m B F#m E D A G#dim C#", fuerza=(0.94, 0.98)),
    Seccion("Se queda dormido", "B", 8, "A E F#m D Bm A D C#", fuerza=(0.86, 0.90), pausa=(7, 8, 16)),
    Seccion("¡Se rompió!", "Clímax", 8, "F#m G F#m E D A G#dim C#", fuerza=(1.0,)),
    Seccion("Nadie me mueve", "Clímax", 8, "F#m F#m A B D E D,C# F#m", fuerza=(1.0,)),
    Seccion("Vuelve a pasar la sangre", "Resolución", 4, "F#m D C# F#", fuerza=(0.92, 0.84)),
)

TEMA = partitura({
    "Cinco minutitos más": "r/16 | r/8 C#5/4!^ A4/2^ F#4/2 | r/16 | r/4 C#4/2! C#4/2 F4/2! G#4/2 C#5/4",
    "El sedentario": "F#4/6!^ A4/2^ C#5/6!^ C5/2 | B4/3! A4/1^ F#4/7! r/5 | A4/6!^ C#5/2^ E5/6!^ D5/2 | D#5/3! C#5/1^ B4/6! r/6 | F#4/5!^ A4/3^ C#5/3!^ E5/2^ F#5/3 | E5/3! C#5/1^ A4/4!^ F#4/5 r/3 | D5/4!^ F#5/4^ A5/3!^ F#5/3^ D5/2 | F5/3!^ G#4/3^ C#5/3! r/7",
    "Otra rebanada": "C#5/2! r/1 C#5/1 E5/2! C#5/2 r/2 A4/2! F#4/4 | B4/2! r/1 D#5/1 F#5/2! D#5/2 r/2 B4/2! F#4/4 | E5/2! C#5/2 r/2 A4/2! C#5/3! B4/1 A4/4 | G#4/2! B4/2 r/2 E5/2! D5/3! C#5/1 B4/4 | F#5/3! D5/3! A4/2! D5/4! F#5/4 | E5/3! C#5/3! A4/2! C#5/4! E5/4 | D5/2! B4/2 G#4/2! B4/2 D5/2! F5/2 D5/4 | C#5/3! F5/3! G#5/6! r/4",
    "Se queda dormido": "E5/6!^ C#5/2^ E5/8 | D5/6!^ B4/2^ G#4/8 | C#5/6!^ A4/2^ F#4/4 A4/4 | F#4/4!^ A4/4^ D5/6! r/2 | D5/6!^ C#5/2^ B4/4 F#4/4 | C#5/6!^ B4/2^ A4/7! r/1 | r/4 F#4/4!^ A4/4^ D5/4 | C#5/3! r/13",
    "¡Se rompió!": "F#5/2! F#5/1 F#5/1 A5/2! F#5/2 C#6/4! A5/4 | G5/2! G5/1 G5/1 B5/2! G5/2 D6/4! B5/4 | C#6/3! A5/3! F#5/2! A5/2! C#6/2 F#6/4! | E6/3! B5/3! G#5/2! B5/4! E5/4 | D6/2! A5/2 F#5/2! A5/2 D6/2! F#6/2 D6/4 | C#6/2! A5/2 E5/2! A5/2 C#6/2! E6/2 C#6/4"
                   " | B5/1! D6/1 F6/1 D6/1 B5/1! G#5/1 B5/1 D6/1 F6/2! D6/2 B5/2! G#5/2 | C#6/3! F6/3! G#5/2! C#6/4! r/4",
    "Nadie me mueve": "F#4/4! A4/4 C#5/6!^ C5/2 | B4/3! A4/3! F#4/6! r/4 | A4/4! C#5/4 E5/6!^ D5/2 | D#5/3! C#5/3! B4/6! r/4 | F#5/4! D5/2 E5/2 D5/4! A4/4 | E5/4! D5/2 B4/2 G#4/4! B4/4 | D5/2! F#5/2 A4/2! D5/2 C#5/2! F5/2 G#4/2! C#5/2 | F#4/2! F#4/2 F#4/2! A4/2 F#4/4! r/4",
    "Vuelve a pasar la sangre": "C#5/6!^ A4/2^ F#4/8 | D5/6!^ A4/2^ F#4/8 | F4/4! G#4/4 C#5/8 | F#4/4! A#4/4 C#5/6 r/2",
})
SE_QUEJA = partitura({   # le contesta, medio dormido
    "El sedentario": "r/16 | r/11 F#4/2!^ C#4/3 | r/16 | r/10 B4/2!^ F#4/4 | r/16 | r/13 C#5/1! B4/1 A4/1 | r/16 | r/9 C#5/1! B4/1 G#4/1 F4/1 C#4/3!", "Otra rebanada": "F#4/8!^ C#4/8 | F#4/8!^ B3/8 | A4/8!^ F#4/8 | G#4/8!^ E4/8 | A4/8! F#4/8 | A4/8! E4/8 | B4/8! G#4/8 | G#4/6! C#5/6! r/4",
    "¡Se rompió!": "A4/4! C#5/4 F#4/8! | B4/4! D5/4 G4/8! | A4/4! C#5/4 F#4/4! A4/4 | G#4/4! B4/4 E4/8! | F#4/4! A4/4 D5/8! | E4/4! A4/4 C#5/8! | D5/4! B4/4 G#4/4! B4/4 | C#5/6! G#4/6! r/4",
    "Nadie me mueve": "C#5/4! F#5/4 A5/6! G#5/2 | F#5/3! C#5/3! A4/6! r/4 | C#5/4! E5/4 A5/6! G#5/2 | F#5/3! D#5/3! F#5/6! r/4 | A5/4! F#5/4 D5/4! F#5/4 | G#5/4! E5/4 B4/4! E5/4 | F#5/4! D5/4 F5/4! C#5/4 | A4/2! C#5/2 F#5/2! C#5/2 A5/4! r/4", "Se queda dormido": "r/16 | r/8 E4/8!^ | r/16 | r/8 F#4/8!^ | r/16 | r/8 E4/8!^ | A4/8!^ F#4/8 | r/16"})
CUERNOS = partitura({   # Combate
    "Cinco minutitos más": "F#2/3! r/13 | r/8 F#2/3! r/5 | D3/3! r/13 | C#3/2! r/2 C#3/2! r/2 F3/2! r/2 G#3/2! r/2", "El sedentario": "F#2/3! r/7 F#2/2! r/4 | r/4 C#3/2! r/2 F#3/2! E3/2 C#3/4 | A2/3! r/7 A2/2! r/4 | r/4 F#3/2! r/2 B2/2! D#3/2 F#3/4 | F#2/3! r/7 F#2/2! A2/2 r/2 | C#3/2! r/2 A2/2! r/2 F#2/4! r/4 | D3/3! r/3 D3/2! r/2 A2/2! D3/4 | C#3/3! G#2/3! C#3/2! F3/4! r/4",
    "Otra rebanada": "F#2/2! r/2 F#2/1! F#2/1 r/2 A2/2! r/2 C#3/4! | B2/2! r/2 B2/1! B2/1 r/2 D#3/2! r/2 F#3/4! | F#2/2! r/1 F#2/3! A2/2! r/2 C#3/2! E3/4 | E3/2! r/1 E3/3! B2/2! r/2 G#2/2! B2/4 | D3/3! D3/3! A2/2! D3/4! F#3/4 | A2/3! A2/3! E3/2! A2/4! C#3/4 | G#2/2! B2/2 D3/2! B2/2 G#2/2! B2/2 D3/4! | C#3/3! F3/3! G#3/6! r/4",
    "Se queda dormido": "A2/4! r/12 | r/16 | F#2/4! r/12 | r/16 | B2/4! r/12 | A2/4! r/12 | D3/4! r/12 | C#3/3! r/13", "¡Se rompió!": "F#2/1! F#2/1 r/1 F#2/1! r/1 F#2/1 A2/2! F#2/1! F#2/1 r/2 C#3/4! | G2/1! G2/1 r/1 G2/1! r/1 G2/1 B2/2! G2/1! G2/1 r/2 D3/4! | F#2/1! F#2/1 r/1 F#2/1! r/1 F#2/1 A2/2! C#3/2! A2/2 F#3/4! | E3/2! B2/2 E3/2! G#2/2 E2/4! B2/4 | D3/2! D3/1 D3/1 A2/2! D3/2 F#3/2! D3/2 A2/4! | A2/2! A2/1 A2/1 E3/2! A2/2 C#3/2! A2/2 E3/4! | G#2/2! G#2/1 G#2/1 B2/2! B2/2 D3/2! D3/2 F3/4! | C#3/3! G#2/3! F3/2! C#3/4! r/4",
    "Nadie me mueve": "F#2/4! F#2/2 A2/2 C#3/4! F#2/4 | F#3/3! C#3/3! F#2/6! r/4 | A2/4! A2/2 C#3/2 E3/4! A2/4 | B2/3! F#3/3! B2/6! r/4 | D3/4! D3/2 F#3/2 A3/4! D3/4 | E3/4! E3/2 G#3/2 B3/4! E3/4 | D3/4! A2/4! C#3/4! G#2/4! | F#2/2! F#2/2 C#3/2! A2/2 F#2/4! r/4", "Vuelve a pasar la sangre": "F#2/3! r/13 | D3/3! r/13 | C#3/3! r/5 C#3/3! r/5 | F#2/4! r/12"})

BAJO = {
    "Cinco minutitos más": "R............... ........V...T... R............... R...T...V...l...", "El sedentario": "R--...r.R..v..t. R--...r.V...T..r R--...r.R..v..t. R--..r..V..t.r.. R--...r.R.v.o.v. R--.T..tV...S... R--...v.R...t.v. R--.V...R...l...", "Otra rebanada": "R..r..R.r.v.R... R..r..R.r.v.R... R..rr.R...v.s.v. R..rr.R...v.s.v. R..R..V.R...t.v. R..R..V.R...t.v. R.t.v.t.R.t.v... R..V..O...v.r...",
    "Se queda dormido": "R-------V------- R-------V------- R-------V---T--- R-------V------- R-------V---T--- R-------V------- R-------V------- R---............", "¡Se rompió!": "RR.rR.rrV...R.v. RR.rR.rrV...R.v. RR.rR.rrV.v.O... R.vvR.vvR.t.V... R.rrV.v.R.rrV.t. R.rrV.v.R.rrV.t. R.rrT.ttV.vvS... R..V..O.V.......", "Nadie me mueve": "R---R.r.V---R.r. R..R..V.R--..... R---R.r.V---R.r. R..R..V.R--..... R---R.v.R.r.V.t. R---R.v.R.r.V.t. R.v.R.v.R.v.R.v. R.r.R.t.R.......",
    "Vuelve a pasar la sangre": "R-------....V... R-------....T... R---T---V---S--- R-------........",
}
RITMO = bateria({
    "taiko": {"Cinco minutitos más": "X............... . X............... X.......X...x.x.", "El sedentario": "X......xX....... X......x...x.... X......xX....... X....x..x....... X......xX...x... X..x.......x.... X.....x.X....... X.....x.X.......", "Otra rebanada": "X..x..x...x..... X..x..x...x..x.. X..xx.....x..... X..xx.....x..x.. X.....x.X...x... X.....x.X..x.... X...x...X...x... X..X..X.........", "Se queda dormido": "X............... X............... X............... X............... X.......x....... X............... X............... X...............",
              "¡Se rompió!": "XX.xX.xx..x.X.x. XX.xX.xx..x.X.x. XX.xX.xx..x.X..x X.x.X.xxX.x.X... X.xxx.x.X.xx..x. X.xxx.x.X.xx..x. X.xxX.xxX.xxX.xx X..X..X.X.......", "Nadie me mueve": "X...x...X...x.x. X..X..x.X....... X...x...X...x.xx X..X..x.X....... X...x.x.X.x.x... X...x.x.X.x.x.xx X.x.X.x.X.x.X.x. X.x.X.x.X.......", "Vuelve a pasar la sangre": "X............... X............... X.......X....... X..............."},
    "émbolos": {"El sedentario": "........X....... ........X.....x. ........X....... ........X...xx.x ........X....... ........X.....xx ........X....... ........xxxxXXXX", "Otra rebanada": "....X.......X... ....X.......X..x ....X.......X... ....X.......X.xx ....X.......X... ....X.......X..x ..x...X...x...X. ........xxxxXXXX"},
    "taikos": {"¡Se rompió!": "....X..x....X..x ....X..x....X.xx ....X..x....X..x ....X..x..X.X.XX ....X..x....X..x ....X..x....X.xx .x..X..x.x..X.xx ....X...X.XXXXXX", "Nadie me mueve": "........X......x ........X...X.XX ........X......x ........X...X.XX ....X.......X..x ....X.......X.xx ..X...X...X...X. ....X...X...XXXX"},
    "aros": {"El sedentario": "x...x...x...x..x . x...x...x...x..x . x..xx...x..xx... . x...x...x...x... .", "Otra rebanada": "x.xxx.xxx.xxx.xx . x.xxx.xxx.xxx.xx . x.x.x.x.x.x.x.x. x.x.x.x.x.x.x.x. . .", "¡Se rompió!": ". xxxxxxxxxxxxxxxx . xxxxxxxxxxxxxxxx . . xxxxxxxxxxxxxxxx .", "Cinco minutitos más": ". ....x.......x... . x...x...x...x..."},
    "vapor": {"El sedentario": ". ....x.....x....x . ....x.....x....x . ....x.....x....x . .", "¡Se rompió!": "..x...x...x...x. . ..x...x...x...x. . ..x...x...x...x. ..x...x...x...x. . .", "Nadie me mueve": "X.......X....... . X.......X....... . X...X...X...X... X...X...X...X... X.x.X.x.X.x.X.x. ."},
    "sonajero": {"Otra rebanada": ". xxxxxxxxxxxxxxxx . xxxxxxxxxxxxxxxx . . . .", "Nadie me mueve": "x.x.x.x.x.x.x.x. . x.x.x.x.x.x.x.x. . xxxxxxxxxxxxxxxx xxxxxxxxxxxxxxxx . .", "Se queda dormido": ". x.......x....... . x.......x....... . x.......x....... x...x...x...x... .", "Vuelve a pasar la sangre": "x...x...x...x... x...x...x...x... . ."},
    "parches": {"Otra rebanada": ". ..........x.xx.. . ............x.xx ..x..x....x..x.. ..x..x....x..x.. . .", "¡Se rompió!": "xxxxXxxxxxxxXxxx . xxxxXxxxxxxxXxxx . xxxxXxxxxxxxXxxx xxxxXxxxxxxxXxxx . .", "Nadie me mueve": ". ............x.xx . ............xxxx xxxxXxxxxxxxXxxx xxxxXxxxxxxxXxxx .x.X.x.X.x.X.x.X ."},
    "platos": {"¡Se rompió!": "1000 1000 1000 0010 1000 1000 1010 1010", "Nadie me mueve": "1000 0010 1000 0010 1000 1000 1010 0010", "Otra rebanada": "1000 . . . 1000 . . ."}, "pilón": {"Nadie me mueve": "1000 1000 1000 1000 1010 1010 1111 1010", "¡Se rompió!": "1000 1000 1000 1000 1000 1000 1010 1000", "El sedentario": "1000 . 1000 . 1000 . 1000 ."},
    "gritos": {"Nadie me mueve": ". ....X...X.X..... . ....X...X.X..... . . X...X...X...X... X.X.X.X.X.......", "¡Se rompió!": "............X... ............X... ............X... ............X.X. . . ....X.......X... ."},
    "plaquetas": {"¡Se rompió!": "x.x.x.x.x.x.x.x. xxxxxxxxxxxxxxxx x.x.x.x.x.x.x.x. xxxxxxxxxxxxxxxx . . xxxxxxxxxxxxxxxx xxxxxxxx........", "Otra rebanada": ". . . ..x...x...x.x.x. . . ..x...x...x.x.x. ."},
    "latido": {"Se queda dormido": "X..o............ X..o............ X..o............ X..o............ X..o............ X..o............ x..o............ x...............", "Vuelve a pasar la sangre": "X..o....X..o.... X..o....X..o.... X..o....X..o.... X..o............", "Cinco minutitos más": "X..o............ X..o............ X..o............ X..o....X..o...."},
})

FICHA = jefe(
    nombre="Circulatorio_Ateroma", titulo="Cinco minutitos más", idea="una placa que solo quiere dormir: todo pesa y llega tarde, hasta que se rompe y el coágulo toca lo mismo con cuernos", bpm=88, tonica=6, escala=ESCALA, swing=0.10, forma=FORMA, tema=TEMA,
    protagonistas=(
        linea("la grasa que canta", "trombo", tema("Cinco minutitos más", "El sedentario"), tema=True, abajo=240.0, arriba=2600.0, puerta=0.95), voz("cuerno", "cuerno", tema("Otra rebanada"), tema=True, suelta=0.8), voz("nana", "hueso", tema("Se queda dormido"), tema=True),
        voz("chirimía", "chirimia", tema("¡Se rompió!"), tema=True), voz("herreros", "herreros", tema("Nadie me mueve"), tema=True, vel=0.94), voz("violonchelo", "chelo", tema("Vuelve a pasar la sangre"), tema=True),
        linea("se queja", "trombo", escrito(SE_QUEJA), abajo=200.0, arriba=1900.0, puerta=0.93), voz("cuernos que doblan", "cuerno", tema("Nadie me mueve")),
        bajo("grasa", "trombo", BAJO, 33, ESCALA, abajo=95.0, arriba=850.0, dist=2.6, puerta=0.86), bajo("sub", "sub", {k: BAJO[k] for k in ("El sedentario", "Otra rebanada", "¡Se rompió!", "Nadie me mueve")}, 33, ESCALA),
    ),
    secundarios=(
        acordes("fuelle", "armonio de fuelle", {"Cinco minutitos más": figura("................", "*---------------", v=0.5), "El sedentario": figura("....*-......*-..", "......*-..*-....", "....*-......*-*.", "..*-......*-....", v=0.62), "Otra rebanada": figura("..*...*...*.*...", "..*..*....*..*..", "..*...*...*.*.*.", "*..*..*...*.....", v=0.64), "¡Se rompió!": figura("*.**..*.*.**..*.", "*.*.*.*.*.*.*.*.", v=0.64), "Nadie me mueve": figura("*---*---*---*-*-", "*--*--*-*-----..", v=0.68), "Vuelve a pasar la sangre": figura("*---------------", v=0.48)}, entre=(54, 71), abre=0.5),
        acordes("coro", "coro ritual", {"Se queda dormido": figura("*---------------", v=0.5), "¡Se rompió!": None, "Nadie me mueve": None, "El sedentario": figura("................", "*-------........", v=0.45), "Vuelve a pasar la sangre": figura("*---------------", v=0.45)}, entre=(49, 67), vel=0.58, abre=0.5),
        acordes("cuna", "arpa", {"Se queda dormido": figura("0..1..2..1..0...", "0..1..2.....1...", v=0.58), "Vuelve a pasar la sangre": figura("0.1.2.1.0.1.2.1.", v=0.56), "Otra rebanada": figura("................", "012.2.1.0.......", v=0.55)}, entre=(61, 80), abre=0.4),
        acordes("hilos", "hilo de fibrina", {"¡Se rompió!": figura("0120120120120120", "2102102102102102", v=0.6), "Nadie me mueve": figura("................", "0.1.2.1.0.1.2.1.", v=0.58), "El sedentario": figura("0---------------", "................", v=0.45)}, entre=(66, 85), abre=0.5),
        voz("ronca", "garganta", escrito(partitura({"Cinco minutitos más": "F#2/16!^ | F#2/16!^ | D3/16!^ | C#3/16!^", "Se queda dormido": "A2/16!^ | E3/16!^ | F#2/16!^ | D3/16!^ | B2/16!^ | A2/16!^ | D3/16!^ | C#3/3! r/13"})), vel=0.8), voz("cuernos graves", "cuerno", escrito(CUERNOS), suelta=0.8),
    ),
    percusion=RITMO, motivo=Motivo((0, 6, 8, 14), (6, 2, 6, 2), "R! 3 5! b5"),
    ambiente=(
        capa_de_fondo("la arteria medio tapada", "torrente", lambda c: ic.torrente(c.p.n, 43, 72, 3, 0.75), 0.5),
        pasan("duerme", "lejos", {
            "Cinco minutitos más": "0.0 bostezo 1 -.2 | 2.0 ronquido .8 .3 | 3.0 ronquido .8 -.3", "El sedentario": "1.8 ronquido .7 .4 | 3.8 bostezo .7 -.4 | 5.8 ronquido .7 -.4 | 7.8 bostezo .8 .3", "Otra rebanada": "0.12 nam .8 .4 | 2.12 nam .8 -.4 | 4.12 nam .8 .4 | 6.12 nam .8 -.4", "Se queda dormido": "0.8 ronquido .9 .3 | 1.8 ronquido .9 -.3 | 2.8 ronquido .9 .3 | 3.8 ronquido .9 -.3 | 4.8 ronquido .9 .3 | 5.8 ronquido .9 -.3 | 6.0 bostezo .7 0",
            "¡Se rompió!": "0.0 plaquetas .8 -.6 | 0.8 plaquetas .8 .6 | 2.0 plaquetas .8 .5 | 4.0 embolia .7 -.5 | 6.0 embolia .7 .5", "Nadie me mueve": "0.0 tierra .8 -.4 | 2.0 tierra .8 .4 | 4.0 tierra .8 -.4 | 6.0 tierra .8 .4", "Vuelve a pasar la sangre": "0.0 corriente .8 0 | 1.0 burbujas .6 .4 | 2.0 corriente .8 0 | 3.0 bostezo .6 0"}),
        *bateria({"latido:pulso lejano": {"Cinco minutitos más": "X..o............ X..o............ X..o............ X..o....X..o....", "El sedentario": "X..o....X..o.... X..o............ X..o....X..o.... X..o............ X..o....X..o.... X..o............ X..o....X..o.... X..o....X..o....", "Otra rebanada": "X..o..X..o..X..o X..o....X..o.... X..o..X..o..X..o X..o....X..o.... X..o..X..o..X..o X..o....X..o.... X..oX..oX..oX..o X..o....X..o....", "Se queda dormido": "X..o............ X..o............ X..o............ X..o............ X..o............ X..o............ x..o............ x...............",
                                             "¡Se rompió!": "X.o.X.o.X.o.X.o. X..oX..oX..oX..o X.o.X.o.X.o.X.o. X..oX..oX..oX..o X.o.X.o.X.o.X.o. X..oX..oX..oX..o XoXoXoXoXoXoXoXo X..o............", "Nadie me mueve": "X.......X....... X.......X.....o. X.......X....... X.......X.....o. X...X...X...X... X...X...X...X... X.o.X.o.X.o.X.o. X..o....X..o....", "Vuelve a pasar la sangre": "X..o....X..o.... X..o....X..o.... X..o....X..o.... X..o............"},
                   "plaquetas:sangre que pasa": {"Cinco minutitos más": ". ....x.......x... . ..x...x...x...x.", "El sedentario": "..x.......x..... ....x..x....x..x ..x.......x..... x..x..x..x..x... ..x.......x..... ....x..x....x..x ..x...x...x...x. .", "Otra rebanada": "x.x...x.x.x...x. ..x.x...x...x.x. x.x...x.x.x...x. .x..x..x.x..x..x x.x...x.x.x...x. ..x.x...x...x.x. xxxxxxxxxxxxxxxx .", "Nadie me mueve": "x..x..x.x..x..x. x.x.x.x.x.x.x.x. x..x..x.x..x..x. x.x.x.x.x.x.x.x. xxxxxxxxxxxxxxxx x.xxx.xxx.xxx.xx xxxxxxxxxxxxxxxx x.x.x...........", "Vuelve a pasar la sangre": "x.xxx.xxx.xxx.xx xxxxxxxxxxxxxxxx x.x.x.x.x.x.x.x. x...x..........."}}),
    ),
    climax=llegadas({
        "Cinco minutitos más": "- > hondo:30 .4", "El sedentario": "bostezo 14 .4 > hondo:30 .48 + pilon .35", "Otra rebanada": "- > hondo:30 .42 + nam .4", "Se queda dormido": "- > hondo:33 .4", "¡Se rompió!": "presion 6 .3 > hondo:30 .58 + grieta .8 + llamarada .4 + platos .4 > taikos X.X.XXXXXXXXXXXX .3", "Nadie me mueve": "metal 14 .42 5 > hondo:30 .6 + pilon .7 + yunque:54 .4 + platos .4", "Vuelve a pasar la sangre": "- > hondo:30 .45 + zambullida .4"}),
    mesa_="""
        M la_grasa_que_canta 0 trombo tema hueco=140-7500 eco=-22
        M cuerno 0 cuerno tema hueco=130-7000 eq=1200/3/.9,2600/2/.9
        M nana 0 flauta tema eco=-15
        M chirimía 0 chirimía tema hueco=300-11500
        M herreros 0 coro tema hueco=130-8500 eq=700/1/.8,2600/2.5/.8 ancho=1.1 sala=-13
        M violonchelo 0 chelo tema eco=-18
        M se_queja -5 trombo pan=.35 cede=3
        M cuernos_que_doblan -3.5 cuerno pan=-.2 cede=2
        B grasa 0 bajo hueco=40-2600 eq=90/1.5/.9,350/-1.5/.8,1100/2/.9
        B sub -3.5 sub
        R fuelle -4 pad hueco=170-6000 ancho=1.2
        R coro -6.5 coro
        R cuna -5 arpa ancho=1.3 cede=4
        R hilos -6.5 arpegio hueco=350-11500 eco=-16
        R ronca -6 - hueco=70-3500 sala=-10 cede=3
        C cuernos_graves -1 cuerno hueco=75-5500 cede=3
        C llegadas 0 llegadas
        A torrente -9 textura hueco=80-6000
        A lejos -1.5 lejos sala=-7
        A pulso_lejano -7 golpes_lejanos hueco=45-3000
        A sangre_que_pasa -10 golpes_lejanos hueco=500-11000
    """,
    espacio=Espacio(salas={A: (3.0, 5000), R: (2.0, 6000), M: (1.8, 7000), B: (0.4, 1500), P: (1.0, 7000), C: (1.7, 5500)}, resonancias=((185, 0.35, 1), (277, 0.3, 1)), eco=3, bombeo=0.12),
    cortes={("El sedentario", 7): "############....", ("Otra rebanada", 7): "############....", ("¡Se rompió!", 7): "############....", ("Nadie me mueve", 7): "############...."},
)
