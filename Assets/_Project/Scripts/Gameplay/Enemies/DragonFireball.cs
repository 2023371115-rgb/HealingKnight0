using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Hazards;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// Bola de LLAMA AZUL del dragón (T. cruzi): no es fuego de verdad, es energía de inflamación que parece fuego.
    /// Vuela en ARCO hasta donde estabas. Si te pega quema; si cae al piso revienta y deja llamas azules un rato
    /// (FirePatch). El escudo la bloquea.
    /// </summary>
    public class DragonFireball : MonoBehaviour
    {
        private const float Gravity = 16f;
        private Vector2 velocity;
        private float floorY, damage, life = 4f, emit;
        private bool angry, tinted;
        private Color tint;
        private string soundBank;
        private SpriteRenderer core, glow;

        /// <summary>
        /// Lanza una bola desde 'from' para caer en 'target' en 'flightTime' segundos. 'soundBank' = carpeta de sonidos del
        /// jefe que la escupe (BossSfx): "Fuego_Cae" al reventar en el piso y "Quema" si te da.
        /// </summary>
        public static DragonFireball Launch(Vector2 from, Vector2 target, float flightTime, float floorY, float damage, bool angry, string soundBank)
        {
            var go = new GameObject("Bola de llama azul");
            go.transform.position = from;
            var b = go.AddComponent<DragonFireball>();
            float t = Mathf.Max(0.4f, flightTime);
            b.velocity = new Vector2((target.x - from.x) / t, (target.y - from.y) / t + 0.5f * Gravity * t);
            b.floorY = floorY; b.damage = damage; b.angry = angry; b.soundBank = soundBank;
            return b;
        }

        /// <summary>La misma bola pero de otro color (las bolas MUTADAS del Homúnculo son moradas y dejan charco morado).</summary>
        public static DragonFireball Launch(Vector2 from, Vector2 target, float flightTime, float floorY, float damage, bool angry, string soundBank, Color color)
        {
            DragonFireball b = Launch(from, target, flightTime, floorY, damage, angry, soundBank);
            b.tinted = true;
            b.tint = color;
            b.name = "Bola mutada";
            return b;
        }

        private Color GlowColor => tinted ? new Color(tint.r, tint.g, tint.b, 0.8f) : new Color(0.25f, 0.6f, 1f, 0.8f);
        private Color CoreColor => tinted ? Color.Lerp(tint, Color.white, 0.6f) : new Color(0.85f, 0.97f, 1f);

        private void Start()
        {
            glow = CodeSprites.Add(transform, CodeSprites.Glow, GlowColor, 47, Vector2.zero, Vector2.one * 1.8f, "Resplandor");
            core = CodeSprites.Add(transform, CodeSprites.Circle, CoreColor, 48, Vector2.zero, Vector2.one * 0.6f, "Bola");
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            velocity.y -= Gravity * dt;
            Vector2 pos = (Vector2)transform.position + velocity * dt;
            transform.position = pos;
            if (glow != null) glow.transform.localScale = Vector3.one * (1.6f + Mathf.Sin(Time.time * 25f) * 0.25f);
            emit -= dt;
            if (emit <= 0f)
            {
                emit = 0.04f;
                if (tinted) ParticleFX.Play(ParticleFX.Kind.Fire, pos, Color.Lerp(tint, Color.white, Random.value * 0.5f), 1);
                else ParticleFX.Fire(pos, 1);
            }

            PlayerController player = PlayerController.Current;
            if (player != null && player.Health.IsAlive)
            {
                Hurtbox box = player.GetComponent<Hurtbox>();
                if (box != null && box.IsAlive && box.OverlapsCircle(pos, 0.45f))
                {
                    DamageInfo info = DamageInfo.Create(damage, DamageKind.Projectile, Team.Enemy, pos);
                    info.knockback = 5f;
                    bool burned = box.Damageable.ApplyDamage(info).outcome == HitOutcome.Damaged;
                    BossSfx.At(soundBank, burned ? "Quema" : "Fuego_Cae", pos, 0.8f);
                    Burst(pos, false);
                    return;
                }
            }
            if (pos.y <= floorY + 0.2f && velocity.y < 0f) { Burst(new Vector2(pos.x, floorY), true); return; }
            if (life <= 0f) Destroy(gameObject);
        }

        private void Burst(Vector2 at, bool leaveFire)
        {
            ParticleFX.Explosion(at, tinted ? tint : new Color(0.35f, 0.75f, 1f));
            if (leaveFire) BossSfx.At(soundBank, "Fuego_Cae", at, 0.75f);
            if (leaveFire && WalkableArea.MinX < at.x && at.x < WalkableArea.MaxX)
            {
                FirePatch fire = tinted
                    ? FirePatch.Spawn(at, angry ? 2.4f : 1.9f, 2f, 6f, tint)
                    : FirePatch.Spawn(at, angry ? 2.4f : 1.9f, angry ? 2f : 1.5f, 6f);
                fire.SoundBank = soundBank;
            }
            Destroy(gameObject);
        }
    }
}
