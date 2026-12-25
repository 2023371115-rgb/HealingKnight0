"""
LA LOMBRIZ, EL DEVORADOR (jefe del Intestino grueso): ¡APÁRTATE! (156 BPM, Do frigio). 80 compases, 2 min 3 s.

En la caverna todo iba a medio paso y ella solo se oía de lejos: raíz, quinta, tercera, raíz, resbalando. Aquí esa misma figura va a toda
velocidad y no se detiene por nadie: es una locomotora de barro. Embiste, taladra, se mete bajo la tierra y sale por donde no miras; a la
mitad se planta y canta que todo el intestino es suyo; se cansa, jadea, y vuelve con el cuerpo entero.
"""
import instrumentos_digestivo as id_
from forma_mundos import Motivo, Seccion, escrito, relativa, tema
from mesa_mundos import Espacio
from compositor_v7 import A, B, C, M, P, R
from taller import figura
from taller_jefes import acordes, bajo, bateria, capa_de_fondo, grados, jefe, linea, llegadas, partitura, pasan, voz

ESCALA = {0, 1, 3, 5, 7, 8, 10, 6}
FORMA = (
    Seccion("Se asoma", "Intro", 4, "Cm Cm Db G", fuerza=(0.84, 0.95)),
    Seccion("Apártate", "A", 8, "Cm Cm Db Cdim Cm Bbm Ab Db,Cm", fuerza=(0.94, 0.98)),
    Seccion("El taladro", "A", 8, "Cm Cm Fm Fm Gb Gb Db Ab,G", fuerza=(0.94, 0.99)),
    Seccion("Bajo la tierra", "B", 8, "Cm Db Cm Cdim Fm Db Ab G", fuerza=(0.88, 0.95)),
    Seccion("Sale por donde no miras", "A", 8, "Cm Cm Bbm Bbm Ab Fm Db G", fuerza=(0.94, 0.98)),
    Seccion("Este intestino es mío", "Clímax", 8, "Cm Ab Fm G Cm Db Bbm G", fuerza=(1.0,)),
    Seccion("Escupe", "B", 8, "Cm,Db Cm,Db Fm,Gb Fm,Gb Cm,Db Bbm,Ab G G", fuerza=(0.92, 0.97)),
    Seccion("Te persigue a ti", "A", 8, "Cm Cm Ab Ab Fm Fm Db G", fuerza=(0.94, 0.98)),
    Seccion("Jadea", "B", 8, "Cm Cm Fm Fm Db Db G G", fuerza=(0.86, 1.0), pausa=(7, 8, 16)),
    Seccion("Todo el cuerpo", "Clímax", 8, "Cm Ab Fm G Cm Db Bbm,G Cm", fuerza=(1.0,)),
    Seccion("Se hunde", "Resolución", 4, "Cm Db G Cm", fuerza=(0.92, 0.84)),
)

