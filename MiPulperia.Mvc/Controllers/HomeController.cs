using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MiPulperia.Mvc.Models;
using MiPulperia.Data.Repositorios;
using Npgsql;

namespace MiPulperia.Mvc.Controllers;

public class HomeController : Controller
{
    private readonly SucursalRepositorio _sucursales;
    private readonly ProductoRepositorio _productos;
    private readonly ClienteRepositorio _clientes;
    private readonly ReservaRepositorio _reservas;
    private readonly InventarioRepositorio _inventarios;
    private readonly ILogger<HomeController> _logger;

    public HomeController(
        SucursalRepositorio sucursales,
        ProductoRepositorio productos,
        ClienteRepositorio clientes,
        ReservaRepositorio reservas,
        InventarioRepositorio inventarios,
        ILogger<HomeController> logger)
    {
        _sucursales = sucursales;
        _productos = productos;
        _clientes = clientes;
        _reservas = reservas;
        _inventarios = inventarios;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var modelo = new DashboardViewModel();

        try
        {
            var sucursales = await _sucursales.ListarAsync();
            var productos = await _productos.ListarAsync();
            var clientes = await _clientes.ListarAsync();
            var reservas = await _reservas.ListarAsync();
            var inventarios = await _inventarios.ListarAsync();

            modelo.Sucursales = sucursales;

            modelo.TotalSucursales =
                sucursales.Count(s => s.Activa);

            modelo.TotalProductos = productos.Count;

            modelo.TotalClientes = clientes.Count;

            modelo.ReservasVigentes = reservas.Count(r =>
                r.Estado == "RESERVADO" &&
                r.FechaVencimiento > DateTime.UtcNow);

            modelo.ComprasRealizadas = reservas.Count(r =>
                r.Estado == "COMPRADO");

            modelo.ReservasCanceladas = reservas.Count(r =>
                r.Estado == "CANCELADO");

modelo.UnidadesDisponibles =
    inventarios.Sum(i => i.Disponible);

// Reservas vencidas pendientes de cancelacion
modelo.ReservasPendientesVencidas =
    reservas.Count(r =>
        r.Estado == "RESERVADO" &&
        r.FechaVencimiento <= DateTime.UtcNow);

        // Agrupar existencias por sucursal
        var existenciasPorSucursal = inventarios
            .GroupBy(i => i.Sucursal)
            .OrderBy(g => g.Key)
            .Select(g => new
            {
                Nombre = g.Key,
                Disponible = g.Sum(i => i.Disponible)
            })
            .ToList();

        modelo.NombresSucursales = existenciasPorSucursal
            .Select(s => s.Nombre)
            .ToList();

        modelo.ExistenciasPorSucursal = existenciasPorSucursal
            .Select(s => s.Disponible)
            .ToList();

        modelo.DatosDisponibles = true;
        }
        catch (Exception ex) when (
            ex is NpgsqlException ||
            ex is TimeoutException)
        {
            _logger.LogWarning(
                ex,
                "No fue posible cargar el dashboard.");

            modelo.DatosDisponibles = false;
        }

        return View(modelo);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id
                ?? HttpContext.TraceIdentifier
        });
    }
}
