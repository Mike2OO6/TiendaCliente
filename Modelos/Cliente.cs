using System.Text.Json.Serialization;

namespace TiendaCliente.Modelos;

public class Cliente
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("nombre")] public string Nombre { get; set; } = "";
    [JsonPropertyName("telefono")] public string Telefono { get; set; } = "";
    [JsonPropertyName("email")] public string Email { get; set; } = "";

    public override string ToString() => Nombre;
}
