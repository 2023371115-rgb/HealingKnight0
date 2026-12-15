using System.Collections.Generic;
using UnityEngine;

namespace HealingKnight.Gameplay.Effects
{
    /// <summary>
    /// RAYO de verdad (hecho en código): una línea en ZIGZAG de 'from' a 'to' que se vuelve a dibujar varias veces por
    /// segundo (cada vez con otros quiebres), con un núcleo blanco delgado, un resplandor de color alrededor y ramitas
    /// que salen hacia los lados. Así "tiembla" como un rayo real en lugar de ser un dibujo quieto.
    /// Se arma con SpriteRenderers (no necesita materiales especiales; funciona igual en Web).
    /// </summary>
    public class LightningBolt : MonoBehaviour
    {
        [SerializeField] private int segments = 9;
        [SerializeField] private int branches = 2;
        [SerializeField] private float jitter = 0.35f;
        [SerializeField] private float coreWidth = 0.09f;
        [SerializeField] private float glowWidth = 0.55f;
        [SerializeField] private float refresh = 0.05f;
        [SerializeField] private Color coreColor = new Color(1f, 1f, 1f, 1f);
        [SerializeField] private Color glowColor = new Color(0.45f, 0.85f, 1f, 0.55f);
        [SerializeField] private int sortingOrder = 30;

        private const int BranchSegments = 3;
        private readonly List<SpriteRenderer> cores = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> glows = new List<SpriteRenderer>();
        private Vector2 from, to;
        private float timer, alpha = 1f;
        private bool visible = true, built;

        /// <summary>Crea un rayo como hijo de 'parent' (en coordenadas del mundo).</summary>
        public static LightningBolt Create(Transform parent, Color glow, int order, int segmentCount = 9, int branchCount = 2,
            float jitterAmount = 0.35f, float glowSize = 0.55f, float coreSize = 0.09f)
        {
            var go = new GameObject("Rayo");
            if (parent != null) go.transform.SetParent(parent, false);
            var bolt = go.AddComponent<LightningBolt>();
            bolt.glowColor = glow;
            bolt.sortingOrder = order;
            bolt.segments = Mathf.Max(2, segmentCount);
            bolt.branches = Mathf.Max(0, branchCount);
            bolt.jitter = jitterAmount;
            bolt.glowWidth = glowSize;
            bolt.coreWidth = coreSize;
            bolt.Build();
            return bolt;
        }

        public void SetEnds(Vector2 start, Vector2 end)
        {
            from = start;
            to = end;
        }

        public void Show(bool on)
        {
            if (visible == on) return;
            visible = on;
            if (!built) Build();
            foreach (SpriteRenderer r in cores) if (r != null) r.enabled = on;
            foreach (SpriteRenderer r in glows) if (r != null) r.enabled = on;
            if (on) Regenerate();
        }

        /// <summary>0..1: para desvanecerlo (al apagarse o al cargar).</summary>
        public void SetAlpha(float a) => alpha = Mathf.Clamp01(a);

        public float Jitter { get => jitter; set => jitter = value; }

        private void Build()
        {
            if (built) return;
            built = true;
            int total = segments + branches * BranchSegments;
            for (int i = 0; i < total; i++)
            {
                glows.Add(Piece("Resplandor", CodeSpritesGlow(), glowColor, sortingOrder));
                cores.Add(Piece("Nucleo", CodeSpritesSquare(), coreColor, sortingOrder + 1));
            }
        }

        private SpriteRenderer Piece(string name, Sprite sprite, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.color = color;
            r.sortingOrder = order;
            return r;
        }

        // CodeSprites vive en HealingKnight.Gameplay (Level); se usa con su nombre completo para no mezclar espacios.
        private static Sprite CodeSpritesSquare() => HealingKnight.Gameplay.CodeSprites.Square;
        private static Sprite CodeSpritesGlow() => HealingKnight.Gameplay.CodeSprites.Glow;

        private void Update()
        {
            if (!visible) return;
            timer -= Time.deltaTime;
            if (timer <= 0f) Regenerate();
        }

        private readonly List<Vector2> points = new List<Vector2>();

        private void Regenerate()
        {
            if (!built) Build();
            timer = refresh * Random.Range(0.7f, 1.3f);
            Vector2 d = to - from;
            float length = d.magnitude;
            if (length < 0.01f) return;
            Vector2 normal = new Vector2(-d.y, d.x) / length;

            // Tronco: puntos a lo largo con desplazamiento al azar (más fuerte en medio, cero en las puntas).
            points.Clear();
            for (int i = 0; i <= segments; i++)
            {
                float k = (float)i / segments;
                float off = (i == 0 || i == segments) ? 0f : Random.Range(-jitter, jitter) * Mathf.Sin(k * Mathf.PI) * Mathf.Min(1f, length / 3f);
                points.Add(from + d * k + normal * off);
            }
            int used = 0;
            for (int i = 0; i < segments; i++) Place(used++, points[i], points[i + 1], 1f);

            // Ramitas: salen de un punto del tronco hacia un lado y se adelgazan.
            for (int b = 0; b < branches; b++)
            {
                Vector2 start = points[Random.Range(1, Mathf.Max(2, segments - 1))];
                float side = Random.value < 0.5f ? -1f : 1f;
                Vector2 dir = (d / length * 0.6f + normal * side * 0.8f).normalized;
                float step = Mathf.Max(0.15f, length / segments * 0.7f);
                Vector2 p = start;
                for (int s = 0; s < BranchSegments; s++)
                {
                    Vector2 next = p + dir * step + normal * Random.Range(-jitter, jitter) * 0.4f;
                    Place(used++, p, next, 1f - (s + 1f) / (BranchSegments + 1f));
                    p = next;
                }
            }
        }

        private void Place(int index, Vector2 a, Vector2 b, float strength)
        {
            if (index >= cores.Count) return;
            Vector2 mid = (a + b) * 0.5f;
            Vector2 d = b - a;
            float len = d.magnitude + 0.04f;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            Quaternion rot = Quaternion.Euler(0f, 0f, angle);
            float flicker = Random.Range(0.75f, 1f);

            Transform c = cores[index].transform;
            c.position = new Vector3(mid.x, mid.y, 0f);
            c.rotation = rot;
            c.localScale = new Vector3(len, coreWidth * Mathf.Lerp(0.5f, 1f, strength), 1f);
            Color cc = coreColor; cc.a *= alpha * flicker;
            cores[index].color = cc;

            Transform g = glows[index].transform;
            g.position = new Vector3(mid.x, mid.y, 0f);
            g.rotation = rot;
            g.localScale = new Vector3(len * 1.4f, glowWidth * Mathf.Lerp(0.5f, 1f, strength), 1f);
            Color gc = glowColor; gc.a *= alpha * flicker;
            glows[index].color = gc;
        }
    }
}
