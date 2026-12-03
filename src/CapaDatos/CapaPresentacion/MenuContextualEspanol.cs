using System;
using System.Windows.Forms;

namespace CapaPresentacion
{
    /// <summary>Reemplaza el menú chino integrado de AntdUI.Input por comandos en español.</summary>
    internal static class MenuContextualEspanol
    {
        private static readonly ContextMenuStrip Menu = CrearMenu();
        private static AntdUI.Input entradaActiva;

        public static void Preparar(Control control)
        {
            var entrada = control as AntdUI.Input;
            if (entrada == null) return;
            entrada.UseContextMenu = false;
            entrada.ContextMenuStrip = Menu;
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
                entradaActiva = menu.SourceControl as AntdUI.Input;
                if (entradaActiva == null) { e.Cancel = true; return; }
                bool seleccion = entradaActiva.SelectionLength > 0;
                bool soloLectura = entradaActiva.ReadOnly;
                bool esContrasena = entradaActiva.UseSystemPasswordChar || entradaActiva.PasswordChar != '\0';
                bool permiteCopiar = !esContrasena || entradaActiva.PasswordCopy;
                bool permitePegar = !esContrasena || entradaActiva.PasswordPaste;
                menu.Items[0].Enabled = !soloLectura && entradaActiva.CanUndo;
                menu.Items[2].Enabled = !soloLectura && seleccion;
                menu.Items[3].Enabled = seleccion && permiteCopiar;
                menu.Items[4].Enabled = !soloLectura && permitePegar;
                menu.Items[5].Enabled = !soloLectura && seleccion;
                menu.Items[7].Enabled = entradaActiva.Text.Length > 0;
                menu.Items[8].Enabled = !soloLectura && entradaActiva.Text.Length > 0;
            };
            Agregar(menu, "Deshacer", entrada => entrada.Undo());
            AgregarSeparador(menu);
            Agregar(menu, "Cortar", entrada => entrada.Cut());
            Agregar(menu, "Copiar", entrada => entrada.Copy());
            Agregar(menu, "Pegar", entrada => entrada.Paste());
            Agregar(menu, "Eliminar", entrada => entrada.SelectedText = String.Empty);
            AgregarSeparador(menu);
            Agregar(menu, "Seleccionar todo", entrada => entrada.SelectAll());
            Agregar(menu, "Borrar todo", entrada => entrada.Clear());
            return menu;
        }

        private static void Agregar(ContextMenuStrip menu, string texto, Action<AntdUI.Input> accion)
        {
            var elemento = new ToolStripMenuItem(texto);
            elemento.Click += (s, e) =>
            {
                AntdUI.Input entrada = entradaActiva;
                if (entrada == null || entrada.IsDisposed) return;
                entrada.Focus();
                accion(entrada);
            };
            menu.Items.Add(elemento);
        }

        private static void AgregarSeparador(ContextMenuStrip menu)
        {
            menu.Items.Add(new ToolStripSeparator());
        }
    }
}
