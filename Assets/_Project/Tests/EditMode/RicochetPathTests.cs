using System;
using System.Collections.Generic;
using HealingKnight.Gameplay.Enemies.Rules;
using NUnit.Framework;
using Surface = HealingKnight.Gameplay.Enemies.Rules.RicochetPath.Surface;

namespace HealingKnight.Tests
{
    /// <summary>Rebotes a toda velocidad del Rinovirus del Cornete: imprevisibles, pero siempre avisados y dentro de la arena.</summary>
    public class RicochetPathTests
    {
        // La arena de la Nariz (14 u de ancho) para el centro de una pelota de 1.55 u de radio.
        private const float MinX = 1.55f, MaxX = 12.45f, MinY = 1.55f, MaxY = 6.2f;

        private static RicochetPath Path(int seed)
        {
            var random = new Random(seed);
            return new RicochetPath(MinX, MaxX, MinY, MaxY, () => (float)random.NextDouble());
        }

        /// <summary>La mueve 'seconds' a 'speed' en pasitos de cuadro y avisa cada choque.</summary>
        private static void Run(RicochetPath path, float speed, float seconds, Action<Surface> onHit, Action onStep = null)
        {
            for (float t = 0f; t < seconds; t += 1f / 60f)
            {
                float distance = speed / 60f;
                for (int guard = 0; guard < 4 && path.Advance(ref distance, out Surface hit); guard++) onHit?.Invoke(hit);
                onStep?.Invoke();
            }
        }

        [Test]
        public void NuncaSeSaleDeLaArena_YTocaTodasLasSuperficies()
        {
            var touched = new HashSet<Surface>();
            for (int seed = 0; seed < 30; seed++)
            {
                RicochetPath path = Path(seed);
                path.Launch(MaxX, 3.9f, -1);
                Run(path, 15f, 8f, h => touched.Add(h), () =>
                {
                    Assert.That(Math.Max(0f, Math.Max(MinX - path.X, path.X - MaxX)), Is.EqualTo(0f).Within(0.001f));
                    Assert.That(Math.Max(0f, Math.Max(MinY - path.Y, path.Y - MaxY)), Is.EqualTo(0f).Within(0.001f));
                });
            }
            Assert.AreEqual(4, touched.Count, "Paredes, piso y techo");
        }

        [Test]
        public void ElAngulo_NuncaRuedaPegadoAlPiso_NiSeQuedaEnElMismoLugar()
        {
            RicochetPath path = Path(4);
            path.Launch(7f, MinY, 1);
            Run(path, 15f, 60f, null, () =>
            {
                double angle = Math.Atan2(Math.Abs(path.DirY), Math.Abs(path.DirX)) * 180.0 / Math.PI;
                Assert.GreaterOrEqual(angle, path.MinAngle - 0.1);
                Assert.LessOrEqual(angle, path.MaxAngle + 0.1);
            });
        }

        [Test]
        public void SabeDondeVaACaer_DesdeQueTocaElPiso()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                RicochetPath path = Path(seed);
                path.Launch(MinX, 3.9f, 1);
                float promised = path.LandingX;
                Run(path, 15f, 6f, h =>
                {
                    if (h != Surface.Floor) return;
                    Assert.AreEqual(promised, path.X, 0.01f, "Cae justo donde se marcó");
                    promised = path.LandingX;
                });
            }
        }

        [Test]
        public void EntreCaidaYCaida_AlcanzaATiempoDeQuitarte()
        {
            // Fase 2 (16 u/s): la marca del piso se ve por lo menos 0.55 s antes de cada caída (más lo que tarda cada aplastón).
            const float speed = 16f;
            for (int seed = 0; seed < 40; seed++)
            {
                RicochetPath path = Path(seed);
                path.Launch(MaxX, 3.9f, -1);
                Run(path, speed, 8f, h =>
                {
                    if (h == Surface.Floor) Assert.GreaterOrEqual(path.DistanceToLanding / speed, 0.55f);
                });
            }
        }

        [Test]
        public void SiTeQuedasQuieto_TeCaeCerca()
        {
            int near = 0, total = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                RicochetPath path = Path(seed);
                path.Target = 5f;
                path.Launch(MaxX, 3.9f, -1);
                Run(path, 15f, 6f, h =>
                {
                    if (h != Surface.Floor) return;
                    total++;
                    if (Math.Abs(path.LandingX - 5f) < 2f) near++;
                });
            }
            Assert.Greater(near, total * 0.5f, "Más de la mitad de las caídas buscan a quien no se mueve");
        }

        [Test]
        public void NoCaeDondeNoAlcanzasAQuitarte()
        {
            int unfair = 0, total = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                RicochetPath path = Path(seed);
                path.Target = 11f;                                     // está arrinconado a la derecha...
                path.Fair = (land, distance) => land < 9f;             // ...y de ahí no se alcanza a salir
                path.Launch(MinX, 3.9f, 1);
                Run(path, 15f, 6f, h =>
                {
                    if (h != Surface.Floor) return;
                    total++;
                    if (path.LandingX >= 9f) unfair++;
                });
            }
            Assert.Less(unfair, total * 0.08f, "Solo si de verdad no hay otro camino");
        }

        [Test]
        public void NoCaeEncimaDelPliegueNasal()
        {
            int onFold = 0, total = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                RicochetPath path = Path(seed);
                path.AvoidX = 7.2f;
                path.AvoidHalf = 1.9f;
                path.Launch(MaxX, 3.9f, -1);
                Run(path, 15f, 6f, h =>
                {
                    if (h != Surface.Floor) return;
                    total++;
                    if (Math.Abs(path.X - 7.2f) < 1.85f) onFold++;
                });
            }
            Assert.Less(onFold, total * 0.05f);
        }
    }
}
