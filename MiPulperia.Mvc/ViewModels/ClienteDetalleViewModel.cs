using MiPulperia.Model;

namespace MiPulperia.Mvc.ViewModels;

public class ClienteDetalleViewModel
{
    public Cliente Cliente { get; set; } = new();

    public List<Reserva> Reservas { get; set; } = new();
}