using System;
using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// ZONA PELIGROSA reutilizable: nube (histamina, toxina, fiebre) o mancha en el piso (púrpura, biopelícula,
    /// charco de plasma, ampollas). Mientras Knight está adentro le hace daño poco a poco y/o lo frena; puede crecer,
    /// durar para siempre hasta que la limpien y avisar cuando se limpia. Lleva una etiqueta ('Tag') para que un
    /// medicamento o una intervención limpie solo las suyas. Todas se registran en 'Active' (con tope por quien las crea).
    /// </summary>
    public class HazardCloud : MonoBehaviour
    {
        public enum Shape { Cloud, FloorPatch }

        public static readonly List<HazardCloud> Active = new List<HazardCloud>();

        [SerializeField] private Sprite art;
        private Shape shape;
        private Vector2 size, maxSize;
        private float damagePerSecond, slow = 1f, lifetime, growRate, age, tick, fade = -1f;
        private Color color;
        private Action<PlayerController, float> whileInside;
        private bool affectsFlying;
        private Action<HazardCloud> cleared;
        private readonly List<SpriteRenderer> puffs = new List<SpriteRenderer>();
        private Transform body;

        public string Tag { get; private set; }
        public object Owner { get; private set; }
        public Vector2 Size => size;
        public bool Fading => fade >= 0f;
        public bool PlayerInside { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active.Clear();

        /// <summary>
        /// 'size' = medio ancho y medio alto (nube) o medio ancho y alto (mancha). 'lifetime' ≤ 0 = hasta que la limpien.
        /// </summary>
        public static HazardCloud Spawn(string tag, Shape shape, Vector2 center, Vector2 size, Color color, float damagePerSecond,
            float slowMultiplier, float lifetime, object owner = null, Sprite art = null)
        {
            var go = new GameObject("Zona_" + tag);
            go.transform.position = center;
            HazardCloud c = go.AddComponent<HazardCloud>();
            c.Tag = tag;
            c.Owner = owner;
            c.shape = shape;
            c.size = c.maxSize = new Vector2(Mathf.Max(0.2f, size.x), Mathf.Max(0.1f, size.y));
            c.color = color;
            c.damagePerSecond = Mathf.Max(0f, damagePerSecond);
            c.slow = Mathf.Clamp(slowMultiplier, 0.2f, 1f);
            c.lifetime = lifetime;
            c.art = art;
            c.BuildArt();
            return c;
        }

        /// <summary>Crece 'rate' unidades por segundo hasta 'max' (medio ancho).</summary>
        public HazardCloud Grow(float rate, float maxHalfWidth)
        {
            growRate = Mathf.Max(0f, rate);
            maxSize = new Vector2(Mathf.Max(size.x, maxHalfWidth), shape == Shape.Cloud ? Mathf.Max(size.y, maxHalfWidth * size.y / size.x) : size.y);
            return this;
        }

        public HazardCloud WhileInside(Action<PlayerController, float> callback) { whileInside = callback; return this; }

        /// <summary>También afecta a la nave en los niveles de vuelo (por omisión solo a pie).</summary>
        public HazardCloud AffectsFlying() { affectsFlying = true; return this; }
        public HazardCloud OnCleared(Action<HazardCloud> callback) { cleared = callback; return this; }

        /// <summary>Crece de golpe (expansión de lesiones).</summary>
        public void Expand(float factor, float limitHalfWidth)
        {
            float nx = Mathf.Min(limitHalfWidth, size.x * factor);
            float k = nx / size.x;
            size = new Vector2(nx, shape == Shape.Cloud ? size.y * k : size.y);
            maxSize = Vector2.Max(maxSize, size);
        }

        public bool Contains(Vector2 p)
        {
            Vector2 c = transform.position;
            if (shape == Shape.FloorPatch) return Mathf.Abs(p.x - c.x) <= size.x && p.y >= c.y - 0.3f && p.y <= c.y + size.y;
            Vector2 d = p - c;
            return (d.x * d.x) / (size.x * size.x) + (d.y * d.y) / (size.y * size.y) <= 1f;
        }

        /// <summary>La limpian (medicamento, intervención, murió quien la hizo): se desvanece.</summary>
        public void Clear(float fadeTime = 0.35f)
        {
            if (fade >= 0f) return;
            fade = 0f;
            lifetime = Mathf.Max(0.05f, fadeTime);
            age = 0f;
            cleared?.Invoke(this);
        }

        /// <summary>Limpia las zonas con esa etiqueta cerca de 'center' (radio ≤ 0 = todas). Devuelve cuántas.</summary>
        public static int ClearTagged(string tag, Vector2 center, float radius)
        {
            int n = 0;
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                HazardCloud c = Active[i];
                if (c == null || c.Fading || (tag != null && c.Tag != tag)) continue;
                if (radius > 0f && Vector2.Distance(c.transform.position, center) > radius + c.size.x) continue;
                c.Clear();
                n++;
            }
            return n;
        }

        /// <summary>Cuántas zonas vivas de esa etiqueta tiene ese dueño (para no pasar el tope).</summary>
        public static int Count(string tag, object owner)
        {
            int n = 0;
            foreach (HazardCloud c in Active) if (c != null && !c.Fading && c.Tag == tag && (owner == null || c.Owner == owner)) n++;
            return n;
        }

        private void OnEnable() => Active.Add(this);
        private void OnDisable() => Active.Remove(this);

        private void BuildArt()
        {
            body = new GameObject("Dibujo").transform;
            body.SetParent(transform, false);
            if (art != null)
            {
                CodeSprites.AddArt(body, art, size.x * 2f, 26, shape == Shape.FloorPatch ? new Vector2(0f, size.y * 0.5f) : Vector2.zero);
                return;
            }
            var rnd = new System.Random(Mathf.RoundToInt(transform.position.x * 17f + transform.position.y * 31f));
            if (shape == Shape.FloorPatch)
            {
                puffs.Add(CodeSprites.Add(body, CodeSprites.Square, new Color(color.r, color.g, color.b, 0.55f), 26, new Vector2(0f, size.y * 0.5f), new Vector2(1f, 1f), "Mancha"));
                for (int i = 0; i < 4; i++)
                    puffs.Add(CodeSprites.Add(body, CodeSprites.Circle, new Color(color.r, color.g, color.b, 0.5f), 26,
                        new Vector2(((float)rnd.NextDouble() - 0.5f), 0.1f), new Vector2(0.5f, 0.35f), "Borde" + i));
            }
            else
            {
                for (int i = 0; i < 6; i++)
                    puffs.Add(CodeSprites.Add(body, CodeSprites.Glow, new Color(color.r, color.g, color.b, 0.5f), 26,
                        new Vector2(((float)rnd.NextDouble() - 0.5f) * 1.2f, ((float)rnd.NextDouble() - 0.5f) * 1.2f), Vector2.one, "Nube" + i));
            }
            ApplySize();
        }

        private void ApplySize()
        {
            if (body == null || art != null) return;
            if (shape == Shape.FloorPatch)
            {
                if (puffs.Count > 0)
                {
                    puffs[0].transform.localScale = new Vector3(size.x * 2f, size.y, 1f);
                    puffs[0].transform.localPosition = new Vector3(0f, size.y * 0.5f, 0f);
                }
                for (int i = 1; i < puffs.Count; i++)
                {
                    Transform t = puffs[i].transform;
                    float side = (i % 2 == 0 ? 1f : -1f) * size.x * (0.6f + 0.1f * i);
                    t.localPosition = new Vector3(Mathf.Clamp(side, -size.x, size.x), size.y * 0.5f, 0f);
                    t.localScale = new Vector3(size.y * 1.4f, size.y * 1.1f, 1f);
                }
                return;
            }
            for (int i = 0; i < puffs.Count; i++)
            {
                float a = i * 1.047f + age * 0.6f;
                puffs[i].transform.localPosition = new Vector3(Mathf.Cos(a) * size.x * 0.45f, Mathf.Sin(a) * size.y * 0.45f, 0f);
                puffs[i].transform.localScale = new Vector3(size.x * 1.3f, size.y * 1.3f, 1f);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (fade >= 0f || lifetime > 0f)
            {
                if (age >= lifetime) { Destroy(gameObject); return; }
            }
            if (growRate > 0f && fade < 0f && size.x < maxSize.x)
            {
                float nx = Mathf.Min(maxSize.x, size.x + growRate * dt);
                float k = nx / size.x;
                size = new Vector2(nx, shape == Shape.Cloud ? Mathf.Min(maxSize.y, size.y * k) : size.y);
            }
            ApplySize();
            float alphaK = fade >= 0f ? 1f - age / lifetime : lifetime > 0f ? Mathf.Clamp01((lifetime - age) / 0.5f) : 1f;
            alphaK *= Mathf.Clamp01(age / 0.25f);
            foreach (SpriteRenderer r in puffs)
                if (r != null) r.color = new Color(color.r, color.g, color.b, 0.5f * alphaK * (0.85f + 0.15f * Mathf.Sin(age * 3f)));
            if (fade >= 0f) { PlayerInside = false; return; }

            PlayerController p = PlayerController.Current;
            // Las manchas del piso se pisan (pies); las nubes te envuelven (centro del cuerpo).
            PlayerInside = p != null && p.Health.IsAlive && (affectsFlying || !p.IsFlying) &&
                           Contains(shape == Shape.FloorPatch && !p.IsFlying ? p.Position : p.Motor.Center);
            if (!PlayerInside) { tick = 0f; return; }
            whileInside?.Invoke(p, dt);
            if (slow < 1f) p.ApplySlow(slow, 0.4f);
            if (damagePerSecond <= 0f) return;
            tick -= dt;
            if (tick > 0f) return;
            tick = 0.5f;
            Hurtbox box = p.GetComponent<Hurtbox>();
            if (box == null) return;
            DamageInfo info = DamageInfo.Create(damagePerSecond * 0.5f, DamageKind.Environment, Team.Enemy, transform.position);
            info.knockback = 0f;
            box.Damageable.ApplyDamage(info);
        }
    }
}
