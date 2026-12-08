using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;

namespace HealingKnight.EditorTools
{
    /// <summary>
    /// SPRITE ATLAS (V2): junta los dibujos de cada carpeta de arte en una sola textura para que Unity los dibuje
    /// juntos (menos "batches" / draw calls). Un atlas por carpeta de enemigos, de jefes, de letreros y de props de
    /// cada órgano, uno del caballero y uno de la UI. Los fondos NO van (son enormes y se dibujan uno por nivel).
    /// Se crean en Data/Atlas con "Regenerar proyecto base" y Unity los empaca solo al jugar y al armar el juego.
    /// </summary>
    public static class AtlasSetup
    {
        public const string Folder = DataSetup.DataFolder + "/Atlas";
        private const string Art = "Assets/_Project/Art";

        // Carpetas cuyo CONTENIDO se empaca por subcarpeta (un atlas por enemigo/sistema, jefe o tema de letreros).
        private static readonly string[] PerSubfolder = { "Enemigos", "Jefes", "Letreros" };
        // Carpetas que van enteras en un atlas. (Tejidos no: se usan como textura repetida; Nave tampoco: se recorta en código.)
        private static readonly string[] Whole = { "Player", "Armas", "Aliados", "Boca", "Comida", "Delgado", "Estomago", "Grueso", "Nervioso", "Ojo", "Respiratorio", "Secreto" };

        [MenuItem("Healing Knight/Optimización/Crear Sprite Atlas", priority = 60)]
        public static void CreateAll()
        {
            SetupUtils.EnsureFolder(Folder);
            var made = new List<string>();
            foreach (string group in PerSubfolder)
            {
                string root = $"{Art}/{group}";
                if (!AssetDatabase.IsValidFolder(root)) continue;
                bool loose = Directory.GetFiles(root, "*.png").Length > 0;
                if (loose) Make(group, root, made, false);         // solo los dibujos sueltos de la carpeta
                foreach (string sub in AssetDatabase.GetSubFolders(root))
                    Make($"{group}_{Path.GetFileName(sub)}", sub, made);
            }
            foreach (string name in Whole)
            {
                string folder = $"{Art}/{name}";
                if (AssetDatabase.IsValidFolder(folder)) Make(name, folder, made);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Atlas] {made.Count} Sprite Atlas en {Folder}: {string.Join(", ", made)}");
        }

        private static void Make(string name, string folder, List<string> made, bool includeSubfolders = true)
        {
            string path = $"{Folder}/Atlas_{name}.spriteatlasv2";
            if (File.Exists(path)) { FixPacking(path); made.Add(name); return; }
            var objects = new List<Object>();
            if (includeSubfolders)
            {
                Object folderAsset = AssetDatabase.LoadAssetAtPath<Object>(folder);
                if (folderAsset == null) return;
                objects.Add(folderAsset);
            }
            else
            {
                // Solo los PNG sueltos (las subcarpetas tienen su propio atlas).
                foreach (string file in Directory.GetFiles(folder, "*.png"))
                {
                    Object tex = AssetDatabase.LoadAssetAtPath<Texture2D>(file.Replace('\\', '/'));
                    if (tex != null) objects.Add(tex);
                }
                if (objects.Count == 0) return;
            }
            var atlas = new SpriteAtlasAsset();
            atlas.Add(objects.ToArray());
            SpriteAtlasAsset.Save(atlas, path);
            AssetDatabase.ImportAsset(path);
            FixPacking(path);
            made.Add(name);
        }

        /// <summary>
        /// SIN rotación y SIN "tight packing": las imágenes de la UI (Image: bestiario, menú, HUD) no saben dibujar
        /// sprites girados ni recortados a su silueta; con eso activado salían volteadas o con pedazos de la vecina.
        /// El .meta se escribe aquí mismo (con reintentos) en vez de con SaveAndReimport: en algunas computadoras otro
        /// programa (antivirus, indexador, los procesos de importación) tiene el archivo recién creado abierto un
        /// instante y Unity fallaba con "Cannot open file ... .meta for write" / "Failed to write meta file".
        /// </summary>
        private static void FixPacking(string path)
        {
            string metaPath = path + ".meta";
            string text = File.Exists(metaPath) ? File.ReadAllText(metaPath) : "";
            if (text.Contains("enableRotation: 0") && text.Contains("enableTightPacking: 0") && text.Contains("padding: 4")) return;
            string guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) return;
            if (!WriteWithRetries(metaPath, "fileFormatVersion: 2\nguid: " + guid + "\n" + MetaBody)) return;
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        private static bool WriteWithRetries(string file, string content)
        {
            for (int i = 0; i < 25; i++)
            {
                try
                {
                    if (File.Exists(file))
                    {
                        FileAttributes a = File.GetAttributes(file);
                        if ((a & FileAttributes.ReadOnly) != 0) File.SetAttributes(file, a & ~FileAttributes.ReadOnly);
                    }
                    File.WriteAllText(file, content);
                    return true;
                }
                catch (IOException) { System.Threading.Thread.Sleep(120); }
                catch (System.UnauthorizedAccessException) { System.Threading.Thread.Sleep(120); }
            }
            Debug.LogWarning($"[Atlas] No se pudo escribir {file} (otro programa lo tiene abierto). Vuelve a correr Crear Sprite Atlas.");
            return false;
        }

        // Ajustes del atlas: sin rotación, sin tight packing, padding 4, sin compresión, 2048.
        private const string MetaBody = @"SpriteAtlasImporter:
  externalObjects: {}
  textureSettings:
    serializedVersion: 2
    anisoLevel: 1
    compressionQuality: 50
    maxTextureSize: 2048
    textureCompression: 0
    filterMode: 1
    generateMipMaps: 0
    readable: 0
    crunchedCompression: 0
    sRGB: 1
  platformSettings: []
  packingSettings:
    serializedVersion: 2
    padding: 4
    blockOffset: 1
    allowAlphaSplitting: 0
    enableRotation: 0
    enableTightPacking: 0
    enableAlphaDilation: 0
  secondaryTextureSettings: {}
  variantMultiplier: 1
  bindAsDefault: 1
  userData: 
  assetBundleName: 
  assetBundleVariant: 
";
    }
}
