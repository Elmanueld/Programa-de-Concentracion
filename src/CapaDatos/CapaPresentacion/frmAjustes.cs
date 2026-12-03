using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Xml.Serialization;
using Microsoft.Win32;
using CapaEntidades;
using CapaNegocio;

namespace CapaPresentacion
{
    public partial class frmAjustes : FormularioSuave
    {
        private readonly E_Usuario usuario;
        private readonly N_Configuracion negocioConfiguracion = new N_Configuracion();
        private readonly N_Usuario negocioUsuario = new N_Usuario();
        private PreferenciasUsuario preferencias;
        private string fotoPendiente;
        private bool autoSesionOriginal;
        private bool ajustesCargados;

        // Constructor conservado para que el diseñador de Windows Forms pueda abrir el formulario.
        public frmAjustes() : this(null) { }

        public frmAjustes(E_Usuario usuario)
        {
            InitializeComponent();
            if (EnModoDiseno) return;
            AjustarEtiquetaNotificacionesPrevias();
            IconosGoogle.Aplicar(pbPanelTop, "settings");
            IconosGoogle.Aplicar(pbSubTargetaNotiPrevia, "notification_important");
            IconosGoogle.Aplicar(pbTargetaAnuncios, "notifications");
            IconosGoogle.Aplicar(pbTargetaCuenta, "manage_accounts");
            IconosGoogle.Aplicar(pbTargetaInicio, "home");
            IconosGoogle.Aplicar(pbTargetaApariencia, "palette");
            IconosGoogle.Aplicar(btnCerrar, "close");
            IconosGoogle.Aplicar(btnGuardar, "save");
            this.usuario = usuario;
            ArrastreFormulario.Habilitar(this, pnlTop);
            btnGuardar.Click += BtnGuardar_Click;
            btnCancelar.Click += BtnCancelar_Click;
            btnCerrar.Click += (s, e) => Close();
            btnTopMinimizar.Click += (s, e) => WindowState = FormWindowState.Minimized;
            btnSumar.Click += (s, e) => AjustarMinutos(5);
            btnRestar.Click += (s, e) => AjustarMinutos(-5);
            btnPlantilla.Click += BtnPlantilla_Click;
            btnCambiarNombre.Click += (s, e) => CambiarDatoCuenta(true);
            btnCambiarCorreo.Click += (s, e) => CambiarDatoCuenta(false);
            btnCambiarContrasena.Click += BtnCambiarContrasena_Click;
            btnEliminarCuenta.Click += BtnEliminarCuenta_Click;
            btnCambiarFoto.Click += BtnCambiarFoto_Click;
            cbMostrarAnuncios.CheckedChanged += (s, e) => ActualizarOpcionesAnuncios();
            cbMostrarComoNoti.CheckedChanged += (s, e) => ActualizarOpcionesAnuncios();
            cbIniciarApp.CheckedChanged += (s, e) => ActualizarOpcionesInicio();
            cbMinimalizado.CheckedChanged += (s, e) => ActualizarOpcionesInicio();
            btnPersonalizar.Click += BtnPersonalizar_Click;
            cbIniciarApp.Checked = true;
            rbCalendario.Checked = true;
            cbMinimalizado.Checked = true;
            nudNotiPrevia.Text = "Avisar 0 min antes";
            ActualizarOpcionesInicio();
            if (usuario != null) CargarPreferencias();
        }


