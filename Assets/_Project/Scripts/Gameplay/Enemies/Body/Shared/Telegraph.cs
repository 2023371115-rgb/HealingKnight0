using HealingKnight.Gameplay.Level;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// AVISO de ataque (provisional): círculo en el piso, línea, columna o una marca con letra encima de alguien.
    /// Parpadea más rápido cuando está por pegar y se borra solo. Todos los ataques de estos enemigos avisan antes.
    /// </summary>
    public class Telegraph : MonoBehaviour
    {
        private SpriteRenderer[] parts;
        private float[] baseAlpha;
        private float life, total;
        private Transform follow;
        private Vector2 offset;

        public float Remaining => Mathf.Max(0f, total - life);

        private static Telegraph Make(string name, Vector2 at, float seconds)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            Telegraph t = go.AddComponent<Telegraph>();
            t.total = Mathf.Max(0.05f, seconds);
            return t;
        }

        private void Capture()
        {
            parts = GetComponentsInChildren<SpriteRenderer>(true);
            baseAlpha = new float[parts.Length];
            for (int i = 0; i < parts.Length; i++) baseAlpha[i] = parts[i].color.a;
        }

        /// <summary>Círculo (zona donde va a pegar).</summary>
        public static Telegraph Circle(Vector2 at, float radius, float seconds, Color color)
        {
            Telegraph t = Make("Aviso_Circulo", at, seconds);
            CodeSprites.Add(t.transform, CodeSprites.Glow, new Color(color.r, color.g, color.b, 0.28f), 60, Vector2.zero, Vector2.one * radius * 2.2f, "Zona");
            CodeSprites.Add(t.transform, CodeSprites.Ring, new Color(color.r, color.g, color.b, 0.9f), 61, Vector2.zero, Vector2.one * radius * 2f, "Borde");
            t.Capture();
            return t;
        }

        /// <summary>Línea (embestida, fimbria, rayo).</summary>
        public static Telegraph Line(Vector2 from, Vector2 to, float width, float seconds, Color color)
        {
            Vector2 mid = (from + to) * 0.5f;
            Telegraph t = Make("Aviso_Linea", mid, seconds);
            Vector2 d = to - from;
            SpriteRenderer r = CodeSprites.Add(t.transform, CodeSprites.Square, new Color(color.r, color.g, color.b, 0.55f), 60, Vector2.zero,
                new Vector2(Mathf.Max(0.1f, d.magnitude), width), "Linea");
            r.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            t.Capture();
            return t;
        }

        /// <summary>Columna vertical (descarga eléctrica, lluvia).</summary>
        public static Telegraph Column(float x, float bottomY, float height, float width, float seconds, Color color)
        {
            Telegraph t = Make("Aviso_Columna", new Vector2(x, bottomY + height * 0.5f), seconds);
            CodeSprites.Add(t.transform, CodeSprites.Square, new Color(color.r, color.g, color.b, 0.3f), 60, Vector2.zero, new Vector2(width, height), "Columna");
            CodeSprites.Add(t.transform, CodeSprites.Square, new Color(color.r, color.g, color.b, 0.9f), 61, new Vector2(0f, -height * 0.5f + 0.06f), new Vector2(width, 0.12f), "Base");
            t.Capture();
            return t;
        }

        /// <summary>Marca con letra que sigue a alguien ("!" ataque, "?" aviso oculto, "<>" controles...).</summary>
        public static Telegraph Mark(Transform target, Vector2 localOffset, float seconds, Color color, string glyph = "!")
        {
            Vector2 at = target != null ? (Vector2)target.position + localOffset : localOffset;
            Telegraph t = Make("Aviso_Marca", at, seconds);
            t.follow = target;
            t.offset = localOffset;
            CodeSprites.Add(t.transform, CodeSprites.Circle, new Color(0.1f, 0.05f, 0.1f, 0.95f), 62, Vector2.zero, Vector2.one * 0.62f, "Borde");
            CodeSprites.Add(t.transform, CodeSprites.Circle, color, 63, Vector2.zero, Vector2.one * 0.5f, "Disco");
            WorldText.Create(t.transform, glyph, Vector2.zero, new Vector2(0.8f, 0.5f), new Color(0.1f, 0.05f, 0.1f), 64, null, 3f);
            t.Capture();
            return t;
        }

        public void Cancel()
        {
            if (this != null) Destroy(gameObject);
        }

        private void Update()
        {
            life += Time.deltaTime;
            if (life >= total) { Destroy(gameObject); return; }
            if (follow != null) transform.position = (Vector2)follow.position + offset;
            float k = life / total;
            float blink = 0.55f + 0.45f * Mathf.Sin(life * Mathf.Lerp(8f, 30f, k));
            if (parts == null) return;
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == null) continue;
                Color c = parts[i].color;
                parts[i].color = new Color(c.r, c.g, c.b, baseAlpha[i] * blink);
            }
        }
    }
}
