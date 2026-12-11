using Avalonia.Controls;
using TiendaCliente.Modelos;

namespace TiendaCliente.Vistas;

public partial class ClientesWindow : Window
{
    private int? _idSeleccionado;

    public ClientesWindow()
    {
        InitializeComponent();
        BtnEliminar.IsEnabled = Sesion.Usuario?.PuedeEliminar ?? false;

        Tabla.SelectionChanged += (_, _) => MostrarSeleccion();
        BtnNuevo.Click += (_, _) => Limpiar();
        BtnGuardar.Click += async (_, _) => await Guardar();
        BtnEliminar.Click += async (_, _) => await Eliminar();
        Opened += async (_, _) => await Cargar();
    }

    private async Task Cargar()
    {
        try { Tabla.ItemsSource = await Sesion.Api.ListarClientesAsync(); }
        catch (Exception ex) { Msg("Error: " + ex.Message); }
    }

    private void MostrarSeleccion()
    {
        if (Tabla.SelectedItem is not Cliente c) return;
        _idSeleccionado = c.Id;
        TxtNombre.Text = c.Nombre;
        TxtTelefono.Text = c.Telefono;
        TxtEmail.Text = c.Email;
    }

    private void Limpiar()
    {
        _idSeleccionado = null;
        Tabla.SelectedItem = null;
        TxtNombre.Text = TxtTelefono.Text = TxtEmail.Text = "";
    }

    private async Task Guardar()
    {
        if (string.IsNullOrWhiteSpace(TxtNombre.Text)) { Msg("Escribe el nombre"); return; }

        var c = new Cliente
        {
            Id = _idSeleccionado ?? 0,
            Nombre = TxtNombre.Text!.Trim(),
            Telefono = TxtTelefono.Text?.Trim() ?? "",
            Email = TxtEmail.Text?.Trim() ?? ""
        };

        try
        {
            if (_idSeleccionado == null) await Sesion.Api.CrearClienteAsync(c);
            else await Sesion.Api.ActualizarClienteAsync(c);
            Limpiar();
            await Cargar();
            Msg("Guardado correctamente");
        }
        catch (Exception ex) { Msg("Error: " + ex.Message); }
    }

    private async Task Eliminar()
    {
        if (_idSeleccionado == null) { Msg("Selecciona un cliente"); return; }
        try
        {
            await Sesion.Api.EliminarClienteAsync(_idSeleccionado.Value);
            Limpiar();
            await Cargar();
            Msg("Eliminado");
        }
        catch (Exception ex) { Msg("Error: " + ex.Message); }
    }

    private void Msg(string texto) => LblMsg.Text = texto;
}
