using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Hazards
{
    /// <summary>
    /// Onda de energía que corre por el PISO (el "pulso del cinetoplasto" de CRUZI): sale de un punto hacia un lado
    /// y te pega si estás parado donde pasa. Se esquiva saltando. El escudo no la para.
    /// </summary>
    public class GroundPulseWave : MonoBehaviour
    {
        private float dir, speed, damage, floorY;
        private bool hit;
        private string soundBank;
        private Color color;
        private SpriteRenderer glow, core;
        private float emit;

        /// <param name="soundBank">Carpeta de sonidos del jefe que la lanza (BossSfx): "Onda" al salir y "Golpea" si te pega.</param>
        public static GroundPulseWave Spawn(Vector2 floorPoint, float direction, float speed, float damage, Color color, string soundBank = null)
        {
            var go = new GameObject("Pulso");
            go.transform.position = new Vector3(floorPoint.x, floorPoint.y, 0f);
            var w = go.AddComponent<GroundPulseWave>();
            w.dir = Mathf.Sign(direction); w.speed = speed; w.damage = damage; w.floorY = floorPoint.y; w.color = color;
            w.soundBank = soundBank;
            if (soundBank != null) Audio.BossSfx.At(soundBank, "Onda", floorPoint, 0.6f);   // las dos (izquierda y derecha) salen juntas: suena una
            return w;
        }

        private void Start()
        {
            glow = CodeSprites.Add(transform, CodeSprites.Glow, new Color(color.r, color.g, color.b, 0.8f), 46, new Vector2(0f, 0.6f), new Vector2(1.6f, 1.8f), "Onda");
            core = CodeSprites.Add(transform, CodeSprites.Glow, new Color(1f, 1f, 1f, 0.8f), 47, new Vector2(0f, 0.35f), new Vector2(0.6f, 1f), "Centro");
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Vector3 p = transform.position;
            p.x += dir * speed * dt;
            transform.position = p;
            float wob = 1f + Mathf.Sin(Time.time * 30f) * 0.12f;
            if (glow != null) glow.transform.localScale = new Vector3(1.6f, 1.8f * wob, 1f);
            emit -= dt;
            if (emit <= 0f) { emit = 0.05f; ParticleFX.Play(ParticleFX.Kind.Sparkle, new Vector2(p.x, floorY + 0.3f), color, 2); }
            if (p.x < WalkableArea.MinX - 1f || p.x > WalkableArea.MaxX + 1f) { Destroy(gameObject); return; }

            if (hit) return;
            PlayerController player = PlayerController.Current;
            if (player == null || !player.Health.IsAlive) return;
            if (Mathf.Abs(player.Position.x - p.x) < 0.7f && player.Position.y < floorY + 1.1f)
            {
                hit = true;
                DamageInfo info = DamageInfo.Create(damage, DamageKind.Environment, Team.Enemy, new Vector2(p.x, floorY));
                info.blockable = false;
                info.knockback = 5f;
                bool hurt = player.Health.ApplyDamage(info).outcome == HitOutcome.Damaged;
                if (hurt && soundBank != null) Audio.BossSfx.At(soundBank, "Golpea", player.Position, 0.8f);
            }
        }
    }
}
