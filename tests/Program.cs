using System;
using System.Linq;
using CapaEntidades;
using CapaNegocio;

internal static class Program
{
    private static int comprobaciones;

    private static void Comprobar(bool condicion, string nombre)
    {
        if (!condicion) throw new InvalidOperationException("Prueba fallida: " + nombre);
        comprobaciones++;
        Console.WriteLine("OK " + nombre);
    }

    private static void Rechazar(Action accion, string nombre)
    {
        bool rechazo = false;
        try { accion(); }
        catch (ArgumentException) { rechazo = true; }
        Comprobar(rechazo, nombre);
    }

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Contains("--integracion") || args.Contains("--correo-real"))
        {
            Console.Error.WriteLine("Esas pruebas antiguas usaban LocalDB/SMTP directo y fueron retiradas. Esta suite no se conecta a bases ni envía correos reales.");
            return 2;
        }

        try
        {
            const string clave = "PruebaSegura-2026";
            string hash = SeguridadContrasena.CrearHash(clave);
            Comprobar(hash != clave && hash.Length <= 255, "hash PBKDF2 no contiene la contraseña original");
            Comprobar(hash != SeguridadContrasena.CrearHash(clave), "cada hash utiliza una sal aleatoria");
            Comprobar(SeguridadContrasena.Verificar(clave, hash), "contraseña correcta aceptada");
            Comprobar(!SeguridadContrasena.Verificar("Incorrecta", hash), "contraseña incorrecta rechazada");
            Comprobar(!SeguridadContrasena.Verificar(clave, "PBKDF2-SHA256$600000$no$hash"), "hash malformado rechazado");
            Rechazar(() => SeguridadContrasena.CrearHash("corta"), "contraseña demasiado corta rechazada");

            var usuarios = new N_Usuario();
            Rechazar(() => usuarios.RegistrarUsuario("", "x@y.com", clave), "nombre obligatorio");
            Rechazar(() => usuarios.RegistrarUsuario("Ana", "Ana <x@y.com>", clave), "correo inválido rechazado");

            var tareas = new N_Tarea();
            Rechazar(() => tareas.InsertarTarea(new E_Tarea
            {
                IdUsuario = 1, Nombre = "T", FechaInicio = DateTime.Today, FechaFin = DateTime.Today
            }), "intervalo de tarea inválido rechazado");
            Rechazar(() => tareas.EliminarTarea(0, 1), "usuario inválido rechazado");

            System.Reflection.MethodInfo obtenerVersion = typeof(CapaPresentacion.PrincipalForm).GetMethod(
                "ObtenerTextoVersion", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Comprobar(obtenerVersion != null &&
                String.Equals((string)obtenerVersion.Invoke(null, null), "v1.0", StringComparison.Ordinal),
                "la etiqueta visible del calendario muestra la línea estable v1.0");

            ProbarManifiestoDev(Comprobar);

            PruebasAcceso.Ejecutar(Comprobar);
            if (args.Contains("--interfaz")) PruebasInterfaz.Ejecutar(Comprobar);

            Console.WriteLine("Las pruebas de SQL remoto y SMTP real requieren un entorno aislado y no se ejecutan desde esta suite.");
            Console.WriteLine("Comprobaciones correctas: " + comprobaciones);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }

    private static void ProbarManifiestoDev(Action<bool, string> comprobar)
    {
        Type tipoCanal = typeof(CapaPresentacion.PrincipalForm).Assembly
            .GetType("CapaPresentacion.CanalActualizaciones", true);
        bool esDev = (bool)tipoCanal.GetProperty("EsDev",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null, null);
        string carpetaDatos = (string)tipoCanal.GetProperty("CarpetaDatosLocal",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null, null);
        comprobar(String.Equals(carpetaDatos,
            esDev ? "Programa-de-Concentracion-DEV" : "Programa-de-Concentracion", StringComparison.Ordinal),
            "DEV y STABLE usan carpetas de datos locales distintas");

        System.Reflection.MethodInfo leerCommit = tipoCanal.GetMethod("IntentarLeerCommitDev",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        string commit = new string('a', 40);
        object[] argumentosCommit = { "DEV+" + commit, null };
        bool identificadorValido = (bool)leerCommit.Invoke(null, argumentosCommit) &&
            String.Equals(Convert.ToString(argumentosCommit[1]), commit, StringComparison.Ordinal);
        comprobar(identificadorValido, "el canal DEV reconoce el SHA completo del build");
        object[] argumentosStable = { "1.0.10.0", null };
        comprobar(!(bool)leerCommit.Invoke(null, argumentosStable),
            "una versión estable no se identifica como build DEV");

        System.Reflection.MethodInfo parsear = tipoCanal.GetMethod("ParsearManifiestoDev",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        string shaZip = new string('b', 64);
        string manifiesto = CrearManifiestoDev(commit, shaZip);
        object publicacion = parsear.Invoke(null, new object[] { manifiesto, new string('c', 40) });
        comprobar(publicacion != null, "el manifiesto DEV válido permite obtener un build nuevo");
        comprobar(parsear.Invoke(null, new object[] { manifiesto, commit }) == null,
            "el manifiesto DEV no vuelve a ofrecer el mismo commit instalado");
        comprobar(parsear.Invoke(null, new object[] {
            manifiesto.Replace("https://elmanueld.github.io/", "https://example.org/"), new string('c', 40)
        }) == null, "el manifiesto DEV rechaza descargas fuera del host oficial");
        comprobar(parsear.Invoke(null, new object[] {
            manifiesto.Replace("\"channel\":\"DEV\"", "\"channel\":\"STABLE\""), new string('c', 40)
        }) == null, "el manifiesto DEV rechaza otro canal");
        comprobar(parsear.Invoke(null, new object[] {
            manifiesto.Replace(shaZip, "hash-invalido"), new string('c', 40)
        }) == null, "el manifiesto DEV rechaza un SHA-256 inválido");
    }

    private static string CrearManifiestoDev(string commit, string sha256)
    {
        return "{\"channel\":\"DEV\",\"product\":\"Programa de Concentración\",\"commit\":\"" + commit +
            "\",\"fileVersion\":\"1.0.5.0\",\"assetUrl\":\"https://elmanueld.github.io/Programa-de-Concentracion/dev/builds/" +
            commit + "/ProgramaConcentracion-DEV.zip\",\"sha256\":\"" + sha256 + "\"}";
    }
}
