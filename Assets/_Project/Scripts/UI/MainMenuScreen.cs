using System;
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
    /// Menú principal y prólogo (guion técnico E01), con el estilo de caricatura del juego:
    /// fondo pintado de un órgano, microbios flotando, título con contorno grueso y botones que rebotan.
    /// El prólogo se muestra la primera vez que se juega (se puede saltar) y escribe el texto letra por letra.
    /// Si existe Art/UI/Logo.png se usa en lugar del título de texto; si existe Art/UI/Portada.png, de fondo.
    /// Los dibujos y la letra los asigna SceneSetup al crear la escena.
    /// </summary>
    public class MainMenuScreen : MonoBehaviour
    {
        [SerializeField, TextArea]
        private string[] prologuePages =
        {
            "AÑO 2060 · AURELIS NANOMEDICINA",
            "NODO: Programa Centinela. Nanobots que destruyen enfermedades desde dentro del cuerpo.",
            "CONTENCIÓN ROTA. Las enfermedades de prueba mutaron. Los medicamentos ya no las detienen.",
            "PACIENTE 001 · ESTADO CRÍTICO",
            "NODO: Healing Knight, trata cada amenaza con la medicina correcta."
        };

        [Header("Arte (lo pone SceneSetup)")]
        [SerializeField] private Font titleFont;
        [SerializeField] private Font bodyFont;
        [SerializeField] private Sprite background;
        [SerializeField] private Sprite logo;
        [SerializeField] private Sprite[] microbes;
        [SerializeField] private float charactersPerSecond = 40f;

        private GameObject menuRoot;
        private GameObject prologueRoot;
        private GameObject confirmRoot;
        private GameObject slotsRoot;
        private Transform slotList;
        private TextMeshProUGUI confirmText;
        private Button slotsButton;
        private Button slotsBackButton;
        private int pendingDelete;
        private TextMeshProUGUI prologueText;
        private TextMeshProUGUI pageCounter;
        private Button playButton;
        private Button confirmNoButton;
        private int page;
        private int prologueOpenedFrame;
        private float typed;

        private void Awake()
        {
            Time.timeScale = 1f;
            CartoonUI.SetFonts(titleFont, bodyFont);
            Canvas canvas = UIFactory.CreateCanvas("Menu Canvas", 0, transform);

            BuildBackground(MobileSafeArea.Content(canvas));
            BuildMenu(MobileSafeArea.Content(canvas));
            BuildSlots(MobileSafeArea.Content(canvas));
            BuildPrologue(MobileSafeArea.Content(canvas));
            BuildConfirm(MobileSafeArea.Content(canvas));

            Image fade = UIFactory.Panel(MobileSafeArea.Content(canvas), "Fundido", Color.black);
            UIFactory.Stretch(fade.rectTransform);
            fade.raycastTarget = false;
            fade.gameObject.AddComponent<UIFadeIn>();
        }

        private void Start() => UIFactory.Select(playButton);

        private void BuildBackground(Transform parent)
        {
            Image bg = UIFactory.Panel(parent, "Fondo", new Color(0.35f, 0.08f, 0.14f, 1f));
            UIFactory.Stretch(bg.rectTransform);
            if (background != null)
            {
                var holder = new GameObject("Pintura", typeof(RectTransform));
                holder.transform.SetParent(parent, false);
                UIFactory.Stretch(UIFactory.Rect(holder));
                holder.AddComponent<RectMask2D>();
                CartoonUI.Cover(holder.transform, background, new Vector2(1920f, 1080f) * 1.05f);
            }
            // Oscurece un poco para que se lea el texto y viñeta en las orillas.
            Image tint = UIFactory.Panel(parent, "Oscurecer", new Color(0.18f, 0.02f, 0.08f, 0.45f));
            UIFactory.Stretch(tint.rectTransform);
            tint.raycastTarget = false;

            var bugs = new GameObject("Microbios", typeof(RectTransform));
            bugs.transform.SetParent(parent, false);
            UIFactory.Stretch(UIFactory.Rect(bugs));
            bugs.AddComponent<FloatingMicrobes>().Init(microbes, 18);

            Image vig = CartoonUI.Image(parent, "Viñeta", CartoonUI.Vignette, new Color(0.1f, 0f, 0.04f, 0.85f));
            UIFactory.Stretch(vig.rectTransform, -200f);
        }

        private void BuildMenu(Transform parent)
        {
            menuRoot = new GameObject("Menu", typeof(RectTransform));
            menuRoot.transform.SetParent(parent, false);
            UIFactory.Stretch(UIFactory.Rect(menuRoot));

            // Título (o logo) que flota.
            var titleBox = new GameObject("Titulo", typeof(RectTransform));
            titleBox.transform.SetParent(menuRoot.transform, false);
            UIFactory.Place(UIFactory.Rect(titleBox), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 270f), new Vector2(1500f, 300f));
            titleBox.AddComponent<UIBob>().height = 8f;
            Image halo = CartoonUI.Image(titleBox.transform, "Halo", CartoonUI.Glow, new Color(1f, 0.5f, 0.6f, 0.35f));
            UIFactory.Place(halo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 420f));
            if (logo != null)
            {
                Image l = CartoonUI.Image(titleBox.transform, "Logo", logo, Color.white);
                l.preserveAspect = true;
                UIFactory.Stretch(l.rectTransform);
            }
            else
            {
                TextMeshProUGUI t1 = CartoonUI.Text(titleBox.transform, "HEALING", 150f, CartoonUI.Cream, true, TextAlignmentOptions.Center, 0.28f);
                UIFactory.Place(t1.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-10f, 62f), new Vector2(1400f, 170f));
                TextMeshProUGUI t2 = CartoonUI.Text(titleBox.transform, "KNIGHT", 150f, CartoonUI.Pink, true, TextAlignmentOptions.Center, 0.28f);
                UIFactory.Place(t2.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(30f, -78f), new Vector2(1400f, 170f));
                t2.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 2.5f);
            }

            // Subtítulo en una cinta.
            Image ribbon = CartoonUI.Blob(menuRoot.transform, "Cinta", new Color(0.35f, 0.08f, 0.16f, 1f), new Vector2(1400f, 70f), 6f, 1f, true, false);
            UIFactory.Place((RectTransform)ribbon.transform.parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(1400f, 70f));
            TextMeshProUGUI sub = CartoonUI.Text(ribbon.transform, "Diagnostica, elige el medicamento correcto y salva al paciente desde adentro.", 30f, CartoonUI.Cream, false, TextAlignmentOptions.Center, 0.15f);
            sub.enableAutoSizing = true; sub.fontSizeMin = 20f; sub.fontSizeMax = 30f;
            sub.textWrappingMode = TextWrappingModes.NoWrap;   // una sola línea: se achica si no cabe
            UIFactory.Stretch(sub.rectTransform, 10f);

            var column = new GameObject("Botones", typeof(RectTransform));
            column.transform.SetParent(menuRoot.transform, false);
            UIFactory.Place(UIFactory.Rect(column), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -218f), new Vector2(560f, 480f));
            UIFactory.VerticalLayout(column, 10f);

            playButton = CartoonUI.Button(column.transform, "¡JUGAR!", OnPlay, new Vector2(500f, 110f), CartoonUI.Red, 56f);
            Button bestiaryButton = null;
            bestiaryButton = CartoonUI.Button(column.transform, "Bestiario", () => BestiaryScreen.Open(() => UIFactory.Select(bestiaryButton)),
                new Vector2(420f, 62f), new Color(0.35f, 0.55f, 0.6f), 30f);
            Button controlsButton = null;
            controlsButton = CartoonUI.Button(column.transform, "Controles", () => ControlsScreen.Open(() => UIFactory.Select(controlsButton)),
                new Vector2(420f, 62f), new Color(0.95f, 0.6f, 0.25f), 30f);
            Button voicesButton = null;
            voicesButton = CartoonUI.Button(column.transform, "Sonido y diálogos", () => DialogueOptionsScreen.Open(() => UIFactory.Select(voicesButton)),
                new Vector2(420f, 62f), new Color(0.3f, 0.62f, 0.55f), 28f);
            slotsButton = CartoonUI.Button(column.transform, SlotsLabel(), ShowSlots, new Vector2(420f, 62f), new Color(0.75f, 0.35f, 0.55f), 28f);
            CartoonUI.Button(column.transform, "Salir", Quit, new Vector2(420f, 62f), new Color(0.55f, 0.3f, 0.5f), 30f);

            TextMeshProUGUI footer = CartoonUI.Text(menuRoot.transform, "PACIENTE 001  ·  AURELIS NANOMEDICINA  ·  PROGRAMA CENTINELA", 22f, new Color(1f, 0.85f, 0.88f, 0.75f), false, TextAlignmentOptions.Center, 0.12f);
            UIFactory.Place(footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(1600f, 36f));
        }

        private void BuildPrologue(Transform parent)
        {
            Image panel = UIFactory.Panel(parent, "Prologo", new Color(0.04f, 0.01f, 0.04f, 0.93f));
            UIFactory.Stretch(panel.rectTransform);
            prologueRoot = panel.gameObject;

            // Pantalla de NODO: tarjeta redonda con la insignia de la IA.
            Image card = CartoonUI.Blob(prologueRoot.transform, "Tarjeta", new Color(0.12f, 0.06f, 0.14f, 1f), new Vector2(1500f, 520f), 8f, 1.2f);
            UIFactory.Place((RectTransform)card.transform.parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(1500f, 520f));
            Sprite face = Resources.Load<Sprite>("Nodo/Nodo_Normal");   // la cara de NODO (Art/UI/Resources/Nodo)
            if (face != null)
            {
                Image nodo = CartoonUI.Image(card.transform, "NODO", face, Color.white);
                nodo.preserveAspect = true;
                UIFactory.Place(nodo.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(110f, -20f), new Vector2(190f, 190f));
                nodo.gameObject.AddComponent<UIBob>().height = 6f;
            }
            else
            {
                TextMeshProUGUI badge = CartoonUI.Badge(card.transform, "N", CartoonUI.Sky, 120f, 64f);
                UIFactory.Place((RectTransform)badge.transform.parent.parent, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(110f, -20f), new Vector2(120f, 120f));
                badge.transform.parent.parent.gameObject.AddComponent<UIBob>().height = 5f;
            }

            prologueText = CartoonUI.Text(card.transform, "", 52f, CartoonUI.Cream, false, TextAlignmentOptions.Center, 0.12f);
            UIFactory.Stretch(prologueText.rectTransform, 70f);

            pageCounter = CartoonUI.Text(card.transform, "", 24f, CartoonUI.Sky, false, TextAlignmentOptions.BottomRight, 0.1f);
            UIFactory.Stretch(pageCounter.rectTransform, 28f);

            var hint = CartoonUI.Text(prologueRoot.transform, HealingKnight.Gameplay.Player.MobileInput.Enabled ? "Toca para continuar" : "Espacio / Enter / A: continuar     Esc / Start: saltar", 26f, new Color(1f, 1f, 1f, 0.6f), false, TextAlignmentOptions.Center, 0.1f);
            UIFactory.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1400f, 40f));

            if (HealingKnight.Gameplay.Player.MobileInput.Enabled)
            {
                var size = new Vector2(240,80);
                var skip = CartoonUI.Button(prologueRoot.transform,"Saltar",FinishPrologue,size,CartoonUI.Sky,32);
                UIFactory.Place((RectTransform)skip.transform,Vector2.one,Vector2.one,new Vector2(-36,-30),size);
            }
            prologueRoot.SetActive(false);
        }

        private void BuildConfirm(Transform parent)
        {
            Image panel = UIFactory.Panel(parent, "Confirmar", new Color(0f, 0f, 0f, 0.75f));
            UIFactory.Stretch(panel.rectTransform);
            confirmRoot = panel.gameObject;

            Image card = CartoonUI.Blob(confirmRoot.transform, "Tarjeta", new Color(0.3f, 0.07f, 0.14f, 1f), new Vector2(1000f, 400f), 8f, 1.2f);
            UIFactory.Place((RectTransform)card.transform.parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 400f));

            var text = CartoonUI.Text(card.transform, "¿Borrar esta partida?", 46f, CartoonUI.Cream, true);
            confirmText = text;
            UIFactory.Place(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(900f, 140f));

            var row = new GameObject("Fila", typeof(RectTransform));
            row.transform.SetParent(card.transform, false);
            UIFactory.Place(UIFactory.Rect(row), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(860f, 110f));
            UIFactory.HorizontalLayout(row, 40f);

            CartoonUI.Button(row.transform, "Sí, borrar", () =>
            {
                GameSession.DeleteSlot(pendingDelete);
                HideConfirm();   // al cerrarse vuelve a dibujar la lista
            }, new Vector2(360f, 96f), CartoonUI.Red, 36f);
            confirmNoButton = CartoonUI.Button(row.transform, "Cancelar", HideConfirm, new Vector2(360f, 96f), new Color(0.4f, 0.65f, 0.55f), 36f);

            confirmRoot.SetActive(false);
        }

        private void OnPlay()
        {
            if (GameSession.Save.prologueSeen || prologuePages == null || prologuePages.Length == 0)
            {
                GameSession.GoToBodyMap();
                return;
            }

            menuRoot.SetActive(false);
            prologueRoot.SetActive(true);
            page = 0;
            prologueOpenedFrame = Time.frameCount;
            ShowPage();
        }

        private void ShowPage()
        {
            typed = 0f;
            prologueText.text = prologuePages[page];
            prologueText.maxVisibleCharacters = 0;
            pageCounter.text = $"{page + 1} / {prologuePages.Length}";
        }

        private void Update()
        {
            // Esc / B cierra la lista de partidas (si no está abierta la pregunta de borrar).
            if (slotsRoot != null && slotsRoot.activeSelf && !confirmRoot.activeSelf)
            {
                bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                            || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
                if (back) HideSlots();
                return;
            }
            if (prologueRoot == null || !prologueRoot.activeSelf) return;

            // Escribe letra por letra.
            int total = prologuePages[page].Length;
            if (prologueText.maxVisibleCharacters < total)
            {
                typed += Time.unscaledDeltaTime * charactersPerSecond;
                prologueText.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(typed));
            }

            if (Time.frameCount <= prologueOpenedFrame) return; // ignora la tecla que abrió el prólogo

            bool skip = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                        || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
            bool next = (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
                        || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame)
                        || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                        || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame);

            if (skip) { FinishPrologue(); return; }
            if (!next) return;

            // Si todavía se está escribiendo, la primera tecla muestra todo el texto.
            if (prologueText.maxVisibleCharacters < total)
            {
                prologueText.maxVisibleCharacters = total;
                return;
            }

            page++;
            if (page >= prologuePages.Length) FinishPrologue();
            else ShowPage();
        }

        private void FinishPrologue()
        {
            GameSession.MarkPrologueSeen();
            GameSession.GoToBodyMap();
        }

        // ---------------------------------------------------------------- Partidas guardadas

        private static string SlotsLabel() => $"Partidas  ·  jugando la {SaveSystem.ActiveSlot}";

        private void BuildSlots(Transform parent)
        {
            Image panel = UIFactory.Panel(parent, "Partidas", new Color(0f, 0f, 0f, 0.7f));
            UIFactory.Stretch(panel.rectTransform);
            slotsRoot = panel.gameObject;

            Image card = CartoonUI.Blob(slotsRoot.transform, "Tarjeta", new Color(0.3f, 0.07f, 0.14f, 1f), new Vector2(1320f, 900f), 8f, 1.2f);
            UIFactory.Place((RectTransform)card.transform.parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320f, 900f));

            var title = CartoonUI.Text(card.transform, "PARTIDAS", 64f, CartoonUI.Cream, true);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1000f, 90f));
            var hint = CartoonUI.Text(card.transform, "Cada partida guarda su propio progreso. Elige cuál jugar, empieza una nueva desde cero o borra la que ya no quieras.",
                24f, new Color(1f, 0.9f, 0.92f, 0.8f), false, TextAlignmentOptions.Center, 0f);
            UIFactory.Place(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(1180f, 60f));

            var list = new GameObject("Lista", typeof(RectTransform));
            list.transform.SetParent(card.transform, false);
            UIFactory.Place(UIFactory.Rect(list), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(1200f, 600f));
            UIFactory.VerticalLayout(list, 16f);
            slotList = list.transform;

            slotsBackButton = CartoonUI.Button(card.transform, "Volver", HideSlots, new Vector2(300f, 76f), new Color(0.4f, 0.65f, 0.55f), 32f);
            UIFactory.Place((RectTransform)slotsBackButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(300f, 76f));

            slotsRoot.SetActive(false);
        }

        private void ShowSlots()
        {
            menuRoot.SetActive(false);
            slotsRoot.SetActive(true);
            RefreshSlots();
        }

        private void HideSlots()
        {
            slotsRoot.SetActive(false);
            menuRoot.SetActive(true);
            UIFactory.SetButtonLabel(slotsButton, SlotsLabel());
            UIFactory.Select(slotsButton);
        }

        /// <summary>Vuelve a dibujar las filas (después de borrar o al abrir) y selecciona el primer botón.</summary>
        private void RefreshSlots()
        {
            for (int i = slotList.childCount - 1; i >= 0; i--)
            {
                GameObject old = slotList.GetChild(i).gameObject;
                old.SetActive(false);   // fuera del acomodo ya; Destroy ocurre al final del cuadro
                Destroy(old);
            }

            Button first = null;
            for (int slot = 1; slot <= SaveSystem.SlotCount; slot++)
            {
                Button b = BuildSlotRow(slot);
                if (first == null) first = b;
            }
            UIFactory.Select(first != null ? first : slotsBackButton);
        }

        private Button BuildSlotRow(int slot)
        {
            bool exists = SaveSystem.SlotExists(slot);
            bool active = slot == SaveSystem.ActiveSlot;
            Color fill = active ? new Color(0.45f, 0.14f, 0.24f, 1f) : new Color(0.22f, 0.06f, 0.12f, 1f);
            Image row = CartoonUI.Blob(slotList, "Partida" + slot, fill, new Vector2(1180f, 132f), 6f, 1f, true, false);

            string name = $"Partida {slot}" + (active ? "   · la de ahora" : "");
            var nameText = CartoonUI.Text(row.transform, name, 40f, active ? CartoonUI.Yellow : CartoonUI.Cream, true, TextAlignmentOptions.Left, 0.2f);
            UIFactory.Place(nameText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(34f, 22f), new Vector2(680f, 56f));

            var info = CartoonUI.Text(row.transform, exists ? Summary(slot) : "Vacía: empieza desde cero, con el prólogo.", 24f,
                new Color(1f, 0.9f, 0.92f, 0.85f), false, TextAlignmentOptions.Left, 0f);
            UIFactory.Place(info.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(34f, -28f), new Vector2(700f, 40f));

            var buttons = new GameObject("Botones", typeof(RectTransform));
            buttons.transform.SetParent(row.transform, false);
            UIFactory.Place(UIFactory.Rect(buttons), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(440f, 100f));
            UIFactory.HorizontalLayout(buttons, 14f, TextAnchor.MiddleRight);

            if (!exists)
                return CartoonUI.Button(buttons.transform, "Nueva partida", () => StartSlot(slot, true), new Vector2(300f, 84f), CartoonUI.Sky, 30f);

            Button play = CartoonUI.Button(buttons.transform, "Jugar", () => StartSlot(slot, false), new Vector2(220f, 84f), CartoonUI.Mint, 32f);
            CartoonUI.Button(buttons.transform, "Borrar", () => AskDelete(slot), new Vector2(190f, 84f), new Color(0.75f, 0.35f, 0.55f), 30f);
            return play;
        }

        private static string Summary(int slot)
        {
            SaveData data = SaveSystem.LoadSlot(slot);
            int systems = GameSession.Catalog != null ? GameSession.Catalog.systems.Count : 0;
            int cured = data.formulas != null ? data.formulas.Count : 0;
            int levels = data.completedLevels != null ? data.completedLevels.Count : 0;
            var parts = new List<string>();
            parts.Add(systems > 0 ? $"{cured} de {systems} sistemas curados" : $"{cured} sistemas curados");
            parts.Add(levels == 1 ? "1 nivel" : $"{levels} niveles");
            if (data.defeatedPathogens != null && data.defeatedPathogens.Count > 0) parts.Add($"{data.defeatedPathogens.Count} patógenos vencidos");
            DateTime? when = SaveSystem.LastPlayed(slot);
            if (when.HasValue) parts.Add(when.Value.ToString("dd/MM HH:mm"));
            return string.Join("  ·  ", parts);
        }

        private void StartSlot(int slot, bool fresh)
        {
            if (fresh)
            {
                if (!GameSession.NewGame(slot)) return;
            }
            else GameSession.SelectSlot(slot);
            slotsRoot.SetActive(false);
            OnPlay();
        }

        private void AskDelete(int slot)
        {
            pendingDelete = slot;
            confirmText.text = $"¿Borrar la Partida {slot}?\nSe pierde todo su progreso.";
            confirmRoot.SetActive(true);
            UIFactory.Select(confirmNoButton);
        }

        private void HideConfirm()
        {
            confirmRoot.SetActive(false);
            if (slotsRoot != null && slotsRoot.activeSelf) RefreshSlots();
            else UIFactory.Select(playButton);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
