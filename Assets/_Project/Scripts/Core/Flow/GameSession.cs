using HealingKnight.Core.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HealingKnight.Core.Flow
{
    public static class SceneNames
    {
        public const string MainMenu = "MainMenu";
        public const string BodyMap = "BodyMap";
    }

    /// <summary>
    /// Estado global de la partida: catálogo, guardado y nivel actual.
    /// Es estático para sobrevivir a los cambios de escena sin objetos DontDestroyOnLoad.
    /// </summary>
    public static class GameSession
    {
        private static GameCatalog catalog;
        private static SaveData save;
        private static ProgressService progress;

        public static LevelData CurrentLevel { get; private set; }

        public static GameCatalog Catalog
        {
            get
            {
                if (catalog == null)
                {
                    catalog = Resources.Load<GameCatalog>(GameCatalog.ResourcePath);
                    if (catalog == null)
                        Debug.LogError("[GameSession] No se encontró Resources/GameCatalog. Ejecuta 'Healing Knight > Crear proyecto base'.");
                }
                return catalog;
            }
        }

        public static SaveData Save
        {
            get
            {
                if (save == null) save = SaveSystem.Load();
                return save;
            }
        }

        public static ProgressService Progress
        {
            get
            {
                if (progress == null && Catalog != null) progress = new ProgressService(Catalog, Save);
                return progress;
            }
        }

        /// <summary>Puntaje y vidas de la partida (asset RunStats del catálogo). null si no hay catálogo.</summary>
        public static RunStats Stats => Catalog != null ? Catalog.runStats : null;

        /// <summary>Puntaje con que se terminó el último nivel y si fue récord (para el aviso del mapa).</summary>
        public static int LastLevelScore { get; private set; }
        public static bool LastLevelWasRecord { get; private set; }

        /// <summary>CONTRARRELOJ: tiempo con que se terminó el último nivel y si fue récord.</summary>
        public static float LastLevelTime { get; private set; }
        public static bool LastLevelTimeWasRecord { get; private set; }

        /// <summary>El LevelManager avisa cuánto tardaste justo antes de completar el nivel.</summary>
        public static void ReportLevelTime(float seconds) => LastLevelTime = seconds;

        /// <summary>3:07 (o 1:02:07 si pasa de una hora).</summary>
        public static string FormatTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
        }

        public static SystemData CurrentSystem => Catalog != null ? Catalog.FindSystemOf(CurrentLevel) : null;

        // Con "Enter Play Mode Options" (sin recarga de dominio) los estáticos sobreviven entre ejecuciones.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            catalog = null;
            save = null;
            progress = null;
            CurrentLevel = null;
            LastLevelScore = 0;
            LastLevelWasRecord = false;
            LastLevelTime = 0f;
            LastLevelTimeWasRecord = false;
        }

        /// <summary>Lo llama cada escena de nivel al cargar, para saber en qué nivel estamos aunque se abra directo desde el Editor.</summary>
        public static void RegisterActiveLevel(string sceneName)
        {
            if (Catalog == null) return;
            LevelData level = Catalog.FindLevelByScene(sceneName);
            if (level != null) CurrentLevel = level;
        }

        public static void StartLevel(LevelData level)
        {
            if (level == null || !level.HasScene) return;
            CurrentLevel = level;
            // Primera vez que entras: el "¡NUEVO!" del mapa ya no sale (y se guarda).
            if (Save != null && Save.MarkVisited(level.id)) SaveSystem.Write(Save);
            Time.timeScale = 1f;
            SceneManager.LoadScene(level.sceneName);
        }

        /// <summary>Marca el nivel actual como completado y guarda.</summary>
        public static void CompleteCurrentLevel()
        {
            if (CurrentLevel == null || Progress == null) return;
            Progress.CompleteLevel(CurrentLevel);
            LastLevelScore = Stats != null ? Stats.Score : 0;
            LastLevelWasRecord = Save.RecordScore(CurrentLevel.id, LastLevelScore);
            LastLevelTimeWasRecord = Save.RecordTime(CurrentLevel.id, LastLevelTime);
            SaveSystem.Write(Save);
        }

        /// <summary>Registra un secreto encontrado y guarda. Devuelve true si es nuevo.</summary>
        public static bool FindSecret(string secretId)
        {
            bool isNew = Save.AddSecret(secretId);
            if (isNew)
            {
                SaveSystem.Write(Save);
                if (Stats != null) Stats.AddScore(Stats.secretPoints);
            }
            return isNew;
        }

        /// <summary>Bestiario: primera vez que ves a un patógeno (desbloquea su ficha). Devuelve true si es nuevo.</summary>
        public static bool SeePathogen(string id)
        {
            bool isNew = Save.AddSeen(id);
            if (isNew) SaveSystem.Write(Save);
            return isNew;
        }

        /// <summary>Bestiario: primera vez que derrotas a un patógeno. Devuelve true si es nuevo.</summary>
        public static bool DefeatPathogen(string id)
        {
            bool isNew = Save.AddDefeated(id);
            if (isNew) { Save.AddSeen(id); SaveSystem.Write(Save); }
            return isNew;
        }

        public static void MarkPrologueSeen()
        {
            Save.prologueSeen = true;
            SaveSystem.Write(Save);
        }

        public static void ResetProgress()
        {
            SaveSystem.Delete();
            save = new SaveData();
            progress = null;
        }

        /// <summary>Cambia a otra partida guardada (se carga la próxima vez que se pida Save/Progress).</summary>
        public static void SelectSlot(int slot)
        {
            SaveSystem.ActiveSlot = slot;
            save = null;
            progress = null;
        }

        /// <summary>Empieza esa partida desde cero (borra lo que tuviera) y la deja activa.</summary>
        public static bool NewGame(int slot)
        {
            SaveData fresh;
            try
            {
                fresh = SaveSystem.CreateNewSlot(SaveSystem.Folder, slot);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[GameSession] No se pudo crear la partida {slot}: {e.Message}");
                return false;
            }
            SelectSlot(slot);
            save = fresh;
            return true;
        }

        /// <summary>Borra una partida. Si era la activa, la sesión queda vacía.</summary>
        public static void DeleteSlot(int slot)
        {
            SaveSystem.DeleteSlot(slot);
            if (slot == SaveSystem.ActiveSlot) { save = null; progress = null; }
        }

        public static void GoToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneNames.MainMenu);
        }

        public static void GoToBodyMap()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneNames.BodyMap);
        }

        public static void ReloadCurrentScene()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
