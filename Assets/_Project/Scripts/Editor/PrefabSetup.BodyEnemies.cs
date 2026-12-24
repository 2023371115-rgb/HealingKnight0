using System;
using System.Collections.Generic;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Enemies;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HealingKnight.EditorTools
{
    /// <summary>
    /// PREFABS de los 18 élites y minijefes de respiratorio, nervioso y circulatorio, y de las piezas que se colocan en
    /// los niveles (macrófago aliado y plataforma de músculo cardiaco).
    ///  - Élite = copia del prefab del patógeno común (su dibujo, física, IA y hurtbox) con su EnemyData de élite,
    ///    más grande, con EliteEnemy (sello, aviso, premio) y su módulo de habilidad con su PERFIL. Los patógenos que no
    ///    tienen común (tétanos, zóster, adenovirus, Leishmania, dengue, Coxsackie) usan el cuerpo de uno parecido con
    ///    figuras propias encima (provisionales: el arte final se pone sin tocar la lógica).
    ///  - Minijefe = EnemyHealth + Hurtbox + su componente (dibuja su arte al empezar).
    /// Los efectos de un momento (proyectiles, ondas, nubes, avisos, indicadores) son componentes con fábrica
    /// (PathogenShot.Fire, RadialWave.Spawn, HazardCloud.Spawn, Telegraph..., como EliteShot y PushWave): no llevan prefab.
    /// Solo se arma lo que falta (como todo el proyecto base).
    /// </summary>
    internal partial class PrefabSetup
    {
        public const string ElitesFolder = Folder + "/Enemies/Elites";
        public const string MiniBossFolder = Folder + "/Bosses/Minijefes";

        public EnemyHealth MiniMastocito, MiniDifteria, MiniVsr, MiniCisticerco;
        public EnemyHealth EliteSAureusCoagulasa, EliteInfluenzaNeuraminidasa, EliteNeumococoEncapsulado, EliteTuberculosisGranuloma, EliteSPyogenesImitador;
        public EnemyHealth EliteTetanos, EliteVaricelaZoster, EliteMeningococoPurpura, EliteHerpesMemoria, EliteAdenovirus;
        public EnemyHealth EliteLeishmania, EliteDengue, EliteCoxsackie, EliteEColiFimbrias;
        public AllyMacrophage Macrofago;
        public BeatLiftPlatform PlataformaCardiaca;

        private void BuildBodyEnemies()
        {
            // ---------- Minijefes ----------
            MiniMastocito = MiniBossPrefab<MastocitoBoss>("Minijefe_Mastocito", data.MiniMastocito, data.Profile("R-01"));
            MiniDifteria = MiniBossPrefab<DifteriaBoss>("Minijefe_Difteria", data.MiniDifteria, data.Profile("R-03"));
            MiniVsr = MiniBossPrefab<VsrBoss>("Minijefe_VSR", data.MiniVsr, data.Profile("R-05"));
            MiniCisticerco = MiniBossPrefab<CisticercoBoss>("Minijefe_Cisticerco", data.MiniCisticerco, data.Profile("N-01"));

            // ---------- Élites de patógenos que ya existen (su mismo dibujo, más grande) ----------
            EliteSAureusCoagulasa = ElitePrefab<CoagulaseAbility>("Elite_SAureusCoagulasa", SAureus, data.EliteSAureusCoagulasa, EliteKind.SAureusCoagulasa, data.Profile("R-02"));
            EliteInfluenzaNeuraminidasa = ElitePrefab<NeuraminidaseAbility>("Elite_InfluenzaNeuraminidasa", Influenza, data.EliteInfluenzaNeuraminidasa, EliteKind.InfluenzaNeuraminidasa, data.Profile("R-04"),
                Influenza, data.Influenza);
            EliteNeumococoEncapsulado = ElitePrefab<CapsuleAbility>("Elite_NeumococoEncapsulado", Neumococo, data.EliteNeumococoEncapsulado, EliteKind.NeumococoEncapsulado, data.Profile("R-06"));
            EliteTuberculosisGranuloma = ElitePrefab<GranulomaAbility>("Elite_TuberculosisGranuloma", Tuberculosis, data.EliteTuberculosisGranuloma, EliteKind.TuberculosisGranuloma, data.Profile("R-07"));
            EliteSPyogenesImitador = ElitePrefab<MimicAbility>("Elite_SPyogenesImitador", SPyogenes, data.EliteSPyogenesImitador, EliteKind.SPyogenesImitador, data.Profile("R-08"));
            EliteMeningococoPurpura = ElitePrefab<PurpuraAbility>("Elite_MeningococoPurpura", Meningococo, data.EliteMeningococoPurpura, EliteKind.MeningococoPurpura, data.Profile("N-04"),
                Meningococo, data.Meningococo);
            EliteHerpesMemoria = ElitePrefab<MemoryHerpesAbility>("Elite_HerpesMemoria", Herpes, data.EliteHerpesMemoria, EliteKind.HerpesMemoria, data.Profile("N-05"));
            EliteEColiFimbrias = ElitePrefab<FimbriaeAbility>("Elite_EColiFimbrias", EColi, data.EliteEColiFimbrias, EliteKind.EColiFimbrias, data.Profile("C-04"),
                EColi, data.EColi);

            // ---------- Élites nuevos (cuerpo prestado + figuras propias) ----------
            EliteTetanos = ElitePrefab<TetanusAbility>("Elite_Tetanos", Pertussis, data.EliteTetanos, EliteKind.Tetanos, data.Profile("N-02"), null, null, DrawTetanus);
            EliteVaricelaZoster = ElitePrefab<ZosterAbility>("Elite_VaricelaZoster", Herpes, data.EliteVaricelaZoster, EliteKind.VaricelaZoster, data.Profile("N-03"), null, null, DrawZoster);
            EliteAdenovirus = ElitePrefab<RedEyeAbility>("Elite_AdenovirusOjoRojo", Rinovirus, data.EliteAdenovirus, EliteKind.AdenovirusOjoRojo, data.Profile("N-06"), null, null, DrawAdenovirus);
            EliteLeishmania = ElitePrefab<LeishmaniaAbility>("Elite_Leishmania", Herpes, data.EliteLeishmania, EliteKind.Leishmania, data.Profile("C-01"), null, null, DrawLeishmania);
            EliteDengue = ElitePrefab<DengueAbility>("Elite_Dengue", Influenza, data.EliteDengue, EliteKind.Dengue, data.Profile("C-02"), null, null, DrawDengue);
            EliteCoxsackie = ElitePrefab<CoxsackieAbility>("Elite_Coxsackie", Rinovirus, data.EliteCoxsackie, EliteKind.Coxsackie, data.Profile("C-03"), null, null, DrawCoxsackie);

            // ---------- Piezas del nivel ----------
            Macrofago = LoadOrBuild<AllyMacrophage>($"{Folder}/Level/Macrofago_Aliado.prefab", () =>
            {
                var go = new GameObject("Macrofago_Aliado");
                go.AddComponent<AllyMacrophage>();
                Hurtbox box = go.AddComponent<Hurtbox>();
                SetHurtbox(box, new Vector2(0f, 0.8f), new Vector2(1.5f, 1.5f));
                return go;
            });
            PlataformaCardiaca = LoadOrBuild<BeatLiftPlatform>($"{Folder}/Level/Plataforma_MusculoCardiaco.prefab", () =>
            {
                var go = new GameObject("Plataforma_MusculoCardiaco");
                go.AddComponent<BeatLiftPlatform>().Configure(2.6f, 1.6f);
                return go;
            });
        }

        private EnemyHealth MiniBossPrefab<T>(string name, EnemyData bossData, EnemyProfile profile) where T : ProfiledMiniBoss
        {
            return LoadOrBuild<EnemyHealth>($"{MiniBossFolder}/{name}.prefab", () =>
            {
                var go = new GameObject(name);
                go.layer = Gameplay.Movement.PhysicsLayers.Enemy;
                var health = go.AddComponent<EnemyHealth>();
                SetupUtils.SetRef(health, "data", bossData);
                SetupUtils.SetRef(health, "effectivenessTable", data.Table);
                go.AddComponent<Hurtbox>();
                T boss = go.AddComponent<T>();
                boss.SetProfile(profile);
                EditorUtility.SetDirty(boss);
                return go;
            });
        }

        private EnemyHealth ElitePrefab<T>(string name, EnemyHealth template, EnemyData eliteData, EliteKind kind, EnemyProfile profile,
            EnemyHealth spawnPrefab = null, EnemyData spawnData = null, Action<Transform, EnemyData> redraw = null) where T : EliteAbility
        {
            return LoadOrBuild<EnemyHealth>($"{ElitesFolder}/{name}.prefab", () =>
            {
                if (template == null || eliteData == null) return new GameObject(name + "_FALTA_PLANTILLA");
                var go = Object.Instantiate(template.gameObject);   // copia suelta (no enlazada al prefab del común)
                go.name = name;
                var health = go.GetComponent<EnemyHealth>();
                SetupUtils.SetRef(health, "data", eliteData);
                SetupUtils.SetRef(health, "effectivenessTable", data.Table);
                var brain = go.GetComponent<EnemyBrain>();
                if (brain != null) SetupUtils.SetRef(brain, "data", eliteData);

                float scale = profile != null ? Mathf.Max(0.5f, profile.visual.scale) : 1.35f;
                Transform visual = go.transform.Find("Visual");
                if (visual != null)
                {
                    if (redraw != null)
                    {
                        // Figuras propias en lugar del dibujo del patógeno prestado.
                        for (int i = visual.childCount - 1; i >= 0; i--) Object.DestroyImmediate(visual.GetChild(i).gameObject);
                        redraw(visual, eliteData);
                        var body = visual.Find("Body");
                        if (body != null) SetupUtils.SetRefArray(health, "flashRenderers", new Object[] { body.GetComponent<SpriteRenderer>() });
                    }
                    visual.localScale *= scale;
                }
                var hurt = go.GetComponent<Hurtbox>();
                if (hurt != null)
                {
                    var so = new SerializedObject(hurt);
                    SerializedProperty off = so.FindProperty("offset"), size = so.FindProperty("size");
                    if (off != null) off.vector2Value *= scale;
                    if (size != null) size.vector2Value *= scale;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                var elite = go.AddComponent<EliteEnemy>();
                Color color = profile != null ? profile.visual.color : eliteData.tint;
                elite.Configure(kind, color, profile != null ? profile.intro : "", 0f, 0f, 0f);
                if (profile != null)
                {
                    elite.ConfigureReward(profile.reward.heal, profile.reward.bombs, profile.reward.message);
                    List<Core.Combat.MedicationData> useful = profile.UsefulMedications();
                    if (useful.Count > 0) elite.SetCounter(useful[0]);
                }
                elite.SetSpawn(spawnPrefab, spawnData);
                T ability = go.AddComponent<T>();
                ability.SetProfile(profile);
                EditorUtility.SetDirty(elite);
                EditorUtility.SetDirty(ability);
                return go;
            });
        }

        // ---------- Figuras provisionales de los patógenos nuevos (PlaceholderArt: se guardan en el prefab) ----------

        private static SpriteRenderer Part(Transform parent, string name, Sprite sprite, Color color, Vector2 pos, Vector2 size, int order) =>
            SetupUtils.SpriteChild(parent, name, sprite, color, new Vector3(pos.x, pos.y, 0f), size, order);

        /// <summary>Clostridium tetani: bastón con la ESPORA en una punta (forma de "palillo de tambor").</summary>
        private static void DrawTetanus(Transform v, EnemyData d)
        {
            Color c = d.tint, dark = Color.Lerp(c, Color.black, 0.45f);
            Part(v, "Contorno", PlaceholderArt.Capsule, dark, new Vector2(0f, 0.45f), new Vector2(1.5f, 0.6f), -1);
            Part(v, "Body", PlaceholderArt.Capsule, c, new Vector2(0f, 0.45f), new Vector2(1.38f, 0.48f), 0);
            Part(v, "EsporaContorno", PlaceholderArt.Circle, dark, new Vector2(0.72f, 0.45f), new Vector2(0.62f, 0.62f), 1);
            Part(v, "Espora", PlaceholderArt.Circle, new Color(0.95f, 0.92f, 0.8f), new Vector2(0.72f, 0.45f), new Vector2(0.5f, 0.5f), 2);
            Part(v, "Eye", PlaceholderArt.Circle, Color.black, new Vector2(-0.3f, 0.55f), new Vector2(0.14f, 0.14f), 2);
        }

        /// <summary>Varicela-zóster: virus redondo con envoltura y ampollitas alrededor.</summary>
        private static void DrawZoster(Transform v, EnemyData d)
        {
            Color c = d.tint;
            Part(v, "Envoltura", PlaceholderArt.Circle, Color.Lerp(c, Color.white, 0.35f), Vector2.zero, new Vector2(1.25f, 1.25f), -1);
            Part(v, "Body", PlaceholderArt.Circle, c, Vector2.zero, new Vector2(1f, 1f), 0);
            Part(v, "Capside", PlaceholderArt.Circle, Color.Lerp(c, Color.black, 0.35f), Vector2.zero, new Vector2(0.5f, 0.5f), 1);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Part(v, "Ampolla" + i, PlaceholderArt.Circle, new Color(1f, 0.88f, 0.8f), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.62f, new Vector2(0.2f, 0.2f), 1);
            }
            Part(v, "Eye", PlaceholderArt.Circle, Color.black, new Vector2(0.2f, 0.15f), new Vector2(0.13f, 0.13f), 2);
        }

        /// <summary>Adenovirus: cápside de veinte caras (icosaedro) con FIBRAS que salen de las esquinas.</summary>
        private static void DrawAdenovirus(Transform v, EnemyData d)
        {
            Color c = d.tint, dark = Color.Lerp(c, Color.black, 0.4f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var stick = Part(v, "Fibra" + i, PlaceholderArt.Capsule, dark, dir * 0.6f, new Vector2(0.5f, 0.08f), -1);
                stick.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                Part(v, "Perilla" + i, PlaceholderArt.Circle, Color.Lerp(c, Color.white, 0.3f), dir * 0.86f, new Vector2(0.18f, 0.18f), 0);
            }
            Part(v, "Body", PlaceholderArt.Circle, c, Vector2.zero, new Vector2(0.95f, 0.95f), 0);
            Part(v, "Cara", PlaceholderArt.Circle, Color.Lerp(c, Color.white, 0.25f), new Vector2(-0.12f, 0.12f), new Vector2(0.5f, 0.5f), 1);
            Part(v, "Eye", PlaceholderArt.Circle, Color.black, new Vector2(0.18f, 0.1f), new Vector2(0.13f, 0.13f), 2);
        }

        /// <summary>Leishmania (promastigote): cuerpo alargado con un FLAGELO al frente.</summary>
        private static void DrawLeishmania(Transform v, EnemyData d)
        {
            Color c = d.tint, dark = Color.Lerp(c, Color.black, 0.45f);
            Part(v, "Contorno", PlaceholderArt.Capsule, dark, Vector2.zero, new Vector2(1.25f, 0.62f), -1);
            Part(v, "Body", PlaceholderArt.Capsule, c, Vector2.zero, new Vector2(1.12f, 0.5f), 0);
            Part(v, "Nucleo", PlaceholderArt.Circle, dark, new Vector2(-0.15f, 0f), new Vector2(0.3f, 0.26f), 1);
            Part(v, "Flagelo1", PlaceholderArt.Capsule, dark, new Vector2(0.8f, 0.05f), new Vector2(0.5f, 0.07f), 0);
            Part(v, "Flagelo2", PlaceholderArt.Capsule, dark, new Vector2(1.18f, -0.05f), new Vector2(0.4f, 0.06f), 0);
            Part(v, "Eye", PlaceholderArt.Circle, Color.black, new Vector2(0.3f, 0.08f), new Vector2(0.12f, 0.12f), 2);
        }

        /// <summary>Dengue: virus esférico con envoltura de "escamas" (proteína E).</summary>
        private static void DrawDengue(Transform v, EnemyData d)
        {
            Color c = d.tint;
            Part(v, "Envoltura", PlaceholderArt.Circle, Color.Lerp(c, Color.black, 0.4f), Vector2.zero, new Vector2(1.22f, 1.22f), -1);
            Part(v, "Body", PlaceholderArt.Circle, c, Vector2.zero, new Vector2(1.08f, 1.08f), 0);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f + 0.2f;
                Part(v, "Escama" + i, PlaceholderArt.Circle, Color.Lerp(c, Color.white, 0.3f), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.36f, new Vector2(0.24f, 0.18f), 1);
            }
            Part(v, "Eye", PlaceholderArt.Circle, Color.black, new Vector2(0.2f, 0.12f), new Vector2(0.14f, 0.14f), 2);
        }

        /// <summary>Coxsackie: enterovirus chiquito y redondo (sin envoltura).</summary>
        private static void DrawCoxsackie(Transform v, EnemyData d)
        {
            Color c = d.tint;
            Part(v, "Contorno", PlaceholderArt.Circle, Color.Lerp(c, Color.black, 0.45f), Vector2.zero, new Vector2(0.95f, 0.95f), -1);
            Part(v, "Body", PlaceholderArt.Circle, c, Vector2.zero, new Vector2(0.84f, 0.84f), 0);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                Part(v, "Cara" + i, PlaceholderArt.Circle, Color.Lerp(c, Color.white, 0.25f), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.24f, new Vector2(0.2f, 0.2f), 1);
            }
            Part(v, "Eye", PlaceholderArt.Circle, Color.black, new Vector2(0.16f, 0.08f), new Vector2(0.12f, 0.12f), 2);
        }
    }
}
