using Microsoft.AspNetCore.Mvc;
using MiPulperia.Data.Repositorios;
using MiPulperia.Model;
using MiPulperia.Mvc.ViewModels;

namespace MiPulperia.Mvc.Controllers;

public class ClientesController : Controller
{
    private readonly ClienteRepositorio _repositorio;
    private readonly ReservaRepositorio _reservas;

    public ClientesController(
        ClienteRepositorio repositorio,
        ReservaRepositorio reservas)
    {
        _repositorio = repositorio;
        _reservas = reservas;
    }

    public async Task<IActionResult> Index()
    {
        var clientes = await _repositorio.ListarAsync();

        return View(clientes);
    }

    [HttpGet]
    public async Task<IActionResult> Detalle(int id)
    {
        var cliente =
            await _repositorio.ObtenerPorIdAsync(id);

        if (cliente == null)
        {
            return NotFound();
        }

        var reservas = await _reservas.ListarAsync(id);

        var modelo = new ClienteDetalleViewModel
        {
            Cliente = cliente,
            Reservas = reservas
        };

        return View(modelo);
    }

    [HttpGet]
    public IActionResult Crear()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(Cliente cliente)
    {
        if (!ModelState.IsValid)
        {
            return View(cliente);
        }

        await _repositorio.CrearAsync(cliente);

        TempData["Mensaje"] =
            "Cliente registrado correctamente.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var cliente =
            await _repositorio.ObtenerPorIdAsync(id);

        if (cliente == null)
        {
            return NotFound();
        }

        return View(cliente);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(
        int id, Cliente cliente)
    {
        if (id != cliente.IdCliente)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(cliente);
        }

        bool actualizado =
            await _repositorio.ActualizarAsync(cliente);

        if (!actualizado)
        {
            return NotFound();
        }

        TempData["Mensaje"] =
            "Cliente actualizado correctamente.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Eliminar(int id)
    {
        var cliente =
            await _repositorio.ObtenerPorIdAsync(id);

        if (cliente == null)
        {
            return NotFound();
        }

        return View(cliente);
    }

    [HttpPost]
    [ActionName("Eliminar")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmarEliminar(int id)
    {
        try
        {
            bool eliminado =
                await _repositorio.EliminarAsync(id);

            if (!eliminado)
            {
                return NotFound();
            }

            TempData["Mensaje"] =
                "Cliente eliminado correctamente.";
        }
        catch (Npgsql.PostgresException ex)
            when (ex.SqlState == "23503" ||
                  ex.SqlState == "23001")
        {
            TempData["Error"] =
                "No se puede eliminar este cliente porque tiene reservas relacionadas.";
        }

        return RedirectToAction(nameof(Index));
    }
}
