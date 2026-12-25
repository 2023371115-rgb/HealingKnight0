"""
LA COLONIA DE PROTEUS, EL ARQUITECTO (Riñón): ¡NO SON CRISTALES! ¡SON ARTE! (126 BPM, Re mayor). 64 compases, 2 min 2 s.

Una bacteria que levanta cristales y se cree artista. Toca como un maestro barroco: su tema es un plano simétrico, la segunda mitad es la
primera leída al revés, y la armonía también. Cada sección construye un piso: campanas de vidrio, luego los violines contestan en otra altura,
luego las copas lo llevan al doble de lento mientras los demás corren. Hay un cristal mal puesto, la baba que lo pega todo, y la catedral.
"""
import instrumentos_mundos as im
from forma_mundos import Motivo, Seccion, escrito, tema
from mesa_mundos import Espacio
from compositor_v7 import A, B, C, M, P, R
from taller import figura
from taller_jefes import acordes, bajo, bateria, capa_de_fondo, jefe, llegadas, partitura, pasan, voz

ESCALA = {2, 4, 6, 7, 9, 11, 1, 5, 10, 0, 8}
FORMA = (
    Seccion("Los planos", "Intro", 4, "D G A D", fuerza=(0.84, 0.94)),
    Seccion("Primer piso", "A", 8, "D Bm G A A G Bm D", fuerza=(0.92, 0.95)),
    Seccion("Segundo piso", "A", 8, "A F#m D E E D F#m A", fuerza=(0.93, 0.97)),
    Seccion("Tercer piso", "A", 8, "Bm G Em F# F# Em G Bm", fuerza=(0.94, 0.98)),
    Seccion("¡Son arte!", "Clímax", 8, "D A Bm G G Bm A D", fuerza=(1.0,)),
    Seccion("Un cristal mal puesto", "B", 8, "Dm Bb Gm A7 A7 Gm Bb A7", fuerza=(0.89, 0.95)),
    Seccion("La baba que lo pega", "B", 8, "Dm Dm C C Bb Bb A A", fuerza=(0.88, 1.0), pausa=(7, 8, 16)),
    Seccion("La catedral", "Clímax", 8, "D Bm G A D F#m G,A D", fuerza=(1.0,)),
    Seccion("Se hizo piedras", "Resolución", 4, "D Bm A D", fuerza=(0.92, 0.84)),
)

