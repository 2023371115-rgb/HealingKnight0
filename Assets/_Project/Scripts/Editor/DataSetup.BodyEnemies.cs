using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Gameplay.Enemies;
using UnityEditor;
using UnityEngine;

namespace HealingKnight.EditorTools
{
    /// <summary>
    /// ÉLITES Y MINIJEFES de respiratorio, nervioso y circulatorio (dic 2026): sus EnemyData (vida, velocidad y
    /// debilidades: el sistema de siempre), sus PERFILES (EnemyProfile: ataques, medicamentos, dificultad, textos),
    /// el asset de INTERACCIONES y sus fichas del bestiario. Como el resto, solo se crea lo que falta; la vida y el
    /// texto de biología se reaplican siempre (viven aquí, no en el inspector). Los perfiles NO se reescriben: son para
    /// editarse (bórralo y vuelve a correr "Crear proyecto base" para regenerarlo).
    /// </summary>
    internal partial class DataSetup
    {
        public EnemyData MiniMastocito, MiniDifteria, MiniVsr, MiniCisticerco;
        public EnemyData EliteSAureusCoagulasa, EliteInfluenzaNeuraminidasa, EliteNeumococoEncapsulado, EliteTuberculosisGranuloma, EliteSPyogenesImitador;
        public EnemyData EliteTetanos, EliteVaricelaZoster, EliteMeningococoPurpura, EliteHerpesMemoria, EliteAdenovirus;
        public EnemyData EliteLeishmania, EliteDengue, EliteCoxsackie, EliteEColiFimbrias;
        public EnemyInteractionSettings Interactions;
        public readonly Dictionary<string, EnemyProfile> BodyProfiles = new Dictionary<string, EnemyProfile>();

        private const string ProfileFolder = DataFolder + "/Enemies/Perfiles";

        public EnemyProfile Profile(string id) => BodyProfiles.TryGetValue(id, out EnemyProfile p) ? p : null;

        private static EnemyWeakness W(MedicationData m, Effectiveness e) => new EnemyWeakness { medication = m, result = e };

        private static AttackSpec Atk(string id, string name, float damage, float cooldown, float windup, int count, string description) =>
            new AttackSpec { id = id, displayName = name, damage = damage, cooldown = cooldown, windup = windup, count = count, description = description };

        private static MedicationEffect Rx(MedicationData m, MedicationResponse r, float duration, string note, float strength = 1f) =>
            new MedicationEffect { medication = m, response = r, duration = duration, note = note, strength = strength };

        private static EnemyTuning Tuning(float damage, float interval, float windup, float effect, float recovery, float resistance, int projectiles, int summons, float speed = 1f) =>
            new EnemyTuning
            {
                damage = damage, attackInterval = interval, windup = windup, effectDuration = effect, recovery = recovery,
                resistance = resistance, projectileCount = projectiles, summonCount = summons, speedMultiplier = speed
            };

        private void CreateBodyEnemies()
        {
            CreateBodyEnemyData();
            CreateBodyProfiles();
            Interactions = SetupUtils.LoadOrCreate<EnemyInteractionSettings>($"{DataFolder}/Resources/{EnemyInteractionSettings.ResourcePath}.asset", s => s.FillDefaults());
        }

        // ================================================================ EnemyData

        private void CreateBodyEnemyData()
        {
            // ---------- Respiratorio ----------
            MiniMastocito = Enemy("Jefe_Mastocito", e =>
            {
                e.displayName = "Mastocito desbocado";
                e.threat = ThreatType.Alergeno;
                e.maxHealth = 300f;
                e.knockbackResistance = 1f; e.hurtStunTime = 0f;
                e.linfocitoCharge = 5;
                e.tint = new Color(0.95f, 0.55f, 0.75f);
            });
            EliteSAureusCoagulasa = EliteOf("Elite_SAureusCoagulasa", SAureus, 4f, "S. aureus con coagulasa", e =>
            {
                e.behavior = EnemyBehavior.Walker;
                e.childCount = 0;
                e.childPrefab = null;
                e.tint = new Color(0.98f, 0.82f, 0.4f);
            });
            MiniDifteria = Enemy("Jefe_Difteria", e =>
            {
                e.displayName = "Difteria";
                e.threat = ThreatType.Bacteria;
                e.maxHealth = 420f;
                e.knockbackResistance = 1f; e.hurtStunTime = 0f;
                e.linfocitoCharge = 5;
                e.tint = new Color(0.55f, 0.5f, 0.75f);
            });
            EliteInfluenzaNeuraminidasa = EliteOf("Elite_InfluenzaNeuraminidasa", Influenza, 4f, "Influenza con neuraminidasa", e =>
                e.tint = new Color(0.6f, 0.68f, 1f));
            MiniVsr = Enemy("Jefe_VSR", e =>
            {
                e.displayName = "VSR (virus sincitial respiratorio)";
                e.threat = ThreatType.Virus;
                e.weaknesses.Add(W(Antiviral, Effectiveness.Partial));   // no hay un antiviral para todos los casos
                e.maxHealth = 360f;
                e.knockbackResistance = 1f; e.hurtStunTime = 0f;
                e.linfocitoCharge = 5;
                e.tint = new Color(0.7f, 0.45f, 1f);
            });
            EliteNeumococoEncapsulado = EliteOf("Elite_NeumococoEncapsulado", Neumococo, 4.5f, "Neumococo encapsulado", e =>
                e.tint = new Color(0.5f, 0.9f, 0.8f));
            EliteTuberculosisGranuloma = EliteOf("Elite_TuberculosisGranuloma", Tuberculosis, 2f, "Tuberculosis del granuloma", e =>
            {
                e.behavior = EnemyBehavior.Walker;   // el granuloma lo maneja su habilidad
                e.tint = new Color(0.85f, 0.4f, 0.45f);
            });
            EliteSPyogenesImitador = EliteOf("Elite_SPyogenesImitador", SPyogenes, 4.5f, "S. pyogenes imitador", e =>
                e.tint = new Color(1f, 0.5f, 0.55f));

            // ---------- Nervioso ----------
            MiniCisticerco = Enemy("Jefe_Cisticerco", e =>
            {
                e.displayName = "Cisticerco";
                e.threat = ThreatType.Parasito;
                // Antiinflamatorio y anticonvulsivo NO dañan al parásito: hacen otra cosa (ver su perfil).
                e.weaknesses.Add(W(Antiinflamatorio, Effectiveness.Ineffective));
                e.weaknesses.Add(W(Anticonvulsivo, Effectiveness.Ineffective));
                e.weaknesses.Add(W(Antibiotico, Effectiveness.Ineffective));
                e.weaknesses.Add(W(Antihistaminico, Effectiveness.Ineffective));
                e.maxHealth = 400f;
                e.knockbackResistance = 1f; e.hurtStunTime = 0f;
                e.linfocitoCharge = 5;
                e.tint = new Color(0.98f, 0.92f, 0.78f);
            });
            EliteTetanos = Enemy("Elite_Tetanos", e =>
            {
                e.displayName = "Tétanos";
                e.threat = ThreatType.Bacteria;
                e.behavior = EnemyBehavior.Walker;
                e.maxHealth = 110f; e.moveSpeed = 2f;
                e.attackDistance = 1f; e.attackWindup = 0.5f; e.attackDamage = 9f;
                e.knockbackResistance = 0.8f;
                e.linfocitoCharge = 3;
                e.tint = new Color(0.75f, 0.6f, 0.45f);
                e.visualScale = 1.1f;
            });
            EliteVaricelaZoster = Enemy("Elite_VaricelaZoster", e =>
            {
                e.displayName = "Varicela-zóster";
                e.threat = ThreatType.Virus;
                e.behavior = EnemyBehavior.Shooter;
                e.movement = EnemyMovement.Flying; e.flyHeight = 2.5f;
                e.weaknesses.Add(W(Antiinflamatorio, Effectiveness.Ineffective));
                e.maxHealth = 120f; e.moveSpeed = 2.4f;
                e.knockbackResistance = 0.8f;
                e.linfocitoCharge = 3;
                e.tint = new Color(0.95f, 0.55f, 0.55f);
                e.visualScale = 1.2f;
            });
            EliteMeningococoPurpura = EliteOf("Elite_MeningococoPurpura", Meningococo, 4.5f, "Meningococo de la púrpura", e =>
                e.tint = new Color(0.75f, 0.2f, 0.45f));
            EliteHerpesMemoria = EliteOf("Elite_HerpesMemoria", Herpes, 3.5f, "Herpes de la memoria", e =>
            {
                e.behavior = EnemyBehavior.Shooter;   // sus "trucos" los maneja la habilidad
                e.tint = new Color(0.72f, 0.5f, 1f);
            });
            EliteAdenovirus = Enemy("Elite_AdenovirusOjoRojo", e =>
            {
                e.displayName = "Adenovirus del ojo rojo";
                e.threat = ThreatType.Virus;
                e.behavior = EnemyBehavior.Shooter;
                e.movement = EnemyMovement.Flying; e.flyHeight = 3f;
                e.maxHealth = 110f; e.moveSpeed = 2.6f;
                e.knockbackResistance = 0.7f;
                e.linfocitoCharge = 3;
                e.tint = new Color(0.95f, 0.4f, 0.45f);
                e.visualScale = 1.2f;
            });

            // ---------- Circulatorio ----------
            EliteLeishmania = Enemy("Elite_Leishmania", e =>
            {
                e.displayName = "Leishmania";
                e.threat = ThreatType.Parasito;
                e.behavior = EnemyBehavior.Shooter;
                e.movement = EnemyMovement.Flying; e.flyHeight = 2.2f;
                e.maxHealth = 95f; e.moveSpeed = 3f;
                e.knockbackResistance = 0.7f;
                e.linfocitoCharge = 3;
                e.tint = new Color(0.45f, 0.9f, 0.4f);
            });
            EliteDengue = Enemy("Elite_Dengue", e =>
            {
                e.displayName = "Dengue";
                e.threat = ThreatType.Virus;
                e.behavior = EnemyBehavior.Shooter;
                e.movement = EnemyMovement.Flying; e.flyHeight = 3f;
                // No hay antiviral específico contra el dengue; el antiinflamatorio (aspirina/ibuprofeno) está CONTRAINDICADO.
                e.weaknesses.Add(W(Antiviral, Effectiveness.Partial));
                e.weaknesses.Add(W(Antiinflamatorio, Effectiveness.Ineffective));
                e.maxHealth = 100f; e.moveSpeed = 2.6f;
                e.knockbackResistance = 0.7f;
                e.linfocitoCharge = 3;
                e.tint = new Color(0.9f, 0.3f, 0.35f);
                e.visualScale = 1.15f;
            });
            EliteCoxsackie = Enemy("Elite_Coxsackie", e =>
            {
                e.displayName = "Coxsackie";
                e.threat = ThreatType.Virus;
                e.behavior = EnemyBehavior.Shooter;
                e.movement = EnemyMovement.Flying; e.flyHeight = 3f;
                e.maxHealth = 120f; e.moveSpeed = 2.4f;
                e.knockbackResistance = 0.7f;
                e.linfocitoCharge = 3;
                e.tint = new Color(0.95f, 0.55f, 0.45f);
                e.visualScale = 1.1f;
            });
            EliteEColiFimbrias = EliteOf("Elite_EColiFimbrias", EColi, 4f, "E. coli de las fimbrias", e =>
            {
                e.behavior = EnemyBehavior.Walker;
                e.tint = new Color(0.98f, 0.85f, 0.45f);
            });

            TuneBodySpecials();
        }

