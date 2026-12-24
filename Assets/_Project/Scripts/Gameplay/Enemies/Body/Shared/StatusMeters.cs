using System.Collections.Generic;
using HealingKnight.Gameplay.Level;
using TMPro;
using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>Un color por tipo de amenaza o estado (las barras e íconos de los indicadores).</summary>
    public static class StatusColors
    {
        public static readonly Color Armor = new Color(0.82f, 0.88f, 0.98f);
        public static readonly Color Irritation = new Color(1f, 0.42f, 0.62f);
        public static readonly Color Fusion = new Color(0.72f, 0.45f, 1f);
        public static readonly Color Latency = new Color(0.35f, 0.78f, 0.78f);
        public static readonly Color Infection = new Color(0.45f, 0.95f, 0.4f);
        public static readonly Color Toxin = new Color(1f, 0.6f, 0.15f);
        public static readonly Color Inflammation = new Color(1f, 0.32f, 0.25f);
        public static readonly Color Treatment = new Color(0.6f, 0.86f, 1f);
        public static readonly Color Warning = new Color(1f, 0.85f, 0.2f);
        public static readonly Color Vulnerable = new Color(1f, 1f, 0.55f);
        public static readonly Color Blocked = new Color(0.45f, 0.72f, 1f);
        public static readonly Color Contraindicated = new Color(1f, 0.15f, 0.2f);
    }

    /// <summary>
    /// INDICADORES provisionales encima de un enemigo: barritas apiladas (armadura, irritación, fusión, toxina,
    /// tratamiento...) e íconos con una letra (latente, bloqueado, vulnerable...). Solo se ven los que importan en ese
    /// momento (SetBar/SetIcon con visible=false los esconde) para no llenar la pantalla.
    /// </summary>
    public class StatusMeters : MonoBehaviour
    {
        private const float BarHeight = 0.1f, BarGap = 0.06f, IconSize = 0.36f;

        private sealed class Bar
        {
            public Transform root;
            public SpriteRenderer fill;
            public float value;
            public bool visible;
        }

        private sealed class Icon
        {
            public Transform root;
            public SpriteRenderer disc;
            public TextMeshPro label;
            public bool visible;
        }

        private readonly Dictionary<string, Bar> bars = new Dictionary<string, Bar>();
        private readonly List<string> barOrder = new List<string>();
        private readonly Dictionary<string, Icon> icons = new Dictionary<string, Icon>();
        private readonly List<string> iconOrder = new List<string>();
        private float width = 1.4f;

        public static StatusMeters Attach(Transform owner, float localY, float barWidth = 1.4f)
        {
            var go = new GameObject("Indicadores");
            go.transform.SetParent(owner, false);
            go.transform.localPosition = new Vector3(0f, localY, 0f);
            StatusMeters m = go.AddComponent<StatusMeters>();
            m.width = Mathf.Max(0.6f, barWidth);
            return m;
        }

        public bool BarVisible(string key) => bars.TryGetValue(key, out Bar b) && b.visible;
        public bool IconVisible(string key) => icons.TryGetValue(key, out Icon i) && i.visible;
        public float BarValue(string key) => bars.TryGetValue(key, out Bar b) ? b.value : 0f;

        public void SetBar(string key, float value01, Color color, bool visible)
        {
            if (!bars.TryGetValue(key, out Bar b))
            {
                if (!visible) return;
                b = new Bar { root = new GameObject("Barra_" + key).transform };
                b.root.SetParent(transform, false);
                CodeSprites.Add(b.root, CodeSprites.Square, new Color(0.1f, 0.05f, 0.1f, 0.9f), 45, Vector2.zero, new Vector2(width + 0.08f, BarHeight + 0.06f), "Fondo");
                b.fill = CodeSprites.Add(b.root, CodeSprites.Square, color, 46, Vector2.zero, new Vector2(width, BarHeight), "Relleno");
                bars[key] = b;
                barOrder.Add(key);
            }
            b.value = Mathf.Clamp01(value01);
            b.visible = visible;
            b.fill.color = color;
            b.root.gameObject.SetActive(visible);
        }

        public void SetIcon(string key, bool visible, Color color, string glyph)
        {
            if (!icons.TryGetValue(key, out Icon i))
            {
                if (!visible) return;
                i = new Icon { root = new GameObject("Icono_" + key).transform };
                i.root.SetParent(transform, false);
                CodeSprites.Add(i.root, CodeSprites.Circle, new Color(0.1f, 0.05f, 0.1f, 0.92f), 47, Vector2.zero, Vector2.one * IconSize * 1.18f, "Borde");
                i.disc = CodeSprites.Add(i.root, CodeSprites.Circle, color, 48, Vector2.zero, Vector2.one * IconSize, "Disco");
                i.label = WorldText.Create(i.root, glyph ?? "", Vector2.zero, new Vector2(IconSize * 1.6f, IconSize), new Color(0.1f, 0.05f, 0.1f), 49, null, 2.2f);
                icons[key] = i;
                iconOrder.Add(key);
            }
            i.visible = visible;
            i.disc.color = color;
            if (i.label != null && glyph != null && i.label.text != glyph) i.label.text = glyph;
            i.root.gameObject.SetActive(visible);
        }

        public void HideAll()
        {
            foreach (Bar b in bars.Values) { b.visible = false; b.root.gameObject.SetActive(false); }
            foreach (Icon i in icons.Values) { i.visible = false; i.root.gameObject.SetActive(false); }
        }

        private void LateUpdate()
        {
            // Las barras se apilan hacia arriba; los íconos van en fila encima.
            float y = 0f;
            foreach (string key in barOrder)
            {
                Bar b = bars[key];
                if (!b.visible) continue;
                b.root.localPosition = new Vector3(0f, y, 0f);
                float w = width * b.value;
                b.fill.transform.localScale = new Vector3(Mathf.Max(0.001f, w), BarHeight, 1f);
                b.fill.transform.localPosition = new Vector3(-width * 0.5f + w * 0.5f, 0f, 0f);
                y += BarHeight + BarGap;
            }
            int visibleIcons = 0;
            foreach (string key in iconOrder) if (icons[key].visible) visibleIcons++;
            float x = -(visibleIcons - 1) * IconSize * 0.6f;
            float iconY = y + IconSize * 0.6f;
            foreach (string key in iconOrder)
            {
                Icon i = icons[key];
                if (!i.visible) continue;
                i.root.localPosition = new Vector3(x, iconY + Mathf.Sin(Time.time * 5f + x) * 0.03f, 0f);
                x += IconSize * 1.2f;
            }
        }
    }
}
