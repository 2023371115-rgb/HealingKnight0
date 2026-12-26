using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using HealingKnight.Gameplay.Audio;
using NUnit.Framework;
using UnityEngine;

namespace HealingKnight.Tests
{
    /// <summary>
    /// Sonidos propios de los jefes (BossSfx): revisa los scripts y las carpetas Audio/Resources/SFX/Jefe_... para que
    /// ninguno pida un archivo que no existe. Si cambias el nombre de un sonido o agregas uno, esta prueba te avisa.
    /// </summary>
    public class BossSoundTests
    {
        private static readonly Regex BankOf = new Regex("const string Bank = \"(\\w+)\"");
        // El primer argumento (después del banco) puede traer varios: sfx.Play(fuerte ? "Pega" : "Roza", ...)
        private static readonly Regex Call = new Regex("(?:sfx\\.(?:Play|Charge|Hold|Idle)|BossSfx\\.At|\\.Sound)\\((?:Bank,\\s*)?([^,;]*)");
        private static readonly Regex Name = new Regex("\"([A-Z]\\w*)\"");

        private static string Project(string folder) => Path.Combine(Application.dataPath, "_Project", folder);

        [Test]
        public void NingunJefePideUnSonidoQueNoExiste()
        {
            var missing = new List<string>();
            int asked = 0;
            foreach (string file in Directory.GetFiles(Project("Scripts/Gameplay"), "*.cs", SearchOption.AllDirectories))
            {
                string code = Regex.Replace(File.ReadAllText(file), "//.*", "");   // sin comentarios (traen ejemplos)
                Match bank = BankOf.Match(code);
                if (!bank.Success) continue;   // no es el script de un jefe
                foreach (Match call in Call.Matches(code))
                    foreach (Match name in Name.Matches(call.Groups[1].Value))
                    {
                        asked++;
                        if (!BossSfx.Has(bank.Groups[1].Value, name.Groups[1].Value))
                            missing.Add($"{Path.GetFileName(file)} pide {bank.Groups[1].Value}/{name.Groups[1].Value}");
                    }
            }
            Assert.Greater(asked, 300, "No se encontraron los sonidos en los scripts: ¿cambió la forma de llamarlos?");
            Assert.IsEmpty(missing, string.Join("\n", missing));
        }

        [Test]
        public void CadaJefeTraeSuGolpeYSuMuerte()
        {
            string[] banks = Directory.GetDirectories(Project("Audio/Resources/SFX"), "Jefe_*");
            Assert.GreaterOrEqual(banks.Length, 28);
            foreach (string folder in banks)
            {
                string bank = Path.GetFileName(folder);
                Assert.IsTrue(BossSfx.Has(bank, "Muere"), bank + " no tiene Muere (lo pide EnemyHealth)");
            }
            // Los minijefes comparten estos cuatro (MiniBossBase).
            foreach (string bank in new[] { "Jefe_Candida", "Jefe_HPyloriMadre", "Jefe_CDifficile", "Jefe_Mastocito", "Jefe_Difteria", "Jefe_VSR", "Jefe_Cisticerco" })
                foreach (string evento in new[] { "Entra", "Enfurece", "Golpea" })
                    Assert.IsTrue(BossSfx.Has(bank, evento), $"{bank} no tiene {evento} (lo pide MiniBossBase)");
        }
    }
}
