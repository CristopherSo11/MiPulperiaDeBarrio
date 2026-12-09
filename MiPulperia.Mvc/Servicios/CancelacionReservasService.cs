using MiPulperia.Data.Repositorios;

namespace MiPulperia.Mvc.Servicios;

public class CancelacionReservasService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly ILogger<CancelacionReservasService>
        _logger;

    public CancelacionReservasService(
        IServiceScopeFactory scopeFactory,
        ILogger<CancelacionReservasService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Servicio de cancelacion de reservas iniciado.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope =
                    _scopeFactory.CreateScope();

                var repositorio = scope.ServiceProvider
                    .GetRequiredService<ReservaRepositorio>();

                int canceladas =
                    await repositorio.CancelarVencidasAsync(
                        stoppingToken);

                if (canceladas > 0)
                {
                    _logger.LogInformation(
                        "Reservas vencidas canceladas: {Cantidad}",
                        canceladas);
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error al cancelar reservas vencidas.");
            }

            try
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(30),
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}