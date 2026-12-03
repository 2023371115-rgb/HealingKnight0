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

        public static FirePatch Spawn(Vector2 floorPoint, float width, float duration, float damage)
        {
            var go = new GameObject("Llamas azules en el piso");
            go.transform.position = new Vector3(floorPoint.x, floorPoint.y, 0f);
            var f = go.AddComponent<FirePatch>();
            f.width = width; f.life = f.maxLife = duration; f.damage = damage;
            return f;
        }

        private void Start()
        {
            flames = new SpriteRenderer[4];
            for (int i = 0; i < flames.Length; i++)
            {
                float x = Mathf.Lerp(-width * 0.4f, width * 0.4f, i / 3f);
                flames[i] = CodeSprites.Add(transform, CodeSprites.Glow, new Color(0.3f, 0.7f, 1f, 0.85f), 46,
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
                ParticleFX.Fire(new Vector2(transform.position.x + Random.Range(-width * 0.45f, width * 0.45f), transform.position.y + 0.3f), 2);
            }

            if (tick > 0f) { tick -= dt; return; }
            PlayerController player = PlayerController.Current;
            if (player == null || !player.Health.IsAlive) return;
            Hurtbox box = player.GetComponent<Hurtbox>();
            var zone = new Rect(transform.position.x - width * 0.5f, transform.position.y, width, 1.7f);
            if (box == null || !box.IsAlive || !box.OverlapsRect(zone)) return;
            DamageInfo info = DamageInfo.Create(damage, DamageKind.Environment, Team.Enemy, transform.position);
            info.knockback = 4f;
            box.Damageable.ApplyDamage(info);
            tick = 0.5f;
        }
    }
}
