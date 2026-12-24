using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Enemies.Rules;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// Segunda barra de la barra del jefe (abajo, más delgada): irritación, membrana, fusión, inflamación...
    /// Con 'ReplacesHealth' la barra grande muestra ESTE valor en lugar de la vida (el mastocito: se gana bajando su
    /// irritación, no su vida).
    /// </summary>
    public interface IBossMeter
    {
        bool MeterVisible { get; }
        float Meter01 { get; }
        string MeterLabel { get; }
        Color MeterColor { get; }
        bool ReplacesHealth { get; }
    }

    /// <summary>
    /// Base de los MINIJEFES con perfil (respiratorio y nervioso): MiniBossBase (arena, presentación, reinicio al
    /// morir, premio) + el PERFIL (valores editables, medicamentos, textos) + indicadores + segunda barra opcional.
    /// </summary>
    public abstract class ProfiledMiniBoss : MiniBossBase, IProfiledEnemy, IBossMeter
    {
        [SerializeField] protected EnemyProfile profile;

        private static readonly EnemyTuning DefaultTuning = new EnemyTuning();
        private readonly HashSet<string> said = new HashSet<string>();
        protected StatusMeters meters;
        protected AttackScheduler attacks;

        public EnemyProfile Profile => profile;
        public void SetProfile(EnemyProfile p) => profile = p;
        /// <summary>Estado actual (para depurar y para las pruebas).</summary>
        public abstract string StateName { get; }
        public int Phase => phase;
        public bool InFight => stage == Stage.Fight;
        public bool Defeated => stage == Stage.Dead;

        public virtual bool MeterVisible => false;
        public virtual float Meter01 => 0f;
        public virtual string MeterLabel => "";
        public virtual Color MeterColor => Color.white;
        public virtual bool ReplacesHealth => false;

        protected EnemyTuning Tuning => profile != null && profile.tuning != null ? profile.tuning : DefaultTuning;
        protected Color MainColor => profile != null ? profile.visual.color : Color.white;

        protected override void Awake()
        {
            base.Awake();
            if (profile != null && profile.reward != null)
            {
                rewardHeal = profile.reward.heal;
                rewardBombs = profile.reward.bombs;
            }
            if (profile != null && string.IsNullOrEmpty(introMessage)) introMessage = profile.intro;
            if (profile != null && string.IsNullOrEmpty(defeatMessage)) defeatMessage = profile.defeatMessage;
            meters = StatusMeters.Attach(transform, MetersHeight, 2.2f);
            health.Hit += OnBossHit;
        }

        protected override void OnDestroy()
        {
            if (health != null) health.Hit -= OnBossHit;
            PlayerAfflictions.Clear(this);
            base.OnDestroy();
        }

        /// <summary>Altura de los indicadores sobre sus pies.</summary>
        protected virtual float MetersHeight => 3.4f;

        protected virtual void OnBossHit(DamageInfo info, HitResult result) { }

        protected override void OnDefeated()
        {
            PlayerAfflictions.Clear(this);
            if (meters != null) meters.HideAll();
        }

        protected override void OnResetFight()
        {
            PlayerAfflictions.Clear(this);
            if (meters != null) meters.HideAll();
        }

        protected MedicationEffect ResponseTo(DamageInfo info) =>
            profile != null && info.medication != null ? profile.Response(info.medication) : null;

        protected bool Is(DamageInfo info, MedicationResponse response)
        {
            MedicationEffect m = ResponseTo(info);
            return m != null && m.response == response;
        }

        protected float AttackDamage(string id, float fallback) => profile != null ? profile.AttackDamage(id, fallback) : fallback;
        protected float AttackWindup(string id, float fallback) => profile != null ? profile.AttackWindup(id, fallback) : fallback;
        protected int AttackCount(string id, int fallback) => profile != null ? profile.AttackCount(id, fallback) : fallback;
        protected float AttackCooldown(string id, float fallback) => profile != null ? profile.AttackCooldown(id, fallback) : fallback;

        protected AttackScheduler NewScheduler(float firstDelay = 1.2f) =>
            new AttackScheduler(Tuning.attackInterval, (GetHashCode() & 0x7fffffff) + 31, firstDelay);

        protected void Say(string text)
        {
            if (!string.IsNullOrEmpty(text)) GameplayEvents.RaiseMessage(text);
        }

        protected void SayOnce(string key, string text)
        {
            if (said.Add(key)) Say(text);
        }

        protected Vector2 PlayerCenter => PlayerAlive ? player.Motor.Center : (Vector2)transform.position;

        /// <summary>La fase que le toca ahora mismo (según su propia regla).</summary>
        public int ComputedPhase => ComputePhase();

        // ---------------------------------------------------------------- para las pruebas (sin jugador en escena)

        /// <summary>Empieza la pelea ya (sin esperar a que entres a la arena ni la presentación).</summary>
        internal void BeginFightNow()
        {
            stage = Stage.Fight;
            stageTime = 0f;
            health.Invulnerable = false;
            OnFightStart();
        }

        /// <summary>Avanza la pelea 'dt' segundos aunque no haya jugador (las pruebas no tienen a Knight).</summary>
        internal void SimulateFight(float dt)
        {
            if (stage != Stage.Fight) return;
            age += dt;
            stageTime += dt;
            int p = ComputePhase();
            if (p != phase)
            {
                phase = p;
                OnPhaseChanged(p);
            }
            Fight(dt);
        }
    }
}
