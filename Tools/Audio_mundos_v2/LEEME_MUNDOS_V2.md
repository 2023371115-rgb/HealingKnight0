# Mundos de Healing Knight, versión 2: más largos, más variados y más limpios

Los mismos cuatro prototipos, desarrollados. **Ninguno se instala en el juego**: estos scripts solo escriben en `prototipos/` y
rechazan cualquier carpeta `Assets`. La versión 1 sigue intacta en `Audio_mundos_v1`.

| Mundo | Carpeta en `prototipos/` | Antes | Ahora | BPM |
| --- | --- | --- | --- | --- |
| La cámara corrosiva | `Digestivo_Estomago_CamaraCorrosiva` | 32 compases, 1:00 | 72 compases, 2:15 | 128 |
| La marcha del aire | `Respiratorio_Traquea_MarchaDelAire` | 32 compases, 0:56 | 80 compases, 2:19 | 138 |
| Sobrecarga neuronal | `Nervioso_Medula_SobrecargaNeuronal` | 32 compases, 0:45 | 96 compases, 2:14 | 172 |
| El santuario de filtración | `Circulatorio_Rinon_SantuarioDeFiltracion` | 32 compases, 1:11 | 64 compases, 2:22 | 108 |

BPM, swing, tonalidad y las seis capas no cambian. Los 32 compases de partida siguen dentro, con sus acordes y su tema (la prueba
`partida` lo comprueba nota por nota). Lo añadido son secciones nuevas, con melodía propia en la misma tonalidad.

Cada carpeta trae las seis capas en OGG, `manifest.json` y `prototipo.json` (la forma con sus tiempos, las medidas y las huellas del
audio). `escucha/` tiene la mezcla explorando, peleando y en una partida simulada; no viaja en el paquete, se hace al correr el script.

## Uso

Necesita Python 3, numpy, scipy y ffmpeg, lo mismo que los scripts de siempre.

```
python mundos_v2.py --lista              la forma de cada mundo, con sus tiempos y acordes, sin sintetizar
python mundos_v2.py --revisar            busca notas fuera de registro o del acorde
python mundos_v2.py --mundo medula       rehace uno (unos 2 minutos)
python mundos_v2.py --todos              rehace los cuatro
python pruebas_v2.py --rapidas           las pruebas que no sintetizan canciones (medio minuto)
python pruebas_v2.py                     todas (unos 10 minutos)
```

Cada mundo pide unos 3 GB de memoria. Con 8 GB libres se pueden hacer dos a la vez: `--procesos 2`.

## Archivos

- `compositor_v7.py`, `generar_musica_adaptativa.py`, `obras_v7.py`: los de la fase 1, copiados sin cambiar nada.
- `instrumentos_mundos.py`: los 40 instrumentos de la versión 1, copiados sin cambiar nada.
- `voces_mundos.py`: vientos, guitarra y bajo que tocan la frase entera de un tirón, y dos sonidos nuevos (tubo soplado y copas
  de vidrio). Todo es síntesis; su inventario dice qué le falta a cada emulación.
- `forma_mundos.py`: qué es una sección, una canción y un mundo.
- `mesa_mundos.py`: la mezcla, un canal por instrumento.
- `estomago_v2.py`, `traquea_v2.py`, `medula_v2.py`, `rinon_v2.py`: las cuatro fichas.
- `mundos_v2.py`: compone y guarda. `pruebas_v2.py`: 19 pruebas.

## Cómo se alarga una canción sin separar las capas

La lista `FORMA` de cada ficha decide todo lo demás: el largo, el manifest y dónde toca cada parte. No hay ningún 32 escrito.

```python
Seccion("La tripa", "A", 8, "Dm C Bb A Gm F Eb A", fuerza=(0.82, 0.92))      # música nueva
Seccion("Contracción", "A", 8, de=4)                                          # retoma los compases 5 a 12 de la canción de partida
```

- Las seis capas se escriben sobre la misma pista: mismo número de muestras y mismo primer tiempo. Las colas dan la vuelta al
  principio, así que el loop empata.
- El total tiene que ser múltiplo de 8 compases; si no, no compone.
- El segundo dato es la clase con la que el juego conoce la sección (Intro, A, B, Clímax o Resolución). El manifest solo usa esos
  cinco nombres, uno por compás, como hasta ahora.
- En el manifest solo cambian `bars`, `samples` y el largo de `sections`.

`AdaptiveMusic.cs` ya está revisado: lee `bars` del manifest, elige las curvas de la v7 por `generator` y no necesita cambios. Cómo
poner las canciones en el juego, y el ajuste de memoria que conviene, está en `LEEME_INSTALAR.md`.

## Retocar la mezcla

Cada instrumento tiene su `Canal` en la `mesa` de la ficha:

```python
"tuba": Canal(B, -2.0, (70, 1800), ((240, 1.5, 0.9),), ancho=0.0, sala=-24, bombeo=0.35, cede=4)
```

Capa, nivel en dB respecto al tema (el tema es 0), entre qué frecuencias suena y retoques de tono. `pan` y `ancho` lo colocan, `sala`
es cuánta reverb lleva (en dB; `None`, seco), `bombeo` cuánto baja con el bombo y `cede` cuántos dB se aparta en las frecuencias del tema
mientras el tema suena. `prototipo.json` guarda cuánto se distingue cada instrumento al pelear, de 0 a 100.

## Escribir otra sección u otro mundo

1. Añade la `Seccion` a `FORMA` y su melodía a `TEMA`, un texto por compás: `"D5/4 r/2 F5/2 A5/8"` es nota/dieciseisavos.
2. Di qué hace ahí cada parte. Los patrones van por sección, y por compás si hace falta: `("La tripa", 7): "X.xx....X.xx.xXx"`. Lo que no
   nombre la sección, en ella calla.
3. `python mundos_v2.py --revisar` avisa si una nota se sale del registro o choca con el acorde.

Un mundo nuevo es otra ficha con su `Mundo(...)`, añadida a `MUNDOS` en `mundos_v2.py`. No hereda batería ni arreglo de nadie: sin
`percusion` o sin `mesa`, no compone.
