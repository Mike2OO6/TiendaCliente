using TiendaCliente.Modelos;
using TiendaCliente.Servicios;

namespace TiendaCliente;


public static class Sesion
{
    public static readonly ApiClient Api = new("http://127.0.0.1:5000/");
    public static readonly SocketClient Socket = new("127.0.0.1", 6000);
    public static Usuario? Usuario { get; set; }
}
