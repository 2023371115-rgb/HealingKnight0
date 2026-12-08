using TMPro;
using UnityEngine;

namespace HealingKnight.Gameplay.Dialogue
{
    /// <summary>
    /// EFECTOS DE LETRAS para cualquier texto de TextMeshPro (globos del mundo y cuadro de diálogo): vibrar,
    /// temblor, onda, rebote, pulso, distorsión y golpe (cada letra cae pesada). Mueve los vértices de cada letra
    /// cada cuadro, en tiempo real (funciona con el juego en pausa). Se apaga si en opciones quitas los efectos.
    /// </summary>
    [DisallowMultipleComponent]
    public class TextFx : MonoBehaviour
    {
        public enum Mode { None, Vibrar, Temblor, Onda, Rebote, Pulso, Distorsion, Golpe }

        private TMP_Text text;
        private Mode mode = Mode.None;
        private float[] appeared = new float[0];
        private int lastVisible;
        private bool touched;

        public Mode Current => mode;

        public static Mode Parse(string name)
        {
            switch ((name ?? "").Trim().ToLowerInvariant())
            {
                case "vibrar": return Mode.Vibrar;
                case "temblor": return Mode.Temblor;
                case "onda": return Mode.Onda;
                case "rebote": return Mode.Rebote;
                case "pulso": return Mode.Pulso;
                case "distorsion": case "distorsión": return Mode.Distorsion;
                case "golpe": return Mode.Golpe;
                default: return Mode.None;
            }
        }

        /// <summary>Le pone (o cambia) el efecto a un texto.</summary>
        public static TextFx Attach(TMP_Text target, Mode mode)
        {
            if (target == null) return null;
            TextFx fx = target.GetComponent<TextFx>();
            if (fx == null) fx = target.gameObject.AddComponent<TextFx>();
            fx.text = target;
            fx.SetMode(mode);
            return fx;
        }

        public void SetMode(Mode value)
        {
            mode = value;
            lastVisible = 0;
            if (appeared.Length > 0) System.Array.Clear(appeared, 0, appeared.Length);
        }

        private void Awake() => text = GetComponent<TMP_Text>();

        private void LateUpdate()
        {
            if (text == null || !text.gameObject.activeInHierarchy) return;
            bool active = mode != Mode.None && DialogueSettings.LetterEffects;
            if (!active)
            {
                if (touched) { text.ForceMeshUpdate(); touched = false; }
                return;
            }

            text.ForceMeshUpdate();   // vértices limpios cada cuadro
            TMP_TextInfo info = text.textInfo;
            int count = info.characterCount;
            if (count <= 0 || info.characterInfo == null) return;
            if (appeared.Length < count) System.Array.Resize(ref appeared, count + 16);
            float now = Time.unscaledTime;
            int visible = Mathf.Min(count, text.maxVisibleCharacters);
            if (visible < lastVisible) lastVisible = 0;   // texto nuevo
            for (int i = lastVisible; i < visible; i++) appeared[i] = now;
            lastVisible = visible;

            for (int i = 0; i < visible && i < info.characterInfo.Length; i++)
            {
                TMP_CharacterInfo ch = info.characterInfo[i];
                if (!ch.isVisible) continue;
                int m = ch.materialReferenceIndex, v = ch.vertexIndex;
                if (info.meshInfo == null || m < 0 || m >= info.meshInfo.Length) continue;
                Vector3[] verts = info.meshInfo[m].vertices;
                if (verts == null || v + 3 >= verts.Length) continue;
                float h = Mathf.Abs(verts[v + 1].y - verts[v].y);
                if (h <= 0f) continue;
                Vector3 center = (verts[v] + verts[v + 2]) * 0.5f;
                float age = now - appeared[i];
                Vector3 offset = Vector3.zero;
                float sx = 1f, sy = 1f, rot = 0f;
                switch (mode)
                {
                    case Mode.Vibrar:
                        offset = new Vector3(Noise(now * 30f + i) - 0.5f, Noise(now * 30f + i * 1.7f + 3f) - 0.5f, 0f) * h * 0.09f;
                        break;
                    case Mode.Temblor:
                        offset = new Vector3(Noise(now * 24f + i) - 0.5f, Noise(now * 24f + i * 2.3f + 9f) - 0.5f, 0f) * h * 0.2f;
                        rot = (Noise(now * 18f + i * 0.7f) - 0.5f) * 10f;
                        break;
                    case Mode.Onda:
                        offset.y = Mathf.Sin(now * 6f + i * 0.5f) * h * 0.12f;
                        break;
                    case Mode.Rebote:
                        offset.y = Mathf.Abs(Mathf.Sin(now * 5f + i * 0.35f)) * h * 0.12f;
                        if (age < 0.25f) offset.y += (1f - age / 0.25f) * h * 0.5f;
                        break;
                    case Mode.Pulso:
                        float p = Mathf.Max(0f, Mathf.Sin(now * 6f - i * 0.22f));
                        sx = sy = 1f + 0.14f * p * p;
                        break;
                    case Mode.Distorsion:
                        float slot = Mathf.Floor(now * 9f);
                        if (Noise(slot * 13.1f + i * 7.7f) > 0.82f)
                        {
                            offset.x = (Noise(slot + i) - 0.5f) * h * 0.45f;
                            sy = Mathf.Lerp(0.75f, 1.35f, Noise(slot * 3.3f + i));
                        }
                        offset += new Vector3(Noise(now * 40f + i) - 0.5f, Noise(now * 37f + i + 5f) - 0.5f, 0f) * h * 0.06f;
                        break;
                    case Mode.Golpe:
                        if (age < 0.16f)
                        {
                            float k = 1f - age / 0.16f;
                            sx = sy = 1f + 0.8f * k;
                            offset.y = k * h * 0.35f;
                        }
                        break;
                }
                Quaternion q = Quaternion.Euler(0f, 0f, rot);
                for (int k = 0; k < 4; k++)
                {
                    Vector3 d = verts[v + k] - center;
                    d = q * new Vector3(d.x * sx, d.y * sy, d.z);
                    verts[v + k] = center + d + offset;
                }
            }
            text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
            touched = true;
        }

        private static float Noise(float x)
        {
            float s = Mathf.Sin(x * 12.9898f) * 43758.5453f;
            return s - Mathf.Floor(s);
        }
    }
}