TEMA = partitura({
    "Los planos": "D5/2! r/2 F#5/2! r/2 A5/2! r/6 | r/8 G5/2! r/2 B5/2! r/2 | A5/1! G5/1 E5/1 C#5/1 r/12 | D5/2! r/2 F#5/2! r/2 A5/2! F#5/2 D5/4",
    "Primer piso": "A5/2! G5/1 F#5/1 E5/2! F#5/2 D5/2! F#5/2 A5/2! D6/2 | B5/2! A5/1 G5/1 F#5/2! D5/2 B4/2! D5/2 F#5/4! | G5/2! F#5/1 E5/1 D5/2! B4/2 G4/2! B4/2 D5/4! | E5/2! G5/2 F#5/2! E5/2 C#5/2! E5/2 A4/4!"
                   " | A4/4! E5/2 C#5/2! E5/2 F#5/2! G5/2 E5/2! | D5/4! B4/2 G4/2! B4/2 D5/2! E5/1 F#5/1 G5/2! | F#5/4! D5/2 B4/2! D5/2 F#5/2! G5/1 A5/1 B5/2! | D6/2! A5/2 F#5/2! D5/2 F#5/2! E5/2 F#5/1! G5/1 A5/2!",
    "Segundo piso": "E5/2! D5/1 C#5/1 B4/2! C#5/2 A4/2! C#5/2 E5/2! A5/2 | F#5/2! E5/1 D5/1 C#5/2! A4/2 F#4/2! A4/2 C#5/4! | D5/2! E5/1 F#5/1 A5/2! F#5/2 D5/2! F#5/2 A5/4! | G#5/2! F#5/2 E5/2! D5/2 B4/2! G#4/2 E4/4!"
                    " | E4/2! F#4/1 G#4/1 B4/2! E5/2 G#5/2! F#5/2 E5/2! B4/2 | F#5/3! D5/3! A4/2! D5/2! F#5/2 A5/4! | A5/2! G#5/2 F#5/2! C#5/2 A4/2! C#5/2 F#5/4! | E5/2! C#5/2 A4/2! C#5/2 E5/4! r/4",
    "Tercer piso": "F#5/4! E5/2 D5/2 C#5/4! D5/4 | B4/4! D5/4 G5/4! B5/4 | E5/4! D5/2 C#5/2 B4/4! G4/4 | A#4/4! C#5/4 F#5/8! | F#5/8! E5/4! C#5/4 | B4/4! G4/4 B4/4! E5/4 | D5/4! G5/4 B5/4! D6/4 | D6/4! C#6/2 B5/2 F#5/4! r/4",
    "¡Son arte!": "D6/2! C#6/1 B5/1 A5/2! F#5/2 D5/1! F#5/1 A5/1 D6/1 F#6/4! | E6/2! C#6/2 A5/2! C#6/2 E6/1! D6/1 C#6/1 B5/1 A5/4! | D6/2! F#5/2 B5/2! D6/2 F#6/1! E6/1 D6/1 C#6/1 B5/4! | B5/2! G5/2 D5/2! G5/2 B5/1! C#6/1 D6/1 E6/1 D6/4!"
                  " | D6/4! E6/1 D6/1 C#6/1 B5/1 G5/2! B5/2 D5/2! G5/2 | B5/4! D6/1 C#6/1 B5/1 C#6/1 D6/2! F#5/2 B5/2! D6/2 | E6/4! D6/1 C#6/1 B5/1 A5/1 C#6/2! E6/2 A5/2! C#6/2 | D6/3! A5/3! F#5/2! D5/4! r/4",
    "Un cristal mal puesto": "A5/2! G5/1 F5/1 r/4 A5/2! G5/1 F5/1 r/4 | D6/2! C6/1 Bb5/1 r/2 F5/2! r/4 D5/4 | Bb5/2! A5/1 G5/1 r/6 D5/2! G5/2 Bb5/2 | C#6/2! r/2 E5/2! r/2 G5/2! r/2 A5/2 r/2"
                             " | C#5/3! E5/3! G5/2! A5/1! r/3 C#6/4! | D6/3! Bb5/3! G5/2! r/4 Bb5/4 | F5/1! Bb5/1 D6/1 F6/1 r/4 D6/1! Bb5/1 F5/1 D5/1 r/4 | C#5/1! E5/1 G5/1 A5/1 C#6/2! E6/2 r/8",
    "La baba que lo pega": "A4/6!^ G#4/2^ A4/4^ F4/4 | D4/6!^ E4/2^ F4/8 | G4/6!^ F#4/2^ G4/4^ E4/4 | C4/6!^ D4/2^ E4/8 | F4/6!^ E4/2^ F4/4^ Bb4/4 | D5/6!^ C5/2^ Bb4/8 | E4/2! A4/2 C#5/2! E5/2 A5/2! E5/2 C#5/2! A4/2 | C#5/2! E5/2 A5/2! r/10",
    "La catedral": "D5/4! F#5/4 A5/6!^ G5/2 | F#5/4! D5/4 B4/4! F#5/4 | G5/4! B5/4 D6/6!^ C#6/2 | C#6/4! A5/4 E5/8! | F#5/2! G5/2 A5/4! D6/4! A5/4 | C#6/4! A5/4 F#5/4! C#5/4 | B5/4! D6/4 C#6/4! E5/4 | D5/2! F#5/2 A5/2! F#5/2 D6/4! r/4",
    "Se hizo piedras": "A5/2! G5/1 F#5/1 E5/2 D5/2 r/8 | r/8 B5/2! A5/1 G5/1 F#5/2 D5/2 | E5/4! C#5/4 A4/8 | D5/2! r/2 F#5/2! r/2 A5/2! r/6",
})
OTRO_PISO = partitura({   # el contrapunto de vidrio
    "Segundo piso": "r/2 C#6/2! A5/2 r/2 E5/2! A5/2 C#6/4 | A5/4! r/2 F#5/2! C#6/4 A5/4 | r/2 A5/2! F#5/2 r/2 A5/2! D6/2 F#6/4 | E6/4! B5/2 G#5/2 E5/4! r/4 | B5/4! G#5/4 r/2 B5/2! E6/4 | r/2 D6/2! A5/2 F#5/2 D5/4! r/4 | C#6/4! A5/4 F#5/2! A5/2 C#6/4 | A5/2! E5/2 C#6/2! A5/2 E6/4! r/4",
    "La catedral": "D6/1! F#6/1 D6/1 A5/1 F#5/1! A5/1 D6/1 A5/1 D6/1! F#6/1 D6/1 A5/1 F#5/2! A5/2 | B5/1! D6/1 F#6/1 D6/1 B5/1! F#5/1 D5/1 F#5/1 B5/1! D6/1 F#6/1 D6/1 B5/2! F#5/2 | D6/1! B5/1 G5/1 B5/1 D6/1! G6/1 D6/1 B5/1 G5/1! B5/1 D6/1 B5/1 G5/2! D6/2 | E6/1! C#6/1 A5/1 C#6/1 E6/1! A6/1 E6/1 C#6/1 A5/1! C#6/1 E6/1 C#6/1 A5/2! E6/2"
                   " | F#6/1! D6/1 A5/1 D6/1 F#6/1! A6/1 F#6/1 D6/1 A5/1! D6/1 F#6/1 D6/1 A5/2! F#6/2 | F#6/1! C#6/1 A5/1 C#6/1 F#6/1! A6/1 F#6/1 C#6/1 A5/1! C#6/1 F#6/1 C#6/1 A5/2! C#6/2 | D6/1! B5/1 G5/1 B5/1 D6/1! G6/1 D6/1 B5/1 E6/1! C#6/1 A5/1 C#6/1 E6/1! A6/1 E6/1 C#6/1 | D6/1! A5/1 F#5/1 A5/1 D6/1! F#6/1 A6/1 F#6/1 D6/4! r/4"})
