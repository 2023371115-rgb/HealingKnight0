using System.Reflection;
using System.Text;

[assembly: AssemblyTitle("Healing Knight")]
[assembly: AssemblyCompany("Alexander M.T")]
[assembly: AssemblyProduct("Healing Knight")]
[assembly: AssemblyCopyright("© 2026 Alexander M.T. Creador de Healing Knight.")]

namespace HealingKnight.Core.Progression
{
    /// <summary>
    /// Firma del autor. La usan los créditos, cada partida guardada (campo "creador" y "sello" del archivo de guardado)
    /// y los datos de los archivos del juego (Compañía y Copyright de la DLL). El jugador no la ve en pantalla salvo en
    /// los créditos.
    /// </summary>
    public static class Firma
    {
        public const string Creador = "Alexander M.T";

        // El mismo texto, en base64 (no se lee a simple vista en los archivos).
        private const string Sello = "SGVhbGluZyBLbmlnaHQ6IGlkZWEsIGRpc2XDsW8sIHByb2dyYW1hY2nDs24sIGFydGUsIG3DunNpY2EgeSBkaXJlY2Npw7NuIGRlIEFsZXhhbmRlciBNLlQgKDIwMjYpLg==";

        public static string SelloLegible => Encoding.UTF8.GetString(System.Convert.FromBase64String(Sello));
        public static string SelloCodificado => Sello;
    }
}
