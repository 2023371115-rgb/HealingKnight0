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
    /// R-02 S. AUREUS CON COAGULASA (élite de la Nariz). La coagulasa convierte el fibrinógeno de la sangre en FIBRINA
    /// y la bacteria se envuelve en un coágulo que la esconde de las defensas.
    ///  - CUBIERTA DE FIBRINA con su propia barra (ArmorPool): absorbe el daño; las BOMBAS la rompen; si no la
    ///    interrumpes se rehace sola. El ANTIBIÓTICO le hace daño a la bacteria (de verdad, con la cubierta rota).
    ///  - Ataques: embestida encapsulada, coágulo rodante, fragmentación de fibrina (al romperse la cubierta) y
    ///    refugio defensivo (se rehace rápido y levanta muros de fibrina; se interrumpe con una bomba o 3 golpes).
    ///  - Interacción AureusFibrina: cubre a los S. aureus comunes cercanos (reciben la mitad de daño un rato).
    /// </summary>
    public class CoagulaseAbility : EliteAbility
    {
        private enum Act { Normal, ChargeWindup, Charging, Recover, Refuge }
        private enum Attack { Embestida, Coagulo, Refugio }

        private ArmorPool armor;
        private bool bombAbsorbed;   // la bomba de este golpe ya pasó por la cubierta en DamageScale
        private Act act;
        private float actTime, chargeDir, coatTimer = 3f;
        private int refugeHits;
        private AttackScheduler scheduler;
        private Transform shell;
        private SpriteRenderer shellFill;
        private readonly List<DestructibleStructure> walls = new List<DestructibleStructure>();

        public ArmorPool Armor => armor;
        public int WallsAlive { get { walls.RemoveAll(w => w == null); return walls.Count; } }
        public override string StateName => act + (armor != null && armor.Broken ? " (sin cubierta)" : "");

        private static readonly Color Fibrin = new Color(0.96f, 0.9f, 0.72f);

        public override void Begin()
        {
            float hp = Tuning.resistance;
            armor = new ArmorPool(hp, 4f, hp * 0.12f, 6f) { BombMultiplier = 4f, Passthrough = 0.1f, RestoreFraction = 0.35f };
            armor.Broke += OnArmorBroke;
            armor.Restored += () => SayOnce("rehecha", "¡La cubierta de fibrina se REHIZO! Si lo dejas en paz se vuelve a envolver: no le des tiempo.");
            scheduler = NewScheduler(2f);
            scheduler.Add((int)Attack.Embestida, 1.2f, AttackCooldown("embestida", 4f));
            scheduler.Add((int)Attack.Coagulo, 1f, AttackCooldown("coagulo", 5f));
            scheduler.Add((int)Attack.Refugio, 0.9f, AttackCooldown("refugio", 9f), () => armor.Normalized < 0.55f);
            BuildShell();
        }

        private void BuildShell()
        {
            shell = new GameObject("CubiertaFibrina").transform;
            shell.SetParent(transform, false);
            shell.localPosition = new Vector3(0f, Host.BodyCenterY, 0f);
            float s = Mathf.Max(1.6f, Host.BodyWidth * 1.25f);
            Sprite custom = profile != null ? profile.visual.shieldSprite : null;
            if (custom != null) shellFill = CodeSprites.AddArt(shell, custom, s, 9, Vector2.zero);
            else
            {
                shellFill = CodeSprites.Add(shell, CodeSprites.Circle, new Color(Fibrin.r, Fibrin.g, Fibrin.b, 0.45f), 9, Vector2.zero, Vector2.one * s, "Coagulo");
                for (int i = 0; i < 6; i++)
                {
                    SpriteRenderer strand = CodeSprites.Add(shell, CodeSprites.Square, new Color(0.85f, 0.75f, 0.5f, 0.8f), 10, Vector2.zero, new Vector2(s * 0.95f, 0.07f), "Hebra" + i);
                    strand.transform.localRotation = Quaternion.Euler(0f, 0f, i * 30f);
                }
            }
        }

        public override float DamageScale(DamageInfo info)
        {
            if (armor == null) return 1f;
            if (armor.Broken) return 1.2f;   // sin cubierta queda expuesta
            bombAbsorbed = info.fromBomb;
            float through = armor.Absorb(info.amount, info.fromBomb);
            return info.amount > 0f ? Mathf.Clamp01(through / info.amount) : 0f;
        }

        protected override void OnHit(DamageInfo info, HitResult result)
        {
            bool alreadyAbsorbed = bombAbsorbed;
            bombAbsorbed = false;
            if (info.sourceTeam != Team.Player || armor == null) return;
            armor.Interrupt();
            // Las bombas rompen cubiertas aunque el medicamento no le sirva a la bacteria
            // (si DamageScale ya la descontó, no se cuenta dos veces).
            if (!alreadyAbsorbed && result.outcome == HitOutcome.Resisted && info.fromBomb && !armor.Broken) armor.Absorb(info.amount, true);
            if (act == Act.Refuge)
            {
                refugeHits++;
                if (info.fromBomb || refugeHits >= 3) EndRefuge(true);
            }
            if (!armor.Broken && result.outcome != HitOutcome.Ignored)
                SayOnce("cubierta", "La cubierta de FIBRINA se traga el daño. ¡Las BOMBAS la rompen! Luego el ANTIBIÓTICO le pega a la bacteria.");
        }

        public override void Tick(float dt)
        {
            if (!Alive) return;
            armor.Tick(dt, act == Act.Refuge);
            UpdateShellVisual();
            Meters.SetBar("fibrina", armor.Normalized, StatusColors.Armor, !armor.Broken || armor.Regenerating);
            Meters.SetIcon("regen", armor.Regenerating, StatusColors.Infection, "+");
            Meters.SetIcon("vulnerable", armor.Broken && !armor.Regenerating, StatusColors.Vulnerable, "!");
            CoatNeighbours(dt);
            actTime += dt;

            switch (act)
            {
                case Act.Normal:
                    Host.SetBrainActive(true);
                    scheduler.Tick(dt);
                    if (!scheduler.Ready || !PlayerAlive) break;
                    int id = scheduler.Pick();
                    if (id == (int)Attack.Embestida) StartCharge();
                    else if (id == (int)Attack.Coagulo) RollClot();
                    else if (id == (int)Attack.Refugio) StartRefuge();
                    break;
                case Act.ChargeWindup:
                    if (Host.VisualRoot != null) Host.VisualRoot.localPosition = new Vector3(Mathf.Sin(actTime * 60f) * 0.06f, 0f, 0f);
                    if (actTime >= AttackWindup("embestida", Tuning.windup)) { act = Act.Charging; actTime = 0f; Sfx.EffectAt("Jugador_Dash", transform.position, 0.6f); }
                    break;
                case Act.Charging:
                    UpdateCharge();
                    break;
                case Act.Recover:
                    if (actTime >= Tuning.recovery) { act = Act.Normal; actTime = 0f; }
                    break;
                case Act.Refuge:
                    if (actTime >= AttackWindup("refugio", 2.6f) || armor.Normalized >= 0.999f) EndRefuge(false);
                    break;
            }
        }

        private void UpdateShellVisual()
        {
            if (shell == null) return;
            bool on = !armor.Broken;
            float k = armor.Normalized;
            shell.gameObject.SetActive(on || armor.Regenerating);
            float s = 0.75f + 0.25f * k;
            shell.localScale = new Vector3(s, s, 1f);
            if (shellFill != null)
            {
                Color c = shellFill.color;
                shellFill.color = new Color(c.r, c.g, c.b, on ? 0.25f + 0.35f * k : 0.15f);
            }
            shell.Rotate(0f, 0f, (act == Act.Refuge ? 120f : 20f) * Time.deltaTime);
        }

        // ---------------------------------------------------------------- ataques

        private void StartCharge()
        {
            Host.SetBrainActive(false);
            act = Act.ChargeWindup;
            actTime = 0f;
            chargeDir = Mathf.Sign(PlayerX - transform.position.x);
            if (chargeDir == 0f) chargeDir = 1f;
            float windup = AttackWindup("embestida", Tuning.windup);
            Vector2 from = Center, to = new Vector2(Host.ClampToArena(transform.position.x + chargeDir * 9f), Center.y);
            Own(Telegraph.Line(from, to, 0.5f, windup, StatusColors.Warning));
        }

        private void UpdateCharge()
        {
            float speed = 11f * Tuning.speedMultiplier;
            if (Motor != null) Motor.SetHorizontalVelocity(chargeDir * speed);
            else transform.position += new Vector3(chargeDir * speed * Time.deltaTime, 0f, 0f);
            float dmg = AttackDamage("embestida", Tuning.damage) * (armor.Broken ? 1f : 1.3f);
            if (HurtPlayer(Center, 0.9f, dmg, 8f)) EndCharge();
            float x = transform.position.x;
            bool atEdge = Host.HasLeashArea && (x <= Host.LeashFrom + 0.8f || x >= Host.LeashTo - 0.8f);
            if (actTime >= 0.9f || atEdge || (Motor != null && !Motor.HasGroundAhead(0.8f))) EndCharge();
        }

        private void EndCharge()
        {
            if (Motor != null) Motor.SetHorizontalVelocity(0f);
            if (Host.VisualRoot != null) Host.VisualRoot.localPosition = Vector3.zero;
            act = Act.Recover;
            actTime = 0f;
        }

        private void RollClot()
        {
            float dir = Mathf.Sign(PlayerX - transform.position.x);
            Vector2 from = new Vector2(transform.position.x + dir * 1f, GroundY + 0.4f);
            PathogenShot clot = PathogenShot.Fire(from, new Vector2(dir * 6.5f * Tuning.speedMultiplier, 0f), AttackDamage("coagulo", 9f), Fibrin, 0.75f, 0f, 3.5f,
                profile != null ? profile.visual.projectileSprite : null).Shootable(3f);
            Own(clot);
            Sfx.EffectAt("Moco_Dispara", from, 0.5f);
            SayOnce("coagulo", "¡Un COÁGULO de fibrina rodando! Rómpelo a disparos o sáltalo.");
        }

        private void StartRefuge()
        {
            Host.SetBrainActive(false);
            act = Act.Refuge;
            actTime = 0f;
            refugeHits = 0;
            Sfx.EffectAt("Coagulo_Disuelve", transform.position, 0.5f);
            Own(Telegraph.Mark(transform, new Vector2(0f, Host.BarTop + 0.9f), 1f, StatusColors.Infection, "+"));
            InteractionRule rule = EnemyInteractionSettings.Get(InteractionKind.AureusFibrina);
            if (rule.enabled)
                for (int side = -1; side <= 1; side += 2)
                {
                    if (WallsAlive >= 2) break;
                    Vector2 at = new Vector2(Host.ClampToArena(transform.position.x + side * 1.9f, 0.5f), GroundY + 1.1f);
                    DestructibleStructure wall = DestructibleStructure.Create("MuroFibrina", at, new Vector2(0.7f, 2.2f), 18f, Fibrin, true, false,
                        "fibrina", this, profile != null ? profile.visual.structureSprite : null);
                    wall.SetBombMultiplier(4f);
                    walls.Add(wall);
                    Own(wall);
                }
            SayOnce("refugio", "¡Se REFUGIA y rehace su cubierta! Interrúmpelo: una BOMBA o tres golpes seguidos.");
        }

        private void EndRefuge(bool interrupted)
        {
            if (act != Act.Refuge) return;
            act = Act.Recover;
            actTime = 0f;
            if (interrupted)
            {
                armor.Interrupt();
                ParticleFX.Play(ParticleFX.Kind.Burst, Center, Fibrin, 10);
                SayOnce("interrumpido", "¡Interrumpiste su refugio!");
            }
        }

        private void OnArmorBroke()
        {
            // Fragmentación de fibrina: la cubierta revienta en pedazos.
            int n = AttackCount("fragmentacion", 6);
            for (int i = 0; i < n; i++)
            {
                float a = (20f + i * (140f / Mathf.Max(1, n - 1))) * Mathf.Deg2Rad;
                Own(PathogenShot.Fire(Center, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 7f, AttackDamage("fragmentacion", 6f), Fibrin, 0.28f, 9f, 3f));
            }
            ParticleFX.Play(ParticleFX.Kind.Explosion, Center, Fibrin, 14);
            Sfx.EffectAt("Escudo_Rompe", Center, 0.8f);
            SayOnce("rota", "¡Rompiste la cubierta de fibrina! Ahora el ANTIBIÓTICO le hace daño de verdad.");
        }

        /// <summary>Interacción: cubre de fibrina a los S. aureus comunes cercanos (con tope).</summary>
        private void CoatNeighbours(float dt)
        {
            coatTimer -= dt;
            if (coatTimer > 0f) return;
            coatTimer = 8f;
            InteractionRule rule = EnemyInteractionSettings.Get(InteractionKind.AureusFibrina);
            if (!rule.enabled) return;
            foreach (EnemyHealth e in EnemyHealth.Active)
            {
                if (FibrinCoat.CountFrom(this) >= rule.maxEntities) break;
                if (e == null || e == Health || !e.IsAlive || e.Data == null || e.GetComponent<EliteEnemy>() != null) continue;
                if (!e.Data.name.Contains("SAureus")) continue;
                if (Vector2.Distance(e.transform.position, transform.position) > rule.radius) continue;
                FibrinCoat.Apply(e, this, Mathf.Clamp(rule.strength, 0.1f, 1f), 7f);
            }
        }

        protected override void OnDied()
        {
            foreach (DestructibleStructure w in walls) if (w != null) w.Break();
            walls.Clear();
            Say(profile != null ? profile.lesson : null);
        }

        protected override void OnCleanup()
        {
            FibrinCoat.RemoveFrom(this);
            if (Motor != null) Motor.SetHorizontalVelocity(0f);
        }
    }
}
