using System.Collections;
using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Damage;
using HealingKnight.Core.Flow;
using HealingKnight.Core.Progression;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HealingKnight.Tests
{
    public class PracticeTests
    {
        [Test]
        public void CadaBombaDeLaCampanaTieneUnaMarcaIndependiente()
        {
            var seen = new HashSet<Practice>();
            foreach (BombStyle style in System.Enum.GetValues(typeof(BombStyle)))
            {
                if (style == BombStyle.Normal) continue;
                Practice action = PracticeHistory.Style(style);
                Assert.AreNotEqual(Practice.None, action);
                Assert.AreEqual(0, (int)action & ((int)action - 1));
                Assert.IsTrue(seen.Add(action), style.ToString());
            }
            Assert.AreEqual(8, seen.Count);
            Assert.AreEqual(0, JsonUtility.FromJson<SaveData>("{\"version\":1}").learnedPractice);
        }

        [TestCase("Digestivo/Digestivo_Estomago", PracticeGate.Lessons.Basics | PracticeGate.Lessons.Bombs)]
        [TestCase("Digestivo/Digestivo_IntestinoDelgado", PracticeGate.Lessons.Bombs)]
        [TestCase("Digestivo/Digestivo_Boca", PracticeGate.Lessons.Bombs)]
        [TestCase("Respiratorio/Respiratorio_Nariz", PracticeGate.Lessons.Bombs)]
        [TestCase("Respiratorio/Respiratorio_Traquea", PracticeGate.Lessons.Bombs)]
        [TestCase("Nervioso/Nervioso_Medula", PracticeGate.Lessons.Bombs)]
        [TestCase("Nervioso/Nervioso_Ojo", PracticeGate.Lessons.Cover | PracticeGate.Lessons.Bombs)]
        [TestCase("Circulatorio/Circulatorio_Bazo", PracticeGate.Lessons.Bombs)]
        [TestCase("Circulatorio/Circulatorio_ArteriasVenas", PracticeGate.Lessons.None)]
        public void LaEscenaDistribuidaIncluyeSuPractica(string level, PracticeGate.Lessons expected)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene(
                "Assets/_Project/Scenes/Levels/" + level + ".unity");
            try
            {
                var roots = scene.GetRootGameObjects();
                var manager = System.Array.Find(roots, r => r.GetComponent<LevelManager>() != null).GetComponent<LevelManager>();
                Assert.AreEqual(expected, manager.entranceLessons);
                if (level.EndsWith("_Medula"))
                {
                    var surfs = new List<AxonSurf>();
                    foreach (var root in roots) surfs.AddRange(root.GetComponentsInChildren<AxonSurf>(true));
                    Assert.AreEqual(1, surfs.FindAll(s => s.practiceLane).Count);
                    var first = new UnityEditor.SerializedObject(surfs.Find(s => s.practiceLane));
                    Assert.Greater(first.FindProperty("lanes").intValue, 1);
                }
                if (level.EndsWith("_ArteriasVenas"))
                {
                    var routes = new List<HealingKnight.Gameplay.Flight.FlightRoute>();
                    foreach (var root in roots)
                        routes.AddRange(root.GetComponentsInChildren<HealingKnight.Gameplay.Flight.FlightRoute>(true));
                    Assert.AreEqual(1, routes.FindAll(route => route.practiceLaunch).Count);
                }
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
        }

        [UnityTest]
        public IEnumerator EstomagoAdaptaLaCompuertaALaPartida()
        {
            yield return new EnterPlayMode();
            int previous = GameSession.Save.learnedPractice;
            var messages = new List<string>();
            void Observe(Practice action, string message) => messages.Add(message);
            GameplayEvents.PracticeHint += Observe;
            try
            {
                GameSession.Save.learnedPractice = -1;
                SceneManager.LoadScene("Digestivo_Estomago");
                yield return null;
                yield return null;
                Assert.IsNull(PracticeGate.Active);
                Assert.IsFalse(messages.Exists(s => s.Contains("Fija con")));

                GameSession.Save.learnedPractice &= ~(int)Practice.Match;
                messages.Clear();
                SceneManager.LoadScene("Digestivo_Estomago");
                yield return null;
                yield return null;
                var gate = PracticeGate.Active;
                Assert.IsNotNull(gate);
                Assert.AreEqual(1, messages.FindAll(s => s.Contains("Diana bacteriana")).Count);
                Assert.AreEqual(0, messages.FindAll(s => s.Contains("Fija con")).Count);
                Assert.IsFalse(gate.SuppliesBombs);
                var med = PlayerController.Current.Shooter.Loadout[1];
                var shot = DamageInfo.Create(1f, DamageKind.Projectile, Team.Player, Vector2.zero);
                shot.medication = med;
                Assert.AreEqual(HitOutcome.Resisted, gate.ApplyDamage(shot).outcome);
                Assert.IsFalse(PracticeHistory.Knows(Practice.Match));
                GameSession.Save.learnedPractice |= (int)Practice.Match;
                yield return null;
                yield return null;
                Assert.IsTrue(PracticeGate.Active == null);
            }
            finally
            {
                GameplayEvents.PracticeHint -= Observe;
                GameSession.Save.learnedPractice = previous;
            }
            yield return new ExitPlayMode();
        }
    }
}
