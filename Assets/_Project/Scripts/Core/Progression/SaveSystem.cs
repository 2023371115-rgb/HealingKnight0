using System;
using System.IO;
using UnityEngine;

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
            return File.Exists(SlotPath(slot));
        }

        /// <summary>Cuándo se jugó por última vez esa partida (null si está vacía).</summary>
        public static DateTime? LastPlayed(int slot)
        {
            if (!SlotExists(slot)) return null;
            try { return File.GetLastWriteTime(SlotPath(slot)); }
            catch { return null; }
        }

        public static SaveData Load() => LoadSlot(ActiveSlot);

        /// <summary>Lee una partida sin activarla (para el resumen del menú). Vacía si no existe.</summary>
        public static SaveData LoadSlot(int slot)
        {
            MigrateOldSave();
            string path = SlotPath(slot);
            try
            {
                if (!File.Exists(path)) return new SaveData();
                SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return data ?? new SaveData();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] No se pudo leer la partida {slot}, se empieza de cero: {e.Message}");
                return new SaveData();
            }
        }

        public static void Write(SaveData data)
        {
            if (data == null) return;
            try
            {
                data.version = SaveData.CurrentVersion;
                File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] No se pudo guardar: {e.Message}");
            }
        }

        public static void Delete() => DeleteSlot(ActiveSlot);

        public static void DeleteSlot(int slot)
        {
            try
            {
                string path = SlotPath(slot);
                if (File.Exists(path)) File.Delete(path);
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
                if (File.Exists(first)) return;
                File.Move(old, first);
                Debug.Log("[SaveSystem] El guardado anterior ahora es la Partida 1.");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] No se pudo pasar el guardado viejo a la partida 1: {e.Message}");
            }
        }
    }
}
