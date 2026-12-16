using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Hazards
{
    /// <summary>
    /// Ola de líquido que barre el piso y te EMPUJA (figuras básicas): la ARCADA del B. cereus (el estómago se
    /// contrae y regresa todo) y la DIARREA del rotavirus. Pega poco pero avienta lejos; se esquiva con doble salto
    /// (la ola mide 'height') o subiéndote a una plataforma. Antes de salir, una franja avisa de qué lado viene.
    /// </summary>
    public class PushWave : MonoBehaviour
    {
        private float dir, speed, damage, floorY, height, warn, push;
        private Color color;
        private bool hit;
        private Transform body;
        private SpriteRenderer warnBand;

        public static PushWave Spawn(float startX, float floorY, float direction, float speed, float height, float damage, Color color, float warnTime = 0.8f, float knockback = 9f)
        {
            var go = new GameObject("Ola");
            go.transform.position = new Vector3(startX, floorY, 0f);
            PushWave w = go.AddComponent<PushWave>();
            w.dir = Mathf.Sign(direction);
            w.speed = speed;
            w.height = height;
            w.damage = damage;
            w.floorY = floorY;
            w.color = color;
            w.warn = warnTime;
            w.push = knockback;
            return w;
        }

        private void Start()
        {
            body = new GameObject("Cuerpo").transform;
            body.SetParent(transform, false);
            Color dark = Color.Lerp(color, Color.black, 0.45f);
            CodeSprites.Add(body, CodeSprites.Glow, new Color(color.r, color.g, color.b, 0.45f), 44, new Vector2(-dir * 0.4f, height * 0.5f), new Vector2(3.2f, height * 1.6f), "Brillo");
            CodeSprites.Add(body, CodeSprites.Square, dark, 45, new Vector2(-dir * 0.9f, height * 0.42f), new Vector2(1.9f, height * 0.84f), "Fondo");
            CodeSprites.Add(body, CodeSprites.Circle, dark, 45, new Vector2(0f, height * 0.78f), new Vector2(1.8f, 1.1f), "CrestaBorde");
            CodeSprites.Add(body, CodeSprites.Square, color, 46, new Vector2(-dir * 0.9f, height * 0.42f), new Vector2(1.7f, height * 0.8f), "Agua");
            CodeSprites.Add(body, CodeSprites.Circle, color, 46, new Vector2(0f, height * 0.78f), new Vector2(1.6f, 0.95f), "Cresta");
            CodeSprites.Add(body, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.7f), 47, new Vector2(dir * 0.2f, height * 0.86f), new Vector2(0.7f, 0.3f), "Espuma");
            body.gameObject.SetActive(warn <= 0f);

            // Aviso: una franja en el piso del lado de donde sale.
            if (warn > 0f)
                warnBand = CodeSprites.Add(transform, CodeSprites.Square, new Color(color.r, color.g, color.b, 0.35f), 43,
                    new Vector2(dir * 3f, 0.15f), new Vector2(6f, 0.3f), "Aviso");
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (warn > 0f)
            {
                warn -= dt;
                if (warnBand != null) warnBand.color = new Color(color.r, color.g, color.b, 0.2f + Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.5f);
                if (warn <= 0f)
                {
                    if (warnBand != null) Destroy(warnBand.gameObject);
                    if (body != null) body.gameObject.SetActive(true);
                }
                return;
            }

            Vector3 p = transform.position;
            p.x += dir * speed * dt;
            transform.position = p;
            if (body != null) body.localScale = new Vector3(1f, 1f + Mathf.Sin(Time.time * 12f) * 0.06f, 1f);
            if (Random.value < 0.4f) ParticleFX.Play(ParticleFX.Kind.Sparkle, new Vector2(p.x, floorY + height * 0.9f), color, 1);
            if (p.x < WalkableArea.MinX - 3f || p.x > WalkableArea.MaxX + 3f) { Destroy(gameObject); return; }

            if (hit) return;
            PlayerController player = PlayerController.Current;
            if (player == null || !player.Health.IsAlive) return;
            Vector2 pp = player.Position;
            if (Mathf.Abs(pp.x - p.x) < 1f && pp.y < floorY + height)
            {
                hit = true;
                DamageInfo info = DamageInfo.Create(damage, DamageKind.Environment, Team.Enemy, new Vector2(p.x - dir, floorY));
                info.blockable = false;
                info.knockback = push;
                player.Health.ApplyDamage(info);
            }
        }
    }
}
