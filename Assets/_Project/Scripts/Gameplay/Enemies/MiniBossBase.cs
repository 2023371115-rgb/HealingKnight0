using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Core.Flow;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// Base de los MINIJEFES (versiones reducidas de un jefe): H. pylori madre (Estómago), Candida (Boca) y la colonia
    /// de C. difficile (Intestino grueso). Todos tienen:
    ///  - ARENA: al entrar (de 'arenaFrom' a 'arenaTo') se cierra la pantalla y sale su barra ("MINIJEFE · nombre");
    ///  - PRESENTACIÓN (IntroTime) en la que no le entra nada; DOS FASES como mínimo (cambia a la mitad de vida);
    ///  - si mueres, la pelea se reinicia (vida llena) y la arena se abre;
    ///  - DERROTA con animación propia, mensaje y PREMIO (corazón con vida y bombas; queda en el guardado).
    /// Cada minijefe dibuja su arte con figuras básicas y define sus ataques (Fight).
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public abstract class MiniBossBase : MonoBehaviour
    {
        [SerializeField] protected float arenaFrom, arenaTo, floorY;
        [SerializeField, TextArea] protected string introMessage;
        [SerializeField, TextArea] protected string defeatMessage;
        [SerializeField] protected float rewardHeal = 35f;
        [SerializeField] protected int rewardBombs = 2;

        protected enum Stage { Waiting, Intro, Fight, Dead }

        protected Stage stage = Stage.Waiting;
        protected EnemyHealth health;
        /// <summary>
        /// Sus sonidos propios. Todos traen en su carpeta: Entra, Enfurece (cambio de fase), Golpea (te pega) y Muere;
        /// los de cada ataque los toca él mismo.
        /// </summary>
        protected BossSfx sfx;
        /// <summary>Su carpeta en Audio/Resources/SFX.</summary>
        protected abstract string SoundBank { get; }
        protected Hurtbox hurtbox;
        protected PlayerController player;
        protected Transform art;
        protected float stageTime, age, contactCooldown;
        protected int phase = 1;
        protected Vector3 home;
        protected readonly List<GameObject> spawned = new List<GameObject>();
        private bool subscribed;

        protected virtual float IntroTime => 2.2f;
        protected virtual float Phase2At => 0.5f;
        /// <summary>Fase actual (por omisión: 2 debajo de Phase2At). Los que tienen tres fases o fases por estado la cambian.</summary>
        protected virtual int ComputePhase() => health.Health01 <= Phase2At ? 2 : 1;
        /// <summary>Letrero al cambiar de fase (null = sin letrero, p. ej. al regresar a una fase anterior).</summary>
        protected virtual string PhaseBanner(int newPhase) => newPhase > 1 ? "¡FASE " + newPhase + "!" : null;
        /// <summary>Letrero al terminar (el mastocito no se "vence": se calma).</summary>
        protected virtual string DefeatBanner => "¡MINIJEFE VENCIDO!";
        protected virtual string RewardMessage => $"NODO: ¡Minijefe vencido! +Vida y +{rewardBombs} bombas.";
        protected virtual string BarName => "MINIJEFE · " + (health != null && health.Data != null ? health.Data.displayName : name);
        protected bool PlayerAlive => player != null && player.Health.IsAlive;
        protected float ArenaMid => (arenaFrom + arenaTo) * 0.5f;
        public bool Fighting => stage == Stage.Fight;
        /// <summary>Sin premio ni guardado al terminar (solo para las pruebas automáticas).</summary>
        internal bool SkipRewardForTests { get; set; }
        /// <summary>Dónde empieza su arena y a qué altura está su piso (para la Sala de jefes).</summary>
        public float ArenaFrom => arenaFrom;
        public float Floor => floorY;

        public void Configure(float from, float to, float floor)
        {
            arenaFrom = from;
            arenaTo = to;
            floorY = floor;
        }

        protected virtual void Awake()
        {
            health = GetComponent<EnemyHealth>();
            sfx = BossSfx.For(this, SoundBank);
            hurtbox = GetComponent<Hurtbox>();
            home = transform.position;
            art = new GameObject("Dibujo").transform;
            art.SetParent(transform, false);
            BuildArt();
            health.Invulnerable = true;
            health.DeathAnimTime = 1.6f;
            health.Died += OnDiedInternal;
        }

        protected virtual void OnDestroy()
        {
            if (player != null && subscribed) player.Respawned -= OnPlayerRespawned;
            ClearSpawned();
        }

        // ---------------------------------------------------------------- lo que define cada minijefe

        protected abstract void BuildArt();
        protected abstract void Fight(float dt);
        protected virtual void Idle(float dt) { }
        protected virtual void IntroUpdate(float k) { }
        protected virtual void OnFightStart() { }
        protected virtual void OnPhaseChanged(int newPhase) { }
        protected virtual void OnResetFight() { }
        /// <summary>Justo al morir, antes de limpiar lo que soltó (para efectos de derrota propios).</summary>
        protected virtual void OnDefeated() { }
        protected virtual void DefeatUpdate(float k) { if (art != null) art.localScale = Vector3.one * Mathf.Max(0f, 1f - k); }
        protected virtual void Animate(float dt) { }

        // ---------------------------------------------------------------- ciclo

        protected virtual void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            stageTime += dt;
            if (contactCooldown > 0f) contactCooldown -= dt;
            TrackPlayer();
            Animate(dt);
            spawned.RemoveAll(g => g == null);

            switch (stage)
            {
                case Stage.Waiting:
                    Idle(dt);
                    if (PlayerAlive && player.Position.x > arenaFrom + 0.5f && player.Position.x < arenaTo - 0.5f && Mathf.Abs(player.Position.y - floorY) < 7f)
                        StartIntro();
                    break;
                case Stage.Intro:
                    IntroUpdate(Mathf.Clamp01(stageTime / IntroTime));
                    if (stageTime >= IntroTime)
                    {
                        stage = Stage.Fight;
                        stageTime = 0f;
                        health.Invulnerable = false;
                        OnFightStart();
                    }
                    break;
                case Stage.Fight:
                    if (!PlayerAlive) break;
                    int p = ComputePhase();
                    if (p != phase)
                    {
                        phase = p;
                        string banner = PhaseBanner(p);
                        if (!string.IsNullOrEmpty(banner))
                        {
                            SpeedBanner.Show(banner, new Color(1f, 0.55f, 0.35f), 1.1f);
                            sfx.Play("Enfurece");
                        }
                        OnPhaseChanged(p);
                    }
                    Fight(dt);
                    break;
                case Stage.Dead:
                    DefeatUpdate(Mathf.Clamp01(stageTime / Mathf.Max(0.1f, health.DeathAnimTime)));
                    break;
            }
        }

        private void TrackPlayer()
        {
            if (player == PlayerController.Current && player != null) return;
            if (player != null && subscribed) player.Respawned -= OnPlayerRespawned;
            player = PlayerController.Current;
            subscribed = false;
            if (player != null) { player.Respawned += OnPlayerRespawned; subscribed = true; }
        }

        private void StartIntro()
        {
            stage = Stage.Intro;
            stageTime = 0f;
            phase = 1;
            WalkableArea.Lock(arenaFrom, arenaTo);
            GameplayEvents.RaiseBossStarted(BarName, health);
            if (!string.IsNullOrEmpty(introMessage)) GameplayEvents.RaiseMessage(introMessage);
            SpeedBanner.Show("¡MINIJEFE!", new Color(1f, 0.75f, 0.3f), 1.3f);
            sfx.Play("Entra");
        }

        private void OnPlayerRespawned(Vector2 at)
        {
            if (stage != Stage.Intro && stage != Stage.Fight) return;
            WalkableArea.Unlock();
            GameplayEvents.RaiseBossEnded();
            ClearSpawned();
            sfx.CancelAll();
            health.SetHealth01(1f);
            health.Invulnerable = true;
            phase = 1;
            transform.position = home;
            OnResetFight();
            stage = Stage.Waiting;
            stageTime = 0f;
        }

        private void OnDiedInternal(EnemyHealth _)
        {
            stage = Stage.Dead;
            stageTime = 0f;
            WalkableArea.Unlock();
            GameplayEvents.RaiseBossEnded();
            OnDefeated();
            ClearSpawned();
            if (!string.IsNullOrEmpty(defeatMessage)) GameplayEvents.RaiseMessage(defeatMessage);
            SpeedBanner.Show(DefeatBanner, new Color(1f, 0.85f, 0.35f), 1.6f);
            ParticleFX.Play(ParticleFX.Kind.Explosion, transform.position, new Color(1f, 0.9f, 0.5f), 24);
            Sfx.Effect("Secuencia_Correcta", 0.9f);
            if (SkipRewardForTests) return;   // las pruebas no deben tocar el guardado del jugador
            GameSession.FindSecret("minijefe_" + (health.Data != null ? health.Data.name.ToLowerInvariant() : name));
            float x = Mathf.Clamp(transform.position.x, arenaFrom + 1.5f, arenaTo - 1.5f);
            EliteEnemy.SpawnReward(new Vector2(x, floorY + 1.3f), rewardHeal, rewardBombs, RewardMessage);
        }

        // ---------------------------------------------------------------- utilidades

        protected void Own(GameObject go) { if (go != null) spawned.Add(go); }

        protected void ClearSpawned()
        {
            foreach (GameObject g in spawned) if (g != null) Destroy(g);
            spawned.Clear();
        }

        /// <summary>Daña al jugador si su hurtbox toca el círculo ('sound' = cómo suena el golpe si de verdad le pega).</summary>
        protected bool HurtPlayer(Vector2 center, float radius, float damage, float knockback, bool blockable = true, string sound = "Golpea")
        {
            if (!PlayerAlive) return false;
            Hurtbox box = player.GetComponent<Hurtbox>();
            if (box == null || !box.OverlapsCircle(center, radius)) return false;
            DamageInfo info = DamageInfo.Create(damage, DamageKind.Contact, Team.Enemy, center);
            info.knockback = knockback;
            info.blockable = blockable;
            if (box.Damageable.ApplyDamage(info).outcome == HitOutcome.Damaged) sfx.Play(sound, box.Center);
            return true;
        }

        /// <summary>Daño por tocar el cuerpo (con espera entre golpes).</summary>
        protected void ContactDamage(Vector2 center, float radius, float damage)
        {
            if (contactCooldown > 0f || health.Invulnerable) return;
            if (HurtPlayer(center, radius, damage, 5f)) contactCooldown = 1f;
        }

        protected float ClampArena(float x, float margin = 1.2f) => Mathf.Clamp(x, arenaFrom + margin, arenaTo - margin);

        /// <summary>Distancia del punto 'p' al segmento a-b.</summary>
        protected static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>Gota en arco (ácido, espora, toxina): avisa al caer.</summary>
        protected class Lob : MonoBehaviour
        {
            private Vector2 velocity;
            private float damage, gravity = 14f, radius, life = 4f;
            private System.Action<Vector2> landed;
            private string soundBank, sound;

            /// <summary>Cómo suena al caer o al pegarte (carpeta del jefe y evento).</summary>
            public Lob Sound(string bank, string evento)
            {
                soundBank = bank;
                sound = evento;
                return this;
            }

            public static Lob Throw(Vector2 from, Vector2 target, float time, float damage, Color color, float size, System.Action<Vector2> onLand)
            {
                var go = new GameObject("Gota");
                go.transform.position = from;
                Lob l = go.AddComponent<Lob>();
                time = Mathf.Max(0.35f, time);
                l.velocity = new Vector2((target.x - from.x) / time, (target.y - from.y + 0.5f * l.gravity * time * time) / time);
                l.damage = damage;
                l.radius = size * 0.5f;
                l.landed = onLand;
                CodeSprites.Add(go.transform, CodeSprites.Glow, new Color(color.r, color.g, color.b, 0.4f), 29, Vector2.zero, Vector2.one * size * 2f, "Brillo");
                CodeSprites.Add(go.transform, CodeSprites.Circle, Color.Lerp(color, Color.black, 0.5f), 30, Vector2.zero, Vector2.one * size * 1.15f, "Contorno");
                CodeSprites.Add(go.transform, CodeSprites.Circle, color, 31, Vector2.zero, Vector2.one * size, "Gota");
                return l;
            }

            private void Update()
            {
                float dt = Time.deltaTime;
                life -= dt;
                if (life <= 0f) { Destroy(gameObject); return; }
                velocity.y -= gravity * dt;
                Vector2 from = transform.position, to = from + velocity * dt;
                if (velocity.y < 0f)
                {
                    RaycastHit2D hit = Physics2D.Linecast(from, to, 1 << 6);
                    if (hit.collider != null)
                    {
                        if (sound != null) BossSfx.At(soundBank, sound, hit.point, 0.55f);
                        landed?.Invoke(hit.point);
                        Destroy(gameObject);
                        return;
                    }
                }
                transform.position = to;
                PlayerController p = PlayerController.Current;
                if (p == null || !p.Health.IsAlive) return;
                Hurtbox box = p.GetComponent<Hurtbox>();
                if (box == null || !box.OverlapsCircle(to, radius)) return;
                DamageInfo info = DamageInfo.Create(damage, DamageKind.Projectile, Team.Enemy, to);
                info.knockback = 2.5f;
                box.Damageable.ApplyDamage(info);
                if (sound != null) BossSfx.At(soundBank, sound, to, 0.75f);
                landed?.Invoke(new Vector2(to.x, to.y));
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// Cosa que se puede romper a balazos (hifa, espora, pseudomembrana...): IDamageable + Hurtbox con poca vida.
        /// Las cápsulas que no la rompen siguen de largo si 'blocksShots' es falso; si es verdadero, la detienen.
        /// </summary>
        protected class Breakable : MonoBehaviour, IDamageable
        {
            public float hp = 10f;
            public bool blocksShots;
            public System.Action<Breakable> broken;
            public System.Action<DamageInfo> hit;
            private float maxHp;
            private SpriteRenderer flash;

            public Team Team => Team.Enemy;
            public bool IsAlive => hp > 0f;
            public float Health01 => maxHp > 0f ? hp / maxHp : 0f;

            public static Breakable Add(GameObject go, float hp, Vector2 boxSize, Vector2 boxOffset, bool blocksShots)
            {
                Breakable b = go.AddComponent<Breakable>();
                b.hp = b.maxHp = hp;
                b.blocksShots = blocksShots;
                Hurtbox box = go.AddComponent<Hurtbox>();
                box.SetBox(boxOffset, boxSize);
                return b;
            }

            public void SetFlash(SpriteRenderer r) => flash = r;

            public HitResult ApplyDamage(DamageInfo info)
            {
                if (hp <= 0f || info.sourceTeam != Team.Player) return HitResult.Ignored;
                hit?.Invoke(info);
                hp -= Mathf.Max(1f, info.amount);
                if (flash != null) flash.color = Color.white;
                if (hp <= 0f)
                {
                    ParticleFX.Play(ParticleFX.Kind.Burst, transform.position, new Color(1f, 0.95f, 0.8f), 8);
                    broken?.Invoke(this);
                    return new HitResult { outcome = HitOutcome.Killed, effectiveness = Effectiveness.Effective, damageDealt = info.amount };
                }
                if (!blocksShots) return new HitResult { outcome = HitOutcome.Damaged, effectiveness = Effectiveness.Effective, damageDealt = info.amount };
                return new HitResult { outcome = HitOutcome.Damaged, effectiveness = Effectiveness.Partial, damageDealt = info.amount };
            }
        }
    }
}
