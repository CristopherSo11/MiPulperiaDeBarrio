using System.ComponentModel.DataAnnotations;

namespace MiPulperia.Model;

public class Ingreso
{
    public int IdIngreso { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "Seleccione un inventario.")]
    public int IdInventario { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public int Cantidad { get; set; }

    public DateTime FechaIngreso { get; set; }

    public string? Referencia { get; set; }

    public string Sucursal { get; set; } = string.Empty;

    public string Producto { get; set; } = string.Empty;
}