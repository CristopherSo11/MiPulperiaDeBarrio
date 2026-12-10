using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MiPulperia.Data.Repositorios;
using MiPulperia.Model;
using MiPulperia.Mvc.Servicios;
using Polly.CircuitBreaker;
using Npgsql;

namespace MiPulperia.Mvc.Controllers;

public class ReservasController : Controller
{
    private readonly ReservaRepositorio _reservas;
    private readonly ClienteRepositorio _clientes;
    private readonly InventarioRepositorio _inventarios;
    private readonly CircuitoSucursalService _circuitos;
    private readonly SimulacionSucursalesService _simulacion;

    public ReservasController(
        ReservaRepositorio reservas,
        ClienteRepositorio clientes,
        InventarioRepositorio inventarios,
        CircuitoSucursalService circuitos,
        SimulacionSucursalesService simulacion)
    {
        _reservas = reservas;
        _clientes = clientes;
        _inventarios = inventarios;
        _circuitos = circuitos;
        _simulacion = simulacion;
    }

    public async Task<IActionResult> Index()
    {
        var reservas = await _reservas.ListarAsync();

        return View(reservas);
    }

    // COMPRAR RESERVA

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Comprar(int id)
    {
        try
        {
            var reservas = await _reservas.ListarAsync();

            var reserva = reservas.FirstOrDefault(
                r => r.IdReserva == id);

            if (reserva == null)
            {
                throw new ArgumentException(
                    "La reserva seleccionada no existe.");
            }

            var inventarios = await _inventarios.ListarAsync();

            var inventario = inventarios.FirstOrDefault(
                i => i.IdInventario == reserva.IdInventario);

            if (inventario == null)
            {
                throw new ArgumentException(
                    "No se encontró el inventario de la reserva.");
            }

            await _circuitos.EjecutarAsync(
                inventario.IdSucursal,
                async token =>
                {
                    VerificarSimulacion(inventario.IdSucursal);

                    await _reservas.ComprarAsync(id);

                    return true;
                });

            TempData["Exito"] =
                "Compra realizada correctamente.";
        }
        catch (ArgumentException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (Exception ex) when (EsErrorConexion(ex))
        {
            TempData["Error"] =
                CircuitoSucursalService.MensajeNoDisponible
                + " Verifique el estado de la reserva antes de intentar nuevamente.";
        }

        return RedirectToAction(nameof(Index));
    }

    // CREAR RESERVA

    [HttpGet]
    public async Task<IActionResult> Crear()
    {
        await CargarListasAsync();

        return View(new Reserva
        {
            Cantidad = 1
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(Reserva reserva)
    {
        if (reserva.IdCliente <= 0)
        {
            ModelState.AddModelError(
                nameof(reserva.IdCliente),
                "Seleccione un cliente.");
        }

        if (reserva.IdInventario <= 0)
        {
            ModelState.AddModelError(
                nameof(reserva.IdInventario),
                "Seleccione un producto y sucursal.");
        }

        if (reserva.Cantidad <= 0)
        {
            ModelState.AddModelError(
                nameof(reserva.Cantidad),
                "La cantidad debe ser mayor que cero.");
        }

        if (ModelState.IsValid)
        {
            try
            {
                var inventarios =
                    await _inventarios.ListarAsync();

                var inventario = inventarios.FirstOrDefault(
                    i => i.IdInventario == reserva.IdInventario);

                if (inventario == null)
                {
                    throw new ArgumentException(
                        "El inventario seleccionado no existe.");
                }

                await _circuitos.EjecutarAsync(
                    inventario.IdSucursal,
                    async token =>
                    {
                        VerificarSimulacion(
                            inventario.IdSucursal);

                        return await _reservas
                            .RegistrarAsync(reserva);
                    });

                TempData["Exito"] =
                    "Reserva registrada correctamente.";

                return RedirectToAction(nameof(Index));
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
            catch (Exception ex) when (EsErrorConexion(ex))
            {
                ModelState.AddModelError(
                    "",
                    CircuitoSucursalService.MensajeNoDisponible
                    + " Verifique el historial antes de intentar nuevamente.");
            }
        }

        await CargarListasAsync();

        return View(reserva);
    }

    // VERIFICAR FALLOS SIMULADOS

    private void VerificarSimulacion(int idSucursal)
    {
        if (_simulacion.TieneFallo(idSucursal))
        {
            throw new TimeoutException(
                "Fallo de conexión simulado.");
        }
    }

    // IDENTIFICAR ERRORES DE CONEXION

    private static bool EsErrorConexion(Exception ex)
    {
        return ex is BrokenCircuitException
            || ex is TimeoutException
            || ex is HttpRequestException
            || ex is NpgsqlException { IsTransient: true };
    }

    // CARGAR CLIENTES E INVENTARIOS

    private async Task CargarListasAsync()
    {
        try
        {
            var clientes = await _clientes.ListarAsync();

            var inventarios = await _inventarios.ListarAsync();

            ViewBag.Clientes = new SelectList(
                clientes,
                "IdCliente",
                "Nombre");

            ViewBag.Inventarios = inventarios
                .Where(i => i.Disponible > 0)
                .Select(i => new SelectListItem
                {
                    Value = i.IdInventario.ToString(),
                    Text = $"{i.Sucursal} - {i.Producto} " +
                           $"(Disponibles: {i.Disponible})"
                })
                .ToList();
        }
        catch (Exception ex) when (EsErrorConexion(ex))
        {
            ViewBag.Clientes = new List<SelectListItem>();
            ViewBag.Inventarios = new List<SelectListItem>();

            ModelState.AddModelError(
                "",
                "No se pudieron cargar los datos. Intente más tarde.");
        }
    }
}
