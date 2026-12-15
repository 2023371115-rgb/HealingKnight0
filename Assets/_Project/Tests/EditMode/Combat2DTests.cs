using HealingKnight.Core.Combat2D;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Movement;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HealingKnight.Tests
{
    /// <summary>Apuntado estilo Metal Slug, salto y choques 2D.</summary>
    public class Combat2DTests
    {
        private const float Eps = 0.001f;
        private static readonly float Diag = Mathf.Sqrt(0.5f);

        private static void AreEqual(Vector2 expected, Vector2 actual)
        {
            Assert.AreEqual(expected.x, actual.x, Eps);
            Assert.AreEqual(expected.y, actual.y, Eps);
        }

        // ---------------------------------------------------------------- apuntado

        [Test]
        public void SinTeclas_ApuntaHaciaDondeMira()
        {
            AreEqual(new Vector2(1f, 0f), AimMath.Resolve(Vector2.zero, 1, true));
            AreEqual(new Vector2(-1f, 0f), AimMath.Resolve(Vector2.zero, -1, true));
        }

        [Test]
        public void SoloArriba_ApuntaArriba()
        {
            AreEqual(Vector2.up, AimMath.Resolve(new Vector2(0f, 1f), 1, true));
        }

        [Test]
        public void ArribaMasLado_EsDiagonal()
        {
            AreEqual(new Vector2(Diag, Diag), AimMath.Resolve(new Vector2(1f, 1f), -1, true));
            AreEqual(new Vector2(-Diag, Diag), AimMath.Resolve(new Vector2(-1f, 1f), 1, false));
        }

        [Test]
        public void AbajoEnElSuelo_NoApuntaAbajo()
        {
            // En el suelo, abajo es agacharse: el disparo sale recto.
            AreEqual(new Vector2(1f, 0f), AimMath.Resolve(new Vector2(0f, -1f), 1, true));
            AreEqual(new Vector2(-1f, 0f), AimMath.Resolve(new Vector2(-1f, -1f), 1, true));
        }

        [Test]
        public void AbajoEnElAire_ApuntaAbajoODiagonal()
        {
            AreEqual(Vector2.down, AimMath.Resolve(new Vector2(0f, -1f), 1, false));
            AreEqual(new Vector2(Diag, -Diag), AimMath.Resolve(new Vector2(1f, -1f), -1, false));
        }

        [Test]
        public void StickPocoInclinado_NoCuenta()
        {
            AreEqual(new Vector2(1f, 0f), AimMath.Resolve(new Vector2(0.2f, 0.3f), 1, true));
        }

        [Test]
        public void Fijado_EnElSueloPuedeApuntarDiagonalAbajo()
        {
            AreEqual(new Vector2(Diag, -Diag), AimMath.ResolveLocked(new Vector2(1f, -1f), -1, true));
            // Solo abajo en el suelo: diagonal hacia donde mira (recto abajo pegaría en el piso).
            AreEqual(new Vector2(-Diag, -Diag), AimMath.ResolveLocked(new Vector2(0f, -1f), -1, true));
            AreEqual(Vector2.down, AimMath.ResolveLocked(new Vector2(0f, -1f), 1, false));
            AreEqual(new Vector2(Diag, Diag), AimMath.ResolveLocked(new Vector2(1f, 1f), 1, true));
        }

        [Test]
        public void ApuntadoLibre_HaciaElPunto()
        {
            AreEqual(new Vector2(0.6f, 0.8f), AimMath.Toward(new Vector2(1f, 1f), new Vector2(4f, 5f), 1));
            AreEqual(new Vector2(-1f, 0f), AimMath.Toward(Vector2.zero, Vector2.zero, -1));
        }

        // ---------------------------------------------------------------- salto

        [Test]
        public void Salto_LlegaALaAlturaPedida()
        {
            float height = 2.6f, apex = 0.38f;
            float g = JumpMath.Gravity(height, apex);
            float v = JumpMath.InitialVelocity(height, apex);
            // h = v² / 2g
            Assert.AreEqual(height, v * v / (2f * g), Eps);
            // t = v / g
            Assert.AreEqual(apex, v / g, Eps);
        }

        // ---------------------------------------------------------------- choques

        [Test]
        public void Barrido_AtraviesaElCuadroPeroDetectaElBlanco()
        {
            var target = new Rect(0.4f, -0.1f, 0.04f, 0.2f);
            Assert.IsTrue(HitMath.SweepCircleRect(Vector2.zero, Vector2.right, 0.1f, target, out float fraction));
            Assert.That(fraction, Is.EqualTo(0.3f).Within(Eps));
            Assert.IsFalse(HitMath.SweepCircleRect(new Vector2(0.31f, -0.19f), new Vector2(0.01f, 0f), 0.1f, target, out _));
            Assert.IsTrue(HitMath.SweepCircleRect(new Vector2(0f, 0.15f), Vector2.right, 0.1f, target, out fraction));
            Assert.That(fraction, Is.EqualTo(0.4f - Mathf.Sqrt(0.0075f)).Within(Eps));
        }

        [Test]
        public void Capsula_RapidaSeDetieneEnParedFina()
        {
            var projectileObject = new GameObject("Proyectil de prueba");
            var wall = new GameObject("Pared fina de prueba") { layer = PhysicsLayers.Ground };
            try
            {
                var origin = new Vector2(20f, 30f);
                wall.transform.position = origin + Vector2.right * 0.4f;
                wall.AddComponent<BoxCollider2D>().size = new Vector2(0.04f, 2f);
                Physics2D.SyncTransforms();

                var projectile = projectileObject.AddComponent<Projectile>();
                bool stopped = false;
                projectile.Launch(new ProjectileShot
                {
                    origin = origin,
                    direction = Vector2.right,
                    speed = 21.6f,
                    range = 5f,
                    radius = 0.18f,
                    groundMask = 1 << PhysicsLayers.Ground
                }, _ => stopped = true);

                projectile.Advance(1f / 30f);

                Assert.IsTrue(stopped);
                float contact = origin.x + 0.38f - 0.18f * 0.6f;
                Assert.That(projectile.Position.x, Is.EqualTo(contact).Within(Physics2D.defaultContactOffset + Eps));
            }
            finally
            {
                Object.DestroyImmediate(projectileObject);
                Object.DestroyImmediate(wall);
            }
        }

        [Test]
        public void Capsula_PrefabTieneSpriteImportado()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Projectiles/Capsule.prefab");
            Assert.IsNotNull(prefab);
            var renderer = prefab.GetComponentInChildren<SpriteRenderer>(true);
            Assert.IsNotNull(renderer);
            Assert.IsTrue(renderer.sprite != null, "El sprite serializado del prefab debe resolverse sin el respaldo de código.");
        }

        [Test]
        public void Circulo_ToquesYFallos()
        {
            Rect r = HitMath.FromCenter(new Vector2(0f, 1f), new Vector2(1f, 2f)); // x -0.5..0.5, y 0..2
            Assert.IsTrue(HitMath.CircleOverlapsRect(new Vector2(0f, 1f), 0.1f, r), "dentro");
            Assert.IsTrue(HitMath.CircleOverlapsRect(new Vector2(0.7f, 1f), 0.25f, r), "roza el lado");
            Assert.IsFalse(HitMath.CircleOverlapsRect(new Vector2(0.9f, 1f), 0.25f, r), "lejos");
            Assert.IsFalse(HitMath.CircleOverlapsRect(new Vector2(0f, 2.5f), 0.3f, r), "pasa por encima (agachado)");
        }

        [Test]
        public void Rectangulos_SeTocan()
        {
            Rect a = HitMath.FromCenter(Vector2.zero, new Vector2(2f, 2f));
            Assert.IsTrue(HitMath.RectsOverlap(a, HitMath.FromCenter(new Vector2(1.5f, 0f), new Vector2(1.2f, 1f))));
            Assert.IsFalse(HitMath.RectsOverlap(a, HitMath.FromCenter(new Vector2(3f, 0f), new Vector2(1f, 1f))));
        }

        [Test]
        public void Delante_SegunHaciaDondeMira()
        {
            Assert.IsTrue(HitMath.IsInFront(0f, 1, 2f));
            Assert.IsFalse(HitMath.IsInFront(0f, 1, -2f));
            Assert.IsTrue(HitMath.IsInFront(0f, -1, -2f));
            Assert.IsTrue(HitMath.IsInFront(0f, -1, 0.01f), "encima cuenta como delante");
        }
    }
}
