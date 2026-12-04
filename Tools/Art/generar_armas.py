"""
Dibuja los sprites de las BOMBAS, los MISILES, las fichas de medicamento y los íconos del HUD con el estilo del juego
(caricatura tipo Hora de Aventura: contorno grueso oscuro, colores planos, sombra abajo a la derecha y brillo arriba).
Todo con campos de distancia (Tools/Art/armas/sdf.py), así las orillas salen suaves a cualquier tamaño.

Uso:  python Tools/Art/generar_armas.py           -> solo escribe los que FALTAN (no pisa tus dibujos)
      python Tools/Art/generar_armas.py --todo    -> los vuelve a dibujar todos (pisa los que hayas cambiado)

Escribe (con su .meta de Sprite; si el .meta ya existe, conserva su guid):
  Assets/_Project/Art/Armas/Resources/Armas/Bomba_<Medicamento>.png, Misil_<Medicamento>.png, Bomba.png, Misil.png
  Assets/_Project/Art/UI/Resources/Medicamentos/Icono_<Medicamento>.png, Icono_Medicamento.png
  Assets/_Project/Art/UI/Resources/HUD/Icono_*.png y Retrato_Caballero(_Color).png (recortado de Caballero_Torso)
Requiere: numpy, pillow.
"""
import os, re, sys, uuid

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(AQUI, "armas"))
from PIL import Image
from armas import bomb, missile, med_icon
from emblemas import MEDS
import iconos_hud as hud

ROOT = os.path.normpath(os.path.join(AQUI, "..", "..", "Assets", "_Project"))
TODO = "--todo" in sys.argv

META = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationMethod: 0
  spriteTessellationDetail: -1
  spriteGeometrySubdivision: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  - serializedVersion: 4
    buildTarget: Standalone
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: {sprite_id}
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""

FOLDER_META = """fileFormatVersion: 2
guid: {guid}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""


def guid_of(meta_path):
    if os.path.exists(meta_path):
        m = re.search(r"guid: ([0-9a-f]{32})", open(meta_path, encoding="utf-8").read())
        if m: return m.group(1)
    return uuid.uuid4().hex


def folder(path):
    os.makedirs(path, exist_ok=True)
    meta = path.rstrip("/\\") + ".meta"
    if not os.path.exists(meta):
        open(meta, "w", encoding="utf-8", newline="\n").write(FOLDER_META.format(guid=uuid.uuid4().hex))


def write(make, path):
    """Dibuja y guarda (si falta, o con --todo). 'make' es una función: no dibuja lo que no va a guardar."""
    if os.path.exists(path) and not TODO:
        return False
    make().save(path, optimize=True)
    meta = path + ".meta"
    if not os.path.exists(meta):
        open(meta, "w", encoding="utf-8", newline="\n").write(
            META.format(guid=guid_of(meta), sprite_id=uuid.uuid4().hex[:16] + "0800000000000000"))
    print("  " + os.path.relpath(path, ROOT))
    return True


def main():
    armas = os.path.join(ROOT, "Art", "Armas")
    folder(armas); folder(os.path.join(armas, "Resources")); folder(os.path.join(armas, "Resources", "Armas"))
    meds_ui = os.path.join(ROOT, "Art", "UI", "Resources", "Medicamentos")
    hud_ui = os.path.join(ROOT, "Art", "UI", "Resources", "HUD")
    folder(meds_ui); folder(hud_ui)
    n = 0
    for name in list(MEDS) + [None]:
        key = name or "Generico"
        suf = "_" + name if name else ""
        n += write(lambda: bomb(key), os.path.join(armas, "Resources", "Armas", f"Bomba{suf}.png"))
        n += write(lambda: missile(key), os.path.join(armas, "Resources", "Armas", f"Misil{suf}.png"))
        n += write(lambda: med_icon(key), os.path.join(meds_ui, f"Icono_{name or 'Medicamento'}.png"))
    for f, file in ((hud.heart, "Icono_Corazon"), (hud.shield, "Icono_Escudo"), (hud.star, "Icono_Estrella"),
                    (hud.brain, "Icono_Cerebro"), (hud.clock, "Icono_Reloj"), (hud.boss, "Icono_Jefe")):
        n += write(f, os.path.join(hud_ui, file + ".png"))
    # Retrato: la cabeza del caballero recortada de su propio dibujo (y la capa que se pinta del medicamento).
    for src, dst in (("Caballero_Torso", "Retrato_Caballero"), ("Caballero_Torso_Color", "Retrato_Caballero_Color")):
        source = os.path.join(ROOT, "Art", "Player", src + ".png")
        if os.path.exists(source):
            n += write(lambda s=source: Image.open(s).convert("RGBA").crop((0, 0, 680, 680)).resize((256, 256), Image.LANCZOS),
                       os.path.join(hud_ui, dst + ".png"))
    print(f"{n} dibujos escritos" + ("" if TODO else " (los que ya existían no se tocaron; --todo los rehace)"))


if __name__ == "__main__":
    main()
