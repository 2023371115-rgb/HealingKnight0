using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Enemies.Rules;
using HealingKnight.Gameplay.Level;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// R-07 TUBERCULOSIS DEL GRANULOMA (élite de los Pulmones). El cuerpo encierra a la bacteria en un GRANULOMA
    /// (un muro de células): ahí puede quedarse LATENTE mucho tiempo.
    ///  - LATENCIA: dentro del granuloma es invulnerable y no ataca; levanta NÓDULOS que bloquean el paso. Rompe los
    ///    nódulos (focos activos) para abrir el granuloma. Si tardas, se reactiva sola de todos modos.
    ///  - ACTIVA: vulnerable y ataca (nódulo infeccioso, expansión granulomatosa, descarga bacteriana). Al rato o tras
    ///    mucho daño vuelve a encerrarse (interacción TuberculosisGranuloma: puede refugiarse en uno de sus nódulos).
    ///  - TRATAMIENTO COMPLETO: solo muere cuando el tratamiento del encuentro está completo (dosis de antibiótico
    ///    mientras está activa, separadas en el tiempo). Las dosis no se pierden por dejar de atacar: NO hay resistencia
    ///    automática. Si ABANDONAS el encuentro, vuelve a la latencia (se reactiva cuando regreses).
    /// </summary>
    public class GranulomaAbility : EliteAbility
    {
        public enum Mode { Latent, Active, Retreating }
        private enum Attack { Nodulo, Expansion, Descarga }

        [SerializeField] private int dosesRequired = 5;
        [SerializeField] private float doseCooldown = 1.2f;
        [SerializeField] private float floorWhileUntreated = 0.3f;
        [SerializeField] private float latencyMax = 12f;
        [SerializeField] private float activeTime = 9f;
        [SerializeField] private int nodulesPerLatency = 2;
        [SerializeField] private float abandonSeconds = 5f;
        [SerializeField] private float noduleHealth = 16f;

        private TreatmentCourse course;
        private AbandonWatch abandon;
        private Mode mode;
        private float modeTime, healthAtActive = 1f, attackTime;
        private Attack? pending;
        private Vector2 pendingSpot, retreatTo;
        private AttackScheduler scheduler;
        private Transform granuloma;
        private readonly List<DestructibleStructure> nodules = new List<DestructibleStructure>();
        private bool dying;

        public Mode CurrentMode => mode;
        public TreatmentCourse Course => course;
        public int NodulesAlive { get { nodules.RemoveAll(n => n == null || !n.IsAlive); return nodules.Count; } }
        public override string StateName => mode + (pending.HasValue ? ":" + pending.Value : "") + $" · tratamiento {course?.Doses}/{course?.DosesRequired}";

        private static readonly Color Granuloma = new Color(0.55f, 0.35f, 0.3f);
        private static readonly Color Bacilli = new Color(0.85f, 0.35f, 0.4f);

        public override void Begin()
        {
            course = new TreatmentCourse(dosesRequired, doseCooldown);
            abandon = new AbandonWatch(abandonSeconds);
            scheduler = NewScheduler(1.2f);
            scheduler.Add((int)Attack.Nodulo, 1f, AttackCooldown("nodulo", 5f));
            scheduler.Add((int)Attack.Expansion, 0.8f, AttackCooldown("expansion", 6f));
            scheduler.Add((int)Attack.Descarga, 1.2f, AttackCooldown("descarga", 4f));
            BuildGranuloma();
            Health.HealthFloor01 = floorWhileUntreated;
            EnterLatency(false);
        }

        private void BuildGranuloma()
        {
            granuloma = new GameObject("Granuloma").transform;
            granuloma.SetParent(transform, false);
            granuloma.localPosition = new Vector3(0f, Host.BodyCenterY, 0f);
            float s = Mathf.Max(1.8f, Host.BodyWidth * 1.5f);
            Sprite custom = profile != null ? profile.visual.shieldSprite : null;
            if (custom != null) CodeSprites.AddArt(granuloma, custom, s, 15, Vector2.zero);
            else
            {
                CodeSprites.Add(granuloma, CodeSprites.Circle, Color.Lerp(Granuloma, Color.black, 0.4f), 14, Vector2.zero, Vector2.one * s * 1.06f, "Borde");
                CodeSprites.Add(granuloma, CodeSprites.Circle, Granuloma, 15, Vector2.zero, Vector2.one * s, "Muro");
                for (int i = 0; i < 9; i++)
                {
                    float a = i * Mathf.PI * 2f / 9f;
                    CodeSprites.Add(granuloma, CodeSprites.Circle, new Color(0.75f, 0.55f, 0.45f), 16, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s * 0.38f, Vector2.one * s * 0.2f, "Celula" + i);
                }
                CodeSprites.Add(granuloma, CodeSprites.Circle, new Color(0.95f, 0.9f, 0.75f), 16, Vector2.zero, Vector2.one * s * 0.35f, "Caseum");
            }
        }

        // ---------------------------------------------------------------- golpes

        /// <summary>Latente dentro del granuloma: todo rebota (no le entra nada).</summary>
        public override float DamageScale(DamageInfo info) => mode == Mode.Latent ? 0f : 1f;

        protected override void OnHit(DamageInfo info, HitResult result)
        {
            if (info.sourceTeam != Team.Player || mode != Mode.Active || !result.Landed) return;
            MedicationEffect r = ResponseTo(info);
            if (r == null || r.response != MedicationResponse.CompleteTreatment) return;
            if (!course.TryDose()) return;
            Health.HealthFloor01 = course.HealthFloor(floorWhileUntreated);
            ParticleFX.Play(ParticleFX.Kind.Sparkle, Center, StatusColors.Treatment, 8);
            if (course.Complete)
                Say("¡TRATAMIENTO COMPLETO! Ahora sí se puede eliminar. En la vida real el tratamiento de la tuberculosis dura MESES y se toma completo aunque te sientas bien.");
            else
                SayOnce("dosis", $"Dosis de antibiótico {course.Doses}/{course.DosesRequired}. La tuberculosis se trata COMPLETO: cada dosis cuenta (no se pierden por esperar).");
        }

        public override void Tick(float dt)
        {
            if (!Alive) return;
            course.Tick(dt);
            modeTime += dt;
            UpdateIndicators();
            bool inside = PlayerAlive && PlayerX > ArenaFrom - 2f && PlayerX < ArenaTo + 2f;
            if (abandon.Tick(dt, inside) && mode != Mode.Latent) Reactivable();

            switch (mode)
            {
                case Mode.Latent:
                    Host.SetBrainActive(false);
                    if (granuloma != null) granuloma.localScale = Vector3.one * (1f + Mathf.Sin(modeTime * 2f) * 0.03f);
                    if (!inside) break;   // abandonado: espera latente hasta que regreses
                    if (NodulesAlive == 0 || modeTime >= latencyMax) Activate(NodulesAlive > 0);
                    break;
                case Mode.Retreating:
                    Host.SetBrainActive(false);
                    Vector2 p = transform.position;
                    Vector2 next = Vector2.MoveTowards(p, new Vector2(retreatTo.x, p.y), 4f * dt);
                    if (Motor != null) Motor.SetHorizontalVelocity((next.x - p.x) / Mathf.Max(0.0001f, dt));
                    else transform.position = next;
                    if (Mathf.Abs(next.x - retreatTo.x) < 0.3f || modeTime > 3f) EnterLatency(true);
                    break;
                case Mode.Active:
                    if (pending.HasValue) { RunPending(dt); break; }
                    Host.SetBrainActive(true);
                    bool hurtEnough = healthAtActive - Health.Health01 >= 0.25f && !course.Complete;
                    if (modeTime >= activeTime || hurtEnough) { BeginRetreat(); break; }
                    scheduler.Tick(dt);
                    if (!scheduler.Ready || !PlayerAlive) break;
                    int id = scheduler.Pick();
                    if (id >= 0) StartAttack((Attack)id);
                    break;
            }
        }

        private void UpdateIndicators()
        {
            Meters.SetBar("tratamiento", course.Progress01, StatusColors.Treatment, true);
            Meters.SetIcon("latente", mode == Mode.Latent, StatusColors.Latency, "Zz");
            Meters.SetIcon("vulnerable", mode == Mode.Active, StatusColors.Vulnerable, "!");
        }

        // ---------------------------------------------------------------- latencia y reactivación

        private void EnterLatency(bool announce)
        {
            mode = Mode.Latent;
            modeTime = 0f;
            pending = null;
            if (Motor != null) Motor.SetHorizontalVelocity(0f);
            if (granuloma != null) granuloma.gameObject.SetActive(true);
            for (int i = NodulesAlive; i < nodulesPerLatency; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = Host.ClampToArena(transform.position.x + side * (3f + i), 1f);
                SpawnNodule(new Vector2(x, GroundY + 0.6f));
            }
            if (announce)
                SayOnce("latencia", "¡Se encerró en un GRANULOMA! Así la tuberculosis se queda LATENTE: no le entra nada. Rompe sus NÓDULOS para abrirlo.");
        }

        private void Activate(bool byItself)
        {
            mode = Mode.Active;
            modeTime = 0f;
            healthAtActive = Health.Health01;
            if (granuloma != null) granuloma.gameObject.SetActive(false);
            ParticleFX.Play(ParticleFX.Kind.Burst, Center, Granuloma, 14);
            Sfx.EffectAt("Escudo_Rompe", Center, 0.6f);
            if (byItself)
            {
                // Se reactivó sola: expansión granulomatosa al salir.
                Own(RadialWave.Spawn(Center, 7f, 6f, AttackDamage("expansion", 9f), Granuloma));
                SayOnce("reactiva", "Se REACTIVÓ sola. Aprovecha: ahora sí le entra el ANTIBIÓTICO.");
            }
            else SayOnce("abierto", "¡Abriste el granuloma! Está ACTIVA: dale ANTIBIÓTICO (cada golpe cuenta como dosis).");
        }

        private void BeginRetreat()
        {
            pending = null;
            InteractionRule rule = EnemyInteractionSettings.Get(InteractionKind.TuberculosisGranuloma);
            DestructibleStructure refuge = null;
            if (rule.enabled)
            {
                float best = rule.radius;
                foreach (DestructibleStructure n in nodules)
                {
                    if (n == null || !n.IsAlive) continue;
                    float d = Mathf.Abs(n.transform.position.x - transform.position.x);
                    if (d < best) { best = d; refuge = n; }
                }
            }
            if (refuge == null) { EnterLatency(true); return; }
            mode = Mode.Retreating;
            modeTime = 0f;
            retreatTo = refuge.transform.position;
            nodules.Remove(refuge);
            refuge.Break();   // el nódulo se vuelve su nuevo granuloma
            SayOnce("refugio", "¡Se va a refugiar en uno de sus nódulos!");
        }

        /// <summary>El jugador abandonó el encuentro: regresa a la latencia y recupera algo de vida (se reactivará luego).</summary>
        private void Reactivable()
        {
            float h = Mathf.Max(Health.Health01, 0.6f);
            if (h > Health.Health01) Health.SetHealth01(h);
            EnterLatency(false);
        }

        // ---------------------------------------------------------------- ataques

        private DestructibleStructure SpawnNodule(Vector2 at)
        {
            if (NodulesAlive >= Mathf.Max(nodulesPerLatency + 2, EnemyInteractionSettings.Get(InteractionKind.TuberculosisGranuloma).maxEntities + 1)) return null;
            DestructibleStructure n = DestructibleStructure.Create("Nodulo", at, new Vector2(1.2f, 1.2f), noduleHealth, Granuloma, true, true,
                "nodulo", this, profile != null ? profile.visual.structureSprite : null);
            n.SetBombMultiplier(3f);
            n.Broken += _ => { if (!dying && mode == Mode.Latent) SayOnce("nodulo", "¡Nódulo roto! Cuando no quede ninguno, el granuloma se abre."); };
            nodules.Add(n);
            Own(n);
            return n;
        }

        private void StartAttack(Attack a)
        {
            Host.SetBrainActive(false);
            pending = a;
            attackTime = 0f;
            float w = AttackWindup(a == Attack.Nodulo ? "nodulo" : a == Attack.Expansion ? "expansion" : "descarga", Tuning.windup + 0.2f);
            if (a == Attack.Nodulo)
            {
                pendingSpot = new Vector2(Host.ClampToArena(PlayerX), GroundY + 0.6f);
                Own(Telegraph.Circle(pendingSpot, 0.9f, w, Granuloma));
            }
            else Own(Telegraph.Mark(transform, new Vector2(0f, Host.BarTop + 0.9f), w, a == Attack.Expansion ? Granuloma : Bacilli, "!"));
        }

        private void RunPending(float dt)
        {
            attackTime += dt;
            Attack a = pending.Value;
            float w = AttackWindup(a == Attack.Nodulo ? "nodulo" : a == Attack.Expansion ? "expansion" : "descarga", Tuning.windup + 0.2f);
            if (attackTime < w) return;
            switch (a)
            {
                case Attack.Nodulo:
                    HurtPlayer(pendingSpot, 0.8f, AttackDamage("nodulo", 9f), 6f);
                    SpawnNodule(pendingSpot);
                    SayOnce("bloquea", "¡Nódulo infeccioso! Bloquea el paso: rómpelo o sáltalo.");
                    break;
                case Attack.Expansion:
                    Own(RadialWave.Spawn(Center, 7f, 6.5f, AttackDamage("expansion", 9f), Granuloma));
                    break;
                case Attack.Descarga:
                    int n = AttackCount("descarga", 5);
                    for (int i = 0; i < n && PlayerAlive; i++)
                    {
                        Vector2 target = Player.Motor.Center + new Vector2((i - (n - 1) * 0.5f) * 1.4f, 0f);
                        Vector2 v = Ballistic(Center, target, 0.9f + i * 0.05f, 12f);
                        Own(PathogenShot.Fire(Center, v, AttackDamage("descarga", 6f), Bacilli, 0.26f, 12f, 3f));
                    }
                    Sfx.EffectAt("Tos_Rafaga", Center, 0.5f);
                    break;
            }
            pending = null;
            scheduler.Delay(Tuning.recovery);
        }

        private static Vector2 Ballistic(Vector2 from, Vector2 to, float time, float gravity) =>
            new Vector2((to.x - from.x) / time, (to.y - from.y + 0.5f * gravity * time * time) / time);

        protected override void OnDied()
        {
            dying = true;
            foreach (DestructibleStructure n in nodules) if (n != null) n.Break();
            nodules.Clear();
            Say(profile != null ? profile.lesson : null);
        }

        protected override void OnCleanup()
        {
            if (Health != null) Health.HealthFloor01 = 0f;
        }
    }
}
