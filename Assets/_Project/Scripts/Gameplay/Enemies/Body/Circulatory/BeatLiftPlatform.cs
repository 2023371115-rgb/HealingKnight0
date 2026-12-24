using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// PLATAFORMA DE MÚSCULO CARDIACO: sube con cada latido (Heartbeat.LiftNow = empujón × fuerza del latido) y baja
    /// suave hasta el siguiente. Si el latido se altera (Coxsackie), cambia con él: latido débil = sube menos,
    /// taquicardia = sube más seguido, fibrilación = tiembla a destiempo. Te lleva si vas encima (de un solo sentido).
    /// </summary>
    public class BeatLiftPlatform : MonoBehaviour
    {
        [SerializeField] private float width = 2.6f;
        [SerializeField] private float lift = 1.6f;
        [SerializeField] private Sprite art;
        private Vector2 basePos, last;
        private float localClock;
        private bool carrying;
        private Transform muscle;

        public float CurrentLift { get; private set; }

        public void Configure(float platformWidth, float liftHeight, Sprite drawing = null)
        {
            width = Mathf.Max(0.8f, platformWidth);
            lift = Mathf.Max(0f, liftHeight);
            art = drawing;
        }

        private void Start()
        {
            basePos = transform.position;
            last = basePos;
            gameObject.layer = PhysicsLayers.Ground;
            var box = gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width * 0.9f, 0.3f);
            box.offset = new Vector2(0f, -0.15f);
            box.usedByEffector = true;
            var effector = gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            muscle = new GameObject("Musculo").transform;
            muscle.SetParent(transform, false);
            if (art != null) CodeSprites.AddArt(muscle, art, width * 1.05f, -4, new Vector2(0f, -0.35f));
            else
            {
                CodeSprites.Add(muscle, CodeSprites.Capsule, new Color(0.35f, 0.05f, 0.08f), -6, new Vector2(0f, -0.32f), new Vector2(width + 0.16f, 0.72f));
                CodeSprites.Add(muscle, CodeSprites.Capsule, new Color(0.82f, 0.25f, 0.3f), -5, new Vector2(0f, -0.32f), new Vector2(width, 0.58f));
                for (int i = 0; i < 4; i++)   // fibras del miocardio
                    CodeSprites.Add(muscle, CodeSprites.Square, new Color(0.6f, 0.12f, 0.18f, 0.8f), -4,
                        new Vector2(-width * 0.36f + i * width * 0.24f, -0.32f), new Vector2(0.06f, 0.42f));
            }
        }

        private void Update()
        {
            float k;
            if (Heartbeat.Current != null) k = Heartbeat.LiftNow;
            else
            {
                // Sin latido en la escena (pruebas): su propio reloj a 84 por minuto.
                localClock += Time.deltaTime;
                float phase = Mathf.Repeat(localClock, 60f / 84f);
                k = phase < 0.06f ? phase / 0.06f : Mathf.Exp(-(phase - 0.06f) / 0.2f);
            }
            CurrentLift = lift * Mathf.Clamp01(k);
            Vector2 now = basePos + Vector2.up * CurrentLift;
            if (muscle != null) muscle.localScale = new Vector3(1f, 1f + 0.15f * k, 1f);
            Vector2 delta = now - last;
            PlayerController p = PlayerController.Current;
            carrying = false;
            if (p != null && p.Motor != null && OnTop(p))
            {
                p.Motor.Body.position += delta;
                carrying = true;
            }
            transform.position = now;
            last = now;
        }

        private bool OnTop(PlayerController p)
        {
            Vector2 feet = p.Position;
            float dy = feet.y - last.y;
            return Mathf.Abs(feet.x - last.x) <= width * 0.5f + 0.1f && dy > -0.3f && dy < (carrying ? 0.45f : 0.25f);
        }
    }
}
