using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Hazards
{
    /// <summary>
    /// Llamas AZULES en el piso (no es fuego de verdad: la INFLAMACIÓN del dragón del corazón): quema mientras estés encima y se apaga solo.
    /// Lo dejan las bolas de fuego al caer.
    /// </summary>
    public class FirePatch : MonoBehaviour
    {
        private float width, life, maxLife, damage, tick, emit;
        private SpriteRenderer[] flames;
        private bool tinted;
        private Color tint;

        /// <summary>Carpeta de sonidos del jefe que lo dejó (BossSfx): "Quema" cada vez que de verdad te quema.</summary>
        public string SoundBank { get; set; }

        public static FirePatch Spawn(Vector2 floorPoint, float width, float duration, float damage)
        {
            var go = new GameObject("Llamas azules en el piso");
            go.transform.position = new Vector3(floorPoint.x, floorPoint.y, 0f);
            var f = go.AddComponent<FirePatch>();
            f.width = width; f.life = f.maxLife = duration; f.damage = damage;
            return f;
        }

        /// <summary>Charco de otro color (el morado de las bolas mutadas del Homúnculo).</summary>
        public static FirePatch Spawn(Vector2 floorPoint, float width, float duration, float damage, Color color)
        {
            FirePatch f = Spawn(floorPoint, width, duration, damage);
            f.tinted = true;
            f.tint = color;
            f.name = "Charco mutado";
            return f;
        }

        private void Start()
        {
            flames = new SpriteRenderer[4];
            Color c = tinted ? new Color(tint.r, tint.g, tint.b, 0.85f) : new Color(0.3f, 0.7f, 1f, 0.85f);
            for (int i = 0; i < flames.Length; i++)
            {
                float x = Mathf.Lerp(-width * 0.4f, width * 0.4f, i / 3f);
                flames[i] = CodeSprites.Add(transform, CodeSprites.Glow, c, 46,
                    new Vector2(x, 0.6f), new Vector2(width * 0.45f, 1.6f), "Llama");
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            if (life <= 0f) { Destroy(gameObject); return; }
            float fade = Mathf.Clamp01(life / 0.4f) * Mathf.Clamp01((maxLife - life) / 0.15f);
            for (int i = 0; i < flames.Length; i++)
            {
                if (flames[i] == null) continue;
                float f = 0.75f + Mathf.Sin(Time.time * 18f + i * 1.7f) * 0.25f;
                flames[i].transform.localScale = new Vector3(width * 0.45f, 1.6f * f * fade, 1f);
                Color c = flames[i].color; c.a = 0.85f * fade; flames[i].color = c;
            }
            emit -= dt;
            if (emit <= 0f)
            {
                emit = 0.07f;
                Vector2 at = new Vector2(transform.position.x + Random.Range(-width * 0.45f, width * 0.45f), transform.position.y + 0.3f);
                if (tinted) ParticleFX.Play(ParticleFX.Kind.Fire, at, Color.Lerp(tint, Color.white, Random.value * 0.4f), 2);
                else ParticleFX.Fire(at, 2);
            }

            if (tick > 0f) { tick -= dt; return; }
            PlayerController player = PlayerController.Current;
            if (player == null || !player.Health.IsAlive) return;
            Hurtbox box = player.GetComponent<Hurtbox>();
            var zone = new Rect(transform.position.x - width * 0.5f, transform.position.y, width, 1.7f);
            if (box == null || !box.IsAlive || !box.OverlapsRect(zone)) return;
            DamageInfo info = DamageInfo.Create(damage, DamageKind.Environment, Team.Enemy, transform.position);
            info.knockback = 4f;
            bool burned = box.Damageable.ApplyDamage(info).outcome == HitOutcome.Damaged;
            if (burned && SoundBank != null) Audio.BossSfx.At(SoundBank, "Quema", box.Center, 0.7f);
            tick = 0.5f;
        }
    }
}
