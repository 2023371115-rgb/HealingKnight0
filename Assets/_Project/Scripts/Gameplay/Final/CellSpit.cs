using System.Collections.Generic;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Movement;
using UnityEngine;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// CÉLULA que escupe el Homúnculo (y las semillas de metástasis): una bolita de carne con su núcleo. Puede ir en
    /// ARCO y rebotar en el piso (el escupitajo de la fase 1) o en línea recta (los nódulos de la arteria).
    /// Si te toca, duele; el escudo la para.
    /// </summary>
    public class CellSpit : MonoBehaviour
    {
        private static readonly List<CellSpit> all = new List<CellSpit>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all.Clear();

        public static void ClearAll()
        {
            for (int i = all.Count - 1; i >= 0; i--)
                if (all[i] != null) Destroy(all[i].gameObject);
            all.Clear();
        }

        private Vector2 velocity;
        private float gravity, damage, floorY, radius, life = 5f;
        private int bounces;
        private Color color;
        private Transform body;

        /// <summary>'gravity' 0 = recta. 'bounces' = cuántas veces rebota en 'floorY' antes de reventar.</summary>
        public static CellSpit Launch(Vector2 from, Vector2 velocity, float gravity, int bounces, float damage, float floorY, Color color, float radius = 0.32f)
        {
            var go = new GameObject("CelulaEscupida");
            go.transform.position = new Vector3(from.x, from.y, 0f);
            var c = go.AddComponent<CellSpit>();
            c.velocity = velocity;
            c.gravity = gravity;
            c.bounces = bounces;
            c.damage = damage;
            c.floorY = floorY;
            c.color = color;
            c.radius = radius;
            c.Build();
            return c;
        }

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private void Build()
        {
            body = new GameObject("Celula").transform;
            body.SetParent(transform, false);
            float d = radius * 2f;
            CodeSprites.Add(body, CodeSprites.Glow, new Color(color.r, color.g, color.b, 0.45f), 44, Vector2.zero, Vector2.one * d * 2.2f, "Brillo");
            CodeSprites.Add(body, CodeSprites.Circle, FinalFX.Outline, 45, Vector2.zero, Vector2.one * (d + 0.08f), "Borde");
            CodeSprites.Add(body, CodeSprites.Circle, color, 46, Vector2.zero, Vector2.one * d, "Carne");
            CodeSprites.Add(body, CodeSprites.Circle, FinalFX.Nucleus, 47, new Vector2(0.03f, 0.04f), Vector2.one * d * 0.42f, "Nucleo");
            CodeSprites.Add(body, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.6f), 48, new Vector2(-d * 0.18f, d * 0.2f), Vector2.one * d * 0.22f, "Brillito");
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            velocity.y -= gravity * dt;
            Vector2 p = (Vector2)transform.position + velocity * dt;

            if (gravity > 0f && p.y - radius <= floorY && velocity.y < 0f)
            {
                if (bounces <= 0) { Pop(new Vector2(p.x, floorY + radius)); return; }
                bounces--;
                p.y = floorY + radius;
                velocity.y = -velocity.y * 0.55f;
                velocity.x *= 0.85f;
                Audio.BossSfx.At(HomunculusBoss.Bank, "Celula_Rebota", p, 0.5f);
                ParticleFX.Play(ParticleFX.Kind.Burst, p, color, 4);
            }
            transform.position = new Vector3(p.x, p.y, 0f);
            if (body != null)
            {
                float squash = 1f + Mathf.Sin(Time.time * 18f) * 0.08f;
                body.localScale = new Vector3(squash, 2f - squash, 1f);
            }

            if (FinalFX.HitPlayerCircle(p, radius, damage, 4f)) { Pop(p); return; }
            Rect b = WalkableArea.LevelBounds;
            if (life <= 0f || p.x < WalkableArea.MinX - 2f || p.x > WalkableArea.MaxX + 2f || p.y < b.yMin - 1f || p.y > b.yMax + 12f)
                Destroy(gameObject);
        }

        private void Pop(Vector2 at)
        {
            ParticleFX.Play(ParticleFX.Kind.Burst, at, color, 10);
            Audio.BossSfx.At(HomunculusBoss.Bank, "Celula_Truena", at, 0.5f);
            Destroy(gameObject);
        }
    }
}