T = "1.3333334"
TEMA = partitura({
    "Se asoma": "r/8 C4/2! Eb4/2 C4/4 | r/8 C4/2! Gb4/2 F4/4 | Db4/2! r/2 F4/2! r/2 Ab4/2! r/2 Db5/2! r/2 | B4/1! C5/1 B4/1 C5/1 D5/1! Eb5/1 D5/1 Eb5/1 D5/2! B4/2 G4/2! B4/2",
    "Apártate": "C5/1! G5/1 Eb5/1 C5/1 Db5/2! C5/2 C5/1! G5/1 Eb5/1 C5/1 Bb4/2! C5/2 | C5/1! G5/1 Eb5/1 C5/1 F5/3! Eb5/1 Db5/2! Eb5/2 Db5/2 Bb4/2 | Db5/1! Ab5/1 F5/1 Db5/1 Eb5/2! Db5/2 Db5/1! Ab5/1 F5/1 Db5/1 C5/2! Db5/2 | Gb5/3! F5/1 Eb5/2! C5/2 Gb5/3! F5/1 Eb5/2! Db5/2"
                " | C6/1! G5/1 Eb5/1 C5/1 C6/1! Bb5/1 G5/1 Eb5/1 C6/2! Db6/2 C6/2 G5/2 | Bb5/1! F5/1 Db5/1 Bb4/1 Bb5/1! Ab5/1 F5/1 Db5/1 Bb5/2! C6/2 Db6/2 Bb5/2 | Ab5/3! Bb5/1 C6/2! Ab5/2 Eb5/3! F5/1 Ab5/2! C6/2 | Db6/2! C6/1 Bb5/1 Ab5/2! F5/2 Eb5/2! Db5/2 C5/2! r/2",
    "El taladro": "C5/1! C5/1 C5/1 C5/1 Db5/1! Db5/1 C5/1 C5/1 Eb5/1! Eb5/1 C5/1 C5/1 G5/2! Eb5/2 | C5/1! C5/1 C5/1 C5/1 Db5/1! Db5/1 C5/1 C5/1 G5/1! G5/1 C5/1 C5/1 Bb5/2! Ab5/2 | F5/1! F5/1 F5/1 F5/1 Gb5/1! Gb5/1 F5/1 F5/1 Ab5/1! Ab5/1 F5/1 F5/1 C6/2! Bb5/2 | C6/1! Ab5/1 F5/1 C5/1 C6/1! Ab5/1 F5/1 C5/1 Db6/2! C6/2 Ab5/2! r/2"
                  " | Gb5/1! Gb5/1 Gb5/1 Gb5/1 Ab5/1! Ab5/1 Gb5/1 Gb5/1 Bb5/1! Bb5/1 Gb5/1 Gb5/1 Db6/2! Bb5/2 | Db6/1! Bb5/1 Gb5/1 Db5/1 Db6/1! Bb5/1 Gb5/1 Db5/1 Eb6/2! Db6/2 Bb5/2! r/2 | Ab5/2! F5/1 Ab5/1 Db6/2! Ab5/1 Db6/1 F6/2! Db6/1 F6/1 Ab6/2! F6/2 | Ab5/2! C6/2 Eb6/2! C6/2 G5/1! Ab5/1 G5/1 F5/1 D5/2! B4/2",
    "Bajo la tierra": "r/4 C4/2!^ Eb4/2^ G4/6!^ F4/2^ | Ab4/6!^ F4/2^ Db4/8 | r/4 C4/2!^ Eb4/2^ Bb4/6!^ Ab4/2^ | Gb4/10! r/6 | r/4 F4/2!^ Ab4/2^ C5/6!^ Bb4/2^ | Ab4/6!^ F4/2^ Db5/8 | C5/4!^ Bb4/4^ Ab4/4^ Eb4/4 | D4/4! F4/4 G4/4! r/4",
    "Sale por donde no miras": "C4/1! C5/3 r/2 C4/1! C5/1 Eb5/2! C5/2 r/2 G4/2 | C4/1! C5/3 r/2 G5/2! F5/2 Eb5/2 Db5/2! C5/2 | Bb3/1! Bb4/3 r/2 Bb3/1! Bb4/1 Db5/2! Bb4/2 r/2 F4/2 | Bb3/1! Bb4/3 r/2 F5/2! Eb5/2 Db5/2 C5/2! Bb4/2"
                               " | Ab3/1! Ab4/3 r/2 C5/2! Eb5/2 Ab5/4! G5/2 | F5/1! F4/3 r/2 Ab5/2! F5/2 C6/4! Ab5/2 | Db6/1! Db5/3 r/2 F5/2! Ab5/2 Db6/4! F6/2 | D6/2! B5/2 G5/2! F5/2 D5/2! B4/2 G4/2! r/2",
    "Este intestino es mío": "C5/6! G4/2 C5/4! Eb5/4 | Eb5/6! C5/2 Ab5/8! | F5/6! C5/2 F5/4! Ab5/4 | G5/10! F5/2 D5/4 | Eb5/6! G5/2 C6/8! | Db6/6! C6/2 Ab5/4! F5/4 | Bb5/4! Db6/4 F6/6! Db6/2 | D6/6! C6/2 B5/4! G5/4",
    "Escupe": f"C6/{T}! G5/{T} Eb5/{T} C5/3! r/1 Db6/{T}! Ab5/{T} F5/{T} Db5/3! r/1 | Eb6/{T}! C6/{T} G5/{T} Eb5/3! r/1 F6/{T}! Db6/{T} Ab5/{T} F5/3! r/1 | Ab5/{T}! F5/{T} C5/{T} F5/{T}! C5/{T} Ab4/{T} Bb5/{T}! Gb5/{T} Db5/{T} Gb5/{T}! Db5/{T} Bb4/{T} | C6/4!^ Ab5/4^ Db6/4!^ Bb5/4"
              f" | C5/{T}! Eb5/{T} G5/{T} C6/3! r/1 Db5/{T}! F5/{T} Ab5/{T} Db6/3! r/1 | Db6/{T}! Bb5/{T} F5/{T} Db5/3! r/1 C6/{T}! Ab5/{T} Eb5/{T} C5/3! r/1 | B4/{T}! D5/{T} F5/{T} G5/{T}! F5/{T} D5/{T} F5/{T}! G5/{T} B5/{T} D6/{T}! B5/{T} G5/{T} | F6/3!^ D6/1^ B5/2!^ G5/2 F5/2! D5/2 r/4",
    "Te persigue a ti": "C5/2!^ Eb5/2^ G5/2^ Eb5/2^ C6/6!^ Bb5/2 | G5/2!^ F5/2^ Eb5/2^ Db5/2^ C5/6! r/2 | Ab4/2!^ C5/2^ Eb5/2^ C5/2^ Ab5/6!^ G5/2 | Eb5/2!^ F5/2^ Ab5/2^ Bb5/2^ C6/6! r/2 | F5/2!^ Ab5/2^ Bb5/2^ Ab5/2^ C6/6!^ Bb5/2 | Ab5/2!^ G5/2^ F5/2^ Eb5/2^ C5/6! r/2"
                        " | Db5/2! F5/2 Ab5/2 F5/2 Db5/2! Ab4/2 Db5/2 F5/2 | G5/2! F5/2 D5/2 B4/2 G5/4! G4/4",
    "Jadea": "C4/2! r/2 Eb4/2 r/6 C4/2! r/2 | r/4 G4/3! F4/1 Eb4/4 r/4 | F4/2! r/2 Ab4/2 r/6 F4/2! r/2 | r/4 C5/3! Bb4/1 Ab4/4 r/4 | Db4/2! F4/2 r/4 Ab4/2! F4/2 r/4 | Db5/2! Ab4/2 r/4 F4/2! Db5/2 r/4 | G4/2! B4/2 D5/2! B4/2 G4/2! B4/2 D5/2! B4/2 | D5/2! D5/2 D5/2! D5/2 r/8",
    "Todo el cuerpo": "C6/1! G5/1 Eb5/1 C5/1 C6/4! G5/2 C6/2 Eb6/4! | Eb6/2! C6/2 Ab5/2 C6/2 Eb6/3! F6/1 Eb6/2 C6/2 | F6/1! C6/1 Ab5/1 F5/1 F6/4! C6/2 F6/2 Ab6/4! | G6/4! F6/2 D6/2 B5/2! D6/2 F6/2 D6/2 | Eb6/2! C6/2 G5/2 C6/2 Eb6/2! G6/2 Eb6/2 C6/2 | Db6/2! F6/2 Ab6/4! F6/2 Db6/2 Ab5/4!"
                      " | Bb5/2! Db6/2 F6/2 Db6/2 D6/2! B5/2 G5/2 F5/2 | Eb5/1! G5/1 C6/1 Eb6/1 C6/1! G5/1 Eb5/1 C5/1 C6/4! C5/2! r/2",
    "Se hunde": "C5/6!^ G4/2^ Eb4/8 | Db4/4! F4/4 Ab4/6! r/2 | r/4 G4/4!^ F4/4^ D4/4 | C4/10! r/6",
})
OCTAVA = partitura({   # el órgano y el serpentón, debajo: la voz de una bestia enorme
    "Este intestino es mío": "C4/6! G3/2 C4/4! Eb4/4 | Eb4/6! C4/2 Ab4/8! | F4/6! C4/2 F4/4! Ab4/4 | G4/10! F4/2 D4/4 | Eb4/6! G4/2 C5/8! | Db5/6! C5/2 Ab4/4! F4/4 | Bb4/4! F4/4 Db5/6! Bb4/2 | D5/6! C5/2 B4/4! G4/4",
    "Todo el cuerpo": "C4/6! G3/2 C4/4! Eb4/4 | Eb4/6! C4/2 Ab4/8! | F4/6! C4/2 F4/4! Ab4/4 | G4/10! F4/2 D4/4 | Eb4/6! G4/2 C5/8! | Db5/6! C5/2 Ab4/4! F4/4 | Bb4/8! D5/8! | C5/4! G4/4 C4/6! r/2"})
