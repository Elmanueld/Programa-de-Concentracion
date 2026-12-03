using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace CapaPresentacion
{
    /// <summary>
    /// Aplica el modo oscuro a partir de los valores que los controles recibieron
    /// del diseñador y restaura esos valores al volver al modo claro.
    /// </summary>
    internal static class TemaAplicacion
    {
        private sealed class ValorColor
        {
            public PropertyInfo Propiedad;
            public object ValorOriginal;
        }

        private sealed class EstadoControl
        {
            public readonly List<ValorColor> Colores = new List<ValorColor>();
        }

        private sealed class EstadoFormulario
        {
            public readonly Dictionary<Control, EstadoControl> Controles =
                new Dictionary<Control, EstadoControl>();
            public bool ModoOscuro;
            public bool PermitirPersonalizacion;
            public HashSet<string> RolesFondosActualizados = new HashSet<string>();
        }

        private static readonly ConditionalWeakTable<Form, EstadoFormulario> Estados =
            new ConditionalWeakTable<Form, EstadoFormulario>();

        // Los colores originales se guardan por control y se capturan una sola
        // vez, antes de que la paleta personalizada toque sus propiedades.
        private static readonly ConditionalWeakTable<Control, EstadoControl> Originales =
            new ConditionalWeakTable<Control, EstadoControl>();

        public static bool ModoOscuroActual { get; private set; }

        public static void EstablecerModoOscuro(bool modoOscuro)
        {
            ModoOscuroActual = modoOscuro;
        }

        /// <summary>
        /// Guarda los colores del diseñador antes de que el control reciba la
        /// paleta personalizada. Debe llamarse al construir controles que
        /// pintan sus propios colores (por ejemplo, una tarjeta de día).
        /// </summary>
        public static void Preparar(Control control)
        {
            if (control == null || control.IsDisposed) return;
            if (control is Form) IconosGoogle.PrepararIconosBarraSuperior(control);
            MenuContextualEspanol.Preparar(control);
            Originales.GetValue(control, CapturarControl);
            foreach (Control hijo in control.Controls) Preparar(hijo);
        }

        /// <summary>Devuelve un control a los colores exactos del diseñador.</summary>
        public static void Restablecer(Control control)
        {
            if (control == null || control.IsDisposed) return;
            EstadoControl original;
            if (Originales.TryGetValue(control, out original))
            {
                foreach (ValorColor valor in original.Colores)
                {
                    try { valor.Propiedad.SetValue(control, valor.ValorOriginal, null); }
                    catch { }
                }
            }
            foreach (Control hijo in control.Controls) Restablecer(hijo);
        }

        /// <summary>Ajusta una superficie neutra para que no deslumbre en modo oscuro.</summary>
        public static Color SuperficieParaModo(Color color)
        {
            if (!ModoOscuroActual) return color;
            return TransformarColor(null, color, "Back");
        }

        /// <summary>Atenúa un acento de la plantilla cuando se usa el modo oscuro.</summary>
        public static Color AcentoParaModo(Color color)
        {
            if (!ModoOscuroActual) return color;
            if (Luminancia(color) < 0.10) return color;
            return Mezclar(Color.FromArgb(24, 33, 51), color, 0.45);
        }

        public static Color BordeParaModo(Color color)
        {
            return ModoOscuroActual ? Color.FromArgb(61, 75, 96) : color;
        }

        private static Color Mezclar(Color baseColor, Color color, double pesoColor)
        {
            double pesoBase = 1 - pesoColor;
            return Color.FromArgb(
                Math.Min(255, (int)Math.Round(baseColor.R * pesoBase + color.R * pesoColor)),
                Math.Min(255, (int)Math.Round(baseColor.G * pesoBase + color.G * pesoColor)),
                Math.Min(255, (int)Math.Round(baseColor.B * pesoBase + color.B * pesoColor)));
        }

        public static void Aplicar(Form formulario, bool modoOscuro)
        {
            if (formulario == null || formulario.IsDisposed) return;

            EstadoFormulario estadoExistente;
            bool modoOscuroFormulario = modoOscuro && !(formulario is frmApariencia);
            bool primeraAplicacion = !Estados.TryGetValue(formulario, out estadoExistente);
            bool cambioDeModo = !primeraAplicacion &&
                estadoExistente.ModoOscuro != modoOscuroFormulario;
            // frmApariencia gestiona su propia vista previa y solo debe volver
            // a evaluar texto cuando se notifica un fondo editado.
            bool recalcularTodosLosRoles = (primeraAplicacion || cambioDeModo) &&
                !(formulario is frmApariencia);
            ISet<string> rolesActualizados = recalcularTodosLosRoles
                ? (ISet<string>)ObtenerTodosLosRolesDeFondo()
                : new HashSet<string>();
            Aplicar(formulario, modoOscuro, rolesActualizados);
        }

        internal static void Aplicar(Form formulario, bool modoOscuro,
            ISet<string> rolesFondosActualizados)
        {
            if (formulario == null || formulario.IsDisposed) return;

            IconosGoogle.PrepararIconosBarraSuperior(formulario);

            bool esEditorApariencia = formulario is frmApariencia;
            bool modoOscuroFormulario = modoOscuro && !esEditorApariencia;

            var rolesAplicados = rolesFondosActualizados == null
                ? new HashSet<string>()
                : new HashSet<string>(rolesFondosActualizados);
            EstadoFormulario estadoPrevio;
            if (Estados.TryGetValue(formulario, out estadoPrevio) &&
                estadoPrevio.ModoOscuro != modoOscuroFormulario)
                rolesAplicados.UnionWith(ObtenerTodosLosRolesDeFondo());

            // El modo oscuro vuelve a la plantilla original; la paleta del
            // usuario solo participa en modo claro.
            PaletaAplicacion.AplicarPlantillaActiva(modoOscuroFormulario);

            EstadoFormulario estado = Estados.GetValue(formulario,
                _ => new EstadoFormulario());
            estado.ModoOscuro = modoOscuroFormulario;
            estado.RolesFondosActualizados = rolesAplicados;
            estado.PermitirPersonalizacion = !(formulario is frmAviso) &&
                !(formulario is frmDescanso);
            ModoOscuroActual = modoOscuro;
            ControlesPresentacion.IniciarActualizacionVisual(formulario);
            formulario.SuspendLayout();
            try
            {
                CapturarArbol(formulario, estado);
                foreach (KeyValuePair<Control, EstadoControl> par in estado.Controles)
                    Aplicar(par.Key, par.Value, modoOscuroFormulario, false,
                        estado.PermitirPersonalizacion, estado.RolesFondosActualizados);
                foreach (KeyValuePair<Control, EstadoControl> par in estado.Controles)
                    Aplicar(par.Key, par.Value, modoOscuroFormulario, true,
                        estado.PermitirPersonalizacion, estado.RolesFondosActualizados);
                AsegurarFondosTransparentesPaneles(formulario);
                if (estado.PermitirPersonalizacion || !PaletaAplicacion.TieneColoresPersonalizados)
                    IconosGoogle.AplicarPaleta(formulario);
                if (estado.PermitirPersonalizacion)
                    Tipografia.Aplicar(formulario);
                ActualizarControlesPropios(formulario, estado.RolesFondosActualizados);
                frmApariencia apariencia = formulario as frmApariencia;
                if (apariencia != null) apariencia.ActualizarListasTransparentes();
                frmTareas tareas = formulario as frmTareas;
                if (tareas != null && estado.RolesFondosActualizados.Count > 0)
                    tareas.AplicarTemaCategoria(estado.RolesFondosActualizados);
            }
            finally
            {
                // Los roles solo describen esta aplicación. Se vacían antes
                // de reanudar el layout para que no alcancen cambios futuros.
                estado.RolesFondosActualizados.Clear();
                formulario.ResumeLayout(false);
                formulario.PerformLayout();
                ControlesPresentacion.FinalizarActualizacionVisual(formulario);
            }
        }

        private static void AsegurarFondosTransparentesPaneles(Control control)
        {
            if (control == null || control.IsDisposed) return;
            if (control is AntdUI.Panel) control.BackColor = Color.Transparent;
            foreach (Control hijo in control.Controls)
                AsegurarFondosTransparentesPaneles(hijo);
        }

        private static void ActualizarControlesPropios(Control control, ISet<string> rolesFondosActualizados)
        {
            if (control == null || control.IsDisposed) return;
            if (control.Name == "nudNotiPrevia" && DependeDeFondoActualizado(control, rolesFondosActualizados))
                control.ForeColor = PaletaAplicacion.ColorTextoContraste(control);
            ucDia dia = control as ucDia;
            if (dia != null)
            {
                dia.ActualizarTema(rolesFondosActualizados);
                return;
            }
            ucTareas tarjetaTarea = control as ucTareas;
            if (tarjetaTarea != null &&
                (rolesFondosActualizados.Contains(frmApariencia.RolColor.SuperficieTarea.ToString()) ||
                 rolesFondosActualizados.Contains(frmApariencia.RolColor.TarjetaOscura.ToString())))
                tarjetaTarea.ActualizarApariencia(false);
            foreach (Control hijo in control.Controls)
                ActualizarControlesPropios(hijo, rolesFondosActualizados);
        }

        private static bool DependeDeFondoActualizado(Control control,
            ISet<string> rolesFondosActualizados)
        {
            if (control == null || rolesFondosActualizados == null ||
                rolesFondosActualizados.Count == 0) return false;
            bool cambioColorTexto =
                rolesFondosActualizados.Contains(frmApariencia.RolColor.TextoOscuro.ToString()) ||
                rolesFondosActualizados.Contains(frmApariencia.RolColor.TextoClaro.ToString());
            if (!cambioColorTexto && control.FindForm() is frmTareas &&
                (control.Name == "btnAgregarApp" || control.Name == "btnAgregarWeb"))
                return false; // frmTareas aplica estos dos botones por estado de categoría.
            if (cambioColorTexto) return true;
            string rolFondo = frmApariencia.ObtenerRolSuperficieTexto(control);
            return frmApariencia.EsRolDeFondoTexto(rolFondo) &&
                rolesFondosActualizados.Contains(rolFondo);
        }

        private static HashSet<string> ObtenerTodosLosRolesDeFondo()
        {
            var roles = new HashSet<string>();
            foreach (frmApariencia.RolColor rol in
                Enum.GetValues(typeof(frmApariencia.RolColor)))
                if (frmApariencia.EsRolDeFondoTexto(rol.ToString()))
                    roles.Add(rol.ToString());
            return roles;
        }

        private static EstadoControl CapturarControl(Control control)
        {
            var captura = new EstadoControl();
            foreach (PropertyInfo propiedad in control.GetType().GetProperties(
                BindingFlags.Instance | BindingFlags.Public))
            {
                if (!propiedad.CanRead || !propiedad.CanWrite ||
                    propiedad.GetIndexParameters().Length != 0 ||
                    !EsPropiedadDeColor(propiedad.PropertyType))
                    continue;

                try
                {
                    captura.Colores.Add(new ValorColor
                    {
                        Propiedad = propiedad,
                        ValorOriginal = propiedad.GetValue(control, null)
                    });
                }
                catch { }
            }
            return captura;
        }

        private static void CapturarArbol(Control control, EstadoFormulario estado)
        {
            if (control == null || control.IsDisposed) return;

            // Las tarjetas de día calculan sus propios colores según el modo y
            // la plantilla vigente, por lo que no deben capturarse aquí.
            if (control is ucDia) return;

            if (!estado.Controles.ContainsKey(control))
            {
                EstadoControl captura = Originales.GetValue(control, CapturarControl);
                estado.Controles.Add(control, captura);
                control.ControlAdded += (s, e) =>
                {
                    CapturarArbol(e.Control, estado);
                    AplicarArbol(e.Control, estado, estado.ModoOscuro);
                    if (estado.PermitirPersonalizacion) Tipografia.Aplicar(e.Control);
                };
            }

            foreach (Control hijo in control.Controls)
                CapturarArbol(hijo, estado);
        }

        private static void AplicarArbol(Control control, EstadoFormulario estado,
            bool modoOscuro)
        {
            if (control is ucDia)
            {
                ((ucDia)control).ActualizarTema(estado.RolesFondosActualizados);
                return;
            }

            EstadoControl captura;
            if (control == null || control.IsDisposed ||
                !estado.Controles.TryGetValue(control, out captura)) return;
            Aplicar(control, captura, modoOscuro, false, estado.PermitirPersonalizacion,
                estado.RolesFondosActualizados);
            Aplicar(control, captura, modoOscuro, true, estado.PermitirPersonalizacion,
                estado.RolesFondosActualizados);
            foreach (Control hijo in control.Controls)
                AplicarArbol(hijo, estado, modoOscuro);
            ucTareas tarjetaTarea = control as ucTareas;
            if (tarjetaTarea != null &&
                (estado.RolesFondosActualizados.Contains(frmApariencia.RolColor.SuperficieTarea.ToString()) ||
                 estado.RolesFondosActualizados.Contains(frmApariencia.RolColor.TarjetaOscura.ToString())))
                tarjetaTarea.ActualizarApariencia(false);
        }

        private static bool EsPropiedadDeColor(Type tipo)
        {
            return tipo == typeof(Color) || Nullable.GetUnderlyingType(tipo) == typeof(Color);
        }

        private static void Aplicar(Control control, EstadoControl estado, bool modoOscuro,
            bool soloPrimerPlano, bool permitirPersonalizacion,
            ISet<string> rolesFondosActualizados)
        {
            if (control == null || control.IsDisposed) return;

            foreach (ValorColor valor in estado.Colores)
            {
                try
                {
                    if (control.Name == "btnEliminarCuenta" &&
                        !EsPropiedadDePrimerPlano(valor.Propiedad.Name))
                    {
                        valor.Propiedad.SetValue(control, valor.ValorOriginal, null);
                        continue;
                    }
                    bool esPrimerPlano = EsPropiedadDePrimerPlano(valor.Propiedad.Name);
                    if (esPrimerPlano != soloPrimerPlano) continue;
                    object colorOriginal = valor.ValorOriginal;
                    if (soloPrimerPlano && colorOriginal is Color)
                    {
                        Color colorTextoOriginal = (Color)colorOriginal;
                        bool esTexto = EsPropiedadDeTexto(valor.Propiedad.Name);
                        if (esTexto && !DependeDeFondoActualizado(control, rolesFondosActualizados)) continue;
                        Color colorTexto = !esTexto || colorTextoOriginal.IsEmpty || colorTextoOriginal.A == 0
                            ? colorTextoOriginal
                            : PaletaAplicacion.ColorTextoContraste(control, colorTextoOriginal);
                        valor.Propiedad.SetValue(control, colorTexto, null);
                        continue;
                    }
                    if (!modoOscuro)
                    {
                        if (permitirPersonalizacion && PaletaAplicacion.TieneColoresPersonalizados && colorOriginal is Color)
                        {
                            Color original = (Color)colorOriginal;
                            if (original.IsEmpty || original.A == 0)
                            {
                                valor.Propiedad.SetValue(control, colorOriginal, null);
                                continue;
                            }
                            Color colorClaro = TransformarPaleta(control,
                                original, valor.Propiedad.Name);
                            valor.Propiedad.SetValue(control, colorClaro, null);
                        }
                        else valor.Propiedad.SetValue(control, colorOriginal, null);
                        continue;
                    }

                    if (!(colorOriginal is Color)) continue;
                    Color color = (Color)colorOriginal;
                    if (color.IsEmpty || color.A == 0) continue;

                    if (permitirPersonalizacion && PaletaAplicacion.TieneColoresPersonalizados)
                        color = TransformarPaleta(control, color, valor.Propiedad.Name);

                    Color nuevo = TransformarColor(control, color, valor.Propiedad.Name);
                    valor.Propiedad.SetValue(control, nuevo, null);
                }
                catch { }
            }
        }

        private static Color TransformarPaleta(Control control, Color original, string nombrePropiedad)
        {
            string nombre = control.Name;

            // El editor de apariencia es un panel fijo de la interfaz; su
            // fondo conserva el valor del diseñador aunque cambie la paleta.
            if (nombre == "pnlEditor" && control.FindForm() is frmApariencia)
                return original;

            if (control is AntdUI.Panel && nombrePropiedad == "BackColor")
                return Color.Transparent;
            if (control is ListBox && control.Name.StartsWith("listTareaDia", StringComparison.OrdinalIgnoreCase))
                return PaletaAplicacion.ObtenerFondoVisible(control.Parent);

            // El botón de eliminar cuenta conserva siempre su color de peligro
            // definido en el diseñador, sin importar la plantilla activa.
            if (nombre == "btnEliminarCuenta") return original;

            if (EsPropiedadDeFondo(nombrePropiedad))
            {
                bool esPropiedadVisual = control is AntdUI.Panel
                    ? nombrePropiedad == "Back"
                    : nombrePropiedad == "BackColor" || nombrePropiedad == "Back" ||
                        nombrePropiedad == "BackHover" || nombrePropiedad == "BackActive" ||
                        nombrePropiedad == "DefaultBack";
                if (esPropiedadVisual)
                {
                    if (control is AntdUI.Button || control is Button)
                        return ObtenerColorBoton(control, nombrePropiedad);
                    Color? fondoNombrado = ObtenerFondoPorNombre(control);
                    if (fondoNombrado.HasValue) return fondoNombrado.Value;
                    Color? fondoPorTipo = ObtenerFondoPorTipo(control);
                    if (fondoPorTipo.HasValue) return fondoPorTipo.Value;
                    if (nombre == "btnCerrar")
                    {
                        if (nombrePropiedad == "BackHover") return PaletaAplicacion.AzulHover;
                        if (nombrePropiedad == "BackActive") return PaletaAplicacion.AzulPrimario;
                        return PaletaAplicacion.BotonCerrar;
                    }
                    if (nombrePropiedad == "BackHover") return PaletaAplicacion.AzulHover;
                    if (nombrePropiedad == "BackActive") return PaletaAplicacion.AzulPrimario;
                }
                Color? fondoGenerico = ObtenerFondoPorTipo(control);
                if (fondoGenerico.HasValue) return fondoGenerico.Value;
            }
            if (nombrePropiedad.IndexOf("Border", StringComparison.OrdinalIgnoreCase) >= 0)
                return PaletaAplicacion.BordeSuave;
            if (nombrePropiedad.IndexOf("Back", StringComparison.OrdinalIgnoreCase) >= 0 ||
                nombrePropiedad.IndexOf("Fill", StringComparison.OrdinalIgnoreCase) >= 0 ||
                nombrePropiedad.IndexOf("Surface", StringComparison.OrdinalIgnoreCase) >= 0)
                return PaletaAplicacion.AjustarFondo(original);
            return original;
        }

        /// <summary>
        /// Asigna roles de plantilla por los nombres definidos en los Designer.
        /// Los colores base del recurso ya no determinan el tipo de control.
        /// </summary>
        private static Color? ObtenerFondoPorNombre(Control control)
        {
            if (control == null) return null;
            string nombre = control.Name ?? String.Empty;

            if (control is Form) return PaletaAplicacion.FondoClaro;
            if (nombre == "pnlTop") return PaletaAplicacion.AzulCabecera;

            // La tarjeta que muestra una tarea tiene una superficie propia;
            // las demás tarjetas principales usan el color de tarjeta.
            if (nombre == "pnlTargetaTarea" &&
                (control.FindForm() is frmApariencia || control.Parent is ucTareas))
                return PaletaAplicacion.SuperficieTarea;
            if (nombre == "pnlTargetaTarea" && control.FindForm() is frmTareas)
                return PaletaAplicacion.AzulTarjetaOscura;

            if (nombre == "pnlTextoGrande") return PaletaAplicacion.FondoTextoGrande;
            if (nombre == "pnlTextoPequeño") return PaletaAplicacion.FondoTextoPequeno;
            if (nombre.StartsWith("pnlPequeno", StringComparison.OrdinalIgnoreCase) ||
                nombre.StartsWith("pnlPequeño", StringComparison.OrdinalIgnoreCase))
                return PaletaAplicacion.FondoTextoPequeno;

            if (nombre.StartsWith("pnlSubTargeta", StringComparison.OrdinalIgnoreCase) ||
                nombre.StartsWith("pnlSubTarjeta", StringComparison.OrdinalIgnoreCase) ||
                EsSubTarjeta(control))
                return PaletaAplicacion.FondoSubTarjeta;

            if (nombre == "pnlDiaActual") return PaletaAplicacion.DiaActual;
            if (nombre == "pnlDiaMes") return PaletaAplicacion.DiaNormal;
            if (nombre == "pnlDiaSeleccionado") return PaletaAplicacion.DiaSeleccionado;
            if (nombre == "pnlDiaFueraMes") return PaletaAplicacion.DiaFueraCalendario;
            if (nombre.StartsWith("pnlTareaDia", StringComparison.OrdinalIgnoreCase) ||
                nombre == "pnlTareaFueraDelMes")
                return PaletaAplicacion.PanelDia;

            if (nombre.StartsWith("pnlTargeta", StringComparison.OrdinalIgnoreCase) ||
                nombre == "pnlTarjeta")
                return PaletaAplicacion.AzulTarjetaOscura;

            if (nombre.StartsWith("pnlLayout", StringComparison.OrdinalIgnoreCase) ||
                nombre == "pnlLista" || nombre == "pnlEditor")
                return PaletaAplicacion.PanelClaro;

            return null;
        }

        /// <summary>Da a todo control visual una referencia de plantilla aunque
        /// su nombre no tenga una regla específica.</summary>
        private static Color? ObtenerFondoPorTipo(Control control)
        {
            if (control == null) return null;
            if (control is Form) return PaletaAplicacion.FondoClaro;
            if (control is AntdUI.Button || control is Button)
                return ObtenerColorBoton(control, "Back");
            if (control is AntdUI.Panel)
                return control.Parent is AntdUI.Panel
                    ? PaletaAplicacion.FondoSubTarjeta : PaletaAplicacion.PanelClaro;
            if (control is Panel || control is TextBoxBase || control is ComboBox ||
                control is ListBox || control is DataGridView)
                return PaletaAplicacion.PanelClaro;
            return PaletaAplicacion.PanelClaro;
        }

        private static Color ObtenerColorBoton(Control control, string nombrePropiedad)
        {
            Color? color = ObtenerColorBotonPorNombre(control);
            string nombre = control == null ? String.Empty : control.Name ?? String.Empty;
            Color fondo = color ?? PaletaAplicacion.AzulPrimario;
            if (nombrePropiedad == "BackHover") return PaletaAplicacion.ColorHover(fondo);
            if (nombrePropiedad == "BackActive") return PaletaAplicacion.ColorPresionado(fondo);
            return fondo;
        }

        private static Color? ObtenerColorBotonPorNombre(Control control)
        {
            if (control == null) return null;
            string nombre = control.Name ?? String.Empty;
            if (nombre == "btnEliminarCuenta") return null;
            if (nombre == "btnCerrar" || nombre.StartsWith("btnTop", StringComparison.Ordinal))
                return PaletaAplicacion.BotonCerrar;
            if (nombre == "btnCancelar") return PaletaAplicacion.AzulPrimario;
            if (nombre == "btnBorrar" || nombre == "btnQuitar")
                return PaletaAplicacion.BotonBorrar;
            if (nombre == "btnAgregarTarea") return PaletaAplicacion.BotonAgregarTarea;
            if (nombre.StartsWith("btnSumar", StringComparison.Ordinal))
                return PaletaAplicacion.BotonSumar;
            if (nombre.StartsWith("btnRestar", StringComparison.Ordinal))
                return PaletaAplicacion.BotonRestar;
            if (nombre == "btnAgregarApp" || nombre == "btnAgregarWeb")
                return PaletaAplicacion.AjustarFondo(PaletaAplicacion.AzulPrimario);
            if (control is AntdUI.Button || control is Button)
                return PaletaAplicacion.AzulPrimario;
            return null;
        }

        private static bool EsSubTarjeta(Control control)
        {
            if (!(control is AntdUI.Panel)) return false;
            string nombre = control.Name ?? String.Empty;
            if (nombre.StartsWith("pnlSubTargeta", StringComparison.OrdinalIgnoreCase) ||
                nombre.StartsWith("pnlSubTarjeta", StringComparison.OrdinalIgnoreCase)) return true;
            return nombre.StartsWith("pnlTargeta", StringComparison.OrdinalIgnoreCase) &&
                control.Parent is AntdUI.Panel && control.Name != "pnlTargetaTarea";
        }

        private static bool EsPropiedadDePrimerPlano(string nombrePropiedad)
        {
            return nombrePropiedad.IndexOf("Fore", StringComparison.OrdinalIgnoreCase) >= 0 ||
                nombrePropiedad.IndexOf("Text", StringComparison.OrdinalIgnoreCase) >= 0 ||
                nombrePropiedad.IndexOf("Icon", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool EsPropiedadDeTexto(string nombrePropiedad)
        {
            return nombrePropiedad.IndexOf("Fore", StringComparison.OrdinalIgnoreCase) >= 0 ||
                nombrePropiedad.IndexOf("Text", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool EsPropiedadDeFondo(string nombrePropiedad)
        {
            return nombrePropiedad.IndexOf("Back", StringComparison.OrdinalIgnoreCase) >= 0 ||
                nombrePropiedad.IndexOf("Fill", StringComparison.OrdinalIgnoreCase) >= 0 ||
                nombrePropiedad.IndexOf("Surface", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static Color TransformarColor(Control control, Color original, string nombrePropiedad)
        {
            if (control != null && control.Name == "btnEliminarCuenta") return original;

            if (nombrePropiedad.IndexOf("Border", StringComparison.OrdinalIgnoreCase) >= 0)
                return Color.FromArgb(61, 75, 96);

            if (nombrePropiedad.IndexOf("Fore", StringComparison.OrdinalIgnoreCase) >= 0 ||
                nombrePropiedad.IndexOf("Text", StringComparison.OrdinalIgnoreCase) >= 0 ||
                nombrePropiedad.IndexOf("Icon", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return original;
            }

            if (nombrePropiedad.IndexOf("Back", StringComparison.OrdinalIgnoreCase) >= 0 ||
                nombrePropiedad.IndexOf("Fill", StringComparison.OrdinalIgnoreCase) >= 0 ||
                nombrePropiedad.IndexOf("Surface", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                double saturacion = Saturacion(original);
                double luminancia = Luminancia(original);

                // Los colores de marca y los estados (azul, verde, rojo) siguen
                // siendo acentos; solo se sustituyen superficies neutrales.
                if (saturacion > 0.28) return original;
                if (luminancia < 0.08) return Color.FromArgb(21, 29, 44);
                if (luminancia < 0.28) return Color.FromArgb(28, 39, 57);
                if (luminancia < 0.72) return Color.FromArgb(39, 52, 72);
                return Color.FromArgb(31, 42, 60);
            }

            return original;
        }

        private static double Luminancia(Color color)
        {
            Func<int, double> canal = valor =>
            {
                double s = valor / 255.0;
                return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
            };
            return 0.2126 * canal(color.R) + 0.7152 * canal(color.G) + 0.0722 * canal(color.B);
        }

        private static double Saturacion(Color color)
        {
            double maximo = Math.Max(color.R, Math.Max(color.G, color.B)) / 255.0;
            double minimo = Math.Min(color.R, Math.Min(color.G, color.B)) / 255.0;
            if (maximo == 0) return 0;
            return (maximo - minimo) / maximo;
        }
    }
}