        /// <summary>Vida y biología de los 18 (se aplican siempre, como los del digestivo).</summary>
        private void TuneBodySpecials()
        {
            Tune(MiniMastocito, 300f, "Minijefe. No es un germen: es TU célula exagerando ante el polen (alergia). No se mata: se CALMA quitándole el polen y con antihistamínico. Golpearlo lo irrita más.");
            Tune(EliteSAureusCoagulasa, SAureus.maxHealth * 4f, "Élite. Su COAGULASA lo envuelve en un coágulo de FIBRINA (escudo con su propia barra). Las bombas lo rompen; si lo dejas en paz, se rehace.");
            Tune(MiniDifteria, 420f, "Minijefe. Su PSEUDOMEMBRANA gris cierra la tráquea: rompe los focos para recuperar espacio. Su toxina te frena; la ANTITOXINA la neutraliza. Vacuna DPT.");
            Tune(EliteInfluenzaNeuraminidasa, Influenza.maxHealth * 4f, "Élite. Infecta células de la pared que sueltan virus nuevos. El ANTIVIRAL (oseltamivir) inhibe la neuraminidasa: salen muchos menos. Rompe las células infectadas.");
            Tune(MiniVsr, 360f, "Minijefe. FUSIONA células en sincitios con vida compartida; con suficiente daño se fragmentan. Sepáralas a golpes. Causa más común de bronquiolitis en bebés.");
            Tune(EliteNeumococoEncapsulado, Neumococo.maxHealth * 4.5f, "Élite. Su CÁPSULA resbalosa protege un lado y deja una abertura que cambia. Las bombas la rompen. La vacuna enseña a reconocerla.");
            Tune(EliteTuberculosisGranuloma, Tuberculosis.maxHealth * 2f, "Élite. Se encierra en un GRANULOMA (latente e invulnerable) con nódulos que bloquean el paso. Solo cae con el tratamiento COMPLETO.");
            Tune(EliteSPyogenesImitador, SPyogenes.maxHealth * 4.5f, "Élite. Se DISFRAZA de corazón de vida (mimetismo molecular). Los falsos no brillan, laten a destiempo y a ratos se ven morados.");
            Tune(MiniCisticerco, 400f, "Minijefe. Larva de Taenia solium en el cerebro. Rompe su QUISTE; al morir inflama y provoca convulsiones. Antiparasitario, antiinflamatorio y anticonvulsivo hacen cosas distintas.");
            Tune(EliteTetanos, 110f, "Élite. Su TOXINA sube por las fibras nerviosas hacia el sistema nervioso central: cámbiate de fibra antes de que llegue o te pone rígido. La antitoxina la neutraliza.");
            Tune(EliteVaricelaZoster, 120f, "Élite. Duerme en un GANGLIO y al despertar sale en UN solo lado (dermatoma): la franja de ampollas nunca cruza la mitad.");
            Tune(EliteMeningococoPurpura, Meningococo.maxHealth * 4.5f, "Élite. Deja MANCHAS (púrpura) que se extienden; si tardas, llama refuerzos y colapso circulatorio. Es una urgencia: elimínalo rápido.");
            Tune(EliteHerpesMemoria, Herpes.maxHealth * 3.5f, "Élite. Ataca la MEMORIA: esconde el HUD, crea recuerdos falsos, invierte controles y repite ataques (eco). Todo avisa y se restaura; el antiviral lo corrige.");
            Tune(EliteAdenovirus, 110f, "Élite. Te pone el OJO ROJO: la vista se enrojece, ves reflejos y copias falsas. Las lágrimas artificiales limpian la vista un rato (no curan).");
            Tune(EliteLeishmania, 95f, "Élite. Se esconde DENTRO de tus macrófagos aliados y salta de uno a otro. Espera a que salga; no dañes a tus aliados.");
            Tune(EliteDengue, 100f, "Élite. Fugas vasculares, charcos de plasma y te recuperas menos. El ANTIINFLAMATORIO (aspirina, ibuprofeno) está CONTRAINDICADO. Suero oral: hidratación.");
            Tune(EliteCoxsackie, 120f, "Élite. Miocarditis: altera el LATIDO (prematuro, débil, taquicardia, fibrilación) y las plataformas del corazón. Ataca en el ritmo ESTABLE.");
            Tune(EliteEColiFimbrias, EColi.maxHealth * 4f, "Élite. Se pega con FIMBRIAS y la corriente no se la lleva. Rompe sus anclas y deja que la corriente la arrastre.");
        }

        // ================================================================ Perfiles

        private EnemyProfile ProfileAsset(string file, System.Action<EnemyProfile> init)
        {
            EnemyProfile p = SetupUtils.LoadOrCreate<EnemyProfile>($"{ProfileFolder}/{file}.asset", init);
            BodyProfiles[p.id] = p;
            return p;
        }

