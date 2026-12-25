"""
TENIA, LA DEVORADORA DE LOS MIL ANILLOS (jefa del Intestino delgado): LA DUEÑA DE TODO ESTO (132 BPM, La menor). 72 compases, 2 min 11 s.

Una aristócrata de varios metros que cobra renta por el intestino. Su música es un tango altanero: sube por el acorde a contratiempo, se
planta en la nota más alta y te mira de arriba abajo, semitono a semitono. Bandoneón, clavecín y violonchelo de salón, y su propia voz,
que resbala. En «Mil anillos» la melodía está hecha de anillos de tres notas, y cada compás trae uno más. Cuando se queda corta se vuelve
loca, y aun así termina como mandan los buenos modales: chan, chan.
"""
import instrumentos_digestivo as id_
import instrumentos_mundos as im
from forma_mundos import Motivo, Seccion, escrito, relativa, tema
from mesa_mundos import Espacio
from compositor_v7 import A, B, C, M, P, R
from taller import figura
from taller_jefes import acordes, bajo, bateria, capa_de_fondo, grados, jefe, linea, llegadas, partitura, pasan, voz

ESCALA = {9, 11, 0, 2, 4, 5, 7, 8}
FORMA = (
    Seccion("Se digna a salir", "Intro", 4, "Am E7 Am E7", fuerza=(0.84, 0.94)),
    Seccion("Esto es de mi propiedad", "A", 8, "Am Am Dm E7 Am F Dm,E7 Am", fuerza=(0.93, 0.97)),
    Seccion("Mil anillos", "A", 8, "Am G F E7 Am G F E7", fuerza=(0.90, 0.99)),
    Seccion("Impuesto territorial", "B", 8, "C G7 C A7 Dm Fm C,G7 C", fuerza=(0.88, 0.94)),
    Seccion("Le vuelven a crecer", "B", 8, "Dm D#dim Em F F#dim G G#dim E7", fuerza=(0.88, 1.0), pausa=(7, 10, 16)),
    Seccion("Mis anillos", "Clímax", 8, "Am C Dm E7 F C Bdim,E7 Am", fuerza=(1.0,)),
    Seccion("El látigo", "A", 8, "Am Am Bb Bb Am Am F E7", fuerza=(0.95, 0.99)),
    Seccion("Pésimo servicio", "B", 8, "F C Dm Am Bb F E7 E7", fuerza=(0.88, 0.95)),
    Seccion("Frenesí", "Clímax", 8, "Am Dm E7 Am Dm G C,E7 Am", fuerza=(1.0,)),
    Seccion("Una estrella", "Resolución", 4, "F E7 Am E7,Am", fuerza=(0.94, 0.88)),
)