DETRAS = partitura({   # el que persigue: lo mismo, un compás después
    "Te persigue a ti": "r/16 | C5/2! Eb5/2 G5/2 Eb5/2 C6/6! Bb5/2 | r/16 | Ab4/2! C5/2 Eb5/2 C5/2 Ab5/6! G5/2 | r/16 | F5/2! Ab5/2 Bb5/2 Ab5/2 C6/6! Bb5/2 | Ab5/2! F5/2 Db5/2 F5/2 Ab5/2! F5/2 Ab5/2 Db6/2 | B5/2! G5/2 F5/2 D5/2 B4/4! D5/4",
    "Bajo la tierra": "r/16 | r/10 F5/1! Ab5/1 F5/4 | r/16 | r/10 Eb5/1! Gb5/1 C6/4 | r/16 | r/10 F5/1! Ab5/1 Db6/4 | r/16 | r/8 B5/1! D6/1 B5/1 G5/1 F5/1! D5/1 B4/2",
    "Jadea": "r/16 | r/12 G5/1! Eb5/1 C5/2 | r/16 | r/12 C6/1! Ab5/1 F5/2 | r/4 Db6/1! Ab5/1 F5/2 r/4 Db6/1! Ab5/1 F5/2 | r/4 F6/1! Db6/1 Ab5/2 r/4 Ab6/1! F6/1 Db6/2 | r/16 | r/16"})