        private void CreateBodyProfiles()
        {
            BodyProfiles.Clear();

            // ---------------------------------------------------------------- RESPIRATORIO
            ProfileAsset("Perfil_R01_Mastocito", p =>
            {
                p.id = "R-01"; p.displayName = "Mastocito desbocado"; p.rank = EnemyRank.MiniBoss; p.system = BodySystem.Respiratorio; p.level = "Nariz";
                p.data = MiniMastocito;
                p.states = new[] { "Esperando", "Presentación", "Irritado", "Crisis", "Bloqueado", "Calmado" };
                p.attacks = new[]
                {
                    Atk("estornudo", "Estornudo explosivo", 9f, 5f, 0.9f, 3, "Se infla y estornuda: ola por el piso, empujón fuerte y tres gotitas."),
                    Atk("nube", "Nube de histamina", 4f, 6f, 0.8f, 2, "Nubes de comezón: daño poco a poco y te frenan."),
                    Atk("granulos", "Descarga de gránulos", 7f, 6f, 0.8f, 8, "Revienta gránulos en abanico y una onda que empuja."),
                    Atk("polen", "Oleada de polen", 0f, 7f, 0f, 6, "Llega polen de las orillas: si lo toca, se irrita más."),
                    Atk("contacto", "Contacto", 8f, 1f, 0f, 1, "Tocarlo lastima.")
                };
                p.medications = new List<MedicationEffect>
                {
                    Rx(Antihistaminico, MedicationResponse.DisableEffects, 6f, "Bloquea los receptores de histamina: sin descargas ni nubes por unos segundos y se calma más rápido.")
                };
                p.weaknesses = new[] { "Quitarle el polen (disparo o aspirarlo)", "Antihistamínico (bloquea sus efectos)", "Tiempo sin estímulos" };
                p.resistances = new[] { "No recibe daño convencional: cada golpe lo irrita más" };
                p.reward = new RewardSpec { heal = 35f, bombs = 2 };
                p.visual = new VisualSpec { color = new Color(0.95f, 0.55f, 0.75f), accent = new Color(0.55f, 0.2f, 0.55f), scale = 1f };
                p.tuning = Tuning(8f, 3.2f, 0.8f, 4.5f, 1.1f, 100f, 8, 6);
                p.intro = "¡MASTOCITO DESBOCADO! La alergia es TU célula exagerando ante el polen. No lo golpees: quítale el polen y usa ANTIHISTAMÍNICO hasta que se CALME.";
                p.lesson = "El mastocito se calmó. En la alergia, lo que más ayuda es evitar el alérgeno; los antihistamínicos alivian los síntomas.";
                p.defeatMessage = "NODO: ¡Calmado sin pelear contra tu propio cuerpo!";
            });
            ProfileAsset("Perfil_R02_SAureusCoagulasa", p =>
            {
                p.id = "R-02"; p.displayName = "S. aureus con coagulasa"; p.rank = EnemyRank.Elite; p.system = BodySystem.Respiratorio; p.level = "Nariz";
                p.data = EliteSAureusCoagulasa;
                p.states = new[] { "Normal", "Preparando embestida", "Embistiendo", "Recuperándose", "Refugio" };
                p.attacks = new[]
                {
                    Atk("embestida", "Embestida encapsulada", 11f, 4f, 0.7f, 1, "Embiste; con cubierta pega más."),
                    Atk("coagulo", "Coágulo rodante", 9f, 5f, 0.4f, 1, "Rueda un coágulo de fibrina (se rompe a disparos)."),
                    Atk("fragmentacion", "Fragmentación de fibrina", 6f, 0f, 0f, 6, "Al romperse la cubierta, salen fragmentos."),
                    Atk("refugio", "Refugio defensivo", 0f, 9f, 2.6f, 2, "Se rehace rápido y levanta muros de fibrina (windup = duración).")
                };
                p.medications = new List<MedicationEffect>
                {
                    Rx(Antibiotico, MedicationResponse.DamageOnly, 0f, "Daña a la bacteria (de verdad con la cubierta rota).")
                };
                p.weaknesses = new[] { "Bombas (rompen la cubierta)", "Antibiótico", "Interrumpir su refugio" };
                p.resistances = new[] { "Cubierta de fibrina: absorbe el daño y se regenera" };
                p.reward = new RewardSpec { heal = 20f, bombs = 1 };
                p.visual = new VisualSpec { color = new Color(0.98f, 0.82f, 0.4f), accent = new Color(0.96f, 0.9f, 0.72f), scale = 1.35f };
                p.tuning = Tuning(11f, 2.8f, 0.7f, 4f, 1f, 60f, 6, 0);
                p.intro = "¡S. AUREUS CON COAGULASA! Se envuelve en FIBRINA (escudo). Las BOMBAS la rompen y el ANTIBIÓTICO daña a la bacteria. No le des tiempo: la cubierta se rehace.";
                p.lesson = "Cerca de un tercio de las personas lleva S. aureus en la nariz sin enfermarse. Lavarse las manos evita que pase a heridas.";
            });
            ProfileAsset("Perfil_R03_Difteria", p =>
            {
                p.id = "R-03"; p.displayName = "Difteria"; p.rank = EnemyRank.MiniBoss; p.system = BodySystem.Respiratorio; p.level = "Tráquea";
                p.data = MiniDifteria;
                p.states = new[] { "Esperando", "Presentación", "Colonización", "Obstrucción", "Crisis", "Vencida" };
                p.attacks = new[]
                {
                    Atk("fragmentos", "Fragmentos de membrana", 8f, 3.5f, 0.7f, 3, "Lanza pedazos de membrana en arco."),
                    Atk("foco", "Nuevo foco", 0f, 6f, 0.9f, 1, "Arma una placa de membrana (piso, techo o pared)."),
                    Atk("toxina", "Toxina diftérica", 6f, 5f, 0.7f, 2, "Te frena y te traba una habilidad."),
                    Atk("nube", "Nube de toxina", 4f, 7f, 0.9f, 1, "Nube que frena (fase de crisis)."),
                    Atk("membrana", "Techo de membrana", 6f, 1f, 0f, 1, "Tocar el techo que baja lastima."),
                    Atk("contacto", "Contacto", 8f, 1f, 0f, 1, "Tocarla lastima.")
                };
                p.medications = new List<MedicationEffect>
                {
                    Rx(Antibiotico, MedicationResponse.DamageOnly, 0f, "Daña a la bacteria. La ANTITOXINA (intervención aparte) neutraliza la toxina que circula.")
                };
                p.weaknesses = new[] { "Romper los focos de membrana", "Antibiótico", "Antitoxina (neutraliza la toxina)" };
                p.resistances = new[] { "Con 3 focos o más recibe la mitad de daño" };
                p.reward = new RewardSpec { heal = 35f, bombs = 2 };
                p.visual = new VisualSpec { color = new Color(0.55f, 0.5f, 0.75f), accent = new Color(0.66f, 0.66f, 0.64f), scale = 1f };
                p.tuning = Tuning(8f, 2.8f, 0.8f, 4f, 0.9f, 22f, 3, 1);
                p.intro = "¡DIFTERIA! Su PSEUDOMEMBRANA gris va cerrando la tráquea. Rompe los FOCOS para recuperar espacio. ANTIBIÓTICO a la bacteria.";
                p.lesson = "La difteria casi desapareció gracias a la vacuna DPT (difteria, tos ferina y tétanos). Las vacunas protegen también a los que te rodean.";
                p.defeatMessage = "NODO: ¡Tráquea despejada!";
            });
            ProfileAsset("Perfil_R04_InfluenzaNeuraminidasa", p =>
            {
                p.id = "R-04"; p.displayName = "Influenza con neuraminidasa"; p.rank = EnemyRank.Elite; p.system = BodySystem.Respiratorio; p.level = "Tráquea";
                p.data = EliteInfluenzaNeuraminidasa;
                p.states = new[] { "Picada", "Zigzag", "Órbita", "Atacando", "Inhibida", "Mutada" };
                p.attacks = new[]
                {
                    Atk("gemacion", "Gemación viral", 0f, 5f, 0.8f, 2, "Infecta una célula de la pared; al rato suelta 'count' viriones."),
                    Atk("lluvia", "Lluvia de viriones", 6f, 6f, 0.9f, 9, "Caen viriones sobre donde estás."),
                    Atk("abanico", "Proyectiles en abanico", 7f, 4f, 0.6f, 5, "Abanico de espículas."),
                    Atk("mutacion", "Mutación superficial", 0f, 12f, 0.6f, 1, "Cambia de cara: tus defensas lo reconocen menos un rato.")
                };
                p.medications = new List<MedicationEffect>
                {
                    Rx(Antiviral, MedicationResponse.ReduceSpread, 8f, "Como el oseltamivir: inhibe la neuraminidasa y salen muchos menos virus nuevos. NO sella las células.")
                };
                p.weaknesses = new[] { "Antiviral (reduce la liberación)", "Romper las células infectadas" };
                p.resistances = new[] { "Mutado: recibe 70% del daño" };
                p.reward = new RewardSpec { heal = 20f, bombs = 1 };
                p.visual = new VisualSpec { color = new Color(0.6f, 0.68f, 1f), accent = new Color(0.95f, 0.85f, 0.4f), scale = 1.35f };
                p.tuning = Tuning(7f, 2.6f, 0.7f, 4f, 0.9f, 12f, 5, 5);
                p.intro = "¡INFLUENZA CON NEURAMINIDASA! Infecta células que sueltan virus nuevos. El ANTIVIRAL reduce la liberación; rompe las células infectadas.";
                p.lesson = "La vacuna de la influenza se pone cada año porque el virus cambia (deriva antigénica).";
            });
            ProfileAsset("Perfil_R05_VSR", p =>
            {
                p.id = "R-05"; p.displayName = "VSR"; p.rank = EnemyRank.MiniBoss; p.system = BodySystem.Respiratorio; p.level = "Pulmones";
                p.data = MiniVsr;
                p.states = new[] { "Esperando", "Presentación", "Individuos", "Fusión de 2", "Fusión múltiple", "Vencido" };
                p.attacks = new[]
                {
                    Atk("golpe", "Golpe de masa sincitial", 12f, 3f, 0.7f, 1, "Golpe enfrente (sincitios de 2 o más)."),
                    Atk("embestida", "Embestida", 11f, 3f, 0.7f, 1, "Se lanza (sincitios de 2 o más)."),
                    Atk("onda", "Onda de choque", 10f, 4f, 0.9f, 2, "Ondas por el piso a los dos lados (sincitio de 3 o más)."),
                    Atk("fragmentacion", "Fragmentación viral", 6f, 0f, 0f, 6, "Al separarse suelta viriones."),
                    Atk("escupitajo", "Escupitajo", 5f, 3.5f, 0f, 1, "Las células sueltas escupen."),
                    Atk("contacto", "Contacto", 6f, 1f, 0f, 1, "Tocarlas lastima (más si están fusionadas).")
                };
                p.medications = new List<MedicationEffect>
                {
                    Rx(Antiviral, MedicationResponse.ReduceSpread, 5f, "Representa FRENAR LA PROPAGACIÓN (la célula deja de buscar fusión). En la vida real el VSR casi siempre se trata con soporte.")
                };
                p.weaknesses = new[] { "Separarlas a golpes", "Bombas (las avientan)", "Antiviral (frena la fusión)" };
                p.resistances = new[] { "Fusionadas comparten la vida" };
                p.reward = new RewardSpec { heal = 35f, bombs = 2 };
                p.visual = new VisualSpec { color = new Color(0.55f, 0.75f, 0.95f), accent = new Color(0.7f, 0.45f, 1f), scale = 1f };
                p.tuning = Tuning(10f, 3f, 0.8f, 4f, 1f, 0f, 6, 4);
                p.intro = "¡VSR! Sus células infectadas se quieren FUSIONAR en un sincitio gigante. ¡Sepáralas a golpes!";
                p.lesson = "El VSR es la causa más común de bronquiolitis en bebés. Lavarse las manos y no exponerlos a quien está resfriado los protege; hay anticuerpos y vacunas para grupos de riesgo.";
                p.defeatMessage = "NODO: ¡Bronquiolos despejados!";
            });
            ProfileAsset("Perfil_R06_NeumococoEncapsulado", p =>
            {
                p.id = "R-06"; p.displayName = "Neumococo encapsulado"; p.rank = EnemyRank.Elite; p.system = BodySystem.Respiratorio; p.level = "Pulmones";
                p.data = EliteNeumococoEncapsulado;
                p.states = new[] { "Normal", "Preparando", "Embestida", "Deslizamiento", "Recuperándose" };
                p.attacks = new[]
                {
                    Atk("embestida", "Embestida", 10f, 4f, 0.7f, 1, "Embiste en línea."),
                    Atk("deslizamiento", "Deslizamiento", 9f, 5f, 0.6f, 1, "Se desliza pegado al piso (no lo puedes frenar)."),
                    Atk("fragmentos", "Proyección de fragmentos de cápsula", 6f, 7f, 0f, 6, "Suelta pedazos de cápsula.")
                };
                p.medications = new List<MedicationEffect>
                {
                    Rx(Antibiotico, MedicationResponse.DamageOnly, 0f, "Lo mata (mejor sin cápsula o por la abertura).")
                };
                p.weaknesses = new[] { "Bombas (destruyen la cápsula)", "Atacar por la abertura", "Antibiótico" };
                p.resistances = new[] { "Lado protegido: 10% del daño", "Guardia frontal o lateral (cambia)" };
                p.reward = new RewardSpec { heal = 20f, bombs = 1 };
                p.visual = new VisualSpec { color = new Color(0.5f, 0.9f, 0.8f), accent = new Color(0.85f, 0.95f, 1f), scale = 1.35f };
                p.tuning = Tuning(10f, 2.8f, 0.7f, 4f, 1f, 55f, 6, 0);
                p.intro = "¡NEUMOCOCO ENCAPSULADO! Su cápsula lo protege de un lado: busca la ABERTURA o rómpela con una BOMBA. ANTIBIÓTICO.";
                p.lesson = "La vacuna neumocócica enseña al cuerpo a reconocer la cápsula del neumococo. Protege sobre todo a niños pequeños y adultos mayores.";
            });
            ProfileAsset("Perfil_R07_TuberculosisGranuloma", p =>
            {
                p.id = "R-07"; p.displayName = "Tuberculosis del granuloma"; p.rank = EnemyRank.Elite; p.system = BodySystem.Respiratorio; p.level = "Pulmones";
                p.data = EliteTuberculosisGranuloma;
                p.states = new[] { "Latente", "Activa", "Refugiándose" };
                p.attacks = new[]
                {
                    Atk("nodulo", "Nódulo infeccioso", 9f, 5f, 0.9f, 1, "Un nódulo sale donde estás y bloquea el paso."),
                    Atk("expansion", "Expansión granulomatosa", 9f, 6f, 0.9f, 1, "Onda en anillo."),
                    Atk("descarga", "Descarga bacteriana", 6f, 4f, 0.9f, 5, "Bacilos en arco.")
                };
                p.medications = new List<MedicationEffect>
                {
                    Rx(Antibiotico, MedicationResponse.CompleteTreatment, 0f, "Cada golpe estando activa cuenta como DOSIS (separadas en el tiempo). Solo cae con el tratamiento completo.")
                };
                p.weaknesses = new[] { "Romper los nódulos (abre el granuloma)", "Tratamiento completo con antibiótico" };
                p.resistances = new[] { "Latente: invulnerable", "Sin tratamiento completo no baja de 30%" };
                p.reward = new RewardSpec { heal = 25f, bombs = 1 };
                p.visual = new VisualSpec { color = new Color(0.85f, 0.4f, 0.45f), accent = new Color(0.55f, 0.35f, 0.3f), scale = 1.35f };
                p.tuning = Tuning(9f, 2.8f, 0.8f, 4f, 1.1f, 0f, 5, 2);
                p.intro = "¡TUBERCULOSIS DEL GRANULOMA! Se encierra latente: rompe sus NÓDULOS. Solo cae con el TRATAMIENTO COMPLETO de antibiótico.";
                p.lesson = "La tuberculosis se cura, pero el tratamiento dura MESES y se toma completo aunque ya te sientas bien. Se contagia por el aire.";
            });
            ProfileAsset("Perfil_R08_SPyogenesImitador", p =>
            {
                p.id = "R-08"; p.displayName = "S. pyogenes imitador"; p.rank = EnemyRank.Elite; p.system = BodySystem.Respiratorio; p.level = "Amígdalas";
                p.data = EliteSPyogenesImitador;
                p.states = new[] { "Disfrazado", "Revelado" };
                p.attacks = new[]
                {
                    Atk("mordida", "Mordida al revelarse", 12f, 0f, 0f, 1, "Si lo tocas creyendo que es un corazón."),
                    Atk("fiebre", "Onda de fiebre", 8f, 5f, 0.7f, 1, "Onda en anillo."),
                    Atk("faringe", "Infección faríngea", 5f, 6f, 0.8f, 1, "Mancha en el piso que daña y frena."),
                    Atk("cadena", "Proyectiles bacterianos", 6f, 3.5f, 0.6f, 3, "Disparos en cadena."),
                    Atk("colonia", "Colonia", 6f, 8f, 0.6f, 1, "Corazón falso que revienta en fiebre."),
                    Atk("disfraz", "Disfraz", 0f, 12f, 0f, 1, "Se vuelve a disfrazar si estás lejos.")
                };
                p.medications = new List<MedicationEffect>
                {
                    Rx(Antibiotico, MedicationResponse.DamageOnly, 0f, "Lo mata. En la vida real: tratamiento COMPLETO para evitar la fiebre reumática.")
                };
                p.weaknesses = new[] { "Fijarse en las diferencias (no brilla, late a destiempo, parpadea morado)", "Antibiótico" };
                p.resistances = new string[0];
                p.reward = new RewardSpec { heal = 20f, bombs = 1 };
                p.visual = new VisualSpec { color = new Color(1f, 0.5f, 0.55f), accent = new Color(0.62f, 0.3f, 0.85f), scale = 1.35f };
                p.tuning = Tuning(8f, 2.6f, 0.7f, 4f, 0.9f, 0f, 3, 3);
                p.intro = "¡S. PYOGENES IMITADOR! Se disfraza de corazón de vida.";
                p.lesson = "La faringitis por estreptococo se trata con antibiótico COMPLETO (aunque ya te sientas bien): así se evita la FIEBRE REUMÁTICA, que puede dañar las válvulas del corazón.";
            });

            // ---------------------------------------------------------------- NERVIOSO
            ProfileAsset("Perfil_N01_Cisticerco", p =>
            {
                p.id = "N-01"; p.displayName = "Cisticerco"; p.rank = EnemyRank.MiniBoss; p.system = BodySystem.Nervioso; p.level = "Cerebro";
                p.data = MiniCisticerco;
                p.states = new[] { "Esperando", "Presentación", "Quiste", "Reacción inflamatoria", "Combinada", "Vencido" };
                p.attacks = new[]
                {
                    Atk("presion", "Presión intracraneal", 7f, 5f, 1f, 1, "El quiste se infla y empuja todo (onda)."),
                    Atk("descarga", "Descarga eléctrica", 10f, 5f, 0.9f, 3, "Rayos en columnas avisadas."),
                    Atk("convulsion", "Convulsión", 10f, 9f, 1f, 4, "Ráfaga de descargas rápidas."),
                    Atk("onda", "Onda inflamatoria", 9f, 4.5f, 0.9f, 2, "Ondas por el piso (más fuertes con más inflamación)."),
                    Atk("ganchos", "Ganchos del escólex", 11f, 4f, 0.8f, 1, "Se lanza con su corona de ganchos (fase 3)."),
                    Atk("contacto", "Contacto", 8f, 1f, 0f, 1, "Tocarlo lastima.")
                };
                p.medications = new List<MedicationEffect>
                {
                    Rx(Antiparasitario, MedicationResponse.DamageOnly, 0f, "Daña al parásito (y a la membrana del quiste)... pero al morir la larva SUBE la inflamación."),
                    Rx(Antiinflamatorio, MedicationResponse.ModifyState, 6f, "Baja la inflamación y debilita las ondas. No daña al parásito."),
                    Rx(Anticonvulsivo, MedicationResponse.BlockAbility, 7f, "Bloquea las convulsiones y descargas un rato. No daña al parásito.")
                };
                p.weaknesses = new[] { "Romper el quiste", "Antiparasitario + antiinflamatorio + anticonvulsivo (juntos)" };
                p.resistances = new[] { "Quiste: el escólex no recibe daño hasta romperlo" };
                p.reward = new RewardSpec { heal = 35f, bombs = 2 };
                p.visual = new VisualSpec { color = new Color(0.98f, 0.92f, 0.78f), accent = new Color(0.85f, 0.95f, 1f), scale = 1f };
                p.tuning = Tuning(9f, 2.8f, 0.8f, 4f, 1f, 90f, 4, 0);
                p.intro = "¡CISTICERCO! La larva de la tenia del cerdo en el cerebro. Rompe su QUISTE; luego vienen inflamación y convulsiones. Antiparasitario, antiinflamatorio y anticonvulsivo: cada uno hace algo distinto.";
                p.lesson = "La neurocisticercosis se contrae al tragar HUEVOS de Taenia solium (manos y verduras mal lavadas). Es de las causas más comunes de epilepsia adquirida en Latinoamérica.";
                p.defeatMessage = "NODO: ¡Cerebro a salvo!";
            });
            ProfileAsset("Perfil_N02_Tetanos", p =>
            {
                p.id = "N-02"; p.displayName = "Tétanos"; p.rank = EnemyRank.Elite; p.system = BodySystem.Nervioso; p.level = "Médula";
                p.data = EliteTetanos;
                p.states = new[] { "En la herida", "Atacando", "Saltando" };
                p.attacks = new[]
                {
                    Atk("bloqueo", "Bloqueo muscular", 8f, 3.5f, 0.6f, 1, "Pulso de toxina por tu fibra: si llega y sigues ahí, rigidez."),
                    Atk("espasmo", "Espasmo", 8f, 8f, 0.8f, 1, "Toxina por todas las fibras menos una (la verde)."),
                    Atk("contraccion", "Contracción involuntaria", 0f, 6f, 0.8f, 1, "Te jala de golpe hacia un lado."),
                    Atk("salto", "Salto entre fibras", 0f, 7f, 0.7f, 1, "Cambia de fibra."),
                    Atk("contacto", "Contacto", 8f, 1f, 0f, 1, "Tocarlo lastima.")
                };
                p.medications = new List<MedicationEffect>
                {
                    Rx(Antibiotico, MedicationResponse.DamageOnly, 0f, "Daña a la bacteria. La ANTITOXINA (intervención) neutraliza la toxina en camino.")
                };
                p.weaknesses = new[] { "Cambiar de fibra a tiempo", "Antitoxina", "Antibiótico" };
                p.resistances = new string[0];
                p.reward = new RewardSpec { heal = 20f, bombs = 1 };
                p.visual = new VisualSpec { color = new Color(0.75f, 0.6f, 0.45f), accent = new Color(1f, 0.55f, 0.12f), scale = 1.3f };
                p.tuning = Tuning(8f, 2.4f, 0.7f, 1.2f, 0.8f, 0f, 1, 0);
                p.intro = "¡TÉTANOS! Su toxina SUBE por las fibras hacia el sistema nervioso: cuando una fibra parpadee, CÁMBIATE.";
                p.lesson = "El tétanos entra por heridas (tierra, objetos oxidados). La vacuna (DPT de niño y refuerzos Td) lo previene.";
            });
            ProfileAsset("Perfil_N03_VaricelaZoster", p =>
            {
                p.id = "N-03"; p.displayName = "Varicela-zóster"; p.rank = EnemyRank.Elite; p.system = BodySystem.Nervioso; p.level = "Médula";
                p.data = EliteVaricelaZoster;
                p.states = new[] { "Latente", "Reactivación", "Brote" };
                p.attacks = new[]
                {
                    Atk("brote", "Brote de ampollas", 0f, 4f, 0.7f, 3, "Más vesículas en su lado."),
                    Atk("vesicula", "Explosión de vesículas", 6f, 0f, 0f, 3, "Las vesículas revientan solas o si las pisas."),
                    Atk("dolor", "Dolor neuropático", 9f, 4.5f, 0.8f, 3, "Descargas a lo largo de la franja."),
                    Atk("contacto", "Contacto", 8f, 1f, 0f, 1, "Tocarlo lastima.")
                };
                p.medications = new List<MedicationEffect>
                {
                    Rx(Antiviral, MedicationResponse.ReduceSpread, 0f, "Lo daña, acorta el brote y deja menos ampollas en el siguiente (funciona mejor si se empieza pronto).")
                };
                p.weaknesses = new[] { "Antiviral", "Quedarse del lado seguro" };
                p.resistances = new[] { "Latente en el ganglio: invulnerable" };
                p.reward = new RewardSpec { heal = 20f, bombs = 1 };
                p.visual = new VisualSpec { color = new Color(0.95f, 0.55f, 0.55f), accent = new Color(1f, 0.85f, 0.75f), scale = 1.35f };
                p.tuning = Tuning(8f, 2.6f, 0.7f, 4f, 0.9f, 0f, 3, 0);
                p.intro = "¡VARICELA-ZÓSTER! Duerme en un GANGLIO y despierta en UN solo lado: la franja de ampollas nunca cruza la mitad. Ponte del lado seguro.";
                p.lesson = "Después de la varicela el virus se queda dormido en un ganglio. La culebrilla sale en un solo lado del cuerpo. Hay vacunas contra la varicela y contra el zóster.";
            });
            ProfileAsset("Perfil_N04_MeningococoPurpura", p =>
            {
                p.id = "N-04"; p.displayName = "Meningococo de la púrpura"; p.rank = EnemyRank.Elite; p.system = BodySystem.Nervioso; p.level = "Cerebro";
                p.data = EliteMeningococoPurpura;
                p.states = new[] { "Embiste", "Atacando", "Urgencia" };
                p.attacks = new[]
                {
                    Atk("purpura", "Púrpura", 4f, 0f, 0f, 1, "Manchas que dejan sus embestidas y crecen."),
                    Atk("lluvia", "Lluvia bacteriana", 6f, 5f, 0.8f, 9, "Caen bacterias sobre ti."),
                    Atk("refuerzos", "Llamada de refuerzos", 0f, 14f, 0.8f, 2, "Si tarda mucho, llegan meningococos."),
                    Atk("expansion", "Expansión de lesiones", 0f, 8f, 0.7f, 1, "Las manchas crecen de golpe."),
                    Atk("colapso", "Colapso circulatorio", 3f, 12f, 1f, 1, "Zona que frena y daña (urgencia avanzada).")
                };
                p.medications = new List<MedicationEffect>
                {
                    Rx(Antibiotico, MedicationResponse.DamageOnly, 0f, "Lo mata. Es una urgencia: cuanto antes, mejor.")
                };
                p.weaknesses = new[] { "Antibiótico", "Eliminarlo rápido" };
                p.resistances = new string[0];
                p.reward = new RewardSpec { heal = 20f, bombs = 1 };
                p.visual = new VisualSpec { color = new Color(0.75f, 0.2f, 0.45f), accent = new Color(0.62f, 0.08f, 0.3f), scale = 1.35f };
                p.tuning = Tuning(10f, 2.6f, 0.7f, 4f, 0.9f, 0f, 9, 2);
                p.intro = "¡MENINGOCOCO DE LA PÚRPURA! Sus manchas se extienden y, si tardas, la urgencia empeora. ¡ANTIBIÓTICO, rápido!";
                p.lesson = "Manchas que no se borran al presionarlas pueden ser señal de alarma, pero la 'prueba del vaso' NO descarta la enfermedad: fiebre con manchas = urgencia médica. Hay vacunas.";
            });
            ProfileAsset("Perfil_N05_HerpesMemoria", p =>
            {
                p.id = "N-05"; p.displayName = "Herpes de la memoria"; p.rank = EnemyRank.Elite; p.system = BodySystem.Nervioso; p.level = "Hipocampo";
                p.data = EliteHerpesMemoria;
                p.states = new[] { "Flota", "Atacando", "Avisos ocultos" };
                p.attacks = new[]
                {
                    Atk("rafaga", "Ráfaga", 7f, 2.5f, 0.6f, 3, "Disparos (los recuerda para el eco)."),
                    Atk("hud", "Ocultar HUD", 0f, 12f, 1f, 1, "Esconde tu HUD unos segundos (con aviso)."),
                    Atk("falsos", "Falsos objetos de curación", 5f, 10f, 0.7f, 2, "Corazones falsos que no curan."),
                    Atk("invertir", "Inversión de controles", 0f, 11f, 1f, 1, "Izquierda y derecha al revés un momento (con aviso)."),
                    Atk("ocultos", "Indicadores ocultos", 0f, 14f, 0.7f, 1, "Sus avisos no se ven (pero suenan)."),
                    Atk("eco", "Eco neural", 5f, 8f, 0.8f, 1, "Repite disparos que ya hizo.")
                };
                p.medications = new List<MedicationEffect>
                {
                    Rx(Antiviral, MedicationResponse.Interrupt, 0f, "Lo daña y RESTAURA al momento el HUD, los controles y los avisos.")
                };
                p.weaknesses = new[] { "Antiviral" };
                p.resistances = new string[0];
                p.reward = new RewardSpec { heal = 20f, bombs = 1 };
                p.visual = new VisualSpec { color = new Color(0.72f, 0.5f, 1f), accent = new Color(0.9f, 0.8f, 1f), scale = 1.35f };
                p.tuning = Tuning(7f, 2.6f, 0.7f, 4f, 0.9f, 0f, 3, 2);
                p.intro = "¡HERPES DE LA MEMORIA! Ataca tu memoria: el HUD, los controles, los avisos. Todo vuelve solo; el ANTIVIRAL lo corrige al momento.";
                p.lesson = "La encefalitis por herpes es una urgencia (fiebre, confusión, cambios de conducta) y se trata con antiviral cuanto antes.";
            });
            ProfileAsset("Perfil_N06_AdenovirusOjoRojo", p =>
            {
                p.id = "N-06"; p.displayName = "Adenovirus del ojo rojo"; p.rank = EnemyRank.Elite; p.system = BodySystem.Nervioso; p.level = "Ojo";
                p.data = EliteAdenovirus;
                p.states = new[] { "Flota", "Atacando", "Vista limpia" };
                p.attacks = new[]
                {
                    Atk("irritacion", "Irritación ocular", 5f, 3f, 0.6f, 3, "Disparos que te enrojecen la vista."),
                    Atk("lagrimas", "Lluvia de lágrimas", 5f, 5f, 0.8f, 9, "Lágrimas que caen."),
                    Atk("reflejos", "Reflejos falsos", 0f, 11f, 0.7f, 2, "Siluetas falsas de Knight."),
                    Atk("copias", "Enemigos duplicados", 0f, 11f, 0.7f, 2, "Copias falsas que revientan con un disparo.")
                };
                p.medications = new List<MedicationEffect>
                {
                    Rx(Antiviral, MedicationResponse.DamageOnly, 0f, "Simplificación del juego: la conjuntivitis por adenovirus suele quitarse sola; no hay un antiviral de uso común para ella.")
                };
                p.weaknesses = new[] { "Atacar con la vista limpia (recibe 1.5×)", "Lágrimas artificiales (limpian la vista, no curan)" };
                p.resistances = new string[0];
                p.reward = new RewardSpec { heal = 20f, bombs = 1 };
                p.visual = new VisualSpec { color = new Color(0.95f, 0.4f, 0.45f), accent = new Color(0.6f, 0.85f, 1f), scale = 1.35f };
                p.tuning = Tuning(5f, 2.6f, 0.7f, 5f, 0.9f, 0f, 3, 2);
                p.intro = "¡ADENOVIRUS DEL OJO ROJO! Tu vista se enrojece y ves cosas falsas. Las LÁGRIMAS ARTIFICIALES la limpian un rato: ataca entonces.";
                p.lesson = "La conjuntivitis por adenovirus es muy contagiosa: lávate las manos y no compartas toallas. Las lágrimas artificiales alivian, pero no curan.";
            });

            // ---------------------------------------------------------------- CIRCULATORIO
            ProfileAsset("Perfil_C01_Leishmania", p =>
            {
                p.id = "C-01"; p.displayName = "Leishmania"; p.rank = EnemyRank.Elite; p.system = BodySystem.Circulatorio; p.level = "Bazo";
                p.data = EliteLeishmania;
                p.states = new[] { "Escondida", "Saliendo", "Expuesta", "Buscando huésped" };
                p.attacks = new[]
                {
                    Atk("descarga", "Descarga parasitaria", 6f, 2.8f, 0.6f, 5, "Disparos (también desde dentro del macrófago)."),
                    Atk("descarga_oculta", "Descarga desde el refugio", 6f, 3.2f, 0f, 1, "Cooldown = cada cuánto dispara escondida."),
                    Atk("embestida", "Embestida", 9f, 4f, 0.6f, 1, "Se lanza con su flagelo.")
                };
                p.medications = new List<MedicationEffect>
                {
                    Rx(Antiparasitario, MedicationResponse.DamageOnly, 0f, "La daña cuando está afuera.")
                };
                p.weaknesses = new[] { "Esperar a que salga", "Antiparasitario" };
                p.resistances = new[] { "Dentro de un macrófago: invulnerable" };
                p.reward = new RewardSpec { heal = 20f, bombs = 1 };
                p.visual = new VisualSpec { color = new Color(0.45f, 0.9f, 0.4f), accent = new Color(0.55f, 0.75f, 1f), scale = 1.3f };
                p.tuning = Tuning(7f, 2.6f, 0.6f, 4f, 0.9f, 0f, 5, 0);
                p.intro = "¡LEISHMANIA! Se esconde DENTRO de tus macrófagos. No les dispares: espera a que salga.";
                p.lesson = "La leishmaniasis la transmite el mosquito flebótomo. Se previene con mosquiteros y repelente.";
            });
            ProfileAsset("Perfil_C02_Dengue", p =>
            {
                p.id = "C-02"; p.displayName = "Dengue"; p.rank = EnemyRank.Elite; p.system = BodySystem.Circulatorio; p.level = "Arterias y venas";
                p.data = EliteDengue;
                p.states = new[] { "Normal", "Falsa recuperación", "Fase crítica" };
                p.attacks = new[]
                {
                    Atk("fuga", "Fuga vascular", 0f, 6f, 0.8f, 1, "Abre una fuga en la pared que gotea plasma."),
                    Atk("lluvia", "Lluvia hemorrágica", 5f, 5f, 0.8f, 9, "Gotas que caen."),
                    Atk("recuperacion", "Alteración de recuperación", 5f, 4f, 0.6f, 1, "Si te pega, te curas menos un rato."),
                    Atk("falsa", "Falsa recuperación", 0f, 18f, 0f, 1, "Parece mejorar... y viene la fase crítica."),
                    Atk("goteo", "Goteo", 4f, 2.2f, 0f, 1, "Gotas de las fugas."),
                    Atk("charco", "Charco de plasma", 3f, 0f, 0f, 1, "Daño por segundo del charco.")
                };
                p.medications = new List<MedicationEffect>
                {
                    Rx(Antiinflamatorio, MedicationResponse.Contraindicated, 0f,
                        "La aspirina y el ibuprofeno (antiinflamatorios) están CONTRAINDICADOS en el dengue: aumentan el riesgo de sangrado. Para la fiebre, el médico indica qué tomar.")
                };
                p.weaknesses = new[] { "Cualquier cápsula menos el antiinflamatorio (daño parcial)", "Suero oral (hidratación)" };
                p.resistances = new[] { "Antiinflamatorio: contraindicado (lo empeora)" };
                p.reward = new RewardSpec { heal = 25f, bombs = 1 };
                p.visual = new VisualSpec { color = new Color(0.9f, 0.3f, 0.35f), accent = new Color(0.95f, 0.85f, 0.55f), scale = 1.35f };
                p.tuning = Tuning(5f, 2.6f, 0.7f, 5f, 0.9f, 0f, 9, 0);
                p.intro = "¡DENGUE! Te recuperas menos y los vasos gotean. NO uses ANTIINFLAMATORIO (aspirina/ibuprofeno): lo empeora. Busca el SUERO ORAL.";
                p.lesson = "No hay antiviral específico para el dengue: se trata con hidratación y vigilancia médica. Tira el agua estancada donde nace el mosquito Aedes.";
            });
            ProfileAsset("Perfil_C03_Coxsackie", p =>
            {
                p.id = "C-03"; p.displayName = "Coxsackie"; p.rank = EnemyRank.Elite; p.system = BodySystem.Circulatorio; p.level = "Corazón";
                p.data = EliteCoxsackie;
                p.states = new[] { "Normal", "Estable", "Prematuro", "Débil", "Taquicardia", "Fibrilación" };
                p.attacks = new[]
                {
                    Atk("estable", "Ritmo estable", 0f, 3.5f, 0f, 1, "Cooldown = duración del ritmo estable (ventana para atacar)."),
                    Atk("arritmia", "Arritmia", 0f, 4f, 1.2f, 1, "Cooldown = duración; windup = aviso antes de cada arritmia."),
                    Atk("virion", "Virión al latido", 5f, 0f, 0f, 1, "Dispara en cada latido durante la arritmia."),
                    Atk("contacto", "Contacto", 7f, 1f, 0f, 1, "Tocarlo lastima.")
                };
                p.medications = new List<MedicationEffect>
                {
                    Rx(Antiviral, MedicationResponse.DamageOnly, 0f, "Simplificación del juego: para el Coxsackie el tratamiento suele ser de soporte.")
                };
                p.weaknesses = new[] { "Atacar en el ritmo estable (1.5×)" };
                p.resistances = new[] { "Durante la arritmia: 50% del daño" };
                p.reward = new RewardSpec { heal = 20f, bombs = 1 };
                p.visual = new VisualSpec { color = new Color(0.95f, 0.55f, 0.45f), accent = new Color(0.4f, 1f, 0.5f), scale = 1.35f };
                p.tuning = Tuning(7f, 2.6f, 1.2f, 4f, 0.9f, 0f, 1, 0);
                p.intro = "¡COXSACKIE! Inflama el corazón y altera el LATIDO (y las plataformas). Ataca cuando el ritmo esté ESTABLE.";
                p.lesson = "La miocarditis viral suele mejorar con reposo y vigilancia médica.";
            });
            ProfileAsset("Perfil_C04_EColiFimbrias", p =>
            {
                p.id = "C-04"; p.displayName = "E. coli de las fimbrias"; p.rank = EnemyRank.Elite; p.system = BodySystem.Circulatorio; p.level = "Riñón";
                p.data = EliteEColiFimbrias;
                p.states = new[] { "Anclada", "Suelta", "Atacando" };
                p.attacks = new[]
                {
                    Atk("arrastre", "Arrastre por fimbrias", 5f, 5f, 0.8f, 1, "Gancho que te jala hacia ella (dispárale al gancho)."),
                    Atk("colonizacion", "Colonización", 2f, 5f, 0.7f, 1, "Biopelícula en el piso que frena."),
                    Atk("adhesion", "Adhesión múltiple", 0f, 9f, 0.8f, 3, "Se pega con más fimbrias."),
                    Atk("expansion", "Expansión de biopelícula", 0f, 8f, 0.7f, 1, "La biopelícula crece (y suelta una E. coli)."),
                    Atk("impacto", "Choque contra la pared", 8f, 0f, 0f, 1, "Daño que recibe si la corriente la estrella.")
                };
                p.medications = new List<MedicationEffect>
                {
                    Rx(Antibiotico, MedicationResponse.DamageOnly, 0f, "La mata (más si está suelta).")
                };
                p.weaknesses = new[] { "Romper las anclas de sus fimbrias", "Corrientes (la arrastran suelta)", "Antibiótico" };
                p.resistances = new[] { "Anclada: 60% del daño y la corriente no la mueve" };
                p.reward = new RewardSpec { heal = 20f, bombs = 1 };
                p.visual = new VisualSpec { color = new Color(0.98f, 0.85f, 0.45f), accent = new Color(0.55f, 0.75f, 0.35f), scale = 1.35f };
                p.tuning = Tuning(6f, 2.6f, 0.7f, 4f, 0.9f, 0f, 1, 2);
                p.intro = "¡E. COLI DE LAS FIMBRIAS! Se pega a la pared y la corriente no se la lleva. Rompe sus ANCLAS.";
                p.lesson = "Tomar agua ayuda a la salud urinaria, pero NO cura una infección bacteriana: si arde al orinar o hay fiebre, al médico.";
            });
        }

