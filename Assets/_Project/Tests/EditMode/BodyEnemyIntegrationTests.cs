using System.Collections;
using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace HealingKnight.Tests
{
    /// <summary>
    /// Pruebas de INTEGRACIÓN de los élites y minijefes nuevos: arman el enemigo de verdad (sus componentes en modo
    /// juego) y revisan lo pedido: calmar al mastocito sin quitarle vida, membrana que crece y se rompe, fusión y
    /// fragmentación del VSR, fases del cisticerco, toxina por las fibras, HUD que se restaura, macrófago aliado sin
    /// daño, contraindicados del dengue, ritmo que vuelve a la normalidad, fimbrias que se rompen y nada huérfano.
    /// No hay jugador en la escena: el avance se simula llamando a su lógica cuadro por cuadro.
    /// </summary>
    public class BodyEnemyIntegrationTests
    {
        private readonly List<Object> created = new List<Object>();

        private static bool Reload() =>
            !EditorSettings.enterPlayModeOptionsEnabled || (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) == 0;

        private T Keep<T>(T o) where T : Object { created.Add(o); return o; }

        private void CleanUp()
        {
            foreach (Object o in created) if (o != null) Object.Destroy(o);
            created.Clear();
            PlayerAfflictions.ClearAll();
        }

        private MedicationData Med(string name)
        {
            MedicationData m = Keep(ScriptableObject.CreateInstance<MedicationData>());
            m.displayName = name;
            return m;
        }

        private EnemyData Data(float hp, ThreatType threat)
        {
            EnemyData d = Keep(ScriptableObject.CreateInstance<EnemyData>());
            d.maxHealth = hp;
            d.threat = threat;
            return d;
        }

        private EffectivenessTable Table(ThreatType threat, MedicationData effective)
        {
            EffectivenessTable t = Keep(ScriptableObject.CreateInstance<EffectivenessTable>());
            if (effective != null) t.Set(threat, effective, Effectiveness.Effective);
            return t;
        }

        private EnemyProfile Profile(params MedicationEffect[] responses)
        {
            EnemyProfile p = Keep(ScriptableObject.CreateInstance<EnemyProfile>());
            p.medications = new List<MedicationEffect>(responses);
            return p;
        }

        private static MedicationEffect Rx(MedicationData m, MedicationResponse r, float duration = 5f, string note = "") =>
            new MedicationEffect { medication = m, response = r, duration = duration, note = note };

        private static DamageInfo Hit(float amount, MedicationData med, Vector2 from = default)
        {
            DamageInfo info = DamageInfo.Create(amount, DamageKind.Projectile, Team.Player, from);
            info.medication = med;
            return info;
        }

        private T MakeBoss<T>(EnemyData data, EffectivenessTable table, EnemyProfile profile, float from, float to) where T : ProfiledMiniBoss
        {
            var go = Keep(new GameObject(typeof(T).Name));
            go.SetActive(false);
            go.transform.position = new Vector3((from + to) * 0.5f, 0f, 0f);
            var health = go.AddComponent<EnemyHealth>();
            health.Configure(data, table);
            go.AddComponent<Hurtbox>();
            T boss = go.AddComponent<T>();
            boss.SetProfile(profile);
            boss.Configure(from, to, 0f);
            boss.SkipRewardForTests = true;
            go.SetActive(true);
            health.Configure(data, table);
            return boss;
        }

        private T MakeElite<T>(EnemyData data, EffectivenessTable table, EnemyProfile profile, float x, float from, float to) where T : EliteAbility
        {
            var go = Keep(new GameObject(typeof(T).Name));
            go.SetActive(false);
            go.transform.position = new Vector3(x, 0f, 0f);
            var health = go.AddComponent<EnemyHealth>();
            go.AddComponent<Hurtbox>().SetBox(new Vector2(0f, 0.7f), new Vector2(1.2f, 1.4f));
            EliteEnemy elite = go.AddComponent<EliteEnemy>();
            elite.Place(0f, from, to);
            elite.SkipRewardForTests();
            T ability = go.AddComponent<T>();
            ability.SetProfile(profile);
            go.SetActive(true);
            health.Configure(data, table);
            return ability;
        }

        // ---------------------------------------------------------------- R-01

        [UnityTest]
        public IEnumerator Mastocito_SeCalmaSinMorirPorDanio()
        {
            yield return new EnterPlayMode(Reload());
            MedicationData antihistamine = Med("Antihistamínico"), antibiotic = Med("Antibiótico");
            MastocitoBoss boss = MakeBoss<MastocitoBoss>(Data(300f, ThreatType.Alergeno), Table(ThreatType.Alergeno, antihistamine),
                Profile(Rx(antihistamine, MedicationResponse.DisableEffects, 6f)), 0f, 30f);
            EnemyHealth health = boss.GetComponent<EnemyHealth>();
            try
            {
                boss.BeginFightNow();
                float before = boss.Meter.Value;
                for (int i = 0; i < 5; i++)
                    Assert.AreEqual(HitOutcome.Resisted, health.ApplyDamage(Hit(25f, antibiotic)).outcome, "El daño convencional no le quita vida");
                Assert.AreEqual(1f, health.Health01, 1e-4f);
                Assert.Greater(boss.Meter.Value, before, "Golpearlo lo irrita");
                health.ApplyDamage(Hit(10f, antihistamine));
                Assert.IsTrue(boss.Meter.Blocked, "El antihistamínico bloquea sus efectos");
                // Knight "aspira" todo el polen que llega; sin estímulos se calma.
                for (int i = 0; i < 1200 && !boss.WasCalmed; i++)
                {
                    foreach (PollenGrain g in Object.FindObjectsByType<PollenGrain>()) g.ApplyDamage(Hit(1f, null));
                    boss.SimulateFight(0.05f);
                }
                Assert.IsTrue(boss.WasCalmed, "Debe terminar CALMADO");
                Assert.AreEqual(1f, boss.HealthAtCalm, 1e-4f, "Se calmó con la vida completa: no murió por daño");
            }
            finally { CleanUp(); }
            yield return new ExitPlayMode();
        }

        // ---------------------------------------------------------------- R-03

        [UnityTest]
        public IEnumerator Difteria_LaMembranaCreceYSeRompe()
        {
            yield return new EnterPlayMode(Reload());
            MedicationData antibiotic = Med("Antibiótico");
            DifteriaBoss boss = MakeBoss<DifteriaBoss>(Data(420f, ThreatType.Bacteria), Table(ThreatType.Bacteria, antibiotic),
                Profile(Rx(antibiotic, MedicationResponse.DamageOnly)), 0f, 30f);
            try
            {
                boss.BeginFightNow();
                Assert.GreaterOrEqual(boss.FociAlive, 2, "Empieza con focos de membrana");
                for (int i = 0; i < 200; i++) boss.SimulateFight(0.1f);
                float grown = boss.Growth.Coverage;
                Assert.Greater(grown, 0.05f, "La membrana crece con sus focos");
                float closedBefore = boss.LeftClose;
                foreach (DestructibleStructure s in DestructibleStructure.Active.ToArray())
                    if (ReferenceEquals(s.Owner, boss)) s.ApplyDamage(Hit(999f, null));
                Assert.AreEqual(0, boss.FociAlive, "Los focos se rompen a balazos");
                for (int i = 0; i < 10; i++) boss.SimulateFight(0.1f);
                Assert.Less(boss.Growth.Coverage, grown, "Sin focos la membrana retrocede");
                Assert.Less(boss.LeftClose, closedBefore, "El escenario recupera espacio");
            }
            finally { CleanUp(); }
            yield return new ExitPlayMode();
        }

        // ---------------------------------------------------------------- R-05

        [UnityTest]
        public IEnumerator Vsr_SeFusionaYSeFragmenta()
        {
            yield return new EnterPlayMode(Reload());
            VsrBoss boss = MakeBoss<VsrBoss>(Data(360f, ThreatType.Virus), Table(ThreatType.Virus, null), Profile(), 0f, 32f);
            try
            {
                boss.BeginFightNow();
                for (int i = 0; i < 400 && boss.FusionsCount == 0; i++) boss.SimulateFight(0.05f);
                Assert.Greater(boss.FusionsCount, 0, "Las células cercanas se fusionan");
                Assert.GreaterOrEqual(boss.LargestGroup, 2);
                SyncytialUnit target = null;
                foreach (SyncytialUnit u in boss.GetComponentsInChildren<SyncytialUnit>())
                    if (u.IsAlive && boss.Pool.GroupOf(u.UnitId).Size >= 2) { target = u; break; }
                Assert.IsNotNull(target);
                float hp = boss.Pool.GroupOf(target.UnitId).HpAtFusion;
                target.ApplyDamage(Hit(hp * 0.5f, null));
                Assert.Greater(boss.SplitsCount, 0, "Con suficiente daño el sincitio se fragmenta");
            }
            finally { CleanUp(); }
            yield return new ExitPlayMode();
        }

        // ---------------------------------------------------------------- N-01

        [UnityTest]
        public IEnumerator Cisticerco_PasaPorSusTresFases()
        {
            yield return new EnterPlayMode(Reload());
            MedicationData antiparasitic = Med("Antiparasitario"), antiInflammatory = Med("Antiinflamatorio"), anticonvulsant = Med("Anticonvulsivo");
            EnemyData data = Data(400f, ThreatType.Parasito);
            data.weaknesses.Add(new EnemyWeakness { medication = antiInflammatory, result = Effectiveness.Ineffective });
            data.weaknesses.Add(new EnemyWeakness { medication = anticonvulsant, result = Effectiveness.Ineffective });
            CisticercoBoss boss = MakeBoss<CisticercoBoss>(data, Table(ThreatType.Parasito, antiparasitic),
                Profile(Rx(antiparasitic, MedicationResponse.DamageOnly), Rx(antiInflammatory, MedicationResponse.ModifyState, 6f),
                    Rx(anticonvulsant, MedicationResponse.BlockAbility, 7f)), 0f, 30f);
            EnemyHealth health = boss.GetComponent<EnemyHealth>();
            try
            {
                boss.BeginFightNow();
                Assert.AreEqual(1, boss.ComputedPhase, "Fase 1: quiste");
                health.ApplyDamage(Hit(30f, antiparasitic));
                Assert.AreEqual(1f, health.Health01, 1e-4f, "Con el quiste entero no le llega el daño");
                Assert.Less(boss.Membrane.Normalized, 1f, "...se lo lleva la membrana");
                boss.Membrane.Shatter();
                Assert.AreEqual(2, boss.ComputedPhase, "Fase 2: reacción inflamatoria");
                health.ApplyDamage(Hit(30f, antiparasitic));
                Assert.Less(health.Health01, 1f);
                Assert.Greater(boss.Rules.Inflammation, 0f, "Matar a la larva inflama");
                health.ApplyDamage(Hit(10f, anticonvulsant));
                Assert.IsFalse(boss.Rules.SeizuresAllowed, "El anticonvulsivo bloquea las convulsiones");
                float inflamed = boss.Rules.Inflammation;
                health.ApplyDamage(Hit(10f, antiInflammatory));
                Assert.Less(boss.Rules.Inflammation, inflamed, "El antiinflamatorio baja la inflamación");
                health.SetHealth01(0.3f);
                Assert.AreEqual(3, boss.ComputedPhase, "Fase 3: combinada");
            }
            finally { CleanUp(); }
            yield return new ExitPlayMode();
        }

        // ---------------------------------------------------------------- N-02

        [UnityTest]
        public IEnumerator Tetanos_LaToxinaRecorreLasFibras()
        {
            yield return new EnterPlayMode(Reload());
            MedicationData antibiotic = Med("Antibiótico");
            TetanusAbility ability = MakeElite<TetanusAbility>(Data(110f, ThreatType.Bacteria), Table(ThreatType.Bacteria, antibiotic),
                Profile(Rx(antibiotic, MedicationResponse.DamageOnly)), 3f, 0f, 30f);
            yield return null;   // Start: se arman las fibras
            try
            {
                Gameplay.Enemies.Rules.ToxinTrack.Pulse p = ability.LaunchPulse(1);
                Assert.IsNotNull(p);
                float arrival = ability.Track.TimeToArrival(p);
                float progress = 0f;
                for (float t = 0f; t < arrival * 0.5f; t += 0.05f) ability.Tick(0.05f);
                progress = p.Progress;
                Assert.That(progress, Is.InRange(0.3f, 0.7f), "A media carrera va a la mitad de la fibra");
                for (float t = 0f; t < arrival; t += 0.05f) ability.Tick(0.05f);
                Assert.AreEqual(0, ability.Track.Pulses.Count, "El pulso llegó al SNC");
                Assert.AreEqual(1, ability.PulsesDodged, "Sin nadie en esa fibra, no hay espasmo");
            }
            finally { CleanUp(); }
            yield return new ExitPlayMode();
        }

        // ---------------------------------------------------------------- N-05

        [UnityTest]
        public IEnumerator Herpes_LasAlteracionesDelHudSeRestauran()
        {
            yield return new EnterPlayMode(Reload());
            MedicationData antiviral = Med("Antiviral");
            MemoryHerpesAbility ability = MakeElite<MemoryHerpesAbility>(Data(105f, ThreatType.Virus), Table(ThreatType.Virus, antiviral),
                Profile(Rx(antiviral, MedicationResponse.Interrupt)), 3f, 0f, 20f);
            yield return null;
            EnemyHealth health = ability.GetComponent<EnemyHealth>();
            try
            {
                PlayerAfflictions.Apply(Affliction.HudHidden, 30f, ability);
                PlayerAfflictions.Apply(Affliction.ControlsInverted, 30f, ability);
                Assert.IsTrue(PlayerAfflictions.HudHidden && PlayerAfflictions.ControlsInverted);
                health.ApplyDamage(Hit(5f, antiviral));
                Assert.IsFalse(PlayerAfflictions.HudHidden, "El antiviral restaura el HUD");
                Assert.IsFalse(PlayerAfflictions.ControlsInverted, "...y los controles");
                PlayerAfflictions.Apply(Affliction.HudHidden, 0.3f, ability);
                float until = Time.time + 0.6f;
                while (Time.time < until) yield return null;
                Assert.IsFalse(PlayerAfflictions.HudHidden, "Se quita solo al terminar su tiempo");
                PlayerAfflictions.Apply(Affliction.ControlsInverted, 30f, ability);
                health.Kill();
                Assert.IsFalse(PlayerAfflictions.ControlsInverted, "Al morir el herpes se restaura todo");
            }
            finally { CleanUp(); }
            yield return new ExitPlayMode();
        }

        // ---------------------------------------------------------------- C-01

        [UnityTest]
        public IEnumerator Leishmania_NoDaniaAlMacrofagoAliado()
        {
            yield return new EnterPlayMode(Reload());
            MedicationData antiparasitic = Med("Antiparasitario");
            LeishmaniaAbility ability = MakeElite<LeishmaniaAbility>(Data(95f, ThreatType.Parasito), Table(ThreatType.Parasito, antiparasitic),
                Profile(Rx(antiparasitic, MedicationResponse.DamageOnly)), 12f, 0f, 24f);
            yield return null;
            try
            {
                var hosts = new List<AllyMacrophage>(ability.Macrophages);
                Assert.GreaterOrEqual(hosts.Count, 2, "Hay macrófagos aliados");
                bool exposed = false, hidden = false;
                for (int i = 0; i < 700; i++)
                {
                    ability.Tick(0.05f);
                    exposed |= ability.CurrentMode == LeishmaniaAbility.Mode.Exposed;
                    hidden |= ability.CurrentMode == LeishmaniaAbility.Mode.Hidden;
                }
                Assert.IsTrue(exposed && hidden, "Se escondió y salió al menos una vez");
                foreach (AllyMacrophage m in hosts)
                {
                    Assert.IsNotNull(m, "Ningún macrófago murió");
                    Assert.AreEqual(1f, m.Health01, 1e-4f, "La Leishmania no le quita vida a su huésped");
                }
            }
            finally
            {
                foreach (AllyMacrophage m in AllyMacrophage.All.ToArray()) if (m != null) Object.Destroy(m.gameObject);
                CleanUp();
            }
            yield return new ExitPlayMode();
        }

        // ---------------------------------------------------------------- C-02

        [UnityTest]
        public IEnumerator Dengue_ReconoceLosMedicamentosContraindicados()
        {
            yield return new EnterPlayMode(Reload());
            MedicationData antiInflammatory = Med("Antiinflamatorio"), antiviral = Med("Antiviral");
            EnemyData data = Data(100f, ThreatType.Virus);
            data.weaknesses.Add(new EnemyWeakness { medication = antiInflammatory, result = Effectiveness.Ineffective });
            EnemyProfile profile = Profile(Rx(antiInflammatory, MedicationResponse.Contraindicated, 0f, "Aspirina e ibuprofeno aumentan el riesgo de sangrado."));
            Assert.IsTrue(profile.IsContraindicated(antiInflammatory, out string reason));
            StringAssert.Contains("sangrado", reason);
            Assert.IsFalse(profile.IsContraindicated(antiviral, out _));
            Assert.IsFalse(profile.UsefulMedications().Contains(antiInflammatory), "Un contraindicado no se recomienda para el nivel");
            DengueAbility ability = MakeElite<DengueAbility>(data, Table(ThreatType.Virus, antiviral), profile, 10f, 0f, 20f);
            yield return null;
            EnemyHealth health = ability.GetComponent<EnemyHealth>();
            try
            {
                health.SetHealth01(0.5f);
                HitResult r = health.ApplyDamage(Hit(10f, antiInflammatory));
                Assert.AreEqual(HitOutcome.Resisted, r.outcome, "El contraindicado no le hace daño");
                Assert.AreEqual(1, ability.ContraindicationsDetected, "Lo identifica como contraindicado");
                Assert.GreaterOrEqual(health.Health01, 0.5f, "...y lo empeora");
                health.ApplyDamage(Hit(10f, antiviral));
                Assert.AreEqual(1, ability.ContraindicationsDetected);
            }
            finally { CleanUp(); }
            yield return new ExitPlayMode();
        }

        // ---------------------------------------------------------------- C-03

        [UnityTest]
        public IEnumerator Coxsackie_RestauraElRitmoNormal()
        {
            yield return new EnterPlayMode(Reload());
            MedicationData antiviral = Med("Antiviral");
            var beatGo = Keep(new GameObject("Latido"));
            Heartbeat beat = beatGo.AddComponent<Heartbeat>();
            beat.Tachycardia = 0f; beat.Irregular = 0f; beat.Strength = 1f;
            CoxsackieAbility ability = MakeElite<CoxsackieAbility>(Data(120f, ThreatType.Virus), Table(ThreatType.Virus, antiviral),
                Profile(Rx(antiviral, MedicationResponse.DamageOnly)), 10f, 0f, 20f);
            yield return null;
            try
            {
                ability.Attach(beat);
                bool altered = false;
                for (int i = 0; i < 400 && !altered; i++)
                {
                    ability.Tick(0.05f);
                    altered = beat.Tachycardia != 0f || beat.Irregular != 0f || !Mathf.Approximately(beat.Strength, 1f);
                }
                Assert.IsTrue(altered, "El Coxsackie altera el latido");
                ability.GetComponent<EnemyHealth>().Kill();
                Assert.AreEqual(0f, beat.Tachycardia, 1e-4f);
                Assert.AreEqual(0f, beat.Irregular, 1e-4f);
                Assert.AreEqual(1f, beat.Strength, 1e-4f);
                Assert.IsTrue(ability.RhythmRestored, "Al neutralizarlo vuelve el ritmo normal");
            }
            finally { CleanUp(); }
            yield return new ExitPlayMode();
        }

        // ---------------------------------------------------------------- C-04

        [UnityTest]
        public IEnumerator EColi_LasFimbriasSeRompen()
        {
            yield return new EnterPlayMode(Reload());
            MedicationData antibiotic = Med("Antibiótico");
            FimbriaeAbility ability = MakeElite<FimbriaeAbility>(Data(96f, ThreatType.Bacteria), Table(ThreatType.Bacteria, antibiotic),
                Profile(Rx(antibiotic, MedicationResponse.DamageOnly)), 10f, 0f, 24f);
            yield return null;
            try
            {
                var anchors = new List<DestructibleStructure>(ability.AnchorPoints);
                Assert.GreaterOrEqual(anchors.Count, 2, "Se ancla con varias fimbrias");
                Assert.IsFalse(ability.Detached);
                foreach (DestructibleStructure a in anchors) a.ApplyDamage(Hit(999f, null));
                Assert.AreEqual(0, ability.AnchorsAlive, "Las anclas se rompen a balazos");
                Assert.IsTrue(ability.Detached, "Sin fimbrias queda suelta");
            }
            finally { CleanUp(); }
            yield return new ExitPlayMode();
        }

        // ---------------------------------------------------------------- nada huérfano

        [UnityTest]
        public IEnumerator AlMorir_NoQuedanEstructurasHuerfanas()
        {
            yield return new EnterPlayMode(Reload());
            MedicationData antiviral = Med("Antiviral");
            NeuraminidaseAbility ability = MakeElite<NeuraminidaseAbility>(Data(96f, ThreatType.Virus), Table(ThreatType.Virus, antiviral),
                Profile(Rx(antiviral, MedicationResponse.ReduceSpread, 8f)), 10f, 0f, 24f);
            yield return null;
            try
            {
                ability.InfectCell(new Vector2(6f, 0.45f));
                ability.InfectCell(new Vector2(14f, 0.45f));
                Assert.AreEqual(2, ability.CellsAlive);
                ability.GetComponent<EnemyHealth>().Kill();
                yield return null;
                int left = 0;
                foreach (DestructibleStructure s in DestructibleStructure.Active) if (s != null && ReferenceEquals(s.Owner, ability)) left++;
                Assert.AreEqual(0, left, "Lo que creó se destruye con él");
            }
            finally { CleanUp(); }
            yield return new ExitPlayMode();
        }

        // ---------------------------------------------------------------- prefabs (después de "Crear proyecto base")

        private static readonly string[] ElitePrefabs =
        {
            "Elite_SAureusCoagulasa", "Elite_InfluenzaNeuraminidasa", "Elite_NeumococoEncapsulado", "Elite_TuberculosisGranuloma",
            "Elite_SPyogenesImitador", "Elite_Tetanos", "Elite_VaricelaZoster", "Elite_MeningococoPurpura", "Elite_HerpesMemoria",
            "Elite_AdenovirusOjoRojo", "Elite_Leishmania", "Elite_Dengue", "Elite_Coxsackie", "Elite_EColiFimbrias"
        };

        private static readonly string[] MiniBossPrefabs = { "Minijefe_Mastocito", "Minijefe_Difteria", "Minijefe_VSR", "Minijefe_Cisticerco" };

        [Test]
        public void LosDieciochoPrefabs_TienenSusComponentesYPerfil()
        {
            int found = 0;
            foreach (string name in ElitePrefabs)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Enemies/Elites/{name}.prefab");
                if (go == null) continue;
                found++;
                Assert.IsNotNull(go.GetComponent<EnemyHealth>(), name + ": EnemyHealth");
                Assert.IsNotNull(go.GetComponent<Hurtbox>(), name + ": Hurtbox");
                Assert.IsNotNull(go.GetComponent<EliteEnemy>(), name + ": EliteEnemy");
                EliteAbility ability = go.GetComponent<EliteAbility>();
                Assert.IsNotNull(ability, name + ": habilidad");
                Assert.IsNotNull(ability.Profile, name + ": perfil");
                Assert.IsNotNull(ability.Profile.data, name + ": EnemyData en el perfil");
            }
            foreach (string name in MiniBossPrefabs)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Bosses/Minijefes/{name}.prefab");
                if (go == null) continue;
                found++;
                Assert.IsNotNull(go.GetComponent<EnemyHealth>(), name + ": EnemyHealth");
                Assert.IsNotNull(go.GetComponent<Hurtbox>(), name + ": Hurtbox");
                ProfiledMiniBoss boss = go.GetComponent<ProfiledMiniBoss>();
                Assert.IsNotNull(boss, name + ": minijefe");
                Assert.IsNotNull(boss.Profile, name + ": perfil");
            }
            if (found == 0) Assert.Ignore("Todavía no hay prefabs: corre Healing Knight → Crear proyecto base y vuelve a correr esta prueba.");
            Assert.AreEqual(ElitePrefabs.Length + MiniBossPrefabs.Length, found, "Faltan prefabs de los 18");
        }
    }
}
