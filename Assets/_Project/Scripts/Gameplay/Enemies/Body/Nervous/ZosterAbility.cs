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
    /// N-03 VARICELA-ZÓSTER (élite de la Médula). Después de la varicela el virus se queda DORMIDO en un ganglio
    /// nervioso toda la vida. Si despierta (culebrilla / herpes zóster) baja por UN nervio y sale como una FRANJA de
    /// ampollas en UN solo lado del cuerpo (dermatoma): nunca cruza la línea media.
    ///  - LATENTE en el ganglio (arriba, en la mitad): invulnerable.
    ///  - REACTIVACIÓN: elige un lado (DermatomeRules) y todo su brote se queda de ese lado: el otro lado es SEGURO.
    ///  - Ataques: brote de ampollas, explosión de vesículas, dolor neuropático (descargas a lo largo de la franja) y
    ///    reactivación. El ANTIVIRAL lo daña y además acorta el brote y deja menos ampollas en el siguiente.
    /// </summary>
    public class ZosterAbility : EliteAbility
    {
        public enum Mode { Latent, Reactivating, Outbreak }
        private enum Attack { Brote, Dolor }

        [SerializeField] private float latentTime = 4.5f;
        [SerializeField] private float outbreakTime = 10f;
        [SerializeField] private float reactivationWarning = 1.4f;
        [SerializeField] private float midlineMargin = 0.8f;
        [SerializeField] private int vesiclesPerOutbreak = 6;
        [SerializeField] private float ganglionHeight = 5.5f;

        private Mode mode = Mode.Latent;
        private DermatomeRules.Side side = DermatomeRules.Side.Right;
        private DermatomeRules.Side? previous;
        private System.Random rng;
        private float modeTime, attackTime, outbreakLength;
        private int vesicleBonus;
        private Attack? pending;
        private float[] painColumns = new float[0];
        private AttackScheduler scheduler;
        private Transform ganglion;
        private SpriteRenderer stripe;
        private readonly List<DestructibleStructure> vesicles = new List<DestructibleStructure>();
        private readonly Dictionary<DestructibleStructure, float> burstAt = new Dictionary<DestructibleStructure, float>();
        private readonly List<DestructibleStructure> burstNow = new List<DestructibleStructure>();
        private int outbreaks;

        public Mode CurrentMode => mode;
        public DermatomeRules.Side Side => side;
        public int Outbreaks => outbreaks;
        public IReadOnlyList<DestructibleStructure> Vesicles { get { vesicles.RemoveAll(v => v == null || !v.IsAlive); return vesicles; } }
        public override string StateName => mode + (mode != Mode.Latent ? " · lado " + side : "");

        private static readonly Color Blister = new Color(1f, 0.85f, 0.75f);
        private static readonly Color Rash = new Color(0.95f, 0.35f, 0.35f);
        private static readonly Color Nerve = new Color(0.65f, 0.55f, 1f);

        public override void Begin()
        {
            rng = new System.Random(GetHashCode() & 0x7fffffff);
            scheduler = NewScheduler(1.6f);
            scheduler.Add((int)Attack.Brote, 1f, AttackCooldown("brote", 4f));
            scheduler.Add((int)Attack.Dolor, 1f, AttackCooldown("dolor", 4.5f));
            ganglion = new GameObject("Ganglio").transform;
            ganglion.position = new Vector3(ArenaMid, GroundY + ganglionHeight, 0f);
            CodeSprites.Add(ganglion, CodeSprites.Glow, new Color(Nerve.r, Nerve.g, Nerve.b, 0.5f), 6, Vector2.zero, Vector2.one * 2.6f, "Brillo");
            CodeSprites.Add(ganglion, CodeSprites.Circle, Color.Lerp(Nerve, Color.black, 0.4f), 7, Vector2.zero, new Vector2(1.6f, 1.2f), "Ganglio");
            CodeSprites.Add(ganglion, CodeSprites.Square, new Color(Nerve.r, Nerve.g, Nerve.b, 0.4f), 5, new Vector2(0f, -ganglionHeight * 0.5f), new Vector2(0.12f, ganglionHeight), "LineaMedia");
            Own(ganglion.gameObject);
            stripe = CodeSprites.Add(null, CodeSprites.Square, new Color(Rash.r, Rash.g, Rash.b, 0f), 4, Vector2.zero, Vector2.one, "Dermatoma");
            Own(stripe.gameObject);
            EnterLatent();
        }

        public override void IdleTick(float dt) => HoldInGanglion();

        public override void Tick(float dt)
        {
            if (!Alive) return;
            modeTime += dt;
            UpdateVesicles();
            UpdateStripe();
            Meters.SetIcon("latente", mode == Mode.Latent, StatusColors.Latency, "Zz");
            Meters.SetIcon("lado", mode != Mode.Latent, Rash, side == DermatomeRules.Side.Left ? "<" : ">");
            switch (mode)
            {
                case Mode.Latent:
                    HoldInGanglion();
                    if (modeTime >= latentTime) BeginReactivation();
                    break;
                case Mode.Reactivating:
                    HoldInGanglion();
                    if (ganglion != null) ganglion.localScale = Vector3.one * (1f + Mathf.Sin(modeTime * 18f) * 0.1f);
                    if (modeTime >= reactivationWarning) StartOutbreak();
                    break;
                case Mode.Outbreak:
                    OutbreakUpdate(dt);
                    break;
            }
        }

        private void HoldInGanglion()
        {
            Host.SetBrainActive(false);
            if (ganglion != null) Host.Teleport(ganglion.position + Vector3.down * 0.4f);
        }

        // ---------------------------------------------------------------- ciclo latente / brote

        private void EnterLatent()
        {
            mode = Mode.Latent;
            modeTime = 0f;
            pending = null;
            Host.SetBodyShown(false);
        }

        private void BeginReactivation()
        {
            mode = Mode.Reactivating;
            modeTime = 0f;
            side = DermatomeRules.Choose(rng, previous, 0.5f);
            previous = side;
            float from = side == DermatomeRules.Side.Right ? ArenaMid + midlineMargin : ArenaFrom;
            float to = side == DermatomeRules.Side.Right ? ArenaTo : ArenaMid - midlineMargin;
            Own(Telegraph.Line(new Vector2(from, GroundY + 0.15f), new Vector2(to, GroundY + 0.15f), 0.5f, reactivationWarning, Rash));
            Sfx.EffectAt("Neurona_Carga", ganglion.position, 0.6f);
            SayOnce("reactiva", "¡REACTIVACIÓN! El virus baja por el nervio de UN lado. Todo el brote se queda de ese lado: el otro es SEGURO.");
        }

        private void StartOutbreak()
        {
            mode = Mode.Outbreak;
            modeTime = 0f;
            outbreaks++;
            outbreakLength = outbreakTime;
            Host.SetBodyShown(true);
            if (ganglion != null) ganglion.localScale = Vector3.one;
            float x = DermatomeRules.ClampToSide(ArenaMid + (int)side * 3f, side, ArenaFrom, ArenaTo, midlineMargin + 1f);
            Host.Teleport(new Vector2(x, GroundY + 0.1f));
            SpawnBand(Mathf.Max(2, vesiclesPerOutbreak - vesicleBonus));
        }

        private void OutbreakUpdate(float dt)
        {
            // Se mueve SOLO dentro de su lado.
            float target = DermatomeRules.ClampToSide(PlayerX, side, ArenaFrom, ArenaTo, midlineMargin + 0.8f);
            Vector2 p = transform.position;
            float nx = Mathf.MoveTowards(p.x, target, 2.2f * Tuning.speedMultiplier * dt);
            nx = DermatomeRules.ClampToSide(nx, side, ArenaFrom, ArenaTo, midlineMargin + 0.8f);
            if (Motor != null) Motor.SetHorizontalVelocity((nx - p.x) / Mathf.Max(0.0001f, dt));
            else transform.position = new Vector3(nx, p.y, 0f);
            HurtPlayer(Center, 0.8f, AttackDamage("contacto", 8f), 6f);
            if (modeTime >= outbreakLength) { EndOutbreak(); return; }
            if (pending.HasValue) { RunPending(dt); return; }
            scheduler.Tick(dt);
            if (!scheduler.Ready || !PlayerAlive) return;
            int id = scheduler.Pick();
            if (id >= 0) StartAttack((Attack)id);
        }

        private void EndOutbreak()
        {
            if (Motor != null) Motor.SetHorizontalVelocity(0f);
            ParticleFX.Play(ParticleFX.Kind.Smoke, Center, Nerve, 10);
            EnterLatent();
            SayOnce("vuelve", "Volvió a esconderse en el GANGLIO. Así es el zóster: se queda dormido y puede reactivarse años después.");
        }

        // ---------------------------------------------------------------- ampollas (siempre de un lado)

        /// <summary>Franja de vesículas del lado actual (pública para las pruebas).</summary>
        public void SpawnBand(int count)
        {
            float[] xs = DermatomeRules.BandPositions(side, ArenaFrom, ArenaTo, count, midlineMargin);
            foreach (float x in xs) SpawnVesicle(x);
            Sfx.EffectAt("Gas_Revienta", new Vector2(xs.Length > 0 ? xs[0] : ArenaMid, GroundY), 0.4f);
        }

        private void SpawnVesicle(float x)
        {
            if (Vesicles.Count >= 10) return;
            x = DermatomeRules.ClampToSide(x, side, ArenaFrom, ArenaTo, midlineMargin);
            DestructibleStructure v = DestructibleStructure.Create("Vesicula", new Vector2(x, GroundY + 0.35f), new Vector2(0.6f, 0.55f), 6f, Blister, true, false,
                "ampolla", this, profile != null ? profile.visual.structureSprite : null);
            vesicles.Add(v);
            burstAt[v] = Time.time + Random.Range(4f, 6.5f);
            Own(v);
        }

        private void UpdateVesicles()
        {
            burstNow.Clear();
            foreach (DestructibleStructure v in vesicles)
            {
                if (v == null || !v.IsAlive) continue;
                bool timeUp = burstAt.TryGetValue(v, out float t) && Time.time >= t;
                bool stepped = PlayerAlive && Vector2.Distance(Player.Position, v.transform.position) < 0.7f;
                if (timeUp || stepped) burstNow.Add(v);
            }
            foreach (DestructibleStructure v in burstNow) BurstVesicle(v);
            vesicles.RemoveAll(v => v == null || !v.IsAlive);
        }

        /// <summary>Explosión de vesícula: gotitas de líquido que dañan (solo de su lado).</summary>
        private void BurstVesicle(DestructibleStructure v)
        {
            Vector2 at = v.transform.position;
            burstAt.Remove(v);
            vesicles.Remove(v);
            v.Break();
            HurtPlayer(at, 0.9f, AttackDamage("vesicula", 6f), 4f);
            for (int i = 0; i < 3; i++)
            {
                float vx = (i - 1) * 2.5f;
                float landX = DermatomeRules.ClampToSide(at.x + vx * 0.8f, side, ArenaFrom, ArenaTo, midlineMargin);
                Own(PathogenShot.Fire(at + Vector2.up * 0.3f, new Vector2((landX - at.x) / 0.8f, 6f), AttackDamage("vesicula", 6f) * 0.6f, Blister, 0.22f, 15f, 2f));
            }
        }

        // ---------------------------------------------------------------- ataques

        private void StartAttack(Attack a)
        {
            pending = a;
            attackTime = 0f;
            float w = AttackWindup(a == Attack.Brote ? "brote" : "dolor", Tuning.windup);
            if (a == Attack.Dolor)
            {
                float[] xs = DermatomeRules.BandPositions(side, ArenaFrom, ArenaTo, AttackCount("dolor", 3), midlineMargin + 0.5f);
                painColumns = xs;
                foreach (float x in xs) Own(Telegraph.Column(x, GroundY, 6f, 0.9f, w, Nerve));
            }
            else Own(Telegraph.Mark(transform, new Vector2(0f, Host.BarTop + 0.9f), w, Rash, "!"));
        }

        private void RunPending(float dt)
        {
            attackTime += dt;
            Attack a = pending.Value;
            if (attackTime < AttackWindup(a == Attack.Brote ? "brote" : "dolor", Tuning.windup)) return;
            if (a == Attack.Brote)
            {
                float x = DermatomeRules.ClampToSide(PlayerX, side, ArenaFrom, ArenaTo, midlineMargin);
                for (int i = -1; i <= 1; i++) SpawnVesicle(x + i * 1.2f);
                SayOnce("brote", "¡Brote de AMPOLLAS! Revienta las vesículas a disparos antes de que exploten.");
            }
            else
            {
                foreach (float x in painColumns)
                {
                    ParticleFX.Electric(new Vector2(x, GroundY + 1.5f), 8);
                    if (PlayerAlive && Mathf.Abs(Player.Position.x - x) < 0.7f)
                        HurtPlayer(new Vector2(Player.Position.x, Player.Motor.Center.y), 0.6f, AttackDamage("dolor", 9f), 4f);
                }
                Sfx.EffectAt("Rayo_Cae", Center, 0.4f);
                SayOnce("dolor", "¡DOLOR NEUROPÁTICO! El zóster daña el nervio: duele como descargas a lo largo de la franja.");
            }
            pending = null;
            scheduler.Delay(Tuning.recovery);
        }

        /// <summary>Dormido en el ganglio (o despertando): todo rebota.</summary>
        public override float DamageScale(DamageInfo info) => mode == Mode.Outbreak ? 1f : 0f;

        protected override void OnHit(DamageInfo info, HitResult result)
        {
            if (info.sourceTeam != Team.Player || !result.Landed || mode != Mode.Outbreak) return;
            MedicationEffect r = ResponseTo(info);
            if (r == null || r.response != MedicationResponse.ReduceSpread) return;
            outbreakLength = Mathf.Max(modeTime + 1f, outbreakLength - 0.8f);
            vesicleBonus = Mathf.Min(vesiclesPerOutbreak - 2, vesicleBonus + 1);
            SayOnce("antiviral", "El ANTIVIRAL acorta el brote y deja menos ampollas. En la vida real funciona mejor si se empieza pronto.");
        }

        private void UpdateStripe()
        {
            if (stripe == null) return;
            bool show = mode != Mode.Latent;
            float from = side == DermatomeRules.Side.Right ? ArenaMid + midlineMargin : ArenaFrom;
            float to = side == DermatomeRules.Side.Right ? ArenaTo : ArenaMid - midlineMargin;
            stripe.transform.position = new Vector3((from + to) * 0.5f, GroundY + 0.1f, 0f);
            stripe.transform.localScale = new Vector3(Mathf.Max(0.01f, to - from), 0.22f, 1f);
            float a = show ? (mode == Mode.Reactivating ? 0.35f + 0.25f * Mathf.Sin(modeTime * 16f) : 0.4f) : 0f;
            stripe.color = new Color(Rash.r, Rash.g, Rash.b, Mathf.MoveTowards(stripe.color.a, a, Time.deltaTime * 2f));
        }

        protected override void OnDied()
        {
            foreach (DestructibleStructure v in vesicles) if (v != null) v.Break();
            vesicles.Clear();
            Say(profile != null && !string.IsNullOrEmpty(profile.lesson) ? profile.lesson :
                "La varicela-zóster se queda dormida en un ganglio. La culebrilla sale en un solo lado (dermatoma). Hay vacunas contra la varicela y contra el zóster.");
        }

        protected override void OnCleanup()
        {
            if (Host != null) Host.SetBodyShown(true);
        }
    }
}
