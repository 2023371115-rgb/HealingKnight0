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
    /// HUD del nivel, con el mismo estilo de caricatura que los globos y el cuadro de diálogo: el panel del caballero
    /// (PlayerPanel: medallón, vida, escudo, puntos, bombas y medicamentos), la barra del jefe (BossBar), la salud del
    /// cerebro, el contrarreloj, el nombre del nivel, el globo de NODO con las indicaciones (NodoBubble), "¡AVANZA!" y
    /// la ayuda de controles. Se construye solo al iniciar la escena.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        [Tooltip("Letra del juego (Titan One). La asigna SceneSetup; también la usan los letreros del nivel.")]
        [SerializeField] private Font titleFont;
        [Tooltip("Sistema del nivel (Digestivo, Respiratorio, Nervioso): da el color del globo de NODO.")]
        [SerializeField] private string theme = "Digestivo";

        private NodoBubble nodo;
        private PlayerPanel panel;
        private BossBar bossBar;
        private SecretUnlockCard secretCard;
        private TextMeshProUGUI goText;
        private TextMeshProUGUI levelText;
        private TextMeshProUGUI controlsText;
        private GameObject brainRoot;
        private HudBar brainBar;
        private BrainHealth brain;
        private GameObject bossRoot;

        private TextMeshProUGUI timerText;
        private RectTransform playerPanel, timerRoot;
        private int shownSeconds = -1;
        private RectTransform popupLayer;
        private RunStats stats;

        private PlayerController player;
        private CanvasGroup playerGroup;
        private float hudAlpha = 1f;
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
            GameplayEvents.PracticeHint += ShowPractice;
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
                panel.SetScore(stats.Score, true);
                panel.SetLives(stats.Lives, false);
            }
        }

        private void OnDisable()
        {
            PlayerController.Spawned -= Bind;
            GameplayEvents.Message -= ShowMessage;
            GameplayEvents.PracticeHint -= ShowPractice;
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
                timerRoot.anchoredPosition = new Vector2(30f, -346f);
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
            Transform root = MobileSafeArea.Content(canvas);

            // Panel del caballero (arriba a la izquierda): medallón, vida, escudo, puntos, bombas y medicamentos.
            panel = PlayerPanel.Create(root);
            playerPanel = panel.Root;

            // CONTRARRELOJ: el tiempo del nivel, en una pastilla abajo del panel (solo si ya hay récord que romper).
            Image timerFill = CartoonUI.Blob(root, "Contrarreloj", new Color(0.16f, 0.09f, 0.17f, 0.94f), new Vector2(178f, 44f), 5f, 1f, true, false);
            timerRoot = (RectTransform)timerFill.transform.parent;
            UIFactory.Place(timerRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -262f), new Vector2(178f, 44f));
            HudArt.Icon(timerRoot, "Reloj", HudArt.Clock, CartoonUI.Red, new Vector2(0f, 0.5f), new Vector2(8f, 2f), 50f);
            timerText = CartoonUI.Text(timerFill.transform, "", 24f, new Color(0.88f, 0.93f, 1f), true, TextAlignmentOptions.MidlineLeft, 0.15f);
            UIFactory.Stretch(timerText.rectTransform, 0f);
            timerText.rectTransform.offsetMin = new Vector2(44f, 0f);
            timerRoot.gameObject.SetActive(false);

            // Salud del cerebro (solo en niveles con BrainHealth, GDD 5.14).
            var brainGo = new GameObject("BrainPanel", typeof(RectTransform));
            brainGo.transform.SetParent(root, false);
            RectTransform brainPanel = (RectTransform)brainGo.transform;
            UIFactory.Place(brainPanel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -266f), new Vector2(PlayerPanel.Width, 70f));
            brainBar = HudBar.Create(brainPanel, "Brain", new Color(0.72f, 0.42f, 1f), new Vector2(PlayerPanel.Width - 62f, 30f), 5f, 0);
            UIFactory.Place((RectTransform)brainBar.transform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(62f, -48f), new Vector2(PlayerPanel.Width - 62f, 30f));
            brainBar.SetLowWarning(0.3f);
            TextMeshProUGUI brainLabel = CartoonUI.Text(brainPanel, "SALUD DEL CEREBRO", 20f, new Color(0.9f, 0.78f, 1f), true, TextAlignmentOptions.MidlineLeft, 0.2f);
            UIFactory.Place(brainLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(74f, -14f), new Vector2(PlayerPanel.Width - 80f, 26f));
            HudArt.Icon(brainPanel, "Cerebro", HudArt.Brain, CartoonUI.Pink, new Vector2(0f, 1f), new Vector2(40f, -40f), 66f);
            brainRoot = brainGo;
            brainRoot.SetActive(false);

            // Nombre del nivel (arriba al centro), con la letra del juego.
            levelText = CartoonUI.Text(root, "", 28f, new Color(1f, 0.97f, 0.92f, 0.92f), true, TextAlignmentOptions.Center, 0.2f);
            UIFactory.Place(levelText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(900f, 50f));

            // Indicaciones: el globo de NODO (arriba, con su cara y el color del sistema).
            nodo = NodoBubble.Create(root, theme);
            // "¡AVANZA! ›››"
            goText = CartoonUI.Text(root, "¡AVANZA!  ›››", 64f, CartoonUI.Yellow, true, TextAlignmentOptions.Right, 0.28f);   // la letra no trae "→"
            UIFactory.Place(goText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-60f, 120f), new Vector2(700f, 100f));
            goText.gameObject.SetActive(false);

            // Barra del jefe (abajo al centro).
            bossBar = BossBar.Create(root);
            bossRoot = bossBar.gameObject;

            // "¡NUEVO NIVEL SECRETO DESBLOQUEADO!" con la imagen del mundo (se escucha solo a GameplayEvents).
            secretCard = SecretUnlockCard.Create(root);

            // Controles (abajo, desaparece solo)
            controlsText = CartoonUI.Text(root, PlayerControls.HelpLine(), 24f, new Color(1f, 1f, 1f, 0.85f), false, TextAlignmentOptions.Center, 0.15f);
            controlsText.enableAutoSizing = true;
            controlsText.fontSizeMin = 14f;
            controlsText.fontSizeMax = 24f;
            UIFactory.Place(controlsText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 25f), new Vector2(1800f, 40f));

            // Capa para los "+100" que salen donde cae un enemigo.
            popupLayer = new GameObject("Puntos", typeof(RectTransform)).GetComponent<RectTransform>();
            popupLayer.SetParent(root, false);
            UIFactory.Stretch(popupLayer);
            if (MobileInput.Enabled)
            {
                controlsText.gameObject.SetActive(false);
                playerPanel.localScale = Vector3.one * .83f;
                bossBar.Root.localScale = Vector3.one * .65f;
                secretCard.SetBaseScale(.82f);
                nodo.transform.localScale = Vector3.one * .82f;
                MobilePad.Create(root);
            }
        }

        // ---------- Puntaje y vidas ----------

        private void OnScoreChanged(int score) => panel.SetScore(score, false);

        private void OnLivesChanged(int lives) => panel.SetLives(lives, true);

        private void OnPointsPopup(Vector2 where)
        {
            if (stats == null || popupLayer == null) return;
            if (MobileInput.Enabled && (popupLayer.childCount > 0 || bossBar.Critical)) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 screen = cam.WorldToScreenPoint(new Vector3(where.x, where.y + 1f, 0f));
            if (screen.z < 0f) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(popupLayer, screen, null, out Vector2 local)) return;
            TextMeshProUGUI t = CartoonUI.Text(popupLayer, $"+{stats.LastPoints}", stats.LastPoints >= 1000 ? 54f : 38f, new Color(1f, 0.88f, 0.35f), true, TextAlignmentOptions.Center, 0.25f);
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
            panel.Bind(p);
        }

        private void Unbind()
        {
            if (panel != null) panel.Unbind();
            player = null;
        }

        private void OnBrainChanged(float current, float max) => brainBar.SetValue(max > 0f ? current / max : 0f);

        // Si cambias de teclado a control (o cambias una tecla en el menú), la ayuda dice los botones nuevos.
        private void RefreshControlsHint()
        {
            if (controlsText != null) controlsText.text = PlayerControls.HelpLine();
            if (panel != null) panel.RefreshControls();
        }

        private void ShowPractice(Practice action, string text) => nodo.ShowPractice(action, PlayerControls.Format(text));

        private void ShowMessage(string text)
        {
            nodo.Show(PlayerControls.Format(text));   // {saltar}, {disparar}... = tu tecla o botón
        }

        private void OnBossStarted(string bossName, EnemyHealth health) => bossBar.Show(bossName, health);

        /// <summary>El jefe cambia el texto de su barra (fase, resistencia) sin volver a llenarla.</summary>
        private void OnBossNameChanged(string bossName)
        {
            if (bossBar != null) bossBar.SetName(bossName);
        }

        private void OnBossEnded() => bossBar.Hide();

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

            // Herpes de la memoria: el panel del jugador se esconde unos segundos (hay aviso y vuelve solo).
            float wantAlpha = PlayerAfflictions.HudHidden ? 0.06f : 1f;
            hudAlpha = Mathf.MoveTowards(hudAlpha, wantAlpha, dt * 3f);
            if (playerPanel != null && (hudAlpha < 0.999f || playerGroup != null))
            {
                if (playerGroup == null) playerGroup = playerPanel.GetComponent<CanvasGroup>();
                if (playerGroup == null) playerGroup = playerPanel.gameObject.AddComponent<CanvasGroup>();
                playerGroup.alpha = hudAlpha;
            }

            // Contrarreloj (solo cambia el texto cuando cambia el segundo).
            if (timerText != null)
            {
                // Solo cuando ya terminaste el nivel alguna vez (hay récord que romper): la primera vez se juega sin presión.
                LevelManager lm = LevelManager.Current;
                bool hasRecord = GameSession.CurrentLevel != null && GameSession.Save.BestTime(GameSession.CurrentLevel.id) > 0f;
                int secs = lm != null && lm.CanRecordTime && hasRecord ? Mathf.FloorToInt(lm.Elapsed) : -1;
                if (secs != shownSeconds)
                {
                    shownSeconds = secs;
                    timerText.text = secs >= 0 ? GameSession.FormatTime(secs) : "";
                    timerRoot.gameObject.SetActive(secs >= 0);
                }
            }

            if (MobileInput.Enabled)
                nodo.DeferAmbient = bossBar.Critical || (player != null && player.Health.Health01 < .25f);
            if (goTimer > 0f)
            {
                goTimer -= dt;
                float blink = Mathf.PingPong(Time.unscaledTime * 3f, 1f);
                goText.alpha = 0.55f + 0.45f * blink;
                goText.rectTransform.anchoredPosition = new Vector2(-60f + Mathf.Sin(Time.unscaledTime * 7f) * 10f, 120f);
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
            ScreenRegions.SetScreen(timerText, timerRoot, pad);
            if (levelText != null && !string.IsNullOrEmpty(levelText.text)) ScreenRegions.SetScreen(levelText, levelText.rectTransform, pad);
            else ScreenRegions.Clear(levelText);
            ScreenRegions.SetScreen(bossRoot, bossBar != null ? bossBar.Root : null, pad);
            ScreenRegions.SetScreen(goText, goText != null ? goText.rectTransform : null, pad);
            if (controlsText != null && controlsText.isActiveAndEnabled && controlsTimer > 0.05f) ScreenRegions.SetScreen(controlsText, controlsText.rectTransform, pad);
            else ScreenRegions.Clear(controlsText);
        }
    }
}
