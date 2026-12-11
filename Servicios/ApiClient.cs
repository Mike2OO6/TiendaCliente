using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TiendaCliente.Modelos;

namespace TiendaCliente.Servicios;

public class ApiException : Exception
{
    public ApiException(string mensaje) : base(mensaje) { }
}

/// <summary>Consume el web service REST (Python/Flask). El cliente nunca toca la BD directamente.</summary>
public class ApiClient
{
    private readonly HttpClient _http;

    public ApiClient(string baseUrl)
    {
        _http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(10) };
    }

    private class LoginRespuesta
    {
        [JsonPropertyName("id")] public int Id { get; set; }
        [JsonPropertyName("rol")] public string Rol { get; set; } = "";
    }

    public async Task<Usuario?> LoginAsync(string usuario, string password)
    {
        var resp = await _http.PostAsJsonAsync("login", new { usuario, password });
        if (resp.StatusCode == HttpStatusCode.Unauthorized) return null;
        await Validar(resp);
        var datos = await resp.Content.ReadFromJsonAsync<LoginRespuesta>();
        return datos == null ? null : Usuario.Crear(datos.Id, usuario, datos.Rol);
    }

    // ----- Productos -----
    public async Task<List<Producto>> ListarProductosAsync() => await Obtener<List<Producto>>("productos") ?? new();
    public Task CrearProductoAsync(Producto p) => Enviar(HttpMethod.Post, "productos", p);
    public Task ActualizarProductoAsync(Producto p) => Enviar(HttpMethod.Put, $"productos/{p.Id}", p);
    public Task EliminarProductoAsync(int id) => Enviar(HttpMethod.Delete, $"productos/{id}");

    // ----- Clientes -----
    public async Task<List<Cliente>> ListarClientesAsync() => await Obtener<List<Cliente>>("clientes") ?? new();
    public Task CrearClienteAsync(Cliente c) => Enviar(HttpMethod.Post, "clientes", c);
    public Task ActualizarClienteAsync(Cliente c) => Enviar(HttpMethod.Put, $"clientes/{c.Id}", c);
    public Task EliminarClienteAsync(int id) => Enviar(HttpMethod.Delete, $"clientes/{id}");

    // ----- Ventas -----
    public Task VenderAsync(int clienteId, int productoId, int cantidad) =>
        Enviar(HttpMethod.Post, "vender", new { cliente_id = clienteId, producto_id = productoId, cantidad });

    // ----- Ayudantes -----
    private async Task<T?> Obtener<T>(string ruta)
    {
        var r = await _http.GetAsync(ruta);
        await Validar(r);
        return await r.Content.ReadFromJsonAsync<T>();
    }

    private async Task Enviar(HttpMethod metodo, string ruta, object? cuerpo = null)
    {
        using var req = new HttpRequestMessage(metodo, ruta);
        if (cuerpo != null) req.Content = JsonContent.Create(cuerpo, cuerpo.GetType());
        var r = await _http.SendAsync(req);
        await Validar(r);
    }

    private static async Task Validar(HttpResponseMessage r)
    {
        if (r.IsSuccessStatusCode) return;
        string texto = await r.Content.ReadAsStringAsync();
        string mensaje = $"Error {(int)r.StatusCode}";
        try
        {
            using var doc = JsonDocument.Parse(texto);
            if (doc.RootElement.TryGetProperty("error", out var e)) mensaje = e.GetString() ?? mensaje;
        }
        catch { /* la respuesta no era JSON */ }
        throw new ApiException(mensaje);
    }
}
