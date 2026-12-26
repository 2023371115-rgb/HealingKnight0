using System;
using System.Runtime.CompilerServices;
using HealingKnight.Core.Combat2D;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Movement;
using UnityEngine;

[assembly: InternalsVisibleTo("HealingKnight.Tests.EditMode")]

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
        // Sonido propio al estrellarse (en el piso, una pared o contra ti): Resources/SFX/<soundBank>/<impactSound>.
        public string soundBank, impactSound;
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
        private Sprite defaultSprite;
        private int pierceLeft, chainLeft;
        private readonly System.Collections.Generic.List<Hurtbox> struck = new System.Collections.Generic.List<Hurtbox>(4);
        private static readonly System.Collections.Generic.List<RaycastHit2D> wallHits = new System.Collections.Generic.List<RaycastHit2D>(8);

        /// <summary>La primera pared que de verdad tapa el disparo (se salta las marcadas con ShotPassThrough).</summary>
        private static RaycastHit2D FirstWall(Vector2 from, float radius, Vector2 direction, float distance, LayerMask mask)
        {
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = mask, useTriggers = false };
            int n = Physics2D.CircleCast(from, radius, direction, filter, wallHits, distance);
            RaycastHit2D best = default;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < n; i++)
            {
                RaycastHit2D hit = wallHits[i];
                if (hit.collider == null || hit.distance >= bestDistance) continue;
                if (hit.collider.GetComponent<ShotPassThrough>() != null) continue;
                best = hit;
                bestDistance = hit.distance;
            }
            return best;
        }

        private readonly System.Collections.Generic.List<Hurtbox> ignoredThisStep = new System.Collections.Generic.List<Hurtbox>(4);
        // Jefes hechos de muchas piezas (la Tenia y sus anillos): una cápsula que PERFORA les pega UNA sola vez. Si no,
        // al enrollarse (todas sus piezas encimadas) una sola cápsula le pegaba a tres piezas a la vez.
        private readonly System.Collections.Generic.List<Component> struckBodies = new System.Collections.Generic.List<Component>(2);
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

        /// <summary>El de los proyectiles de los jefes (cada uno el suyo).</summary>
        private void PlayImpact()
        {
            if (shot.sourceTeam == Team.Enemy && shot.impactSound != null)
                Audio.BossSfx.At(shot.soundBank, shot.impactSound, transform.position, 0.6f);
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
            struckBodies.Clear();
            // Las cápsulas del jugador se ven del tamaño de su estilo (la onda del antihistamínico es más grande).
            if (!scaleRead)
            {
                baseScale = transform.localScale;
                defaultSprite = spriteRenderer != null ? spriteRenderer.sprite : null;
                scaleRead = true;
            }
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
                else
                    spriteRenderer.sprite = defaultSprite != null ? defaultSprite : CodeSprites.Capsule;
            }
        }

        private void Update()
        {
            Advance(Time.deltaTime);
        }

        internal void Advance(float dt)
        {
            if (finished || dt <= 0f) return;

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
            float remaining = Mathf.Min((shot.gravity > 0f ? velocity.magnitude : shot.speed) * dt, shot.range - travelled);
            ignoredThisStep.Clear();
            while (remaining > 0f)
            {
                Vector2 from = transform.position;
                Vector2 delta = shot.direction * remaining;
                RaycastHit2D wall = shot.groundMask.value != 0
                    ? FirstWall(from, shot.radius * 0.6f, shot.direction, remaining, shot.groundMask)
                    : default(RaycastHit2D);
                float wallFraction = wall.collider != null ? wall.distance / remaining : float.PositiveInfinity;
                Hurtbox target = FirstTarget(from, delta, wallFraction, out float fraction);
                float distance = remaining * Mathf.Min(1f, fraction);
                transform.position = from + shot.direction * distance;
                travelled += distance;
                remaining -= distance;

                if (target == null)
                {
                    if (wall.collider != null) { PlayImpact(); Finish(); return; }
                    break;
                }
                if (!ResolveHit(target, from)) return;
            }

            Vector2 next = transform.position;
            Rect b = WalkableArea.LevelBounds;
            bool outOfLevel = next.x < b.xMin - 2f || next.x > b.xMax + 2f || next.y < b.yMin - 2f || next.y > b.yMax + 10f;
            if (travelled >= shot.range - 0.0001f || outOfLevel) Finish();
        }

        private void OnDisable() => Flying.Remove(this);

        /// <summary>El primer objetivo que toca (sin repetir los que ya atravesó o en los que ya rebotó).</summary>
        private Hurtbox FirstTarget(Vector2 from, Vector2 delta, float wallFraction, out float fraction)
        {
            Hurtbox closest = null;
            fraction = wallFraction;
            var targets = Hurtbox.All;
            Vector2 end = from + delta;
            float radius = shot.radius;
            Rect bounds = Rect.MinMaxRect(Mathf.Min(from.x, end.x) - radius, Mathf.Min(from.y, end.y) - radius,
                Mathf.Max(from.x, end.x) + radius, Mathf.Max(from.y, end.y) + radius);
            for (int i = 0; i < targets.Count; i++)
            {
                Hurtbox target = targets[i];
                if (target == null || !target.IsAlive || struck.Contains(target) || ignoredThisStep.Contains(target)) continue;
                // Los disparos enemigos también alcanzan neuronas sanas.
                if (target.Team != shot.targetTeam && (shot.sourceTeam != Team.Enemy || target.Team != Team.Neutral)) continue;
                Rect targetRect = target.WorldRect;
                if (!HitMath.RectsOverlap(bounds, targetRect) ||
                    !HitMath.SweepCircleRect(from, delta, radius, targetRect, out float contact) || contact >= fraction) continue;
                closest = target;
                fraction = contact;
            }
            return closest;
        }

        private bool ResolveHit(Hurtbox target, Vector2 from)
        {
            DamageInfo info = DamageInfo.Create(shot.damage, DamageKind.Projectile, shot.sourceTeam, from);
            info.knockback = shot.knockback;
            info.medication = shot.medication;

            Component body = shot.sourceTeam == Team.Player ? target.GetComponentInParent<Enemies.TeniaBoss>() : null;
            if (body != null && struckBodies.Contains(body)) { ignoredThisStep.Add(target); return true; }

            HitResult result = target.Damageable.ApplyDamage(info);
            AnyHit?.Invoke(this, result);
            if (finished) return false;
            PlayHitSound(result);
            if (result.outcome != HitOutcome.Ignored) PlayImpact();
            if (shot.slowMultiplier > 0f && result.Landed && target.TryGetComponent(out Player.PlayerController player))
                player.ApplySlow(shot.slowMultiplier, shot.slowDuration);

            if (result.outcome == HitOutcome.Resisted) { StartBounce(); return false; }
            if (result.outcome == HitOutcome.Ignored) { ignoredThisStep.Add(target); return true; }
            if (result.outcome == HitOutcome.Blocked && TryReflect(target)) return false;
            if (result.Landed && shot.sourceTeam == Team.Player)
            {
                struck.Add(target);
                if (body != null) struckBodies.Add(body);
                ApplyStyle(target, info, transform.position);
                if (pierceLeft > 0) { pierceLeft--; return true; }
                if (chainLeft > 0 && Retarget(transform.position)) { chainLeft--; return false; }
            }
            Finish();
            return false;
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
            struckBodies.Clear();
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
