using System;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// PROYECTIL reutilizable de los patógenos (gota, espora, virión, fragmento de fibrina, fimbria...).
    /// Vuela recto o en arco, se rompe contra las paredes, puede tener efecto al pegarte (OnHitPlayer), al caer
    /// (OnLand), perseguirte un poco (Homing) o poder destruirse a balazos (Shootable).
    /// Con 'art' usa ese dibujo; si no, figuras provisionales.
    /// </summary>
    public class PathogenShot : MonoBehaviour, IDamageable
    {
        private Vector2 velocity;
        private float damage, gravity, radius, life = 4f, knockback = 2.5f, hp, homingTurn;
        private bool shootable, harmless;
        private Action<Vector2> landed;
        private Action<PlayerController> hitPlayer;
        private Transform spin;
        private string soundBank, sound;

        public Team Team => Team.Enemy;
        public bool IsAlive => hp > 0f;
        public Vector2 Velocity => velocity;
        public static int Alive { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Alive = 0;

        public static PathogenShot Fire(Vector2 from, Vector2 velocity, float damage, Color color, float size,
            float gravity = 0f, float life = 4f, Sprite art = null)
        {
            var go = new GameObject("Proyectil_Patogeno");
            go.transform.position = from;
            PathogenShot s = go.AddComponent<PathogenShot>();
            s.velocity = velocity;
            s.damage = damage;
            s.gravity = gravity;
            s.radius = Mathf.Max(0.08f, size * 0.5f);
            s.life = Mathf.Max(0.2f, life);
            s.hp = 1f;
            s.spin = new GameObject("Dibujo").transform;
            s.spin.SetParent(go.transform, false);
            if (art != null)
                CodeSprites.AddArt(s.spin, art, size * 1.4f, 31, Vector2.zero);
            else
            {
                CodeSprites.Add(s.spin, CodeSprites.Glow, new Color(color.r, color.g, color.b, 0.45f), 29, Vector2.zero, Vector2.one * size * 2f, "Brillo");
                CodeSprites.Add(s.spin, CodeSprites.Circle, Color.Lerp(color, Color.black, 0.55f), 30, Vector2.zero, Vector2.one * size * 1.15f, "Contorno");
                CodeSprites.Add(s.spin, CodeSprites.Circle, color, 31, Vector2.zero, Vector2.one * size, "Bala");
                CodeSprites.Add(s.spin, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.7f), 32, new Vector2(-size * 0.2f, size * 0.2f), Vector2.one * size * 0.3f, "Reflejo");
            }
            return s;
        }

        public PathogenShot OnLand(Action<Vector2> callback) { landed = callback; return this; }
        public PathogenShot OnHitPlayer(Action<PlayerController> callback) { hitPlayer = callback; return this; }
        public PathogenShot Knockback(float k) { knockback = k; return this; }

        /// <summary>Cómo suena al estrellarse, en el piso o contra ti (carpeta del jefe y evento de BossSfx).</summary>
        public PathogenShot Sound(string bank, string evento) { soundBank = bank; sound = evento; return this; }
        public PathogenShot Homing(float turnDegreesPerSecond) { homingTurn = turnDegreesPerSecond; return this; }

        /// <summary>Ilusión: se ve igual pero al tocar a Knight solo se desvanece (no daña, no empuja).</summary>
        public PathogenShot Harmless() { harmless = true; return this; }

        /// <summary>Se puede destruir disparándole ('hits' golpes de 1 de vida cada uno).</summary>
        public PathogenShot Shootable(float health = 1f)
        {
            if (shootable) return this;
            shootable = true;
            hp = Mathf.Max(0.5f, health);
            Hurtbox box = gameObject.AddComponent<Hurtbox>();
            box.SetBox(Vector2.zero, Vector2.one * radius * 2.4f);
            return this;
        }

        private void OnEnable() => Alive++;
        private void OnDisable() => Alive = Mathf.Max(0, Alive - 1);

        private void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            if (life <= 0f) { Destroy(gameObject); return; }
            PlayerController p = PlayerController.Current;
            if (homingTurn > 0f && p != null && p.Health.IsAlive)
            {
                Vector2 want = p.Motor.Center - (Vector2)transform.position;
                float speed = velocity.magnitude;
                float a = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
                float b = Mathf.Atan2(want.y, want.x) * Mathf.Rad2Deg;
                float na = Mathf.MoveTowardsAngle(a, b, homingTurn * dt) * Mathf.Deg2Rad;
                velocity = new Vector2(Mathf.Cos(na), Mathf.Sin(na)) * speed;
            }
            velocity.y -= gravity * dt;
            Vector2 from = transform.position, to = from + velocity * dt;
            RaycastHit2D hit = Physics2D.Linecast(from, to, PhysicsLayers.GroundMask);
            if (hit.collider != null && !hit.collider.isTrigger && (gravity <= 0f || velocity.y < 0f || Mathf.Abs(hit.normal.x) > 0.5f))
            {
                landed?.Invoke(hit.point);
                if (sound != null) Audio.BossSfx.At(soundBank, sound, hit.point, 0.5f);
                ParticleFX.Play(ParticleFX.Kind.Hit, hit.point, Color.white, 4);
                Destroy(gameObject);
                return;
            }
            transform.position = to;
            if (spin != null) spin.Rotate(0f, 0f, 360f * dt);
            if (p == null || !p.Health.IsAlive) return;
            Hurtbox box = p.GetComponent<Hurtbox>();
            if (box == null || !box.OverlapsCircle(to, radius)) return;
            if (harmless)
            {
                ParticleFX.Play(ParticleFX.Kind.Smoke, to, Color.white, 4);
                Destroy(gameObject);
                return;
            }
            DamageInfo info = DamageInfo.Create(damage, DamageKind.Projectile, Team.Enemy, to);
            info.knockback = knockback;
            HitResult r = box.Damageable.ApplyDamage(info);
            if (sound != null) Audio.BossSfx.At(soundBank, sound, to, 0.7f);
            if (r.outcome != HitOutcome.Ignored) hitPlayer?.Invoke(p);
            landed?.Invoke(to);
            Destroy(gameObject);
        }

        public HitResult ApplyDamage(DamageInfo info)
        {
            if (!shootable || hp <= 0f || info.sourceTeam != Team.Player) return HitResult.Ignored;
            hp -= Mathf.Max(1f, info.amount * 0.1f);
            if (hp > 0f) return new HitResult { outcome = HitOutcome.Damaged, effectiveness = Core.Combat.Effectiveness.Effective, damageDealt = info.amount };
            ParticleFX.Play(ParticleFX.Kind.Burst, transform.position, Color.white, 6);
            Destroy(gameObject);
            return new HitResult { outcome = HitOutcome.Killed, effectiveness = Core.Combat.Effectiveness.Effective, damageDealt = info.amount };
        }
    }
}