        // ================================================================ Bestiario

        /// <summary>Agrega las fichas nuevas y suma los élites a la ficha de su patógeno común.</summary>
        private void AddBodyBestiary(List<BestiaryEntry> list)
        {
            const string R = "Respiratorio", N = "Nervioso", C = "Circulatorio";
            void Append(EnemyData common, EnemyData elite)
            {
                if (common == null || elite == null) return;
                foreach (BestiaryEntry e in list)
                {
                    if (e.enemies == null || System.Array.IndexOf(e.enemies, common) < 0 || System.Array.IndexOf(e.enemies, elite) >= 0) continue;
                    var l = new List<EnemyData>(e.enemies) { elite };
                    e.enemies = l.ToArray();
                    return;
                }
            }
            Append(SAureus, EliteSAureusCoagulasa);
            Append(Influenza, EliteInfluenzaNeuraminidasa);
            Append(Neumococo, EliteNeumococoEncapsulado);
            Append(Tuberculosis, EliteTuberculosisGranuloma);
            Append(SPyogenes, EliteSPyogenesImitador);
            Append(Meningococo, EliteMeningococoPurpura);
            Append(Herpes, EliteHerpesMemoria);
            Append(EColi, EliteEColiFimbrias);

            list.Add(Ficha(R, "Nariz (minijefe)", "Mastocito", "Mastocito (célula del sistema inmune)", "Minijefe · célula propia", "",
                "ALERGIA: el sistema inmune reacciona de más ante algo inofensivo (polen, polvo, pelo de animales).",
                "Los mastocitos guardan HISTAMINA en sus gránulos. Ante el alérgeno la sueltan: estornudos, comezón, ojos llorosos y nariz tapada. No es una infección: es tu propio cuerpo exagerando.",
                "Evitar el alérgeno es lo que más ayuda. Los antihistamínicos alivian los síntomas; el médico indica cuál y cuánto.",
                "Ventilar la casa, lavar la ropa de cama y revisar el conteo de polen en temporada.",
                MiniMastocito));
            list.Add(Ficha(R, "Tráquea (minijefe)", "Difteria", "Corynebacterium diphtheriae", "Minijefe · bacteria", "",
                "DIFTERIA: infección de garganta y vías respiratorias que forma una membrana gris que puede tapar el paso del aire.",
                "Su TOXINA viaja por la sangre y puede dañar el corazón y los nervios. Al microscopio, las bacterias se acomodan como 'letras chinas'.",
                "Es una urgencia: se usa antitoxina (neutraliza la toxina que circula) y antibiótico (mata a la bacteria), en el hospital.",
                "Vacuna DPT (difteria, tos ferina y tétanos) y sus refuerzos.",
                MiniDifteria));
            list.Add(Ficha(R, "Pulmones (minijefe)", "VSR", "Virus sincitial respiratorio", "Minijefe · virus", "",
                "BRONQUIOLITIS y neumonía, sobre todo en bebés y adultos mayores. En niños grandes y adultos suele parecer un resfriado.",
                "Se llama 'sincitial' porque fusiona células en SINCITIOS (células gigantes con muchos núcleos). Es la causa más común de bronquiolitis en bebés.",
                "Casi siempre se trata con soporte: líquidos, quitar el moco de la nariz y, si hace falta, oxígeno en el hospital. No hay un antiviral para todos los casos.",
                "Lavarse las manos, no exponer a los bebés a quien está resfriado; hay anticuerpos preventivos y vacunas para grupos de riesgo.",
                MiniVsr));
            list.Add(Ficha(N, "Cerebro (minijefe)", "Cisticerco", "Taenia solium (larva)", "Minijefe · parásito (larva)", "",
                "NEUROCISTICERCOSIS: quistes de la larva de la tenia del cerdo en el cerebro. Puede dar convulsiones y dolor de cabeza.",
                "Se adquiere al tragar HUEVOS de la tenia (manos o alimentos contaminados), no por comer el quiste. Es de las causas más comunes de epilepsia adquirida en Latinoamérica.",
                "Lo decide el médico: según el caso se usan antiparasitario, antiinflamatorio (porque al morir la larva el cerebro se inflama) y anticonvulsivo.",
                "Lavarse las manos, lavar bien frutas y verduras y cocinar bien la carne de cerdo.",
                MiniCisticerco));
            list.Add(Ficha(N, "Médula (élite)", "Tétanos", "Clostridium tetani", "Bacteria", "",
                "TÉTANOS: rigidez y espasmos musculares muy dolorosos (puede trabar la mandíbula).",
                "La bacteria vive en la tierra y entra por heridas. Su toxina (tetanospasmina) viaja por los nervios hacia la médula y el cerebro.",
                "Es una urgencia: limpiar la herida, inmunoglobulina antitetánica (neutraliza la toxina), antibiótico y cuidados en el hospital.",
                "Vacuna (DPT en la infancia y refuerzos Td de adulto). Lavar bien las heridas.",
                EliteTetanos));
            list.Add(Ficha(N, "Médula (élite)", "Varicela-zóster", "Virus varicela-zóster", "Virus", "",
                "VARICELA (ampollas por todo el cuerpo) y, años después, HERPES ZÓSTER o culebrilla (ampollas dolorosas en una franja de un solo lado).",
                "Después de la varicela el virus se queda DORMIDO en un ganglio nervioso. Si se reactiva, sale por un nervio: por eso la culebrilla aparece en un DERMATOMA y no cruza la línea media.",
                "El médico puede indicar antivirales (mejor si se empiezan pronto) y medicina para el dolor.",
                "Vacuna contra la varicela y vacuna contra el zóster para adultos mayores.",
                EliteVaricelaZoster));
            list.Add(Ficha(N, "Ojo (élite)", "Adenovirus", "Adenovirus", "Virus", "",
                "CONJUNTIVITIS: ojo rojo, lloroso, con lagañas y sensación de arena.",
                "Es muy contagioso por las manos, toallas y almohadas. Casi siempre se quita solo en una o dos semanas.",
                "Compresas frías y lágrimas artificiales alivian (no curan). Si duele mucho, hay pus abundante o ves mal, al médico.",
                "Lavarse las manos, no tallarse los ojos y no compartir toallas ni maquillaje.",
                EliteAdenovirus));
            list.Add(Ficha(C, "Bazo (élite)", "Leishmania", "Leishmania spp.", "Parásito", "",
                "LEISHMANIASIS: puede dar úlceras en la piel o afectar órganos como el bazo y el hígado (forma visceral).",
                "La transmite la picadura del mosquito flebótomo. Vive DENTRO de los macrófagos, las células que deberían comérsela.",
                "La diagnostica y trata el médico con medicamentos antiparasitarios específicos.",
                "Mosquiteros, repelente y ropa que cubra, sobre todo al atardecer en zonas donde hay flebótomos.",
                EliteLeishmania));
            list.Add(Ficha(C, "Arterias y venas (élite)", "Dengue", "Virus del dengue", "Virus", "",
                "DENGUE: fiebre alta, dolor de cuerpo y detrás de los ojos. En los casos graves hay fuga de plasma y sangrado.",
                "Lo transmite el mosquito Aedes aegypti. Cuando baja la fiebre puede venir la fase crítica: dolor de panza fuerte, vómito o sangrado son señales de alarma.",
                "No hay antiviral específico: hidratación y vigilancia médica. NO se deben tomar aspirina ni ibuprofeno (aumentan el riesgo de sangrado); el médico indica qué tomar para la fiebre.",
                "Tirar el agua estancada (llantas, cubetas, floreros), usar repelente y mosquiteros.",
                EliteDengue));
            list.Add(Ficha(C, "Corazón (élite)", "Coxsackie", "Virus Coxsackie (enterovirus)", "Virus", "",
                "Puede causar MIOCARDITIS (inflamación del músculo del corazón), además de enfermedades como la de mano-pie-boca.",
                "Con miocarditis el corazón puede latir de forma irregular (arritmias) y con menos fuerza.",
                "El tratamiento suele ser de soporte: reposo y vigilancia médica; el médico decide si hace falta algo más.",
                "Lavarse las manos (se contagia por la boca y por gotitas).",
                EliteCoxsackie));
        }
    }
}