        private void CargarPreferencias()
        {
            try
            {
                preferencias = PreferenciasUsuarioApp.Cargar(usuario.IdUsuario);
                E_Configuracion configuracion = negocioConfiguracion.BuscarConfiguracion(usuario.IdUsuario);
                if (configuracion == null)
                {
                    configuracion = new E_Configuracion { IdUsuario = usuario.IdUsuario, AutoSesion = false };
                    negocioConfiguracion.InsertarConfiguracion(configuracion);
                }
                autoSesionOriginal = configuracion.AutoSesion;
                cbAutoSesion.Checked = configuracion.AutoSesion;
                cbMostrarAnuncios.Checked = preferencias.NoMostrarAnuncios;
                cbMostrarComoVentana.Checked = preferencias.MostrarComoVentana;
                cbMostrarComoNoti.Checked = preferencias.MostrarComoNotificacion;
                cbMostrarAviso.Checked = preferencias.NoMostrarAvisos;
                cbMostrarDescanso.Checked = preferencias.NoMostrarDescansos;
                nudNotiPrevia.Text = "Avisar " + preferencias.MinutosAnticipacion + " min antes";
                cbIniciarApp.Checked = preferencias.IniciarConWindows;
                cbMinimalizado.Checked = preferencias.IniciarMinimizado;
                rbCalendario.Checked = preferencias.PantallaInicio == "Calendario";
                rbTarea.Checked = preferencias.PantallaInicio == "Tarea";
                rbUltimaPantalla.Checked = preferencias.PantallaInicio == "Ultima";
                sClaroOscuro.Checked = preferencias.ModoOscuro;
                fotoPendiente = preferencias.RutaFoto;
                ActualizarOpcionesAnuncios();
                ActualizarOpcionesInicio();
                ajustesCargados = true;
            }
            catch (Exception ex)
            {
                OperacionUI.ReportarError(this, ex, "No se pudieron cargar los ajustes");
            }
        }

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (usuario == null)
            {
                MessageBox.Show(this, "No se pudo identificar la cuenta actual.", "Ajustes",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                int minutos = LeerMinutos();
                if (cbAutoSesion.Checked && !negocioUsuario.TieneCredencialRecordada(usuario.IdUsuario))
                {
                    string contrasena = SolicitarTexto(
                        "Para iniciar sesión automáticamente, confirma tu contraseña una vez:", "", true);
                    if (contrasena == null) return;
                    try
                    {
                        negocioUsuario.IniciarSesion(usuario.Correo, contrasena);
                    }
                    finally { contrasena = null; }

                    if (!negocioUsuario.TieneCredencialRecordada(usuario.IdUsuario))
                        throw new InvalidOperationException("No se pudieron guardar las credenciales protegidas para el inicio automático. Comprueba los permisos de Windows e inténtalo de nuevo.");
                }

                E_Configuracion configuracion = negocioConfiguracion.BuscarConfiguracion(usuario.IdUsuario);
                if (configuracion == null)
                    negocioConfiguracion.InsertarConfiguracion(new E_Configuracion { IdUsuario = usuario.IdUsuario, AutoSesion = cbAutoSesion.Checked });
                else
                {
                    configuracion.AutoSesion = cbAutoSesion.Checked;
                    negocioConfiguracion.ModificarConfiguracion(configuracion);
                }
                preferencias.NoMostrarAnuncios = cbMostrarAnuncios.Checked;
                preferencias.MostrarComoVentana = cbMostrarComoVentana.Checked;
                preferencias.MostrarComoNotificacion = cbMostrarComoNoti.Checked;
                preferencias.NoMostrarAvisos = cbMostrarAviso.Checked;
                preferencias.NoMostrarDescansos = cbMostrarDescanso.Checked;
                preferencias.MinutosAnticipacion = minutos;
                preferencias.IniciarConWindows = cbIniciarApp.Checked;
                preferencias.IniciarMinimizado = cbIniciarApp.Checked && cbMinimalizado.Checked;
                preferencias.PantallaInicio = rbTarea.Checked ? "Tarea" : rbUltimaPantalla.Checked ? "Ultima" : "Calendario";
                preferencias.ModoOscuro = sClaroOscuro.Checked;
                preferencias.RutaFoto = fotoPendiente;
                PreferenciasUsuarioApp.Guardar(usuario.IdUsuario, preferencias);
                ConfigurarInicioWindows(preferencias.IniciarConWindows);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                OperacionUI.ReportarError(this, ex, "No se pudieron guardar los ajustes");
            }
        }

        private void ConfigurarInicioWindows(bool habilitado)
        {
            const string nombreTarea = "ProgramaDeConcentracion";
            const string nombreRegistro = "ProgramaDeConcentracion";

            if (habilitado)
            {
                RegistrarTareaInicioWindows(nombreTarea);
                QuitarEntradaRun(nombreRegistro);
                return;
            }

            QuitarTareaInicioWindows(nombreTarea);
            QuitarEntradaRun(nombreRegistro);
        }

