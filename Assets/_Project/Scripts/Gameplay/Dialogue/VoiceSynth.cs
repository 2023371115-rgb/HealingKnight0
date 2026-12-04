using System.Collections.Generic;
using UnityEngine;

namespace HealingKnight.Gameplay.Dialogue
{
    /// <summary>
    /// SINTETIZADOR DE VOCES: con un perfil vocal (frecuencia, duración, fuente) arma un banco de 5 sonidos cortos,
    /// uno por "vocal" (cada uno un poco más agudo o más grave, más corto o más largo). Nada de voces humanas:
    /// burbujas, rugidos, piedras, zumbidos, chasquidos... El motor los toca con las letras (ver VoicePlayer).
    /// Todo se genera al vuelo (no hay archivos); si alguien graba sonidos de verdad, van en
    /// Audio/Resources/Voces/&lt;voz&gt;_1..5 y se usan esos.
    /// </summary>
    public static class VoiceSynth
    {
        public const int SampleRate = 22050;
        public const int BankSize = 5;

        // Cada sonido del banco: un poco más agudo/grave y más corto/largo (como vocales distintas).
        private static readonly float[] PitchSteps = { 1f, 1.07f, 0.93f, 1.14f, 0.87f };
        private static readonly float[] LengthSteps = { 1f, 0.88f, 1.1f, 0.8f, 1.18f };

        private static readonly Dictionary<string, AudioClip[]> banks = new Dictionary<string, AudioClip[]>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => banks.Clear();

        /// <summary>El banco de sonidos de una voz (grabaciones si existen; si no, sintetizado y guardado).</summary>
        public static AudioClip[] Bank(VoiceProfile voice)
        {
            if (voice == null || string.IsNullOrEmpty(voice.id)) return null;
            if (banks.TryGetValue(voice.id, out AudioClip[] bank) && bank != null && bank.Length > 0 && bank[0] != null) return bank;
            bank = LoadRecorded(voice.id);
            if (bank == null)
            {
                bank = new AudioClip[BankSize];
                for (int i = 0; i < BankSize; i++)
                {
                    float[] data = Render(voice, i);
                    AudioClip clip = AudioClip.Create($"Voz_{voice.id}_{i + 1}", data.Length, 1, SampleRate, false);
                    clip.SetData(data, 0);
                    bank[i] = clip;
                }
            }
            banks[voice.id] = bank;
            return bank;
        }

        private static AudioClip[] LoadRecorded(string id)
        {
            var found = new List<AudioClip>();
            for (int i = 1; i <= 8; i++)
            {
                AudioClip c = Resources.Load<AudioClip>($"Voces/{id}_{i}");
                if (c == null) break;
                found.Add(c);
            }
            return found.Count > 0 ? found.ToArray() : null;
        }

