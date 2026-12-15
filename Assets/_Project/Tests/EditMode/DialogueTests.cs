using HealingKnight.Core.Progression;
using HealingKnight.Gameplay.Dialogue;
using NUnit.Framework;

namespace HealingKnight.Tests
{
    /// <summary>Diálogos y voces: lo que se puede probar sin abrir escenas.</summary>
    public class DialogueTests
    {
        private static readonly string[] Sources =
        {
            "senoidal", "electronica", "robot", "triangular", "elastica", "resonante", "cuadrada", "dentada", "ruido",
            "burbuja", "rugido", "dragon", "mineral", "derrumbe", "capas", "fm", "eco", "metal", "chasquido", "electrica", "latido",
            "estatica", "balbuceo", "distorsion"
        };

        [Test]
        public void ConversacionVista_SeGuardaUnaSolaVez()
        {
            var save = new SaveData();
            Assert.IsFalse(save.HasSeenDialogue("bezoar_presentacion"));
            Assert.IsTrue(save.MarkDialogueSeen("bezoar_presentacion"));
            Assert.IsFalse(save.MarkDialogueSeen("bezoar_presentacion"));
            Assert.IsTrue(save.HasSeenDialogue("bezoar_presentacion"));
            Assert.AreEqual(1, save.seenDialogues.Count);
        }

        [Test]
        public void CadaFuenteDeVoz_SuenaSinSaturarse()
        {
            foreach (string source in Sources)
            {
                var voice = new VoiceProfile { id = "prueba_" + source, frecuencia = 220f, duracion = 90f, fuente = source };
                for (int variant = 0; variant < VoiceSynth.BankSize; variant++)
                {
                    float[] data = VoiceSynth.Render(voice, variant);
                    Assert.Greater(data.Length, 100, source);
                    float peak = 0f;
                    foreach (float s in data)
                    {
                        Assert.IsFalse(float.IsNaN(s) || float.IsInfinity(s), source);
                        peak = System.Math.Max(peak, System.Math.Abs(s));
                    }
                    Assert.LessOrEqual(peak, 0.86f, source);
                    Assert.Greater(peak, 0.1f, source + " suena muy bajito o callado");
                }
            }
        }

        [Test]
        public void LaMismaVoz_SuenaIgualCadaVez()
        {
            var voice = new VoiceProfile { id = "cruzi", frecuencia = 75f, duracion = 120f, fuente = "dragon" };
            CollectionAssert.AreEqual(VoiceSynth.Render(voice, 2), VoiceSynth.Render(voice, 2));
        }

        [Test]
        public void SonidosDelBanco_SonDistintosEntreSi()
        {
            var voice = new VoiceProfile { id = "nodo", frecuencia = 950f, duracion = 40f, fuente = "electronica" };
            Assert.AreNotEqual(VoiceSynth.Render(voice, 0).Length, VoiceSynth.Render(voice, 3).Length);
        }

        [Test]
        public void Signos_HacenPausasDeDistintoLargo()
        {
            Assert.AreEqual(0f, SpeechBubble.PunctuationPause('a'));
            Assert.Greater(SpeechBubble.PunctuationPause('.'), SpeechBubble.PunctuationPause(','));
            Assert.AreEqual(SpeechBubble.PunctuationPause('!'), SpeechBubble.PunctuationPause('?'));
        }

        [Test]
        public void Emociones_UsanUnaDeLasSeisCarasDibujadas()
        {
            Assert.AreEqual("sonriente", DialogueDirector.PortraitEmotion("burlon"));
            Assert.AreEqual("derrotado", DialogueDirector.PortraitEmotion("triste"));
            Assert.AreEqual("sorprendido", DialogueDirector.PortraitEmotion("asustado"));
            Assert.AreEqual("neutral", DialogueDirector.PortraitEmotion(null));
            Assert.AreEqual("enojado", DialogueDirector.PortraitEmotion("enojado"));
        }

        [Test]
        public void TiempoDeLectura_TieneMinimoYMaximo()
        {
            Assert.AreEqual(1.8f, DialogueSettings.ReadingTime(0), 0.001f);
            Assert.AreEqual(7f, DialogueSettings.ReadingTime(1000), 0.001f);
            Assert.Greater(DialogueSettings.ReadingTime(60), DialogueSettings.ReadingTime(20));
        }

        [Test]
        public void EfectosDeTexto_SeLeenDelGuion()
        {
            Assert.AreEqual(TextFx.Mode.Distorsion, TextFx.Parse("distorsión"));
            Assert.AreEqual(TextFx.Mode.Onda, TextFx.Parse(" Onda "));
            Assert.AreEqual(TextFx.Mode.None, TextFx.Parse("ninguno"));
            Assert.AreEqual(TextFx.Mode.None, TextFx.Parse(null));
        }
    }
}
