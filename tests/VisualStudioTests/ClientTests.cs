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
    public sealed class ClientTests
    {
        [TestMethod]
        public void PasswordHash_ProtectsAndValidatesCredentials()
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

        [TestMethod]
        public void BusinessLayer_RejectsInvalidOwnerIdsBeforeDatabaseAccess()
        {
            Assert.ThrowsException<ArgumentException>(() => new N_Tarea().EliminarTarea(0, 1));
            Assert.ThrowsException<ArgumentException>(() => new N_Aplicacion().BuscarAplicacion(0, ""));
            Assert.ThrowsException<ArgumentException>(() => new N_Web().BuscarWeb(0, ""));
            Assert.ThrowsException<ArgumentException>(() => new N_Configuracion().BuscarConfiguracion(0));
            Assert.ThrowsException<ArgumentException>(() => N_Usuario.ValidarCorreo("no-es-correo"));
            N_Usuario.ValidarCorreo("ana@example.com");
        }

        [TestMethod]
        public void BusinessLayer_RejectsCrossUserCatalogChangesBeforeDatabaseAccess()
        {
            var aplicaciones = new N_Aplicacion();
            Assert.ThrowsException<ArgumentException>(() => aplicaciones.ModificarAplicacion(7, new E_Aplicacion
            {
                IdAplicacion = 12,
                IdUsuario = 8,
                Nombre = "Editor",
                Identificador = "editor.exe"
            }));

            var webs = new N_Web();
            Assert.ThrowsException<ArgumentException>(() => webs.ModificarWeb(7, new E_Web
            {
                IdWeb = 15,
                IdUsuario = 8,
                Nombre = "Sitio",
                Link = "https://example.com"
            }));
        }

        [TestMethod]
        public void BusinessLayer_RejectsInvalidTaskDatesAndStatesBeforeDatabaseAccess()
        {
            var tareas = new N_Tarea();
            Assert.ThrowsException<ArgumentException>(() => tareas.InsertarTarea(new E_Tarea
            {
                IdUsuario = 7,
                Nombre = "Intervalo vacío",
                FechaInicio = new DateTime(2026, 1, 2),
                FechaFin = new DateTime(2026, 1, 2)
            }));
            Assert.ThrowsException<ArgumentException>(() => tareas.CambiarEstadoTarea(7, 12, 'Z'));
        }

        [TestMethod]
        public void AppearancePreview_WritesContrastToAntdControlsWhenWhiteBackgroundIsSelected()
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

        [TestMethod]
        public void AppearancePreview_UnrelatedColorChangeDoesNotRecolorText()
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

        [TestMethod]
        public void AppearancePreview_OnlyReevaluatesTextOnTheChangedSurface()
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

        [TestMethod]
        public void AppearancePreview_PreservesWhiteTextOnAReadableBlueBackground()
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

        [TestMethod]
        public void ExistingClientRuleSuite_Passes()
        {
            Assert.AreEqual(0, RunLegacySuite());
        }

        [TestMethod]
        public void ExistingWinFormsSmokeSuite_PassesOnSta()
        {
            RunSta(() => Assert.AreEqual(0, RunLegacySuite("--interfaz")));
        }

        private static int RunLegacySuite(params string[] arguments)
        {
            Assembly suite = Assembly.Load("Pruebas");
            Type program = suite.GetType("Program", true);
            MethodInfo main = program.GetMethod("Main", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(main, "No se encontró el punto de entrada de la suite heredada.");
            return (int)main.Invoke(null, new object[] { arguments });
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