RIFF = partitura({   # hierro y rugido: la locomotora
    "Se asoma": "C3/2! r/14 | C3/2! r/2 Db3/2! r/10 | Db3/2! r/2 Db3/2! r/2 F3/2! r/2 Ab3/2! r/2 | G3/1! G3/1 G3/1 G3/1 G3/1! G3/1 G3/1 G3/1 B3/2! B3/2 D4/2! D4/2",
    "Apártate": "C3/1! C3/1 r/1 C3/1! C3/1 r/1 C3/2! C3/1! C3/1 r/1 Eb3/1! C3/1 r/1 Db3/2! | C3/1! C3/1 r/1 C3/1! C3/1 r/1 C3/2! F3/2! Eb3/2 Db3/2! Bb2/2 | Db3/1! Db3/1 r/1 Db3/1! Db3/1 r/1 Db3/2! Db3/1! Db3/1 r/1 F3/1! Db3/1 r/1 C3/2! | Gb3/3! Eb3/3! C3/2! Gb3/3! Eb3/3! Db3/2!"
                " | C3/1! C3/1 r/1 C3/1! C3/1 r/1 C3/2! G3/2! Eb3/2 C3/2! Eb3/2 | Bb2/1! Bb2/1 r/1 Bb2/1! Bb2/1 r/1 Bb2/2! F3/2! Db3/2 Bb2/2! Db3/2 | Ab3/3! Eb3/3! C3/2! Ab3/3! Eb3/3! C3/2! | Db3/2! F3/2 Ab3/2! F3/2 C3/2! Eb3/2 G3/2! r/2",
    "El taladro": "C3/3! r/1 C3/3! r/1 C3/2! r/2 Gb3/2! F3/2 | C3/3! r/1 C3/3! r/1 C3/2! r/2 G3/2! F3/2 | F3/3! r/1 F3/3! r/1 F3/2! r/2 C4/2! Bb3/2 | F3/2! r/2 Ab3/2! r/2 C4/4! F3/4! | Gb3/3! r/1 Gb3/3! r/1 Gb3/2! r/2 Db4/2! Bb3/2 | Gb3/2! r/2 Bb3/2! r/2 Db4/4! Gb3/4! | Db3/2! Db3/2 F3/2! F3/2 Ab3/2! Ab3/2 Db4/2! Db4/2 | Ab3/2! Ab3/2 C4/2! C4/2 G3/2! G3/2 B3/2! r/2",
    "Sale por donde no miras": "r/4 C3/2! r/6 Eb3/2! C3/2 | r/4 C3/2! r/2 G3/2! F3/2 Eb3/2! Db3/2 | r/4 Bb2/2! r/6 Db3/2! Bb2/2 | r/4 Bb2/2! r/2 F3/2! Eb3/2 Db3/2! C3/2 | r/4 Ab3/2! r/2 C4/2! Ab3/2 Eb3/4! | r/4 F3/2! r/2 Ab3/2! F3/2 C3/4! | r/4 Db3/2! r/2 F3/2! Ab3/2 Db4/4! | G3/2! G3/2 r/4 G3/2! G3/2 B3/2! r/2",
    "Este intestino es mío": "C3/2! r/4 C3/1 C3/1 G3/2! r/4 C3/2 | Ab2/2! r/4 Ab2/1 Ab2/1 Eb3/2! r/4 Ab3/2 | F3/2! r/4 F3/1 F3/1 C4/2! r/4 F3/2 | G3/2! r/4 G3/1 G3/1 D4/2! B3/2 G3/2! F3/2 | C3/2! r/4 C3/1 C3/1 G3/2! r/4 C4/2 | Db3/2! r/4 Db3/1 Db3/1 Ab3/2! r/4 F3/2 | Bb2/2! r/4 Bb2/1 Bb2/1 F3/2! r/4 Bb3/2 | G3/2! G3/2 B3/2! B3/2 D4/2! D4/2 F4/2! D4/2",
    "Escupe": f"C3/{T}! C3/{T} C3/{T} r/4 Db3/{T}! Db3/{T} Db3/{T} r/4 | r/4 C3/{T}! Eb3/{T} G3/{T} r/4 Db3/{T}! F3/{T} Ab3/{T} | F3/4! C3/4 Gb3/4! Db3/4 | F3/{T}! F3/{T} F3/{T} Ab3/{T}! F3/{T} C3/{T} Gb3/{T}! Gb3/{T} Gb3/{T} Bb3/{T}! Gb3/{T} Db3/{T} | C3/{T}! C3/{T} C3/{T} r/4 Db3/{T}! Db3/{T} Db3/{T} r/4"
              f" | r/4 Bb2/{T}! Db3/{T} F3/{T} r/4 Ab3/{T}! C4/{T} Eb4/{T} | G3/4! G3/4! B3/4! D4/4! | G3/2! G3/2 r/2 G3/2! B3/2 G3/2 r/4",
    "Te persigue a ti": "C3/2! C3/1 C3/1 C3/2! C3/1 C3/1 Eb3/2! C3/1 C3/1 G3/2! Eb3/2 | r/8 C3/2! C3/1 C3/1 Eb3/2! G3/2 | Ab2/2! Ab2/1 Ab2/1 Ab2/2! Ab2/1 Ab2/1 C3/2! Ab2/1 Ab2/1 Eb3/2! C3/2 | r/8 Ab2/2! Ab2/1 Ab2/1 C3/2! Eb3/2 | F3/2! F3/1 F3/1 F3/2! F3/1 F3/1 Ab3/2! F3/1 F3/1 C4/2! Ab3/2 | r/8 F3/2! F3/1 F3/1 Ab3/2! C4/2 | Db3/2! Db3/1 Db3/1 F3/2! F3/1 F3/1 Ab3/2! Ab3/1 Ab3/1 Db4/2! Ab3/2 | G3/2! G3/1 G3/1 B3/2! G3/1 G3/1 D4/4! G3/2! r/2",
    "Jadea": "C3/2! r/14 | r/12 C3/2! Eb3/2 | F3/2! r/14 | r/12 F3/2! Ab3/2 | Db3/2! r/6 Db3/2! r/6 | Db3/2! r/2 F3/2! r/2 Ab3/2! r/2 Db4/2! r/2 | G3/1! G3/1 G3/1 G3/1 G3/1! G3/1 G3/1 G3/1 B3/1! B3/1 B3/1 B3/1 D4/1! D4/1 D4/1 D4/1 | F4/2! F4/2 F4/2! F4/2 r/8",
    "Todo el cuerpo": "C3/1! C3/1 r/1 C3/1! C3/1 r/1 C3/2! G3/2! Eb3/2 C3/2! Bb2/2 | Ab2/1! Ab2/1 r/1 Ab2/1! Ab2/1 r/1 Ab2/2! Eb3/2! C3/2 Ab2/2! C3/2 | F3/1! F3/1 r/1 F3/1! F3/1 r/1 F3/2! C4/2! Ab3/2 F3/2! C3/2 | G3/3! G3/3! B3/2! D4/3! B3/3! G3/2! | C3/2! C3/1 C3/1 Eb3/2! C3/1 C3/1 G3/2! C3/1 C3/1 C4/2! G3/2 | Db3/3! Db3/3! F3/2! Ab3/3! F3/3! Db3/2! | Bb2/2! Db3/2 F3/2! Bb3/2 G3/2! B3/2 D4/2! F4/2 | C3/2! G3/2 C3/2! G3/2 C3/4! C3/2! r/2",
    "Se hunde": "C3/2! r/14 | Db3/2! r/6 Db3/2! r/6 | G3/2! r/2 G3/2! r/10 | C3/2! r/2 C3/2! r/10"})

