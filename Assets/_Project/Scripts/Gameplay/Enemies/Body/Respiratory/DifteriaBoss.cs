using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Enemies.Rules;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// R-03 DIFTERIA (minijefe de la Tráquea). Corynebacterium diphtheriae arma una PSEUDOMEMBRANA gris que va
    /// cerrando la vía aérea, y su TOXINA viaja por la sangre.
    ///  - FOCOS de membrana (placas destructibles en piso, techo y paredes): mientras vivan, la membrana crece
    ///    (MembraneGrowth) y el espacio se ACHICA: las paredes se cierran y el techo baja. Al romperlos, retrocede y el
    ///    escenario recupera espacio.
    ///  - TOXINA: te frena y te interrumpe una habilidad un rato.
    ///  - Fases: COLONIZACIÓN (focos y fragmentos), OBSTRUCCIÓN (más focos, techo bajando, toxina), CRISIS (todo más
    ///    rápido y nubes de toxina).
    ///  - Contras: romper los focos, ANTIBIÓTICO a la bacteria y la ANTITOXINA (intervención aparte: neutraliza la
    ///    toxina que circula, no mata a la bacteria). La vacuna DPT la previene.
    /// </summary>
    public class DifteriaBoss : ProfiledMiniBoss
    {
        /// <summary>Carpeta de sus sonidos (Audio/Resources/SFX): membrana gris como cuero que cruje, se cierra y se desgarra.</summary>
        private const string Bank = "Jefe_Difteria";
        protected override string SoundBank => Bank;

        private enum Attack { Fragmentos, Foco, Toxina, Nube }

        [Header("Membrana")]
        [SerializeField] private float ceilingHeight = 7.2f;
        [Tooltip("Cuánto se cierra cada pared con la membrana completa (fracción del ancho de la arena).")]
        [SerializeField] private float maxSideClose = 0.26f;
        [SerializeField] private float maxCeilingDrop = 3f;
        [SerializeField] private float focusHealth = 22f;
        [SerializeField] private float antitoxinEvery = 14f;

        private readonly MembraneGrowth growth = new MembraneGrowth();
        private readonly List<DestructibleStructure> foci = new List<DestructibleStructure>();
        private Transform body, leftWall, rightWall, ceiling;
        private SpriteRenderer bodyFill;
        private AttackScheduler scheduler;
        private Attack current;
        private bool attacking;
        private float attackTime, attackWindup, antitoxinTimer, ceilingHurtCooldown;
        private Vector2 pendingFocus;
        private TreatmentPickup antitoxin;

        public MembraneGrowth Growth => growth;
        public int FociAlive { get { foci.RemoveAll(f => f == null || !f.IsAlive); return foci.Count; } }
        public float LeftClose => (arenaTo - arenaFrom) * maxSideClose * growth.Coverage;
        public float RightClose => LeftClose;
        public float CeilingBottom => floorY + ceilingHeight - maxCeilingDrop * growth.Coverage;

        public override string StateName =>
            stage == Stage.Waiting ? "Esperando" : stage == Stage.Intro ? "Presentación" : stage == Stage.Dead ? "Vencida" :
            (phase == 1 ? "Colonización" : phase == 2 ? "Obstrucción" : "Crisis") + (attacking ? ":" + current : "");

        public override bool MeterVisible => stage == Stage.Fight && growth.Coverage > 0.02f;
        public override float Meter01 => growth.Coverage;
        public override string MeterLabel => "MEMBRANA";
        public override Color MeterColor => new Color(0.72f, 0.72f, 0.7f);

        private int FocusCap => phase == 1 ? 3 : phase == 2 ? 5 : 6;
        private static readonly Color Membrane = new Color(0.66f, 0.66f, 0.64f);
        private static readonly Color ToxinColor = new Color(1f, 0.6f, 0.15f);

        protected override int ComputePhase() => health.Health01 > 0.66f ? 1 : health.Health01 > 0.33f ? 2 : 3;
        protected override string PhaseBanner(int newPhase) => newPhase == 2 ? "¡OBSTRUCCIÓN!" : newPhase == 3 ? "¡CRISIS!" : null;

        protected override void Awake()
        {
            base.Awake();
            health.DamageScale = Protection;
        }

        // ---------------------------------------------------------------- arte provisional

        protected override void BuildArt()
        {
            Color c = profile != null ? profile.visual.color : new Color(0.55f, 0.5f, 0.75f);
            body = new GameObject("Colonia").transform;
            body.SetParent(art, false);
            body.localPosition = new Vector3(0f, 1.2f, 0f);
            Sprite custom = profile != null ? profile.visual.bodySprite : null;
            if (custom != null) CodeSprites.AddArt(body, custom, 3f, 10, Vector2.zero);
            CodeSprites.Add(body, CodeSprites.Glow, new Color(c.r, c.g, c.b, 0.3f), 8, Vector2.zero, new Vector2(4f, 3f), "Aura");
            bodyFill = CodeSprites.Add(body, CodeSprites.Circle, Color.Lerp(c, Membrane, 0.4f), 9, Vector2.zero, new Vector2(2.6f, 1.9f), "Base");
            // Bacilos en "letras chinas" (así se agrupan los corinebacterios al microscopio).
            for (int i = 0; i < 7; i++)
            {
                SpriteRenderer rod = CodeSprites.Add(body, CodeSprites.Capsule, c, 11, new Vector2(-1f + i * 0.33f, Mathf.Sin(i * 1.7f) * 0.35f), new Vector2(0.95f, 0.32f), "Bacilo" + i);
                rod.transform.localRotation = Quaternion.Euler(0f, 0f, i * 37f % 140f - 70f);
            }
            CodeSprites.Add(body, CodeSprites.Circle, Color.white, 13, new Vector2(0.5f, 0.35f), Vector2.one * 0.36f, "Ojo1");
            CodeSprites.Add(body, CodeSprites.Circle, Color.black, 14, new Vector2(0.55f, 0.33f), Vector2.one * 0.16f, "Pupila1");
            hurtbox.SetBox(new Vector2(0f, 1.2f), new Vector2(2.6f, 2f));
            health.SetFlashRenderers(bodyFill);
        }

        private void BuildMembraneArt()
        {
            if (leftWall != null) return;
            leftWall = CodeSprites.Add(transform, CodeSprites.Square, new Color(Membrane.r, Membrane.g, Membrane.b, 0.92f), 30, Vector2.zero, Vector2.one, "MembranaIzq").transform;
            rightWall = CodeSprites.Add(transform, CodeSprites.Square, new Color(Membrane.r, Membrane.g, Membrane.b, 0.92f), 30, Vector2.zero, Vector2.one, "MembranaDer").transform;
            ceiling = CodeSprites.Add(transform, CodeSprites.Square, new Color(Membrane.r * 0.9f, Membrane.g * 0.9f, Membrane.b * 0.9f, 0.92f), 30, Vector2.zero, Vector2.one, "MembranaTecho").transform;
            ApplyMembrane(false);
        }

        /// <summary>
        /// La membrana en el mundo: paredes que se cierran y techo que baja. Con 'lockArea' además achica de verdad el
        /// espacio por donde se puede caminar (solo durante la pelea).
        /// </summary>
        private void ApplyMembrane(bool lockArea)
        {
            if (leftWall == null) return;
            float close = LeftClose, height = ceilingHeight + 1f;
            leftWall.position = new Vector3(arenaFrom + close * 0.5f, floorY + height * 0.5f, 0f);
            leftWall.localScale = new Vector3(Mathf.Max(0.001f, close), height, 1f);
            rightWall.position = new Vector3(arenaTo - close * 0.5f, floorY + height * 0.5f, 0f);
            rightWall.localScale = new Vector3(Mathf.Max(0.001f, close), height, 1f);
            float drop = maxCeilingDrop * growth.Coverage;
            ceiling.position = new Vector3((arenaFrom + arenaTo) * 0.5f, floorY + ceilingHeight - drop * 0.5f, 0f);
            ceiling.localScale = new Vector3(arenaTo - arenaFrom, Mathf.Max(0.001f, drop), 1f);
            leftWall.gameObject.SetActive(close > 0.02f);
            rightWall.gameObject.SetActive(close > 0.02f);
            ceiling.gameObject.SetActive(drop > 0.02f);
            if (lockArea && stage == Stage.Fight) WalkableArea.Lock(arenaFrom + close, arenaTo - close);
        }

        protected override void Animate(float dt)
        {
            if (body == null) return;
            body.localScale = new Vector3(1f + Mathf.Sin(age * 2.6f) * 0.04f, 1f - Mathf.Sin(age * 2.6f) * 0.04f, 1f);
        }

        // ---------------------------------------------------------------- pelea

        protected override void OnFightStart()
        {
            growth.Reset();
            growth.GrowPerFocusPerSecond = 0.018f;
            growth.CapPerFocus = 0.2f;
            growth.RecedePerSecond = 0.14f;
            growth.RateMultiplier = 1f;
            BuildMembraneArt();
            scheduler = NewScheduler(1.2f);
            scheduler.Add((int)Attack.Fragmentos, 1f, AttackCooldown("fragmentos", 3.5f));
            scheduler.Add((int)Attack.Foco, 1.2f, AttackCooldown("foco", 6f), () => FociAlive < FocusCap);
            scheduler.Add((int)Attack.Toxina, 1f, AttackCooldown("toxina", 5f), () => phase >= 2);
            scheduler.Add((int)Attack.Nube, 0.8f, AttackCooldown("nube", 7f), () => phase >= 3);
            antitoxinTimer = 4f;
            SpawnFocus(new Vector2(arenaFrom + 2.5f, floorY + 0.5f));
            SpawnFocus(new Vector2(arenaTo - 2.5f, floorY + ceilingHeight - 0.6f));
        }

        protected override void OnPhaseChanged(int newPhase)
        {
            growth.RateMultiplier = newPhase == 1 ? 1f : newPhase == 2 ? 1.6f : 2.2f;
            if (newPhase == 2)
                SayOnce("toxina", "¡OBSTRUCCIÓN! Su TOXINA viaja por la sangre: te frena y te traba una habilidad. Busca la ANTITOXINA.");
            if (newPhase == 3)
                SayOnce("crisis", "¡CRISIS! La membrana crece rapidísimo: rompe los focos o te quedas sin aire.");
        }

        protected override void Fight(float dt)
        {
            growth.Tick(dt, FociAlive);
            ApplyMembrane(true);
            if (FociAlive > 0) sfx.Idle("Membrana_Cruje", 2.4f, 4.4f, 0.35f + 0.5f * growth.Coverage);   // se oye que se está cerrando
            CeilingContact(dt);
            ContactDamage((Vector2)transform.position + Vector2.up * 1.2f, 1.2f, AttackDamage("contacto", 8f));
            meters.SetIcon("protegida", FociAlive >= 3, StatusColors.Armor, "M");
            if (phase >= 2) AntitoxinSupply(dt);
            // Se mueve despacio dentro del espacio que queda.
            float target = Mathf.Clamp(ArenaMid + Mathf.Sin(age * 0.5f) * 3f, arenaFrom + LeftClose + 2f, arenaTo - RightClose - 2f);
            transform.position = new Vector3(Mathf.MoveTowards(transform.position.x, target, dt * 1.2f), floorY, 0f);

            if (attacking) { RunAttack(dt); return; }
            scheduler.Tick(dt);
            if (!scheduler.Ready) return;
            int id = scheduler.Pick(phase == 3 ? 0.7f : 1f);
            if (id >= 0) StartAttack((Attack)id);
        }

        private float Protection(DamageInfo info) => FociAlive >= 3 ? 0.5f : 1f;   // la membrana gruesa la protege

        private void CeilingContact(float dt)
        {
            ceilingHurtCooldown -= dt;
            if (!PlayerAlive || ceilingHurtCooldown > 0f || growth.Coverage < 0.05f) return;
            if (player.Motor.Center.y + 0.7f < CeilingBottom) return;
            ceilingHurtCooldown = 1f;
            HurtPlayer(new Vector2(player.Motor.Center.x, CeilingBottom), 0.8f, AttackDamage("membrana", 6f), 4f);
            SayOnce("techo", "¡El techo de membrana baja! Rompe los focos para que retroceda.");
        }

        private void AntitoxinSupply(float dt)
        {
            antitoxinTimer -= dt;
            if (antitoxinTimer > 0f || antitoxin != null) return;
            antitoxinTimer = antitoxinEvery;
            float x = Random.Range(arenaFrom + LeftClose + 1.5f, arenaTo - RightClose - 1.5f);
            antitoxin = TreatmentPickup.Spawn(TreatmentPickup.Kind.Antitoxina, new Vector2(x, floorY + 1.2f), 8f, 12f);
            Own(antitoxin.gameObject);
        }

        private void StartAttack(Attack a)
        {
            current = a;
            attacking = true;
            attackTime = 0f;
            attackWindup = AttackWindup(a == Attack.Fragmentos ? "fragmentos" : a == Attack.Foco ? "foco" : a == Attack.Toxina ? "toxina" : "nube", Tuning.windup);
            sfx.Charge(a == Attack.Fragmentos ? "CargaFragmentos" : a == Attack.Foco ? "CargaFoco" : "CargaToxina", attackWindup, 0.85f);
            switch (a)
            {
                case Attack.Foco:
                    pendingFocus = PickFocusSpot();
                    Own(Telegraph.Circle(pendingFocus, 0.9f, attackWindup, Membrane).gameObject);
                    break;
                case Attack.Nube:
                    if (PlayerAlive) Own(Telegraph.Circle(player.Motor.Center, 1.8f, attackWindup, ToxinColor).gameObject);
                    break;
                default:
                    Own(Telegraph.Mark(transform, new Vector2(0f, 2.8f), attackWindup, a == Attack.Toxina ? ToxinColor : StatusColors.Warning, "!").gameObject);
                    break;
            }
        }

        private void RunAttack(float dt)
        {
            attackTime += dt;
            if (attackTime < attackWindup) return;
            switch (current)
            {
                case Attack.Fragmentos: ThrowFragments(AttackCount("fragmentos", phase >= 2 ? 4 : 3)); break;
                case Attack.Foco: SpawnFocus(pendingFocus); sfx.Play("Foco_Brota", pendingFocus, 0.9f); break;
                case Attack.Toxina: ThrowToxin(AttackCount("toxina", phase >= 3 ? 3 : 2)); break;
                case Attack.Nube: ToxinCloud(); break;
            }
            attacking = false;
            scheduler.Delay(Tuning.recovery);
        }

        // ---------------------------------------------------------------- ataques

        private Vector2 PickFocusSpot()
        {
            // Piso, techo o paredes, en el espacio que todavía queda libre.
            int where = Random.Range(0, 4);
            float l = arenaFrom + LeftClose + 0.8f, r = arenaTo - RightClose - 0.8f;
            switch (where)
            {
                case 0: return new Vector2(Random.Range(l + 1f, r - 1f), floorY + 0.5f);
                case 1: return new Vector2(Random.Range(l + 1f, r - 1f), CeilingBottom - 0.6f);
                case 2: return new Vector2(l, floorY + Random.Range(2f, ceilingHeight - 2f));
                default: return new Vector2(r, floorY + Random.Range(2f, ceilingHeight - 2f));
            }
        }

        /// <summary>Nuevo foco de membrana (placa que se rompe). Público para las pruebas.</summary>
        public DestructibleStructure SpawnFocus(Vector2 at)
        {
            if (FociAlive >= Mathf.Max(FocusCap, 2)) return null;
            DestructibleStructure f = DestructibleStructure.Create("FocoMembrana", at, new Vector2(1.3f, 0.9f), focusHealth, Membrane, true, false,
                "membrana", this, profile != null ? profile.visual.structureSprite : null);
            f.SetBombMultiplier(2.5f);
            f.Broken += _ =>
            {
                SayOnce("foco", "¡Rompiste un FOCO! La membrana retrocede y recuperas espacio.");
                sfx.Play("Foco_Rompe", at, 0.9f);
            };
            foci.Add(f);
            Own(f.gameObject);
            return f;
        }

        private void ThrowFragments(int count)
        {
            if (!PlayerAlive) return;
            Vector2 from = (Vector2)transform.position + Vector2.up * 2f;
            for (int i = 0; i < count; i++)
            {
                Vector2 target = player.Motor.Center + new Vector2((i - (count - 1) * 0.5f) * 1.6f, 0f);
                Lob.Throw(from, target, 0.9f + i * 0.08f, AttackDamage("fragmentos", 8f), Membrane, 0.42f, null).Sound(Bank, "Fragmento_Cae");
            }
            sfx.Play("Fragmentos", from, 0.9f);
        }

        private void ThrowToxin(int count)
        {
            if (!PlayerAlive) return;
            Vector2 from = (Vector2)transform.position + Vector2.up * 1.6f;
            sfx.Play("Toxina", from, 0.9f);
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = (player.Motor.Center - from).normalized;
                float a = Mathf.Atan2(dir.y, dir.x) + (i - (count - 1) * 0.5f) * 0.25f;
                PathogenShot shot = PathogenShot.Fire(from, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 7.5f, AttackDamage("toxina", 6f), ToxinColor, 0.36f);
                shot.OnHitPlayer(ApplyToxin).Sound(Bank, "Toxina_Choca");
                Own(shot.gameObject);
            }
        }

        private void ApplyToxin(PlayerController p)
        {
            if (TreatmentPickup.IsActive(TreatmentPickup.Kind.Antitoxina))
            {
                SayOnce("neutralizada", "La ANTITOXINA neutralizó la toxina: no te hizo efecto.");
                return;
            }
            float secs = Tuning.effectDuration;
            PlayerAfflictions.Apply(Affliction.Toxin, secs, this);
            p.ApplySlow(0.6f, secs);
            MotorParalysis.Apply(Random.value < 0.5f ? MotorParalysis.Ability.Dash : MotorParalysis.Ability.Shoot, Mathf.Min(2f, secs * 0.5f));
            SayOnce("toxina_hit", "¡La toxina diftérica te frena y te traba una habilidad! La ANTITOXINA la neutraliza.");
        }

        private void ToxinCloud()
        {
            if (!PlayerAlive || HazardCloud.Count("toxina", this) >= 2) return;
            HazardCloud cloud = HazardCloud.Spawn("toxina", HazardCloud.Shape.Cloud, player.Motor.Center, new Vector2(1.8f, 1.2f), ToxinColor,
                AttackDamage("nube", 4f), 0.7f, Tuning.effectDuration + 1f, this);
            cloud.WhileInside((p, dt) =>
            {
                if (!TreatmentPickup.IsActive(TreatmentPickup.Kind.Antitoxina)) PlayerAfflictions.Apply(Affliction.Toxin, 1f, this);
            });
            sfx.Play("Nube", player.Position, 0.85f);
            Own(cloud.gameObject);
        }

        // ---------------------------------------------------------------- final y reinicio

        protected override void OnDefeated()
        {
            base.OnDefeated();
            foreach (DestructibleStructure f in foci) if (f != null) f.Break();
            foci.Clear();
            growth.Reset();
            ApplyMembrane(false);
            Say(profile != null ? profile.lesson : "La difteria casi desapareció gracias a la vacuna DPT (difteria, tos ferina y tétanos).");
        }

        protected override void OnResetFight()
        {
            base.OnResetFight();
            foci.Clear();
            growth.Reset();
            attacking = false;
            antitoxin = null;
            ApplyMembrane(false);
        }
    }
}