CORREN = partitura({   # los violines que corren y contestan
    "Tercer piso": "B4/1! D5/1 F#5/1 D5/1 B4/1! F#4/1 B4/1 D5/1 F#5/1! D5/1 B4/1 D5/1 F#4/2! B4/2 | G4/1! B4/1 D5/1 B4/1 G4/1! B4/1 D5/1 G5/1 D5/1! B4/1 G4/1 B4/1 D5/2! G5/2 | E5/1! G5/1 E5/1 B4/1 G4/1! B4/1 E5/1 B4/1 G4/1! B4/1 E5/1 G5/1 E5/2! B4/2 | F#5/1! C#5/1 A#4/1 C#5/1 F#5/1! A#5/1 F#5/1 C#5/1 A#4/1! C#5/1 F#5/1 C#5/1 A#4/2! F#4/2"
                    " | F#4/1! A#4/1 C#5/1 A#4/1 F#4/1! A#4/1 C#5/1 E5/1 F#5/1! E5/1 C#5/1 A#4/1 C#5/2! F#5/2 | G5/1! E5/1 B4/1 E5/1 G5/1! B5/1 G5/1 E5/1 B4/1! E5/1 G5/1 E5/1 B4/2! G4/2 | B4/1! G4/1 D4/1 G4/1 B4/1! D5/1 G5/1 D5/1 B4/1! D5/1 G5/1 B5/1 G5/2! D5/2 | F#5/1! D5/1 B4/1 D5/1 F#5/1! B5/1 F#5/1 D5/1 B4/4! r/4",
    "¡Son arte!": "r/8 A4/2! G4/1 F#4/1 E4/2 F#4/2 | r/8 C#5/2! B4/1 A4/1 E5/2 C#5/2 | r/8 B4/2! A4/1 G4/1 F#4/2 D5/2 | r/8 G5/2! F#5/1 E5/1 D5/2 B4/2 | B4/4! G4/4 D5/2! C#5/1 B4/1 D5/2 G5/2 | F#5/4! D5/4 B4/2! C#5/1 D5/1 F#5/2 D5/2 | C#5/4! E5/4 A4/2! B4/1 C#5/1 E5/2 A5/2 | F#5/3! D5/3! A4/2! F#4/4! r/4",
    "Un cristal mal puesto": "D5/6! r/2 A4/6! r/2 | Bb4/6! r/2 F4/6! r/2 | G4/6! r/2 D5/6! r/2 | r/2 A4/2! r/2 C#5/2! r/2 E5/2! r/2 A4/2 | r/2 A4/2! r/2 C#5/2! r/2 E5/2! r/2 G4/2 | G4/6! r/2 D5/6! r/2 | D5/4! Bb4/4! F4/4! Bb4/4! | A4/4! C#5/4! r/8"})
METALES = partitura({"La catedral": "F#4/8! D4/8 | D4/8! B3/8 | D4/8! G4/8 | E4/8! C#4/8 | A4/8! F#4/8 | F#4/8! A4/8 | G4/8! A4/8 | F#4/4! A4/4 F#4/4! r/4", "La baba que lo pega": "r/16 | r/16 | r/16 | r/16 | Bb2/8!^ D3/8 | D3/8!^ F3/8 | A2/4! C#3/4 E3/4! A3/4 | E3/4! A3/2 r/10",
                     "¡Son arte!": "D4/4! A3/4 F#4/4! r/4 | A3/4! C#4/4 E4/4! r/4 | B3/4! D4/4 F#4/4! r/4 | G3/4! B3/4 D4/4! r/4 | G4/4! D4/4 B3/4! D4/4 | F#4/4! D4/4 B3/4! D4/4 | E4/4! C#4/4 A3/4! C#4/4 | D4/3! F#4/3! A4/2! D4/4! r/4"})
