"""
EL CÁLCULO, EL COLOSO (jefe del Riñón): NADA LO MUEVE (96 BPM, Si♭ menor, luego Do menor, luego Re menor). 48 compases, 2 min.

No habla: es una montaña que pisa. Su tema son tres notas enormes, piedra, garganta y tambor. Las balas le rebotan y se oye: cada rebote es
una nota que se va juntando, como una canica. Pero tiene grietas. Con la primera, la canción entera sube un tono y entran los cuernos; llueven
piedritas mientras el gigante se tambalea; con la última sube otro tono y ya canta todo el mundo. Al final es polvo y vuelve a correr el agua.
"""
import instrumentos_mundos as im
from forma_mundos import Motivo, Seccion, escrito, tema
from mesa_mundos import Espacio
from compositor_v7 import A, B, C, M, P, R
from taller import figura
from taller_jefes import acordes, bajo, bateria, capa_de_fondo, jefe, linea, llegadas, partitura, pasan, voz

ESCALA = {10, 0, 1, 3, 5, 6, 8, 9, 2, 7, 11, 4}
FORMA = (
    Seccion("La montaña", "Intro", 4, "Bbm Gb F F", fuerza=(0.86, 0.95)),
    Seccion("El coloso", "A", 8, "Bbm Bbm Gb Gb Ebm Ebm F F", fuerza=(0.94, 0.97)),
    Seccion("Las balas rebotan", "A", 8, "Bbm Ab Gb F Bbm Ebm Cdim F", fuerza=(0.93, 0.98)),
    Seccion("La primera grieta", "Clímax", 8, "Cm Ab Eb G Cm Fm Ddim G", fuerza=(0.98, 1.0)),
    Seccion("Llueven piedritas", "B", 8, "Cm Cm Ab Ab Fm Ddim G A", fuerza=(0.87, 1.0), pausa=(7, 8, 16)),
    Seccion("La última grieta", "Clímax", 8, "Dm Bb F C Dm Gm Eb,A Dm", fuerza=(1.0,)),
    Seccion("Hecho polvo", "Resolución", 4, "Gm Cdim F Bbm", fuerza=(0.92, 0.84)),
)

