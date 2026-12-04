using System;
using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Gameplay.Combat;
using NUnit.Framework;
using UnityEngine;

namespace HealingKnight.Tests
{
    /// <summary>Cada medicamento revienta distinto (BombPayload), pero ninguno pega de más ni de menos.</summary>
    public class BombPayloadTests
    {
        private static IEnumerable<BombStyle> Styles()
        {
            foreach (BombStyle s in Enum.GetValues(typeof(BombStyle))) yield return s;
        }

        [Test]
        public void CadaEstilo_TieneUnEstallidoDeVerdad()
        {
            foreach (BombStyle s in Styles())
            {
                BombPayload.Profile p = BombPayload.ProfileOf(s);
                Assert.Greater(p.radius, 0.5f, s + ": radio");
                Assert.Greater(p.damage, 0.5f, s + ": daño");
                Assert.GreaterOrEqual(p.extras, 0, s + ": extras");
            }
        }

        [Test]
        public void NingunEstilo_LePegaDeMasNiDeMenosAUnSoloEnemigo()
        {
            foreach (BombStyle s in Styles())
            {
                float max = BombPayload.MaxOnOneTarget(s);
                Assert.LessOrEqual(max, 1.45f, s + " pega demasiado a un jefe");
                Assert.GreaterOrEqual(max, 0.8f, s + " casi no hace nada");
            }
        }

        [Test]
        public void LosEstilos_NoSonIguales()
        {
            var seen = new HashSet<string>();
            foreach (BombStyle s in Styles())
            {
                BombPayload.Profile p = BombPayload.ProfileOf(s);
                string key = $"{p.radius:0.00}|{p.damage:0.00}|{p.knockback:0.00}|{p.extras}|{p.extraDamage:0.00}|{p.seconds:0.00}";
                Assert.IsTrue(seen.Add(key), s + " revienta igual que otro estilo");
            }
        }

        [Test]
        public void ElDibujoPuestoAMano_GanaYNoSePinta()
        {
            var med = ScriptableObject.CreateInstance<MedicationData>();
            med.color = Color.red;
            Sprite mine = Sprite.Create(new Texture2D(4, 4), new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            med.bombSprite = mine;
            med.missileSprite = mine;
            Assert.AreSame(mine, WeaponArt.Bomb(med, out Color tint));
            Assert.AreEqual(Color.white, tint, "un dibujo propio ya trae sus colores");
            Assert.AreSame(mine, WeaponArt.Missile(med, out tint));
            Assert.AreEqual(Color.white, tint);
            UnityEngine.Object.DestroyImmediate(med);
        }
    }
}
