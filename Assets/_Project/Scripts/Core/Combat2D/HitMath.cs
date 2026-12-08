using UnityEngine;

namespace HealingKnight.Core.Combat2D
{
    /// <summary>Choques simples en 2D (vista lateral) para disparos, golpes y explosiones.</summary>
    public static class HitMath
    {
        /// <summary>¿Un círculo toca un rectángulo?</summary>
        public static bool CircleOverlapsRect(Vector2 center, float radius, Rect rect)
        {
            float x = Mathf.Clamp(center.x, rect.xMin, rect.xMax);
            float y = Mathf.Clamp(center.y, rect.yMin, rect.yMax);
            float dx = center.x - x;
            float dy = center.y - y;
            return dx * dx + dy * dy <= radius * radius;
        }

        public static bool RectsOverlap(Rect a, Rect b)
        {
            return a.xMin <= b.xMax && a.xMax >= b.xMin && a.yMin <= b.yMax && a.yMax >= b.yMin;
        }

        /// <summary>Primer contacto de un círculo en movimiento con un rectángulo, en fracción del trayecto.</summary>
        public static bool SweepCircleRect(Vector2 from, Vector2 delta, float radius, Rect rect, out float fraction)
        {
            fraction = 0f;
            if (CircleOverlapsRect(from, radius, rect)) return true;

            float entry = 0f, exit = 1f;
            if (!ClipAxis(from.x, delta.x, rect.xMin - radius, rect.xMax + radius, ref entry, ref exit) ||
                !ClipAxis(from.y, delta.y, rect.yMin - radius, rect.yMax + radius, ref entry, ref exit)) return false;

            Vector2 contact = from + delta * entry;
            if ((contact.x >= rect.xMin && contact.x <= rect.xMax) ||
                (contact.y >= rect.yMin && contact.y <= rect.yMax))
            {
                fraction = entry;
                return true;
            }

            // En una esquina el contorno expandido es redondo. Con el primer punto de entrada
            // fuera del círculo, todavía podemos alcanzar una cara o esa esquina más adelante.
            float best = float.PositiveInfinity;
            CheckCorner(from, delta, radius, new Vector2(rect.xMin, rect.yMin), ref best);
            CheckCorner(from, delta, radius, new Vector2(rect.xMin, rect.yMax), ref best);
            CheckCorner(from, delta, radius, new Vector2(rect.xMax, rect.yMin), ref best);
            CheckCorner(from, delta, radius, new Vector2(rect.xMax, rect.yMax), ref best);
            fraction = best;
            return best <= 1f;
        }

        private static void CheckCorner(Vector2 from, Vector2 delta, float radius, Vector2 corner, ref float best)
        {
            Vector2 offset = from - corner;
            float a = delta.sqrMagnitude;
            float b = Vector2.Dot(offset, delta);
            float c = offset.sqrMagnitude - radius * radius;
            float discriminant = b * b - a * c;
            if (a <= 0f || discriminant < 0f) return;
            float t = (-b - Mathf.Sqrt(discriminant)) / a;
            if (t >= 0f && t < best) best = t;
        }

        private static bool ClipAxis(float origin, float delta, float min, float max, ref float entry, ref float exit)
        {
            if (delta == 0f) return origin >= min && origin <= max;
            float a = (min - origin) / delta;
            float b = (max - origin) / delta;
            entry = Mathf.Max(entry, Mathf.Min(a, b));
            exit = Mathf.Min(exit, Mathf.Max(a, b));
            return entry <= exit;
        }

        /// <summary>Rectángulo a partir de un centro y un tamaño.</summary>
        public static Rect FromCenter(Vector2 center, Vector2 size)
        {
            return new Rect(center.x - size.x * 0.5f, center.y - size.y * 0.5f, size.x, size.y);
        }

        /// <summary>¿'source' está delante de quien mira hacia 'facing' (-1 o 1)?</summary>
        public static bool IsInFront(float ownerX, int facing, float sourceX, float tolerance = 0.05f)
        {
            float dx = sourceX - ownerX;
            if (Mathf.Abs(dx) <= tolerance) return true;
            return Mathf.Sign(dx) == Mathf.Sign(facing);
        }
    }

    /// <summary>Salto con altura y tiempo al punto más alto fijos (la altura siempre es la misma).</summary>
    public static class JumpMath
    {
        public static float Gravity(float height, float timeToApex)
        {
            return 2f * height / (timeToApex * timeToApex);
        }

        public static float InitialVelocity(float height, float timeToApex)
        {
            return 2f * height / timeToApex;
        }
    }

    /// <summary>
    /// Dirección de disparo estilo Metal Slug a partir de los controles.
    /// Arriba = apuntar arriba; arriba + lado = diagonal; abajo solo en el aire (en el suelo es agacharse).
    /// </summary>
    public static class AimMath
    {
        public static Vector2 Resolve(Vector2 input, int facing, bool grounded, float deadZone = 0.5f)
        {
            bool up = input.y > deadZone;
            bool down = input.y < -deadZone;
            bool side = Mathf.Abs(input.x) > deadZone;
            int dirX = side ? (input.x > 0f ? 1 : -1) : facing;

            if (up && side) return new Vector2(dirX, 1f).normalized;
            if (up) return Vector2.up;
            if (down && !grounded && side) return new Vector2(dirX, -1f).normalized;
            if (down && !grounded) return Vector2.down;
            return new Vector2(dirX, 0f);
        }

        /// <summary>Apuntado libre (mouse o stick derecho): dirección del hombro al punto. Si está encima, hacia donde mira.</summary>
        public static Vector2 Toward(Vector2 from, Vector2 to, int facing)
        {
            Vector2 d = to - from;
            return d.sqrMagnitude < 0.0001f ? new Vector2(facing, 0f) : d.normalized;
        }

        /// <summary>
        /// Con el botón de fijar (como en Cuphead): no te mueves y apuntas libre en 8 direcciones,
        /// incluso abajo en diagonal estando en el suelo. Recto abajo solo en el aire.
        /// </summary>
        public static Vector2 ResolveLocked(Vector2 input, int facing, bool grounded, float deadZone = 0.5f)
        {
            bool up = input.y > deadZone;
            bool down = input.y < -deadZone;
            bool side = Mathf.Abs(input.x) > deadZone;
            int dirX = side ? (input.x > 0f ? 1 : -1) : facing;

            if (up && side) return new Vector2(dirX, 1f).normalized;
            if (up) return Vector2.up;
            if (down && (side || grounded)) return new Vector2(dirX, -1f).normalized;
            if (down) return Vector2.down;
            return new Vector2(dirX, 0f);
        }
    }
}
