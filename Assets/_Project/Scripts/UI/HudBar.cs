using UnityEngine;
using UnityEngine.UI;

namespace HealingKnight.UI
{
    /// <summary>
    /// BARRA DEL HUD (vida, escudo, cerebro, jefe) con el estilo del juego: contorno grueso, canal oscuro y relleno con
    /// brillo arriba y sombra abajo. Al bajar deja un RASTRO claro donde estaba (se ve cuánto te quitaron) que baja
    /// después de un momento, destella y tiembla; al subir destella del color de la curación. Con poca vida late.
    /// Todo con tiempo real (sigue animándose en pausa y en los diálogos).
    /// </summary>
    public class HudBar : MonoBehaviour
    {
        private const float TrailWait = 0.45f, TrailSpeed = 0.8f, FallSpeed = 6f, RiseSpeed = 1.4f;

        private RectTransform shaker, area;
        private Image fill, trail, flashImage, shine, band;
        private RectTransform[] ticks;
        private Color color, flashColor = Color.white;
        private float target = 1f, shown = 1f, trailValue = 1f, trailDelay, flash, shake, lowBelow = -1f, pulse;
        private bool dirty = true;   // un cuadro más después de dejar de latir (para regresar a su color)

        public float Shown => shown;
        public float Target => target;
        /// <summary>Por si alguien quiere colgar cosas sobre el área del relleno (marcas de fase).</summary>
        public RectTransform Area => area;

        /// <summary>
        /// Barra de 'size' px (el contorno va por dentro de ese tamaño). 'ticks' = cuántas rayitas la dividen
        /// (0 = ninguna). 'trailColor' = el color del rastro de daño.
        /// </summary>
        public static HudBar Create(Transform parent, string name, Color color, Vector2 size, float outline = 6f, int ticks = 0, Color? trailColor = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform root = (RectTransform)go.transform;
            root.sizeDelta = size;
            HudBar bar = go.AddComponent<HudBar>();
            bar.Build(root, color, size, outline, ticks, trailColor ?? new Color(1f, 0.94f, 0.74f, 1f));
            return bar;
        }

        private void Build(RectTransform root, Color c, Vector2 size, float outline, int tickCount, Color trailColor)
        {
            color = c;
            float h = size.y;
            var sh = new GameObject("Cuerpo", typeof(RectTransform));
            sh.transform.SetParent(root, false);
            shaker = UIFactory.Stretch((RectTransform)sh.transform);

            Image shadow = CartoonUI.Image(shaker, "Sombra", CartoonUI.Rounded, new Color(0f, 0f, 0f, 0.35f), true, Corner(h));
            UIFactory.Stretch(shadow.rectTransform);
            shadow.rectTransform.offsetMin += new Vector2(3f, -6f);
            shadow.rectTransform.offsetMax += new Vector2(3f, -6f);
            Image line = CartoonUI.Image(shaker, "Contorno", CartoonUI.Rounded, CartoonUI.Outline, true, Corner(h));
            UIFactory.Stretch(line.rectTransform);
            Image trough = CartoonUI.Image(shaker, "Canal", CartoonUI.Rounded, new Color(0.13f, 0.07f, 0.12f, 1f), true, Corner(h - 2f * outline));
            UIFactory.Stretch(trough.rectTransform, outline);

            float inset = Mathf.Max(2f, outline * 0.45f);
            float ih = h - 2f * (outline + inset);
            var a = new GameObject("Area", typeof(RectTransform));
            a.transform.SetParent(trough.transform, false);
            area = UIFactory.Stretch((RectTransform)a.transform, inset);

            trail = CartoonUI.Image(area, "Rastro", CartoonUI.Rounded, trailColor, true, Corner(ih));
            fill = CartoonUI.Image(area, "Relleno", CartoonUI.Rounded, c, true, Corner(ih));
            band = CartoonUI.Image(fill.transform, "Sombra", CartoonUI.Rounded, Shade(c), true, Corner(ih) * 0.6f);
            Anchor(band.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.36f), new Vector2(0f, 0f), new Vector2(0f, 0f));
            shine = CartoonUI.Image(fill.transform, "Brillo", CartoonUI.Rounded, new Color(1f, 1f, 1f, 0.38f), true, Corner(ih) * 0.4f);
            Anchor(shine.rectTransform, new Vector2(0f, 0.56f), new Vector2(1f, 0.86f), new Vector2(Mathf.Min(8f, ih * 0.4f), 0f), new Vector2(-Mathf.Min(8f, ih * 0.4f), 0f));

            ticks = new RectTransform[Mathf.Max(0, tickCount - 1)];
            for (int i = 0; i < ticks.Length; i++)
            {
                Image t = UIFactory.Panel(area, "Raya" + (i + 1), new Color(0.13f, 0.07f, 0.12f, 0.45f));
                t.raycastTarget = false;
                RectTransform tr = t.rectTransform;
                float x = (i + 1f) / tickCount;
                Anchor(tr, new Vector2(x, 0.12f), new Vector2(x, 0.88f), new Vector2(-1.5f, 0f), new Vector2(1.5f, 0f));
                ticks[i] = tr;
            }

