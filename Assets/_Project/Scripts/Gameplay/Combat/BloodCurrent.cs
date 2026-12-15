using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Effects;
using UnityEngine;

namespace HealingKnight.Gameplay.Combat
{
    /// <summary>
    /// CORRIENTE (bomba de anticoagulante, LARGO ALCANCE): una ola que sale del estallido y corre lejos pegada al piso
    /// (como la sangre que vuelve a fluir cuando se deshace el coágulo). Le pega una vez a cada enemigo por el que pasa
    /// y se detiene al chocar con una pared. Salen dos, una a cada lado. Ver BombPayload.
    /// </summary>
    public class BloodCurrent : MonoBehaviour
    {
        private static readonly Color Ink = new Color(0.17f, 0.05f, 0.09f, 1f);

        private HashSet<Hurtbox> struck;
        private readonly List<Hurtbox> query = new List<Hurtbox>(8);
        private float dir, speed, left, total, damage, radius, trail, age;
        private MedicationData med;
        private LayerMask ground;
        private Color color;
        private SpriteRenderer crestLine, crest, glow;

        public static BloodCurrent Create(Vector2 at, float dir, float distance, float seconds, float damage, float radius, MedicationData med, LayerMask ground, HashSet<Hurtbox> sharedHits)
        {
            var go = new GameObject("Corriente");
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var c = go.AddComponent<BloodCurrent>();
            c.dir = Mathf.Sign(dir == 0f ? 1f : dir);
            c.speed = distance / Mathf.Max(0.1f, seconds);
            c.left = c.total = distance;
            c.damage = damage;
            c.radius = radius;
            c.med = med;
            c.ground = ground;
            c.struck = sharedHits;
            c.color = med != null ? med.color : BombPayload.DefaultColor;
            // La ola: brillo del color del medicamento y una cresta redonda con contorno que va adelante.
            c.glow = CodeSprites.Add(go.transform, CodeSprites.Glow, c.color, 49, new Vector2(-c.dir * 0.35f, 0.3f), new Vector2(1.8f, 0.9f), "Brillo");
            c.crestLine = CodeSprites.Add(go.transform, CodeSprites.Circle, Ink, 50, new Vector2(0f, 0.3f), new Vector2(0.78f, 0.62f), "CrestaContorno");
            c.crest = CodeSprites.Add(go.transform, CodeSprites.Circle, Color.Lerp(c.color, Color.white, 0.3f), 51, new Vector2(0f, 0.3f), new Vector2(0.64f, 0.48f), "Cresta");
            c.Snap();
            return c;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            float step = Mathf.Min(left, speed * dt);
            left -= step;
            Vector2 p = transform.position;
            Vector2 next = p + new Vector2(dir * step, 0f);

            // Pared enfrente: se detiene ahí.
            if (ground.value != 0 && Physics2D.OverlapCircle(next + Vector2.up * 0.45f, 0.16f, ground) != null) left = 0f;
            else
            {
                transform.position = new Vector3(next.x, next.y, 0f);
                Snap();
            }

            Vector2 c = (Vector2)transform.position + Vector2.up * 0.35f;
            Hurtbox.QueryCircle(Team.Enemy, c, radius, query);
            for (int i = 0; i < query.Count; i++)
            {
                Hurtbox h = query[i];
                if (h == null || !struck.Add(h)) continue;
                BombPayload.Hit(h, c - new Vector2(dir, 0f), damage, 4f, med);
                ParticleFX.Burst(h.Center, color, 0.8f);
            }

            trail -= dt;
            if (trail <= 0f)
            {
                trail = 0.025f;
                ParticleFX.Trail(c + new Vector2(-dir * 0.2f, Random.Range(-0.15f, 0.2f)), Color.Lerp(color, Color.white, Random.value * 0.4f));
            }

            // Bambolea al correr y se achica al final.
            float k = total > 0f ? Mathf.Clamp01(left / total) : 0f;
            float end = Mathf.Clamp01(k / 0.25f);
            float bob = 1f + Mathf.Sin(age * 26f) * 0.08f;
            crestLine.transform.localScale = new Vector3(0.78f, 0.62f * bob, 1f) * end;
            crest.transform.localScale = new Vector3(0.64f, 0.48f * bob, 1f) * end;
            Color g = color; g.a = 0.75f * end; glow.color = g;
            if (left <= 0f) { ParticleFX.Sparkle(c, color); Destroy(gameObject); }
        }

        /// <summary>Se pega al piso de abajo (sigue las subidas y bajadas); en el aire sigue derecho.</summary>
        private void Snap()
        {
            if (ground.value == 0) return;
            Vector2 p = transform.position;
            RaycastHit2D hit = Physics2D.Raycast(p + Vector2.up * 0.8f, Vector2.down, 1.8f, ground);
            if (hit.collider != null) transform.position = new Vector3(p.x, hit.point.y, 0f);
        }
    }
}
