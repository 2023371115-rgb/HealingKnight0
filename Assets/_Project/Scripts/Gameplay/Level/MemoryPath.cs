using System.Collections.Generic;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Player;
using TMPro;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// PUZLE "CAMINO DE MEMORIA" (hipocampo). Sobre un hueco hay columnas de recuerdos: en cada una, uno arriba y otro
    /// abajo, iguales a la vista... pero solo UNO es real (los falsos se rompen y te caes). Al tocar la neurona del
    /// recuerdo (al inicio) los reales BRILLAN unos segundos; luego todos se ven iguales y hay que acordarse del camino.
    /// Si te caes regresas al último recuerdo real que pisaste. Se puede volver a la neurona para verlo otra vez.
    /// </summary>
    public class MemoryPath : MonoBehaviour
    {
        [SerializeField] private float firstX, floorY, orbX;
        [SerializeField] private int columns = 5;
        [SerializeField] private float spacing = 2.8f, lowY = 1.4f, highY = 3.2f, width = 1.8f;
        [SerializeField] private float revealTime = 2.6f;
        [SerializeField, TextArea] private string intro;
        [SerializeField] private Font font;

        private static readonly Color Neutral = new Color(0.82f, 0.62f, 1f, 0.9f);
        private static readonly Color Real = new Color(1f, 0.86f, 0.35f, 1f);

        private class Tile
        {
            public Vector2 top;
            public bool real;
            public Transform root;
            public List<SpriteRenderer> fills = new List<SpriteRenderer>();
            public SpriteRenderer glow;
            public float broken;
        }

        private readonly List<Tile> tiles = new List<Tile>();
        private Transform orb;
        private SpriteRenderer orbGlow;
        private float reveal, orbCooldown;
        private bool autoShown, toldFall;

        public void Configure(float firstColumnX, float floor, float orbPositionX, int columnCount, string message, Font textFont)
        {
            firstX = firstColumnX; floorY = floor; orbX = orbPositionX; columns = Mathf.Max(2, columnCount); intro = message; font = textFont;
        }

        private void Start()
        {
            for (int c = 0; c < columns; c++)
            {
                bool highIsReal = Random.value < 0.5f;
                float x = firstX + c * spacing;
                tiles.Add(BuildTile(new Vector2(x, floorY + lowY), !highIsReal));
                tiles.Add(BuildTile(new Vector2(x, floorY + highY), highIsReal));
            }
            BuildOrb();
            Paint(0f);
        }

        private Tile BuildTile(Vector2 top, bool real)
        {
            var t = new Tile { top = top, real = real };
            t.root = new GameObject(real ? "Recuerdo" : "RecuerdoFalso").transform;
            t.root.SetParent(transform, false);
            t.root.position = top;
            if (real) CodeSprites.OneWay(t.root.gameObject, width);   // los falsos no tienen piso: se atraviesan
            t.glow = CodeSprites.Add(t.root, CodeSprites.Glow, new Color(Real.r, Real.g, Real.b, 0f), -12, new Vector2(0f, -0.2f), new Vector2(width * 1.7f, 1.6f), "Brillo");
            int n = 3;
            for (int i = 0; i < n; i++)
            {
                float x = -width * 0.5f + (i + 0.5f) * width / n, s = width / n * 1.3f;
                CodeSprites.Add(t.root, CodeSprites.Circle, new Color(0.25f, 0.1f, 0.3f, 0.95f), -11, new Vector2(x, -s * 0.32f), new Vector2(s + 0.1f, s + 0.1f), "Borde");
                t.fills.Add(CodeSprites.Add(t.root, CodeSprites.Circle, Neutral, -10, new Vector2(x, -s * 0.32f), new Vector2(s, s), "Recuerdo"));
                CodeSprites.Add(t.root, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.55f), -9, new Vector2(x - s * 0.2f, -s * 0.12f), new Vector2(s * 0.28f, s * 0.2f), "Brillito");
            }
            return t;
        }

        private void BuildOrb()
        {
            orb = new GameObject("NeuronaDelRecuerdo").transform;
            orb.SetParent(transform, false);
            orb.position = new Vector3(orbX, floorY + 1.1f, 0f);
            orbGlow = CodeSprites.Add(orb, CodeSprites.Glow, new Color(Real.r, Real.g, Real.b, 0.5f), -8, Vector2.zero, Vector2.one * 2.2f, "Brillo");
            CodeSprites.Add(orb, CodeSprites.Circle, new Color(0.3f, 0.12f, 0.08f), -7, Vector2.zero, Vector2.one * 0.95f, "Borde");
            CodeSprites.Add(orb, CodeSprites.Circle, Real, -6, Vector2.zero, Vector2.one * 0.8f, "Soma");
            CodeSprites.Add(orb, CodeSprites.Circle, Color.white, -5, new Vector2(-0.15f, 0.15f), Vector2.one * 0.25f, "Brillito");
            CodeSprites.Add(orb, CodeSprites.Square, new Color(0.3f, 0.12f, 0.08f), -9, new Vector2(0f, -0.6f), new Vector2(0.25f, 1.1f), "Tallo");
            TextMeshPro label = WorldText.Create(orb, "RECORDAR", new Vector2(0f, 1f), new Vector2(2.6f, 0.45f), new Color(1f, 0.9f, 0.6f), -4, font, 2.2f);
            label.fontStyle = FontStyles.Bold;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (orbCooldown > 0f) orbCooldown -= dt;
            PlayerController player = PlayerController.Current;

            if (player != null && player.Health.IsAlive)
            {
                // La primera vez que llegas te lo enseña solo; después, toca la neurona del recuerdo.
                if (!autoShown && Mathf.Abs(player.Position.x - orbX) < 3f)
                {
                    autoShown = true;
                    if (!string.IsNullOrEmpty(intro)) GameplayEvents.RaiseMessage(intro);
                    Reveal();
                }
                else if (orbCooldown <= 0f && reveal <= 0f && (player.Position + Vector2.up * 0.9f - (Vector2)orb.position).sqrMagnitude < 1.3f * 1.3f)
                    Reveal();
                CheckFakes(player);
                RememberLanding(player);
            }

            if (reveal > 0f)
            {
                reveal -= dt;
                float k = reveal > 0.5f ? 1f : Mathf.Clamp01(reveal / 0.5f);   // se desvanece al final
                Paint(k);
                if (reveal <= 0f) orbCooldown = 0.8f;
            }
            if (orbGlow != null) orbGlow.color = new Color(Real.r, Real.g, Real.b, orbCooldown > 0f || reveal > 0f ? 0.15f : 0.45f + Mathf.Sin(Time.time * 4f) * 0.15f);

            foreach (Tile t in tiles)
            {
                if (t.broken <= 0f) continue;
                t.broken -= dt;
                bool back = t.broken <= 0f;
                t.root.localScale = back ? Vector3.one : Vector3.one * Mathf.Clamp01(1f - t.broken / 1.6f) * 0.9f;
            }
        }

        private void RememberLanding(PlayerController player)
        {
            LevelManager level = LevelManager.Current;
            if (level == null || !player.Motor.IsGrounded) return;

            Vector2 feet = player.Position;
            float lastX = firstX + (columns - 1) * spacing;
            if (feet.x < firstX - width || feet.x > lastX + width)
            {
                level.ClearLocalCheckpoint(this);
                return;
            }

            foreach (Tile tile in tiles)
            {
                if (!tile.real || !CodeSprites.Standing(player, tile.top, width)) continue;
                level.SetLocalCheckpoint(this, tile.top + Vector2.up * 0.1f);
                return;
            }
        }

        private void OnDisable()
        {
            if (LevelManager.Current != null) LevelManager.Current.ClearLocalCheckpoint(this);
        }

        private void Reveal()
        {
            reveal = revealTime;
            Sfx.Effect("Neurona_Carga", 0.8f);
            ParticleFX.Sparkle(orb.position, Real);
        }

        /// <summary>k = 1: los reales brillan dorados (y los falsos se ven apagados); k = 0: todos iguales.</summary>
        private void Paint(float k)
        {
            foreach (Tile t in tiles)
            {
                Color target = t.real ? Real : new Color(Neutral.r * 0.55f, Neutral.g * 0.55f, Neutral.b * 0.6f, 0.75f);
                Color c = Color.Lerp(Neutral, target, k);
                foreach (SpriteRenderer f in t.fills) f.color = c;
                t.glow.color = new Color(Real.r, Real.g, Real.b, t.real ? 0.6f * k : 0f);
            }
        }

        /// <summary>Un recuerdo falso se rompe cuando lo atraviesas (te caes y regresas al último real que pisaste).</summary>
        private void CheckFakes(PlayerController player)
        {
            Vector2 feet = player.Position;
            foreach (Tile t in tiles)
            {
                if (t.real || t.broken > 0f) continue;
                if (Mathf.Abs(feet.x - t.top.x) > width * 0.5f || feet.y > t.top.y + 0.1f || feet.y < t.top.y - 0.7f) continue;
                if (player.Motor.Velocity.y > 0.5f) continue;   // subiendo a través de él: todavía no
                t.broken = 1.6f;
                t.root.localScale = Vector3.one * 0.01f;
                ParticleFX.Play(ParticleFX.Kind.Burst, t.top, Neutral, 14);
                Sfx.EffectAt("Gas_Revienta", t.top, 0.6f);
                if (!toldFall)
                {
                    toldFall = true;
                    GameplayEvents.RaiseMessage("¡Ese recuerdo era FALSO! Si no te acuerdas, regresa a la neurona RECORDAR para verlo otra vez.");
                }
            }
        }
    }
}
