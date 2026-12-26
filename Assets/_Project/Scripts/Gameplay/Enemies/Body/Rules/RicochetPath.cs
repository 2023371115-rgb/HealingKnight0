using System;
using System.Collections.Generic;

namespace HealingKnight.Gameplay.Enemies.Rules
{
    /// <summary>
    /// UNA PELOTA QUE REBOTA en una caja (dos paredes, piso y techo). Reglas puras, sin Unity: el jefe pone el dibujo, el
    /// golpe y el sonido. Va en línea recta y a velocidad constante, como pelota de hule.
    ///  - IMPREVISIBLE: en cada rebote cambia un poco de ángulo y a veces busca caer donde estás.
    ///  - JUSTO: en cuanto toca el piso ya está decidido dónde lo va a volver a tocar (LandingX), así el jefe lo marca con
    ///    tiempo. El ángulo siempre queda entre MinAngle y MaxAngle: nunca rueda pegada al piso (no habría cómo pasarla)
    ///    ni se queda subiendo y bajando en el mismo lugar.
    /// Los límites son para el CENTRO de la pelota (ya descontado su radio).
    /// </summary>
    public sealed class RicochetPath
    {
        public enum Surface { LeftWall, RightWall, Floor, Ceiling }

        private struct Leg
        {
            public float fromX, fromY, dirX, dirY, length;
            public Surface hit;
        }

        private const int Candidates = 14, MaxLegs = 9;
        private const float Corner = 0.5f;   // más cerca que esto de la otra superficie = pegó en la esquina: un solo rebote

        private readonly float minX, maxX, minY, maxY;
        private readonly Func<float> random;
        private List<Leg> legs = new List<Leg>(), chosen = new List<Leg>(), trial = new List<Leg>();
        private int index;
        private float done;

        /// <summary>Ángulos permitidos (grados sobre la horizontal) y cuánto puede cambiar en cada rebote.</summary>
        public float MinAngle { get; set; } = 40f;
        public float MaxAngle { get; set; } = 64f;
        public float Jitter { get; set; } = 11f;

        /// <summary>Un bulto del piso donde no debe caer (el pliegue nasal). AvoidHalf = 0: no hay.</summary>
        public float AvoidX { get; set; }
        public float AvoidHalf { get; set; }

        /// <summary>A dónde quiere caer la próxima vez que toque el piso (null = donde salga).</summary>
        public float? Target { get; set; }

        /// <summary>¿Se vale caer ahí después de recorrer esa distancia? (el jefe revisa que alcances a quitarte). null = siempre.</summary>
        public Func<float, float, bool> Fair { get; set; }

        public float X { get; private set; }
        public float Y { get; private set; }
        public float DirX => legs.Count > 0 ? legs[index].dirX : 0f;
        public float DirY => legs.Count > 0 ? legs[index].dirY : 1f;

        /// <param name="random">Número al azar de 0 a 1.</param>
        public RicochetPath(float minX, float maxX, float minY, float maxY, Func<float> random)
        {
            this.minX = Math.Min(minX, maxX);
            this.maxX = Math.Max(minX, maxX);
            this.minY = Math.Min(minY, maxY);
            this.maxY = Math.Max(minY, maxY);
            this.random = random ?? (() => 0.5f);
        }

        /// <summary>Dónde va a tocar el piso y cuánto le falta recorrer para llegar.</summary>
        public float LandingX
        {
            get
            {
                Leg last = legs[legs.Count - 1];
                return last.fromX + last.dirX * last.length;
            }
        }

        public float DistanceToLanding
        {
            get
            {
                float d = -done;
                for (int i = index; i < legs.Count; i++) d += legs[i].length;
                return d;
            }
        }

        /// <summary>Sale disparada desde ahí hacia 'side' (1 derecha, -1 izquierda). Ya queda decidida su primera caída.</summary>
        public void Launch(float x, float y, int side)
        {
            X = Clamp(x, minX, maxX);
            Y = Clamp(y, minY, maxY);
            if (X <= minX + Corner) side = 1;
            else if (X >= maxX - Corner) side = -1;
            Plan(side >= 0 ? 1f : -1f, 0f, null);
        }

