using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MiPulperia.Data.Repositorios;
using MiPulperia.Model;
using Npgsql;

namespace MiPulperia.Mvc.Controllers;

public class IngresosController : Controller
{
    private readonly IngresoRepositorio _ingresos;
    private readonly InventarioRepositorio _inventarios;

    public IngresosController(
        IngresoRepositorio ingresos,
        InventarioRepositorio inventarios)
    {
        _ingresos = ingresos;
        _inventarios = inventarios;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _ingresos.ListarAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Crear()
    {
        await CargarInventarios();

        return View(new Ingreso());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(
        [Bind("IdInventario,Cantidad,Referencia")]
        Ingreso ingreso)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await _ingresos.RegistrarAsync(ingreso);

                TempData["Exito"] =
                    "Ingreso registrado correctamente.";

                return RedirectToAction(nameof(Index));
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
            catch (PostgresException ex)
                when (ex.SqlState == "23503")
            {
                ModelState.AddModelError("",
                    "El inventario seleccionado no existe.");
            }
        }

        await CargarInventarios();

        return View(ingreso);
    }

    private async Task CargarInventarios()
    {
        var inventarios = await _inventarios.ListarAsync();

        ViewBag.Inventarios = inventarios.Select(i =>
            new SelectListItem
            {
                Value = i.IdInventario.ToString(),
                Text = $"{i.Sucursal} - {i.Producto}"
            }).ToList();
    }
}