using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Enemies.Rules;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// N-02 TÉTANOS (élite de la Médula). Clostridium tetani se queda en una HERIDA; su toxina (tetanospasmina) SUBE
    /// por las fibras nerviosas hacia el sistema nervioso central (al revés del impulso) y causa rigidez y espasmos.
    ///  - Tres FIBRAS (piso y dos plataformas). Los pulsos de toxina viajan por una fibra desde la herida hasta el SNC
    ///    (ToxinTrack); la fibra parpadea mientras viaja. Si llega y sigues en esa fibra: RIGIDEZ (no te puedes mover).
    ///    ¡Cámbiate de fibra antes!
    ///  - Ataques: bloqueo muscular, espasmo (todas las fibras menos una), contracción involuntaria y salto entre fibras.
    ///  - La ANTITOXINA neutraliza los pulsos en camino; el ANTIBIÓTICO daña a la bacteria. La vacuna lo previene.
    /// </summary>
    public class TetanusAbility : EliteAbility
    {
        private enum Attack { Bloqueo, Espasmo, Contraccion, Salto }

        [Tooltip("Altura de cada fibra sobre el piso (0 = el piso). SceneSetup pone plataformas a esas alturas.")]
        [SerializeField] private float[] fiberOffsets = { 0f, 2.6f, 5.2f };
        [Tooltip("-1 = la herida a la izquierda (la toxina viaja a la derecha); 1 = al revés.")]
        [SerializeField] private float woundSide = -1f;
        [SerializeField] private float toxinSpeed = 5f;
        [SerializeField] private float rigidTime = 1.2f;
        [SerializeField] private float antitoxinEvery = 15f;

        private ToxinTrack track;
        private float[] heights;
        private readonly List<SpriteRenderer> fiberLines = new List<SpriteRenderer>();
        private readonly Dictionary<ToxinTrack.Pulse, Transform> beads = new Dictionary<ToxinTrack.Pulse, Transform>();
        private readonly List<ToxinTrack.Pulse> dead = new List<ToxinTrack.Pulse>();
        private AttackScheduler scheduler;
        private Attack? pending;
        private float attackTime, rigidCooldown, antitoxinTimer = 6f, jumpTime;
        private int currentFiber, jumpTarget = -1, jumpDestination = -1, safeFiber = -1;
        private Vector2 jumpFrom;
        private TreatmentPickup antitoxin;

        public ToxinTrack Track => track;
        public float[] FiberHeights => heights;
        public int SpasmsCaused { get; private set; }
        public int PulsesDodged { get; private set; }
        public override string StateName => pending.HasValue ? "Ataque:" + pending.Value : jumpTarget >= 0 ? "Saltando" : "En la herida";

        private float FiberFrom => woundSide < 0f ? ArenaFrom + 1f : ArenaTo - 1f;
        private float FiberTo => woundSide < 0f ? ArenaTo - 1f : ArenaFrom + 1f;
        private static readonly Color ToxinColor = new Color(1f, 0.55f, 0.12f);
        private static readonly Color Nerve = new Color(0.6f, 0.5f, 1f);

        public override void Begin()
        {
            heights = new float[fiberOffsets.Length];
            for (int i = 0; i < heights.Length; i++) heights[i] = GroundY + fiberOffsets[i];
            track = new ToxinTrack(heights.Length, Mathf.Abs(FiberTo - FiberFrom)) { MaxPulses = 4 };
            track.Arrived += OnArrived;
            scheduler = NewScheduler(2f);
            scheduler.Add((int)Attack.Bloqueo, 1.3f, AttackCooldown("bloqueo", 3.5f));
            scheduler.Add((int)Attack.Espasmo, 0.8f, AttackCooldown("espasmo", 8f), () => track.Pulses.Count == 0);
            scheduler.Add((int)Attack.Contraccion, 0.9f, AttackCooldown("contraccion", 6f));
            scheduler.Add((int)Attack.Salto, 0.7f, AttackCooldown("salto", 7f));
            TreatmentPickup.Taken += OnTreatment;
            BuildFibers();
        }

        private void BuildFibers()
        {
            float from = FiberFrom, to = FiberTo, mid = (from + to) * 0.5f, len = Mathf.Abs(to - from);
            for (int i = 0; i < heights.Length; i++)
            {
                SpriteRenderer line = CodeSprites.Add(transform, CodeSprites.Square, new Color(Nerve.r, Nerve.g, Nerve.b, 0.55f), 3, Vector2.zero, new Vector2(len, 0.12f), "Fibra" + i);
                line.transform.position = new Vector3(mid, heights[i] + 0.08f, 0f);
                fiberLines.Add(line);
                Own(line.gameObject);
            }
            // Herida (inicio) y sistema nervioso central (final).
            var wound = CodeSprites.Add(transform, CodeSprites.Square, new Color(0.75f, 0.1f, 0.15f, 0.9f), 4, Vector2.zero, new Vector2(0.5f, heights[heights.Length - 1] - heights[0] + 1f), "Herida");
            wound.transform.position = new Vector3(from, (heights[0] + heights[heights.Length - 1]) * 0.5f, 0f);
            Own(wound.gameObject);
            var cns = CodeSprites.Add(transform, CodeSprites.Glow, new Color(0.7f, 0.5f, 1f, 0.8f), 4, Vector2.zero, new Vector2(1.6f, heights[heights.Length - 1] - heights[0] + 2f), "SNC");
            cns.transform.position = new Vector3(to, (heights[0] + heights[heights.Length - 1]) * 0.5f, 0f);
            Own(cns.gameObject);
            Own(WorldText.Create(null, "SNC", new Vector2(to, heights[heights.Length - 1] + 1.4f), new Vector2(2f, 0.6f), new Color(0.85f, 0.75f, 1f), 30, null, 3f).gameObject);
        }

        /// <summary>En qué fibra está Knight (-1 = en ninguna: saltando o fuera de las fibras).</summary>
        public int PlayerFiber()
        {
            if (!PlayerAlive) return -1;
            float x = Player.Position.x;
            if (x < Mathf.Min(FiberFrom, FiberTo) - 0.5f || x > Mathf.Max(FiberFrom, FiberTo) + 0.5f) return -1;
            return ToxinTrack.FiberAt(Player.Position.y, heights, 0.75f);
        }

        public override void Tick(float dt)
        {
            if (!Alive) return;
            rigidCooldown -= dt;
            track.Tick(dt);
            UpdateBeads();
            UpdateFiberWarnings();
            AntitoxinSupply(dt);
            Meters.SetIcon("toxina", track.Pulses.Count > 0, StatusColors.Toxin, "T");
            if (jumpTarget >= 0) { JumpUpdate(dt); return; }
            if (pending.HasValue) { RunPending(dt); return; }
            Host.SetBrainActive(false);   // se queda en su herida
            Vector2 home = new Vector2(FiberFrom - woundSide * 1.4f, heights[currentFiber] + 0.05f);
            if (Mathf.Abs(transform.position.x - home.x) > 0.3f) Host.Teleport(Vector2.MoveTowards(transform.position, home, 3f * dt));
            HurtPlayer(Center, 0.8f, AttackDamage("contacto", 8f), 6f);
            scheduler.Tick(dt);
            if (!scheduler.Ready || !PlayerAlive) return;
            int id = scheduler.Pick();
            if (id >= 0) StartAttack((Attack)id);
        }

        // ---------------------------------------------------------------- toxina por las fibras

        /// <summary>Suelta un pulso de toxina por la fibra (público para las pruebas).</summary>
        public ToxinTrack.Pulse LaunchPulse(int fiber)
        {
            ToxinTrack.Pulse p = track.Launch(fiber, toxinSpeed * Tuning.speedMultiplier);
            if (p == null) return null;
            Transform bead = new GameObject("PulsoToxina").transform;
            CodeSprites.Add(bead, CodeSprites.Glow, new Color(ToxinColor.r, ToxinColor.g, ToxinColor.b, 0.6f), 32, Vector2.zero, Vector2.one * 1.1f, "Brillo");
            CodeSprites.Add(bead, CodeSprites.Circle, ToxinColor, 33, Vector2.zero, Vector2.one * 0.42f, "Toxina");
            beads[p] = bead;
            Own(bead.gameObject);
            Sfx.EffectAt("Neurona_Carga", new Vector2(FiberFrom, heights[fiber]), 0.4f);
            return p;
        }

        private void UpdateBeads()
        {
            dead.Clear();
            foreach (KeyValuePair<ToxinTrack.Pulse, Transform> kv in beads)
            {
                if (kv.Value == null) { dead.Add(kv.Key); continue; }
                bool alive = false;
                foreach (ToxinTrack.Pulse p in track.Pulses) if (p == kv.Key) { alive = true; break; }
                if (!alive) { Destroy(kv.Value.gameObject); dead.Add(kv.Key); continue; }
                float x = Mathf.Lerp(FiberFrom, FiberTo, kv.Key.Progress);
                kv.Value.position = new Vector3(x, heights[kv.Key.Fiber] + 0.25f, 0f);
                kv.Value.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 12f) * 0.12f);
            }
            foreach (ToxinTrack.Pulse p in dead) beads.Remove(p);
        }

        private void UpdateFiberWarnings()
        {
            for (int i = 0; i < fiberLines.Count; i++)
            {
                if (fiberLines[i] == null) continue;
                bool toxic = false;
                foreach (ToxinTrack.Pulse p in track.Pulses) if (p.Fiber == i) { toxic = true; break; }
                Color c = toxic ? Color.Lerp(Nerve, ToxinColor, 0.5f + 0.5f * Mathf.Sin(Time.time * 14f)) : i == safeFiber && track.Pulses.Count > 0 ? StatusColors.Infection : Nerve;
                fiberLines[i].color = new Color(c.r, c.g, c.b, toxic ? 0.95f : 0.55f);
            }
        }

        private void OnArrived(ToxinTrack.Pulse p)
        {
            Vector2 at = new Vector2(FiberTo, heights[p.Fiber] + 0.3f);
            ParticleFX.Play(ParticleFX.Kind.Electric, at, ToxinColor, 8);
            if (PlayerFiber() != p.Fiber) { PulsesDodged++; return; }
            if (rigidCooldown > 0f || !PlayerAlive) return;
            rigidCooldown = rigidTime + 1.2f;
            SpasmsCaused++;
            HurtPlayer(Player.Motor.Center, 0.6f, AttackDamage("bloqueo", 8f), 0f);
            Player.Paralyze(Mathf.Max(0.3f, rigidTime));
            Sfx.EffectAt("Neurona_Descarga", Player.Motor.Center, 0.7f);
            SayOnce("rigidez", "¡RIGIDEZ! La toxina tetánica llegó al sistema nervioso por esa fibra. Cámbiate de fibra cuando veas que parpadea.");
        }

        private void OnTreatment(TreatmentPickup.Kind kind, Vector2 at, float seconds)
        {
            if (kind != TreatmentPickup.Kind.Antitoxina || track == null) return;
            int n = track.NeutralizeAll();
            if (n > 0) SayOnce("antitoxina", "La ANTITOXINA neutralizó la toxina que iba subiendo por los nervios. A la bacteria hay que tratarla con ANTIBIÓTICO.");
        }

        private void AntitoxinSupply(float dt)
        {
            antitoxinTimer -= dt;
            if (antitoxinTimer > 0f || antitoxin != null) return;
            antitoxinTimer = antitoxinEvery;
            antitoxin = TreatmentPickup.Spawn(TreatmentPickup.Kind.Antitoxina, new Vector2(Mathf.Lerp(FiberFrom, FiberTo, 0.35f), heights[1] + 1f), 6f, 12f);
            Own(antitoxin);
        }

        // ---------------------------------------------------------------- ataques

        private void StartAttack(Attack a)
        {
            pending = a;
            attackTime = 0f;
            float w = AttackWindup(Key(a), Tuning.windup);
            switch (a)
            {
                case Attack.Contraccion:
                    if (PlayerAlive) Own(Telegraph.Mark(Player.transform, new Vector2(0f, 2.4f), w, StatusColors.Toxin, "!"));
                    break;
                case Attack.Salto:
                    jumpTarget = -1;
                    jumpDestination = (currentFiber + 1 + Random.Range(0, heights.Length - 1)) % heights.Length;
                    Own(Telegraph.Line(Center, new Vector2(transform.position.x, heights[jumpDestination] + 0.6f), 0.15f, w, Nerve));
                    break;
                default:
                    Own(Telegraph.Mark(transform, new Vector2(0f, Host.BarTop + 0.9f), w, StatusColors.Toxin, "!"));
                    break;
            }
        }

        private static string Key(Attack a) => a == Attack.Bloqueo ? "bloqueo" : a == Attack.Espasmo ? "espasmo" : a == Attack.Contraccion ? "contraccion" : "salto";

        private void RunPending(float dt)
        {
            attackTime += dt;
            Attack a = pending.Value;
            if (attackTime < AttackWindup(Key(a), Tuning.windup)) return;
            switch (a)
            {
                case Attack.Bloqueo:
                    int f = PlayerFiber();
                    LaunchPulse(f >= 0 ? f : Random.Range(0, heights.Length));
                    break;
                case Attack.Espasmo:
                    safeFiber = Random.Range(0, heights.Length);
                    for (int i = 0; i < heights.Length; i++) if (i != safeFiber) LaunchPulse(i);
                    SayOnce("espasmo", "¡ESPASMO! La toxina sube por todas las fibras menos una (la VERDE). ¡Ve a la fibra segura!");
                    break;
                case Attack.Contraccion:
                    if (PlayerAlive)
                    {
                        float dir = Random.value < 0.5f ? -1f : 1f;
                        PlayerPush.Apply(Player, new Vector2(dir * 9f, 3f), 0.35f);
                        SayOnce("contraccion", "¡Contracción involuntaria! La toxina hace que los músculos se contraigan solos.");
                    }
                    break;
                case Attack.Salto:
                    jumpTarget = jumpDestination >= 0 ? jumpDestination : 0;
                    jumpDestination = -1;
                    jumpFrom = transform.position;
                    jumpTime = 0f;
                    break;
            }
            pending = null;
            scheduler.Delay(Tuning.recovery);
        }

        private void JumpUpdate(float dt)
        {
            jumpTime += dt;
            float k = Mathf.Clamp01(jumpTime / 0.6f);
            Vector2 to = new Vector2(jumpFrom.x, heights[jumpTarget] + 0.05f);
            Vector2 p = Vector2.Lerp(jumpFrom, to, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 1.5f;
            Host.Teleport(p);
            if (k < 1f) return;
            currentFiber = jumpTarget;
            jumpTarget = -1;
        }

        protected override void OnDied()
        {
            track.NeutralizeAll();
            Say(profile != null && !string.IsNullOrEmpty(profile.lesson) ? profile.lesson :
                "El tétanos entra por heridas (tierra, objetos oxidados). La vacuna (DPT de niño y refuerzos Td de adulto) lo previene.");
        }

        protected override void OnCleanup()
        {
            TreatmentPickup.Taken -= OnTreatment;
            beads.Clear();
        }
    }
}
