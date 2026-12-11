using Avalonia.Controls;
using TiendaCliente.Modelos;

namespace TiendaCliente.Vistas;

public partial class VentasWindow : Window
{
    // SINCRONIZACIÓN: semáforo que impide dos ventas simultáneas desde esta ventana (doble clic)
    private readonly SemaphoreSlim _candado = new(1, 1);
    private List<Producto> _productos = new();

    public VentasWindow()
    {
        InitializeComponent();
        BtnVender.Click += async (_, _) => await Vender();
        NumCantidad.ValueChanged += (_, _) => Recalcular();
        CmbProducto.SelectionChanged += (_, _) => Recalcular();
        Opened += async (_, _) => await Cargar();
    }

    private async Task Cargar()
    {
        try
        {
            _productos = await Sesion.Api.ListarProductosAsync();
            CmbProducto.ItemsSource = _productos;
            CmbCliente.ItemsSource = await Sesion.Api.ListarClientesAsync();
        }
        catch (Exception ex) { Msg("Error: " + ex.Message); }
    }

    private void Recalcular()
    {
        int cant = (int)(NumCantidad.Value ?? 1);
        decimal total = CmbProducto.SelectedItem is Producto p ? p.Precio * cant : 0;
        LblTotal.Text = $"Total: {total:C}";
    }

    private async Task Vender()
    {
        if (CmbCliente.SelectedItem is not Cliente c || CmbProducto.SelectedItem is not Producto p)
        {
            Msg("Selecciona cliente y producto");
            return;
        }

        int cant = (int)(NumCantidad.Value ?? 1);
        if (!await _candado.WaitAsync(0)) return;   // ya hay una venta en proceso

        try
        {
            await Sesion.Api.VenderAsync(c.Id, p.Id, cant);   // el servidor valida el stock con su Lock

            // Avisar a los demás clientes por el socket
            Sesion.Socket.Enviar($"VENTA|{Sesion.Usuario?.Nombre} vendió {cant} x {p.Nombre} a {c.Nombre}");

            // Recargar stock y avisar si quedó bajo el mínimo
            _productos = await Sesion.Api.ListarProductosAsync();
            CmbProducto.ItemsSource = _productos;
            var actual = _productos.FirstOrDefault(x => x.Id == p.Id);
            if (actual != null)
            {
                CmbProducto.SelectedItem = actual;
                if (actual.Stock <= actual.StockMinimo)
                    Sesion.Socket.Enviar($"ALERTA|Stock bajo: {actual.Nombre} ({actual.Stock} restantes)");
            }
            Msg("Venta registrada correctamente");
        }
        catch (Exception ex) { Msg("Error: " + ex.Message); }
        finally { _candado.Release(); }
    }

    private void Msg(string texto) => LblMsg.Text = texto;
}
