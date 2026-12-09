namespace MiPulperia.Model;

public class Existencia
{
    public int IdInventario { get; set; }
    public int IdSucursal { get; set; }
    public string Sucursal { get; set; } = string.Empty;

    public int IdProducto { get; set; }
    public string CodigoProducto { get; set; } = string.Empty;
    public string Producto { get; set; } = string.Empty;

    public decimal Precio { get; set; }
    public int ExistenciaMinima { get; set; }

    public long TotalIngresado { get; set; }
    public long TotalReservado { get; set; }
    public long TotalComprado { get; set; }
    public long Disponible { get; set; }

    public bool StockBajo => Disponible <= ExistenciaMinima;
}