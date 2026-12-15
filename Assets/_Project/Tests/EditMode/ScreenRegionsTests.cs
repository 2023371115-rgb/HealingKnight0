using HealingKnight.Gameplay.Level;
using NUnit.Framework;
using UnityEngine;

namespace HealingKnight.Tests
{
    /// <summary>Los textos de la pantalla no se enciman (ScreenRegions): NODO, el HUD, los globos y los letreros.</summary>
    public class ScreenRegionsTests
    {
        private static readonly Rect Screen01 = new Rect(0.005f, 0.01f, 0.99f, 0.98f);
        private readonly object nodo = new object(), panel = new object(), bubbleA = new object(), bubbleB = new object();

        [TearDown]
        public void Clean()
        {
            foreach (object o in new[] { nodo, panel, bubbleA, bubbleB }) ScreenRegions.Clear(o);
        }

        private static bool Overlaps(Rect a, Rect b) => a.xMin < b.xMax && a.xMax > b.xMin && a.yMin < b.yMax && a.yMax > b.yMin;

        [Test]
        public void SinNadaEnmedio_SeQuedaDondeQueria()
        {
            var wanted = new Rect(0.3f, 0.4f, 0.2f, 0.1f);
            Rect got = ScreenRegions.Avoid(wanted, ScreenRegions.Bubble, bubbleA, Screen01);
            Assert.AreEqual(wanted.x, got.x, 1e-5f);
            Assert.AreEqual(wanted.y, got.y, 1e-5f);
        }

        [Test]
        public void ElLetrero_SeBajaDebajoDeNodo()
        {
            var nodoRect = new Rect(0.3f, 0.75f, 0.6f, 0.17f);
            ScreenRegions.Set(nodo, nodoRect, ScreenRegions.Fixed);
            var banner = new Rect(0.4f, 0.74f, 0.2f, 0.1f);
            Rect got = ScreenRegions.Avoid(banner, ScreenRegions.Banner, bubbleA, Screen01);
            Assert.IsFalse(Overlaps(got, nodoRect), "sigue encimado con NODO");
            Assert.Less(got.yMax, nodoRect.yMin + 1e-4f, "debió bajarse (es lo más cerca)");
            Assert.AreEqual(banner.x, got.x, 1e-5f, "no tenía por qué moverse de lado");
        }

        [Test]
        public void ElGloboNuevo_NoTapaAlViejo_YElViejoNoSeMueve()
        {
            int older = ScreenRegions.NextBubbleOrder(), newer = ScreenRegions.NextBubbleOrder();
            var a = new Rect(0.4f, 0.5f, 0.25f, 0.12f);
            Rect placedA = ScreenRegions.Avoid(a, older, bubbleA, Screen01);
            ScreenRegions.Set(bubbleA, placedA, older);
            var b = new Rect(0.5f, 0.52f, 0.25f, 0.12f);
            Rect placedB = ScreenRegions.Avoid(b, newer, bubbleB, Screen01);
            ScreenRegions.Set(bubbleB, placedB, newer);
            Assert.IsFalse(Overlaps(placedA, placedB), "los dos globos se enciman");
            // El viejo vuelve a acomodarse y no le hace caso al nuevo.
            Rect againA = ScreenRegions.Avoid(a, older, bubbleA, Screen01);
            Assert.AreEqual(a.x, againA.x, 1e-5f);
            Assert.AreEqual(a.y, againA.y, 1e-5f);
        }

        [Test]
        public void SiNoCabeAbajo_SeVaArribaODeLado_PeroNuncaSaleDeLaPantalla()
        {
            var bossBar = new Rect(0.2f, 0.0f, 0.6f, 0.2f);
            ScreenRegions.Set(panel, bossBar, ScreenRegions.Fixed);
            var bubble = new Rect(0.35f, 0.05f, 0.3f, 0.12f);
            Rect got = ScreenRegions.Avoid(bubble, ScreenRegions.Bubble, bubbleA, Screen01);
            Assert.IsFalse(Overlaps(got, bossBar));
            Assert.GreaterOrEqual(got.yMin, Screen01.yMin - 1e-5f);
            Assert.LessOrEqual(got.yMax, Screen01.yMax + 1e-5f);
            Assert.GreaterOrEqual(got.xMin, Screen01.xMin - 1e-5f);
            Assert.LessOrEqual(got.xMax, Screen01.xMax + 1e-5f);
        }

        [Test]
        public void EntreElPanelYNodo_BuscaElHuecoMasCercano()
        {
            // Como en el juego: el panel de vida arriba a la izquierda y NODO arriba a la derecha de él.
            var playerPanel = new Rect(0.01f, 0.75f, 0.3f, 0.23f);
            var nodoRect = new Rect(0.3f, 0.74f, 0.6f, 0.19f);
            ScreenRegions.Set(panel, playerPanel, ScreenRegions.Fixed);
            ScreenRegions.Set(nodo, nodoRect, ScreenRegions.Fixed);
            var bubble = new Rect(0.05f, 0.7f, 0.3f, 0.22f);   // un personaje arriba a la izquierda
            Rect got = ScreenRegions.Avoid(bubble, ScreenRegions.Bubble, bubbleA, Screen01);
            Assert.IsFalse(Overlaps(got, playerPanel), "tapa el panel de vida");
            Assert.IsFalse(Overlaps(got, nodoRect), "tapa a NODO");
        }
    }
}
