using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HealingKnight.UI
{
    /// <summary>
    /// PANEL DEL CABALLERO (arriba a la izquierda), con el estilo de los globos y del cuadro de diálogo:
    ///  - Medallón con su cara (recortada de su dibujo); el aro y su cresta se pintan del medicamento que traes.
    ///    Al dañarte tiembla y destella; abajo, sus VIDAS.
    ///  - Barra de VIDA con corazón (late cuando queda poca) y barra del ESCUDO con su escudo (se pone gris si se rompe).
    ///  - PUNTOS con estrella (suben contando) y BOMBAS: el dibujo de la bomba del medicamento actual (o del misil en la
    ///    nave) con cuántas traes, y una bombita fantasma que se va LLENANDO con la carga de la siguiente.
    ///  - Los medicamentos como fichas redondas (la actual, grande y con brillo) con las teclas para cambiar, y la placa
    ///    con su nombre y cómo dispara (RÁPIDO, REBOTA...).
    /// Íconos en Art/UI/Resources/HUD y Medicamentos (se cambian reemplazando el PNG).
    /// </summary>
    public class PlayerPanel : MonoBehaviour
    {
        public const float Width = 540f, Height = 224f;
        private const float MedalSize = 124f, FaceSize = 128f;
        private static readonly Vector2 FaceOffset = new Vector2(-16f, 14f);   // los ojos del caballero al centro del medallón
        private static readonly Color Dark = new Color(0.16f, 0.09f, 0.17f, 0.94f);

        private struct Chip
        {
            public RectTransform root;
            public Image icon, halo, ring;
        }

        private RectTransform root, medalRoot, livesBadge, heartRoot, bombRoot, chipsRow, plate, traitPill, regionalPill, keyPrev, keyNext;
        private HudArt.Medallion medal;
        private HudBar health, shield;
        private Image heart, shieldIcon, bombIcon, ghostBase, ghostFill, plateFill;
        private TextMeshProUGUI livesText, scoreText, bombsText, medName, traitText, regionalText, keyPrevText, keyNextText;
        private readonly List<Chip> chips = new List<Chip>();

        private PlayerController player;
        private MedicationData med;
        private int shownScore, targetScore, bombs = -1;
        private float scorePunch, livesPunch, bombPunch, chipPunch, hurt, heartBeat;
        private bool flying, shieldBroken, hurtShown;

        private static float MedicationY => MobileInput.Enabled ? -155f : -205f;
        public RectTransform Root => root;

        public static PlayerPanel Create(Transform canvas)
        {
            var go = new GameObject("PlayerPanel", typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            PlayerPanel p = go.AddComponent<PlayerPanel>();
            p.Build();
            return p;
        }

        // ================================================================== construcción

        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);

        private void Build()
        {
            root = (RectTransform)transform;
            UIFactory.Place(root, TopLeft, TopLeft, new Vector2(30f, -30f), new Vector2(Width, Height));

            // Barras (detrás del medallón y de sus íconos).
            health = HudBar.Create(root, "Vida", CartoonUI.Red, new Vector2(Width - 150f, 40f), 6f, 10);
            Put((RectTransform)health.transform, new Vector2(150f, -26f), new Vector2(Width - 150f, 40f), new Vector2(0f, 0.5f));
            health.SetLowWarning(0.3f);
            shield = HudBar.Create(root, "Escudo", CartoonUI.Sky, new Vector2(300f, 26f), 5f, 0, new Color(0.85f, 0.97f, 1f));
            Put((RectTransform)shield.transform, new Vector2(170f, -66f), new Vector2(300f, 26f), new Vector2(0f, 0.5f));

            heart = HudArt.Icon(root, "Corazon", HudArt.Heart, CartoonUI.Red, TopLeft, new Vector2(156f, -26f), 64f);
            heartRoot = heart.rectTransform;
            shieldIcon = HudArt.Icon(root, "EscudoIcono", HudArt.Shield, CartoonUI.Sky, TopLeft, new Vector2(170f, -66f), 46f);

            // Puntos.
            HudArt.Icon(root, "Estrella", HudArt.Star, CartoonUI.Yellow, TopLeft, new Vector2(166f, -104f), 42f);
            scoreText = CartoonUI.Text(root, "000000", 32f, new Color(1f, 0.9f, 0.55f), true, TextAlignmentOptions.MidlineLeft, 0.22f);
            Put(scoreText.rectTransform, new Vector2(190f, -104f), new Vector2(170f, 40f), new Vector2(0f, 0.5f));

            // Bombas: dibujo de la bomba actual × cuántas, y la bombita fantasma que se llena.
            var b = new GameObject("Bombas", typeof(RectTransform));
            b.transform.SetParent(root, false);
            bombRoot = (RectTransform)b.transform;
            Put(bombRoot, new Vector2(372f, -104f), new Vector2(168f, 48f), new Vector2(0f, 0.5f));
            bombIcon = CartoonUI.Image(bombRoot, "Bomba", CartoonUI.Circle, Color.white);
            bombIcon.preserveAspect = true;
            UIFactory.Place(bombIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(24f, 2f), new Vector2(54f, 54f));
            bombsText = CartoonUI.Text(bombRoot, "×5", 30f, CartoonUI.Cream, true, TextAlignmentOptions.MidlineLeft, 0.22f);
            UIFactory.Place(bombsText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(52f, 0f), new Vector2(70f, 40f));
            ghostBase = CartoonUI.Image(bombRoot, "Siguiente", CartoonUI.Circle, new Color(0.1f, 0.05f, 0.1f, 0.55f));
            ghostBase.preserveAspect = true;
            UIFactory.Place(ghostBase.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(140f, 2f), new Vector2(46f, 46f));
            ghostFill = CartoonUI.Image(ghostBase.transform, "Carga", CartoonUI.Circle, Color.white);
            ghostFill.preserveAspect = true;
            ghostFill.type = Image.Type.Filled;
            ghostFill.fillMethod = Image.FillMethod.Vertical;
            ghostFill.fillOrigin = 0;   // de abajo hacia arriba
            UIFactory.Stretch(ghostFill.rectTransform);

            // Fichas de medicamentos con las teclas a los lados.
            var row = new GameObject("Medicamentos", typeof(RectTransform));
            row.transform.SetParent(root, false);
            chipsRow = (RectTransform)row.transform;
            if (HealingKnight.Gameplay.Player.MobileInput.Enabled) row.SetActive(false);
            Put(chipsRow, new Vector2(0f, -158f), new Vector2(Width, 56f), new Vector2(0f, 0.5f));
            keyPrev = KeyTag(chipsRow, "TeclaAnterior", out keyPrevText);
            keyNext = KeyTag(chipsRow, "TeclaSiguiente", out keyNextText);

            // Placa con el nombre del medicamento, cómo dispara y si es regional.
            plateFill = CartoonUI.Blob(root, "NombreMedicamento", Dark, new Vector2(240f, 38f), 5f, 1f, true, false);
            plate = (RectTransform)plateFill.transform.parent;
            Put(plate, new Vector2(0f, MedicationY), new Vector2(240f, 38f), new Vector2(0f, 0.5f));
            medName = CartoonUI.Text(plateFill.transform, "", 24f, CartoonUI.Cream, true, TextAlignmentOptions.Midline, 0.2f);
            UIFactory.Stretch(medName.rectTransform, 0f);
            Image trait = CartoonUI.Blob(root, "ComoDispara", CartoonUI.Yellow, new Vector2(120f, 32f), 4f, 1f, false, true);
            traitPill = (RectTransform)trait.transform.parent;
            traitText = CartoonUI.Text(trait.transform, "", 17f, CartoonUI.Outline, true, TextAlignmentOptions.Midline, 0f);
            UIFactory.Stretch(traitText.rectTransform, 0f);
            Image regional = CartoonUI.Blob(root, "Regional", CartoonUI.Mint, new Vector2(110f, 32f), 4f, 1f, false, true);
            regionalPill = (RectTransform)regional.transform.parent;
            regionalText = CartoonUI.Text(regional.transform, "REGIONAL", 15f, CartoonUI.Outline, true, TextAlignmentOptions.Midline, 0f);
            UIFactory.Stretch(regionalText.rectTransform, 0f);

            // Medallón con la cara del caballero (encima de las barras) y sus vidas.
            medal = HudArt.MakeMedallion(root, "Medallon", MedalSize, CartoonUI.Cream, new Color(0.22f, 0.14f, 0.26f));
            medalRoot = medal.root;
            Put(medalRoot, new Vector2(MedalSize * 0.5f, -MedalSize * 0.5f + 2f), new Vector2(MedalSize, MedalSize), new Vector2(0.5f, 0.5f));
            Sprite face = HudArt.Knight;
            if (face != null)
            {
                medal.picture.sprite = face;
                medal.picture.enabled = true;
                UIFactory.Place(medal.picture.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), FaceOffset, Vector2.one * FaceSize);
                Sprite col = HudArt.KnightColor;
                if (col != null)
                {
                    medal.overlay.sprite = col;
                    medal.overlay.enabled = true;
                    UIFactory.Place(medal.overlay.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), FaceOffset, Vector2.one * FaceSize);
                }
            }
            else
            {
                TextMeshProUGUI k = CartoonUI.Text(medal.face.transform, "HK", 40f, CartoonUI.Cream, true, TextAlignmentOptions.Center, 0.2f);
                UIFactory.Stretch(k.rectTransform);
            }

            Image badge = CartoonUI.Blob(root, "Vidas", CartoonUI.Red, new Vector2(78f, 38f), 5f, 1f, true, true);
            livesBadge = (RectTransform)badge.transform.parent;
            Put(livesBadge, new Vector2(98f, -110f), new Vector2(78f, 38f), new Vector2(0.5f, 0.5f));
            HudArt.Icon(badge.transform, "Corazon", HudArt.Heart, CartoonUI.Pink, new Vector2(0f, 0.5f), new Vector2(17f, 1f), 30f);
            livesText = CartoonUI.Text(badge.transform, "3", 26f, CartoonUI.Cream, true, TextAlignmentOptions.Midline, 0.2f);
            UIFactory.Place(livesText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-6f, 1f), new Vector2(40f, 34f));

            SetMedication(null);
            RefreshBombs(0, 0f);
        }

        private static void Put(RectTransform rt, Vector2 pos, Vector2 size, Vector2 pivot) => UIFactory.Place(rt, TopLeft, pivot, pos, size);

        /// <summary>Un "brinco" que se apaga solo: solo toca la UI mientras dura.</summary>
        private static void Punch(ref float v, float speed, float dt, Transform target, float amount)
        {
            if (v <= 0f) return;
            v = Mathf.Max(0f, v - dt * speed);
            target.localScale = Vector3.one * (1f + v * amount);
        }

        private static RectTransform KeyTag(Transform parent, string name, out TextMeshProUGUI label)
        {
            Image fill = CartoonUI.Blob(parent, name, Dark, new Vector2(44f, 32f), 4f, 1f, false, false);
            RectTransform r = (RectTransform)fill.transform.parent;
            label = CartoonUI.Text(fill.transform, "", 17f, CartoonUI.Cream, true, TextAlignmentOptions.Midline, 0f);
            UIFactory.Stretch(label.rectTransform, 0f);
            return r;
        }

        // ================================================================== datos del jugador

        public void Bind(PlayerController p)
        {
            Unbind();
            player = p;
            if (player == null) return;
            player.Health.HealthChanged += OnHealthChanged;
            player.Health.Damaged += OnDamaged;
            if (player.Shield != null)
            {
                player.Shield.EnergyChanged += OnShieldChanged;
                player.Shield.Broke += OnShieldBroke;
                player.Shield.Parried += OnParried;
            }
            if (player.Shooter != null) player.Shooter.MedicationChanged += SetMedication;
            if (player.Bombs != null)
            {
                player.Bombs.CountChanged += OnBombsChanged;
                player.Bombs.ChargeChanged += OnChargeChanged;
            }

            health.SetValue(player.Health.Health01, true);
            if (player.Shield != null) shield.SetValue(player.Shield.Energy01, true);
            SetMedication(player.Shooter != null ? player.Shooter.Current : null);
            bombs = -1;
            if (player.Bombs != null) RefreshBombs(player.Bombs.Count, player.Bombs.Charge01);
        }

        public void Unbind()
        {
            if (player == null) return;
            player.Health.HealthChanged -= OnHealthChanged;
            player.Health.Damaged -= OnDamaged;
            if (player.Shield != null)
            {
                player.Shield.EnergyChanged -= OnShieldChanged;
                player.Shield.Broke -= OnShieldBroke;
                player.Shield.Parried -= OnParried;
            }
            if (player.Shooter != null) player.Shooter.MedicationChanged -= SetMedication;
            if (player.Bombs != null)
            {
                player.Bombs.CountChanged -= OnBombsChanged;
                player.Bombs.ChargeChanged -= OnChargeChanged;
            }
            player = null;
        }

        private void OnDestroy() => Unbind();

        private void OnHealthChanged(float current, float max) => health.SetValue(max > 0f ? current / max : 0f);

        private void OnDamaged() { hurt = 1f; hurtShown = true; }

        private void OnShieldChanged(float value01)
        {
            shield.SetValue(value01);
            if (shieldBroken && value01 >= 0.999f) SetShieldBroken(false);
        }

        private void OnShieldBroke()
        {
            SetShieldBroken(true);
            shield.Shake(8f);
            shield.Flash(new Color(1f, 0.45f, 0.45f), 1f);
        }

        private void OnParried() => shield.Flash(Color.white, 1f);

        private void SetShieldBroken(bool broken)
        {
            shieldBroken = broken;
            shield.SetColor(broken ? new Color(0.55f, 0.55f, 0.62f) : CartoonUI.Sky);
            shieldIcon.color = broken ? new Color(0.6f, 0.6f, 0.65f) : Color.white;
        }

        private void OnBombsChanged(int count) => RefreshBombs(count, player != null && player.Bombs != null ? player.Bombs.Charge01 : 0f);

        private void OnChargeChanged(float value01) => ghostFill.fillAmount = Mathf.Clamp01(value01);

        private void RefreshBombs(int count, float charge)
        {
            if (bombs >= 0 && count != bombs) bombPunch = 1f;
            bombs = count;
            bombsText.text = "×" + Mathf.Max(0, count);
            bombsText.color = count > 0 ? CartoonUI.Cream : new Color(1f, 0.55f, 0.55f);
            bombIcon.color = count > 0 ? Tint(true) : new Color(0.45f, 0.42f, 0.47f, 0.8f);
            ghostFill.fillAmount = Mathf.Clamp01(charge);
        }

        // ================================================================== medicamento

        public void SetMedication(MedicationData m)
        {
            med = m;
            chipPunch = 1f;
            Color c = m != null ? m.color : new Color(0.6f, 0.6f, 0.65f);
            medal.ring.color = Color.Lerp(c, Color.white, 0.1f);
            if (medal.overlay.enabled) medal.overlay.color = c;

            // Placa: "[2] ANTIBIÓTICO" + RÁPIDO (+ REGIONAL).
            int index = player != null && player.Shooter != null ? player.Shooter.SelectedIndex + 1 : 0;
            medName.text = m == null ? "SIN MEDICAMENTOS" : (index > 0 && !MobileInput.Enabled ? $"<size=70%>{index}</size>  " : "") + m.displayName.ToUpperInvariant();
            medName.color = Color.Lerp(c, Color.white, 0.3f);
            float nameW = Mathf.Clamp(medName.GetPreferredValues(medName.text, 2000f, 40f).x + 34f, 120f, 330f);
            Put(plate, new Vector2(0f, MedicationY), new Vector2(nameW, 38f), new Vector2(0f, 0.5f));
            float x = nameW + 8f;
            bool hasTrait = m != null && !string.IsNullOrEmpty(m.trait);
            traitPill.gameObject.SetActive(hasTrait);
            if (hasTrait)
            {
                traitText.text = m.trait;
                float w = Mathf.Clamp(traitText.GetPreferredValues(m.trait, 2000f, 30f).x + 26f, 70f, 200f);
                Put(traitPill, new Vector2(x, MedicationY), new Vector2(w, 32f), new Vector2(0f, 0.5f));
                x += w + 6f;
            }
            bool regional = m != null && m.isRegional && x + 110f <= Width;
            regionalPill.gameObject.SetActive(regional);
            if (regional) Put(regionalPill, new Vector2(x, MedicationY), new Vector2(110f, 32f), new Vector2(0f, 0.5f));

            RefreshBombs(Mathf.Max(0, bombs), ghostFill != null ? ghostFill.fillAmount : 0f);
            RefreshArt();
            RefreshChips();
        }

        /// <summary>El color con que se pinta el dibujo de la bomba (blanco si ya trae sus colores).</summary>
        private Color Tint(bool full)
        {
            Sprite s = flying ? WeaponArt.Missile(med, out Color t) : WeaponArt.Bomb(med, out t);
            if (s == null) t = med != null ? med.color : Color.white;
            return full ? t : new Color(t.r, t.g, t.b, 0.55f);
        }

        /// <summary>Dibujo de la bomba (o del misil en la nave) del medicamento actual, en el contador y en la fantasma.</summary>
        private void RefreshArt()
        {
            Sprite s = flying ? WeaponArt.Missile(med, out Color tint) : WeaponArt.Bomb(med, out tint);
            if (s == null) { s = CartoonUI.Circle; tint = med != null ? med.color : Color.white; }
            bombIcon.sprite = s;
            ghostBase.sprite = s;
            ghostFill.sprite = s;
            ghostFill.color = tint;
            bombIcon.color = bombs != 0 ? tint : new Color(0.45f, 0.42f, 0.47f, 0.8f);
            float w = flying ? 66f : 54f, h = flying ? 33f : 54f;
            bombIcon.rectTransform.sizeDelta = new Vector2(w, h);
            ghostBase.rectTransform.sizeDelta = flying ? new Vector2(54f, 27f) : new Vector2(46f, 46f);
        }

        private void RefreshChips()
        {
            var meds = player != null && player.Shooter != null ? player.Shooter.Loadout : null;
            int count = meds != null ? meds.Count : 0;
            while (chips.Count < count) chips.Add(MakeChip(chips.Count));
            int selected = player != null && player.Shooter != null ? player.Shooter.SelectedIndex : -1;

            bool keys = count > 1;
            keyPrev.gameObject.SetActive(keys);
            keyNext.gameObject.SetActive(keys);
            float x = 4f;
            if (keys)
            {
                keyPrevText.text = PlayerControls.Format("{medicamento_anterior}");
                float kw = Mathf.Clamp(keyPrevText.GetPreferredValues(keyPrevText.text, 400f, 30f).x + 20f, 36f, 110f);
                UIFactory.Place(keyPrev, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(kw, 32f));
                x += kw + 8f;
            }
            for (int i = 0; i < chips.Count; i++)
            {
                Chip chip = chips[i];
                bool used = i < count && meds[i] != null;
                chip.root.gameObject.SetActive(used);
                chip.root.localScale = Vector3.one;   // la que brincaba antes vuelve a su tamaño
                if (!used) continue;
                bool sel = i == selected;
                float size = sel ? 52f : 38f;
                UIFactory.Place(chip.root, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x + size * 0.5f, 0f), new Vector2(size, size));
                Sprite icon = WeaponArt.Icon(meds[i], out Color tint);
                chip.icon.sprite = icon != null ? icon : CartoonUI.Circle;
                Color c = icon != null ? tint : meds[i].color;
                chip.icon.color = sel ? c : Color.Lerp(c, new Color(0.35f, 0.3f, 0.38f), 0.35f);
                chip.halo.enabled = sel;
                chip.ring.enabled = sel;
                if (sel) { Color h = meds[i].color; h.a = 0.7f; chip.halo.color = h; }
                x += size + 6f;
            }
            if (keys)
            {
                keyNextText.text = PlayerControls.Format("{medicamento}");
                float kw = Mathf.Clamp(keyNextText.GetPreferredValues(keyNextText.text, 400f, 30f).x + 20f, 36f, 110f);
                UIFactory.Place(keyNext, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x + 2f, 0f), new Vector2(kw, 32f));
            }
        }

        private Chip MakeChip(int i)
        {
            var go = new GameObject("Ficha" + i, typeof(RectTransform));
            go.transform.SetParent(chipsRow, false);
            var c = new Chip { root = (RectTransform)go.transform };
            c.halo = CartoonUI.Image(c.root, "Brillo", CartoonUI.Glow, Color.white);
            UIFactory.Stretch(c.halo.rectTransform, -16f);
            c.ring = CartoonUI.Image(c.root, "Aro", CartoonUI.Circle, CartoonUI.Cream);
            UIFactory.Stretch(c.ring.rectTransform, -4f);
            Image line = CartoonUI.Image(c.ring.transform, "Contorno", CartoonUI.Circle, CartoonUI.Outline);
            UIFactory.Stretch(line.rectTransform, -3f);
            line.transform.SetAsFirstSibling();
            c.icon = CartoonUI.Image(c.root, "Icono", CartoonUI.Circle, Color.white);
            c.icon.preserveAspect = true;
            UIFactory.Stretch(c.icon.rectTransform);
            return c;
        }

        /// <summary>Las teclas cambiaron (teclado o control): las de las fichas también.</summary>
        public void RefreshControls() => RefreshChips();

        // ================================================================== puntos y vidas

        public void SetScore(int score, bool instant)
        {
            targetScore = score;
            if (instant) { shownScore = score; scoreText.text = shownScore.ToString("000000"); }
            else scorePunch = 1f;
        }

        public void SetLives(int lives, bool punch)
        {
            livesText.text = Mathf.Max(0, lives).ToString();
            if (punch) livesPunch = 1f;
        }

        // ================================================================== animación

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;

            bool nowFlying = player != null && player.IsFlying;
            if (nowFlying != flying) { flying = nowFlying; RefreshArt(); }

            if (shownScore != targetScore)
            {
                int step = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(targetScore - shownScore) * 8f * dt));
                shownScore = (int)Mathf.MoveTowards(shownScore, targetScore, step);
                scoreText.text = shownScore.ToString("000000");
            }
            Punch(ref scorePunch, 4f, dt, scoreText.rectTransform, 0.15f);
            Punch(ref livesPunch, 2.5f, dt, livesBadge, 0.35f);
            float bp = bombPunch;
            Punch(ref bombPunch, 4f, dt, bombIcon.rectTransform, 0.3f);
            if (bp > 0f) bombsText.rectTransform.localScale = Vector3.one * (1f + bombPunch * 0.2f);

            // Las fichas: la nueva brinca al cambiar.
            if (chipPunch > 0f)
            {
                chipPunch = Mathf.Max(0f, chipPunch - dt * 4f);
                int selected = player != null && player.Shooter != null ? player.Shooter.SelectedIndex : -1;
                if (selected >= 0 && selected < chips.Count)
                    chips[selected].root.localScale = Vector3.one * (1f + Mathf.Sin(chipPunch * Mathf.PI) * 0.25f);
            }

            // El corazón late; más rápido y más fuerte con poca vida.
            float hp = health.Target;
            float speed = hp <= 0.3f ? 9f : 2.6f, amount = hp <= 0.3f ? 0.16f : 0.05f;
            heartBeat += dt * speed;
            heartRoot.localScale = Vector3.one * (1f + Mathf.Pow(Mathf.Abs(Mathf.Sin(heartBeat)), 4f) * amount);

            // El medallón tiembla y se pone rojo al recibir daño.
            if (hurt > 0f || hurtShown)
            {
                hurt = Mathf.Max(0f, hurt - dt * 2.5f);
                hurtShown = hurt > 0f;
                medalRoot.localRotation = Quaternion.Euler(0f, 0f, hurt > 0f ? Mathf.Sin(t * 55f) * 10f * hurt : 0f);
                medal.face.color = Color.Lerp(new Color(0.22f, 0.14f, 0.26f), new Color(0.85f, 0.15f, 0.2f), hurt);
                if (medal.picture.enabled) medal.picture.color = Color.Lerp(Color.white, new Color(1f, 0.6f, 0.6f), hurt);
            }
        }
    }
}