GRAVES = partitura({   # Combate: los golpes de obra, con cuernos y chelos cortos
    "Los planos": "D3/2! r/6 A2/2! r/6 | G2/2! r/6 D3/2! r/6 | A2/2! r/2 E3/2! r/2 A2/2! r/6 | D3/2! r/2 A2/2! r/2 D3/2! r/6", "Primer piso": "D3/2! r/2 D3/2 r/2 A2/2! r/2 D3/2 r/2 | B2/2! r/2 B2/2 r/2 F#3/2! r/2 D3/2 r/2 | G2/2! r/2 G2/2 r/2 D3/2! r/2 B2/2 r/2 | A2/2! r/2 E3/2 r/2 C#3/2! r/2 A2/2 r/2 | A2/2! r/4 A2/2! r/4 C#3/2! E3/2 | G2/2! r/4 G2/2! r/4 B2/2! D3/2 | B2/2! r/4 B2/2! r/4 D3/2! F#3/2 | D3/2! r/2 A2/2! r/2 D3/2! F#3/2 A3/4!",
    "Segundo piso": "A2/2! r/2 A2/1! A2/1 r/2 E3/2! r/2 C#3/4 | F#2/2! r/2 F#2/1! F#2/1 r/2 C#3/2! r/2 A2/4 | D3/2! r/2 D3/1! D3/1 r/2 A2/2! r/2 F#3/4 | E3/2! r/2 B2/2! r/2 G#2/2! B2/2 E3/4! | E3/1! E3/1 r/2 E3/1! E3/1 r/2 G#3/2! E3/2 B2/4 | D3/1! D3/1 r/2 D3/1! D3/1 r/2 F#3/2! D3/2 A2/4 | F#2/1! F#2/1 r/2 F#2/1! F#2/1 r/2 A2/2! C#3/2 F#3/4 | A2/2! C#3/2 E3/2! C#3/2 A2/4! r/4",
    "Tercer piso": "B2/2! B2/1 B2/1 r/4 F#3/2! F#3/1 F#3/1 r/4 | G2/2! G2/1 G2/1 r/4 D3/2! D3/1 D3/1 r/4 | E3/2! E3/1 E3/1 r/4 B2/2! B2/1 B2/1 r/4 | F#2/3! C#3/3! A#2/2! F#3/8! | F#3/2! F#3/1 F#3/1 C#3/2! r/2 A#2/2! A#2/1 A#2/1 F#2/4 | E3/2! E3/1 E3/1 B2/2! r/2 G2/2! G2/1 G2/1 E3/4 | G2/3! D3/3! B2/2! G3/8! | B2/2! D3/2 F#3/2! D3/2 B2/4! r/4",
    "¡Son arte!": "D3/2! D3/1 D3/1 F#3/2! D3/2 A3/2! F#3/2 D3/4! | A2/2! A2/1 A2/1 C#3/2! A2/2 E3/2! C#3/2 A2/4! | B2/2! B2/1 B2/1 D3/2! B2/2 F#3/2! D3/2 B2/4! | G2/2! G2/1 G2/1 B2/2! G2/2 D3/2! B2/2 G2/4! | G2/3! B2/3! D3/2! G3/3! D3/3! B2/2 | B2/3! D3/3! F#3/2! B3/3! F#3/3! D3/2 | A2/2! C#3/2 E3/2! A3/2 E3/2! C#3/2 A2/2! E3/2 | D3/3! A3/3! F#3/2! D3/4! r/4",
    "Un cristal mal puesto": "D3/2! r/6 D3/2! r/6 | Bb2/2! r/6 Bb2/2! r/6 | G2/2! r/6 G2/2! r/6 | A2/1! r/3 A2/1! r/3 C#3/1! r/3 E3/1! r/3 | A2/3! A2/3! A2/2! r/4 E3/4! | G2/3! G2/3! G2/2! r/4 D3/4! | Bb2/2! r/2 D3/2! r/2 F3/2! r/2 Bb3/2! r/2 | A2/1! A2/1 A2/1 A2/1 C#3/2! E3/2 r/8", "La baba que lo pega": "D3/3! r/13 | r/8 D3/3! r/5 | C3/3! r/13 | r/8 C3/3! r/5 | Bb2/3! r/5 F3/3! r/5 | Bb2/3! r/5 D3/3! r/5 | A2/2! A2/2 C#3/2! C#3/2 E3/2! E3/2 A3/2! A3/2 | A3/2! C#4/2 E4/2! r/10",
    "La catedral": "D3/4! A3/4 F#3/4! D3/4 | B2/4! F#3/4 D3/4! B2/4 | G2/4! D3/4 B2/4! G3/4 | A2/4! E3/4 C#3/4! A3/4 | D3/2! D3/2 A3/2! D3/2 F#3/2! D3/2 A2/4! | F#2/2! F#2/2 C#3/2! F#2/2 A2/2! F#2/2 C#3/4! | G2/4! D3/4! A2/4! E3/4! | D3/2! A2/2 F#3/2! A2/2 D3/4! r/4", "Se hizo piedras": "D3/2! r/14 | B2/2! r/14 | A2/2! r/6 E3/2! r/6 | D3/2! r/14"})

