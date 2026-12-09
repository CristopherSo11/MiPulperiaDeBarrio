using Microsoft.AspNetCore.Mvc;
using MiPulperia.Data.Repositorios;

namespace MiPulperia.Mvc.Controllers;

public class InventariosController : Controller
{
    private readonly InventarioRepositorio _repositorio;

    public InventariosController(
        InventarioRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<IActionResult> Index()
    {
        var existencias = await _repositorio.ListarAsync();

        return View(existencias);
    }
}