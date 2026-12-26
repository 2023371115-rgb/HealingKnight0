using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Hazards;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// Disparos de la lombriz (Ascaris), hechos por código (no necesitan prefab):
    ///  - ÁCIDO: escupitajo verde en arco que, al caer, deja un charco que quema unos segundos.
    ///  - TALADRO: púa de la cola que sale girando en línea recta.
    /// Si existen Resources/LombrizFinal/Acido y Resources/LombrizFinal/Taladro, usa esos dibujos.
    /// </summary>
    public class WormShot : MonoBehaviour
    {
        private static readonly Color AcidColor = new Color(0.55f, 0.95f, 0.25f, 1f);

        private Vector2 velocity;
        private float gravity, damage, radius, life, floorY, spin;
        private bool acid, done;
        private Transform art;

        public static void Acid(Vector2 from, Vector2 velocity, float damage, float floorY)
        {
            WormShot s = Make("Ácido de la lombriz", from, velocity, damage, 0.32f);
            s.acid = true;
            s.gravity = 16f;
            s.floorY = floorY;
            Sprite[] flying = WormArt.Frames("Acido_Vuelo");
            Sprite drawing = CodeSprites.ResourceArt("LombrizFinal/Acido");
            if (flying != null) WormArt.Animate(CodeSprites.AddArt(s.art, flying[0], 0.85f, 40, Vector2.zero, "Ácido"), "Acido_Vuelo", 12f);
            else if (drawing != null) CodeSprites.AddArt(s.art, drawing, 0.75f, 40, Vector2.zero, "Ácido");
            else
            {
                CodeSprites.Add(s.art, CodeSprites.Circle, new Color(0.18f, 0.35f, 0.08f, 1f), 39, Vector2.zero, new Vector2(0.62f, 0.62f), "Contorno");
                CodeSprites.Add(s.art, CodeSprites.Circle, AcidColor, 40, Vector2.zero, new Vector2(0.5f, 0.5f), "Gota");
                CodeSprites.Add(s.art, CodeSprites.Circle, new Color(1f, 1f, 0.8f, 0.9f), 41, new Vector2(-0.1f, 0.1f), new Vector2(0.14f, 0.14f), "Brillo");
            }
        }

        /// <summary>Taladro de la cola: va recto (con un poquito de caída si se lanza hacia arriba).</summary>
        public static void Drill(Vector2 from, Vector2 velocity, float damage)
        {
            WormShot s = Make("Taladro de la cola", from, velocity, damage, 0.28f);
            s.gravity = 3f;
            s.spin = 900f;
            Sprite[] spinning = WormArt.Frames("Taladro");
            Sprite drawing = CodeSprites.ResourceArt("LombrizFinal/Taladro");
            if (spinning != null)
            {
                // Taladro animado: gira con sus propios cuadros (sin aplastarlo por código).
                WormArt.Animate(CodeSprites.AddArt(s.art, spinning[0], 0.95f, 40, Vector2.zero, "Taladro"), "Taladro", 18f);
                s.spin = 0f;
            }
            else if (drawing != null) CodeSprites.AddArt(s.art, drawing, 0.95f, 40, Vector2.zero, "Taladro");
            else
            {
                CodeSprites.Add(s.art, CodeSprites.Capsule, new Color(0.35f, 0.15f, 0.12f, 1f), 39, Vector2.zero, new Vector2(1.0f, 0.42f), "Contorno");
                CodeSprites.Add(s.art, CodeSprites.Capsule, new Color(0.95f, 0.62f, 0.52f, 1f), 40, Vector2.zero, new Vector2(0.88f, 0.32f), "Púa");
                for (int i = 0; i < 3; i++)
                    CodeSprites.Add(s.art, CodeSprites.Square, new Color(0.6f, 0.28f, 0.22f, 1f), 41,
                        new Vector2(-0.24f + i * 0.2f, 0f), new Vector2(0.05f, 0.3f), "Rosca");
            }
        }

        /// <summary>
        /// La COLA asoma del piso en 'x' (con aviso: un montículo que tiembla) y dispara 'count' taladros en abanico
        /// hacia donde estés en ese momento.
        /// </summary>
        public static void TailVolley(float x, float floorY, int count, float damage, float warn = 0.6f)
        {
            var go = new GameObject("Cola con taladros");
            go.transform.position = new Vector3(x, floorY, 0f);
            Volley v = go.AddComponent<Volley>();
            v.count = count; v.damage = damage; v.warn = warn;
        }

        private class Volley : MonoBehaviour
        {
            public int count;
            public float damage, warn;
            private float age;
            private bool fired;
            private SpriteRenderer mound, tail;
            private Sprite[] tailFrames;

            private void Start()
            {
                // La grieta se abre en el piso durante el aviso (si hay cuadros).
                bool cracked = WormArt.Crack(transform.position, 1.9f, warn, warn + 0.9f);
                Sprite moundArt = WormArt.One("Monticulo_Agrietado");
                tailFrames = WormArt.Frames("Cola");
                if (moundArt != null)
                {
                    mound = CodeSprites.AddArt(transform, moundArt, 1.6f, 20, Vector2.zero, "Montículo");
                    mound.transform.localPosition = new Vector3(0f, mound.bounds.size.y * 0.35f, 0f);
                }
                else mound = CodeSprites.Add(transform, CodeSprites.Circle, new Color(0.62f, 0.32f, 0.28f, 1f), 20, new Vector2(0f, 0.05f), new Vector2(1.4f, 0.45f), "Montículo");
                if (tailFrames != null)
                {
                    // La cola del dibujo apunta a la IZQUIERDA: girada -90° apunta hacia arriba, saliendo del piso.
                    tail = CodeSprites.AddArt(transform, tailFrames[0], 2.3f, 19, Vector2.zero, "Cola");
                    tail.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                }
                else tail = CodeSprites.Add(transform, CodeSprites.Capsule, new Color(0.95f, 0.6f, 0.6f, 1f), 19, Vector2.zero, new Vector2(0.5f, 1.4f), "Cola");
                tail.enabled = false;
                if (cracked) mound.enabled = false;   // con la grieta animada ya no hace falta el montículo
                Audio.BossSfx.At(LombrizBoss.Bank, "Cola_Asoma", transform.position, 0.8f);
            }

            private void Update()
            {
                age += Time.deltaTime;
                if (!fired)
                {
                    Vector3 m = mound.transform.localPosition;
                    mound.transform.localPosition = new Vector3(Mathf.Sin(Time.time * 45f) * 0.07f, m.y, 0f);
                    // La cola asoma un poquito antes de disparar.
                    if (age >= warn * 0.5f && tailFrames != null) { tail.enabled = true; tail.sprite = tailFrames[0]; }
                    float pre = Mathf.Clamp01((age - warn * 0.5f) / (warn * 0.5f));
                    tail.transform.localPosition = new Vector3(0f, -0.6f + pre * 0.8f, 0f);
                    if (age < warn) return;
                    fired = true;
                    tail.enabled = true;
                    Fire();
                }
                // La cola se abre (taladro), dispara y se vuelve a meter.
                float k = Mathf.Clamp01((age - warn) / 0.7f);
                float up = Mathf.Sin(Mathf.Lerp(0.5f, 1f, k) * Mathf.PI);
                tail.transform.localPosition = new Vector3(0f, -0.6f + 0.8f + up * 0.4f - k * 0.6f, 0f);
                if (tailFrames != null) tail.sprite = WormArt.At(tailFrames, 0.67f + k * 0.33f);   // cuadros de "abre la punta" y "dispara"
                if (k >= 1f) Destroy(gameObject);
            }

            private void Fire()
            {
                Audio.BossSfx.At(LombrizBoss.Bank, "Taladro", transform.position, 0.9f);
                PlayerController player = PlayerController.Current;
                Vector2 from = (Vector2)transform.position + Vector2.up * 0.9f;
                Vector2 aim = player != null ? (player.Position + Vector2.up * 0.6f - from) : Vector2.up;
                if (aim.y < 0.4f) aim.y = 0.4f;   // siempre sale hacia arriba
                float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
                for (int i = 0; i < count; i++)
                {
                    float angle = (baseAngle + (i - (count - 1) * 0.5f) * 14f) * Mathf.Deg2Rad;
                    Drill(from, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 11f, damage);
                }
            }
        }

        /// <summary>Escupe 'count' gotas de ácido en arco hacia el jugador (repartidas alrededor de él).</summary>
        public static void SpitAt(Vector2 mouth, int count, float damage, float floorY, float spread = 1.3f)
        {
            PlayerController player = PlayerController.Current;
            if (player == null) return;
            Audio.BossSfx.At(LombrizBoss.Bank, "Escupe", mouth, 0.9f);
            const float flight = 0.85f, g = 16f;
            for (int i = 0; i < count; i++)
            {
                Vector2 target = player.Position + Vector2.right * ((i - (count - 1) * 0.5f) * spread);
                float vx = (target.x - mouth.x) / flight;
                float vy = (target.y - mouth.y + 0.5f * g * flight * flight) / flight;
                Acid(mouth, new Vector2(vx, vy), damage, floorY);
            }
        }

        private static WormShot Make(string name, Vector2 from, Vector2 velocity, float damage, float radius)
        {
            var go = new GameObject(name);
            go.transform.position = from;
            WormShot s = go.AddComponent<WormShot>();
            s.velocity = velocity;
            s.damage = damage;
            s.radius = radius;
            s.life = 5f;
            s.art = new GameObject("Dibujo").transform;
            s.art.SetParent(go.transform, false);
            return s;
        }

        private void Update()
        {
            if (done) return;
            float dt = Time.deltaTime;
            life -= dt;
            velocity += Vector2.down * gravity * dt;
            Vector2 p = (Vector2)transform.position + velocity * dt;
            transform.position = p;
            if (velocity.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
            // El taladro gira sobre su eje (se ve como las roscas que se mueven).
            if (spin != 0f && art != null) art.localScale = new Vector3(1f, Mathf.Cos(Time.time * spin * Mathf.Deg2Rad) * 0.25f + 0.85f, 1f);

            PlayerController player = PlayerController.Current;
            Hurtbox box = player != null ? player.GetComponent<Hurtbox>() : null;
            if (box != null && box.IsAlive && box.OverlapsCircle(p, radius))
            {
                DamageInfo info = DamageInfo.Create(damage, DamageKind.Contact, Team.Enemy, p);
                info.knockback = 5f;
                if (box.Damageable.ApplyDamage(info).outcome == HitOutcome.Damaged)
                    Audio.BossSfx.At(LombrizBoss.Bank, acid ? "Quema" : "Taladro_Golpea", p, 0.8f);
                Finish(p, landed: false);
                return;
            }

            if (acid && p.y <= floorY + 0.05f && velocity.y < 0f) { Finish(new Vector2(p.x, floorY), landed: true); return; }
            Rect b = WalkableArea.LevelBounds;
            if (life <= 0f || p.y < b.yMin - 3f || p.x < b.xMin - 3f || p.x > b.xMax + 3f) Finish(p, landed: false);
        }

        private void Finish(Vector2 at, bool landed)
        {
            done = true;
            // El ácido deja un charco que quema mientras estés encima.
            if (acid && landed)
            {
                FirePatch.Spawn(at, 1.5f, 2.6f, damage * 0.35f, AcidColor).SoundBank = LombrizBoss.Bank;
                Audio.BossSfx.At(LombrizBoss.Bank, "Acido_Cae", at, 0.6f);
                // Salpica al caer y queda el charco burbujeando (animados si hay cuadros; si no, el dibujo fijo).
                WormArt.Play("Acido_Impacto", at, 1.6f, 0.35f, 45);
                if (!WormArt.Play("Charco", at + Vector2.down * 0.05f, 1.7f, 2.6f, 44, loop: true, life: 2.6f, fps: 8f))
                    WormArt.Pop("Charco", at + Vector2.down * 0.05f, 1.7f, 2.6f, 44);
            }
            Effects.ParticleFX.Hit(at, acid ? AcidColor : new Color(0.95f, 0.62f, 0.52f));
            Destroy(gameObject);
        }
    }
}
