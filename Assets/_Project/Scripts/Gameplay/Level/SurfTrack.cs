using System.Collections.Generic;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// ARMA LA CARRERA DE LA MÉDULA (los cinco tramos contra el Poliovirus). Lo usan SceneSetup al crear la escena y
    /// AxonSurf al abrir una escena vieja: así todas tienen la misma distribución sin tener que volver a crearla.
    ///  - CUATRO líneas eléctricas (antes tres) y más arriba: la de abajo queda a 1.5 u del piso (antes 0.5).
    ///  - Cada patrón se prueba con SurfRouteRules antes de dejarlo puesto: desde cualquier fibra y en cualquier
    ///    momento del ritmo de las descargas tiene que haber por dónde pasar. Si no, se vuelve a sortear.
    ///  - Una descarga NUNCA tapa las cuatro fibras a la vez: las COMPUERTAS alternan dos y dos, con una pausa entre
    ///    una y otra. Las lesiones van en todas, pero se saltan.
    ///  - Cada 75-95 u hay un descanso sin obstáculos (ahí van los puntos de regreso).
    /// Con la misma semilla sale siempre igual.
    /// </summary>
    public static class SurfTrack
    {
        /// <summary>Número de distribución: súbelo si cambias los patrones y las escenas viejas se rearman solas.</summary>
        public const int Layout = 2;
        public const int Lanes = 4;
        public const float LaneGap = 2.1f, Rise = 1.5f;
        /// <summary>Encuadre de la carrera: medio alto de la pantalla y a qué altura sobre la fibra de abajo va su centro.</summary>
        public const float ViewSize = 6f, ViewCenter = 3.36f;

        /// <summary>Compuerta: dos fibras prendidas 0.95 s, pausa de 0.55 s sin nada, y luego las otras dos.</summary>
        public const float GatePeriod = 3f, GateOn = 0.95f;
        private const float DischargeOn = 0.85f;
        private static readonly float[] Speeds = { 1f, 0.7f, 1.25f };   // crucero, frenando y acelerando

        private enum Pattern { Line, Blocks, Lesions, Discharge, Germs, Corridor, Ladder, Gate, DeadFiber, Nodes, LesionField, Stairs }

        /// <summary>Pone las cuatro líneas a su altura y llena el tramo.</summary>
        public static void Build(AxonSurf surf, int tramo)
        {
            surf.UseRaceLayout(Lanes, LaneGap, Rise, Layout);
            surf.SetTramo(tramo);
            surf.ClearTrack();
            Fill(surf, tramo, tramo * 1000 + Mathf.RoundToInt(surf.StartX));
        }

        private static Pattern[] Pool(int tramo, float progress)
        {
            switch (tramo)
            {
                case 1:
                    if (progress < 0.15f) return new[] { Pattern.Line, Pattern.Blocks };
                    if (progress < 0.4f) return new[] { Pattern.Line, Pattern.Blocks, Pattern.Lesions, Pattern.Germs };
                    return new[] { Pattern.Line, Pattern.Blocks, Pattern.Lesions, Pattern.Discharge, Pattern.Germs, Pattern.Corridor, Pattern.Ladder };
                case 2:
                    return new[] { Pattern.Line, Pattern.Blocks, Pattern.Lesions, Pattern.Discharge, Pattern.Germs, Pattern.Corridor,
                        Pattern.Gate, Pattern.DeadFiber, Pattern.DeadFiber, Pattern.Stairs };
                case 3:
                    return new[] { Pattern.Nodes, Pattern.Nodes, Pattern.LesionField, Pattern.Lesions, Pattern.Discharge, Pattern.Germs,
                        Pattern.Blocks, Pattern.Corridor, Pattern.Gate };
                case 4:
                    return new[] { Pattern.Discharge, Pattern.Gate, Pattern.Corridor, Pattern.Blocks, Pattern.Germs, Pattern.Lesions, Pattern.Stairs };
                default:
                    return new[] { Pattern.Blocks, Pattern.Lesions, Pattern.Discharge, Pattern.Germs, Pattern.Corridor, Pattern.Gate,
                        Pattern.DeadFiber, Pattern.Nodes, Pattern.LesionField, Pattern.Stairs };
            }
        }

        private static float Width(Pattern p)
        {
            switch (p)
            {
                case Pattern.Line: return 5f;
                case Pattern.Germs: return 6f;
                case Pattern.Ladder: return 10f;
                case Pattern.Gate: return 6f;
                case Pattern.DeadFiber: return 9f;
                case Pattern.Nodes: return 19f;       // los nodos aceleran: deja más espacio para ver lo que sigue
                case Pattern.LesionField: return 9f;
                case Pattern.Stairs: return 10f;
                default: return 4f;
            }
        }

        private static void Fill(AxonSurf s, int tramo, int seed)
        {
            var rnd = new System.Random(seed);
            float from = s.StartX, len = s.EndX - s.StartX;
            float x = from + 10f, end = s.EndX - 7f, clearFrom = from + 1.6f;
            float gapMin = tramo == 1 ? 7f : tramo == 2 ? 6f : tramo == 3 ? 5.5f : 5f;
            float gapMax = gapMin + 3f;
            float nextMyelin = from + 55f, nextVaccine = from + 110f, nextRest = from + 85f;
            Pattern last = Pattern.Line;
            while (x < end)
            {
                if (s.NearCrossing(x, 4f)) { x += 1f; continue; }
                if (x >= nextRest && x + 14f < end && !s.NearCrossing(x + 12f, 4f))
                {
                    // Respiro: solo premios. Si te mueres, regresas al principio de este espacio.
                    s.AddResume(x);
                    s.AddLine(x + 4f, x + 8f, 4, rnd.Next(Lanes));
                    clearFrom = x;
                    x += 12f;
                    nextRest = x + 75f + (float)rnd.NextDouble() * 20f;
                    continue;
                }

                Pattern[] pool = Pool(tramo, (x - from) / len);
                Pattern pattern = pool[rnd.Next(pool.Length)];
                if (pattern == last && pool.Length > 2) pattern = pool[rnd.Next(pool.Length)];   // que no se repita tanto
                float width = Width(pattern);
                if (x + width > end) break;
                if (s.NearCrossing(x + width, 4f)) { x += 1f; continue; }

                bool placed = false;
                for (int attempt = 0; attempt < 14 && !placed; attempt++)
                {
                    AxonSurf.TrackMark mark = s.Mark();
                    Place(s, pattern, x, tramo, rnd);
                    if (IsFair(s, clearFrom, x + width + 1f, last == Pattern.Nodes)) placed = true;
                    else s.Rewind(mark);
                }
                if (!placed) { x += 2f; continue; }   // no cupo con una ruta justa: más adelante
                last = pattern;
                clearFrom = x + width;
                x += width + gapMin + (float)rnd.NextDouble() * (gapMax - gapMin);

                if (x >= nextMyelin) { s.AddMyelin(x - 2.5f, rnd.Next(Lanes)); nextMyelin += 55f + rnd.Next(20); }
                if (tramo >= 2 && x >= nextVaccine) { s.AddVaccine(x - 1.5f, rnd.Next(Lanes)); nextVaccine += 120f + rnd.Next(40); }
            }
        }

        /// <summary>
        /// ¿Se puede pasar de 'fromX' a 'toX' sin golpes? Desde las cuatro fibras y para cada momento del ritmo de las
        /// descargas, a velocidad de crucero (sin obligarte a frenar) y también frenando o acelerando. 'boosted' = vienes
        /// de los nodos de Ranvier, casi al doble de velocidad: también así tiene que haber por dónde.
        /// </summary>
        public static bool IsFair(AxonSurf s, float fromX, float toX, bool boosted = false)
        {
            List<SurfHazard> hazards = s.HazardsBetween(fromX - 1f, toX + 2f);
            float period = 0f;
            foreach (SurfHazard h in hazards) period = Mathf.Max(period, h.period);
            for (float t = 0f; t <= period; t += 0.2f)
                for (int lane = 0; lane < s.Lanes; lane++)
                {
                    foreach (float k in Speeds)
                        if (!SurfRouteRules.Exists(hazards, s.Lanes, lane, fromX, s.Cruise * k, t, (toX - fromX) / (s.Cruise * k), true, true, 0.25f)) return false;
                    float fast = s.Cruise * 1.9f;
                    if (boosted && !SurfRouteRules.Exists(hazards, s.Lanes, lane, fromX, fast, t, (toX - fromX) / fast)) return false;
                }
            return true;
        }

        private static int[] Shuffled(System.Random rnd)
        {
            var l = new int[Lanes];
            for (int i = 0; i < l.Length; i++) l[i] = i;
            for (int i = l.Length - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                int keep = l[i];
                l[i] = l[j];
                l[j] = keep;
            }
            return l;
        }

        private static void Place(AxonSurf s, Pattern pattern, float x, int tramo, System.Random rnd)
        {
            int[] l = Shuffled(rnd);
            int a = l[0], b = l[1], c = l[2], d = l[3];
            switch (pattern)
            {
                case Pattern.Line:
                    s.AddLine(x, x + 4f, 4, a);
                    break;
                case Pattern.Blocks:
                    s.AddBlock(x + 2f, a);
                    if (tramo > 1 || rnd.Next(2) == 0) s.AddBlock(x + 2f, b);
                    s.AddLine(x, x + 4f, 3, c);
                    break;
                case Pattern.Lesions:
                    // En las cuatro: aquí no hay fibra libre, se salta.
                    for (int i = 0; i < Lanes; i++) s.AddLesion(x + (i % 2 == 0 ? 1.5f : 2f), i % 2 == 0 ? 1f : 1.1f, i);
                    s.AddArc(x, x + 3.5f, 4, 1.7f, a);
                    break;
                case Pattern.Discharge:
                {
                    // Dos fibras vecinas (tres a partir del tramo 4): siempre queda una o dos sin descarga.
                    int cover = tramo >= 4 && rnd.Next(3) == 0 ? 3 : 2;
                    int low = rnd.Next(Lanes - cover + 1);
                    s.AddDischarge(x + 2f, 2.4f + (float)rnd.NextDouble() * 0.6f, DischargeOn, (float)rnd.NextDouble() * 3f, low, low + cover - 1);
                    s.AddLine(x, x + 4f, 3, low == 0 ? Lanes - 1 : 0);
                    break;
                }
                case Pattern.Germs:
                    s.AddGerm(x + 2f, -1f, a);
                    if (tramo > 1) s.AddGerm(x + 3f, -1f, b);
                    s.AddLine(x + 3.5f, x + 6f, 3, a);
                    break;
                case Pattern.Corridor:
                    s.AddBlock(x + 2f, a);
                    s.AddBlock(x + 2f, b);
                    s.AddBlock(x + 2f, c);
                    s.AddLine(x - 1f, x + 4f, 4, d);   // los premios señalan la fibra libre
                    break;
                case Pattern.Ladder:
                {
                    bool up = rnd.Next(2) == 0;
                    for (int i = 0; i < Lanes; i++) s.AddLine(x + i * 3f, x + i * 3f + 1f, 2, up ? i : Lanes - 1 - i);
                    break;
                }
                case Pattern.Gate:
                {
                    // COMPUERTA: dos fibras y luego las otras dos. La que está prendida es la que va a quedar libre.
                    float phase = (float)rnd.NextDouble() * GatePeriod;
                    s.AddDischarge(x + 2.5f, GatePeriod, GateOn, phase, 0, 1);
                    s.AddDischarge(x + 2.5f, GatePeriod, GateOn, phase + GatePeriod * 0.5f, 2, 3);
                    s.AddLine(x + 4.5f, x + 6f, 2, 1 + rnd.Next(2));
                    break;
                }
                case Pattern.DeadFiber:
                    s.AddDeadFiber(x, a, 8f);
                    if (tramo >= 4) s.AddDeadFiber(x + 1f, b, 7f);
                    s.AddLine(x, x + 7f, 5, c);
                    break;
                case Pattern.Nodes:
                    for (int k = 0; k < 4; k++) s.AddNode(x + k * 4.5f, a);
                    s.AddLesion(x + 3f, 1f, b);
                    s.AddLesion(x + 11f, 1f, c);
                    break;
                case Pattern.LesionField:
                    s.AddLesion(x + 0.5f, 1f, a);
                    s.AddLesion(x + 3f, 1.1f, b);
                    s.AddLesion(x + 5.5f, 1f, c);
                    s.AddLesion(x + 8f, 1.1f, d);
                    s.AddArc(x - 1f, x + 2f, 4, 1.7f, a);
                    break;
                case Pattern.Stairs:
                {
                    // ESCALERA: la descarga baja (o sube) de fibra en fibra; las otras tres quedan libres.
                    int first = rnd.Next(2), step = 1;
                    if (rnd.Next(2) == 0) { first = Lanes - 1 - first; step = -1; }
                    float phase = (float)rnd.NextDouble() * 2.4f;
                    for (int i = 0; i < 3; i++) s.AddDischarge(x + 1f + i * 4f, 2.4f, 1f, phase - i * 0.6f, first + step * i);
                    s.AddLine(x, x + 8f, 5, step > 0 ? Lanes - 1 : 0);
                    break;
                }
            }
        }
    }
}
