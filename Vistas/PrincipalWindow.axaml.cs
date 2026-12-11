using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

namespace TiendaCliente.Vistas;

public partial class PrincipalWindow : Window
{
    private readonly ObservableCollection<string> _alertas = new();

    public PrincipalWindow()
    {
        InitializeComponent();
        LstAlertas.ItemsSource = _alertas;
        LblUsuario.Text = "Bienvenido: " + (Sesion.Usuario?.Descripcion ?? "");
        ActualizarEstado(Sesion.Socket.Conectado);

        foreach (var m in Sesion.Socket.ObtenerHistorial())
            _alertas.Insert(0, Formatear(m));

        Sesion.Socket.MensajeRecibido += OnMensaje;
        Sesion.Socket.EstadoCambiado += OnEstado;

        BtnProductos.Click += (_, _) => new ProductosWindow().Show();
        BtnClientes.Click += (_, _) => new ClientesWindow().Show();
        BtnVentas.Click += (_, _) => new VentasWindow().Show();
        BtnEnviar.Click += (_, _) => EnviarAviso();

        Closed += (_, _) =>
        {
            Sesion.Socket.MensajeRecibido -= OnMensaje;
            Sesion.Socket.EstadoCambiado -= OnEstado;
            Sesion.Socket.Detener();
        };
    }

    // Estos eventos llegan desde el HILO del socket: se pasan al hilo de la UI con Dispatcher.UIThread
    private void OnMensaje(string mensaje) =>
        Dispatcher.UIThread.Post(() => _alertas.Insert(0, Formatear(mensaje)));

    private void OnEstado(bool conectado) =>
        Dispatcher.UIThread.Post(() => ActualizarEstado(conectado));

    private void ActualizarEstado(bool conectado)
    {
        LblEstado.Text = conectado ? "Conectado al servidor de sockets" : "Sin conexión (reintentando...)";
        LblEstado.Foreground = conectado ? Brushes.Green : Brushes.OrangeRed;
    }

    private void EnviarAviso()
    {
        string texto = TxtMensaje.Text?.Trim() ?? "";
        if (texto == "") return;
        Sesion.Socket.Enviar($"CHAT|{Sesion.Usuario?.Nombre}: {texto}");
        _alertas.Insert(0, $"[{DateTime.Now:HH:mm:ss}] (tú) {texto}");
        TxtMensaje.Text = "";
    }

    private static string Formatear(string linea)
    {
        string hora = DateTime.Now.ToString("HH:mm:ss");
        var partes = linea.Split('|', 2);
        if (partes.Length < 2) return $"[{hora}] {linea}";
        return partes[0].ToUpperInvariant() switch
        {
            "ALERTA" => $"[{hora}] !! ALERTA: {partes[1]}",
            "VENTA" => $"[{hora}] VENTA: {partes[1]}",
            "CHAT" => $"[{hora}] {partes[1]}",
            _ => $"[{hora}] {linea}"
        };
    }
}