TEMA = partitura({
    "Se digna a salir": "r/4 A4/2! C5/4 E5/6 | r/2 G#4/2! B4/4 D5/2 E5/6 | r/4 A4/2! C5/4 A5/6!^ | G#5/2! G5/2 F#5/2 F5/2 E5/2 D5/2 B4/2 G#4/2",
    "Esto es de mi propiedad": "A4/2! C5/4 E5/2 A5/6!^ G#5/2^ | G5/2! F#5/2 F5/2 E5/2 C5/6! r/2 | D5/2! F5/4 A5/2 D6/6!^ C6/2^ | B5/2! Bb5/2 B5/2 G#5/2 E5/6! r/2"
                               " | E5/1! E5/1 C5/2 E5/2 A5/2 C6/6! B5/2 | A5/2! G5/2 F5/2 E5/2 F5/4! C5/4 | D5/2! E5/1 F5/1 A5/2 F5/2 E5/2! G#5/2 B5/2 D6/2 | C6/2! B5/2 A5/2 E5/2 A4/4! r/4",
    "Mil anillos": "A5/1! G#5/1 A5/1 r/5 A5/1! G#5/1 A5/1 r/5 | G5/1! F#5/1 G5/1 B5/1! A5/1 B5/1 r/2 G5/1! F#5/1 G5/1 D6/1! C6/1 D6/1 r/2 | F5/1! E5/1 F5/1 A5/1! G5/1 A5/1 C6/1! B5/1 C6/1 A5/1! G5/1 A5/1 F5/4!"
                   " | E5/1! D#5/1 E5/1 G#5/1! F#5/1 G#5/1 B5/1! A5/1 B5/1 D6/1! C6/1 D6/1 E6/1! D6/1 B5/1 G#5/1 | C6/1! B5/1 C6/1 E5/1! D#5/1 E5/1 A5/1! G#5/1 A5/1 r/1 C6/2! A5/2 E5/2 | B5/1! A5/1 B5/1 D5/1! C#5/1 D5/1 G5/1! F#5/1 G5/1 r/1 B5/2! G5/2 D5/2"
                   " | A5/1! G5/1 A5/1 C5/1! B4/1 C5/1 F5/1! E5/1 F5/1 r/1 A5/2! C6/2 F6/2 | E6/2! D6/1 C6/1 B5/2! A5/1 G#5/1 B5/2! G#5/1 F5/1 E5/2! r/2",
    "Impuesto territorial": "E4/3!^ G4/5^ C5/6!^ B4/2^ | A4/3!^ G4/5^ F4/4^ D4/4 | E4/3!^ G4/5^ E5/6!^ D5/2^ | C#5/3!^ B4/1^ A4/4^ G4/4^ E4/4 | F4/3!^ A4/5^ D5/6!^ C5/2^ | C5/3!^ Ab4/5^ F4/4^ Ab4/4 | G4/3!^ E4/3^ C4/2^ D4/4!^ F4/2^ B4/2^ | C5/8! r/8",
    "Le vuelven a crecer": "D4/2! F4/2 A4/2 F4/2 D5/6! r/2 | D#4/2! F#4/2 A4/2 F#4/2 C5/6! r/2 | E4/2! G4/2 B4/2 G4/2 E5/6! r/2 | F4/2! A4/2 C5/2 A4/2 F5/4! E5/2 F5/2 | F#4/2! C5/2 A4/2! F#5/2 E5/2 C5/2 D#5/2! A4/2"
                          " | G4/2! D5/2 B4/2! G5/2 F5/2 D5/2 F5/2! B4/2 | G#5/2! A5/1 G#5/1 F5/2! D5/2 B5/2! C6/1 B5/1 G#5/2! F5/2 | E5/2! G#5/2 B5/2! D6/2 E6/2! r/6",
    "Mis anillos": "A5/2! C6/4 E6/2 A6/6!^ G#6/2^ | G6/2! F6/2 E6/2 C6/2 G5/6! r/2 | F5/2! A5/4 D6/2 F6/6! E6/2 | D6/2! B5/2 G#5/2 B5/2 E6/6! r/2 | C6/1! C6/1 A5/2 C6/2 F6/2 A6/6! G6/2 | E6/2! D6/2 C6/2 G5/2 E6/4! C6/4"
                   " | D6/2! F6/2 D6/2 B5/2 G#5/2! B5/2 D6/2 E6/2 | C6/2! E6/2 A6/4! A5/4! r/4",
    "El látigo": "A4/3! A4/3! E5/2! D#5/2 E5/2 C5/2 A4/2 | A4/3! A4/3! F5/2! E5/2 D#5/2 E5/4! | Bb4/3! Bb4/3! F5/2! E5/2 F5/2 D5/2 Bb4/2 | Bb4/3! D5/3! F5/2! Bb5/2 A5/2 F5/4! | A5/3! A5/3! E6/2! D#6/2 E6/2 C6/2 A5/2"
                 " | C6/3! B5/3! A5/2! G#5/2 A5/2 E5/4! | F5/3! A5/3! C6/2! F6/2! E6/2 C6/2 A5/2 | B5/3! G#5/3! E5/2! D5/2! E5/2 G#5/2! r/2",
    "Pésimo servicio": "C5/6!^ A4/2^ C5/4 F4/4 | G4/6!^ E4/2^ C4/8 | F4/3! G4/1 A4/4 D5/6!^ C5/2^ | E4/4! A4/4 C5/8! | D5/6!^ Bb4/2^ F4/4 D5/4 | C5/6!^ A4/2^ F4/4 C5/4 | B4/4! D5/4^ G#4/4! B4/4 | E5/3! D5/1 B4/2 G#4/2 E4/6! r/2",
    "Frenesí": "A5/1! C6/1 B5/1 A5/1 E6/2! A5/2 C6/1! B5/1 A5/1 G#5/1 A5/2! E5/2 | D6/1! F6/1 E6/1 D6/1 A6/2! D6/2 F6/1! E6/1 D6/1 C#6/1 D6/2! A5/2 | B5/1! D6/1 C6/1 B5/1 G#6/2! E6/2 D6/1! C6/1 B5/1 A5/1 G#5/2! B5/2 | C6/2! E6/2 A6/4! E6/2! C6/2 A5/4!"
               " | F6/3! E6/1 D6/2! A5/2 F6/3! D6/1 A5/2! F5/2 | D6/3! C6/1 B5/2! G5/2 F6/3! D6/1 B5/2! G5/2 | E6/1! D6/1 C6/1 G5/1 E6/2! C6/2 D6/1! C6/1 B5/1 G#5/1 E6/2! D6/2 | C6/1! B5/1 A5/1 E5/1 C6/1! B5/1 A5/1 E5/1 A5/4! A4/2! r/2",
    "Una estrella": "A4/2! C5/4 F5/2 A5/6!^ G5/2^ | F5/2! E5/2 D#5/2 E5/2 B4/6! r/2 | C5/2! B4/2 A4/2 E4/2 A4/4! r/4 | r/4 G#4/4! A4/4! r/4",
})
VOZ = partitura({   # ella opina por encima de los demás
    "Esto es de mi propiedad": "r/16 | r/8 A4/2!^ C5/2^ E5/4 | r/16 | r/8 G#4/2!^ B4/2^ D5/4 | r/16 | r/8 C5/4!^ A4/4 | r/16 | r/8 E5/3!^ C5/1^ A4/4",
    "Mis anillos": "A4/8!^ E5/8 | G4/8!^ C5/8 | D5/8!^ F5/4^ D5/4 | B4/8!^ G#4/8 | C5/8!^ A4/8 | G4/8!^ E5/4^ C5/4 | D5/8!^ B4/4^ G#4/4 | A4/4!^ C5/4^ A4/8",
    "El látigo": "r/16 | r/8 E5/2!^ D#5/2^ E5/4 | r/16 | r/8 F5/2!^ D5/2^ Bb4/4 | r/16 | r/8 A4/2!^ C5/2^ E5/4 | C5/8!^ A4/8 | B4/6!^ D5/2^ G#4/8",
    "Frenesí": "E5/8!^ C5/8 | F5/8!^ D5/8 | E5/8!^ B4/8 | C5/8!^ A4/8 | D5/6!^ F5/2^ D5/8 | B4/6!^ D5/2^ B4/8 | C5/8!^ G#4/8 | A4/8!^ E5/4^ A4/4",
    "Una estrella": "r/16 | r/8 G#4/2!^ B4/2^ D5/4 | r/8 A4/4!^ E4/4 | r/16"})
