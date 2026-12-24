using HealingKnight.Gameplay.Enemies;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HealingKnight.UI
{
    /// <summary>
    /// BARRA DEL JEFE (abajo al centro): medallón con la cara del jefe (su propio dibujo; si no tiene, un germen con
    /// corona), placa roja con su nombre (y su fase o su resistencia, con color) y una barra gruesa con rastro de daño.
    ///  - Al empezar la pelea sube rebotando y la barra se LLENA de golpe (como en los juegos de antes).
    ///  - Cada golpe la hace destellar y temblar; con menos de una cuarta parte late y el medallón tiembla.
    ///  - Si el jefe tiene un piso de vida en esta fase (HealthFloor01, p. ej. el Homúnculo), sale una marca ahí.
    ///  - Al vencerlo destella y se va hacia abajo.
    /// </summary>
    public class BossBar : MonoBehaviour
    {
        private const float Width = 1160f, Height = 124f, Bottom = 92f, BarHeight = 52f, Medal = 124f, BarY = 10f;
        private static readonly Color BarColor = new Color(0.98f, 0.45f, 0.18f);

        private RectTransform root, plate, medalRoot, floorMark;
        private HudBar bar;
        private Image plateFill, picture;
        private TextMeshProUGUI nameText;
        private EnemyHealth boss;
        private IBossMeter meter;
        private HudBar meterBar;
        private TextMeshProUGUI meterText;
        private RectTransform meterRoot;
        private float intro = -1f, outro = -1f, shake, lastHealth = 1f;
        private bool showing;

        public RectTransform Root => root;
        public bool Showing => showing;

        public static BossBar Create(Transform canvas)
        {
            var go = new GameObject("BossPanel", typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            BossBar b = go.AddComponent<BossBar>();
            b.Build();
            return b;
        }

        private void Build()
        {
            root = (RectTransform)transform;
            UIFactory.Place(root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, Bottom), new Vector2(Width, Height));

            // Barra (a la derecha del medallón).
            float barLeft = Medal * 0.72f;
            bar = HudBar.Create(root, "BossHealth", BarColor, new Vector2(Width - barLeft - 4f, BarHeight), 7f, 4);
            UIFactory.Place((RectTransform)bar.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(barLeft, BarY), new Vector2(Width - barLeft - 4f, BarHeight));
            bar.SetLowWarning(0.25f);

            // Marca del piso de vida de la fase (contorno oscuro y raya crema que sobresale de la barra).
            var markGo = new GameObject("PisoDeFase", typeof(RectTransform));
            markGo.transform.SetParent(bar.Area, false);
            floorMark = (RectTransform)markGo.transform;
            floorMark.anchorMin = new Vector2(0f, -0.3f);
            floorMark.anchorMax = new Vector2(0f, 1.3f);
            floorMark.pivot = new Vector2(0.5f, 0.5f);
            floorMark.sizeDelta = new Vector2(8f, 0f);
            Image markLine = CartoonUI.Image(floorMark, "Contorno", CartoonUI.Rounded, CartoonUI.Outline, true, 0.1f);
            UIFactory.Stretch(markLine.rectTransform, -3f);
            Image markFill = CartoonUI.Image(floorMark, "Raya", CartoonUI.Rounded, CartoonUI.Cream, true, 0.08f);
            UIFactory.Stretch(markFill.rectTransform);
            floorMark.gameObject.SetActive(false);

            // Placa del nombre (arriba de la barra, como la del cuadro de diálogo).
            plateFill = CartoonUI.Blob(root, "Nombre", CartoonUI.Red, new Vector2(420f, 50f), 6f, 1f, true, false);
            plate = (RectTransform)plateFill.transform.parent;
            UIFactory.Place(plate, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(Medal * 0.8f, BarY + BarHeight - 4f), new Vector2(420f, 50f));
            nameText = CartoonUI.Text(plateFill.transform, "", 28f, CartoonUI.Cream, true, TextAlignmentOptions.Center, 0.18f);
            UIFactory.Stretch(nameText.rectTransform, 0f);
            nameText.rectTransform.offsetMin = new Vector2(22f, 2f);
            nameText.rectTransform.offsetMax = new Vector2(-22f, -2f);
            nameText.richText = true;
            nameText.enableAutoSizing = true;
            nameText.fontSizeMin = 16f;
            nameText.fontSizeMax = 28f;

            // Medallón con la cara del jefe (encima de todo, a la izquierda).
            HudArt.Medallion m = HudArt.MakeMedallion(root, "Medallon", Medal, new Color(0.98f, 0.45f, 0.18f), new Color(0.16f, 0.08f, 0.14f));
            medalRoot = m.root;
            UIFactory.Place(medalRoot, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(Medal * 0.5f, BarY + BarHeight * 0.5f + 12f), new Vector2(Medal, Medal));
            picture = m.picture;

            // Segunda barra (irritación, membrana, fusión, inflamación...): delgada, debajo de la grande. Solo sale
            // con jefes que la tienen (IBossMeter) y cuando importa.
            var meterGo = new GameObject("BarraSecundaria", typeof(RectTransform));
            meterGo.transform.SetParent(root, false);
            meterRoot = (RectTransform)meterGo.transform;
            UIFactory.Place(meterRoot, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(barLeft + 170f, BarY - 34f), new Vector2(560f, 26f));
            meterBar = HudBar.Create(meterRoot, "BarraSecundaria", new Color(1f, 0.42f, 0.62f), new Vector2(560f, 22f), 4f, 0);
            UIFactory.Place((RectTransform)meterBar.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(560f, 22f));
            meterText = CartoonUI.Text(meterRoot, "", 18f, CartoonUI.Cream, true, TextAlignmentOptions.Right, 0.15f);
            UIFactory.Place(meterText.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(160f, 26f));
            meterRoot.gameObject.SetActive(false);

            gameObject.SetActive(false);
        }

        /// <summary>Empieza la pelea: sube, pone la cara y el nombre y se llena.</summary>
        public void Show(string bossName, EnemyHealth health)
        {
            boss = health;
            meter = health != null ? health.GetComponent<IBossMeter>() : null;
            if (meter != null && meter.ReplacesHealth && !string.IsNullOrEmpty(meter.MeterLabel)) bossName = bossName + " · " + meter.MeterLabel;
            showing = true;
            outro = -1f;
            intro = 0f;
            gameObject.SetActive(true);
            SetName(bossName);
            SetPicture(health);
            bar.SetColor(meter != null && meter.ReplacesHealth ? meter.MeterColor : BarColor);
            bar.Show(0f);
            lastHealth = CurrentValue();
            Apply();
        }

        /// <summary>Lo que muestra la barra grande: la vida, o el medidor del jefe si lo reemplaza (mastocito).</summary>
        private float CurrentValue()
        {
            if (meter != null && meter.ReplacesHealth) return Mathf.Clamp01(meter.Meter01);
            return boss != null ? boss.Health01 : 1f;
        }

        private void UpdateMeter()
        {
            bool replaces = meter != null && meter.ReplacesHealth;
            if (replaces) bar.SetColor(meter.MeterColor);
            bool show = meter != null && !replaces && meter.MeterVisible && showing;
            if (meterRoot.gameObject.activeSelf != show) meterRoot.gameObject.SetActive(show);
            if (!show) return;
            meterBar.SetColor(meter.MeterColor);
            meterBar.SetValue(Mathf.Clamp01(meter.Meter01));
            if (meterText.text != meter.MeterLabel) meterText.text = meter.MeterLabel;
        }

        private int shownPhase;
        public bool Critical => showing && boss != null && boss.Health01 <= .25f;

        public void SetName(string bossName)
        {
            nameText.text = bossName ?? "";
            if (HealingKnight.Gameplay.Player.MobileInput.Enabled && boss != null)
            {
                var homunculus = boss.GetComponent<HealingKnight.Gameplay.Final.HomunculusBoss>();
                int phase = homunculus != null ? homunculus.Phase : 0;
                if (phase != shownPhase)
                {
                    shownPhase = phase;
                    SetPicture(boss);
                    Color color = phase == 2 ? new Color(.67f,.31f,.87f) : phase == 3 ? CartoonUI.Red
                        : phase == 4 ? new Color(.55f,.23f,.60f) : BarColor;
                    bar.SetColor(color);
                    bar.Flash(color);
                }
            }
            // La placa mide lo que el nombre (sin pasarse de la barra).
            Vector2 pref = nameText.GetPreferredValues(nameText.text, 2000f, 50f);
            float w = Mathf.Clamp(pref.x * (28f / Mathf.Max(1f, nameText.fontSize)) + 56f, 260f, Width - Medal - 40f);
            plate.sizeDelta = new Vector2(w, plate.sizeDelta.y);
        }

        /// <summary>Termina la pelea: destella y se va hacia abajo.</summary>
        public void Hide()
        {
            if (!showing) return;
            showing = false;
            boss = null;
            meter = null;
            if (meterRoot != null) meterRoot.gameObject.SetActive(false);
            outro = 0f;
            bar.Flash(Color.white, 1f);
        }

        private void SetPicture(EnemyHealth health)
        {
            Sprite s = BossArt(health);
            bool own = s != null;
            if (!own) s = HudArt.Boss;
            picture.enabled = s != null;
            picture.sprite = s;
            // Su propio dibujo se acerca un poco (se ve más la cara); el ícono va completo.
            float k = own ? 1.25f : 0.92f;
            UIFactory.Place(picture.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), own ? new Vector2(0f, -4f) : Vector2.zero, new Vector2(Medal * 0.68f * k, Medal * 0.68f * k));
        }

        /// <summary>El dibujo del jefe: el SpriteRenderer "Dibujo", o el más grande que sea un dibujo de verdad (no una figura).</summary>
        private static Sprite BossArt(EnemyHealth health) => health != null ? BossFace.Of(health.transform) : null;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (intro >= 0f) intro += dt;
            if (outro >= 0f)
            {
                outro += dt;
                if (outro >= 0.7f) { outro = -1f; gameObject.SetActive(false); return; }
            }

            if (showing)
            {
                float h = CurrentValue();
                UpdateMeter();
                if (intro >= 0f && intro < 1.25f)
                    bar.Show(Mathf.Min(h, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((intro - 0.25f) / 0.9f))));   // se llena
                else
                {
                    if (h < lastHealth - 0.0001f) shake = Mathf.Max(shake, Mathf.Clamp((lastHealth - h) * 60f, 2f, 9f));
                    bar.SetValue(h);
                }
                lastHealth = h;
                float floor = boss != null && (meter == null || !meter.ReplacesHealth) ? boss.HealthFloor01 : 0f;
                bool hasFloor = floor > 0.01f && floor < 0.99f && h > floor + 0.001f;
                floorMark.gameObject.SetActive(hasFloor);
                if (hasFloor)
                {
                    floorMark.anchorMin = new Vector2(floor, -0.3f);
                    floorMark.anchorMax = new Vector2(floor, 1.3f);
                }
                if (h <= 0.25f) shake = Mathf.Max(shake, 1.5f);
            }
            shake = Mathf.MoveTowards(shake, 0f, dt * 25f);
            Apply();
        }

        private void Apply()
        {
            // Entra rebotando desde abajo; sale hundiéndose.
            float y = Bottom;
            if (intro >= 0f && intro < 0.5f) y = Mathf.Lerp(-Height - 40f, Bottom, BackOut(intro / 0.5f));
            if (outro >= 0f) y = Mathf.Lerp(Bottom, -Height - 60f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((outro - 0.2f) / 0.5f)));
            root.anchoredPosition = new Vector2(0f, y);
            if (medalRoot != null)
            {
                float t = Time.unscaledTime;
                medalRoot.localRotation = Quaternion.Euler(0f, 0f, shake > 0.05f ? Mathf.Sin(t * 60f) * shake * 0.9f : Mathf.Sin(t * 1.6f) * 2f);
            }
        }

        private static float BackOut(float x)
        {
            const float s = 1.7f;
            x = Mathf.Clamp01(x) - 1f;
            return x * x * ((s + 1f) * x + s) + 1f;
        }
    }
}