BAJO = {
    "Se asoma": "R-------........ R-------....D-.. R...R...R...R... RrrrRrrrRrrrRrrr", "Apártate": "R.rR.rR.R.rR.rD. R.rR.rR.C.t.D.r. R.rR.rR.R.rR.rD. R..T..V.R..T..D. R.rR.rO.V.t.R.t. R.rR.rO.V.t.R.t. R..V..T.R..V..T. R.t.V.t.R.t.V...",
    "El taladro": "R...R...R...V.c. R...R...R...V.c. R...R...R...V.c. R.r.T.t.V...R... R...R...R...V.t. R.r.T.t.V...R... R.r.T.t.V.v.O.o. R.r.T.t.R.r.T...", "Bajo la tierra": "R-----------.... R-------V------- R-----------.... R---------...... R-----------.... R-------V------- R---V---R---V--- R...R...R.r.r...",
    "Sale por donde no miras": "R...O.........R. R...O...V.t.R.r. R...O.........R. R...O...V.t.R.r. R...O...V.v.R... R...O...V.v.R... R...O...V.v.O... R.r...R.r...T...", "Este intestino es mío": "R.....rrV.....r. R.....rrV.....r. R.....rrV.....r. R.....rrV.t.R.l. R.....rrV.....o. R.....rrV.....t. R.....rrV.....o. R.r.T.t.V.v.S.v.",
    "Escupe": "R--...R--... ...R.t...R.t R..V..R..V.. RrrTrvRrrTrv R--...R--... ...R.t...R.t R..R..T..V.. R.r..rT.r...", "Te persigue a ti": "R.rrR.rrT.rrV.t. ........R.rrT.v. R.rrR.rrT.rrV.t. ........R.rrT.v. R.rrR.rrT.rrV.t. ........R.rrT.v. R.rrT.ttV.vvO.v. R.rrT.rrV...R...",
    "Jadea": "R............... ............R.t. R............... ............R.t. R.......R....... R...T...V...O... RrrrRrrrTtttVvvv S.s.S.s.........", "Todo el cuerpo": "R.rR.rR.V.t.R.l. R.rR.rR.V.t.R.t. R.rR.rR.V.t.R.l. R..R..T.V..T..R. R.rrT.rrV.rrO.v. R..R..T.V..T..R. R.t.V.o.R.t.V.s. R.v.R.v.R...R...",
    "Se hunde": "R-----------.... R-------R------- R---R---........ R-----------....",
}
RUGE = {"Se asoma": "R-----------.... ........V------- . R-------V-------", "Bajo la tierra": ". ....R-------.... . ........R------- . ....V-------.... . R-------........", "Jadea": "....R---.....r-- . ....R---.....r-- . . . R-------V------- .", "Se hunde": "R-----------.... . R-------........ ....R-------....", "Escupe": ". . ........V------- . . . R-------........ .", "Este intestino es mío": "........R---.... ........V---.... ........R---.... . ........R---.... ........V---.... ........R---.... .", "Todo el cuerpo": ". ............V--- . ............V--- . ............V--- . ."}
CULEBRA = {"Apártate": ". ........R^-v^t^r-.. . ........R^-v^t^r-..  . ........R^-v^t^r-.. . .", "El taladro": ". . ............R^-v^- r-------........ . ............R^-v^- r-------........ .", "Sale por donde no miras": ". ......R^-v^t^r-.... . ......R^-v^t^r-.... . ......V^-o^v^t-.... . .", "Todo el cuerpo": "R^---v^---t^---r--- . R^---v^---t^---r--- . R^---v^---t^---r--- . . ."}

