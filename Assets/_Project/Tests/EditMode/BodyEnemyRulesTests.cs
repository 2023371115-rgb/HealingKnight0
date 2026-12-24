using System;
using System.Collections.Generic;
using HealingKnight.Gameplay.Enemies.Rules;
using NUnit.Framework;

namespace HealingKnight.Tests
{
    /// <summary>
    /// Reglas puras de los enemigos de respiratorio, nervioso y circulatorio (sin Unity: también corren fuera del motor).
    /// Cada prueba revisa una mecánica pedida: calmar sin matar, membrana que crece y retrocede, fusión y fragmentación,
    /// toxina por las fibras, dermatoma de un solo lado, ritmo que se restaura, efectos de HUD que se quitan...
    /// </summary>
    public class BodyEnemyRulesTests
    {
        // ---------------------------------------------------------------- R-01 mastocito

        private static IrritationMeter Meter(float start = 50f) =>
            new IrritationMeter(start, 100f, new[] { 40f, 70f, 90f }, 90f, 10f, 1f);

        [Test]
        public void Mastocito_SeCalmaAlBajarLaIrritacion_SinUsarSuVida()
        {
            IrritationMeter m = Meter(30f);
            bool calmed = false;
            m.Calm += () => calmed = true;
            for (int i = 0; i < 60 && !m.Calmed; i++) m.Tick(0.1f, false);   // 1 s de espera + 3 s bajando
            Assert.IsTrue(m.Calmed, "Sin estímulos la irritación debe llegar a 0");
            Assert.IsTrue(calmed);
            Assert.AreEqual(0f, m.Value, 1e-4f);
        }

        [Test]
        public void Mastocito_PolenCercaNoDejaQueSeCalme()
        {
            IrritationMeter m = Meter(30f);
            for (int i = 0; i < 100; i++) m.Tick(0.1f, true);
            Assert.AreEqual(30f, m.Value, 1e-4f);
            Assert.IsFalse(m.Calmed);
        }

        [Test]
        public void Mastocito_UmbralesSueltanHistamina_YElAntihistaminicoLaBloquea()
        {
            IrritationMeter m = Meter(35f);
            var crossed = new List<int>();
            m.ThresholdCrossed += crossed.Add;
            m.Add(10f);                       // cruza 40
            CollectionAssert.AreEqual(new[] { 0 }, crossed);
            m.Block(5f);
            m.Add(50f);                       // 45 → 95: cruza 70 y 90, bloqueado
            CollectionAssert.AreEqual(new[] { 0 }, crossed, "Bloqueado no debe soltar descargas");
            Assert.AreEqual(2, m.SuppressedReleases);
            Assert.IsTrue(m.InCrisis);
            Assert.AreEqual(0.6f, m.AttackIntervalMultiplier(0.6f), 1e-4f);
        }

        [Test]
        public void Mastocito_QuitarPolenAlivia_YBloqueadoBajaMasRapido()
        {
            IrritationMeter a = Meter(60f), b = Meter(60f);
            a.Relieve(15f);
            Assert.AreEqual(45f, a.Value, 1e-4f);
            b.Block(10f);
            a.Tick(1f, false); b.Tick(1f, false);   // ambos esperan el CalmDelay
            a.Tick(1f, false); b.Tick(1f, false);
            Assert.Less(b.Value, 60f - 10f + 1e-3f);
            Assert.AreEqual(35f, a.Value, 1e-3f);
            Assert.AreEqual(40f, b.Value, 1e-3f);   // bajó 20 (el doble)
        }

        // ---------------------------------------------------------------- armaduras (fibrina, cápsula, quiste)

