#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HealingKnight.EditorTools
{
    /// <summary>
    /// Configura solos los PNG de BarrerasRespiratoriasV2 al importarlos:
    /// Sprite (2D and UI), un sprite por archivo, filtro bilineal, sin mipmaps ni compresión,
    /// y el PPU y el pivote de BarrerasV2ImportSettings.json (base-centro para criaturas, centro para proyectiles y ondas).
    /// No toca nada fuera de Art/BarrerasRespiratoriasV2/Resources. Conserva los .meta existentes.
    /// </summary>
    public class BarrerasV2TextureImporter : AssetPostprocessor
    {
        private const string Root = "Assets/_Project/Art/BarrerasRespiratoriasV2/Resources/";
        private const string SettingsPath = "Assets/_Project/Art/BarrerasRespiratoriasV2/Editor/BarrerasV2ImportSettings.json";

        [Serializable] private class Entry { public string name, folder; public int frames; public float pixelsPerUnit, pivotX, pivotY, fps; public bool loop; }
        [Serializable] private class Settings { public Entry[] entries; }

        private static Settings cached;
        private static DateTime cachedStamp;

        private static Settings Load()
        {
            if (!File.Exists(SettingsPath)) return null;
            DateTime stamp = File.GetLastWriteTimeUtc(SettingsPath);
            if (cached != null && stamp == cachedStamp) return cached;   // si el JSON cambió (p. ej. tras un pull) se vuelve a leer
            cached = JsonUtility.FromJson<Settings>(File.ReadAllText(SettingsPath));
            cachedStamp = stamp;
            return cached;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal) || !assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return;
            Settings settings = Load();
            if (settings == null || settings.entries == null) return;

            // "Assets/.../Resources/BarrerasRespiratoriasV2/Mucosidad/Idle/Mucosidad_Idle_00.png" -> carpeta "BarrerasRespiratoriasV2/Mucosidad/Idle"
            string folder = Path.GetDirectoryName(assetPath.Substring(Root.Length)).Replace('\\', '/');
            Entry entry = Array.Find(settings.entries, e => e.folder == folder);
            if (entry == null) return;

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
            tis.spriteMeshType = SpriteMeshType.FullRect;       // los dibujos tienen huecos grandes pero el borde suave no debe recortarse
            tis.spriteAlignment = (int)SpriteAlignment.Custom;
            tis.spritePivot = new Vector2(entry.pivotX, entry.pivotY);
            tis.spritePixelsPerUnit = entry.pixelsPerUnit;
            importer.SetTextureSettings(tis);
        }

        [MenuItem("Healing Knight/Barreras V2/Reimportar sprites")]
        private static void Reimport()
        {
            cached = null;
            AssetDatabase.ImportAsset("Assets/_Project/Art/BarrerasRespiratoriasV2/Resources",
                ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Debug.Log("[BarrerasV2] Sprites reimportados con la configuración del JSON.");
        }
    }
}
#endif
