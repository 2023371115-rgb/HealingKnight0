using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.Level;
using TMPro;
using UnityEngine;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// Lo que DICE el Homúnculo: un globo morado encima de su cabeza (NODO habla en su globo de siempre, abajo).
    /// Puede seguir al jefe o quedarse fijo (cuando muere, el globo se queda aunque el cuerpo se desvanezca).
    /// No se sale de la pantalla.
    /// </summary>
    public class BossSpeech : MonoBehaviour
    {
        private static BossSpeech current;

        private Transform follow;
        private Vector2 offset, fixedPoint;
        private float life, maxLife;
        private TextMeshPro text;
        private SpriteRenderer back, border, tail, tailBorder;

        private const float Width = 7.4f, Height = 1.55f;
        private static readonly Color Ink = new Color(1f, 0.86f, 1f);
        private static readonly Color Panel = new Color(0.24f, 0.05f, 0.22f, 0.92f);
        private static readonly Color Edge = new Color(0.75f, 0.3f, 0.95f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => current = null;

        /// <summary>Habla siguiendo a 'who' ('offset' = dónde va el globo respecto a sus pies).</summary>
        public static void Say(Transform who, Vector2 offset, string message, float seconds)
        {
            BossSpeech s = Ensure();
            s.follow = who;
            s.offset = offset;
            s.fixedPoint = who != null ? (Vector2)who.position + offset : offset;
            s.Show(message, seconds);
        }

        /// <summary>Habla en un punto fijo del mundo.</summary>
        public static void Say(Vector2 at, string message, float seconds)
        {
            BossSpeech s = Ensure();
            s.follow = null;
            s.fixedPoint = at;
            s.Show(message, seconds);
        }

        public static void Hide()
        {
            if (current != null) current.life = 0f;
        }

        private static BossSpeech Ensure()
        {
            if (current != null) return current;
            var go = new GameObject("GloboDelJefe");
            current = go.AddComponent<BossSpeech>();
            current.Build();
            return current;
        }

        private void Build()
        {
            border = CodeSprites.Add(transform, CodeSprites.Square, Edge, 940, Vector2.zero, new Vector2(Width + 0.16f, Height + 0.16f), "Orilla");
            back = CodeSprites.Add(transform, CodeSprites.Square, Panel, 941, Vector2.zero, new Vector2(Width, Height), "Globo");
            tailBorder = CodeSprites.Add(transform, CodeSprites.Square, Edge, 940, new Vector2(0f, -Height * 0.5f - 0.12f), new Vector2(0.52f, 0.52f), "PicoOrilla");
            tailBorder.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            tail = CodeSprites.Add(transform, CodeSprites.Square, Panel, 941, new Vector2(0f, -Height * 0.5f - 0.08f), new Vector2(0.38f, 0.38f), "Pico");
            tail.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            text = WorldText.Create(transform, "", Vector2.zero, new Vector2(Width - 0.5f, Height - 0.25f), Ink, 942, null, 3.4f);
            text.fontStyle = FontStyles.Bold;
            gameObject.SetActive(false);
        }

        private void Show(string message, float seconds)
        {
            text.text = message;
            life = maxLife = Mathf.Max(1f, seconds);
            gameObject.SetActive(true);
            Place();
            Sfx.Effect("Lombriz_Ruge", 0.35f);
        }

        private void Place()
        {
            Vector2 at = follow != null ? (Vector2)follow.position + offset : fixedPoint;
            Camera cam = Camera.main;
            if (cam != null)
            {
                float halfW = cam.orthographicSize * cam.aspect, halfH = cam.orthographicSize;
                Vector2 c = cam.transform.position;
                at.x = Mathf.Clamp(at.x, c.x - halfW + Width * 0.5f + 0.3f, c.x + halfW - Width * 0.5f - 0.3f);
                at.y = Mathf.Clamp(at.y, c.y - halfH + 2.4f, c.y + halfH - Height * 0.5f - 1.6f);
            }
            transform.position = new Vector3(at.x, at.y, 0f);
        }

        private void LateUpdate()
        {
            life -= Time.deltaTime;
            if (life <= 0f) { gameObject.SetActive(false); return; }
            Place();
            float age = maxLife - life;
            float pop = age < 0.15f ? Mathf.Lerp(0.6f, 1f, age / 0.15f) : 1f;
            float fade = Mathf.Clamp01(life / 0.3f);
            transform.localScale = Vector3.one * pop;
            SetAlpha(fade);
        }

        private void SetAlpha(float a)
        {
            if (text != null) { Color c = Ink; c.a = a; text.color = c; }
            foreach (SpriteRenderer r in new[] { back, tail })
                if (r != null) { Color c = Panel; c.a = Panel.a * a; r.color = c; }
            foreach (SpriteRenderer r in new[] { border, tailBorder })
                if (r != null) { Color c = Edge; c.a = a; r.color = c; }
        }
    }
}
