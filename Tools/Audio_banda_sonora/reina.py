"""
BORDETELLA, LA REINA DE LA TOSFERINA (jefa de la Tráquea): NADIE RESPIRA SIN MI PERMISO (126 BPM, Do menor). 64 compases, 2 min 2 s.

Una reina de verdad: entra con una obertura de corte, de las de puntillo y tirata, con trompetas y timbales. Y tiene un problema: tose. Tres
golpes seguidos le parten las frases, le estropean el minué y acaban siendo el tema de una fuga. Cuando se le rompe la corona pierde los
modales; cuando se queda sin aire solo queda una flauta que se ahoga; y al final, si ella no puede respirar, no respira nadie.
"""
import instrumentos_respiratorio as ir
from forma_mundos import Motivo, Seccion, escrito, tema
from mesa_mundos import Espacio
from compositor_v7 import A, B, C, M, P, R
from taller import figura
from taller_jefes import acordes, bajo, bateria, capa_de_fondo, jefe, llegadas, partitura, pasan, voz

ESCALA = {0, 2, 3, 5, 7, 8, 10, 11, 9, 1}
FORMA = (
    Seccion("La Reina entra", "Intro", 4, "Cm G Cm G", fuerza=(0.86, 0.97)),
    Seccion("Obertura", "A", 8, "Cm G7 Cm Ab Fm Cm D7 G", fuerza=(0.94, 0.97)),
    Seccion("Arrodíllate", "A", 8, "Cm Bb Eb Ab Fm Bdim G Cm", fuerza=(0.94, 0.98)),
    Seccion("Cof, cof, cof", "B", 8, "Eb Bb7 Eb Cm Fm Bb7 G7 G7", fuerza=(0.89, 0.95)),
    Seccion("Fuga", "A", 8, "Cm G Cm Fm Bb Eb Fm,G Cm", fuerza=(0.93, 0.99)),
    Seccion("Me han roto la corona", "Clímax", 8, "Cm Ab Fm G Cm Ab D7,G Cm", fuerza=(1.0,)),
    Seccion("Necesita aire", "B", 8, "Fm Cm Db G Fm Db G G", fuerza=(0.86, 1.0), pausa=(7, 8, 16)),
    Seccion("Nadie podrá respirar", "Clímax", 8, "Cm Fm Bb Eb Ab Fm G Cm", fuerza=(1.0,)),
    Seccion("Mi reino, mi aliento", "Resolución", 4, "Cm Ab G Cm", fuerza=(0.92, 0.84)),
)

