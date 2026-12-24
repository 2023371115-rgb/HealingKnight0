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
    /// C-01 LEISHMANIA (élite del Bazo). Parásito que transmite la picadura del mosquito flebótomo y que vive DENTRO de
    /// los MACRÓFAGOS, justo las células que deberían comérsela.
    ///  - Se esconde dentro de un macrófago aliado (invisible e invulnerable) y lo usa de refugio: desde adentro lanza
    ///    descargas parasitarias.
    ///  - ESCAPE CELULAR: el macrófago se abulta (aviso) y sale; afuera es vulnerable unos segundos y luego infecta OTRO
    ///    huésped (HostHopRules). Los que deja quedan infectados un rato y algunos parecen sanos (indicador sutil).
    ///  - Contras: espera a que salga y atácala con ANTIPARASITARIO sin dañar al aliado. Si destruyes a su huésped,
    ///    pierdes a tu macrófago y ella sale igual.
    ///  - La Leishmania NUNCA le quita vida a su huésped.
    /// </summary>
    public class LeishmaniaAbility : EliteAbility
    {
        public enum Mode { Hidden, Exiting, Exposed, Seeking }
        private enum Attack { Descarga, Embestida }

        [SerializeField] private int macrophageCount = 4;
        [SerializeField] private float hiddenTime = 5f;
        [SerializeField] private float exitWarning = 1.1f;
        [SerializeField] private float exposedTime = 5.5f;
        [SerializeField] private float lingeringInfection = 8f;

        private readonly List<AllyMacrophage> hosts = new List<AllyMacrophage>();
        private readonly Dictionary<AllyMacrophage, float> lingering = new Dictionary<AllyMacrophage, float>();
        private AllyMacrophage host, target;
        private Mode mode = Mode.Hidden;
        private float modeTime, shotTimer = 2f, attackTime;
        private Attack? pending;
        private AttackScheduler scheduler;
        private int hostsLost;

        public Mode CurrentMode => mode;
        public AllyMacrophage CurrentHost => host;
        public IReadOnlyList<AllyMacrophage> Macrophages { get { hosts.RemoveAll(h => h == null); return hosts; } }
        public int HostsLost => hostsLost;
        public override bool HoldsIntro => mode == Mode.Hidden && !Host.Announced;
        public override string StateName => mode + (pending.HasValue ? ":" + pending.Value : "");

        private static readonly Color Parasite = new Color(0.45f, 0.9f, 0.4f);

        public override void Begin()
        {
            scheduler = NewScheduler(1.2f);
            scheduler.Add((int)Attack.Descarga, 1.2f, AttackCooldown("descarga", 2.8f));
            scheduler.Add((int)Attack.Embestida, 0.8f, AttackCooldown("embestida", 4f));
            InteractionRule rule = EnemyInteractionSettings.Get(InteractionKind.LeishmaniaMacrofago);
            if (!rule.enabled) { Expose(false); return; }
            // Usa los macrófagos que el nivel ya tiene en su zona; si no hay, trae los suyos.
            foreach (AllyMacrophage m in AllyMacrophage.All)
                if (m != null && m.IsAlive && m.transform.position.x >= ArenaFrom - 1f && m.transform.position.x <= ArenaTo + 1f && hosts.Count < rule.maxEntities)
                    hosts.Add(m);
            int n = Mathf.Clamp(macrophageCount, 2, Mathf.Max(2, rule.maxEntities));
            for (int i = hosts.Count; i < n; i++)
            {
                float x = Mathf.Lerp(ArenaFrom + 2f, ArenaTo - 2f, n == 1 ? 0.5f : i / (float)(n - 1));
                hosts.Add(AllyMacrophage.Spawn(new Vector2(x, GroundY)));
            }
            foreach (AllyMacrophage m in hosts)
            {
                m.Died += OnHostDied;
                m.Hurt += OnHostHurt;
            }
            EnterHost(hosts[Random.Range(0, hosts.Count)]);
        }

        public override void IdleTick(float dt)
        {
            UpdateLingering(dt);
            if (mode == Mode.Hidden && host != null) Host.Teleport((Vector2)host.transform.position + Vector2.up * 0.4f);
            // Se presenta cuando estás cerca de los macrófagos (aunque siga escondida).
            if (!Host.Announced && PlayerAlive && Mathf.Abs(PlayerX - ArenaMid) < (ArenaTo - ArenaFrom) * 0.5f + 2f) Host.AnnounceNow();
        }

        public override void Tick(float dt)
        {
            if (!Alive) return;
            modeTime += dt;
            UpdateLingering(dt);
            Meters.SetIcon("escondida", mode == Mode.Hidden, StatusColors.Latency, "Zz");
            switch (mode)
            {
                case Mode.Hidden: HiddenUpdate(dt); break;
                case Mode.Exiting: ExitingUpdate(); break;
                case Mode.Exposed: ExposedUpdate(dt); break;
                case Mode.Seeking: SeekingUpdate(dt); break;
            }
        }

        // ---------------------------------------------------------------- dentro del macrófago

        private void EnterHost(AllyMacrophage m)
        {
            host = m;
            target = null;
            mode = Mode.Hidden;
            modeTime = 0f;
            pending = null;
            Health.Invulnerable = true;
            Host.SetBrainActive(false);
            Host.SetBodyShown(false);
            Host.SetMarksVisible(false);
            m.SetInfected(true, Random.value < 0.5f);
            lingering.Remove(m);
            Host.Teleport((Vector2)m.transform.position + Vector2.up * 0.4f);
        }

        private void HiddenUpdate(float dt)
        {
            if (host == null) { Expose(true); return; }
            Host.Teleport((Vector2)host.transform.position + Vector2.up * 0.4f);
            // Descarga parasitaria desde adentro (el macrófago sirve de escudo).
            shotTimer -= dt;
            if (shotTimer <= 0f && PlayerAlive)
            {
                shotTimer = AttackCooldown("descarga_oculta", 3.2f);
                Vector2 from = (Vector2)host.transform.position + Vector2.up * 1.1f;
                Own(PathogenShot.Fire(from, DirToPlayer(from) * 7f, AttackDamage("descarga", 6f), Parasite, 0.24f));
                SayOnce("refugio", "¡Te dispara desde ADENTRO de un macrófago! Es tu aliado: no le dispares. Espera a que la Leishmania salga.");
            }
            if (modeTime >= hiddenTime) { mode = Mode.Exiting; modeTime = 0f; }
        }

        private void ExitingUpdate()
        {
            if (host == null) { Expose(true); return; }
            host.Bulge(Mathf.Clamp01(modeTime / exitWarning));
            if (modeTime >= exitWarning) Expose(false);
        }

        /// <summary>Escape celular: sale del macrófago y queda vulnerable.</summary>
        private void Expose(bool forced)
        {
            if (host != null)
            {
                host.Bulge(0f);
                lingering[host] = lingeringInfection;   // el que deja queda infectado un rato
            }
            Vector2 at = host != null ? (Vector2)host.transform.position + Vector2.up * 1.2f : Center;
            host = null;
            mode = Mode.Exposed;
            modeTime = 0f;
            Health.Invulnerable = false;
            Host.SetBodyShown(true);
            Host.SetMarksVisible(true);
            Host.Teleport(at);
            ParticleFX.Play(ParticleFX.Kind.Burst, at, Parasite, 10);
            Sfx.EffectAt("Quiste_Sale", at, 0.5f);
            SayOnce(forced ? "forzada" : "escape", forced
                ? "¡Destruiste al macrófago que la escondía! Perdiste a un aliado... y ella salió igual."
                : "¡ESCAPE CELULAR! Salió del macrófago: ahora sí, ¡ANTIPARASITARIO!");
        }

        // ---------------------------------------------------------------- afuera

        private void ExposedUpdate(float dt)
        {
            if (pending.HasValue) { RunPending(dt); return; }
            Host.SetBrainActive(true);
            bool canHide = EnemyInteractionSettings.Enabled(InteractionKind.LeishmaniaMacrofago) && Macrophages.Count > 0;
            if (canHide && modeTime >= exposedTime) { StartSeeking(); return; }
            scheduler.Tick(dt);
            if (!scheduler.Ready || !PlayerAlive) return;
            int id = scheduler.Pick();
            if (id >= 0) StartAttack((Attack)id);
        }

        private void StartSeeking()
        {
            var list = new List<HostHopRules.Host>();
            int current = -1;
            foreach (AllyMacrophage m in hosts)
                list.Add(new HostHopRules.Host { X = m != null ? m.transform.position.x : 0f, Alive = m != null && m.IsAlive, Infected = m != null && m.Infected });
            int pick = HostHopRules.ChooseHost(list, current, PlayerX, (ArenaTo - ArenaFrom) + 4f, transform.position.x);
            if (pick < 0) { modeTime = 0f; return; }
            target = hosts[pick];
            mode = Mode.Seeking;
            modeTime = 0f;
            Host.SetBrainActive(false);
            SayOnce("infecta", "¡Va a INFECTAR a otro macrófago! Algunos infectados parecen sanos: fíjate en los puntitos verdes.");
        }

        private void SeekingUpdate(float dt)
        {
            if (target == null || !target.IsAlive) { mode = Mode.Exposed; modeTime = exposedTime - 1f; return; }
            Vector2 goal = (Vector2)target.transform.position + Vector2.up * 0.6f;
            Vector2 p = transform.position;
            Vector2 next = Vector2.MoveTowards(p, goal, 6f * Tuning.speedMultiplier * dt) + Vector2.up * Mathf.Sin(modeTime * 10f) * 0.02f;
            Host.Teleport(next);
            if (Vector2.Distance(next, goal) < 0.4f || modeTime > 4f) EnterHost(target);
        }

        private void StartAttack(Attack a)
        {
            Host.SetBrainActive(false);
            pending = a;
            attackTime = 0f;
            float w = AttackWindup(a == Attack.Descarga ? "descarga" : "embestida", Tuning.windup);
            if (a == Attack.Embestida) Own(Telegraph.Line(Center, Center + DirToPlayer(Center) * 6f, 0.35f, w, StatusColors.Warning));
            else Own(Telegraph.Mark(transform, new Vector2(0f, Host.BarTop + 0.9f), w, Parasite, "!"));
        }

        private Vector2 lungeDir;

        private void RunPending(float dt)
        {
            attackTime += dt;
            Attack a = pending.Value;
            float w = AttackWindup(a == Attack.Descarga ? "descarga" : "embestida", Tuning.windup);
            if (attackTime < w) { lungeDir = DirToPlayer(Center); return; }
            if (a == Attack.Descarga)
            {
                int n = AttackCount("descarga", 5);
                float baseA = Mathf.Atan2(lungeDir.y, lungeDir.x);
                for (int i = 0; i < n; i++)
                {
                    float ang = baseA + (i - (n - 1) * 0.5f) * 0.2f;
                    Own(PathogenShot.Fire(Center, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 7.5f, AttackDamage("descarga", 6f), Parasite, 0.24f));
                }
                Finish();
                return;
            }
            // Embestida corta con su flagelo.
            Host.Teleport((Vector2)transform.position + new Vector2(lungeDir.x, 0f) * 10f * dt);
            HurtPlayer(Center, 0.8f, AttackDamage("embestida", 9f), 6f);
            if (attackTime >= w + 0.4f) Finish();
        }

        private void Finish()
        {
            pending = null;
            scheduler.Delay(Tuning.recovery);
        }

        // ---------------------------------------------------------------- huéspedes

        private void UpdateLingering(float dt)
        {
            if (lingering.Count == 0) return;
            var done = new List<AllyMacrophage>();
            var keys = new List<AllyMacrophage>(lingering.Keys);
            foreach (AllyMacrophage m in keys)
            {
                if (m == null) { done.Add(m); continue; }
                lingering[m] -= dt;
                if (lingering[m] <= 0f) done.Add(m);
            }
            foreach (AllyMacrophage m in done)
            {
                lingering.Remove(m);
                if (m != null && m != host) m.SetInfected(false, false);
            }
        }

        private void OnHostHurt(AllyMacrophage m) =>
            SayOnce("aliado", "¡Le estás pegando a tu MACRÓFAGO aliado! Espera a que la Leishmania salga.");

        private void OnHostDied(AllyMacrophage m)
        {
            hostsLost++;
            hosts.Remove(m);
            lingering.Remove(m);
            if (m == host && Alive) Expose(true);
        }

        protected override void OnDied()
        {
            foreach (AllyMacrophage m in hosts) if (m != null) m.SetInfected(false, false);
            lingering.Clear();
            Say(profile != null && !string.IsNullOrEmpty(profile.lesson) ? profile.lesson :
                "La leishmaniasis la transmite el mosquito flebótomo. Se previene con mosquiteros y repelente, y se trata con antiparasitarios específicos.");
        }

        protected override void OnCleanup()
        {
            foreach (AllyMacrophage m in hosts)
            {
                if (m == null) continue;
                m.Died -= OnHostDied;
                m.Hurt -= OnHostHurt;
                m.Bulge(0f);
            }
            if (Health != null) Health.Invulnerable = false;
            if (Host != null) { Host.SetBodyShown(true); Host.SetMarksVisible(true); }
        }
    }
}