RITMO = bateria({
    "barril": {"Se asoma": "1000 1010 1111 iiii", "Apártate": "1h1h 1h1h hh1h AA4A 1h1h 1h1h h1h1 hhh0", "El taladro": "11ih 11ih 1hih hhhh 11ih hhhh hhii hhh1", "Sale por donde no miras": "J01h J0hh 010J hhhh J01h J0Ah iJ00 hhhh", "Este intestino es mío": "7040 7044 7040 7074 7040 7044 7Ka0 hhhh",
               "Escupe": "X.....X..... ...X.X...X.X X..X..X..X.. XxxX.XXxxX.X X.....X..... ...X.X...X.X X..X..X..X.. X.X..X...X..", "Te persigue a ti": "dddh 00dh ddd1 00hh dddh 00dh dddd d1i0", "Jadea": "1000 0004 1000 0004 1010 1h1h iiii hh00", "Todo el cuerpo": "dhdh AAhh dhdh A4A4 dddd AAhh hhhh dd1h", "Se hunde": "1000 1010 h010 1000"},
    "cueva": {"Bajo la tierra": "1000 0010 000g 1000 0040 1000 g000 1111", "Este intestino es mío": "1000 1000 1000 1000 1000 1000 1000 1111", "Se hunde": "1000 . 1000 ."},
    "rocas": {"Se asoma": ". 0001 . 00ii", "Apártate": "0101 0101 0101 0b0b 0101 0101 0v0v 01i0", "El taladro": "0101 0101 0101 001h 0101 001h 0101 0i0i", "Bajo la tierra": ". 0000 0001 . . 0100 . 00hh", "Sale por donde no miras": "0010 0101 0010 0101 0010 0101 0010 0i0i",
              "Este intestino es mío": "0010 0010 0010 0011 0010 0010 0010 1ihi", "Escupe": "...X.....X.. X.....X..... ...X..X..X.. ......X..X.. ...X.....X.. X.....X..... .X..X..X..X. ..X..X.X..XX", "Te persigue a ti": "0101 0h01 0101 0h01 0101 0h01 0101 01ii", "Jadea": "0010 . 0010 . 0101 0101 1111 i100", "Todo el cuerpo": "0101 0v0v 0101 0v0i 0101 0v0v hhhh 01ii", "Se hunde": "0010 . 0010 ."},
    "corteza": {"Apártate": "yyyy yyyy . zz00 yyyy yyyy . 00ii", "El taladro": "7777 . 7777 . 7777 . 7777 .", "Sale por donde no miras": ". y0yy . yyyy . y0yy . 7777", "Este intestino es mío": "0yyy 0yyy 0yyy yyyy 0yyy 0yyy 7777 iiii", "Te persigue a ti": "llll 00ll llll 00ll llll 00ll llll l000", "Todo el cuerpo": "llll . llll . llll . llll .", "Bajo la tierra": "0000 y000 . 00y0 . . 0y0y yyyy"},
    "cadena": {"Apártate": "5555 . aaaa . 5555 . aaaa .", "Este intestino es mío": "a0a0 . a0a0 . a0a0 . aaaa .", "Te persigue a ti": "5555 . 5555 . 5555 . 5555 .", "Todo el cuerpo": "aaaa 5555 aaaa . aaaa 5555 7777 ."}, "lodo": {"Bajo la tierra": "0010 1000 0100 0001 . 0010 0100 .", "Jadea": "0100 0010 0100 0010 . . . .", "Escupe": "...x.....x.. . x..x..x..x.. . ...x.....x.. . . ."},
    "cascarón": {"Sale por donde no miras": "0000 . 1000 . 0001 . 0100 .", "Escupe": ". . . x..x..x..x.. . . XxxXxxXxxXxx ."}, "tubos": {"El taladro": ". 0b0b . 5555 . 0b0b . .", "Apártate": ". . . 5a5a . . bcba ."},
    "muelas": {"Apártate": "1000 . 1000 . 1000 . 1000 .", "Este intestino es mío": "1000 1000 1000 1010 1000 1000 1010 1111", "Todo el cuerpo": "1000 1000 1000 1010 1000 1000 1010 1010", "El taladro": "1000 . . 0010 1000 . . 0010", "Sale por donde no miras": "1000 . 1000 . 1000 . 1000 .", "Bajo la tierra": ". 0010 . 0001 . 0100 . .", "Te persigue a ti": "1000 . 1000 . 1000 . 1000 .", "Escupe": "1000 . 1000 . 1000 . 1000 .", "Se hunde": "1000 . 0010 ."},
})

