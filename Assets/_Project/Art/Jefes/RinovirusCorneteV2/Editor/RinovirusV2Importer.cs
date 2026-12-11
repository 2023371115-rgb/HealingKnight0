#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HealingKnight.EditorTools
{
    /// <summary>
    /// Configura solos los PNG del Rinovirus del Cornete V2 al importarlos (no toca nada más del proyecto):
    ///  - Animaciones del jefe, proyectiles y efectos (Resources/RinovirusCorneteV2/...): Sprite, un sprite por archivo,
    ///    filtro bilineal, sin mipmaps ni compresión destructiva, y el PIVOTE y PPU de RinovirusV2Import.json
    ///    (pivote = centro del cuerpo, igual en todas las hojas para que no vibre al animarse).
    ///  - Retratos del diálogo (Resources/Retratos/rinovirus_*.png): Sprite centrado.
    /// En Android se usa ASTC 4×4 (casi sin pérdida) para no gastar ~85 MB de memoria de video en un solo jefe.
    /// </summary>
    public class RinovirusV2Importer : AssetPostprocessor
    {
        private const string Root = "Assets/_Project/Art/Jefes/RinovirusCorneteV2/Resources/";
        private const string SettingsPath = "Assets/_Project/Art/Jefes/RinovirusCorneteV2/Editor/RinovirusV2Import.json";

        [Serializable] private class Entry { public string name; public float pivotX, pivotY, ppu; }
        [Serializable] private class Settings { public Entry[] entries; }

        private static Settings cached;
        private static DateTime cachedStamp;

        private static Settings Load()
        {
            if (!File.Exists(SettingsPath)) return null;
            DateTime stamp = File.GetLastWriteTimeUtc(SettingsPath);
            if (cached != null && stamp == cachedStamp) return cached;
            cached = JsonUtility.FromJson<Settings>(File.ReadAllText(SettingsPath));
            cachedStamp = stamp;
            return cached;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal) || !assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return;

            string file = Path.GetFileNameWithoutExtension(assetPath);
            Vector2 pivot = new Vector2(0.5f, 0.5f);
            float ppu = 100f;
            bool portrait = assetPath.Substring(Root.Length).StartsWith("Retratos/", StringComparison.Ordinal);
            if (!portrait)
            {
                Settings settings = Load();
                Entry entry = settings != null && settings.entries != null ? Array.Find(settings.entries, e => e.name == file) : null;
                if (entry == null)
                {
                    Debug.LogWarning($"[RinovirusV2] {assetPath} no está en RinovirusV2Import.json: se importa centrado.");
                }
                else
                {
                    pivot = new Vector2(entry.pivotX, entry.pivotY);
                    ppu = entry.ppu;
                }
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.isReadable = false;
            importer.maxTextureSize = 2048;

            var tis = new TextureImporterSettings();
            importer.ReadTextureSettings(tis);
            tis.spriteMeshType = SpriteMeshType.FullRect;
            tis.spriteAlignment = (int)SpriteAlignment.Custom;
            tis.spritePivot = pivot;
            tis.spritePixelsPerUnit = ppu;
            importer.SetTextureSettings(tis);

            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = 2048,
                format = TextureImporterFormat.ASTC_4x4,
                compressionQuality = 100
            });
        }

        [MenuItem("Healing Knight/Rinovirus V2/Reimportar sprites")]
        private static void Reimport()
        {
            cached = null;
            AssetDatabase.ImportAsset(Root.TrimEnd('/'), ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Debug.Log("[RinovirusV2] Sprites reimportados con RinovirusV2Import.json.");
        }
    }
}
#endif