TEMA = partitura({
    "La montaña": "Bb3/12!^ r/4 | Gb3/12!^ r/4 | F3/12!^ r/4 | r/4 F4/4! F4/4! F4/4!",
    "El coloso": "Bb3/4! F4/4! Db5/8! | r/4 Bb4/4! F4/8 | Gb4/4! Db5/4! Bb4/8! | r/4 Db5/4! Gb4/8 | Eb4/4! Bb4/4! Eb5/8! | r/4 Db5/4! Bb4/8 | C5/4! A4/4! F4/4! C5/4! | A4/6! r/2 F4/4! r/4",
    "Las balas rebotan": "Bb5/4! Bb5/3 Bb5/2 Bb5/1 Bb5/1 F5/1! Db5/1 Bb4/1 r/2 | C6/4! C6/3 C6/2 C6/1 C6/1 Ab5/1! Eb5/1 C5/1 r/2 | Db6/4! Bb5/3 Db6/2 Bb5/1 Db6/1 Bb5/1! Gb5/1 Db5/1 r/2 | C6/4! A5/3 F5/2 C5/1 F5/1 A5/1! C6/1 F6/1 r/2"
                         " | Db6/3! F6/3! Db6/2 Bb5/2! F5/2 Db5/2! r/2 | Eb6/3! Gb6/3! Eb6/2 Bb5/2! Gb5/2 Eb5/2! r/2 | C6/2! Eb6/2 Gb6/2! Eb6/2 C6/2! Gb5/2 Eb5/2! C5/2 | F5/2! A5/2 C6/2! F6/2 C6/4! r/4",
    "La primera grieta": "C5/3! Eb5/3! G5/6! Eb5/2 F5/2 | C5/3! Eb5/3! Ab5/6! G5/2 F5/2 | G5/3! Eb5/3! Bb4/4! Eb5/2! G5/4 | B4/3! D5/3! G5/6! r/4 | C5/2! C5/1 D5/1 Eb5/2! G5/2 C6/4! G5/4 | Ab5/2! G5/1 F5/1 C5/2! F5/2 Ab5/4! C6/4 | D5/2! F5/2 Ab5/2! F5/2 D5/2! Ab4/2 B4/2! D5/2 | G5/3! D5/3! B4/2! G4/4! r/4",
    "Llueven piedritas": "C4/8!^ Eb4/8 | G4/8!^ C4/4 r/4 | Ab3/8!^ C4/8 | Eb4/8!^ Ab3/4 r/4 | F3/8!^ Ab3/4 C4/4 | D4/8!^ F4/4 Ab4/4 | G3/4! B3/4! D4/4! F4/4! | A3/2! A3/2 C#4/2! E4/2 r/8",
    "La última grieta": "D5/4! A5/4! F5/4! D5/2 E5/2 | F5/4! Bb5/4! D6/4! C6/2 Bb5/2 | A5/4! C6/4! F6/4! E6/2 C6/2 | G5/4! E5/4! C6/6! r/2 | D6/2! A5/2 F5/2! A5/2 D6/2! E6/2 F6/4 | G5/2! Bb5/2 D6/2! Bb5/2 G5/2! D5/2 Bb5/4 | Eb6/3! Bb5/3! G5/2! C#6/3! E6/3! A5/2 | D6/2! D6/2 D6/2! A5/2 D5/4! r/4",
    "Hecho polvo": "D5/8! Bb4/8 | C5/8! Eb5/4 Gb5/4 | F5/6! C5/2 A4/8 | Bb4/6! r/10",
})
REBOTES = partitura({   # el eco de cada rebote en la otra pared
    "Las balas rebotan": "r/8 F4/3! F4/2 F4/1 F4/1 r/1 | r/8 Ab4/3! Ab4/2 Ab4/1 Ab4/1 r/1 | r/8 Gb4/3! Gb4/2 Gb4/1 Gb4/1 r/1 | r/8 A4/3! C5/2 F5/1 A5/1 r/1 | F4/6! r/2 Db5/3! F5/3 r/2 | Gb4/6! r/2 Eb5/3! Gb5/3 r/2 | Eb5/2! Gb5/2 C5/2! Gb4/2 Eb4/8! | A4/2! C5/2 F4/2! A4/2 F4/4! r/4",
    "La última grieta": "A5/1! F5/1 D5/1 F5/1 A5/1! D6/1 A5/1 F5/1 D5/1! F5/1 A5/1 F5/1 D5/2! A5/2 | Bb5/1! F5/1 D5/1 F5/1 Bb5/1! D6/1 Bb5/1 F5/1 D5/1! F5/1 Bb5/1 F5/1 D5/2! F5/2 | C6/1! A5/1 F5/1 A5/1 C6/1! F6/1 C6/1 A5/1 F5/1! A5/1 C6/1 A5/1 F5/2! C6/2 | C6/1! G5/1 E5/1 G5/1 C6/1! E6/1 C6/1 G5/1 E5/1! G5/1 C6/1 G5/1 E5/2! C5/2"
                        " | F5/1! D5/1 A4/1 D5/1 F5/1! A5/1 F5/1 D5/1 A4/1! D5/1 F5/1 A5/1 D6/2! A5/2 | D5/1! Bb4/1 G4/1 Bb4/1 D5/1! G5/1 D5/1 Bb4/1 G4/1! Bb4/1 D5/1 G5/1 Bb5/2! G5/2 | G5/1! Eb5/1 Bb4/1 Eb5/1 G5/1! Bb5/1 G5/1 Eb5/1 E5/1! C#5/1 A4/1 C#5/1 E5/1! A5/1 E5/1 C#5/1 | F5/2! A5/2 D6/2! A5/2 F5/4! r/4",
    "La primera grieta": "r/8 C6/1! G5/1 Eb5/1 C5/1 r/4 | r/8 C6/1! Ab5/1 Eb5/1 C5/1 r/4 | r/8 Bb5/1! G5/1 Eb5/1 Bb4/1 r/4 | r/8 B5/1! G5/1 D5/1 B4/1 G4/4! | r/8 Eb5/1! G5/1 C6/1 Eb6/1 r/4 | r/8 F5/1! Ab5/1 C6/1 F6/1 r/4 | D5/1! F5/1 Ab5/1 B5/1 D6/2! r/2 D5/1! F5/1 Ab5/1 B5/1 D6/2! r/2 | B5/3! G5/3! D5/2! B4/4! r/4"})
