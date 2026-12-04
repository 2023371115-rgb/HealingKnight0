using System;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Movement;
using UnityEngine;

namespace HealingKnight.Gameplay.Combat
{
    /// <summary>Parámetros de un disparo.</summary>
    public struct ProjectileShot
    {
        public Vector2 origin;
        public Vector2 direction;       // normalizada (8 direcciones para el jugador)
        public float speed;
        public float range;
        public float damage;
        public float knockback;
        public float radius;
        public Team sourceTeam;
        public Team targetTeam;
        public MedicationData medication; // null en proyectiles enemigos
        public Color color;
        public LayerMask groundMask;     // se destruye al tocar el escenario
        public float gravity;            // > 0 = cae en arco (ácido, gotitas)
        public float slowMultiplier;     // > 0 = al pegarle al jugador lo frena (poliovirus)
        public float slowDuration;
        // Estilo de la cápsula (MedicationData, "Cómo dispara"):
        public int pierce;               // enemigos extra que atraviesa
        public int chain;                // rebotes hacia otro enemigo cercano
        public float splashRadius;       // daño alrededor al pegar
        public float splashFactor;
        public float stunTime;           // aturde a enemigos comunes
    }

    /// <summary>
    /// Cápsula de medicamento o proyectil enemigo: viaja en línea recta en la dirección del disparo.
    /// Si el medicamento es ineficaz, rebota en gris (GDD 5.7). Lo administra un pool.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Rebote (medicamento ineficaz)")]
        [SerializeField] private float bounceDuration = 0.3f;
        [SerializeField] private float bounceSpeedFactor = 0.4f;
        [SerializeField] private Color bounceColor = new Color(0.6f, 0.6f, 0.6f, 1f);

        private ProjectileShot shot;
        private float travelled;
        private bool bouncing;
        private float bounceTimer;
        private Vector2 bounceVelocity;
        private Action<Projectile> onFinished;
        private bool finished;
        private Vector2 velocity;
        private Vector3 baseScale = Vector3.one;
        private bool scaleRead;
        private int pierceLeft, chainLeft;
        private readonly System.Collections.Generic.List<Hurtbox> struck = new System.Collections.Generic.List<Hurtbox>(4);
        private static readonly System.Collections.Generic.List<Hurtbox> query = new System.Collections.Generic.List<Hurtbox>(16);

        private static readonly Color EnamelColor = new Color(0.95f, 0.98f, 1f, 1f);
        private static bool toldEnamel;

        public static event Action<Projectile, HitResult> AnyHit;

        /// <summary>Disparos que van volando ahora (para obstáculos que se tratan sin ser enemigos, como las bolas de moco).</summary>
        public static readonly System.Collections.Generic.List<Projectile> Flying = new System.Collections.Generic.List<Projectile>();
        public MedicationData Medication => shot.medication;
        public Vector2 Position => transform.position;

        /// <summary>Para que algo que no es enemigo "absorba" el disparo (y lo quite).</summary>
        public void Consume() => Finish();

        /// <summary>De quién es el disparo (para cargar las bombas solo con disparos del jugador).</summary>
        public Team SourceTeam => shot.sourceTeam;

        /// <summary>Sonido del impacto de las cápsulas del jugador: el del medicamento o el rebote si fue ineficaz.</summary>
        private void PlayHitSound(HitResult result)
        {
            if (shot.sourceTeam != Team.Player || result.outcome == HitOutcome.Ignored) return;
            Audio.CombatAudio sounds = Audio.CombatAudio.Instance;
            float jitter = sounds != null ? sounds.pitchJitter : 0.06f;
            if (result.outcome == HitOutcome.Resisted)
            {
                AudioClip resist = sounds != null && sounds.resistSound != null ? sounds.resistSound : Audio.Sfx.Load("Rebote_Ineficaz");
                Audio.Sfx.Play(resist, sounds != null ? sounds.resistVolume : 0.55f, jitter);
            }
            else if (shot.medication != null)
            {
                Audio.Sfx.Play(Audio.Sfx.HitSound(shot.medication), sounds != null ? sounds.hitVolume : 0.6f, jitter);
            }
        }