CONTRA = partitura({   # el violonchelo que lleva la contraria
    "Esto es de mi propiedad": "A3/8! E3/8 | A3/2! B3/2 C4/4 E4/8 | F3/8! D3/8 | E3/2! F#3/2 G#3/4 B3/8 | C4/8! A3/8 | F3/6! G3/2 A3/8 | F3/4! D3/4 G#3/4! E3/4 | A3/6! E3/2 A3/8",
    "Impuesto territorial": "C4/4 E4/4 G4/4 E4/4 | B3/4 D4/4 F4/4 D4/4 | C4/4 E4/4 G4/4 E4/4 | C#4/4 E4/4 G4/4 A3/4 | D4/4 F4/4 A4/4 F4/4 | C4/4 F4/4 Ab4/4 F4/4 | E4/4 G4/4 F4/4 D4/4 | E4/4! G4/4 C4/8",
    "Mis anillos": "A3/4! E4/4 C4/8 | C4/4! G3/4 E4/8 | F4/4! D4/4 A3/8 | E4/4! B3/4 G#3/8 | A3/4! C4/4 F4/8 | G4/4! E4/4 C4/8 | F4/4! D4/4 E4/4! G#4/4 | A4/4! E4/4 A3/8"})
RIFF = partitura({   # Combate: el bandoneón grave y las cuerdas, a mordidas
    "Se digna a salir": "A3/2! r/14 | E3/2! r/2 E3/2! r/10 | A3/2! r/14 | E3/2! F3/2 E3/2! r/2 G#3/2! r/2 B3/2! r/2",
    "Esto es de mi propiedad": "r/12 A3/2! G#3/2 | A3/2! r/14 | r/12 D4/2! C#4/2 | E3/2! r/6 E3/2! r/2 G#3/2! r/2 | A3/2! r/14 | F3/2! r/6 A3/2! r/2 C4/2! r/2 | D3/2! r/2 F3/2! r/2 E3/2! r/2 G#3/2! r/2 | A3/2! G#3/2 A3/2! r/2 E3/2! r/2 A3/2! r/2",
    "Mil anillos": "A3/3! A3/3! A3/3! A3/3! E3/4 | G3/3! G3/3! G3/3! G3/3! D3/4 | F3/3! F3/3! F3/3! F3/3! C4/4 | E3/3! E3/3! E3/3! G#3/3! B3/4! | A3/2! r/4 E3/2! r/2 A3/2! r/4 | G3/2! r/4 D3/2! r/2 G3/2! r/4 | F3/2! r/2 A3/2! r/2 C4/4! F3/4 | E3/2! r/2 G#3/2! r/2 B3/2! r/2 E4/2! r/2",
    "Impuesto territorial": "r/6 C4/1! C4/1 r/8 | r/16 | r/6 C4/1! C4/1 r/8 | r/8 A3/2! r/2 E3/2! r/2 | r/6 D4/1! D4/1 r/8 | r/16 | r/6 C4/1! C4/1 r/6 D4/1! D4/1 | C4/2! r/2 G3/2! r/2 C3/4! r/4",
    "Le vuelven a crecer": "D3/2! r/14 | D#3/2! r/6 D#3/2! r/6 | E3/2! r/6 G3/2! r/2 B3/2! r/2 | F3/2! r/2 A3/2! r/2 C4/2! r/2 F3/2! r/2 | F#3/1! F#3/1 r/2 A3/1! A3/1 r/2 C4/1! C4/1 r/2 D#4/2! r/2 | G3/2! G3/1 G3/1 B3/2! B3/1 B3/1 D4/2! D4/1 D4/1 F4/2! r/2 | G#3/1! G#3/1 G#3/1 G#3/1 B3/1! B3/1 B3/1 B3/1 D4/1! D4/1 D4/1 D4/1 F4/2! F4/2! | E4/2! E4/2 E4/2! E4/2 E4/2! r/6",
    "Mis anillos": "A3/3! A3/3! A3/2! C4/2! A3/2 E3/4! | C4/3! C4/3! G3/2! E3/2! G3/2 C4/4! | D3/3! D3/3! F3/2! A3/2! F3/2 D3/4! | E3/2! E3/2 G#3/2! B3/2 E4/4! B3/4 | F3/3! F3/3! A3/2! C4/2! A3/2 F3/4! | C3/2! E3/2 G3/2! C4/2 E4/4! C4/4 | B3/2! D4/2 F4/2! D4/2 E3/2! G#3/2 B3/2! D4/2 | A3/2! E3/2 A3/4! A3/4! r/4",
    "El látigo": "A3/3! A3/3! A3/2! r/2 A3/2! r/2 E3/2 | A3/3! A3/3! F3/2! r/2 E3/2! r/4 | Bb3/3! Bb3/3! Bb3/2! r/2 Bb3/2! r/2 F3/2 | Bb3/3! D4/3! F4/2! r/2 D4/2! Bb3/4 | A3/3! A3/3! A3/2! C4/2! A3/2 E3/2! C3/2 | A3/3! B3/3! C4/2! B3/2! A3/2 E3/4! | F3/3! F3/3! A3/2! C4/2! A3/2 F3/4! | E3/3! E3/3! G#3/2! B3/2! G#3/2 E3/2! r/2",
    "Pésimo servicio": "F3/2! r/14 | r/8 C3/2! r/2 C3/2! r/2 | D3/2! r/14 | r/8 A3/2! G#3/2 A3/2! r/2 | Bb3/2! r/6 F3/2! r/6 | r/8 F3/2! r/2 A3/2! r/2 | E3/2! r/2 E3/2! r/2 E3/2! r/2 G#3/2! r/2 | E3/2! E3/2 G#3/2! G#3/2 B3/2! B3/2 D4/2! r/2",
    "Frenesí": "A3/2! A3/2 E3/2! A3/2 C4/2! A3/2 E3/2! A3/2 | D3/2! D3/2 A3/2! D3/2 F3/2! D3/2 A3/2! D4/2 | E3/2! E3/2 B3/2! E3/2 G#3/2! E3/2 B3/2! D4/2 | A3/3! E3/3! A3/2! C4/3! A3/3! E3/2! | D3/2! F3/2 A3/2! D4/2 A3/2! F3/2 D3/2! A3/2 | G3/3! D3/3! G3/2! B3/3! G3/3! D3/2! | C3/2! E3/2 G3/2! C4/2 E3/2! G#3/2 B3/2! E4/2 | A3/2! E3/2 A3/2! E3/2 A3/4! A3/2! r/2",
    "Una estrella": "F3/2! r/14 | E3/2! r/6 E3/2! r/2 G#3/2! r/2 | A3/2! r/6 A3/2! r/6 | r/4 E3/4! A3/4! r/4"})

