using UnityEditor;
using UnityEngine;

namespace HealingKnight.EditorTools
{
    /// <summary>
    /// Para compilar en la nube (Unity Build Automation). Las escenas, prefabs y datos NO están en git: los genera
    /// "Crear proyecto base". Por eso el build en la nube debe llamar primero a este método:
    ///   Build Automation → la configuración → Advanced Settings → Pre-Export Method:
    ///   HealingKnight.EditorTools.CloudBuild.PreExport
    /// Arma todo sin ventanas, deja la lista de escenas del build y la compresión Web que acepta Unity Play.
    /// </summary>
    public static class CloudBuild
    {
        public static void PreExport()
        {
            Debug.Log("[CloudBuild] Generando el proyecto base...");
            ProjectSetup.CreateBaseProject(false);
            AssetDatabase.SaveAssets();

            if (PlayerSettings.productName == "New Unity Project" || string.IsNullOrEmpty(PlayerSettings.productName))
                PlayerSettings.productName = "Healing Knight";

            // Web: Gzip con "decompression fallback" funciona en cualquier servidor (Unity Play, itch.io).
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;

            int count = 0;
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes) if (s.enabled) count++;
            Debug.Log($"[CloudBuild] Listo: {count} escenas en la lista del build.");
            if (count == 0) Debug.LogError("[CloudBuild] No quedó ninguna escena en la lista del build.");
        }
    }
}
