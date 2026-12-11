using System.Globalization;
using Avalonia.Controls;
using TiendaCliente.Modelos;

namespace TiendaCliente.Vistas;

public partial class ProductosWindow : Window
{
    private int? _idSeleccionado;

    public ProductosWindow()
    {
        InitializeComponent();
        // Polimorfismo: solo el Admin puede eliminar
        BtnEliminar.IsEnabled = Sesion.Usuario?.PuedeEliminar ?? false;

        Tabla.SelectionChanged += (_, _) => MostrarSeleccion();
        BtnNuevo.Click += (_, _) => Limpiar();
        BtnGuardar.Click += async (_, _) => await Guardar();
        BtnEliminar.Click += async (_, _) => await Eliminar();
        Opened += async (_, _) => await Cargar();
    }

    private async Task Cargar()
    {
        try { Tabla.ItemsSource = await Sesion.Api.ListarProductosAsync(); }
        catch (Exception ex) { Msg("Error: " + ex.Message); }
    }

    private void MostrarSeleccion()
    {
        if (Tabla.SelectedItem is not Producto p) return;
        _idSeleccionado = p.Id;
        TxtNombre.Text = p.Nombre;
        TxtPrecio.Text = p.Precio.ToString(CultureInfo.InvariantCulture);
        TxtStock.Text = p.Stock.ToString();
        TxtMin.Text = p.StockMinimo.ToString();
    }

    private void Limpiar()
    {
        _idSeleccionado = null;
        Tabla.SelectedItem = null;
        TxtNombre.Text = TxtPrecio.Text = TxtStock.Text = TxtMin.Text = "";
    }

    private async Task Guardar()
    {
        if (string.IsNullOrWhiteSpace(TxtNombre.Text)) { Msg("Escribe el nombre"); return; }
        if (!decimal.TryParse(TxtPrecio.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var precio) ||
            !int.TryParse(TxtStock.Text, out var stock) ||
            !int.TryParse(TxtMin.Text, out var min))
        {
            Msg("Precio, stock y mínimo deben ser números");
            return;
        }

        var p = new Producto
        {
            Id = _idSeleccionado ?? 0,
            Nombre = TxtNombre.Text!.Trim(),
            Precio = precio, Stock = stock, StockMinimo = min
        };

        try
        {
            if (_idSeleccionado == null) await Sesion.Api.CrearProductoAsync(p);
            else await Sesion.Api.ActualizarProductoAsync(p);
            Limpiar();
            await Cargar();
            Msg("Guardado correctamente");
        }
        catch (Exception ex) { Msg("Error: " + ex.Message); }
    }

    private async Task Eliminar()
    {
        if (_idSeleccionado == null) { Msg("Selecciona un producto"); return; }
        try
        {
            await Sesion.Api.EliminarProductoAsync(_idSeleccionado.Value);
            Limpiar();
            await Cargar();
            Msg("Eliminado");
        }
        catch (Exception ex) { Msg("Error: " + ex.Message); }
    }

    private void Msg(string texto) => LblMsg.Text = texto;
}