        /// <summary>Las muestras de un sonido del banco (mono, 22 050 Hz, entre -0.85 y 0.85).</summary>
        public static float[] Render(VoiceProfile v, int variant)
        {
            variant = Mathf.Clamp(variant, 0, BankSize - 1);
            string source = string.IsNullOrEmpty(v.fuente) ? "senoidal" : v.fuente.ToLowerInvariant();
            var rnd = new System.Random(Hash(v.id) * 31 + variant * 7919);
            float f0 = Mathf.Clamp(v.frecuencia, 30f, 3000f) * PitchSteps[variant];
            if (source == "distorsion") f0 = Mathf.Lerp(90f, 520f, (float)rnd.NextDouble());   // "variable"
            float dur = Mathf.Clamp(v.duracion, 15f, 400f) / 1000f * LengthSteps[variant];
            int n = Mathf.Max(64, Mathf.RoundToInt(dur * SampleRate));
            int tailSamples = source == "eco" ? Mathf.RoundToInt(0.11f * SampleRate) : 0;
            var data = new float[n + tailSamples];

            float phase = 0f, lp = 0f, lp2 = 0f, jump = 1f, crackle = 0f;
            float att = source == "balbuceo" ? 0.02f : source == "mineral" || source == "chasquido" || source == "latido" ? 0.002f : 0.006f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float x = i / (float)n;   // 0..1 dentro del sonido
                float f = f0;
                float s;
                float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
                switch (source)
                {
                    case "electronica":   // NODO: digital, limpio, con un brillito de FM
                        f = f0 * (1f + 0.02f * Mathf.Sin(2f * Mathf.PI * 9f * t));
                        s = Mathf.Sin(phase + 0.6f * Mathf.Sin(phase * 2f)) * 0.9f;
                        break;
                    case "robot":         // el caballero: pitido robótico suave
                        f = f0 * (1f + 0.12f * (1f - x));
                        s = Tanh(4f * Mathf.Sin(phase)) * 0.6f;
                        break;
                    case "triangular":
                        s = Tri(phase);
                        break;
                    case "elastica":      // goma que se estira: sube de tono
                        f = f0 * (1f + 0.35f * x);
                        s = Tri(phase) * 0.9f + 0.15f * Mathf.Sin(phase * 2f);
                        break;
                    case "resonante":     // triangular con un zumbido grave que resuena
                        s = Tri(phase) * 0.7f + 0.35f * Mathf.Sin(phase * 3.01f) * (1f - x) + 0.2f * Mathf.Sin(phase * 0.5f);
                        break;
                    case "cuadrada":      // musical, con vibrato (la reina)
                        f = f0 * (1f + 0.03f * Mathf.Sin(2f * Mathf.PI * 11f * t));
                        s = Tanh(3.5f * Mathf.Sin(phase)) * 0.65f;
                        break;
                    case "dentada":
                        s = Saw(phase) * 0.6f;
                        break;
                    case "ruido":
                        lp += OnePole(f0 * 3f) * (noise - lp);
                        s = lp * 2.2f;
                        break;
                    case "burbuja":       // "bloop": sube de tono como burbuja que revienta
                        f = f0 * (0.7f + 1.1f * Mathf.Pow(x, 1.5f));
                        s = Mathf.Sin(phase) + (i < n * 0.08f ? noise * 0.35f * (1f - i / (n * 0.08f)) : 0f);
                        break;
                    case "rugido":        // grave, con ronquido (modulado a 28 Hz) y ruido
                        lp += OnePole(f0 * 6f) * (noise - lp);
                        s = (0.6f * Saw(phase) + 0.6f * lp * 2f) * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 28f * t));
                        lp2 += OnePole(1400f) * (s - lp2);
                        s = lp2 * 1.3f;
                        break;
                    case "mineral":       // piedras que chocan: golpe de ruido y parciales que no afinan
                        s = noise * Mathf.Exp(-t * 45f) * 0.8f + Mathf.Sin(phase) * Mathf.Exp(-t * 14f)
                            + 0.5f * Mathf.Sin(phase * 2.31f) * Mathf.Exp(-t * 22f);
                        lp += OnePole(2400f) * (s - lp);
                        s = lp;
                        break;
                    case "capas":         // varias voces a la vez (la colmena, el Homúnculo grande)
                        s = (Saw(phase) + Saw(phase * 1.012f) + Mathf.Sin(phase * 1.5f) + 0.5f * Mathf.Sin(phase * 0.5f)) / 2.6f;
                        lp += OnePole(f0 * 9f) * (s - lp);
                        s = lp * 1.4f;
                        break;
                    case "fm":            // modulación de frecuencia que se va complicando
                        s = Mathf.Sin(phase + 3f * x * Mathf.Sin(phase * 1.41f));
                        break;
                    case "eco":
                        s = Mathf.Sin(phase) * 0.85f + 0.15f * Mathf.Sin(phase * 2f);
                        break;
                    case "metal":         // campanita de cristal (parciales inarmónicos)
                        s = Mathf.Sin(phase) * Mathf.Exp(-t * 18f) + 0.6f * Mathf.Sin(phase * 2.76f) * Mathf.Exp(-t * 26f)
                            + 0.4f * Mathf.Sin(phase * 5.4f) * Mathf.Exp(-t * 34f) + 0.25f * Mathf.Sin(phase * 8.93f) * Mathf.Exp(-t * 44f);
                        break;
                    case "chasquido":     // clics de radio y un pitido
                        float click = (t * 45f) % 1f;
                        s = (click < 0.18f ? noise * (1f - click / 0.18f) : 0f) * 0.7f + 0.45f * Mathf.Sin(phase);
                        break;
                    case "dragon":        // rugido de reptil con chispazos eléctricos (CRUZI)
                        lp += OnePole(f0 * 5f) * (noise - lp);
                        if (rnd.NextDouble() < 0.0025) crackle = 1f;
                        crackle *= 0.9f;
                        s = (0.65f * Saw(phase) + 0.5f * lp * 2f) * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 22f * t));
                        lp2 += OnePole(1100f) * (s - lp2);
                        s = lp2 * 1.4f + crackle * noise * 0.3f;
                        break;
                    case "derrumbe":      // piedras gigantes que rechinan y retumban (el cálculo)
                        lp += OnePole(f0 * 4f) * (noise - lp);
                        if (rnd.NextDouble() < 0.0015) crackle = 1f;
                        crackle *= 0.93f;
                        s = 0.9f * Mathf.Sin(phase) * (0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 9f * t)) + lp * 2.4f + crackle * noise * 0.5f;
                        lp2 += OnePole(900f) * (s - lp2);
                        s = Tanh(1.6f * lp2) * 1.1f;
                        break;
                    case "electrica":     // zumbido eléctrico con chispazos
                        if (rnd.NextDouble() < 0.012) crackle = 1f;
                        crackle *= 0.9f;
                        s = 0.55f * Tanh(3f * Mathf.Sin(phase)) + crackle * noise * 0.8f;
                        break;
                    case "latido":        // pum-pum grave
                        float beat2 = 0.42f * n / SampleRate;
                        s = Thump(t, f0) + (t > beat2 ? 0.8f * Thump(t - beat2, f0 * 0.9f) : 0f);
                        break;
                    case "estatica":      // estática y sierra; la envolvente va al revés (crece y se corta)
                        lp += OnePole(f0 * 8f) * (noise - lp);
                        s = 0.55f * lp * 2f + 0.5f * Saw(phase);
                        break;
                    case "balbuceo":      // bebé: suave, con vibrato y subiendo un poquito
                        f = f0 * (1f + 0.04f * Mathf.Sin(2f * Mathf.PI * 7f * t)) * (1f + 0.1f * x);
                        s = Mathf.Sin(phase) * 0.8f + 0.22f * Mathf.Sin(phase * 2.5f);
                        break;
                    case "distorsion":    // roto: el tono brinca, saturado y con pocos bits
                        if (i % Mathf.Max(1, Mathf.RoundToInt(0.02f * SampleRate)) == 0) jump = Mathf.Lerp(0.6f, 1.6f, (float)rnd.NextDouble());
                        f = f0 * jump;
                        s = Tanh(1.8f * (0.6f * Saw(phase) + 0.5f * noise));
                        s = Mathf.Round(s * 12f) / 12f;
                        break;
                    default:              // senoidal
                        s = Mathf.Sin(phase);
                        break;
                }
                phase += 2f * Mathf.PI * f / SampleRate;   // sin "dar la vuelta": los sonidos duran menos de medio segundo

                float env = Mathf.Min(1f, t / att) * (1f - x * x);
                if (source == "estatica") env = Mathf.Pow(x, 0.6f) * (x > 0.92f ? (1f - x) / 0.08f : 1f);
                if (source == "mineral" || source == "metal" || source == "latido" || source == "chasquido") env = Mathf.Min(1f, t / att) * (1f - x);
                data[i] = s * env;
            }

            if (tailSamples > 0)
            {
                // Eco: dos repeticiones más bajitas.
                int d1 = Mathf.RoundToInt(0.045f * SampleRate), d2 = Mathf.RoundToInt(0.09f * SampleRate);
                for (int i = data.Length - 1; i >= 0; i--)
                {
                    float add = 0f;
                    if (i - d1 >= 0 && i - d1 < n) add += data[i - d1] * 0.45f;
                    if (i - d2 >= 0 && i - d2 < n) add += data[i - d2] * 0.22f;
                    data[i] += add;
                }
            }

            Normalize(data, 0.85f);
            // Sin clic al final.
            int fade = Mathf.Min(data.Length, Mathf.RoundToInt(0.004f * SampleRate));
            for (int i = 0; i < fade; i++) data[data.Length - 1 - i] *= i / (float)fade;
            return data;
        }

        private static float Thump(float t, float f)
        {
            float freq = f * (1f + 1.5f * Mathf.Exp(-t * 30f));
            float s = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 16f);
            // Saturado y con su armónico: un "pum" grave que también se oye en bocinas chiquitas (celular, laptop).
            return Tanh(2.5f * s) * 0.8f + 0.25f * Mathf.Sin(4f * Mathf.PI * freq * t) * Mathf.Exp(-t * 24f);
        }

        private static float Tri(float phase)
        {
            float p = Mathf.Repeat(phase / (2f * Mathf.PI), 1f);
            return 4f * Mathf.Abs(p - 0.5f) - 1f;
        }

        private static float Saw(float phase) => 2f * Mathf.Repeat(phase / (2f * Mathf.PI), 1f) - 1f;

        private static float Tanh(float v)
        {
            float e = Mathf.Exp(2f * Mathf.Clamp(v, -10f, 10f));
            return (e - 1f) / (e + 1f);
        }

        private static float OnePole(float cutoff) => 1f - Mathf.Exp(-2f * Mathf.PI * Mathf.Clamp(cutoff, 20f, SampleRate * 0.45f) / SampleRate);

        private static void Normalize(float[] data, float peak)
        {
            float max = 0f;
            foreach (float d in data) max = Mathf.Max(max, Mathf.Abs(d));
            if (max < 1e-5f) return;
            float k = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] *= k;
        }

        private static int Hash(string s)
        {
            unchecked
            {
                int h = 17;
                if (s != null) foreach (char c in s) h = h * 31 + c;
                return h & 0x7fffffff;
            }
        }
    }
}
