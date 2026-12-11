using System.Text.Json.Serialization;

namespace TiendaCliente.Modelos;

public class Producto
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("nombre")] public string Nombre { get; set; } = "";
    [JsonPropertyName("precio")] public decimal Precio { get; set; }
    [JsonPropertyName("stock")] public int Stock { get; set; }
    [JsonPropertyName("stock_minimo")] public int StockMinimo { get; set; }

    public override string ToString() => $"{Nombre}  (stock: {Stock})";
}