TEMA = partitura({
    "La Reina entra": "r/8 G4/1! A4/1 B4/1 C5/1 D5/1 Eb5/1 F5/1 G5/1 | G5/7! F5/1 D5/4! B4/4 | r/8 C5/1! D5/1 Eb5/1 F5/1 G5/1 A5/1 B5/1 C6/1 | B5/7! G5/1 D5/2! r/2 G4/1! A4/1 B4/1 D5/1",
    "Obertura": "C5/7! C5/1 Eb5/7! D5/1 | D5/7! G4/1 F5/7! Eb5/1 | Eb5/3! D5/1 C5/3! Eb5/1 G5/7! G5/1 | Ab5/7! G5/1 F5/3! Eb5/1 C5/3! Eb5/1 | F5/7! F5/1 Ab5/7! G5/1 | G5/7! Eb5/1 C5/4! G4/1! Ab4/1 Bb4/1 B4/1 | C5/3! A4/1 F#4/3! A4/1 D5/7! C5/1 | B4/7! D5/1 G4/4! r/4",
    "Arrodíllate": "C4/6! D4/2 Eb4/8! | D4/6! Eb4/2 F4/8! | G4/6! F4/2 Eb4/4! G4/4 | Ab4/10! r/2 C4/1! D4/1 Eb4/1 F4/1 | Ab4/6! G4/2 F4/4! C4/4 | D4/3! F4/1 Ab4/4! B4/8! | G4/3! F4/1 D4/4! B3/4! D4/4 | C4/3! C4/3! C4/2! r/8",
    "Cof, cof, cof": "G5/4! F5/1 Eb5/1 D5/2 Eb5/4 Bb4/4 | D5/4! F5/4 Ab5/2! r/6 | G5/4! Bb5/1 Ab5/1 G5/2 F5/4 Eb5/4 | C5/4! Eb5/4 G5/2! r/6 | Ab5/4! G5/1 F5/1 E5/2 F5/4 C5/4 | D5/2! F5/2 Ab5/2! r/10 | B4/2! r/2 D5/2! r/2 F5/2! r/2 Ab5/2! r/2 | G5/3! F5/1 D5/4 B4/2! r/6",
    "Fuga": "C5/1! C5/1 C5/1 r/1 Eb5/2! D5/1 C5/1 B4/2! C5/2 Ab4/2 G4/2 | G4/1! G4/1 G4/1 r/1 D5/2! C5/1 B4/1 D5/2! F5/2 D5/2 B4/2 | G5/1! G5/1 G5/1 r/1 C6/2! Bb5/1 Ab5/1 G5/2! F5/2 Eb5/2 D5/2 | F5/1! F5/1 F5/1 r/1 Ab5/2! G5/1 F5/1 C6/2! Ab5/2 F5/2 C5/2"
            " | D5/1! D5/1 D5/1 r/1 F5/2! Eb5/1 D5/1 Bb5/2! F5/2 D5/2 Bb4/2 | Eb5/1! Eb5/1 Eb5/1 r/1 G5/2! F5/1 Eb5/1 Bb5/2! G5/2 Eb5/2 G5/2 | Ab5/1! G5/1 F5/1 Eb5/1 F5/1! Eb5/1 D5/1 C5/1 B4/1! D5/1 G5/1 D5/1 B4/1! D5/1 G5/1 B5/1 | C6/1! C6/1 C6/1 r/1 G5/2! Eb5/2 C5/4! r/4",
    "Me han roto la corona": "G5/7! G5/1 C6/7! Bb5/1 | Ab5/7! G5/1 Eb5/4! Ab5/4 | F5/7! G5/1 Ab5/7! F5/1 | G5/3! F5/1 D5/3! F5/1 B5/7! D6/1 | C6/7! G5/1 Eb6/7! D6/1 | C6/7! Bb5/1 Ab5/4! Eb5/1! F5/1 G5/1 Ab5/1 | A5/3! F#5/1 D5/3! F#5/1 B5/3! G5/1 D5/3! G5/1 | C6/3! C6/3! C6/2! G5/4! r/4",
    "Necesita aire": "C6/5!^ Ab5/3 r/8 | G5/5!^ Eb5/3 r/8 | Ab5/5!^ F5/3 r/2 Db5/2 F5/2 Ab5/2 | B5/8! r/8 | C5/2! r/2 F5/2! r/2 Ab5/4! r/4 | Db5/2! r/2 F5/2! r/2 Ab5/4! r/4 | D5/2! D5/2 F5/2! F5/2 G5/2! G5/2 B5/2! B5/2 | D6/2! D6/2 F6/2! F6/2 r/8",
    "Nadie podrá respirar": "C6/1! C6/1 C6/1 r/1 Eb6/2! D6/1 C6/1 G5/3! C6/1 Eb6/4! | F5/1! F5/1 F5/1 r/1 Ab5/2! G5/1 F5/1 C6/3! Ab5/1 F5/4! | Bb5/1! Bb5/1 Bb5/1 r/1 D6/2! C6/1 Bb5/1 F5/3! Bb5/1 D6/4! | G5/1! G5/1 G5/1 r/1 Bb5/2! Ab5/1 G5/1 Eb6/3! Bb5/1 G5/4!"
                            " | C6/7! Eb6/1 Ab5/7! C6/1 | Ab5/7! C6/1 F6/7! Eb6/1 | D6/3! F6/1 D6/2! B5/2 G5/3! B5/1 D6/2! F6/2 | C6/1! C6/1 C6/1 r/1 G5/1! G5/1 G5/1 r/1 Eb5/2! D5/2 C5/2! r/2",
    "Mi reino, mi aliento": "C5/7! C5/1 Eb5/5! D5/1 r/2 | C5/7! Bb4/1 Ab4/8 | G4/2! r/2 B4/2! r/2 D5/2! r/6 | C5/8!^ G4/4 r/4",
})
RESPUESTA = partitura({   # la segunda voz de la fuga, y la corte que se inclina
    "Fuga": "r/16 | r/8 B4/1! B4/1 B4/1 r/1 D5/2! F5/2 | Eb5/2! D5/1 C5/1 G4/2! C5/2 Eb5/4! G4/4 | r/8 F4/1! F4/1 F4/1 r/1 Ab4/2! C5/2 | Bb4/4! D5/4 F5/2! D5/2 Bb4/4 | r/8 G4/1! G4/1 G4/1 r/1 Bb4/2! Eb5/2 | C5/4! Ab4/4 D5/4! G4/4 | Eb5/2! C5/2 G4/2! C5/2 Eb5/4! r/4",
    "Obertura": "r/12 G4/1! C5/1 Eb5/2 | r/16 | r/16 | r/12 Eb5/1! Ab5/1 C6/2 | r/16 | r/16 | r/12 A4/1! D5/1 F#5/2 | r/8 G5/1! F5/1 D5/1 B4/1 G4/2! r/2",
    "Arrodíllate": "r/12 G5/2! C6/2 | r/12 F5/2! Bb5/2 | r/12 G5/2! Bb5/2 | r/16 | r/12 Ab5/2! C6/2 | r/12 F5/2! Ab5/2 | r/12 G5/2! B5/2 | r/16",
    "Nadie podrá respirar": "G5/8! C5/8 | Ab5/8! F5/8 | F5/8! D5/8 | Bb5/8! Eb5/8 | Eb5/1! Eb5/1 Eb5/1 r/1 Ab5/2! G5/1 F5/1 Eb5/2! C5/2 Ab4/2 C5/2 | F5/1! F5/1 F5/1 r/1 Ab5/2! G5/1 F5/1 C6/2! Ab5/2 F5/2 Ab5/2 | G5/4! D5/4 B5/4! G5/4 | Eb5/2! D5/2 C5/2! G4/2 C5/4! r/4"})
