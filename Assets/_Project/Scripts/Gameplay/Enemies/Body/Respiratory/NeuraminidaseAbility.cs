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
    /// R-04 INFLUENZA CON NEURAMINIDASA (élite de la Tráquea). Infecta CÉLULAS de la pared, que se vuelven fábricas:
    /// a los pocos segundos liberan viriones nuevos (gemación). La NEURAMINIDASA es la "tijera" que suelta a los
    /// virus nuevos de la célula.
    ///  - El ANTIVIRAL (oseltamivir: inhibe la neuraminidasa) REDUCE la liberación: los virus nuevos se quedan pegados
    ///    a la superficie y salen muchos menos. No sella la célula: igual hay que destruir los focos.
    ///  - Cambia de patrón de movimiento después de cada infección (picada, zigzag, órbita alrededor de un foco).
    ///  - Ataques: gemación viral, lluvia de viriones, proyectiles en abanico y mutación superficial (deriva antigénica:
    ///    cambia de "cara" y tus defensas lo reconocen menos un rato).
    /// </summary>
    public class NeuraminidaseAbility : EliteAbility
    {
        private enum Pattern { Picada, Zigzag, Orbita }
        private enum Attack { Infectar, Lluvia, Abanico, Mutacion }

        private sealed class Cell
        {
            public DestructibleStructure structure;
            public float timer;
            public readonly List<SpriteRenderer> stuck = new List<SpriteRenderer>();
        }

        [SerializeField] private float releaseInterval = 5f;
        [SerializeField] private int maxCells = 4;
        [SerializeField] private int maxVirions = 5;
        [SerializeField] private float inhibitedReleaseMultiplier = 2.5f;
        [SerializeField] private float cellHealth = 12f;

        private readonly List<Cell> cells = new List<Cell>();
        private AttackScheduler scheduler;
        private Pattern pattern = Pattern.Picada;
        private float patternTime, inhibitedUntil, mutatedUntil, attackTime;
        private Attack? pending;
        private Vector2 pendingSpot;
        private Transform spikes;
        private readonly List<SpriteRenderer> spikeDots = new List<SpriteRenderer>();
        private int releasedTotal, blockedReleases;
        private bool dying;

        public bool Inhibited => Time.time < inhibitedUntil;
        public bool Mutated => Time.time < mutatedUntil;
        public int CellsAlive { get { cells.RemoveAll(c => c.structure == null || !c.structure.IsAlive); return cells.Count; } }
        public int ReleasedTotal => releasedTotal;
        public int BlockedReleases => blockedReleases;
        public override string StateName => (pending.HasValue ? "Ataque:" + pending.Value : pattern.ToString()) + (Inhibited ? " (inhibida)" : "");

        private static readonly Color Infected = new Color(0.95f, 0.55f, 0.6f);

        public override void Begin()
        {
            scheduler = NewScheduler(1.5f);
            scheduler.Add((int)Attack.Infectar, 1.4f, AttackCooldown("gemacion", 5f), () => CellsAlive < maxCells);
            scheduler.Add((int)Attack.Lluvia, 1f, AttackCooldown("lluvia", 6f));
            scheduler.Add((int)Attack.Abanico, 1f, AttackCooldown("abanico", 4f));
            scheduler.Add((int)Attack.Mutacion, 0.6f, AttackCooldown("mutacion", 12f), () => !Mutated);
            BuildSpikes();
        }

        private void BuildSpikes()
        {
            spikes = new GameObject("Espiculas").transform;
            spikes.SetParent(transform, false);
            spikes.localPosition = new Vector3(0f, Host.BodyCenterY, 0f);
            float r = Mathf.Max(0.6f, Host.BodyWidth * 0.55f);
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 2f / 10f;
                // Hemaglutinina (bastones) y neuraminidasa (hongos) alternadas.
                bool na = i % 2 == 0;
                SpriteRenderer s = CodeSprites.Add(spikes, na ? CodeSprites.Circle : CodeSprites.Square, na ? new Color(0.95f, 0.85f, 0.4f) : new Color(0.55f, 0.9f, 0.65f), 12,
                    new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, Vector2.one * (na ? 0.2f : 0.14f), na ? "Neuraminidasa" + i : "Hemaglutinina" + i);
                spikeDots.Add(s);
            }
        }

        public override float DamageScale(DamageInfo info) => Mutated ? 0.7f : 1f;

        protected override void OnHit(DamageInfo info, HitResult result)
        {
            if (info.sourceTeam != Team.Player) return;
            MedicationEffect r = ResponseTo(info);
            if (r == null || r.response != MedicationResponse.ReduceSpread || !result.Landed) return;
            inhibitedUntil = Time.time + (r.duration > 0f ? r.duration : 8f);
            SayOnce("oseltamivir", "¡ANTIVIRAL! El oseltamivir INHIBE la neuraminidasa: los virus nuevos se quedan pegados a la célula y salen muchos menos. " +
                "No sella las células: igual rompe los focos.");
        }

        public override void Tick(float dt)
        {
            if (!Alive) return;
            UpdateCells(dt);
            UpdateVisuals();
            Meters.SetIcon("inhibida", Inhibited, StatusColors.Blocked, "N-");
            Meters.SetIcon("mutada", Mutated, StatusColors.Fusion, "~");
            Meters.SetBar("focos", CellsAlive / (float)Mathf.Max(1, maxCells), StatusColors.Infection, CellsAlive > 0);

            if (pending.HasValue) { RunPending(dt); return; }
            Move(dt);
            scheduler.Tick(dt);
            if (!scheduler.Ready || !PlayerAlive) return;
            int id = scheduler.Pick();
            if (id >= 0) StartAttack((Attack)id);
        }

        // ---------------------------------------------------------------- movimiento (cambia tras cada infección)

        private void Move(float dt)
        {
            patternTime += dt;
            if (pattern == Pattern.Picada) { Host.SetBrainActive(true); return; }
            Host.SetBrainActive(false);
            Vector2 p = transform.position;
            float hover = GroundY + 4.2f;
            Vector2 target;
            if (pattern == Pattern.Zigzag)
                target = new Vector2(ArenaMid + Mathf.Sin(patternTime * 0.9f) * (ArenaTo - ArenaFrom) * 0.38f, hover + Mathf.Sin(patternTime * 3.1f) * 1.1f);
            else
            {
                Cell c = cells.Count > 0 ? cells[0] : null;
                Vector2 around = c != null && c.structure != null ? (Vector2)c.structure.transform.position : new Vector2(ArenaMid, hover);
                target = around + new Vector2(Mathf.Cos(patternTime * 1.6f), Mathf.Sin(patternTime * 1.6f)) * 2.4f;
            }
            target.x = Host.ClampToArena(target.x);
            transform.position = Vector2.MoveTowards(p, target, 4.5f * Tuning.speedMultiplier * dt);
        }

        private void NextPattern()
        {
            pattern = (Pattern)(((int)pattern + 1) % 3);
            patternTime = 0f;
        }

        // ---------------------------------------------------------------- ataques

        private void StartAttack(Attack a)
        {
            Host.SetBrainActive(false);
            pending = a;
            attackTime = 0f;
            float windup = AttackWindup(a == Attack.Infectar ? "gemacion" : a == Attack.Lluvia ? "lluvia" : a == Attack.Abanico ? "abanico" : "mutacion", Tuning.windup);
            switch (a)
            {
                case Attack.Infectar:
                    pendingSpot = PickWallSpot();
                    Own(Telegraph.Line(Center, pendingSpot, 0.12f, windup, Infected));
                    break;
                case Attack.Lluvia:
                    for (int i = 0; i < 3; i++)
                        Own(Telegraph.Column(Host.ClampToArena(PlayerX + (i - 1) * 2f), GroundY, 8f, 1f, windup, new Color(0.9f, 0.6f, 0.7f)));
                    break;
                default:
                    Own(Telegraph.Mark(transform, new Vector2(0f, Host.BarTop + 0.9f), windup, StatusColors.Warning, a == Attack.Mutacion ? "~" : "!"));
                    break;
            }
        }

        private void RunPending(float dt)
        {
            attackTime += dt;
            Attack a = pending.Value;
            float windup = AttackWindup(a == Attack.Infectar ? "gemacion" : a == Attack.Lluvia ? "lluvia" : a == Attack.Abanico ? "abanico" : "mutacion", Tuning.windup);
            if (attackTime < windup) return;
            switch (a)
            {
                case Attack.Infectar: InfectCell(pendingSpot); NextPattern(); break;
                case Attack.Lluvia: VirionRain(); break;
                case Attack.Abanico: Fan(AttackCount("abanico", 5)); break;
                case Attack.Mutacion: Mutate(); break;
            }
            pending = null;
            scheduler.Delay(Tuning.recovery);
        }

        private Vector2 PickWallSpot()
        {
            float x = Host.ClampToArena(Random.Range(ArenaFrom + 1.5f, ArenaTo - 1.5f), 1.2f);
            return Random.value < 0.5f ? new Vector2(x, GroundY + 0.45f) : new Vector2(x, GroundY + 6.6f);
        }

        /// <summary>Infecta una célula de la pared (público para las pruebas).</summary>
        public DestructibleStructure InfectCell(Vector2 at)
        {
            if (CellsAlive >= maxCells) return null;
            DestructibleStructure s = DestructibleStructure.Create("CelulaInfectada", at, new Vector2(1.1f, 0.9f), cellHealth,
                Infected, true, false, "celula_infectada", this, profile != null ? profile.visual.structureSprite : null);
            var cell = new Cell { structure = s, timer = releaseInterval };
            s.Broken += _ => { if (!dying) SayOnce("foco", "¡Destruiste una célula infectada! Una fábrica de virus menos."); };
            cells.Add(cell);
            Own(s);
            Sfx.EffectAt("Neurona_Infecta", at, 0.5f);
            SayOnce("gemacion", "¡Infectó una célula! En unos segundos va a soltar VIRUS NUEVOS (gemación). Rompe las células infectadas.");
            return s;
        }

        private void UpdateCells(float dt)
        {
            foreach (Cell c in cells)
            {
                if (c.structure == null || !c.structure.IsAlive) continue;
                c.timer -= dt;
                // Late más rápido cuando está por soltar virus.
                float k = 1f - Mathf.Clamp01(c.timer / releaseInterval);
                c.structure.transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * Mathf.Lerp(3f, 14f, k)) * 0.06f * k);
                if (c.timer > 0f) continue;
                Release(c);
            }
            cells.RemoveAll(c => c.structure == null || !c.structure.IsAlive);
        }

        /// <summary>Gemación: la célula suelta viriones. Con la neuraminidasa inhibida salen muchos menos.</summary>
        private void Release(Cell c)
        {
            Vector2 at = c.structure.transform.position;
            int count = AttackCount("gemacion", 2);
            if (Inhibited)
            {
                c.timer = releaseInterval * inhibitedReleaseMultiplier;
                int stuckNow = count - (Random.value < 0.35f ? 1 : 0);
                blockedReleases += stuckNow;
                count -= stuckNow;
                // Los que no salieron se quedan pegados a la superficie (bolitas encima de la célula).
                for (int i = 0; i < stuckNow && c.stuck.Count < 6; i++)
                    c.stuck.Add(CodeSprites.Add(c.structure.transform, CodeSprites.Circle, new Color(0.95f, 0.85f, 0.4f), 26,
                        new Vector2(-0.4f + c.stuck.Count * 0.16f, 0.45f), Vector2.one * 0.18f, "VirusPegado"));
            }
            else c.timer = releaseInterval;
            for (int i = 0; i < count; i++)
            {
                EnemyHealth v = SpawnMinion(at + new Vector2(i * 0.5f - 0.25f, 0.6f), maxVirions);
                if (v != null) releasedTotal++;
            }
            ParticleFX.Play(ParticleFX.Kind.Sparkle, at, Infected, 8);
        }

        private void VirionRain()
        {
            int n = AttackCount("lluvia", 9);
            for (int i = 0; i < n; i++)
            {
                float x = Host.ClampToArena(PlayerX + (i % 3 - 1) * 2f + Random.Range(-0.6f, 0.6f));
                Vector2 from = new Vector2(x, GroundY + 8.5f + (i / 3) * 1.2f);
                Own(PathogenShot.Fire(from, new Vector2(0f, -2f), AttackDamage("lluvia", 6f), new Color(0.95f, 0.75f, 0.8f), 0.28f, 12f, 3f));
            }
        }

        private void Fan(int count)
        {
            Vector2 dir = DirToPlayer(Center);
            float baseA = Mathf.Atan2(dir.y, dir.x);
            for (int i = 0; i < count; i++)
            {
                float a = baseA + (i - (count - 1) * 0.5f) * 0.22f;
                Own(PathogenShot.Fire(Center, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 8f, AttackDamage("abanico", 7f), new Color(0.95f, 0.85f, 0.4f), 0.3f));
            }
            Sfx.EffectAt("Virus_Rinovirus_Disparo", Center, 0.6f);
        }

        private void Mutate()
        {
            mutatedUntil = Time.time + Mathf.Max(3f, Tuning.effectDuration + 1f);
            ParticleFX.Play(ParticleFX.Kind.Sparkle, Center, new Color(0.7f, 0.5f, 1f), 14);
            SayOnce("mutacion", "¡MUTACIÓN! Cambió las proteínas de su superficie (deriva antigénica): tus defensas lo reconocen menos un rato. " +
                "Por eso la vacuna de la influenza se actualiza cada año.");
        }

        private void UpdateVisuals()
        {
            if (spikes == null) return;
            spikes.Rotate(0f, 0f, 30f * Time.deltaTime);
            bool m = Mutated;
            for (int i = 0; i < spikeDots.Count; i++)
            {
                if (spikeDots[i] == null) continue;
                bool na = i % 2 == 0;
                Color normal = na ? new Color(0.95f, 0.85f, 0.4f) : new Color(0.55f, 0.9f, 0.65f);
                Color mutated = na ? new Color(0.75f, 0.45f, 1f) : new Color(1f, 0.5f, 0.75f);
                spikeDots[i].color = m ? mutated : Inhibited && na ? new Color(0.5f, 0.6f, 0.9f) : normal;
            }
        }

        protected override void OnDied()
        {
            dying = true;
            foreach (Cell c in cells) if (c.structure != null) c.structure.Break();
            cells.Clear();
            Say(profile != null ? profile.lesson : null);
        }
    }
}