        public void Launch(ProjectileShot data, Action<Projectile> finishedCallback)
        {
            shot = data;
            onFinished = finishedCallback;
            travelled = 0f;
            velocity = data.direction * data.speed;
            bouncing = false;
            finished = false;
            pierceLeft = Mathf.Max(0, data.pierce);
            chainLeft = Mathf.Max(0, data.chain);
            struck.Clear();
            // Las cápsulas del jugador se ven del tamaño de su estilo (la onda del antihistamínico es más grande).
            if (!scaleRead) { baseScale = transform.localScale; scaleRead = true; }
            transform.localScale = data.medication != null ? baseScale * Mathf.Clamp(data.medication.radiusMultiplier, 0.7f, 2f) : baseScale;
            if (!Flying.Contains(this)) Flying.Add(this);

            transform.position = new Vector3(data.origin.x, data.origin.y, 0f);
            float angle = Mathf.Atan2(data.direction.y, data.direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);

            if (spriteRenderer != null)
            {
                spriteRenderer.color = data.color;
                if (data.medication != null && data.medication.capsuleSprite != null)
                    spriteRenderer.sprite = data.medication.capsuleSprite;
                // Si el prefab perdió su dibujo (al regenerar, la referencia a Placeholders/Capsule puede quedar
                // "Missing"), la cápsula se dibuja con una figura en código en vez de volverse invisible.
                else if (spriteRenderer.sprite == null)
                    spriteRenderer.sprite = CodeSprites.Capsule;
            }
        }

        private void Update()
        {
            if (finished) return;
            float dt = Time.deltaTime;

            if (bouncing)
            {
                bounceTimer += dt;
                bounceVelocity += Vector2.down * 12f * dt;
                transform.position += (Vector3)(bounceVelocity * dt);
                transform.Rotate(0f, 0f, 720f * dt);
                if (spriteRenderer != null)
                {
                    Color c = bounceColor;
                    c.a = Mathf.Clamp01(1f - bounceTimer / bounceDuration);
                    spriteRenderer.color = c;
                }
                if (bounceTimer >= bounceDuration) Finish();
                return;
            }

            if (shot.gravity > 0f)
            {
                // En arco: cae y gira hacia donde va.
                velocity += Vector2.down * shot.gravity * dt;
                shot.direction = velocity.normalized;
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
            }
            float step = (shot.gravity > 0f ? velocity.magnitude : shot.speed) * dt;
            Vector2 previous = transform.position;
            Vector2 next = previous + shot.direction * step;
            transform.position = next;
            travelled += step;

            Hurtbox target = FirstTarget(next);
            // Los proyectiles ENEMIGOS también pegan en lo neutral (neuronas sanas). Los del jugador las atraviesan.
            if (target == null && shot.sourceTeam == Team.Enemy) target = Hurtbox.FirstInCircle(Team.Neutral, next, shot.radius);
            if (target != null)
            {
                DamageInfo info = DamageInfo.Create(shot.damage, DamageKind.Projectile, shot.sourceTeam, previous);
                info.knockback = shot.knockback;
                info.medication = shot.medication;

                HitResult result = target.Damageable.ApplyDamage(info);
                AnyHit?.Invoke(this, result);
                PlayHitSound(result);
                if (shot.slowMultiplier > 0f && result.Landed)
                {
                    Player.PlayerController pc = target.GetComponent<Player.PlayerController>();
                    if (pc != null) pc.ApplySlow(shot.slowMultiplier, shot.slowDuration);
                }

                if (result.outcome == HitOutcome.Resisted) { StartBounce(); return; }
                if (result.outcome == HitOutcome.Ignored) return;
                if (result.outcome == HitOutcome.Blocked && TryReflect(target)) return;
                if (result.Landed && shot.sourceTeam == Team.Player)
                {
                    struck.Add(target);
                    ApplyStyle(target, info, next);
                    if (pierceLeft > 0) { pierceLeft--; return; }                 // PERFORA: sigue de largo
                    if (chainLeft > 0 && Retarget(next)) { chainLeft--; return; }  // REBOTA: va por el de al lado
                }
                Finish();
                return;
            }

            if (shot.groundMask.value != 0 && Physics2D.OverlapCircle(next, shot.radius * 0.6f, shot.groundMask) != null)
            {
                Finish();
                return;
            }

            Rect b = WalkableArea.LevelBounds;
            bool outOfLevel = next.x < b.xMin - 2f || next.x > b.xMax + 2f || next.y < b.yMin - 2f || next.y > b.yMax + 10f;
            if (travelled >= shot.range || outOfLevel) Finish();
        }

        private void OnDisable() => Flying.Remove(this);

        /// <summary>El primer objetivo que toca (sin repetir los que ya atravesó o en los que ya rebotó).</summary>
        private Hurtbox FirstTarget(Vector2 at)
        {
            if (struck.Count == 0) return Hurtbox.FirstInCircle(shot.targetTeam, at, shot.radius);
            Hurtbox.QueryCircle(shot.targetTeam, at, shot.radius, query);
            for (int i = 0; i < query.Count; i++)
                if (!struck.Contains(query[i])) return query[i];
            return null;
        }

