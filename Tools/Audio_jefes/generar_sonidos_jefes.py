"""
Generador de los SONIDOS DE LOS JEFES Y MINIJEFES de Healing Knight.

Cada jefe tiene su carpeta en Assets/_Project/Audio/Resources/SFX con el nombre de sus datos (Jefe_Bezoar, Jefe_TosFerina...)
y adentro un archivo por evento: Rebota.ogg. Rebota_2.ogg, Rebota_3.ogg... son variaciones del mismo (el juego las va
alternando). Los hace sonar BossSfx (Scripts/Gameplay/Audio/BossSfx.cs).

Para cambiar uno por un sonido tuyo (grabado o descargado) basta con reemplazar el archivo con el MISMO nombre, o agregar
variaciones con _2, _3... Dos cosas que conviene respetar:
  - Las CARGAS (nivel "carga": Carga..., Inhala, Tiembla...) deben crecer y terminar en lo más fuerte: el juego las acomoda
    para que su final caiga justo cuando sale el ataque.
  - Los golpes deben sonar desde el primer instante del archivo, sin silencio al principio.

Las recetas están en digestivo.py, respiratorio.py, nervioso.py, circulatorio.py y final.py; las piezas, en taller.py.

Uso (Python con numpy y scipy, y ffmpeg):
  python generar_sonidos_jefes.py                       -> todos
  python generar_sonidos_jefes.py Jefe_Bezoar           -> los de un jefe
  python generar_sonidos_jefes.py Jefe_Bezoar Rebota    -> uno (con sus variaciones)
  python generar_sonidos_jefes.py --lista               -> qué hay, sin generar nada
"""
import subprocess
import sys
import wave
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from taller import RECETAS, SR, haz                                             # noqa: E402
import digestivo, respiratorio, nervioso, circulatorio, final                   # noqa: E402,E401,F401

SALIDA = Path(__file__).resolve().parents[2] / "Assets" / "_Project" / "Audio" / "Resources" / "SFX"


def archivo(evento, v):
    return evento if v == 0 else f"{evento}_{v + 1}"


def guarda(ruta, x):
    wav = ruta.with_suffix(".wav")
    with wave.open(str(wav), "wb") as w:
        w.setparams((1, 2, SR, 0, "NONE", "not compressed"))
        w.writeframes(np.round(np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())
    # +bitexact: el mismo sonido da siempre el mismo archivo (si no, git los ve cambiados cada vez).
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(wav), "-c:a", "libvorbis", "-q:a", "5", "-fflags", "+bitexact",
                    "-flags:a", "+bitexact", str(ruta.with_suffix(".ogg"))], check=True)
    wav.unlink()


def main(args):
    if "--lista" in args:
        for banco, eventos in RECETAS.items():
            print(f"\n{banco}")
            for evento, (n, nivel, _) in eventos.items():
                print(f"   {evento:20s} {nivel:8s} {n} variación{'es' if n > 1 else ''}")
        return
    total = 0
    for banco, eventos in RECETAS.items():
        if args and args[0] != banco:
            continue
        carpeta = SALIDA / banco
        carpeta.mkdir(parents=True, exist_ok=True)
        for evento, (n, _, _) in eventos.items():
            if len(args) > 1 and args[1] != evento:
                continue
            for v in range(n):
                guarda(carpeta / archivo(evento, v), haz(banco, evento, v))
                total += 1
        print("ok", banco)
    print(total, "sonidos" if total else "sonidos: revisa el nombre (usa --lista)")


if __name__ == "__main__":
    main(sys.argv[1:])
