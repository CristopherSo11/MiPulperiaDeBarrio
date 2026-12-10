using MiPulperia.Model;

namespace MiPulperia.Mvc.Models;

public class DashboardViewModel
{
    public int TotalSucursales { get; set; }

    public int TotalProductos { get; set; }

    public int TotalClientes { get; set; }

    public int ReservasVigentes { get; set; }

    public int ComprasRealizadas { get; set; }

    public int ReservasCanceladas { get; set; }

    public long UnidadesDisponibles { get; set; }

    public bool DatosDisponibles { get; set; }
    public int ReservasPendientesVencidas { get; set; }

    public List<string> NombresSucursales { get; set; } = new();

    public List<long> ExistenciasPorSucursal { get; set; } = new();
    public List<Sucursal> Sucursales { get; set; } = new();
}