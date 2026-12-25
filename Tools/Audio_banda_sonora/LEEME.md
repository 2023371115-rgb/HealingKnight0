# Banda sonora de Healing Knight

Las 22 canciones nuevas, compuestas desde cero, y los remates de las 26. Los cuatro pilotos aprobados siguen en `Audio_mundos_v2`: esta
carpeta no los toca.

| Mundo | Canción | Carpeta en el juego | Compases | Dura | BPM y tono | Ficha |
| --- | --- | --- | --- | --- | --- | --- |
| Boca | La fortaleza de los colmillos | `Digestivo_Boca` | 72 | 2:19 | 124, La dórico | `boca.py` |
| Intestino delgado | El bosque encantado | `Digestivo_IntestinoDelgado` | 80 | 2:32 | 126, Mi dórico | `delgado.py` |
| Intestino grueso | Las cavernas de la serpiente | `Digestivo_IntestinoGrueso` | 80 | 2:28 | 130, Do frigio con la quinta rebajada | `grueso.py` |
| Jefe del Digestivo | El hambre | `Digestivo_Jefe` | 72 | 2:09 | 134, Re frigio dominante | `jefe_digestivo.py` |
| Nariz | El paso de la ventisca | `Respiratorio_Nariz` | 80 | 2:21 | 136, Re lidio | `nariz.py` |
| Pulmones | El archipiélago de las nubes | `Respiratorio_Pulmones` | 80 | 2:19 | 138, La mixolidio | `pulmones.py` |
| Amígdalas | La orden de los caballeros | `Respiratorio_Amigdalas` | 80 | 2:21 | 136, La dórico | `amigdalas.py` |
| Jefe del Respiratorio | Sin aliento | `Respiratorio_Jefe` | 72 | 1:59 | 145, Fa frigio dominante | `jefe_respiratorio.py` |
| Cerebro | La torre del archimago | `Nervioso_Cerebro` | 96 | 2:12 | 174, Mi frigio dominante | `cerebro.py` |
| Hipocampo | La biblioteca de los recuerdos | `Nervioso_Hipocampo` | 96 | 2:12 | 174, Si bemol menor | `hipocampo.py` |
| Ojo | El palacio del tirano | `Nervioso_Ojo` | 88 | 2:12 | 160, Fa sostenido menor armónico | `ojo.py` |
| Jefe del Nervioso | Rabia | `Nervioso_Jefe` | 88 | 2:00 | 176, Mi menor con tritono | `jefe_nervioso.py` |
| Bazo | El cementerio sagrado | `Circulatorio_Bazo` | 72 | 2:34 | 112, Sol pentatónico menor | `bazo.py` |
| Corazón | La gran forja | `Circulatorio_Corazon` | 80 | 2:21 | 136, Mi menor | `corazon.py` |
| Arterias y venas | La persecución del dragón | `Circulatorio_ArteriasVenas` | 72 | 2:19 | 124, La menor | `arterias.py` |
| Jefe del Circulatorio | La marea roja | `Circulatorio_Jefe` | 72 | 2:03 | 140, Mi frigio dominante | `jefe_circulatorio.py` |
| Gran Trombo | El tapón | `Circulatorio_GranTrombo` | 72 | 2:13 | 130, Re menor con la quinta rebajada | `gran_trombo.py` |
| Paciente 000 | El castillo del rey demonio | `Final_Paciente000` | 88 | 2:12 | 160, Re menor armónico | `paciente.py` |
| Homúnculo, fase 1 | Proliferación | `Final_Fase1` | 72 | 2:11 | 132, Re menor armónico | `fase1.py` |
| Homúnculo, fase 2 | Mutación | `Final_Fase2` | 72 | 2:02 | 142, Re se tuerce: tonos enteros y tritonos | `fase2.py` |
| Homúnculo, fase 3 | Angiogénesis | `Final_Fase3` | 80 | 2:12 | 146, Re menor armónico | `fase3.py` |
| Homúnculo, fase 4 | Colapso celular | `Final_Fase4` | 96 | 2:12 | 174, Re de menor a mayor | `fase4.py` |

Los minijefes no llevan canción propia: el juego toca la del jefe de su sistema sin la capa Melodía.

## Usar los scripts

Necesitan Python 3, numpy, scipy y ffmpeg, como los de siempre. Ninguno sabe escribir en `Assets`.

```
python banda_sonora.py --lista            la forma de cada canción, sin sintetizar
python banda_sonora.py --revisar          notas contra acordes y registros, sin guardar
python banda_sonora.py --mundo cerebro    rehace una (los nombres son los de las fichas), unos 3 minutos
python remates.py                         rehace los 69 remates, medio minuto
python remates.py --mundo ojo             solo los de un mundo
python motivos.py                         los motivos y con quién se comparan
python identidades.py                     la tabla de los mundos y las parejas que más se parecen
python pruebas.py --rapidas               las pruebas que no sintetizan canciones enteras
python pruebas.py                         todas (más de media hora)
```

Cada canción pide entre 2 y 3 GB de memoria. `--procesos 2` hace dos a la vez. Dos ejecuciones dan el mismo audio, muestra por muestra.

## Archivos

- Una ficha por canción (la última columna de la tabla), con su forma, sus melodías, quién toca qué y su mezcla.
- `remates.py`: Victoria, Elite, EliteVencido, Entrada y Minijefe_Victoria, con los instrumentos de cada mundo.
- `instrumentos_digestivo.py`, `instrumentos_respiratorio.py`, `instrumentos_nervioso.py`, `instrumentos_circulatorio.py` e
  `instrumentos_final.py`: los instrumentos nuevos de cada sistema. `voces_mundos.py`: los que ligan una frase entera.
- `taller.py`: atajos para escribir las fichas. `forma_mundos.py` y `mesa_mundos.py`: la forma y la mezcla, como en los pilotos.
- `canciones/<carpeta>/`: lo que lee el juego. `escuchas/<carpeta>/`: la canción completa y su ficha con todos los números.
