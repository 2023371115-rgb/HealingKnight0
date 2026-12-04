using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Effects;
using UnityEngine;

namespace HealingKnight.Gameplay.Combat
{
    /// <summary>
    /// BOMBITA: las del racimo del antibiótico (salen en arco, giran y revientan al tocar a un enemigo, el piso o al
    /// acabarse la mecha) y los estallidos de más del antiinflamatorio (invisibles: solo esperan y revientan).
    /// Ver BombPayload.
    /// </summary>
    public class Bomblet : MonoBehaviour
    {
        private const float Gravity = 26f, HitRadius = 0.22f;

        private Vector2 velocity;
        private float fuse, damage, radius, spin, trail, age;
        private bool moving;
        private SpriteRenderer warn;
        private MedicationData med;
        private LayerMask ground;
        private Color color;

        /// <summary>Una bombita que sale volando con 'velocity' y revienta a más tardar en 'fuse' segundos.</summary>
        public static Bomblet Throw(Vector2 at, Vector2 velocity, float fuse, float damage, float radius, MedicationData med, LayerMask ground)
        {
            Bomblet b = Make(at, fuse, damage, radius, med);
            b.moving = true;
            b.velocity = velocity;
            b.ground = ground;
            b.spin = Random.Range(-720f, -420f) * Mathf.Sign(velocity.x == 0f ? 1f : velocity.x);
            Sprite art = WeaponArt.Bomb(med, out Color tint);
            if (art != null)
            {
                SpriteRenderer r = CodeSprites.Art(b.transform, art, 0.36f, 22, Vector2.zero, "Bombita");
                r.color = tint;
            }
            else CodeSprites.Add(b.transform, CodeSprites.Circle, b.color, 22, Vector2.zero, Vector2.one * 0.3f, "Bombita");
            return b;
        }

        /// <summary>Un estallido que espera 'delay' segundos en 'at' (con un aviso que parpadea) y revienta.</summary>
        public static Bomblet Delayed(Vector2 at, float delay, float damage, float radius, MedicationData med)
        {
            Bomblet b = Make(at, delay, damage, radius, med);
            Color c = b.color; c.a = 0.7f;
            b.warn = CodeSprites.Add(b.transform, CodeSprites.Glow, c, 50, Vector2.zero, Vector2.one * radius * 0.9f, "Aviso");
            return b;
        }

        private static Bomblet Make(Vector2 at, float fuse, float damage, float radius, MedicationData med)
        {
            var go = new GameObject("Bombita");
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var b = go.AddComponent<Bomblet>();
            b.fuse = fuse;
            b.damage = damage;
            b.radius = radius;
            b.med = med;
            b.color = med != null ? med.color : BombPayload.DefaultColor;
            return b;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            fuse -= dt;
            age += dt;
            if (warn != null)
            {
                // Aviso que parpadea y crece: aquí va a reventar.
                Color c = warn.color;
                c.a = 0.25f + 0.45f * (Mathf.Sin(age * 40f) * 0.5f + 0.5f);
                warn.color = c;
                warn.transform.localScale = Vector3.one * (radius * (0.9f + age * 1.2f));
            }
            if (moving)
            {
                velocity += Vector2.down * Gravity * dt;
                Vector2 next = (Vector2)transform.position + velocity * dt;
                transform.position = next;
                transform.Rotate(0f, 0f, spin * dt);
                trail -= dt;
                if (trail <= 0f) { trail = 0.04f; ParticleFX.Trail(next, color); }
                if (Hurtbox.FirstInCircle(Team.Enemy, next, HitRadius) != null
                    || (velocity.y < 0f && ground.value != 0 && Physics2D.OverlapCircle(next, HitRadius * 0.8f, ground) != null))
                {
                    Pop();
                    return;
                }
            }
            if (fuse <= 0f) Pop();
        }

        private void Pop()
        {
            BombPayload.Small(transform.position, damage, radius, med, moving ? "Bomba_Explota" : "Gas_Revienta");
            Destroy(gameObject);
        }
    }
}
