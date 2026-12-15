using System.Collections.Generic;
using HealingKnight.Gameplay.Dialogue;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HealingKnight.UI
{
    /// <summary>
    /// CUADRO DE DIÁLOGO (estilo Undertale / Pokémon): abajo de la pantalla, con el retrato del que habla y su
    /// expresión, su nombre y su apodo, y el texto que se escribe letra por letra con su voz y su efecto.
    ///  - Saltar, disparar, Espacio, Enter o clic: termina de escribir la línea, o pasa a la siguiente.
    ///  - Mantenerlo presionado: acelera (y pasa solo las líneas).
    ///  - Esc o Start dos veces: salta toda la conversación.
    /// Pausa el juego mientras está abierto (el tiempo se congela y el caballero no se mueve). Lo pone el HUD;
    /// el director de diálogos le manda las conversaciones (DialogueEvents.Presenter).
    /// Sin retrato dibujado usa el dibujo del jefe; las expresiones se animan con código (enojado tiembla,
    /// sorprendido salta, herido se sacude, derrotado se encoge...).
    /// </summary>
    public class DialogueBox : MonoBehaviour, IDialoguePresenter
    {
        private const float Width = 1500f, Height = 280f, Bottom = 30f, PortraitSize = 210f;
        private const float OpenGrace = 0.25f, HoldToFast = 0.3f, FastFactor = 4f;
        private static string HintText => HealingKnight.Gameplay.Player.MobileInput.Enabled ? "Toca para avanzar · Mantén para acelerar" : "Mantén presionado para acelerar  ·  Esc / Start: saltar";

        private static int closedFrame = -10;
        private static Sprite triangle;

        public static DialogueBox Current { get; private set; }

        /// <summary>Con un cuadro abierto (y el cuadro justo después de cerrarlo) Esc no abre la pausa.</summary>
        public static bool BlocksPause => (Current != null && Current.IsOpen) || Time.frameCount <= closedFrame + 1;

        public bool IsOpen => run != null;

        private readonly Queue<DialogueRun> queue = new Queue<DialogueRun>();
        private DialogueRun run;
        private int index;
        private SpokenLine line;

        // Piezas.
        private RectTransform box, frameRoot, portraitRoot, plate;
        private Image dim, band, inner, outline, frameLine, plateFill, plateLine, portrait, glow, arrow, badgeFill;
        private GameObject badge;
        private TextMeshProUGUI badgeText, text, star, nameText, subText, mark, hint;
        private Vector2 markBase;

        // Escritura.
        private string plain = "";
        private int total, shown, soundsLeft, openedFrame;
        private float typed, wait, lineAge, sinceComplete, soundTimer, holdTime, openedAt, talk, plateAge, show01, skipArmedUntil = -1f;
        private bool complete, fresh, mouthOpen;
        private string lastSpeaker;

        // Pausa.
        private bool pausedByMe, blockedByMe, wasBlocked;
        private float previousTimeScale = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            closedFrame = -10;
        }

        private void Awake()
        {
            Current = this;
            DialogueEvents.Presenter = this;
            Build();
        }

        private void OnDestroy()
        {
            if (ReferenceEquals(DialogueEvents.Presenter, this)) DialogueEvents.Presenter = null;
            if (Current == this) Current = null;
            if (pausedByMe) Time.timeScale = previousTimeScale;
            pausedByMe = false;
        }

        // ================================================================== construcción

        private void Build()
        {
            Canvas canvas = UIFactory.CreateCanvas("Dialogo Canvas", 40, transform);
            Transform c = MobileSafeArea.Content(canvas);

            dim = UIFactory.Panel(c, "Sombra", new Color(0f, 0f, 0f, 0f));
            UIFactory.Stretch(dim.rectTransform);
            dim.raycastTarget = false;

            var go = new GameObject("Cuadro", typeof(RectTransform));
            go.transform.SetParent(c, false);
            box = (RectTransform)go.transform;
            UIFactory.Place(box, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, Bottom), new Vector2(Width, Height));

            // Panel: contorno, una franja del color del que habla y el fondo oscuro.
            band = CartoonUI.Blob(box, "Panel", new Color(0.3f, 0.15f, 0.25f, 0.98f), new Vector2(Width, Height), 8f, 1f, true, false);
            RectTransform panelRoot = (RectTransform)band.transform.parent;
            UIFactory.Stretch(panelRoot);
            outline = FindImage(panelRoot, "Contorno");
            inner = CartoonUI.Image(band.transform, "Fondo", CartoonUI.Rounded, new Color(0.08f, 0.05f, 0.1f, 0.97f), true, 0.85f);
            UIFactory.Stretch(inner.rectTransform, 6f);

            // Retrato.
            Image frameFill = CartoonUI.Blob(box, "Marco", new Color(0.05f, 0.03f, 0.06f, 1f), new Vector2(PortraitSize + 24f, PortraitSize + 24f), 7f, 0.8f, false, false);
            frameRoot = (RectTransform)frameFill.transform.parent;
            UIFactory.Place(frameRoot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, 4f), new Vector2(PortraitSize + 24f, PortraitSize + 24f));
            frameLine = FindImage(frameRoot, "Contorno");
            frameFill.gameObject.AddComponent<RectMask2D>();
            glow = CartoonUI.Image(frameFill.transform, "Luz", CartoonUI.Glow, new Color(1f, 1f, 1f, 0.3f));
            UIFactory.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PortraitSize * 1.4f, PortraitSize * 1.4f));

            var pr = new GameObject("Retrato", typeof(RectTransform));
            pr.transform.SetParent(frameFill.transform, false);
            portraitRoot = (RectTransform)pr.transform;
            UIFactory.Place(portraitRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PortraitSize, PortraitSize));
            portrait = CartoonUI.Image(portraitRoot, "Dibujo", null, Color.white);
            portrait.preserveAspect = true;
            UIFactory.Stretch(portrait.rectTransform, 6f);

            badgeText = CartoonUI.Badge(portraitRoot, "?", CartoonUI.Pink, 150f, 84f);
            badgeFill = badgeText.transform.parent.GetComponent<Image>();
            badge = badgeText.transform.parent.parent.gameObject;
            UIFactory.Place((RectTransform)badge.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 150f));

            mark = CartoonUI.Text(frameRoot, "", 64f, CartoonUI.Yellow, true, TextAlignmentOptions.Center, 0.25f);
            markBase = new Vector2(-12f, -16f);
            UIFactory.Place(mark.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), markBase, new Vector2(120f, 90f));

            // Nombre (y apodo al lado).
            plateFill = CartoonUI.Blob(box, "Nombre", CartoonUI.Red, new Vector2(300f, 58f), 6f, 1f, false, false);
            plate = (RectTransform)plateFill.transform.parent;
            UIFactory.Place(plate, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(PortraitSize + 76f, 2f), new Vector2(300f, 58f));
            plateLine = FindImage(plate, "Contorno");
            nameText = CartoonUI.Text(plateFill.transform, "", 32f, CartoonUI.Cream, true, TextAlignmentOptions.Center, 0.18f);
            UIFactory.Stretch(nameText.rectTransform, 2f);
            subText = CartoonUI.Text(box, "", 24f, new Color(1f, 0.92f, 0.86f, 0.8f), false, TextAlignmentOptions.Left, 0.12f);
            UIFactory.Place(subText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(PortraitSize + 400f, -24f), new Vector2(600f, 36f));

            // Texto.
            float left = PortraitSize + 84f;
            star = CartoonUI.Text(box, "*", 40f, CartoonUI.Cream, false, TextAlignmentOptions.TopLeft, 0.1f);
            UIFactory.Place(star.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(left, -50f), new Vector2(44f, 60f));
            text = CartoonUI.Text(box, "", 38f, CartoonUI.Cream, false, TextAlignmentOptions.TopLeft, 0.1f);
            text.richText = true;
            text.enableAutoSizing = true;
            text.fontSizeMin = 26f;
            text.fontSizeMax = 38f;
            RectTransform tr = text.rectTransform;
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.pivot = new Vector2(0f, 1f);
            tr.offsetMin = new Vector2(left + 42f, 56f);
            tr.offsetMax = new Vector2(-60f, -50f);

            // Flecha de "sigue" y la ayuda.
            arrow = CartoonUI.Image(box, "Sigue", Triangle, CartoonUI.Cream);
            UIFactory.Place(arrow.rectTransform, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-52f, 40f), new Vector2(30f, 30f));
            hint = CartoonUI.Text(box, HintText, 19f, new Color(1f, 0.95f, 0.9f, 0.5f), false, TextAlignmentOptions.Right, 0f);
            if (HealingKnight.Gameplay.Player.MobileInput.Enabled)
            {
                Vector2 size = new Vector2(190,64);
                var skipButton = CartoonUI.Button(box, "Saltar", () => { if (IsOpen) Close(); }, size, new Color(.42f,.25f,.45f), 28f);
                UIFactory.Place((RectTransform)skipButton.transform,Vector2.one,Vector2.one,new Vector2(-10,65),size);
            }
            hint.richText = true;
            UIFactory.Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-92f, 12f), new Vector2(980f, 30f));

            box.gameObject.SetActive(false);
            dim.gameObject.SetActive(false);
        }

        private static Image FindImage(Transform root, string child)
        {
            Transform t = root.Find(child);
            return t != null ? t.GetComponent<Image>() : null;
        }

        /// <summary>Triángulo que apunta hacia abajo (el "sigue" de las conversaciones).</summary>
        private static Sprite Triangle
        {
            get
            {
                if (triangle != null) return triangle;
                const int n = 48;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float fy = (y + 0.5f) / n;                       // 0 abajo (la punta), 1 arriba
                        float dx = Mathf.Abs((x + 0.5f) / n - 0.5f);
                        float edge = Mathf.Min(fy * 0.5f - dx, 0.93f - fy);
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(edge * n * 0.8f) * 255f));
                    }
                tex.SetPixels32(px);
                tex.Apply();
                triangle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
                return triangle;
            }
        }

        // ================================================================== conversaciones

        public void Present(DialogueRun r)
        {
            if (r == null) return;
            if (r.lines.Count == 0) { r.Finish(); return; }
            if (run != null) { queue.Enqueue(r); return; }
            Begin(r);
        }

        private void Begin(DialogueRun r)
        {
            run = r;
            index = -1;
            lastSpeaker = null;
            openedAt = Time.unscaledTime;
            openedFrame = Time.frameCount;
            fresh = false;
            holdTime = 0f;
            skipArmedUntil = -1f;
            hint.text = HintText;
            if (r.pause) Freeze();
            else Unfreeze();
            box.gameObject.SetActive(true);
            dim.gameObject.SetActive(r.pause);
            Next();
        }

        private void Next()
        {
            if (run == null) return;
            index++;
            if (index >= run.lines.Count) { Close(); return; }
            Show(run.lines[index]);
        }

        private void Close()
        {
            if (run == null) return;
            DialogueRun done = run;
            run = null;
            line = null;
            closedFrame = Time.frameCount;
            if (queue.Count == 0) Unfreeze();
            done.Finish();   // puede abrir otra conversación enseguida
            if (run == null && queue.Count > 0) Begin(queue.Dequeue());
        }

        /// <summary>Congela el juego (y al caballero) mientras se lee.</summary>
        private void Freeze()
        {
            if (!pausedByMe)
            {
                previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
                pausedByMe = true;
            }
            Time.timeScale = 0f;
            PlayerController p = PlayerController.Current;
            if (p == null) return;
            if (!blockedByMe)
            {
                wasBlocked = p.Input.Blocked;
                blockedByMe = true;
            }
            p.Input.Blocked = true;
        }

        private void Unfreeze()
        {
            if (pausedByMe)
            {
                pausedByMe = false;
                if (!PauseMenu.IsPaused) Time.timeScale = previousTimeScale;
            }
            if (blockedByMe)
            {
                blockedByMe = false;
                PlayerController p = PlayerController.Current;
                if (p != null && !wasBlocked && p.CurrentState != PlayerController.State.Dead) p.Input.Blocked = false;
            }
            DialogueEvents.QuietInputUntilFrame = Time.frameCount + 1;   // el botón que cerró no hace saltar al caballero
        }

        // ================================================================== cada línea

        private void Show(SpokenLine l)
        {
            line = l;
            Color col = l.color;
            bool newSpeaker = l.speakerId != lastSpeaker;
            lastSpeaker = l.speakerId;

            // Colores del que habla.
            Color dark = new Color(0.07f, 0.04f, 0.09f, 0.97f);
            band.color = Color.Lerp(dark, col, 0.55f);
            inner.color = Color.Lerp(dark, col, 0.1f);
            if (outline != null) outline.color = Color.Lerp(CartoonUI.Outline, col, 0.25f);
            if (frameLine != null) frameLine.color = Color.Lerp(CartoonUI.Outline, col, 0.6f);
            glow.color = new Color(col.r, col.g, col.b, 0.35f);
            plateFill.color = Color.Lerp(col, Color.black, 0.25f);
            if (plateLine != null) plateLine.color = CartoonUI.Outline;

            // Nombre y apodo.
            string name = string.IsNullOrEmpty(l.name) ? "???" : l.name.ToUpperInvariant();
            nameText.text = name;
            float w = Mathf.Clamp(nameText.GetPreferredValues(name).x + 60f, 170f, 700f);
            UIFactory.Place(plate, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(PortraitSize + 76f, 2f), new Vector2(w, 58f));
            subText.text = string.IsNullOrEmpty(l.subtitle) ? "" : l.subtitle;
            // El apodo va adentro del cuadro, junto al nombre (debajo de la orilla).
            UIFactory.Place(subText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(PortraitSize + 92f + w, -24f), new Vector2(620f, 36f));
            if (newSpeaker) plateAge = 0f;

            // Retrato (o la insignia con su inicial).
            bool hasPicture = l.portrait != null;
            portrait.enabled = hasPicture;
            portrait.sprite = l.portrait;
            badge.SetActive(!hasPicture);
            if (!hasPicture)
            {
                badgeText.text = name.Substring(0, 1);
                if (badgeFill != null) badgeFill.color = col;
            }
            SetMark(l.emotion);

            // Texto.
            text.text = l.text ?? "";
            plain = System.Text.RegularExpressions.Regex.Replace(text.text, "<[^>]*>", "");
            star.gameObject.SetActive(plain.Length > 0);
            text.maxVisibleCharacters = 0;
            text.ForceMeshUpdate();
            total = text.textInfo != null && text.textInfo.characterCount > 0 ? text.textInfo.characterCount : plain.Length;
            TextFx.Attach(text, l.effect);

            shown = 0;
            typed = 0f;
            wait = 0.1f;
            lineAge = 0f;
            sinceComplete = 0f;
            complete = false;
            mouthOpen = false;
            talk = 0f;
            soundsLeft = total == 0 ? Mathf.Max(1, l.sounds) : 0;
            soundTimer = 0.15f;

            if (total > 0 && DialogueSettings.Instant)
            {
                shown = total;
                text.maxVisibleCharacters = total;
                VoicePlayer.Blip(l.voice);
                talk = 1f;
                Completed();
            }
        }

        private void SetMark(string emotion)
        {
            string e = emotion ?? "";
            string glyph = "";
            Color c = CartoonUI.Yellow;
            if (Has(e, "enojado", "furioso")) { glyph = "!!"; c = new Color(1f, 0.38f, 0.32f); }
            else if (Has(e, "sorprendido")) glyph = "!";
            else if (Has(e, "asustado", "miedo")) { glyph = "!?"; c = CartoonUI.Sky; }
            else if (Has(e, "confundido")) { glyph = "?"; c = CartoonUI.Sky; }
            else if (Has(e, "triste", "derrotado")) { glyph = "..."; c = new Color(0.6f, 0.75f, 1f); }
            mark.text = glyph;
            mark.color = c;
            mark.gameObject.SetActive(glyph.Length > 0);
        }

        private static bool Has(string e, params string[] words)
        {
            foreach (string w in words) if (e.Contains(w)) return true;
            return false;
        }

        private void Completed()
        {
            complete = true;
            sinceComplete = 0f;
            mouthOpen = false;
        }

        // ================================================================== cada cuadro

        private void Update()
        {
            if (run == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (pausedByMe && Time.timeScale != 0f) Time.timeScale = 0f;   // algo más la quiso reanudar (un golpe lento, por ejemplo)

            ReadButtons(out bool pressed, out bool held, out bool skip);
            if (Time.frameCount <= openedFrame || Time.unscaledTime - openedAt < OpenGrace) pressed = skip = false;
            if (pressed) fresh = true;
            if (!held) { fresh = false; holdTime = 0f; }
            else if (fresh) holdTime += dt;
            bool fast = fresh && holdTime > HoldToFast;

            if (skip)
            {
                if (Time.unscaledTime < skipArmedUntil) { Close(); return; }
                skipArmedUntil = Time.unscaledTime + 2f;
                hint.text = "<color=#FFD54A>Presiona Esc / Start otra vez para saltar la conversación</color>";
            }
            else if (skipArmedUntil > 0f && Time.unscaledTime >= skipArmedUntil)
            {
                skipArmedUntil = -1f;
                hint.text = HintText;
            }

            lineAge += dt;
            plateAge += dt;
            if (!complete) Type(dt, fast, pressed);
            else
            {
                sinceComplete += dt;
                bool auto = DialogueSettings.AutoAdvance && sinceComplete > DialogueSettings.ReadingTime(total);
                bool soundsOnly = total == 0 && sinceComplete > 0.45f;
                if (pressed || (fast && sinceComplete > 0.22f) || auto || soundsOnly) Next();
            }
        }

        private void Type(float dt, bool fast, bool pressed)
        {
            if (line == null) return;
            if (total == 0)
            {
                // Solo sonidos (el cálculo gigante no habla).
                soundTimer -= dt * (fast ? 2f : 1f);
                if (soundsLeft > 0 && soundTimer <= 0f)
                {
                    VoicePlayer.Blip(line.voice);
                    talk = 1f;
                    soundsLeft--;
                    float gap = line.voice != null ? line.voice.duracion / 1000f * 1.5f : 0.2f;
                    soundTimer = Mathf.Clamp(gap, 0.1f, 0.5f);
                }
                if (pressed || (soundsLeft <= 0 && soundTimer <= 0f)) Completed();
                return;
            }

            if (pressed)
            {
                shown = total;
                text.maxVisibleCharacters = total;
                Completed();
                return;
            }
            if (wait > 0f) { wait -= dt * (fast ? FastFactor : 1f); return; }

            typed += dt * line.speed * DialogueSettings.SpeedFactor * (fast ? FastFactor : 1f);
            int target = Mathf.Min(total, Mathf.FloorToInt(typed));
            while (shown < target)
            {
                char c = CharAt(shown);
                VoicePlayer.Letter(line.voice, c, shown);
                if (char.IsLetterOrDigit(c))
                {
                    talk = 1f;
                    if (shown % 2 == 0) mouthOpen = !mouthOpen;
                }
                shown++;
                float pause = shown < total ? SpeechBubble.PunctuationPause(c) : 0f;
                if (pause > 0f)
                {
                    wait = pause;
                    typed = shown;
                    mouthOpen = false;
                    break;
                }
            }
            text.maxVisibleCharacters = shown;
            if (shown >= total) Completed();
        }

        private char CharAt(int i)
        {
            TMP_TextInfo info = text.textInfo;
            if (info != null && info.characterInfo != null && i < info.characterInfo.Length && i < info.characterCount)
                return info.characterInfo[i].character;
            return i < plain.Length ? plain[i] : ' ';
        }

        /// <summary>Botones que hacen avanzar (los de saltar y disparar de Controles, Espacio, Enter, Z, X, J, K, A/B, clic) y los de saltar.</summary>
        private static void ReadButtons(out bool pressed, out bool held, out bool skip)
        {
            pressed = held = skip = false;
            Keyboard k = Keyboard.current;
            if (k != null)
            {
                pressed = k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame
                    || k.zKey.wasPressedThisFrame || k.xKey.wasPressedThisFrame || k.jKey.wasPressedThisFrame || k.kKey.wasPressedThisFrame;
                held = k.spaceKey.isPressed || k.enterKey.isPressed || k.zKey.isPressed || k.xKey.isPressed || k.jKey.isPressed || k.kKey.isPressed;
                skip = k.escapeKey.wasPressedThisFrame;
            }
            if (HealingKnight.Gameplay.Player.MobileInput.Enabled && Touchscreen.current != null)
            {
                var touch = Touchscreen.current.primaryTouch.press;
                pressed |= touch.wasPressedThisFrame;
                held |= touch.isPressed;
            }
            Gamepad g = Gamepad.current;
            if (g != null)
            {
                pressed |= g.buttonSouth.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame || g.buttonWest.wasPressedThisFrame || g.rightTrigger.wasPressedThisFrame;
                held |= g.buttonSouth.isPressed || g.buttonEast.isPressed || g.buttonWest.isPressed || g.rightTrigger.isPressed;
                skip |= g.startButton.wasPressedThisFrame;
            }
            Mouse m = Mouse.current;
            if (m != null)
            {
                pressed |= m.leftButton.wasPressedThisFrame;
                held |= m.leftButton.isPressed;
            }
            InputActionMap map = PlayerControls.Map;
            if (map == null || !map.enabled) return;
            InputAction jump = map.FindAction(PlayerControls.Jump), shoot = map.FindAction(PlayerControls.Shoot), pause = map.FindAction(PlayerControls.Pause);
            if (jump != null) { pressed |= jump.WasPressedThisFrame(); held |= jump.IsPressed(); }
            if (shoot != null) { pressed |= shoot.WasPressedThisFrame(); held |= shoot.IsPressed(); }
            if (pause != null) skip |= pause.WasPressedThisFrame();
        }

        // ================================================================== animación

        private void LateUpdate()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            show01 = Mathf.MoveTowards(show01, run != null ? 1f : 0f, dt / 0.16f);
            bool visible = show01 > 0.001f;
            if (box.gameObject.activeSelf != visible) box.gameObject.SetActive(visible);
            if (!visible)
            {
                if (dim.gameObject.activeSelf) dim.gameObject.SetActive(false);
                ScreenRegions.Clear(this);
                return;
            }
            // Lo que ocupa (el retrato y el nombre salen un poco por arriba): nada se le encima.
            ScreenRegions.SetScreen(this, box, 60f * box.lossyScale.x);
            float e = 1f - Mathf.Pow(1f - show01, 3f);
            box.anchoredPosition = new Vector2(0f, Mathf.Lerp(-Height - 30f, Bottom, e));
            dim.color = new Color(0f, 0f, 0f, 0.28f * e);

            float t = Time.unscaledTime;
            float pop = plateAge < 0.18f ? 1f + 0.12f * (1f - plateAge / 0.18f) : 1f;
            plate.localScale = new Vector3(pop, pop, 1f);
            bool showArrow = run != null && complete && total > 0;
            if (arrow.enabled != showArrow) arrow.enabled = showArrow;
            if (showArrow) arrow.rectTransform.anchoredPosition = new Vector2(-52f, 40f + Mathf.Abs(Mathf.Sin(t * 6f)) * 7f);
            AnimatePortrait(dt, t);
        }

        /// <summary>Las expresiones sin dibujos aparte: respira, rebota al hablar y cada emoción se mueve distinto.</summary>
        private void AnimatePortrait(float dt, float t)
        {
            talk = Mathf.MoveTowards(talk, 0f, dt * 7f);
            string e = line != null && line.emotion != null ? line.emotion : "";
            Vector2 pos = Vector2.zero;
            float sx = 1f, sy = 1f + Mathf.Sin(t * 2.2f) * 0.012f, rot = 0f;
            Color tint = Color.white;
            float k = 1f - Mathf.Clamp01(lineAge / 0.3f);   // recién empezó la línea

            if (Has(e, "enojado", "furioso"))
            {
                pos.x += Mathf.Sin(t * 47f) * 3.5f;
                tint = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.5f), 0.3f + 0.15f * Mathf.Sin(t * 6f));
            }
            else if (Has(e, "asustado", "miedo"))
            {
                pos += new Vector2(Mathf.Sin(t * 61f), Mathf.Cos(t * 53f)) * 3f;
                tint = new Color(0.85f, 0.9f, 1f);
            }
            else if (Has(e, "sorprendido"))
            {
                sx = sy = 1f + 0.22f * k;
                pos.y += 18f * k;
            }
            else if (Has(e, "herido", "dolor"))
            {
                pos.x += Mathf.Sin(t * 70f) * 9f * k + Mathf.Sin(t * 19f) * 1.2f;
                tint = Color.Lerp(new Color(1f, 0.82f, 0.82f), new Color(1f, 0.35f, 0.35f), k);
            }
            else if (Has(e, "derrotado", "triste"))
            {
                pos.y -= 12f;
                rot = -5f;
                sy -= 0.03f;
                tint = new Color(0.62f, 0.62f, 0.7f);
            }
            else if (Has(e, "sonriente", "feliz", "burlon"))
            {
                pos.y += Mathf.Abs(Mathf.Sin(t * 5f)) * 6f;
            }

            pos.y += talk * 5f;
            sy += talk * 0.035f;
            sx -= talk * 0.015f;
            portraitRoot.anchoredPosition = pos;
            portraitRoot.localScale = new Vector3(sx, sy, 1f);
            portraitRoot.localRotation = Quaternion.Euler(0f, 0f, rot);
            portrait.color = tint;
            if (line != null && line.portrait != null && line.portraitTalk != null)
                portrait.sprite = !complete && mouthOpen ? line.portraitTalk : line.portrait;
            if (mark.gameObject.activeSelf)
                mark.rectTransform.anchoredPosition = markBase + new Vector2(0f, Mathf.Abs(Mathf.Sin(t * 4f)) * 6f);
        }
    }
}
