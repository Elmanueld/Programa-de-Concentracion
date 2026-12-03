using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;
using CapaEntidades;
using CapaNegocio;
using CapaPresentacion;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ProgramaConcentracion.VisualStudioTests
{
    [TestClass]
    [DoNotParallelize]
    public sealed class PruebasCliente
    {
        [TestMethod, TestCategory("Cuentas y acceso")]
        public void Contrasena_HashProtegeYVerificaCredenciales()
        {
            const string password = "PruebaSegura-2026";
            string hash = SeguridadContrasena.CrearHash(password);

            Assert.AreNotEqual(password, hash);
            Assert.AreNotEqual(hash, SeguridadContrasena.CrearHash(password));
            Assert.IsTrue(SeguridadContrasena.Verificar(password, hash));
            Assert.IsFalse(SeguridadContrasena.Verificar("incorrecta", hash));
            Assert.IsFalse(SeguridadContrasena.Verificar(password, "hash-invalido"));
            Assert.ThrowsException<ArgumentException>(() => SeguridadContrasena.CrearHash("corta"));
        }

        [TestMethod, TestCategory("Privacidad por usuario")]
        public void Usuario_ValidaIdentificadoresAntesDeConsultarDatos()
        {
            Assert.ThrowsException<ArgumentException>(() => new N_Tarea().EliminarTarea(0, 1));
            Assert.ThrowsException<ArgumentException>(() => new N_Aplicacion().BuscarAplicacion(0, ""));
            Assert.ThrowsException<ArgumentException>(() => new N_Web().BuscarWeb(0, ""));
            Assert.ThrowsException<ArgumentException>(() => new N_Configuracion().BuscarConfiguracion(0));
        }

        [TestMethod, TestCategory("Cuentas y acceso")]
        public void Usuario_RechazaCorreoInvalidoYAceptaCorreoValido()
        {
            Assert.ThrowsException<ArgumentException>(() => N_Usuario.ValidarCorreo("no-es-correo"));
            N_Usuario.ValidarCorreo("ana@example.com");
        }

        [TestMethod, TestCategory("Cuentas y acceso")]
        public void Usuario_RegistroRechazaNombreVacioYCorreoInvalidoAntesDeGuardar()
        {
            var usuario = new N_Usuario();
            Assert.ThrowsException<ArgumentException>(() => usuario.RegistrarUsuario(" ", "ana@example.com", "Clave-segura-2026"));
            Assert.ThrowsException<ArgumentException>(() => usuario.RegistrarUsuario("Ana", "correo-invalido", "Clave-segura-2026"));
        }

        [TestMethod, TestCategory("Cuentas y acceso")]
        public void Usuario_CambioCorreoValidaIdDireccionYConfirmacionAntesDeConectar()
        {
            var usuario = new N_Usuario();
            Assert.ThrowsException<ArgumentException>(() => usuario.SolicitarCambioCorreo(0, "ana@example.com", "ana@example.com"));
            Assert.ThrowsException<ArgumentException>(() => usuario.SolicitarCambioCorreo(7, "correo-invalido", "correo-invalido"));
            Assert.ThrowsException<ArgumentException>(() => usuario.SolicitarCambioCorreo(7, "ana@example.com", "otra@example.com"));
        }

        [TestMethod, TestCategory("Cuentas y acceso")]
        public void Usuario_EliminarYVerificarCuentaExigenIdValido()
        {
            var usuario = new N_Usuario();
            Assert.ThrowsException<ArgumentException>(() => usuario.EliminarUsuario(0));
            Assert.ThrowsException<ArgumentException>(() => usuario.VerificarCorreo(-1));
            Assert.ThrowsException<ArgumentException>(() => usuario.RecuperarCuenta(0));
        }

        [TestMethod, TestCategory("Privacidad por usuario")]
        public void Aplicaciones_RechazaModificarRegistroDeOtroUsuario()
        {
            var aplicaciones = new N_Aplicacion();
            Assert.ThrowsException<ArgumentException>(() => aplicaciones.ModificarAplicacion(7, new E_Aplicacion
            {
                IdAplicacion = 12,
                IdUsuario = 8,
                Nombre = "Editor",
                Identificador = "editor.exe"
            }));

        }

        [TestMethod, TestCategory("Aplicaciones")]
        public void Aplicaciones_CrearYEditarValidanNombreIdentificadorEIdentidad()
        {
            var servicio = new N_Aplicacion();
            Assert.ThrowsException<ArgumentException>(() => servicio.InsertarAplicacion(7,
                new E_Aplicacion { Nombre = " ", Identificador = "editor.exe" }));
            Assert.ThrowsException<ArgumentException>(() => servicio.InsertarAplicacion(7,
                new E_Aplicacion { Nombre = "Editor", Identificador = " " }));
            Assert.ThrowsException<ArgumentException>(() => servicio.ModificarAplicacion(7,
                new E_Aplicacion { IdAplicacion = 0, IdUsuario = 7, Nombre = "Editor", Identificador = "editor.exe" }));
        }

        [TestMethod, TestCategory("Aplicaciones")]
        public void Aplicaciones_EliminarExigePropietarioEId()
        {
            var servicio = new N_Aplicacion();
            Assert.ThrowsException<ArgumentException>(() => servicio.EliminarAplicacion(0, 1));
            Assert.ThrowsException<ArgumentException>(() => servicio.EliminarAplicacion(7, 0));
        }

        [TestMethod, TestCategory("Privacidad por usuario")]
        public void SitiosWeb_RechazaModificarRegistroDeOtroUsuario()
        {
            var webs = new N_Web();
            Assert.ThrowsException<ArgumentException>(() => webs.ModificarWeb(7, new E_Web
            {
                IdWeb = 15,
                IdUsuario = 8,
                Nombre = "Sitio",
                Link = "https://example.com"
            }));
        }

        [TestMethod, TestCategory("Sitios web")]
        public void SitiosWeb_CrearYEditarValidanNombreEnlaceEIdentidad()
        {
            var servicio = new N_Web();
            Assert.ThrowsException<ArgumentException>(() => servicio.InsertarWeb(7,
                new E_Web { Nombre = " ", Link = "https://example.com" }));
            Assert.ThrowsException<ArgumentException>(() => servicio.InsertarWeb(7,
                new E_Web { Nombre = "Sitio", Link = " " }));
            Assert.ThrowsException<ArgumentException>(() => servicio.ModificarWeb(7,
                new E_Web { IdWeb = 0, IdUsuario = 7, Nombre = "Sitio", Link = "https://example.com" }));
        }

        [TestMethod, TestCategory("Sitios web")]
        public void SitiosWeb_EliminarExigePropietarioEId()
        {
            var servicio = new N_Web();
            Assert.ThrowsException<ArgumentException>(() => servicio.EliminarWeb(0, 1));
            Assert.ThrowsException<ArgumentException>(() => servicio.EliminarWeb(7, 0));
        }

        [TestMethod, TestCategory("Tareas")]
        public void Tarea_RechazaIntervaloVacio()
        {
            var tareas = new N_Tarea();
            Assert.ThrowsException<ArgumentException>(() => tareas.InsertarTarea(new E_Tarea
            {
                IdUsuario = 7,
                Nombre = "Intervalo vacío",
                FechaInicio = new DateTime(2026, 1, 2),
                FechaFin = new DateTime(2026, 1, 2)
            }));
        }

        [TestMethod, TestCategory("Tareas")]
        public void Tarea_CrearYEditarValidanNombrePropietarioYFechas()
        {
            var servicio = new N_Tarea();
            DateTime inicio = new DateTime(2026, 1, 1);
            Assert.ThrowsException<ArgumentException>(() => servicio.InsertarTarea(new E_Tarea
            {
                IdUsuario = 7, Nombre = " ", FechaInicio = inicio, FechaFin = inicio.AddHours(1)
            }));
            Assert.ThrowsException<ArgumentException>(() => servicio.InsertarTarea(new E_Tarea
            {
                IdUsuario = 0, Nombre = "Tarea", FechaInicio = inicio, FechaFin = inicio.AddHours(1)
            }));
            Assert.ThrowsException<ArgumentException>(() => servicio.ModificarTarea(new E_Tarea
            {
                IdTarea = 1, IdUsuario = 7, Nombre = "Tarea", FechaInicio = inicio, FechaFin = inicio
            }));
        }

        [TestMethod, TestCategory("Tareas")]
        public void Tarea_EditarEliminarYEstadoExigenIdYPropietario()
        {
            var servicio = new N_Tarea();
            Assert.ThrowsException<ArgumentException>(() => servicio.ModificarTarea(new E_Tarea { IdTarea = 0, IdUsuario = 7 }));
            Assert.ThrowsException<ArgumentException>(() => servicio.EliminarTarea(7, 0));
            Assert.ThrowsException<ArgumentException>(() => servicio.CambiarEstadoTarea(0, 1, 'A'));
        }

        [TestMethod, TestCategory("Tareas")]
        public void Tarea_RechazaEstadoNoAdmitido()
        {
            Assert.ThrowsException<ArgumentException>(() => new N_Tarea().CambiarEstadoTarea(7, 12, 'Z'));
        }

        [TestMethod, TestCategory("Relaciones de tareas")]
        public void RelacionAplicacion_ValidaPropietarioYTareaYAplicacion()
        {
            var relaciones = new N_TareaAplicacion();
            Assert.ThrowsException<ArgumentException>(() => relaciones.Buscar(0, 1));
            Assert.ThrowsException<ArgumentException>(() => relaciones.Insertar(7, 0, 1));
            Assert.ThrowsException<ArgumentException>(() => relaciones.Eliminar(7, 1, 0));
        }

        [TestMethod, TestCategory("Relaciones de tareas")]
        public void RelacionSitioWeb_ValidaPropietarioYTareaYSitio()
        {
            var relaciones = new N_TareaWeb();
            Assert.ThrowsException<ArgumentException>(() => relaciones.Buscar(0, 1));
            Assert.ThrowsException<ArgumentException>(() => relaciones.Insertar(7, 0, 1));
            Assert.ThrowsException<ArgumentException>(() => relaciones.Eliminar(7, 1, 0));
        }

        [TestMethod, TestCategory("Descansos")]
        public void Descanso_ValidaPropietarioEIdentificadores()
        {
            var descansos = new N_Descanso();
            Assert.ThrowsException<ArgumentException>(() => descansos.BuscarDescanso(0, 1));
            Assert.ThrowsException<ArgumentException>(() => descansos.BuscarDescanso(7, 0));
            Assert.ThrowsException<ArgumentException>(() => descansos.EliminarDescanso(7, 0));
        }

        [TestMethod, TestCategory("Descansos")]
        public void Descanso_RechazaIntervaloODuracionIncompletos()
        {
            var descanso = new E_Descanso { IdTarea = 1, IntervaloDescanso = 30 };
            Assert.ThrowsException<ArgumentException>(() => new N_Descanso().InsertarDescanso(7, descanso));
        }

        [TestMethod, TestCategory("Configuración")]
        public void Configuracion_RechazaPropietarioInvalidoAntesDeConsultarDatos()
        {
            Assert.ThrowsException<ArgumentException>(() => new N_Configuracion().BuscarConfiguracion(-1));
            Assert.ThrowsException<ArgumentException>(() => new N_Configuracion().ModificarConfiguracion(
                new E_Configuracion { IdUsuario = 0 }));
        }

        [TestMethod, TestCategory("Apariencia")]
        public void Apariencia_BlancoSobreFondoBlancoUsaTextoNegroEnControlesAntd()
        {
            RunSta(() =>
            {
                using (var form = new frmApariencia())
                {
                    SetRoleColor(form, "FondoSubTarjeta", Color.White);
                    SetRoleColor(form, "DiaNormal", Color.White);
                    SetRoleColor(form, "DiaActual", Color.White);
                    SetRoleColor(form, "DiaSeleccionado", Color.White);
                    SetRoleColor(form, "DiaFuera", Color.White);
                    SetRoleColor(form, "BotonAgregarTarea", Color.White);
                    ApplyPreview(form);

                    Assert.AreEqual(Color.Black.ToArgb(), Find<AntdUI.Input>(form, "nudNotiPrevia").ForeColor.Value.ToArgb());
                    Assert.AreEqual(Color.Black.ToArgb(), Find<AntdUI.Label>(form, "lblDiaMes").ForeColor.Value.ToArgb());
                    Assert.AreEqual(Color.Black.ToArgb(), Find<AntdUI.Label>(form, "lblDiaActual").ForeColor.Value.ToArgb());
                    Assert.AreEqual(Color.Black.ToArgb(), Find<AntdUI.Label>(form, "lblDiaSeleccionado").ForeColor.Value.ToArgb());
                    Assert.AreEqual(Color.Black.ToArgb(), Find<AntdUI.Label>(form, "lblDiaFueraMes").ForeColor.Value.ToArgb());

                    AntdUI.Button boton = Find<AntdUI.Button>(form, "btnAgregarTarea");
                    Assert.AreEqual(Color.Black.ToArgb(), boton.ForeColor.Value.ToArgb());
                    Assert.AreEqual(Color.Black.ToArgb(), boton.ForeHover.Value.ToArgb());
                    Assert.AreEqual(Color.Black.ToArgb(), boton.ForeActive.Value.ToArgb());
                }
            });
        }

        [TestMethod, TestCategory("Apariencia")]
        public void Apariencia_CambioDeColorNoRelacionadoConservaTexto()
        {
            RunSta(() =>
            {
                using (var form = new frmApariencia())
                {
                    AntdUI.Label etiqueta = Find<AntdUI.Label>(form, "lblDiaMes");
                    Color inicial = etiqueta.ForeColor ?? Color.Empty;
                    SetRoleColor(form, "Primario", Color.Red);
                    ApplyPreview(form);
                    Assert.AreEqual(inicial.ToArgb(), etiqueta.ForeColor.Value.ToArgb());

                    SetRoleColor(form, "DiaNormal", Color.White);
                    ApplyPreview(form);
                    Color trasCambioAsociado = etiqueta.ForeColor.Value;
                    Assert.AreEqual(Color.Black.ToArgb(), trasCambioAsociado.ToArgb());

                    SetRoleColor(form, "IconosTarjeta", Color.Magenta);
                    ApplyPreview(form);
                    Assert.AreEqual(trasCambioAsociado.ToArgb(), etiqueta.ForeColor.Value.ToArgb());
                }
            });
        }

        [TestMethod, TestCategory("Apariencia")]
        public void Apariencia_SoloReevaluaTextosDeLaSuperficieModificada()
        {
            RunSta(() =>
            {
                using (var form = new frmApariencia())
                {
                    AntdUI.Label diaNormal = Find<AntdUI.Label>(form, "lblDiaMes");
                    AntdUI.Label diaActual = Find<AntdUI.Label>(form, "lblDiaActual");
                    Color textoNoRelacionado = diaActual.ForeColor ?? Color.Empty;

                    SetRoleColor(form, "DiaNormal", Color.White);
                    ApplyPreview(form);

                    Assert.AreEqual(Color.Black.ToArgb(), diaNormal.ForeColor.Value.ToArgb());
                    Assert.AreEqual(textoNoRelacionado.ToArgb(), diaActual.ForeColor.Value.ToArgb());
                }
            });
        }

        [TestMethod, TestCategory("Apariencia")]
        public void Apariencia_ConservaTextoBlancoLegibleSobreAzul()
        {
            RunSta(() =>
            {
                using (var form = new frmApariencia())
                {
                    AntdUI.Label etiqueta = Find<AntdUI.Label>(form, "lblDiaMes");
                    SetRoleColor(form, "DiaNormal", Color.FromArgb(75, 119, 209));
                    ApplyPreview(form);
                    Assert.AreEqual(Color.White.ToArgb(), etiqueta.ForeColor.Value.ToArgb());
                }
            });
        }

        [TestMethod, TestCategory("Interfaz")]
        public void Login_ValidaNavegacionCamposYDisposicionEnHiloSta()
        {
            RunSta(() => EjecutarInterfaz("EjecutarLogin"));
        }

        [TestMethod, TestCategory("Interfaz")]
        public void Paginador_MuestraContenidoYControlesDentroDeLaVista()
        {
            RunSta(() => EjecutarInterfaz("EjecutarPaginador"));
        }

        [TestMethod, TestCategory("Actualizador STABLE")]
        public void ActualizadorStable_MuestraLaLineaDeVersionEstable()
        {
            MethodInfo obtenerVersion = typeof(PrincipalForm).GetMethod("ObtenerTextoVersion", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(obtenerVersion);
            Assert.AreEqual("v1.0", obtenerVersion.Invoke(null, null));
        }

        [TestMethod, TestCategory("Actualizador DEV")]
        public void ActualizadorDev_IdentificaBuildPorCommitCompletoYSeparaDatosLocales()
        {
            Type tipo = typeof(PrincipalForm).Assembly.GetType("CapaPresentacion.CanalActualizaciones", true);
            bool esDev = (bool)tipo.GetProperty("EsDev", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null, null);
            string carpeta = (string)tipo.GetProperty("CarpetaDatosLocal", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null, null);
            Assert.AreEqual(esDev ? "Programa-de-Concentracion-DEV" : "Programa-de-Concentracion", carpeta);

            MethodInfo leer = tipo.GetMethod("IntentarLeerCommitDev", BindingFlags.Static | BindingFlags.NonPublic);
            string commit = new string('a', 40);
            object[] argumentos = { "DEV+" + commit, null };
            Assert.IsTrue((bool)leer.Invoke(null, argumentos));
            Assert.AreEqual(commit, argumentos[1]);
            Assert.IsFalse((bool)leer.Invoke(null, new object[] { "1.0.1.0", null }));
        }

        [TestMethod, TestCategory("Actualizador DEV")]
        public void ActualizadorDev_AceptaManifiestoValidoConCommitNuevo()
        {
            Assert.IsNotNull(LeerManifiestoDev(CrearManifiestoDev(), new string('c', 40)));
        }

        [TestMethod, TestCategory("Actualizador DEV")]
        public void ActualizadorDev_RechazaCommitYaInstalado()
        {
            string commit = new string('a', 40);
            Assert.IsNull(LeerManifiestoDev(CrearManifiestoDev(), commit));
        }

        [TestMethod, TestCategory("Actualizador DEV")]
        public void ActualizadorDev_RechazaHostDeDescargaNoOficial()
        {
            string manifiesto = CrearManifiestoDev().Replace("https://elmanueld.github.io/", "https://example.org/");
            Assert.IsNull(LeerManifiestoDev(manifiesto, new string('c', 40)));
        }

        [TestMethod, TestCategory("Actualizador DEV")]
        public void ActualizadorDev_RechazaCanalStableEnManifiestoDev()
        {
            string manifiesto = CrearManifiestoDev().Replace("\"channel\":\"DEV\"", "\"channel\":\"STABLE\"");
            Assert.IsNull(LeerManifiestoDev(manifiesto, new string('c', 40)));
        }

        [TestMethod, TestCategory("Actualizador DEV")]
        public void ActualizadorDev_RechazaHashSha256Malformado()
        {
            string manifiesto = CrearManifiestoDev().Replace(new string('b', 64), "hash-invalido");
            Assert.IsNull(LeerManifiestoDev(manifiesto, new string('c', 40)));
        }

        private static void EjecutarInterfaz(string nombre)
        {
            Action<bool, string> comprobar = (correcto, mensaje) => Assert.IsTrue(correcto, mensaje);
            if (nombre == "EjecutarLogin") PruebasInterfaz.EjecutarLogin(comprobar);
            else if (nombre == "EjecutarPaginador") PruebasInterfaz.EjecutarPaginador(comprobar);
            else throw new ArgumentOutOfRangeException(nameof(nombre), nombre, "Escenario de interfaz desconocido.");
        }

        private static object LeerManifiestoDev(string manifiesto, string commitInstalado)
        {
            Type tipo = typeof(PrincipalForm).Assembly.GetType("CapaPresentacion.CanalActualizaciones", true);
            MethodInfo parsear = tipo.GetMethod("ParsearManifiestoDev", BindingFlags.Static | BindingFlags.NonPublic);
            return parsear.Invoke(null, new object[] { manifiesto, commitInstalado });
        }

        private static string CrearManifiestoDev()
        {
            string commit = new string('a', 40);
            return "{\"channel\":\"DEV\",\"product\":\"Programa de Concentración\",\"commit\":\"" + commit +
                "\",\"fileVersion\":\"1.0.5.0\",\"assetUrl\":\"https://elmanueld.github.io/Programa-de-Concentracion/dev/builds/" +
                commit + "/ProgramaConcentracion-DEV.zip\",\"sha256\":\"" + new string('b', 64) + "\"}";
        }

        private static void SetRoleColor(frmApariencia form, string role, Color color)
        {
            Type roleType = typeof(frmApariencia).GetNestedType("RolColor", BindingFlags.NonPublic | BindingFlags.Public);
            MethodInfo change = typeof(frmApariencia).GetMethod("CambiarColor", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(roleType);
            Assert.IsNotNull(change);
            object roleValue = Enum.Parse(roleType, role);
            change.Invoke(form, new[] { roleValue, (object)color });
        }

        private static void ApplyPreview(frmApariencia form)
        {
            var timer = (System.Windows.Forms.Timer)typeof(frmApariencia)
                .GetField("temporizadorVistaColor", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(form);
            timer.Stop();
            MethodInfo preview = typeof(frmApariencia).GetMethod("AplicarVistaPrevia", BindingFlags.Instance | BindingFlags.NonPublic);
            preview.Invoke(form, new object[] { false });
        }

        private static T Find<T>(Control root, string name) where T : Control
        {
            Control[] controls = root.Controls.Find(name, true);
            Assert.IsTrue(controls.Length > 0, "No se encontró el control " + name);
            T typed = controls[0] as T;
            Assert.IsNotNull(typed, "El control " + name + " tiene un tipo inesperado.");
            return typed;
        }

        private static void RunSta(Action action)
        {
            Exception failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    Application.EnableVisualStyles();
                    action();
                }
                catch (Exception ex) { failure = ex; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failure != null) ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }
}
