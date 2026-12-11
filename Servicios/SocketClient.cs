using System.Net.Sockets;
using System.Text;

namespace TiendaCliente.Servicios;

/// <summary>
/// Cliente de sockets TCP (texto). HILO: un Thread dedicado escucha al servidor para no congelar la ventana.
/// SINCRONIZACIÓN: el hilo escucha/escribe el historial mientras la interfaz (otro hilo) envía mensajes
/// y lee el historial, así que todo acceso compartido va protegido con lock(_candado).
/// Protocolo: una línea por mensaje, formato "TIPO|texto" (ALERTA, VENTA, CHAT).
/// </summary>
public class SocketClient
{
    private readonly string _host;
    private readonly int _puerto;
    private readonly object _candado = new();      // técnica de sincronización: lock (monitor)
    private readonly List<string> _historial = new();
    private TcpClient? _tcp;
    private Thread? _hilo;
    private volatile bool _activo;

    public volatile bool Conectado;

    // Se disparan DESDE EL HILO del socket; la UI debe usar Dispatcher.UIThread.Post
    public event Action<string>? MensajeRecibido;
    public event Action<bool>? EstadoCambiado;

    public SocketClient(string host, int puerto)
    {
        _host = host; _puerto = puerto;
    }

    public void Iniciar()
    {
        if (_activo) return;
        _activo = true;
        _hilo = new Thread(Escuchar) { IsBackground = true, Name = "Hilo-Socket" };
        _hilo.Start();
    }

    private void Escuchar()
    {
        while (_activo)
        {
            try
            {
                using var tcp = new TcpClient();
                tcp.Connect(_host, _puerto);
                lock (_candado) _tcp = tcp;
                Conectado = true;
                EstadoCambiado?.Invoke(true);

                using var lector = new StreamReader(tcp.GetStream(), Encoding.UTF8);
                string? linea;
                while (_activo && (linea = lector.ReadLine()) != null)
                {
                    lock (_candado) _historial.Add(linea);
                    MensajeRecibido?.Invoke(linea);
                }
            }
            catch (Exception) { /* servidor caído o conexión cerrada: se reintenta */ }
            finally
            {
                lock (_candado) _tcp = null;
            }

            Conectado = false;
            EstadoCambiado?.Invoke(false);
            if (_activo) Thread.Sleep(3000);   // reconexión automática cada 3 s
        }
    }

    /// <summary>Se llama desde el hilo de la UI. El lock evita que dos envíos se mezclen.</summary>
    public void Enviar(string mensaje)
    {
        lock (_candado)
        {
            if (_tcp is { Connected: true })
            {
                try
                {
                    byte[] datos = Encoding.UTF8.GetBytes(mensaje + "\n");
                    _tcp.GetStream().Write(datos, 0, datos.Length);
                }
                catch (Exception) { /* se reconecta en el hilo de escucha */ }
            }
        }
    }

    public List<string> ObtenerHistorial()
    {
        lock (_candado) return new List<string>(_historial);
    }

    public void Detener()
    {
        _activo = false;
        lock (_candado) _tcp?.Close();
    }
}