        private static void RegistrarTareaInicioWindows(string nombre)
        {
            object servicioObjeto = null;
            object carpetaObjeto = null;
            object definicionObjeto = null;
            try
            {
                Type tipoServicio = Type.GetTypeFromProgID("Schedule.Service");
                if (tipoServicio == null)
                    throw new InvalidOperationException("Windows no tiene disponible el Programador de tareas.");

                servicioObjeto = Activator.CreateInstance(tipoServicio);
                dynamic servicio = servicioObjeto;
                servicio.Connect();
                carpetaObjeto = servicio.GetFolder("\\");
                definicionObjeto = servicio.NewTask(0);
                dynamic definicion = definicionObjeto;
                string usuario = System.Security.Principal.WindowsIdentity.GetCurrent().Name;

                dynamic principal = definicion.Principal;
                principal.UserId = usuario;
                principal.LogonType = 3; // TASK_LOGON_INTERACTIVE_TOKEN
                principal.RunLevel = 1; // TASK_RUNLEVEL_HIGHEST

                dynamic configuracion = definicion.Settings;
                configuracion.Enabled = true;
                configuracion.StartWhenAvailable = true;
                configuracion.DisallowStartIfOnBatteries = false;
                configuracion.StopIfGoingOnBatteries = false;
                configuracion.MultipleInstances = 2; // TASK_INSTANCES_IGNORE_NEW

                dynamic disparador = definicion.Triggers.Create(9); // TASK_TRIGGER_LOGON
                disparador.UserId = usuario;

                dynamic accion = definicion.Actions.Create(0); // TASK_ACTION_EXEC
                accion.Path = Application.ExecutablePath;
                accion.Arguments = "--inicio-windows";
                accion.WorkingDirectory = Path.GetDirectoryName(Application.ExecutablePath);

                dynamic carpeta = carpetaObjeto;
                carpeta.RegisterTaskDefinition(nombre, definicion, 6, usuario, null, 3, null);
            }
            catch (COMException ex)
            {
                throw new InvalidOperationException(
                    "Windows no pudo registrar el inicio elevado del programa. Comprueba que tu cuenta puede crear tareas programadas.", ex);
            }
            finally
            {
                LiberarCom(carpetaObjeto);
                LiberarCom(definicionObjeto);
                LiberarCom(servicioObjeto);
            }
        }

        private static void QuitarTareaInicioWindows(string nombre)
        {
            object servicioObjeto = null;
            object carpetaObjeto = null;
            try
            {
                Type tipoServicio = Type.GetTypeFromProgID("Schedule.Service");
                if (tipoServicio == null) return;
                servicioObjeto = Activator.CreateInstance(tipoServicio);
                dynamic servicio = servicioObjeto;
                servicio.Connect();
                carpetaObjeto = servicio.GetFolder("\\");
                dynamic carpeta = carpetaObjeto;
                try { carpeta.DeleteTask(nombre, 0); }
                catch (COMException ex) when ((uint)ex.ErrorCode == 0x80070002 || (uint)ex.ErrorCode == 0x8004130F) { }
            }
            catch (COMException ex)
            {
                throw new InvalidOperationException("Windows no pudo quitar la tarea de inicio del programa.", ex);
            }
            finally
            {
                LiberarCom(carpetaObjeto);
                LiberarCom(servicioObjeto);
            }
        }

        private static void QuitarEntradaRun(string nombre)
        {
            using (RegistryKey inicio = Registry.CurrentUser.OpenSubKey(
                "Software\\Microsoft\\Windows\\CurrentVersion\\Run", true))
            {
                if (inicio != null) inicio.DeleteValue(nombre, false);
            }
        }

        private static void LiberarCom(object objeto)
        {
            if (objeto != null && Marshal.IsComObject(objeto))
                Marshal.FinalReleaseComObject(objeto);
        }

