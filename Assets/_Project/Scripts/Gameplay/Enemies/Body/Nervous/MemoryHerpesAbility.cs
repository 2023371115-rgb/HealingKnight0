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
    /// N-05 HERPES DE LA MEMORIA (élite del Hipocampo). La encefalitis por herpes simple daña el lóbulo temporal y el
    /// HIPOCAMPO, donde se guardan los recuerdos: confunde y hace olvidar. Es una urgencia y se trata con antiviral.
    /// Sus ataques alteran lo que "recuerdas" del juego, siempre con AVISO y por poco tiempo (PlayerAfflictions):
    ///  - esconde el HUD, crea falsos objetos de curación, invierte los controles un momento, oculta los avisos de sus
    ///    propios ataques y repite ataques anteriores como ECO NEURAL.
    ///  - Todo se restaura solo; un golpe de ANTIVIRAL lo restaura al momento, y al morir se quita todo.
    /// </summary>
    public class MemoryHerpesAbility : EliteAbility
    {
        private enum Attack { Rafaga, OcultarHud, Falsos, Invertir, Ocultos, Eco }

        private struct Recorded
        {
            public Vector2 from, velocity;
            public float time;
        }

        [SerializeField] private float invertSeconds = 2.5f;
        [SerializeField] private float hiddenIndicatorsSeconds = 6f;
        [SerializeField] private int maxFakes = 2;

        private AttackScheduler scheduler;
        private Attack? pending;
        private float attackTime, hiddenUntil;
        private readonly List<Recorded> memory = new List<Recorded>();
        private readonly List<FakePickup> fakes = new List<FakePickup>();

        public bool IndicatorsHidden => Time.time < hiddenUntil;
        public int FakesAlive { get { fakes.RemoveAll(f => f == null); return fakes.Count; } }
        public override string StateName => (pending.HasValue ? "Ataque:" + pending.Value : "Flota") + (IndicatorsHidden ? " (avisos ocultos)" : "");

        private static readonly Color Memory = new Color(0.7f, 0.5f, 1f);

        public override void Begin()
        {
            scheduler = NewScheduler(1.6f);
            scheduler.Add((int)Attack.Rafaga, 1.4f, AttackCooldown("rafaga", 2.5f));
            scheduler.Add((int)Attack.OcultarHud, 0.8f, AttackCooldown("hud", 12f), () => !PlayerAfflictions.HudHidden);
            scheduler.Add((int)Attack.Falsos, 0.8f, AttackCooldown("falsos", 10f), () => FakesAlive < maxFakes);
            scheduler.Add((int)Attack.Invertir, 0.7f, AttackCooldown("invertir", 11f), () => !PlayerAfflictions.ControlsInverted);
            scheduler.Add((int)Attack.Ocultos, 0.6f, AttackCooldown("ocultos", 14f), () => !IndicatorsHidden);
            scheduler.Add((int)Attack.Eco, 0.8f, AttackCooldown("eco", 8f), () => memory.Count > 0);
        }

        public override void Tick(float dt)
        {
            if (!Alive) return;
            Meters.SetIcon("ocultos", IndicatorsHidden, Memory, "?");
            Meters.SetIcon("hud", PlayerAfflictions.HudHidden, StatusColors.Warning, "H");
            Meters.SetIcon("invertido", PlayerAfflictions.ControlsInverted, StatusColors.Warning, "<>");
            if (pending.HasValue) { RunPending(dt); return; }
            Host.SetBrainActive(true);
            scheduler.Tick(dt);
            if (!scheduler.Ready || !PlayerAlive) return;
            int id = scheduler.Pick();
            if (id >= 0) StartAttack((Attack)id);
        }

        private static string Key(Attack a) =>
            a == Attack.Rafaga ? "rafaga" : a == Attack.OcultarHud ? "hud" : a == Attack.Falsos ? "falsos" : a == Attack.Invertir ? "invertir" : a == Attack.Ocultos ? "ocultos" : "eco";

        private void StartAttack(Attack a)
        {
            Host.SetBrainActive(false);
            pending = a;
            attackTime = 0f;
            float w = AttackWindup(Key(a), Tuning.windup + 0.2f);
            // Los efectos sobre Knight SIEMPRE avisan; los avisos de sus disparos se pueden ocultar (pero suena).
            switch (a)
            {
                case Attack.OcultarHud:
                    Own(Telegraph.Mark(Player.transform, new Vector2(0f, 2.4f), w, StatusColors.Warning, "H"));
                    break;
                case Attack.Invertir:
                    Own(Telegraph.Mark(Player.transform, new Vector2(0f, 2.4f), w, StatusColors.Warning, "<>"));
                    break;
                default:
                    if (IndicatorsHidden) Sfx.EffectAt("Virus_Prepara", Center, 0.6f);
                    else Own(Telegraph.Mark(transform, new Vector2(0f, Host.BarTop + 0.9f), w, Memory, "!"));
                    break;
            }
        }

        private void RunPending(float dt)
        {
            attackTime += dt;
            Attack a = pending.Value;
            if (attackTime < AttackWindup(Key(a), Tuning.windup + 0.2f)) return;
            switch (a)
            {
                case Attack.Rafaga: Burst(); break;
                case Attack.OcultarHud:
                    PlayerAfflictions.Apply(Affliction.HudHidden, Tuning.effectDuration, this);
                    SayOnce("hud", "¡Te BORRÓ el HUD de la memoria! Vuelve en unos segundos (o al darle con ANTIVIRAL). El herpes daña el hipocampo, donde se guardan los recuerdos.");
                    break;
                case Attack.Falsos: SpawnFakes(); break;
                case Attack.Invertir:
                    PlayerAfflictions.Apply(Affliction.ControlsInverted, invertSeconds, this);
                    SayOnce("invertir", "¡Controles al revés un momento! La encefalitis confunde. Ya se te pasa.");
                    break;
                case Attack.Ocultos:
                    hiddenUntil = Time.time + hiddenIndicatorsSeconds;
                    SayOnce("ocultos", "Ya no se ven los avisos de sus ataques... pero se OYEN. Escucha antes de cada disparo.");
                    break;
                case Attack.Eco: Echo(); break;
            }
            pending = null;
            scheduler.Delay(Tuning.recovery);
        }

        private void Burst()
        {
            int n = AttackCount("rafaga", 3);
            Vector2 d = DirToPlayer(Center);
            float baseA = Mathf.Atan2(d.y, d.x);
            for (int i = 0; i < n; i++)
            {
                float a = baseA + (i - (n - 1) * 0.5f) * 0.18f;
                Vector2 v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 8f;
                Own(PathogenShot.Fire(Center, v, AttackDamage("rafaga", 7f), Memory, 0.3f));
                memory.Add(new Recorded { from = Center, velocity = v, time = Time.time });
            }
            while (memory.Count > 9) memory.RemoveAt(0);
            Sfx.EffectAt("Virus_Poliovirus_Disparo", Center, 0.5f);
        }

        /// <summary>Eco neural: repite (como fantasmas) los últimos disparos desde donde los hizo.</summary>
        private void Echo()
        {
            foreach (Recorded r in memory)
            {
                PathogenShot s = PathogenShot.Fire(r.from, r.velocity * 0.9f, AttackDamage("eco", 5f), new Color(Memory.r, Memory.g, Memory.b, 0.55f), 0.3f);
                Own(s);
            }
            ParticleFX.Play(ParticleFX.Kind.Sparkle, Center, Memory, 10);
            SayOnce("eco", "¡ECO NEURAL! Repite ataques que ya hizo, desde donde los hizo. Recuerda dónde estaba.");
        }

        private void SpawnFakes()
        {
            for (int i = 0; i < maxFakes && FakesAlive < maxFakes; i++)
            {
                float x = Host.ClampToArena(PlayerX + (i == 0 ? -3f : 3f));
                FakePickup f = FakePickup.Spawn(new Vector2(x, GroundY + 1.1f), Memory, 16f, p =>
                {
                    Combat.Hurtbox box = p.GetComponent<Combat.Hurtbox>();
                    if (box != null)
                    {
                        DamageInfo info = DamageInfo.Create(AttackDamage("falsos", 5f), DamageKind.Contact, Team.Enemy, p.Motor.Center);
                        box.Damageable.ApplyDamage(info);
                    }
                    SayOnce("falso", "¡Era un RECUERDO FALSO! No curaba. Los falsos parpadean morado a ratos.");
                });
                fakes.Add(f);
                Own(f);
            }
        }

        protected override void OnHit(DamageInfo info, HitResult result)
        {
            if (info.sourceTeam != Team.Player || !result.Landed) return;
            MedicationEffect r = ResponseTo(info);
            if (r == null || r.response != MedicationResponse.Interrupt) return;
            bool had = PlayerAfflictions.HudHidden || PlayerAfflictions.ControlsInverted || IndicatorsHidden;
            PlayerAfflictions.Clear(this);
            hiddenUntil = 0f;
            if (had) SayOnce("antiviral", "¡El ANTIVIRAL frenó al virus y te devolvió la memoria! (En la vida real se da lo antes posible.)");
        }

        protected override void OnDied()
        {
            foreach (FakePickup f in fakes) if (f != null) f.Pop();
            fakes.Clear();
            Say(profile != null && !string.IsNullOrEmpty(profile.lesson) ? profile.lesson :
                "La encefalitis por herpes es una urgencia: fiebre, confusión y cambios de conducta. Se trata con antiviral cuanto antes.");
        }
    }
}