BAJO = {
    "Se digna a salir": "R------......... R-------....V--- R------......... R...V...R.rrv.l.",
    "Esto es de mi propiedad": "R...v...R...v... R...V...R.r.V.l. R...v...R..rV... R.R...V.R...t.v. R...v...R..rr..v R..r..V.R...V... R...V...R...V... R.V.R...R.l.R...",
    "Mil anillos": "R..R..R..R..R... R..R..R..R..R.v. R..R..V..V..R... R..R..R..T..V... R.....V...R..... R.....V...R...v. R...T...V...O... R...R...T...V.l.",
    "Impuesto territorial": "R..rV...R..rV... R..rV...R...V... R..rV...R..rV.t. R...V...R.r.V... R..rV...R..rV... R..rV...R....... R...V...R...V... R..rV...R.......",
    "Le vuelven a crecer": "R............... R.......R....... R.......R...R... R...R...R...R... R...R...R...R.r. R.r.R.r.R.r.R.r. RrrrRrrrRrrrR.R. R.r.R.r.R.......",
    "Mis anillos": "R..R..R.r.R.v... R..R..V.R.r.v.t. R..R..R.r.R.v... R.r.T.r.V.t.R... R..R..R.r.R.v.t. R.r.T.r.V.t.R... R.r.V.r.R.r.V.t. R.v.R...R.......",
    "El látigo": "R..R..R...R.r... R..R..R...R..... R..R..R...R.r.v. R..T..V...O.v... R..R..R.r.R.r.v. R..R..R.R.r.v... R..R..T.V.t.r... R..R..T.V.t.R...",
    "Pésimo servicio": "R-------....V--- ....R...V....... R-------....V--- ........R.l.R... R-----R-V------- R-------....V--- R...R...R...T... R.r.T.t.V.v.R...",
    "Frenesí": "RrrrV.rrRrrrV.rr RrrrV.rrRrrrV.t. RrrrT.rrVrrrT.rr R..V..R.R..V..R. R.r.V.r.R.r.V.r. R..V..R.T..V..R. RrrrT.v.RrrrT.v. R.r.V.r.R...R...",
    "Una estrella": "R---....V---.... R---....R...V... R---....R...l... ....R---R---....",
}
LENGUA = {"Se digna a salir": ". ....r...r..r.... . ........r..r..r.", "Impuesto territorial": "....r......r.... ........r..r..r.", "Pésimo servicio": "..r..r..r...r... ........r..r..r."}

