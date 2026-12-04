using System.Collections.Generic;
using HealingKnight.Gameplay.Level;
using TMPro;
using UnityEngine;

namespace HealingKnight.Gameplay.Dialogue
{
    /// <summary>
    /// GLOBO de un personaje en el mundo (lo que dicen los jefes a media pelea, sin pausar): aparece encima de él,
    /// escribe letra por letra con su voz y su efecto, se queda lo justo para leerlo y se desvanece. Un globo por
    /// personaje (si vuelve a hablar, reemplaza al anterior). Nunca se sale de la pantalla ni se encima con el globo
    /// de NODO, el HUD u otros globos (ScreenRegions: se recorre al lugar libre más cercano). Mientras hay una
    /// conversación en el cuadro de abajo, espera escondido.
    /// </summary>
    public class SpeechBubble : MonoBehaviour
    {
        private static readonly Dictionary<string, SpeechBubble> byKey = new Dictionary<string, SpeechBubble>();

        private const float MaxWidth = 7.6f, Height = 1.45f;
        private static readonly Rect ScreenArea = new Rect(0.005f, 0.01f, 0.99f, 0.98f);

        private string key;
        private int order;            // preferencia en pantalla: el globo que salió antes no se mueve por este
        private Vector2 avoid;        // cuánto se recorrió para no encimarse (se mueve suave)
        private bool hushed;
        private Transform follow;
        private Vector2 offset, fixedPoint;
        private SpokenLine line;
        private TextMeshPro text, nameText;
        private SpriteRenderer back, border, tail, tailBorder;
        private Color panel, edge, ink;
        private float width = 5f, typed, wait, hold, fade, age;
        private int total, shown;
        private string plain = "";

