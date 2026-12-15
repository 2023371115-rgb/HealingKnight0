using System;
using System.Collections;
using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace HealingKnight.Tests
{
    /// <summary>Cada medicamento revienta distinto (BombPayload), pero ninguno pega de más ni de menos.</summary>
    public class BombPayloadTests
    {
        private static IEnumerable<BombStyle> Styles()
        {
            foreach (BombStyle s in Enum.GetValues(typeof(BombStyle))) yield return s;
        }

        [UnityTest]
        public IEnumerator CadenaYCorrientes_NoVuelvenADanarElMismoBlanco()
        {
            bool reloadDomain = !EditorSettings.enterPlayModeOptionsEnabled ||
                (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) == 0;
            yield return new EnterPlayMode(reloadDomain);

            var data = ScriptableObject.CreateInstance<EnemyData>();
            data.maxHealth = 100f;
            var table = ScriptableObject.CreateInstance<EffectivenessTable>();
            var antiviral = ScriptableObject.CreateInstance<MedicationData>();
            antiviral.bombStyle = BombStyle.Cadena;
            var anticoagulant = ScriptableObject.CreateInstance<MedicationData>();
            anticoagulant.bombStyle = BombStyle.Corriente;
            table.Set(data.threat, antiviral, Effectiveness.Effective);
            table.Set(data.threat, anticoagulant, Effectiveness.Effective);

            EnemyHealth first = MakeTarget(new Vector2(40f, 0f), 4f, data, table);
            EnemyHealth next = MakeTarget(new Vector2(42.4f, 0f), 0.8f, data, table);
            EnemyHealth currentTarget = MakeTarget(new Vector2(60f, 0f), 10f, data, table);
            BombPayload.Detonate(new Vector2(40f, 0.9f), 10f, 2f, antiviral, 0, false);
            BombPayload.Detonate(new Vector2(60f, 0.35f), 10f, 2f, anticoagulant, 0, false);

            float deadline = Time.time + 0.85f;
            while (Time.time < deadline) yield return null;

            try
            {
                Assert.That(first.Health01, Is.EqualTo(0.90f).Within(0.001f));
                Assert.That(next.Health01, Is.EqualTo(0.955f).Within(0.001f));
                Assert.That(currentTarget.Health01, Is.EqualTo(0.885f).Within(0.001f));
            }
            finally
            {
                foreach (EnemyHealth target in new[] { first, next, currentTarget }) UnityEngine.Object.Destroy(target.gameObject);
                foreach (ScriptableObject asset in new ScriptableObject[] { data, table, antiviral, anticoagulant }) UnityEngine.Object.Destroy(asset);
            }

            yield return new ExitPlayMode();
        }

        private static EnemyHealth MakeTarget(Vector2 position, float width, EnemyData data, EffectivenessTable table)
        {
            var go = new GameObject("Blanco de prueba");
            go.transform.position = position;
            var health = go.AddComponent<EnemyHealth>();
            health.Configure(data, table);
            go.AddComponent<Hurtbox>().SetBox(new Vector2(0f, 0.9f), new Vector2(width, 1.8f));
            return health;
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
