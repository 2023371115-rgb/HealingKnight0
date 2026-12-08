using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HealingKnight.EditorTools
{
    /// <summary>
    /// REPARA LAS ESCENAS CUANDO SE VOLVIERON A CREAR LOS PREFABS. Si se borra la carpeta Prefabs (o un prefab) y se
    /// corre "Crear proyecto base", los prefabs se hacen de nuevo con IDs internos NUEVOS; las escenas que ya existían
    /// siguen apuntando a los IDs viejos y Unity pierde todo lo que la escena les cambiaba: la POSICIÓN (todas las
    /// neuronas, tormentas y enemigos puestos a mano quedaban amontonados en x = 0), los ajustes (de dónde a dónde
    /// cae la tormenta) y los prefabs que usan las arenas, los generadores y el LevelManager.
    /// Como cada escena solo toca la raíz de sus prefabs (su Transform, su GameObject y sus componentes), cada ID
    /// perdido se vuelve a apuntar a la pieza equivalente del prefab nuevo: el Transform al Transform raíz, el
    /// GameObject al raíz y cada componente al de la raíz cuyo tipo le queda al campo que lo usa (por reflexión) o que
    /// tiene los campos que la escena le cambia. Se corre solo al final de "Crear proyecto base" y desde el menú.
    /// </summary>
    public static class PrefabRefRepair
    {
        private const string Root = "Assets/_Project";

        [MenuItem("Healing Knight/Reparar escenas (prefabs que se volvieron a crear)", priority = 2)]
        public static void RepairMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            int files = Repair(out int refs, out int lost);
            string msg = files > 0 ? $"Se repararon {refs} referencias en {files} escenas." : "Las escenas estaban bien.";
            if (lost > 0) msg += $"\n\n{lost} no se pudieron reparar (ver la consola).";
            EditorUtility.DisplayDialog("Healing Knight", msg, "Va");
        }

        /// <summary>Repara escenas y datos de Assets/_Project. Regresa cuántos archivos cambió.</summary>
        public static int Repair(out int refs, out int lost, ISet<string> repairedScenes = null)
        {
            refs = 0;
            lost = 0;
            var prefabs = new Dictionary<string, PrefabRefRemap.PrefabInfo>();
            foreach (string g in AssetDatabase.FindAssets("t:Prefab", new[] { Root }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (File.Exists(p)) prefabs[g] = PrefabRefRemap.PrefabInfo.Parse(File.ReadAllText(p));
            }
            var scriptTypes = new Dictionary<string, Type>();
            Func<string, Type> ScriptType = guid =>
            {
                Type t;
                if (scriptTypes.TryGetValue(guid, out t)) return t;
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
                t = script != null ? script.GetClass() : null;
                scriptTypes[guid] = t;
                return t;
            };

            var paths = new List<string>();
            foreach (string g in AssetDatabase.FindAssets("t:Scene", new[] { Root })) paths.Add(AssetDatabase.GUIDToAssetPath(g));
            foreach (string g in AssetDatabase.FindAssets("t:ScriptableObject", new[] { Root })) paths.Add(AssetDatabase.GUIDToAssetPath(g));
            foreach (string g in prefabs.Keys) paths.Add(AssetDatabase.GUIDToAssetPath(g));   // un jefe que usa a otro prefab

            string openScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            bool touchedOpen = false;
            int files = 0;
            foreach (string path in paths)
            {
                if (!File.Exists(path)) continue;
                string text = File.ReadAllText(path);
                if (!text.StartsWith("%YAML")) continue;   // guardado en binario: no se puede leer como texto
                string result = PrefabRefRemap.Remap(text, g => { PrefabRefRemap.PrefabInfo info; return prefabs.TryGetValue(g, out info) ? info : null; }, ScriptType,
                    out int changed, out List<string> unresolved);
                foreach (string u in unresolved) Debug.LogWarning($"[Healing Knight] {path}: no se pudo reparar {u}");
                lost += unresolved.Count;
                if (changed == 0) continue;
                File.WriteAllText(path, result);
                if (Path.GetExtension(path) == ".unity") repairedScenes?.Add(path);
                refs += changed;
                files++;
                if (path == openScene) touchedOpen = true;
                Debug.Log($"[Healing Knight] {changed} referencias a prefabs reparadas en {path}");
            }
            if (files > 0)
            {
                AssetDatabase.Refresh();
                if (touchedOpen && !string.IsNullOrEmpty(openScene)) EditorSceneManager.OpenScene(openScene);
            }
            return files;
        }
    }

    /// <summary>El trabajo de PrefabRefRepair sobre el texto (sin Unity, para poder probarlo).</summary>
    public static class PrefabRefRemap
    {
        public const string PrefabAssetId = "100100000";

        private static readonly Regex Header = new Regex(@"^--- !u!(\d+) &(-?\d+)( stripped)?", RegexOptions.Multiline);
        private static readonly Regex AnyRef = new Regex(@"\{fileID: (-?\d+), guid: ([0-9a-f]{32}), type: 3\}");
        private static readonly Regex ModRef = new Regex(@"- target: \{fileID: (-?\d+), guid: ([0-9a-f]{32}), type: 3\}\s*\r?\n\s*propertyPath: (\S+)");
        private static readonly Regex Source = new Regex(@"m_CorrespondingSourceObject: \{fileID: (-?\d+), guid: ([0-9a-f]{32}), type: 3\}");
        private static readonly Regex ScriptRef = new Regex(@"\n  m_Script: \{fileID: \d+, guid: ([0-9a-f]{32})");
        private static readonly Regex GameObjectRef = new Regex(@"\n  m_GameObject: \{fileID: (-?\d+)\}");

        private static readonly HashSet<string> TransformFields = new HashSet<string>
            { "m_LocalPosition", "m_LocalRotation", "m_LocalScale", "m_LocalEulerAnglesHint", "m_RootOrder", "m_ConstrainProportionsScale", "m_Father", "m_Children" };
        private static readonly HashSet<string> GameObjectFields = new HashSet<string>
            { "m_Name", "m_IsActive", "m_Layer", "m_TagString", "m_StaticEditorFlags", "m_Icon", "m_NavMeshLayer" };

        public class Component
        {
            public string id, scriptGuid, text;
        }

        /// <summary>Lo que hace falta de un prefab: sus IDs, su raíz y los componentes de la raíz.</summary>
        public class PrefabInfo
        {
            public readonly HashSet<string> ids = new HashSet<string>();
            public string rootTransform, rootGameObject;
            public readonly List<Component> rootComponents = new List<Component>();

            public static PrefabInfo Parse(string text)
            {
                var info = new PrefabInfo();
                var docs = Split(text);
                foreach (Doc d in docs)
                {
                    info.ids.Add(d.id);
                    if ((d.cls == 4 || d.cls == 224) && d.text.Contains("\n  m_Father: {fileID: 0}"))
                    {
                        info.rootTransform = d.id;
                        Match go = GameObjectRef.Match(d.text);
                        if (go.Success) info.rootGameObject = go.Groups[1].Value;
                    }
                }
                foreach (Doc d in docs)
                {
                    if (d.cls != 114) continue;
                    Match go = GameObjectRef.Match(d.text);
                    if (!go.Success || go.Groups[1].Value != info.rootGameObject) continue;
                    Match s = ScriptRef.Match(d.text);
                    info.rootComponents.Add(new Component { id = d.id, scriptGuid = s.Success ? s.Groups[1].Value : "", text = d.text });
                }
                return info;
            }
        }

        private struct Doc
        {
            public int cls, start;
            public string id, text;
            public bool stripped;
        }

        private static List<Doc> Split(string text)
        {
            var docs = new List<Doc>();
            MatchCollection all = Header.Matches(text);
            for (int i = 0; i < all.Count; i++)
            {
                Match m = all[i];
                int end = i + 1 < all.Count ? all[i + 1].Index : text.Length;
                docs.Add(new Doc
                {
                    cls = int.Parse(m.Groups[1].Value), id = m.Groups[2].Value, stripped = m.Groups[3].Success,
                    start = m.Index, text = text.Substring(m.Index, end - m.Index)
                });
            }
            return docs;
        }

        /// <summary>Qué se sabe de un ID perdido: su tipo (si es un "stripped"), qué campos le cambia la escena y qué campos lo usan.</summary>
        private class Lost
        {
            public string id, guid;
            public int strippedClass;
            public readonly HashSet<string> fields = new HashSet<string>();
            public readonly List<Type> wanted = new List<Type>();
            public readonly List<string> keys = new List<string>();
        }

        public static string Remap(string text, Func<string, PrefabInfo> prefabFor, Func<string, Type> scriptType, out int changed, out List<string> unresolved)
        {
            changed = 0;
            unresolved = new List<string>();
            var lost = new Dictionary<string, Lost>();

            Func<string, string, Lost> Get = (id, guid) =>
            {
                if (id == PrefabAssetId || id == "0") return null;
                PrefabInfo p = prefabFor(guid);
                if (p == null || p.ids.Contains(id) || p.rootTransform == null) return null;
                string key = id + ":" + guid;
                Lost l;
                if (!lost.TryGetValue(key, out l)) lost[key] = l = new Lost { id = id, guid = guid };
                return l;
            };

            // Lo que la escena les cambia (m_Modifications): por el nombre del campo se sabe qué pieza es.
            foreach (Match m in ModRef.Matches(text))
            {
                Lost l = Get(m.Groups[1].Value, m.Groups[2].Value);
                if (l != null) l.fields.Add(m.Groups[3].Value.Trim('\'', '"').Split('.')[0]);
            }

            foreach (Doc d in Split(text))
            {
                if (d.stripped)
                {
                    Match s = Source.Match(d.text);
                    if (s.Success) { Lost l = Get(s.Groups[1].Value, s.Groups[2].Value); if (l != null) l.strippedClass = d.cls; }
                    continue;
                }
                if (d.cls != 114 && d.cls != 1001) continue;
                if (d.cls == 1001) continue;   // ya se leyeron sus m_Modifications
                // Un componente que guarda un prefab en un campo: el tipo del campo dice qué componente del prefab es.
                Match sm = ScriptRef.Match(d.text);
                Type owner = sm.Success ? scriptType(sm.Groups[1].Value) : null;
                string[] lines = d.text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    foreach (Match r in AnyRef.Matches(lines[i]))
                    {
                        Lost l = Get(r.Groups[1].Value, r.Groups[2].Value);
                        if (l == null) continue;
                        List<string> path = FieldPath(lines, i);
                        if (path.Count > 0) l.keys.Add(path[path.Count - 1]);
                        Type t = FieldType(owner, path);
                        if (t != null) l.wanted.Add(t);
                    }
                }
            }

            if (lost.Count == 0) return text;

            var map = new Dictionary<string, string>();
            foreach (Lost l in lost.Values)
            {
                string to = Resolve(l, prefabFor(l.guid), scriptType);
                if (to == null) unresolved.Add($"fileID {l.id} del prefab {l.guid}");
                else map[l.id + ":" + l.guid] = to;
            }
            if (map.Count == 0) return text;

            int count = 0;
            string result = AnyRef.Replace(text, m =>
            {
                if (!map.TryGetValue(m.Groups[1].Value + ":" + m.Groups[2].Value, out string to)) return m.Value;
                count++;
                return $"{{fileID: {to}, guid: {m.Groups[2].Value}, type: 3}}";
            });
            changed = count;
            return result;
        }

        private static string Resolve(Lost l, PrefabInfo p, Func<string, Type> scriptType)
        {
            if (l.strippedClass == 4 || l.strippedClass == 224) return p.rootTransform;
            if (l.strippedClass == 1) return p.rootGameObject;
            bool transform = false, gameObject = false;
            var own = new List<string>();
            foreach (string f in l.fields)
            {
                if (TransformFields.Contains(f)) transform = true;
                else if (GameObjectFields.Contains(f)) gameObject = true;
                else own.Add(f);
            }
            if (transform && own.Count == 0 && !gameObject) return p.rootTransform;
            if (gameObject && own.Count == 0 && !transform) return p.rootGameObject;

            // Un componente de la raíz.
            var candidates = new List<Component>(p.rootComponents);
            if (own.Count > 0)
                candidates = candidates.FindAll(c => own.TrueForAll(f => c.text.Contains("\n  " + f + ":")));
            if (l.wanted.Count > 0)
            {
                List<Component> typed = candidates.FindAll(c =>
                {
                    Type ct = scriptType(c.scriptGuid);
                    return ct != null && l.wanted.TrueForAll(w => w.IsAssignableFrom(ct));
                });
                if (typed.Count > 0) candidates = typed;
                else if (l.wanted.TrueForAll(w => w.Name == "GameObject")) return p.rootGameObject;
                else if (l.wanted.TrueForAll(w => w.Name == "Transform")) return p.rootTransform;
            }
            else if (l.keys.Count > 0 && candidates.Count > 1)
            {
                // Sin saber el tipo del campo: por su nombre (projectilePrefab → Projectile, playerPrefab → PlayerController...).
                string stem = l.keys[0].Replace("Prefab", "").ToLowerInvariant();
                List<Component> named = candidates.FindAll(c =>
                {
                    Type ct = scriptType(c.scriptGuid);
                    string n = ct != null ? ct.Name.ToLowerInvariant() : "";
                    return n.Length > 0 && (n.Contains(stem) || stem.Contains(n));
                });
                if (named.Count == 0) named = candidates.FindAll(c => { Type ct = scriptType(c.scriptGuid); return ct != null && ct.Name == "EnemyHealth"; });
                if (named.Count > 0) candidates = named;
            }
            return candidates.Count == 1 || (candidates.Count > 1 && l.wanted.Count > 0) ? candidates[0].id : null;
        }

        /// <summary>Los nombres de campo desde el componente hasta esta línea (p. ej. waves → enemies → prefab).</summary>
        private static List<string> FieldPath(string[] lines, int index)
        {
            var path = new List<string>();
            int col = KeyColumn(lines[index], out string key, out _);
            if (key == null) return path;
            path.Add(key);
            for (int i = index - 1; i >= 0 && col > 2; i--)
            {
                int c = KeyColumn(lines[i], out string k, out bool container);
                if (k == null || c >= col) continue;
                if (!container) continue;
                path.Insert(0, k);
                col = c;
            }
            return path;
        }

        /// <summary>Columna donde empieza el nombre del campo ("  - prefab: ..." → 4) y si es un campo sin valor (lista o estructura).</summary>
        private static int KeyColumn(string line, out string key, out bool container)
        {
            key = null;
            container = false;
            int i = 0;
            while (i < line.Length && line[i] == ' ') i++;
            if (i + 1 < line.Length && line[i] == '-' && line[i + 1] == ' ') i += 2;
            int colon = line.IndexOf(':', i);
            if (colon <= i) return int.MaxValue;
            string k = line.Substring(i, colon - i);
            if (k.IndexOf(' ') >= 0 || k.IndexOf('{') >= 0) return int.MaxValue;
            key = k;
            container = line.Substring(colon + 1).Trim().Length == 0;
            return i;
        }

        private static Type FieldType(Type owner, List<string> path)
        {
            Type t = owner;
            foreach (string name in path)
            {
                if (t == null) return null;
                FieldInfo f = null;
                for (Type s = t; s != null && f == null; s = s.BaseType)
                    f = s.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (f == null) return null;
                t = f.FieldType;
                if (t.IsArray) t = t.GetElementType();
                else if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>)) t = t.GetGenericArguments()[0];
            }
            return t;
        }
    }
}
