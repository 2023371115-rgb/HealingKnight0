using System.Collections.Generic;
using HealingKnight.Core.Combat;
using UnityEngine;

namespace HealingKnight.Gameplay.Hazards
{
    /// <summary>
    /// Carga (una sola vez, con caché) los sprites de BarrerasRespiratoriasV2 y entrega las medidas del cuerpo de cada uno.
    /// Cada carpeta de Resources contiene SOLO los frames de una animación, ordenados por nombre (_00, _01...).
    /// Si una carpeta no tiene exactamente los frames esperados no se usa el arte nuevo (queda el anterior).
    /// </summary>
    internal static class BarrierArtV2
    {
        private const string Root = "BarrerasRespiratoriasV2/";
        private static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => cache.Clear();

        public static string Character(ThreatType threat) => threat == ThreatType.Mucosidad ? "Mucosidad" : "Inflamacion";

        /// <summary>Frames de "Mucosidad/Idle", "Inflamacion/Pulso"... o null si faltan o sobran.</summary>
        public static Sprite[] Get(string folder, int expectedFrames)
        {
            if (cache.TryGetValue(folder, out Sprite[] found)) return found;
            Sprite[] frames = Resources.LoadAll<Sprite>(Root + folder);
            if (frames == null || frames.Length != expectedFrames)
            {
                frames = null;
            }
            else
            {
                System.Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            }
            cache[folder] = frames;
            return frames;
        }

        /// <summary>
        /// Medidas del cuerpo del sprite en unidades del mundo con escala 1:
        /// x = ancho, y = alto, z = desplazamiento horizontal del centro del cuerpo respecto al pivote.
        /// </summary>
        public static bool Body(Sprite sprite, out Vector3 body)
        {
            body = default;
            if (sprite == null) return false;
            float ppu = Mathf.Max(1f, sprite.pixelsPerUnit);
            if (BarrierArtMetrics.Table.TryGetValue(sprite.name, out var m))
            {
                body = new Vector3(m.w / ppu, m.h / ppu, m.cx / ppu);
                return true;
            }
            Bounds b = sprite.bounds;
            body = new Vector3(b.size.x, b.size.y, 0f);
            return true;
        }
    }
}
