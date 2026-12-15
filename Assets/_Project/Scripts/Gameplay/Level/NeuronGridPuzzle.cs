using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using TMPro;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// PUZLE "RED NEURONAL" (lóbulo frontal: control, pensar antes de actuar). Dos filas de neuronas (una en el piso y
    /// otra en repisas encima) unidas por conexiones. Al PISAR una neurona cambia ella y sus vecinas conectadas
    /// (izquierda, derecha y la de arriba o abajo): las apagadas se prenden y las prendidas se apagan.
    /// Hay que dejarlas TODAS prendidas para abrir la compuerta. Caminar por el piso las pisa todas: hay que saltar las
    /// que no quieres tocar. Empieza revuelta al azar (siempre tiene solución) y la neurona roja que flota al inicio la
    /// revuelve otra vez si le DISPARAS (por si te enredas). (Es el juego "Lights Out" con neuronas.)
    /// </summary>
    public class NeuronGridPuzzle : MonoBehaviour
    {
        [SerializeField] private float startX, floorY, gateX, resetX;
        [SerializeField] private int columns = 4;
        [SerializeField] private float spacing = 3.2f;
        [SerializeField] private float upperHeight = 2.6f;
        [SerializeField] private float plateWidth = 1.7f;
        [SerializeField, TextArea] private string intro;
        [SerializeField] private Font font;

        private static readonly Color LitColor = new Color(1f, 0.88f, 0.35f);
        private static readonly Color OffColor = new Color(0.18f, 0.24f, 0.55f);

        private class Plate
        {
            public Vector2 top;
            public SpriteRenderer core, glow;
            public Transform root;
            public float pop, coreHeight = 0.36f;
        }

        private readonly List<Plate> plates = new List<Plate>();
        private Plate reset;
        private bool[] lit;
        private int standing = -2;
        private bool solved, said, hintOn, toldHint;
        private float puzzleTime;
        private int presses, hintIndex = -1;
        private SpriteRenderer hintRing;
        private const float HintAfterSeconds = 12f;
        private const int HintAfterPresses = 4;
        private float resetCooldown;
        private GameObject gate;
        private SpriteRenderer gateGlow;

        private int Count => columns * 2;

        public void Configure(float firstColumnX, float floor, float wallX, float resetPlateX, int columnCount, string message, Font textFont)
        {
            startX = firstColumnX; floorY = floor; gateX = wallX; resetX = resetPlateX;
            columns = Mathf.Max(2, columnCount); intro = message; font = textFont;
        }

        // ---------- Armado ----------

        private void Start()
        {
            lit = new bool[Count];
            for (int row = 0; row < 2; row++)
                for (int c = 0; c < columns; c++)
                    plates.Add(BuildPlate(new Vector2(startX + c * spacing, floorY + row * upperHeight), row == 1));
            BuildLinks();
            reset = BuildReset();
            BuildGate();
            Shuffle();
        }

        private Plate BuildPlate(Vector2 top, bool upper)
        {
            var p = new Plate { top = top };
            p.root = new GameObject(upper ? "NeuronaArriba" : "NeuronaPiso").transform;
            p.root.SetParent(transform, false);
            p.root.position = top;
            if (upper)
            {
                CodeSprites.OneWay(p.root.gameObject, plateWidth + 0.3f);
                CodeSprites.Add(p.root, CodeSprites.Square, new Color(0.08f, 0.04f, 0.18f, 1f), -9, new Vector2(0f, -0.22f), new Vector2(plateWidth + 0.44f, 0.5f), "Repisa");
                CodeSprites.Add(p.root, CodeSprites.Square, new Color(0.28f, 0.18f, 0.55f, 1f), -8, new Vector2(0f, -0.22f), new Vector2(plateWidth + 0.3f, 0.36f), "RepisaCara");
            }
            p.glow = CodeSprites.Add(p.root, CodeSprites.Glow, new Color(LitColor.r, LitColor.g, LitColor.b, 0f), -7, new Vector2(0f, 0.5f), new Vector2(plateWidth * 1.6f, 1.9f), "Brillo");
            CodeSprites.Add(p.root, CodeSprites.Circle, new Color(0.05f, 0.03f, 0.14f, 1f), -6, new Vector2(0f, 0.04f), new Vector2(plateWidth + 0.16f, 0.5f), "Borde");
            p.core = CodeSprites.Add(p.root, CodeSprites.Circle, OffColor, -5, new Vector2(0f, 0.05f), new Vector2(plateWidth, 0.36f), "Neurona");
            CodeSprites.Add(p.root, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.45f), -4, new Vector2(-plateWidth * 0.22f, 0.12f), new Vector2(plateWidth * 0.3f, 0.08f), "Brillito");
            return p;
        }

        /// <summary>Conexiones entre vecinas (las que se cambian juntas): horizontales en cada fila y verticales en cada columna.</summary>
        private void BuildLinks()
        {
            var color = new Color(0.45f, 0.7f, 1f, 0.45f);
            for (int row = 0; row < 2; row++)
                for (int c = 0; c < columns - 1; c++)
                {
                    Vector2 a = plates[row * columns + c].top, b = plates[row * columns + c + 1].top;
                    Link(a + Vector2.up * 0.1f, b + Vector2.up * 0.1f, color);
                }
            for (int c = 0; c < columns; c++)
                Link(plates[c].top + Vector2.up * 0.25f, plates[columns + c].top + Vector2.down * 0.45f, color);
        }

        private void Link(Vector2 a, Vector2 b, Color color)
        {
            Vector2 mid = (a + b) * 0.5f, d = b - a;
            SpriteRenderer r = CodeSprites.Add(transform, CodeSprites.Square, color, -12, Vector2.zero, new Vector2(d.magnitude, 0.09f), "Conexion");
            r.transform.position = mid;
            r.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            SpriteRenderer g = CodeSprites.Add(transform, CodeSprites.Glow, new Color(color.r, color.g, color.b, 0.25f), -13, Vector2.zero, new Vector2(d.magnitude, 0.5f), "ConexionBrillo");
            g.transform.position = mid;
            g.transform.rotation = r.transform.rotation;
        }

        /// <summary>Neurona roja que FLOTA al inicio (no se pisa por accidente): dispárale para revolver la red.</summary>
        private Plate BuildReset()
        {
            var p = new Plate { top = new Vector2(resetX, floorY + 2.6f), coreHeight = 0.7f };
            p.root = new GameObject("NeuronaRevolver").transform;
            p.root.SetParent(transform, false);
            p.root.position = p.top;
            p.glow = CodeSprites.Add(p.root, CodeSprites.Glow, new Color(1f, 0.4f, 0.35f, 0.4f), -7, Vector2.zero, new Vector2(1.8f, 1.8f), "Brillo");
            CodeSprites.Add(p.root, CodeSprites.Circle, new Color(0.2f, 0.03f, 0.05f, 1f), -6, Vector2.zero, new Vector2(0.85f, 0.85f), "Borde");
            p.core = CodeSprites.Add(p.root, CodeSprites.Circle, new Color(1f, 0.38f, 0.35f), -5, Vector2.zero, new Vector2(0.7f, 0.7f), "Revolver");
            TextMeshPro label = WorldText.Create(p.root, "REVOLVER\n<size=70%>dispárale</size>", new Vector2(0f, 1f), new Vector2(2.4f, 0.75f), new Color(1f, 0.75f, 0.7f), -4, font, 2.2f);
            label.fontStyle = FontStyles.Bold;
            return p;
        }

        /// <summary>¿Le pegó una cápsula tuya a la neurona roja? (la cápsula se queda ahí).</summary>
        private bool ResetShot()
        {
            if (reset == null || resetCooldown > 0f) return false;
            for (int i = Projectile.Flying.Count - 1; i >= 0; i--)
            {
                Projectile p = Projectile.Flying[i];
                if (p == null || p.SourceTeam != Team.Player || (p.Position - reset.top).sqrMagnitude > 0.6f * 0.6f) continue;
                p.Consume();
                return true;
            }
            return false;
        }

        private void BuildGate()
        {
            gate = new GameObject("CompuertaRed");
            gate.transform.SetParent(transform, false);
            gate.transform.position = new Vector3(gateX, floorY, 0f);
            gate.layer = PhysicsLayers.Ground;
            const float h = 9f;
            var box = gate.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.2f, h);
            box.offset = new Vector2(0f, h * 0.5f);
            CodeSprites.Add(gate.transform, CodeSprites.Square, new Color(0.06f, 0.03f, 0.15f, 1f), 3, new Vector2(0f, h * 0.5f), new Vector2(1.34f, h));
            CodeSprites.Add(gate.transform, CodeSprites.Square, new Color(0.28f, 0.16f, 0.5f, 1f), 4, new Vector2(0f, h * 0.5f), new Vector2(1.1f, h));
            gateGlow = CodeSprites.Add(gate.transform, CodeSprites.Square, new Color(1f, 0.88f, 0.35f, 0.5f), 5, new Vector2(0f, h * 0.5f), new Vector2(0.18f, h));
        }

        // ---------- Juego ----------

        /// <summary>
        /// Revuelve: parte de TODAS prendidas y "pisa" 3 o 4 neuronas al azar. Así siempre hay solución (pisar esas
        /// mismas otra vez) y nunca empieza resuelto.
        /// </summary>
        private void Shuffle()
        {
            for (int i = 0; i < lit.Length; i++) lit[i] = true;
            var bag = new List<int>();
            for (int i = 0; i < Count; i++) bag.Add(i);
            // Fácil: 1 o 2 neuronas revueltas (se resuelve en 1 o 2 pisadas).
            int count = Random.Range(1, 3);
            for (int k = 0; k < count && bag.Count > 0; k++)
            {
                int pick = bag[Random.Range(0, bag.Count)];
                bag.Remove(pick);
                Toggle(pick);
            }
            if (AllLit()) Toggle(Random.Range(0, Count));   // por si acaso
            Refresh();
        }

        private void Toggle(int i)
        {
            int row = i / columns, c = i % columns;
            Flip(row, c);
            Flip(row, c - 1);
            Flip(row, c + 1);
            Flip(1 - row, c);
        }

        private void Flip(int row, int c)
        {
            if (c < 0 || c >= columns) return;
            int i = row * columns + c;
            lit[i] = !lit[i];
            plates[i].pop = 1f;
        }

        private bool AllLit()
        {
            foreach (bool b in lit) if (!b) return false;
            return true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Animate(dt);
            if (lit != null && plates.Count == Count) UpdateHint(dt);
            if (solved) return;
            if (gateGlow != null) gateGlow.color = new Color(1f, 0.88f, 0.35f, 0.3f + 0.25f * Mathf.Sin(Time.time * 4f));

            PlayerController player = PlayerController.Current;
            if (player == null || player.Motor == null) return;
            if (!said && Mathf.Abs(player.Position.x - (startX + spacing * (columns - 1) * 0.5f)) < spacing * columns * 0.5f + 5f)
            {
                said = true;
                if (!string.IsNullOrEmpty(intro)) GameplayEvents.RaiseMessage(intro);
            }

            if (resetCooldown > 0f) resetCooldown -= dt;
            if (ResetShot())
            {
                resetCooldown = 0.6f;
                reset.pop = 1f;
                Shuffle();
                Sfx.Effect("Secuencia_Error", 0.45f);
                ParticleFX.Electric(reset.top, 10);
                GameplayEvents.RaiseMessage("Red revuelta: empieza otra vez. Recuerda: cada neurona cambia a sus VECINAS.");
            }

            // Cuenta como "pisar" al llegar a una neurona (no mientras te quedas parado en ella).
            int on = -1;
            if (player.Motor.IsGrounded)
                for (int i = 0; i < plates.Count; i++)
                    if (CodeSprites.Standing(player, plates[i].top, plateWidth)) { on = i; break; }
            if (on == standing) return;
            standing = on;
            if (on < 0) return;
            Toggle(on);
            presses++;
            Refresh();
            Sfx.PlayAt(Sfx.LoadFirst("Secuencia_Nota_" + (on % 5), "Neurona_Carga"), plates[on].top, CombatAudio.Effects * 0.8f, 0f);
            ParticleFX.Electric(plates[on].top + Vector2.up * 0.3f, 8);
            if (AllLit()) Solve();
        }

        /// <summary>
        /// PISTA: si tardas (12 s) o ya pisaste 4 sin resolver, la neurona que conviene pisar brilla con un aro blanco.
        /// Se calcula probando las combinaciones (son pocas: 2^8).
        /// </summary>
        private void UpdateHint(float dt)
        {
            if (solved) { if (hintRing != null) hintRing.enabled = false; return; }
            puzzleTime += dt;
            if (!hintOn && (puzzleTime > HintAfterSeconds || presses >= HintAfterPresses)) hintOn = true;
            if (!hintOn) return;
            if (hintRing == null)
                hintRing = CodeSprites.Add(transform, CodeSprites.Ring, new Color(1f, 1f, 1f, 0.9f), -3, Vector2.zero, new Vector2(plateWidth * 1.3f, 0.9f), "Pista");
            int best = BestPress();
            if (best != hintIndex && best >= 0 && !toldHint)
            {
                toldHint = true;
                GameplayEvents.RaiseMessage("NODO: Pista: pisa la neurona que tiene el ARO BLANCO.");
            }
            hintIndex = best;
            hintRing.enabled = best >= 0;
            if (best < 0) return;
            float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.12f;
            hintRing.transform.position = plates[best].top + Vector2.up * 0.08f;
            hintRing.transform.localScale = new Vector3(plateWidth * 1.3f * pulse, 0.9f * pulse, 1f);
        }

        /// <summary>Primera neurona de la solución más corta desde el estado actual (-1 si no hay).</summary>
        private int BestPress()
        {
            int n = Count, bestMask = -1, bestCount = 99;
            var test = new bool[n];
            for (int mask = 1; mask < (1 << n); mask++)
            {
                int bits = 0;
                for (int i = 0; i < n; i++) if ((mask & (1 << i)) != 0) bits++;
                if (bits >= bestCount) continue;
                System.Array.Copy(lit, test, n);
                for (int i = 0; i < n; i++)
                {
                    if ((mask & (1 << i)) == 0) continue;
                    int row = i / columns, c = i % columns;
                    FlipIn(test, row, c); FlipIn(test, row, c - 1); FlipIn(test, row, c + 1); FlipIn(test, 1 - row, c);
                }
                bool ok = true;
                foreach (bool b in test) if (!b) { ok = false; break; }
                if (ok) { bestMask = mask; bestCount = bits; }
            }
            if (bestMask < 0) return -1;
            for (int i = 0; i < n; i++) if ((bestMask & (1 << i)) != 0) return i;
            return -1;
        }

        private void FlipIn(bool[] state, int row, int c)
        {
            if (c < 0 || c >= columns) return;
            int i = row * columns + c;
            state[i] = !state[i];
        }

        private void Refresh()
        {
            for (int i = 0; i < plates.Count; i++)
            {
                plates[i].core.color = lit[i] ? LitColor : OffColor;
                Color g = plates[i].glow.color;
                g.a = lit[i] ? 0.55f : 0f;
                plates[i].glow.color = g;
            }
        }

        private void Animate(float dt)
        {
            foreach (Plate p in plates) Pop(p, dt);
            if (reset != null) Pop(reset, dt);
        }

        private static void Pop(Plate p, float dt)
        {
            if (p.pop <= 0f) return;
            p.pop = Mathf.MoveTowards(p.pop, 0f, dt * 4f);
            p.core.transform.localScale = new Vector3(p.core.transform.localScale.x, p.coreHeight * (1f + p.pop * 0.6f), 1f);
        }

        private void Solve()
        {
            solved = true;
            Sfx.Effect("Secuencia_Correcta", 0.9f);
            GameplayEvents.RaiseMessage("¡Red completa! Todas las neuronas encendidas: la compuerta se abre.");
            foreach (Plate p in plates) ParticleFX.Sparkle(p.top + Vector2.up * 0.4f, LitColor);
            if (gate != null)
            {
                ParticleFX.Play(ParticleFX.Kind.Burst, gate.transform.position + Vector3.up * 3f, LitColor, 24);
                Destroy(gate);
            }
            if (reset != null && reset.root != null) reset.root.gameObject.SetActive(false);
        }
    }
}