RITMO = bateria({
    "bombo_redondo": {"Se digna a salir": "1000 0000 1000 1111", "Esto es de mi propiedad": "1010 1013 1010 1h10 1010 1013 1111 1A40", "Mil anillos": "A4w1 A4w0 A4w1 A4wh 1040 1014 1111 hhhh", "Impuesto territorial": "3h10 3h00 3h3h 1010 3h10 3010 3h30 1000", "Le vuelven a crecer": "1000 1010 1011 1111 1h1h hhhh iiih hh10",
               "Mis anillos": "A41A 10Ah A41h 1h13 A411 1h1h hhhh 1h1h", "El látigo": "A4h0 A440 A41h A4h1 A411 A4A4 A4hh A4h1", "Pésimo servicio": "1000 0010 1000 0014 1010 1000 1111 hhhh", "Frenesí": "h1h1 1h1h h1hh A4A4 1h1h A4A4 hhhh 1h11", "Una estrella": "1000 1010 1000 0110"},
    "palmas": {"Esto es de mi propiedad": "0101 . 0101 . 0101 . . .", "Mis anillos": "1111 1111 1111 . 1111 1111 . 1110", "Frenesí": "1111 1111 1111 . 1111 . 1111 1110", "Mil anillos": ". . . . 1111 1111 1111 1110"},
    "escobillas": {"Esto es de mi propiedad": "0101 010f 0101 0G01 0101 0v01 0101 0v0i", "Mil anillos": ". 00f0 . 000i 0101 0101 0b0b 0i0i", "Le vuelven a crecer": ". . 0100 0101 0101 0101 0b0b K0i0", "Mis anillos": "0101 01v1 0101 010I 0101 0v0v 5454 01ii", "El látigo": "0014 0v01 0014 004I 0101 0v0v 0101 0v0i",
                 "Pésimo servicio": ". . . 0007 0100 0001 0101 0iKi", "Frenesí": "4444 0101 4v4v 0101 4444 0101 4444 01i0", "Una estrella": "0100 0001 . .", "Se digna a salir": ". . 0100 00ci", "Impuesto territorial": ". 0001 . 000f . 0001 . 0i00"},
    "caja": {"Mis anillos": "0101 . 0101 010I 0101 . 5454 01ii", "Frenesí": "0101 0101 0v0v 0101 0101 0101 0v0v 01i0"},
    "manos": {"Impuesto territorial": "0b0b b0b0 0bb0 5b5b 0b0b b0bb 0bb0 b0i0", "Esto es de mi propiedad": "05b5 b0b5 05b5 5050 b5b5 50b0 05b5 ."}, "palos": {"Impuesto territorial": "b5a0 b5a0 b5a0 b5a0 b5a0 b5a0 b5a0 .", "Mil anillos": "bcba bcba . . bcba . . .", "Pésimo servicio": "0b00 . 0b00 . 0b00 . . ."},
    "cadena": {"Esto es de mi propiedad": "5555 . 5555 . 5555 . 5c5c .", "Mis anillos": "7777 . aaaa . 7777 . aaaa .", "El látigo": "aaaa . aaaa . 7777 . 7777 .", "Frenesí": "7777 aaaa . 7777 . 7777 aaaa ."}, "colmillos": {"Mil anillos": "8080 0808 8888 . . 8080 . .", "El látigo": ". 0j0j . j0j0 . 0j0j . ."},
    "cascabel:su cola": {"Se digna a salir": "0010 . 0010 0001", "Pésimo servicio": "0010 . . 0010 . . 0010 ."},
    "rocas": {"Mis anillos": "1000 . 1000 0010 1000 . 1010 1010", "Frenesí": "1010 1000 1010 . 1010 1000 1010 1011", "Le vuelven a crecer": "1000 . 1000 . 1000 1010 1010 ."},
    "muelas": {"Mis anillos": "1000 1000 1000 0010 1000 1000 1010 1010", "El látigo": "1000 . 1000 . 1000 . 1000 0010", "Frenesí": "1000 1000 1000 1010 1000 1010 1010 1010", "Una estrella": "1000 . . 0110", "Esto es de mi propiedad": "1000 . . 0010 1000 . . 0010", "Mil anillos": "1000 . . . 1000 . . 1010"},
}) + bateria({"resorte:latigazos": {"El látigo": ". 0001 . 0001 . 0001 . 0001"}})