        /// <summary>
        /// Avanza 'distance'. true = llegó a una superficie ('hit') y 'distance' trae lo que sobró: vuelve a llamarlo.
        /// </summary>
        public bool Advance(ref float distance, out Surface hit)
        {
            Leg leg = legs[index];
            hit = leg.hit;
            float left = leg.length - done;
            if (distance < left)
            {
                done += distance;
                distance = 0f;
                X = leg.fromX + leg.dirX * done;
                Y = leg.fromY + leg.dirY * done;
                return false;
            }
            distance -= Math.Max(0f, left);
            done = 0f;
            X = leg.fromX + leg.dirX * leg.length;
            Y = leg.fromY + leg.dirY * leg.length;
            if (index < legs.Count - 1) index++;
            else Plan(leg.dirX, leg.dirY, leg.hit);
            return true;
        }

        // ---------------------------------------------------------------- lo que sigue, hasta volver a tocar el piso

        /// <summary>Prueba varios caminos hasta el piso y se queda con el que cae más cerca de Target (sin caer en el bulto).</summary>
        private void Plan(float inX, float inY, Surface? from)
        {
            float bestScore = float.MaxValue;
            for (int c = 0; c < Candidates; c++)
            {
                trial.Clear();
                Trace(trial, inX, inY, from);
                Leg last = trial[trial.Count - 1];
                float land = last.fromX + last.dirX * last.length, travel = 0f;
                foreach (Leg leg in trial) travel += leg.length;
                float score = Target.HasValue ? Math.Abs(land - Target.Value) : random();
                if (Fair != null && !Fair(land, travel)) score += 50f;
                float inside = AvoidHalf - Math.Abs(land - AvoidX);
                if (AvoidHalf > 0f && inside > 0f) score += 100f + inside;
                if (last.hit != Surface.Floor) score += 1000f;
                if (score >= bestScore) continue;
                bestScore = score;
                Swap(ref trial, ref chosen);
            }
            Swap(ref legs, ref chosen);
            index = 0;
            done = 0f;
        }

        private static void Swap(ref List<Leg> a, ref List<Leg> b)
        {
            List<Leg> keep = a;
            a = b;
            b = keep;
        }

        private void Trace(List<Leg> path, float inX, float inY, Surface? from)
        {
            float x = X, y = Y;
            Surface? wall = from;
            for (int i = 0; i < MaxLegs; i++)
            {
                Leave(x, y, ref inX, ref inY, wall);
                Leg leg = Next(x, y, inX, inY);
                path.Add(leg);
                if (leg.hit == Surface.Floor) return;
                x += leg.dirX * leg.length;
                y += leg.dirY * leg.length;
                wall = leg.hit;
            }
        }

        /// <summary>Rebota (espejo) y le cambia un poco el ángulo. Si está en una esquina, sale de las dos superficies.</summary>
        private void Leave(float x, float y, ref float dx, ref float dy, Surface? wall)
        {
            float angle;
            if (wall == null)
            {
                // El lanzamiento: hacia arriba o hacia abajo, el ángulo que sea.
                angle = MinAngle + (MaxAngle - MinAngle) * random();
                dy = random() < 0.5f ? -1f : 1f;
            }
            else
            {
                angle = (float)(Math.Atan2(Math.Abs(dy), Math.Abs(dx)) * 180.0 / Math.PI) + (random() * 2f - 1f) * Jitter;
                if (wall == Surface.LeftWall) dx = 1f;
                else if (wall == Surface.RightWall) dx = -1f;
                else dy = wall == Surface.Floor ? 1f : -1f;
            }
            if (x <= minX + Corner) dx = 1f;
            else if (x >= maxX - Corner) dx = -1f;
            if (y <= minY + Corner) dy = 1f;
            else if (y >= maxY - Corner) dy = -1f;
            double a = Clamp(angle, MinAngle, MaxAngle) * Math.PI / 180.0;
            dx = (float)Math.Cos(a) * (dx >= 0f ? 1f : -1f);
            dy = (float)Math.Sin(a) * (dy >= 0f ? 1f : -1f);
        }

        private Leg Next(float x, float y, float dx, float dy)
        {
            float tx = dx > 0f ? (maxX - x) / dx : (minX - x) / dx;
            float ty = dy > 0f ? (maxY - y) / dy : (minY - y) / dy;
            bool side = tx < ty;
            return new Leg
            {
                fromX = x, fromY = y, dirX = dx, dirY = dy, length = Math.Max(0.01f, side ? tx : ty),
                hit = side ? (dx > 0f ? Surface.RightWall : Surface.LeftWall) : dy > 0f ? Surface.Ceiling : Surface.Floor
            };
        }

        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
