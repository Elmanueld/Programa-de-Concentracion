using System;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace CapaPresentacion
{
    /// <summary>Reemplaza los menús de edición integrados por comandos en español.</summary>
    internal static class MenuContextualEspanol
    {
        private static readonly ContextMenuStrip Menu = CrearMenu();
        private static readonly ConditionalWeakTable<Control, object> Preparados =
            new ConditionalWeakTable<Control, object>();
        private static Control entradaActiva;

        public static void Preparar(Control control)
        {
            if (control == null || control.IsDisposed || Preparados.TryGetValue(control, out _)) return;
            Preparados.Add(control, new object());

            var entradaAntd = control as AntdUI.Input;
            if (entradaAntd != null)
            {
                entradaAntd.UseContextMenu = false;
                entradaAntd.ContextMenuStrip = Menu;
            }
            else if (control is TextBoxBase)
            {
                control.ContextMenuStrip = Menu;
            }

            control.ControlAdded += (s, e) => PrepararArbol(e.Control);
        }

        public static void PrepararArbol(Control raiz)
        {
            if (raiz == null || raiz.IsDisposed) return;
            Preparar(raiz);
            foreach (Control hijo in raiz.Controls) PrepararArbol(hijo);
        }

        private static ContextMenuStrip CrearMenu()
        {
            var menu = new ContextMenuStrip();
            menu.Opening += (s, e) =>
            {
                entradaActiva = menu.SourceControl;
                if (!EsEntradaTexto(entradaActiva)) { e.Cancel = true; return; }

                bool seleccion = ObtenerLongitudSeleccion(entradaActiva) > 0;
                bool soloLectura = EsSoloLectura(entradaActiva);
                bool esContrasena = EsContrasena(entradaActiva);
                bool permiteCopiar = !esContrasena || PermiteCopiarContrasena(entradaActiva);
                bool permitePegar = !esContrasena || PermitePegarContrasena(entradaActiva);
                menu.Items[0].Enabled = !soloLectura && PuedeDeshacer(entradaActiva);
                menu.Items[2].Enabled = !soloLectura && seleccion;
                menu.Items[3].Enabled = seleccion && permiteCopiar;
                menu.Items[4].Enabled = !soloLectura && permitePegar;
                menu.Items[5].Enabled = !soloLectura && seleccion;
                menu.Items[7].Enabled = ObtenerTexto(entradaActiva).Length > 0;
                menu.Items[8].Enabled = !soloLectura && ObtenerTexto(entradaActiva).Length > 0;
            };

            Agregar(menu, "Deshacer", "undo");
            menu.Items.Add(new ToolStripSeparator());
            Agregar(menu, "Cortar", "cut");
            Agregar(menu, "Copiar", "copy");
            Agregar(menu, "Pegar", "paste");
            Agregar(menu, "Eliminar", "delete");
            menu.Items.Add(new ToolStripSeparator());
            Agregar(menu, "Seleccionar todo", "select");
            Agregar(menu, "Borrar todo", "clear");
            return menu;
        }

        private static bool EsEntradaTexto(Control control)
        {
            return control is AntdUI.Input || control is TextBoxBase;
        }

        private static string ObtenerTexto(Control control)
        {
            var entradaAntd = control as AntdUI.Input;
            return entradaAntd != null ? entradaAntd.Text : control.Text;
        }

        private static int ObtenerLongitudSeleccion(Control control)
        {
            var entradaAntd = control as AntdUI.Input;
            if (entradaAntd != null) return entradaAntd.SelectionLength;
            var entrada = control as TextBoxBase;
            return entrada == null ? 0 : entrada.SelectionLength;
        }

        private static bool EsSoloLectura(Control control)
        {
            var entradaAntd = control as AntdUI.Input;
            if (entradaAntd != null) return entradaAntd.ReadOnly;
            var entrada = control as TextBoxBase;
            return entrada == null || entrada.ReadOnly;
        }

        private static bool PuedeDeshacer(Control control)
        {
            var entradaAntd = control as AntdUI.Input;
            if (entradaAntd != null) return entradaAntd.CanUndo;
            var entrada = control as TextBoxBase;
            return entrada != null && entrada.CanUndo;
        }

        private static bool EsContrasena(Control control)
        {
            var entradaAntd = control as AntdUI.Input;
            if (entradaAntd != null)
                return entradaAntd.UseSystemPasswordChar || entradaAntd.PasswordChar != '\0';
            var texto = control as TextBox;
            return texto != null && (texto.UseSystemPasswordChar || texto.PasswordChar != '\0');
        }

        private static bool PermiteCopiarContrasena(Control control)
        {
            var entrada = control as AntdUI.Input;
            return entrada != null && entrada.PasswordCopy;
        }

        private static bool PermitePegarContrasena(Control control)
        {
            var entrada = control as AntdUI.Input;
            return entrada == null || entrada.PasswordPaste;
        }

        private static void Agregar(ContextMenuStrip menu, string texto, string comando)
        {
            var elemento = new ToolStripMenuItem(texto);
            elemento.Click += (s, e) =>
            {
                Control entrada = entradaActiva;
                if (entrada == null || entrada.IsDisposed) return;
                entrada.Focus();
                Ejecutar(entrada, comando);
            };
            menu.Items.Add(elemento);
        }

        private static void Ejecutar(Control control, string comando)
        {
            var entradaAntd = control as AntdUI.Input;
            if (entradaAntd != null)
            {
                switch (comando)
                {
                    case "undo": entradaAntd.Undo(); break;
                    case "cut": entradaAntd.Cut(); break;
                    case "copy": entradaAntd.Copy(); break;
                    case "paste": entradaAntd.Paste(); break;
                    case "delete": entradaAntd.SelectedText = String.Empty; break;
                    case "select": entradaAntd.SelectAll(); break;
                    case "clear": entradaAntd.Clear(); break;
                }
                return;
            }

            var entrada = control as TextBoxBase;
            if (entrada == null) return;
            switch (comando)
            {
                case "undo": entrada.Undo(); break;
                case "cut": entrada.Cut(); break;
                case "copy": entrada.Copy(); break;
                case "paste": entrada.Paste(); break;
                case "delete": entrada.SelectedText = String.Empty; break;
                case "select": entrada.SelectAll(); break;
                case "clear": entrada.Clear(); break;
            }
        }
    }
}
