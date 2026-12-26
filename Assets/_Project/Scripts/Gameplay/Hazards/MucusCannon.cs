using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Hazards
{
    /// <summary>
    /// CAÑÓN DE MOCO: una glándula de la mucosa de la nariz que lanza bolas de moco en arco.
    /// Biología: la mucosa produce moco todo el tiempo para atrapar polvo, polen y microbios.
    /// - Si una bola te pega, se te embarra: un poco de daño y te frena.
    /// - Si cae al piso (o a una plataforma), se queda pegada un rato y SIRVE DE PLATAFORMA (pegajosa: te frena un poco).
    /// - Apunta hacia donde estás si te tiene a tiro; si no, lanza hacia el frente.
    /// Usa un sprite redondo en vuelo y otro para el moco pegado. 'ballArt' es el dibujo de respaldo.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class MucusCannon : MonoBehaviour
    {
        [SerializeField] private float interval = 2.6f;
        [SerializeField] private float offset;
        [SerializeField] private float range = 13f;
        [SerializeField] private float flightTime = 1.1f;
        [SerializeField] private float gravity = 18f;
        [SerializeField] private int direction = -1;          // hacia dónde lanza si no te ve
        [SerializeField] private float damage = 5f;
        [SerializeField] private float stickTime = 3.5f;
        [SerializeField] private Sprite glandArt;
        [SerializeField] private Sprite ballArt;
        [SerializeField] private Color mucus = new Color(0.78f, 0.88f, 0.32f, 1f);
        [SerializeField] private Color outline = new Color(0.22f, 0.26f, 0.06f, 1f);
        [SerializeField] private Color gland = new Color(0.82f, 0.42f, 0.62f, 1f);

        private class Ball
        {
            public Transform root, flightArt, stuckArt;
            public SpriteRenderer flightSr, stuckSr;     // solo con el arte de las barreras (V2)
            public BoxCollider2D floor;
            public Vector2 velocity;
            public float life, animTime;
            public bool flying, stuck;
        }

        private readonly List<Ball> balls = new List<Ball>();
        private static readonly List<MucusCannon> all = new List<MucusCannon>();

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        /// <summary>El estornudo (o la tos) revienta las bolas de moco que estén entre minX y maxX. Devuelve cuántas.</summary>
        public static int BlowAway(float minX, float maxX)
        {
            int n = 0;
            foreach (MucusCannon c in all)
                foreach (Ball b in c.balls)
                {
                    if (!(b.flying || b.stuck)) continue;
                    float x = b.root.position.x;
                    if (x < minX || x > maxX) continue;
                    Effects.ParticleFX.Play(Effects.ParticleFX.Kind.Burst, b.root.position, new Color(0.78f, 0.86f, 0.34f), 10);
                    c.Pop(b);
                    n++;
                }
            return n;
        }
        private float timer;
        private bool manual;
        private Transform glandVisual;
        private Sprite flightSprite, stuckSprite;
        private int groundMask;

        public void Configure(float period, float startOffset, int facing, Sprite glandSprite, Sprite ballSprite)
        {
            interval = period;
            offset = startOffset;
            direction = facing;
            glandArt = glandSprite;
            ballArt = ballSprite;
        }

        public void SetManualFire() => manual = true;

        /// <summary>Las escupe un jefe: el disparo lo hace sonar él y las bolas caen con "Moco_Cae" de su carpeta (BossSfx).</summary>
        public void SetBossSounds(string bank) => soundBank = bank;
        private string soundBank;

        // --- Arte y parámetros de la barrera de mucosidad (opcional; los cañones normales no lo usan) ---
        private Sprite[] v2Flight, v2Impact, v2Puddle;
        private Transform ignoreRoot;
        private float hitRadius = 0.85f, hitSlowMultiplier = 0.5f, hitSlowSeconds = 1.6f, stickHalfWidth = 0.8f;
        private ContactFilter2D groundFilter;
        private readonly List<RaycastHit2D> hitBuffer = new List<RaycastHit2D>();
        private bool UsesBarrierArt => v2Flight != null;

        /// <summary>Daño, vuelo y ralentización de las bolas. 'owner' = la barrera: sus colliders no detienen la bola.</summary>
        public void ConfigureSpit(float damagePerHit, float flightSeconds, float puddleSeconds, float slowMultiplier,
            float slowSeconds, Transform owner)
        {
            damage = damagePerHit;
            flightTime = Mathf.Max(0.3f, flightSeconds);
            stickTime = Mathf.Max(0.5f, puddleSeconds);
            hitSlowMultiplier = slowMultiplier;
            hitSlowSeconds = slowSeconds;
            ignoreRoot = owner;
        }

        /// <summary>Usa los dibujos nuevos (vuelo, impacto, charco). Si falta alguno se queda con el arte de siempre.</summary>
        public bool UseBarrierArt(Sprite[] flight, Sprite[] impact, Sprite[] puddle)
        {
            if (flight == null || impact == null || puddle == null) return false;
            v2Flight = flight;
            v2Impact = impact;
            v2Puddle = puddle;
            hitRadius = 0.95f;
            stickHalfWidth = 0.95f;
            return true;
        }

        /// <summary>Quita todas las bolas (la barrera murió).</summary>
        public void PopAll()
        {
            foreach (Ball b in balls) Pop(b);
        }

        private void Start()
        {
            groundMask = 1 << PhysicsLayers.Ground;
            groundFilter = new ContactFilter2D { useLayerMask = true, layerMask = groundMask, useTriggers = Physics2D.queriesHitTriggers };
            timer = interval + offset;
            flightSprite = Resources.Load<Sprite>("MocoRespiratorio/BolaMoco_Vuelo");
            stuckSprite = Resources.Load<Sprite>("MocoRespiratorio/BolaMoco_Impacto");
            if (!manual) BuildGland();
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (!manual)
            {
                timer -= dt;
                if (timer <= 0f)
                {
                    timer = interval;
                    Fire();
                }
            }
            PlayerController player = PlayerController.Current;
            foreach (Ball b in balls) StepBall(b, player, dt);
        }

        /// <summary>El mucolítico (o el antihistamínico) disuelve las bolas: en el aire o pegadas.</summary>
        private void DissolveWithMedicine()
        {
            List<Projectile> shots = Projectile.Flying;
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                Projectile p = shots[i];
                if (p == null || p.SourceTeam != Team.Player || p.Medication == null) continue;
                string med = p.Medication.name;
                if (!med.Contains("Mucolitico") && !med.Contains("Antihistaminico")) continue;
                foreach (Ball b in balls)
                {
                    if (!b.flying && !b.stuck) continue;
                    Vector2 c = (Vector2)b.root.position + Vector2.up * 0.2f;
                    if (Vector2.Distance(c, p.Position) > (b.stuck ? 1.05f : 0.7f)) continue;
                    Sfx.EffectAt("Impacto_Mucolitico", c, 0.6f);
                    Pop(b);
                    p.Consume();
                    break;
                }
            }
        }

        private void Update()
        {
            DissolveWithMedicine();   // antes que el disparo choque con la bola (que es "piso") y desaparezca
            // La glándula se infla antes de disparar (aviso).
            if (glandVisual == null) return;
            float k = timer < 0.5f ? 1f - timer / 0.5f : 0f;
            glandVisual.localScale = new Vector3(1f + k * 0.15f, 1f + k * 0.3f, 1f);
        }

        private void Fire()
        {
            Vector2 from = (Vector2)transform.position + Vector2.up * 0.9f;
            PlayerController player = PlayerController.Current;
            Vector2 target;
            if (player != null && player.Health.IsAlive && Mathf.Abs(player.Position.x - from.x) <= range)
                target = player.Position + Vector2.up * 0.6f + new Vector2(player.Motor.Velocity.x * 0.4f, 0f);
            else target = from + new Vector2(direction * 6f, -0.9f);

            LaunchAt(from, target);
        }

        public void LaunchAt(Vector2 from, Vector2 target)
        {
            float t = flightTime;
            Vector2 v = new Vector2((target.x - from.x) / t, (target.y - from.y + 0.5f * gravity * t * t) / t);

            Ball b = balls.Find(x => !x.flying && !x.stuck) ?? Create();
            b.root.position = from;
            b.velocity = v;
            b.flying = true;
            b.stuck = false;
            b.life = 0f;
            b.floor.enabled = false;
            b.flightArt.localRotation = Quaternion.identity;
            b.animTime = 0f;
            if (b.flightSr != null) { b.flightSr.flipX = false; b.flightSr.sprite = v2Flight[0]; }
            b.flightArt.gameObject.SetActive(true);
            b.stuckArt.gameObject.SetActive(false);
            b.root.gameObject.SetActive(true);
            if (soundBank == null) Sfx.EffectAt("Moco_Dispara", from, 0.7f);
        }

        private void StepBall(Ball b, PlayerController player, float dt)
        {
            if (b.flying)
            {
                Vector2 p = b.root.position;
                b.velocity.y -= gravity * dt;
                Vector2 next = p + b.velocity * dt;
                if (b.flightSr != null)
                {
                    // Con el dibujo nuevo la bola apunta hacia donde vuela (la cola queda atrás) y se anima.
                    b.animTime += dt;
                    b.flightSr.sprite = v2Flight[Mathf.FloorToInt(b.animTime * 12f) % v2Flight.Length];
                    bool leftward = b.velocity.x < 0f;
                    float angle = Mathf.Atan2(b.velocity.y, Mathf.Abs(b.velocity.x)) * Mathf.Rad2Deg;
                    b.flightSr.flipX = leftward;
                    b.flightArt.localRotation = Quaternion.Euler(0f, 0f, leftward ? -angle : angle);
                }
                else
                {
                    b.flightArt.Rotate(0f, 0f, -b.velocity.x * 40f * dt);
                }

                // ¿Le pegó al jugador?
                if (player != null && player.Health.IsAlive && Vector2.Distance(next, player.Position + Vector2.up * 0.9f) < hitRadius)
                {
                    DamageInfo info = DamageInfo.Create(damage, DamageKind.Contact, Team.Enemy, next);
                    info.knockback = 3f;
                    player.Health.ApplyDamage(info);
                    player.ApplySlow(hitSlowMultiplier, hitSlowSeconds);
                    Effects.ParticleFX.Play(Effects.ParticleFX.Kind.Burst, next, mucus, 8);
                    Pop(b);
                    return;
                }

                // ¿Cayó en algo sólido? Se queda pegada.
                RaycastHit2D hit = LinecastGround(p, next, b);
                if (hit.collider != null && b.velocity.y < 0f && hit.collider != b.floor)
                {
                    b.flying = false;
                    b.stuck = true;
                    b.life = stickTime;
                    b.root.position = hit.point + Vector2.up * 0.02f;
                    b.floor.enabled = true;
                    b.flightArt.gameObject.SetActive(false);
                    b.animTime = 0f;
                    if (b.stuckSr != null)
                    {
                        b.stuckSr.sprite = v2Impact[0];
                        b.stuckArt.localScale = Vector3.one;     // el dibujo nuevo no se aplasta: escala uniforme
                    }
                    else
                    {
                        b.stuckArt.localScale = new Vector3(1.12f, 0.7f, 1f);
                    }
                    b.stuckArt.gameObject.SetActive(true);
                    Effects.ParticleFX.Play(Effects.ParticleFX.Kind.Burst, hit.point, mucus, 8);
                    if (soundBank == null) Sfx.EffectAt("Moco_Splat", hit.point, 0.6f);
                    else BossSfx.At(soundBank, "Moco_Cae", hit.point, 0.6f);
                    return;
                }
                b.root.position = next;
                b.life += dt;
                if (b.life > 6f) Pop(b);
                return;
            }

            if (!b.stuck) return;
            b.life -= dt;
            // Pegajosa: si estás encima te frena un poco.
            if (player != null && player.Motor != null)
            {
                Vector2 feet = player.Position;
                Vector2 top = (Vector2)b.root.position + Vector2.up * 0.35f;
                if (Mathf.Abs(feet.x - top.x) < stickHalfWidth && Mathf.Abs(feet.y - top.y) < 0.2f) player.ApplySlow(0.75f, 0.2f);
            }
            float s = b.life < 0.6f ? Mathf.Max(0.05f, b.life / 0.6f) : 1f;
            float settle = Mathf.Clamp01((stickTime - b.life) / 0.16f);
            if (b.stuckSr != null)
            {
                // Impacto (12 fps) y luego charco en bucle (4 fps); al final se encoge de forma uniforme.
                b.animTime += dt;
                float impactTime = v2Impact.Length / 12f;
                b.stuckSr.sprite = b.animTime < impactTime
                    ? v2Impact[Mathf.Min(v2Impact.Length - 1, Mathf.FloorToInt(b.animTime * 12f))]
                    : v2Puddle[Mathf.FloorToInt((b.animTime - impactTime) * 4f) % v2Puddle.Length];
                b.stuckArt.localScale = Vector3.one * s;
            }
            else
            {
                b.stuckArt.localScale = new Vector3(Mathf.Lerp(1.12f, 1f, settle) * s, Mathf.Lerp(0.7f, 1f, settle) * s, 1f);
            }
            if (b.life <= 0f) Pop(b);
        }

        private void Pop(Ball b)
        {
            b.flying = b.stuck = false;
            b.floor.enabled = false;
            b.root.gameObject.SetActive(false);
        }

        private Ball Create()
        {
            var root = new GameObject("BolaMoco");
            root.transform.SetParent(transform, true);
            root.layer = PhysicsLayers.Ground;
            var box = root.AddComponent<BoxCollider2D>();
            box.size = new Vector2(UsesBarrierArt ? stickHalfWidth * 2f : 1.3f, 0.25f);
            box.offset = new Vector2(0f, 0.22f);
            box.usedByEffector = true;
            var eff = root.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
            box.enabled = false;

            SpriteRenderer flightSr = null, stuckSr = null;
            Transform flightArt, stuckArt;
            if (UsesBarrierArt)
            {
                flightArt = BuildClipArt(root.transform, "Moco en vuelo", v2Flight[0], out flightSr);
                stuckArt = BuildClipArt(root.transform, "Moco pegado", v2Impact[0], out stuckSr);
            }
            else
            {
                flightArt = BuildBallArt(root.transform, "Moco en vuelo", flightSprite, 0.8f, 0.78f, 0.2f);
                stuckArt = BuildBallArt(root.transform, "Moco pegado", stuckSprite != null ? stuckSprite : ballArt,
                    1.3f, 0.38f, 0.2f);
            }
            var b = new Ball { root = root.transform, flightArt = flightArt, stuckArt = stuckArt, floor = box,
                flightSr = flightSr, stuckSr = stuckSr };
            balls.Add(b);
            return b;
        }

        /// <summary>Dibujo animado de la barrera: tamaño original del sprite (la escala la pone la animación, siempre uniforme).</summary>
        private static Transform BuildClipArt(Transform parent, string label, Sprite first, out SpriteRenderer renderer)
        {
            var art = new GameObject(label).transform;
            art.SetParent(parent, false);
            renderer = art.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = first;
            renderer.sortingOrder = 25;
            return art;
        }

        /// <summary>Linecast contra el piso que ignora los colliders de la barrera que escupe (la bola nace pegada a ella).</summary>
        private RaycastHit2D LinecastGround(Vector2 from, Vector2 to, Ball ball)
        {
            if (ignoreRoot == null) return Physics2D.Linecast(from, to, groundMask);
            hitBuffer.Clear();
            Physics2D.Linecast(from, to, groundFilter, hitBuffer);
            foreach (RaycastHit2D h in hitBuffer)
                if (h.collider != null && !h.collider.transform.IsChildOf(ignoreRoot)) return h;
            return default;
        }

        private Transform BuildBallArt(Transform parent, string label, Sprite sprite, float width, float height, float y)
        {
            var art = new GameObject(label).transform;
            art.SetParent(parent, false);
            art.localPosition = new Vector3(0f, y, 0f);
            if (sprite != null)
            {
                CodeSprites.Art(art, sprite, width, 25, Vector2.zero);
            }
            else
            {
                Sprite circle = CodeSprites.Circle;
                CodeSprites.Add(art, circle, outline, 24, Vector2.zero, new Vector2(width, height));
                CodeSprites.Add(art, circle, mucus, 25, Vector2.zero, new Vector2(width * 0.85f, height * 0.85f));
                CodeSprites.Add(art, circle, new Color(1f, 1f, 0.85f, 0.85f), 26,
                    new Vector2(-width * 0.18f, height * 0.18f), new Vector2(width * 0.25f, height * 0.15f));
            }
            return art;
        }

        private void BuildGland()
        {
            glandVisual = new GameObject("Glandula").transform;
            glandVisual.SetParent(transform, false);
            if (glandArt != null) { CodeSprites.Art(glandVisual, glandArt, 2.2f, -4, Vector2.zero); return; }   // pivote abajo
            Sprite c = CodeSprites.Circle;
            CodeSprites.Add(glandVisual, c, outline, -6, new Vector2(0f, 0.35f), new Vector2(1.9f, 1.3f));
            CodeSprites.Add(glandVisual, c, gland, -5, new Vector2(0f, 0.35f), new Vector2(1.76f, 1.16f));
            CodeSprites.Add(glandVisual, c, outline, -4, new Vector2(0f, 0.75f), new Vector2(0.6f, 0.36f));
            CodeSprites.Add(glandVisual, c, mucus, -3, new Vector2(0f, 0.74f), new Vector2(0.48f, 0.26f));
            CodeSprites.Add(glandVisual, c, new Color(1f, 0.85f, 0.92f, 0.7f), -3, new Vector2(-0.45f, 0.6f), new Vector2(0.4f, 0.18f));
        }
    }
}