        [Test]
        public void Armadura_AbsorbeYSeRompe_LasBombasPeganMas()
        {
            var a = new ArmorPool(40f, 3f, 10f, 5f) { BombMultiplier = 4f, Passthrough = 0f };
            Assert.AreEqual(0f, a.Absorb(10f, false), 1e-4f);
            Assert.AreEqual(30f, a.Value, 1e-4f);
            bool broke = false;
            a.Broke += () => broke = true;
            float through = a.Absorb(10f, true);   // 40 a la armadura: la rompe y sobran 10/4
            Assert.IsTrue(broke);
            Assert.IsTrue(a.Broken);
            Assert.AreEqual(2.5f, through, 1e-4f);
            Assert.AreEqual(7f, a.Absorb(7f, false), 1e-4f, "Rota: todo pasa al cuerpo");
        }

        [Test]
        public void Armadura_SeRegeneraSiNoLaInterrumpes()
        {
            var a = new ArmorPool(40f, 2f, 10f, 4f);
            a.Absorb(20f, false);
            a.Tick(1.5f);
            Assert.AreEqual(20f, a.Value, 1e-4f, "Antes del RegenDelay no regenera");
            a.Interrupt();
            a.Tick(1.5f);
            Assert.AreEqual(20f, a.Value, 1e-4f, "Interrumpida vuelve a esperar");
            a.Tick(1f);
            Assert.Greater(a.Value, 20f);
        }

        [Test]
        public void Armadura_RotaSeReconstruyeYVuelveAProteger()
        {
            var a = new ArmorPool(40f, 2f, 10f, 4f) { RestoreFraction = 0.3f };
            a.Shatter();
            bool restored = false;
            a.Restored += () => restored = true;
            a.Tick(4f);
            Assert.IsTrue(a.Broken);
            a.Tick(1.3f);   // 13 >= 12
            Assert.IsTrue(restored);
            Assert.IsFalse(a.Broken);
        }

        // ---------------------------------------------------------------- R-03 difteria

        [Test]
        public void Difteria_MembranaCreceConFocos_YRetrocedeAlRomperlos()
        {
            var g = new MembraneGrowth { GrowPerFocusPerSecond = 0.05f, CapPerFocus = 0.25f, RecedePerSecond = 0.2f };
            for (int i = 0; i < 40; i++) g.Tick(0.25f, 3);
            Assert.AreEqual(0.75f, g.Coverage, 1e-3f, "Con 3 focos llega a su tope");
            g.Tick(1f, 1);
            Assert.Less(g.Coverage, 0.75f, "Al romper focos retrocede");
            for (int i = 0; i < 20; i++) g.Tick(0.25f, 0);
            Assert.AreEqual(0f, g.Coverage, 1e-4f, "Sin focos el espacio se recupera por completo");
        }

        // ---------------------------------------------------------------- R-05 VSR

        [Test]
        public void Vsr_SeFusionaCompartiendoVida_YSeFragmentaConDanio()
        {
            var pool = new FusionPool { SplitFraction = 0.4f, MaxGroupSize = 4 };
            int a = pool.AddUnit(30f), b = pool.AddUnit(30f), c = pool.AddUnit(30f);
            FusionPool.Group g = pool.Fuse(a, b);
            Assert.IsNotNull(g);
            Assert.AreEqual(2, g.Size);
            Assert.AreEqual(60f, g.Hp, 1e-4f);
            Assert.AreSame(pool.GroupOf(a), pool.GroupOf(b));
            pool.Fuse(b, c);
            Assert.AreEqual(3, pool.LargestGroupSize);
            Assert.AreEqual(90f, pool.GroupOf(c).Hp, 1e-4f);

            bool split = false;
            pool.Split += (old, parts) => split = parts.Count == 3;
            pool.Damage(a, 20f);
            Assert.IsFalse(split, "Poco daño: sigue fusionado");
            pool.Damage(c, 20f);   // 40 >= 0.4 × 90
            Assert.IsTrue(split, "Con suficiente daño se separa");
            Assert.AreEqual(1, pool.LargestGroupSize);
            Assert.AreEqual(50f, pool.TotalHp, 1e-3f, "La vida que quedaba se reparte");
        }

