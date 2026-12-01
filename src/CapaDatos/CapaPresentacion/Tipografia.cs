using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace CapaPresentacion
{
    /// <summary>Carga Inter desde los archivos distribuidos junto a la aplicación.</summary>
    internal static class Tipografia
    {
        private static readonly PrivateFontCollection FuentesPrivadas;
        private static readonly FontFamily[] FamiliasInter;
        private static readonly Dictionary<string, Font> Cache = new Dictionary<string, Font>();
        private static readonly ConditionalWeakTable<Control, FuenteBase> FuentesBase =
            new ConditionalWeakTable<Control, FuenteBase>();
        private static string familiaActual = "Inter";
        private static float escalaActual = 1f;
        private static bool configuracionPersonalizada;
        public static float EscalaActual { get { return escalaActual; } }
        public static bool TienePersonalizacion { get { return configuracionPersonalizada; } }

        private sealed class FuenteBase
        {
            public Font Fuente;
            public bool Aplicando;
            public bool EventosRegistrados;
            public bool AutoEllipsisOriginal;
            public EventHandler Recalcular;
            public EventHandler TextoActualizado;
        }

        static Tipografia()
        {
            try
            {
                FuentesPrivadas = CargarFuentes();
                FamiliasInter = FuentesPrivadas.Families
                    .Where(familia => String.Equals(familia.Name, "Inter", StringComparison.OrdinalIgnoreCase))
                    .ToArray();
            }
            catch (Exception ex)
            {
                // El diseñador de Visual Studio puede inicializar controles desde
                // una carpeta donde todavía no están los archivos de salida.
                System.Diagnostics.Trace.TraceWarning("No se pudo cargar Inter: " + ex.Message);
                if (FuentesPrivadas != null) FuentesPrivadas.Dispose();
                FuentesPrivadas = null;
                FamiliasInter = new FontFamily[0];
            }
        }

        public static void Aplicar(Control control)
        {
            if (control == null || control.IsDisposed) return;

            FuenteBase baseControl = FuentesBase.GetValue(control,
                CapturarFuenteBase);
            AjustarFuente(control, baseControl);
            RegistrarEventos(control, baseControl);

            foreach (Control hijo in control.Controls) Aplicar(hijo);
        }

        private static FuenteBase CapturarFuenteBase(Control control)
        {
            Font fuente = control.Font;
            FuenteBase padre;
            if (control.Parent != null && control.Font.Equals(control.Parent.Font) &&
                FuentesBase.TryGetValue(control.Parent, out padre) && padre.Fuente != null)
                fuente = padre.Fuente;

            PropertyInfo propiedad = control.GetType().GetProperty("AutoEllipsis");
            bool autoEllipsis = false;
            try
            {
                if (propiedad != null && propiedad.PropertyType == typeof(bool) && propiedad.CanRead)
                    autoEllipsis = (bool)propiedad.GetValue(control, null);
            }
            catch { }
            return new FuenteBase { Fuente = fuente, AutoEllipsisOriginal = autoEllipsis };
        }

        private static void RegistrarEventos(Control control, FuenteBase estado)
        {
            if (estado.EventosRegistrados) return;
            estado.Recalcular = (s, e) => AjustarFuente(control, estado);
            estado.TextoActualizado = (s, e) => AjustarFuente(control, estado);
            // Los controles AutoSize cambian sus dimensiones al cambiar su
            // contenido; eso no debe alterar su fuente por una acción del usuario.
            if (!control.AutoSize) control.Resize += estado.Recalcular;
            control.TextChanged += estado.TextoActualizado;
            estado.EventosRegistrados = true;
        }

        private static void AjustarFuente(Control control, FuenteBase estado)
        {
            if (estado.Aplicando || control == null || control.IsDisposed || estado.Fuente == null)
                return;

            Font deseada = Obtener(estado.Fuente.Size * escalaActual,
                estado.Fuente.Style, estado.Fuente.Unit);
            if (deseada == null)
            {
                FontFamily familia = ObtenerFamilia(familiaActual) ?? estado.Fuente.FontFamily;
                deseada = ObtenerDesdeFamilia(familia, estado.Fuente.Size * escalaActual,
                    estado.Fuente.Style, estado.Fuente.Unit);
            }
            if (deseada == null) return;

            estado.Aplicando = true;
            try
            {
                AmpliarEtiquetaSiCabe(control, deseada);
                bool cabe = CabeTexto(control, deseada);
                Font aplicada = deseada;
                if (!cabe)
                {
                    float minimo = Math.Min(7f, deseada.Size);
                    float bajo = minimo;
                    float alto = deseada.Size;
                    Font queCabe = null;
                    for (int intento = 0; intento < 12; intento++)
                    {
                        float medio = (bajo + alto) / 2f;
                        Font candidata = ObtenerDesdeFamilia(deseada.FontFamily,
                            medio, deseada.Style, deseada.Unit);
                        if (CabeTexto(control, candidata))
                        {
                            queCabe = candidata;
                            bajo = medio;
                        }
                        else alto = medio;
                    }

                    if (queCabe != null) aplicada = queCabe;
                    else
                    {
                        aplicada = ObtenerDesdeFamilia(deseada.FontFamily,
                            minimo, deseada.Style, deseada.Unit) ?? deseada;
                        EstablecerAutoEllipsis(control, estado, true);
                    }
                }
                else EstablecerAutoEllipsis(control, estado, estado.AutoEllipsisOriginal);

                if (!control.Font.Equals(aplicada)) control.Font = aplicada;
            }
            finally { estado.Aplicando = false; }
        }

        private static bool CabeTexto(Control control, Font fuente)
        {
            string texto = ObtenerTextoMedible(control);
            if (String.IsNullOrWhiteSpace(texto)) return true;

            int ancho = control.ClientSize.Width - control.Padding.Horizontal - 8;
            int alto = control.ClientSize.Height - control.Padding.Vertical - 4;
            if (control.Name == "lblBienvenida" && control.AutoSize &&
                control.Parent is FlowLayoutPanel)
            {
                ancho = control.Parent.ClientSize.Width - control.Margin.Horizontal - 8;
                foreach (Control hermano in control.Parent.Controls)
                    if (hermano != control && hermano.Visible &&
                        hermano.Top < control.Bottom && hermano.Bottom > control.Top)
                        ancho -= hermano.Width + hermano.Margin.Horizontal;
                alto = control.Parent.ClientSize.Height - control.Margin.Vertical - 4;
            }
            if (control is ListBox) alto = ((ListBox)control).ItemHeight - 2;
            if (control is DataGridView)
                alto = Math.Min(((DataGridView)control).RowTemplate.Height,
                    ((DataGridView)control).ColumnHeadersHeight) - 2;

            bool unaLinea = EsUnaLinea(control, texto);
            if (control is TextBoxBase && !((TextBoxBase)control).Multiline)
                ancho = Int32.MaxValue / 4;
            if (control is AntdUI.Button)
            {
                Image icono = ((AntdUI.Button)control).Icon;
                if (icono != null) ancho -= Math.Min(ancho / 3, icono.Width + 8);
            }
            else if (control is Button && ((Button)control).Image != null)
                ancho -= Math.Min(ancho / 3, ((Button)control).Image.Width + 8);

            if (ancho <= 0 || alto <= 0) return false;
            TextFormatFlags banderas = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            if (unaLinea) banderas |= TextFormatFlags.SingleLine;
            else banderas |= TextFormatFlags.WordBreak;
            Size medido = unaLinea
                ? TextRenderer.MeasureText(texto, fuente, Size.Empty, banderas)
                : TextRenderer.MeasureText(texto, fuente,
                    new Size(ancho, Int32.MaxValue / 4), banderas);
            return medido.Width <= ancho && medido.Height <= alto;
        }

        private static void AmpliarEtiquetaSiCabe(Control control, Font fuente)
        {
            if (!(control is Label) && !(control is AntdUI.Label)) return;
            if (control.AutoSize || control.Parent == null || control.IsDisposed) return;

            string texto = ObtenerTextoMedible(control);
            if (String.IsNullOrWhiteSpace(texto) || EsUnaLinea(control, texto)) return;
            int ancho = control.ClientSize.Width - control.Padding.Horizontal - 8;
            if (ancho <= 0) return;

            const TextFormatFlags banderas = TextFormatFlags.WordBreak |
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            Size medido = TextRenderer.MeasureText(texto, fuente,
                new Size(ancho, Int32.MaxValue / 4), banderas);
            int requerido = medido.Height + control.Padding.Vertical + 8;
            if (requerido <= control.Height) return;

            Control padre = control.Parent;
            int disponible = padre.ClientSize.Height - control.Top - padre.Padding.Bottom -
                control.Margin.Bottom;
            foreach (Control hermano in padre.Controls)
            {
                if (hermano == control || !hermano.Visible || hermano.Top < control.Bottom ||
                    hermano.Left >= control.Right || hermano.Right <= control.Left) continue;
                disponible = Math.Min(disponible,
                    hermano.Top - control.Top - control.Margin.Bottom - hermano.Margin.Top);
            }
            if (control.MaximumSize.Height > 0)
                disponible = Math.Min(disponible, control.MaximumSize.Height);

            if (disponible > control.Height && requerido <= disponible)
                control.Height = requerido;
        }

        private static string ObtenerTextoMedible(Control control)
        {
            if (control is Form || control is Panel || control is UserControl)
                return String.Empty;
            if (control is TextBoxBase) return "Ag";
            if (control is ListBox)
            {
                ListBox lista = (ListBox)control;
                return lista.Items.Count == 0 ? "Ag" : lista.GetItemText(lista.Items[0]);
            }
            if (control is DataGridView) return "Ag";
            if (control is AntdUI.Input && String.IsNullOrWhiteSpace(control.Text))
            {
                try
                {
                    PropertyInfo placeholder = control.GetType().GetProperty("PlaceholderText");
                    if (placeholder != null) return placeholder.GetValue(control, null) as string ?? String.Empty;
                }
                catch { }
            }
            return control.Text;
        }

        private static bool EsUnaLinea(Control control, string texto)
        {
            if (texto.IndexOfAny(new[] { '\r', '\n' }) >= 0) return false;
            if (control is Label) return ((Label)control).AutoSize;
            if (control is AntdUI.Label) return ((AntdUI.Label)control).AutoSize;
            TextBoxBase caja = control as TextBoxBase;
            return caja == null || !caja.Multiline;
        }

        private static void EstablecerAutoEllipsis(Control control, FuenteBase estado, bool valor)
        {
            try
            {
                PropertyInfo propiedad = control.GetType().GetProperty("AutoEllipsis");
                if (propiedad == null || propiedad.PropertyType != typeof(bool) ||
                    !propiedad.CanRead || !propiedad.CanWrite) return;
                bool actual = (bool)propiedad.GetValue(control, null);
                bool aplicar = valor || estado.AutoEllipsisOriginal;
                if (actual != aplicar) propiedad.SetValue(control, aplicar, null);
            }
            catch { }
        }

        public static void Configurar(string familia, string tamano)
        {
            familiaActual = String.IsNullOrWhiteSpace(familia) ? "Inter" : familia.Trim();
            configuracionPersonalizada = !String.Equals(familiaActual, "Inter", StringComparison.OrdinalIgnoreCase) ||
                !String.Equals((tamano ?? "Normal").Trim(), "Normal", StringComparison.OrdinalIgnoreCase);
            switch ((tamano ?? "Normal").Trim().ToLowerInvariant())
            {
                case "pequeño":
                case "pequeno":
                    escalaActual = 0.88f;
                    break;
                case "grande":
                    escalaActual = 1.18f;
                    break;
                default:
                    escalaActual = 1f;
                    break;
            }
        }

        private static Font ObtenerDesdeFamilia(FontFamily familia, float tamano,
            FontStyle estilo, GraphicsUnit unidad)
        {
            if (familia == null) return null;
            tamano = NormalizarTamano(tamano);
            FontStyle estiloBase = estilo & (FontStyle.Bold | FontStyle.Italic);
            FontStyle estiloFinal = familia.IsStyleAvailable(estiloBase)
                ? estilo
                : (estilo & ~(FontStyle.Bold | FontStyle.Italic));
            string clave = familia.Name + "|" + tamano.ToString("R", CultureInfo.InvariantCulture) +
                "|" + ((int)estiloFinal).ToString(CultureInfo.InvariantCulture) +
                "|" + ((int)unidad).ToString(CultureInfo.InvariantCulture);
            lock (Cache)
            {
                Font fuente;
                if (Cache.TryGetValue(clave, out fuente)) return fuente;
                fuente = new Font(familia, Math.Max(7f, Math.Min(28f, tamano)), estiloFinal, unidad);
                Cache.Add(clave, fuente);
                return fuente;
            }
        }

        private static Font Obtener(float tamano, FontStyle estilo, GraphicsUnit unidad)
        {
            tamano = NormalizarTamano(tamano);
            FontStyle estiloBase = estilo & (FontStyle.Bold | FontStyle.Italic);
            string clave = familiaActual + "|" + tamano.ToString("R", CultureInfo.InvariantCulture) + "|" +
                ((int)estilo).ToString(CultureInfo.InvariantCulture) + "|" + ((int)unidad).ToString(CultureInfo.InvariantCulture);
            Font fuente;
            lock (Cache)
            {
                if (Cache.TryGetValue(clave, out fuente)) return fuente;
                FontFamily familia = ObtenerFamilia(familiaActual);
                if (familia == null) return null;
                FontStyle estiloFinal = familia.IsStyleAvailable(estiloBase)
                    ? estilo
                    : (estilo & ~(FontStyle.Bold | FontStyle.Italic));
                fuente = new Font(familia, Math.Max(7f, Math.Min(28f, tamano)), estiloFinal, unidad);
                Cache.Add(clave, fuente);
                return fuente;
            }
        }

        private static float NormalizarTamano(float tamano)
        {
            return Math.Max(7f, Math.Min(28f, (float)Math.Floor(tamano * 4f) / 4f));
        }

        private static FontFamily ObtenerFamilia(string nombre)
        {
            if (String.Equals(nombre, "Inter", StringComparison.OrdinalIgnoreCase))
                return FamiliasInter.FirstOrDefault(f => f.IsStyleAvailable(FontStyle.Regular));
            try
            {
                return FontFamily.Families.FirstOrDefault(f =>
                    String.Equals(f.Name, nombre, StringComparison.OrdinalIgnoreCase));
            }
            catch { return null; }
        }

        private static PrivateFontCollection CargarFuentes()
        {
            string carpeta = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Fonts");
            var fuentes = new PrivateFontCollection();
            foreach (string archivo in new[]
            {
                "Inter-Regular.ttf", "Inter-Bold.ttf", "Inter-Italic.ttf", "Inter-BoldItalic.ttf"
            })
            {
                string ruta = Path.Combine(carpeta, archivo);
                if (!File.Exists(ruta))
                    throw new FileNotFoundException("Falta una fuente Inter distribuida con la aplicación.", ruta);
                fuentes.AddFontFile(ruta);
            }
            return fuentes;
        }
    }
}
