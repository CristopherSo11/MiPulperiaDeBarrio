using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MiPulperia.Data.Repositorios;
using MiPulperia.Model;

namespace MiPulperia.Mvc.Controllers;

public class ReservasController : Controller
{
    private readonly ReservaRepositorio _reservas;
    private readonly ClienteRepositorio _clientes;
    private readonly InventarioRepositorio _inventarios;

    public ReservasController(
        ReservaRepositorio reservas,
        ClienteRepositorio clientes,
        InventarioRepositorio inventarios)
    {
        _reservas = reservas;
        _clientes = clientes;
        _inventarios = inventarios;
    }

    public async Task<IActionResult> Index()
    {
        var reservas = await _reservas.ListarAsync();

        return View(reservas);
    }
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Comprar(int id)
{
    try
    {
        await _reservas.ComprarAsync(id);

        TempData["Exito"] =
            "Compra realizada correctamente.";
    }
    catch (ArgumentException ex)
    {
        TempData["Error"] = ex.Message;
    }

    return RedirectToAction(nameof(Index));
}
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
                await _reservas.RegistrarAsync(reserva);

                TempData["Exito"] =
                    "Reserva registrada correctamente.";

                return RedirectToAction(nameof(Index));
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
        }

        await CargarListasAsync();

        return View(reserva);
    }

    private async Task CargarListasAsync()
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
}