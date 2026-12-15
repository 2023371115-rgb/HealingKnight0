using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// PUZLE "ESPEJOS DE LUZ" (lóbulo parietal: el espacio, saber dónde están las cosas y hacia dónde van).
    /// Una neurona de la izquierda dispara un rayo de luz hacia la derecha. En una cuadrícula flotan espejos inclinados
    /// ("/" o "\"): cada uno desvía el rayo 90°. DISPÁRALE a un espejo para voltearlo. Lleva el rayo hasta la neurona
    /// receptora de la derecha y se abre la compuerta. El rayo se ve todo el tiempo: hay que pensar el camino.
    /// Los espejos empiezan al azar (nunca resuelto).
    /// </summary>
    public class MirrorBeamPuzzle : MonoBehaviour
    {
        [SerializeField] private float originX, floorY, gateX;
        [SerializeField] private float cellWidth = 2.8f, cellHeight = 2f, baseHeight = 2f;
        [SerializeField] private int columns = 5, rows = 3;
        [SerializeField] private int emitterRow, receptorRow;
        [SerializeField] private List<Vector2Int> mirrorCells = new List<Vector2Int>();
        [SerializeField, TextArea] private string intro;

        private static readonly Color BeamColor = new Color(0.55f, 0.95f, 1f);

        private class Mirror
        {
            public Vector2Int cell;
            public bool slash;          // true = "/", false = "\"
            public Transform bar;
            public SpriteRenderer glow;
            public float angle, cooldown, flash;
        }

        private readonly List<Mirror> mirrors = new List<Mirror>();
        private readonly List<SpriteRenderer> beamCore = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> beamGlow = new List<SpriteRenderer>();
        private readonly List<Vector2> path = new List<Vector2>();
        private SpriteRenderer receptorCore, receptorGlow;
        private GameObject gate;
        private SpriteRenderer gateGlow;
        private bool solved, reached, said;

        public void Configure(float firstColumnX, float floor, float wallX, int emitRow, int receiveRow, params Vector2Int[] cells)
        {
            originX = firstColumnX; floorY = floor; gateX = wallX; emitterRow = emitRow; receptorRow = receiveRow;
            mirrorCells = new List<Vector2Int>(cells);
        }

        private Vector2 World(int c, int r) => new Vector2(originX + c * cellWidth, floorY + baseHeight + r * cellHeight);

        // ---------- Armado ----------

        private void Start()
        {
            BuildEnds();
            foreach (Vector2Int cell in mirrorCells) mirrors.Add(BuildMirror(cell));
            BuildGate();
            // Al azar, pero nunca ya resuelto.
            for (int attempt = 0; attempt < 20; attempt++)
            {
                foreach (Mirror m in mirrors) { m.slash = Random.value < 0.5f; m.angle = m.slash ? 45f : -45f; }
                Trace();
                if (!reached) break;
            }
            foreach (Mirror m in mirrors) m.bar.localRotation = Quaternion.Euler(0f, 0f, m.angle);
            DrawBeam();
        }

        private void BuildEnds()
        {
            // Emisora (izquierda) sobre un tallo y receptora (derecha).
            Vector2 e = World(-1, emitterRow);
            Transform emitter = new GameObject("NeuronaLuz").transform;
            emitter.SetParent(transform, false);
            emitter.position = e;
            CodeSprites.Add(emitter, CodeSprites.Square, new Color(0.18f, 0.1f, 0.35f, 1f), -9, new Vector2(0f, -(e.y - floorY) * 0.5f), new Vector2(0.35f, e.y - floorY), "Tallo");
            CodeSprites.Add(emitter, CodeSprites.Glow, new Color(BeamColor.r, BeamColor.g, BeamColor.b, 0.5f), -8, Vector2.zero, Vector2.one * 2.2f, "Brillo");
            CodeSprites.Add(emitter, CodeSprites.Circle, new Color(0.05f, 0.08f, 0.2f), -7, Vector2.zero, Vector2.one * 1.15f, "Borde");
            CodeSprites.Add(emitter, CodeSprites.Circle, BeamColor, -6, Vector2.zero, Vector2.one * 0.95f, "Soma");
            CodeSprites.Add(emitter, CodeSprites.Circle, Color.white, -5, new Vector2(0.15f, 0.05f), Vector2.one * 0.4f, "Nucleo");

            Vector2 r = World(columns, receptorRow);
            Transform receptor = new GameObject("NeuronaReceptora").transform;
            receptor.SetParent(transform, false);
            receptor.position = r;
            CodeSprites.Add(receptor, CodeSprites.Square, new Color(0.18f, 0.1f, 0.35f, 1f), -9, new Vector2(0f, -(r.y - floorY) * 0.5f), new Vector2(0.35f, r.y - floorY), "Tallo");
            receptorGlow = CodeSprites.Add(receptor, CodeSprites.Glow, new Color(1f, 0.9f, 0.4f, 0.15f), -8, Vector2.zero, Vector2.one * 2.4f, "Brillo");
            CodeSprites.Add(receptor, CodeSprites.Circle, new Color(0.05f, 0.08f, 0.2f), -7, Vector2.zero, Vector2.one * 1.15f, "Borde");
            receptorCore = CodeSprites.Add(receptor, CodeSprites.Circle, new Color(0.3f, 0.32f, 0.5f), -6, Vector2.zero, Vector2.one * 0.95f, "Soma");
            for (int i = 0; i < 4; i++)   // dendritas que "reciben"
            {
                float a = 135f + i * 30f;
                SpriteRenderer d = CodeSprites.Add(receptor, CodeSprites.Square, new Color(0.45f, 0.4f, 0.75f, 0.8f), -10, Vector2.zero, new Vector2(0.9f, 0.08f), "Dendrita");
                d.transform.localRotation = Quaternion.Euler(0f, 0f, a);
                d.transform.localPosition = Quaternion.Euler(0f, 0f, a) * new Vector3(0.75f, 0f, 0f);
            }
        }

        private Mirror BuildMirror(Vector2Int cell)
        {
            var m = new Mirror { cell = cell };
            Transform root = new GameObject("Espejo").transform;
            root.SetParent(transform, false);
            root.position = World(cell.x, cell.y);
            m.glow = CodeSprites.Add(root, CodeSprites.Glow, new Color(1f, 1f, 1f, 0.25f), -8, Vector2.zero, Vector2.one * 1.8f, "Brillo");
            CodeSprites.Add(root, CodeSprites.Circle, new Color(0.08f, 0.05f, 0.2f), -7, Vector2.zero, Vector2.one * 0.75f, "Base");
            CodeSprites.Add(root, CodeSprites.Circle, new Color(0.55f, 0.45f, 0.9f), -6, Vector2.zero, Vector2.one * 0.58f, "BaseCara");
            m.bar = new GameObject("Lamina").transform;
            m.bar.SetParent(root, false);
            CodeSprites.Add(m.bar, CodeSprites.Square, new Color(0.1f, 0.12f, 0.25f), -5, Vector2.zero, new Vector2(1.55f, 0.24f), "Borde");
            CodeSprites.Add(m.bar, CodeSprites.Square, new Color(0.85f, 0.95f, 1f), -4, Vector2.zero, new Vector2(1.45f, 0.13f), "Espejo");
            return m;
        }

        private void BuildGate()
        {
            gate = new GameObject("CompuertaLuz");
            gate.transform.SetParent(transform, false);
            gate.transform.position = new Vector3(gateX, floorY, 0f);
            gate.layer = PhysicsLayers.Ground;
            const float h = 9f;
            var box = gate.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.2f, h);
            box.offset = new Vector2(0f, h * 0.5f);
            CodeSprites.Add(gate.transform, CodeSprites.Square, new Color(0.06f, 0.03f, 0.15f, 1f), 3, new Vector2(0f, h * 0.5f), new Vector2(1.34f, h));
            CodeSprites.Add(gate.transform, CodeSprites.Square, new Color(0.28f, 0.16f, 0.5f, 1f), 4, new Vector2(0f, h * 0.5f), new Vector2(1.1f, h));
            gateGlow = CodeSprites.Add(gate.transform, CodeSprites.Square, new Color(BeamColor.r, BeamColor.g, BeamColor.b, 0.5f), 5, new Vector2(0f, h * 0.5f), new Vector2(0.18f, h));
        }

        // ---------- El rayo ----------

        private Mirror MirrorAt(int c, int r)
        {
            foreach (Mirror m in mirrors) if (m.cell.x == c && m.cell.y == r) return m;
            return null;
        }

        /// <summary>Sigue el rayo celda por celda: "/" cambia derecha↔arriba e izquierda↔abajo; "\" derecha↔abajo e izquierda↔arriba.</summary>
        private void Trace()
        {
            path.Clear();
            reached = false;
            int c = -1, r = emitterRow, dx = 1, dy = 0;
            path.Add(World(c, r) + Vector2.right * 0.55f);
            for (int steps = 0; steps < 60; steps++)
            {
                c += dx; r += dy;
                if (c == columns && r == receptorRow) { path.Add(World(c, r) - Vector2.right * 0.5f); reached = true; return; }
                if (c < 0 || c >= columns || r < 0 || r >= rows)
                {
                    // Se sale de la cuadrícula: hasta el piso, hacia arriba o una celda más a los lados.
                    Vector2 end = World(c, r);
                    if (dy < 0) end.y = floorY;
                    else if (dy > 0) end.y += cellHeight * 0.5f;
                    path.Add(end);
                    return;
                }
                Mirror m = MirrorAt(c, r);
                if (m == null) continue;
                path.Add(World(c, r));
                int ndx, ndy;
                if (m.slash) { ndx = dy; ndy = dx; }
                else { ndx = -dy; ndy = -dx; }
                dx = ndx; dy = ndy;
            }
        }

        private void DrawBeam()
        {
            int segments = Mathf.Max(0, path.Count - 1);
            while (beamCore.Count < segments)
            {
                beamGlow.Add(CodeSprites.Add(transform, CodeSprites.Glow, new Color(BeamColor.r, BeamColor.g, BeamColor.b, 0.5f), -3, Vector2.zero, Vector2.one, "RayoBrillo"));
                beamCore.Add(CodeSprites.Add(transform, CodeSprites.Square, Color.white, -2, Vector2.zero, Vector2.one, "Rayo"));
            }
            for (int i = 0; i < beamCore.Count; i++)
            {
                bool on = i < segments;
                beamCore[i].enabled = on;
                beamGlow[i].enabled = on;
                if (!on) continue;
                Vector2 a = path[i], b = path[i + 1], d = b - a;
                Quaternion rot = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                beamCore[i].transform.position = (a + b) * 0.5f;
                beamCore[i].transform.rotation = rot;
                beamCore[i].transform.localScale = new Vector3(d.magnitude + 0.05f, 0.1f, 1f);
                beamGlow[i].transform.position = (a + b) * 0.5f;
                beamGlow[i].transform.rotation = rot;
                beamGlow[i].transform.localScale = new Vector3(d.magnitude + 0.6f, 0.6f, 1f);
            }
            if (receptorCore != null) receptorCore.color = reached ? new Color(1f, 0.9f, 0.45f) : new Color(0.3f, 0.32f, 0.5f);
        }

        // ---------- Juego ----------

        private void Update()
        {
            float dt = Time.deltaTime;
            PlayerController player = PlayerController.Current;
            if (!said && player != null && Mathf.Abs(player.Position.x - World(columns / 2, 0).x) < cellWidth * columns * 0.5f + 5f)
            {
                said = true;
                if (!string.IsNullOrEmpty(intro)) GameplayEvents.RaiseMessage(intro);
            }

            // El rayo vibra un poco (está vivo) y los espejos giran suave hacia su nuevo ángulo.
            float wob = 1f + Mathf.Sin(Time.time * 22f) * 0.15f;
            for (int i = 0; i < beamCore.Count; i++)
                if (beamCore[i].enabled) beamCore[i].transform.localScale = new Vector3(beamCore[i].transform.localScale.x, 0.1f * wob, 1f);
            if (receptorGlow != null)
                receptorGlow.color = new Color(1f, 0.9f, 0.4f, reached ? 0.55f + Mathf.Sin(Time.time * 8f) * 0.15f : 0.15f);

            foreach (Mirror m in mirrors)
            {
                if (m.cooldown > 0f) m.cooldown -= dt;
                float target = m.slash ? 45f : -45f;
                m.angle = Mathf.MoveTowardsAngle(m.angle, target, 720f * dt);
                m.bar.localRotation = Quaternion.Euler(0f, 0f, m.angle);
                m.flash = Mathf.MoveTowards(m.flash, 0f, dt * 3f);
                m.glow.color = new Color(1f, 1f, 1f, 0.2f + m.flash * 0.6f);
                if (!solved && m.cooldown <= 0f) CheckShot(m);
            }

            if (solved) return;
            if (gateGlow != null) gateGlow.color = new Color(BeamColor.r, BeamColor.g, BeamColor.b, 0.3f + 0.25f * Mathf.Sin(Time.time * 4f));
            if (reached) Solve();
        }

        /// <summary>Si una cápsula tuya le pega al espejo, lo voltea (y la cápsula se queda ahí).</summary>
        private void CheckShot(Mirror m)
        {
            Vector2 at = m.bar.position;
            for (int i = Projectile.Flying.Count - 1; i >= 0; i--)
            {
                Projectile p = Projectile.Flying[i];
                if (p == null || p.SourceTeam != Team.Player || (p.Position - at).sqrMagnitude > 0.65f * 0.65f) continue;
                p.Consume();
                m.slash = !m.slash;
                m.cooldown = 0.25f;
                m.flash = 1f;
                ParticleFX.Electric(at, 8);
                Sfx.PlayAt(Sfx.LoadFirst("Secuencia_Nota_" + (mirrors.IndexOf(m) % 5), "Neurona_Carga"), at, CombatAudio.Effects * 0.8f, 0f);
                Trace();
                DrawBeam();
                return;
            }
        }

        private void Solve()
        {
            solved = true;
            Sfx.Effect("Secuencia_Correcta", 0.9f);
            GameplayEvents.RaiseMessage("¡La luz llegó a la neurona! La compuerta se abre.");
            if (path.Count > 0) ParticleFX.Sparkle(path[path.Count - 1], new Color(1f, 0.9f, 0.45f));
            if (gate != null)
            {
                ParticleFX.Play(ParticleFX.Kind.Burst, gate.transform.position + Vector3.up * 3f, BeamColor, 24);
                Destroy(gate);
            }
        }
    }
}
