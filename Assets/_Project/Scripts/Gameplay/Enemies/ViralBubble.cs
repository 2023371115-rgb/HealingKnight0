using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// Burbuja viral del estallido del Rinovirus del Cornete. La reutiliza el jefe (pool): vuela recto, se anima,
    /// daña UNA vez a Knight (por su Hurtbox: respeta invulnerabilidad y escudo), revienta al tocarlo, al chocar con
    /// el piso, una plataforma o el techo, o al acabarse su vida. En fase 2 puede rebotar UNA vez en las paredes de la arena.
    /// Suena a pelotita: el rebote sube de tono con la velocidad, y es distinto si truena contra algo, contra Knight o sola.
    /// Avanza con Time.deltaTime (respeta la pausa).
    /// </summary>
    public sealed class ViralBubble : MonoBehaviour
    {
        private const float FlyFps = 10f, PopFps = 12f;

        private SpriteRenderer sr;
        private Sprite[] fly, pop;
        private float flyScale = 1f, popScale = 1f, radius = 0.4f;
        private Vector2 velocity;
        private float damage, life, maxLife, animTime, minX, maxX, floorY, ceilingY;
        private int bouncesLeft;
        private bool popping;
        private int groundMask;

        /// <summary>¿Sigue volando y puede dañar?</summary>
        public bool Dangerous => gameObject.activeSelf && !popping;

        internal static ViralBubble Create(Transform parent, Sprite[] flyFrames, Sprite[] popFrames, float diameter, int sortingOrder)
        {
            var go = new GameObject("Burbuja viral");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<ViralBubble>();
            b.sr = go.AddComponent<SpriteRenderer>();
            b.sr.sortingOrder = sortingOrder;
            b.fly = flyFrames;
            b.pop = popFrames;
            b.radius = diameter * 0.5f * 0.85f;   // el collider es un poco menor que el dibujo (el brillo no lastima)
            if (flyFrames != null && flyFrames.Length > 0) b.flyScale = diameter / Mathf.Max(0.01f, flyFrames[0].bounds.size.x);
            if (popFrames != null && popFrames.Length > 0) b.popScale = diameter * 1.6f / Mathf.Max(0.01f, popFrames[0].bounds.size.x);
            b.groundMask = 1 << PhysicsLayers.Ground;
            go.SetActive(false);
            return b;
        }

        internal void Launch(Vector2 position, Vector2 vel, float dmg, float lifeSeconds, int wallBounces,
            float arenaMinX, float arenaMaxX, float floor, float ceiling)
        {
            transform.position = position;
            velocity = vel;
            damage = dmg;
            maxLife = lifeSeconds;
            life = 0f;
            animTime = 0f;
            bouncesLeft = wallBounces;
            minX = arenaMinX;
            maxX = arenaMaxX;
            floorY = floor;
            ceilingY = ceiling;
            popping = false;
            transform.localScale = Vector3.one * flyScale;
            sr.color = Color.white;
            sr.sprite = fly != null && fly.Length > 0 ? fly[0] : null;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            animTime += dt;
            if (popping)
            {
                int i = Mathf.FloorToInt(animTime * PopFps);
                if (pop == null || i >= pop.Length) { gameObject.SetActive(false); return; }
                sr.sprite = pop[i];
                return;
            }

            if (fly != null && fly.Length > 0) sr.sprite = fly[Mathf.FloorToInt(animTime * FlyFps) % fly.Length];
            life += dt;
            Vector2 p = (Vector2)transform.position + velocity * dt;

            // Paredes de la arena: rebota una vez (fase 2) o revienta.
            if ((p.x - radius < minX && velocity.x < 0f) || (p.x + radius > maxX && velocity.x > 0f))
            {
                if (bouncesLeft > 0)
                {
                    bouncesLeft--;
                    velocity.x = -velocity.x;
                    p.x = Mathf.Clamp(p.x, minX + radius, maxX - radius);
                    BossSfx.At(RinovirusCornete.Bank, "Esfera_Rebota", p, 0.6f, Mathf.Lerp(0.85f, 1.4f, velocity.magnitude / 9f));
                }
                else
                {
                    transform.position = p;
                    Pop("Esfera_Choca", 0.5f);
                    return;
                }
            }
            transform.position = p;

            if (p.y - radius < floorY || p.y > ceilingY || Physics2D.OverlapCircle(p, radius * 0.6f, groundMask) != null)
            {
                Pop("Esfera_Choca", 0.5f);
                return;
            }
            if (life >= maxLife)
            {
                Pop("Esfera_Truena", 0.35f);
                return;
            }

            PlayerController player = PlayerController.Current;
            if (player == null || !player.TryGetComponent(out Hurtbox box) || !box.IsAlive || !box.OverlapsCircle(p, radius)) return;
            DamageInfo info = DamageInfo.Create(damage, DamageKind.Projectile, Team.Enemy, p);
            info.knockback = 3f;
            box.Damageable.ApplyDamage(info);   // un solo daño: la burbuja revienta enseguida
            Pop("Esfera_Golpea", 0.75f);
        }

        /// <summary>Revienta con su animación (sin daño). Sin 'sound' no suena (cuando revientan muchas a la vez).</summary>
        public void Pop(string sound = null, float volume = 1f)
        {
            if (!gameObject.activeSelf || popping) return;
            popping = true;
            animTime = 0f;
            transform.localScale = Vector3.one * popScale;
            if (pop == null || pop.Length == 0) { gameObject.SetActive(false); return; }
            sr.sprite = pop[0];
            if (sound != null) BossSfx.At(RinovirusCornete.Bank, sound, transform.position, volume, Random.Range(0.9f, 1.15f));
        }

        /// <summary>Desaparece sin animación (al reiniciar el encuentro).</summary>
        public void Despawn() => gameObject.SetActive(false);
    }
}
