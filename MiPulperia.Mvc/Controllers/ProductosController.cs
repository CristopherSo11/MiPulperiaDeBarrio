using Microsoft.AspNetCore.Mvc;
using MiPulperia.Data.Repositorios;
using MiPulperia.Model;
using Npgsql;
using System.Text.Json;
using MiPulperia.Mvc.Servicios;
using Polly.CircuitBreaker;

namespace MiPulperia.Mvc.Controllers;

public class ProductosController : Controller
{
    private readonly ProductoRepositorio _repositorio;
    private readonly SucursalRepositorio _sucursales;
    private readonly CircuitoSucursalService _circuitos;
    private readonly SimulacionSucursalesService _simulacion;

    public ProductosController(
        ProductoRepositorio repositorio,
        SucursalRepositorio sucursales,
        CircuitoSucursalService circuitos,
        SimulacionSucursalesService simulacion)
    {
        _repositorio = repositorio;
        _sucursales = sucursales;
        _circuitos = circuitos;
        _simulacion = simulacion;
    }

    // CONSULTAR PRODUCTOS


    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var productos = await _repositorio.ListarAsync();

        return View(productos);
    }

    // DETALLE DEL PRODUCTO

    [HttpGet]
    public async Task<IActionResult> Detalle(int id)
    {
        var producto = await _repositorio.ObtenerPorIdAsync(id);

        if (producto == null)
        {
            return NotFound();
        }

        return View(producto);
    }

    // CONSULTAR DISPONIBILIDAD POR SUCURSAL

    [HttpGet]
    public async Task<IActionResult> Disponibilidad(
        int id, CancellationToken cancellationToken)
    {
        var sucursales = await _sucursales.ListarAsync();

        var resultados = new List<object>();

        foreach (var sucursal in sucursales)
        {
            long? disponible = null;
            long? reservado = null;

            bool conectado = false;

            string mensaje = sucursal.Activa
                ? CircuitoSucursalService.MensajeNoDisponible
                : "Sucursal inactiva.";

            if (sucursal.Activa)
            {
                try
                {
                    var cantidades = await _circuitos.EjecutarAsync(
                        sucursal.IdSucursal,
                        async token =>
                        {
                            if (_simulacion.TieneFallo(
                                sucursal.IdSucursal))
                            {
                                throw new TimeoutException(
                                    "Fallo de conexión simulado.");
                            }

                            return await _repositorio
                                .ObtenerExistenciasPorSucursalAsync(
                                    id,
                                    sucursal.IdSucursal,
                                    token);
                        },
                        cancellationToken);

                    disponible = cantidades.Disponible;
                    reservado = cantidades.Reservado;

                    conectado = true;
                    mensaje = "Disponible";
                }
                catch (BrokenCircuitException)
                {
                    conectado = false;
                }
                catch (NpgsqlException ex) when (ex.IsTransient)
                {
                    conectado = false;
                }
                catch (TimeoutException)
                {
                    conectado = false;
                }
            }

            resultados.Add(new
            {
                idSucursal = sucursal.IdSucursal,
                sucursal = sucursal.Nombre,
                activa = sucursal.Activa,
                conectado,
                disponible,
                reservado,
                mensaje
            });
        }

        return Json(resultados);
    }

    // CREAR PRODUCTO

    [HttpGet]
    public IActionResult Crear()
    {
        return View(new Producto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(Producto producto)
    {
        ValidarProducto(producto);

        if (!ModelState.IsValid)
        {
            return View(producto);
        }

        try
        {
            await _repositorio.CrearAsync(producto);

            TempData["Mensaje"] =
                "Producto registrado correctamente.";

            return RedirectToAction(nameof(Index));
        }
        catch (PostgresException ex)
            when (ex.SqlState == "23505")
        {
            ModelState.AddModelError(
                nameof(producto.Codigo),
                "Ya existe un producto con este código.");

            return View(producto);
        }
    }

    // EDITAR PRODUCTO

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var producto = await _repositorio.ObtenerPorIdAsync(id);

        if (producto == null)
        {
            return NotFound();
        }

        return View(producto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(
        int id, Producto producto)
    {
        if (id != producto.IdProducto)
        {
            return BadRequest();
        }

        ValidarProducto(producto);

        if (!ModelState.IsValid)
        {
            return View(producto);
        }

        try
        {
            bool actualizado =
                await _repositorio.ActualizarAsync(producto);

            if (!actualizado)
            {
                return NotFound();
            }

            TempData["Mensaje"] =
                "Producto actualizado correctamente.";

            return RedirectToAction(nameof(Index));
        }
        catch (PostgresException ex)
            when (ex.SqlState == "23505")
        {
            ModelState.AddModelError(
                nameof(producto.Codigo),
                "Ya existe un producto con este código.");

            return View(producto);
        }
    }

    // ELIMINAR PRODUCTO

    [HttpGet]
    public async Task<IActionResult> Eliminar(int id)
    {
        var producto = await _repositorio.ObtenerPorIdAsync(id);

        if (producto == null)
        {
            return NotFound();
        }

        return View(producto);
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
                "Producto eliminado correctamente.";

            return RedirectToAction(nameof(Index));
        }
        catch (PostgresException ex)
            when (ex.SqlState == "23503" ||
                  ex.SqlState == "23001")
        {
            TempData["Error"] =
                "No se puede eliminar este producto porque tiene registros relacionados.";

            return RedirectToAction(nameof(Index));
        }
    }

    // VALIDACIONES DEL PRODUCTO

    private void ValidarProducto(Producto producto)
    {
        if (string.IsNullOrWhiteSpace(producto.Codigo))
        {
            ModelState.AddModelError(
                nameof(producto.Codigo),
                "Debe ingresar el código del producto.");
        }

        if (string.IsNullOrWhiteSpace(producto.Nombre))
        {
            ModelState.AddModelError(
                nameof(producto.Nombre),
                "Debe ingresar el nombre del producto.");
        }

        if (producto.Precio <= 0)
        {
            ModelState.AddModelError(
                nameof(producto.Precio),
                "El precio debe ser mayor que cero.");
        }

        if (producto.MaximoReserva <= 0)
        {
            ModelState.AddModelError(
                nameof(producto.MaximoReserva),
                "El máximo de reserva debe ser mayor que cero.");
        }

        if (producto.HorasReserva <= 0)
        {
            ModelState.AddModelError(
                nameof(producto.HorasReserva),
                "Las horas de reserva deben ser mayores que cero.");
        }

        if (producto.ExistenciaMinima < 0)
        {
            ModelState.AddModelError(
                nameof(producto.ExistenciaMinima),
                "La existencia mínima no puede ser negativa.");
        }

        if (string.IsNullOrWhiteSpace(producto.Atributos))
        {
            ModelState.AddModelError(
                nameof(producto.Atributos),
                "Debe ingresar los atributos JSON.");

            return;
        }

        try
        {
            using var documento =
                JsonDocument.Parse(producto.Atributos);

            if (documento.RootElement.ValueKind !=
                JsonValueKind.Object)
            {
                ModelState.AddModelError(
                    nameof(producto.Atributos),
                    "Los atributos deben ser un objeto JSON.");
            }
        }
        catch (JsonException)
        {
            ModelState.AddModelError(
                nameof(producto.Atributos),
                "El formato JSON no es válido.");
        }
    }
}
