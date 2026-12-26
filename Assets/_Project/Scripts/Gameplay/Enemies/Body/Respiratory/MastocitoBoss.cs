using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Enemies.Rules;
using HealingKnight.Gameplay.Hazards;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// R-01 MASTOCITO DESBOCADO (minijefe de la Nariz). La alergia no es un germen: es TU propia célula exagerando
    /// ante el polen. Por eso NO se mata con daño: se CALMA.
    ///  - Barra de IRRITACIÓN propia (IrritationMeter), independiente de su vida: la sube el polen que lo toca (el suyo
    ///    y el polen común del nivel, interacción MastocitoPolen) y los golpes a lo loco; la baja quitarle el polen
    ///    (disparándole o aspirándolo) y el tiempo sin estímulos. En 0 queda calmado y termina el encuentro.
    ///  - Al cruzar umbrales suelta HISTAMINA (descarga de gránulos: onda que empuja + nubes de comezón).
    ///  - Arriba de 90 entra en CRISIS ALÉRGICA: ataca más seguido.
    ///  - El ANTIHISTAMÍNICO bloquea sus efectos un rato (no salen descargas ni nubes, y se calma más rápido).
    /// Ataques: estornudo explosivo, nube de histamina, descarga de gránulos, oleada de polen.
    /// </summary>
    public class MastocitoBoss : ProfiledMiniBoss
    {
        /// <summary>Carpeta de sus sonidos (Audio/Resources/SFX): célula tuya, alérgica y exagerada (no es mala: se calma).</summary>
        private const string Bank = "Jefe_Mastocito";
        protected override string SoundBank => Bank;

        private enum Attack { Estornudo, Nube, Granulos, Polen }

        [Header("Irritación (independiente de la vida)")]
        [SerializeField] private float startIrritation = 55f;
        [SerializeField] private float[] thresholds = { 40f, 70f, 90f };
        [SerializeField] private float crisisAt = 90f;
        [SerializeField] private float decayPerSecond = 5f;
        [SerializeField] private float calmDelay = 2.2f;
        [SerializeField] private float pollenArrival = 8f;
        [SerializeField] private float pollenRelief = 3f;
        [SerializeField] private float hitShot = 4f, hitMelee = 6f, hitBomb = 10f;
        [SerializeField] private float crisisIntervalMultiplier = 0.6f;
        [SerializeField] private float ambientPollenEvery = 7f;

        private IrritationMeter meter;
        private readonly List<PollenGrain> pollen = new List<PollenGrain>();
        private Transform body, granuleRoot;
        private SpriteRenderer bodyFill, nucleus;
        private readonly List<Transform> granules = new List<Transform>();
        private Attack current;
        private int attackStep;
        private float attackTime, attackWindup, ambientTimer, swell, nextIrrita;
        private bool attacking, calmed;
        private Telegraph warning;

        /// <summary>Terminó calmado (no por daño).</summary>
        public bool WasCalmed => calmed;
        /// <summary>Su vida cuando se calmó (debe seguir completa: no se le quita con daño).</summary>
        public float HealthAtCalm { get; private set; } = -1f;
        public IrritationMeter Meter => meter;
        public int PollenAlive { get { pollen.RemoveAll(p => p == null); return pollen.Count; } }

        public override string StateName =>
            calmed ? "Calmado" : stage == Stage.Waiting ? "Esperando" : stage == Stage.Intro ? "Presentación" :
            meter.Blocked ? "Bloqueado" : meter.InCrisis ? "Crisis" : attacking ? "Ataque:" + current : "Irritado";

        public override bool MeterVisible => true;
        public override bool ReplacesHealth => true;
        public override float Meter01 => meter != null ? meter.Normalized : 0f;
        public override string MeterLabel => "IRRITACIÓN";
        public override Color MeterColor => meter != null && meter.InCrisis ? StatusColors.Inflammation : meter != null && meter.Blocked ? StatusColors.Blocked : StatusColors.Irritation;
        protected override string DefeatBanner => "¡MASTOCITO CALMADO!";
        protected override string RewardMessage => $"NODO: ¡Lo calmaste sin pelear contra tu propio cuerpo! +Vida y +{rewardBombs} bombas.";
        protected override float MetersHeight => 4.2f;

        protected override void Awake()
        {
            base.Awake();
            meter = new IrritationMeter(startIrritation, 100f, thresholds, crisisAt, decayPerSecond, calmDelay);
            meter.ThresholdCrossed += OnThreshold;
            meter.Calm += Calm;
            // No se le quita vida con daño: todo lo "resiste" (y cada golpe lo irrita más).
            health.DamageScale = _ => 0f;
        }

        protected override int ComputePhase() => meter != null && meter.InCrisis ? 2 : 1;
        protected override string PhaseBanner(int newPhase) => newPhase == 2 ? "¡CRISIS ALÉRGICA!" : null;

        // ---------------------------------------------------------------- arte provisional

        protected override void BuildArt()
        {
            Color c = profile != null ? profile.visual.color : new Color(0.95f, 0.55f, 0.75f);
            body = new GameObject("Cuerpo").transform;
            body.SetParent(art, false);
            body.localPosition = new Vector3(0f, 1.6f, 0f);
            Sprite custom = profile != null ? profile.visual.bodySprite : null;
            if (custom != null) CodeSprites.AddArt(body, custom, 3.4f, 10, Vector2.zero);
            CodeSprites.Add(body, CodeSprites.Glow, new Color(c.r, c.g, c.b, 0.35f), 8, Vector2.zero, Vector2.one * 4.6f, "Aura");
            CodeSprites.Add(body, CodeSprites.Circle, Color.Lerp(c, Color.black, 0.55f), 9, Vector2.zero, new Vector2(3.4f, 3.1f), "Membrana");
            bodyFill = CodeSprites.Add(body, CodeSprites.Circle, c, 10, Vector2.zero, new Vector2(3.15f, 2.85f), "Citoplasma");
            nucleus = CodeSprites.Add(body, CodeSprites.Circle, Color.Lerp(c, new Color(0.4f, 0.2f, 0.6f), 0.6f), 11, new Vector2(-0.3f, -0.2f), new Vector2(1.2f, 1f), "Nucleo");
            granuleRoot = new GameObject("Granulos").transform;
            granuleRoot.SetParent(body, false);
            var rnd = new System.Random(5);
            for (int i = 0; i < 14; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = 0.4f + (float)rnd.NextDouble() * 0.9f;
                SpriteRenderer g = CodeSprites.Add(granuleRoot, CodeSprites.Circle, new Color(0.55f, 0.2f, 0.55f), 12,
                    new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.85f), Vector2.one * (0.18f + (float)rnd.NextDouble() * 0.12f), "Granulo" + i);
                granules.Add(g.transform);
            }
            // Ojos (provisional): se le ve el humor.
            CodeSprites.Add(body, CodeSprites.Circle, Color.white, 13, new Vector2(0.45f, 0.45f), Vector2.one * 0.42f, "Ojo1");
            CodeSprites.Add(body, CodeSprites.Circle, Color.white, 13, new Vector2(0.95f, 0.4f), Vector2.one * 0.38f, "Ojo2");
            CodeSprites.Add(body, CodeSprites.Circle, Color.black, 14, new Vector2(0.5f, 0.42f), Vector2.one * 0.18f, "Pupila1");
            CodeSprites.Add(body, CodeSprites.Circle, Color.black, 14, new Vector2(0.98f, 0.38f), Vector2.one * 0.16f, "Pupila2");
            hurtbox.SetBox(new Vector2(0f, 1.6f), new Vector2(3f, 2.8f));
            health.SetFlashRenderers(bodyFill, nucleus);
        }

        protected override void Animate(float dt)
        {
            if (body == null || calmed) return;
            float irr = meter != null ? meter.Normalized : 0.5f;
            swell = Mathf.MoveTowards(swell, attacking && attackStep == 0 ? 1f : 0f, dt * 2.5f);
            float pulse = 1f + Mathf.Sin(age * Mathf.Lerp(2f, 9f, irr)) * Mathf.Lerp(0.02f, 0.07f, irr) + swell * 0.14f;
            body.localScale = new Vector3(pulse, 1f / Mathf.Sqrt(pulse) + swell * 0.1f, 1f);
            body.localPosition = new Vector3(Mathf.Sin(age * 13f) * irr * 0.06f, 1.6f, 0f);   // tiembla cuando está muy irritado
            if (granuleRoot != null) granuleRoot.localRotation = Quaternion.Euler(0f, 0f, age * Mathf.Lerp(10f, 60f, irr));
        }

        // ---------------------------------------------------------------- pelea

        protected override void OnFightStart()
        {
            meter.Reset(startIrritation);
            calmed = false;
            attacks = NewScheduler(1.6f);
            attacks.Add((int)Attack.Estornudo, 1f, AttackCooldown("estornudo", 5f), () => !meter.Blocked);
            attacks.Add((int)Attack.Nube, 1f, AttackCooldown("nube", 6f), () => !meter.Blocked);
            attacks.Add((int)Attack.Granulos, 0.8f, AttackCooldown("granulos", 6f), () => !meter.Blocked);
            attacks.Add((int)Attack.Polen, 1.2f, AttackCooldown("polen", 7f));
            ambientTimer = 2f;
            SpawnPollenWave(4);
            SayOnce("intro", "La ALERGIA es tu propio mastocito exagerando ante el polen. No lo golpees: QUÍTALE el polen (dispárale o tócalo para aspirarlo) y usa el ANTIHISTAMÍNICO.");
        }

        protected override void Fight(float dt)
        {
            bool stimulus = FeedFromPollen(dt);
            meter.Tick(dt, stimulus);
            if (calmed) return;
            UpdateIndicators();
            ContactDamage((Vector2)transform.position + Vector2.up * 1.6f, 1.5f, AttackDamage("contacto", 8f));

            ambientTimer -= dt;
            if (ambientTimer <= 0f)
            {
                ambientTimer = ambientPollenEvery;
                SpawnPollenWave(2);   // la nariz siempre recibe un poco de polen del aire
            }

            if (attacking) { RunAttack(dt); return; }
            attacks.Tick(dt);
            if (!attacks.Ready) return;
            int id = attacks.Pick(meter.AttackIntervalMultiplier(crisisIntervalMultiplier));
            if (id >= 0) StartAttack((Attack)id);
        }

        /// <summary>El polen pegado a él lo irrita (el suyo al llegar; el polen común del nivel mientras esté cerca).</summary>
        private bool FeedFromPollen(float dt)
        {
            InteractionRule rule = EnemyInteractionSettings.Get(InteractionKind.MastocitoPolen);
            if (!rule.enabled) return false;
            bool near = false;
            Vector2 c = (Vector2)transform.position + Vector2.up * 1.6f;
            foreach (EnemyHealth e in EnemyHealth.Active)
            {
                if (e == null || !e.IsAlive || e == health || e.Data == null || e.Data.threat != Core.Combat.ThreatType.Alergeno) continue;
                if (Vector2.Distance(e.transform.position, c) > rule.radius + 1.6f) continue;
                near = true;
                meter.Add(pollenArrival * 0.5f * rule.strength * dt);
            }
            return near;
        }

        private void UpdateIndicators()
        {
            meters.SetIcon("bloqueado", meter.Blocked, StatusColors.Blocked, "AH");
            meters.SetIcon("crisis", meter.InCrisis && !meter.Blocked, StatusColors.Inflammation, "!");
        }

        private void StartAttack(Attack a)
        {
            current = a;
            attacking = true;
            attackStep = 0;
            attackTime = 0f;
            float windup = AttackWindup(a == Attack.Estornudo ? "estornudo" : a == Attack.Nube ? "nube" : a == Attack.Granulos ? "granulos" : "polen", Tuning.windup);
            attackWindup = windup;
            if (a != Attack.Polen) sfx.Charge(a == Attack.Estornudo ? "CargaEstornudo" : a == Attack.Nube ? "CargaNube" : "CargaGranulos", windup, 0.9f);
            switch (a)
            {
                case Attack.Estornudo:
                    warning = Telegraph.Mark(transform, new Vector2(0f, 3.6f), windup, StatusColors.Warning, "!");
                    break;
                case Attack.Nube:
                    if (PlayerAlive) warning = Telegraph.Circle(player.Motor.Center, 1.6f, windup, StatusColors.Irritation);
                    break;
                case Attack.Granulos:
                    warning = Telegraph.Circle((Vector2)transform.position + Vector2.up * 1.6f, 2.2f, windup, new Color(0.7f, 0.3f, 0.7f));
                    break;
                case Attack.Polen:
                    break;
            }
            Own(warning != null ? warning.gameObject : null);
        }

        private void RunAttack(float dt)
        {
            attackTime += dt;
            switch (current)
            {
                case Attack.Estornudo:
                    if (attackStep == 0 && attackTime >= attackWindup) { Sneeze(); attackStep = 1; attackTime = 0f; }
                    else if (attackStep == 1 && attackTime >= Tuning.recovery) attacking = false;
                    break;
                case Attack.Nube:
                    if (attackStep == 0 && attackTime >= attackWindup) { HistamineClouds(AttackCount("nube", 2)); attackStep = 1; attackTime = 0f; }
                    else if (attackStep == 1 && attackTime >= Tuning.recovery) attacking = false;
                    break;
                case Attack.Granulos:
                    if (attackStep == 0 && attackTime >= attackWindup) { GranuleBurst(AttackCount("granulos", 8)); attackStep = 1; attackTime = 0f; }
                    else if (attackStep == 1 && attackTime >= Tuning.recovery) attacking = false;
                    break;
                case Attack.Polen:
                    SpawnPollenWave(AttackCount("polen", 6));
                    attacking = false;
                    break;
            }
        }

        // ---------------------------------------------------------------- ataques

        private void Sneeze()
        {
            Vector2 c = (Vector2)transform.position + Vector2.up * 1.8f;
            float dir = PlayerAlive ? Mathf.Sign(player.Position.x - transform.position.x) : 1f;
            sfx.Play("Estornuda", c);
            ScreenFeedback.Blast(0.35f);
            PushWave.Spawn(transform.position.x + dir * 1.8f, floorY, dir, 9f, 1.2f, AttackDamage("estornudo", 9f), new Color(1f, 0.8f, 0.9f), 0.25f, 9f);
            if (PlayerAlive && Mathf.Abs(player.Position.x - transform.position.x) < 9f)
                PlayerPush.Apply(player, new Vector2(dir * 11f, 2f), 0.45f);
            for (int i = -1; i <= 1; i++)
            {
                Vector2 v = new Vector2(dir * 8f, 3f + i * 2.2f);
                Own(PathogenShot.Fire(c, v, AttackDamage("estornudo", 9f) * 0.6f, new Color(0.85f, 0.95f, 0.8f), 0.32f, 9f, 3f).Sound(Bank, "Gota_Cae").gameObject);
            }
        }

        private void HistamineClouds(int count)
        {
            if (!PlayerAlive) return;
            float life = profile != null ? Tuning.effectDuration : 4.5f;
            sfx.Play("Nube", player.Position, 0.85f);
            for (int i = 0; i < count; i++)
            {
                if (HazardCloud.Count("histamina", this) >= 4) break;
                Vector2 at = player.Motor.Center + new Vector2((i - (count - 1) * 0.5f) * 2.4f, 0.3f);
                at.x = ClampArena(at.x);
                HazardCloud cloud = HazardCloud.Spawn("histamina", HazardCloud.Shape.Cloud, at, new Vector2(1.5f, 1.1f),
                    new Color(1f, 0.55f, 0.75f), AttackDamage("nube", 4f), 0.72f, life, this);
                Own(cloud.gameObject);
            }
            SayOnce("comezon", "¡Nube de HISTAMINA! Da comezón: te frena y te lastima poco a poco. El antihistamínico la deshace.");
        }

        private void GranuleBurst(int count)
        {
            Vector2 c = (Vector2)transform.position + Vector2.up * 1.6f;
            sfx.Play("Granulos", c, 0.95f, count > 8 ? 1.08f : 1f);
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.Lerp(15f, 165f, count == 1 ? 0.5f : i / (float)(count - 1)) * Mathf.Deg2Rad;
                Vector2 v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 7.5f;
                Own(PathogenShot.Fire(c, v, AttackDamage("granulos", 7f), new Color(0.65f, 0.25f, 0.65f), 0.3f, 10f, 3.5f).Sound(Bank, "Granulo_Choca").gameObject);
            }
            // Onda de histamina: empuja (no daña).
            Own(RadialWave.Spawn(c, 8f, 7f, 0f, new Color(1f, 0.6f, 0.8f), 9f).gameObject);
        }

        /// <summary>Umbral cruzado (sin antihistamínico): descarga de gránulos inmediata.</summary>
        private void OnThreshold(int index)
        {
            if (stage != Stage.Fight || calmed) return;
            ShowReleaseBanner();
            GranuleBurst(4 + index * 2);
            if (PlayerAlive && index >= 1) HistamineClouds(1);
        }

        private static void ShowReleaseBanner() => Flight.SpeedBanner.Show("¡DESCARGA DE HISTAMINA!", StatusColors.Irritation, 1f);

        private void SpawnPollenWave(int count)
        {
            InteractionRule rule = EnemyInteractionSettings.Get(InteractionKind.MastocitoPolen);
            int cap = Mathf.Max(1, rule.maxEntities);
            if (PollenAlive < cap) sfx.Play("Polen", 0.6f);
            Vector2 target = (Vector2)transform.position + Vector2.up * 1.6f;
            for (int i = 0; i < count && PollenAlive < cap; i++)
            {
                bool left = i % 2 == 0;
                float x = left ? arenaFrom + 1f : arenaTo - 1f;
                Vector2 at = new Vector2(x, floorY + 5.5f + (i % 3) * 0.9f);
                PollenGrain g = PollenGrain.Spawn(at, target, 1.8f + 0.2f * i, 1.4f);
                g.Arrived += OnPollenArrived;
                g.Removed += OnPollenRemoved;
                pollen.Add(g);
                Own(g.gameObject);
            }
        }

        private void OnPollenArrived(PollenGrain g)
        {
            if (calmed || stage != Stage.Fight) return;
            meter.Add(pollenArrival * EnemyInteractionSettings.Get(InteractionKind.MastocitoPolen).strength);
            sfx.Play("Comezon", 0.7f, 0.85f + 0.4f * meter.Normalized);   // más agudo entre más irritado
            ParticleFX.Play(ParticleFX.Kind.Sparkle, (Vector2)transform.position + Vector2.up * 1.6f, StatusColors.Irritation, 8);
        }

        private void OnPollenRemoved(PollenGrain g, bool aspirated)
        {
            if (calmed || stage != Stage.Fight) return;
            meter.Relieve(pollenRelief);
            SayOnce("aspirar", aspirated ? "¡Bien! Aspiraste el polen: sin polen el mastocito se va calmando." : "¡Bien! Sin polen el mastocito se va calmando.");
        }

        // ---------------------------------------------------------------- golpes y medicamentos

        protected override void OnBossHit(DamageInfo info, HitResult result)
        {
            if (stage != Stage.Fight || calmed || info.sourceTeam != Team.Player) return;
            MedicationEffect r = ResponseTo(info);
            bool antihistamine = r != null && r.response == MedicationResponse.DisableEffects;
            if (antihistamine)
            {
                bool calmedNow = !meter.Blocked;   // cada cápsula alarga el alivio, pero solo suena cuando empieza
                meter.Block(r.duration > 0f ? r.duration : Tuning.effectDuration);
                int cleared = HazardCloud.ClearTagged("histamina", transform.position, 0f);
                if (calmedNow) sfx.Play("Alivio", 0.8f);
                if (info.fromBomb) ClearPollen(true);
                ParticleFX.Play(ParticleFX.Kind.Sparkle, (Vector2)transform.position + Vector2.up * 1.6f, StatusColors.Blocked, 14);
                SayOnce("antihistaminico", "¡ANTIHISTAMÍNICO! Bloquea los receptores de la histamina: por un rato no salen descargas ni nubes, y se calma más rápido." +
                    (cleared > 0 ? " Además deshizo la comezón." : ""));
                return;
            }
            meter.Add(info.fromBomb ? hitBomb : info.kind == DamageKind.Melee ? hitMelee : hitShot);
            if (Time.time >= nextIrrita)   // con disparos seguidos no se queja en cada uno
            {
                nextIrrita = Time.time + 0.9f;
                sfx.Play("Irrita", 0.6f, 0.85f + 0.4f * meter.Normalized);
            }
            SayOnce("golpes", "¡No lo golpees a lo loco! Es TU célula: pegarle solo la IRRITA más. Quítale el polen y usa el antihistamínico.");
        }

        private void ClearPollen(bool relieve)
        {
            foreach (PollenGrain g in pollen)
            {
                if (g == null) continue;
                if (relieve) meter.Relieve(pollenRelief * 0.5f);
                Destroy(g.gameObject);
            }
            pollen.Clear();
        }

        private void Calm()
        {
            if (calmed) return;
            calmed = true;
            HealthAtCalm = health.Health01;
            attacking = false;
            if (warning != null) warning.Cancel();
            ClearPollen(false);
            HazardCloud.ClearTagged("histamina", transform.position, 0f);
            Say(profile != null && !string.IsNullOrEmpty(profile.lesson) ? profile.lesson :
                "El mastocito se calmó. En la vida real los antihistamínicos alivian la alergia; evitar el alérgeno (el polen) es lo que más ayuda.");
            health.Kill();   // termina el encuentro (calmado, no vencido a golpes)
        }

        protected override void DefeatUpdate(float k)
        {
            // Se calma: pierde el color encendido, guarda los gránulos y se queda quieto (no explota).
            if (body == null) return;
            Color calm = new Color(0.65f, 0.78f, 0.95f);
            if (bodyFill != null) bodyFill.color = Color.Lerp(bodyFill.color, calm, k);
            if (granuleRoot != null) granuleRoot.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, k);
            body.localScale = Vector3.Lerp(body.localScale, Vector3.one * 0.92f, k);
        }

        protected override void OnResetFight()
        {
            base.OnResetFight();
            ClearPollen(false);
            HazardCloud.ClearTagged("histamina", transform.position, 0f);
            meter.Reset(startIrritation);
            attacking = false;
            calmed = false;
            HealthAtCalm = -1f;
        }

        protected override void OnDefeated()
        {
            base.OnDefeated();
            ClearPollen(false);
        }
    }
}