BAJO = {
    "Los planos": "R...R...V...V... R...R...V...T... R...T...V...S... R...V...R...l...", "Primer piso": "R.v.T.r.V.t.R.v. R.v.T.r.V.t.R.f. R.v.T.r.V.x.V.t. R.f.T.v.R.v.S.v. R.v.S.v.R.t.F.r. R.t.V.x.V.t.R.v. R.f.T.v.R.t.V.r. R.v.T.r.V...R...", "Segundo piso": "R.f.T.c.V.t.R.v. R.f.T.c.V.t.R.l. R.f.T.c.V.x.V.t. R.v.T.r.V.s.V.t. R.t.V.o.V.t.R.l. R.t.V.o.V.t.R.v. R.f.T.r.V.t.C.f. R.v.T.r.R.......",
    "Tercer piso": "R...V...T...R... R...V...T...V... R...V...T...R... R.t.V.o.V.t.R... R...V...S...V... R...V...T...R... R...V...T...V... R.t.V.t.R.......", "¡Son arte!": "RrrrVvvvOoooVvvv RrrrVvvvOoooVvvv RrrrVvvvOoooVvvv RrrrTtttVvvvOooo R.o.V.o.T.o.V.o. R.o.V.o.T.o.V.o. R.t.V.t.R.t.S.t. R..V..O.R.......",
    "Un cristal mal puesto": "R.......R....... R.......R.....v. R.......R....... R...V...T...S... R..R..R.....V... R..R..R.....V... R...T...V...O... RrrrV.S.........", "La baba que lo pega": "R-------------V- R-------V------- R-------------V- R-------V------- R-------V---T--- R-------V---T--- R-T-V-T-R-T-V-S- O-----..........", "La catedral": "R---V---T---R--- R---V---T---R--- R---V---T---V--- R---V---T---S--- R.r.V.v.T.t.R.r. R.r.V.v.T.t.R.r. R.v.T.v.R.v.T.v. R.v.O.v.R.......", "Se hizo piedras": "R-------V------- R-------V------- R---T---V---S--- R-------........",
}
RITMO = bateria({
    "sumergido": {"Los planos": "X............... X............... X.......X....... X...X...X.......", "Primer piso": "X.......X.X..... X.......X....... X.......X.X..... X.....X.X....... X..x....X.X..... X..x....X....... X..x....X.X..... X...X...X...X...", "Segundo piso": "X..x..X.X....... X..x..X.X.....x. X..x..X.X....... X...X...X..X..X. X..x..X.X...x... X..x..X.X...x... X..x..X.X..x.... X...X...X.......", "Tercer piso": "X...x...X...x... X...x...X..xx... X...x...X...x... X..X..X.X....... X...x...X...x.x. X...x...X..xx... X..X..X.X....... X...X...X.......",
                  "¡Son arte!": "X...X...X...X... X...X...X...X.X. X...X...X...X... X...X.X.X...X.X. X..X..X.X..X..X. X..X..X.X..X..X. X.X.X.X.X.X.X.X. X..X..X.X.......", "Un cristal mal puesto": "X.......X....... X.......X....x.. X.......X....... X...X...X...X... X..X..X......... X..X..X....X.... X...X...X...X... XxxxX.X.........", "La baba que lo pega": "X............... ........X....... X............... ........X..x.... X.......X....... X.......X...X... X.X.X.X.X.X.X.X. X...............", "La catedral": "X...X...X...X... X...X...X...X.X. X...X...X...X... X...X...X..XX.X. X.X.X...X.X.X... X.X.X...X.X.X.X. X...X.X.X...X.X. X.X.X.X.X.......", "Se hizo piedras": "X............... X............... X.......X....... X..............."},
    "agua": {"Primer piso": "....X..x....X... ....X..x....X.xx ....X..x....X... ....X.xX.xX.xXxx .xX..xX..xX..xX. .xX..xX..xX..xXx .xX..xX..xX..xX. ....X...XxXxXXXX", "Segundo piso": "..x.X..x..x.X..x ..x.X..x..x.X.xx ..x.X..x..x.X..x .xXx.xXx.xXx.xXx ..xXx..x..xXx..x ..xXx..x..xXx..x ..x.X..x..x.X.xx ........XxXxXXXX", "Tercer piso": "....X.......X..x ....X.....x.X..x ....X.......X.xx ....X..X..X.XXXX ....X.......X..x ....X.....x.X..x ....X..X..X.X.xx ........XXXXXXXX", "¡Son arte!": "..X...X...X...X. ..X...X...X..xXx ..X...X...X...X. ..X..xX...X.xXXX .x.xX.x..x.xX.x. .x.xX.x..x.xX.xx .X.X.X.X.X.X.X.X ....X...XXXXXXXX",
             "La baba que lo pega": ". . . . ..x...x...x...x. ..x...x...x...x. xXxXxXxXxXxXxXxX XxXxXX..........", "La catedral": "..x.X..x..x.X..x ..x.X..x..x.X.xX ..x.X..x..x.X..x ..x.X.xX.xX.XxXX .X.X..X..X.X..X. .X.X..X..X.X..XX ..X..X.X..X..X.X ........XXXXXXXX", "Un cristal mal puesto": "....X.......X... ......X.X.....X. ....X.....X..... .X...X...X...X.. ...X..X..X..X... ...X..X.....X.X. .X.X.X.X.X.X.X.X ......XX........"},
    "cincel": {"Los planos": "x...x...x...x... x...x...x...x... x.x.x.x.x.x.x.x. x...x...x...x...", "Primer piso": "X..x..x.X..x..x. . X..x..x.X..x..x. . X.x..x..X.x..x.. . X.x..x..X.x..x.. .", "Segundo piso": ". X.x..x.xX.x..x.. . X.x..x.xX.x..x.. . x..X..x.x..X..x. . .", "Tercer piso": "X...X...X...X... X...X...X...X.X. X...X...X...X... . X.X...X.X.X...X. X.X...X.X.X...X. . .", "¡Son arte!": "X.xxX.xxX.xxX.xx X.xxX.xxX.xxX.xx X.xxX.xxX.xxX.xx . X.x.X.x.X.x.X.x. X.x.X.x.X.x.X.x. . .", "Un cristal mal puesto": "X.xx....X.xx.... X.xx..X.....X... X.xx......X.X.X. X...X...X...X... X..X..X.X...X... X..X..X.....X... XXXX....XXXX.... XXXXX.X.........", "La catedral": "X...X...X...X... . X...X...X...X... . X.x.X.x.X.x.X.x. X.x.X.x.X.x.X.x. XxXxXxXxXxXxXxXx .", "Se hizo piedras": ". ....x.......x... . ."},
    "aros": {"Primer piso": ". xxxxxxxxxxxxxxxx . x.x.x.x.x.x.x.x. . xxxxxxxxxxxxxxxx . .", "Segundo piso": "x.xxx.xxx.xxx.xx . x.xxx.xxx.xxx.xx . x.xxx.xxx.xxx.xx . x.x.x.x.x.x.x.x. .", "Tercer piso": "xxx.xxx.xxx.xxx. . xxx.xxx.xxx.xxx. x..x..x.x..x..x. xxx.xxx.xxx.xxx. . x..x..x.x..x..x. .", "¡Son arte!": "xxxxxxxxxxxxxxxx . xxxxxxxxxxxxxxxx xxxxxxxxxxxxxxxx x.xxx.xxx.xxx.xx x.xxx.xxx.xxx.xx xxxxxxxxxxxxxxxx .", "La catedral": ". xxxxxxxxxxxxxxxx . xxxxxxxxxxxxxxxx xxxxxxxxxxxxxxxx xxxxxxxxxxxxxxxx . .", "Los planos": "x.x.x.x.x.x.x.x. . xxxxxxxxxxxxxxxx x.x.x.x.x.x.x.x."},
    "taiko": {"¡Son arte!": "1000 1000 1000 1000 1000 1000 1010 A200", "La catedral": "1000 1000 1000 1000 1010 1010 1010 1010", "Tercer piso": "1000 . 1000 . 1000 . 1000 .", "La baba que lo pega": "1000 . 1000 . 1000 1000 1111 1000"},
    "cristales": {"Un cristal mal puesto": "....X.......X... ....X.....X..... ......X......... ..X...X...X...X. .........X...... ........X....... ....X.......X... ........X.......", "¡Son arte!": "............X... ............X... ............X... ............X... ....X........... ....X........... ....X........... .", "La catedral": "........X....... ........X....... ........X....... ........X....... X.......X....... X.......X....... X...X...X...X... .", "Los planos": "............X... . ............X... .", "Se hizo piedras": "........X....... X............... ........X....... X...X...X......."},
    "platos": {"¡Son arte!": "1000 0010 1000 0010 1000 1000 1010 1010", "La catedral": "1000 1000 1000 1000 1000 1000 1010 1010"}, "goteras": {"La baba que lo pega": "x.....x...x..... ..x.....x.....x. x.....x...x..... ..x.....x.....x. x..x..x...x..x.. ..x..x..x...x..x x.x.x.x.x.x.x.x. xxxxxx..........", "Un cristal mal puesto": "........x.x..... . ..........x...x. . ........x.x..... . . ."},
    "huesos": {"La baba que lo pega": "....X.......X... ....X.......X... ....X.......X... ....X.......X... ....X.......X... ....X.......X.xx ..X...X...X...X. .", "La catedral": "....X.......X... ....X.......X... ....X.......X... ....X.......X.xx ....X.......X... ....X.......X... ....X.......X... .", "¡Son arte!": "....X.......X... ....X.......X... ....X.......X... ....X.......X.xx ....X.......X... ....X.......X... ....X.......X... ."},
})

