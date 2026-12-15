using System.IO;
using UnityEditor;
using UnityEngine;

namespace HealingKnight.EditorTools
{
    /// <summary>
    /// "Cannot open file '....meta' for write" / "Failed to write meta file": Unity no puede guardar un .meta porque el
    /// archivo quedó de SOLO LECTURA (pasa al copiar el proyecto de un .zip, de Drive o de una memoria). Entonces sus
    /// cambios (p. ej. el empaquetado de los Sprite Atlas) no se guardan y el error sale cada vez.
    /// Al abrir el editor se les quita el "solo lectura" a los archivos de Assets/_Project (una vez por sesión), y
    /// también desde el menú. Si los errores siguen, es otro programa que los tiene abiertos (antivirus, sincronización
    /// de Drive/OneDrive o GitHub Desktop a media operación) o el disco está lleno.
    /// </summary>
    [InitializeOnLoad]
    public static class ReadOnlyFix
    {
        private const string Root = "Assets/_Project";
        private const string DoneKey = "HealingKnight.ReadOnlyFix.Done";

        static ReadOnlyFix()
        {
            if (SessionState.GetBool(DoneKey, false)) return;
            SessionState.SetBool(DoneKey, true);
            EditorApplication.delayCall += () => Run(false);
        }

        [MenuItem("Healing Knight/Quitar 'solo lectura' a los archivos del proyecto", priority = 3)]
        public static void RunMenu()
        {
            int n = Run(true);
            EditorUtility.DisplayDialog("Healing Knight",
                n > 0 ? $"Se les quitó el 'solo lectura' a {n} archivos. Vuelve a correr lo que dio error (p. ej. Crear Sprite Atlas)."
                      : "Ningún archivo estaba en solo lectura. Si sigue el error, cierra el antivirus/sincronización o revisa el espacio en disco.", "Va");
        }

        public static int Run(bool verbose)
        {
            if (!Directory.Exists(Root)) return 0;
            int fixedCount = 0;
            foreach (string file in Directory.GetFiles(Root, "*", SearchOption.AllDirectories))
            {
                try
                {
                    FileAttributes a = File.GetAttributes(file);
                    if ((a & FileAttributes.ReadOnly) == 0) continue;
                    File.SetAttributes(file, a & ~FileAttributes.ReadOnly);
                    fixedCount++;
                }
                catch (System.Exception e)
                {
                    if (verbose) Debug.LogWarning($"[Healing Knight] No se pudo cambiar {file}: {e.Message}");
                }
            }
            if (fixedCount > 0 || verbose) Debug.Log($"[Healing Knight] Archivos que estaban en solo lectura: {fixedCount}");
            return fixedCount;
        }
    }
}
