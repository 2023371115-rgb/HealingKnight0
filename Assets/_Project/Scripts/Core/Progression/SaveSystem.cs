using System;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("HealingKnight.Tests.EditMode")]

namespace HealingKnight.Core.Progression
{
    /// <summary>
    /// Guarda y carga el progreso como JSON en la carpeta de datos del usuario, con VARIAS PARTIDAS (ranuras):
    /// healingknight_partida1.json ... healingknight_partida4.json. Load/Write/Delete usan la partida ACTIVA
    /// (la última que elegiste; se recuerda con PlayerPrefs). El guardado viejo de una sola partida
    /// (healingknight_save.json) se pasa solo a la partida 1.
    /// </summary>
    public static class SaveSystem
    {
        public const int SlotCount = 4;
        private const string OldFileName = "healingknight_save.json";
        private const string SlotKey = "healingknight_partida";
        private static readonly object FileLock = new object();

        private static int activeSlot;   // 0 = aún no se lee de PlayerPrefs

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => activeSlot = 0;

        /// <summary>La partida que se está jugando (1..SlotCount).</summary>
        public static int ActiveSlot
        {
            get
            {
                if (activeSlot == 0) activeSlot = Mathf.Clamp(PlayerPrefs.GetInt(SlotKey, 1), 1, SlotCount);
                return activeSlot;
            }
            set
            {
                activeSlot = Mathf.Clamp(value, 1, SlotCount);
                PlayerPrefs.SetInt(SlotKey, activeSlot);
                PlayerPrefs.Save();
            }
        }

        public static string FilePath => SlotPath(ActiveSlot);
        public static string Folder => Application.persistentDataPath;

        public static string SlotPath(int slot) => Path.Combine(Application.persistentDataPath, $"healingknight_partida{slot}.json");

        public static bool SlotExists(int slot)
        {
            MigrateOldSave();
            string path = SlotPath(slot);
            return File.Exists(path) || File.Exists(path + ".bak");
        }

        /// <summary>Cuándo se jugó por última vez esa partida (null si está vacía).</summary>
        public static DateTime? LastPlayed(int slot)
        {
            if (!SlotExists(slot)) return null;
            try
            {
                string path = SlotPath(slot);
                return File.GetLastWriteTime(File.Exists(path) ? path : path + ".bak");
            }
            catch { return null; }
        }

        public static SaveData Load() => LoadSlot(ActiveSlot);

        /// <summary>Lee una partida sin activarla (para el resumen del menú). Vacía si no existe.</summary>
        public static SaveData LoadSlot(int slot)
        {
            MigrateOldSave();
            return ReadFile(SlotPath(slot));
        }

        public static void Write(SaveData data)
        {
            if (data == null) return;
            try
            {
                WriteFile(FilePath, data);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] No se pudo guardar: {e.Message}");
            }
        }

        internal static SaveData ReadFile(string path)
        {
            lock (FileLock)
                return TryRead(path) ?? TryRead(path + ".bak") ?? new SaveData();
        }

        internal static void WriteFile(string path, SaveData data)
        {
            lock (FileLock)
            {
                string temporary = path + ".tmp";
                string backup = path + ".bak";
                data.version = SaveData.CurrentVersion;
                data.creador = Firma.Creador;
                data.sello = Firma.SelloCodificado;
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
                if (ReadCandidate(temporary) == null) throw new IOException("El guardado temporal no se pudo verificar.");

                // Cada movimiento se hace en la misma carpeta. Si la segunda operación se interrumpe,
                // la partida anterior sigue en .bak. Una copia dañada nunca reemplaza el respaldo.
                if (ReadCandidate(path) != null)
                {
                    File.Delete(backup);
                    File.Move(path, backup);
                }
                else
                {
                    File.Delete(path);
                }
                File.Move(temporary, path);
            }
        }

        private static SaveData TryRead(string path)
        {
            try
            {
                return ReadCandidate(path);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] No se pudo leer {Path.GetFileName(path)}: {e.Message}");
                return null;
            }
        }

        private static SaveData ReadCandidate(string path)
        {
            if (!File.Exists(path)) return null;
            string json = File.ReadAllText(path);
            try
            {
                SaveData data = JsonUtility.FromJson<SaveData>(json);
                return data != null && data.completedLevels != null && data.formulas != null ? data : null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public static void Delete() => DeleteSlot(ActiveSlot);

        public static void DeleteSlot(int slot)
        {
            try
            {
                string path = SlotPath(slot);
                lock (FileLock)
                {
                    File.Delete(path + ".tmp");
                    File.Delete(path + ".bak");
                    File.Delete(path);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] No se pudo borrar la partida {slot}: {e.Message}");
            }
        }

        public static void DeleteAll()
        {
            for (int i = 1; i <= SlotCount; i++) DeleteSlot(i);
            try
            {
                string old = Path.Combine(Application.persistentDataPath, OldFileName);
                if (File.Exists(old)) File.Delete(old);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] No se pudo borrar el guardado viejo: {e.Message}");
            }
        }

        /// <summary>El guardado de antes (una sola partida) pasa a ser la partida 1, si esa está libre.</summary>
        private static void MigrateOldSave()
        {
            try
            {
                string old = Path.Combine(Application.persistentDataPath, OldFileName);
                if (!File.Exists(old)) return;
                string first = SlotPath(1);
                lock (FileLock)
                {
                    if (File.Exists(first) || File.Exists(first + ".bak") || !File.Exists(old)) return;
                    File.Move(old, first);
                }
                Debug.Log("[SaveSystem] El guardado anterior ahora es la Partida 1.");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] No se pudo pasar el guardado viejo a la partida 1: {e.Message}");
            }
        }
    }
}
