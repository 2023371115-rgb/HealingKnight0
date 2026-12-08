using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Effects;
using UnityEngine;

namespace HealingKnight.Gameplay.Combat
{
    /// <summary>
    /// CHARCO DE GEL (bomba de mucolítico): queda donde revienta (sobre el piso si hay; si revienta en el aire, como
    /// una nube). Burbujea y cada medio segundo le hace un poquito de daño a lo que esté adentro, hasta secarse.
    /// Ver BombPayload.
    /// </summary>
    public class GelPuddle : MonoBehaviour
    {
        private const int Blobs = 6;
        private static readonly Color Ink = new Color(0.17f, 0.05f, 0.09f, 1f);

        private readonly List<Hurtbox> inside = new List<Hurtbox>(8);
        private readonly SpriteRenderer[] line = new SpriteRenderer[Blobs], fill = new SpriteRenderer[Blobs];
        private readonly Vector2[] spot = new Vector2[Blobs];
        private readonly float[] size = new float[Blobs];
        private float radius, seconds, left, tick, interval, damage, bubble, age;
        private bool onFloor;
        private MedicationData med;
        private Color color;

        public static GelPuddle Create(Vector2 at, float radius, float seconds, int ticks, float damagePerTick, MedicationData med, LayerMask ground)
        {
            // Si hay piso cerca abajo, el charco se embarra en él.
            bool floor = false;
            if (ground.value != 0)
            {
                RaycastHit2D hit = Physics2D.Raycast(at + Vector2.up * 0.3f, Vector2.down, 2.4f, ground);
                if (hit.collider != null) { at = hit.point + Vector2.up * 0.08f; floor = true; }
            }
            var go = new GameObject("CharcoDeGel");
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var g = go.AddComponent<GelPuddle>();
            g.radius = radius;
            g.seconds = g.left = seconds;
            g.interval = seconds / Mathf.Max(1, ticks);
            g.tick = g.interval * 0.5f;
            g.damage = damagePerTick;
            g.med = med;
            g.onFloor = floor;
            g.color = med != null ? med.color : BombPayload.DefaultColor;
            g.Build();
            Audio.Sfx.EffectAt("Moco_Splat", at, 0.7f);
            return g;
        }

        private void Build()
        {
            for (int i = 0; i < Blobs; i++)
            {
                float u = Blobs == 1 ? 0f : i / (float)(Blobs - 1) * 2f - 1f;   // -1 .. 1
                spot[i] = onFloor
                    ? new Vector2(u * radius * 0.78f, Random.Range(0f, 0.06f))
                    : new Vector2(u * radius * 0.6f, Random.Range(-0.35f, 0.35f) * radius);
                size[i] = (onFloor ? Mathf.Lerp(0.85f, 0.45f, Mathf.Abs(u)) : Mathf.Lerp(0.95f, 0.6f, Mathf.Abs(u))) * radius;
                line[i] = CodeSprites.Add(transform, CodeSprites.Circle, Ink, 23, spot[i], Vector2.one, "Contorno" + i);
                fill[i] = CodeSprites.Add(transform, CodeSprites.Circle, color, 24, spot[i], Vector2.one, "Gel" + i);
            }
            Apply(0f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            left -= dt;
            tick -= dt;
            if (tick <= 0f && left > 0f)
            {
                tick += interval;
                Vector2 c = Center;
                Hurtbox.QueryCircle(Team.Enemy, c, radius, inside);
                for (int i = 0; i < inside.Count; i++)
                {
                    if (inside[i] == null) continue;
                    BombPayload.Hit(inside[i], c, damage, 0f, med);
                    ParticleFX.Hit(inside[i].Center, color);
                }
            }
            bubble -= dt;
            if (bubble <= 0f)
            {
                bubble = 0.12f;
                Vector2 b = (Vector2)transform.position + new Vector2(Random.Range(-radius, radius) * 0.8f, onFloor ? 0.15f : Random.Range(-0.4f, 0.4f) * radius);
                ParticleFX.Play(ParticleFX.Kind.Heal, b, Color.Lerp(color, Color.white, 0.35f), 1);
            }
            Apply(age);
            if (left <= 0f) Destroy(gameObject);
        }

        private Vector2 Center => (Vector2)transform.position + (onFloor ? Vector2.up * (radius * 0.35f) : Vector2.zero);

        private void Apply(float t)
        {
            float appear = Mathf.Clamp01(t / 0.18f);
            float dry = Mathf.Clamp01((seconds - left) / seconds);
            float shrink = left < 0.8f ? Mathf.Clamp01(left / 0.8f) : 1f;
            for (int i = 0; i < Blobs; i++)
            {
                float wobble = 1f + Mathf.Sin(t * 5f + i * 1.7f) * 0.05f;
                float d = size[i] * appear * shrink * wobble * Mathf.Lerp(1f, 0.85f, dry);
                // En el piso se ve aplastado (un charco), en el aire redondo (una nube de gel).
                Vector3 scale = onFloor ? new Vector3(d * 1.25f, d * 0.55f, 1f) : new Vector3(d, d, 1f);
                Vector3 pos = (Vector3)spot[i] + (onFloor ? new Vector3(0f, scale.y * 0.3f, 0f) : Vector3.zero);   // encima del piso
                line[i].transform.localPosition = fill[i].transform.localPosition = pos;
                line[i].transform.localScale = scale + new Vector3(0.14f, 0.14f, 0f);
                fill[i].transform.localScale = scale;
                fill[i].color = Color.Lerp(color, Color.white, 0.15f + 0.1f * Mathf.Sin(t * 3f + i));
                Color l = Ink; l.a = 0.9f * shrink;
                line[i].color = l;
            }
        }
    }
}
