using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// HAUSTRA: bolsa de la pared del colon que impulsa al jugador al aterrizar encima.
    /// El dibujo se comprime al dar el impulso. El rebote conserva la dirección horizontal.
    /// </summary>
    public class HaustraPouch : MonoBehaviour
    {
        [SerializeField] private float width = 2.6f;
        [SerializeField] private float height = 0.9f;
        [SerializeField] private float bounceHeight = 3.8f;
        [SerializeField] private float launchSpeed = 18f;
        [SerializeField] private Sprite art;
        [SerializeField] private Color tissue = new Color(0.78f, 0.45f, 0.62f, 1f);
        [SerializeField] private Color shade = new Color(0.6f, 0.3f, 0.48f, 1f);
        [SerializeField] private Color outline = new Color(0.22f, 0.06f, 0.16f, 1f);

        private Transform visual;
        private float squeeze;
        private bool bounced;

        public void Configure(float pouchWidth, Sprite drawing, float topHeight = 0.9f)
        {
            width = pouchWidth;
            height = topHeight;
            art = drawing;
        }

        private void Start() => Build();

        private void OnCollisionEnter2D(Collision2D collision) => TryBounce(collision);
        private void OnCollisionStay2D(Collision2D collision) => TryBounce(collision);

        private void OnCollisionExit2D(Collision2D collision)
        {
            PlayerController player = PlayerController.Current;
            if (player != null && player.Motor != null && collision.collider == player.Motor.Collider)
                bounced = false;
        }

        private void OnDisable() => bounced = false;

        private void TryBounce(Collision2D collision)
        {
            if (bounced) return;
            PlayerController player = PlayerController.Current;
            if (player == null || player.Motor == null || !player.Health.IsAlive || collision.collider != player.Motor.Collider) return;

            Bounds feet = player.Motor.Collider.bounds;
            float top = transform.position.y + height;
            if (player.Motor.Velocity.y > 0.05f || Mathf.Abs(feet.min.y - top) > 0.2f) return;

            bounced = true;
            player.Bounce(bounceHeight, launchSpeed, allowAirJump: true);
            squeeze = 1f;
            Sfx.EffectAt("Alveolo_Rebote", transform.position, 0.9f);
        }

        private void Update()
        {
            if (visual == null) return;
            float t = Time.time;
            squeeze = Mathf.MoveTowards(squeeze, 0f, Time.deltaTime * 3f);
            float s = Mathf.Sin(squeeze * Mathf.PI) * 0.3f;
            float breathe = Mathf.Sin(t * 2f + transform.position.x) * 0.03f;
            visual.localScale = new Vector3(1f + s * 0.6f + breathe, 1f - s + breathe, 1f);
        }

        private void Build()
        {
            gameObject.layer = PhysicsLayers.Ground;
            var box = gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width * 0.85f, height);
            box.offset = new Vector2(0f, height * 0.5f);
            box.usedByEffector = true;
            var effector = gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            gameObject.AddComponent<Combat.ShotPassThrough>();   // rebotas en ella, pero los disparos la atraviesan

            visual = new GameObject("Bolsa").transform;
            visual.SetParent(transform, false);
            if (art != null)
            {
                CodeSprites.Art(visual, art, width * 1.1f, -6, Vector2.zero);
                return;
            }
            Sprite c = CodeSprites.Circle;
            CodeSprites.Add(visual, c, outline, -8, new Vector2(0f, height * 0.35f), new Vector2(width + 0.14f, height * 1.4f + 0.14f));
            CodeSprites.Add(visual, c, tissue, -7, new Vector2(0f, height * 0.35f), new Vector2(width, height * 1.4f));
            CodeSprites.Add(visual, c, shade, -6, new Vector2(width * 0.15f, height * 0.15f), new Vector2(width * 0.6f, height * 0.7f));
            CodeSprites.Add(visual, c, new Color(1f, 0.85f, 0.95f, 0.8f), -5, new Vector2(-width * 0.2f, height * 0.75f), new Vector2(width * 0.3f, height * 0.18f));
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.5f, 0.8f, 0.8f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * height * 0.5f, new Vector3(width, height, 0f));
        }
    }
}
