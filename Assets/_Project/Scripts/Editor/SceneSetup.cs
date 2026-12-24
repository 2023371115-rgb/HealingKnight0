using System.Collections.Generic;
using System.IO;
using System.Linq;
using HealingKnight.Core.Progression;
using HealingKnight.Gameplay.CameraSystem;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Final;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Hazards;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HealingKnight.EditorTools
{
    /// <summary>
    /// Crea las escenas base: menú, mapa del cuerpo, los 3 niveles del Sistema Digestivo en gris y un Sandbox.
    /// Los niveles son de prueba: muévelos, cambia oleadas y pon tu arte encima.
    /// </summary>
    internal partial class SceneSetup
    {
        public const string Folder = "Assets/_Project/Scenes";

        private readonly DataSetup data;
        private readonly PrefabSetup prefabs;
        private readonly List<string> created = new List<string>();

        public SceneSetup(DataSetup data, PrefabSetup prefabs)
        {
            this.data = data;
            this.prefabs = prefabs;
        }

        public IReadOnlyList<string> Created => created;

        public static string MainMenuPath => $"{Folder}/MainMenu.unity";
        public static string BodyMapPath => $"{Folder}/BodyMap.unity";
        public static string EstomagoPath => $"{Folder}/Levels/Digestivo/Digestivo_Estomago.unity";
        public static string DelgadoPath => $"{Folder}/Levels/Digestivo/Digestivo_IntestinoDelgado.unity";
        public static string GruesoPath => $"{Folder}/Levels/Digestivo/Digestivo_IntestinoGrueso.unity";
        public static string BocaPath => $"{Folder}/Levels/Digestivo/Digestivo_Boca.unity";
        /// <summary>Solo para verlo en el editor: no está en la compilación ni en el mapa.</summary>
        public static string SecretoPath => $"{Folder}/Extra/Secreto_MundoNuevo.unity";
        public static string SandboxPath => $"{Folder}/Sandbox/Sandbox.unity";
        public static string NarizPath => $"{Folder}/Levels/Respiratorio/Respiratorio_Nariz.unity";
        public static string TraqueaPath => $"{Folder}/Levels/Respiratorio/Respiratorio_Traquea.unity";
        public static string PulmonesPath => $"{Folder}/Levels/Respiratorio/Respiratorio_Pulmones.unity";
        public static string MedulaPath => $"{Folder}/Levels/Nervioso/Nervioso_Medula.unity";
        public static string CerebroPath => $"{Folder}/Levels/Nervioso/Nervioso_Cerebro.unity";
        public static string HipocampoPath => $"{Folder}/Levels/Nervioso/Nervioso_Hipocampo.unity";
        public static string OjoPath => $"{Folder}/Levels/Nervioso/Nervioso_Ojo.unity";
        public static string AmigdalasPath => $"{Folder}/Levels/Respiratorio/Respiratorio_Amigdalas.unity";
        public static string ArteriasVenasPath => $"{Folder}/Levels/Circulatorio/Circulatorio_ArteriasVenas.unity";
        public static string BazoPath => $"{Folder}/Levels/Circulatorio/Circulatorio_Bazo.unity";
        public static string CorazonPath => $"{Folder}/Levels/Circulatorio/Circulatorio_Corazon.unity";
        public static string RinonPath => $"{Folder}/Levels/Circulatorio/Circulatorio_Rinon.unity";
        /// <summary>JEFE FINAL (Paciente 000): no es de ningún sistema; se abre al terminar los cuatro.</summary>
        public static string FinalPath => $"{Folder}/Levels/Final/{DataSetup.FinalSceneName}.unity";

        public void Run()
        {
            AssignLevelPreviews();
            CreateIfMissing(MainMenuPath, () => BuildMenuScene<MainMenuScreen>("MainMenu", new Color(0.35f, 0.08f, 0.14f)));
            CreateIfMissing(BodyMapPath, () => BuildMenuScene<BodyMapScreen>("BodyMap", new Color(0.12f, 0.06f, 0.1f)));
            CreateIfMissing(EstomagoPath, BuildEstomago);
            CreateIfMissing(DelgadoPath, BuildDelgado);
            CreateIfMissing(GruesoPath, BuildGrueso);
            CreateIfMissing(BocaPath, BuildBoca);
            CreateIfMissing(NarizPath, BuildNariz);
            CreateIfMissing(TraqueaPath, BuildTraquea);
            CreateIfMissing(PulmonesPath, BuildPulmones);
            CreateIfMissing(MedulaPath, BuildMedula);
            CreateIfMissing(CerebroPath, BuildCerebro);
            CreateIfMissing(HipocampoPath, BuildHipocampo);
            CreateIfMissing(OjoPath, BuildOjo);
            CreateIfMissing(AmigdalasPath, BuildAmigdalas);
            CreateIfMissing(ArteriasVenasPath, BuildArteriasVenas);
            CreateIfMissing(BazoPath, BuildBazo);
            CreateIfMissing(CorazonPath, BuildCorazon);
            CreateIfMissing(RinonPath, BuildRinon);
            CreateIfMissing(FinalPath, BuildFinal);
            CreateIfMissing(SecretoPath, BuildMundoSecreto);
            CreateIfMissing(SandboxPath, BuildSandbox);

            // Se registran SIEMPRE (aunque una escena haya fallado), solo las que existen en disco.
            var scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuPath, true),
                new EditorBuildSettingsScene(BodyMapPath, true),
                new EditorBuildSettingsScene(EstomagoPath, true),
                new EditorBuildSettingsScene(DelgadoPath, true),
                new EditorBuildSettingsScene(GruesoPath, true),
                new EditorBuildSettingsScene(BocaPath, true),
                new EditorBuildSettingsScene(NarizPath, true),
                new EditorBuildSettingsScene(TraqueaPath, true),
                new EditorBuildSettingsScene(PulmonesPath, true),
                new EditorBuildSettingsScene(MedulaPath, true),
                new EditorBuildSettingsScene(CerebroPath, true),
                new EditorBuildSettingsScene(HipocampoPath, true),
                new EditorBuildSettingsScene(OjoPath, true),
                new EditorBuildSettingsScene(AmigdalasPath, true),
                new EditorBuildSettingsScene(ArteriasVenasPath, true),
                new EditorBuildSettingsScene(BazoPath, true),
                new EditorBuildSettingsScene(CorazonPath, true),
                new EditorBuildSettingsScene(RinonPath, true),
                new EditorBuildSettingsScene(FinalPath, true),
                new EditorBuildSettingsScene(SandboxPath, true),
            };
            EditorBuildSettings.scenes = System.Array.FindAll(scenes, sc => File.Exists(sc.path));
            if (failed.Count > 0)
                Debug.LogError($"[Healing Knight] {failed.Count} escena(s) no se pudieron armar: {string.Join(", ", failed)}. " +
                               "El error de cada una está arriba en la consola (el primero en rojo con 'Falló al armar').");
        }

        private readonly List<string> failed = new List<string>();

        // ---------------------------------------------------------------- medicamentos de cada nivel

        private static PracticeGate.Lessons EntranceLessons(string path)
        {
            if (path == EstomagoPath) return PracticeGate.Lessons.Basics | PracticeGate.Lessons.Bombs;
            if (path == OjoPath) return PracticeGate.Lessons.Cover | PracticeGate.Lessons.Bombs;
            if (path == BocaPath || path == DelgadoPath || path == NarizPath || path == TraqueaPath ||
                path == MedulaPath || path == BazoPath) return PracticeGate.Lessons.Bombs;
            return PracticeGate.Lessons.None;
        }

        /// <summary>
        /// Revisa TODO lo que hay en la escena recién armada (enemigos sueltos, arenas, oleadas de vuelo, jefes y lo que
        /// ellos sueltan) y le da al nivel SOLO los medicamentos que sirven: los que son EFECTIVOS contra algún enemigo
        /// (o, si un enemigo no tiene ninguno efectivo, los que su ficha marca como parciales). Mínimo 2, para que siga
        /// habiendo que elegir. Así hay menos que recorrer al cambiar. Se guarda en LevelManager.levelLoadout.
        /// Medicamentos posibles: los genéricos, el regional del sistema y el antiparasitario (los parásitos salen en todos).
        /// </summary>
        private void AssignLevelLoadout(string path)
        {
            LevelManager manager = Object.FindAnyObjectByType<LevelManager>();
            if (manager == null || data.Table == null) return;
            if (path == FinalPath)
            {
                // JEFE FINAL: aquí traes los OCHO (lo que aprendiste en todo el viaje).
                var all = new[] { data.Antibiotico, data.Antiviral, data.Antiinflamatorio, data.Antihistaminico,
                    data.Antiparasitario, data.Mucolitico, data.Anticonvulsivo, data.Anticoagulante };
                var finalSo = new SerializedObject(manager);
                SerializedProperty finalList = finalSo.FindProperty("levelLoadout");
                if (finalList == null) return;
                finalList.arraySize = all.Length;
                for (int i = 0; i < all.Length; i++) finalList.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
                finalSo.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log($"[Setup] {Path.GetFileNameWithoutExtension(path)}: medicamentos del nivel → los 8");
                return;
            }
            try
            {
                var pool = new List<HealingKnight.Core.Combat.MedicationData> { data.Antibiotico, data.Antiviral, data.Antiinflamatorio, data.Antihistaminico };
                HealingKnight.Core.Combat.MedicationData regional =
                    path.Contains("/Digestivo/") ? data.Antiparasitario :
                    path.Contains("/Respiratorio/") ? data.Mucolitico :
                    path.Contains("/Nervioso/") ? data.Anticonvulsivo :
                    path.Contains("/Circulatorio/") ? data.Anticoagulante : null;
                if (regional != null && !pool.Contains(regional)) pool.Add(regional);
                if (!pool.Contains(data.Antiparasitario)) pool.Add(data.Antiparasitario);

                var enemies = new HashSet<EnemyData>();
                var seen = new HashSet<Object>();
                foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
                    CollectEnemies(mb, enemies, seen, 0);

                var needed = new HashSet<HealingKnight.Core.Combat.MedicationData>();
                // Élites con contra especial (el antihistamínico calma la alergia del anisakis): que lo traigas.
                foreach (EliteEnemy elite in Object.FindObjectsByType<EliteEnemy>(FindObjectsInactive.Include))
                    if (elite.Counter != null && pool.Contains(elite.Counter)) needed.Add(elite.Counter);
                // Élites y minijefes con perfil: los medicamentos que les sirven (sin los contraindicados).
                foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
                    if (mb is IProfiledEnemy profiled && profiled.Profile != null)
                        foreach (HealingKnight.Core.Combat.MedicationData m in profiled.Profile.UsefulMedications())
                            if (pool.Contains(m)) needed.Add(m);
                foreach (EnemyData e in enemies)
                {
                    var effective = new List<HealingKnight.Core.Combat.MedicationData>();
                    foreach (var m in pool)
                        if (m != null && e.Evaluate(data.Table, m) == HealingKnight.Core.Combat.Effectiveness.Effective) effective.Add(m);
                    // "Cualquier cápsula le sirve" (LDL, el cálculo...): no obliga a traer nada en especial.
                    if (effective.Count >= pool.Count) continue;
                    foreach (var m in effective) needed.Add(m);
                    if (effective.Count > 0 || e.weaknesses == null) continue;
                    foreach (EnemyWeakness w in e.weaknesses)
                        if (w != null && w.medication != null && pool.Contains(w.medication) && w.result != HealingKnight.Core.Combat.Effectiveness.Ineffective)
                            needed.Add(w.medication);
                }
                var loadout = new List<HealingKnight.Core.Combat.MedicationData>();
                foreach (var m in pool) if (m != null && needed.Contains(m)) loadout.Add(m);
                foreach (var m in pool) { if (loadout.Count >= 2) break; if (m != null && !loadout.Contains(m)) loadout.Add(m); }

                var so = new SerializedObject(manager);
                SerializedProperty list = so.FindProperty("levelLoadout");
                if (list == null) return;
                list.arraySize = loadout.Count;
                for (int i = 0; i < loadout.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = loadout[i];
                so.ApplyModifiedPropertiesWithoutUndo();
                var names = new List<string>();
                foreach (var m in loadout) names.Add(m.displayName);
                Debug.Log($"[Setup] {Path.GetFileNameWithoutExtension(path)}: medicamentos del nivel → {string.Join(", ", names)} ({enemies.Count} tipos de enemigo)");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[Setup] No se pudieron calcular los medicamentos de {path}: {e.Message}");
            }
        }

        /// <summary>Junta los EnemyData que puede haber en el nivel: lo que la escena tiene a mano y los prefabs a los que
        /// apunta (con lo que esos sueltan), unos niveles hacia adentro.</summary>
        private static void CollectEnemies(Object o, HashSet<EnemyData> enemies, HashSet<Object> seen, int depth)
        {
            if (o == null || depth > 3 || !seen.Add(o)) return;
            if (o is EnemyData d) { enemies.Add(d); return; }
            if (o is GameObject go)
            {
                foreach (MonoBehaviour c in go.GetComponentsInChildren<MonoBehaviour>(true)) CollectEnemies(c, enemies, seen, depth + 1);
                return;
            }
            if (!(o is MonoBehaviour) || o is LevelManager) return;
            var so = new SerializedObject(o);
            SerializedProperty it = so.GetIterator();
            while (it.Next(true))
            {
                if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
                Object r = it.objectReferenceValue;
                if (r is EnemyData ed) enemies.Add(ed);
                else if (r is MonoBehaviour m && EditorUtility.IsPersistent(m)) CollectEnemies(m.gameObject, enemies, seen, depth + 1);
                else if (r is GameObject g && EditorUtility.IsPersistent(g)) CollectEnemies(g, enemies, seen, depth + 1);
            }
        }

        private void CreateIfMissing(string path, System.Action build)
        {
            if (File.Exists(path)) return;
            SetupUtils.EnsureFolder(Path.GetDirectoryName(path));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Al abrir una escena nueva Unity descarga los assets que no se están usando, y las
            // referencias que teníamos a prefabs y datos quedan "destruidas". Se vuelven a cargar
            // del disco (no se crea nada nuevo: ya existen).
            data.Run();
            prefabs.Run();
            signTheme = SignThemeFor(path);
            currentScenePath = path;
            signRoot = null;
            placedSigns.Clear();

            try
            {
                build();
                FinishSigns();
                AssignLevelLoadout(path);
                LevelManager level = Object.FindAnyObjectByType<LevelManager>();
                if (level != null) level.entranceLessons = EntranceLessons(path);
            }
            catch (System.Exception e)
            {
                // Un error en un nivel no debe impedir que se armen los demás ni que se registren en la compilación.
                Debug.LogError($"[Healing Knight] Falló al armar {Path.GetFileNameWithoutExtension(path)}: {e}");
                failed.Add(Path.GetFileNameWithoutExtension(path));
            }
            EditorSceneManager.SaveScene(scene, path);
            created.Add(path);
        }

        // ---------- Menús ----------

        private void BuildMenuScene<T>(string name, Color background) where T : Component
        {
            CreateCamera(background, false);
            var go = new GameObject(name, typeof(T));
            ConfigureMenuArt(go.GetComponent<T>());
        }

        private const string UIArtFolder = "Assets/_Project/Art/UI";

        /// <summary>
        /// Le da al menú y al mapa del cuerpo el arte del juego: la letra (Titan One), los microbios que flotan de fondo,
        /// el fondo pintado y, en el mapa, la "foto" de cada nivel (su fondo pintado).
        /// Opcionales: Art/UI/Portada.png (fondo del menú) y Art/UI/Logo.png (título dibujado).
        /// </summary>
        private void ConfigureMenuArt(Component screen)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>($"{UIArtFolder}/Fuentes/TitanOne-Regular.ttf");
            SetupUtils.SetRef(screen, "titleFont", font);
            SetupUtils.SetRef(screen, "bodyFont", font);

            var bugs = new List<Object>();
            string[] bugFiles =
            {
                "Estomago/HPylori_Normal", "Estomago/HPyloriUreasa_Normal", "Estomago/Anisakis_Arrastra",
                "Delgado/Giardia_Normal", "Delgado/Rotavirus_Normal", "Delgado/Proglotido_Normal",
                "Grueso/Entamoeba_Normal", "Grueso/CDifficile_Normal", "Grueso/Oxiuro_Normal",
                "Grueso/Flora_Normal", "Grueso/Flora_Bifido", "Grueso/Flora_Strepto", "Grueso/Flora_Akkermansia"
            };
            foreach (string f in bugFiles)
            {
                Sprite sp = PrefabSetup.ArtByWidth($"{PrefabSetup.EnemyArtRoot}/{f}.png", 1.5f, new Vector2(0.5f, 0f));
                if (sp != null) bugs.Add(sp);
            }
            SetupUtils.SetRefArray(screen, "microbes", bugs.ToArray());

            if (screen is MainMenuScreen)
            {
                Sprite cover = PrefabSetup.ArtByWidth($"{UIArtFolder}/Portada.png", 19.2f);
                if (cover == null) cover = LoadBackdrop("Fondo_Estomago");
                SetupUtils.SetRef(screen, "background", cover);
                SetupUtils.SetRef(screen, "logo", PrefabSetup.ArtByWidth($"{UIArtFolder}/Logo.png", 10f));
            }
            else if (screen is BodyMapScreen && data.Catalog != null)
            {
                var ids = new List<string>();
                var art = new List<Object>();
                foreach (SystemData system in data.Catalog.systems)
                {
                    if (system == null) continue;
                    foreach (LevelData level in system.levels)
                    {
                        if (level == null) continue;
                        Sprite sp = LevelBackdrop(level);
                        if (sp == null) continue;
                        ids.Add(level.id);
                        art.Add(sp);
                    }
                }
                var so = new SerializedObject(screen);
                SerializedProperty idsProp = so.FindProperty("levelIds");
                idsProp.arraySize = ids.Count;
                for (int i = 0; i < ids.Count; i++) idsProp.GetArrayElementAtIndex(i).stringValue = ids[i];
                so.ApplyModifiedPropertiesWithoutUndo();
                SetupUtils.SetRefArray(screen, "levelArt", art.ToArray());
            }
        }

        /// <summary>
        /// La pintura de fondo de un nivel: "digestivo_estomago" -> Fondo_Estomago; "circulatorio_arterias_venas" ->
        /// Fondo_ArteriasVenas (o Fondo_Arterias_venas). Arterias y venas no usa la pintura en el nivel (el vuelo tiene
        /// su fondo de sangre animado), solo en su botón del mapa y en avisos.
        /// </summary>
        private static Sprite LevelBackdrop(LevelData level)
        {
            if (level == null || string.IsNullOrEmpty(level.id)) return null;
            string key = level.id.Substring(level.id.IndexOf('_') + 1);
            Sprite sp = key.Length > 0 ? LoadBackdrop("Fondo_" + char.ToUpper(key[0]) + key.Substring(1)) : null;
            if (sp == null && key.Contains("_"))
            {
                string pascal = "";
                foreach (string part in key.Split('_'))
                    if (part.Length > 0) pascal += char.ToUpper(part[0]) + part.Substring(1);
                sp = LoadBackdrop("Fondo_" + pascal);
            }
            return sp;
        }

        /// <summary>
        /// Pone la imagen de cada nivel (su fondo pintado) en LevelData.preview: la usa la tarjeta
        /// "¡NUEVO NIVEL SECRETO DESBLOQUEADO!". Corre siempre (también con escenas que ya existían).
        /// </summary>
        private void AssignLevelPreviews()
        {
            if (data.Catalog == null) return;
            foreach (SystemData system in data.Catalog.systems)
            {
                if (system == null) continue;
                foreach (LevelData level in system.levels)
                {
                    if (level == null || level.preview != null) continue;
                    Sprite sp = LevelBackdrop(level);
                    if (sp == null) continue;
                    level.preview = sp;
                    EditorUtility.SetDirty(level);
                }
            }
        }

        // ---------- Piezas comunes de nivel ----------

        private static Camera CreateCamera(Color background, bool gameplay)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 2.5f, -10f);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            go.AddComponent<AudioListener>();
            if (gameplay) go.AddComponent<GameCamera>();

            AddGlobalLight2D();
            return cam;
        }

        /// <summary>
        /// Agrega una luz global 2D (URP). Se busca por nombre porque, según la versión de Unity,
        /// Light2D vive en un assembly distinto; así no dependemos de cuál sea.
        /// </summary>
        private static void AddGlobalLight2D()
        {
            System.Type lightType = null;
            foreach (var assemblyName in new[] { "Unity.RenderPipelines.Universal.Runtime", "Unity.RenderPipelines.Universal.2D.Runtime" })
            {
                lightType = System.Type.GetType("UnityEngine.Rendering.Universal.Light2D, " + assemblyName);
                if (lightType != null) break;
            }
            if (lightType == null) return;

            var go = new GameObject("Global Light 2D");
            Component light = go.AddComponent(lightType);

            var typeProp = lightType.GetProperty("lightType");
            if (typeProp != null && typeProp.CanWrite)
                typeProp.SetValue(light, System.Enum.Parse(typeProp.PropertyType, "Global"));

            var intensityProp = lightType.GetProperty("intensity");
            if (intensityProp != null && intensityProp.CanWrite) intensityProp.SetValue(light, 1f);
        }

        private enum Decor { Blobs, Rings, Alveoli, Veins, Villi, Folds, Neurons, None }

        private struct LevelStyle
        {
            public Color background, wall, floor, floorEdge, blob;
            public Decor decor;
            /// <summary>Si alfa > 0: luz al final del nivel y bruma de color.</summary>
            public Color glow;
            /// <summary>Cilios a lo largo del piso (Sistema Respiratorio).</summary>
            public bool cilia;
            /// <summary>Si alfa > 0: líquido brillante en el fondo de los huecos (ácido, bilis...). Caer sigue costando vida.</summary>
            public Color pitLiquid;
            /// <summary>Si alfa > 0: gotas que escurren de las plataformas y la orilla del piso.</summary>
            public Color drip;
            /// <summary>Venas o detalles del fondo (Decor.Veins/Villi/Folds/Neurons).</summary>
            public Color detail;
            /// <summary>Las plataformas tienen tallo hasta el piso (tejido nervioso tipo hongo).</summary>
            public bool platformStems;
            /// <summary>
            /// Imagen de fondo (nombre del PNG en Art/Fondos, sin ".png"). Si existe, reemplaza la pared y los
            /// adornos de placeholder y se desliza lento con la cámara (LevelBackdrop). Si no existe, se usa lo de siempre.
            /// </summary>
            public string backdrop;
            /// <summary>
            /// Lagos de ácido HUNDIDOS en el piso (x = inicio, y = ancho): el piso baja un poco y el ácido llena la
            /// cavidad. Si hay alguno, los huecos también se llenan de ácido animado (en vez del líquido fijo).
            /// </summary>
            public Vector2[] basins;
            /// <summary>
            /// Alberca de marea al final del nivel: x = inicio, y = ancho, z = hondo, w = hasta dónde sube el ácido
            /// SOBRE el piso. Siempre tiene ácido (nunca se seca); solo se cruza sobre la comida que flota.
            /// </summary>
            public Vector4 tidePool;
            /// <summary>
            /// Colores del líquido animado (huecos y lagos): hondo, superficie, contorno, brillo.
            /// Si 'liquidSurface' no tiene alfa, se usa el ácido verde de siempre.
            /// </summary>
            public Color liquidDeep, liquidSurface, liquidOutline, liquidCrest;
            /// <summary>
            /// Arte pixel del piso y las plataformas (Art/Tejidos/Tejido_&lt;nombre&gt;_Piso/_Relleno/_Plataforma.png,
            /// los genera Tools/Art/generar_tejido.py). Vacío o sin PNG = bloques de color de siempre.
            /// </summary>
            public string tissue;
            /// <summary>Nivel de VUELO (sistema circulatorio): sin piso ni pared de fondo; el vaso lo arma su nivel.</summary>
            public bool flight;
        }

        private const string TissueFolder = "Assets/_Project/Art/Tejidos";
        private const float TissuePixelsPerUnit = 256f; // arte de caricatura en alta resolución (Tools/Art)
        private static readonly Dictionary<string, Sprite> tissueCache = new Dictionary<string, Sprite>();
        private Sprite tissueFloor, tissueFill, tissuePlatform, softShadow, verticalShadow;

        /// <summary>
        /// Carga un PNG de Art/Tejidos listo para repetirse (drawMode Tiled): Sprite, malla completa (FullRect).
        /// 'pixelArt' = filtro Point sin mipmaps; si no, Trilinear con mipmaps (dibujo liso que se ve chico en pantalla).
        /// 'border' = píxeles de las orillas que NO se repiten (izq, abajo, der, arriba), para las puntas de las plataformas.
        /// Se carga una vez por armado (si se reimporta dos veces, la primera referencia se pierde).
        /// </summary>
        private static Sprite LoadTissue(string file, Vector2 pivot, Vector4 border, bool pixelArt = false, string folder = TissueFolder)
        {
            string path = $"{folder}/{file}.png";
            if (tissueCache.TryGetValue(path, out Sprite cached) && cached != null) return cached;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            FilterMode filter = pixelArt ? FilterMode.Point : FilterMode.Trilinear;
            bool needs = importer.textureType != TextureImporterType.Sprite
                         || importer.filterMode != filter
                         || Mathf.Abs(importer.spritePixelsPerUnit - TissuePixelsPerUnit) > 0.01f
                         || settings.spriteMeshType != SpriteMeshType.FullRect
                         || settings.spriteAlignment != (int)SpriteAlignment.Custom
                         || (settings.spritePivot - pivot).sqrMagnitude > 1e-4f
                         || importer.spriteBorder != border
                         || importer.mipmapEnabled == pixelArt;
            if (needs)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = TissuePixelsPerUnit;
                importer.filterMode = filter;
                importer.mipmapEnabled = !pixelArt;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.spriteBorder = border;
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            tissueCache[path] = sprite;
            return sprite;
        }

        /// <summary>Prepara el arte de tejido del nivel (si tiene). Lo llama BuildLevelBase.</summary>
        private void LoadLevelTissue(string name)
        {
            tissueCache.Clear();
            tissueFloor = tissueFill = tissuePlatform = null;
            var top = new Vector2(0.5f, 1f);
            if (!string.IsNullOrEmpty(name))
            {
                tissueFloor = LoadTissue($"Tejido_{name}_Piso", top, Vector4.zero);
                tissueFill = LoadTissue($"Tejido_{name}_Relleno", top, Vector4.zero);
                tissuePlatform = LoadTissue($"Tejido_{name}_Plataforma", top, new Vector4(96f, 0f, 96f, 0f));
                if (tissueFloor == null || tissueFill == null) tissueFloor = tissueFill = null;
            }
            softShadow = LoadTissue("Sombra_Suave", new Vector2(0.5f, 0.5f), Vector4.zero, false);
            verticalShadow = LoadTissue("Sombra_Vertical", new Vector2(0.5f, 0f), Vector4.zero, false);
        }

        /// <summary>Sprite que se REPITE (no se estira) para cubrir 'size'. El pivote del sprite decide dónde queda.</summary>
        private static SpriteRenderer TiledChild(Transform parent, string name, Sprite sprite, Vector3 localPosition, Vector2 size, int order, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = size;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        private static readonly Color ShadowColor = new Color(0.06f, 0f, 0.03f, 1f);

        private const float BasinDepth = 1.2f;
        /// <summary>Huecos y lagos hundidos del nivel actual (para no poner moco encima de ellos).</summary>
        private List<Vector2> currentCuts = new List<Vector2>();

        private const string BackdropFolder = "Assets/_Project/Art/Fondos";

        /// <summary>
        /// Los fondos son pinturas lisas: filtro Bilinear, sin compresión y con píxeles por unidad tal que
        /// la imagen mida 1.2 veces el alto de la pantalla (10.8 unidades). LevelBackdrop igual lo reescala si hace falta.
        /// </summary>
        /// <summary>Partículas de adorno y "latido" del fondo según el órgano (AmbientLife).</summary>
        private static void AddAmbientLife(GameObject back, string backdropName)
        {
            AmbientLife.Theme theme;
            int count = 30;
            switch (backdropName)
            {
                case "Fondo_Nariz": theme = AmbientLife.Theme.Air; count = 40; break;
                case "Fondo_Traquea": theme = AmbientLife.Theme.Trachea; count = 40; break;
                case "Fondo_Pulmones": theme = AmbientLife.Theme.Lungs; count = 36; break;
                case "Fondo_Estomago": theme = AmbientLife.Theme.Acid; break;
                case "Fondo_Delgado": theme = AmbientLife.Theme.Gut; break;
                case "Fondo_Grueso": theme = AmbientLife.Theme.Colon; count = 24; break;
                case "Fondo_Boca": theme = AmbientLife.Theme.Mouth; break;
                case "Fondo_Medula": theme = AmbientLife.Theme.Spine; count = 30; break;
                case "Fondo_Cerebro": theme = AmbientLife.Theme.Nerve; count = 34; break;
                case "Fondo_Hipocampo": theme = AmbientLife.Theme.Memory; break;
                case "Fondo_Amigdalas": theme = AmbientLife.Theme.Throat; break;
                case "Fondo_Ojo": theme = AmbientLife.Theme.Eye; count = 24; break;
                case TumorBackdrop: theme = AmbientLife.Theme.Tumor; count = 28; break;
                default: return;
            }
            back.AddComponent<AmbientLife>().Configure(theme, count);
        }

        /// <summary>
        /// Ojo: si existe 'Fondo_Ojo_Iris.png' (el iris recortado del fondo), lo pone encima en su lugar y le agrega
        /// EyeBackdrop (el iris te sigue con la mirada y el ojo parpadea).
        /// </summary>
        private static void AddEyeIris(GameObject back, string backdropName, Sprite backdrop)
        {
            if (backdropName != "Fondo_Ojo") return;
            string path = $"{BackdropFolder}/Fondo_Ojo_Iris.png";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null) return;
            float ppu = backdrop.rect.height / (10.8f * 1.2f);
            Sprite irisSprite = PrefabSetup.ArtSprite(path, ppu, new Vector2(0.5f, 0.5f));
            var iris = new GameObject("Iris");
            iris.transform.SetParent(back.transform, false);
            // El iris estaba centrado en (906, 201) del dibujo de 1774 x 887.
            Vector2 px = new Vector2(906f, 201f);
            iris.transform.localPosition = new Vector3((px.x - backdrop.rect.width * 0.5f) / ppu, (backdrop.rect.height * 0.5f - px.y) / ppu, 0f);
            var r = iris.AddComponent<SpriteRenderer>();
            r.sprite = irisSprite;
            r.sortingOrder = -299;
            back.AddComponent<EyeBackdrop>().Configure(iris.transform);
        }

        private static Sprite LoadBackdrop(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string path = $"{BackdropFolder}/{name}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;

            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            float ppu = height / (10.8f * 1.2f);
            if (importer.textureType != TextureImporterType.Sprite
                || importer.filterMode != FilterMode.Bilinear
                || Mathf.Abs(importer.spritePixelsPerUnit - ppu) > 0.01f
                || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;
                importer.filterMode = FilterMode.Bilinear; // pintura lisa (no pixel art)
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 4096;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private const float FloorY = 0f;   // la parte de arriba del piso
        private LevelStyle currentStyle;
        private Transform environment;

        /// <summary>
        /// Nivel base en vista lateral: pared de fondo, piso sólido (capa Ground) con huecos opcionales,
        /// jugador, HUD y LevelManager. 'pits' = huecos en el piso (x = inicio, y = ancho): caer cuesta vida.
        /// </summary>
        private LevelManager BuildLevelBase(float length, LevelStyle style, string intro, params Vector2[] pits)
        {
            Camera levelCamera = CreateCamera(style.background, true);
            currentStyle = style;
            mouthCeiling = 0f;   // solo la Boca tiene techo de encía

            float startX = -10f;
            float endX = startX + length;

            environment = new GameObject("Environment").transform;
            currentLakes.Clear();
            new GameObject("PremiosSecretos").AddComponent<SecretRewards>();   // linfocito aliado y escáner (si ya los ganaste)
            new GameObject("NodoComentarios").AddComponent<NodoQuips>();       // NODO opina de cada jefe y de tu vida baja
            LoadLevelTissue(style.tissue);
            Sprite backdrop = LoadBackdrop(style.backdrop);
            if (backdrop != null)
            {
                var back = new GameObject("Fondo");
                back.transform.SetParent(environment, false);
                var renderer = back.AddComponent<SpriteRenderer>();
                renderer.sprite = backdrop;
                renderer.sortingOrder = -300;
                back.AddComponent<LevelBackdrop>().Configure(startX, endX);
                AddEyeIris(back, style.backdrop, backdrop);
                AddAmbientLife(back, style.backdrop);
                style.decor = Decor.None; // la imagen ya trae su decorado
            }
            else if (!style.flight)
            {
                SetupUtils.SpriteChild(environment, "BackWall", PlaceholderArt.Square, style.wall,
                    new Vector3(startX + length * 0.5f, FloorY, 0f), new Vector2(length + 30f, 10f), -200);
            }

            // Piso por tramos (los huecos y los lagos hundidos quedan entre tramos).
            var sorted = new List<Vector2>(pits ?? new Vector2[0]);
            sorted.Sort((a, b) => a.x.CompareTo(b.x));
            var cuts = new List<Vector2>(sorted);
            if (style.basins != null) cuts.AddRange(style.basins);
            if (style.tidePool.y > 0f) cuts.Add(new Vector2(style.tidePool.x, style.tidePool.y));
            cuts.Sort((a, b) => a.x.CompareTo(b.x));
            currentCuts = cuts;
            float segmentStart = startX - 15f;
            int index = 0;
            foreach (Vector2 cut in cuts)
            {
                if (!style.flight) FloorSegment($"Floor_{index++}", segmentStart, cut.x);
                segmentStart = Mathf.Max(segmentStart, cut.x + cut.y);
            }
            if (!style.flight) FloorSegment($"Floor_{index}", segmentStart, endX + 15f);

            // Sombra de contacto: el fondo se oscurece justo arriba del piso (el piso deja de verse "pegado").
            if (!style.flight && tissueFloor != null && verticalShadow != null)
            {
                Vector2 aoSize = verticalShadow.bounds.size;
                var aoColor = new Color(ShadowColor.r, ShadowColor.g, ShadowColor.b, 0.6f);
                SetupUtils.SpriteChild(environment, "SombraPiso", verticalShadow, aoColor,
                    new Vector3(startX + length * 0.5f, FloorY - 0.05f, 0f), new Vector2((length + 30f) / aoSize.x, 1.7f / aoSize.y), -160); // opaca abajo
            }

            // Líquido animado en huecos: si hay lagos o si el nivel usa el arte de tejido nuevo.
            bool animatedAcid = (style.basins != null && style.basins.Length > 0) || tissueFloor != null;
            if (style.basins != null)
            {
                foreach (Vector2 basin in style.basins) Basin(basin.x, basin.y);
            }
            if (style.tidePool.y > 0f)
            {
                Vector4 t = style.tidePool;
                BasinFloor(t.x, t.y, t.z);
                AcidLake tide = Lake(t.x, t.x + t.y, t.z - 0.15f, FloorY - t.z);
                tide.name = "MareaAcido";
                tide.Configure(t.y, t.z - 0.15f, true, t.z + t.w);
                currentLakes.Add(tide);
            }

            if (style.pitLiquid.a > 0f)
            {
                foreach (Vector2 pit in sorted)
                {
                    if (animatedAcid) PitAcid(pit.x, pit.y);
                    else PitLiquid(pit.x, pit.y);
                }
            }

            var random = new System.Random(length.GetHashCode());
            switch (style.decor)
            {
                case Decor.Rings: // anillos de cartílago de la tráquea
                    for (float x = startX - 5f; x < endX + 10f; x += 3.2f)
                    {
                        SetupUtils.SpriteChild(environment, "Ring", PlaceholderArt.Square, style.blob,
                            new Vector3(x, FloorY, 0f), new Vector2(0.9f, 10f), -150);
                        SetupUtils.SpriteChild(environment, "RingEdge", PlaceholderArt.Square, new Color(style.glow.r, style.glow.g, style.glow.b, 0.25f),
                            new Vector3(x + 0.45f, FloorY, 0f), new Vector2(0.12f, 10f), -149);
                    }
                    break;

                case Decor.Alveoli: // racimos de alvéolos: burbujas translúcidas
                    for (float x = startX - 5f; x < endX + 10f; x += 5f + (float)random.NextDouble() * 4f)
                    {
                        float cy = FloorY + 3f + (float)random.NextDouble() * 4.5f;
                        int count = 4 + random.Next(4);
                        for (int i = 0; i < count; i++)
                        {
                            float size = 0.8f + (float)random.NextDouble() * 1f;
                            Vector3 p = new Vector3(x + (float)(random.NextDouble() - 0.5) * 2.2f, cy + (float)(random.NextDouble() - 0.5) * 2.2f, 0f);
                            SetupUtils.SpriteChild(environment, "Alveolo", PlaceholderArt.Circle, style.blob, p, new Vector2(size, size), -150);
                            SetupUtils.SpriteChild(environment, "Brillo", PlaceholderArt.Circle, new Color(1f, 1f, 1f, 0.25f),
                                p + new Vector3(-size * 0.2f, size * 0.2f, 0f), new Vector2(size * 0.3f, size * 0.3f), -149);
                        }
                    }
                    break;

                case Decor.Veins: // estómago: venas cian ramificadas y bultos de tejido
                    for (float x = startX - 5f; x < endX + 10f; x += 6f + (float)random.NextDouble() * 4f)
                    {
                        float y = FloorY + 1f;
                        float angle = 90f + (float)(random.NextDouble() - 0.5) * 30f;
                        for (int i = 0; i < 5; i++)
                        {
                            float len = 1.6f + (float)random.NextDouble() * 1.2f;
                            float rad = angle * Mathf.Deg2Rad;
                            Vector3 mid = new Vector3(x + Mathf.Cos(rad) * len * 0.5f, y + Mathf.Sin(rad) * len * 0.5f, 0f);
                            SetupUtils.SpriteChild(environment, "Vena", PlaceholderArt.Capsule, style.detail, mid, new Vector2(len, 0.16f), -148)
                                .transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                            // Ramita
                            if (i % 2 == 1)
                                SetupUtils.SpriteChild(environment, "Ramita", PlaceholderArt.Capsule, style.detail,
                                    mid + new Vector3(0.4f, 0.2f, 0f), new Vector2(len * 0.6f, 0.1f), -148)
                                    .transform.localRotation = Quaternion.Euler(0f, 0f, angle - 45f);
                            x += Mathf.Cos(rad) * len;
                            y += Mathf.Sin(rad) * len;
                            angle += (float)(random.NextDouble() - 0.5) * 50f;
                        }
                    }
                    for (float x = startX - 5f; x < endX + 10f; x += 7f + (float)random.NextDouble() * 5f)
                    {
                        float size = 1.5f + (float)random.NextDouble() * 2f;
                        Vector3 p = new Vector3(x, FloorY + 4f + (float)random.NextDouble() * 4f, 0f);
                        SetupUtils.SpriteChild(environment, "Bulto", PlaceholderArt.Circle, style.blob, p, new Vector2(size, size * 1.3f), -150);
                        SetupUtils.SpriteChild(environment, "Brillo", PlaceholderArt.Circle, new Color(1f, 1f, 1f, 0.12f),
                            p + new Vector3(-size * 0.2f, size * 0.3f, 0f), new Vector2(size * 0.3f, size * 0.4f), -149);
                    }
                    break;

                case Decor.Villi: // intestino delgado: vellosidades (dedos) en el fondo
                    for (float x = startX - 5f; x < endX + 10f; x += 0.9f + (float)random.NextDouble() * 0.6f)
                    {
                        float h = 1.8f + (float)random.NextDouble() * 2.2f;
                        float w = 0.55f + (float)random.NextDouble() * 0.25f;
                        SetupUtils.SpriteChild(environment, "Vellosidad", PlaceholderArt.CircleBottom, style.blob,
                            new Vector3(x, FloorY - 0.3f, 0f), new Vector2(w, h), -150);
                        SetupUtils.SpriteChild(environment, "VenaVellosidad", PlaceholderArt.Square, style.detail,
                            new Vector3(x, FloorY - 0.3f, 0f), new Vector2(0.06f, h * 0.8f), -149);
                    }
                    break;

                case Decor.Folds: // intestino grueso: pliegues (haustras) en arco
                    for (float x = startX - 5f; x < endX + 10f; x += 4.5f)
                    {
                        SetupUtils.SpriteChild(environment, "Pliegue", PlaceholderArt.Circle, style.blob,
                            new Vector3(x, FloorY + 4.5f, 0f), new Vector2(4.2f, 9f), -151);
                        SetupUtils.SpriteChild(environment, "PliegueSombra", PlaceholderArt.Circle, Color.Lerp(style.wall, Color.black, 0.25f),
                            new Vector3(x + 0.35f, FloorY + 4.5f, 0f), new Vector2(3.5f, 8.2f), -150);
                        SetupUtils.SpriteChild(environment, "VenaPliegue", PlaceholderArt.Capsule, style.detail,
                            new Vector3(x - 1.6f, FloorY + 4.5f, 0f), new Vector2(5f, 0.12f), -149)
                            .transform.localRotation = Quaternion.Euler(0f, 0f, 80f);
                    }
                    break;

                case Decor.Neurons: // cerebro: lóbulos de fondo, red de neuronas (sanas azules, infectadas rojas) y chispas
                    {
                        Color[] lobes = { new Color(0.2f, 0.25f, 0.75f, 0.5f), new Color(0.6f, 0.18f, 0.5f, 0.5f), new Color(0.15f, 0.6f, 0.7f, 0.45f) };
                        for (float x = startX - 5f; x < endX + 10f; x += 7f + (float)random.NextDouble() * 4f)
                        {
                            Color lobe = lobes[random.Next(lobes.Length)];
                            for (int i = 0; i < 4; i++)
                            {
                                float size = 2.5f + (float)random.NextDouble() * 2f;
                                SetupUtils.SpriteChild(environment, "Lobulo", PlaceholderArt.Circle, lobe,
                                    new Vector3(x + (i - 1.5f) * 1.6f, FloorY + 6.5f + (float)(random.NextDouble() - 0.5) * 2f, 0f),
                                    new Vector2(size, size * 0.8f), -152);
                            }
                        }
                        for (float x = startX - 5f; x < endX + 10f; x += 3.5f + (float)random.NextDouble() * 3f)
                        {
                            bool infected = random.NextDouble() < 0.25;
                            Color c = infected ? new Color(1f, 0.25f, 0.3f, 0.7f) : style.detail;
                            Vector3 p = new Vector3(x, FloorY + 2.5f + (float)random.NextDouble() * 5f, 0f);
                            SetupUtils.SpriteChild(environment, "NeuronaFondo", PlaceholderArt.Circle, new Color(c.r, c.g, c.b, 0.2f), p, new Vector2(1.6f, 1.6f), -149);
                            SetupUtils.SpriteChild(environment, "NeuronaFondoSoma", PlaceholderArt.Circle, c, p, new Vector2(0.45f, 0.45f), -148);
                            for (int i = 0; i < 5; i++)
                            {
                                float a = (float)random.NextDouble() * 360f;
                                float len = 1f + (float)random.NextDouble() * 1.8f;
                                float rad = a * Mathf.Deg2Rad;
                                SetupUtils.SpriteChild(environment, "Dendrita", PlaceholderArt.Capsule, new Color(c.r, c.g, c.b, 0.55f),
                                    p + new Vector3(Mathf.Cos(rad) * len * 0.5f, Mathf.Sin(rad) * len * 0.5f, 0f), new Vector2(len, 0.07f), -149)
                                    .transform.localRotation = Quaternion.Euler(0f, 0f, a);
                            }
                        }
                        for (float x = startX - 5f; x < endX + 10f; x += 0.8f + (float)random.NextDouble() * 1.5f)
                            SetupUtils.SpriteChild(environment, "Sinapsis", PlaceholderArt.Circle, new Color(1f, 0.85f, 0.4f, 0.8f),
                                new Vector3(x, FloorY + 1f + (float)random.NextDouble() * 8f, 0f), new Vector2(0.1f, 0.1f), -147);
                        // Rayos de fondo (estáticos) para la tormenta eléctrica.
                        for (float x = startX + 10f; x < endX; x += 25f + (float)random.NextDouble() * 10f)
                        {
                            float y = FloorY + 10f;
                            float bx = x;
                            for (int i = 0; i < 6; i++)
                            {
                                float nx = bx + (float)(random.NextDouble() - 0.5) * 1.6f;
                                float ny = y - 1.3f;
                                Vector3 mid = new Vector3((bx + nx) * 0.5f, (y + ny) * 0.5f, 0f);
                                float ang = Mathf.Atan2(ny - y, nx - bx) * Mathf.Rad2Deg;
                                SetupUtils.SpriteChild(environment, "RayoFondo", PlaceholderArt.Capsule, new Color(0.85f, 0.6f, 1f, 0.35f),
                                    mid, new Vector2(1.45f, 0.12f), -151).transform.localRotation = Quaternion.Euler(0f, 0f, ang);
                                bx = nx; y = ny;
                            }
                        }
                    }
                    break;

                case Decor.None: // fondo de imagen: sin adornos
                    break;

                default:
                    for (float x = startX - 5f; x < endX + 10f; x += 4f + (float)random.NextDouble() * 3f)
                    {
                        float size = 1f + (float)random.NextDouble() * 2.5f;
                        float y = FloorY + 2.5f + (float)random.NextDouble() * 5f;
                        SetupUtils.SpriteChild(environment, "Blob", PlaceholderArt.Circle, style.blob,
                            new Vector3(x, y, 0f), new Vector2(size, size * (0.7f + (float)random.NextDouble() * 0.6f)), -150);
                    }
                    break;
            }

            // Con fondo de imagen no van las gotas del techo ni la bruma: el dibujo ya trae su ambiente.
            if (style.drip.a > 0f && backdrop == null)
            {
                // Gotas que escurren de la orilla del piso hacia los huecos y del borde de la pared.
                for (float x = startX - 5f; x < endX + 10f; x += 1.5f + (float)random.NextDouble() * 2f)
                {
                    float len = 0.3f + (float)random.NextDouble() * 0.6f;
                    SetupUtils.SpriteChild(environment, "Gota", PlaceholderArt.Capsule, style.drip,
                        new Vector3(x, FloorY + 9.6f - len * 0.5f, 0f), new Vector2(len, 0.16f), -147).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
            }

            if (style.glow.a > 0f)
            {
                // Bruma de color abajo y luz al final del nivel (como el arte de referencia).
                for (float x = startX - 5f; x < endX + 10f && backdrop == null; x += 6f)
                    SetupUtils.SpriteChild(environment, "Bruma", PlaceholderArt.Circle, new Color(style.glow.r, style.glow.g, style.glow.b, 0.08f),
                        new Vector3(x, FloorY + 1.2f, 0f), new Vector2(9f, 3.5f), -145);
                SetupUtils.SpriteChild(environment, "LuzSalida", PlaceholderArt.Circle, new Color(style.glow.r, style.glow.g, style.glow.b, 0.35f),
                    new Vector3(endX + 2f, FloorY + 3.5f, 0f), new Vector2(3.5f, 7f), -140);
                SetupUtils.SpriteChild(environment, "LuzSalidaCentro", PlaceholderArt.Circle, new Color(0.9f, 1f, 1f, 0.6f),
                    new Vector3(endX + 2f, FloorY + 3.5f, 0f), new Vector2(1.6f, 5f), -139);
            }

            if (style.cilia && tissueFloor == null) // con fondo pintado los cilios ya vienen dibujados
            {
                // Cilios a lo largo del piso.
                for (float x = startX - 10f; x < endX + 12f; x += 0.45f)
                {
                    float h = 0.25f + (float)random.NextDouble() * 0.25f;
                    SetupUtils.SpriteChild(environment, "Cilio", PlaceholderArt.Square, new Color(style.glow.r, style.glow.g, style.glow.b, 0.55f),
                        new Vector3(x, FloorY - 0.05f, 0f), new Vector2(0.08f, h), -95).transform.localRotation =
                        Quaternion.Euler(0f, 0f, (float)(random.NextDouble() - 0.5) * 30f);
                }
            }

            Vector2 spawn = new Vector2(startX + 3f, FloorY + 0.05f);
            currentSpawn = spawn;
            currentExitX = endX - 4f;
            signFont = AssetDatabase.LoadAssetAtPath<Font>($"{UIArtFolder}/Fuentes/TitanOne-Regular.ttf");

            var managerGo = new GameObject("LevelManager");
            var manager = managerGo.AddComponent<LevelManager>();
            // yMin = altura de caída al vacío.
            Rect levelBounds = style.flight ? new Rect(startX, FloorY - 30f, length, 70f) : new Rect(startX, FloorY - 6f, length, 20f);
            SetupUtils.SetRect(manager, "levelBounds", levelBounds);
            SetupUtils.SetRef(manager, "stats", data.RunStats);   // puntaje y vidas (asset)

            // Pulido: post-procesado del sistema, cámara Cinemachine (a pie) y NavMesh del aire para los voladores.
            FeedbackSetup.AddLevelVolume(levelCamera, SystemOfScene());
            if (!style.flight)
            {
                CinemachineSetup.Add(levelCamera, levelBounds);
                new GameObject("Navegación (NavMesh)").AddComponent<LevelNavMesh>();
            }
            SetupUtils.SetVector2(manager, "spawnPoint", spawn);
            SetupUtils.SetFloat(manager, "exitX", endX - 4f);
            SetupUtils.SetRef(manager, "playerPrefab", prefabs.Player);
            SetupUtils.SetString(manager, "introMessage", intro);

            // El jugador se coloca en la escena para poder verlo y probar; el LevelManager lo usa.
            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.Player.gameObject);
            player.transform.position = new Vector3(spawn.x, spawn.y, 0f);

            foreach (string ally in new[] { "LinfocitoB", "LinfocitoB_Infectado" })   // dibujos de los linfocitos (Resources), si existen
                PrefabSetup.ArtSprite($"Assets/_Project/Art/Aliados/Resources/Aliados/{ally}.png", 100f, new Vector2(0.5f, 0.5f));
            foreach (string face in new[] { "Normal", "Alerta", "Feliz" })   // caras de NODO como Sprite (Resources)
                PrefabSetup.ArtSprite($"{UIArtFolder}/Resources/Nodo/Nodo_{face}.png", 100f, new Vector2(0.5f, 0.5f));
            // Retratos de los cuadros de diálogo (los que existan), como Sprite.
            const string portraits = "Assets/_Project/Art/Retratos/Resources/Retratos";
            if (System.IO.Directory.Exists(portraits))
                foreach (string png in System.IO.Directory.GetFiles(portraits, "*.png"))
                    PrefabSetup.ArtSprite(png.Replace('\\', '/'), 100f, new Vector2(0.5f, 0.5f));
            var hud = new GameObject("HUD", typeof(HUD)).GetComponent<HUD>();
            SetupUtils.SetRef(hud, "titleFont", signFont);                        // letra del globo de NODO y de los letreros
            SetupUtils.SetString(hud, "theme", signTheme.system ?? (IsCirculatory ? "Circulatorio" : "Digestivo"));  // color del globo de NODO
            new GameObject("PauseMenu", typeof(PauseMenu));
            new GameObject("Bestiario", typeof(BestiaryTracker));   // desbloquea fichas al ver / derrotar patógenos

            return manager;
        }

        private void FloorSegment(string name, float fromX, float toX)
        {
            float width = toX - fromX;
            if (width <= 0.01f) return;
            const float depth = 4f;

            var go = new GameObject(name);
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(fromX + width * 0.5f, FloorY, 0f);
            go.layer = PhysicsLayers.Ground;

            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, depth);
            box.offset = new Vector2(0f, -depth * 0.5f);

            if (tissueFloor != null)
            {
                TissueGround(go.transform, width, depth, Color.white);
                return;
            }
            SetupUtils.SpriteChild(go.transform, "Fill", PlaceholderArt.Square, currentStyle.floor,
                new Vector3(0f, -depth, 0f), new Vector2(width, depth), -100);
            SetupUtils.SpriteChild(go.transform, "Edge", PlaceholderArt.Square, currentStyle.floorEdge,
                new Vector3(0f, -0.2f, 0f), new Vector2(width, 0.2f), -99);
        }

        /// <summary>Piso de tejido: franja de arriba (pliegue con poros) + relleno, y paredes oscuras en las orillas.</summary>
        private void TissueGround(Transform parent, float width, float depth, Color tint, bool edgeShadows = true)
        {
            float strip = tissueFloor.bounds.size.y;
            TiledChild(parent, "Tejido", tissueFloor, Vector3.zero, new Vector2(width, strip), -99, tint);
            TiledChild(parent, "Relleno", tissueFill, new Vector3(0f, -strip + 0.01f, 0f), new Vector2(width, depth + 2f - strip), -100, tint);
            // Orillas (paredes de los huecos y lagos): sombra hacia adentro para que se vea el grosor.
            // (empieza abajo del borde de arriba, para no oscurecer donde se pisa)
            if (edgeShadows && softShadow != null)
            {
                Vector2 edgeSize = softShadow.bounds.size;
                var edgeColor = new Color(ShadowColor.r, ShadowColor.g, ShadowColor.b, 0.55f);
                for (int side = -1; side <= 1; side += 2)
                    SetupUtils.SpriteChild(parent, "SombraOrilla", softShadow, edgeColor,
                        new Vector3(side * width * 0.5f, -0.45f - depth * 0.5f, 0f), new Vector2(0.7f / edgeSize.x, depth / edgeSize.y), -98);
            }
        }

        /// <summary>Plataforma de un solo sentido: se atraviesa saltando desde abajo y se pisa desde arriba.</summary>
        private void Platform(float centerX, float topY, float width)
        {
            const float thickness = 0.35f;
            var go = new GameObject("Platform");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(centerX, topY, 0f);
            go.layer = PhysicsLayers.Ground;

            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, thickness);
            box.offset = new Vector2(0f, -thickness * 0.5f);
            box.usedByEffector = true;
            var effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;

            bool tissue = tissuePlatform != null;
            if (tissue)
            {
                // Trozo de pliegue de tejido (las puntas no se repiten) y su sombra sobre el fondo.
                float tissueHeight = tissuePlatform.bounds.size.y;
                TiledChild(go.transform, "Tejido", tissuePlatform, Vector3.zero, new Vector2(width + 0.3f, tissueHeight), -90, Color.white);
                if (softShadow != null)
                {
                    Vector2 shadowSize = softShadow.bounds.size;
                    SetupUtils.SpriteChild(go.transform, "Sombra", softShadow, new Color(ShadowColor.r, ShadowColor.g, ShadowColor.b, 0.5f),
                        new Vector3(0.15f, -tissueHeight * 0.75f, 0f), new Vector2((width * 1.25f) / shadowSize.x, 1.2f / shadowSize.y), -160);
                }
            }
            else
            {
                SetupUtils.SpriteChild(go.transform, "Sprite", PlaceholderArt.Square, Color.Lerp(currentStyle.floor, Color.black, 0.1f),
                    new Vector3(0f, -thickness, 0f), new Vector2(width, thickness), -90);
                SetupUtils.SpriteChild(go.transform, "Edge", PlaceholderArt.Square, currentStyle.floorEdge,
                    new Vector3(0f, -0.12f, 0f), new Vector2(width, 0.12f), -89);
            }

            if (currentStyle.platformStems && !tissue) // con tejido nuevo la plataforma flota (sin tallo de relleno)
            {
                // Tejido nervioso tipo hongo: borde redondeado y tallo hasta el piso.
                float stemHeight = topY - FloorY + 3f;
                Color stem = Color.Lerp(currentStyle.floor, currentStyle.wall, 0.4f);
                SetupUtils.SpriteChild(go.transform, "Tallo", PlaceholderArt.Square, stem,
                    new Vector3(0f, -stemHeight, 0f), new Vector2(Mathf.Min(0.8f, width * 0.35f), stemHeight - thickness), -92);
                SetupUtils.SpriteChild(go.transform, "TalloBorde", PlaceholderArt.Square, new Color(currentStyle.floorEdge.r, currentStyle.floorEdge.g, currentStyle.floorEdge.b, 0.35f),
                    new Vector3(Mathf.Min(0.8f, width * 0.35f) * 0.4f, -stemHeight, 0f), new Vector2(0.06f, stemHeight - thickness), -91);
                SetupUtils.SpriteChild(go.transform, "Tapa", PlaceholderArt.Circle, Color.Lerp(currentStyle.floor, Color.white, 0.08f),
                    new Vector3(0f, -0.2f, 0f), new Vector2(width + 0.3f, 0.55f), -91);
            }

            if (currentStyle.drip.a > 0f && !tissue) // el tejido ya trae sus gotas de moco dibujadas
            {
                // Plataforma de carne tipo hongo: borde redondeado y gotas colgando.
                if (!tissue)
                    SetupUtils.SpriteChild(go.transform, "Tapa", PlaceholderArt.Circle, Color.Lerp(currentStyle.floor, Color.white, 0.12f),
                        new Vector3(0f, -0.18f, 0f), new Vector2(width + 0.4f, 0.5f), -91);
                // Con tejido: menos gotas y desde más abajo (el tejido cuelga más que el bloque).
                float dripTop = tissue ? 0.42f : thickness;
                int drips = Mathf.Max(tissue ? 1 : 2, Mathf.RoundToInt(width / (tissue ? 1.4f : 0.8f)));
                for (int i = 0; i < drips; i++)
                {
                    float x = -width * 0.5f + (i + 0.5f) * width / drips + ((i * 37) % 10 - 5) * 0.02f;
                    float len = 0.25f + (i % 3) * 0.18f;
                    SetupUtils.SpriteChild(go.transform, "Gota" + i, PlaceholderArt.Capsule, currentStyle.drip,
                        new Vector3(x, -dripTop - len * 0.5f + 0.05f, 0f), new Vector2(len, 0.14f), -88)
                        .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
            }
        }

        /// <summary>Líquido en el fondo de un hueco (solo se ve; caer sigue costando vida).</summary>
        private void PitLiquid(float fromX, float width)
        {
            Color c = currentStyle.pitLiquid;
            SetupUtils.SpriteChild(environment, "Liquido", PlaceholderArt.Square, new Color(c.r * 0.6f, c.g * 0.6f, c.b * 0.6f, 0.95f),
                new Vector3(fromX + width * 0.5f, FloorY - 4f, 0f), new Vector2(width, 3.1f), -98);
            SetupUtils.SpriteChild(environment, "LiquidoSuperficie", PlaceholderArt.Square, c,
                new Vector3(fromX + width * 0.5f, FloorY - 1.05f, 0f), new Vector2(width, 0.18f), -97);
            SetupUtils.SpriteChild(environment, "LiquidoBrillo", PlaceholderArt.Circle, new Color(c.r, c.g, c.b, 0.25f),
                new Vector3(fromX + width * 0.5f, FloorY - 0.9f, 0f), new Vector2(width * 1.2f, 1.2f), -96);
            for (int i = 0; i < 3; i++)
                SetupUtils.SpriteChild(environment, "Burbuja", PlaceholderArt.Circle, new Color(1f, 1f, 1f, 0.35f),
                    new Vector3(fromX + width * (0.25f + i * 0.25f), FloorY - 0.7f + (i % 2) * 0.35f, 0f), new Vector2(0.22f, 0.22f), -95);
        }

        private ArenaZone Arena(string name, float triggerX, float width, string startMessage, params Wave[] waves)
        {
            var arena = new GameObject(name).AddComponent<ArenaZone>();
            arena.transform.position = new Vector3(triggerX, FloorY, 0f);
            arena.floorY = FloorY;
            arena.triggerX = triggerX;
            arena.leftBound = triggerX - 3f;
            arena.rightBound = triggerX - 3f + width;
            arena.waves = new List<Wave>(waves);
            arena.effectivenessTable = data.Table;
            arena.startMessage = startMessage;
            BossSignIfNeeded(triggerX, waves);
            return arena;
        }

        private static Wave W(float delay, params SpawnEntry[] entries)
        {
            return new Wave { delayBefore = delay, entries = new List<SpawnEntry>(entries) };
        }

        private static SpawnEntry E(EnemyHealth prefab, EnemyData enemyData, int count, SpawnSide side = SpawnSide.Right)
        {
            return new SpawnEntry { prefab = prefab, data = enemyData, count = count, side = side };
        }

        private void Acid(float x)
        {
            var acid = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.Acid.gameObject);
            acid.transform.position = new Vector3(x, FloorY, 0f);
        }

        // ---------- Niveles del Sistema Digestivo ----------

        /// <summary>
        /// Bloqueo tratable de los bronquiolos (GDD 5.12): mucosidad (Mucolítico) o inflamación (Antiinflamatorio).
        /// Es una pared más alta que cualquier salto: hay que disolverla para seguir.
        /// </summary>
        private void Block(float x, bool mucus)
        {
            EnemyHealth prefab = mucus ? prefabs.Mucosidad : prefabs.Inflamacion;
            var block = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject);
            block.transform.position = new Vector3(x, FloorY, 0f);
        }

        /// <summary>Arena que termina en un bloqueo: los enemigos de la derecha aparecen antes de la pared.</summary>
        private ArenaZone BlockedArena(string name, float triggerX, float width, string startMessage, bool mucus, params Wave[] waves)
        {
            ArenaZone arena = Arena(name, triggerX, width, startMessage, waves);
            arena.rightSpawnInset = 2.2f;
            Block(arena.rightBound - 1.2f, mucus);
            return arena;
        }

        /// <summary>Lago hundido: piso más bajo (sólido) con ácido hasta casi el borde.</summary>
        private const string FoodFolder = "Assets/_Project/Art/Comida";
        /// <summary>Lagos de ácido del nivel actual (para poner comida flotando en ellos).</summary>
        private readonly List<AcidLake> currentLakes = new List<AcidLake>();

        private AcidLake LakeAt(float x)
        {
            foreach (AcidLake lake in currentLakes)
            {
                if (lake == null) continue;
                if (Mathf.Abs(x - lake.transform.position.x) <= lake.Width * 0.5f) return lake;
            }
            return null;
        }

        /// <summary>
        /// Comida a medio digerir que flota en el ácido (Art/Comida/Comida_&lt;nombre&gt;.png) y sirve de plataforma.
        /// 'topFraction' = a qué altura del dibujo está la parte que se pisa (0..1 desde abajo).
        /// Descansa en el piso o el fondo del lago donde está, y sube si sube el ácido (marea).
        /// </summary>
        private void Food(string name, float x, float topFraction,
            FloatingFood.FoodKind kind = FloatingFood.FoodKind.Normal, bool anisakis = false)
        {
            Sprite sprite = LoadTissue($"Comida_{name}", new Vector2(0.5f, 0f), Vector4.zero, false, FoodFolder);
            if (sprite == null) return;
            AcidLake lake = LakeAt(x);
            float restY = lake != null ? lake.transform.position.y : FloorY;
            Vector2 size = sprite.bounds.size;

            var root = new GameObject($"Comida_{name}");
            root.transform.SetParent(environment, false);
            root.transform.position = new Vector3(x, restY, 0f);

            var art = new GameObject("Dibujo");
            art.transform.SetParent(root.transform, false);
            var sr = art.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = -5; // detrás de los personajes y del ácido (así se ve hundida)
            sr.color = new Color(0.92f, 0.86f, 0.86f, 1f); // un poco apagada: ya va a medio digerir

            const float thickness = 0.3f;
            var floor = new GameObject("Piso");
            floor.transform.SetParent(root.transform, false);
            floor.transform.localPosition = new Vector3(0f, size.y * topFraction, 0f);
            floor.layer = PhysicsLayers.Ground;
            var box = floor.AddComponent<BoxCollider2D>();
            box.size = new Vector2(size.x * 0.8f, thickness);
            box.offset = new Vector2(0f, -thickness * 0.5f);
            box.usedByEffector = true;
            var effector = floor.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;

            root.AddComponent<FloatingFood>().Configure(lake, restY, size.y, size.y * topFraction, size.x * 0.8f, art.transform, kind);
            if (anisakis) root.AddComponent<AnisakisNest>().Configure(prefabs.Anisakis, data.Anisakis, art.transform);
        }

        // ---------- Elementos del Estómago (rediseño) ----------

        /// <summary>Chorro de ácido. 'groundY' = donde nace (piso o fondo del lago). 'offset' desfasa chorros vecinos.</summary>
        private AcidGeyser Geyser(float x, float groundY, float height = 4.5f, float interval = 3.5f, float offset = 0f)
        {
            var go = new GameObject("ChorroAcido");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(x, groundY, 0f);
            var geyser = go.AddComponent<AcidGeyser>();
            geyser.Configure(height, interval, offset);
            return geyser;
        }

        // ---------- Elementos del Intestino delgado (rediseño) ----------

        private const string SmallIntestineArt = "Assets/_Project/Art/Delgado";

        /// <summary>Chorro de bilis (sale por la ampolla de Vater): el mismo chorro del estómago, pero amarillo.</summary>
        private AcidGeyser BileGeyser(float x, float groundY, float height = 4.5f, float interval = 3.2f, float offset = 0f)
        {
            AcidGeyser g = Geyser(x, groundY, height, interval, offset);
            g.gameObject.name = "ChorroBilis";
            g.SetColors(new Color(0.92f, 0.8f, 0.2f, 0.92f), new Color(0.3f, 0.22f, 0.04f, 1f), new Color(1f, 0.96f, 0.62f, 1f));
            return g;
        }

        /// <summary>Gota de grasa flotando (plataforma). 'topY' = donde se pisa. Si hay un chorro de bilis abajo, la rompe.</summary>
        private void FatDrop(float x, float topY, float width = 1.8f, AcidGeyser geyser = null)
        {
            var go = new GameObject("GotaGrasa");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(x, topY, 0f);
            var drop = go.AddComponent<FatDroplet>();
            drop.Configure(width, geyser);
            // Dibujos (todas las gotas miden 1.8 de ancho); pivote cerca de arriba, donde se pisa.
            drop.SetArt(PrefabSetup.ArtByWidth($"{SmallIntestineArt}/GotaGrasa.png", 1.8f, new Vector2(0.5f, 0.9f)),
                PrefabSetup.ArtByWidth($"{SmallIntestineArt}/GotaGrasa_Rota.png", 1.8f, new Vector2(0.5f, 0.75f)));
        }

        /// <summary>Vellosidad que se mece (plataforma en la punta). 'baseY' = piso o fondo del lago. El rotavirus la aplana.</summary>
        private void Villus(float x, float baseY, float height)
        {
            var go = new GameObject("Vellosidad");
            go.transform.SetParent(environment, false);
            // Un poco hundida en el piso para que se vea plantada (no parada encima).
            go.transform.position = new Vector3(x, baseY - 0.2f, 0f);
            var villus = go.AddComponent<SwayingVillus>();
            villus.Configure(height + 0.2f, x * 0.77f, data.Rotavirus);
            villus.SetArt(PrefabSetup.ArtByWidth($"{SmallIntestineArt}/Vellosidad.png", 2.1f, new Vector2(0.5f, 0f)),
                PrefabSetup.ArtByWidth($"{SmallIntestineArt}/Vellosidad_Danada.png", 2.1f, new Vector2(0.5f, 0f)));
        }

        /// <summary>
        /// Emboscada. Con 'hidden' se ve una Giardia agarrada (en 'y') que se te avienta cuando pasas cerca;
        /// sin él, los enemigos aparecen 'ahead' unidades adelante del jugador (a la altura 'y').
        /// </summary>
        private void Ambush(float x, float y, EnemyHealth prefab, EnemyData enemyData, int count, float range, float ahead,
            Vector2 velocity, bool hidden, string message = null)
        {
            var go = new GameObject("Emboscada_" + (enemyData != null ? enemyData.displayName : "?"));
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(x, y, 0f);
            Transform figure = null;
            if (hidden && enemyData != null)
            {
                GameObject f = SetupUtils.Child(go.transform, "Escondida", Vector3.zero);
                SetupUtils.SpriteChild(f.transform, "Contorno", PlaceholderArt.Circle, new Color(0.3f, 0.22f, 0.05f), Vector3.zero, new Vector2(0.78f, 0.9f), 3);
                SetupUtils.SpriteChild(f.transform, "Cuerpo", PlaceholderArt.Circle, enemyData.tint, Vector3.zero, new Vector2(0.68f, 0.8f), 4);
                SetupUtils.SpriteChild(f.transform, "Ojo", PlaceholderArt.Circle, Color.black, new Vector3(-0.12f, 0.12f, 0f), new Vector2(0.1f, 0.1f), 5);
                SetupUtils.SpriteChild(f.transform, "Ojo", PlaceholderArt.Circle, Color.black, new Vector3(0.12f, 0.12f, 0f), new Vector2(0.1f, 0.1f), 5);
                figure = f.transform;
            }
            go.AddComponent<AmbushSpawner>().Configure(prefab, enemyData, count, range, ahead, velocity, figure, message);
        }

        /// <summary>Suero oral: cura (sobre azul con gota).</summary>
        private void OralSerum(float x, float y, float heal = 35f)
        {
            var go = new GameObject("SueroOral");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(x, y, 0f);
            GameObject art = SetupUtils.Child(go.transform, "Dibujo", Vector3.zero);
            Sprite packet = PrefabSetup.ArtByWidth($"{SmallIntestineArt}/SueroOral.png", 0.85f);
            if (packet != null)
                SetupUtils.SpriteChild(art.transform, "Sobre", packet, Color.white, Vector3.zero, Vector2.one, 21);
            else
            {
                SetupUtils.SpriteChild(art.transform, "Contorno", PlaceholderArt.SquareCentered, new Color(0.08f, 0.15f, 0.3f), Vector3.zero, new Vector2(0.72f, 0.92f), 20);
                SetupUtils.SpriteChild(art.transform, "Sobre", PlaceholderArt.SquareCentered, new Color(0.45f, 0.75f, 1f), Vector3.zero, new Vector2(0.62f, 0.82f), 21);
                SetupUtils.SpriteChild(art.transform, "Gota", PlaceholderArt.Circle, Color.white, new Vector3(0f, -0.05f, 0f), new Vector2(0.3f, 0.36f), 22);
            }
            SetupUtils.SpriteChild(go.transform, "Aura", PlaceholderArt.Circle, new Color(0.5f, 0.85f, 1f, 0.25f), Vector3.zero, new Vector2(1.5f, 1.5f), 19);
            go.AddComponent<HealPickup>().Configure(art.transform, heal);
        }

        /// <summary>Placa de Peyer: punto de guardado (y cura un poco).</summary>
        private void Peyer(float x)
        {
            var go = new GameObject("PlacaDePeyer");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(x, FloorY, 0f);
            go.AddComponent<PeyerPatch>().SetArt(
                PrefabSetup.ArtByWidth($"{SmallIntestineArt}/Peyer_Apagada.png", 2.8f, new Vector2(0.5f, 0.02f)),
                PrefabSetup.ArtByWidth($"{SmallIntestineArt}/Peyer_Encendida.png", 2.8f, new Vector2(0.5f, 0.02f)));
        }

        /// <summary>Persecución de la lombriz: empieza al pasar 'startX'; sale en cada punto; el último es la válvula ileocecal.</summary>
        private void WormChaseAt(float startX, params float[] points)
        {
            var worm = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.LombrizHuye.gameObject);
            worm.transform.SetParent(environment, true);
            worm.transform.position = new Vector3(points.Length > 0 ? points[0] : startX, FloorY, 0f);
            var chase = worm.GetComponent<WormChase>();
            chase.Configure(startX, points);
            // Es una instancia de prefab: hay que registrar el cambio para que se guarde con la escena.
            PrefabUtility.RecordPrefabInstancePropertyModifications(chase);
        }

        /// <summary>Columna de tejido de adorno (sin colisión), pegada al piso: la pared donde se agarra la tenia.</summary>
        private void TissueColumn(float x, float topY, float width)
        {
            var go = new GameObject("ColumnaTejido");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(x, topY, 0f);
            if (tissueFloor != null) TissueGround(go.transform, width, topY - FloorY, new Color(0.82f, 0.74f, 0.74f, 1f), true);
            else SetupUtils.SpriteChild(go.transform, "Columna", PlaceholderArt.Square, new Color(0.6f, 0.25f, 0.3f), new Vector3(0f, FloorY - topY, 0f), new Vector2(width, topY - FloorY), -99);
        }

        /// <summary>Válvula ileocecal (la puerta al intestino grueso): solo de adorno, al final del nivel.</summary>
        private void IleocecalValve(float x)
        {
            var go = new GameObject("ValvulaIleocecal");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(x, FloorY, 0f);
            // Dibujo: abierta (la lombriz se escapa por ahí). Mide 5 de ancho.
            Sprite valve = PrefabSetup.ArtByWidth($"{SmallIntestineArt}/Valvula_Abierta.png", 5f, new Vector2(0.5f, 0.03f));
            if (valve != null)
            {
                SetupUtils.SpriteChild(go.transform, "Dibujo", valve, Color.white, Vector3.zero, Vector2.one, -18);
                return;
            }
            SetupUtils.SpriteChild(go.transform, "Contorno", PlaceholderArt.Circle, new Color(0.3f, 0.07f, 0.1f), new Vector3(0f, 2.3f, 0f), new Vector2(3.4f, 4.6f), -20);
            SetupUtils.SpriteChild(go.transform, "Labios", PlaceholderArt.Circle, new Color(0.95f, 0.55f, 0.5f), new Vector3(0f, 2.3f, 0f), new Vector2(3.2f, 4.4f), -19);
            SetupUtils.SpriteChild(go.transform, "Paso", PlaceholderArt.Circle, new Color(0.55f, 0.32f, 0.38f), new Vector3(0f, 2.3f, 0f), new Vector2(1.4f, 2.8f), -18);
        }

        /// <summary>Burbujas de gas que suben desde el ácido y te llevan hacia arriba.</summary>
        private void GasVent(float x, float height, float interval = 2.6f)
        {
            var go = new GameObject("BurbujasGas");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(x, FloorY - 0.35f, 0f);
            go.AddComponent<GasBubbleVent>().Configure(interval, height);
        }

        private const string StomachArtFolder = "Assets/_Project/Art/Estomago";

        /// <summary>Cápsula de omeprazol (Art/Estomago/Omeprazol.png; sin PNG, cápsula de figuras) que baja el ácido unos segundos.</summary>
        private void Omeprazol(float x, float y)
        {
            var go = new GameObject("Omeprazol");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(x, y, 0f);
            GameObject art = SetupUtils.Child(go.transform, "Dibujo", Vector3.zero);
            Sprite pill = PrefabSetup.ArtSprite($"{StomachArtFolder}/Omeprazol.png", 200f, new Vector2(0.5f, 0.5f));
            if (pill != null)
            {
                SetupUtils.SpriteChild(art.transform, "Capsula", pill, Color.white, Vector3.zero, Vector2.one, 21);
            }
            else
            {
                SetupUtils.SpriteChild(art.transform, "Contorno", PlaceholderArt.Capsule, new Color(0.24f, 0.04f, 0.15f), Vector3.zero, new Vector2(0.95f, 0.5f), 20);
                SetupUtils.SpriteChild(art.transform, "Mitad1", PlaceholderArt.Capsule, new Color(0.56f, 0.36f, 0.85f), new Vector3(-0.18f, 0f, 0f), new Vector2(0.5f, 0.4f), 21);
                SetupUtils.SpriteChild(art.transform, "Mitad2", PlaceholderArt.Capsule, new Color(0.98f, 0.96f, 1f), new Vector3(0.18f, 0f, 0f), new Vector2(0.5f, 0.4f), 21);
                SetupUtils.SpriteChild(art.transform, "Brillo", PlaceholderArt.Circle, new Color(1f, 1f, 1f, 0.8f), new Vector3(-0.2f, 0.08f, 0f), new Vector2(0.2f, 0.08f), 22);
            }
            SetupUtils.SpriteChild(go.transform, "Aura", PlaceholderArt.Circle, new Color(0.7f, 0.55f, 1f, 0.25f), Vector3.zero, new Vector2(1.5f, 1.5f), 19);
            go.AddComponent<AntacidPickup>().Configure(art.transform);
        }

        /// <summary>La contracción que te persigue de 'fromX' a 'toX'.</summary>
        private void Peristalsis(float fromX, float toX, float speed = 4.1f)
        {
            var go = new GameObject("Contraccion");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(fromX, FloorY, 0f);
            var wave = go.AddComponent<PeristalsisWave>();
            wave.Configure(fromX, toX, speed);
            // Dibujo de la ola de músculo: 8 de alto, con el pivote en el frente (la cara) y en el piso.
            const float waveHeight = 8f;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{StomachArtFolder}/Contraccion.png");
            Sprite waveArt = tex != null ? PrefabSetup.ArtSprite($"{StomachArtFolder}/Contraccion.png", tex.height / waveHeight, new Vector2(0.96f, 0.02f)) : null;
            if (waveArt != null)
            {
                GameObject visual = SetupUtils.Child(go.transform, "Ola", Vector3.zero);
                SetupUtils.SpriteChild(visual.transform, "Dibujo", waveArt, Color.white, Vector3.zero, Vector2.one, 25);
                SetupUtils.SetRef(wave, "visual", visual.transform);
            }
        }

        /// <summary>El píloro (salida del estómago): cerrado mientras la arena del jefe no esté limpia.</summary>
        private void Pylorus(float x, ArenaZone bossArena)
        {
            var go = new GameObject("Piloro");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(x, FloorY, 0f);
            GameObject closed = SetupUtils.Child(go.transform, "Cerrado", Vector3.zero);
            GameObject open = SetupUtils.Child(go.transform, "Abierto", Vector3.zero);
            // Dibujos Art/Estomago/Piloro_Cerrado y Piloro_Abierto (4.8 de alto, pivote abajo al centro).
            const float pylorusHeight = 4.8f;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{StomachArtFolder}/Piloro_Cerrado.png");
            float ppu = tex != null ? tex.height / pylorusHeight : 100f;
            Sprite closedArt = tex != null ? PrefabSetup.ArtSprite($"{StomachArtFolder}/Piloro_Cerrado.png", ppu, new Vector2(0.5f, 0f)) : null;
            Sprite openArt = tex != null ? PrefabSetup.ArtSprite($"{StomachArtFolder}/Piloro_Abierto.png", ppu, new Vector2(0.5f, 0f)) : null;
            foreach (GameObject state in new[] { closed, open })
            {
                bool isOpen = state == open;
                Sprite art = isOpen ? openArt : closedArt;
                if (art != null)
                {
                    SetupUtils.SpriteChild(state.transform, "Dibujo", art, Color.white, new Vector3(0f, -0.2f, 0f), Vector2.one, -18);
                }
                else
                {
                    SetupUtils.SpriteChild(state.transform, "Contorno", PlaceholderArt.Circle, new Color(0.24f, 0.04f, 0.15f), new Vector3(0f, 2.2f, 0f), new Vector2(3.6f, 4.6f), -20);
                    SetupUtils.SpriteChild(state.transform, "Anillo", PlaceholderArt.Circle, new Color(0.88f, 0.38f, 0.5f), new Vector3(0f, 2.2f, 0f), new Vector2(3.4f, 4.4f), -19);
                    SetupUtils.SpriteChild(state.transform, "Centro", PlaceholderArt.Circle,
                        isOpen ? new Color(1f, 0.78f, 0.6f) : new Color(0.66f, 0.2f, 0.33f), new Vector3(0f, 2.2f, 0f),
                        isOpen ? new Vector2(2.2f, 3.2f) : new Vector2(1f, 1.2f), -18);
                }
                state.SetActive(!isOpen);
            }
            go.AddComponent<PyloricDoor>().Configure(bossArena, closed, open);
        }

        private void Basin(float fromX, float width)
        {
            BasinFloor(fromX, width, BasinDepth);
            currentLakes.Add(Lake(fromX, fromX + width, BasinDepth - 0.15f, FloorY - BasinDepth));
        }

        /// <summary>Piso hundido (fondo de un lago o de la alberca de marea).</summary>
        private void BasinFloor(float fromX, float width, float depth)
        {
            var go = new GameObject("FondoLago");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(fromX + width * 0.5f, FloorY - depth, 0f);
            go.layer = PhysicsLayers.Ground;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, 4f);
            box.offset = new Vector2(0f, -2f);
            if (tissueFloor != null) TissueGround(go.transform, width, 4f, new Color(0.7f, 0.7f, 0.7f, 1f), false);
            else
                SetupUtils.SpriteChild(go.transform, "Fill", PlaceholderArt.Square, Color.Lerp(currentStyle.floor, Color.black, 0.35f),
                    new Vector3(0f, -4f, 0f), new Vector2(width, 4f), -100);
        }

        /// <summary>Hueco lleno de ácido casi hasta el borde. No daña aparte: caer al hueco ya cuesta vida.</summary>
        private void PitAcid(float fromX, float width)
        {
            const float depth = 3f;
            Lake(fromX, fromX + width, depth - 0.18f, FloorY - depth).SetDamage(0f);
        }

        /// <summary>Lago de ácido de 'fromX' a 'toX' (animado por código, ver AcidLake). 'bottomY' = fondo del lago.</summary>
        private AcidLake Lake(float fromX, float toX, float level = 0.22f, float bottomY = FloorY)
        {
            var go = new GameObject("LagoAcido");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3((fromX + toX) * 0.5f, bottomY, 0f);
            var lake = go.AddComponent<AcidLake>();
            lake.Configure(toX - fromX, level, false, 0f);
            if (currentStyle.liquidSurface.a > 0f)
                lake.SetColors(currentStyle.liquidDeep, currentStyle.liquidSurface, currentStyle.liquidOutline, currentStyle.liquidCrest);
            return lake;
        }

        /// <summary>Marea de ácido: seco, aviso (retumbo), sube hasta 'high', baja. Pon plataformas arriba de 'high'.</summary>
        private AcidLake Tide(float fromX, float toX, float high)
        {
            AcidLake lake = Lake(fromX, toX, 0f);
            lake.name = "MareaAcido";
            lake.Configure(toX - fromX, 0f, true, high);
            currentLakes.Add(lake);
            return lake;
        }

        /// <summary>Capa de moco sobre el piso (zona segura: el moco protege al estómago de su propio ácido).</summary>
        private void MucusLayer(float fromX, float toX)
        {
            // Solo sobre el piso seco: se parte en tramos alrededor de los huecos y lagos.
            float start = fromX;
            foreach (Vector2 cut in currentCuts)
            {
                if (cut.x + cut.y <= start || cut.x >= toX) continue;
                if (cut.x > start) MucusStrip(start, cut.x);
                start = Mathf.Max(start, cut.x + cut.y);
            }
            if (start < toX) MucusStrip(start, toX);
        }

        private void MucusStrip(float fromX, float toX)
        {
            if (toX - fromX < 0.2f) return;
            // Capa brillante y húmeda, del mismo tono que la piel pero más clara (no gris).
            Color tone = Color.Lerp(currentStyle.floorEdge, Color.white, 0.35f);
            SetupUtils.SpriteChild(environment, "Moco", PlaceholderArt.Square, new Color(tone.r, tone.g, tone.b, 0.45f),
                new Vector3((fromX + toX) * 0.5f, FloorY + 0.03f, 0f), new Vector2(toX - fromX, 0.08f), -98);
            var random = new System.Random((int)(fromX * 10f));
            for (float x = fromX + 0.5f; x < toX - 0.5f; x += 1.2f + (float)random.NextDouble() * 1.8f)
            {
                float w = 0.4f + (float)random.NextDouble() * 0.6f;
                SetupUtils.SpriteChild(environment, "MocoBrillo", PlaceholderArt.Capsule, new Color(1f, 1f, 1f, 0.3f),
                    new Vector3(x, FloorY + 0.05f, 0f), new Vector2(w, 0.06f), -97);
            }
        }

        /// <summary>Pasaje secreto; 'groundY' = piso o plataforma donde está.</summary>
        private void Tooth(float x, float groundY)
        {
            var tooth = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.Tooth.gameObject);
            tooth.transform.position = new Vector3(x, groundY + 1.1f, 0f);
            // Ya no te lleva a la Boca: la desbloquea en el mapa (SecretTooth).
            SetupUtils.SetString(tooth.GetComponent<SecretTooth>(), "firstMessage", "¡ME ENCONTRASTE! Ya puedes visitar la BOCA desde el mapa... ¡ahí vivo yo!");
        }

        private void Secret(float x, float groundY)
        {
            var secret = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.Secret.gameObject);
            secret.transform.position = new Vector3(x, groundY + 0.7f, 0f);
        }

        private void BuildEstomago()
        {
            // Ampliado (dic 2026): de 200 a 388 u, con más aire entre zonas, rutas por arriba y tres encuentros nuevos
            // (figuras básicas): el élite B. cereus en el fondo del estómago, la H. pylori MADRE como minijefe de la
            // colonia y el élite anisakis en la barra de sushi. Ver EliteEnemy y HPyloriMotherBoss.
            BuildLevelBase(388f, new LevelStyle
            {
                // Estómago: tejido carmesí, plataformas de carne rosada que escurren ácido verde brillante.
                background = new Color(0.1f, 0.02f, 0.04f),
                wall = new Color(0.32f, 0.06f, 0.1f),
                floor = new Color(0.6f, 0.2f, 0.28f),
                floorEdge = new Color(0.95f, 0.45f, 0.55f),
                blob = new Color(0.55f, 0.15f, 0.22f, 0.6f),
                decor = Decor.Veins,
                backdrop = "Fondo_Estomago", // pintura estilo caricatura; si se borra el PNG vuelven las venas de placeholder
                tissue = "Estomago",         // piso y plataformas de tejido estilo caricatura (Art/Tejidos)
                // Lagos de ácido hundidos (x = inicio, ancho). Se cruzan sobre la comida que flota.
                basins = new[]
                {
                    new Vector2(21f, 15f),    // 2) lago A: comida que rebota, rueda y se hunde + chorros
                    new Vector2(39f, 12f),    //    lago B: con omeprazol se cruza caminando por el fondo
                    new Vector2(60f, 11f),    // 2b) lago del fondo (ruta de abajo; la de arriba va por plataformas)
                    new Vector2(154f, 12f),   // 4) lago de las burbujas de gas
                    new Vector2(232f, 8f),    // 5b) antro: lago de la ruta de abajo
                    new Vector2(282.5f, 14f), // 6) lago de las hamburguesas (al bajar de los pliegues)
                    new Vector2(318f, 2.5f),  // 7) charcos de la huida (se brincan)
                    new Vector2(329.5f, 2.5f),
                    new Vector2(339f, 2.5f)
                },
                // 5) Alberca de marea de 208 a 228, siempre con ácido; sube hasta 1.5 sobre el piso.
                tidePool = new Vector4(208f, 20f, 1.2f, 1.5f),
                detail = new Color(0.15f, 0.55f, 0.6f, 0.7f),
                pitLiquid = new Color(0.5f, 1f, 0.15f, 1f),
                drip = new Color(0.55f, 1f, 0.2f, 0.9f),
                glow = new Color(0.45f, 1f, 0.2f, 1f)
            }, "NODO: Estás en el estómago. Muévete con {mover}, salta con {saltar} y dispara con {disparar}.");

            // Recorrido (cada parte agrega algo nuevo):
            //  1) Entrada seca (tutorial).
            //  2) Lagos con comida que rebota/rueda/se hunde, chorros de ácido y omeprazol (y el diente secreto).
            //  2b) Fondo del estómago: dos rutas (lago o plataformas con premio) y el ÉLITE B. cereus.
            //  3) MINIJEFE: la H. pylori madre de la colonia (chorros de ácido en la arena).
            //  4) Subida con burbujas de gas y el sushi con anisakis.
            //  4b) La barra de sushi: el ÉLITE anisakis.
            //  5) Alberca de marea.
            //  5b) Antro: dos caminos (premio arriba, emboscada abajo).
            //  6) Pliegues gástricos con chorros y el lago de las hamburguesas que se hunden.
            //  7) Huida de la contracción (más larga).
            //  8) Jefe Bezoar tapando el píloro.
            const float bottom = FloorY - BasinDepth;
            MucusLayer(19f, 380f);

            // ----- 1) Entrada seca -----
            Platform(0f, 2.2f, 3f);
            Platform(4.5f, 3.6f, 2.5f);
            Arena("Arena_1_Tutorial", 8f, 14f,
                "H. pylori: una bacteria que se entierra en el moco y sale debajo de ti (enterrada no le haces daño).",
                W(0.8f, E(prefabs.HPylori, data.HPylori, 1)),
                W(0.8f, E(prefabs.HPylori, data.HPylori, 2)));

            // ----- 2) Lagos con comida "viva" y chorros de ácido -----
            Tip(18.6f, "¡ÁCIDO!", "Lago de ÁCIDO: no lo toques. Brinca en la comida que flota: la DONA rebota, la SALCHICHA rueda y la HAMBURGUESA se hunde si te quedas encima.", FloorY, Signpost.Kind.Warning);
            Sign(Signpost.Kind.Info, 36.7f, FloorY, "OMEPRAZOL");
            Food("Dona", 23.4f, 0.95f, FloatingFood.FoodKind.Bouncy);          // rebota: trampolín
            Food("Salchicha", 28.2f, 0.79f, FloatingFood.FoodKind.Rolling);    // rueda hacia donde caminas
            Food("Hamburguesa", 33.2f, 0.95f, FloatingFood.FoodKind.Sinking);  // se hunde si te quedas
            Geyser(25.8f, bottom, 4.5f, 3.4f, 0f);
            Geyser(30.7f, bottom, 4.5f, 3.4f, 1.7f);
            Omeprazol(37.5f, 1.3f);                                             // banco entre los lagos
            Food("Manzana", 42f, 0.89f);
            Food("Dona", 47.3f, 0.95f, FloatingFood.FoodKind.Bouncy);
            Geyser(44.6f, bottom, 4.5f, 3f, 0.5f);
            Geyser(49.8f, bottom, 4.5f, 3f, 2f);
            // Diente secreto: muy alto, solo se alcanza rebotando en la dona + doble salto. Desbloquea la Boca.
            Platform(45.5f, 5.4f, 2.5f);
            Tooth(45.8f, 5.4f);
            // Orilla después del lago B: H. pylori escondidas en el moco (reparto de dic 2026: el tramo de los lagos
            // quedaba sin enemigos después de la arena de práctica).
            Ambush(52.5f, FloorY - 0.5f, prefabs.HPylori, data.HPylori, 2, 1.6f, 0f, new Vector2(1.5f, 8f), false,
                "¡H. pylori escondidas en el moco de la orilla!");

            // ----- 2b) Fondo del estómago: dos rutas y el élite B. cereus -----
            Tip(55.8f, "FONDO", "El FONDO del estómago guarda la comida un rato. Abajo: el lago. Arriba: plataformas con premio. Más adelante, algo que vino en el arroz recalentado...");
            Checkpoint(57f);
            Food("Manzana", 62.6f, 0.89f);
            Food("Dona", 66.4f, 0.95f, FloatingFood.FoodKind.Bouncy);
            Food("Salchicha", 69.4f, 0.79f, FloatingFood.FoodKind.Rolling);
            Geyser(64.5f, bottom, 4.5f, 3.2f, 0.4f);
            Platform(61f, 3.4f, 2.4f);                                          // ruta de arriba
            Platform(65.6f, 5.6f, 2.4f);
            Platform(70.6f, 7.2f, 2.6f);
            Omeprazol(70.6f, 8.4f);                                             // premio arriba
            Platform(76f, 5.4f, 2.6f);
            Platform(81f, 3.4f, 2.6f);
            // Pelea del fondo (antes 2 sueltos): arena chica de 71 a 85, entre el lago y el élite.
            Arena("Arena_2_Fondo", 74f, 14f, null,
                W(0.6f, E(prefabs.HPylori, data.HPylori, 2)),
                W(1.0f, E(prefabs.HPylori, data.HPylori, 1, SpawnSide.Left), E(prefabs.HPylori, data.HPylori, 1),
                    E(prefabs.HPyloriUreasa, data.HPyloriUreasa, 1)));
            Sign(Signpost.Kind.Warning, 85f, FloorY, "!");
            Platform(93f, 2.6f, 2.4f);                                          // para brincar la arcada
            Platform(102f, 2.6f, 2.4f);
            EliteAt(prefabs.BCereus, data.EliteBCereus, EliteKind.BCereus, 104f, FloorY, new Color(0.98f, 0.85f, 0.35f),
                "¡Cuidado! B. cereus viene del arroz recalentado. Se protege en una ESPORA y al despertar provoca una ARCADA: ¡brinca la ola!",
                86f, 110f);

            // ----- 3) Minijefe: la H. pylori madre de la colonia -----
            Checkpoint(113f);
            Tip(114f, "COLONIA", "Aquí vive la colonia de H. pylori... y su MADRE. Su ureasa le arma un microambiente que la protege del ácido.", FloorY, Signpost.Kind.Warning);
            Platform(126f, 2.8f, 2.2f);
            Platform(134f, 2.8f, 2.2f);
            HPyloriMotherBoss mother = MiniBossAt<HPyloriMotherBoss>("Minijefe_HPyloriMadre", data.MiniHPyloriMadre, 136f, FloorY, 116f, 144f,
                "¡La MADRE de la colonia! Su ureasa la envuelve en amoniaco que la protege. Rompe la burbuja con BOMBAS, disparos o un CHORRO DE ÁCIDO.",
                "¡Colonia sin madre! En la vida real se trata con antibióticos y un medicamento que baja el ácido.");
            SetupUtils.SetRef(mother, "minionPrefab", prefabs.HPylori);
            SetupUtils.SetRef(mother, "minionData", data.HPylori);
            // A la salida de la colonia quedaron crías en el moco (piso seco de 144 a 154, antes del lago del gas).
            Ambush(148f, FloorY - 0.5f, prefabs.HPylori, data.HPylori, 3, 1.6f, 0f, new Vector2(1.5f, 8f), false,
                "¡Quedaron crías de la colonia escondidas en el moco!");

            // ----- 4) Burbujas de gas y el sushi -----
            Tip(151.6f, "GAS", "Burbujas de GAS: es el aire que tragas al comer (por eso eructas). Párate encima y te suben; arriba revientan, así que brinca a tiempo.");
            GasVent(156.6f, 6.6f);
            GasVent(162.2f, 7.4f, 3f);
            Platform(159.4f, 5.6f, 2.6f);
            Platform(165.6f, 6.6f, 2.4f);
            Omeprazol(165.6f, 7.8f);                                            // premio arriba
            Food("Sushi", 160f, 0.92f, FloatingFood.FoodKind.Normal, true);     // ¡anisakis!

            // ----- 4b) La barra de sushi: el élite anisakis -----
            Checkpoint(169f);
            Tip(170.5f, "SUSHI", "Del pescado crudo mal congelado salen larvas de ANISAKIS. Se clavan en la pared del estómago... y esta es enorme.", FloorY, Signpost.Kind.Warning);
            Platform(177f, 2.6f, 2.6f);
            Platform(184.5f, 4.4f, 2.4f);
            Platform(192f, 2.6f, 2.6f);
            Platform(200f, 3.4f, 2.4f);
            EliteEnemy anisakis = EliteAt(prefabs.Anisakis, data.EliteAnisakis, EliteKind.Anisakis, 196f, FloorY, new Color(1f, 0.45f, 0.55f),
                "¡Cuidado! El anisakis se ENTIERRA en la pared del estómago. Si el piso se abulta, ¡quítate! Si falla la mordida, queda aturdido.",
                171f, 206f);
            if (anisakis != null) SetupUtils.SetRef(anisakis, "counter", data.Antihistaminico);

            // ----- 5) Alberca de marea -----
            Arena("Arena_3_Marea", 212f, 16f,
                "Contracción del estómago: el ácido sube y baja. La comida flota contigo... pero la hamburguesa se hunde. La H. pylori turquesa te da un refugio en el ácido.",
                W(0.6f, E(prefabs.HPylori, data.HPylori, 2), E(prefabs.HPyloriUreasa, data.HPyloriUreasa, 1)),
                W(1.0f, E(prefabs.HPylori, data.HPylori, 2, SpawnSide.Left), E(prefabs.Anisakis, data.Anisakis, 1)));
            Food("Dona", 210.2f, 0.95f, FloatingFood.FoodKind.Bouncy);
            Food("Hamburguesa", 213.8f, 0.95f, FloatingFood.FoodKind.Sinking);
            Food("Manzana", 217.3f, 0.89f);
            Food("Sushi", 220.6f, 0.92f, FloatingFood.FoodKind.Normal, true);
            Food("Salchicha", 224.4f, 0.79f, FloatingFood.FoodKind.Rolling);

            // ----- 5b) Antro: dos caminos -----
            Checkpoint(229.5f);
            Tip(230.5f, "ANTRO", "El ANTRO es la parte que mezcla y muele la comida antes de la salida. Arriba hay premio; abajo, el camino corto... con sorpresa.");
            Food("Manzana", 234.5f, 0.89f);
            Food("Dona", 238f, 0.95f, FloatingFood.FoodKind.Bouncy);
            Platform(231f, 3.2f, 2.4f);                                         // ruta de arriba
            Platform(236.5f, 5.4f, 2.4f);
            Platform(242f, 7f, 3f);
            Omeprazol(241.2f, 8.2f);
            OralSerum(243f, 8.2f, 25f);
            Platform(248f, 5.6f, 2.6f);
            Platform(254f, 3.6f, 2.6f);
            EnemyAt(prefabs.HPylori, 246f, FloorY);                             // ruta de abajo
            EnemyAt(prefabs.HPylori, 251f, FloorY);
            Ambush(257f, FloorY - 0.5f, prefabs.HPylori, data.HPylori, 2, 1.6f, 0f, new Vector2(1.5f, 8f), false,
                "¡Más H. pylori escondidas en el moco!");

            // ----- 6) Pliegues gástricos (rugas) y el lago de las hamburguesas -----
            Checkpoint(264f);
            Tip(265.5f, "PLIEGUES", "Los PLIEGUES del estómago (rugas) se estiran cuando comes mucho. Súbelos: las glándulas escupen ÁCIDO, cruza cuando el chorro baje.", FloorY, Signpost.Kind.Warning);
            SolidBlock(267.5f, 270.5f, 1.3f);
            Geyser(271.5f, FloorY, 4.2f, 2.6f, 0f);
            SolidBlock(272.5f, 276f, 2.6f);
            Geyser(277f, FloorY, 5.4f, 2.6f, 1.3f);
            SolidBlock(278f, 281.5f, 3.6f);
            EnemyAt(prefabs.HPyloriUreasa, 274.3f, 2.6f);
            EnemyAt(prefabs.HPylori, 280f, 3.6f);
            Food("Hamburguesa", 284.9f, 0.95f, FloatingFood.FoodKind.Sinking);
            Food("Hamburguesa", 288.1f, 0.95f, FloatingFood.FoodKind.Sinking);
            Food("Dona", 291.3f, 0.95f, FloatingFood.FoodKind.Bouncy);
            Food("Hamburguesa", 294.5f, 0.95f, FloatingFood.FoodKind.Sinking);
            Geyser(289.7f, bottom, 4.5f, 3.2f, 0.8f);
            Platform(291.3f, 5.6f, 2.4f);                                       // arriba de la dona: premio
            Omeprazol(291.3f, 6.8f);
            Ambush(300f, FloorY - 0.5f, prefabs.HPylori, data.HPylori, 2, 1.6f, 0f, new Vector2(1.5f, 8f), false,
                "¡H. pylori escondidas en el moco de la orilla!");

            // ----- 7) Huida: la contracción te persigue hasta la arena del jefe -----
            Sign(Signpost.Kind.Warning, 304.5f, FloorY, "¡CORRE!");
            Peristalsis(306f, 350f);
            Geyser(312.5f, FloorY, 3.5f, 2.2f, 0f);
            Geyser(324.5f, FloorY, 3.5f, 2.2f, 1.1f);
            Geyser(334f, FloorY, 3.5f, 2.2f, 0.5f);
            Geyser(344f, FloorY, 3.5f, 2.2f, 1.6f);
            Platform(312.5f, 2.6f, 2f);
            Platform(324.5f, 2.6f, 2f);

            // ----- 8) Jefe: el Bezoar tapa el píloro -----
            ArenaZone boss = Arena("Arena_4_Bezoar", 356f, 18f,
                "NODO: Algo enorme tapa la salida del estómago...",
                W(1.2f, E(prefabs.Bezoar, data.Bezoar, 1)));
            Platform(358.5f, 2.8f, 2.4f);
            Platform(365.5f, 2.8f, 2.4f);
            Pylorus(374f, boss);
        }

        private void BuildDelgado()
        {
            // Ampliado (dic 2026): de 247 a 435 u. 1) duodeno (bilis y grasa) · 1b) papila: el ÉLITE Giardia ·
            // 2) yeyuno (vellosidades y rotavirus) · 2b) yeyuno profundo: el ÉLITE rotavirus de tres capas · 3) tenia ·
            // 3b) placas de Peyer (dos alturas) · 4) íleon: río de quimo en DOS balsas · 4b) íleon final ·
            // 5) persecución de la lombriz hasta la válvula ileocecal. Sin minijefe: ya tiene a la tenia y a la lombriz.
            BuildLevelBase(435f, new LevelStyle
            {
                // Intestino delgado: tejido rosa coral con vellosidades y bilis amarilla verdosa.
                background = new Color(0.11f, 0.03f, 0.05f),
                wall = new Color(0.36f, 0.1f, 0.16f),
                floor = new Color(0.72f, 0.3f, 0.36f),
                floorEdge = new Color(1f, 0.6f, 0.62f),
                blob = new Color(0.8f, 0.38f, 0.45f, 0.75f),
                decor = Decor.Villi,
                backdrop = "Fondo_Delgado",  // pintura estilo caricatura (vellosidades, durazno)
                tissue = "Delgado",          // tejido durazno-coral (Tools/Art/generar_tejido.py)
                // Bilis: amarillo mostaza verdoso.
                liquidDeep = new Color(0.5f, 0.44f, 0.06f, 0.95f),
                liquidSurface = new Color(0.9f, 0.8f, 0.22f, 0.85f),
                liquidOutline = new Color(0.3f, 0.22f, 0.04f, 1f),
                liquidCrest = new Color(1f, 0.96f, 0.6f, 0.95f),
                detail = new Color(0.2f, 0.6f, 0.65f, 0.55f),
                pitLiquid = new Color(0.8f, 0.95f, 0.2f, 1f),
                drip = new Color(0.8f, 0.95f, 0.25f, 0.85f),
                glow = new Color(0.75f, 1f, 0.3f, 1f),
                // Lagos de bilis hundidos (x = inicio, ancho).
                basins = new[]
                {
                    new Vector2(28f, 19f),    // 1) duodeno: gotas de grasa y chorros de bilis
                    new Vector2(66f, 8f),     // 1b) papila: lago chico con gotas de grasa
                    new Vector2(104f, 17f),   // 2) yeyuno: bosque de vellosidades sobre la bilis
                    new Vector2(270.5f, 38f), // 4) íleon: el río de quimo, primera balsa (salchicha)
                    new Vector2(312.5f, 34f), //    segunda balsa (hamburguesa), después de la islita
                    new Vector2(356f, 10f)    // 4b) íleon final: gotas de grasa
                }
            }, "NODO: Intestino delgado. Aquí se absorbe la comida... y viven los parásitos. Usa la cápsula Antiparasitario.");

            const float bottom = FloorY - BasinDepth;   // fondo de los lagos de bilis

            // ---------- 1) Duodeno ----------
            Platform(3f, 2.2f, 3f);
            Arena("Arena_1_Giardia", 10f, 18f, "Giardia: salta y se te pega (te frena y te daña). Dispárale para despegarla. Antiparasitario (el antibiótico también sirve).",
                W(0.6f, E(prefabs.Giardia, data.Giardia, 2)),
                W(1.0f, E(prefabs.Giardia, data.Giardia, 2, SpawnSide.Both)));

            Tip(26f, "DUODENO", "NODO: Duodeno. La bilis rompe la grasa en gotitas (la emulsiona). Cruza las gotas ANTES de que llegue el chorro.");
            AcidGeyser g1 = BileGeyser(32.8f, bottom, 4.5f, 3.2f, 0f);
            AcidGeyser g2 = BileGeyser(38.4f, bottom, 4.5f, 3.2f, 1.1f);
            AcidGeyser g3 = BileGeyser(44f, bottom, 4.5f, 3.2f, 2.2f);
            FatDrop(30f, 1.4f);
            FatDrop(32.8f, 1.9f, 1.8f, g1);
            FatDrop(35.6f, 1.5f);
            FatDrop(38.4f, 2f, 1.8f, g2);
            FatDrop(41.2f, 1.6f);
            FatDrop(44f, 1.9f, 1.8f, g3);

            // ---------- 1b) Papila: el élite Giardia ----------
            Peyer(49f);
            Tip(50.5f, "PAPILA", "NODO: Por esta papila llegan la bilis y los jugos del páncreas. Arriba, en las vellosidades, hay premio.");
            Villus(54f, FloorY, 2.6f);                                   // ruta de arriba
            Villus(58f, FloorY, 3.8f);
            Platform(62.5f, 5.4f, 2.6f);
            OralSerum(62.5f, 6.6f, 25f);
            AcidGeyser g4 = BileGeyser(70f, bottom, 4f, 3f, 0.5f);
            FatDrop(67.5f, 1.5f);
            FatDrop(70f, 1.8f, 1.8f, g4);
            FatDrop(72.5f, 1.5f);
            Checkpoint(75f);
            Villus(82f, FloorY, 2.8f);                                   // para esquivar
            Villus(91f, FloorY, 3.2f);
            EliteEnemy giardia = EliteAt(prefabs.Giardia, data.EliteGiardia, EliteKind.Giardia, 88f, FloorY, new Color(0.55f, 0.75f, 1f),
                "¡Cuidado! Giardia se adhiere a las paredes intestinales mediante su disco ventral. ¡Acércate para desprenderla!",
                77f, 97f);
            if (giardia != null)
            {
                SetupUtils.SetRef(giardia, "spawnPrefab", prefabs.Giardia);
                SetupUtils.SetRef(giardia, "spawnData", data.Giardia);
            }

            // ---------- 2) Yeyuno: vellosidades ----------
            Tip(102f, "YEYUNO", "NODO: Yeyuno. Las vellosidades absorben la comida. Brinca de punta en punta... y cuidado: hay Giardias escondidas en la bilis.");
            Villus(106f, bottom, 3f);
            Villus(109.2f, bottom, 3.8f);
            Villus(112.4f, bottom, 3.2f);
            Villus(115.6f, bottom, 4f);
            Villus(118.8f, bottom, 3.4f);
            // Giardias escondidas en la bilis: brincan fuera cuando pasas por encima.
            Ambush(113.8f, FloorY - 0.5f, prefabs.Giardia, data.Giardia, 1, 1.8f, 0f, new Vector2(-2f, 11f), false);
            Ambush(120.2f, FloorY - 0.5f, prefabs.Giardia, data.Giardia, 1, 1.8f, 0f, new Vector2(-2f, 11f), false);

            Villus(127.5f, FloorY, 2.6f);
            Villus(131.5f, FloorY, 3.4f);
            Villus(135.5f, FloorY, 2.8f);
            Villus(139.5f, FloorY, 3.6f);
            Villus(143f, FloorY, 2.6f);
            Arena("Arena_2_Rotavirus", 126f, 22f, "Rotavirus (rota = rueda): APLANA las vellosidades (por eso da diarrea). Mátalo rápido o te quedas sin plataformas. Antiviral.",
                W(0.6f, E(prefabs.Rotavirus, data.Rotavirus, 2)),
                W(1.0f, E(prefabs.Rotavirus, data.Rotavirus, 1), E(prefabs.Giardia, data.Giardia, 2, SpawnSide.Left)),
                W(1.0f, E(prefabs.Rotavirus, data.Rotavirus, 2, SpawnSide.Both)));

            Peyer(149f);
            OralSerum(151.5f, 1.3f);

            // ---------- 2b) Yeyuno profundo: el élite rotavirus de tres capas ----------
            Tip(154.5f, "VELLOSIDADES", "NODO: Las vellosidades son como deditos que absorben la comida. Sube por ellas: arriba hay premio.");
            Villus(158f, FloorY, 2.4f);                                  // ruta de arriba
            Villus(161.5f, FloorY, 3.6f);
            Villus(165f, FloorY, 4.8f);
            Platform(169.5f, 6.2f, 2.8f);
            OralSerum(169.5f, 7.4f, 20f);
            Checkpoint(172f);
            Villus(180f, FloorY, 2.8f);
            Villus(188f, FloorY, 3.4f);
            Villus(198f, FloorY, 2.8f);
            EliteAt(prefabs.Rotavirus, data.EliteRotavirus, EliteKind.Rotavirus, 193f, FloorY, new Color(0.95f, 0.75f, 0.3f),
                "¡Cuidado! Este rotavirus tiene TRES CAPAS de proteína y cada una pelea distinto. Al final suelta una ola de diarrea.",
                174f, 204f);

            // ---------- 3) Tenia ----------
            Platform(213.5f, 2.4f, 2.6f);
            Platform(219f, 3.6f, 2.6f);
            Arena("Arena_3_Tenia", 210f, 20f, null,
                W(1.2f, E(prefabs.Tenia, data.Tenia, 1)));

            // ---------- 3b) Placas de Peyer: dos alturas ----------
            Peyer(233f);
            Tip(234.5f, "PEYER", "NODO: Las PLACAS DE PEYER son ganglios del intestino: ahí tus defensas aprenden a reconocer a los gérmenes. ¡Te curan!");
            SolidBlock(238f, 244f, 2.2f);
            SolidBlock(246f, 252f, 3.8f);
            Platform(256f, 5.6f, 2.4f);
            OralSerum(256f, 6.8f, 25f);
            EnemyAt(prefabs.Rotavirus, 241f, 2.2f);
            EnemyAt(prefabs.Giardia, 249f, 3.8f);
            Ambush(261f, FloorY - 0.5f, prefabs.Giardia, data.Giardia, 2, 1.8f, 0f, new Vector2(-2f, 11f), false);

            // ---------- 4) Íleon: el río de quimo (largo, en dos balsas) ----------
            Peyer(267f);
            Tip(268.5f, "ÍLEON", "NODO: Íleon. Súbete a la salchicha: el quimo te lleva río abajo. Brinca los chorros de bilis y dispara a lo que salga.");
            Food("Salchicha", 272.5f, 0.79f, FloatingFood.FoodKind.Raft);
            BileGeyser(279.5f, bottom, 3.2f, 3.6f, 0f);
            BileGeyser(287f, bottom, 3.2f, 3.6f, 1.2f);
            BileGeyser(294.5f, bottom, 3.2f, 3.6f, 2.4f);
            BileGeyser(302f, bottom, 3.4f, 3.2f, 0.6f);
            FatDrop(291f, 2.6f, 1.6f);   // gotitas de grasa: plataformas para esquivar un chorro
            FatDrop(298.5f, 2.8f, 1.6f);
            Ambush(276.5f, 4.2f, prefabs.Rotavirus, data.Rotavirus, 2, 0.5f, 9f, Vector2.zero, false);
            Ambush(284.5f, 4.6f, prefabs.Rotavirus, data.Rotavirus, 1, 0.5f, 9f, Vector2.zero, false);
            Ambush(292.5f, 4.2f, prefabs.Rotavirus, data.Rotavirus, 2, 0.5f, 9f, Vector2.zero, false);
            Ambush(302.5f, FloorY - 0.5f, prefabs.Giardia, data.Giardia, 1, 1.8f, 0f, new Vector2(-2f, 11f), false);

            // Islita a mitad del río: la salchicha se atora aquí; sigue en la hamburguesa.
            Peyer(310f);
            Tip(309.1f, "¡CAMBIA!", "La salchicha se atoró. ¡Brinca a la hamburguesa para seguir río abajo!", FloorY, Signpost.Kind.ArrowRight);
            Food("Hamburguesa", 315f, 0.95f, FloatingFood.FoodKind.Raft);
            BileGeyser(321.5f, bottom, 3.4f, 3f, 0.3f);
            BileGeyser(328.5f, bottom, 3.6f, 3f, 1.3f);
            BileGeyser(335.5f, bottom, 3.8f, 2.8f, 2.1f);
            Ambush(318.5f, FloorY - 0.5f, prefabs.Giardia, data.Giardia, 1, 1.8f, 0f, new Vector2(-2f, 11f), false);
            Ambush(325.5f, 4.4f, prefabs.Rotavirus, data.Rotavirus, 2, 0.5f, 9f, Vector2.zero, false);
            Ambush(332.5f, FloorY - 0.5f, prefabs.Giardia, data.Giardia, 2, 1.8f, 0f, new Vector2(-2f, 11f), false);
            Ambush(338.5f, 4.6f, prefabs.Rotavirus, data.Rotavirus, 1, 0.5f, 9f, Vector2.zero, false);

            // ---------- 4b) Íleon final ----------
            Peyer(349f);
            Tip(350.5f, "ÍLEON FINAL", "NODO: Al final del íleon se absorben la vitamina B12 y la bilis que se recicla. Ya casi llegas al intestino grueso...");
            AcidGeyser g5 = BileGeyser(361.5f, bottom, 4f, 3f, 0.8f);
            FatDrop(358f, 1.5f);
            FatDrop(361.5f, 1.9f, 1.8f, g5);
            FatDrop(365f, 1.5f);
            Villus(371f, FloorY, 2.6f);
            Villus(375f, FloorY, 3.8f);
            Platform(380f, 5.4f, 2.6f);
            Ambush(378f, 4.4f, prefabs.Rotavirus, data.Rotavirus, 2, 0.5f, 9f, Vector2.zero, false);
            EnemyAt(prefabs.Giardia, 386f, FloorY);

            // ---------- 5) Persecución de la lombriz ----------
            Peyer(393.5f);
            // Zona de pelea más larga: sale en 4 puntos separados y la pantalla se cierra alrededor de cada uno.
            Sign(Signpost.Kind.Warning, 393f, FloorY, "¡CORRE!");
            WormChaseAt(394f, 400f, 408f, 416f, 424f);
            IleocecalValve(429f);
        }

        private void BuildGrueso()
        {
            // Ampliado (dic 2026): de 215 a 397 u, siguiendo el colon de verdad:
            // 1) ciego y apéndice · 1b) ciego profundo: el ÉLITE amiba · 2) colon ascendente (subida con el líquido detrás)
            // · 3) colon transverso, ARRIBA (flora buena, más larga) y el MINIJEFE colonia de C. difficile · 4) colon
            // descendente (bajada, lodo y úlceras) · 4b) sigmoide · 5) recto (nidos) · 5b) el ÉLITE oxiuro hembra (de
            // noche, en la zona del recto) · 6) jefe final: la lombriz.
            BuildLevelBase(397f, new LevelStyle
            {
                // Intestino grueso: más oscuro y pesado, pliegues en arco y líquido verde olivo turbio.
                background = new Color(0.07f, 0.03f, 0.03f),
                wall = new Color(0.26f, 0.08f, 0.09f),
                floor = new Color(0.5f, 0.2f, 0.2f),
                floorEdge = new Color(0.85f, 0.42f, 0.4f),
                blob = new Color(0.42f, 0.13f, 0.15f, 0.85f),
                decor = Decor.Folds,
                backdrop = "Fondo_Grueso",   // pintura estilo caricatura (haustras, malva)
                tissue = "Grueso",           // tejido malva con moco dorado
                // Líquido turbio verde olivo.
                liquidDeep = new Color(0.28f, 0.32f, 0.1f, 0.95f),
                liquidSurface = new Color(0.56f, 0.6f, 0.22f, 0.85f),
                liquidOutline = new Color(0.16f, 0.18f, 0.06f, 1f),
                liquidCrest = new Color(0.84f, 0.86f, 0.52f, 0.95f),
                detail = new Color(0.15f, 0.45f, 0.45f, 0.6f),
                pitLiquid = new Color(0.55f, 0.7f, 0.15f, 1f),
                drip = new Color(0.6f, 0.75f, 0.2f, 0.8f),
                glow = new Color(0.55f, 0.85f, 0.2f, 1f)
            }, "NODO: Intestino grueso. Aquí se absorbe el agua y viven billones de bacterias... buenas y malas.");

            const float top = 16f;   // altura del colon transverso

            // ---------- 1) Ciego y apéndice ----------
            Platform(3f, 2.2f, 3f);
            Arena("Arena_1_Amebas", 10f, 18f, "Entamoeba: ameba lenta; su seudópodo llega lejos y te jala. No te quedes enfrente. Antiparasitario.",
                W(0.6f, E(prefabs.Entamoeba, data.Entamoeba, 1), E(prefabs.Oxiuro, data.Oxiuro, 2, SpawnSide.Left)),
                W(1.0f, E(prefabs.Entamoeba, data.Entamoeba, 1), E(prefabs.Oxiuro, data.Oxiuro, 2, SpawnSide.Both)));
            Tip(26f, "HAUSTRAS", "NODO: Haustras. Las bolsas del colon se aprietan y te lanzan: úsalas para subir.");
            Haustra(28f);
            Haustra(31.5f);
            Haustra(35f);
            // Apéndice secreto: arriba, se llega con la bolsa de en medio + doble salto.
            Platform(31.5f, 5.6f, 3.2f);
            AppendixReward(31.5f, 5.6f);

            // ---------- 1b) Ciego profundo: el élite amiba ----------
            Tip(39.5f, "CIEGO", "NODO: El ciego es la primera bolsa del colon. La AMIBA prefiere esta zona para hacer sus úlceras. Arriba hay bacterias buenas atrapadas.");
            Checkpoint(40.5f);
            Haustra(46f);
            Platform(50f, 5.2f, 3f);                                     // ruta de arriba
            Platform(55.5f, 6.8f, 2.6f);
            Platform(61f, 4.6f, 2.6f);
            Platform(68f, 2.6f, 2.6f);                                   // para esquivar el seudópodo
            Platform(78f, 3.2f, 2.6f);
            EliteEnemy amoeba = EliteAt(prefabs.Entamoeba, data.EliteEntamoeba, EliteKind.Entamoeba, 73f, FloorY, new Color(1f, 0.5f, 0.75f),
                "¡Cuidado! La amiba se TRAGA tus cápsulas cuando abre la boca. Espera a que la cierre... y a media vida se divide.",
                62f, 84f);
            if (amoeba != null)
            {
                SetupUtils.SetRef(amoeba, "spawnPrefab", prefabs.Entamoeba);
                SetupUtils.SetRef(amoeba, "spawnData", data.Entamoeba);
            }

            // ---------- 2) Colon ascendente: la subida ----------
            Tip(86f, "¡SUBE!", "NODO: Colon ascendente. Sube... ¡y no dejes que te alcance lo que viene de abajo!", FloorY, Signpost.Kind.ArrowUp);
            Flood(87.5f, 103f, top - 0.5f, 0.5f);
            Platform(91f, 2.4f, 2.8f);
            Platform(95.5f, 4.7f, 2.8f);
            Platform(91.5f, 7f, 2.8f);
            Platform(96f, 9.3f, 2.8f);
            Platform(92f, 11.6f, 2.8f);
            Platform(96.5f, 13.9f, 2.8f);
            Platform(100.2f, 15.2f, 2.4f);
            GasVent(99.5f, 9f, 2.8f);
            Ambush(95.5f, 4.7f + 0.3f, prefabs.Oxiuro, data.Oxiuro, 2, 1.2f, 0f, new Vector2(0f, 3f), false);
            Ambush(96.5f, 13.9f + 0.3f, prefabs.Oxiuro, data.Oxiuro, 2, 1.2f, 0f, new Vector2(0f, 3f), false);

            // ---------- 3) Colon transverso (arriba): la microbiota ----------
            SolidBlock(103f, 225f, top);
            Tip(104.6f, "MICROBIOTA", "NODO: Microbiota. Las bacterias buenas quedaron atrapadas en la baba de las bacterias malas. ¡Tócalas para liberarlas! Hay más por todo el colon.", top);
            // Flora atrapada en biopelícula, regada por TODO el nivel (se libera al tocarla; son inmunes).
            FloraAt(6f, FloorY);
            FloraAt(22f, FloorY);
            FloraAt(30.4f, 5.6f);     // junto al apéndice secreto
            FloraAt(55.5f, 6.8f);     // arriba del ciego
            FloraAt(91.5f, 7f);       // en la subida
            FloraAt(96.5f, 13.9f);
            FloraAt(108f, top);
            FloraAt(123f, top + 4.6f);
            FloraAt(134.5f, top);
            FloraAt(139f, top + 2.6f);
            FloraAt(150f, top);
            FloraAt(168f, top);
            FloraAt(174f, top + 2.6f);
            FloraAt(181f, top);
            FloraAt(240f, 3.5f);      // en la bajada
            FloraAt(275f, 6.4f);      // en el sigmoide
            FloraAt(330f, FloorY);    // antes de la lombriz
            Probiotic(112f, top);
            Platform(118f, top + 2.6f, 3f);
            Platform(123f, top + 4.6f, 2.6f);
            ArenaZone cdiff = Arena("Arena_2_CDifficile", 126f, 22f, "C. difficile: herida se vuelve espora y todo le rebota. Solo el antibiótico.",
                W(0.6f, E(prefabs.CDifficile, data.CDifficile, 2), E(prefabs.Oxiuro, data.Oxiuro, 1, SpawnSide.Left)),
                W(1.0f, E(prefabs.CDifficile, data.CDifficile, 2), E(prefabs.Entamoeba, data.Entamoeba, 1, SpawnSide.Left)));
            cdiff.floorY = top;
            cdiff.transform.position = new Vector3(126f, top, 0f);
            Platform(132f, top + 2.6f, 3f);
            Platform(139f, top + 2.6f, 3f);
            Probiotic(154.5f, top);
            Ambush(156f, top + 3f, prefabs.CDifficile, data.CDifficile, 2, 0.5f, 7f, new Vector2(0f, 2f), false);
            Ambush(162f, top + 3f, prefabs.Oxiuro, data.Oxiuro, 3, 0.5f, 7f, new Vector2(0f, 2f), false);
            Tip(165f, "¡LIBÉRALAS!", "NODO: Una flora sana le deja poco espacio a C. difficile (resistencia a la colonización). Cada bacteria buena que liberes debilita a la colonia que viene adelante.", top);
            Platform(174f, top + 2.6f, 3f);

            // Minijefe: la colonia de C. difficile (arriba, en el transverso).
            Checkpoint(189f);
            Tip(190f, "C. DIFFICILE", "Una COLONIA de C. difficile: aparece cuando los antibióticos acaban con la flora buena y forma placas amarillas (pseudomembranas).", top, Signpost.Kind.Warning);
            Platform(200f, top + 2.6f, 2.6f);
            Platform(205f, top + 2.6f, 2.4f);
            CDifficileBoss colony = MiniBossAt<CDifficileBoss>("Minijefe_CDifficile", data.MiniCDifficile, 215f, top, 192f, 222f,
                "¡Colonia de C. difficile! Aprovecha cuando falta la flora buena. Sus placas amarillas detienen tus cápsulas: rómpelas. Antibiótico.",
                "¡Colonia vencida! Una flora sana ayuda a que C. difficile no vuelva a instalarse.");
            SetupUtils.SetRef(colony, "sporePrefab", prefabs.CDifficile);
            SetupUtils.SetRef(colony, "sporeData", data.CDifficile);

            // ---------- 4) Colon descendente: la bajada ----------
            Tip(223f, "¡BAJA!", "NODO: Colon descendente. El colon absorbe el agua: todo se vuelve LODO espeso. No te quedes parado.", top, Signpost.Kind.ArrowDown);
            Bolus(new Vector2(227.5f, top - 0.6f), new Vector2(227.5f, 1.2f), 2.2f, 0f);
            Bolus(new Vector2(233f, 1.2f), new Vector2(233f, top - 2f), 2.2f, 0.5f);
            Platform(230.5f, 11f, 2.4f);
            Platform(236f, 7f, 2.4f);
            Platform(240f, 3.5f, 2.4f);
            Mud(229f, 255f);
            Ulcer(238.5f);
            Ulcer(248f);

            // ---------- 4b) Sigmoide ----------
            Tip(257f, "SIGMOIDE", "NODO: El SIGMOIDE es la curva en S antes del recto: aquí se junta lo que vas a expulsar.");
            Haustra(262f);
            Platform(266f, 5f, 2.6f);
            Haustra(271f);
            Platform(275f, 6.4f, 2.6f);
            Platform(281f, 4f, 2.6f);
            EnemyAt(prefabs.Entamoeba, 269f, FloorY);
            Ambush(285f, FloorY + 0.3f, prefabs.Oxiuro, data.Oxiuro, 2, 1.2f, 0f, new Vector2(0f, 3f), false);

            // ---------- 5) Recto: nidos ----------
            Tip(290.1f, "RECTO", "NODO: Recto. Los oxiuros ponen sus huevos aquí: rómpelos antes de que salgan más.");
            foreach (float ex in new[] { 291.5f, 294f, 296.5f }) EnemyAt(prefabs.OxiuroHuevo, ex, FloorY);
            Arena("Arena_3_Nidos", 302.5f, 18f, "Nidos de oxiuros: los huevos se abren si los dejas. Antiparasitario.",
                W(0.6f, E(prefabs.Oxiuro, data.Oxiuro, 3)),
                W(1.0f, E(prefabs.Entamoeba, data.Entamoeba, 1), E(prefabs.Oxiuro, data.Oxiuro, 2, SpawnSide.Both)),
                W(1.0f, E(prefabs.OxiuroHuevo, data.OxiuroHuevo, 2), E(prefabs.Oxiuro, data.Oxiuro, 2, SpawnSide.Left)));
            Haustra(320.5f);

            // ---------- 5b) De noche: el élite oxiuro hembra ----------
            Checkpoint(323f);
            Tip(324f, "NOCHE", "NODO: De noche, la hembra del oxiuro baja hasta la salida del recto a poner sus huevos (por eso da comezón en la noche).", FloorY, Signpost.Kind.Warning);
            Platform(334f, 2.6f, 2.6f);
            Platform(342f, 3.6f, 2.4f);
            Platform(350f, 2.6f, 2.6f);
            Haustra(358f);
            EliteEnemy pinworm = EliteAt(prefabs.Oxiuro, data.EliteOxiuro, EliteKind.Oxiuro, 346f, FloorY, new Color(0.85f, 0.9f, 1f),
                "¡Cuidado! La hembra del oxiuro sale de NOCHE a poner huevos pegajosos. ¡Rómpelos antes de que eclosionen!",
                326f, 364f);
            if (pinworm != null)
            {
                SetupUtils.SetRef(pinworm, "spawnPrefab", prefabs.OxiuroHuevo);
                SetupUtils.SetRef(pinworm, "spawnData", data.OxiuroHuevo);
            }

            // ---------- 6) Pelea final: la lombriz. Abajo de la mitad de vida, oleadas de "movimiento de masa": hay que subirse. ----------
            Arena("Arena_4_LombrizFinal", 371f, 24f, null,
                W(1.0f, E(prefabs.LombrizGrueso, data.Lombriz, 1)));
            Platform(375.5f, 2.8f, 3f);
            Platform(380f, 3.4f, 2.2f);
            Platform(384.5f, 2.8f, 3f);
            Haustra(374f);
            Haustra(386f);
            MassWaveIn(368f, 392f);
        }

        // ---------- Élites y minijefes (sistema digestivo, figuras básicas) ----------

        /// <summary>
        /// ÉLITE: el prefab del patógeno común con su EnemyData de élite (más vida), un poco más grande y con
        /// EliteEnemy (sello de color, aviso, habilidad y premio). 'leashFrom..leashTo' = zona del encuentro.
        /// </summary>
        private EliteEnemy EliteAt(EnemyHealth prefab, EnemyData eliteData, EliteKind kind, float x, float groundY, Color color,
            string intro, float leashFrom, float leashTo, float scale = 1.35f)
        {
            if (prefab == null || eliteData == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject);
            go.transform.SetParent(environment, true);
            go.transform.position = new Vector3(x, groundY, 0f);
            go.name = "Elite_" + kind;
            var health = go.GetComponent<EnemyHealth>();
            SetupUtils.SetRef(health, "data", eliteData);
            var brain = go.GetComponent<EnemyBrain>();
            if (brain != null) SetupUtils.SetRef(brain, "data", eliteData);
            Transform visual = go.transform.Find("Visual");
            if (visual != null) visual.localScale *= scale;
            var hurt = go.GetComponent<HealingKnight.Gameplay.Combat.Hurtbox>();
            if (hurt != null)
            {
                var so = new SerializedObject(hurt);
                SerializedProperty off = so.FindProperty("offset"), size = so.FindProperty("size");
                if (off != null) off.vector2Value *= scale;
                if (size != null) size.vector2Value *= scale;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            var elite = go.AddComponent<EliteEnemy>();
            elite.Configure(kind, color, intro, groundY, leashFrom, leashTo);
            EditorUtility.SetDirty(elite);
            return elite;
        }

        /// <summary>MINIJEFE: objeto nuevo con EnemyHealth + Hurtbox + su script (dibuja su arte al empezar el juego).</summary>
        private T MiniBossAt<T>(string name, EnemyData bossData, float x, float floorY, float arenaFrom, float arenaTo,
            string intro, string defeat) where T : MiniBossBase
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(x, floorY, 0f);
            var health = go.AddComponent<EnemyHealth>();
            SetupUtils.SetRef(health, "data", bossData);
            SetupUtils.SetRef(health, "effectivenessTable", data.Table);
            go.AddComponent<HealingKnight.Gameplay.Combat.Hurtbox>();
            T boss = go.AddComponent<T>();
            boss.Configure(arenaFrom, arenaTo, floorY);
            SetupUtils.SetString(boss, "introMessage", intro);
            SetupUtils.SetString(boss, "defeatMessage", defeat);
            EditorUtility.SetDirty(boss);
            return boss;
        }

        // ---------- Elementos del Intestino grueso (rediseño) ----------

        private const string LargeIntestineArt = "Assets/_Project/Art/Grueso";

        /// <summary>Bloque de tejido sólido (con colisión) de 'fromX' a 'toX' con el piso arriba en 'topY' (el colon transverso).</summary>
        private void SolidBlock(float fromX, float toX, float topY)
        {
            float width = toX - fromX;
            float height = topY - FloorY + 6f;
            var go = new GameObject("BloqueTejido");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(fromX + width * 0.5f, topY, 0f);
            go.layer = PhysicsLayers.Ground;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, height);
            box.offset = new Vector2(0f, -height * 0.5f);
            if (tissueFloor != null) TissueGround(go.transform, width, height, Color.white, true);
            else SetupUtils.SpriteChild(go.transform, "Bloque", PlaceholderArt.Square, new Color(0.5f, 0.2f, 0.2f), new Vector3(0f, -height, 0f), new Vector2(width, height), -99);
        }

        private void Haustra(float x)
        {
            var go = new GameObject("Haustra");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(x, FloorY, 0f);
            go.AddComponent<HaustraPouch>().Configure(2.6f, PrefabSetup.ArtByWidth($"{LargeIntestineArt}/Haustra.png", 2.9f, new Vector2(0.5f, 0.05f)), 1.2f);
        }

        private RisingFlood Flood(float fromX, float toX, float topY, float speed)
        {
            var go = new GameObject("LiquidoQueSube");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3((fromX + toX) * 0.5f, FloorY - 0.3f, 0f);
            RisingFlood flood = go.AddComponent<RisingFlood>();
            flood.Configure(fromX, toX, topY, speed);
            return flood;
        }

        private void Mud(float fromX, float toX)
        {
            var go = new GameObject("Lodo");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3((fromX + toX) * 0.5f, FloorY, 0f);
            go.AddComponent<MudZone>().Configure(toX - fromX);
        }

        private void Bolus(Vector2 from, Vector2 to, float speed, float phase)
        {
            var go = new GameObject("Bolo");
            go.transform.SetParent(environment, false);
            go.transform.position = from;
            go.AddComponent<MovingPlatform>().Configure(from, to, speed, phase, 2.6f, PrefabSetup.ArtByWidth($"{LargeIntestineArt}/Bolo.png", 2.8f));
        }

        private void Ulcer(float x)
        {
            var go = new GameObject("Ulcera");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(x, FloorY, 0f);
            go.AddComponent<EnemyNest>().Configure(prefabs.Entamoeba, data.Entamoeba, 7f, 1, PrefabSetup.ArtByWidth($"{LargeIntestineArt}/Ulcera.png", 2.2f, new Vector2(0.5f, 0.2f)));
        }

        private void FloraAt(float x, float groundY) => EnemyAt(prefabs.Flora, x, groundY);

        /// <summary>Pone un enemigo (o la flora) fijo en la escena, fuera de las arenas.</summary>
        private void EnemyAt(EnemyHealth prefab, float x, float groundY)
        {
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject);
            go.transform.SetParent(environment, true);
            go.transform.position = new Vector3(x, groundY, 0f);
        }

        /// <summary>Probióticos: la botella de yogur hundida en el moco del PISO (groundY) con sus lactobacilos alrededor.</summary>
        private void Probiotic(float x, float groundY)
        {
            var go = new GameObject("Probiotico");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(x, groundY, 0f);
            GameObject art = SetupUtils.Child(go.transform, "Dibujo", new Vector3(0f, -0.12f, 0f));   // un poco hundida
            Sprite pic = PrefabSetup.ArtByWidth($"{LargeIntestineArt}/Probiotico.png", 0.75f, new Vector2(0.5f, 0.02f));
            if (pic != null) SetupUtils.SpriteChild(art.transform, "Frasco", pic, Color.white, Vector3.zero, Vector2.one, 21);
            else
            {
                SetupUtils.SpriteChild(art.transform, "Contorno", PlaceholderArt.SquareCentered, new Color(0.1f, 0.2f, 0.1f), new Vector3(0f, 0.43f, 0f), new Vector2(0.62f, 0.86f), 20);
                SetupUtils.SpriteChild(art.transform, "Frasco", PlaceholderArt.SquareCentered, new Color(0.95f, 0.97f, 1f), new Vector3(0f, 0.43f, 0f), new Vector2(0.52f, 0.76f), 21);
                SetupUtils.SpriteChild(art.transform, "Etiqueta", PlaceholderArt.SquareCentered, new Color(0.45f, 0.85f, 0.5f), new Vector3(0f, 0.38f, 0f), new Vector2(0.52f, 0.3f), 22);
                SetupUtils.SpriteChild(art.transform, "Tapa", PlaceholderArt.SquareCentered, new Color(0.3f, 0.65f, 0.35f), new Vector3(0f, 0.85f, 0f), new Vector2(0.56f, 0.14f), 22);
            }
            go.AddComponent<ProbioticPickup>().Configure(art.transform);
        }

        /// <summary>Premio del apéndice secreto: vida y bombas (el apéndice tiene tejido de defensa).</summary>
        /// <summary>El apéndice: un saquito pegado al tejido, ENCIMA de la plataforma (groundY), que late. No flota.</summary>
        private void AppendixReward(float x, float groundY)
        {
            var go = new GameObject("Apendice");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(x, groundY, 0f);
            GameObject art = SetupUtils.Child(go.transform, "Dibujo", new Vector3(0f, -0.1f, 0f));
            Sprite pic = PrefabSetup.ArtByWidth($"{LargeIntestineArt}/Apendice.png", 1.2f, new Vector2(0.5f, 0.05f));
            if (pic != null) SetupUtils.SpriteChild(art.transform, "Ganglio", pic, Color.white, Vector3.zero, Vector2.one, 21);
            else
            {
                SetupUtils.SpriteChild(art.transform, "Contorno", PlaceholderArt.Circle, new Color(0.2f, 0.08f, 0.25f), new Vector3(0f, 0.45f, 0f), new Vector2(0.9f, 0.9f), 20);
                SetupUtils.SpriteChild(art.transform, "Ganglio", PlaceholderArt.Circle, new Color(0.8f, 0.65f, 1f), new Vector3(0f, 0.45f, 0f), new Vector2(0.78f, 0.78f), 21);
                SetupUtils.SpriteChild(art.transform, "Brillo", PlaceholderArt.Circle, Color.white, new Vector3(-0.15f, 0.6f, 0f), new Vector2(0.2f, 0.12f), 22);
            }
            var pickup = go.AddComponent<HealPickup>();
            pickup.Configure(art.transform, 25f, 3,
                "NODO: ¡Encontraste el APÉNDICE! Tiene tejido de defensa (linfocitos). +Vida y +3 bombas.");
            SetupUtils.SetBool(pickup, "floats", false);
        }

        private void MassWaveIn(float fromX, float toX)
        {
            var go = new GameObject("MovimientoDeMasa");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(fromX, FloorY, 0f);
            go.AddComponent<MassWave>().Configure(fromX, toX);
        }

        /// <summary>
        /// Mundo secreto: adelanto de una idea para después (un planeta vivo invadido por patógenos alienígenas).
        /// NO está en el juego: no aparece en el mapa ni en la compilación. Solo se abre desde el editor:
        /// Healing Knight → Abrir escena → Extra · Mundo secreto (prueba). Es una arena corta con enemigos que ya existen.
        /// </summary>
        private void BuildMundoSecreto()
        {
            BuildLevelBase(60f, new LevelStyle
            {
                // Planeta vivo: cielo verde azulado profundo, suelo de cristal lila que brilla en turquesa.
                background = new Color(0.02f, 0.08f, 0.09f),
                wall = new Color(0.16f, 0.1f, 0.3f),
                floor = new Color(0.3f, 0.2f, 0.5f),
                floorEdge = new Color(0.35f, 1f, 0.85f),
                blob = new Color(0.25f, 0.9f, 0.7f, 0.3f),
                decor = Decor.Rings,
                glow = new Color(0.35f, 1f, 0.85f, 1f)
            }, "¿?¿?¿? Esto no es un cuerpo... es un PLANETA VIVO. Unos patógenos que no son de aquí lo están invadiendo. (Próximamente.)");

            Platform(6f, 2.4f, 2.6f);
            Arena("Arena_Invasores", 12f, 20f, "Patógenos alienígenas: se parecen a los que ya conoces... pero vienen de otro mundo.",
                W(0.8f, E(prefabs.Rotavirus, data.Rotavirus, 2), E(prefabs.Polen, data.Polen, 2, SpawnSide.Left)),
                W(1.0f, E(prefabs.Herpes, data.Herpes, 1), E(prefabs.Neumococo, data.Neumococo, 3, SpawnSide.Both)));
            Platform(16f, 3.6f, 2.6f);
            Platform(24f, 2.4f, 2.6f);
            SetMessage("Fin del adelanto. Gracias por encontrar el diente.", 40f);
        }

        // ---------- Niveles del Sistema Respiratorio (GDD: avance por bronquiolos, mucosidad e inflamación) ----------
        // Paleta del arte de referencia: tejido violeta oscuro, bordes cian que brillan, alvéolos lila translúcidos,
        // mucosidad amarillo verdosa e inflamación roja.

        private static readonly Color RespGlow = new Color(0.45f, 0.95f, 1f, 1f);

        private void BuildNariz()
        {
            // Rediseño (230 u): cañones de moco de la mucosa, el ESTORNUDO (barra de comezón + pelos nasales)
            // y dos arenas. Ver LEEME "Nariz".
            BuildLevelBase(230f + NarizExtra, new LevelStyle
            {
                background = new Color(0.09f, 0.03f, 0.11f),
                wall = new Color(0.36f, 0.14f, 0.34f),
                floor = new Color(0.48f, 0.2f, 0.42f),
                floorEdge = RespGlow,
                blob = new Color(0.7f, 0.32f, 0.58f, 0.35f),
                decor = Decor.Blobs,
                glow = RespGlow,
                cilia = true,
                backdrop = "Fondo_Nariz",    // pintura estilo caricatura (cornetes, pelos y moco)
                tissue = "Nariz",            // tejido ciruela-magenta
                pitLiquid = new Color(1f, 1f, 1f, 1f), // los huecos llevan líquido animado: moco
                liquidDeep = new Color(0.42f, 0.5f, 0.12f, 0.95f),
                liquidSurface = new Color(0.8f, 0.88f, 0.36f, 0.85f),
                liquidOutline = new Color(0.22f, 0.26f, 0.06f, 1f),
                liquidCrest = new Color(0.95f, 1f, 0.7f, 0.95f)
            }, "NODO: Sistema respiratorio. Entraste por la nariz. Tu cápsula regional ahora es el MUCOLÍTICO.",
                new Vector2(33f, 3f), new Vector2(63f, 3f), new Vector2(100f, 3.5f), new Vector2(112f, 4f), new Vector2(152f, 3f));

            Platform(1f, 2.2f, 3f);

            // Arena 1: virus del resfriado y polen.
            Arena("Arena_1_Resfriado", 8f, 18f,
                "Rinovirus (resfriado): no hay antiviral para él, los medicamentos le hacen poco y se cura solo con el tiempo. El polen te persigue con el aire: Antihistamínico.",
                W(0.8f, E(prefabs.Rinovirus, data.Rinovirus, 1), E(prefabs.Polen, data.Polen, 2)),
                W(1.0f, E(prefabs.Rinovirus, data.Rinovirus, 2), E(prefabs.Polen, data.Polen, 2, SpawnSide.Left)));
            Platform(10f, 2.4f, 2.6f);
            Platform(15.5f, 3.8f, 2.6f);
            Platform(21f, 2.4f, 2.6f);

            // Cañones de moco: la mucosa te lanza bolas. Te frenan, pero las que caen se pegan y sirven de escalón.
            Tip(24f, "MOCO", "La mucosa lanza bolas de MOCO: si te pegan te frenan, pero las que caen se quedan pegadas un rato y sirven de plataforma. El mucolítico las disuelve.");
            MucusGland(30f, 2.6f, 0f);
            Platform(28f, 2.4f, 2.2f);
            MucusGland(38f, 2.8f, 1.2f);
            Platform(38.5f, 3.4f, 2.6f);
            Tip(41f, "MUCOSIDAD", "Mucosidad: tapa el paso y te frena si la tocas. Dispárale MUCOLÍTICO (el antihistamínico también sirve, pero menos).");
            Block(44f, true);
            Checkpoint(46f);

            // EL ESTORNUDO: el polen irrita la nariz y llena la barra; al llenarse, ¡ACHÚ! y el aire te avienta atrás.
            Tip(47f, "¡COMEZÓN!", "¡El polen irrita la nariz! Mira la barra de COMEZÓN: cuando se llene vas a estornudar y el aire te avienta hacia atrás. Agárrate de los PELOS NASALES o escóndete tras un cornete. Matar polen la llena más lento.", FloorY, Signpost.Kind.Warning);
            Sneeze(47f, 94f);
            NasalHairAt(52f);
            EnemyAt(prefabs.Polen, 56f, FloorY + 2.5f);
            NasalHairAt(60f);
            Platform(64.5f, 2.6f, 1.6f);          // escalón sobre el hueco: si estornuda aquí... ¡cuidado!
            NasalHairAt(68.5f);
            Turbinate(73.5f, 2.6f, 1.4f);         // cornete: escóndete a su izquierda
            EnemyAt(prefabs.Polen, 70f, FloorY + 3f);

            // Arena 2 dentro del estornudo: mucho polen = mucha comezón.
            Arena("Arena_2_Polen", 79f, 15f, "¡Nube de polen! Cada uno vivo llena más rápido la comezón. Antihistamínico y agárrate de los pelos.",
                W(0.6f, E(prefabs.Polen, data.Polen, 3), E(prefabs.Rinovirus, data.Rinovirus, 1)),
                W(1.0f, E(prefabs.Polen, data.Polen, 3, SpawnSide.Both)));
            NasalHairAt(80f);
            NasalHairAt(87.5f);
            Platform(83.5f, 3f, 2.6f);
            Checkpoint(95f);

            // Moco en el camino: bolas que caen y huecos (úsalas de escalón si te sirven).
            MucusGland(104f, 2.4f, 0.4f);
            Platform(106.5f, 2.6f, 2.2f);
            MucusGland(110f, 2.6f, 1.6f, 1);
            Platform(114f, 2.6f, 1.6f);
            O2(108f, 5f);

            // Arena 3: estafilococos con cañones de moco disparando a todos lados.
            BlockedArena("Arena_3_Estafilococo", 120f, 24f,
                "S. aureus: racimo de cocos; al romperlo se separa en cocos sueltos. Antibiótico. Cuidado con el moco de las glándulas.", true,
                W(0.6f, E(prefabs.SAureus, data.SAureus, 3)),
                W(1.0f, E(prefabs.SAureus, data.SAureus, 2, SpawnSide.Left), E(prefabs.Polen, data.Polen, 2), E(prefabs.Rinovirus, data.Rinovirus, 1)),
                W(1.0f, E(prefabs.SAureus, data.SAureus, 2, SpawnSide.Both), E(prefabs.Polen, data.Polen, 2)));
            MucusGland(125f, 3f, 0f, 1);
            MucusGland(134f, 3f, 1.5f);
            Platform(123f, 2.4f, 2.6f);
            Platform(129.5f, 3.8f, 2.6f);
            Platform(136f, 2.4f, 2.6f);
            Checkpoint(143f);

            // Recta final: el último estornudo, más polen.
            Sign(Signpost.Kind.Warning, 144.6f, FloorY, "¡ESTORNUDO!");
            Sneeze(145f, 166f);
            NasalHairAt(148f);
            EnemyAt(prefabs.Polen, 151f, FloorY + 2.5f);
            Platform(153.5f, 2.6f, 1.6f);
            NasalHairAt(157f);
            EnemyAt(prefabs.Polen, 160f, FloorY + 3f);
            NasalHairAt(162.5f);
            Checkpoint(167f);

            // SENO MAXILAR (sinusitis): la cueva de aire junto a la nariz se tapa y se llena de moco que SUBE.
            // Trepa en zigzag hasta la orilla de arriba antes de que te alcance.
            Tip(168f, "SINUSITIS", "Seno MAXILAR: una cueva de aire junto a la nariz. Si se tapa, se llena de MOCO (sinusitis). ¡Trepa antes de que te alcance!", FloorY, Signpost.Kind.ArrowUp);
            const float sinusTop = 13f;
            RisingFlood mucus = Flood(170f, 184f, sinusTop - 0.5f, 0.55f);
            SetupUtils.SetString(mucus, "message", "¡El moco llena el seno! Trepa rápido.");
            SetupUtils.SetColor(mucus, "deep", new Color(0.42f, 0.5f, 0.12f, 0.92f));
            SetupUtils.SetColor(mucus, "surface", new Color(0.78f, 0.86f, 0.34f, 0.9f));
            SetupUtils.SetColor(mucus, "outline", new Color(0.22f, 0.26f, 0.06f, 1f));
            Platform(173f, 2.4f, 2.8f);
            Platform(177.5f, 4.7f, 2.8f);
            Platform(173.5f, 7f, 2.8f);
            Platform(178f, 9.3f, 2.8f);
            Platform(174f, 11.6f, 2.8f);
            Platform(180f, 13f, 2.4f);
            Ambush(177.5f, 5f, prefabs.Rinovirus, data.Rinovirus, 1, 1.2f, 0f, new Vector2(0f, 3f), false);
            SolidBlock(184f, 200f, sinusTop);
            O2(187.5f, sinusTop + 2.2f);
            EnemyAt(prefabs.SAureus, 191f, sinusTop);
            EnemyAt(prefabs.Polen, 195f, sinusTop + 2.5f);
            Checkpoint(201f);
            NarizBody(201f);   // tramo nuevo: élite y minijefe (lo que sigue se recorre NarizExtra)

            // Arena final: el seno destapado suelta lo que tenía adentro.
            Arena("Arena_4_Senos", 203f + NarizExtra, 14f, "¡Lo que tapaba el seno! S. aureus: Antibiótico. Polen: Antihistamínico.",
                W(0.6f, E(prefabs.SAureus, data.SAureus, 2), E(prefabs.Rinovirus, data.Rinovirus, 1, SpawnSide.Left)),
                W(1.0f, E(prefabs.Polen, data.Polen, 3, SpawnSide.Both), E(prefabs.SAureus, data.SAureus, 1)),
                W(1.0f, E(prefabs.RinovirusJefe, data.RinovirusJefe, 1)));
            Platform(206f + NarizExtra, 2.4f, 2.4f);
            Platform(211f + NarizExtra, 3.6f, 2.4f);
        }

        private void BuildTraquea()
        {
            // Rediseño (215 u): epiglotis, escalera de cilios, la TOS (anillos de cartílago), corrientes de aire
            // y el jefe: la reina de la tos ferina. Ver LEEME "Tráquea".
            BuildLevelBase(215f + TraqueaExtra, new LevelStyle
            {
                background = new Color(0.06f, 0.04f, 0.13f),
                wall = new Color(0.28f, 0.2f, 0.46f),
                floor = new Color(0.4f, 0.28f, 0.58f),
                floorEdge = RespGlow,
                blob = new Color(0.6f, 0.52f, 0.85f, 0.3f), // anillos de cartílago
                decor = Decor.Rings,
                glow = RespGlow,
                cilia = true,
                backdrop = "Fondo_Traquea",  // pintura estilo caricatura (anillos de cartílago y cilios)
                tissue = "Traquea",          // tejido índigo-violeta
                pitLiquid = new Color(1f, 1f, 1f, 1f), // huecos con moco claro azulado
                liquidDeep = new Color(0.2f, 0.32f, 0.55f, 0.95f),
                liquidSurface = new Color(0.55f, 0.82f, 0.95f, 0.8f),
                liquidOutline = new Color(0.1f, 0.14f, 0.32f, 1f),
                liquidCrest = new Color(0.85f, 0.97f, 1f, 0.95f)
            }, "NODO: Tráquea. Detectamos tos ferina: Bordetella pertussis. Antibiótico.",
                new Vector2(66f, 3f), new Vector2(81f, 3.5f), new Vector2(100f, 4.5f));

            Arena("Arena_1_TosFerina", 8f, 18f, "B. pertussis (tos ferina): se infla y tose tres veces; cada tos te empuja. Antibiótico.",
                W(0.6f, E(prefabs.Pertussis, data.Pertussis, 2)),
                W(1.0f, E(prefabs.Pertussis, data.Pertussis, 2, SpawnSide.Both), E(prefabs.Rinovirus, data.Rinovirus, 1)));
            Platform(11f, 2.4f, 2.6f);
            Platform(18f, 2.4f, 2.6f);

            // Epiglotis: se cierra cada vez que tragas.
            Tip(22f, "EPIGLOTIS", "La EPIGLOTIS es una tapita que cierra la tráquea cada vez que tragas, para que la comida no se vaya a los pulmones. Pasa cuando esté abierta.");
            Epiglottis(25.5f, 2.4f, 2f, 0f);

            // Escalera de cilios: el piso te empuja hacia atrás y rueda moco hacia ti.
            Tip(27f, "CILIOS", "Los CILIOS barren el moco hacia la garganta: en el piso te empujan HACIA ATRÁS y te mandan bolas de moco. Sáltalas, ve por arriba o disuélvelas con Mucolítico.");
            Cilia(28f, 52f, 3.2f, 2.2f);
            Platform(31f, 2.2f, 2.2f);
            Platform(36.5f, 3.6f, 2.2f);
            Platform(42f, 2.2f, 2.2f);
            Platform(47.5f, 3.4f, 2.2f);
            Checkpoint(53f);

            Tip(53f, "INFLAMACIÓN", "Inflamación: el tejido hinchado cierra el paso. Dispárale ANTIINFLAMATORIO hasta que se contraiga.");
            Block(56f, false);

            // LA TOS: cada cierto tiempo te avienta hacia atrás; cúbrete bajo los anillos de cartílago.
            Cough(58f, 92f, 6f);
            Sign(Signpost.Kind.Warning, 58.2f, FloorY, "¡TOS!");
            CartilageRing(61f);
            CartilageRing(70f);
            EnemyAt(prefabs.Pertussis, 75f, FloorY + 2f);
            CartilageRing(78.5f);
            Platform(82.75f, 2.4f, 1.4f);
            CartilageRing(88f);
            // Secreto: una corriente escondida junto al anillo te sube a la GARGANTA (entrada a las Amígdalas).
            Vent(89.8f, 8.2f, 3.2f, 0.8f);
            Platform(90.6f, 7.4f, 2.2f);
            Sign(Signpost.Kind.Secret, 88.6f, FloorY, "?");   // pista: algo hay arriba
            SecretEntrance(90.6f, 8.5f, data.RespiratorioAmigdalas, "respiratorio_amigdalas",
                "¡Un pasaje hacia arriba, a la GARGANTA! Ahí están las amígdalas.",
                "De vuelta a las amígdalas: trae antígenos.", false);
            Checkpoint(92f);

            // Corrientes de aire hacia arriba: te lanzan a la ruta alta sobre el hueco grande.
            Tip(93f, "¡AIRE!", "Corrientes de AIRE: cuando soplen, párate encima y te lanzan muy alto.", FloorY, Signpost.Kind.ArrowUp);
            Vent(95.5f, 6.5f, 3f, 0f);
            Platform(98.5f, 6.2f, 3f);
            Platform(103.5f, 4.6f, 2.4f);
            Vent(108f, 6.5f, 3f, 1.5f);
            O2(108f, 8f);

            // Arena 2: influenza y tos ferina.
            BlockedArena("Arena_2_Bronquio", 115f, 22f,
                "Influenza: flota alto y se lanza en picada con sus espículas. Antiviral. Al final, mucosidad: Mucolítico.", true,
                W(0.6f, E(prefabs.Pertussis, data.Pertussis, 3)),
                W(1.0f, E(prefabs.Influenza, data.Influenza, 1), E(prefabs.Pertussis, data.Pertussis, 2, SpawnSide.Left)),
                W(1.0f, E(prefabs.Influenza, data.Influenza, 2), E(prefabs.Polen, data.Polen, 2, SpawnSide.Both)));
            Platform(118f, 2.4f, 2.6f);
            Platform(123f, 3.8f, 2.6f);
            Platform(128f, 2.4f, 2.6f);
            Checkpoint(135f);

            // La CARINA: la tráquea se divide en los dos bronquios. Dos rutas que se juntan al final:
            //  - arriba (bronquio derecho): una corriente te sube a una fila de repisas con influenza volando y O2;
            //  - abajo (bronquio izquierdo): cilios que te empujan atrás y te ruedan moco, tos ferina y anillos.
            Tip(136.5f, "CARINA", "La CARINA: aquí la tráquea se divide en dos BRONQUIOS, uno para cada pulmón. Arriba: corrientes de aire. Abajo: cilios. ¡Escoge!");
            Vent(139.5f, 7f, 3f, 0f);
            foreach (float px in new[] { 143f, 147.5f, 152f, 156.5f, 161f, 165.5f, 170f, 174.5f })
                Platform(px, px % 9f < 4.5f ? 6.6f : 7.4f, 2.4f);
            EnemyAt(prefabs.Influenza, 150f, FloorY + 9.5f);
            EnemyAt(prefabs.Influenza, 163f, FloorY + 9.5f);
            O2(156.5f, 8.8f);
            O2(170f, 8.8f);
            Cilia(141f, 176f, 3.2f, 2.4f);
            CartilageRing(146f);
            EnemyAt(prefabs.Pertussis, 151f, FloorY);
            CartilageRing(157f);
            EnemyAt(prefabs.Pertussis, 163f, FloorY);
            Platform(167.5f, 2.2f, 2.2f);
            CartilageRing(171f);
            Checkpoint(179f);
            TraqueaBody(179f);   // tramo nuevo: élite y minijefe (lo que sigue se recorre TraqueaExtra)

            // Jefe: la reina de la tos ferina. Sus toses mandan ondas por el piso: salta.
            Arena("Arena_Reina", 185f + TraqueaExtra, 26f, null,
                W(1.2f, E(prefabs.TosFerinaReina, data.TosFerinaReina, 1)));
            Platform(188f + TraqueaExtra, 2.4f, 2.6f);
            Platform(195f + TraqueaExtra, 3.8f, 2.6f);
            Platform(202f + TraqueaExtra, 2.4f, 2.6f);
        }

        private void BuildPulmones()
        {
            // Rediseño (202 u): todo el pulmón RESPIRA (inhala te jala, exhala te empuja), O₂ que cura y CO₂ que asfixia,
            // bronquiolos con dos rutas, la colmena y un paso fijo sobre el capilar al final. Ver LEEME "Pulmones".
            LevelManager manager = BuildLevelBase(202f + PulmonesExtra, new LevelStyle
            {
                background = new Color(0.05f, 0.05f, 0.15f),
                wall = new Color(0.26f, 0.19f, 0.44f),
                floor = new Color(0.36f, 0.25f, 0.54f),
                floorEdge = RespGlow,
                blob = new Color(0.85f, 0.7f, 0.95f, 0.28f), // alvéolos
                decor = Decor.Alveoli,
                glow = new Color(0.55f, 1f, 0.95f, 1f),
                cilia = true,
                backdrop = "Fondo_Pulmones", // pintura estilo caricatura (bronquiolos y alvéolos de noche)
                tissue = "Pulmones",         // tejido índigo con lavanda
                pitLiquid = new Color(1f, 1f, 1f, 1f), // huecos con líquido turquesa (edema)
                liquidDeep = new Color(0.08f, 0.32f, 0.4f, 0.95f),
                liquidSurface = new Color(0.4f, 0.9f, 0.9f, 0.8f),
                liquidOutline = new Color(0.04f, 0.14f, 0.2f, 1f),
                liquidCrest = new Color(0.8f, 1f, 0.98f, 0.95f)
            }, "NODO: Pulmones. La infección se asentó en los bronquiolos. Cada tramo está bloqueado: elimina al grupo y despeja el paso.",
                new Vector2(30f, 4f), new Vector2(45f, 4.5f), new Vector2(138f, 4.5f), new Vector2(147f, 4f), new Vector2(187.5f + PulmonesExtra, 8.5f));

            // Tramo 1
            BlockedArena("Tramo_1_Neumonia", 8f, 20f,
                "S. pneumoniae (neumonía): avanzan a saltos y te caen encima. Antibiótico.", true,
                W(0.6f, E(prefabs.Neumococo, data.Neumococo, 3)),
                W(1.0f, E(prefabs.Neumococo, data.Neumococo, 2, SpawnSide.Left), E(prefabs.Influenza, data.Influenza, 1)));
            Platform(10f, 2.4f, 2.6f);
            Platform(15.5f, 3.8f, 2.6f);
            Platform(20.5f, 2.4f, 2.6f);

            // Desde aquí el pulmón respira (sincronizado con los alvéolos).
            Tip(27f, "RESPIRA", "NODO: Todo el pulmón RESPIRA. Al INHALAR el aire te jala hacia adelante y los alvéolos se inflan (trampolines); al EXHALAR te empuja hacia atrás y se desinflan.");
            Breathing(26f, 186f);
            Alveolus(32f, 1.2f, 2f, 0f);
            Platform(35.8f, 4.4f, 2.4f);
            Alveolus(39.5f, 1.2f, 2f, 1.4f);
            Platform(43f, 4.6f, 2.4f);
            Alveolus(47.2f, 1.2f, 1.8f, 2.75f);
            Platform(51.2f, 4.2f, 2f);

            // Oxígeno y dióxido de carbono.
            Tip(55f, "O<sub>2</sub> y CO<sub>2</sub>", "Burbujas de O<sub>2</sub> (oxígeno): te curan. Nubes de CO<sub>2</sub> (el gas de desecho que exhalas): te asfixian si te quedas dentro.");
            O2(58f, 1.4f);
            CO2(62f, 1.5f);
            Platform(65f, 3.4f, 2.4f);
            O2(65f, 4.8f);
            CO2(69.5f, 3f);
            O2(73f, 1.4f);
            Checkpoint(75f);

            // Bronquiolos: el camino se divide. Arriba (difícil): oxígeno y una bomba. Abajo (fácil): CO₂ y bacterias.
            Tip(76.4f, "¿ARRIBA O ABAJO?", "Los bronquiolos se dividen: ARRIBA hay oxígeno y una bomba, pero hay que saltar bien; ABAJO es más fácil pero está lleno de CO<sub>2</sub>.");
            Alveolus(78f, 1.2f, 2f, 0f);
            Platform(82f, 4.6f, 2.6f);
            Platform(86.5f, 6.2f, 3f);
            Platform(91.5f, 6.6f, 3f);
            O2(91.5f, 8f);
            Platform(96.5f, 6.2f, 3f);
            Platform(101.5f, 6.6f, 3f);
            BombGift(101.5f, 7.6f, "+1 bomba: tomaste el bronquiolo de arriba.");
            Platform(106.5f, 5.4f, 3f);
            Platform(111f, 4f, 2.4f);
            CO2(89f, 1.3f);
            EnemyAt(prefabs.Neumococo, 93f, FloorY + 1f);
            CO2(98f, 1.3f);
            EnemyAt(prefabs.Neumococo, 102f, FloorY + 1f);
            CO2(105.5f, 1.3f);

            // Tramo 2
            BlockedArena("Tramo_2_Influenza", 118f, 20f,
                "Influenza en el aire y neumococos en el piso. Al final, inflamación: Antiinflamatorio.", false,
                W(0.6f, E(prefabs.Influenza, data.Influenza, 2)),
                W(1.0f, E(prefabs.Neumococo, data.Neumococo, 3, SpawnSide.Both), E(prefabs.Influenza, data.Influenza, 1)));
            Alveolus(120f, 2.4f, 2.4f);
            Alveolus(125f, 3.8f, 2.4f);
            Alveolus(130f, 2.4f, 2.4f);
            Checkpoint(136f);

            // Secuencia de timing sobre dos huecos.
            Alveolus(139.2f, 1.2f, 1.6f, 0f);
            Alveolus(141.6f, 1.2f, 1.6f, 2.75f);
            Platform(144.5f, 2.4f, 1.6f);
            Alveolus(149f, 1.2f, 2f, 1.4f);
            Platform(152.5f, 4.4f, 2.4f);
            O2(152.5f, 5.8f);

            // Tramo 3: arena de la colmena.
            BlockedArena("Tramo_3_Colmena", 160f, 28f, "NODO: Algo enorme se mueve arriba...", true,
                W(0.6f, E(prefabs.Neumococo, data.Neumococo, 4, SpawnSide.Both)),
                W(1.5f, E(prefabs.Colmena, data.Colmena, 1)));
            Alveolus(164f, 2.6f, 3f);
            Platform(169.5f, 4.2f, 3.4f);
            Alveolus(174f, 1.2f, 3f, 1f);
            Platform(179f, 4.2f, 3f);
            Checkpoint(185f);
            PulmonesBody(185f);   // tramo nuevo: dos élites y el minijefe (lo que sigue se recorre PulmonesExtra)

            // Paso fijo sobre el capilar hacia la salida.
            BloodPit(187.5f + PulmonesExtra, 8.5f);
            Platform(191.75f + PulmonesExtra, FloorY + 0.02f, 8.7f);

            SetupUtils.SetString(manager, "completeMessage",
                "NODO: Fórmula 2 enviada a Aurelis. Alerta: la infección avanza hacia el cerebro...");
            SetupUtils.SetFloat(manager, "completeDelay", 4.5f);
        }

        /// <summary>Alvéolo: plataforma de un solo sentido que se ve como racimo de burbujas.</summary>
        // ---------- Boca (rediseño) y niveles secretos: Amígdalas y Ojo ----------

        private const string MouthArt = "Assets/_Project/Art/Boca";
        private const string ThroatArt = "Assets/_Project/Art/Amigdalas";
        private const string EyeArt = "Assets/_Project/Art/Ojo";

        private void Floss() => Node("HiloDental", 0f, FloorY).AddComponent<FlossGrapple>();

        /// <summary>Gancho para el hilo dental colgado de un diente de arriba (y el diente de adorno).</summary>
        private void Hook(float x, float y)
        {
            GameObject go = Node("GanchoDiente", x, FloorY + y);
            go.AddComponent<FlossHook>().Configure(0f, true, 3.8f);
            go.AddComponent<ButtonPrompt>().Configure("herramienta", "Hilo dental", new Vector2(0f, -1.1f), 4.6f, ButtonPrompt.HideWhen.Swinging, signFont);
            Sprite tooth = PrefabSetup.ArtByWidth($"{MouthArt}/DienteArriba.png", 1.6f, new Vector2(0.5f, 0.05f));
            // El diente está plantado en la encía de arriba (no flota): un pedazo de encía baja del techo hasta su raíz.
            float toothTop = tooth != null ? -0.2f + tooth.bounds.size.y * 0.92f : 2.9f;
            if (mouthCeiling > 0f)
            {
                float from = toothTop - 0.45f, to = mouthCeiling - (FloorY + y) + 0.5f;
                if (to > from)
                {
                    VCapsule(go.transform, "EnciaContorno", GumLine, new Vector3(0f, (from + to) * 0.5f, 0f), 1.42f, to - from + 0.12f, -10);
                    VCapsule(go.transform, "Encia", GumColor, new Vector3(0f, (from + to) * 0.5f, 0f), 1.3f, to - from, -9);
                }
            }
            if (tooth != null) { SetupUtils.SpriteChild(go.transform, "Diente", tooth, Color.white, new Vector3(0f, -0.2f, 0f), Vector2.one, -8); return; }   // el aro del dibujo queda en el gancho
            Color line = new Color(0.3f, 0.2f, 0.22f), enamel = new Color(0.98f, 0.96f, 0.9f);
            SetupUtils.SpriteChild(go.transform, "Contorno", PlaceholderArt.SquareCentered, line, new Vector3(0f, 1.6f, 0f), new Vector2(1.5f, 2.6f), -9);
            SetupUtils.SpriteChild(go.transform, "Diente", PlaceholderArt.SquareCentered, enamel, new Vector3(0f, 1.6f, 0f), new Vector2(1.36f, 2.5f), -8);
            SetupUtils.SpriteChild(go.transform, "Punta", PlaceholderArt.Circle, enamel, new Vector3(0f, 0.35f, 0f), new Vector2(1.36f, 0.8f), -8);
            SetupUtils.SpriteChild(go.transform, "Brillo", PlaceholderArt.Circle, Color.white, new Vector3(-0.35f, 1.8f, 0f), new Vector2(0.25f, 0.9f), -7);
        }

        private void Molar(float x, float phase) =>
            Node("MuelaQueMastica", x, FloorY).AddComponent<ChewingMolar>().Configure(3f, 8f, 2.6f, phase,
                PrefabSetup.ArtByWidth($"{MouthArt}/Muela.png", 3.3f, new Vector2(0.5f, 0.02f)), GumColor);

        // ---------- Encía: el techo de la Boca (los dientes de arriba salen de ahí) ----------

        private static readonly Color GumColor = new Color(0.93f, 0.47f, 0.56f);
        private static readonly Color GumLine = new Color(0.45f, 0.14f, 0.22f);
        private float mouthCeiling;   // altura de la orilla de la encía de arriba (0 = no hay)

        /// <summary>Encía de arriba (techo sólido) de 'fromX' a 'toX', con su orilla en 'bottomY'.</summary>
        private void GumCeiling(float fromX, float toX, float bottomY)
        {
            mouthCeiling = bottomY;
            float width = toX - fromX;
            const float height = 8f;
            var go = new GameObject("EnciaDeArriba");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(fromX + width * 0.5f, bottomY, 0f);
            go.layer = PhysicsLayers.Ground;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, height);
            box.offset = new Vector2(0f, height * 0.5f);
            Color tint = new Color(1f, 0.82f, 0.86f);
            if (tissueFloor != null && tissueFill != null)
            {
                // El piso de tejido volteado: la orilla con poros queda hacia abajo.
                float strip = tissueFloor.bounds.size.y;
                SpriteRenderer edge = TiledChild(go.transform, "Orilla", tissueFloor, Vector3.zero, new Vector2(width, strip), 7, tint);
                edge.transform.localScale = new Vector3(1f, -1f, 1f);
                SpriteRenderer fill = TiledChild(go.transform, "Relleno", tissueFill, new Vector3(0f, strip - 0.01f, 0f), new Vector2(width, height - strip), 6, tint);
                fill.transform.localScale = new Vector3(1f, -1f, 1f);
            }
            else
            {
                SetupUtils.SpriteChild(go.transform, "Relleno", PlaceholderArt.SquareCentered, GumColor, new Vector3(0f, height * 0.5f, 0f), new Vector2(width, height), 6);
                SetupUtils.SpriteChild(go.transform, "Orilla", PlaceholderArt.SquareCentered, GumLine, new Vector3(0f, 0.08f, 0f), new Vector2(width, 0.16f), 7);
            }
        }

        /// <summary>Cápsula de relleno PARADA (la de PlaceholderArt es acostada y mide 1 × 0.5): redonda arriba y abajo.</summary>
        private static SpriteRenderer VCapsule(Transform parent, string name, Color color, Vector3 center, float width, float height, int order)
        {
            SpriteRenderer r = SetupUtils.SpriteChild(parent, name, PlaceholderArt.Capsule, color, center, new Vector2(height, width * 2f), order);
            r.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            return r;
        }

        /// <summary>Diente de abajo: sale de la encía del piso (o del charco de saliva) y se puede pisar. Sólido.</summary>
        private void ToothStep(float x, float topY, float width, float bottomY = FloorY)
        {
            float h = topY - bottomY + 0.6f;
            GameObject go = Node("DienteAbajo", x, bottomY - 0.6f);
            go.layer = PhysicsLayers.Ground;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width - 0.1f, h - 0.1f);
            box.offset = new Vector2(0f, h * 0.5f - 0.05f);
            Color line = new Color(0.3f, 0.2f, 0.22f), enamel = new Color(0.98f, 0.96f, 0.9f);
            VCapsule(go.transform, "Contorno", line, new Vector3(0f, h * 0.5f + 0.04f, 0f), width + 0.14f, h + 0.3f, -12);
            VCapsule(go.transform, "Esmalte", enamel, new Vector3(0f, h * 0.5f, 0f), width, h + 0.16f, -11);
            // Cúspides de la corona y brillo.
            for (int side = -1; side <= 1; side += 2)
                SetupUtils.SpriteChild(go.transform, "Cuspide", PlaceholderArt.Circle, new Color(0.92f, 0.89f, 0.82f), new Vector3(side * width * 0.22f, h - 0.12f, 0f), new Vector2(width * 0.34f, 0.22f), -10);
            VCapsule(go.transform, "Brillo", new Color(1f, 1f, 1f, 0.8f), new Vector3(-width * 0.28f, h * 0.55f, 0f), 0.18f, h * 0.45f, -10);
            // Encía en la base.
            SetupUtils.SpriteChild(go.transform, "EnciaContorno", PlaceholderArt.Circle, GumLine, new Vector3(0f, 0.62f, 0f), new Vector2(width + 1.1f, 1f), -9);
            SetupUtils.SpriteChild(go.transform, "Encia", PlaceholderArt.Circle, GumColor, new Vector3(0f, 0.6f, 0f), new Vector2(width + 0.95f, 0.86f), -8);
        }

        private void Tongue(float fromX, float toX, int segments)
        {
            float step = (toX - fromX) / segments;
            for (int i = 0; i < segments; i++)
            {
                float x = fromX + step * (i + 0.5f);
                GameObject go = Node("Lengua", x, FloorY + 0.6f);
                var p = go.AddComponent<MovingPlatform>();
                p.Configure(new Vector2(x, FloorY + 0.4f), new Vector2(x, FloorY + 2.6f), 1.6f, (i * 0.25f) % 1f, step - 0.4f, null);
                p.SetStyle(MovingPlatform.Style.Tongue);
            }
        }

        /// <summary>
        /// Torre de sarro entre dientes (PlaqueWall). Con 'animateHeads', sus tres cabezas salen por turnos, escupen sarro y
        /// se arrancan con el hilo: necesita unas 11 u de piso libre enfrente (para esquivar, engancharlas y salir
        /// disparado hacia atrás con cada jalón sin caerte a un hueco).
        /// </summary>
        private void Plaque(float x, bool animateHeads = false)
        {
            var wall = Node("PlacaEntreDientes", x, FloorY).AddComponent<PlaqueWall>();
            wall.Configure(9f, PrefabSetup.ArtByWidth($"{MouthArt}/Placa.png", 2.5f));
            if (!animateHeads) return;

            Sprite[] holes = PlaqueSprites("PlacaCavidades"), emerge = PlaqueSprites("PlacaSalida"), attack = PlaqueSprites("PlacaAtaque");
            Sprite[] pull = PlaqueSprites("PlacaJalon");
            Sprite chunk = pull.FirstOrDefault(sprite => sprite.name == "TrozoSarro");
            pull = pull.Where(sprite => sprite != chunk).ToArray();
            // PlaqueWall usa los cuadros 0-7 al salir, el 11 del ataque y los 0-6 del jalón: si la hoja no está o le faltan,
            // queda la placa de siempre (un solo jalón) en vez de tronar al armar la escena.
            if (holes.Length != 1 || emerge.Length < 8 || attack.Length < 12 || pull.Length < 7 || chunk == null)
            {
                Debug.LogWarning("Boca: faltan cuadros de las cabezas de la placa (PlacaCavidades, PlacaSalida, PlacaAtaque, PlacaJalon). Queda la placa normal.");
                return;
            }
            wall.ConfigureEncounter(holes[0], emerge, attack, pull, chunk, prefabs.EnemyProjectile);
        }

        private static Sprite[] PlaqueSprites(string name) =>
            AssetDatabase.LoadAllAssetsAtPath($"{MouthArt}/{name}.png").OfType<Sprite>().OrderBy(sprite => sprite.name).ToArray();

        private void Sugar(float fromX, float toX) =>
            Node("LluviaDeAzucar", fromX, FloorY).AddComponent<SugarRain>().Configure(fromX, toX, FloorY + 9f, 1.4f, data.SMutans,
                PrefabSetup.ArtByWidth($"{MouthArt}/Dulce.png", 0.7f));

        private void Saliva(float fromX, float toX, float period) =>
            Node("OlaDeSaliva", fromX, FloorY).AddComponent<SalivaWave>().Configure(fromX, toX, period);

        /// <summary>Entrada a un nivel secreto (como el diente del Estómago): al tocarla lo desbloquea en el mapa (no te lleva).</summary>
        private void SecretEntrance(float x, float y, LevelData target, string secretId, string first, string again, bool eye)
        {
            GameObject go = Node(eye ? "NervioOptico" : "HaciaLasAmigdalas", x, FloorY + y);
            var entrance = go.AddComponent<SecretTooth>();
            GameObject visual = SetupUtils.Child(go.transform, "Dibujo", Vector3.zero);
            Color line = new Color(0.12f, 0.05f, 0.15f);
            if (eye)
            {
                SetupUtils.SpriteChild(visual.transform, "Aura", PlaceholderArt.Circle, new Color(1f, 0.95f, 0.6f, 0.35f), Vector3.zero, new Vector2(1.8f, 1.8f), 19);
                SetupUtils.SpriteChild(visual.transform, "Contorno", PlaceholderArt.Circle, line, Vector3.zero, new Vector2(1.2f, 0.85f), 20);
                SetupUtils.SpriteChild(visual.transform, "Blanco", PlaceholderArt.Circle, Color.white, Vector3.zero, new Vector2(1.08f, 0.74f), 21);
                SetupUtils.SpriteChild(visual.transform, "Iris", PlaceholderArt.Circle, new Color(0.3f, 0.65f, 1f), Vector3.zero, new Vector2(0.5f, 0.5f), 22);
                SetupUtils.SpriteChild(visual.transform, "Pupila", PlaceholderArt.Circle, line, Vector3.zero, new Vector2(0.24f, 0.24f), 23);
                SetupUtils.SpriteChild(visual.transform, "Brillo", PlaceholderArt.Circle, Color.white, new Vector3(-0.1f, 0.1f, 0f), new Vector2(0.1f, 0.1f), 24);
            }
            else
            {
                SetupUtils.SpriteChild(visual.transform, "Aura", PlaceholderArt.Circle, new Color(1f, 0.6f, 0.7f, 0.35f), Vector3.zero, new Vector2(1.8f, 1.8f), 19);
                SetupUtils.SpriteChild(visual.transform, "Contorno", PlaceholderArt.Circle, line, Vector3.zero, new Vector2(1.1f, 1.2f), 20);
                SetupUtils.SpriteChild(visual.transform, "Amigdala", PlaceholderArt.Circle, new Color(1f, 0.55f, 0.6f), Vector3.zero, new Vector2(0.96f, 1.06f), 21);
                for (int i = 0; i < 3; i++)
                    SetupUtils.SpriteChild(visual.transform, "Cripta", PlaceholderArt.Circle, new Color(0.75f, 0.3f, 0.4f), new Vector3(-0.2f + i * 0.2f, 0.2f - (i % 2) * 0.35f, 0f), new Vector2(0.16f, 0.12f), 22);
                SetupUtils.SpriteChild(visual.transform, "Brillo", PlaceholderArt.Circle, Color.white, new Vector3(-0.2f, 0.3f, 0f), new Vector2(0.2f, 0.12f), 23);
            }
            SetupUtils.SetString(entrance, "secretId", secretId);
            SetupUtils.SetRef(entrance, "targetLevel", target);
            SetupUtils.SetString(entrance, "firstMessage", first);
            SetupUtils.SetString(entrance, "againMessage", again);
            SetupUtils.SetRef(entrance, "visual", visual.transform);
        }

        private void Antigens(params EnemyData[] sources) => Node("Antigenos", 0f, FloorY).AddComponent<AntigenSystem>().Configure(sources);
        private void Germinal(float x) => Node("CentroGerminal", x, FloorY).AddComponent<GerminalCenter>();
        private void Stealth() => Node("Sigilo", 0f, FloorY).AddComponent<StealthMeter>().Configure(prefabs.Herpes, data.Herpes);

        private void WatcherAt(float fromX, float toX, float y = 0f) =>
            Node("Vigilante", fromX, FloorY + y).AddComponent<Watcher>().Configure(fromX, toX, 1.4f,
                PrefabSetup.ArtByWidth($"{EyeArt}/Macrofago.png", 1.9f, new Vector2(0.5f, 0.02f)));

        private void Cover(float x, float y = 0f)
        {
            GameObject go = Node("Escondite", x, FloorY + y);
            go.AddComponent<HidingSpot>().Configure(2.2f, 1.6f, false, Vector2.zero, 6f);
            go.AddComponent<ButtonPrompt>().Configure("abajo", "Esconderse", new Vector2(0f, 2.3f), 2.2f, ButtonPrompt.HideWhen.Crouching, signFont);
        }

        private void Floater(float x, float y, float driftX, float period) =>
            Node("MoscaVolante", x, FloorY + y).AddComponent<HidingSpot>().Configure(2.2f, 2.4f, true, new Vector2(driftX, 0.3f), period);

        private void Retina(float fromX, float toX) => Node("Retina", fromX, FloorY).AddComponent<NoisyFloor>().Configure(fromX, toX);
        private void Beam(float fromX, float toX, float period) => Node("HazDeLuz", fromX, FloorY).AddComponent<LightBeam>().Configure(fromX, toX, period);
        private void BlindSpotAt(float x, float width) => Node("PuntoCiego", x, FloorY).AddComponent<BlindSpot>().Configure(width);

        /// <summary>Cristalino: lente gigante transparente de adorno.</summary>
        private void Lens(float x)
        {
            Sprite pic = PrefabSetup.ArtByWidth($"{EyeArt}/Cristalino.png", 9f);
            if (pic != null) { SetupUtils.SpriteChild(environment, "Cristalino", pic, new Color(1f, 1f, 1f, 0.8f), new Vector3(x, FloorY + 4.5f, 0f), Vector2.one, -60); return; }
            SetupUtils.SpriteChild(environment, "CristalinoBorde", PlaceholderArt.Circle, new Color(0.7f, 0.85f, 1f, 0.35f), new Vector3(x, FloorY + 4.5f, 0f), new Vector2(9f, 8f), -61);
            SetupUtils.SpriteChild(environment, "Cristalino", PlaceholderArt.Circle, new Color(0.85f, 0.95f, 1f, 0.22f), new Vector3(x, FloorY + 4.5f, 0f), new Vector2(8.4f, 7.4f), -60);
            SetupUtils.SpriteChild(environment, "CristalinoBrillo", PlaceholderArt.Circle, new Color(1f, 1f, 1f, 0.35f), new Vector3(x - 2f, FloorY + 6.5f, 0f), new Vector2(2.2f, 1f), -59);
        }

        private void BuildBoca()
        {
            // Ampliado (dic 2026): de 233 a 377 u. Mecánica propia, el HILO DENTAL (columpiarse de diente en diente y
            // arrancar placa), muelas que mastican, lengua que se ondula, encías inflamadas que se cruzan colgado, lluvia
            // de azúcar, olas de saliva y el jefe Sarro. Nuevo (figuras básicas): los incisivos con lluvia de azúcar, el
            // ÉLITE S. mutans glotón (muela del juicio), el MINIJEFE Candida en el dorso de la lengua y un puente de
            // dientes. Los dientes de arriba salen de la ENCÍA del techo y los de abajo del piso: nada flota.
            LevelManager manager = BuildLevelBase(377f, new LevelStyle
            {
                background = new Color(0.14f, 0.03f, 0.06f),
                wall = new Color(0.45f, 0.12f, 0.2f),
                floor = new Color(0.85f, 0.4f, 0.5f),
                floorEdge = new Color(1f, 0.97f, 0.9f),
                blob = new Color(0.97f, 0.95f, 0.88f, 0.85f),
                decor = Decor.Blobs,
                drip = new Color(0.85f, 0.95f, 1f, 0.6f),
                glow = new Color(0.9f, 0.95f, 1f, 1f),
                backdrop = "Fondo_Boca",
                tissue = "Boca",
                pitLiquid = new Color(1f, 1f, 1f, 1f),
                liquidDeep = new Color(0.45f, 0.62f, 0.8f, 0.9f),
                liquidSurface = new Color(0.82f, 0.94f, 1f, 0.75f),
                liquidOutline = new Color(0.2f, 0.28f, 0.42f, 1f),
                liquidCrest = new Color(1f, 1f, 1f, 0.95f)
            }, "NIVEL SECRETO · BOCA. NODO: Placa bacteriana detectada. Te traje HILO DENTAL: botón {herramienta}.",
                new Vector2(24f, 6f), new Vector2(48f, 8f), new Vector2(62f, 9f), new Vector2(177f, 22f), new Vector2(236f, 36f), new Vector2(290f, 30f));

            GumCeiling(-4f, 381f, FloorY + 10f);   // la encía de arriba: de ahí cuelgan los dientes y las muelas
            Floss();

            Arena("Arena_1_Caries", 8f, 16f, "S. mutans (caries): te lanza ácido en arco desde lejos. Escóndete detrás de los dientes. Antibiótico.",
                W(0.6f, E(prefabs.SMutans, data.SMutans, 2)),
                W(1.0f, E(prefabs.SMutans, data.SMutans, 2, SpawnSide.Left)));
            ToothStep(12f, 1.6f, 1.8f);
            ToothStep(17.5f, 2.4f, 1.8f);

            // Tutorial del hilo: un hueco de saliva que solo se cruza columpiándose.
            Tip(21f, "HILO DENTAL", "Hueco de saliva: lanza el HILO DENTAL ({herramienta}) al gancho del diente, columpiate con {mover} y salta ({saltar}) para soltarte.");
            Hook(27f, 7.2f);

            // Primera torre de sarro: sus tres cabezas enseñan el jalón con el hilo. Piso libre de 30 a 41.8 para
            // esquivar el sarro, engancharlas y salir disparado hacia atrás sin caer al hueco del hilo.
            Checkpoint(31f);
            Plaque(42.5f, animateHeads: true);

            // Columpios encadenados.
            Hook(50.5f, 7.4f);
            Hook(54.5f, 7.8f);
            EnemyAt(prefabs.SMutans, 59f, FloorY);
            Hook(64.5f, 7.6f);
            Hook(68.5f, 8.2f);
            Checkpoint(72f);

            // Incisivos: lluvia de azúcar entre dientes (sin arena: muévete y rompe los dulces).
            Tip(74f, "AZÚCAR", "Lluvia de AZÚCAR: el S. mutans que se come un dulce CRECE. Rompe los dulces y usa los dientes de escudo. La saliva te ayuda.");
            Sugar(76f, 104f);
            Saliva(74f, 108f, 10f);
            ToothStep(80f, 1.8f, 2f);
            ToothStep(88f, 3f, 2f);
            ToothStep(96f, 1.8f, 2f);
            EnemyAt(prefabs.SMutans, 84f, FloorY);
            EnemyAt(prefabs.SMutans, 92f, FloorY);
            EnemyAt(prefabs.SMutans, 100f, FloorY);

            // Muelas que mastican: crúzalas entre mordida y mordida.
            Tip(111f, "¡MUELAS!", "¡Muelas! Bajan a ritmo y aplastan: pasa cuando suban. Biología: las muelas muelen la comida.", FloorY, Signpost.Kind.Warning);
            Molar(116f, 0f);
            Molar(121.5f, 0.6f);
            Molar(127f, 1.2f);
            Molar(132.5f, 1.8f);
            EnemyAt(prefabs.SMutans, 138f, FloorY);
            Checkpoint(140f);

            // Muela del juicio: el élite S. mutans glotón.
            Tip(141f, "CARIES", "Aquí el S. mutans se comió TODO el azúcar. Su ácido hace CARIES. La placa todavía blanda sí se quita con hilo dental.", FloorY, Signpost.Kind.Warning);
            ToothStep(148f, 1.8f, 2f);
            ToothStep(166f, 2.4f, 2f);
            EliteAt(prefabs.SMutans, data.EliteSMutans, EliteKind.MutansGloton, 160f, FloorY, new Color(1f, 0.85f, 0.35f),
                "¡Cuidado! Su PLACA pegajosa hace rebotar todo. Arráncala con el HILO DENTAL ({herramienta}) y ataca antes de que vuelva a crecer.",
                142f, 172f, 1.5f);

            // La lengua: un piso que se ondula sobre un charco de saliva (y ganchos por si te caes).
            Tip(175f, "LENGUA", "La LENGUA se mueve: sus pedazos suben y bajan. Si te resbalas, engánchate a un diente.");
            Tongue(177f, 199f, 6);
            Hook(183f, 8.4f);
            Hook(193f, 8.4f);
            Checkpoint(200f);

            // Dorso de la lengua: el minijefe Candida (algodoncillo). La saliva ayuda.
            Tip(201f, "ALGODONCILLO", "Placas BLANCAS en la lengua: es un HONGO, la Candida. El antibiótico no sirve contra los hongos; la saliva ayuda a mantener el equilibrio.", FloorY, Signpost.Kind.Warning);
            Saliva(204f, 232f, 9f);
            ToothStep(211f, 1.8f, 2f);
            CandidaBoss candida = MiniBossAt<CandidaBoss>("Minijefe_Candida", data.MiniCandida, 224f, FloorY, 204f, 232f,
                "¡Candida, un HONGO! Arráncale los parches con el HILO DENTAL ({herramienta}) y rompe sus hifas. El antibiótico NO sirve contra hongos.",
                "¡Candida bajo control! La flora de la boca vuelve a ponerle límite.");
            SetupUtils.SetRef(candida, "antibiotic", data.Antibiotico);

            // Encías inflamadas (gingivitis): un hueco largo que se cruza SOLO con el hilo, de diente en diente, con un
            // diente-isla a la mitad. Al otro lado, la segunda torre de sarro.
            Tip(235f, "GINGIVITIS", "Encías inflamadas por la placa (gingivitis): no hay piso. Columpiate de diente en diente: suelta y vuelve a lanzar el hilo en el aire.", FloorY, Signpost.Kind.Warning);
            Hook(239.5f, 7.6f);
            Hook(244.5f, 8.4f);
            Hook(249.5f, 7.4f);
            Hook(254.5f, 8.2f);
            ToothStep(260f, 1.8f, 3f, FloorY - 3.5f);      // diente-isla para descansar
            Checkpoint(260f);
            EnemyAt(prefabs.SMutans, 260.8f, FloorY + 1.8f);
            Hook(264.5f, 7.8f);
            Hook(269f, 8.6f);

            // Segunda torre de sarro (tres cabezas): piso libre de 272 a 283.8 para pelear; si pierdes, regresas aquí.
            Checkpoint(273f);
            Plaque(284.5f, animateHeads: true);
            Checkpoint(286f);

            // Puente de dientes sobre un charco de saliva: islas y ganchos.
            Tip(288.5f, "PUENTE", "Dientes sueltos sobre la saliva: brinca de isla en isla (con doble salto) o columpiate de los ganchos.");
            ToothStep(294f, 2.2f, 2f, FloorY - 3.5f);
            ToothStep(300f, 3f, 2f, FloorY - 3.5f);
            ToothStep(306f, 2.2f, 2f, FloorY - 3.5f);
            ToothStep(312f, 3f, 2f, FloorY - 3.5f);
            ToothStep(317.5f, 2.2f, 2f, FloorY - 3.5f);
            Hook(303f, 8f);
            Hook(315f, 8.4f);
            EnemyAt(prefabs.SMutans, 306f, FloorY + 2.2f);
            Checkpoint(321f);

            // Arena de placa bajo la lluvia de azúcar, con olas de saliva que ayudan.
            Sugar(325f, 347f);
            Saliva(323f, 350f, 12f);
            Arena("Arena_2_Placa", 326f, 22f, "¡La placa! Rompe los DULCES antes de que el S. mutans se los coma y crezca. La SALIVA te ayuda.",
                W(0.6f, E(prefabs.SMutans, data.SMutans, 3, SpawnSide.Both)),
                W(1.0f, E(prefabs.SMutans, data.SMutans, 3, SpawnSide.Both)),
                W(1.0f, E(prefabs.SMutans, data.SMutans, 4, SpawnSide.Both)));
            ToothStep(331f, 1.8f, 2f);
            ToothStep(337f, 2.8f, 2f);
            ToothStep(343f, 1.8f, 2f);
            Hook(334f, 8.4f);
            Hook(340f, 8.4f);
            Checkpoint(350f);

            // Jefe: el Sarro. Ganchos en el techo para esquivar las ondas columpiándote.
            Arena("Arena_Sarro", 352f, 22f, null,
                W(1.2f, E(prefabs.SarroJefe, data.SarroJefe, 1)));
            Hook(354f, 8f);
            Hook(362f, 8.4f);
            Hook(369f, 8f);

            SetupUtils.SetString(manager, "completeMessage", "NODO: ¡Boca limpia! Recuerda: cepillo, hilo dental y poca azúcar.");
            SetupUtils.SetFloat(manager, "completeDelay", 4f);
        }

        private void BuildAmigdalas()
        {
            // Nivel secreto (190 u): CARGAR ANTÍGENOS al centro germinal para fabricar linfocitos B aliados que disparan
            // anticuerpos. Jefe: el Absceso (solo le dañan los anticuerpos). Premio: linfocito aliado en todos los niveles.
            LevelManager manager = BuildLevelBase(190f + AmigdalasExtra, new LevelStyle
            {
                background = new Color(0.16f, 0.03f, 0.07f),
                wall = new Color(0.5f, 0.12f, 0.22f),
                floor = new Color(0.9f, 0.45f, 0.55f),
                floorEdge = new Color(1f, 0.75f, 0.8f),
                blob = new Color(1f, 0.6f, 0.68f, 0.7f),
                decor = Decor.Blobs,
                drip = new Color(1f, 0.9f, 0.95f, 0.6f),
                glow = new Color(1f, 0.8f, 0.85f, 1f),
                backdrop = "Fondo_Amigdalas",
                tissue = "Boca",
                pitLiquid = new Color(1f, 1f, 1f, 1f),
                liquidDeep = new Color(0.55f, 0.4f, 0.6f, 0.9f),
                liquidSurface = new Color(0.9f, 0.8f, 0.95f, 0.75f),
                liquidOutline = new Color(0.25f, 0.15f, 0.3f, 1f),
                liquidCrest = new Color(1f, 1f, 1f, 0.95f)
            }, "NIVEL SECRETO · AMÍGDALAS. NODO: Estreptococos en la garganta. Aquí no basta con disparar: hay que fabricar anticuerpos y cuidar dónde se fabrican.",
                new Vector2(30f, 3f), new Vector2(52f, 3.5f), new Vector2(112f, 4f), new Vector2(144f, 3f));

            Antigens(data.SPyogenes, data.Rinovirus);

            // Paso a paso (cada letrero explica UNA cosa): 1) los gérmenes sueltan antígenos, 2) el centro germinal los
            // vuelve linfocitos B que te siguen, 3) el absceso solo se daña cuando un anticuerpo lo marca.
            Arena("Arena_1_Garganta", 6f, 14f, "PASO 1: el S. pyogenes (faringitis) al morir suelta un ANTÍGENO. Tócalo para recogerlo: puedes llevar 2 sin dejar de disparar.",
                W(0.6f, E(prefabs.SPyogenes, data.SPyogenes, 2)),
                W(1.0f, E(prefabs.SPyogenes, data.SPyogenes, 2, SpawnSide.Left)));
            Platform(10f, 2.4f, 2.4f);
            Tip(20.5f, "PASO 2", "PASO 2: pasa por el CENTRO GERMINAL con tus antígenos y DEFIÉNDELO mientras fabrica. Cada uno se vuelve un LINFOCITO B cuyos ANTICUERPOS MARCAN a los gérmenes: marcados les haces el DOBLE.");
            Germinal(22f);

            // Amígdala izquierda: criptas (túneles) llenas de estreptococos.
            Tip(26f, "CRIPTAS", "Amígdala izquierda: sus CRIPTAS (pliegues) atrapan gérmenes. Elimínalos y lleva sus antígenos al centro germinal.");
            Platform(31.5f, 2.4f, 1.6f);
            EnemyAt(prefabs.SPyogenes, 35f, FloorY);
            Platform(38f, 3.6f, 3f);
            EnemyAt(prefabs.SPyogenes, 41f, FloorY);
            SolidBlock(43f, 45f, FloorY + 1.4f);
            Germinal(48f);
            Platform(53.75f, 2.4f, 1.6f);
            EnemyAt(prefabs.SPyogenes, 57f, FloorY);
            EnemyAt(prefabs.Rinovirus, 60f, FloorY + 2.5f);
            Checkpoint(63f);

            // Amígdala derecha: oleadas que atacan; el centro germinal en medio de la pelea.
            Arena("Arena_2_AmigdalaDerecha", 70f, 22f, "¡Oleada! Los gérmenes van a ir por el centro germinal mientras fabrica: ¡no los dejes llegar!",
                W(0.6f, E(prefabs.SPyogenes, data.SPyogenes, 3, SpawnSide.Both)),
                W(1.0f, E(prefabs.SPyogenes, data.SPyogenes, 2), E(prefabs.Rinovirus, data.Rinovirus, 2)),
                W(1.0f, E(prefabs.SPyogenes, data.SPyogenes, 4, SpawnSide.Both)));
            Germinal(78f);
            Platform(73f, 2.6f, 2.4f);
            Platform(84f, 2.6f, 2.4f);
            Checkpoint(93f);

            // Garganta profunda: al TRAGAR baja una ola de saliva (te cura y arrastra gérmenes) y los rinovirus caen
            // desde arriba. Una cripta infectada (arena) con su propio centro germinal en medio.
            Tip(95f, "SALIVA", "Cuando tragas, una OLA DE SALIVA baja por la garganta: te cura y arrastra a los gérmenes. ¡Aprovéchala!");
            Saliva(94f, 150f, 11f);
            EnemyAt(prefabs.SPyogenes, 100f, FloorY);
            Platform(104f, 2.4f, 2.4f);
            EnemyAt(prefabs.SPyogenes, 108f, FloorY);
            Platform(114f, 2.2f, 1.8f);                       // sobre la cripta (hueco)
            Ambush(118f, 4f, prefabs.Rinovirus, data.Rinovirus, 2, 0.5f, 8f, Vector2.zero, false,
                "Rinovirus (el del resfriado): también sueltan antígenos.");
            Germinal(119.5f);
            Checkpoint(121f);

            Arena("Arena_3_Cripta", 125f, 20f, "Cripta infectada: elimina a los gérmenes y entrega sus antígenos ahí mismo, en el CENTRO GERMINAL.",
                W(0.6f, E(prefabs.SPyogenes, data.SPyogenes, 3, SpawnSide.Both)),
                W(1.0f, E(prefabs.Rinovirus, data.Rinovirus, 2), E(prefabs.SPyogenes, data.SPyogenes, 2, SpawnSide.Left)),
                W(1.0f, E(prefabs.SPyogenes, data.SPyogenes, 2, SpawnSide.Both), E(prefabs.Rinovirus, data.Rinovirus, 1)));
            Germinal(134f);
            Platform(129f, 2.6f, 2.4f);
            Platform(139f, 2.6f, 2.4f);
            Platform(145.5f, 2.2f, 1.6f);                     // sobre el segundo hueco
            EnemyAt(prefabs.SPyogenes, 148.5f, FloorY);
            Checkpoint(150f);
            AmigdalasBody(150f);   // tramo nuevo: el imitador (lo que sigue se recorre AmigdalasExtra)

            // Jefe: el Absceso. Tus balas rebotan... hasta que un anticuerpo lo MARCA.
            Tip(153.5f + AmigdalasExtra, "PASO 3", "PASO 3: el ABSCESO es una bolsa cerrada: tus balas rebotan. Cuando un anticuerpo lo MARCA (brilla amarillo), ¡dispárale con todo! Cuida el centro germinal: le escupe pus para apagarlo.", FloorY, Signpost.Kind.Warning);
            Arena("Arena_Absceso", 156f + AmigdalasExtra, 26f, null,
                W(1.2f, E(prefabs.AbscesoJefe, data.AbscesoJefe, 1)));
            Germinal(158f + AmigdalasExtra);
            Platform(163f + AmigdalasExtra, 2.6f, 2.4f);
            Platform(169f + AmigdalasExtra, 3.8f, 2.4f);

            SetupUtils.SetString(manager, "completeMessage", "NODO: Garganta sana. Tu linfocito B te acompañará en todos los niveles.");
            SetupUtils.SetFloat(manager, "completeDelay", 4f);
        }

        private void BuildOjo()
        {
            // Nivel secreto (210 u): SIGILO. Que el cuerpo no te vea: vigilantes con cono de visión, barra de inflamación
            // (uveítis), escondites, moscas volantes, retina que se enciende y haces de luz. Jefe: Toxoplasma en quistes.
            // Premio: el escáner de NODO (ves la debilidad de cada enemigo en todos los niveles).
            LevelManager manager = BuildLevelBase(210f + OjoExtra, new LevelStyle
            {
                background = new Color(0.03f, 0.05f, 0.12f),
                wall = new Color(0.1f, 0.14f, 0.3f),
                floor = new Color(0.75f, 0.35f, 0.3f),
                floorEdge = new Color(1f, 0.6f, 0.45f),
                blob = new Color(0.4f, 0.55f, 0.9f, 0.35f),
                decor = Decor.Blobs,
                drip = new Color(0.7f, 0.85f, 1f, 0.5f),
                glow = new Color(0.7f, 0.85f, 1f, 1f),
                backdrop = "Fondo_Ojo",
                tissue = "Cerebro",
                // Los únicos huecos son los VASOS de la retina: sangre.
                pitLiquid = new Color(0.9f, 0.2f, 0.25f, 1f),
                liquidDeep = new Color(0.42f, 0.03f, 0.08f, 0.95f),
                liquidSurface = new Color(0.9f, 0.2f, 0.25f, 0.85f),
                liquidOutline = new Color(0.2f, 0.02f, 0.05f, 1f),
                liquidCrest = new Color(1f, 0.6f, 0.6f, 0.95f)
            }, "NIVEL SECRETO · OJO. NODO: Entramos por el nervio óptico. Aquí las defensas casi no entran... y si nos ven, el ojo se inflama.",
                new Vector2(115f, 13f), new Vector2(134.5f, 13f));

            Stealth();

            // Córnea y humor acuoso: tutorial de esconderse.
            Tip(4f, "SIGILO", "Ese VIGILANTE es un macrófago del ojo. Si te ve en su cono de luz, sube la inflamación. Los pliegues cortan su línea de visión.");
            Cover(11f);
            WatcherAt(14f, 24f);
            Cover(19f);
            Cover(26f);
            Platform(30f, 2.4f, 2.4f);

            // Cristalino: la lente gigante; luz que entra y barre.
            Tip(32f, "CRISTALINO", "El CRISTALINO enfoca la luz. Cuidado con el haz que barre: si te alumbra, te ven.");
            Lens(41f);
            Beam(33f, 49f, 5f);
            Cover(35f);
            WatcherAt(37f, 46f);
            Cover(44f);
            Checkpoint(51f);

            // Humor vítreo: moscas volantes que se mueven y te tapan.
            Tip(52f, "MOSCAS VOLANTES", "Humor vítreo: esas manchas que flotan son MOSCAS VOLANTES (sí, las que a veces ves). Te tapan aunque estés de pie.");
            Floater(56f, 0f, 2f, 7f);
            WatcherAt(54f, 66f);
            Floater(62f, 0f, 2.5f, 8f);
            Floater(69f, 0f, 2f, 6f);
            WatcherAt(66f, 80f);
            Floater(75f, 0f, 2.5f, 7.5f);
            EnemyAt(prefabs.Herpes, 72f, FloorY + 3f);
            Checkpoint(82f);

            // Retina: conos y bastones que se encienden al pisarlos + haces de luz. Ve por arriba.
            Tip(83f, "RETINA", "RETINA: conos y bastones captan la luz y se encienden si los pisas (te delatan). Ve por las plataformas.");
            Retina(84f, 111f);
            Platform(87f, 2.2f, 2.2f);
            Platform(91.5f, 3.2f, 2.2f);
            Platform(96f, 2.2f, 2.2f);
            Platform(100.5f, 3.2f, 2.2f);
            Platform(105f, 2.2f, 2.2f);
            Platform(109.5f, 3f, 2.2f);
            Beam(84f, 97f, 4.5f);
            Beam(98f, 111f, 5.5f);
            WatcherAt(90f, 106f);

            // Vasos de la retina: pasos fijos con un islote vigilado en medio.
            Checkpoint(112.5f);
            Tip(113.2f, "VASOS", "VASOS de la retina: cruza por los pasos fijos y usa las moscas volantes para esconderte.", FloorY, Signpost.Kind.Warning);
            Platform(121.5f, FloorY + 0.02f, 13.2f);
            Beam(115f, 128f, 5f);
            Floater(121f, 0f, 2.2f, 7f);
            Cover(130f);
            WatcherAt(128.6f, 134f);
            Platform(141f, FloorY + 0.02f, 13.2f);
            Floater(139f, 0f, 2.5f, 7.5f);
            Floater(145f, 0f, 2f, 6f);
            WatcherAt(148.5f, 156f);
            Cover(151.5f);
            EnemyAt(prefabs.Herpes, 154f, FloorY + 3f);

            // Punto ciego: zona segura.
            BlindSpotAt(163f, 9f);
            Sign(Signpost.Kind.Info, 162.6f, FloorY, "PUNTO CIEGO");
            Checkpoint(160f);
            OjoBody(168f);   // tramo nuevo después del punto ciego: el adenovirus (lo que sigue se recorre OjoExtra)

            // Jefe: Toxoplasma en los quistes de la retina.
            var layout = Node("Quistes", 0f, FloorY).AddComponent<CystLayout>();
            // Quistes + el cristalino que se le dispara para alumbrarlos (ver ToxoplasmaBoss).
            layout.Configure(new[] { new Vector2(178f + OjoExtra, FloorY + 1.4f), new Vector2(185f + OjoExtra, FloorY + 4.4f), new Vector2(192f + OjoExtra, FloorY + 1.4f), new Vector2(197f + OjoExtra, FloorY + 4.6f) },
                new Vector2(188f + OjoExtra, FloorY + 6.4f), PrefabSetup.ArtByWidth($"{EyeArt}/Cristalino.png", 2f));
            Beam(176f + OjoExtra, 202f + OjoExtra, 7f);   // haz que barre la arena: te delata... y deslumbra al Toxoplasma si lo agarra afuera
            Arena("Arena_Toxoplasma", 175f + OjoExtra, 28f, null,
                W(1.2f, E(prefabs.ToxoplasmaJefe, data.ToxoplasmaJefe, 1)));
            Platform(185f + OjoExtra, 3.2f, 2.6f);
            Platform(197f + OjoExtra, 3.4f, 2.6f);
            Cover(181f + OjoExtra);
            Cover(189f + OjoExtra);
            Cover(194f + OjoExtra);

            SetupUtils.SetString(manager, "completeMessage", "NODO: Ojo a salvo sin inflamarlo. El escáner queda activo en todos los niveles.");
            SetupUtils.SetFloat(manager, "completeDelay", 4f);
        }

        // ---------- Elementos del rediseño del Respiratorio y del Nervioso ----------

        private const string RespArt = "Assets/_Project/Art/Respiratorio";
        private const string NerveArt = "Assets/_Project/Art/Nervioso";

        private GameObject Node(string name, float x, float y)
        {
            var go = new GameObject(name);
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(x, y, 0f);
            return go;
        }

        /// <summary>Punto de regreso invisible (si mueres o caes después de aquí, regresas aquí).</summary>
        private void Checkpoint(float x) => Node("PuntoDeRegreso", x, FloorY).AddComponent<CheckpointTrigger>();

        /// <summary>Glándula de la mucosa que lanza bolas de moco (te frenan; las que caen sirven de plataforma).</summary>
        private void MucusGland(float x, float period, float offset, int facing = -1)
        {
            Node("GlandulaMoco", x, FloorY).AddComponent<MucusCannon>().Configure(period, offset, facing,
                PrefabSetup.ArtByWidth($"{RespArt}/GlandulaMoco.png", 2.2f, new Vector2(0.5f, 0.03f)),
                PrefabSetup.ArtByWidth($"{RespArt}/BolaMoco.png", 0.8f));
        }

        /// <summary>Zona de estornudo: barra de comezón que se llena (más rápido con polen vivo) y ¡ACHÚ!</summary>
        private void Sneeze(float fromX, float toX)
        {
            Node("Estornudo", (fromX + toX) * 0.5f, FloorY).AddComponent<WindBlast>().Configure(fromX, toX, true, data.Polen, 0f, -1,
                "¡A... a... aaa...!", "¡¡ACHÚ!! El estornudo saca el polen a la fuerza. Agárrate de los pelos de la nariz.");
        }

        /// <summary>Zona de tos (tráquea): cada 'period' segundos tose y te avienta hacia atrás.</summary>
        private void Cough(float fromX, float toX, float period)
        {
            Node("Tos", (fromX + toX) * 0.5f, FloorY).AddComponent<WindBlast>().Configure(fromX, toX, false, null, period, -1,
                "La tráquea se contrae... ¡va a toser!", "¡COF! La tos saca lo que estorba en la tráquea. Cúbrete tras un anillo de cartílago.");
        }

        private void NasalHairAt(float x) =>
            Node("PelosNasales", x, FloorY).AddComponent<NasalHair>().Configure(3.4f, PrefabSetup.ArtByWidth($"{RespArt}/PeloNasal.png", 2.1f, new Vector2(0.5f, 0.02f)));

        /// <summary>Cornete (pliegue de hueso de la nariz): montículo sólido; detrás de él el estornudo no te avienta.</summary>
        private void Turbinate(float x, float width, float height)
        {
            SolidBlock(x - width * 0.5f, x + width * 0.5f, FloorY + height);
            Node("RefugioCornete", x - width * 0.5f - 0.7f, FloorY).AddComponent<WindAnchor>().Configure(1.4f, height + 0.6f);
        }

        /// <summary>Anillo de cartílago de la tráquea: arco de adorno; párate debajo y la tos no te avienta.</summary>
        private void CartilageRing(float x)
        {
            GameObject go = Node("AnilloCartilago", x, FloorY);
            go.AddComponent<WindAnchor>().Configure(1.8f, 4f);
            Sprite ring = PrefabSetup.ArtByWidth($"{RespArt}/AnilloCartilago.png", 3.6f, new Vector2(0.5f, 0.02f));
            if (ring != null) { SetupUtils.SpriteChild(go.transform, "Anillo", ring, Color.white, Vector3.zero, Vector2.one, -40); return; }
            Color line = new Color(0.12f, 0.08f, 0.28f), fill = new Color(0.78f, 0.72f, 0.95f);
            for (int s = -1; s <= 1; s += 2)
            {
                SetupUtils.SpriteChild(go.transform, "Pilar", PlaceholderArt.Square, line, new Vector3(s * 1.1f, 0f, 0f), new Vector2(0.56f, 4.2f), -41);
                SetupUtils.SpriteChild(go.transform, "PilarLuz", PlaceholderArt.Square, fill, new Vector3(s * 1.1f, 0.05f, 0f), new Vector2(0.4f, 4.1f), -40);
            }
            SetupUtils.SpriteChild(go.transform, "Arco", PlaceholderArt.Circle, line, new Vector3(0f, 4.2f, 0f), new Vector2(2.8f, 1.1f), -41);
            SetupUtils.SpriteChild(go.transform, "ArcoLuz", PlaceholderArt.Circle, fill, new Vector3(0f, 4.2f, 0f), new Vector2(2.6f, 0.9f), -40);
            SetupUtils.SpriteChild(go.transform, "Hueco", PlaceholderArt.Circle, currentStyle.background, new Vector3(0f, 4.05f, 0f), new Vector2(1.7f, 0.6f), -39);
        }

        private void Cilia(float fromX, float toX, float push, float period) =>
            Node("EscaleraDeCilios", fromX, FloorY).AddComponent<CiliaConveyor>().Configure(fromX, toX, FloorY, push, period,
                PrefabSetup.ArtByWidth($"{RespArt}/BolaMoco.png", 1f));

        private void Vent(float x, float launch, float period, float phase) =>
            Node("CorrienteDeAire", x, FloorY).AddComponent<AirVent>().Configure(1.6f, launch, period, phase);

        private void Epiglottis(float x, float open, float closed, float phase) =>
            Node("Epiglotis", x, FloorY).AddComponent<TimedGate>().Configure(open, closed, phase, 9f,
                PrefabSetup.ArtByWidth($"{RespArt}/Epiglotis.png", 2f, new Vector2(0.5f, 0.99f)));

        private void Breathing(float fromX, float toX) =>
            Node("Respiracion", fromX, FloorY).AddComponent<BreathingCycle>().Configure(fromX, toX);

        private void CO2(float x, float y) =>
            Node("NubeCO2", x, FloorY + y).AddComponent<CO2Cloud>().Configure(1.3f, 2.2f, PrefabSetup.ArtByWidth($"{RespArt}/CO2.png", 3f));

        private void O2(float x, float y) =>
            Node("BurbujaO2", x, FloorY + y).AddComponent<OxygenBubble>().Configure(8f, PrefabSetup.ArtByWidth($"{RespArt}/O2.png", 0.9f));

        /// <summary>Bomba de regalo (bolsa de medicamento) en una ruta difícil.</summary>
        private void BombGift(float x, float y, string text)
        {
            GameObject go = Node("Regalo", x, FloorY + y);
            GameObject art = SetupUtils.Child(go.transform, "Dibujo", Vector3.zero);
            SetupUtils.SpriteChild(art.transform, "Contorno", PlaceholderArt.Circle, new Color(0.1f, 0.15f, 0.3f), Vector3.zero, new Vector2(0.9f, 0.9f), 20);
            SetupUtils.SpriteChild(art.transform, "Bomba", PlaceholderArt.Circle, new Color(0.55f, 0.9f, 1f), Vector3.zero, new Vector2(0.76f, 0.76f), 21);
            SetupUtils.SpriteChild(art.transform, "Cruz", PlaceholderArt.SquareCentered, Color.white, Vector3.zero, new Vector2(0.4f, 0.12f), 22);
            SetupUtils.SpriteChild(art.transform, "Cruz", PlaceholderArt.SquareCentered, Color.white, Vector3.zero, new Vector2(0.12f, 0.4f), 22);
            SetupUtils.SpriteChild(go.transform, "Aura", PlaceholderArt.Circle, new Color(0.6f, 0.9f, 1f, 0.3f), Vector3.zero, new Vector2(1.6f, 1.6f), 19);
            go.AddComponent<HealPickup>().Configure(art.transform, 15f, 1, text);
        }

        /// <summary>
        /// Surf del impulso nervioso sobre un hueco [fromX, toX], por 'lanes' fibras paralelas (↑ ↓ cambia de fibra;
        /// la de abajo es por donde te subes). El dibujo es Art/Nervioso/Impulso.png; si existen Impulso01..NN.png, se
        /// animan. Los gérmenes flotantes usan el dibujo del meningococo.
        /// </summary>
        private AxonSurf Surf(float fromX, float toX, float cruise, string message, int lanes = 3)
        {
            AxonSurf surf = Node("SurfImpulso", fromX, FloorY).AddComponent<AxonSurf>();
            surf.Configure(fromX, toX, FloorY + 0.5f, FloorY, cruise, message);
            surf.ConfigureLanes(lanes);
            var frames = new List<Sprite>();
            for (int i = 1; i <= 24; i++)
            {
                // Los cuadros vienen en un lienzo común; el pivote va en la orilla de arriba del impulso (donde te paras).
                Sprite f = PrefabSetup.ArtByWidth($"{NerveArt}/Impulso{i:00}.png", 3.6f, new Vector2(0.5f, 0.70f));
                if (f == null) break;
                frames.Add(f);
            }
            surf.SetArt(PrefabSetup.ArtByWidth($"{NerveArt}/Impulso.png", 3.6f), frames.ToArray(),
                PrefabSetup.ArtByWidth("Assets/_Project/Art/Enemigos/Nervioso/Meningococo_Normal.png", 1.2f));
            return surf;
        }

        /// <summary>Capilar: hueco lleno de sangre bajo un paso fijo.</summary>
        private void BloodPit(float fromX, float width)
        {
            SetupUtils.SpriteChild(environment, "Sangre", PlaceholderArt.Square, new Color(0.45f, 0.02f, 0.08f, 0.95f),
                new Vector3(fromX + width * 0.5f, FloorY - 4f, 0f), new Vector2(width, 3.3f), -94);
            SetupUtils.SpriteChild(environment, "SangreSuperficie", PlaceholderArt.Square, new Color(0.9f, 0.2f, 0.25f, 1f),
                new Vector3(fromX + width * 0.5f, FloorY - 0.95f, 0f), new Vector2(width, 0.2f), -93);
            for (int i = 0; i < 5; i++)
                SetupUtils.SpriteChild(environment, "GlobuloLejano", PlaceholderArt.Circle, new Color(0.75f, 0.12f, 0.16f, 0.8f),
                    new Vector3(fromX + width * (0.12f + i * 0.19f), FloorY - 1.6f - (i % 2) * 0.5f, 0f), new Vector2(0.9f, 0.45f), -92);
        }

        private void SaltatoryAt(float stepTime, params Vector2[] points)
        {
            var world = new Vector2[points.Length];
            for (int i = 0; i < points.Length; i++) world[i] = new Vector2(points[i].x, FloorY + points[i].y);
            Node("ConduccionSaltatoria", points.Length > 0 ? points[0].x : 0f, FloorY).AddComponent<SaltatoryNodes>().Configure(world, stepTime, 1.5f);
        }

        private void Reflex(float x, float y, float launch) =>
            Node("ArcoReflejo", x, FloorY + y).AddComponent<ReflexPad>().Configure(1.8f, launch);

        private void Darkness(float fromX, float toX) =>
            Node("LobuloOccipital", fromX, FloorY).AddComponent<DarknessZone>().Configure(fromX, toX);

        private void Beat(Vector3[] a, Vector3[] b, float beatTime)
        {
            for (int i = 0; i < a.Length; i++) a[i].y += FloorY;
            for (int i = 0; i < b.Length; i++) b[i].y += FloorY;
            Node("LobuloTemporal", a.Length > 0 ? a[0].x : 0f, FloorY).AddComponent<BeatPlatforms>().Configure(a, b, beatTime);
        }

        private void Tilt(float x, float y, float width) =>
            Node("Subibaja", x, FloorY + y).AddComponent<TiltPlatform>().Configure(width, 14f);

        private SequencePuzzle FrontalPuzzle(float gateX, int[] order, params Vector2[] neurons)
        {
            var world = new Vector2[neurons.Length];
            for (int i = 0; i < neurons.Length; i++) world[i] = new Vector2(neurons[i].x, FloorY + neurons[i].y);
            SequencePuzzle puzzle = Node("LobuloFrontal", gateX, FloorY).AddComponent<SequencePuzzle>();
            puzzle.Configure(world, order, gateX);
            return puzzle;
        }

        /// <summary>Puzle "red neuronal" (Lights Out): 2 filas de neuronas desde firstX; la roja de resetX revuelve.</summary>
        private void NeuronGrid(float firstX, int columns, float resetX, float gateX, string message) =>
            Node("PuzleRedNeuronal", firstX, FloorY).AddComponent<NeuronGridPuzzle>()
                .Configure(firstX, FloorY, gateX, resetX, columns, message, signFont);

        /// <summary>Puzle "espejos de luz": cuadrícula de 5 x 3 desde firstX (columnas cada 2.8, filas a 2, 4 y 6 de alto).</summary>
        private void MirrorBeams(float firstX, float gateX, string message, int emitterRow, int receptorRow, params Vector2Int[] mirrors)
        {
            MirrorBeamPuzzle puzzle = Node("PuzleEspejos", firstX, FloorY).AddComponent<MirrorBeamPuzzle>();
            puzzle.Configure(firstX, FloorY, gateX, emitterRow, receptorRow, mirrors);
            SetupUtils.SetString(puzzle, "intro", message);
        }

        /// <summary>Puzle "camino de memoria": columnas de recuerdos (uno real y uno falso) sobre un hueco.</summary>
        private void MemoryBridge(float firstX, int columns, float orbX, string message) =>
            Node("PuzleCaminoMemoria", firstX, FloorY).AddComponent<MemoryPath>()
                .Configure(firstX, FloorY, orbX, columns, message, signFont);

        private void MemoryBubble(float x, float y, float width) =>
            Node("BurbujaMemoria", x, FloorY + y).AddComponent<FadingPlatform>().Configure(width, 1.4f);

        private void Fragment(float x, float y, string text) =>
            Node("FragmentoMemoria", x, FloorY + y).AddComponent<MemoryFragment>().Configure(text, PrefabSetup.ArtByWidth($"{NerveArt}/FragmentoMemoria.png", 0.8f));

        private void Water(float x, float y) =>
            Node("BurbujaAgua", x, FloorY + y).AddComponent<WaterBubble>().Configure(4f, 3f, PrefabSetup.ArtByWidth($"{NerveArt}/BurbujaAgua.png", 1.1f));

        // ---------- Sistema Nervioso (GDD 5.12, 5.14, 5.15: tormentas eléctricas, neuronas sanas y salud del cerebro) ----------
        // Paleta de las imágenes de referencia: violeta profundo, bordes azul eléctrico, neuronas azules,
        // neuronas infectadas rojas, chispas doradas de sinapsis y rayos violetas.

        private static readonly Color NerveGlow = new Color(0.35f, 0.7f, 1f, 1f);

        private void Storm(float fromX, float toX)
        {
            var storm = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.Storm.gameObject);
            storm.transform.position = new Vector3((fromX + toX) * 0.5f, FloorY, 0f);
            var component = storm.GetComponent<LightningStorm>();
            SetupUtils.SetFloat(component, "minX", fromX);
            SetupUtils.SetFloat(component, "maxX", toX);
            SetupUtils.SetFloat(component, "floorY", FloorY);
        }

        private void Neuron(float x, float y)
        {
            var neuron = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.Neuron.gameObject);
            neuron.transform.position = new Vector3(x, FloorY + y, 0f);
        }

        /// <summary>Riel de axón (solo visual): por donde corre el jefe rabia.</summary>
        private void AxonRail(float fromX, float toX, float height)
        {
            float w = toX - fromX;
            SetupUtils.SpriteChild(environment, "Axon", PlaceholderArt.Capsule, new Color(0.35f, 0.6f, 1f, 0.35f),
                new Vector3(fromX + w * 0.5f, FloorY + height, 0f), new Vector2(w, 0.3f), -141);
            SetupUtils.SpriteChild(environment, "AxonBrillo", PlaceholderArt.Capsule, new Color(0.7f, 0.9f, 1f, 0.6f),
                new Vector3(fromX + w * 0.5f, FloorY + height, 0f), new Vector2(w, 0.08f), -140);
            for (float x = fromX + 1f; x < toX; x += 2.5f) // vainas de mielina
                SetupUtils.SpriteChild(environment, "Mielina", PlaceholderArt.Capsule, new Color(0.55f, 0.45f, 0.9f, 0.45f),
                    new Vector3(x, FloorY + height, 0f), new Vector2(1.6f, 0.5f), -139);
        }

        private void BuildHipocampo()
        {
            // Rediseño (217 u): burbujas de memoria que se desvanecen si te quedas quieto, fragmentos de memoria que la
            // rabia borra si tardas, el camino de memoria (recuerdos reales y falsos), y el jefe rabia con HIDROFOBIA (burbujas de agua que lo paralizan). Ver LEEME "Hipocampo".
            LevelManager manager = BuildLevelBase(217f + HipocampoExtra, new LevelStyle
            {
                background = new Color(0.05f, 0.02f, 0.1f),
                wall = new Color(0.22f, 0.07f, 0.3f),
                floor = new Color(0.24f, 0.12f, 0.42f),
                floorEdge = NerveGlow,
                blob = new Color(0.45f, 0.3f, 0.8f, 0.3f),
                decor = Decor.Neurons,
                detail = new Color(0.35f, 0.65f, 1f, 0.7f),
                glow = new Color(0.85f, 0.55f, 1f, 1f),
                platformStems = true
                ,backdrop = "Fondo_Hipocampo", // pintura estilo caricatura (neuronas y burbujas de memoria)
                tissue = "Hipocampo",         // tejido magenta-orquídea con destellos dorados
                pitLiquid = new Color(1f, 1f, 1f, 1f), // huecos con líquido dorado (memorias)
                liquidDeep = new Color(0.45f, 0.22f, 0.08f, 0.95f),
                liquidSurface = new Color(0.98f, 0.72f, 0.3f, 0.82f),
                liquidOutline = new Color(0.22f, 0.06f, 0.12f, 1f),
                liquidCrest = new Color(1f, 0.92f, 0.65f, 0.95f)
            }, "NODO: Hipocampo, el centro de la memoria. Algo viene corriendo por los nervios...",
                new Vector2(20f, 3.5f), new Vector2(34f, 12f), new Vector2(52f, 14f), new Vector2(104f, 16f), new Vector2(145.5f, 16f));

            new GameObject("SaludDelCerebro").AddComponent<BrainHealth>();

            Arena("Arena_Entrada", 4f, 14f, "Prepárate: el jefe rabia cae con Antiviral; Anticonvulsivo para las neuronas rojas y la rabia suelta.",
                W(0.6f, E(prefabs.Rabia, data.Rabia, 2), E(prefabs.Poliovirus, data.Poliovirus, 1)));
            Neuron(10f, 3.2f);
            RedNeuron(15f, 1.5f);
            Platform(8f, 2.4f, 2.4f);
            Platform(21.75f, 2.4f, 1.6f);
            Storm(18f, 30f);

            Tip(17f, "RECUERDOS", "Recoge los FRAGMENTOS DE MEMORIA antes de que la rabia los borre: al acercarte se empiezan a apagar. Si salvas todos, ganas una bomba.");
            Fragment(25.5f, 2.5f, "el hipocampo convierte lo que vives en recuerdos que duran años.");
            Checkpoint(31f);

            // Burbujas de memoria sobre dos huecos.
            Tip(31f, "BURBUJAS", "Burbujas de MEMORIA: aguantan mientras te muevas; si te quedas quieto encima se olvidan y revientan (luego se vuelven a formar).");
            MemoryBubble(36.5f, 1.8f, 2.2f);
            MemoryBubble(40f, 2.8f, 2f);
            Fragment(40f, 4.6f, "si se daña, recuerdas tu infancia pero no lo que pasó ayer.");
            MemoryBubble(43.5f, 1.8f, 2.2f);
            Fragment(49f, 1.5f, "también es tu GPS: recuerda caminos y lugares.");
            MemoryBubble(54.5f, 2f, 2.2f);
            MemoryBubble(58f, 3.2f, 2f);
            Fragment(58f, 5f, "tiene forma de caballito de mar: 'hippocampus' en griego.");
            MemoryBubble(61.5f, 2f, 2.2f);
            MemoryBubble(64.5f, 3f, 1.8f);
            Checkpoint(67f);

            // Arena chica entre recuerdos.
            Arena("Arena_Recuerdos", 72f, 16f, "¡Te quieren quitar los recuerdos! Anticonvulsivo a la rabia suelta, Antiviral al poliovirus.",
                W(0.6f, E(prefabs.Rabia, data.Rabia, 2), E(prefabs.Poliovirus, data.Poliovirus, 1)),
                W(1.0f, E(prefabs.Rabia, data.Rabia, 2, SpawnSide.Left), E(prefabs.Herpes, data.Herpes, 1)));
            Platform(75f, 2.4f, 2.4f);
            Platform(80f, 3.8f, 2.4f);
            Fragment(80f, 5.4f, "hay uno en cada lado del cerebro.");
            Neuron(77f, 1.6f);

            Storm(88f, 99f);
            Platform(91f, 2.4f, 2.2f);
            Platform(95f, 3.8f, 2.2f);
            Fragment(95f, 5.3f, "dormir bien y hacer ejercicio le ayudan a formar neuronas nuevas.");
            Checkpoint(100f);

            // Río de recuerdos bajo la tormenta: burbujas en escalera sobre un hueco largo. Si te quedas quieto se
            // olvidan; si corres a ciegas te cae el rayo.
            Tip(101.5f, "TORMENTA", "Rayos sobre las burbujas de memoria: no te quedes quieto (se olvidan), pero mira dónde va a caer el rayo antes de brincar.", FloorY, Signpost.Kind.Warning);
            Storm(103f, 121f);
            MemoryBubble(106.5f, 1.8f, 2f);
            MemoryBubble(109.5f, 3f, 1.8f);
            MemoryBubble(112.5f, 4.2f, 1.8f);
            Fragment(112.5f, 6f, "mientras duermes, repasa lo que viviste en el día y lo guarda.");
            MemoryBubble(115.5f, 3f, 1.8f);
            MemoryBubble(118.5f, 1.8f, 2f);
            RedNeuron(123f, 1.5f);
            EnemyAt(prefabs.Rabia, 122f, FloorY);
            Checkpoint(122.5f);

            // Recordar el CAMINO (memoria espacial): los recuerdos se encienden en un orden y hay que repetirlo...
            // pero cada recuerdo flota sobre una burbuja de memoria que se olvida si te detienes.
            SequencePuzzle path = FrontalPuzzle(140f, new[] { 1, 3, 0, 2 },
                new Vector2(126f, 3.4f), new Vector2(129.5f, 4.6f), new Vector2(133f, 3.4f), new Vector2(136.5f, 4.6f));
            SetupUtils.SetString(path, "message", "NODO: el hipocampo es tu GPS: recuerda CAMINOS. Mira en qué orden se encienden los recuerdos y tócalos igual... sin quedarte quieto en las burbujas.");
            MemoryBubble(126f, 2.2f, 1.8f);
            MemoryBubble(129.5f, 3.4f, 1.8f);
            MemoryBubble(133f, 2.2f, 1.8f);
            MemoryBubble(136.5f, 3.4f, 1.8f);
            Checkpoint(141.5f);

            // PUZLE · CAMINO DE MEMORIA: sobre un hueco, en cada columna un recuerdo real y uno falso (iguales a la vista).
            // La neurona RECORDAR muestra cuáles son reales unos segundos; luego hay que acordarse.
            Tip(142.5f, "MEMORIA", "El hipocampo guarda los CAMINOS. Toca la neurona RECORDAR: los recuerdos REALES brillan un momento. Memorízalos: los falsos se rompen.");
            MemoryBridge(147.3f, 5, 144.2f,
                "NODO: Camino de memoria. Mira cuáles brillan (son los reales) y memoriza: arriba o abajo en cada columna.");
            Checkpoint(163f);
            HipocampoBody(163f);   // tramo nuevo: herpes de la memoria (lo que sigue se recorre HipocampoExtra)

            // Arena del jefe: rieles de axones, neuronas sanas y BURBUJAS DE AGUA (hidrofobia).
            const float arenaX = 171f + HipocampoExtra, arenaW = 34f;
            float left = arenaX - 3f, right = arenaX - 3f + arenaW;
            AxonRail(left, right, 6.2f);
            AxonRail(left, right, 4.4f);
            AxonRail(left, right, 2.6f);
            Arena("Arena_Rabia", arenaX, arenaW, "La rabia le tiene pánico al AGUA (hidrofobia): revienta las burbujas de agua cerca de ella para paralizarla.",
                W(1.2f, E(prefabs.RabiaJefe, data.RabiaJefe, 1)));
            Neuron(left + 4f, 3.4f);
            Neuron(left + 11f, 5.3f);
            Neuron(left + 18f, 3.4f);
            Neuron(left + 25f, 5.3f);
            Neuron(left + 31f, 3.4f);
            Platform(left + 7f, 2.4f, 2.6f);
            Platform(left + 14f, 4.2f, 2.6f);
            Platform(left + 21f, 2.4f, 2.6f);
            Platform(left + 28f, 4.2f, 2.6f);
            Water(left + 4f, 5.3f);
            Water(left + 11f, 3.5f);
            Water(left + 18f, 5.3f);
            Water(left + 25f, 3.5f);
            Water(left + 31f, 5.3f);

            SetupUtils.SetString(manager, "completeMessage",
                "NODO: Hipocampo a salvo. Fórmula 3 enviada a Aurelis. La infección huyó hacia el corazón...");
            SetupUtils.SetFloat(manager, "completeDelay", 4.5f);
        }

        private void RedNeuron(float x, float y)
        {
            var neuron = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.RedNeuron.gameObject);
            neuron.transform.position = new Vector3(x, FloorY + y, 0f);
        }

        private void BuildMedula()
        {
            // Rediseño 4 (dic 2026, ~2 780 u, casi 5 veces más grande): TODO el nivel es SURFEAR EL IMPULSO por tres
            // fibras, y el enemigo principal es el POLIOVIRUS (PolioBoss), que te acompaña toda la carrera: le bajas vida
            // en cada tramo (hasta un tope) y la pelea final es en el tronco encefálico. Cinco tramos con anatomía real:
            //  1. Raíz del nervio (tutorial)   2. Asta anterior: fibras muertas y parálisis   3. Mielina: nodos de Ranvier
            //  4. Sinapsis: cinco neuronas cortas seguidas   5. Decusación: las fibras se cruzan de lado.
            // Cada surf tiene puntos de regreso a media carrera; entre tramos hay una estación con punto de regreso.
            const float t1 = 40f, len1 = 480f, len2 = 560f, len3 = 560f, len5 = 560f, mini = 96f, synapseGap = 1f, station = 10f;
            float st1 = t1 + len1;
            float t2 = st1 + station;
            float st2 = t2 + len2;
            float t3 = st2 + station + MedulaTetanusSpace;   // estación grande: el TÉTANOS
            float st3 = t3 + len3;
            float t4 = st3 + station + MedulaZosterSpace;    // estación grande: el ZÓSTER
            float t4End = t4 + 5f * mini + 4f * synapseGap;
            float st4 = t4End;
            float t5 = st4 + station;
            float arenaFrom = t5 + len5 + 7f;
            float arenaTo = arenaFrom + 32f;
            float levelEnd = arenaTo + 14f;

            BuildLevelBase(levelEnd + 10f, new LevelStyle
            {
                background = new Color(0.05f, 0.02f, 0.12f),
                wall = new Color(0.2f, 0.08f, 0.32f),
                floor = new Color(0.22f, 0.14f, 0.42f),
                floorEdge = NerveGlow,
                blob = new Color(0.45f, 0.3f, 0.75f, 0.3f), // vértebras / haces de fibras
                decor = Decor.Rings,
                glow = new Color(0.65f, 0.45f, 1f, 1f),
                platformStems = true
                ,backdrop = "Fondo_Medula",  // pintura estilo caricatura (fibras con mielina y vértebras)
                tissue = "Medula",            // tejido índigo con brillo turquesa
                pitLiquid = new Color(1f, 1f, 1f, 1f), // huecos con líquido cefalorraquídeo turquesa
                liquidDeep = new Color(0.06f, 0.24f, 0.42f, 0.95f),
                liquidSurface = new Color(0.3f, 0.82f, 0.92f, 0.8f),
                liquidOutline = new Color(0.03f, 0.08f, 0.2f, 1f),
                liquidCrest = new Color(0.75f, 1f, 1f, 0.95f)
            }, "NODO: Sistema nervioso. El POLIOVIRUS entró a la médula y sube por los nervios hacia el cerebro. ¡Persíguelo surfeando el impulso nervioso!",
                new Vector2(t1, len1), new Vector2(t2, len2), new Vector2(t3, len3), new Vector2(t4, t4End - t4), new Vector2(t5, len5));

            // ---------- Salida: la raíz del nervio ----------
            Tip(18f, "MÉDULA", "El POLIOVIRUS sube por DENTRO de los nervios (al revés del impulso) para llegar al cerebro. Te acompaña toda la carrera (en dos estaciones te esperan otros gérmenes de los nervios).", FloorY, Signpost.Kind.Warning);
            Tip(30f, "LA CARRERA", "Dispárale mientras surfeas: en cada tramo le puedes bajar vida hasta un tope. Si mueres, su vida se queda como estaba. La pelea final es en el tronco encefálico.");
            PolioBossAt(t1 + 30f, arenaFrom, arenaTo);

            // ---------- Tramo 1: raíz del nervio (tutorial) ----------
            AxonSurf surf1 = Surf(t1, t1 + len1, 5.5f, "¡SURF! ↑ ↓ cambia de fibra. → acelera, ← frena. Salta las LESIONES y esquiva los BLOQUEOS.");
            surf1.SetTramo(1);
            surf1.practiceLane = true;
            FillSurf(surf1, t1, len1, 1, 101);

            // ---------- Tramo 2: asta anterior ----------
            Checkpoint(st1 + 5f);
            Tip(st1 + 6f, "ASTA ANTERIOR", "Aquí viven las NEURONAS MOTORAS (las que mueven los músculos). El polio las mata: sus fibras se APAGAN y su onda morada te PARALIZA el salto, el disparo o el cambio de fibra. La VACUNA te protege.", FloorY, Signpost.Kind.Warning);
            AxonSurf surf2 = Surf(t2, t2 + len2, 6f, "¡Fibras muertas! Cuando una parpadee, cámbiate. La onda morada cubre dos fibras: vete a la tercera.");
            surf2.SetTramo(2);
            FillSurf(surf2, t2, len2, 2, 202);

            // ---------- Tramo 3: mielina y nodos de Ranvier ----------
            Checkpoint(st2 + 5f);
            MedulaTetanus(st2 + 7f, t3 - 5f);
            Tip(t3 - 4f, "MIELINA", "Conducción SALTATORIA: el impulso brinca de NODO DE RANVIER en nodo. Pasa por los aros de luz seguidos y vas rapidísimo. Donde falta mielina (lesiones) hay que saltar.");
            AxonSurf surf3 = Surf(t3, t3 + len3, 6.4f, "¡Aros de luz = nodos de Ranvier! Tómalos seguidos para acelerar. Cuidado: el virus ahora pasa en picada por tu fibra.");
            surf3.SetTramo(3);
            FillSurf(surf3, t3, len3, 3, 303);

            // ---------- Tramo 4: sinapsis (cinco neuronas cortas, sin piso entre ellas) ----------
            Checkpoint(st3 + 5f);
            MedulaZoster(st3 + 7f, t4 - 5f);
            Tip(t4 - 4f, "SINAPSIS", "Entre neurona y neurona el impulso pasa con NEUROTRANSMISORES. Cinco neuronas cortas seguidas: cada sinapsis te lanza a la siguiente. ¡No pierdas el ritmo!");
            for (int i = 0; i < 5; i++)
            {
                float from = t4 + i * (mini + synapseGap);
                AxonSurf neuron = Surf(from, from + mini, 6.8f, i == 0 ? "¡Sinapsis en cadena! Al final de cada neurona caes en la siguiente." : "");
                neuron.SetTramo(4);
                FillSurf(neuron, from, mini, 4, 400 + i);
            }

            // ---------- Tramo 5: decusación (las fibras se cruzan) ----------
            Checkpoint(st4 + 5f);
            Tip(st4 + 6f, "DECUSACIÓN", "En el bulbo las fibras se CRUZAN de lado: por eso el lado izquierdo del cerebro mueve el lado derecho del cuerpo. Al pasar el cruce apareces del otro lado.", FloorY, Signpost.Kind.Warning);
            AxonSurf surf5 = Surf(t5, t5 + len5, 7.2f, "¡Decusación! En los cruces las tres fibras se juntan: no te puedes cambiar ahí. Sales del lado contrario.");
            surf5.SetTramo(5);
            var crossings = new List<Vector2> { new Vector2(t5 + 170f, t5 + 186f), new Vector2(t5 + 370f, t5 + 386f) };
            foreach (Vector2 c in crossings) surf5.AddCrossing(c.x, c.y);
            FillSurf(surf5, t5, len5, 5, 505, crossings);

            // ---------- Tronco encefálico: la pelea final ----------
            Checkpoint(arenaFrom - 3f);
            Tip(arenaFrom - 2f, "TRONCO ENCEFÁLICO", "Aquí están los centros que controlan la RESPIRACIÓN: si el polio llega aquí, el cuerpo deja de respirar solo. ¡Acábalo!", FloorY, Signpost.Kind.Warning);
            Platform(arenaFrom + 7f, 2.7f, 3f);
            Platform(arenaTo - 7f, 2.7f, 3f);
            Platform((arenaFrom + arenaTo) * 0.5f, 4.6f, 3f);
        }

        /// <summary>El jefe de la Médula (vive todo el nivel; ver PolioBoss).</summary>
        private void PolioBossAt(float x, float arenaFrom, float arenaTo)
        {
            var go = new GameObject("Jefe_Poliovirus");
            go.transform.position = new Vector3(x, FloorY + 3f, 0f);
            var health = go.AddComponent<EnemyHealth>();
            SetupUtils.SetRef(health, "data", data.PoliovirusJefe);
            SetupUtils.SetRef(health, "effectivenessTable", data.Table);
            go.AddComponent<HealingKnight.Gameplay.Combat.Hurtbox>();
            go.AddComponent<PolioBoss>().Configure(arenaFrom, arenaTo, FloorY);
        }

        private static bool NearCrossing(float x, List<Vector2> crossings, float margin)
        {
            if (crossings == null) return false;
            foreach (Vector2 c in crossings) if (x > c.x - margin && x < c.y + margin) return true;
            return false;
        }

        /// <summary>
        /// Llena un surf de la médula con patrones (con semilla fija: siempre sale igual). Cada tramo usa los suyos y
        /// se pone más apretado; además reparte mielina, vacunas (desde el tramo 2) y puntos de regreso cada ~100 u.
        /// Deja libres los primeros 10 u (para subirse) y los cruces de la decusación.
        /// </summary>
        private void FillSurf(AxonSurf s, float from, float len, int tramo, int seed, List<Vector2> crossings = null)
        {
            var rnd = new System.Random(seed);
            float x = from + 10f, end = from + len - 7f;
            float nextMyelin = from + 55f, nextVaccine = from + 110f, nextResume = from + 100f;
            float gapMin = tramo == 1 ? 7f : tramo == 2 ? 6f : tramo == 3 ? 5f : 4.5f;
            float gapMax = gapMin + 3f;
            while (x < end)
            {
                if (NearCrossing(x, crossings, 4f)) { x += 1f; continue; }
                float progress = (x - from) / len;
                int[] pool;
                switch (tramo)
                {
                    case 1: pool = progress < 0.15f ? new[] { 0, 1 } : progress < 0.4f ? new[] { 0, 1, 2, 4 } : new[] { 0, 1, 2, 3, 4, 5, 6 }; break;
                    case 2: pool = new[] { 0, 1, 2, 3, 4, 5, 7, 8, 8 }; break;
                    case 3: pool = new[] { 9, 9, 10, 2, 3, 4, 1, 5 }; break;
                    case 4: pool = new[] { 3, 7, 5, 1, 4, 2 }; break;
                    default: pool = new[] { 1, 2, 3, 4, 5, 7, 8, 9, 10 }; break;
                }
                int pattern = pool[rnd.Next(pool.Length)];
                float width = PatternWidth(pattern);
                if (x + width > end) break;
                if (NearCrossing(x + width, crossings, 4f)) { x += 1f; continue; }
                PlacePattern(s, pattern, x, rnd);
                x += width + gapMin + (float)rnd.NextDouble() * (gapMax - gapMin);

                if (x >= nextMyelin) { s.AddMyelin(x - 2.5f, rnd.Next(3)); nextMyelin += 55f + rnd.Next(20); }
                if (tramo >= 2 && x >= nextVaccine) { s.AddVaccine(x - 1.5f, rnd.Next(3)); nextVaccine += 120f + rnd.Next(40); }
                if (x >= nextResume && !NearCrossing(x - 3f, crossings, 3f)) { s.AddResume(x - 3f); nextResume += 100f; }
            }
        }

        private static float PatternWidth(int pattern)
        {
            switch (pattern)
            {
                case 0: return 5f;   // línea de neurotransmisores
                case 1: return 4f;   // bloqueo: cámbiate
                case 2: return 4f;   // lesiones en las tres: salta
                case 3: return 4f;   // descarga en dos fibras
                case 4: return 6f;   // germen
                case 5: return 4f;   // pasillo: solo una fibra libre
                case 6: return 8f;   // escalera
                case 7: return 6f;   // descarga en las tres (a tiempo)
                case 8: return 9f;   // fibra muerta
                case 9: return 15f;  // nodos de Ranvier seguidos
                default: return 8f;  // campo de lesiones
            }
        }

        private static void PlacePattern(AxonSurf s, int pattern, float x, System.Random rnd)
        {
            int a = rnd.Next(3);
            int b = (a + 1 + rnd.Next(2)) % 3;
            int c = 3 - a - b;
            switch (pattern)
            {
                case 0:
                    s.AddLine(x, x + 4f, 4, a);
                    break;
                case 1:
                    s.AddBlock(x + 2f, a);
                    s.AddLine(x, x + 4f, 3, b);
                    break;
                case 2:
                    s.AddLesion(x + 1.5f, 1f, 0);
                    s.AddLesion(x + 2f, 1.1f, 1);
                    s.AddLesion(x + 1.5f, 1f, 2);
                    s.AddArc(x, x + 3.5f, 4, 1.7f, a);
                    break;
                case 3:
                {
                    int low = rnd.Next(2);
                    s.AddDischarge(x + 2f, 1.8f + (float)rnd.NextDouble() * 0.6f, 0.85f, (float)rnd.NextDouble() * 2f, low, low + 1);
                    s.AddLine(x, x + 4f, 3, low == 0 ? 2 : 0);
                    break;
                }
                case 4:
                    s.AddGerm(x + 2f, -1f, a);
                    s.AddLine(x + 3.5f, x + 6f, 3, a);
                    break;
                case 5:
                    s.AddBlock(x + 2f, a);
                    s.AddBlock(x + 2f, b);
                    s.AddLine(x, x + 4f, 3, c);
                    break;
                case 6:
                {
                    int down = rnd.Next(2) == 0 ? 1 : -1;
                    int first = down > 0 ? 0 : 2;
                    s.AddLine(x, x + 1f, 2, first);
                    s.AddLine(x + 3f, x + 4f, 2, 1);
                    s.AddLine(x + 6f, x + 7f, 2, 2 - first);
                    break;
                }
                case 7:
                    s.AddDischarge(x + 2f, 2f, 0.8f, (float)rnd.NextDouble() * 2f, 0, 2);
                    s.AddLine(x + 4f, x + 6f, 3, 1);
                    break;
                case 8:
                    s.AddDeadFiber(x, a, 8f);
                    s.AddLine(x, x + 7f, 5, b);
                    break;
                case 9:
                    for (int k = 0; k < 4; k++) s.AddNode(x + k * 4.5f, a);
                    s.AddLesion(x + 3f, 1f, b);
                    s.AddLesion(x + 11f, 1f, c);
                    break;
                default:
                    s.AddLesion(x, 1f, a);
                    s.AddLesion(x + 3f, 1.1f, b);
                    s.AddLesion(x + 6f, 1f, c);
                    s.AddArc(x - 1.5f, x + 2f, 4, 1.7f, a);
                    break;
            }
        }

        private void BuildCerebro()
        {
            // Rediseño (230 u): cada lóbulo tiene su regla. Occipital (vista): oscuridad con destellos. Temporal (oído):
            // plataformas al ritmo. Frontal (control): puzle de la red neuronal. Cerebelo (equilibrio): subibajas. Frontal
            // (planear): neuronas en orden (al azar). Parietal (espacio): espejos de luz. Ver LEEME "Cerebro".
            LevelManager manager = BuildLevelBase(230f + CerebroExtra, new LevelStyle
            {
                background = new Color(0.04f, 0.02f, 0.1f),
                wall = new Color(0.16f, 0.07f, 0.3f),
                floor = new Color(0.2f, 0.12f, 0.4f),
                floorEdge = NerveGlow,
                blob = new Color(0.4f, 0.3f, 0.8f, 0.3f),
                decor = Decor.Neurons,
                detail = new Color(0.35f, 0.65f, 1f, 0.7f),
                glow = new Color(0.75f, 0.5f, 1f, 1f), // luz del hipocampo al final
                platformStems = true
                ,backdrop = "Fondo_Cerebro",  // pintura estilo caricatura (circunvoluciones y red de neuronas)
                tissue = "Cerebro",           // tejido índigo con orilla azul
                pitLiquid = new Color(1f, 1f, 1f, 1f), // huecos con líquido magenta
                liquidDeep = new Color(0.3f, 0.06f, 0.36f, 0.95f),
                liquidSurface = new Color(0.86f, 0.36f, 0.82f, 0.8f),
                liquidOutline = new Color(0.12f, 0.03f, 0.16f, 1f),
                liquidCrest = new Color(1f, 0.8f, 0.96f, 0.95f)
            }, "NODO: Cerebro. Protege las neuronas azules: los disparos ENEMIGOS las dañan y las infectan. Las tuyas las atraviesan.",
                new Vector2(36f, 3f), new Vector2(44f, 3.5f), new Vector2(53f, 3f), new Vector2(66f, 22f), new Vector2(138f, 20f));

            new GameObject("SaludDelCerebro").AddComponent<BrainHealth>();
            Tip(1f, "ANTICONVULSIVO", "Tu cápsula regional es el ANTICONVULSIVO: calma neuronas rojas. Su bomba ({bomba}) protege a las neuronas 8 s.");

            // Tramo 1
            Arena("Tramo_1_Meningitis", 8f, 20f, "Acaba rápido con los virus: si sus disparos pegan en las neuronas, el cerebro sufre y se infectan.",
                W(0.6f, E(prefabs.Meningococo, data.Meningococo, 2), E(prefabs.Herpes, data.Herpes, 1)),
                W(1.0f, E(prefabs.Poliovirus, data.Poliovirus, 2), E(prefabs.Meningococo, data.Meningococo, 1, SpawnSide.Left)));
            Neuron(14f, 2.2f);
            Neuron(19.5f, 3.8f);
            Platform(11f, 2.4f, 2.4f);
            Platform(17f, 4.2f, 2.4f);
            Platform(22f, 2.4f, 2.4f);

            Tip(25f, "NEURONA ROJA", "Neurona ROJA hiperexcitada: suelta descargas y desgasta el cerebro. Cálmala con ANTICONVULSIVO (+5 cerebro).");
            RedNeuron(28f, 1.6f);
            Checkpoint(31f);

            // LÓBULO OCCIPITAL: a oscuras; los destellos de las neuronas muestran el camino.
            Darkness(32f, 62f);
            Platform(40f, 2.4f, 2f);
            Neuron(40f, 4f);
            Platform(49f, 3f, 2.4f);
            EnemyAt(prefabs.Meningococo, 50f, FloorY + 1f);
            // Secreto: el NERVIO ÓPTICO (entrada al Ojo), arriba, sobre el hueco. Se ve con los destellos.
            Platform(52.4f, 2.8f, 1.4f);
            Platform(55.5f, 4.6f, 1.8f);
            Sign(Signpost.Kind.Secret, 51.2f, FloorY, "?");   // pista: algo hay arriba
            SecretEntrance(55.5f, 5.7f, data.NerviosoOjo, "nervioso_ojo",
                "¡El NERVIO ÓPTICO! Por aquí la vista llega al cerebro... y se puede entrar al OJO.",
                "¿Otra vez al ojo? Silencio: que no te vean.", true);
            Neuron(58f, 2.2f);
            Checkpoint(63f);

            // LÓBULO TEMPORAL: plataformas al ritmo sobre un hueco largo.
            Tip(63f, "LÓBULO TEMPORAL", "Lóbulo TEMPORAL: aquí se procesa el sonido y la música. Las plataformas aparecen AL RITMO: escucha el golpe y salta.");
            Beat(new[] { new Vector3(67.5f, 1.8f, 2f), new Vector3(73f, 2.6f, 2f), new Vector3(78.5f, 1.8f, 2f), new Vector3(84f, 2.6f, 2f) },
                 new[] { new Vector3(70.2f, 2.6f, 2f), new Vector3(75.7f, 1.8f, 2f), new Vector3(81.2f, 2.6f, 2f), new Vector3(86.6f, 1.8f, 2f) }, 1.25f);
            Checkpoint(89f);

            // PUZLE · LÓBULO FRONTAL (control): la RED NEURONAL. Pisar una neurona cambia ella y sus vecinas; hay que
            // prenderlas todas. Caminar por el piso las pisa todas: hay que saltar las que no quieres tocar.
            Tip(89.6f, "CONTROL", "Lóbulo FRONTAL: el CONTROL (pensar antes de actuar). Al PISAR una neurona cambian ELLA y sus VECINAS conectadas. Préndelas todas.");
            NeuronGrid(94f, 4, 91.3f, 106.3f,
                "NODO: Red neuronal. Cada neurona que pisas se prende o se apaga junto con sus vecinas. ¡Enciéndelas todas! Si te enredas, pisa la roja.");
            Checkpoint(107.4f);

            // Tramo 2: pelea bajo la tormenta con neuronas en medio.
            Arena("Tramo_2_Encefalitis", 114f, 22f, "Herpes (encefalitis): se vuelve latente (invisible) y reaparece disparando en ráfaga. Antiviral.",
                W(0.6f, E(prefabs.Herpes, data.Herpes, 2), E(prefabs.Rabia, data.Rabia, 2, SpawnSide.Left)),
                W(1.0f, E(prefabs.Meningococo, data.Meningococo, 3, SpawnSide.Both), E(prefabs.Poliovirus, data.Poliovirus, 1)));
            Storm(111f, 134f);
            Neuron(119f, 1.1f);
            Neuron(124.5f, 3.4f);
            Neuron(130f, 1.8f);
            RedNeuron(116.5f, 3.6f);
            Platform(118f, 2.6f, 2.6f);
            Platform(123f, 4.4f, 2.6f);
            Platform(128.5f, 2.6f, 2.6f);
            Checkpoint(135f);

            // CEREBELO: subibajas sobre un hueco.
            Tip(135f, "CEREBELO", "CEREBELO: controla el equilibrio. Las plataformas son SUBIBAJAS: si te vas a la orilla se ladean y te resbalas. Cruza por el centro.");
            Tilt(141f, 2.2f, 4f);
            Tilt(147.5f, 3f, 4f);
            Tilt(154f, 2.2f, 4f);
            Checkpoint(159f);

            // LÓBULO FRONTAL (planear): el circuito de neuronas abre la compuerta. El orden sale al azar cada vez.
            FrontalPuzzle(176f, new[] { 2, 0, 3, 1 },
                new Vector2(163f, 3.2f), new Vector2(166.5f, 4.4f), new Vector2(170f, 3.2f), new Vector2(173.5f, 4.4f));
            // Cada neurona tiene su repisa (en el piso no se tocan por accidente).
            Platform(163f, 2.2f, 1.6f);
            Platform(166.5f, 3.4f, 1.6f);
            Platform(170f, 2.2f, 1.6f);
            Platform(173.5f, 3.4f, 1.6f);
            Checkpoint(177f);

            // PUZLE · LÓBULO PARIETAL (el espacio): ESPEJOS DE LUZ. Dispárale a los espejos para voltearlos y lleva el rayo
            // de la neurona de la izquierda a la receptora de la derecha. Solución: A "/", B "/", C "\", D "\" (E es de adorno).
            Tip(178.2f, "ESPACIO", "Lóbulo PARIETAL: el ESPACIO (dónde están las cosas y hacia dónde van). Dispárale a los ESPEJOS para voltearlos y lleva la luz a la neurona de la derecha.");
            MirrorBeams(182f, 197.5f,
                "NODO: Espejos de luz. Cada espejo desvía el rayo; dispárale para voltearlo. ¡Llévalo hasta la neurona receptora!",
                0, 0, new Vector2Int(1, 0), new Vector2Int(1, 2), new Vector2Int(3, 2), new Vector2Int(3, 0), new Vector2Int(2, 1));
            Checkpoint(198.6f);
            CerebroBody(198.6f);   // tramo nuevo: élite y minijefe (lo que sigue se recorre CerebroExtra)

            // Tramo 3 (clímax): la corteza.
            Arena("Tramo_3_Corteza", 202f + CerebroExtra, 24f, "NODO: Última zona antes del hipocampo. Muchos virus apuntando a las neuronas: sé rápido.",
                W(0.6f, E(prefabs.Meningococo, data.Meningococo, 4, SpawnSide.Both)),
                W(1.0f, E(prefabs.Herpes, data.Herpes, 2), E(prefabs.Rabia, data.Rabia, 2, SpawnSide.Left)),
                W(1.2f, E(prefabs.Herpes, data.Herpes, 1), E(prefabs.Poliovirus, data.Poliovirus, 3), E(prefabs.Meningococo, data.Meningococo, 2, SpawnSide.Left)));
            Storm(199f + CerebroExtra, 223f + CerebroExtra);
            Neuron(205f + CerebroExtra, 1.8f);
            Neuron(209.5f + CerebroExtra, 3.6f);
            Neuron(213.5f + CerebroExtra, 1.1f);
            Neuron(217.5f + CerebroExtra, 3.4f);
            Neuron(221f + CerebroExtra, 2f);
            RedNeuron(207.5f + CerebroExtra, 4.6f);
            RedNeuron(218.5f + CerebroExtra, 1.2f);
            Platform(207.5f + CerebroExtra, 2.6f, 2.4f);
            Platform(212f + CerebroExtra, 4.4f, 2.4f);
            Platform(216.5f + CerebroExtra, 2.6f, 2.4f);
            Platform(220.5f + CerebroExtra, 4.4f, 2.4f);

            SetupUtils.SetString(manager, "completeMessage",
                "NODO: Cerebro despejado... pero algo corre por los nervios hacia el hipocampo.");
            SetupUtils.SetFloat(manager, "completeDelay", 4.5f);
        }

        /// <summary>
        /// Alvéolo. Con 'breathOffset' (segundos) respira (BreathingPlatform: ciclo de 5.5 s, trampolín a 4 u
        /// cuando está inflado); con un valor negativo es fijo. Reglas: 5.5 u libres arriba, repisa destino
        /// a máximo 3.5 u del alvéolo y huecos de máximo 4.5 u.
        /// </summary>
        private void Alveolus(float centerX, float topY, float width, float breathOffset = -1f)
        {
            bool breathing = breathOffset >= 0f;
            const float thickness = 0.35f;
            var go = new GameObject("Alveolo_Plataforma");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(centerX, topY, 0f);
            go.layer = PhysicsLayers.Ground;

            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, thickness);
            box.offset = new Vector2(0f, -thickness * 0.5f);
            box.usedByEffector = true;
            var effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;

            Transform visual = SetupUtils.Child(go.transform, "Visual", Vector3.zero).transform;
            // Los que respiran son más rosados, para distinguirlos de los fijos.
            Color bubble = breathing ? new Color(1f, 0.62f, 0.85f, 0.8f) : new Color(0.9f, 0.75f, 0.95f, 0.75f);
            int count = Mathf.Max(2, Mathf.RoundToInt(width / 0.7f));
            for (int i = 0; i < count; i++)
            {
                float x = -width * 0.5f + (i + 0.5f) * width / count;
                float size = width / count * 1.35f;
                SetupUtils.SpriteChild(visual, "Burbuja" + i, PlaceholderArt.Circle, bubble,
                    new Vector3(x, -size * 0.35f, 0f), new Vector2(size, size), -90);
                SetupUtils.SpriteChild(visual, "Brillo" + i, PlaceholderArt.Circle, new Color(1f, 1f, 1f, 0.5f),
                    new Vector3(x - size * 0.18f, -size * 0.18f, 0f), new Vector2(size * 0.25f, size * 0.25f), -89);
            }
            SetupUtils.SpriteChild(visual, "Borde", PlaceholderArt.Square, currentStyle.glow.a > 0f ? currentStyle.glow : currentStyle.floorEdge,
                new Vector3(0f, -0.08f, 0f), new Vector2(width * 0.9f, 0.08f), -88);

            if (breathing)
            {
                var breath = go.AddComponent<BreathingPlatform>();
                SetupUtils.SetRef(breath, "visual", visual);
                SetupUtils.SetFloat(breath, "phaseOffset", Mathf.Clamp(breathOffset, 0f, 5.5f));
            }
        }

        // ---------- Letreros e indicaciones ----------
        //
        // Cada nivel lleva letreros con el estilo de su sistema:
        //  - Bienvenida con el nombre del órgano y Salida al final (automáticos).
        //  - Info donde se enseña algo nuevo: se ve desde lejos y al llegar NODO lo explica (Tip).
        //  - Peligro antes del primer hueco o lago y de los grandes, y "¡JEFE!" antes de cada jefe (automáticos).
        //  - Flechas cuando el camino sube o baja, y un "?" chiquito cerca de los pasajes secretos.
        // Arte: Art/Letreros/{Digestivo|Respiratorio|Nervioso}/Letrero_{Bienvenida|Info|Peligro|FlechaDerecha|
        // FlechaArriba|FlechaAbajo|Secreto|Salida}.png (tablero en blanco: la palabra la escribe el juego).
        // Sin dibujo se arman con figuras del color del sistema.

        private struct SignTheme { public string system, title, hazard, exit; }

        private SignTheme signTheme;
        private string currentScenePath;
        private bool IsCirculatory => currentScenePath != null && currentScenePath.Contains("/Circulatorio/");

        /// <summary>"Digestivo", "Respiratorio", "Nervioso" o "Circulatorio" según la carpeta de la escena.</summary>
        private string SystemOfScene()
        {
            if (currentScenePath == null) return "Digestivo";
            if (currentScenePath.Contains("/Final/")) return "Final";   // post-procesado morado del jefe final
            foreach (string s in new[] { "Respiratorio", "Nervioso", "Circulatorio", "Digestivo" })
                if (currentScenePath.Contains("/" + s + "/")) return s;
            return "Digestivo";
        }
        private Transform signRoot;
        private readonly List<Vector2> placedSigns = new List<Vector2>();
        private Vector2 currentSpawn;
        private float currentExitX;
        private Font signFont;

        private const string SignArtRoot = "Assets/_Project/Art/Letreros";
        private const string ShipArtPath = "Assets/_Project/Art/Nave/Nave_Capsula.png";

        private static SignTheme T(string system, string title, string hazard, string exit) =>
            new SignTheme { system = system, title = title, hazard = hazard, exit = exit };

        private static SignTheme SignThemeFor(string path)
        {
            if (path == EstomagoPath) return T("Digestivo", "ESTÓMAGO", "¡ÁCIDO!", "PÍLORO");
            if (path == DelgadoPath) return T("Digestivo", "INTESTINO DELGADO", "¡BILIS!", "COLON");
            if (path == GruesoPath) return T("Digestivo", "INTESTINO GRUESO", "¡CUIDADO!", "SALIDA");
            if (path == BocaPath) return T("Digestivo", "BOCA", "¡SALIVA!", "SALIDA");
            if (path == NarizPath) return T("Respiratorio", "NARIZ", "¡HUECO!", "TRÁQUEA");
            if (path == TraqueaPath) return T("Respiratorio", "TRÁQUEA", "¡HUECO!", "PULMONES");
            if (path == PulmonesPath) return T("Respiratorio", "PULMONES", "¡HUECO!", "SALIDA");
            if (path == AmigdalasPath) return T("Respiratorio", "AMÍGDALAS", "¡HUECO!", "SALIDA");
            if (path == MedulaPath) return T("Nervioso", "MÉDULA ESPINAL", "¡HUECO!", "CEREBRO");
            if (path == CerebroPath) return T("Nervioso", "CEREBRO", "¡HUECO!", "HIPOCAMPO");
            if (path == HipocampoPath) return T("Nervioso", "HIPOCAMPO", "¡HUECO!", "SALIDA");
            if (path == OjoPath) return T("Nervioso", "OJO", null, "SALIDA");
            if (path == BazoPath) return T("Circulatorio", "BAZO", "¡CUIDADO!", "ARTERIAS");
            if (path == CorazonPath) return T("Circulatorio", "CORAZÓN", "¡CUIDADO!", "AORTA");
            if (path == RinonPath) return T("Circulatorio", "RIÑÓN", "¡CUIDADO!", "SALIDA");
            if (path == FinalPath) return T("Nervioso", "PACIENTE 000", null, null);   // sin salida: se gana venciendo al jefe
            return new SignTheme();
        }

        private static string SignFile(Signpost.Kind kind)
        {
            switch (kind)
            {
                case Signpost.Kind.Welcome: return "Bienvenida";
                case Signpost.Kind.Warning: return "Peligro";
                case Signpost.Kind.ArrowRight: return "FlechaDerecha";
                case Signpost.Kind.ArrowUp: return "FlechaArriba";
                case Signpost.Kind.ArrowDown: return "FlechaAbajo";
                case Signpost.Kind.Secret: return "Secreto";
                case Signpost.Kind.Exit: return "Salida";
                default: return "Info";
            }
        }

        /// <summary>Ancho en el mundo de cada letrero (el alto sale del dibujo).</summary>
        private static float SignWidth(Signpost.Kind kind)
        {
            switch (kind)
            {
                case Signpost.Kind.Welcome: return 3.8f;
                case Signpost.Kind.Warning: return 2.3f;
                case Signpost.Kind.ArrowRight: return 2.3f;
                case Signpost.Kind.ArrowUp: return 1.5f;
                case Signpost.Kind.ArrowDown: return 1.6f;
                case Signpost.Kind.Secret: return 1.2f;
                case Signpost.Kind.Exit: return 2.5f;
                default: return 2.1f;
            }
        }

        /// <summary>
        /// Dónde va la palabra en cada dibujo: centro y tamaño como fracción del dibujo (x desde la izquierda,
        /// y desde abajo). Medido sobre el tablero en blanco de cada letrero (Tools: zona libre más grande).
        /// </summary>
        private static readonly Dictionary<string, Rect> SignTextAreas = new Dictionary<string, Rect>
        {
                { "Digestivo/Bienvenida", new Rect(0.496f, 0.713f, 0.623f, 0.239f) },
                { "Digestivo/Info", new Rect(0.488f, 0.613f, 0.629f, 0.231f) },
                { "Digestivo/Peligro", new Rect(0.581f, 0.714f, 0.411f, 0.286f) },
                { "Digestivo/Salida", new Rect(0.36f, 0.69f, 0.44f, 0.27f) },
                { "Digestivo/FlechaDerecha", new Rect(0.5f, 0.655f, 0.585f, 0.209f) },
                { "Digestivo/FlechaArriba", new Rect(0.504f, 0.628f, 0.358f, 0.338f) },
                { "Digestivo/FlechaAbajo", new Rect(0.519f, 0.684f, 0.332f, 0.359f) },
                { "Digestivo/Secreto", new Rect(0.798f, 0.686f, 0.198f, 0.304f) },
                { "Respiratorio/Bienvenida", new Rect(0.503f, 0.628f, 0.598f, 0.183f) },
                { "Respiratorio/Info", new Rect(0.5f, 0.585f, 0.72f, 0.2f) },
                { "Respiratorio/Peligro", new Rect(0.596f, 0.645f, 0.431f, 0.245f) },
                { "Respiratorio/Salida", new Rect(0.35f, 0.62f, 0.38f, 0.26f) },
                { "Respiratorio/FlechaDerecha", new Rect(0.511f, 0.635f, 0.536f, 0.215f) },
                { "Respiratorio/FlechaArriba", new Rect(0.488f, 0.611f, 0.305f, 0.331f) },
                { "Respiratorio/FlechaAbajo", new Rect(0.508f, 0.634f, 0.348f, 0.315f) },
                { "Respiratorio/Secreto", new Rect(0.237f, 0.568f, 0.223f, 0.248f) },
                { "Nervioso/Bienvenida", new Rect(0.501f, 0.662f, 0.575f, 0.223f) },
                { "Nervioso/Info", new Rect(0.5f, 0.6f, 0.7f, 0.2f) },
                { "Nervioso/Peligro", new Rect(0.576f, 0.639f, 0.383f, 0.239f) },
                { "Nervioso/Salida", new Rect(0.355f, 0.635f, 0.37f, 0.25f) },
                { "Nervioso/FlechaDerecha", new Rect(0.537f, 0.663f, 0.536f, 0.218f) },
                { "Nervioso/FlechaArriba", new Rect(0.503f, 0.688f, 0.31f, 0.333f) },
                { "Nervioso/FlechaAbajo", new Rect(0.48f, 0.696f, 0.285f, 0.333f) },
                { "Nervioso/Secreto", new Rect(0.305f, 0.633f, 0.153f, 0.251f) },
                { "Circulatorio/Bienvenida", new Rect(0.489f, 0.675f, 0.542f, 0.296f) },
                { "Circulatorio/Info", new Rect(0.433f, 0.57f, 0.558f, 0.194f) },
                { "Circulatorio/Peligro", new Rect(0.495f, 0.51f, 0.361f, 0.145f) },
                { "Circulatorio/Salida", new Rect(0.458f, 0.659f, 0.47f, 0.265f) },
                { "Circulatorio/FlechaDerecha", new Rect(0.499f, 0.653f, 0.494f, 0.262f) },
                { "Circulatorio/FlechaArriba", new Rect(0.502f, 0.605f, 0.492f, 0.171f) },
                { "Circulatorio/FlechaAbajo", new Rect(0.5f, 0.624f, 0.478f, 0.167f) },
                { "Circulatorio/Secreto", new Rect(0.481f, 0.751f, 0.352f, 0.184f) },
        };

        private static Rect SignTextArea(string system, Signpost.Kind kind)
        {
            return SignTextAreas.TryGetValue($"{system}/{SignFile(kind)}", out Rect r) ? r : new Rect(0.5f, 0.68f, 0.6f, 0.25f);
        }

        /// <summary>Colores de los letreros de figuras (mientras no hay dibujo) según el sistema.</summary>
        private void SignColors(Signpost.Kind kind, out Color post, out Color board, out Color ink)
        {
            Color line = new Color(0.18f, 0.05f, 0.1f);
            switch (signTheme.system)
            {
                case "Respiratorio": post = new Color(0.36f, 0.42f, 0.66f); board = new Color(0.9f, 0.96f, 1f); break;
                case "Nervioso": post = new Color(0.42f, 0.26f, 0.6f); board = new Color(0.95f, 0.9f, 1f); break;
                case "Circulatorio": post = new Color(0.55f, 0.1f, 0.16f); board = new Color(1f, 0.9f, 0.9f); break;
                default: post = new Color(0.62f, 0.27f, 0.32f); board = new Color(1f, 0.93f, 0.85f); break;
            }
            ink = line;
            if (kind == Signpost.Kind.Warning) { board = new Color(1f, 0.8f, 0.25f); ink = new Color(0.45f, 0.05f, 0.05f); }
            if (kind == Signpost.Kind.Exit) board = new Color(0.62f, 0.95f, 0.68f);
            if (kind == Signpost.Kind.Secret) board = new Color(0.85f, 0.75f, 1f);
        }

        /// <summary>
        /// Pone un letrero. Si cae dentro de un hueco o lago, se recorre a la orilla de antes.
        /// 'message' = lo que dice NODO al llegar (opcional). 'flip' voltea la flecha a la izquierda.
        /// </summary>
        private Signpost Sign(Signpost.Kind kind, float x, float y, string label, string message = null, bool flip = false)
        {
            if (signTheme.system == null) { if (!string.IsNullOrEmpty(message)) SetMessage(message, x); return null; }
            if (y <= FloorY + 0.1f)
                foreach (Vector2 cut in currentCuts)
                    if (x > cut.x - 0.6f && x < cut.x + cut.y + 0.6f) { x = cut.x - 1.2f; break; }
            // No encimar letreros: si ya hay uno pegado, este se recorre a la derecha.
            foreach (Vector2 other in placedSigns)
                if (Mathf.Abs(other.x - x) < 1.6f && Mathf.Abs(other.y - y) < 1.5f) { x = other.x + 1.8f; break; }
            placedSigns.Add(new Vector2(x, y));

            if (signRoot == null) signRoot = new GameObject("Letreros").transform;
            var go = new GameObject($"Letrero_{SignFile(kind)}" + (string.IsNullOrEmpty(label) ? "" : $"_{label}"));
            go.transform.SetParent(signRoot, false);
            go.transform.position = new Vector3(x, y, 0f);
            Transform board = SetupUtils.Child(go.transform, "Tablero", Vector3.zero).transform;

            Rect layout = SignTextArea(signTheme.system, kind);
            Sprite art = PrefabSetup.ArtByWidth($"{SignArtRoot}/{signTheme.system}/Letrero_{SignFile(kind)}.png", SignWidth(kind), new Vector2(0.5f, 0.015f));
            Vector2 center, size;
            SignColors(kind, out Color post, out Color boardColor, out Color ink);
            const int order = -30;
            if (art != null)
            {
                SpriteRenderer r = SetupUtils.SpriteChild(board, "Dibujo", art, Color.white, Vector3.zero, Vector2.one, order);
                r.flipX = flip;
                Vector2 b = art.bounds.size;
                float cx = flip ? 1f - layout.x : layout.x;
                center = new Vector2((cx - 0.5f) * b.x, (layout.y - 0.015f) * b.y);   // el pivote está en la base
                size = new Vector2(layout.width * b.x, layout.height * b.y);
                if (kind == Signpost.Kind.Secret) label = null;   // el dibujo ya trae el "?"
            }
            else PlaceholderSign(board, kind, flip, post, boardColor, order, out center, out size);

            var sign = go.AddComponent<Signpost>();
            sign.Configure(kind, label, message, board, center, size, ink, signFont,
                kind == Signpost.Kind.Secret ? 1.4f : 2.6f, order);
            return sign;
        }

        /// <summary>Letrero de figuras: poste y tablero redondeado con contorno (hasta que llegue el dibujo).</summary>
        private static void PlaceholderSign(Transform board, Signpost.Kind kind, bool flip, Color post, Color fill, int order,
            out Vector2 center, out Vector2 size)
        {
            Color line = new Color(0.18f, 0.05f, 0.1f);
            float w = 2f, h = 0.9f, y = 1.6f;
            switch (kind)
            {
                case Signpost.Kind.Welcome: w = 3.8f; h = 1.1f; y = 2.3f; break;
                case Signpost.Kind.Secret: w = 0.8f; h = 0.65f; y = 0.95f; break;
                case Signpost.Kind.ArrowUp:
                case Signpost.Kind.ArrowDown: w = 1.5f; h = 0.75f; break;
                case Signpost.Kind.Exit: w = 2.5f; h = 0.95f; y = 1.8f; break;
            }
            // Postes (dos en la bienvenida).
            float[] posts = kind == Signpost.Kind.Welcome ? new[] { -1.4f, 1.4f } : new[] { 0f };
            foreach (float px in posts)
            {
                SetupUtils.SpriteChild(board, "PosteContorno", PlaceholderArt.Square, line, new Vector3(px, -0.05f, 0f), new Vector2(0.3f, y + 0.05f), order);
                SetupUtils.SpriteChild(board, "Poste", PlaceholderArt.Square, post, new Vector3(px, 0f, 0f), new Vector2(0.17f, y - 0.05f), order + 1);
            }
            // La cápsula mide 1 x 0.5: por eso la altura va al doble.
            SetupUtils.SpriteChild(board, "TableroContorno", PlaceholderArt.Capsule, line, new Vector3(0f, y, 0f), new Vector2(w + 0.16f, (h + 0.16f) * 2f), order + 2);
            SetupUtils.SpriteChild(board, "Tablero", PlaceholderArt.Capsule, fill, new Vector3(0f, y, 0f), new Vector2(w, h * 2f), order + 3);
            SetupUtils.SpriteChild(board, "Brillo", PlaceholderArt.Capsule, new Color(1f, 1f, 1f, 0.35f), new Vector3(0f, y + h * 0.28f, 0f), new Vector2(w * 0.8f, h * 0.36f), order + 4);

            // Puntas de flecha.
            float dir = flip ? -1f : 1f;
            if (kind == Signpost.Kind.ArrowRight || kind == Signpost.Kind.Exit)
                Arrowhead(board, new Vector3(dir * (w * 0.5f + 0.12f), y, 0f), dir > 0 ? 0f : 180f, h, line, fill, order);
            if (kind == Signpost.Kind.ArrowUp) Arrowhead(board, new Vector3(0f, y + h * 0.5f + 0.12f, 0f), 90f, h, line, fill, order);
            if (kind == Signpost.Kind.ArrowDown) Arrowhead(board, new Vector3(0f, y - h * 0.5f - 0.12f, 0f), -90f, h, line, fill, order);
            if (kind == Signpost.Kind.Warning)
            {
                // Insignia "!" a la izquierda.
                SetupUtils.SpriteChild(board, "AlertaContorno", PlaceholderArt.Circle, line, new Vector3(-w * 0.5f, y + 0.05f, 0f), new Vector2(0.7f, 0.7f), order + 4);
                SetupUtils.SpriteChild(board, "Alerta", PlaceholderArt.Circle, new Color(0.9f, 0.2f, 0.15f), new Vector3(-w * 0.5f, y + 0.05f, 0f), new Vector2(0.56f, 0.56f), order + 5);
                SetupUtils.SpriteChild(board, "AlertaPalo", PlaceholderArt.SquareCentered, Color.white, new Vector3(-w * 0.5f, y + 0.12f, 0f), new Vector2(0.09f, 0.24f), order + 6);
                SetupUtils.SpriteChild(board, "AlertaPunto", PlaceholderArt.Circle, Color.white, new Vector3(-w * 0.5f, y - 0.09f, 0f), new Vector2(0.1f, 0.1f), order + 6);
                center = new Vector2(0.18f, y);
                size = new Vector2(w - 0.6f, h * 0.7f);
                return;
            }
            center = new Vector2(kind == Signpost.Kind.ArrowRight ? -dir * 0.1f : 0f, y);
            size = new Vector2(w * 0.86f, h * 0.7f);
            if (kind == Signpost.Kind.Welcome) size = new Vector2(w * 0.9f, h * 0.75f);
        }

        private static void Arrowhead(Transform board, Vector3 pos, float angle, float h, Color line, Color fill, int order)
        {
            Transform head = SetupUtils.Child(board, "Punta", pos).transform;
            head.localRotation = Quaternion.Euler(0f, 0f, angle + 45f);
            float s = h * 0.78f;
            SetupUtils.SpriteChild(head, "PuntaContorno", PlaceholderArt.SquareCentered, line, Vector3.zero, new Vector2(s + 0.16f, s + 0.16f), order + 2);
            SetupUtils.SpriteChild(head, "PuntaRelleno", PlaceholderArt.SquareCentered, fill, Vector3.zero, new Vector2(s, s), order + 3);
        }

        /// <summary>Letrero de información: se ve desde antes y NODO explica la mecánica al llegar.</summary>
        private Signpost Tip(float x, string label, string message, float y = FloorY, Signpost.Kind kind = Signpost.Kind.Info)
            => Sign(kind, x, y, label, message);

        /// <summary>Bienvenida, salida y avisos de peligro antes de huecos y lagos (al terminar de armar el nivel).</summary>
        private void FinishSigns()
        {
            if (signTheme.system == null) return;
            Sign(Signpost.Kind.Welcome, currentSpawn.x + 2.8f, FloorY, signTheme.title);
            if (!string.IsNullOrEmpty(signTheme.exit)) Sign(Signpost.Kind.Exit, currentExitX - 0.8f, FloorY, signTheme.exit);
            if (string.IsNullOrEmpty(signTheme.hazard)) return;

            float prevEnd = float.MinValue;
            for (int i = 0; i < currentCuts.Count; i++)
            {
                Vector2 cut = currentCuts[i];
                float x = cut.x - 1.3f;
                bool wanted = i == 0 || cut.y >= 9f;
                bool room = x - 0.7f > prevEnd && x > currentSpawn.x + 6f;
                bool alone = true;
                foreach (Vector2 other in placedSigns)
                    if (other.x > cut.x - 4.5f && other.x < cut.x + 0.5f && Mathf.Abs(other.y - FloorY) < 1.5f) { alone = false; break; }
                if (wanted && room && alone) Sign(Signpost.Kind.Warning, x, FloorY, signTheme.hazard);
                prevEnd = Mathf.Max(prevEnd, cut.x + cut.y);
            }
        }

        /// <summary>"¡JEFE!" antes de una arena con jefe (sus datos se llaman Jefe_...).</summary>
        private void BossSignIfNeeded(float triggerX, Wave[] waves)
        {
            if (signTheme.system == null || waves == null) return;
            foreach (Wave w in waves)
                foreach (SpawnEntry e in w.entries)
                    if (e.data != null && e.data.name.StartsWith("Jefe_") && !e.data.name.Contains("Virion"))
                    {
                        Sign(Signpost.Kind.Warning, triggerX - 2.4f, FloorY, "¡JEFE!");
                        return;
                    }
        }

        /// <summary>Mensaje de NODO que aparece al pasar por una X (tutoriales sin arena).</summary>
        private static void SetMessage(string text, float x)
        {
            var go = new GameObject("Mensaje");
            go.transform.position = new Vector3(x, FloorY, 0f);
            var trigger = go.AddComponent<MessageTrigger>();
            SetupUtils.SetString(trigger, "message", text);
        }

        // ---------- Sistema circulatorio: Arterias y venas (VUELO) ----------

        private const float AortaRadius = 3.9f;

        /// <summary>Interpola suave (curva S) entre puntos clave (x, valor).</summary>
        private static float SmoothKeys(float[] xs, float[] ys, float x)
        {
            if (x <= xs[0]) return ys[0];
            for (int i = 1; i < xs.Length; i++)
            {
                if (x > xs[i]) continue;
                float k = Mathf.InverseLerp(xs[i - 1], xs[i], x);
                return Mathf.Lerp(ys[i - 1], ys[i], k * k * (3f - 2f * k));
            }
            return ys[ys.Length - 1];
        }

        /// <summary>Centro del vaso (y de la cámara): plano en la aorta ascendente, sube al ARCO, baja a la descendente y
        /// en la panza ondula suave (sigue a la columna).</summary>
        private static float AortaCenterY(float x) =>
            SmoothKeys(new[] { -40f, 92f, 114f, 160f, 188f, 370f, 430f, 500f, 548f, 1200f },
                       new[] { 2.5f, 2.5f, 8f, 8f, 1f, 1f, -0.5f, 2f, 1f, 1f }, x);

        /// <summary>Radio del vaso: ancho en el ventrículo, angosto en la válvula aórtica, la aorta y la abdominal (más chica).</summary>
        private static float AortaRadiusAt(float x) =>
            SmoothKeys(new[] { -40f, 0.5f, 5.2f, 6.8f, 10f, 372f, 392f, 1200f }, new[] { 4.8f, 4.8f, 3.2f, 3.2f, AortaRadius, AortaRadius, 3.6f, 3.6f }, x);

        // La bifurcación: la aorta empieza a partirse en ForkStart y en ForkWide ya son las dos ilíacas.
        private const float ForkStart = 566f, ForkWide = 602f, IliacOffset = 5.6f;

        private static float ForkK(float x)
        {
            float k = Mathf.Clamp01((x - ForkStart) / (ForkWide - ForkStart));
            return k * k * (3f - 2f * k);
        }

        /// <summary>Centro de la ilíaca izquierda (la de arriba).</summary>
        private static float IliacUpY(float x) =>
            AortaCenterY(x) + IliacOffset * ForkK(x) + (x > ForkWide ? 1.1f * Mathf.Sin((x - ForkWide) * 0.05f) : 0f);

        /// <summary>Centro de la ilíaca derecha (la de abajo).</summary>
        private static float IliacDownY(float x) =>
            AortaCenterY(x) - IliacOffset * ForkK(x) - (x > ForkWide ? 1f * Mathf.Sin((x - ForkWide) * 0.043f) : 0f);

        private static float IliacUpR(float x) => Mathf.Lerp(AortaRadiusAt(x), 3f, ForkK(x));
        private static float IliacDownR(float x) => Mathf.Lerp(AortaRadiusAt(x), 3.4f, ForkK(x));

        /// <summary>Pared de arriba por fuera: la de la aorta y, después de partirse, la de la ilíaca izquierda.</summary>
        private static float OuterTopY(float x) => x < ForkStart ? AortaCenterY(x) + AortaRadiusAt(x) : IliacUpY(x) + IliacUpR(x);
        private static float OuterBottomY(float x) => x < ForkStart ? AortaCenterY(x) - AortaRadiusAt(x) : IliacDownY(x) - IliacDownR(x);

        /// <summary>
        /// Pared que sigue una función, con huecos donde salen ramas (x, medio ancho). 'lipUp' = pared de abajo (se
        /// recorre de izquierda a derecha); si no, pared de arriba (de derecha a izquierda), así la orilla queda adentro.
        /// </summary>
        private void WallWithGaps(System.Func<float, float> wallY, float fromX, float toX, bool lipUp, List<Vector2> gaps)
        {
            var xs = new List<float>();
            for (float x = fromX; x <= toX; x += 1f) xs.Add(x);
            foreach (Vector2 g in gaps) { xs.Add(g.x - g.y); xs.Add(g.x + g.y); }
            xs.Sort();
            if (!lipUp) xs.Reverse();
            var pts = new List<Vector2>();
            foreach (float x in xs)
            {
                bool gap = false;
                foreach (Vector2 g in gaps) if (x > g.x - g.y + 0.01f && x < g.x + g.y - 0.01f) gap = true;
                if (gap)
                {
                    if (pts.Count > 1) VesselWallAlong(pts);
                    pts.Clear();
                    continue;
                }
                if (pts.Count > 0 && Mathf.Abs(pts[pts.Count - 1].x - x) < 0.05f) continue;
                pts.Add(new Vector2(x, wallY(x)));
            }
            if (pts.Count > 1) VesselWallAlong(pts);
        }

        /// <summary>Tubito de una rama que sale del vaso (arriba o abajo) y la corriente que te jala hacia él.</summary>
        private void BranchTube(float x, float half, bool up, float pull)
        {
            float y = up ? OuterTopY(x) : OuterBottomY(x);
            float s = up ? 1f : -1f;
            // Las orillas miran hacia adentro del tubo.
            if (up)
            {
                VesselWall(new Vector2(x - half, y + 7f), new Vector2(x - half, y - 0.3f), 1.4f);
                VesselWall(new Vector2(x + half, y - 0.3f), new Vector2(x + half, y + 7f), 1.4f);
            }
            else
            {
                VesselWall(new Vector2(x - half, y + 0.3f), new Vector2(x - half, y - 7f), 1.4f);
                VesselWall(new Vector2(x + half, y - 7f), new Vector2(x + half, y + 0.3f), 1.4f);
            }
            Node("CorrienteRama", x, y - s * 1.6f).AddComponent<FlowZone>().Configure(new Vector2(half * 2f + 0.6f, 3.4f), new Vector2(0f, s * pull));
        }

        /// <summary>
        /// La "punta" que separa las ilíacas: la pared de abajo de la izquierda y la de arriba de la derecha, con tejido
        /// en medio. Cerca de la punta va en pedacitos (es delgada); luego en tramos largos.
        /// </summary>
        private void Divider(float tipX, float toX)
        {
            const float near = 28f;
            for (float x = tipX; x < tipX + near; x += 1f)
            {
                float thick = (IliacUpY(x) - IliacUpR(x)) - (IliacDownY(x) + IliacDownR(x));
                float depth = Mathf.Max(0.15f, thick * 0.5f + 0.05f);
                VesselWall(new Vector2(x, IliacUpY(x) - IliacUpR(x)), new Vector2(x + 1f, IliacUpY(x + 1f) - IliacUpR(x + 1f)), depth);
                VesselWall(new Vector2(x + 1f, IliacDownY(x + 1f) + IliacDownR(x + 1f)), new Vector2(x, IliacDownY(x) + IliacDownR(x)), depth);
            }
            var upperInner = new List<Vector2>();
            var lowerInner = new List<Vector2>();
            for (float x = tipX + near; x <= toX; x += 1f)
            {
                upperInner.Add(new Vector2(x, IliacUpY(x) - IliacUpR(x)));
                lowerInner.Insert(0, new Vector2(x, IliacDownY(x) + IliacDownR(x)));
            }
            VesselWallAlong(upperInner, 1.3f);
            VesselWallAlong(lowerInner, 1.3f);
            // Relleno del tejido de en medio (detrás de las paredes).
            if (tissueFill == null) return;
            for (float x = tipX + 1f; x <= toX; x += 1.5f)
            {
                float topY = IliacUpY(x) - IliacUpR(x), bottomY = IliacDownY(x) + IliacDownR(x);
                if (topY - bottomY < 0.3f) continue;
                TiledChild(environment, "TejidoEntreIliacas", tissueFill, new Vector3(x, topY, 0f), new Vector2(1.7f, topY - bottomY), -101, Color.white);
            }
        }

        /// <summary>Mensaje de NODO en el vuelo (cuando el centro de la pantalla llega a 'x'; con rama, solo en esa).</summary>
        private void FlightNote(float x, string text, int branch = 0) =>
            Node("MensajeVuelo", x, AortaCenterY(x)).AddComponent<FlightMessage>().Configure(text, branch);

        /// <summary>Suero intravenoso flotando en la sangre: cura y da una bomba. (Una bolsita de suero dibujada con figuras.)</summary>
        private void IVSerum(float x, float y)
        {
            var go = new GameObject("SueroIntravenoso");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(x, y, 0f);
            GameObject art = SetupUtils.Child(go.transform, "Dibujo", Vector3.zero);
            SetupUtils.SpriteChild(art.transform, "Contorno", PlaceholderArt.SquareCentered, new Color(0.08f, 0.15f, 0.3f), Vector3.zero, new Vector2(0.78f, 1.02f), 20);
            SetupUtils.SpriteChild(art.transform, "Bolsa", PlaceholderArt.SquareCentered, new Color(0.85f, 0.95f, 1f), Vector3.zero, new Vector2(0.66f, 0.9f), 21);
            SetupUtils.SpriteChild(art.transform, "Liquido", PlaceholderArt.SquareCentered, new Color(0.45f, 0.8f, 1f), new Vector3(0f, -0.15f, 0f), new Vector2(0.66f, 0.58f), 22);
            SetupUtils.SpriteChild(art.transform, "CruzH", PlaceholderArt.SquareCentered, Color.white, new Vector3(0f, -0.12f, 0f), new Vector2(0.34f, 0.1f), 23);
            SetupUtils.SpriteChild(art.transform, "CruzV", PlaceholderArt.SquareCentered, Color.white, new Vector3(0f, -0.12f, 0f), new Vector2(0.1f, 0.34f), 23);
            SetupUtils.SpriteChild(art.transform, "Tubo", PlaceholderArt.SquareCentered, new Color(0.85f, 0.95f, 1f, 0.9f), new Vector3(0f, -0.68f, 0f), new Vector2(0.07f, 0.4f), 21);
            SetupUtils.SpriteChild(go.transform, "Aura", PlaceholderArt.Circle, new Color(0.5f, 0.85f, 1f, 0.3f), Vector3.zero, new Vector2(1.7f, 1.7f), 19);
            var pickup = go.AddComponent<HealPickup>();
            pickup.Configure(art.transform, 30f, 1, "NODO: SUERO intravenoso: agua con sales directo a la sangre (así se cura a alguien deshidratado en el hospital). +Vida y +1 bomba.");
            SetupUtils.SetFloat(pickup, "radius", 1.2f);
        }

        /// <summary>
        /// Pared del vaso de 'a' a 'b' (tramo recto). La orilla brillante (endotelio) queda a la IZQUIERDA del recorrido
        /// (hacia adentro del vaso) y el grosor hacia la derecha. Es sólida (la nave choca) y su dibujo late un poquito.
        /// </summary>
        private void VesselWall(Vector2 a, Vector2 b, float depth = 7f)
        {
            Vector2 d = b - a;
            float len = d.magnitude + 0.3f;
            if (len < 0.35f) return;
            var go = new GameObject("ParedVaso");
            go.transform.SetParent(environment, false);
            go.transform.position = (Vector3)((a + b) * 0.5f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            go.layer = PhysicsLayers.Ground;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(len, depth);
            box.offset = new Vector2(0f, -depth * 0.5f);

            var art = new GameObject("Dibujo").transform;
            art.SetParent(go.transform, false);
            art.gameObject.AddComponent<HeartPulse>().Configure(HeartPulse.Mode.Throb, -0.07f);
            if (tissueFloor != null && tissueFill != null)
            {
                float strip = tissueFloor.bounds.size.y;
                TiledChild(art, "Tejido", tissueFloor, Vector3.zero, new Vector2(len, strip), -99, Color.white);
                TiledChild(art, "Relleno", tissueFill, new Vector3(0f, -strip + 0.01f, 0f), new Vector2(len, depth + 1f - strip), -100, Color.white);
            }
            else
            {
                SetupUtils.SpriteChild(art, "Relleno", PlaceholderArt.Square, new Color(0.55f, 0.08f, 0.14f), new Vector3(0f, -depth, 0f), new Vector2(len, depth), -100);
                SetupUtils.SpriteChild(art, "Orilla", PlaceholderArt.Square, new Color(0.95f, 0.35f, 0.4f), new Vector3(0f, -0.25f, 0f), new Vector2(len, 0.25f), -99);
            }
        }

        /// <summary>
        /// Una pared que sigue una curva: se muestrea cada unidad y se juntan los tramos casi rectos (menos piezas).
        /// 'points' va en el sentido en que la orilla queda a la izquierda.
        /// </summary>
        private void VesselWallAlong(List<Vector2> points, float depth = 7f)
        {
            if (points.Count < 2) return;
            int start = 0;
            for (int end = 2; end <= points.Count; end++)
            {
                bool last = end == points.Count;
                bool straight = !last;
                if (!last)
                {
                    Vector2 a = points[start], b = points[end];
                    for (int k = start + 1; k < end && straight; k++)
                    {
                        // Distancia del punto intermedio a la línea a→b.
                        Vector2 ab = b - a, ap = points[k] - a;
                        float dist = Mathf.Abs(ab.x * ap.y - ab.y * ap.x) / Mathf.Max(0.001f, ab.magnitude);
                        straight = dist < 0.025f && ab.magnitude < 24f;
                    }
                }
                if (straight) continue;
                VesselWall(points[start], points[end - 1], depth);
                start = end - 1;
            }
        }

        /// <summary>Coágulo de plaquetas (lo dibuja aquí con figuras de relleno). 'full' tapa todo el vaso.</summary>
        private ClotGate Clot(float x, float centerY, Vector2 size, bool full, string message)
        {
            GameObject go = Node(full ? "CoaguloCompleto" : "CoaguloPegado", x, centerY);
            var art = new GameObject("Dibujo").transform;
            art.SetParent(go.transform, false);
            var rnd = new System.Random(Mathf.RoundToInt(x * 13f));
            Color outline = new Color(0.32f, 0.12f, 0.36f), platelet = new Color(0.82f, 0.62f, 0.92f), light = new Color(0.95f, 0.82f, 1f);
            int count = Mathf.RoundToInt(size.x * size.y * 1.6f);
            for (int i = 0; i < count; i++)
            {
                float px = ((float)rnd.NextDouble() - 0.5f) * size.x * 0.9f;
                float py = ((float)rnd.NextDouble() - 0.5f) * size.y * 0.95f;
                float s = 0.45f + (float)rnd.NextDouble() * 0.45f;
                SetupUtils.SpriteChild(art, "Plaqueta", PlaceholderArt.Circle, outline, new Vector3(px, py, 0f), new Vector2(s * 1.25f, s * 1.05f), 3);
                SetupUtils.SpriteChild(art, "Plaqueta", PlaceholderArt.Circle, platelet, new Vector3(px, py, 0f), new Vector2(s, s * 0.8f), 4);
                SetupUtils.SpriteChild(art, "Brillo", PlaceholderArt.Circle, light, new Vector3(px - s * 0.15f, py + s * 0.12f, 0f), new Vector2(s * 0.3f, s * 0.18f), 5);
            }
            // Hilos de fibrina que amarran a las plaquetas.
            for (int i = 0; i < Mathf.RoundToInt(size.y * 1.5f); i++)
            {
                float py = ((float)rnd.NextDouble() - 0.5f) * size.y;
                float ang = ((float)rnd.NextDouble() - 0.5f) * 70f;
                SetupUtils.SpriteChild(art, "Fibrina", PlaceholderArt.SquareCentered, new Color(1f, 0.95f, 0.8f, 0.85f),
                    new Vector3(0f, py, 0f), new Vector2(size.x * 1.1f, 0.07f), 6).transform.localRotation = Quaternion.Euler(0f, 0f, ang);
            }

            var health = go.AddComponent<EnemyHealth>();
            SetupUtils.SetRef(health, "data", data.Plaquetas);
            SetupUtils.SetRef(health, "effectivenessTable", data.Table);
            var hurt = go.AddComponent<HealingKnight.Gameplay.Combat.Hurtbox>();
            SetupUtils.SetVector2(hurt, "offset", Vector2.zero);
            SetupUtils.SetVector2(hurt, "size", size);
            if (full)
            {
                go.layer = PhysicsLayers.Ground;
                go.AddComponent<BoxCollider2D>().size = size;
            }
            ClotGate gate = go.AddComponent<ClotGate>();
            gate.Configure(full, size, message);
            return gate;
        }

        // ---------- Tramo 3: la arteria FEMORAL enferma (placas de colesterol) ----------

        // Las ilíacas terminan en BranchEndX; un fundido a negro y sigue la femoral (una sola: "la pierna").
        private const float BranchEndX = 774f, FemoralStart = 806f, FemoralRadius = 3.4f;

        // Tramos 4–6, después de la femoral: CAPILARES (con carriles), VENAS de la pierna (la cámara gira: se juega hacia
        // ARRIBA) y la VENA CAVA con el jefe Plasmodium.
        private const float BedStart = 1222f, BedLanesStart = 1232f, BedLanesEnd = 1430f, VeinStart = 1462f;
        private const float VaricesFrom = 1650f, VaricesTo = 1732f, CavaStart = 1868f;
        private static readonly float[] CapillaryLanes = { -2.9f, 0f, 2.9f };

        private static float Smooth01(float a, float b, float x)
        {
            float k = Mathf.Clamp01((x - a) / (b - a));
            return k * k * (3f - 2f * k);
        }

        /// <summary>Centro del vaso de la femoral en adelante: la femoral ondula, los capilares van rectos y la vena serpentea.</summary>
        private static float FemoralCenterY(float x)
        {
            float femoral = 1f + 1.6f * Mathf.Sin((x - FemoralStart) * 0.035f);
            if (x < 1180f) return femoral;
            if (x < BedStart) return Mathf.Lerp(femoral, 1f, Smooth01(1180f, BedStart, x));
            if (x < VeinStart) return 1f;
            float vein = 1f + 2.2f * Mathf.Sin((x - VeinStart) * 0.018f);
            float k = Smooth01(VeinStart, VeinStart + 30f, x) * (1f - Smooth01(1830f, CavaStart, x));
            return Mathf.Lerp(1f, vein, k);
        }

        /// <summary>Radio del vaso: femoral 3.4, capilares (todo el lecho) 4, venas 5 (se hinchan en las várices) y cava 8.8
        /// (casi todo lo ancho de la pantalla girada: la vena más grande del cuerpo).</summary>
        private static float VesselRadius(float x)
        {
            if (x < 1206f) return FemoralRadius;
            if (x < BedStart) return Mathf.Lerp(FemoralRadius, 4f, Smooth01(1206f, BedStart, x));
            if (x < 1440f) return 4f;
            if (x < 1470f) return Mathf.Lerp(4f, 5f, Smooth01(1440f, 1470f, x));
            float r = 5f;
            if (x > VaricesFrom && x < VaricesTo)
                r += 2.1f * Mathf.Sin(Mathf.PI * (x - VaricesFrom) / (VaricesTo - VaricesFrom)) * (1f + 0.22f * Mathf.Sin(x * 0.45f));
            if (x > 1836f) r = Mathf.Lerp(r, 8.8f, Smooth01(1836f, CavaStart, x));
            return r;
        }

        private static float FemoralTopY(float x) => FemoralCenterY(x) + VesselRadius(x);
        private static float FemoralBottomY(float x) => FemoralCenterY(x) - VesselRadius(x);

        /// <summary>
        /// Domo de colesterol (dibujo + colisionador): mitad de un óvalo de 'width' x 'height' que sale de la pared. El
        /// dibujo va DETRÁS de las paredes del vaso, así la orilla (endotelio) tapa su base y parece que crece de ella.
        /// </summary>
        private void PlaqueDome(GameObject go, float width, float height, int seed)
        {
            go.layer = PhysicsLayers.Ground;
            var pts = new List<Vector2> { new Vector2(width * 0.5f, -0.9f) };
            for (int i = 0; i <= 14; i++)
            {
                float a = Mathf.PI * i / 14f;
                pts.Add(new Vector2(Mathf.Cos(a) * width * 0.5f, Mathf.Sin(a) * height));
            }
            pts.Add(new Vector2(-width * 0.5f, -0.9f));
            go.AddComponent<PolygonCollider2D>().points = pts.ToArray();

            var art = new GameObject("Dibujo").transform;
            art.SetParent(go.transform, false);
            Color outline = new Color(0.5f, 0.3f, 0.06f), fat = new Color(1f, 0.84f, 0.42f), core = new Color(1f, 0.94f, 0.66f);
            SetupUtils.SpriteChild(art, "Contorno", PlaceholderArt.Circle, outline, Vector3.zero, new Vector2(width + 0.2f, height * 2f + 0.2f), -105);
            SetupUtils.SpriteChild(art, "Placa", PlaceholderArt.Circle, fat, Vector3.zero, new Vector2(width, height * 2f), -104);
            // Núcleo de grasa (más claro) y gotitas de colesterol; arriba, la "capa fibrosa" un poco más oscura.
            SetupUtils.SpriteChild(art, "Nucleo", PlaceholderArt.Circle, core, new Vector3(0f, height * 0.3f, 0f), new Vector2(width * 0.6f, height * 0.9f), -103);
            var rnd = new System.Random(seed);
            int drops = Mathf.RoundToInt(width * height * 0.9f);
            for (int i = 0; i < drops; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI, r = (float)rnd.NextDouble() * 0.8f;
                float size = 0.16f + (float)rnd.NextDouble() * 0.2f;
                SetupUtils.SpriteChild(art, "Gota", PlaceholderArt.Circle, new Color(1f, 0.72f, 0.2f, 0.85f),
                    new Vector3(Mathf.Cos(a) * r * width * 0.45f, Mathf.Sin(a) * r * height * 0.85f + 0.15f, 0f), Vector2.one * size, -102);
            }
            SetupUtils.SpriteChild(art, "Brillo", PlaceholderArt.Circle, new Color(1f, 1f, 0.9f, 0.55f),
                new Vector3(-width * 0.18f, height * 0.72f, 0f), new Vector2(width * 0.3f, height * 0.16f), -101);
        }

        /// <summary>
        /// PLACA DE COLESTEROL pegada a la pared de la femoral (abajo, o arriba girada 180°): sólida, estrecha el paso y se
        /// encoge con cada golpe hasta romperse (PlaqueBump). Donde dos casi se tocan solo pasas ENCOGIDO.
        /// </summary>
        private void Plaque(float x, bool top, float width, float height, string message = null)
        {
            GameObject go = Node(top ? "PlacaColesterol_Arriba" : "PlacaColesterol", x, top ? FemoralTopY(x) : FemoralBottomY(x));
            if (top) go.transform.rotation = Quaternion.Euler(0f, 0f, 180f);
            PlaqueDome(go, width, height, Mathf.RoundToInt(x * 7f));
            var health = go.AddComponent<EnemyHealth>();
            SetupUtils.SetRef(health, "data", data.PlacaColesterol);
            SetupUtils.SetRef(health, "effectivenessTable", data.Table);
            var hurt = go.AddComponent<HealingKnight.Gameplay.Combat.Hurtbox>();
            SetupUtils.SetVector2(hurt, "offset", new Vector2(0f, (top ? -height : height) * 0.5f));
            SetupUtils.SetVector2(hurt, "size", new Vector2(width * 0.9f, height));
            go.AddComponent<PlaqueBump>().Configure(width, height, top, message);
        }

        /// <summary>Dos placas frente a frente (arriba y abajo) que dejan un hueco de 'gap' en medio.</summary>
        private void PlaqueNarrow(float x, float width, float gap, string message = null)
        {
            float h = (FemoralRadius * 2f - gap) * 0.5f;
            Plaque(x, false, width, h, message);
            Plaque(x, true, width, h);
        }

        /// <summary>
        /// Coágulo que se va FORMANDO en la femoral: dos mitades crecen desde las paredes hasta cerrarse en 'seconds'.
        /// Si lo disuelves antes (o pasas por el hueco) sigues; si se cierra, tapa todo y detiene la pantalla.
        /// </summary>
        private void FormingClot(float x, float seconds, string message)
        {
            float cy = FemoralCenterY(x);
            var size = new Vector2(2.4f, VesselRadius(x) * 2f + 1f);
            GameObject go = Node("CoaguloFormandose", x, cy);
            go.layer = PhysicsLayers.Ground;
            var art = new GameObject("Dibujo").transform;
            art.SetParent(go.transform, false);
            var rnd = new System.Random(Mathf.RoundToInt(x * 11f));
            Color outline = new Color(0.32f, 0.12f, 0.36f), platelet = new Color(0.82f, 0.62f, 0.92f), light = new Color(0.95f, 0.82f, 1f);
            foreach (int side in new[] { 1, -1 })
            {
                // Cada mitad tiene su pivote en la pared: al crecer (escala en Y) avanza hacia el centro.
                var half = new GameObject(side > 0 ? "MitadArriba" : "MitadAbajo").transform;
                half.SetParent(art, false);
                half.localPosition = new Vector3(0f, side * size.y * 0.5f, 0f);
                int count = Mathf.RoundToInt(size.x * size.y * 1.3f);
                for (int i = 0; i < count; i++)
                {
                    float px = ((float)rnd.NextDouble() - 0.5f) * size.x * 0.9f;
                    float py = -side * (float)rnd.NextDouble() * size.y * 0.48f;
                    float sz = 0.45f + (float)rnd.NextDouble() * 0.45f;
                    SetupUtils.SpriteChild(half, "Plaqueta", PlaceholderArt.Circle, outline, new Vector3(px, py, 0f), new Vector2(sz * 1.25f, sz * 1.05f), 3);
                    SetupUtils.SpriteChild(half, "Plaqueta", PlaceholderArt.Circle, platelet, new Vector3(px, py, 0f), new Vector2(sz, sz * 0.8f), 4);
                    SetupUtils.SpriteChild(half, "Brillo", PlaceholderArt.Circle, light, new Vector3(px - sz * 0.15f, py + sz * 0.12f, 0f), new Vector2(sz * 0.3f, sz * 0.18f), 5);
                }
                for (int i = 0; i < 4; i++)
                {
                    float py = -side * (0.4f + i * 0.9f);
                    SetupUtils.SpriteChild(half, "Fibrina", PlaceholderArt.SquareCentered, new Color(1f, 0.95f, 0.8f, 0.85f),
                        new Vector3(0f, py, 0f), new Vector2(size.x * 1.1f, 0.07f), 6).transform.localRotation =
                        Quaternion.Euler(0f, 0f, ((float)rnd.NextDouble() - 0.5f) * 60f);
                }
            }
            var health = go.AddComponent<EnemyHealth>();
            SetupUtils.SetRef(health, "data", data.Plaquetas);
            SetupUtils.SetRef(health, "effectivenessTable", data.Table);
            var hurt = go.AddComponent<HealingKnight.Gameplay.Combat.Hurtbox>();
            SetupUtils.SetVector2(hurt, "offset", Vector2.zero);
            SetupUtils.SetVector2(hurt, "size", size);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
            box.enabled = false;   // se prende cuando se cierra (ClotGate)
            go.AddComponent<ClotGate>().Configure(false, size, message, seconds);
        }

        /// <summary>El minijefe: la PLACA DE ATEROMA, pegada a la pared de abajo (casi tapa la arteria).</summary>
        private void AtheromaBossAt(float x)
        {
            float height = FemoralRadius * 2f - 0.75f;   // arriba queda un hueco donde no cabes ni encogido
            // Con dibujo, la placa mide lo que el dibujo (a lo alto debe tapar casi toda la arteria); sin dibujo, 8 de ancho.
            float aspect = BossArtAspect("Ateroma");
            float width = aspect > 0f ? Mathf.Max(8f, (height + 0.15f) / aspect) : 8f;
            GameObject go = Node("Jefe_PlacaDeAteroma", x, FemoralBottomY(x));
            PlaqueDome(go, width, height, 1104);
            // Unas células espumosas pegadas a la placa (de adorno) y grietas en la capa fibrosa.
            Transform art = go.transform.Find("Dibujo");
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(-2.2f + i * 1.5f, 1.2f + (i % 2) * 1.4f, 0f);
                SetupUtils.SpriteChild(art, "Espumosa", PlaceholderArt.Circle, new Color(0.55f, 0.42f, 0.3f), p, Vector2.one * 1.05f, -101);
                SetupUtils.SpriteChild(art, "Espumosa", PlaceholderArt.Circle, new Color(1f, 0.93f, 0.78f), p, Vector2.one * 0.9f, -100);
                for (int k = 0; k < 4; k++)
                    SetupUtils.SpriteChild(art, "Grasa", PlaceholderArt.Circle, new Color(1f, 0.8f, 0.3f), p + new Vector3(-0.2f + (k % 2) * 0.35f, -0.18f + (k / 2) * 0.32f, 0f), Vector2.one * 0.2f, -99);
            }
            for (int i = 0; i < 3; i++)
                SetupUtils.SpriteChild(art, "Grieta", PlaceholderArt.SquareCentered, new Color(0.5f, 0.3f, 0.06f, 0.9f),
                    new Vector3(-1.6f + i * 1.4f, height * 0.82f - i * 0.25f, 0f), new Vector2(0.9f, 0.08f), -99).transform.localRotation =
                    Quaternion.Euler(0f, 0f, -30f + i * 25f);
            // Ojos enojados (es un minijefe de caricatura).
            foreach (int side in new[] { -1, 1 })
            {
                var eye = new Vector3(-0.9f + side * 0.55f, height * 0.6f, 0f);
                SetupUtils.SpriteChild(art, "Ojo", PlaceholderArt.Circle, Color.white, eye, new Vector2(0.62f, 0.7f), -99);
                SetupUtils.SpriteChild(art, "Pupila", PlaceholderArt.Circle, new Color(0.15f, 0.05f, 0.05f), eye + new Vector3(-0.1f, -0.05f, 0f), new Vector2(0.3f, 0.36f), -98);
                SetupUtils.SpriteChild(art, "Ceja", PlaceholderArt.SquareCentered, new Color(0.45f, 0.25f, 0.05f), eye + new Vector3(0f, 0.45f, 0f), new Vector2(0.7f, 0.14f), -98)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, side * -18f);
            }
            BossDrawing(go, art, "Ateroma", width, new Vector2(0.5f, 0.02f), -100);   // si hay dibujo, reemplaza las figuras
            var health = go.AddComponent<EnemyHealth>();
            SetupUtils.SetRef(health, "data", data.AteromaJefe);
            SetupUtils.SetRef(health, "effectivenessTable", data.Table);
            var hurt = go.AddComponent<HealingKnight.Gameplay.Combat.Hurtbox>();
            SetupUtils.SetVector2(hurt, "offset", new Vector2(0f, height * 0.5f));
            SetupUtils.SetVector2(hurt, "size", new Vector2(width * 0.75f, height));
            go.AddComponent<AtheromaBoss>().Configure(width, height, prefabs.EnemyProjectile, prefabs.CelulaEspumosa, data.Plaquetas, data.Table);
        }

        /// <summary>Anillo de ADRENALINA (acelera, invencible, embistes) o BETABLOQUEADOR (todo más lento un rato).</summary>
        private void SpeedPad(float x, float y, FlightSpeedPad.Kind kind, string message = null, int branch = 0) =>
            Node(kind == FlightSpeedPad.Kind.Adrenaline ? "Anillo_Adrenalina" : "Anillo_Betabloqueador", x, y)
                .AddComponent<FlightSpeedPad>().Configure(kind, message, branch);

        /// <summary>SANGRE ESPESA de 'fromX' a 'toX': la pantalla y la nave van lentas (sin dash).</summary>
        private void ThickBlood(float fromX, float toX, float centerY, float halfHeight, string message, int branch = 0) =>
            Node("SangreEspesa", (fromX + toX) * 0.5f, centerY).AddComponent<ThickBloodZone>().Configure(fromX, toX, halfHeight, message, branch);

        // ---------- Tramos 4–6: piezas ----------

        /// <summary>
        /// Vena que llega a la cava por un lado (arriba o abajo): un tubito y una corriente que te empuja hacia adentro
        /// (la sangre ENTRA a la cava) y un poco hacia adelante.
        /// </summary>
        private void SideVein(float x, float half, bool up, float push)
        {
            float y = up ? FemoralTopY(x) : FemoralBottomY(x);
            float s = up ? 1f : -1f;
            if (up)
            {
                VesselWall(new Vector2(x - half, y + 7f), new Vector2(x - half, y - 0.3f), 1.4f);
                VesselWall(new Vector2(x + half, y - 0.3f), new Vector2(x + half, y + 7f), 1.4f);
            }
            else
            {
                VesselWall(new Vector2(x - half, y + 0.3f), new Vector2(x - half, y - 7f), 1.4f);
                VesselWall(new Vector2(x + half, y - 7f), new Vector2(x + half, y + 0.3f), 1.4f);
            }
            Node("CorrienteQueLlega", x, y - s * 1.8f).AddComponent<FlowZone>().Configure(new Vector2(half * 2f + 1.2f, 3.6f), new Vector2(push * 0.5f, -s * push));
        }

        /// <summary>
        /// Tejido entre dos capilares (separa los carriles): una barra sólida de 'x0' a 'x1' con su orilla brillante
        /// arriba y abajo y las puntas redondas.
        /// </summary>
        private void CapillaryDivider(float x0, float x1, float y, float half)
        {
            if (x1 - x0 < 0.5f) return;
            var go = new GameObject("TejidoEntreCapilares");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3((x0 + x1) * 0.5f, y, 0f);
            go.layer = PhysicsLayers.Ground;
            go.AddComponent<BoxCollider2D>().size = new Vector2(x1 - x0, half * 2f);
            var art = new GameObject("Dibujo").transform;
            art.SetParent(go.transform, false);
            art.gameObject.AddComponent<HeartPulse>().Configure(HeartPulse.Mode.Throb, -0.05f);
            float len = x1 - x0;
            Color fill = new Color(0.62f, 0.12f, 0.2f), lip = new Color(0.98f, 0.5f, 0.55f);
            if (tissueFill != null) TiledChild(art, "Relleno", tissueFill, new Vector3(0f, half, 0f), new Vector2(len, half * 2f), -100, Color.white);
            else SetupUtils.SpriteChild(art, "Relleno", PlaceholderArt.SquareCentered, fill, Vector3.zero, new Vector2(len, half * 2f), -100);
            SetupUtils.SpriteChild(art, "OrillaArriba", PlaceholderArt.SquareCentered, lip, new Vector3(0f, half - 0.05f, 0f), new Vector2(len, 0.12f), -99);
            SetupUtils.SpriteChild(art, "OrillaAbajo", PlaceholderArt.SquareCentered, lip, new Vector3(0f, -half + 0.05f, 0f), new Vector2(len, 0.12f), -99);
            foreach (int side in new[] { -1, 1 })
            {
                SetupUtils.SpriteChild(art, "PuntaOrilla", PlaceholderArt.Circle, lip, new Vector3(side * len * 0.5f, 0f, 0f), Vector2.one * (half * 2f + 0.1f), -101);
                SetupUtils.SpriteChild(art, "Punta", PlaceholderArt.Circle, fill, new Vector3(side * len * 0.5f, 0f, 0f), Vector2.one * half * 2f, -100);
            }
        }

        /// <summary>Divisor de carriles con huecos (para cambiarte de carril): 'gaps' son (x, medio ancho).</summary>
        private void CapillaryDividerWithGaps(float y, float half, float[] gapXs, float gapHalf)
        {
            float x = BedLanesStart;
            foreach (float g in gapXs)
            {
                CapillaryDivider(x, g - gapHalf, y, half);
                x = g + gapHalf;
            }
            CapillaryDivider(x, BedLanesEnd, y, half);
        }

        /// <summary>Bultito de tejido (un pericito) que angosta un capilar: sólido; para pasar hay que ENCOGERSE.</summary>
        private void TissueBump(float x, float wallY, bool fromTop, float width, float height)
        {
            GameObject go = Node(fromTop ? "Pericito_Arriba" : "Pericito", x, wallY);
            if (fromTop) go.transform.rotation = Quaternion.Euler(0f, 0f, 180f);
            go.layer = PhysicsLayers.Ground;
            var pts = new List<Vector2> { new Vector2(width * 0.5f, -0.5f) };
            for (int i = 0; i <= 10; i++)
            {
                float a = Mathf.PI * i / 10f;
                pts.Add(new Vector2(Mathf.Cos(a) * width * 0.5f, Mathf.Sin(a) * height));
            }
            pts.Add(new Vector2(-width * 0.5f, -0.5f));
            go.AddComponent<PolygonCollider2D>().points = pts.ToArray();
            var art = new GameObject("Dibujo").transform;
            art.SetParent(go.transform, false);
            SetupUtils.SpriteChild(art, "Contorno", PlaceholderArt.Circle, new Color(0.4f, 0.06f, 0.12f), Vector3.zero, new Vector2(width + 0.16f, height * 2f + 0.16f), -98);
            SetupUtils.SpriteChild(art, "Pericito", PlaceholderArt.Circle, new Color(0.9f, 0.45f, 0.5f), Vector3.zero, new Vector2(width, height * 2f), -97);
            SetupUtils.SpriteChild(art, "Nucleo", PlaceholderArt.Circle, new Color(0.65f, 0.25f, 0.35f), new Vector3(0f, height * 0.45f, 0f), new Vector2(width * 0.35f, height * 0.45f), -96);
        }

        /// <summary>Célula sin oxígeno pegada a una pared del capilar (se pone rosita si pasas cerca).</summary>
        private void OxygenCellAt(float x, float y) => Node("CelulaSinOxigeno", x, y).AddComponent<OxygenCell>();

        /// <summary>Válvula de la vena de la pierna (se abre con la bomba muscular; 'broken' = rota, en las várices).</summary>
        private void ValveAt(float x, float delay, bool broken = false) =>
            Node(broken ? "ValvulaRota" : "ValvulaVenosa", x, FemoralCenterY(x)).AddComponent<VenousValve>().Configure(VesselRadius(x) - 0.05f, delay, broken);

        /// <summary>Mensaje de NODO con letrero grande arriba.</summary>
        private void FlightBannerNote(float x, string banner, Color color, string text = null)
        {
            var m = Node("MensajeVuelo", x, FemoralCenterY(x)).AddComponent<FlightMessage>();
            m.Configure(text);
            m.ConfigureBanner(banner, color);
        }

        // ================= TRAMO 4: CAPILARES =================
        private void BuildCapillaries()
        {
            float c = 1f;   // centro del lecho de capilares
            Checkpoint(1214f);
            FlightNote(1218f, "CAPILARES: tan delgados que los glóbulos rojos pasan en FILA, uno por uno. Aquí la sangre va MÁS LENTO que en " +
                "ningún otro lado: así le da tiempo de soltar el OXÍGENO.");
            FlightBannerNote(1226f, "CAPILARES", new Color(1f, 0.75f, 0.8f));
            // Tres carriles separados por tejido, con huecos para cambiarte de carril.
            CapillaryDividerWithGaps(c + 1.45f, 0.35f, new[] { 1262f, 1314f, 1366f, 1412f }, 1.9f);
            CapillaryDividerWithGaps(c - 1.45f, 0.35f, new[] { 1288f, 1340f, 1392f }, 1.9f);

            // Células sin oxígeno en las paredes de cada carril.
            FlightNote(1236f, "Esas células AZULES de las paredes se están quedando sin OXÍGENO. Pásales CERCA: se ponen rositas y te curan " +
                "un poco. Cámbiate de carril para llegarles a todas.");
            float[] lane0 = { 1244f, 1278f, 1320f, 1358f, 1400f };
            float[] lane1 = { 1252f, 1298f, 1334f, 1374f, 1420f };
            float[] lane2 = { 1262f, 1306f, 1342f, 1388f };
            for (int i = 0; i < lane0.Length; i++) OxygenCellAt(lane0[i], c - 4f + 0.35f);
            for (int i = 0; i < lane1.Length; i++) OxygenCellAt(lane1[i], (i % 2 == 0 ? c - 1.1f + 0.3f : c + 1.1f - 0.3f));
            for (int i = 0; i < lane2.Length; i++) OxygenCellAt(lane2[i], c + 4f - 0.35f);

            // Pericitos que angostan los carriles: ahí solo cabes encogido.
            FlightNote(1292f, "¡Se angosta! Mantén {fijar} para ENCOGERTE y pasar.");
            TissueBump(1302f, c - 1.1f, false, 2.2f, 0.6f);
            TissueBump(1352f, c + 4f, true, 2.2f, 0.6f);
            TissueBump(1380f, c - 4f, false, 2.2f, 0.6f);
            TissueBump(1406f, c + 1.1f, true, 2.2f, 0.6f);

            // Pocos enemigos: es la calma antes de las venas.
            var k1 = Spec(prefabs.SAureus, 1, FlightPattern.Hover, 2.9f, 0f, 2f);
            k1.hoverX = 5.5f; k1.hoverTime = 5f; k1.fireEveryBeats = 2;
            k1.message = "Una bacteria se atoró en un capilar. Desde el mismo carril le das; los glóbulos de enfrente te tapan las balas.";
            FlightWaveAt(1270f, k1);
            var k2 = Spec(prefabs.Ldl, 4, FlightPattern.Line, -2.9f, 0f, 3f);
            k2.interval = 0.6f;
            FlightWaveAt(1326f, k2);
            var k3 = Spec(prefabs.Neumococo, 3, FlightPattern.Line, 0f, 0f, 3.2f);
            k3.interval = 0.7f;
            FlightWaveAt(1360f, k3);
            var k4 = Spec(prefabs.SAureus, 2, FlightPattern.Hover, -2.9f, 5.8f, 2f);
            k4.hoverX = 5.5f; k4.hoverTime = 4.5f; k4.fireEveryBeats = 2; k4.interval = 0.4f;
            FlightWaveAt(1392f, k4);
            Checkpoint(1340f);

            // Los capilares se juntan en una vénula y la pantalla gira: de aquí en adelante, HACIA ARRIBA.
            FlightNote(1434f, "Los capilares se juntan en VENAS. La sangre ya soltó el oxígeno y regresa al CORAZÓN... y en la pierna " +
                "eso es CUESTA ARRIBA. ¡Ahora ARRIBA es adelante!");
            FlightBannerNote(1452f, "¡HACIA ARRIBA!", new Color(1f, 0.9f, 0.6f));
        }

        // ================= TRAMO 5: VENAS DE LA PIERNA (hacia arriba) =================
        private void BuildLegVeins()
        {
            Checkpoint(1474f);
            Node("Gravedad", 1660f, FemoralCenterY(1660f)).AddComponent<GravityPull>().Configure(1474f, 1842f, 1.4f);
            FlightNote(1478f, "VENAS de la pierna: la sangre SUBE contra la GRAVEDAD (te jala hacia abajo). Mantén ARRIBA.");
            Node("BombaMuscular", 1560f, FemoralCenterY(1560f)).AddComponent<MusclePump>().Configure(1490f, 1646f, 4.2f);
            FlightNote(1488f, "VÁLVULAS: se abren cuando el MÚSCULO de la pantorrilla aprieta la vena (¡bomba!) y se cierran para que la " +
                "sangre no se regrese. Cruza cuando estén ABIERTAS. (Por eso caminar ayuda a la circulación.)");
            ValveAt(1504f, 0f);
            ValveAt(1530f, 0.3f);
            Checkpoint(1540f);
            ValveAt(1556f, 0.6f);
            var v1 = Spec(prefabs.SAureus, 2, FlightPattern.Line, 2f, -4f, 2.4f);
            v1.splitPrefab = prefabs.SAureusCoco; v1.splitCount = 2; v1.interval = 0.5f;
            FlightWaveAt(1546f, v1);

            // Picadura de mosquito: entran los esporozoítos del Plasmodium (la malaria).
            FlightNote(1566f, "¡Te picó un MOSQUITO en la pierna! Metió ESPOROZOÍTOS de PLASMODIUM, el parásito de la MALARIA. " +
                "Van rapidísimo: ¡ANTIPARASITARIO!");
            var m1 = Spec(prefabs.Esporozoito, 5, FlightPattern.Line, 3f, -1.5f, 6f);
            m1.warn = true; m1.interval = 0.35f;
            FlightWaveAt(1570f, m1);
            var m2 = Spec(prefabs.Esporozoito, 4, FlightPattern.Chase, 2f, -1.3f, 2.8f);
            m2.hoverTime = 5f; m2.interval = 0.5f;
            FlightWaveAt(1580f, m2);
            ValveAt(1588f, 0.9f);
            Checkpoint(1598f);
            var m3 = Spec(prefabs.Esporozoito, 6, FlightPattern.Line, -3f, 1.2f, 6.5f);
            m3.warn = true; m3.interval = 0.3f;
            FlightWaveAt(1604f, m3);
            ValveAt(1616f, 1.2f);
            ValveAt(1640f, 1.5f);
            SpeedPad(1647f, FemoralCenterY(1647f), FlightSpeedPad.Kind.BetaBlocker);

            // ---------- Várices: válvulas rotas, sangre que se regresa, remolinos y un coágulo (trombosis) ----------
            FlightNote(1652f, "VÁRICES: aquí las válvulas están ROTAS. La sangre se REGRESA, se estanca y hace REMOLINOS; por eso la " +
                "vena se hincha.");
            FlightBannerNote(1656f, "VÁRICES", new Color(0.8f, 0.6f, 1f));
            ValveAt(1664f, 0f, true);
            Node("SangreQueSeRegresa", 1670f, FemoralCenterY(1670f)).AddComponent<FlowZone>().Configure(new Vector2(10f, VesselRadius(1670f) * 2f), new Vector2(-2.6f, 0f));
            Node("Remolino", 1678f, FemoralCenterY(1678f) + 2.6f).AddComponent<FlowSwirl>().Configure(3f, 5.5f, true);
            Node("Remolino", 1692f, FemoralCenterY(1692f) - 2.8f).AddComponent<FlowSwirl>().Configure(3.2f, 5.5f, false);
            ThickBlood(1684f, 1712f, FemoralCenterY(1698f), 5.5f,
                "Sangre ESTANCADA: no circula, se pone espesa y todo va lento (sin dash).");
            ValveAt(1702f, 0f, true);
            Node("SangreQueSeRegresa", 1708f, FemoralCenterY(1708f)).AddComponent<FlowZone>().Configure(new Vector2(10f, VesselRadius(1708f) * 2f), new Vector2(-2.6f, 0f));
            Node("Remolino", 1716f, FemoralCenterY(1716f) + 2f).AddComponent<FlowSwirl>().Configure(2.8f, 5f, true);
            var vx = Spec(prefabs.Neumococo, 3, FlightPattern.Swoop, 1.5f, 1.4f, 2.6f);
            vx.edge = FlightEdge.Top; vx.interval = 0.5f;
            FlightWaveAt(1690f, vx);
            FormingClot(1726f, 2.2f, "¡TROMBOSIS! La sangre estancada forma COÁGULOS en las venas. ¡ANTICOAGULANTE antes de que se cierre! " +
                "(Por eso en los viajes largos hay que pararse y caminar.)");
            Checkpoint(1740f);

            // ---------- Más arriba: válvulas sanas otra vez ----------
            Node("BombaMuscular", 1790f, FemoralCenterY(1790f)).AddComponent<MusclePump>().Configure(1744f, 1840f, 3.8f);
            ValveAt(1756f, 0f);
            var v2 = Spec(prefabs.SAureus, 2, FlightPattern.Hover, 2.5f, -5f, 2.4f);
            v2.hoverX = 3.6f; v2.hoverTime = 4f; v2.fireEveryBeats = 2; v2.interval = 0.3f;
            FlightWaveAt(1764f, v2);
            ValveAt(1782f, 0.3f);
            IVSerum(1792f, FemoralCenterY(1792f) - 2f);
            Checkpoint(1796f);
            var v3 = Spec(prefabs.Esporozoito, 5, FlightPattern.Line, 0f, 0f, 6f);
            v3.warn = true; v3.interval = 0.35f;
            FlightWaveAt(1800f, v3);
            ValveAt(1810f, 0.6f);
            var v4 = Spec(prefabs.Neumococo, 4, FlightPattern.Line, 3f, -2f, 3f);
            v4.interval = 0.4f;
            FlightWaveAt(1818f, v4);
            ValveAt(1834f, 0.9f);
        }

        // ================= TRAMO 6: VENA CAVA y el PLASMODIUM =================
        private void BuildVenaCava(float endX)
        {
            Checkpoint(1846f);
            FlightNote(1860f, "Se une la vena de la OTRA pierna: ahora es la VENA CAVA INFERIOR, ¡la vena más grande del cuerpo!");
            FlightBannerNote(1868f, "VENA CAVA", new Color(0.7f, 0.75f, 1f));
            FlightNote(1890f, "Dato: la sangre de las venas NO es azul. Es rojo oscuro; solo se VE azul a través de la piel.");
            SpeedPad(1898f, FemoralCenterY(1898f) + 2f, FlightSpeedPad.Kind.Adrenaline);
            var c1 = Spec(prefabs.Merozoito, 6, FlightPattern.Line, 4f, -1.6f, 3.2f);
            c1.amplitude = 0.8f; c1.frequency = 0.5f; c1.interval = 0.3f;
            c1.message = "MEROZOÍTOS: el Plasmodium ya se metió a los glóbulos rojos, se multiplicó y los está REVENTANDO. ¡Antiparasitario!";
            FlightWaveAt(1910f, c1);
            var c2 = Spec(prefabs.Esporozoito, 6, FlightPattern.Line, -4f, 1.6f, 6.5f);
            c2.warn = true; c2.interval = 0.3f;
            FlightWaveAt(1928f, c2);
            Checkpoint(1940f);
            var c3 = Spec(prefabs.SAureus, 3, FlightPattern.Hover, 4.5f, -4.5f, 2.6f);
            c3.hoverX = 3.4f; c3.hoverTime = 5f; c3.fireEveryBeats = 2; c3.shots = 3; c3.spreadDegrees = 24f; c3.interval = 0.3f;
            FlightWaveAt(1948f, c3);
            FlightNote(1956f, "Aquí llegan las venas RENALES: la sangre que ya limpiaron los RIÑONES. Te empujan hacia el centro.");
            var c4 = Spec(prefabs.Merozoito, 5, FlightPattern.Chase, 3f, -1.5f, 2.6f);
            c4.hoverTime = 5f; c4.interval = 0.5f;
            FlightWaveAt(1976f, c4);
            var c5 = Spec(prefabs.Neumococo, 6, FlightPattern.Swoop, 0.5f, 0.75f, 3f);
            c5.edge = FlightEdge.Bottom; c5.interval = 0.35f;
            FlightWaveAt(1994f, c5);
            FlightNote(2006f, "Las venas HEPÁTICAS: la sangre que pasó por el HÍGADO. (Ahí es donde el Plasmodium se esconde primero.)");
            SpeedPad(2028f, FemoralCenterY(2028f) - 2f, FlightSpeedPad.Kind.BetaBlocker);
            var c6 = Spec(prefabs.Merozoito, 8, FlightPattern.Line, 0f, 0f, 3.6f);
            c6.amplitude = 3f; c6.frequency = 0.6f; c6.interval = 0.3f;
            FlightWaveAt(2034f, c6);
            IVSerum(2046f, FemoralCenterY(2046f));
            Checkpoint(2052f);

            FlightNote(2066f, "NODO: Muchos glóbulos rojos dando vueltas... y uno tiene algo morado ADENTRO. Ten listo el ANTIPARASITARIO.");
            Checkpoint(2084f);
            PlasmodiumBossAt(2108f);

            FlightNote(2136f, "¡Lo lograste! La vena cava desemboca en la AURÍCULA DERECHA del corazón: diste la vuelta completa al cuerpo.");
            FlightBannerNote(2160f, "¡AL CORAZÓN!", new Color(1f, 0.5f, 0.55f));
        }

        /// <summary>El jefe: el Plasmodium escondido en un anillo de glóbulos rojos, a media vena cava.</summary>
        /// <summary>
        /// Jefe con figuras armadas aquí ('art'): si existe Art/Jefes/&lt;jefe&gt;/&lt;jefe&gt;_Normal.png, quita las figuras y
        /// pone el dibujo con sus poses (BossPoses). Sin PNG no hace nada.
        /// </summary>
        /// <summary>Alto / ancho del dibujo Normal de un jefe (0 si todavía no hay dibujo).</summary>
        private static float BossArtAspect(string boss)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Jefes/{boss}/{boss}_Normal.png");
            return tex != null && tex.width > 0 ? (float)tex.height / tex.width : 0f;
        }

        private static void BossDrawing(GameObject go, Transform art, string boss, float width, Vector2 pivot, int order)
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Jefes/{boss}/{boss}_Normal.png") == null) return;
            var old = new List<GameObject>();
            foreach (Transform child in art) old.Add(child.gameObject);
            foreach (GameObject child in old) Object.DestroyImmediate(child);
            SpriteRenderer drawn = SetupUtils.SpriteChild(art, "DibujoJefe", null, Color.white, Vector3.zero, Vector2.one, order);
            PrefabSetup.AddBossPoses(go, boss, boss, width, pivot, order, drawn);
        }

        private void PlasmodiumBossAt(float x)
        {
            GameObject go = Node("Jefe_Plasmodium", x, FemoralCenterY(x));
            var health = go.AddComponent<EnemyHealth>();
            SetupUtils.SetRef(health, "data", data.PlasmodiumJefe);
            SetupUtils.SetRef(health, "effectivenessTable", data.Table);
            var hurt = go.AddComponent<HealingKnight.Gameplay.Combat.Hurtbox>();
            SetupUtils.SetVector2(hurt, "offset", Vector2.zero);
            SetupUtils.SetVector2(hurt, "size", new Vector2(1.7f, 1.7f));
            PrefabSetup.AddBossPoses(go, "Plasmodium", "Plasmodium", 2.1f, new Vector2(0.5f, 0.5f), 18);   // el dibujo lo pone el jefe
            go.AddComponent<PlasmodiumBoss>().Configure(prefabs.EnemyProjectile, prefabs.Merozoito);
        }

        private FlightWaveSpec Spec(EnemyHealth prefab, int count, FlightPattern pattern, float entry, float step, float speed)
        {
            return new FlightWaveSpec
            {
                prefab = prefab, count = count, pattern = pattern, entry = entry, entryStep = step, speed = speed,
                projectilePrefab = prefabs.EnemyProjectile
            };
        }

        /// <summary>Power-up de vuelo: entra por la derecha cuando la pantalla llega a 'x' (a la altura 'screenY' de la pantalla).</summary>
        private void FlightPowerUpAt(float x, FlightPowerKind kind, float screenY, int branch = 0) =>
            Node("PowerUp_" + kind, x, 0f).AddComponent<FlightPowerUp>().Configure(kind, screenY, branch);

        private void FlightWaveAt(float triggerX, FlightWaveSpec spec) =>
            Node("OleadaVuelo", triggerX, AortaCenterY(triggerX)).AddComponent<FlightWave>().Configure(spec);

        private void BuildArteriasVenas()
        {
            // ARTERIAS Y VENAS (vuelo). Tramos hechos:
            //  TRAMO 1 — la AORTA (0–360):
            //   1) Ventrículo (inicio quieto) y válvula aórtica que se abre con cada latido.
            //   2) Aorta ascendente: sepsis (S. aureus, neumococo) entre el tráfico de glóbulos rojos.
            //   3) Arco aórtico: sube, de arriba salen sus ramas (te jalan) y de ahí bajan enemigos.
            //      Al bajar, el primer COÁGULO completo: tutorial del ANTICOAGULANTE.
            //   4) Aorta descendente: coágulos pegados a la pared, TAQUICARDIA y el enjambre final.
            //  TRAMO 2 — AORTA ABDOMINAL e ILÍACAS (360–780):
            //   5) Pasa el diafragma; las ramas a los órganos de la panza jalan hacia arriba y hacia abajo
            //      (tronco celíaco, mesentéricas y las RENALES, que jalan fuerte). Llega el meningococo: rapidísimo, con aviso.
            //   6) La aorta se parte en las dos ILÍACAS: escoges por arriba o por abajo de la punta.
            //      Arriba (izquierda): más rápida, más enemigos y suero. Abajo (derecha): más coágulos y glóbulos.
            //  TRAMO 3 — la arteria FEMORAL enferma (806–1206), después de un fundido a negro (las dos ilíacas no se juntan;
            //  sigues por "una pierna"):
            //   7) PLACAS de colesterol pegadas a las paredes (sólidas, se encogen a balazos), bolitas de colesterol LDL y
            //      células espumosas. Dos placas frente a frente: solo pasas ENCOGIDO (o rompiéndolas).
            //   8) Coágulos que se van FORMANDO (disuélvelos antes de que se cierren) y una placa rota con coágulo encima.
            //   9) Minijefe: la PLACA DE ATEROMA (detiene la pantalla; a la mitad se rompe y le sale un coágulo).
            //  TRAMOS 4–6 — capilares, VENAS de la pierna (la pantalla gira: PRIMER tramo hacia arriba) y la VENA CAVA
            //  con el jefe Plasmodium.
            //  TRAMO 7 — el CORAZÓN (horizontal otra vez, CavaEnd–ChaseStart): la arritmia suelta un coágulo...
            //  TRAMO 8 — la persecución por la AORTA y la CARÓTIDA (SEGUNDO tramo hacia arriba) con el jefe del sistema,
            //  EL GRAN TROMBO, antes de que llegue al cerebro. (Antes era un nivel aparte.)
            // Todo es relativo a la cámara, que avanza sola por el centro del vaso (FlightRoute).
            const float startX = -10f, endX = ChaseStart + 710f;
            const float length = endX - startX;
            LevelManager manager = BuildLevelBase(length, new LevelStyle
            {
                background = new Color(0.2f, 0.02f, 0.05f),
                wall = new Color(0.35f, 0.04f, 0.08f),
                floor = new Color(0.6f, 0.1f, 0.15f),
                floorEdge = new Color(0.95f, 0.35f, 0.4f),
                decor = Decor.None,
                tissue = "Arteria",
                flight = true
            }, "NODO: Sistema circulatorio. Estás DENTRO del ventrículo izquierdo del corazón, en la NANOCÁPSULA. " +
               "{disparar} dispara, {bomba} lanza un MISIL, {dash} hace un dash y mantener {fijar} te ENCOGE. Espera el latido...");

            // Fondo: sangre oscura que late, glóbulos lejanos y rayitas de velocidad (AmbientLife, tema Blood).
            var back = new GameObject("Fondo");
            back.transform.SetParent(environment, false);
            var backRenderer = back.AddComponent<SpriteRenderer>();
            backRenderer.sprite = PlaceholderArt.SquareCentered;
            backRenderer.color = new Color(0.36f, 0.04f, 0.08f);
            backRenderer.sortingOrder = -300;
            back.AddComponent<LevelBackdrop>().Configure(startX, endX);
            back.AddComponent<AmbientLife>().Configure(AmbientLife.Theme.Blood, 40);

            new GameObject("Latido").AddComponent<Heartbeat>().Configure(84f);

            // ---------- Geometría: la aorta, sus ramas y la bifurcación en las ilíacas ----------
            float tipX = ForkStart;
            for (float x = ForkStart; x < ForkWide; x += 0.1f)
                if (IliacUpY(x) - IliacUpR(x) >= IliacDownY(x) + IliacDownR(x)) { tipX = x; break; }
            float decisionX = tipX + 7f;

            // Camino de la cámara: el centro de la aorta hasta un poco después de la punta; luego la rama que escojas.
            var main = new List<Vector2>();
            for (float x = -0.4f; x < decisionX; x += 2f) main.Add(new Vector2(x, AortaCenterY(x)));
            main.Add(new Vector2(decisionX, AortaCenterY(decisionX)));
            var upper = new List<Vector2>();
            var lower = new List<Vector2>();
            for (float x = decisionX + 2f; x < BranchEndX; x += 2f)
            {
                float k = Mathf.SmoothStep(0f, 1f, (x - decisionX) / 14f);
                upper.Add(new Vector2(x, Mathf.Lerp(AortaCenterY(x), IliacUpY(x), k)));
                lower.Add(new Vector2(x, Mathf.Lerp(AortaCenterY(x), IliacDownY(x), k)));
            }
            upper.Add(new Vector2(BranchEndX, IliacUpY(BranchEndX)));
            lower.Add(new Vector2(BranchEndX, IliacDownY(BranchEndX)));
            var route = new GameObject("RutaDeVuelo").AddComponent<FlightRoute>();
            route.practiceLaunch = true;
            route.ConfigureShipArt(PrefabSetup.ArtByWidth(ShipArtPath, 2.3f));   // null si todavía no hay dibujo
            route.Configure(main.ToArray(), 3.1f, 2.2f);
            // La velocidad SUBE por zonas (sale "¡MÁS RÁPIDO!"): de 3.1 en la aorta ascendente a 5.2 en el sprint final.
            route.ConfigureSpeeds(new[]
            {
                new Vector2(-40f, 3.1f), new Vector2(96f, 3.1f),     // aorta ascendente
                new Vector2(118f, 3.4f), new Vector2(192f, 3.4f),    // arco
                new Vector2(214f, 3.8f), new Vector2(366f, 3.8f),    // aorta descendente
                new Vector2(392f, 4.1f), new Vector2(566f, 4.1f),    // aorta abdominal
                new Vector2(606f, 4.4f), new Vector2(BranchEndX + 10f, 4.4f),   // ilíacas
                new Vector2(FemoralStart, 4.6f), new Vector2(1112f, 4.6f),       // femoral
                new Vector2(1130f, 5.2f), new Vector2(1190f, 5.2f),   // después del minijefe: sprint
                new Vector2(1224f, 2.6f), new Vector2(1430f, 2.6f),   // capilares: lo MÁS LENTO de todo el cuerpo
                new Vector2(1466f, 3f), new Vector2(1736f, 3f),       // venas de la pierna (hacia arriba)
                new Vector2(1752f, 3.3f), new Vector2(1850f, 3.3f),
                new Vector2(1876f, 3.7f), new Vector2(CavaEnd, 3.7f), // vena cava
                new Vector2(CavaEnd + 14f, 3.1f), new Vector2(ChaseStart - 4f, 3.1f),   // el corazón
                new Vector2(ChaseStart, 3.3f), new Vector2(ChaseStart + 200f, 3.3f),    // la persecución del gran trombo
                new Vector2(ChaseStart + 230f, 3.7f), new Vector2(ChaseStart + 420f, 3.7f),
                new Vector2(ChaseStart + 450f, 4.1f)
            });
            // La pantalla GIRA dos veces: al salir de los capilares se vuela hacia ARRIBA (la pierna, rumbo al corazón); en el
            // corazón se endereza; y al salir por la aorta tras el coágulo vuelve a girar (la carótida, rumbo al cerebro).
            route.ConfigureRoll(new[]
            {
                new Vector2(1446f, 0f), new Vector2(1472f, -90f), new Vector2(CavaEnd, -90f), new Vector2(CavaEnd + 22f, 0f),
                new Vector2(ChaseStart - 6f, 0f), new Vector2(ChaseStart + 18f, -90f)
            });
            route.ConfigureFork(upper.ToArray(), lower.ToArray(), new Vector2(tipX, AortaCenterY(tipX)), 1.15f,
                "Ilíaca IZQUIERDA: la sangre corre más rápido aquí. Más enemigos... y suero.",
                "Ilíaca DERECHA: más coágulos y más glóbulos rojos. Ten listo el ANTICOAGULANTE.");
            // Al acabar la ilíaca: fundido y sigue la femoral (tramo 3).
            var femoral = new List<Vector2>();
            for (float x = FemoralStart; x < endX - 6f; x += 2f) femoral.Add(new Vector2(x, TailCenterY(x)));
            femoral.Add(new Vector2(endX - 6f, TailCenterY(endX - 6f)));
            route.ConfigureContinuation(femoral.ToArray(),
                "Arteria FEMORAL: la que lleva sangre a la pierna. ¡Pero está ENFERMA!");

            // Ramas: (x, medio ancho). Arriba: las del arco (cabeza y brazos), el tronco celíaco y la renal izquierda.
            // Abajo: la mesentérica superior, la renal derecha y la mesentérica inferior.
            var topGaps = new List<Vector2> { new Vector2(121f, 1.4f), new Vector2(134f, 1.4f), new Vector2(147f, 1.4f), new Vector2(398f, 1.2f), new Vector2(452f, 1.5f) };
            var bottomGaps = new List<Vector2> { new Vector2(418f, 1.3f), new Vector2(460f, 1.1f), new Vector2(515f, 0.9f) };
            const float iliacWallsEnd = BranchEndX + 16f;   // lo que se ve de la ilíaca antes del fundido
            WallWithGaps(OuterBottomY, -40f, iliacWallsEnd, true, bottomGaps);
            WallWithGaps(OuterTopY, -40f, iliacWallsEnd, false, topGaps);
            // En la vena cava llegan otras venas: la ilíaca de la otra pierna (arriba), las renales y las hepáticas.
            // Y al final, en la carótida, el hueco de la carótida EXTERNA (a la cara).
            var cavaTop = new List<Vector2> { new Vector2(1874f, 2.6f), new Vector2(1962f, 1.5f), new Vector2(2012f, 1.6f), new Vector2(ChaseStart + 472f, 1.6f) };
            var cavaBottom = new List<Vector2> { new Vector2(1966f, 1.5f) };
            WallWithGaps(TailBottomY, FemoralStart - 12f, ChaseStart + CarotidBrainX + 2f, true, cavaBottom);
            WallWithGaps(TailTopY, FemoralStart - 12f, ChaseStart + CarotidBrainX + 2f, false, cavaTop);
            SideVein(1874f, 2.6f, true, 6f);
            SideVein(1962f, 1.5f, true, 4f);
            SideVein(1966f, 1.5f, false, 4f);
            SideVein(2012f, 1.6f, true, 4f);
            BranchTube(121f, 1.4f, true, 7f);
            BranchTube(134f, 1.4f, true, 7f);
            BranchTube(147f, 1.4f, true, 7f);
            BranchTube(398f, 1.2f, true, 7f);
            // Renal izquierda: el riñoncito va en la BOCA de la rama (antes estaba más arriba, donde la nave no alcanza).
            BranchTube(452f, 1.5f, true, 9f);
            RenalSecretEntrance(452f, OuterTopY(452f) - 0.3f);
            BranchTube(418f, 1.3f, false, 7f);
            BranchTube(460f, 1.1f, false, 11f);   // renal derecha
            BranchTube(515f, 0.9f, false, 6f);
            Divider(tipX, iliacWallsEnd);

            // Ventrículo: músculo grueso que se aprieta con cada latido, y la válvula aórtica (dos valvas).
            for (int i = 0; i < 6; i++)
            {
                float x = -12f + i * 2.6f;
                foreach (int side in new[] { -1, 1 })
                {
                    float y = AortaCenterY(x) + side * (AortaRadiusAt(x) + 0.2f);
                    GameObject m = SetupUtils.Child(environment, "Musculo", new Vector3(x, y, 0f));
                    SetupUtils.SpriteChild(m.transform, "Contorno", PlaceholderArt.Circle, new Color(0.28f, 0.03f, 0.07f), Vector3.zero, new Vector2(3.4f, 2.6f), -90);
                    SetupUtils.SpriteChild(m.transform, "Carne", PlaceholderArt.Circle, new Color(0.72f, 0.14f, 0.2f), Vector3.zero, new Vector2(3.1f, 2.3f), -89);
                    SetupUtils.SpriteChild(m.transform, "Brillo", PlaceholderArt.Circle, new Color(1f, 0.5f, 0.5f, 0.45f), new Vector3(-0.5f, side * -0.5f, 0f), new Vector2(1f, 0.35f), -88);
                    m.AddComponent<HeartPulse>().Configure(HeartPulse.Mode.Squeeze, 0.12f);
                }
            }
            foreach (int side in new[] { -1, 1 })
            {
                float hingeY = AortaCenterY(6f) + side * 3.2f;
                GameObject hinge = SetupUtils.Child(environment, "ValvaAortica", new Vector3(5.6f, hingeY, 0f));
                hinge.transform.localRotation = Quaternion.Euler(0f, 0f, side > 0 ? -90f : 90f);   // cerrada: apunta al centro
                SetupUtils.SpriteChild(hinge.transform, "Contorno", PlaceholderArt.Capsule, new Color(0.3f, 0.04f, 0.08f), new Vector3(1.4f, 0f, 0f), new Vector2(3f, 0.62f), -60);
                SetupUtils.SpriteChild(hinge.transform, "Valva", PlaceholderArt.Capsule, new Color(0.96f, 0.55f, 0.6f), new Vector3(1.4f, 0f, 0f), new Vector2(2.8f, 0.46f), -59);
                hinge.AddComponent<HeartPulse>().Configure(HeartPulse.Mode.Valve, 0f, side > 0 ? 72f : -72f);
            }

            // Tráfico de glóbulos rojos: en la aorta, poco en la ilíaca izquierda y mucho en la derecha.
            Sprite cellArt = PrefabSetup.ArtByWidth($"{RespArt}/GloboRojo.png", 1f);
            new GameObject("GlobulosRojos").AddComponent<BloodStream>().Configure(14f, tipX + 4f, 7, 2.5f, cellArt);
            new GameObject("GlobulosRojos_Izquierda").AddComponent<BloodStream>().Configure(ForkWide, BranchEndX + 2f, 4, 1.8f, cellArt, 1);
            new GameObject("GlobulosRojos_Derecha").AddComponent<BloodStream>().Configure(ForkWide, BranchEndX + 2f, 11, 2.2f, cellArt, 2);
            new GameObject("GlobulosRojos_Femoral").AddComponent<BloodStream>().Configure(FemoralStart, 1210f, 5, 1.6f, cellArt);
            var lanes = new GameObject("GlobulosRojos_Capilares").AddComponent<BloodStream>();
            lanes.Configure(BedLanesStart, BedLanesEnd, 7, 0.04f, cellArt);
            lanes.ConfigureLanes(CapillaryLanes, new Vector2(1.3f, 1.55f), new Vector2(0.3f, 0.8f));
            new GameObject("GlobulosRojos_Venas").AddComponent<BloodStream>().Configure(1470f, CavaStart, 5, 2.8f, cellArt);
            new GameObject("GlobulosRojos_Cava").AddComponent<BloodStream>().Configure(CavaStart, CavaEnd, 11, 4.6f, cellArt);
            new GameObject("GlobulosRojos_Corazon").AddComponent<BloodStream>().Configure(CavaEnd, ChaseStart, 6, 3f, cellArt);
            new GameObject("GlobulosRojos_Carotida").AddComponent<BloodStream>().Configure(ChaseStart + 14f, endX - 8f, 6, 2.6f, cellArt);

            // ================= TRAMO 1: la aorta =================
            // ---------- Aorta ascendente ----------
            SetMessage("Cada LATIDO empuja la sangre: la pantalla avanza de golpe y luego va lento. Tus cápsulas ATRAVIESAN los GLÓBULOS ROJOS, pero las balas enemigas no: úsalos de escudo.", 14f);
            // (El arranque va tranquilo: pocos enemigos y separados, para aprender a volar.)
            var w1 = Spec(prefabs.SAureus, 2, FlightPattern.Line, 1.2f, -2.4f, 2.6f);
            w1.amplitude = 0.6f; w1.frequency = 0.4f; w1.splitPrefab = prefabs.SAureusCoco; w1.splitCount = 2;
            w1.message = "S. aureus en la sangre: eso es SEPSIS. Antibiótico. Al romper el racimo, los cocos salen disparados.";
            FlightWaveAt(32f, w1);
            var w2 = Spec(prefabs.Neumococo, 3, FlightPattern.Swoop, 5f, 1.4f, 3.2f);
            w2.edge = FlightEdge.Top; w2.interval = 0.8f;
            w2.message = "Neumococo: de los pulmones también puede pasar a la sangre (bacteriemia). Antibiótico.";
            FlightWaveAt(56f, w2);
            var w3 = Spec(prefabs.SAureus, 1, FlightPattern.Hover, 1f, 0f, 2.5f);
            w3.hoverX = 5.5f; w3.hoverTime = 5f; w3.fireEveryBeats = 2; w3.shotSpeed = 5f; w3.interval = 0.2f;
            w3.splitPrefab = prefabs.SAureusCoco; w3.splitCount = 2;
            w3.message = "¡Disparan AL RITMO del latido! Se ponen rojos medio latido antes: muévete o usa el DASH ({dash}).";
            FlightWaveAt(72f, w3);
            var w4 = Spec(prefabs.Neumococo, 3, FlightPattern.Line, 2.4f, -2.4f, 3.2f);
            w4.interval = 0.6f;
            FlightWaveAt(86f, w4);
            Checkpoint(92f);

            // ---------- Arco aórtico ----------
            SetMessage("El ARCO de la aorta: de arriba salen las arterias que van a la cabeza y a los brazos. La sangre que se va por ahí te JALA.", 106f);
            var w5 = Spec(prefabs.Neumococo, 2, FlightPattern.Swoop, 0f, 0f, 2.6f);
            w5.edge = FlightEdge.Top; w5.worldX = 121f; w5.interval = 0.7f;
            FlightWaveAt(124f, w5);
            var w6 = Spec(prefabs.SAureus, 2, FlightPattern.Swoop, 0f, 0f, 2.4f);
            w6.edge = FlightEdge.Top; w6.worldX = 134f; w6.interval = 0.8f; w6.splitPrefab = prefabs.SAureusCoco; w6.splitCount = 2;
            FlightWaveAt(137f, w6);
            var w7 = Spec(prefabs.SAureus, 2, FlightPattern.Hover, -2f, 3.5f, 2.5f);
            w7.edge = FlightEdge.Bottom; w7.hoverX = 4.5f; w7.hoverTime = 5f; w7.fireEveryBeats = 2; w7.shots = 3; w7.spreadDegrees = 30f; w7.shotSpeed = 5f;
            FlightWaveAt(152f, w7);
            // Al bajar del arco: un coágulo tapa todo. La pantalla se detiene hasta que lo disuelvas.
            float gateX = 174f;
            Clot(gateX, AortaCenterY(gateX), new Vector2(2.4f, AortaRadius * 2f + 1f), true,
                "¡Un COÁGULO tapa la aorta! Las plaquetas se pegaron. Cambia al ANTICOAGULANTE ({medicamento}) y dispárale: las demás cápsulas rebotan.");
            Checkpoint(178f);

            // ---------- Aorta descendente ----------
            var w8 = Spec(prefabs.SAureus, 4, FlightPattern.Line, 0f, 0f, 2.8f);
            w8.amplitude = 2f; w8.frequency = 0.35f; w8.interval = 0.6f; w8.splitPrefab = prefabs.SAureusCoco; w8.splitCount = 2;
            FlightWaveAt(196f, w8);
            Clot(206f, AortaCenterY(206f) + AortaRadius - 1.1f, new Vector2(2.2f, 2.6f), false,
                "Coágulos PEGADOS a la pared: si los tocas te lastiman. Pasa por el hueco o disuélvelos.");
            Clot(220f, AortaCenterY(220f) - AortaRadius + 1.1f, new Vector2(2.2f, 2.6f), false, null);
            var w9 = Spec(prefabs.Neumococo, 2, FlightPattern.Chase, 1.5f, -3f, 2.4f);
            w9.hoverTime = 6f; w9.interval = 0.4f;
            w9.message = "¡Estos te persiguen! Dispárales antes de que te alcancen.";
            FlightWaveAt(226f, w9);
            SpeedPad(233f, AortaCenterY(233f), FlightSpeedPad.Kind.Adrenaline);
            var w10 = Spec(prefabs.SAureus, 3, FlightPattern.Hover, 2.6f, -2.6f, 2.5f);
            w10.hoverX = 5f; w10.hoverTime = 5f; w10.fireEveryBeats = 2; w10.shots = 3; w10.spreadDegrees = 26f; w10.interval = 0.3f;
            FlightWaveAt(242f, w10);
            Checkpoint(254f);

            Node("Taquicardia", 262f, AortaCenterY(262f)).AddComponent<TachycardiaTrigger>().Configure(20f,
                "¡TAQUICARDIA! Con la infección el corazón late más rápido: la sangre empuja más seguido y disparan más rápido.");
            var w11 = Spec(prefabs.Neumococo, 6, FlightPattern.Line, 2.5f, -1f, 3.4f);
            w11.interval = 0.25f;
            FlightWaveAt(270f, w11);
            var w12 = Spec(prefabs.Neumococo, 3, FlightPattern.Swoop, 4f, 1.6f, 3f);
            w12.edge = FlightEdge.Bottom; w12.interval = 0.45f;
            FlightWaveAt(286f, w12);
            var w13 = Spec(prefabs.SAureus, 2, FlightPattern.Hover, 1.8f, -3.6f, 2.5f);
            w13.hoverX = 5.5f; w13.hoverTime = 4.5f; w13.fireEveryBeats = 1; w13.interval = 0.2f;
            FlightWaveAt(292f, w13);
            SpeedPad(297f, AortaCenterY(297f) + 1.4f, FlightSpeedPad.Kind.BetaBlocker);
            Clot(304f, AortaCenterY(304f) + AortaRadius - 1.1f, new Vector2(2.4f, 2.8f), false, null);
            Clot(304f, AortaCenterY(304f) - AortaRadius + 1.1f, new Vector2(2.4f, 2.8f), false, null);
            Checkpoint(310f);

            // Enjambre final del tramo 1: sepsis por todos lados.
            var w14 = Spec(prefabs.SAureus, 5, FlightPattern.Line, 2.6f, 0f, 3f);
            w14.amplitude = 0.8f; w14.interval = 0.5f; w14.splitPrefab = prefabs.SAureusCoco; w14.splitCount = 2;
            w14.message = "¡Un enjambre de SEPSIS! Aguanta: ya casi llegas a la panza.";
            FlightWaveAt(320f, w14);
            var w15 = Spec(prefabs.Neumococo, 5, FlightPattern.Line, -2.6f, 0f, 3.6f);
            w15.amplitude = 0.8f; w15.interval = 0.5f;
            FlightWaveAt(323f, w15);
            var w16 = Spec(prefabs.SAureus, 2, FlightPattern.Hover, 3f, -6f, 2.5f);
            w16.hoverX = 6f; w16.hoverTime = 4f; w16.fireEveryBeats = 1; w16.shots = 3; w16.spreadDegrees = 30f; w16.interval = 0.2f;
            FlightWaveAt(334f, w16);

            // ================= TRAMO 2: aorta abdominal e ilíacas =================
            Checkpoint(358f);
            SpeedPad(376f, AortaCenterY(376f), FlightSpeedPad.Kind.Adrenaline);
            Node("CalmaElCorazon", 362f, AortaCenterY(362f)).AddComponent<TachycardiaTrigger>().Configure(0f,
                "Cruzaste el DIAFRAGMA: ahora es la aorta ABDOMINAL. El corazón se calmó... por ahora.");
            FlightNote(384f, "De la aorta abdominal salen ramas a los órganos de la panza, y cada una te JALA: unas hacia arriba y otras hacia abajo.");
            FlightNote(392f, "Tronco CELÍACO: lleva sangre al estómago, al hígado... y al BAZO.");
            var a1 = Spec(prefabs.Neumococo, 3, FlightPattern.Swoop, 0f, 0f, 2.6f);
            a1.edge = FlightEdge.Top; a1.worldX = 398f; a1.interval = 0.7f;
            FlightWaveAt(401f, a1);
            var a2 = Spec(prefabs.SAureus, 3, FlightPattern.Line, -1.5f, -0.9f, 2.8f);
            a2.amplitude = 0.5f; a2.interval = 0.5f; a2.splitPrefab = prefabs.SAureusCoco; a2.splitCount = 2;
            FlightWaveAt(408f, a2);
            var a3 = Spec(prefabs.SAureus, 2, FlightPattern.Swoop, 0f, 0f, 2.4f);
            a3.edge = FlightEdge.Bottom; a3.worldX = 418f; a3.interval = 0.9f; a3.splitPrefab = prefabs.SAureusCoco; a3.splitCount = 2;
            FlightWaveAt(421f, a3);
            FlightNote(414f, "Mesentérica SUPERIOR: va al intestino delgado. Esta jala hacia ABAJO.");
            var a4 = Spec(prefabs.Meningococo, 3, FlightPattern.Line, 2f, -2f, 9f);
            a4.warn = true; a4.interval = 0.9f;
            a4.message = "¡MENINGOCOCO en la sangre (meningococemia)! Cruza RAPIDÍSIMO: fíjate en el aviso (!) de la orilla. Antibiótico.";
            FlightWaveAt(434f, a4);
            FlightNote(446f, "Las arterias RENALES llevan sangre a los RIÑONES: les llega una QUINTA PARTE de toda tu sangre. ¡Jalan fuerte! (En la boca de la de ARRIBA brilla algo... ¡tócalo!)");
            Clot(445f, OuterTopY(445f) - 1.1f, new Vector2(2f, 2.4f), false, null);   // las plaquetas se pegan donde la sangre se arremolina
            var a5 = Spec(prefabs.Neumococo, 4, FlightPattern.Line, 0f, 0f, 3.2f);
            a5.amplitude = 2.2f; a5.frequency = 0.45f; a5.interval = 0.45f;
            FlightWaveAt(458f, a5);
            Checkpoint(468f);
            SpeedPad(474f, AortaCenterY(474f) - 1.5f, FlightSpeedPad.Kind.BetaBlocker);
            var a6 = Spec(prefabs.SAureus, 2, FlightPattern.Hover, 2.2f, -4.4f, 2.5f);
            a6.hoverX = 5.5f; a6.hoverTime = 5f; a6.fireEveryBeats = 2; a6.shots = 3; a6.spreadDegrees = 28f; a6.interval = 0.2f;
            a6.splitPrefab = prefabs.SAureusCoco; a6.splitCount = 2;
            FlightWaveAt(480f, a6);
            var a7 = Spec(prefabs.Neumococo, 2, FlightPattern.Chase, 2.5f, -5f, 2.6f);
            a7.hoverTime = 6f; a7.interval = 0.5f;
            FlightWaveAt(492f, a7);
            var a8 = Spec(prefabs.Meningococo, 2, FlightPattern.Line, 2.6f, -5.2f, 10f);
            a8.warn = true; a8.interval = 0.6f;
            FlightWaveAt(504f, a8);
            var a9 = Spec(prefabs.Meningococo, 2, FlightPattern.Line, 0.2f, 0f, 10f);
            a9.warn = true; a9.interval = 0.6f;
            FlightWaveAt(509f, a9);
            Clot(522f, OuterBottomY(522f) + 1.1f, new Vector2(2.2f, 2.6f), false, null);
            Clot(530f, OuterTopY(530f) - 1.1f, new Vector2(2.2f, 2.6f), false, null);
            var a10 = Spec(prefabs.SAureus, 4, FlightPattern.Line, 0f, 0f, 3f);
            a10.amplitude = 1.8f; a10.frequency = 0.5f; a10.interval = 0.45f; a10.splitPrefab = prefabs.SAureusCoco; a10.splitCount = 2;
            FlightWaveAt(536f, a10);
            Checkpoint(542f);

            // ---------- La bifurcación: las dos ilíacas ----------
            FlightNote(tipX - 26f, "¡La aorta se divide en las dos ILÍACAS, una para cada pierna! ARRIBA (izquierda): más rápida, más enemigos y SUERO. " +
                "ABAJO (derecha): más coágulos y glóbulos. Pasa por arriba o por abajo de la PUNTA.");

            // Rama de arriba (1): ilíaca izquierda.
            var u1 = Spec(prefabs.SAureus, 3, FlightPattern.Hover, 1.6f, -1.6f, 2.5f);
            u1.hoverX = 5f; u1.hoverTime = 4.5f; u1.fireEveryBeats = 2; u1.shots = 3; u1.spreadDegrees = 26f; u1.interval = 0.25f; u1.branch = 1;
            u1.splitPrefab = prefabs.SAureusCoco; u1.splitCount = 2;
            FlightWaveAt(612f, u1);
            var u2 = Spec(prefabs.Meningococo, 3, FlightPattern.Line, 1.4f, -1.4f, 10f);
            u2.warn = true; u2.interval = 0.7f; u2.branch = 1;
            FlightWaveAt(626f, u2);
            IVSerum(634f, IliacUpY(634f) + 1.2f);
            var u3 = Spec(prefabs.Neumococo, 6, FlightPattern.Line, 1.8f, -0.7f, 3.6f);
            u3.interval = 0.25f; u3.branch = 1;
            FlightWaveAt(642f, u3);
            SpeedPad(650f, IliacUpY(650f), FlightSpeedPad.Kind.Adrenaline, null, 1);
            var u4 = Spec(prefabs.Neumococo, 3, FlightPattern.Chase, 1.5f, -1.5f, 2.8f);
            u4.hoverTime = 5.5f; u4.interval = 0.5f; u4.branch = 1;
            FlightWaveAt(656f, u4);
            Checkpoint(664f);
            var u5 = Spec(prefabs.SAureus, 2, FlightPattern.Hover, 1.5f, -3f, 2.5f);
            u5.hoverX = 5.5f; u5.hoverTime = 4f; u5.fireEveryBeats = 1; u5.interval = 0.2f; u5.branch = 1;
            FlightWaveAt(674f, u5);
            var u6 = Spec(prefabs.Neumococo, 3, FlightPattern.Swoop, 3f, 1.6f, 3.2f);
            u6.edge = FlightEdge.Top; u6.interval = 0.4f; u6.branch = 1;
            FlightWaveAt(680f, u6);
            var u7 = Spec(prefabs.Meningococo, 5, FlightPattern.Line, 1.5f, -0.75f, 11f);
            u7.warn = true; u7.interval = 0.5f; u7.branch = 1;
            u7.message = "¡Una ráfaga de meningococos! Mira los avisos.";
            FlightWaveAt(696f, u7);
            IVSerum(708f, IliacUpY(708f) - 1f);
            var u8 = Spec(prefabs.SAureus, 4, FlightPattern.Line, 1.6f, -1.1f, 3.2f);
            u8.amplitude = 0.6f; u8.interval = 0.4f; u8.branch = 1; u8.splitPrefab = prefabs.SAureusCoco; u8.splitCount = 2;
            FlightWaveAt(720f, u8);
            var u9 = Spec(prefabs.SAureus, 2, FlightPattern.Hover, 1.4f, -2.8f, 2.5f);
            u9.hoverX = 6f; u9.hoverTime = 4f; u9.fireEveryBeats = 1; u9.shots = 3; u9.spreadDegrees = 30f; u9.interval = 0.2f; u9.branch = 1;
            FlightWaveAt(736f, u9);
            FlightNote(BranchEndX - 16f, "¡Ilíaca izquierda superada! De aquí sale la arteria FEMORAL, rumbo a la pierna...", 1);

            // Rama de abajo (2): ilíaca derecha — más obstáculos.
            Clot(616f, IliacDownY(616f) + IliacDownR(616f) - 1f, new Vector2(2.2f, 2.2f), false, "Coágulos en la ilíaca derecha: esquívalos o disuélvelos.").SetBranch(2);
            Clot(628f, IliacDownY(628f) - IliacDownR(628f) + 1f, new Vector2(2.2f, 2.2f), false, null).SetBranch(2);
            var l1 = Spec(prefabs.SAureus, 3, FlightPattern.Line, 0f, 1.2f, 2.6f);
            l1.amplitude = 0.8f; l1.interval = 0.6f; l1.branch = 2; l1.splitPrefab = prefabs.SAureusCoco; l1.splitCount = 2;
            FlightWaveAt(622f, l1);
            Clot(642f, IliacDownY(642f) + IliacDownR(642f) - 1f, new Vector2(2.4f, 2.4f), false, null).SetBranch(2);
            Clot(642f, IliacDownY(642f) - IliacDownR(642f) + 1f, new Vector2(2.4f, 2.4f), false, null).SetBranch(2);
            var l2 = Spec(prefabs.SAureus, 2, FlightPattern.Hover, 1.4f, -2.8f, 2.5f);
            l2.hoverX = 5.5f; l2.hoverTime = 4.5f; l2.fireEveryBeats = 2; l2.interval = 0.2f; l2.branch = 2;
            FlightWaveAt(652f, l2);
            Clot(668f, IliacDownY(668f), new Vector2(2.4f, IliacDownR(668f) * 2f + 1f), true,
                "¡Otro coágulo tapa la ilíaca! ANTICOAGULANTE.").SetBranch(2);
            Checkpoint(672f);
            ThickBlood(678f, 692f, IliacDownY(685f), IliacDownR(685f),
                "SANGRE ESPESA: con tantísimos glóbulos rojos la sangre se pone espesa y todo va lento (y sin dash).", 2);
            var l3 = Spec(prefabs.Neumococo, 4, FlightPattern.Line, 1.5f, -1f, 3.2f);
            l3.interval = 0.35f; l3.branch = 2;
            FlightWaveAt(684f, l3);
            IVSerum(694f, IliacDownY(694f));
            Clot(704f, IliacDownY(704f) + IliacDownR(704f) - 1f, new Vector2(2.2f, 2.4f), false, null).SetBranch(2);
            var l4 = Spec(prefabs.Neumococo, 2, FlightPattern.Chase, 1.5f, -3f, 2.5f);
            l4.hoverTime = 6f; l4.interval = 0.5f; l4.branch = 2;
            FlightWaveAt(710f, l4);
            Clot(722f, IliacDownY(722f) - IliacDownR(722f) + 1f, new Vector2(2.2f, 2.4f), false, null).SetBranch(2);
            var l5 = Spec(prefabs.Meningococo, 2, FlightPattern.Line, 1.2f, -2.4f, 9f);
            l5.warn = true; l5.interval = 0.8f; l5.branch = 2;
            FlightWaveAt(728f, l5);
            var l6 = Spec(prefabs.SAureus, 2, FlightPattern.Hover, 1.4f, -2.8f, 2.5f);
            l6.hoverX = 6f; l6.hoverTime = 4f; l6.fireEveryBeats = 2; l6.shots = 3; l6.spreadDegrees = 26f; l6.interval = 0.2f; l6.branch = 2;
            FlightWaveAt(740f, l6);
            FlightNote(BranchEndX - 16f, "¡Ilíaca derecha superada! De aquí sale la arteria FEMORAL, rumbo a la pierna...", 2);

            // ---------- POWER-UPS de la carrera ----------
            // Glóbulos blancos (se vuelven linfocitos de escolta, hasta 3), triple disparo y +misiles.
            FlightPowerUpAt(40f, FlightPowerKind.WhiteCell, -1.4f);
            FlightPowerUpAt(100f, FlightPowerKind.TripleShot, 1.5f);
            FlightPowerUpAt(160f, FlightPowerKind.Missiles, -1.6f);
            FlightPowerUpAt(238f, FlightPowerKind.WhiteCell, 1.6f);
            FlightPowerUpAt(314f, FlightPowerKind.TripleShot, 0f);     // justo antes del enjambre
            FlightPowerUpAt(430f, FlightPowerKind.Missiles, 1.4f);
            FlightPowerUpAt(548f, FlightPowerKind.WhiteCell, -1.2f);
            FlightPowerUpAt(632f, FlightPowerKind.TripleShot, 0f, 1);
            FlightPowerUpAt(700f, FlightPowerKind.Missiles, 0f, 1);
            FlightPowerUpAt(660f, FlightPowerKind.TripleShot, 0f, 2);
            FlightPowerUpAt(700f, FlightPowerKind.Missiles, 0.8f, 2);
            FlightPowerUpAt(FemoralStart + 64f, FlightPowerKind.TripleShot, 0f);
            FlightPowerUpAt(FemoralStart + 156f, FlightPowerKind.WhiteCell, 0.6f);
            FlightPowerUpAt(1084f, FlightPowerKind.Missiles, 0f);       // antes de la placa de ateroma
            FlightPowerUpAt(1500f, FlightPowerKind.TripleShot, 0f);
            FlightPowerUpAt(1620f, FlightPowerKind.WhiteCell, 0.8f);
            FlightPowerUpAt(1700f, FlightPowerKind.Missiles, -0.8f);
            FlightPowerUpAt(1900f, FlightPowerKind.TripleShot, 1f);
            FlightPowerUpAt(2070f, FlightPowerKind.Missiles, -1f);      // antes del Plasmodium

            BuildDiseasedFemoral(endX);
            BuildCapillaries();
            BuildLegVeins();
            BuildVenaCava(endX);
            BuildHeartCrossing();
            BuildCarotidChase(endX);

            // Inicio dentro del ventrículo.
            var spawn = new Vector2(startX + 4f, AortaCenterY(startX) - 0.6f);
            SetupUtils.SetVector2(manager, "spawnPoint", spawn);
            var player = Object.FindAnyObjectByType<HealingKnight.Gameplay.Player.PlayerController>();
            if (player != null) player.transform.position = spawn;
            SetupUtils.SetString(manager, "completeMessage", "NODO: ¡SISTEMA CIRCULATORIO A SALVO! Diste la vuelta completa al cuerpo y deshiciste " +
                "el gran trombo antes de que llegara al cerebro. ¡Lo lograste, caballero!");
        }

        /// <summary>TRAMO 3: la arteria femoral enferma (placas, LDL, células espumosas, coágulos que se forman y la placa de ateroma).</summary>
        private void BuildDiseasedFemoral(float endX)
        {
            Checkpoint(FemoralStart + 2f);
            // (Mensajes cortos y espaciados: NODO los pone en fila y el estrecho no debe llegar antes que su aviso.)
            FlightNote(FemoralStart + 8f, "¡PLACAS de colesterol (aterosclerosis)! Son SÓLIDAS: rómpelas a balazos (el ANTIINFLAMATORIO les hace más) o esquívalas.");

            // ---------- Primeras placas y el colesterol LDL ----------
            Plaque(828f, false, 4.4f, 2.3f);
            var c1 = Spec(prefabs.Ldl, 6, FlightPattern.Line, 1.6f, -0.6f, 3.4f);
            c1.amplitude = 1f; c1.frequency = 0.35f; c1.interval = 0.35f;
            FlightWaveAt(832f, c1);
            Plaque(844f, true, 4.6f, 2.5f);
            var c2 = Spec(prefabs.Ldl, 5, FlightPattern.Swoop, 2.5f, 0.9f, 3.2f);
            c2.edge = FlightEdge.Bottom; c2.interval = 0.4f;
            FlightWaveAt(846f, c2);
            FlightNote(846f, "¡Dos placas casi se tocan! Mantén {fijar} para ENCOGERTE y pasar... o rómpelas.");
            PlaqueNarrow(870f, 4.4f, 1.3f);
            var c3 = Spec(prefabs.SAureus, 2, FlightPattern.Hover, 1.2f, -2.4f, 2.5f);
            c3.hoverX = 6f; c3.hoverTime = 4f; c3.fireEveryBeats = 2; c3.interval = 0.25f; c3.splitPrefab = prefabs.SAureusCoco; c3.splitCount = 2;
            FlightWaveAt(874f, c3);

            // ---------- Coágulo que se forma ----------
            FormingClot(896f, 2.5f, "¡Un COÁGULO se está FORMANDO! Disuélvelo con ANTICOAGULANTE antes de que se cierre... o cruza por el hueco.");
            Checkpoint(904f);
            var c4 = Spec(prefabs.CelulaEspumosa, 2, FlightPattern.Chase, 1.6f, -3.2f, 2.3f);
            c4.hoverTime = 6f; c4.interval = 0.6f;
            c4.message = "CÉLULAS ESPUMOSAS: macrófagos atascados de colesterol. Te persiguen; el ANTIINFLAMATORIO les hace más.";
            FlightWaveAt(906f, c4);
            SpeedPad(912f, FemoralCenterY(912f), FlightSpeedPad.Kind.BetaBlocker);

            // ---------- Zigzag entre placas ----------
            Plaque(918f, false, 4.2f, 2.9f);
            Plaque(927f, true, 4.2f, 2.9f);
            var c5 = Spec(prefabs.Ldl, 4, FlightPattern.Line, 0f, 0f, 3.6f);
            c5.amplitude = 1.8f; c5.frequency = 0.45f; c5.interval = 0.45f;
            c5.message = "Las bolitas amarillas son COLESTEROL LDL (el \"malo\") viajando en la sangre. Cualquier cápsula las revienta.";
            FlightWaveAt(926f, c5);
            Plaque(936f, false, 4.2f, 3f);
            Plaque(945f, true, 4.2f, 3f);
            var c6 = Spec(prefabs.Neumococo, 3, FlightPattern.Swoop, 3f, 1.4f, 3.2f);
            c6.edge = FlightEdge.Top; c6.interval = 0.5f;
            FlightWaveAt(946f, c6);
            Plaque(954f, false, 4.4f, 3.1f);
            Plaque(963f, true, 4.4f, 3.1f);

            FormingClot(978f, 2f, "¡Otro coágulo formándose! Este se cierra más rápido.");
            Checkpoint(990f);

            // ---------- Células espumosas, meningococos y una placa rota ----------
            var c7 = Spec(prefabs.CelulaEspumosa, 3, FlightPattern.Chase, 2f, -2f, 2.5f);
            c7.hoverTime = 5.5f; c7.interval = 0.5f;
            FlightWaveAt(998f, c7);
            ThickBlood(996f, 1013f, FemoralCenterY(1004f), FemoralRadius,
                "SANGRE ESPESA: con tanta grasa la sangre se pone espesa (hiperviscosidad). Todo va lento y no hay dash.");
            var c8 = Spec(prefabs.Meningococo, 3, FlightPattern.Line, 1.4f, -1.4f, 10f);
            c8.warn = true; c8.interval = 0.7f;
            FlightWaveAt(1008f, c8);
            Plaque(1022f, false, 4.6f, 2.6f, "Esa placa se ROMPIÓ y las plaquetas le pusieron un COÁGULO encima. Así empiezan muchos infartos.");
            Clot(1021f, FemoralBottomY(1021f) + 3.4f, new Vector2(2.2f, 1.8f), false, null);
            Plaque(1031f, true, 4f, 2.2f);
            var c9 = Spec(prefabs.Ldl, 8, FlightPattern.Line, 2.4f, -0.7f, 3.8f);
            c9.interval = 0.25f;
            FlightWaveAt(1036f, c9);
            IVSerum(1046f, FemoralCenterY(1046f) + 0.5f);
            Checkpoint(1052f);

            // ---------- Último estrecho antes del minijefe ----------
            PlaqueNarrow(1062f, 4.8f, 1.25f);   // (el aviso de encogerse ya se dio)
            var c10 = Spec(prefabs.Ldl, 5, FlightPattern.Line, 0f, 0f, 3.4f);
            c10.interval = 0.5f;
            FlightWaveAt(1066f, c10);

            // ---------- Minijefe: la placa de ateroma ----------
            FlightNote(1082f, "NODO: Algo ENORME tapa la arteria más adelante. Ten listos el ANTIINFLAMATORIO... y el ANTICOAGULANTE.");
            Checkpoint(1090f);
            AtheromaBossAt(1104f);

            SpeedPad(1134f, FemoralCenterY(1134f), FlightSpeedPad.Kind.Adrenaline);
            FlightNote(1124f, "¡La sangre vuelve a pasar! En la vida real las placas se previenen comiendo bien, haciendo ejercicio y sin fumar.");
            var c11 = Spec(prefabs.Ldl, 6, FlightPattern.Swoop, 3f, 1.2f, 3.4f);
            c11.edge = FlightEdge.Top; c11.interval = 0.35f;
            FlightWaveAt(1140f, c11);
            var c12 = Spec(prefabs.CelulaEspumosa, 2, FlightPattern.Chase, 1.6f, -3.2f, 2.6f);
            c12.hoverTime = 5f; c12.interval = 0.5f;
            FlightWaveAt(1156f, c12);
            ArteriasBody(1172f);   // élite: DENGUE (detiene la pantalla)
            FlightNote(1184f, "¡Arteria femoral limpia! Ahora se hace más y más delgada: arteriolas... y luego CAPILARES.");
        }

        // ================= SISTEMA CIRCULATORIO: BAZO (a pie) =================

        /// <summary>Montón de plaquetas que tapa el paso (el bazo guarda un tercio de ellas): solo el anticoagulante.</summary>
        private void PlateletBlock(float x)
        {
            var block = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.PlaquetasBloqueo.gameObject);
            block.transform.position = new Vector3(x, FloorY, 0f);
        }

        private void BloodBelt(float fromX, float toX, float push, int direction) =>
            Node("BandaDeGlobulos", fromX, FloorY).AddComponent<BloodConveyor>().Configure(fromX, toX, FloorY, push, direction);

        private void SplenicCord(float x, float phase) =>
            Node("CordonDelBazo", x, FloorY).AddComponent<SplenicSlit>().Configure(9f, 2.2f, 2.4f, 0.5f, phase);

        /// <summary>Linfocito aliado que flota sobre su casa y dispara anticuerpos (pulpa blanca).</summary>
        private void WhitePulpAlly(float x, float y)
        {
            GameObject home = Node("PulpaBlanca_Casa", x, y);
            var ally = new GameObject("LinfocitoAliado");
            ally.transform.SetParent(environment, false);
            ally.transform.position = new Vector3(x, y + 2.6f, 0f);
            ally.AddComponent<AllyLymphocyte>().Configure(home.transform, 0f, 1.5f, 8f, false);
        }

        private void BuildBazo()
        {
            // Bazo (220 u): pulpa roja (bandas de glóbulos, cordones/ranuras, el macrófago que te persigue), la reserva de
            // plaquetas (tutorial del anticoagulante), la pulpa blanca (linfocitos que te ayudan) y el jefe: el virus de
            // Epstein-Barr. Ver el plan del sistema circulatorio.
            LevelManager manager = BuildLevelBase(220f + BazoExtra, new LevelStyle
            {
                background = new Color(0.12f, 0.03f, 0.07f),
                wall = new Color(0.4f, 0.08f, 0.16f),
                floor = new Color(0.55f, 0.12f, 0.24f),
                floorEdge = new Color(1f, 0.55f, 0.65f),
                blob = new Color(0.85f, 0.25f, 0.35f, 0.28f),
                decor = Decor.Blobs,
                glow = new Color(1f, 0.45f, 0.55f, 0.45f),
                backdrop = "Fondo_Bazo",
                tissue = "Bazo",
                pitLiquid = new Color(0.9f, 0.2f, 0.25f, 1f),
                liquidDeep = new Color(0.42f, 0.03f, 0.08f, 0.95f),
                liquidSurface = new Color(0.9f, 0.2f, 0.25f, 0.85f),
                liquidOutline = new Color(0.2f, 0.02f, 0.05f, 1f),
                liquidCrest = new Color(1f, 0.6f, 0.6f, 0.95f)
            }, "NODO: El BAZO, el filtro de la sangre: revisa los glóbulos rojos, se come a los viejos y guarda plaquetas. " +
               "Detectamos al virus de EPSTEIN-BARR. (Sin bazo se puede vivir... pero mejor cuidarlo.)",
                new Vector2(96f, 3f), new Vector2(153f, 3.4f));

            // Bacterias con cápsula: justo las que el bazo atrapa mejor.
            Arena("Arena_1_Capsuladas", 8f, 18f, "El bazo es experto en atrapar bacterias con CÁPSULA, como el NEUMOCOCO y el MENINGOCOCO. Antibiótico.",
                W(0.6f, E(prefabs.Neumococo, data.Neumococo, 2)),
                W(1.0f, E(prefabs.Meningococo, data.Meningococo, 2, SpawnSide.Both)));
            Platform(12f, 2.4f, 2.6f);
            Platform(19f, 3.6f, 2.6f);

            // ---------- PULPA ROJA: bandas de glóbulos ----------
            Tip(22f, "PULPA ROJA", "PULPA ROJA: la sangre pasa despacito para que el bazo revise cada glóbulo. El piso es un río de glóbulos: " +
                "en contra cuesta caminar (súbete a las repisas).");
            BloodBelt(24f, 45f, 3.2f, -1);
            Platform(28f, 2.6f, 2.4f);
            Platform(33.5f, 4f, 2.4f);
            Platform(39f, 2.8f, 2.4f);
            EnemyAt(prefabs.SAureus, 36f, FloorY);
            Platform(44f, 4.2f, 2f);
            BloodBelt(48f, 60f, 3.4f, 1);
            Checkpoint(50f);

            // ---------- CORDONES del bazo: ranuras que se abren un momento (dash) ----------
            Sign(Signpost.Kind.Warning, 60.4f, FloorY, "¡DASH!");
            SplenicCord(64f, 0f);
            SplenicCord(70.5f, 0.8f);
            SplenicCord(77f, 1.6f);
            Checkpoint(80f);

            // ---------- El macrófago te persigue (no te atores) ----------
            Node("MacrofagoDelBazo", 81f, FloorY).AddComponent<MacrophageChase>().Configure(81f, 120f, FloorY, 4.3f);
            BloodBelt(84f, 94f, 2.6f, 1);
            Platform(90f, 2.4f, 2.2f);
            EnemyAt(prefabs.Neumococo, 92f, FloorY);
            Platform(100f, 2.8f, 2.4f);
            SplenicCord(106f, 0.3f);
            EnemyAt(prefabs.SAureus, 111f, FloorY);
            Platform(114f, 3f, 2.4f);
            Checkpoint(121f);

            // ---------- RESERVA DE PLAQUETAS: tutorial del anticoagulante ----------
            Tip(122f, "PLAQUETAS", "RESERVA DE PLAQUETAS: aquí el bazo guarda casi un TERCIO de tus plaquetas. Amontonadas tapan el paso: " +
                "solo el ANTICOAGULANTE (turquesa) las deshace. Cámbiale con {cambiar}.");
            PlateletBlock(127f);
            ArenaZone platelets = Arena("Arena_2_Plaquetas", 131f, 16f, "Bacterias escondidas entre las plaquetas. Antibiótico para ellas, anticoagulante para el montón.",
                W(0.6f, E(prefabs.Meningococo, data.Meningococo, 2)),
                W(1.0f, E(prefabs.Neumococo, data.Neumococo, 2, SpawnSide.Left), E(prefabs.SAureus, data.SAureus, 1)));
            platelets.rightSpawnInset = 2.2f;
            PlateletBlock(platelets.rightBound - 1.2f);
            Platform(135f, 2.6f, 2.4f);
            Platform(141f, 3.8f, 2.4f);
            Checkpoint(150f);
            Platform(154.7f, 3.2f, 2.2f);   // sobre el hueco de sangre

            // ---------- PULPA BLANCA: los linfocitos te ayudan ----------
            Tip(158f, "PULPA BLANCA", "PULPA BLANCA: aquí viven los LINFOCITOS, las defensas. Estos te van a ayudar con sus ANTICUERPOS.");
            WhitePulpAlly(162f, FloorY);
            WhitePulpAlly(171f, FloorY);
            WhitePulpAlly(180f, FloorY);
            Arena("Arena_3_PulpaBlanca", 162f, 24f, "¡Llegan bacterias! Tus linfocitos te cubren: pelea junto a ellos.",
                W(0.6f, E(prefabs.Neumococo, data.Neumococo, 3, SpawnSide.Both)),
                W(1.0f, E(prefabs.Meningococo, data.Meningococo, 3), E(prefabs.SAureus, data.SAureus, 2, SpawnSide.Left)),
                W(1.0f, E(prefabs.Neumococo, data.Neumococo, 2), E(prefabs.Meningococo, data.Meningococo, 2, SpawnSide.Left)));
            Platform(166f, 2.6f, 2.6f);
            Platform(174f, 4f, 2.6f);
            Platform(182f, 2.6f, 2.6f);
            OralSerum(186f, FloorY + 1f);
            Checkpoint(189f);
            BazoBody(189f);   // tramo nuevo: Leishmania y macrófagos (lo que sigue se recorre BazoExtra)

            // ---------- Jefe: el virus de Epstein-Barr ----------
            Tip(190.5f + BazoExtra, "¡MONO!", "El virus de EPSTEIN-BARR (mononucleosis) se mete a los LINFOCITOS B. Si infecta a los tuyos, ¡cúralos!");
            Arena("Arena_EpsteinBarr", 194f + BazoExtra, 26f, null,
                W(1.2f, E(prefabs.EpsteinBarrJefe, data.EpsteinBarrJefe, 1)));
            Platform(198f + BazoExtra, 2.6f, 2.6f);
            Platform(206.5f + BazoExtra, 4.2f, 2.6f);
            Platform(215f + BazoExtra, 2.6f, 2.6f);

            if (manager != null)
                SetupUtils.SetString(manager, "completeMessage", "NODO: ¡Bazo a salvo! La sangre ya está filtrada. Sigue: ARTERIAS Y VENAS, en la nanocápsula.");
        }

        // ================= SISTEMA CIRCULATORIO: CORAZÓN (a pie) =================

        private void HeartValveAt(float x, string message) =>
            Node("ValvulaCardiaca", x, FloorY).AddComponent<BeatValve>().Configure(9f, 0.55f, message);

        private void Ventricle(float fromX, float toX, float ceilingY, float drop) =>
            Node("Ventriculo", fromX, FloorY).AddComponent<SqueezingChamber>().Configure(fromX, toX, FloorY, ceilingY, drop);

        private void Chordae(float x, float y, float launch = 17f) =>
            Node("CuerdasTendinosas", x, y).AddComponent<ChordaeTrampoline>().Configure(2.4f, launch);

        private void ElectricRail(float fromX, float toX, float y) =>
            Node("CaminoElectrico", fromX, y).AddComponent<ElectricPath>().Configure(fromX, toX, y);

        private void VegetationBlock(float x)
        {
            var block = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.VegetacionBloqueo.gameObject);
            block.transform.position = new Vector3(x, FloorY, 0f);
        }

        private void BuildCorazon()
        {
            // Corazón (230 u): todo va al ritmo del LATIDO. Aurícula derecha → válvula tricúspide → ventrículo derecho
            // (el techo se aprieta) → válvula pulmonar → cuerdas tendinosas (trampolines) → sistema eléctrico (surfear el
            // impulso) → vegetación de endocarditis → válvula mitral → ventrículo izquierdo → válvula aórtica → miocardio
            // con el jefe: el Trypanosoma cruzi (Chagas), que causa ARRITMIA.
            LevelManager manager = BuildLevelBase(230f + CorazonExtra, new LevelStyle
            {
                background = new Color(0.14f, 0.02f, 0.05f),
                wall = new Color(0.45f, 0.06f, 0.12f),
                floor = new Color(0.62f, 0.1f, 0.16f),
                floorEdge = new Color(1f, 0.5f, 0.45f),
                blob = new Color(0.9f, 0.25f, 0.3f, 0.25f),
                decor = Decor.Veins,
                detail = new Color(0.7f, 0.12f, 0.2f, 0.5f),
                glow = new Color(1f, 0.4f, 0.4f, 0.45f),
                backdrop = "Fondo_Corazon",
                tissue = "Corazon",
                pitLiquid = new Color(0.9f, 0.2f, 0.25f, 1f),
                liquidDeep = new Color(0.42f, 0.03f, 0.08f, 0.95f),
                liquidSurface = new Color(0.9f, 0.2f, 0.25f, 0.85f),
                liquidOutline = new Color(0.2f, 0.02f, 0.05f, 1f),
                liquidCrest = new Color(1f, 0.6f, 0.6f, 0.95f)
            }, "NODO: ¡El CORAZÓN! Llegaste por la vena cava a la AURÍCULA DERECHA. Aquí TODO va al ritmo del latido (lub-dub). " +
               "Detectamos endocarditis... y algo escondido en el músculo.",
                new Vector2(80f, 12f));

            // Aquí el ANTIPARASITARIO (para el T. cruzi) toma el lugar del antiinflamatorio, que en el corazón no sirve de mucho.
            if (manager != null)
            {
                SetupUtils.SetRef(manager, "levelMedication", data.Antiparasitario);
                SetupUtils.SetRef(manager, "replacesMedication", data.Antiinflamatorio);
            }

            // El latido manda en todo el nivel (más suave que en el vuelo: aquí vas a pie).
            Heartbeat beat = new GameObject("Latido").AddComponent<Heartbeat>();
            beat.Configure(68f);
            SetupUtils.SetFloat(beat, "shake", 0.025f);
            SetupUtils.SetFloat(beat, "volume", 0.45f);

            // ---------- Aurícula derecha ----------
            Arena("Arena_1_Auricula", 8f, 20f, "STREPTOCOCCUS VIRIDANS: vive en la boca y si llega a la sangre se pega a las válvulas (ENDOCARDITIS). Antibiótico.",
                W(0.6f, E(prefabs.SViridans, data.SViridans, 2)),
                W(1.0f, E(prefabs.SViridans, data.SViridans, 2, SpawnSide.Both), E(prefabs.Neumococo, data.Neumococo, 1)));
            Platform(13f, 2.4f, 2.6f);
            Platform(21f, 3.6f, 2.6f);

            // ---------- Válvula tricúspide ----------
            Tip(31f, "TRICÚSPIDE", "VÁLVULA TRICÚSPIDE: se abre justo DESPUÉS de cada latido ('lub') y se cierra antes del siguiente. Cruza en el momento.");
            HeartValveAt(35f, null);

            // ---------- Ventrículo derecho: el techo se aprieta ----------
            Ventricle(39f, 70f, 7.6f, 3.6f);
            Platform(45f, 2.2f, 3f);
            EnemyAt(prefabs.SViridans, 50f, FloorY);
            Platform(55f, 2.2f, 3f);
            EnemyAt(prefabs.SViridans, 61f, FloorY);
            Platform(65f, 2.2f, 3f);
            Checkpoint(71f);
            HeartValveAt(74f, "VÁLVULA PULMONAR: de aquí la sangre va a los pulmones por oxígeno.");

            // ---------- Cuerdas tendinosas (trampolines) sobre la sangre ----------
            Tip(77f, "CUERDAS", "CUERDAS TENDINOSAS: los hilos que sostienen las válvulas. Son elásticas: ¡brinca encima!");
            Chordae(81.5f, FloorY - 0.4f);
            Platform(85f, 6.8f, 2.4f);
            Chordae(88.5f, FloorY - 0.4f, 15f);
            Platform(92.5f, 5.2f, 2.2f);
            EnemyAt(prefabs.Neumococo, 96f, FloorY);
            Checkpoint(100f);

            // ---------- Sistema eléctrico: surfea el impulso ----------
            Tip(101f, "NODO SINUSAL", "Del NODO SINUSAL sale la chispa que hace latir al corazón: corre por estos CAMINOS ELÉCTRICOS en cada latido. " +
                "Párate encima cuando pase y te avienta hacia adelante (a los enemigos les da toque).");
            ElectricRail(103f, 127f, FloorY);
            EnemyAt(prefabs.SViridans, 112f, FloorY);
            EnemyAt(prefabs.SViridans, 120f, FloorY);
            Platform(109f, 3f, 2.4f);
            Platform(117f, 4.2f, 2.4f);
            Tip(127.5f, "VEGETACIÓN", "Una VEGETACIÓN: bacterias, plaquetas y fibrina pegadas a la válvula (endocarditis). Antibiótico.");
            VegetationBlock(130f);
            HeartValveAt(134f, "VÁLVULA MITRAL: entre la aurícula y el ventrículo IZQUIERDOS. Esta sangre ya trae oxígeno de los pulmones.");
            Checkpoint(136f);

            // ---------- Ventrículo izquierdo: el más fuerte (aprieta más) ----------
            Ventricle(138f, 168f, 8f, 4.2f);
            Platform(150f, 2.4f, 14f);
            ElectricRail(143.5f, 156.5f, FloorY + 2.4f);
            Arena("Arena_2_Ventriculo", 140f, 26f, "El ventrículo IZQUIERDO es el más fuerte: manda la sangre a TODO el cuerpo. ¡Cuidado con el techo!",
                W(0.6f, E(prefabs.SViridans, data.SViridans, 3)),
                W(1.0f, E(prefabs.SViridans, data.SViridans, 2, SpawnSide.Left), E(prefabs.Meningococo, data.Meningococo, 2)));
            OralSerum(169f, FloorY + 1f);
            Checkpoint(171f);
            HeartValveAt(174f, "VÁLVULA AÓRTICA: por aquí vas a salir disparado en Arterias y venas.");
            CorazonBody(176.5f);   // tramo nuevo: el Coxsackie (lo que sigue se recorre CorazonExtra)

            // ---------- Miocardio: el jefe ----------
            Tip(179f + CorazonExtra, "MIOCARDIO", "MIOCARDIO: el músculo del corazón. Algo se mueve ADENTRO de él... Ten listo el ANTIPARASITARIO ({cambiar}).");
            Arena("Arena_TCruzi", 184f + CorazonExtra, 30f, null,
                W(1.2f, E(prefabs.TCruziJefe, data.TCruziJefe, 1)));
            Chordae(189f + CorazonExtra, FloorY);
            Platform(194.5f + CorazonExtra, 4f, 2.6f);
            Chordae(200f + CorazonExtra, FloorY);
            Platform(205.5f + CorazonExtra, 4f, 2.6f);
            Chordae(211f + CorazonExtra, FloorY);

            if (manager != null)
                SetupUtils.SetString(manager, "completeMessage", "NODO: ¡Corazón a salvo! Pero el T. cruzi le dejó una ARRITMIA... Ahora, a revisar " +
                    "TODO el cuerpo: súbete a la nanocápsula en ARTERIAS Y VENAS.");
        }

        // ================= JEFE DEL SISTEMA: EL GRAN TROMBO (al final de Arterias y venas, vuelo hacia arriba) =================

        private const float CarotidBrainX = 676f;

        /// <summary>Centro de la aorta y la carótida (todo se juega hacia ARRIBA: la cámara va girada -90°).</summary>
        private static float CarotidCenterY(float x) => 1f + 1.8f * Mathf.Sin(x * 0.012f) * Smooth01(60f, 140f, x);

        /// <summary>Aorta ancha al salir del corazón, luego la carótida y al final la carótida interna (más angosta).</summary>
        private static float CarotidRadius(float x)
        {
            float r = Mathf.Lerp(4.6f, 3.8f, Smooth01(90f, 140f, x));
            r = Mathf.Lerp(r, 3.2f, Smooth01(480f, 540f, x));
            return Mathf.Lerp(r, 5.5f, Smooth01(668f, 690f, x));   // se abre al cerebro
        }

        private static float CarotidTopY(float x) => CarotidCenterY(x) + CarotidRadius(x);
        private static float CarotidBottomY(float x) => CarotidCenterY(x) - CarotidRadius(x);

        // Final de Arterias y venas: la vena cava termina en CavaEnd, se cruza el CORAZÓN (horizontal) y en ChaseStart
        // empieza la persecución del gran trombo por la aorta y la carótida (otra vez hacia arriba).
        private const float CavaEnd = 2196f, ChaseStart = 2290f;

        /// <summary>Centro del vaso de la femoral al final: femoral/venas/cava, el corazón y la carótida.</summary>
        private static float TailCenterY(float x) =>
            x <= CavaEnd ? FemoralCenterY(x) : x < ChaseStart ? 1f : CarotidCenterY(x - ChaseStart);

        /// <summary>Radio: el de las venas y la cava, el corazón (ancho, se angosta en la válvula aórtica) y la carótida.</summary>
        private static float TailRadius(float x)
        {
            if (x <= CavaEnd) return VesselRadius(x);
            if (x >= ChaseStart) return CarotidRadius(x - ChaseStart);
            float r = Mathf.Lerp(8.8f, 6.2f, Smooth01(CavaEnd, CavaEnd + 14f, x));
            return Mathf.Lerp(r, CarotidRadius(0f), Smooth01(ChaseStart - 16f, ChaseStart, x));
        }

        private static float TailTopY(float x) => TailCenterY(x) + TailRadius(x);
        private static float TailBottomY(float x) => TailCenterY(x) - TailRadius(x);

        /// <summary>TRAMO 7: el corazón (horizontal). Músculo que se aprieta, válvulas, y la ARRITMIA suelta el coágulo.</summary>
        private void BuildHeartCrossing()
        {
            for (float x = CavaEnd + 4f; x < ChaseStart - 2f; x += 2.6f)
                foreach (int side in new[] { -1, 1 })
                {
                    float y = TailCenterY(x) + side * (TailRadius(x) + 0.2f);
                    GameObject m = SetupUtils.Child(environment, "Musculo", new Vector3(x, y, 0f));
                    SetupUtils.SpriteChild(m.transform, "Contorno", PlaceholderArt.Circle, new Color(0.28f, 0.03f, 0.07f), Vector3.zero, new Vector2(3.4f, 2.6f), -90);
                    SetupUtils.SpriteChild(m.transform, "Carne", PlaceholderArt.Circle, new Color(0.72f, 0.14f, 0.2f), Vector3.zero, new Vector2(3.1f, 2.3f), -89);
                    SetupUtils.SpriteChild(m.transform, "Brillo", PlaceholderArt.Circle, new Color(1f, 0.5f, 0.5f, 0.45f), new Vector3(-0.5f, side * -0.5f, 0f), new Vector2(1f, 0.35f), -88);
                    m.AddComponent<HeartPulse>().Configure(HeartPulse.Mode.Squeeze, 0.12f);
                }
            HeartFlap(CavaEnd + 16f, 4.4f);        // válvula tricúspide
            HeartFlap(ChaseStart - 4f, 3.4f);      // válvula aórtica

            Checkpoint(CavaEnd + 6f);
            FlightBannerNote(CavaEnd + 8f, "CORAZÓN", new Color(1f, 0.5f, 0.55f),
                "La AURÍCULA DERECHA. De aquí la sangre va a los PULMONES por oxígeno y regresa al lado IZQUIERDO del corazón.");
            FlightPowerUpAt(CavaEnd + 24f, FlightPowerKind.WhiteCell, 1.2f);
            IVSerum(CavaEnd + 34f, TailCenterY(CavaEnd + 34f) - 1.5f);
            FlightNote(CavaEnd + 44f, "¡ALERTA! El corazón todavía late con ARRITMIA (el T. cruzi lo dañó). Se formó un COÁGULO en el " +
                "ventrículo izquierdo... ¡y acaba de salir disparado hacia el CEREBRO!");
            Checkpoint(CavaEnd + 60f);
            FlightBannerNote(ChaseStart - 18f, "¡PERSÍGUELO!", new Color(1f, 0.4f, 0.45f), "Cámbiale al ANTICOAGULANTE ({cambiar}).");
        }

        /// <summary>Válvula del corazón (dos valvas que se abren con cada latido).</summary>
        private void HeartFlap(float x, float hingeOffset)
        {
            foreach (int side in new[] { -1, 1 })
            {
                float hingeY = TailCenterY(x) + side * hingeOffset;
                GameObject hinge = SetupUtils.Child(environment, "Valva", new Vector3(x, hingeY, 0f));
                hinge.transform.localRotation = Quaternion.Euler(0f, 0f, side > 0 ? -90f : 90f);
                SetupUtils.SpriteChild(hinge.transform, "Contorno", PlaceholderArt.Capsule, new Color(0.3f, 0.04f, 0.08f), new Vector3(1.4f, 0f, 0f), new Vector2(3f, 0.62f), -60);
                SetupUtils.SpriteChild(hinge.transform, "Valva", PlaceholderArt.Capsule, new Color(0.96f, 0.55f, 0.6f), new Vector3(1.4f, 0f, 0f), new Vector2(2.8f, 0.46f), -59);
                hinge.AddComponent<HeartPulse>().Configure(HeartPulse.Mode.Valve, 0f, side > 0 ? 72f : -72f);
            }
        }

        /// <summary>
        /// TRAMO 8 (vuelo hacia ARRIBA): la persecución del GRAN TROMBO por la aorta y la CARÓTIDA hasta el cerebro. Hay
        /// que deshacerlo con ANTICOAGULANTE antes de que llegue (la barra de la derecha). Si llega: EMBOLIA y regresas al
        /// último punto de guardado. Todo va desplazado ChaseStart (antes era el nivel "El gran trombo").
        /// </summary>
        private void BuildCarotidChase(float endX)
        {
            const float o = ChaseStart;

            // Carótida externa (a la cara): la rama que jala hacia afuera.
            {
                float x = o + 472f, y = TailTopY(x);
                VesselWall(new Vector2(x - 1.6f, y + 7f), new Vector2(x - 1.6f, y - 0.3f), 1.4f);
                VesselWall(new Vector2(x + 1.6f, y - 0.3f), new Vector2(x + 1.6f, y + 7f), 1.4f);
                Node("CorrienteCarotidaExterna", x, y - 1.6f).AddComponent<FlowZone>().Configure(new Vector2(3.8f, 3.4f), new Vector2(0f, 6f));
            }
            // El cerebro al final: tejido rosa en vez de pared.
            for (float x = o + CarotidBrainX - 2f; x < endX + 20f; x += 2.2f)
                foreach (int side in new[] { -1, 1 })
                {
                    float y = CarotidCenterY(x - o) + side * (CarotidRadius(x - o) + 1.6f + Mathf.Sin(x * 1.3f) * 0.5f);
                    GameObject g = SetupUtils.Child(environment, "Cerebro", new Vector3(x, y, 0f));
                    SetupUtils.SpriteChild(g.transform, "Contorno", PlaceholderArt.Circle, new Color(0.45f, 0.18f, 0.3f), Vector3.zero, new Vector2(3.4f, 3.2f), -92);
                    SetupUtils.SpriteChild(g.transform, "Pliegue", PlaceholderArt.Circle, new Color(1f, 0.7f, 0.8f), Vector3.zero, new Vector2(3.1f, 2.9f), -91);
                    SetupUtils.SpriteChild(g.transform, "Brillo", PlaceholderArt.Circle, new Color(1f, 0.88f, 0.92f, 0.6f), new Vector3(-0.5f, 0.6f, 0f), new Vector2(1.1f, 0.5f), -90);
                }

            // ---------- El jefe que te lleva la delantera ----------
            GameObject boss = Node("Jefe_GranTrombo", o + 30f, CarotidCenterY(30f));
            var health = boss.AddComponent<EnemyHealth>();
            SetupUtils.SetRef(health, "data", data.GranTromboJefe);
            SetupUtils.SetRef(health, "effectivenessTable", data.Table);
            var hurt = boss.AddComponent<HealingKnight.Gameplay.Combat.Hurtbox>();
            SetupUtils.SetVector2(hurt, "offset", Vector2.zero);
            SetupUtils.SetVector2(hurt, "size", new Vector2(3.4f, 3.8f));
            PrefabSetup.AddBossPoses(boss, "GranTrombo", "GranTrombo", 5f, new Vector2(0.5f, 0.5f), 4);   // el dibujo lo pone el jefe
            boss.AddComponent<GreatThrombusBoss>().Configure(o + 24f, o + CarotidBrainX, prefabs.Embolo);

            // ---------- Recorrido: aorta → carótida → carótida interna → cerebro ----------
            FlightNote(o + 12f, "La AORTA: el coágulo ya va adelante. Cámbiale al ANTICOAGULANTE ({cambiar}) y ¡dispárale!");
            // Power-ups de la persecución (los misiles también llevan el medicamento: con ANTICOAGULANTE le pegan al coágulo).
            FlightPowerUpAt(o + 200f, FlightPowerKind.Missiles, 1.2f);
            FlightPowerUpAt(o + 306f, FlightPowerKind.TripleShot, 0f);
            FlightPowerUpAt(o + 440f, FlightPowerKind.WhiteCell, 1f);
            FlightPowerUpAt(o + 600f, FlightPowerKind.Missiles, -1f);
            Checkpoint(o + 60f);
            FlightBannerNote(o + 96f, "CARÓTIDA", new Color(1f, 0.6f, 0.65f), "La CARÓTIDA lleva sangre a la cabeza y al CEREBRO. Te la puedes sentir en el cuello.");
            var g1 = Spec(prefabs.SAureus, 3, FlightPattern.Line, 2.5f, -2.5f, 2.6f);
            g1.splitPrefab = prefabs.SAureusCoco; g1.splitCount = 2; g1.interval = 0.4f;
            FlightWaveAt(o + 120f, g1);
            SpeedPad(o + 140f, CarotidCenterY(140f), FlightSpeedPad.Kind.Adrenaline);
            Checkpoint(o + 170f);
            IVSerum(o + 220f, CarotidCenterY(220f) + 1.5f);
            SpeedPad(o + 250f, CarotidCenterY(250f) - 1.4f, FlightSpeedPad.Kind.BetaBlocker,
                "¡BETABLOQUEADOR! Todo va más lento... y el coágulo también: te da más TIEMPO para deshacerlo.");
            var g2 = Spec(prefabs.Neumococo, 4, FlightPattern.Swoop, 0.6f, 0.8f, 3f);
            g2.edge = FlightEdge.Top; g2.interval = 0.4f;
            FlightWaveAt(o + 270f, g2);
            Checkpoint(o + 290f);
            ThickBlood(o + 330f, o + 352f, CarotidCenterY(341f), CarotidRadius(341f),
                "SANGRE ESPESA: aquí todo va más lento (el coágulo también). ¡Aprovecha para dispararle!");
            SpeedPad(o + 380f, CarotidCenterY(380f) + 1.2f, FlightSpeedPad.Kind.Adrenaline);
            Checkpoint(o + 410f);
            FlightNote(o + 456f, "La carótida se divide: la EXTERNA va a la cara (te jala de lado) y la INTERNA al CEREBRO. El coágulo va a la INTERNA.");
            IVSerum(o + 470f, CarotidCenterY(470f) - 1.6f);
            SpeedPad(o + 520f, CarotidCenterY(520f), FlightSpeedPad.Kind.BetaBlocker);
            Checkpoint(o + 530f);
            var g3 = Spec(prefabs.SAureus, 2, FlightPattern.Hover, 2f, -4f, 2.4f);
            g3.hoverX = 3.4f; g3.hoverTime = 4f; g3.fireEveryBeats = 2; g3.interval = 0.3f;
            FlightWaveAt(o + 560f, g3);
            IVSerum(o + 590f, CarotidCenterY(590f));
            SpeedPad(o + 610f, CarotidCenterY(610f), FlightSpeedPad.Kind.BetaBlocker);
            Checkpoint(o + 630f);
            FlightBannerNote(o + CarotidBrainX + 8f, "EL CEREBRO", new Color(1f, 0.75f, 0.85f),
                "¡El CEREBRO! Recibe sangre todo el tiempo: sin ella, en unos minutos las neuronas se dañan.");
        }

        // ================= SECRETO: RIÑÓN (a pie; se entra por la renal izquierda de Arterias y venas) =================

        /// <summary>
        /// La entrada escondida al Riñón: adentro de la arteria renal izquierda (la rama angosta de arriba del tramo 2).
        /// Un riñoncito brillante en la boca de la rama: tócalo con la nave.
        /// </summary>
        private void RenalSecretEntrance(float x, float y)
        {
            GameObject go = Node("HaciaElRinon", x, y);
            var entrance = go.AddComponent<SecretTooth>();
            GameObject visual = SetupUtils.Child(go.transform, "Dibujo", Vector3.zero);
            Color line = new Color(0.2f, 0.08f, 0.05f);
            SetupUtils.SpriteChild(visual.transform, "Aura", PlaceholderArt.Circle, new Color(1f, 0.85f, 0.5f, 0.4f), Vector3.zero, new Vector2(1.6f, 1.6f), 19);
            SetupUtils.SpriteChild(visual.transform, "Contorno", PlaceholderArt.Circle, line, Vector3.zero, new Vector2(0.75f, 1f), 20);
            SetupUtils.SpriteChild(visual.transform, "Rinon", PlaceholderArt.Circle, new Color(0.75f, 0.35f, 0.25f), Vector3.zero, new Vector2(0.62f, 0.88f), 21);
            SetupUtils.SpriteChild(visual.transform, "Hilio", PlaceholderArt.Circle, new Color(0.45f, 0.15f, 0.1f), new Vector3(0.2f, 0f, 0f), new Vector2(0.22f, 0.3f), 22);
            SetupUtils.SetString(entrance, "secretId", "circulatorio_rinon");
            SetupUtils.SetRef(entrance, "targetLevel", data.CirculatorioRinon);
            SetupUtils.SetString(entrance, "firstMessage", "¡Te metiste a la arteria RENAL! Lleva la sangre al RIÑÓN... ¡un nivel secreto!");
            SetupUtils.SetString(entrance, "againMessage", "De vuelta al riñón por la arteria renal.");
            SetupUtils.SetFloat(entrance, "radius", 1.4f);
            SetupUtils.SetRef(entrance, "visual", visual.transform);
        }

        /// <summary>Pared que cuelga del techo (para nadar por debajo en el asa de Henle).</summary>
        private void HangingWall(float x, float bottomY, float topY, float width)
        {
            var go = new GameObject("ParedColgante");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(x, (bottomY + topY) * 0.5f, 0f);
            go.layer = PhysicsLayers.Ground;
            go.AddComponent<BoxCollider2D>().size = new Vector2(width, topY - bottomY);
            SetupUtils.SpriteChild(go.transform, "Tejido", PlaceholderArt.SquareCentered, new Color(0.45f, 0.2f, 0.14f), Vector3.zero, new Vector2(width, topY - bottomY), -95);
            SetupUtils.SpriteChild(go.transform, "Orilla", PlaceholderArt.Circle, new Color(0.9f, 0.6f, 0.45f), new Vector3(0f, -(topY - bottomY) * 0.5f, 0f), new Vector2(width + 0.2f, 0.7f), -94);
        }

        private ShootSwitch SwitchAt(float x, float y, float hold, string label)
        {
            var sw = Node("Boton", x, y).AddComponent<ShootSwitch>();
            sw.Configure(hold, label);
            return sw;
        }

        // ---------- Piezas del Riñón acuático ----------

        private static readonly Color FiltradoClaro = new Color(0.6f, 0.85f, 0.95f, 0.32f);
        private static readonly Color AguaSalada = new Color(0.92f, 0.72f, 0.3f, 0.45f);
        private static readonly Color Orina = new Color(0.95f, 0.88f, 0.45f, 0.38f);
        private static readonly Color Biopelicula = new Color(0.75f, 0.65f, 0.95f, 0.32f);

        private BuoyancyZone Water(float fromX, float toX, float low, float high, bool salty, bool startHigh, Color tint)
        {
            BuoyancyZone zone = Node("Agua", fromX, FloorY).AddComponent<BuoyancyZone>();
            zone.Configure(fromX, toX, FloorY, FloorY + low, FloorY + high, salty, startHigh);
            zone.SetTint(tint);
            return zone;
        }

        private void Current(float x, float y, float w, float h, Vector2 push, float pulse = 0f) =>
            Node("Corriente", x, y).AddComponent<WaterCurrent>().Configure(new Rect(x, FloorY + y, w, h), push, pulse, new Color(1f, 1f, 0.92f, 0.55f));

        private void Reabsorb(float x, float y, ReabsorptionBubble.Kind kind) =>
            Node("Reabsorcion_" + kind, x, FloorY + y).AddComponent<ReabsorptionBubble>().Configure(kind, 4f);

        private void Salt(float x, float y, float bob = 1.2f) => Node("CristalDeSal", x, FloorY + y).AddComponent<SaltCrystal>().Configure(bob);

        private void Swarm(EnemyHealth prefab, float x, float y, int count)
        {
            for (int i = 0; i < count; i++) EnemyAt(prefab, x + i * 0.9f, FloorY + y + (i % 2) * 0.8f);
        }

        private void BuildRinon()
        {
            // Riñón (secreto, 384 u): un nivel ACUÁTICO que sigue el camino del filtrado por la NEFRONA.
            // Arteria renal (a pie) → glomérulo (sube la presión con las dos arteriolas) → cápsula de Bowman y túbulo
            // proximal (nadar; REABSORCIÓN de glucosa, aminoácidos y agua; "bombas" que jalan) → asa de Henle que baja
            // (agua salada que te empuja hacia arriba, cristales de sal, corrientes) → rama que sube (un chorro te lanza
            // arriba) → minijefe: COLONIA DE PROTEUS (biopelícula) → túbulo colector (dos ductos con la hormona ADH) →
            // uréter (la ola de orina... y una piedra que rueda) → pelvis renal con el jefe: el CÁLCULO GIGANTE.
            // Enemigos de agua: Leptospira, cercarias de Schistosoma, Proteus y E. coli. Premio: DEPURACIÓN.
            const float length = 384f + RinonExtra;
            LevelManager manager = BuildLevelBase(length, new LevelStyle
            {
                background = new Color(0.12f, 0.06f, 0.04f),
                wall = new Color(0.4f, 0.2f, 0.14f),
                floor = new Color(0.55f, 0.28f, 0.2f),
                floorEdge = new Color(1f, 0.75f, 0.5f),
                blob = new Color(0.95f, 0.8f, 0.4f, 0.22f),
                decor = Decor.Blobs,
                glow = new Color(1f, 0.85f, 0.45f, 0.45f),
                backdrop = "Fondo_Rinon",
                tissue = "Rinon"
            }, "NODO: ¡Nivel secreto: el RIÑÓN! Filtra TODA tu sangre muchas veces al día y saca lo que sobra en la orina. " +
               "Vas a seguir el camino del agua por la NEFRONA, el filtrito del riñón. ¡Prepárate para NADAR!");

            // Aquí hay CERCARIAS (parásito): el ANTIPARASITARIO toma el lugar del antihistamínico.
            if (manager != null)
            {
                SetupUtils.SetRef(manager, "levelMedication", data.Antiparasitario);
                SetupUtils.SetRef(manager, "replacesMedication", data.Antihistaminico);
            }

            // ---------- 1) Arteria renal y glomérulo: presión (a pie) ----------
            Arena("Arena_1_Rinon", 6f, 16f, "E. COLI: la causa más común de infección urinaria (sube desde la vejiga). Antibiótico.",
                W(0.6f, E(prefabs.EColi, data.EColi, 2)),
                W(1.0f, E(prefabs.EColi, data.EColi, 2, SpawnSide.Both)));
            Platform(12f, 2.6f, 2.6f);
            Tip(25f, "GLOMÉRULO", "GLOMÉRULO: un colador de vasitos. Dispárale a las DOS ARTERIOLAS: cuando las dos brillen sube la PRESIÓN y el colador se abre.");
            // Los dos botones quedan a la altura de tu disparo: el AFERENTE desde el piso y el EFERENTE desde la plataforma.
            // Se quedan prendidos (-1) y el colador se queda abierto: no hay que correr contra el tiempo.
            ShootSwitch afferent = SwitchAt(30f, FloorY + 1.2f, -1f, "AFERENTE");
            Platform(34.5f, 3.4f, 3f);
            ShootSwitch efferent = SwitchAt(38f, FloorY + 4.4f, -1f, "EFERENTE");
            Node("Glomerulo", 41f, FloorY).AddComponent<GlomerulusFilter>().Configure(afferent, efferent, 12f);
            Checkpoint(44f);

            // ---------- 2) Cápsula de Bowman y túbulo proximal: reabsorción ----------
            Water(43f, 118f, 1f, 8.5f, false, true, FiltradoClaro);
            Tip(47f, "BOWMAN", "CÁPSULA DE BOWMAN: lo que pasó el colador es el FILTRADO: agua, sal, glucosa... y gérmenes. ¡A nadar! " +
                "{saltar} da una brazada y ABAJO te hunde.");
            Reabsorb(51f, 5f, ReabsorptionBubble.Kind.Glucosa);
            Reabsorb(55f, 2f, ReabsorptionBubble.Kind.Aminoacido);
            Swarm(prefabs.Cercaria, 57f, 3f, 3);
            Current(61f, 0f, 5f, 8.5f, new Vector2(0f, -2.6f), 1.5f);   // "bomba" de la pared: te jala hacia abajo
            EnemyAt(prefabs.Leptospira, 63f, FloorY + 5f);
            Reabsorb(64f, 7f, ReabsorptionBubble.Kind.Agua);
            Checkpoint(66f);
            HangingWall(69.5f, FloorY + 4f, FloorY + 18f, 1.6f);       // por DEBAJO
            Arena("Arena_2_Proximal", 76f, 16f, "¡Infección que sube! LEPTOSPIRA (antibiótico) y CERCARIAS de Schistosoma (ANTIPARASITARIO).",
                W(0.6f, E(prefabs.Cercaria, data.Cercaria, 4)),
                W(1.0f, E(prefabs.Leptospira, data.Leptospira, 2), E(prefabs.Cercaria, data.Cercaria, 3, SpawnSide.Left)),
                W(1.0f, E(prefabs.ProteusBacteria, data.Proteus, 1), E(prefabs.Leptospira, data.Leptospira, 1, SpawnSide.Left)));
            Reabsorb(82f, 6.5f, ReabsorptionBubble.Kind.Glucosa);
            SolidBlock(93f, 95f, FloorY + 4f);                           // por ARRIBA
            Current(97f, 0f, 5f, 8.5f, new Vector2(0f, 3f), 1.3f);       // otra bomba: te sube
            Reabsorb(99f, 2.5f, ReabsorptionBubble.Kind.Aminoacido);
            EnemyAt(prefabs.Leptospira, 104f, FloorY + 5f);
            Node("Diuretico", 108f, FloorY + 4.5f).AddComponent<DiureticPickup>();
            Reabsorb(112f, 6f, ReabsorptionBubble.Kind.Agua);
            SolidBlock(118f, 124f, FloorY + 8.6f);                        // sal del agua de un salto (cerca de la superficie)
            Checkpoint(121f);

            // ---------- 3) Asa de Henle, rama que BAJA: agua salada ----------
            Water(124f, 176f, 1f, 9f, true, true, AguaSalada);
            Tip(126f, "ASA DE HENLE", "ASA DE HENLE: el túbulo baja en U. Entre más hondo, el agua está más SALADA y FLOTAS más: mantén ABAJO " +
                "para pasar por debajo de las paredes. Cuidado con los CRISTALES DE SAL y las corrientes.");
            HangingWall(132f, FloorY + 2.6f, FloorY + 18f, 2f);
            Current(135f, 0f, 9f, 9f, new Vector2(-2.6f, 0f), 1.7f);     // corriente de regreso (idea del equipo)
            Salt(139f, 3f, 1.5f);
            EnemyAt(prefabs.Leptospira, 141f, FloorY + 5f);
            Salt(143f, 6f, 1f);
            HangingWall(146f, FloorY + 2.2f, FloorY + 18f, 2f);
            Reabsorb(148f, 1.1f, ReabsorptionBubble.Kind.Agua);          // premio de lo hondo
            Checkpoint(149f);
            Current(150f, 0f, 9f, 9f, new Vector2(2.2f, 0f), 1.5f);
            Swarm(prefabs.Cercaria, 152f, 5f, 2);
            Salt(153f, 2f, 1.2f);
            Salt(156f, 5.5f, 1.5f);
            HangingWall(160f, FloorY + 2.6f, FloorY + 18f, 2f);
            Reabsorb(162f, 1.1f, ReabsorptionBubble.Kind.Glucosa);
            EnemyAt(prefabs.Leptospira, 165f, FloorY + 6f);
            Salt(166f, 3f, 1.5f);

            // ---------- 4) Rama que SUBE: el chorro te lanza arriba ----------
            Tip(169f, "RAMA QUE SUBE", "La rama que SUBE del asa: aquí la sal sale del túbulo y el agua corre hacia arriba. ¡Déjate llevar por el chorro!");
            Current(170f, 0f, 6f, 9.5f, new Vector2(0f, 5f));
            SolidBlock(176f, 200f, FloorY + 9.5f);
            EnemyAt(prefabs.EColi, 182f, FloorY + 9.5f);
            Swarm(prefabs.Cercaria, 186f, 11f, 3);
            Checkpoint(188f);
            EnemyAt(prefabs.EColi, 194f, FloorY + 9.5f);
            OralSerum(198f, FloorY + 10.5f);

            // ---------- 5) Minijefe: colonia de Proteus (biopelícula) ----------
            Water(200f, 234f, 1f, 8f, false, true, Biopelicula);
            Tip(201f, "BIOPELÍCULA", "Algo tapa el túbulo: una BIOPELÍCULA de Proteus. Las bacterias en baba aguantan más los medicamentos.");
            Arena("Arena_ProteusColonia", 205f, 26f, null,
                W(1f, E(prefabs.ProteusColoniaJefe, data.ProteusColonia, 1)));
            Platform(210f, 3f, 3f);
            Platform(216.5f, 5.5f, 3f);
            SolidBlock(234f, 240f, FloorY + 8.6f);
            Checkpoint(237f);

            // ---------- 6) Túbulo colector: la hormona ADH (dos ductos) ----------
            Tip(241f, "ADH", "TÚBULO COLECTOR: la hormona ADH decide cuánta AGUA guarda tu cuerpo. Dispárale al botón ADH: el agua SUBE y tú con ella.");
            BuoyancyZone duct1 = Water(240f, 258f, 0.8f, 6.5f, false, false, Orina);
            ShootSwitch adh1 = SwitchAt(249f, FloorY + 3.5f, -1f, "ADH");   // un balazo y el agua sube (se queda arriba)
            Node("ConexionADH", 249f, FloorY).AddComponent<SwitchToWater>().Configure(adh1, duct1);
            EnemyAt(prefabs.ProteusBacteria, 252f, FloorY + 6f);
            SolidBlock(258f, 263f, FloorY + 7f);
            BuoyancyZone duct2 = Water(263f, 283f, 0.8f, 9f, false, false, Orina);
            ShootSwitch adh2 = SwitchAt(271f, FloorY + 4.5f, -1f, "ADH");
            Node("ConexionADH", 271f, FloorY).AddComponent<SwitchToWater>().Configure(adh2, duct2);
            Swarm(prefabs.Cercaria, 266f, 2f, 3);
            EnemyAt(prefabs.ProteusBacteria, 277f, FloorY + 7f);
            Reabsorb(268f, 7.5f, ReabsorptionBubble.Kind.Agua);
            SolidBlock(283f, 289f, FloorY + 9.5f);
            Checkpoint(286f);

            // ---------- 7) Uréter: la ola de orina y la piedra que rueda ----------
            Tip(290f, "URÉTER", "URÉTER: el tubo que baja la orina a la VEJIGA. Sus paredes se aprietan en ondas (peristalsis)... ¡y algo rueda atrás de ti!");
            Water(289f, 340f, 1.4f, 1.4f, false, true, Orina);
            Current(289f, 0f, 51f, 1.8f, new Vector2(2.4f, 0f));          // la orina corre hacia la vejiga
            Node("PiedraQueRueda", 293f, FloorY).AddComponent<RollingStoneChase>().Configure(293f, 334f, FloorY, 5.4f);
            Platform(300f, 2.4f, 2.4f);
            EnemyAt(prefabs.EColi, 306f, FloorY);
            Platform(313f, 2.6f, 2.4f);
            EnemyAt(prefabs.Leptospira, 318f, FloorY + 4f);
            Platform(326f, 2.4f, 2.4f);
            Checkpoint(342f);
            RinonBody(342f);   // tramo nuevo: E. coli de las fimbrias (lo que sigue se recorre RinonExtra)

            // ---------- 8) Pelvis renal: el cálculo gigante ----------
            Tip(343.5f + RinonExtra, "CÁLCULO", "Un CÁLCULO gigante tapa la pelvis del riñón. Las balas rebotan: pégale en la GRIETA que brilla.");
            Arena("Arena_Calculo", 346f + RinonExtra, 25f, null,
                W(1.2f, E(prefabs.CalculoJefe, data.CalculoJefe, 1)));
            Platform(350f + RinonExtra, 3.2f, 2.6f);
            Platform(358.5f + RinonExtra, 5f, 2.6f);
            Platform(367f + RinonExtra, 3.2f, 2.6f);

            if (manager != null)
                SetupUtils.SetString(manager, "completeMessage", "NODO: ¡Riñón limpio! Toma AGUA: así trabajan felices y no se forman piedras.");
        }

        // ================= JEFE FINAL: PACIENTE 000 (el Homúnculo) =================

        /// <summary>
        /// Techo sólido de bottomY hacia arriba (las paredes de la arteria en la sala de metástasis). Con el tejido del
        /// nivel, volteado: la orilla con poros queda hacia abajo.
        /// </summary>
        private void Ceiling(float fromX, float toX, float bottomY)
        {
            float width = toX - fromX;
            const float height = 6f;
            var go = new GameObject("Techo");
            go.transform.SetParent(environment, false);
            go.transform.position = new Vector3(fromX + width * 0.5f, bottomY, 0f);
            go.layer = PhysicsLayers.Ground;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, height);
            box.offset = new Vector2(0f, height * 0.5f);
            if (tissueFloor != null)
            {
                Transform flipped = SetupUtils.Child(go.transform, "Volteado", Vector3.zero).transform;
                flipped.localScale = new Vector3(1f, -1f, 1f);
                TissueGround(flipped, width, height, Color.white, false);
            }
            else SetupUtils.SpriteChild(go.transform, "Techo", PlaceholderArt.Square, currentStyle.floor, Vector3.zero, new Vector2(width, height), -99);
        }

        /// <summary>Fondo de una SALA: solo se ve con la cámara adentro (su vida de fondo también).</summary>
        private void RoomBackdrop(string backdropName, float fromX, float toX)
        {
            Sprite art = LoadBackdrop(backdropName);
            if (art == null) return;
            var back = new GameObject("Fondo_Sala_" + backdropName);
            back.transform.SetParent(environment, false);
            var renderer = back.AddComponent<SpriteRenderer>();
            renderer.sprite = art;
            renderer.sortingOrder = -299;   // encima del fondo general
            back.AddComponent<LevelBackdrop>().ConfigureZone(fromX, toX);
            AddAmbientLife(back, backdropName);
        }

        /// <summary>Sala de metástasis: el script (MetastasisRoom) y su fondo. El piso y lo demás lo pone quien la llama.</summary>
        private MetastasisRoom Room(MetastasisRoom.Kind kind, string title, string hint, float left, float right, Vector2 entry,
            float seedSize, EnemyData seed, Color accent, string backdrop, params Vector2[] seedSpots)
        {
            RoomBackdrop(backdrop, left, right);
            MetastasisRoom room = Node("SalaMetastasis_" + kind, left, FloorY).AddComponent<MetastasisRoom>();
            room.Configure(kind, title, hint, left, right, FloorY, entry, seedSpots, seedSize, seed, data.Table, accent);
            return room;
        }

        /// <summary>Pinta de morado lo que ya está armado (el piso del pasillo y la arena: tejido "enfermo").</summary>
        private void TintBuilt(int upToChild, Color tint)
        {
            for (int i = 0; i < upToChild && i < environment.childCount; i++)
            {
                Transform t = environment.GetChild(i);
                if (!(t.name.StartsWith("Floor_") || t.name == "Platform" || t.name == "BloqueTejido")) continue;
                foreach (SpriteRenderer r in t.GetComponentsInChildren<SpriteRenderer>(true)) r.color = r.color * tint;
            }
        }

        /// <summary>Fondo del tumor (pasillo y arena del jefe final). Si todavía no está pintado, se usa el del bazo en morado.</summary>
        private const string TumorBackdrop = "Fondo_Homunculo";

        private void BuildFinal()
        {
            // PACIENTE 000 (ver el plan del jefe final): pasillo de entrada [-10, 22], la ARENA [24, 54] donde el Homúnculo
            // pelea en 4 fases, y lejos a la derecha (sin camino a pie) las 6 SALAS DE METÁSTASIS, cada una con el fondo y
            // el tejido de su órgano: a ellas se llega por los portales que abre el jefe al terminar las fases 1, 2 y 3.
            const float arenaLeft = 24f, arenaRight = 54f, bossX = 39f;
            bool tumorArt = LoadBackdrop(TumorBackdrop) != null;
            LevelManager manager = BuildLevelBase(362f, new LevelStyle
            {
                background = new Color(0.1f, 0.02f, 0.1f),
                wall = new Color(0.32f, 0.08f, 0.3f),
                floor = new Color(0.45f, 0.14f, 0.42f),
                floorEdge = new Color(0.95f, 0.6f, 1f),
                blob = new Color(0.7f, 0.3f, 0.75f, 0.28f),
                decor = Decor.Blobs,
                backdrop = tumorArt ? TumorBackdrop : "Fondo_Bazo",
                tissue = "Bazo",
            }, "NODO: Caballero... esto no vino de fuera. Lo hizo el propio cuerpo del paciente.",
                new Vector2(62f, 400f));   // después de la arena no hay piso: las salas tienen el suyo

            // El fondo general: el del tumor (con su vida de fondo, que solo se ve en el pasillo y la arena: las salas
            // tienen la suya) o, si falta, el bazo pintado de morado (células que ya no obedecen).
            Transform fondo = environment.Find("Fondo");
            if (fondo != null)
            {
                if (tumorArt) fondo.GetComponent<LevelBackdrop>().ConfigureZone(-10f, 62f);
                else
                {
                    fondo.GetComponent<SpriteRenderer>().color = new Color(0.8f, 0.6f, 1f);
                    fondo.GetComponent<LevelBackdrop>().Configure(-10f, 60f);
                }
            }

            // ---------- Pasillo ----------
            Tip(-1f, "NÚCLEO", "El Homúnculo tiene un NÚCLEO morado: ahí le haces el daño completo; en el cuerpo, solo la mitad. " +
                "Súbete a las plataformas para quedar a su altura.");
            Platform(4f, 2.4f, 2.6f);
            Tip(7f, "8 MEDICAMENTOS", "Aquí traes los OCHO medicamentos. Cuando MUTE va a resistir el que más uses: ¡cambia de cápsula!");
            EnemyAt(prefabs.HomunculoClon, 10.5f, FloorY);
            Platform(12.5f, 3.2f, 2.6f);
            EnemyAt(prefabs.HomunculoClon, 15.5f, FloorY);
            OralSerum(18f, FloorY + 1f);
            Checkpoint(20f);
            Sign(Signpost.Kind.Warning, 21.6f, FloorY, "¡JEFE!");

            // ---------- Arena ----------
            // Plataformas a la altura del núcleo (y donde salen los orbes de la fase 4: jefe ± 9.5 y ± 6.5).
            Platform(bossX - 9.5f, FloorY + 3.3f, 2.8f);
            Platform(bossX + 9.5f, FloorY + 3.3f, 2.8f);
            Platform(bossX - 6.5f, FloorY + 4.6f, 2.4f);
            Platform(bossX + 6.5f, FloorY + 4.6f, 2.4f);
            SolidBlock(arenaRight, arenaRight + 3f, FloorY + 13f);   // pared de la derecha (la de la izquierda la cierra la pelea)
            int built = environment.childCount;
            TintBuilt(built, new Color(0.85f, 0.7f, 1f));

            var fight = Node("PeleaFinal", bossX, FloorY).AddComponent<HomunculusFight>();
            var rooms = new List<MetastasisRoom>();

            // ---------- Sala 1 (fase 1): PULMÓN · la tos te avienta a los huecos ----------
            LoadLevelTissue("Pulmones");
            FloorSegment("Pulmon_Piso1", 88f, 97f);
            FloorSegment("Pulmon_Piso2", 99.6f, 106f);
            FloorSegment("Pulmon_Piso3", 108.6f, 122f);
            CartilageRing(94.5f);
            CartilageRing(103f);
            CartilageRing(111.5f);
            Node("TosDelPulmon", 105f, FloorY).AddComponent<WindBlast>().Configure(90f, 120f, false, null, 3.6f, -1,
                "El pulmón se aprieta... ¡va a toser!", "¡COF! Párate bajo un ANILLO de cartílago y la tos no te avienta a los huecos.");
            rooms.Add(Room(MetastasisRoom.Kind.Lung, "PULMÓN",
                "NODO: ¡Una semilla en el PULMÓN! Cuando tosa, cúbrete bajo un ANILLO de cartílago... y cuidado con los huecos.",
                90f, 120f, new Vector2(92f, FloorY + 0.1f), 1.4f, data.HomunculoSemilla, new Color(0.55f, 0.82f, 1f), "Fondo_Pulmones",
                new Vector2(114f, FloorY), new Vector2(118.2f, FloorY)));

            // ---------- Sala 2 (fase 1): ESTÓMAGO · el ácido sube; trepa hasta la semilla ----------
            LoadLevelTissue("Estomago");
            FloorSegment("Estomago_Piso", 134f, 162f);
            Platform(140.5f, FloorY + 1.8f, 2.8f);
            Platform(144.5f, FloorY + 3.4f, 2.6f);
            Platform(148.5f, FloorY + 5f, 2.6f);
            Platform(152.5f, FloorY + 6.6f, 2.6f);
            Platform(156.5f, FloorY + 8.2f, 2.6f);
            Platform(152.5f, FloorY + 9.8f, 2.6f);
            Platform(148.5f, FloorY + 11.4f, 3.6f);
            RisingFlood acid = Flood(136f, 160f, FloorY + 10.4f, 0.55f);
            SetupUtils.SetString(acid, "message", "¡El ÁCIDO del estómago sube! Trepa rápido hasta la semilla.");
            SetupUtils.SetColor(acid, "deep", new Color(0.28f, 0.55f, 0.08f, 0.9f));
            SetupUtils.SetColor(acid, "surface", new Color(0.55f, 1f, 0.2f, 0.88f));
            SetupUtils.SetColor(acid, "outline", new Color(0.1f, 0.25f, 0.02f, 1f));
            rooms.Add(Room(MetastasisRoom.Kind.Stomach, "ESTÓMAGO",
                "NODO: ¡El ácido del ESTÓMAGO va a subir! Trepa por los pliegues hasta la semilla de hasta arriba.",
                136f, 160f, new Vector2(138f, FloorY + 0.1f), 1.5f, data.HomunculoSemilla, new Color(0.62f, 1f, 0.3f), "Fondo_Estomago",
                new Vector2(147.8f, FloorY + 11.4f)));

            // ---------- Sala 3 (fase 2): MÉDULA · surfea el impulso por las 3 fibras hasta la semilla ----------
            LoadLevelTissue("Medula");
            FloorSegment("Medula_Piso1", 174f, 184f);
            FloorSegment("Medula_Piso2", 214f, 226f);
            AxonSurf surf = Surf(184f, 214f, 5.5f, "¡SURF! {derecha} acelera y {izquierda} frena. La semilla está del otro lado.");
            surf.AddLine(188f, 191f, 3, 1);
            surf.AddBlock(195f, 1);
            surf.AddLine(193f, 197f, 3, 2);
            surf.AddDischarge(202f, 2.2f, 0.9f, 0f, 0, 1);
            surf.AddLesion(204f, 1f, 2);
            surf.AddArc(202.5f, 206f, 4, 1.6f, 2);
            surf.AddBlock(210f, 0);
            surf.AddBlock(210f, 2);
            surf.AddLine(208f, 212f, 3, 1);
            rooms.Add(Room(MetastasisRoom.Kind.Spine, "MÉDULA",
                "NODO: La semilla está del otro lado de la MÉDULA. ¡Surfea el impulso por las fibras!",
                176f, 224f, new Vector2(178f, FloorY + 0.1f), 1.5f, data.HomunculoSemilla, new Color(1f, 0.85f, 0.3f), "Fondo_Medula",
                new Vector2(220f, FloorY)));

            // ---------- Sala 4 (fase 2): ARTERIA · otra vez en la nanocápsula ----------
            LoadLevelTissue("Arteria");
            FloorSegment("Arteria_Piso", 232f, 256f);
            Ceiling(232f, 256f, FloorY + 6.4f);
            MetastasisRoom artery = Room(MetastasisRoom.Kind.Artery, "ARTERIA",
                "NODO: ¡Otra vez en la NANOCÁPSULA! Esquiva los trombos y revienta los 3 nódulos que flotan en la sangre.",
                234f, 254f, new Vector2(236.5f, FloorY + 2.4f), 1.2f, data.HomunculoNodulo, new Color(1f, 0.32f, 0.36f), "Fondo_ArteriasVenas",
                new Vector2(245.5f, FloorY + 3.2f), new Vector2(249.5f, FloorY + 1f), new Vector2(252f, FloorY + 3.9f));
            artery.SetShipArt(PrefabSetup.ArtByWidth(ShipArtPath, 2.3f));
            rooms.Add(artery);

            // ---------- Sala 5 (fase 3): HIPOCAMPO · camino de memoria ----------
            LoadLevelTissue("Hipocampo");
            FloorSegment("Hipocampo_Piso1", 268f, 276.5f);
            FloorSegment("Hipocampo_Piso2", 292.5f, 300f);
            MemoryBridge(278.3f, 5, 275.2f, "NODO: Camino de memoria. Toca RECORDAR y fíjate cuáles recuerdos brillan: arriba o abajo en cada columna.");
            rooms.Add(Room(MetastasisRoom.Kind.Memory, "HIPOCAMPO",
                "NODO: Para llegar a esta semilla hay que RECORDAR el camino. Toca la neurona y memoriza.",
                270f, 298f, new Vector2(272f, FloorY + 0.1f), 1.5f, data.HomunculoSemilla, new Color(0.78f, 0.58f, 1f), "Fondo_Hipocampo",
                new Vector2(295.5f, FloorY)));

            // ---------- Sala 6 (fase 3): AMÍGDALAS · semilla acorazada; tus linfocitos la marcan ----------
            LoadLevelTissue("Boca");
            FloorSegment("Amigdalas_Piso", 312f, 342f);
            Platform(323f, FloorY + 2.4f, 2.6f);
            Platform(329f, FloorY + 3.6f, 2.6f);
            MetastasisRoom tonsil = Room(MetastasisRoom.Kind.Tonsil, "AMÍGDALAS",
                "NODO: Esta semilla está ACORAZADA. Tus LINFOCITOS la marcan con anticuerpos: ¡pégale cuando brille!",
                314f, 340f, new Vector2(316f, FloorY + 0.1f), 1.7f, data.HomunculoSemilla, new Color(1f, 0.55f, 0.66f), "Fondo_Amigdalas",
                new Vector2(334.5f, FloorY));
            tonsil.SetMinion(prefabs.HomunculoClon);
            rooms.Add(tonsil);

            fight.Configure(prefabs.HomunculoJefe, arenaLeft + 2f, arenaLeft, arenaRight, FloorY, bossX,
                new[] { new Vector2(arenaLeft + 3f, FloorY), new Vector2(arenaRight - 3f, FloorY) }, rooms.ToArray());

            if (manager != null)
            {
                SetupUtils.SetString(manager, "completeMessage", "¡PACIENTE 000: EXTIRPADO!");
                SetupUtils.SetFloat(manager, "exitX", 9999f);   // no hay salida: se gana venciendo al Homúnculo
            }
        }

        private void BuildSandbox()
        {
            BuildLevelBase(70f, new LevelStyle
            {
                background = new Color(0.1f, 0.1f, 0.12f),
                wall = new Color(0.3f, 0.3f, 0.34f),
                floor = new Color(0.45f, 0.45f, 0.5f),
                floorEdge = new Color(0.6f, 0.6f, 0.65f),
                blob = new Color(0.4f, 0.4f, 0.45f, 0.5f)
            }, "SANDBOX: escena libre para probar mecánicas. Duplícala para tus pruebas.",
                new Vector2(5f, 2f));

            Acid(1f);
            Platform(-3f, 2.2f, 3f);
            Platform(1f, 3.8f, 2.5f);

            Arena("Arena_Enemigos", 10f, 20f, "Todos los enemigos",
                W(0.5f, E(prefabs.HPylori, data.HPylori, 1), E(prefabs.Giardia, data.Giardia, 1, SpawnSide.Left)),
                W(0.8f, E(prefabs.Rotavirus, data.Rotavirus, 1), E(prefabs.Entamoeba, data.Entamoeba, 1, SpawnSide.Left)),
                W(0.8f, E(prefabs.CDifficile, data.CDifficile, 1), E(prefabs.Oxiuro, data.Oxiuro, 2, SpawnSide.Left)),
                // Un tipo de comportamiento por oleada, para probarlos todos (ver EnemyBehavior).
                W(0.8f, E(prefabs.SMutans, data.SMutans, 2), E(prefabs.SAureus, data.SAureus, 1, SpawnSide.Left)),
                W(0.8f, E(prefabs.Pertussis, data.Pertussis, 1), E(prefabs.Neumococo, data.Neumococo, 2, SpawnSide.Left)),
                W(0.8f, E(prefabs.Rinovirus, data.Rinovirus, 2), E(prefabs.Polen, data.Polen, 2, SpawnSide.Left)),
                W(0.8f, E(prefabs.Influenza, data.Influenza, 1), E(prefabs.Tuberculosis, data.Tuberculosis, 1, SpawnSide.Left)),
                W(0.8f, E(prefabs.Meningococo, data.Meningococo, 1), E(prefabs.Poliovirus, data.Poliovirus, 1, SpawnSide.Left)),
                W(0.8f, E(prefabs.Herpes, data.Herpes, 1), E(prefabs.Rabia, data.Rabia, 2, SpawnSide.Left)));
            Platform(14f, 2.2f, 3f);
            Platform(22f, 2.2f, 3f);
            Platform(18f, 4.6f, 2.5f); // más alta: para ver que los enemigos suben y bajan

            Arena("Arena_Jefe", 38f, 22f, "Jefe lombriz (versión final)",
                W(1.0f, E(prefabs.LombrizGrueso, data.Lombriz, 1)));
        }
    }
}
