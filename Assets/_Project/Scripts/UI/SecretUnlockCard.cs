using System.Collections.Generic;
using HealingKnight.Gameplay.Level;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HealingKnight.UI
{
    /// <summary>
    /// Tarjeta "¡NUEVO NIVEL SECRETO DESBLOQUEADO!" (GameplayEvents.SecretUnlocked): sale rebotando arriba del centro
    /// con la imagen del mundo secreto, su nombre y "Disponible en el menú de selección de niveles"; se queda unos
    /// segundos para leerla y se desvanece. El juego NO se pausa. Si llegan dos seguidas, se muestran en fila.
    /// Si el nivel no tiene imagen, dibuja una figura sencilla (círculo con "?").
    /// </summary>
    public class SecretUnlockCard : MonoBehaviour
    {
        private const float Width = 980f, Height = 360f, InTime = 0.4f, HoldTime = 5.5f, OutTime = 0.5f;
        private static readonly Color CardColor = new Color(0.2f, 0.08f, 0.24f, 0.97f);

        private RectTransform root, pictureBox;
        private CanvasGroup group;
        private TextMeshProUGUI nameText;
        private Image glow;
        private readonly List<Image> twinkles = new List<Image>();
        private readonly Queue<(string name, Sprite picture)> queue = new Queue<(string, Sprite)>();
        private float time = -1f, baseScale = 1f;

        public static SecretUnlockCard Create(Transform canvas)
        {
            var go = new GameObject("NivelSecretoDesbloqueado", typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            SecretUnlockCard card = go.AddComponent<SecretUnlockCard>();
            card.Build();
            return card;
        }

        public void SetBaseScale(float scale) => baseScale = scale;

        private void OnEnable() => GameplayEvents.SecretUnlocked += Show;
        private void OnDisable()
        {
            GameplayEvents.SecretUnlocked -= Show;
            ScreenRegions.Clear(this);
        }

        public void Show(string levelName, Sprite picture)
        {
            queue.Enqueue((levelName, picture));
            if (time < 0f) Next();
        }

        private void Build()
        {
            root = (RectTransform)transform;
            UIFactory.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(Width, Height));
            group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            glow = CartoonUI.Image(root, "Luz", CartoonUI.Glow, new Color(1f, 0.85f, 0.35f, 0.4f));
            UIFactory.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width * 1.45f, Height * 2f));

            Image card = CartoonUI.Blob(root, "Tarjeta", CardColor, new Vector2(Width, Height - 30f), 8f, 1.1f);
            UIFactory.Place((RectTransform)card.transform.parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(Width, Height - 30f));

            // Cinta del título (arriba, encimada en el borde).
            Image ribbon = CartoonUI.Blob(root, "Cinta", CartoonUI.Red, new Vector2(Width - 60f, 78f), 6f, 0.8f);
            UIFactory.Place((RectTransform)ribbon.transform.parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(Width - 60f, 78f));
            TextMeshProUGUI title = CartoonUI.Text(ribbon.transform, "¡NUEVO NIVEL SECRETO DESBLOQUEADO!", 38f, CartoonUI.Yellow, true, TextAlignmentOptions.Center, 0.24f);
            title.enableAutoSizing = true;
            title.fontSizeMin = 22f;
            title.fontSizeMax = 38f;
            UIFactory.Stretch(title.rectTransform, 6f);

            // Imagen del mundo (cuadro redondeado a la izquierda).
            var box = new GameObject("Imagen", typeof(RectTransform));
            box.transform.SetParent(card.transform, false);
            pictureBox = UIFactory.Rect(box);
            UIFactory.Place(pictureBox, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, -18f), new Vector2(300f, 200f));

            for (int i = 0; i < 6; i++)
            {
                Image star = CartoonUI.Image(pictureBox, "Destello", CartoonUI.Glow, new Color(1f, 0.95f, 0.6f, 0.9f));
                float a = i / 6f * Mathf.PI * 2f;
                UIFactory.Place(star.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(Mathf.Cos(a) * 170f, Mathf.Sin(a) * 120f), new Vector2(34f, 34f));
                twinkles.Add(star);
            }

            // Nombre del nivel y el texto de apoyo (a la derecha).
            nameText = CartoonUI.Text(card.transform, "", 50f, CartoonUI.Cream, true, TextAlignmentOptions.MidlineLeft, 0.2f);
            nameText.enableAutoSizing = true;
            nameText.fontSizeMin = 28f;
            nameText.fontSizeMax = 50f;
            UIFactory.Place(nameText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(370f, 22f), new Vector2(Width - 410f, 90f));
            TextMeshProUGUI sub = CartoonUI.Text(card.transform, "Disponible en el menú de selección de niveles", 26f, CartoonUI.Sky, false, TextAlignmentOptions.MidlineLeft, 0f);
            sub.textWrappingMode = TextWrappingModes.Normal;
            UIFactory.Place(sub.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(370f, -58f), new Vector2(Width - 410f, 70f));

            gameObject.SetActive(true);
            group.alpha = 0f;
            root.localScale = Vector3.zero;
        }

        private void Next()
        {
            if (queue.Count == 0) { time = -1f; ScreenRegions.Clear(this); return; }
            (string levelName, Sprite picture) = queue.Dequeue();
            nameText.text = string.IsNullOrEmpty(levelName) ? "Nivel secreto" : levelName;
            SetPicture(picture);
            time = 0f;
        }

        private void SetPicture(Sprite picture)
        {
            for (int i = pictureBox.childCount - 1; i >= 0; i--)
            {
                Transform child = pictureBox.GetChild(i);
                if (child.name == "Destello") continue;
                Destroy(child.gameObject);
            }
            var frame = new GameObject("Marco", typeof(RectTransform));
            frame.transform.SetParent(pictureBox, false);
            frame.transform.SetAsFirstSibling();
            UIFactory.Stretch(UIFactory.Rect(frame));
            Image line = CartoonUI.Image(frame.transform, "Contorno", CartoonUI.Rounded, CartoonUI.Outline, true, 0.6f);
            UIFactory.Stretch(line.rectTransform);
            Image mask = CartoonUI.Image(frame.transform, "Mascara", CartoonUI.Rounded, new Color(0.32f, 0.16f, 0.36f), true, 0.5f);
            UIFactory.Stretch(mask.rectTransform, 6f);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            if (picture != null)
            {
                CartoonUI.Cover(mask.transform, picture, new Vector2(288f, 188f));
                return;
            }
            // Sin imagen: figura provisional (círculo con "?").
            Image disc = CartoonUI.Image(mask.transform, "Figura", CartoonUI.Circle, CartoonUI.Pink);
            UIFactory.Place(disc.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 150f));
            TextMeshProUGUI q = CartoonUI.Text(disc.transform, "?", 110f, CartoonUI.Cream, true, TextAlignmentOptions.Center, 0.25f);
            UIFactory.Stretch(q.rectTransform);
        }

        private void Update()
        {
            if (time < 0f) return;
            float dt = Time.unscaledDeltaTime;
            time += dt;
            float total = InTime + HoldTime + OutTime;
            float s, a;
            if (time < InTime)
            {
                float k = time / InTime;
                s = EaseOutBack(k);
                a = Mathf.Clamp01(k * 2f);
            }
            else if (time < InTime + HoldTime)
            {
                s = 1f + Mathf.Sin((time - InTime) * 3f) * 0.012f;
                a = 1f;
            }
            else
            {
                float k = Mathf.Clamp01((time - InTime - HoldTime) / OutTime);
                s = 1f + k * 0.06f;
                a = 1f - k;
            }
            root.localScale = Vector3.one * (s * baseScale);
            group.alpha = a;
            if (glow != null) glow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, time * 25f);
            for (int i = 0; i < twinkles.Count; i++)
            {
                float tw = 0.5f + 0.5f * Mathf.Sin(time * 6f + i * 1.7f);
                twinkles[i].color = new Color(1f, 0.95f, 0.6f, 0.25f + 0.7f * tw);
                twinkles[i].rectTransform.localScale = Vector3.one * (0.6f + 0.6f * tw);
            }
            if (time >= total) Next();
        }

        private void LateUpdate()
        {
            if (time >= 0f && group.alpha > 0.05f) ScreenRegions.SetScreen(this, root, 8f);
            else ScreenRegions.Clear(this);
        }

        private static float EaseOutBack(float k)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float x = k - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }
    }
}