CORO = partitura({"Me han roto la corona": "Eb4/8! G4/8 | C4/8! Eb4/8 | F4/8! C4/8 | D4/8! G4/8 | G4/8! C5/8 | Ab4/8! C5/8 | F#4/8! G4/8 | G4/3! G4/3! G4/2! Eb4/4! r/4", "Arrodíllate": "r/16 | r/16 | r/8 G4/8! | C5/8! Ab4/8 | r/16 | r/8 F4/8! | r/16 | G4/3! G4/3! G4/2! r/8",
                  "Nadie podrá respirar": "G4/8! Eb4/8 | F4/8! Ab4/8 | F4/8! D4/8 | G4/8! Bb4/8 | Ab4/8! C5/8 | C5/8! Ab4/8 | B4/8! G4/8 | C5/4! G4/4 C4/4! r/4"})
METAL = partitura({
    "La Reina entra": "C3/2! r/14 | G3/2! r/6 G3/2! r/6 | C3/2! r/14 | G3/2! r/2 G3/2! r/2 B3/2! r/2 D4/2! r/2", "Obertura": "C3/7! C3/1 C3/2! r/4 G3/2 | G3/2! r/4 G3/2 G3/7! G3/1 | C3/2! r/2 C3/2! r/2 Eb3/7! Eb3/1 | Ab3/7! Ab3/1 C4/2! r/2 Ab3/2! r/2 | F3/7! F3/1 F3/2! r/4 C4/2 | C3/2! r/4 G3/2 C4/4! r/4 | D3/2! r/2 F#3/2! r/2 A3/7! A3/1 | G3/7! G3/1 G3/4! r/4",
    "Arrodíllate": "C3/2! C3/1 C3/1 r/12 | Bb2/2! Bb2/1 Bb2/1 r/12 | Eb3/2! Eb3/1 Eb3/1 r/4 Eb3/2! G3/2 r/4 | Ab3/2! Ab3/1 Ab3/1 r/4 Ab3/2! r/6 | F3/2! F3/1 F3/1 r/12 | B2/2! D3/2 F3/2! Ab3/2 B3/4! r/4 | G3/2! G3/1 G3/1 r/4 G3/2! B3/2 D4/2! r/2 | C3/3! C3/3! C3/2! r/8", "Cof, cof, cof": "r/16 | r/10 Bb3/2! Bb3/2! Bb3/2! | r/16 | r/10 G3/2! G3/2! G3/2! | r/16 | r/6 Bb3/2! Bb3/2! Bb3/2! r/4 | G3/2! r/6 B3/2! r/6 | G3/2! r/2 G3/2! r/4 G3/2! G3/2! G3/2!",
    "Fuga": "C3/1! C3/1 C3/1 r/5 C3/2! r/6 | r/8 G3/1! G3/1 G3/1 r/1 B3/2! D4/2 | C3/3! C3/3! Eb3/2! r/4 G3/2! r/2 | F3/1! F3/1 F3/1 r/1 Ab3/2! r/6 C4/2! r/2 | Bb2/2! r/2 D3/2! r/2 F3/1! F3/1 F3/1 r/1 Bb3/2! r/2 | r/4 Eb3/2! r/2 G3/2! r/2 Bb3/2! r/2 | F3/2! F3/2 Ab3/2! Ab3/2 G3/2! G3/2 B3/2! D4/2 | C3/1! C3/1 C3/1 r/1 C3/2! Eb3/2 C3/4! r/4",
    "Me han roto la corona": "C3/2! C3/1 C3/1 G3/2! C3/2 C3/2! Eb3/2 G3/2! C4/2 | Ab2/2! Ab2/1 Ab2/1 Eb3/2! Ab2/2 Ab2/2! C3/2 Eb3/2! Ab3/2 | F3/2! F3/1 F3/1 C4/2! F3/2 F3/2! Ab3/2 C4/2! F3/2 | G3/2! G3/1 G3/1 D4/2! G3/2 G3/2! B3/2 D4/2! F4/2 | C3/3! C3/3! G3/2! C4/3! G3/3! Eb3/2! | Ab2/3! Ab2/3! Eb3/2! Ab3/3! Eb3/3! C3/2! | D3/2! F#3/2 A3/2! D4/2 G3/2! B3/2 D4/2! F4/2 | C3/3! C3/3! C3/2! C3/4! r/4",
    "Necesita aire": "F3/2! r/14 | r/8 C3/2! r/6 | Db3/2! r/14 | G3/2! r/6 G3/2! r/6 | F3/2! r/6 F3/2! r/6 | Db3/2! r/6 Db3/2! r/6 | G3/2! G3/2 G3/2! G3/2 B3/2! B3/2 D4/2! D4/2 | F4/2! F4/2 F4/2! F4/2 r/8", "Nadie podrá respirar": "C3/1! C3/1 C3/1 r/1 G3/2! C3/2 C3/1! C3/1 C3/1 r/1 G3/2! Eb3/2 | F3/1! F3/1 F3/1 r/1 C4/2! F3/2 F3/1! F3/1 F3/1 r/1 C4/2! Ab3/2 | Bb2/1! Bb2/1 Bb2/1 r/1 F3/2! Bb2/2 Bb2/1! Bb2/1 Bb2/1 r/1 F3/2! D3/2 | Eb3/1! Eb3/1 Eb3/1 r/1 Bb3/2! Eb3/2 Eb3/1! Eb3/1 Eb3/1 r/1 Bb3/2! G3/2"
                     " | Ab2/2! Eb3/2 Ab3/2! C4/2 Ab3/2! Eb3/2 C3/2! Ab2/2 | F3/2! C3/2 F3/2! Ab3/2 C4/2! Ab3/2 F3/2! C3/2 | G3/2! D3/2 G3/2! B3/2 D4/2! B3/2 G3/2! D3/2 | C3/1! C3/1 C3/1 r/1 C3/1! C3/1 C3/1 r/1 C3/4! r/4", "Mi reino, mi aliento": "C3/2! r/14 | Ab2/2! r/14 | G3/2! r/2 G3/2! r/10 | C3/2! r/14"})

