using System;
using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// ESTRUCTURA que se rompe a balazos (placa de membrana, nódulo de granuloma, célula infectada, ancla de fimbria,
    /// muro de fibrina, vesícula...). Tiene vida, puede regenerarse, puede DETENER las cápsulas y puede ser SÓLIDA
    /// (bloquea el paso). Las bombas le pegan más. 'DamageFilter' deja que solo ciertos medicamentos le hagan daño.
    /// </summary>
    public class DestructibleStructure : MonoBehaviour, IDamageable
    {
        public static readonly List<DestructibleStructure> Active = new List<DestructibleStructure>();

        [SerializeField] private float maxHp = 20f;
        [SerializeField] private float bombMultiplier = 2f;
        [SerializeField] private bool blocksShots = true;
        [SerializeField] private Sprite art;
        private float hp, regenPerSecond, regenDelay, sinceHit;
        private SpriteRenderer main;
        private Color baseColor;
        private float flash;
        private Vector2 size;
        private BoxCollider2D solidCollider;

        public string Tag { get; set; }
        public object Owner { get; set; }
        public float Hp => hp;
        public float MaxHp => maxHp;
        public float Health01 => maxHp > 0f ? hp / maxHp : 0f;
        public Team Team => Team.Enemy;
        public bool IsAlive => hp > 0f;
        public bool BlocksShots => blocksShots;
        public bool Solid => solidCollider != null;
        public Vector2 Size => size;
        public Func<DamageInfo, float> DamageFilter { get; set; }

        public event Action<DestructibleStructure> Broken;
        public event Action<DestructibleStructure, DamageInfo, float> Damaged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active.Clear();

        public static DestructibleStructure Create(string name, Vector2 position, Vector2 size, float hp, Color color, bool blocksShots,
            bool solid, string tag = null, object owner = null, Sprite art = null)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            DestructibleStructure s = go.AddComponent<DestructibleStructure>();
            s.maxHp = s.hp = Mathf.Max(1f, hp);
            s.blocksShots = blocksShots;
            s.Tag = tag;
            s.Owner = owner;
            s.art = art;
            s.size = new Vector2(Mathf.Max(0.2f, size.x), Mathf.Max(0.2f, size.y));
            s.baseColor = color;
            Hurtbox box = go.AddComponent<Hurtbox>();
            box.SetBox(Vector2.zero, s.size);
            if (art != null) s.main = CodeSprites.AddArt(go.transform, art, s.size.x, 24, Vector2.zero);
            else
            {
                CodeSprites.Add(go.transform, CodeSprites.Circle, Color.Lerp(color, Color.black, 0.5f), 23, Vector2.zero, s.size * 1.12f, "Contorno");
                s.main = CodeSprites.Add(go.transform, CodeSprites.Circle, color, 24, Vector2.zero, s.size, "Cuerpo");
                CodeSprites.Add(go.transform, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.35f), 25, new Vector2(-s.size.x * 0.18f, s.size.y * 0.2f), s.size * 0.3f, "Brillo");
            }
            if (solid)
            {
                go.layer = PhysicsLayers.Ground;
                s.solidCollider = go.AddComponent<BoxCollider2D>();
                s.solidCollider.size = s.size * 0.9f;
            }
            return s;
        }

        /// <summary>Se rehace sola si no la golpean en 'delay' segundos.</summary>
        public DestructibleStructure Regenerates(float perSecond, float delay)
        {
            regenPerSecond = Mathf.Max(0f, perSecond);
            regenDelay = Mathf.Max(0f, delay);
            return this;
        }

        public void SetBombMultiplier(float m) => bombMultiplier = Mathf.Max(0f, m);

        public void Heal(float amount)
        {
            if (hp <= 0f || amount <= 0f) return;
            hp = Mathf.Min(maxHp, hp + amount);
        }

        public void Resize(Vector2 newSize)
        {
            size = new Vector2(Mathf.Max(0.2f, newSize.x), Mathf.Max(0.2f, newSize.y));
            Hurtbox box = GetComponent<Hurtbox>();
            if (box != null) box.SetBox(Vector2.zero, size);
            if (solidCollider != null) solidCollider.size = size * 0.9f;
            foreach (SpriteRenderer r in GetComponentsInChildren<SpriteRenderer>())
            {
                if (art != null) continue;
                float k = r.name == "Contorno" ? 1.12f : r.name == "Brillo" ? 0.3f : 1f;
                r.transform.localScale = new Vector3(size.x * k, size.y * k, 1f);
            }
        }

        private void OnEnable() => Active.Add(this);
        private void OnDisable() => Active.Remove(this);

        public HitResult ApplyDamage(DamageInfo info)
        {
            if (hp <= 0f || info.sourceTeam != Team.Player) return HitResult.Ignored;
            float amount = Mathf.Max(1f, info.amount) * (info.fromBomb ? bombMultiplier : 1f);
            if (DamageFilter != null) amount *= Mathf.Max(0f, DamageFilter(info));
            sinceHit = 0f;
            if (amount <= 0f)
            {
                flash = 0.1f;
                return new HitResult { outcome = HitOutcome.Resisted, effectiveness = Effectiveness.Ineffective };
            }
            hp -= amount;
            flash = 0.08f;
            Damaged?.Invoke(this, info, amount);
            bool dies = hp <= 0f;
            if (dies) Break();
            // Si no detiene disparos, la cápsula le hace daño y sigue de largo (Ignored = el proyectil continúa).
            if (!blocksShots) return HitResult.Ignored;
            return new HitResult { outcome = dies ? HitOutcome.Killed : HitOutcome.Damaged, effectiveness = Effectiveness.Effective, damageDealt = amount };
        }

        /// <summary>Se rompe ya (al terminar el encuentro, una bomba, lo que sea).</summary>
        public void Break()
        {
            if (this == null) return;
            bool wasAlive = hp > 0f;
            hp = 0f;
            if (wasAlive)
            {
                ParticleFX.Play(ParticleFX.Kind.Burst, transform.position, Color.Lerp(baseColor, Color.white, 0.4f), 10);
                Sfx.EffectAt("Placa_Rompe", transform.position, 0.5f);
                Broken?.Invoke(this);
            }
            Destroy(gameObject);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            sinceHit += dt;
            if (regenPerSecond > 0f && hp > 0f && hp < maxHp && sinceHit >= regenDelay) hp = Mathf.Min(maxHp, hp + regenPerSecond * dt);
            if (main == null) return;
            if (flash > 0f) { flash -= dt; main.color = Color.white; return; }
            float k = 0.55f + 0.45f * Health01;   // se ve más pálida cuando está por romperse
            main.color = new Color(baseColor.r * k + (1f - k) * 0.9f, baseColor.g * k + (1f - k) * 0.9f, baseColor.b * k + (1f - k) * 0.9f, baseColor.a);
        }
    }
}
