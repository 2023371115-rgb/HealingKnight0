using HealingKnight.Gameplay.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace HealingKnight.UI
{
    /// <summary>
    /// Íconos del HUD (Art/UI/Resources/HUD). Para cambiar uno, reemplaza su PNG con el mismo nombre. Si alguno no
    /// está, el HUD dibuja una figura de repuesto (círculo de color), así nunca queda un hueco.
    /// </summary>
    public static class HudArt
    {
        public static Sprite Heart => WeaponArt.Load("HUD/Icono_Corazon");
        public static Sprite Shield => WeaponArt.Load("HUD/Icono_Escudo");
        public static Sprite Star => WeaponArt.Load("HUD/Icono_Estrella");
        public static Sprite Brain => WeaponArt.Load("HUD/Icono_Cerebro");
        public static Sprite Clock => WeaponArt.Load("HUD/Icono_Reloj");
        public static Sprite Boss => WeaponArt.Load("HUD/Icono_Jefe");
        /// <summary>La cabeza del caballero (recortada de su dibujo) y la capa que se pinta del color del medicamento.</summary>
        public static Sprite Knight => WeaponArt.Load("HUD/Retrato_Caballero");
        public static Sprite KnightColor => WeaponArt.Load("HUD/Retrato_Caballero_Color");

        /// <summary>Las piezas de un medallón (para cambiarles el color o el dibujo).</summary>
        public struct Medallion
        {
            public RectTransform root;
            public Image ring, face, picture, overlay;
        }

        /// <summary>
        /// MEDALLÓN redondo (retrato del caballero, cara del jefe): sombra, contorno grueso, aro de color, cara oscura
        /// que recorta el dibujo en círculo y un brillo arriba. 'picture' se pone después con su tamaño.
        /// </summary>
        public static Medallion MakeMedallion(Transform parent, string name, float d, Color ring, Color face)
        {
            var m = new Medallion();
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            m.root = (RectTransform)go.transform;
            m.root.sizeDelta = new Vector2(d, d);
            Image sh = CartoonUI.Image(m.root, "Sombra", CartoonUI.Circle, new Color(0f, 0f, 0f, 0.35f));
            UIFactory.Stretch(sh.rectTransform);
            sh.rectTransform.anchoredPosition = new Vector2(4f, -8f);
            Image line = CartoonUI.Image(m.root, "Contorno", CartoonUI.Circle, CartoonUI.Outline);
            UIFactory.Stretch(line.rectTransform);
            m.ring = CartoonUI.Image(m.root, "Aro", CartoonUI.Circle, ring);
            UIFactory.Stretch(m.ring.rectTransform, d * 0.055f);
            Image inner = CartoonUI.Image(m.root, "Borde", CartoonUI.Circle, CartoonUI.Outline);
            UIFactory.Stretch(inner.rectTransform, d * 0.13f);
            m.face = CartoonUI.Image(m.root, "Cara", CartoonUI.Circle, face);
            UIFactory.Stretch(m.face.rectTransform, d * 0.165f);
            m.face.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            m.picture = CartoonUI.Image(m.face.transform, "Dibujo", null, Color.white);
            m.picture.preserveAspect = true;
            m.picture.enabled = false;
            m.overlay = CartoonUI.Image(m.face.transform, "Color", null, Color.white);
            m.overlay.preserveAspect = true;
            m.overlay.enabled = false;
            Image shine = CartoonUI.Image(m.root, "Brillo", CartoonUI.Circle, new Color(1f, 1f, 1f, 0.4f));
            UIFactory.Place(shine.rectTransform, new Vector2(0.3f, 0.78f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(d * 0.26f, d * 0.12f));
            shine.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 35f);
            return m;
        }

        /// <summary>Un ícono (o un círculo del color 'fallback' si falta el dibujo). Centrado en 'pos', de 'size' px.</summary>
        public static UnityEngine.UI.Image Icon(Transform parent, string name, Sprite sprite, Color fallback, Vector2 anchor, Vector2 pos, float size)
        {
            UnityEngine.UI.Image img = sprite != null
                ? CartoonUI.Image(parent, name, sprite, Color.white)
                : CartoonUI.Image(parent, name, CartoonUI.Circle, fallback);
            img.preserveAspect = true;
            UIFactory.Place(img.rectTransform, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            return img;
        }
    }
}