            flashImage = CartoonUI.Image(area, "Destello", CartoonUI.Rounded, new Color(1f, 1f, 1f, 0f), true, Corner(ih));
            UIFactory.Stretch(flashImage.rectTransform);
            // Brillo de vidrio sobre todo el canal (se ve "de juguete").
            Image gloss = CartoonUI.Image(trough.transform, "Vidrio", CartoonUI.Rounded, new Color(1f, 1f, 1f, 0.1f), true, Corner(ih) * 0.4f);
            Anchor(gloss.rectTransform, new Vector2(0f, 0.6f), new Vector2(1f, 0.92f), new Vector2(inset + 6f, 0f), new Vector2(-inset - 6f, 0f));
            Apply();
        }

        private static float Corner(float height) => Mathf.Max(0.05f, height * 0.5f / 48f);   // esquinas = media altura (píldora)

        private static Color Shade(Color c) => new Color(c.r * 0.72f, c.g * 0.62f, Mathf.Min(1f, c.b * 0.8f + 0.08f), 1f);

        private static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.offsetMin = offMin;
            rt.offsetMax = offMax;
        }

        public void SetValue(float value01, bool instant = false)
        {
            float v = Mathf.Clamp01(value01);
            if (instant)
            {
                target = shown = trailValue = v;
                Apply();
                return;
            }
            if (v < target - 0.0001f)
            {
                // Bajó: rastro, destello blanco y temblor (más fuerte si fue un golpe grande).
                float hit = target - v;
                if (trailDelay <= 0f || trailValue < shown) trailValue = Mathf.Max(trailValue, shown);
                trailDelay = TrailWait;
                flashColor = Color.white;
                flash = Mathf.Max(flash, 0.75f);
                shake = Mathf.Max(shake, Mathf.Clamp(hit * 40f, 2f, 8f));
            }
            else if (v > target + 0.0001f)
            {
                flashColor = new Color(0.75f, 1f, 0.8f, 1f);
                flash = Mathf.Max(flash, 0.6f);
            }
            target = v;
        }

        public void SetColor(Color c)
        {
            color = c;
            dirty = true;
            if (fill != null) fill.color = c;
            if (band != null) band.color = Shade(c);
        }

        /// <summary>Por debajo de 'threshold' (0..1) la barra late (vida baja). -1 = nunca.</summary>
        public void SetLowWarning(float threshold) => lowBelow = threshold;

        /// <summary>Un destello a mano (p. ej. al curarse o al romperse el escudo).</summary>
        public void Flash(Color c, float amount = 0.8f)
        {
            flashColor = c;
            flash = Mathf.Max(flash, amount);
        }

        public void Shake(float pixels) => shake = Mathf.Max(shake, pixels);

        /// <summary>Muestra 'v' sin destellos ni rastro (las barras que se llenan al aparecer el jefe).</summary>
        public void Show(float v)
        {
            target = shown = trailValue = Mathf.Clamp01(v);
            trailDelay = 0f;
            Apply();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool low = lowBelow > 0f && target > 0f && target <= lowBelow;
            // Quieta (nada que animar): no se toca la UI, así el Canvas no se vuelve a armar en cada cuadro.
            if (!low && shown == target && trailValue <= shown && flash <= 0f && shake <= 0f && trailDelay <= 0f && !dirty) return;
            dirty = false;
            shown = shown > target
                ? Mathf.MoveTowards(shown, target, dt * FallSpeed)
                : Mathf.MoveTowards(shown, target, dt * RiseSpeed);
            if (trailDelay > 0f) trailDelay -= dt;
            else trailValue = Mathf.MoveTowards(trailValue, shown, dt * TrailSpeed);
            if (trailValue < shown) trailValue = shown;
            flash = Mathf.MoveTowards(flash, 0f, dt * 3.5f);
            shake = Mathf.MoveTowards(shake, 0f, dt * 30f);
            pulse += dt;
            Apply();
        }

        private void Apply()
        {
            if (fill == null) return;
            SetWidth(fill.rectTransform, shown);
            SetWidth(trail.rectTransform, trailValue);
            trail.enabled = trailValue > shown + 0.002f;
            fill.enabled = shown > 0.002f;

            bool low = lowBelow > 0f && target > 0f && target <= lowBelow;
            if (low) dirty = true;
            float beat = low ? Mathf.Pow(Mathf.Abs(Mathf.Sin(pulse * 5f)), 3f) : 0f;
            fill.color = Color.Lerp(color, Color.Lerp(color, new Color(1f, 0.92f, 0.8f), 0.4f), beat);   // late (sin perder su color)
            Color f = flashColor; f.a = flash;
            flashImage.color = f;
            SetWidth(flashImage.rectTransform, Mathf.Max(shown, trailValue));
            flashImage.enabled = flash > 0.01f;
            if (shaker != null)
                shaker.anchoredPosition = shake > 0.05f ? new Vector2(Mathf.Sin(Time.unscaledTime * 70f) * shake, Mathf.Cos(Time.unscaledTime * 53f) * shake * 0.5f) : Vector2.zero;
        }

        private static void SetWidth(RectTransform rt, float v)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(Mathf.Clamp01(v), 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