        private void BtnPlantilla_Click(object sender, EventArgs e)
        {
            if (usuario == null) return;
            try
            {
                if (new N_Tarea().BuscarPlantilla(usuario.IdUsuario).HasValue &&
                    MessageBox.Show(this, "Ya existe una plantilla. Al guardar, se reemplazará por la nueva.",
                        "Plantilla de tareas", MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK)
                    return;
                using (var formulario = new frmTareas(usuario.IdUsuario, RelojNegocio.Hoy, true))
                    NavegacionFormularios.MostrarModal(this, formulario);
            }
            catch (Exception ex)
            {
                OperacionUI.ReportarError(this, ex, "No se pudo abrir la plantilla de tareas");
            }
        }

        private void CambiarDatoCuenta(bool nombre)
        {
            if (usuario == null) return;
            if (!nombre)
            {
                // Cambiar el correo también exige la contraseña actual
                string actual = SolicitarTexto("Contraseña actual:", "", true);
                if (actual == null || !VerificarContrasenaActual(actual, "Cambiar correo")) return;

                Tuple<string, string> correos = SolicitarCorreosNuevos();
                if (correos == null) return;
                try
                {
                    negocioUsuario.SolicitarCambioCorreo(usuario.IdUsuario, correos.Item1, correos.Item2);
                    Program.PrepararConfirmacionCambioCorreo(correos.Item1);
                    string mensaje = "Enviamos un código al nuevo correo. Tienes 5 minutos desde este momento para introducirlo en la pantalla de verificación. " +
                        "Hasta que lo confirmes, seguirá activo tu correo anterior. Si el plazo vence, la solicitud se cancela, el correo anterior permanece y podrás solicitar el cambio otra vez.";
                    if (negocioUsuario.AdvertenciaCacheLocal != null)
                        mensaje += Environment.NewLine + Environment.NewLine + "Aviso: " + OperacionUI.DescribirError(negocioUsuario.AdvertenciaCacheLocal);
                    MessageBox.Show(this, mensaje, "Confirma el nuevo correo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    DialogResult = DialogResult.Abort;
                    Close();
                }
                catch (Exception ex)
                {
                    OperacionUI.ReportarError(this, ex, "No se pudo iniciar el cambio de correo");
                }
                return;
            }
            string valor = SolicitarTexto("Nuevo nombre de usuario:", usuario.Nombre);
            if (valor == null) return;
            string nuevoNombreUsuario = valor.Trim().Normalize(System.Text.NormalizationForm.FormC);
            string errorNombreUsuario = String.IsNullOrWhiteSpace(nuevoNombreUsuario) ? "El nombre de usuario es obligatorio." :
                nuevoNombreUsuario.Length > 50 ? "El nombre de usuario no puede exceder 50 caracteres." :
                System.Text.RegularExpressions.Regex.IsMatch(nuevoNombreUsuario, @"^[\p{L}\p{N}_]+$",
                    System.Text.RegularExpressions.RegexOptions.CultureInvariant) ? null :
                "El nombre de usuario no puede contener caracteres especiales.";
            if (nombre && errorNombreUsuario != null)
            {
                MessageBox.Show(this, errorNombreUsuario,
                    "Revisa el nombre de usuario", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                var actualizado = new E_Usuario { IdUsuario = usuario.IdUsuario, Nombre = valor.Trim(), Correo = usuario.Correo };
                negocioUsuario.ModificarUsuario(actualizado);
                usuario.Nombre = actualizado.Nombre;
                MostrarAdvertenciaCacheLocal("El cambio de cuenta se guardó, pero la copia de este equipo quedó desactualizada. Conéctate a Internet antes de usar esta cuenta sin conexión.");
                MessageBox.Show(this, "Nombre de usuario actualizado.",
                    "Cuenta", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { OperacionUI.ReportarError(this, ex, "No se pudo actualizar la cuenta"); }
        }

        private Tuple<string, string> SolicitarCorreosNuevos()
        {
            using (var dialogo = new Form())
            {
                dialogo.AutoScaleDimensions = new SizeF(96F, 96F);
                dialogo.AutoScaleMode = AutoScaleMode.Dpi;
                dialogo.Text = "Cambiar correo electrónico";
                dialogo.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialogo.StartPosition = FormStartPosition.CenterParent;
                dialogo.ClientSize = new Size(470, 300);
                dialogo.MinimizeBox = false;
                dialogo.MaximizeBox = false;
                dialogo.ShowInTaskbar = false;
                dialogo.Font = SystemFonts.MessageBoxFont;

                const int margen = 18;
                const int anchoContenido = 434;
                const int margenEntre = 9;
                string textoAviso = "Escribe el correo nuevo dos veces. Confirma el código que enviaremos en 5 minutos. Si vence, seguirá activo tu correo actual y podrás volver a solicitar el cambio.";
                Size textoMedido = TextRenderer.MeasureText(textoAviso, dialogo.Font,
                    new Size(anchoContenido, 1000), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
                int altoAviso = Math.Max(44, textoMedido.Height + 8);
                int etiquetaCorreoY = margen + altoAviso + margenEntre;
                int correoY = etiquetaCorreoY + 24;
                int etiquetaConfirmacionY = correoY + 38;
                int confirmacionY = etiquetaConfirmacionY + 24;
                int botonesY = confirmacionY + 44;

                using (var aviso = new Label
                {
                    Text = textoAviso,
                    Location = new Point(margen, 14),
                    Size = new Size(anchoContenido, altoAviso),
                    AutoSize = false,
                    TextAlign = ContentAlignment.TopLeft
                })
                using (var etiquetaCorreo = new Label { Text = "Nuevo correo electrónico", Location = new Point(margen, etiquetaCorreoY), Size = new Size(anchoContenido, 22) })
                using (var correo = new TextBox { Location = new Point(margen, correoY), Size = new Size(anchoContenido, 28), MaxLength = 254 })
                using (var etiquetaConfirmacion = new Label { Text = "Repite el nuevo correo electrónico", Location = new Point(margen, etiquetaConfirmacionY), Size = new Size(anchoContenido, 22) })
                using (var confirmacion = new TextBox { Location = new Point(margen, confirmacionY), Size = new Size(anchoContenido, 28), MaxLength = 254 })
                using (var aceptar = new Button { Text = "Enviar código y cerrar sesión", DialogResult = DialogResult.OK, Location = new Point(190, botonesY), Size = new Size(262, 34) })
                using (var cancelar = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Location = new Point(margen, botonesY), Size = new Size(150, 34) })
                {
                    dialogo.ClientSize = new Size(470, botonesY + aceptar.Height + 18);
                    dialogo.Controls.AddRange(new Control[] { aviso, etiquetaCorreo, correo, etiquetaConfirmacion, confirmacion, aceptar, cancelar });
                    dialogo.AcceptButton = aceptar;
                    dialogo.CancelButton = cancelar;
                    if (dialogo.ShowDialog(this) != DialogResult.OK) return null;
                    string primero = (correo.Text ?? String.Empty).Trim();
                    string segundo = (confirmacion.Text ?? String.Empty).Trim();
                    try
                    {
                        N_Usuario.ValidarCorreo(primero);
                        N_Usuario.ValidarCorreo(segundo);
                    }
                    catch (ArgumentException ex)
                    {
                        MessageBox.Show(this, ex.Message, "Revisa el correo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return null;
                    }
                    if (!String.Equals(primero, segundo, StringComparison.OrdinalIgnoreCase))
                    {
                        MessageBox.Show(this, "Los correos no coinciden. Revisa cada carácter antes de continuar.",
                            "Los correos son distintos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return null;
                    }
                    return Tuple.Create(primero, segundo);
                }
            }
        }

        private void AjustarEtiquetaNotificacionesPrevias()
        {
            if (lblSubtargetaNotiPrevia == null) return;
            lblSubtargetaNotiPrevia.AutoEllipsis = false;
            lblSubtargetaNotiPrevia.AutoSize = false;
            lblSubtargetaNotiPrevia.TextAlign = ContentAlignment.MiddleLeft;

            // Conserva una sola línea para que el título no invada el valor
            // de minutos aunque el usuario haya elegido una fuente más ancha.
            int anchoDisponible = Math.Max(40, pnlSubTargetaNotiPrevia.ClientSize.Width -
                lblSubtargetaNotiPrevia.Left - 12);
            lblSubtargetaNotiPrevia.Width = anchoDisponible;
            using (Graphics graphics = lblSubtargetaNotiPrevia.CreateGraphics())
            {
                float tamano = lblSubtargetaNotiPrevia.Font.Size;
                while (tamano > 7f)
                {
                    bool cabe;
                    using (var fuentePrueba = new Font(lblSubtargetaNotiPrevia.Font.FontFamily,
                        tamano, lblSubtargetaNotiPrevia.Font.Style))
                        cabe = TextRenderer.MeasureText(graphics, lblSubtargetaNotiPrevia.Text,
                            fuentePrueba, Size.Empty,
                            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width <= anchoDisponible;
                    if (cabe) break;
                    tamano = Math.Max(7f, tamano - 0.25f);
                }

                if (tamano < lblSubtargetaNotiPrevia.Font.Size)
                    lblSubtargetaNotiPrevia.Font = new Font(lblSubtargetaNotiPrevia.Font.FontFamily,
                        tamano, lblSubtargetaNotiPrevia.Font.Style, lblSubtargetaNotiPrevia.Font.Unit);
            }
            lblSubtargetaNotiPrevia.Height = 32;
            lblSubtargetaNotiPrevia.Location = new Point(lblSubtargetaNotiPrevia.Left, 8);
            nudNotiPrevia.Location = new Point(nudNotiPrevia.Left, 44);
        }

        // Comprueba la contraseña actual con el inicio de sesión y avisa si falla
        private bool VerificarContrasenaActual(string actual, string titulo)
        {
            try
            {
                negocioUsuario.IniciarSesion(usuario.Correo, actual);
                MostrarAdvertenciaCacheLocal("La contraseña se comprobó correctamente, pero no se pudo actualizar la información guardada en este equipo.");
                return true;
            }
            catch (ArgumentException ex)
            {
                string mensaje = ex.Message.StartsWith("Credenciales incorrectas", StringComparison.OrdinalIgnoreCase)
                    ? "La contraseña actual no es correcta."
                    : ex.Message;
                OperacionUI.ReportarError(this, new ArgumentException(mensaje), titulo);
            }
            catch (Exception ex)
            {
                OperacionUI.ReportarError(this, ex, "No se pudo verificar la contraseña actual");
            }
            return false;
        }

        private void BtnCambiarContrasena_Click(object sender, EventArgs e)
        {
            if (usuario == null) return;
            string actual = SolicitarTexto("Contraseña actual:", "", true);
            if (actual == null) return;
            string nueva = SolicitarTexto("Nueva contraseña (mínimo 8 caracteres):", "", true);
            if (nueva == null) return;
            string confirmacion = SolicitarTexto("Confirma la nueva contraseña:", "", true);
            if (confirmacion == null) return;

            if (!VerificarContrasenaActual(actual, "Cambiar contraseña")) return;

            try
            {
                if (nueva.Length < 8) throw new ArgumentException("La contraseña debe tener al menos 8 caracteres.");
                if (nueva != confirmacion) throw new ArgumentException("Las contraseñas nuevas no coinciden.");
                negocioUsuario.CambiarContrasena(usuario.IdUsuario, SeguridadContrasena.CrearHash(nueva), nueva);
                MostrarAdvertenciaCacheLocal("La contraseña nueva se guardó en tu cuenta, pero no se actualizó la copia de este equipo. Conéctate a Internet antes de intentar entrar sin conexión.");
                MessageBox.Show(this, "Contraseña actualizada.", "Cuenta", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { OperacionUI.ReportarError(this, ex, "No se pudo cambiar la contraseña"); }
        }

        private void BtnEliminarCuenta_Click(object sender, EventArgs e)
        {
            if (usuario == null) return;
            if (MessageBox.Show(this, "¿Seguro que quieres eliminar tu cuenta? Esta acción cerrará la sesión.", "Eliminar cuenta",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            string contrasena = SolicitarTexto("Confirma tu contraseña:", "", true);
            if (contrasena == null) return;
            try
            {
                negocioUsuario.IniciarSesion(usuario.Correo, contrasena);
                negocioUsuario.EliminarUsuario(usuario.IdUsuario);
                MostrarAdvertenciaCacheLocal("La cuenta se eliminó, pero Windows no pudo borrar los datos de acceso guardados en este equipo. Si el inicio automático falla, inicia sesión manualmente.");
                DialogResult = DialogResult.Abort;
                Close();
            }
            catch (Exception ex) { OperacionUI.ReportarError(this, ex, "No se pudo eliminar la cuenta"); }
        }

        private void MostrarAdvertenciaCacheLocal(string contexto)
        {
            if (negocioUsuario.AdvertenciaCacheLocal == null) return;
            OperacionUI.ReportarError(this, negocioUsuario.AdvertenciaCacheLocal,
                "Los cambios se guardaron con una advertencia", contexto, true);
        }

        private void BtnCambiarFoto_Click(object sender, EventArgs e)
        {
            using (var dialogo = new System.Windows.Forms.OpenFileDialog { Title = "Seleccionar foto de perfil", Filter = "Imágenes|*.png;*.jpg;*.jpeg;*.bmp;*.gif" })
            {
                if (dialogo.ShowDialog(this) != DialogResult.OK) return;
                fotoPendiente = dialogo.FileName;
                MessageBox.Show(this, "La foto se aplicará al guardar los ajustes.", "Foto de perfil", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void BtnPersonalizar_Click(object sender, EventArgs e)
        {
            using (var apariencia = new frmApariencia(usuario))
            {
                DialogResult resultado = NavegacionFormularios.MostrarModal(this, apariencia);
                if (resultado == DialogResult.OK && usuario != null)
                {
                    AparienciaUsuarioApp.Aplicar(usuario.IdUsuario);
                    // Elegir una plantilla personal pone la interfaz en claro.
                    // Se guarda ahora porque la apariencia ya fue confirmada,
                    // aunque el usuario cierre Ajustes sin guardar otros cambios.
                    preferencias.ModoOscuro = false;
                    sClaroOscuro.Checked = false;
                    PreferenciasUsuarioApp.Guardar(usuario.IdUsuario, preferencias);
                    HashSet<string> rolesFondosCambiados =
                        new HashSet<string>(apariencia.RolesFondosCambiados);
                    TemaAplicacion.Aplicar(this, false, rolesFondosCambiados);
                    PreferenciasApariencia aparienciaGuardada =
                        AparienciaUsuarioApp.Cargar(usuario.IdUsuario);
                    Form propietario = Owner;
                    while (propietario != null && !propietario.IsDisposed)
                    {
                        TemaAplicacion.Aplicar(propietario, false, rolesFondosCambiados);
                        PrincipalForm principal = propietario as PrincipalForm;
                        if (principal != null)
                            principal.ActualizarColoresDias(aparienciaGuardada,
                                rolesFondosCambiados);
                        propietario = propietario.Owner;
                    }
                }
            }
        }

        private void ActualizarOpcionesAnuncios()
        {
            bool habilitado = !cbMostrarAnuncios.Checked;
            cbMostrarComoVentana.Enabled = habilitado;
            cbMostrarComoNoti.Enabled = habilitado;
            nudNotiPrevia.Enabled = habilitado && cbMostrarComoNoti.Checked;
            btnSumar.Enabled = nudNotiPrevia.Enabled;
            btnRestar.Enabled = nudNotiPrevia.Enabled;
        }

        private void ActualizarOpcionesInicio()
        {
            cbMinimalizado.Enabled = cbIniciarApp.Checked;
            bool habilitado = cbIniciarApp.Checked && cbMinimalizado.Checked;
            rbCalendario.Enabled = habilitado;
            rbTarea.Enabled = habilitado;
            rbUltimaPantalla.Enabled = habilitado;
        }

        private void BtnCancelar_Click(object sender, EventArgs e)
        {
            if (HayCambiosPendientes() && MessageBox.Show(this,
                "¿Seguro que quieres cancelar? Se perderán todos los cambios que no hayas guardado.",
                "Cancelar cambios", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            if (preferencias != null)
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private bool HayCambiosPendientes()
        {
            if (!ajustesCargados || preferencias == null) return false;

            int minutos;
            try { minutos = LeerMinutos(); }
            catch { return true; }

            string pantalla = rbTarea.Checked ? "Tarea" : rbUltimaPantalla.Checked ? "Ultima" : "Calendario";
            return cbAutoSesion.Checked != autoSesionOriginal ||
                cbMostrarAnuncios.Checked != preferencias.NoMostrarAnuncios ||
                cbMostrarComoVentana.Checked != preferencias.MostrarComoVentana ||
                cbMostrarComoNoti.Checked != preferencias.MostrarComoNotificacion ||
                cbMostrarAviso.Checked != preferencias.NoMostrarAvisos ||
                cbMostrarDescanso.Checked != preferencias.NoMostrarDescansos ||
                minutos != preferencias.MinutosAnticipacion ||
                cbIniciarApp.Checked != preferencias.IniciarConWindows ||
                cbMinimalizado.Checked != preferencias.IniciarMinimizado ||
                pantalla != preferencias.PantallaInicio ||
                sClaroOscuro.Checked != preferencias.ModoOscuro ||
                !String.Equals(fotoPendiente, preferencias.RutaFoto, StringComparison.OrdinalIgnoreCase);
        }

        private void AjustarMinutos(int cambio)
        {
            int valor = LeerMinutos();
            nudNotiPrevia.Text = "Avisar " + Math.Max(0, Math.Min(1440, valor + cambio)) + " min antes";
        }

        private int LeerMinutos()
        {
            string texto = (nudNotiPrevia.Text ?? "").Trim().ToLowerInvariant()
                .Replace("avisar", "").Replace("antes", "").Replace("min", "").Trim();
            int valor;
            if (!Int32.TryParse(texto, out valor) || valor < 0 || valor > 1440)
                throw new ArgumentException("Los minutos de anticipación deben estar entre 0 y 1440.");
            return valor;
        }

        private string SolicitarTexto(string mensaje, string valorInicial, bool ocultar = false)
        {
            using (var dialogo = new Form { AutoScaleDimensions = new SizeF(96F, 96F), AutoScaleMode = AutoScaleMode.Dpi, Font = SystemFonts.MessageBoxFont, Text = "Cuenta", FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ClientSize = new Size(380, 132) })
            using (var etiqueta = new Label { Text = mensaje, AutoSize = false, Location = new Point(12, 12), Size = new Size(350, 24) })
            using (var entrada = new TextBox { Text = valorInicial ?? "", Location = new Point(12, 42), Width = 350, UseSystemPasswordChar = ocultar })
            using (var aceptar = new Button { Text = "Aceptar", DialogResult = DialogResult.OK, Location = new Point(196, 84), Width = 80 })
            using (var cancelar = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Location = new Point(282, 84), Width = 80 })
            {
                dialogo.Controls.AddRange(new Control[] { etiqueta, entrada, aceptar, cancelar });
                dialogo.AcceptButton = aceptar;
                dialogo.CancelButton = cancelar;
                return dialogo.ShowDialog(this) == DialogResult.OK ? entrada.Text : null;
            }
        }
    }

    [Serializable]
    public sealed class PreferenciasUsuario
    {
        public bool NoMostrarAnuncios { get; set; }
        public bool MostrarComoVentana { get; set; } = true;
        public bool MostrarComoNotificacion { get; set; } = true;
        public bool PreferenciaNotificacionConfigurada { get; set; }
        public bool NoMostrarAvisos { get; set; }
        public bool NoMostrarDescansos { get; set; }
        public int MinutosAnticipacion { get; set; }
        public bool IniciarConWindows { get; set; } = true;
        public bool IniciarMinimizado { get; set; } = true;
        public string PantallaInicio { get; set; } = "Calendario";
        public DateTime UltimaFechaSeleccionada { get; set; } = DateTime.MinValue;
        public bool ModoOscuro { get; set; }
        public string RutaFoto { get; set; }
    }

    public static class PreferenciasUsuarioApp
    {
        private static string Ruta(int idUsuario)
        {
            if (idUsuario <= 0) throw new ArgumentException("El usuario no es válido.");
            string carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), CanalActualizaciones.CarpetaDatosLocal, "Usuarios", idUsuario.ToString());
            Directory.CreateDirectory(carpeta);
            return Path.Combine(carpeta, "ajustes.xml");
        }

        public static PreferenciasUsuario Cargar(int idUsuario)
        {
            string ruta = Ruta(idUsuario);
            if (!File.Exists(ruta))
            {
                var nuevas = new PreferenciasUsuario { PreferenciaNotificacionConfigurada = true };
                return nuevas;
            }

            PreferenciasUsuario preferencias;
            using (var archivo = File.OpenRead(ruta))
                preferencias = (PreferenciasUsuario)new XmlSerializer(typeof(PreferenciasUsuario)).Deserialize(archivo);

            // Los ajustes anteriores no distinguían el valor predeterminado de una elección explícita.
            // Se activan una vez; desde aquí la casilla conserva la decisión del usuario.
            if (!preferencias.PreferenciaNotificacionConfigurada)
            {
                preferencias.MostrarComoNotificacion = true;
                preferencias.PreferenciaNotificacionConfigurada = true;
                Guardar(idUsuario, preferencias);
            }
            return preferencias;
        }

        public static void Guardar(int idUsuario, PreferenciasUsuario preferencias)
        {
            if (preferencias == null) throw new ArgumentNullException("preferencias");
            preferencias.PreferenciaNotificacionConfigurada = true;
            string ruta = Ruta(idUsuario);
            string temporal = ruta + ".tmp";
            using (var archivo = File.Create(temporal))
                new XmlSerializer(typeof(PreferenciasUsuario)).Serialize(archivo, preferencias);
            if (File.Exists(ruta)) File.Delete(ruta);
            File.Move(temporal, ruta);
        }
    }

}