BAJO = {
    "La Reina entra": "R-------........ R-------....R--- R-------........ R---V---R...rrr.", "Obertura": "R------rR...V... R...V...R------r R...R...R------r R------rR...R... R------rR...V... R...V...R...t.v. R...T...R------r R------rR.......", "Arrodíllate": "R.rr..r.R.rr..r. R.rr..r.R.rr..r. R.rr..r.R.t.V.t. R.rr..r.R...rrrr R.rr..r.R.rr..v. R.t.V.t.R.t.V.t. R.rr..r.R.v.T.v. R..R..R.........",
    "Cof, cof, cof": "R-------V------- R-------R....... R-------V------- R-------R....... R-------V------- R---R........... R...T...V...T... R.......R.R.R.R.", "Fuga": "R...R...V...R... R.r.R.r.V.v.R.r. R..R..V...R..R.. R..R..V...T.f... R.rrT.r.V.vvT.t. R...T...V...T.t. R.r.T.t.R.r.T.v. R.v.R.v.R.......",
    "Me han roto la corona": "R.rrV.rrR.rrV.t. R.rrV.rrR.rrV.t. R.rrV.rrR.rrV.t. R.rrT.ttV.vvS.v. R.rrV.rrR.rrV.o. R.rrV.rrR.rrV.t. R.rrT.rrR.rrT.rr R..R..R.R.......", "Necesita aire": "R............... ........R....... R............... R.......R....... R.......R....... R.......R....... R.r.R.r.T.t.V.v. S.s.S.s.........",
    "Nadie podrá respirar": "RrrrV.r.RrrrV.t. R.r.V.rrR..R..V. RrrrV.r.RrrrV.t. R..R..V.R..R..T. R.v.O.v.R.v.T.v. R..vO..vR.v.T.v. R.t.V.s.O.s.V.t. Rrr.Rrr.R.......", "Mi reino, mi aliento": "R-------........ R-------........ R---R---........ R-------........",
}
RITMO = bateria({
    "bombo_redondo": {"La Reina entra": "1000 1010 1000 1111", "Obertura": "X......xX.....X. X.....X.X......x X...X...X......x X......xX...X... X......xX.....X. X...X...X...X.X. X...X...X......x X......xX.......", "Arrodíllate": "1010 1014 1010 1h10 1010 1h1h 1111 X..X..X.........", "Cof, cof, cof": "X............... . X.......X....... ....X........... X.....X......... X...X........... X...X...X...X... X...............", "Fuga": "X...X...X...X... X...X...X.X...X. X..X..X...X..X.. X..X..X...X.X... X.X...X.X.X...X. X...X...XX..X... X.X.X.X.X.X.X.X. X...X...X.......",
                      "Me han roto la corona": "X...X.X.X...X.X. X..X..X.X...X... X...X.XXX.X...X. X.X.X...X.X.X..X X..X..X.X..X..X. XX..X...XX..X.X. X...X.X.X...X.X. X..X..X.X.......", "Necesita aire": "X............... . ......X......... X.......X....... X.......X..X.... ....X.......X... X...X...X...X... X.X.X.X.........", "Nadie podrá respirar": "X...X...X...X... X.X...X.X..X..X. X...X..XX...X... X..X..X.X..X..X. X..xX..xX.X.X... X...X.X.XX..X.X. X.X.X.X.X.X.X.X. X...X...X.......", "Mi reino, mi aliento": "1000 1000 1010 1000"},
    "timbales": {"La Reina entra": "7000 1010 7000 1177", "Obertura": "X......xX....... X.......X......x ........X......x X......x........ X......xX....... X...X........xxx X...X...X......x X......xX.......", "Arrodíllate": "1000 1000 1000 000i 1000 1h1h 1111 X..X..X.........", "Me han roto la corona": "1010 1010 1010 1111 A400 A400 1111 X..X..X.X...xxxx",
                 "Necesita aire": ". . . 0077 9090 9090 7777 7700", "Nadie podrá respirar": "7000 7000 7000 7000 1010 1010 1111 7710", "Mi reino, mi aliento": "1000 1000 7000 1000"},
    "caja_militar": {"La Reina entra": "00KK 0000 00KK 0077", "Obertura": "....X.......X..x ....X......xX... ..X...X.....X... ....X.....X...X. ....X.......X..x ......X.....xxxx ..X...X.....X... ....X.....XxXxXx", "Arrodíllate": "0101 0101 0101 01ii 0101 0101 0b0b .", "Fuga": "..X...X...X...X. ....X..x....X.XX ..X..X....X..X.. ....X.X...X.X..X ....X.......XXXX ..X...X..X..X..X x.x.x.x.x.x.x.x. ........XXXXXX..", "Me han roto la corona": "....X.......X... ....X..x..X.X... ....X.......X.xx ..X...X...X...XX ....X..X....X..X ..X..X..X..X..X. x.x.X.x.x.x.X.x. ........XXXXXXXX", "Nadie podrá respirar": "..X...X...X...X. ....X..x....X.XX ..X..X....X..X.. ....X.X...X.X..X ....X..X..X.X... ..X.X...X..X..X. xxxxXxxxxxxxXxxx XXXXXXXX........", "Necesita aire": ". . . . . . 7777 7700", "Mi reino, mi aliento": "0001 . . ."},
    "tos": {"Arrodíllate": ". . . . . . . X..X..X.........", "Cof, cof, cof": ". ..........X.X.X. . ..........X.X.X. . ......X.X.X..... . ..........X.X.X.", "Fuga": "XXX............. ........XXX..... . XXX............. ........XXX..... . . XXX.............", "Me han roto la corona": ". . . 0001 . . . X..X..X.........", "Nadie podrá respirar": "XXX.....XXX..... . XXX............. ........XXX..... . XXX............. . XXX.XXX.........", "Obertura": ". . . . . . . ........X.X.X...", "Mi reino, mi aliento": ". . ........X.X.X... .", "Necesita aire": ". ........X.X..... . ........X.X.X... . . . ."},
    "válvulas": {"Obertura": "5555 . 5555 . 5555 . 5555 .", "Cof, cof, cof": "5050 . 5050 . 5050 . 5555 .", "Fuga": "aaaa . . bcbc . aaaa . .", "Me han roto la corona": "5555 5555 5555 . 5555 5555 . ."}, "platos_mano": {"La Reina entra": "1000 . 1000 .", "Obertura": "1000 . . 1000 . . . .", "Arrodíllate": "1000 . . 1000 . 0010 . 1000", "Me han roto la corona": "1010 1000 1010 0010 1010 1000 . 1000", "Nadie podrá respirar": "1000 1000 1000 1000 1010 1010 1000 0010", "Fuga": "1000 . . . 1000 . . ."},
    "charles": {"Fuga": ". 5555 aaaa . 5555 . . .", "Nadie podrá respirar": "aaaa . 5555 . aaaa . 7777 .", "Me han roto la corona": ". . . aaaa . . 7777 ."}, "bocanadas": {"Cof, cof, cof": "0010 . 0010 . 0010 . 0101 .", "Necesita aire": "0010 0000 0010 . 0101 0101 . .", "Arrodíllate": "0010 0010 . . 0010 . . ."},
    "taiko:tambores de la corte": {"Me han roto la corona": "1000 1000 1000 1010 1000 1000 1010 X..X..X.X.......", "Nadie podrá respirar": "1000 1000 1000 1000 1010 1010 1111 1110", "Arrodíllate": "1000 1000 1000 1000 1000 1000 1010 X..X..X.........", "Obertura": "1000 . 0010 . 1000 . 0010 ."},
}, timbales={"tonos": ("R",)})

