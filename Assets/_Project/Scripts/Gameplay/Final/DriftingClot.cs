using System.Collections.Generic;
using HealingKnight.Gameplay.Effects;
using UnityEngine;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// TROMBO que viaja con la sangre (sala de metástasis de la ARTERIA): un coágulo oscuro que cruza la pantalla de
    /// derecha a izquierda ondulando. Esquívalo con la nave (o pasa de lado con el dash).
    /// </summary>
    public class DriftingClot : MonoBehaviour
    {
        private static readonly List<DriftingClot> all = new List<DriftingClot>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all.Clear();

        public static void ClearAll()
        {
            for (int i = all.Count - 1; i >= 0; i--)
                if (all[i] != null) Destroy(all[i].gameObject);
            all.Clear();
        }

        private float speed, endX, baseY, seed, size, hitCooldown;
        private Transform body;

        public static DriftingClot Spawn(Vector2 at, float speed, float endX, float size)
        {
            var go = new GameObject("TromboQueViaja");
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var c = go.AddComponent<DriftingClot>();
            c.speed = speed;
            c.endX = endX;
            c.baseY = at.y;
            c.size = size;
            c.seed = Random.value * 10f;
            c.Build();
            return c;
        }

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private void Build()
        {
            body = new GameObject("Trombo").transform;
            body.SetParent(transform, false);
            Color clot = new Color(0.45f, 0.05f, 0.1f), fibrin = new Color(0.95f, 0.85f, 0.7f, 0.85f);
            CodeSprites.Add(body, CodeSprites.Circle, new Color(0.15f, 0f, 0.03f), 20, Vector2.zero, new Vector2(size * 1.15f, size), "Borde");
            CodeSprites.Add(body, CodeSprites.Circle, clot, 21, Vector2.zero, new Vector2(size * 1.05f, size * 0.9f), "Coagulo");
            for (int i = 0; i < 3; i++)
            {
                SpriteRenderer f = CodeSprites.Add(body, CodeSprites.Square, fibrin, 22, new Vector2((i - 1) * size * 0.25f, (i % 2 - 0.5f) * size * 0.2f),
                    new Vector2(size * 0.7f, 0.06f), "Fibrina");
                f.transform.localRotation = Quaternion.Euler(0f, 0f, 30f - i * 35f);
            }
            CodeSprites.Add(body, CodeSprites.Circle, new Color(1f, 0.6f, 0.6f, 0.45f), 23, new Vector2(-size * 0.2f, size * 0.2f), Vector2.one * size * 0.2f, "Brillo");
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (hitCooldown > 0f) hitCooldown -= dt;
            Vector3 p = transform.position;
            p.x -= speed * dt;
            p.y = baseY + Mathf.Sin(Time.time * 2.2f + seed) * 0.5f;
            transform.position = p;
            if (body != null) body.Rotate(0f, 0f, 70f * dt);
            if (p.x < endX) { Destroy(gameObject); return; }
            if (hitCooldown <= 0f && FinalFX.HitPlayerCircle(p, size * 0.48f, 10f, 5f))
            {
                hitCooldown = 1f;
                ParticleFX.Play(ParticleFX.Kind.Burst, p, new Color(0.6f, 0.08f, 0.12f), 10);
            }
        }
    }
}
