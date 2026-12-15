#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace HealingKnight.EditorTools
{
    /// <summary>
    /// Poses del Bezoar (Art/Jefes/Bezoar/Resources/Bezoar/Atacando, Impactos, Reposo, Rodando, Lanzando): un PNG por
    /// cuadro, todos en un lienzo de 900 × 900 con la bola centrada y del mismo tamaño. Al copiarlos ahí quedan como
    /// Sprite, centrados, sin compresión ni mipmaps (para que no se vean borrosos). BezoarBoss los carga solo.
    /// </summary>
    public class BezoarPosesImporter : AssetPostprocessor
    {
        private const string Root = "Assets/_Project/Art/Jefes/Bezoar/Resources/Bezoar/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal) || !assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return;
            // Solo los cuadros dentro de una carpeta de poses.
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