        public bool Finished => line == null || (total > 0 && shown >= total && hold <= 0f) || (total == 0 && hold <= 0f);
        /// <summary>Segundos que tarda en escribirse y leerse (para encadenar líneas).</summary>
        public float Duration { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => byKey.Clear();

        /// <summary>Dice una línea siguiendo a 'who' (offset = arriba de él) o en un punto fijo si 'who' es null.</summary>
        public static SpeechBubble Say(string key, Transform who, Vector2 offsetOrPoint, SpokenLine line)
        {
            if (line == null) return null;
            if (string.IsNullOrEmpty(key)) key = line.speakerId ?? "globo";
            if (!byKey.TryGetValue(key, out SpeechBubble b) || b == null)
            {
                var go = new GameObject("Globo_" + key);
                b = go.AddComponent<SpeechBubble>();
                b.key = key;
                b.Build();
                byKey[key] = b;
            }
            b.follow = who;
            b.offset = offsetOrPoint;
            b.fixedPoint = who != null ? (Vector2)who.position + offsetOrPoint : offsetOrPoint;
            b.Show(line);
            return b;
        }

        public static void HideAll()
        {
            foreach (SpeechBubble b in byKey.Values) if (b != null) b.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (key != null && byKey.TryGetValue(key, out SpeechBubble b) && b == this) byKey.Remove(key);
            ScreenRegions.Clear(this);
        }

        private void OnDisable() => ScreenRegions.Clear(this);

        private void Build()
        {
            order = ScreenRegions.NextBubbleOrder();
            border = CodeSprites.Add(transform, CodeSprites.Square, Color.white, 940, Vector2.zero, Vector2.one, "Orilla");
            back = CodeSprites.Add(transform, CodeSprites.Square, Color.black, 941, Vector2.zero, Vector2.one, "Globo");
            tailBorder = CodeSprites.Add(transform, CodeSprites.Square, Color.white, 940, Vector2.zero, new Vector2(0.5f, 0.5f), "PicoOrilla");
            tailBorder.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            tail = CodeSprites.Add(transform, CodeSprites.Square, Color.black, 941, Vector2.zero, new Vector2(0.36f, 0.36f), "Pico");
            tail.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            text = WorldText.Create(transform, "", Vector2.zero, new Vector2(MaxWidth - 0.5f, Height - 0.3f), Color.white, 942, null, 3.2f);
            text.fontStyle = FontStyles.Bold;
            text.richText = true;
            nameText = WorldText.Create(transform, "", Vector2.zero, new Vector2(3.6f, 0.42f), Color.white, 943, null, 2.2f);
            nameText.fontStyle = FontStyles.Bold;
            nameText.alignment = TextAlignmentOptions.Left;
            gameObject.SetActive(false);
        }

        private void Show(SpokenLine l)
        {
            line = l;
            edge = l.color;
            panel = Color.Lerp(new Color(0.06f, 0.03f, 0.06f), l.color, 0.22f);
            panel.a = 0.93f;
            ink = Color.Lerp(Color.white, l.color, 0.12f);
            plain = System.Text.RegularExpressions.Regex.Replace(l.text ?? "", "<[^>]*>", "");
            width = Mathf.Clamp(0.23f * plain.Length + 1.4f, 3.2f, MaxWidth);
            text.text = l.text ?? "";
            text.rectTransform.sizeDelta = new Vector2(width - 0.5f, Height - 0.3f);
            nameText.text = l.name ?? "";
            TextFx.Attach(text, l.effect);

            gameObject.SetActive(true);
            text.ForceMeshUpdate();
            total = text.textInfo.characterCount > 0 ? text.textInfo.characterCount : plain.Length;
            shown = DialogueSettings.Instant ? total : 0;
            text.maxVisibleCharacters = shown;
            typed = shown;
            wait = 0f;
            age = 0f;
            fade = 1f;
            hold = DialogueSettings.ReadingTime(total);
            float typing = DialogueSettings.Instant ? 0f : total / Mathf.Max(1f, l.speed * DialogueSettings.SpeedFactor);
            Duration = typing + hold + 0.3f;
            Layout();
            Place(true);
            hushed = DialogueEvents.IsBlocking;
            SetAlpha(hushed ? 0f : 1f);
        }

        private void Layout()
        {
            border.transform.localScale = new Vector3(width + 0.16f, Height + 0.16f, 1f);
            back.transform.localScale = new Vector3(width, Height, 1f);
            tailBorder.transform.localPosition = new Vector3(0f, -Height * 0.5f - 0.1f, 0f);
            tail.transform.localPosition = new Vector3(0f, -Height * 0.5f - 0.06f, 0f);
            text.transform.localPosition = Vector3.zero;
            nameText.transform.localPosition = new Vector3(-width * 0.5f + 1.95f, Height * 0.5f + 0.24f, 0f);
        }

        private void Update()
        {
            if (line == null || hushed) return;   // escondido mientras hay una conversación en el cuadro de abajo
            float dt = Time.deltaTime;   // se congela en la pausa
            age += dt;
            if (shown < total)
            {
                if (wait > 0f) wait -= dt;
                else
                {
                    typed += dt * line.speed * DialogueSettings.SpeedFactor;
                    int target = Mathf.Min(total, Mathf.FloorToInt(typed));
                    while (shown < target)
                    {
                        char c = CharAt(shown);
                        VoicePlayer.Letter(line.voice, c, shown, 0.85f);
                        shown++;
                        float pause = PunctuationPause(c);
                        if (pause > 0f) { wait = pause; typed = shown; break; }
                    }
                    text.maxVisibleCharacters = shown;
                }
                return;
            }
            if (hold > 0f) { hold -= dt; return; }
            fade -= dt / 0.3f;
            SetAlpha(Mathf.Clamp01(fade));
            if (fade <= 0f) { line = null; ScreenRegions.Clear(this); gameObject.SetActive(false); }
        }

        private void LateUpdate()
        {
            if (line == null) return;
            bool hush = DialogueEvents.IsBlocking;
            if (hush != hushed)
            {
                hushed = hush;
                SetAlpha(hush ? 0f : Mathf.Clamp01(fade));
            }
            if (hushed) { ScreenRegions.Clear(this); return; }
            Place();
            float pop = age < 0.14f ? Mathf.Lerp(0.55f, 1f, age / 0.14f) : 1f;
            transform.localScale = Vector3.one * pop;
        }

        private char CharAt(int i)
        {
            TMP_TextInfo info = text.textInfo;
            if (info != null && info.characterInfo != null && i < info.characterInfo.Length && i < info.characterCount)
                return info.characterInfo[i].character;
            return i < plain.Length ? plain[i] : ' ';
        }

        /// <summary>Pausa después de un signo (en segundos): comas cortas, puntos y signos más largos.</summary>
        public static float PunctuationPause(char c)
        {
            switch (c)
            {
                case ',': case ';': return 0.12f;
                case ':': return 0.16f;
                case '.': case '!': case '?': case '…': return 0.26f;
                default: return 0f;
            }
        }

        private void Place(bool instant = false)
        {
            Vector2 at = follow != null ? (Vector2)follow.position + offset : fixedPoint;
            Camera cam = Camera.main;
            if (cam != null)
            {
                float halfW = cam.orthographicSize * cam.aspect, halfH = cam.orthographicSize;
                Vector2 c = cam.transform.position;
                at.x = Mathf.Clamp(at.x, c.x - halfW + width * 0.5f + 0.3f, c.x + halfW - width * 0.5f - 0.3f);
                at.y = Mathf.Clamp(at.y, c.y - halfH + 1.6f, c.y + halfH - Height * 0.5f - 0.75f);
                // No encimarse con lo que ya está en pantalla (NODO, el HUD, otros globos): al lugar libre más cercano.
                Rect wanted = ScreenRegions.WorldToViewport(cam, Footprint(at));
                Rect free = ScreenRegions.Avoid(wanted, order, this, ScreenArea);
                Vector2 target = (Vector2)(cam.transform.right * ((free.x - wanted.x) * halfW * 2f) + cam.transform.up * ((free.y - wanted.y) * halfH * 2f));
                avoid = instant ? target : Vector2.Lerp(avoid, target, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                at += avoid;
                ScreenRegions.Set(this, ScreenRegions.WorldToViewport(cam, Footprint(at)), order);
            }
            transform.position = new Vector3(at.x, at.y, 0f);
        }

        /// <summary>Lo que ocupa el globo en el mundo: el cuadro con su orilla, el nombre de arriba y el pico de abajo.</summary>
        private Rect Footprint(Vector2 at) =>
            new Rect(at.x - width * 0.5f - 0.12f, at.y - Height * 0.5f - 0.42f, width + 0.24f, Height + 0.42f + 0.55f);

        private void SetAlpha(float a)
        {
            Color c = ink; c.a = a; text.color = c;
            Color n = Color.Lerp(edge, Color.white, 0.25f); n.a = a; nameText.color = n;
            foreach (SpriteRenderer r in new[] { back, tail }) { Color p = panel; p.a = panel.a * a; r.color = p; }
            foreach (SpriteRenderer r in new[] { border, tailBorder }) { Color e = edge; e.a = a; r.color = e; }
        }
    }
}