        [Test]
        public void Vsr_NoPasaDelTamanioMaximo_YMuereCuandoSeAcabaLaVida()
        {
            var pool = new FusionPool { MaxGroupSize = 2 };
            int a = pool.AddUnit(10f), b = pool.AddUnit(10f), c = pool.AddUnit(10f);
            pool.Fuse(a, b);
            Assert.IsFalse(pool.CanFuse(a, c));
            pool.Damage(c, 10f);
            pool.Damage(a, 1000f);
            Assert.IsTrue(pool.AllDead);
        }

        // ---------------------------------------------------------------- N-02 tétanos

        [Test]
        public void Tetanos_LaToxinaRecorreLaFibraYLlegaAlSnc()
        {
            var track = new ToxinTrack(3, 12f);
            ToxinTrack.Pulse p = track.Launch(1, 4f);
            Assert.AreEqual(3f, track.TimeToArrival(p), 1e-4f);
            var arrivals = new List<int>();
            track.Arrived += x => arrivals.Add(x.Fiber);
            track.Tick(1.5f);
            Assert.AreEqual(0.5f, p.Progress, 1e-4f);
            Assert.IsEmpty(arrivals);
            track.Tick(1.6f);
            CollectionAssert.AreEqual(new[] { 1 }, arrivals);
            Assert.AreEqual(0, track.Pulses.Count);
        }

        [Test]
        public void Tetanos_CambiarDeFibraEvitaElEspasmo_YLaAntitoxinaNeutraliza()
        {
            float[] heights = { 0f, 2.6f, 5.2f };
            Assert.AreEqual(1, ToxinTrack.FiberAt(2.9f, heights, 0.8f));
            Assert.AreEqual(-1, ToxinTrack.FiberAt(1.3f, heights, 0.8f), "Saltando entre fibras no estás en ninguna");
            var track = new ToxinTrack(3, 10f);
            track.Launch(0, 5f);
            track.Launch(2, 5f);
            Assert.AreEqual(2, track.NeutralizeAll());
            Assert.IsNull(track.Launch(5, 1f), "Fibra que no existe");
        }

        // ---------------------------------------------------------------- N-03 varicela-zóster

        [Test]
        public void Zoster_LaFranjaNuncaCruzaLaMitad()
        {
            var rng = new Random(7);
            DermatomeRules.Side? prev = null;
            for (int round = 0; round < 50; round++)
            {
                DermatomeRules.Side side = DermatomeRules.Choose(rng, prev, 0.5f);
                prev = side;
                foreach (float x in DermatomeRules.BandPositions(side, 10f, 40f, 7, 1f))
                    Assert.IsTrue(DermatomeRules.OnSide(x, side, 10f, 40f, 1f), $"x={x} se pasó al otro lado");
                float spread = DermatomeRules.ClampToSide(side == DermatomeRules.Side.Right ? 5f : 60f, side, 10f, 40f, 1f);
                Assert.IsTrue(DermatomeRules.OnSide(spread, side, 10f, 40f, 1f));
            }
        }

        // ---------------------------------------------------------------- C-03 coxsackie

        [Test]
        public void Coxsackie_AlternaArritmias_YAlNeutralizarloVuelveElRitmoNormal()
        {
            var r = new CardiacRhythmRules(3) { StableDuration = 2f, ArrhythmiaDuration = 3f, TelegraphTime = 1f };
            r.Begin();
            Assert.AreEqual(CardiacRhythmRules.Mode.Stable, r.Current);
            Assert.IsTrue(r.StableWindow);
            r.Tick(1.2f);
            Assert.IsTrue(r.InTelegraph, "Avisa antes de la arritmia");
            CardiacRhythmRules.Mode coming = r.Upcoming;
            r.Tick(1f);
            Assert.AreEqual(coming, r.Current);
            Assert.IsFalse(r.StableWindow);
            r.Neutralize();
            Assert.AreEqual(CardiacRhythmRules.Mode.Normal, r.Current);
            CardiacRhythmRules.Effect e = CardiacRhythmRules.EffectOf(r.Current);
            Assert.AreEqual(0f, e.ExtraBpm);
            Assert.AreEqual(0f, e.Irregular);
            Assert.AreEqual(1f, e.Strength);
            r.Tick(10f);
            Assert.AreEqual(CardiacRhythmRules.Mode.Normal, r.Current, "Neutralizado ya no cambia");
        }