        /// <summary>EXPLOTA (daño alrededor) y ATURDE, según el estilo de la cápsula.</summary>
        private void ApplyStyle(Hurtbox target, DamageInfo info, Vector2 at)
        {
            if (shot.splashRadius > 0f)
            {
                Hurtbox.QueryCircle(shot.targetTeam, at, shot.splashRadius, query);
                DamageInfo splash = info;
                splash.amount = info.amount * shot.splashFactor;
                splash.knockback = info.knockback * 0.5f;
                for (int i = 0; i < query.Count; i++)
                    if (query[i] != null && query[i] != target) query[i].Damageable.ApplyDamage(splash);
                Effects.ParticleFX.Play(Effects.ParticleFX.Kind.Burst, at, shot.color, 12);
            }
            if (shot.stunTime > 0f)
            {
                Enemies.EnemyBrain brain = target.GetComponent<Enemies.EnemyBrain>();
                if (brain != null) brain.Stun(shot.stunTime);
                Effects.ParticleFX.Electric(at, 6);
            }
        }

        /// <summary>REBOTA: después de pegar, la cápsula sale hacia el enemigo más cercano que no haya tocado (un poco más débil).</summary>
        private bool Retarget(Vector2 at)
        {
            Hurtbox best = null;
            float bestD = 5.5f * 5.5f;
            System.Collections.Generic.IReadOnlyList<Hurtbox> all = Hurtbox.All;
            for (int i = 0; i < all.Count; i++)
            {
                Hurtbox h = all[i];
                if (h == null || h.Team != shot.targetTeam || !h.IsAlive || struck.Contains(h)) continue;
                float d = (h.Center - at).sqrMagnitude;
                if (d < bestD) { bestD = d; best = h; }
            }
            if (best == null) return false;
            Vector2 dir = (best.Center - at).normalized;
            if (dir.sqrMagnitude < 0.001f) return false;
            shot.direction = dir;
            velocity = dir * shot.speed;
            shot.damage *= 0.7f;
            shot.range = 7f;
            travelled = 0f;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            Effects.ParticleFX.Electric(at, 5);
            return true;
        }

        /// <summary>
        /// ESMALTE (premio de la Boca): si el jugador hizo PARRY con el escudo, el disparo enemigo se REGRESA convertido
        /// en una cápsula suya (con su medicamento actual y el doble de daño).
        /// </summary>
        private bool TryReflect(Hurtbox target)
        {
            if (shot.sourceTeam != Team.Enemy) return false;
            Player.PlayerShield shield = target.GetComponent<Player.PlayerShield>();
            if (shield == null || !shield.ReflectsParries || !shield.JustParried) return false;
            Player.PlayerController player = target.GetComponent<Player.PlayerController>();

            Vector2 dir = shot.gravity > 0f ? -velocity : -shot.direction;
            if (dir.sqrMagnitude < 0.0001f) dir = new Vector2(player != null ? player.Motor.Facing : 1f, 0f);
            dir.Normalize();
            shot.sourceTeam = Team.Player;
            shot.targetTeam = Team.Enemy;
            shot.medication = player != null && player.Shooter != null ? player.Shooter.Current : null;
            shot.gravity = 0f;
            shot.direction = dir;
            shot.speed = Mathf.Max(shot.speed * 1.3f, 14f);
            shot.damage = Mathf.Max(12f, shot.damage * 2f);
            shot.range = 16f;
            shot.slowMultiplier = 0f;
            shot.pierce = shot.chain = 0;
            shot.splashRadius = shot.stunTime = 0f;
            shot.color = EnamelColor;
            velocity = dir * shot.speed;
            travelled = 0f;
            pierceLeft = chainLeft = 0;
            struck.Clear();
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            if (spriteRenderer != null) spriteRenderer.color = EnamelColor;
            Effects.ParticleFX.Sparkle(transform.position, EnamelColor);
            if (!toldEnamel)
            {
                toldEnamel = true;
                Level.GameplayEvents.RaiseMessage("¡ESMALTE! Tu parry REGRESÓ el disparo. Levanta el escudo justo a tiempo.");
            }
            return true;
        }

        private void StartBounce()
        {
            bouncing = true;
            bounceTimer = 0f;
            bounceVelocity = (-shot.direction + Vector2.up * 0.8f) * shot.speed * bounceSpeedFactor;
        }

        private void Finish()
        {
            if (finished) return;
            finished = true;
            Flying.Remove(this);
            if (onFinished != null) onFinished(this);
            else gameObject.SetActive(false);
        }
    }
}
