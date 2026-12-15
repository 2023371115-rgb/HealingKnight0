using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// LA CARA DE UN JEFE para su barra de vida y sus diálogos. En orden:
    ///  1. Su IBossPortrait (Tenia, Reina, Rabia, Bezoar, Rinovirus... los que eligen su cara a propósito).
    ///  2. La pose Normal de su BossPoses (Cálculo, Proteus, Epstein-Barr, T. cruzi, Ateroma, Plasmodium, Gran Trombo).
    ///  3. Su SpriteRenderer "Dibujo" (aunque esté apagado: jefes escondidos en un quiste o bajo tierra).
    ///  4. El dibujo más grande que sea arte de verdad (no una figura de código de 64 px o menos).
    /// </summary>
    public static class BossFace
    {
        public static Sprite Of(Transform root)
        {
            if (root == null) return null;
            IBossPortrait own = root.GetComponentInParent<IBossPortrait>();
            if (own == null) own = root.GetComponentInChildren<IBossPortrait>(true);
            if (own != null && own.Portrait != null) return own.Portrait;

            BossPoses poses = root.GetComponentInChildren<BossPoses>(true);
            if (poses != null && poses.Face != null) return poses.Face;

            SpriteRenderer[] all = root.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (SpriteRenderer r in all)
                if (r != null && r.sprite != null && r.gameObject.name == "Dibujo" && IsArt(r.sprite)) return r.sprite;

            Sprite best = null;
            float bestArea = 0f;
            bool bestVisible = false;
            foreach (SpriteRenderer r in all)
            {
                if (r == null || r.sprite == null || !IsArt(r.sprite)) continue;
                bool visible = r.enabled && r.gameObject.activeInHierarchy;
                Vector3 size = r.sprite.bounds.size;
                Vector3 scale = r.transform.lossyScale;
                float area = Mathf.Abs(size.x * scale.x * size.y * scale.y);
                // Primero lo que se ve; entre iguales, lo más grande.
                if ((visible && !bestVisible) || (visible == bestVisible && area > bestArea))
                {
                    best = r.sprite;
                    bestArea = area;
                    bestVisible = visible;
                }
            }
            return best;
        }

        /// <summary>¿Es un dibujo de verdad? (las figuras de código miden 64 px o menos).</summary>
        public static bool IsArt(Sprite s)
        {
            Texture2D t = s != null ? s.texture : null;
            return t != null && t.width >= 96 && t.height >= 96;
        }
    }
}
