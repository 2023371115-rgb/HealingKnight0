using System.Collections;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// PLACA ENTRE DIENTES (Boca): un tapón de placa bacteriana pegado entre dos dientes que cierra el paso.
    /// Las cabezas de la primera placa salen por turnos y se arrancan con el hilo dental.
    /// </summary>
    public class PlaqueWall : MonoBehaviour
    {
        [SerializeField] private float height = 6f;
        [SerializeField] private float width = 1.4f;
        [SerializeField] private Sprite art;
        [SerializeField, TextArea] private string message = "Placa pegada entre los dientes: las balas no la quitan. ¡Engánchale el HILO DENTAL y jala!";

        [SerializeField] private Sprite encounterArt;
        [SerializeField] private Sprite[] emergeFrames;
        [SerializeField] private Sprite[] attackFrames;
        [SerializeField] private Sprite[] pullFrames;
        [SerializeField] private Sprite tartarChunk;
        [SerializeField] private Projectile projectilePrefab;

        private const float PullDuration = 0.8f;
        private const float ExposureDuration = 2f;
        private const float FrameDuration = 0.08f;
        private const float ApproachDistance = 7f;
        // Centros de las cavidades dentro del rectángulo importado de la placa.
        private static readonly Vector2[] HoleCenters =
        {
            new Vector2(0.304f, 0.728f),
            new Vector2(0.653f, 0.472f),
            new Vector2(0.288f, 0.191f)
        };

        private sealed class Head
        {
            public SpriteRenderer Visual;
            public FlossHook Hook;
            public bool Ripped;
        }

        private bool said;
        private BoxCollider2D barrier;

        public void Configure(float h, Sprite drawing) { height = h; art = drawing; }

        public void ConfigureEncounter(Sprite wall, Sprite[] emerge, Sprite[] attack, Sprite[] pull, Sprite chunk, Projectile projectile)
        {
            encounterArt = wall;
            emergeFrames = emerge;
            attackFrames = attack;
            pullFrames = pull;
            tartarChunk = chunk;
            projectilePrefab = projectile;
        }

        private void Start()
        {
            gameObject.layer = PhysicsLayers.Ground;
            barrier = gameObject.AddComponent<BoxCollider2D>();
            barrier.size = new Vector2(width, height);
            barrier.offset = new Vector2(0f, height * 0.5f);

            if (encounterArt != null)
            {
                StartCoroutine(Fight());
                return;
            }

            if (art != null)
            {
                // Que el dibujo ocupe toda la altura del tapón (un poco más angosto para que no tape de más).
                float k = art.bounds.size.y > 0.01f ? height / art.bounds.size.y : 1f;
                CodeSprites.Add(transform, art, Color.white, 4, new Vector2(0f, height * 0.5f), new Vector2(k * 0.7f, k));
            }
            else
            {
                Color line = new Color(0.35f, 0.28f, 0.08f), fill = new Color(0.92f, 0.86f, 0.5f);
                Sprite c = CodeSprites.Circle;
                for (float y = 0.5f; y < height; y += 0.9f)
                {
                    float x = Mathf.Sin(y * 2.3f) * 0.15f;
                    CodeSprites.Add(transform, c, line, 3, new Vector2(x, y), new Vector2(width + 0.35f, 1.15f));
                    CodeSprites.Add(transform, c, fill, 4, new Vector2(x, y), new Vector2(width + 0.2f, 1f));
                }
                // Caritas de S. mutans atrapadas en la placa.
                for (int i = 0; i < 3; i++)
                {
                    float y = 1.2f + i * height * 0.28f;
                    CodeSprites.Add(transform, c, new Color(0.95f, 0.8f, 0.35f), 5, new Vector2(0f, y), new Vector2(0.55f, 0.55f));
                    CodeSprites.Add(transform, c, line, 6, new Vector2(-0.1f, y + 0.05f), new Vector2(0.08f, 0.1f));
                    CodeSprites.Add(transform, c, line, 6, new Vector2(0.1f, y + 0.05f), new Vector2(0.08f, 0.1f));
                }
            }

            var hookGo = new GameObject("GanchoPlaca");
            hookGo.transform.SetParent(transform, false);
            hookGo.transform.localPosition = new Vector3(0f, Mathf.Min(height - 0.6f, 4.2f), 0f);
            var hook = hookGo.AddComponent<FlossHook>();
            hook.Configure(0.8f, true, 3.5f);
            hook.Ripped += _ =>
            {
                Sfx.EffectAt("Placa_Rompe", transform.position, 0.8f);
                GameplayEvents.RaiseMessage("¡Placa arrancada! Así limpia el hilo dental.");
                Destroy(gameObject);
            };
        }

        private void Update()
        {
            if (encounterArt != null || said) return;
            var p = PlayerController.Current;
            if (p != null && Mathf.Abs(p.Position.x - transform.position.x) < ApproachDistance)
            {
                said = true;
                GameplayEvents.RaiseMessage(message);
            }
        }

        private IEnumerator Fight()
        {
            float visualWidth = art != null ? height * art.bounds.size.x / art.bounds.size.y * 0.7f : width;
            Vector2 artSize = encounterArt.bounds.size;
            CodeSprites.Add(transform, encounterArt, Color.white, 4, Vector2.up * (height * 0.5f),
                new Vector2(visualWidth / artSize.x, height / artSize.y), "Placa con cavidades");

            var heads = new Head[HoleCenters.Length];
            for (int i = 0; i < heads.Length; i++)
            {
                Vector2 hole = HoleCenters[i];
                Vector2 center = new Vector2((hole.x - 0.5f) * visualWidth, hole.y * height);
                var anchor = new GameObject($"Cabeza {i + 1}");
                anchor.transform.SetParent(transform, false);
                anchor.transform.localPosition = center;
                anchor.SetActive(false);
                var hook = anchor.AddComponent<FlossHook>();
                hook.Configure(PullDuration, true, 3.5f, fixedAnchor: true);

                float headWidth = visualWidth * 0.33f;
                float scale = headWidth / (250f / emergeFrames[0].pixelsPerUnit);
                var visual = CodeSprites.Add(transform, null, Color.white, 6,
                    center - Vector2.up * (headWidth * 0.4f), Vector2.one * scale, $"Animación {i + 1}");
                var head = new Head { Visual = visual, Hook = hook };
                hook.Ripped += _ => head.Ripped = true;
                heads[i] = head;
            }

            var approach = new WaitUntil(PlayerIsNear);
            var frame = new WaitForSeconds(FrameDuration);
            var turnGap = new WaitForSeconds(0.3f);
            yield return approach;
            GameplayEvents.RaiseMessage("Esquiva el sarro. Cuando veas el aro azul, engancha la cabeza con hilo dental ({herramienta}) y mantente colgado.");

            int remaining = heads.Length;
            while (remaining > 0)
            {
                foreach (Head head in heads)
                {
                    if (head.Ripped) continue;
                    yield return approach;
                    yield return Turn(head, frame);
                    if (head.Ripped && --remaining == 0) break;
                    yield return turnGap;
                }
            }

            barrier.enabled = false;
            GameplayEvents.RaiseMessage("¡Placa arrancada! Así limpia el hilo dental.");
            Destroy(gameObject);
        }

        private bool PlayerIsNear()
        {
            var player = PlayerController.Current;
            return player != null && player.Health.IsAlive
                && Mathf.Abs(player.Position.x - transform.position.x) < ApproachDistance;
        }

        private IEnumerator Turn(Head head, WaitForSeconds frame)
        {
            for (int i = 0; i < 8; i++)
            {
                FacePlayer(head);
                head.Visual.sprite = emergeFrames[i];
                yield return frame;
            }

            for (int i = 0; i < attackFrames.Length; i++)
            {
                if (i <= 6) FacePlayer(head);
                head.Visual.sprite = attackFrames[i];
                if (i == 6) Spit(head);
                yield return frame;
            }

            bool attackFacingRight = head.Visual.flipX;
            head.Hook.gameObject.SetActive(true);
            float timeLeft = ExposureDuration;
            while (timeLeft > 0f && !head.Ripped)
            {
                if (head.Hook.Attached)
                {
                    FacePlayer(head, head.Hook.transform.position.x);
                    int pullFrame = Mathf.Min(6, (int)(head.Hook.PullProgress * 7));
                    head.Visual.sprite = pullFrames[pullFrame];
                }
                else
                {
                    head.Visual.flipX = attackFacingRight;
                    head.Visual.sprite = attackFrames[11];
                    timeLeft -= Time.deltaTime;
                    if (timeLeft <= 0f) break;
                }
                yield return null;
            }
            head.Hook.gameObject.SetActive(false);

            if (head.Ripped)
            {
                Sfx.EffectAt("Placa_Rompe", head.Hook.transform.position, 0.8f);
                for (int i = 7; i < pullFrames.Length; i++)
                {
                    head.Visual.sprite = pullFrames[i];
                    yield return frame;
                }
            }
            else
            {
                for (int i = 8; i < emergeFrames.Length; i++)
                {
                    head.Visual.sprite = emergeFrames[i];
                    yield return frame;
                }
            }
            head.Visual.sprite = null;
        }

        private void FacePlayer(Head head) => FacePlayer(head, transform.position.x);

        private static void FacePlayer(Head head, float axisX)
        {
            var player = PlayerController.Current;
            if (player != null) head.Visual.flipX = player.Position.x > axisX;
        }

        private void Spit(Head head)
        {
            var player = PlayerController.Current;
            if (player == null || !player.Health.IsAlive) return;

            float facing = head.Visual.flipX ? 1f : -1f;
            Vector2 origin = head.Visual.transform.position;
            origin += new Vector2(facing * 0.35f, 0.3f);
            // El proyectil nace por el lado de la cara, fuera del colisionador que bloquea el paso.
            float edge = head.Visual.flipX ? barrier.bounds.max.x : barrier.bounds.min.x;
            origin.x = facing * Mathf.Max(facing * origin.x, facing * edge + 0.18f);
            Vector2 aim = player.Motor.Center - origin;
            aim.x = facing * Mathf.Max(0.08f, facing * aim.x);

            var shot = Instantiate(projectilePrefab, transform);
            var drawing = shot.GetComponentInChildren<SpriteRenderer>();
            drawing.sprite = tartarChunk;
            drawing.transform.localScale = Vector3.one * (0.48f / tartarChunk.bounds.size.x);
            shot.Launch(new ProjectileShot
            {
                origin = origin,
                direction = aim.normalized,
                speed = 9f,
                range = 13f,
                damage = 10f,
                knockback = 2f,
                radius = 0.24f,
                sourceTeam = Team.Enemy,
                targetTeam = Team.Player,
                color = Color.white,
                groundMask = PhysicsLayers.GroundMask
            }, projectile => Destroy(projectile.gameObject));
        }
    }
}