PELEA = ("Me han roto la corona", "Nadie podrá respirar")      # ahí el bajo de corte se vuelve máquina

FICHA = jefe(
    nombre="Respiratorio_TosFerina", titulo="Nadie respira sin mi permiso", idea="una reina con obertura de corte, trompetas y timbales, a la que la tos le parte todas las frases", bpm=126, tonica=0, escala=ESCALA, forma=FORMA, tema=TEMA,
    protagonistas=(
        voz("trompetas", "trompeta", tema("La Reina entra", "Obertura", "Me han roto la corona", "Nadie podrá respirar", "Mi reino, mi aliento"), tema=True, suelta=0.82), voz("trompas", "trompa", tema("Arrodíllate"), tema=True), voz("trompas", "trombon", tema("Arrodíllate"), g=0.6),
        voz("clarinete", "clarinete", tema("Cof, cof, cof"), tema=True), voz("violines", "cuerdas cortas", tema("Fuga"), tema=True, vel=0.92, puerta=0.8), voz("violines", "clarinetes", tema("Fuga"), g=0.55), voz("flauta", "flauta", tema("Necesita aire"), tema=True),
        voz("la corte", "clarinetes", escrito(RESPUESTA), vel=0.88), voz("coro", "coro", escrito(CORO), vel=0.9),
        bajo("contrabajos", "contrabajos", {k: v for k, v in BAJO.items() if k not in PELEA}, 31, ESCALA, vel=0.92, puerta=0.82), bajo("bajo que rueda", "bajo que rueda", {k: BAJO[k] for k in PELEA}, 31, ESCALA, vel=0.9, puerta=0.9), bajo("tuba", "tuba", {k: BAJO[k] for k in ("La Reina entra", "Obertura", "Cof, cof, cof", "Me han roto la corona", "Mi reino, mi aliento")}, 31, ESCALA, puerta=0.85),
        bajo("sub", "sub", {k: BAJO[k] for k in ("Arrodíllate", "Me han roto la corona", "Nadie podrá respirar", "Necesita aire")}, 31, ESCALA),
    ),
    secundarios=(
        acordes("cuerdas", "cuerdas", {"Obertura": figura("*------**------*", "*-----*-*-------", v=0.62), "Arrodíllate": figura("........*-------", "*-------........", v=0.6), "Me han roto la corona": figura("*------**------*", "*------**---*---", v=0.72), "Nadie podrá respirar": figura("*---*---*---*---", v=0.7), "Mi reino, mi aliento": figura("*-------........", v=0.55), "La Reina entra": figura("*-------........", "*---*---*---*---", v=0.62)}, entre=(55, 74), abre=0.5),
        acordes("pellizco de corte", "cuerdas cortas", {"Cof, cof, cof": figura("0.1.2.1.0.1.2.1.", "0...1...........", "..0.1...2.1.....", "0.1.2.1.........", "0..1..2..1..0...", "2.1.0...........", "................", "*...*...........", v=0.64), "Fuga": figura("*...*...*...*...", "................", "..*...*...*...*.", "*..*..*.........", "................", "*...*...*...*...", "................", v=0.62), "Necesita aire": figura("................", "................", "0...1...2...1...", "................", "0.1.2.1.0.1.2.1.", "0.1.2.1.0.1.2.1.", "0121012101210121", "01210121........", v=0.62), "Arrodíllate": figura("0.1.2.1.........", "........2.1.0.1.", v=0.6)}, entre=(58, 76), abre=0.45),
        acordes("arpegio", "arpegiador", {"Fuga": figura("................", "0120120120120120", "................", "2102102102102102", v=0.6), "Me han roto la corona": figura("0.1.2.0.1.2.0.1.", "................", "2.1.0.2.1.0.2.1.", v=0.6), "Nadie podrá respirar": figura("0121012101210121", "................", "2101210121012101", v=0.62), "Obertura": figura("........0.1.2.1.", "................", v=0.55)}, entre=(64, 82), abre=0.5),
        voz("metales", "trombones", escrito(METAL), vel=0.9, puerta=0.78),
    ),
    percusion=RITMO, motivo=Motivo((0, 7, 8, 15), (7, 1, 7, 1), "R! R 3! 2"),
    ambiente=(
        capa_de_fondo("una garganta de piedra", "pecho", lambda c: ir.corrientes(c.p.n, 13, 9), 0.6),
        pasan("el salón del trono", "lejos", {
            "La Reina entra": "0.0 estandarte .7 -.5 | 1.8 armadura .6 .4 | 2.0 estandarte .7 .5", "Obertura": "1.12 armadura .5 -.5 | 3.12 estandarte .5 .5 | 5.8 armadura .5 .5", "Arrodíllate": "0.12 armadura .7 -.5 | 1.12 armadura .7 .5 | 4.12 armadura .7 -.5 | 7.8 ahogo .6 0", "Cof, cof, cof": "1.10 tos .6 -.4 | 3.10 tos .6 .4 | 5.6 tos .6 0 | 7.8 ahogo .6 .3",
            "Fuga": "3.12 aire .5 .5 | 7.12 aire .5 -.5", "Me han roto la corona": "0.0 espada .5 .6 | 4.0 espada .5 -.6", "Necesita aire": "0.8 ahogo .9 0 | 1.8 tos .7 -.4 | 2.0 latido .8 0 | 3.4 tos .7 .4 | 3.8 ahogo .9 0 | 4.8 latido .8 0 | 5.8 latido .9 0", "Nadie podrá respirar": "3.8 ahogo .5 0", "Mi reino, mi aliento": "1.8 estandarte .6 .4 | 2.8 tos .7 0 | 3.4 ahogo .8 0"}),
        *bateria({"caja_militar:guardia lejana": {"La Reina entra": "7000 0077 7000 7777", "Obertura": "9009 9009 a009 9009 9009 9900 a0a0 9000", "Arrodíllate": "9009 9009 9099 9077 9009 9099 9999 9000", "Cof, cof, cof": "9090 0900 9090 0900 9090 9000 9999 9000", "Fuga": "5555 5555 aaaa 5555 5555 aaaa 7777 9900", "Me han roto la corona": "a5a5 a5a5 a5a5 7777 a5a5 a5a5 7777 9000", "Necesita aire": "9000 0009 9000 0099 9090 9090 7777 9900", "Nadie podrá respirar": "7a7a 7a7a 7a7a 7a7a a5a5 a5a5 7777 9900", "Mi reino, mi aliento": "9009 9000 9090 9000"}}),
    ),
    climax=llegadas({
        "La Reina entra": "plato 8 .3 > hondo:24 .42 + timbal:36 .5 + platos .45", "Obertura": "timbal 14 .39 > hondo:24 .41 + platos .43 + timbal:36 .43", "Arrodíllate": "plato 10 .35 > hondo:24 .45 + platos .4", "Cof, cof, cof": "- > hondo:27 .38", "Fuga": "plato 8 .32 > hondo:24 .42 + timbal:36 .4",
        "Me han roto la corona": "timbal 16 .5 > hondo:24 .56 + platos .55 + lamina .35 + tos .5 > caja_militar x...x...x.x.xxxx .4", "Necesita aire": "- > hondo:29 .45 + plato .35", "Nadie podrá respirar": "ahogo 16 .42 > hondo:24 .46 + tos .5", "Mi reino, mi aliento": "- > hondo:24 .45 + platos .35 + timbal:36 .4"}),
    mesa_="""
        M trompetas 0 trompeta tema hueco=240-13000 eco=-23
        M trompas 0 trompa tema hueco=140-6500
        M clarinete 0 clarinete tema eco=-20
        M violines 0 cuerdas tema hueco=240-12500 ancho=1.1 sala=-14
        M flauta 0 flauta tema eco=-15
        M la_corte -4.5 clarinete pan=.35 cede=3
        M coro -4 coro hueco=170-8500 cede=2
        B contrabajos 0 contrabajo hueco=48-4200
        B bajo_que_rueda 0 bajo hueco=40-3400
        B tuba -4 tuba
        B sub -4 sub
        R cuerdas -5 cuerdas hueco=180-9500 cede=3
        R pellizco_de_corte -5 marcato
        R arpegio -7.5 arpegio
        C metales -.5 trombon hueco=95-6800 pan=-.12 cede=4 ancho=1.2
        C tambores_de_la_corte -1 tambor hueco=40-5000
        C llegadas -2 llegadas pico=12
        P charles -9.5 agudos hueco=3500-13500 pan=.25
        P platos_mano -2.5 platos hueco=450-13500 pico=13
        A pecho -8 textura hueco=220-9500
        A lejos -3.5 lejos sala=-6
        A guardia_lejana -8 golpes_lejanos hueco=250-9000 sala=-5
    """,
    espacio=Espacio(salas={A: (3.2, 6000), R: (2.2, 6500), M: (2.0, 7500), B: (0.4, 1500), P: (1.0, 8000), C: (1.7, 6500)}, resonancias=((262, 0.3, 1), (523, 0.25, 1)), eco=4, bombeo=0.11),
    cortes={("Obertura", 7): "############....", ("Fuga", 7): "############....", ("Me han roto la corona", 7): "############....", ("Nadie podrá respirar", 7): "##############.."},
)
