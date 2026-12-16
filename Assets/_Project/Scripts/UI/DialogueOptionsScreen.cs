using System;
using System.Collections.Generic;
using HealingKnight.Core.Flow;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Dialogue;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HealingKnight.UI
{
    /// <summary>
    /// Opciones de SONIDO Y DIÁLOGOS (se abre desde el menú principal o la pausa). Izquierda: volumen de la música,
    /// los efectos, el ambiente y las voces (cada uno aparte; ver AudioPrefs y DialogueSettings). Derecha: velocidad
    /// del texto, letras animadas y avance automático. "Probar voz" escribe una línea de muestra con la voz de cada
    /// personaje que ya conociste. Todo se guarda solo.
    /// </summary>
    public class DialogueOptionsScreen : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        private static readonly Color Panel = new Color(0.27f, 0.12f, 0.22f, 1f);
        private static readonly Color Dim = new Color(1f, 0.9f, 0.92f, 0.7f);
        private static readonly string[] Order =
        {
            "nodo", "bezoar", "tenia", "lombriz", "sarro", "reina", "colmena", "absceso", "rabia", "toxoplasma",
            "epstein", "cruzi", "ateroma", "plasmodium", "trombo", "proteus", "calculo", "homunculo"
        };

        private Action onClosed;
        private GameObject previousSelection;
        private int openedFrame;
        private readonly Dictionary<Selectable, Navigation> frozen = new Dictionary<Selectable, Navigation>();

        private TextMeshProUGUI volumeText, musicText, effectsText, ambienceText, previewName, previewText;
        private Button speedButton, effectsButton, autoButton, testButton, firstButton;
        private Image previewBand;
        private int sample = -1;

        // Muestra que se escribe.
        private VoiceProfile voice;
        private float speed = 30f, typed, wait;
        private int total, shown, sounds;
        private float soundTimer;
        private string plain = "";

        public static DialogueOptionsScreen Open(Action closed = null)
        {
            if (IsOpen) return null;
            var go = new GameObject("SonidoYDialogos");
            var screen = go.AddComponent<DialogueOptionsScreen>();
            screen.onClosed = closed;
            return screen;
        }

        private void Awake()
        {
            IsOpen = true;
            openedFrame = Time.frameCount;
            previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            FreezeOtherMenus();
            Build();
            Refresh();
            DialogueSettings.Changed += Refresh;
            AudioPrefs.Changed += Refresh;
            UIFactory.Select(firstButton);
        }

        private void OnDestroy()
        {
            IsOpen = false;
            DialogueSettings.Changed -= Refresh;
            AudioPrefs.Changed -= Refresh;
            foreach (KeyValuePair<Selectable, Navigation> pair in frozen)
                if (pair.Key != null) pair.Key.navigation = pair.Value;
            frozen.Clear();
        }

        private void FreezeOtherMenus()
        {
            foreach (Selectable s in Selectable.allSelectablesArray)
            {
                if (s == null || s.transform.IsChildOf(transform) || frozen.ContainsKey(s)) continue;
                frozen.Add(s, s.navigation);
                s.navigation = new Navigation { mode = Navigation.Mode.None };
            }
        }

        private void Close()
        {
            Destroy(gameObject);
            if (previousSelection != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(previousSelection);
            onClosed?.Invoke();
        }

        // ---------- Construcción ----------

        private void Build()
        {
            Canvas canvas = UIFactory.CreateCanvas("Dialogos Canvas", 60, transform);
            Image bg = UIFactory.Panel(MobileSafeArea.Content(canvas), "Fondo", new Color(0.1f, 0.03f, 0.08f, 0.97f));
            UIFactory.Stretch(bg.rectTransform);
            Image glow = CartoonUI.Image(MobileSafeArea.Content(canvas), "Luz", CartoonUI.Glow, new Color(0.45f, 0.85f, 1f, 0.12f));
            UIFactory.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 100f), new Vector2(2400f, 1400f));

            TextMeshProUGUI head = CartoonUI.Text(MobileSafeArea.Content(canvas), "SONIDO Y DIÁLOGOS", 60f, CartoonUI.Cream, true, TextAlignmentOptions.Left, 0.2f);
            UIFactory.Place(head.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60f, -22f), new Vector2(1000f, 80f));
            TextMeshProUGUI sub = CartoonUI.Text(MobileSafeArea.Content(canvas),
                "Cada criatura tiene su propia voz: nadie dice palabras, pero todos se entienden.", 24f, Dim, false, TextAlignmentOptions.Left, 0f);
            UIFactory.Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(64f, -98f), new Vector2(1300f, 34f));

            Button back = CartoonUI.Button(MobileSafeArea.Content(canvas), "Volver", Close, new Vector2(220f, 76f), new Color(0.42f, 0.25f, 0.4f), 30f);
            UIFactory.Place((RectTransform)back.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -30f), new Vector2(220f, 76f));

            Image card = CartoonUI.Blob(MobileSafeArea.Content(canvas), "Opciones", Panel, new Vector2(1720f, 450f), 7f, 1f, true, false);
            UIFactory.Place((RectTransform)card.transform.parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(1720f, 450f));
            Transform t = card.transform;

            // Izquierda: volúmenes (cada uno aparte).
            musicText = VolumeRow(t, "Música", -70f, d => AudioPrefs.Music = Step(AudioPrefs.Music, d), null, out firstButton);
            effectsText = VolumeRow(t, "Efectos", -170f, d => AudioPrefs.Effects = Step(AudioPrefs.Effects, d), () => Sfx.Effect("Secuencia_Correcta", 0.8f), out _);
            ambienceText = VolumeRow(t, "Ambiente", -270f, d => AudioPrefs.Ambience = Step(AudioPrefs.Ambience, d), null, out _);
            volumeText = VolumeRow(t, "Voces", -370f, d => DialogueSettings.VoiceVolume = Step(DialogueSettings.VoiceVolume, d),
                () => VoicePlayer.Blip(DialogueLibrary.Voice("nodo")), out _);

            // Derecha: diálogos.
            Label(t, "Velocidad del texto", RightX, -70f);
            speedButton = Toggle(t, -70f, () => DialogueSettings.TextSpeed = (DialogueSettings.TextSpeed + 1) % DialogueSettings.SpeedNames.Length, CartoonUI.Red);
            Label(t, "Letras animadas", RightX, -170f);
            effectsButton = Toggle(t, -170f, () => DialogueSettings.LetterEffects = !DialogueSettings.LetterEffects, new Color(0.35f, 0.55f, 0.6f));
            Label(t, "Avance automático", RightX, -270f);
            autoButton = Toggle(t, -270f, () => DialogueSettings.AutoAdvance = !DialogueSettings.AutoAdvance, new Color(0.57f, 0.34f, 0.61f));
            Label(t, "Probar una voz", RightX, -370f);
            testButton = Toggle(t, -370f, NextSample, CartoonUI.Mint);

            // Muestra.
            previewBand = CartoonUI.Blob(MobileSafeArea.Content(canvas), "Muestra", new Color(0.3f, 0.15f, 0.25f, 0.98f), new Vector2(1400f, 190f), 7f, 1f, true, false);
            UIFactory.Place((RectTransform)previewBand.transform.parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1400f, 190f));
            Image previewInner = CartoonUI.Image(previewBand.transform, "Fondo", CartoonUI.Rounded, new Color(0.08f, 0.05f, 0.1f, 0.97f), true, 0.85f);
            UIFactory.Stretch(previewInner.rectTransform, 6f);
            previewName = CartoonUI.Text(previewBand.transform, "", 28f, CartoonUI.Cream, true, TextAlignmentOptions.Left, 0.15f);
            UIFactory.Place(previewName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -14f), new Vector2(1300f, 40f));
            previewText = CartoonUI.Text(previewBand.transform, "Presiona \"Probar una voz\" para escuchar a los que ya conociste.", 32f, Dim, false, TextAlignmentOptions.TopLeft, 0.1f);
            previewText.richText = true;
            RectTransform pr = previewText.rectTransform;
            pr.anchorMin = Vector2.zero;
            pr.anchorMax = Vector2.one;
            pr.offsetMin = new Vector2(48f, 22f);
            pr.offsetMax = new Vector2(-40f, -62f);
        }

        private const float RightX = 900f;   // dónde empieza la columna derecha (diálogos)

        private static void Label(Transform parent, string text, float x, float y)
        {
            TextMeshProUGUI l = CartoonUI.Text(parent, text, 30f, CartoonUI.Cream, false, TextAlignmentOptions.MidlineLeft, 0.1f);
            UIFactory.Place(l.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(x, y), new Vector2(380f, 60f));
        }

        private static Button Toggle(Transform parent, float y, Action click, Color color)
        {
            Button b = CartoonUI.Button(parent, "", click, new Vector2(400f, 72f), color, 30f);
            UIFactory.Place((RectTransform)b.transform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(RightX + 560f, y), new Vector2(400f, 72f));
            return b;
        }

        /// <summary>Fila de volumen: nombre, "-", porcentaje y "+". 'sample' suena después de cambiarlo (opcional).</summary>
        private static TextMeshProUGUI VolumeRow(Transform t, string name, float y, Action<float> change, Action sample, out Button plusButton)
        {
            Label(t, name, 60f, y);
            Color c = new Color(0.42f, 0.25f, 0.45f);
            Button minus = CartoonUI.Button(t, "-", () => { change(-0.1f); sample?.Invoke(); }, new Vector2(84f, 72f), c, 40f);
            UIFactory.Place((RectTransform)minus.transform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(470f, y), new Vector2(84f, 72f));
            TextMeshProUGUI value = CartoonUI.Text(t, "100 %", 34f, CartoonUI.Cream, true, TextAlignmentOptions.Center, 0.15f);
            UIFactory.Place(value.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(600f, y), new Vector2(160f, 60f));
            Button plus = CartoonUI.Button(t, "+", () => { change(0.1f); sample?.Invoke(); }, new Vector2(84f, 72f), c, 40f);
            UIFactory.Place((RectTransform)plus.transform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(730f, y), new Vector2(84f, 72f));
            plusButton = plus;
            return value;
        }

        private static float Step(float value, float delta) => Mathf.Clamp01(Mathf.Round((value + delta) * 10f) / 10f);

        private static string Percent(float v) => Mathf.RoundToInt(v * 100f) + " %";

        private void Refresh()
        {
            volumeText.text = Percent(DialogueSettings.VoiceVolume);
            musicText.text = Percent(AudioPrefs.Music);
            effectsText.text = Percent(AudioPrefs.Effects);
            ambienceText.text = Percent(AudioPrefs.Ambience);
            UIFactory.SetButtonLabel(speedButton, DialogueSettings.SpeedNames[DialogueSettings.TextSpeed]);
            UIFactory.SetButtonLabel(effectsButton, DialogueSettings.LetterEffects ? "SÍ" : "NO");
            UIFactory.SetButtonLabel(autoButton, DialogueSettings.AutoAdvance ? "SÍ" : "NO");
            string next = PeekSample();
            UIFactory.SetButtonLabel(testButton, next != null ? "Escuchar: " + NameOf(next) : "Escuchar");
            if (previewText != null) TextFx.Attach(previewText, TextFx.Parse(sample >= 0 && sample < Order.Length ? EffectOf(Order[sample]) : null));
        }

        // ---------- Voces de muestra ----------

        /// <summary>NODO siempre; los demás, solo si ya escuchaste su presentación (así no se adelanta a nadie).</summary>
        private static bool Known(string id)
        {
            if (id == "nodo") return true;
            var save = GameSession.Save;
            if (save == null) return false;
            Conversation intro = DialogueLibrary.Find(id, "presentacion", null);
            if (intro != null && save.HasSeenDialogue(intro.id)) return true;
            if (save.seenDialogues != null)
                foreach (string seen in save.seenDialogues)
                    if (seen != null && seen.StartsWith(id + "_")) return true;
            return false;
        }

        private string PeekSample()
        {
            for (int i = 1; i <= Order.Length; i++)
            {
                string id = Order[(sample + i + Order.Length) % Order.Length];
                if (Known(id) && DialogueLibrary.Speaker(id) != null) return id;
            }
            return null;
        }

        private static string NameOf(string id)
        {
            SpeakerProfile s = DialogueLibrary.Speaker(id);
            return s != null && !string.IsNullOrEmpty(s.nombre) ? s.nombre : id;
        }

        private static string EffectOf(string id)
        {
            SpeakerProfile s = DialogueLibrary.Speaker(id);
            return s != null ? s.efecto : null;
        }

        private void NextSample()
        {
            string id = PeekSample();
            if (id == null) return;
            sample = Array.IndexOf(Order, id);
            SpeakerProfile s = DialogueLibrary.Speaker(id);
            voice = DialogueLibrary.Voice(s.voz);
            speed = s.velocidad > 0f ? s.velocidad : 30f;

            string line = SampleText(id);
            Color col = Color.white;
            if (!ColorUtility.TryParseHtmlString(s.color, out col)) col = Color.white;
            previewBand.color = Color.Lerp(new Color(0.07f, 0.04f, 0.09f), col, 0.55f);
            previewName.text = (s.nombre ?? id).ToUpperInvariant() + (string.IsNullOrEmpty(s.apodo) ? "" : "  <size=70%><alpha=#BB>" + s.apodo + "</size>");
            previewName.richText = true;
            previewText.color = CartoonUI.Cream;
            previewText.text = string.IsNullOrEmpty(line) ? "" : "* " + line;
            plain = System.Text.RegularExpressions.Regex.Replace(previewText.text, "<[^>]*>", "");
            previewText.ForceMeshUpdate();
            total = previewText.textInfo != null && previewText.textInfo.characterCount > 0 ? previewText.textInfo.characterCount : plain.Length;
            sounds = string.IsNullOrEmpty(line) ? 6 : 0;
            soundTimer = 0f;
            shown = DialogueSettings.Instant ? total : 0;
            typed = shown;
            wait = 0f;
            previewText.maxVisibleCharacters = shown;
            if (DialogueSettings.Instant) VoicePlayer.Blip(voice);
            Refresh();
        }

        /// <summary>La primera línea que dice en su presentación (NODO: una de muestra).</summary>
        private static string SampleText(string id)
        {
            if (id == "nodo") return "Así sueno yo, caballero. Si te molesta mi voz, bájale. No me ofendo... mucho.";
            Conversation c = DialogueLibrary.Find(id, "presentacion", null);
            if (c == null || c.lineas == null) return null;
            foreach (DialogueLine l in c.lineas)
            {
                if (l == null) continue;
                string who = string.IsNullOrEmpty(l.quien) ? c.personaje : l.quien;
                if (who == id) return l.texto;
            }
            return null;
        }

        // ---------- Cada cuadro ----------

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (sounds > 0)
            {
                soundTimer -= dt;
                if (soundTimer <= 0f)
                {
                    VoicePlayer.Blip(voice);
                    sounds--;
                    soundTimer = voice != null ? Mathf.Clamp(voice.duracion / 1000f * 1.5f, 0.1f, 0.5f) : 0.2f;
                }
            }
            else if (shown < total)
            {
                if (wait > 0f) wait -= dt;
                else
                {
                    typed += dt * speed * DialogueSettings.SpeedFactor;
                    int target = Mathf.Min(total, Mathf.FloorToInt(typed));
                    while (shown < target)
                    {
                        char c = shown < plain.Length ? plain[shown] : ' ';
                        VoicePlayer.Letter(voice, c, shown);
                        shown++;
                        float pause = shown < total ? SpeechBubble.PunctuationPause(c) : 0f;
                        if (pause > 0f) { wait = pause; typed = shown; break; }
                    }
                    previewText.maxVisibleCharacters = shown;
                }
            }

            if (Time.frameCount <= openedFrame) return;
            bool backPressed = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                || (Gamepad.current != null && (Gamepad.current.buttonEast.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame));
            if (backPressed) Close();
        }
    }
}