PISADAS = partitura({   # Combate: las tres notas, pisadas
    "La montaña": "Bb2/3! r/13 | Gb2/3! r/13 | F2/3! r/13 | F2/3! r/1 F2/3! r/1 F2/3! r/1 F2/3! r/1", "El coloso": "Bb2/4! r/4 Bb2/3! r/5 | Bb2/4! r/4 F2/3! r/1 F2/3 r/1 | Gb2/4! r/4 Gb2/3! r/5 | Gb2/4! r/4 Db3/3! r/1 Bb2/3 r/1 | Eb3/4! r/4 Eb3/3! r/5 | Eb3/4! r/4 Bb2/3! r/1 Gb2/3 r/1 | F2/4! A2/4! C3/4! F3/4! | F3/6! r/2 F2/4! r/4",
    "Las balas rebotan": "Bb2/2! r/6 F2/2! r/6 | Ab2/2! r/6 Eb3/2! r/6 | Gb2/2! r/6 Db3/2! r/6 | F2/2! r/6 C3/2! r/2 A2/2! r/2 | Bb2/3! Bb2/3! r/2 F2/3! Bb2/3! r/2 | Eb3/3! Eb3/3! r/2 Bb2/3! Eb3/3! r/2 | C3/3! C3/3! Gb2/2! C3/3! Eb3/3! Gb2/2 | F2/3! C3/3! A2/2! F2/4! r/4",
    "La primera grieta": "C3/2! C3/1 C3/1 G2/2! C3/2 Eb3/2! C3/2 G2/4! | Ab2/2! Ab2/1 Ab2/1 Eb3/2! Ab2/2 C3/2! Ab2/2 Eb3/4! | Eb3/2! Eb3/1 Eb3/1 Bb2/2! Eb3/2 G3/2! Eb3/2 Bb2/4! | G2/2! G2/1 G2/1 D3/2! G2/2 B2/2! D3/2 G3/4! | C3/3! C3/3! G2/2! C3/2! Eb3/2 G3/4! | F3/3! F3/3! C3/2! F3/2! Ab3/2 C4/4! | D3/2! D3/2 F3/2! D3/2 Ab2/2! B2/2 D3/4! | G2/3! D3/3! B2/2! G2/4! r/4",
    "Llueven piedritas": "C3/3! r/13 | r/8 C3/3! r/5 | Ab2/3! r/13 | r/8 Ab2/3! r/5 | F2/3! r/5 F2/3! r/5 | D3/3! r/5 D3/3! r/5 | G2/3! r/1 B2/3! r/1 D3/3! r/1 F3/3! r/1 | A2/2! A2/2 C#3/2! E3/2 r/8",
    "La última grieta": "D3/2! D3/1 D3/1 A2/2! D3/2 F3/2! D3/2 A2/4! | Bb2/2! Bb2/1 Bb2/1 F3/2! Bb2/2 D3/2! Bb2/2 F3/4! | F2/2! F2/1 F2/1 C3/2! F2/2 A2/2! C3/2 F3/4! | C3/2! C3/1 C3/1 G2/2! C3/2 E3/2! G3/2 C4/4! | D3/3! A3/3! F3/2! D3/2! F3/2 A3/4! | G2/3! D3/3! Bb2/2! G2/2! Bb2/2 D3/4! | Eb3/3! Bb2/3! G2/2! A2/3! E3/3! C#3/2! | D3/2! D3/2 D3/2! A2/2 D3/4! r/4", "Hecho polvo": "G2/3! r/13 | C3/3! r/13 | F2/3! r/5 F2/3! r/5 | Bb2/4! r/12"})

