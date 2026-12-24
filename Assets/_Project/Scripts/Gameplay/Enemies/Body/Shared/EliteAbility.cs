using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Enemies.Rules;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// HABILIDAD de un élite (un componente por patógeno, junto a EliteEnemy). EliteEnemy pone lo común (sello, aviso,
    /// música, premio) y le pasa: el arranque (Begin), cada cuadro ya presentado (Tick) o antes (IdleTick), los golpes
    /// (DamageScale, Swallows, OnHit), la muerte (OnDied) y la limpieza (Cleanup, idempotente).
    /// Lee sus valores del PERFIL (EnemyProfile); si no hay perfil usa los de omisión. Todo lo que crea se registra con
    /// Own() y se destruye al morir o desactivarse: nada queda huérfano.
    /// </summary>
    [RequireComponent(typeof(EliteEnemy))]
    public abstract class EliteAbility : MonoBehaviour, IProfiledEnemy
    {
        [SerializeField] protected EnemyProfile profile;

        private static readonly EnemyTuning DefaultTuning = new EnemyTuning();
        private readonly List<GameObject> owned = new List<GameObject>();
        private readonly HashSet<string> said = new HashSet<string>();
        private bool cleaned;

        public EnemyProfile Profile => profile;
        /// <summary>Estado actual (para depurar y para las pruebas).</summary>
        public abstract string StateName { get; }
        /// <summary>true = no presentarse solo al acercarte (se presenta al revelarse: Host.AnnounceNow()).</summary>
        public virtual bool HoldsIntro => false;

        protected EliteEnemy Host { get; private set; }
        protected EnemyHealth Health { get; private set; }
        protected EnemyBrain Brain => Host != null ? Host.BrainRef : null;
        protected CharacterMotor2D Motor => Host != null ? Host.MotorRef : null;
        protected PlayerController Player => PlayerController.Current;
        protected bool PlayerAlive => Player != null && Player.Health != null && Player.Health.IsAlive;
        protected bool Alive => Health != null && Health.IsAlive;
        protected EnemyTuning Tuning => profile != null && profile.tuning != null ? profile.tuning : DefaultTuning;
        protected StatusMeters Meters { get; private set; }
        protected Color MainColor => profile != null ? profile.visual.color : Host != null ? Host.AuraColor : Color.white;
        protected Vector2 Center => (Vector2)transform.position + Vector2.up * (Host != null ? Host.BodyCenterY : 0.6f);
        protected float GroundY => Host != null ? Host.FloorY : transform.position.y;
        protected float ArenaFrom => Host != null && Host.HasLeashArea ? Host.LeashFrom : transform.position.x - 10f;
        protected float ArenaTo => Host != null && Host.HasLeashArea ? Host.LeashTo : transform.position.x + 10f;
        protected float ArenaMid => (ArenaFrom + ArenaTo) * 0.5f;
        protected float PlayerX => PlayerAlive ? Player.Position.x : transform.position.x;
        protected int OwnedCount { get { owned.RemoveAll(g => g == null); return owned.Count; } }

        public void SetProfile(EnemyProfile p) => profile = p;

        internal void Bind(EliteEnemy host)
        {
            Host = host;
            Health = host.Health;
            cleaned = false;
            float width = Mathf.Clamp(host.BodyWidth * 0.9f, 1.2f, 2.4f);
            Meters = StatusMeters.Attach(transform, host.BarTop + 0.3f, width);
        }

        // ---------------------------------------------------------------- lo que define cada élite

        public virtual void Begin() { }
        public virtual void IdleTick(float dt) { }
        public abstract void Tick(float dt);
        public virtual float DamageScale(DamageInfo info) => 1f;
        public virtual bool Swallows(DamageInfo info) => false;
        protected virtual void OnHit(DamageInfo info, HitResult result) { }
        protected virtual void OnDied() { }
        protected virtual void OnCleanup() { }

        internal void HandleHit(DamageInfo info, HitResult result) => OnHit(info, result);

        internal void Died() => OnDied();

        internal void Cleanup()
        {
            if (cleaned) return;
            cleaned = true;
            OnCleanup();
            foreach (GameObject g in owned) if (g != null) Destroy(g);
            owned.Clear();
            PlayerAfflictions.Clear(this);
        }

        // ---------------------------------------------------------------- utilidades

        protected T Own<T>(T component) where T : Component
        {
            if (component != null) owned.Add(component.gameObject);
            return component;
        }

        protected GameObject Own(GameObject go)
        {
            if (go != null) owned.Add(go);
            return go;
        }

        /// <summary>Cómo reacciona al medicamento del golpe (null = solo daño normal o sin medicamento).</summary>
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

        /// <summary>Selector de ataques con los valores del perfil (cada élite agrega sus opciones).</summary>
        protected AttackScheduler NewScheduler(float firstDelay = 1.5f) =>
            new AttackScheduler(Tuning.attackInterval, (GetHashCode() & 0x7fffffff) + 17, firstDelay);

        protected void Say(string text)
        {
            if (!string.IsNullOrEmpty(text)) GameplayEvents.RaiseMessage(text);
        }

        /// <summary>Mensaje de NODO una sola vez por élite.</summary>
        protected void SayOnce(string key, string text)
        {
            if (said.Add(key)) Say(text);
        }

        protected bool HurtPlayer(Vector2 center, float radius, float damage, float knockback) =>
            Host != null && Host.HurtPlayerCircle(center, radius, damage, knockback);

        private readonly List<EnemyHealth> minions = new List<EnemyHealth>();

        protected int MinionsAlive { get { minions.RemoveAll(m => m == null || !m.IsAlive); return minions.Count; } }

        /// <summary>
        /// Suelta un enemigo de los suyos (Host.SpawnPrefab/SpawnData): viriones, refuerzos, crías. Respeta el tope
        /// 'max' y se borran con el élite (no se acumulan). Devuelve null si no se pudo.
        /// </summary>
        protected EnemyHealth SpawnMinion(Vector2 at, int max, Vector2 launch = default)
        {
            if (Host == null || Host.SpawnPrefab == null || MinionsAlive >= max) return null;
            EnemyHealth m = Instantiate(Host.SpawnPrefab, at, Quaternion.identity);
            if (Host.SpawnData != null) m.Configure(Host.SpawnData, Health != null ? Health.Table : null);
            EnemyBrain b = m.GetComponent<EnemyBrain>();
            if (b != null)
            {
                if (Host.SpawnData != null) b.Configure(Host.SpawnData);
                b.MarkOffspring();
            }
            CharacterMotor2D mm = m.GetComponent<CharacterMotor2D>();
            if (mm != null && launch != default) mm.SetVelocity(launch);
            minions.Add(m);
            Own(m.gameObject);
            return m;
        }

        protected Vector2 DirToPlayer(Vector2 from)
        {
            if (!PlayerAlive) return Vector2.right;
            Vector2 d = Player.Motor.Center - from;
            return d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.right;
        }
    }
}
