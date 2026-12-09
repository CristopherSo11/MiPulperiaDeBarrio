namespace MiPulperia.Model;

public class Reserva
{
    public int IdReserva { get; set; }

    public int IdInventario { get; set; }

    public int IdCliente { get; set; }

    public int Cantidad { get; set; }

    public decimal PrecioUnitario { get; set; }

    public DateTime FechaReserva { get; set; }

    public DateTime FechaVencimiento { get; set; }

    public string Estado { get; set; } = "RESERVADO";

    public string Cliente { get; set; } = string.Empty;

    public string Sucursal { get; set; } = string.Empty;

    public string Producto { get; set; } = string.Empty;

    public decimal Total => Cantidad * PrecioUnitario;
}