FICHA = jefe(
    nombre="Digestivo_Tenia", titulo="La dueña de todo esto", idea="una aristócrata de mil anillos que baila un tango en su propiedad y no piensa irse", bpm=132, tonica=9, escala=ESCALA, forma=FORMA, tema=TEMA,
    protagonistas=(
        voz("bandoneón", "bandoneón", tema("Se digna a salir", "Esto es de mi propiedad", "El látigo", "Una estrella"), tema=True, vel=0.82), voz("clavecín", "clavecín", tema("Mil anillos"), tema=True, vel=0.88),
        linea("la dueña", "voz de serpiente", tema("Impuesto territorial"), curva={"Impuesto territorial": (0.45, 0.75)}, tema=True, puerta=0.97, siseo=0.05), voz("violonchelo", "chelo", tema("Le vuelven a crecer", "Pésimo servicio"), tema=True),
        voz("violines", "cuerdas", tema("Mis anillos", "Frenesí"), tema=True, puerta=0.9), voz("violines", "bandoneón", tema("Mis anillos", "Frenesí", octava=-1), g=0.7, vel=0.9),
        linea("su opinión", "voz de serpiente", escrito(VOZ), curva={"Mis anillos": 0.8, "Frenesí": 0.95, "El látigo": (0.5, 0.9), "Esto es de mi propiedad": (0.3, 0.6)}, otro=0.4, puerta=0.95), voz("violonchelo que discute", "chelo", escrito(CONTRA)),
        bajo("contrabajo", "contrabajo", BAJO, 33, ESCALA, puerta=0.9, vel=0.86), bajo("bajo ácido", "bajo ácido", {k: BAJO[k] for k in ("Mis anillos", "El látigo", "Frenesí", "Le vuelven a crecer")}, 33, ESCALA, puerta=0.66, curva={"Le vuelven a crecer": (0.1, 0.8), "Mis anillos": 0.55, "El látigo": (0.45, 0.65), "Frenesí": 0.66}),
    ),
    secundarios=(
        acordes("fuelle", "bandoneón", {"Se digna a salir": figura("*-------........", "*---..*-*-------"), "Esto es de mi propiedad": figura("....*.......*...", "..*-....*.*-....", "*...*...*...*...", "*.......*.*-....", v=0.66), "Impuesto territorial": figura("...*..*....*..*.", "....*...........", v=0.6),
                                       "Pésimo servicio": figura("*-------........", "........*-*-*-..", v=0.55), "El látigo": figura("*..*..*.........", "..........*.*...", v=0.72), "Una estrella": figura("....*.......*...", "*-......*.*-....", "....*...*.......", "....*---*---....", v=0.68)}, entre=(55, 71), puerta=0.8, abre=0.45),
        acordes("cuerda pellizcada", "pizzicato", {"Impuesto territorial": figura("0.1.2.1.0.1.2.1.", "0..1..2.0...2...", v=0.62), "Pésimo servicio": figura("....0.1.....2.1.", "..0..1..2...1...", v=0.56), "Le vuelven a crecer": figura("0...............", "0.......1.......", "0...1...2...1...", "0.1.2.1.0.1.2.1.", "0.1.2.1.2.1.0.1.", "012.012.012.012.", "0121012101210121", "*.*.*.*.*......."), "Esto es de mi propiedad": figura("0.2.1.2.0.2.1.2.", "................", v=0.55)}, entre=(57, 74)),
        acordes("arañas de cristal", "clavecín", {"Mis anillos": figura("0120120120120121", "2102102102102101", v=0.62), "Frenesí": figura("0212021202120212", "................", "0120120120120120", v=0.62), "Se digna a salir": figura("................", "0121012101210121", v=0.55)}, entre=(64, 81), abre=0.5),
        acordes("salón", "cuerdas largas", {"Mil anillos": None, "Mis anillos": None, "Impuesto territorial": None, "Pésimo servicio": None, "Le vuelven a crecer": None, "Frenesí": figura("*-------*-------", v=0.7), "Una estrella": figura("*---------------", v=0.6)}, entre=(53, 71), vel=0.6, abre=0.5),
        voz("mordidas", "bandoneón", escrito(RIFF), g=0.9, vel=0.9, puerta=0.7), voz("mordidas", "cuerdas cortas", escrito(RIFF), vel=0.9),
        voz("arpa de boca", "arpa de boca", relativa(grados(LENGUA), 33, ESCALA), vel=0.84, puerta=0.9),
    ),
    percusion=RITMO, motivo=Motivo((0, 2, 6, 8, 14), (2, 4, 2, 6, 2), "R! 3 5 R+12! 7+12"),
    ambiente=(
        capa_de_fondo("el salón bajo el agua", "río", lambda c: id_.bosque(c.p.n, 21, 9) * 0.6 + im.lecho_acido(c.p.n, 9, 9) * 0.7, 0.6),
        pasan("el cuerpo que da vueltas", "lejos", {
            "Se digna a salir": "0.0 reptar .9 -.5 | 2.0 reptar .9 .5 | 3.8 cascabel .5 0", "Esto es de mi propiedad": "1.8 reptar .7 .5 | 3.8 siseo .4 -.5 | 5.8 reptar .7 -.5 | 7.8 siseo .4 .5", "Mil anillos": "0.0 reptar .8 -.4 | 2.0 reptar .8 .4 | 4.0 reptar .8 -.4 | 6.0 reptar .9 .4",
            "Impuesto territorial": "0.8 remo .5 .5 | 2.8 pajaro .4 -.6 | 4.8 remo .5 -.5 | 6.8 pajaro .4 .6 | 7.8 cascabel .5 0", "Le vuelven a crecer": "0.0 burbujas .6 -.4 | 2.0 burbujas .6 .4 | 4.0 lodo .7 -.4 | 5.0 lodo .7 .4 | 6.0 burbujas .8 0", "Mis anillos": "0.0 reptar .8 0 | 4.0 reptar .8 0",
            "El látigo": "1.10 latigo .7 .5 | 3.10 latigo .7 -.5 | 5.10 latigo .7 .5 | 7.8 latigo .8 0", "Pésimo servicio": "0.0 reptar .8 -.4 | 1.8 siseo .4 .5 | 3.0 reptar .7 .4 | 5.8 siseo .4 -.5 | 6.8 cascabel .6 0", "Frenesí": "0.0 reptar .7 0 | 4.0 reptar .7 0", "Una estrella": "0.8 siseo .4 .4 | 2.0 reptar .9 -.4 | 3.12 cascabel .5 0"}),
        *bateria({"palos:tacones lejanos": {"Se digna a salir": "9090 0009 9090 9999", "Esto es de mi propiedad": "a0a5 5a0a a0a5 aaaa a0a5 5a0a aaaa 9900", "Mil anillos": "bcba bcba aaaa 7777 bcba bcba aaaa 7700", "Impuesto territorial": "b5a0 5b0a b5a0 5b0a b5a0 5b0a b5b5 9000", "Le vuelven a crecer": "9000 9090 9999 aaaa aaaa bbbb 7777 9900",
                                            "Mis anillos": "bca0 aaaa bca0 7070 bca0 aaaa 7777 9900", "El látigo": "bcbc b0b0 bcbc 0b0b bcbc b0b0 bcbc aa00", "Pésimo servicio": "0900 0009 0900 9009 0909 9090 9999 aa00", "Frenesí": "7a7a a7a7 7777 bcbc 7a7a bcbc 7777 9900", "Una estrella": "9090 9009 9000 0990"}}),
    ),
    climax=llegadas({
        "Se digna a salir": "siseo 12 .3 > hondo:33 .4", "Esto es de mi propiedad": "cascabel 10 .3 > hondo:33 .42 + muela .4", "Mil anillos": "carraca 10 .3 > hondo:33 .4 + reja .25", "Impuesto territorial": "siseo 12 .32 > hondo:24 .38", "Le vuelven a crecer": "- > hondo:26 .42",
        "Mis anillos": "remolino 22 .42 > hondo:33 .5 + muela .7 + lamina .35 > chatarra x...x...x.x.xxxx .35", "El látigo": "- > hondo:33 .45 + reja .35 + muela .5", "Pésimo servicio": "siseo 14 .35 > hondo:29 .42", "Frenesí": "cascabel 16 .42 > hondo:33 .5 + muela .8 + lamina .4 > chatarra x..x..x..x..xxxx .4", "Una estrella": "- > hondo:29 .42 + reja .3"}),
    mesa_="""
        M bandoneón 0 bandoneón tema eco=-22
        M clavecín 0 clavecín tema eco=-20
        M la_dueña 0 serpiente tema sala=-10
        M violonchelo 0 chelo tema eco=-22
        M violines 0 cuerdas tema hueco=240-12000 ancho=1.1 sala=-13
        M su_opinión -5 serpiente pan=.35 cede=3
        M violonchelo_que_discute -4.5 chelo pan=-.35 cede=3
        B contrabajo 0 contrabajo
        B bajo_ácido 1 bajo hueco=60-3600
        R fuelle -5 bandoneón hueco=190-5200 cede=4 ancho=1.3
        R cuerda_pellizcada -5 marcato
        R arañas_de_cristal -7 clavecín ancho=1.4 cede=4
        R salón -7 cuerdas
        C mordidas -.5 riff hueco=130-6500 cede=4
        C arpa_de_boca -4.5 boca pan=.3
        C su_cola -5 agudos hueco=1700-13000
        C latigazos -5 - hueco=200-9000 sala=-13 cede=3
        C llegadas 0 llegadas
        P palmas -2 madera hueco=500-12000 sala=-12
        A río -9 textura
        A lejos -3.5 lejos sala=-7
        A tacones_lejanos -8 golpes_lejanos hueco=600-11000
    """,
    espacio=Espacio(salas={A: (3.0, 5500), R: (1.9, 6000), M: (1.6, 7000), B: (0.4, 1500), P: (0.8, 7500), C: (1.3, 6500)}, resonancias=((330, 0.35, 1), (660, 0.3, 1)), eco=3, bombeo=0.10),
    cortes={("Esto es de mi propiedad", 7): "############....", ("El látigo", 7): "##############..", ("Frenesí", 7): "##############.."},
)
