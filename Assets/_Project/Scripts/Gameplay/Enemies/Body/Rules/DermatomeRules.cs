using System;

namespace HealingKnight.Gameplay.Enemies.Rules
{
    /// <summary>
    /// DERMATOMA de la culebrilla (N-03): al reactivarse, la varicela-zóster sale en UNA franja de UN solo lado
    /// (el nervio de ese lado). La franja NUNCA cruza la mitad de la arena: el otro lado es seguro.
    /// Lógica pura (sin Unity).
    /// </summary>
    public static class DermatomeRules
    {
        public enum Side { Left = -1, Right = 1 }

        /// <summary>Elige el lado del brote. Con 'previous', cambia de lado con probabilidad 'switchChance'.</summary>
        public static Side Choose(Random rng, Side? previous, float switchChance)
        {
            if (rng == null) rng = new Random();
            if (previous == null) return rng.NextDouble() < 0.5 ? Side.Left : Side.Right;
            bool flip = rng.NextDouble() < switchChance;
            return flip ? Opposite(previous.Value) : previous.Value;
        }

        public static Side Opposite(Side s) => s == Side.Left ? Side.Right : Side.Left;

        /// <summary>
        /// 'count' posiciones repartidas en la mitad 'side' de [from, to], sin acercarse a la mitad más de 'margin'
        /// ni a la orilla más de 'edge'.
        /// </summary>
        public static float[] BandPositions(Side side, float from, float to, int count, float margin, float edge = 0.6f)
        {
            count = Math.Max(0, count);
            var result = new float[count];
            if (count == 0) return result;
            float mid = (from + to) * 0.5f;
            float a = side == Side.Right ? mid + margin : from + edge;
            float b = side == Side.Right ? to - edge : mid - margin;
            if (b < a) { float c = (a + b) * 0.5f; a = b = c; }
            for (int i = 0; i < count; i++)
            {
                float k = count == 1 ? 0.5f : i / (float)(count - 1);
                result[i] = a + (b - a) * k;
            }
            return result;
        }

        /// <summary>¿El punto está del lado 'side' (respetando el margen de la mitad)?</summary>
        public static bool OnSide(float x, Side side, float from, float to, float margin)
        {
            float mid = (from + to) * 0.5f;
            return side == Side.Right ? x >= mid + margin - 1e-4f : x <= mid - margin + 1e-4f;
        }

        /// <summary>Recorta 'x' para que se quede de su lado (lo que se esparce no cruza la mitad).</summary>
        public static float ClampToSide(float x, Side side, float from, float to, float margin)
        {
            float mid = (from + to) * 0.5f;
            return side == Side.Right ? Math.Max(mid + margin, Math.Min(to, x)) : Math.Min(mid - margin, Math.Max(from, x));
        }
    }
}
