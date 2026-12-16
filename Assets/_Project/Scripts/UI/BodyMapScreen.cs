using System.Collections;
using System.Collections.Generic;
using HealingKnight.Core.Flow;
using HealingKnight.Core.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HealingKnight.UI
{
    /// <summary>
    /// Mapa del cuerpo: los sistemas (I–IV) y sus órganos (niveles) según el progreso guardado.
    /// Jerarquía de la pantalla: título y fórmulas, tarjetas de sistemas con el siguiente órgano resaltado,
    /// y ayuda de controles abajo. El siguiente órgano queda seleccionado para entrar directamente.
    /// Estados con palabra + icono (no solo color): Desinfectado (palomita), En curso (avance), Bloqueado (candado).
    /// Los efectos de letra (contorno y sombra) solo van en títulos y botones principales; lo demás es texto limpio.
    /// Todo sale del GameCatalog: agregar un sistema o nivel no requiere tocar esta pantalla.
    /// </summary>
    public class BodyMapScreen : MonoBehaviour
    {
        [Header("Arte (lo pone SceneSetup)")]
        [SerializeField] private Font titleFont;
        [SerializeField] private Font bodyFont;
        [SerializeField] private Sprite[] microbes;
        [Tooltip("Foto de cada nivel (su fondo pintado), en el mismo orden que 'levelIds'.")]
        [SerializeField] private string[] levelIds;
        [SerializeField] private Sprite[] levelArt;

        private static readonly Color Panel = new Color(0.1f, 0.04f, 0.08f, 1f);
        private static readonly Color TextSoft = new Color(1f, 0.9f, 0.92f, 1f);
        private static readonly Color TextDim = new Color(0.85f, 0.8f, 0.84f, 1f);

        private Button focus;
        private LevelData nextLevel;

        private void Awake()
        {
            Time.timeScale = 1f;
            CartoonUI.SetFonts(titleFont, bodyFont);
            Build();
        }

        private void Start() => UIFactory.Select(focus);

        private void Update()
        {
            if (BestiaryScreen.IsOpen) return;
            bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                        || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
            if (back) GameSession.GoToMainMenu();
        }

        private Sprite ArtFor(LevelData level)
        {
            if (level == null || levelIds == null || levelArt == null) return null;
            for (int i = 0; i < levelIds.Length && i < levelArt.Length; i++)
                if (levelIds[i] == level.id) return levelArt[i];
            return null;
        }

        private void Build()
        {
            Canvas canvas = UIFactory.CreateCanvas("BodyMap Canvas", 0, transform);
            Image bg = UIFactory.Panel(MobileSafeArea.Content(canvas), "Fondo", new Color(0.16f, 0.05f, 0.11f, 1f));
            UIFactory.Stretch(bg.rectTransform);
            Image glow = CartoonUI.Image(MobileSafeArea.Content(canvas), "Luz", CartoonUI.Glow, new Color(0.9f, 0.3f, 0.45f, 0.18f));
            UIFactory.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(2200f, 1400f));
            Image vig = CartoonUI.Image(MobileSafeArea.Content(canvas), "Viñeta", CartoonUI.Vignette, new Color(0.04f, 0f, 0.02f, 0.9f));
            UIFactory.Stretch(vig.rectTransform, -200f);

            GameCatalog catalog = GameSession.Catalog;
            ProgressService progress = GameSession.Progress;
            if (catalog == null || progress == null)
            {
                var error = CartoonUI.Text(MobileSafeArea.Content(canvas), "Falta el GameCatalog. Ejecuta 'Healing Knight > Crear proyecto base'.", 36f, Color.red, false, TextAlignmentOptions.Center, 0f);
                UIFactory.Place(error.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600f, 200f));
                return;
            }

            FindNextMission(catalog, progress);

            // 3) Título discreto y fórmulas (arriba).
            TextMeshProUGUI title = CartoonUI.Text(MobileSafeArea.Content(canvas), "MAPA DEL CUERPO", 44f, CartoonUI.Cream, true, TextAlignmentOptions.Left, 0.18f);
            UIFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(250f, -30f), new Vector2(600f, 60f));
            TextMeshProUGUI patient = CartoonUI.Text(MobileSafeArea.Content(canvas), "Paciente 001  ·  elige un órgano para entrar", 22f, TextDim, false, TextAlignmentOptions.Left, 0f);
            UIFactory.Place(patient.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(252f, -86f), new Vector2(700f, 34f));
            BuildFormulas(MobileSafeArea.Content(canvas), GameSession.Save.formulas.Count, catalog.systems.Count);

            // Puntaje: suma de los mejores puntajes de cada nivel y, si vienes de terminar uno, cuánto hiciste.
            string scoreLine = $"Puntaje total (récords): {GameSession.Save.TotalBestScore():000000}";
            if (GameSession.LastLevelScore > 0)
                scoreLine += $"   ·   Último nivel: {GameSession.LastLevelScore:000000}" + (GameSession.LastLevelWasRecord ? "  <color=#FFD54A>¡NUEVO RÉCORD!</color>" : "") +
                    (GameSession.LastLevelTime > 0f ? $"   ·   Tiempo: {GameSession.FormatTime(GameSession.LastLevelTime)}" +
                        (GameSession.LastLevelTimeWasRecord ? "  <color=#FFD54A>¡RÉCORD DE TIEMPO!</color>" : "") : "");
            TextMeshProUGUI scoreText = CartoonUI.Text(MobileSafeArea.Content(canvas), scoreLine, 22f, CartoonUI.Yellow, false, TextAlignmentOptions.Left, 0f);
            UIFactory.Place(scoreText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(252f, -120f), new Vector2(1100f, 34f));

            Button back = CartoonUI.Button(MobileSafeArea.Content(canvas), "Menú", GameSession.GoToMainMenu, new Vector2(180f, 70f), new Color(0.42f, 0.25f, 0.4f), 28f);
            UIFactory.Place((RectTransform)back.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(180f, 70f));
            Button bestiary = null;
            bestiary = CartoonUI.Button(MobileSafeArea.Content(canvas), "Bestiario", () => BestiaryScreen.Open(() => UIFactory.Select(bestiary)),
                new Vector2(240f, 66f), new Color(0.35f, 0.55f, 0.6f), 28f);
            UIFactory.Place((RectTransform)bestiary.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -112f), new Vector2(240f, 66f));

            // 2) Tarjetas.
            var row = new GameObject("Sistemas", typeof(RectTransform));
            row.transform.SetParent(MobileSafeArea.Content(canvas), false);
            UIFactory.Place(UIFactory.Rect(row), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(1800f, 700f));
            UIFactory.HorizontalLayout(row, 28f);
            SystemData previous = null;
            foreach (SystemData system in catalog.systems)
            {
                if (system == null) continue;
                BuildSystemCard(row.transform, system, progress, previous);
                previous = system;
            }

            // Ayuda de controles.
            TextMeshProUGUI help = CartoonUI.Text(MobileSafeArea.Content(canvas), HealingKnight.Gameplay.Player.MobileInput.Enabled ? "Toca un órgano para entrar" : "Flechas / stick: elegir     Enter / A: entrar     Esc / B: menú", 20f, new Color(1f, 1f, 1f, 0.55f), false, TextAlignmentOptions.Center, 0f);
            UIFactory.Place(help.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(1400f, 30f));

            if (focus == null) focus = back;

            // JEFE FINAL: el Paciente 000 (arriba). Al terminar los cuatro sistemas sale la ALERTA (una vez) y, al vencerlo,
            // el FINAL con los créditos.
            LevelData final = catalog.finalLevel;
            if (final != null) BuildFinalButton(MobileSafeArea.Content(canvas), final, progress);
            if (final != null && progress.IsLevelCompleted(final))
            {
                if (!GameSession.Save.finalEndingSeen) BuildEnding(MobileSafeArea.Content(canvas), catalog);
            }
            else if (final != null && progress.IsFinalUnlocked() && !GameSession.Save.finalAlertSeen) BuildFinalAlert(MobileSafeArea.Content(canvas), final);
            else if (final == null)
            {
                // Sin jefe final en el catálogo (proyecto viejo): el final de siempre al terminar los cuatro sistemas.
                bool allDone = catalog.systems.Count > 0 && catalog.systems.TrueForAll(sys => sys == null || progress.IsSystemCompleted(sys));
                if (allDone && !GameSession.Save.endingSeen) BuildEnding(MobileSafeArea.Content(canvas), catalog);
            }

            Image fade = UIFactory.Panel(MobileSafeArea.Content(canvas), "Fundido", Color.black);
            UIFactory.Stretch(fade.rectTransform);
            fade.raycastTarget = false;
            fade.gameObject.AddComponent<UIFadeIn>();
        }

        // ================================================================== jefe final y final del juego

        private static readonly Color FinalPurple = new Color(0.62f, 0.28f, 0.88f);

        /// <summary>
        /// CRÉDITOS del final. Edítalos aquí (cada renglón es una línea; &lt;b&gt;negritas&lt;/b&gt; para los nombres y
        /// &lt;size=130%&gt; para los títulos). Se ven pasando de abajo hacia arriba al elegir "Créditos".
        /// </summary>
        public const string Credits =
            "<size=150%><b>HEALING KNIGHT</b></size>\n" +
            "Un viaje por el cuerpo humano\n\n\n" +
            "<size=120%><b>Creado por</b></size>\n" +
            "<size=130%><b>" + Firma.Creador + "</b></size>\n\n\n" +
            "<size=120%><b>Idea, diseño y dirección</b></size>\n" +
            "<b>" + Firma.Creador + "</b>\n\n" +
            "<size=120%><b>Programación</b></size>\n" +
            "<b>" + Firma.Creador + "</b>\n\n" +
            "<size=120%><b>Arte de personajes, jefes y fondos</b></size>\n" +
            "<b>" + Firma.Creador + "</b>\n\n" +
            "<size=120%><b>Música y sonidos</b></size>\n" +
            "<b>" + Firma.Creador + "</b>\n\n" +
            "<size=120%><b>Pruebas</b></size>\n" +
            "<b>" + Firma.Creador + "</b>\n\n" +
            "<size=120%><b>Gracias a</b></size>\n" +
            "Todos los que jugaron, probaron y opinaron\n\n\n" +
            "Información educativa: solo un MÉDICO puede decir qué tienes y qué medicina tomar.\n" +
            "Nunca te automediques.\n\n\n" +
            "<size=130%><b>¡Gracias por jugar!</b></size>";

        private Button finalButton;

        /// <summary>
        /// Botón del PACIENTE 000 (arriba, entre el título y las fórmulas): con candado hasta terminar los cuatro sistemas,
        /// morado y resaltado cuando se abre, con palomita al vencerlo.
        /// </summary>
        private void BuildFinalButton(Transform parent, LevelData final, ProgressService progress)
        {
            bool unlocked = progress.IsFinalUnlocked();
            bool done = progress.IsLevelCompleted(final);
            Color color = done ? Color.Lerp(FinalPurple, Panel, 0.45f) : unlocked ? FinalPurple : new Color(0.3f, 0.26f, 0.32f);
            Button button = CartoonUI.Button(parent, "", () => GameSession.StartLevel(final), new Vector2(420f, 84f), color, 26f);
            UIFactory.Place((RectTransform)button.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(120f, -26f), new Vector2(420f, 84f));
            button.interactable = unlocked && final.HasScene;
            finalButton = button;
            if (unlocked && !done)
            {
                CartoonButton juicy = button.GetComponent<CartoonButton>();
                if (juicy != null) juicy.Highlight = true;
                focus = button;   // la siguiente misión
            }
            Transform body = button.transform.Find("Relleno");
            if (body == null) return;

            var icon = new GameObject("Icono", typeof(RectTransform));
            icon.transform.SetParent(body, false);
            UIFactory.Place(UIFactory.Rect(icon), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(42f, 0f), new Vector2(46f, 46f));
            if (done) CartoonUI.CheckMark(icon.transform, 40f);
            else if (!unlocked) CartoonUI.Padlock(icon.transform, 40f, TextDim);
            else
            {
                // El núcleo morado del Homúnculo.
                Image ring = CartoonUI.Image(icon.transform, "Borde", CartoonUI.Circle, CartoonUI.Outline);
                UIFactory.Stretch(ring.rectTransform);
                Image core = CartoonUI.Image(icon.transform, "Nucleo", CartoonUI.Circle, new Color(0.88f, 0.45f, 1f));
                UIFactory.Stretch(core.rectTransform, 5f);
            }

            TextMeshProUGUI text = body.GetComponentInChildren<TextMeshProUGUI>();
            if (text == null) return;
            text.outlineWidth = 0f;
            text.fontMaterial.DisableKeyword(ShaderUtilities.Keyword_Underlay);
            string sub = done ? "Extirpado" : unlocked ? "¡JEFE FINAL!" : "Termina los 4 sistemas";
            string subColor = done ? "C9FFD8" : unlocked ? "FFE27A" : "DDD5DB";
            text.text = $"PACIENTE 000\n<size=68%><color=#{subColor}>{sub}</color></size>";
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.color = unlocked || done ? Color.white : TextDim;
            text.rectTransform.offsetMin = new Vector2(80f, 0f);
            text.rectTransform.offsetMax = new Vector2(-10f, 0f);
            text.lineSpacing = -12f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMin = 15f;
            text.fontSizeMax = 26f;
        }

        /// <summary>
        /// ALERTA (una sola vez, al terminar los cuatro sistemas): NODO encontró algo más en los análisis. Abre el jefe final.
        /// </summary>
        private void BuildFinalAlert(Transform parent, LevelData final)
        {
            Button behind = finalButton != null ? finalButton : focus;
            Image shade = UIFactory.Panel(parent, "AlertaPaciente000", new Color(0.06f, 0.01f, 0.07f, 0.95f));
            UIFactory.Stretch(shade.rectTransform);
            Image glow = CartoonUI.Image(shade.transform, "Luz", CartoonUI.Glow, new Color(0.75f, 0.3f, 1f, 0.35f));
            UIFactory.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1600f, 900f));

            Sprite face = Resources.Load<Sprite>("Nodo/Nodo_Alerta");
            if (face != null)
            {
                Image nodo = CartoonUI.Image(shade.transform, "Nodo", face, Color.white);
                nodo.preserveAspect = true;
                UIFactory.Place(nodo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(190f, 190f));
            }

            TextMeshProUGUI title = CartoonUI.Text(shade.transform, "¡ALERTA, CABALLERO!", 72f, new Color(1f, 0.6f, 0.9f), true, TextAlignmentOptions.Center, 0.2f);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -262f), new Vector2(1600f, 100f));

            string story =
                "Los cuatro sistemas están limpios... pero en los análisis del paciente apareció algo más.\n\n" +
                "No es un germen y no vino de fuera: son células del PROPIO cuerpo que dejaron de obedecer y no paran de crecer. " +
                "Y ya mandaron pedacitos a otros órganos.\n\n" +
                "Le pusimos un nombre: <b><color=#D98CFF>PACIENTE 000</color></b>. Es lo último que falta... y lo más difícil. " +
                "Ahí vas a necesitar TODO lo que aprendiste en el viaje.";
            TextMeshProUGUI body = CartoonUI.Text(shade.transform, story, 30f, TextSoft, false, TextAlignmentOptions.Center, 0f);
            body.enableAutoSizing = true;
            body.fontSizeMin = 20f;
            body.fontSizeMax = 30f;
            UIFactory.Place(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(1400f, 380f));

            Button go = CartoonUI.Button(shade.transform, "¡Vamos!", () =>
            {
                MarkAlertSeen();
                GameSession.StartLevel(final);
            }, new Vector2(360f, 84f), FinalPurple, 34f);
            UIFactory.Place((RectTransform)go.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-210f, 80f), new Vector2(360f, 84f));
            Button later = CartoonUI.Button(shade.transform, "Después", () =>
            {
                MarkAlertSeen();
                Destroy(shade.gameObject);
                UIFactory.Select(behind);
            }, new Vector2(300f, 84f), new Color(0.42f, 0.25f, 0.4f), 30f);
            UIFactory.Place((RectTransform)later.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(210f, 80f), new Vector2(300f, 84f));
            go.interactable = final.HasScene;
            focus = go;
        }

        private static void MarkAlertSeen()
        {
            GameSession.Save.finalAlertSeen = true;
            SaveSystem.Write(GameSession.Save);
        }

        /// <summary>
        /// Pantalla del FINAL: el paciente está sano. Las luces de los cuatro sistemas (y la del Paciente 000) se encienden
        /// una por una; cuenta qué hizo el caballero, recuerda que solo un médico puede recetar y ofrece los CRÉDITOS.
        /// </summary>
        private void BuildEnding(Transform parent, GameCatalog catalog)
        {
            Button behind = finalButton != null ? finalButton : focus;
            bool withFinal = catalog.finalLevel != null;
            Image shade = UIFactory.Panel(parent, "Final", new Color(0.05f, 0.01f, 0.04f, 0.95f));
            UIFactory.Stretch(shade.rectTransform);
            Image glow = CartoonUI.Image(shade.transform, "Luz", CartoonUI.Glow, new Color(1f, 0.75f, 0.45f, 0.35f));
            UIFactory.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 160f), new Vector2(1600f, 900f));

            TextMeshProUGUI title = CartoonUI.Text(shade.transform, "¡PACIENTE 001: SANO!", 76f, CartoonUI.Cream, true, TextAlignmentOptions.Center, 0.2f);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1600f, 110f));

            // Las luces de los sistemas (y el Paciente 000) se encienden una por una.
            var row = new GameObject("LucesSistemas", typeof(RectTransform));
            row.transform.SetParent(shade.transform, false);
            UIFactory.Place(UIFactory.Rect(row), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(1600f, 150f));
            UIFactory.HorizontalLayout(row, 24f);
            var lights = new List<Image>();
            var colors = new List<Color>();
            foreach (SystemData s in catalog.systems)
                if (s != null) AddLight(row.transform, s.displayName.Replace("Sistema ", ""), s.mapColor, lights, colors);
            if (withFinal) AddLight(row.transform, "Paciente 000", FinalPurple, lights, colors);
            StartCoroutine(LightUp(lights, colors));

            string story =
                "Los patógenos entraron en cápsulas y se escondieron en todo el cuerpo... y el caballero los fue a buscar uno por uno.\n\n" +
                "<b>Digestivo:</b> sacaste a H. pylori del estómago, a la tenia y a la lombriz de los intestinos.\n" +
                "<b>Respiratorio:</b> limpiaste la nariz, la tráquea y los pulmones (¡hasta la tuberculosis!).\n" +
                "<b>Nervioso:</b> protegiste la médula, el cerebro y el hipocampo de la rabia.\n" +
                "<b>Circulatorio:</b> filtraste el bazo, le devolviste el ritmo al corazón y deshiciste el gran trombo.\n" +
                (withFinal ? "<b>Paciente 000:</b> y al final venciste al Homúnculo, un tumor hecho con las células del propio paciente, hasta en sus metástasis. " +
                    "(En la vida real el cáncer son muchas enfermedades distintas y no hay una sola cura: por eso se estudia tanto y detectarlo a tiempo importa tanto.)\n" : "") +
                "\nRecuerda: en la vida real solo un MÉDICO puede decir qué tienes y qué medicina tomar. Lo demás depende de ti: " +
                "lávate las manos, come bien, muévete, vacúnate, cuídate del sol y descansa.";
            TextMeshProUGUI body = CartoonUI.Text(shade.transform, story, 28f, TextSoft, false, TextAlignmentOptions.Center, 0f);
            body.enableAutoSizing = true;
            body.fontSizeMin = 18f;
            body.fontSizeMax = 28f;
            UIFactory.Place(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(1500f, 470f));

            TextMeshProUGUI thanks = CartoonUI.Text(shade.transform, "¡Gracias por jugar Healing Knight!  ·  Te faltan secretos y fichas del bestiario por encontrar.",
                24f, CartoonUI.Sky, false, TextAlignmentOptions.Center, 0f);
            UIFactory.Place(thanks.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 180f), new Vector2(1600f, 40f));

            Button credits = CartoonUI.Button(shade.transform, "Créditos", () => ShowCredits(shade.transform), new Vector2(320f, 84f), new Color(0.35f, 0.45f, 0.7f), 32f);
            UIFactory.Place((RectTransform)credits.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-250f, 70f), new Vector2(320f, 84f));
            Button close = CartoonUI.Button(shade.transform, "Seguir explorando", () =>
            {
                GameSession.Save.endingSeen = true;
                GameSession.Save.finalEndingSeen = true;
                SaveSystem.Write(GameSession.Save);
                Destroy(shade.gameObject);
                UIFactory.Select(behind);
            }, new Vector2(440f, 84f), new Color(0.3f, 0.6f, 0.45f), 34f);
            UIFactory.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(170f, 70f), new Vector2(440f, 84f));
            focus = close;
        }

        /// <summary>Una "luz" del final: círculo apagado con el nombre abajo (LightUp la enciende con su color).</summary>
        private static void AddLight(Transform row, string label, Color color, List<Image> lights, List<Color> colors)
        {
            var item = new GameObject("Luz_" + label, typeof(RectTransform));
            item.transform.SetParent(row, false);
            UIFactory.Rect(item).sizeDelta = new Vector2(250f, 150f);
            Image halo = CartoonUI.Image(item.transform, "Halo", CartoonUI.Glow, new Color(color.r, color.g, color.b, 0f));
            UIFactory.Place(halo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -48f), new Vector2(190f, 190f));
            Image ring = CartoonUI.Image(item.transform, "Borde", CartoonUI.Circle, CartoonUI.Outline);
            UIFactory.Place(ring.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -48f), new Vector2(92f, 92f));
            Image fill = CartoonUI.Image(ring.transform, "Luz", CartoonUI.Circle, new Color(0.2f, 0.16f, 0.2f));
            UIFactory.Stretch(fill.rectTransform, 7f);
            TextMeshProUGUI name = CartoonUI.Text(item.transform, label, 24f, TextDim, false, TextAlignmentOptions.Center, 0f);
            name.enableAutoSizing = true;
            name.fontSizeMin = 16f;
            name.fontSizeMax = 24f;
            UIFactory.Place(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(250f, 40f));
            lights.Add(fill);
            colors.Add(color);
        }

        /// <summary>Enciende las luces una por una (con un saltito y su halo). Corre en tiempo real.</summary>
        private static IEnumerator LightUp(List<Image> lights, List<Color> colors)
        {
            yield return new WaitForSecondsRealtime(0.6f);
            for (int i = 0; i < lights.Count; i++)
            {
                Image fill = lights[i];
                if (fill == null) yield break;
                Transform ring = fill.transform.parent;
                Image halo = ring.parent.Find("Halo")?.GetComponent<Image>();
                TextMeshProUGUI name = ring.parent.GetComponentInChildren<TextMeshProUGUI>();
                Color from = fill.color, to = colors[i];
                float k = 0f;
                while (k < 1f)
                {
                    if (fill == null) yield break;
                    k = Mathf.Min(1f, k + Time.unscaledDeltaTime / 0.45f);
                    fill.color = Color.Lerp(from, to, k);
                    float pop = 1f + Mathf.Sin(k * Mathf.PI) * 0.25f;
                    ring.localScale = new Vector3(pop, pop, 1f);
                    if (halo != null) halo.color = new Color(to.r, to.g, to.b, 0.55f * k);
                    if (name != null) name.color = Color.Lerp(TextDim, CartoonUI.Cream, k);
                    yield return null;
                }
                yield return new WaitForSecondsRealtime(0.25f);
            }
        }

        /// <summary>Los CRÉDITOS (const Credits) pasando de abajo hacia arriba, con un botón para volver.</summary>
        private void ShowCredits(Transform parent)
        {
            Button behind = focus;
            Image shade = UIFactory.Panel(parent, "Creditos", new Color(0.03f, 0.01f, 0.03f, 0.97f));
            UIFactory.Stretch(shade.rectTransform);
            var view = new GameObject("Vista", typeof(RectTransform));
            view.transform.SetParent(shade.transform, false);
            RectTransform vr = UIFactory.Place(UIFactory.Rect(view), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1400f, 860f));
            view.AddComponent<RectMask2D>();
            TextMeshProUGUI roll = CartoonUI.Text(view.transform, Credits, 34f, CartoonUI.Cream, false, TextAlignmentOptions.Top, 0f);
            RectTransform rr = roll.rectTransform;
            rr.anchorMin = new Vector2(0f, 1f);
            rr.anchorMax = new Vector2(1f, 1f);
            rr.pivot = new Vector2(0.5f, 1f);
            rr.sizeDelta = new Vector2(0f, 2400f);
            Button back = null;
            back = CartoonUI.Button(shade.transform, "Volver", () =>
            {
                Destroy(shade.gameObject);
                UIFactory.Select(behind);
            }, new Vector2(280f, 80f), new Color(0.42f, 0.25f, 0.4f), 30f);
            UIFactory.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(280f, 80f));
            UIFactory.Select(back);
            StartCoroutine(RollCredits(roll, vr));
        }

        private static IEnumerator RollCredits(TextMeshProUGUI roll, RectTransform view)
        {
            yield return null;   // que TMP mida el texto
            if (roll == null) yield break;
            float height = Mathf.Max(roll.preferredHeight, 100f);
            RectTransform rr = roll.rectTransform;
            rr.sizeDelta = new Vector2(0f, height);
            float from = -view.rect.height, to = height;   // entra por abajo y sale por arriba
            float y = from;
            while (roll != null)
            {
                y += 70f * Time.unscaledDeltaTime;
                if (y > to) y = from;   // vuelve a empezar
                rr.anchoredPosition = new Vector2(0f, y);
                yield return null;
            }
        }

        /// <summary>El primer órgano jugable que no se ha completado (en el orden del catálogo).</summary>
        private void FindNextMission(GameCatalog catalog, ProgressService progress)
        {
            foreach (SystemData system in catalog.systems)
            {
                if (system == null || !progress.IsSystemUnlocked(system)) continue;
                foreach (LevelData level in system.levels)
                {
                    if (level == null || level.hidden || !progress.IsLevelVisible(level)) continue;
                    if (progress.IsLevelPlayable(level) && !progress.IsLevelCompleted(level))
                    {
                        nextLevel = level;
                        return;
                    }
                }
            }
        }

        /// <summary>Contador de fórmulas: una cápsula por sistema, llena si ya obtuviste su fórmula.</summary>
        private void BuildFormulas(Transform parent, int got, int total)
        {
            var box = new GameObject("Formulas", typeof(RectTransform));
            box.transform.SetParent(parent, false);
            UIFactory.Place(UIFactory.Rect(box), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(560f, 56f));
            UIFactory.HorizontalLayout(box, 10f);
            TextMeshProUGUI label = CartoonUI.Text(box.transform, $"Fórmulas {got}/{total}", 24f, CartoonUI.Sky, false, TextAlignmentOptions.Right, 0f);
            label.rectTransform.sizeDelta = new Vector2(190f, 56f);
            for (int i = 0; i < total; i++)
            {
                bool on = i < got;
                Image pill = CartoonUI.Blob(box.transform, "Capsula", on ? CartoonUI.Sky : new Color(0.28f, 0.2f, 0.28f), new Vector2(70f, 36f), 5f, 0.5f, false, on);
                if (!on) continue;
                Image half = CartoonUI.Image(pill.transform, "Mitad", CartoonUI.Rounded, CartoonUI.Cream, true, 0.35f);
                RectTransform hr = half.rectTransform;
                hr.anchorMin = new Vector2(0.5f, 0f); hr.anchorMax = Vector2.one; hr.offsetMin = hr.offsetMax = Vector2.zero;
            }
        }

        private void BuildSystemCard(Transform parent, SystemData system, ProgressService progress, SystemData previous)
        {
            bool unlocked = progress.IsSystemUnlocked(system);
            bool completed = progress.IsSystemCompleted(system);
            Color tone = unlocked ? system.mapColor : CartoonUI.Locked;
            Color cardColor = unlocked ? Color.Lerp(system.mapColor, Panel, 0.68f) : new Color(0.22f, 0.2f, 0.23f, 1f);

            // Cuenta de órganos (sin los secretos que aún no aparecen).
            int total = 0, done = 0;
            foreach (LevelData l in system.levels)
            {
                if (l == null || !progress.IsLevelVisible(l)) continue;
                total++;
                if (progress.IsLevelCompleted(l)) done++;
            }

            const float W = 420f, H = 700f, Pad = 18f;
            Image card = CartoonUI.Blob(parent, "Sistema_" + system.id, cardColor, new Vector2(W, H), 7f, 1.1f);
            Transform c = card.transform;

            // Pintura del primer órgano arriba.
            Sprite header = null;
            foreach (LevelData l in system.levels) { header = ArtFor(l); if (header != null) break; }
            var top = new GameObject("Portada", typeof(RectTransform));
            top.transform.SetParent(c, false);
            RectTransform tr = UIFactory.Rect(top);
            UIFactory.Place(tr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -Pad), new Vector2(W - Pad * 2f - 14f, 150f));
            Image frame = CartoonUI.Image(top.transform, "Marco", CartoonUI.Rounded, CartoonUI.Outline, true, 0.6f);
            UIFactory.Stretch(frame.rectTransform);
            Image maskImg = CartoonUI.Image(top.transform, "Mascara", CartoonUI.Rounded, Color.Lerp(tone, Color.black, 0.5f), true, 0.5f);
            UIFactory.Stretch(maskImg.rectTransform, 5f);
            maskImg.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            if (header != null && unlocked) CartoonUI.Cover(maskImg.transform, header, new Vector2(W - Pad * 2f - 24f, 140f));
            if (!unlocked) CartoonUI.Padlock(maskImg.transform, 82f, new Color(0.75f, 0.72f, 0.76f));

            // Número del sistema en una insignia, en la esquina de la pintura.
            TextMeshProUGUI num = CartoonUI.Badge(c, system.mapNumber, tone, 70f, system.mapNumber.Length > 2 ? 28f : 34f);
            UIFactory.Place((RectTransform)num.transform.parent.parent, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(Pad + 26f, -Pad - 8f), new Vector2(70f, 70f));

            TextMeshProUGUI name = CartoonUI.Text(c, system.displayName, 32f, unlocked ? CartoonUI.Cream : TextDim, true, TextAlignmentOptions.Center, unlocked ? 0.12f : 0f);
            UIFactory.Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -Pad - 162f), new Vector2(W - 30f, 44f));

            // Estado: icono + palabra + explicación corta.
            string status, detail;
            Color chip;
            if (completed) { status = "Desinfectado"; detail = "Fórmula obtenida"; chip = new Color(0.2f, 0.55f, 0.35f); }
            else if (unlocked) { status = $"En curso  {done}/{total}"; detail = "Limpia todos sus órganos"; chip = new Color(0.62f, 0.2f, 0.28f); }
            else { status = "Bloqueado"; detail = previous != null ? $"Termina: {previous.displayName}" : "Aún no disponible"; chip = new Color(0.34f, 0.31f, 0.35f); }

            Image pill = CartoonUI.Blob(c, "Estado", chip, new Vector2(W - 70f, 46f), 5f, 0.5f, false, false);
            UIFactory.Place((RectTransform)pill.transform.parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -Pad - 212f), new Vector2(W - 70f, 46f));
            var icon = new GameObject("Icono", typeof(RectTransform));
            icon.transform.SetParent(pill.transform, false);
            UIFactory.Place(UIFactory.Rect(icon), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(26f, 0f), new Vector2(30f, 30f));
            if (completed) CartoonUI.CheckMark(icon.transform, 26f);
            else if (!unlocked) CartoonUI.Padlock(icon.transform, 28f, TextDim);
            else ProgressDots(icon.transform, done, total);
            TextMeshProUGUI st = CartoonUI.Text(pill.transform, status, 24f, Color.white, false, TextAlignmentOptions.Center, 0f);
            UIFactory.Stretch(st.rectTransform, 2f);
            st.rectTransform.offsetMin = new Vector2(44f, 2f);

            TextMeshProUGUI det = CartoonUI.Text(c, detail, 19f, TextDim, false, TextAlignmentOptions.Center, 0f);
            UIFactory.Place(det.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -Pad - 262f), new Vector2(W - 40f, 26f));

            var column = new GameObject("Organos", typeof(RectTransform));
            column.transform.SetParent(c, false);
            UIFactory.Place(UIFactory.Rect(column), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -Pad - 300f), new Vector2(W - Pad * 2f, 360f));
            UIFactory.VerticalLayout(column, 10f, TextAnchor.UpperCenter);

            foreach (LevelData level in system.levels)
            {
                if (level == null || !progress.IsLevelVisible(level)) continue; // los secretos no se muestran
                BuildLevelRow(column.transform, level, progress, unlocked, tone, W - Pad * 2f - 12f);
            }
        }

        /// <summary>Etiqueta "¡NUEVO!" sobre la foto del nivel, que flota y late un poco.</summary>
        private static void NewTag(Transform row)
        {
            Image fill = CartoonUI.Blob(row, "Nuevo", CartoonUI.Red, new Vector2(104f, 34f), 4f, 0.6f, false, false);
            RectTransform tag = (RectTransform)fill.transform.parent;
            UIFactory.Place(tag, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(44f, -2f), new Vector2(104f, 34f));
            TextMeshProUGUI t = CartoonUI.Text(fill.transform, "¡NUEVO!", 20f, CartoonUI.Yellow, true, TextAlignmentOptions.Center, 0.2f);
            UIFactory.Stretch(t.rectTransform);
            UIBob bob = tag.gameObject.AddComponent<UIBob>();
            bob.height = 3f;
            bob.speed = 3.2f;
            bob.tilt = 4f;
        }

        /// <summary>Bolitas de avance (llenas = órganos limpios).</summary>
        private static void ProgressDots(Transform parent, int done, int total)
        {
            Image ring = CartoonUI.Image(parent, "Aro", CartoonUI.Circle, CartoonUI.Outline);
            UIFactory.Stretch(ring.rectTransform);
            Image fill = CartoonUI.Image(parent, "Avance", CartoonUI.Circle, CartoonUI.Yellow);
            UIFactory.Stretch(fill.rectTransform, 4f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = 2;
            fill.fillAmount = total > 0 ? (float)done / total : 0f;
        }

        private void BuildLevelRow(Transform parent, LevelData level, ProgressService progress, bool systemUnlocked, Color tone, float width)
        {
            bool playable = progress.IsLevelPlayable(level);
            bool done = progress.IsLevelCompleted(level);
            bool next = level == nextLevel;

            string label = level.hidden ? "Secreto: " + level.displayName : level.displayName;
            string sub = done ? "Completado" : next ? "Siguiente" : systemUnlocked && !level.HasScene ? "Próximamente" : !playable ? "Bloqueado" : "Disponible";
            float bestTime = GameSession.Save.BestTime(level.id);
            if (bestTime > 0f) sub += "  ·  " + GameSession.FormatTime(bestTime);   // contrarreloj: tu mejor tiempo

            LevelData captured = level;
            Color color = done ? Color.Lerp(tone, Panel, 0.45f) : Color.Lerp(tone, CartoonUI.Red, 0.3f);
            Button button = CartoonUI.Button(parent, "", () => GameSession.StartLevel(captured), new Vector2(width, 76f), color, 26f);
            button.interactable = playable;
            if (next && playable) focus = button;
            CartoonButton juicy = button.GetComponent<CartoonButton>();
            if (next && juicy != null) juicy.Highlight = true;
            Transform body = button.transform.Find("Relleno");

            // Foto redonda del órgano (o candado si está bloqueado).
            var photo = new GameObject("FotoOrgano", typeof(RectTransform));
            photo.transform.SetParent(body, false);
            UIFactory.Place(UIFactory.Rect(photo), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(58f, 58f));
            if (playable || done) CartoonUI.RoundPicture(photo.transform, ArtFor(level), 58f, tone);
            else
            {
                Image disc = CartoonUI.Image(photo.transform, "Disco", CartoonUI.Circle, new Color(0.18f, 0.16f, 0.19f));
                UIFactory.Stretch(disc.rectTransform);
                CartoonUI.Padlock(photo.transform, 32f, TextDim);
            }

            // Nombre y estado: texto limpio (sin contorno) para que se lea.
            TextMeshProUGUI text = body.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null)
            {
                text.outlineWidth = 0f;
                text.fontMaterial.DisableKeyword(ShaderUtilities.Keyword_Underlay);
                string subColor = done ? "C9FFD8" : next ? "FFE27A" : playable ? "FFFFFF" : "DDD5DB";
                text.text = $"{label}\n<size=70%><color=#{subColor}>{sub}</color></size>";
                text.alignment = TextAlignmentOptions.MidlineLeft;
                text.color = playable || done ? Color.white : TextDim;
                text.rectTransform.offsetMin = new Vector2(78f, 0f);
                text.rectTransform.offsetMax = new Vector2(done ? -48f : -10f, 0f);
                text.lineSpacing = -12f;   // nombre y estado más juntitos (caben sin achicarse)
                // Nombre en una línea: si no cabe se achica (antes "Intestino grueso" se partía en dos y se salía).
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.enableAutoSizing = true;
                text.fontSizeMin = 15f;
                text.fontSizeMax = 26f;
            }

            // "¡NUEVO!": nivel secreto recién desbloqueado en el que todavía no entras (se quita al entrar; se guarda).
            if (level.hidden && playable && !done && !GameSession.Save.HasVisited(level.id) && GameSession.Save.BestScore(level.id) <= 0)
                NewTag(body);

            if (done)
            {
                TextMeshProUGUI check = CartoonUI.Badge(body, "", CartoonUI.Mint, 36f, 20f);
                UIFactory.Place((RectTransform)check.transform.parent.parent, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-26f, 0f), new Vector2(36f, 36f));
                CartoonUI.CheckMark(check.transform.parent, 22f);
            }
        }
    }
}
