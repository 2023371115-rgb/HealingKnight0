using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace HealingKnight.EditorTools
{
    /// <summary>
    /// REPARA DIBUJOS PERDIDOS ("Missing (Sprite)") en prefabs y escenas. Pasa cuando una imagen de un solo sprite
    /// se vuelve a importar y su sprite cambia de id interno (le pasó a Placeholders/Capsule.png: las cápsulas de los
    /// disparos y los rieles de axón de la rabia se volvieron invisibles). Busca cada referencia a un sprite que ya no
    /// existe en su imagen y, si esa imagen tiene UN solo sprite, la apunta a ese. No toca nada más.
    /// Se corre solo al final de "Crear proyecto base" y también desde el menú.
    /// </summary>
    public static class SpriteRefRepair
    {
        private static readonly Regex Ref = new Regex(@"\{fileID: (-?\d+), guid: ([0-9a-f]{32}), type: 3\}");

        [MenuItem("Healing Knight/Reparar dibujos perdidos (Missing Sprite)", priority = 2)]
        public static void RepairMenu()
        {
            int files = Repair(out int refs);
            EditorUtility.DisplayDialog("Healing Knight",
                files > 0 ? $"Se repararon {refs} dibujos perdidos en {files} archivos." : "No había dibujos perdidos.", "Va");
        }

        /// <summary>Regresa cuántos archivos cambió (y en 'refs' cuántas referencias).</summary>
        public static int Repair(out int refs, ISet<string> repairedScenes = null)
        {
            refs = 0;
            int files = 0;
            var spriteIds = new Dictionary<string, List<long>>();   // guid de la imagen → ids de sus sprites
            var paths = new List<string>();
            foreach (string g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" })) paths.Add(AssetDatabase.GUIDToAssetPath(g));
            foreach (string g in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Project" })) paths.Add(AssetDatabase.GUIDToAssetPath(g));

            foreach (string path in paths)
            {
                if (!File.Exists(path)) continue;
                string text = File.ReadAllText(path);
                int fixedHere = 0;
                string result = Ref.Replace(text, m =>
                {
                    List<long> ids = SpritesOf(m.Groups[2].Value, spriteIds);
                    if (ids == null || ids.Count != 1) return m.Value;           // no es una imagen de un solo sprite
                    if (!long.TryParse(m.Groups[1].Value, out long id) || ids.Contains(id)) return m.Value;   // está bien
                    if (id == 2800000) return m.Value;   // es la imagen misma (Texture2D), no un sprite
                    fixedHere++;
                    return $"{{fileID: {ids[0]}, guid: {m.Groups[2].Value}, type: 3}}";
                });
                if (fixedHere == 0) continue;
                File.WriteAllText(path, result);
                if (Path.GetExtension(path) == ".unity") repairedScenes?.Add(path);
                refs += fixedHere;
                files++;
                Debug.Log($"[Healing Knight] {fixedHere} dibujos perdidos reparados en {path}");
            }
            if (files > 0) AssetDatabase.Refresh();
            return files;
        }

        private static List<long> SpritesOf(string guid, Dictionary<string, List<long>> cache)
        {
            if (cache.TryGetValue(guid, out List<long> ids)) return ids;
            ids = null;
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!string.IsNullOrEmpty(path) && AssetImporter.GetAtPath(path) is TextureImporter)
            {
                ids = new List<long>();
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (o is Sprite s && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(s, out string _, out long local))
                        ids.Add(local);
            }
            cache[guid] = ids;
            return ids;
        }
    }
}
