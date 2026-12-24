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
    /// C-04 E. COLI DE LAS FIMBRIAS (élite del Riñón). Las FIMBRIAS son pelitos con los que E. coli se pega a la pared
    /// de las vías urinarias: así la orina no se la lleva (la causa más común de infección urinaria).
    ///  - ANCLADA (alguna fimbria viva): las corrientes no la mueven y recibe menos daño.
    ///  - Las fimbrias tienen ANCLAS que se rompen a balazos. Sin anclas queda SUELTA: la corriente la arrastra (si
    ///    choca fuerte contra la pared se daña) y recibe más daño, hasta que se vuelve a pegar.
    ///  - Ataques: arrastre por fimbrias (te jala hacia ella), colonización (biopelícula en el piso), adhesión múltiple
    ///    y expansión de biopelícula.
    ///  - NODO: tomar agua ayuda a la salud urinaria, pero NO cura una infección bacteriana (eso lo trata el médico).
    /// </summary>
    public class FimbriaeAbility : EliteAbility
    {
        private enum Attack { Arrastre, Colonizar, Adhesion, Expansion }

        private sealed class Anchor
        {
            public DestructibleStructure point;
            public SpriteRenderer line;
        }

        [SerializeField] private int anchorsPerAdhesion = 3;
        [SerializeField] private float anchorReach = 4.5f;
        [SerializeField] private float anchorHealth = 10f;
        [SerializeField] private float detachedTime = 6f;
        [SerializeField] private float ceilingHeight = 6.5f;
        [SerializeField] private float dragSeconds = 1.2f;

        private readonly List<Anchor> anchors = new List<Anchor>();
        private readonly List<HazardCloud> biofilm = new List<HazardCloud>();
        private AttackScheduler scheduler;
        private Attack? pending;
        private float attackTime, detachedFor = -1f, dragLeft, lastSpeedX;
        private bool dying;

        public int AnchorsAlive { get { anchors.RemoveAll(a => a.point == null || !a.point.IsAlive); return anchors.Count; } }
        public bool Detached => AnchorsAlive == 0;
        public int BiofilmAlive { get { biofilm.RemoveAll(b => b == null || b.Fading); return biofilm.Count; } }
        public IReadOnlyList<DestructibleStructure> AnchorPoints
        {
            get { var l = new List<DestructibleStructure>(); foreach (Anchor a in anchors) if (a.point != null && a.point.IsAlive) l.Add(a.point); return l; }
        }
        public override string StateName => (pending.HasValue ? "Ataque:" + pending.Value : Detached ? "Suelta" : "Anclada") + $" ({AnchorsAlive} anclas)";

        private static readonly Color Fimbria = new Color(0.95f, 0.9f, 0.55f);
        private static readonly Color Biofilm = new Color(0.55f, 0.75f, 0.35f);

        public override void Begin()
        {
            scheduler = NewScheduler(1.6f);
            scheduler.Add((int)Attack.Arrastre, 1.1f, AttackCooldown("arrastre", 5f), () => !Detached);
            scheduler.Add((int)Attack.Colonizar, 1f, AttackCooldown("colonizacion", 5f), () => BiofilmAlive < 4);
            scheduler.Add((int)Attack.Adhesion, 0.9f, AttackCooldown("adhesion", 9f), () => AnchorsAlive < anchorsPerAdhesion);
            scheduler.Add((int)Attack.Expansion, 0.8f, AttackCooldown("expansion", 8f), () => BiofilmAlive >= 2);
            Adhere(anchorsPerAdhesion);
        }

        // ---------------------------------------------------------------- fimbrias y anclas

        /// <summary>Se pega a la pared con 'count' fimbrias (público para las pruebas).</summary>
        public void Adhere(int count)
        {
            for (int i = 0; i < count && AnchorsAlive < anchorsPerAdhesion + 1; i++)
            {
                float a = (i * 137f + Random.Range(-20f, 20f)) * Mathf.Deg2Rad;
                Vector2 spot = Center + new Vector2(Mathf.Cos(a), Mathf.Abs(Mathf.Sin(a))) * anchorReach;
                spot.x = Host.ClampToArena(spot.x, 0.6f);
                spot.y = Mathf.Clamp(spot.y, GroundY + 0.4f, GroundY + ceilingHeight - 0.4f);
                if (i == 0) spot.y = GroundY + 0.4f;   // siempre una al piso
                DestructibleStructure p = DestructibleStructure.Create("AnclaFimbria", spot, new Vector2(0.55f, 0.55f), anchorHealth, Fimbria, true, false,
                    "fimbria", this, profile != null ? profile.visual.structureSprite : null);
                p.SetBombMultiplier(3f);
                p.Broken += OnAnchorBroken;
                SpriteRenderer line = CodeSprites.Add(transform, CodeSprites.Square, new Color(Fimbria.r, Fimbria.g, Fimbria.b, 0.85f), 6, Vector2.zero, Vector2.one, "Fimbria");
                anchors.Add(new Anchor { point = p, line = line });
                Own(p);
                Own(line.gameObject);
            }
            detachedFor = -1f;
        }

        private void OnAnchorBroken(DestructibleStructure p)
        {
            if (dying) return;
            ParticleFX.Play(ParticleFX.Kind.Burst, p.transform.position, Fimbria, 8);
            if (AnchorsAlive == 0)
            {
                detachedFor = 0f;
                Flight.SpeedBanner.Show("¡SUELTA!", Fimbria, 1f);
                SayOnce("suelta", "¡Le rompiste todas las FIMBRIAS! Ya no está pegada: la corriente la arrastra y recibe más daño.");
            }
            else SayOnce("ancla", "¡Fimbria rota! Rompe todas sus anclas para despegarla de la pared.");
        }

        private void UpdateLines()
        {
            foreach (Anchor a in anchors)
            {
                if (a.line == null) continue;
                bool alive = a.point != null && a.point.IsAlive;
                a.line.enabled = alive;
                if (!alive) continue;
                Vector2 from = Center, to = a.point.transform.position, d = to - from;
                a.line.transform.position = (from + to) * 0.5f;
                a.line.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                a.line.transform.localScale = new Vector3(d.magnitude, 0.07f + Mathf.Sin(Time.time * 8f) * 0.01f, 1f);
            }
        }

        // ---------------------------------------------------------------- ciclo

        public override float DamageScale(DamageInfo info) => Detached ? 1.5f : 0.6f;

        public override void Tick(float dt)
        {
            if (!Alive) return;
            UpdateLines();
            Meters.SetBar("fimbrias", AnchorsAlive / (float)Mathf.Max(1, anchorsPerAdhesion), Fimbria, !Detached);
            Meters.SetIcon("suelta", Detached, StatusColors.Vulnerable, "!");
            UpdateDrag(dt);
            if (Detached) { DetachedUpdate(dt); return; }
            Host.SetBrainActive(false);   // anclada: no se mueve ni la corriente la mueve
            if (Motor != null) Motor.SetHorizontalVelocity(0f);
            if (pending.HasValue) { RunPending(dt); return; }
            scheduler.Tick(dt);
            if (!scheduler.Ready || !PlayerAlive) return;
            int id = scheduler.Pick();
            if (id >= 0) StartAttack((Attack)id);
        }

        private void DetachedUpdate(float dt)
        {
            pending = null;
            if (detachedFor < 0f) detachedFor = 0f;
            detachedFor += dt;
            Host.SetBrainActive(false);
            Vector2 flow = WaterCurrent.FlowAt(Center);
            if (Motor != null)
            {
                Vector2 v = Motor.Velocity;
                Motor.SetVelocity(new Vector2(flow.x, Mathf.Abs(flow.y) > 0.01f ? flow.y : v.y));
                // Si la corriente la estrella contra la pared, se lastima.
                if (Mathf.Abs(lastSpeedX) > 5f && Mathf.Abs(Motor.Velocity.x) < 0.5f && Mathf.Abs(flow.x) > 3f)
                {
                    DamageInfo hit = DamageInfo.Create(AttackDamage("impacto", 8f), DamageKind.Environment, Team.Player, Center);
                    Health.ApplyDamage(hit);
                    ParticleFX.Play(ParticleFX.Kind.Hit, Center, Color.white, 8);
                    SayOnce("choque", "¡La corriente la estrelló contra la pared! Usa las corrientes a tu favor.");
                }
                lastSpeedX = Motor.Velocity.x;
            }
            else transform.position += (Vector3)(flow * dt);
            if (detachedFor >= detachedTime)
            {
                Adhere(anchorsPerAdhesion);
                SayOnce("repega", "Se volvió a PEGAR con sus fimbrias (adhesión). Rompe las anclas otra vez.");
            }
        }

        // ---------------------------------------------------------------- arrastre

        private void UpdateDrag(float dt)
        {
            if (dragLeft <= 0f || !PlayerAlive) return;
            dragLeft -= dt;
            Vector2 d = Center - Player.Motor.Center;
            if (d.magnitude < 1.2f || Detached) { dragLeft = 0f; return; }
            PlayerPush.Apply(Player, d.normalized * 6.5f, 0.12f);
        }

        // ---------------------------------------------------------------- ataques

        private static string Key(Attack a) => a == Attack.Arrastre ? "arrastre" : a == Attack.Colonizar ? "colonizacion" : a == Attack.Adhesion ? "adhesion" : "expansion";

        private void StartAttack(Attack a)
        {
            pending = a;
            attackTime = 0f;
            float w = AttackWindup(Key(a), Tuning.windup);
            if (a == Attack.Arrastre && PlayerAlive) Own(Telegraph.Line(Center, Player.Motor.Center, 0.12f, w, Fimbria));
            else Own(Telegraph.Mark(transform, new Vector2(0f, Host.BarTop + 0.9f), w, a == Attack.Adhesion ? Fimbria : Biofilm, "!"));
        }

        private void RunPending(float dt)
        {
            attackTime += dt;
            Attack a = pending.Value;
            if (attackTime < AttackWindup(Key(a), Tuning.windup)) return;
            switch (a)
            {
                case Attack.Arrastre:
                    PathogenShot hook = PathogenShot.Fire(Center, DirToPlayer(Center) * 10f, AttackDamage("arrastre", 5f), Fimbria, 0.3f, 0f, 1.2f).Shootable(1f);
                    hook.OnHitPlayer(_ =>
                    {
                        dragLeft = dragSeconds;
                        SayOnce("arrastre", "¡Te atrapó con una FIMBRIA y te jala! Dispárale al gancho antes de que llegue.");
                    });
                    Own(hook);
                    break;
                case Attack.Colonizar:
                    if (BiofilmAlive < 4)
                    {
                        HazardCloud b = HazardCloud.Spawn("biopelicula", HazardCloud.Shape.FloorPatch, new Vector2(Host.ClampToArena(PlayerX + Random.Range(-1.5f, 1.5f)), GroundY),
                            new Vector2(1.2f, 0.3f), Biofilm, AttackDamage("colonizacion", 2f), 0.7f, 0f, this);
                        biofilm.Add(b);
                        Own(b);
                        SayOnce("biopelicula", "¡COLONIZACIÓN! Arma una BIOPELÍCULA (una capa pegajosa de bacterias): te frena.");
                    }
                    break;
                case Attack.Adhesion:
                    Adhere(anchorsPerAdhesion - AnchorsAlive);
                    SayOnce("adhesion", "¡ADHESIÓN MÚLTIPLE! Se pegó con más fimbrias.");
                    break;
                case Attack.Expansion:
                    foreach (HazardCloud b in biofilm) if (b != null && !b.Fading) b.Expand(1.4f, 2.4f);
                    if (BiofilmAlive >= 3) SpawnMinion(new Vector2(Host.ClampToArena(transform.position.x + 2f), GroundY + 0.5f), 2, new Vector2(2f, 4f));
                    break;
            }
            pending = null;
            scheduler.Delay(Tuning.recovery);
        }

        protected override void OnDied()
        {
            dying = true;
            dragLeft = 0f;
            foreach (Anchor a in anchors) if (a.point != null) a.point.Break();
            anchors.Clear();
            foreach (HazardCloud b in biofilm) if (b != null) b.Clear(0.8f);
            biofilm.Clear();
            Say(profile != null && !string.IsNullOrEmpty(profile.lesson) ? profile.lesson :
                "Tomar agua ayuda a la salud urinaria (orinas más seguido), pero NO cura una infección bacteriana: si arde al orinar o hay fiebre, al médico.");
        }

        protected override void OnCleanup()
        {
            dragLeft = 0f;
            if (Player != null) PlayerPush.Stop(Player);
        }
    }
}
