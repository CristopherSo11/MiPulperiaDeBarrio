using System.Collections.Concurrent;

namespace MiPulperia.Mvc.Servicios;

public class SimulacionSucursalesService
{
    private readonly ConcurrentDictionary<int, bool>
        _fallos = new();

    public void ActivarFallo(int idSucursal)
    {
        _fallos[idSucursal] = true;
    }

    public void DesactivarFallo(int idSucursal)
    {
        _fallos.TryRemove(idSucursal, out _);
    }

    public bool TieneFallo(int idSucursal)
    {
        return _fallos.ContainsKey(idSucursal);
    }
}
