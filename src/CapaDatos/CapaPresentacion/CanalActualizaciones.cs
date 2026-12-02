using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace CapaPresentacion
{
    internal static class CanalActualizaciones
    {
        private const string PrefijoVersionDev = "DEV+";
        private static readonly Regex ShaCompleto = new Regex("\\A[0-9a-fA-F]{40}\\z", RegexOptions.Compiled);
        private static readonly Regex Sha256Completo = new Regex("\\A[0-9a-fA-F]{64}\\z", RegexOptions.Compiled);
        private const string NombreProducto = "Programa de Concentración";
        private const string UrlBasePaquetes = "/Programa-de-Concentracion/dev/builds/";

        private static string VersionInformativa
        {
            get
            {
                AssemblyInformationalVersionAttribute atributo = typeof(CanalActualizaciones).Assembly
                    .GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false)
                    .Cast<AssemblyInformationalVersionAttribute>()
                    .FirstOrDefault();
                return atributo == null ? String.Empty : atributo.InformationalVersion ?? String.Empty;
            }
        }

        internal static bool EsDev
        {
            get
            {
                string commit;
                return IntentarLeerCommitDev(VersionInformativa, out commit);
            }
        }

        internal static string CommitActual
        {
            get
            {
                string commit;
                return IntentarLeerCommitDev(VersionInformativa, out commit) ? commit : String.Empty;
            }
        }

        internal static string SufijoInstancia
        {
            get { return EsDev ? ".DEV" : String.Empty; }
        }

        internal static string CarpetaDatosLocal
        {
            get { return EsDev ? "Programa-de-Concentracion-DEV" : "Programa-de-Concentracion"; }
        }

        internal static bool IntentarLeerCommitDev(string versionInformativa, out string commit)
        {
            commit = String.Empty;
            if (String.IsNullOrWhiteSpace(versionInformativa) ||
                !versionInformativa.StartsWith(PrefijoVersionDev, StringComparison.OrdinalIgnoreCase))
                return false;

            string candidato = versionInformativa.Substring(PrefijoVersionDev.Length);
            if (!ShaCompleto.IsMatch(candidato)) return false;
            commit = candidato.ToLowerInvariant();
            return true;
        }

        internal static ManifiestoDev ParsearManifiestoDev(string json, string commitActual)
        {
            if (String.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var serializer = new JavaScriptSerializer();
                var manifiesto = serializer.Deserialize<Dictionary<string, object>>(json);
                if (manifiesto == null) return null;

                string canal = Leer(manifiesto, "channel");
                string producto = Leer(manifiesto, "product");
                string commit = Leer(manifiesto, "commit");
                string versionArchivo = Leer(manifiesto, "fileVersion");
                string urlTexto = Leer(manifiesto, "assetUrl");
                string sha256 = Leer(manifiesto, "sha256");
                Version versionParseada;
                if (!String.Equals(canal, "DEV", StringComparison.Ordinal) ||
                    !String.Equals(producto, NombreProducto, StringComparison.Ordinal) ||
                    !ShaCompleto.IsMatch(commit) || !Version.TryParse(versionArchivo, out versionParseada) ||
                    !Sha256Completo.IsMatch(sha256))
                    return null;

                Uri url;
                string rutaEsperada = UrlBasePaquetes + commit.ToLowerInvariant() + "/ProgramaConcentracion-DEV.zip";
                if (!Uri.TryCreate(urlTexto, UriKind.Absolute, out url) ||
                    !String.Equals(url.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
                    !String.Equals(url.Host, "elmanueld.github.io", StringComparison.OrdinalIgnoreCase) ||
                    url.Port != 443 || !String.IsNullOrEmpty(url.UserInfo) ||
                    !String.IsNullOrEmpty(url.Query) || !String.IsNullOrEmpty(url.Fragment) ||
                    !String.Equals(url.AbsolutePath, rutaEsperada, StringComparison.Ordinal))
                    return null;

                commit = commit.ToLowerInvariant();
                if (String.Equals(commit, commitActual, StringComparison.OrdinalIgnoreCase)) return null;

                return new ManifiestoDev(commit, versionParseada, url.AbsoluteUri, sha256.ToUpperInvariant());
            }
            catch
            {
                return null;
            }
        }

        private static string Leer(Dictionary<string, object> valores, string clave)
        {
            object valor;
            return valores.TryGetValue(clave, out valor)
                ? Convert.ToString(valor, System.Globalization.CultureInfo.InvariantCulture)
                : String.Empty;
        }
    }

    internal sealed class ManifiestoDev
    {
        internal ManifiestoDev(string commit, Version versionArchivo, string url, string sha256)
        {
            Commit = commit;
            VersionArchivo = versionArchivo;
            Url = url;
            Sha256 = sha256;
        }

        internal string Commit { get; private set; }
        internal Version VersionArchivo { get; private set; }
        internal string Url { get; private set; }
        internal string Sha256 { get; private set; }
    }
}
