#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace HealingKnight.EditorTools
{
    /// <summary>
    /// Poses nuevas del Bezoar (Art/Jefes/Bezoar/Resources/Bezoar/Reposo, Rodando, Lanzando): al copiar los PNG ahí
    /// quedan como Sprite, centrados, sin compresión ni mipmaps (para que no se vean borrosos). BezoarBoss los usa solo.
    /// </summary>
    public class BezoarPosesImporter : AssetPostprocessor
    {
        private const string Root = "Assets/_Project/Art/Jefes/Bezoar/Resources/Bezoar/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal) || !assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return;
            // Solo las carpetas de poses sueltas; Atacando.png e Impactos.png (hojas cortadas en el .meta) no se tocan.
            if (assetPath.Substring(Root.Length).IndexOf('/') < 0) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.spritePixelsPerUnit = 100f;
            importer.spritePivot = new Vector2(0.5f, 0.5f);
        }
    }
}
#endif