        [Test]
        public void Coxsackie_LatidoDebilBajaLaFuerza()
        {
            Assert.Less(CardiacRhythmRules.EffectOf(CardiacRhythmRules.Mode.Weak).Strength, 0.5f);
            Assert.Greater(CardiacRhythmRules.EffectOf(CardiacRhythmRules.Mode.Tachycardia).ExtraBpm, 30f);
            Assert.IsTrue(CardiacRhythmRules.EffectOf(CardiacRhythmRules.Mode.Premature).EarlyBeat);
        }

        // ---------------------------------------------------------------- N-05 herpes (efectos que se restauran)

        private enum Fx { HudOculto, ControlesInvertidos }

        [Test]
        public void Herpes_LosEfectosDelHudSeQuitanSolos()
        {
            var t = new AfflictionTimers<Fx>();
            var ended = new List<Fx>();
            t.Ended += ended.Add;
            object herpes = new object();
            t.Apply(Fx.HudOculto, 3f, herpes);
            t.Apply(Fx.ControlesInvertidos, 1.5f, herpes);
            t.Tick(2f);
            Assert.IsFalse(t.Active(Fx.ControlesInvertidos));
            Assert.IsTrue(t.Active(Fx.HudOculto));
            t.Tick(1.1f);
            Assert.IsFalse(t.Active(Fx.HudOculto));
            CollectionAssert.AreEquivalent(new[] { Fx.ControlesInvertidos, Fx.HudOculto }, ended);
        }

        [Test]
        public void Herpes_AlMorirSeRestauraTodoLoQueCauso()
        {
            var t = new AfflictionTimers<Fx>();
            object herpes = new object(), otro = new object();
            t.Apply(Fx.HudOculto, 30f, herpes);
            t.Apply(Fx.ControlesInvertidos, 30f, otro);
            t.Clear(herpes);
            Assert.IsFalse(t.Active(Fx.HudOculto));
            Assert.IsTrue(t.Active(Fx.ControlesInvertidos), "Lo de otra fuente sigue");
            t.ClearAll();
            Assert.AreEqual(0, t.Count);
        }

        // ---------------------------------------------------------------- R-07 tuberculosis

        [Test]
        public void Tuberculosis_ElTratamientoSeCompletaConDosisSeparadas_YNoSePierdePorEsperar()
        {
            var c = new TreatmentCourse(3, 1f);
            Assert.IsTrue(c.TryDose());
            Assert.IsFalse(c.TryDose(), "Una ráfaga no cuenta como varias dosis");
            for (int i = 0; i < 100; i++) c.Tick(0.5f);   // 50 s sin atacar
            Assert.AreEqual(1, c.Doses, "Dejar de atacar no quita dosis ni crea resistencia");
            Assert.IsTrue(c.TryDose());
            c.Tick(1f);
            Assert.IsTrue(c.TryDose());
            Assert.IsTrue(c.Complete);
            Assert.AreEqual(0f, c.HealthFloor(0.3f));
        }

        [Test]
        public void Tuberculosis_SoloSeReactivaSiAbandonasElEncuentro()
        {
            var w = new AbandonWatch(4f);
            Assert.IsFalse(w.Tick(3f, false));
            Assert.IsFalse(w.Tick(3f, true), "Volver reinicia la cuenta");
            Assert.IsFalse(w.Tick(3.9f, false));
            Assert.IsTrue(w.Tick(0.2f, false));
            Assert.IsFalse(w.Tick(1f, false), "Avisa una sola vez");
        }

