using System.Collections.Generic;
using HealingKnight.Gameplay.Level;
using NUnit.Framework;

namespace HealingKnight.Tests
{
    /// <summary>
    /// Carrera de la Médula: siempre tiene que haber por dónde pasar. Reglas puras (sin Unity): las usan SurfTrack al armar
    /// los tramos y el Poliovirus antes de cada ataque.
    /// </summary>
    public class SurfRouteRulesTests
    {
        private const int Lanes = 4;
        private const float Speed = 6f;

        private static SurfHazard Block(float x, int low, int high) =>
            new SurfHazard { from = x - 0.5f, to = x + 0.5f, laneLow = low, laneHigh = high };

        private static SurfHazard Discharge(float x, float period, float on, float phase, int low, int high) =>
            new SurfHazard { from = x - 0.5f, to = x + 0.5f, laneLow = low, laneHigh = high, period = period, onTime = on, phase = phase };

        private static bool Route(List<SurfHazard> hazards, int lane, float time = 0f, bool canSwitch = true, bool canJump = true) =>
            SurfRouteRules.Exists(hazards, Lanes, lane, 0f, Speed, time, 3f, canSwitch, canJump, 0.25f);

        [Test]
        public void Bloqueo_EnUnaFibra_SeEsquivaCambiandote()
        {
            var hazards = new List<SurfHazard> { Block(9f, 1, 1) };
            for (int lane = 0; lane < Lanes; lane++) Assert.IsTrue(Route(hazards, lane), $"Desde la fibra {lane} hay salida");
            Assert.IsFalse(Route(hazards, 1, 0f, canSwitch: false), "Sin poder cambiarte, el bloqueo de tu fibra te pega");
            Assert.IsTrue(Route(hazards, 0, 0f, canSwitch: false), "En otra fibra ni te toca");
        }

        [Test]
        public void Pared_QueTapaTodasLasFibras_NoTieneSalida()
        {
            var hazards = new List<SurfHazard> { Block(9f, 0, Lanes - 1) };
            for (int lane = 0; lane < Lanes; lane++) Assert.IsFalse(Route(hazards, lane));
        }

        [Test]
        public void Lesion_EnTodas_SeSalta_YSinSaltoNo()
        {
            var lesion = Block(9f, 0, Lanes - 1);
            lesion.needsJump = true;
            var hazards = new List<SurfHazard> { lesion };
            Assert.IsTrue(Route(hazards, 2));
            Assert.IsFalse(Route(hazards, 2, 0f, canJump: false), "Con el salto paralizado no hay cómo pasar");
        }

        [Test]
        public void Bloqueo_DemasiadoCerca_NoDaTiempoDeReaccionar()
        {
            Assert.IsFalse(Route(new List<SurfHazard> { Block(1.2f, 1, 1) }, 1), "A 0.2 s nadie reacciona");
            Assert.IsTrue(Route(new List<SurfHazard> { Block(4f, 1, 1) }, 1), "A más de medio segundo sí");
        }

        [Test]
        public void Compuerta_AlternaDosYDos_YSiemprePasas()
        {
            float period = SurfTrack.GatePeriod, on = SurfTrack.GateOn;
            var gate = new List<SurfHazard> { Discharge(9f, period, on, 0f, 0, 1), Discharge(9f, period, on, period * 0.5f, 2, 3) };
            for (float t = 0f; t < period; t += 0.1f)
            {
                Assert.LessOrEqual(SurfRouteRules.LanesClosed(gate, Lanes, 9f, t), 2, "Nunca más de dos fibras a la vez");
                for (int lane = 0; lane < Lanes; lane++) Assert.IsTrue(Route(gate, lane, t), $"Fibra {lane}, momento {t:F1}");
            }
        }

        [Test]
        public void Onda_QueVieneDeFrente_CuentaDondeVaAEstar()
        {
            // Sale a 12 u y viene hacia ti a 10 u/s: se cruzan antes de lo que diría si estuviera quieta.
            var wave = new SurfHazard { from = 11f, to = 13f, laneLow = 0, laneHigh = 2, speed = -10f };
            Assert.IsFalse(wave.Solid(6f, 0f));
            Assert.IsTrue(wave.Solid(6f, 0.6f));
            var hazards = new List<SurfHazard> { wave };
            Assert.IsTrue(Route(hazards, 2), "Desde la fibra vecina a la libre sí alcanzas");
            Assert.IsFalse(Route(hazards, 0), "Desde la de abajo no: el Poliovirus no debe lanzarla así");
        }

        [Test]
        public void FibraQueSeVaAApagar_CuentaDesdeQueSeApaga()
        {
            SurfHazard dead = Block(3f, 1, 1);
            dead.activeAt = 1.2f;
            Assert.IsTrue(Route(new List<SurfHazard> { dead }, 1), "Pasas antes de que se apague");
            dead.activeAt = 0.2f;
            dead.from = 2f;
            Assert.IsFalse(Route(new List<SurfHazard> { dead }, 1, 0f, canSwitch: false));
        }

        [Test]
        public void CambioDeFibra_NoSeValeCaerEncimaDeUnaLesion()
        {
            // Tu fibra está tapada y la única libre tiene la lesión justo donde caerías: no cuenta como salida.
            SurfHazard lesion = Block(3f, 0, 0);
            lesion.from = 1f;
            lesion.to = 6f;
            lesion.needsJump = true;
            var hazards = new List<SurfHazard> { Block(4f, 1, 1), lesion, Block(4f, 2, 2) };
            Assert.IsFalse(Route(hazards, 1));
        }
    }
}