FICHA = jefe(
    nombre="Digestivo_Lombriz", titulo="¡Apártate!", idea="una locomotora de barro que embiste, taladra y jura que todo el intestino es suyo", bpm=156, tonica=0, escala=ESCALA, forma=FORMA, tema=TEMA,
    protagonistas=(
        voz("serpentón", "serpenton", tema("Se asoma", "Bajo la tierra", "Jadea", "Se hunde"), tema=True),
        linea("ácido", "ácido", tema("Apártate", "El taladro", "Sale por donde no miras", "Este intestino es mío", "Escupe", "Todo el cuerpo"), curva={"Apártate": (0.5, 0.72), "El taladro": (0.4, 0.9), "Sale por donde no miras": (0.55, 0.8), "Este intestino es mío": 0.8, "Escupe": (0.6, 0.95), "Todo el cuerpo": 0.9}, tema=True, puerta=0.84),
        linea("su voz", "voz de serpiente", tema("Te persigue a ti"), curva={"Te persigue a ti": (0.6, 0.95)}, tema=True, puerta=0.95),
        voz("la bestia", "órgano de tubos", escrito(OCTAVA), vel=0.88, puerta=0.95), voz("la bestia", "serpenton", escrito(OCTAVA), g=0.9),
        linea("el que viene detrás", "ácido", escrito(DETRAS), curva={"Te persigue a ti": (0.4, 0.8)}, otro=0.35, puerta=0.8),
        bajo("bajo ácido", "bajo ácido", BAJO, 33, ESCALA, puerta=0.7, curva={"Se asoma": (0.05, 0.5), "Apártate": (0.38, 0.52), "El taladro": (0.35, 0.7), "Bajo la tierra": (0.05, 0.2), "Sale por donde no miras": (0.4, 0.6), "Este intestino es mío": 0.5, "Escupe": (0.4, 0.65), "Te persigue a ti": (0.45, 0.62), "Jadea": (0.08, 0.8), "Todo el cuerpo": 0.64, "Se hunde": (0.4, 0.05)}),
        bajo("sub", "sub", {k: BAJO[k] for k in ("Se asoma", "Bajo la tierra", "Este intestino es mío", "Jadea", "Se hunde")}, 33, ESCALA),
    ),
    secundarios=(
        acordes("hierro", "dron de hierro", {"Se asoma": figura("*---------------", v=0.5), "Apártate": figura("*--*--*---------", "........*--*--*-", v=0.66), "El taladro": figura("*-------*-------", v=0.6), "Bajo la tierra": figura("*---------------", v=0.42), "Este intestino es mío": figura("*-----*-*-------", "*-----*-*---*---", v=0.76), "Todo el cuerpo": figura("*--*--*-*-------", v=0.76), "Jadea": figura("*---............", "................", v=0.5), "Se hunde": None}, entre=(48, 65), abre=0.5),
        acordes("piedras", "litófono", {"Apártate": figura("................", "0..1..2.........", v=0.6), "Bajo la tierra": figura("0..1..2...1.....", "......2..1..0...", v=0.66), "Sale por donde no miras": figura("....0.1.2.......", "0.1.2.0.1.2.0.1.", v=0.62), "Escupe": figura("012012012012", "............", v=0.62), "Jadea": figura("......0..1..2...", v=0.6), "Te persigue a ti": figura("0120120120120120", "................", v=0.58), "Se asoma": figura("0...1...2...1...", v=0.55), "Se hunde": figura("0..1..2.........", v=0.6)}, entre=(64, 82)),
        acordes("tubos soplados", "órgano de tubos", {"Sale por donde no miras": figura("..*...*...*...*.", v=0.62), "Escupe": figura("...*.....*..", "*.....*.....", v=0.62), "Te persigue a ti": figura("*...*...*...*...", "*-------........", v=0.62), "Todo el cuerpo": figura("................", "..*...*...*...*.", v=0.64), "El taladro": figura("................", "..*.*...*.*.....", v=0.6)}, entre=(52, 68), puerta=0.8, abre=0.45),
        voz("locomotora", "tubo", escrito(RIFF), g=0.8, vel=0.88), voz("locomotora", "dron de hierro", escrito(RIFF), vel=0.88, puerta=0.86),
        linea("rugido", "rugido", relativa(grados(RUGE), 31, ESCALA), puerta=0.92),
        linea("culebra", "voz de serpiente", relativa(grados(CULEBRA), 48, ESCALA), otro=0.75, puerta=0.95),
    ),
    percusion=RITMO, motivo=Motivo((0, 1, 2, 3, 4, 6), (1, 1, 1, 1, 2, 2), "R! 5 3 R b2! R"),
    ambiente=(
        capa_de_fondo("la caverna", "caverna", lambda c: id_.cueva(c.p.n, 5, 12), 0.6),
        pasan("algo escarba", "lejos", {
            "Se asoma": "0.0 reptar .9 -.5 | 1.0 tierra .9 .4 | 2.0 roca .7 -.4 | 3.0 rugido .8 0", "Apártate": "1.8 lodo .7 .5 | 3.8 roca .6 -.5 | 5.8 lodo .7 -.5 | 7.0 tierra .8 .3", "El taladro": "0.0 carraca .7 -.4 | 2.0 carraca .7 .4 | 4.0 carraca .7 -.4 | 6.0 carraca .8 .4",
            "Bajo la tierra": "0.0 tierra 1 -.7 | 1.0 reptar .9 -.4 | 2.4 tierra 1 .6 | 3.8 cria .5 -.6 | 4.0 reptar .9 .5 | 5.8 tierra 1 -.2 | 6.8 cria .5 .6 | 7.0 tierra 1 .3", "Sale por donde no miras": "0.0 roca .8 -.8 | 1.8 lodo .7 .6 | 2.0 roca .8 .8 | 4.0 roca .8 -.5 | 5.8 lodo .7 -.6 | 6.0 roca .8 .5",
            "Este intestino es mío": "0.0 rugido .8 0 | 4.0 rugido .8 0", "Escupe": "0.8 siseo .5 .6 | 1.8 lodo .7 -.6 | 3.0 burbujas .6 .5 | 5.0 siseo .5 -.6 | 6.8 lodo .7 .6", "Te persigue a ti": "0.0 reptar .8 -.8 | 2.0 reptar .8 .8 | 4.0 reptar .8 -.8 | 6.0 reptar .8 .8",
            "Jadea": "0.4 soplo .7 -.3 | 1.8 soplo .6 .3 | 2.4 soplo .7 -.3 | 3.8 soplo .7 .3 | 4.8 cria .5 .6 | 6.0 tierra 1 0", "Todo el cuerpo": "0.0 rugido .8 0 | 4.0 reptar .8 0", "Se hunde": "0.8 lodo .8 -.4 | 1.8 tierra .9 .4 | 2.8 reptar .9 -.3 | 3.8 gota .6 .5"}),
        *bateria({"corteza:pasos en el lodo": {"Se asoma": "0909 9090 aaaa 7777", "Apártate": "aaaa bcbc aaaa a0a0 aaaa bcbc aaaa 9900", "El taladro": "7070 7070 7070 aaaa 7070 aaaa 7777 aa00", "Bajo la tierra": "9000 0090 0909 9000 0090 9090 9999 aaaa", "Sale por donde no miras": "j0aa j0aa j0aa bcbc j0aa bcbc aaaa 9900",
                                               "Este intestino es mío": "9099 9099 9099 aaaa 9099 9099 aaaa 7777", "Escupe": "x..x..x..x.. x.xx.xx.xx.x", "Te persigue a ti": "llll 00ll llll 00ll llll 00ll llll 9900", "Jadea": "9000 0009 9000 0009 9090 aaaa 7777 aa00", "Todo el cuerpo": "aaaa bcbc aaaa bcbc llll bcbc 7777 9900", "Se hunde": "9090 9000 9009 9000"}}),
    ),
    climax=llegadas({
        "Se asoma": "presion 12 .3 > hondo:24 .45", "Apártate": "rugido 14 .4 > hondo:24 .48 + muela .7 + roca .5 > corteza x...x...x.x.xxxx .35", "El taladro": "carraca 12 .4 > hondo:24 .42 + reja .35", "Bajo la tierra": "- > hondo:24 .5 + zambullida .4", "Sale por donde no miras": "presion 12 .45 > hondo:24 .48 + roca .7 + muela .5",
        "Este intestino es mío": "rugido 24 .45 > hondo:24 .55 + muela .8 + gong:36 .4 > rocas x..x..x..x..xxxx .35", "Escupe": "burbujas 14 .45 > hondo:24 .42", "Te persigue a ti": "remolino 12 .4 > hondo:24 .45 + muela .6", "Jadea": "- > hondo:24 .48 + lamina .3",
        "Todo el cuerpo": "rugido 18 .5 > hondo:24 .55 + muela .9 + gong:36 .4 + roca .6", "Se hunde": "- > hondo:24 .5 + zambullida .5"}),
    mesa_="""
        M serpentón 0 serpentón tema
        M ácido 0 ácido tema
        M su_voz 0 serpiente tema sala=-11
        M la_bestia -2.5 tubos hueco=120-6000 cede=2
        M el_que_viene_detrás -5 ácido pan=.35 cede=3
        B bajo_ácido 1.5 bajo hueco=34-3400
        P rocas -1 tambor hueco=80-12000 eq=3200/3/.7 sala=-13
        P cadena -6 agudos hueco=2600-15500
        B sub -3 sub
        R hierro -6.5 hierro
        R piedras -5.5 piedra ancho=1.5 cede=3
        R tubos_soplados -6 tubos hueco=170-3800 ancho=1.4 cede=4
        C locomotora 0 riff
        C rugido -3 rugido
        C culebra -4.5 serpiente pan=-.35 cede=4
        C llegadas 0 llegadas
        A caverna -10 textura hueco=150-3500
        A lejos -3 lejos hueco=70-8000 sala=-7
        A pasos_en_el_lodo -5.5 golpes_lejanos hueco=90-6000
    """,
    espacio=Espacio(salas={A: (3.4, 4800), R: (2.1, 5000), M: (1.5, 6500), B: (0.4, 1500), P: (0.9, 7000), C: (1.4, 6000)}, resonancias=((262, 0.4, 2), (523, 0.35, 2)), eco=3, bombeo=0.09),
    cortes={("Apártate", 7): "##############..", ("Escupe", 7): "############....", ("Todo el cuerpo", 7): "##############.."},
)
