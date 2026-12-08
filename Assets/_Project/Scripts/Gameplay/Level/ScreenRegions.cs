using System.Collections.Generic;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// QUÉ PARTE DE LA PANTALLA YA ESTÁ OCUPADA, para que los textos no se encimen. Lo fijo de la pantalla (el panel de
    /// vida, el nombre del nivel, el globo de NODO, el aviso del bestiario, la barra del jefe, el cuadro de diálogo, los
    /// medidores...) aparta su rectángulo mientras se ve. Los globos de los personajes y los letreros grandes
    /// (SpeedBanner) buscan el lugar libre más cercano a donde querían ir (primero arriba o abajo, luego a los lados).
    /// Todo en coordenadas de viewport: (0, 0) abajo a la izquierda y (1, 1) arriba a la derecha.
    /// Preferencia ('order'): lo que tiene el número más chico no se mueve por lo que tiene uno más grande.
    /// Fixed (0) = HUD, NODO y medidores; Banner (500) = letreros grandes; Bubble (1000+) = globos (el más viejo manda).
    /// </summary>
    public static class ScreenRegions
    {
        public const int Fixed = 0, Banner = 500, Bubble = 1000;

        private struct Entry
        {
            public Rect rect;
            public int order;
            public int frame;
        }

        private static readonly Dictionary<object, Entry> entries = new Dictionary<object, Entry>();
        private static readonly List<object> stale = new List<object>();
        private static readonly List<Rect> blockers = new List<Rect>();
        private static readonly List<Rect> candidates = new List<Rect>();
        private static readonly Vector3[] corners = new Vector3[4];
        private static int nextBubble = Bubble;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            entries.Clear();
            nextBubble = Bubble;
        }

        /// <summary>Un número de preferencia nuevo para un globo (los que salieron antes mandan).</summary>
        public static int NextBubbleOrder() => nextBubble++;

        public static void Set(object owner, Rect viewport, int order)
        {
            if (owner != null) entries[owner] = new Entry { rect = viewport, order = order, frame = Time.frameCount };
        }

        public static void Clear(object owner)
        {
            if (owner != null) entries.Remove(owner);
        }

        /// <summary>Aparta lo que ocupa algo de una UI de pantalla (Canvas en Screen Space - Overlay). Inactivo = libre.</summary>
        public static void SetScreen(object owner, RectTransform rt, float padPixels = 0f, int order = Fixed)
        {
            if (rt == null || !rt.gameObject.activeInHierarchy) { Clear(owner); return; }
            rt.GetWorldCorners(corners);
            float w = Mathf.Max(1, Screen.width), h = Mathf.Max(1, Screen.height);
            Set(owner, Rect.MinMaxRect((corners[0].x - padPixels) / w, (corners[0].y - padPixels) / h,
                (corners[2].x + padPixels) / w, (corners[2].y + padPixels) / h), order);
        }

        /// <summary>Aparta un rectángulo del mundo (lo pasa a la pantalla con la cámara principal).</summary>
        public static void SetWorld(object owner, Rect world, int order = Fixed)
        {
            Camera cam = Camera.main;
            if (cam == null) { Clear(owner); return; }
            Set(owner, WorldToViewport(cam, world), order);
        }

        /// <summary>Aparta algo pegado a la cámara (medidores): centro y tamaño en unidades, en el espacio de la cámara.</summary>
        public static void SetCameraLocal(object owner, Camera cam, Vector2 localCenter, Vector2 size, int order = Fixed)
        {
            if (cam == null) { Clear(owner); return; }
            float w = cam.orthographicSize * cam.aspect * 2f, h = cam.orthographicSize * 2f;
            Set(owner, new Rect(0.5f + (localCenter.x - size.x * 0.5f) / w, 0.5f + (localCenter.y - size.y * 0.5f) / h, size.x / w, size.y / h), order);
        }

        public static Rect WorldToViewport(Camera cam, Rect world)
        {
            Vector3 a = cam.WorldToViewportPoint(new Vector3(world.xMin, world.yMin, 0f));
            Vector3 b = cam.WorldToViewportPoint(new Vector3(world.xMax, world.yMax, 0f));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        /// <summary>
        /// Dónde poner 'rect' para no taparse con lo apartado que tiene preferencia (order más chico): el lugar libre
        /// más cercano dentro de 'bounds' (moverse a los lados cuesta un poco más que arriba o abajo). Si no hay
        /// ninguno libre, el que menos se encima.
        /// </summary>
        public static Rect Avoid(Rect rect, int order, object self, Rect bounds, float gap = 0.008f)
        {
            Prune();
            blockers.Clear();
            foreach (KeyValuePair<object, Entry> e in entries)
                if (e.Key != self && e.Value.order < order && e.Value.rect.width > 0f && e.Value.rect.height > 0f)
                    blockers.Add(e.Value.rect);
            Rect start = Fit(rect, bounds);
            if (blockers.Count == 0 || Overlap(start, gap) <= 0f) return start;

            // Candidatos: pegado a cada lado de lo que estorba, y una segunda vuelta desde esos.
            candidates.Clear();
            candidates.Add(start);
            for (int pass = 0, from = 0; pass < 2; pass++)
            {
                int to = candidates.Count;
                for (int i = from; i < to; i++)
                {
                    Rect c = candidates[i];
                    foreach (Rect b in blockers)
                    {
                        if (!Touches(c, b, gap)) continue;
                        candidates.Add(Fit(new Rect(c.x, b.yMin - gap - c.height, c.width, c.height), bounds));   // abajo
                        candidates.Add(Fit(new Rect(c.x, b.yMax + gap, c.width, c.height), bounds));              // arriba
                        candidates.Add(Fit(new Rect(b.xMin - gap - c.width, c.y, c.width, c.height), bounds));    // izquierda
                        candidates.Add(Fit(new Rect(b.xMax + gap, c.y, c.width, c.height), bounds));              // derecha
                    }
                }
                from = to;
            }

            Rect best = start;
            float bestScore = float.MaxValue;
            foreach (Rect c in candidates)
            {
                float overlap = Overlap(c, gap);
                float move = Mathf.Abs(c.y - start.y) + Mathf.Abs(c.x - start.x) * 1.6f;
                float score = overlap * 1000f + move;   // primero que no se encime; luego, que se mueva poquito
                if (score < bestScore) { bestScore = score; best = c; }
            }
            return best;
        }

        private static Rect Fit(Rect r, Rect bounds)
        {
            float x = Mathf.Clamp(r.x, bounds.xMin, Mathf.Max(bounds.xMin, bounds.xMax - r.width));
            float y = Mathf.Clamp(r.y, bounds.yMin, Mathf.Max(bounds.yMin, bounds.yMax - r.height));
            return new Rect(x, y, r.width, r.height);
        }

        private static bool Touches(Rect a, Rect b, float gap) =>
            a.xMin < b.xMax + gap && a.xMax > b.xMin - gap && a.yMin < b.yMax + gap && a.yMax > b.yMin - gap;

        /// <summary>Cuánto se encima 'r' con lo que estorba (área, en viewport).</summary>
        private static float Overlap(Rect r, float gap)
        {
            float total = 0f;
            foreach (Rect b in blockers)
            {
                float w = Mathf.Min(r.xMax, b.xMax + gap) - Mathf.Max(r.xMin, b.xMin - gap);
                float h = Mathf.Min(r.yMax, b.yMax + gap) - Mathf.Max(r.yMin, b.yMin - gap);
                if (w > 0f && h > 0f) total += w * h;
            }
            return total;
        }

        /// <summary>Lo que dejó de avisar hace unos cuadros (se destruyó sin limpiar) ya no cuenta.</summary>
        private static void Prune()
        {
            int now = Time.frameCount;
            stale.Clear();
            foreach (KeyValuePair<object, Entry> e in entries)
                if (now - e.Value.frame > 3 || (e.Key is Object o && o == null)) stale.Add(e.Key);
            foreach (object k in stale) entries.Remove(k);
        }
    }
}
