using System.Collections.Generic;
using System.Text;
using HealingKnight.Core.Progression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HealingKnight.EditorTools
{
    /// <summary>
    /// Menú "Healing Knight" del Editor.
    /// "Crear proyecto base" genera (solo lo que falte): sprites placeholder, datos (medicamentos,
    /// tabla de efectividad, enemigos, sistemas y niveles), prefabs y escenas. Se puede volver a ejecutar
    /// para completar lo que falte y reparar referencias de prefabs y sprites en los assets existentes.
    /// </summary>
    public static class ProjectSetup
    {
        [MenuItem("Healing Knight/Crear proyecto base", priority = 0)]
        public static void CreateBaseProject() => CreateBaseProject(true);

        /// <summary>interactive = false: sin preguntas ni ventanas (para compilar en la nube).</summary>
        public static void CreateBaseProject(bool interactive)
        {
            if (interactive && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            try
            {
                EditorUtility.DisplayProgressBar("Healing Knight", "Creando datos...", 0.2f);
                var data = new DataSetup();
                data.Run();
                FeedbackSetup.CreateParticleMaterial();   // partículas (Resources/FX)
                AssetDatabase.SaveAssets();

                EditorUtility.DisplayProgressBar("Healing Knight", "Creando prefabs...", 0.5f);
                var prefabs = new PrefabSetup(data);
                prefabs.Run();
                data.AssignBestiaryPortraits();
                AssetDatabase.SaveAssets();

                EditorUtility.DisplayProgressBar("Healing Knight", "Creando escenas...", 0.8f);
                var scenes = new SceneSetup(data, prefabs);
                scenes.Run();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                EditorUtility.DisplayProgressBar("Healing Knight", "Creando Sprite Atlas...", 0.95f);
                AtlasSetup.CreateAll();
                var repairedScenes = new SortedSet<string>(System.StringComparer.Ordinal);
                PrefabRefRepair.Repair(out _, out int prefabLost, repairedScenes);
                SpriteRefRepair.Repair(out _, repairedScenes);

                EditorSceneManager.OpenScene(SceneSetup.MainMenuPath);

                var summary = new StringBuilder("Proyecto base listo.\n\n");
                summary.AppendLine($"Escenas nuevas: {scenes.Created.Count}");
                summary.AppendLine($"Escenas con referencias reparadas: {repairedScenes.Count}");
                foreach (string path in repairedScenes) summary.AppendLine($"- {path}");
                if (prefabLost > 0)
                    summary.AppendLine($"Referencias a prefabs pendientes: {prefabLost} (ver la consola).");
                summary.AppendLine("\nAbre MainMenu y dale Play, o abre Sandbox para probar mecánicas.");
                if (interactive) EditorUtility.DisplayDialog("Healing Knight", summary.ToString(), "Va");
                else Debug.Log("[Healing Knight] " + summary);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("Healing Knight/Abrir escena/Menú principal", priority = 20)]
        private static void OpenMainMenu() => Open(SceneSetup.MainMenuPath);

        [MenuItem("Healing Knight/Abrir escena/Mapa del cuerpo", priority = 21)]
        private static void OpenBodyMap() => Open(SceneSetup.BodyMapPath);

        [MenuItem("Healing Knight/Abrir escena/Digestivo · Estómago", priority = 22)]
        private static void OpenEstomago() => Open(SceneSetup.EstomagoPath);

        [MenuItem("Healing Knight/Abrir escena/Digestivo · Intestino delgado", priority = 23)]
        private static void OpenDelgado() => Open(SceneSetup.DelgadoPath);

        [MenuItem("Healing Knight/Abrir escena/Digestivo · Intestino grueso", priority = 24)]
        private static void OpenGrueso() => Open(SceneSetup.GruesoPath);

        [MenuItem("Healing Knight/Abrir escena/Digestivo · Boca (secreto)", priority = 25)]
        private static void OpenBoca() => Open(SceneSetup.BocaPath);

        [MenuItem("Healing Knight/Abrir escena/Respiratorio · Nariz", priority = 30)]
        private static void OpenNariz() => Open(SceneSetup.NarizPath);

        [MenuItem("Healing Knight/Abrir escena/Respiratorio · Tráquea", priority = 31)]
        private static void OpenTraquea() => Open(SceneSetup.TraqueaPath);

        [MenuItem("Healing Knight/Abrir escena/Respiratorio · Pulmones", priority = 32)]
        private static void OpenPulmones() => Open(SceneSetup.PulmonesPath);

        [MenuItem("Healing Knight/Abrir escena/Nervioso · Médula espinal", priority = 33)]
        private static void OpenMedula() => Open(SceneSetup.MedulaPath);

        [MenuItem("Healing Knight/Abrir escena/Nervioso · Cerebro", priority = 34)]
        private static void OpenCerebro() => Open(SceneSetup.CerebroPath);

        [MenuItem("Healing Knight/Abrir escena/Nervioso · Hipocampo (jefe rabia)", priority = 35)]
        private static void OpenHipocampo() => Open(SceneSetup.HipocampoPath);

        [MenuItem("Healing Knight/Abrir escena/Circulatorio · Bazo", priority = 36)]
        private static void OpenBazo() => Open(SceneSetup.BazoPath);

        [MenuItem("Healing Knight/Abrir escena/Circulatorio · Arterias y venas (vuelo)", priority = 37)]
        private static void OpenArteriasVenas() => Open(SceneSetup.ArteriasVenasPath);

        [MenuItem("Healing Knight/Abrir escena/Circulatorio · Corazón", priority = 38)]
        private static void OpenCorazon() => Open(SceneSetup.CorazonPath);


        [MenuItem("Healing Knight/Abrir escena/Circulatorio · Riñón (secreto)", priority = 40)]
        private static void OpenRinon() => Open(SceneSetup.RinonPath);

        [MenuItem("Healing Knight/Abrir escena/Final · Paciente 000 (Homúnculo)", priority = 39)]
        private static void OpenFinal() => Open(SceneSetup.FinalPath);

        [MenuItem("Healing Knight/Abrir escena/Extra · Mundo secreto (prueba)", priority = 41)]
        private static void OpenSecreto() => Open(SceneSetup.SecretoPath);

        [MenuItem("Healing Knight/Abrir escena/Sandbox", priority = 40)]
        private static void OpenSandbox() => Open(SceneSetup.SandboxPath);

        /// <summary>
        /// Borra TODO lo generado (datos, prefabs, escenas y sprites de prueba) y lo vuelve a crear.
        /// Úsalo cuando cambie la estructura del proyecto base y todavía no hayas personalizado esos assets.
        /// </summary>
        [MenuItem("Healing Knight/Regenerar proyecto base (borra lo generado)", priority = 1)]
        public static void RegenerateBaseProject()
        {
            bool ok = EditorUtility.DisplayDialog("Healing Knight",
                "Esto BORRA y vuelve a crear:\n\n" +
                "  _Project/Data\n  _Project/Prefabs\n  _Project/Scenes\n  _Project/Art/Placeholders\n\n" +
                "Cualquier cambio que hayas hecho en esos assets se pierde (tu arte en otras carpetas no se toca).\n\n¿Continuar?",
                "Regenerar", "Cancelar");
            if (!ok) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (string folder in new[]
                     {
                         DataSetup.DataFolder, PrefabSetup.Folder, SceneSetup.Folder, PlaceholderArt.Folder
                     })
            {
                if (AssetDatabase.IsValidFolder(folder)) AssetDatabase.DeleteAsset(folder);
            }
            AssetDatabase.Refresh();

            CreateBaseProject();
        }

        [MenuItem("Healing Knight/Borrar TODAS las partidas guardadas", priority = 40)]
        private static void DeleteSave()
        {
            if (!EditorUtility.DisplayDialog("Healing Knight",
                    $"¿Borrar las {SaveSystem.SlotCount} partidas guardadas?\n(Para borrar solo una, usa el botón \"Partidas\" del menú del juego.)\n\n" + SaveSystem.Folder,
                    "Borrar todas", "Cancelar"))
                return;
            SaveSystem.DeleteAll();
            Debug.Log("[Healing Knight] Partidas borradas.");
        }

        private static string sceneAfterPlay;

        private static void Open(string path)
        {
            if (EditorApplication.isPlaying)
            {
                // En Play no se puede cambiar de escena desde el menú: primero se sale de Play y luego se abre.
                sceneAfterPlay = path;
                EditorApplication.playModeStateChanged -= OpenAfterPlay;
                EditorApplication.playModeStateChanged += OpenAfterPlay;
                EditorApplication.isPlaying = false;
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
            {
                EditorUtility.DisplayDialog("Healing Knight", "Esa escena no existe todavía. Ejecuta 'Healing Knight > Crear proyecto base'.", "Va");
                return;
            }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(path);
        }

        private static void OpenAfterPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.playModeStateChanged -= OpenAfterPlay;
            string path = sceneAfterPlay;
            sceneAfterPlay = null;
            if (!string.IsNullOrEmpty(path)) Open(path);
        }
    }
}
