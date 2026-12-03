using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CapaPresentacion
{
    /// <summary>Base común para dibujar formularios y sus controles con doble buffer.</summary>
    public class FormularioSuave : Form
    {
        private const float AnchoBorde = 1f;
        private bool esquinasNativas;
        private bool bordeNativo;

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(
            IntPtr hwnd, int atributo, ref int valor, int tamano);

        public FormularioSuave()
        {
            if (EnModoDiseno) return;
            DoubleBuffered = true;
            // Runtime-created forms have no Designer to write the reference DPI.
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = SystemFonts.MessageBoxFont;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            ControlesPresentacion.Optimizar(this);
        }

        protected override void OnLoad(EventArgs e)
        {
            MenuContextualEspanol.PrepararArbol(this);
            base.OnLoad(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (!EnModoDiseno && !esquinasNativas) AplicarEsquinasRedondeadas();
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            if (EnModoDiseno) return;
            if (!esquinasNativas) AplicarEsquinasRedondeadas();
            Invalidate(true);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (EnModoDiseno) return;
            AplicarDecoracionNativa();
            if (!esquinasNativas) AplicarEsquinasRedondeadas();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (EnModoDiseno || bordeNativo || ClientSize.Width <= 2 || ClientSize.Height <= 2) return;

            float anchoBorde = LogicalToDeviceUnits((int)AnchoBorde);
            RectangleF limites = new RectangleF(
                anchoBorde,
                anchoBorde,
                ClientSize.Width - anchoBorde * 2f,
                ClientSize.Height - anchoBorde * 2f);
            float radio = RadioEsquina();
            using (GraphicsPath trazado = CrearTrazadoRedondeado(
                limites, Math.Max(1f, radio - anchoBorde)))
            using (Pen borde = new Pen(Color.FromArgb(96, 96, 96), anchoBorde))
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                e.Graphics.DrawPath(borde, trazado);
            }
        }

        private void AplicarEsquinasRedondeadas()
        {
            if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
            using (GraphicsPath trazado = CrearTrazadoRedondeado(
                new RectangleF(0, 0, ClientSize.Width, ClientSize.Height), RadioEsquina()))
            {
                Region regionAnterior = Region;
                Region = new Region(trazado);
                if (regionAnterior != null) regionAnterior.Dispose();
            }
            Invalidate();
        }

        private void AplicarDecoracionNativa()
        {
            esquinasNativas = false;
            bordeNativo = false;
            try
            {
                // Windows 11 dibuja el radio y el borde en DWM con antialiasing
                // nativo, evitando la máscara Region pixelada de WinForms.
                int redondeo = 2; // DWMWCP_ROUND
                esquinasNativas = DwmSetWindowAttribute(Handle, 33, ref redondeo,
                    sizeof(int)) == 0; // DWMWA_WINDOW_CORNER_PREFERENCE
                if (!esquinasNativas) return;

                Region regionAnterior = Region;
                Region = null;
                if (regionAnterior != null) regionAnterior.Dispose();

                int gris = 0x00606060; // COLORREF RGB(96,96,96)
                bordeNativo = DwmSetWindowAttribute(Handle, 34, ref gris,
                    sizeof(int)) == 0; // DWMWA_BORDER_COLOR
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        }

        private float RadioEsquina()
        {
            return LogicalToDeviceUnits(8);
        }

        private static GraphicsPath CrearTrazadoRedondeado(RectangleF rectangulo, float radio)
        {
            var trazado = new GraphicsPath();
            float diametro = Math.Min(radio * 2f,
                Math.Min(rectangulo.Width, rectangulo.Height));
            if (diametro <= 0)
            {
                trazado.AddRectangle(rectangulo);
                return trazado;
            }
            trazado.AddArc(rectangulo.X, rectangulo.Y, diametro, diametro, 180, 90);
            trazado.AddArc(rectangulo.Right - diametro, rectangulo.Y, diametro, diametro, 270, 90);
            trazado.AddArc(rectangulo.Right - diametro, rectangulo.Bottom - diametro, diametro, diametro, 0, 90);
            trazado.AddArc(rectangulo.X, rectangulo.Bottom - diametro, diametro, diametro, 90, 90);
            trazado.CloseFigure();
            return trazado;
        }

        internal static bool EnModoDiseno
        {
            get
            {
                if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return true;
                try
                {
                    string proceso = Process.GetCurrentProcess().ProcessName;
                    return proceso.Equals("devenv", StringComparison.OrdinalIgnoreCase) ||
                        proceso.IndexOf("DesignToolsServer", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        proceso.Equals("XDesProc", StringComparison.OrdinalIgnoreCase);
                }
                catch { return false; }
            }
        }

    }

    /// <summary>FlowLayoutPanel con doble buffer para listas y cuadrículas dinámicas.</summary>
    public sealed class BufferedFlowLayoutPanel : FlowLayoutPanel
    {
        /// <summary>Permite listas con scroll real sin convertirlas en paginadores.</summary>
        public bool PaginacionHabilitada { get; set; } = true;

        public BufferedFlowLayoutPanel()
        {
            DoubleBuffered = true;
        }

    }

    /// <summary>Presenta solo una página de las tarjetas de un FlowLayoutPanel.</summary>
    internal sealed class PaginadorFlowLayout
    {
        private const int AltoBarraDiseno = 56;
        private static readonly Font FuenteBotonesDiseno = new Font("Segoe UI Symbol", 18F);
        private readonly BufferedFlowLayoutPanel lista;
        private readonly Control contenedor;
        private readonly Padding margenOriginal;
        private readonly Panel barra;
        private readonly AntdUI.Button anterior;
        private readonly AntdUI.Button siguiente;
        private readonly Label pagina;
        private Control encabezado;
        private readonly List<Control> elementos = new List<Control>();
        private bool aplicandoPagina;
        private bool actualizacionPendiente;
        private bool recalculoPendiente;
        private Color fondoColoresAplicados;
        private bool coloresAplicados;
        private int indicePagina;
        private int elementosPorPagina = 1;

        public PaginadorFlowLayout(BufferedFlowLayoutPanel lista)
        {
            this.lista = lista;
            contenedor = lista.Parent;
            if (contenedor == null) return;

            margenOriginal = new Padding(
                Math.Max(0, lista.Left), Math.Max(0, lista.Top),
                Math.Max(0, contenedor.ClientSize.Width - lista.Right),
                Math.Max(0, contenedor.ClientSize.Height - lista.Bottom));
            lista.AutoScroll = false;

            barra = new Panel
            {
                Height = AltoBarraActual(),
                Visible = false,
                BackColor = Color.Transparent,
                Padding = Padding.Empty
            };
            anterior = CrearBoton("‹");
            siguiente = CrearBoton("›");
            pagina = new Label
            {
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                AutoEllipsis = true,
                BackColor = Color.Transparent,
                Font = lista.Font
            };
            anterior.Size = new Size(48, 42);
            siguiente.Size = new Size(48, 42);
            barra.Controls.Add(pagina);
            barra.Controls.Add(siguiente);
            barra.Controls.Add(anterior);
            contenedor.Controls.Add(barra);
            AplicarBounds();

            anterior.Click += (s, e) => CambiarPagina(indicePagina - 1);
            siguiente.Click += (s, e) => CambiarPagina(indicePagina + 1);
            lista.ControlAdded += Lista_ControlChanged;
            lista.ControlRemoved += Lista_ControlChanged;
            lista.HandleCreated += (s, e) =>
            {
                actualizacionPendiente = false;
                ProgramarActualizacion();
            };
            lista.Resize += (s, e) => ProgramarRecalculo();
            contenedor.Resize += (s, e) => ProgramarRecalculo();
            lista.DpiChangedAfterParent += (s, e) => ProgramarRecalculo();
            contenedor.DpiChangedAfterParent += (s, e) => ProgramarRecalculo();
            lista.Disposed += Lista_Disposed;
            CapturarElementosActuales();
            ProgramarActualizacion();
        }

        private static AntdUI.Button CrearBoton(string texto)
        {
            return new AntdUI.Button
            {
                Text = texto,
                BackColor = Color.FromArgb(71, 104, 180),
                BackHover = PaletaAplicacion.ColorHover(Color.FromArgb(71, 104, 180)),
                BackActive = PaletaAplicacion.ColorPresionado(Color.FromArgb(71, 104, 180)),
                DefaultBack = Color.FromArgb(71, 104, 180),
                DefaultBorderColor = Color.Transparent,
                BorderWidth = 0F,
                Radius = 14,
                Icon = null,
                AutoSize = false,
                Padding = Padding.Empty,
                Font = FuenteBotonesDiseno,
                Margin = Padding.Empty,
                TabStop = false
            };
        }

        private void Lista_ControlChanged(object sender, ControlEventArgs e)
        {
            if (aplicandoPagina) return;
            if (lista.Controls.Contains(e.Control))
            {
                if (EsEncabezadoCategoria(e.Control))
                {
                    lista.Controls.Remove(e.Control);
                    encabezado = e.Control;
                    if (!barra.Controls.Contains(encabezado)) barra.Controls.Add(encabezado);
                }
                else if (!elementos.Contains(e.Control)) elementos.Add(e.Control);
            }
            else elementos.Remove(e.Control);
            ProgramarRecalculo();
        }

        private void Lista_Disposed(object sender, EventArgs e)
        {
            foreach (Control control in elementos)
                if (control != null && !control.IsDisposed) control.Dispose();
            elementos.Clear();
        }

        private void ProgramarActualizacion()
        {
            if (lista.IsDisposed || actualizacionPendiente) return;
            if (!lista.IsHandleCreated) return;
            actualizacionPendiente = true;
            EjecutarEnUI(() =>
            {
                actualizacionPendiente = false;
                if (lista.IsDisposed) return;
                Recalcular(true);
            });
        }

        private void ProgramarRecalculo()
        {
            if (lista.IsDisposed || recalculoPendiente) return;
            if (!lista.IsHandleCreated) return;
            recalculoPendiente = true;
            EjecutarEnUI(() =>
            {
                recalculoPendiente = false;
                if (!lista.IsDisposed) Recalcular(false);
            });
        }

        private void EjecutarEnUI(Action accion)
        {
            if (!lista.IsHandleCreated) return;
            try { lista.BeginInvoke(accion); }
            catch (InvalidOperationException) { }
        }

        private void CapturarElementosActuales()
        {
            elementos.Clear();
            foreach (Control control in lista.Controls)
            {
                if (EsEncabezadoCategoria(control))
                {
                    encabezado = control;
                    if (!barra.Controls.Contains(encabezado)) barra.Controls.Add(encabezado);
                }
                else elementos.Add(control);
            }
        }

        public void Reemplazar(Control[] controlesNuevos)
        {
            var nuevos = new List<Control>();
            Control nuevoEncabezado = null;
            if (controlesNuevos != null)
                foreach (Control control in controlesNuevos)
                {
                    if (control == null) continue;
                    if (EsEncabezadoCategoria(control)) nuevoEncabezado = control;
                    else nuevos.Add(control);
                }

            aplicandoPagina = true;
            lista.SuspendLayout();
            try
            {
                var conservar = new HashSet<Control>(nuevos);
                if (nuevoEncabezado != null) conservar.Add(nuevoEncabezado);
                foreach (Control anterior in elementos)
                    if (anterior != null && !anterior.IsDisposed && !conservar.Contains(anterior)) anterior.Dispose();
                if (encabezado != null && !encabezado.IsDisposed && !conservar.Contains(encabezado))
                {
                    barra.Controls.Remove(encabezado);
                    encabezado.Dispose();
                }
                lista.Controls.Clear();
                if (encabezado != null && !ReferenceEquals(encabezado, nuevoEncabezado))
                    barra.Controls.Remove(encabezado);
                encabezado = nuevoEncabezado;
                if (encabezado != null && !barra.Controls.Contains(encabezado)) barra.Controls.Add(encabezado);
                elementos.Clear();
                elementos.AddRange(nuevos);
                indicePagina = 0;
                Recalcular(false);
            }
            finally
            {
                lista.ResumeLayout(true);
                aplicandoPagina = false;
            }
        }

        private static bool EsEncabezadoCategoria(Control control)
        {
            if (control != null && control.Name == "pnlSubTargetaEncabezadoLista") return true;
            Label etiqueta = control as Label;
            if (etiqueta == null) return false;
            string texto = (etiqueta.Text ?? String.Empty).Trim();
            return texto.Equals("Mostrando aplicaciones", StringComparison.OrdinalIgnoreCase) ||
                texto.Equals("Mostrando páginas web", StringComparison.OrdinalIgnoreCase);
        }

        private void Recalcular(bool restablecerPagina)
        {
            if (restablecerPagina) indicePagina = 0;
            elementosPorPagina = CalcularCapacidad();
            int paginas = Math.Max(1, (elementos.Count + elementosPorPagina - 1) / elementosPorPagina);
            indicePagina = Math.Max(0, Math.Min(indicePagina, paginas - 1));
            barra.Visible = elementos.Count > 0 || encabezado != null;
            AplicarBounds();
            elementosPorPagina = CalcularCapacidad();
            paginas = Math.Max(1, (elementos.Count + elementosPorPagina - 1) / elementosPorPagina);
            indicePagina = Math.Max(0, Math.Min(indicePagina, paginas - 1));
            pagina.Text = (indicePagina + 1).ToString() + " / " + paginas.ToString();
            anterior.Enabled = true;
            siguiente.Enabled = true;
            AplicarPagina();
            ActualizarColores();
        }

        private int CalcularCapacidad()
        {
            if (elementos.Count == 0) return 1;
            int anchoItem = 1;
            int altoItem = 1;
            foreach (Control muestra in elementos)
            {
                anchoItem = Math.Max(anchoItem,
                    Math.Max(muestra.Width, muestra.PreferredSize.Width) + muestra.Margin.Horizontal);
                altoItem = Math.Max(altoItem,
                    Math.Max(muestra.Height, muestra.PreferredSize.Height) + muestra.Margin.Vertical);
            }
            int columnas = Math.Max(1, lista.ClientSize.Width / Math.Max(1, anchoItem));
            int filas = Math.Max(1, lista.ClientSize.Height / Math.Max(1, altoItem));
            if (lista.FlowDirection == FlowDirection.TopDown)
                return Math.Max(1, filas);
            return Math.Max(1, columnas * filas);
        }

        private void AplicarBounds()
        {
            if (contenedor == null || lista.IsDisposed) return;
            int altoBarra = AltoBarraActual();
            int margen = Math.Max(1, Logical(4));
            // Las flechas conservan el mínimo táctil incluso cuando el
            // formulario se reduce unos píxeles para caber en el área visible.
            int anchoBoton = Logical(48);
            int altoBoton = Logical(42);
            anterior.Size = new Size(anchoBoton, altoBoton);
            siguiente.Size = new Size(anchoBoton, altoBoton);
            int margenIzquierdo = Logical(margenOriginal.Left);
            int margenSuperior = Logical(margenOriginal.Top);
            int margenHorizontal = Logical(margenOriginal.Horizontal);
            int margenVertical = Logical(margenOriginal.Vertical);
            int ancho = Math.Max(0, contenedor.ClientSize.Width - margenHorizontal);
            int alto = Math.Max(0, contenedor.ClientSize.Height - margenVertical);
            int espacioBarra = barra.Visible ? altoBarra : 0;
            lista.SetBounds(margenIzquierdo, margenSuperior, ancho,
                Math.Max(0, alto - espacioBarra));
            barra.SetBounds(margenIzquierdo,
                margenSuperior + Math.Max(0, alto - altoBarra), ancho, altoBarra);
            anterior.SetBounds(margen, Math.Max(0, (altoBarra - altoBoton) / 2), anchoBoton, altoBoton);
            int anchoBarra = barra.ClientSize.Width;
            if (encabezado != null && !encabezado.IsDisposed)
            {
                // Reserve the controls on the right while allowing the category
                // label to use the remaining width. The old fixed 220x26 box
                // clipped both the rounded label and its text on frmTareas.
                int siguienteX = Math.Max(margen, anchoBarra - anchoBoton - margen);
                int anteriorX = Math.Max(margen, siguienteX - anchoBoton - margen);
                int anchoContador = Logical(64);
                int contadorX = Math.Max(margen, anteriorX - margen - anchoContador);
                int anchoEncabezado = Math.Max(0, contadorX - 2 * margen);
                int altoEncabezado = Logical(38);
                encabezado.SetBounds(margen, Math.Max(0, (altoBarra - altoEncabezado) / 2),
                    anchoEncabezado, altoEncabezado);
                anterior.SetBounds(anteriorX, Math.Max(0, (altoBarra - altoBoton) / 2),
                    anchoBoton, altoBoton);
                siguiente.SetBounds(siguienteX, Math.Max(0, (altoBarra - altoBoton) / 2),
                    anchoBoton, altoBoton);
                pagina.SetBounds(contadorX, 0, Math.Max(1, anchoContador), altoBarra);
            }
            else
            {
                siguiente.SetBounds(Math.Max(margen, anchoBarra - anchoBoton - margen),
                    Math.Max(0, (altoBarra - altoBoton) / 2), anchoBoton, altoBoton);
                pagina.SetBounds(anterior.Right + margen, 0,
                    Math.Max(1, siguiente.Left - anterior.Right - 2 * margen), altoBarra);
            }
        }

        private int Logical(int medida)
        {
            return lista.LogicalToDeviceUnits(medida);
        }

        private int AltoBarraActual()
        {
            return Logical(AltoBarraDiseno);
        }

        private void AplicarPagina()
        {
            if (lista.IsDisposed) return;
            int inicio = indicePagina * elementosPorPagina;
            int cantidad = Math.Max(0, Math.Min(elementosPorPagina, elementos.Count - inicio));
            lista.SuspendLayout();
            aplicandoPagina = true;
            try
            {
                lista.Controls.Clear();
                if (cantidad > 0)
                {
                    var paginaActual = new Control[cantidad];
                    elementos.CopyTo(inicio, paginaActual, 0, cantidad);
                    lista.Controls.AddRange(paginaActual);
                }
            }
            finally
            {
                aplicandoPagina = false;
                lista.ResumeLayout(true);
            }
        }

        private void CambiarPagina(int indice)
        {
            int paginas = Math.Max(1, (elementos.Count + elementosPorPagina - 1) / elementosPorPagina);
            if (indice < 0 || indice >= paginas || indice == indicePagina) return;
            indicePagina = indice;
            pagina.Text = (indicePagina + 1).ToString() + " / " + paginas.ToString();
            anterior.Enabled = true;
            siguiente.Enabled = true;
            AplicarPagina();
        }

        private void ActualizarColores()
        {
            Color fondo = contenedor.BackColor;
            for (Control actual = contenedor; actual != null && fondo.A < 255; actual = actual.Parent)
                fondo = actual.BackColor;
            bool cambioFondo = !coloresAplicados || fondo != fondoColoresAplicados;
            if (cambioFondo)
                pagina.ForeColor = PaletaAplicacion.ColorTextoContraste(pagina);
            Color hover = PaletaAplicacion.ColorHover(fondo);
            foreach (AntdUI.Button boton in new[] { anterior, siguiente })
            {
                boton.BackColor = fondo;
                boton.DefaultBack = fondo;
                boton.BackHover = hover;
                boton.BackActive = PaletaAplicacion.ColorPresionado(fondo);
                if (cambioFondo)
                    boton.ForeColor = PaletaAplicacion.ColorTextoContraste(boton);
                boton.DefaultBorderColor = Color.Transparent;
                boton.BorderWidth = 0F;
                boton.Radius = 14;
            }
            fondoColoresAplicados = fondo;
            coloresAplicados = true;
        }
    }

    /// <summary>Indicador pequeño y doblemente almacenado; solo invalida su propio rectángulo.</summary>
    internal sealed class IndicadorCarga : Control
    {
        private readonly Timer temporizador;
        private float angulo;
        private string mensaje = String.Empty;

        public IndicadorCarga()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(440, 48);
            Margin = new Padding(8);
            temporizador = new Timer { Interval = 16 };
            temporizador.Tick += (s, e) =>
            {
                angulo = (angulo + 7.2f) % 360f;
                Invalidate(new Rectangle(0, 0, Math.Min(44, Width), Height));
            };
        }

        public string Mensaje
        {
            get { return mensaje; }
            set
            {
                mensaje = value ?? String.Empty;
                Invalidate();
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible && IsHandleCreated) temporizador.Start();
            else temporizador.Stop();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (Visible) temporizador.Start();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            temporizador.Stop();
            base.OnHandleDestroyed(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float lado = Math.Max(LogicalToDeviceUnits(18), Math.Min(LogicalToDeviceUnits(28),
                Height - LogicalToDeviceUnits(12)));
            var circulo = new RectangleF(LogicalToDeviceUnits(8), (Height - lado) / 2f, lado, lado);
            Color tinta = PaletaAplicacion.ColorTextoContraste(this);
            using (var lapizFondo = new Pen(Color.FromArgb(55, tinta), LogicalToDeviceUnits(3)))
                g.DrawEllipse(lapizFondo, circulo);
            using (var lapiz = new Pen(PaletaAplicacion.AzulPrimario, LogicalToDeviceUnits(3)))
            {
                lapiz.StartCap = LineCap.Round;
                lapiz.EndCap = LineCap.Round;
                g.DrawArc(lapiz, circulo, angulo, 105f);
            }

            var areaTexto = new Rectangle((int)(circulo.Right + LogicalToDeviceUnits(12)), 0,
                Math.Max(0, Width - (int)circulo.Right - LogicalToDeviceUnits(16)), Height);
            TextRenderer.DrawText(g, mensaje, Font, areaTexto, tinta,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) temporizador.Dispose();
            base.Dispose(disposing);
        }
    }

    internal static class ControlesPresentacion
    {
        private static readonly System.Reflection.PropertyInfo DobleBuffer =
            typeof(Control).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        private static readonly ConditionalWeakTable<Control, object> ControlesEnganchados =
            new ConditionalWeakTable<Control, object>();
        private static readonly ConditionalWeakTable<BufferedFlowLayoutPanel, PaginadorFlowLayout> Paginadores =
            new ConditionalWeakTable<BufferedFlowLayoutPanel, PaginadorFlowLayout>();
        private const int WmSetRedraw = 0x000B;

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        public static void Optimizar(Control control)
        {
            if (control == null) return;
            BufferedFlowLayoutPanel lista = control as BufferedFlowLayoutPanel;
            if (lista != null && lista.AutoScroll && lista.PaginacionHabilitada && !FormularioSuave.EnModoDiseno)
                Paginadores.GetValue(lista, panel => new PaginadorFlowLayout(panel));

            bool necesitaBuffer = control is Form || control is UserControl ||
                control is ScrollableControl ||
                (control is ListBox && ((ListBox)control).DrawMode != DrawMode.Normal);
            if (necesitaBuffer)
            {
                try { if (DobleBuffer != null) DobleBuffer.SetValue(control, true, null); }
                catch { }
            }

            object marcador;
            if (ControlesEnganchados.TryGetValue(control, out marcador)) return;
            try { ControlesEnganchados.Add(control, new object()); }
            catch (ArgumentException) { return; }
            control.ControlAdded += (s, e) => Optimizar(e.Control);

            foreach (Control hijo in control.Controls)
            {
                Optimizar(hijo);
            }
        }

        public static void PrepararPaginacion(BufferedFlowLayoutPanel lista)
        {
            if (lista == null || FormularioSuave.EnModoDiseno) return;
            Paginadores.GetValue(lista, panel => new PaginadorFlowLayout(panel));
        }

        public static void IniciarActualizacionVisual(Control control)
        {
            if (control != null && control.IsHandleCreated)
                SendMessage(control.Handle, WmSetRedraw, IntPtr.Zero, IntPtr.Zero);
        }

        public static void FinalizarActualizacionVisual(Control control)
        {
            if (control == null || control.IsDisposed) return;
            if (control.IsHandleCreated)
                SendMessage(control.Handle, WmSetRedraw, new IntPtr(1), IntPtr.Zero);
            control.Invalidate(true);
        }

        internal static void SuspenderRedibujadoArbol(Control control, List<Control> suspendidos)
        {
            if (control == null || control.IsDisposed || suspendidos == null) return;
            // No desactivar WM_SETREDRAW en el formulario de nivel superior:
            // Windows puede quitar WS_VISIBLE mientras procesa ese mensaje.
            foreach (Control hijo in control.Controls)
            {
                if (!hijo.IsDisposed && hijo.IsHandleCreated && hijo.Visible)
                {
                    SendMessage(hijo.Handle, WmSetRedraw, IntPtr.Zero, IntPtr.Zero);
                    suspendidos.Add(hijo);
                }
                SuspenderRedibujadoArbol(hijo, suspendidos);
            }
        }

        internal static void ReanudarRedibujadoArbol(List<Control> suspendidos)
        {
            if (suspendidos == null) return;
            for (int i = suspendidos.Count - 1; i >= 0; i--)
            {
                Control control = suspendidos[i];
                if (control != null && !control.IsDisposed && control.IsHandleCreated)
                    SendMessage(control.Handle, WmSetRedraw, new IntPtr(1), IntPtr.Zero);
            }
        }

        public static void Reemplazar(Control contenedor, params Control[] nuevos)
        {
            if (contenedor == null) return;
            BufferedFlowLayoutPanel lista = contenedor as BufferedFlowLayoutPanel;
            PaginadorFlowLayout paginador;
            if (lista != null && Paginadores.TryGetValue(lista, out paginador))
            {
                paginador.Reemplazar(nuevos);
                return;
            }
            contenedor.SuspendLayout();
            bool redibujar = false;
            try
            {
                if (contenedor.IsHandleCreated)
                {
                    SendMessage(contenedor.Handle, WmSetRedraw, IntPtr.Zero, IntPtr.Zero);
                    redibujar = true;
                }
                Control[] anteriores = new Control[contenedor.Controls.Count];
                contenedor.Controls.CopyTo(anteriores, 0);
                contenedor.Controls.Clear();
                foreach (Control anterior in anteriores)
                    anterior.Dispose();
                if (nuevos != null && nuevos.Length > 0)
                    contenedor.Controls.AddRange(nuevos);
            }
            finally
            {
                contenedor.ResumeLayout(false);
                if (redibujar)
                    SendMessage(contenedor.Handle, WmSetRedraw, new IntPtr(1), IntPtr.Zero);
                contenedor.PerformLayout();
                contenedor.Invalidate(true);
            }
        }
    }
}
