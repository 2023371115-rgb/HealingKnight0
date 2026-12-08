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
    /// (healingknight_save.json) se pasa a la partida 1 si está libre o se conserva como copia aparte.
    /// </summary>
    public static class SaveSystem
    {
        public const int SlotCount = 4;
        private const string OldFileName = "healingknight_save.json";
        private const string ArchivedSavePrefix = "healingknight_save_anterior-";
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

        public static string SlotPath(int slot) => SlotPath(Folder, slot);

        private static string SlotPath(string folder, int slot) => Path.Combine(folder, $"healingknight_partida{slot}.json");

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

        internal static void WriteFile(string path, SaveData data, bool keepPrevious = true)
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
                if (!keepPrevious) File.Delete(backup);
                if (keepPrevious && ReadCandidate(path) != null)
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
                DeleteSlotFiles(Folder, slot);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] No se pudo borrar la partida {slot}: {e.Message}");
            }
        }

        internal static void DeleteSlotFiles(string folder, int slot)
        {
            lock (FileLock)
            {
                if (slot == 1) MigrateOldSave(folder, archive: true);
                string path = SlotPath(folder, slot);
                File.Delete(path + ".tmp");
                File.Delete(path + ".bak");
                File.Delete(path);
            }
        }

        internal static SaveData CreateNewSlot(string folder, int slot)
        {
            lock (FileLock)
            {
                if (slot == 1) MigrateOldSave(folder, archive: true);
                var fresh = new SaveData();
                WriteFile(SlotPath(folder, slot), fresh, keepPrevious: false);
                return fresh;
            }
        }

        public static void DeleteAll()
        {
            for (int i = 1; i <= SlotCount; i++) DeleteSlot(i);
            try
            {
                string old = Path.Combine(Application.persistentDataPath, OldFileName);
                if (File.Exists(old)) File.Delete(old);
                foreach (string archive in Directory.GetFiles(Folder, ArchivedSavePrefix + "*.json"))
                    File.Delete(archive);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] No se pudo borrar el guardado viejo: {e.Message}");
            }
        }

        /// <summary>El guardado anterior se migra a la partida 1 o se archiva si ya está ocupada.</summary>
        private static void MigrateOldSave()
        {
            try
            {
                MigrateOldSave(Folder);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] No se pudo migrar el guardado anterior: {e.Message}");
            }
        }

        internal static void MigrateOldSave(string folder, bool archive = false)
        {
            lock (FileLock)
            {
                string old = Path.Combine(folder, OldFileName);
                if (!File.Exists(old)) return;
                string first = SlotPath(folder, 1);
                // Al borrar o iniciar desde cero, conserva el original fuera de las ranuras.
                if (archive || File.Exists(first) || File.Exists(first + ".bak"))
                {
                    string copy = Path.Combine(folder, ArchivedSavePrefix + Guid.NewGuid().ToString("N") + ".json");
                    File.Move(old, copy);
                    Debug.Log($"[SaveSystem] Guardado anterior archivado en {copy}");
                    return;
                }
                File.Move(old, first);
                Debug.Log("[SaveSystem] El guardado anterior ahora es la Partida 1.");
            }
        }
    }
}
