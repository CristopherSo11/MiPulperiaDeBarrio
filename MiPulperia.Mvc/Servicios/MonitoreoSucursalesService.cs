using Microsoft.AspNetCore.SignalR;
using MiPulperia.Data;
using MiPulperia.Data.Repositorios;
using MiPulperia.Mvc.Hubs;
using Polly.CircuitBreaker;
using Npgsql;

namespace MiPulperia.Mvc.Servicios;

public class MonitoreoSucursalesService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CircuitoSucursalService _circuitos;
    private readonly SimulacionSucursalesService _simulacion;
    private readonly IHubContext<SucursalesHub> _hub;
    private readonly ILogger<MonitoreoSucursalesService> _logger;

    public MonitoreoSucursalesService(
        IServiceScopeFactory scopeFactory,
        CircuitoSucursalService circuitos,
        SimulacionSucursalesService simulacion,
        IHubContext<SucursalesHub> hub,
        ILogger<MonitoreoSucursalesService> logger)
    {
        _scopeFactory = scopeFactory;
        _circuitos = circuitos;
        _simulacion = simulacion;
        _hub = hub;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var sucursales = new List<int>();

        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope = _scopeFactory.CreateScope();

            var repositorio = scope.ServiceProvider
                .GetRequiredService<SucursalRepositorio>();

            var conexion = scope.ServiceProvider
                .GetRequiredService<ConexionPostgres>();

            try
            {
                var listado = await repositorio.ListarAsync();

                sucursales = listado
                    .Where(s => s.Activa)
                    .Select(s => s.IdSucursal)
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "No se pudo actualizar el listado de sucursales.");
            }

            foreach (var id in sucursales)
            {
                if (stoppingToken.IsCancellationRequested)
                    break;

                bool disponible;

                try
                {
                    disponible = await _circuitos.EjecutarAsync(
                        id,
                        async token =>
                        {
                            if (_simulacion.TieneFallo(id))
                            {
                                throw new TimeoutException(
                                    "Fallo de conexión simulado.");
                            }

                            await using var db =
                                conexion.CrearConexion();

                            await db.OpenAsync(token);

                            const string sql = """
                                SELECT EXISTS (
                                    SELECT 1
                                    FROM user_12.mp_sucursales
                                    WHERE id_sucursal = @id
                                    AND activa = true
                                );
                                """;

                            await using var comando =
                                new NpgsqlCommand(sql, db);

                            comando.Parameters.AddWithValue(
                                "id", id);

                            comando.CommandTimeout = 5;

                            var resultado =
                                await comando.ExecuteScalarAsync(token);

                            return resultado is true;
                        },
                        stoppingToken);
                }
                catch (BrokenCircuitException)
                {
                    disponible = false;
                }
                catch (Exception ex)
                    when (!stoppingToken.IsCancellationRequested)
                {
                    disponible = false;

                    _logger.LogWarning(
                        "Sucursal {Id}: {Mensaje}",
                        id, ex.Message);
                }

                var estado = _circuitos.ObtenerEstado(id);

                _logger.LogInformation(
                    "Sucursal {Id} | Circuito: {Estado} | Disponible: {Disponible}",
                    id, estado, disponible);

                await _hub.Clients.All.SendAsync(
                    "EstadoSucursalActualizado",
                    id,
                    disponible,
                    disponible
                        ? "Disponible"
                        : CircuitoSucursalService.MensajeNoDisponible,
                    stoppingToken);
            }

            await Task.Delay(
                TimeSpan.FromSeconds(10),
                stoppingToken);
        }
    }
}