BAJO = {
    "La montaña": "R-----.......... R-----.......... R-----.......... R...R...R...R...", "El coloso": "R-------R.....v. R---....V-..v... R-------R.....v. R---....V-..t... R-------R.....v. R---....V-..t... R---T---V---O--- R-----..R...r...", "Las balas rebotan": "R.....r.V.....r. R.....r.V.....t. R.....r.V.....r. R.....r.V...T... R..R..r.V..R..v. R..R..r.V..R..v. R..R..T.V..T..v. R..V..T.R.......",
    "La primera grieta": "R.rrV.r.T.r.V... R.rrV.r.T.r.V... R.rrV.r.T.r.V... R.rrV.r.T.v.O... R..R..V.R.t.V.v. R..R..V.R.t.V.v. R.r.T.t.V.v.T.t. R..V..T.R.......", "Llueven piedritas": "R--............. ........R--..... R--............. ........R--..... R--.....R--..... R--.....R--..... R---T---V---O--- R.r.T.v.........", "La última grieta": "R.rrV.r.T.r.V.v. R.rrV.r.T.r.V.v. R.rrV.r.T.r.V.v. R.rrV.r.T.v.O.o. RrrRrrV.RrtTvvO. RrrRrrV.RrtTvvO. R..V..T.R..V..T. R.r.R.v.R.......",
    "Hecho polvo": "R-------........ R-------........ R-------V------- R-------........",
}
RITMO = bateria({
    "pilón": {"La montaña": "X............... X............... X............... X...X...X...X...", "El coloso": "X.......X....... X.......X...X... X.......X....... X.......X...X... X.......X....... X.......X...X... X...X...X...X... X.......X.......", "La primera grieta": "X.......X....... X.......X....... X.......X....... X.......X...X... X.....X.X....... X.....X.X....... X...X...X...X... X..X..X.X.......", "Llueven piedritas": "X............... ........X....... X............... ........X....... X.......X....... X.......X....... X...X...X...X... X...............", "La última grieta": "X.......X....... X.......X....... X.......X....... X...X...X...X... X.....X.X....... X.....X.X....... X..X..X.X..X..X. X.X.X...X.......", "Hecho polvo": "X............... . X............... ."},
    "taiko": {"El coloso": "X...x...X...x.x. X...x...X..x.... X...x...X...x.x. X...x...X..x..x. X...x...X...x.x. X...x...X..x.... X...X...X...X... X.....x.X.......", "Las balas rebotan": "X.....x.X....... X.....x.X...x... X.....x.X....... X.....x.X..x..x. X..x..x.X..x..x. X..x..x.X..x..x. X..X..X.X..X..X. X..X..X.X.......", "La primera grieta": "X.xxX.x.X.x.X... X.xxX.x.X.x.X.xx X.xxX.x.X.x.X... X.xxX.x.X.x.X.X. X..X..X.X.x.X.x. X..X..X.X.x.X.xx X.x.X.x.X.x.X.x. X..X..X.X.......", "Llueven piedritas": ". . . . x.......x....... x.......x....... X.x.X.x.X.x.X.x. XxXxXxXx........", "La última grieta": "X.xxX.x.X.x.X.x. X.xxX.x.X.x.X.xx X.xxX.x.X.x.X.x. X.xxX.x.X.x.X.XX XxxXxxX.XxxXxxX. XxxXxxX.XxxXxxX. X..X..X.X..X..X. X.X.X.X.X.......", "La montaña": ". . . X...X...X...XxXx"},
    "rocas": {"La montaña": "..........x..x.x ..........x.x..x ..........x..x.x ................", "El coloso": "....X.........x. ....X.....x...xx ....X.........x. ....X.....x.x..x ....X.........x. ....X.....x...xx ..x...x...x...x. ....X...x.x.xxxx", "Las balas rebotan": "....X.......X... ....X.......X..x ....X.......X... ....X.......X.xx ....X.......X... ....X.......X..x ....X.......X... ........xxxxXXXX", "La primera grieta": "....X..x....X..x ....X..x....X.xx ....X..x....X..x ....X..x..X.XXXX ....X..x....X..x ....X..x....X.xx ..X...X...X...X. ....X...X.XXXXXX", "Llueven piedritas": "x..x.x.....x.... ..x....x.x..x..x .x..x....x.x.... x....x.x..x..x.x x..x..x..x..x.x. .x.x..x.x..x.xx. xxxxxxxxxxxxxxxx XxXxXxXx........", "La última grieta": "....X..x....X..x ....X..x....X.xx ....X..x....X..x ....X..x..X.XXXX ....X..x....X.x. ....X..x....X.xx ..X..X....X..X.. ....X...X.XXXXXX", "Hecho polvo": "x..x.x.....x.... ..x....x....x... x.....x......... x..............."},
    "cincel:rebote": {"Las balas rebotan": "X...X..X.XX..... X...X..X.XX..... X...X..X.XX..... X...X..X.XX.XX.. X..X..X.X.X.X... X..X..X.X.X.X... X.X.X.X.X.X.X.X. X.X.X.X.X.......", "La primera grieta": "........XXXX.... ........XXXX.... ........XXXX.... ........XXXXX... ........XXXX.... ........XXXX.... XXXXX...XXXXX... .", "El coloso": ". ............X.xx . ............X.xx . ............X.xx . ."},
    "taikos": {"Las balas rebotan": ". ..........x.x.xx . ..........x.xxxx ...X..x....X..x. ...X..x....X..xx ...X..x....X..x. ....X...XXXXXXXX", "La primera grieta": "..x...x...x...x. ..x...x...x...xx ..x...x...x...x. ..x...x...x.xxxx .xx.xx.x.xx.xx.x .xx.xx.x.xx.xx.x .x.x.x.x.x.x.x.x ....X.....XXXXXX", "La última grieta": "..x...x...x...x. ..x...x...x...xx ..x...x...x...x. ..x...x...x.xxxx .x..x..x.x..x..x .x..x..x.x..x..x .xx.xx.x.xx.xx.x ....X.....XXXXXX", "Llueven piedritas": ". . . . ....x.......x... ....x.......x.x. ..x...x...x...x. ."},
    "aros": {"El coloso": ". ..x...x...x...x. . ..x...x...x...x. . ..x...x...x...x. x.x.x.x.x.x.x.x. .", "La primera grieta": "xxxxxxxxxxxxxxxx . xxxxxxxxxxxxxxxx . xxxxxxxxxxxxxxxx xxxxxxxxxxxxxxxx . .", "La última grieta": "xxxxxxxxxxxxxxxx xxxxxxxxxxxxxxxx xxxxxxxxxxxxxxxx . x.xx.xx.x.xx.xx. x.xx.xx.x.xx.xx. xxxxxxxxxxxxxxxx .", "Las balas rebotan": ". x.x.x.x.x.x.x.x. . x.x.x.x.x.x.x.x. x.xx.xx.x.xx.xx. x.xx.xx.x.xx.xx. . ."},
    "platos": {"La primera grieta": "1000 0010 1000 0010 1000 1000 1010 1010", "La última grieta": "1000 1000 1000 1000 1010 1010 A0A0 1010"},
    "gritos": {"La primera grieta": ". ............X.X. . ............X.X. . . X...X...X...X... .", "La última grieta": "X...X...X....... ........X...X.X. X...X...X....... ........X...X.X. . . X..X..X.X..X..X. X.X.X..........."},
})

