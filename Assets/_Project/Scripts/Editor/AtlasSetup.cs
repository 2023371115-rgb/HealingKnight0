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
        /// </summary>
        private static void FixPacking(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as SpriteAtlasImporter;
            if (importer == null) return;
            SpriteAtlasPackingSettings packing = importer.packingSettings;
            if (!packing.enableRotation && !packing.enableTightPacking && packing.padding >= 4) return;
            packing.enableRotation = false;
            packing.enableTightPacking = false;
            packing.padding = 4;
            importer.packingSettings = packing;
            importer.SaveAndReimport();
        }
    }
}
