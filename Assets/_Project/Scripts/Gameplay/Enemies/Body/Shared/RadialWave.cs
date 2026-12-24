using System;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// ONDA que se abre en anillo (histamina, fiebre, expansión del granuloma, presión intracraneal, onda de choque
    /// del sincitio): al pasar por Knight le pega una sola vez y/o lo empuja hacia afuera.
    /// </summary>
    public class RadialWave : MonoBehaviour
    {
        private float radius, speed, maxRadius, thickness, damage, push;
        private Color color;
        private bool hitDone;
        private SpriteRenderer ring, glow;
        private Action<PlayerController> onHit;

        public float Radius => radius;

        public static RadialWave Spawn(Vector2 center, float speed, float maxRadius, float damage, Color color, float push = 0f, float thickness = 0.45f)
        {
            var go = new GameObject("Onda");
            go.transform.position = center;
            RadialWave w = go.AddComponent<RadialWave>();
            w.speed = Mathf.Max(0.5f, speed);
            w.maxRadius = Mathf.Max(0.5f, maxRadius);
            w.damage = damage;
            w.color = color;
            w.push = push;
            w.thickness = thickness;
            w.radius = 0.3f;
            w.glow = CodeSprites.Add(go.transform, CodeSprites.Glow, new Color(color.r, color.g, color.b, 0.18f), 27, Vector2.zero, Vector2.one, "Brillo");
            w.ring = CodeSprites.Add(go.transform, CodeSprites.Ring, new Color(color.r, color.g, color.b, 0.85f), 28, Vector2.zero, Vector2.one, "Anillo");
            return w;
        }

        public RadialWave OnHit(Action<PlayerController> callback) { onHit = callback; return this; }

        private void Update()
        {
            radius += speed * Time.deltaTime;
            if (radius >= maxRadius) { Destroy(gameObject); return; }
            float k = radius / maxRadius;
            ring.transform.localScale = Vector3.one * radius * 2f;
            glow.transform.localScale = Vector3.one * radius * 2.2f;
            ring.color = new Color(color.r, color.g, color.b, 0.85f * (1f - k));
            glow.color = new Color(color.r, color.g, color.b, 0.18f * (1f - k));
            if (hitDone) return;
            PlayerController p = PlayerController.Current;
            if (p == null || !p.Health.IsAlive) return;
            Vector2 c = transform.position;
            Vector2 d = p.Motor.Center - c;
            if (Mathf.Abs(d.magnitude - radius) > thickness + 0.4f) return;
            hitDone = true;
            Vector2 dir = d.sqrMagnitude > 0.001f ? d.normalized : Vector2.right;
            if (damage > 0f)
            {
                Hurtbox box = p.GetComponent<Hurtbox>();
                if (box != null)
                {
                    DamageInfo info = DamageInfo.Create(damage, DamageKind.Contact, Team.Enemy, c);
                    info.knockback = push > 0f ? push : 3f;
                    box.Damageable.ApplyDamage(info);
                }
            }
            else if (push > 0f) PlayerPush.Apply(p, new Vector2(dir.x * push, Mathf.Max(0f, dir.y) * push * 0.4f), 0.35f);
            onHit?.Invoke(p);
        }
    }
}
