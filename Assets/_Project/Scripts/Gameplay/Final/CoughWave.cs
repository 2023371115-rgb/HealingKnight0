using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using UnityEngine;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// OLA DE TOS del Homúnculo en la fase 3 (copiada de la Reina de la tos ferina): sale hacia un lado a una de dos
    /// alturas. BAJA (anaranjada, pegada al piso): se SALTA. ALTA (rosa, a la altura del pecho): se esquiva AGACHADO.
    /// Pega una vez y se va. El escudo no la para (es aire).
    /// </summary>
    public class CoughWave : MonoBehaviour
    {
        private static readonly List<CoughWave> all = new List<CoughWave>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all.Clear();

        public static void ClearAll()
        {
            for (int i = all.Count - 1; i >= 0; i--)
                if (all[i] != null) Destroy(all[i].gameObject);
            all.Clear();
        }

        public static readonly Color LowColor = new Color(1f, 0.55f, 0.25f);
        public static readonly Color HighColor = new Color(1f, 0.55f, 0.85f);
        private const float LowTop = 1.05f, HighBottom = 1.2f, HighTop = 2.6f;

        private int dir;
        private bool high, hit;
        private float speed, damage, floorY, emit;
        private SpriteRenderer[] arcs;

        public static CoughWave Spawn(Vector2 floorPoint, int direction, bool high, float speed, float damage)
        {
            var go = new GameObject(high ? "OlaTosAlta" : "OlaTosBaja");
            go.transform.position = new Vector3(floorPoint.x, floorPoint.y, 0f);
            var w = go.AddComponent<CoughWave>();
            w.dir = direction >= 0 ? 1 : -1;
            w.high = high;
            w.speed = speed;
            w.damage = damage;
            w.floorY = floorPoint.y;
            w.Build();
            return w;
        }

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private void Build()
        {
            Color c = high ? HighColor : LowColor;
            float y0 = high ? HighBottom : 0f, y1 = high ? HighTop : LowTop, mid = (y0 + y1) * 0.5f, h = y1 - y0;
            arcs = new SpriteRenderer[3];
            for (int i = 0; i < arcs.Length; i++)
            {
                arcs[i] = CodeSprites.Add(transform, CodeSprites.Ring, new Color(c.r, c.g, c.b, 0.85f - i * 0.22f), 45,
                    new Vector2(-dir * i * 0.35f, mid), new Vector2(0.9f + i * 0.2f, h * (1.15f + i * 0.12f)), "Onda");
            }
            CodeSprites.Add(transform, CodeSprites.Glow, new Color(c.r, c.g, c.b, 0.5f), 44, new Vector2(0f, mid), new Vector2(1.4f, h * 1.4f), "Aire");
            // Pista: flecha de qué hacer (arriba = salta, abajo = agáchate), hecha con dos palitos.
            Vector2 tip = new Vector2(0f, y1 + 0.5f);
            float sign = high ? -1f : 1f;   // la punta hacia abajo en la ola alta
            for (int s = -1; s <= 1; s += 2)
            {
                SpriteRenderer stick = CodeSprites.Add(transform, CodeSprites.Square, Color.white, 46,
                    tip + new Vector2(s * 0.13f, -sign * 0.1f), new Vector2(0.09f, 0.34f), "Flecha");
                stick.transform.localRotation = Quaternion.Euler(0f, 0f, s * sign * 40f);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Vector3 p = transform.position;
            p.x += dir * speed * dt;
            transform.position = p;
            float wob = 1f + Mathf.Sin(Time.time * 26f) * 0.08f;
            if (arcs != null)
                for (int i = 0; i < arcs.Length; i++)
                    if (arcs[i] != null) arcs[i].transform.localScale = new Vector3((0.9f + i * 0.2f) * wob, arcs[i].transform.localScale.y, 1f);
            emit -= dt;
            if (emit <= 0f)
            {
                emit = 0.06f;
                float y = floorY + (high ? Random.Range(HighBottom, HighTop) : Random.Range(0.1f, LowTop));
                ParticleFX.Play(ParticleFX.Kind.Sparkle, new Vector2(p.x - dir * 0.3f, y), high ? HighColor : LowColor, 1);
            }
            if (p.x < WalkableArea.MinX - 1.5f || p.x > WalkableArea.MaxX + 1.5f) { Destroy(gameObject); return; }

            if (hit) return;
            Rect zone = new Rect(p.x - 0.45f, floorY + (high ? HighBottom : 0f), 0.9f, high ? HighTop - HighBottom : LowTop);
            if (FinalFX.HitPlayer(zone, damage, 6f, new Vector2(p.x - dir, floorY + 1f), DamageKind.Projectile, false)) hit = true;
        }
    }
}