FICHA = jefe(
    nombre="Circulatorio_ProteusColonia", titulo="¡No son cristales! ¡Son arte!", idea="un arquitecto barroco de vidrio: un tema que se lee igual al derecho y al revés, y cada sección le pone un piso", bpm=126, tonica=2, escala=ESCALA, forma=FORMA, tema=TEMA,
    protagonistas=(
        voz("campanas de vidrio", "campana de vidrio", tema("Los planos", "Primer piso", "Un cristal mal puesto", "Se hizo piedras"), tema=True, vel=0.92), voz("violines", "cuerdas", tema("Segundo piso"), tema=True, vel=0.92, puerta=0.86), voz("copas", "copas frotadas", tema("Tercer piso"), tema=True, vel=0.95, puerta=0.97),
        voz("trompetas", "trompetas", tema("¡Son arte!"), tema=True, vel=0.92), voz("violonchelo", "chelo", tema("La baba que lo pega"), tema=True), voz("coro de la catedral", "coro ritual", tema("La catedral"), tema=True, vel=0.94, puerta=0.97),
        voz("otro piso", "campana de vidrio", escrito(OTRO_PISO), vel=0.84), voz("violines que corren", "cuerdas", escrito(CORREN), vel=0.86, puerta=0.84), voz("copas que doblan", "copas frotadas", tema("La catedral"), vel=0.9, puerta=0.97), voz("cuernos", "cuerno", escrito(METALES)),
        bajo("continuo", "contrabajos", BAJO, 33, ESCALA, vel=0.9, puerta=0.8), bajo("sub", "sub", {k: BAJO[k] for k in ("Tercer piso", "¡Son arte!", "La baba que lo pega", "La catedral")}, 33, ESCALA),
    ),
    secundarios=(
        acordes("agua de fondo", "pad de agua", {"Los planos": figura("*---------------", v=0.48), "Primer piso": figura("*-------*-------", v=0.5), "Segundo piso": figura("*---*---*---*---", "*-------*-------", v=0.52), "Tercer piso": None, "Un cristal mal puesto": figura("*---....*---....", v=0.5), "La baba que lo pega": None, "Se hizo piedras": figura("*---------------", v=0.45)}, entre=(50, 67), vel=0.55, abre=0.5),
        acordes("arpa", "arpa", {"Primer piso": figura("0.1.2.1.0.1.2.1.", "0.2.1.2.0.2.1.2.", v=0.58), "Segundo piso": figura("0.1.2.1.........", "........2.1.0.1.", v=0.58), "Tercer piso": figura("0...1...2...1...", v=0.58), "¡Son arte!": figura("0120120120120120", "2102102102102102", v=0.58), "La baba que lo pega": figura("0..1..2..1..0...", "................", v=0.52), "Los planos": figura("0.1.2...........", "................", v=0.52), "Se hizo piedras": figura("0.1.2.1.0.......", v=0.5)}, entre=(62, 81), abre=0.5),
        acordes("coro", "coro ritual", {"¡Son arte!": None, "Tercer piso": figura("................", "*---------------", v=0.48), "La baba que lo pega": figura("*---------------", v=0.5)}, entre=(48, 66), vel=0.55, abre=0.5),
        acordes("fuelle", "armonio de fuelle", {"La catedral": figura("*-------*-------", "*---*---*---*---", v=0.62), "¡Son arte!": figura("*.*...*.*.*...*.", "*..*..*.*..*..*.", v=0.62), "Un cristal mal puesto": figura("*...............", "........*.......", v=0.56)}, entre=(50, 68), abre=0.5),
        voz("cuernos de obra", "cuerno", escrito(GRAVES), suelta=0.75), voz("chelos de obra", "cuerdas cortas", escrito({k: v for k, v in GRAVES.items() if k not in ("La baba que lo pega",)}, octava=1), vel=0.86),
    ),
    percusion=RITMO, motivo=Motivo((0, 2, 3, 4, 6, 8, 10, 12), (2, 1, 1, 2, 2, 2, 2, 2), "5! 4 3 2 3 R 3 5"),
    ambiente=(
        capa_de_fondo("el agua del riñón", "corriente", lambda c: im.corriente(c.p.n, 47, 36, 420, 2600, 16, 6, fondo_de_agua=0.08), 0.6),
        pasan("la obra", "lejos", {
            "Los planos": "0.4 gota .8 .4 | 1.0 cristal .7 -.4 | 2.8 cristal .7 .5 | 3.12 gota .8 -.4", "Primer piso": "1.12 cristal .7 .5 | 3.12 cristal .7 -.5 | 5.12 cristal .7 .4 | 7.8 vidrio .5 0", "Segundo piso": "0.12 cristal .7 -.6 | 2.12 cristal .7 .6 | 4.12 cristal .7 -.4 | 6.12 cristal .7 .4", "Tercer piso": "0.0 vidrio .6 .5 | 2.0 vidrio .6 -.5 | 4.0 vidrio .6 .5 | 6.0 vidrio .6 -.5",
            "¡Son arte!": "0.0 cristal .6 .5 | 2.0 cristal .6 -.5 | 4.0 cristal .6 .5 | 6.0 cristal .6 -.5", "Un cristal mal puesto": "0.4 cristal 1 .3 | 1.8 grieta .6 -.4 | 3.8 cristal 1 .4 | 4.9 grieta .6 .3 | 7.8 cristal 1 0", "La baba que lo pega": "0.8 burbujas .7 -.5 | 1.8 lodo .7 .5 | 2.8 burbujas .7 .5 | 3.8 lodo .7 -.5 | 5.0 burbujas .8 0", "La catedral": "0.0 campana .5 0 | 2.0 cristal .6 .5 | 4.0 campana .5 0 | 6.0 cristal .6 -.5", "Se hizo piedras": "0.8 cristal .8 .4 | 1.8 roca .6 -.3 | 2.8 cristal .7 -.4 | 3.8 roca .6 .3"}),
        *bateria({"cincel:cinceles lejanos": {"Los planos": "9090 9090 9999 9090", "Primer piso": "9009 0090 9009 0099 a009 00a0 a009 0099", "Segundo piso": "0a0a 9090 0a0a 9999 0b0b 9090 0b0b 9900", "Tercer piso": "a000 a000 a0a0 99a9 a000 a000 a0a0 9900", "¡Son arte!": "9a9a 9b9b 9a9a 7777 b5b5 b5b5 aaaa 9900", "Un cristal mal puesto": "9000 0090 0900 9999 0009 9000 0909 a000", "La baba que lo pega": "9000 0000 0090 0000 9000 0090 9999 aa00", "La catedral": "9999 a9a9 9999 aaaa b5b5 b5b5 7777 9900", "Se hizo piedras": "9000 0090 9090 9000"}}),
    ),
    climax=llegadas({
        "Los planos": "- > sumergido .4 + cristal .5", "Primer piso": "- > hondo:26 .4 + sumergido .3", "Segundo piso": "- > hondo:33 .42 + cristal .4", "Tercer piso": "soplo 12 .3 > hondo:35 .42 + taiko:31 .4", "¡Son arte!": "plato 14 .4 > hondo:26 .54 + taiko:31 .6 + platos .5 + cristal .5 > taikos x...x...x.x.xxxx .4", "Un cristal mal puesto": "- > hondo:26 .42 + grieta .5",
        "La baba que lo pega": "burbujas 10 .35 > hondo:26 .45 + zambullida .5", "La catedral": "metal 14 .4 6 > hondo:26 .56 + campana:62 .5 + platos .45 + taiko:31 .6", "Se hizo piedras": "- > hondo:26 .45 + roca .5 + cristal .5"}),
    mesa_="""
        M campanas_de_vidrio 0 vidrio tema
        M violines 0 cuerdas tema hueco=240-11000 eq=900/-1/.8,3000/2/.8 ancho=1.2
        M copas 0 copas tema
        M trompetas 0 trompeta tema hueco=280-12500 ancho=1.2
        M violonchelo 0 chelo tema
        M coro_de_la_catedral 0 coro tema hueco=170-9500 eq=700/-1/.8,2800/3/.8 ancho=1.2
        M otro_piso -5.5 vidrio ancho=1.3 cede=2
        M violines_que_corren -4.5 cuerdas hueco=260-9500 ancho=1.3 cede=3
        M copas_que_doblan -3.5 copas cede=2
        M cuernos -5 cuerno cede=3
        B continuo 0 contrabajo hueco=50-4500
        B sub -4 sub
        R agua_de_fondo -7 pad hueco=170-5000 ancho=1.5
        R arpa -5 arpa ancho=1.4 cede=4
        R coro -7 coro
        R fuelle -5 pad hueco=170-6000 ancho=1.3
        C cuernos_de_obra -1.5 cuerno hueco=80-5500 cede=3
        C chelos_de_obra -3 marcato
        C llegadas 0 llegadas
        A corriente -9 textura hueco=250-9000
        A lejos -4 lejos sala=-6
        A cinceles_lejanos -10 golpes_lejanos hueco=700-11000
    """,
    espacio=Espacio(salas={A: (3.4, 6000), R: (2.4, 7000), M: (2.1, 8000), B: (0.4, 1500), P: (1.1, 8000), C: (1.6, 6500)}, resonancias=((294, 0.28, 1), (440, 0.25, 1)), eco=3, bombeo=0.08),
    cortes={("Primer piso", 3): "##############..", ("Tercer piso", 7): "############....", ("¡Son arte!", 7): "############....", ("La catedral", 7): "############...."},
)
