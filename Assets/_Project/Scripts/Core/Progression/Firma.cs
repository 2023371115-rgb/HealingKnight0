using System.Reflection;
using System.Text;

[assembly: AssemblyTitle("Healing Knight")]
[assembly: AssemblyCompany("Edgar Tinajero")]
[assembly: AssemblyProduct("Healing Knight")]
[assembly: AssemblyCopyright("© 2026 Edgar Tinajero. Creador de Healing Knight.")]

namespace HealingKnight.Core.Progression
{
    /// <summary>
    /// Firma del autor. La usan los créditos, cada partida guardada (campo "creador" y "sello" del archivo de guardado)
    /// y los datos de los archivos del juego (Compañía y Copyright de la DLL). El jugador no la ve en pantalla salvo en
    /// los créditos.
    /// </summary>
    public static class Firma
    {
        public const string Creador = "Edgar Tinajero";

        // El mismo texto, en base64 (no se lee a simple vista en los archivos).
        private const string Sello = "SGVhbGluZyBLbmlnaHQ6IGlkZWEsIGRpc2XDsW8sIHByb2dyYW1hY2nDs24sIGFydGUsIG3DunNpY2EgeSBkaXJlY2Npw7NuIGRlIEVkZ2FyIFRpbmFqZXJvICgyMDI2KS4=";

        public static string SelloLegible => Encoding.UTF8.GetString(System.Convert.FromBase64String(Sello));
        public static string SelloCodificado => Sello;
    }
}
