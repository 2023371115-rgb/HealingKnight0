using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Effects;
using UnityEngine;

namespace HealingKnight.Gameplay.Combat
{
    /// <summary>
    /// CADENA (bomba de antiviral, REBOTA como sus cápsulas): del estallido sale una bolita que brinca en arco al
    /// enemigo más cercano que todavía no tocó, le revienta encima y sigue con el siguiente (hasta 'hops' brincos).
    /// Si ya no hay nadie cerca, se deshace. Ver BombPayload.
    /// </summary>
    public class ChainHop : MonoBehaviour
    {
        private const float Reach = 6.5f, HopTime = 0.3f, HopHeight = 1.5f;

        private readonly List<Hurtbox> visited = new List<Hurtbox>();
        private Hurtbox target;
        private Vector2 from;
        private float t, damage, radius, trail;
        private int hopsLeft;
        private MedicationData med;
        private Color color;
        private Transform ball;

        public static void Begin(Vector2 at, List<Hurtbox> alreadyHit, int hops, float damage, float radius, MedicationData med)
        {
            if (hops <= 0) return;
            var go = new GameObject("BolitaRebota");
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var c = go.AddComponent<ChainHop>();
            if (alreadyHit != null) c.visited.AddRange(alreadyHit);
            c.hopsLeft = hops;
            c.damage = damage;
            c.radius = radius;
            c.med = med;
            c.color = med != null ? med.color : BombPayload.DefaultColor;
            c.from = at;
            Sprite art = WeaponArt.Bomb(med, out Color tint);
            SpriteRenderer r = art != null
                ? CodeSprites.Art(go.transform, art, 0.42f, 22, Vector2.zero, "Bolita")
                : CodeSprites.Add(go.transform, CodeSprites.Circle, c.color, 22, Vector2.zero, Vector2.one * 0.34f, "Bolita");
            if (art != null) r.color = tint;
            c.ball = r.transform;
            if (!c.NextTarget()) Destroy(go);
        }

        private bool NextTarget()
        {
            target = null;
            if (hopsLeft <= 0) return false;
            float best = Reach * Reach;
            IReadOnlyList<Hurtbox> all = Hurtbox.All;
            Vector2 p = transform.position;
            for (int i = 0; i < all.Count; i++)
            {
                Hurtbox h = all[i];
                if (h == null || h.Team != Team.Enemy || !h.IsAlive || visited.Contains(h)) continue;
                float d = (h.Center - p).sqrMagnitude;
                if (d < best) { best = d; target = h; }
            }
            if (target == null) return false;
            from = p;
            t = 0f;
            Audio.Sfx.EffectAt("Alveolo_Rebote", p, 0.5f);
            return true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (target == null || !target.IsAlive)
            {
                if (!NextTarget()) { Vanish(); return; }
            }
            t += dt / HopTime;
            Vector2 to = target.Center;
            float k = Mathf.Clamp01(t);
            Vector2 pos = Vector2.Lerp(from, to, k) + Vector2.up * (4f * HopHeight * k * (1f - k));
            transform.position = new Vector3(pos.x, pos.y, 0f);
            if (ball != null) ball.Rotate(0f, 0f, -900f * dt);
            trail -= dt;
            if (trail <= 0f) { trail = 0.03f; ParticleFX.Trail(pos, Color.Lerp(color, Color.white, 0.3f)); }
            if (k < 1f) return;

            // Le cae encima: revienta poquito y va por el siguiente.
            visited.Add(target);
            BombPayload.Small(to, damage, radius, med, "Bomba_Explota");
            ParticleFX.Electric(to, 4);
            hopsLeft--;
            transform.position = new Vector3(to.x, to.y, 0f);
            if (!NextTarget()) Vanish();
        }

        private void Vanish()
        {
            ParticleFX.Sparkle(transform.position, color);
            Destroy(gameObject);
        }
    }
}
