using System.Collections.Generic;
using UnityEngine;

namespace HealingKnight.Gameplay.Dialogue
{
    /// <summary>
    /// Todos los guiones del juego: lee los JSON de Dialogos/Resources/Dialogos (cualquier archivo .json de esa carpeta)
    /// y los junta. Se cargan una vez; para probar cambios basta con volver a darle Play.
    /// </summary>
    public static class DialogueLibrary
    {
        public const string ResourcesFolder = "Dialogos";

        private static bool loaded;
        private static readonly Dictionary<string, VoiceProfile> voices = new Dictionary<string, VoiceProfile>();
        private static readonly Dictionary<string, SpeakerProfile> speakers = new Dictionary<string, SpeakerProfile>();
        private static readonly Dictionary<string, SpeakerProfile> byEnemy = new Dictionary<string, SpeakerProfile>();
        private static readonly List<Conversation> conversations = new List<Conversation>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            loaded = false;
            voices.Clear();
            speakers.Clear();
            byEnemy.Clear();
            conversations.Clear();
        }

        private static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            TextAsset[] files = Resources.LoadAll<TextAsset>(ResourcesFolder);
            if (files == null) return;
            foreach (TextAsset file in files)
            {
                if (file == null || string.IsNullOrEmpty(file.text)) continue;
                DialogueFile data;
                try { data = JsonUtility.FromJson<DialogueFile>(file.text); }
                catch (System.Exception e)
                {
                    Debug.LogError($"[Diálogos] No se pudo leer {file.name}.json: {e.Message}");
                    continue;
                }
                if (data == null) continue;
                Add(data, file.name);
            }
        }

        private static void Add(DialogueFile data, string fileName)
        {
            if (data.voces != null)
                foreach (VoiceProfile v in data.voces)
                    if (v != null && !string.IsNullOrEmpty(v.id)) voices[v.id] = v;
            if (data.personajes != null)
                foreach (SpeakerProfile s in data.personajes)
                {
                    if (s == null || string.IsNullOrEmpty(s.id)) continue;
                    speakers[s.id] = s;
                    if (string.IsNullOrEmpty(s.enemigo)) continue;
                    foreach (string e in s.enemigo.Split(','))
                        if (!string.IsNullOrEmpty(e.Trim())) byEnemy[e.Trim()] = s;
                }
            if (data.conversaciones != null)
                foreach (Conversation c in data.conversaciones)
                {
                    if (c == null || string.IsNullOrEmpty(c.personaje) || string.IsNullOrEmpty(c.evento)) continue;
                    if (string.IsNullOrEmpty(c.id)) c.id = $"{c.personaje}_{c.evento}";
                    if (c.lineas == null || c.lineas.Length == 0)
                    {
                        Debug.LogWarning($"[Diálogos] {fileName}: la conversación '{c.id}' no tiene líneas.");
                        continue;
                    }
                    conversations.Add(c);
                }
        }

        public static VoiceProfile Voice(string id)
        {
            EnsureLoaded();
            return !string.IsNullOrEmpty(id) && voices.TryGetValue(id, out VoiceProfile v) ? v : null;
        }

        public static SpeakerProfile Speaker(string id)
        {
            EnsureLoaded();
            return !string.IsNullOrEmpty(id) && speakers.TryGetValue(id, out SpeakerProfile s) ? s : null;
        }

        /// <summary>El personaje de un enemigo (por el nombre de su EnemyData), o null si no habla.</summary>
        public static SpeakerProfile SpeakerForEnemy(Object enemyData)
        {
            EnsureLoaded();
            if (enemyData == null) return null;
            return byEnemy.TryGetValue(enemyData.name, out SpeakerProfile s) ? s : null;
        }

        /// <summary>La conversación de un personaje para un evento (la que pide esta escena, si hay; si no, la general).</summary>
        public static Conversation Find(string speaker, string evento, string sceneName)
        {
            EnsureLoaded();
            Conversation general = null;
            foreach (Conversation c in conversations)
            {
                if (c.personaje != speaker || c.evento != evento) continue;
                if (string.IsNullOrEmpty(c.escena)) { if (general == null) general = c; continue; }
                if (!string.IsNullOrEmpty(sceneName) && sceneName.Contains(c.escena)) return c;
            }
            return general;
        }

        /// <summary>¿Este personaje tiene algo que decir para este evento?</summary>
        public static bool Has(string speaker, string evento) => Find(speaker, evento, null) != null || HasAnyScene(speaker, evento);

        private static bool HasAnyScene(string speaker, string evento)
        {
            foreach (Conversation c in conversations)
                if (c.personaje == speaker && c.evento == evento) return true;
            return false;
        }

        /// <summary>Todos los perfiles vocales (para la pantalla de opciones y las pruebas).</summary>
        public static IEnumerable<VoiceProfile> AllVoices
        {
            get { EnsureLoaded(); return voices.Values; }
        }
    }
}
