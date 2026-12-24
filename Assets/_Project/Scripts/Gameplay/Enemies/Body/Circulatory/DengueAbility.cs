using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Enemies.Rules;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// C-02 DENGUE (élite de Arterias y venas). Virus que transmite el mosquito Aedes aegypti. En los casos graves los
    /// vasos "gotean" plasma (fuga vascular) y bajan las plaquetas.
    ///  - Cerca de él te RECUPERAS menos (PlayerAfflictions.ReducedRecovery).
    ///  - Interacción DengueVascular: abre FUGAS en la pared del vaso que gotean y dejan charcos de plasma que dañan.
    ///  - Ataques: fuga vascular, lluvia hemorrágica, alteración de recuperación y FALSA RECUPERACIÓN (parece que
    ///    mejora... y luego viene la fase crítica, como en la vida real cuando baja la fiebre).
    ///  - MEDICAMENTOS CONTRAINDICADOS (perfil → Contraindicated): el antiinflamatorio (aspirina, ibuprofeno) no le
    ///    hace daño y LO EMPEORA (más sangrado). El juego lo identifica y NODO explica por qué.
    ///  - Intervención adecuada: SUERO ORAL (hidratación): te deja recuperarte normal y seca las fugas cercanas.
    /// En Arterias y venas (nivel de VUELO) se coloca en modo vuelo: detiene la pantalla mientras viva (IFlightBlocker),
    /// flota dentro del vaso, las fugas salen de la pared de arriba y el plasma flota cerca de la pared de abajo.
    /// </summary>
    public class DengueAbility : EliteAbility, IFlightBlocker
    {
        public enum Mode { Normal, FalseRecovery, Critical }
        private enum Attack { Fuga, Lluvia, Recuperacion, Falsa }

        [SerializeField] private float auraRadius = 8f;
        [SerializeField] private float recoveryScale = 0.5f;
        [SerializeField] private float ceilingHeight = 6.5f;
        [SerializeField] private float dripEvery = 2.2f;
        [SerializeField] private float falseRecoveryTime = 3.5f;
        [SerializeField] private float criticalTime = 10f;
        [SerializeField] private float serumEvery = 13f;
        [Header("Nivel de vuelo (Arterias y venas)")]
        [SerializeField] private bool flightMode;
        private float anchorX;
        private bool blocking;

        private sealed class Leak
        {
            public Transform mark;
            public float x, timer;
        }

        private readonly List<Leak> leaks = new List<Leak>();
        private readonly List<HazardCloud> puddles = new List<HazardCloud>();
        private AttackScheduler scheduler;
        private Attack? pending;
        private Mode mode = Mode.Normal;
        private float modeTime, attackTime, auraTick, serumTimer = 6f;
        private float pendingX;
        private TreatmentPickup serum;

        public Mode CurrentMode => mode;
        public int ContraindicationsDetected { get; private set; }
        public string LastContraindicationReason { get; private set; }
        public int LeaksOpen => leaks.Count;
        public int PuddlesAlive { get { puddles.RemoveAll(p => p == null || p.Fading); return puddles.Count; } }
        public bool FlightMode => flightMode;

        // IFlightBlocker: en el nivel de vuelo la pantalla se detiene hasta vencerlo.
        public float BlockX => anchorX - 1.5f;
        public bool Blocking => flightMode && Alive && Host != null && Host.IsEngaged;
        public int Branch => 0;
        public float PassX => float.MaxValue;

        /// <summary>Lo coloca SceneSetup en el nivel de vuelo: altura del vaso (piso = pared de abajo).</summary>
        public void ConfigureFlight(float vesselHeight)
        {
            flightMode = true;
            ceilingHeight = Mathf.Max(3f, vesselHeight);
        }
        public override string StateName => (pending.HasValue ? "Ataque:" + pending.Value : mode.ToString());

        private static readonly Color Plasma = new Color(0.95f, 0.85f, 0.55f);
        private static readonly Color Blood = new Color(0.85f, 0.1f, 0.15f);

        public override void Begin()
        {
            scheduler = NewScheduler(1.5f);
            scheduler.Add((int)Attack.Fuga, 1.1f, AttackCooldown("fuga", 6f), () => leaks.Count < 3);
            scheduler.Add((int)Attack.Lluvia, 1f, AttackCooldown("lluvia", 5f));
            scheduler.Add((int)Attack.Recuperacion, 1f, AttackCooldown("recuperacion", 4f));
            scheduler.Add((int)Attack.Falsa, 0.6f, AttackCooldown("falsa", 18f), () => mode == Mode.Normal && Health.Health01 < 0.75f);
            TreatmentPickup.Taken += OnTreatment;
            anchorX = transform.position.x;
            if (flightMode) { FlightBlockers.Add(this); blocking = true; }
        }

        public override void IdleTick(float dt)
        {
            if (flightMode) Host.SetBrainActive(false);   // en el vuelo espera en su lugar hasta que llegues
        }

        /// <summary>En vuelo flota dentro del vaso, cerca de donde lo pusieron (no usa su IA de piso).</summary>
        private void HoverInVessel(float dt)
        {
            Host.SetBrainActive(false);
            float t = Time.time;
            float y = GroundY + ceilingHeight * (0.5f + 0.3f * Mathf.Sin(t * 0.9f));
            float x = anchorX + Mathf.Sin(t * 0.6f) * 2.5f;
            transform.position = Vector2.MoveTowards(transform.position, new Vector2(x, y), 3.5f * dt);
        }

        /// <summary>Contraindicado: no le hace daño (y en OnHit lo empeora).</summary>
        public override float DamageScale(DamageInfo info)
        {
            if (profile != null && profile.IsContraindicated(info.medication, out _)) return 0f;
            return mode == Mode.FalseRecovery ? 0.6f : 1f;
        }

        protected override void OnHit(DamageInfo info, HitResult result)
        {
            if (info.sourceTeam != Team.Player || profile == null) return;
            if (!profile.IsContraindicated(info.medication, out string reason)) return;
            ContraindicationsDetected++;
            LastContraindicationReason = reason;
            Health.Heal(Health.Data != null ? Health.Data.maxHealth * 0.04f : 4f);
            PlayerAfflictions.ReduceRecovery(0.35f, Tuning.effectDuration, this);
            OpenLeak(Host.ClampToArena(transform.position.x + Random.Range(-3f, 3f)));
            Flight.SpeedBanner.Show("¡CONTRAINDICADO!", StatusColors.Contraindicated, 1.2f);
            ParticleFX.Play(ParticleFX.Kind.Burst, Center, Blood, 12);
            SayOnce("contra", string.IsNullOrEmpty(reason)
                ? "¡CONTRAINDICADO! Ese medicamento empeora el dengue."
                : "¡CONTRAINDICADO! " + reason);
        }

        public override void Tick(float dt)
        {
            if (!Alive) return;
            modeTime += dt;
            RecoveryAura(dt);
            UpdateLeaks(dt);
            SerumSupply(dt);
            Meters.SetIcon("recuperacion", PlayerAfflictions.Active(Affliction.ReducedRecovery), StatusColors.Contraindicated, "-");
            Meters.SetIcon("critica", mode == Mode.Critical, StatusColors.Inflammation, "!!");
            switch (mode)
            {
                case Mode.FalseRecovery:
                    Host.SetBrainActive(false);
                    if (flightMode) HoverInVessel(dt);
                    if (modeTime >= falseRecoveryTime) EnterCritical();
                    return;
                case Mode.Critical:
                    if (modeTime >= criticalTime) { mode = Mode.Normal; modeTime = 0f; }
                    break;
            }
            if (flightMode) HoverInVessel(dt);
            if (pending.HasValue) { RunPending(dt); return; }
            if (!flightMode) Host.SetBrainActive(true);
            scheduler.Tick(dt);
            if (!scheduler.Ready || !PlayerAlive) return;
            int id = scheduler.Pick(mode == Mode.Critical ? 0.7f : 1f);
            if (id >= 0) StartAttack((Attack)id);
        }

        /// <summary>Cerca de él te recuperas menos (salvo con suero oral activo).</summary>
        private void RecoveryAura(float dt)
        {
            auraTick -= dt;
            if (auraTick > 0f || !PlayerAlive) return;
            auraTick = 0.5f;
            if (TreatmentPickup.IsActive(TreatmentPickup.Kind.SueroOral)) return;
            if (Vector2.Distance(Player.Position, transform.position) > auraRadius) return;
            PlayerAfflictions.ReduceRecovery(recoveryScale, 1f, this);
            SayOnce("recuperacion", "Cerca del dengue te RECUPERAS MENOS (los corazones te curan la mitad). El SUERO ORAL lo corrige un rato.");
        }

        // ---------------------------------------------------------------- fugas vasculares

        /// <summary>Abre una fuga en la pared del vaso (pública para las pruebas).</summary>
        public bool OpenLeak(float x)
        {
            InteractionRule rule = EnemyInteractionSettings.Get(InteractionKind.DengueVascular);
            if (!rule.enabled || leaks.Count >= 3) return false;
            Transform mark = new GameObject("FugaVascular").transform;
            mark.position = new Vector3(x, GroundY + ceilingHeight, 0f);
            CodeSprites.Add(mark, CodeSprites.Glow, new Color(Blood.r, Blood.g, Blood.b, 0.5f), 20, Vector2.zero, new Vector2(1.6f, 0.9f), "Brillo");
            CodeSprites.Add(mark, CodeSprites.Circle, Blood, 21, Vector2.zero, new Vector2(0.9f, 0.4f), "Fuga");
            leaks.Add(new Leak { mark = mark, x = x, timer = 0.6f });
            Own(mark.gameObject);
            SayOnce("fuga", "¡FUGA VASCULAR! En el dengue grave los vasos dejan escapar plasma. Los charcos dañan: no te pares en ellos.");
            return true;
        }

        private void UpdateLeaks(float dt)
        {
            InteractionRule rule = EnemyInteractionSettings.Get(InteractionKind.DengueVascular);
            for (int i = leaks.Count - 1; i >= 0; i--)
            {
                Leak l = leaks[i];
                if (l.mark == null) { leaks.RemoveAt(i); continue; }
                l.timer -= dt;
                if (l.timer > 0f) continue;
                l.timer = dripEvery * (mode == Mode.Critical ? 0.6f : 1f);
                float x = l.x;
                PathogenShot drop = PathogenShot.Fire(l.mark.position, Vector2.down * 1f, AttackDamage("goteo", 4f), Plasma, 0.24f, 14f, 3f);
                drop.OnLand(at => Puddle(new Vector2(x, GroundY), rule.maxEntities));
                Own(drop);
            }
        }

        private void Puddle(Vector2 at, int max)
        {
            foreach (HazardCloud p in puddles)
                if (p != null && !p.Fading && Mathf.Abs(p.transform.position.x - at.x) < 1.2f) { p.Expand(1.15f, 2f); return; }
            if (PuddlesAlive >= Mathf.Max(1, max)) return;
            HazardCloud c = flightMode
                ? HazardCloud.Spawn("plasma", HazardCloud.Shape.Cloud, at + Vector2.up * 0.9f, new Vector2(1.1f, 0.7f), Plasma, AttackDamage("charco", 3f), 0.85f, 0f, this).AffectsFlying()
                : HazardCloud.Spawn("plasma", HazardCloud.Shape.FloorPatch, at, new Vector2(0.9f, 0.22f), Plasma, AttackDamage("charco", 3f), 0.85f, 0f, this);
            puddles.Add(c);
            Own(c);
        }

        // ---------------------------------------------------------------- ataques

        private static string Key(Attack a) => a == Attack.Fuga ? "fuga" : a == Attack.Lluvia ? "lluvia" : a == Attack.Recuperacion ? "recuperacion" : "falsa";

        private void StartAttack(Attack a)
        {
            if (a == Attack.Falsa)
            {
                mode = Mode.FalseRecovery;
                modeTime = 0f;
                Host.SetBrainActive(false);
                ParticleFX.Play(ParticleFX.Kind.Heal, Center, new Color(0.7f, 1f, 0.8f), 12);
                SayOnce("falsa", "Parece que se calma... ¡cuidado! En el dengue, cuando BAJA LA FIEBRE puede venir la FASE CRÍTICA. Ahí hay que vigilar signos de alarma.");
                return;
            }
            Host.SetBrainActive(false);
            pending = a;
            attackTime = 0f;
            float w = AttackWindup(Key(a), Tuning.windup);
            switch (a)
            {
                case Attack.Fuga:
                    pendingX = Host.ClampToArena(PlayerX + Random.Range(-2f, 2f));
                    Own(Telegraph.Circle(new Vector2(pendingX, GroundY + ceilingHeight), 0.8f, w, Blood));
                    break;
                case Attack.Lluvia:
                    for (int i = 0; i < 3; i++) Own(Telegraph.Column(Host.ClampToArena(PlayerX + (i - 1) * 1.8f), GroundY, ceilingHeight, 1f, w, Blood));
                    break;
                default:
                    Own(Telegraph.Mark(transform, new Vector2(0f, Host.BarTop + 0.9f), w, StatusColors.Contraindicated, "!"));
                    break;
            }
        }

        private void RunPending(float dt)
        {
            attackTime += dt;
            Attack a = pending.Value;
            if (attackTime < AttackWindup(Key(a), Tuning.windup)) return;
            switch (a)
            {
                case Attack.Fuga: OpenLeak(pendingX); break;
                case Attack.Lluvia:
                    int n = AttackCount("lluvia", 9);
                    for (int i = 0; i < n; i++)
                    {
                        float x = Host.ClampToArena(PlayerX + (i % 3 - 1) * 1.8f + Random.Range(-0.5f, 0.5f));
                        Own(PathogenShot.Fire(new Vector2(x, GroundY + ceilingHeight - 0.3f), new Vector2(0f, -2f), AttackDamage("lluvia", 5f), Blood, 0.26f, 12f, 3f));
                    }
                    break;
                case Attack.Recuperacion:
                    PathogenShot s = PathogenShot.Fire(Center, DirToPlayer(Center) * 7.5f, AttackDamage("recuperacion", 5f), new Color(1f, 0.55f, 0.6f), 0.34f);
                    s.OnHitPlayer(_ =>
                    {
                        if (!TreatmentPickup.IsActive(TreatmentPickup.Kind.SueroOral)) PlayerAfflictions.ReduceRecovery(0.3f, Tuning.effectDuration, this);
                    });
                    Own(s);
                    break;
            }
            pending = null;
            scheduler.Delay(Tuning.recovery);
        }

        private void EnterCritical()
        {
            mode = Mode.Critical;
            modeTime = 0f;
            Flight.SpeedBanner.Show("¡FASE CRÍTICA!", StatusColors.Inflammation, 1.2f);
            for (int i = 0; i < 2; i++) OpenLeak(Host.ClampToArena(transform.position.x + (i == 0 ? -4f : 4f)));
            Say("¡FASE CRÍTICA! Más fugas y ataques más rápidos. (En la vida real: dolor de panza fuerte, vómito o sangrado = ir a urgencias.)");
        }

        private void SerumSupply(float dt)
        {
            serumTimer -= dt;
            if (serumTimer > 0f || serum != null) return;
            serumTimer = serumEvery;
            serum = TreatmentPickup.Spawn(TreatmentPickup.Kind.SueroOral, new Vector2(Host.ClampToArena(ArenaMid + Random.Range(-4f, 4f)), GroundY + 1.2f), 10f, 12f);
            Own(serum);
        }

        private void OnTreatment(TreatmentPickup.Kind kind, Vector2 at, float seconds)
        {
            if (kind != TreatmentPickup.Kind.SueroOral) return;
            PlayerAfflictions.Clear(this);
            foreach (HazardCloud p in puddles)
                if (p != null && !p.Fading && Vector2.Distance(p.transform.position, at) < 10f) p.Clear();
        }

        protected override void OnDied()
        {
            foreach (HazardCloud p in puddles) if (p != null) p.Clear(0.8f);
            puddles.Clear();
            Say(profile != null && !string.IsNullOrEmpty(profile.lesson) ? profile.lesson :
                "No hay antiviral específico para el dengue: se trata con HIDRATACIÓN y vigilancia médica. Para la fiebre NO se usan aspirina ni ibuprofeno. Tira el agua estancada donde nace el mosquito.");
        }

        protected override void OnCleanup()
        {
            TreatmentPickup.Taken -= OnTreatment;
            if (blocking) { FlightBlockers.Remove(this); blocking = false; }
        }
    }
}
