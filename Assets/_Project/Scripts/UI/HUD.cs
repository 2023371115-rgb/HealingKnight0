using HealingKnight.Core.Combat;
using HealingKnight.Core.Flow;
using HealingKnight.Core.Progression;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HealingKnight.UI
{
    /// <summary>
    /// HUD del nivel: salud, energía del escudo, medicamento seleccionado, nombre del nivel, el globo de NODO
    /// con las indicaciones (NodoBubble), "¡AVANZA!" y la ayuda de controles. Se construye solo al iniciar la escena.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        [Tooltip("Letra del juego (Titan One). La asigna SceneSetup; también la usan los letreros del nivel.")]
        [SerializeField] private Font titleFont;
        [Tooltip("Sistema del nivel (Digestivo, Respiratorio, Nervioso): da el color del globo de NODO.")]
        [SerializeField] private string theme = "Digestivo";

        private NodoBubble nodo;
        private UIBar healthBar;
        private UIBar shieldBar;
        private TextMeshProUGUI medicationText, medicationKeys;
        private Image medicationSwatch;
        private RectTransform medicationRow;
        private readonly System.Collections.Generic.List<Image> medicationChips = new System.Collections.Generic.List<Image>();
        private TextMeshProUGUI goText;
        private TextMeshProUGUI levelText;
        private TextMeshProUGUI controlsText;
        private TextMeshProUGUI bombsText;
        private UIBar bombChargeBar;
        private GameObject brainRoot;
        private UIBar brainBar;
        private BrainHealth brain;
        private GameObject bossRoot;
        private UIBar bossBar;
        private TextMeshProUGUI bossNameText;
        private EnemyHealth boss;

        private TextMeshProUGUI livesText, scoreText, timerText;
        private RectTransform playerPanel;
        private int shownSeconds = -1;
        private RectTransform popupLayer;
        private RunStats stats;
        private int shownScore, targetScore;
        private float scorePunch, livesPunch;

        private PlayerController player;
        private float goTimer;
        private float controlsTimer = 12f;

        private void Awake()
        {
            if (titleFont != null)
            {
                CartoonUI.SetFonts(titleFont, titleFont);
                if (WorldText.DefaultFont == null) WorldText.DefaultFont = titleFont;
            }
            Build();
            gameObject.AddComponent<GameOverScreen>();
            gameObject.AddComponent<DialogueBox>();   // las conversaciones con los jefes y NODO
        }

        private void OnEnable()
        {
            PlayerController.Spawned += Bind;
            GameplayEvents.Message += ShowMessage;
            GameplayEvents.ArenaCleared += OnArenaCleared;
            GameplayEvents.ArenaStarted += OnArenaStarted;
            GameplayEvents.BossStarted += OnBossStarted;
            GameplayEvents.BossEnded += OnBossEnded;
            GameplayEvents.BossNameChanged += OnBossNameChanged;
            PlayerControls.Changed += RefreshControlsHint;
            if (PlayerController.Current != null) Bind(PlayerController.Current);

            // Puntaje y vidas: el HUD no conoce al LevelManager; escucha los canales de eventos del asset RunStats.
            stats = GameSession.Stats;
            if (stats != null)
            {
                if (stats.scoreChanged != null) stats.scoreChanged.Raised += OnScoreChanged;
                if (stats.livesChanged != null) stats.livesChanged.Raised += OnLivesChanged;
                if (stats.pointsPopup != null) stats.pointsPopup.Raised += OnPointsPopup;
                targetScore = shownScore = stats.Score;
                RefreshScore();
                OnLivesChanged(stats.Lives);
                livesPunch = 0f;
            }
        }

        private void OnDisable()
        {
            PlayerController.Spawned -= Bind;
            GameplayEvents.Message -= ShowMessage;
            GameplayEvents.ArenaCleared -= OnArenaCleared;
            GameplayEvents.ArenaStarted -= OnArenaStarted;
            GameplayEvents.BossStarted -= OnBossStarted;
            GameplayEvents.BossEnded -= OnBossEnded;
            GameplayEvents.BossNameChanged -= OnBossNameChanged;
            PlayerControls.Changed -= RefreshControlsHint;
            if (stats != null)
            {
                if (stats.scoreChanged != null) stats.scoreChanged.Raised -= OnScoreChanged;
                if (stats.livesChanged != null) stats.livesChanged.Raised -= OnLivesChanged;
                if (stats.pointsPopup != null) stats.pointsPopup.Raised -= OnPointsPopup;
            }
            Unbind();
            if (brain != null) brain.Changed -= OnBrainChanged;
        }

        private void Start()
        {
            brain = BrainHealth.Current;
            if (brain != null)
            {
                brainRoot.SetActive(true);
                // El contrarreloj iba justo donde sale este panel: se baja para que no se encimen.
                timerText.rectTransform.anchoredPosition = new Vector2(40f, -342f);
                brainBar.SetValue(brain.Health01, true);
                brain.Changed += OnBrainChanged;
            }

            var level = GameSession.CurrentLevel;
            var system = GameSession.CurrentSystem;
            levelText.text = level != null
                ? $"{(system != null ? system.displayName.ToUpperInvariant() + "  ·  " : "")}{level.displayName}"
                : "SANDBOX";
        }

        private void Build()
        {
            Canvas canvas = UIFactory.CreateCanvas("HUD Canvas", 10, transform);
            Transform root = canvas.transform;

            // Panel superior izquierdo
            Image panel = UIFactory.Panel(root, "PlayerPanel", new Color(0f, 0f, 0f, 0.35f));
            UIFactory.Place(panel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(560f, 226f));
            playerPanel = panel.rectTransform;

            // Arriba del panel: vidas a la izquierda y puntaje a la derecha (antes decía "HEALING KNIGHT").
            livesText = UIFactory.Text(panel.transform, "VIDAS 3", 30f, new Color(1f, 0.55f, 0.6f), TextAlignmentOptions.Left);
            UIFactory.Place(livesText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -10f), new Vector2(220f, 40f));
            scoreText = UIFactory.Text(panel.transform, "PUNTOS 000000", 30f, new Color(1f, 0.85f, 0.4f), TextAlignmentOptions.Right);
            UIFactory.Place(scoreText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(240f, -10f), new Vector2(300f, 40f));

            // CONTRARRELOJ: el tiempo del nivel, abajo del panel.
            timerText = UIFactory.Text(root, "", 26f, new Color(0.85f, 0.9f, 1f), TextAlignmentOptions.Left);
            UIFactory.Place(timerText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -262f), new Vector2(260f, 34f));

            healthBar = UIFactory.Bar(panel.transform, "Health", new Color(0.9f, 0.2f, 0.3f), new Vector2(520f, 34f));
            UIFactory.Place((RectTransform)healthBar.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -55f), new Vector2(520f, 34f));

            shieldBar = UIFactory.Bar(panel.transform, "Shield", UIFactory.AccentColor, new Vector2(360f, 18f));
            UIFactory.Place((RectTransform)shieldBar.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -95f), new Vector2(360f, 18f));

            // Bombas de medicamento (como el contador de granadas de Metal Slug)
            bombsText = UIFactory.Text(panel.transform, "BOMBAS 0", 24f, new Color(1f, 0.85f, 0.4f), TextAlignmentOptions.Right);
            UIFactory.Place(bombsText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(390f, -86f), new Vector2(150f, 34f));
            // Barra de la siguiente bomba: se llena pegando con el medicamento correcto y con parry.
            bombChargeBar = UIFactory.Bar(panel.transform, "BombCharge", new Color(1f, 0.85f, 0.4f), new Vector2(150f, 10f));
            UIFactory.Place((RectTransform)bombChargeBar.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(390f, -122f), new Vector2(150f, 10f));

            medicationSwatch = UIFactory.Panel(panel.transform, "MedicationSwatch", Color.white);
            UIFactory.Place(medicationSwatch.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -122f), new Vector2(34f, 34f));

            medicationText = UIFactory.Text(panel.transform, "", 28f, UIFactory.TextColor, TextAlignmentOptions.Left);
            UIFactory.Place(medicationText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(66f, -120f), new Vector2(470f, 40f));
            medicationText.richText = true;
            medicationText.enableAutoSizing = true;     // nombre + estilo de la cápsula ("PERFORA") caben en una línea
            medicationText.fontSizeMin = 16f;
            medicationText.fontSizeMax = 28f;

            // Todos los medicamentos que traes en una fila (el actual, más grande) y qué teclas los cambian.
            medicationRow = new GameObject("MedicationRow", typeof(RectTransform)).GetComponent<RectTransform>();
            medicationRow.SetParent(panel.transform, false);
            UIFactory.Place(medicationRow, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -170f), new Vector2(300f, 30f));
            medicationKeys = UIFactory.Text(panel.transform, "", 18f, new Color(1f, 1f, 1f, 0.7f), TextAlignmentOptions.Left);
            UIFactory.Place(medicationKeys.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -196f), new Vector2(520f, 26f));

            // Salud del cerebro (solo en niveles con BrainHealth, GDD 5.14)
            Image brainPanel = UIFactory.Panel(root, "BrainPanel", new Color(0.1f, 0f, 0.15f, 0.45f));
            UIFactory.Place(brainPanel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -266f), new Vector2(560f, 70f));
            TextMeshProUGUI brainLabel = UIFactory.Text(brainPanel.transform, "SALUD DEL CEREBRO", 22f, new Color(0.85f, 0.7f, 1f), TextAlignmentOptions.Left);
            UIFactory.Place(brainLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -4f), new Vector2(520f, 28f));
            brainBar = UIFactory.Bar(brainPanel.transform, "Brain", new Color(0.7f, 0.4f, 1f), new Vector2(520f, 24f));
            UIFactory.Place((RectTransform)brainBar.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -36f), new Vector2(520f, 24f));
            brainRoot = brainPanel.gameObject;
            brainRoot.SetActive(false);

            // Nombre del nivel (arriba al centro)
            levelText = UIFactory.Text(root, "", 30f, new Color(1f, 1f, 1f, 0.85f));
            UIFactory.Place(levelText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(900f, 50f));

            // Indicaciones: el globo de NODO (arriba, con su cara y el color del sistema).
            nodo = NodoBubble.Create(root, theme);
            // "¡AVANZA! →"
            goText = UIFactory.Text(root, "¡AVANZA!  →", 64f, new Color(1f, 0.85f, 0.2f), TextAlignmentOptions.Right);
            UIFactory.Place(goText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-60f, 120f), new Vector2(700f, 100f));
            goText.gameObject.SetActive(false);

            // Barra del jefe (abajo al centro)
            Image bossPanel = UIFactory.Panel(root, "BossPanel", new Color(0f, 0f, 0f, 0.45f));
            UIFactory.Place(bossPanel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(1100f, 90f));
            bossRoot = bossPanel.gameObject;
            bossNameText = UIFactory.Text(bossPanel.transform, "", 30f, new Color(1f, 0.8f, 0.6f));
            UIFactory.Place(bossNameText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(1000f, 36f));
            // Nombres largos (las fases del jefe final, su resistencia con color) se achican en vez de salirse.
            bossNameText.richText = true;
            bossNameText.enableAutoSizing = true;
            bossNameText.fontSizeMin = 16f;
            bossNameText.fontSizeMax = 30f;
            bossBar = UIFactory.Bar(bossPanel.transform, "BossHealth", new Color(0.95f, 0.45f, 0.2f), new Vector2(1060f, 30f));
            UIFactory.Place((RectTransform)bossBar.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(1060f, 30f));
            bossRoot.SetActive(false);

            // Controles (abajo, desaparece solo)
            controlsText = UIFactory.Text(root,
                PlayerControls.HelpLine(), 24f, new Color(1f, 1f, 1f, 0.7f));
            controlsText.enableAutoSizing = true;
            controlsText.fontSizeMin = 14f;
            controlsText.fontSizeMax = 24f;
            UIFactory.Place(controlsText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 25f), new Vector2(1800f, 40f));

            // Capa para los "+100" que salen donde cae un enemigo.
            popupLayer = new GameObject("Puntos", typeof(RectTransform)).GetComponent<RectTransform>();
            popupLayer.SetParent(root, false);
            UIFactory.Stretch(popupLayer);
        }

        // ---------- Puntaje y vidas ----------

        private void OnScoreChanged(int score)
        {
            targetScore = score;
            scorePunch = 1f;
        }

        private void OnLivesChanged(int lives)
        {
            if (livesText == null) return;
            livesText.text = $"VIDAS {Mathf.Max(0, lives)}";
            livesPunch = 1f;
        }

        private void RefreshScore() => scoreText.text = $"PUNTOS {shownScore:000000}";

        private void OnPointsPopup(Vector2 where)
        {
            if (stats == null || popupLayer == null) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 screen = cam.WorldToScreenPoint(new Vector3(where.x, where.y + 1f, 0f));
            if (screen.z < 0f) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(popupLayer, screen, null, out Vector2 local)) return;
            TextMeshProUGUI t = UIFactory.Text(popupLayer, $"+{stats.LastPoints}", stats.LastPoints >= 1000 ? 54f : 38f, new Color(1f, 0.88f, 0.35f));
            t.raycastTarget = false;
            UIFactory.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), local, new Vector2(300f, 70f));
            StartCoroutine(FloatAway(t));
        }

        private System.Collections.IEnumerator FloatAway(TextMeshProUGUI t)
        {
            Vector2 start = t.rectTransform.anchoredPosition;
            for (float a = 0f; a < 1f; a += Time.unscaledDeltaTime / 0.9f)
            {
                if (t == null) yield break;
                t.rectTransform.anchoredPosition = start + new Vector2(0f, 90f * a);
                t.alpha = a < 0.6f ? 1f : 1f - (a - 0.6f) / 0.4f;
                float s = a < 0.15f ? 0.6f + a / 0.15f * 0.6f : 1.2f - Mathf.Min(0.2f, (a - 0.15f));
                t.rectTransform.localScale = Vector3.one * s;
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }

        private void Bind(PlayerController p)
        {
            Unbind();
            player = p;
            if (player == null) return;

            player.Health.HealthChanged += OnHealthChanged;
            if (player.Shield != null) player.Shield.EnergyChanged += OnShieldChanged;
            if (player.Shooter != null) player.Shooter.MedicationChanged += OnMedicationChanged;
            if (player.Bombs != null) player.Bombs.CountChanged += OnBombsChanged;
            if (player.Bombs != null) player.Bombs.ChargeChanged += OnBombChargeChanged;

            healthBar.SetValue(player.Health.Health01, true);
            if (player.Shield != null) shieldBar.SetValue(player.Shield.Energy01, true);
            if (player.Shooter != null) OnMedicationChanged(player.Shooter.Current);
            if (player.Bombs != null) OnBombsChanged(player.Bombs.Count);
            if (player.Bombs != null) bombChargeBar.SetValue(player.Bombs.Charge01, true);
        }

        private void Unbind()
        {
            if (player == null) return;
            player.Health.HealthChanged -= OnHealthChanged;
            if (player.Shield != null) player.Shield.EnergyChanged -= OnShieldChanged;
            if (player.Shooter != null) player.Shooter.MedicationChanged -= OnMedicationChanged;
            if (player.Bombs != null) player.Bombs.CountChanged -= OnBombsChanged;
            if (player.Bombs != null) player.Bombs.ChargeChanged -= OnBombChargeChanged;
            player = null;
        }

        private void OnHealthChanged(float current, float max) => healthBar.SetValue(max > 0f ? current / max : 0f);

        private void OnShieldChanged(float value01) => shieldBar.SetValue(value01);

        private void OnBrainChanged(float current, float max) => brainBar.SetValue(max > 0f ? current / max : 0f);

        private void OnBombsChanged(int count) => bombsText.text = $"{(player != null && player.IsFlying ? "MISILES" : "BOMBAS")} {count}";

        private void OnBombChargeChanged(float value01) => bombChargeBar.SetValue(value01);

        private void OnMedicationChanged(MedicationData med)
        {
            if (med == null)
            {
                medicationText.text = "Sin medicamentos (revisa PlayerConfig)";
                medicationSwatch.color = Color.gray;
                return;
            }

            int index = player != null && player.Shooter != null ? player.Shooter.SelectedIndex + 1 : 0;
            string trait = string.IsNullOrEmpty(med.trait) ? "" : $"  <size=70%><color=#FFE680>{med.trait}</color></size>";
            medicationText.text = $"[{index}] {med.displayName}{(med.isRegional ? " <size=60%>(regional)</size>" : "")}{trait}";
            medicationSwatch.color = med.color;
            RefreshMedicationRow();
        }

        private void RefreshMedicationRow()
        {
            if (medicationRow == null || player == null || player.Shooter == null) return;
            var meds = player.Shooter.Loadout;
            while (medicationChips.Count < meds.Count)
                medicationChips.Add(UIFactory.Panel(medicationRow, "Medicamento" + medicationChips.Count, Color.white));
            for (int i = 0; i < medicationChips.Count; i++)
            {
                Image chip = medicationChips[i];
                bool used = i < meds.Count && meds[i] != null;
                chip.gameObject.SetActive(used);
                if (!used) continue;
                bool selected = i == player.Shooter.SelectedIndex;
                float size = selected ? 28f : 18f;
                UIFactory.Place(chip.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(i * 34f, 0f), new Vector2(size, size));
                Color c = meds[i].color;
                chip.color = selected ? c : new Color(c.r, c.g, c.b, 0.55f);
            }
            medicationKeys.text = meds.Count > 1
                ? PlayerControls.Format("{medicamento_anterior} <  cambiar  > {medicamento}   ·   1-" + meds.Count + " directo")
                : "";
        }

        // Si cambias de teclado a control (o cambias una tecla en el menú), la ayuda dice los botones nuevos.
        private void RefreshControlsHint()
        {
            if (controlsText != null) controlsText.text = PlayerControls.HelpLine();
            RefreshMedicationRow();
        }

        private void ShowMessage(string text)
        {
            nodo.Show(PlayerControls.Format(text));   // {saltar}, {disparar}... = tu tecla o botón
        }

        private void OnBossStarted(string bossName, EnemyHealth health)
        {
            boss = health;
            bossNameText.text = bossName;
            bossBar.SetValue(1f, true);
            bossRoot.SetActive(true);
        }

        /// <summary>El jefe cambia el texto de su barra (fase, resistencia) sin volver a llenarla.</summary>
        private void OnBossNameChanged(string bossName)
        {
            if (bossNameText != null) bossNameText.text = bossName;
        }

        private void OnBossEnded()
        {
            boss = null;
            bossRoot.SetActive(false);
        }

        private void OnArenaStarted(ArenaZone arena)
        {
            goText.gameObject.SetActive(false);
        }

        private void OnArenaCleared(ArenaZone arena)
        {
            goText.gameObject.SetActive(true);
            goTimer = 3f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (boss != null) bossBar.SetValue(boss.Health01);

            // Contrarreloj (solo cambia el texto cuando cambia el segundo).
            if (timerText != null)
            {
                // Solo cuando ya terminaste el nivel alguna vez (hay récord que romper): la primera vez se juega sin presión.
                LevelManager lm = LevelManager.Current;
                bool hasRecord = GameSession.CurrentLevel != null && GameSession.Save.BestTime(GameSession.CurrentLevel.id) > 0f;
                int secs = lm != null && hasRecord ? Mathf.FloorToInt(lm.Elapsed) : -1;
                if (secs != shownSeconds)
                {
                    shownSeconds = secs;
                    timerText.text = secs >= 0 ? "TIEMPO " + GameSession.FormatTime(secs) : "";
                }
            }

            // El puntaje sube contando (no de golpe) y los textos "brincan" al cambiar.
            if (shownScore != targetScore && scoreText != null)
            {
                int step = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(targetScore - shownScore) * 8f * dt));
                shownScore = (int)Mathf.MoveTowards(shownScore, targetScore, step);
                RefreshScore();
            }
            if (scorePunch > 0f && scoreText != null)
            {
                scorePunch = Mathf.Max(0f, scorePunch - dt * 4f);
                scoreText.rectTransform.localScale = Vector3.one * (1f + scorePunch * 0.15f);
            }
            if (livesPunch > 0f && livesText != null)
            {
                livesPunch = Mathf.Max(0f, livesPunch - dt * 2.5f);
                livesText.rectTransform.localScale = Vector3.one * (1f + livesPunch * 0.3f);
            }

            if (goTimer > 0f)
            {
                goTimer -= dt;
                float blink = Mathf.PingPong(Time.unscaledTime * 3f, 1f);
                goText.alpha = 0.4f + 0.6f * blink;
                if (goTimer <= 0f) goText.gameObject.SetActive(false);
            }

            if (controlsTimer > 0f)
            {
                controlsTimer -= dt;
                if (controlsTimer < 1f) controlsText.alpha = Mathf.Clamp01(controlsTimer);
            }
        }

        /// <summary>
        /// Lo que el HUD ocupa en pantalla (ScreenRegions): los globos de los personajes y los letreros grandes se
        /// acomodan para no taparlo.
        /// </summary>
        private void LateUpdate()
        {
            float pad = 8f * (playerPanel != null ? playerPanel.lossyScale.x : 1f);
            ScreenRegions.SetScreen(playerPanel, playerPanel, pad);
            ScreenRegions.SetScreen(brainRoot, brainRoot != null ? (RectTransform)brainRoot.transform : null, pad);
            if (timerText != null && !string.IsNullOrEmpty(timerText.text)) ScreenRegions.SetScreen(timerText, timerText.rectTransform, pad);
            else ScreenRegions.Clear(timerText);
            if (levelText != null && !string.IsNullOrEmpty(levelText.text)) ScreenRegions.SetScreen(levelText, levelText.rectTransform, pad);
            else ScreenRegions.Clear(levelText);
            ScreenRegions.SetScreen(bossRoot, bossRoot != null ? (RectTransform)bossRoot.transform : null, pad);
            ScreenRegions.SetScreen(goText, goText != null ? goText.rectTransform : null, pad);
            if (controlsText != null && controlsTimer > 0.05f) ScreenRegions.SetScreen(controlsText, controlsText.rectTransform, pad);
            else ScreenRegions.Clear(controlsText);
        }
    }
}