FICHA = jefe(
    nombre="Circulatorio_Calculo", titulo="Nada lo mueve", idea="un coloso de piedra que no habla: tres notas enormes, y cada grieta sube la canción un tono", bpm=96, tonica=10, escala=ESCALA, forma=FORMA, tema=TEMA,
    protagonistas=(
        voz("garganta de piedra", "garganta", tema("La montaña", "Llueven piedritas"), tema=True, vel=0.95, puerta=0.97), voz("coro de la montaña", "coro que gruñe", tema("El coloso"), tema=True, vel=0.95, puerta=0.95), voz("piedra que rebota", "litófono", tema("Las balas rebotan", "Hecho polvo"), tema=True, vel=0.94),
        voz("cuernos", "cuerno", tema("La primera grieta"), tema=True, suelta=0.88), voz("trompetas", "trompetas", tema("La última grieta"), tema=True, vel=0.94),
        voz("el eco del rebote", "litófono", escrito({k: v for k, v in REBOTES.items() if k != "La última grieta"}), vel=0.84), voz("hilos que corren", "hilo de fibrina", escrito({"La última grieta": REBOTES["La última grieta"]}), vel=0.84), voz("yunque del coloso", "yunque gigante", tema("El coloso", "La montaña", octava=1), vel=0.85),
        voz("coro que dobla", "coro ritual", tema("La última grieta", octava=-1), vel=0.92, puerta=0.95),
        bajo("bajo de fuelle", "bajo de fuelle", BAJO, 34, ESCALA, vel=0.9), bajo("sub", "sub", BAJO, 34, ESCALA),
    ),
    secundarios=(
        acordes("coro", "coro ritual", {"La primera grieta": None, "La última grieta": None, "Las balas rebotan": figura("*-------*-------", v=0.5), "Llueven piedritas": figura("*---------------", v=0.48), "Hecho polvo": figura("*---------------", v=0.45), "La montaña": figura("........*-------", v=0.45), "El coloso": figura("................", "*-------........", v=0.5)}, entre=(48, 66), vel=0.6, abre=0.55),
        acordes("fuelle", "armonio de fuelle", {"El coloso": figura("*-------*-------", "....*---*-......", v=0.58), "Las balas rebotan": figura("..*...*...*...*.", "..*..*....*..*..", v=0.56), "La primera grieta": figura("*..*..*.*..*..*.", "*.*.*.*.*.*.*...", v=0.64), "La última grieta": figura("*.**.*.*.*.**.*.", "*..*..*.*.*.*.*.", v=0.64)}, entre=(53, 71), abre=0.5),
        acordes("agua", "arpa", {"Hecho polvo": figura("0.1.2.1.0.1.2.1.", v=0.6), "Llueven piedritas": figura("..0...1.....2...", "0.....2...1.....", v=0.56), "Las balas rebotan": figura("................", "2.1.0...2.1.0...", v=0.55), "La primera grieta": figura("0120120120120120", "2102102102102102", v=0.58)}, entre=(63, 82), abre=0.5),
        voz("pisadas", "cuerno", escrito(PISADAS), suelta=0.85), linea("pisadas de barro", "trombo", escrito({k: v for k, v in PISADAS.items() if k not in ("Hecho polvo", "Llueven piedritas")}), abajo=130.0, arriba=1100.0, puerta=0.8),
    ),
    percusion=RITMO, motivo=Motivo((0, 4, 8), (4, 4, 8), "R! 5! 3+12!"),
    ambiente=(
        capa_de_fondo("el agua del riñón", "corriente", lambda c: im.corriente(c.p.n, 53, 30, 300, 1900, 16, 5, fondo_de_agua=0.10), 0.6),
        pasan("la montaña", "lejos", {
            "La montaña": "0.4 tierra .9 -.4 | 1.4 tierra .9 .4 | 2.4 tierra .9 0 | 3.0 roca .8 .3", "El coloso": "1.0 roca .7 .5 | 3.0 roca .7 -.5 | 5.0 roca .7 .4 | 6.0 tierra .8 0 | 7.8 roca .7 -.3", "Las balas rebotan": "1.8 roca .6 .6 | 3.8 roca .6 -.6 | 5.8 roca .6 .4 | 7.0 tierra .7 0", "La primera grieta": "0.0 grieta 1 .3 | 2.0 roca .8 -.5 | 4.0 grieta .7 -.4 | 6.0 roca .8 .5",
            "Llueven piedritas": "0.0 tierra .9 -.5 | 1.4 roca .7 .4 | 2.0 tierra .9 .5 | 3.4 roca .7 -.4 | 4.0 grieta .7 .3 | 5.0 tierra .9 0 | 6.0 grieta .8 -.3", "La última grieta": "0.0 grieta 1 -.3 | 2.0 roca .8 .5 | 4.0 grieta .7 .4 | 6.0 roca .8 -.5", "Hecho polvo": "0.0 tierra 1 0 | 1.0 roca .7 .4 | 2.0 gota .8 -.4 | 3.0 gota .8 .4 | 3.8 gota .8 0"}),
        *bateria({"rocas:piedras lejanas": {"La montaña": "9000 0900 9000 9999", "El coloso": "9000 0909 9000 0909 9000 0909 9999 9000", "Las balas rebotan": "9b05 0909 9b05 0999 b0b0 b0b0 aaaa 9900", "La primera grieta": "9a9a 9b9b 9a9a 7777 b5b5 b5b5 aaaa 9900", "Llueven piedritas": "b506 0c9b 5b0a 90cb bbaa accb 7777 aa00", "La última grieta": "7a7a 7b7b 7a7a 7777 bcbc bcbc 7777 9900", "Hecho polvo": "b506 0090 9000 0000"},
                   "goteras": {"La montaña": "x.....x...x..... ..x.....x.....x. x...x.....x..... x...x...x...x...", "El coloso": "..x...x...x...x. x.....x...x..... ..x...x...x...x. x.....x...x..... ..x...x...x...x. x.....x...x..... x.x.x.x.x.x.x.x. x...x...x.......", "Las balas rebotan": "....x..x....x..x ..x..x....x..x.. ....x..x....x..x ..x..x....x..x.. x..x..x.x..x..x. x..x..x.x..x..x. x.x.x.x.x.x.x.x. x...x...........", "Hecho polvo": "x..x..x.x..x..x. x.x.x.x.x.x.x.x. x..x..x.x..x..x. x...x...x......."}}),
    ),
    climax=llegadas({
        "La montaña": "- > hondo:34 .5 + roca .5", "El coloso": "- > hondo:34 .52 + pilon .4", "Las balas rebotan": "- > hondo:34 .44 + yunque:58 .35", "La primera grieta": "presion 10 .35 > hondo:36 .56 + grieta .9 + platos .4 > taikos X...X...X.X.XXXX .4", "Llueven piedritas": "- > hondo:36 .5 + roca .7", "La última grieta": "metal 14 .42 6 > hondo:26 .6 + grieta .9 + pilon .5 + platos .45", "Hecho polvo": "- > hondo:31 .5 + roca .8"}),
    mesa_="""
        M garganta_de_piedra 0 - tema hueco=80-8500 eq=1300/2/.8,2600/2/.8 sala=-9 eco=-20
        M coro_de_la_montaña 0 coro tema hueco=110-8500 eq=600/1/.8,2400/3/.8 ancho=1.1 sala=-10
        M piedra_que_rebota 0 piedra tema eco=-13
        M cuernos 0 cuerno tema hueco=130-7500 eq=1200/3/.9,2600/2.5/.9
        M trompetas 0 trompeta tema hueco=280-12500 ancho=1.2
        M el_eco_del_rebote -4.5 piedra pan=.45 cede=2
        M hilos_que_corren -5.5 arpegio hueco=320-11500 cede=3
        M yunque_del_coloso -4 yunque cede=2
        M coro_que_dobla -4 coro cede=2 hueco=130-7500
        B bajo_de_fuelle 0 bajo hueco=36-3000
        B sub -3 sub
        R coro -6 coro
        R fuelle -5 pad hueco=170-6000 ancho=1.3
        R agua -5.5 arpa ancho=1.4 cede=4
        C pisadas -1 cuerno hueco=75-5500 cede=3
        C pisadas_de_barro -3 riff
        C rebote -4 metal hueco=900-13000 eco=-14
        C llegadas 0 llegadas
        A corriente -10 textura hueco=200-8000
        A lejos -2 lejos hueco=70-8000 sala=-6
        A piedras_lejanas -9 golpes_lejanos hueco=150-9000
        A goteras -9 golpes_lejanos hueco=700-12000 eco=-14
    """,
    espacio=Espacio(salas={A: (3.8, 5000), R: (2.6, 6000), M: (2.3, 7000), B: (0.4, 1500), P: (1.3, 7000), C: (2.0, 5500)}, resonancias=((117, 0.35, 1), (175, 0.35, 1)), eco=3, bombeo=0.11),
    cortes={("Las balas rebotan", 7): "############....", ("La primera grieta", 7): "############....", ("La última grieta", 7): "############...."},
)
