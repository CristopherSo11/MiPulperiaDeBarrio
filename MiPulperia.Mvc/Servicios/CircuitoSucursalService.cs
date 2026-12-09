using System.Collections.Concurrent;
using Polly;
using Polly.CircuitBreaker;
using Npgsql;

namespace MiPulperia.Mvc.Servicios;

public class CircuitoSucursalService
{
    public const string MensajeNoDisponible =
        "Agency temporarily unavailable. Our system is optimizing connection. Retrying soon.";

    private readonly ConcurrentDictionary<int, CircuitoSucursal>
        _circuitos = new();

    private class CircuitoSucursal
    {
        public CircuitBreakerStateProvider Estado { get; init; } = new();

        public ResiliencePipeline Pipeline { get; init; } = null!;
    }

    private CircuitoSucursal ObtenerCircuito(int idSucursal)
    {
        return _circuitos.GetOrAdd(idSucursal, _ =>
        {
            var estado = new CircuitBreakerStateProvider();

            var pipeline = new ResiliencePipelineBuilder()
                .AddCircuitBreaker(new CircuitBreakerStrategyOptions
                {
                    FailureRatio = 1.0,
                    MinimumThroughput = 2,
                    SamplingDuration = TimeSpan.FromSeconds(30),
                    BreakDuration = TimeSpan.FromSeconds(30),

                    ShouldHandle = new PredicateBuilder()
                        .Handle<NpgsqlException>(ex => ex.IsTransient)
                        .Handle<TimeoutException>()
                        .Handle<HttpRequestException>(),

                    StateProvider = estado
                })
                .Build();

            return new CircuitoSucursal
            {
                Estado = estado,
                Pipeline = pipeline
            };
        });
    }

    public CircuitState ObtenerEstado(int idSucursal)
    {
        return ObtenerCircuito(idSucursal).Estado.CircuitState;
    }

    public bool EstaDisponible(int idSucursal)
    {
        return ObtenerEstado(idSucursal) == CircuitState.Closed;
    }

    public async Task<T> EjecutarAsync<T>(
        int idSucursal,
        Func<CancellationToken, Task<T>> operacion,
        CancellationToken cancellationToken = default)
    {
        var circuito = ObtenerCircuito(idSucursal);

        return await circuito.Pipeline.ExecuteAsync(
            async token => await operacion(token),
            cancellationToken);
    }
}
