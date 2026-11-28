using RhynoPerformance.Models.Entidades;
using RhynoPerformance.Models.ViewModels;
using RhynoPerformance.Repositories;

namespace RhynoPerformance.Services
{
    // Arma el resumen de un cliente (datos, plan, cumplimiento y mediciones).
    // Lo usan el detalle del Admin, el del Entrenador y el módulo del Cliente.
    public class ClienteResumenService
    {
        private readonly IRepository<Cliente> _clientes;
        private readonly IRepository<Entrenador> _entrenadores;
        private readonly IRepository<Ejercicio> _ejercicios;
        private readonly IPlanRepository _planes;
        private readonly IEntrenamientoRepository _entrenamientos;
        private readonly IMedicionRepository _mediciones;

        public ClienteResumenService(IRepository<Cliente> clientes, IRepository<Entrenador> entrenadores,
            IRepository<Ejercicio> ejercicios, IPlanRepository planes,
            IEntrenamientoRepository entrenamientos, IMedicionRepository mediciones)
        {
            _clientes = clientes;
            _entrenadores = entrenadores;
            _ejercicios = ejercicios;
            _planes = planes;
            _entrenamientos = entrenamientos;
            _mediciones = mediciones;
        }

        public ClienteDetalleVM? Construir(int clienteId)
        {
            var cliente = _clientes.ObtenerPorId(clienteId);
            if (cliente == null || cliente.Eliminado) return null;

            var plan = _planes.ObtenerActivoPorCliente(clienteId);
            var hechos = _entrenamientos.ObtenerPorCliente(clienteId).ToList();
            var hoy = DateTime.Today;

            return new ClienteDetalleVM
            {
                Cliente = cliente,
                Entrenador = cliente.EntrenadorId.HasValue ? _entrenadores.ObtenerPorId(cliente.EntrenadorId.Value) : null,
                Plan = plan,
                Cumplimiento = plan == null ? 0 : CalculadoraCumplimiento.Porcentaje(plan, hechos, hoy),
                Completados = plan == null ? 0 : CalculadoraCumplimiento.Completados(plan, hechos),
                Racha = plan == null ? 0 : CalculadoraCumplimiento.Racha(plan, hechos, hoy),
                Mediciones = _mediciones.ObtenerPorCliente(clienteId).ToList(),
                Ejercicios = _ejercicios.ObtenerTodos().ToDictionary(e => e.Id),
                NuevaMedicion = new Medicion { ClienteId = clienteId, Fecha = hoy }
            };
        }
    }
}