        // ---------------------------------------------------------------- N-01 cisticerco

        [Test]
        public void Cisticerco_FasesSegunMembranaYVida()
        {
            var r = new CysticercusRules { CombinedAt = 0.4f };
            Assert.AreEqual(CysticercusRules.Phase.Cyst, r.Resolve(true, 0.2f));
            Assert.AreEqual(CysticercusRules.Phase.Inflammation, r.Resolve(false, 0.9f));
            Assert.AreEqual(CysticercusRules.Phase.Combined, r.Resolve(false, 0.4f));
        }

        [Test]
        public void Cisticerco_CadaMedicamentoHaceAlgoDistinto()
        {
            var r = new CysticercusRules { AntiparasiticRaise = 10f, AntiInflammatoryRelief = 15f };
            r.OnAntiparasitic();
            r.OnAntiparasitic();
            Assert.AreEqual(20f, r.Inflammation, 1e-4f, "Matar al parásito inflama");
            r.OnAntiInflammatory();
            Assert.AreEqual(5f, r.Inflammation, 1e-4f, "El antiinflamatorio baja la inflamación");
            Assert.Less(r.WaveStrength, 0.6f, "...y debilita las ondas");
            Assert.IsTrue(r.SeizuresAllowed);
            r.OnAnticonvulsant();
            Assert.IsFalse(r.SeizuresAllowed, "El anticonvulsivo bloquea las convulsiones");
            r.Tick(r.AnticonvulsantDuration + 0.1f, CysticercusRules.Phase.Inflammation);
            Assert.IsTrue(r.SeizuresAllowed);
        }

        // ---------------------------------------------------------------- C-01 leishmania

        [Test]
        public void Leishmania_EligeUnMacrofagoSanoLejosDeKnight()
        {
            var hosts = new List<HostHopRules.Host>
            {
                new HostHopRules.Host { X = 0f, Alive = true, Infected = true },
                new HostHopRules.Host { X = 4f, Alive = true },
                new HostHopRules.Host { X = 12f, Alive = true },
                new HostHopRules.Host { X = 20f, Alive = false },
            };
            Assert.AreEqual(2, HostHopRules.ChooseHost(hosts, 0, 1f, 30f, 0f));
            hosts[1] = new HostHopRules.Host { X = 4f, Alive = true, Infected = true };
            hosts[2] = new HostHopRules.Host { X = 12f, Alive = true, Infected = true };
            Assert.AreEqual(2, HostHopRules.ChooseHost(hosts, 0, 1f, 30f, 0f), "Sin sanos, cualquiera vivo");
            Assert.AreEqual(-1, HostHopRules.ChooseHost(hosts, 0, 1f, 2f, 0f), "Ninguno a su alcance");
        }

        // ---------------------------------------------------------------- selector de ataques

        [Test]
        public void Ataques_NoRepiteYRespetaEnfriamientos()
        {
            var s = new AttackScheduler(1f, 11, 0f);
            bool canC = false;
            s.Add(0, 1f, 0f);
            s.Add(1, 1f, 0f);
            s.Add(2, 5f, 0f, () => canC);
            int last = -1;
            for (int i = 0; i < 30; i++)
            {
                int id = s.Pick();
                Assert.AreNotEqual(2, id, "Lo que no está disponible no sale");
                Assert.AreNotEqual(last, id, "No repite si hay otro");
                last = id;
                s.Tick(1f);
            }
            canC = true;
            bool sawC = false;
            for (int i = 0; i < 10; i++) { if (s.Pick() == 2) sawC = true; s.Tick(1f); }
            Assert.IsTrue(sawC);
            s.Pick(0.5f);
            Assert.AreEqual(0.5f, s.NextAttackIn, 1e-4f, "El multiplicador acorta la espera (crisis)");
        }
    }
}
